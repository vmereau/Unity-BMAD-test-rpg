"""
What lies and stands among the Old Beeches besides their trees (spec-area-1-design-old-beeches; look and brief:
Art/Environment/Wilds/OLD_BEECHES_CONCEPTS.md): a fallen giant (19 m of trunk torn out with its root plate), the split
beech (a giant parted by lightning, both halves standing), a large mossy boulder, and the hunter's snares: set, sprung and
empty, and gone, stakes and all.

Run headless:   blender -b -P build_beech_finds.py
Writes ../BeechFinds.fbx (<Name>_LOD<n>, metres, foot on 0) and ../BeechFinds.json (their colliders, y up, as Unity sees
them). This script is the only source of the sizes; OldBeechBuilder makes the prefabs. The trunks are the ones of
build_old_beeches.py, the root plate is the felling's (build_felling.py) made larger. Pack files are read, never written.
"""
import json
import math
import os
import random
import runpy

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree

_HERE = os.path.dirname(os.path.abspath(__file__))
_B = runpy.run_path(os.path.join(_HERE, "build_old_beeches.py"), run_name="beech_lib")
_F = runpy.run_path(os.path.join(_HERE, "..", "..", "felling", "Source~", "build_felling.py"), run_name="felling_lib")
Mesh, path_tube, lump, face = _F["Mesh"], _F["path_tube"], _F["lump"], _F["face"]
_ROCK = os.path.join(_B["_VILLAGE"], *[".."] * 4, "Meshes", "SM_bigRockA_a1.fbx")
SEED = 7526
GIANT = 19.0        # metres of trunk left on the fallen giant
PLATE = 1.45        # the felling's root plate, this much larger
LIMB = 2.4          # how far its broken limbs reach from the trunk
SPLIT_FROM = 1.0    # height the lightning stopped at
PART = 0.15         # metres each half leans out per metre of height
BOULDER = 1.65


def unity(p):
    return [round(-p[0], 3), round(p[2], 3), round(-p[1], 3)]


def capsule(a, b, r):
    return {"a": unity(a), "b": unity(b), "r": round(r, 3)}


def ramp(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def members(me):
    out = {}
    for i, k in enumerate(_B["pieces"](me)):
        out.setdefault(k, []).append(i)
    return out


def the_trunk(o):
    m = members(o.data)
    vs = o.data.vertices
    return max(m, key=lambda k: max(vs[i].co.z for i in m[k]) - min(vs[i].co.z for i in m[k])), m


def keep(o, wanted):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in wanted], context='VERTS')
    bm.to_mesh(o.data)
    bm.free()


def close_ends(bm, reach):
    """Draws every open end of a tube to a torn point, so nobody looks into it; its length comes from where it is, the same at every detail level."""
    bmesh.ops.remove_doubles(bm, verts=list({v for e in bm.edges if e.is_boundary for v in e.verts}), dist=0.0005)
    left = {e for e in bm.edges if e.is_boundary}
    uv = bm.loops.layers.uv[0]
    while left:
        loop, todo = set(), [left.pop()]
        while todo:
            e = todo.pop()
            loop.add(e)
            for v in e.verts:
                for q in v.link_edges:
                    if q in left:
                        left.discard(q)
                        todo.append(q)
        verts = {v for e in loop for v in e.verts}
        if len(verts) < 3:
            continue
        mid = sum((v.co for v in verts), Vector()) / len(verts)
        size = max((v.co - mid).length for v in verts)
        body = sum((f.calc_center_median() for e in loop for f in e.link_faces), Vector()) / max(1, sum(len(e.link_faces) for e in loop))
        out = (mid - body).normalized() if (mid - body).length > 1e-4 else Vector((0, 0, 1))
        tip = bm.verts.new(mid + out * min(reach, size * (1.3 + 0.5 * math.sin(mid.x * 1.7 + mid.y * 2.3))))
        for e in loop:
            old = e.link_faces[0]
            try:
                f = bm.faces.new((e.verts[0], e.verts[1], tip))
            except ValueError:
                continue
            f.material_index, f.smooth = old.material_index, False
            f.normal_update()
            if f.normal.dot(f.calc_center_median() - (mid - out * size)) < 0:
                f.normal_flip()
            near = {l.vert: l[uv].uv.copy() for l in old.loops}
            for l in f.loops:
                l[uv].uv = near.get(l.vert, sum(near.values(), Vector((0, 0))) / len(near) + Vector((0, 0.15)))


