"""Bake the painted coat in rest-space onto the approved sculpt's UVs."""

from pathlib import Path
import struct
import subprocess
import sys
from tempfile import TemporaryDirectory
import zlib

import bpy
import numpy as np


SIZE = 512
PADDING = 4


def smoothstep(start, end, value):
    weight = np.clip((value - start) / (end - start), 0.0, 1.0)
    return weight * weight * (3.0 - 2.0 * weight)


def mix(a, b, amount):
    return a * (1.0 - amount[:, None]) + b * amount[:, None]


def value_noise(points):
    """Stable trilinear noise in model space, so stroke direction survives UV seams."""
    cell = np.floor(points).astype(np.int64)
    f = points - cell
    t = f * f * (3.0 - 2.0 * f)
    noise = np.zeros(len(points))
    for i in (0, 1):
        for j in (0, 1):
            for k in (0, 1):
                x, y, z = (cell + (i, j, k)).T
                h = ((x * 73856093) ^ (y * 19349663) ^ (z * 83492791)) & 0xffffffff
                h = ((h ^ (h >> 16)) * 0x45d9f3b) & 0xffffffff
                h = ((h ^ (h >> 16)) * 0x45d9f3b) & 0xffffffff
                bias = (h ^ (h >> 16)) / 4294967295.0
                weight = np.prod(np.where((i, j, k), t, 1.0 - t), axis=1)
                noise += bias * weight
    return noise


def paint(points, guide):
    x, y, z = points.T
    side = np.abs(x)
    drift = value_noise(points * (8.0, 8.5, 6.0) + (4.3, 6.2, 1.9)) - 0.5
    broad = value_noise(points * (3.4, 3.8, 4.5) + (8.9, 3.5, 1.1)) - 0.5

    # Keep the chest a pale V and let slate wrap around it into the outer arms and legs.
    bib_width = 0.12 + 0.64 * np.clip((z - 1.19) / 0.75, 0.0, 0.55)
    bib = smoothstep(0.14, 0.0, side - bib_width + 0.12 * drift)
    bib *= smoothstep(-0.10, -0.405, y) * smoothstep(1.11, 1.36, z)
    bib *= smoothstep(2.12, 1.85, z)
    ruff = smoothstep(1.84, 2.22, z) * smoothstep(0.53, 0.22, side)
    outer_arm = smoothstep(0.46, 0.96, side + 0.10 * drift)
    front_leg = smoothstep(1.04, 0.58, z) * smoothstep(0.14, -0.16, y)
    forearm = outer_arm * smoothstep(1.52, 0.90, z + 0.22 * drift)
    flanks = smoothstep(0.18, 0.49, side + 0.16 * broad) * smoothstep(1.72, 1.25, z)
    mantle = smoothstep(-0.05, 0.33, y + 0.12 * drift) * smoothstep(0.65, 1.24, z)
    cool = np.maximum.reduce((forearm * 0.87, front_leg * 0.72, flanks * 0.77, mantle * 0.92))
    base = np.broadcast_to((154.0, 177.0, 190.0), points.shape)
    color = mix(base, (99, 123, 143), cool)
    color = mix(color, (202, 210, 208), np.maximum(bib * 0.90, ruff * 0.72))

    # Drift the strands outward along the arms and inward toward the point of the chest.
    arm_drift = smoothstep(0.47, 0.89, side)
    flow = np.column_stack((x - np.sign(x) * (1.55 - z) * (0.42 * arm_drift - 0.24 * bib), y, z))
    folds = value_noise(flow * (11.8, 12.0, 5.0) + (2.4, 6.9, 9.2))
    strands = value_noise(flow * (38.0, 41.0, 13.0) + (13.5, 3.8, 7.0))
    broken_edges = value_noise(flow * (19.0, 24.0, 15.0) + (2.6, 7.0, 5.2))
    clump = folds * 0.75 + broken_edges * 0.25
    root = smoothstep(0.54, 0.21, clump)
    tip = smoothstep(0.55, 0.80, clump * 0.85 + strands * 0.15)
    color = mix(color, (69, 94, 116), root * (0.39 + 0.05 * cool))
    color = mix(color, (216, 223, 224), tip * (0.50 - 0.22 * cool))
    color += (7.0 * broad + 11.0 * (strands - 0.5))[:, None]

    # Keep the approved face color and transition into it through the painted ruff.
    face_outline = np.hypot(side / 0.230, (z - 2.010) / 0.215)
    face = smoothstep(1.19, 0.87, face_outline) * smoothstep(-0.465, -0.560, y)
    face = np.maximum(face, smoothstep(-0.571, -0.643, y) * smoothstep(1.72, 1.91, z))
    finger = smoothstep(0.832, 0.708, z) * smoothstep(0.76, 0.84, side) * smoothstep(-0.095, -0.269, y)
    toe = smoothstep(0.137, 0.030, z) * smoothstep(-0.221, -0.361, y)
    color = mix(color, guide, np.maximum.reduce((face, finger * 0.64, toe * 0.63)))
    return np.rint(np.clip(color, 0, 255)).astype(np.uint8)


