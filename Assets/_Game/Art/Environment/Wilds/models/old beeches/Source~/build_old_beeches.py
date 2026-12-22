"""
The Old Beeches' own trees (spec-area-1-design-old-beeches; look and brief: Art/Environment/Wilds/OLD_BEECHES_CONCEPTS.md):
three tall beeches with a trunk bare to about 11 m, made from the Hivemind pack's scanned beeches by taking off every
branch that leaves the trunk lower down, with spreading roots and a skin of moss on the lower trunk added. The pack's
files are read, never written. build_beech_finds.py uses this script's functions for the fallen giant and the split beech.

Run headless:   blender -b -P build_old_beeches.py            (add  -- preview.png  for a picture of the trees side by side)
Writes ../OldBeeches.fbx (OldBeech_<A|B|C>_LOD<n>, metres, y up, foot on 0) and ../OldBeeches.json (height, crown, faces).
OldBeechBuilder (Tools/World/Build Area 1 Old Beeches) makes the terrain tree prefabs from them.

How a branch is found: each piece of bark, twig or leaf card of the nearest detail level hangs on the piece it lies
closest to, back to the trunk; the height where that chain leaves the trunk decides. Farther levels follow the nearest one.
"""
import collections
import heapq
import json
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree

_HERE = os.path.dirname(os.path.abspath(__file__))
_PACK = os.path.abspath(os.path.join(_HERE, *[".."] * 7, "Hivemind"))
_TOMB = os.path.join(_PACK, "CaveOfHiddenTomb", "HDRP (Default)", "Art", "Assets", "Scanned_Foliage", "Foliage", "EuropeanBeech", "Meshes")
_VILLAGE = os.path.join(_PACK, "HDRP(Default)", "MedievalFantasyVillage", "Art", "Scanned_Foliage", "Objects", "Foliage", "EuropeanBeech")
# name, source, bare up to (metres on the source), scale across, scale up, radius of the trunk at breast height
TREES = (("A", os.path.join(_TOMB, "SM_EuropeanBeech_XL_01.fbx"), 10.2, 1.08, 1.10, 0.56),
         ("B", os.path.join(_TOMB, "SM_EuropeanBeech_XL_03.fbx"), 9.4, 1.20, 1.18, 0.50),
         ("C", os.path.join(_VILLAGE, "SM_EuropeanBeech_L_03.fbx"), 6.8, 1.75, 1.60, 0.44))
THICK_TO = 16.0   # metres up to which a trunk is thickened, less and less
SEED = 7526
BARK_TILE = {"A": 1.8, "B": 1.1, "C": 1.4}   # metres the bark texture covers on each trunk
MOSS_TO = 4.0     # height the moss texture stands for (T_Wilds_TrunkMoss: solid at its foot, gone at its top)
# roots: count, length; moss: how much lower it ends on the side away from the wet, metres, and everywhere
DRESS = {"A": (7, 2.5, 1.9, 0.5), "B": (6, 2.9, 2.6, 0.0), "C": (5, 1.8, 1.6, 1.2)}
FOOT = 1.4        # below this everything stays: roots, moss, the foot's bark