def moss_on_top(o, bark, bias=0.15, spread=0.85, out=0.012, tile=4.0):
    """The moss skin on whatever faces the sky: thick on top, torn on the flanks."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv = bm.loops.layers.uv[0]
    colour = bm.loops.layers.color[0] if bm.loops.layers.color else None
    bm.normal_update()
    green, skin = _B["slot"](o, "OB_Moss"), {}
    for f in list(bm.faces):
        if f.material_index != bark or f.normal.z < 0.05:
            continue
        for v in f.verts:
            if v not in skin:
                skin[v] = bm.verts.new(v.co + v.normal * out)
        try:
            g = bm.faces.new([skin[v] for v in f.verts])
        except ValueError:
            continue
        g.material_index, g.smooth = green, True
        for l, v in zip(g.loops, f.verts):
            wave = 0.10 * math.sin(v.co.x * 1.7 + v.co.y * 0.9) + 0.07 * math.sin(v.co.x * 4.1 - v.co.y * 2.3)
            l[uv].uv = ((v.co.x + v.co.y * 0.6) / tile, min(0.99, max(0.004, bias + wave + spread * (1 - max(0.0, v.normal.z)))))
            if colour:
                l[colour] = (0, 0, 0, 1)
    bm.to_mesh(o.data)
    bm.free()


def join(name, objects):
    layer = objects[0].data.uv_layers[0].name
    for o in objects[1:]:
        o.data.uv_layers[0].name = layer
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    o = objects[0]
    used = {p.material_index for p in o.data.polygons}
    for i in reversed(range(len(o.data.materials))):
        if i not in used:
            o.data.materials.pop(index=i)
    o.name = o.data.name = name
    return o


def fallen_giant(rock_free=None):
    """The trunk along x, its foot in the root plate at the origin, its broken top 19 m away toward −x (Unity's +x)."""
    levels, _ = _B["make"]("A", *_B["TREES"][0][1:], dressed=False)
    out, solids = [], []
    rows = None
    for n, o in enumerate(levels[:3]):
        trunk, m = the_trunk(o)
        vs = o.data.vertices
        if rows is None:
            rows = _B["trunk_line"]([vs[i].co for i in m[trunk]])
        bark = _B["bark_slot"](o)
        woody = {i for p in o.data.polygons if p.material_index == bark for i in p.vertices}
        wanted = set(m[trunk])
        for k, idx in m.items():
            zs = [vs[i].co.z for i in idx]
            if k != trunk and idx[0] in woody and max(zs) - min(zs) > 1.6 and min(zs) < GIANT - 1.5 and min(zs) > 9:
                wanted.update(idx)
        x0 = lambda z: Vector(_B["at_height"](rows, z)[:2])
        for i in range(len(vs)):
            q = vs[i].co
            if q.z > GIANT or (q.z > 9 and (Vector((q.x, q.y)) - x0(q.z)).length > LIMB):
                wanted.discard(i)
        keep(o, wanted)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        for v in bm.verts:
            z = v.co.z
            c = x0(z)
            r = _B["at_height"](rows, z)[2]
            high = 1.0 * PLATE + (r * 0.72 - 1.0 * PLATE) * ramp(0.0, 7.0, z)
            v.co = Vector((-(0.45 + z), (v.co.y - c.y) + c.y * 0.35, (v.co.x - c.x) + high))
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.x > -0.45], context='VERTS')   # what the plate hides
        close_ends(bm, 0.7)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()
        moss_on_top(o, bark)
        plate = _F["root_plate"](random.Random(SEED), min(1, n))
        own = [i for i, k in enumerate(plate.mats) if k == _F["BARK"] or (k == _F["ROOT"] and min(-plate.verts[j][0] for j in plate.faces[i]) > 1.6)]
        for i in reversed(own):
            for field in (plate.faces, plate.uvs, plate.mats, plate.smooth):
                field.pop(i)
        p = plate.to_object("plate", MATERIALS, bpy.context.scene.collection)
        p.data.transform(Matrix.Scale(PLATE, 4))
        out.append(join(f"FallenGiant_LOD{n}", [o, p]))
    for a in range(0, int(GIANT) - 2, 3):
        b = a + 3.4
        def mid(z):
            r = _B["at_height"](rows, z)[2]
            return Vector((-(0.45 + z), _B["at_height"](rows, z)[1] * 0.35, 1.0 * PLATE + (r * 0.72 - 1.0 * PLATE) * ramp(0.0, 7.0, z)))
        r = min(_B["at_height"](rows, z)[2] for z in (max(a, 1.5), min(b, GIANT)))
        solids.append(capsule(mid(max(a, 0.2)), mid(min(b, GIANT)), r * 0.97))
    for y, top in ((0.0, 2.2), (0.6, 1.9), (-0.6, 1.9)):
        solids.append(capsule(Vector((-0.12, y, 0.1)) * PLATE, Vector((-0.12, y, top - 0.35)) * PLATE, 0.35 * PLATE))
    return out, solids


