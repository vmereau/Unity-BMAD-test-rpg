"""The north arm's plan (docs/World/Areas/area-001/north-arm.json): lays it over the committed terrain, checks it, draws it.

    python Tools/World/north_arm_plan.py check          # heights, ways, closed places, trees, what is seen
    python Tools/World/north_arm_plan.py views          # area_views.py check, on the planned ground
    python Tools/World/north_arm_plan.py map OUT.png

check ends with an error when one of its answers is wrong. The shapes go into the valley's ground with the mountain crests: pass_plan.py calls cut() and writes mountain-crests.bin.gz. On ground where
the arm already stands, laying it again changes next to nothing. Changes nothing in Unity itself. Ways are tested on the 1 m height grid (up: 45 degrees at most; down: anything), without rocks or
jumps: a climb that must fail still has to be proved with the player's own body (Editor/World/CLAUDE.md, Climbability).
"""
import json
import math
import os
import sys
from collections import deque

import numpy as np

import area_views as av
import mountains as mt

HERE = os.path.join(av.ROOT, "docs/World/Areas/area-001")
FILE = os.path.join(HERE, "north-arm.json")
with open(FILE, encoding="utf-8") as f:
    P = json.load(f)
STEP = av.SIZE / (av.RES - 1)
WATER = P["water"]
# The window the shapes work in, as grid indices.
X0, X1, Z0, Z1 = (av._idx(v) for v in (-260, 60, 70, 500))


def along(X, Z, pts):
    """Distance to a line, and its values (columns from the third on) at the nearest point."""
    pts = np.array(pts, float)
    best, val = np.full(X.shape, 1e9), np.zeros(X.shape + (pts.shape[1] - 2,))
    for p, q in zip(pts, pts[1:]):
        v = q[:2] - p[:2]
        t = np.clip(((X - p[0]) * v[0] + (Z - p[1]) * v[1]) / (v @ v), 0, 1)
        d = np.hypot(X - p[0] - t * v[0], Z - p[1] - t * v[1])
        m = d < best
        best = np.where(m, d, best)
        val = np.where(m[..., None], p[2:] + t[..., None] * (q - p)[2:], val)
    return best, val


def shape(H, X, Z):
    arm, slide, land = P["arm"], P["slide"], P["landings"]
    d, v = along(X, Z, arm["points"])
    out = np.maximum(d - v[..., 0], 0)
    # The sides wander: a metre or so over the valley's banks, up to several in the mountain.
    wild = .22 + .78 * mt.ss((Z - 372) / 40)
    out = np.maximum(out + sum(a * mt.noise(X, Z, g, s) for g, a, s in arm["rough"]) * wild * mt.ss((out - 3) / 12), 0)
    H = np.minimum(H, arm["bed"] + out * v[..., 1] + np.maximum(out - arm["steepen"][0], 0) * arm["steepen"][1])
    brook = P["brook"]
    d, v = along(X, Z, brook["points"])
    out = np.maximum(d - brook["half"], 0) * brook["side"]
    H = np.where(d < 6, np.clip(H, v[..., 0] - out, v[..., 0] + out), H)
    for a, b in land["lines"]:
        a, b = np.array(a, float), np.array(b, float)
        u = (b - a) / np.hypot(*(b - a))
        s = (X - a[0]) * u[0] + (Z - a[1]) * u[1]
        off = np.abs((X - a[0]) * u[1] - (Z - a[1]) * u[0])
        way = land["start"] + np.maximum(s, 0) * land["slope"] + np.maximum(off - land["half"], 0) * land["side"]
        way += (np.maximum(off - 14, 0) + np.maximum(s - np.hypot(*(b - a)) - 6, 0)) * 4       # a ramp, not a valley as far as the mountains
        H = np.where(s > -6, np.minimum(H, way), H)
    d, v = along(X, Z, slide["crest"])
    H = np.maximum(H, v[..., 0] - np.maximum(d - slide["half"], 0) * slide["steep"])
    b = slide["bench"]
    d, v = along(X, Z, b["points"])
    out = np.maximum(d - b["half"], 0)
    # Its side towards the crest falls gently enough to walk back up: between it and the slide's face lies a trough.
    fall = b["fall"][0] + (b["fall"][1] - b["fall"][0]) * mt.ss((Z - 368) / 4)
    return np.clip(H, v[..., 0] - out * fall, v[..., 0] + out * 2.0 + np.maximum(out - 14, 0) * 3)


