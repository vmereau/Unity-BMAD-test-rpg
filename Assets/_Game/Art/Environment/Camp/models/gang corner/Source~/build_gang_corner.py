"""Area 1 gang corner: the smoke den under the boss's porch and the cellar behind it (a stepped passage through the
bank, a room under the boss's hall, with no way up into it), the long room and its porch, the enforcers'
row (Ketch's room, a twin hut on a rubble base), the market front, two canvas corners, the gang fire with its
benches, the debt post and a firewood stack, piece by piece. Real doors and beds are the game's prefabs, placed
by the builder (GangCornerBuilder.Place): none is modelled here (the leaves that stand open are dressing).

Run in Blender (5.x):  blender -b -P build_gang_corner.py
or from a session:      runpy.run_path(r"...\\build_gang_corner.py", run_name="__main__")

Reads   gang_corner_ground.json (terrain heights over the corner, world x 20..52, z 8..33, 0.5 m step).
Writes  ../GangCorner.fbx, ../GangCorner.json (pieces with their colliders, walk boxes, Not Walkable volumes,
        lights and kit goods; the doorways; the terrain holes; the anchors GangCornerBuilder and the tests read)
        and GangCorner.blend (the built objects only: this script is the source).

The hut family (walls, roofs, pallets, crates) is the east court's: this script loads
../../east court/Source~/build_east_court.py as a library, and through it the warehouse's mesh helpers and
materials. The boss's house stands over the cellar: its sizes (floor, walls, the porch over the den's back wall, the
passage under it) are read from ../../boss compound/Source~/build_boss_compound.py, never copied.

Frame: the prefab's root stands unturned at CENTRE, at ROOT_Y; x east, z north, y up. Everything is written in
WORLD coordinates (GANG_CORNER_CONCEPTS.md -> Build brief); a piece is moved to its own origin when it ends. The
hut family's helpers work round a point of their own: `with self.at(x, y, z):` gives them one.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_EC = runpy.run_path(os.path.join(_MODELS, "east court", "Source~", "build_east_court.py"), run_name="east_court_lib")
_BOSS = runpy.run_path(os.path.join(_MODELS, "boss compound", "Source~", "build_boss_compound.py"), run_name="boss_compound_lib")
_LIB = _EC["_LIB"]
_SHELVES = runpy.run_path(os.path.join(_MODELS, "wretches shelves", "Source~", "build_wretches_shelves.py"), run_name="wretches_shelves_lib")
Mesh, norm, cross, materials, export, to_blender, MAX_BOARD = (
    _LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender", "MAX_BOARD"))
WOOD, FRAME, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = (
    _LIB[n] for n in ("WOOD", "FRAME", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
Court, House, _Meshes = (_EC[n] for n in ("Court", "House", "_Meshes"))
EAVE, TAN, COS, SIN, POST, BOARD, PLATE, DOOR_HEAD, WALL_BOX, FLOOR_BED = (
    _EC[n] for n in ("EAVE", "TAN", "COS", "SIN", "POST", "BOARD", "PLATE", "DOOR_HEAD", "WALL_BOX", "FLOOR_BED"))
Compound = _BOSS["Compound"]
CLOTH = TARP

# --- The boss's house, over the cellar (build_boss_compound.py owns these) ------------------------
HALL_FLOOR = _BOSS["FLOOR"]                    # 4.05
HOUSE = _BOSS["HOUSE"]                         # min x, max x, min z, max z
PORCH = _BOSS["PORCH"]                         # its west edge stands on the den's back wall (WALL_A's west face)
PASSAGE_Z = _BOSS["CELLAR_PASSAGE"]            # the passage under the porch and through the house's west sill

# --- Build brief (world x, y, z) ------------------------------------------------------------------
CENTRE = (33.0, 20.0)
ROOT_Y = 0.5
TERRAIN_MIN, TERRAIN_CELL = -500.0, 1000.0 / 1024.0     # the terrain's corner and one hole cell

# the smoke den and the bank's wall
DEN_X = (37.9, 41.95)                          # the poles' line and the wall's face
DEN_Z = (9.9, 15.1)
DEN_ROOF = (37.7, 2.72, 3.0)                   # low edge x, underside there, underside at the wall
WALL_A = (41.95, 42.9, 3.35)                   # the den's back wall: west face, east face, top
DEN_DOOR_H = 2.15
DOOR_SCALE_Y = 1.06                            # Poor small door is 2.01 m tall
# the passage: three stretches by their ceilings
DEN_FLOOR = 0.6
CELLAR_FLOOR = 1.85
STEPS = (42.9, 10, 0.125, 0.25)                # first riser x, count, rise, going: 0.6 -> 1.85 at x 45.4
S1_CEIL = DEN_FLOOR + DEN_DOOR_H               # 2.75, x 41.95..42.9
S2 = (42.9, 44.45, 3.6, 3.75)                  # from x, to x, ceiling, top (the porch's deck covers it)
S3_CEIL = 3.9                                  # under the porch's deck, through the house's sill
PASSAGE_WALLS = (11.5, 13.9)                   # outer faces of the passage's side walls
# the room under the hall
ROOM = (46.3, 50.7, 11.0, 14.5)                # inside faces
ROOM_WALL = 0.6
ROOM_CEIL = 3.85                               # underside of the joists
ROOM_TOP = 3.95                                # the walls' top, under the hall's floor boards
# terrain holes (min x, min z, max x, max z): the cells lying wholly inside are opened
HOLES = ((41.95, 11.70, 45.95, 13.70), (45.85, 10.70, 50.82, 14.70))
RESTRICTED = (46.3, 50.7, 11.0, 14.5, 1.75, 3.95)   # the cellar room: min x, max x, min z, max z, min y, max y

# the long room
LONG = (21.9, 28.0, 9.5, 17.0)                 # outer faces
LONG_FLOOR = 0.9
LONG_ROOF = (3.2, 4.2)                         # underside of the boards at the palisade side and at the north wall
LONG_DOOR = (12.3, 14.3, 2.15)                 # east wall: from z, to z, height
HEARTH = (22.08, 22.9, 13.05, 14.45)
CHIMNEY = (22.12, 22.72, 13.45, 14.05, 6.1)     # top 2.2 m over the roof: a jump (1.27) plus the step offset (0.3) got onto one 1.6 m up, and from it over the palisade
LONG_PORCH = (28.0, 30.5, 9.8, 17.0)
PORCH_DECK = 0.8
PORCH_ROOF = (3.22, 30.9, 2.95)                # underside at the wall, low edge x, underside there
PORCH_POSTS = (9.95, 12.1, 14.5, 16.85)
BUNKS = (23.0, 24.9, 26.8)
SILAS_NIGHT = (26.8, 12.1, 180.0)
CASSIUS_NIGHT = (24.9, 12.1, 180.0)

# the canvas corners
CARD = (31.2, 34.1, 10.0, 12.7)                # the four poles
CARD_Y = (2.62, 2.85)                          # the canvas at the porch side and at hut 26's side
TALLY = (25.6, 27.8, 20.85, 23.3)
TALLY_Y = (2.5, 2.75)

# the enforcers' row
KETCH = (29.65, 28.65, 1.75, 1.65)             # middle x, z, half across the ridge (z), half along it (x)
KETCH_DOOR = (29.2, 30.2)
TWIN = (37.5, 28.4, 1.8, 3.2)
TWIN_FLOOR = 1.25                              # on a rubble base: the ground humps to 1.2 under it
TWIN_DOORS = ((35.4, 36.4), (38.6, 39.6))
TWIN_PORCH = (25.4, 1.2, 3.42)                 # front edge z, deck top, underside of the roof at the front

# the market front, beside worker-hut-30's doorway (x 26.34..27.39), which it must leave clear
MARKET = (24.03, 26.23, 30.35, 30.85)
MARKET_POSTS = (23.93, 26.33, 31.65)

# the gang fire
FIRE = (34.7, 19.9)
# the fire's seats are the game's seat prefabs (sitters face local +X: the yaw turns that to the fire); the west bench
# stands 1.6 m from the ring, with Brann's spot between them
BENCHES = (("Bench_North", 33.7, 35.7, 21.75, 22.2, 90.0), ("Bench_South", 33.7, 35.7, 17.6, 18.05, 270.0), ("Bench_West", 31.75, 32.2, 18.9, 20.9, 0.0))
BRANN_SPOT = (33.0, 19.5, 0.22, 210.0)         # Quests/HiddenStashQuest/Brann_GangFireSpot: x, z, height over the ground, yaw (as authored)
LOG_SEAT = (36.9, 19.0)
DEBT_POST = (37.3, 21.2, 2.4)
FIREWOOD = (30.6, 18.4)
LANDING_CASKS = ((41.2, 16.1), (41.3, 16.95))

# Masonry is baked as it is: a sill or a wall top right under a walked floor would cut that floor if it were Not Walkable
NOT_WALKABLE = ("Roof", "Furniture", "Yard", "Porch", "Bark", "Rails", "Doors", "Hearth")
IGNORED = ("Cloth", "Sacks", "Blankets", "Leaf", "Ceiling", "Iron", "Patches", "Marks", "Straw", "Hang", "Rope", "Meat")
LISTS = ("walk", "colliders", "notWalkable", "lanterns", "lights", "goods")


class Ground:
    def __init__(self, path):
        with open(path) as f:
            d = json.load(f)
        self.min_x, self.min_z, self.step, self.h = d["minX"], d["minZ"], d["step"], d["heights"]
        self.columns, self.rows = d["columns"], d["rows"]

    def at(self, x, z):
        fx, fz = (x - self.min_x) / self.step, (z - self.min_z) / self.step
        if not (0.0 <= fx <= self.columns - 1 and 0.0 <= fz <= self.rows - 1):
            raise ValueError("ground asked at (%.2f, %.2f), outside the capture" % (x, z))
        ix, iz = min(int(fx), self.columns - 2), min(int(fz), self.rows - 2)
        tx, tz = fx - ix, fz - iz
        a = self.h[iz][ix] * (1 - tx) + self.h[iz][ix + 1] * tx
        b = self.h[iz + 1][ix] * (1 - tx) + self.h[iz + 1][ix + 1] * tx
        return a * (1 - tz) + b * tz

    def low(self, x0, x1, z0, z1):
        return min(self.at(x, z) for x in (x0, (x0 + x1) * 0.5, x1) for z in (z0, (z0 + z1) * 0.5, z1))


class _At:
    """A frame of its own for the hut family's helpers: what they build round (0, 0, 0) lands at the world point."""

    def __init__(self, site, o):
        self.site, self.o = site, o

    def __enter__(self):
        p = self.site._piece
        self.saved = {k: p[k] for k in LISTS + ("meshes",)}
        for k in LISTS:
            p[k] = []
        p["meshes"] = _Meshes(self.site.rng)

    def __exit__(self, *exc):
        p, o = self.site._piece, self.o
        d = to_blender(o)
        for part, mesh in p["meshes"].items():
            dst = self.saved["meshes"][part]
            base = len(dst.verts)
            dst.verts.extend((v[0] + d[0], v[1] + d[1], v[2] + d[2]) for v in mesh.verts)
            dst.faces.extend([base + i for i in f] for f in mesh.faces)
            dst.uvs.extend(mesh.uvs)
            dst.mats.extend(mesh.mats)
            dst.smooth.extend(mesh.smooth)
        for k in ("walk", "colliders", "notWalkable"):
            for box in p[k]:
                box["centre"] = [box["centre"][i] + o[i] for i in range(3)]
        for k in ("lanterns", "lights", "goods"):
            for point in p[k]:
                point["position"] = [point["position"][i] + o[i] for i in range(3)]
        for k in LISTS:
            self.saved[k].extend(p[k])
            p[k] = self.saved[k]
        p["meshes"] = self.saved["meshes"]
        return False


