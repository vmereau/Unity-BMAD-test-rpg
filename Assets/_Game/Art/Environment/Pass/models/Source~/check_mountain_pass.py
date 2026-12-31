"""Checks the exported mountain pass:  blender -b --factory-startup -P check_mountain_pass.py
Reads ../MountainPass.fbx + .json (what Unity reads) and the planned ground; walks a body over the `Solid` meshes and the ground with its
holes open. Prints PASS / FAIL lines and exits 1 when one fails. Writes nothing.
After `--`, name parts to run only those (they can run at the same time): walks gates ledge ruins"""
import json
import math
import os
import runpy
import sys
from collections import deque

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
B = runpy.run_path(os.path.join(HERE, "build_mountain_pass.py"), run_name="pass_lib")
CELL, G = B["CELL"], B["Ground"]()
with open(os.path.join(os.path.dirname(HERE), "MountainPass.json")) as f:
    PARTS = json.load(f)
DOWN, UP = Vector((0, -1, 0)), Vector((0, 1, 0))
FAILED = []
PARTS_RUN = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["walks", "gates", "ledge", "ruins"]


def say(ok, name, detail=""):
    print(("PASS  " if ok else "FAIL  ") + name + ("   " + detail if detail else ""))
    if not ok:
        FAILED.append(name)


def load():
    """Every object of the FBX in Unity's axes, moved to its piece's place: {name: (verts, faces)}."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=os.path.join(os.path.dirname(HERE), "MountainPass.fbx"), use_custom_normals=False)
    at = {m["object"]: p["position"] for p in PARTS["pieces"] for m in p["meshes"]}
    at.update({l["object"]: l["hinge"] for l in PARTS["leaves"]})
    out = {}
    for o in bpy.data.objects:
        if o.type != "MESH":
            continue
        p = at.pop(o.name, None)
        if p is None:
            say(False, "object without a piece", o.name)
            continue
        mw = o.matrix_world
        vs = [mw @ v.co for v in o.data.vertices]
        out[o.name] = ([Vector((-v.x + p[0], v.z + p[1], -v.y + p[2])) for v in vs], [tuple(f.vertices) for f in o.data.polygons])
    say(not at, "every listed mesh is in the FBX", ", ".join(at))
    return out


def ground(x0, x1, z0, z1, holes=True):
    j0, j1, i0, i1 = (int((x0 + 1500) / CELL), int((x1 + 1500) / CELL), int((z0 + 500) / CELL), int((z1 + 500) / CELL))
    w, faces = j1 - j0 + 1, []
    verts = [Vector((-1500 + j * CELL, G.h[i, j], -500 + i * CELL)) for i in range(i0, i1 + 1) for j in range(j0, j1 + 1)]
    for i in range(i0, i1):
        for j in range(j0, j1):
            x, z = -1500 + (j + .5) * CELL, -500 + (i + .5) * CELL
            if holes and any(h[0] < x < h[2] and h[1] < z < h[3] for h in PARTS["holes"]):
                continue
            a = (i - i0) * w + j - j0
            faces += [(a, a + 1, a + w + 1), (a, a + w + 1, a + w)]
    return verts, faces


def box(centre, size, yaw):
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    vs = []
    for i in range(8):
        x, y, z = ((1 if i >> k & 1 else -1) * size[k] / 2 for k in range(3))
        vs.append(Vector((centre[0] + x * c + z * s, centre[1] + y, centre[2] - x * s + z * c)))
    return vs, [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]


def leaves(pose, gate=None):
    out = []
    for l in PARTS["leaves"]:
        turn = l["openYaw"] if (pose == "open" or (gate and l["piece"] != gate)) else l["closedYaw"]
        c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        x, y, z = l["collider"]["centre"]
        out.append(box((l["hinge"][0] + x * c + z * s, l["hinge"][1] + y, l["hinge"][2] - x * s + z * c), l["collider"]["size"], l["collider"]["euler"][1] + turn))
    return out


class World:
    def __init__(self, meshes, r=0.35, high=1.9):
        vs, fs = [], []
        for v, f in meshes:
            n = len(vs)
            vs += v
            fs += [tuple(k + n for k in q) for q in f]
        self.t, self.r, self.high = BVHTree.FromPolygons(vs, fs), r, high

    def fits(self, x, y, z, tol=0.012):
        """A body standing at y touches nothing."""
        k, top = y + self.r, y + self.high - self.r
        while True:
            hit = self.t.find_nearest(Vector((x, k, z)), self.r)
            if hit[0] is not None and hit[3] < self.r - tol:
                return False
            if k >= top:
                return True
            k = min(k + self.r * 0.6, top)

    def surface(self, x, y, z, reach):
        return self.t.ray_cast(Vector((x, y, z)), DOWN, reach)

    def stand(self, x, z, foot, up=0.3, down=0.6):
        """The height a body coming from `foot` stands at here, and the slope's upright part; None when it does not fit."""
        y = foot + up + 0.02
        hit = self.surface(x, y, z, up + down)
        if hit[0] is None:
            return None
        n = abs(hit[1].y)
        for k in range(16):                                   # a round foot rides a little over slopes and edges
            if self.fits(x, hit[0].y + k * 0.025, z):
                return hit[0].y + k * 0.025, n
        return None


