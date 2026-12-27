"""The Halt's ground on a copy of the terrain (spec-area-1-design-the-halt): no Unity needed.

    python Tools/World/halt_plan.py [OUT.png]  # slopes, who can walk where, every check of spatial.json; a plan with two sections
        --ground Temp/valley-after.raw         # the ground without the Halt (Tools/World/Dry Run Area 1 Valley). Needed once the
                                               # Halt is built: the saved terrain already holds it, and shapes don't go on twice
        --compare Temp/hollows-after.raw       # how far Unity's own result (same dry run) is from this script's

Reads the 'hollow' block of docs/World/Areas/area-001/wilds.json and the wild-halt-* features of layout.json. shape() holds the
same formulas as Area1HollowRules.Height: change both together. The walk test goes by surface slope (45 degrees), as the player
does since SlopeSlide.

Hand edits captured on the Halt itself (terrain-sculpt.bin) are already in --ground here, under the shapes; Unity adds them over
the shapes. With such edits --compare shows their height, not a fault in the formulas.
"""
import argparse
import json
import math
import os
import sys
from collections import deque

import numpy as np

import area_views as av

WILDS = os.path.join(av.ROOT, "docs/World/Areas/area-001/wilds.json")
WALK = 45.0
FIRE = (-57, -365)      # Area1Halt.Fire
CELL = av.SIZE / (av.RES - 1)


def ramp(v, a, b):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def line_distance(X, Z, pts, heights=None):
    best, val = np.full(X.shape, np.inf), np.zeros(X.shape)
    for i, ((ax, az), (bx, bz)) in enumerate(zip(pts, pts[1:])):
        dx, dz = bx - ax, bz - az
        t = np.clip(((X - ax) * dx + (Z - az) * dz) / (dx * dx + dz * dz), 0, 1)
        d = np.hypot(X - ax - t * dx, Z - az - t * dz)
        m = d < best
        best = np.where(m, d, best)
        if heights is not None:
            val = np.where(m, heights[i] + (heights[i + 1] - heights[i]) * t, val)
    return best, val


def inside(X, Z, poly):
    hit, j = np.zeros(X.shape, bool), len(poly) - 1
    for i in range(len(poly)):
        (xi, zi), (xj, zj) = poly[i], poly[j]
        with np.errstate(divide="ignore", invalid="ignore"):
            hit ^= ((zi > Z) != (zj > Z)) & (X < (xj - xi) * (Z - zi) / (zj - zi) + xi)
        j = i
    return hit


def outside_distance(X, Z, poly):
    d, _ = line_distance(X, Z, poly + poly[:1])
    return np.where(inside(X, Z, poly), 0.0, d)


def walkway(H, X, Z, p):
    d, y = line_distance(X, Z, p["line"], p["heights"])
    return np.where(d < p["half"] + p["side_run"], y + (H - y) * ramp(d, p["half"], p["half"] + p["side_run"]), H)


def shape(H, X, Z, h, stream, line):
    d = outside_distance(X, Z, h["face"])
    H = np.maximum(H, H + (h["rim"] - H) * (1 - ramp(d, 0, h["face_run"])))
    d = outside_distance(X, Z, h["outline"])
    H = np.where(d < h["back_run"], h["floor"] + (H - h["floor"]) * ramp(d, 0, h["back_run"]), H)
    for p in h["paths"] + [h["apron"]]:
        H = walkway(H, X, Z, p)
    d, bed = line_distance(X, Z, line, stream["bed"])
    half = stream["width"] / 2
    cut = bed + (H - bed) * ramp(d, half, half + stream["bank"])
    reach = 1 - ramp(H - bed, stream["max_cut"], stream["max_cut"] + 1.5)
    return np.where(d < half + stream["bank"], np.minimum(H, H + (cut - H) * reach), H)


def flood(S, start, blocked=None):
    """Cells reached on foot from a start over ground no steeper than WALK."""
    ok = S <= WALK
    if blocked is not None:
        ok &= ~blocked
    seen = np.zeros(S.shape, bool)
    todo = deque([start])
    seen[start] = True
    while todo:
        i, j = todo.popleft()
        for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
            if 0 <= a < S.shape[0] and 0 <= b < S.shape[1] and ok[a, b] and not seen[a, b]:
                seen[a, b] = True
                todo.append((a, b))
    return seen