def cut(H, X, Z):
    """Shapes the arm into the valley's whole ground, in place."""
    box = np.s_[Z0:Z1, X0:X1]
    H[box] = shape(H[box].astype(float), X[box], Z[box])


def lay():
    """(ground before, ground after), the whole valley. area_views then reads the new ground, without the trees that go."""
    av.load()
    old = np.array(av._H, float)
    g = np.linspace(-av.SIZE / 2, av.SIZE / 2, av.RES)
    X, Z = np.meshgrid(g[X0:X1], g[Z0:Z1])
    new = old.copy()
    new[Z0:Z1, X0:X1] = shape(old[Z0:Z1, X0:X1], X, Z)
    t = av._TREES
    gone = np.abs(new - old)[av._idx(t[:, 1]), av._idx(t[:, 0])] > 0.3
    av._H, av._TREES = new.astype(av._H.dtype), t[~gone]
    return old, new, t[gone]


def too_steep(H):
    """Cells no walker stands on: steeper than 45 degrees in any direction, the way they slide and the NavMesh stops."""
    gz, gx = np.gradient(H.astype(float), STEP)
    return np.hypot(gx, gz) > 1.0


def flood(H, start, swim, closed=None):
    """Cells reached on foot from start (x, z): up 45 degrees at most, down anything. swim: water may be crossed. It looks along
    the way only, so it reaches more than a walker does: for a way that must work, close too_steep."""
    n, m = H.shape
    seen = np.zeros(H.shape, bool)
    s = (av._idx(start[1]) - Z0, av._idx(start[0]) - X0)
    seen[s] = True
    todo = deque([s])
    wet = H < WATER - 1.0
    S = np.where(wet, WATER - 1.0, H)          # a swimmer's feet: the bed does not matter
    while todo:
        i, j = todo.popleft()
        for di, dj, l in ((1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.414), (1, -1, 1.414), (-1, 1, 1.414), (-1, -1, 1.414)):
            u, w = i + di, j + dj
            if not (0 <= u < n and 0 <= w < m) or seen[u, w] or (wet[u, w] and not swim) or (closed is not None and closed[u, w]):
                continue
            if S[u, w] - S[i, j] <= l * STEP:
                seen[u, w] = True
                todo.append((u, w))
    return seen


def at(grid, x, z, r=2):
    i, j = av._idx(z) - Z0, av._idx(x) - X0
    return bool(grid[i - r:i + r + 1, j - r:j + r + 1].any())


