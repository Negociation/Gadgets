from __future__ import annotations

import hashlib
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
KIT = ROOT / "tools" / "devicehub-service"
SETUP = KIT / "setup.ps1"
ORIGINAL = Path(r"C:\oemsvc\Service\Update2\NokCgSvc.dll")
HOST = Path(r"C:\oemsvc\NokCgSvc.dll")
LIVE_RELATIVE = Path(
    r"SharedData\OEM\Public\Nokia\DeviceHub\Service\update2\NokCgSvc.dll"
)
SIDE_COPY = "NokCgSvc.nokia.dll"
ORIGINAL_SHA256 = "A90231434C5EAE880AF27B6D08B41D59FB01A17481329FBC1927FA495D1125C1"
PREVIOUS_PATCHED_SHA256 = "0CFB5ACD02F5E60979142DAFB00A7B6F742E7FDAB22EA151FB12DEFD9851A9A9"
CURRENT_PATCHED_SHA256 = "4B9D5D5E1F5A2ECAB6C6187A68373C117520D61C82AF470C1C088A20D4884E0D"
MAILBOX_RELATIVE = Path(r"SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets")


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def run_setup(root: Path, data: Path, out_dir: Path, uninstall: bool = False) -> subprocess.CompletedProcess[str]:
    command = [
        "powershell",
        "-NoProfile",
        "-ExecutionPolicy",
        "Bypass",
        "-File",
        str(SETUP),
        "-TestRoot",
        str(root),
        "-TestData",
        str(data),
        "-OutDir",
        str(out_dir),
        "-Yes",
    ]
    if uninstall:
        command.append("-Uninstall")
    return subprocess.run(command, capture_output=True, text=True, encoding="utf-8")


@unittest.skipUnless(ORIGINAL.is_file() and HOST.is_file(), "OEM dump is required")
@unittest.skipUnless(SETUP.is_file(), "install kit is required")
class SetupDryRunTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp = Path(tempfile.mkdtemp(prefix="devicehub-kit-"))
        self.root = self.temp / "MainOS"
        self.data = self.temp / "Data"
        self.out_dir = self.temp / "kit-out"
        system32 = self.root / "Windows" / "System32"
        system32.mkdir(parents=True)
        (system32 / "ntoskrnl.exe").write_bytes(b"ntoskrnl")
        (system32 / "ci.dll").write_bytes(b"ci")
        shutil.copy2(HOST, system32 / "NokCgSvc.dll")
        live = self.data / LIVE_RELATIVE
        live.parent.mkdir(parents=True)
        (self.data / "Programs" / "WindowsApps").mkdir(parents=True)
        shutil.copy2(ORIGINAL, live)
        self.out_dir.mkdir()
        self.host_hash = sha256(system32 / "NokCgSvc.dll")

    def tearDown(self) -> None:
        shutil.rmtree(self.temp, ignore_errors=True)

    def test_install_backs_up_original_and_leaves_system32_host_alone(self) -> None:
        result = run_setup(self.root, self.data, self.out_dir)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

        live = self.data / LIVE_RELATIVE
        backup = self.out_dir / "backup" / "NokCgSvc.dll"
        side = live.with_name(SIDE_COPY)
        self.assertTrue(backup.is_file())
        self.assertEqual(sha256(backup), ORIGINAL_SHA256)
        self.assertTrue(side.is_file())
        self.assertEqual(sha256(side), ORIGINAL_SHA256)
        self.assertNotEqual(sha256(live), ORIGINAL_SHA256)
        self.assertEqual(sha256(self.root / "Windows" / "System32" / "NokCgSvc.dll"), self.host_hash)
        mailbox = self.data / MAILBOX_RELATIVE
        self.assertTrue(mailbox.is_dir())
        self.assertTrue((mailbox / "devicehub-drop").is_dir())

    def test_uninstall_restores_the_backed_up_original(self) -> None:
        install = run_setup(self.root, self.data, self.out_dir)
        self.assertEqual(install.returncode, 0, install.stdout + install.stderr)
        uninstall = run_setup(self.root, self.data, self.out_dir, uninstall=True)
        self.assertEqual(uninstall.returncode, 0, uninstall.stdout + uninstall.stderr)

        live = self.data / LIVE_RELATIVE
        self.assertEqual(sha256(live), ORIGINAL_SHA256)
        self.assertFalse(live.with_name(SIDE_COPY).exists())
        self.assertEqual(sha256(self.root / "Windows" / "System32" / "NokCgSvc.dll"), self.host_hash)

    def test_install_upgrades_the_previous_patched_service(self) -> None:
        live = self.data / LIVE_RELATIVE
        previous = next(
            (
                candidate
                for candidate in (
                    KIT / "NokCgSvc.previous.dll",
                    Path(r"C:\oemsvc-check\drop8\NokCgSvc.dll"),
                    KIT / "NokCgSvc.patched.dll",
                    Path(r"C:\oemsvc-check\NokCgSvc.dll"),
                )
                if candidate.is_file()
                and sha256(candidate) in {
                    "CCB0C959A821C9E0701CCD4B13B69B1B54959B6161FA60026B8BE0BA61F14D2A",
                    PREVIOUS_PATCHED_SHA256,
                    CURRENT_PATCHED_SHA256,
                    "E9B1C58CAF9AFAF545B33D2DE307F808BA495E9B22119EF48A721B7E5081CFBB",
                    "44CA0A87C8EDB8B240184DB262A2F6C6C31B0A9F3E578973324EA130C10C7B67",
                }
            ),
            None,
        )
        if previous is None:
            self.skipTest("previous patched DLL is required")
        previous_hash = sha256(previous)
        shutil.copy2(previous, live)
        shutil.copy2(ORIGINAL, live.with_name(SIDE_COPY))
        result = run_setup(self.root, self.data, self.out_dir)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertNotEqual(sha256(live), previous_hash)
        self.assertNotEqual(sha256(live), ORIGINAL_SHA256)
        self.assertEqual(sha256(live.with_name(SIDE_COPY)), ORIGINAL_SHA256)

    def test_unknown_live_dll_is_refused_without_writing(self) -> None:
        live = self.data / LIVE_RELATIVE
        live.write_bytes(b"not-the-nokia-service")
        result = run_setup(self.root, self.data, self.out_dir)
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(live.read_bytes(), b"not-the-nokia-service")
        self.assertFalse((self.out_dir / "backup" / "NokCgSvc.dll").exists())


if __name__ == "__main__":
    unittest.main()
