"""Where the kit rocks of the fort's west bank go: a seeded plan worked out from the two ground captures.

Pure Python: `python west_cliff.py` writes ../FortWestCliff.json (the parts file FortWestCliffBuilder reads) and prints the
counts. The kit, the ground reader and the rotations are the north cliff's (`fort side entrance/Source~/cliff_cladding.py`),
so both cliffs are one rock. Same rule: slab-shaped rocks laid flat against the steep ground in columns, foot to rim, each
sunk so that about a metre stands proud. Here every rock is also tried against KEEP_OUT, the places it must not reach into
(the underkeep's rooms, the archway and its threshold, the road, the fort gate's leaf, the log fence), and against the wall's
foot; a rock that fails is tried again turned and smaller, then left out. Brief: Camp/FORT_KEEP_CONCEPTS.md.

Round the archway the plan is not enough: the entrance has to look set into the cliff. The rocks there are FITTED, placed one
by one against the block, the podium and the log fence, in place of the planned ones in DROPPED. They overlap the block's
edges on purpose, so KEEP_OUT does not test them: FortWestCliffPrefabTests tests every rock's real mesh against the clear boxes.
"""
import json
import math
import os
import random
import runpy

HERE = os.path.dirname(os.path.abspath(__file__))
SIDE = os.path.join(HERE, "..", "..", "fort side entrance", "Source~")
LIB = runpy.run_path(os.path.join(SIDE, "cliff_cladding.py"), run_name="cliff_lib")
KIT, _norm, _cross, quaternion = LIB["KIT"], LIB["_norm"], LIB["_cross"], LIB["quaternion"]
OUT = os.path.join(HERE, "..", "FortWestCliff.json")

SEED = 1217
STEEP = 46.0
COLUMN_STEP, ROW_STEP = 2.5, 2.35
PROUD = (0.7, 1.15)
SCALES = (1.2, 1.05, 0.9, 0.78, 0.66, 0.55)
TRIES = 24                       # turns tried at each scale
WEST = -6.0                     # nothing past it: the road
CAP = 9.4                       # tops stay under the wall's foot (the bailey is at 10)
GROUPS = (                      # name, min x, max x, min z, max z: where its columns stand
    ("Rocks_North", 3.7, 9.6, -27.2, -22.0),
    ("Rocks_Podium", -4.6, -1.4, -36.9, -34.9),
    ("Rocks_Portal", -5.0, -0.6, -50.0, -42.1),
    ("Rocks_Ramp", -2.6, 2.2, -61.4, -53.4),
)
SMALL = {"Rocks_Podium": 0.75}  # the largest scale of a tight group
TOPS = {"Rocks_Podium": 6.2}    # the wall stands in front of the bank above this: a rock there would hang on bare stone
STEPS = {"Rocks_Podium": 1.9, "Rocks_North": 1.9, "Rocks_Ramp": 2.2}
KEEP_OUT = (                    # world x0, x1, y0, y1, z0, z1
    (-3.0, 5.0, -5.0, 30.0, -34.6, -27.4),        # the podium, but for the skin a rock may lean into
    (-2.0, 1.4, -5.0, 3.4, -41.7, -38.3),         # the passage
    (1.0, 10.2, -5.0, 4.4, -43.8, -36.2),         # the dungeon
    (1.4, 4.2, -5.0, 5.4, -36.5, -27.6),          # the corridor and the ladder's foot
    (-9.0, -1.6, -5.0, 30.0, -41.45, -37.9),      # the archway, its threshold and its vault
    (-9.0, -3.15, -5.0, 30.0, -41.45, -36.65),    # the block's front and the guard's place
    (-9.0, -3.15, 1.3, 30.0, -42.15, -41.4),      # the south jamb: a rock may lie at its foot only
    (-9.0, -5.2, -5.0, 30.0, -44.0, -41.0),       # the way in from the road
    (-9.0, -3.0, -5.0, 30.0, -35.35, -26.0),      # the road past the podium, and its west face
    (-9.0, -4.2, -5.0, 30.0, -36.8, -35.0),
    (-9.0, -3.35, -5.0, 6.0, -50.8, -47.4),       # the fort gate's leaf
    (-9.0, 1.6, -5.0, 14.0, -52.8, -50.3),        # the log fence up to the wall
    (-9.0, -2.4, -5.0, 14.0, -62.0, -52.0),       # the fort road
    (5.6, 8.0, 4.9, 30.0, -27.0, -24.6),          # the lookout's bench
    (9.4, 16.0, -5.0, 30.0, -30.0, -20.0),        # the cairn and the side entrance's path
)

