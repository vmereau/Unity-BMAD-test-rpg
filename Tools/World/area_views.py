"""Area 1 spatial checks: heights, lines of sight, best viewpoints and a relief map, read from the
committed terrain asset (no Unity needed).

Usage (from the repo root; needs `pip install UnityPy numpy matplotlib`):
    python3 Tools/World/area_views.py check              # every landmark, vista and sightline of spatial.json
    python3 Tools/World/area_views.py eye X Z [EYE] [CLEAR]   # what one spot sees (EYE m above ground)
    python3 Tools/World/area_views.py scan X0 X1 Z0 Z1 [EYE]  # best viewpoints in a box (8 m grid)
    python3 Tools/World/area_views.py --plan FILE check  # any command, with the trees FILE's wood regions would plant (FILE: wilds.json or a draft)
                                                         # (wood_plan.py: right numbers, not the same single trees)
    python3 Tools/World/area_views.py --pass check       # any command, on the ground pass.json plans, the pass's own terrain included
    python3 Tools/World/area_views.py map OUT.png [X0 X1 Z0 Z1]  # relief map with features, vistas, sightlines

Model and limits (read before trusting a result):
- Ground = StartingTownTerrain.asset heightmap (1025^2, 1000 m, origin (-500, -30, -500), height 600).
  Terrain holes (cellar, basement) are ignored. West of x -500 lies the mountain pass's terrain: only --pass knows it so far.
- Trees = the terrain's tree instances, each as tall as its model (tree_sizes.json, measured in Unity) times
  its height scale. A tree hides a line that passes within TREE_R m of its trunk, below its top: a crown's
  thin outer part is not counted, so a line marked clear can still brush leaves. A model missing from
  tree_sizes.json counts TREE_H m and is named in a warning. Trees within CLEAR m of the viewer are ignored
  (the clearing a vista would have).
- Palisades, buildings, rocks and props are NOT modelled: a line marked visible can still be blocked
  in the scene. Confirm every vista with a camera capture from its eye in Unity.
- Fog: day density 0.003 (exponential): contrast left = exp(-0.003 * d): 66 % at 140 m, 40 % at 300 m,
  22 % at 500 m. Night 0.006 halves those distances; lights still read.
"""
import json
import math
import os
import sys

import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TERRAIN = os.path.join(ROOT, "Assets/_Game/Art/Terrain/StartingTownTerrain.asset")
SPATIAL = os.path.join(ROOT, "docs/World/Areas/area-001/spatial.json")
LAYOUT = os.path.join(ROOT, "docs/World/Areas/area-001/layout.json")
TREE_SIZES = os.path.join(ROOT, "Tools/World/tree_sizes.json")

SIZE, HEIGHT, ORIGIN_Y, RES = 1000.0, 600.0, -30.0, 1025
TREE_H, TREE_R = 16.0, 2.5
DEFAULT_CLEAR = 8.0
DAY_FOG = 0.003

_H = _TREES = _SLOPE = None
_WEST = None  # the pass's heights, x -1500 to -500, same spacing; its last column is the valley's first


def _guid(external):
    # Unity stores a guid with the two hex digits of every byte swapped.
    h = external.guid.hex()
    return "".join(h[i + 1] + h[i] for i in range(0, len(h), 2))


def _tops(terrain, details):
    """Height above its pivot of each tree prototype at scale 1."""
    with open(TREE_SIZES, encoding="utf-8") as f:
        top = {m["guid"]: m["top"] for m in json.load(f)["models"].values()}
    out = []
    for i, proto in enumerate(details["m_TreePrototypes"]):
        file_id = proto["prefab"]["m_FileID"]
        guid = _guid(terrain.assets_file.externals[file_id - 1]) if file_id > 0 else None
        if guid not in top:
            print(f"WARNING: tree prototype {i} ({guid}) is not in tree_sizes.json, counted {TREE_H:g} m tall", file=sys.stderr)
        out.append(top.get(guid, TREE_H))
    return out


