"""Render the rear assembly on the same truck shell used in the test course."""

import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build import OPEN_FRAME, REAR, Panels, paint
from export_cs import HERE, ROOT, peek_position, rows, truck_meshes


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
    truck = json.loads((HERE / 'open-world-truck.json').read_text())
    source = truck_meshes(truck)
    material = paint('Truck atlas', 'ffffff')
    nodes = material.node_tree.nodes
    texture = nodes.new('ShaderNodeTexImage')
    texture.image = bpy.data.images.load(str(ROOT / 'SantasWorkshop/textures/truck.png'))
    texture.interpolation = 'Closest'
    material.node_tree.links.new(texture.outputs['Color'], nodes['Principled BSDF'].inputs['Base Color'])

    def blender_coords(vector):
        x, y, z = vector
        return (x, -z, y)

    def mesh(name):
        model = source[name]
        positions, normals, uv = zip(*model.vertices)
        data = bpy.data.meshes.new(name)
        data.from_pydata(list(map(blender_coords, positions)), [], rows(model.groups[0], 3))
        data.update()
        uv_layer = data.uv_layers.new()
        uv_layer.uv.foreach_set('vector', [c for loop in data.loops for c in uv[loop.vertex_index]])
        for face in data.polygons:
            face.use_smooth = True
        data.normals_split_custom_set_from_vertices(list(map(blender_coords, normals)))
        data.materials.append(material)
        return data

    def place(data, position=(0, 0, 0)):
        obj = bpy.data.objects.new(data.name, data)
        bpy.context.collection.objects.link(obj)
        obj.location = blender_coords(position)

    pin_x, _, pin_z = truck['kingpin']
    place(mesh('tractor'), (-pin_x, 0, -pin_z))
    place(mesh('trailer'))
    wheel = mesh('wheel')
    for x, z, _ in truck['tractor_wheels']:
        place(wheel, (x - pin_x, truck['tyre_r'], z - pin_z))
    for x, z, _ in truck['trailer_wheels']:
        place(wheel, (x, truck['tyre_r'], z))

    floor = Panels()
    floor.box(paint('Preview ground', '303c4c'), (-200, 200), (-200, 200), (-0.08, -0.005))
    floor.make('Ground')


def scale_model():
    source = Path(__file__).resolve().parents[1] / 'yeti' / 'Yeti.blend'
    with bpy.data.libraries.load(str(source)) as (library, loaded):
        loaded.objects = library.objects
    for obj in loaded.objects:
        bpy.context.collection.objects.link(obj)
    stand = bpy.data.objects['Yeti stand']
    bpy.data.objects['Yeti'].parent = stand
    bpy.context.view_layer.update()
    for obj in loaded.objects:
        to_stand = stand.matrix_world.inverted() @ obj.matrix_world
        to_mesh = to_stand.inverted()
        for vertex in obj.data.vertices:
            x, y, z = to_stand @ vertex.co
            (x, z, minus_y), _ = peek_position((x, z, -y))
            vertex.co = to_mesh @ Vector((x, -minus_y, z))
        obj.data.update()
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
    area('Cab fill', (0.82, 0.90, 1), 2400, 8, (-6, 1.0, 8.0), (0, -1.0, 2.0))
    surroundings()
    yeti = scale_model()
    right_door = bpy.data.objects['Right door']
    scene.frame_set(OPEN_FRAME)
    right_open = right_door.rotation_euler.z
    right_door.animation_data_clear()

    lens = bpy.data.cameras.new('Preview lens')
    camera = bpy.data.objects.new('Preview camera', lens)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    scene.render.resolution_x, scene.render.resolution_y = 640, 640
    for name, frame, show_yeti, focal_length, pos, look in (
        ('open', OPEN_FRAME, True, 52, (0.15, REAR + 6.8, 1.35), (0, REAR, 2.37)),
        ('bay', OPEN_FRAME, False, 46, (-3.15, REAR + 5.7, 4.35), (0.03, REAR - 0.32, 2.49)),
        ('closed', 1, False, 52, (1.5, REAR + 6.4, 2.55), (0.0, REAR - 0.25, 2.34)),
        ('truck', OPEN_FRAME, True, 42, (19.5, 27.5, 8.0), (0.0, 5.2, 2.0)),
    ):
        scene.frame_set(frame)
        right_door.rotation_euler.z = right_open if name == 'bay' else 0
        for obj in yeti:
            obj.hide_render = not show_yeti
        lens.lens = focal_length
        camera.location = pos
        aim(camera, look)
        scene.render.filepath = str(out / f'{name}.png')
        bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
