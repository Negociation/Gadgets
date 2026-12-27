from __future__ import annotations

import ctypes as ct
import struct
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PATCHER_DIR = ROOT / "tools" / "devicehub-service"
sys.path.insert(0, str(PATCHER_DIR))

import patch_nokcgsvc as patcher  # noqa: E402

LOCAL = r"C:\Data\Users\DefApps\APPDATA\Local\Packages\NokiaGadgets.Uwp_x0pjpdht0k6c4\LocalState" + "\\"
REQUEST = LOCAL + "treasure-tag-sound-request.txt"
RESPONSE = LOCAL + "treasure-tag-sound-response.txt"
CAPABILITY = LOCAL + "treasure-tag-sound-service.txt"
ID = "0123456789abcdef0123456789abcdef"

H = ct.c_void_p
U32 = ct.c_uint32
W = ct.POINTER(ct.c_uint16)
F = ct.CFUNCTYPE

CreateFile = F(H, W, U32, U32, H, U32, U32, H)
ReadFile = F(ct.c_int, H, H, U32, ct.POINTER(U32), H)
CloseHandle = F(ct.c_int, H)
DeleteFile = F(ct.c_int, W)
LoadLibrary = F(H, W, H, U32)
GetProc = F(H, H, ct.c_char_p)
GetTime = F(None, ct.POINTER(U32))
IsModern = F(ct.c_int)
WriteFile = F(ct.c_int, H, H, U32, ct.POINTER(U32), H)
CreateDirectory = F(ct.c_int, W, H)
Play = F(ct.c_int, H, W, ct.c_int)
Poll = None


class Api(ct.Structure):
    _fields_ = [
        ("CreateFileW", CreateFile),
        ("ReadFile", ReadFile),
        ("CloseHandle", CloseHandle),
        ("FindFirstFileW", H),
        ("FindNextFileW", H),
        ("FindClose", H),
        ("DeleteFileW", DeleteFile),
        ("LoadLibraryExW", LoadLibrary),
        ("GetProcAddress", GetProc),
        ("RegOpenKeyExW", H),
        ("RegQueryValueExW", H),
        ("RegCloseKey", H),
        ("GetSystemTimeAsFileTime", GetTime),
        ("RaiseTrigger", H),
        ("IsModern", IsModern),
        ("SetAumid", H),
    ]


def wide(pointer) -> str:
    chars = []
    i = 0
    while pointer[i]:
        chars.append(chr(pointer[i]))
        i += 1
    return "".join(chars)


def filetime(offset_seconds: float = 0) -> int:
    return int((time.time() + offset_seconds + 11644473600) * 10_000_000)


def find_host_compiler():
    root = Path(r"C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Tools\MSVC")
    compilers = sorted(root.glob("*/bin/Hostx64/x64/cl.exe"))
    return compilers[-1] if compilers else None