def along(way, step=0.08, shift=0.0):
    for p, q in zip(way, way[1:]):
        d = math.hypot(q[0] - p[0], q[2] - p[2])
        n = max(1, int(d / step))
        for k in range(n):
            t = k / n
            yield p[0] + (q[0] - p[0]) * t + shift * (q[2] - p[2]) / d, p[1] + (q[1] - p[1]) * t, p[2] + (q[2] - p[2]) * t - shift * (q[0] - p[0]) / d
    yield tuple(way[-1])


def walk(world, name, way, shift=0.0, only=None):
    foot, steep, jump, last = way[0][1] + 0.3, 1.0, 0.0, None
    for x, y, z in along(way, shift=shift):
        s = world.stand(x, z, foot, down=1.2 if last is None else 0.6)
        if s is None:
            hit = world.surface(x, foot + 0.32, z, 60)
            near = world.t.find_nearest(Vector((x, foot + 1.0, z)))
            return say(False, "walk: " + name, "stuck at (%.2f, %.2f, %.2f), under it %s, nearest %.2f m at %s" % (x, foot, z, None if hit[0] is None else round(hit[0].y, 2), near[3], [round(v, 2) for v in near[0]]))
        if last is not None:
            jump = max(jump, abs(s[0] - last))
        foot = last = s[0]
        steep = min(steep, s[1])
    end = abs(foot - way[-1][1])
    say(end < 0.6 and steep > 0.708, "walk: " + name, "steepest %.0f deg, ends at y %.2f" % (math.degrees(math.acos(min(steep, 1))), foot))


