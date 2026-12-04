"""Sample the rig beside the closed right leaf and render its wind-ups and releases."""

from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build import OPEN_FRAME, REAR, Panels
from render import aim, area
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "yeti"))
from rig import CLIPS, RELEASE_FRAMES

MARGIN = 0.015  # Clearance against an extra 15 mm on each side of the bay's rigid parts.
SOLIDS = ("Rear frame", "Blackout liner", "Standing platform", "Left door", "Right door")


def load_rig(path):
    if path.suffix == ".glb":
        bpy.context.scene.render.fps = 24
        bpy.ops.import_scene.gltf(filepath=str(path))
        objects = bpy.context.selected_objects
        rig = next(obj for obj in objects if obj.type == "ARMATURE")
        rig.animation_data.use_nla = False
        actions = {name: bpy.data.actions[f"{name}_{rig.name}"] for name in CLIPS}
    else:
        with bpy.data.libraries.load(str(path)) as (library, loaded):
            loaded.objects = library.objects
            loaded.actions = list(CLIPS)
        objects = loaded.objects
        rig = next(obj for obj in objects if obj.type == "ARMATURE")
        for obj in objects:
            bpy.context.collection.objects.link(obj)
        actions = dict(zip(CLIPS, loaded.actions))
    rig.parent = bpy.data.objects["Yeti stand"]
    return rig, [obj for obj in objects if obj.type == "MESH"], actions


def fixed_obstacles():
    """Expand each hard panel by the clearance margin while leaving the deck available for foot contact."""
    obstacles = []
    for name in SOLIDS:
        obj = bpy.data.objects[name]
        boxes = Panels()
        for base in range(0, len(obj.data.vertices), 8):
            corners = np.array([tuple(obj.data.vertices[i].co) for i in range(base, base + 8)])
            low, high = corners.min(axis=0) - MARGIN, corners.max(axis=0) + MARGIN
            if name == "Standing platform":
                high[2] = corners[:, 2].max() - 0.001
            boxes.box(None, (low[0], high[0]), (low[1], high[1]), (low[2], high[2]))
        surface = BVHTree.FromPolygons([obj.matrix_world @ Vector(v) for v in boxes.vertices], boxes.faces)
        bounds = np.array(boxes.vertices).reshape((-1, 8, 3))
        obstacles.append((name, surface, obj.matrix_world.inverted(), bounds.min(axis=1), bounds.max(axis=1)))
    return obstacles


def check(scene, meshes, obstacles, first_frame, last_frame):
    planted_feet = None
    for tick in range(round((last_frame - first_frame) * 4) + 1):
        frame = first_frame + tick / 4
        scene.frame_set(int(frame), subframe=frame % 1)
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for obj in meshes:
            evaluated = obj.evaluated_get(depsgraph)
            mesh = evaluated.to_mesh()
            try:
                vertices = [evaluated.matrix_world @ v.co for v in mesh.vertices]
                if obj.name == "Yeti":
                    lowest = min(v.z for v in vertices)
                    if abs(lowest - bpy.data.objects["Yeti stand"].location.z) > 0.001:
                        raise ValueError(f"Feet moved off the deck at frame {frame}: {lowest:.5f} m")
                    vertices_array = np.array([tuple(v) for v in vertices])
                    feet = vertices_array[vertices_array[:, 2] < lowest + 0.07]
                    if planted_feet is None:
                        planted_feet = feet
                    elif feet.shape != planted_feet.shape or not np.allclose(feet, planted_feet, atol=0.001, rtol=0):
                        raise ValueError(f"Feet slid on the deck at frame {frame}")
                skin = BVHTree.FromPolygons(vertices, [p.vertices[:] for p in mesh.polygons])
                for name, surface, inverse, low, high in obstacles:
                    if skin.overlap(surface):
                        raise ValueError(f"{obj.name} is within {MARGIN:.3f} m of {name} at frame {frame}")
                    # Catch small meshes inside a solid with no crossing triangles.
                    points = np.array([tuple(inverse @ v) for v in vertices])
                    if any(np.any(np.all((points > a) & (points < b), axis=1)) for a, b in zip(low, high)):
                        raise ValueError(f"{obj.name} enters {name} at frame {frame}")
            finally:
                evaluated.to_mesh_clear()


def setup_camera(scene):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.world = bpy.data.worlds.new("Throw preview world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.30, 0.42, 0.56, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.35
    target = (0.15, REAR - 0.15, 2.75)
    area("Key", (0.93, 0.95, 1), 720, 3.5, (2.0, REAR + 3, 5.8), target)
    area("Fill", (0.62, 0.77, 1), 475, 4, (-3.0, REAR + 2, 4.1), target)
    camera = bpy.data.objects.new("Chase camera", bpy.data.cameras.new("Chase lens"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    camera.data.lens = 55
    camera.location = (1.25, REAR + 6.0, 2.48)
    aim(camera, target)
    scene.render.resolution_x, scene.render.resolution_y = 440, 440


def main():
    arguments = sys.argv[sys.argv.index("--") + 1:]
    model, destination = map(Path, arguments[:2])
    render = "--check-only" not in arguments
    only_new = "--new" in arguments
    destination.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.frame_set(OPEN_FRAME)
    for name in ("Left door", "Right door"):
        obj = bpy.data.objects[name]
        opening = obj.rotation_euler.z
        obj.animation_data_clear()
        obj.rotation_euler.z = opening if name == "Left door" else 0
    bpy.context.view_layer.update()
    obstacles = fixed_obstacles()
    rig, meshes, actions = load_rig(model)
    if render:
        setup_camera(scene)
    for name, keys in CLIPS.items():
        if only_new and name in ("Overhand throw", "Underhand roll"):
            continue
        action = actions[name]
        rig.animation_data.action = action
        first, last = action.frame_range
        if abs(last - first - (keys[-1][0] - keys[0][0])) > 0.01:
            raise ValueError(f"{name}: unexpected duration ({last - first} frames)")
        try:
            check(scene, meshes, obstacles, first, last)
        except ValueError as error:
            raise ValueError(f"{name}: {error}") from error
        print(f"{name}: cleared all panels with feet planted at 96 samples per second.", flush=True)
        if not render:
            continue
        for label, frame in (("windup", keys[1][0]), ("release", RELEASE_FRAMES[name])):
            scene.frame_set(round(first) + frame - keys[0][0])
            scene.render.filepath = str(destination / f"{name.lower().replace(' ', '-')}-{label}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
