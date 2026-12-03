"""Build the rear bay of the boss trailer in Blender, in metres."""

import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

# Envelope from HalfGripOpenWorld/tools/truck/truck.py at 008ce305da0c8991e85a5bee0bd0cc6b51bfc48e.
# Blender +Y is aft. In the GLB, Y is up and +Z is forward, with the origin under the kingpin.
HALF_WIDTH = 1.295
REAR = 16.15 - 0.91
FLOOR, ROOF = 1.27, 4.11
PLATFORM_HEIGHT = 1.38
STAND_Y = REAR - 1.00
OPEN_FRAME = 25
OPEN_ANGLE = 113


def paint(name, hex_code, metallic=0.0):
    color = [int(hex_code[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    linear = tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in color)
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*linear, 1)
    material.use_nodes = True
    surface = material.node_tree.nodes['Principled BSDF']
    surface.inputs['Base Color'].default_value = material.diffuse_color
    surface.inputs['Roughness'].default_value = 0.82
    surface.inputs['Metallic'].default_value = metallic
    return material


class Panels:
    """Collect flat-shaded panels into a mesh at the assembly or hinge origin."""

    def __init__(self):
        self.vertices, self.faces, self.material_indices, self.materials = [], [], [], []

    def box(self, material, x, y, z):
        a, b = x
        c, d = y
        e, f = z
        v = len(self.vertices)
        self.vertices.extend([(a, c, e), (b, c, e), (b, d, e), (a, d, e),
                              (a, c, f), (b, c, f), (b, d, f), (a, d, f)])
        if material not in self.materials:
            self.materials.append(material)
        for face in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4),
                     (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.faces.append(tuple(v + i for i in face))
            self.material_indices.append(self.materials.index(material))

    def make(self, name, origin=(0, 0, 0)):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        for material in self.materials:
            mesh.materials.append(material)
        for polygon, index in zip(mesh.polygons, self.material_indices):
            polygon.material_index = index
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.location = origin
        return obj


def make_frame(m):
    frame = Panels()
    x, y = HALF_WIDTH, REAR
    frame.box(m['steel'], (-x, x), (y - 0.20, y + 0.018), (FLOOR, PLATFORM_HEIGHT))
    frame.box(m['steel'], (-x, x), (y - 0.19, y + 0.018), (3.977, ROOF))
    for side in (-1, 1):
        post = sorted([side * (x - 0.096), side * x])
        frame.box(m['steel'], post, (y - 0.20, y + 0.018), (PLATFORM_HEIGHT, 3.977))
        # Dark gasket inside the jamb and clearance lamp on the fixed header.
        gasket = sorted([side * (x - 0.106), side * (x - 0.096)])
        frame.box(m['rubber'], gasket, (y - 0.10, y + 0.020), (PLATFORM_HEIGHT, 3.977))
        for x_light in (side * 0.95, side * 1.16):
            frame.box(m['tail'], (x_light - 0.041, x_light + 0.041),
                      (y + 0.015, y + 0.030), (1.287, 1.348))
        lamp = sorted([side * 1.19, side * 1.25])
        frame.box(m['tail'], lamp, (y + 0.016, y + 0.028), (4.035, 4.077))
    for x_light in (-0.11, 0, 0.11):
        frame.box(m['tail'], (x_light - 0.023, x_light + 0.023),
                  (y + 0.016, y + 0.028), (4.035, 4.076))
    for i in range(12):
        start = (i - 6) * 0.134
        frame.box(m['tail' if i % 2 == 0 else 'tape'], (start, start + 0.131),
                  (y + 0.017, y + 0.021), (1.302, 1.329))
    frame.make('Rear frame')


def make_bay(m):
    bay = Panels()
    x, y = HALF_WIDTH, REAR
    back = y - 1.90
    bay.box(m['black'], (-1.24, 1.24), (back - 0.06, back), (FLOOR, 4.03))
    bay.box(m['black'], (-1.24, 1.24), (back, y - 0.19), (3.977, 4.03))
    for side in (-1, 1):
        bay.box(m['black'], sorted([side * (x - 0.096), side * 1.24]),
                (back, y - 0.20), (FLOOR, 3.977))
    bay.make('Blackout liner')

    platform = Panels()
    platform.box(m['deck_edge'], (-1.193, 1.193), (back, y - 0.20), (FLOOR, 1.367))
    for i in range(10):
        start = -1.192 + i * 0.2384
        platform.box(m['deck' if i % 3 else 'deck_alt'], (start, start + 0.234),
                     (back, y - 0.23), (1.365, PLATFORM_HEIGHT))
    platform.box(m['steel'], (-1.193, 1.193), (y - 0.23, y - 0.20), (1.365, PLATFORM_HEIGHT))
    platform.make('Standing platform')


def make_door(side, m):
    door = Panels()

    def box(material, span, depth, height):
        # Build each leaf in hinge space. Span increases inwards across the closed opening.
        door.box(m[material], sorted(-side * value for value in span), depth, height)

    box('door_edge', (0.025, 1.285), (-0.019, 0.063), (1.398, 3.965))
    box('outer', (0.078, 1.248), (0.060, 0.067), (1.463, 3.901))
    box('liner', (0.078, 1.248), (-0.025, -0.015), (1.463, 3.901))
    for height in (1.51, 2.18, 2.87, 3.56, 3.83):
        box('rib', (0.076, 1.248), (-0.047, -0.023), (height, height + 0.057))
    for span in (0.115, 1.178):
        box('rib', (span, span + 0.052), (-0.055, -0.024), (1.47, 3.892))
    box('rubber', (1.280, 1.294), (-0.014, 0.055), (1.401, 3.961))
    for height in (1.65, 2.69, 3.65):
        box('steel', (-0.041, 0.042), (-0.041, 0.075), (height, height + 0.14))
        box('steel', (0.030, 0.266), (-0.074, -0.045), (height + 0.037, height + 0.105))
        box('door_edge', (0.233, 0.253), (-0.079, -0.072), (height + 0.051, height + 0.092))
    for span in (0.367, 1.062):
        box('steel', (span, span + 0.029), (0.067, 0.103), (1.443, 3.913))
        for height in (1.46, 2.16, 3.848):
            box('door_edge', (span - 0.021, span + 0.060), (0.064, 0.111), (height, height + 0.047))
        box('steel', (span - 0.093, span + 0.048), (0.098, 0.125), (2.17, 2.197))

    name = 'Left door' if side > 0 else 'Right door'
    leaf = door.make(name, (side * HALF_WIDTH, REAR + 0.066, 0))
    leaf.rotation_euler.z = 0
    leaf.keyframe_insert('rotation_euler', frame=1)
    leaf.rotation_euler.z = math.radians(-side * OPEN_ANGLE)
    leaf.keyframe_insert('rotation_euler', frame=OPEN_FRAME)
    for curve in leaf.animation_data.action.fcurves:
        for key in curve.keyframe_points:
            key.interpolation = 'LINEAR'


def main():
    output = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = 'Open trailer doors'
    scene.render.fps = 24
    scene.frame_end = OPEN_FRAME
    materials = {
        'steel': paint('Galvanized steel', '8a949d', 0.24),
        'door_edge': paint('Door edging', '56616a', 0.14),
        'outer': paint('Outer door panels', 'bac0bd'),
        'liner': paint('Inner door panels', '4c565f'),
        'rib': paint('Door ribs', '697780', 0.18),
        'black': paint('Blackout liner', '101319'),
        'rubber': paint('Gasket rubber', '242932'),
        'deck_edge': paint('Platform edge', '292e35'),
        'deck': paint('Platform treads', '424a50'),
        'deck_alt': paint('Platform treads, alternate', '384046'),
        'tail': paint('Reflector red', 'bb3841'),
        'tape': paint('Reflector white', 'd9d9cb'),
    }
    make_frame(materials)
    make_bay(materials)
    for side in (-1, 1):
        make_door(side, materials)
    stand = bpy.data.objects.new('Yeti stand', None)
    bpy.context.collection.objects.link(stand)
    stand.empty_display_type = 'ARROWS'
    stand.location = (0, STAND_Y, PLATFORM_HEIGHT)
    stand.rotation_euler.z = math.pi

    scene.frame_set(1)
    bpy.ops.export_scene.gltf(filepath=str(output / 'TrailerRear.glb'),
                              export_animation_mode='SCENE', export_anim_scene_split_object=False,
                              export_anim_slide_to_zero=True)
    scene.frame_set(OPEN_FRAME)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active.region_3d
                view.view_location = (0, REAR - 0.30, 2.58)
                view.view_rotation = Vector((2.4, -5.5, -1.1)).to_track_quat('-Z', 'Y')
                view.view_distance = 5.9
                area.spaces.active.shading.color_type = 'MATERIAL'
    bpy.ops.wm.save_as_mainfile(filepath=str(output / 'TrailerRear.blend'))


if __name__ == '__main__':
    main()
