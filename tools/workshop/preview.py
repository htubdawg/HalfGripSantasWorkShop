"""Check the Workshop action exports and render them from the driver corridor."""
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from dressing import make_sections

args = sys.argv[sys.argv.index("--") + 1:]
model, output = map(Path, args[:2])
selected = set(args[2:])
output.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24
bpy.ops.import_scene.gltf(filepath=str(model))
rig = next(obj for obj in bpy.context.selected_objects if obj.type == "ARMATURE")
body = bpy.data.objects["Yeti"]
rig.animation_data.use_nla = False
actions = {name: bpy.data.actions[f"{name}_{rig.name}"] for name in ("Present grab", "Carry run")}
rig.scale = (3.3, 3.3, 3.3)

GRAB_SECONDS = 27 / 24
RUN_CYCLE = 20 / 24
RUN_SECONDS = 4.05


def pose(elapsed):
    run = max(0, elapsed - GRAB_SECONDS)
    progress = min(1, run / RUN_SECONDS)
    bounce = 0.42 * abs(math.sin(run * 1.42 * math.tau / RUN_CYCLE))
    rig.location = (34 + 13 * progress**2, 116 + 144 * progress, 0.31 + bounce)
    facing = 70 + (5 - 70) * min(1, run * 4)
    rig.rotation_euler.z = math.radians(180 - facing)
    action = actions["Carry run" if run else "Present grab"]
    rig.animation_data.action = action
    frame = action.frame_range[0] + (run * 1.42 % RUN_CYCLE if run else elapsed) * 24
    scene.frame_set(int(frame), subframe=frame % 1)
    bpy.context.view_layer.update()
    return rig.matrix_world @ rig.pose.bones["Hand.R"].matrix @ Vector((0, 0.54 / 3.3, 0))


def check():
    feet = []
    for sample in range(round((GRAB_SECONDS + RUN_CYCLE / 1.42) * 96)):
        elapsed = sample / 96
        pose(elapsed)
        evaluated = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        mesh = evaluated.to_mesh()
        try:
            lowest = min((evaluated.matrix_world @ vert.co).z for vert in mesh.vertices)
            feet.append(lowest)
        finally:
            evaluated.to_mesh_clear()
    assert min(feet) > 0.20, f"Yeti feet intersect the side floor ({min(feet):.2f})"
    assert max(feet) < 1.25, f"Yeti floats above the side floor ({max(feet):.2f})"
    pose(GRAB_SECONDS + RUN_SECONDS)
    assert rig.location.x > 42 and rig.location.y > 251, "Yeti did not reach the screened loading path"
    print(f"Factory floor clearance passed (soles {min(feet):.2f} to {max(feet):.2f} game units).", flush=True)


def paint(name, rgb, glow=0):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    color = tuple((int(rgb[i:i + 2], 16) / 255)**2.2 for i in (0, 2, 4)) + (1,)
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Roughness"].default_value = 1
    shader.inputs["Emission Color"].default_value = color
    shader.inputs["Emission Strength"].default_value = glow
    return material


steel = paint("Steel", "24626D", 0.24)
beam = paint("Red truss", "8C3036", 0.26)
plaster = paint("Plaster", "947659", 0.32)
rubber = paint("Conveyor rubber", "283138", 0.25)
ribbon = paint("Ribbon", "F1C064", 0.48)
red = paint("Gift wrap", "BA3845", 0.32)
green = paint("Gift wrap", "4A8852", 0.38)
blue = paint("Gift wrap", "3B7795", 0.42)
lamp = paint("Fixtures", "FFD49A", 3.0)


def block(name, pos, size, material, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1)
    obj = bpy.context.object
    obj.name = name
    obj.parent = parent
    obj.location = pos
    obj.scale = size
    obj.data.materials.append(material)
    return obj


def light(pos, energy):
    data = bpy.data.lights.new("Warm fixture", "POINT")
    data.energy = energy
    data.color = (1, 0.81, 0.57)
    data.shadow_soft_size = 3
    obj = bpy.data.objects.new("Warm fixture", data)
    scene.collection.objects.link(obj)
    obj.location = pos


def gift(pos, wrap, size):
    obj = block("Wrapped gift", pos, (size, size, size), wrap)
    block("Ribbon", (0, 0, 0), (0.17, 1.022, 1.022), ribbon, obj)
    block("Ribbon", (0, 0, 0), (1.022, 0.15, 1.022), ribbon, obj)
    return obj