def check():
    old, new, gone = lay()
    cut = (old - new) * STEP * STEP
    pts = P["arm"]["points"]
    length = sum(math.dist(a[:2], b[:2]) for a, b in zip(pts, pts[1:]))
    k = av._idx(365)
    print(f"arm {length:.0f} m; dug {cut[cut > 0].sum() / 1e6:.2f} Mm3, of it {cut[:k][cut[:k] > 0].sum() / 1e6:.2f} south of z 365; filled {-cut[cut < 0].sum() / 1e6:.3f}; {len(gone)} trees go")
    b = P["bridge"]
    (ax, az), (bx, bz) = b["from"], b["to"]
    t = np.linspace(0, 1, 60)
    prof = av.ground(ax + (bx - ax) * t, az + (bz - az) * t)
    span = math.dist(b["from"], b["to"])
    open_ = span * float((prof < b["y"] - b["thick"]).mean())
    print(f"bridge: trunk {span:.1f} m, free span {open_:.1f} m, ends on y {prof[0]:.1f} and {prof[-1]:.1f} for a top at {b['y']}; {b['y'] - b['thick'] - WATER:.1f} m over the water")
    W = new[Z0:Z1, X0:X1]
    camp, west = (20, 226), (-120, 249)
    steep = too_steep(W)
    dry, wet = flood(W, camp, False, steep), flood(W, camp, True)
    print("dry, hunting camp -> west side, by the rubble:", "reached" if at(dry, *west) else "NOT REACHED")
    bench = np.zeros(W.shape, bool)
    g = np.linspace(-av.SIZE / 2, av.SIZE / 2, av.RES)
    X, Z = np.meshgrid(g[X0:X1], g[Z0:Z1])
    d, _ = along(X, Z, [p[:2] + [0] for p in P["slide"]["bench"]["points"][5:-1]])
    print("same with the bench blocked:", "STILL REACHED" if at(flood(W, camp, False, steep | (d < 5)), *west) else "cut off")
    gorge = [(-154, 412), (-148, 430), (-152, 466)]
    print("gorge behind the slide, swimming and dropping allowed:", "REACHED" if any(at(wet, *p) for p in gorge) else "closed")
    dc, _ = along(X, Z, [p[:2] + [0] for p in P["slide"]["crest"]])
    print("the slide's crest:", "REACHED" if (wet & (dc < 2)).any() else "closed")
    back = [at(flood(W, (x, 380), False, steep), -150, 370) for x in (-160, -155, -150, -146)]
    print("out of the trough between the rough way and the crest, on foot:", "yes" if all(back) else "NO")
    arm, _ = along(X, Z, [p[:2] + [0] for p in pts])
    side = (Z > 120) & (Z < 335)
    print("out of the water to the east:", "yes" if at(flood(W, (-66, 200), True), *camp) else "NO", "; to the west:", "yes" if at(flood(W, (-66, 200), True), *west) else "NO")
    inner = flood(W, (-66, 200), True, ~side)
    print("the same without leaving the arm by the river: east", "yes" if at(inner, *camp) else "NO", "; west", "yes" if at(inner, *west) else "NO")
    land = float(np.median(W[(arm > 24) & (arm < 34) & (Z > 150) & (Z < 220)]))
    wrong = [what for what, good in (
        ("the west side is reached dry", at(dry, *west)), ("only by the rubble", not at(flood(W, camp, False, steep | (d < 5)), *west)), ("the gorge is closed", not any(at(wet, *p) for p in gorge)),
        ("the crest is closed", not (wet & (dc < 2)).any()), ("the trough leads back", all(back)), ("out of the water on both sides", at(inner, *camp) and at(inner, *west))) if not good]
    print(f"banks: about {land - WATER:.0f} m over the water")
    scar = P["slide"]["scar"]
    spots = {"docks": (1, 66), "square": (1.5, 25), "arrival gate": (-38, 36), "hunting camp": (32, 222), "log bridge": (-73, 246.2, b["y"] + 1.7),
             "south landing": (-50, 129), "arrival road -300": (-300, 90), "arrival road -230": (-230, 90), "arrival road -100": (-100, 70), "V1 ruins lip": (106, 136),
             "V3 fort tower": (.8, -31, 26.5), "V4 watchtower": (-334, 218, 52.6), "V8 corner": (-330, 37, 50.6)}
    wall = [(x, z) for (cx, cz) in scar["at"] for x in range(cx - scar["half"], cx + scar["half"] + 1, 6) for z in range(cz - 24, cz + 25, 6)
            if scar["y"][0] <= av.ground(x, z) <= scar["y"][1]]
    c = P["slide"]["crest"][2]
    for n, s in spots.items():
        y = s[2] if len(s) > 2 else float(av.ground(*s)) + 1.7
        seen = sum(av.line_clear(s[0], s[1], y, x, z, float(av.ground(x, z)) + 1)[0] for x, z in wall)
        gap, rub = (av.line_clear(s[0], s[1], y, *q)[0] for q in ((-150, 430, 150), (c[0], c[1], c[2] + .5)))
        print(f"  {n:18s} scar {100 * seen / len(wall):3.0f} %  gap {'seen' if gap else '-':5s} rubble {'seen' if rub else '-':5s} {math.dist(s[:2], (-150, 370)):4.0f} m")
    if wrong:
        sys.exit("WRONG: " + "; ".join(wrong))


