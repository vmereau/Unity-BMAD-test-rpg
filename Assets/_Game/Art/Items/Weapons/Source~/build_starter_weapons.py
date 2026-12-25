"""The player's first weapons (spec-starter-weapons): a wooden club cut from firewood, and a butcher's knife.

    E:/Blender/blender.exe -b --factory-startup -P build_starter_weapons.py [-- <output folder>]

Writes WoodenClub.fbx and ButchersKnife.fbx next to Source~ (or in the folder given). No textures: the material slots are
named after the project's materials that Unity puts on them (Art/Environment/Camp and Interior). Wood grain runs along U.
Frame, in Unity axes: grip at the origin, blade / head along +Y, edge along +Z (Prefabs/Items/Weapons/CLAUDE.md), so the
Weapon Creator's defaults fit. Everything is seeded: same script, same shape.
"""
import math
import os
import random
import sys

import bmesh
import bpy

SEED = 11
TAU = math.tau

# --- Wooden club, metres ---
CLUB_BOTTOM, CLUB_TOP = -0.10, 0.60
CLUB_SIDES, CLUB_RINGS = 18, 40
#            y       radius: a branch, thicker toward the root end, which is the head
CLUB_PROFILE = [(-0.100, 0.0185), (-0.060, 0.0180), (-0.020, 0.0172), (0.070, 0.0172), (0.140, 0.0205), (0.230, 0.0240),
                (0.330, 0.0290), (0.430, 0.0365), (0.520, 0.0400), (0.575, 0.0385), (0.600, 0.0340)]
#            y      around  height  reach along, around: swellings where branches grew
CLUB_KNOTS = [(0.300, 1.1, 0.0090, 0.030, 0.55), (0.455, 3.7, 0.0120, 0.034, 0.55), (0.170, 4.9, 0.0055, 0.022, 0.50)]
#            knot, stub radius, length past the knot
CLUB_STUBS = [(0, 0.0095, 0.012), (1, 0.0125, 0.016), (2, 0.0065, 0.006)]
CLUB_CUTS = 9              # flats left by the axe that trimmed it
WRAP = (-0.052, 0.066)     # a strip of rag around the grip
WRAP_TURNS = 6

# --- Butcher's knife, metres ---
KNIFE_HANDLE = (-0.078, 0.062)
KNIFE_THICK = 0.0042       # at the spine
#              y      spine z   edge z
KNIFE_BLADE = [(0.066, -0.0130, 0.0150), (0.078, -0.0150, 0.0200), (0.082, -0.0150, 0.0430), (0.110, -0.0155, 0.0455),
               (0.160, -0.0160, 0.0480), (0.210, -0.0165, 0.0505), (0.260, -0.0165, 0.0520), (0.300, -0.0155, 0.0510),
               (0.330, -0.0120, 0.0470), (0.352, -0.0050, 0.0395), (0.366, 0.0050, 0.0300), (0.373, 0.0155, 0.0195)]
GRIND = 0.52               # where the bevel starts, spine to edge
#               y       half x   half z   offset z
KNIFE_GRIP = [(-0.078, 0.0085, 0.0150, 0.0030), (-0.072, 0.0115, 0.0195, 0.0030), (-0.058, 0.0125, 0.0200, 0.0020),
              (-0.035, 0.0115, 0.0165, 0.0000), (0.000, 0.0120, 0.0170, 0.0000), (0.030, 0.0115, 0.0160, 0.0000),
              (0.055, 0.0105, 0.0150, 0.0000), (0.062, 0.0095, 0.0140, 0.0000)]
RIVETS = (-0.050, -0.008, 0.036)

UV_TILES = 2.6             # texture metres per metre: small things need a finer grain than walls


def lerp_table(table, y):
    for a, b in zip(table, table[1:]):
        if y <= b[0]:
            t = min(max((y - a[0]) / (b[0] - a[0]), 0), 1)
            t = t * t * (3 - 2 * t)
            return [p + (q - p) * t for p, q in zip(a[1:], b[1:])]
    return list(table[-1][1:])


