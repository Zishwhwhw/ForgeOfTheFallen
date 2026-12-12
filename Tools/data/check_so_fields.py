"""Every field of Tools/data/balance_schema.json exists as a public field in its ScriptableObject class (ARCHITECTURE §8.3).

Usage: python3 Tools/data/check_so_fields.py   # exit 1 on mismatch

Checks top-level schema fields against the SO class named in the schema ("so"), plus every key used inside
map/object values of the JSON items (constants.gold.normalMin → field normalMin somewhere in the SO file).
The importer matches names case-insensitively, so the comparison is case-insensitive too.
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCHEMA = os.path.join(ROOT, "Tools", "data", "balance_schema.json")
DATA = os.path.join(ROOT, "Assets", "_Project", "Data", "Balance")
SCRIPTS = os.path.join(ROOT, "Assets", "_Project", "Scripts", "Data")

FIELD = re.compile(r"public\s+(?!sealed|static|class|enum|const|override|readonly)[\w\.<>\[\],\s]+?\s+(\w+)\s*(?:=[^;,]*)?((?:,\s*\w+\s*(?:=[^;,]*)?)*)\s*;")
FREE_MAPS = {"values"}  # free key/value maps (special.values, effect.values) → NamedValue[]


def so_fields(cls):
    path = os.path.join(SCRIPTS, cls + ".cs")
    if not os.path.exists(path):
        return None
    src = open(path, encoding="utf-8").read()
    names = set()
    for m in FIELD.finditer(src):
        names.add(m.group(1).lower())
        for extra in re.findall(r",\s*(\w+)", m.group(2) or ""):
            names.add(extra.lower())
    return names


def nested_keys(v, out):
    if isinstance(v, dict):
        for k, x in v.items():
            if k.startswith("_"):
                continue
            out.add(k.lower())
            if k not in FREE_MAPS:
                nested_keys(x, out)
    elif isinstance(v, list):
        for x in v:
            nested_keys(x, out)


def main():
    schema = json.load(open(SCHEMA, encoding="utf-8"))
    errors = []
    shared = so_fields("NamedValues") or set()   # SpecialData / EffectData / NamedValue
    for kind, spec in schema["kinds"].items():
        cls = spec["so"]
        fields = so_fields(cls)
        if fields is None:
            errors.append(f"{kind}: class {cls} not found in Scripts/Data/{cls}.cs")
            continue
        fields |= shared
        for f in spec["fields"]:
            if f.lower() not in fields:
                errors.append(f"{kind}: field '{f}' missing in {cls}")
        doc = json.load(open(os.path.join(DATA, spec["file"]), encoding="utf-8"))
        keys = set()
        for it in doc["items"]:
            for k, v in it.items():
                if not k.startswith("_") and k not in FREE_MAPS:
                    nested_keys(v, keys)
        for k in sorted(keys):
            if k not in fields and k not in FREE_MAPS:
                errors.append(f"{kind}: nested key '{k}' has no field in {cls}")
    for e in errors:
        print(e)
    print(f"{'OK' if not errors else 'FAIL'}: {len(schema['kinds'])} kinds, {len(errors)} errors")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