def split_beech():
    """The second tree's trunk opened from the top down to a metre over the ground along x = 0, a half leaning out each way."""
    levels, _ = _B["make"]("B", *_B["TREES"][1][1:], dressed=False)
    first = levels[0]
    sides = joints(first.data)
    of, near = _B["pieces"](first.data), KDTree(len(first.data.vertices))
    for v in first.data.vertices:
        near.insert(v.co, v.index)
    near.balance()
    trunk, m = the_trunk(first)
    rows = _B["trunk_line"]([first.data.vertices[i].co for i in m[trunk]])
    rng = random.Random(SEED + 1)

    def jag(z):
        return 0.07 * math.sin(z * 2.3) + 0.05 * math.sin(z * 5.9 + 1) + 0.03 * math.sin(z * 13.7)

    def lean(z):
        return PART * (max(0.0, z - SPLIT_FROM) - 1.2 * ramp(0, 3, z - SPLIT_FROM))
    out = []
    for n, o in enumerate(levels):
        trunk, m = the_trunk(o)
        vs, body = o.data.vertices, set(m[trunk])
        turn = {}
        for k, idx in m.items():
            if k == trunk:
                continue
            votes = [sides.get(of[near.find(vs[i].co)[1]], 0) for i in idx[:12]]
            x = sum(vs[i].co.x for i in idx) / len(idx)
            turn.update({i: (1 if (sum(votes) or x) > 0 else -1) for i in idx})
        bark, wood = _B["bark_slot"](o), _B["slot"](o, "OB_Split")
        whole = o.data.copy()
        parts = []
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bm.verts.ensure_lookup_table()
        for i, s in turn.items():
            v = bm.verts[i]
            v.co.x += s * max(0.0, lean(v.co.z))
        rest = [bm.verts[i] for i in body]
        centre = lambda z: _B["at_height"](rows, z)
        # the trunk: straightened, cut in two along the jagged line above SPLIT_FROM, each half bent out
        loose = bmesh.ops.split(bm, geom=rest + [f for f in bm.faces if all(v.index in body for v in f.verts)], use_only_faces=False)["geom"]
        verts = [g for g in loose if isinstance(g, bmesh.types.BMVert)]
        for v in verts:
            v.co.x -= centre(v.co.z)[0] + jag(v.co.z)
        geom = verts + [g for g in loose if not isinstance(g, bmesh.types.BMVert)]
        cut = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-4, plane_co=(0, 0, 0), plane_no=(1, 0, 0))
        seam = [g for g in cut["geom_cut"] if isinstance(g, bmesh.types.BMEdge)]
        seam = [e for e in seam if min(v.co.z for v in e.verts) >= SPLIT_FROM - 0.6]
        edge = [(v.co.z, v.co.y) for e in seam for v in e.verts]
        spans = [sorted((v.co.z, v.co.y) for v in e.verts) for e in seam]
        bmesh.ops.split_edges(bm, edges=[e for e in seam if min(v.co.z for v in e.verts) > SPLIT_FROM])
        halves = [v for v in bm.verts if v.is_valid and any(f.material_index == bark for f in v.link_faces)]
        mine = set()
        stack = [v for v in verts if v.is_valid]
        while stack:   # every vertex of the cut trunk, the new ones too
            v = stack.pop()
            if v in mine:
                continue
            mine.add(v)
            stack += [e.other_vert(v) for e in v.link_edges if e.other_vert(v) not in mine]
        seam_ys = lambda z: [p[1] + (q[1] - p[1]) * (z - p[0]) / max(q[0] - p[0], 1e-6) for p, q in spans if p[0] <= z <= q[0]]   # where the cut passes this height: coarse levels have rings metres apart
        top = max(h for h, _ in edge) - 0.3 if edge else SPLIT_FROM
        for v in mine:
            z = v.co.z
            side = v.co.x if abs(v.co.x) > 1e-3 else sum(f.calc_center_median().x - v.co.x for f in v.link_faces)
            v.co.x += centre(z)[0] + jag(z) + (1 if side > 0 else -1) * max(0.0, lean(z))
        uv = bm.loops.layers.uv[0]
        colour = bm.loops.layers.color[0] if bm.loops.layers.color else None
        step, cols = (0.4, 5) if n == 0 else (0.8, 3) if n == 1 else (2.0, 2)
        heights = [SPLIT_FROM + step * i for i in range(int((top - SPLIT_FROM) / step) + 1)]
        for s in (-1, 1):   # the open wood of each half, hollow toward its middle
            grid = []
            for z in heights:
                ys = seam_ys(z)
                if len(ys) < 2 or max(ys) - min(ys) < 0.02:
                    continue
                a, b = min(ys), max(ys)
                row = []
                for c in range(cols + 1):
                    t = c / cols
                    deep = (b - a) * 0.17 * (1 - (2 * t - 1) ** 2) * (1 + 0.5 * math.sin(z * 3.1 + c * 1.9 + s)) if 0 < c < cols else -0.005
                    row.append((bm.verts.new((centre(z)[0] + jag(z) + s * (max(0.0, lean(z)) + deep * ramp(0, 1, z - SPLIT_FROM + 0.1)), a + (b - a) * t, z)), t * (b - a)))
                grid.append(row)
            if s < 0:
                print(f"SplitBeech_LOD{n}: open wood in {len(grid)} of {len(heights)} heights, {SPLIT_FROM:.1f}..{top:.1f} m")
            for i in range(len(grid) - 1):
                for c in range(cols):
                    q = (grid[i][c], grid[i][c + 1], grid[i + 1][c + 1], grid[i + 1][c])
                    f = bm.faces.new([w[0] for w in q])
                    f.material_index, f.smooth = wood, True
                    f.normal_update()
                    if f.normal.x * s > 0:
                        f.normal_flip()
                    for l in f.loops:
                        l[uv].uv = (l.vert.co.y / 1.1 + s * 0.3, l.vert.co.z / 1.6)
                        if colour:
                            l[colour] = (0, 0, 0, 1)
        bm.to_mesh(o.data)
        bm.free()
        bpy.data.meshes.remove(whole)
        if n < 3:
            _B["moss"](o, 0.4, 1.5, 1.2)
            _B["roots"](o, 7, 3.0, (8, 5, 4)[n], random.Random(SEED + 5), _B["BARK_TILE"]["B"], n)
        if n == 0:   # what the lightning threw down
            chips = Mesh(rng)
            for i in range(9):
                a, d, l = rng.uniform(0, 6.28), rng.uniform(1.6, 5.0), rng.uniform(0.7, 2.6)
                yaw, r = rng.uniform(0, 3.14), rng.uniform(0.03, 0.075)
                p = [math.cos(a) * d, r * 0.5, math.sin(a) * d]
                e = [math.cos(yaw) * l / 2, 0.0, math.sin(yaw) * l / 2]
                path_tube(chips, [[p[k] - e[k] for k in range(3)], [p[0], p[1] + 0.03, p[2]], [p[k] + e[k] for k in range(3)]], [0.0, r, 0.0], 0, sides=4, tile=1.1)
            c = chips.to_object("chips", [bpy.data.materials["OB_Split"]], bpy.context.scene.collection)
            join(o.name, [o, c])
        o.name = o.data.name = f"SplitBeech_LOD{n}"
        out.append(o)
    c = lambda z: Vector((_B["at_height"](rows, z)[0], _B["at_height"](rows, z)[1], z))
    solids = [capsule(c(0.0), c(1.2), _B["at_height"](rows, 1.4)[2] * 0.95)]
    for s in (-1, 1):
        for a in (1.2, 4.0, 6.8):
            b = a + 3.0
            r = _B["at_height"](rows, b)[2] * 0.5
            off = lambda z: Vector((s * (max(0.0, lean(z)) + r * 0.9), 0, 0))
            solids.append(capsule(c(a) + off(a), c(b) + off(b), r))
            for y in (-0.55, 0.55):   # a half is wider than it is thick
                solids.append(capsule(c(a) + off(a) + Vector((-s * r * 0.45, y * r * 1.2, 0)), c(b) + off(b) + Vector((-s * r * 0.45, y * r * 1.2, 0)), r * 0.75))
    return out, solids


