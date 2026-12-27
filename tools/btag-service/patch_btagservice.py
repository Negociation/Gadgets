# Builds a local patched copy of the Windows 10 Mobile Hands-Free service.
# Does not write to the phone.
from __future__ import annotations

import argparse
import base64
import hashlib
import json
import struct
from pathlib import Path

import pefile

ORIGINAL_SHA256 = "66730EA3AAF0FF90F90462F191F3F5FA9F6F4B5DA3A3D2D03E312F93BCD8F4C2"
IMAGE_BASE = 0x10000000
ARM_MACHINE = 0x1C4
COMMAND_CALL = 0x13CF0
ORIGINAL_COMMAND = 0xB464
SEND_RESPONSE = 0x13D28
STATE_CALLS = (0x10B8C, 0x10E54, 0x1107E)
ORIGINAL_STATE = 0x10A88
RESPONSE_STATE_OFFSET = 0x648
HIGHLOW = 3
ARM_MOV32 = 7
BLOB = Path(__file__).resolve().with_name("btag_battery.json")
IMPORTS = (
    "CreateFileW", "ReadFile", "WriteFile", "CloseHandle",
    "RegOpenKeyExW", "RegQueryValueExW", "RegCloseKey",
    "GetLastError", "SetLastError",
)
SECTION_CODE = 0xE0000020
SECTION_READ_DATA = 0x40000040


def align(value: int, boundary: int) -> int:
    return (value + boundary - 1) & ~(boundary - 1)


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest().upper()


def branch(address: int, target: int, link: bool = True) -> bytes:
    target &= ~1
    offset = target - (address + 4)
    if target & 1 or not -(1 << 24) <= offset < (1 << 24):
        raise RuntimeError(f"branch at {address:#x} cannot reach {target:#x}")
    value = offset & ((1 << 25) - 1)
    sign = (value >> 24) & 1
    i1 = (value >> 23) & 1
    i2 = (value >> 22) & 1
    j1 = 1 ^ i1 ^ sign
    j2 = 1 ^ i2 ^ sign
    hw1 = 0xF000 | (sign << 10) | ((value >> 12) & 0x3FF)
    hw2 = (0xD000 if link else 0x9000) | (j1 << 13) | (j2 << 11) | ((value >> 1) & 0x7FF)
    return struct.pack("<HH", hw1, hw2)


def move_wide(register: int, immediate: int, top: bool) -> bytes:
    hw1 = (0xF2C0 if top else 0xF240) | ((immediate >> 12) & 15) | (((immediate >> 11) & 1) << 10)
    hw2 = (((immediate >> 8) & 7) << 12) | (register << 8) | (immediate & 0xFF)
    return struct.pack("<HH", hw1, hw2)


def decode_move(hw1: int, hw2: int) -> int:
    return ((hw1 & 15) << 12) | (((hw1 >> 10) & 1) << 11) | (((hw2 >> 12) & 7) << 8) | (hw2 & 0xFF)


class Code:
    def __init__(self, base: int):
        self.base = base
        self.data = bytearray()
        self.labels: dict[str, int] = {}
        self.fixups: list[tuple[int, str, bool]] = []
        self.relocations: list[tuple[int, int]] = []

    @property
    def va(self) -> int:
        return self.base + len(self.data)

    def emit(self, data: bytes) -> None:
        self.data.extend(data)

    def half(self, value: int) -> None:
        self.emit(struct.pack("<H", value))

    def label(self, name: str) -> None:
        self.labels[name] = self.va

    def call(self, target: int | str, link: bool = True) -> None:
        if isinstance(target, str):
            self.fixups.append((len(self.data), target, link))
            self.emit(b"\x00" * 4)
        else:
            self.emit(branch(self.va, target, link))

    def load(self, register: int, value: int) -> None:
        self.relocations.append((self.va - IMAGE_BASE, ARM_MOV32))
        self.emit(move_wide(register, value & 0xFFFF, False))
        self.emit(move_wide(register, value >> 16, True))

    def mov(self, destination: int, source: int) -> None:
        self.half(0x4600 | (source << 3) | destination)

    def compare(self, register: int, value: int) -> None:
        self.half(0x2800 | (register << 8) | value)

    def conditional(self, condition: int, target: str) -> None:
        # Use a 32-bit conditional branch; fixed up later.
        self.fixups.append((len(self.data), target, False))
        self.emit(struct.pack("<HH", 0xF000 | (condition << 6), 0x8000))

    def finish(self) -> None:
        for offset, target, link in self.fixups:
            address = self.base + offset
            hw1, hw2 = struct.unpack_from("<HH", self.data, offset)
            if hw2 == 0x8000 and (hw1 & 0xFBC0) == 0xF000:
                delta = self.labels[target] - (address + 4)
                if not -(1 << 20) <= delta < (1 << 20):
                    raise RuntimeError("conditional branch out of range")
                value = delta & ((1 << 21) - 1)
                sign = (value >> 20) & 1
                j2 = (value >> 19) & 1
                j1 = (value >> 18) & 1
                hw1 |= (sign << 10) | ((value >> 12) & 0x3F)
                hw2 = 0x8000 | (j1 << 13) | (j2 << 11) | ((value >> 1) & 0x7FF)
                self.data[offset:offset + 4] = struct.pack("<HH", hw1, hw2)
            else:
                self.data[offset:offset + 4] = branch(address, self.labels[target], link)

    def align(self, boundary: int = 4) -> None:
        while len(self.data) % boundary:
            self.emit(b"\x00\xbf" if len(self.data) % 2 == 0 else b"\x00")