def draw(out):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.colors import LightSource
    old, new, gone = lay()
    with open(os.path.join(HERE, "layout.json"), encoding="utf-8") as f:
        feats = {f["id"]: f for f in json.load(f)["features"]}
    lim = av.SIZE / 2
    fig, axes = plt.subplots(1, 2, figsize=(21, 13), gridspec_kw={"width_ratios": [1.18, 1]})
    for ax, box in zip(axes, ((-500, 440, -130, 500), (-215, 65, 70, 470))):
        rgb = LightSource(315, 40).shade(np.clip(new, -7, 150), cmap=plt.cm.gist_earth, blend_mode="soft", vmin=-60, vmax=170)
        ax.imshow(rgb, origin="lower", extent=[-lim, lim, -lim, lim])
        ax.imshow(np.where(new < WATER, 1.0, np.nan), origin="lower", extent=[-lim, lim, -lim, lim], cmap="Blues", vmin=0, vmax=1.5, alpha=.75)
        t = av._TREES
        ax.scatter(t[:, 0], t[:, 1], s=2, c="#1d4d1d", alpha=.4, lw=0)
        for i, f in feats.items():
            p = np.array(f.get("points") or [[0, 0]], float)
            if f["kind"] == "road" and "stream" not in i and len(p) > 1:
                ax.plot(p[:, 0], p[:, 1], color="#7a4a1c", lw=1.3)
            if f["kind"] == "fence":
                ax.plot(p[:, 0], p[:, 1], color="k", lw=1)
        s, b = P["slide"], P["bridge"]
        c, w = np.array([p[:2] for p in s["crest"]]), np.array([p[:2] for p in s["bench"]["points"]])
        ax.plot(c[:, 0], c[:, 1], color="#c8321e", lw=9, alpha=.6, solid_capstyle="round")
        ax.plot(w[:, 0], w[:, 1], color="yellow", lw=2.2)
        ax.plot(*zip(b["from"], b["to"]), color="yellow", lw=4)
        for l in P["landings"]["lines"]:
            ax.plot(*zip(*l), color="#ffd9a0", lw=4)
        ax.set_xlim(box[0], box[1]); ax.set_ylim(box[2], box[3]); ax.set_xlabel("x"); ax.set_ylabel("z"); ax.grid(alpha=.25)

    def label(ax, text, xy, to, **k):
        ax.annotate(text, xy, to, fontsize=k.pop("size", 12), ha="center", va="center", bbox=dict(fc="white", alpha=.9, lw=0, pad=2.5),
                    arrowprops=dict(arrowstyle="-", color="k", lw=1))
    a, c = axes
    flow = dict(arrowstyle="-|>", color="#0a3cff", lw=3, mutation_scale=24)
    for p, q in (((-480, 134), (-380, 129)), ((345, 71), (250, 65)), ((-10, 82), (-52, 93)), ((-66, 150), (-66, 215))):
        a.annotate("", q, p, arrowprops=flow)
    label(a, "In: the pass stream\n(rapids replace the old landslide)", (-470, 132), (-385, 60))
    label(a, "In: east waterfall", (395, 74), (360, 130))
    label(a, "Docks", (5, 70), (-60, 25)); label(a, "Wilderness bridge", (36, 70), (110, 15)); label(a, "Hunting camp", (32, 222), (95, 235))
    label(a, "Out: gap in the wall", (-155, 420), (-20, 455)); label(a, "New landslide", (-160, 394), (-290, 420)); label(a, "Corner on the pass road", (-330, 37), (-330, -25))
    a.plot([-330, -150], [37, 430], "--", color="purple", lw=1.4)
    a.set_title("The water's new way: two rivers in, one out", fontsize=14)
    label(c, "Gap: two bends, the\nwater's end is never seen", (-152, 440), (-60, 445)); label(c, "Landslide", (-165, 395), (-195, 412)); label(c, "Rough way over the rubble", (-140, 369), (-45, 385))
    label(c, "Log bridge\nin the narrows", (-73, 246), (-25, 268)); label(c, "Split beech", (-120, 262), (-175, 262)); label(c, "Hunting camp", (32, 222), (30, 200))
    label(c, "Landings", (-84, 297), (-45, 312)); label(c, "Landings", (-46, 128), (-15, 150)); label(c, "Hunter's fire", (-24, 109), (25, 120)); label(c, "Hunters' path", (-200, 236), (-188, 212))
    for n in ("Snare_Empty_1", "Snare_Empty_2"):
        c.plot(*P["moves"][n], "o", color="magenta", mec="k", ms=8)
    label(c, "Two snares moved", (-103, 249), (-150, 228))
    c.set_title(f"The north arm ({len(gone)} trees go)" if len(gone) else "The north arm", fontsize=14)
    plt.tight_layout(); plt.savefig(out, dpi=75); print("wrote", out)


if __name__ == "__main__":
    if sys.argv[1:2] == ["map"]:
        draw(sys.argv[2])
    elif sys.argv[1:2] == ["views"]:
        lay()
        av.cmd_check()
    else:
        check()