def joints(me):
    """{piece: +1 or −1}: the side of x = 0 on which the branch it hangs on leaves the trunk."""
    import heapq
    of = _B["pieces"](me)
    m = {}
    for i, k in enumerate(of):
        m.setdefault(k, []).append(i)
    vs = me.vertices
    trunk = max(m, key=lambda k: max(vs[i].co.z for i in m[k]) - min(vs[i].co.z for i in m[k]))
    rows = _B["trunk_line"]([vs[i].co for i in m[trunk]])
    points = [(v.co.copy(), of[v.index]) for v in vs] + [(p.center.copy(), of[p.vertices[0]]) for p in me.polygons]
    tree = KDTree(len(points))
    for i, (co, _) in enumerate(points):
        tree.insert(co, i)
    tree.balance()
    links = {}
    for co, k in points:
        for other, j, d in tree.find_n(co, 40):
            q = points[j][1]
            if q == k:
                continue
            for a, b in ((k, q), (q, k)):
                if d < links.setdefault(a, {}).get(b, (9e9, None))[0]:
                    links[a][b] = (d, co)
    side, heap, count = {trunk: 0}, [], 0

    def push(k):
        nonlocal count
        for q, (d, co) in links.get(k, {}).items():
            if q not in side:
                count += 1
                heapq.heappush(heap, (d, count, q, k, co))
    push(trunk)
    while heap:
        d, _, k, by, co = heapq.heappop(heap)
        if k in side:
            continue
        if by == trunk:
            z = co.z
            reach = [vs[i].co.x for i in m[k]]
            x = co.x - _B["at_height"](rows, z)[0]
            side[k] = 1 if (x if abs(x) > 0.05 else sum(reach) / len(reach)) > 0 else -1
        else:
            side[k] = side[by]
        push(k)
    return side


