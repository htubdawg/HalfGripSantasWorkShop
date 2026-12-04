"""Paint the Yeti's stolen Santa's Workshop livery over Open World's truck atlas.

The owner chose a hijacked Santa's Workshop delivery rig with hot-rod touches (2026-12-04): red cab and chassis, white
trailer sides with big gold lettering torn by claw marks, a blue Yeti scrawl, candy-cane skirts, icy-blue flames on the cab
and a string of Christmas bulbs along the trailer roof line. Shapes are large so they survive Half Grip's pixelization.

Reads tools/livery/truck-warp.png (Open World's atlas, copied from htubdawg/HalfGripOpenWorld OpenWorld/textures/truck.png at
008ce305da0c8991e85a5bee0bd0cc6b51bfc48e) and writes SantasWorkshop/textures/truck.png. The UV rectangles below come from
tools/trailer/open-world-truck.json. Run from the repo root: python3 tools/livery/paint.py
"""

from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]

WHITE = (236, 236, 230)
RIB = (206, 208, 204)
RED = (178, 22, 30)
RED_DARK = (110, 12, 18)
RED_LIGHT = (222, 58, 52)
GOLD = (240, 190, 52)
GOLD_DARK = (150, 92, 18)
CLAW = (34, 30, 34)
CLAW_EDGE = (120, 16, 22)
SCRAWL = (52, 118, 196)
SCRAWL_DARK = (26, 62, 120)
ICE = (150, 220, 250)
ICE_DEEP = (60, 150, 220)
WIRE = (30, 44, 30)
BULBS = [(236, 48, 40), (60, 200, 80), (250, 200, 60), (70, 140, 250)]

# Trailer sides: (x0, y0, x1, y1, front_on_left). Left (+X) side has the front at small u, right side at large u.
SIDES = [(249, 3, 732, 87, True), (3, 169, 486, 253, False)]
TRAILER_FRONT = (33, 3, 135, 115)
CAB_SIDES = [(494, 208, 580, 245, True), (590, 208, 676, 245, False)]
HOOD = (744, 169, 826, 215)

FONT = {
	'S': ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
	'A': ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
	'N': ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
	'T': ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
	"'": ["01", "01", "10", "00", "00", "00", "00"],
	'W': ["10001", "10001", "10001", "10101", "10101", "11011", "10001"],
	'O': ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
	'R': ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
	'K': ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
	'H': ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
	'P': ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
	'Y': ["10001", "10001", "11011", "01110", "00100", "00100", "00100"],
	'E': ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
	'I': ["111", "010", "010", "010", "010", "010", "111"],
	'!': ["1", "1", "1", "1", "1", "0", "1"],
	' ': ["000", "000", "000", "000", "000", "000", "000"],
}


def rect(px, x0, y0, x1, y1, color):
	for y in range(y0, y1 + 1):
		for x in range(x0, x1 + 1):
			px[x, y] = color


def text_width(text, scale):
	return sum((len(FONT[c][0]) + 1) * scale for c in text) - scale


def text(px, x, y, message, scale, color, shadow=None, slant=0):
	"""Blocky lettering; slant shifts each glyph row to give the scrawl a hand-painted lean."""
	for c in message:
		glyph = FONT[c]
		for gy, row in enumerate(glyph):
			lean = (len(glyph) - 1 - gy) * slant
			for gx, bit in enumerate(row):
				if bit != '1':
					continue
				for sy in range(scale):
					for sx in range(scale):
						X, Y = x + gx * scale + sx + lean, y + gy * scale + sy
						if shadow:
							px[X + 1, Y + 1] = shadow
				for sy in range(scale):
					for sx in range(scale):
						px[x + gx * scale + sx + lean, y + gy * scale + sy] = color
		x += (len(glyph[0]) + 1) * scale


def recolour_green(img):
	"""Open World's teal parts (cab, tanks, skirts) become Santa red, keeping their shading."""
	px = img.load()
	for y in range(img.height):
		for x in range(img.width):
			r, g, b = px[x, y]
			if g > r + 40 and g > b:
				lum = g
				if lum < 120:
					px[x, y] = RED_DARK
				elif lum < 175:
					px[x, y] = RED
				else:
					px[x, y] = RED_LIGHT


