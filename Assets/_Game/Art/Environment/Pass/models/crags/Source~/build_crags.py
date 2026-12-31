"""The mountains' crags and boulders (spec-area-1-nordic-mountains): blender -b --factory-startup -P build_crags.py
Fifteen rocks, each cut out of the same fractured gneiss, in three levels of detail, to Crags.fbx, with their sizes in Crags.json.
A rock is a heap of tilted blocks joined into one skin, split by joints and worn round. Frame: x along the wall, y up, z out of the wall; a wall piece's
back is z 0 and its foot y 0, a boulder stands on y 0. pass_crags.py says where they stand, Area1Crags builds them.
`-- picture OUT.jpg` draws them instead of writing.
"""
import json
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)
LEVELS = (1.0, .32, .09)
# name: kind, width, height, depth, triangles, seed
ROCKS = {
    "Crag_Wall_A": ("wall", 11, 8, 3.6, 2600, 11), "Crag_Wall_B": ("wall", 9, 10, 4.0, 2600, 12), "Crag_Wall_C": ("wall", 14, 6.5, 3.4, 2800, 13), "Crag_Wall_D": ("wall", 8, 6, 3.0, 2000, 14),
    "Crag_Pillar_A": ("pillar", 5, 12, 4.2, 2200, 21), "Crag_Pillar_B": ("pillar", 6.5, 15, 5.0, 2600, 22), "Crag_Pillar_C": ("pillar", 4, 8.5, 3.6, 1700, 23),
    "Crag_Ledge_A": ("ledge", 9, 2.6, 3.4, 1500, 31), "Crag_Ledge_B": ("ledge", 6, 2.0, 2.8, 1200, 32),
    "Boulder_A": ("boulder", 4.2, 3.0, 3.6, 1500, 41), "Boulder_B": ("boulder", 2.8, 2.2, 2.4, 1100, 42), "Boulder_C": ("boulder", 3.6, 1.7, 2.7, 1100, 43),
    "Boulder_D": ("boulder", 1.7, 1.2, 1.5, 700, 44), "Boulder_E": ("boulder", 1.1, .75, .95, 450, 45), "Boulder_F": ("boulder", 5.6, 4.4, 4.6, 1800, 46),
}


def noise(p, size, seed):
    q = p / size + seed * 17.31
    i = np.floor(q).astype(np.int64)
    f = q - i
    f = f * f * (3 - 2 * f)
    out = np.zeros(len(p))
    for k in range(8):
        o = np.array([(k >> b) & 1 for b in range(3)])
        c = (i + o) & 0xFFFFF
        h = (c[:, 0] * 374761393 + c[:, 1] * 668265263 + c[:, 2] * 1274126177 + seed * 1442695041) & 0xFFFFFFFF
        h = ((h ^ (h >> 13)) * 1103515245) & 0xFFFFFFFF
        out += (((h ^ (h >> 16)) & 0xFFFF) / 32767.5 - 1) * np.prod(np.where(o, f, 1 - f), 1)
    return out


def broken(q, size, seed, stretch):
    """Cells of irregular breaks (nearest of scattered points): a random number per cell, each cell's own tilted face, and how near its edge a point is (0: on it)."""
    p = q / (size * np.array(stretch)) + seed * 3.7
    base = np.floor(p).astype(np.int64)
    best, second = np.full(len(p), 9.0), np.full(len(p), 9.0)
    value, tilt = np.zeros(len(p)), np.zeros(len(p))
    for k in range(27):
        c = base + [k % 3 - 1, k // 3 % 3 - 1, k // 9 - 1]
        g = c & 0xFFFFF
        h = [(((g[:, 0] * 374761393 + g[:, 1] * 668265263 + g[:, 2] * 1274126177 + (seed * 31 + j) * 1442695041) & 0xFFFFFFFF) * 2654435761 & 0xFFFFFFFF) for j in range(7)]
        h = [((x ^ (x >> 15)) & 0xFFFF) / 65535 for x in h]
        at = p - (c + np.stack(h[:3], 1))
        d = np.linalg.norm(at, axis=1)
        near = d < best
        second = np.where(near, best, np.minimum(second, d))
        value = np.where(near, h[3] * 2 - 1, value)
        tilt = np.where(near, (at * (np.stack(h[4:7], 1) * 2 - 1)).sum(1), tilt)
        best = np.where(near, d, best)
    return value, tilt, second - best


def block(rng, at, size, turn, cuts, ball=False):
    """A box with a few corners split off: the convex piece a jointed rock comes away in. x, z along the ground, y up."""
    import bmesh
    b = bmesh.new()
    if ball:
        bmesh.ops.create_icosphere(b, subdivisions=3, radius=.56)
    else:
        bmesh.ops.create_cube(b, size=1)
    m = Matrix.Translation(at) @ Matrix.Rotation(turn[0], 4, "Y") @ Matrix.Rotation(turn[1], 4, "X") @ Matrix.Rotation(turn[2], 4, "Z") @ Matrix.Diagonal((*size, 1))
    for _ in range(cuts):
        n = Vector([rng.choice((-1, 1)) * rng.uniform(.35, 1) for _ in range(3)]).normalized()
        g = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=n * (rng.uniform(.33, .50) if ball else rng.uniform(.42, .60)), plane_no=n, clear_outer=True)
        bmesh.ops.edgeloop_fill(b, edges=[e for e in g["geom_cut"] if isinstance(e, bmesh.types.BMEdge)])
    b.transform(m)
    v = [tuple(q.co) for q in b.verts]
    b.verts.index_update()
    f = [tuple(q.index for q in face.verts) for face in b.faces]
    b.free()
    return v, f


