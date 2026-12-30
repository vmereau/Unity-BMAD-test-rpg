"""Area 1 fort dungeon: the two levels behind the gate of the underkeep, built piece by piece.

Run in Blender (5.x):  blender -b -P build_fort_dungeon.py
Writes  ../FortDungeon.fbx, ../FortDungeon.json (pieces with their meshes, colliders, lanterns and ladder; doors, named spots,
        restricted boxes, the terrain hole, the dry pocket) and FortDungeon.blend (the built objects only: this script is the source).

Library: ../../fort walls/Source~/build_fort_walls.py with fort_keep.py (stone, timber, iron, furniture) and the interior kit's slots.
Frame: the fort walls' own, the prefab's origin at world (25, 10, -52), pieces unturned. Everything here is written in **world
coordinates** (x east, z north, y up). A piece whose name starts with `Door_` has its origin on its hinge line, at the floor.

A room is a box of air, one row of ROOMS; its walls open by themselves wherever another box touches them. Upper level: old blocks up
to SPLIT, the Company's masonry over them. Deep level: old blocks alone. Look and brief: Camp/FORT_DUNGEON_CONCEPTS.md.
"""
import json
import math
import os
import runpy
import zlib

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_WALLS = os.path.join(os.path.dirname(os.path.dirname(_HERE)), "fort walls", "Source~", "build_fort_walls.py")
_F = runpy.run_path(_WALLS, run_name="fort_walls_lib")
Frame, export, IRON, WOOD, FRAME, TAR, OLD, DRESSED, WORN, DARK, CENTRE, BASE = (_F[n] for n in (
    "Frame", "export", "IRON", "WOOD", "FRAME", "TAR", "OLD", "DRESSED", "WORN", "DARK", "CENTRE", "BASE"))
NORTH, EAST, SOUTH, WEST = (0.0, 1.0), (1.0, 0.0), (0.0, -1.0), (-1.0, 0.0)
MASONRY_TILE = _F["MASONRY_TILE"]
_SITE = _F["_site"]()
_ROOM = runpy.run_path(os.path.join(_F["_ASSETS"], "_Game", "Art", "Environment", "Camp", "models", "warehouse", "Source~", "interior_surfaces.py"), run_name="interior_lib")["Room"]
_FIRST = _SITE.HERB + 1                          # HERB is the last slot of the interior dressing
EXTRA = (("Fd_Blanket", (0.3, 0.28, 0.24, 1.0)), ("Fd_Straw", (0.5, 0.4, 0.18, 1.0)), ("Fd_Sack", (0.36, 0.31, 0.22, 1.0)),
         ("Fd_Leather", (0.09, 0.05, 0.03, 1.0)), ("Fd_Linen", (0.5, 0.47, 0.4, 1.0)), ("Fd_Moss", (0.12, 0.15, 0.06, 1.0)),
         ("Fd_Band", (0.16, 0.19, 0.25, 1.0)),    # the cave's signs, in the tone of the worn blocks round them
         ("Fd_Block", (0.2, 0.21, 0.22, 1.0)), ("Fd_Wax", (0.6, 0.55, 0.42, 1.0)), ("Fd_Flame", (1.0, 0.6, 0.2, 1.0)))
BLANKET, STRAW, SACK, LEATHER, LINEN, MOSS, SIGNS, BLOCK, WAX, FLAME = range(_FIRST, _FIRST + len(EXTRA))

# The sheet of single stones (make_dungeon_textures.py draws it: change both together): u0, u1, v0, v1 of each, a hair inside its cell.
_H, _P = 340.0 / 2048.0, 2.0 / 2048.0
WALL_CELLS = [(c / 3.0 + _P, (c + 1) / 3.0 - _P, 1.0 - (r + 1) * _H + _P, 1.0 - r * _H - _P) for r in range(4) for c in range(3)]
FLOOR_CELLS = [(c / 3.0 + _P, (c + 1) / 3.0 - _P, _P, 1.0 - 4 * _H - _P) for c in range(3)]
GROOVE = 0.035                                   # how far back two stones of a wall meet

# --- Sizes the game depends on --------------------------------------------------------------------
U, D = 0.3, -7.0                                 # the two floors
SPLIT = 1.75                                     # where the Company's masonry starts, upper level
SLOT = (1.38, 1.88)                              # the open slot in the cell bars, over the floor: a man's face
O, C, T = "old", "company", "timber"
# name: x0, x1, z0, z1, floor, ceiling, style
PITCH = (26.3 - 11.4) / 4
CELLS = [(11.4 + PITCH * k, 11.4 + PITCH * (k + 1) - 0.5) for k in range(4)]
LOCK = [(10.0 + 3.1 * k, 12.8 + 3.1 * k) for k in range(3)]
HATCH = (10.4, 11.5, -37.15, -36.0)              # over the ladder: x0, x1, z0, z1
LADDER = (10.95, -36.05)                         # its rungs; the climber faces north
ROOMS = {
    "Gallery": (8.9, 23.3, -41.2, -38.8, U, 3.1, C), "Way_Hall": (23.3, 24.0, -41.0, -39.0, U, 2.7, C),
    "Way_Turnkey": (12.4, 13.5, -38.8, -38.2, U, 2.45, C), "Turnkey": (10.0, 16.0, -38.2, -34.2, U, 2.9, C),
    "Way_Clothes": (19.0, 20.1, -38.8, -38.2, U, 2.45, C), "Clothes": (17.0, 22.0, -38.2, -34.2, U, 2.9, C),
    "Hall": (24.0, 35.0, -47.0, -38.0, U, 4.6, T), "Way_Bailey": (26.7, 28.2, -47.6, -47.0, U, 2.5, C),
    "Way_Down": (35.0, 35.6, -44.0, -42.6, U, 2.6, O),
    "Way_Deep": (35.0, 35.6, -59.3, -57.7, D, -4.4, O), "Post": (27.0, 35.0, -61.0, -54.0, D, -2.4, O),
    "Way_Aisle": (26.3, 27.0, -58.4, -56.6, D, -4.3, O), "Aisle": (11.0, 26.3, -59.0, -56.0, D, -3.2, O),
    "Turning": (7.0, 11.0, -59.0, -52.7, D, -3.2, O), "Way_Workroom": (8.3, 10.1, -52.7, -52.0, D, -4.4, O),
    "Workroom": (8.0, 20.0, -52.0, -40.0, D, -1.4, O), "Way_Waking": (20.0, 21.0, -48.4, -47.0, D, -4.4, O),
    "Waking": (21.0, 27.0, -51.0, -44.0, D, -3.6, O), "Way_Study": (7.0, 8.0, -46.7, -45.3, D, -4.4, O),
    "Study": (2.5, 7.0, -49.0, -43.0, D, -3.6, O), "Way_Lime": (9.0, 10.2, -40.0, -39.0, D, -4.4, O),
    "Lime": (8.0, 12.0, -39.0, -36.0, D, -3.8, O),
}
for _k, (_a, _b) in enumerate(LOCK):
    ROOMS["Lockup_%d" % (_k + 1)] = (_a, _b, -44.8, -41.8, U, 2.9, C)
    ROOMS["Way_Lockup_%d" % (_k + 1)] = (_a + 0.3, _b - 0.3, -41.8, -41.2, U, 2.5, C)
for _k, (_a, _b) in enumerate(CELLS):
    for _s, _z, _f in (("N", (-55.5, -53.0), (-56.0, -55.5)), ("S", (-62.0, -59.5), (-59.5, -59.0))):
        ROOMS["Cell_%s%d" % (_s, _k + 1)] = (_a, _b, _z[0], _z[1], D, -4.1, O)
        ROOMS["Way_Cell_%s%d" % (_s, _k + 1)] = (_a + 0.35, _b - 0.35, _f[0], _f[1], D, -4.5, O)
# air that others build (the underkeep's opening) or that the stairs do: it only opens walls
BESIDE = ((8.2, 8.9, -41.0, -39.0, U, 2.7), (26.4, 28.5, -48.0, -47.6, U, 3.1), (35.6, 37.8, -44.0, -42.5, U, 3.2), (35.6, 37.8, -59.5, -57.0, D, -4.4))
DOWN = dict(x=(35.6, 37.8), foot=-56.96, top=-44.0, ends=(-59.5, -42.5), n=28, going=0.48)       # the stair down
DOWN["rise"] = (U - D) / DOWN["n"]
UP = dict(n=17, going=0.4, rise=9.7 / 34, first=(26.4, 28.5), second=(24.0, 26.1), foot=-48.0, turn=(-56.4, -54.8), head=2.55)
SHELTER = dict(out=(23.35, 26.75, -53.5, -45.8), inn=(24.0, 26.1, -46.4), door=(24.45, 25.65), head=12.12, ceiling=12.15, eaves=12.2, ridge=13.25)
HOLE = (23.4375, -52.7344, 26.3672, -45.8984, 6.0)   # terrain cells to open (x, z from, x, z to), each edge in the shelter's wall; the sunk height
POCKET = (1.5, 40.0, -64.0, -34.0, -9.0, 5.0)        # no water of the lake in here: x, z, y
PILLARS = [(x, z) for x in (11.4, 16.6) for z in (-49.0, -43.0)]
NOT_WALKABLE = _F["NOT_WALKABLE"] + ("Bars",)
IGNORED = _F["IGNORED"] + ("Leaf", "Hood", "Flame")              # a door's leaf: the floor under it is walked