def main():
    args = argparse.ArgumentParser()
    args.add_argument("out", nargs="?")
    args.add_argument("--ground")
    args.add_argument("--compare")
    args = args.parse_args()
    raw = lambda path: np.fromfile(path, np.float32).reshape(av.RES, av.RES).astype(float)
    av.load()
    if args.ground:
        av._H = raw(args.ground)
    with open(WILDS, encoding="utf-8") as f:
        h = json.load(f)["hollow"]["wild-halt"]
    with open(av.LAYOUT, encoding="utf-8") as f:
        feats = {f["id"]: f for f in json.load(f)["features"]}
    st = h["stream"]
    line, trail = feats["wild-halt-stream"]["points"], feats["wild-halt-trail"]["points"]
    if not len(line) == len(st["bed"]) == len(st["depth"]):
        sys.exit(f"wild-halt-stream has {len(line)} points in layout.json, {len(st['bed'])} bed heights and {len(st['depth'])} depths in wilds.json")
    for p in h["paths"] + [h["apron"]]:
        if len(p["line"]) != len(p["heights"]):
            sys.exit(f"{p.get('id', 'apron')} has {len(p['line'])} points and {len(p['heights'])} heights")
    if not args.ground and abs(float(av.ground(*FIRE)) - h["floor"]) < 0.5:
        sys.exit("The saved terrain already holds the Halt: run Tools/World/Dry Run Area 1 Valley in Unity, then add --ground Temp/valley-after.raw")
    walks = {p["id"]: p["line"] for p in h["paths"]}
    look = (feats["wild-halt-lookout"]["x"], feats["wild-halt-lookout"]["z"])
    # Where one stands to climb: 2 m short of the way's last point, which lies under the leaning rock.
    (px, pz), (qx, qz) = walks["lookout-way"][-2:]
    way_foot = (qx + (px - qx) * 2 / math.dist((px, pz), (qx, qz)), qz + (pz - qz) * 2 / math.dist((px, pz), (qx, qz)))
    door_at = (feats["wild-halt-door"]["x"], feats["wild-halt-door"]["z"])
    i0, i1, j0, j1 = av._idx(-400), av._idx(-205), av._idx(-140), av._idx(40)
    at = lambda n: n * CELL - av.SIZE / 2
    X, Z = np.meshgrid(at(np.arange(j0, j1 + 1)), at(np.arange(i0, i1 + 1)))
    old = av._H.copy()
    av._H[i0:i1 + 1, j0:j1 + 1] = shape(av._H[i0:i1 + 1, j0:j1 + 1], X, Z, h, st, line)
    new = av._H
    if args.compare:
        off = np.abs(raw(args.compare) - new)
        k = np.unravel_index(off.argmax(), off.shape)
        print(f"Unity's ground against this script's: at most {off.max():.6f} m apart, at x {at(k[1]):.0f}, z {at(k[0]):.0f}")
    gz, gx = np.gradient(new, CELL)
    av._SLOPE = np.degrees(np.arctan(np.hypot(gx, gz)))
    S = av._SLOPE[i0:i1 + 1, j0:j1 + 1]
    # Trees that would go: on the face, the plateau, the walks, the stream and the stone piles' lane.
    tx, tz = av._TREES[:, 0], av._TREES[:, 1]
    gone = outside_distance(tx, tz, h["face"]) < 2
    gone |= outside_distance(tx, tz, h["outline"]) < 4
    for p in h["paths"] + [h["apron"]]:
        gone |= line_distance(tx, tz, p["line"])[0] < p["half"] + 2
    n_face = gone.sum()
    s = line_distance(tx, tz, line)[0] < st["width"] / 2 + st["bank"] + st["tree_free"]
    lane = np.zeros(tx.shape, bool)
    for c in h["lanes"]:
        lane |= line_distance(tx, tz, feats[c["line_of"]]["points"] if "line_of" in c else c["line"])[0] < c["half"]
    print(f"trees gone: site {n_face}, stream {(s & ~gone).sum()}, lanes {(lane & ~s & ~gone).sum()}")
    av._TREES = av._TREES[~(gone | s | lane)]
    print(f"ground moved: up to +{(new - old).max():.1f} / {(new - old).min():.1f} m")
    for p in [h["apron"]] + h["paths"]:
        L = np.cumsum([0] + [math.dist(a, b) for a, b in zip(p["line"], p["line"][1:])])
        n = max(2, int(L[-1] / 0.5))
        t = np.linspace(0, L[-1], n)
        px, pz = np.interp(t, L, [q[0] for q in p["line"]]), np.interp(t, L, [q[1] for q in p["line"]])
        print(f"  {p.get('id', 'apron')}: {L[-1]:.1f} m, {p['heights'][0]:g} -> {p['heights'][-1]:g}, surface slope along it up to {max(av.slope(*q) for q in zip(px, pz)):.0f}")
    cell = lambda x, z: (int(av._idx(z)) - i0, int(av._idx(x)) - j0)
    fire, foot, top = FIRE, way_foot, look
    # The door's wall: across the steps, 2 m either side, as Area1Halt.BuildDoor turns it.
    a, b = min(zip(walks["steps"], walks["steps"][1:]), key=lambda s: line_distance(np.array(door_at[0]), np.array(door_at[1]), s)[0])
    ux, uz = (b[0] - a[0]) / math.dist(a, b), (b[1] - a[1]) / math.dist(a, b)
    door = line_distance(X, Z, [[door_at[0] - uz * 2, door_at[1] + ux * 2], [door_at[0] + uz * 2, door_at[1] - ux * 2]])[0] < 1.6
    openly, shut = flood(S, cell(-20, -222)), flood(S, cell(-20, -222), door)
    print("walk from the glade: plateau", openly[cell(*fire)], "and the ladder's foot", openly[cell(*foot)], "| with the door shut: plateau", shut[cell(*fire)],
          "| foot of the ladder", shut[cell(*foot)], "| lookout", shut[cell(*top)], "| pool", shut[cell(-42.5, -352)])
    high = shut & (new[i0:i1 + 1, j0:j1 + 1] > 15) & (X > -112) & (X < -10)
    k = np.unravel_index(np.where(shut & (X > -112) & (X < -10), new[i0:i1 + 1, j0:j1 + 1], -99).argmax(), X.shape)
    print(f"  highest ground reached with the door shut, the ridge in front included: y {new[i0:i1+1, j0:j1+1][k]:.1f} at ({X[k]:.0f}, {Z[k]:.0f}), {high.sum()} cells over y 15")
    area = (np.abs(new[i0:i1 + 1, j0:j1 + 1] - h["floor"]) < 0.5) & (S < 15) & inside(X, Z, h["outline"])
    print(f"level plateau: {area.sum() * CELL * CELL:.0f} m2")
    print("vistas and overlooks that see the lookout:", ", ".join(
        v["name"] for v in av._spatial()["vistas"] + av._spatial()["overlooks"]
        if v["id"] != "V7" and v["status"] != "rejected" and av.line_clear(v["x"], v["z"], float(v["y"]) if "y" in v else float(av.ground(v["x"], v["z"])) + v["eye"], *top, 49.5, v.get("clear", 8))[0]))
    print("stone piles, one from the next (knee high, standing eye):", [(round(math.dist(a, b)), av.line_clear(*a, float(av.ground(*a)) + 1.6, *b, float(av.ground(*b)) + 0.5, 1)[0]) for a, b in zip(trail, trail[1:])])
    trees, av._TREES = av._TREES, av._TREES[:0]
    bare = [(v["id"], p["name"]) for v in av._spatial()["vistas"] + av._spatial()["overlooks"] for p in av._spatial()["hidden"]
            if v["id"] != "V7" and v["status"] != "rejected"
            and av.line_clear(v["x"], v["z"], float(v["y"]) if "y" in v else float(av.ground(v["x"], v["z"])) + v["eye"], p["x"], p["z"], p["y"])[0]]
    print("hidden points seen if every tree were gone (the rim alone hides them):", bare or "none")
    av._TREES = trees
    if args.out:
        draw(args.out, X, Z, old, new, i0, i1, j0, j1, h, line, trail, look)
    av.cmd_check()


