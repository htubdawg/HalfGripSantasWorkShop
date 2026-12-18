"""Draw the chase roads from routecheck's CSV (leg, x, z per line) as a top-down layout PNG.

Usage: python3 tools/routecheck/plot.py legs.csv out.png
The road is drawn at its real width (44 units) so overlaps and clearances read at a glance.
"""
import csv
import sys
from PIL import Image, ImageDraw, ImageFont

NAMES = ["Arctic staging", "Arctic Glacier (P1)", "Glacier road", "North Pole Crossing (P2)", "Pole road",
         "Village Streets (P3)", "Toy Works road (P4)", "Frozen Lake (P5)", "Arctic exit"]
COLOURS = [(150, 160, 175), (90, 170, 230), (150, 160, 175), (220, 70, 80), (150, 160, 175),
           (240, 180, 60), (180, 120, 220), (90, 210, 200), (150, 160, 175)]
legs = {}
marks = []
with open(sys.argv[1]) as f:
    for row in csv.reader(f):
        if row[0] == "mark":
            marks.append((row[1], float(row[2]), float(row[3])))
            continue
        legs.setdefault(int(row[0]), []).append((float(row[1]), float(row[2])))
xs = [p[0] for pts in legs.values() for p in pts]
zs = [p[1] for pts in legs.values() for p in pts]
pad = 300
minx, maxx, minz, maxz = min(xs) - pad, max(xs) + pad, min(zs) - pad, max(zs) + pad
scale = 2400 / (maxx - minx)
W, H = int((maxx - minx) * scale), int((maxz - minz) * scale) + 60
img = Image.new("RGB", (W, H), (22, 28, 40))
d = ImageDraw.Draw(img)
def px(x, z):
    return ((x - minx) * scale, (maxz - z) * scale)
# Grid every 1000 units (about 300 m).
for gx in range(int(minx // 1000) * 1000, int(maxx) + 1, 1000):
    d.line([px(gx, minz), px(gx, maxz)], fill=(34, 42, 58))
for gz in range(int(minz // 1000) * 1000, int(maxz) + 1, 1000):
    d.line([px(minx, gz), px(maxx, gz)], fill=(34, 42, 58))
width = max(2, int(44 * scale))
for leg in sorted(legs, key=lambda l: l % 2 == 1):
    pts = [px(*p) for p in legs[leg]]
    d.line(pts, fill=COLOURS[leg], width=width, joint="curve")
for leg, pts in legs.items():
    # Direction arrows every ~600 units.
    step = 150
    for i in range(step, len(pts) - 2, step):
        (x0, z0), (x1, z1) = px(*pts[i]), px(*pts[i + 2])
        dx, dz = x1 - x0, z1 - z0
        n = (dx * dx + dz * dz) ** 0.5 or 1
        dx, dz = dx / n * 9, dz / n * 9
        d.polygon([(x1 + dx, z1 + dz), (x1 - dz * 0.7, z1 + dx * 0.7), (x1 + dz * 0.7, z1 - dx * 0.7)], fill=(250, 250, 250))
try:
    font = ImageFont.truetype("DejaVuSans.ttf", 22)
except OSError:
    font = ImageFont.load_default()
for label, x, z in marks:
    X, Z = px(x, z)
    d.ellipse([X - 6, Z - 6, X + 6, Z + 6], fill=(255, 255, 255))
    d.text((X + 9, Z - 12), label, fill=(255, 255, 255), font=font)
y = H - 50
x = 10
for leg in (1, 3, 5, 6, 7):
    d.rectangle([x, y, x + 24, y + 24], fill=COLOURS[leg])
    d.text((x + 30, y), NAMES[leg], fill=(230, 230, 230), font=font)
    x += 60 + int(d.textlength(NAMES[leg], font=font))
d.text((W - 330, y), "grid lines every 1000 units", fill=(160, 170, 190), font=font)
img.save(sys.argv[2])
print(f"wrote {sys.argv[2]} {W}x{H}")
