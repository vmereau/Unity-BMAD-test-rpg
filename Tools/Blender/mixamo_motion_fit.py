"""Fit a Mixamo attack clip that lunges and steps back to its idle into a clip that stays forward, for clip root motion
(spec-sword-combo-mocap-fit). Same idea as meshy_motion_fit.py, on the Mixamo skeleton, and it shares that script's
helpers.

    blender -b --factory-startup -P Tools/Blender/mixamo_motion_fit.py -- Tools/Blender/configs/sword/<config>.json

What it does, per output frame:
  1. retimes the source with `time_map` ([[output_frame, source_frame], ...], Blender numbering, first frame 1);
  2. until `plant_from` (output frame: both feet down, the cut done): scales every horizontal displacement of the hips
     and the ankles from their first-frame position - sideways by `lateral_scale`, forward by `forward_scale`, and per
     foot by `foot_forward_scale` ({"R": 0.8} = the rear foot follows less far, a factor on top of `forward_scale`) and
     `foot_lateral_scale` ({"L": 0, "R": 0} = both feet stay in their lanes; replaces `lateral_scale` for that foot);
  3. after `plant_from` (optional: leave it out for a source whose feet already end where they must): both ankles keep their horizontal position (the source steps back to its start: that step is
     dropped), their height eases to the source's last frame, and the hips settle on the spot where the `lead` foot
     stands as in the first frame, following the timing of the source's own return. The other foot's distance to its
     first-frame stance is reported (`other_foot_end_miss_m`): tune `foot_forward_scale` / `lateral_scale` until small;
  4. optional `part_time_map` ({"hips": [[output_frame, output_frame_sampled], ...], "L": ..., "R": ...}): that part
     takes its position from another output frame (identity outside the map) - hold the hips over the lead foot
     through the combo window while the arms already recover, delay a foot's step. Hips: horizontal only;
  5. optional `offsets` ([{"part": "hips" | "L" | "R", "m": [right, forward, up], "frames": [a, b, c, d]}]): metres on
     the Player rig, eased in over output frames a-b, held b-c, eased out c-d (a = b = 1: there from the first
     frame). This is the start match: a clip that chains from a lunge starts with the hips where the previous clip
     has them in its combo window, and a foot that is in the air moves onto the next stance. Offsets and time maps
     apply before `plant_from`; after it the feet keep the horizontal position they give at that frame and the hips
     follow the source's height (do not let a hips offset span `plant_from`). "For the whole clip" = frames
     [1, 1, 99, 100] in a clip shorter than 99 frames;
  6. re-solves both legs (2-bone, knee on the source's side), feet keep the source's orientation; every other bone
     keeps the source's local pose, so the body, the arms and the blade ride the hips.

The source must start and end in the same pose (a Mixamo attack that returns to its idle): the output then starts and
ends in that pose too, the end moved forward.

Positions are the source's own (Blender = what Unity shows with **Foot IK on**). With Foot IK off, Unity's Humanoid
retarget puts the feet elsewhere (this pack on the Player: stance 14 cm shorter, a planted foot wandering 5-9 cm), so
a clip fitted here must be judged, and its feet measured, with Foot IK on. World axes after import: +X the character's left, -Y forward, +Z up.
Config keys: input_fbx, output_fbx, time_map, plant_from (none), lead ("L" / "R"), lateral_scale (1), forward_scale (1),
foot_forward_scale ({}), foot_lateral_scale ({}), part_time_map ({}), offsets ([]), hips ("mixamorig:Hips"), hips_height_m (0.90: the Player rig's hips height in the first
frame, only used to report in metres). Paths are relative to the working directory (run from the repo root).
"""
import json
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import meshy_motion_fit as mmf  # noqa: E402  (helpers only: _import, _export, _world, _set_world, _aim, _smooth, REACH)

LEGS = {"L": ("mixamorig:LeftUpLeg", "mixamorig:LeftLeg", "mixamorig:LeftFoot"),
        "R": ("mixamorig:RightUpLeg", "mixamorig:RightLeg", "mixamorig:RightFoot")}


KEYS = {"input_fbx", "output_fbx", "time_map", "plant_from", "lead", "lateral_scale", "forward_scale",
        "foot_forward_scale", "foot_lateral_scale", "part_time_map", "offsets", "hips", "hips_height_m"}


def _source_frame(time_map, out_frame):
    for (o0, s0), (o1, s1) in zip(time_map, time_map[1:]):
        if o0 <= out_frame <= o1:
            return s0 if o1 == o0 else s0 + (s1 - s0) * (out_frame - o0) / (o1 - o0)
    raise ValueError("output frame %s outside the time map" % out_frame)


def _part_index(maps, part, first, i):
    """Index (fractional) of the frame the part takes its position from."""
    tm = maps.get(part)
    f = first + i
    if not tm or f < tm[0][0] or f > tm[-1][0]:
        return float(i)
    return _source_frame(tm, f) - first


