import csv
import sys
from collections import defaultdict
from pathlib import Path
from PIL import Image, ImageChops

directory = Path(sys.argv[1])
with (directory / "manifest.tsv").open() as stream:
    roster = list(csv.DictReader(stream, delimiter="\t"))
if len(roster) != 413 or len({item["Id"] for item in roster}) != len(roster):
    raise SystemExit("Expected the full 413-blueprint stock roster")
for path in directory.rglob("*.png"):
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

static = [item["Id"] for item in roster if int(item["Parts"]) == 0 or int(item["MotionPixels"]) < 8]
if static:
    raise SystemExit(f"Too little motion: {static}")


def read_masks(folder):
    silhouettes = defaultdict(list)
    masks = []
    bad = []
    for item in roster:
        name = item["Id"]
        with Image.open(folder / (name + ".png")) as portrait:
            mask = portrait.getchannel("A").point(lambda x: 255 if x > 127 else 0)
            box = mask.getbbox()
            area = mask.histogram()[255]
            if not box or area < 700 or min(box[:2]) == 0 or box[2] >= mask.width or box[3] >= mask.height:
                bad.append((name, box))
            silhouettes[mask.tobytes()].append(name)
            masks.append((name, area, mask))
    duplicates = [ids for ids in silhouettes.values() if len(ids) > 1]
    if duplicates or bad:
        raise SystemExit(f"{folder} duplicate silhouettes {duplicates}, blank or clipped {bad}")
    return masks


def similar_pairs(masks):
    pairs = {}
    for i, (name, area, mask) in enumerate(masks):
        for other, other_area, other_mask in masks[:i]:
            # Intersection over union cannot exceed the ratio of mask areas.
            if min(area, other_area) < .90 * max(area, other_area):
                continue
            shared = ImageChops.darker(mask, other_mask).histogram()[255]
            overlap = shared / (area + other_area - shared)
            if overlap >= .90:
                pairs[name, other] = overlap
    return pairs


guide = read_masks(directory)
print(f"{len(guide)} unique guide silhouettes. All animated and inside the frame.")
print(f"Compared {len(guide) * (len(guide) - 1) // 2} pairs.")
closest = similar_pairs(guide)
print(f"{len(closest)} pairs overlap by at least 90% in the guide.")
for (name, other), overlap in sorted(closest.items(), key=lambda item: -item[1])[:5]:
    print(f"{overlap:.2%} {name} and {other}")
if any(overlap > .95 for overlap in closest.values()):
    raise SystemExit("Over 95% overlap. Inspect the closest designs side by side.")

# Older captures only have guide portraits. New players also export the
# overhead view so a common foundation can be distinguished from a duplicate.
if (directory / "plan").is_dir():
    plan = read_masks(directory / "plan")
    overhead = similar_pairs(plan)
    both = closest.keys() & overhead.keys()
    buildings = {item["Id"] for item in roster if item["Category"] == "Building"}
    mobile = {pair: score for pair, score in overhead.items() if not buildings.issuperset(pair)}
    print(f"{len(plan)} unique overhead silhouettes. {len(overhead)} pairs overlap by at least 90% from above, "
          f"including {len(mobile)} involving mobile units. {len(both)} pairs overlap by at least 90% in both views.")
    for (name, other), overlap in sorted(mobile.items(), key=lambda item: -item[1])[:5]:
        print(f"Overhead {overlap:.2%} {name} and {other}")
    if both:
        for name, other in sorted(both)[:10]:
            print(f"{name} and {other} (guide {closest[name, other]:.2%}, overhead {overhead[name, other]:.2%})")