def boulder():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=_ROCK)
    new = [o for o in bpy.data.objects if o not in before]
    levels = sorted((o for o in new if o.type == 'MESH' and "LOD" in o.name), key=lambda o: o.name)
    if not levels:
        levels = [o for o in new if o.type == 'MESH' and "Convex" not in o.name and "UCX" not in o.name][:1]
    out = []
    for n, o in enumerate(levels[:3]):
        o.data.transform(Matrix.Scale(BOULDER, 4) @ o.matrix_world)
        o.parent = None
        o.matrix_world = Matrix.Identity(4)
        moss_on_top(o, 0, bias=0.02, spread=1.15, out=0.02)
        o.name = o.data.name = f"MossyBoulder_LOD{n}"
        out.append(o)
    for o in new:
        if o not in out:
            bpy.data.objects.remove(o)
    return out


# ------------------------------------------------------------------------------------------------- the snares (y up)

WOOD, ROPE, SOIL, DARK = range(4)


def peg(m, x, z, high, r=0.022, lean=(0.0, 0.0), foot=-0.12):
    path_tube(m, [[x, foot, z], [x + lean[0] * 0.5, high * 0.5, z + lean[1] * 0.5], [x + lean[0], high, z + lean[1]], [x + lean[0], high + 0.03, z + lean[1]]], [r, r, r * 0.9, r * 0.45], WOOD, sides=6, tile=3.0)