def blocks(kind, w, h, d, rng):
    """The heap. Beds dip to one side, joints stand nearly upright: the blocks step in as they rise, which leaves the ledges."""
    out = []
    dip = rng.uniform(-.13, .13)
    if kind == "boulder":
        out.append(((0, h * .5, 0), (w * .96, h * .98, d * .96), (rng.uniform(-.3, .3), rng.uniform(-.13, .13), rng.uniform(-.16, .16)), 9))
        for _ in range(2):
            a = rng.uniform(0, 6.28)
            out.append(((math.cos(a) * w * .24, h * rng.uniform(.25, .5), math.sin(a) * d * .24), (w * rng.uniform(.45, .62), h * rng.uniform(.5, .75), d * rng.uniform(.45, .62)),
                        (rng.uniform(0, 3), rng.uniform(-.2, .2), rng.uniform(-.2, .2)), 5))
        return out
    rows = {"wall": 3, "pillar": 4, "ledge": 1}[kind]
    y = 0
    for r in range(rows):
        t = r / rows
        high = h / rows
        x = -w / 2 * (1 - .16 * t)
        end = -x
        while x < end - .35:
            wide = min(rng.uniform(.18, .46) * w if kind != "pillar" else rng.uniform(.45, .8) * w, end - x)
            edge = 1 - .45 * abs((x + wide / 2) / (w / 2)) ** 2                      # it runs out into the wall at both ends
            top = high * (rng.uniform(.6, 1.9) if r < rows - 1 else rng.uniform(.15, 1.25) * edge)
            deep = d * (1 - (.62 if kind == "wall" else .42) * t) * rng.uniform(.5, 1.12) * edge
            out.append(((x + wide / 2, y + top / 2 - .2, deep / 2 - .5), (wide * 1.12, top + .6, deep + 1.0), (rng.uniform(-.42, .42), rng.uniform(-.20, .02), dip + rng.uniform(-.16, .16)), 5))
            x += wide * rng.uniform(.82, .98)
        y += high * .93
    return out


