"""
The wilds lake shore (spec-area-1-wilds-lake-shore; look and brief: Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md):
the ancient standing stone (one slab, used five times: the stele and its drowned row), the night fishing cove's kit
(cold fire pit, log seat, rod on a forked stick, creel, fish trap, punt) and two drift logs. It also says where
every piece of the shore goes, the pack boulders, stones and ferns included.

Run headless:        blender -b -P build_lake_shore.py
or from a session:   runpy.run_path(r"...\\build_lake_shore.py", run_name="__main__")

Writes ../LakeShore.fbx (one object per mesh below), ../LakeShore.json (the parts file Area1Wilds reads) and
LakeShore.blend beside this script. This script is the only source of the sizes and of each piece's first pose.

Frame (Unity's, converted per vertex by the library): y up. Every mesh is modelled round its own origin: the slab
round its middle, everything else on the ground where it stands. Poses are world x and z, a yaw, and either a height
over the ground (`seat` "ground") or a world height (`seat` "level"). The ground's own shapes (inlet, shelf,
headland, beaches) are not here: they are the `shore` block of docs/World/Areas/area-001/wilds.json.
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
Mesh, materials, export, to_blender = (_LIB[n] for n in ("Mesh", "materials", "export", "to_blender"))
WOOD, FRAME, PALE, RUBBLE = _LIB["WOOD"], _LIB["FRAME"], _LIB["PALE"], _LIB["RUBBLE"]
# Own materials, after the library's: Area1Wilds maps every name to a project material.
CUT, INSCRIBED, ASH, CHARCOAL, WICKER = range(len(_LIB["MATERIALS"]), len(_LIB["MATERIALS"]) + 5)
OWN = (("Ls_CutStone", (0.62, 0.64, 0.66, 1.0)), ("Ls_Inscription", (0.5, 0.53, 0.52, 1.0)), ("Ls_Ash", (0.42, 0.41, 0.39, 1.0)),
       ("Ls_Charcoal", (0.06, 0.06, 0.06, 1.0)), ("Ls_Wicker", (0.55, 0.47, 0.3, 1.0)))
_LIB["TILE_OF"].update({CUT: 2.0, INSCRIBED: 2.0, ASH: 1.0, CHARCOAL: 0.5, WICKER: 0.5})   # box projection, metres per tile

# --- Build brief ----------------------------------------------------------------------------------
WATER = -2.0                              # the lake's level (world y)
SLAB = (2.4, 8.4, 1.2)                    # an ancient standing stone: width, height, thickness (module 1.2 m)
BAND = (1.0, 1.5)                         # the band of worn marks, over the slab's middle
STELE = (118.6, 16.2)                     # the stele, at the headland's foot
RUINS = (127.0, 148.0)                    # the row runs from the stele toward the ruins arch
ROW_STEP = 7.0                            # metres between two stones along the row
# Each stone: the height of its top over the water, then its lean (Unity euler x, y, z).
STONES = ((5.6, (14.0, 30.0, 9.0)), (3.2, (-8.0, 22.0, 12.0)), (2.1, (10.0, 41.0, -7.0)), (1.1, (-15.0, 15.0, -10.0)),
          (0.35, (20.0, 35.0, 14.0)))
PIT = 0.55                                # the fire ring's radius
SEAT = (1.8, 0.2)                         # the log seat: length, radius
ROD = (3.2, 0.55, 1.6)                    # a rod: length, the fork's height, how far behind the fork its butt lies
PUNT = (3.4, 1.0, 0.32)                   # length, beam, depth
TRAP = (0.9, 0.25, 0.1)                   # length, mouth radius, tail radius
DRIFT = {"DriftLogLong": (4.2, 0.17), "DriftLogShort": (2.6, 0.13)}
SEED = 5311

# Pack rocks (Editor/World/StreamLayout: half plan size and height at scale 1) and plants.
ROCK_E, ROCK_A = "SM_Small_Rock_E", "SM_Small_Rock_A"
STONE_A, STONE_C = "SM_smallStoneA_a1", "SM_smallStoneC_a1"
FERN, PLANT = "SM_EagleFern_S_01", "SM_EagleFern_M_01"


def tube(mesh, a, b, r0, r1, mat, sides=8, tile=1.0, smooth=True, caps=(True, True)):
    """A round piece from a to b whose radius runs from r0 to r1 (0: a point), box-mapped along its length."""
    ax = [b[i] - a[i] for i in range(3)]
    length = math.sqrt(sum(c * c for c in ax))
    ax = [c / length for c in ax]
    ref = (1.0, 0.0, 0.0) if abs(ax[0]) < 0.9 else (0.0, 0.0, 1.0)
    u = _LIB["norm"](_LIB["cross"](ax, ref))
    w = _LIB["cross"](ax, u)
    base = len(mesh.verts)
    for end, r in ((a, r0), (b, r1)):
        for s in range(sides):
            ang = 2.0 * math.pi * s / sides
            mesh.verts.append(to_blender([end[i] + (u[i] * math.cos(ang) + w[i] * math.sin(ang)) * max(r, 1e-4) for i in range(3)]))
    mid = to_blender([(a[i] + b[i]) * 0.5 for i in range(3)])

    def face(idx, uv):
        p = [mesh.verts[i] for i in idx]
        n = _LIB["_normal"](p[0], p[1], p[2])
        if sum(n[k] * (p[0][k] - mid[k]) for k in range(3)) < 0:
            idx.reverse()
            uv.reverse()
        mesh.faces.append(idx)
        mesh.uvs.append(uv)
        mesh.mats.append(mat)

    girth = 2.0 * math.pi * max(r0, r1)
    for s in range(sides):
        n = (s + 1) % sides
        face([base + s, base + n, base + sides + n, base + sides + s],
             [(s / sides * girth / tile, 0.0), ((s + 1) / sides * girth / tile, 0.0),
              ((s + 1) / sides * girth / tile, length / tile), (s / sides * girth / tile, length / tile)])
        mesh.smooth.append(smooth)
    for k, r in ((0, r0), (1, r1)):
        if not caps[k] or r <= 1e-3:
            continue
        face([base + k * sides + s for s in range(sides)],
             [(0.5 + r / tile * math.cos(2 * math.pi * s / sides), 0.5 + r / tile * math.sin(2 * math.pi * s / sides)) for s in range(sides)])
        mesh.smooth.append(False)


def slab(rng):
    """One piece of cut stone: sharp edges, flat faces, a band of worn marks across it."""
    m = Mesh(rng)
    hw, hh, ht = SLAB[0] * 0.5, SLAB[1] * 0.5, SLAB[2] * 0.5
    m.box((-hw, -hh, -ht), (hw, BAND[0], ht), 1, CUT, skip=((1, 1),), mode="stone")
    m.box((-hw, BAND[0], -ht), (hw, BAND[1], ht), 1, INSCRIBED, skip=((1, 0), (1, 1)), mode="stone")
    m.box((-hw, BAND[1], -ht), (hw, hh, ht), 1, CUT, skip=((1, 0),), mode="stone")
    return m


def fire_pit(rng):
    """A cold pit: ash and a few burnt ends. Its ring of stones is pack stones (layout)."""
    m = Mesh(rng)
    tube(m, (0.0, -0.02, 0.0), (0.0, 0.05, 0.0), PIT - 0.05, PIT - 0.22, ASH, sides=10, smooth=False, caps=(False, True))
    for i in range(5):
        a, r = rng.uniform(0.0, 2.0 * math.pi), rng.uniform(0.05, 0.25)
        d = rng.uniform(0.0, math.pi)
        c = (math.cos(a) * r, 0.065, math.sin(a) * r)
        half = rng.uniform(0.08, 0.16)
        tube(m, (c[0] - math.cos(d) * half, c[1], c[2] - math.sin(d) * half), (c[0] + math.cos(d) * half, c[1] + 0.01, c[2] + math.sin(d) * half),
             0.025, 0.018, CHARCOAL, sides=5, tile=0.5)
    return m


def log_seat(rng):
    m = Mesh(rng)
    half = SEAT[0] * 0.5
    m.log((-half, SEAT[1] - 0.03, 0.0), (half, SEAT[1] - 0.03, 0.0), SEAT[1], FRAME, sides=8, rings=4, wobble=0.015)
    return m


def rod(rng):
    """A peeled hazel rod propped on a forked stick. Origin: the stick's foot. The rod points along +z, out over the water."""
    m = Mesh(rng)
    fork = ROD[1]
    m.log((0.0, -0.25, 0.0), (0.0, fork - 0.06, 0.0), 0.022, FRAME, sides=5, rings=3, wobble=0.006)
    for side in (-1.0, 1.0):
        m.log((0.0, fork - 0.07, 0.0), (side * 0.07, fork + 0.09, 0.0), 0.014, FRAME, sides=5, rings=2, wobble=0.0)
    butt = (rng.uniform(-0.05, 0.05), 0.03, -ROD[2])
    rise = (fork - butt[1]) / ROD[2]
    reach = ROD[0] / math.sqrt(1.0 + rise * rise)
    tip = (butt[0] * 0.5, butt[1] + rise * reach, butt[2] + reach)
    tube(m, butt, tip, 0.017, 0.006, WOOD, sides=5, tile=2.0)
    return m


