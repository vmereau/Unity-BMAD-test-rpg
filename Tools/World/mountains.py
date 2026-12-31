"""Area 1: the mountains round the valley and the pass, from docs/World/Areas/area-001/mountains.json. A library: pass_plan.py builds
with it. Run alone it draws previews and writes nothing else:

    python Tools/World/mountains.py OUTDIR
"""
import json
import os
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FILE = ROOT + "/docs/World/Areas/area-001/mountains.json"
M = json.load(open(FILE, encoding="utf-8"))
for _k, _need in dict(peaks=("west", "valley"), west=("low", "near", "rise", "high", "far", "ridges", "warp"), strata=("step", "share", "seed", "dip"),
                      valley=("foot", "clear", "keep", "lift", "ridges", "warp", "relief", "buttress"), ring=("sectors", "rings", "out", "tops", "ridges", "warp")).items():
    for _n in _need:
        if _n not in M.get(_k, {}):
            sys.exit(f"mountains.json: {_k} has no '{_n}'; nothing written")


def ss(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def strips(work, *grids, rows=64):
    """work(*grids) worked out in strips of rows on several cores: the same numbers, a few times faster."""
    n = len(grids[0])
    with ThreadPoolExecutor(6) as pool:
        return np.concatenate(list(pool.map(lambda i: work(*(g[i:i + rows] for g in grids)), range(0, n, rows))))


def noise(X, Z, spacing, seed):
    """valley_plan.noise, on any grid: about -1 to 1."""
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


def ridged(X, Z, k):
    """Sharp crests with gullies between them, in metres: 0 in the lowest gully. Small ridges only stand on the large ones."""
    g, a, s = k["warp"]
    u, w = X + a * noise(X, Z, g, s), Z + a * noise(X, Z, g, s + 50)
    total, hold = 0, 1
    for spacing, height, seed in k["ridges"]:
        r = np.clip(1 - np.abs(noise(u, w, spacing / 2, seed)) * 1.15, 0, 1) ** k.get("sharp", 1.7)
        total = total + height * r * hold
        hold = np.clip(hold * (.25 + 1.1 * r), 0, 1)
    return total


def peaks(X, Z, rows, seed=351):
    """The highest of the named peaks at each spot: a leaning pyramid whose flanks break into spurs."""
    top = np.full(np.shape(X), -1e9)
    for n, (x, z, y, r, sharp) in enumerate(rows):
        dx, dz = X - x, Z - z
        d = np.hypot(dx, dz) + 1e-6
        turn = np.arctan2(dz, dx)
        spur = .24 * np.sin(3 * turn + n * 1.7) + .17 * np.sin(5 * turn + n * 2.9 + d / r * 1.5)
        t = d / r * (1 + spur * ss(d / (r * .3))) + (.16 * noise(X, Z, r * .16, seed + n) + .07 * noise(X, Z, r * .06, seed + n)) * np.minimum(d / r * 2.6, 1)      # never under 0, or the top is a table
        top = np.maximum(top, y - (y - 40) * np.maximum(t, 0) ** (1 / sharp))
    return top


def strata(H, X, Z, share=1):
    """Benches: steep steps with narrow ledges between them, in patches, tilted and broken so that no two run on as rings."""
    k = M["strata"]
    q = H + X * k["dip"][0] + Z * k["dip"][1] + 15 * noise(X, Z, 60, k["seed"]) + 5 * noise(X, Z, 17, k["seed"] + 1)
    patch = ss((noise(X, Z, 38, k["seed"] + 2) + .25) / .7)
    for n, s in enumerate((k["step"], k["step"] * .37)):
        f = q / s + .37 * n
        f = f - np.floor(f)
        H = H + (ss((f - .28) / .44) - f) * s * k["share"] * share * (patch if n == 0 else .35 + .65 * patch)
    return H


def west(X, Z, off):
    """The high ground west of the valley; off: metres to the nearest thing of the pass."""
    k = M["west"]
    far = ss((off - k["near"]) / k["far"])
    H = np.minimum(k["low"] + np.maximum(off - k["near"], 0) * k["rise"], k["high"]) + ridged(X, Z, k) * (.2 + .8 * far)
    top = peaks(X, Z, M["peaks"]["west"])
    lift = np.maximum(top + (ridged(X, Z, k) - 45) * .85 - H, 0) * ss((off - k["near"]) / 70)
    H = H + lift
    return strata(H, X, Z, ss((off - 20) / 40) * (1 - .8 * ss((H - 150) / 70)))       # high up the benches would draw rings of snow


def crests(H, X, Z, walked, dist):
    """The valley with new walls. walked: where a body can get to; dist: metres from it."""
    k = M["valley"]
    still = ss((dist - k["clear"][0]) / k["clear"][1])
    for x, z, r in k["keep"]:
        still = still * ss((np.hypot(X - x, Z - z) - r) / 40)
    # The smooth faces bend first: the ground is read a few metres aside.
    face = still * ss((H - 20) / 26)

    def rise(H0, X, Z, still, face):
        move = [sum(a * noise(X + .3 * H0, Z - .2 * H0, g, s + n) for g, a, s in k["relief"]) * face for n in (0, 50)]
        B = sample(H, whole[0], whole[1], X + move[0], Z + move[1])
        up = still * ss((B - k["foot"][0]) / k["foot"][1])
        r = ridged(X, Z, k)
        N = B + up * (k["lift"] + r - 26)
        N = N + np.maximum(peaks(X, Z, M["peaks"]["valley"], 371) + r * .3 - N, 0) * up
        # The lower face breaks into buttresses and benches too, or it stays a smooth curtain under a rough crest.
        N = N + still * ss((B - 24) / 22) * (1 - up) * k["buttress"] * (noise(X + .4 * B, Z - .3 * B, 17, 341) + .5 * noise(X, Z, 7, 342))
        return strata(N, X, Z, still * ss((B - 26) / 30))

    whole = X, Z
    return np.where(still > 0, strips(rise, H, X, Z, still, face), H)


def sample(H, X, Z, x, z):
    c = X[0, 1] - X[0, 0]
    j, i = np.clip((x - X[0, 0]) / c, 0, H.shape[1] - 1.001), np.clip((z - Z[0, 0]) / c, 0, H.shape[0] - 1.001)
    a, b = i.astype(int), j.astype(int)
    v, u = i - a, j - b
    return (H[a, b] * (1 - u) + H[a, b + 1] * u) * (1 - v) + (H[a + 1, b] * (1 - u) + H[a + 1, b + 1] * u) * v


def spread(mask, cell, most):
    """Metres from the nearest marked cell, up to most (chamfer, good to a few percent)."""
    d = np.where(mask, 0, most).astype(float)
    for _ in range(int(most / cell) + 1):
        p = np.pad(d, 1, mode="edge")
        n = np.minimum.reduce([p[:-2, 1:-1] + cell, p[2:, 1:-1] + cell, p[1:-1, :-2] + cell, p[1:-1, 2:] + cell,
                               p[:-2, :-2] + cell * 1.414, p[:-2, 2:] + cell * 1.414, p[2:, :-2] + cell * 1.414, p[2:, 2:] + cell * 1.414])
        n = np.minimum(d, n)
        if np.array_equal(n, d):
            break
        d = n
    return d


def ring(edge):
    """The far peaks' vertices (rings, sectors, xyz). edge(x, z): height of the terrains at their rim."""
    k = M["ring"]
    a = np.linspace(0, 2 * np.pi, k["sectors"], endpoint=False)
    # The terrains' rectangle, walked round by angle from its middle.
    c, s = np.cos(a), np.sin(a)
    r0 = np.minimum(1000 / np.maximum(np.abs(c), 1e-9), 500 / np.maximum(np.abs(s), 1e-9))
    out = []
    for i in range(k["rings"]):
        t = i / (k["rings"] - 1)
        r = r0 - 6 + (t ** 1.7) * k["out"]
        x, z = -500 + r * c, r * s
        past = np.maximum(r - r0, 0)
        low, high = k["tops"]
        H = low * .35 + ridged(x, z, k) + (high - low) * .55 * ss(past / 1500) * (.6 + .4 * noise(x, z, 700, 361)) - 260 * ss((past - 2300) / 1100)
        rim = edge(np.clip(x, -1499, 499), np.clip(z, -499, 499))
        H = rim - 5 + (H - rim + 5) * ss(past / 420)
        out.append(np.stack([x, H, z], 1))
    return np.array(out, np.float32)