def rasterize(mesh):
    """Sample the exact saved UVs, interpolating each texel's rest position and guide color."""
    positions = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    guide = np.zeros_like(positions)
    covered = np.zeros((SIZE, SIZE), dtype=bool)
    interior = np.zeros_like(covered)
    coords = np.array([tuple(v.co) for v in mesh.vertices])
    colors = np.array([tuple(v.color_srgb)[:3] for v in mesh.color_attributes["Coat"].data])
    uv_layer = mesh.uv_layers["Yeti UV"].data
    mesh.calc_loop_triangles()

    for tri in mesh.loop_triangles:
        uv = np.array([tuple(uv_layer[i].uv) for i in tri.loops]) * SIZE
        low = np.maximum(np.ceil(uv.min(axis=0) - 0.5).astype(int), 0)
        high = np.minimum(np.floor(uv.max(axis=0) - 0.5).astype(int), SIZE - 1)
        left, right = uv[1:] - uv[0]
        area = left[0] * right[1] - left[1] * right[0]
        if abs(area) < 1e-10 or np.any(low > high):
            continue
        x, y = np.meshgrid(np.arange(low[0], high[0] + 1), np.arange(low[1], high[1] + 1))
        qx, qy = x + 0.5 - uv[0, 0], y + 0.5 - uv[0, 1]
        a = (qx * right[1] - qy * right[0]) / area
        b = (left[0] * qy - left[1] * qx) / area
        weights = np.stack((1 - a - b, a, b), axis=-1)
        tight = (weights > 1e-5).all(axis=-1)
        if np.any(interior[y[tight], x[tight]]):
            raise ValueError("The body UVs overlap inside a triangle.")
        interior[y[tight], x[tight]] = True
        hit = (weights >= -1e-7).all(axis=-1)
        indices = list(tri.vertices)
        positions[y[hit], x[hit]] = weights[hit] @ coords[indices]
        guide[y[hit], x[hit]] = weights[hit] @ colors[indices]
        covered[y[hit], x[hit]] = True

    return positions[covered], guide[covered] * 255.0, covered


def pad(image, mask):
    # Propagate edge colors into the gutters while leaving occupied texels untouched.
    occupied = mask.copy()
    for _ in range(PADDING):
        extended = occupied.copy()
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)):
            src = (slice(max(-dy, 0), SIZE - max(dy, 0)), slice(max(-dx, 0), SIZE - max(dx, 0)))
            dst = (slice(max(dy, 0), SIZE - max(-dy, 0)), slice(max(dx, 0), SIZE - max(-dx, 0)))
            added = occupied[src] & ~extended[dst]
            image[dst][added] = image[src][added]
            extended[dst][added] = True
        occupied = extended


def write_png(path, image):
    """Write byte-exact sRGB pixels. Blender and UV coordinates use bottom-up rows."""
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    rows = b"".join(b"\x00" + row.tobytes() for row in image[::-1])
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, 2, 0, 0, 0))
        + chunk(b"sRGB", b"\x00")
        + chunk(b"IDAT", zlib.compress(rows, level=9))
        + chunk(b"IEND", b"")
    )


def prepare_uv(mesh, python):
    """Replace the overlapping review charts on a newly sculpted body."""
    mesh.calc_loop_triangles()
    vertices = np.array([tuple(vertex.co) for vertex in mesh.vertices], dtype=np.float32)
    triangles = np.array([tuple(tri.vertices) for tri in mesh.loop_triangles], dtype=np.uint32)
    with TemporaryDirectory(prefix="yeti-uv-") as folder:
        source = Path(folder) / "coat-mesh.npz"
        np.savez(source, vertices=vertices, triangles=triangles)
        unwrap = Path(__file__).with_name("unwrap_coat.py")
        subprocess.run([python, str(unwrap), str(source)], check=True)
        uvs = np.load(source.with_name("coat-uv.npy"))

    layer = mesh.uv_layers["Yeti UV"].data
    for triangle, coords in zip(mesh.loop_triangles, uvs):
        for index, uv in zip(triangle.loops, coords):
            layer[index].uv = uv


def apply_material(body, path):
    material = body.data.materials[0]
    tree = material.node_tree
    bsdf = tree.nodes.get("Principled BSDF")
    # Retain the original coat attribute as a paint guide, but keep it out of the texture sampler.
    for node in list(tree.nodes):
        if node.type in {"VERTEX_COLOR", "TEX_IMAGE", "UVMAP"}:
            tree.nodes.remove(node)

    uv = tree.nodes.new("ShaderNodeUVMap")
    uv.uv_map = "Yeti UV"
    uv.location = (-540, 260)
    image = bpy.data.images.load(str(path), check_existing=False)
    image.pack()
    image.filepath = "//" + path.name
    tex = tree.nodes.new("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = 'Closest'
    tex.extension = 'EXTEND'
    tex.location = (-320, 260)
    tree.links.new(uv.outputs["UV"], tex.inputs["Vector"])
    tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    output = Path(args[0]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    body = bpy.data.objects["Yeti"]
    if len(args) > 1:
        prepare_uv(body.data, args[1])
    points, guide, mask = rasterize(body.data)
    atlas = np.full((SIZE, SIZE, 3), (106, 126, 145), dtype=np.uint8)
    atlas[mask] = np.rint(np.clip(guide, 0, 255)).astype(np.uint8)
    write_png(output / "uv_guide.png", atlas)
    path = output / "Yeti-coat.png"
    atlas[mask] = paint(points, guide)
    pad(atlas, mask)
    write_png(path, atlas)
    apply_material(body, path)

    print(f"Baked {mask.sum():,} occupied texels on the approved {SIZE}x{SIZE} atlas.")
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "Yeti.blend"), compress=True)
    bpy.ops.export_scene.gltf(filepath=str(output / "Yeti.glb"), export_format='GLB',
                             export_animations=False, export_yup=True, export_vertex_color='NONE',
                             export_all_vertex_colors=False, export_active_vertex_color_when_no_material=False)


if __name__ == "__main__":
    main()
