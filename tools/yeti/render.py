"""Render the model from front, rear three-quarter and close up in Blender."""

from pathlib import Path
import sys

import bpy
from mathutils import Vector


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def area(name, position, color, energy, size):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy = energy
    data.color = color
    data.shape = 'DISK'
    data.size = size
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = position
    aim(obj, (0, 0, 1.22))


def main():
    out = Path(sys.argv[sys.argv.index('--') + 1])
    out.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 48
    scene.cycles.use_denoising = False
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0.075, 0.115, 0.180, 1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value = 0.45
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'AgX'
    area('Soft key', (-3.1, -4.2, 5.0), (0.84, 0.92, 1), 560, 3.8)
    area('Soft fill', (3.5, -1.9, 2.7), (0.64, 0.80, 1), 370, 3.0)
    area('Rim', (1.1, 3.6, 4.4), (0.73, 0.86, 1), 750, 3.4)

    lens = bpy.data.cameras.new('Preview lens')
    lens.type = 'ORTHO'
    camera = bpy.data.objects.new('Preview camera', lens)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    for name, position, target, scale, size in [
        ('front', (0.76, -5.6, 2.5), (0.0, -0.06, 1.23), 2.78, (660, 760)),
        ('back', (3.30, 4.50, 2.4), (0.0, 0.0, 1.23), 2.78, (610, 760)),
        ('face', (-0.57, -4.9, 2.34), (0.0, -0.28, 2.04), 1.02, (570, 570)),
        ('profile', (5.5, -0.01, 1.65), (0, -0.13, 1.23), 2.78, (540, 760)),
    ]:
        camera.location = position
        aim(camera, target)
        lens.ortho_scale = scale
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(out / (name + '.png'))
        bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