class Shape:
    """Faces in Unity axes (x, y along the weapon, z to the edge), turned into Blender's on the way out."""

    def __init__(self, name):
        self.name, self.verts, self.faces, self.uvs, self.slots, self.materials = name, [], [], [], [], []

    def slot(self, material):
        if material not in self.materials:
            self.materials.append(material)
        return self.materials.index(material)

    def vert(self, p):
        self.verts.append((-p[0], -p[2], p[1]))   # Unity (x, y, z) = FBX import of Blender (-x, z, -y)
        return len(self.verts) - 1

    def face(self, corners, coords, material):
        self.faces.append(corners)
        self.uvs.append(coords)
        self.slots.append(self.slot(material))

    def tube(self, rings, material, coords=None, caps=(True, True)):
        """rings: [[(x, y, z)…]…], the same number of points each, closed around."""
        n = len(rings[0])
        ids = [[self.vert(p) for p in ring] for ring in rings]
        for r in range(len(rings) - 1):
            for i in range(n):
                j = (i + 1) % n
                quad = [ids[r][i], ids[r][j], ids[r + 1][j], ids[r + 1][i]]
                self.face(quad, [coords(r, i), coords(r, i + 1), coords(r + 1, i + 1), coords(r + 1, i)], material)
        for cap, r in zip(caps, (0, len(rings) - 1)):
            if cap:
                c = [sum(p[k] for p in rings[r]) / n for k in range(3)]
                self.face(ids[r], [((p[0] - c[0]) * UV_TILES, (p[2] - c[2]) * UV_TILES) for p in rings[r]], material)

    def build(self):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.verts, [], self.faces)
        layer = me.uv_layers.new(name='UVMap')
        for poly, coords, slot in zip(me.polygons, self.uvs, self.slots):
            poly.material_index = slot
            for loop, uv in zip(poly.loop_indices, coords):
                layer.data[loop].uv = uv
        for material in self.materials:
            me.materials.append(bpy.data.materials.get(material) or bpy.data.materials.new(material))
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me)
        bm.free()
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
        me.set_sharp_from_angle(angle=math.radians(38))
        assert not me.validate(), f"{self.name}: the mesh had to be repaired"
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        return o


def club():
    rng = random.Random(SEED)
    s = Shape('WoodenClub')
    waves = [(k, rng.uniform(.015, .035), rng.uniform(0, TAU), rng.uniform(2, 6)) for k in (2, 3, 4)]
    cuts = [(rng.uniform(.10, .56), rng.uniform(.05, .13), rng.uniform(0, TAU), rng.uniform(.74, .88)) for _ in range(CLUB_CUTS)]

    def axis(y):  # crooked past the hand, and heavy to one side
        k = max(0, y - .07)
        return .030 * math.sin(min(k / .26, 1.6) * math.pi / 2) - .055 * k, .016 * math.sin(k * 11) * min(k / .1, 1) - .020 * k

    def surface(y, a):
        base = radius = lerp_table(CLUB_PROFILE, y)[0]
        radius *= 1 + sum(h * math.sin(k * a + p + y * f) for k, h, p, f in waves)
        for at, reach, turn, depth in cuts:  # a flat: the surface can't stand out past a plane
            along = abs(y - at) / reach
            d = (a - turn + math.pi) % TAU - math.pi
            if along < 1 and abs(d) < 1.2:
                radius = min(radius, base * (depth + .3 * along ** 3) / math.cos(d))
        for ky, ka, h, along, around in CLUB_KNOTS:
            d = (a - ka + math.pi) % TAU - math.pi
            radius += h * math.exp(-((y - ky) / along) ** 2 - (d / around) ** 2)
        return radius

    def point(y, i):
        a = TAU * i / CLUB_SIDES
        radius = surface(y, a)
        x, z = axis(y)
        tip = max(0, (y - .50) / .10)                     # both ends were chopped off at a slant
        butt = max(0, (-.06 - y) / .04)
        slant = (.45 * tip * math.cos(a - 2.2) - .30 * butt * math.cos(a - .6)) * radius
        return x + radius * math.cos(a), y + slant, z + radius * math.sin(a)

    ys = [CLUB_BOTTOM + (CLUB_TOP - CLUB_BOTTOM) * t / (CLUB_RINGS - 1) for t in range(CLUB_RINGS)]
    rings = [[point(y, i) for i in range(CLUB_SIDES)] for y in ys]
    s.tube(rings, 'M_Camp_RoughWood', lambda r, i: (ys[r] * .9, i / CLUB_SIDES * .30))
    for knot, thick, length in CLUB_STUBS:   # branches lopped close to the wood
        y, a = CLUB_KNOTS[knot][:2]
        x, z = axis(y)
        start = surface(y, a)
        c, d = math.cos(a), math.sin(a)
        stub = []
        for along, k in ((-.012, 1.25), (0, 1.12), (length * .7, 1), (length, .86)):
            out = start + along
            stub.append([(x + c * out - d * thick * k * math.cos(TAU * i / 9), y + along * .55 + thick * k * math.sin(TAU * i / 9),
                          z + d * out + c * thick * k * math.cos(TAU * i / 9)) for i in range(9)])
        s.tube(stub, 'M_Camp_RoughWood', lambda r, i: (r * .02, i / 9 * .06), caps=(False, True))

    # The rag: a band wound around the grip, each turn overlapping the last, its end tucked under.
    per, steps = 12, 12 * WRAP_TURNS
    width = (WRAP[1] - WRAP[0]) / WRAP_TURNS * 1.35
    strip = []
    for k in range(steps + 1):
        a = TAU * k / per
        y = WRAP[0] + (WRAP[1] - WRAP[0]) * k / steps
        lift = .0016 + .0007 * math.sin(k * 1.7 + 1)
        row = []
        for side, out in ((-.5, .0002), (-.2, 1), (.25, 1.15), (.5, .0004)):
            yy = min(max(y + side * width, WRAP[0] - .004), WRAP[1] + .004)
            radius = lerp_table(CLUB_PROFILE, yy)[0] * 1.02 + lift * out
            row.append((radius * math.cos(a), yy, radius * math.sin(a)))
        strip.append([s.vert(p) for p in row])
    for k in range(steps):
        for c in range(3):
            quad = [strip[k][c], strip[k + 1][c], strip[k + 1][c + 1], strip[k][c + 1]]
            s.face(quad, [(u * .012 * UV_TILES * 3, v * width / 3 * UV_TILES * 3) for u, v in ((k, c), (k + 1, c), (k + 1, c + 1), (k, c + 1))], 'M_Camp_SackCloth')
    return s.build()