def flood(world, start, region, jump=1.25, leap=4.6, drop=6.0, s=0.25, stop=None):
    """Where a player gets to from `start`: steps, climbs by jumping (1.25 m), drops, and leaps with a run up."""
    x0, x1, z0, z1 = region
    first = world.stand(start[0], start[2], start[1] + 0.3, down=1.5)
    if first is None:
        return None
    seen = {(round(start[0] / s), round(start[2] / s), round(first[0] / 0.6)): first[0]}
    todo = deque([(round(start[0] / s), round(start[2] / s), first[0])])
    came = {}
    around = [(i, j) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j]
    far = [(math.cos(k * math.pi / 8), math.sin(k * math.pi / 8)) for k in range(16)]

    def land(i, j, y, up, down):
        x, z = i * s, j * s
        if not (x0 < x < x1 and z0 < z < z1):
            return None
        hit = world.surface(x, y + up, z, up + down)
        if hit[0] is None or abs(hit[1].y) < 0.7071:
            return None
        for k in range(8):
            if world.fits(x, hit[0].y + 0.04 * k, z, 0.03):
                return hit[0].y + 0.04 * k
        return None

    def add(i, j, y):
        if any((i, j, round(y / 0.6) + d) in seen for d in (0, -1, 1)):
            return
        seen[(i, j, round(y / 0.6))] = y
        todo.append((i, j, y))
        came[(i, j, y)] = now

    while todo:
        now = i, j, y = todo.popleft()
        x, z = i * s, j * s
        if stop and stop(x, y, z):
            trail = [now]
            while trail[-1] in came:
                trail.append(came[trail[-1]])
            return [(round(a * s, 1), round(h, 1), round(b * s, 1)) for a, b, h in trail[:60:3]], seen
        for a, b in around:
            n = land(i + a, j + b, y, 0.32, drop)
            if n is None and world.fits(x, y + jump, z, 0.03):
                n = land(i + a, j + b, y, jump, 0.0)
            if n is not None:
                if n > y + 0.32 or world.fits((x + (i + a) * s) / 2, max(n, y) + 0.04, (z + (j + b) * s) / 2, 0.05):
                    add(i + a, j + b, n)
        if leap and i % 2 == 0 and j % 2 == 0:
            for dx, dz in far:
                for d in (1.0, 1.75, 2.5, 3.5, leap):
                    a, b = round((x + dx * d) / s), round((z + dz * d) / s)
                    if any((a, b, round(y / 0.6) + e) in seen for e in range(-3, 3)):
                        continue
                    n = land(a, b, y, 0.9, max(4.0, drop))
                    if n is None:
                        continue
                    if all(world.fits(x + dx * d * t, y + (n - y) * t + 4 * 1.1 * t * (1 - t), z + dz * d * t, 0.05) for t in [k * 0.3 / d for k in range(1, int(d / 0.3) + 1)]):
                        add(a, b, n)
    return None, seen


def fall(world, x, z, y=59.4):
    """How far a body falls straight down here before it touches anything."""
    top = y
    while y > -10 and world.fits(x, y, z, 0.03):
        y -= 0.2
    return top + 0.6 - y


def main():
    m = load()
    solids = {k: v for k, v in m.items() if k.endswith("_Solid")}
    west = ground(-800, -540, 30, 200)
    w = PARTS["ways"]
    all_open = World(list(solids.values()) + [west] + leaves("open"))
    if "walks" in PARTS_RUN:
        walks(m, solids, west, w, all_open)
    if "gates" in PARTS_RUN:
        gates(solids, west, w)
    if "ledge" in PARTS_RUN:
        ledge(solids, west)
    if "ruins" in PARTS_RUN:
        ruins(solids, west, w)
    print("%d failed" % len(FAILED) if FAILED else "all passed")


