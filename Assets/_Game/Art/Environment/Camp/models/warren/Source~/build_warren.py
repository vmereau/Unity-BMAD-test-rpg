"""Area 1 Warren: the camp's oldest worker quarter, stacked against the west bank behind the canteen. A plank
gallery on bark posts with three huts on it and three sleeping bays under it, a lookout above its north end, a
two-floor loft house, a twin hut on stilts with a landing and a plank stair, two plank bridges that join them at
one level, the drinking den and a sleeping shed against the inner palisade, the court's fire, seats and straw heap,
a tarp lean-to and the latrine corner, piece by piece. Beds a player can use are the game's floor bed, placed by
the builder (WarrenBuilder.Place): none is modelled here.

Run in Blender (5.x):  blender -b -P build_warren.py
or from a session:      runpy.run_path(r"...\\build_warren.py", run_name="__main__")

Writes  ../Warren.fbx, ../Warren.json (pieces with their walk boxes, colliders, Not Walkable volumes, lanterns,
        lights and goods, which WarrenBuilder and the tests read) and Warren.blend (the built objects only: this
        script is the source).

The carpentry of decks, posts, rails and stairs is the Wretches' Shelves', the huts are the east court's, the mesh
helpers, materials and export the warehouse's: this script loads build_wretches_shelves.py as a library, which
loads the two others (Camp/CLAUDE.md -> One wood, by construction). In Unity the wood slots are remapped to the hut
shell's materials and a few parts take a material of their own by name (WarrenBuilder.PartMaterials).

Frame: the prefab's root stands unturned at CENTRE on the court's ground (GROUND_WORLD_Y); x east, z north, y up
from that ground. Every piece is modelled round its own origin and placed by its WORLD x, z and yaw, as
WARREN_CONCEPTS.md -> Build brief gives them (differences: its *As built*). The pieces along the bank are laid out
in the bank's frame: B(u, v) is the world point u metres along the bank's foot and v metres out of it.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_SHELVES = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "wretches shelves", "Source~", "build_wretches_shelves.py"),
                          run_name="wretches_shelves_lib")
_EAST, _LIB = _SHELVES["_EAST"], _SHELVES["_LIB"]
Mesh, norm, cross, materials, export, to_blender = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender"))
WOOD, FRAME, PALE, ROPE, TAR, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "PALE", "ROPE", "TAR", "TARP"))
Court, House, Shelves, _Meshes = _EAST["Court"], _EAST["House"], _SHELVES["Shelves"], _EAST["_Meshes"]
EAVE, POST, BOARD = _EAST["EAVE"], _EAST["POST"], _EAST["BOARD"]
CLOTH = TARP                          # every cloth part takes its own material in Unity, by part name
FLOOR_BED = "Bed_FloorPallet"         # not a kit prop: the builder places the bed prefab of that name

# --- Build brief (world x, z) ---------------------------------------------------------------------
CENTRE = (-38.0, 19.0)               # the root
GROUND_WORLD_Y = 0.5                 # the court; the bank's foot is 0.1 higher, the palisade's 0.06 either way
DECK = 2.6                           # the upper level above the court (world y 3.1): gallery, bridges, loft floor, landing
LOOK = 3.8                           # the lookout's deck (world y 4.3)
BANK_O = (-49.0, 14.5)               # the bank's frame: origin at its foot, south
BANK_D = (0.29465, 0.95562)          # along the foot, north
BANK_N = (0.95562, -0.29465)         # out of the bank, into the court
BANK_YAW = 17.14                     # a piece's +z along BANK_D, its +x along BANK_N
BANK_RISE = 0.1                      # the ground at the bank's foot above the court
GALLERY_U = (2.0, 12.9)              # the gallery's deck along the bank ...
GALLERY_V = (0.0, 4.2)               # ... and out of it; the huts stand on v 0.1..2.7, the walk is v 2.7..4.2
GALLERY_POSTS = (2.1, 5.35, 8.5, 11.6, 12.8)   # u, on v 0.2, 2.7 and 4.1
GALLERY_HUTS = (3.8, 6.9, 10.1)      # u of each hut's middle (2.6 across, 2.8 along); a bay with a floor bed under each
HUT_HALF = (1.3, 1.4)                # a gallery hut: across its ridge (v), along it (u)
BRIDGE_GAP = (5.75, 7.3)             # u: the rail is open where the west bridge lands
HEAP_GAP = (2.0, 3.2)                # u: and over the straw heap
LANE_V = (2.8, 4.1)                  # the stairs' width on the gallery's walk
LOG_STAIR_RUN = 3.57                 # the log stair, off the gallery's south end down to the court
LOOKOUT_U = (13.0, 15.6)             # the lookout's deck
LOOKOUT_V = (1.1, 4.1)
LOOKOUT_POST_V = (1.25, 3.6)         # its posts: the deck's court side overhangs worker-hut-02 (13)'s eave
LOOKOUT_STAIR_RUN = 2.2              # its steps, down onto the gallery's walk
LOFT = (-38.6, 19.5)                 # 4.5 (x) by 5.5 (z) m, two floors, ridge north-south
LOFT_HALF = (2.25, 2.75)
BRIDGE_Z, BRIDGE_W = 19.5, 1.4
BRIDGE_WEST = (-43.35, -40.85)       # world x: under the gallery's edge to the loft's west wall
BRIDGE_EAST = (-36.35, -34.9)        # the loft's east wall to the landing
STILT = (-32.4, 19.4)                # 2.8 (x) by 6.2 (z) m on posts, ridge north-south, two doors west
STILT_HALF = (1.4, 3.1)
STILT_DOORS = ((-2.3, -1.3), (1.1, 2.1))       # along its west wall (z)
LANDING_X = (-2.6, -1.4)             # the stilt hut's frame: the landing along its west wall
PLATFORM = (-3.9, -2.6, -4.3, -1.8)  # the stair's head, between the landing and the loft: x, x, z, z
STILT_STAIR = (-3.7, 1.2, 3.6)       # the plank stair east from the platform: its middle z, width, plan run
DEN = (-40.6, 11.2)                  # 6 (x) by 3.2 (z) m against the inner palisade, open to the north; its west
                                     # end stands 1.9 m east of the log stair's foot, the way from the court to it
DEN_HALF = (3.0, 1.6)
DEN_ROOF = (2.9, 2.3)                # underside of the roof at the open front and at the palisade
SHED = (-34.1, 10.8)                 # 7 (x) by 2.5 (z) m, the same way round, end to end with the den
SHED_HALF = (3.5, 1.25)
SHED_ROOF = (2.7, 2.15)
FIRE = (-40.4, 15.2)                 # 1.8 m off the den's front: the way west to the log stair passes south of it
SEATS = ((-38.9, 15.0), (-40.9, 16.4))
HEAP = (-43.6, 15.7)
LEAN_TO = (-27.2, 23.2)              # a tarp on four poles, 2.4 (x) by 2.6 (z) m, one bed
LATRINE = (-47.3, 10.3)              # trench and pole seat behind two wattle screens, in the south-west corner
# What the place command removes lives in WarrenBuilder (scene names).

NOT_WALKABLE = ("Roof", "Yard", "Rail", "Straw", "Furniture")
IGNORED = ("Sacks", "Blankets", "Cloth", "Marks", "Rushes", "Hang")


def B(u, v):
    """World x, z of a place along the bank."""
    return (BANK_O[0] + BANK_D[0] * u + BANK_N[0] * v, BANK_O[1] + BANK_D[1] * u + BANK_N[1] * v)


class Warren(Shelves):
    def __init__(self, seed=61):
        Court.__init__(self, seed)

    def piece(self, name, wx, wz, yaw=0.0, y=0.0):
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        self._piece = {"name": name, "position": [round(wx - CENTRE[0], 4), round(y, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                       "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [],
                       "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        return self.parts

    # -- helpers -----------------------------------------------------------------------------------
    def moved(self, offset, build, prefix=""):
        """Runs `build` (which models round the piece's origin) and moves everything it made by `offset`; the boxes
        it recorded get `prefix` before their names, so two huts of one piece never share a child's name."""
        p = self._piece
        marks = {k: len(m.verts) for k, m in p["meshes"].items()}
        lists = ("walk", "colliders", "notWalkable", "lanterns", "lights", "goods")
        counts = {k: len(p[k]) for k in lists}
        doors = len(self.doors)
        build()
        dx, dy, dz = offset
        for k, m in p["meshes"].items():
            for i in range(marks.get(k, 0), len(m.verts)):
                v = m.verts[i]
                m.verts[i] = (v[0] - dx, v[1] - dz, v[2] + dy)   # to_blender: (-x, -z, y)
        for k in lists:
            for e in p[k][counts[k]:]:
                key = "centre" if "centre" in e else "position"
                e[key] = [round(e[key][i] + offset[i], 4) for i in range(3)]
                if "name" in e:
                    e["name"] = prefix + e["name"]
        for d in self.doors[doors:]:
            d["wall"] = prefix + d["wall"]

    def crop(self, part, faces_from, top):
        """Drops the faces of `part` made since `faces_from` that reach above `top` (a lower floor's gable boards)."""
        m = self.parts[part]
        keep = [i for i in range(len(m.faces)) if i < faces_from or max(m.verts[v][2] for v in m.faces[i]) <= top]
        for attr in ("faces", "uvs", "mats", "smooth"):
            setattr(m, attr, [getattr(m, attr)[i] for i in keep])

    def hut(self, prefix, h, at, side_doors=(), gable_doors=(), inside=None):
        """An east court board hut (shell and roof) of house `h`, its floor's middle at `at` in the piece's frame."""
        def build():
            self.shell(h, side_doors=side_doors, gable_doors=gable_doors)
            self.roof(h)
            if inside:
                inside()
        self.moved(at, build, prefix)

    def flight(self, name, a, b, width, steps, log=False):
        """A straight stair along x or z from `a`, the middle of its top edge (x, y, z), down to `b`, the middle of
        its foot: treads that overlap (a gap is an edge to the bake: Prefabs/World/WretchesShelves/CLAUDE.md), the
        first one reaching under the upper floor's edge, two stringers, and a tilted walk box for the player."""
        stair = self.parts["Stair"]
        rise, hx, hz = a[1] - b[1], b[0] - a[0], b[2] - a[2]
        run = math.hypot(hx, hz)
        d = (hx / run, 0.0, hz / run)
        side = (-d[2], 0.0, d[0])
        thick, half = (0.11 if log else 0.045), run / steps * 0.5 + 0.02
        for k in range(1, steps):
            y, back = a[1] - k * rise / steps, half + (0.17 if k == 1 else 0.0)
            mid = k * run / steps + (half - back) * 0.5
            stair.framed((a[0] + d[0] * mid, y - thick * 0.5, a[2] + d[2] * mid), d, (0.0, 1.0, 0.0), side,
                         ((back + half) * 0.5, thick * 0.5, width * 0.5), 2, FRAME if log else WOOD)
        length = math.hypot(rise, run)
        ax = (d[0] * run / length, -rise / length, d[2] * run / length)
        ay = (d[0] * rise / length, run / length, d[2] * rise / length)
        centre = [(a[i] + b[i]) * 0.5 for i in range(3)]
        for s in (-1, 1):
            o = (centre[0] + side[0] * s * (width * 0.5 - 0.1), centre[1] - 0.17, centre[2] + side[2] * s * (width * 0.5 - 0.1))
            stair.framed(o, ax, ay, side, (length * 0.5 + 0.1, 0.07, 0.035), 0, FRAME)
        pitch = math.degrees(math.atan2(rise, run))
        centre[1] -= 0.05
        if abs(d[2]) > 0.5:
            self.walk(name, centre, (width, 0.1, length), (pitch * d[2], 0.0, 0.0))
        else:
            self.walk(name, centre, (length, 0.1, width), (0.0, 0.0, -pitch * d[0]))

    def slope_rail(self, name, a, b, height=0.95):
        """A pole rail beside a stair along z, from `a` to `b` (x, y, z on the stair's line), on three thin posts."""
        rail = self.parts["Rail"]
        for t in (0.02, 0.5, 0.98):
            p = [a[i] + (b[i] - a[i]) * t for i in range(3)]
            rail.log((p[0], p[1] - 0.15, p[2]), (p[0], p[1] + height + 0.06, p[2]), 0.028, FRAME, sides=5, rings=3, wobble=0.006)
        rail.log((a[0], a[1] + height, a[2]), (b[0], b[1] + height, b[2]), 0.03, FRAME, sides=6, rings=4, wobble=0.012)
        mid = [(a[i] + b[i]) * 0.5 for i in range(3)]
        length = math.dist(a, b)
        if abs(b[2] - a[2]) > abs(b[0] - a[0]):
            pitch = -math.degrees(math.atan2(b[1] - a[1], b[2] - a[2]))
            self.collider(name, (mid[0] - 0.05, mid[1] - 0.1, mid[2] - length * 0.5), (mid[0] + 0.05, mid[1] + height + 0.05, mid[2] + length * 0.5), (pitch, 0.0, 0.0))
        else:
            pitch = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
            self.collider(name, (mid[0] - length * 0.5, mid[1] - 0.1, mid[2] - 0.05), (mid[0] + length * 0.5, mid[1] + height + 0.05, mid[2] + 0.05), (0.0, 0.0, pitch))

    def lean_roof(self, x0, x1, hi, lo, over=0.25, name="Roof"):
        """A single slope of rough boards from its high plate `hi` (y, z) down to its low plate `lo`, from x0 to
        x1: pole rafters under it, two lashed weight poles on it (no bark: WARREN_CONCEPTS.md -> Answers)."""
        roof, rng = self.parts["Roof"], self.rng
        dy, dz = lo[0] - hi[0], lo[1] - hi[1]
        run = math.hypot(dy, dz)
        down, sign = (0.0, dy / run, dz / run), (1.0 if dz > 0 else -1.0)
        normal = (0.0, abs(dz) / run, -dy * sign / run)
        slope = run + over * 2.0
        start = [0.0, hi[0] - down[1] * over + 0.07, hi[1] - down[2] * over]
        for xa, xb in roof.rows(x0 - 0.2, x1 + 0.2, 0.16):
            if rng.random() < 0.03:
                continue   # a board gone: a stripe of sun
            ln = slope + rng.uniform(-0.14, 0.04)
            o = [(xa + xb) * 0.5, start[1] + down[1] * ln * 0.5 + normal[1] * 0.02, start[2] + down[2] * ln * 0.5 + normal[2] * 0.02]
            roof.framed(o, down, normal, (1.0, 0.0, 0.0), (ln * 0.5, 0.015, (xb - xa) * 0.5 - 0.003), 0, WOOD)
        n = max(3, int((x1 - x0) / 1.2) + 1)
        for i in range(n):
            x = x0 + 0.1 + i * (x1 - x0 - 0.2) / (n - 1)
            roof.log((x, start[1] - 0.04, start[2]), (x, start[1] - 0.04 + down[1] * slope, start[2] + down[2] * slope), 0.04, FRAME, sides=6, rings=3, wobble=0.006)
        for t in (0.3, 0.75):
            c = [start[k] + down[k] * slope * t + normal[k] * 0.085 for k in range(3)]
            roof.log((x0 - 0.3, c[1], c[2]), (x1 + 0.3, c[1] + 0.01, c[2]), 0.04, FRAME, sides=6, rings=5, wobble=0.012)
            for x in (x0 - 0.15, x1 + 0.15):
                roof.framed((x, c[1] - normal[1] * 0.03, c[2] - normal[2] * 0.03), (1.0, 0.0, 0.0), normal, down, (0.03, 0.055, 0.055), 0, ROPE)
        mid = [start[k] + down[k] * slope * 0.5 for k in range(3)]
        pitch = math.degrees(math.atan2(-dy, abs(dz))) * sign
        self.collider(name, (x0 - 0.2, mid[1] - 0.07, mid[2] - slope * 0.5), (x1 + 0.2, mid[1] + 0.07, mid[2] + slope * 0.5), (pitch, 0.0, 0.0))

    def open_shed(self, hx, hz, high, low, posts):
        """A board roof on bark posts, open to the north (+z, its high side), boarded at its two ends and along its
        back, where the palisade stands."""
        frame, walls = self.parts["Frame"], self.parts["Walls"]
        for i, x in enumerate(posts):
            self.post(frame, x, hz - 0.1, high, name="Post_%d" % i)
            self.post(frame, x, -hz + 0.1, low, radius=0.08)
        for z, top in ((hz - 0.1, high), (-hz + 0.1, low)):   # plates
            frame.log((-hx - 0.12, top + 0.03, z), (hx + 0.12, top + 0.04, z), 0.06, FRAME, sides=7, rings=6, wobble=0.01)

        def under(z):
            return low + (high - low) * (z + hz) / (2.0 * hz)

        for i, x in enumerate((-hx + 0.03, hx - 0.03)):
            for y in (0.5, 1.5):
                frame.box((x - 0.04, y, -hz + 0.1), (x + 0.04, y + 0.07, hz - 0.2), 2, FRAME)
            self.plank_wall(walls, False, -hz + 0.05, hz - 0.15, x, lambda z: under(z) - 0.03)
            self.collider("End_%s" % "WE"[i], (x - 0.07, 0.0, -hz), (x + 0.07, low, hz - 0.1))
        for y in (0.5, 1.5):
            frame.box((-hx + 0.05, y, -hz + 0.07), (hx - 0.05, y + 0.07, -hz + 0.13), 0, FRAME)
        self.plank_wall(walls, True, -hx + 0.05, hx - 0.05, -hz + 0.04, low - 0.03, ragged=0.1)
        self.collider("Back", (-hx, 0.0, -hz - 0.03), (hx, low, -hz + 0.11))
        self.lean_roof(-hx, hx, (high + 0.08, hz - 0.1), (low + 0.08, -hz + 0.1))

    def bench(self, name, a, b, y=0.0, seat=0.44):
        """A plank on two log blocks between two points (x, z)."""
        f = self.parts["Furniture"]
        along_x = abs(b[0] - a[0]) > abs(b[1] - a[1])
        lo, hi = ((a[0], y + seat - 0.045, a[1] - 0.15), (b[0], y + seat, a[1] + 0.15)) if along_x else ((a[0] - 0.15, y + seat - 0.045, a[1]), (a[0] + 0.15, y + seat, b[1]))
        f.box(lo, hi, 0 if along_x else 2, WOOD)
        for t in (0.15, 0.85):
            x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            f.log((x, y, z), (x, y + seat - 0.045, z), 0.12, FRAME, sides=8, rings=2, wobble=0.0)
        self.collider(name, (lo[0], y, lo[2]), (hi[0], y + seat, hi[2]), block=0.1)

    # -- the bank row ------------------------------------------------------------------------------
    def bank_row(self):
        """The gallery along the bank's foot; frame: x = v - 2.1 (out of the bank), z = u - 7.45 (along it)."""
        uc, vc = (GALLERY_U[0] + GALLERY_U[1]) * 0.5, (GALLERY_V[0] + GALLERY_V[1]) * 0.5
        self.piece("BankRow", *B(uc, vc), BANK_YAW)
        frame, walls, rng, g = self.parts["Frame"], self.parts["Walls"], self.rng, BANK_RISE
        x0, x1, z0, z1 = GALLERY_V[0] - vc, GALLERY_V[1] - vc, GALLERY_U[0] - uc, GALLERY_U[1] - uc
        self.deck(x0, x1, z0, z1, DECK, "z")
        self.walk("Deck_Walk", (0.0, DECK - 0.1, 0.0), (x1 - x0, 0.2, z1 - z0))
        rows = (0.2 - vc, 2.7 - vc, 4.1 - vc)
        for i, u in enumerate(GALLERY_POSTS):
            z = u - uc
            self.post(frame, rows[0], z, DECK - 0.15, radius=0.08)   # in the bank's foot
            self.post(frame, rows[1], z, DECK - 0.15, name="Inner_%d" % i)
            self.post(frame, rows[2], z, DECK - 0.15, name="Outer_%d" % i)
            if i in (0, 2):   # a brace at every second post, along the edge: nobody walks into it
                frame.log((rows[2], 1.35, z), (rows[2], DECK - 0.3, z + 1.0), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        for x in rows:
            frame.log((x, DECK - 0.19, z0 - 0.1), (x, DECK - 0.18, z1 + 0.1), 0.07, FRAME, sides=7, rings=9, wobble=0.012)
        # under the deck: boards against the bank, wattle between the bays, a floor bed in each
        for y in (0.7, 1.7):
            frame.box((rows[0] + 0.04, y, z0 + 0.1), (rows[0] + 0.1, y + 0.07, z1 - 0.1), 2, FRAME)
        self.plank_wall(walls, False, z0 + 0.1, z1 - 0.1, rows[0] + 0.13, DECK - 0.25, ragged=0.12)
        self.collider("Bays_Back", (rows[0] - 0.05, 0.0, z0), (rows[0] + 0.18, DECK - 0.2, z1))
        for i, u in enumerate(GALLERY_POSTS[1:3]):
            self.wattle(walls, True, rows[0] + 0.25, rows[1] - 0.2, u - uc, 1.7)
            self.collider("Screen_%d" % i, (rows[0] + 0.2, 0.0, u - uc - 0.05), (rows[1] - 0.15, 1.7, u - uc + 0.05), block=0.1)
        for u in GALLERY_HUTS:
            z = u - uc
            self.put(FLOOR_BED, (1.2 - vc, g, z + rng.uniform(-0.05, 0.05)), round(180.0 + rng.uniform(-5.0, 5.0), 1))
            self.put("Clutter_Straw", (2.0 - vc, g, z + rng.uniform(-0.6, 0.6)), round(rng.uniform(0.0, 360.0), 1), 0.5)
            self.sack(0.75 - vc, z - 0.95, 0.36, y=g)
        # the three huts on it: doors to the walk
        hc, hr = HUT_HALF
        wall = hc - POST - BOARD - 0.45
        for i, u in enumerate(GALLERY_HUTS):
            def inside(i=i):
                self.pallet("Pallet", -wall, 0.25 if i % 2 else -0.25)
                self.sack(0.55, (hr - 0.45) * (1 if i % 2 else -1), 0.38)
                self.straw((-0.2, -0.6), (0.6, 0.6), 1)
            self.hut("Hut%d_" % (i + 1), House("z", hc, hr), (1.4 - vc, DECK, u - uc), side_doors=[(1, -0.5, 0.5)], inside=inside)
        # rails: the outer edge (open at the bridge and over the straw heap, the lookout's steps take over at the
        # north end) and the two ends beside the stairs
        edge = x1 - 0.06
        self.rail("Rail_Out_A", (edge, HEAP_GAP[1] - uc), (edge, BRIDGE_GAP[0] - uc), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_Out_B", (edge, BRIDGE_GAP[1] - uc), (edge, z1 - LOOKOUT_STAIR_RUN - 0.15), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_South", (x0 + 0.1, z0 + 0.06), (LANE_V[0] - vc - 0.05, z0 + 0.06), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_North", (x0 + 0.1, z1 - 0.06), (LANE_V[0] - vc - 0.05, z1 - 0.06), DECK + 0.95, DECK - 0.1)
        # the log stair off the south end, down to the court
        lane = (LANE_V[0] + LANE_V[1]) * 0.5 - vc
        self.flight("LogStair_Walk", (lane, DECK, z0), (lane, 0.0, z0 - LOG_STAIR_RUN), LANE_V[1] - LANE_V[0], 10, log=True)
        self.end_piece()

    def lookout(self):
        """The platform above the gallery's north end; frame as the gallery's, round its own middle."""
        uc, vc = (LOOKOUT_U[0] + LOOKOUT_U[1]) * 0.5, (LOOKOUT_V[0] + LOOKOUT_V[1]) * 0.5
        self.piece("Lookout", *B(uc, vc), BANK_YAW)
        frame, f = self.parts["Frame"], self.parts["Furniture"]
        hx, hz = (LOOKOUT_V[1] - LOOKOUT_V[0]) * 0.5, (LOOKOUT_U[1] - LOOKOUT_U[0]) * 0.5
        self.deck(-hx, hx, -hz, hz, LOOK, "z")
        self.walk("Lookout_Walk", (0.0, LOOK - 0.1, 0.0), (hx * 2.0, 0.2, hz * 2.0))
        px = (LOOKOUT_POST_V[0] - vc, LOOKOUT_POST_V[1] - vc)
        for i, (x, z) in enumerate(((px[0], -hz + 0.15), (px[0], hz - 0.15), (px[1], -hz + 0.15), (px[1], hz - 0.15))):
            self.post(frame, x, z, LOOK - 0.15, name="Post_%d" % i)
        for x in px:
            frame.log((x, LOOK - 0.19, -hz - 0.1), (x, LOOK - 0.18, hz + 0.1), 0.07, FRAME, sides=7, rings=4, wobble=0.01)
        frame.log((px[0], 2.2, hz - 0.15), (px[0], LOOK - 0.3, 0.2), 0.045, FRAME, sides=6, rings=3, wobble=0.008)   # braces
        frame.log((px[1], 2.4, -hz + 0.15), (px[1], LOOK - 0.3, -hz + 1.1), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        lane = ((LANE_V[0] - vc), (LANE_V[1] - vc))
        self.rail("Rail_North", (-hx + 0.05, hz - 0.05), (hx - 0.05, hz - 0.05), LOOK + 0.95, LOOK - 0.1)
        self.rail("Rail_Court", (hx - 0.05, -hz + 0.05), (hx - 0.05, hz - 0.05), LOOK + 0.95, LOOK - 0.1)
        self.rail("Rail_Bank", (-hx + 0.05, -hz + 0.05), (-hx + 0.05, hz - 0.05), LOOK + 0.95, LOOK - 0.1)
        self.rail("Rail_South", (-hx + 0.05, -hz + 0.05), (lane[0] - 0.08, -hz + 0.05), LOOK + 0.95, LOOK - 0.1)
        self.bench("Bench", (-hx + 0.3, -0.8), (-hx + 0.3, 0.8), y=LOOK)
        mid = (lane[0] + lane[1]) * 0.5
        self.flight("Steps_Walk", (mid, LOOK, -hz), (mid, DECK, -hz - LOOKOUT_STAIR_RUN), lane[1] - lane[0], 5)
        for i, x in enumerate((lane[0] - 0.04, lane[1] + 0.04)):
            # the bank side starts a quarter up: the gallery's last hut is the rail there, and its doorway stays clear
            t = 0.0 if i else 0.25
            self.slope_rail("Rail_Steps_%d" % i, (x, DECK + (LOOK - DECK) * t, -hz - LOOKOUT_STAIR_RUN * (1.0 - t)), (x, LOOK, -hz))
        self.end_piece()

    # -- the loft house and the bridges ------------------------------------------------------------
    def loft_house(self):
        self.piece("LoftHouse", *LOFT)
        hc, hr = LOFT_HALF
        h = House("z", hc, hr)
        frame, walls = self.parts["Frame"], self.parts["Walls"]
        # the ground floor: the hut shell without its gables, one door in the south end
        faces, colliders = len(walls.faces), len(self._piece["colliders"])
        self.moved((0.0, 0.0, 0.0), lambda: self.shell(h, gable_doors=[(-1, -0.5, 0.5)]), "Ground_")
        self.crop("Walls", faces, EAVE + 0.02)
        self._piece["colliders"][colliders:] = [c for c in self._piece["colliders"][colliders:] if not c["name"].endswith("_Gable")]
        self.crate("Ground_Crate", 1.2, 1.9, 0.55, 0.45, 12.0)
        self.crate("Ground_Box", -1.45, 2.0, 0.5, 0.34, -8.0)
        self.barrel(self.parts["Furniture"], "Ground_Barrel", 1.55, -1.9, radius=0.28, height=0.8)
        self.sack(-1.4, -1.6)
        self.sack(-1.5, -0.9, 0.38)
        self.sack(-1.3, -1.25, 0.34, y=0.3)
        self.straw((-0.8, -1.5), (0.8, 1.5), 3)
        # the floor between: round beams whose ends stand out of the walls, planks on them
        for z in (-2.2, -1.1, 0.0, 1.1, 2.2):
            frame.log((-hc - 0.28, EAVE - 0.07, z), (hc + 0.28, EAVE - 0.06, z), 0.075, FRAME, sides=8, rings=5, wobble=0.008)
        inner = hc - POST - BOARD
        self.deck(-inner, inner, -hr + POST + BOARD, hr - POST - BOARD, DECK, "z")
        self.walk("Loft_Walk", (0.0, DECK - 0.1, 0.0), (hc * 2.0, 0.2, hr * 2.0))

        def loft():
            self.shell(h, side_doors=[(-1, -0.5, 0.5), (1, -0.5, 0.5)])
            self.roof(h)
            wall = hc - POST - BOARD - 0.45
            self.pallet("Pallet_N", wall, 1.55)
            self.pallet("Pallet_S", -wall, -1.55)
            self.crate("Crate", 0.3, -2.2, 0.5, 0.45, 6.0)
            self.sack(-1.5, 1.9)
            self.straw((-0.6, -1.0), (0.6, 1.0), 2)

        self.moved((0.0, DECK, 0.0), loft, "Loft_")
        self.end_piece()

    def bridge(self, name, x0, x1, rail_from, lantern=False):
        """Planks on two round stringers along x at BRIDGE_Z, a pole rail on each side. `rail_from`: where the
        north and the south rail start (world x), past the floor the bridge leaves."""
        cx, hw = (x0 + x1) * 0.5, BRIDGE_W * 0.5
        self.piece(name, cx, BRIDGE_Z)
        frame, top = self.parts["Frame"], DECK - 0.012   # a hair under the floors it joins
        a, b = x0 - cx, x1 - cx
        self.deck(a, b, -hw, hw, top, "x")
        for z in (-hw + 0.15, hw - 0.15):
            frame.log((a - 0.25, top - 0.2, z), (b + 0.05, top - 0.19, z), 0.075, FRAME, sides=7, rings=5, wobble=0.01)
        self.walk("Bridge_Walk", (0.0, top - 0.1, 0.0), (b - a, 0.2, BRIDGE_W))
        for i, (z, start) in enumerate(((hw - 0.05, rail_from[0]), (-hw + 0.05, rail_from[1]))):
            self.rail("Rail_%s" % "NS"[i], (start - cx, z), (b - 0.08, z), DECK + 0.95, DECK - 0.1)
        if lantern:   # a leaning pole from the court, by the loft's upper door
            y = self.parts["Yard"]
            px, pz = b - 0.3, hw + 0.25
            y.log((px + 0.12, -0.5, pz + 0.1), (px, DECK + 1.9, pz), 0.055, FRAME, sides=8, rings=8, wobble=0.012)
            y.log((px, DECK + 1.68, pz + 0.08), (px, DECK + 1.74, pz - 0.62), 0.03, FRAME, sides=6, rings=3, wobble=0.004)
            y.log((px, DECK + 1.2, pz - 0.04), (px, DECK + 1.68, pz - 0.42), 0.022, FRAME, sides=5, rings=2, wobble=0.0)
            for k in range(3):
                y.box((px - 0.08, DECK + 0.3 + k * 0.035, pz - 0.08), (px + 0.08, DECK + 0.325 + k * 0.035, pz + 0.08), 0, ROPE)
            self._piece["lanterns"].append({"name": "Lantern", "position": [round(px, 3), DECK + 1.66, round(pz - 0.55, 3)], "out": [0.0, 0.0, -1.0]})
            self.collider("Pole", (px - 0.06, 0.0, pz - 0.06), (px + 0.18, DECK + 1.9, pz + 0.16), block=0.1)
        self.end_piece()

    def bridges(self):
        # the gallery's edge crosses the west bridge at a slant: each rail starts where the gallery's own stops
        hw = BRIDGE_W * 0.5

        def edge(z):
            u = (z - BANK_O[1] - BANK_N[1] * (GALLERY_V[1] - 0.06)) / BANK_D[1]
            return B(u, GALLERY_V[1] - 0.06)[0]

        self.bridge("Bridge_West", BRIDGE_WEST[0], BRIDGE_WEST[1], (edge(BRIDGE_Z + hw - 0.05) + 0.05, edge(BRIDGE_Z - hw + 0.05) + 0.05), lantern=True)
        self.bridge("Bridge_East", BRIDGE_EAST[0], BRIDGE_EAST[1], (BRIDGE_EAST[0] + 0.1, BRIDGE_EAST[0] + 0.1))

    # -- the stilt hut -----------------------------------------------------------------------------
    def stilt_hut(self):
        self.piece("StiltHut", *STILT)
        hc, hr = STILT_HALF
        h = House("z", hc, hr)
        frame, rng = self.parts["Frame"], self.rng
        lx0, lx1 = LANDING_X
        px0, px1, pz0, pz1 = PLATFORM
        self.deck(lx0, hc, -hr, hr, DECK, "z")
        self.walk("Floor_Walk", ((lx0 + hc) * 0.5, DECK - 0.1, 0.0), (hc - lx0, 0.2, hr * 2.0))
        self.deck(px0, px1, pz0, pz1, DECK, "z")
        self.walk("Platform_Walk", ((px0 + px1) * 0.5, DECK - 0.1, (pz0 + pz1) * 0.5), (px1 - px0, 0.2, pz1 - pz0))
        k = 0
        for x in (lx0 + 0.1, -hc + 0.1, hc - 0.1):
            for z in (-hr + 0.2, 0.0, hr - 0.2):
                if x == lx0 + 0.1 and z == 0.0:
                    continue   # the walk under the east bridge stays clear
                self.post(frame, x, z, DECK - 0.15, name="Post_%d" % k)
                k += 1
            frame.log((x, DECK - 0.19, -hr - 0.1), (x, DECK - 0.18, hr + 0.1), 0.07, FRAME, sides=7, rings=7, wobble=0.012)
        self.post(frame, px0 + 0.1, pz0 + 0.1, DECK - 0.15, name="Post_Platform")
        for z in (pz0 + 0.1, pz1 - 0.1):
            frame.log((px0 - 0.1, DECK - 0.19, z), (lx0 + 0.25, DECK - 0.18, z), 0.07, FRAME, sides=7, rings=4, wobble=0.01)
        frame.log((hc - 0.1, 1.3, -hr + 0.2), (hc - 0.1, DECK - 0.3, -hr + 1.2), 0.045, FRAME, sides=6, rings=3, wobble=0.008)   # braces
        frame.log((hc - 0.1, 1.3, hr - 0.2), (hc - 0.1, DECK - 0.3, hr - 1.2), 0.045, FRAME, sides=6, rings=3, wobble=0.008)

        def rooms():
            self.shell(h, side_doors=[(-1, a, b) for a, b in STILT_DOORS])
            self.roof(h)
            self.wall(h, "Partition", "c", -0.1, 1, plain=True)
            back = hc - POST - BOARD - 0.45
            for i, z in enumerate((-1.75, 1.55)):
                self.pallet("Pallet_%d" % i, back, z)
                self.sack(-0.7, z + (1.0 if i else -1.0), 0.38)
                self.straw((-0.5, z - 0.5), (0.3, z + 0.5), 1)

        self.moved((0.0, DECK, 0.0), rooms, "Hut_")
        # open underneath: two floor beds, a crate
        for z in (-1.8, 1.6):
            self.put(FLOOR_BED, (0.0, 0.0, z + rng.uniform(-0.05, 0.05)), round(rng.uniform(-5.0, 5.0), 1))
            self.put("Clutter_Straw", (rng.uniform(-0.6, 0.6), 0.0, z + 0.7), round(rng.uniform(0.0, 360.0), 1), 0.5)
        self.crate("Crate", 0.9, -0.1, 0.5, 0.45, 10.0)
        # rails: the landing's edge (open at the bridge and at the platform), its north end, round the platform
        gap = (BRIDGE_Z - STILT[1] - BRIDGE_W * 0.5, BRIDGE_Z - STILT[1] + BRIDGE_W * 0.5)
        self.rail("Rail_Landing_A", (lx0 + 0.06, pz1 + 0.05), (lx0 + 0.06, gap[0]), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_Landing_B", (lx0 + 0.06, gap[1]), (lx0 + 0.06, hr - 0.06), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_Landing_N", (lx0 + 0.06, hr - 0.06), (-hc - 0.1, hr - 0.06), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_Platform_W", (px0 + 0.06, pz0 + 0.06), (px0 + 0.06, pz1 - 0.06), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_Platform_N", (px0 + 0.06, pz1 - 0.06), (px1 - 0.1, pz1 - 0.06), DECK + 0.95, DECK - 0.1)
        self.rail("Rail_Platform_S", (px0 + 0.06, pz0 + 0.06), (px1 - 0.1, pz0 + 0.06), DECK + 0.95, DECK - 0.1)
        # the landing's south edge, over the stair: without it a walker leaves the flight sideways, 0.5 m up onto the landing.
        # The stream is put back after it, so the pieces drawn later keep their boards.
        kept = self.rng.getstate()
        self.rail("Rail_Landing_S", (lx0 + 0.06, -hr + 0.06), (-hc - 0.1, -hr + 0.06), DECK + 0.95, DECK - 0.1)
        self.rng.setstate(kept)
        # the plank stair, east from the platform along the hut's south end, down to the lane
        sz, sw, run = STILT_STAIR
        self.flight("Stair_Walk", (px1, DECK, sz), (px1 + run, 0.0, sz), sw, 10)
        self.slope_rail("Rail_Stair", (px1 + run, 0.0, sz - sw * 0.5 - 0.04), (px1, DECK, sz - sw * 0.5 - 0.04))
        self.end_piece()

    # -- against the palisade ----------------------------------------------------------------------
    def den(self):
        """The drinking den: the still in plain sight, casks, a table and two benches under an open shed."""
        self.piece("Den", *DEN, y=0.05)
        hx, hz = DEN_HALF
        self.open_shed(hx, hz, DEN_ROOF[0], DEN_ROOF[1], (-hx + 0.1, 0.0, hx - 0.1))
        f, rng = self.parts["Furniture"], self.rng
        # the still: a firebox of stones, a tarred pot with a narrow neck, a pipe down into the catch cask
        sx, sz = -2.1, -0.7
        for i in range(9):
            a = math.tau * i / 9 + rng.uniform(-0.1, 0.1)
            if abs(a - math.pi * 0.5) < 0.45:
                continue   # the stoke hole, to the front
            f.stone((sx + 0.4 * math.cos(a), 0.14, sz + 0.4 * math.sin(a)), (rng.uniform(0.2, 0.28), rng.uniform(0.24, 0.3), rng.uniform(0.16, 0.2)), yaw=a + math.pi * 0.5)
        f.log((sx, -0.02, sz), (sx, 0.04, sz), 0.34, TAR, sides=10, rings=2, wobble=0.0)   # ash
        for y0, y1, r in ((0.3, 0.5, 0.3), (0.5, 0.82, 0.34), (0.82, 0.98, 0.24), (0.98, 1.2, 0.1)):
            f.log((sx, y0, sz), (sx, y1, sz), r, TAR, sides=10, rings=2, wobble=0.0)
        f.log((sx, 1.16, sz), (sx + 0.62, 1.02, sz + 0.02), 0.03, TAR, sides=6, rings=3, wobble=0.004)
        f.log((sx + 0.62, 1.02, sz + 0.02), (sx + 0.8, 0.78, sz + 0.02), 0.03, TAR, sides=6, rings=2, wobble=0.0)
        self.collider("Still", (sx - 0.5, 0.0, sz - 0.5), (sx + 0.5, 1.2, sz + 0.5), block=0.1)
        self._piece["lights"].append({"name": "StillFire", "position": [sx, 0.35, sz + 0.55]})
        self.barrel(f, "CatchCask", sx + 0.8, sz + 0.02, radius=0.24, height=0.62)
        for i, (x, z) in enumerate(((2.3, -1.0), (1.45, -1.05), (2.2, -0.1))):
            self.barrel(f, "Cask_%d" % i, x, z, radius=0.29 + 0.02 * (i % 2), height=0.84)
        # the table: three boards on two trestles of crossed poles, a bench each side
        for z0, z1 in ((-0.6, -0.41), (-0.4, -0.21), (-0.2, -0.01)):
            f.box((-0.8, 0.72, z0), (0.8 + rng.uniform(-0.05, 0.05), 0.76, z1), 0, WOOD)
        for x in (-0.6, 0.6):
            for s in (-1, 1):
                f.log((x, 0.0, -0.3 + s * 0.3), (x, 0.72, -0.3 - s * 0.22), 0.035, FRAME, sides=6, rings=2, wobble=0.0)
        self.collider("Table", (-0.8, 0.0, -0.6), (0.8, 0.76, 0.0), block=0.1)
        self.bench("Bench_S", (-0.75, -0.95), (0.75, -0.95))
        self.bench("Bench_N", (-0.75, 0.4), (0.75, 0.4))
        self.put("SM_Bowl_01", (-0.3, 0.76, -0.35), 40.0)
        self.put("SM_Bowl_01", (0.4, 0.76, -0.2), 200.0)
        self.sack(-2.5, 0.7)
        self.sack(-2.4, 0.1, 0.38)
        self.end_piece()

    def sleeping_shed(self):
        self.piece("SleepingShed", *SHED, y=-0.06)
        hx, hz = SHED_HALF
        self.open_shed(hx, hz, SHED_ROOF[0], SHED_ROOF[1], (-hx + 0.1, -1.15, 1.15, hx - 0.1))
        for x in (-2.2, 0.0, 2.2):   # heads to the palisade
            self.put(FLOOR_BED, (x + self.rng.uniform(-0.05, 0.05), 0.0, -0.15), round(90.0 + self.rng.uniform(-6.0, 6.0), 1))
            self.put("Clutter_Straw", (x + 0.9, 0.0, self.rng.uniform(-0.3, 0.5)), round(self.rng.uniform(0.0, 360.0), 1), 0.5)
        self.sack(-3.0, -0.7, 0.4)
        self.end_piece()

    # -- the court ---------------------------------------------------------------------------------
    def fire(self):
        y, rng = self.piece("CourtFire", *FIRE, y=-0.04)["Yard"], self.rng
        for i in range(11):
            a = math.tau * i / 11 + rng.uniform(-0.08, 0.08)
            r = 0.55 + rng.uniform(-0.04, 0.04)
            y.stone((r * math.cos(a), 0.07, r * math.sin(a)), (rng.uniform(0.22, 0.3), rng.uniform(0.14, 0.2), rng.uniform(0.17, 0.22)), yaw=a + math.pi * 0.5)
        y.log((0.0, -0.02, 0.0), (0.0, 0.035, 0.0), 0.46, TAR, sides=12, rings=2, wobble=0.0)   # ash
        for i in range(4):
            a = rng.uniform(0.0, math.pi)
            y.log((-0.26 * math.cos(a), 0.06 + i * 0.02, -0.26 * math.sin(a)), (0.26 * math.cos(a), 0.09 + i * 0.03, 0.26 * math.sin(a)), 0.04, TAR, sides=6, rings=2, wobble=0.0)
        self.collider("FireRing", (-0.65, 0.0, -0.65), (0.65, 0.24, 0.65), block=0.2)
        self._piece["lights"].append({"name": "CourtFire", "position": [0.0, 1.1, 0.0]})
        self.end_piece()
        for i, (sx, sz) in enumerate(SEATS):   # log seats, each turned to face the fire
            yaw = math.degrees(math.atan2(sx - FIRE[0], sz - FIRE[1]))
            y = self.piece("Seat_%s" % "AB"[i], sx, sz, round(yaw, 1), y=-0.04)["Yard"]
            half = rng.uniform(0.7, 0.85)
            y.log((-half, 0.21, 0.0), (half, 0.22, 0.0), 0.21, FRAME, sides=9, rings=4, wobble=0.012)
            self.collider("Seat", (-half, 0.0, -0.2), (half, 0.42, 0.2), block=0.12)
            self.end_piece()

    def heap(self):
        """A heap of old straw under the gallery rail's gap: a low dome, the camp's straw patches thrown round it."""
        self.piece("StrawHeap", *HEAP, yaw=BANK_YAW, y=0.05)
        rng, n = self.rng, 9
        grid = []
        for r in range(n):
            row = []
            for c in range(n):
                u, v = c / (n - 1) * 2.0 - 1.0, r / (n - 1) * 2.0 - 1.0
                rim = max(0.0, 1.0 - (u * u + v * v))
                row.append((u * 1.0, -0.03 + 0.85 * rim ** 0.7 * (0.85 + 0.3 * rng.random()), v * 1.25))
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
            a, r = rng.uniform(0.0, math.tau), rng.uniform(0.7, 1.4)
            self.put("Clutter_Straw", (r * math.cos(a), 0.0, r * math.sin(a)), round(rng.uniform(0.0, 360.0), 1), round(rng.uniform(0.5, 0.7), 2))
        self.collider("Heap", (-0.65, 0.0, -0.8), (0.65, 0.4, 0.8), block=0.3)
        self.end_piece()

    def lean_to(self):
        """A patched tarp on four poles, its back edge low: one floor bed under it."""
        self.piece("LeanTo", *LEAN_TO, y=0.06)
        frame, rng = self.parts["Frame"], self.rng
        hx, hz, high, low = 1.2, 1.3, 2.3, 1.7
        corners = ((-hx, hz, high), (hx, hz, high), (-hx, -hz, low), (hx, -hz, low))
        for i, (x, z, top) in enumerate(corners):
            self.post(frame, x, z, top, radius=0.06, name="Pole_%d" % i)
        for z, top in ((hz, high), (-hz, low)):
            frame.log((-hx - 0.15, top - 0.03, z), (hx + 0.15, top - 0.02, z), 0.04, FRAME, sides=6, rings=4, wobble=0.01)
        rows, cols = 7, 6
        grid = []
        for r in range(rows):
            t = r / (rows - 1)
            row = []
            for c in range(cols):
                s = c / (cols - 1)
                sag = 0.14 * math.sin(math.pi * t) * math.sin(math.pi * s)
                row.append((-hx - 0.1 + (2.0 * hx + 0.2) * s, high + 0.03 - (high - low) * t - sag + rng.uniform(-0.008, 0.008), hz + 0.12 - (2.0 * hz + 0.3) * t))
            grid.append(row)
        self.parts["Cloth"].sheet(grid, CLOTH)
        self.put(FLOOR_BED, (0.1, 0.0, -0.2), round(rng.uniform(-6.0, 6.0), 1))
        self.put("Clutter_Straw", (-0.5, 0.0, 0.6), round(rng.uniform(0.0, 360.0), 1), 0.5)
        self.sack(0.8, -0.95, 0.38)
        self.end_piece()

    def latrine(self):
        """A trench under a pole seat, behind a wattle screen to the north (a way in at its east end) and one to the east."""
        self.piece("LatrineCorner", *LATRINE, y=0.1)
        y, walls = self.parts["Yard"], self.parts["Walls"]
        y.box((-1.0, -0.05, -0.75), (1.1, 0.025, -0.3), 0, TAR)   # the trench: dark, wet earth
        for x in (-0.95, 1.05):
            for s in (-1, 1):
                y.log((x, -0.2, -0.52 + s * 0.3), (x, 0.62, -0.52 - s * 0.12), 0.04, FRAME, sides=6, rings=2, wobble=0.0)
        y.log((-1.2, 0.46, -0.5), (1.3, 0.47, -0.5), 0.055, FRAME, sides=7, rings=5, wobble=0.012)
        self.collider("Seat", (-1.2, 0.0, -0.75), (1.3, 0.5, -0.3), block=0.1)
        self.wattle(walls, True, -1.0, 0.3, 1.2, 1.75)
        self.collider("Screen_N", (-1.05, 0.0, 1.14), (0.35, 1.75, 1.26), block=0.1)
        self.wattle(walls, False, -0.6, 1.2, 1.25, 1.75)
        self.collider("Screen_E", (1.19, 0.0, -0.65), (1.31, 1.75, 1.25), block=0.1)
        self.end_piece()

    def build(self):
        self.bank_row()
        self.lookout()
        self.loft_house()
        self.bridges()
        self.stilt_hut()
        self.den()
        self.sleeping_shed()
        self.fire()
        self.heap()
        self.lean_to()
        self.latrine()


def _site():
    """The Warren with the insides of its huts: three on the gallery, the loft house's two floors, the stilt hut's two rooms.
    For this script's own `main` only (the scripts that load this one take `Warren`). interior_dressing.py names prefabs (`goods`) and real
    chests (`containers`); interior_surfaces.py gives the faces that look into a room the interior kit's slots. The outside, and everything
    the random stream builds, stays as it was."""
    models = os.path.dirname(os.path.dirname(_HERE))
    dr = runpy.run_path(os.path.join(models, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    fish = runpy.run_path(os.path.join(models, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")   # its frame turns by a yaw
    Room, first = dr["Room"], len(materials())
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=fish["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=dr["straw_slot"](first)))
    TAN = _EAST["TAN"]
    W = POST + BOARD                                                  # from a wall's line to its boards' inner face

    class WarrenSite(dr["CourtRooms"], SiteDressing, Warren):
        WORLD_FRAME, GROUND_Y = False, GROUND_WORLD_Y

        def __init__(self, *args):
            super().__init__(*args)
            self.start()

        def m(self, part):                                            # the court's straw heap is a part called Straw, and is not walked on
            return super().m("Rushes" if part == "Straw" else part)

        def cut_rooms(self, rooms):
            IN.piece(self._piece["meshes"], rooms, cut=("Frame",), skip=("Rail", "Stair", "Yard", "Cloth", "Straw", "Rushes", "Marks"))

        def inside_BankRow(self):
            """The gallery's three huts: a bed, a stand, a box under the pegs; each its own few things."""
            uc, vc = (GALLERY_U[0] + GALLERY_U[1]) * 0.5, (GALLERY_V[0] + GALLERY_V[1]) * 0.5
            hc, hr = HUT_HALF
            wx, wz, x0 = hc - W, hr - W, 1.4 - vc
            low = lambda pts: max(p[1] for p in pts) < DECK - 0.3      # what lies in the bays under the deck stays
            self.drop(("Blankets",), ("Hut1_Pallet", "Hut2_Pallet", "Hut3_Pallet"))
            self.keep_faces("Furniture", low), self.keep_faces("Sacks", low)
            rooms = []
            for i, u in enumerate(GALLERY_HUTS):
                z, s, y = u - uc, 1 if i % 2 else -1, DECK              # s: the end the bed's head and the stand are at
                self.good("Bed_WorkerPallet", x0 - wx + 0.55, y, z + s * (wz - 1.05), 270.0 if s > 0 else 90.0)
                name, kind, items = (("One", "Container_WorkerBox_B", (("Item_ClayCup", 1), ("Item_Bread", 1), ("Item_Gold", 2))), ("Two", "Container_WorkerBox_A", (("Item_WhittledFigure", 1), ("Item_Gold", 5))),
                                     ("Three", "Container_WorkerBox_B", (("Item_Onion", 1), ("Item_WoodenSpoon", 1), ("Item_Gold", 3))))[i]
                self.chest("GalleryBox" + name, kind, "WarrenGallery" + name, x0 + wx - 0.42, y, z - s * (wz - 0.27), 0.0 if s > 0 else 180.0, items, "Beginner", None)
                self.side_stool("Stand_%d" % i, x0 + 0.16, z + s * (wz - 0.2), y=y, half=0.15)
                self.goods((("Candle_Dish", x0 + 0.08, y + 0.44, z + s * (wz - 0.24), 0.0), ("Meal_Mug" if i % 2 else "Meal_Bowl", x0 + 0.24, y + 0.44, z + s * (wz - 0.14), 30.0)))
                if i == 0:
                    self.pegs(x0 + 0.3, y + 1.7, z + wz, 180.0, cloak=0.25)
                    self.good("SM_Sack_01", x0 + wx - 0.3, y, z + s * (wz - 0.26), 40.0)
                elif i == 1:
                    self.pegs(x0 + 0.2, y + 1.7, z - wz, 0.0)
                    self.goods((("SM_Rope_Bundle_01", x0 + 0.02, y + 1.24, z - wz + 0.12, 0.0, 0.5, (90.0, 0.0)), ("SM_WickedBasket_01a", x0 + wx - 0.32, y, z + wz - 0.3, 0.0)))
                else:
                    at = self.shelf(x0 - 0.1, z + wz, y + 1.35, 1.2, 180.0)
                    for kit, a, yaw in (("Jug_02", -0.36, 0.0), ("Meal_Plate", 0.02, 0.0), ("Meal_Mug", 0.38, 0.0)):
                        self.good(kit, at(a)[0], y + 1.35, at(a)[1], yaw, *((0.5,) if kit == "Jug_02" else ()))
                    self.good("Bucket_01", x0 + wx - 0.26, y, z + s * (wz - 0.26), 0.0)
                self.mark(self.MUD, (x0 + hc - 0.02, z), (x0 + 0.2, z), 0.46, y + 0.012)
                self.rushes(x0 + 0.35, y + 0.006, z, 0.35, 0.6, 16)
                rooms += self.hut_rooms("z", hc, hr, (x0, DECK, z), EAVE, TAN)
            self.cut_rooms(rooms)

        def inside_LoftHouse(self):
            hc, hr = LOFT_HALF
            wx, wz = hc - W, hr - W
            self.drop(("Blankets", "Sacks", "Furniture"), ("Ground_Crate", "Ground_Box", "Ground_Barrel", "Loft_Pallet_*", "Loft_Crate"))
            f = self.m("Furniture")
            # below: where the Warren eats out of the rain. A man stands at (-1.0, -1.2) in the evening
            self.good("Table_Round", -1.0, 0.0, 1.25, 0.0)
            self.goods((("Seat_KitStool", -1.62, 0.0, 0.72, 40.0), ("Seat_KitStool", -0.35, 0.0, 0.75, 310.0), ("Seat_KitStool", -0.95, 0.0, 2.05, 180.0),
                        ("Meal_Jug", -1.1, 0.742, 1.4, 60.0), ("Meal_Mug", -1.28, 0.742, 1.12, 0.0), ("Meal_Mug", -0.72, 0.742, 1.1, 100.0), ("Meal_Bowl", -0.9, 0.742, 1.48, 0.0), ("Candle_Dish", -0.98, 0.742, 1.2, 0.0)))
            self.standing(f, wx - 0.34, -wz + 0.36, 0.0, 0.3, 0.84, name="Cask_A")
            self.standing(f, wx - 0.32, -wz + 1.0, 0.0, 0.27, 0.76, name="Cask_B")
            self.packing(f, wx - 0.4, 0.0, wz - 0.36, 88.0, 0.66, 0.6, 0.54, name="Crate_A")
            self.packing(f, wx - 0.38, 0.54, wz - 0.38, 80.0, 0.5, 0.44, 0.38)
            self.goods((("SM_Sack_01", -wx + 0.28, 0.0, -wz + 0.28, 20.0), ("SM_WickedBasket_01a", wx - 0.32, 0.0, 1.35, 0.0), ("Bucket_01", 0.95, 0.0, -wz + 0.26, 0.0)))
            self.solid("Sack", (-wx, 0.0, -wz), (-wx + 0.52, 0.5, -wz + 0.55))
            at = self.shelf(wx, 0.2, 1.4, 1.5, 270.0)
            for kit, a, yaw, *size in (("Jug_01", -0.55, 0.0, 0.5), ("Meal_Plate", -0.2, 0.0), ("Glass_Jar_01", 0.12, 0.0), ("Glass_Jar_02", 0.32, 0.0), ("Meal_Bowl", 0.56, 0.0)):
                self.good(kit, at(a)[0], 1.4, at(a)[1], yaw, *size)
            self.pegs(-wx, 1.7, -0.35, 90.0, cloak=0.2)
            self.mark(self.LANE, (0.0, -hr + 0.55), (-0.2, 0.6), 0.55, 0.012, (0.0, 2.0))
            self.rushes(0.3, 0.006, 0.4, 0.8, 0.8, 30)
            # above: two beds on either side of the way from bridge to bridge
            y = DECK
            self.goods((("Bed_WorkerPallet", wx - 0.56, y, wz - 1.05, 270.0), ("Bed_WorkerPallet", -wx + 0.56, y, -wz + 1.05, 90.0)))
            self.chest("LoftHouseBox_North", "Container_WorkerBox_A", "WarrenLoft", -0.75, y, wz - 0.3, 180.0, (("Item_WolfPelt", 1), ("Item_Gold", 4)), "Beginner", None)
            self.chest("LoftHouseBox_South", "Container_WorkerBox_B", "WarrenLoft", 0.5, y, -wz + 0.27, 0.0, (("Item_Apple", 2), ("Item_ClayPipe", 1), ("Item_Gold", 3)), "Beginner", None)
            self.side_stool("Stand_N", 0.68, wz - 0.24, y=y)
            self.side_stool("Stand_S", -0.68, -wz + 0.24, y=y)
            self.goods((("Candle_Dish", 0.66, y + 0.44, wz - 0.26, 0.0), ("Meal_Mug", -0.72, y + 0.44, -wz + 0.24, 0.0), ("SM_WickedBasket_01a", -wx + 0.32, y, wz - 0.3, 0.0), ("SM_Sack_01", wx - 0.28, y, -wz + 0.28, 60.0),
                        ("SM_Rope_Bundle_01", wx - 0.32, y, -0.98, 0.0, 0.6)))
            self.pegs(-wx, y + 1.7, 1.4, 90.0, rope=0.2)
            self.pegs(wx, y + 1.7, -1.5, 270.0)
            self.mark(self.LANE, (-hc + 0.55, 0.0), (hc - 0.55, 0.0), 0.5, y + 0.012, (0.0, 2.0))
            self.rushes(0.2, y + 0.006, 1.2, 0.5, 0.5, 22), self.rushes(-0.2, y + 0.006, -1.2, 0.5, 0.5, 22)
            reach = 0.035 + POST
            self.cut_rooms([Room(-hc + 0.1575, hc - 0.1575, 0.0, DECK - 0.06, -hr + 0.1575, hr - 0.1575)] + self.hut_rooms("z", hc, hr, (0.0, DECK, 0.0), EAVE, TAN))

        def inside_StiltHut(self):
            hc, hr = STILT_HALF
            wx, wz, y = hc - W, hr - W, DECK
            self.drop(("Blankets", "Sacks"), ("Hut_Pallet_*",))
            self.keep_faces("Furniture", lambda pts: max(p[1] for p in pts) < DECK - 0.3)
            for name, z, yaw, box, side, items, kind in (("South", -wz + 1.05, 90.0, -0.42, -0.46, (("Item_TinMug", 1), ("Item_Bread", 1), ("Item_Gold", 3)), "Container_WorkerBox_A"),
                                                         ("North", wz - 1.05, 270.0, 0.24, 0.32, (("Item_BoneComb", 1), ("Item_Trout", 1), ("Item_Gold", 4)), "Container_WorkerBox_B")):
                self.good("Bed_WorkerPallet", wx - 0.56, y, z, yaw)
                self.chest("StiltBox_" + name, kind, "WarrenStilt" + name, -0.7, y, box, 180.0 if box < 0 else 0.0, items, "Beginner", None)
                self.side_stool("Stand_" + name, wx - 0.3, side, y=y, half=0.15)
                self.goods((("Candle_Dish", wx - 0.34, y + 0.44, side, 0.0), ("Meal_Bowl" if box > 0 else "Meal_Mug", wx - 0.22, y + 0.44, side + 0.04, 0.0)))
            self.pegs(-0.45, y + 1.7, -wz, 0.0)
            self.pegs(-0.45, y + 1.7, wz, 180.0)
            self.goods((("SM_Sack_01", -wx + 0.28, y, -wz + 0.27, 10.0), ("Bucket_01", -wx + 0.26, y, wz - 0.27, 0.0)))
            for a, b in STILT_DOORS:
                self.mark(self.MUD, (-hc + 0.02, (a + b) * 0.5), (0.1, (a + b) * 0.5), 0.46, y + 0.012)
                self.rushes(-0.3, y + 0.006, (a + b) * 0.5, 0.5, 0.6, 18)
            self.cut_rooms(self.hut_rooms("z", hc, hr, (0.0, DECK, 0.0), EAVE, TAN))

        def inside_Den(self):
            """An open shed whose look is accepted: only what is left on the table and by the still."""
            self.goods((("Candle_Dish", 0.05, 0.76, -0.42, 0.0), ("Meal_Mug", 0.62, 0.76, -0.44, 0.0), ("Jug_01", -1.3, 0.62, -0.68, 0.0, 0.4), ("Bucket_01", -2.72, 0.0, -0.2, 0.0)))

        def inside_SleepingShed(self):
            hz = SHED_HALF[1]
            self.goods((("Bucket_01", 1.12, 0.0, -hz + 0.42, 0.0), ("Meal_Bowl", -1.15, 0.0, -hz + 0.55, 0.0), ("Meal_Mug", -0.98, 0.0, -hz + 0.45, 60.0), ("SM_WickedBasket_01a", 3.1, 0.0, -hz + 0.42, 0.0)))

    return WarrenSite, dr["straw_material"]


def nail(mesh, faces, rng):
    """A short board over a wall board, a little proud of it on both sides and not quite level."""
    lo, hi = _SHELVES["bounds"](mesh, faces)
    size = [b - a for a, b in zip(lo, hi)]
    n, across, along = sorted(range(3), key=lambda k: size[k])
    if n == 1 or size[along] < 0.9 or size[across] < 0.08:
        return
    length = min(size[along] * 0.6, rng.uniform(0.5, 1.0))
    centre = [(a + b) * 0.5 for a, b in zip(lo, hi)]
    centre[along] += rng.uniform(-1.0, 1.0) * (size[along] - length) * 0.4
    tilt = rng.choice((-1, 1)) * rng.uniform(0.03, 0.08)
    axis = lambda k, s=1.0: [s if i == k else 0.0 for i in range(3)]
    u, v = axis(along, math.cos(tilt)), axis(across, math.cos(tilt))
    u[across], v[along] = math.sin(tilt), -math.sin(tilt)
    w = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]   # right-handed with u, v
    mesh.framed(centre, u, v, w, (length * 0.5, size[across] * 0.55, size[n] * 0.5 + 0.014), 0, PALE if rng.random() < 0.5 else FRAME)


def mismatch(pieces, walls=0.3, roofs=0.16):
    """Boards of other trees among the walls' and roofs' own, darker or paler: each man built with what he found
    (spec-camp-districts-lore-looks), and short boards nailed over the bad ones. Drawn after everything, with its own random row; every
    mend stays inside the length of its own board, so none reaches into a doorway."""
    rng = random.Random(1907)
    for piece in pieces:
        for part in ("Walls", "Roof"):
            mesh = piece["meshes"].get(part)
            if mesh is None or not mesh.faces:
                continue
            for faces in _SHELVES["planks"](mesh):
                other = (FRAME if rng.random() < 0.5 else PALE) if rng.random() < (walls if part == "Walls" else roofs) else None
                for i in faces:
                    if other is not None and mesh.mats[i] == WOOD:
                        mesh.mats[i] = other
                if part == "Walls" and mesh.mats[faces[0]] != FRAME and rng.random() < 0.09:
                    nail(mesh, faces, rng)


def main():
    out = os.path.dirname(_HERE)
    WarrenSite, straw = _site()
    warren = WarrenSite()
    warren.build()
    mismatch(warren.pieces.values())
    # two boxes of one piece never share a name (the two wall stretches beside a doorway): a prefab save renumbers
    # objects of one name, which loses a hand-moved pose (Editor/World/CLAUDE.md -> Ownership)
    for piece in warren.pieces.values():
        for key in ("colliders", "notWalkable"):
            seen = {}
            for entry in piece[key]:
                n = seen[entry["name"]] = seen.get(entry["name"], 0) + 1
                if n > 1:
                    entry["name"] = "%s_%d" % (entry["name"], n)

    name = "Warren"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes, beds = {}, 0
    for piece in warren.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if not mesh.faces:
                continue
            obj = piece["name"] + "_" + part
            meshes[obj] = mesh
            listed.append({"object": obj, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
        piece["meshes"] = listed
        beds += sum(1 for g in piece["goods"] if g["kit"] == FLOOR_BED)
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
    mats = materials() + WarrenSite.materials(bpy) + [straw(bpy)]
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "groundWorldY": GROUND_WORLD_Y, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(warren.pieces.values()), "doors": warren.doors, "beds": beds,
             "deckWorldY": GROUND_WORLD_Y + DECK, "lookoutWorldY": GROUND_WORLD_Y + LOOK,
             "containers": warren.containers}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": len(warren.pieces), "total": parts["total"], "beds": beds}


if __name__ == "__main__":
    result = main()
    print("warren:", result)