def load():
    """_TREES: x, z and height above the ground of every tree, in metres."""
    global _H, _TREES, _SLOPE
    if _H is not None:
        return
    import UnityPy
    env = UnityPy.load(TERRAIN)
    terrain = next(o for o in env.objects if o.type.name == "TerrainData")
    t = terrain.read_typetree()
    hm = t["m_Heightmap"]
    _H = np.array(hm["m_Heights"], dtype=np.float32).reshape(RES, RES) / 32766.0 * HEIGHT + ORIGIN_Y
    details = t["m_DetailDatabase"]
    tops = _tops(terrain, details)
    _TREES = np.array([[i["position"]["x"] * SIZE - SIZE / 2, i["position"]["z"] * SIZE - SIZE / 2,
                        i["heightScale"] * tops[i["index"]]] for i in details["m_TreeInstances"]], dtype=np.float32)
    gz, gx = np.gradient(_H, SIZE / (RES - 1))
    _SLOPE = np.degrees(np.arctan(np.hypot(gx, gz)))


def _idx(v):
    return np.clip(np.round((np.asarray(v) + SIZE / 2) * (RES - 1) / SIZE).astype(int), 0, RES - 1)


def ground(x, z):
    load()
    east = _H[_idx(z), _idx(x)]
    return east if _WEST is None else np.where(np.asarray(x) < -SIZE / 2, _WEST[_idx(z), _idx(np.asarray(x) + SIZE)], east)


def slope(x, z):
    load()
    return float(_SLOPE[_idx(z), _idx(x)])


def line_clear(ox, oz, oy, tx, tz, ty, clear=DEFAULT_CLEAR):
    """(visible, blocker) for a line from an eye to a target point. blocker: None, 'terrain' or 'trees'."""
    load()
    d = math.hypot(tx - ox, tz - oz)
    if d < 1:
        return True, None
    n = max(2, int(d / 1.5))
    t = np.linspace(0, 1, n)[1:-1]
    xs, zs, ray = ox + (tx - ox) * t, oz + (tz - oz) * t, oy + (ty - oy) * t
    m = d * (1 - t) > 4  # ignore the target's own ground
    if not np.all(ground(xs[m], zs[m]) < ray[m] - 0.2):
        return False, "terrain"
    ux, uz = (tx - ox) / d, (tz - oz) / d
    rx, rz = _TREES[:, 0] - ox, _TREES[:, 1] - oz
    s = rx * ux + rz * uz
    near = (s > clear) & (s < d - 6) & (np.abs(rx * uz - rz * ux) < TREE_R)
    if near.any():
        tops = ground(_TREES[near, 0], _TREES[near, 1]) + _TREES[near, 2]
        if not np.all(tops < oy + (ty - oy) * s[near] / d):
            return False, "trees"
    return True, None


def _spatial():
    with open(SPATIAL) as f:
        return json.load(f)


def _point_y(p):
    if "y" in p:
        return float(p["y"])
    return float(ground(p["x"], p["z"])) + float(p.get("above", p.get("eye", 0)))


def _all_targets(sp):
    out = {p["name"]: (p["x"], p["z"], _point_y(p)) for p in sp["targets"]}
    out.update({p["name"]: (p["x"], p["z"], _point_y(p)) for p in sp["landmarks"]})
    return out


def sees(x, z, eye, targets, clear=DEFAULT_CLEAR):
    oy = float(ground(x, z)) + eye
    res = {}
    for name, (tx, tz, ty) in targets.items():
        ok, why = line_clear(x, z, oy, tx, tz, ty, clear)
        res[name] = (ok, why, math.hypot(tx - x, tz - z))
    return res


