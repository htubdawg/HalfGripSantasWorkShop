"""Generate the Yeti in Blender, in metres with Z up and the face toward -Y."""

import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from surface_nets import surface_nets


def merge(a, b, width):
    overlap = np.maximum(width - np.abs(a - b), 0.0) / width
    return np.minimum(a, b) - overlap * overlap * width * 0.25


class Sculpt:
    def __init__(self):
        self.forms = []

    def oval(self, center, radii, blend=0.045, axis=None, taper=0.0):
        center = np.asarray(center)
        radii = np.asarray(radii)
        frame = None
        if axis is not None:
            long = np.asarray(axis, dtype=float)
            long /= np.linalg.norm(long)
            side = np.cross(long, (0, 1, 0))
            if np.linalg.norm(side) < 1e-5:
                side = np.cross(long, (1, 0, 0))
            side /= np.linalg.norm(side)
            frame = np.stack((side, np.cross(long, side), long), axis=1)
        self.forms.append((center, radii, blend, frame, taper))

    def limb(self, start, end, width, depth, blend=0.055):
        start, end = np.asarray(start), np.asarray(end)
        axis = end - start
        self.oval((start + end) * 0.5, (width, depth, np.linalg.norm(axis) * 0.65), blend, axis)

    def evaluate(self, points):
        result = np.full(len(points), 10.0)
        for center, radii, blend, frame, taper in self.forms:
            # The narrow band is enough to update the minimum near the surface.
            delta = points - center
            near = np.max(np.abs(delta), axis=1) <= max(radii) + blend + 0.07
            q = delta[near]
            if frame is not None:
                q = q @ frame
            if taper:
                tip = np.clip(q[:, 2] / radii[2], -1, 1)
                q[:, :2] /= (1 - taper * tip)[:, None]
            scaled = np.sqrt(np.sum((q / radii) ** 2, axis=1))
            slope = np.sqrt(np.sum((q / (radii * radii)) ** 2, axis=1))
            distance = scaled * (scaled - 1) / np.maximum(slope, 1e-9)
            distance = np.where(scaled < 1e-6, -min(radii), distance)
            result[near] = merge(result[near], distance, blend)
        return result


def anatomy():
    body = Sculpt()
    oval = body.oval
    limb = body.limb
    oval((0, 0.075, 1.08), (0.405, 0.295, 0.315), 0.10)
    oval((0, 0.055, 1.37), (0.47, 0.325, 0.36), 0.12)
    oval((0, 0.012, 1.64), (0.59, 0.375, 0.38), 0.11)
    oval((0, 0.133, 1.81), (0.50, 0.282, 0.305), 0.10)
    limb((0, 0.09, 1.74), (0, -0.29, 2.05), 0.259, 0.205, 0.13)
    oval((0, -0.28, 2.092), (0.297, 0.297, 0.303), 0.06)
    oval((0, -0.39, 1.956), (0.253, 0.242, 0.209), 0.069)
    oval((0, -0.526, 1.855), (0.172, 0.120, 0.102), 0.038)

    for s in (-1, 1):
        limb((s * 0.18, 0.095, 1.85), (s * 0.57, 0.02, 1.76), 0.248, 0.225, 0.09)
        oval((s * 0.229, -0.161, 1.647), (0.254, 0.156, 0.190), 0.101, (s * -0.9, 0.12, 0.32))
        oval((s * 0.577, 0.002, 1.692), (0.282, 0.258, 0.288), 0.108, (s * 0.37, 0.08, -1))
        limb((s * 0.64, -0.003, 1.61), (s * 0.793, 0.039, 1.276), 0.218, 0.219)
        oval((s * 0.808, 0.027, 1.288), (0.169, 0.188, 0.18), 0.063)
        limb((s * 0.804, 0.028, 1.303), (s * 0.941, -0.175, 0.913), 0.168, 0.194, 0.065)
        oval((s * 0.951, -0.165, 0.965), (0.133, 0.15, 0.154), 0.045)
        oval((s * 0.958, -0.203, 0.827), (0.132, 0.129, 0.187), 0.048, (s * 0.15, 0.17, -1))
        for i, z in enumerate((0.712, 0.683, 0.670, 0.688)):
            x = s * (0.870 + i * 0.060)
            limb((x, -0.258, z + 0.12), (x + s * 0.014, -0.308, z), 0.041, 0.064, 0.022)
            oval((x + s * 0.012, -0.275, z - 0.011), (0.038, 0.063, 0.052), 0.022)
        limb((s * 0.865, -0.249, 0.881), (s * 0.815, -0.352, 0.760), 0.063, 0.060, 0.031)
        oval((s * 0.247, 0.053, 0.889), (0.257, 0.231, 0.337), 0.072, (s * 0.30, -0.40, -1))
        limb((s * 0.264, 0.084, 0.86), (s * 0.352, -0.091, 0.493), 0.205, 0.218)
        oval((s * 0.346, -0.098, 0.493), (0.179, 0.199, 0.167), 0.053)
        limb((s * 0.342, -0.063, 0.488), (s * 0.375, 0.038, 0.149), 0.165, 0.186)
        oval((s * 0.388, -0.064, 0.133), (0.195, 0.270, 0.150), 0.049, (s * 0.12, -0.99, -0.08))
        for i in range(4):
            oval((s * (0.27 + i * 0.087), -0.281 + 0.016 * i, 0.074),
                 (0.064, 0.137 - 0.012 * i, 0.078), 0.020)

    # The broad, flatter face is laid into the skull before carving the sockets and mouth.
    oval((0, -0.494, 2.029), (0.214, 0.166, 0.223), 0.045)
    oval((0, -0.572, 1.950), (0.168, 0.117, 0.104), 0.040)
    oval((0, -0.615, 2.056), (0.070, 0.080, 0.109), 0.027)
    oval((0, -0.658, 2.013), (0.100, 0.061, 0.051), 0.026)
    for s in (-1, 1):
        oval((s * 0.170, -0.540, 2.010), (0.096, 0.091, 0.104), 0.034)
        oval((s * 0.117, -0.586, 2.118), (0.074, 0.100, 0.151), 0.029, (s * 1, 0.28, 0.23))
        oval((s * 0.276, -0.246, 2.070), (0.062, 0.095, 0.109), 0.025, (s * 0.37, -0.05, 1))
    return body