def candy_band(px, x0, y0, x1, y1):
	for y in range(y0, y1 + 1):
		for x in range(x0, x1 + 1):
			px[x, y] = RED if ((x + y) // 5) % 2 == 0 else WHITE


def bulbs(px, x0, y, x1):
	"""A sagging wire with alternating bulbs; each bulb gets a bright core so it reads at night."""
	for x in range(x0, x1 + 1):
		sag = (abs(((x - x0) % 24) - 12) * -1 + 12) // 4
		px[x, y + sag] = WIRE
		if (x - x0) % 24 == 12:
			color = BULBS[((x - x0) // 24) % len(BULBS)]
			rect(px, x - 2, y + sag + 1, x + 2, y + sag + 5, color)
			rect(px, x - 1, y + sag + 2, x, y + sag + 3, tuple(min(255, c + 80) for c in color))


def claw(px, x, y, length):
	"""Three parallel slashes falling to the rear-left, dark centre with a torn red edge."""
	for k in range(3):
		for i in range(length):
			X, Y = x + k * 7 + i // 2, y + i
			px[X, Y] = CLAW
			px[X + 1, Y] = CLAW
			px[X + 2, Y] = CLAW_EDGE


def side(px, x0, y0, x1, y1, front_left):
	rect(px, x0, y0, x1, y1, WHITE)
	for x in range(x0 + 20, x1, 40):
		rect(px, x, y0, x, y1, RIB)
	rect(px, x0, y0, x1, y0 + 3, RED)
	candy_band(px, x0, y1 - 10, x1, y1)
	bulbs(px, x0, y0 + 5, x1)
	width = x1 - x0
	title_x = x0 + 26 if front_left else x1 - 26 - text_width("SANTA'S", 4)
	text(px, title_x, y0 + 16, "SANTA'S", 4, GOLD, GOLD_DARK)
	line2 = x0 + 18 if front_left else x1 - 18 - text_width("WORKSHOP", 4)
	text(px, line2, y0 + 48, "WORKSHOP", 4, GOLD, GOLD_DARK)
	claw(px, (title_x + 40) if front_left else (title_x + 70), y0 + 12, 58)
	scrawl_w = text_width("YETI!", 5)
	sx = x1 - 40 - scrawl_w if front_left else x0 + 40
	text(px, sx, y0 + 22, "YETI!", 5, SCRAWL, SCRAWL_DARK, slant=1)
	for i, dx in enumerate((4, 17, 33, 48)):
		rect(px, sx + dx + 2, y0 + 57, sx + dx + 2, y0 + 60 + (i % 3) * 3, SCRAWL)
	del width


def flames(px, x0, y0, x1, y1, front_left):
	"""Icy-blue hot-rod flames licking back from the cab's front edge."""
	rect(px, x0, y0, x1, y1, RED)
	h = y1 - y0
	tongues = [(0.2, 0.8), (0.5, 1.0), (0.8, 0.65)]
	for frac, reach in tongues:
		cy = y0 + int(frac * h)
		length = int((x1 - x0) * reach)
		for i in range(length):
			half = max(0, int((1 - i / length) * h * 0.16))
			x = x0 + i if front_left else x1 - i
			wave = ((i // 10) % 2)
			for dy in range(-half, half + 1):
				y = cy + dy + wave
				if y0 <= y <= y1:
					px[x, y] = ICE_DEEP if abs(dy) == half else ICE


def main():
	img = Image.open(ROOT / 'tools/livery/truck-warp.png').convert('RGB')
	recolour_green(img)
	px = img.load()
	for s in SIDES:
		side(px, *s)
	x0, y0, x1, y1 = TRAILER_FRONT
	rect(px, x0, y0, x1, y1, WHITE)
	candy_band(px, x0, y1 - 10, x1, y1)
	bulbs(px, x0, y0 + 4, x1)
	for c in CAB_SIDES:
		flames(px, *c)
	x0, y0, x1, y1 = HOOD
	rect(px, x0, y0, x1, y1, RED)
	candy_band(px, x0, y0, x1, y0 + 5)
	text(px, x0 + (x1 - x0 - text_width("HO HO", 2)) // 2, y0 + 20, "HO HO", 2, GOLD, GOLD_DARK)
	img.save(ROOT / 'SantasWorkshop/textures/truck.png')


if __name__ == '__main__':
	main()