EQ = 0


def relocate(document: dict, destination: int) -> bytes:
    blob = bytearray(base64.b64decode(document["blob"]))
    delta = destination - document["base"]
    for offset, kind in document["relocations"]:
        if kind == HIGHLOW:
            value = struct.unpack_from("<I", blob, offset)[0]
            struct.pack_into("<I", blob, offset, (value + delta) & 0xFFFFFFFF)
        elif kind == ARM_MOV32:
            hw1, hw2, hw3, hw4 = struct.unpack_from("<HHHH", blob, offset)
            value = (((decode_move(hw3, hw4) << 16) | decode_move(hw1, hw2)) + delta) & 0xFFFFFFFF
            blob[offset:offset + 4] = move_wide((hw2 >> 8) & 15, value & 0xFFFF, False)
            blob[offset + 4:offset + 8] = move_wide((hw4 >> 8) & 15, value >> 16, True)
        else:
            raise RuntimeError(f"unsupported relocation {kind}")
    return bytes(blob)


def build_code(section_va: int, imports: dict[str, int], document: dict) -> Code:
    # Two passes place the compiled module after the handwritten hooks.
    first = _build_code(section_va, imports, document, None)
    second = _build_code(section_va, imports, document, first.labels)
    if first.labels != second.labels:
        raise RuntimeError("patch layout changed between assembly passes")
    return second