def ring(m, centre, wide, high, tilt=0.0, r=0.0065, n=14, from_=0.0, to=1.0):
    pts = []
    for i in range(n + 1):
        a = 2 * math.pi * (from_ + (to - from_) * i / n)
        pts.append([centre[0] + tilt * math.cos(a) * high, centre[1] - math.cos(a) * high, centre[2] + math.sin(a) * wide])
    path_tube(m, pts, [r] * len(pts), ROPE, sides=5, tile=0.12)


def scuffed(m, rng, r):
    """Bare, scraped earth: a flat patch just over the ground with a broken rim."""
    n = 14
    rim = [[math.cos(2 * math.pi * i / n) * r * rng.uniform(0.75, 1.15), -0.03, math.sin(2 * math.pi * i / n) * r * rng.uniform(0.7, 1.05)] for i in range(n)]
    inner = [[p[0] * 0.62, 0.025 + rng.uniform(-0.006, 0.01), p[2] * 0.62] for p in rim]
    uv = lambda p: (p[0] / 1.1, p[2] / 1.1)
    for i in range(n):
        j = (i + 1) % n
        face(m, [rim[i], rim[j], inner[j], inner[i]], [uv(q) for q in (rim[i], rim[j], inner[j], inner[i])], SOIL, [0, 1, 0], True)
        c = [0, 0.03, 0]
        face(m, [c, inner[i], inner[j]], [uv(q) for q in (c, inner[i], inner[j])], SOIL, [0, 1, 0], True)


def snare_set(rng):
    """A peeled spring pole bent over a run, its cord down to a noose held open between two notched pegs."""
    m = Mesh(rng)
    path_tube(m, [[0.0, -0.2, -0.95], [0.0, 0.45, -0.93], [0.0, 0.85, -0.74], [0.0, 1.0, -0.42], [0.0, 0.92, -0.05], [0.0, 0.86, 0.06]], [0.026, 0.024, 0.02, 0.016, 0.011, 0.007], WOOD, sides=6, tile=3.0)
    for z in (-0.19, 0.19):
        peg(m, 0.0, z, 0.36, lean=(0.0, 0.02 if z > 0 else -0.02))
    path_tube(m, [[0.0, 0.33, -0.2], [0.0, 0.335, 0.2]], [0.013, 0.013], WOOD, sides=5, tile=3.0)
    path_tube(m, [[0.0, 0.9, 0.0], [0.006, 0.6, 0.0], [0.0, 0.34, 0.0], [0.0, 0.29, 0.0]], [0.0065] * 4, ROPE, sides=5, tile=0.12)
    ring(m, [0.0, 0.185, 0.0], 0.095, 0.105)
    for y in (0.885, 0.345):
        lump(m, [0.0, y, 0.0], [0.017, 0.02, 0.017], ROPE, rng, tile=0.12)
    return m


