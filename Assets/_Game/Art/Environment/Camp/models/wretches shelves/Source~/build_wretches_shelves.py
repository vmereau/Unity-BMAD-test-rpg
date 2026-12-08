"""Area 1 Wretches' Corner, "the Shelves": a plank deck on posts against the bank (two arms), four hovels on it, a
perch above its west end, a log stair and a plank ramp, the straw heap under the rail's gap, the burrow dug into the
north bank (a room in a terrain hole, with the piece of bank the hole takes away), a row of ground hovels, a
lean-to, the fire and its seats, a lamp post, a barrel and sacks, piece by piece. Beds are the game's floor bed,
placed by the builder (WretchesShelvesBuilder.Place): none is modelled here.

Run in Blender (5.x):  blender -b -P build_wretches_shelves.py
or from a session:      ns = runpy.run_path(r"...\\build_wretches_shelves.py", run_name="wretches_lib"); ns["main"]()

Reads   wretches_shelves_ground.json (Tools/World/Capture Wretches Shelves Ground: which terrain cells the burrow's
        hole opens, the terrain's heights at their corners, and the rock layer's tile size). The hole's place is
        WretchesShelvesBuilder's: this script takes it from that file.
Writes  ../WretchesShelves.fbx, ../WretchesShelves.json (pieces with their walk boxes, colliders, Not Walkable
        volumes, lights and goods; the burrow's hole; the bank heights the model was fitted to) and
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
WEST_OFF = (-0.6, 2.4)               # ... and across it: 3.0 m, so 1.5 m stays to walk before the hovels
NORTH_X = (-23.5, -15.0)
NORTH_Z = (47.4, 50.4)
POST_OFF = 2.25                      # the west arm's outer posts
WEST_POSTS = (0.7, 3.1, 5.5, 7.9, 10.1)          # s
CORNER = (-21.75, 46.7)   # the corner strip of the north arm: its east edge (x) and south edge (z)
NORTH_POSTS = (-23.0, -20.65, -17.45, -15.2)     # world x, on z 47.55: the middle two frame the burrow's mouth
HEAP_GAP = (7.9, 9.1)                # s: the rail is open over the straw heap
SHELF_HOVELS = ((5.2, 0.15), (8.3, 0.15))        # s, off of the two on the west arm
NORTH_HOVELS = ((-20.6, 49.65), (-16.7, 49.65))
HOVEL_SHELF = (2.0, 1.5, 1.4, 1.8)   # width, depth, front height, back height (against the bank)
HOVEL_GROUND = (2.0, 2.4, 1.7, 1.15) # width, depth, front height, back height
GROUND_HOVELS = ((-12.5, 34.0, 100.0), (-11.6, 31.3, 60.0), (-15.2, 32.1, 20.0), (-17.6, 35.0, 70.0),
                 (-21.6, 34.6, 10.0), (-24.8, 36.7, 30.0))   # x, z, yaw (the front faces +z)
OPEN_HOVEL = 3                       # the one with no front and a bed
PERCH = (0.5, 1.0)                   # s, off of its middle
PERCH_TOP = 3.8                      # world y 4.4: nothing walkable stands above 4.6
PERCH_HALF = 1.3                     # 2.6 m square: a smaller one leaves no room for an agent between rail and seat
PERCH_STAIR = (-1.0, 0.3, 2.2)       # the stair down to the west arm: from x, to x (the perch's frame; 1.3 m wide, or the bake leaves no way up), plan run
STAIR_S, STAIR_RUN, STAIR_W = 2.0, 2.8, 1.5      # the log stair off the west arm's edge
RAMP = (-17.5, 47.4, 4.4, 1.2)       # the plank ramp: top x, z, plan run to the south, width
HEAP = (8.5, 3.4)                    # s, off
BAY_BEDS = (4.3, 6.7, 9.0)           # s, at off 0.9: between the posts
BURROW_HEAD = 2.05                   # the room's ceiling above its floor
BARREL = (-22.3, 48.5)
SACKS = (-15.9, 49.0)
LEAN_TO = (-8.8, 42.3)
FIRE = (-8.5, 36.5)
SEATS = ((-9.4, 37.9), (-10.3, 36.1))
LAMP = (10.2, 2.55)                  # s, off: a pole from the ground at the west arm's outer corner
# What the place command moves and removes lives in WretchesShelvesBuilder (scene names).

NOT_WALKABLE = ("Roof", "Bark", "Yard", "Rail", "Straw", "Bank", "Furniture")
IGNORED = ("Cloth", "Sacks", "Blankets", "Rags")


def P(s, off):
    """World x, z of a place along the diagonal bank."""
    return (F0[0] + D[0] * s + N[0] * off, F0[1] + D[1] * s + N[1] * off)


class Shelves(Court):
    def __init__(self, ground, seed=47):
        super().__init__(seed)
        self.ground = ground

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

    def hovel(self, size, style, open_front=False, high_back=False):
        """A hovel too low to stand in, in its piece's frame (front +z): corner stakes, walls of upright boards and
        wattle, a lean-to roof of bark slabs on poles. `style` picks which side is wattle and whether a rag hangs
        in the doorway. A closed hovel is one solid box; an open one keeps its three walls."""
        w, dep, front, back = size
        walls, frame, rng = self.parts["Walls"], self.parts["Frame"], self.rng
        hw, hd = w * 0.5, dep * 0.5
        if high_back:
            front, back = min(front, back), max(front, back)

        def top(z):
            return back + (front - back) * (z + hd) / dep

        for sx in (-1, 1):
            for z in (-hd + 0.05, hd - 0.05):
                frame.log((sx * (hw - 0.05), -0.25, z), (sx * (hw - 0.05) + rng.uniform(-0.03, 0.03), top(z) + 0.03, z), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        for z in (-hd + 0.05, hd - 0.05):   # plates
            frame.log((-hw - 0.1, top(z) + 0.04, z), (hw + 0.1, top(z) + 0.05, z), 0.04, FRAME, sides=6, rings=3, wobble=0.008)
        wattle_side = -1 if style % 2 else 1
        for sx in (-1, 1):
            line = sx * (hw - 0.05)
            if sx == wattle_side:
                self.wattle(walls, False, -hd + 0.1, hd - 0.1, line, lambda z: top(z) - 0.08)
                for z in (-hd + 0.2, hd - 0.3):   # a board or two leaned against the weave
                    if rng.random() < 0.6:
                        walls.box((line + sx * 0.03, -0.05, z), (line + sx * 0.06, top(z) * rng.uniform(0.6, 0.85), z + rng.uniform(0.16, 0.2)), 1, WOOD)
            else:
                self.plank_wall(walls, False, -hd + 0.06, hd - 0.06, line, lambda z: top(z) - 0.03, ragged=0.1)
        if style % 3 == 0:
            self.wattle(walls, True, -hw + 0.1, hw - 0.1, -hd + 0.05, back - 0.08)
        else:
            self.plank_wall(walls, True, -hw + 0.06, hw - 0.06, -hd + 0.05, back - 0.03, ragged=0.12)
        if not open_front:
            door = (-hw + 0.25, -hw + 0.95) if style % 2 else (hw - 0.95, hw - 0.25)
            for a, b in ((-hw + 0.06, door[0]), (door[1], hw - 0.06)):
                if b - a > 0.1:
                    self.plank_wall(walls, True, a, b, hd - 0.05, front - 0.03, ragged=0.1)
            frame.log((door[0] - 0.03, -0.2, hd - 0.05), (door[0] - 0.03, front, hd - 0.05), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
            frame.log((door[1] + 0.03, -0.2, hd - 0.05), (door[1] + 0.03, front, hd - 0.05), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
            if style % 4 != 3:
                self.hanging("Rags", (door[0], hd - 0.02), (door[1], hd - 0.02), front - 0.02, 0.22 + 0.3 * (style % 2), cols=5, rows=6)
        hi, lo = ((front + 0.08, hd), (back + 0.08, -hd)) if front >= back else ((back + 0.08, -hd), (front + 0.08, hd))
        self.slope_roof(w, hi, lo, boards=0.35 if style % 2 else 0.7)
        if open_front:
            self.collider("Wall_Back", (-hw, 0.0, -hd), (hw, back, -hd + 0.1))
            self.collider("Wall_W", (-hw, 0.0, -hd), (-hw + 0.1, back, hd))
            self.collider("Wall_E", (hw - 0.1, 0.0, -hd), (hw, back, hd))
        else:
            self.collider("Hovel", (-hw, 0.0, -hd), (hw, min(front, back), hd), block=0.1)

    # -- the shelf ---------------------------------------------------------------------------------
    def west_arm(self):
        """The arm along the diagonal bank; frame: x = off - 0.9 (out of the bank), z = s - 5.4 (along it)."""
        s0, s1 = WEST_S
        mid_s, mid_off = (s0 + s1) * 0.5, (WEST_OFF[0] + WEST_OFF[1]) * 0.5
        self.piece("Shelf_West", *P(mid_s, mid_off), YAW_ALONG)
        frame = self.parts["Frame"]
        x0, x1, z0, z1 = WEST_OFF[0] - mid_off, WEST_OFF[1] - mid_off, s0 - mid_s, s1 - mid_s
        self.deck(x0, x1, z0, z1, DECK, "z")
        px = POST_OFF - mid_off
        zs = [s - mid_s for s in WEST_POSTS]
        for i, z in enumerate(zs):
            self.post(frame, px, z, DECK - 0.15, name="Post_%d" % i)
            self.post(frame, -mid_off + 0.05, z, DECK - 0.15, radius=0.08)   # at the bank's foot
        for x in (px, -mid_off + 0.05):
            frame.log((x, DECK - 0.19, z0 - 0.1), (x, DECK - 0.18, z1 + 0.1), 0.07, FRAME, sides=7, rings=9, wobble=0.012)
        stair = STAIR_S - mid_s
        cuts = [(z0, stair - STAIR_W * 0.5 - 0.05), (stair + STAIR_W * 0.5 + 0.05, HEAP_GAP[0] - mid_s), (HEAP_GAP[1] - mid_s, z1)]
        for i, (a, b) in enumerate(cuts):
            self.rail("Rail_%d" % i, (x1 - 0.06, a), (x1 - 0.06, b), DECK + 0.9, DECK - 0.1)
        for a, b in ((zs[1] + 0.15, zs[2] - 0.15), (zs[2] + 0.15, zs[3] - 0.2)):   # tarps over the first two bays
            self.hanging("Cloth", (px + 0.02, a), (px + 0.02, b), DECK - 0.22, 0.14)
        self.walk("Deck_Walk", (0.0, DECK - 0.1, 0.0), (x1 - x0, 0.2, z1 - z0))
        self.end_piece()

    def north_arm(self):
        cx, cz = (NORTH_X[0] + NORTH_X[1]) * 0.5, (NORTH_Z[0] + NORTH_Z[1]) * 0.5
        self.piece("Shelf_North", cx, cz)
        frame = self.parts["Frame"]
        hx, hz = (NORTH_X[1] - NORTH_X[0]) * 0.5, (NORTH_Z[1] - NORTH_Z[0]) * 0.5
        self.deck(-hx, hx, -hz, hz, DECK_NORTH, "x")
        for i, wx in enumerate(NORTH_POSTS):
            self.post(frame, wx - cx, -hz + 0.15, DECK_NORTH - 0.15, name="Post_%d" % i)
        self.post(frame, NORTH_POSTS[-1] - cx, hz - 0.75, DECK_NORTH - 0.15, radius=0.08, name="Post_Back")
        frame.log((-hx - 0.1, DECK_NORTH - 0.19, -hz + 0.15), (hx + 0.1, DECK_NORTH - 0.18, -hz + 0.15), 0.07, FRAME, sides=7, rings=8, wobble=0.012)
        ramp = RAMP[0] - cx
        west_corner = P(WEST_S[1], WEST_OFF[1])[0] - cx + 0.15   # the west arm's corner stands before this edge
        self.rail("Rail_0", (west_corner, -hz + 0.06), (ramp - RAMP[3] * 0.5 - 0.05, -hz + 0.06), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.rail("Rail_1", (ramp + RAMP[3] * 0.5 + 0.05, -hz + 0.06), (hx - 0.06, -hz + 0.06), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.rail("Rail_2", (hx - 0.06, -hz + 0.06), (hx - 0.06, hz - 0.1), DECK_NORTH + 0.9, DECK_NORTH - 0.1)
        self.walk("Deck_Walk", (0.0, DECK_NORTH - 0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        # The corner: the west arm's end crosses this arm's south edge at a slant, which leaves a way too narrow
        # for an agent. A strip of deck under the west arm's end opens the whole end onto this arm.
        cx0, cx1, cz0 = -hx, CORNER[0] - cx, CORNER[1] - cz
        self.deck(cx0, cx1, cz0, -hz, DECK_NORTH, "x")
        self.walk("Corner_Walk", ((cx0 + cx1) * 0.5, DECK_NORTH - 0.1, (cz0 - hz) * 0.5), (cx1 - cx0, 0.2, -hz - cz0))
        self.end_piece()

    def shelf_hovels(self):
        for i, (s, off) in enumerate(SHELF_HOVELS):
            self.piece("ShelfHovel_%d" % (i + 1), *P(s, off), YAW_OUT, y=DECK)
            self.hovel(HOVEL_SHELF, i, high_back=True)
            self.end_piece()
        for i, (x, z) in enumerate(NORTH_HOVELS):
            self.piece("ShelfHovel_%d" % (i + 3), x, z, 180.0, y=DECK_NORTH)
            self.hovel(HOVEL_SHELF, i + 2, high_back=True)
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

    def bay_beds(self):
        """Three beds on the ground under the west arm: the game's floor bed, a split log at its foot, straw."""
        for i, s in enumerate(BAY_BEDS):
            y = self.piece("BayBed_%d" % (i + 1), *P(s, 0.95), YAW_OUT)["Yard"]
            y.log((-0.5, 0.07, 1.0), (0.5, 0.08, 1.02), 0.08, FRAME, sides=7, rings=3, wobble=0.008)
            self.put(FLOOR_BED, (0.0, 0.0, 0.0), 90.0 + self.rng.uniform(-5.0, 5.0))   # the pillow at its +X: toward the bank
            self.put("Clutter_Straw", (self.rng.uniform(-0.3, 0.3), 0.0, 0.5), round(self.rng.uniform(0.0, 360.0), 1), 0.5)
            self.end_piece()

    # -- the burrow --------------------------------------------------------------------------------
    def burrow(self):
        """A room dug into the north bank, in a terrain hole: an earth floor, boarded sides, a boarded back wall
        (a dead end), a ceiling of boards on poles, two posts and a lintel at its mouth, and the piece of bank the
        hole takes away, rebuilt from the terrain's own heights. Frame: the mouth's sill, +z into the bank."""
        g = self.ground
        cell, cols, rows = g["cell"], g["columns"], g["rows"]
        x_min, z_min = g["minX"], g["minZ"]
        width, depth = cell * (cols - 1), cell * (rows - 1)
        ox, oz = x_min + width * 0.5, z_min
        self.piece("Burrow", ox, oz)
        hw, head, rng = width * 0.5, BURROW_HEAD, self.rng
        floor, walls, frame, bank = self.parts["Floor"], self.parts["Walls"], self.parts["Frame"], self.parts["Bank"]
        back = depth - 0.2
        floor.box((-hw, -0.25, 0.0), (hw, 0.0, depth), 0, EARTH, skip=((1, 0),), mode="stone")
        self.walk("Floor_Walk", (0.0, -0.1, back * 0.5), (width - 0.2, 0.2, back))
        heights = [[y - GROUND_WORLD_Y for y in row] for row in g["heights"]]   # [row z][column x], above the yard
        front = min(heights[1])
        mouth = head / front * cell          # where the bank's face is as high as the ceiling
        for sx in (-1, 1):                    # sides: upright boards behind two posts
            self.plank_wall(walls, False, 0.12, back, sx * (hw - 0.07), head + 0.05, thick=0.035, ragged=0.03)
            self.post(frame, sx * (hw - 0.13), 0.75, head, radius=0.07)
            self.collider("Side_%s" % ("W" if sx < 0 else "E"), (sx * hw, 0.0, 0.0), (sx * (hw - 0.14), head, depth))
        self.plank_wall(walls, True, -hw + 0.05, hw - 0.05, back, head + 0.05, thick=0.035, ragged=0.02)
        for y in (0.6, 1.5):
            frame.box((-hw + 0.05, y, back - 0.09), (hw - 0.05, y + 0.08, back - 0.02), 0, FRAME)
        self.collider("Back", (-hw, 0.0, back), (hw, head, depth))
        for xa, xb in walls.rows(-hw + 0.02, hw - 0.02, 0.16):   # ceiling boards on three poles
            walls.box((xa + 0.003, head, mouth - 0.1), (xb - 0.003, head + 0.035, back + 0.05), 2, WOOD)
        for z in (mouth + 0.1, (mouth + back) * 0.5, back - 0.15):
            frame.log((-hw + 0.03, head - 0.05, z), (hw - 0.03, head - 0.04, z), 0.05, FRAME, sides=6, rings=4, wobble=0.008)
        self.collider("Ceiling", (-hw, head, mouth - 0.1), (hw, head + 0.2, depth))
        for i, sx in enumerate((-1, 1)):      # the mouth: two posts and a lintel under the deck
            self.post(frame, sx * (hw - 0.12), 0.22, head - 0.12, radius=0.1, name="Mouth_%d" % i, block=None)
        frame.log((-hw - 0.15, head - 0.09, 0.24), (hw + 0.15, head - 0.08, 0.24), 0.07, FRAME, sides=8, rings=5, wobble=0.01)
        # the bank over the room: the terrain's own surface from the ceiling line up, mapped as the terrain is
        tile = g["tile"]

        def quad(pts):
            base = len(bank.verts)
            blender = [to_blender(p) for p in pts]
            order = [0, 1, 2, 3]
            if _LIB["_normal"](blender[0], blender[1], blender[2])[2] < 0:   # Blender's z is up: the face looks at the sky
                order.reverse()
            bank.verts.extend(blender)
            bank.faces.append([base + i for i in order])
            bank.uvs.append([((pts[i][0] + ox - g["terrainX"]) / tile, (pts[i][2] + oz - g["terrainZ"]) / tile) for i in order])
            bank.mats.append(RUBBLE)
            bank.smooth.append(True)

        xs = [-hw + c * cell for c in range(cols)]
        lip = [head + 0.02] * cols
        for c in range(cols - 1):
            quad([(xs[c], lip[c], mouth), (xs[c + 1], lip[c + 1], mouth), (xs[c + 1], heights[1][c + 1], cell), (xs[c], heights[1][c], cell)])
            for r in range(1, rows - 1):
                quad([(xs[c], heights[r][c], cell * r), (xs[c + 1], heights[r][c + 1], cell * r),
                      (xs[c + 1], heights[r + 1][c + 1], cell * (r + 1)), (xs[c], heights[r + 1][c], cell * (r + 1))])
        def cheek(pts):
            """A two-sided upright face of bank rock (the hole's own sides, seen past the boards)."""
            for order in (list(range(len(pts))), list(reversed(range(len(pts))))):
                base = len(bank.verts)
                bank.verts.extend(to_blender(pts[i]) for i in order)
                bank.faces.append([base + i for i in range(len(pts))])
                bank.uvs.append([((pts[i][0] + pts[i][2]) / tile * 2.0, pts[i][1] / tile * 2.0) for i in order])
                bank.mats.append(RUBBLE)
                bank.smooth.append(False)

        for c in (0, cols - 1):
            x = xs[c]
            for r in range(rows - 1):
                cheek([(x, -0.25, cell * r), (x, -0.25, cell * (r + 1)), (x, heights[r + 1][c], cell * (r + 1)), (x, max(heights[r][c], -0.25), cell * r)])
        for c in range(cols - 1):
            cheek([(xs[c], -0.25, depth), (xs[c + 1], -0.25, depth), (xs[c + 1], heights[rows - 1][c + 1], depth), (xs[c], heights[rows - 1][c], depth)])
        top = max(max(row) for row in heights[1:])
        self.collider("Bank", (-hw, head + 0.2, mouth + 0.25), (hw, top - 0.15, depth))
        for _ in range(3):
            self.put("Clutter_Straw", (rng.uniform(-hw + 0.5, hw - 0.5), 0.0, rng.uniform(0.6, back - 0.4)), round(rng.uniform(0.0, 360.0), 1), 0.5)
        self.sack(hw - 0.5, back - 0.35, 0.4)
        self.hole = [x_min, z_min, x_min + width, z_min + depth]
        self.end_piece()

    # -- the yard ----------------------------------------------------------------------------------
    def ground_hovels(self):
        for i, (x, z, yaw) in enumerate(GROUND_HOVELS):
            self.piece("Hovel_%d" % (i + 1), x, z, yaw)
            self.hovel(HOVEL_GROUND, i + 1, open_front=i == OPEN_HOVEL)
            if i == OPEN_HOVEL:
                self.put(FLOOR_BED, (0.25, 0.0, -0.1), 270.0)   # the pillow toward the back
                self.put("Clutter_Straw", (-0.5, 0.0, 0.3), 40.0, 0.5)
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
        self.hole = None
        self.west_arm()
        self.north_arm()
        self.shelf_hovels()
        self.perch()
        self.log_stair()
        self.ramp()
        self.heap()
        self.bay_beds()
        self.burrow()
        self.ground_hovels()
        self.lean_to()
        self.fire()
        self.lamp()
        self.goods()


def main():
    out = os.path.dirname(_HERE)
    with open(os.path.join(_HERE, "wretches_shelves_ground.json")) as f:
        ground = json.load(f)
    shelves = Shelves(ground)
    shelves.build()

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
    mats = materials()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "groundWorldY": GROUND_WORLD_Y, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(shelves.pieces.values()), "hole": shelves.hole,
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