def shag(body):
    # Each lock follows the fall of the coat. The narrow ends are turned out of the skin.
    def locks(anchor, rows, side):
        for center, radii, axis in rows:
            body.oval((side * (anchor[0] + center[0]), anchor[1] + center[1], anchor[2] + center[2]),
                      radii, 0.027, (side * axis[0], axis[1], axis[2]), taper=0.51)

    for s in (-1, 1):
        locks((0.55, 0.00, 1.72), [
            ((0.095, -0.086, -0.074), (0.147, 0.160, 0.245), (0.46, -0.08, -1)),
            ((0.139, 0.090, -0.112), (0.111, 0.141, 0.212), (0.44, 0.14, -1)),
            ((0.015, 0.170, -0.063), (0.140, 0.129, 0.250), (0.55, 0.18, -1)),
            ((-0.126, 0.193, -0.011), (0.132, 0.123, 0.270), (0.53, 0.20, -1)),
        ], s)
        locks((0.80, -0.01, 1.18), [
            ((0.009, -0.12, 0.068), (0.113, 0.114, 0.225), (0.34, -0.20, -1)),
            ((0.121, 0.00, 0.034), (0.082, 0.130, 0.232), (0.29, -0.16, -1)),
            ((0.094, 0.10, -0.022), (0.098, 0.124, 0.195), (0.25, -0.35, -1)),
        ], s)
        locks((0.27, -0.34, 2.02), [
            ((0.003, -0.069, 0.054), (0.102, 0.122, 0.202), (0.13, -0.25, -1)),
            ((0.004, 0.033, -0.063), (0.101, 0.132, 0.250), (0.42, -0.21, -1)),
            ((-0.071, -0.040, -0.137), (0.090, 0.115, 0.192), (0.32, -0.12, -1)),
            ((-0.139, -0.025, 0.239), (0.107, 0.109, 0.166), (0.65, -0.42, -1)),
        ], s)
        locks((0.31, -0.03, 0.72), [
            ((0.10, -0.08, 0.05), (0.108, 0.144, 0.220), (0.26, -0.19, -1)),
            ((0.14, 0.083, -0.08), (0.095, 0.128, 0.196), (0.17, -0.12, -1)),
            ((0.023, -0.17, -0.27), (0.109, 0.127, 0.199), (0.10, -0.18, -1)),
        ], s)
    # The chest coat hangs as one continuous bib, broad at the collar and tapered to the sternum.
    body.oval((0.0, -0.271, 1.594), (0.381, 0.172, 0.392), 0.071, (0, -0.06, -1), taper=0.58)
    body.oval((0.0, -0.267, 1.359), (0.183, 0.124, 0.281), 0.058, (0, 0.08, -1), taper=0.67)
    # Overlapping rump locks continue the back coat across the hip crease.
    body.oval((0.0, 0.241, 1.085), (0.449, 0.207, 0.366), 0.102, (0, 0.11, -1), taper=0.26)
    body.oval((-0.008, 0.352, 0.981), (0.230, 0.126, 0.288), 0.062, (-0.12, 0.05, -1), taper=0.50)
    body.oval((-0.237, 0.287, 0.964), (0.168, 0.132, 0.268), 0.065, (-0.29, 0.08, -1), taper=0.45)
    body.oval((0.244, 0.295, 0.993), (0.184, 0.139, 0.276), 0.066, (0.33, -0.04, -1), taper=0.44)
    body.oval((0.018, -0.326, 2.304), (0.131, 0.187, 0.175), 0.048, (0.36, -0.30, 1))
    body.oval((0.005, -0.391, 1.798), (0.110, 0.150, 0.228), 0.047, (0.08, -0.22, -1))
    body.oval((-0.120, 0.371, 1.673), (0.158, 0.110, 0.329), 0.05, (-0.20, -0.05, -1))
    body.oval((0.130, 0.374, 1.676), (0.150, 0.119, 0.313), 0.046, (0.22, -0.05, -1))