def snare_empty(rng):
    """The same snare sprung: the pole stands up, its cord hangs with the noose pulled shut, one peg leans."""
    m = Mesh(rng)
    path_tube(m, [[0.0, -0.2, -0.95], [0.0, 0.6, -0.94], [0.02, 1.15, -0.88], [0.03, 1.6, -0.76], [0.03, 1.78, -0.68]], [0.026, 0.023, 0.018, 0.012, 0.007], WOOD, sides=6, tile=3.0)
    path_tube(m, [[0.03, 1.72, -0.7], [0.05, 1.4, -0.66], [0.03, 1.05, -0.67], [0.03, 0.98, -0.67]], [0.0065] * 4, ROPE, sides=5, tile=0.12)
    lump(m, [0.03, 0.97, -0.67], [0.017, 0.022, 0.017], ROPE, rng, tile=0.12)
    ring(m, [0.03, 0.88, -0.67], 0.028, 0.08)
    peg(m, 0.0, -0.19, 0.34, lean=(0.05, -0.03))
    peg(m, 0.0, 0.2, 0.2, lean=(0.24, 0.1))
    path_tube(m, [[0.12, 0.03, 0.02], [0.42, 0.035, 0.25]], [0.013, 0.013], WOOD, sides=5, tile=3.0)
    return m


def snare_gone(rng):
    """Where a snare stood: three dark holes in scraped earth, a rim of crumbs round each, nothing else."""
    m = Mesh(rng)
    scuffed(m, rng, 0.62)
    for x, z, r in ((0.0, -0.36, 0.05), (0.03, 0.02, 0.036), (-0.02, 0.36, 0.036)):
        n = 10
        rim = [[x + math.cos(2 * math.pi * i / n) * r, 0.055, z + math.sin(2 * math.pi * i / n) * r] for i in range(n)]
        for i in range(n):
            a, b = rim[i], rim[(i + 1) % n]
            face(m, [[x, 0.05, z], a, b], [(0.5, 0.5)] * 3, DARK, [0, 1, 0])
        for i in range(9):
            a = 2 * math.pi * i / 9 + rng.uniform(-0.2, 0.2)
            s = r * rng.uniform(0.45, 0.75)
            lump(m, [x + math.cos(a) * r * 1.35, 0.04, z + math.sin(a) * r * 1.35], [s, s * 0.8, s], SOIL, rng, tile=1.1, rough=0.3)
    return m


def main():
    global MATERIALS
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATERIALS = _F["materials"]() + _F["own_materials"]()
    giant, giant_solids = fallen_giant()
    split, split_solids = split_beech()
    rocks = boulder()
    mats = [bpy.data.materials.new(n) for n in ("Ob_Stake", "Ob_Cord", "Fl_Soil_", "Ob_Dark")]
    mats[2] = bpy.data.materials["Fl_Soil"]
    snares = [make(random.Random(SEED)).to_object(n, mats, bpy.context.scene.collection) for n, make in (("SnareSet_LOD0", snare_set), ("SnareEmpty_LOD0", snare_empty), ("SnareGone_LOD0", snare_gone))]
    for o in snares:
        for f in o.data.polygons:   # the wood texture's grain runs along u
            if f.material_index == WOOD:
                for l in f.loop_indices:
                    o.data.uv_layers[0].data[l].uv = o.data.uv_layers[0].data[l].uv.yx
        used = {p.material_index for p in o.data.polygons}
        for i in reversed(range(len(o.data.materials))):
            if i not in used:
                o.data.materials.pop(index=i)
    objects = giant + split + rocks + snares
    out = os.path.dirname(_HERE)
    _B["export"](objects, os.path.join(out, "BeechFinds.fbx"))
    about = {"FallenGiant": giant_solids, "SplitBeech": split_solids}
    with open(os.path.join(out, "BeechFinds.json"), "w", newline="\n") as f:
        json.dump({"_about": "Colliders as capsules from a to b (metres, y up), read by OldBeechBuilder. Written by build_beech_finds.py.", "solids": about}, f, indent=1)
        f.write("\n")
    for o in objects:
        vs = [o.matrix_world @ v.co for v in o.data.vertices]
        print("##", o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [m.name for m in o.data.materials], [[round(min(v[k] for v in vs), 2), round(max(v[k] for v in vs), 2)] for k in range(3)])


if __name__ == "__main__":
    main()
