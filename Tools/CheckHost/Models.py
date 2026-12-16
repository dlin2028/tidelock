import csv
import sys
from collections import defaultdict
from pathlib import Path
from PIL import Image, ImageChops

directory = Path(sys.argv[1])
with (directory / "manifest.tsv").open() as stream:
    roster = list(csv.DictReader(stream, delimiter="\t"))
if len(roster) != 412 or len({item["Id"] for item in roster}) != len(roster):
    raise SystemExit("Expected the full 412-blueprint stock roster")
for path in directory.glob("*.png"):
    with Image.open(path) as image:
        red, green, blue = image.convert("RGB").split()
        magenta = ImageChops.darker(ImageChops.darker(red, blue), ImageChops.invert(green))
        if sum(magenta.histogram()[250:]) >= 16:
            raise SystemExit(f"Possible error shader in {path.name}")

with Image.open(directory / "inspect.png") as front, Image.open(directory / "rotate.png") as back:
    difference = ImageChops.difference(front.convert("RGB"), back.convert("RGB")).convert("L")
    rotated = sum(difference.histogram()[24:]) / (front.width * front.height)
    if rotated < .01:
        raise SystemExit(f"Inspector rotation changed only {rotated:.2%} of the screen")
    print(f"Rotating the 3D inspector changed {rotated:.2%} of the screen.")

silhouettes = defaultdict(list)
masks = []
static = []
bad = []
for item in roster:
    name = item["Id"]
    with Image.open(directory / (name + ".png")) as portrait:
        alpha = portrait.getchannel("A")
        mask = alpha.point(lambda x: 255 if x > 127 else 0)
        box = mask.getbbox()
        area = mask.histogram()[255]
        masks.append((name, area, mask))
        if not box or area < 700 or min(box[:2]) == 0 or max(box[2:]) >= mask.width:
            bad.append((name, box))
        silhouettes[mask.tobytes()].append(name)
        if int(item["Parts"]) == 0 or int(item["MotionPixels"]) < 8:
            static.append(name)
duplicates = [items for items in silhouettes.values() if len(items) > 1]
print(f'{len(silhouettes)} unique portrait masks of {len(roster)} designs. {len(static)} show too little motion. {len(bad)} blank or clipped.')
for title, issues in (("Duplicates", duplicates), ("Static", static), ("Blank or clipped", bad)):
    if issues:
        print(title, issues)
if duplicates or static or bad:
    raise SystemExit(1)

closest = []
for i, (name, area, mask) in enumerate(masks):
    for other, other_area, other_mask in masks[:i]:
        if min(area, other_area) < .94 * max(area, other_area):
            continue
        shared = ImageChops.darker(mask, other_mask).histogram()[255]
        overlap = shared / (area + other_area - shared)
        if overlap >= .94:
            closest.append((overlap, name, other))
print(f'Compared {len(masks) * (len(masks) - 1) // 2} pairs. Largest silhouette overlap at the guide angle')
for overlap, name, other in sorted(closest, reverse=True)[:5]:
    print(f'{overlap:.2%} {name} and {other}')
if any(overlap > .95 for overlap, _, _ in closest):
    raise SystemExit("Over 95% overlap. Inspect the closest designs side by side.")