check()
block("Driving floor", (0, 145, -0.1), (50, 450, 0.19), paint("Road", "2e3946", 0.12))
for x, name in ((-25.7, "Outer wall"), (59, "Factory back wall")):
    block(name, (x, 151, 8), (2.4, 398, 16), plaster)
block("Factory floor", (42, 151, 0.12), (34, 398, 0.24), rubber)
block("Roof", (17, 151, 16.9), (87, 398, 1.8), steel)
block("Sill", (24.5, 151, 1.32), (1.25, 398, 2.64), steel)
block("Lintel", (24.5, 151, 13.25), (1.25, 398, 5.5), steel)
for a, b in ((-48, 58), (140, 149), (222, 231), (269, 350)):
    block("Partition", (24.5, (a + b) / 2, 6.3), (1.25, b - a, 7.4), plaster)
for z in (67, 126, 154, 211, 238, 261):
    block("Mullion", (24.5, z, 6.35), (1.8, 0.74, 7.45), beam)
for z in (-46, 50, 114, 175, 235, 295, 348):
    block("Truss", (17, z, 15.3), (85, 2.25, 1.4), beam)
    block("Drive-through lamp", (-0.3, z, 14.44), (11, 2, 0.28), lamp)
    block("Factory lamp", (39, z, 12.2), (6, 2, 0.36), lamp)
    light((-0.3, z, 13.75), 3100)
    light((39, z, 11.9), 5800)
for z in (90, 163, 244):
    block("Task fixture casing", (45, z, 12.76), (7.1, 2.12, 0.42), steel)
    block("Task fixture", (45, z, 12.49), (6.7, 1.76, 0.18), lamp)
    light((45, z, 11.99), 4300)
for i in range(9):
    block("Entrance stripe", (-21.5 + i * 5.25, -45.8, .045),
          (2.6, 3.4, .045), beam if i % 2 else ribbon)
make_sections()

block("Conveyor bed", (49, 143, 1.23), (7.2, 136, 2.2), steel)
block("Conveyor belt", (49, 143, 2.45), (6.3, 137, 0.36), rubber)
for i in range(20):
    block("Conveyor slat", (49, 78 + i * 6.7, 2.65), (6.3, 0.6, 0.13), steel)
for y, length in ((79.5, 7), (208, 9)):
    block("Conveyor hood", (49, y, 4.2), (8.2, length, 3.1), steel)
for i in range(9):
    size = 1.28 + i % 3 * 0.29
    gift((48.3 + i % 2 * 1.2, 77 + i * 14.8, 2.67 + size / 2), (red, green, blue)[i % 3], size)
block("Loading arch", (49, 250, 10.3), (20, 4, 2.4), beam)
for x in (40.3, 57):
    block("Loading upright", (x, 250, 4.4), (2, 4, 8.8), beam)
block("Loading screen", (41, 262, 5.2), (0.9, 22, 10.4), rubber)
for y in (89, 157, 194, 228):
    gift((54.2, y, 1.18), green, 1.8)
    gift((54.4, y + .25, 2.7), blue, 1.25)
pickup = pose(16 / 24)
height = max(0.2, pickup.z - 1.65 / 2 - 0.24)
block("Dispatch counter", (pickup.x, pickup.y, 0.24 + height / 2), (2.8, 3.7, height), beam)
stolen = gift(pickup, red, 1.65)

scene.render.engine = "CYCLES"
scene.cycles.samples = 40
scene.render.threads_mode = "FIXED"
scene.render.threads = 8
scene.cycles.use_denoising = False
scene.world = bpy.data.worlds.new("Arctic night")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.23, 0.37, 0.62, 1)
scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.24
scene.render.resolution_x, scene.render.resolution_y = 1280, 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 92
bpy.ops.object.camera_add()
camera = bpy.context.object
scene.camera = camera
camera.data.lens = 20
for name, seconds, camera_pos, sightline in (
    ("entry", 0.0, (-7, -47, 4.9), (1, 54, 10.3)),
    ("grab", 0.70, (11, 65, 4.8), (32, 112, 5.2)),
    ("assembly", 3.27, (13, 153, 5.1), (48, 180, 5.8)),
    ("escape", 4.29, (12, 189, 4.7), (40, 225, 5.4)),
):
    if selected and name not in selected:
        continue
    grip = pose(seconds)
    stolen.location = grip if seconds >= 16 / 24 else pickup
    body.hide_render = name == "entry"
    camera.location = camera_pos
    camera.rotation_euler = (Vector(sightline) - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = str(output / f"workshop-{name}.jpg")
    bpy.ops.render.render(write_still=True)
