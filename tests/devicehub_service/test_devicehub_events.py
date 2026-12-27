from __future__ import annotations

import base64
import hashlib
import json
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


@unittest.skipUnless(ORIGINAL.is_file(), "live Device Hub dump is required")
class DeviceHubEventsPatchTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.original = ORIGINAL.read_bytes()
        cls.patched = patcher.patch(cls.original)
        cls.pe = pefile.PE(data=cls.patched)
        cls.md = capstone.Cs(capstone.CS_ARCH_ARM, capstone.CS_MODE_THUMB)
        cls.section = next(s for s in cls.pe.sections if s.Name.startswith(b".ngsvc"))

    def instruction(self, data: bytes, rva: int):
        pe = pefile.PE(data=data)
        offset = pe.get_offset_from_rva(rva)
        return next(self.md.disasm(data[offset : offset + 4], patcher.IMAGE_BASE + rva))

    def assert_redirected(self, rva: int) -> None:
        insn = self.instruction(self.patched, rva)
        self.assertEqual(insn.mnemonic, "bl")
        target = int(insn.op_str.lstrip("#"), 0) - patcher.IMAGE_BASE
        self.assertTrue(
            self.section.VirtualAddress
            <= target
            < self.section.VirtualAddress + self.section.Misc_VirtualSize
        )

    def test_oem_trigger_is_routed_through_the_patch(self) -> None:
        self.assert_redirected(0x430F6)

    def test_only_device_hub_app_launches_are_routed_through_the_patch(self) -> None:
        self.assert_redirected(0x287E6)
        self.assert_redirected(0x28A2E)
        low_battery = self.instruction(self.patched, 0x3B6D2)
        self.assertEqual(low_battery.op_str, "#0x10006790")

    def test_compiled_events_match_the_source_and_are_relocated(self) -> None:
        document = json.loads((PATCHER_DIR / "devicehub_events.json").read_text(encoding="utf-8"))
        source = (PATCHER_DIR / "devicehub_events.c").read_bytes().replace(b"\r\n", b"\n")
        self.assertEqual(document["sourceSha256"], hashlib.sha256(source).hexdigest().upper())
        blob = base64.b64decode(document["blob"])
        payload = self.patched[
            self.section.PointerToRawData : self.section.PointerToRawData + self.section.Misc_VirtualSize
        ]
        trigger = "NokiaGadgets.Background.DeviceHubEventTask".encode("utf-16le")
        self.assertIn(trigger, payload)
        legacy = "NokiaCorporation.DeviceHub_6d0q6r3z979nw!App".encode("utf-16le")
        self.assertIn(legacy, payload)

        relocs = {
            entry.rva: entry.type
            for block in self.pe.DIRECTORY_ENTRY_BASERELOC
            for entry in block.entries
            if entry.type
        }
        start = payload.find(blob[:64])
        self.assertGreaterEqual(start, 0)
        for offset, kind in document["relocations"]:
            self.assertEqual(relocs.get(self.section.VirtualAddress + start + offset), kind)
            if kind == 3:
                value = struct.unpack_from("<I", payload, start + offset)[0] & ~1
                begin = patcher.IMAGE_BASE + self.section.VirtualAddress + start
                self.assertTrue(begin <= value < begin + len(blob))

    def test_worker_synchronizes_both_modes(self) -> None:
        payload = self.patched[
            self.section.PointerToRawData : self.section.PointerToRawData + self.section.Misc_VirtualSize
        ]
        self.assertIn("previous-aumid.bin".encode("utf-16le"), payload)
        self.assertIn("devicehub-events".encode("utf-16le"), payload)


if __name__ == "__main__":
    unittest.main()
