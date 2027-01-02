"""Checks the exported pass ruins:  blender -b --factory-startup -P check_pass_ruins.py [-- part ...]
Reads ../PassRuins.fbx + .json (what Unity reads), the pass's own model and the planned ground; walks a body over the `Solid` meshes and looks
at what is drawn. Prints PASS / FAIL lines and exits 1 when one fails. Writes nothing.
Parts, which can run at the same time: walks climb rooms outside"""
import json
import math
import os
import runpy
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PASS = os.path.join(HERE, "..", "..", "Source~")
C = runpy.run_path(os.path.join(PASS, "check_mountain_pass.py"), run_name="pass_check_lib")
World, walk, flood, say, ground, fall, FAILED = (C[n] for n in ("World", "walk", "flood", "say", "ground", "fall", "FAILED"))
ALL = ["walks", "climb", "rooms", "outside"]
RUN = (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []) or ALL


def load(folder, name, only=None):
    with open(os.path.join(folder, name + ".json")) as f:
        parts = json.load(f)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_custom_normals=False)
    at = {m["object"]: p["position"] for p in parts["pieces"] for m in p["meshes"]}
    out = {}
    for o in bpy.data.objects:
        if o.type != "MESH" or o.name not in at or (only and not o.name.startswith(only)):
            continue
        p = at[o.name]
        vs = [o.matrix_world @ v.co for v in o.data.vertices]
        out[o.name] = ([Vector((-v.x + p[0], v.z + p[1], -v.y + p[2])) for v in vs], [tuple(f.vertices)[::-1] for f in o.data.polygons])
    missing = [k for k in at if k not in out]
    if not only:
        say(not missing, name + ": every listed mesh is in the FBX", ", ".join(missing))
    return parts, out


def rays(n):
    """Directions spread evenly over a ball."""
    for k in range(n):
        y = 1 - 2 * (k + .5) / n
        t = k * 2.399963
        yield Vector((math.sqrt(1 - y * y) * math.cos(t), y, math.sqrt(1 - y * y) * math.sin(t)))


def backs(tree, eye, directions, far=60):
    """Where somebody looks at the back of a face, which Unity does not draw: they would see through."""
    out = []
    for d in directions:
        hit = tree.ray_cast(Vector(eye), d, far)
        if hit[0] is not None and hit[1].dot(d) > .02:
            out.append(tuple(round(v, 1) for v in hit[0]))
    return out