def creel(rng):
    """A wicker creel: a tapered basket with a lid, a carrying strap's loop on one side."""
    m = Mesh(rng)
    w, h, d = 0.42, 0.28, 0.26

    def taper(c):
        k = 0.82 + 0.18 * (c[1] / h)
        return [c[0] * k, c[1], c[2] * k]
    m.box((-w * 0.5, 0.0, -d * 0.5), (w * 0.5, h, d * 0.5), 0, WICKER, skew=taper, mode="stone")
    m.box((-w * 0.5 - 0.015, h, -d * 0.5 - 0.015), (w * 0.5 + 0.015, h + 0.035, d * 0.5 + 0.015), 0, WICKER, mode="stone")
    m.ring((0.0, h + 0.02, d * 0.5 + 0.05), 0.07, 0.012, _LIB["ROPE"], segs=8, sides=4)
    return m


def fish_trap(rng):
    """A wicker fish trap lying on its side along x: a long basket open at the wide end, with hoops."""
    m = Mesh(rng)
    length, r0, r1 = TRAP
    y = r0 * 0.9
    tube(m, (-length * 0.5, y, 0.0), (length * 0.5, y - (r0 - r1) * 0.5, 0.0), r0, r1, WICKER, sides=9, tile=0.5, caps=(False, True))
    # the funnel inside the mouth, seen from the open end
    tube(m, (-length * 0.5, y, 0.0), (-length * 0.5 + 0.3, y, 0.0), r0 * 0.96, 0.05, WICKER, sides=9, tile=0.5, caps=(False, False))
    return m


