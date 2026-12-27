# Builds a local patched copy of the live Device Hub service.
# Does not write to the phone. Original dump stays untouched.
from __future__ import annotations

import argparse
import base64
import json
import hashlib
import re
import struct
from pathlib import Path

import pefile
from keystone import KS_ARCH_ARM, KS_MODE_THUMB, Ks

ORIGINAL_SHA256 = "A90231434C5EAE880AF27B6D08B41D59FB01A17481329FBC1927FA495D1125C1"
IMAGE_BASE = 0x10000000
HEADER_GROWTH = 0x200
SECTION_NAME = b".ngsvc"
FILTER_RVA = 0x35904
FILTER_SIZE = 0x50
GET_SVC_RVA = 0x377D8
RAISE_EVENT_RVA = 0x2A484
RAISE_EVENT_PROLOGUE = bytes.fromhex("2de9f04f0df11c0b")
WORKER_INTERVAL_MS = 2000
EVENT_COALESCE_MS = 100
TRIGGER_CALL_RVA = 0x430F6
TRIGGER_THUNK_RVA = 0x65010
LAUNCH_APP_RVA = 0x6790
# PlaySound RPC handler: (unused, const wchar_t *file, int maximumVolume).
PLAY_SOUND_RVA = 0x46B04
PLAY_SOUND_PROLOGUE = bytes.fromhex("2de9f048")
LEGACY_LAUNCH_CALL_RVAS = (0x287E6, 0x28A2E)
EVENTS_BLOB = Path(__file__).resolve().with_name("devicehub_events.json")
EVENT_IMPORTS = (
    "CreateFileW",
    "ReadFile",
    "CloseHandle",
    "FindFirstFileW",
    "FindNextFileW",
    "FindClose",
    "DeleteFileW",
    "LoadLibraryExW",
    "GetProcAddress",
    "RegOpenKeyExW",
    "RegQueryValueExW",
    "RegCloseKey",
    "GetSystemTimeAsFileTime",
    "RaiseDeviceManufacturerNotificationTrigger",
)
VTABLE_RVAS = (0x81E8C, 0x821DC)
NEEDLE_LOAD_OFF = 0x0A  # movw/movt of NokiaCorporation.DeviceHub inside the filter
FILTER_THIS_OFF = 0x08  # ldr r4,[r1] / needle / mov r5,r0
IMAGE_REL_BASED_HIGHLOW = 3
IMAGE_REL_BASED_ARM_MOV32 = 7
FIND_DATA_SIZE = 0x250
PATH_BUFFER_CHARS = 260
SRC_PATH_OFF = 0x280
DST_PATH_OFF = 0x520
PUBLISH_STACK = 0x820

MODERN_FAMILY = "NokiaGadgets.Uwp_x0pjpdht0k6c4"
MODERN_AUMID = MODERN_FAMILY + "!App"
LEGACY_FAMILY = "NokiaCorporation.DeviceHub"
TOGGLE_PATH = (
    "C:\\Data\\Users\\DefApps\\APPDATA\\Local\\Packages\\"
    + MODERN_FAMILY
    + "\\LocalState\\modern-gadgets.txt"
)
DROP_FOLDER = (
    "C:\\Data\\Users\\DefApps\\APPDATA\\Local\\Packages\\"
    + MODERN_FAMILY
    + "\\LocalState\\devicehub-drop"
)
DROP_FOLDER_SLASH = DROP_FOLDER + "\\"
DEVICES_FOLDER = "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\Devices\\"
DEVICES_WILDCARD = DEVICES_FOLDER + "*"
MAILBOX_FOLDER = "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets"
MAILBOX_TOGGLE_PATH = MAILBOX_FOLDER + "\\modern-gadgets.txt"
MAILBOX_DROP_FOLDER = MAILBOX_FOLDER + "\\devicehub-drop"
MAILBOX_DROP_FOLDER_SLASH = MAILBOX_DROP_FOLDER + "\\"
LOG_PATH = "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\nokia-gadgets-patch.log"
AUMID_KEY = r"SOFTWARE\Microsoft\Shell\OEM\SmartCoverSettings"
AUMID_VALUE = "AUMID"
KERNELBASE = "kernelbase.dll"
WRITE_FILE = "WriteFile"
COPY_FILE = "CopyFileW"

GENERIC_READ = 0x80000000
GENERIC_WRITE = 0x40000000
FILE_SHARE_READ = 0x00000001
FILE_SHARE_ALL = 0x00000007
OPEN_EXISTING = 3
CREATE_ALWAYS = 2
FILE_ATTRIBUTE_NORMAL = 0x80
FILE_ATTRIBUTE_DIRECTORY = 0x10
INVALID_HANDLE = 0xFFFFFFFF
KEY_READ = 0x20019
KEY_WRITE = 0x20006
REG_SZ = 1
HKEY_LOCAL_MACHINE = 0x80000002


def u16(text: str) -> bytes:
    return text.encode("utf-16le") + b"\x00\x00"


def align(value: int, boundary: int) -> int:
    return (value + boundary - 1) & ~(boundary - 1)


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest().upper()


DIRECT_WIDE_BRANCH = re.compile(
    r"^\s*(bl|b\.w)\s+#(0[xX][0-9a-fA-F]+|[0-9]+)\s*(?://.*)?$"
)
THUMB_BRANCH_LIMIT = 1 << 24


def encode_thumb_wide_branch(address: int, target: int, mnemonic: str) -> bytes:
    offset = target - (address + 4)
    if target & 1 or not -THUMB_BRANCH_LIMIT <= offset < THUMB_BRANCH_LIMIT:
        raise RuntimeError(
            f"{mnemonic} at {address:#x} cannot reach {target:#x}"
        )
    value = offset & ((1 << 25) - 1)
    sign = (value >> 24) & 1
    i1 = (value >> 23) & 1
    i2 = (value >> 22) & 1
    j1 = 1 ^ i1 ^ sign
    j2 = 1 ^ i2 ^ sign
    hw1 = 0xF000 | (sign << 10) | ((value >> 12) & 0x3FF)
    opcode = 0xD000 if mnemonic == "bl" else 0x9000
    hw2 = opcode | (j1 << 13) | (j2 << 11) | ((value >> 1) & 0x7FF)
    return struct.pack("<HH", hw1, hw2)


def correct_direct_branches(code: str, addr: int, encoded: bytes) -> bytes:
    # Keystone can shift Thumb BL targets by two bytes inside a multi-instruction block.
    expected = []
    for line in code.splitlines():
        match = DIRECT_WIDE_BRANCH.match(line)
        if match:
            expected.append((match.group(1), int(match.group(2), 0)))
    if not expected:
        return encoded

    result = bytearray(encoded)
    sites = []
    index = 0
    while index + 2 <= len(result):
        hw1 = struct.unpack_from("<H", result, index)[0]
        size = 4 if (hw1 >> 11) in (0x1D, 0x1E, 0x1F) else 2
        if index + size > len(result):
            raise RuntimeError(f"truncated instruction at {addr + index:#x}")
        if size == 4:
            hw2 = struct.unpack_from("<H", result, index + 2)[0]
            if (hw1 & 0xF800) == 0xF000:
                if (hw2 & 0xD000) == 0xD000:
                    sites.append((index, "bl"))
                elif (hw2 & 0xD000) == 0x9000:
                    sites.append((index, "b.w"))
        index += size

    if [mnemonic for _, mnemonic in sites] != [mnemonic for mnemonic, _ in expected]:
        raise RuntimeError(f"cannot match direct branches in assembly at {addr:#x}")

    for (index, mnemonic), (_, target) in zip(sites, expected):
        result[index : index + 4] = encode_thumb_wide_branch(addr + index, target, mnemonic)
    return bytes(result)