DROPPED = {"Rocks_Podium": None, "Rocks_Portal": (7, 8, 10, 11)}     # planned rocks the fitted ones replace: by order in the group, None for all
FITTED = (                      # group, kit, world position, rotation, scale
    ("Rocks_Arch", "SM_Rock_09", (-2.305, 7.16, -39.013), (0.2177, -0.29087, 0.23957, 0.90034), (1.199, 1.237, 1.199)),
    ("Rocks_Arch", "SM_Rock_09", (-2.192, 7.267, -41.45), (0.42039, -0.39733, 0.40267, 0.7094), (1.239, 1.078, 1.239)),
    ("Rocks_Arch", "SM_Rock_09", (-2.69, 6.427, -37.664), (-0.13005, 0.76887, 0.25844, 0.5702), (0.889, 0.822, 0.889)),
    ("Rocks_Arch", "SM_Rock_09", (-2.8, 6.33, -41.75), (0.32069, -0.41803, 0.34926, 0.77487), (0.94, 0.868, 0.94)),
    ("Rocks_Podium", "SM_Rock_09", (-2.082, 3.354, -35.932), (0.44354, -0.38987, 0.39358, 0.70454), (0.939, 0.775, 0.939)),
    ("Rocks_Podium", "SM_Rock_09", (-2.714, 1.148, -36.07), (0.21927, -0.1732, 0.38829, 0.87816), (0.867, 0.833, 0.867)),
    ("Rocks_Podium", "SM_Rock_09", (-2.367, 5.348, -36.8), (-0.49836, 0.84384, 0.19635, 0.03186), (0.952, 0.885, 0.952)),
    ("Rocks_Portal", "SM_Rock_09", (-3.148, 4.246, -43.027), (-0.29046, 0.56457, 0.51789, 0.57331), (0.881, 0.795, 0.881)),
    ("Rocks_Portal", "SM_Rock_09", (-3.621, 3.225, -43.001), (-0.34876, 0.5969, 0.25264, 0.67694), (0.819, 0.705, 0.819)),
    ("Rocks_Portal", "SM_Rock_09", (-3.173, 1.303, -43.117), (-0.50021, 0.84052, 0.05723, -0.20011), (0.987, 0.924, 0.987)),
    ("Rocks_Portal", "SM_Rock_09", (-2.486, 1.428, -46.771), (0.34625, -0.53391, 0.25816, 0.72692), (1.189, 1.05, 1.189)),
    ("Rocks_Portal", "SM_Rock_09", (-2.096, 4.69, -48.251), (-0.28198, 0.73539, 0.2784, 0.54971), (1.217, 1.244, 1.217)),
)
ORDER = ("Rocks_North", "Rocks_Podium", "Rocks_Arch", "Rocks_Portal", "Rocks_Ramp")


class Both:
    """The walls' capture, and the side entrance's north of it."""

    def __init__(self):
        self.a = LIB["Ground"](os.path.join(HERE, "fort_ground.json"))
        self.b = LIB["Ground"](os.path.join(SIDE, "fort_side_ground.json"))

    def inside(self, x, z, margin=0.0):
        return self.a.inside(x, z, margin) or self.b.inside(x, z, margin)

    def at(self, x, z):
        return self.a.at(x, z) if self.a.inside(x, z) else self.b.at(x, z)

    fall = LIB["Ground"].fall


# Points of a rounded slab, as wide as the kit's rocks fill their boxes.
SHELL = []
for i in range(1, 8):
    for j in range(16):
        t, p = math.pi * i / 8 - math.pi / 2, 2 * math.pi * j / 16
        v = [math.copysign(abs(c) ** 0.7, c) for c in (math.cos(t) * math.cos(p), math.sin(t), math.cos(t) * math.sin(p))]
        SHELL.append([c * 0.46 for c in v])


def fits(p, axes, size, cap):
    for u, v, w in SHELL:
        q = [p[i] + axes[0][i] * u * size[0] + axes[1][i] * v * size[1] + axes[2][i] * w * size[2] for i in range(3)]
        if q[0] < WEST or q[1] > cap:
            return False
        for x0, x1, y0, y1, z0, z1 in KEEP_OUT:
            if x0 < q[0] < x1 and y0 < q[1] < y1 and z0 < q[2] < z1:
                return False
    return True


def columns(ground, box, step):
    cells = []
    _, x0, x1, z0, z1 = box
    x = x0
    while x <= x1 + 1e-6:
        z = z0
        while z <= z1 + 1e-6:
            if ground.inside(x, z, 0.6):
                slope, d = ground.fall(x, z)
                if slope >= STEEP:
                    cells.append((x, z, d, slope))
            z += 0.25
        x += 0.25
    cells.sort(key=lambda c: (-c[3], c[0], c[1]))
    out = []
    for x, z, d, slope in cells:
        if any(math.hypot(x - o[0], z - o[1]) < step for o in out):
            continue
        reach = [t * 0.5 for t in range(0, 9)]
        foot = min(ground.at(x + d[0] * t, z + d[1] * t) for t in reach if ground.inside(x + d[0] * t, z + d[1] * t, 0.6))
        top = max(ground.at(x - d[0] * t, z - d[1] * t) for t in reach if ground.inside(x - d[0] * t, z - d[1] * t, 0.6))
        if top - foot >= 1.4:
            out.append((x, z, d[0], d[1], foot, top, slope))
    return sorted(out, key=lambda c: (c[1], c[0]))


