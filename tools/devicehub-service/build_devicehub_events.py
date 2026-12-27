# Developer tool: compiles devicehub_events.c into a prebuilt blob.
# The installer embeds this blob and does not need a C compiler.
from __future__ import annotations

import base64
import hashlib
import json
import struct
import subprocess
import tempfile
from pathlib import Path

import pefile

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "devicehub_events.c"
OUTPUT = HERE / "devicehub_events.json"
EXPORTS = ("ng_sync_mode", "ng_scan", "ng_route_trigger", "ng_launch", "ng_sound_start")


def find_compiler() -> Path:
    roots = [
        Path(r"C:\Program Files\Microsoft Visual Studio"),
        Path(r"C:\Program Files (x86)\Microsoft Visual Studio"),
    ]
    candidates = []
    for root in roots:
        candidates.extend(root.glob("*/*/VC/Tools/MSVC/*/bin/Hostx64/arm/cl.exe"))
    if not candidates:
        raise RuntimeError("MSVC ARM compiler not found")
    return sorted(candidates, key=lambda p: tuple(int(x) for x in p.parents[3].name.split(".")))[-1]


def source_hash() -> str:
    return hashlib.sha256(SOURCE.read_bytes().replace(b"\r\n", b"\n")).hexdigest().upper()


def main() -> None:
    compiler = find_compiler()
    linker = compiler.with_name("link.exe")
    with tempfile.TemporaryDirectory() as temp:
        obj = Path(temp) / "events.obj"
        dll = Path(temp) / "events.dll"
        subprocess.run(
            [str(compiler), "/nologo", "/c", "/O1", "/GS-", "/Zl", "/W3",
             f"/Fo{obj}", str(SOURCE)],
            check=True, cwd=temp,
        )
        subprocess.run(
            [str(linker), "/nologo", "/DLL", "/NODEFAULTLIB", "/NOENTRY",
             "/BASE:0x100D0000", "/DYNAMICBASE", "/MERGE:.rdata=.text",
             "/MERGE:.data=.text", "/SECTION:.text,ERW",
             *[f"/EXPORT:{name}" for name in EXPORTS],
             f"/OUT:{dll}", str(obj)],
            check=True, cwd=temp,
        )
        pe = pefile.PE(str(dll))
        section = next(s for s in pe.sections if s.Name.startswith(b".text"))
        start = section.VirtualAddress
        size = section.Misc_VirtualSize
        blob = section.get_data()[:size]
        relocations = []
        for block in pe.DIRECTORY_ENTRY_BASERELOC:
            for entry in block.entries:
                if not entry.type:
                    continue
                if not start <= entry.rva < start + size:
                    # Export directory and unwind data are not embedded.
                    continue
                if entry.type not in (3, 7):
                    raise RuntimeError(f"unsupported relocation type {entry.type}")
                relocations.append([entry.rva - start, entry.type])
        exports = {
            symbol.name.decode(): symbol.address - start
            for symbol in pe.DIRECTORY_ENTRY_EXPORT.symbols
            if symbol.name
        }
        base = pe.OPTIONAL_HEADER.ImageBase + start
        for offset, kind in relocations:
            if kind == 3:
                value = struct.unpack_from("<I", blob, offset)[0]
                if not base <= (value & ~1) < base + size:
                    raise RuntimeError(f"relocation outside embedded section at {offset:#x}: {value:#x}")
        pe.close()

    document = {
        "sourceSha256": source_hash(),
        "base": base,
        "blob": base64.b64encode(blob).decode("ascii"),
        "relocations": relocations,
        "exports": exports,
    }
    OUTPUT.write_text(json.dumps(document, indent=2) + "\n", encoding="utf-8")
    print(f"wrote {OUTPUT} ({len(blob)} bytes)")


if __name__ == "__main__":
    main()
