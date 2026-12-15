"""Where the kit rocks of the fort's north cliff go: a seeded plan worked out from the ground capture.

Pure Python (no bpy): build_fort_side_entrance.py loads it and writes the plan into the parts file; it can also be run
on its own (`python cliff_cladding.py`) to print the plan's counts.

The rule (FORT_SIDE_ENTRANCE_CONCEPTS.md -> Answers, 1): slab-shaped kit rocks laid flat against every steep face,
in columns from the foot to the rim, each pushed into the ground so that about a metre stands proud: packed tight,
no overhang, no hollow under a block. Boulders and fallen blocks at the foot are listed by hand (FOOT).
"""
import json
import math
import os
import random

# kit rock: (prefab file name, size x, y, z in metres at scale 1, triangles). The pivot is the mesh's centre; local y
# is the thin axis.
KIT = {
    "SM_Rock_07": (4.80, 2.29, 5.58, 1294),
    "SM_Rock_08": (4.66, 2.62, 3.34, 1206),
    "SM_Rock_09": (3.32, 2.63, 3.71, 1064),
}
STEEP = 50.0            # degrees: ground steeper than this is a face
COLUMN_STEP = 2.4       # metres between two columns along a face
GULLY_FROM, GULLY_STEP = 34.6, 3.1   # east of this x (the gully, seen least) the columns stand wider apart
ROW_STEP = 2.2          # metres between two rocks up a column
PROUD = (0.8, 1.25)     # how far a rock stands out of the face
ZONE = (20.5, 41.6, -36.2, -21.6)       # min x, max x, min z, max z: faces outside are left alone (the path's slope
                                        # west of it, the palisade spur east of it)
GROUPS = (              # name, min x, max x, min z, max z: first match wins
    ("Cliff_Promontory", 20.0, 28.4, -30.4, -20.0),
    ("Cliff_Gully", 34.6, 43.0, -37.0, -26.0),
    ("Cliff_Rim", 26.0, 36.0, -37.0, -27.0),
)
PATH_LOWER = ((22.0, -21.0), (17.5, -23.6), (13.0, -26.3))                          # the foot path, yard to the bend
PATH_UPPER = ((12.6, -27.2), (13.4, -28.3), (16.6, -30.5), (19.9, -32.7), (22.5, -33.8))   # the bend to the postern
PATH_STAGE = ((23.0, -33.8), (23.9, -31.8), (24.2, -30.3))                          # the postern to the stage's west lane
PATH = PATH_LOWER + PATH_UPPER + PATH_STAGE
PATH_CLEAR = 1.8        # a rock's centre stays this far from the path's line
STAGE = (21.8, 27.1, -30.4, -23.0, 9.2)  # min x, max x, min z, max z, top: no rock rises over the stage's deck
RIM_CAP = 0.35          # elsewhere a rock's top may stand this far over the rim behind it
WALL_FOOT = 9.7         # nothing higher than this south of z -32 (the wall's base band)


class Ground:
    def __init__(self, path):
        with open(path) as f:
            d = json.load(f)
        self.h, self.min_x, self.min_z, self.step = d["heights"], d["minX"], d["minZ"], d["step"]
        self.columns, self.rows = d["columns"], d["rows"]

    def inside(self, x, z, margin=0.0):
        return (self.min_x + margin <= x <= self.min_x + (self.columns - 1) * self.step - margin
                and self.min_z + margin <= z <= self.min_z + (self.rows - 1) * self.step - margin)

    def at(self, x, z):
        if not self.inside(x, z):
            raise ValueError("ground asked at (%.2f, %.2f), outside the capture" % (x, z))
        fx = min(max((x - self.min_x) / self.step, 0.0), self.columns - 1.001)
        fz = min(max((z - self.min_z) / self.step, 0.0), self.rows - 1.001)
        ix, iz = int(fx), int(fz)
        tx, tz = fx - ix, fz - iz
        a = self.h[iz][ix] * (1 - tx) + self.h[iz][ix + 1] * tx
        b = self.h[iz + 1][ix] * (1 - tx) + self.h[iz + 1][ix + 1] * tx
        return a * (1 - tz) + b * tz

    def fall(self, x, z, d=0.5):
        """Slope in degrees and the downhill direction (x, z)."""
        gx = (self.at(x + d, z) - self.at(x - d, z)) / (2 * d)
        gz = (self.at(x, z + d) - self.at(x, z - d)) / (2 * d)
        g = math.hypot(gx, gz)
        if g < 1e-6:
            return 0.0, (0.0, 0.0)
        return math.degrees(math.atan(g)), (-gx / g, -gz / g)


