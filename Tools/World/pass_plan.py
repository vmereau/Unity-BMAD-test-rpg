"""Area 1: the mountain pass, checked on a copy of the ground. Writes nothing in Unity.

    python Tools/World/pass_plan.py [--only road|views|walk|trees|draw] [OUTDIR]     no part named: every check, and with
                                                                                    OUTDIR pass-plan.png and pass-views.png
    python Tools/World/area_views.py --pass check|eye|map ...                        any view check, on the planned ground

    python Tools/World/pass_plan.py --export         writes pass-ground.bin, which Tools/World/Build Mountain Pass Ground reads in Unity

The mountains round it (crests of the valley's walls, high ground of the pass, far peaks): mountains.json through mountains.py.
Shapes: docs/World/Areas/area-001/pass.json, over the valley's ground as it was before the pass (pass-base.bin) and a second terrain west of it. The grid here holds
both: x -1500 to 500, z -500 to 500, one shared column at x = -500.
Limits: bridges, walls, rocks and water are not in the ground, so a bridge counts as a gap; a step under 1 m is not seen, so
what a jump can climb is proved in Unity with the player's body.
"""
import gzip
import hashlib
import json
import os
import struct
import sys

import numpy as np

import area_views as a
import mountains as mt
import north_arm_plan as arm

FILE = a.ROOT + "/docs/World/Areas/area-001/pass.json"
P = json.load(open(FILE, encoding="utf-8"))
C = a.SIZE / (a.RES - 1)
EDGE = a.RES - 1            # the column of x = -500
WAYS = [w for w in P["ways"] if "id" in w]
SHELVES = [s for s in P["shelves"] if "id" in s]
ROAD = [w for w in WAYS if w["id"].startswith("pass-road")]


def _need(block, name, keys):
    for k in keys:
        if k not in block:
            sys.exit(f"pass.json: {name} has no '{k}'; nothing written")
    return block


for _name, _keys in (("hollow", ("y", "west", "ease", "east", "eastEase", "outline", "shelf", "lookout", "steps", "stream", "scramble", "worn", "firs")),):
    CAMP = _need(_need(P, "the file", (_name,))[_name], _name, _keys)
for _name, _keys in dict(shelf=("y", "front", "outline"), lookout=("at", "y", "radius", "half", "path"), steps=("first", "ledge", "second", "top"),
                         stream=("points", "gorge", "width", "depth", "pool"), scramble=("half", "points")).items():
    _need(CAMP[_name], "hollow." + _name, _keys)


CAMP_X, CAMP_Z = (-712, -608), (150, 245)      # where the night camp's hollow works