def draw(out, X, Z, old, new, i0, i1, j0, j1, h, line, trail, look):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.colors import LightSource
    fig, ax = plt.subplots(2, 2, figsize=(18, 15), gridspec_kw={"width_ratios": [1.25, 1]})
    H = new[i0:i1 + 1, j0:j1 + 1]
    ext = [X.min(), X.max(), Z.min(), Z.max()]
    shade = LightSource(315, 40).shade(np.clip(H, 0, 100), cmap=plt.cm.gist_earth, blend_mode="soft", vmin=-30, vmax=110)
    T = av._TREES
    for a, (x0, x1, z0, z1), big in ((ax[0, 0], (-130, 20, -392, -210), False), (ax[1, 0], (-116, -18, -388, -330), True)):
        a.imshow(shade, extent=ext, origin="lower")
        m = (T[:, 0] > x0) & (T[:, 0] < x1) & (T[:, 1] > z0) & (T[:, 1] < z1)
        a.scatter(T[m, 0], T[m, 1], s=60 if big else 14, c="#1f4d2b", alpha=.75)
        a.plot(*zip(*line), c="#2f8fe0", lw=5 if big else 3)
        a.plot(*zip(*trail), "s:", c="#e03c2d", ms=8)
        for p in h["paths"]:
            if p["id"] not in ("pool", "lookout"):
                a.plot(*zip(*p["line"]), "k--", lw=2)
        a.plot(*FIRE, "o", c="orangered", mec="k", ms=12)
        a.plot(*look, "*", c="gold", mec="k", ms=20)
        a.contour(X, Z, H, levels=[8, 12, 16, 22.5, 30, 46, 70], colors="k", linewidths=.5, alpha=.6)
        a.set_xlim(x0, x1), a.set_ylim(z0, z1), a.set_aspect("equal")
    tag = lambda a, x, z, w, tx, tz: a.annotate(w, (x, z), (tx, tz), fontsize=11, arrowprops=dict(arrowstyle="-"), bbox=dict(fc="w", ec="none", alpha=.85))
    tag(ax[0, 0], -20, -222, "Dark glade", -5, -216)
    tag(ax[0, 0], *trail[1], "Stone piles", -60, -236)
    tag(ax[0, 0], *trail[-1], "Stream sinks, mark 5", -126, -270)
    tag(ax[0, 0], -50, -368, "The Halt", -20, -340)
    tag(ax[1, 0], -46.5, -354, "Barred door", -40, -340)
    tag(ax[1, 0], -42.5, -352, "Pool, y 12", -30, -345)
    tag(ax[1, 0], -58, -357, "Steps", -68, -342)
    tag(ax[1, 0], -50, -368, "Plateau, y 22", -46, -371)
    tag(ax[1, 0], *FIRE, "Fire, in the lee of the rim", -64, -384)
    tag(ax[1, 0], *look, "Lookout, y 48", -112, -377)
    tag(ax[1, 0], -104, -360, "11.5 m ladder", -108, -346)
    tag(ax[1, 0], -56, -379.5, "Old way, under the rockfall", -38, -385)
    ax[0, 0].set_title("The Halt's ground, as planned (trees: today's, less those that go)")
    ax[1, 0].set_title("The site")
    for a, x in ((ax[0, 1], FIRE[0]), (ax[1, 1], -42.5)):
        z = np.arange(-325, -395, -0.5)
        a.plot(-z, [old[av._idx(v), av._idx(x)] for v in z], "--", c="grey", label="today")
        a.plot(-z, [new[av._idx(v), av._idx(x)] for v in z], "k", lw=2.5, label="planned")
        a.set_ylim(0, 105), a.grid(alpha=.3), a.legend(), a.set_title(f"Section north to south at x {x}" + (" (fire)" if x == FIRE[0] else " (pool and fall)"))
        a.set_xlabel("-z (m)"), a.set_ylabel("y (m)")
    ax[0, 1].plot(-FIRE[1], 23.5, "o", c="orangered", mec="k", ms=12)
    plt.tight_layout()
    plt.savefig(out, dpi=75)
    print("wrote", out)


if __name__ == "__main__":
    main()