def walks(m, solids, west, w, all_open):
    corner = ground(-360, -300, 5, 70)
    print("triangles: %d drawn, %d in the colliders" % (PARTS["total"], PARTS["solidTriangles"]))
    say(PARTS["total"] <= 60000, "at most 60,000 triangles")
    rocks = sum(v for k, v in PARTS["triangles"].items() if k.endswith("_Rock"))
    say(rocks <= 20000, "the arch and the ledge: at most 20,000 triangles", str(rocks))
    for name, way in w.items():
        if name != "vistaRock":
            walk(all_open, name, way)
    walk(World(list(solids.values()) + [corner]), "vistaRock", w["vistaRock"])
    for d in (-0.75, 0.75):
        walk(all_open, "over the arch, %+.2f m aside" % d, w["wayIn"][2:-3], d)
        walk(all_open, "ruins lane, %+.2f m aside" % d, w["ruinsSide"][-3:-1], d)

    # the decks meet the ground: the surface along each end, every 2 cm, on what is drawn and on what is stood on
    seen = World([v for k, v in m.items() if not k.endswith("_Solid") and "Leaf" not in k] + [west])
    f, r = B["way"](B["BRIDGE"][:2]), B["Frame"](*B["BRIDGE"][1], (0.6, -0.8))
    rim = B["way"](((-709, 146), (-709, 130)))
    joins = {"stone bridge, north end": (f, -7, 3, (-2.0, 0, 2.0), 58, 0.05), "stone bridge, south end": (f, 43, 48.4, (-2.0, 0, 2.0), 58, 0.05), "road to the gate": (r, 2.5, 16, (-1.4, 0, 1.4), 57.6, 0.05),
             "way in to the arch": (rim, 0, 8, (-0.8, 0, 0.8), 57, 0.2), "arch to the ledge": (B["way"](((-709, 90), (-709, 84))), 0, 5, (-0.6, 0, 0.6), 60, 0.2),
             "ledge to the ruins' shelf": (B["way"](((-681.5, 79.0), (-681.5, 73))), 0, 6, (-0.6, 0, 0.6), 60, 0.2)}
    for name, (fr, c0, c1, across, level, most) in joins.items():
        worst = {}
        for label, world in (("stood on", all_open), ("drawn", seen)):
            worst[label] = (0, 0, 0)
            for a in across:
                last, c = None, c0
                while c <= c1:
                    y = -99.0                                 # three rays close by: one alone slips through a joint
                    for da, dc in ((0.011, 0.007), (0.037, -0.019), (-0.043, 0.031)):
                        x, z = fr.w(a + da, c + dc)
                        hit = world.surface(x, max(G.at(x, z), level) + 0.6, z, 3)
                        y = max(y, hit[0].y if hit[0] is not None else -99.0)
                    if last is not None and abs(y - last) > worst[label][0]:
                        worst[label] = (abs(y - last), a, c)
                    last, c = y, c + 0.02
        say(all(v[0] <= most for v in worst.values()), "join: " + name, "; ".join("%s: biggest step %.3f m at a %.1f, c %.2f" % (k, *v) for k, v in worst.items()))
    worst = (0, None)
    for name in ("stoneBridge", "wayIn", "ruinsSide"):
        for x, y, z in along(w[name], 0.21):
            a, b = all_open.surface(x, y + 1.4, z, 3), seen.surface(x, y + 1.4, z, 3)
            if a[0] is not None and b[0] is not None and abs(a[0].y - b[0].y) > worst[0]:
                worst = abs(a[0].y - b[0].y), (round(x, 1), round(a[0].y, 2), round(z, 1))
    say(worst[0] < 0.26, "what is stood on is what is drawn (a step's height at most)", "%.2f m at %s" % worst)


def gates(solids, west, w):
    """No way round a shut gate, and a way through an open one (the player's own size)."""
    r = B["Frame"](*B["BRIDGE"][1], (0.6, -0.8))
    base = list(solids.values()) + [west]
    gate = lambda pose, which=None: World(base + leaves(pose, which), 0.3, 1.7)
    beyond = lambda x, y, z: (x - r.o[0]) * 0.6 - (z - r.o[1]) * 0.8 > B["GATE_T"] + 2 and x > -588 and z < 76 and y > 50
    inside = lambda x, y, z: x < B["PORTAL"][0] - 2.2 and abs(z - B["PORTAL"][1]) < 2.2 and y < 66
    tests = (("BridgeGate", w["stoneBridge"][1], (-625, -555, 40, 135), beyond), ("PassPortal", (-755, 64, 160), (-790, -735, 135, 190), inside))
    for name, start, region, goal in tests:
        got = flood(gate("closed", name), start, region, stop=goal)
        say(got is not None and got[0] is None, name + " shut: no way round", "start does not fit" if got is None else "reached, last places first: %s" % (got[0],) if got[0] else "%d places reached" % len(got[1]))
        got = flood(gate("open"), start, region, stop=goal)
        say(got is not None and got[0] is not None, name + " open: a way through")