def punt(rng):
    """A small flat-bottomed plank punt, pulled up on the gravel. Along x; origin under its middle."""
    m = Mesh(rng)
    half, beam, depth = PUNT[0] * 0.5, PUNT[1] * 0.5, PUNT[2]
    rake = 0.45
    for row in range(4):   # bottom boards, a hand off the ground on two bearers' worth of rocker
        z0, z1 = -beam + row * beam * 0.5, -beam + (row + 1) * beam * 0.5
        m.box((-half + rake, 0.03, z0 + 0.006), (half - rake, 0.06, z1 - 0.006), 0, WOOD)
    for side in (-1.0, 1.0):
        for k, (y0, y1) in enumerate(((0.03, 0.03 + depth * 0.5), (0.03 + depth * 0.5 + 0.004, 0.03 + depth))):
            out = 0.03 * k
            m.framed((0.0, (y0 + y1) * 0.5, side * (beam + 0.012 + out)), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0),
                     (half - rake * (0.55 - 0.45 * k), (y1 - y0) * 0.5, 0.014), 0, WOOD)
    for end in (-1.0, 1.0):   # raked ends
        ax = _LIB["norm"]((end * rake, depth, 0.0))
        az = (0.0, 0.0, 1.0)
        ay = _LIB["cross"](az, ax)
        m.framed((end * (half - rake * 0.5), 0.03 + depth * 0.5, 0.0), ax, ay, az,
                 (math.hypot(rake, depth) * 0.5, 0.014, beam + 0.02), 2, WOOD)
    m.box((-0.2, 0.03 + depth * 0.62, -beam), (0.0, 0.03 + depth * 0.62 + 0.03, beam), 2, FRAME)          # the thwart
    for x in (-half * 0.5, half * 0.5):
        m.box((x - 0.03, 0.06, -beam + 0.01), (x + 0.03, 0.1, beam - 0.01), 2, FRAME)                        # floor ribs
    tube(m, (-half + 0.3, 0.12, -0.1), (half * 0.6, 0.16, 0.22), 0.022, 0.018, FRAME, sides=5, tile=2.0)   # the pole, laid inside
    return m


