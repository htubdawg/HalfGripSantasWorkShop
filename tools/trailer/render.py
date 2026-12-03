"""Render the rear assembly with a preview-only shell and the current Yeti for scale."""

from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build import FLOOR, HALF_WIDTH, OPEN_FRAME, REAR, ROOF, Panels, paint


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def area(name, color, energy, size, position, target):
    data = bpy.data.lights.new(name, 'AREA')
    data.color, data.energy, data.size = color, energy, size
    lamp = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(lamp)
    lamp.location = position
    aim(lamp, target)


def surroundings():
    shell = Panels()
    wall = paint('Preview shell', '7b8792')
    chassis = paint('Preview chassis', '292e37')
    front, back, x = -0.91, REAR - 0.20, HALF_WIDTH
    for a, b in ((-x, -x + 0.06), (x - 0.06, x)):
        shell.box(wall, (a, b), (front, back), (FLOOR, ROOF - 0.052))
    shell.box(wall, (-x, x), (front, REAR - 0.19), (ROOF - 0.052, ROOF))
    shell.box(chassis, (-x, x), (front, REAR - 0.205), (FLOOR - 0.095, FLOOR))
    shell.box(chassis, (-0.89, 0.89), (REAR - 4.4, REAR - 0.22), (0.91, FLOOR - 0.095))
    for y in (12.38, 13.60):
        for side in (-1, 1):
            bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.515, depth=0.49,
                                               location=(side * 0.99, y, 0.515), rotation=(0, 1.5708, 0))
            bpy.context.object.data.materials.append(chassis)
    shell.make('Preview body')
    floor = Panels()
    floor.box(paint('Preview ground', '303c4c'), (-200, 200), (-200, 200), (-0.08, -0.005))
    floor.make('Ground')


def scale_model():
    source = Path(__file__).resolve().parents[1] / 'yeti' / 'Yeti.blend'
    with bpy.data.libraries.load(str(source)) as (library, loaded):
        loaded.objects = library.objects
    for obj in loaded.objects:
        bpy.context.collection.objects.link(obj)
    bpy.data.objects['Yeti'].parent = bpy.data.objects['Yeti stand']
    return loaded.objects


def main():
    out = Path(sys.argv[sys.argv.index('--') + 1])
    out.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 48
    scene.cycles.use_denoising = False
    scene.world = bpy.data.worlds.new('Preview world')
    scene.world.use_nodes = True
    world = scene.world.node_tree.nodes['Background']
    world.inputs[0].default_value = (0.28, 0.39, 0.55, 1)
    world.inputs[1].default_value = 0.32
    scene.view_settings.view_transform = 'AgX'
    target = (0, REAR - 0.1, 2.65)
    area('Key', (0.93, 0.95, 1), 700, 5, (0.5, REAR + 4.0, 7.0), target)
    area('Fill', (0.62, 0.77, 1), 475, 4, (-4.4, REAR + 1.2, 4.5), target)
    area('Rim', (1, 0.78, 0.63), 850, 4, (3.7, REAR - 3.0, 6), target)
    surroundings()
    yeti = scale_model()

    lens = bpy.data.cameras.new('Preview lens')
    camera = bpy.data.objects.new('Preview camera', lens)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    scene.render.resolution_x, scene.render.resolution_y = 640, 640
    for name, frame, show_yeti, focal_length, pos, look in (
        ('open', OPEN_FRAME, True, 52, (0.15, REAR + 6.8, 1.35), (0, REAR, 2.37)),
        ('bay', OPEN_FRAME, False, 46, (-3.15, REAR + 5.7, 4.35), (0.03, REAR - 0.32, 2.49)),
        ('closed', 1, False, 52, (1.5, REAR + 6.4, 2.55), (0.0, REAR - 0.25, 2.34)),
    ):
        scene.frame_set(frame)
        for obj in yeti:
            obj.hide_render = not show_yeti
        lens.lens = focal_length
        camera.location = pos
        aim(camera, look)
        scene.render.filepath = str(out / f'{name}.png')
        bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