class Corner(Court):
    def __init__(self, ground, seed=211):
        super().__init__(seed)
        self.g = ground
        self.anchors = {}
        self._o = None

    # -- pieces: written in world coordinates, moved to their origin at the end --------------------
    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._o = (wx, base, wz)
        self._piece = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base - ROOT_Y, 4), round(wz - CENTRE[1], 4)], "yaw": 0.0,
                       "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [],
                       "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        return self.parts

    def end_piece(self):
        o, p = self._o, self._piece
        d = to_blender(o)
        for mesh in p["meshes"].values():
            mesh.verts = [(v[0] - d[0], v[1] - d[1], v[2] - d[2]) for v in mesh.verts]
        for key in ("walk", "colliders", "notWalkable"):
            for box in p[key]:
                box["centre"] = [round(box["centre"][i] - o[i], 4) for i in range(3)]
        for key in ("lanterns", "lights", "goods"):
            for point in p[key]:
                point["position"] = [round(point["position"][i] - o[i], 4) for i in range(3)]
        self._piece = None

    def at(self, x, y, z):
        return _At(self, (x, y, z))

    def local(self, p):
        return [round(p[i] - self._o[i], 4) for i in range(3)]

    def anchor(self, name, position, yaw=0.0, **more):
        """A point a gameplay object takes, in its piece's frame (the builder reads the piece as it stands)."""
        self.anchors[name] = dict({"piece": self._piece["name"], "position": self.local(position), "yaw": yaw}, **more)

    @staticmethod
    def _box(name, centre, size, euler=(0.0, 0.0, 0.0)):
        return {"name": name, "centre": [round(c, 4) for c in centre], "size": [round(abs(c), 4) for c in size], "euler": [round(c, 3) for c in euler]}

    def collider(self, name, lo, hi, euler=(0.0, 0.0, 0.0), solid=True, block=None):
        """A box: a solid collider, and a Not Walkable volume grown by `block` (None: none)."""
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        size = [abs(hi[i] - lo[i]) for i in range(3)]
        if solid:
            self._piece["colliders"].append(self._box(name, mid, size, euler))
        if block is not None:
            self._piece["notWalkable"].append(self._box(name, mid, (size[0] + block, max(size[1], 1.2) + 0.6, size[2] + block), euler))

    def turned(self, name, centre, size, euler):
        self._piece["colliders"].append(self._box(name, centre, size, euler))

    def walk(self, name, lo, hi):
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        self._piece["walk"].append(self._box(name, mid, [hi[i] - lo[i] for i in range(3)]))

    def ramp(self, name, a, b, lo, hi, axis=0):
        """A walk box up a flight: from (along a[0], y a[1]) to (b[0], b[1]) on `axis`, across lo..hi on the other."""
        run, dy = b[0] - a[0], b[1] - a[1]
        angle = math.atan2(dy, abs(run))
        length = math.hypot(run, dy)
        mid_a, mid_y, mid_c = (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5 - 0.1 * math.cos(angle), (lo + hi) * 0.5
        if axis == 0:
            self._piece["walk"].append(self._box(name, (mid_a, mid_y, mid_c), (length, 0.2, hi - lo), (0.0, 0.0, math.degrees(math.atan(dy / run)))))
        else:
            self._piece["walk"].append(self._box(name, (mid_c, mid_y, mid_a), (hi - lo, 0.2, length), (math.degrees(math.atan(-dy / run)), 0.0, 0.0)))

    def light(self, name, x, y, z):
        self._piece["lights"].append({"name": name, "position": [x, y, z]})

    def lantern(self, name, x, y, z, out):
        self._piece["lanterns"].append({"name": name, "position": [x, y, z], "out": list(out)})

    # -- stone -------------------------------------------------------------------------------------
    def masonry(self, mesh, lo, hi, n=(0.3, 0.55), h=(0.18, 0.27)):
        """Rough rubble laid in courses filling a box: a plain core, faced with separate stones (the boss's house
        lays its hearth the same way; these are the cellar's bigger stones)."""
        rng = self.rng
        mesh.box([lo[i] + 0.05 for i in range(3)], [hi[i] - 0.05 for i in range(3)], 0, RUBBLE, mode="stone")
        along_x = (hi[0] - lo[0]) >= (hi[2] - lo[2])
        la, lb = (lo[0], hi[0]) if along_x else (lo[2], hi[2])
        ca, cb = (lo[2], hi[2]) if along_x else (lo[0], hi[0])
        y = lo[1]
        while hi[1] - y > 0.03:
            ch = rng.uniform(*h)
            if hi[1] - y - ch < 0.1:
                ch = hi[1] - y
            x = la
            while lb - x > 0.02:
                ln = rng.uniform(*n)
                if lb - x - ln < 0.16:
                    ln = lb - x
                c_along, c_across = x + ln * 0.5, (ca + cb) * 0.5
                size = (ln * 1.03, ch * 1.03, (cb - ca) * 1.03)
                centre = (c_along, y + ch * 0.5, c_across) if along_x else (c_across, y + ch * 0.5, c_along)
                mesh.stone(centre, size if along_x else (size[2], size[1], size[0]), yaw=0.0)
                x += ln
            y += ch

    # -- carpentry ---------------------------------------------------------------------------------
    def deck(self, mesh, x0, x1, z0, z1, top, along_z, thick=0.045, skip=None):
        """Planks laid along z (rows along x) or along x (rows along z). `skip(x, z)` leaves a plank's stretch out."""
        rng = self.rng
        a0, a1, b0, b1 = (x0, x1, z0, z1) if along_z else (z0, z1, x0, x1)
        for r0, r1 in mesh.rows(a0, a1, 0.16):
            for q0, q1 in mesh.pieces(b0, b1, 2.0, 3.6):
                m_r, m_q = (r0 + r1) * 0.5, (q0 + q1) * 0.5
                if skip and skip(*((m_r, m_q) if along_z else (m_q, m_r))):
                    continue
                y1 = top - rng.uniform(0.0, 0.005)
                if along_z:
                    mesh.box((r0 + 0.003, top - thick, q0 + 0.002), (r1 - 0.003, y1, q1 - 0.002), 2, WOOD)
                else:
                    mesh.box((q0 + 0.002, top - thick, r0 + 0.003), (q1 - 0.002, y1, r1 - 0.003), 0, WOOD)

    def pole(self, mesh, x, z, top, foot=None, radius=0.05, mat=FRAME, name=None, block=0.1):
        foot = self.g.at(x, z) if foot is None else foot
        mesh.log((x, foot - 0.35, z), (x + self.rng.uniform(-0.015, 0.015), top, z), radius, mat, sides=7, rings=4, wobble=0.008)
        if name:
            self.collider(name, (x - radius - 0.01, foot, z - radius - 0.01), (x + radius + 0.01, top, z + radius + 0.01), block=block)

    def board_roof(self, mesh, along, a0, a1, hi_c, hi_y, lo_c, lo_y, name=None, cut=None, lift=0.0, gaps=0.02):
        """Rough boards from a high edge (across = hi_c, underside hi_y) down to a low edge (lo_c, lo_y), in rows along
        `along` ('x' or 'z') from a0 to a1. `cut(row middle)` gives a stretch along the slope (from, to) left open."""
        rng = self.rng
        run, dy = lo_c - hi_c, lo_y - hi_y
        ln = math.hypot(run, dy)
        if along == "x":
            d, ridge = (0.0, dy / ln, run / ln), (1.0, 0.0, 0.0)
        else:
            d, ridge = (run / ln, dy / ln, 0.0), (0.0, 0.0, 1.0)
        n = cross(ridge, d)
        n = n if n[1] > 0 else [-c for c in n]
        for ra, rb in mesh.rows(a0, a1, 0.16):
            if rng.random() < gaps:
                continue
            mid = (ra + rb) * 0.5
            start = (mid, hi_y, hi_c) if along == "x" else (hi_c, hi_y, mid)
            end = ln + rng.uniform(-0.1, 0.05)
            hole = cut(mid) if cut else None
            for s0, s1 in ((0.0, hole[0]), (hole[1], end)) if hole else ((0.0, end),):
                if s1 - s0 < 0.1:
                    continue
                o = [start[k] + d[k] * (s0 + s1) * 0.5 + n[k] * (0.017 + lift + rng.uniform(0.0, 0.005)) for k in range(3)]
                mesh.framed(o, d, n, ridge, ((s1 - s0) * 0.5, 0.015, (rb - ra) * 0.5 - 0.003), 0, WOOD)
        if name:
            mid = (a0 + a1) * 0.5
            c_mid, y_mid = (hi_c + lo_c) * 0.5, (hi_y + lo_y) * 0.5 + 0.03
            if along == "x":
                self.turned(name, (mid, y_mid, c_mid), (a1 - a0, 0.14, ln), (math.degrees(math.atan(-dy / run)), 0.0, 0.0))
            else:
                self.turned(name, (c_mid, y_mid, mid), (ln, 0.14, a1 - a0), (0.0, 0.0, math.degrees(math.atan(dy / run))))
        return d, n, ln

    def rafters(self, mesh, along, at, hi_c, hi_y, lo_c, lo_y, radius=0.04, drop=0.05):
        for a in at:
            p0 = (a, hi_y - drop, hi_c) if along == "x" else (hi_c, hi_y - drop, a)
            p1 = (a, lo_y - drop, lo_c) if along == "x" else (lo_c, lo_y - drop, a)
            mesh.log(p0, p1, radius, FRAME, sides=6, rings=4, wobble=0.006)

    def weights(self, mesh, along, a0, a1, hi_c, hi_y, lo_c, lo_y, at=(0.3, 0.75), lift=0.09):
        """Bark poles lashed across the boards, parallel to the edges."""
        for t in at:
            c, y = hi_c + (lo_c - hi_c) * t, hi_y + (lo_y - hi_y) * t + lift
            p0 = (a0 - 0.12, y, c) if along == "x" else (c, y, a0 - 0.12)
            p1 = (a1 + 0.12, y + 0.01, c) if along == "x" else (c, y + 0.01, a1 + 0.12)
            mesh.log(p0, p1, 0.04, FRAME, sides=6, rings=5, wobble=0.012)
            for e in (p0, p1):
                s = 0.16 if e is p0 else -0.16
                q = (e[0] + s, e[1] - 0.02, e[2]) if along == "x" else (e[0], e[1] - 0.02, e[2] + s)
                mesh.box((q[0] - 0.035, q[1] - 0.06, q[2] - 0.035), (q[0] + 0.035, q[1] + 0.05, q[2] + 0.035), 1, ROPE)

    def plank_side(self, name, runs_x, line, out, a, b, foot, top, openings=(), rail=1.15):
        """A wall of upright planks on the inside of squared posts, its outer face on `line` (`out` +1 / -1 says which
        side is outside). `top` is a height or a function of the place along the wall; openings are (from, to, head)."""
        frame, walls, rng = self.parts["Frame"], self.parts["Walls"], self.rng
        top_at = top if callable(top) else (lambda t: top)
        openings = sorted(openings)

        def p(along, across, y):
            return (along, y, across) if runs_x else (across, y, along)

        centre, inner = line - out * POST * 0.5, line - out * POST
        for at in self.posts_for(a, b, [(o[0], o[1]) for o in openings], corners=True):
            frame.box(p(at - POST * 0.5, centre - POST * 0.5, foot - 0.3), p(at + POST * 0.5, centre + POST * 0.5, top_at(at) - 0.03), 1, FRAME)
        frame.beam(p(a, centre, top_at(a) - 0.08), p(b, centre, top_at(b) - 0.08), POST, 0.12, FRAME)
        marks = [a + 0.02] + [m for o in openings for m in (o[0], o[1])] + [b - 0.02]
        for i in range(len(marks) - 1):
            s0, s1 = marks[i], marks[i + 1]
            o = openings[i // 2] if i % 2 else None
            if s1 - s0 < 0.05:
                continue
            for r0, r1 in walls.rows(s0, s1, 0.15):
                t = top_at((r0 + r1) * 0.5) - 0.012
                y0 = o[2] if o else foot - rng.uniform(0.0, 0.04)
                if t - y0 < 0.06:
                    continue
                d = rng.uniform(0.0, 0.006)
                walls.box(p(r0 + 0.003, inner - out * (BOARD + d), y0), p(r1 - 0.003, inner - out * d, t), 1, WOOD)
            mid = line - out * WALL_BOX * 0.5
            hi = max(top_at(s0), top_at(s1))
            if o:
                frame.box(p(o[0] - 0.02, centre - 0.05, o[2]), p(o[1] + 0.02, centre + 0.05, o[2] + 0.1), 0 if runs_x else 2, FRAME)
                self.collider(name + "_Header", p(s0, mid - WALL_BOX * 0.5, o[2]), p(s1, mid + WALL_BOX * 0.5, hi))
                self.doors.append({"piece": self._piece["name"], "wall": name, "from": round(o[0], 3), "to": round(o[1], 3), "head": round(o[2] - foot, 3)})
            else:
                if rail:
                    frame.box(p(s0, inner, foot + rail), p(s1, inner + out * 0.07, foot + rail + 0.08), 0 if runs_x else 2, FRAME)
                # under a sloping top the box is cut into short ones: one box as high as the wall's high end stood
                # up to a metre over the roof at its low end, unseen
                cuts = max(1, int(math.ceil((s1 - s0) / 1.25))) if abs(top_at(s1) - top_at(s0)) > 0.1 else 1
                for k in range(cuts):
                    c0, c1 = s0 + (s1 - s0) * k / cuts, s0 + (s1 - s0) * (k + 1) / cuts
                    self.collider(name, p(c0 - 0.02, mid - WALL_BOX * 0.5, foot - 0.1), p(c1 + 0.02, mid + WALL_BOX * 0.5, max(top_at(c0), top_at(c1))))

    def bench(self, mesh, name, x0, x1, z0, z1, floor, top=0.44, block=0.1):
        """A plank on two short logs."""
        along_x = (x1 - x0) >= (z1 - z0)
        y = floor + top
        if along_x:
            for a, b in mesh.rows(z0, z1, 0.14):
                mesh.box((x0, y - 0.05, a + 0.003), (x1, y - self.rng.uniform(0.0, 0.006), b - 0.003), 0, WOOD)
            for x in (x0 + 0.25, x1 - 0.25):
                mesh.log((x, (floor + y - 0.05) * 0.5, z0 + 0.02), (x, (floor + y - 0.05) * 0.5, z1 - 0.02), (y - 0.05 - floor) * 0.5, FRAME, sides=8, rings=2, wobble=0.0)
        else:
            for a, b in mesh.rows(x0, x1, 0.14):
                mesh.box((a + 0.003, y - 0.05, z0), (b - 0.003, y - self.rng.uniform(0.0, 0.006), z1), 2, WOOD)
            for z in (z0 + 0.25, z1 - 0.25):
                mesh.log((x0 + 0.02, (floor + y - 0.05) * 0.5, z), (x1 - 0.02, (floor + y - 0.05) * 0.5, z), (y - 0.05 - floor) * 0.5, FRAME, sides=8, rings=2, wobble=0.0)
        if name:
            self.collider(name, (x0, floor, z0), (x1, y, z1), block=block)

    def table(self, mesh, name, x0, x1, z0, z1, floor, top=0.74, block=0.1):
        along_x = (x1 - x0) >= (z1 - z0)
        y = floor + top
        if along_x:
            for a, b in mesh.rows(z0, z1, 0.15):
                mesh.box((x0 + self.rng.uniform(-0.02, 0.02), y - 0.05, a + 0.003), (x1, y, b - 0.003), 0, WOOD)
        else:
            for a, b in mesh.rows(x0, x1, 0.15):
                mesh.box((a + 0.003, y - 0.05, z0 + self.rng.uniform(-0.02, 0.02)), (b - 0.003, y, z1), 2, WOOD)
        for x in (x0 + 0.1, x1 - 0.1):
            for z in (z0 + 0.08, z1 - 0.08):
                mesh.box((x - 0.04, floor - 0.02, z - 0.04), (x + 0.04, y - 0.05, z + 0.04), 1, FRAME)
        mesh.box((x0 + 0.1, y - 0.14, (z0 + z1) * 0.5 - 0.03), (x1 - 0.1, y - 0.06, (z0 + z1) * 0.5 + 0.03), 0, FRAME) if along_x else \
            mesh.box(((x0 + x1) * 0.5 - 0.03, y - 0.14, z0 + 0.08), ((x0 + x1) * 0.5 + 0.03, y - 0.06, z1 - 0.08), 2, FRAME)
        if name:
            self.collider(name, (x0, floor, z0), (x1, y, z1), block=block)

    def cask(self, name, x, z, floor, radius=0.29, height=0.82):
        with self.at(x, floor, z):
            self.barrel(self.parts["Furniture"], name, 0.0, 0.0, radius, height)

    def box_crate(self, name, x, z, floor, size=0.5, height=0.45, yaw=0.0):
        with self.at(x, floor, z):
            self.crate(name, 0.0, 0.0, size, height, yaw)

    def bag(self, x, z, floor, size=0.42):
        with self.at(x, floor, z):
            self.sack(0.0, 0.0, size)

    def jar(self, mesh, x, y, z, r, h, mat):
        mesh.log((x, y, z), (x, y + h * 0.75, z), r, mat, sides=7, rings=2, wobble=0.0)
        mesh.log((x, y + h * 0.75, z), (x, y + h, z), r * 0.6, mat, sides=7, rings=2, wobble=0.0)

    def open_leaf(self, hinge, along, out, width, height, name):
        """A heavy ledged door standing open against its wall: two of its planks are paler, replaced ones."""
        doors, iron = self.parts["Doors"], self.parts["Iron"]
        before = len(doors.mats)
        Compound.leaf(self, doors, iron, hinge, along, out, width, height, planks=5)
        faces_per_plank = (len(doors.mats) - before - 24) // 5 if len(doors.mats) - before > 24 else 0
        for k in (1, 3):   # the replaced planks
            for i in range(before + k * faces_per_plank, before + (k + 1) * faces_per_plank):
                doors.mats[i] = PALE
        mid = [hinge[k] + along[k] * width * 0.5 + out[k] * 0.03 for k in range(3)]
        yaw = math.degrees(math.atan2(along[0], along[2]))
        self.turned(name, (mid[0], hinge[1] + height * 0.5, mid[2]), (0.08, height, width), (0.0, yaw, 0.0))

    def canvas(self, corners, sag, seed_shift=0.0, n=7, patches=3):
        """A patched sheet between four corners (going round), sagging in the middle, its edges a little slack."""
        cloth, patch, rng = self.parts["Cloth"], self.parts["Patches"], self.rng
        a, b, c, d = corners
        grid = []
        for r in range(n):
            v = r / (n - 1)
            row = []
            for q in range(n):
                u = q / (n - 1)
                p = [(a[k] * (1 - u) + b[k] * u) * (1 - v) + (d[k] * (1 - u) + c[k] * u) * v for k in range(3)]
                belly = math.sin(math.pi * u) * math.sin(math.pi * v)
                edge = (math.sin(math.pi * u) * 0.25 if r in (0, n - 1) else 0.0) + (math.sin(math.pi * v) * 0.25 if q in (0, n - 1) else 0.0)
                p[1] -= sag * (belly + edge * 0.5) + 0.02 * math.sin(u * 9.0 + v * 7.0 + seed_shift)
                row.append(tuple(p))
            grid.append(row)
        cloth.sheet(grid, CLOTH)
        for _ in range(patches):   # patches sewn on: small sheets a finger above the cloth
            r, q = rng.randrange(1, n - 2), rng.randrange(1, n - 2)
            cell = [[tuple(grid[r + i][q + j][k] + (0.012 if k == 1 else 0.0) for k in range(3)) for j in (0, 1)] for i in (0, 1)]
            patch.sheet(cell, CLOTH)

    def hung_cloth(self, top_a, top_b, foot, name, bulge=0.05, rows=7, cols=7, thick=0.1):
        """A canvas side hanging from a line (two points) down to `foot`, ragged along the ground; a thin collider."""
        cloth, rng = self.parts["Cloth"], self.rng
        nx, nz = top_b[2] - top_a[2], -(top_b[0] - top_a[0])
        ln = math.hypot(nx, nz)
        nx, nz = nx / ln, nz / ln
        grid = []
        for r in range(rows):
            t = r / (rows - 1)
            row = []
            for c in range(cols):
                u = c / (cols - 1)
                x, y0, z = (top_a[k] + (top_b[k] - top_a[k]) * u for k in range(3))
                low = foot + 0.08 * math.sin(c * 1.9) + (0.12 if c in (2, 5) else 0.0)
                off = bulge * math.sin(c * 1.3 + r * 0.7) * t + rng.uniform(-0.006, 0.006)
                row.append((x + nx * off, y0 - 0.04 * math.sin(math.pi * u) - t * (y0 - low), z + nz * off))
            grid.append(row)
        cloth.sheet(grid, CLOTH)
        mid = [(top_a[k] + top_b[k]) * 0.5 for k in range(3)]
        length = math.hypot(top_b[0] - top_a[0], top_b[2] - top_a[2])
        top = min(top_a[1], top_b[1])
        yaw = math.degrees(math.atan2(top_b[0] - top_a[0], top_b[2] - top_a[2]))
        self.turned(name, (mid[0], (foot + top) * 0.5, mid[2]), (thick, top - foot, length), (0.0, yaw, 0.0))

    # -- the smoke den ------------------------------------------------------------------------------
    def den(self):
        x0, x1 = DEN_X
        z0, z1 = DEN_Z
        g = DEN_FLOOR - 0.02
        self.piece("Den", 40.0, 12.5, base=g)
        roof, yard, f, iron, leaf = (self.parts[n] for n in ("Roof", "Yard", "Furniture", "Iron", "Leaf"))
        lo_x, lo_y, hi_y = DEN_ROOF
        under = lambda x: hi_y + (lo_y - hi_y) * (x1 - x) / (x1 - lo_x)
        ra, rb = z0 - 0.1, z1 + 0.1
        self.board_roof(roof, "z", ra, rb, x1 - 0.02, hi_y, lo_x, lo_y, "Roof")
        self.rafters(roof, "z", (z0 + 0.05, 11.2, 12.4, 13.7, z1 - 0.05), x1 - 0.02, hi_y, lo_x + 0.1, under(lo_x + 0.1))
        self.weights(roof, "z", ra, rb, x1 - 0.02, hi_y, lo_x, lo_y)
        roof.box((x1 - 0.1, hi_y - 0.2, ra + 0.1), (x1, hi_y - 0.08, rb - 0.1), 2, FRAME)                 # the ledger on the wall
        roof.log((x0, under(x0) - 0.1, ra), (x0, under(x0) - 0.09, rb), 0.05, FRAME, sides=6, rings=6, wobble=0.01)   # the plate on the poles
        for i, (x, z) in enumerate(((x0, z0 + 0.05), (x0, 12.4), (x0, z1 - 0.05), (40.0, z0 + 0.05), (40.0, z1 - 0.05))):
            self.pole(yard, x, z, under(x) - (0.14 if x == x0 else 0.09), foot=g, radius=0.045, name="Pole_%d" % i)
        # canvas sides: west (its north third open), south, and the north side's east half
        self.hung_cloth((x0 - 0.04, under(x0) - 0.12, 10.0), (x0 - 0.04, under(x0) - 0.12, 13.5), g + 0.12, "Canvas_West")
        self.hung_cloth((x0, under(x0) - 0.1, z0 + 0.03), (x1 - 0.05, hi_y - 0.1, z0 + 0.03), g + 0.12, "Canvas_South")
        self.hung_cloth((40.35, under(40.35) - 0.1, z1 - 0.03), (x1 - 0.05, hi_y - 0.1, z1 - 0.03), g + 0.12, "Canvas_North")
        patch = self.parts["Patches"]
        for (px, pz, w, h, y) in ((x0 - 0.06, 11.0, 0.5, 0.4, 1.5), (x0 - 0.06, 12.6, 0.4, 0.55, 2.0)):
            patch.sheet([[(px, y + h, pz), (px, y + h, pz + w)], [(px, y, pz), (px, y, pz + w)]], CLOTH)
        for (px, pz, w, h, y) in ((38.9, z0 + 0.005, 0.55, 0.45, 1.3), (40.6, z0 + 0.005, 0.4, 0.5, 1.9)):
            patch.sheet([[(px, y + h, pz), (px + w, y + h, pz)], [(px, y, pz), (px + w, y, pz)]], CLOTH)
        # the brazier: an iron bowl on three legs, dull coals
        bx, bz = 40.3, 12.5
        iron.log((bx, g + 0.5, bz), (bx, g + 0.56, bz), 0.2, IRON, sides=10, rings=2, wobble=0.0)
        iron.log((bx, g + 0.56, bz), (bx, g + 0.68, bz), 0.3, IRON, sides=10, rings=2, wobble=0.0)
        for k in range(3):
            a = 2.0 * math.pi * k / 3 + 0.5
            iron.log((bx + 0.3 * math.cos(a), g - 0.03, bz + 0.3 * math.sin(a)), (bx + 0.16 * math.cos(a), g + 0.52, bz + 0.16 * math.sin(a)), 0.018, TAR, sides=5, rings=2, wobble=0.0)
        for k in range(5):
            a = self.rng.uniform(0.0, math.pi)
            f.log((bx - 0.16 * math.cos(a), g + 0.69 + k * 0.01, bz - 0.16 * math.sin(a)), (bx + 0.16 * math.cos(a), g + 0.71 + k * 0.012, bz + 0.16 * math.sin(a)), 0.035, TAR, sides=5, rings=2, wobble=0.0)
        self.collider("Brazier", (bx - 0.3, g, bz - 0.3), (bx + 0.3, g + 0.7, bz + 0.3), block=0.15)
        self.light("DenBrazier", bx, g + 1.05, bz)
        # seats, the seller's corner, leaf drying under the roof
        self.bench(f, "Bench_South", 38.5, 40.5, 10.25, 10.65, g)
        self.bench(f, "Bench_East", 41.45, 41.85, 10.5, 12.1, g)
        f.log((38.9, g + 0.2, 12.0), (38.92, g + 0.21, 13.2), 0.2, FRAME, sides=9, rings=4, wobble=0.012)
        self.collider("LogSeat", (38.7, g, 12.0), (39.1, g + 0.4, 13.2), block=0.12)
        self.box_crate("Crate_A", 41.4, 14.5, g, 0.55, 0.5, 6.0)
        self.box_crate("Crate_B", 40.75, 14.62, g, 0.45, 0.4, -12.0)
        for i, (jx, jz, r, h, mat) in enumerate(((41.3, 14.42, 0.07, 0.22, TAR), (41.52, 14.6, 0.06, 0.16, PALE), (40.75, 14.6, 0.08, 0.2, RUBBLE))):
            self.jar(f, jx, g + (0.5 if i < 2 else 0.4), jz, r, h, mat)
        for i in range(6):
            x = 40.5 + i * 0.22 + self.rng.uniform(-0.03, 0.03)
            Compound.bunch(self, leaf, x, under(x) - 0.1, 13.7 + self.rng.uniform(-0.03, 0.03))
        self.end_piece()

    # -- the cellar: the bank's wall, the passage, the room under the hall ----------------------------
    def cellar(self):
        self.piece("Cellar", 48.5, 12.75, base=CELLAR_FLOOR)
        mas, steps, floor, frame, ceil = (self.parts[n] for n in ("Masonry", "Steps", "Floor", "Frame", "Ceiling"))
        ax0, ax1, a_top = WALL_A
        if abs(PORCH[0] - ax0) > 1e-6 or not a_top - 0.1 <= _BOSS["PORCH_SKIRT_FOOT"] <= a_top:
            raise RuntimeError("the boss's porch (west edge x %.2f, skirt foot y %.2f) must stand on the den's back wall (west face x %.2f, top y %.2f)"
                               % (PORCH[0], _BOSS["PORCH_SKIRT_FOOT"], ax0, a_top))
        pz0, pz1 = PASSAGE_Z
        wz0, wz1 = PASSAGE_WALLS
        s2x0, s2x1, s2_ceil, s2_top = S2
        rx0, rx1, rz0, rz1 = ROOM
        low = DEN_FLOOR - 0.3

        def wall(name, lo, hi):
            self.masonry(mas, lo, hi)
            self.collider(name, lo, hi)

        # the den's back wall, the door's frame in it
        wall("WallA_South", (ax0, low, DEN_Z[0]), (ax1, a_top, pz0))
        wall("WallA_North", (ax0, low, pz1), (ax1, a_top, DEN_Z[1]))
        wall("WallA_Lintel", (ax0, S1_CEIL + 0.18, pz0), (ax1, a_top, pz1))
        frame.box((ax0 - 0.05, S1_CEIL, pz0 - 0.15), (ax0 + 0.15, S1_CEIL + 0.18, pz1 + 0.15), 2, FRAME)
        for z in (pz0 - 0.04, pz1 + 0.04):
            frame.box((ax0 - 0.03, DEN_FLOOR - 0.1, z - 0.05), (ax0 + 0.13, S1_CEIL, z + 0.05), 1, FRAME)
        for a, b in ceil.rows(ax0 + 0.15, ax1, 0.16):
            ceil.box((a + 0.003, S1_CEIL + 0.14, pz0 - 0.04), (b - 0.003, S1_CEIL + 0.18, pz1 + 0.04), 2, WOOD)
        self.anchor("denDoor", (ax0 + 0.08, DEN_FLOOR, pz0 + 0.03), 270.0, scaleY=DOOR_SCALE_Y, opening=[pz0, pz1, DEN_DOOR_H])
        # the passage's floor: flat inside the door, stone steps up the bank, flat to the room
        sx, count, rise, going = STEPS
        floor.box((ax0 - 0.05, low, pz0 - 0.02), (sx, DEN_FLOOR, pz1 + 0.02), 0, EARTH, mode="stone")
        self.walk("Passage_Low", (ax0, DEN_FLOOR - 0.2, pz0), (sx, DEN_FLOOR, pz1))
        for i in range(1, count + 1):
            y = DEN_FLOOR + rise * i
            a, b = sx + going * (i - 1), sx + going * i
            steps.box((a - 0.01, y - rise - 0.12, pz0 - 0.02), (b + 0.02, y, pz1 + 0.02), 2, RUBBLE, mode="stone", skip=((1, 0),))
        end = sx + going * count
        # the walk runs through the steps' noses (the stone has no collider): from the first nose to the last, the
        # top step being level floor. One rise lower, feet sank up to 12 cm into the stone.
        self.ramp("Passage_Steps", (sx, DEN_FLOOR + rise), (end - going, CELLAR_FLOOR), pz0, pz1)
        floor.box((end, CELLAR_FLOOR - 0.3, pz0 - 0.02), (rx0 + 0.05, CELLAR_FLOOR, pz1 + 0.02), 0, EARTH, mode="stone")
        self.walk("Passage_High", (end - going, CELLAR_FLOOR - 0.2, pz0), (rx0, CELLAR_FLOOR, pz1))
        # its side walls and ceilings: under the bank (S2, capped with rubble), under the porch and the sill (S3)
        west_face = rx0 - ROOM_WALL
        for tag, a, b in (("South", wz0, pz0), ("North", pz1, wz1)):
            wall("S2_%s" % tag, (s2x0, DEN_FLOOR - 0.2, a), (s2x1, s2_top, b))
            wall("S3_%s" % tag, (s2x1, DEN_FLOOR + 0.5, a), (west_face, ROOM_TOP, b))
        wall("S2_Header", (s2x0, a_top - 0.05, pz0), (s2x0 + 0.15, s2_ceil + 0.04, pz1))
        for a, b in ceil.rows(s2x0 + 0.15, s2x1, 0.16):
            ceil.box((a + 0.003, s2_ceil, pz0 - 0.04), (b - 0.003, s2_ceil + 0.04, pz1 + 0.04), 2, WOOD)
        for x in (s2x0 + 0.5, s2x1 - 0.4):
            frame.box((x - 0.07, s2_ceil - 0.14, pz0 - 0.06), (x + 0.07, s2_ceil, pz1 + 0.06), 2, FRAME)
        wall("S2_Cap", (s2x0 + 0.15, s2_ceil + 0.04, pz0), (s2x1, s2_top, pz1))
        wall("S3_Header", (s2x1 - 0.12, s2_top, pz0), (s2x1, HALL_FLOOR - 0.1, pz1))
        for a, b in ceil.rows(s2x1, rx0, 0.16):
            ceil.box((a + 0.003, S3_CEIL, pz0 - 0.04), (b - 0.003, S3_CEIL + 0.04, pz1 + 0.04), 2, WOOD)
        for x in (s2x1 + 0.5, west_face + 0.1, rx0 - 0.1):
            frame.box((x - 0.07, S3_CEIL - 0.08, pz0 - 0.06), (x + 0.07, S3_CEIL, pz1 + 0.06), 2, FRAME)   # 1.97 m clear: at 1.93 a bake can shut the way
        # the room: rubble walls up to the hall's floor, packed earth
        t = ROOM_WALL
        wall("Room_West_S", (rx0 - t, CELLAR_FLOOR - 0.3, rz0 - t), (rx0, ROOM_TOP, pz0))
        wall("Room_West_N", (rx0 - t, CELLAR_FLOOR - 0.3, pz1), (rx0, ROOM_TOP, rz1 + t))
        wall("Room_East", (rx1, CELLAR_FLOOR - 0.3, rz0 - t), (rx1 + t, ROOM_TOP, rz1 + t))
        wall("Room_South", (rx0, CELLAR_FLOOR - 0.3, rz0 - t), (rx1, ROOM_TOP, rz0))
        wall("Room_North", (rx0, CELLAR_FLOOR - 0.3, rz1), (rx1, ROOM_TOP, rz1 + t))
        floor.box((rx0 - 0.1, CELLAR_FLOOR - 0.3, rz0 - 0.1), (rx1 + 0.1, CELLAR_FLOOR, rz1 + 0.1), 0, EARTH, mode="stone")
        self.walk("Room_Walk", (rx0, CELLAR_FLOOR - 0.2, rz0), (rx1, CELLAR_FLOOR, rz1))
        # the ceiling: joists under the hall's boards (the hall's floor is whole: the cellar is reached from the den only)
        boards_y = HALL_FLOOR - 0.09
        self.deck(ceil, rx0, rx1, rz0, rz1, boards_y + 0.04, False, thick=0.04)
        for x in (rx0 + 0.45, 47.19, 47.85, 48.45, 49.05, 49.65, 50.31):
            frame.box((x - 0.06, ROOM_CEIL, rz0), (x + 0.06, boards_y, rz1), 2, FRAME)
        # stores: casks along the north wall, crates in the corner, sacks along the south wall
        self.cask("Cask_A", rx0 + 0.6, rz1 - 0.4, CELLAR_FLOOR, 0.3, 0.86)
        self.cask("Cask_B", rx0 + 1.3, rz1 - 0.38, CELLAR_FLOOR)
        self.cask("Cask_C", rx0 + 1.95, rz1 - 0.42, CELLAR_FLOOR, 0.27, 0.76)
        self.box_crate("Crate_A", rx1 - 0.42, rz1 - 0.42, CELLAR_FLOOR, 0.62, 0.55, 4.0)
        self.box_crate("Crate_B", rx0 + 2.75, rz1 - 0.4, CELLAR_FLOOR, 0.5, 0.45, -9.0)
        self.box_crate("Crate_C", rx1 - 0.45, rz1 - 0.44, CELLAR_FLOOR + 0.55, 0.45, 0.4, 20.0)
        self.box_crate("Crate_D", rx0 + 0.45, rz0 + 0.33, CELLAR_FLOOR, 0.5, 0.42, 3.0)
        for x in (47.95, 48.6, 49.25):
            self.bag(x, rz0 + 0.3, CELLAR_FLOOR)
        self.lantern("CellarLantern", rx1 - 0.5, CELLAR_FLOOR + 1.62, rz1 - 0.12, (0.0, 0.0, -1.0))
        frame.box((rx1 - 0.52, CELLAR_FLOOR + 1.7, rz1 - 0.3), (rx1 - 0.48, CELLAR_FLOOR + 1.73, rz1), 2, FRAME)
        self.anchors["restricted"] = {"piece": "Cellar", "centre": self.local(((RESTRICTED[0] + RESTRICTED[1]) * 0.5, (RESTRICTED[4] + RESTRICTED[5]) * 0.5, (RESTRICTED[2] + RESTRICTED[3]) * 0.5)),
                                      "size": [RESTRICTED[1] - RESTRICTED[0], RESTRICTED[5] - RESTRICTED[4], RESTRICTED[3] - RESTRICTED[2]]}
        self.end_piece()
        g = self.g.at(41.25, 16.5)
        self.piece("LandingCasks", 41.25, 16.5, base=g)
        for i, (x, z) in enumerate(LANDING_CASKS):
            self.cask("Cask_%d" % i, x, z, self.g.at(x, z) - 0.02, 0.3 - i * 0.03, 0.86 - i * 0.08)
        self.end_piece()

    # -- the long room and its porch ---------------------------------------------------------------
    def long_room(self):
        x0, x1, z0, z1 = LONG
        fl = LONG_FLOOR
        self.piece("LongRoom", (x0 + x1) * 0.5, (z0 + z1) * 0.5, base=fl)
        mas, floor, roof, frame, f = (self.parts[n] for n in ("Masonry", "Floor", "Roof", "Frame", "Furniture"))
        under = lambda z: LONG_ROOF[0] + (LONG_ROOF[1] - LONG_ROOF[0]) * (z - z0) / (z1 - z0)
        g = self.g.low(x0, x1, z0, z1) - 0.25
        sill = fl - 0.04
        for lo, hi in (((x0, g, z0), (x1, sill, z0 + 0.32)), ((x0, g, z1 - 0.32), (x1, sill, z1)),
                       ((x0, g, z0 + 0.32), (x0 + 0.32, sill, z1 - 0.32)), ((x1 - 0.32, g, z0 + 0.32), (x1, sill, z1 - 0.32))):
            self.masonry(mas, lo, hi, n=(0.28, 0.5), h=(0.16, 0.24))
        self.deck(floor, x0 + 0.1, x1 - 0.1, z0 + 0.1, z1 - 0.1, fl, False)
        self.walk("Floor_Walk", (x0 + 0.05, fl - 0.2, z0 + 0.05), (x1 - 0.05, fl, z1 - 0.05))
        self.plank_side("Wall_South", True, z0, -1, x0, x1, fl, under(z0))
        self.plank_side("Wall_North", True, z1, 1, x0, x1, fl, under(z1))
        self.plank_side("Wall_West", False, x0, -1, z0, z1, fl, under)
        self.plank_side("Wall_East", False, x1, 1, z0, z1, fl, under, [(LONG_DOOR[0], LONG_DOOR[1], fl + LONG_DOOR[2])])
        # the roof: one pitch, low at the palisade, two courses of boards, a hole for the chimney
        cx0, cx1, cz0, cz1, c_top = CHIMNEY
        hi_c, lo_c, joint = z1 + 0.35, z0 - 0.12, 13.2
        cos = math.cos(math.atan((LONG_ROOF[1] - LONG_ROOF[0]) / (z1 - z0)))
        cut = lambda x: ((hi_c - cz1 - 0.04) / cos, (hi_c - cz0 + 0.04) / cos) if cx0 - 0.1 < x < cx1 + 0.1 else None
        self.board_roof(roof, "x", x0 - 0.3, x1 + 0.3, joint + 0.1, under(joint + 0.1), lo_c, under(lo_c))
        self.board_roof(roof, "x", x0 - 0.3, x1 + 0.3, hi_c, under(hi_c), joint - 0.1, under(joint - 0.1), cut=cut, lift=0.035)
        self.rafters(roof, "x", (x0 + 0.1, 23.2, 24.4, 25.6, 26.8, x1 - 0.1), z1 + 0.25, under(z1 + 0.25), z0, under(z0))
        self.weights(roof, "x", x0 - 0.3, x1 + 0.3, hi_c, under(hi_c), lo_c, under(lo_c), at=(0.12, 0.42, 0.62, 0.9), lift=0.12)
        mid_z = (hi_c + lo_c) * 0.5
        self.turned("Roof", ((x0 + x1) * 0.5, under(mid_z) + 0.04, mid_z), (x1 - x0 + 0.6, 0.16, (hi_c - lo_c) / cos),
                    (-math.degrees(math.atan((LONG_ROOF[1] - LONG_ROOF[0]) / (z1 - z0))), 0.0, 0.0))
        frame.box((x0 + POST, under(13.25) - 0.26, 13.17), (x1 - POST, under(13.25) - 0.1, 13.33), 0, FRAME)   # a tie beam under the rafters
        # the hearth against the west wall, its chimney through the roof
        hx0, hx1, hz0, hz1 = HEARTH
        hearth = self.parts["Hearth"]
        self.masonry(hearth, (hx0, fl - 0.02, hz0), (hx1, fl + 0.34, hz1), n=(0.25, 0.42), h=(0.15, 0.2))
        for a, b in ((hz0, hz0 + 0.3), (hz1 - 0.3, hz1)):
            self.masonry(hearth, (hx0, fl + 0.34, a), (hx1 - 0.15, fl + 1.3, b), n=(0.25, 0.42), h=(0.15, 0.22))
        self.masonry(hearth, (hx0, fl + 0.34, hz0 + 0.3), (hx0 + 0.16, fl + 1.3, hz1 - 0.3), n=(0.25, 0.42), h=(0.15, 0.22))
        frame.box((hx1 - 0.36, fl + 1.3, hz0 - 0.05), (hx1 - 0.16, fl + 1.46, hz1 + 0.05), 2, FRAME)
        self.masonry(hearth, (hx0, fl + 1.3, hz0), (hx1 - 0.36, fl + 1.46, hz1), n=(0.25, 0.42), h=(0.16, 0.16))
        self.masonry(hearth, (cx0 - 0.04, fl + 1.46, cz0 - 0.2), (cx1 + 0.04, fl + 1.9, cz1 + 0.2), n=(0.25, 0.42), h=(0.15, 0.22))
        self.masonry(hearth, (cx0, fl + 1.9, cz0), (cx1, c_top, cz1), n=(0.25, 0.4), h=(0.16, 0.24))
        self.collider("Hearth", (hx0, fl, hz0), (hx1, fl + 1.46, hz1), block=0.1)
        self.collider("Chimney", (cx0, fl + 1.46, cz0), (cx1, c_top, cz1))
        hz = (hz0 + hz1) * 0.5
        for k in range(3):
            a = self.rng.uniform(-0.3, 0.3)
            hearth.log((hx0 + 0.36, fl + 0.39 + k * 0.03, hz - 0.28 + a * 0.2), (hx0 + 0.42, fl + 0.41 + k * 0.03, hz + 0.28 + a * 0.2), 0.045, TAR, sides=5, rings=2, wobble=0.0)
        self.light("HearthFire", hx0 + 0.5, fl + 0.8, hz)
        # three bunks with their heads to the palisade wall, a table and two benches, the gang's stores at the north end
        head = z0 + POST + BOARD + 1.0
        for i, x in enumerate(BUNKS):
            with self.at(x, fl, head):
                self.pallet("Bunk_%d" % i, 0.0, 0.0, along_z=True)
            f.box((x - 0.42, fl, z0 + POST + BOARD + 0.02), (x + 0.42, fl + 0.55, z0 + POST + BOARD + 0.06), 0, WOOD)   # a head board
        self.table(f, "Table", 24.8, 26.4, 12.9, 13.7, fl)
        self.bench(f, "Bench_A", 24.9, 26.3, 12.42, 12.72, fl)
        self.bench(f, "Bench_B", 24.9, 26.3, 13.88, 14.18, fl)
        f.log((25.3, fl + 0.74, 13.2), (25.3, fl + 0.86, 13.2), 0.05, TAR, sides=7, rings=2, wobble=0.0)   # a mug
        self.jar(f, 25.9, fl + 0.74, 13.4, 0.07, 0.24, TAR)
        nx, nz = x0 + POST + BOARD, z1 - POST - BOARD
        self.cask("Cask", nx + 0.45, nz - 0.45, fl, 0.3, 0.86)
        self.box_crate("Crate_A", nx + 1.25, nz - 0.4, fl, 0.6, 0.5, 5.0)
        self.box_crate("Crate_B", nx + 1.95, nz - 0.36, fl, 0.5, 0.42, -8.0)
        self.box_crate("Crate_C", nx + 1.3, nz - 0.4, fl + 0.5, 0.45, 0.38, 24.0)
        for x, z in ((x1 - 0.75, nz - 0.4), (x1 - 1.3, nz - 0.36), (x1 - 0.7, nz - 0.95)):
            self.bag(x, z, fl)
        wz = z1 - POST - BOARD   # a peg rail on the north wall
        frame.box((24.6, fl + 1.6, wz - 0.03), (25.9, fl + 1.68, wz), 0, FRAME)
        for x in (24.75, 25.05, 25.4, 25.75):
            frame.box((x - 0.012, fl + 1.62, wz - 0.1), (x + 0.012, fl + 1.645, wz - 0.03), 2, FRAME)
        for name, (x, z, yaw) in (("silasNight", SILAS_NIGHT), ("cassiusNight", CASSIUS_NIGHT)):
            self.anchor(name, (x, fl, z), yaw)
        self.end_piece()

        px0, px1, pz0, pz1 = LONG_PORCH
        hi_y, lo_x, lo_y = PORCH_ROOF
        self.piece("LongRoomPorch", (px0 + px1) * 0.5, (pz0 + pz1) * 0.5)
        porch, deck, f = self.parts["Porch"], self.parts["Deck"], self.parts["Furniture"]
        self.deck(deck, px0 + 0.02, px1, pz0, pz1, PORCH_DECK, False)
        for z in (pz0 + 0.1, 12.1, 14.5, pz1 - 0.1):
            deck.box((px0 + 0.03, PORCH_DECK - 0.2, z - 0.07), (px1 - 0.03, PORCH_DECK - 0.045, z + 0.07), 0, FRAME)
            for x in (px0 + 0.5, px1 - 0.25):
                deck.log((x, self.g.at(x, z) - 0.3, z), (x, PORCH_DECK - 0.2, z), 0.08, FRAME, sides=7, rings=2, wobble=0.0)
        deck.box((px1 - 0.02, self.g.at(px1, 13.0) - 0.3, pz0), (px1 + 0.02, PORCH_DECK - 0.05, pz1), 2, WOOD)       # a skirt board along the front
        self.walk("Porch_Walk", (px0, PORCH_DECK - 0.2, pz0), (px1, PORCH_DECK, pz1))
        deck.box((px1 + 0.02, self.g.at(px1 + 0.2, 13.3) - 0.2, LONG_DOOR[0] - 0.4), (px1 + 0.36, PORCH_DECK - 0.14, LONG_DOOR[1] + 0.4), 2, FRAME)   # a step log
        under = lambda x: hi_y + (lo_y - hi_y) * (x - px0) / (lo_x - px0)
        self.board_roof(porch, "z", pz0 - 0.15, pz1 + 0.15, px0 + 0.02, hi_y, lo_x, lo_y, "Porch_Roof")
        self.rafters(porch, "z", PORCH_POSTS + (11.0, 13.3, 15.7), px0 + 0.02, hi_y, lo_x - 0.1, under(lo_x - 0.1))
        self.weights(porch, "z", pz0 - 0.15, pz1 + 0.15, px0 + 0.02, hi_y, lo_x, lo_y)
        porch.box((px0 + 0.01, hi_y - 0.2, pz0), (px0 + 0.09, hi_y - 0.08, pz1), 2, FRAME)
        post_x = px1 - 0.1
        porch.log((post_x, under(post_x) - 0.1, pz0 - 0.2), (post_x, under(post_x) - 0.09, pz1 + 0.2), 0.055, FRAME, sides=7, rings=6, wobble=0.01)
        for i, z in enumerate(PORCH_POSTS):
            self.pole(porch, post_x, z, under(post_x) - 0.14, radius=0.065, name="Post_%d" % i)
        lz = PORCH_POSTS[1]
        self.parts["Iron"].box((post_x, 2.42, lz - 0.01), (post_x + 0.3, 2.45, lz + 0.01), 0, IRON, mode="iron")
        self.lantern("PorchLantern", post_x + 0.26, 2.38, lz, (1.0, 0.0, 0.0))
        self.bench(f, "Bench", px0 + 0.1, px0 + 0.45, 14.75, 16.55, PORCH_DECK)
        self.cask("Cask", px0 + 0.42, 10.6, PORCH_DECK, 0.28, 0.8)
        self.end_piece()

    # -- the canvas corners ------------------------------------------------------------------------
    def card_corner(self):
        x0, x1, z0, z1 = CARD
        ya, yb = CARD_Y
        mx, mz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        g = self.g.at(mx - 0.25, mz) - 0.02
        self.piece("CardCorner", mx, mz, base=g)
        yard, f = self.parts["Yard"], self.parts["Furniture"]
        for i, (x, z, top) in enumerate(((x0, z0, ya), (x0, z1, ya), (x1, z0, yb), (x1, z1, yb))):
            self.pole(yard, x, z, top + 0.12, radius=0.045, name="Pole_%d" % i)
        self.canvas(((x0, ya, z0), (x1, yb, z0), (x1, yb, z1), (x0, ya, z1)), 0.2, 0.7)
        for x, z, top in ((x0, z0, ya), (x0, z1, ya), (x1, z0, yb), (x1, z1, yb)):
            yard.box((x - 0.055, top - 0.03, z - 0.055), (x + 0.055, top + 0.05, z + 0.055), 1, ROPE)
        self.table(f, "Table", mx - 0.45, mx + 0.45, mz - 0.45, mz + 0.45, g, 0.72)
        self.bench(f, "Bench_A", mx - 0.6, mx + 0.6, mz - 0.95, mz - 0.65, g)
        self.bench(f, "Bench_B", mx - 0.6, mx + 0.6, mz + 0.65, mz + 0.95, g)
        for k in range(4):   # a few cards and a mug on the table
            f.box((mx - 0.2 + k * 0.09, g + 0.72, mz - 0.1 + k * 0.03), (mx - 0.14 + k * 0.09, g + 0.724, mz - 0.01 + k * 0.03), 2, PALE)
        f.log((mx + 0.25, g + 0.72, mz + 0.2), (mx + 0.25, g + 0.83, mz + 0.2), 0.045, TAR, sides=7, rings=2, wobble=0.0)
        self.end_piece()

    def tally_corner(self):
        x0, x1, z0, z1 = TALLY
        ya, yb = TALLY_Y
        mx, mz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        g = self.g.at(mx, mz) - 0.02
        self.piece("TallyCorner", mx, mz, base=g)
        yard, f, iron = self.parts["Yard"], self.parts["Furniture"], self.parts["Iron"]
        for i, (x, z, top) in enumerate(((x0, z0, ya), (x0, z1, ya), (x1, z0, yb), (x1, z1, yb))):
            self.pole(yard, x, z, top + 0.12, radius=0.045, name="Pole_%d" % i)
            yard.box((x - 0.055, top - 0.03, z - 0.055), (x + 0.055, top + 0.05, z + 0.055), 1, ROPE)
        self.canvas(((x0, ya, z0), (x1, yb, z0), (x1, yb, z1), (x0, ya, z1)), 0.18, 2.1, patches=4)
        # the tally board on the west side, the table with the cash box, a stool, a cask
        bz0, bz1 = z1 - 1.3, z1 - 0.1
        for z in (bz0 + 0.08, bz1 - 0.08):
            yard.box((x0 + 0.02, g - 0.3, z - 0.04), (x0 + 0.1, g + 1.95, z + 0.04), 1, FRAME)
        for a, b in yard.rows(g + 0.85, g + 1.9, 0.16):
            yard.box((x0 + 0.1, a + 0.003, bz0), (x0 + 0.13, b - 0.003, bz1), 2, WOOD)
        for k in range(9):   # tally marks: chalk strokes
            yard.box((x0 + 0.13, g + 1.5 - (k // 5) * 0.25, bz0 + 0.15 + (k % 5) * 0.07), (x0 + 0.133, g + 1.68 - (k // 5) * 0.25, bz0 + 0.165 + (k % 5) * 0.07), 1, PALE)
        self.collider("Board", (x0, g, bz0), (x0 + 0.14, g + 1.95, bz1), block=0.1)
        tx0, tx1, tz0, tz1 = mx - 0.35, mx + 0.75, z1 - 0.85, z1 - 0.3
        self.table(f, "Table", tx0, tx1, tz0, tz1, g, 0.74)
        cx, cz = tx0 + 0.3, (tz0 + tz1) * 0.5
        f.box((cx - 0.17, g + 0.74, cz - 0.12), (cx + 0.17, g + 0.94, cz + 0.12), 0, FRAME)   # the cash box, iron-bound
        for x in (cx - 0.1, cx + 0.1):
            iron.box((x - 0.015, g + 0.74, cz - 0.125), (x + 0.015, g + 0.945, cz + 0.125), 2, IRON, mode="iron")
        f.log((mx + 0.2, g - 0.03, tz0 - 0.4), (mx + 0.21, g + 0.42, tz0 - 0.4), 0.17, FRAME, sides=9, rings=2, wobble=0.0)   # the stool
        self.collider("Stool", (mx + 0.03, g, tz0 - 0.57), (mx + 0.37, g + 0.42, tz0 - 0.23), block=0.1)
        self.cask("Cask", x1 - 0.4, z1 - 0.45, g, 0.26, 0.74)
        self.end_piece()

    # -- the enforcers' row ------------------------------------------------------------------------
    def ketch_room(self):
        mx, mz, hc, hr = KETCH
        g = self.g.at(mx, mz) - 0.02
        self.piece("KetchRoom", mx, mz, base=g)
        h = House("x", hc, hr)
        with self.at(mx, g, mz):
            self.shell(h, side_doors=[(-1, KETCH_DOOR[0] - mx, KETCH_DOOR[1] - mx)])
            self.roof(h)
            back = hc - POST - BOARD
            self.crate("CrateTable", hr - POST - BOARD - 0.35, back - 0.35, 0.5, 0.46)
            self.sack(hr - 0.5, back - 1.0)
            self.straw((-0.2, -0.9), (1.0, 0.3), 2)
            f = self.parts["Furniture"]
            wx = -hr + POST + BOARD   # his shelf, on the west wall
            f.box((wx, 1.3, -0.6), (wx + 0.22, 1.33, 0.3), 2, WOOD)
            for z in (-0.5, 0.2):
                f.box((wx, 1.15, z - 0.015), (wx + 0.2, 1.3, z + 0.015), 0, FRAME)
        wx = mx - hr + POST + BOARD
        self.anchor("ketchShelf", (wx + 0.11, g + 1.33, mz - 0.15))
        self.anchor("ketchBed", (wx + 0.62, g + 0.02, mz + 0.5), 270.0)   # along the west wall, its approach on the room side
        self.open_leaf((KETCH_DOOR[1] + 0.04, g + 0.02, mz - hc - 0.03), (1.0, 0.0, 0.0), (0.0, 0.0, -1.0), 0.98, 2.05, "DoorLeaf")
        self.end_piece()

    def twin_hut(self):
        mx, mz, hc, hr = TWIN
        fl = TWIN_FLOOR
        front, deck_y, roof_y = TWIN_PORCH
        self.piece("TwinHut", mx, mz, base=fl)
        h = House("x", hc, hr)
        with self.at(mx, fl, mz):
            self.shell(h, side_doors=[(-1, a - mx, b - mx) for a, b in TWIN_DOORS])
            self.roof(h)
            self.wall(h, "Partition", "c", 0.0, 1, plain=True)
            back = hc - POST - BOARD - 0.45
            for i, x in enumerate((-1.6, 1.6)):
                self.pallet("Pallet_%d" % i, x, back, along_z=False)
                self.sack(x + (1.15 if x < 0 else -1.15), back + 0.05)
                self.crate("Crate_%d" % i, x + (-1.2 if x < 0 else 1.2), back - 0.05, 0.5, 0.45, 6.0)
        mas, floor, porch, deck = (self.parts[n] for n in ("Masonry", "Floor", "Porch", "Deck"))
        x0, x1, z0, z1 = mx - hr, mx + hr, mz - hc, mz + hc
        sill = fl - 0.04
        for lo, hi in (((x0, 0, z0), (x1, sill, z0 + 0.3)), ((x0, 0, z1 - 0.3), (x1, sill, z1)),
                       ((x0, 0, z0 + 0.3), (x0 + 0.3, sill, z1 - 0.3)), ((x1 - 0.3, 0, z0 + 0.3), (x1, sill, z1 - 0.3))):
            g = self.g.low(lo[0], hi[0], lo[2], hi[2]) - 0.25
            self.masonry(mas, (lo[0], g, lo[2]), hi, n=(0.28, 0.5), h=(0.16, 0.24))
        self.deck(floor, x0 + 0.1, x1 - 0.1, z0 + 0.1, z1 - 0.1, fl, False)
        self.walk("Floor_Walk", (x0 + 0.05, fl - 0.2, z0 + 0.05), (x1 - 0.05, fl, z1 - 0.05))
        # the porch along the front: a deck on short posts, a lean-to on three poles, a flight of steps before each door
        self.deck(deck, x0, x1, front, z0 - 0.01, deck_y, True)
        for x in (x0 + 0.1, mx, x1 - 0.1):
            deck.box((x - 0.07, deck_y - 0.2, front + 0.03), (x + 0.07, deck_y - 0.045, z0 - 0.03), 2, FRAME)
        for z in (front + 0.1,):
            for x in (x0 + 0.1, mx - 1.6, mx, mx + 1.6, x1 - 0.1):
                deck.log((x, self.g.at(x, z) - 0.3, z), (x, deck_y - 0.2, z), 0.08, FRAME, sides=7, rings=2, wobble=0.0)
        for a, b in deck.rows(x0, x1, 0.16):   # boards closing the front under the deck
            deck.box((a + 0.004, self.g.at((a + b) * 0.5, front) - 0.15, front - 0.03), (b - 0.004, deck_y - 0.05, front), 1, WOOD)
        self.walk("Porch_Walk", (x0, deck_y - 0.2, front), (x1, deck_y, z0))
        wall_y = fl + EAVE - 0.14
        self.board_roof(porch, "x", x0 - 0.1, x1 + 0.1, z0 - 0.02, wall_y, front - 0.3, roof_y - 0.06, "Porch_Roof")
        self.rafters(porch, "x", (x0 + 0.1, mx - 1.6, mx, mx + 1.6, x1 - 0.1), z0 - 0.02, wall_y, front - 0.2, roof_y - 0.04)
        porch.log((x0 - 0.15, roof_y - 0.1, front + 0.1), (x1 + 0.15, roof_y - 0.09, front + 0.1), 0.055, FRAME, sides=7, rings=6, wobble=0.01)
        for i, x in enumerate((x0 + 0.1, mx, x1 - 0.1)):
            self.pole(porch, x, front + 0.1, roof_y - 0.14, foot=deck_y - 0.3, radius=0.06)
            self.collider("PorchPost_%d" % i, (x - 0.07, deck_y, front + 0.03), (x + 0.07, roof_y, front + 0.17), block=0.05)
        rise, going = 0.2, 0.28
        for i, (a, b) in enumerate(TWIN_DOORS):
            west = x0 if i == 0 else a - 0.1   # the west flight runs to the porch's end: the ground lies 0.65 m under the deck there
            for k in (1, 2):
                y = deck_y - rise * k
                zf = front - going * k
                deck.box((west, min(self.g.low(a, b, zf, zf + going) - 0.2, y - 0.2), zf), (b + 0.1, y, zf + going + 0.02), 0, FRAME)
            self.ramp("Steps_%d" % i, (front, deck_y), (front - going * 3, deck_y - rise * 3), west, b + 0.1, axis=2)
            # the heavier door, standing open against the wall beside its doorway
            self.open_leaf((b + 0.04, fl + 0.02, z0 - 0.03), (1.0, 0.0, 0.0), (0.0, 0.0, -1.0), 0.98, 2.05, "DoorLeaf_%d" % i)
        f = self.parts["Furniture"]
        self.bench(f, "PorchBench", mx - 0.75, mx + 0.75, z0 - 0.45, z0 - 0.12, deck_y)
        # a pole rail across the porch's west end: the ground lies 0.67 m under it, and the steps are at the doors.
        # The stream is put back after it, so the pieces drawn later keep their boards.
        kept = self.rng.getstate()
        for y, r in ((0.92, 0.04), (0.48, 0.032)):
            deck.log((x0 + 0.1, deck_y + y, front + 0.06), (x0 + 0.1, deck_y + y + 0.01, z0 - 0.02), r, FRAME, sides=6, rings=3, wobble=0.006)
        self.collider("PorchRail_W", (x0 + 0.05, deck_y - 0.05, front + 0.1), (x0 + 0.15, deck_y + 0.96, z0), block=0.1)
        self.rng.setstate(kept)
        self.end_piece()

    # -- the market front --------------------------------------------------------------------------
    def market(self):
        x0, x1, z0, z1 = MARKET
        px0, px1, pz = MARKET_POSTS
        g = self.g.at((x0 + x1) * 0.5, z1) - 0.02
        self.piece("MarketFront", (x0 + x1) * 0.5, (z0 + z1) * 0.5, base=g)
        yard, f, roof = self.parts["Yard"], self.parts["Furniture"], self.parts["Roof"]
        top = g + 0.95
        for a, b in f.rows(z0, z1, 0.16):
            f.box((x0, top - 0.05, a + 0.003), (x1, top - self.rng.uniform(0.0, 0.005), b - 0.003), 0, WOOD)
        for i, x in enumerate((x0 + 0.35, x1 - 0.35)):
            self.cask("CounterCask_%d" % i, x, (z0 + z1) * 0.5, g, 0.24, 0.9)
        self.collider("Counter", (x0, g, z0), (x1, top, z1), block=0.1)
        for i, (jx, jz, r, h, mat) in enumerate(((x0 + 0.3, z0 + 0.25, 0.08, 0.24, TAR), (x0 + 0.55, z0 + 0.3, 0.06, 0.18, PALE), (x0 + 0.85, z0 + 0.2, 0.07, 0.2, RUBBLE),
                                                 (x1 - 0.3, z0 + 0.22, 0.09, 0.3, TAR))):
            self.jar(f, jx, top, jz, r, h, mat)
        with self.at(x1 - 0.85, top, z0 + 0.25):
            self.crate("Tray", 0.0, 0.0, 0.42, 0.16, 8.0)
        self.bag(x0 - 0.35, z0 + 0.2, g)
        # the awning: boards on two poles, a ledger on two short poles at the hut's eave
        back_z, back_y, front_y = z0 - 0.22, g + 2.42, g + 2.1
        self.board_roof(roof, "x", px0 - 0.15, px1 + 0.15, back_z - 0.1, back_y + 0.03, pz + 0.2, front_y - 0.05, "Awning")
        self.rafters(roof, "x", (px0, (px0 + px1) * 0.5, px1), back_z, back_y, pz + 0.1, front_y - 0.03)
        for z, y in ((back_z, back_y), (pz, front_y)):
            roof.log((px0 - 0.2, y - 0.1, z), (px1 + 0.2, y - 0.09, z), 0.045, FRAME, sides=6, rings=5, wobble=0.008)
            for i, x in enumerate((px0, px1)):
                self.pole(yard, x, z, y - 0.14, foot=g, radius=0.05, name="Pole_%d%d" % (i, int(z > back_z)))
        self.weights(roof, "x", px0 - 0.15, px1 + 0.15, back_z - 0.1, back_y + 0.03, pz + 0.2, front_y - 0.05, at=(0.5,))
        self.parts["Iron"].box((px1, g + 1.9, pz - 0.01), (px1 + 0.02, g + 1.93, pz + 0.3), 2, IRON, mode="iron")
        self.lantern("MarketLantern", px1 + 0.01, g + 1.86, pz + 0.26, (0.0, 0.0, 1.0))
        self.end_piece()

    # -- the gang fire -----------------------------------------------------------------------------
    MEAT = TAR                                     # the interior kit's meat slot in this script's own build (SiteDressing has it)

    @staticmethod
    def on_spit(m, x, y, z, rows, mat, sides=12, rough=0.0):
        """A shape turned on the x axis: rows of (x, radius up, radius across, sag); `rough`: how lumpy, a share of the radius."""
        base = len(m.verts)
        for dx, ry, rz, sag in rows:
            for i in range(sides):
                a = 2.0 * math.pi * i / sides
                k = 1.0 + rough * (0.5 * math.sin(2.0 * a + 9.0 * dx) + 0.35 * math.sin(3.0 * a - 17.0 * dx + 1.0) + 0.4 * math.sin(5.0 * a + 41.0 * dx))
                m.verts.append(to_blender((x + dx, y - sag + k * ry * math.cos(a), z + k * rz * math.sin(a))))
        for j in range(len(rows) - 1):
            for i in range(sides):
                n, a = (i + 1) % sides, 2.0 * math.pi * (i + 0.5) / sides
                quad = [base + j * sides + i, base + (j + 1) * sides + i, base + (j + 1) * sides + n, base + j * sides + n]
                uv = [((rows[j + s][0]) * 0.8, 0.3 + 0.2 * (i + t) / sides) for s, t in ((0, 0), (1, 0), (1, 1), (0, 1))]
                p, out = [m.verts[k] for k in quad], to_blender((0.0, math.cos(a), math.sin(a)))
                across = cross([p[2][k] - p[0][k] for k in range(3)], [p[3][k] - p[1][k] for k in range(3)])
                if sum(across[k] * out[k] for k in range(3)) < 0:                                # faces look outward
                    quad.reverse()
                    uv.reverse()
                m.faces.append(quad), m.uvs.append(uv), m.mats.append(mat), m.smooth.append(True)

    def joint(self, m, x, y, z):
        """A haunch on the spit, its bone sticking out, tied twice."""
        self.on_spit(m, x, y, z, ((-0.29, 0.012, 0.012, 0.0), (-0.285, 0.075, 0.06, 0.0), (-0.25, 0.108, 0.09, 0.008), (-0.20, 0.128, 0.105, 0.015), (-0.13, 0.140, 0.118, 0.022), (-0.05, 0.142, 0.122, 0.028), (0.02, 0.134, 0.116, 0.028),
                                 (0.09, 0.115, 0.102, 0.02), (0.16, 0.090, 0.082, 0.008), (0.23, 0.068, 0.060, 0.002), (0.29, 0.052, 0.050, 0.0), (0.34, 0.040, 0.040, 0.0), (0.345, 0.01, 0.01, 0.0)), self.MEAT, sides=16, rough=0.13)
        self.on_spit(m, x, y, z, ((0.33, 0.024, 0.024, 0.0), (0.43, 0.022, 0.022, 0.0), (0.455, 0.04, 0.03, 0.0), (0.485, 0.036, 0.03, 0.0), (0.50, 0.01, 0.01, 0.0)), PALE, sides=8)
        for dx, ry, rz, sag in ((-0.16, 0.140, 0.118, 0.020), (0.04, 0.134, 0.117, 0.026)):
            self.on_spit(m, x, y, z, ((dx - 0.009, ry - 0.012, rz - 0.012, sag), (dx - 0.006, ry + 0.007, rz + 0.007, sag), (dx + 0.006, ry + 0.007, rz + 0.007, sag),
                                     (dx + 0.009, ry - 0.012, rz - 0.012, sag)), TAR)

    def gang_fire(self):
        fx, fz = FIRE
        g = self.g.at(fx, fz) - 0.02
        self.piece("GangFire", fx, fz, base=g)
        y, rng = self.parts["Yard"], self.rng
        for i in range(15):
            a = 2.0 * math.pi * i / 15 + rng.uniform(-0.07, 0.07)
            r = 0.8 + rng.uniform(-0.04, 0.04)
            y.stone((fx + r * math.cos(a), g + 0.08, fz + r * math.sin(a)), (rng.uniform(0.26, 0.34), rng.uniform(0.17, 0.24), rng.uniform(0.2, 0.26)), yaw=a + math.pi * 0.5)
        y.log((fx, g - 0.02, fz), (fx, g + 0.04, fz), 0.7, TAR, sides=14, rings=2, wobble=0.0)   # ash
        for i in range(6):
            a = rng.uniform(0.0, math.pi)
            y.log((fx - 0.34 * math.cos(a), g + 0.07 + i * 0.02, fz - 0.34 * math.sin(a)), (fx + 0.34 * math.cos(a), g + 0.1 + i * 0.03, fz + 0.34 * math.sin(a)), 0.05, TAR, sides=6, rings=2, wobble=0.0)
        for s in (-1, 1):   # the spit: two forked uprights, an iron bar across
            y.log((fx + s * 1.0, g - 0.3, fz), (fx + s * 0.98, g + 1.15, fz), 0.04, FRAME, sides=6, rings=3, wobble=0.006)
            for t in (-1, 1):
                y.log((fx + s * 0.98, g + 1.1, fz), (fx + s * 0.98, g + 1.3, fz + t * 0.09), 0.025, FRAME, sides=5, rings=2, wobble=0.0)
            self.collider("Spit_%d" % (s > 0), (fx + s * 1.0 - 0.05, g, fz - 0.05), (fx + s * 1.0 + 0.05, g + 1.2, fz + 0.05))
        self.parts["Iron"].log((fx - 1.12, g + 1.17, fz), (fx + 1.12, g + 1.17, fz), 0.014, IRON, sides=5, rings=2, wobble=0.0)
        Mesh(rng).log((fx, g + 0.8, fz), (fx, g + 1.16, fz), 0.008, TAR, sides=4, rings=2, wobble=0.0)   # the old pot's chain: its share of the random stream
        self.joint(self.parts["Meat"], fx - 0.05, g + 1.155, fz)
        self.collider("FireRing", (fx - 0.9, g, fz - 0.9), (fx + 0.9, g + 0.3, fz + 0.9), block=0.2)
        self.light("GangFire", fx, g + 1.5, fz)
        bx, bz, lift, facing = BRANN_SPOT
        self.anchor("brannSpot", (bx, self.g.at(bx, bz) + lift, bz), facing)
        self.end_piece()
        for name, x0, x1, z0, z1, yaw in BENCHES:
            mx, mz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
            g = self.g.at(mx, mz) - 0.02
            self.piece(name, mx, mz, base=g)
            # two flat stones under the legs are the piece's own mesh; the bench is the seat prefab, a good
            for t in (-0.6, 0.6):
                at = (mx + t, g + 0.01, mz) if (x1 - x0) > (z1 - z0) else (mx, g + 0.01, mz + t)
                self.parts["Yard"].stone(at, (0.42, 0.06, 0.36), yaw=self.rng.uniform(0.0, 3.0))
            self._piece["goods"].append({"kit": "Seat_Bench", "position": [mx, g + 0.03, mz], "euler": [0.0, yaw, 0.0], "scale": 1.0, "solid": True})
            self.collider("Bench", (x0, g, z0), (x1, g + 0.45, z1), solid=False, block=0.1)
            self.end_piece()
        lx, lz = LOG_SEAT
        g = self.g.at(lx, lz) - 0.02
        y = self.piece("LogSeat", lx, lz, base=g)["Yard"]
        d = norm((FIRE[1] - lz, 0.0, -(FIRE[0] - lx)))   # lying across the way to the fire
        y.stone((lx, g + 0.01, lz), (0.5, 0.06, 0.4), yaw=0.7)
        to_fire = math.degrees(math.atan2(-(FIRE[1] - lz), FIRE[0] - lx)) % 360.0   # the seat prefab's +X toward the fire
        self._piece["goods"].append({"kit": "Seat_Log", "position": [lx, g + 0.03, lz], "euler": [0.0, to_fire, 0.0], "scale": 1.0, "solid": True})
        self._piece["notWalkable"].append(self._box("Seat", (lx, g + 0.6, lz), (0.55, 1.8, 1.65), (0.0, math.degrees(math.atan2(d[0], d[2])), 0.0)))
        self.end_piece()
        # the debt post: tall, dark, an iron band and a ring
        px, pz, ph = DEBT_POST
        g = self.g.at(px, pz) - 0.02
        y = self.piece("DebtPost", px, pz, base=g)["Yard"]
        iron = self.parts["Iron"]
        y.log((px, g - 0.5, pz), (px + 0.03, g + ph, pz), 0.11, TAR, sides=9, rings=6, wobble=0.012)
        iron.log((px + 0.015, g + 1.5, pz), (px + 0.016, g + 1.58, pz), 0.118, IRON, sides=9, rings=2, wobble=0.0)
        iron.ring((px + 0.015, g + 1.4, pz - 0.17), 0.06, 0.012, IRON, segs=8, sides=4)
        for k in range(5):   # notches cut in it
            y.box((px - 0.02, g + 1.75 + k * 0.08, pz - 0.125), (px + 0.05, g + 1.765 + k * 0.08, pz - 0.1), 0, PALE)
        self.collider("Post", (px - 0.12, g, pz - 0.12), (px + 0.14, g + ph, pz + 0.12), block=0.15)
        self.end_piece()
        # firewood: a stack between two stakes
        wx, wz = FIREWOOD
        g = self.g.at(wx, wz) - 0.02
        self.piece("FirewoodStack", wx, wz, base=g)
        with self.at(wx, g, wz):
            y, rng = self.parts["Yard"], self.rng
            length, x, top = 1.7, -0.85, 0.0
            while x < length * 0.5 - 0.05:
                r = rng.uniform(0.055, 0.08)
                hgt = 0.0
                for _ in range(6 + rng.randrange(-1, 2)):
                    rr = r * rng.uniform(0.85, 1.1)
                    dz = rng.uniform(-0.04, 0.04)
                    y.log((x + rr, hgt + rr, -0.22 + dz), (x + rr + rng.uniform(-0.01, 0.01), hgt + rr, 0.22 + dz), rr, FRAME, sides=5, rings=2, wobble=0.0)
                    hgt += rr * 1.75
                top = max(top, hgt)
                x += r * 2.0
            for sx in (-1, 1):
                y.log((sx * (length * 0.5 + 0.04), -0.3, 0.0), (sx * (length * 0.5 + 0.05), top + 0.12, 0.0), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
            self.collider("Woodpile", (-length * 0.5, 0.0, -0.24), (length * 0.5, top, 0.24), block=0.15)
        self.end_piece()

    def build(self):
        self.den()
        self.cellar()
        self.long_room()
        self.card_corner()
        self.tally_corner()
        self.ketch_room()
        self.twin_hut()
        self.market()
        self.gang_fire()


def hole_cells(rect):
    """The terrain cells lying wholly inside a world rectangle (min x, min z, max x, max z): their own rectangle."""
    x0 = math.ceil((rect[0] - TERRAIN_MIN) / TERRAIN_CELL - 1e-4)
    z0 = math.ceil((rect[1] - TERRAIN_MIN) / TERRAIN_CELL - 1e-4)
    x1 = math.floor((rect[2] - TERRAIN_MIN) / TERRAIN_CELL + 1e-4)
    z1 = math.floor((rect[3] - TERRAIN_MIN) / TERRAIN_CELL + 1e-4)
    return [TERRAIN_MIN + x0 * TERRAIN_CELL, TERRAIN_MIN + z0 * TERRAIN_CELL, TERRAIN_MIN + x1 * TERRAIN_CELL, TERRAIN_MIN + z1 * TERRAIN_CELL]


def check_holes():
    """The cut cells' edges must end inside the walls that hide them (the builder cuts whole cells only)."""
    passage, room = (hole_cells(r) for r in HOLES)
    rx0, rx1, rz0, rz1 = ROOM
    t = ROOM_WALL
    problems = []
    if not (WALL_A[0] - 0.06 <= passage[0] <= WALL_A[1]):
        problems.append("the passage's hole starts at x %.3f, outside the den's back wall" % passage[0])
    if not (PASSAGE_WALLS[0] < passage[1] < PASSAGE_Z[0] and PASSAGE_Z[1] < passage[3] < PASSAGE_WALLS[1]):
        problems.append("the passage's hole (z %.3f..%.3f) does not end inside its side walls" % (passage[1], passage[3]))
    if abs(passage[2] - room[0]) > 1e-3:
        problems.append("the two holes do not meet (x %.3f and %.3f)" % (passage[2], room[0]))
    if not (rx0 - t < room[0] < rx0 and rx1 < room[2] < rx1 + t and rz0 - t < room[1] < rz0 and rz1 < room[3] < rz1 + t):
        problems.append("the room's hole (%s) does not end inside its walls" % ", ".join("%.3f" % v for v in room))
    if problems:
        raise RuntimeError("; ".join(problems))
    return [passage, room]


def _site():
    """The gang corner with its insides, for this script's own `main` only (the scripts that load this one take `Corner`).
    interior_dressing.py names prefabs (`goods`) and real chests (`containers`); interior_surfaces.py gives the faces that look
    into a room the interior kit's slots. The outside, and everything the random stream builds, stays as it was."""
    dr = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    Room, first = dr["Room"], len(materials())
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=_BOSS["_FISH"]["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=dr["straw_slot"](first)))
    IN.rules["Ceiling"] = {WOOD: 3}
    W = POST + BOARD                                                  # from a wall's outer line to its boards' inner face

    class CornerSite(dr["CourtRooms"], SiteDressing, Corner):
        def __init__(self, ground):
            super().__init__(ground)
            self.start()

        cask, lying = Corner.cask, SiteDressing.cask                  # the corner's own casks stand; the dressing's lie

        def pegs(self, x, y, z, yaw, cloak=None):
            """A peg rail on a wall, its middle; a cloak on it, `cloak` metres along."""
            self.good("PegRail", x, y, z, yaw)
            if cloak is not None:
                a = math.radians(yaw)
                self.good("Cloak_Hung", x + math.cos(a) * cloak + math.sin(a) * 0.03, y - 0.02, z - math.sin(a) * cloak + math.cos(a) * 0.03, yaw)

        # -- the long room: where the gang eats and sleeps ---------------------------------------------
        def inside_LongRoom(self):
            x0, x1, z0, z1 = LONG
            fl, tan = LONG_FLOOR, (LONG_ROOF[1] - LONG_ROOF[0]) / (LONG[3] - LONG[2])
            self.drop(("Furniture", "Blankets", "Sacks"), ("Bunk_*", "Table", "Bench_A", "Bench_B", "Cask", "Crate_*"))
            f, frame = self.m("Furniture"), self.m("Frame")
            wx0, wx1, wz0, wz1 = x0 + W, x1 - W, z0 + W, z1 - W          # the boards' inner faces
            # beds, heads to the palisade: two bunks and a pallet bed, Silas and Cassius stand at their feet at night
            self.goods((("Bed_Bunk", 22.6, fl, wz0 + 1.03, 90.0), ("Bed_Bunk", 24.62, fl, wz0 + 1.03, 90.0), ("Bed_WorkerPallet", 26.85, fl, wz0 + 1.03, 90.0)))
            self.side_stool("BedStand", 25.62, wz0 + 0.24, y=fl, top=0.44, half=0.16)
            self.goods((("Candle_Dish", 25.62, fl + 0.44, wz0 + 0.24, 20.0), ("Meal_Mug", 25.72, fl + 0.44, wz0 + 0.15, 120.0)))
            self.pegs(26.85, fl + 1.72, wz0, 0.0)
            # the table in the middle, as it was: dice, drink, what is left of a meal
            tx, tz, t = 25.45, 13.5, fl + 0.765
            self.good("Table_Trestle_A", tx, fl, tz, 0.0)
            self.goods((("Seat_TableBench", tx, fl, tz - 0.63, 0.0), ("Seat_TableBench", tx, fl, tz + 0.63, 180.0)))
            self.goods((("Meal_Jug", tx + 0.1, t, tz + 0.04, 40.0), ("Meal_Mug", tx - 0.55, t, tz - 0.2, 10.0), ("Meal_Mug", tx + 0.5, t, tz + 0.22, 200.0), ("Meal_Mug", tx - 0.2, t, tz + 0.24, 80.0),
                        ("Meal_Bowl", tx + 0.72, t, tz - 0.12, 0.0), ("Meal_BreadChunk", tx + 0.42, t, tz - 0.16, 60.0), ("Candle_Dish", tx - 0.86, t, tz + 0.06, 0.0), ("Paper_03", tx - 0.62, t, tz + 0.12, 30.0, 0.7)))
            for a, b, h in ((-0.34, -0.06, 0.0), (-0.28, -0.1, 0.8), (-0.4, -0.16, 0.3)):          # dice
                f.framed((tx + a, t + 0.008, tz + b), (math.cos(h), 0.0, math.sin(h)), (0.0, 1.0, 0.0), (-math.sin(h), 0.0, math.cos(h)), (0.008, 0.008, 0.008), 0, PALE)
            # the hearth's own things: a pot on its stone, split logs beside it, irons on the wall
            hx1, hz0, hz1 = HEARTH[1], HEARTH[2], HEARTH[3]
            self.good("SM_KettlePot_01", hx1 - 0.2, fl + 0.34, hz0 + 0.5, 30.0, 0.7)
            for k, (z, y) in enumerate(((0.12, 0.07), (0.27, 0.07), (0.42, 0.07), (0.19, 0.19), (0.34, 0.19), (0.27, 0.31))):
                f.log((wx0 + 0.04, fl + y, hz1 + 0.16 + z), (wx0 + 0.56, fl + y + 0.005, hz1 + 0.15 + z), 0.066, self.OAK, sides=7, rings=2, wobble=0.004)
            self.solid("Logs", (wx0, fl, hz1 + 0.16), (wx0 + 0.6, fl + 0.4, hz1 + 0.7), block=0.05)
            # the north end: what the gang has taken in. Casks lying in a cradle, crates, sacks, a shelf over them
            z = wz1 - 0.42
            for k, x in enumerate((22.5, 23.12)):
                self.lying(f, x, fl + 0.09, z, 90.0, 0.29, 0.72, tap=k == 1)
            for s in (-0.22, 0.22):
                f.box((22.15, fl, z + s - 0.05), (23.45, fl + 0.11, z + s + 0.05), 0, self.OAK)
            self.solid("Casks", (22.12, fl, wz1 - 0.8), (23.46, fl + 0.68, wz1), block=0.05)
            self.packing(f, 24.02, fl, wz1 - 0.36, 3.0, 0.78, 0.6, 0.56, name="Crate_A")
            self.packing(f, 24.05, fl + 0.56, wz1 - 0.35, -7.0, 0.6, 0.48, 0.42)
            for x, y, zz, yaw in ((27.38, 0.0, 16.56, 85.0), (27.4, 0.24, 16.5, 97.0), (26.72, 0.0, 16.58, 8.0)):
                self.good("SM_Sack_02", x, fl + y, zz, yaw)
            self.solid("Sacks", (wx1 - 0.78, fl, 16.25), (wx1, fl + 0.42, wz1), block=0.05)
            for sy in (1.35, 1.8):
                f.box((22.2, fl + sy - 0.035, wz1 - 0.3), (24.2, fl + sy, wz1 - 0.01), 0, self.BOARD)
                for x in (22.4, 23.2, 24.0):
                    f.beam((x, fl + sy - 0.05, wz1 - 0.26), (x, fl + sy - 0.28, wz1 - 0.02), 0.035, 0.04, self.OAK, up=(1.0, 0.0, 0.0))
            self.goods((("Jug_01", 22.5, fl + 1.35, wz1 - 0.16, 0.0, 0.5), ("Jug_02", 22.85, fl + 1.35, wz1 - 0.17, 90.0, 0.5), ("SM_Bottle_01a", 23.3, fl + 1.35, wz1 - 0.15, 0.0), ("SM_Bottle_03a", 23.45, fl + 1.35, wz1 - 0.17, 40.0),
                        ("Meal_Bowl", 23.85, fl + 1.35, wz1 - 0.16, 0.0), ("SM_WickedBasket_01a", 22.65, fl + 1.8, wz1 - 0.16, 10.0, 0.8), ("SM_Rope_Bundle_01", 23.6, fl + 1.8, wz1 - 0.16, 0.0, 0.42)))
            self.good("Cloak_Hung", 24.75, fl + 1.63, wz1 - 0.05, 180.0)                              # on the rail the room already had
            self.chest("LongRoomChest", "Container_CompanyChest", "GangLongRoom", 25.66, fl, wz1 - 0.38, 180.0,
                       (("Item_SilverPlate", 1), ("Item_Lockpick", 2), ("Item_Gold", 12)), "Expert", "Silas")
            self.chest("SilasBox", "Container_WorkerBox_A", "GangLongRoom", wx1 - 0.3, fl, 15.4, 270.0,
                       (("Item_Gold", 6), ("Item_BoneDice", 1), ("Item_Beer", 1)), "Beginner", "Silas")
            self.chest("CassiusBox", "Container_WorkerBox_B", "GangLongRoom", wx0 + 0.27, fl, 12.35, 90.0,
                       (("Item_WhittledFigure", 1), ("Item_ClayPipe", 1), ("Item_Gold", 4)), "Beginner", "Cassius")
            # worn from the door to the table, dirt inside the door, ash before the hearth
            self.mark(self.LANE, (27.5, 13.3), (26.8, 13.3), 0.5, fl + 0.006)
            self.mark(self.LANE, (26.95, 14.7), (24.3, 15.2), 0.4, fl + 0.007, (0.0, 1.4))
            self.mark(self.MUD, (27.8, 13.3), (26.9, 13.3), 0.6, fl + 0.008)
            self.mark(self.MARK_SOOT, (hx1 - 0.05, (hz0 + hz1) * 0.5), (hx1 + 0.55, (hz0 + hz1) * 0.5), 0.6, fl + 0.007)
            self.rushes(23.6, fl, 10.9, 0.35, 0.9, 16)
            self.rushes(25.7, fl, 11.3, 0.45, 0.6, 14)
            self.rushes(26.7, fl, 16.1, 0.4, 0.3, 10)
            line = POST + BOARD * 0.5
            room = Room(x0 + line, x1 - line, fl, 9.0, z0 + line, z1 - line, roof=("x", z1, LONG_ROOF[1] - 0.012, tan))
            IN.piece(self._piece["meshes"], [room], hearths=[(HEARTH[0] - 0.1, HEARTH[1] - 0.05, fl + 0.3, fl + 1.35, hz0 + 0.28, hz1 - 0.28)])

        # -- the smoke den: open to the square, its frame and canvas as accepted ---------------------------
        def inside_Den(self):
            g = DEN_FLOOR - 0.02
            self.goods((("Meal_Mug", 38.8, g + 0.44, 10.45, 30.0), ("SM_Bottle_01a", 40.2, g + 0.44, 10.4, 0.0),
                        ("Meal_Bowl", 41.65, g + 0.44, 11.0, 0.0), ("Jug_03", 41.72, g + 0.44, 11.85, 0.0, 0.5), ("Candle_Dish", 40.63, g + 0.4, 14.5, 0.0), ("SM_WickedBasket_01a", 41.62, g, 13.92, 20.0),
                        ("Scale_01", 41.2, g + 0.5, 14.62, 180.0, 0.6)))
            self.chest("DenSellerBox", "Container_WorkerBox_B", "SmokeDen", 40.1, g, 14.72, 180.0,
                       (("Item_ClayPipe", 2), ("Item_HealingPlant", 2), ("Item_Gold", 5)), "Beginner", None)

        # -- the boss's cellar (artwork G6) ----------------------------------------------------------------
        def inside_Cellar(self):
            rx0, rx1, rz0, rz1 = ROOM
            fl = CELLAR_FLOOR
            self.drop(("Furniture", "Sacks"), ("Cask_*", "Crate_*"))
            f = self.m("Furniture")
            for k, (x, z, r, h) in enumerate(((46.72, 14.1, 0.33, 0.92), (47.42, 14.12, 0.32, 0.9), (48.1, 14.1, 0.33, 0.92), (47.75, 13.52, 0.31, 0.86))):
                self.standing(f, x, z, fl, r, h, name="Cask_%d" % k)
            self.packing(f, rx1 - 0.44, fl, rz1 - 0.4, 3.0, 0.78, 0.62, 0.6, name="Crate_A")
            self.packing(f, rx1 - 0.46, fl + 0.6, rz1 - 0.4, -6.0, 0.62, 0.5, 0.45, name="Crate_C")
            self.packing(f, rx1 - 1.28, fl, rz1 - 0.37, -4.0, 0.68, 0.56, 0.52, name="Crate_B")
            self.good("SM_Sack_02", rx1 - 1.28, fl + 0.52, rz1 - 0.38, 12.0)
            for x, y, z, yaw in ((47.0, 0.0, 11.36, 0.0), (47.62, 0.0, 11.38, 8.0), (47.3, 0.24, 11.37, -5.0)):
                self.good("SM_Sack_02", x, fl + y, z, yaw)
            self.solid("Sacks", (46.62, fl, rz0), (48.0, fl + 0.4, 11.72), block=0.05)
            # a rack of planks against the south wall: small dear things
            x0, x1, d = 48.35, 49.75, 0.36
            for x in (x0 + 0.03, x1 - 0.03):
                for z in (rz0 + 0.06, rz0 + d - 0.02):
                    f.box((x - 0.03, fl, z - 0.03), (x + 0.03, fl + 1.5, z + 0.03), 1, self.OAK)
            for y in (0.25, 0.85, 1.42):
                for a, b in f.rows(rz0 + 0.03, rz0 + d + 0.01, 0.17):
                    f.box((x0 - 0.02, fl + y - 0.03, a + 0.002), (x1 + 0.02, fl + y, b - 0.002), 0, self.BOARD)
            self.solid("Rack", (x0 - 0.03, fl, rz0), (x1 + 0.03, fl + 1.5, rz0 + d + 0.02), block=0.05)
            zm = rz0 + 0.2
            self.goods((("Jug_01", 48.55, fl + 0.25, zm, 0.0), ("Jug_02", 48.95, fl + 0.25, zm, 70.0), ("SM_WickedBasket_01a", 49.42, fl + 0.25, zm, 0.0, 0.9), ("SM_Bottle_01a", 48.5, fl + 0.85, zm, 0.0),
                        ("SM_Bottle_03a", 48.63, fl + 0.85, zm + 0.04, 0.0), ("SM_Bottle_01a", 48.78, fl + 0.85, zm - 0.03, 60.0), ("Glass_Jar_01", 49.1, fl + 0.85, zm, 0.0), ("Books_Preset_04", 49.5, fl + 0.85, zm, 180.0, 0.5),
                        ("SM_Rope_Bundle_01", 48.7, fl + 1.42, zm, 0.0, 0.42), ("Scroll_01", 49.3, fl + 1.42, zm, 20.0), ("Candle_Dish", 49.6, fl + 1.42, zm, 0.0)))
            self.chest("BossStrongbox", "Container_Strongbox", "BossCellar", rx1 - 0.36, fl, 12.9, 270.0, (("Item_Gold", 40), ("Item_PewterGoblet", 1), ("Item_SilverPlate", 1)), "Expert", None)
            self.chest("BossStolenChest", "Container_CompanyChest", "BossCellar", rx1 - 0.4, fl, 11.78, 270.0, (("Item_IronIngot", 2), ("Item_Lockpick", 3), ("Item_TallowCandle", 2)), "Expert", None)
            self.mark(self.MUD, (rx0 + 0.1, 13.0), (rx0 + 1.4, 12.85), 0.62, fl + 0.008)
            self.mark(self.MUD, (rx0 + 1.2, 12.55), (rx0 + 2.9, 12.45), 0.55, fl + 0.009)
            t = 0.2
            pz0, pz1 = PASSAGE_Z
            rooms = [Room(rx0 - t, rx1 + t, fl, HALL_FLOOR - 0.05, rz0 - t, rz1 + t),
                     Room(WALL_A[1] - 0.1, rx0, DEN_FLOOR, HALL_FLOOR, pz0 - 0.12, pz1 + 0.12)]
            IN.piece(self._piece["meshes"], rooms, cut=("Frame",))

        # -- Ketch's room: his bed, his bottle and his shelf are the scene's ---------------------------------
        def inside_KetchRoom(self):
            mx, mz, hc, hr = KETCH
            g = self._o[1]
            self.drop(("Sacks", "Furniture"), ("CrateTable",))
            f = self.m("Furniture")
            wx0, wx1, wz1 = mx - hr + W, mx + hr - W, mz + hc - W
            f.box((wx0, g + 1.295, mz - 0.6), (wx0 + 0.24, g + 1.33, mz + 0.3), 2, self.BOARD)                 # his shelf, same place and same height
            for z in (-0.5, 0.2):
                f.beam((wx0 + 0.19, g + 1.28, mz + z), (wx0 + 0.01, g + 1.08, mz + z), 0.032, 0.036, self.OAK)
            self.goods((("Meal_Bowl", wx0 + 0.12, g + 1.33, mz - 0.45, 0.0), ("Candle_Dish", wx0 + 0.12, g + 1.33, mz + 0.18, 0.0)))
            # a cask for a table, a stool at it
            self.standing(f, wx1 - 0.42, wz1 - 0.42, g, 0.31, 0.74, name="CaskTable")
            self.goods((("Meal_Mug", wx1 - 0.5, g + 0.71, wz1 - 0.36, 20.0), ("Meal_Jug", wx1 - 0.32, g + 0.71, wz1 - 0.5, 200.0), ("Seat_KitStool", wx1 - 0.5, g, wz1 - 1.05, 0.0)))
            self.chest("KetchBox", "Container_WorkerBox_A", "KetchRoom", wx1 - 0.29, g, mz - 0.5, 270.0, (("Item_Gold", 5), ("Item_Beer", 2), ("Item_SaltPork", 1)), "Beginner", "GangDoorman")
            self.pegs(wx1, g + 1.72, mz - 0.35, 270.0, cloak=0.25)
            self.good("Bucket_01", mx + 0.75, g, mz - hc + W + 0.22, 30.0)
            self.mark(self.LANE, (mx, mz - hc + 0.5), (mx, mz + 0.7), 0.45, g + 0.012, (0.0, 1.5))
            self.rushes(mx - 0.1, g + 0.004, mz + 0.6, 0.4, 0.7, 14)
            IN.piece(self._piece["meshes"], self.hut_rooms("x", hc, hr, (mx, g, mz), EAVE, TAN), cut=("Frame",))

        # -- the enforcers' twin hut ----------------------------------------------------------------------
        def inside_TwinHut(self):
            mx, mz, hc, hr = TWIN
            fl = TWIN_FLOOR
            self.drop(("Blankets", "Sacks"), ("Pallet_*", "Crate_*"))
            keep = self.m("Furniture")
            bench = Mesh(self.rng)                                    # the porch bench is outside, and stays: its faces lie before the wall
            back = len(bench.verts)
            for face, uv, mat, soft in zip(keep.faces, keep.uvs, keep.mats, keep.smooth):
                if max(-keep.verts[v][1] for v in face) < mz - hc + 0.02:
                    base = len(bench.verts)
                    bench.verts.extend(keep.verts[v] for v in face)
                    bench.faces.append(list(range(base, base + len(face)))), bench.uvs.append(uv), bench.mats.append(mat), bench.smooth.append(soft)
            self._piece["meshes"]["Furniture"] = f = bench
            wz0, wz1 = mz - hc + W, mz + hc - W
            for side, x0, x1 in ((0, mx - hr + W, mx - 0.04), (1, mx + 0.04, mx + hr - W)):
                self.good("Bed_WorkerPallet", x0 + 1.06, fl, wz1 - 0.56, 180.0)
                far = x1 - 0.34
                self.side_stool("BedStand_%d" % side, far, wz1 - 0.28, y=fl, top=0.44)
                self.goods((("Candle_Dish", far, fl + 0.44, wz1 - 0.28, 0.0), ("Meal_Mug", far - 0.02, fl + 0.44, wz1 - 0.4, 50.0 + 90.0 * side)))
                self.rushes(x0 + 1.0, fl, wz1 - 1.25, 0.8, 0.25, 12)
            # west: pegs, a box, a tub; east: a round of dice, a sack of somebody's flour
            x0, x1 = mx - hr + W, mx + hr - W
            self.pegs(x0, fl + 1.72, mz - 0.45, 90.0)
            self.chest("TwinHutBox_West", "Container_WorkerBox_A", "GangTwinHut_West", mx - 0.36, fl, mz - 0.55, 270.0, (("Item_Bread", 1), ("Item_TinWhistle", 1), ("Item_Gold", 3)), "Beginner", None)
            self.goods((("Bucket_01", x0 + 0.24, fl, wz0 + 0.3, 0.0), ("SM_Rope_Bundle_01", x0 + 0.3, fl, mz - 0.15, 0.0, 0.5)))
            self.pegs(x1, fl + 1.72, mz - 0.45, 270.0)
            self.chest("TwinHutBox_East", "Container_WorkerBox_B", "GangTwinHut_East", mx + 0.33, fl, mz - 0.55, 90.0, (("Item_ClayCup", 1), ("Item_Onion", 2), ("Item_Gold", 4)), "Beginner", None)
            self.goods((("Seat_KitStool", x1 - 0.42, fl, mz - 0.75, 270.0), ("SM_Sack_01", x1 - 0.3, fl, mz - 0.12, 40.0)))
            for a, b in TWIN_DOORS:
                x = (a + b) * 0.5
                self.mark(self.LANE, (x, mz - hc + 0.5), (x, mz + 0.35), 0.4, fl + 0.006, (0.0, 1.5))
                self.mark(self.MUD, (x, mz - hc + 0.1), (x, mz - hc + 0.9), 0.48, fl + 0.008)
            rooms = self.hut_rooms("x", hc, hr, (mx, fl, mz), EAVE, TAN)
            IN.piece(self._piece["meshes"], rooms, cut=("Frame",), skip=("Masonry", "Porch", "Deck", "Doors", "Iron"))

    return CornerSite, dr["straw_material"]


def sound(pieces):
    """The gang takes the best: tar on the lowest part of the outer posts, and a rubble foot round Ketch's room, whose posts stand in the
    ground (spec-camp-districts-lore-looks). Drawn after everything into the pieces' own `Frame`: no part, box or anchor changes."""
    rng = random.Random(3011)
    for name, half_z, half_x in (("KetchRoom", KETCH[2], KETCH[3]), ("TwinHut", TWIN[2], TWIN[3])):
        frame = pieces[name]["meshes"]["Frame"]
        for faces in _SHELVES["planks"](frame):
            lo, hi = _SHELVES["bounds"](frame, faces)
            if hi[1] - lo[1] < 1.2 or not 0.08 < min(hi[0] - lo[0], hi[2] - lo[2]) <= max(hi[0] - lo[0], hi[2] - lo[2]) < 0.3:
                continue
            if max(abs(lo[0]), abs(hi[0])) < half_x - 0.1 and max(abs(lo[2]), abs(hi[2])) < half_z - 0.1:
                continue
            frame.box((lo[0] - 0.004, lo[1], lo[2] - 0.004), (hi[0] + 0.004, 0.46 + rng.uniform(-0.03, 0.03), hi[2] + 0.004), 1, TAR)
    frame, top = pieces["KetchRoom"]["meshes"]["Frame"], 0.3
    door = (KETCH_DOOR[0] - KETCH[0] - 0.16, KETCH_DOOR[1] - KETCH[0] + 0.16)
    half_z, half_x = KETCH[2], KETCH[3]
    for runs in (((-half_x, door[0], -half_z, True), (door[1], half_x, -half_z, True), (-half_x, half_x, half_z, True),
                  (-half_z, half_z, -half_x, False), (-half_z, half_z, half_x, False))):
        a0, a1, line, along_x = runs
        for c in range(3):
            a = a0
            while a < a1 - 0.03:
                w = min(rng.uniform(0.2, 0.42), a1 - a)
                if a1 - a - w < 0.12:
                    w = a1 - a
                p, y = a + w * 0.5, -0.12 + c * top / 2.6 + top / 5.2
                at = line + math.copysign(0.018 * (1 - c), line)
                frame.stone((p, y, at) if along_x else (at, y, p), (w + 0.02, top / 2.6 + 0.03, 0.2) if along_x else (0.2, top / 2.6 + 0.03, w + 0.02), yaw=0.0)
                a += w


def main():
    out = os.path.dirname(_HERE)
    cells = check_holes()
    CornerSite, straw = _site()
    site = CornerSite(Ground(os.path.join(_HERE, "gang_corner_ground.json")))
    site.build()
    sound(site.pieces)

    name = "GangCorner"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in site.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if not mesh.faces:
                continue
            obj = piece["name"] + "_" + part
            meshes[obj] = mesh
            listed.append({"object": obj, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
        piece["meshes"] = listed
        for key in LISTS:
            for entry in piece[key]:
                for field in ("centre", "position"):
                    if field in entry:
                        entry[field] = [round(c, 4) for c in entry[field]]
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
    mats = materials() + CornerSite.materials(bpy) + [straw(bpy)]
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "groundWorldY": ROOT_Y, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "doors": site.doors, "anchors": site.anchors,
             "holes": [[round(v, 4) for v in c] for c in cells], "holeRects": [list(r) for r in HOLES],
             "cellar": {"floorWorldY": CELLAR_FLOOR, "room": list(ROOM), "passage": list(PASSAGE_Z), "hall": [HOUSE[0], HALL_FLOOR, HOUSE[2]],
                        "restricted": list(RESTRICTED)},
             "containers": site.containers}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("gang corner:", result)
