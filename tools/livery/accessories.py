"""Hot-rod accessories for the Yeti's truck: chrome stacks, roof air horns, a front plow and Christmas bulbs on the trailer.

The owner asked to see the accessories with the stolen Santa's Workshop livery (2026-12-04). Parts are simple flat-coloured
boxes and prisms in the Open World truck's frame (metres, Y up, +Z forward, left = +X, from tools/trailer/open-world-truck.json),
with triangles wound counter-clockwise from outside. The generated C# mirrors X and reverses the winding for Unity, the same
conversion as tools/trailer/export_cs.py. Run from the repo root:

	python3 tools/livery/accessories.py > SantasWorkshop/src/TruckAccessories.cs
"""

import math

PALETTE = {
	'chrome': (198, 206, 214),
	'chrome_dark': (96, 104, 114),
	'steel': (70, 76, 84),
	'hazard': (240, 190, 40),
	'red': (236, 48, 40),
	'green': (60, 200, 80),
	'gold': (250, 200, 60),
	'blue': (70, 140, 250),
	'wire': (30, 44, 30),
}
COLOURS = list(PALETTE)
BULBS = ['red', 'green', 'gold', 'blue']


class Parts:
	def __init__(self):
		self.tris = {'tractor': [], 'trailer': []}

	def quad(self, group, colour, a, b, c, d):
		"""Counter-clockwise a, b, c, d seen from the side the face points to."""
		n = normal(a, b, c)
		self.tris[group].append((colour, (a, b, c), n))
		self.tris[group].append((colour, (a, c, d), n))

	def box(self, group, colour, lo, hi):
		x0, y0, z0 = lo
		x1, y1, z1 = hi
		p = lambda i, j, k: ((x0, x1)[i], (y0, y1)[j], (z0, z1)[k])
		self.quad(group, colour, p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1))
		self.quad(group, colour, p(0, 0, 1), p(0, 1, 1), p(0, 1, 0), p(0, 0, 0))
		self.quad(group, colour, p(0, 1, 0), p(0, 1, 1), p(1, 1, 1), p(1, 1, 0))
		self.quad(group, colour, p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1))
		self.quad(group, colour, p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1))
		self.quad(group, colour, p(1, 0, 0), p(0, 0, 0), p(0, 1, 0), p(1, 1, 0))

	def column(self, group, colour, x, z, y0, y1, r, sides=8, cap=True):
		"""An upright prism; eight sides keep the chrome blocky like the rest of the game."""
		ring = [(x + r * math.cos(2 * math.pi * (i + 0.5) / sides), z + r * math.sin(2 * math.pi * (i + 0.5) / sides))
			for i in range(sides)]
		for i in range(sides):
			(ax, az), (bx, bz) = ring[i], ring[(i + 1) % sides]
			self.quad(group, colour, (bx, y0, bz), (ax, y0, az), (ax, y1, az), (bx, y1, bz))
		if cap:
			for i in range(sides):
				(ax, az), (bx, bz) = ring[i], ring[(i + 1) % sides]
				self.tris[group].append((colour, ((x, y1, z), (bx, y1, bz), (ax, y1, az)), (0.0, 1.0, 0.0)))

	def horn(self, group, colour, x, y, z0, z1, r0, r1, sides=6):
		"""A flared trumpet lying along Z: narrow at z0, opening forward at z1."""
		ring = lambda zz, r: [(x + r * math.cos(2 * math.pi * i / sides), y + r * math.sin(2 * math.pi * i / sides), zz)
			for i in range(sides)]
		back, front = ring(z0, r0), ring(z1, r1)
		for i in range(sides):
			j = (i + 1) % sides
			self.quad(group, colour, back[i], back[j], front[j], front[i])
		for i in range(sides):
			j = (i + 1) % sides
			self.tris[group].append(('chrome_dark', ((x, y, z1 - 0.02), front[i], front[j]), (0.0, 0.0, 1.0)))


def normal(a, b, c):
	u = [b[i] - a[i] for i in range(3)]
	v = [c[i] - a[i] for i in range(3)]
	n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
	length = math.sqrt(sum(x * x for x in n)) or 1.0
	return tuple(x / length for x in n)