def cavities():
    cuts = Sculpt()
    for s in (-1, 1):
        cuts.oval((s * 0.121, -0.642, 2.078), (0.042, 0.071, 0.081), 0.014, (s * 1, 0.44, 0.08))
        cuts.oval((s * 0.051, -0.711, 1.998), (0.024, 0.032, 0.017), 0.009)
        cuts.oval((s * 0.124, -0.643, 1.910), (0.032, 0.053, 0.028), 0.014)
    cuts.oval((0, -0.663, 1.917), (0.129, 0.102, 0.037), 0.014)
    return cuts


def materials():
    colors = {
        "Glacier fur": "#BECFD9",
        "Frost tips": "#E3E8E6",
        "Blue undercoat": "#829DB3",
        "Face and extremities": "#4D6578",
        "Nose and lids": "#344656",
        "Mouth and nostrils": "#212E3A",
        "Ice blue iris": "#A0E2F4",
        "Pupil": "#243547",
        "Ivory": "#E7DEC2",
    }
    result = {}
    for name, hex_color in colors.items():
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        srgb = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
        color = [c / 12.92 if c < 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
        mat.diffuse_color = (*color, 1)
        bsdf = mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = mat.diffuse_color
        bsdf.inputs['Roughness'].default_value = 0.76
        result[name] = mat
    return result


def mesh_object(name, vertices, triangles):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices.tolist(), [], triangles.tolist())
    mesh.validate()
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def activate(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def ramp(start, end, value):
    t = max(0.0, min(1.0, (value - start) / (end - start)))
    return t * t * (3 - 2 * t)


def coat_color(p, palette):
    x, y, z = abs(p.x), p.y, p.z
    def tint(name):
        return Vector(palette[name].diffuse_color)

    frost = max(ramp(2.09, 2.38, z),
                ramp(1.65, 1.88, z) * ramp(0.31, 0.72, x))
    shade = max(ramp(1.64, 0.36, z) * ramp(0.0, 0.36, y) * 0.74,
                ramp(1.10, 0.52, z) * ramp(0.68, 1.0, x),
                ramp(0.42, 0.08, z) * 0.42)
    coat = tint("Glacier fur").lerp(tint("Frost tips"), frost)
    coat = coat.lerp(tint("Blue undercoat"), shade)
    face_outline = math.sqrt((x / 0.225) ** 2 + ((z - 2.010) / 0.209) ** 2)
    mask = ramp(1.17, 0.83, face_outline) * ramp(-0.476, -0.553, y)
    knuckles = ramp(0.817, 0.711, z) * ramp(0.748, 0.826, x) * ramp(-0.090, -0.200, y)
    toes = ramp(0.151, 0.042, z) * ramp(-0.222, -0.363, y)
    coat = coat.lerp(tint("Face and extremities"), max(mask, knuckles * 0.91, toes * 0.91))

    nose = ramp(-0.640, -0.710, y) * ramp(0.103, 0.068, x) * ramp(0.083, 0.042, abs(z - 2.014))
    eye = ramp(0.054, 0.022, abs(z - 2.077)) * ramp(0.090, 0.041, abs(x - 0.121))
    eye *= ramp(-0.632, -0.550, y) * mask
    coat = coat.lerp(tint("Nose and lids"), max(nose * 0.95, eye))
    mouth = ramp(0.068, 0.026, abs(z - 1.916)) * ramp(0.14, 0.09, x)
    mouth *= ramp(-0.635, -0.551, y) * mask
    nostril = ramp(0.028, 0.011, abs(x - 0.049)) * ramp(0.027, 0.011, abs(z - 1.997))
    nostril *= ramp(-0.706, -0.674, y) * mask
    return coat.lerp(tint("Mouth and nostrils"), max(mouth, nostril))


def finish_mesh(obj, palette):
    activate(obj)
    # Close ambiguous surface-net saddles before simplifying the sculpt.
    remesh = obj.modifiers.new("Seal the sculpt", 'REMESH')
    remesh.mode = 'VOXEL'
    remesh.voxel_size = 0.009
    bpy.ops.object.modifier_apply(modifier=remesh.name)
    modifier = obj.modifiers.new("Low-poly surface", 'DECIMATE')
    modifier.use_collapse_triangulate = True
    triangles = sum(face.loop_total - 2 for face in obj.data.polygons)
    modifier.ratio = min(1, 7000 / triangles)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    sole_z = min(vertex.co.z for vertex in obj.data.vertices)
    for vertex in obj.data.vertices:
        vertex.co.z -= sole_z
    attributes = obj.data.color_attributes
    layer = attributes.new(name="Coat", type='FLOAT_COLOR', domain='POINT')
    for vertex in obj.data.vertices:
        layer.data[vertex.index].color = coat_color(vertex.co, palette)
    attributes.active_color = layer
    material = bpy.data.materials.new("Yeti coat")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    vertex_color = nodes.new('ShaderNodeVertexColor')
    vertex_color.layer_name = layer.name
    bsdf = nodes.get('Principled BSDF')
    material.node_tree.links.new(vertex_color.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.84
    obj.data.materials.append(material)
    for face in obj.data.polygons:
        face.use_smooth = True
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(65), island_margin=0.012)
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.data.uv_layers.active.name = "Yeti UV"


def eye_and_teeth(body, palette):
    details = []
    for s in (-1, 1):
        parts = [
            ("Eye", (s * 0.117, -0.593, 2.077), (0.056, 0.062, 0.039), "Nose and lids"),
            ("Iris", (s * 0.109, -0.647, 2.076), (0.023, 0.011, 0.019), "Ice blue iris"),
            ("Pupil", (s * 0.109, -0.657, 2.076), (0.010, 0.004, 0.011), "Pupil"),
        ]
        for name, center, scale, mat in parts:
            bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, location=center)
            obj = bpy.context.object
            obj.name = name + (".L" if s > 0 else ".R")
            obj.scale = scale
            obj.data.materials.append(palette[mat])
            for face in obj.data.polygons:
                face.use_smooth = True
            details.append(obj)
        # Upper canines sit inside the carved mouth. The taper points toward the chin.
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.005, radius2=0.021, depth=0.051,
                                       location=(s * 0.090, -0.630, 1.916))
        tooth = bpy.context.object
        tooth.name = "Upper canine" + (".L" if s > 0 else ".R")
        tooth.rotation_euler.y = s * 0.15
        tooth.data.materials.append(palette["Ivory"])
        details.append(tooth)
    for detail in details:
        detail.parent = body


def main():
    output = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    field = anatomy()
    shag(field)
    cuts = cavities()

    def signed_distance(points):
        skin = -merge(-field.evaluate(points), cuts.evaluate(points), 0.014)
        return np.maximum(skin, -points[:, 2])

    vertices, faces = surface_nets(signed_distance, (-1.23, -0.80, -0.04), (1.23, 0.60, 2.53), 0.011)
    yeti = mesh_object("Yeti", vertices, faces)
    palette = materials()
    finish_mesh(yeti, palette)
    eye_and_teeth(yeti, palette)
    activate(yeti)
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "Yeti.blend"), compress=True)
    bpy.ops.export_scene.gltf(filepath=str(output / "Yeti.glb"), export_format='GLB',
                             export_animations=False, export_yup=True)


if __name__ == "__main__":
    main()