def pieces(me):
    """Piece number of every vertex; vertices at one place count as joined."""
    parent = list(range(len(me.vertices)))

    def top(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    seen = {}
    for v in me.vertices:
        k = tuple(round(c, 3) for c in v.co)
        if k in seen:
            parent[top(v.index)] = top(seen[k])
        else:
            seen[k] = v.index
    for e in me.edges:
        parent[top(e.vertices[0])] = top(e.vertices[1])
    return [top(i) for i in range(len(parent))]


def low_pieces(me, bare):
    """(piece of every vertex, pieces to take off) of the nearest level."""
    of = pieces(me)
    members = collections.defaultdict(list)
    for i, k in enumerate(of):
        members[k].append(i)
    trunk = max(members, key=lambda k: max(me.vertices[i].co.z for i in members[k]) - min(me.vertices[i].co.z for i in members[k]))
    # points on the vertices and in the middle of faces, so that a card finds the twig it crosses
    points = [(v.co.copy(), of[v.index]) for v in me.vertices]
    points += [(p.center.copy(), of[p.vertices[0]]) for p in me.polygons]
    tree = KDTree(len(points))
    for i, (co, _) in enumerate(points):
        tree.insert(co, i)
    tree.balance()
    links = collections.defaultdict(dict)     # piece → {piece: (distance, height)}
    for co, k in points:
        for other, j, d in tree.find_n(co, 40):
            q = points[j][1]
            if q != k and d < links[k].get(q, (9e9,))[0]:
                links[k][q] = (d, co.z)
                if d < links[q].get(k, (9e9,))[0]:
                    links[q][k] = (d, co.z)
    leaves_at, heap = {trunk: None}, [(d, q, trunk, z) for q, (d, z) in links[trunk].items()]
    heapq.heapify(heap)
    while heap:
        d, k, by, z = heapq.heappop(heap)
        if k in leaves_at:
            continue
        leaves_at[k] = z if by == trunk else leaves_at[by]
        for q, (e, y) in links[k].items():
            if q not in leaves_at:
                heapq.heappush(heap, (e, q, k, y))
    low = set()
    for k, idx in members.items():
        if k == trunk or max(me.vertices[i].co.z for i in idx) < FOOT:
            continue
        z = leaves_at.get(k, min(me.vertices[i].co.z for i in idx))
        middle = sum(me.vertices[i].co.z for i in idx) / len(idx)
        if z < bare or middle < bare - 1.0:   # a high branch that hangs down over the bare trunk goes too
            low.add(k)
    print("   pieces", len(members), "off", len(low), "not reached", len(members) - len(leaves_at))
    return of, low, trunk


def strip(o, gone):
    """Takes off the pieces that `gone` says yes to."""
    of = pieces(o.data)
    members = collections.defaultdict(list)
    for i, k in enumerate(of):
        members[k].append(i)
    off = {i for k, idx in members.items() if gone([o.data.vertices[i].co for i in idx]) for i in idx}
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in off], context='VERTS')
    bm.to_mesh(o.data)
    bm.free()


def trunk_line(points):
    """[(height, x, y, radius)] of a trunk every half metre: the middle and mean radius of its bark."""
    rows, z, top = [], 0.75, max(p.z for p in points)
    while z < top:
        ring = [p for p in points if abs(p.z - z) < 0.5]
        if len(ring) >= 6:
            x = (min(p.x for p in ring) + max(p.x for p in ring)) / 2
            y = (min(p.y for p in ring) + max(p.y for p in ring)) / 2
            rows.append((z, x, y, sum(math.hypot(p.x - x, p.y - y) for p in ring) / len(ring)))
        z += 0.5
    return rows


def at_height(rows, z):
    if z <= rows[0][0]:
        return rows[0][1:]
    for a, b in zip(rows, rows[1:]):
        if z <= b[0]:
            t = (z - a[0]) / (b[0] - a[0])
            return [a[k] + (b[k] - a[k]) * t for k in (1, 2, 3)]
    return rows[-1][1:]


def thicken(o, rows, radius):
    """Pushes the bark outwards; what grows out of the trunk moves along by the same amount, so nothing comes loose."""
    grown = radius / at_height(rows, 1.4)[2]
    for v in o.data.vertices:
        if v.co.z > THICK_TO:
            continue
        x, y, thick = at_height(rows, v.co.z)
        d = math.hypot(v.co.x - x, v.co.y - y)
        if d < 1e-4:
            continue
        t = max(0.0, min(1.0, v.co.z / THICK_TO))
        push = (grown - 1) * (1 - t * t * (3 - 2 * t) * 0.9 - 0.1 * t) * min(d, thick) / d
        v.co.x += (v.co.x - x) * push
        v.co.y += (v.co.y - y) * push