def assemble(code: str, addr: int) -> bytes:
    ks = Ks(KS_ARCH_ARM, KS_MODE_THUMB)
    encoding, _ = ks.asm(code, addr)
    if encoding is None:
        raise RuntimeError("keystone failed:\n" + code)
    return correct_direct_branches(code, addr, bytes(encoding))


def iat_map(pe: pefile.PE) -> dict[str, int]:
    found: dict[str, int] = {}
    for entry in pe.DIRECTORY_ENTRY_IMPORT:
        for imp in entry.imports:
            if imp.name:
                found[imp.name.decode()] = imp.address
    return found


def grow_headers(data: bytearray) -> None:
    if data[0x400:0x402] == b"\x00\x00" and len(data) > 0x400:
        # already grown? still require original first-section placement check below
        pass
    data[0x400:0x400] = b"\x00" * HEADER_GROWTH
    e_lfanew = struct.unpack_from("<I", data, 0x3C)[0]
    nsec = struct.unpack_from("<H", data, e_lfanew + 6)[0]
    opt_size = struct.unpack_from("<H", data, e_lfanew + 20)[0]
    opt = e_lfanew + 24
    size_of_headers = struct.unpack_from("<I", data, opt + 60)[0]
    if size_of_headers != 0x400:
        raise RuntimeError(f"unexpected SizeOfHeaders {size_of_headers:#x}")
    struct.pack_into("<I", data, opt + 60, 0x400 + HEADER_GROWTH)
    sec = opt + opt_size
    for i in range(nsec):
        off = sec + i * 40
        raw = struct.unpack_from("<I", data, off + 20)[0]
        if raw:
            struct.pack_into("<I", data, off + 20, raw + HEADER_GROWTH)
    # Certificate table is a file offset, not an RVA.
    cert_dir = opt + 96 + 4 * 8
    cert_off, cert_size = struct.unpack_from("<II", data, cert_dir)
    if cert_off:
        struct.pack_into("<I", data, cert_dir, cert_off + HEADER_GROWTH)


def rva_to_off_after_grow(pe_like: bytes, rva: int) -> int:
    e_lfanew = struct.unpack_from("<I", pe_like, 0x3C)[0]
    nsec = struct.unpack_from("<H", pe_like, e_lfanew + 6)[0]
    opt_size = struct.unpack_from("<H", pe_like, e_lfanew + 20)[0]
    opt = e_lfanew + 24
    sec = opt + opt_size
    for i in range(nsec):
        off = sec + i * 40
        va, raw_size, raw = struct.unpack_from("<III", pe_like, off + 12)
        vsize = struct.unpack_from("<I", pe_like, off + 8)[0]
        span = max(vsize, raw_size)
        if va <= rva < va + span:
            return raw + (rva - va)
    raise RuntimeError(f"RVA {rva:#x} not in any section")


def append_section(data: bytearray, payload: bytes, va: int) -> tuple[int, int]:
    e_lfanew = struct.unpack_from("<I", data, 0x3C)[0]
    nsec = struct.unpack_from("<H", data, e_lfanew + 6)[0]
    opt_size = struct.unpack_from("<H", data, e_lfanew + 20)[0]
    opt = e_lfanew + 24
    file_align = struct.unpack_from("<I", data, opt + 36)[0]
    sect_align = struct.unpack_from("<I", data, opt + 32)[0]
    sec = opt + opt_size
    header_off = sec + nsec * 40
    if header_off + 40 > struct.unpack_from("<I", data, opt + 60)[0]:
        raise RuntimeError("no space for a new section header")

    raw_ptr = align(len(data), file_align)
    if raw_ptr > len(data):
        data.extend(b"\x00" * (raw_ptr - len(data)))
    raw_size = align(len(payload), file_align)
    data.extend(payload)
    data.extend(b"\x00" * (raw_size - len(payload)))

    name = SECTION_NAME.ljust(8, b"\x00")
    chars = 0xE0000020  # code | execute | read | write
    header = struct.pack(
        "<8sIIIIIIHHI",
        name,
        len(payload),
        va,
        raw_size,
        raw_ptr,
        0,
        0,
        0,
        0,
        chars,
    )
    data[header_off : header_off + 40] = header
    struct.pack_into("<H", data, e_lfanew + 6, nsec + 1)
    size_of_image = align(va + len(payload), sect_align)
    struct.pack_into("<I", data, opt + 56, size_of_image)
    # Drop Authenticode; the patched image is no longer signed.
    cert_dir = opt + 96 + 4 * 8
    struct.pack_into("<II", data, cert_dir, 0, 0)
    struct.pack_into("<I", data, opt + 64, 0)
    return raw_ptr, va


