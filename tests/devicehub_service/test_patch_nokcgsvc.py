from __future__ import annotations

import hashlib
import struct
import sys
import unittest
from pathlib import Path

import capstone
import pefile

ROOT = Path(__file__).resolve().parents[2]
PATCHER_DIR = ROOT / "tools" / "devicehub-service"
ORIGINAL = Path(r"C:\oemsvc\Service\Update2\NokCgSvc.dll")
sys.path.insert(0, str(PATCHER_DIR))

import patch_nokcgsvc as patcher  # noqa: E402

IMAGE_REL_BASED_HIGHLOW = 3
IMAGE_REL_BASED_ARM_MOV32 = 7
PATH_CHARS = 260


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest().upper()


def reloc_map(pe: pefile.PE) -> dict[int, int]:
    found: dict[int, int] = {}
    for block in pe.DIRECTORY_ENTRY_BASERELOC:
        for entry in block.entries:
            if entry.type:
                found[entry.rva] = entry.type
    return found


def disassemble(data: bytes, pe: pefile.PE, rva: int, size: int):
    md = capstone.Cs(capstone.CS_ARCH_ARM, capstone.CS_MODE_THUMB)
    offset = pe.get_offset_from_rva(rva)
    return list(md.disasm(data[offset : offset + size], pe.OPTIONAL_HEADER.ImageBase + rva))


def mov32_sites(insns) -> list[int]:
    sites: list[int] = []
    index = 0
    while index < len(insns) - 1:
        first, second = insns[index], insns[index + 1]
        if first.mnemonic == "movw" and second.mnemonic == "movt":
            dest_a = first.op_str.split(",", 1)[0]
            dest_b = second.op_str.split(",", 1)[0]
            if dest_a == dest_b:
                low = int(first.op_str.split("#", 1)[1], 0)
                high = int(second.op_str.split("#", 1)[1], 0)
                value = (high << 16) | low
                image_end = patcher.IMAGE_BASE + 0x200000
                if patcher.IMAGE_BASE <= value < image_end:
                    sites.append(first.address - patcher.IMAGE_BASE)
                index += 2
                continue
        index += 1
    return sites