def main():
    parts, m = load(os.path.join(HERE, ".."), "PassRuins")
    _, rock = load(os.path.join(PASS, ".."), "MountainPass", ("Ledge", "Loose", "RockArch"))
    solid = [v for k, v in m.items() if k.endswith("_Solid")]
    ledge = [v for k, v in rock.items() if k.endswith("_Solid")]
    drawn = {k: v for k, v in m.items() if not k.endswith(("_Solid", "Far"))}
    land = ground(-745, -610, 20, 130)
    ways, rooms = parts["ways"], parts["rooms"]
    stood = World(solid + ledge + [land])
    if "walks" in RUN:
        print("triangles: %d drawn, %d far copies, %d in the colliders" % (parts["total"], parts["farTriangles"], parts["solidTriangles"]))
        say(parts["total"] <= 75000, "at most 75,000 triangles")
        say(parts["farTriangles"] <= 25000, "far copies: at most 25,000 triangles")
        for name, way in ways.items():
            for d in (-.2, 0, .2):
                walk(stood, "%s, %+.1f m aside" % (name, d), way, d)
        both = World(solid + ledge + [land], .45, 1.95)
        walk(both, "a wider body through the gate", ways["in"][1:6])
        for name, (x, y, z, _) in parts["spots"].items():
            s = stood.stand(x, z, y + .3)
            say(s is not None and abs(s[0] - y) < .15, "room to stand at " + name, "" if s is None else "y %.2f" % s[0])
        lows = [(p["position"][0], p["position"][2]) for p in parts["plants"] if p["prefab"].startswith(("Wood", "Mountain_Larch"))]
        near = min(math.hypot(x - a[0], z - a[2]) for x, z in lows for w in ways.values() for a in w[:5])
        say(near > 2, "no tree by the way in", "nearest %.1f m" % near)
        woody = len(lows) + len(parts["trees"]) + sum(p["prefab"] == "Mountain_Shrub" for p in parts["plants"])
        say(woody <= 60, "at most 60 trees and shrubs", "%d" % woody)
    if "climb" in RUN:
        body = World(solid + ledge + [land], .3, 1.7)
        region = (-738, -640, 36, 92)
        start = (-676.2, 60, 74.6)
        inside = lambda x, z: any(r[0] - 2.2 < x < r[1] + 2.2 and r[2] - 2.2 < z < r[3] + 2.2 for r in rooms.values())
        got = flood(body, start, region, drop=3.0, stop=lambda x, y, z: y > 64.4)
        say(got is not None and got[0] is None, "no way up the rock, the roots or the roof on a 0.25 m grid (a player who tries finds more: prove it in Play)", "start does not fit" if got is None else "%d places reached" % len(got[1]) if got[0] is None else "last places first: %s" % (got[0][:8],))
        # the ledge's jumps, which the pass's own check measures without the ruins' rock and roots
        gone = World(solid + [v for k, v in rock.items() if k.endswith("_Solid") and not k.startswith("LooseRock")] + [land], .3, 1.7)
        P = C["B"]["_R"]
        stops = [P["NEAR_END"], *P["STONES"][0], *P["STONES"][1], P["FAR_END"]]
        for n in range(3):
            a, b = stops[2 * n], stops[2 * n + 1]
            falls = {(round(a + .55 + (b - a - 1.1) * k / 4, 1), z): None for k in range(5) for z in (84.7, 85.4, 86.1, 86.9)}
            falls = {k: fall(gone, *k) for k in falls}
            low = min(falls, key=falls.get)
            say(falls[low] >= 21, "gap %d, with the ruins: a missed jump falls 21 m or more" % (n + 1), "least %.0f m at %s" % (falls[low], low))
        edge = {}
        for v, fs in [m["Cliff_Rock"]]:
            at = {}
            own = [at.setdefault(tuple(round(c, 3) for c in p), i) for i, p in enumerate(v)]
            for f in fs:
                for a, b in zip(f, f[1:] + f[:1]):
                    k = (min(own[a], own[b]), max(own[a], own[b]))
                    edge[k] = edge.get(k, 0) + 1
            hill, bare = World([land]).t, []
            for (a, b), n in edge.items():
                c = (v[a] + v[b]) / 2
                if n == 1 and c.x < -690:
                    hit = hill.ray_cast(Vector((c.x, 140, c.z)), Vector((0, -1, 0)))
                    if hit[0] is not None and c.y > hit[0].y + .05 and not (c.y < 58 and c.x > -714.5):
                        bare.append(tuple(round(k, 1) for k in c))
        say(not bare, "the cliff's west edge is under the ground all along", "%d bare: %s" % (len(bare), bare[:6]))
        if got:
            away = [(round(i * .25, 1), round(y, 1), round(j * .25, 1)) for (i, j, _), y in got[1].items() if j * .25 < 70 and not inside(i * .25, j * .25)]
            say(not away, "nobody gets behind the rooms' walls", str(away[:6]))
            for n, r in rooms.items():
                k = sum(1 for (i, j, _), y in got[1].items() if r[0] < i * .25 < r[1] and r[2] < j * .25 < r[3])
                say(k > 30, "reached: " + n, "%d places" % k)
    see = World([v for v in drawn.values()] + [(land[0], [f[::-1] for f in land[1]])]).t
    if "rooms" in RUN:
        for n, r in rooms.items():
            wrong, count = [], 0
            for fx in (.3, .7):
                for fz in (.25, .6, .85):
                    eye = (r[0] + (r[1] - r[0]) * fx, 61.7, r[2] + (r[3] - r[2]) * fz)
                    if n == "WestRoom" and fx < .5:
                        continue
                    near = see.find_nearest(Vector(eye))
                    if near[3] < .15:
                        continue
                    count += 2500
                    wrong += backs(see, eye, rays(2500))
            say(len(wrong) <= count * .002, "no see-through from " + n, "%d of %d looks: %s" % (len(wrong), count, sorted(set(wrong), key=wrong.count)[-6:]))
    if "outside" in RUN:
        for name, eye in (("terrace, west", (-680.5, 61.7, 75.6)), ("gate", (-674, 61.7, 75.3)), ("terrace, east", (-662, 61.7, 76.9)), ("ledge", (-700, 61.8, 86)), ("rock arch", (-712, 62, 118)), ("gorge's far side", (-668, 61.7, 140)), ("over the gorge", (-650, 75, 110)),
                          ("the west, above", (-738, 92, 112)), ("the west, beside", (-728, 74, 92)), ("the west, over it", (-712, 112, 92))):
            away = name in ("gorge's far side", "over the gorge", "rock arch", "ledge") or name.startswith("the west")
            look = [d for d in rays(60000 if away else 8000)]
            if away:
                mid = (Vector((-712, 70, 72) if name.startswith("the west") else (-672, 65, 72)) - Vector(eye)).normalized()
                look = [d for d in look if d.dot(mid) > (.5 if name == "ledge" or name.startswith("the west") else .9)]
            wrong = backs(see, eye, look, 130)
            say(len(wrong) <= (3 if away else 16), "no see-through from the " + name, "%d of %d looks: %s" % (len(wrong), len(look), wrong[:6]))
    print("%d failed" % len(FAILED) if FAILED else "all passed")


try:
    unknown = [n for n in RUN if n not in ALL]
    if unknown:
        raise ValueError("no such part: %s (there are %s)" % (", ".join(unknown), ", ".join(ALL)))
    main()
except Exception:
    import traceback
    traceback.print_exc()
    FAILED.append("crashed")
sys.stdout.flush()
if FAILED:
    os._exit(1)