def relocate_filter(original: bytes, src_va: int, dst_va: int, needle_helper: int) -> bytes:
    if len(original) != FILTER_SIZE:
        raise RuntimeError("unexpected filter size")
    blob = bytearray(original)
    # Save this first: pick_needle returns the family name in r0.
    patch = assemble(
        "mov r5, r0\n"
        "ldr r4, [r1]\n"
        f"bl #{needle_helper}\n"
        "mov r1, r0",
        dst_va + FILTER_THIS_OFF,
    )
    if len(patch) > 12:
        raise RuntimeError("needle patch too large")
    blob[FILTER_THIS_OFF : FILTER_THIS_OFF + 12] = patch + b"\x00\xbf" * ((12 - len(patch)) // 2)

    # Relocate BL instructions and the trailing literal load.
    # Original BL find at +0x24, BL assign at +0x3C, LDR literal at +0x46.
    def rewrite_bl(offset: int) -> None:
        hw1, hw2 = struct.unpack_from("<HH", blob, offset)
        s = (hw1 >> 10) & 1
        imm10 = hw1 & 0x3FF
        j1 = (hw2 >> 13) & 1
        j2 = (hw2 >> 11) & 1
        imm11 = hw2 & 0x7FF
        i1 = 1 - (j1 ^ s)
        i2 = 1 - (j2 ^ s)
        imm32 = (s << 24) | (i1 << 23) | (i2 << 22) | (imm10 << 12) | (imm11 << 1)
        if s:
            imm32 -= 1 << 25
        target = (src_va + offset + 4) + imm32
        new_off = offset + (dst_va - src_va)
        encoded = assemble(f"bl #{target}", dst_va + offset)
        blob[offset : offset + 4] = encoded

    rewrite_bl(0x24)
    rewrite_bl(0x3C)

    # ldr r0, [pc, #4] at +0x46; literal sits at +0x4C in the original function.
    literal = struct.unpack_from("<I", original, 0x4C)[0]
    # Keep the same PC-relative layout by leaving the literal in place.
    struct.pack_into("<I", blob, 0x4C, literal)
    return bytes(blob)


class CaveBuilder:
    def __init__(self, base_va: int, iat: dict[str, int]) -> None:
        self.base_va = base_va
        self.iat = iat
        self.parts: list[bytes] = []
        self.labels: dict[str, int] = {}

    @property
    def va(self) -> int:
        return self.base_va + sum(len(p) for p in self.parts)

    def emit(self, blob: bytes) -> int:
        start = self.va
        self.parts.append(blob)
        return start

    def emit_asm(self, code: str) -> int:
        return self.emit(assemble(code, self.va))

    def align4(self) -> None:
        while self.va & 1:
            self.emit(b"\x00")
        while self.va & 3:
            self.emit(b"\x00\xbf")

    def blob(self) -> bytes:
        return b"".join(self.parts)


def load_events() -> dict:
    if not EVENTS_BLOB.is_file():
        raise RuntimeError(f"missing {EVENTS_BLOB.name}; copy the complete devicehub-service folder")
    return json.loads(EVENTS_BLOB.read_text(encoding="utf-8"))


def relocate_events(document: dict, destination: int) -> bytes:
    blob = bytearray(base64.b64decode(document["blob"]))
    delta = destination - document["base"]
    for offset, kind in document["relocations"]:
        if kind == IMAGE_REL_BASED_HIGHLOW:
            value = struct.unpack_from("<I", blob, offset)[0]
            struct.pack_into("<I", blob, offset, (value + delta) & 0xFFFFFFFF)
        elif kind == IMAGE_REL_BASED_ARM_MOV32:
            hw1, hw2, hw3, hw4 = struct.unpack("<HHHH", blob[offset : offset + 8])
            low = decode_movw_movt(hw1, hw2)
            high = decode_movw_movt(hw3, hw4)
            if not low or not high:
                raise RuntimeError(f"invalid MOV32 relocation at {offset:#x}")
            value = (((high[1] << 16) | low[1]) + delta) & 0xFFFFFFFF
            words = []
            for first, second, immediate in ((hw1, hw2, value & 0xFFFF), (hw3, hw4, value >> 16)):
                first = (first & ~0x040F) | (immediate >> 12) | (((immediate >> 11) & 1) << 10)
                second = (second & ~0x70FF) | (((immediate >> 8) & 7) << 12) | (immediate & 0xFF)
                words.extend((first, second))
            struct.pack_into("<HHHH", blob, offset, *words)
        else:
            raise RuntimeError(f"unsupported event relocation {kind}")
    return bytes(blob)


def build_cave(section_va: int, original_filter: bytes, iat: dict[str, int]) -> tuple[bytes, dict[str, int]]:
    _, first = _build_cave(section_va, original_filter, iat, None)
    payload, labels = _build_cave(section_va, original_filter, iat, first)
    for name in ("ng_sync_mode", "ng_scan", "ng_route_trigger", "ng_launch"):
        if first[name] != labels[name]:
            raise RuntimeError("event module layout changed between assembly passes")
    return payload, labels


def _build_cave(
    section_va: int,
    original_filter: bytes,
    iat: dict[str, int],
    forward: dict[str, int] | None,
) -> tuple[bytes, dict[str, int]]:
    cave = CaveBuilder(section_va, iat)

    strings = {
        "legacy": u16(LEGACY_FAMILY),
        "modern_family": u16(MODERN_FAMILY),
        "modern_aumid": u16(MODERN_AUMID),
        "toggle": u16(TOGGLE_PATH),
        "mailbox_toggle": u16(MAILBOX_TOGGLE_PATH),
        "drop": u16(DROP_FOLDER),
        "drop_slash": u16(DROP_FOLDER_SLASH),
        "mailbox": u16(MAILBOX_FOLDER),
        "mailbox_drop": u16(MAILBOX_DROP_FOLDER),
        "mailbox_drop_slash": u16(MAILBOX_DROP_FOLDER_SLASH),
        "devices": u16(DEVICES_FOLDER),
        "wildcard": u16(DEVICES_WILDCARD),
        "log_path": u16(LOG_PATH),
        "aumid_key": u16(AUMID_KEY),
        "aumid_value": u16(AUMID_VALUE),
        "kernelbase": u16(KERNELBASE),
        "writefile": WRITE_FILE.encode("ascii") + b"\x00",
        "copyfile": COPY_FILE.encode("ascii") + b"\x00",
        "createdirectory": b"CreateDirectoryW\x00\x00",
        "log_worker": b"worker=1\r\nmodern=\x00",
        "log_local_err": b"\r\nlocal_err=\x00",
        "log_local_byte": b"\r\nlocal_byte=\x00",
        "log_mailbox_err": b"\r\nmailbox_err=\x00",
        "log_mailbox_byte": b"\r\nmailbox_byte=\x00",
        "log_find_err": b"\r\nfind_err=\x00",
        "log_seen": b"\r\nseen=\x00",
        "log_copied": b"\r\ncopied=\x00",
        "log_copy_err": b"\r\ncopy_err=\x00",
        "log_end": b"\r\n\x00",
        "hexdigits": b"0123456789ABCDEF\x00",
    }

    # Reserve space for strings at the end; first emit placeholders by assembling code
    # with absolute addresses filled after we know the layout. Two-pass: emit code
    # with dummy addresses, then... easier to put strings FIRST.
    string_vas: dict[str, int] = {}
    for name, blob in strings.items():
        if name != "writefile":
            cave.align4()
        string_vas[name] = cave.emit(blob)
    cave.align4()

    flag_va = cave.emit(b"\x00\x00\x00\x00")
    writefile_ptr_va = cave.emit(b"\x00\x00\x00\x00")
    copyfile_ptr_va = cave.emit(b"\x00\x00\x00\x00")
    createdirectory_ptr_va = cave.emit(b"\x00\x00\x00\x00")
    local_err_va = cave.emit(b"\x00\x00\x00\x00")
    mailbox_err_va = cave.emit(b"\x00\x00\x00\x00")
    modern_va = cave.emit(b"\x00\x00\x00\x00")
    local_byte_va = cave.emit(b"\x00\x00\x00\x00")
    mailbox_byte_va = cave.emit(b"\x00\x00\x00\x00")
    log_handle_va = cave.emit(b"\x00\x00\x00\x00")
    find_err_va = cave.emit(b"\x00\x00\x00\x00")
    seen_va = cave.emit(b"\x00\x00\x00\x00")
    copied_va = cave.emit(b"\x00\x00\x00\x00")
    copy_err_va = cave.emit(b"\x00\x00\x00\x00")
    saved_aumid_va = cave.emit(b"\x00" * 80)
    cave.align4()
    api_va = cave.emit(b"\x00" * (4 * (len(EVENT_IMPORTS) + 2)))
    wake_event_va = cave.emit(b"\x00" * 4)

    def call_iat(name: str) -> str:
        addr = iat[name]
        return (
            f"movw r12, #{addr & 0xFFFF}\n"
            f"movt r12, #{addr >> 16}\n"
            "ldr r12, [r12]\n"
            "blx r12\n"
        )

    def load_imm(reg: str, value: int) -> str:
        return f"movw {reg}, #{value & 0xFFFF}\nmovt {reg}, #{value >> 16}\n"

    def store_word(addr: int, reg: str = "r0") -> str:
        return load_imm("r1", addr) + f"str {reg}, [r1]\n"

    def store_byte(addr: int, reg: str = "r0") -> str:
        return load_imm("r1", addr) + f"strb {reg}, [r1]\n"

    def open_toggle(path_name: str, err_va: int, byte_va: int, fail_label: str, ok_label: str) -> str:
        return (
            load_imm("r0", string_vas[path_name])
            + load_imm("r1", GENERIC_READ)
            + f"movs r2, #{FILE_SHARE_ALL}\n"
            "movs r3, #0\n"
            + f"movs r4, #{OPEN_EXISTING}\n"
            "str r4, [sp]\n"
            "movs r4, #0\n"
            "str r4, [sp, #4]\n"
            "str r4, [sp, #8]\n"
            + call_iat("CreateFileW")
            + "adds r1, r0, #1\n"
            f"bne {ok_label}\n"
            + call_iat("GetLastError")
            + store_word(err_va)
            + f"b {fail_label}\n"
            f"{ok_label}:\n"
            "mov r4, r0\n"
            "movs r0, #0\n"
            + store_word(err_va)
            + "mov r0, r4\n"
            "mov r1, sp\n"
            "movs r2, #8\n"
            "add r3, sp, #12\n"
            "movs r12, #0\n"
            "str r12, [sp, #12]\n"
            "str r12, [sp]\n"
            + call_iat("ReadFile")
            + "ldrb r5, [sp]\n"
            "mov r0, r5\n"
            + store_byte(byte_va, "r0")
            + "mov r0, r4\n"
            + call_iat("CloseHandle")
            + "mov r0, r5\n"
            "cmp r0, #0x74\n"
            "beq modern_yes\n"
            "cmp r0, #0x54\n"
            "beq modern_yes\n"
            "cmp r0, #0x31\n"
            "beq modern_yes\n"
        )

    # is_modern() -> r0 = 0/1
    is_modern = cave.va
    cave.emit_asm(
        "push {r4, r5, lr}\n"
        "sub sp, #20\n"
        + open_toggle("toggle", local_err_va, local_byte_va, "modern_try_mailbox", "modern_local_ok")
        + "modern_try_mailbox:\n"
        + open_toggle("mailbox_toggle", mailbox_err_va, mailbox_byte_va, "modern_no", "modern_mailbox_ok")
        + "modern_no:\n"
        "movs r0, #0\n"
        "b modern_done\n"
        "modern_yes:\n"
        "movs r0, #1\n"
        "modern_done:\n"
        + store_word(modern_va)
        + "add sp, #20\n"
        "pop {r4, r5, pc}\n"
    )

    resolve_writefile = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        + load_imm("r0", writefile_ptr_va)
        + "ldr r0, [r0]\n"
        "cbnz r0, resolve_done\n"
        + load_imm("r0", string_vas["kernelbase"])
        + "movs r1, #0\n"
        "movs r2, #0\n"
        + call_iat("LoadLibraryExW")
        + "cbz r0, resolve_done\n"
        + load_imm("r1", string_vas["writefile"])
        + call_iat("GetProcAddress")
        + load_imm("r1", writefile_ptr_va)
        + "str r0, [r1]\n"
        "resolve_done:\n"
        "pop {r4, pc}\n"
    )

    resolve_createdirectory = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        + load_imm("r0", createdirectory_ptr_va)
        + "ldr r0, [r0]\n"
        "cbnz r0, createdirectory_done\n"
        + load_imm("r0", string_vas["kernelbase"])
        + "movs r1, #0\n"
        "movs r2, #0\n"
        + call_iat("LoadLibraryExW")
        + "cbz r0, createdirectory_done\n"
        + load_imm("r1", string_vas["createdirectory"])
        + call_iat("GetProcAddress")
        + load_imm("r1", createdirectory_ptr_va)
        + "str r0, [r1]\n"
        "createdirectory_done:\n"
        "pop {r4, pc}\n"
    )

    resolve_copyfile = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        + load_imm("r0", copyfile_ptr_va)
        + "ldr r0, [r0]\n"
        "cbnz r0, copyfile_done\n"
        + load_imm("r0", string_vas["kernelbase"])
        + "movs r1, #0\n"
        "movs r2, #0\n"
        + call_iat("LoadLibraryExW")
        + "cbz r0, copyfile_done\n"
        + load_imm("r1", string_vas["copyfile"])
        + call_iat("GetProcAddress")
        + load_imm("r1", copyfile_ptr_va)
        + "str r0, [r1]\n"
        "copyfile_done:\n"
        "pop {r4, pc}\n"
    )

    # copy_one(src wchar*, dst wchar*) -> r0 = 1 on success
    copy_one = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        "mov r4, r1\n"
        "mov r1, r4\n"
        "movs r2, #0\n"
        + load_imm("r12", copyfile_ptr_va)
        + "ldr r12, [r12]\n"
        "cmp r12, #0\n"
        "beq copy_missing\n"
        "blx r12\n"
        "cmp r0, #0\n"
        "beq copy_failed\n"
        "movs r0, #1\n"
        "pop {r4, pc}\n"
        "copy_failed:\n"
        + call_iat("GetLastError")
        + store_word(copy_err_va)
        + "movs r0, #0\n"
        "pop {r4, pc}\n"
        "copy_missing:\n"
        "movs r0, #0\n"
        "pop {r4, pc}\n"
    )

    # utf16 concat into dst: dst = prefix + name
    concat = cave.va
    cave.emit_asm(
        "push {r4, r5, lr}\n"
        "mov r4, r0\n"  # dst
        "mov r5, r1\n"  # prefix
        "concat_prefix:\n"
        "ldrh r3, [r5]\n"
        "strh r3, [r4]\n"
        "adds r5, #2\n"
        "adds r4, #2\n"
        "cmp r3, #0\n"
        "bne concat_prefix\n"
        "subs r4, #2\n"
        "concat_name:\n"
        "ldrh r3, [r2]\n"
        "strh r3, [r4]\n"
        "adds r2, #2\n"
        "adds r4, #2\n"
        "cmp r3, #0\n"
        "bne concat_name\n"
        "pop {r4, r5, pc}\n"
    )

    publish_drop = cave.va
    cave.emit_asm(
        "push {r4, r5, r6, r7, lr}\n"
        "sub sp, #4\n"
        f"sub.w sp, sp, #{PUBLISH_STACK}\n"
        + load_imm("r0", createdirectory_ptr_va)
        + "ldr r0, [r0]\n"
        "cbz r0, publish_listed\n"
        + load_imm("r1", string_vas["drop"])
        + "mov r12, r0\n"
        "mov r0, r1\n"
        "movs r1, #0\n"
        "blx r12\n"
        + load_imm("r0", createdirectory_ptr_va)
        + "ldr r0, [r0]\n"
        "cbz r0, publish_listed\n"
        + load_imm("r1", string_vas["mailbox"])
        + "mov r12, r0\n"
        "mov r0, r1\n"
        "movs r1, #0\n"
        "blx r12\n"
        + load_imm("r0", createdirectory_ptr_va)
        + "ldr r0, [r0]\n"
        + load_imm("r1", string_vas["mailbox_drop"])
        + "mov r12, r0\n"
        "mov r0, r1\n"
        "movs r1, #0\n"
        "blx r12\n"
        "publish_listed:\n"
        "movs r0, #0\n"
        + store_word(find_err_va)
        + store_word(seen_va)
        + store_word(copied_va)
        + store_word(copy_err_va)
        + load_imm("r0", string_vas["wildcard"])
        + "mov r1, sp\n"
        + call_iat("FindFirstFileW")
        + "adds r1, r0, #1\n"
        "bne publish_found\n"
        + call_iat("GetLastError")
        + store_word(find_err_va)
        + "b publish_done\n"
        "publish_found:\n"
        "mov r4, r0\n"
        "publish_next:\n"
        "ldr r0, [sp]\n"
        + f"tst r0, #{FILE_ATTRIBUTE_DIRECTORY}\n"
        "bne publish_skip\n"
        + load_imm("r0", seen_va)
        + "ldr r1, [r0]\n"
        "adds r1, #1\n"
        "str r1, [r0]\n"
        "add r7, sp, #0x2C\n"  # cFileName
        f"add r0, sp, #{SRC_PATH_OFF}\n"
        + load_imm("r1", string_vas["devices"])
        + "mov r2, r7\n"
        f"bl #{concat}\n"
        f"add r0, sp, #{DST_PATH_OFF}\n"
        + load_imm("r1", string_vas["drop_slash"])
        + "mov r2, r7\n"
        f"bl #{concat}\n"
        f"add r0, sp, #{SRC_PATH_OFF}\n"
        f"add r1, sp, #{DST_PATH_OFF}\n"
        f"bl #{copy_one}\n"
        "cbz r0, publish_mailbox\n"
        + load_imm("r0", copied_va)
        + "ldr r1, [r0]\n"
        "adds r1, #1\n"
        "str r1, [r0]\n"
        "publish_mailbox:\n"
        f"add r0, sp, #{DST_PATH_OFF}\n"
        + load_imm("r1", string_vas["mailbox_drop_slash"])
        + "mov r2, r7\n"
        f"bl #{concat}\n"
        f"add r0, sp, #{SRC_PATH_OFF}\n"
        f"add r1, sp, #{DST_PATH_OFF}\n"
        f"bl #{copy_one}\n"
        "cbz r0, publish_skip\n"
        + load_imm("r0", copied_va)
        + "ldr r1, [r0]\n"
        "adds r1, #1\n"
        "str r1, [r0]\n"
        "publish_skip:\n"
        "mov r0, r4\n"
        "mov r1, sp\n"
        + call_iat("FindNextFileW")
        + "cmp r0, #0\n"
        "bne publish_next\n"
        "mov r0, r4\n"
        + call_iat("FindClose")
        + "publish_done:\n"
        f"add.w sp, sp, #{PUBLISH_STACK}\n"
        "add sp, #4\n"
        "pop {r4, r5, r6, r7, pc}\n"
    )

    # set_aumid(wchar* value or 0 to restore saved)
    set_aumid = cave.va
    cave.emit_asm(
        "push {r4, r5, lr}\n"
        "sub sp, #12\n"
        "mov r5, r0\n"
        + load_imm("r0", HKEY_LOCAL_MACHINE)
        + load_imm("r1", string_vas["aumid_key"])
        + "movs r2, #0\n"
        + load_imm("r3", KEY_WRITE)
        + "mov r4, sp\n"
        "str r4, [sp]\n"
        + call_iat("RegCreateKeyExW")
        + "add sp, #12\n"
        "pop {r4, r5, pc}\n"
    )

    # The CreateKeyEx path above is incomplete (too many stdcall args). Replace with a
    # dedicated helper assembled below and jump over the stub if needed.
    # We'll emit a correct helper and ignore the stub by overwriting later if assembly succeeded.
    # To keep the cave honest, assemble the real helper now and record its VA.
    set_aumid = cave.va
    # RegCreateKeyExW(hKey, lpSubKey, Reserved, lpClass, dwOptions, samDesired,
    #                 lpSecurity, phkResult, lpdwDisposition)
    cave.emit_asm(
        "push {r4, r5, r6, lr}\n"
        "sub sp, #32\n"
        "mov r5, r0\n"
        + load_imm("r0", HKEY_LOCAL_MACHINE)
        + load_imm("r1", string_vas["aumid_key"])
        + "movs r2, #0\n"
        "movs r3, #0\n"
        "movs r4, #0\n"
        "str r4, [sp]\n"  # dwOptions
        + load_imm("r4", KEY_WRITE)
        + "str r4, [sp, #4]\n"
        "movs r4, #0\n"
        "str r4, [sp, #8]\n"
        "add r4, sp, #20\n"
        "str r4, [sp, #12]\n"
        "add r4, sp, #24\n"
        "str r4, [sp, #16]\n"
        + call_iat("RegCreateKeyExW")
        + "cmp r0, #0\n"
        "bne set_aumid_done\n"
        "ldr r6, [sp, #20]\n"
        "cbz r5, set_aumid_close\n"
        "mov r0, r5\n"
        "movs r1, #0\n"
        "aumid_len:\n"
        "ldrh r2, [r0]\n"
        "adds r0, #2\n"
        "adds r1, #2\n"
        "cmp r2, #0\n"
        "bne aumid_len\n"
        "mov r0, r6\n"
        + load_imm("r1", string_vas["aumid_value"])
        + "movs r2, #0\n"
        + f"movs r3, #{REG_SZ}\n"
        "str r5, [sp]\n"
        "str r1, [sp, #4]\n"  # overwritten immediately; keep stack slots
        "mov r1, r5\n"  # wait, RegSetValueExW wants value name in r1
        # Re-do the call cleanly:
        "mov r0, r6\n"
        + load_imm("r1", string_vas["aumid_value"])
        + "movs r2, #0\n"
        + f"movs r3, #{REG_SZ}\n"
        "str r5, [sp]\n"
        # cbData includes the terminating NUL. Recompute quickly from r5.
        "mov r4, r5\n"
        "movs r12, #0\n"
        "aumid_bytes:\n"
        "ldrh r2, [r4]\n"
        "adds r4, #2\n"
        "add r12, r12, #2\n"
        "cmp r2, #0\n"
        "bne aumid_bytes\n"
        "str r12, [sp, #4]\n"
        "movs r2, #0\n"
        + call_iat("RegSetValueExW")
        + "set_aumid_close:\n"
        "mov r0, r6\n"
        + call_iat("RegCloseKey")
        + "set_aumid_done:\n"
        "add sp, #32\n"
        "pop {r4, r5, r6, pc}\n"
    )

    write_ascii = cave.va
    cave.emit_asm(
        "push {r4, r5, r6, lr}\n"
        "sub sp, #8\n"
        "mov r5, r0\n"
        "mov r2, r5\n"
        "write_ascii_len:\n"
        "ldrb r3, [r2]\n"
        "cbz r3, write_ascii_got\n"
        "adds r2, #1\n"
        "b write_ascii_len\n"
        "write_ascii_got:\n"
        "subs r6, r2, r5\n"
        "beq write_ascii_done\n"
        + load_imm("r0", log_handle_va)
        + "ldr r0, [r0]\n"
        "cmp r0, #0\n"
        "beq write_ascii_done\n"
        "mov r1, r5\n"
        "mov r2, r6\n"
        "add r3, sp, #4\n"
        "movs r4, #0\n"
        "str r4, [sp]\n"
        + load_imm("r12", writefile_ptr_va)
        + "ldr r12, [r12]\n"
        "cmp r12, #0\n"
        "beq write_ascii_done\n"
        "blx r12\n"
        "write_ascii_done:\n"
        "add sp, #8\n"
        "pop {r4, r5, r6, pc}\n"
    )

    write_hex32 = cave.va
    cave.emit_asm(
        "push {r4, r5, r6, lr}\n"
        "sub sp, #16\n"
        "mov r4, r0\n"
        "movs r5, #8\n"
        "add r6, sp, #8\n"
        "write_hex32_loop:\n"
        "mov r0, r4\n"
        "lsrs r0, r0, #28\n"
        + load_imm("r1", string_vas["hexdigits"])
        + "ldrb r0, [r1, r0]\n"
        "strb r0, [r6]\n"
        "adds r6, #1\n"
        "lsls r4, r4, #4\n"
        "subs r5, #1\n"
        "bne write_hex32_loop\n"
        "movs r0, #0\n"
        "strb r0, [r6]\n"
        "add r0, sp, #8\n"
        f"bl #{write_ascii}\n"
        "add sp, #16\n"
        "pop {r4, r5, r6, pc}\n"
    )

    write_hex8 = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        "sub sp, #8\n"
        "mov r4, r0\n"
        "lsrs r0, r4, #4\n"
        + load_imm("r1", string_vas["hexdigits"])
        + "ldrb r0, [r1, r0]\n"
        "strb r0, [sp]\n"
        "movs r0, #0x0f\n"
        "ands r0, r4\n"
        + load_imm("r1", string_vas["hexdigits"])
        + "ldrb r0, [r1, r0]\n"
        "strb r0, [sp, #1]\n"
        "movs r0, #0\n"
        "strb r0, [sp, #2]\n"
        "mov r0, sp\n"
        f"bl #{write_ascii}\n"
        "add sp, #8\n"
        "pop {r4, pc}\n"
    )

    write_log = cave.va
    cave.emit_asm(
        "push {r4, r5, lr}\n"
        "sub sp, #20\n"
        + load_imm("r0", string_vas["log_path"])
        + load_imm("r1", GENERIC_WRITE)
        + f"movs r2, #{FILE_SHARE_ALL}\n"
        "movs r3, #0\n"
        + f"movs r4, #{CREATE_ALWAYS}\n"
        "str r4, [sp]\n"
        + f"movs r4, #{FILE_ATTRIBUTE_NORMAL}\n"
        "str r4, [sp, #4]\n"
        "movs r4, #0\n"
        "str r4, [sp, #8]\n"
        + call_iat("CreateFileW")
        + "adds r1, r0, #1\n"
        "beq write_log_done\n"
        + store_word(log_handle_va)
        + load_imm("r0", string_vas["log_worker"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", modern_va)
        + "ldr r0, [r0]\n"
        "adds r0, #0x30\n"
        "strb.w r0, [sp, #12]\n"
        "movs r1, #0\n"
        "strb.w r1, [sp, #13]\n"
        "add r0, sp, #12\n"
        f"bl #{write_ascii}\n"
        + load_imm("r0", string_vas["log_local_err"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", local_err_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex32}\n"
        + load_imm("r0", string_vas["log_local_byte"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", local_byte_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex8}\n"
        + load_imm("r0", string_vas["log_mailbox_err"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", mailbox_err_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex32}\n"
        + load_imm("r0", string_vas["log_mailbox_byte"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", mailbox_byte_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex8}\n"
        + load_imm("r0", string_vas["log_find_err"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", find_err_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex32}\n"
        + load_imm("r0", string_vas["log_seen"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", seen_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex32}\n"
        + load_imm("r0", string_vas["log_copied"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", copied_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex32}\n"
        + load_imm("r0", string_vas["log_copy_err"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", copy_err_va)
        + "ldr r0, [r0]\n"
        f"bl #{write_hex32}\n"
        + load_imm("r0", string_vas["log_end"])
        + f"bl #{write_ascii}\n"
        + load_imm("r0", log_handle_va)
        + "ldr r0, [r0]\n"
        + call_iat("CloseHandle")
        + "movs r0, #0\n"
        + store_word(log_handle_va)
        + "write_log_done:\n"
        "add sp, #20\n"
        "pop {r4, r5, pc}\n"
    )

    worker_wait = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        + load_imm("r0", wake_event_va)
        + "ldr r0, [r0]\n"
        "cmp r0, #0\n"
        "beq wait_fallback\n"
        + load_imm("r1", WORKER_INTERVAL_MS)
        + call_iat("WaitForSingleObject")
        + "cmp r0, #0\n"
        "beq wait_signaled\n"
        "adds r0, #1\n"
        "beq wait_fallback\n"
        "pop {r4, pc}\n"
        "wait_signaled:\n"
        + load_imm("r0", EVENT_COALESCE_MS)
        + call_iat("Sleep")
        + "pop {r4, pc}\n"
        "wait_fallback:\n"
        + load_imm("r0", WORKER_INTERVAL_MS)
        + call_iat("Sleep")
        + "pop {r4, pc}\n"
    )

    worker_sync = (forward["worker_sync"] & ~1) if forward else section_va
    worker_scan = (forward["worker_scan"] & ~1) if forward else section_va
    worker = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        "movs r0, #0\n"
        "movs r1, #0\n"
        "movs r2, #0\n"
        "movs r3, #0\n"
        + call_iat("CreateEventW")
        + store_word(wake_event_va)
        + f"bl #{resolve_writefile}\n"
        f"bl #{resolve_createdirectory}\n"
        f"bl #{resolve_copyfile}\n"
        "worker_loop:\n"
        f"bl #{is_modern}\n"
        "mov r4, r0\n"
        f"bl #{write_log}\n"
        f"bl #{worker_sync}\n"
        "cbz r4, worker_sleep\n"
        f"bl #{publish_drop}\n"
        f"bl #{write_log}\n"
        f"bl #{worker_scan}\n"
        "worker_sleep:\n"
        f"bl #{worker_wait}\n"
        "b worker_loop\n"
    )

    ensure_thread = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        + load_imm("r0", flag_va)
        + "ldr r1, [r0]\n"
        "cbnz r1, thread_done\n"
        "movs r1, #1\n"
        "str r1, [r0]\n"
        "sub sp, #8\n"
        "movs r0, #0\n"
        "movs r1, #0\n"
        + load_imm("r2", worker | 1)
        + "movs r3, #0\n"
        "str r0, [sp]\n"
        "str r0, [sp, #4]\n"
        + call_iat("CreateThread")
        + "add sp, #8\n"
        "thread_done:\n"
        "pop {r4, pc}\n"
    )

    pick_needle = cave.va
    cave.emit_asm(
        "push {lr}\n"
        "sub sp, #4\n"
        f"bl #{ensure_thread}\n"
        f"bl #{is_modern}\n"
        "cmp r0, #0\n"
        "beq pick_legacy\n"
        + load_imm("r0", string_vas["modern_family"])
        + "add sp, #4\n"
        "pop {pc}\n"
        "pick_legacy:\n"
        + load_imm("r0", string_vas["legacy"])
        + "add sp, #4\n"
        "pop {pc}\n"
    )

    cave.align4()
    filter_va = cave.va
    relocated = relocate_filter(
        original_filter,
        IMAGE_BASE + FILTER_RVA,
        filter_va,
        pick_needle,
    )
    cave.emit(relocated)

    trampoline = cave.va
    stolen = assemble(
        "push {r0, r1, r2, r3, lr}\n"
        "sub sp, #4\n"
        f"bl #{ensure_thread}\n"
        "add sp, #4\n"
        "pop {r0, r1, r2, r3, lr}\n"
        "push.w {r4, fp, lr}\n"
        "add.w fp, sp, #4\n"
        f"b.w #{IMAGE_BASE + GET_SVC_RVA + 8}\n",
        trampoline,
    )
    cave.emit(stolen)

    cave.align4()
    # Signal before the original function, which queues events only for registered RPC clients.
    raise_event_hook = cave.va
    cave.emit_asm(
        "push {r0, r1, r2, r3, r4, lr}\n"
        + load_imm("r0", modern_va)
        + "ldr r0, [r0]\n"
        "cmp r0, #0\n"
        "beq raise_event_done\n"
        + load_imm("r0", wake_event_va)
        + "ldr r0, [r0]\n"
        "cmp r0, #0\n"
        "beq raise_event_done\n"
        + call_iat("GetLastError")
        + "mov r4, r0\n"
        + load_imm("r0", wake_event_va)
        + "ldr r0, [r0]\n"
        + call_iat("SetEvent")
        + "mov r0, r4\n"
        + call_iat("SetLastError")
        + "raise_event_done:\n"
        "pop {r0, r1, r2, r3, r4, lr}\n"
        "push.w {r4, r5, r6, r7, r8, sb, sl, fp, lr}\n"
        "add.w fp, sp, #0x1c\n"
        f"b.w #{IMAGE_BASE + RAISE_EVENT_RVA + 8}\n"
    )

    cave.align4()
    initialize_api = cave.va
    initialization = "push {r4, lr}\n" + load_imm("r4", api_va)
    for index, name in enumerate(EVENT_IMPORTS):
        initialization += (
            load_imm("r0", iat[name])
            + "ldr r0, [r0]\n"
            + f"str.w r0, [r4, #{index * 4}]\n"
        )
    for index, function in enumerate((is_modern, set_aumid), start=len(EVENT_IMPORTS)):
        initialization += load_imm("r0", function | 1) + f"str.w r0, [r4, #{index * 4}]\n"
    initialization += "pop {r4, pc}\n"
    cave.emit_asm(initialization)

    def target(name: str) -> int:
        return (forward[name] & ~1) if forward else section_va

    actual_worker_sync = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        f"bl #{initialize_api}\n"
        + load_imm("r1", (IMAGE_BASE + PLAY_SOUND_RVA) | 1)
        + load_imm("r0", api_va)
        + f"bl #{target('ng_sound_start')}\n"
        "mov r1, r4\n"
        + load_imm("r0", api_va)
        + f"bl #{target('ng_sync_mode')}\n"
        "pop {r4, pc}\n"
    )

    actual_worker_scan = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        f"bl #{initialize_api}\n"
        + load_imm("r0", api_va)
        + f"bl #{target('ng_scan')}\n"
        "pop {r4, pc}\n"
    )

    trigger_hook = cave.va
    cave.emit_asm(
        "push {r4, lr}\n"
        "mov r4, r0\n"
        f"bl #{ensure_thread}\n"
        f"bl #{initialize_api}\n"
        "mov r1, r4\n"
        + load_imm("r0", api_va)
        + f"bl #{target('ng_route_trigger')}\n"
        "pop {r4, pc}\n"
    )

    launch_hook = cave.va
    cave.emit_asm(
        "push {r4, r5, r6, lr}\n"
        "sub sp, #8\n"
        "mov r4, r0\n"
        "mov r5, r1\n"
        "mov r6, r2\n"
        f"bl #{initialize_api}\n"
        "mov r1, r4\n"
        "mov r2, r5\n"
        "mov r3, r6\n"
        + load_imm("r12", (IMAGE_BASE + LAUNCH_APP_RVA) | 1)
        + "str r12, [sp]\n"
        + load_imm("r0", api_va)
        + f"bl #{target('ng_launch')}\n"
        "add sp, #8\n"
        "pop {r4, r5, r6, pc}\n"
    )

    handwritten_size = cave.va - section_va
    while cave.va & 15:
        cave.emit(b"\x00")
    events = load_events()
    events_va = cave.emit(relocate_events(events, cave.va))

    labels = {
        "filter": filter_va | 1,
        "trampoline": trampoline | 1,
        "is_modern": is_modern | 1,
        "worker": worker | 1,
        "worker_sync": actual_worker_sync | 1,
        "worker_scan": actual_worker_scan | 1,
        "trigger_hook": trigger_hook | 1,
        "launch_hook": launch_hook | 1,
        "raise_event_hook": raise_event_hook | 1,
        "events": events_va,
        "handwritten_size": handwritten_size,
    }
    for name, offset in events["exports"].items():
        labels[name] = events_va + offset
    return cave.blob(), labels


def patch(original: bytes) -> bytes:
    digest = sha256(original)
    if digest != ORIGINAL_SHA256:
        raise RuntimeError(f"unexpected NokCgSvc hash {digest}")

    pe = pefile.PE(data=original)
    iat = iat_map(pe)
    needed = [
        "CreateFileW",
        "ReadFile",
        "CloseHandle",
        "FindFirstFileW",
        "FindNextFileW",
        "FindClose",
        "CreateThread",
        "Sleep",
        "CreateEventW",
        "SetEvent",
        "WaitForSingleObject",
        "SetLastError",
        "GetProcAddress",
        "LoadLibraryExW",
        "GetLastError",
        "_wmkdir",
        "RegCreateKeyExW",
        "RegSetValueExW",
        "RegCloseKey",
        *EVENT_IMPORTS,
    ]
    missing = [name for name in needed if name not in iat]
    if missing:
        raise RuntimeError("missing imports: " + ", ".join(missing))

    if pe.get_data(PLAY_SOUND_RVA, len(PLAY_SOUND_PROLOGUE)) != PLAY_SOUND_PROLOGUE:
        raise RuntimeError("unexpected PlaySound prologue")

    data = bytearray(original)
    grow_headers(data)
    filter_off = rva_to_off_after_grow(bytes(data), FILTER_RVA)
    original_filter = bytes(data[filter_off : filter_off + FILTER_SIZE])

    sect_align = pe.OPTIONAL_HEADER.SectionAlignment
    new_va = align(pe.OPTIONAL_HEADER.SizeOfImage, sect_align)
    payload, labels = build_cave(IMAGE_BASE + new_va, original_filter, iat)
    append_section(data, payload, new_va)

    for rva in VTABLE_RVAS:
        off = rva_to_off_after_grow(bytes(data), rva)
        current = struct.unpack_from("<I", data, off)[0]
        if current != ((IMAGE_BASE + FILTER_RVA) | 1):
            raise RuntimeError(f"vtable {rva:#x} is {current:#x}, expected filter")
        struct.pack_into("<I", data, off, labels["filter"])

    get_off = rva_to_off_after_grow(bytes(data), GET_SVC_RVA)
    hook = assemble(
        f"ldr.w pc, [pc]\n"
        f".word {labels['trampoline']}",
        IMAGE_BASE + GET_SVC_RVA,
    )
    # Keystone may not accept .word; emit the jump by hand if needed.
    if len(hook) < 8:
        tramp = labels["trampoline"]
        hook = assemble("ldr.w pc, [pc, #-0]", IMAGE_BASE + GET_SVC_RVA)
        # Fall back to a literal jump sequence.
        hook = b"\xdf\xf8\x00\xf0" + struct.pack("<I", tramp)
    data[get_off : get_off + 8] = hook[:8]

    event_off = rva_to_off_after_grow(bytes(data), RAISE_EVENT_RVA)
    if bytes(data[event_off : event_off + 8]) != RAISE_EVENT_PROLOGUE:
        raise RuntimeError("unexpected RaiseDeviceHubEvent prologue")
    data[event_off : event_off + 8] = (
        b"\xdf\xf8\x00\xf0" + struct.pack("<I", labels["raise_event_hook"])
    )

    redirects = [(TRIGGER_CALL_RVA, TRIGGER_THUNK_RVA, labels["trigger_hook"])]
    redirects.extend(
        (rva, LAUNCH_APP_RVA, labels["launch_hook"]) for rva in LEGACY_LAUNCH_CALL_RVAS
    )
    for rva, expected, replacement in redirects:
        off = rva_to_off_after_grow(bytes(data), rva)
        address = IMAGE_BASE + rva
        if bytes(data[off : off + 4]) != encode_thumb_wide_branch(address, IMAGE_BASE + expected, "bl"):
            raise RuntimeError(f"unexpected call at {address:#x}")
        data[off : off + 4] = encode_thumb_wide_branch(address, replacement & ~1, "bl")

    events = load_events()
    extra = [
        (labels["events"] - IMAGE_BASE + offset, kind)
        for offset, kind in events["relocations"]
    ]
    add_runtime_relocs(data, new_va, labels["handwritten_size"], extra)
    return bytes(data)


def decode_movw_movt(hw1: int, hw2: int) -> tuple[int, int] | None:
    if (hw1 & 0xFBF0) not in (0xF240, 0xF2C0):
        return None
    immediate = ((hw1 & 0xF) << 12) | (((hw1 >> 10) & 1) << 11) | (((hw2 >> 12) & 7) << 8) | (hw2 & 0xFF)
    register = (hw2 >> 8) & 0xF
    return register, immediate


def collect_ngsvc_mov32(data: bytes, section_rva: int, section_size: int, image_size: int) -> list[int]:
    offset = rva_to_off_after_grow(data, section_rva)
    blob = data[offset : offset + section_size]
    sites: list[int] = []
    index = 0
    while index + 8 <= len(blob):
        first = decode_movw_movt(*struct.unpack_from("<HH", blob, index))
        second = decode_movw_movt(*struct.unpack_from("<HH", blob, index + 4))
        if (
            first
            and second
            and (struct.unpack_from("<H", blob, index)[0] & 0xFBF0) == 0xF240
            and (struct.unpack_from("<H", blob, index + 4)[0] & 0xFBF0) == 0xF2C0
            and first[0] == second[0]
        ):
            value = (second[1] << 16) | first[1]
            if IMAGE_BASE <= value < IMAGE_BASE + image_size:
                sites.append(section_rva + index)
            index += 8
            continue
        index += 2
    return sites


def existing_relocs(pe: pefile.PE) -> list[tuple[int, int]]:
    found: list[tuple[int, int]] = []
    for block in pe.DIRECTORY_ENTRY_BASERELOC:
        for entry in block.entries:
            if entry.type:
                found.append((entry.rva, entry.type))
    return found


def encode_relocs(entries: list[tuple[int, int]]) -> bytes:
    grouped: dict[int, list[tuple[int, int]]] = {}
    for rva, kind in sorted(set(entries)):
        grouped.setdefault(rva & ~0xFFF, []).append((rva, kind))
    blob = bytearray()
    for page, items in grouped.items():
        words = [((kind & 0xF) << 12) | (rva & 0xFFF) for rva, kind in items]
        if len(words) % 2:
            words.append(0)
        block_size = 8 + 2 * len(words)
        blob.extend(struct.pack("<II", page, block_size))
        for word in words:
            blob.extend(struct.pack("<H", word))
    return bytes(blob)


def section_table(data: bytes) -> tuple[int, int, int]:
    e_lfanew = struct.unpack_from("<I", data, 0x3C)[0]
    nsec = struct.unpack_from("<H", data, e_lfanew + 6)[0]
    opt_size = struct.unpack_from("<H", data, e_lfanew + 20)[0]
    return e_lfanew, opt_size, e_lfanew + 24 + opt_size


def find_section(data: bytes, name: bytes) -> tuple[int, int, int, int, int]:
    _, _, table = section_table(data)
    nsec = struct.unpack_from("<H", data, struct.unpack_from("<I", data, 0x3C)[0] + 6)[0]
    for index in range(nsec):
        header = table + index * 40
        raw_name = data[header : header + 8].split(b"\x00", 1)[0]
        if raw_name == name:
            vsize, va, raw_size, raw = struct.unpack_from("<IIII", data, header + 8)
            return header, va, vsize, raw, raw_size
    raise RuntimeError(f"section {name!r} missing")


def add_runtime_relocs(
    data: bytearray,
    section_rva: int,
    section_size: int,
    compiled_relocations: list[tuple[int, int]] | None = None,
) -> None:
    pe = pefile.PE(data=bytes(data))
    image_size = pe.OPTIONAL_HEADER.SizeOfImage
    extra = [
        (GET_SVC_RVA + 4, IMAGE_REL_BASED_HIGHLOW),
        (RAISE_EVENT_RVA + 4, IMAGE_REL_BASED_HIGHLOW),
    ]
    extra.extend(
        (rva, IMAGE_REL_BASED_ARM_MOV32)
        for rva in collect_ngsvc_mov32(bytes(data), section_rva, section_size, image_size)
    )
    extra.extend(compiled_relocations or [])
    blob = encode_relocs(existing_relocs(pe) + extra)
    header, va, vsize, raw, raw_size = find_section(bytes(data), b".reloc")
    file_align = pe.OPTIONAL_HEADER.FileAlignment
    needed_raw = align(len(blob), file_align)
    if needed_raw > raw_size:
        insert_at = raw + raw_size
        growth = needed_raw - raw_size
        data[insert_at:insert_at] = b"\x00" * growth
        _, _, table = section_table(bytes(data))
        nsec = struct.unpack_from("<H", data, struct.unpack_from("<I", data, 0x3C)[0] + 6)[0]
        for index in range(nsec):
            other = table + index * 40
            pointer = struct.unpack_from("<I", data, other + 20)[0]
            if pointer >= insert_at:
                struct.pack_into("<I", data, other + 20, pointer + growth)
        raw_size = needed_raw
        header, va, vsize, raw, _ = find_section(bytes(data), b".reloc")

    next_va = None
    _, _, table = section_table(bytes(data))
    nsec = struct.unpack_from("<H", data, struct.unpack_from("<I", data, 0x3C)[0] + 6)[0]
    for index in range(nsec):
        other_va = struct.unpack_from("<I", data, table + index * 40 + 12)[0]
        if other_va > va and (next_va is None or other_va < next_va):
            next_va = other_va
    if next_va is not None and va + len(blob) > next_va:
        raise RuntimeError("reloc table grew into the next section")

    data[raw : raw + raw_size] = blob + b"\x00" * (raw_size - len(blob))
    struct.pack_into("<I", data, header + 8, len(blob))
    struct.pack_into("<I", data, header + 16, raw_size)
    e_lfanew = struct.unpack_from("<I", data, 0x3C)[0]
    reloc_dir = e_lfanew + 24 + 96 + 5 * 8
    struct.pack_into("<II", data, reloc_dir, va, len(blob))


def verify(patched: bytes) -> None:
    pe = pefile.PE(data=patched)
    names = [s.Name.split(b"\x00", 1)[0] for s in pe.sections]
    if SECTION_NAME not in names:
        raise RuntimeError("patched image is missing .ngsvc")
    data = patched
    for rva in VTABLE_RVAS:
        off = pe.get_offset_from_rva(rva)
        target = struct.unpack_from("<I", data, off)[0]
        if target & 1 == 0:
            raise RuntimeError("filter vtable is not Thumb")
    relocs = {
        entry.rva: entry.type
        for block in pe.DIRECTORY_ENTRY_BASERELOC
        for entry in block.entries
        if entry.type
    }
    if relocs.get(GET_SVC_RVA + 4) != IMAGE_REL_BASED_HIGHLOW:
        raise RuntimeError("GET_SVC trampoline is missing a HIGHLOW reloc")
    if relocs.get(RAISE_EVENT_RVA + 4) != IMAGE_REL_BASED_HIGHLOW:
        raise RuntimeError("RaiseDeviceHubEvent hook is missing a HIGHLOW reloc")
    section = next(s for s in pe.sections if s.Name.startswith(SECTION_NAME))
    mov32 = collect_ngsvc_mov32(
        patched,
        section.VirtualAddress,
        section.Misc_VirtualSize,
        pe.OPTIONAL_HEADER.SizeOfImage,
    )
    missing = [hex(rva) for rva in mov32 if relocs.get(rva) != IMAGE_REL_BASED_ARM_MOV32]
    if missing:
        raise RuntimeError("missing .ngsvc relocs: " + ", ".join(missing[:8]))
    print("patched sections:", b", ".join(names).decode())
    print("ngsvc relocs", len(mov32))
    print("SizeOfImage", hex(pe.OPTIONAL_HEADER.SizeOfImage))
    print("sha256", sha256(patched))


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--source",
        default=r"C:\oemsvc\Service\Update2\NokCgSvc.dll",
    )
    parser.add_argument(
        "--out",
        default=str(Path.cwd() / "artifacts" / "NokCgSvc.patched.dll"),
    )
    args = parser.parse_args()
    source = Path(args.source)
    original = source.read_bytes()
    patched = patch(original)
    verify(patched)
    out = Path(args.out)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_bytes(patched)
    print("wrote", out)


if __name__ == "__main__":
    main()
