"""Area 1 gang corner: the smoke den under the boss's porch and the cellar behind it (a stepped passage through the
bank, a room under the boss's hall, a plank flight up into the hall), the long room and its porch, the enforcers'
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
materials. The boss's house stands over the cellar: its sizes (floor, walls, the opening in the hall's floor, the
passage under its porch) are read from ../../boss compound/Source~/build_boss_compound.py, never copied.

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
PORCH = _BOSS["PORCH"]
OPENING = _BOSS["CELLAR_OPENING"]              # in the hall's floor: min x, max x, min z, max z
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
S2 = (42.9, 44.45, 3.6, 3.75)                  # from x, to x (the porch's skirt), ceiling, top
S3_CEIL = 3.9                                  # under the porch's deck, through the house's sill
PASSAGE_WALLS = (11.5, 13.9)                   # outer faces of the passage's side walls
# the room under the hall
ROOM = (46.3, 50.7, 11.0, 14.5)                # inside faces
ROOM_WALL = 0.6
ROOM_CEIL = 3.85                               # underside of the joists
ROOM_TOP = 3.95                                # the walls' top, under the hall's floor boards
FLIGHT = (11, 0.2, 0.23)                       # risers, rise, going: 41 degrees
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
CARD = (30.95, 33.85, 10.0, 12.7)              # the four poles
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

# the market front, on worker-hut-30's north face
MARKET = (25.0, 27.2, 30.35, 30.85)
MARKET_POSTS = (24.9, 27.3, 31.65)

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
IGNORED = ("Cloth", "Sacks", "Blankets", "Leaf", "Ceiling", "Iron", "Patches")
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

    # -- the cellar: the bank's wall, the passage, the room under the hall, the flight ----------------
    def cellar(self):
        self.piece("Cellar", 48.5, 12.75, base=CELLAR_FLOOR)
        mas, steps, floor, frame, ceil, stair, f, rails = (self.parts[n] for n in ("Masonry", "Steps", "Floor", "Frame", "Ceiling", "Stair", "Furniture", "Rails"))
        ax0, ax1, a_top = WALL_A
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
        # the ceiling: joists under the hall's boards, trimmed round the opening the flight comes up through
        ox0, ox1, oz0, oz1 = OPENING
        boards_y = HALL_FLOOR - 0.09
        in_opening = lambda x, z: ox0 < x < ox1 and oz0 < z < oz1
        self.deck(ceil, rx0, rx1, rz0, rz1, boards_y + 0.04, False, thick=0.04, skip=in_opening)
        for x in (rx0 + 0.45, ox0 - 0.06, 47.85, 48.45, 49.05, 49.65, ox1 + 0.06):
            for a, b in ((rz0, oz0 - 0.12), (oz1 + 0.12, rz1)) if ox0 < x < ox1 else ((rz0, rz1),):
                frame.box((x - 0.06, ROOM_CEIL, a), (x + 0.06, boards_y, b), 2, FRAME)
        for z in (oz0 - 0.06, oz1 + 0.06):
            frame.box((ox0 - 0.12, ROOM_CEIL, z - 0.06), (ox1 + 0.12, boards_y, z + 0.06), 0, FRAME)
        beam_z = oz1 + 0.12
        # let into the joists: 1.95 m stays clear under it, or the bake shuts the way from the room to the flight's foot
        frame.box((rx0, ROOM_CEIL - 0.05, beam_z - 0.08), (rx1, ROOM_CEIL + 0.11, beam_z + 0.08), 0, FRAME)
        for i, x in enumerate((ox0,)):   # one post, by the flight's head: the foot's end of the beam bears on the east wall
            frame.box((x - 0.09, CELLAR_FLOOR - 0.1, beam_z - 0.09), (x + 0.09, ROOM_CEIL - 0.05, beam_z + 0.09), 1, FRAME)
            self.collider("Post_%d" % i, (x - 0.09, CELLAR_FLOOR, beam_z - 0.09), (x + 0.09, ROOM_CEIL, beam_z + 0.09), block=0.05)
        # the flight: open plank treads on two stringers, from the room's floor up west into the hall
        risers, rise, going = FLIGHT
        foot = ox0 + going * risers
        # the opening runs on past the foot: a head 1.75 m over the flight must clear the hall's floor (0.2 m thick)
        clear = (1.95 - (HALL_FLOOR - 0.2 - CELLAR_FLOOR)) * going / rise + 0.38
        if ox1 - foot < clear or ox1 > rx1 - 0.4 or abs(HALL_FLOOR - rise * risers - CELLAR_FLOOR) > 0.02:
            raise RuntimeError("the flight (%d x %.2f / %.2f) does not fit the hall's opening and the cellar's floor" % FLIGHT)
        self.flight_foot = foot
        for k in range(1, risers):
            y = HALL_FLOOR - rise * k
            a = ox0 + going * (k - 1)
            stair.box((a, y - 0.045, oz0 + 0.04), (a + going + 0.03, y, oz1 - 0.04), 2, WOOD)
        for z in (oz0 + 0.07, oz1 - 0.07):
            stair.beam((ox0 - 0.05, HALL_FLOOR - 0.2, z), (foot, CELLAR_FLOOR - 0.12, z), 0.07, 0.22, FRAME)
        self.ramp("Flight_Walk", (ox0, HALL_FLOOR), (foot, CELLAR_FLOOR), oz0 + 0.02, oz1 - 0.02)
        rail_z = oz1 - 0.02
        tan = rise / going
        for x in (ox0 + 0.5, ox0 + 1.4, foot - 0.12):
            y = HALL_FLOOR - (x - ox0) * tan
            if x < ox0 + 0.6:
                continue   # the hall's own rail stands there
            rails.box((x - 0.04, max(y - 0.3, CELLAR_FLOOR - 0.05), rail_z - 0.04), (x + 0.04, min(y + 0.95, ROOM_CEIL), rail_z + 0.04), 1, FRAME)
        rails.log((ox0 + 1.3, HALL_FLOOR - 1.3 * tan + 0.9, rail_z), (foot - 0.05, CELLAR_FLOOR + 0.05 * tan + 0.9, rail_z), 0.035, FRAME, sides=6, rings=3, wobble=0.006)
        length = math.hypot(foot - ox0 - 1.3, (foot - ox0 - 1.3) * tan)
        self.turned("Flight_Rail", ((ox0 + 1.3 + foot) * 0.5, (HALL_FLOOR - 1.3 * tan + CELLAR_FLOOR) * 0.5 + 0.45, rail_z), (length, 0.9, 0.08),
                    (0.0, 0.0, -math.degrees(math.atan(tan))))
        self.anchor("flightHead", (ox0, HALL_FLOOR, (oz0 + oz1) * 0.5))
        # stores: casks along the north wall, crates in the corner, sacks in the strip south of the flight
        self.cask("Cask_A", rx0 + 0.6, rz1 - 0.4, CELLAR_FLOOR, 0.3, 0.86)
        self.cask("Cask_B", rx0 + 1.3, rz1 - 0.38, CELLAR_FLOOR)
        self.cask("Cask_C", rx0 + 1.95, rz1 - 0.42, CELLAR_FLOOR, 0.27, 0.76)
        self.box_crate("Crate_A", rx1 - 0.42, rz1 - 0.42, CELLAR_FLOOR, 0.62, 0.55, 4.0)
        self.box_crate("Crate_B", rx0 + 2.75, rz1 - 0.4, CELLAR_FLOOR, 0.5, 0.45, -9.0)
        self.box_crate("Crate_C", rx1 - 0.45, rz1 - 0.44, CELLAR_FLOOR + 0.55, 0.45, 0.4, 20.0)
        self.box_crate("Crate_D", rx0 + 0.45, rz0 + 0.33, CELLAR_FLOOR, 0.5, 0.42, 3.0)
        for x in (ox0 + 0.7, ox0 + 1.35, ox0 + 2.0):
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
        g = self.g.at(mx, mz) - 0.02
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
            for k in (1, 2):
                y = deck_y - rise * k
                zf = front - going * k
                deck.box((a - 0.1, min(self.g.low(a, b, zf, zf + going) - 0.2, y - 0.2), zf), (b + 0.1, y, zf + going + 0.02), 0, FRAME)
            self.ramp("Steps_%d" % i, (front, deck_y), (front - going * 3, deck_y - rise * 3), a - 0.1, b + 0.1, axis=2)
            # the heavier door, standing open against the wall beside its doorway
            self.open_leaf((b + 0.04, fl + 0.02, z0 - 0.03), (1.0, 0.0, 0.0), (0.0, 0.0, -1.0), 0.98, 2.05, "DoorLeaf_%d" % i)
        f = self.parts["Furniture"]
        self.bench(f, "PorchBench", mx - 0.75, mx + 0.75, z0 - 0.45, z0 - 0.12, deck_y)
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
        y.log((fx, g + 0.8, fz), (fx, g + 1.16, fz), 0.008, TAR, sides=4, rings=2, wobble=0.0)   # the pot's chain
        self._piece["goods"].append({"kit": "SM_MetalKitPot_02a", "position": [fx, g + 0.48, fz], "euler": [0.0, 0.0, 0.0], "scale": 1.0, "solid": False})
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


def main():
    out = os.path.dirname(_HERE)
    cells = check_holes()
    site = Corner(Ground(os.path.join(_HERE, "gang_corner_ground.json")))
    site.build()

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
    mats = materials()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "groundWorldY": ROOT_Y, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "doors": site.doors, "anchors": site.anchors,
             "holes": [[round(v, 4) for v in c] for c in cells], "holeRects": [list(r) for r in HOLES],
             "cellar": {"floorWorldY": CELLAR_FLOOR, "room": list(ROOM), "opening": list(OPENING), "passage": list(PASSAGE_Z), "flightFoot": round(site.flight_foot, 4),
                        "restricted": list(RESTRICTED)}}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("gang corner:", result)