def layers(bm):
    """The mesh's first texture layout and its vertex colour (black: the pack's shader keeps it still in the wind)."""
    return bm.loops.layers.uv[0], bm.loops.layers.color[0] if bm.loops.layers.color else None


def slot(o, name):
    """Number of the material called `name` on `o`, added when missing."""
    for i, m in enumerate(o.data.materials):
        if m and m.name.split(".")[0] == name:
            return i
    o.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name))
    return len(o.data.materials) - 1


def bark_slot(o):
    return next(i for i, m in enumerate(o.data.materials) if m and "Bark" in m.name)


def skin_tube(bm, path, radii, sides, mat, tile, start=0.0, flat=1.0, lift=0.0, moss=None):
    """
    A bark tube through `path` (z up), pointed where the radius is 0. `moss` = (material, height at the start, height at the
    end): a second skin over its upper half, `lift` metres off it, those heights picking how much of it is covered.
    """
    uv, colour = layers(bm)
    rings, run = [], start
    for i, p in enumerate(path):
        a, b = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]
        ax = (b - a).normalized()
        side = Vector((0, 0, 1)).cross(ax).normalized() if abs(ax.z) < 0.98 else Vector((1, 0, 0))
        up = ax.cross(side)
        if i:
            run += (p - path[i - 1]).length
        rings.append((p, side, up, run, radii[i]))

    def lay(add, first, last, material, put):
        rows = [[bm.verts.new(p + (side * math.cos(2 * math.pi * k / sides) + up * math.sin(2 * math.pi * k / sides) * flat) * (r + add if r > 0 else 0.004))
                 for k in range(first, last + 1)] for p, side, up, _, r in rings]
        for i in range(len(rows) - 1):
            for k in range(last - first):
                f = bm.faces.new((rows[i][k], rows[i][k + 1], rows[i + 1][k + 1], rows[i + 1][k]))
                f.material_index, f.smooth = material, True
                for l, (row, q) in zip(f.loops, ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))):
                    l[uv].uv = put((first + q) / sides, row)
                    if colour:
                        l[colour] = (0, 0, 0, 1)
                f.normal_update()
                c = f.calc_center_median() - (rings[i][0] + rings[i + 1][0]) / 2
                if f.normal.dot(c) < 0:
                    f.normal_flip()
    around = max(1, round(2 * math.pi * max(radii) / tile))
    lay(0.0, 0, sides, mat, lambda t, row: (t * around, rings[row][3] / tile))
    if moss:
        total = max(1e-3, rings[-1][3] - start)
        lay(lift, 0, sides // 2, moss[0], lambda t, row: (rings[row][3] / MOSS_TO + t, (moss[1] + (moss[2] - moss[1]) * (rings[row][3] - start) / total) / MOSS_TO))


def roots(o, count, length, sides, rng, tile, high):
    """Long roots over the ground, thick and joined to the foot, their ends going into the soil; the first ones fork."""
    vs = [v.co for v in o.data.vertices if 0.15 < v.co.z < 0.7 and math.hypot(v.co.x, v.co.y) < 1.6]
    bark, green = bark_slot(o), slot(o, "OB_Moss")
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for i in range(count):
        a = 2 * math.pi * (i + rng.uniform(-0.3, 0.3)) / count
        near = [math.hypot(v.x, v.y) for v in vs if math.cos(math.atan2(v.y, v.x) - a) > 0.93]
        foot = sorted(near)[len(near) // 2] if near else 0.6
        reach, thick, sway = length * rng.uniform(0.7, 1.15), rng.uniform(0.15, 0.21), rng.uniform(-0.5, 0.5)
        green_to = rng.uniform(0.6, 1.6)   # every draw is made at every detail level, or the roots would jump as they switch
        turned = rng.choice((-1, 1)) if i % 2 == 0 else 1

        def at(d, z):   # d metres out from the bark, winding a little
            t = d / reach
            b = a + sway * t * t + 0.10 * math.sin(d * 4.2 + i)
            r = foot + d
            return Vector((math.cos(b) * r, math.sin(b) * r, z))
        line = [at(-0.45 * foot, 0.62), at(0.02, 0.3), at(0.3 * reach, 0.12), at(0.55 * reach, 0.05), at(0.8 * reach, 0.0), at(reach, -0.16)]
        wide = [thick * k for k in (1.15, 1.0, 0.72, 0.5, 0.34, 0.0)]
        if high > 0:
            line, wide = [line[0], line[1], line[3], line[5]], [wide[0], wide[1], wide[3], 0.0]
        skin_tube(bm, line, wide, sides, bark, tile, flat=0.85, lift=0.012, moss=(green, green_to, 3.6) if high < 2 else None)
        if high == 0 and i % 2 == 0:
            p, q = line[2], line[3]
            out = (q - p).normalized()
            turn = Vector((-out.y, out.x, 0)) * turned
            fork = [p - Vector((0, 0, 0.03)), p + out * 0.45 + turn * 0.2 - Vector((0, 0, 0.05)), p + out * 0.8 + turn * 0.55 - Vector((0, 0, 0.12)), p + out * 1.0 + turn * 0.95 - Vector((0, 0, 0.3))]
            skin_tube(bm, fork, [thick * k for k in (0.5, 0.42, 0.28, 0.0)], max(4, sides - 2), bark, tile, flat=0.85)
    bm.to_mesh(o.data)
    bm.free()


def moss(o, wet, less, everywhere, out=0.012, within=1.7):
    """
    A second skin over the bark up to MOSS_TO metres: its texture is solid at the foot and torn to nothing at the top. It
    ends `less` metres lower on the side away from angle `wet`, and `everywhere` metres lower all round.
    """
    bark, green = bark_slot(o), slot(o, "OB_Moss")
    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv, colour = layers(bm)
    bm.normal_update()
    skin = {}
    for f in list(bm.faces):
        if f.material_index != bark or max(v.co.z for v in f.verts) > MOSS_TO + 2.5 or min(v.co.z for v in f.verts) > MOSS_TO or any(math.hypot(v.co.x, v.co.y) > within for v in f.verts):
            continue
        c = f.calc_center_median()
        if f.normal.x * c.x + f.normal.y * c.y < 0 and f.normal.z < 0.3:
            continue
        verts = []
        for v in f.verts:
            if v not in skin:
                skin[v] = bm.verts.new(v.co + v.normal * out)
            verts.append(skin[v])
        try:
            g = bm.faces.new(verts)
        except ValueError:
            continue
        g.material_index, g.smooth = green, True
        first = math.atan2(c.y, c.x)
        for l in g.loops:
            p = l.vert.co
            a = math.atan2(p.y, p.x)
            a += 2 * math.pi * round((first - a) / (2 * math.pi))
            drop = everywhere + less * (0.5 - 0.5 * math.cos(a - wet))
            l[uv].uv = (a / (2 * math.pi), (max(0.0, p.z) + drop) / MOSS_TO)
            if colour:
                l[colour] = (0, 0, 0, 1)
    bm.to_mesh(o.data)
    bm.free()


def make(name, source, bare, across, up, radius, dressed=True):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=source)
    new = [o for o in bpy.data.objects if o not in before]
    levels = sorted((o for o in new if o.type == 'MESH'), key=lambda o: o.name)
    for o in levels:
        m = o.matrix_world.copy()
        o.parent = None
        o.data.transform(m)
        o.matrix_world = Matrix.Identity(4)
    for o in new:
        if o not in levels:
            bpy.data.objects.remove(o)
    first = levels[0]
    of, low, trunk = low_pieces(first.data, bare)
    near = KDTree(len(first.data.vertices))
    for v in first.data.vertices:
        near.insert(v.co, v.index)
    near.balance()

    def gone(points):
        zs = [p.z for p in points]
        if max(zs) - min(zs) > 8 and min(zs) < 1:
            return False                      # the trunk itself
        if max(zs) < FOOT:
            return False
        votes = [of[near.find(p)[1]] for p in points]
        return sum(k in low for k in votes) * 2 > len(votes) or (sum(zs) / len(zs) < bare - 1.0 and not all(k == trunk for k in votes))

    size = Matrix.Diagonal((across, across, up, 1))
    rows = trunk_line([size @ v.co for v in first.data.vertices if of[v.index] == trunk])
    out = []
    for n, o in enumerate(levels):
        strip(o, gone)
        o.data.transform(size)
        thicken(o, rows, radius)
        o.name = o.data.name = f"OldBeech_{name}_LOD{n}"
        out.append(o)
    vs = [v.co for v in out[0].data.vertices]
    foot = [v for v in vs if 1.0 < v.z < 1.8]
    c = Vector((sum(v.x for v in foot) / len(foot), sum(v.y for v in foot) / len(foot), 0))
    for o in out:
        o.data.transform(Matrix.Translation(-c))
    count, length, less, everywhere = DRESS[name]
    for n, o in enumerate(out[:3] if dressed else []):   # farther off neither is seen
        moss(o, 1.1 + ord(name), less, everywhere)
        roots(o, count, length, (8, 5, 4)[n], random.Random(SEED + ord(name)), BARK_TILE[name], n)
    vs = [v.co for v in out[0].data.vertices]
    ring = [math.hypot(v.x, v.y) for v in vs if 1.8 < v.z < 3.0]
    crown = [(max(v.x for v in vs) - min(v.x for v in vs)) / 4 + (max(v.y for v in vs) - min(v.y for v in vs)) / 4]
    clear = [v.z for v in vs if v.z > FOOT * up and math.hypot(v.x, v.y) > 2.2]
    info = {"top": round(max(v.z for v in vs), 1), "crown": round(crown[0], 1), "trunk_radius": round(sorted(ring)[len(ring) // 2], 2),
            "first_branch": round(min(clear), 1), "triangles": [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in out]}
    print(name, info)
    return out, info


def export(objects, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'},
                             mesh_smooth_type='OFF', use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_tspace=False)


def preview(trees, path):
    for n, levels in enumerate(trees):
        for k, o in enumerate(levels):
            o.location.x = n * 17 + (55 if k == len(levels) - 1 else 0)
            o.hide_render = k not in (0, len(levels) - 1)
    sc = bpy.context.scene
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type, cam.data.ortho_scale, cam.data.clip_end = 'ORTHO', 112, 1000
    cam.location, cam.rotation_euler = (45, -200, 14), (math.pi / 2, 0, 0)
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light, sc.display.shading.color_type, sc.display.shading.single_color = 'STUDIO', 'SINGLE', (.45, .4, .35)
    sc.world = bpy.data.worlds.new('w')
    sc.display.shading.background_type, sc.display.shading.background_color = 'VIEWPORT', (.85, .88, .9)
    sc.render.resolution_x, sc.render.resolution_y, sc.render.filepath = 1900, 560, path
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    trees, about = [], {}
    for name, *how in TREES:
        levels, about[f"Wood_OldBeech_{name}"] = make(name, *how)
        trees.append(levels)
    out = os.path.dirname(_HERE)
    export([o for t in trees for o in t], os.path.join(out, "OldBeeches.fbx"))
    with open(os.path.join(out, "OldBeeches.json"), "w", newline="\n") as f:
        json.dump(about, f, indent=2)
        f.write("\n")
    if "--" in sys.argv:
        preview(trees, sys.argv[sys.argv.index("--") + 1])


if __name__ == "__main__":
    main()