@unittest.skipUnless(sys.platform == "win32" and find_host_compiler(), "MSVC host compiler is required")
class DeviceHubSoundTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temp = tempfile.TemporaryDirectory()
        temp = Path(cls.temp.name)
        compiler = find_host_compiler()
        dll = temp / "sound.dll"
        subprocess.run(
            [str(compiler), "/nologo", "/c", "/O1", "/GS-", "/Zl",
             f"/Fo{temp / 'sound.obj'}", str(PATCHER_DIR / "devicehub_events.c")],
            check=True, cwd=temp, capture_output=True,
        )
        subprocess.run(
            [str(compiler.with_name("link.exe")), "/nologo", "/DLL", "/NODEFAULTLIB",
             "/NOENTRY", "/EXPORT:ng_sound_poll", "/EXPORT:ng_sync_mode",
             f"/OUT:{dll}", str(temp / "sound.obj")],
            check=True, cwd=temp, capture_output=True,
        )
        cls.dll = ct.CDLL(str(dll))
        cls.dll.ng_sound_poll.argtypes = [ct.POINTER(Api), Play]
        cls.dll.ng_sound_poll.restype = ct.c_int

    @classmethod
    def tearDownClass(cls):
        import _ctypes
        _ctypes.FreeLibrary(cls.dll._handle)
        cls.temp.cleanup()

    def setUp(self):
        self.files = {}
        self.handles = {}
        self.next_handle = 1
        self.played = []
        self.modern = True
        self.play_result = 0

        def create(path, access, share, security, disposition, flags, template):
            name = wide(path)
            if disposition == 3 and name not in self.files:
                return ct.c_void_p(-1).value
            if disposition == 2:
                self.files[name] = b""
            handle = self.next_handle
            self.next_handle += 1
            self.handles[handle] = name
            return handle

        def read(handle, buffer, capacity, count, overlapped):
            data = self.files.get(self.handles[handle], b"")[:capacity]
            ct.memmove(buffer, data, len(data))
            count[0] = len(data)
            return 1

        def write(handle, buffer, size, count, overlapped):
            self.files[self.handles[handle]] = ct.string_at(buffer, size)
            count[0] = size
            return 1

        def delete(path):
            return 1 if self.files.pop(wide(path), None) is not None else 0

        def get_time(out):
            now = filetime()
            out[0] = now & 0xFFFFFFFF
            out[1] = now >> 32

        def play(unused, path, maximum):
            self.played.append((wide(path), maximum))
            return self.play_result

        # The native module resolves these functions once and keeps their addresses.
        cls = type(self)
        cls.current = self
        if not hasattr(cls, "shared_write"):
            cls.shared_write = WriteFile(lambda *args: cls.current.write_impl(*args))
            cls.shared_mkdir = CreateDirectory(lambda path, security: 1)
        self.write_impl = write
        self.write_cb = cls.shared_write
        self.mkdir_cb = cls.shared_mkdir

        def proc(module, name):
            if name == b"WriteFile":
                return ct.cast(self.write_cb, H).value
            if name == b"CreateDirectoryW":
                return ct.cast(self.mkdir_cb, H).value
            return None

        self.api = Api(
            CreateFileW=CreateFile(create),
            ReadFile=ReadFile(read),
            CloseHandle=CloseHandle(lambda handle: 1),
            DeleteFileW=DeleteFile(delete),
            LoadLibraryExW=LoadLibrary(lambda *args: 1),
            GetProcAddress=GetProc(proc),
            GetSystemTimeAsFileTime=GetTime(get_time),
            IsModern=IsModern(lambda: int(self.modern)),
        )
        self.play = Play(play)

        # Initialize file writing through the existing worker entry point.
        self.modern = False
        self.dll.ng_sync_mode.argtypes = [ct.POINTER(Api), ct.c_int]
        self.dll.ng_sync_mode.restype = ct.c_int
        self.api.RegOpenKeyExW = None
        self.registry_open = F(ct.c_long, H, W, U32, U32, ct.POINTER(H))(lambda *args: 2)
        self.api.RegOpenKeyExW = ct.cast(self.registry_open, H).value
        self.set_aumid = F(None, W)(lambda value: None)
        self.api.SetAumid = ct.cast(self.set_aumid, H).value
        self.dll.ng_sync_mode(ct.byref(self.api), 1)

        # Reset the native worker to legacy mode, then advertise a fresh modern session.
        self.modern = False
        self.poll()
        self.modern = True
        self.files[REQUEST] = b"stale"
        self.poll()
        self.assertNotIn(REQUEST, self.files)
        self.assertEqual(self.files[CAPABILITY], b"1")

    def poll(self):
        return self.dll.ng_sound_poll(ct.byref(self.api), self.play)

    def request(self, kind="F", age=0):
        self.files[REQUEST] = f"{kind}{ID}{filetime(-age):016X}\n".encode("ascii")

    def test_find_phone_plays_once_at_maximum_volume(self):
        self.request("F")
        self.assertEqual(self.poll(), 1)
        self.assertEqual(self.poll(), 0)
        self.assertEqual(self.played, [(LOCAL + "treasure-tag-find-phone.wav", 1)])
        self.assertEqual(self.files[RESPONSE], f"{ID}|0\n".encode())

    def test_lost_tag_uses_normal_volume_and_reports_failure(self):
        self.play_result = -1
        self.request("L")
        self.assertEqual(self.poll(), 0)
        self.assertEqual(self.played, [(LOCAL + "treasure-tag-lost-tag.wav", 0)])
        self.assertEqual(self.files[RESPONSE], f"{ID}|1\n".encode())

    def test_expired_and_invalid_requests_do_not_play(self):
        self.request("F", age=60)
        self.poll()
        self.assertEqual(self.files[RESPONSE], f"{ID}|1\n".encode())
        self.request("X")
        self.poll()
        self.files[REQUEST] = b"F"
        self.poll()
        self.assertEqual(self.played, [])
        self.assertNotIn(REQUEST, self.files)

    def test_legacy_mode_removes_capability_and_does_not_play(self):
        self.request("F")
        self.modern = False
        self.poll()
        self.assertEqual(self.played, [])
        self.assertNotIn(CAPABILITY, self.files)
        self.assertNotIn(REQUEST, self.files)


@unittest.skipUnless(Path(r"C:\oemsvc\Service\Update2\NokCgSvc.dll").is_file(), "Device Hub dump is required")
class DeviceHubSoundPatchTests(unittest.TestCase):
    def test_patch_starts_sound_worker_and_installer_accepts_previous_patch(self):
        import pefile

        original = Path(r"C:\oemsvc\Service\Update2\NokCgSvc.dll").read_bytes()
        patched = patcher.patch(original)
        pe = pefile.PE(data=patched)
        section = next(s for s in pe.sections if s.Name.startswith(b".ngsvc"))
        payload = patched[section.PointerToRawData:section.PointerToRawData + section.Misc_VirtualSize]
        self.assertIn("treasure-tag-sound-request.txt".encode("utf-16le"), payload)

        import capstone
        md = capstone.Cs(capstone.CS_ARCH_ARM, capstone.CS_MODE_THUMB)
        md.skipdata = True
        target = patcher.IMAGE_BASE + patcher.PLAY_SOUND_RVA | 1
        instructions = list(md.disasm(payload[:8000], patcher.IMAGE_BASE + section.VirtualAddress))
        found = False
        for first, second in zip(instructions, instructions[1:]):
            if first.mnemonic == "movw" and second.mnemonic == "movt":
                low = patcher.decode_movw_movt(*struct.unpack("<HH", first.bytes))
                high = patcher.decode_movw_movt(*struct.unpack("<HH", second.bytes))
                if low and high and low[0] == high[0] == 1:
                    if (high[1] << 16 | low[1]) == target:
                        found = True
        self.assertTrue(found)
        installer = (PATCHER_DIR / "setup.ps1").read_text(encoding="utf-8-sig")
        self.assertIn("CBAE5B09D8BF0302DAA8E5944E8540DA5494EBCFA9E3F495D21D750F0D4248B1", installer)


if __name__ == "__main__":
    unittest.main()