def _norm(v):
    l = math.sqrt(sum(c * c for c in v))
    return [c / l for c in v]


def _cross(a, b):
    return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]


def quaternion(x, y, z):
    """Unity quaternion (x, y, z, w) of the rotation whose local axes are the unit vectors x, y, z."""
    m = (x, y, z)   # m[c][r]
    tr = m[0][0] + m[1][1] + m[2][2]
    if tr > 0:
        s = math.sqrt(tr + 1.0) * 2
        q = [(m[1][2] - m[2][1]) / s, (m[2][0] - m[0][2]) / s, (m[0][1] - m[1][0]) / s, 0.25 * s]
    elif m[0][0] > m[1][1] and m[0][0] > m[2][2]:
        s = math.sqrt(1.0 + m[0][0] - m[1][1] - m[2][2]) * 2
        q = [0.25 * s, (m[1][0] + m[0][1]) / s, (m[2][0] + m[0][2]) / s, (m[1][2] - m[2][1]) / s]
    elif m[1][1] > m[2][2]:
        s = math.sqrt(1.0 + m[1][1] - m[0][0] - m[2][2]) * 2
        q = [(m[1][0] + m[0][1]) / s, 0.25 * s, (m[2][1] + m[1][2]) / s, (m[2][0] - m[0][2]) / s]
    else:
        s = math.sqrt(1.0 + m[2][2] - m[0][0] - m[1][1]) * 2
        q = [(m[2][0] + m[0][2]) / s, (m[2][1] + m[1][2]) / s, 0.25 * s, (m[0][1] - m[1][0]) / s]
    return [round(c, 5) for c in q]


def _path_distance(x, z):
    best = 1e9
    for (ax, az), (bx, bz) in zip(PATH, PATH[1:]):
        dx, dz = bx - ax, bz - az
        t = max(0.0, min(1.0, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)))
        best = min(best, math.hypot(x - ax - dx * t, z - az - dz * t))
    return best


def group_of(x, z):
    for name, x0, x1, z0, z1 in GROUPS:
        if x0 <= x <= x1 and z0 <= z <= z1:
            return name
    return "Cliff_Rim"


def faces(ground):
    """One column per COLUMN_STEP of steep ground: (x, z, downhill x, downhill z, foot, top, slope)."""
    cells = []
    x = ZONE[0]
    while x <= ZONE[1]:
        z = ZONE[2]
        while z <= ZONE[3]:
            slope, d = ground.fall(x, z)
            if slope >= STEEP:
                cells.append((x, z, d, slope))
            z += 0.5
        x += 0.5
    cells.sort(key=lambda c: (-c[3], c[0], c[1]))   # the steepest first: columns stand on the faces' middles
    out = []
    for x, z, d, slope in cells:
        step = COLUMN_STEP if x < GULLY_FROM else GULLY_STEP
        if any(math.hypot(x - o[0], z - o[1]) < step for o in out):
            continue
        foot = min(ground.at(x + d[0] * t, z + d[1] * t) for t in (0.5, 1.0, 1.5, 2.0, 2.5, 3.0) if ground.inside(x + d[0] * t, z + d[1] * t, 0.6))
        top = max(ground.at(x - d[0] * t, z - d[1] * t) for t in (0.0, 0.5, 1.0, 1.5, 2.0))
        if top - foot < 1.6:
            continue
        out.append((x, z, d[0], d[1], foot, top, slope))
    out.sort(key=lambda c: (c[0], c[1]))
    return out