def _build_code(section_va: int, imports: dict[str, int], document: dict, forward: dict[str, int] | None) -> Code:
    c = Code(section_va)

    c.label("strings")
    strings = {}
    for name, text in (
        ("apple", b"+XAPL=iPhone,2\x00"),
        ("bind_supported", b"+BIND: (2)\x00"),
        ("bind_enabled", b"+BIND: 2,1\x00"),
    ):
        c.align()
        strings[name] = c.va
        c.emit(text)
    c.align()
    api = c.va
    c.emit(b"\x00" * (4 * len(IMPORTS)))

    def target(name: str) -> int:
        return forward[name] if forward else section_va

    # push {r4, lr}; pop {r4, pc}
    c.label("initialize")
    c.half(0xB510)
    c.load(4, api)
    for index, name in enumerate(IMPORTS):
        c.load(0, imports[name])
        c.half(0x6800)                    # ldr r0, [r0]
        c.half(0x6000 | (index << 6) | (4 << 3))  # str r0, [r4, #index*4]
    c.half(0xBD10)

    # BTAGService uses Control Flow Guard. Calls into its internal functions
    # remain direct branches, because those functions are not indirect-call targets.
    c.label("command")
    c.half(0xB570)                        # push {r4, r5, r6, lr}
    c.mov(4, 0)
    c.mov(5, 1)
    c.call("initialize")
    c.load(0, api)
    c.mov(1, 4)
    c.mov(2, 5)
    c.call(target("ng_command"))
    c.compare(0, 0)
    c.conditional(EQ, "forward")
    c.compare(0, 1)
    c.conditional(EQ, "ok")
    c.compare(0, 2)
    c.conditional(EQ, "error")
    c.compare(0, 3)
    c.conditional(EQ, "apple")
    c.compare(0, 4)
    c.conditional(EQ, "bind_supported")
    c.compare(0, 5)
    c.conditional(EQ, "bind_enabled")

    c.label("forward")
    c.mov(0, 4)
    c.mov(1, 5)
    c.call(IMAGE_BASE + ORIGINAL_COMMAND)
    c.mov(6, 0)
    c.load(0, api)
    c.mov(1, 4)
    c.mov(2, 5)
    c.call(target("ng_after_command"))
    c.mov(0, 6)
    c.half(0xBD70)                        # pop {r4, r5, r6, pc}

    for name, value in (("ok", 2), ("error", 1)):
        c.label(name)
        c.half(0x2000 | value)            # movs r0, #value
        # str.w r0, [r4, #0x648]
        c.emit(struct.pack("<HH", 0xF8C4, RESPONSE_STATE_OFFSET))
        c.half(0xBD70)

    for name in ("apple", "bind_supported", "bind_enabled"):
        c.label(name)
        c.load(1, strings[name])
        c.mov(0, 4)
        c.call(IMAGE_BASE + SEND_RESPONSE)
        c.half(0xBD70)

    c.label("state")
    c.half(0xB570)
    c.mov(4, 0)
    c.mov(5, 1)
    c.call("initialize")
    c.load(0, api)
    c.mov(1, 4)
    c.mov(2, 5)
    c.call(target("ng_state"))
    c.mov(0, 4)
    c.mov(1, 5)
    c.emit(struct.pack("<HH", 0xE8BD, 0x4070))  # pop.w {r4, r5, r6, lr}
    c.call(IMAGE_BASE + ORIGINAL_STATE, link=False)

    c.align(16)
    compiled_va = c.va
    c.emit(relocate(document, compiled_va))
    for offset, kind in document["relocations"]:
        c.relocations.append((compiled_va - IMAGE_BASE + offset, kind))
    for name, offset in document["exports"].items():
        c.labels[name] = (compiled_va + offset) & ~1
    c.finish()
    return c


def encode_relocations(entries: list[tuple[int, int]]) -> bytes:
    pages: dict[int, list[tuple[int, int]]] = {}
    for rva, kind in sorted(set(entries)):
        pages.setdefault(rva & ~0xFFF, []).append((rva, kind))
    result = bytearray()
    for page, items in pages.items():
        words = [(kind << 12) | (rva & 0xFFF) for rva, kind in items]
        if len(words) % 2:
            words.append(0)
        result.extend(struct.pack("<II", page, 8 + 2 * len(words)))
        result.extend(struct.pack("<" + "H" * len(words), *words))
    return bytes(result)


def append_section(data: bytearray, name: bytes, payload: bytes, characteristics: int) -> int:
    pe = pefile.PE(data=bytes(data))
    e = pe.DOS_HEADER.e_lfanew
    opt = e + 24
    file_align = pe.OPTIONAL_HEADER.FileAlignment
    section_align = pe.OPTIONAL_HEADER.SectionAlignment
    va = align(pe.OPTIONAL_HEADER.SizeOfImage, section_align)
    header = pe.sections[-1].get_file_offset() + 40
    if header + 40 > pe.OPTIONAL_HEADER.SizeOfHeaders:
        raise RuntimeError("no space for a new section header")
    raw = align(len(data), file_align)
    data.extend(b"\x00" * (raw - len(data)))
    raw_size = align(len(payload), file_align)
    data.extend(payload)
    data.extend(b"\x00" * (raw_size - len(payload)))
    data[header:header + 40] = struct.pack(
        "<8sIIIIIIHHI", name.ljust(8, b"\x00"), len(payload), va,
        raw_size, raw, 0, 0, 0, 0, characteristics,
    )
    struct.pack_into("<H", data, e + 6, pe.FILE_HEADER.NumberOfSections + 1)
    struct.pack_into("<I", data, opt + 56, align(va + len(payload), section_align))
    pe.close()
    return va