def cmd_check():
    sp = _spatial()
    tg = _all_targets(sp)
    print("== Vistas (reveals: expected targets; + seen, - blocked)")
    for v in sp["vistas"]:
        clear = v.get("clear", DEFAULT_CLEAR)
        # An absolute height ("y") for a vista on a building: the ground under it may be a sunk terrain hole.
        eye = v["eye"] if "eye" in v else round(v["y"] - float(ground(v["x"], v["z"])), 1)
        r = sees(v["x"], v["z"], eye, tg, clear)
        print(f"{v['id']} {v['name']} [{v['status']}] ground y {float(ground(v['x'], v['z'])):.1f}, eye +{eye}, clear {clear} m")
        for name in v["reveals"]:
            ok, why, d = r[name]
            print(f"    {'+' if ok else '-'} {name} ({d:.0f} m{'' if ok else ', ' + why})")
        extra = [n for n, (ok, _, _) in r.items() if ok and n not in v["reveals"] and n != v["name"]]
        if extra:
            print("    also seen:", ", ".join(extra))
    print("== Sightlines")
    for s in sp["sightlines"]:
        x, z = s["from"]
        tx, tz, ty = tg[s["to"]]
        clear = s.get("clear", DEFAULT_CLEAR)
        ok, why = line_clear(x, z, float(ground(x, z)) + s["eye"], tx, tz, ty, clear)
        note = f" (assumes {clear:g} m cleared)" if clear != DEFAULT_CLEAR else ""
        print(f"{s['id']} [{s['status']}] ({x}, {z}) -> {s['to']}: {'clear' if ok else 'BLOCKED by ' + why}{note}")
    if sp.get("hidden"):
        print("== Hidden points (no vista or overlook may see them)")
    for h in sp.get("hidden", []):
        seen = []
        for v in sp["vistas"] + sp.get("overlooks", []):
            oy = float(v["y"]) if "y" in v else float(ground(v["x"], v["z"])) + v["eye"]
            # The lookout beside a hidden place looks down into it: 100 m keeps it out.
            if v["status"] != "rejected" and math.hypot(v["x"] - h["x"], v["z"] - h["z"]) > 100 \
                    and line_clear(v["x"], v["z"], oy, h["x"], h["z"], h["y"], v.get("clear", DEFAULT_CLEAR))[0]:
                seen.append(f"{v['id']} {v['name']}")
        buried = h["y"] < float(ground(h["x"], h["z"]))
        print(f"{h['name']} [{h['status']}]: {'SEEN from ' + ', '.join(seen) if seen else 'hidden'}{' (under the ground: not built yet)' if buried else ''}")
    print("== Landmarks: seen from how many targets")
    for lm in sp["landmarks"]:
        lx, lz, ly = lm["x"], lm["z"], _point_y(lm)
        seen = [p["name"] for p in sp["targets"]
                if line_clear(p["x"], p["z"], float(ground(p["x"], p["z"])) + 1.7, lx, lz, ly)[0]]
        print(f"{lm['id']} {lm['name']} (y {ly:.1f}): {len(seen)}/{len(sp['targets'])} -> {', '.join(seen)}")


def cmd_eye(x, z, eye=1.7, clear=DEFAULT_CLEAR):
    sp = _spatial()
    r = sees(x, z, eye, _all_targets(sp), clear)
    print(f"({x}, {z}) ground y {float(ground(x, z)):.1f}, slope {slope(x, z):.0f} deg, eye +{eye}, clear {clear} m")
    for name, (ok, why, d) in sorted(r.items(), key=lambda i: i[1][2]):
        fog = math.exp(-DAY_FOG * d) * 100
        print(f"  {'+' if ok else '-'} {name:34s} {d:5.0f} m  day contrast {fog:3.0f} %{'' if ok else '  (' + why + ')'}")


def cmd_scan(x0, x1, z0, z1, eye=1.7):
    sp = _spatial()
    tg = _all_targets(sp)
    best = []
    for x in np.arange(x0, x1, 8):
        for z in np.arange(z0, z1, 8):
            if slope(x, z) > 35 or ground(x, z) < -2:
                continue
            r = sees(float(x), float(z), eye, tg)
            seen = [n for n, (ok, _, _) in r.items() if ok]
            best.append((len(seen), float(ground(x, z)), float(x), float(z), seen))
    best.sort(key=lambda b: (-b[0], -b[1]))
    for b in best[:8]:
        print(f"n {b[0]:2d}  y {b[1]:5.1f}  at ({b[2]:.0f}, {b[3]:.0f})  {', '.join(b[4])}")


