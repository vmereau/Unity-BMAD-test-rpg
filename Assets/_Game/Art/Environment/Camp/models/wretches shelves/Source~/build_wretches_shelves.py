"""Area 1 Wretches' Corner, "the Shelves": a plank deck on posts against the bank (two arms), four rooms on it set
into the rock, three alcoves hacked into the bank under the west arm, a perch above its west end, a log stair and a
plank ramp, the straw heap under the rail's gap, the burrow dug into the north bank, four hovels in the yard, a
lean-to, the fire and its seats, a lamp post, a barrel and sacks, piece by piece. The rooms, the alcoves and the
burrow reach into the bank through terrain holes: the rock the holes take away is rebuilt here, fitted to the
terrain's own heights along each hole's rim (`Bank_West`, and the `Bank` part of `Burrow`). Beds are the game's
floor bed, placed by the builder (WretchesShelvesBuilder.Place): none is modelled here.

Run in Blender (5.x):  blender -b -P build_wretches_shelves.py
or from a session:      ns = runpy.run_path(r"...\\build_wretches_shelves.py", run_name="wretches_lib"); ns["main"]()

Reads   wretches_shelves_ground.json (Tools/World/Capture Wretches Shelves Ground: the holes, the terrain cells they
        open, the terrain's heights at the corners of the window that holds them, and the rock layer's tile size).
        The holes are WretchesShelvesBuilder's: this script is laid out for those cells and refuses any others.
Writes  ../WretchesShelves.fbx, ../WretchesShelves.json (pieces with their walk boxes, colliders, Not Walkable
        volumes, lights, goods and doorways; the holes; the bank heights the model was fitted to) and
        WretchesShelves.blend (the built objects only: this script is the source).

The mesh helpers, materials and export are the warehouse's, the piece helpers the east court's: both scripts are
loaded as libraries (Camp/CLAUDE.md -> One wood, by construction). In Unity the wood slots are remapped to the hut
shell's materials and a few parts take a material of their own by name (WretchesShelvesBuilder.PartMaterials).

Frame: the root stands unturned at CENTRE on the yard's flat ground; x east, z north, y up from the ground. Every
piece is modelled round its own origin and placed by its WORLD x, z, yaw and height above the yard. Places along
the diagonal bank are given as s (metres from F0 along D) and off (metres out from the bank's foot along N), as in
WRETCHES_SHELVES_CONCEPTS.md -> Build brief.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_EAST = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "east court", "Source~", "build_east_court.py"),
                       run_name="east_court_lib")
_LIB = _EAST["_LIB"]
Mesh, norm, cross, materials, export, to_blender = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender"))
WOOD, FRAME, PALE, ROPE, TAR, TARP, EARTH, RUBBLE = (_LIB[n] for n in ("WOOD", "FRAME", "PALE", "ROPE", "TAR", "TARP", "EARTH", "RUBBLE"))
Court, _Meshes = _EAST["Court"], _EAST["_Meshes"]
CLOTH = TARP                          # every cloth part takes its own material in Unity, by part name
FLOOR_BED = "Bed_FloorPallet"         # not a kit prop: the builder places the bed prefab of that name

# --- Build brief (world x, z) ---------------------------------------------------------------------
CENTRE = (-22.0, 44.0)               # the root
GROUND_WORLD_Y = 0.6                 # the yard is flat
F0 = (-31.0, 41.5)                   # the diagonal bank's foot, its west end
D = (0.731, 0.682)                   # along the bank, north-east
N = (0.682, -0.731)                  # out of the bank, into the yard
YAW_ALONG, YAW_OUT = 47.0, 137.0     # a piece's +z along D, or along N
DECK = 2.2                           # the west arm's top above the yard (world y 2.8)
DECK_NORTH = 2.17                    # the north arm laps under it
WEST_S = (0.5, 10.3)                 # the west arm along the bank ...
WEST_OFF = (-0.6, 3.2)               # ... and across it: 1.5 m stays to walk before the rooms' fronts
WEST_INNER = 0.0                     # from WEST_SPLIT on the planks stop here: the rock stands behind
WEST_SPLIT = 3.0                     # s
NORTH_X = (-23.5, -15.0)
NORTH_Z = (47.4, 50.6)
POST_OFF = 3.05                      # the west arm's outer posts
INNER_OFF = 0.78                     # its inner posts stand before the ribs of rock between the alcoves
WEST_POSTS = (0.7, 2.65, 4.78, 6.6, 8.5, 10.1)   # s
CORNER = (-21.1, 46.1)    # the corner strip of the north arm: its east edge (x) and south edge (z)
NORTH_POSTS = (-23.0, -20.65, -18.07, -15.5)     # world x, on z 47.55: the burrow's mouth opens between the second and the last
HEAP_GAP = (7.9, 9.1)                # s: the rail is open over the straw heap
# The rooms on the shelf: a built front on the deck, the back of the room in the rock (a terrain hole).
ROOM_FRONT = 2.25                    # the front wall's height: a 2.1 m doorway under its plate
WEST_ROOMS = (5.25, 7.35)            # s of the two on the west arm: they share a side wall
WEST_ROOM = (2.1, 1.65, -0.7, 0.3)   # width, then off of the front wall, of the room's back, of the rock's face at deck level
NORTH_ROOMS = (-18.95, -16.05)       # world x of the two on the north arm
NORTH_ROOM = (2.5, 49.3, 51.6, 50.5) # width, then world z of the front wall, of the room's back, of the rock's face
ROOM_TOP = (4.6, 4.1)                # the rock ceiling of a room above the yard: west, north
# The alcoves under the west arm: s of each mouth's two sides (the second one's are corners of the hole's rim).
ALCOVES = ((3.0, 4.55), (5.01, 6.39), (6.8, 8.3))
ALCOVE_BACK = -0.8                   # off
ALCOVE_HEAD = 1.9
FOOT_OFF = 0.55                      # where the rebuilt west face meets the yard
HUT = (2.6, 2.9, 2.35, 1.95)         # a ground hovel: width, depth, front height, back height
# x, z, yaw (the front faces +z) and the ground there above the yard: the first stands down in the hollow south-east
# of the yard, where the ground is level again; the slope between is too steep for a floor.
GROUND_HOVELS = ((-12.0, 31.1, 20.0, -0.55), (-16.4, 35.9, 30.0, 0.76), (-20.0, 34.5, 15.0, 0.76), (-23.6, 35.6, 20.0, 0.76))   # the last three on their spoil heaps (camp-relief.json)
PERCH = (0.5, 1.0)                   # s, off of its middle
PERCH_TOP = 3.8                      # world y 4.4: nothing walkable stands above 4.6
PERCH_HALF = 1.3                     # 2.6 m square: a smaller one leaves no room for an agent between rail and seat
PERCH_STAIR = (-1.0, 0.3, 1.9)       # the stair down to the west arm: from x, to x (the perch's frame; 1.3 m wide, or the bake leaves no way up), plan run: it lands before the first room
STAIR_S, STAIR_RUN, STAIR_W = 2.0, 2.8, 1.5      # the log stair off the west arm's edge
RAMP = (-17.5, 47.4, 4.4, 1.2)       # the plank ramp: top x, z, plan run to the south, width
HEAP = (8.5, 4.2)                    # s, off
BURROW_HEAD = 2.05                   # the room's ceiling above its floor
BURROW_HALF = 2.3                    # half its width inside
BURROW_BACK = 1.75                   # its back, from the mouth's sill
BARREL = (-20.9, 48.9)
SACKS = (-15.25, 48.7)
LEAN_TO = (-8.8, 42.3)
FIRE = (-8.5, 36.5)
SEATS = ((-9.4, 37.9), (-10.3, 36.1))
LAMP = (10.2, 3.35)                  # s, off: a pole from the ground at the west arm's outer corner
# What the place command moves and removes lives in WretchesShelvesBuilder (scene names).

# The terrain cells of the holes (hole map x, z), as WretchesShelvesBuilder.Holes opens them. The rebuilt rock is laid
# out corner by corner for these: another set is refused.
WEST_CELLS = ((482, 556), (483, 556), (483, 557), (484, 557), (484, 558), (485, 558), (485, 559), (486, 559), (486, 560))
NORTH_CELLS = tuple((i, j) for j in (563, 564) for i in range(491, 497))
WEST_CREST = ((482, 557), (483, 557), (484, 558), (485, 559), (486, 560), (487, 561))   # the rim the west face ends on, corner by corner
WEST_ENDS = (((482, 556), (482, 557)), ((487, 560), (487, 561)))                       # the two rim edges it ends against, foot then top
NORTH_ENDS = (((491, 563), (491, 564)), ((497, 564), (497, 565)))
NORTH_RIM = 565                      # the row of corners behind the north hole

NOT_WALKABLE = ("Roof", "Bark", "Yard", "Rail", "Straw", "Bank", "Furniture")
IGNORED = ("Sacks", "Blankets", "Marks", "Rushes", "Hang")


def P(s, off):
    """World x, z of a place along the diagonal bank."""
    return (F0[0] + D[0] * s + N[0] * off, F0[1] + D[1] * s + N[1] * off)


def SO(wx, wz):
    """s, off of a world point."""
    dx, dz = wx - F0[0], wz - F0[1]
    return dx * D[0] + dz * D[1], dx * N[0] + dz * N[1]


def lerp(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(len(a)))


def along(points, a):
    """The point of a polyline whose first coordinate is `a` (its points sorted by that coordinate)."""
    for p, q in zip(points, points[1:]):
        if a <= q[0] or q is points[-1]:
            return lerp(p, q, min(1.0, max(0.0, (a - p[0]) / (q[0] - p[0]))))
    return points[-1]


def stations(must, step=0.36):
    """The given places in order, with the gaps between them cut into steps."""
    must = sorted(must)
    out = [must[0]]
    for a, b in zip(must, must[1:]):
        if b - a < 1e-4:
            continue
        n = max(1, int(math.ceil((b - a) / step - 1e-6)))
        out.extend(a + (b - a) * i / n for i in range(1, n + 1))
    return out


class Capture:
    """The ground capture: the terrain's heights above the yard at the corners of the holes' window."""

    def __init__(self, ground):
        self.g = ground
        cells = sorted(tuple(c) for c in ground["cells"])
        if cells != sorted(WEST_CELLS + NORTH_CELLS):
            raise RuntimeError("wretches_shelves_ground.json holds other hole cells than this script is laid out for (WEST_CELLS, NORTH_CELLS)")
        self.cell, self.tile = ground["cell"], ground["tile"]

    def y(self, i, j):
        return self.g["heights"][j - self.g["row0"]][i - self.g["column0"]] - GROUND_WORLD_Y

    def xz(self, i, j):
        return (self.g["terrainX"] + i * self.cell, self.g["terrainZ"] + j * self.cell)


class Rock:
    """The rebuilt bank of a piece: rough faces on the rock material (the piece's `Bank` part, never walked on) and
    the flat rock floors of the rooms (`RockFloor`, baked as it is), with the yard's ground over the open cells (`Floor`). `world` gives the world x, z of a point of the
    piece's frame: flat faces are mapped as the terrain is, upright ones along their own run."""

    def __init__(self, parts, rng, capture, world):
        self.bank, self.floor, self.earth, self.rng, self.capture, self.world = parts["Bank"], parts["RockFloor"], parts["Floor"], rng, capture, world

    def uv(self, p, hint, tile):
        if abs(hint[1]) > 0.75 * math.sqrt(sum(c * c for c in hint)):
            wx, wz = self.world(p)
            return ((wx - self.capture.g["terrainX"]) / tile, (wz - self.capture.g["terrainZ"]) / tile)
        ln = math.hypot(hint[0], hint[2]) or 1.0
        tx, tz = hint[2] / ln, -hint[0] / ln
        return ((p[0] * tx + p[2] * tz) * 2.0 / tile, p[1] * 2.0 / tile)

    def face(self, mesh, ids, pts, hint, smooth, mat=RUBBLE, tile=None):
        """A face through `pts` (the piece's frame) that looks the way `hint` points."""
        blender = [to_blender(q) for q in pts]
        n, want = _LIB["_normal"](blender[0], blender[1], blender[2]), to_blender(hint)
        order = list(range(len(pts)))
        if n[0] * want[0] + n[1] * want[1] + n[2] * want[2] < 0:
            order.reverse()
        mesh.faces.append([ids[i] for i in order])
        mesh.uvs.append([self.uv(pts[i], hint, tile or self.capture.tile) for i in order])
        mesh.mats.append(mat)
        mesh.smooth.append(smooth)

    def poly(self, pts, hint, walk=False, mat=RUBBLE, tile=None):
        """A flat-shaded face with its own corners; one that closes to less than a triangle is left out."""
        kept = []
        for q in pts:
            if not kept or max(abs(q[i] - kept[-1][i]) for i in range(3)) > 1e-5:
                kept.append(q)
        if len(kept) > 1 and max(abs(kept[0][i] - kept[-1][i]) for i in range(3)) <= 1e-5:
            kept.pop()
        if len(kept) < 3:
            return
        mesh = (self.earth if mat == EARTH else self.floor) if walk else self.bank
        base = len(mesh.verts)
        mesh.verts.extend(to_blender(q) for q in kept)
        self.face(mesh, [base + i for i in range(len(kept))], kept, hint, False, mat, tile)

    def grid(self, nodes, keep, hint):
        """The quads of a grid of points nodes[k][r] that `keep` wants, sharing their corners (smooth)."""
        ids = {}

        def vert(k, r):
            if (k, r) not in ids:
                ids[(k, r)] = len(self.bank.verts)
                self.bank.verts.append(to_blender(nodes[k][r]))
            return ids[(k, r)]

        for k in range(len(nodes) - 1):
            for r in range(len(nodes[0]) - 1):
                if not keep(k, r):
                    continue
                quad = ((k, r), (k + 1, r), (k + 1, r + 1), (k, r + 1))
                self.face(self.bank, [vert(*q) for q in quad], [nodes[a][b] for a, b in quad], hint, True)

    def wall(self, places, levels, node, cavities, out, deep):
        """A face of rock over a grid (`places` along the bank, `levels` up it; `node(k, r)` gives each point),
        with cavities hacked into it: each a span along the bank ('a'), heights ('y', or 'top' as a function of
        the place) and a depth ('back'). A cavity leaves its quads out of the face and gets a back wall, sides, a
        ceiling and, above the ground, a floor. `out` points out of the bank; `deep(point, depth)` pushes a point
        into it."""
        cols, rows = len(places), len(levels)
        nodes = [[node(k, r) for r in range(rows)] for k in range(cols)]

        def owner(k, r):
            a, y = (places[k] + places[k + 1]) * 0.5, (levels[r] + levels[r + 1]) * 0.5
            for c in cavities:
                if c["a"][0] < a < c["a"][1] and c["y"][0] < y < (c["top"](a) if "top" in c else c["y"][1]):
                    return c
            return None

        own = {(k, r): owner(k, r) for k in range(cols - 1) for r in range(rows - 1)}
        self.grid(nodes, lambda k, r: own[(k, r)] is None, out)
        for c in cavities:
            back = {}

            def behind(k, r):
                if (k, r) not in back:
                    back[(k, r)] = deep(nodes[k][r], c["back"] + self.rng.uniform(-0.05, 0.05))
                return back[(k, r)]

            for (k, r), o in own.items():
                if o is not c:
                    continue
                quad = ((k, r), (k + 1, r), (k + 1, r + 1), (k, r + 1))
                self.poly([behind(*q) for q in quad], out)
                mid = [sum(nodes[a][b][i] for a, b in quad) * 0.25 for i in range(3)]
                for (dk, dr), (m, n) in (((-1, 0), (quad[0], quad[3])), ((1, 0), (quad[1], quad[2])), ((0, -1), (quad[0], quad[1])), ((0, 1), (quad[3], quad[2]))):
                    if r + dr < 0 or own.get((k + dk, r + dr)) is c:
                        continue   # under the ground, or more of the same cavity
                    p, q = nodes[m[0]][m[1]], nodes[n[0]][n[1]]
                    edge = [(p[i] + q[i]) * 0.5 for i in range(3)]
                    self.poly([p, q, behind(*n), behind(*m)], [mid[i] - edge[i] for i in range(3)], walk=dr == -1)
        return nodes

    def apron(self, cells, local, tile=3.0):
        """The yard's flat ground over the hole cells, on the earth material: the terrain is open there."""
        for i, j in cells:
            pts = [local(*self.capture.xz(a, b)) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            self.poly([(q[0], 0.0, q[1]) for q in pts], (0.0, 1.0, 0.0), walk=True, mat=EARTH, tile=tile)



class Shelves(Court):
    def __init__(self, ground, seed=47):
        super().__init__(seed)
        self.capture = Capture(ground)

    def piece(self, name, wx, wz, yaw=0.0, y=0.0):
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        self._piece = {"name": name, "position": [round(wx - CENTRE[0], 4), round(y, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                       "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [],
                       "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        return self.parts

    def walk(self, name, centre, size, euler=(0.0, 0.0, 0.0)):
        self._piece["walk"].append({"name": name, "centre": [round(c, 4) for c in centre], "size": [round(c, 4) for c in size],
                                    "euler": [round(c, 3) for c in euler]})

    # -- carpentry ---------------------------------------------------------------------------------
    def post(self, mesh, x, z, top, radius=0.09, foot=-0.3, name=None, block=0.08):
        """A round post with the bark half on, a rope lashing under its head."""
        mesh.log((x, foot, z), (x + self.rng.uniform(-0.03, 0.03), top, z + self.rng.uniform(-0.03, 0.03)), radius, FRAME, sides=8, rings=5, wobble=0.014)
        for k in range(2):
            mesh.box((x - radius - 0.012, top - 0.2 + k * 0.045, z - radius - 0.012), (x + radius + 0.012, top - 0.165 + k * 0.045, z + radius + 0.012), 0, ROPE)
        if name:
            self.collider(name, (x - radius, 0.0, z - radius), (x + radius, top, z + radius), block=block)

    def deck(self, x0, x1, z0, z1, top, along):
        """Uneven planks along `along` on round joists across, in the piece's frame."""
        deck, frame, rng = self.parts["Deck"], self.parts["Frame"], self.rng
        a0, a1, c0, c1 = (z0, z1, x0, x1) if along == "z" else (x0, x1, z0, z1)
        for r0, r1 in deck.rows(c0, c1, 0.15):
            for p0, p1 in deck.pieces(a0 - rng.uniform(0.0, 0.08), a1 + rng.uniform(0.0, 0.08), 2.2, 3.6):
                dy = rng.uniform(-0.01, 0.0)
                lo, hi = ((r0 + 0.004, top - 0.045 + dy, p0 + 0.004), (r1 - 0.004, top + dy, p1 - 0.004)) if along == "z" else \
                         ((p0 + 0.004, top - 0.045 + dy, r0 + 0.004), (p1 - 0.004, top + dy, r1 - 0.004))
                deck.box(lo, hi, 2 if along == "z" else 0, WOOD)
        n = max(2, int((a1 - a0) / 0.85) + 1)
        for i in range(n):
            a = a0 + 0.12 + i * (a1 - a0 - 0.24) / (n - 1)
            p, q = ((c0 - 0.05, top - 0.1, a), (c1 + 0.08, top - 0.1, a)) if along == "z" else ((a, top - 0.1, c0 - 0.05), (a, top - 0.1, c1 + 0.08))
            frame.log(p, q, 0.05, FRAME, sides=6, rings=4, wobble=0.008)

    def rail(self, name, a, b, top, post_foot):
        """A thin pole on thin posts between two points (x, z) of the piece's frame."""
        rail = self.parts["Rail"]
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        n = max(2, int(length / 1.3) + 2)
        for i in range(n):
            t = i / (n - 1)
            x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            rail.log((x, post_foot, z), (x + self.rng.uniform(-0.02, 0.02), top + 0.06, z), 0.028, FRAME, sides=5, rings=3, wobble=0.006)
        ext = 0.12 / max(length, 1e-3)
        rail.log((a[0] - (b[0] - a[0]) * ext, top, a[1] - (b[1] - a[1]) * ext), (b[0] + (b[0] - a[0]) * ext, top + 0.01, b[1] + (b[1] - a[1]) * ext),
                 0.03, FRAME, sides=6, rings=max(3, int(length / 0.8) + 2), wobble=0.012)
        self.collider(name, (min(a[0], b[0]) - 0.05, post_foot, min(a[1], b[1]) - 0.05), (max(a[0], b[0]) + 0.05, top + 0.05, max(a[1], b[1]) + 0.05))

    def hanging(self, part, a, b, top, foot, mat=CLOTH, cols=7, rows=8):
        """A cloth hanging between two points (x, z) from `top` to about `foot`: frayed and uneven at its lower edge."""
        rng = self.rng
        nx, nz = norm((-(b[1] - a[1]), 0.0, b[0] - a[0]))[0::2]
        grid = []
        for r in range(rows):
            t = r / (rows - 1)
            row = []
            for c in range(cols):
                u = c / (cols - 1)
                low = foot + 0.08 * math.sin(c * 1.9) + (0.12 if c in (2, 5) else 0.0)
                bulge = 0.05 * math.sin(c * 1.3 + r * 0.7) * t + rng.uniform(-0.006, 0.006)
                row.append((a[0] + (b[0] - a[0]) * u + nx * bulge, top - t * (top - low), a[1] + (b[1] - a[1]) * u + nz * bulge))
            grid.append(row)
        self.parts[part].sheet(grid, mat)

    def wattle(self, mesh, runs_x, a, b, line, top):
        """Withies woven between stakes, up to `top` (a height, or a function of the place along the wall)."""
        rng = self.rng
        height = top if callable(top) else (lambda _: top)
        n = max(2, int((b - a) / 0.34) + 1)
        for i in range(n):
            p = a + i * (b - a) / (n - 1)
            x, z = (p, line) if runs_x else (line, p)
            mesh.log((x, -0.15, z), (x, height(p) + rng.uniform(0.02, 0.12), z), 0.02, FRAME, sides=5, rings=2, wobble=0.0)
        low = min(height(a), height(b))
        y, k = 0.05, 0
        while y < low - 0.06:
            h = rng.uniform(0.03, 0.04)
            off = 0.014 if k % 2 else -0.014
            lo, hi = ((a - 0.04, y, line + off - 0.011), (b + 0.04, y + h, line + off + 0.011)) if runs_x else ((line + off - 0.011, y, a - 0.04), (line + off + 0.011, y + h, b + 0.04))
            mesh.box(lo, hi, 0 if runs_x else 2, FRAME)
            y += h + 0.006
            k += 1

    def slope_roof(self, w, hi, lo, over=0.22, boards=0.5, name="Roof"):
        """A single slope from the high edge `hi` (y, z) down to the low edge `lo`, `w` wide along x: pole rafters,
        a few rough boards, bark slabs over them, two lashed weight poles. Returns nothing; records its collider."""
        roof, bark, frame, rng = self.parts["Roof"], self.parts["Bark"], self.parts["Frame"], self.rng
        dy, dz = lo[0] - hi[0], lo[1] - hi[1]
        run = math.hypot(dy, dz)
        down = (0.0, dy / run, dz / run)
        normal = (0.0, abs(dz) / run, -dy * (1.0 if dz > 0 else -1.0) / run)
        ridge = (1.0, 0.0, 0.0)
        slope = run + over * 2.0
        start = [0.0, hi[0] - down[1] * over + 0.05, hi[1] - down[2] * over]
        length = w + 0.3
        for x in (-w * 0.5 + 0.06, 0.0, w * 0.5 - 0.06):   # pole rafters
            a = [x, start[1] - 0.03, start[2]]
            frame.log(a, [a[k] + down[k] * (slope - 0.05) for k in range(3)], 0.035, FRAME, sides=6, rings=3, wobble=0.006)
        for xa, xb in roof.rows(-length * 0.5, length * 0.5, 0.16):
            if rng.random() > boards:
                continue
            ln = slope + rng.uniform(-0.14, 0.04)
            o = [(xa + xb) * 0.5, start[1] + down[1] * ln * 0.5 + normal[1] * 0.02, start[2] + down[2] * ln * 0.5 + normal[2] * 0.02]
            roof.framed(o, down, normal, ridge, (ln * 0.5, 0.012, (xb - xa) * 0.5 - 0.003), 0, WOOD)
        self.bark(bark, start, down, normal, ridge, slope, length, 0.045)
        for t in (0.28, 0.76):
            c = [start[k] + down[k] * slope * t + normal[k] * 0.11 for k in range(3)]
            roof.log((-length * 0.5 - 0.12, c[1], c[2]), (length * 0.5 + 0.12, c[1] + 0.01, c[2]), 0.035, FRAME, sides=6, rings=4, wobble=0.012)
            for x in (-length * 0.5 + 0.05, length * 0.5 - 0.05):
                roof.framed((x, c[1] - normal[1] * 0.03, c[2] - normal[2] * 0.03), ridge, normal, down, (0.03, 0.055, 0.055), 0, ROPE)
        mid = [start[k] + down[k] * slope * 0.5 for k in range(3)]
        pitch = math.degrees(math.atan2(-dy, abs(dz))) * (1.0 if dz > 0 else -1.0)
        self.collider(name, (-length * 0.5, mid[1] - 0.06, mid[2] - slope * 0.5), (length * 0.5, mid[1] + 0.08, mid[2] + slope * 0.5), (pitch, 0.0, 0.0))

    def front_wall(self, line, hw, height, door, style, foot=-0.08):
        """A front of upright boards along x at z = `line`, with a 1 m by 2.1 m doorway (`door`: its middle), a
        low wattle panel under the boards of its wider side, a plate over it and a rag pinned to the boards."""
        walls, frame, rng = self.parts["Walls"], self.parts["Frame"], self.rng
        d0, d1 = door - 0.5, door + 0.5
        for x in (d0 - 0.045, d1 + 0.045):   # door posts and the lintel pole
            frame.log((x, -0.15, line), (x, height, line), 0.04, FRAME, sides=6, rings=3, wobble=0.006)
        frame.log((d0 - 0.2, 2.16, line), (d1 + 0.2, 2.17, line), 0.04, FRAME, sides=6, rings=3, wobble=0.006)
        frame.log((-hw - 0.12, height + 0.04, line), (hw + 0.12, height + 0.05, line), 0.045, FRAME, sides=6, rings=4, wobble=0.008)
        for i, (a, b) in enumerate(((-hw + 0.06, d0 - 0.09), (d1 + 0.09, hw - 0.06))):
            if b - a < 0.1:
                continue
            if b - a > 0.6:
                self.wattle(walls, True, a + 0.05, b - 0.05, line, 0.95)
                frame.box((a, 0.97, line - 0.03), (b, 1.03, line + 0.03), 0, FRAME)
                self.plank_wall(walls, True, a, b, line, height - 0.03, foot=1.02, ragged=0.08)
                x = a + (b - a) * (0.3 if style % 2 else 0.55)
                self.hanging("Blankets", (x, line + 0.035), (x + 0.42, line + 0.035), 1.9, 1.3, cols=4, rows=5)   # a rag of grey wool pinned to the boards
            else:
                self.plank_wall(walls, True, a, b, line, height - 0.03, foot=foot, ragged=0.08)
            self.collider("Front_%s" % "AB"[i], (a - 0.06, 0.0, line - 0.06), (b + 0.06, height, line + 0.06))
        self.collider("Lintel", (d0 - 0.09, 2.12, line - 0.05), (d1 + 0.09, height, line + 0.05))
        self._piece["door"] = [round(door, 3), 0.0, round(line, 3)]

    def shelf_room(self, width, depth, rock, rise, door, bed, sack, style):
        """A room on the shelf, in its piece's frame (the front wall on z = 0, the doorway facing +z, the floor the
        deck's): a front of boards and wattle, side walls of boards that run into the rock `rock` metres behind
        it, and a roof of bark on poles that climbs (`rise` > 0) or falls into the rock. The back of the room, to
        `depth`, is the cavity the bank's piece leaves. `bed`: x, z and turn of the floor bed; `sack`: x, z of a sack."""
        walls, frame, rng = self.parts["Walls"], self.parts["Frame"], self.rng
        hw, h = width * 0.5, ROOM_FRONT
        end = -(rock + 0.2)

        def under(z):   # the roof's underside
            return h + 0.06 + rise * (-z / rock)

        self.front_wall(0.0, hw, h, door, style)
        for sx in (-1, 1):
            x = sx * (hw - 0.05)
            frame.log((x, -0.15, 0.0), (x + rng.uniform(-0.02, 0.02), h + 0.03, 0.0), 0.05, FRAME, sides=6, rings=3, wobble=0.008)
            frame.log((x, -0.15, end + 0.08), (x, under(end) - 0.02, end + 0.08), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
            frame.log((x, under(-0.05) - 0.03, 0.1), (x, under(end) - 0.03, end), 0.04, FRAME, sides=6, rings=4, wobble=0.008)   # the wall's plate, under the roof
            self.plank_wall(walls, False, end, -0.07, x, lambda z: under(z) - 0.08, ragged=0.06)
            self.collider("Wall_%s" % ("W" if sx < 0 else "E"), (x - 0.05, 0.0, end), (x + 0.05, h, 0.0))
        hi, lo = ((under(end) + 0.04, end - 0.1), (under(0.0) + 0.04, 0.0)) if rise > 0 else ((under(0.0) + 0.04, 0.0), (under(end) + 0.04, end - 0.1))
        self.slope_roof(width, hi, lo, boards=0.45 if style % 2 else 0.7)
        self.put(FLOOR_BED, (bed[0], 0.0, bed[1]), bed[2])
        self.put("Clutter_Straw", (door * 0.5, 0.0, -0.9), round(rng.uniform(0.0, 360.0), 1), 0.45)
        self.sack(sack[0], sack[1], 0.36)

    def hut(self, style):
        """A ground hovel a person stands in, in its piece's frame (front +z): corner stakes, walls of upright
        boards (wattle under them on one side), a doorway, a lean-to roof of bark slabs on poles, a floor bed
        across its back. Its floor is the yard."""
        w, dep, front, back = HUT
        walls, frame, rng = self.parts["Walls"], self.parts["Frame"], self.rng
        hw, hd = w * 0.5, dep * 0.5

        def top(z):
            return back + (front - back) * (z + hd) / dep

        for sx in (-1, 1):
            for z in (-hd + 0.05, hd - 0.05):
                frame.log((sx * (hw - 0.05), -0.25, z), (sx * (hw - 0.05) + rng.uniform(-0.03, 0.03), top(z) + 0.03, z), 0.05, FRAME, sides=6, rings=3, wobble=0.008)
        frame.log((-hw - 0.1, back + 0.04, -hd + 0.05), (hw + 0.1, back + 0.05, -hd + 0.05), 0.04, FRAME, sides=6, rings=3, wobble=0.008)
        door = (-hw + 0.8) if style % 2 else (hw - 0.8)
        self.front_wall(hd - 0.05, hw, front, door, style, foot=-0.3)
        wattle_side = -1 if style % 2 else 1
        for sx in (-1, 1):
            line = sx * (hw - 0.05)
            if sx == wattle_side:
                self.wattle(walls, False, -hd + 0.12, hd - 0.12, line, 0.95)
                frame.box((line - 0.03, 0.97, -hd + 0.06), (line + 0.03, 1.03, hd - 0.06), 2, FRAME)
                self.plank_wall(walls, False, -hd + 0.06, hd - 0.06, line, lambda z: top(z) - 0.03, foot=1.02, ragged=0.1)
            else:
                self.plank_wall(walls, False, -hd + 0.06, hd - 0.06, line, lambda z: top(z) - 0.03, foot=-0.3, ragged=0.1)
            self.collider("Wall_%s" % ("W" if sx < 0 else "E"), (line - 0.05, 0.0, -hd), (line + 0.05, back, hd))
        self.plank_wall(walls, True, -hw + 0.06, hw - 0.06, -hd + 0.05, back - 0.03, foot=-0.3, ragged=0.12)
        self.collider("Wall_Back", (-hw, 0.0, -hd), (hw, back, -hd + 0.1))
        self.slope_roof(w, (front + 0.08, hd), (back + 0.08, -hd), boards=0.4 if style % 2 else 0.7)
        self.put(FLOOR_BED, (0.0, 0.0, -hd + 0.7), 180.0 if style % 2 else 0.0)
        self.put("Clutter_Straw", (-door * 0.5, 0.0, 0.3), round(rng.uniform(0.0, 360.0), 1), 0.5)
        self.sack(-door * 0.9, hd - 0.5, 0.38)

    # -- the shelf ---------------------------------------------------------------------------------
    def west_arm(self):
        """The arm along the diagonal bank; frame: x = off - 1.3 (out of the bank), z = s - 5.4 (along it). Past
        WEST_SPLIT the bank's face is rebuilt rock: the planks stop inside it."""
        s0, s1 = WEST_S
        mid_s, mid_off = (s0 + s1) * 0.5, (WEST_OFF[0] + WEST_OFF[1]) * 0.5
        self.piece("Shelf_West", *P(mid_s, mid_off), YAW_ALONG)
        frame = self.parts["Frame"]
        x0, x1, z0, z1 = WEST_OFF[0] - mid_off, WEST_OFF[1] - mid_off, s0 - mid_s, s1 - mid_s
        split, inner = WEST_SPLIT - mid_s, WEST_INNER - mid_off
        self.deck(x0, x1, z0, split, DECK, "z")
        self.deck(inner, x1, split, z1, DECK, "z")
        px, ix = POST_OFF - mid_off, INNER_OFF - mid_off
        zs = [s - mid_s for s in WEST_POSTS]
        for i, z in enumerate(zs):
            self.post(frame, px, z, DECK - 0.15, name="Post_%d" % i)
            if i == 0:
                self.post(frame, -mid_off + 0.05, z, DECK - 0.15, radius=0.08)   # at the bank's foot
            elif i < len(zs) - 1:
                self.post(frame, ix, z, DECK - 0.15, radius=0.08, name="Inner_%d" % i, block=None)   # before a rib of rock
        frame.log((px, DECK - 0.19, z0 - 0.1), (px, DECK - 0.18, z1 + 0.1), 0.07, FRAME, sides=7, rings=9, wobble=0.012)
        frame.log((ix, DECK - 0.19, zs[1] - 0.2), (ix, DECK - 0.18, zs[-2] + 0.2), 0.07, FRAME, sides=7, rings=7, wobble=0.012)
        stair = STAIR_S - mid_s
        cuts = [(z0, stair - STAIR_W * 0.5 - 0.05), (stair + STAIR_W * 0.5 + 0.05, HEAP_GAP[0] - mid_s), (HEAP_GAP[1] - mid_s, z1)]
        for i, (a, b) in enumerate(cuts):
            self.rail("Rail_%d" % i, (x1 - 0.06, a), (x1 - 0.06, b), DECK + 0.9, DECK - 0.1)
        self.walk("Deck_Walk", ((x0 + x1) * 0.5, DECK - 0.1, (z0 + split) * 0.5), (x1 - x0, 0.2, split - z0))
        self.walk("Deck_Walk_Rooms", ((inner + x1) * 0.5, DECK - 0.1, (split + z1) * 0.5), (x1 - inner, 0.2, z1 - split))
        self.end_piece()

    def north_arm(self):
        cx, cz = (NORTH_X[0] + NORTH_X[1]) * 0.5, (NORTH_Z[0] + NORTH_Z[1]) * 0.5
        self.piece("Shelf_North", cx, cz)
        frame = self.parts["Frame"]
        hx, hz = (NORTH_X[1] - NORTH_X[0]) * 0.5, (NORTH_Z[1] - NORTH_Z[0]) * 0.5
        self.deck(-hx, hx, -hz, hz, DECK_NORTH, "x")
        for i, wx in enumerate(NORTH_POSTS):
            self.post(frame, wx - cx, -hz + 0.15, DECK_NORTH - 0.15, name="Post_%d" % i)
        frame.log((-hx - 0.1, DECK_NORTH - 0.19, -hz + 0.15), (hx + 0.1, DECK_NORTH - 0.18, -hz + 0.15), 0.07, FRAME, sides=7, rings=8, wobble=0.012)
        ramp = RAMP[0] - cx
        cx0, cx1, cz0 = -hx, CORNER[0] - cx, CORNER[1] - cz
        self.rail("Rail_0", (cx1 - 0.06, -hz + 0.06), (ramp - RAMP[3] * 0.5 - 0.05, -hz + 0.06), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.rail("Rail_1", (ramp + RAMP[3] * 0.5 + 0.05, -hz + 0.06), (hx - 0.06, -hz + 0.06), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.rail("Rail_2", (hx - 0.06, -hz + 0.06), (hx - 0.06, hz - 0.1), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.walk("Deck_Walk", (0.0, DECK_NORTH - 0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        # The corner: the west arm's end crosses this arm's south edge at a slant, which leaves a way too narrow
        # for an agent. A strip of deck under the west arm's end opens the whole end onto this arm; its open
        # side, past the west arm's outer corner, takes a rail.
        self.deck(cx0, cx1, cz0, -hz, DECK_NORTH, "x")
        self.walk("Corner_Walk", ((cx0 + cx1) * 0.5, DECK_NORTH - 0.1, (cz0 - hz) * 0.5), (cx1 - cx0, 0.2, -hz - cz0))
        self.rail("Rail_3", (cx1 - 0.06, cz0 + 0.3), (cx1 - 0.06, -hz), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.post(frame, cx1 - 0.15, cz0 + 0.3, DECK_NORTH - 0.15, radius=0.08, name="Post_Corner")
        self.end_piece()

    def shelf_rooms(self):
        w, front, back, face = WEST_ROOM
        for i, s in enumerate(WEST_ROOMS):
            self.piece("ShelfRoom_%d" % (i + 1), *P(s, front), YAW_OUT, y=DECK)
            side = 1 if i == 0 else -1   # the piece's +x runs down the bank (toward F0): the two doors stand side by side
            self.shelf_room(w, front - back, front - face, 0.12, -side * 0.4, (side * 0.42, -(front - back) + 1.1, 90.0), (-side * 0.65, -(front - back) + 0.35), i)
            self.end_piece()
        w, front, back, face = NORTH_ROOM
        for i, x in enumerate(NORTH_ROOMS):
            self.piece("ShelfRoom_%d" % (i + 3), x, front, 180.0, y=DECK_NORTH)
            self.shelf_room(w, back - front, face - front, -0.15, 0.55 if i else -0.55, (0.0, -(back - front) + 0.62, 0.0 if i else 180.0), (-0.85 if i else 0.85, -0.45), i + 2)
            self.end_piece()

    def perch(self):
        """The platform above the west arm's end and its plank stair; frame: x = off - 1.0, z = s - 0.5."""
        self.piece("Perch", *P(*PERCH), YAW_ALONG)
        frame, f, h, top = self.parts["Frame"], self.parts["Furniture"], PERCH_HALF, PERCH_TOP
        self.deck(-h, h, -h, h, top, "z")
        for i, (x, z) in enumerate(((h - 0.15, -h + 0.15), (h - 0.15, h - 0.15), (-0.85, -h + 0.15), (-0.85, h - 0.15))):
            self.post(frame, x, z, top - 0.15, radius=0.085, name="Post_%d" % i)
        for x in (h - 0.15, -0.85):
            frame.log((x, top - 0.19, -h - 0.1), (x, top - 0.18, h + 0.1), 0.065, FRAME, sides=7, rings=4, wobble=0.01)
        frame.log((h - 0.15, 1.5, -h + 0.15), (h - 0.15, top - 0.3, 0.2), 0.045, FRAME, sides=6, rings=3, wobble=0.008)   # braces
        frame.log((h - 0.15, 1.5, h - 0.15), (-0.3, top - 0.3, h - 0.15), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        self.rail("Rail_Out", (h - 0.05, -h + 0.05), (h - 0.05, h - 0.05), top + 0.9, top - 0.1)
        self.rail("Rail_End", (-h + 0.1, -h + 0.05), (h - 0.05, -h + 0.05), top + 0.9, top - 0.1)
        sx0, sx1, run = PERCH_STAIR
        self.rail("Rail_Stair", (sx1 + 0.12, h - 0.05), (h - 0.05, h - 0.05), top + 0.9, top - 0.1)
        # the seat: a plank on two blocks along the bank side, and a rolled blanket beside it
        f.box((-h + 0.05, top + 0.4, -0.7), (-h + 0.4, top + 0.44, 0.7), 2, WOOD)
        for z in (-0.5, 0.5):
            f.log((-h + 0.22, top, z), (-h + 0.22, top + 0.4, z), 0.12, FRAME, sides=8, rings=2, wobble=0.0)
        self.collider("Seat", (-h + 0.05, top, -0.7), (-h + 0.4, top + 0.44, 0.7))
        self.parts["Blankets"].log((0.25, top + 0.1, -0.75), (0.75, top + 0.1, -0.72), 0.1, CLOTH, sides=8, rings=3, wobble=0.01)
        self.walk("Perch_Walk", (0.0, top - 0.1, 0.0), (h * 2.0, 0.2, h * 2.0))
        # the stair down to the west arm, along the bank
        stair, rise = self.parts["Stair"], top - DECK
        steps = 7
        for k in range(1, steps):
            y, z = top - k * rise / steps, h + k * run / steps
            stair.box((sx0, y - 0.04, z - (0.4 if k == 1 else 0.19)), (sx1, y, z + (0.4 if k == steps - 1 else 0.19)), 0, WOOD)   # no gap: see the log stair
        length = math.hypot(rise, run)
        ax = (0.0, -rise / length, run / length)
        ay = (0.0, run / length, rise / length)
        for x in (sx0 + 0.02, sx1 - 0.02):
            stair.framed((x, (top + DECK) * 0.5 - 0.13, h + run * 0.5), ax, ay, (1.0, 0.0, 0.0), (length * 0.5 + 0.1, 0.09, 0.02), 0, FRAME)
        pitch = math.degrees(math.atan2(rise, run))
        self.walk("Stair_Walk", ((sx0 + sx1) * 0.5, (top + DECK) * 0.5 - 0.05, h + run * 0.5), (sx1 - sx0, 0.1, length), (pitch, 0.0, 0.0))
        self.end_piece()

    def log_stair(self):
        """Split logs on two pole stringers, off the west arm's outer edge down to the yard (+z)."""
        self.piece("LogStair", *P(STAIR_S, WEST_OFF[1]), YAW_OUT)
        stair, hw = self.parts["Stair"], STAIR_W * 0.5
        steps = 9
        for k in range(1, steps):
            y, z = DECK - k * DECK / steps, k * STAIR_RUN / steps
            # the first log reaches under the deck's edge: a gap there is an edge to the bake, and agents stop at it
            stair.box((-hw, y - 0.11, z - (0.36 if k == 1 else 0.17)), (hw, y, z + 0.17), 0, FRAME)
        for x in (-hw + 0.1, hw - 0.1):
            stair.log((x, DECK - 0.2, -0.05), (x, -0.2, STAIR_RUN + 0.12), 0.07, FRAME, sides=7, rings=5, wobble=0.01)
        length = math.hypot(DECK, STAIR_RUN)
        self.walk("Stair_Walk", (0.0, DECK * 0.5 - 0.05, STAIR_RUN * 0.5), (STAIR_W, 0.1, length), (math.degrees(math.atan2(DECK, STAIR_RUN)), 0.0, 0.0))
        self.end_piece()

    def ramp(self):
        """Two planks with nailed cross-battens on two poles, from the north arm's edge down to the yard (+z)."""
        x, z, run, w = RAMP
        self.piece("PlankRamp", x, z, 180.0)
        ramp, frame, top = self.parts["Stair"], self.parts["Frame"], DECK_NORTH
        length = math.hypot(top, run)
        ax, ay, az = (0.0, -top / length, run / length), (0.0, run / length, top / length), (1.0, 0.0, 0.0)
        mid = (0.0, top * 0.5, run * 0.5)
        for sx in (-1, 1):
            for j in range(3):   # three planks a side: one wider than a plank of the texture shows its seams
                ramp.framed((sx * w * (0.09 + j * 0.165), mid[1] - 0.02 + self.rng.uniform(-0.004, 0.004), mid[2]), ax, ay, az,
                            (length * 0.5 + self.rng.uniform(0.02, 0.1), 0.022, w * 0.078), 0, WOOD)
            frame.log((sx * (w * 0.5 - 0.12), top - 0.12, 0.0), (sx * (w * 0.5 - 0.12), -0.14, run + 0.05), 0.055, FRAME, sides=6, rings=5, wobble=0.01)
            self.post(frame, sx * (w * 0.5 - 0.02), run * 0.45, top * 0.55 - 0.1, radius=0.05)
        frame.log((-w * 0.5 - 0.1, top * 0.55 - 0.16, run * 0.45), (w * 0.5 + 0.1, top * 0.55 - 0.16, run * 0.45), 0.045, FRAME, sides=6, rings=3, wobble=0.006)
        k = 0.3
        while k < length - 0.1:
            o = [mid[i] + ax[i] * (k - length * 0.5) + ay[i] * 0.018 for i in range(3)]
            ramp.framed(o, az, ay, ax, (w * 0.5 - 0.02, 0.014, 0.028), 0, FRAME)
            k += 0.42
        self.walk("Ramp_Walk", (0.0, mid[1] - 0.06, mid[2]), (w, 0.1, length), (math.degrees(math.atan2(top, run)), 0.0, 0.0))
        self.end_piece()

    def heap(self):
        """A heap of old straw under the rail's gap: a low dome, with the camp's straw patches thrown round it."""
        self.piece("StrawHeap", *P(*HEAP), 20.0)
        rng, n = self.rng, 9
        grid = []
        for r in range(n):
            row = []
            for c in range(n):
                u, v = c / (n - 1) * 2.0 - 1.0, r / (n - 1) * 2.0 - 1.0
                rim = max(0.0, 1.0 - (u * u + v * v))
                row.append((u * 1.25, -0.03 + 0.85 * rim ** 0.7 * (0.85 + 0.3 * rng.random()), v * 1.05))
            grid.append(row)
        # The straw texture's lower 45% is empty (a card's frayed edge) and M_Camp_Straw tiles it 3 times: V runs
        # back and forth inside the solid band, never across the edge.
        straw = self.parts["Straw"]

        def uv(r, c):
            fold = r % 4 if r % 4 <= 2 else 4 - r % 4
            return (grid[r][c][0] * 0.28, 0.175 + 0.07 * fold)

        for r in range(n - 1):
            for c in range(n - 1):
                base = len(straw.verts)
                cells = [(r, c), (r + 1, c), (r + 1, c + 1), (r, c + 1)]
                blender = [to_blender(grid[a][b]) for a, b in cells]
                order = [0, 1, 2, 3]
                if _LIB["_normal"](blender[0], blender[1], blender[2])[2] < 0:
                    order.reverse()
                straw.verts.extend(blender)
                straw.faces.append([base + i for i in order])
                straw.uvs.append([uv(*cells[i]) for i in order])
                straw.mats.append(CLOTH)
                straw.smooth.append(True)
        for _ in range(5):
            a, r = rng.uniform(0.0, math.tau), rng.uniform(0.7, 1.5)
            self.put("Clutter_Straw", (r * math.cos(a), 0.0, r * math.sin(a)), round(rng.uniform(0.0, 360.0), 1), round(rng.uniform(0.5, 0.7), 2))
        self.collider("Heap", (-0.8, 0.0, -0.65), (0.8, 0.4, 0.65), block=0.3)
        self.end_piece()

    # -- the rock --------------------------------------------------------------------------------
    def bank_west(self):
        """The west bank where the terrain is open (nine cells along its face): the face rebuilt from the yard to
        the crest, ending on the hole's rim on every side, with three alcoves hacked into its foot and the cavity
        of the two rooms above; the yard's ground over the open cells; the solid boxes that stand for the rock.
        Frame: x = off, z = s - 5.4. Nothing here moves: it is fitted to the terrain."""
        cap = self.capture
        self.piece("Bank_West", *P(5.4, 0.0), YAW_ALONG)

        def local(wx, wz):
            s, off = SO(wx, wz)
            return (off, s - 5.4)

        def world(p):
            return P(p[2] + 5.4, p[0])

        def corner(i, j):   # s, off, y
            s, off = SO(*cap.xz(i, j))
            return (s, off, cap.y(i, j))

        rock = Rock(self.parts, self.rng, cap, world)
        crest = [corner(*c) for c in WEST_CREST]
        ends = [(corner(*a), corner(*b)) for a, b in WEST_ENDS]
        room = (WEST_ROOMS[0] - WEST_ROOM[0] * 0.5, WEST_ROOMS[1] + WEST_ROOM[0] * 0.5)
        must = [WEST_SPLIT, room[0], room[1]] + [s for a in ALCOVES for s in a] + [c[0] for c in crest[1:-1]]
        places = [ends[0][0][0]] + stations([m for i, m in enumerate(sorted(must)) if i == 0 or m - sorted(must)[i - 1] > 0.05]) + [ends[1][1][0]]
        levels = [-0.15, 0.25, 0.6, 0.95, 1.3, 1.6, ALCOVE_HEAD, DECK - 0.01, 2.6, 3.0, 3.4, 3.8, 4.2, ROOM_TOP[0], 9.0]
        profile = ((-0.15, FOOT_OFF + 0.02), (0.0, FOOT_OFF), (DECK - 0.01, WEST_ROOM[3]), (ROOM_TOP[0], 0.0))
        rng = self.rng

        def node(k, r):
            y, top = levels[r], r == len(levels) - 1
            if k in (0, len(places) - 1):   # on the rim: the edge of the terrain's own cell
                foot, head = ends[0 if k == 0 else 1]
                s, off, y = lerp(foot, head, 1.0 if top else max(0.0, y) / head[2])[:2] + (head[2] if top else y,)
            elif top:
                s, off, y = along(crest, places[k])
            else:
                s = places[k]
                off = along(profile, y)[1] + (0.0 if r == 0 else rng.uniform(-0.07, 0.07))
                if r == len(levels) - 2 and room[0] < s < room[1]:
                    off += 0.14   # a lip of rock over the roofs
            return (off, y, s - 5.4)

        cavities = [{"a": a, "y": (-1.0, ALCOVE_HEAD), "back": ALCOVE_BACK} for a in ALCOVES]
        cavities.append({"a": room, "y": (DECK - 0.01, ROOM_TOP[0]), "back": WEST_ROOM[2] - 0.08})
        nodes = rock.wall(places, levels, node, cavities, (1.0, 0.0, 0.0), lambda p, depth: (depth, p[1], p[2]))
        # the crest: from the face's top to the rim's own corners behind it (a notch of each cell stays ground)
        for n in range(1, len(WEST_CREST) - 1):
            i, j = WEST_CREST[n]
            s, off, y = corner(i, j + 1)
            notch = (off, y, s - 5.4)
            for k in range(len(places) - 1):
                if crest[n][0] - 2e-3 <= places[k] and places[k + 1] <= crest[n + 1][0] + 2e-3:
                    rock.poly([nodes[k][-1], nodes[k + 1][-1], notch], (0.0, 1.0, 0.0))
        rock.apron(WEST_CELLS, local)
        earth = self.parts["Floor"]
        for a0, a1 in ALCOVES:   # an alcove's floor runs on under ground the holes leave whole
            earth.box((ALCOVE_BACK - 0.1, -0.2, a0 - 5.4), (FOOT_OFF + 0.1, 0.02, a1 - 5.4), 0, EARTH, skip=((1, 0),), mode="stone")
        z0, z1 = ends[0][0][0] - 5.4, ends[1][1][0] - 5.4
        self.walk("Floor_Walk", (0.2, -0.1, (z0 + z1) * 0.5), (2.2, 0.2, z1 - z0))
        self.collider("Back", (ALCOVE_BACK - 0.3, 0.0, z0), (ALCOVE_BACK, 5.0, z1))
        ribs = [ends[0][0][0] + 0.4] + [s for a in ALCOVES for s in a] + [ends[1][0][0]]   # the end ribs lean back: their boxes stop short
        for i in range(0, len(ribs), 2):
            self.collider("Rib_%d" % (i // 2), (ALCOVE_BACK, 0.0, ribs[i] - 5.4), (FOOT_OFF - 0.08, ALCOVE_HEAD, ribs[i + 1] - 5.4))
            mid = (ribs[i] + ribs[i + 1]) * 0.5 - 5.4
            for _ in range(4):   # stones fallen at the rib's foot, clear of the mouths (an agent needs 0.6 m)
                size = rng.uniform(0.12, 0.22)
                self.parts["Yard"].stone((FOOT_OFF + rng.uniform(0.0, 0.2), size * 0.3, mid + rng.uniform(-0.12, 0.12)),
                                         (size, size * rng.uniform(0.55, 0.8), size * rng.uniform(0.7, 1.0)))
        self.collider("Lintel", (ALCOVE_BACK, ALCOVE_HEAD, ALCOVES[0][0] - 5.4), (WEST_ROOM[3] + 0.05, DECK - 0.01, ALCOVES[-1][1] - 5.4))
        self.collider("Upper_W", (ALCOVE_BACK, DECK - 0.01, z0 + 0.2), (WEST_ROOM[3] - 0.1, 4.9, room[0] - 5.4))
        self.collider("Upper_E", (ALCOVE_BACK, DECK - 0.01, room[1] - 5.4), (WEST_ROOM[3] - 0.1, 4.9, z1))
        self.collider("Top", (ALCOVE_BACK, ROOM_TOP[0], room[0] - 5.4), (0.1, 4.95, room[1] - 5.4))
        self.end_piece()

    def alcoves(self):
        """What lies in the three alcoves: the game's floor bed, half out of the mouth, a split log at its foot,
        straw dragged out. Frame: the mouth's middle at the face's foot, +z out of the bank."""
        for i, (a0, a1) in enumerate(ALCOVES):
            y = self.piece("Alcove_%d" % (i + 1), *P((a0 + a1) * 0.5, FOOT_OFF), YAW_OUT)["Yard"]
            y.log((-0.45, 0.07, 1.05), (0.45, 0.08, 1.07), 0.08, FRAME, sides=7, rings=3, wobble=0.008)
            self.put(FLOOR_BED, (self.rng.uniform(-0.08, 0.08), 0.02, ALCOVE_BACK - FOOT_OFF + 1.15), 90.0 + self.rng.uniform(-5.0, 5.0))   # the pillow at its +X: toward the bank
            self.put("Clutter_Straw", (self.rng.uniform(-0.3, 0.3), 0.0, 0.6), round(self.rng.uniform(0.0, 360.0), 1), 0.5)
            self.end_piece()

    def burrow(self):
        """The burrow dug into the north bank and the rock round it, in a terrain hole of twelve cells: an earth
        floor, boarded sides and back (a dead end), a ceiling of boards on poles, two posts and a lintel at its
        mouth; and the bank's face rebuilt from the yard to its top, ending on the hole's rim, with the burrow
        and the cavities of the two rooms above hacked into it. Frame: the middle of the mouth's sill, +z into
        the bank."""
        cap = self.capture
        cell = cap.cell
        x_west, z_min = cap.xz(*NORTH_ENDS[0][0])
        ox, oz = x_west + cell * 2.5, z_min
        self.piece("Burrow", ox, oz)
        hw, head, back, rng = BURROW_HALF, BURROW_HEAD, BURROW_BACK, self.rng
        walls, frame = self.parts["Walls"], self.parts["Frame"]

        def corner(i, j):   # x, y, z of the piece's frame
            wx, wz = cap.xz(i, j)
            return (wx - ox, cap.y(i, j), wz - oz)

        rock = Rock(self.parts, rng, cap, lambda p: (p[0] + ox, p[2] + oz))
        ends = [(corner(*a), corner(*b)) for a, b in NORTH_ENDS]
        rim = [corner(i, NORTH_RIM) for i in range(NORTH_ENDS[0][0][0], NORTH_ENDS[1][0][0] + 1)]
        rooms = [(x - ox - NORTH_ROOM[0] * 0.5, x - ox + NORTH_ROOM[0] * 0.5) for x in NORTH_ROOMS]
        face = NORTH_ROOM[3] - oz
        must = [-hw, hw] + [a for r in rooms for a in r] + [c[0] for c in rim[1:-1]]
        places = [rim[0][0]] + stations(must) + [rim[-1][0]]
        floor = DECK_NORTH - 0.01
        levels = [-0.15, 0.3, 0.7, 1.1, 1.5, head + 0.04, floor, 2.6, 3.0, 3.4, 3.8, ROOM_TOP[1], 9.0]
        profile = ((-0.15, 0.02), (0.0, 0.05), (head + 0.04, face - 0.15), (floor, face), (ROOM_TOP[1], face + 0.35))
        crest = [(ends[0][1][0], ends[0][1][1], ends[0][1][2]), (ends[0][1][0] + 0.45, 4.5, face + 0.45), (2.5, 4.5, face + 0.45), ends[1][1]]

        def node(k, r):
            y, top = levels[r], r == len(levels) - 1
            if k in (0, len(places) - 1):   # on the rim: the edge of the terrain's own cell
                foot, head_ = ends[0 if k == 0 else 1]
                return head_ if top else (foot[0], y, lerp(foot, head_, max(0.0, y) / head_[1])[2])
            if top:
                return along(crest, places[k])
            return (places[k], y, along(profile, y)[1] + (0.0 if r == 0 else rng.uniform(-0.07, 0.07)))

        cavities = [{"a": (-hw, hw), "y": (-1.0, head + 0.04), "back": back + 0.06}]
        cavities += [{"a": r, "y": (floor, ROOM_TOP[1]), "back": NORTH_ROOM[2] - oz + 0.08} for r in rooms]
        nodes = rock.wall(places, levels, node, cavities, (0.0, 0.0, -1.0), lambda p, depth: (p[0], p[1], depth))
        for k in range(len(places) - 1):   # the top: from the face's top back to the rim
            behind = [along(rim, places[k]), along(rim, places[k + 1])]
            rock.poly([nodes[k][-1], nodes[k + 1][-1], behind[1], behind[0]], (0.0, 1.0, 0.0))
        rock.apron(NORTH_CELLS, lambda wx, wz: (wx - ox, wz - oz))
        depth = cell * 2.0
        self.walk("Floor_Walk", ((rim[0][0] + rim[-1][0]) * 0.5, -0.1, depth * 0.5), (rim[-1][0] - rim[0][0], 0.2, depth))
        # the burrow: boards before the rock
        for sx in (-1, 1):
            self.plank_wall(walls, False, 0.3, back, sx * (hw - 0.07), head + 0.02, thick=0.035, ragged=0.03)
            self.post(frame, sx * (hw - 0.13), 0.75, head, radius=0.07)
        self.plank_wall(walls, True, -hw + 0.05, hw - 0.05, back, head + 0.02, thick=0.035, ragged=0.02)
        for y in (0.6, 1.5):
            frame.box((-hw + 0.05, y, back - 0.09), (hw - 0.05, y + 0.08, back - 0.02), 0, FRAME)
        for xa, xb in walls.rows(-hw + 0.02, hw - 0.02, 0.16):   # ceiling boards on three poles
            walls.box((xa + 0.003, head, 0.45), (xb - 0.003, head + 0.035, back + 0.05), 2, WOOD)
        for z in (0.6, (0.6 + back) * 0.5, back - 0.15):
            frame.log((-hw + 0.03, head - 0.05, z), (hw - 0.03, head - 0.04, z), 0.05, FRAME, sides=6, rings=6, wobble=0.008)
        for i, sx in enumerate((-1, 1)):      # the mouth: two posts and a lintel under the deck
            self.post(frame, sx * (hw - 0.12), 0.22, head - 0.12, radius=0.1, name="Mouth_%d" % i, block=None)
        frame.log((-hw - 0.15, head - 0.01, 0.24), (hw + 0.15, head, 0.24), 0.07,   # 1.97 m clear: the bake needs 1.8 and rounds to 0.1
                   FRAME, sides=8, rings=7, wobble=0.01)
        # the rock, as solid boxes
        x0, x1 = rim[0][0], rim[-1][0]
        self.collider("Back", (x0, 0.0, back), (x1, head, depth))
        self.collider("Behind", (x0, head, NORTH_ROOM[2] - oz), (x1, 4.5, depth + 0.3))
        self.collider("Side_W", (x0 - 0.2, 0.0, 0.0), (-hw, head, depth))
        self.collider("Side_E", (hw, 0.0, 0.35), (x1, head, depth))
        self.collider("Ceiling", (x0, head, 0.45), (x1, floor, depth))
        edges = [x0] + [a for r in rooms for a in r] + [x1]
        for i in range(0, len(edges), 2):
            self.collider("Rib_%d" % (i // 2), (edges[i], floor, face - 0.05), (edges[i + 1], 4.5, depth))
        self.collider("Top", (x0, ROOM_TOP[1], face + 0.3), (x1, 4.5, depth))
        for sx in (-1, 1):
            self.put(FLOOR_BED, (sx * 1.2, 0.0, 1.08), 90.0 - sx * 90.0 + rng.uniform(-4.0, 4.0))
            self.put("Clutter_Straw", (sx * rng.uniform(0.4, 1.6), 0.0, rng.uniform(0.5, 0.9)), round(rng.uniform(0.0, 360.0), 1), 0.5)
        self.put("Clutter_Straw", (rng.uniform(-0.3, 0.3), 0.0, 0.3), round(rng.uniform(0.0, 360.0), 1), 0.5)
        self.sack(0.0, back - 0.35, 0.4)
        self.end_piece()

    # -- the yard ----------------------------------------------------------------------------------
    def ground_hovels(self):
        for i, (x, z, yaw, y) in enumerate(GROUND_HOVELS):
            self.piece("Hovel_%d" % (i + 1), x, z, yaw, y=y)
            self.hut(i + 1)
            self.end_piece()

    def lean_to(self):
        """A roof on four posts, open to the south (-z), a wattle screen at its back, one bed under it."""
        self.piece("LeanTo", *LEAN_TO)
        frame, walls = self.parts["Frame"], self.parts["Walls"]
        hx, hz, high, low = 1.4, 1.1, 2.35, 1.75
        for i, (x, z, top) in enumerate(((-hx, -hz, high), (hx, -hz, high), (-hx, hz, low), (hx, hz, low))):
            self.post(frame, x, z, top, radius=0.07, name="Post_%d" % i)
        for z, top in ((-hz, high), (hz, low)):
            frame.log((-hx - 0.15, top + 0.04, z), (hx + 0.15, top + 0.05, z), 0.05, FRAME, sides=6, rings=4, wobble=0.01)
        self.wattle(walls, True, -hx + 0.1, hx - 0.1, hz, low - 0.25)
        self.collider("Screen", (-hx, 0.0, hz - 0.06), (hx, low - 0.25, hz + 0.06), block=0.1)
        self.slope_roof(hx * 2.0 + 0.2, (high + 0.1, -hz), (low + 0.1, hz), over=0.3, boards=0.8)
        self.put(FLOOR_BED, (-0.4, 0.0, 0.2), 180.0 + self.rng.uniform(-6.0, 6.0))
        for x in (-0.9, 0.5):
            self.put("Clutter_Straw", (x, 0.0, self.rng.uniform(-0.2, 0.4)), round(self.rng.uniform(0.0, 360.0), 1), 0.55)
        self.end_piece()

    def fire(self):
        y, rng = self.piece("Fire", *FIRE)["Yard"], self.rng
        for i in range(10):
            a = math.tau * i / 10 + rng.uniform(-0.1, 0.1)
            r = 0.5 + rng.uniform(-0.04, 0.04)
            y.stone((r * math.cos(a), 0.06, r * math.sin(a)), (rng.uniform(0.2, 0.3), rng.uniform(0.13, 0.19), rng.uniform(0.16, 0.22)), yaw=a + math.pi * 0.5)
        y.log((0.0, -0.02, 0.0), (0.0, 0.03, 0.0), 0.42, TAR, sides=12, rings=2, wobble=0.0)   # ash
        for i in range(4):
            a = rng.uniform(0.0, math.pi)
            y.log((-0.24 * math.cos(a), 0.06 + i * 0.02, -0.24 * math.sin(a)), (0.24 * math.cos(a), 0.09 + i * 0.03, 0.24 * math.sin(a)), 0.04, TAR, sides=6, rings=2, wobble=0.0)
        self.collider("FireRing", (-0.6, 0.0, -0.6), (0.6, 0.22, 0.6), block=0.2)
        self._piece["lights"].append({"name": "YardFire", "position": [0.0, 1.1, 0.0]})
        self.end_piece()
        for i, (sx, sz) in enumerate(SEATS):   # log seats, each turned to face the fire
            yaw = math.degrees(math.atan2(sx - FIRE[0], sz - FIRE[1]))
            y = self.piece("Seat_%s" % "AB"[i], sx, sz, round(yaw, 1))["Yard"]
            half = rng.uniform(0.65, 0.8)
            y.log((-half, 0.2, 0.0), (half, 0.21, 0.0), 0.2, FRAME, sides=9, rings=4, wobble=0.012)
            self.collider("Seat", (-half, 0.0, -0.19), (half, 0.4, 0.19), block=0.12)
            self.end_piece()

    def lamp(self):
        """A tall pole from the ground at the west arm's outer corner, a lantern on its arm over the deck."""
        back = math.degrees(math.atan2(-N[0], -N[1])) % 360.0   # +z toward the deck
        y = self.piece("LampPost", *P(*LAMP), round(back, 1))["Yard"]
        y.log((0.0, -0.5, 0.0), (0.03, 4.25, 0.0), 0.055, FRAME, sides=8, rings=8, wobble=0.012)
        y.log((0.02, 4.02, -0.08), (0.02, 4.08, 0.62), 0.03, FRAME, sides=6, rings=3, wobble=0.004)
        y.log((0.02, 3.55, 0.04), (0.02, 4.02, 0.42), 0.022, FRAME, sides=5, rings=2, wobble=0.0)
        for k in range(3):
            y.box((-0.07, 2.0 + k * 0.035, -0.07), (0.1, 2.025 + k * 0.035, 0.07), 0, ROPE)
        self._piece["lanterns"].append({"name": "Lantern", "position": [0.02, 4.0, 0.55], "out": [0.0, 0.0, 1.0]})
        self.collider("Pole", (-0.06, 0.0, -0.06), (0.06, 4.25, 0.06), block=0.1)
        self.end_piece()

    def goods(self):
        y = self.piece("Barrel", *BARREL)["Yard"]
        self.barrel(y, "Barrel", 0.0, 0.0, radius=0.3, height=0.85)
        self.end_piece()
        self.piece("Sacks", *SACKS)
        self.sack(-0.2, 0.3, 0.45)
        self.sack(0.3, -0.2, 0.42)
        self.sack(0.05, 0.05, 0.36, y=0.3)
        self.collider("Sacks", (-0.5, 0.0, -0.45), (0.55, 0.4, 0.55), block=0.1)
        self.end_piece()

    def build(self):
        self.west_arm()
        self.north_arm()
        self.shelf_rooms()
        self.perch()
        self.log_stair()
        self.ramp()
        self.heap()
        self.bank_west()
        self.alcoves()
        self.burrow()
        self.ground_hovels()
        self.lean_to()
        self.fire()
        self.lamp()
        self.goods()


def _site():
    """The Wretches' Shelves with a few poor things in the rooms, the hovels and the burrow, whose beds, sacks and shells are the accepted ones.
    For this script's own `main` only (the scripts that load this one take `Shelves`). interior_dressing.py names prefabs (`goods`) and real
    chests (`containers`); interior_surfaces.py gives the faces that look into a room the interior kit's slots. The outside, and everything
    the random stream builds, stays as it was."""
    models = os.path.dirname(os.path.dirname(_HERE))
    dr = runpy.run_path(os.path.join(models, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    fish = runpy.run_path(os.path.join(models, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")   # its frame turns by a yaw
    Room, first = dr["Room"], len(materials())
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=fish["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=dr["straw_slot"](first)))

    class ShelvesSite(dr["CourtRooms"], SiteDressing, Shelves):
        WORLD_FRAME, GROUND_Y = False, GROUND_WORLD_Y

        def __init__(self, *args):
            super().__init__(*args)
            self.start()

        goods = Shelves.goods                                         # the yard's barrel and sacks; the dressing's goes unused here

        def m(self, part):                                            # the straw heap in the yard is a part called Straw
            return super().m("Rushes" if part == "Straw" else part)

        def sack(self, x, z, *size, **more):
            """In a room the modelled bundle gives way to a real sack in its place (the yard keeps its own)."""
            super().sack(x, z, *size, **more)
            self._piece.setdefault("bags", []).append((x, z))

        def end_piece(self):
            name, bags = self._piece["name"], self._piece.pop("bags", [])
            if name.startswith(("ShelfRoom", "Hovel", "Burrow")):
                self.drop(("Sacks",))
                for x, z in bags if name != "Burrow" else ():         # no room left between the burrow's beds
                    self.good("SM_Sack_02", x, 0.0, z, (x * 97.0 + z * 53.0 + len(name) * 31.0) % 360.0)
            super().end_piece()

        def block(self, name, x, z):
            """A sawn block with what a sleeper keeps at hand; (x, z) its middle, 0.3 m across."""
            self.m("Things").log((x, -0.02, z), (x, 0.36, z), 0.15, FRAME, sides=9, rings=2, wobble=0.0)
            self.solid(name, (x - 0.15, 0.0, z - 0.15), (x + 0.15, 0.36, z + 0.15))

        def on_block(self, x, z, *kits):
            for i, (kit, dx, dz, yaw) in enumerate(kits):
                self.good(kit, x + dx, 0.36, z + dz, yaw)

        def west_room(self, side, cloak):
            w, front, back, face = WEST_ROOM
            hw, deep = w * 0.5, front - back
            x, z = -side * (hw - 0.27), -deep + 0.83
            self.block("Block", x, z)
            self.on_block(x, z, ("Candle_Dish", -0.04, 0.03, 0.0), ("Meal_Mug", 0.07, -0.07, 40.0)) if cloak else self.on_block(x, z, ("Meal_Bowl", 0.0, 0.0, 0.0))
            if cloak:
                self.good("Cloak_Hung", side * (hw - 0.09), 1.72, -0.5, 270.0 if side > 0 else 90.0)
            else:
                self.good("SM_WickedBasket_01a", side * (hw - 0.3), 0.0, -0.3, 0.0, 0.8)
            self.lined(hw, deep, front - face)

        def north_room(self, side, kits, hung):
            w, front, back, face = NORTH_ROOM
            hw = w * 0.5
            x, z = side * (hw - 0.28), -0.95
            self.block("Block", x, z)
            self.on_block(x, z, *kits)
            self.good(*hung(side * (hw - 0.09), 270.0 if side > 0 else 90.0))
            self.lined(hw, back - front, face - front)

        def lined(self, hw, deep, rock):
            IN.piece(self._piece["meshes"], [Room(-hw + 0.05, hw - 0.05, 0.0, ROOM_FRONT + 0.1, -deep, -0.005)], cut=("Frame",), skip=("Roof", "Bark", "Sacks", "Blankets", "Things"))

        def inside_ShelfRoom_1(self):
            self.west_room(1, True)

        def inside_ShelfRoom_2(self):
            self.west_room(-1, False)

        def inside_ShelfRoom_3(self):
            self.north_room(1, (("Candle_Dish", -0.03, 0.04, 0.0), ("Meal_Bowl", 0.05, -0.06, 0.0)), lambda x, yaw: ("Cloak_Hung", x, 1.72, -0.5, yaw))

        def inside_ShelfRoom_4(self):
            self.north_room(-1, (("Meal_Jug", 0.0, 0.0, 30.0),), lambda x, yaw: ("SM_Rope_Bundle_01", x + 0.05, 1.3, -0.5, yaw, 0.5, (90.0, 0.0)))

        def hovel(self, style, kits, *more):
            w, dep, front, back = HUT
            hw, hd = w * 0.5, dep * 0.5
            s = 1 if style % 2 else -1                                # the side away from the door, where the sack stands
            x, z = s * (hw - 0.28), hd - 1.02
            self.block("Block", x, z)
            self.on_block(x, z, *kits)
            for kit, px, y, pz, yaw, *rest in more:
                self.good(kit, s * px, y, pz, yaw if s > 0 else -yaw, *rest)
            IN.piece(self._piece["meshes"], [Room(-hw + 0.05, hw - 0.05, 0.0, front + 0.1, -hd + 0.05, hd - 0.055)], cut=("Frame",), skip=("Roof", "Bark", "Sacks", "Blankets", "Things"))

        def inside_Hovel_1(self):
            self.hovel(1, (("Candle_Dish", -0.03, 0.04, 0.0), ("Meal_Mug", 0.05, -0.07, 0.0)), ("Cloak_Hung", HUT[0] * 0.5 - 0.09, 1.7, 0.2, 270.0))

        def inside_Hovel_2(self):
            self.hovel(2, (("Meal_Bowl", -0.02, 0.0, 0.0),), ("SM_WickedBasket_01a", -HUT[0] * 0.5 + 0.28, 0.0, 0.1, 30.0, 0.8))

        def inside_Hovel_3(self):
            self.hovel(3, (("Meal_Jug", 0.0, 0.03, 200.0),), ("Bucket_01", -HUT[0] * 0.5 + 0.26, 0.0, 0.12, 0.0))

        def inside_Hovel_4(self):
            self.hovel(4, (("Candle_Dish", -0.03, 0.04, 0.0), ("Meal_Mug", 0.06, -0.07, 0.0)), ("SM_Rope_Bundle_01", HUT[0] * 0.5 - 0.14, 1.25, 0.2, 270.0, 0.5, (90.0, 0.0)))

        def inside_Burrow(self):
            self.block("Block", 0.0, BURROW_BACK - 0.3)
            self.on_block(0.0, BURROW_BACK - 0.3, ("Candle_Dish", 0.03, 0.03, 0.0), ("Meal_Bowl", -0.05, -0.05, 0.0))

    return ShelvesSite, dr["straw_material"]


def planks(mesh):
    """The faces of each separate timber of a mesh, in the order they were laid."""
    root = list(range(len(mesh.verts)))

    def find(v):
        while root[v] != v:
            root[v] = root[root[v]]
            v = root[v]
        return v

    for face in mesh.faces:
        for v in face[1:]:
            root[find(v)] = find(face[0])
    found = {}
    for i, face in enumerate(mesh.faces):
        found.setdefault(find(face[0]), []).append(i)
    return list(found.values())


def bounds(mesh, faces):
    """(lowest, highest) corner of some faces in the piece's own frame (x, up, z), the one `box` and `framed` take: the points are kept in Blender's."""
    points = [(-x, z, -y) for x, y, z in (mesh.verts[v] for v in {v for i in faces for v in mesh.faces[i]})]
    return [min(p[k] for p in points) for k in range(3)], [max(p[k] for p in points) for k in range(3)]


def wear(pieces, share=0.2):
    """Boards gone from the walls and slabs from the roofs, never two laid one after the other: the state the poorest live in
    (spec-camp-districts-lore-looks). Drawn after everything, with its own random row: no box, bed or doorway moves."""
    rng = random.Random(4711)
    for piece in pieces:
        for part in ("Walls", "Bark"):
            mesh = piece["meshes"].get(part)
            if mesh is None or not mesh.faces:
                continue
            gone, last = set(), False
            for faces in planks(mesh):
                lo, hi = bounds(mesh, faces)
                loose = part == "Bark" or hi[1] - lo[1] > 0.8          # an upright board, not a withy of the wattle
                last = loose and not last and rng.random() < share
                if last:
                    gone.update(faces)
            for attr in ("faces", "uvs", "mats", "smooth"):
                setattr(mesh, attr, [v for i, v in enumerate(getattr(mesh, attr)) if i not in gone])


def main():
    out = os.path.dirname(_HERE)
    with open(os.path.join(_HERE, "wretches_shelves_ground.json")) as f:
        ground = json.load(f)
    ShelvesSite, straw = _site()
    shelves = ShelvesSite(ground)
    shelves.build()
    wear(shelves.pieces.values())

    name = "WretchesShelves"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in shelves.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if not mesh.faces:
                continue
            obj = piece["name"] + "_" + part
            meshes[obj] = mesh
            listed.append({"object": obj, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
        piece["meshes"] = listed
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
    mats = materials() + ShelvesSite.materials(bpy) + [straw(bpy)]
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 2, "centre": list(CENTRE), "groundWorldY": GROUND_WORLD_Y, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(shelves.pieces.values()), "containers": [], "holes": ground["holes"],
             "bank": {"minX": ground["minX"], "minZ": ground["minZ"], "cell": ground["cell"], "heights": ground["heights"]},
             "perchTopWorldY": GROUND_WORLD_Y + PERCH_TOP, "deckWorldY": GROUND_WORLD_Y + DECK}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": len(shelves.pieces), "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("wretches shelves:", result)