def drift_log(rng, length, radius):
    """A stranded trunk, bleached, with two broken stubs. Along x; origin under its middle."""
    m = Mesh(rng)
    half = length * 0.5
    m.log((-half, radius * 0.8, 0.0), (half, radius * 0.7, rng.uniform(-0.15, 0.15)), radius, PALE, sides=7, rings=6, wobble=0.035)
    for x, turn in ((-half * 0.35, 1.0), (half * 0.4, -1.0)):
        tube(m, (x, radius * 0.9, 0.0), (x + rng.uniform(-0.1, 0.1), radius * 0.9 + rng.uniform(0.2, 0.35), turn * rng.uniform(0.25, 0.45)),
             radius * 0.4, radius * 0.22, PALE, sides=5, tile=2.0)
    return m


# --- Where everything goes --------------------------------------------------------------------------
def rock(prefab, dx, dz, scale, yaw, sunk=0.25, collides=True):
    return {"prefab": prefab, "dx": round(dx, 2), "dz": round(dz, 2), "scale": round(scale, 2), "yaw": round(yaw, 1), "sunk": sunk, "collides": collides}


def boulders(rng, name, at, rocks, stones):
    """A group of pack boulders with small stones round them. `rocks`: (prefab, world x, world z, scale)."""
    out = [rock(p, x - at[0], z - at[1], s, rng.uniform(0.0, 360.0)) for p, x, z, s in rocks]
    for _ in range(stones):
        _, x, z, _ = rocks[rng.randrange(len(rocks))]
        a, r = rng.uniform(0.0, 2.0 * math.pi), rng.uniform(1.3, 2.6)
        out.append(rock(rng.choice((STONE_A, STONE_C)), x + math.cos(a) * r - at[0], z + math.sin(a) * r - at[1],
                        rng.uniform(1.4, 2.6), rng.uniform(0.0, 360.0), sunk=round(rng.uniform(0.3, 0.5), 2), collides=False))
    return {"site": "Shore", "name": name, "x": at[0], "z": at[1], "yaw": 0.0, "seat": "ground", "y": 0.0, "rocks": out}


def ferns(rng, name, x0, x1, z0, z1, count):
    at = ((x0 + x1) * 0.5, (z0 + z1) * 0.5)
    plants = []
    for i in range(count):
        plants.append({"prefab": PLANT if i % 4 == 3 else FERN, "dx": round(rng.uniform(x0, x1) - at[0], 2), "dz": round(rng.uniform(z0, z1) - at[1], 2),
                       "scale": round(rng.uniform(0.9, 1.4), 2), "yaw": round(rng.uniform(0.0, 360.0), 1), "lift": 0.0})
    return {"site": "Shore", "name": name, "x": at[0], "z": at[1], "yaw": 0.0, "seat": "ground", "y": 0.0, "plants": plants}


