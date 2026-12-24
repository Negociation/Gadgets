# -*- coding: utf-8 -*-
import re
import runpy
from pathlib import Path

root = Path(__file__).resolve().parents[1]
src = (root / "src" / "NokiaGadgets.Core" / "UiStringKeys.cs").read_text(encoding="utf-8")
keys = set(re.findall(r'public const string \w+ = "([^"]+)"', src))
ns = runpy.run_path(str(root / "tools" / "generate_ui_strings.py"))
translated = set(ns["T"])
print("catalog", len(keys), "resw", len(translated))
print("missing in resw", sorted(keys - translated))
print("extra in resw", sorted(translated - keys))