def ss(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def noise(X, Z, spacing, seed):
    """valley_plan.noise, on any grid."""
    cell, turn = spacing * 2.9, seed * 1.1
    x, z = (X * np.cos(turn) - Z * np.sin(turn)) / cell, (X * np.sin(turn) + Z * np.cos(turn)) / cell
    x0, z0 = np.floor(x), np.floor(z)
    u, v = x - x0, z - z0

    def corner(dx, dz):
        with np.errstate(over="ignore"):
            h = ((x0 + dx).astype(np.int64) * 374761393 + (z0 + dz).astype(np.int64) * 668265263 + seed * 1442695041).astype(np.uint64) & 0xFFFFFFFF
            h = ((h ^ (h >> np.uint64(13))) * np.uint64(1274126177)) & np.uint64(0xFFFFFFFF)
            h = h ^ (h >> np.uint64(16))
        t = h.astype(float) * (2 * np.pi / 4294967296.0)
        return np.cos(t) * (u - dx) + np.sin(t) * (v - dz)

    fu, fv = u ** 3 * (u * (u * 6 - 15) + 10), v ** 3 * (v * (v * 6 - 15) + 10)
    low, high = corner(0, 0) * (1 - fu) + corner(1, 0) * fu, corner(0, 1) * (1 - fu) + corner(1, 1) * fu
    return (low * (1 - fv) + high * fv) * 4.0


def along(X, Z, pts):
    """Distance to a line, its values (every column after x and z) at the nearest point, and the side: + is left of it."""
    pts = np.array(pts, float)
    best, side = np.full(X.shape, 1e9), np.zeros(X.shape)
    vals = np.zeros(X.shape + (pts.shape[1] - 2,))
    for p, q in zip(pts, pts[1:]):
        v = q[:2] - p[:2]
        t = np.clip(((X - p[0]) * v[0] + (Z - p[1]) * v[1]) / (v @ v), 0, 1)
        dx, dz = X - p[0] - t * v[0], Z - p[1] - t * v[1]
        d = np.hypot(dx, dz)
        m = d < best
        best[m] = d[m]
        side[m] = np.sign(v[0] * dz - v[1] * dx)[m]
        vals[m] = (p[2:] + t[..., None] * (q[2:] - p[2:]))[m]
    return best, vals, side


def rect(X, Z, r):
    x, z, w, d = r
    return np.hypot(np.maximum(abs(X - x) - w / 2, 0), np.maximum(abs(Z - z) - d / 2, 0))


def shape(H, X, Z):
    """The pass over ground H. Order: gorge, scar, then what is walked on."""
    g, s = P["gorge"], P["rapids"]
    rough = noise(X, Z, 9, 211)
    # The gorge.
    d, v, _ = along(X, Z, g["points"])
    bed, half, rim, hollow = np.moveaxis(v, -1, 0)
    t = np.maximum(d + 1.2 * rough * ss((d - half) / 6) - half, 0) / (rim - half)
    lip = np.maximum(g["rim"], bed + g["least"])        # up the ravine the walls climb with the bed
    walls = bed + (lip - bed) * np.where(t < 1, t ** hollow, 1 + (t - 1) * 4.5)
    enter = ss((-500 - X) / g["enter"])
    H = H + (np.minimum(H, walls) - H) * enter
    # The bare face over the rapids.
    k = s["scar"]
    scar = k["y"] + np.maximum(Z - k["z"], 0) * k["steep"] + np.maximum(np.abs(X - k["x"]) - k["half"], 0) * 2.4 + 1.5 * rough
    H = np.where(Z > k["z"] - 4, np.minimum(H, scar), H)
    k = s["crown"]
    d, v, _ = along(X, Z, k["points"])
    crown = v[..., 0] + np.maximum(d - k["half"], 0) * k["slope"]
    H = np.where(crown > k["from"], np.minimum(H, crown), H)
    # What is walked on: first every cut, then every bank, then the level beds.
    top, bank = np.full(X.shape, 1e9), np.full(X.shape, -1e9)
    beds = []
    for w in WAYS:
        d, v, side = along(X, Z, w["points"])
        y, out = v[..., 0], np.maximum(d - w["half"], 0)
        wall = np.maximum(out + .8 * rough * ss(out / 5) - .6, 0) * w["cut"]
        # The open side falls away past a verge, so the road runs on a ledge; a way beyond it brings its own bank.
        verge, far = (1.2, 8) if w["half"] < 2 else (3 + .6 * rough, 20)
        level = np.where(out < far, -np.maximum(out - verge, 0) * 1.3, -(far - 3) * 1.3 + (out - far) * w["cut"])
        is_open = (side > 0) if w["open"] == "left" else (side < 0) if w["open"] == "right" else np.ones(X.shape, bool)
        if w.get("ledge"):
            # A way that starts on a shelf digs nothing behind its first point.
            p, q = (np.array(c[:2], float) for c in w["points"][:2])
            behind = ((p[0] - X) * (q - p)[0] + (p[1] - Z) * (q - p)[1]) / np.hypot(*(q - p))
            level = level + np.maximum(behind, 0) * 3.5
        # Low down, the drop stops at the river's own bank instead of digging under its bed.
        top = np.minimum(top, np.where(is_open, np.maximum(y + level, np.minimum(y, 2.2)), y + np.where(is_open, level, wall)))
        bank = np.maximum(bank, y - np.maximum(out - .7, 0) * w["fill"])
        beds.append((out, y))
    for q in SHELVES:
        out = rect(X, Z, q["rect"])
        top = np.minimum(top, q["y"] + np.maximum(out + .8 * rough * ss(out / 5), 0) * q["cut"])
        bank = np.maximum(bank, q["y"] - np.maximum(out - .5, 0) * 1.9)
        beds.append((out, np.full(X.shape, float(q["y"]))))
    bank += (np.minimum(bank, walls) - bank) * enter    # no bank fills the gorge
    H = np.maximum(np.minimum(H, top), bank)
    near, y = np.full(X.shape, 1e9), H.copy()
    for out, h in beds:
        m = out < near
        near[m], y[m] = out[m], h[m]
    k = 1 - ss(near / .9)
    return H * (1 - k) + y * k


def closed(pts, n=14):
    """A closed outline, rounded through its points."""
    q, r = np.array(pts, float), []
    for i in range(len(q)):
        b, c, d, e = q[i - 1], q[i], q[(i + 1) % len(q)], q[(i + 2) % len(q)]
        r += [.5 * (2 * c + (d - b) * t + (2 * b - 5 * c + 4 * d - e) * t * t + (3 * c - b - 3 * d + e) * t ** 3) for t in np.arange(n) / n]
    return np.array(r)


def past(X, Z, o):
    """Metres past a closed outline, negative inside."""
    d = along(X, Z, [(*q, 0) for q in o] + [(*o[0], 0)])[0]
    x, z, hit = o[:, 0], o[:, 1], np.zeros(np.shape(X), bool)
    for i in range(len(o)):
        j = i - 1
        hit ^= ((z[i] > Z) != (z[j] > Z)) & (X < (x[j] - x[i]) * (Z - z[i]) / (z[j] - z[i] + 1e-12) + x[i])
    return np.where(hit, -d, d)


def rapids(H, X, Z):
    """The gorge's floor filled up with gravel, falling to the river's bed at its mouth. Ground that stands higher is left alone."""
    k = P["rapids"]
    d, v, _ = along(X, Z, k["points"])
    y = v[..., 0] + .12 * noise(X, Z, 9, 211) * ss((v[..., 0] + 6) / 3) + .5 * ss((d - 5) / 8)      # a shallow trough for the stream
    return np.where(d < k["fill"], np.maximum(H, y), H)


def hollow(H, X, Z):
    """The night camp's ground over ground H: the rounded floor, two broken rock steps round it, the sleeping shelf with a soft front, the
    lookout, the stream's bed and the hidden scramble."""
    h, s, t, look, top = CAMP, CAMP["shelf"], CAMP["steps"], CAMP["lookout"], CAMP["y"]
    road, ry, _ = along(X, Z, next(w for w in WAYS if w["id"] == "pass-road-west")["points"])
    d = past(X, Z, closed(h["outline"]))
    n1, n2, n3 = noise(X, Z, 11, 71), noise(X, Z, 24, 72), noise(X, Z, 5, 73)
    e = np.maximum(d + .9 * n1 * ss(d / 3) + .35 * n3 * ss(d / 2), 0)
    # The steps' height and depth change along the curve; near the west nose they run together.
    west = ss((-676 - X) / 14)
    a1 = np.clip(t["first"] + 3 * n2 + 1.2 * n1 - 1.2 * west, 4.2, 11)
    w1 = np.clip(t["ledge"] + 3.2 * n2 + 2.2 * n1, .4, 9) * (1 - .8 * west)
    a2 = np.clip(t["second"] + 3.5 * n1 - 2.5 * n2, 5, 15)
    e1 = a1 / 2.6
    e2 = e1 + w1
    e3 = e2 + a2 / 2.4
    e4 = e3 + np.clip(t["top"] + 4 * n1 - 3 * n2, .3, 10)
    y = np.where(e < e1, e * 2.6, np.where(e < e2, a1 + (e - e1) * .28, np.where(e < e3, a1 + w1 * .28 + (e - e2) * 2.4,
                 a1 + w1 * .28 + a2 + np.where(e < e4, (e - e3) * .3, (e4 - e3) * .3 + (e - e4) * 2.1))))
    G = np.where(((Z > 172) | (X > -634) & (Z > 167)) & (d > 0), np.minimum(H, top + y), H)
    # Towards the gorge the old straight edge goes; the road and its bank stay.
    keep = np.clip(np.maximum(np.maximum(ss((d - 2.5) / 5), ss((-686 - X) / 6)), ss((X + 647) / 5)), 0, 1)
    G = np.where((Z < 170) & (d > 0) & (road > 3.2), np.minimum(G, top + .2 - d * 1.9) * (1 - keep) + G * keep, G)
    k = ss((road - 2.5) / 2.5)
    G = np.where(d <= 0, ry[..., 0] * (1 - k) + top * k, G)
    # The sleeping shelf: level, its front a soft slope that can be walked up anywhere.
    m = past(X, Z, closed(s["outline"]))
    G = np.where((d <= 0) & (Z > 176), np.maximum(G, top + (s["y"] - top) * (1 - ss(m / s["front"]))), G)
    G = np.where(m < 0, s["y"], G)
    p, v, _ = along(X, Z, look["path"])
    q = np.maximum(p - look["half"], 0)
    G = np.minimum(np.maximum(G, v[..., 0] - q * 2.4), np.where(p < 14, v[..., 0] + q * 2.6, 1e9))
    q = np.maximum(np.hypot(X - look["at"][0], Z - look["at"][1]) - look["radius"], 0)
    G = np.minimum(np.maximum(G, look["y"] - q * 2.6), look["y"] + q * 2.6)
    c, v, _ = along(X, Z, h["stream"]["points"])
    v = v[..., 0]
    fade = 1 - ss((c - 1.8) / 1.7)              # a hard end here cuts a slot into the wall behind the pool
    G = np.where(v <= top + .2, G + (np.minimum(G, v + np.maximum(c - .7, 0) * .35) - G) * fade, G) - np.where(v > top + .2, .6 * (1 - ss(c / 1.8)), 0)
    px, pz, wide, deep = h["stream"]["pool"]
    G = G - np.where(G < top + 1.5, deep * (1 - ss((np.hypot(X - px, Z - pz) - .6) / (wide - .6))), 0)
    c, v, _ = along(X, Z, h["scramble"]["points"])
    q = np.maximum(c - h["scramble"]["half"], 0)
    G = np.where(c < 14, np.minimum(np.maximum(G, v[..., 0] - q * 2.6), v[..., 0] + q * 2.8), G)
    # Both ends join the old mountain: without the east one the shape stopped in a straight cliff 18 m high.
    return H + (G - H) * ss((X - h["west"]) / h["ease"]) * ss((h["east"] - X) / h["eastEase"])


def at(x, z, H=None):
    """Bilinear height."""
    H = NEW if H is None else H
    j, i = (np.asarray(x, float) + 1500) / C, (np.asarray(z, float) + 500) / C
    j0, i0 = np.minimum(j.astype(int), H.shape[1] - 2), np.minimum(i.astype(int), H.shape[0] - 2)
    u, v = j - j0, i - i0
    return (H[i0, j0] * (1 - u) + H[i0, j0 + 1] * u) * (1 - v) + (H[i0 + 1, j0] * (1 - u) + H[i0 + 1, j0 + 1] * u) * v


def relief_on(G, i, j, X, Z, today):
    """Buttresses and gullies in the walls: the ground is read a few metres aside, so a face bends but gains no ledge to climb. Nothing
    moves on or beside what is walked on or built, on the river's bed, or on valley ground the pass left alone."""
    k, H = P["relief"], G[i, j]
    ways = [w["points"] for w in WAYS], [w["half"] for w in WAYS]
    out = np.min([along(X, Z, p)[0] - h for p, h in zip(*ways)] + [rect(X, Z, q["rect"]) for q in SHELVES], 0)
    d, v, _ = along(X, Z, P["gorge"]["points"])
    out = np.minimum(out, d - v[..., 1])
    out = np.minimum(out, along(X, Z, [p for p in P["rapids"]["points"] if p[0] > -505])[0] - P["rapids"]["half"])
    for q in [m["points"] + [m["width"] / 2] for m in P["marks"] if "points" in m] + k["keep"]:
        out = np.minimum(out, along(X, Z, [c + [0] for c in q[:2]])[0] - q[2] - 3)       # what is built was fitted to the ground
    share = ss((out - k["clear"]) / k["ease"]) * np.where(X < -500, 1, ss(np.abs(H - today) / 3))
    soft = H                                     # smoothed: on a cliff the raw height jumps from sample to sample and tears needles
    for axis in (0, 1, 0, 1):
        pad = np.pad(soft, [(8, 8) if n == axis else (0, 0) for n in (0, 1)], mode="edge")
        run = np.cumsum(np.insert(pad, 0, 0, axis), axis)
        soft = (np.take(run, range(17, run.shape[axis]), axis) - np.take(run, range(run.shape[axis] - 17), axis)) / 17
    u, w = X + .3 * soft, Z - .2 * soft         # leans with height, or the walls hang like curtains
    move = [sum(a * noise(u, w, g, q + n) for g, a, q in k["noise"]) * share for n in (0, 50)]
    most = np.maximum(out, 0) * .5 / np.maximum(np.hypot(*move), 1e-6)
    move = [m * np.minimum(most, 1) for m in move]
    new = at(np.clip(X + move[0], -1499, 499), np.clip(Z + move[1], -499, 499), G)
    # Benches and broken blocks in the high faces, away from what is walked on.
    new = mt.strata(new, X, Z, .45 * ss((out - 7) / 12) * np.where(X < -500, 1, ss(np.abs(H - today) / 3)))
    # A crest thinner than the grid stands as a row of needles: worn down to its neighbours, along with any lone spike.
    worn = (out > .5) & (share > 0) | (out > .5) & (X < -500)
    for _ in range(12):
        side = np.pad(new, 1, mode="edge")
        mean = (side[2:, 1:-1] + side[:-2, 1:-1] + side[1:-1, 2:] + side[1:-1, :-2]) / 4
        new = np.where(worn & (new > mean + k["crest"]), mean + k["crest"], new)
    return new


def off_pass(X, Z):
    """Metres past the nearest way, shelf or river bed."""
    d, v, _ = along(X, Z, P["gorge"]["points"])
    out = np.minimum(d - v[..., 1] - 14, np.min([along(X, Z, w["points"])[0] - w["half"] for w in WAYS] + [rect(X, Z, q["rect"]) for q in SHELVES], 0))
    return np.maximum(out, 0)


def walked(H):
    """Everywhere in the valley a body gets to on foot from the camp, sliding and falling included."""
    ok = np.degrees(np.arctan(np.hypot(*np.gradient(H, C)))) < 47
    seen, n = np.zeros(H.shape, bool), 0
    i, j = int(round(500 / C)), int(round(500 / C))
    seen[i - 4:i + 5, j - 4:j + 5] = True
    while seen.sum() != n:
        n = seen.sum()
        for ax in (0, 1):
            for r in (1, -1):
                S, K = (np.moveaxis(q, ax, 0)[::r] for q in (seen, ok))
                for q in range(1, S.shape[0]):
                    S[q] |= S[q - 1] & K[q]
    return seen


def build(valley):
    """The two terrains as one grid (z, x): the valley's own ground with its new walls east of x = -500, the pass's shapes over both."""
    n, r = a.RES, P["reach"]
    xs, zs = -1500 + np.arange(2 * n - 1) * C, -500 + np.arange(n) * C
    X, Z = np.meshgrid(xs, zs)
    seen = walked(valley)
    crest = mt.crests(valley.astype(float), X[:, EDGE:], Z[:, EDGE:], seen, mt.spread(seen, C, sum(mt.M["valley"]["clear"]) + 2))
    arm.cut(crest, X[:, EDGE:], Z[:, EDGE:])
    hill = mt.strips(lambda x, z: mt.west(x, z, off_pass(x, z)), X[:, :EDGE], Z[:, :EDGE])
    blend = ss((-500 - X[:, :EDGE]) / r["blend"])
    H = np.concatenate([crest[:, :1] * (1 - blend) + hill * blend, crest], 1).astype(float)
    i = slice(*np.searchsorted(zs, r["z"]))
    j = slice(*np.searchsorted(xs, r["x"]))
    x, z = X[i, j], Z[i, j]
    fade = ss(np.minimum(np.minimum(x - r["x"][0], r["x"][1] - x), np.minimum(z - r["z"][0], r["z"][1] - z)) / 12)
    before = H[i, j].copy()
    H[i, j] += (mt.strips(shape, H[i, j], x, z) - H[i, j]) * fade
    if "relief" in P:
        rough = relief_on(H, i, j, x, z, before)
        H[i, j] += (rough - H[i, j]) * fade
    H[i, j] = rapids(H[i, j], x, z)
    i, j = slice(*np.searchsorted(zs, CAMP_Z)), slice(*np.searchsorted(xs, CAMP_X))
    H[i, j] = hollow(H[i, j], X[i, j], Z[i, j])
    return H, xs, zs


BASE = a.ROOT + "/docs/World/Areas/area-001/pass-base.bin"
GROUND = a.ROOT + "/docs/World/Areas/area-001/pass-ground.bin"
CRESTS = a.ROOT + "/docs/World/Areas/area-001/mountain-crests.bin.gz"          # what the valley's walls gain
LAID = a.ROOT + "/docs/World/Areas/area-001/mountain-crests-laid.bin.gz"       # the same file, as Unity last put it in the terrain
PEAKS = a.ROOT + "/docs/World/Areas/area-001/far-peaks.bin.gz"                 # the ring of far peaks
STEP = a.HEIGHT / 32766                                                       # one step of a terrain's heights
VJ, VI = [int(round((v + 500) / C)) for v in (-500, -231)], [int(round((v + 500) / C)) for v in (-61, 291)]


def valley_before():
    """The valley's heights without what this script adds to them: the crests laid by Tools/World/Raise Area 1 Mountain Crests are taken
    off again (whole steps, so nothing is lost), and west of x -231 the ground is as it was before the pass was built there."""
    H = a._H.astype(float).copy()
    if os.path.exists(LAID):
        H -= np.frombuffer(gzip.open(LAID).read()[8:], "<i2").reshape(H.shape) * STEP
    box = np.s_[VI[0]:VI[1], VJ[0]:VJ[1]]
    if not os.path.exists(BASE):
        H[box].astype("<f4").tofile(BASE)
    H[box] = np.fromfile(BASE, "<f4").reshape(H[box].shape)
    return H


def export():
    """Heights in steps of 600 / 65535 m over y -30: the whole western terrain, then the valley's box."""
    q = lambda G: np.clip(np.round((G - a.ORIGIN_Y) / a.HEIGHT * 65535), 0, 65535).astype("<u2").tobytes()
    box = NEW[VI[0]:VI[1], EDGE + VJ[0]:EDGE + VJ[1]]
    with open(GROUND, "wb") as f:
        f.write(struct.pack("<6i", 0x53534150, a.RES, VJ[0], VI[0], box.shape[1], box.shape[0]))
        f.write(q(NEW[:, :EDGE + 1]) + q(box))
    add = np.round((NEW[:, EDGE:] - TODAY) / STEP).astype("<i2")
    add[VI[0]:VI[1], VJ[0]:VJ[1]] = 0                       # the pass gives its own box whole
    with open(CRESTS, "wb") as f, gzip.GzipFile("", "wb", 9, f, 0) as z:      # no name or time inside: the same ground gives the same bytes
        z.write(struct.pack("<2i", 0x54534352, a.RES) + add.tobytes())
    peaks = mt.ring(lambda x, z: at(x, z))
    with open(PEAKS, "wb") as f, gzip.GzipFile("", "wb", 9, f, 0) as z:
        z.write(struct.pack("<3i", 0x4B414550, *peaks.shape[:2]) + peaks.astype("<f4").tobytes())
    print("wrote", GROUND, CRESTS, PEAKS)


a.load()
TODAY = valley_before()
TREES = a._TREES.copy()
XS, ZS = -1500 + np.arange(2 * a.RES - 1) * C, -500 + np.arange(a.RES) * C


def built():
    """build(TODAY), kept in Temp/ until the data, the scripts or the valley's ground change."""
    key = hashlib.sha1(TODAY.astype("<f4").tobytes())
    for path in (FILE, mt.FILE, arm.FILE, __file__, mt.__file__, arm.__file__):
        key.update(open(path, "rb").read())
    kept = a.ROOT + f"/Temp/pass-plan-{key.hexdigest()[:16]}.npy"
    if os.path.exists(kept):
        return np.load(kept)
    H = build(TODAY)[0]
    os.makedirs(os.path.dirname(kept), exist_ok=True)
    np.save(kept + f".{os.getpid()}.npy", H)
    os.replace(kept + f".{os.getpid()}.npy", kept)
    return H


NEW = built()


# ---- trees ----------------------------------------------------------------------------------------------------------------

def felled():
    """Every tree the pass takes: index, and why (way, ground, view)."""
    k, T, why = P["trees"], TREES, np.full(len(TREES), "", dtype=object)
    x, z = T[:, 0], T[:, 1]
    near = np.min([along(x, z, w["points"])[0] - w["half"] for w in WAYS] , 0)
    level = np.min([rect(x, z, q["rect"]) for q in SHELVES], 0)
    moved = np.abs(at(x, z) - at(x, z, np.concatenate([np.zeros((a.RES, EDGE)), TODAY], 1)))
    v = k["view"]
    rx, rz = x - v["from"][0], z - v["from"][1]
    d, b = np.hypot(rx, rz), np.degrees(np.arctan2(rz, rx))
    top = at(x, z) + T[:, 2]
    why[(b > v["bearings"][0]) & (b < v["bearings"][1]) & (d > 8) & (d < v["to"]) & (top > v["eye"] + (v["aim"] - v["eye"]) * d / 332)] = "view"
    why[moved > k["moved"]] = "ground"
    why[(near < k["ways"]) | (level < k["shelves"])] = "way"
    return why


def region(x, z):
    import wood_plan
    if not hasattr(region, "all"):
        w = json.load(open(a.ROOT + "/docs/World/Areas/area-001/wilds.json", encoding="utf-8"))
        region.all = [(r["id"], r["outline"]) for r in w["wood"]["regions"]]
    return next((i for i, o in region.all if wood_plan._inside((x, z), o)), "no region")


def check_trees():
    why, T = felled(), TREES
    k = np.nonzero(why != "")[0]
    print(f"== Trees: {len(k)} of {len(T)} go")
    rows = {}
    for i in k:
        rows.setdefault((region(T[i, 0], T[i, 1]), why[i], "tree" if T[i, 2] > 5 else "low"), []).append(i)
    for (r, w, h), n in sorted(rows.items()):
        print(f"  {r:12s} {w:7s} {h:5s} {len(n):4d}")
    if "--list" in sys.argv:
        for key, n in sorted(rows.items()):
            print(*key, " ".join(f"({T[i, 0]:.0f},{T[i, 1]:.0f})" for i in n))


# ---- road, rapids, fall ----------------------------------------------------------------------------------------------------

def dense(pts, step=1.0):
    pts, out = np.array(pts, float), []
    for p, q in zip(pts, pts[1:]):
        n = max(int(np.hypot(*(q - p)[:2]) / step), 1)
        out += [p + (q - p) * i / n for i in range(n)]
    return np.array(out + [pts[-1]])


def check_road():
    print("== Road")
    for w in ROAD:
        q = dense(w["points"])
        run = np.hypot(*np.diff(q[:, :2], axis=0).T)
        off = np.abs(at(q[:, 0], q[:, 1]) - q[:, 2]).max()
        n = np.gradient(q[:, :2], axis=0)
        n = np.stack([-n[:, 1], n[:, 0]], 1) / np.hypot(*n.T)[:, None]
        tilt = max(np.abs(at(*(q[:, :2] + n * s).T) - q[:, 2]).max() for s in (-2.2, 2.2))
        pts = np.array(w["points"])
        most = max(abs(e[2] - p[2]) / np.hypot(*(e - p)[:2]) for p, e in zip(pts, pts[1:])) * 100
        s = np.r_[0, np.cumsum(run)]
        bend = 1e9
        for i in range(len(q)):      # radius over 12 m of road
            j, k = np.searchsorted(s, [s[i] + 6, s[i] + 12])
            if k < len(q):
                A, B, D = q[i, :2], q[j, :2], q[k, :2]
                area = abs((B - A)[0] * (D - A)[1] - (B - A)[1] * (D - A)[0]) / 2
                if area > 1e-6:
                    bend = min(bend, np.hypot(*(B - A)) * np.hypot(*(D - B)) * np.hypot(*(D - A)) / (4 * area))
        print(f"  {w['id']:17s} {run.sum():4.0f} m, steepest {most:4.1f} %, tightest bend {bend:4.0f} m, bed off its height by {off:.2f} m, edges by {tilt:.2f} m")
    m = next(m for m in P["marks"] if m["id"] == "pass-broken-ledge")
    for x, z in m["gap"]:
        print(f"  fall from the ledge's gap at ({x}, {z}): {m['y'] - float(at(x, z)):.0f} m")
    seam = np.abs(NEW[:, EDGE] - np.concatenate([np.zeros((a.RES, EDGE)), TODAY], 1)[:, EDGE])
    print(f"  shared edge x = -500: the valley's own column moves at z {ZS[seam > .05].min():.0f} to {ZS[seam > .05].max():.0f}, by {seam.max():.0f} m at most (both terrains get the same column)")
    move = NEW[:, EDGE:] - TODAY
    k = np.nonzero(np.abs(move) > .3)
    print(f"  valley ground that moves: x {XS[EDGE:][k[1].min()]:.0f} to {XS[EDGE:][k[1].max()]:.0f}, z {ZS[k[0].min()]:.0f} to {ZS[k[0].max()]:.0f}; up {move.max():.0f} m, down {-move.min():.0f} m")


# ---- walking --------------------------------------------------------------------------------------------------------------

J = slice(*np.searchsorted(XS, [-1010, -150]))
I = slice(*np.searchsorted(ZS, [-150, 470]))


def flood(H, start, block=None, fall=False):
    """Cells reached on foot. The game stops a body on ground over 45 degrees: 46 is walked here, to stay on the safe side of a
    grid's error. fall: it may also slide or drop down anything, never up."""
    G = H[I, J]
    ok = np.degrees(np.arctan(np.hypot(*np.gradient(G, C)))) < 46
    if block is not None:
        ok &= ~block
    seen = np.zeros(G.shape, bool)
    for x, z in start:
        i, j = int(round((z + 500) / C)) - I.start, int(round((x + 1500) / C)) - J.start
        seen[i - 1:i + 2, j - 1:j + 2] |= ok[i - 1:i + 2, j - 1:j + 2]
    n = 0
    while seen.sum() != n:
        n = seen.sum()
        for ax in (0, 1):
            for r in (1, -1):
                S, K, h = (np.moveaxis(q, ax, 0)[::r] for q in (seen, ok, G))
                for q in range(1, S.shape[0]):
                    S[q] |= S[q - 1] & ((K[q] & (K[q - 1] | (h[q] < h[q - 1]))) | (fall & (h[q] < h[q - 1])))
    return seen


def inside(seen, x, z):
    i, j = int(round((z + 500) / C)) - I.start, int(round((x + 1500) / C)) - J.start
    return bool(seen[i - 1:i + 2, j - 1:j + 2].any())


FIRST_STEP = 74             # the camp's first rock step is walked on, nothing above it
SPOTS = {"road up, before the bend": (-820, 151), "road up, past the bend": (-890, 225), "night camp": (-665, 174), "sleeping shelf": (-675, 192), "lookout": (-694.5, 180.5), "first step": (-650, 204.5), "bridge, camp end": (-607, 132), "bridge, far end": (-589, 85), "ruins": (-673, 60),
         "corner": (-332, 34), "hairpin": (-487, 67), "arrival road": (-255, 92), "worker's spot": (-660, 112), "rapids, top": (-482, 133)}


def check_walk():
    print("== Walking (bridges not built)")
    x, z = np.meshgrid(XS[J], ZS[I])
    for name in ("night camp", "bridge, far end", "arrival road", "worker's spot"):
        f = flood(NEW, [SPOTS[name]])
        print(f"  from {name}: {', '.join(n for n, p in SPOTS.items() if inside(f, *p) and n != name) or 'nothing else'}")
        high = f & (x < -340) & (NEW[I, J] > np.where((x > CAMP_X[0]) & (x < CAMP_X[1]) & (z > 185), FIRST_STEP, 68))
        rim = f[0].any() or f[-1].any() or f[:, 0].any()
        print(f"      highest ground west of x -340: {NEW[I, J][f & (x < -340)].max():.0f} m{'; LEAVES the pass at ' + str([(int(x[k]), int(z[k])) for k in zip(*np.nonzero(high))][:3]) if high.any() else ''}{'; reaches the edge of the test' if rim and name != 'arrival road' else ''}")
    f = flood(NEW, [SPOTS["night camp"], SPOTS["bridge, far end"]], fall=True)
    high = f & (x < -340) & (NEW[I, J] > np.where((x > CAMP_X[0]) & (x < CAMP_X[1]) & (z > 185), FIRST_STEP, 68))
    print(f"  letting the player fall anywhere: {'LEAVES the pass' if high.any() else 'never above the pass'}")


# ---- views ----------------------------------------------------------------------------------------------------------------

def use(H=None, trees=None):
    """Puts the planned ground and trees behind area_views."""
    H = NEW if H is None else H
    a._WEST = H[:, :EDGE + 1].astype(np.float32)
    a._H = H[:, EDGE:].astype(np.float32)
    a._TREES = TREES[felled() == ""] if trees is None else trees
    a._SLOPE = np.degrees(np.arctan(np.hypot(*np.gradient(a._H, C))))


def check_views():
    sp = a._spatial()

    def run():
        tg, out = a._all_targets(sp), {}
        for s in sp["sightlines"]:
            x, z = s["from"]
            out[s["id"]] = a.line_clear(x, z, float(a.ground(x, z)) + s["eye"], *tg[s["to"]], s.get("clear", 8))
        for v in sp["vistas"] + sp["overlooks"]:
            if v["status"] == "rejected":
                continue
            y = float(v["y"]) if "y" in v else float(a.ground(v["x"], v["z"])) + v["eye"]
            for n in v.get("reveals", tg):
                out[v["id"] + " > " + n] = a.line_clear(v["x"], v["z"], y, *tg[n], v.get("clear", 8))
            for h in sp["hidden"]:
                if np.hypot(v["x"] - h["x"], v["z"] - h["z"]) > 100:
                    out[v["id"] + " > HIDDEN " + h["name"]] = a.line_clear(v["x"], v["z"], y, h["x"], h["z"], h["y"], v.get("clear", 8))
        return out

    a._H, a._WEST, a._TREES = TODAY.astype(np.float32), None, TREES
    before = run()
    use()
    after = run()
    use(trees=TREES)
    uncut = run()
    new = ("V8", "O13", "O14", "S24", "S25", "S26", "S27")
    print("== Views: the pass, planned ground; [ ] what it is with no tree felled")
    for k, (ok, why) in after.items():
        if k.split(" ")[0] in new:
            print(f"  {'+' if ok != ('HIDDEN' in k) else '-'} {k}{'' if ok else ': ' + why}   [{'open' if uncut[k][0] else uncut[k][1]}]")
    print("== Views: every other line that changes")
    n = 0
    for k in before:
        if k.split(" ")[0] not in new and before[k][0] != after[k][0]:
            n += 1
            print(f"  {k}: {'opens' if after[k][0] else 'CLOSES, ' + after[k][1]}")
    print("" if n else "  none")


# ---- pictures -------------------------------------------------------------------------------------------------------------

def picture(x, z, yaw, eye=1.7, fov=75, W=760, HH=340, up=0, y=None):
    """The bare ground from an eye, with the day's fog: no trees, bridges or buildings."""
    H = NEW
    G = np.gradient(H, C)
    lit = np.clip((G[1] * .55 - G[0] * .45 + .7) / np.sqrt(1 + G[0] ** 2 + G[1] ** 2), .08, 1.2)
    k = ss((np.degrees(np.arctan(np.hypot(*G))) - 34) / 14)[..., None]
    col = (np.array([.36, .40, .22]) * (1 - k) + np.array([.50, .47, .44]) * k) * (.45 + .75 * lit[..., None])
    X, Z = np.meshgrid(XS, ZS)
    for w in WAYS:
        i = (X > -830) & (X < -230) & (Z > -60) & (Z < 290)
        d = along(X[i], Z[i], w["points"])[0]
        c = col[i]
        c[d < w["half"]] = [.52, .42, .30]
        col[i] = c
    col[(H < -2) & (X > P["water"]["from"])] = [.25, .38, .48]
    H, sky = np.where(X > P["water"]["from"], np.maximum(H, -2), H), np.array([.72, .77, .80])
    f = W / 2 / np.tan(np.radians(fov / 2))
    off = np.arctan((np.arange(W) - W / 2) / f)
    img, top, d = np.ones((HH, W, 3)) * sky, np.full(W, HH), 1.5
    y0 = (float(at(x, z)) if y is None else y) + eye
    while d < 900:
        px, pz = np.clip(x + np.sin(np.radians(yaw) + off) * d, -1499, 499), np.clip(z + np.cos(np.radians(yaw) + off) * d, -499, 499)
        r = np.clip((HH * .5 + up - f * (at(px, pz, H) - y0) / (d * np.cos(off))).astype(int), 0, HH)
        q = col[((pz + 500) / C).astype(int), ((px + 1500) / C).astype(int)] * np.exp(-.003 * d) + sky * (1 - np.exp(-.003 * d))
        for j in np.nonzero(r < top)[0]:
            img[r[j]:top[j], j] = q[j]
        top = np.minimum(top, r)
        d += max(.5, d * .006)
    return np.clip(img, 0, 1)


VIEWS = [("The corner (V8), looking at the camp", -330, 37, 92, dict(up=-60)), ("Night camp's edge, looking at the ruins", -668, 163, 180, dict(up=0)),
         ("Stone bridge, looking down the gorge", -598, 108, 85, dict(y=58, up=-70)), ("Cornice before the corner, looking east", -470, 31, 75, dict(up=-60)),
         ("Hairpin, looking at the rapids", -486, 68, 15, dict(up=-90)), ("Where the worker lies, looking up at the gap", -640, 111, 270, dict(up=110)),
         ("Valley side of the rapids", -415, 104, 288, dict(up=20)), ("Night camp, looking up the road to the passage", -690, 171, 262, dict(up=30))]


def draw(out):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.colors import LightSource
    fig, (ax, low) = plt.subplots(2, 1, figsize=(17, 14), gridspec_kw=dict(height_ratios=[3, 1]))
    ax.imshow(LightSource(315, 42).shade(np.clip(NEW, -8, 150), plt.cm.gist_earth, vert_exag=1, blend_mode="soft", vmin=-25, vmax=170), origin="lower", extent=(-1500, 500, -500, 500))
    ax.contour(XS[J], ZS[I], NEW[I, J], [10, 20, 30, 40, 50, 60, 80, 100], colors="k", linewidths=.35, alpha=.6)
    why = felled()
    for w, c in (("view", "red"), ("ground", "orange"), ("way", "magenta")):
        ax.scatter(TREES[why == w, 0], TREES[why == w, 1], s=9, c=c, lw=0, label=f"felled: {w} ({(why == w).sum()})")
    ax.scatter(TREES[why == "", 0], TREES[why == "", 1], s=1.5, c="#0c300c", alpha=.5, lw=0)
    for w in WAYS:
        ax.plot(*np.array(w["points"])[:, :2].T, color="w", lw=2.2 if w["half"] > 2 else 1.2, ls="-" if w["half"] > 2 else ":")
    for m in P["marks"]:
        if "points" in m:
            ax.plot(*zip(*m["points"]), color="#ffd070", lw=5)
        x, z = m["points"][0] if "points" in m else (m["x"], m["z"])
        ax.annotate(m["name"], (x, z), (x + 6, z + 6), fontsize=9, bbox=dict(fc="w", alpha=.85, lw=0, pad=1.5))
    for q in SHELVES:
        ax.add_patch(plt.Rectangle((q["rect"][0] - q["rect"][2] / 2, q["rect"][1] - q["rect"][3] / 2), *q["rect"][2:], fill=False, ec="w"))
        ax.annotate(f"{q['name']}, y {q['y']:g}", (q["rect"][0], q["rect"][1] - 26), fontsize=9, ha="center", bbox=dict(fc="w", alpha=.85, lw=0, pad=1.5))
    ax.annotate("Rapids", (-474, 138), fontsize=9, ha="center", bbox=dict(fc="w", alpha=.85, lw=0, pad=1.5))
    ax.axvline(-500, color="k", ls="--", lw=1)
    ax.set_xlim(-830, 30)
    ax.set_ylim(-90, 290)
    ax.legend(loc="lower left")
    ax.set_title("Mountain pass: planned ground (Tools/World/pass_plan.py). Dashed: where the second terrain starts. Nothing is built.")
    s = 0
    for w in ROAD:
        q = dense(w["points"])
        t = s + np.r_[0, np.cumsum(np.hypot(*np.diff(q[:, :2], axis=0).T))]
        low.fill_between(t, at(q[:, 0], q[:, 1]), -10, color="#b9a58a")
        low.text((t[0] + t[-1]) / 2, 70, w["name"].split(": ")[1], ha="center", fontsize=9)
        s = t[-1] + (47 if w["id"].endswith("west") else 0)
    low.set_ylim(-10, 80)
    low.set_xlabel("metres from the passage to the valley floor (the gap is the stone bridge)")
    plt.tight_layout()
    plt.savefig(out + "/pass-plan.png", dpi=75)
    fig, ax = plt.subplots(len(VIEWS) // 2, 2, figsize=(17, 4 * len(VIEWS) // 2))
    for q, (n, x, z, yaw, kw) in zip(ax.flat, VIEWS):
        q.imshow(picture(x, z, yaw, **kw))
        q.set_title(n, fontsize=11)
        q.axis("off")
    plt.tight_layout()
    plt.savefig(out + "/pass-views.png", dpi=62)


if __name__ == "__main__":
    if "--export" in sys.argv:
        export()
        sys.exit()
    args = [q for q in sys.argv[1:] if q != "--list"]
    only = args[args.index("--only") + 1] if "--only" in args else None
    args = [q for q in args if q not in ("--only", only)]
    parts = dict(road=check_road, trees=check_trees, views=check_views, walk=check_walk)
    if only not in (None, "draw", *parts) or (only == "draw" and not args):
        sys.exit("--only takes road, views, walk, trees or draw; draw needs a folder")
    for name, part in parts.items():
        if only in (None, name):
            part()
    if args and only in (None, "draw"):
        draw(args[0])
