"""Where the mountains' crags and boulders stand: python Tools/World/pass_crags.py   (`map OUT.png` draws them too)
Reads the planned ground (pass_plan.py), the rocks' sizes (Crags.json) and the `crags` block of mountains.json; writes pass-crags.json, which
Tools/World/Place Area 1 Crags (Area1Crags) stands. Seeded: the same ground gives the same file. Last come the
`footholds` and the `brink`, laid by hand in the data. Four sets: `road`, along the pass's ways, close enough to
touch; `foot`, small ones between them, right beside the ways; `gorge`, in the ravine's walls and on its bed; `high`, large ones on the faces seen from afar, in the pass and round the camp valley.
"""
import json
import math
import os
import random
import sys

import numpy as np

args, sys.argv = sys.argv[1:], sys.argv[:1] + ["--only", "none"]
import mountains as mt
import pass_plan as p

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../..")
FILE = ROOT + "/docs/World/Areas/area-001/pass-crags.json"
SIZES = json.load(open(ROOT + "/Assets/_Game/Art/Environment/Pass/models/crags/Crags.json", encoding="utf-8"))["rocks"]
RULE = mt.M["crags"]
KINDS = {}
for name, r in SIZES.items():
    KINDS.setdefault(r["kind"], []).append(name)
H, C = p.NEW, p.C
GZ, GX = np.gradient(H, C)
SLOPE = np.degrees(np.arctan(np.hypot(GX, GZ)))
X, Z = np.meshgrid(p.XS, p.ZS)
# The faces as a crag feels them: over eight metres, not cell by cell.
box = lambda G, n: np.cumsum(np.cumsum(np.pad(G, ((n + 1, n), (n + 1, n)), mode="edge"), 0), 1)


def mean(G, n=4):
    S, k = box(G, n), 2 * n + 1
    return (S[k:, k:] - S[:-k, k:] - S[k:, :-k] + S[:-k, :-k]) / k / k


BX, BZ = mean(GX), mean(GZ)
WAYS = [(np.array(w["points"], float), w["half"]) for w in p.WAYS]
WATER = [(x, z, 0) for x, z in p.P["water"]["line"]]


def nearest(x, z):
    """Metres past the edge of the ways at these points, and the height of the way that is nearest."""
    best, high = np.full(np.shape(x), 1e9), np.zeros(np.shape(x))
    for w in p.WAYS:
        d, v, _ = p.along(x, z, w["points"])
        near = d - w["half"] < best
        best, high = np.where(near, d - w["half"], best), np.where(near, v[..., 0], high)
    return best, high


OFF, WAY_Y = (np.full(H.shape, 1e9), np.zeros(H.shape))
near = (X > -1010) & (X < -225) & (Z > -70) & (Z < 480)
OFF[near], WAY_Y[near] = nearest(X[near], Z[near])
RIVER = np.full(H.shape, 1e9)
RIVER[near] = p.along(X[near], Z[near], WATER)[0]


def closed(x, z):
    return any(a <= x <= b and c <= z <= d for a, b, c, d in RULE["keep"])


def cell(x, z):
    return min(max(int(round((z - p.ZS[0]) / C)), 0), H.shape[0] - 1), min(max(int(round((x - p.XS[0]) / C)), 0), H.shape[1] - 1)


def quaternion(yaw, pitch, roll):
    """Unity's: roll round z, then pitch round x, then yaw round y."""
    (cy, sy), (cx, sx), (cz, sz) = ((math.cos(a / 2), math.sin(a / 2)) for a in (yaw, pitch, roll))
    return [round(v, 4) for v in (cy * sx * cz + sy * cx * sz, sy * cx * cz - cy * sx * sz, cy * cx * sz - sy * sx * cz, cy * cx * cz + sy * sx * sz)]


def corners(x, z, yaw, half, depth):
    """The ground under a wall piece: its back on the point, its face towards `yaw`."""
    c, s = math.cos(yaw), math.sin(yaw)
    return [(x + a * c + b * s, z - a * s + b * c) for a in (-half, 0, half) for b in (0, depth)]


