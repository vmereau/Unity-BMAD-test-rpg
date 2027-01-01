"""A stand-in for the trees that wood regions will plant (spec-area-1-design-felling-black-firs), for area_views.py --plan.

It follows the rules of Area1WoodRules (groups on a grid, stands by ground, clearings, lanes, soft borders) with its own
random draws and a simpler list of tree-free ground. Counts and densities are close to a terrain run's; single trees are
not in the same places. Use it to size lanes and caps before a build, and check the built terrain without --plan.
"""
import json
import math
import os
import random

import numpy as np

GAP, BIG_GAP = 2.0, 4.2
RIVER_BANK = 11.0        # Area1TerrainBuilder.TreeAllowed: metres past the river's own half width
CORRIDOR = 8.0           # half width of the corridors the terrain tool keeps open by itself
TENTS_EYE = [15, 28]
CAMP_CLEARING, FIRE_CLEARING = 22.0, 7.0
LOG_SLOPE, PILE_SLOPE = 9.0, 14.0   # Area1WoodRules: steepest ground under a log, under a brush pile or a root plate
# Models a region names before they exist, with their planned height in metres.
PLANNED = {"Wood_Stump_Fresh": 0.8, "Wood_Log_Felled": 0.7, "Wood_Brush_01": 1.3, "Wood_RootPlate_01": 2.6, "Wood_Fir_Marked": 22.0}


def _polyline(p, pts):
    best = math.inf
    for (ax, az), (bx, bz) in zip(pts, pts[1:]):
        dx, dz = bx - ax, bz - az
        t = max(0.0, min(1.0, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz)))
        best = min(best, math.hypot(p[0] - ax - t * dx, p[1] - az - t * dz))
    return best


def _inside(p, poly):
    hit, j = False, len(poly) - 1
    for i in range(len(poly)):
        (xi, zi), (xj, zj) = poly[i], poly[j]
        if (zi > p[1]) != (zj > p[1]) and p[0] < (xj - xi) * (p[1] - zi) / (zj - zi) + xi:
            hit = not hit
        j = i
    return hit


def share(region, p):
    """0 outside, 1 inside, 0.5 on the outline; a 'borders' line has its own width (0 = hard)."""
    inside = _inside(p, region["outline"])
    d = _polyline(p, region["outline"] + region["outline"][:1])
    edge = region["edge"]
    for b in region.get("borders", []):
        if _polyline(p, b["line"]) <= d + 0.01:
            edge = b["edge"]
    if edge <= 0:
        return 1.0 if inside else 0.0
    return max(0.0, min(1.0, 0.5 + (d if inside else -d) / edge))


class Free:
    """Ground the terrain tool keeps free of trees, near these regions only."""

    def __init__(self, layout, wilds, ground, slope):
        self.f = {f["id"]: f for f in layout["features"]}
        self.w, self.ground, self.slope = wilds, ground, slope
        with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../docs/World/Areas/area-001/north-arm.json"), encoding="utf-8") as f:
            self.north = json.load(f)

    def _rect(self, p, name, grow):
        f = self.f[name]
        return abs(p[0] - f["x"]) < f["w"] / 2 + grow and abs(p[1] - f["z"]) < f["d"] / 2 + grow

    def _wet(self, p):
        river, lake = self.f["river"], self.f["lake"]
        if _polyline(p, river["points"]) < river["width"] / 2 + RIVER_BANK:
            return True
        if math.hypot((p[0] - lake["x"]) / (lake["w"] / 2), (p[1] - lake["z"]) / (lake["d"] / 2)) < 1.2:
            return True
        return any(name in self.f and name != "wild-stream" and _polyline(p, self.f[name]["points"]) < s["width"] / 2 + s["bank"] + s["tree_free"]
                   for name, s in self.w["stream"].items() if isinstance(s, dict))

    def _arm(self, p):
        """The north arm's water, ways and landslide, with the margins of Area1NorthArm.TreeFree."""
        a = self.north
        pts = a["arm"]["points"]
        bed = min(_polyline(p, [q[:2], r[:2]]) - max(q[2], r[2]) for q, r in zip(pts, pts[1:]))
        land, bench = a["landings"], a["slide"]["bench"]
        way = min(_polyline(p, [q[:2] for q in bench["points"]]) - bench["half"], min(_polyline(p, l) for l in land["lines"]) - land["half"])
        return bed < 4 + 8 * min(max((p[1] - 372) / 20, 0), 1) or way < 1 or _polyline(p, [q[:2] for q in a["slide"]["crest"]]) < 14

    def _kept_view(self, p):
        """The hunting camp's clearing, the hunter's fire and the three corridors of the terrain tool."""
        at = {n: [self.f[n]["x"], self.f[n]["z"]] for n in ("hunting-camp", "hunter-fire", "docks", "ruins")}
        fire = at["hunter-fire"]
        if math.dist(p, at["hunting-camp"]) < CAMP_CLEARING or math.dist(p, fire) < FIRE_CLEARING:
            return True
        return any(_polyline(p, line) < CORRIDOR for line in ([TENTS_EYE, fire], [at["docks"], fire], [TENTS_EYE, at["ruins"]]))

    def allowed(self, p, steepest=32.0, highest=70.0):
        if max(abs(p[0]), abs(p[1])) > 498 or math.hypot(p[0], p[1] - 3) < 62:
            return False
        if self._rect(p, "farm", 0) or any(self._rect(p, n, 4) for n in ("wood-camp", "quarry", "zone-4", "lakeside", "ruins", "docks")):
            return False
        h = float(self.ground(*p))
        if not 0.2 <= h <= highest or self.slope(*p) > steepest:
            return False
        for road in ("arrival-road", "quarry-road", "wood-road", "wilderness-trail"):
            if _polyline(p, self.f[road]["points"]) < self.f[road]["width"] / 2 + 4:
                return False
        if _polyline(p, self.f["quarry-road"]["points"]) < self.w["verge"]["bare"]:
            return False
        if _polyline(p, self.f["wild-stream"]["points"]) < 6 or _polyline(p, self.f["path-goat-track"]["points"]) < 3.5:
            return False
        if self._wet(p) or self._kept_view(p) or self._arm(p):
            return False
        for name, r in self.w["clearings"].items():
            if name in self.f and math.hypot(p[0] - self.f[name]["x"], p[1] - self.f[name]["z"]) < r:
                return False
        tooth = self.f["wild-tooth"]
        return _polyline(p, [[95, -24], [tooth["x"], tooth["z"]]]) >= 4


