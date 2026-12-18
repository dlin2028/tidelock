"""Build the offline unit guide from a Tools/art-check capture."""
import base64
import csv
import json
import re
import sys
from pathlib import Path


def portrait(folder, key):
    return "data:image/png;base64," + base64.b64encode((folder / (key + ".png")).read_bytes()).decode()


def mount(text):
    # Replay the nominal order of ports. Actual timing depends on orders and sight.
    facts = text.split(" · ")
    ports = re.search(r"(\d+) (linked|alternating)", text)
    volley = re.search(r"(\d+) × [\d,.]+ at ([\d.]+) s", text)
    reload_time = re.search(r"([\d.]+) s reload", text)
    return dict(kind=facts[0], ports=int(ports[1]) if ports else 1,
                linked=bool(ports and ports[2] == "linked"),
                rounds=int(volley[1]) if volley else 1,
                delay=float(volley[2]) if volley else 0,
                reload=float(reload_time[1]),
                details=" · ".join(t for t in facts[1:] if "damage" not in t.split()[-1:] and
                                   " × " not in t and "linked" not in t and "alternating" not in t))


def build(folder, dest):
    units = []
    with (folder / "manifest.tsv").open() as table:
        for row in csv.DictReader(table, delimiter="\t"):
            if row["Category"] == "Building":
                continue
            key = row["Id"]
            assert row["Class"] and row["Description"], key
            units.append(dict(id=key, name=row["Name"], faction=int(key[0]), tier=int(row["Tier"]),
                              role=row["Class"], desc=row["Description"], layer=row["Category"],
                              guns=[mount(x) for x in row["Mounts"].split(" | ") if x],
                              views=[portrait(path, key) for path in [folder, folder / "plan"]]))
    template = Path(__file__).with_suffix(".html").read_text()
    payload = json.dumps(units, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/")
    dest.write_text(template.replace("/*ROSTER*/[]", payload))
    print(f"{len(units)} mobile units, {len(set(u['role'] for u in units))} class names, {dest}")


if __name__ == "__main__":
    build(Path(sys.argv[1]), Path(sys.argv[2]))
