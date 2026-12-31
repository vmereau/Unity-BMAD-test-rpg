"""The slabs of rock on the night camp's two steps: python Tools/World/pass_camp_rocks.py
Reads the planned ground (pass_plan.py, pass.json) and writes docs/World/Areas/area-001/pass-camp-rocks.json, which PassDresser stands as nine
groups under PassDressing/NightCamp. Seeded: the same ground gives the same file. The rule is the fort cliff's (cliff_cladding.py): slabs laid flat
against the steep faces, their thin side to the wall, about a metre proud, clear of the water, the lookout's path and the hidden scramble.
"""
import json
import math
import os
import random

import numpy as np

import pass_plan as p

FILE = os.path.join(p.ROOT, "docs/World/Areas/area-001/pass-camp-rocks.json") if hasattr(p, "ROOT") else os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "../../docs/World/Areas/area-001/pass-camp-rocks.json")
KIT = {"SM_Rock_07": (4.8, 2.29, 5.58), "SM_Rock_08": (4.66, 2.62, 3.34), "SM_Rock_09": (3.32, 2.63, 3.71)}   # size; never SM_Rock_04 / _06: they render black
SEED, STEEP, CELL = 312, 48, .8
WEST, EAST, SOUTH, NORTH = -700, -629, 164, 232
# name, lowest and highest y, southern limit, scale, metres between two slabs along the wall and up it, clear of the stream
BANDS = (("Step1", 61, 71.5, SOUTH, (1.2, 2.0), (3.7, 2.1), 2.4), ("Step2", 77, 88, 196, (1.6, 2.5), (4.2, 2.5), 2.8))
SIDES = (("West", -684), ("Back", -664), ("Falls", -646), ("East", 1e9))
PATH_CLEAR, SCRAMBLE_CLEAR, LOOKOUT_CLEAR = 3.6, 3.0, 5.2
PUSH, DEEPEST = .15, 1.2         # a slab whose hollow underside would show goes this much deeper each time, at most so far, or is left out
STEPPING = ((-629.2, 189),)      # a slab here is a stepping stone: from its top the player jumped to the ledge above, and on over the mountain


def line_distance(x, z, line):
    return float(p.along(np.array([x]), np.array([z]), [(*q[:2], 0) for q in line])[0][0])


def quaternion(right, up, forward):
    m = np.array([right, up, forward]).T
    w = math.sqrt(max(0, 1 + m[0, 0] + m[1, 1] + m[2, 2])) / 2
    x = math.copysign(math.sqrt(max(0, 1 + m[0, 0] - m[1, 1] - m[2, 2])) / 2, m[2, 1] - m[1, 2])
    y = math.copysign(math.sqrt(max(0, 1 - m[0, 0] + m[1, 1] - m[2, 2])) / 2, m[0, 2] - m[2, 0])
    z = math.copysign(math.sqrt(max(0, 1 - m[0, 0] - m[1, 1] + m[2, 2])) / 2, m[1, 0] - m[0, 1])
    return [round(v, 4) for v in (x, y, z, w)]


def slab(rng, x, y, z, gx, gz, scale, proud):
    """One slab laid against the ground at this point, `proud` metres out of it; None where its hollow underside would show."""
    s, lean = rng.uniform(*scale), math.radians(rng.uniform(0, 14))
    flat = np.array([-gx, 0, -gz]) / math.hypot(gx, gz)                      # out of the wall
    up = flat * math.cos(lean) + np.array([0, math.sin(lean), 0])            # the slab's thin axis
    along = np.cross([0, 1, 0], up)
    along /= np.linalg.norm(along)
    turn = math.radians(rng.uniform(-9, 9))
    along = along * math.cos(turn) + np.cross(up, along) * math.sin(turn)
    kit, size = rng.choice(sorted(KIT)), [round(s * rng.uniform(*r), 2) for r in ((.75, 1), (.8, 1.1), (1.1, 1.4))]
    at = np.array([x, y, z]) - up * (1.08 * s - rng.uniform(*proud))
    right, (hx, hy, hz) = np.cross(up, along), (KIT[kit][i] * size[i] / 2 for i in range(3))
    rim = [right * math.cos(a) * hx * .85 - up * hy * .55 + along * math.sin(a) * hz * .85 for a in np.arange(0, 2 * math.pi, math.pi / 6)]
    deeper = next((d for d in np.arange(0, DEEPEST, PUSH) if all(q[1] < float(p.at(q[0], q[2])) for q in (at - up * d + r for r in rim))), None)
    sunk = at - up * (deeper or 0)
    if deeper is None or not .3 < float(p.at(sunk[0], sunk[2])) - sunk[1] < 4.9:      # on a sheer face a centre a metre in is lost under it
        return None
    return {"kit": kit, "position": [round(float(v), 2) for v in at - up * deeper], "rotation": quaternion(right, up, along), "scale": size}