def _flattest(model):
    return LOG_SLOPE if "Log" in model or "Felled" in model else PILE_SLOPE if "Brush" in model or "RootPlate" in model else 90.0


def _accepted(region, p):
    box = region.get("accepted")
    return bool(box) and box["x"][0] <= p[0] <= box["x"][1] and box["z"][0] <= p[1] <= box["z"][1]


def _fits(s, p, h, slope, noise, lines, accepted):
    if "near" in s and not any(_polyline(p, l) < s["near"] for l in lines):
        return False
    if "accepted" in s and s["accepted"] != accepted:
        return False
    tests = [k for k in ("above", "below", "steeper", "west_of") if k in s]
    ok = (not tests or h > s.get("above", math.inf) or h < s.get("below", -math.inf) or p[0] < s.get("west_of", -math.inf)
          or (slope > s.get("steeper", math.inf) and p[1] < s.get("steep_south_of", math.inf)))
    return ok and noise < s.get("share", 1.0)


def plan(regions, layout, wilds, ground, slope, sizes):
    """[(x, z, height, model, region id)] of every region."""
    free = Free(layout, wilds, ground, slope)
    out, grid = [], {}

    def near(p, gap):
        cx, cz = int(p[0] // 5), int(p[1] // 5)
        return any(math.hypot(p[0] - q[0], p[1] - q[1]) < gap
                   for i in range(cx - 1, cx + 2) for j in range(cz - 1, cz + 2) for q in grid.get((i, j), ()))

    for region in regions:
        sp, seed, mine = region["spacing"], region["seed"], []
        path = layout_path(region, layout)
        lines = [b["line"] for b in region.get("borders", [])] + ([path[0]] if path else [])
        xs, zs = [q[0] for q in region["outline"]], [q[1] for q in region["outline"]]
        groups = {}

        def ok(p, gap, stand, model):
            flattest = _flattest(model)
            if slope(*p) > flattest:
                return False
            if near(p, gap):
                return False
            if any(math.hypot(p[0] - c["at"][0], p[1] - c["at"][1]) < c["radius"] for c in region.get("clear", [])):
                return False
            low = flattest < 90 or "Stump" in model or "Boulder" in model   # a low lane fells only what stands up into the view
            if any(_polyline(p, [l["from"], l["to"]]) < l["half"] for l in region.get("lanes", []) if not (low and l.get("low"))):
                return False
            if path and _polyline(p, path[0]) < path[1] + 1.5:
                return False
            if any(_polyline(p, t["points"]) < t["half"] + 1 for t in region.get("tracks", [])):
                return False
            ledge = stand.get("ledge_slope")
            return free.allowed(p, ledge, 110.0) if ledge else free.allowed(p)

        for cz in range(int(min(zs) // sp) - 2, int(max(zs) // sp) + 3):
            for cx in range(int(min(xs) // sp) - 2, int(max(xs) // sp) + 3):
                r = random.Random(seed + cx * 7919 + cz * 104729)
                c = ((cx + r.uniform(0.15, 0.85)) * sp, (cz + r.uniform(0.15, 0.85)) * sp)
                if max(abs(c[0]), abs(c[1])) > 498 or r.random() >= share(region, c):
                    continue
                patch = random.Random(int(c[0] // 14) * 31 + int(c[1] // 14) * 977 + seed)
                noise = [patch.random() for _ in region["stands"]]   # one of its own per stand, as in the game
                stand = next((s for s, n in zip(region["stands"][:-1], noise)
                              if _fits(s, c, float(ground(*c)), slope(*c), n, lines, _accepted(region, c))), region["stands"][-1])
                if r.random() > stand.get("chance", 1.0):
                    continue

                def add(p, model):
                    top = sizes[model]["top"] if model in sizes else PLANNED[model]
                    mine.append((p[0], p[1], top * r.uniform(0.85, 1.15), model, region["id"]))
                    grid.setdefault((int(p[0] // 5), int(p[1] // 5)), []).append(p)

                if stand.get("centre"):
                    model = r.choice(stand["centre"])
                    if ok(c, BIG_GAP, stand, model):
                        add(c, model)
                want = r.randint(*stand.get("count", [0, 0]))
                for _ in range(want * 6):
                    if not want:
                        break
                    a, d = r.uniform(0, 2 * math.pi), math.sqrt(r.uniform(0.12, 1)) * stand["reach"]
                    p = (c[0] + math.cos(a) * d, c[1] + math.sin(a) * d)
                    model = r.choice(stand["others"])
                    if ok(p, GAP, stand, model):
                        add(p, model)
                        want -= 1
                n = groups[stand["id"]] = groups.get(stand["id"], -1) + 1
                if stand.get("extra") and n % stand.get("extra_every", 1) == 0:
                    for _ in range(30):
                        a, d = r.uniform(0, 2 * math.pi), r.uniform(2.5, stand["reach"])
                        p = (c[0] + math.cos(a) * d, c[1] + math.sin(a) * d)
                        model = r.choice(stand["extra"])
                        if ok(p, 3.0 if _flattest(model) < 90 else GAP, stand, model):
                            add(p, model)
                            break
        out += mine
    return out


def layout_path(region, layout):
    if "path" not in region:
        return None
    line = next((f for f in layout["features"] if f["id"] == region["path"]["feature"]), None)
    return (line["points"], region["path"]["half"]) if line else None


def _opened(region, path, p):
    """Ground a region keeps open, where the valley's own trees in its soft border fall too (Area1WoodRules.FellsValleyTree)."""
    return (any(math.dist(p, c["at"]) < c["radius"] for c in region.get("clear", []))
            or any(_polyline(p, [l["from"], l["to"]]) < l["half"] for l in region.get("lanes", []))
            or any(_polyline(p, t["points"]) < t["half"] + 1 for t in region.get("tracks", []))
            or "trail" in region and _polyline(p, region["trail"]["points"]) < region["trail"]["half"] + 1.5
            or bool(path) and _polyline(p, path[0]) < path[1] + 1.5)


def replace(trees, regions, planned, layout):
    """The terrain's trees with those inside the regions swapped for the planned ones."""
    paths = [layout_path(r, layout) for r in regions]

    def keeps(i, t):
        p, taken = (float(t[0]), float(t[1])), 0.0
        for region, path in zip(regions, paths):
            part = share(region, p)
            if part > 0 and _opened(region, path, p):
                return False
            taken += part
        return random.Random(i).random() >= taken

    keep = np.array([keeps(i, t) for i, t in enumerate(trees)])
    return np.concatenate([trees[keep], np.array([[p[0], p[1], p[2]] for p in planned], dtype=np.float32).reshape(-1, 3)])


def add_draft(plan, layout, wilds):
    """Adds the features and streams of a draft that layout.json and wilds.json don't hold yet."""
    known = {f["id"] for f in layout["features"]}
    skipped = sorted({f["id"] for f in plan.get("features", [])} & known | plan.get("stream", {}).keys() & wilds["stream"].keys())
    if skipped:
        print("DRAFT entries ignored, layout.json / wilds.json already hold them:", ", ".join(skipped))
    layout["features"] += [f for f in plan.get("features", []) if f["id"] not in known]
    for name, stream in plan.get("stream", {}).items():
        wilds["stream"].setdefault(name, stream)


def read(root):
    base = os.path.join(root, "docs/World/Areas/area-001")
    return [json.load(open(os.path.join(base, n), encoding="utf-8")) for n in ("layout.json", "wilds.json")]
