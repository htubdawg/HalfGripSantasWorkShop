"""Render the imported buck, traces and a scale car proxy with Blender."""
import argparse
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("source", type=Path)
parser.add_argument("output", type=Path)
parser.add_argument("--lead", type=float, default=20.0, help="Game units ahead of the car")
parser.add_argument("--lift", type=float, default=0.0, help="Traffic clearance lift in game units")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
source, output = args.source, args.output
deer = json.loads((source / "deer.json").read_text())
antlers = json.loads((source / "antlers.json").read_text())

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = "BOTH"
scene.display.shading.background_type = "WORLD"
scene.world = bpy.data.worlds.new("Winter sky")
scene.world.color = (0.035, 0.07, 0.11)
scene.render.resolution_x = 840
scene.render.resolution_y = 472
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 92
scene.view_settings.view_transform = "Standard"


def material(name, rgb):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*(channel / 255 for channel in rgb), 1.0)
    return mat


def rgb(value):
    return value >> 16 & 255, value >> 8 & 255, value & 255


def vectors(flat, size):
    return [flat[i:i + size] for i in range(0, len(flat), size)]


def blender_point(model_point):
    # The reference model uses Y up and +Z forward.
    return model_point.x, model_point.z, model_point.y


def rig(blend, bob):
    bind = {}
    posed = {}
    for bone in deer["bones"]:
        name, parent, offset = bone["n"], bone["p"], Vector(bone["o"])
        bind[name] = bind.get(parent, Vector((0, 0, 0))) + offset
        rotations = []
        for pose in ("gather", "extend"):
            x, y, z = deer["poses"][pose].get(name, (0, 0, 0))
            rotations.append((Matrix.Rotation(x, 3, "X") @ Matrix.Rotation(y, 3, "Y") @
                              Matrix.Rotation(z, 3, "Z")).to_quaternion())
        transform = rotations[0].slerp(rotations[1], blend).to_matrix().to_4x4()
        transform.translation = offset if parent else offset + Vector((0, bob, 0))
        posed[name] = posed[parent] @ transform if parent else transform
    return bind, posed


coat_materials = [material(name, rgb(deer["winter"][name])) for name in deer["regions"]]
antler_materials = [material("Antler", rgb(color)) for color in (0x49392A, 0x8A7656, 0xD6C9AA, 0xE6DCC6)]
leather = material("Leather traces", (143, 71, 42))
blue = material("Car", (67, 137, 175))
glass = material("Glass", (25, 43, 58))
rubber = material("Rubber", (30, 32, 38))
road = material("Road", (74, 101, 119))
paint = material("Edge marker", (198, 154, 87))
snow = material("Snow", (170, 192, 204))


def mesh(name, vertices, faces, materials, regions):
    geometry = bpy.data.meshes.new(name)
    geometry.from_pydata(vertices, [], faces)
    obj = bpy.data.objects.new(name, geometry)
    scene.collection.objects.link(obj)
    for mat in materials:
        geometry.materials.append(mat)
    for polygon, region in zip(geometry.polygons, regions):
        polygon.material_index = region
        polygon.use_smooth = True


def buck(origin, blend, bob):
    bind, posed = rig(blend, bob)
    names = [item["n"] for item in deer["bones"]]
    vertices = []
    for position, indices, weights in zip(vectors(deer["pos"], 3), vectors(deer["bi"], 4), vectors(deer["bw"], 4)):
        point = Vector(position)
        weighted = Vector((0, 0, 0))
        for index, weight in zip(indices, weights):
            name = names[index]
            weighted += (posed[name] @ (point - bind[name])) * weight
        vertices.append(blender_point(weighted / sum(weights) * 1.06 + origin))

    faces = vectors(deer["idx"], 3)
    mesh("Winter buck", vertices, faces, coat_materials, (deer["reg"][face[0]] for face in faces))
    head = antlers["bone"]
    antler_points = [blender_point((posed[head] @ (Vector(pos) - bind[head])) * 1.06 + origin)
                     for pos in vectors(antlers["pos"], 3)]
    faces = vectors(antlers["idx"], 3)
    mesh("Antlers", antler_points, faces, antler_materials,
         (min(3, int(sum(antlers["v"][i] for i in face) * 4 / 3)) for face in faces))
    collar = (posed["chest"] @ Vector((0, -0.35 / 3.3, 0.04 / 3.3))) * 1.06 + origin
    return Vector(blender_point(collar))


def trace(bumper, collar):
    curve = bpy.data.curves.new("Leather trace", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = 0.13 / 6.6
    spline = curve.splines.new("POLY")
    spline.points.add(2)
    midpoint = (Vector(bumper) + collar) / 2 - Vector((0, 0, 0.55 / 3.3))
    for control, point in zip(spline.points, (bumper, midpoint, collar)):
        control.co = (*point, 1)
    obj = bpy.data.objects.new("Leather trace", curve)
    scene.collection.objects.link(obj)
    curve.materials.append(leather)


def box(name, location, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    obj.data.materials.append(mat)
    return obj


box("Road", (0, 22, -0.09), (13.3, 100, 0.14), road)
for side in (-1, 1):
    box("Snowbank", (side * 22, 22, -0.12), (31, 100, 0.18), snow)
    box("Road edge", (side * 6.4, 22, -0.012), (0.10, 100, 0.02), paint)
car_parts = [box("Scale car", (0, 0, 0.57), (1.88, 4.22, 0.64), blue),
             box("Cabin", (0, -0.39, 1.05), (1.54, 2.02, 0.46), glass)]
for x in (-0.9, 0.9):
    for y in (-1.22, 1.22):
        bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.34, depth=0.23, location=(x, y, 0.34),
                                           rotation=(0, 1.570796, 0))
        bpy.context.object.data.materials.append(rubber)
        car_parts.append(bpy.context.object)

for i, side in enumerate((-1, 1)):
    origin = Vector((side * 2.65 / 3.3, (1.1 + args.lift + 0.15 + i * 0.24) / 3.3, (args.lead + i * 0.4) / 3.3))
    collar = buck(origin, (0.12, 0.86)[i], (0.055, 0.0)[i])
    trace((side * 1.45 / 3.3, 6 / 3.3, 1.1 / 3.3), collar)

bpy.ops.object.camera_add()
camera = bpy.context.object
scene.camera = camera
camera.location = (10.1, -10.7, 6.7)
camera.rotation_euler = (Vector((0, 2.4, 0.9)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.lens = 48
scene.render.filepath = str(output / "reindeer-tow-preview.jpg")
bpy.ops.render.render(write_still=True)

# Match the 0.419 Tokyo Head/Main Camera transform and vertical FOV from HalfGripRefs.
# The game draws its own cockpit separately. Hide the solid car proxy from this view.
for part in car_parts:
    part.hide_render = True
camera.location = (-0.33 / 3.3, -0.22 / 3.3, 2.02 / 3.3)
camera.rotation_euler = Vector((0, 1, 0)).to_track_quat("-Z", "Y").to_euler()
camera.data.sensor_fit = "VERTICAL"
camera.data.angle_y = math.radians(60.4)
scene.render.filepath = str(output / "reindeer-tow-cockpit.jpg")
bpy.ops.render.render(write_still=True)