def build():
	p = Parts()
	# Twin stacks behind the cab, outboard of the sleeper, with a dark tip and a mounting band.
	for side in (1, -1):
		x = side * 1.30
		p.column('tractor', 'chrome', x, 0.95, 1.05, 4.35, 0.13)
		p.column('tractor', 'chrome_dark', x, 0.95, 4.35, 4.55, 0.11)
		p.column('tractor', 'chrome_dark', x, 0.95, 2.20, 2.32, 0.16, cap=False)
		p.box('tractor', 'chrome_dark', (min(x, side * 1.17), 2.22, 0.90), (max(x, side * 1.17), 2.30, 1.00))
	# Air horns on the cab roof, pointing forward.
	for x, length in ((0.45, 0.85), (0.15, 0.65), (-0.15, 0.65), (-0.45, 0.85)):
		p.horn('tractor', 'chrome', x, 3.04, 2.95, 2.95 + length, 0.04, 0.10)
	p.box('tractor', 'chrome_dark', (-0.6, 2.94, 2.92), (0.6, 2.99, 3.05))
	# Front plow: a raked blade on two arms ahead of the bumper, steel with a hazard top edge.
	z_top, z_bottom, y_bottom, y_top, half = 6.05, 6.45, 0.28, 1.20, 1.45
	p.quad('tractor', 'steel', (-half, y_bottom, z_bottom), (half, y_bottom, z_bottom), (half, y_top, z_top), (-half, y_top, z_top))
	p.quad('tractor', 'steel', (half, y_bottom, z_bottom - 0.08), (-half, y_bottom, z_bottom - 0.08), (-half, y_top, z_top - 0.08), (half, y_top, z_top - 0.08))
	p.box('tractor', 'hazard', (-half, y_top - 0.05, z_top - 0.10), (half, y_top + 0.06, z_top + 0.02))
	for x in (0.75, -0.75):
		p.box('tractor', 'steel', (x - 0.08, 0.55, 5.50), (x + 0.08, 0.72, 6.20))
	# Christmas bulbs along both upper edges of the trailer, hanging on a sagging wire.
	half_w, top = 1.295, 4.11
	z, i = 0.80, 0
	while z > -15.1:
		sag = 0.10 if i % 2 else 0.18
		for side in (1, -1):
			x = side * (half_w + 0.03)
			p.box('trailer', 'wire', (min(x, x + side * 0.02), top - sag - 0.01, z - 0.30), (max(x, x + side * 0.02), top - sag + 0.01, z + 0.30))
			p.box('trailer', BULBS[i % 4], (min(x - side * 0.03, x + side * 0.09), top - sag - 0.16, z - 0.06),
				(max(x - side * 0.03, x + side * 0.09), top - sag - 0.02, z + 0.06))
		z -= 0.60
		i += 1
	return p


def emit(p):
	lines = [
		'// Generated by tools/livery/accessories.py. Do not edit by hand.',
		'using UnityEngine;',
		'',
		'namespace HalfGripSantasWorkshop',
		'{',
		'\t/// <summary>Hot-rod accessories in Unity truck coordinates (metres): stacks, horns, plow and trailer bulbs.</summary>',
		'\tinternal static class TruckAccessories',
		'\t{',
		'\t\tinternal static readonly Color32[] Palette =',
		'\t\t{',
	]
	for name in COLOURS:
		r, g, b = PALETTE[name]
		lines.append(f'\t\t\tnew Color32({r}, {g}, {b}, 255), // {name}')
	lines.append('\t\t};')
	for group in ('tractor', 'trailer'):
		verts, subs = [], {c: [] for c in COLOURS}
		for colour, tri, n in p.tris[group]:
			start = len(verts)
			# Unity: mirror X, reverse winding.
			for v in reversed(tri):
				verts.append((-v[0], v[1], v[2], -n[0], n[1], n[2]))
			subs[colour].extend((start, start + 1, start + 2))
		name = group.capitalize()
		lines.append(f'\t\t/// <summary>{name} vertices: position then normal.</summary>')
		lines.append(f'\t\tinternal static readonly float[] {name}Vertices =')
		lines.append('\t\t{')
		for v in verts:
			lines.append('\t\t\t' + ', '.join(f'{c:.3f}f' for c in v) + ',')
		lines.append('\t\t};')
		lines.append(f'\t\t/// <summary>{name} triangles per palette entry.</summary>')
		lines.append(f'\t\tinternal static readonly int[][] {name}Triangles =')
		lines.append('\t\t{')
		for c in COLOURS:
			lines.append('\t\t\tnew int[] { ' + ', '.join(map(str, subs[c])) + ' },')
		lines.append('\t\t};')
	lines += ['\t}', '}', '']
	return '\n'.join(lines)


if __name__ == '__main__':
	print(emit(build()), end='')