def _ramp(frames, f):
    a, b, c, d = frames
    if f < a or f > d:
        return 0.0
    if f < b:
        return mmf._smooth((f - a) / (b - a))
    if f <= c:
        return 1.0
    return 1.0 - mmf._smooth((f - c) / (d - c))


def _scaled(p0, p, lateral, forward):
    """p0 + the displacement p - p0 with its sideways (X) and forward (Y) parts scaled; height (Z) kept."""
    return Vector((p0.x + (p.x - p0.x) * lateral, p0.y + (p.y - p0.y) * forward, p.z))


def run(cfg):
    unknown = set(cfg) - KEYS
    if unknown:
        raise ValueError("unknown config keys: %s" % sorted(unknown))
    time_map = cfg["time_map"]
    if len(time_map) < 2 or any(b[0] <= a[0] for a, b in zip(time_map, time_map[1:])):
        raise ValueError("time_map needs at least two knees with increasing output frames")
    hips_name = cfg.get("hips", "mixamorig:Hips")
    lead = cfg["lead"]
    if lead not in LEGS:
        raise ValueError("lead must be \"L\" or \"R\"")
    other = "R" if lead == "L" else "L"
    lateral, forward = cfg.get("lateral_scale", 1.0), cfg.get("forward_scale", 1.0)
    foot_forward = cfg.get("foot_forward_scale", {})
    foot_lateral = cfg.get("foot_lateral_scale", {})
    arm = mmf._import(cfg["input_fbx"])
    scene = bpy.context.scene
    scene.render.fps = 30
    src_first, src_last = (int(round(v)) for v in arm.animation_data.action.frame_range)
    for _, s in time_map:
        if not src_first <= s <= src_last:
            raise ValueError("source frame %s outside the action (%s-%s)" % (s, src_first, src_last))
    first, last = int(time_map[0][0]), int(time_map[-1][0])
    plant = cfg.get("plant_from")
    if plant is not None:
        plant = int(plant)
        if not first < plant < last:
            raise ValueError("plant_from must lie inside the output frames")
    part_maps = cfg.get("part_time_map", {})
    offsets = cfg.get("offsets", [])
    for o in offsets:
        if (o.get("part") not in ("hips", "L", "R") or len(o.get("m", [])) != 3 or len(o.get("frames", [])) != 4
                or list(o["frames"]) != sorted(o["frames"])):
            raise ValueError("offset needs a part (hips / L / R), m [right, forward, up] and four increasing frames: %s" % o)
    for part, tm in part_maps.items():
        if part not in ("hips", "L", "R"):
            raise ValueError("part_time_map: unknown part %s" % part)
        if (len(tm) < 2 or any(q[0] <= r[0] for r, q in zip(tm, tm[1:])) or tm[0][0] != tm[0][1] or tm[-1][0] != tm[-1][1]
                or any(not first <= k[1] <= last for k in tm)):
            raise ValueError("part_time_map[%s]: increasing output frames, sampled frames inside the clip, first and "
                             "last knee [f, f] (no jump where the map starts and ends)" % part)
    pb = arm.pose.bones
    tracked = [hips_name] + [n for leg in LEGS.values() for n in leg]

    # 1. the retimed source: local pose of every bone, world matrices of the hips and the legs
    frames = []
    for f in range(first, last + 1):
        s = _source_frame(time_map, f)
        scene.frame_set(int(s), subframe=s - int(s))
        bpy.context.view_layer.update()
        frames.append({"basis": {b.name: b.matrix_basis.copy() for b in pb},
                       "world": {n: mmf._world(arm, n).copy() for n in tracked}})
    count = len(frames)
    hold = plant - first if plant is not None else count - 1

    def _at(name, x):
        i0 = min(max(int(x), 0), count - 1)
        i1 = min(i0 + 1, count - 1)
        return frames[i0]["world"][name].translation.lerp(frames[i1]["world"][name].translation, min(max(x - i0, 0.0), 1.0))

    def hips_at(i):
        return frames[i]["world"][hips_name].translation

    def ankle_at(i, side):
        return frames[i]["world"][LEGS[side][2]].translation

    # 2. + 3. wanted hips and ankle positions
    hips0 = hips_at(0)
    unit = cfg.get("hips_height_m", 0.90) / hips0.z
    want_hips, want_ankle = [], {"L": [], "R": []}
    for i in range(count):
        h = _at(hips_name, _part_index(part_maps, "hips", first, i))
        h.z = hips_at(i).z
        want_hips.append(_scaled(hips0, h, lateral, forward))
        for side in LEGS:
            a0 = ankle_at(0, side)
            a = _at(LEGS[side][2], _part_index(part_maps, side, first, i))
            want_ankle[side].append(_scaled(a0, a, foot_lateral.get(side, lateral),
                                            forward * foot_forward.get(side, 1.0)))
        for o in offsets:
            w = _ramp(o["frames"], first + i)
            if w > 0.0:
                right, fwd, up = o["m"]
                d = Vector((-right, -fwd, up)) * (w / unit)       # +X the character's left, -Y forward
                if o["part"] == "hips":
                    want_hips[i] = want_hips[i] + d
                else:
                    want_ankle[o["part"]][i] = want_ankle[o["part"]][i] + d
    shift = want_ankle[lead][hold] - ankle_at(0, lead)           # where the stance ends, measured on the lead foot
    shift.z = 0.0
    hips_end = hips0 + shift
    src_hold = (hips_at(hold) - hips0).y                          # the source's forward lean at the plant frame
    for i in range(hold + 1, count):
        w = (hips_at(i) - hips0).y / src_hold if abs(src_hold) * unit > 1e-3 else 1.0 - (i - hold) / (count - 1 - hold)
        w = min(max(w, 0.0), 1.2)
        h = want_hips[hold]
        want_hips[i] = Vector((hips_end.x + (h.x - hips_end.x) * w, hips_end.y + (h.y - hips_end.y) * w, hips_at(i).z))
        ease = mmf._smooth((i - hold) / (count - 1 - hold))
        for side in LEGS:
            a = want_ankle[side][hold]
            z = a.z + (ankle_at(count - 1, side).z - a.z) * ease
            want_ankle[side][i] = Vector((a.x, a.y, z))
    miss = (want_ankle[other][hold] - ankle_at(0, other)) - shift
    miss.z = 0.0

    # 4. write the new action
    old = arm.animation_data.action
    action = bpy.data.actions.new(old.name + "_fit")
    arm.animation_data.action = action
    # Mixamo exports come in any size (this pack: a 1.6 cm tall figure); Unity's Humanoid import normalises it. The
    # report is converted to Player-rig metres through the hips height of the first frame.
    report = {"frames": [first, last], "reach_clamp_max_m": 0.0, "reach_clamped_frames": 0,
              "end_shift_m": [round(shift.x * unit, 3), round(shift.y * unit, 3)],
              "other_foot_end_miss_m": [round(miss.x * unit, 3), round(miss.y * unit, 3)]}
    for i, f in enumerate(range(first, last + 1)):
        frame = frames[i]
        for b in pb:
            b.matrix_basis = frame["basis"][b.name]
        bpy.context.view_layer.update()
        world = mmf._world(arm, hips_name).copy()
        world.translation = want_hips[i]
        mmf._set_world(arm, hips_name, world)
        for side, (thigh, shin, foot) in LEGS.items():
            src = frame["world"]
            src_hip, src_knee, src_ankle = src[thigh].translation, src[shin].translation, src[foot].translation
            l1, l2 = (src_knee - src_hip).length, (src_ankle - src_knee).length
            hip = mmf._world(arm, thigh).translation.copy()
            target = want_ankle[side][i].copy()
            reach = target - hip
            if reach.length > mmf.REACH * (l1 + l2):
                over = round((reach.length - mmf.REACH * (l1 + l2)) * unit, 4)
                if over > report["reach_clamp_max_m"]:
                    report["reach_clamp_max_m"], report["reach_clamp_worst"] = over, [f, side]
                report["reach_clamped_frames"] += 1
                target = hip + reach.normalized() * mmf.REACH * (l1 + l2)
                reach = target - hip
            dist = max(reach.length, 1e-9)
            axis = reach / dist
            along = (l1 * l1 - l2 * l2 + dist * dist) / (2.0 * dist)
            height = max(l1 * l1 - along * along, 0.0) ** 0.5
            hint = src_knee - src_hip                              # knee stays on the source's side
            bend = hint - hint.dot(axis) * axis
            if bend.length < 1e-9:
                bend = Vector((0.0, -1.0, 0.0)) - Vector((0.0, -1.0, 0.0)).dot(axis) * axis
            mmf._aim(arm, thigh, shin, hip, hip + axis * along + bend.normalized() * height)
            mmf._aim(arm, shin, foot, mmf._world(arm, shin).translation.copy(), target)
            loc = mmf._world(arm, foot).translation.copy()
            _, rot, scale = src[foot].decompose()                 # the foot keeps the source's world orientation
            mmf._set_world(arm, foot, Matrix.LocRotScale(loc, rot, scale))
        for b in pb:
            b.keyframe_insert("location", frame=f)
            b.keyframe_insert("rotation_quaternion", frame=f)
            b.keyframe_insert("scale", frame=f)
    scene.frame_start, scene.frame_end = first, last
    mmf._export(arm, cfg["output_fbx"])
    report["output"] = cfg["output_fbx"]
    return report


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not argv:
        raise SystemExit("usage: blender -b --factory-startup -P mixamo_motion_fit.py -- <config.json>")
    with open(argv[0], encoding="utf-8") as fh:
        print("FIT " + json.dumps(run(json.load(fh))))