def cmd_map(out, x0=-420, x1=420, z0=-330, z1=330):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.colors import LightSource
    load()
    sp = _spatial()
    with open(LAYOUT) as f:
        layout = json.load(f)
    g = np.linspace(-SIZE / 2, SIZE / 2, RES)
    fig, ax = plt.subplots(figsize=(14, 14 * (z1 - z0) / (x1 - x0)))
    rgb = LightSource(azdeg=315, altdeg=40).shade(np.clip(_H, -7, 70), cmap=plt.cm.terrain, vert_exag=1,
                                                  blend_mode="soft", vmin=-10, vmax=70)
    ax.imshow(rgb, origin="lower", extent=[-SIZE / 2, SIZE / 2, -SIZE / 2, SIZE / 2])
    cs = ax.contour(g, g, _H, levels=list(range(0, 80, 5)), colors="k", linewidths=0.3, alpha=0.5)
    ax.clabel(cs, fmt="%d", fontsize=6)
    ax.scatter(_TREES[:, 0], _TREES[:, 1], s=1.2, c="#1d4d1d", alpha=0.35, linewidths=0)
    for f in layout["features"]:
        p = f.get("points")
        if p and f["kind"] == "road":
            ax.plot([q[0] for q in p], [q[1] for q in p], "-", color="saddlebrown", lw=1)
        if p and f["kind"] == "fence":
            ax.plot([q[0] for q in p], [q[1] for q in p], "-", color="k", lw=1)
    tg = _all_targets(sp)
    for s in sp["sightlines"]:
        tx, tz, _ = tg[s["to"]]
        ax.plot([s["from"][0], tx], [s["from"][1], tz], ls=":" if s["status"] != "exists" else "--",
                color="purple", lw=1)
        ax.text((s["from"][0] + tx) / 2, (s["from"][1] + tz) / 2, s["id"], fontsize=7, color="purple")
    for lm in sp["landmarks"]:
        ax.plot(lm["x"], lm["z"], marker="^", color="white" if lm["status"] == "exists" else "orange",
                mec="k", ms=11)
        ax.text(lm["x"] + 4, lm["z"] + 4, f"{lm['id']} {lm['name']}", fontsize=8,
                bbox=dict(fc="white", alpha=0.7, pad=1, lw=0))
    for v in sp["vistas"]:
        col = {"exists": "gold", "candidate": "gold", "rejected": "lightgrey"}.get(v["status"], "gold")
        ax.plot(v["x"], v["z"], marker="*", color=col, mec="k", ms=20)
        ax.text(v["x"] + 5, v["z"] - 10, f"{v['id']} {v['name']}", fontsize=9, weight="bold",
                bbox=dict(fc=col, alpha=0.85, pad=1, lw=0))
    for o in sp.get("overlooks", []):
        ax.plot(o["x"], o["z"], marker="o", color="gold", mec="k", ms=5)
    ax.set_xlim(x0, x1)
    ax.set_ylim(z0, z1)
    ax.set_xlabel("x")
    ax.set_ylabel("z")
    ax.grid(alpha=0.2)
    ax.set_title("Area 1: landmarks (triangles: white exists, orange candidate), vistas (stars), "
                 "overlooks (dots), sightlines (purple)", fontsize=10)
    plt.savefig(out, dpi=70, bbox_inches="tight")
    print("wrote", out)


def use_plan(path):
    """Swaps the trees inside the regions of a wood plan for the ones it would plant."""
    global _TREES
    import wood_plan
    load()
    with open(path, encoding="utf-8") as f:
        plan = json.load(f)
    regions = plan.get("wood", plan)["regions"]   # wilds.json, or a draft of its wood block
    with open(TREE_SIZES, encoding="utf-8") as f:
        sizes = json.load(f)["models"]
    layout, wilds = wood_plan.read(ROOT)
    if "wood" not in plan:
        wood_plan.add_draft(plan, layout, wilds)
    planned = wood_plan.plan(regions, layout, wilds, ground, slope, sizes)
    before = len(_TREES)
    _TREES = wood_plan.replace(_TREES, regions, planned, layout)
    for region in regions:
        n = sum(p[4] == region["id"] for p in planned)
        tall = sum(p[4] == region["id"] and p[2] > 5 for p in planned)
        print(f"PLAN {region['id']}: {n} trees, stumps, logs and boulders ({tall} over 5 m), cap {region['cap']}{' OVER' if n > region['cap'] else ''}")
    print(f"PLAN whole terrain: {before} now, {len(_TREES)} planned")
    return planned


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] == ["--pass"]:
        # The module that runs is __main__: the planner fills area_views, so hand its ground over.
        import pass_plan
        pass_plan.use()
        _H, _WEST, _TREES, _SLOPE = (getattr(pass_plan.a, k) for k in ("_H", "_WEST", "_TREES", "_SLOPE"))
        a = a[1:]
    if a[:1] == ["--plan"]:
        use_plan(a[1])
        a = a[2:]
    if not a:
        print(__doc__)
    elif a[0] == "check":
        cmd_check()
    elif a[0] == "eye":
        cmd_eye(*map(float, a[1:]))
    elif a[0] == "scan":
        cmd_scan(*map(float, a[1:]))
    elif a[0] == "map":
        cmd_map(a[1], *map(float, a[2:]))
    else:
        print(__doc__)