def plan():
    rng, out, put = random.Random(SEED), {}, []
    cells = []
    for x in np.arange(WEST, EAST, CELL):
        for z in np.arange(SOUTH, NORTH, CELL):
            y = float(p.at(x, z))
            gx, gz = float(p.at(x + 1, z) - p.at(x - 1, z)) / 2, float(p.at(x, z + 1) - p.at(x, z - 1)) / 2
            if math.degrees(math.atan(math.hypot(gx, gz))) <= STEEP:
                continue
            for b in BANDS:
                if b[1] < y < b[2] and z > b[3]:
                    cells.append((float(x), y, float(z), gx, gz, b))
    rng.shuffle(cells)
    for x, y, z, gx, gz, (band, _, _, _, scale, (wide, high), water) in cells:
        if line_distance(x, z, p.CAMP["stream"]["points"]) < water or line_distance(x, z, p.CAMP["lookout"]["path"]) < PATH_CLEAR \
                or line_distance(x, z, p.CAMP["scramble"]["points"]) < SCRAMBLE_CLEAR \
                or math.hypot(x - p.CAMP["lookout"]["at"][0], z - p.CAMP["lookout"]["at"][1]) < LOOKOUT_CLEAR:
            continue
        # The second step's rock comes out in groups, with bare wall between them.
        if band == "Step2" and float(p.noise(np.array([[x]]), np.array([[z + y]]), 7, 74)[0, 0]) < -.05:
            continue
        if any(((x - a) ** 2 + (z - c) ** 2) / wide ** 2 + (y - b) ** 2 / high ** 2 < 1 for a, b, c in put):
            continue
        rock = slab(rng, x, y, z, gx, gz, scale, (.7, 1.3))
        if rock is None:
            continue
        put.append((x, y, z))        # its room stays taken, so the other slabs keep their places
        if y > 66 and any(math.hypot(rock["position"][0] - a, rock["position"][2] - b) < 1 for a, b in STEPPING):
            continue
        side = next(n for n, edge in SIDES if x < edge)
        out.setdefault(f"Rock_{band}_{side}", []).append(rock)
    out["Rock_Lookout"] = lookout()
    return {name: rocks for name, rocks in out.items() if rocks}


def lookout():
    """Smaller rock round the lookout's nose and over its path: the top, the path and what is seen from there stay free."""
    rng, rocks, put, (cx, cz) = random.Random(SEED + 1), [], [], p.CAMP["lookout"]["at"]
    cells = [(x, z) for x in np.arange(cx - 4.5, cx + 8, .5) for z in np.arange(cz - 6, cz + 9, .5)]
    rng.shuffle(cells)
    for x, z in cells:
        y, gx, gz = float(p.at(x, z)), float(p.at(x + 1, z) - p.at(x - 1, z)) / 2, float(p.at(x, z + 1) - p.at(x, z - 1)) / 2
        if math.hypot(gx, gz) < .9 or not 61.4 < y < 72 or math.hypot(x - cx, z - cz) < 3.4 or line_distance(x, z, p.CAMP["lookout"]["path"]) < 2.7 \
                or any(((x - a) ** 2 + (z - c) ** 2) / 4.4 + (y - b) ** 2 / 2 < 1 for a, b, c in put):
            continue
        rock = slab(rng, x, y, z, gx, gz, (.65, .95) if y < 65 else (.9, 1.4), (.35, .6))
        if rock is not None:
            put.append((x, y, z))
            rocks.append(rock)
    return rocks


if __name__ == "__main__":
    rocks = plan()
    names = [f"Rock_{b[0]}_{s[0]}" for b in BANDS for s in SIDES if f"Rock_{b[0]}_{s[0]}" in rocks] + ["Rock_Lookout"] * ("Rock_Lookout" in rocks)
    text = '{\n "_about": "Generated by Tools/World/pass_camp_rocks.py: never edit it, move the pieces in the scene.",\n "pieces": [\n' + ",\n".join(
        f'  {{ "name": "{n}", "kind": "cliff", "material": "M_Pass_Slab", "parts": [\n' + ",\n".join("   " + json.dumps(r) for r in rocks[n]) + "\n  ] }" for n in names) + "\n ]\n}\n"
    with open(FILE, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print({n: len(rocks[n]) for n in names}, sum(map(len, rocks.values())), "slabs")