def patch(original: bytes) -> bytes:
    digest = sha256(original)
    if digest != ORIGINAL_SHA256:
        raise RuntimeError(f"unexpected BTAGService hash {digest}")
    pe = pefile.PE(data=original)
    if pe.FILE_HEADER.Machine != ARM_MACHINE or pe.OPTIONAL_HEADER.ImageBase != IMAGE_BASE:
        raise RuntimeError("unexpected BTAGService architecture")
    if len(original) != max(s.PointerToRawData + s.SizeOfRawData for s in pe.sections):
        raise RuntimeError("unexpected data after the last section")

    document = json.loads(BLOB.read_text(encoding="utf-8"))
    source = BLOB.with_suffix(".c")
    if source.exists():
        current = sha256(source.read_bytes().replace(b"\r\n", b"\n"))
        if current != document["sourceSha256"]:
            raise RuntimeError("btag_battery.json is out of date; run build_btag_battery.py")

    imports = {
        item.name.decode(): item.address
        for entry in pe.DIRECTORY_ENTRY_IMPORT
        for item in entry.imports
        if item.name
    }
    missing = [name for name in IMPORTS if name not in imports]
    if missing:
        raise RuntimeError("missing imports: " + ", ".join(missing))

    data = bytearray(original)
    new_va = align(pe.OPTIONAL_HEADER.SizeOfImage, pe.OPTIONAL_HEADER.SectionAlignment)
    code = build_code(IMAGE_BASE + new_va, imports, document)
    actual = append_section(data, b".ngbtag", bytes(code.data), SECTION_CODE)
    if actual != new_va:
        raise RuntimeError("unexpected patch section address")

    hooks = [(COMMAND_CALL, ORIGINAL_COMMAND, code.labels["command"])]
    hooks.extend((site, ORIGINAL_STATE, code.labels["state"]) for site in STATE_CALLS)
    for site, expected, replacement in hooks:
        offset = pe.get_offset_from_rva(site)
        if bytes(data[offset:offset + 4]) != branch(IMAGE_BASE + site, IMAGE_BASE + expected):
            raise RuntimeError(f"unexpected call at {site:#x}")
        data[offset:offset + 4] = branch(IMAGE_BASE + site, replacement)

    relocations = [
        (entry.rva, entry.type)
        for block in pe.DIRECTORY_ENTRY_BASERELOC
        for entry in block.entries
        if entry.type
    ]
    relocation_data = encode_relocations(relocations + code.relocations)
    relocation_va = append_section(data, b".ngreloc", relocation_data, SECTION_READ_DATA)
    directories = pe.DOS_HEADER.e_lfanew + 24 + 96
    struct.pack_into("<II", data, directories + 5 * 8, relocation_va, len(relocation_data))
    struct.pack_into("<II", data, directories + 4 * 8, 0, 0)
    struct.pack_into("<I", data, pe.DOS_HEADER.e_lfanew + 24 + 64, 0)
    pe.close()
    return bytes(data)


def verify(original: bytes, patched: bytes) -> None:
    before = pefile.PE(data=original)
    after = pefile.PE(data=patched)
    names = [section.Name.rstrip(b"\x00") for section in after.sections]
    if names[-2:] != [b".ngbtag", b".ngreloc"]:
        raise RuntimeError("patched image is missing its sections")

    allowed = {COMMAND_CALL, *STATE_CALLS}
    for section in before.sections:
        start = section.PointerToRawData
        end = start + section.SizeOfRawData
        for offset in range(start, end):
            if original[offset] != patched[offset]:
                rva = section.VirtualAddress + offset - start
                if not any(site <= rva < site + 4 for site in allowed):
                    raise RuntimeError(f"unexpected change at {rva:#x}")

    old_exports = [(e.name, e.address) for e in before.DIRECTORY_ENTRY_EXPORT.symbols]
    new_exports = [(e.name, e.address) for e in after.DIRECTORY_ENTRY_EXPORT.symbols]
    if old_exports != new_exports:
        raise RuntimeError("exports changed")

    relocations = {
        (entry.rva, entry.type)
        for block in after.DIRECTORY_ENTRY_BASERELOC
        for entry in block.entries
        if entry.type
    }
    old_relocations = {
        (entry.rva, entry.type)
        for block in before.DIRECTORY_ENTRY_BASERELOC
        for entry in block.entries
        if entry.type
    }
    if not old_relocations <= relocations:
        raise RuntimeError("original relocations were lost")
    print("patched sha256", sha256(patched))


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", required=True)
    parser.add_argument("--out", required=True)
    args = parser.parse_args()
    source = Path(args.source)
    out = Path(args.out)
    if source.resolve() == out.resolve():
        raise RuntimeError("source and output must be different files")
    original = source.read_bytes()
    patched = patch(original)
    verify(original, patched)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_bytes(patched)
    print("wrote", out)


if __name__ == "__main__":
    main()
