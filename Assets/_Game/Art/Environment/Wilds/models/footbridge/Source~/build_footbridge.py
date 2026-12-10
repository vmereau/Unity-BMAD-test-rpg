"""
The wilds stream's footbridge (spec-area-1-wilds-stream): a makeshift trestle bridge thrown across the stream by
quarry workers. Three split planks on two pole bearers, carried by pole trestles standing in the water, a post pair
at each end, and a plank ramp down to the low west bank.

Run headless:        blender -b -P build_footbridge.py
or from a session:   runpy.run_path(r"...\\build_footbridge.py", run_name="__main__")

Writes ../Footbridge.fbx (objects Deck and Ramp), ../Footbridge.json (the parts file Area1Wilds reads) and
Footbridge.blend beside this script. This script is the only source of the bridge's sizes.

Frame (Unity's, converted per vertex by the library): x along the deck, y up, z across. The origin is the layout's
`wild-footbridge` point, on the deck's top. Sites seats the origin `OVER_WATER` metres over the stream's surface.
The ramp is modelled round its hinge (its top end, on the deck's top), running along -x: Sites pitches it down
until its foot meets the ground.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))


def _find_up(start, name):
    path = start
    while os.path.basename(path) != name:
        parent = os.path.dirname(path)
        if parent == path:
            raise RuntimeError("no '%s' folder above %s" % (name, start))
        path = parent
    return path


_LIB = runpy.run_path(os.path.join(_find_up(_HERE, "Environment"), "Camp", "models", "warehouse", "Source~", "build_warehouse.py"),
                      run_name="warehouse_lib")
Mesh, materials, export = (_LIB[n] for n in ("Mesh", "materials", "export"))
WOOD, FRAME = _LIB["WOOD"], _LIB["FRAME"]

# --- Build brief ----------------------------------------------------------------------------------
DECK_FROM, DECK_TO = -7.1, 5.7       # the level deck along x: the west end is the ramp's hinge, the east end lies on the bank
OVER_WATER = 0.75                    # the deck's top over the stream's surface
WIDTH = 1.2                          # three planks
PLANK = 0.05
BEARER = 0.07                        # radius of the two pole bearers under the planks
BEARER_Z = 0.36
CAP = 0.075                          # radius of a trestle's cross pole
TRESTLES = (-3.9, -0.7, 2.5)         # in the water
LEG = 0.075
LEG_Z = 0.52
LEG_SPLAY = 0.16                     # a leg's foot stands this much further out than its head
LEG_DOWN = 2.0                       # legs reach this far under the deck's top (the bed is about 1 m under it)
END_POST = 0.085
END_POST_Z = 0.68
END_POST_UP = 0.55                   # the end posts stand this far over the deck
END_POST_DOWN = 1.6
RAMP = 2.6                           # the ramp's length from the hinge: short, so its foot stays off the cart road
CLEATS = tuple(0.5 + 0.6 * i for i in range(int((RAMP - 0.6) / 0.6) + 1))   # tread cleats, measured down the ramp from the hinge
SEED = 7719


def planks(mesh, rng, x0, x1, y_top, joints):
    """Three planks side by side from x0 to x1, cut at `joints`, each a little off line and off level."""
    width = WIDTH / 3.0
    cuts = [x0] + [j for j in joints if x0 < j < x1] + [x1]
    for row in range(3):
        z = (row - 1) * width
        for k in range(len(cuts) - 1):
            a, b = cuts[k], cuts[k + 1]
            # stagger the middle plank's joints so the three never end on one line
            if row == 1:
                a, b = (a if k == 0 else a + 0.35), (b if k == len(cuts) - 2 else b + 0.35)
            dz, dy = rng.uniform(-0.012, 0.012), rng.uniform(-0.008, 0.004)
            gap = rng.uniform(0.008, 0.02)
            mesh.box((a + rng.uniform(0.0, 0.03), y_top - PLANK + dy, z - width * 0.5 + gap + dz),
                     (b - rng.uniform(0.0, 0.03), y_top + dy, z + width * 0.5 - gap + dz), 0, WOOD)


def build():
    rng = random.Random(SEED)
    deck, ramp = Mesh(rng), Mesh(rng)
    under = -PLANK - BEARER              # the bearers' axis
    cap_y = under - BEARER - CAP + 0.02  # the caps' axis: bearers bite into them

    planks(deck, rng, DECK_FROM, DECK_TO, 0.0, TRESTLES)
    for z in (-BEARER_Z, BEARER_Z):
        deck.log((DECK_FROM - 0.15, under, z), (DECK_TO + 0.1, under, z), BEARER, FRAME, sides=6, rings=7)
    legs = []
    for x in TRESTLES:
        deck.log((x, cap_y, -LEG_Z - 0.22), (x, cap_y, LEG_Z + 0.22), CAP, FRAME, sides=6, rings=3)
        for side in (-1.0, 1.0):
            lean = rng.uniform(-0.04, 0.04)
            head = (x + lean, cap_y + CAP, side * LEG_Z)
            foot = (x - lean, -LEG_DOWN, side * (LEG_Z + LEG_SPLAY))
            deck.log(foot, head, LEG, FRAME, sides=6, rings=4)
            legs.append({"x": x, "z": side * (LEG_Z + LEG_SPLAY * 0.5), "radius": LEG, "top": cap_y, "bottom": -LEG_DOWN})
    for x in (DECK_FROM + 0.05, DECK_TO - 0.25):
        deck.log((x, cap_y, -END_POST_Z - 0.1), (x, cap_y, END_POST_Z + 0.1), CAP, FRAME, sides=6, rings=3)
        for side in (-1.0, 1.0):
            up = END_POST_UP + rng.uniform(-0.08, 0.1)
            deck.log((x + rng.uniform(-0.03, 0.03), -END_POST_DOWN, side * END_POST_Z), (x, up, side * END_POST_Z), END_POST, FRAME, sides=6, rings=4)
            legs.append({"x": x, "z": side * END_POST_Z, "radius": END_POST, "top": up, "bottom": -END_POST_DOWN})

    # The ramp, round its hinge at the origin, running along -x.
    planks(ramp, rng, -RAMP, 0.0, 0.0, ())
    for z in (-BEARER_Z, BEARER_Z):
        ramp.log((-RAMP + 0.1, under + 0.01, z), (0.05, under + 0.01, z), BEARER * 0.85, FRAME, sides=6, rings=4)
    for c in CLEATS:
        ramp.box((-c - 0.03, 0.0, -WIDTH * 0.5 + 0.04), (-c + 0.03, 0.025, WIDTH * 0.5 - 0.04), 2, FRAME)
    return deck, ramp, legs


def main():
    out = os.path.dirname(_HERE)
    deck, ramp, legs = build()
    name = "Footbridge"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    for part in ("Deck", "Ramp"):   # checked before anything is deleted
        clash = bpy.data.objects.get(part)
        if clash and clash not in kept:
            raise RuntimeError("An object called '%s' already exists in this Blender session; rename it first" % part)
    if old:
        for o in list(old.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    objects = [deck.to_object("Deck", mats, col), ramp.to_object("Ramp", mats, col)]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {"Deck": deck.triangles(), "Ramp": ramp.triangles()}
    thick = PLANK + BEARER * 2.0
    parts = {
        "version": 1, "overWater": OVER_WATER, "width": WIDTH, "triangles": triangles, "total": sum(triangles.values()),
        "deck": {"from": DECK_FROM, "to": DECK_TO, "thickness": thick},
        "ramp": {"hinge": DECK_FROM, "length": RAMP, "thickness": thick},
        "legs": legs,
    }
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"triangles": triangles, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("footbridge:", result)
