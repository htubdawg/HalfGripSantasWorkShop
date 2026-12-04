"""Render the truck shell with the painted atlas, without Blender, to check the livery before it ships.

A small numpy rasterizer: perspective camera, depth buffer, nearest-neighbour texture lookup and one directional light, plus
a 4x pixelated copy of each view to see what survives Half Grip's pixelization. The accessories from accessories.py are drawn in their flat
colours. The rear assembly (doors and bay) has its own materials and is left out. Run from the repo root: python3 tools/livery/preview.py <out.png>
"""

import json
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import accessories
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
W, H = 720, 400


def load():
	truck = json.loads((ROOT / 'tools/trailer/open-world-truck.json').read_text())
	parts = []
	kz = truck['kingpin'][2]
	for name, dz in (('tractor', 0.0), ('trailer', kz)):
		m = truck[name]
		pos = np.array(m['pos'], float).reshape(-1, 3)
		pos[:, 2] += dz
		parts.append((pos, np.array(m['nrm'], float).reshape(-1, 3), np.array(m['uv'], float).reshape(-1, 2),
			np.array(m['idx'], int).reshape(-1, 3)))
	wheel = truck['wheel']
	wpos = np.array(wheel['pos'], float).reshape(-1, 3)
	for x, z, _ in truck['tractor_wheels'] + [[x, z + kz, f] for x, z, f in truck['trailer_wheels']]:
		parts.append((wpos + [x, truck['tyre_r'], z], np.array(wheel['nrm'], float).reshape(-1, 3),
			np.array(wheel['uv'], float).reshape(-1, 2), np.array(wheel['idx'], int).reshape(-1, 3)))
	extras = accessories.build()
	swatch = np.array([accessories.PALETTE[c] for c in accessories.COLOURS], float)
	for group, dz in (('tractor', 0.0), ('trailer', kz)):
		tris = extras.tris[group]
		pos = np.array([v for _, tri, _ in tris for v in tri], float)
		pos[:, 2] += dz
		nrm = np.repeat(np.array([n for _, _, n in tris], float), 3, axis=0)
		colour = np.repeat([accessories.COLOURS.index(c) for c, _, _ in tris], 3)
		parts.append((pos, nrm, swatch[colour], np.arange(len(pos)).reshape(-1, 3)))
	return parts


def render(parts, tex, eye, target):
	eye, target = np.array(eye, float), np.array(target, float)
	f = target - eye
	f /= np.linalg.norm(f)
	r = np.cross(f, [0, 1, 0])
	r /= np.linalg.norm(r)
	u = np.cross(r, f)
	img = np.zeros((H, W, 3))
	img[:] = (18, 24, 44)
	depth = np.full((H, W), np.inf)
	light = np.array([0.4, 0.8, 0.45])
	light /= np.linalg.norm(light)
	th, tw = tex.shape[:2]
	focal = 1.1 * W
	for pos, nrm, uv, idx in parts:
		rel = pos - eye
		cx, cy, cz = rel @ r, rel @ u, rel @ f
		sx = W / 2 + focal * cx / cz
		sy = H / 2 - focal * cy / cz
		for a, b, c in idx:
			if min(cz[a], cz[b], cz[c]) < 0.1:
				continue
			x0, x1 = int(max(0, min(sx[a], sx[b], sx[c]))), int(min(W - 1, max(sx[a], sx[b], sx[c])) + 1)
			y0, y1 = int(max(0, min(sy[a], sy[b], sy[c]))), int(min(H - 1, max(sy[a], sy[b], sy[c])) + 1)
			if x0 >= x1 or y0 >= y1:
				continue
			area = (sx[b] - sx[a]) * (sy[c] - sy[a]) - (sx[c] - sx[a]) * (sy[b] - sy[a])
			if abs(area) < 1e-9:
				continue
			gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
			w1 = ((sx[c] - sx[a]) * (gy - sy[a]) - (sy[c] - sy[a]) * (gx - sx[a])) / -area
			w2 = ((sx[b] - sx[a]) * (gy - sy[a]) - (sy[b] - sy[a]) * (gx - sx[a])) / area
			w0 = 1 - w1 - w2
			inside = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
			if not inside.any():
				continue
			iz = w0 / cz[a] + w1 / cz[b] + w2 / cz[c]
			z = 1 / iz
			sub = depth[y0:y1, x0:x1]
			m = inside & (z < sub)
			if not m.any():
				continue
			if uv.shape[1] == 3:
				n = nrm[a] + nrm[b] + nrm[c]
				n /= np.linalg.norm(n) + 1e-9
				sub[m] = z[m]
				img[y0:y1, x0:x1][m] = uv[a] * (0.45 + 0.55 * max(0.0, float(n @ light)))
				continue
			pu = (w0 * uv[a, 0] / cz[a] + w1 * uv[b, 0] / cz[b] + w2 * uv[c, 0] / cz[c]) * z
			pv = (w0 * uv[a, 1] / cz[a] + w1 * uv[b, 1] / cz[b] + w2 * uv[c, 1] / cz[c]) * z
			tx = np.clip((pu * tw).astype(int), 0, tw - 1)
			ty = np.clip(((1 - pv) * th).astype(int), 0, th - 1)
			n = nrm[a] + nrm[b] + nrm[c]
			n /= np.linalg.norm(n) + 1e-9
			shade = 0.45 + 0.55 * max(0.0, float(n @ light))
			sub[m] = z[m]
			img[y0:y1, x0:x1][m] = tex[ty[m], tx[m]] * shade
	return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))


def main():
	out = Path(sys.argv[1])
	tex = np.array(Image.open(ROOT / 'SantasWorkshop/textures/truck.png').convert('RGB'), float)
	parts = load()
	views = [render(parts, tex, (14, 4.5, 12), (0, 2, -5)), render(parts, tex, (-24, 5, 2), (0, 2, -6)),
		render(parts, tex, (-6, 5.5, 13), (0, 2, 3))]
	rows = []
	for v in views:
		pix = v.resize((W // 4, H // 4), Image.NEAREST).resize((W, H), Image.NEAREST)
		row = Image.new('RGB', (W * 2, H))
		row.paste(v, (0, 0))
		row.paste(pix, (W, 0))
		rows.append(row)
	sheet = Image.new('RGB', (W * 2, H * len(rows)))
	for i, row in enumerate(rows):
		sheet.paste(row, (0, i * H))
	sheet.save(out)


if __name__ == '__main__':
	main()