def ledge(solids, west):
    """The jumps, both ways, with the loose rock and without it, and what a missed one costs."""
    whole = list(solids.values()) + [west]
    fallen = [v for k, v in solids.items() if not k.startswith("LooseRock")] + [west]
    region, near, far = (-706, -674, 70, 92), (-701, 60, 85.9), (-682.4, 60, 85.0)
    east, back = (lambda x, y, z: x > -683 and y > 59), (lambda x, y, z: x < -699.5 and y > 59)
    for label, bodies in (("the loose rock in place", whole), ("the loose rock gone", fallen)):
        for way, start, goal in (("to the ruins", near, east), ("back", far, back)):
            got = flood(World(bodies, 0.3, 1.7), start, region, leap=5.0, drop=3.0, stop=goal)
            say(got is not None and got[0] is not None, "jumps, %s: %s" % (label, way), "start does not fit" if got is None else "")
            got = flood(World(bodies, 0.3, 1.7), start, region, leap=0, drop=3.0, stop=goal)
            say(got is not None and got[0] is None, "no way %s without a jump, %s" % (way, label), "" if got is None or got[0] is None else str(got[0][:6]))
    world, R = World(fallen, 0.3, 1.7), B["_R"]
    edges = [(R["NEAR_END"], R["STONES"][0][0]), (R["STONES"][0][1], R["STONES"][1][0]), (R["STONES"][1][1], R["FAR_END"])]
    print("      gaps: " + ", ".join("%.1f m" % (b - a) for a, b in edges))
    for n, (a, b) in enumerate(edges):
        drops = {(round(x, 1), z): fall(world, x, z) for x in [a + 0.55 + (b - a - 1.1) * k / 4 for k in range(5)] for z in (84.7, 85.4, 86.1, 86.9)}
        low = min(drops, key=drops.get)
        say(drops[low] >= 21, "gap %d: a missed jump falls 21 m or more" % (n + 1), "from %.0f m at %s to %.0f m" % (drops[low], low, max(drops.values())))
    drops = {(x, z): fall(world, x, z) for x in range(-703, -681, 2) for z in (88.5,)}
    low = min(drops, key=drops.get)
    say(drops[low] >= 21, "over the ledge's edge: 21 m or more", "least %.0f m at %s" % (drops[low], low))
    drops = {(z, s * out): fall(world, -709 - B["_R"]["ARCH"]["bow"] * math.sin(math.pi * (141 - z) / 56) + s * out, z, 56.4 + (141 - z) * .045) for z in range(134, 89, -4) for s in (-1, 1) for out in (2.6, 3.4)}
    # under 2.5 m it is still the arch: a bed standing out at its top
    print("      over the arch's sides, z: fall " + ", ".join("%d%+.1f: %.0f" % (z, s, d) for (z, s), d in drops.items()))
    say(all(d >= 21 or d < 2.5 for (z, s), d in drops.items() if z <= 122), "over the arch's sides past its foot (z 122): 21 m or more")


def ruins(solids, west, w):
    """Nothing else leads to the ruins: with the stones and the loose rock away nobody gets there, or out."""
    rest = [v for k, v in solids.items() if not k.startswith(("LooseRock", "LedgeStone"))] + [west]
    world = World(rest + leaves("open"), 0.3, 1.7)
    region, there = (-745, -560, 38, 186), (lambda x, y, z: -688 < x < -660 and 46 < z < 76 and y > 58.5)
    for name, start in (("the way in", (-709, 58.7, 150)), ("the stone bridge's far end", w["stoneBridge"][3])):
        got = flood(world, start, region, leap=5.5, drop=20.0, s=0.5, stop=there)
        say(got is not None and got[0] is None, "without the stones: no way to the ruins from " + name, "start does not fit" if got is None else "%d places reached" % len(got[1]) if got[0] is None else "reached, last places first: %s" % (got[0],))
    got = flood(world, (-673, 60, 58), region, leap=5.5, drop=20.0, s=0.5, stop=lambda x, y, z: y > 55 and (x < -699 or z > 92))
    say(got is not None and got[0] is None, "without the stones: no way out of the ruins but falling", "" if got is None or got[0] is None else "reached, last places first: %s" % (got[0],))


main()
sys.stdout.flush()
if FAILED:
    os._exit(1)