@unittest.skipUnless(ORIGINAL.is_file(), "live Device Hub dump is required")
class PatchNokCgSvcTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.original = ORIGINAL.read_bytes()
        cls.patched = patcher.patch(cls.original)
        cls.pe = pefile.PE(data=cls.patched)

    def test_original_dump_hash_is_the_live_update2_service(self) -> None:
        self.assertEqual(sha256(self.original), patcher.ORIGINAL_SHA256)

    def test_unknown_hash_is_rejected(self) -> None:
        with self.assertRaises(RuntimeError):
            patcher.patch(self.original + b"\x00")

    def test_relocated_filter_saves_this_before_calling_pick_needle(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        insns = disassemble(self.patched, self.pe, section.VirtualAddress, len(payload))
        filter_rva = None
        for rva in patcher.VTABLE_RVAS:
            offset = self.pe.get_offset_from_rva(rva)
            target = struct.unpack_from("<I", self.patched, offset)[0]
            filter_rva = (target & ~1) - self.pe.OPTIONAL_HEADER.ImageBase
            break
        self.assertIsNotNone(filter_rva)
        body = [insn for insn in insns if insn.address >= self.pe.OPTIONAL_HEADER.ImageBase + filter_rva]
        texts = [f"{insn.mnemonic} {insn.op_str}" for insn in body[:8]]
        joined = " | ".join(texts)
        self.assertIn("mov r5, r0", joined)
        save_at = next(i for i, text in enumerate(texts) if text == "mov r5, r0")
        call_at = next(i for i, text in enumerate(texts) if text.startswith("bl "))
        self.assertLess(save_at, call_at, joined)

    def test_ngsvc_absolute_mov32_loads_have_arm_mov32_relocs(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress,
            section.Misc_VirtualSize,
        )
        sites = mov32_sites(insns)
        self.assertGreater(len(sites), 10)
        relocs = reloc_map(self.pe)
        missing = [hex(rva) for rva in sites if relocs.get(rva) != IMAGE_REL_BASED_ARM_MOV32]
        self.assertEqual(missing, [])

    def test_get_svc_trampoline_literal_has_highlow_reloc(self) -> None:
        relocs = reloc_map(self.pe)
        self.assertEqual(relocs.get(patcher.GET_SVC_RVA + 4), IMAGE_REL_BASED_HIGHLOW)

    def test_device_hub_events_wake_worker_and_preserve_original_function(self) -> None:
        rva = 0x2A484
        hook = disassemble(self.patched, self.pe, rva, 4)[0]
        self.assertEqual(hook.mnemonic, "ldr.w")
        self.assertTrue(hook.op_str.startswith("pc,"))
        target = struct.unpack_from("<I", self.patched, self.pe.get_offset_from_rva(rva + 4))[0]
        self.assertEqual(target & 1, 1)
        self.assertEqual(reloc_map(self.pe).get(rva + 4), IMAGE_REL_BASED_HIGHLOW)

        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        insns = disassemble(
            self.patched, self.pe, section.VirtualAddress, len(payload)
        )
        body = disassemble(
            self.patched,
            self.pe,
            (target & ~1) - self.pe.OPTIONAL_HEADER.ImageBase,
            240,
        )
        end = next(
            i for i, insn in enumerate(body)
            if insn.mnemonic == "b.w"
            and insn.op_str == f"#{self.pe.OPTIONAL_HEADER.ImageBase + rva + 8:#x}"
        )
        body = body[: end + 1]
        self.assertEqual(body[0].mnemonic, "push")
        self.assertIn("push.w {r4, r5, r6, r7, r8, sb, sl, fp, lr}",
                      [f"{i.mnemonic} {i.op_str}" for i in body])
        self.assertIn("add.w fp, sp, #0x1c", [f"{i.mnemonic} {i.op_str}" for i in body])

        def addresses(items):
            values = []
            for first, second in zip(items, items[1:]):
                if first.mnemonic == "movw" and second.mnemonic == "movt":
                    low = int(first.op_str.split("#", 1)[1], 0)
                    high = int(second.op_str.split("#", 1)[1], 0)
                    values.append((high << 16) | low)
            return values

        iat = patcher.iat_map(pefile.PE(data=self.original))
        self.assertIn(iat["SetEvent"], addresses(body))
        self.assertIn(iat["GetLastError"], addresses(body))
        self.assertIn(iat["SetLastError"], addresses(body))
        all_addresses = addresses(insns)
        self.assertIn(iat["CreateEventW"], all_addresses)
        self.assertIn(iat["WaitForSingleObject"], all_addresses)
        self.assertIn(iat["Sleep"], all_addresses)

        installer = (PATCHER_DIR / "setup.ps1").read_text(encoding="utf-8-sig")
        self.assertIn(
            "95B52AB49BE5212D5E3243B4AA90D1998CFED3D396E9088CA0E413CEDEB0A5E6",
            installer,
        )

    def test_filter_vtable_entries_keep_highlow_relocs(self) -> None:
        relocs = reloc_map(self.pe)
        for rva in patcher.VTABLE_RVAS:
            self.assertEqual(relocs.get(rva), IMAGE_REL_BASED_HIGHLOW)

    def test_publish_drop_path_buffers_fit_oem_and_package_paths(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress,
            section.Misc_VirtualSize,
        )
        publish = None
        for index, insn in enumerate(insns):
            if insn.mnemonic == "sub.w" and "sp, sp" in insn.op_str and index > 0:
                window = insns[index : index + 90]
                texts = " ".join(item.op_str for item in window)
                if "#0x2c" in texts and "sp" in texts:
                    publish = window
                    break
        self.assertIsNotNone(publish)
        stack = int(publish[0].op_str.split("#", 1)[1], 0)
        adds = []
        for insn in publish:
            if insn.mnemonic in ("add", "add.w") and insn.op_str.startswith("r0, sp, #"):
                adds.append(int(insn.op_str.split("#", 1)[1], 0))
        self.assertGreaterEqual(len(adds), 2)
        src_off, dst_off = adds[0], adds[1]
        src_bytes = dst_off - src_off
        dst_bytes = stack - dst_off
        devices = (len(patcher.DEVICES_FOLDER) + PATH_CHARS + 1) * 2
        drop = (len(patcher.DROP_FOLDER_SLASH) + PATH_CHARS + 1) * 2
        self.assertGreaterEqual(src_bytes, devices)
        self.assertGreaterEqual(dst_bytes, drop)

    def test_mailbox_paths_use_single_separators_the_service_can_open(self) -> None:
        self.assertEqual(
            patcher.TOGGLE_PATH,
            "C:\\Data\\Users\\DefApps\\APPDATA\\Local\\Packages\\NokiaGadgets.Uwp_x0pjpdht0k6c4\\LocalState\\modern-gadgets.txt",
        )
        self.assertEqual(
            patcher.DROP_FOLDER,
            "C:\\Data\\Users\\DefApps\\APPDATA\\Local\\Packages\\NokiaGadgets.Uwp_x0pjpdht0k6c4\\LocalState\\devicehub-drop",
        )
        self.assertEqual(
            patcher.DROP_FOLDER_SLASH,
            "C:\\Data\\Users\\DefApps\\APPDATA\\Local\\Packages\\NokiaGadgets.Uwp_x0pjpdht0k6c4\\LocalState\\devicehub-drop\\",
        )
        self.assertEqual(
            patcher.DEVICES_FOLDER,
            "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\Devices\\",
        )
        self.assertEqual(patcher.DEVICES_WILDCARD, patcher.DEVICES_FOLDER + "*")
        self.assertEqual(
            patcher.MAILBOX_FOLDER,
            "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets",
        )
        self.assertEqual(
            patcher.MAILBOX_TOGGLE_PATH,
            "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets\\modern-gadgets.txt",
        )
        self.assertEqual(
            patcher.MAILBOX_DROP_FOLDER,
            "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets\\devicehub-drop",
        )
        self.assertEqual(
            patcher.MAILBOX_DROP_FOLDER_SLASH,
            "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\NokiaGadgets\\devicehub-drop\\",
        )
        self.assertEqual(
            patcher.LOG_PATH,
            "C:\\Data\\SharedData\\OEM\\Public\\Nokia\\DeviceHub\\nokia-gadgets-patch.log",
        )
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        utf16 = payload.decode("utf-16le", errors="ignore")
        self.assertIn(patcher.TOGGLE_PATH, utf16)
        self.assertIn(patcher.DROP_FOLDER, utf16)
        self.assertIn(patcher.MAILBOX_TOGGLE_PATH, utf16)
        self.assertIn(patcher.MAILBOX_DROP_FOLDER, utf16)
        self.assertIn(patcher.LOG_PATH, utf16)
        self.assertNotIn("Packages\\\\NokiaGadgets", utf16)
        self.assertNotIn("Devices\\\\*", utf16)
        self.assertNotIn("DeviceHub\\\\NokiaGadgets", utf16)

    def test_publish_drop_creates_the_folder_with_createdirectoryw(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        self.assertIn(b"CreateDirectoryW", payload)

    def test_publish_drop_copies_device_files_with_copyfilew(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        self.assertIn(b"CopyFileW", payload)
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress,
            section.Misc_VirtualSize,
        )
        copy_name = None
        payload_va = self.pe.OPTIONAL_HEADER.ImageBase + section.VirtualAddress
        raw = payload
        index = raw.find(b"CopyFileW\x00")
        self.assertGreaterEqual(index, 0)
        copy_name = payload_va + index
        used = False
        for insn in insns:
            if insn.mnemonic != "movw":
                continue
            if f"#{copy_name & 0xFFFF}" in insn.op_str or f"#{copy_name & 0xFFFF:#x}" in insn.op_str:
                used = True
                break
        self.assertTrue(used, "publish path never loads CopyFileW")

    def test_patch_log_is_written_with_createfile_and_writefile(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        self.assertNotIn(b"_wfopen", payload)
        self.assertIn(b"WriteFile", payload)
        self.assertIn(b"find_err=", payload)
        self.assertIn(b"copied=", payload)
        self.assertIn(b"copy_err=", payload)
        iat = {}
        for entry in self.pe.DIRECTORY_ENTRY_IMPORT:
            for imp in entry.imports:
                if imp.name:
                    iat[imp.name.decode()] = imp.address
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress,
            section.Misc_VirtualSize,
        )
        fwrite = iat["fwrite"]
        create = iat["CreateFileW"]
        loaded = []
        index = 0
        while index < len(insns) - 1:
            first, second = insns[index], insns[index + 1]
            if first.mnemonic == "movw" and second.mnemonic == "movt":
                dest_a = first.op_str.split(",", 1)[0]
                dest_b = second.op_str.split(",", 1)[0]
                if dest_a == dest_b:
                    low = int(first.op_str.split("#", 1)[1], 0)
                    high = int(second.op_str.split("#", 1)[1], 0)
                    loaded.append((high << 16) | low)
                    index += 2
                    continue
            index += 1
        self.assertNotIn(fwrite, loaded)
        self.assertIn(create, loaded)

    def test_worker_writes_the_log_before_publishing_drop_files(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress,
            section.Misc_VirtualSize,
        )
        worker = None
        for index, insn in enumerate(insns):
            if insn.mnemonic == "mov" and insn.op_str == "r4, r0":
                window = insns[index : index + 8]
                if any(item.mnemonic == "cbz" and item.op_str.startswith("r4,") for item in window):
                    worker = window
                    break
        self.assertIsNotNone(worker)
        texts = [f"{item.mnemonic} {item.op_str}" for item in worker]
        cbz_at = next(i for i, item in enumerate(worker) if item.mnemonic == "cbz" and item.op_str.startswith("r4,"))
        log_before_branch = any(item.mnemonic == "bl" for item in worker[:cbz_at])
        self.assertTrue(log_before_branch, " | ".join(texts))

    def test_publish_drop_keeps_the_stack_eight_byte_aligned(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress,
            section.Misc_VirtualSize,
        )
        start = None
        for index, insn in enumerate(insns):
            if insn.mnemonic == "push" and insn.op_str == "{r4, r5, r6, r7, lr}":
                start = index
                break
        self.assertIsNotNone(start)
        body = insns[start : start + 8]
        texts = [f"{insn.mnemonic} {insn.op_str}" for insn in body]
        joined = " | ".join(texts)
        self.assertTrue(
            any(text in ("sub sp, #4", "push {r3}", "push {r8}") for text in texts),
            joined,
        )

    def is_compiled_leaf(self, target: int) -> bool:
        """The C compiler omits push/pop for small functions that call nothing."""
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        original = pefile.PE(data=self.original)
        _, labels = patcher.build_cave(
            patcher.IMAGE_BASE + section.VirtualAddress,
            original.get_data(patcher.FILTER_RVA, patcher.FILTER_SIZE),
            patcher.iat_map(original),
        )
        if target < labels["events"]:
            return False
        for instruction in disassemble(
            self.patched, self.pe, target - self.pe.OPTIONAL_HEADER.ImageBase, 80
        ):
            if instruction.mnemonic == "bx" and instruction.op_str == "lr":
                return True
            if instruction.mnemonic.startswith(("push", "pop", "bl")) or "sp" in instruction.op_str:
                return False
        return False

    def test_generated_calls_enter_at_the_start_of_each_function(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        payload = self.patched[
            section.PointerToRawData : section.PointerToRawData + section.Misc_VirtualSize
        ]
        base = self.pe.OPTIONAL_HEADER.ImageBase + section.VirtualAddress
        # The first generated function is is_modern: push {r4, r5, lr}; sub sp, #20.
        code_start = payload.find(bytes.fromhex("30b585b0"))
        self.assertGreaterEqual(code_start, 0)
        insns = disassemble(
            self.patched,
            self.pe,
            section.VirtualAddress + code_start,
            len(payload) - code_start,
        )
        calls = 0
        bad = []
        for insn in insns:
            if insn.mnemonic != "bl":
                continue
            target = int(insn.op_str.lstrip("#"), 0)
            if not base <= target < base + len(payload):
                continue
            calls += 1
            first = disassemble(self.patched, self.pe, target - self.pe.OPTIONAL_HEADER.ImageBase, 4)[0]
            if not first.mnemonic.startswith("push") and not self.is_compiled_leaf(target):
                bad.append(
                    f"{insn.address:#x} -> {target:#x}: {first.mnemonic} {first.op_str}"
                )
        self.assertGreater(calls, 30)
        self.assertEqual(bad, [])

    def test_dynamic_base_stays_enabled(self) -> None:
        self.assertTrue(self.pe.OPTIONAL_HEADER.DllCharacteristics & 0x40)

    def test_reloc_padding_does_not_hide_a_mov32_at_the_start_of_a_page(self) -> None:
        section = next(s for s in self.pe.sections if s.Name.startswith(b".ngsvc"))
        sites = patcher.collect_ngsvc_mov32(
            self.patched,
            section.VirtualAddress,
            section.Misc_VirtualSize,
            self.pe.OPTIONAL_HEADER.SizeOfImage,
        )
        relocs = reloc_map(self.pe)
        missing = [hex(rva) for rva in sites if relocs.get(rva) != IMAGE_REL_BASED_ARM_MOV32]
        self.assertEqual(missing, [])


class CaveBuilderAlignTests(unittest.TestCase):
    def test_cave_align4_finishes_after_an_odd_length_ascii_export(self) -> None:
        cave = patcher.CaveBuilder(0x10000000, {})
        cave.emit(b"CreateDirectoryW\x00")
        cave.align4()
        self.assertEqual(cave.va & 3, 0)


if __name__ == "__main__":
    unittest.main()