def skin(name):
    kind, w, h, d, triangles, seed = ROCKS[name]
    rng = random.Random(seed)
    v, f = [], []
    for at, size, turn, cuts in blocks(kind, w, h, d, rng):
        bv, bf = block(rng, at, size, turn, cuts, kind == "boulder")
        n = len(v)
        v += bv
        f += [tuple(n + i for i in q) for q in bf]
    me = bpy.data.meshes.new(name)
    me.from_pydata([(x, -z, y) for x, y, z in v], [], f)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    size = max(w, h)
    mod = o.modifiers.new("skin", "REMESH")
    mod.mode, mod.voxel_size = "VOXEL", max(size / 95, .02)
    s = o.modifiers.new("worn", "SMOOTH")
    s.factor, s.iterations = .5, 7 if kind == "boulder" else 4
    apply(o)
    me = o.data
    p, n = np.empty(len(me.vertices) * 3), np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", p), me.vertices.foreach_get("normal", n)
    p, n = p.reshape(-1, 3), n.reshape(-1, 3)
    q = np.stack([p[:, 0], p[:, 2], -p[:, 1]], 1)
    k = min(size / 8, 1.3)
    lie = np.array([[1, .14, 0], [-.14, 1, .08], [0, -.08, 1]])                       # the breaks lean with the beds
    big, lean, edge = broken(q @ lie + .5 * k * noise(q, 2.2 * k, seed)[:, None], 2.6 * k, seed + 1, (1.25, .8, 1))
    small, tip, crack = broken(q @ lie, 1.05 * k, seed + 2, (1.3, .7, 1))
    face = 1 - .6 * np.clip((np.abs(n[:, 2]) - .55) / .4, 0, 1)
    patch = np.clip(.5 + 1.2 * noise(q, 3.4 * k, seed + 5), .1, 1)                    # some faces are whole, others shattered
    move = k * (face * (.22 * big + .34 * lean - .12 * np.clip(1 - edge / .12, 0, 1)) + face * patch * (.07 * small + .13 * tip - .05 * np.clip(1 - crack / .12, 0, 1))
                + .12 * noise(q, 1.6 * k, seed + 3) + .03 * noise(q, .4 * k, seed + 4))
    if kind != "boulder":
        move *= np.clip((q[:, 2] + .3) / .5, 0, 1)
    p += n * move[:, None]
    if kind != "boulder":
        p[:, 1] = np.minimum(p[:, 1], .55)                       # nothing of the back is ever seen
    me.vertices.foreach_set("co", p.ravel())
    levels = []
    for i, share in enumerate(LEVELS):
        c = bpy.data.objects.new(f"{name}_LOD{i}", me.copy())
        bpy.context.scene.collection.objects.link(c)
        count = sum(len(q.vertices) - 2 for q in me.polygons)
        dm = c.modifiers.new("thin", "DECIMATE")
        dm.ratio, dm.use_collapse_triangulate = min(1, triangles * share / count), True
        apply(c)
        for q in c.data.polygons:
            q.use_smooth = True
        c.data.set_sharp_from_angle(angle=math.radians(38 if i == 0 else 50))
        uv = c.data.uv_layers.new(name="UVMap")
        for poly in c.data.polygons:
            a = max(range(3), key=lambda j: abs(poly.normal[j]))
            for l in poly.loop_indices:
                e = c.data.vertices[c.data.loops[l].vertex_index].co
                uv.data[l].uv = [e[j] / 3 for j in range(3) if j != a]
        c.data.materials.clear()
        c.data.materials.append(MATERIAL)
        levels.append(c)
    bpy.data.objects.remove(o)
    return levels


def apply(o):
    got = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.clear()
    o.data = got


def picture(path):
    sc = bpy.context.scene
    x, row = 0, 0
    for name in ROCKS:
        top = bpy.data.objects[name + "_LOD0"]
        for i in (1, 2):
            bpy.data.objects[f"{name}_LOD{i}"].hide_render = True
        w = ROCKS[name][1]
        if x + w > 46:
            x, row = 0, row + 1
        top.location = (x + w / 2, 0, -row * 14)
        x += w + 1.5
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.data.type, cam.data.ortho_scale = "ORTHO", 52
    at, d = Vector((22, 0, -8)), Vector((-14, -60, 16))
    cam.location, cam.rotation_euler, sc.camera = at + d, (-d).to_track_quat("-Z", "Y").to_euler(), cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light, sc.display.shading.show_cavity, sc.display.shading.show_shadows = "STUDIO", True, True
    sc.render.resolution_x, sc.render.resolution_y = 1700, 1400
    sc.render.image_settings.file_format, sc.render.filepath = "JPEG", path
    bpy.ops.render.render(write_still=True)


bpy.ops.wm.read_factory_settings(use_empty=True)
MATERIAL = bpy.data.materials.new("Cr_Stone")
made = {name: skin(name) for name in ROCKS}
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if args[:1] == ["picture"]:
    picture(args[1])
else:
    parts = {"_about": "Written by Source~/build_crags.py: size (x, y, z) and triangles per level of each rock.", "version": 1, "rocks": {}}
    for name, levels in made.items():
        c = np.array([v.co for v in levels[0].data.vertices])
        lo, hi = c.min(0), c.max(0)
        parts["rocks"][name] = {"kind": ROCKS[name][0], "min": [round(float(v), 3) for v in (lo[0], lo[2], -hi[1])], "max": [round(float(v), 3) for v in (hi[0], hi[2], -lo[1])],
                                "triangles": [len(l.data.polygons) for l in levels]}
    with open(OUT + "/Crags.json", "w", encoding="utf-8", newline="\n") as file:
        json.dump(parts, file, indent=1)
    bpy.ops.export_scene.fbx(filepath=OUT + "/Crags.fbx", object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)
print("crags done")
