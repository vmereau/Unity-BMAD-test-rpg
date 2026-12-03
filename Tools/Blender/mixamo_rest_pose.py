"""Read the real T-pose of a Mixamo "without skin" FBX (spec-sword-drawn-animation-polish).

    blender -b --factory-startup -P Tools/Blender/mixamo_rest_pose.py -- <out_dir> <clip.fbx> [<clip.fbx> ...]

Why: Unity builds a Humanoid avatar from the model's default pose, which in these files is the clip's first frame, and
its automatic T-pose only straightens the limbs. A foot that is in the air on that frame stays pointing down in the
reference, so the clip plays with that foot bent (the sword run: left foot 43 degrees out and flat). Blender reads the
file's rest pose, which is a true T-pose.

Writes <out_dir>/<clip name>.txt, one line per bone:

    name|qx qy qz qw|pose x y z|rest x y z

q = the world rotation that takes the bone from the first frame's pose to the rest pose; positions are the bone heads
in the first frame and at rest. All in Unity world axes (x right, y up, z forward) and file units. The Unity side
(`mixamo_rest_avatar.cs`) checks the pose positions against the imported model, applies q and writes the result as the
importer's skeleton.
"""
import os
import sys

import bpy
from mathutils import Matrix

TO_UNITY = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))  # Blender world (+X left, -Y forward, +Z up) -> Unity world


def rest_pose(path, out_dir):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    first = int(arm.animation_data.action.frame_range[0])
    bpy.context.scene.frame_set(first)
    bpy.context.view_layer.update()
    world = arm.matrix_world
    lines = []
    for bone in arm.pose.bones:
        pose = world @ bone.matrix
        rest = world @ bone.bone.matrix_local
        delta = rest.to_3x3().normalized() @ pose.to_3x3().normalized().inverted()
        q = (TO_UNITY @ delta @ TO_UNITY.transposed()).to_quaternion()
        pose_pos = TO_UNITY @ pose.translation
        rest_pos = TO_UNITY @ rest.translation
        lines.append("|".join((bone.name,
                               " ".join(repr(v) for v in (q.x, q.y, q.z, q.w)),
                               " ".join(repr(v) for v in pose_pos),
                               " ".join(repr(v) for v in rest_pos))))
    name = os.path.splitext(os.path.basename(path))[0]
    out = os.path.join(out_dir, name + ".txt")
    with open(out, "w") as handle:
        handle.write("\n".join(lines) + "\n")
    print(f"REST {name}: first frame {first}, {len(lines)} bones -> {out}")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    os.makedirs(args[0], exist_ok=True)
    for clip in args[1:]:
        rest_pose(clip, args[0])