class Dungeon(_SITE):
    def __init__(self):
        self.rng = __import__("random").Random(1)
        self.ground, self.pieces, self._piece = None, {}, None
        self.o, self.o_y = (0.0, 0.0), BASE
        self.restricted, self.anchors, self.containers, self.doors, self.spots = [], {}, [], [], []

    def piece(self, name, wx, wz, y=BASE):
        """Each piece draws from a seed of its own: changing one leaves the others' stones where they are."""
        self.rng.seed(zlib.crc32(name.encode()))
        super().piece(name, wx, wz, y)

    def end_piece(self, wood=False):
        if wood:                                 # furniture takes the interior kit's wood
            self.IN.piece(self._piece["meshes"], [_ROOM(-50.0, 50.0, -20.0, 20.0, -50.0, 50.0)], cut=())
        super().end_piece()

    # ---- stones -----------------------------------------------------------------------------------
    def cell(self, wide, high, slab=False, bare=(False, False, False, False)):
        """One stone of the sheet for a face wide x high: a map from (0..1, 0..1) to its uv. `bare` (left, right, bottom, top): a side that is an
        edge in the open, not a joint, so the sheet's dark joint is left out there."""
        rng, slab = self.rng, slab or wide < high * 1.3
        u0, u1, v0, v1 = rng.choice(FLOOR_CELLS if slab else WALL_CELLS)
        flip, tip, turn = rng.random() < 0.5, slab and rng.random() < 0.5, slab and rng.random() < 0.5
        ends = [(0.075 if b and not (k > 1 and not slab) else 0.15 if b else 0.0) for k, b in enumerate(bare)]

        def uv(s, t):
            s, t = ends[0] + (1.0 - ends[0] - ends[1]) * s, ends[2] + (1.0 - ends[2] - ends[3]) * t
            s, t = 1.0 - s if flip else s, 1.0 - t if tip else t
            s, t = (t, s) if turn else (s, t)
            return (u0 + (u1 - u0) * s, v0 + (v1 - v0) * t)
        return uv

    def stone(self, mesh, at, u0, u1, v0, v1, w, back, uv, bevel=0.03, bare=(False,) * 4, square=(False, False)):
        """One stone: its face at `w`, its edges falling to `back`, where it meets its neighbours. `at(u, v, w)` gives the world point.
        An edge in the open is cut straight; a `square` side (left, right) has no falling edge: the stone round the corner has it."""
        rng = self.rng
        cut = lambda k: GROOVE if bare[k] else bevel * rng.uniform(0.6, 1.6)
        l = [0.0 if square[0] else cut(0) for _ in range(2)]
        r = [0.0 if square[1] else cut(1) for _ in range(2)]
        inner = [(u0 + l[0], v0 + cut(2)), (u1 - r[0], v0 + cut(2)), (u1 - r[1], v1 - cut(3)), (u0 + l[1], v1 - cut(3))]
        outer = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        to = lambda p: uv((p[0] - u0) / (u1 - u0), (p[1] - v0) / (v1 - v0))
        middle = at((u0 + u1) * 0.5, (v0 + v1) * 0.5, w - math.copysign(0.3, w - back))
        self.quad(mesh, [at(*p, w) for p in inner], [to(p) for p in inner], BLOCK, middle)
        for k in range(4):
            j = (k + 1) % 4
            if (k == 3 and square[0]) or (k == 1 and square[1]):
                continue
            self.quad(mesh, [at(*outer[k], back), at(*outer[j], back), at(*inner[j], w), at(*inner[k], w)], [to(outer[k]), to(outer[j]), to(inner[j]), to(inner[k])], BLOCK, middle)

    def chipped(self, mesh, at, u0, u1, v0, v1, w, back, mat, bevel=0.03):
        side = math.copysign(1.0, w - back)
        self.stone(mesh, at, u0, u1, v0, v1, w, w - side * GROOVE, self.cell(u1 - u0, v1 - v0, True), bevel)

    def great(self, mesh, d, at, s0, s1, rows, holes=(), depth=0.14, size=(0.8, 1.5), corner=None, soffit=False, deep=None):
        """Rows (y0, y1) of old blocks on a face. At an opening the last block turns the corner: its end shows `depth` deep, or as deep as
        `deep(hole)` says. A hole exactly as high as its row is where another stone lies: a joint, not an opening. `corner`: the face's two ends
        are corners in the open; "turn" cuts them, "meet" leaves that to the faces it meets. `soffit`: the row's underside is in the open."""
        rng, fr, c = self.rng, self.face(d), self.out(d, at)
        point = lambda u, v, w: (fr.w(u, w)[0], v, fr.w(u, w)[1])
        for y0, y1 in rows:
            a0, a1 = self.span(d, s0, s1)
            runs = [(a0, a1, None, None)]
            for h in holes:
                if h[3] <= y0 + 0.02 or h[2] >= y1 - 0.02:
                    continue
                b0, b1 = self.span(d, h[0], h[1])
                real = None if abs(h[2] - y0) < 1e-6 and abs(h[3] - y1) < 1e-6 else h
                runs = [q for l, r, p, n in runs for q in (((l, r, p, n),) if b1 <= l or b0 >= r else ((l, b0, p, real), (b1, r, real, n))) if q[1] - q[0] > 0.05]
            for l, r, before, after in runs:
                a = l
                while a < r - 0.02:
                    n = rng.uniform(*size)
                    if r - (a + n) < size[0] * 0.7:
                        n = r - a if r - a < size[1] * 1.15 else (r - a) * rng.uniform(0.42, 0.58)
                    first, last = a <= l + 1e-6, a + n >= r - 1e-6
                    ends = [first and (before is not None or (corner and l == a0)), last and (after is not None or (corner and r == a1))]
                    square = [corner == "meet" and first and l == a0, corner == "meet" and last and r == a1]
                    bare = (bool(ends[0]), bool(ends[1]), soffit, False)
                    self.stone(mesh, point, a + (GROOVE if square[0] else 0.0), a + n - (GROOVE if square[1] else 0.0), y0, y1,
                               c + (0.0 if corner or any(ends) else rng.uniform(-0.014, 0.012)), c - GROOVE, self.cell(n, y1 - y0, bare=bare), bare=bare, square=square)
                    for hole, u, s in ((before if first else None, a, 1.0), (after if last else None, a + n, -1.0)):
                        reach = 0.0 if hole is None else depth if deep is None else deep(hole)
                        if reach > GROOVE + 0.01:          # the block's end, in the opening
                            uv = self.cell(reach, y1 - y0, True, (True, reach < 0.2, False, False))
                            self.quad(mesh, [point(u, y0, c - GROOVE), point(u, y0, c - reach), point(u, y1, c - reach), point(u, y1, c - GROOVE)],
                                      [uv(0.0, 0.0), uv(1.0, 0.0), uv(1.0, 1.0), uv(0.0, 1.0)], BLOCK, point(u + s * 0.5, (y0 + y1) * 0.5, c - reach * 0.5))
                    a += n

    def slabs(self, mesh, x0, x1, z0, z1, y, up=True, hole=None, size=(0.85, 1.6), thick=0.12, mat=None):
        """Flagstones or ceiling slabs, their shown faces level at y, round an opening (x0, x1, z0, z1). Their joints are drawn, not cut."""
        rng = self.rng
        if mat == OLD:
            self.level(mesh, x0, x1, z0, z1, y, OLD, up)
            return
        bands = [(z0, z1, ((x0, x1),))]
        if hole:
            bands = [(z0, hole[2], ((x0, x1),)), (hole[2], hole[3], ((x0, hole[0]), (hole[1], x1))), (hole[3], z1, ((x0, x1),))]
        for b0, b1, runs in bands:
            for r0, r1 in runs:
                if b1 - b0 < 0.03 or r1 - r0 < 0.03:
                    continue
                n = max(1, int(round((b1 - b0) / (sum(size) * 0.45))))
                cuts = [0.0] + [(k + rng.uniform(-0.16, 0.16)) / n for k in range(1, n)] + [1.0]
                for k in range(n):
                    l0, l1, a = b0 + (b1 - b0) * cuts[k], b0 + (b1 - b0) * cuts[k + 1], r0
                    while a < r1 - 0.03:
                        w = rng.uniform(*size)
                        w = r1 - a if r1 - (a + w) < size[0] * 0.6 else w
                        uv = self.cell(w, l1 - l0, True)
                        self.quad(mesh, [(a, y, l0), (a + w, y, l0), (a + w, y, l1), (a, y, l1)], [uv(0.0, 0.0), uv(1.0, 0.0), uv(1.0, 1.0), uv(0.0, 1.0)],
                                  BLOCK, (a + w * 0.5, y + (-1.0 if up else 1.0), (l0 + l1) * 0.5))
                        a += w

    def straw_bed(self, x, z, y, yaw):
        """A heap of old straw a man has slept on: loose stalks all round it, a coarse blanket thrown over. Lies along z.
        The straw is walked over (part Straw, out of the bake); the blanket alone stops a walk."""
        m, rng, fr = self.parts["Straw"], self.rng, Frame(x, z, NORTH)
        self.soft(m, fr, -0.46, 0.46, -0.98, 0.98, y, y + 0.12, STRAW, 0.02, n=7, k=11, edge=3.4)
        for k in range(130):
            t, r = rng.uniform(0.0, 2.0 * math.pi), rng.uniform(0.72, 1.22)
            px, pz = min(abs(math.cos(t)) ** 0.6 * r * 0.44, 0.52), abs(math.sin(t)) ** 0.6 * r * 0.98
            px, pz = math.copysign(px, math.cos(t)), math.copysign(pz, math.sin(t))
            px *= 1.45 if px > 0.0 else 1.0                                   # kicked out into the room, never into the wall
            h, a, ln, w = y + 0.008 + max(0.0, 1.02 - r) * 0.3 + rng.uniform(0.0, 0.02), t + rng.gauss(0.0, 0.8), rng.uniform(0.06, 0.15), rng.uniform(0.003, 0.0055)
            u, v, tip = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a)), rng.uniform(-0.006, 0.03)
            if px - abs(u[0]) * ln < -0.53:
                u = (0.0, 1.0); v = (-1.0, 0.0)                               # not into the wall beside it
            pts = [(x + px + u[0] * i * ln + v[0] * j * w, h + (tip if i > 0 else 0.0), z + pz + u[1] * i * ln + v[1] * j * w) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            s = rng.random()
            self.quad(m, pts, [(s, 0.006), (s + ln * 2.0, 0.006), (s + ln * 2.0, 0.044), (s, 0.044)], STRAW, (x + px, y - 2.0, z + pz))
        self.coarse(Frame(x, z, yaw), y + 0.115)

    def sheet(self, mesh, rows, uv, mat, under):
        """A cloth or a heap: a grid of world points, smooth, seen from the side away from `under`."""
        blend, normal = _F["to_blender"], _F["_normal"]
        base, k = len(mesh.verts), len(rows[0])
        mesh.verts.extend(blend(self.P(*p)) for row in rows for p in row)
        c = blend(self.P(*under))
        mid = base + (len(rows) // 2) * k + k // 2
        q = [mesh.verts[i] for i in (mid, mid + k if len(rows) // 2 < len(rows) - 1 else mid - k, mid + 1 if k // 2 < k - 1 else mid - 1)]
        turned = sum(n * (p - o) for n, p, o in zip(normal(*q), q[0], c)) < 0
        for i in range(len(rows) - 1):
            for j in range(k - 1):
                ids = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                ids = ids[::-1] if turned else ids
                mesh.faces.append([base + a * k + b for a, b in ids])
                mesh.uvs.append([uv(a, b) for a, b in ids]), mesh.mats.append(mat), mesh.smooth.append(True)

    # ---- shapes -----------------------------------------------------------------------------------
    def cham(self, mesh, fr, a0, a1, y0, y1, c0, c1, bevel, mat, tile=2.0, foot=True):
        """A box with its edges taken off. `foot` False: no underside."""
        lo, hi, du, dv = (a0, y0, c0), (a1, y1, c1), self.rng.random(), self.rng.random()
        mid = [(p + q) * 0.5 for p, q in zip(lo, hi)]

        def world(p):
            x, z = fr.w(p[0], p[2])
            return (x, p[1], z)

        def corner(s, axis):                     # the corner of signs s, as the face across `axis` has it
            return tuple((hi[k] if s[k] else lo[k]) + (0.0 if k == axis else (-bevel if s[k] else bevel)) for k in range(3))

        def put(pts, flat):
            u, v = [k for k in range(3) if k != flat]
            self.quad(mesh, [world(p) for p in pts], [(du + p[u] / tile, dv + p[v] / tile) for p in pts], mat, world(mid))
        for axis in range(3):
            u, v = [k for k in range(3) if k != axis]
            for side in (0, 1):
                if axis == 1 and not side and not foot:
                    continue
                pts = []
                for i, j in ((0, 0), (1, 0), (1, 1), (0, 1)):
                    s = [0, 0, 0]
                    s[axis], s[u], s[v] = side, i, j
                    pts.append(corner(s, axis))
                put(pts, axis)
            for i in (0, 1):                     # the four edges that run along `axis`
                for j in (0, 1):
                    if not foot and ((u == 1 and not i) or (v == 1 and not j)):
                        continue
                    p, q = [0, 0, 0], [0, 0, 0]
                    p[u], q[u], p[v], q[v], q[axis] = i, i, j, j, 1
                    put([corner(p, u), corner(q, u), corner(q, v), corner(p, v)], u)
        for s in [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]:
            if foot or s[1]:
                put([corner(s, 0), corner(s, 1), corner(s, 2)], 1)

    def soft(self, mesh, fr, a0, a1, c0, c1, y0, y1, mat, rise, n=7, k=5, edge=5.0, tile=1.0):
        """A low heap or a mattress: a sheet that comes down to y0 all round."""
        rows = []
        for i in range(n + 1):
            row = []
            for j in range(k + 1):
                u, v = i / n, j / k
                e = min(1.0, edge * min(u, 1.0 - u, v, 1.0 - v))
                loose = 0.045 if mat == STRAW else 0.0                        # a heap has no straight side
                x, z = fr.w(a0 + (a1 - a0) * u + self.rng.uniform(-loose, loose), c0 + (c1 - c0) * v + self.rng.uniform(-loose, loose))
                row.append((x, y0 + (y1 - y0) * e + (self.rng.uniform(-rise, rise) if e > 0 else 0.0), z))
            rows.append(row)
        x, z = fr.w((a0 + a1) * 0.5, (c0 + c1) * 0.5)
        self.sheet(mesh, rows, lambda i, j: ((a1 - a0) * i / n / tile, 0.07 + 0.92 * j / k if mat == STRAW else (c1 - c0) * j / k / tile), mat, (x, y0 - 3.0, z))

    def drape(self, mesh, fr, across, c0, c1, n, mat, fold=0.012, foot=None):
        """A blanket pulled over a bed: `across` is its section (a, y) from side to side, carried from c0 to c1 with folds in it. `foot`: how low
        it hangs over its c0 end."""
        rng = self.rng
        waves = [(rng.uniform(3.0, 9.0), rng.uniform(-6.0, 6.0), rng.uniform(0.0, 6.3)) for _ in range(3)]
        mid = max(y for _, y in across)
        rows = []
        for i in range(n + 1):
            c = c0 + (c1 - c0) * i / n
            row = []
            for a, y in across:
                w = sum(math.sin(p * c + q * a + r) for p, q, r in waves) / 3.0
                top = y > mid - 0.05
                x, z = fr.w(a + (0.0 if top else math.copysign(fold * (0.6 + 0.6 * w), a)), c + (rng.uniform(-0.012, 0.012) if 0 < i < n else 0.02 * w))
                row.append((x, y + (fold * (0.5 + 0.5 * w) if top else 0.02 * w), z))
            rows.append(row)
        if foot is not None:
            low = []
            for a, y in across:
                x, z = fr.w(a, c0 - 0.03)
                low.append((x, min(y, foot + 0.015 * math.sin(7.0 * a)), z))
            rows.insert(0, low)
        run = [0.0]
        for p, q in zip(across, across[1:]):
            run.append(run[-1] + math.hypot(q[0] - p[0], q[1] - p[1]))
        x, z = fr.w(0.0, (c0 + c1) * 0.5)
        shift = rng.random()
        self.sheet(mesh, rows, lambda i, j: (shift + run[j], (c1 - c0) * i / n), mat, (x, mid - 0.4, z))

    def iron(self, mesh, fr, a0, a1, y0, y1, c0, c1, skip=()):
        x, z = fr.w((a0 + a1) * 0.5, (c0 + c1) * 0.5)
        mesh.framed(self.P(x, (y0 + y1) * 0.5, z), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az), ((a1 - a0) * 0.5, (y1 - y0) * 0.5, (c1 - c0) * 0.5), 0, IRON, skip=skip, mode="iron")

    # ---- rooms ------------------------------------------------------------------------------------
    @staticmethod
    def ways(room, d):
        """What another box of air opens in the wall that looks along d: (s0, s1, y0, y1)."""
        x0, x1, z0, z1, f, c = room[:6]
        at = {EAST: x0, WEST: x1, NORTH: z0, SOUTH: z1}[d]
        out = []
        for b in [r[:6] for r in ROOMS.values()] + list(BESIDE):
            if b == room[:6]:
                continue
            across, along, mine = (b[0:2], b[2:4], (z0, z1)) if d[0] else (b[2:4], b[0:2], (x0, x1))
            touches = across[1] if d[0] + d[1] > 0 else across[0]
            s0, s1, y0, y1 = max(mine[0], along[0]), min(mine[1], along[1]), max(f, b[4]), min(c, b[5])
            if abs(touches - at) < 1e-6 and s1 - s0 > 0.05 and y1 - y0 > 0.1:
                out.append((s0, s1, y0, y1))
        return at, out

    @staticmethod
    def past(d, at, s, step, y, back=0.1):
        """How far a wall's backing may run past its end at `s` (towards `step`): not at all where that would stand in another room."""
        sign = d[0] + d[1]
        p, q = at - sign * back, s + step * 0.06
        x, z = (p, q) if d[0] else (q, p)
        air = [v[:6] for v in ROOMS.values()] + list(BESIDE)
        return 0.0 if any(b[0] < x < b[1] and b[2] < z < b[3] and b[4] - 0.01 <= y <= b[5] + 0.01 for b in air) else 1.0

    @staticmethod
    def rows(y0, y1, holes, course, breaks=()):
        """Courses from y0 to y1, one ending at the head of every opening."""
        ys = sorted({y0, y1} | {h[3] for h in holes if y0 + 0.2 < h[3] < y1 - 0.2} | {b for b in breaks if y0 < b < y1})
        out = []
        for a, b in zip(ys, ys[1:]):
            n = max(1, int(round((b - a) / course)))
            pick = __import__("random").Random(int(round(a * 100)) * 31 + n)     # no two courses quite alike, the same all round a room
            cuts = [a] + [a + (b - a) * (k + pick.uniform(-0.14, 0.14)) / n for k in range(1, n)] + [b]
            out += list(zip(cuts, cuts[1:]))
        return out

    def old_wall(self, mesh, d, at, s0, s1, y0, y1, holes, course=0.66, size=(0.8, 1.55), lint=0.42, breaks=()):
        """Old blocks on a face with one long stone over each opening."""
        cut = self.to_floor(holes)
        for row in self.rows(y0, y1, holes, course, breaks):
            over = [(max(s0, h[0] - lint), min(s1, h[1] + lint)) for h in holes if abs(h[3] - row[0]) < 0.01]
            self.great(mesh, d, at, s0, s1, (row,), list(cut) + [(a, b, row[0], row[1]) for a, b in over], size=size, deep=lambda h: self.thick(d, at, h))
            for a, b in over:
                self.great(mesh, d, at + (d[0] + d[1]) * 0.012, a, b, (row,), size=(b - a + 0.1, b - a + 0.2), soffit=True)

    @staticmethod
    def thick(d, at, hole):
        """How deep the end of a block goes in an opening: half the wall between two rooms, up to the stair's own blocks at a stair."""
        k, mid = (0, 2) if d[0] else (2, 0), (hole[0] + hole[1]) * 0.5
        for name, r in ROOMS.items():
            if name.startswith("Way") and min(abs(r[k[0]] - at), abs(r[k[0] + 1] - at)) < 1e-6 and r[k[1]] < mid < r[k[1] + 1]:
                far, t = r[k[0]] + r[k[0] + 1] - at, r[k[0] + 1] - r[k[0]]
                for other, o in ROOMS.items():
                    if not other.startswith("Way") and min(abs(o[k[0]] - far), abs(o[k[0] + 1] - far)) < 1e-6 and o[k[1]] < mid < o[k[1] + 1]:
                        return t * 0.5
                return t if name == "Way_Bailey" else t - 0.14
        return 0.0                                                            # the gate: the underkeep's own sides are there

    def room(self, name, floor_hole=None, ceiling_hole=None, **kw):
        x0, x1, z0, z1, f, c, style = r = ROOMS[name]
        t, floor, way = self.parts["Tower"], self.parts["Floor"], name.startswith("Way")
        for d in (EAST, WEST, NORTH, SOUTH):
            at, holes = self.ways(r, d)
            s0, s1 = (z0, z1) if d[0] else (x0, x1)
            if any(h[0] <= s0 + 1e-6 and h[1] >= s1 - 1e-6 and h[2] <= f + 1e-6 and h[3] >= c - 1e-6 for h in holes):
                continue                         # all of it is open
            sign = d[0] + d[1]
            top = c + 0.05 if style == O else min(SPLIT, c)                   # past the ceiling, so its falling edge hides behind it
            if not way:                                                       # a way's sides are the ends of its neighbours' blocks
                self.old_wall(t, d, at, s0, s1, f - 0.1, top, holes, **({"course": 0.55, "size": (0.65, 1.3)} if style != O else kw))
            if name == "Way_Down":                                            # the hall's stones stop at SPLIT, the stair's own reach in 0.14
                self.panel(t, d, at, s0 - 0.022, s1 - 0.13, SPLIT - 0.03, c + 0.05, OLD)
            if style != O and c > SPLIT:
                cut = [h for h in holes if h[3] > SPLIT]
                if way:
                    self.panel(t, d, at, s0 - 0.022, s1 + 0.022, SPLIT - 0.03, c + 0.05, OLD, cut)
                else:
                    self.panel(t, d, at - sign * 0.022, s0 - 0.03 * self.past(d, at, s0, -1.0, 2.0, 0.022), s1 + 0.03 * self.past(d, at, s1, 1.0, 2.0, 0.022), SPLIT - 0.03, c + 0.05, OLD, cut)
                fr = self.face(d)
                for h in cut:                    # the Company's lintel over each opening
                    a0, a1 = self.span(d, max(s0, h[0] - 0.28), min(s1, h[1] + 0.28))
                    if c - h[3] > 0.12:
                        self.block(t, fr, a0, a1, h[3], min(c, h[3] + 0.3), self.out(d, at) - 0.12, self.out(d, at) + 0.015, DRESSED, skip=((2, 0),))
            self.solid_wall("Wall_" + name, d, at, at - sign * 0.24, s0 - 0.2 * self.past(d, at, s0, -1.0, f + 0.3), s1 + 0.2 * self.past(d, at, s1, 1.0, f + 0.3), f - 0.3, c + 0.2, holes)
        big = (0.9, 1.7) if style == O else (0.75, 1.45)
        self.slabs(floor, x0, x1, z0, z1, f, size=big, hole=floor_hole)
        if style == T:
            pass
        elif style == C and c > 3.0:
            self.level(t, x0 - 0.03, x1 + 0.03, z0 - 0.03, z1 + 0.03, c, OLD, up=False)
        else:
            self.slabs(t, x0, x1, z0, z1, c, up=False, hole=ceiling_hole, size=(1.3, 2.4), mat=OLD if way and style == C else WORN)
        air = [v[:6] for v in ROOMS.values()] + list(BESIDE)
        for y, up in ((f - 0.055, True), (c + 0.055, False)):                 # the bed under a floor or over a ceiling runs on into the walls, never into a room
            for a0, a1, b0, b1 in ((x0 - 0.13, x0, z0 - 0.13, z1 + 0.13), (x1, x1 + 0.13, z0 - 0.13, z1 + 0.13), (x0, x1, z0 - 0.13, z0), (x0, x1, z1, z1 + 0.13)):
                if not any(b[0] < a1 - 1e-6 and b[1] > a0 + 1e-6 and b[2] < b1 - 1e-6 and b[3] > b0 + 1e-6 and b[4] < y < b[5] for b in air):
                    self.level(t if not up else floor, a0, a1, b0, b1, y, WORN, up)
        for y0, y1, hole, tag in ((f - 0.3, f, floor_hole, "Floor_"), (c, c + 0.2, ceiling_hole, "Ceiling_")):
            if hole:
                for a0, a1, b0, b1 in ((x0, x1, z0, hole[2]), (x0, x1, hole[3], z1), (x0, hole[0], hole[2], hole[3]), (hole[1], x1, hole[2], hole[3])):
                    if a1 - a0 > 0.01 and b1 - b0 > 0.01:
                        self.solid(tag + name, a0, a1, y0, y1, b0, b1)
            else:
                self.solid(tag + name, x0, x1, y0, y1, z0, z1)
        self.anchor("room" + name.replace("_", ""), x0, x1, z0, z1, f, c)

    def hood(self, x0, x1, z0, z1, y0, y1, ways=(), top=(), foot=()):
        """A black box round a level, seen from inside only: what shows through a hairline between two stones is dark, not the sky.
        `ways`: (direction its face looks, s0, s1, y0, y1) left open in its sides; `top`, `foot`: (x0, x1, z0, z1) left open there."""
        m = self.parts["Hood"]
        for d, at, s0, s1 in ((EAST, x0, z0, z1), (WEST, x1, z0, z1), (NORTH, z0, x0, x1), (SOUTH, z1, x0, x1)):
            self.panel(m, d, at, s0, s1, y0, y1, DARK, [w[1:] for w in ways if w[0] == d])
        for y, up, holes in ((y0, True, foot), (y1, False, top)):
            for a0, a1, b0, b1 in ([(x0, x1, z0, z1)] if not holes else [q for h in holes for q in ((x0, x1, z0, h[2]), (x0, x1, h[3], z1), (x0, h[0], h[2], h[3]), (h[1], x1, h[2], h[3]))]):
                self.level(m, a0, a1, b0, b1, y, DARK, up)

    def pillar(self, x, z, half, y0, y1):
        t = self.parts["Tower"]

        def drum(h, rows):
            for d in (NORTH, EAST, SOUTH, WEST):
                s = d[0] + d[1]
                mid, along = (x, z) if d[0] else (z, x)
                self.great(t, d, mid + s * h, along - h, along + h, rows, size=(2 * h + 0.1, 2 * h + 0.2), corner="meet" if d[0] else "turn")
        cap, foot = half + 0.2, half + 0.2
        drum(foot, ((y0 - 0.1, y0 + 0.5),))
        drum(half, self.rows(y0 + 0.5, y1 - 0.6, (), 0.9))
        drum(cap, ((y1 - 0.6, y1),))
        self.level(t, x - foot + 0.02, x + foot - 0.02, z - foot + 0.02, z + foot - 0.02, y0 + 0.49, WORN)
        self.level(t, x - cap + 0.02, x + cap - 0.02, z - cap + 0.02, z + cap - 0.02, y1 - 0.59, WORN, up=False)
        self.solid("Pillar", x - half, x + half, y0, y1, z - half, z + half)
        self.solid("Pillar_Foot", x - foot, x + foot, y0, y0 + 0.5, z - foot, z + foot)

    # ---- stairs -----------------------------------------------------------------------------------
    def flight(self, name, fr, n, rise, going, y0, half, mat, dip, landing=0.0):
        """`n` single slabs climbing along +a from a = 0, each worn down by `dip` in its middle, and the ramp that is walked on."""
        m, us = self.parts["Steps"], (-1.0, -0.6, -0.2, 0.2, 0.6, 1.0)
        sag = lambda u: dip * (1.0 - u * u)
        for k in range(n):
            a, y, b, du = k * going, y0 + (k + 1) * rise, 0.022, self.rng.random()
            inside = fr.w(a + going * 0.5, 0.0)
            inside = (inside[0], y - 1.0, inside[1])
            pt = lambda a_, y_, c_: (fr.w(a_, c_)[0], y_, fr.w(a_, c_)[1])
            back = fr.w(a + 3.0, 0.0)
            for u, v in zip(us, us[1:]):
                c0, c1, s0, s1 = u * half, v * half, sag(u), sag(v)
                q = [(a + b, y - s0, c0), (a + b, y - s1, c1), (a + going + 0.03, y - s1 * 0.5, c1), (a + going + 0.03, y - s0 * 0.5, c0)]
                self.quad(m, [pt(*p) for p in q], [(du + p[2] / 2.0, p[0] / 2.0) for p in q], mat, inside)
                q = [(a, y - s0 - b, c0), (a, y - s1 - b, c1), (a + b, y - s1, c1), (a + b, y - s0, c0)]
                self.quad(m, [pt(*p) for p in q], [(du + p[2] / 2.0, p[1] / 2.0) for p in q], mat, (back[0], y - 3.0, back[1]))
                q = [(a, y - rise - dip - 0.04, c0), (a, y - rise - dip - 0.04, c1), (a, y - s1 - b, c1), (a, y - s0 - b, c0)]
                self.quad(m, [pt(*p) for p in q], [(du + p[2] / 2.0, p[1] / 2.0) for p in q], mat, (back[0], y - rise * 0.5, back[1]))
        run, slope = n * going, math.atan2(rise, going)
        lo, hi = -going * 0.5 - 0.1, run - going * 0.5
        mid_a, mid_y = (lo + hi) * 0.5, y0 + ((lo + hi) * 0.5 + going * 0.5) * rise / going
        x, z = fr.w(mid_a + math.sin(slope) * 0.075, 0.0)
        self._piece["walk"].append({"name": name, "centre": [round(v, 4) for v in self.P(x, mid_y - math.cos(slope) * 0.075, z)],
                                    "size": [round((hi - lo) / math.cos(slope), 4), 0.15, round(half * 2.0, 4)], "euler": [0.0, round(fr.yaw, 3), round(math.degrees(slope), 3)]})
        self.collider(name + "_Head", fr, run - going * 0.5 - 0.05, run + landing, y0 + n * rise - 0.3, y0 + n * rise, -half, half)
        for k in range(1, 6):
            a = run * k / 6.0
            top = y0 + (a - going * 0.5) * rise / going - 0.12
            self.collider("%s_Body_%d" % (name, k), fr, a, a + run / 6.0, top - 0.5, top, -half, half)
        self.anchor(name[0].lower() + name[1:].replace("_", ""), *fr.w(0.0, 0.0), y0, *fr.w(run, 0.0), y0 + n * rise, half * 2.0, rise, going)

    def stair_down(self):
        s = DOWN
        (x0, x1), (e0, e1), rise, going = s["x"], s["ends"], s["rise"], s["going"]
        self.piece("Stair_Down", 36.7, s["top"], U)
        t, floor = self.parts["Tower"], self.parts["Floor"]
        self.flight("Stair_Down", Frame(36.7, s["foot"], WEST), s["n"], rise, going, D, (x1 - x0) * 0.5, WORN, 0.03, e1 - s["top"])
        self.slabs(floor, x0, x1, e0, s["foot"], D, size=(0.9, 1.6))
        self.slabs(floor, x0, x1, s["top"] + going, e1, U, size=(0.9, 1.6))
        self.solid("Floor_Foot", x0, x1, D - 0.3, D, e0, s["foot"])
        # the ceiling comes down in thick slabs, one to four steps
        lids = [(s["top"], e1, U + 2.9)]
        for g in range(7):
            z1 = s["top"] - 4 * going * g
            lids.append((z1 - 4 * going if g < 6 else s["foot"] - 0.5, z1, U - rise * 4 * (g + 1) + 3.2))
        lids.append((e0, s["foot"] - 0.5, D + 2.6))
        for k, (a, b, y) in enumerate(lids):
            self.chipped(t, lambda u, v, h: (u, h, v), x0 + 0.004, x1 - 0.004, a + 0.004, b - 0.004, y, y + 0.14, WORN)
            self.level(t, x0 - 0.05, x1 + 0.05, a - (0.02 if k < len(lids) - 1 else 0.12), b + (0.02 if k else 0.12), y + 0.05, WORN, up=False)
            self.solid("Lid_%d" % k, x0, x1, y, y + 0.25, a, b)
            if k:
                self.great(t, NORTH, b, x0, x1, ((y, lids[k - 1][2] + 0.1),), size=(2.4, 2.5), soffit=True)
                self.panel(t, NORTH, b - 0.1, x0 - 0.1, x1 + 0.1, y + 0.02, lids[k - 1][2] + 0.1, WORN)
        holes = [(-44.0, -42.6, U, 2.6), (-59.3, -57.7, D, -4.4)]

        def floor_at(z):
            return U if z > s["top"] else D if z < s["foot"] else D + rise * (1 + int((z - s["foot"]) / going))

        def lid_at(z):
            return next((y for a, b, y in lids if a <= z <= b), lids[0][2])
        for d, at, cut in ((EAST, x0, holes), (WEST, x1, [])):
            sign = d[0] + d[1]
            for y0, y1 in self.rows(D - 0.1, U + 3.0, holes, 0.78, (U,)):
                zs = [z for z in (e0 + 0.06 * k for k in range(int((e1 - e0) / 0.06) + 1)) if floor_at(z) < y1 + 0.05 and lid_at(z) > y0 - 0.05]
                a, b = max(e0, min(zs) - 0.15), min(e1, max(zs) + 0.15)
                over = [(max(a, h[0] - 0.4), min(b, h[1] + 0.4)) for h in cut if abs(h[3] - y0) < 0.01]
                self.great(t, d, at, a, b, ((y0, y1),), self.to_floor(cut) + [(p, q, y0, y1) for p, q in over], size=(1.0, 2.0))
                for p, q in over:
                    self.great(t, d, at + sign * 0.012, p, q, ((y0, y1),), size=(4.0, 4.1), soffit=True)
                self.panel(t, d, at - sign * 0.1, a - 0.1, b + 0.1, y0 - 0.02, y1 + 0.02, WORN, self.to_floor(cut))
            self.solid_wall("Side", d, at, at - sign * 0.3, e0, e1, D - 0.3, U + 3.2, cut)
        for d, at, y0, y1 in ((SOUTH, e1, U, U + 2.95), (NORTH, e0, D, D + 2.65)):
            sign = d[0] + d[1]
            self.great(t, d, at, x0, x1, self.rows(y0 - 0.1, y1, (), 0.78), size=(0.9, 1.6))
            self.panel(t, d, at - sign * 0.1, x0 - 0.12, x1 + 0.12, y0 - 0.2, y1 + 0.1, WORN)
            self.solid_wall("End", d, at, at - sign * 0.3, x0 - 0.3, x1 + 0.3, y0 - 0.3, y1 + 0.2)
        for x, z, y0, y1, out in ((x1 - 0.022, -48.6, -2.6, 0.9, WEST), (x0 + 0.022, -50.6, -3.6, -0.4, EAST), (x1 - 0.022, -54.3, -5.6, -2.6, WEST)):   # where water runs down the stone
            self.mark(self.MARK_SOOT, (x - self.o[0], z - 0.55 - self.o[1]), (x - self.o[0], z + 0.55 - self.o[1]), 0.4, 0.0, up=(y0 - self.o_y, y1 - self.o_y, out))
        self.end_piece()

    def slant(self, mesh, d, at, z0, z1, low, top, cuts, mat=OLD):
        """A masonry wall along z between two broken lines `low(z)` and `top(z)`, cut at `cuts`; `d` is the way it looks."""
        zs = sorted({z0, z1} | {c for c in cuts if z0 < c < z1})
        for a, b in zip(zs, zs[1:]):
            e = 1e-4
            pts = [(at, low(a + e), a), (at, low(b - e), b), (at, top(b - e), b), (at, top(a + e), a)]
            self.quad(mesh, pts, [(p[2] / MASONRY_TILE, p[1] / MASONRY_TILE) for p in pts], mat, (at - d[0], (pts[0][1] + pts[2][1]) * 0.5, (a + b) * 0.5))

    def stair_up(self):
        """Two flights to the bailey and the stone shelter over their head."""
        s, h = UP, SHELTER
        n, g, r = s["n"], s["going"], s["rise"]
        (a0, a1), (b0, b1), (t0, t1), foot = s["first"], s["second"], s["turn"], s["foot"]
        turn, tilt = U + n * r, r / g
        self.piece("Stair_Bailey", 26.25, foot, U)
        t, floor = self.parts["Tower"], self.parts["Floor"]
        self.flight("Stair_Lower", Frame((a0 + a1) * 0.5, foot, EAST), n, r, g, U, (a1 - a0) * 0.5, WORN, 0.02, 0.1)
        self.flight("Stair_Upper", Frame((b0 + b1) * 0.5, t1, WEST), n, r, g, turn, (b1 - b0) * 0.5, WORN, 0.02, h["inn"][2] - t1 - n * g)
        self.slabs(floor, a0, a1, foot, -47.6, U)
        self.slabs(floor, b0, a1, t0, t1, turn)
        self.slabs(floor, b0, b1, t1 + n * g, h["inn"][2], BASE)
        self.solid("Floor_Foot", a0, a1, U - 0.3, U, foot, -47.6)
        self.solid("Floor_Turn", b0, a1, turn - 0.3, turn, t0, t1)
        low1 = lambda z: U if z > foot else turn if z < t1 else U + (foot - z) * tilt
        low2 = lambda z: turn if z < t1 else min(BASE, turn + (z - t1) * tilt)
        over = r + s["head"]
        top1 = lambda z: min(U + (foot - min(z, foot)) * tilt, turn) + over
        top2 = lambda z: min(turn + max(0.0, z - t1) * tilt + over, h["ceiling"])
        z_flat = t1 + (h["ceiling"] - turn - over) / tilt                     # where the ceiling meets the shelter's own
        cuts = (foot, t1, z_flat, t1 + n * g)
        below, above = (lambda f: lambda z: f(z) - 0.45), (lambda f: lambda z: f(z) + 0.05)
        inner = h["inn"][2]
        for d, at, z0, z1, lo, hi in ((EAST, a0, t1, -47.6, low1, top1), (WEST, a1, t0, -47.6, low1, top1), (EAST, b0, t0, inner, low2, top2), (WEST, b1, t1, inner, low2, top2)):
            self.slant(t, d, at, z0, z1, below(lo), above(hi), cuts)
        for d, at, end in ((EAST, a0, -51.0), (WEST, a1, -51.0)):             # the old foot dies out under the first steps
            for y0, y1 in ((U - 0.1, 1.02), (1.02, SPLIT)):
                self.great(t, d, at + (d[0] + d[1]) * 0.03, max(end, foot - (y1 - U) / tilt - 0.4), -47.6, ((y0, y1),))
        # the wall between the flights ends at the turn; the turn's far wall; the wall round the hall's door
        self.panel(t, SOUTH, t1, b1, a0, turn - 0.3, turn + over + 0.05, OLD)
        self.panel(t, NORTH, t0, b0, a1, turn - 0.3, turn + over + 0.05, OLD)
        door = (26.7, 28.2, U, 2.5)
        self.panel(t, SOUTH, -47.6, a0, a1, U - 0.2, U + over + 0.05, OLD, self.to_floor([door]))
        # ceilings
        for x0, x1, pts in ((a0, a1, ((-47.6, top1(foot)), (foot, top1(foot)), (t1, turn + over))), (b0, a1, ((t1, turn + over), (t0, turn + over))),
                            (b0, b1, ((t1, turn + over), (z_flat, h["ceiling"]), (inner, h["ceiling"])))):
            for (za, ya), (zb, yb) in zip(pts, pts[1:]):
                q = [(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)]
                self.quad(t, q, [(p[0] / MASONRY_TILE, p[2] / MASONRY_TILE) for p in q], OLD, ((x0 + x1) * 0.5, max(ya, yb) + 3.0, (za + zb) * 0.5))
        for tag, fr, half, y0, runs in (("Lid_Lower", Frame((a0 + a1) * 0.5, foot, EAST), (a1 - a0) * 0.5, U + over, n * g), ("Lid_Upper", Frame((b0 + b1) * 0.5, t1, WEST), (b1 - b0) * 0.5, turn + over, z_flat - t1)):
            ang = math.atan(tilt)
            x, z = fr.w(runs * 0.5 - math.sin(ang) * 0.1, 0.0)
            self._piece["colliders"].append({"name": tag, "centre": [round(v, 4) for v in self.P(x, y0 + runs * 0.5 * tilt + math.cos(ang) * 0.1, z)],
                                             "size": [round(runs / math.cos(ang), 4), 0.2, round(half * 2.0, 4)], "euler": [0.0, round(fr.yaw, 3), round(math.degrees(ang), 3)]})
        self.solid("Lid_Turn", b0, a1, turn + over, turn + over + 0.2, t0, t1)
        self.solid("Lid_Lobby", a0, a1, U + over, U + over + 0.2, foot, -47.6)
        self.solid("Lid_Shelter", b0, b1, h["ceiling"], h["ceiling"] + 0.05, z_flat, inner)
        self.solid("Side_West", b0 - 0.24, b0, turn - 0.3, h["ceiling"], t0, inner)
        self.solid("Side_East", a1, a1 + 0.24, U - 0.3, turn + over + 0.2, t0, -47.6)
        self.solid("Side_Middle", b1, a0, U - 0.3, turn + over + 0.2, t1, -47.6)
        self.solid("Side_Shelter", b1, b1 + 0.24, turn, h["ceiling"], t1, inner)
        self.solid("Turn_End", b0 - 0.24, a1 + 0.24, turn - 0.3, turn + over + 0.2, t0 - 0.24, t0)
        self.solid_wall("Lobby", SOUTH, -47.6, -47.4, a0, a1, U - 0.3, U + over + 0.2, [door])
        self.shelter(t, floor)
        self.end_piece()

    def shelter(self, t, floor):
        h = SHELTER
        (x0, x1, z0, z1), (i0, i1, inner), (d0, d1), head, eaves, ridge = h["out"], h["inn"], h["door"], h["head"], h["eaves"], h["ridge"]
        xm = (x0 + x1) * 0.5
        door = (d0, d1, BASE, head)
        old = 10.75
        for d, at, s0, s1, cut in ((NORTH, z1, x0, x1, [door]), (SOUTH, z0, x0, x1, []), (EAST, x1, z0, z1, []), (WEST, x0, z0, z1, [])):
            sign = d[0] + d[1]
            for k, (y0, y1) in enumerate(((9.4, 10.1), (10.1, old))):
                self.great(t, d, at + sign * 0.05, s0 - 0.05, s1 + 0.05, ((y0, y1),), self.to_floor(cut), size=(0.8, 1.4), depth=0.3, corner="meet" if d[0] else "turn")
            self.panel(t, d, at, s0, s1, 9.4, eaves + 0.02, OLD, self.to_floor(cut))
            self.solid_wall("Shelter", d, at, at - sign * 0.6, s0, s1, 9.4, eaves, cut)
            if d in (NORTH, SOUTH):
                q = [(x0, eaves, at), (x1, eaves, at), (xm, ridge - 0.06, at)]
                self.quad(t, q, [(p[0] / MASONRY_TILE, p[1] / MASONRY_TILE) for p in q], OLD, (xm, eaves + 0.2, at - sign))
        self.reveal(t, NORTH, z1, door, inner, mat=OLD, skip=("sill",))
        self.panel(t, SOUTH, inner, i0, i1, BASE - 0.2, h["ceiling"] + 0.05, OLD, self.to_floor([door]))
        fr = self.face(NORTH)
        self.cham(t, fr, d0 - 0.35, d1 + 0.35, head, head + 0.34, z1 - 0.2, z1 + 0.05, 0.025, DRESSED, tile=1.5)
        self.cham(floor, fr, d0 - 0.12, d1 + 0.12, BASE - 0.35, BASE + 0.015, inner, z1 + 0.18, 0.025, WORN)
        self.solid("Threshold", d0 - 0.1, d1 + 0.1, BASE - 0.35, BASE + 0.015, inner, z1 + 0.18)
        # the roof: heavy split slabs in three courses, each lapping the one below, over a closed skin
        e, run0, run1 = 0.26, z0 - 0.2, z1 + 0.32
        fall = (ridge - eaves) / (xm - x0)
        ang = math.atan(fall)
        for s in (-1.0, 1.0):
            edge = xm + s * (xm - x0 + e)
            y_edge = eaves - e * fall
            for lift, up in ((0.0, True), (-0.06, False)):
                q = [(edge, y_edge + lift, run0 + 0.05), (edge, y_edge + lift, run1 - 0.05), (xm, ridge + lift, run1 - 0.05), (xm, ridge + lift, run0 + 0.05)]
                self.quad(t, q, [(p[2] / 2.0, p[0] / 2.0) for p in q], WORN, (xm, 0.0 if up else 40.0, (run0 + run1) * 0.5))
            down, nrm = (s * math.cos(ang), -math.sin(ang), 0.0), (s * math.sin(ang), math.cos(ang), 0.0)
            length = (xm - x0 + e) / math.cos(ang)
            for k in range(3):
                z = run0
                while z < run1 - 0.05:
                    w = self.rng.uniform(1.0, 1.7)
                    w = run1 - z if run1 - z - w < 0.6 else w
                    c0, c1 = length * k / 3.0 - (0.12 if k else -0.02), length * (k + 1) / 3.0 + self.rng.uniform(-0.03, 0.05)
                    mid, up = (c0 + c1) * 0.5, 0.055 + 0.035 * (2 - k) + self.rng.uniform(0.0, 0.012)
                    self.parts["Roof"].framed(self.P(xm + down[0] * mid + nrm[0] * up, ridge + down[1] * mid + nrm[1] * up, z + w * 0.5), (0.0, 0.0, 1.0), nrm, down,
                                              (w * 0.5 - 0.006, 0.05, (c1 - c0) * 0.5), 0, WORN, mode="stone", jitter=0.02)
                    if self.rng.random() < 0.45:                              # a little moss low on some of them
                        a, b = self.rng.uniform(0.1, w - 0.55), c1 - self.rng.uniform(0.35, 0.5)
                        top = up + 0.056
                        q = [(xm + down[0] * c + nrm[0] * top, ridge + down[1] * c + nrm[1] * top, z + a + q_) for c, q_ in ((b, 0.0), (b, 0.45), (b + 0.3, 0.45), (b + 0.3, 0.0))]
                        self.quad(self.parts["Hang"], q, [(0.0, 1.0), (1.0, 1.0), (1.0, 0.0), (0.0, 0.0)], MOSS, (xm, 0.0, z))
                    z += w
        z = run0
        while z < run1 - 0.05:
            w = min(self.rng.uniform(0.8, 1.2), run1 - z)
            w = run1 - z if run1 - z - w < 0.4 else w
            self.cham(self.parts["Roof"], self.face(NORTH), xm - 0.24, xm + 0.24, ridge + 0.02, ridge + 0.2, z + 0.006, z + w - 0.006, 0.05, WORN)
            z += w
        self._piece["colliders"].append({"name": "Roof", "centre": [round(v, 4) for v in self.P(xm, eaves + 0.3, (run0 + run1) * 0.5)], "size": [2.6, 0.7, round(run1 - run0, 4)], "euler": [0.0, 0.0, 0.0]})
        self.anchor("shelter", x0, x1, z0, z1, eaves, ridge)
        self.anchor("shelterDoor", d0, d1, BASE, head, inner, z1)

    # ---- iron -------------------------------------------------------------------------------------
    def bar_run(self, mesh, fr, a0, a1, c, y0, y1, slot=None, look=1.0, step=0.14):
        """Upright square bars from a0 to a1 with riveted cross bars; `slot`: heights left open between two strong ones."""
        n = max(1, int(round((a1 - a0) / step)))
        cross = [(y0 + 0.1, 0.022), (y1 - 0.06, 0.022)] + ([(slot[0] - 0.03, 0.03), (slot[1] + 0.03, 0.03)] if slot else [((y0 + y1) * 0.5, 0.025)])
        for k in range(n):
            a = a0 + (a1 - a0) * (k + 0.5) / n
            for lo, hi in ([(y0, slot[0] - 0.02), (slot[1] + 0.02, y1)] if slot else [(y0, y1)]):
                self.iron(mesh, fr, a - 0.017, a + 0.017, lo, hi, c - 0.017, c + 0.017, skip=((1, 0), (1, 1)))
        for y, h in cross:
            self.iron(mesh, fr, a0 - 0.02, a1 + 0.02, y - h, y + h, c - 0.028, c + 0.028)
            for k in range(0, n, 3):
                a = a0 + (a1 - a0) * (k + 0.5) / n
                near = c + look * 0.027
                self.iron(mesh, fr, a - 0.013, a + 0.013, y - 0.013, y + 0.013, min(near, near + look * 0.013), max(near, near + look * 0.013), skip=((2, 0 if look > 0 else 1),))

    def box_lock(self, mesh, fr, a, y, c, look, key=True):
        self.iron(mesh, fr, a - 0.11, a + 0.11, y - 0.1, y + 0.1, min(c, c + look * 0.075), max(c, c + look * 0.075))
        near = c + look * 0.075
        for da, dy in ((-0.085, -0.075), (0.085, -0.075), (-0.085, 0.075), (0.085, 0.075)):
            self.iron(mesh, fr, a + da - 0.012, a + da + 0.012, y + dy - 0.012, y + dy + 0.012, min(near, near + look * 0.01), max(near, near + look * 0.01))
        if key:
            self.iron(mesh, fr, a - 0.028, a + 0.028, y - 0.05, y + 0.03, min(near, near + look * 0.006), max(near, near + look * 0.006))

    def hang(self, name, hinge, along, width, height, y, lock, note=""):
        """Opens a door's piece on its hinge line; returns the frame whose +a runs from the hinge to the latch, and its c = 0."""
        self.piece(name, hinge[0], hinge[1], y)
        az = (-along[1], along[0])               # Frame.rx = (az.z, -az.x) = along
        self.doors.append({"name": name, "piece": name, "hinge": [round(v, 3) for v in (hinge[0], y, hinge[1])], "along": list(along), "width": round(width, 3),
                           "height": round(height, 3), "lock": lock, "open": 90.0, **({"note": note} if note else {})})
        return Frame(hinge[0], hinge[1], az)

    def barred_leaf(self, name, hinge, along, width, height, y, lock, look, note=""):
        fr = self.hang(name, hinge, along, width, height, y, lock, note)
        m = self.parts["Leaf"]
        for a in (0.03, width - 0.03):
            self.iron(m, fr, a - 0.028, a + 0.028, y + 0.03, y + height, -0.022, 0.022)
        self.bar_run(m, fr, 0.06, width - 0.06, 0.0, y + 0.03, y + height, look=look)
        self.box_lock(m, fr, width - 0.14, y + 1.03, look * 0.02, look)
        self.collider("Leaf", fr, 0.0, width, y, y + height, -0.03, 0.03)
        self.end_piece()

    def plank_leaf(self, name, hinge, along, width, height, y, lock, thick=0.055, straps=(0.35, -0.35), look=1.0, note=""):
        fr = self.hang(name, hinge, along, width, height, y, lock, note)
        m = self.parts["Leaf"]
        n = max(3, int(round(width / 0.19)))
        for k in range(n):
            self.timber(m, fr, width * k / n + 0.002, width * (k + 1) / n - 0.002, y + 0.02, y + height - self.rng.uniform(0.0, 0.006), -thick * 0.5, thick * 0.5, 1, WOOD)
        for s in straps:
            h = y + (s if s > 0 else height + s)
            for side in (-1.0, 1.0):
                c = sorted((side * thick * 0.5, side * (thick * 0.5 + 0.012)))
                self.iron(m, fr, 0.0, width * 0.86, h - 0.035, h + 0.035, c[0], c[1])
                for k in range(4):
                    a, c2 = width * (0.1 + 0.21 * k), sorted((side * (thick * 0.5 + 0.012), side * (thick * 0.5 + 0.024)))
                    self.iron(m, fr, a - 0.014, a + 0.014, h - 0.014, h + 0.014, c2[0], c2[1])
        if lock != "none":
            self.box_lock(m, fr, width - 0.15, y + 1.0, look * thick * 0.5, look)
        for side in (-1.0, 1.0):                 # a pull on both faces
            c = sorted((side * thick * 0.5, side * (thick * 0.5 + 0.045)))
            self.iron(m, fr, width - 0.075, width - 0.05, y + 1.18, y + 1.36, c[0], c[1])
        self.collider("Leaf", fr, 0.0, width, y, y + height, -thick * 0.5, thick * 0.5)
        self.end_piece()

    def cell_front(self, name, a, b, z, y, top, out, door):
        """Bars across a cell's opening: the open slot in the fixed part, a wide flat frame round the door. `out`: +1 when the
        aisle is north of it. `door`: its frame's two uprights, world x."""
        fr, bars = self.face(NORTH), self.parts["Bars"]
        slot, west = (y + SLOT[0], y + SLOT[1]), door[0] - a < b - door[1]
        s0, s1 = (door[1] + 0.035, b) if west else (a, door[0] - 0.035)
        self.bar_run(bars, fr, s0, s1, z, y, top, slot, look=out)
        for x in door:
            self.iron(bars, fr, x - 0.035, x + 0.035, y, top, z - 0.05, z + 0.05, skip=((1, 0), (1, 1)))
        self.iron(bars, fr, door[0], door[1], top - 0.06, top, z - 0.05, z + 0.05)
        self.solid("Bars_Low", s0, s1, y, slot[0], z - 0.03, z + 0.03)
        self.solid("Bars_High", s0, s1, slot[1], top, z - 0.03, z + 0.03)
        for x, lo, hi in ((door[0], min(a, door[0] - 0.035) if west else door[0] - 0.035, door[0] + 0.035), (door[1], door[1] - 0.035, door[1] + 0.035 if west else max(b, door[1] + 0.035))):
            self.solid("Door_Post", lo, hi, y, top, z - 0.05, z + 0.05)
        self.solid("Door_Head", door[0], door[1], top - 0.06, top, z - 0.05, z + 0.05)
        self.anchor("slot" + name, s0, s1, z, slot[0], slot[1])

    # ---- timber and furniture ---------------------------------------------------------------------
    def bed(self, name, x, z, y, head):
        """A plain bed, its blanket pulled flat; `head`: +1 towards north."""
        self.piece(name, x, z, y)
        f, cloth, fr = self.parts["Furniture"], self.parts["Cloth"], Frame(x, z, (0.0, float(head)))
        for a in (-0.42, 0.42):
            for c in (-0.95, 0.95):
                self.timber(f, fr, a - 0.04, a + 0.04, y, y + (0.72 if c > 0 else 0.44), c - 0.04, c + 0.04, 1, FRAME)
            self.timber(f, fr, a - 0.025, a + 0.025, y + 0.2, y + 0.32, -0.91, 0.91, 2, FRAME)
        self.timber(f, fr, -0.38, 0.38, y + 0.2, y + 0.32, -0.97, -0.93, 0, FRAME)
        self.timber(f, fr, -0.38, 0.38, y + 0.42, y + 0.66, 0.935, 0.97, 0, WOOD)
        self.timber(f, fr, -0.4, 0.4, y + 0.24, y + 0.27, -0.92, 0.92, 2, WOOD, skip=((1, 1),))
        self.cham(cloth, fr, -0.39, 0.39, y + 0.27, y + 0.41, -0.91, 0.91, 0.03, SACK, tile=1.0, foot=False)
        edge = [(0.452, 0.25), (0.452, 0.385), (0.415, 0.432), (0.2, 0.44)]
        across = [(-a, y + h) for a, h in edge] + [(a, y + h) for a, h in reversed(edge)]
        self.drape(cloth, fr, across, -0.93, 0.36, 9, BLANKET, fold=0.026, foot=y + 0.27)
        self.drape(cloth, fr, [(a + math.copysign(0.008, a), h + 0.016) for a, h in across[1:-1]], 0.2, 0.42, 1, BLANKET, fold=0.008)    # its end turned back
        self.soft(cloth, fr, -0.31, 0.31, 0.56, 0.9, y + 0.4, y + 0.52, SACK, 0.006, n=5, k=4, edge=2.6, tile=0.7)
        self.collider("Bed", fr, -0.45, 0.45, y, y + 0.44, -0.98, 0.98)
        self.anchor("bed" + name.split("_", 1)[1].replace("_", ""), x, y + 0.44, z, 0.0 if head > 0 else 180.0)
        self.end_piece()

    def coarse(self, fr, y):
        """A coarse blanket thrown over straw, its near end folded back."""
        cloth = self.parts["Cloth"]
        across = [(-0.29, y - 0.01), (-0.25, y + 0.03), (-0.1, y + 0.04), (0.1, y + 0.045), (0.25, y + 0.03), (0.3, y - 0.01)]
        self.drape(cloth, fr, across, -0.6, 0.42, 8, BLANKET, fold=0.034, foot=y - 0.01)
        self.drape(cloth, fr, [(a * 0.93 + 0.02, h + 0.034) for a, h in across[1:-1]], 0.02, 0.39, 3, BLANKET, fold=0.016)

    def board_table(self, name, x, z, y, along_x, half, goods=(), lantern=None, bench=None):
        m, _ = self.on_floor(name, x, z, y)
        fr = Frame(x, z, NORTH if along_x else EAST)
        self.legged(m, fr, half[0], half[1], 0.76, 0.05, 0.04, boards=4)
        self.collider("Table", fr, -half[0], half[0], y, y + 0.76, -half[1], half[1])
        if bench:
            bx, bz, bh = bench
            self.sit(m, bx, bz, y, along_x, bh)
        if lantern:
            self.lantern(lantern[0], lantern[1], y + 0.76 + 0.275, lantern[2], (0.0, -1.0), True)
        self.put(y, [(k, gx, 0.76, gz, yaw) for k, gx, gz, yaw in goods])
        self.end_piece(wood=True)

    def sit(self, m, x, z, y, along_x, half):
        fr = Frame(x, z, NORTH if along_x else EAST)
        self.legged(m, fr, half, 0.16, 0.45, 0.05, 0.035, inset=0.12, boards=2)
        self.collider("Bench", fr, -half, half, y, y + 0.45, -0.16, 0.16)

    def seat(self, name, x, z, y, along_x, half):
        m, _ = self.on_floor(name, x, z, y)
        self.sit(m, x, z, y, along_x, half)
        self.end_piece(wood=True)

    def pail(self, name, x, z, y):
        self.piece(name, x, z, y)
        m = self.parts["Furniture"]
        self.lathe(m, self.P(x, y, z), (0.0, 1.0, 0.0), ((0.0, 0.0), (0.0, 0.13), (0.31, 0.165), (0.31, 0.145), (0.05, 0.12), (0.05, 0.0)), FRAME, sides=8, smooth=False)
        for h, r in ((0.07, 0.142), (0.24, 0.161)):
            self.lathe(m, self.P(x, y + h - 0.013, z), (0.0, 1.0, 0.0), ((0.0, r - 0.01), (0.0, r), (0.026, r + 0.003), (0.026, r - 0.01)), IRON, sides=8, smooth=False)
        self.solid("Bucket", x - 0.14, x + 0.14, y, y + 0.32, z - 0.14, z + 0.14)
        self.end_piece()

    def lamp_stand(self, name, x, z, y):
        """A turned iron stand on a round foot, with a lantern on its tray at a man's face. Part Furniture: nobody walks through it."""
        self.piece(name, x, z, y)
        m, fr = self.parts["Furniture"], Frame(x, z, NORTH)
        turned = ((0.0, 0.0), (0.0, 0.2), (0.022, 0.195), (0.035, 0.06), (0.1, 0.026), (0.2, 0.017), (0.62, 0.016), (0.64, 0.03), (0.68, 0.03), (0.7, 0.016),
                  (1.16, 0.016), (1.2, 0.05), (1.225, 0.105), (1.245, 0.105), (1.245, 0.0))
        self.lathe(m, self.P(x, y, z), (0.0, 1.0, 0.0), turned, IRON, sides=10)
        for k in range(3):
            g = 2.0 * math.pi * k / 3 + 0.3
            m.beam(self.P(x + 0.15 * math.cos(g), y + 0.025, z + 0.15 * math.sin(g)), self.P(x, y + 0.2, z), 0.02, 0.014, IRON)
        self.lantern("Lantern_" + name.split("_", 1)[1], x, y + 1.245 + 0.275, z, (0.0, 0.0), True)
        self.collider("Stand", fr, -0.16, 0.16, y, y + 1.85, -0.16, 0.16)
        self.end_piece()

    def lantern(self, name, x, y, z, out, all_hours=False):
        """A lantern that burns at every hour shows its candle and its flame."""
        super().lantern(name, x, y, z, out, all_hours)
        if all_hours:
            m, up = self.parts["Flame"], (0.0, 1.0, 0.0)
            self.lathe(m, self.P(x, y - 0.2, z), up, ((0.0, 0.021), (0.1, 0.019), (0.1, 0.0)), WAX, sides=6)
            self.lathe(m, self.P(x, y - 0.1, z), up, ((0.0, 0.0), (0.018, 0.013), (0.036, 0.011), (0.075, 0.0)), FLAME, sides=5)

    def empty_stand(self, name, x, z, y):
        """Where a thing of the ancients will stand: open timber, a flat top."""
        m, _ = self.on_floor(name, x, z, y)
        fr = Frame(x, z, NORTH)
        for a in (-0.32, 0.32):
            for c in (-0.32, 0.32):
                self.timber(m, fr, a - 0.045, a + 0.045, y, y + 1.0, c - 0.045, c + 0.045, 1, FRAME)
        for h in (0.18, 0.88):
            for s in (-0.32, 0.32):
                self.timber(m, fr, -0.275, 0.275, y + h, y + h + 0.1, s - 0.025, s + 0.025, 0, FRAME)
                self.timber(m, fr, s - 0.025, s + 0.025, y + h, y + h + 0.1, -0.275, 0.275, 2, FRAME)
        for k in range(4):
            self.timber(m, fr, -0.42, 0.42, y + 1.0, y + 1.06, -0.42 + 0.21 * k + 0.002, -0.21 + 0.21 * k - 0.002, 0, WOOD)
        self.collider("Stand", fr, -0.42, 0.42, y, y + 1.06, -0.42, 0.42)
        self.anchor("stand" + name.rsplit("_", 1)[1], x, y + 1.06, z)
        self.end_piece(wood=True)

    def rack_of(self, m, x0, x1, z0, z1, y, levels, along_x=True):
        """Open shelves: four uprights and boards at `levels`."""
        fr = self.face(NORTH)
        for x in (x0 + 0.03, x1 - 0.03):
            for z in (z0 + 0.03, z1 - 0.03):
                self.timber(m, fr, x - 0.03, x + 0.03, y, y + levels[-1] + 0.12, z - 0.03, z + 0.03, 1, FRAME)
        for h in levels:
            n = 2
            for k in range(n):
                if along_x:
                    self.timber(m, fr, x0, x1, y + h - 0.035, y + h, z0 + (z1 - z0) * k / n + 0.002, z0 + (z1 - z0) * (k + 1) / n - 0.002, 0, WOOD)
                else:
                    self.timber(m, fr, x0 + (x1 - x0) * k / n + 0.002, x0 + (x1 - x0) * (k + 1) / n - 0.002, y + h - 0.035, y + h, z0, z1, 2, WOOD)
        self.solid("Shelves", x0, x1, y, y + levels[-1] + 0.12, z0, z1)

    def lamp(self, name, x, z, y, out, floor, all_hours=True):
        self.wall_lantern(name, x, z, y, out, floor=floor, all_hours=all_hours)

    def spot(self, name, room, x, z, y, yaw):
        self.spots.append({"name": name, "room": room, "world": [round(v, 3) for v in (x, y, z)], "position": [round(x - CENTRE[0], 3), round(y - BASE, 3), round(z - CENTRE[1], 3)], "yaw": yaw})

    # ---- the build --------------------------------------------------------------------------------
    def build(self):
        self.upper_shell()
        self.stair_up()
        self.stair_down()
        self.deep_shell()
        self.upper_things()
        self.deep_things()
        self.hang_doors()
        self.places()

    def upper_shell(self):
        self.piece("Shell_Upper", 22.0, -40.0, U)
        for name, r in ROOMS.items():
            if r[4] == U:
                self.room(name, **({"floor_hole": HATCH} if name == "Turnkey" else {}))
        t, floor, timber = self.parts["Tower"], self.parts["Floor"], self.parts["Timber"]
        self.slabs(floor, 8.2, 8.9, -41.0, -39.0, U)                          # under the gate; its sides up to x 8.75 are the underkeep's
        self.solid("Floor_Gate", 8.2, 8.9, U - 0.3, U, -41.0, -39.0)
        for d, at in ((NORTH, -41.0), (SOUTH, -39.0)):
            self.panel(t, d, at, 8.74, 8.9, U - 0.05, 2.71, WORN)
            self.solid_wall("Wall_Gate", d, at, at - (d[0] + d[1]) * 0.24, 8.7, 8.9, U, 2.9)
        self.level(t, 8.74, 8.9, -41.0, -39.0, 2.7, WORN, up=False)
        fr = self.face(NORTH)
        for x in (11.6, 14.9, 18.0, 21.2):                                    # the gallery's props
            for z in (-41.08, -38.92):
                self.timber(timber, fr, x - 0.12, x + 0.12, U, 2.86, z - 0.12, z + 0.12, 1, FRAME, skip=((1, 0),))
                self.solid("Prop", x - 0.12, x + 0.12, U, 2.86, z - 0.12, z + 0.12)
            self.timber(timber, fr, x - 0.13, x + 0.13, 2.86, 3.1, -41.2, -38.8, 2, FRAME, skip=((1, 1),))
        x0, x1, z0, z1, _, c, _ = ROOMS["Hall"]                               # the hall's ceiling
        for k in range(8):
            x = 24.6 + 1.42 * k
            self.timber(timber, fr, x - 0.11, x + 0.11, 4.32, c, z0 - 0.05, z1 + 0.05, 2, FRAME, skip=((1, 1),))
        self.boards(timber, fr, x0 - 0.02, x1 + 0.02, c, c + 0.04, z0 - 0.02, z1 + 0.02, along=True, width=0.2)
        self.level(t, x0 - 0.05, x1 + 0.05, z0 - 0.05, z1 + 0.05, c + 0.06, DARK, up=False)
        self.timber(timber, fr, x0 - 0.05, x1 + 0.05, 4.04, 4.32, -42.66, -42.34, 0, FRAME)
        for x in (27.6, 31.4):
            self.timber(timber, fr, x - 0.15, x + 0.15, U, 4.04, -42.65, -42.35, 1, FRAME)
            self.timber(timber, fr, x - 0.45, x + 0.45, 3.86, 4.04, -42.6, -42.4, 0, FRAME)
            self.solid("Post", x - 0.15, x + 0.15, U, 4.04, -42.65, -42.35)
        # the plank closet round the ladder's hatch, and the hatch's frame
        for a0, a1, c0, c1, along in ((10.0, 11.7, -37.35, -37.29, True), (11.64, 11.7, -37.29, -35.78, False), (11.64, 11.7, -34.72, -34.2, False)):
            self.boards(timber, fr, a0, a1, U, 2.88, c0, c1, along=False) if along else [
                self.timber(timber, fr, a0, a1, U, 2.88, c0 + (c1 - c0) * k / n + 0.002, c0 + (c1 - c0) * (k + 1) / n - 0.002, 1, WOOD) for n in (max(1, int(round((c1 - c0) / 0.2))),) for k in range(n)]
            self.solid("Closet", a0, a1, U, 2.9, c0, c1)
        self.timber(timber, fr, 11.62, 11.72, 2.42, 2.88, -35.78, -34.72, 2, FRAME)
        self.solid("Closet_Head", 11.62, 11.72, 2.42, 2.9, -35.78, -34.72)
        for z in (-35.82, -34.68):
            self.timber(timber, fr, 11.61, 11.73, U, 2.88, z - 0.05, z + 0.05, 1, FRAME)
        h0, h1, k0, k1 = HATCH
        for d, at, s0, s1 in ((EAST, h0, k0, k1), (WEST, h1, k0, k1), (NORTH, k0, h0, h1), (SOUTH, k1, h0, h1)):   # the ladder's shaft
            sign = d[0] + d[1]
            self.great(t, d, at, s0, s1, self.rows(-3.8, U - 0.06, (), 0.95), size=(1.3, 1.4))
            self.panel(t, d, at - sign * 0.1, s0 - 0.12, s1 + 0.12, -3.85, U - 0.03, WORN)
            self.solid_wall("Shaft", d, at, at - sign * 0.2, s0 - 0.2, s1 + 0.2, -3.8, U - 0.3)
        self.add_ladder("Ladder_Lime", LADDER[0], LADDER[1], 1, D, U, "Iron")
        self.anchor("hatch", *HATCH)
        self.hood(8.8, 35.3, -47.3, -33.9, U - 0.3, 5.0, ((EAST, -41.15, -38.85, U - 0.2, 2.85), (WEST, -44.15, -42.45, U - 0.2, 2.75), (NORTH, 26.55, 28.35, U - 0.2, 2.65)),
                  foot=((HATCH[0] - 0.15, HATCH[1] + 0.15, HATCH[2] - 0.15, HATCH[3] + 0.15),))
        for x, tag in ((27.6, "West"), (31.4, "East")):                       # the two lanterns that stay on the posts
            iron = self.parts["Iron"]
            f2 = Frame(x, -42.35, NORTH)
            self.iron(iron, f2, -0.035, 0.035, 2.55, 2.8, 0.0, 0.02)
            self.iron(iron, f2, -0.012, 0.012, 2.7, 2.726, 0.0, 0.27)
            self.iron(iron, f2, -0.008, 0.008, 2.65, 2.7, 0.232, 0.248)
            self.lantern("Lantern_Post_" + tag, x, 2.4, -42.11, NORTH, True)
        for a, b, half in (((9.2, -40.0), (13.0, -40.05), 0.7), ((13.5, -40.0), (18.5, -40.0), 0.7), ((19.0, -40.0), (23.8, -40.0), 0.7), ((24.2, -40.1), (27.6, -41.0), 0.7),
                           ((27.7, -41.0), (31.2, -41.0), 0.55), ((31.6, -41.2), (34.7, -43.5), 0.65), ((27.5, -43.6), (31.4, -43.6), 0.55), ((27.4, -46.6), (27.2, -43.8), 0.6)):
            self.worn(self.LANE, a, b, half, U + 0.006, (0.0, 2.0))
        self.end_piece()
        for k, (a, b) in enumerate(LOCK):
            name = "Lockup_%d" % (k + 1)
            self.piece("Front_" + name, a + 1.4, -41.4, U)
            self.cell_front(name, a + 0.3, b - 0.3, -41.4, U, 2.5, 1.0, (a + 0.335, a + 1.47))
            self.end_piece()
        self.piece("Front_Gate", 8.45, -40.0, U)                              # the gate's fixed bars, either side of its leaf
        fr, bars = self.face(WEST), self.parts["Bars"]
        c = -8.45
        for a0, a1 in ((-41.0, -40.785), (-39.575, -39.0)):
            self.bar_run(bars, fr, a0, a1, c, U, 2.7, look=1.0)
        for a in (-40.75, -39.61):
            self.iron(bars, fr, a - 0.035, a + 0.035, U, 2.72, c - 0.05, c + 0.05, skip=((1, 0), (1, 1)))
        self.iron(bars, fr, -40.75, -39.61, 2.62, 2.7, c - 0.05, c + 0.05)
        self.solid("Bars", 8.42, 8.48, U, 2.7, -41.0, -40.715)
        self.solid("Bars", 8.42, 8.48, U, 2.7, -39.645, -39.0)
        self.end_piece()

    def deep_shell(self):
        self.piece("Shell_Deep", 18.0, -50.0, D)
        t = self.parts["Tower"]
        for name, r in ROOMS.items():
            if r[4] == D:
                kw = {"ceiling_hole": HATCH} if name == "Lime" else {}
                if name == "Aisle":
                    kw["lint"] = 0.35
                if name == "Workroom":
                    kw["breaks"] = (-3.95, -3.4)
                self.room(name, **kw)
        x0, x1, z0, z1 = ROOMS["Workroom"][:4]                                # the band of signs on three walls, cut in the course's own face
        for d, at, s0, s1 in ((SOUTH, z1, x0, x1), (EAST, x0, z0, z1), (WEST, x1, z0, z1)):
            sign, fr = d[0] + d[1], self.face(d)
            a, end = self.span(d, s0, s1)
            c = self.out(d, at) + 0.022
            while a < end - 0.05:
                w = self.rng.uniform(1.8, 2.8)
                w = end - a if end - a - w < 1.0 else w
                p = [fr.w(a + 0.01, c), fr.w(a + w - 0.01, c)]
                shift = self.rng.random()
                pts = [(p[0][0], -3.935, p[0][1]), (p[1][0], -3.935, p[1][1]), (p[1][0], -3.415, p[1][1]), (p[0][0], -3.415, p[0][1])]
                back = fr.w(a + w * 0.5, c - 1.0)
                self.quad(t, pts, [(shift, 0.17), (shift + w / 2.5, 0.17), (shift + w / 2.5, 0.378), (shift, 0.378)], SIGNS, (back[0], -3.7, back[1]))
                a += w
        self.hood(2.2, 35.3, -62.3, -35.7, D - 0.3, -1.1, ((WEST, -59.45, -57.55, D - 0.2, -4.25),), top=((HATCH[0] - 0.15, HATCH[1] + 0.15, HATCH[2] - 0.15, HATCH[3] + 0.15),))
        for x, z in PILLARS:
            self.pillar(x, z, 0.55, D, -1.4)
        for a, b, half in (((34.6, -58.5), (27.2, -57.6), 0.8), ((26.2, -57.5), (18.6, -57.5), 0.75), ((18.4, -57.5), (11.0, -57.5), 0.75), ((10.6, -57.2), (9.2, -53.0), 0.75),
                           ((9.2, -52.0), (12.6, -47.4), 0.75)):
            self.worn(self.LANE, a, b, half, D + 0.006, (0.0, 2.0))
        for a, b, half in (((12.4, -47.35), (15.6, -47.35), 0.55), ((12.4, -44.65), (15.6, -44.65), 0.55), ((12.5, -47.2), (12.5, -44.8), 0.45), ((15.6, -47.2), (15.6, -44.8), 0.45)):   # scrubbed round the table
            self.worn(self.LANE, a, b, half, D + 0.009, (0.0, 1.5))
        self.end_piece()
        self.piece("Workroom_Table", 14.0, -46.0, D)
        f, fr = self.parts["Tower"], self.face(NORTH)
        self.cham(f, fr, 13.1, 14.9, D - 0.05, D + 0.16, -46.75, -45.25, 0.03, WORN, foot=False)
        self.cham(f, fr, 13.3, 14.7, D + 0.14, D + 0.68, -46.3, -45.7, 0.03, WORN, foot=False)
        self.cham(f, fr, 12.95, 15.05, D + 0.68, D + 0.9, -46.45, -45.55, 0.035, WORN)
        cloth, iron = self.parts["Cloth"], self.parts["Iron"]
        for x in (13.38, 14.05, 14.62):
            self.timber(cloth, fr, x - 0.035, x + 0.035, D + 0.9, D + 0.908, -46.46, -45.54, 2, LEATHER)
            for s in (-46.46, -45.54):
                q = sorted((s, s + math.copysign(0.008, s + 46.0)))
                self.timber(cloth, fr, x - 0.035, x + 0.035, D + 0.6, D + 0.908, q[0], q[1], 1, LEATHER)
            self.iron(iron, fr, x - 0.045, x + 0.045, D + 0.905, D + 0.916, -45.86, -45.79)
        self.solid("Step", 13.1, 14.9, D, D + 0.16, -46.75, -45.25)
        self.solid("Table", 12.95, 15.05, D, D + 0.9, -46.45, -45.55)
        self.end_piece()
        for k, (a, b) in enumerate(CELLS):
            for side, z, out in (("N", -55.65, -1.0), ("S", -59.35, 1.0)):
                name = "Cell_%s%d" % (side, k + 1)
                self.piece("Front_" + name, (a + b) * 0.5, z, D)
                self.cell_front(name, a + 0.35, b - 0.35, z, D, -4.5, out, (b - 1.52, b - 0.385))
                self.end_piece()

    def upper_things(self):
        self.lamp("Lamp_GalleryA", 10.9, -38.8, 2.13, SOUTH, U)
        self.lamp("Lamp_GalleryB", 17.2, -38.8, 2.13, SOUTH, U)
        self.lamp("Lamp_GalleryC", 22.4, -41.2, 2.13, NORTH, U)
        self.piece("Gallery_Clogs", 9.75, -39.35, U)
        m, rng = self.parts["Furniture"], self.rng
        for k in range(34):                                                   # seventeen pairs of clogs nobody came back for
            g, r = rng.uniform(0.0, 2.0 * math.pi), 0.5 * math.sqrt(rng.random())
            x, z, y = 9.75 + 0.8 * r * math.cos(g), -39.35 + 0.8 * r * math.sin(g), U + max(0.0, 0.27 - r * 0.62) * rng.uniform(0.25, 1.0)
            turn, pitch, roll = rng.uniform(0.0, 2.0 * math.pi), rng.uniform(-0.35, 0.35) * (1 if y > U + 0.03 else 0.1), rng.choice((0.0, 0.0, 0.0, 1.4)) if y > U + 0.04 else 0.0
            ax = (math.cos(turn) * math.cos(pitch), math.sin(pitch), math.sin(turn) * math.cos(pitch))
            side = _F["norm"](_F["cross"](ax, (0.0, 1.0, 0.0)))
            up = _F["cross"](side, ax)
            az = [side[i] * math.cos(roll) + up[i] * math.sin(roll) for i in range(3)]
            ay = [up[i] * math.cos(roll) - side[i] * math.sin(roll) for i in range(3)]
            at = lambda a, h: [p + ax[i] * a + ay[i] * h for i, p in enumerate(self.P(x, y + 0.012, z))]
            m.framed(at(0.0, 0.02), ax, ay, az, (0.135, 0.02, 0.046), 0, FRAME, ends=[0.0, 0.03, 0.0, 0.03, 0.0, 0.0, 0.0, 0.0])
            m.framed(at(0.07, 0.065), ax, ay, az, (0.07, 0.028, 0.044), 0, FRAME, ends=[0.0, 0.0, 0.03, -0.045, 0.0, 0.0, 0.03, -0.045], skip=((1, 0),))
            m.framed(at(-0.1, 0.058), ax, ay, az, (0.025, 0.02, 0.04), 0, FRAME, skip=((1, 0),))
        self.solid("Clogs", 9.45, 10.05, U, U + 0.18, -39.65, -39.05)
        self.end_piece(wood=True)
        self.board_table("Turnkey_Table", 13.75, -35.6, U, True, (1.1, 0.4), (("Meal_Mug", 13.3, -35.5, 0.0), ("Meal_Plate", 13.6, -35.7, 0.0), ("Book_06", 13.05, -35.6, 15.0)),
                         ("Lantern_Turnkey", 14.45, -35.6), (13.75, -34.8, 0.8))
        self.piece("Clothes_Shelves", 19.5, -34.45, U)
        m, cloth, fr = self.parts["Furniture"], self.parts["Cloth"], self.face(NORTH)
        self.rack_of(m, 17.2, 21.8, -34.76, -34.24, U, (0.4, 1.15, 1.9))
        for row, h in enumerate((0.4, 1.15, 1.9)):
            for k in range(8):
                x, mats = 17.37 + 0.55 * k, (LINEN, SACK, BLANKET)
                y = U + h
                for j in range(2 if (k * 3 + row) % 4 else 1):                # folded one on the other
                    t2 = self.rng.uniform(0.085, 0.12)
                    d = self.rng.uniform(-0.015, 0.015)
                    self.cham(cloth, fr, x + d, x + 0.4 + d, y, y + t2, -34.7 + d, -34.32 + d, 0.025, mats[(k + row * 2 + j) % 3], tile=0.8, foot=False)
                    y += t2
        self.end_piece()
        self.lamp("Lamp_Clothes", 17.0, -36.9, 2.13, EAST, U)
        for k, x in enumerate((27.3, 29.1, 30.9, 32.7)):
            self.bed("Bed_Hall_N%d" % (k + 1), x, -39.1, U, 1)
        for k, x in enumerate((30.0, 31.8, 33.6)):
            self.bed("Bed_Hall_S%d" % (k + 1), x, -45.9, U, -1)
        self.board_table("Hall_Table", 29.5, -42.25, U, True, (1.3, 0.4), (("Meal_Bowl", 28.85, -42.2, 0.0), ("Meal_Bowl", 29.4, -42.12, 0.0), ("Meal_Bowl", 30.1, -42.3, 0.0), ("Meal_Mug", 29.65, -42.4, 40.0)))
        self.seat("Hall_BenchN", 29.5, -41.5, U, True, 1.2)
        self.seat("Hall_BenchS", 29.5, -43.05, U, True, 1.2)
        self.seat("Hall_BenchWest", 24.3, -43.5, U, False, 1.0)
        self.piece("Hall_TrainingPost", 25.6, -45.4, U)
        m = self.parts["Timber"]
        self.log(m, (25.6, U, -45.4), (25.6, U + 1.78, -45.4), 0.13, FRAME, sides=9)
        self.timber(m, fr, 25.12, 26.08, U + 1.26, U + 1.35, -45.445, -45.355, 0, FRAME)
        for a, b in ((-0.42, 0.0), (0.42, 0.0), (0.0, -0.42), (0.0, 0.42)):
            m.beam(self.P(25.6 + a, U + 0.04, -45.4 + b), self.P(25.6 + a * 0.22, U + 0.42, -45.4 + b * 0.22), 0.07, 0.07, FRAME)
        self.lathe(self.parts["Cloth"], self.P(25.6, U + 0.56, -45.4), (0.0, 1.0, 0.0), ((0.0, 0.15), (0.06, 0.24), (0.3, 0.275), (0.55, 0.25), (0.66, 0.15), (0.68, 0.14)), SACK, sides=12)
        for h in (0.62, 1.2):
            self.parts["Timber"].ring(self.P(25.6, U + h, -45.4), 0.19 if h < 1.0 else 0.17, 0.016, _F["ROPE"], segs=10, sides=4)
        self.solid("Post", 25.4, 25.8, U, U + 1.78, -45.6, -45.2)
        self.end_piece()
        self.piece("Hall_LiftingStones", 24.6, -44.95, U)
        st = self.parts["Rubble"]
        for x, z, s in ((24.5, -44.6, 0.2), (24.95, -44.72, 0.15), (24.42, -45.1, 0.13)):
            self.cham(st, Frame(x, z, (self.rng.uniform(-0.5, 0.5), 1.0)), -s * 1.2, s * 1.2, U, U + s * 1.5, -s, s, s * 0.42, WORN)
            self.solid("Stone", x - s, x + s, U, U + s * 1.4, z - s * 0.9, z + s * 0.9)
        self.end_piece()
        self.lamp("Lamp_HallEast", 35.0, -42.2, 2.23, WEST, U)
        self.lamp("Lamp_HallSouth", 26.2, -47.0, 2.23, NORTH, U)
        self.lamp("Lamp_Shelter", 26.2, -45.75, 11.73, NORTH, BASE, all_hours=False)

    def deep_things(self):
        for name, x, z, y, out in (("Lamp_StairA", 37.8, -46.5, 1.13, WEST), ("Lamp_StairB", 35.6, -52.0, -2.07, EAST), ("Lamp_StairC", 37.8, -58.0, -4.87, WEST)):
            self.lamp(name, x, z, y, out, D if z < DOWN["foot"] else D + DOWN["rise"] * (1 + int((z - DOWN["foot"]) / DOWN["going"])))
        for name, x, z, y, out in (("Lamp_PostNorth", 34.0, -54.0, 2.23, SOUTH), ("Lamp_PostSouth", 28.0, -61.0, 2.23, NORTH), ("Lamp_AisleA", 14.87, -56.0, 2.33, SOUTH),
                                   ("Lamp_AisleB", 22.32, -59.0, 2.33, NORTH), ("Lamp_AisleC", 25.9, -56.0, 2.33, SOUTH), ("Lamp_Turning", 7.0, -56.5, 2.33, EAST),
                                   ("Lamp_Workroom", 8.0, -48.6, 2.53, EAST), ("Lamp_Pillar", 16.6, -42.45, 2.33, NORTH), ("Lamp_Waking", 21.0, -46.3, 2.13, EAST), ("Lamp_Lime", 8.0, -38.4, 2.03, EAST)):
            self.lamp(name, x, z, D + y, out, D)
        for k, (a, b) in enumerate(CELLS):
            for side, z, s in (("N", -54.1, 1), ("S", -60.9, -1)):
                name = "Cell_%s%d" % (side, k + 1)
                self.piece(name + "_Straw", a + 0.55, z, D)
                self.straw_bed(a + 0.55, z, D, (0.09 * (k - 1.5), float(s)))
                self.end_piece()
                self.pail(name + "_Bucket", b - 0.35, z + 0.75 * s, D)
        for k, (a, b) in enumerate(LOCK):
            name = "Lockup_%d" % (k + 1)
            self.piece(name + "_Straw", b - 0.55, -43.75, U)
            self.straw_bed(b - 0.55, -43.75, U, (0.1 * (k - 1), -1.0))
            self.end_piece()
            self.pail(name + "_Bucket", a + 0.35, -44.4, U)
        # the workroom
        self.lamp_stand("Stand_LampWest", 12.4, -47.1, D)
        self.lamp_stand("Stand_LampEast", 15.6, -44.8, D)
        self.pail("Workroom_Bucket", 12.3, -45.2, D)
        self.piece("Workroom_Stool", 15.6, -46.9, D)
        self.stool(self.parts["Furniture"], 15.6, -46.9)
        self.end_piece(wood=True)
        self.board_table("Workroom_Bench", 18.9, -50.6, D, False, (1.1, 0.42), (("Glass_Jar_01", 18.8, -50.0, 0.0), ("Glass_Jar_02", 19.05, -50.3, 40.0), ("Mortar_01", 18.75, -50.45, 0.0),
                         ("Jug_02", 19.05, -50.8, 90.0), ("Bottle_01", 18.8, -51.0, 0.0), ("SM_Bottle_01a", 19.1, -51.35, 0.0), ("Paper_03", 18.75, -49.75, 80.0)), ("Lantern_Bench", 18.65, -51.3))
        self.board_table("Workroom_SideTable", 16.4, -51.45, D, True, (1.0, 0.4), (("Jug_01", 16.0, -51.5, 0.0), ("Meal_Bowl", 16.5, -51.35, 0.0), ("Glass_Jar_01", 16.95, -51.55, 0.0)))
        self.seat("Workroom_WaitingBench", 12.6, -51.6, D, True, 0.9)
        for k, (x, z) in enumerate(((10.2, -41.2), (13.0, -41.0), (15.2, -41.0), (18.6, -41.8), (19.0, -44.4))):
            self.empty_stand("Workroom_Stand_%d" % (k + 1), x, z, D)
        for k, x in enumerate((22.0, 23.7, 25.4)):
            self.bed("Bed_Waking_N%d" % (k + 1), x, -45.1, D, 1)
        self.bed("Bed_Waking_S1", 25.8, -49.9, D, -1)
        self.board_table("Study_Desk", 4.2, -43.6, D, True, (1.2, 0.4), (("Paper_03", 3.9, -43.7, 0.0), ("Inkpot_01", 4.3, -43.45, 0.0), ("Book_05", 3.4, -43.6, 20.0), ("Scroll_01", 4.4, -43.75, 80.0)), ("Lantern_Study", 4.95, -43.6))
        self.piece("Study_Stool", 4.2, -44.4, D)
        self.stool(self.parts["Furniture"], 4.2, -44.4)
        self.end_piece(wood=True)
        self.piece("Study_Shelves", 2.76, -46.75, D)
        self.rack_of(self.parts["Furniture"], 2.54, 2.98, -48.5, -45.0, D, (0.3, 0.85, 1.4, 1.95), along_x=False)
        self.put(D, (("Books_Preset_04", 2.76, 0.85, -48.0, 90.0), ("Book_05", 2.76, 0.85, -46.6, 90.0), ("Books_Preset_04", 2.76, 1.4, -46.0, 90.0), ("Glass_Jar_01", 2.76, 1.4, -47.6, 0.0),
                     ("Glass_Jar_02", 2.76, 1.4, -47.2, 0.0), ("Scroll_01", 2.76, 0.3, -45.6, 0.0), ("Jug_03", 2.76, 0.3, -47.9, 0.0), ("SM_Bottle_03a", 2.76, 1.95, -45.5, 0.0)))
        self.end_piece(wood=True)
        self.piece("Lime_Sacks", 8.8, -36.7, D)
        m = self.parts["Cloth"]
        for x, y, z, yaw in ((8.55, 0.0, -36.42, 0.1), (9.2, 0.0, -36.45, -0.12), (8.6, 0.0, -37.05, 0.0), (8.85, 0.27, -36.45, 0.3)):
            d = (math.cos(yaw), 0.0, math.sin(yaw))
            self.lathe(m, self.P(x - d[0] * 0.32, D + y + 0.15, z - d[2] * 0.32), d, ((0.0, 0.0), (0.02, 0.09), (0.12, 0.155), (0.32, 0.165), (0.5, 0.155), (0.58, 0.07), (0.66, 0.085)), SACK, sides=10)
        self.solid("Sacks", 8.2, 9.55, D, D + 0.32, -37.2, -36.25)
        self.end_piece()

    def hang_doors(self):
        pick = "key or expert lockpicking"
        self.barred_leaf("Door_Gate", (8.45, -40.71), (0.0, 1.0), 1.06, 2.3, U, pick, 1.0, "opens into the gallery (+x)")
        for k, (a, b) in enumerate(LOCK):
            self.barred_leaf("Door_Lockup_%d" % (k + 1), (a + 1.43, -41.4), (-1.0, 0.0), 1.055, 2.12, U, "turnkey's key", -1.0, "opens into the gallery (+z)")
        for k, (a, b) in enumerate(CELLS):
            self.barred_leaf("Door_Cell_N%d" % (k + 1), (b - 1.48, -55.65), (1.0, 0.0), 1.055, 2.42, D, "turnkey's key", -1.0, "opens into the aisle (-z)")
            self.barred_leaf("Door_Cell_S%d" % (k + 1), (b - 0.425, -59.35), (-1.0, 0.0), 1.055, 2.42, D, "turnkey's key", -1.0, "opens into the aisle (+z)")
        self.plank_leaf("Door_Turnkey", (13.48, -38.25), (-1.0, 0.0), 1.06, 2.11, U, "none", note="opens into the room (+z)")
        self.plank_leaf("Door_Clothes", (20.08, -38.25), (-1.0, 0.0), 1.06, 2.11, U, "none", note="opens into the room (+z)")
        self.plank_leaf("Door_Hall", (28.17, -47.06), (-1.0, 0.0), 1.44, 2.17, U, "none", note="opens into the hall (+z)")
        self.plank_leaf("Door_Closet", (11.67, -34.74), (0.0, -1.0), 1.02, 2.1, U, "opens from the ladder's side only", thick=0.05, note="opens into the closet (-x)")
        self.plank_leaf("Door_Deep", (35.06, -57.75), (0.0, -1.0), 1.5, 2.56, D, "key only", thick=0.09, straps=(0.4, 1.3, -0.4), look=-1.0, note="opens into the deep post (-x), away from the stair")
        self.plank_leaf("Door_Shelter", (24.48, -45.98), (1.0, 0.0), 1.14, 2.1, BASE, pick, thick=0.06, straps=(0.4, -0.4), look=1.0, note="opens inwards (-z)")

    def places(self):
        """Where people will stand, and what the scene needs. Nobody is put there by this build."""
        for k, (a, b) in enumerate(CELLS):
            mid = (a + 0.35 + b - 1.52) * 0.5
            for side, zi, zo, yaw in (("N", -55.05, -56.75, 180.0), ("S", -59.95, -58.25, 0.0)):
                name = "Cell_%s%d" % (side, k + 1)
                self.spot(name + "_Prisoner", name, mid, zi, D, yaw)
                self.spot(name + "_Visitor", "Aisle", mid, zo, D, (yaw + 180.0) % 360.0)
        for k, (a, b) in enumerate(LOCK):
            mid = b - 0.8
            self.spot("Lockup_%d_Prisoner" % (k + 1), "Lockup_%d" % (k + 1), mid, -42.1, U, 0.0)
            self.spot("Lockup_%d_Visitor" % (k + 1), "Gallery", mid, -40.5, U, 180.0)
        for name, room, x, z, y, yaw in (("Turnkey", "Turnkey", 12.95, -36.75, U, 180.0), ("Turnkey_Gate", "Gallery", 9.6, -40.3, U, 270.0),
                                         ("Willing_A", "Hall", 26.6, -44.6, U, 230.0), ("Willing_B", "Hall", 28.6, -40.55, U, 180.0), ("Willing_C", "Hall", 32.6, -42.6, U, 270.0), ("Willing_D", "Hall", 33.8, -40.6, U, 200.0),
                                         ("Masked_A", "Post", 33.9, -56.3, D, 135.0), ("Masked_B", "Turning", 10.4, -53.4, D, 180.0),
                                         ("Mage_Table", "Workroom", 14.0, -44.75, D, 180.0), ("Mage_Study", "Study", 4.2, -45.0, D, 0.0), ("Player_Table", "Workroom", 14.0, -47.3, D, 0.0)):
            self.spot(name, room, x, z, y, yaw)
        for name, r in ROOMS.items():
            self.restrict(("Upper_" if r[4] == U else "Deep_") + name, r[0], r[1], r[4] - 0.1, r[5], r[2], r[3])
        turn = U + UP["n"] * UP["rise"]
        self.restrict("Upper_Stair_Lower", 26.4, 28.5, U - 0.1, turn + 2.6, -54.8, -47.6)
        self.restrict("Upper_Stair_Turn", 24.0, 28.5, turn - 0.1, turn + 2.6, -56.4, -54.8)
        self.restrict("Upper_Stair_Upper", 24.0, 26.1, turn, SHELTER["ceiling"], -54.8, -46.4)
        self.restrict("Upper_Stair_Down", 35.6, 37.8, -3.8, 3.2, -50.7, -42.5)   # the walk ramp is at -3.6 where the deep box takes over
        self.restrict("Deep_Stair_Down", 35.6, 37.8, D - 0.1, 0.2, -59.5, -50.7)
        # A guard gives up a chase on ground that is nobody's: no gap in the gate's doorway nor on the ladder.
        self.restrict("Upper_Way_Gate", 8.2, ROOMS["Gallery"][0], U - 0.1, 2.9, -41.0, -39.0)
        self.restrict("Upper_Shaft", HATCH[0], HATCH[1], ROOMS["Lime"][5], U, HATCH[2], HATCH[3])
        self.anchor("levels", U, D)
        self.anchor("lookUpper", 8.45, 37.8, -56.4, -34.2, U, 4.6)
        self.anchor("lookDeep", 2.5, 37.8, -62.0, -36.0, D, -1.4)
        self.anchor("pocket", *POCKET)


def materials():
    mats = _F["own_materials"](list(_F["materials"]())) + _SITE.materials(bpy)
    if len(mats) != _FIRST:
        raise RuntimeError("%d material slots before this script's own, %d expected" % (len(mats), _FIRST))
    for name, tint in EXTRA:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = tint
        mats.append(m)
    return mats


def main():
    out, name = os.path.dirname(_HERE), "FortDungeon"
    d = Dungeon()
    d.build()
    meshes = {}
    for piece in d.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if mesh.faces:
                obj = piece["name"] + "_" + part
                meshes[obj] = mesh
                listed.append({"object": obj, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
        piece["meshes"] = listed
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    used = {i for m in meshes.values() for i in m.mats}
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    parts = {"version": 1, "centre": list(CENTRE), "baseWorldY": BASE, "triangles": triangles, "total": sum(triangles.values()), "pieces": list(d.pieces.values()),
             "doors": d.doors, "spots": d.spots, "anchors": d.anchors, "holes": [list(HOLE)], "restricted": d.restricted, "containers": [], "slots": [m.name for i, m in enumerate(mats) if i in used]}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": len(d.pieces), "doors": len(d.doors), "total": parts["total"], "slots": parts["slots"]}


if __name__ == "__main__":
    print("fort dungeon:", main())
