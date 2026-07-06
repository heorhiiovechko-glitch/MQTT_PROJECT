import json
import re
from pathlib import Path

base = Path(r"D:/MQTT/Versatile 166ip Service/Vesratile.Common")
specs = [
    ("Type1", "FieldType", 1, "WTV"),
    ("Type2", "FieldType_M1", 2, "WTN/WTP/WTC", "M1"),
    ("Type2", "FieldType_M2", 2, "WTN/WTP/WTC", "M2"),
    ("Type3", "FieldType", 3, "WTM"),
    ("Type4", "FieldType", 4, "WTN/WTP/WTC"),
    ("Type5", "FieldType", 5, "WTE"),
    ("Type6", "FieldType", 6, "WTV"),
    ("Type7", "FieldType", 7, "WTD"),
    ("Type8", "FieldType", 8, "WTD"),
    ("Type9", "FieldType", 9, "WTD"),
    ("Type10", "FieldType", 10, "WTV"),
    ("Type11", "FieldType", 11, "WTS"),
]

out = {}
for item in specs:
    fname, var = item[0], item[1]
    text = (base / f"{fname}.cs").read_text(encoding="utf-8", errors="replace")
    m = re.search(rf"string {re.escape(var)}\s*=\s*\"([^\"]+)\"", text)
    if not m:
        raise SystemExit(f"MISSING {fname} {var}")
    fields = [f.strip().replace("\xa0", "") for f in m.group(1).split(",")]
    key = f"type{item[2]}" + (f"_{item[4]}" if len(item) > 4 else "")
    out[key] = {"model_type": item[2], "legacy_prefix": item[3], "variant": item[4] if len(item) > 4 else None, "fields": fields, "count": len(fields)}

out_path = Path(r"D:/MQTT/docs/type_fields.json")
out_path.parent.mkdir(parents=True, exist_ok=True)
out_path.write_text(json.dumps(out, indent=2), encoding="utf-8")
print(f"Wrote {out_path}")