def plan(ground_path=None, seed=311):
    """The cliff's rocks: a list of {kit, group, position [x, y, z] (world), rotation [x, y, z, w], scale [x, y, z]}."""
    ground = Ground(ground_path or os.path.join(os.path.dirname(os.path.abspath(__file__)), "fort_side_ground.json"))
    rng = random.Random(seed)
    names = sorted(KIT)
    rocks = []
    for cx, cz, dx, dz, foot, top, slope in faces(ground):
        heights, y = [], foot + rng.uniform(0.5, 1.0)
        while y < top - 0.8:
            heights.append(y)
            y += ROW_STEP * rng.uniform(0.85, 1.15)
        if not heights or top - 0.7 - heights[-1] > 1.1:
            heights.append(top - 0.7)       # a last row at the rim
        for y in heights:
            kit = rng.choice(names if top - foot > 4.0 else names[1:])
            ex, ey, ez, _ = KIT[kit]
            s = rng.uniform(0.95, 1.3)
            sy = s * rng.uniform(0.8, 0.95)
            # the face at this height: walk downhill from behind the rim until the ground is under y
            t = -2.5
            while t < 3.5 and ground.inside(cx + dx * t, cz + dz * t, 0.6) and ground.at(cx + dx * t, cz + dz * t) > y:
                t += 0.1
            px, pz = cx + dx * t, cz + dz * t
            lean = math.radians(max(6.0, min(38.0, 90.0 - slope + rng.uniform(-6.0, 8.0))))
            n = _norm([dx * math.cos(lean), math.sin(lean), dz * math.cos(lean)])
            along = _norm(_cross([0.0, 1.0, 0.0], n))
            up = _cross(n, along)
            roll = rng.uniform(0.0, 2.0 * math.pi)
            ax = _norm([along[i] * math.cos(roll) + up[i] * math.sin(roll) for i in range(3)])
            az = _cross(ax, n)
            thick = ey * sy
            sink = thick * 0.5 - rng.uniform(*PROUD)
            p = [px - n[0] * sink, y - n[1] * sink * 0.3, pz - n[2] * sink]
            # how high it reaches (its box's corner): kept under the rim, the stage and the wall's foot
            reach = abs(ax[1]) * ex * s * 0.5 + abs(n[1]) * thick * 0.5 + abs(az[1]) * ez * s * 0.5
            cap = top + RIM_CAP
            if STAGE[0] - 2.0 < p[0] < STAGE[1] + 2.0 and STAGE[2] - 2.0 < p[2] < STAGE[3] + 2.0:
                cap = min(cap, STAGE[4])
            if p[2] < -32.0:
                cap = min(cap, WALL_FOOT)
            p[1] = min(p[1], cap - reach * 0.55)  # the box overstates a rounded rock's reach
            if _path_distance(p[0], p[2]) >= PATH_CLEAR and p[1] > foot - 0.5:
                rocks.append({"kit": kit, "group": group_of(p[0], p[2]), "position": [round(c, 3) for c in p],
                              "rotation": quaternion(ax, n, az), "scale": [round(s, 3), round(sy, 3), round(s, 3)]})
    return rocks


# Fallen blocks and boulders at the foot, placed by hand: kit, world x, z, yaw, scale, how much of its height is sunk.
FOOT = (
    ("SM_Rock_09", 29.6, -23.6, 40.0, 0.7, 0.3), ("SM_Rock_08", 31.5, -27.0, 110.0, 0.75, 0.35), ("SM_Rock_07", 33.0, -27.6, 200.0, 0.6, 0.3),
    ("SM_Rock_09", 36.4, -28.0, 300.0, 0.65, 0.3), ("SM_Rock_08", 35.5, -30.0, 20.0, 0.7, 0.35), ("SM_Rock_07", 37.0, -31.5, 150.0, 0.7, 0.4),
    ("SM_Rock_09", 38.6, -30.2, 250.0, 0.6, 0.3), ("SM_Rock_08", 20.4, -23.2, 70.0, 0.6, 0.35),
)


def foot(ground_path=None, seed=312):
    """The boulders of FOOT, seated on the captured ground with a little lean: the group Cliff_Scree."""
    ground = Ground(ground_path or os.path.join(os.path.dirname(os.path.abspath(__file__)), "fort_side_ground.json"))
    rng = random.Random(seed)
    out = []
    for kit, x, z, yaw, s, sunk in FOOT:
        height = KIT[kit][1] * s
        a, tilt, lean = math.radians(yaw), math.radians(rng.uniform(-10.0, 10.0)), rng.uniform(0.0, 2.0 * math.pi)
        up = _norm([math.sin(tilt) * math.cos(lean), math.cos(tilt), math.sin(tilt) * math.sin(lean)])
        ax = _norm(_cross(up, [math.sin(a), 0.0, math.cos(a)]))   # Unity's sense: yaw turns +z toward +x
        az = _cross(ax, up)
        out.append({"kit": kit, "group": "Cliff_Scree", "position": [x, round(ground.at(x, z) + height * (0.5 - sunk), 3), z],
                    "rotation": quaternion(ax, up, az), "scale": [s, s, s]})
    return out


def triangles(rocks):
    return sum(KIT[r["kit"]][3] for r in rocks)


if __name__ == "__main__":
    made = plan() + foot()
    by = {}
    for r in made:
        by[r["group"]] = by.get(r["group"], 0) + 1
    print(len(made), "rocks,", triangles(made), "triangles", by)
    out = os.path.join(os.environ.get("CLADDING_OUT", "."), "cladding_plan.json")
    if os.environ.get("CLADDING_OUT"):
        with open(out, "w") as f:
            json.dump(made, f)
        print("wrote", out)