def on_way(rock):
    """True when any of the rock's box, as it will stand, comes out on a way or hangs under head height over it.
    The footprint is not enough: a crag under a road leans back into the bank, and its top comes up through the road."""
    x, y, z = rock["position"]
    if OFF[cell(x, z)] > 24:
        return False
    low, high = (np.array(SIZES[rock["rock"]][k]) * rock["scale"] * (.92, .97, .92) for k in ("min", "max"))
    v = np.stack(np.meshgrid(*(np.linspace(a, b, max(int((b - a) / .6), 2) + 1) for a, b in zip(low, high)), indexing="ij"), -1).reshape(-1, 3)
    q, w = np.array(rock["rotation"][:3]), rock["rotation"][3]
    v = v + 2 * np.cross(q, np.cross(q, v) + w * v) + (x, y, z)
    i, j = (np.clip(np.round((v[:, n] - o) / C).astype(int), 0, m - 1) for n, o, m in ((2, p.ZS[0], H.shape[0]), (0, p.XS[0], H.shape[1])))
    v = v[OFF[i, j] < 2]          # the grid is a metre wide: nothing further out can be on the way
    if not len(v):
        return False
    off, way = nearest(v[:, 0], v[:, 2])
    return bool(np.any((off < .35) & (v[:, 1] > way - .1) & (v[:, 1] < way + 2.7)))