def layout(rng):
    pieces = []
    # The stele and its row: on the bearing of the ruins, each stone lower and leaning its own way.
    dx, dz = RUINS[0] - STELE[0], RUINS[1] - STELE[1]
    length = math.hypot(dx, dz)
    half_w, half_h, half_t = SLAB[0] * 0.5, SLAB[1] * 0.5, SLAB[2] * 0.5
    for i, (over, euler) in enumerate(STONES):
        x, z = STELE[0] + dx / length * ROW_STEP * i, STELE[1] + dz / length * ROW_STEP * i
        # how high the leaning slab's top corner stands over its middle (Unity applies z, then x, then y)
        ex, ez = math.radians(euler[0]), math.radians(euler[2])
        up = (abs(-math.sin(ez) * math.cos(ex)) * half_w + abs(math.cos(ez) * math.cos(ex)) * half_h + abs(math.sin(ex)) * half_t)
        pieces.append({"site": "Stele", "name": "Stele" if i == 0 else "RowStone%d" % i, "x": round(x, 2), "z": round(z, 2), "yaw": euler[1],
                       "pitch": euler[0], "roll": euler[2], "seat": "level", "y": round(WATER + over - up, 2),
                       "meshes": [{"name": "Slab", "bake": "notWalkable", "collider": "box"}]})

    def kit(name, mesh, x, z, yaw, bake="ignore", collider="none", seat="ground", y=0.0, plants=None):
        p = {"site": "FishingSpot", "name": name, "x": x, "z": z, "yaw": yaw, "seat": seat, "y": y,
             "meshes": [{"name": mesh, "bake": bake, "collider": collider}]}
        if plants:
            p["plants"] = plants
        pieces.append(p)

    kit("FirePit", "FirePit", 108.6, 11.2, 20.0)
    pieces[-1]["rocks"] = [rock(STONE_A if i % 2 else STONE_C, math.cos(2.0 * math.pi * i / 8.0) * (PIT + rng.uniform(-0.03, 0.05)),
                                math.sin(2.0 * math.pi * i / 8.0) * (PIT + rng.uniform(-0.03, 0.05)), rng.uniform(0.95, 1.3), rng.uniform(0.0, 360.0),
                                sunk=0.3, collides=False) for i in range(8)]
    kit("LogSeat", "LogSeat", 107.3, 10.2, 30.0, bake="notWalkable", collider="box")
    kit("RodWest", "Rod", 108.2, 13.2, -8.0)
    kit("RodEast", "Rod", 110.0, 13.3, 6.0)
    kit("Creel", "Creel", 110.2, 11.0, 65.0)
    kit("FishTrap", "FishTrap", 105.2, 12.4, 35.0, seat="level", y=WATER - 0.33)
    # The punt, hidden under cut greenery: tall ferns laid over it.
    cover = [{"prefab": PLANT if i % 2 else FERN, "dx": round(-1.3 + i * 0.52 + rng.uniform(-0.1, 0.1), 2), "dz": round(rng.uniform(-0.3, 0.3), 2),
              "scale": round(rng.uniform(1.0, 1.3), 2), "yaw": round(rng.uniform(0.0, 360.0), 1), "lift": round(PUNT[2] * rng.uniform(0.5, 0.9), 2)}
             for i in range(6)]
    kit("Punt", "Punt", 111.2, 9.95, 4.0, bake="notWalkable", collider="box", plants=cover)

    pieces.append(boulders(rng, "Boulders_HeadlandFoot", (120.4, 15.5), ((ROCK_E, 116.2, 14.6, 1.2), (ROCK_A, 123.4, 14.8, 1.5), (ROCK_E, 121.8, 15.6, 0.9)), 5))
    pieces.append(boulders(rng, "Boulders_Crest", (122.3, 10.6), ((ROCK_A, 122.3, 10.6, 0.9),), 1))
    pieces.append(boulders(rng, "Boulders_CoveBank", (110.0, 8.4), ((ROCK_E, 110.6, 6.2, 1.0), (ROCK_A, 105.6, 7.6, 1.1)), 3))
    pieces.append(boulders(rng, "Boulders_MouthWest", (93.5, 10.9), ((ROCK_E, 94.0, 8.6, 1.1), (ROCK_A, 93.0, 13.2, 1.0)), 4))
    pieces.append(boulders(rng, "Boulders_MouthEast", (104.4, 9.6), ((ROCK_E, 104.9, 13.9, 0.8), (ROCK_A, 103.9, 5.4, 0.9)), 4))
    pieces.append(boulders(rng, "Boulders_BankWest", (86.6, 12.6), ((ROCK_E, 85.4, 9.2, 1.0),), 3))
    pieces.append(boulders(rng, "Boulders_BankEast", (131.3, 16.7), ((ROCK_A, 131.0, 15.2, 1.2), (ROCK_E, 136.2, 19.6, 1.1), (ROCK_E, 126.6, 15.4, 0.9)), 5))
    pieces.append(ferns(rng, "Ferns_West", 86.0, 95.0, 4.0, 10.0, 7))
    pieces.append(ferns(rng, "Ferns_Cove", 104.5, 114.5, 6.2, 8.4, 8))
    pieces.append(ferns(rng, "Ferns_Headland", 115.5, 126.5, 2.5, 8.0, 7))
    pieces.append(ferns(rng, "Ferns_East", 127.0, 138.0, 9.5, 15.5, 7))
    for name, mesh, x, z, yaw in (("Driftwood_West", "DriftLogLong", 90.6, 12.5, 62.0), ("Driftwood_Point", "DriftLogShort", 115.4, 14.3, -28.0)):
        pieces.append({"site": "Shore", "name": name, "x": x, "z": z, "yaw": yaw, "seat": "level", "y": WATER - 0.08,
                       "meshes": [{"name": mesh, "bake": "ignore", "collider": "none"}]})
    return pieces


