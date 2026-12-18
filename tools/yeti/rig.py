"""Bind the painted Yeti and author attack animations for the trailer bay."""

from math import radians
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Euler, Vector

FPS = 24

# The angles are about the sculpt's rest axes: X across the body, -Y toward the cars, Z up.
# Each attack begins and ends in the same guarded pose so it can follow the other.
GUARD = {
    "Spine": (-5, -8, 0), "Chest": (0, -6, 0), "Head": (4, 4, 0),
    "Upper arm.R": (-18, -18, 0), "Forearm.R": (-24, -6, 0),
    "Upper arm.L": (-8, 12, 0),
}
CLIPS = {
    "Overhand throw": [
        (1, GUARD),
        (15, {**GUARD, "Spine": (3, -4, 0), "Chest": (7, -3, 16),
              "Upper arm.R": (-130, 12, 0), "Forearm.R": (52, 8, 0)}),
        (21, {**GUARD, "Spine": (-2, -8, 0), "Chest": (1, -6, 18),
              "Upper arm.R": (-144, 19, 0), "Forearm.R": (56, 8, 0)}),
        (25, {**GUARD, "Spine": (-10, -13, 0), "Chest": (-5, -8, 0),
              "Upper arm.R": (-76, -27, 0), "Forearm.R": (-7, -8, 0)}),
        (31, {**GUARD, "Spine": (-9, -11, 0), "Chest": (-7, -6, -6),
              "Upper arm.R": (-55, -33, 0), "Forearm.R": (-14, -6, 0)}),
        (47, GUARD),
    ],
    "Underhand roll": [
        (1, GUARD),
        (17, {**GUARD, "Spine": (-13, -7, 0), "Chest": (10, -3, 12),
              "Head": (3, 4, 0), "Upper arm.R": (22, -35, 0), "Forearm.R": (-8, -5, 0)}),
        (24, {**GUARD, "Spine": (-15, -9, 0), "Chest": (-3, -8, 2),
              "Upper arm.R": (-45, -40, 0), "Forearm.R": (-9, -4, 0)}),
        (31, {**GUARD, "Spine": (-10, -7, 0), "Chest": (-3, -5, 0),
              "Upper arm.R": (-52, -29, 0), "Forearm.R": (-18, -6, 0)}),
        (46, GUARD),
    ],
}
# The chase's attacks share release frame 24 and one recovery length. Keep both
# soles on the deck and give each move a different silhouette through the bay.
CLIPS.update({
    "Ammo rollout": [
        (1, GUARD),
        (15, {**GUARD, "Spine": (-17, -6, 0), "Chest": (-7, -5, 8),
              "Upper arm.R": (6, -28, 0), "Forearm.R": (-12, -4, 0)}),
        (24, {**GUARD, "Spine": (-18, -9, 0), "Chest": (-6, -7, 1),
              "Upper arm.R": (-31, -28, 0), "Forearm.R": (-15, -6, 0)}),
        (31, {**GUARD, "Spine": (-9, -7, 0), "Upper arm.R": (-25, -25, 0)}),
        (46, GUARD),
    ],
    "Explosive lift": [
        (1, GUARD),
        (16, {**GUARD, "Spine": (3, -4, 0), "Chest": (7, -3, 16),
              "Upper arm.R": (-130, 12, 0), "Forearm.R": (52, 8, 0)}),
        (20, {**GUARD, "Spine": (-2, -8, 0), "Chest": (1, -6, 18),
              "Upper arm.R": (-144, 19, 0), "Forearm.R": (56, 8, 0)}),
        (24, {**GUARD, "Spine": (-10, -13, 0), "Chest": (-5, -8, 0),
              "Upper arm.R": (-76, -27, 0), "Forearm.R": (-7, -8, 0)}),
        (31, {**GUARD, "Spine": (-9, -11, 0), "Chest": (-7, -6, -6),
              "Upper arm.R": (-55, -33, 0), "Forearm.R": (-14, -6, 0)}),
        (46, GUARD),
    ],
    "Sap toss": [
        (1, GUARD),
        (17, {**GUARD, "Spine": (-3, -11, 0), "Chest": (0, -7, 7),
              "Upper arm.R": (-48, -32, 0), "Forearm.R": (-47, -6, 0)}),
        (24, {**GUARD, "Spine": (-11, -10, 0), "Chest": (-3, -6, 2),
              "Upper arm.R": (-65, -30, 0), "Forearm.R": (-4, -8, 0)}),
        (33, GUARD),
        (46, GUARD),
    ],
    "Chest beat": [
        (1, GUARD),
        (12, {**GUARD, "Spine": (5, -7, 0), "Chest": (8, -5, 3), "Head": (12, 4, 0),
              "Upper arm.R": (-45, -21, 0), "Forearm.R": (-65, -24, 0),
              "Upper arm.L": (-30, 20, 0), "Forearm.L": (-55, 20, 0)}),
        (17, {**GUARD, "Chest": (1, -6, 2), "Head": (2, 3, 0),
              "Upper arm.R": (-35, -34, 0), "Forearm.R": (-45, -42, 0),
              "Upper arm.L": (-25, 25, 0), "Forearm.L": (-45, 38, 0)}),
        (24, {**GUARD, "Spine": (2, -9, 0), "Chest": (7, -7, 0), "Head": (13, 3, 0),
              "Upper arm.R": (-25, -28, 0), "Forearm.R": (-38, -16, 0)}),
        (34, {**GUARD, "Head": (-5, 4, 0)}),
        (46, GUARD),
    ],
    "Ice pound": [
        (1, GUARD),
        (17, {**GUARD, "Spine": (4, -7, 0), "Chest": (4, -6, 4),
              "Upper arm.R": (-91, -32, 0), "Forearm.R": (-6, -12, 0),
              "Upper arm.L": (-22, 24, 0), "Forearm.L": (-24, 12, 0)}),
        (24, {**GUARD, "Spine": (-22, -10, 0), "Chest": (-17, -6, 0), "Head": (-4, 4, 0),
              "Upper arm.R": (18, -31, 0), "Forearm.R": (4, -8, 0),
              "Upper arm.L": (13, 27, 0), "Forearm.L": (-7, 8, 0)}),
        (32, {**GUARD, "Spine": (-14, -8, 0), "Chest": (-10, -7, 0)}),
        (46, GUARD),
    ],
})
RELEASE_FRAMES = {name: 25 if name == "Overhand throw" else 24 for name in CLIPS}