class Taken:
    def __init__(self):
        self.grid = {}

    def free(self, x, y, z, r):
        k = 14
        i, j = int(x // k), int(z // k)
        return all((x - a) ** 2 + (z - b) ** 2 + (.7 * (y - h)) ** 2 > (r + q) ** 2 for di in range(-2, 3) for dj in range(-2, 3) for a, h, b, q in self.grid.get((i + di, j + dj), ()))

    def add(self, x, y, z, r):
        self.grid.setdefault((int(x // 14), int(z // 14)), []).append((x, y, z, r))


def faces(rng, name, k, mask, out, taken):
    """Crags against the steep ground of `mask`: turned to the slope, leaning back with it, their back and foot inside it."""
    ij = np.argwhere(mask)
    rng.shuffle(order := list(range(len(ij))))
    order.sort(key=lambda n: OFF[tuple(ij[n])] > k["reach"] * .4)       # beside the ways first: those walls are seen from arm's length
    count = 0
    for n in order:
        if count >= k["most"]:
            break
        i, j = ij[n]
        x, z, y = float(X[i, j]), float(Z[i, j]), float(H[i, j])
        if closed(x, z) or float(GROUPS[name][i, j]) < k["bare"]:
            continue
        kind = rng.choices(list(k["kinds"]), list(k["kinds"].values()))[0]
        rock = rng.choice(KINDS[kind])
        size, s = SIZES[rock], rng.uniform(*k["scale"])
        half, deep, high = size["max"][0] * s, size["max"][2] * s, size["max"][1] * s
        if not taken.free(x, y + high * .4, z, half * k["apart"]):
            continue
        gx, gz = float(BX[i, j]), float(BZ[i, j])
        steep = math.degrees(math.atan(math.hypot(gx, gz)))
        if steep < 30:
            continue
        yaw = math.atan2(-gx, -gz) + rng.uniform(-.16, .16)
        lean = math.radians(min((90 - steep) * .75, k["lean"]))
        sunk = k["sunk"] * s
        # Its top must still meet the wall, or it stands before it like a tooth.
        bx, bz = x - math.sin(yaw) * (math.sin(lean) * high + .5 * s), z - math.cos(yaw) * (math.sin(lean) * high + .5 * s)
        behind = float(p.at(bx, bz)) - y
        if behind < high * .55:
            s *= max(behind / (high * .55), 0)
            if s < k["scale"][0] * .6:
                continue
            half, deep, high = size["max"][0] * s, size["max"][2] * s, size["max"][1] * s
        back = max(deep - k["proud"], 0)                # the rest of it stands inside the wall
        x, z = x - math.sin(yaw) * back, z - math.cos(yaw) * back
        ok = True
        # The whole footprint, a metre or so apart: a wide piece can straddle a road that its corners miss.
        c, t = math.cos(yaw), math.sin(yaw)
        for a, b in ((x + u * c + v * t, z - u * t + v * c) for u in np.arange(-half * 1.15, half * 1.15 + 1, 1.2) for v in np.arange(0, deep * 1.2 + 1, 1.2)):
            if closed(a, b):
                ok = False
                break
            q = cell(a, b)
            if OFF[q] < k["way"] and y - 1 < WAY_Y[q] + 2.6 and y + high > WAY_Y[q] - 1.5 or RIVER[q] < 3 and y < float(H[q]) + 8:
                ok = False
                break
        if not ok:
            continue
        ends = [float(p.at(a, b)) for a, b in corners(x, z, yaw, half * .7, back)[1::2]]
        roll = math.atan2(ends[0] - ends[-1], half * 1.4) * -.35
        base = min(min(ends), y) - sunk
        out.append({"rock": rock, "set": name, "position": [round(x - math.sin(yaw) * .35 * s, 2), round(base, 2), round(z - math.cos(yaw) * .35 * s, 2)],
                    "rotation": quaternion(yaw, -lean, max(-.3, min(.3, roll))), "scale": [round(s * rng.uniform(.9, 1.15), 3), round(s, 3), round(s * rng.uniform(.9, 1.2), 3)],
                    "solid": bool(k["solid"])})
        if on_way(out[-1]):
            out.pop()
            continue
        taken.add(x, y + high * .4, z, half * k["apart"])
        count += 1
    print(name, "crags:", count)


def boulders(rng, name, k, mask, out, taken):
    """Fallen blocks, in groups, a third of each in the ground."""
    ij = np.argwhere(mask)
    rng.shuffle(order := list(range(len(ij))))
    count = 0
    for n in order:
        if count >= k["most"]:
            break
        i, j = ij[n]
        x0, z0 = float(X[i, j]), float(Z[i, j])
        big = rng.uniform(*k["scale"])
        for m in range(rng.randint(1, k["group"])):
            a, away = rng.uniform(0, 6.28), 0 if m == 0 else rng.uniform(1.2, 3.8) * big
            x, z = x0 + math.cos(a) * away, z0 + math.sin(a) * away
            rock = rng.choice(KINDS["boulder"] if m == 0 else ["Boulder_D", "Boulder_E", "Boulder_B"])
            s = big * (1 if m == 0 else rng.uniform(.5, .95))
            size = SIZES[rock]
            r = max(size["max"][0], size["max"][2]) * s
            q = cell(x, z)
            if closed(x, z) or OFF[q] < r + k["way"] or SLOPE[q] > 46 or not taken.free(x, float(H[q]), z, r * .8):
                continue
            gx, gz = float(BX[q]), float(BZ[q])
            yaw = rng.uniform(-math.pi, math.pi)
            f, g = gx * math.sin(yaw) + gz * math.cos(yaw), gx * math.cos(yaw) - gz * math.sin(yaw)
            y = float(p.at(x, z)) - size["max"][1] * s * rng.uniform(.18, .38) - .25 * r * math.hypot(gx, gz)
            out.append({"rock": rock, "set": name, "position": [round(x, 2), round(y, 2), round(z, 2)],
                        "rotation": quaternion(yaw, -math.atan(f) * .7 + rng.uniform(-.12, .12), math.atan(g) * .7 + rng.uniform(-.12, .12)),
                        "scale": [round(s * rng.uniform(.85, 1.2), 3) for _ in range(3)], "solid": r > .8})
            if on_way(out[-1]):
                out.pop()
                continue
            taken.add(x, float(H[q]), z, r * .8)
            count += 1
    print(name, "boulders:", count)


def steps(rng, name, k, mask, out, taken):
    """Blocks across the river where its bed drops, so that no fall is a straight bar from bank to bank."""
    line = p.P["water"]["line"]
    count, last = 0, -9
    walked = [((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), (b[0] - a[0], b[1] - a[1])) for a, b in zip(line, line[1:]) for t in np.arange(0, 1, 1 / max(math.hypot(b[0] - a[0], b[1] - a[1]), 1))]
    bed = [float(p.at(*at)) for at, _ in walked]
    for i in range(1, len(walked) - 2):
        if bed[i - 1] - bed[i + 1] < k["drop"] or i - last < 4:
            continue
        last = i
        (x0, z0), (dx, dz) = walked[i]
        n = math.hypot(dx, dz)
        for across in (-4.2, -2.3, -.4, 1.6, 3.6):
            if rng.random() < .25:
                continue
            across, along, s = across + rng.uniform(-.6, .6), rng.uniform(-1.6, 2.2), rng.uniform(*k["scale"])
            x, z = x0 + dx / n * along - dz / n * across, z0 + dz / n * along + dx / n * across
            rock, size = rng.choice(KINDS["boulder"]), None
            size = SIZES[rock]
            out.append({"rock": rock, "set": name, "position": [round(x, 2), round(float(p.at(x, z)) - size["max"][1] * s * rng.uniform(.25, .5), 2), round(z, 2)],
                        "rotation": quaternion(rng.uniform(-3.1, 3.1), rng.uniform(-.2, .2), rng.uniform(-.2, .2)), "scale": [round(s * rng.uniform(.85, 1.2), 3) for _ in range(3)], "solid": s > .5})
            count += 1
    print(name, "river steps:", count)


def brink(rng, out):
    """Boulders along an edge that would else be a ruler-straight line of bare earth over a drop."""
    for n, (x, z, s) in enumerate(RULE["brink"]):
        rock = ("Boulder_D", "Boulder_B", "Boulder_D", "Boulder_C")[n % 4]
        s *= 1.15 if rock == "Boulder_D" else .62
        out.append({"rock": rock, "set": "road", "position": [x, round(float(p.at(x, z)) - .3 * SIZES[rock]["max"][1] * s, 2), z],
                    "rotation": quaternion(rng.uniform(-3.1, 3.1), rng.uniform(-.15, .15), rng.uniform(-.15, .15)), "scale": [round(s * rng.uniform(.9, 1.15), 3) for _ in range(3)], "solid": True})
        if on_way(out[-1]):
            print("brink", n, "stands on a way")
    print("brink:", len(RULE["brink"]))


def footholds(out):
    """The blocks somebody climbs out of a hollow by: the flat part of Boulder_C's top (FLAT, in its own frame) on each point."""
    for n, (x, y, z) in enumerate(RULE["footholds"]):
        s, q = .85, cell(x, z)
        yaw = math.atan2(-float(BX[q]), -float(BZ[q])) + 2.2        # the high end of the block is then in the bank
        a, h, b = (v * s for v in FLAT)
        c, t = math.cos(yaw), math.sin(yaw)
        out.append({"rock": "Boulder_C", "set": "road", "position": [round(x - a * c - b * t, 2), round(y - h, 2), round(z + a * t - b * c, 2)],
                    "rotation": quaternion(yaw, 0, 0), "scale": [s, s, s], "solid": True})
        if on_way(out[-1]):
            print("foothold", n, "stands on a way")
    print("footholds:", len(RULE["footholds"]))


FLAT = (-.89, 1.24, .36)
GROUPS = {name: p.noise(X, Z + H, k["patch"], 80 + n) for n, (name, k) in enumerate(RULE["faces"].items())}


def masks():
    west, valley = (X > -985) & (X < -240) & (Z > -60) & (Z < 470), X > -240
    seen = np.zeros(H.shape, bool)
    seen[:, p.EDGE:] = p.walked(H[:, p.EDGE:])
    safe = mt.spread(seen[:, p.EDGE:], C, 40)
    still = np.full(H.shape, 1e9)
    still[:, p.EDGE:] = safe
    f, b = RULE["faces"], RULE["boulders"]
    pick = lambda k, m: m & (SLOPE > k["steep"]) & (H > k["y"][0]) & (H < k["y"][1])
    yield faces, "road", f["road"], pick(f["road"], west & (OFF > .8) & (OFF < f["road"]["reach"]) & (RIVER > 12))
    yield faces, "foot", f["foot"], pick(f["foot"], west & (OFF > .5) & (OFF < f["foot"]["reach"]) & (RIVER > 12))
    yield faces, "gorge", f["gorge"], pick(f["gorge"], west & (RIVER < f["gorge"]["reach"]) & (RIVER > 4) & (OFF > 2))
    yield faces, "high", f["high"], pick(f["high"], (X < -240) & (X > -1250) & (Z > -330) & (OFF > 40) & (RIVER > 45) | valley & (still > 14))
    low = SLOPE < 40
    yield boulders, "road", b["road"], west & low & (OFF > .5) & (OFF < b["road"]["reach"]) & (RIVER > 10)
    yield boulders, "gorge", b["gorge"], west & low & (RIVER < b["gorge"]["reach"]) & (RIVER > 1.5) & (OFF > 3)
    yield steps, "gorge", b["steps"], None


def plan():
    rng, out, taken = random.Random(RULE["seed"]), [], Taken()
    for lay, name, k, mask in masks():
        lay(rng, name, k, mask, out, taken)
    footholds(out)
    brink(rng, out)
    return out


if __name__ == "__main__":
    rocks = plan()
    with open(FILE, "w", encoding="utf-8", newline="\n") as f:
        f.write('{"_about": "Written by Tools/World/pass_crags.py: the poses of the mountains\' crags and boulders. Change mountains.json, crags.",\n"rocks": [\n')
        f.write(",\n".join(json.dumps(r) for r in rocks) + "\n]}\n")
    print(len(rocks), "rocks,", sum(SIZES[r["rock"]]["triangles"][0] for r in rocks), "triangles at full detail")
    if args[:1] == ["map"]:
        from PIL import Image, ImageDraw
        a, b = p.XS.searchsorted(-1000), p.XS.searchsorted(-230)
        shade = np.clip(110 + 60 * (GX - GZ), 20, 235)[:, a:b][::-1]
        im = Image.fromarray(shade.astype("uint8")).convert("RGB").resize(((b - a) * 2, H.shape[0] * 2))
        d = ImageDraw.Draw(im)
        for r in rocks:
            q = cell(r["position"][0], r["position"][2])
            u, v = (q[1] - a) * 2, (H.shape[0] - q[0]) * 2
            d.ellipse((u - 4, v - 4, u + 4, v + 4), fill={"road": "orange", "gorge": "cyan", "high": "red"}[r["set"]])
        im.crop((0, 0, im.width, im.height)).save(args[1])
