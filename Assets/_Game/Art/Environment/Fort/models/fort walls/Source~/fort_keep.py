"""Area 1 fort walls: the hollow keep, the underkeep below it and their furniture.

A part of build_fort_walls.py, which runs this file with its own names (Frame, materials, constants) and mixes
`KeepRooms` into its `Fort`: never run it alone. Everything here is written in **world coordinates** (x east, z north);
sizes the game depends on are the constants of the first block. Look and brief: Camp/FORT_KEEP_CONCEPTS.md.

A *face* is a vertical plane named by the way it looks, one of the four `NORTH`..`WEST` directions `d`: `at` is where
the plane stands (world z for north / south, world x for east / west) and `s0, s1` the stretch it covers along the other axis.
"""
import math

NORTH, EAST, SOUTH, WEST = (0.0, 1.0), (1.0, 0.0), (0.0, -1.0), (-1.0, 0.0)

# --- The keep ---------------------------------------------------------------------------------------
X0, X1, Z0, Z1 = -3.2, 4.8, -35.0, -27.0       # its masonry, outside
IX0, IX1, IZ0, IZ1 = -2.2, 3.8, -34.0, -28.0   # its rooms, inside
PODIUM = 0.25                                  # the old blocks stand this far out of the masonry
PODIUM_TOP = 11.5
UNDERCROFT, STORE, GUARDROOM, UPPER, WATCH, ROOF = 5.2, 10.0, 14.5, 17.95, 21.4, 24.8
HATCH_X = 0.5                                  # half a hatch's width
HATCH_BACK, HATCH_FRONT = 1.10, 0.05           # from the rungs, behind the climber and past the rungs
RUNGS_EAST, RUNGS_WEST = 2.6, -1.1             # the two hatch columns
# foot (x, z), the way the climber faces (+1 north), from floor, to floor, skin
LADDERS = (("Ladder_Dungeon", 2.6, -29.2, 1, 0.3, UNDERCROFT, "Iron"), ("Ladder_Undercroft", -1.1, -32.8, -1, UNDERCROFT, STORE, "Iron"),
           ("Ladder_Store", 2.6, -29.2, 1, STORE, GUARDROOM, "HutWood"), ("Ladder_Guardroom", -1.1, -29.2, 1, GUARDROOM, UPPER, "HutWood"),
           ("Ladder_Upper", 2.6, -32.8, -1, UPPER, WATCH, "HutWood"), ("Ladder_Watch", -1.1, -29.2, 1, WATCH, ROOF, "HutWood"))
DOOR_HEAD = 2.15
DOOR_SOUTH = (-0.86, 0.24)                     # world x, onto the west walk
DOOR_EAST = (-32.13, -31.03)                   # world z, onto the north walk
DOOR_SET = 0.1                                 # the leaf's middle, into the wall from the room's face
WINDOW = (0.45, 22.3, 23.6)                    # half width, sill, head
WINDOW_IN = (0.68, 22.12, 23.8)                # the splay's mouth in the room
LOOP = (0.07, 1.1)                             # half width, height
LOOPS = ((NORTH, 0.4, 18.9), (EAST, -30.4, 18.9), (SOUTH, 1.3, 18.9), (WEST, -31.0, 18.9), (WEST, -30.6, 15.6))
JOISTS = (-1.68, -0.52, 0.28, 1.12, 2.02, 3.18)

# --- The underkeep ----------------------------------------------------------------------------------
FLOOR = 0.3
FRONT, BACK = -3.2, -1.7                       # the portal block, west and east: set into the bank, 1.6 m out of the wall
BLOCK_Z = (-43.0, -37.0)
BLOCK_TOP, COPING = 5.9, 6.2
ARCH_Z, ARCH_R, SPRING = -40.0, 1.3, 2.6
RING, RING_PROUD, WEDGES = 0.7, 0.2, 7
THRESHOLD = (-3.85, -42.05, -37.95)            # west edge, south and north ends
GATE_X, GATE_FOOT, GATE_TOP = -2.68, 2.75, 5.5
PASSAGE_Z, PASSAGE_TOP = (-40.9, -39.1), 2.7
ROOM = (1.2, 8.2, -43.5, -36.5, 3.9)           # x, z, ceiling
BARS_Z, BARS_TOP = (-41.0, -39.0), 2.7
CORRIDOR = (2.0, 3.4, -36.5, -31.6)            # x, z; the passage's ceiling
SHAFT = (1.6, 3.8, -31.6, -28.0, 4.8)          # x, z, ceiling: the foot of the dungeon's ladder
BACKING = (-1.97, -1.4, -42.2, -38.0)          # x, z: a dark sheet closing the terrain hole's edge over the block, behind the cliff's rocks (west_cliff.py)
# Terrain cells to open (world x, z from, x, z to), each edge on the terrain's hole grid and inside stone.
# Last: the height the ground inside is sunk to, under the lowest floor there (a bake sees the terrain without its holes).
# Only a corner between hole cells is sunk: the one behind the archway is one cell wide and has none, LINK crosses it.
HOLES = ((-2.9297, -35.1563, 4.8828, -27.3438, 4.4), (-2.9297, -41.9922, -1.9531, -38.0859, -0.7))
LINK = (-3.4, -0.8, -40.0, 1.4)                # agents cross the bank's phantom ground here: x from, x to, z, width