CARRY = {
    **GUARD, "Spine": (-7, 0, 0), "Chest": (0, 0, 0), "Head": (2, 0, 0),
    "Upper arm.R": (-43, -30, 0), "Forearm.R": (-25, -12, 0),
    "Upper arm.L": (-9, 8, 0), "Forearm.L": (-21, 0, 0),
}


def stride(right, left, swing):
    return {
        **CARRY, "Chest": (0, 0, -swing / 3), "Upper arm.L": (-9 + swing, 8, 0),
        "Thigh.R": (right, 0, 0), "Thigh.L": (left, 0, 0),
        "Shin.R": (max(0, -right) * 1.35, 0, 0), "Shin.L": (max(0, -left) * 1.35, 0, 0),
    }


WORKSHOP_CLIPS = {
    "Present grab": [
        (1, GUARD),
        (11, {**GUARD, "Spine": (-20, 0, 0), "Chest": (-12, -4, 0),
              "Head": (-14, 0, 0), "Upper arm.R": (8, -27, 0), "Forearm.R": (6, -13, 0)}),
        (17, {**GUARD, "Spine": (-27, 0, 0), "Chest": (-15, -5, 0),
              "Head": (-8, 0, 0), "Upper arm.R": (1, -38, 0), "Forearm.R": (-1, -10, 0)}),
        (28, CARRY),
    ],
    "Carry run": [
        (1, CARRY), (6, stride(31, -30, -27)), (11, CARRY),
        (16, stride(-30, 30, 27)), (21, CARRY),
    ],
}



def skeleton():
    """Return joint centres from the sculpt and the hierarchy used to keep the soles fixed."""
    joints = {
        "Pelvis": (None, (0, 0.08, 1.02), (0, 0.07, 1.23)),
        "Spine": ("Pelvis", (0, 0.07, 1.23), (0, 0.04, 1.54)),
        "Chest": ("Spine", (0, 0.04, 1.54), (0, -0.13, 1.88)),
        "Head": ("Chest", (0, -0.13, 1.88), (0, -0.30, 2.26)),
    }
    for side, sign in (("R", -1), ("L", 1)):
        shoulder = (sign * 0.56, 0.01, 1.72)
        elbow = (sign * 0.81, 0.027, 1.29)
        wrist = (sign * 0.945, -0.16, 0.96)
        knee = (sign * 0.35, -0.08, 0.49)
        ankle = (sign * 0.38, 0.02, 0.16)
        joints.update({
            f"Upper arm.{side}": ("Chest", shoulder, elbow),
            f"Forearm.{side}": (f"Upper arm.{side}", elbow, wrist),
            f"Hand.{side}": (f"Forearm.{side}", wrist, (sign * 0.96, -0.25, 0.75)),
            f"Thigh.{side}": ("Pelvis", (sign * 0.24, 0.08, 0.97), knee),
            f"Shin.{side}": (f"Thigh.{side}", knee, ankle),
            f"Foot.{side}": (f"Shin.{side}", ankle, (sign * 0.39, -0.31, 0.10)),
        })
    return joints