def knife():
    s = Shape('ButchersKnife')
    half = KNIFE_THICK / 2

    def uv(p):
        return .72 + p[1] * 1.4, .183 + p[2] * 1.4   # a patch of the iron with little rust: this one is used every day

    # Blade: spine, bevel line and edge on both cheeks; the edge itself is one line.
    rows = []
    for i, (y, spine, edge) in enumerate(KNIFE_BLADE):
        thin = half * (1 - .55 * max(0, y - .08) / .30)   # a distal taper
        grind = spine + (edge - spine) * GRIND
        rows.append([(-thin, y, spine), (thin, y, spine), (thin * .92, y, grind), (.0002, y, edge), (-thin * .92, y, grind)])
    ids = [[s.vert(p) for p in row] for row in rows]
    n = len(rows[0])
    for r in range(len(rows) - 1):
        for i in range(n):
            j = (i + 1) % n
            corners = [(r, i), (r, j), (r + 1, j), (r + 1, i)]
            s.face([ids[a][b] for a, b in corners], [uv(rows[a][b]) for a, b in corners], 'M_Int_Iron')
    for r in (0, len(rows) - 1):
        s.face(ids[r], [uv(p) for p in rows[r]], 'M_Int_Iron')

    # Handle: two wooden scales read as one worn oval, with a drop at the butt so the hand doesn't slide off.
    sides = 14

    def ring(y, hx, hz, oz, grow=0):
        pts = []
        for i in range(sides):
            a = TAU * i / sides
            c, d = math.cos(a), math.sin(a)
            k = (abs(c) ** 2.6 + abs(d) ** 2.6) ** (-1 / 2.6)     # squarer than an oval
            pts.append(((hx + grow) * c * k, y, oz + (hz + grow) * d * k))
        return pts
    lo, hi = KNIFE_HANDLE
    ys = sorted({t[0] for t in KNIFE_GRIP} | {lo + (hi - lo) * t / 12 for t in range(13)})
    ys = [y for i, y in enumerate(ys) if i == 0 or y - ys[i - 1] > .003]
    s.tube([ring(y, *lerp_table(KNIFE_GRIP, y)) for y in ys], 'M_Int_Oak', lambda r, i: (ys[r] * UV_TILES, i / sides * .20))
    # Bolster: an iron collar where the blade enters the wood.
    collar = [(.054, .0002), (.056, .0016), (.066, .0016), (.069, -.0010)]
    s.tube([ring(y, .0100, .0145, 0, g) for y, g in collar], 'M_Int_Iron', lambda r, i: (i / sides * .2, collar[r][0] * UV_TILES + .1))
    for y in RIVETS:
        hx, hz, oz = lerp_table(KNIFE_GRIP, y)
        for side in (-1, 1):
            rings = [[(side * (hx + out), y + rad * math.cos(TAU * i / 8), oz + rad * math.sin(TAU * i / 8)) for i in range(8)]
                     for out, rad in ((-.002, .0042), (.0005, .0042), (.0011, .0026))]
            s.tube(rings, 'M_Int_Iron', lambda r, i: (i * .02, r * .02), caps=(False, True))
    return s.build()


def main():
    source = os.path.dirname(os.path.abspath(__file__))
    out = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.dirname(source)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for make in (club, knife):
        o = make()
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.export_scene.fbx(filepath=os.path.join(out, o.name + '.fbx'), use_selection=True, axis_forward='-Z', axis_up='Y',
                                 bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='OFF',
                                 use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_tspace=False)
        o.data.calc_loop_triangles()
        print('WEAPON', o.name, len(o.data.loop_triangles), 'triangles', [round(v, 4) for v in o.dimensions])


if __name__ == '__main__':
    main()