class KeepRooms:
    # ---- faces ------------------------------------------------------------------------------------
    @staticmethod
    def face(d):
        return Frame(0.0, 0.0, d)

    @staticmethod
    def span(d, s0, s1):
        """The stretch s0..s1 of world x or z as the face's own a, smaller first."""
        k = d[1] if d[1] else -d[0]
        return (min(s0 * k, s1 * k), max(s0 * k, s1 * k))

    @staticmethod
    def out(d, at):
        """The plane at world `at` as the face's c."""
        return at * (d[0] + d[1])

    def _cells(self, d, s0, s1, y0, y1, holes):
        """The rectangles (a0, a1, y0, y1) left of a face round its holes (s0, s1, y0, y1), in columns."""
        a0, a1 = self.span(d, s0, s1)
        cut = [(self.span(d, h[0], h[1]) + (h[2], h[3])) for h in holes if h[3] > y0 + 1e-6 and h[2] < y1 - 1e-6]
        xs = sorted({a0, a1} | {x for h in cut for x in h[:2] if a0 < x < a1})
        for l, r in zip(xs, xs[1:]):
            y = y0
            for h in sorted((h for h in cut if h[0] < (l + r) * 0.5 < h[1]), key=lambda h: h[2]):
                if h[2] > y + 1e-6:
                    yield (l, r, y, h[2])
                y = max(y, h[3])
            if y < y1 - 1e-6:
                yield (l, r, y, y1)

    def panel(self, mesh, d, at, s0, s1, y0, y1, mat, holes=(), tile=None):
        """A flat face looking along d, left open at its holes, mapped from the world."""
        fr, c, tile = self.face(d), self.out(d, at), tile or (2.0 if mat == WORN else MASONRY_TILE)
        for l, r, b, t in self._cells(d, s0, s1, y0, y1, holes):
            pts = [fr.w(l, c), fr.w(r, c), fr.w(r, c), fr.w(l, c)]
            ys = (b, b, t, t)
            back = fr.w((l + r) * 0.5, c - 1.0)
            self.quad(mesh, [(p[0], y, p[1]) for p, y in zip(pts, ys)], [(a / tile, y / tile) for a, y in ((l, b), (r, b), (r, t), (l, t))],
                      mat, (back[0], (b + t) * 0.5, back[1]))

    def level(self, mesh, x0, x1, z0, z1, y, mat, up=True, tile=None):
        tile = tile or (2.0 if mat == WORN else MASONRY_TILE)
        self.quad(mesh, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [(x0 / tile, z0 / tile), (x1 / tile, z0 / tile), (x1 / tile, z1 / tile), (x0 / tile, z1 / tile)],
                  mat, ((x0 + x1) * 0.5, y + (-1.0 if up else 1.0), (z0 + z1) * 0.5))

    @staticmethod
    def to_floor(holes, drop=0.5):
        """The same openings cut a little under the floor they stand on: wall left level with the floor would bake as a
        Not Walkable strip across the doorway."""
        return [(s0, s1, y0 - drop, y1) for s0, s1, y0, y1 in holes]

    def reveal(self, mesh, d, at, hole, at_back, back=None, mat=None, skip=()):
        """The four sides of an opening from the face at `at` to `at_back`, where its mouth is `back` (a splay)."""
        fr, back, tile = self.face(d), back or hole, 2.0 if mat == WORN else MASONRY_TILE
        a0, a1 = self.span(d, hole[0], hole[1])
        b0, b1 = self.span(d, back[0], back[1])
        c, e = self.out(d, at), self.out(d, at_back)
        mid = fr.w((a0 + a1 + b0 + b1) * 0.25, (c + e) * 0.5)
        middle = (mid[0], (hole[2] + hole[3] + back[2] + back[3]) * 0.25, mid[1])
        near = [(a0, hole[2]), (a1, hole[2]), (a1, hole[3]), (a0, hole[3])]
        far = [(b0, back[2]), (b1, back[2]), (b1, back[3]), (b0, back[3])]
        for k, key in enumerate(("sill", "right", "head", "left")):
            if key in skip:
                continue
            j = (k + 1) % 4
            pts = []
            for (a, y), depth in ((near[k], c), (near[j], c), (far[j], e), (far[k], e)):
                x, z = fr.w(a, depth)
                pts.append((x, y, z))
            m = [sum(p[i] for p in pts) * 0.25 for i in range(3)]
            along = [(p[1] if key in ("right", "left") else (p[0] if d[1] else p[2])) / tile for p in pts]
            across = [c / tile, c / tile, e / tile, e / tile]
            uv = [(v, u) for u, v in zip(along, across)] if key in ("right", "left") else list(zip(along, across))
            self.quad(mesh, pts, uv, mat, [2.0 * m[i] - middle[i] for i in range(3)])

    def chipped(self, mesh, at, u0, u1, v0, v1, w, back, mat, bevel=0.03):
        """A block whose face at `w` has worn edges: `at(u, v, w)` gives the world point, `back` where its sides end."""
        rng, tile = self.rng, 2.0
        du, dv = rng.random(), rng.random()
        side = 1.0 if w > back else -1.0
        outer = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        inner = [(u + (1 if u == u0 else -1) * bevel * rng.uniform(0.7, 1.9), v + (1 if v == v0 else -1) * bevel * rng.uniform(0.7, 1.9)) for u, v in outer]
        drop = [w - side * bevel * rng.uniform(0.6, 1.3) for _ in outer]
        middle = at((u0 + u1) * 0.5, (v0 + v1) * 0.5, w - side * max(0.2, bevel * 4.0))
        self.quad(mesh, [at(u, v, w) for u, v in inner], [(du + u / tile, dv + v / tile) for u, v in inner], mat, middle)
        for k in range(4):
            j = (k + 1) % 4
            self.quad(mesh, [at(*outer[k], drop[k]), at(*outer[j], drop[j]), at(*inner[j], w), at(*inner[k], w)],
                      [(du + p[0] / tile, dv + p[1] / tile) for p in (outer[k], outer[j], inner[j], inner[k])], mat, middle)
            flat = 0 if outer[k][1] == outer[j][1] else 1
            uv = [(du + outer[i][flat] / tile, dv + d / tile) for i, d in ((k, drop[k]), (j, drop[j]), (j, back), (k, back))]
            self.quad(mesh, [at(*outer[k], drop[k]), at(*outer[j], drop[j]), at(*outer[j], back), at(*outer[k], back)], uv, mat, middle)

    def great(self, mesh, d, at, s0, s1, rows, holes=(), depth=0.14, size=(1.05, 1.9), mat=None, ends=None, low=None):
        """Huge old blocks on a face, a row per (y0, y1) of `rows`, left out at the holes. `ends[k]`: how deep the first and
        last block of row k go (a corner stone, whose end shows round the corner); `low`: rows wholly under it are left out."""
        rng, fr, c = self.rng, self.face(d), self.out(d, at)
        mat = WORN if mat is None else mat
        for k, (y0, y1) in enumerate(rows):
            if low is not None and y1 < low:
                continue
            a0, a1 = self.span(d, s0, s1)
            corner = ends[k] if ends else None
            if corner is not None and corner < 0.0:            # this row's corners belong to the neighbouring faces
                a0, a1, corner = a0 - corner, a1 + corner, None
            runs = [(a0, a1)]
            for h in holes:
                if h[3] <= y0 + 0.02 or h[2] >= y1 - 0.02:
                    continue
                b0, b1 = self.span(d, h[0], h[1])
                runs = [p for l, r in runs for p in ((l, min(r, b0)), (max(l, b1), r)) if p[1] - p[0] > 0.05]
            for l, r in runs:
                a = l
                while a < r - 0.05:
                    n = rng.uniform(*size)
                    if r - (a + n) < 0.75:
                        n = r - a if r - a < size[1] * 1.15 else (r - a) * rng.uniform(0.42, 0.58)
                    deep = corner if corner and (a <= a0 + 1e-6 or a + n >= a1 - 1e-6) else depth
                    self.chipped(mesh, lambda u, v, w: (fr.w(u, w)[0], v, fr.w(u, w)[1]), a + 0.006, a + n - 0.006, y0 + 0.006, y1 - 0.006,
                                 c + rng.uniform(-0.016, 0.014), c - deep, mat)
                    a += n

    def slabs(self, mesh, x0, x1, z0, z1, y, up=True, hole=None, size=(1.1, 2.0), thick=0.12, mat=None):
        """Very large flat slabs, a floor (`up`) or a ceiling, their shown faces at y, round an opening (x0, x1, z0, z1)."""
        rng, fr = self.rng, self.face(NORTH)
        mat = WORN if mat is None else mat
        bands = [(z0, z1, ((x0, x1),))]
        if hole:
            bands = [(z0, hole[2], ((x0, x1),)), (hole[2], hole[3], ((x0, hole[0]), (hole[1], x1))), (hole[3], z1, ((x0, x1),))]
        sign = 1.0 if up else -1.0
        for b0, b1, runs in bands:
            for r0, r1 in runs:
                if b1 - b0 < 0.03 or r1 - r0 < 0.03:
                    continue
                self.level(mesh, r0, r1, b0, b1, y - sign * 0.05, mat, up)
                n = max(1, int(round((b1 - b0) / rng.uniform(1.15, 1.6))))
                for k in range(n):
                    l0, l1, a = b0 + (b1 - b0) * k / n, b0 + (b1 - b0) * (k + 1) / n, r0
                    while a < r1 - 0.03:
                        w = rng.uniform(*size)
                        if r1 - (a + w) < 0.7:
                            w = r1 - a
                        top = y - rng.uniform(0.0, 0.012) * sign
                        self.chipped(mesh, lambda u, v, h: (u, h, v), a + 0.006, a + w - 0.006, l0 + 0.006, l1 - 0.006, top, y - sign * thick, mat, bevel=0.018)
                        a += w

    # ---- boxes ------------------------------------------------------------------------------------
    def solid(self, name, x0, x1, y0, y1, z0, z1, lst="colliders"):
        self.collider(name, self.face(NORTH), x0, x1, y0, y1, z0, z1, lst=lst)

    def solid_wall(self, name, d, at, back, s0, s1, y0, y1, holes=()):
        """A wall's boxes from the face at `at` to `back`, round its openings."""
        c, e = sorted((self.out(d, at), self.out(d, back)))
        for l, r, b, t in self._cells(d, s0, s1, y0, y1, holes):
            self.collider(name, self.face(d), l, r, b, t, c, e)

    def iron_box(self, mesh, x0, x1, y0, y1, z0, z1):
        fr = self.face(NORTH)
        mesh.framed(self.P((x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az),
                    ((x1 - x0) * 0.5, (y1 - y0) * 0.5, (z1 - z0) * 0.5), 0, IRON, mode="iron")

    # ---- the keep ---------------------------------------------------------------------------------
    @staticmethod
    def hatch(x, z, facing):
        """The opening over a ladder: world x0, x1, z0, z1."""
        a, b = z - facing * HATCH_BACK, z + facing * HATCH_FRONT
        return (x - HATCH_X, x + HATCH_X, min(a, b), max(a, b))

    def hatch_at(self, floor):
        return next(self.hatch(x, z, facing) for _, x, z, facing, _, top, _ in LADDERS if abs(top - floor) < 0.01)

    def plank_floor(self, y, x0, x1, z0, z1, joists=True):
        """Wide planks along x on joists along z, round the hatch, with its flush timber frame and its boxes."""
        rng, fr = self.rng, self.face(NORTH)
        deck, under = self.parts["Deck"], self.parts["Joists"]
        h0, h1, k0, k1 = self.hatch_at(y)
        f = 0.13                                                              # the frame's timbers
        o = (h0 - f, h1 + f, k0 - f, k1 + f)
        for b0, b1, runs in ((z0, o[2], ((x0, x1),)), (o[2], o[3], ((x0, o[0]), (o[1], x1))), (o[3], z1, ((x0, x1),))):
            n = max(1, int(round((b1 - b0) / 0.26)))
            edges = [b0 + (b1 - b0) * (k + (rng.uniform(-0.12, 0.12) if 0 < k < n else 0.0)) / n for k in range(n + 1)]
            for l, r in zip(edges, edges[1:]):
                for r0, r1 in runs:
                    if r1 - r0 < 0.03:
                        continue
                    cut = [r0, r1] if r1 - r0 < 3.4 else [r0, rng.choice(JOISTS[1:5]), r1]
                    for a0, a1 in zip(cut, cut[1:]):
                        self.timber(deck, fr, a0 + 0.002, a1 - 0.002, y - 0.05, y - rng.uniform(0.0, 0.006), l + 0.003, r - 0.003, 0, WOOD)
        for a0, a1, c0, c1, grain in ((o[0], o[1], o[2], k0, 0), (o[0], o[1], k1, o[3], 0), (o[0], h0, k0, k1, 2), (h1, o[1], k0, k1, 2)):
            self.timber(deck, fr, a0, a1, y - 0.24, y + 0.004, c0, c1, grain, FRAME)
        if joists:
            for x in JOISTS:
                runs = ((z0, o[2]), (o[3], z1)) if o[0] - 0.09 < x < o[1] + 0.09 and not (x < h0 - f + 0.02 or x > h1 + f - 0.02) else ((z0, z1),)
                for a, b in runs:
                    if b - a > 0.05:
                        self.timber(under, fr, x - 0.08, x + 0.08, y - 0.25, y - 0.05, a, b, 2, FRAME)
        for a0, a1, c0, c1 in ((x0, x1, z0, k0), (x0, x1, k1, z1), (x0, h0, k0, k1), (h1, x1, k0, k1)):
            self.solid("Floor_%d" % round(y * 100), a0, a1, y - 0.25, y, c0, c1)

    def openings(self, d):
        """What is cut in the keep's wall that looks along d: (outer hole, inner hole, kind), world."""
        cx, cz = (X0 + X1) * 0.5, (Z0 + Z1) * 0.5
        mid = cx if d[1] else cz
        found = [((mid - WINDOW[0], mid + WINDOW[0], WINDOW[1], WINDOW[2]), (mid - WINDOW_IN[0], mid + WINDOW_IN[0], WINDOW_IN[1], WINDOW_IN[2]), "window")]
        for face, s, y in LOOPS:
            if face == d:
                found.append(((s - LOOP[0], s + LOOP[0], y, y + LOOP[1]), (s - 0.36, s + 0.36, y - 0.12, y + LOOP[1] + 0.12), "loop"))
        for face, (a, b) in ((SOUTH, DOOR_SOUTH), (EAST, DOOR_EAST)):
            if face == d:
                hole = (a, b, GUARDROOM, GUARDROOM + DOOR_HEAD)
                found.append((hole, hole, "door"))
        return found

    def keep(self):
        x, z = self.tower_at
        if abs(x - (X0 + X1) * 0.5) > 0.01 or abs(z - (Z0 + Z1) * 0.5) > 0.01:
            raise ValueError("the layout's fort-tower moved: the keep's rooms are written for (%.2f, %.2f)" % ((X0 + X1) * 0.5, (Z0 + Z1) * 0.5))
        if any(abs(a - b) > 1e-6 for a, b in (((X1 - X0) * 0.5, KEEP_HALF), ((Z1 - Z0) * 0.5, KEEP_HALF), (ROOF, KEEP_FLOOR), (GUARDROOM, WALK))):
            raise ValueError("the keep's rooms (X0..Z1, ROOF, GUARDROOM) and the walls' script (KEEP_HALF, KEEP_FLOOR, WALK) disagree")
        walks = (self.west.p[1][0] + 0.22, self.north.square(0, KEEP_HALF / abs(self.north.d[0][0]), -0.22)[1])   # each walk's middle at the keep
        if any(abs((a + b) * 0.5 - at) > 0.25 for (a, b), at in zip((DOOR_SOUTH, DOOR_EAST), walks)):
            raise ValueError("a wall line moved: the keep's doors %s, %s no longer open onto the walks (%.2f, %.2f)" % (DOOR_SOUTH, DOOR_EAST, *walks))
        rng = self.rng
        self.piece("Keep", x, z)
        t, floor, iron = self.parts["Tower"], self.parts["Floor"], self.parts["Iron"]
        h = KEEP_HALF
        fr = Frame(x, z, NORTH)
        foot = self.ground.low([(x + sx * (h + 0.4), z + sz * (h + 0.4)) for sx in (-1, 0, 1) for sz in (-1, 0, 1)]) - BURY
        outer = {NORTH: Z1, EAST: X1, SOUTH: Z0, WEST: X0}
        inner = {NORTH: IZ1, EAST: IX1, SOUTH: IZ0, WEST: IX0}
        along = lambda d, a, b, c, e: (a, b) if d[1] else (c, e)            # a wall's stretch in world x or z
        # the podium: huge old blocks, every other row turning the corner
        rows, y = [], PODIUM_TOP
        while y > foot:
            n = rng.uniform(1.0, 1.3)
            rows.append((y - n, y))
            y -= n
        under_way = (CORRIDOR[0] - 0.4, CORRIDOR[1] + 0.4, foot - 1.0, 3.2)   # the dungeon's corridor runs under the south wall
        for k, d in enumerate((NORTH, EAST, SOUTH, WEST)):
            sign = d[0] + d[1]
            at = outer[d] + sign * PODIUM
            s0, s1 = along(d, X0 - PODIUM, X1 + PODIUM, Z0 - PODIUM, Z1 + PODIUM)
            low = self.ground.low([(s, at + sign * 0.3) if d[1] else (at + sign * 0.3, s) for s in (s0, (s0 * 3 + s1) / 4, (s0 + s1) * 0.5, (s0 + s1 * 3) / 4, s1)]) - 0.3
            cut = [under_way] if d == SOUTH else []
            self.great(t, d, at, s0, s1, rows, cut, ends=[0.62 if (r + k) % 2 == 0 else -0.62 for r in range(len(rows))], low=low)
            self.panel(t, d, at - sign * 0.1, s0 + 0.1, s1 - 0.1, max(foot, low - 0.6), PODIUM_TOP - 0.02, WORN, cut)
        self.level(t, X0 - PODIUM + 0.05, X1 + PODIUM - 0.05, Z1 - 0.1, Z1 + PODIUM - 0.05, PODIUM_TOP - 0.02, WORN)
        self.level(t, X0 - PODIUM + 0.05, X1 + PODIUM - 0.05, Z0 - PODIUM + 0.05, Z0 + 0.1, PODIUM_TOP - 0.02, WORN)
        self.level(t, X0 - PODIUM + 0.05, X0 + 0.1, Z0 + 0.1, Z1 - 0.1, PODIUM_TOP - 0.02, WORN)
        self.level(t, X1 - 0.1, X1 + PODIUM - 0.05, Z0 + 0.1, Z1 - 0.1, PODIUM_TOP - 0.02, WORN)
        # the Company's masonry over it, two skins with the openings through them
        under = ((UNDERCROFT, 6.35), (6.35, 7.6), (7.6, 8.75), (8.75, STORE), (STORE, 11.5))
        for d in (NORTH, EAST, SOUTH, WEST):
            sign = d[0] + d[1]
            back = (-d[0], -d[1])                                            # the way the room's side of the wall looks
            cut = self.openings(d)
            s0, s1 = along(d, X0, X1, Z0, Z1)
            i0, i1 = along(d, IX0, IX1, IZ0, IZ1)
            self.panel(t, d, outer[d], s0, s1, PODIUM_TOP - 0.05, ROOF - 0.05, OLD, [h for o in cut for h in (self.to_floor([o[0]]) if o[2] == "door" else [o[0]])])
            self.panel(t, back, inner[d], i0, i1, PODIUM_TOP - 0.04, ROOF - 0.05, OLD, [h for o in cut for h in (self.to_floor([o[1]]) if o[2] == "door" else [o[1]])])
            self.panel(t, back, inner[d] - sign * -0.06, i0 - 0.08, i1 + 0.08, UNDERCROFT - 0.4, PODIUM_TOP, WORN)
            self.great(t, back, inner[d] - sign * 0.05, i0, i1, under)
            face = Frame(x, z, d)
            for hole, mouth, kind in cut:
                self.reveal(t, d, outer[d], hole, inner[d], mouth, OLD, skip=("sill",) if kind == "door" else ())
                a, b = face.local(*((hole[0], outer[d]) if d[1] else (outer[d], hole[0])))[0], face.local(*((hole[1], outer[d]) if d[1] else (outer[d], hole[1])))[0]
                a, b = min(a, b), max(a, b)
                if kind == "door":
                    for l, r in ((a - 0.24, a), (b, b + 0.24)):
                        self.block(t, face, l, r, hole[2], hole[3], h - 0.02, h + 0.06, DRESSED, skip=((2, 0),))
                    self.block(t, face, a - 0.32, b + 0.32, hole[3], hole[3] + 0.3, h - 0.02, h + 0.07, DRESSED, skip=((2, 0),))
                    self.block(floor, face, a, b, GUARDROOM - 0.2, GUARDROOM - 0.002, h - 1.0, h + 0.02, DRESSED)
                    # lower down the stone is left out of the bake (Joists): level with the floor's underside it would close the doorway
                    self.block(self.parts["Joists"], face, a, b, GUARDROOM - 0.52, GUARDROOM - 0.2, h - 1.0, h + 0.02, DRESSED)
                    self.collider("Sill", face, a, b, GUARDROOM - 0.25, GUARDROOM, h - 1.0, h)
                elif kind == "loop":
                    self.block(t, face, a - 0.2, b + 0.2, hole[2] - 0.14, hole[2], h - 0.02, h + 0.04, DRESSED, skip=((2, 0),))
                    self.block(t, face, a - 0.2, b + 0.2, hole[3], hole[3] + 0.14, h - 0.02, h + 0.04, DRESSED, skip=((2, 0),))
                else:
                    self.block(t, face, a - 0.14, b + 0.14, hole[2] - 0.17, hole[2], h - 0.3, h + 0.07, DRESSED, skip=((2, 0),))
                    self.block(t, face, a - 0.22, b + 0.22, hole[3], hole[3] + 0.26, h - 0.02, h + 0.05, DRESSED, skip=((2, 0),))
                    mid, c = (a + b) * 0.5, h - 0.28                          # crossed bars, let into the stone
                    y_mid = (hole[2] + hole[3]) * 0.5
                    for half, y0, y1 in ((0.022, hole[2] - 0.02, hole[3] + 0.02), ((b - a) * 0.5 + 0.03, y_mid - 0.022, y_mid + 0.022)):
                        wx, wz = face.w(mid, c)
                        iron.framed(self.P(wx, (y0 + y1) * 0.5, wz), self.V(face.rx), (0.0, 1.0, 0.0), self.V(face.az), (half, (y1 - y0) * 0.5, 0.022), 0, IRON, mode="iron")
                        self.collider("Window_Bar", face, mid - half, mid + half, y0, y1, c - 0.03, c + 0.03)
            # the roof's edge, as the walls': string course, parapet, merlons, corner stones
            self.block(t, face, -h - 0.06, h + 0.06, KEEP_FLOOR - 0.2, KEEP_FLOOR, h - 0.02, h + 0.06, DRESSED, skip=((2, 0),))
            self.mbox(t, face, -h, h, KEEP_FLOOR - 0.06, KEEP_TOP, h - 0.45, h, OLD, skip=("y-",))
            self.merlons(t, face, -h, h, h - 0.45, h, KEEP_TOP, KEEP_MERLON, OLD, DRESSED)
            self.quoins(t, face, h, h, 1, 1, PODIUM_TOP, KEEP_FLOOR - 0.2, DRESSED)
            self.collider("Parapet", face, -h, h, KEEP_FLOOR - 0.1, KEEP_TOP, h - 0.45, h)
            n = max(1, int((2 * h + (MERLON_STEP - MERLON)) / MERLON_STEP))
            gap = (2 * h - n * MERLON) / n
            for k in range(n):
                s = -h + gap * 0.5 + k * (MERLON + gap)
                self.collider("Merlon", face, s, s + MERLON, KEEP_TOP, KEEP_MERLON, h - 0.45, h)
            # the wall's boxes: one skin from the room to the outside, the podium's thicker
            self.solid_wall("Wall", d, outer[d] + sign * PODIUM, inner[d] - sign * 0.05, *along(d, X0 - PODIUM, X1 + PODIUM, Z0 - PODIUM, Z1 + PODIUM), foot, PODIUM_TOP, [under_way] if d == SOUTH else ())
            self.solid_wall("Wall", d, outer[d], inner[d], s0, s1, PODIUM_TOP, ROOF - 0.1, [o[0] for o in cut if o[2] != "loop"])
        # the floors
        hole = self.hatch_at(UNDERCROFT)
        self.slabs(floor, IX0 - 0.05, IX1 + 0.05, IZ0 - 0.05, IZ1 + 0.05, UNDERCROFT, hole=hole)
        for d, at, s0, s1 in ((EAST, hole[0], hole[2], hole[3]), (WEST, hole[1], hole[2], hole[3]), (NORTH, hole[2], hole[0], hole[1]), (SOUTH, hole[3], hole[0], hole[1])):
            self.panel(t, d, at, s0, s1, SHAFT[4] - 0.02, UNDERCROFT - 0.03, WORN)
        for a0, a1, c0, c1 in ((IX0, IX1, IZ0, hole[2]), (IX0, IX1, hole[3], IZ1), (IX0, hole[0], hole[2], hole[3]), (hole[1], IX1, hole[2], hole[3])):
            self.solid("Floor_520", a0, a1, UNDERCROFT - 0.38, UNDERCROFT, c0, c1)
        for y in (STORE, GUARDROOM, UPPER, WATCH):
            self.plank_floor(y, IX0 - 0.03, IX1 + 0.03, IZ0 - 0.03, IZ1 + 0.03)
        e = 0.56                                                             # the roof's planks run to the parapet
        self.plank_floor(ROOF, IX0 - e, IX1 + e, IZ0 - e, IZ1 + e)
        h0, h1, k0, k1 = self.hatch_at(ROOF)                                 # its shutter lies open beside it
        lid = self.parts["Timber"]
        for k in range(4):
            self.timber(lid, self.face(NORTH), h1 + 0.2 + k * 0.25, h1 + 0.445 + k * 0.25, ROOF, ROOF + 0.05, k0 - 0.03, k1 + 0.03, 2, WOOD)
        for c in (k0 + 0.18, k1 - 0.18):
            self.timber(lid, self.face(NORTH), h1 + 0.23, h1 + 1.17, ROOF + 0.05, ROOF + 0.085, c - 0.05, c + 0.05, 0, FRAME)
        # ladders: the climbable ones are dressed in Unity (LadderSkinSO)
        for name, lx, lz, facing, y0, y1, skin in LADDERS:
            self.add_ladder(name, lx, lz, facing, y0, y1, skin)
        wx, wz = LOOPS[0][1], Z1 + 0.012                                       # the upper room's north loop glows at night
        self._piece["windows"].append({"name": "Window_Lit", "position": [round(v, 3) for v in self.P(wx, LOOPS[0][2] + LOOP[1] * 0.5, wz)],
                                       "out": [0.0, 0.0, 1.0], "size": [0.12, LOOP[1] - 0.06, 1.0]})
        self.gallery(fr, h)
        self.anchor("keep", x, z, KEEP_HALF, KEEP_MERLON)
        self.anchor("doorSouth", *DOOR_SOUTH, GUARDROOM, GUARDROOM + DOOR_HEAD, Z0, IZ0)
        self.anchor("doorEast", *DOOR_EAST, GUARDROOM, GUARDROOM + DOOR_HEAD, X1, IX1)
        # world hinge and yaw: both leaves swing into the room (DoorInteractable turns them +90 degrees)
        self.anchor("hingeSouth", DOOR_SOUTH[1], GUARDROOM, IZ0 - DOOR_SET, 180.0)
        self.anchor("hingeEast", IX1 + DOOR_SET, GUARDROOM, DOOR_EAST[1], 90.0)
        self.anchor("floors", FLOOR, UNDERCROFT, STORE, GUARDROOM, UPPER, WATCH, ROOF)
        self.end_piece()
        self.restrict("Keep", IX0, IX1, UNDERCROFT, ROOF - 0.3, IZ0, IZ1)
        self.restrict("Keep_Roof", IX0 - 0.5, IX1 + 0.5, ROOF - 0.1, ROOF + 2.6, IZ0 - 0.5, IZ1 + 0.5)

    def add_ladder(self, name, x, z, facing, y0, y1, skin):
        self._piece["ladders"].append({"name": name, "position": [round(v, 4) for v in self.P(x, y0, z)], "yaw": 0.0 if facing > 0 else 180.0,
                                       "height": round(y1 - y0, 4), "half": 0.3, "skin": skin})

    def restrict(self, name, x0, x1, y0, y1, z0, z1):
        """A box of the Company's ground, world."""
        self.restricted.append({"name": name, "centre": [round((a + b) * 0.5, 3) for a, b in ((x0, x1), (y0, y1), (z0, z1))],
                                "size": [round(b - a, 3) for a, b in ((x0, x1), (y0, y1), (z0, z1))]})

    def gallery(self, fr, h):
        """The corner gallery: a plank walk on posts and struts round the keep's bailey corner, from the west walk to the
        north walk, so the walks still join when the keep's doors are shut."""
        x, z = self.tower_at
        w1 = self.west.p[1]
        deck, timber, g = self.parts["Deck"], self.parts["Timber"], KEEP_GALLERY
        a_in = (w1[0] + HALF) - x - 0.05                                   # the west walk's inner edge
        t_n = (h + g) / abs(self.north.d[0][0])
        c_end = self.north.square(0, t_n, -HALF)[1] - z + 0.3              # into the north walk's inner edge
        self.boards(deck, fr, a_in, h + g, WALK - 0.05, WALK + 0.01, -h - g, -h, along=True, width=0.24)
        self.boards(deck, fr, h, h + g, WALK - 0.05, WALK + 0.01, -h, c_end, along=False, width=0.24)
        self.collider("Gallery_South", fr, a_in, h + g, WALK - 0.2, WALK + 0.01, -h - g, -h)
        self.collider("Gallery_East", fr, h, h + g, WALK - 0.2, WALK + 0.01, -h, c_end)
        for a0, a1, c0, c1, grain in ((a_in, h + g, -h - g + 0.05, -h - g + 0.21, 0), (a_in, h + g, -h - 0.3, -h - 0.14, 0),
                                      (h + g - 0.21, h + g - 0.05, -h - g, c_end, 2), (h + 0.14, h + 0.3, -h, c_end, 2)):
            self.timber(self.parts["Joists"], fr, a0, a1, WALK - 0.23, WALK - 0.05, c0, c1, grain, FRAME)
        for a, c in ((a_in + 0.5, -h - g + 0.13), (h + g - 0.13, -h - g + 0.13), (h + g - 0.13, c_end - 0.9)):
            px, pz = fr.w(a, c)
            ground = self.ground.at(px, pz)
            self.log(timber, (px, ground - 0.4, pz), (px, WALK - 0.23, pz), 0.1, sides=7, rings=3)
            self.collider("Gallery_Post", fr, a - 0.1, a + 0.1, ground - 0.3, WALK - 0.23, c - 0.1, c + 0.1)
        for a in (a_in + 2.2,):                                            # a strut out of the keep's face under the long arm
            p0, p1 = fr.w(a, -h - g + 0.13), fr.w(a, -h - 0.02)
            self.log(timber, (p0[0], WALK - 0.23, p0[1]), (p1[0], WALK - 1.4, p1[1]), 0.07)
        self.rail("Gallery_Rail_South", fr, a_in + 0.35, h + g - 0.08, -h - g + 0.08, WALK)
        east_edge = Frame(x, z, (1.0, 0.0))                                # ax south: a = -(c of the keep's frame)
        self.rail("Gallery_Rail_East", east_edge, -(c_end - 0.45), h + g - 0.08, h + g - 0.08, WALK)
        self.anchor("keepGallery", x + a_in, x + h + g, z - h - g, z + c_end)

    # ---- the underkeep ----------------------------------------------------------------------------
    def arc(self, r, deg):
        """A point of the archway's circle: world z, y. 0 degrees is the north springing, 180 the south one."""
        return ARCH_Z + r * math.cos(math.radians(deg)), SPRING + r * math.sin(math.radians(deg))

    def underkeep(self):
        rng = self.rng
        self.piece("Underkeep", FRONT, ARCH_Z)
        t, floor, iron, gate = self.parts["Tower"], self.parts["Floor"], self.parts["Iron"], self.parts["Gate"]
        z0, z1 = BLOCK_Z
        south, north = ARCH_Z - ARCH_R, ARCH_Z + ARCH_R
        foot = -0.7
        # -- the block: three outer faces of huge blocks, the arch cut out of the front
        rows = ((-0.7, 0.4), (0.4, 1.5), (1.5, SPRING), (SPRING, 3.55), (3.55, 4.7), (4.7, BLOCK_TOP))
        cut = (ARCH_R + 0.25, ARCH_R + 0.25, ARCH_R + 0.25, 1.5, 1.0, 0.0)      # half the gap each row leaves; the ring covers its edges
        corner = [0.62 if k % 2 == 0 else -0.62 for k in range(len(rows))]
        self.great(t, WEST, FRONT, z0, z1, rows, [(ARCH_Z - c, ARCH_Z + c, y0, y1) for c, (y0, y1) in zip(cut, rows) if c], ends=corner, size=(1.0, 1.6))
        self.great(t, WEST, FRONT, ARCH_Z - 1.0, ARCH_Z + 1.0, ((SPRING + ARCH_R + 0.05, 4.7),), size=(0.9, 1.1))   # over the crown, behind the wedges
        other = [-c for c in corner]
        for d, at in ((SOUTH, z0), (NORTH, z1)):
            # the front corner alternates with the front face; the far end runs into the bank
            for k, (y0, y1) in enumerate(rows):
                inset = 0.62 if other[k] < 0 else 0.0
                self.great(t, d, at, FRONT + inset, BACK + 0.2, ((y0, y1),), size=(1.0, 1.7), ends=[0.62 if other[k] > 0 else None])
            sign = d[0] + d[1]
            self.panel(t, d, at - sign * 0.1, FRONT + 0.1, BACK + 0.2, foot, BLOCK_TOP, WORN)
        # the front's backing, round the arch
        c = FRONT + 0.08
        steps = 16
        ring = [self.arc(ARCH_R + 0.05, 180.0 * k / steps) for k in range(steps + 1)]
        def front_quad(pts):
            self.quad(t, [(c, y, z) for z, y in pts], [(z / 2.0, y / 2.0) for z, y in pts], WORN, (c + 1.0, sum(p[1] for p in pts) / len(pts), sum(p[0] for p in pts) / len(pts)))
        front_quad([(z0 + 0.1, foot), (south, foot), (south, SPRING), (z0 + 0.1, SPRING)])
        front_quad([(north, foot), (z1 - 0.1, foot), (z1 - 0.1, SPRING), (north, SPRING)])
        for (za, ya), (zb, yb) in zip(ring, ring[1:]):
            front_quad([(zb, yb), (za, ya), (za, BLOCK_TOP), (zb, BLOCK_TOP)])
        front_quad([(north + 0.05, SPRING), (z1 - 0.1, SPRING), (z1 - 0.1, BLOCK_TOP), (north + 0.05, BLOCK_TOP)])
        front_quad([(z0 + 0.1, SPRING), (south - 0.05, SPRING), (south - 0.05, BLOCK_TOP), (z0 + 0.1, BLOCK_TOP)])
        # -- the ring: two tall stones a side, seven wedges
        fr = self.face(WEST)                                                   # a = world z, c = -world x
        proud, inner = -FRONT + RING_PROUD, -FRONT - 0.55
        for side in (-1, 1):
            for y0, y1 in ((-0.5, 1.72), (1.72, SPRING)):
                a = sorted((ARCH_Z + side * ARCH_R, ARCH_Z + side * (ARCH_R + RING)))
                self.block(t, fr, a[0], a[1], y0 + 0.006, y1 - 0.006, inner, proud + rng.uniform(-0.02, 0.02), WORN, skip=((2, 0),))
        for k in range(WEDGES):
            a0, a1 = 180.0 * k / WEDGES + 0.5, 180.0 * (k + 1) / WEDGES - 0.5
            face_c = proud + rng.uniform(-0.03, 0.03)
            outer_r = ARCH_R + RING + rng.uniform(-0.06, 0.07)
            uv = (rng.random(), rng.random())
            sub = 3
            degs = [a0 + (a1 - a0) * i / sub for i in range(sub + 1)]
            mid = self.arc(ARCH_R + RING * 0.5, (a0 + a1) * 0.5)
            inside = (-(face_c + inner) * 0.5, mid[1], mid[0])
            def put(pts, uvs):
                self.quad(t, [(-q, y, z) for q, y, z in pts], [(uv[0] + u / 2.0, uv[1] + v / 2.0) for u, v in uvs], WORN, inside)
            for d0, d1 in zip(degs, degs[1:]):
                (zi0, yi0), (zi1, yi1), (zo0, yo0), (zo1, yo1) = self.arc(ARCH_R, d0), self.arc(ARCH_R, d1), self.arc(outer_r, d0), self.arc(outer_r, d1)
                put([(face_c, yi0, zi0), (face_c, yi1, zi1), (face_c, yo1, zo1), (face_c, yo0, zo0)], [(zi0, yi0), (zi1, yi1), (zo1, yo1), (zo0, yo0)])
                put([(face_c, yi0, zi0), (face_c, yi1, zi1), (inner, yi1, zi1), (inner, yi0, zi0)], [(0.0, math.radians(d0)), (0.0, math.radians(d1)), (0.75, math.radians(d1)), (0.75, math.radians(d0))])
                put([(face_c, yo0, zo0), (face_c, yo1, zo1), (inner, yo1, zo1), (inner, yo0, zo0)], [(0.0, 2 * math.radians(d0)), (0.0, 2 * math.radians(d1)), (0.75, 2 * math.radians(d1)), (0.75, 2 * math.radians(d0))])
            for deg in (a0, a1):
                (zi, yi), (zo, yo) = self.arc(ARCH_R, deg), self.arc(outer_r, deg)
                put([(face_c, yi, zi), (face_c, yo, zo), (inner, yo, zo), (inner, yi, zi)], [(0.0, 0.0), (0.0, RING), (0.75, RING), (0.75, 0.0)])
        # -- the slab on top, in three stones flush with the face: rocks lie over its edge
        cuts = [z0, z0 + 1.9, z1 - 2.2, z1]
        for a, b in zip(cuts, cuts[1:]):
            self.block(t, fr, a + 0.006, b - 0.006, BLOCK_TOP, COPING + rng.uniform(-0.015, 0.015), -(BACK + 0.25), -FRONT, WORN)
        self.backing()
        # -- the archway inside: old blocks up to the springing, a plain vault over them
        for d, at in ((NORTH, south), (SOUTH, north)):
            self.great(t, d, at, FRONT + 0.5, BACK, ((0.2, 1.45), (1.45, SPRING)))
            self.panel(t, d, at - (d[0] + d[1]) * 0.1, FRONT + 0.4, BACK, 0.1, SPRING, WORN)
        steps = 12
        for k in range(steps):
            (za, ya), (zb, yb) = self.arc(ARCH_R + 0.01, 180.0 * k / steps), self.arc(ARCH_R + 0.01, 180.0 * (k + 1) / steps)
            mid = self.arc(ARCH_R * 2.0, 180.0 * (k + 0.5) / steps)
            for x0, x1 in ((FRONT + 0.4, GATE_X - 0.09), (GATE_X + 0.09, BACK)):
                self.quad(t, [(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], [(x0 / 2.0, k * 0.17), (x1 / 2.0, k * 0.17), (x1 / 2.0, (k + 1) * 0.17), (x0 / 2.0, (k + 1) * 0.17)],
                          WORN, ((x0 + x1) * 0.5, mid[1], mid[0]))
            # the gate's slot, black
            for x, look in ((GATE_X - 0.09, 1.0), (GATE_X + 0.09, -1.0)):
                (zc, yc), (zd, yd) = self.arc(ARCH_R + 0.5, 180.0 * k / steps), self.arc(ARCH_R + 0.5, 180.0 * (k + 1) / steps)
                self.quad(t, [(x, ya, za), (x, yb, zb), (x, yd, zd), (x, yc, zc)], [(0.1, 0.1)] * 4, DARK, (x - look, (ya + yd) * 0.5, (za + zd) * 0.5))
            (zc, yc), (zd, yd) = self.arc(ARCH_R + 0.5, 180.0 * k / steps), self.arc(ARCH_R + 0.5, 180.0 * (k + 1) / steps)
            self.quad(t, [(GATE_X - 0.09, yc, zc), (GATE_X + 0.09, yc, zc), (GATE_X + 0.09, yd, zd), (GATE_X - 0.09, yd, zd)], [(0.1, 0.1)] * 4, DARK, (GATE_X, mid[1] + 2.0 * math.sin(math.radians(180.0 * (k + 0.5) / steps)), ARCH_Z + 5.0 * math.cos(math.radians(180.0 * (k + 0.5) / steps))))
        self.raised_gate(gate)
        # -- the threshold: worn slabs, a little out of the arch
        self.slabs(floor, THRESHOLD[0], BACK, THRESHOLD[1], THRESHOLD[2], FLOOR, size=(1.0, 1.8), thick=0.5)
        # -- where the archway narrows to the passage
        p0, p1 = PASSAGE_Z
        hole = (p0, p1, FLOOR, PASSAGE_TOP)
        self.great(t, WEST, BACK, south - 0.1, north + 0.1, ((0.2, 1.45), (1.45, PASSAGE_TOP)), self.to_floor([hole]), size=(0.5, 0.9))
        self.great(t, WEST, BACK, south - 0.1, north + 0.1, ((PASSAGE_TOP, 4.0),), size=(2.9, 3.0))
        self.panel(t, WEST, BACK + 0.1, south - 0.1, north + 0.1, 0.1, 4.0, WORN, self.to_floor([hole]))
        # -- the passage, the room, the corridor and the ladder's foot: the old stone alone
        low = ((0.2, 1.45), (1.45, PASSAGE_TOP))
        rx0, rx1, rz0, rz1, top = ROOM
        cx0, cx1, cz0, cz1 = CORRIDOR
        sx0, sx1, sz0, sz1, stop = SHAFT
        for d, at, s0, s1 in ((NORTH, p0, BACK, rx0), (SOUTH, p1, BACK, rx0), (EAST, cx0, cz0, cz1), (WEST, cx1, cz0, cz1)):
            self.great(t, d, at, s0, s1, low)
            self.panel(t, d, at - (d[0] + d[1]) * 0.1, s0, s1, 0.1, PASSAGE_TOP + 0.1, WORN)
        full = ((0.2, 1.45), (1.45, PASSAGE_TOP), (PASSAGE_TOP, top))
        ways = {EAST: [(p0, p1, FLOOR, PASSAGE_TOP)], SOUTH: [(cx0, cx1, FLOOR, PASSAGE_TOP)], WEST: [(BARS_Z[0], BARS_Z[1], FLOOR, BARS_TOP)], NORTH: []}
        for d, at, s0, s1 in ((EAST, rx0, rz0, rz1), (WEST, rx1, rz0, rz1), (NORTH, rz0, rx0, rx1), (SOUTH, rz1, rx0, rx1)):
            sign = d[0] + d[1]
            for row in full[:2]:
                self.great(t, d, at, s0, s1, (row,), self.to_floor(ways[d]))
            lintel = ways[d][0] if ways[d] else None                            # one long stone over each opening
            if lintel:
                self.great(t, d, at, s0, lintel[0] - 0.45, (full[2],))
                self.great(t, d, at, lintel[1] + 0.45, s1, (full[2],))
                self.great(t, d, at + sign * 0.03, lintel[0] - 0.45, lintel[1] + 0.45, (full[2],), size=(4.0, 4.1))
                self.reveal(t, d, at, lintel, at - sign * 0.55, mat=WORN, skip=("sill",))
            else:
                self.great(t, d, at, s0, s1, (full[2],))
            self.panel(t, d, at - sign * 0.1, s0 - 0.12, s1 + 0.12, 0.1, top + 0.1, WORN, self.to_floor(ways[d]))
        shaft_rows = low + ((PASSAGE_TOP, 3.75), (3.75, stop))
        way = [(cx0, cx1, FLOOR, PASSAGE_TOP)]
        for d, at, s0, s1 in ((EAST, sx0, sz0, sz1), (WEST, sx1, sz0, sz1), (SOUTH, sz1, sx0, sx1), (NORTH, sz0, sx0, sx1)):
            holes = self.to_floor(way) if d == NORTH else ()
            self.great(t, d, at, s0, s1, shaft_rows, holes)
            self.panel(t, d, at - (d[0] + d[1]) * 0.1, s0 - 0.12, s1 + 0.12, 0.1, stop + 0.1, WORN, holes)
        # floors and ceilings
        self.slabs(floor, BACK, rx0, p0 - 0.05, p1 + 0.05, FLOOR)
        self.slabs(floor, rx0, rx1, rz0, rz1, FLOOR, size=(1.5, 2.6))
        self.slabs(floor, cx0 - 0.05, cx1 + 0.05, cz0, cz1, FLOOR, size=(1.5, 1.6))
        self.slabs(floor, sx0, sx1, sz0, sz1, FLOOR)
        self.slabs(t, BACK, rx0, p0 - 0.05, p1 + 0.05, PASSAGE_TOP, up=False)
        self.slabs(t, rx0, rx1, rz0, rz1, top, up=False, size=(2.1, 3.4))
        self.slabs(t, cx0 - 0.05, cx1 + 0.05, cz0, cz1, PASSAGE_TOP, up=False, size=(1.5, 1.6))
        self.slabs(t, sx0, sx1, sz0, sz1, stop, up=False, hole=self.hatch_at(UNDERCROFT))
        # a lid over what the terrain does not cover from above, against the sun's shadow pass
        for x0, x1, a, b, y in ((BACK - 0.2, rx0, p0 - 0.3, p1 + 0.3, 3.0), (rx0 - 0.3, rx1 + 1.8, rz0 - 0.3, rz1 + 0.3, 4.3), (cx0 - 0.3, cx1 + 0.3, cz0, cz1, 3.0)):
            self.level(t, x0, x1, a, b, y, WORN)
        self.barred_opening(t, iron)
        self.chains(iron)
        # -- what stops a body
        mass0, mass1 = z0, z1
        self.solid("Block_South", FRONT, BACK, foot, BLOCK_TOP, mass0, south)
        self.solid("Block_North", FRONT, BACK, foot, BLOCK_TOP, north, mass1)
        self.solid("Block_Over", FRONT, BACK, SPRING + ARCH_R, BLOCK_TOP, south, north)
        self.solid("Coping", FRONT, BACK + 0.25, BLOCK_TOP, COPING, z0, z1)
        for side in (-1, 1):
            for lo, hi, y in ((0.95, ARCH_R, SPRING + 0.85), (1.15, ARCH_R, SPRING + 0.5)):
                a = sorted((ARCH_Z + side * lo, ARCH_Z + side * hi))
                self.solid("Haunch", FRONT, BACK, y, SPRING + ARCH_R, a[0], a[1])
            a = sorted((ARCH_Z + side * ARCH_R, ARCH_Z + side * (ARCH_R + RING)))
            self.solid("Jamb", FRONT - RING_PROUD, FRONT, foot, SPRING + 1.0, a[0], a[1])
        self.solid("Gate", GATE_X - 0.05, GATE_X + 0.05, GATE_FOOT - 0.03, SPRING + ARCH_R, south, north)
        self.solid("Floor", THRESHOLD[0], BACK, -0.3, FLOOR, THRESHOLD[1], THRESHOLD[2])
        self.solid("Floor", BACK, rx0, -0.2, FLOOR, p0, p1)
        self.solid("Floor", rx0, rx1, -0.2, FLOOR, rz0, rz1)
        self.solid("Floor", cx0, cx1, -0.2, FLOOR, cz0, cz1)
        self.solid("Floor", sx0, sx1, -0.2, FLOOR, sz0, sz1)
        self.solid("Passage_South", BACK, rx0, -0.2, 3.3, p0 - 0.8, p0)
        self.solid("Passage_North", BACK, rx0, -0.2, 3.3, p1, p1 + 0.8)
        self.solid("Passage_Top", BACK, rx0, PASSAGE_TOP, 4.4, p0 - 0.8, p1 + 0.8)
        self.solid_wall("Room_West", EAST, rx0, rx0 - 0.5, rz0 - 0.5, rz1 + 0.5, -0.2, top + 0.3, ways[EAST])
        self.solid_wall("Room_East", WEST, rx1, rx1 + 0.5, rz0 - 0.5, rz1 + 0.5, -0.2, top + 0.3, ways[WEST])
        self.solid_wall("Room_South", NORTH, rz0, rz0 - 0.5, rx0, rx1, -0.2, top + 0.3)
        self.solid_wall("Room_North", SOUTH, rz1, rz1 + 0.5, rx0, rx1, -0.2, top + 0.3, ways[SOUTH])
        self.solid("Room_Top", rx0 - 0.5, rx1 + 0.5, top, top + 0.4, rz0 - 0.5, rz1 + 0.5)
        self.solid("Corridor_West", cx0 - 0.4, cx0, -0.2, 3.1, cz0, cz1)
        self.solid("Corridor_East", cx1, cx1 + 0.4, -0.2, 3.1, cz0, cz1)
        self.solid("Corridor_Top", cx0 - 0.4, cx1 + 0.4, PASSAGE_TOP, 3.2, cz0, cz1)
        self.solid("Shaft_West", sx0 - 0.4, sx0, -0.2, stop, sz0, sz1)
        self.solid("Shaft_East", sx1, sx1 + 0.4, -0.2, stop, sz0, sz1)
        self.solid("Shaft_North", sx0 - 0.4, sx1 + 0.4, -0.2, stop, sz1, sz1 + 0.4)
        self.solid_wall("Shaft_South", NORTH, sz0, sz0 - 0.4, sx0 - 0.4, sx1 + 0.4, -0.2, stop, way)
        self._piece["links"].append({"name": "Link_Portal", "start": [round(v, 3) for v in self.P(LINK[0], FLOOR, LINK[2])], "end": [round(v, 3) for v in self.P(LINK[1], FLOOR, LINK[2])], "width": LINK[3]})
        self.anchor("portal", FRONT, ARCH_Z, ARCH_R, SPRING, FLOOR, GATE_FOOT)
        self.anchor("threshold", *THRESHOLD, FLOOR)
        self.anchor("dungeon", *ROOM, FLOOR)
        self.anchor("guardStand", -4.6, 0.1, -38.1, 270.0)                      # x, y, z, the way he looks
        self.end_piece()
        self.restrict("Underkeep_Portal", FRONT, rx0, FLOOR - 0.1, 3.9, south, north)
        self.restrict("Underkeep_Room", rx0, rx1, FLOOR - 0.1, top, rz0, rz1)
        self.restrict("Underkeep_Ladder", sx0, sx1, FLOOR - 0.1, stop, cz0, sz1)

    def backing(self):
        """Behind the rocks over the block: dark, up to the ground's edge, so that no gap between two rocks shows the hole."""
        t, (x0, x1, z0, z1) = self.parts["Tower"], BACKING
        self.level(t, FRONT + 0.03, BACK + 0.2, BLOCK_Z[0] + 0.05, BLOCK_Z[1] - 0.05, COPING + 0.03, DARK)        # the slab under them: a gap reads as shade
        n = 7
        for k in range(n):
            a0, a1 = z0 + (z1 - z0) * k / n, z0 + (z1 - z0) * (k + 1) / n
            h0, h1 = (max(COPING, self.ground.at(x0 + 0.04, a) - 0.02) for a in (a0, a1))
            if max(h0, h1) - COPING < 0.05:
                continue
            self.quad(t, [(x0, COPING - 0.1, a0), (x0, COPING - 0.1, a1), (x0, h1, a1), (x0, h0, a0)], [(0.1, 0.1)] * 4, DARK, (x0 + 1.0, COPING, (a0 + a1) * 0.5))
            self.solid("Backing", x0, x1, COPING - 0.1, max(h0, h1), a0, a1)

    def raised_gate(self, mesh):
        """The iron gate, drawn up into its slot: flat square bars with spear points."""
        half = ARCH_R - 0.03
        n = 9
        for k in range(n):
            z = ARCH_Z - half + 0.05 + (2.0 * half - 0.1) * k / (n - 1)
            foot = GATE_FOOT + 0.22
            self.iron_box(mesh, GATE_X - 0.016, GATE_X + 0.016, foot, GATE_TOP, z - 0.026, z + 0.026)
            base, w = foot + 0.02, 0.05                                          # the point: a flat spear head
            tip, waist = (GATE_X, GATE_FOOT, z), foot - 0.09
            ring = [(GATE_X - 0.02, waist, z), (GATE_X, waist, z + w), (GATE_X + 0.02, waist, z), (GATE_X, waist, z - w)]
            top = [(GATE_X - 0.016, base, z), (GATE_X, base, z + 0.02), (GATE_X + 0.016, base, z), (GATE_X, base, z - 0.02)]
            for i in range(4):
                j = (i + 1) % 4
                uv = [(0.1, 0.19), (0.2, 0.19), (0.2, 0.21), (0.1, 0.21)]
                self.quad(mesh, [ring[i], ring[j], tip], uv[:3], IRON, (GATE_X, waist, z))
                self.quad(mesh, [ring[i], ring[j], top[j], top[i]], uv, IRON, (GATE_X, waist, z))
        for y in (GATE_FOOT + 0.34, GATE_FOOT + 0.82, GATE_FOOT + 1.4, GATE_FOOT + 2.0, GATE_TOP - 0.08):
            self.iron_box(mesh, GATE_X - 0.028, GATE_X - 0.012, y - 0.03, y + 0.03, ARCH_Z - half, ARCH_Z + half)
            self.iron_box(mesh, GATE_X + 0.012, GATE_X + 0.028, y - 0.03, y + 0.03, ARCH_Z - half, ARCH_Z + half)

    def barred_opening(self, t, iron):
        """The room's other way on: bars let into the stone, black behind them."""
        x, back = ROOM[1], ROOM[1] + 1.6
        (z0, z1), y1 = BARS_Z, BARS_TOP
        self.panel(t, WEST, back, z0 - 0.4, z1 + 0.4, 0.0, y1 + 0.4, DARK)
        for d, at in ((NORTH, z0 - 0.35), (SOUTH, z1 + 0.35)):
            self.panel(t, d, at, x + 0.5, back, 0.0, y1 + 0.4, DARK)
        self.level(t, x + 0.5, back, z0 - 0.4, z1 + 0.4, y1 + 0.35, DARK, up=False)
        self.level(t, x, back, z0 - 0.4, z1 + 0.4, FLOOR - 0.02, DARK)
        n = 9
        for k in range(n):
            z = z0 + (z1 - z0) * (k + 0.5) / n
            self.iron_box(iron, x + 0.232, x + 0.268, FLOOR - 0.03, y1 + 0.03, z - 0.018, z + 0.018)
        for y in (0.75, 1.5, 2.25):
            self.iron_box(iron, x + 0.215, x + 0.285, y - 0.025, y + 0.025, z0 - 0.03, z1 + 0.03)
        self.solid("Bars", x + 0.2, x + 0.3, FLOOR, y1, z0, z1)

    def chains(self, iron):
        """Two short chains on the north wall over the bench."""
        z = ROOM[3] - 0.05
        for x in (4.85, 5.95):
            self.iron_box(iron, x - 0.05, x + 0.05, 1.98, 2.08, z - 0.03, z + 0.05)
            for k in range(9):
                y = 1.94 - k * 0.075
                wide = k % 2 == 0
                self.iron_box(iron, x - (0.022 if wide else 0.006), x + (0.022 if wide else 0.006), y - 0.045, y + 0.045, z - 0.045 - (0.006 if wide else 0.022), z - 0.045 + (0.006 if wide else 0.022))
            iron.ring(self.P(x, 1.19, z - 0.06), 0.055, 0.012, IRON, segs=10, sides=4)

    # ---- the furniture: each its own piece, its origin on the floor it stands on --------------------
    def on_floor(self, name, x, z, y):
        self.piece(name, x, z, y)
        return self.parts["Furniture"], Frame(x, z, NORTH)

    def legged(self, m, fr, a, c, top, thick, leg, inset=0.08, boards=3, mat=WOOD):
        """A plank top on four legs, `a` × `c` half sizes; y from the piece's own floor."""
        y = self.o_y
        for k in range(boards):
            c0, c1 = -c + 2.0 * c * k / boards, -c + 2.0 * c * (k + 1) / boards
            self.timber(m, fr, -a + self.rng.uniform(0.0, 0.015), a - self.rng.uniform(0.0, 0.015), y + top - thick, y + top - self.rng.uniform(0.0, 0.004), c0 + 0.003, c1 - 0.003, 0, mat)
        for sa in (-1, 1):
            for sc in (-1, 1):
                la, lc = sa * (a - inset - leg), sc * (c - 0.04 - leg)
                self.timber(m, fr, la - leg, la + leg, y, y + top - thick, lc - leg, lc + leg, 1, FRAME)
            la = sa * (a - inset - leg)
            self.timber(m, fr, la - 0.02, la + 0.02, y + top - thick - 0.1, y + top - thick, -c + 0.05, c - 0.05, 2, FRAME)

    def stool(self, m, x, z):
        fr, y = Frame(x, z, (0.35, 1.0)), self.o_y
        self.log(m, (x, y + 0.4, z), (x, y + 0.45, z), 0.17, WOOD, sides=9)
        for k in range(3):
            g = 2.0 * math.pi * k / 3 + 0.4
            self.log(m, (x + 0.15 * math.cos(g), y, z + 0.15 * math.sin(g)), (x + 0.09 * math.cos(g), y + 0.41, z + 0.09 * math.sin(g)), 0.022, FRAME, sides=5)
        self.collider("Stool", fr, -0.15, 0.15, y, y + 0.45, -0.15, 0.15)

    def table(self, name, x, z, y, along_x, stools, lantern=None, half=(0.65, 0.36), all_hours=False):
        m, fr = self.on_floor(name, x, z, y)
        fr = Frame(x, z, NORTH if along_x else EAST)
        self.legged(m, fr, half[0], half[1], 0.76, 0.045, 0.035)
        self.collider("Table", fr, -half[0], half[0], y, y + 0.76, -half[1], half[1])
        for sx, sz in stools:
            self.stool(m, sx, sz)
        a, c = (half[0] - 0.4, 0.05)
        wx, wz = fr.w(-a, c)
        self.log(m, (wx, y + 0.76, wz), (wx, y + 0.8, wz), 0.075, FRAME, sides=8)            # a bowl and a mug
        wx, wz = fr.w(-a + 0.22, -0.12)
        self.log(m, (wx, y + 0.76, wz), (wx, y + 0.87, wz), 0.04, FRAME, sides=7)
        if lantern:
            wx, wz = fr.w(half[0] - 0.22, 0.0)
            self.lantern(lantern, wx, y + 0.76 + 0.275, wz, (0.0, 1.0), all_hours)
        self.end_piece()

    def bench(self, name, x, z, y, along_x, half=0.65, rough=False):
        m, _ = self.on_floor(name, x, z, y)
        fr = Frame(x, z, NORTH if along_x else EAST)
        self.legged(m, fr, half, 0.15, 0.45, 0.05, 0.03, inset=0.1, boards=1 if not rough else 2)
        self.collider("Bench", fr, -half, half, y, y + 0.45, -0.15, 0.15)
        self.end_piece()

    def chest(self, name, x, z, y, facing, half=(0.5, 0.27), height=0.5):
        """An iron-bound chest, its front along `facing`."""
        m, _ = self.on_floor(name, x, z, y)
        iron, fr = self.parts["Iron"], Frame(x, z, facing)
        a, c = half
        for k in range(3):
            y0, y1 = y + 0.03 + (height - 0.13) * k / 3, y + 0.03 + (height - 0.13) * (k + 1) / 3
            self.timber(m, fr, -a, a, y0 + 0.003, y1 - 0.003, -c, c, 0, WOOD)
        self.timber(m, fr, -a - 0.02, a + 0.02, y + height - 0.09, y + height - 0.03, -c - 0.02, c + 0.02, 0, WOOD)
        self.timber(m, fr, -a, a, y + height - 0.03, y + height, -c + 0.07, c - 0.07, 0, WOOD)
        for s in (-a + 0.1, a - 0.1):
            wx, wz = fr.w(s, 0.0)
            iron.framed(self.P(wx, y + height * 0.5, wz), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az), (0.025, height * 0.5 - 0.02, c + 0.028), 0, IRON, mode="iron")
        wx, wz = fr.w(0.0, c + 0.01)
        iron.framed(self.P(wx, y + height - 0.13, wz), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az), (0.05, 0.06, 0.02), 0, IRON, mode="iron")
        self.collider("Chest", fr, -a, a, y, y + height, -c, c)
        self.end_piece()

    def pallet(self, name, x, z, y, along_x):
        """A straw sack on boards with a folded blanket."""
        m, _ = self.on_floor(name, x, z, y)
        cloth, fr = self.parts["Cloth"], Frame(x, z, NORTH if along_x else EAST)
        for c in (-0.24, 0.0, 0.24):
            self.timber(m, fr, -0.93, 0.93, y, y + 0.06, c - 0.115, c + 0.115, 0, FRAME)
        def soft(a0, a1, c0, c1, y0, y1, mat, rise):
            n, k = 7, 5
            grid = []
            for i in range(n + 1):
                row = []
                for j in range(k + 1):
                    u, v = i / n, j / k
                    edge = min(1.0, 4.0 * min(u, 1.0 - u, v, 1.0 - v) + 0.0)
                    wx, wz = fr.w(a0 + (a1 - a0) * u, c0 + (c1 - c0) * v)
                    row.append(self.P(wx, y0 + (y1 - y0) * (0.0 if edge <= 0 else 0.75 + 0.25 * edge) + (self.rng.uniform(-rise, rise) if edge > 0 else 0.0), wz))
                grid.append(row)
            cloth.sheet(grid, mat, tile=1.5)
        soft(-0.92, 0.92, -0.36, 0.36, y + 0.05, y + 0.2, SACK, 0.012)
        soft(-0.05, 0.9, -0.39, 0.39, y + 0.09, y + 0.235, TARP, 0.01)
        self.collider("Pallet", fr, -0.93, 0.93, y, y + 0.2, -0.36, 0.36)
        self.end_piece()

    def rack(self, name, x, z, y, facing):
        """A pole rack against a wall with three spears and two leaning shields' worth of room left bare."""
        m, _ = self.on_floor(name, x, z, y)
        iron, fr = self.parts["Iron"], Frame(x, z, facing)
        for a in (-0.62, 0.62):
            self.timber(m, fr, a - 0.04, a + 0.04, y, y + 1.25, -0.06, 0.02, 1, FRAME)
            self.timber(m, fr, a - 0.04, a + 0.04, y, y + 0.06, -0.1, 0.3, 2, FRAME)
        for h, c in ((1.12, 0.05), (0.14, 0.2)):
            self.timber(m, fr, -0.7, 0.7, y + h - 0.035, y + h + 0.035, c - 0.045, c + 0.015, 0, FRAME)
        for a, lean in ((-0.42, 0.03), (-0.08, -0.04), (0.3, 0.02)):
            p, q = fr.w(a, 0.27), fr.w(a + lean, 0.03)
            self.log(m, (p[0], y + 0.02, p[1]), (q[0], y + 2.02, q[1]), 0.016, WOOD, sides=6)
            r = fr.w(a + lean * 1.1, 0.0)
            iron.beam(self.P(q[0], y + 2.0, q[1]), self.P(r[0], y + 2.26, r[1]), 0.035, 0.01, IRON)
        self.collider("Rack", fr, -0.7, 0.7, y, y + 1.3, -0.1, 0.3)
        self.end_piece()

    def cask(self, m, x, z, radius=0.29, height=0.82, name="Cask"):
        y = self.o_y
        for a, b, r in ((0.0, 0.24, 0.92), (0.24, 0.58, 1.0), (0.58, 0.8, 0.93)):
            self.log(m, (x, y + a * height / 0.8, z), (x, y + b * height / 0.8, z), radius * r, FRAME, sides=12)
        for h in (0.12, 0.3, 0.52, 0.7):
            self.log(m, (x, y + (h - 0.018) * height / 0.8, z), (x, y + (h + 0.018) * height / 0.8, z), radius * (1.03 if 0.2 < h < 0.6 else 0.99), TAR, sides=12)
        self.solid(name, x - radius * 0.85, x + radius * 0.85, y, y + height, z - radius * 0.85, z + radius * 0.85)

    def wall_lantern(self, name, x, z, y, out, reach=0.24, floor=None, all_hours=True):
        """A kit lantern on an iron hook out of a wall at (x, z), its middle at y; the piece's origin is on the floor under the hook."""
        self.piece(name, x, z, y if floor is None else floor)
        iron, fr = self.parts["Iron"], Frame(x, z, out)
        def bar(a, c0, c1, y0, y1, w=0.012):
            wx, wz = fr.w(a, (c0 + c1) * 0.5)
            iron.framed(self.P(wx, (y0 + y1) * 0.5, wz), self.V(fr.rx), (0.0, 1.0, 0.0), self.V(fr.az), (w, (y1 - y0) * 0.5, abs(c1 - c0) * 0.5), 0, IRON, mode="iron")
        bar(0.0, -0.01, 0.02, y + 0.16, y + 0.4, 0.035)
        bar(0.0, 0.0, reach + 0.03, y + 0.3, y + 0.326)
        p, q = fr.w(0.0, 0.02), fr.w(0.0, reach * 0.7)
        self.log(iron, (p[0], y + 0.18, p[1]), (q[0], y + 0.3, q[1]), 0.01, IRON, sides=4)
        bar(0.0, reach - 0.008, reach + 0.008, y + 0.25, y + 0.3, 0.008)
        wx, wz = fr.w(0.0, reach)
        self.lantern("Lantern_" + name.split("_", 1)[1], wx, y, wz, out, all_hours)
        self.collider("Lantern_Body", fr, -0.1, 0.1, y - 0.27, y + 0.33, 0.0, reach + 0.1)
        self.end_piece()

    def furniture(self):
        # the watch room
        self.table("Keep_WatchTable", -1.72, -32.75, WATCH, False, ((-1.1, -32.55),), "Lantern_Watch")
        self.bench("Keep_WatchBench", 1.5, -28.3, WATCH, True)
        self.chest("Keep_WatchChest", 3.42, -29.35, WATCH, WEST)
        # the upper room
        self.pallet("Keep_BeddingA", 1.15, -28.5, UPPER, True)
        self.pallet("Keep_BeddingB", -1.7, -32.3, UPPER, False)
        self.chest("Keep_UpperChestA", 3.45, -29.6, UPPER, WEST, half=(0.42, 0.25), height=0.44)
        self.chest("Keep_UpperChestB", 0.3, -33.62, UPPER, NORTH, half=(0.45, 0.26), height=0.46)
        # the guardroom
        self.table("Keep_GuardTable", 2.45, -33.35, GUARDROOM, True, ((2.1, -32.72), (3.35, -33.2)), "Lantern_Guardroom", all_hours=True)
        self.rack("Keep_ArmsRack", -2.08, -32.3, GUARDROOM, EAST)
        # the store
        m, _ = self.on_floor("Keep_StoreCasks", -1.6, -28.65, STORE)
        for cx, cz, r, hh in ((-1.8, -28.4, 0.29, 0.82), (-1.17, -28.42, 0.27, 0.76), (-1.83, -29.05, 0.25, 0.7)):
            self.cask(m, cx, cz, r, hh)
        self.end_piece()
        m, _ = self.on_floor("Keep_StoreCrates", 3.2, -33.4, STORE)
        for cx, cz, half, y0, turn in ((3.3, -33.5, 0.34, 0.0, (0.1, 1.0)), (2.55, -33.55, 0.3, 0.0, (-0.15, 1.0)), (3.25, -33.48, 0.27, 0.68, (0.35, 1.0))):
            fr = Frame(cx, cz, turn)
            y = STORE + y0
            for k in range(3):
                self.timber(m, fr, -half, half, y + 2 * half * k / 3 + 0.003, y + 2 * half * (k + 1) / 3 - 0.003, -half, half, 0, WOOD)
            for a in (-half + 0.05, half - 0.05):
                self.timber(m, fr, a - 0.045, a + 0.045, y, y + 2 * half, -half - 0.02, half + 0.02, 1, FRAME)
            self.collider("Crate", fr, -half, half, y, y + 2 * half, -half, half)
        self.end_piece()
        self.wall_lantern("Keep_StoreLantern", 0.7, IZ1 - 0.02, STORE + 1.95, SOUTH, floor=STORE)
        # the undercroft
        m, _ = self.on_floor("Keep_UndercroftCask", 3.25, -33.35, UNDERCROFT)
        self.cask(m, 3.25, -33.35, 0.31, 0.88)
        self.end_piece()
        self.wall_lantern("Keep_UndercroftLantern", 0.7, IZ1 - 0.07, UNDERCROFT + 1.95, SOUTH, floor=UNDERCROFT)
        # the roof
        self.bench("Keep_RoofBench", 3.55, -31.6, ROOF, False, half=0.7, rough=True)
        # the dungeon
        self.bench("Underkeep_Bench", 5.4, ROOM[3] - 0.3, FLOOR, True, half=0.85, rough=True)
        self.wall_lantern("Underkeep_Lantern", ROOM[1] - 0.03, -42.1, FLOOR + 1.95, WEST, floor=FLOOR)
        m, _ = self.on_floor("Underkeep_Bucket", 7.55, -42.95, FLOOR)
        y = FLOOR
        for a, b, r in ((0.0, 0.16, 0.135), (0.16, 0.32, 0.155)):
            self.log(m, (7.55, y + a, -42.95), (7.55, y + b, -42.95), r, FRAME, sides=11)
        for hh, r in ((0.07, 0.142), (0.26, 0.162)):
            self.log(m, (7.55, y + hh - 0.012, -42.95), (7.55, y + hh + 0.012, -42.95), r, TAR, sides=11)
        self.log(m, (7.55, y + 0.3, -42.95), (7.55, y + 0.324, -42.95), 0.135, TAR, sides=11)
        self.solid("Bucket", 7.42, 7.68, y, y + 0.32, -43.08, -42.82)
        self.end_piece()
        # the portal
        self.wall_lantern("Underkeep_PortalLantern", FRONT, -37.62, 2.5, WEST, reach=0.27, floor=0.1, all_hours=False)