def make_armature(joints):
    data = bpy.data.armatures.new("Yeti skeleton")
    rig = bpy.data.objects.new("Yeti rig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    rig.show_in_front = True
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (parent, head, tail) in joints.items():
        bone = data.edit_bones.new(name)
        bone.head, bone.tail = head, tail
        if parent:
            bone.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def bind(objects, rig, joints):
    for obj in objects:
        # Preserve the eye and tooth transforms when moving them from the body to the rig.
        world = obj.matrix_world.copy()
        obj.parent = rig
        obj.matrix_world = world
        modifier = obj.modifiers.new("Yeti skin", "ARMATURE")
        modifier.object = rig
        groups = {name: obj.vertex_groups.new(name=name) for name in joints}
        if obj.name != "Yeti":
            groups["Head"].add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
            continue

        # Blend near joints using distance to the bone segments. Lock the facial mask and
        # restrict the hips and legs to stationary bones so the deck contact cannot slide.
        names = list(joints)
        heads = np.array([joints[name][1] for name in names])
        segments = np.array([joints[name][2] for name in names]) - heads
        for vertex in obj.data.vertices:
            x, y, z = vertex.co
            if z > 1.87 and y < -0.42:
                groups["Head"].add([vertex.index], 1.0, "REPLACE")
                continue
            delta = np.asarray(vertex.co) - heads
            progress = np.clip((delta * segments).sum(axis=1) / (segments ** 2).sum(axis=1), 0, 1)
            distances = np.linalg.norm(delta - progress[:, None] * segments, axis=1)
            if z < 1.14:
                for i, name in enumerate(names):
                    stationary = name.startswith(("Pelvis", "Thigh", "Shin", "Foot"))
                    # Hands reach below the hips on both sides of the sculpt.
                    if not stationary and (abs(x) < 0.65 or not name.startswith(("Hand", "Forearm"))):
                        distances[i] += 0.65
            ranked = np.argsort(distances)[:4]
            weights = np.exp(-(distances[ranked] - distances[ranked[0]]) / 0.058)
            weights /= weights.sum()
            for i, weight in zip(ranked, weights):
                groups[names[i]].add([vertex.index], float(weight), "REPLACE")


def pose(rig, angles, frame):
    for bone in rig.pose.bones:
        rest = bone.bone.matrix_local.to_quaternion()
        rotation = Euler(tuple(map(radians, angles.get(bone.name, (0, 0, 0))))).to_quaternion()
        bone.rotation_mode = "QUATERNION"
        bone.rotation_quaternion = rest.inverted() @ rotation @ rest
        bone.keyframe_insert("rotation_quaternion", frame=frame)


def animate(rig):
    rig.animation_data_create()
    for name, keys in (CLIPS | WORKSHOP_CLIPS).items():
        action = bpy.data.actions.new(name)
        rig.animation_data.action = action
        action.use_fake_user = True
        if name in RELEASE_FRAMES:
            action.pose_markers.new("Release").frame = RELEASE_FRAMES[name]
        if name == "Present grab":
            action.pose_markers.new("Pickup").frame = 17
        for frame, angles in keys:
            pose(rig, angles, frame)
        for curve in action.fcurves:
            for key in curve.keyframe_points:
                key.handle_left_type = key.handle_right_type = "AUTO_CLAMPED"
    rig.animation_data.action = None


def main():
    output = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    body = bpy.data.objects["Yeti"]
    objects = [body, *body.children]
    joints = skeleton()
    rig = make_armature(joints)
    bind(objects, rig, joints)
    animate(rig)
    for bone in rig.pose.bones:
        bone.rotation_quaternion.identity()
    bpy.context.scene.render.fps = FPS
    bpy.context.scene.frame_set(1)
    bpy.ops.export_scene.gltf(filepath=str(output / "YetiRig.glb"), export_format="GLB",
                              export_animation_mode="ACTIONS", export_anim_slide_to_zero=True,
                              export_vertex_color="NONE", export_all_vertex_colors=False)
    rig.animation_data.action = bpy.data.actions["Overhand throw"]
    bpy.context.scene.frame_end = CLIPS["Overhand throw"][-1][0]
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "YetiRig.blend"), compress=True)


if __name__ == "__main__":
    main()