def plan():
    ground, rng, rocks, left_out = Both(), random.Random(SEED), [], 0
    for box in GROUPS:
        group = box[0]
        for cx, cz, dx, dz, foot, top, slope in columns(ground, box, STEPS.get(group, COLUMN_STEP)):
            heights, y = [], foot + rng.uniform(0.4, 0.9)
            while y < top - 0.9:
                heights.append(y)
                y += ROW_STEP * rng.uniform(0.85, 1.1) * (0.8 if group in SMALL else 1.0)
            if not heights or top - 0.9 - heights[-1] > 1.0:
                heights.append(top - 0.9)
            cap = min(CAP, top + 0.5, TOPS.get(group, CAP))
            for y in heights:
                t = -5.0
                while t < 5.0 and (not ground.inside(cx + dx * t, cz + dz * t, 0.6) or ground.at(cx + dx * t, cz + dz * t) > y):
                    t += 0.1
                px, pz = cx + dx * t, cz + dz * t
                found = None
                for scale in SCALES:
                    if scale > SMALL.get(group, 9.0):
                        continue
                    for _ in range(TRIES):
                        kit = rng.choice(sorted(KIT))
                        ex, ey, ez, _n = KIT[kit]
                        s = scale * rng.uniform(0.94, 1.06)
                        sy = s * rng.uniform(0.85, 1.05)
                        lean = math.radians(max(6.0, min(40.0, 90.0 - slope + rng.uniform(-8.0, 8.0))))
                        turn = math.radians(rng.uniform(-14.0, 14.0))
                        ddx, ddz = dx * math.cos(turn) - dz * math.sin(turn), dx * math.sin(turn) + dz * math.cos(turn)
                        n = _norm([ddx * math.cos(lean), math.sin(lean), ddz * math.cos(lean)])
                        along = _norm(_cross([0.0, 1.0, 0.0], n))
                        up = _cross(n, along)
                        roll = rng.uniform(0.0, 2.0 * math.pi)
                        ax = _norm([along[i] * math.cos(roll) + up[i] * math.sin(roll) for i in range(3)])
                        az = _cross(ax, n)
                        size = (ex * s, ey * sy, ez * s)
                        sink = size[1] * 0.5 - rng.uniform(*PROUD) * min(1.0, scale)
                        shift = rng.uniform(-0.35, 0.35)
                        p = [px - n[0] * sink + along[0] * shift, y - n[1] * sink * 0.3, pz - n[2] * sink + along[2] * shift]
                        if fits(p, (ax, n, az), size, cap):
                            found = {"kit": kit, "position": [round(c, 3) for c in p], "rotation": quaternion(ax, n, az),
                                     "scale": [round(s, 3), round(sy, 3), round(s, 3)]}
                            break
                    if found:
                        break
                if found:
                    rocks.append((group, found))
                else:
                    left_out += 1
    return rocks, left_out


def fitted(rocks):
    """The plan without the rocks in DROPPED, and with the fitted ones after it."""
    out, seen = [], {}
    for group, rock in rocks:
        i = seen[group] = seen.get(group, -1) + 1
        gone = DROPPED.get(group, ())
        if gone is not None and i not in gone:
            out.append((group, rock))
    return out + [(g, {"kit": k, "position": list(p), "rotation": list(q), "scale": list(s)}) for g, k, p, q, s in FITTED]


def main():
    rocks, left_out = plan()
    rocks = fitted(rocks)
    pieces = []
    for group in ORDER:
        pieces.append({"name": group, "position": [0.0, 0.0, 0.0], "yaw": 0.0, "rocks": [r for g, r in rocks if g == group]})
    empty = [p["name"] for p in pieces if not p["rocks"]]
    if empty:
        raise SystemExit("no rock fits in %s: %s left as it was (look at KEEP_OUT, or at the ground capture)" % (", ".join(empty), os.path.basename(OUT)))
    triangles = sum(KIT[r["kit"]][3] for _, r in rocks)
    # every group's origin on its first rock, so that it is handled where it stands
    for piece in pieces:
        o = list(piece["rocks"][0]["position"])
        piece["position"] = o
        for r in piece["rocks"]:
            r["position"] = [round(a - b, 3) for a, b in zip(r["position"], o)]
    with open(OUT, "w", newline="\n") as f:
        json.dump({"version": 1, "rockCount": len(rocks), "rockTriangles": triangles, "pieces": pieces}, f, indent=1)
        f.write("\n")
    print(len(rocks), "rocks,", triangles, "triangles,", left_out, "left out,", {p["name"]: len(p["rocks"]) for p in pieces})


if __name__ == "__main__":
    main()