def own_materials():
    out = []
    for name, tint in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = tint
            bsdf.inputs["Roughness"].default_value = 0.9
        out.append(m)
    return out


def main():
    out = os.path.dirname(_HERE)
    rng = random.Random(SEED)
    meshes = {"Slab": slab(rng), "FirePit": fire_pit(rng), "LogSeat": log_seat(rng), "Rod": rod(rng), "Creel": creel(rng),
              "FishTrap": fish_trap(rng), "Punt": punt(rng)}
    for name, (length, radius) in DRIFT.items():
        meshes[name] = drift_log(rng, length, radius)
    pieces = layout(random.Random(SEED + 1))

    name = "LakeShore"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    for part in meshes:   # checked before anything is deleted
        clash = bpy.data.objects.get(part)
        if clash and clash not in kept:
            raise RuntimeError("An object called '%s' already exists in this Blender session; rename it first" % part)
    if old:
        for o in list(old.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    mats = materials() + own_materials()
    objects = [m.to_object(part, mats, col) for part, m in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: m.triangles() for part, m in meshes.items()}
    used = sum(triangles[m["name"]] for p in pieces for m in p.get("meshes", ()))
    parts = {
        "version": 1, "model": name + ".fbx", "water": WATER, "triangles": triangles, "total": used,
        "boxes": {"Slab": {"centre": [0.0, 0.0, 0.0], "size": list(SLAB)},
                  "LogSeat": {"centre": [0.0, SEAT[1], 0.0], "size": [SEAT[0], SEAT[1] * 2.0, SEAT[1] * 2.0]},
                  "Punt": {"centre": [0.0, PUNT[2] * 0.5 + 0.03, 0.0], "size": [PUNT[0], PUNT[2], PUNT[1]]}},
        "row": {"from": list(STELE), "toward": list(RUINS), "step": ROW_STEP},
        "pieces": pieces,
    }
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"triangles": triangles, "total": used, "pieces": len(pieces)}


if __name__ == "__main__":
    result = main()
    print("lake shore:", result)
