"""Area 1 groundworks: the timber that covers the edges of the ground shapes in docs/World/Areas/area-001/camp-relief.json,
piece by piece. The East Court's sunk square: a lining of logs in two tiers (the lower one is a seat), a crib of logs
in each corner, and three stairs between cribs. The
Warren's bank: a log wall with a boardwalk on it, before the door that opens over the sunk lane, and pegged steps up the
bank's end. Wretches' Corner: planks over the rain gully. The arrival gate: a stepped boardwalk along the bank to the south tower's door. Washing Yard's hollow has soft sides and needs no timber.

Run in Blender (5.x):  blender -b --factory-startup -P build_groundworks.py
or from a session:      runpy.run_path(path, run_name="groundworks_lib")["main"]()

Writes ../Groundworks.fbx, ../Groundworks.json (pieces with their colliders and Not Walkable volumes, read by
GroundworksBuilder and the tests) and Groundworks.blend (the built objects only: this script is the source).

The mesh helpers, the materials and the export are the warehouse's (Camp/CLAUDE.md -> One wood, by construction); in Unity
every piece takes the camp's common wood, the East Court's its own, by its name's first word (DistrictWoods), and the part `Logs` its frame wood.

How an edge fits the ground: the terrain has one height every CELL (0.977 m), so a drop always takes one whole cell. The
floor's faces stand on the outermost low samples, and a lining fills the cell behind them: seat tier over its lower part,
kerb ledge over the rest. A stair takes two cells; its middle samples are cut to the floor in the data file, and the cribs
at its sides cover the slope that cut leaves. Its clear width follows from the cut: the ground climbs again from the
outermost cut sample, so the treads end where it would pass the lowest one (SPARE).

Frame of the root: world metres, unturned (x east, z north, y up). Frame of a piece: origin on the floor, on the line of
the face, +z away from the square (into the bank), x along the edge.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "warehouse", "Source~", "build_warehouse.py"), run_name="warehouse_lib")
Mesh, materials, export, _find_up = (_LIB[n] for n in ("Mesh", "materials", "export", "_find_up"))
WOOD, FRAME, RUBBLE = _LIB["WOOD"], _LIB["FRAME"], _LIB["RUBBLE"]
ROOT = os.path.dirname(_find_up(_HERE, "Assets"))
RELIEF = os.path.join(ROOT, "docs", "World", "Areas", "area-001", "camp-relief.json")
TOWER_GROUND = os.path.join(os.path.dirname(RELIEF), "arrival-tower-ground.json")      # the real ground there: no shape is dug

CELL = 1000.0 / 1024.0     # the terrain's sample spacing; its samples stand at -500 + n * CELL
YARD = 0.47                # the court's ground round the square
SEAT = 0.36                # top of the seat tier over the floor: the boards of Seat_PitLedge on it make 0.385, the height the sit clips fit
TIER = 0.4                 # the seat tier's share of the cell: the ground under it has climbed this much of the drop, and stays under its boards
LIP = 0.03                 # boards over the ground they lie on
KERB = 0.2                 # top of the kerb log over the yard: seen from the gateway, stepped over by nobody by accident
POST = 0.8                 # corner and stair posts over the yard
LOG = 0.1                  # radius of a lining log
BOARD = 0.04
RISERS = 5
SPARE = CELL / RISERS       # how far a stair's treads may reach past its outermost cut sample
BLOCK = 0.25               # how far a Not Walkable volume reaches past its timber: an agent's body stays off it
NOT_WALKABLE = ("Logs", "Boards", "Rubble")
IGNORED = ("Pegs", "Rail", "Risers")
FLAG = 0.03                # flagstones and decks over the ground they lie on

# side of the square: yaw of a piece there (its +z points out of the square)
YAW = {"north": 0.0, "east": 90.0, "south": 180.0, "west": 270.0}
COURT_STAIRS = ("west", "north", "south")


def samples(span):
    """First and last terrain sample inside a rectangle's span."""
    lo, hi = math.ceil((span[0] + 500.0) / CELL - 1e-6), math.floor((span[1] + 500.0) / CELL + 1e-6)
    if hi < lo:
        raise RuntimeError("the span %s holds no terrain sample" % (span,))
    return lo * CELL - 500.0, hi * CELL - 500.0


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


class Groundworks:
    def __init__(self, seed=127):
        self.seed, self.pieces, self._piece = seed, {}, None
        self.stairs, self.floors = [], {}
        with open(RELIEF, encoding="utf-8") as f:
            self.shapes = {s["id"]: s for s in json.load(f)["shapes"]}

    # -- parts file --------------------------------------------------------------------------------
    def piece(self, name, x, y, z, yaw):
        # a random stream of its own: a new piece never changes the others
        self.rng = random.Random("%d %s" % (self.seed, name))
        self._piece = {"name": name, "position": [round(x, 4), round(y, 4), round(z, 4)], "yaw": yaw, "walk": [], "colliders": [],
                       "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        return self._piece["meshes"]

    @staticmethod
    def _box(name, lo, hi, euler=(0.0, 0.0, 0.0)):
        return {"name": name, "centre": [round((lo[i] + hi[i]) * 0.5, 4) for i in range(3)], "size": [round(hi[i] - lo[i], 4) for i in range(3)],
                "euler": [round(e, 3) for e in euler]}

    def solid(self, name, lo, hi):
        self._piece["colliders"].append(self._box(name, lo, hi))

    def closed(self, name, x0, x1, z0, z1, top):
        """Not Walkable over timber and the ground under it, from below the floor to well over the top."""
        self._piece["notWalkable"].append(self._box(name, (x0 - BLOCK, -0.4, z0 - BLOCK), (x1 + BLOCK, top + 0.6, z1 + BLOCK)))

    # -- timber ------------------------------------------------------------------------------------
    def log(self, a, b, r=LOG, sides=9, wobble=0.01):
        length = math.dist(a, b)
        self._piece["meshes"]["Logs"].log(a, b, r, FRAME, sides=sides, rings=max(2, min(6, int(length / 0.6) + 2)), wobble=wobble)

    def lengths(self, a, b, longest=3.2):
        """A long run split into log lengths that meet end to end, never at the same place in two courses."""
        n = max(1, math.ceil((b - a) / longest))
        if n == 1:
            return [(a, b)]
        cuts = [a] + [a + (b - a) * i / n + self.rng.uniform(-0.35, 0.35) for i in range(1, n)] + [b]
        return list(zip(cuts, cuts[1:]))

    def boards(self, part, x0, x1, z0, z1, top, along_x, wide=0.17):
        """A floor of boards, its top at `top`: laid along x or along z."""
        mesh, rng = self._piece["meshes"][part], self.rng
        a, b = (z0, z1) if along_x else (x0, x1)
        n = max(1, round((b - a) / wide))
        for i in range(n):
            lo, hi = a + (b - a) * i / n + 0.004, a + (b - a) * (i + 1) / n - 0.004
            y = top - rng.uniform(0.0, 0.006)
            for c, d in (self.lengths(x0, x1) if along_x else [(z0, z1)]):
                c, d = c + rng.uniform(0.0, 0.015), d - rng.uniform(0.0, 0.015)
                if along_x:
                    mesh.box((c, y - BOARD, lo), (d, y, hi), 0, WOOD)
                else:
                    mesh.box((lo, y - BOARD, c), (hi, y, d), 2, WOOD)

    def post(self, x, z, top, r=0.1, foot=-0.3):
        """An upright: a cut top with a worn edge."""
        self.log((x, foot, z), (x, top - 0.04, z), r, sides=10, wobble=0.004)
        self.log((x, top - 0.05, z), (x, top, z), r * 0.8, sides=10, wobble=0.0)

    def face(self, a, b, y0, y1):
        """A wall of stacked logs from a to b (x, z), its courses between two heights."""
        n = max(1, round((y1 - y0) / (LOG * 1.85)))
        step = (y1 - y0) / n
        for i in range(n):
            y = y0 + step * (i + 0.5)
            self.log((a[0], y, a[1]), (b[0], y, b[1]), step * 0.54)

    # -- pieces ------------------------------------------------------------------------------------
    def lining(self, name, x, floor, z, yaw, length, rise):
        """A run of the two-tier lining, `length` along its x, centred."""
        self.piece(name, x, floor, z, yaw)
        half, mid = length * 0.5, CELL * TIER
        top = rise + LIP
        for a, b in self.lengths(-half, half):
            self.face((a, LOG), (b, LOG), -0.06, SEAT - BOARD)
        for a, b in self.lengths(-half, half):
            self.face((a, mid + LOG), (b, mid + LOG), SEAT - BOARD, top - BOARD)
        self.boards("Boards", -half, half, -0.025, mid + 0.02, SEAT, along_x=True)
        self.boards("Boards", -half, half, mid - 0.02, CELL - 0.12, top, along_x=True)
        for a, b in self.lengths(-half, half):
            self.log((a, rise + KERB - 0.13, CELL - 0.1), (b, rise + KERB - 0.13, CELL - 0.1), 0.13)
        n = max(2, round(length / 1.5) + 1)     # stakes that hold the upper tier
        for i in range(n):
            s = -half + 0.12 + (length - 0.24) * i / (n - 1)
            self.log((s, SEAT - 0.1, mid - 0.045), (s + self.rng.uniform(-0.015, 0.015), top + self.rng.uniform(0.02, 0.07), mid - 0.035), 0.05, sides=7, wobble=0.004)
        self.solid("Seat", (-half, -0.3, -0.02), (half, SEAT, mid))
        self.solid("Ledge", (-half, -0.3, mid - 0.09), (half, top, CELL))
        self.solid("Kerb", (-half, top, CELL - 0.23), (half, rise + KERB, CELL + 0.03))
        self.closed("Lining", -half, half, 0.0, CELL, rise)

    def crib(self, x0, x1, z0, z1, rise, kerbs, post=None, buried=()):
        """A box of stacked logs filled with earth, boarded over at yard height. `kerbs`: sides with a kerb log ('x0', 'x1', 'z1');
        `buried`: sides that stand in the ground and are not built."""
        top = rise + LIP
        r = LOG
        if "z0" not in buried:
            self.face((x0 - 0.05, z0 + r), (x1 + 0.05, z0 + r), -0.06, top - BOARD)
        if "z1" not in buried:
            self.face((x0, z1 - r), (x1, z1 - r), -0.06, top - BOARD)
        for side, x in (("x0", x0 + r), ("x1", x1 - r)):
            if side not in buried:
                self.face((x, z0 - 0.05), (x, z1), 0.03, top - BOARD)      # half a course up: the corner is notched
        self.boards("Boards", x0 + 0.02, x1 - 0.02, z0 + 0.02, z1, top, along_x=False)
        y = rise + KERB - 0.13
        for side in kerbs:
            if side == "z1":
                self.log((x0, y, z1 - 0.1), (x1, y, z1 - 0.1), 0.13)
            else:
                x = x0 + 0.13 if side == "x0" else x1 - 0.13
                self.log((x, y, z0 + 0.02), (x, y, z1), 0.13)
        if post:
            self.post(post[0], post[1], rise + POST)
            self.solid("Post", (post[0] - 0.1, top, post[1] - 0.1), (post[0] + 0.1, rise + POST, post[1] + 0.1))
        self.solid("Crib", (x0, -0.3, z0), (x1, top, z1))
        for side in kerbs:
            lo, hi = {"z1": ((x0, z1 - 0.23), (x1, z1 + 0.03)), "x0": ((x0, z0), (x0 + 0.26, z1)), "x1": ((x1 - 0.26, z0), (x1, z1))}[side]
            self.solid("Kerb_" + side, (lo[0], top, lo[1]), (hi[0], rise + KERB, hi[1]))
        self.closed("Crib", x0, x1, z0, z1, rise)

    def corner(self, name, x, floor, z, yaw, rise, post):
        """The crib that fills a corner's cell: the lining runs and the stairs end against it. No post where a stair's own stands beside it."""
        self.piece(name, x, floor, z, yaw)
        self.crib(-CELL * 0.5, CELL * 0.5, 0.0, CELL, rise, ("x1", "z1"), (0.0, CELL * 0.5) if post else None)

    def stair(self, name, x, floor, z, yaw, cut, rise):
        """Log-edged steps over two cells, between two cribs. `cut`: from its first cut sample to its last; the cribs end one cell past them."""
        self.piece(name, x, floor, z, yaw)
        steps, half, run, out = self._piece["meshes"]["Steps"], cut * 0.5 + SPARE, CELL * 2.0, cut * 0.5 + CELL
        up, deep = rise / RISERS, run / RISERS
        for j in range(RISERS):          # from the yard down: the first tread lies on the yard's level
            top, z0 = rise - up * j + (0.02 if j == 0 else 0.0), run - deep * (j + 1)
            r = up * 0.5
            steps.log((-half, top - r, z0 + r), (half, top - r, z0 + r), r, FRAME, sides=10, rings=4, wobble=0.004)
            self.boards("Steps", -half, half, z0 + r, z0 + deep + r, top, along_x=True, wide=0.16)
        for sign, side in ((-1, "Left"), (1, "Right")):
            inner, outer = sign * half, sign * out
            x0, x1 = min(inner, outer), max(inner, outer)
            count = len(self._piece["colliders"])
            self.crib(x0, x1, 0.0, run, rise, ("x1" if sign < 0 else "x0",), (inner + sign * 0.13, 0.14), buried=("z1",))
            for box in self._piece["colliders"][count:]:
                box["name"] = side + box["name"]
            self._piece["notWalkable"][-1]["name"] = side
        # the walk line goes through the middle of the treads: a lip of half a step at each end
        length = math.hypot(rise, run)
        pitch = math.degrees(math.atan2(rise, run))
        mid_y, mid_z = rise * 0.5 + up * 0.5, run * 0.5
        thick = 0.1
        c, s = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
        centre = (0.0, mid_y - c * thick * 0.5, mid_z + s * thick * 0.5)
        self._piece["walk"].append(self._box("Stair_Walk", (centre[0] - half, centre[1] - thick * 0.5, centre[2] - length * 0.5),
                                             (centre[0] + half, centre[1] + thick * 0.5, centre[2] + length * 0.5), (-pitch, 0.0, 0.0)))
        self.stairs.append({"piece": name, "width": round(half * 2.0, 4), "rise": round(rise, 4), "run": round(run, 4), "risers": RISERS})

    # -- the east court ----------------------------------------------------------------------------
    def east_court(self):
        square = self.shapes["east-court-square"]
        floor, rise = square["y"], YARD - square["y"]
        (w, e), (s, n) = samples(square["x"]), samples(square["z"])
        self.floors["east-court-square"] = {"x": [round(w, 4), round(e, 4)], "z": [round(s, 4), round(n, 4)], "y": floor, "yard": YARD}
        # each side: its face's line, its span, and the point at a distance along it
        sides = {"north": (w, e, lambda t: (t, n)), "south": (w, e, lambda t: (t, s)), "east": (s, n, lambda t: (e, t)), "west": (s, n, lambda t: (w, t))}
        for side, (lo, hi, at) in sides.items():
            title = "EastCourt_" + side.capitalize()
            spans = [(lo, hi)]
            if side in COURT_STAIRS:
                cut = self.shapes["east-court-stair-" + side]
                along, out = ("x", "z") if side in ("north", "south") else ("z", "x")
                a, b = samples(cut[along])
                row = {"north": n + CELL, "south": s - CELL, "east": e + CELL, "west": w - CELL}[side]
                if cut["y"] != floor or any(abs(q - row) > 1e-3 for q in samples(cut[out])):
                    raise RuntimeError("the cut of the %s stair must be the one row of samples outside the square, at its height" % side)
                mid = (a + b) * 0.5
                self.stair(title + "_Stair", *self._at(at(mid), floor), YAW[side], b - a, rise)
                spans = [(lo, a - CELL), (b + CELL, hi)]
            for i, (a, b) in enumerate(p for p in spans if p[1] - p[0] > 0.05):
                self.lining(title + "_Lining" + ("" if i == 0 else "_%d" % (i + 1)), *self._at(at((a + b) * 0.5), floor), YAW[side], b - a, rise)
        half = CELL * 0.5       # corner cells, each turned so its x1 and z1 sides face the yard
        for name, x, z, yaw, post in (("NE", e + half, n, 0.0, True), ("SE", e, s - half, 90.0, False), ("SW", w - half, s, 180.0, True), ("NW", w, n + half, 270.0, False)):
            self.corner("EastCourt_Corner_" + name, x, floor, z, yaw, rise, post)

    # -- plank steps -------------------------------------------------------------------------------
    def plank_stair(self, name, x, floor, z, yaw, width, rise, risers=6, deep=0.3):
        """Closed plank steps up to an edge at (x, z); yaw 0 climbs towards +z. The origin is the middle of its run."""
        run, up, half = deep * (risers - 1), rise / risers, width * 0.5
        a = math.radians(yaw)
        self.piece(name, x - math.sin(a) * run * 0.5, floor, z - math.cos(a) * run * 0.5, yaw)
        steps, rng = self._piece["meshes"]["Steps"], self.rng
        for i in range(risers - 1):
            y, z0 = up * (i + 1), deep * i - run * 0.5
            steps.log((-half, y - 0.075, z0 + 0.06), (half, y - 0.075, z0 + 0.06), 0.07, FRAME, sides=9, rings=4, wobble=0.004)
            steps.box((-half + 0.03, -0.3, z0 + 0.03), (half - 0.03, y - 0.05, z0 + 0.09), 0, WOOD)      # the riser
            for k in range(2):
                q = z0 + 0.1 + (deep - 0.02) * k * 0.5
                steps.box((-half + rng.uniform(-0.03, 0.02), y - 0.045, q), (half + rng.uniform(-0.02, 0.03), y - rng.uniform(0.0, 0.006), q + deep * 0.5 - 0.02), 0, WOOD)
            for s in (-1, 1):                                                                              # the sides, closed to the ground
                steps.box((s * (half - 0.03) - 0.02, -0.3, z0 + 0.03), (s * (half - 0.03) + 0.02, y - 0.04, z0 + deep + 0.03), 1, WOOD)
            self.solid("Step_%d" % i, (-half, -0.3, z0), (half, up * i + 0.02, z0 + deep))
        length, pitch = math.hypot(rise, risers * deep), math.degrees(math.atan2(rise, risers * deep))
        thick, c, s = 0.1, math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
        mid_y, mid_z = (rise + up) * 0.5 - c * thick * 0.5, (risers * deep - run) * 0.5 + s * thick * 0.5
        self._piece["walk"].append(self._box("Stair_Walk", (-half, mid_y - thick * 0.5, mid_z - length * 0.5), (half, mid_y + thick * 0.5, mid_z + length * 0.5), (-pitch, 0.0, 0.0)))
        self.stairs.append({"piece": name, "width": round(width, 4), "rise": round(rise, 4), "run": round(risers * deep, 4), "risers": risers})

    # -- the warren's bank -------------------------------------------------------------------------
    def warren(self):
        bank, lane = self.shapes["warren-bank"], min(p[2] for p in self.shapes["warren-lane"]["points"])
        ox, oz = -23.9, 15.9
        self.piece("Warren_Deck", ox, lane, oz, 0.0)
        top, x0, x1, z0, z1 = bank["y"] - lane + FLAG, -25.6 - ox, -22.1 - ox, 15.08 - oz, 16.46 - oz
        self.face((x0, z0 + 0.12), (x1, z0 + 0.12), -0.1, top - BOARD)
        self.face((x0 + LOG, z0 + 0.05), (x0 + LOG, z1), 0.0, top - BOARD)      # none at the east end: the stair closes it, and logs are Not Walkable
        self.boards("Deck", x0 - 0.04, x1 + 0.04, z0 - 0.02, z1, top, along_x=False)
        rail = self._piece["meshes"]["Rail"]
        for i in range(4):          # rail posts stand outside the wall: the deck keeps its whole width
            x = x0 + 0.1 + (x1 - x0 - 0.2) * i / 3
            rail.log((x, -0.4, z0 - 0.07), (x + self.rng.uniform(-0.02, 0.02), top + 0.95, z0 - 0.06), 0.06, FRAME, sides=8, rings=4, wobble=0.008)
        for y in (0.5, 0.9):
            rail.log((x0 - 0.05, top + y, z0 - 0.02), (x1 + 0.05, top + y + 0.02, z0 - 0.02), 0.04, FRAME, sides=7, rings=5, wobble=0.012)
        self.solid("Bank", (x0, -0.3, z0), (x1, top, z1))
        self.solid("Rail", (x0, top, z0 - 0.08), (x1, top + 0.94, z0 + 0.02))
        self.plank_stair("Warren_Stair", -22.06, 0.03, 15.08 + (16.46 - 15.08) * 0.5, 270.0, 1.38, lane + top - 0.03)
        # steps pegged into the bank's east end: the ground itself is walked on
        self.piece("Warren_Steps", -21.95, 0.45, 17.05, 0.0)
        pegs, high = self._piece["meshes"]["Pegs"], bank["y"] - 0.45
        for i in range(4):
            x = -0.42 + 0.24 * i
            y = high * (1.0 - (x + 0.5) / 0.95) - 0.02
            pegs.log((x, y, -0.55), (x + self.rng.uniform(-0.03, 0.03), y, 0.55), 0.06, FRAME, sides=8, rings=4, wobble=0.01)
            for z in (-0.45, 0.45):
                pegs.log((x + 0.07, y - 0.3, z), (x + 0.07, y + 0.07, z), 0.025, FRAME, sides=6, rings=2, wobble=0.0)

    # -- wretches' corner --------------------------------------------------------------------------
    def planks(self, name, x, y, z, yaw, length, wide):
        """A crossing of loose planks on two bearers; `length` along its x."""
        self.piece(name, x, y, z, yaw)
        half, w, rng = length * 0.5, wide * 0.5, self.rng
        for s in (-1, 1):
            self.log((-half + 0.15, -0.1, s * (w - 0.2)), (half - 0.15, -0.1, s * (w - 0.2) + rng.uniform(-0.05, 0.05)), 0.07, sides=8)
        deck, at = self._piece["meshes"]["Deck"], -w
        while at < w - 0.1:
            b = rng.uniform(0.17, 0.26)
            a0, a1 = -half + rng.uniform(-0.12, 0.12), half + rng.uniform(-0.12, 0.12)
            deck.box((a0, -0.035, at + 0.01), (a1, rng.uniform(-0.004, 0.004), min(at + b, w + 0.05) - 0.01), 0, WOOD)
            at += b
        self.solid("Planks", (-half, -0.1, -w), (half, 0.0, min(at, w)))   # the last gap is too narrow for a plank

    def wretches(self):
        self.planks("Wretches_Planks_Lane", -13.45, 0.65, 38.05, 0.0, 3.7, 0.9)
        self.planks("Wretches_Planks_Huts", -15.75, 0.63, 43.0, 0.0, 3.3, 1.1)

    # -- the arrival gate --------------------------------------------------------------------------
    def arrival(self):
        """The way from the gate to the south tower's door: a landing and level treads on the bank, their outer side held by stacked logs with a rail.
        Drawn in the gate's own frame (ArrivalGate: x into the camp, z along the wall)."""
        gate, yaw = (-38.4, 2.648, 36.3), 47.045
        ca, sa = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        with open(TOWER_GROUND, encoding="utf-8") as f:
            data = json.load(f)
        (i0, j0), rows = data["first"], data["heights"]

        def ground(x, z):
            """Highest corner-to-corner reading of the cell under a point of the gate's frame."""
            wx, wz = (gate[0] + x * ca + z * sa + 500.0) / CELL - i0, (gate[2] - x * sa + z * ca + 500.0) / CELL - j0
            i, j = int(wx), int(wz)
            u, v, a, b, c, d = wx - i, wz - j, rows[j][i], rows[j][i + 1], rows[j + 1][i], rows[j + 1][i + 1]
            one = a + (b - a) * u + (d - b) * v if u > v else a + (c - a) * v + (d - c) * u
            two = a + (b - a) * u + (c - a) * v if u + v < 1.0 else d + (c - d) * (1.0 - u) + (b - d) * (1.0 - v)
            return max(one, two) - gate[1]

        ox, oz = 2.8, -3.0
        self.piece("Arrival_TowerPath", gate[0] + ox * ca + oz * sa, gate[1], gate[2] - ox * sa + oz * ca, yaw)
        rng = self.rng
        spans = [(1.79, 3.4, -5.1, -3.72)] + [(2.32, 3.4, -3.72 + 0.56 * k, -3.72 + 0.56 * (k + 1)) for k in range(6)]     # clear of the notice post at (2.02, -3.08)
        outer, last, rail = [], 0.34, []                    # the first is the landing: 6 cm under the tower's threshold
        for k, (x0, x1, z0, z1) in enumerate(spans):
            points = [(x0 + (x1 - x0) * i / 8.0, z0 + (z1 - z0) * j / 6.0) for i in range(9) for j in range(7)]
            high, low = max(ground(*p) for p in points), min(ground(*p) for p in points)
            top = 0.34 if k == 0 else max(high + 0.045, last - 0.2)
            if top > last + 1e-6 or top < high + 0.03:
                raise RuntimeError("tread %d: top %.2f, last %.2f, ground %.2f" % (k, top, last, high))
            last = top
            a, b, c, d = x0 - ox, x1 - ox, z0 - oz, z1 - oz
            self.boards("Deck", a, b + 0.03, c, d + (0.03 if k else 0.0), top, along_x=True, wide=0.19)
            self.log((a + 0.02, top - BOARD - 0.07, d - 0.06), (b, top - BOARD - 0.07, d - 0.06), 0.07, sides=8)            # the riser under each lip
            edge = min(ground(x1, z0 + (z1 - z0) * j / 6.0) for j in range(7))
            if top - edge > 0.12:
                self.face((b - 0.06, c - 0.03), (b - 0.06, d + 0.03), edge - 0.15, top - BOARD)
            self.solid("Tread_%d" % k, (a, min(low, top - 0.2) - 0.1, c), (b, top, d))
            if k == 0:                                      # the landing's far end over the bank
                self.face((a, c + 0.06), (b, c + 0.06), min(ground(x0 + (x1 - x0) * i / 8.0, z0) for i in range(9)) - 0.15, top - BOARD)
            outer.append((b, c, d, top, edge))
        # stakes against the outer logs, tall ones for the rail where the bank falls away
        mesh, posts = self._piece["meshes"]["Rail"], []
        for b, c, d, top, edge in outer[:4]:
            for z in ((c + 0.08, d - 0.1) if d - c > 1.0 else (d - 0.1,)):
                mesh.log((b + 0.05, edge - 0.45, z), (b + 0.05 + rng.uniform(-0.02, 0.02), top + 0.95, z), 0.055, FRAME, sides=8, rings=4, wobble=0.008)
                posts.append((b + 0.05, top, z))
        a = spans[0][0] - ox
        top = outer[0][3]
        mesh.log((a + 0.12, -1.6, posts[0][2] - 0.14), (a + 0.12, top + 0.95, posts[0][2] - 0.14), 0.055, FRAME, sides=8, rings=4, wobble=0.008)
        for y in (0.5, 0.88):
            mesh.log((a - 0.02, top + y, posts[0][2] - 0.07), (posts[0][0] + 0.12, top + y + 0.02, posts[0][2] - 0.07), 0.04, FRAME, sides=7, rings=4, wobble=0.01)
            for p, q in zip(posts, posts[1:]):
                mesh.log((p[0] - 0.05, p[1] + y, p[2] - 0.1), (q[0] - 0.05, q[1] + y, q[2] + 0.1), 0.04, FRAME, sides=7, rings=3, wobble=0.008)
        self.solid("Rail_End", (a, top, posts[0][2] - 0.18), (posts[0][0] + 0.06, top + 0.93, posts[0][2] - 0.02))
        for k, (p, q) in enumerate(zip(posts, posts[1:])):
            self.solid("Rail_%d" % k, (p[0] - 0.09, min(p[1], q[1]), p[2]), (p[0] + 0.05, min(p[1], q[1]) + 0.9, q[2]))
        for b, c, d, top, edge in outer[4:]:                # low stakes further on
            if top - edge > 0.12:
                self.log((b + 0.04, edge - 0.35, (c + d) * 0.5), (b + 0.04, top + 0.03, (c + d) * 0.5), 0.05, sides=7)
        # For the bake the rail is the wall (Logs: not walkable) and the logs under the treads are nothing: a hand under the boards, they would cut the way.
        meshes = self._piece["meshes"]
        meshes["Risers"], meshes["Logs"] = meshes.pop("Logs"), meshes.pop("Rail")

    @staticmethod
    def _at(p, y):
        return p[0], y, p[1]

    def build(self):
        self.east_court()
        self.warren()
        self.wretches()
        self.arrival()


def main(write=True):
    works = Groundworks()
    works.build()
    name, out = "Groundworks", os.path.dirname(_HERE)
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in works.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if not mesh.faces:
                continue
            meshes[piece["name"] + "_" + part] = mesh
            listed.append({"object": piece["name"] + "_" + part, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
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
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    if not write:
        return {"total": sum(triangles.values())}
    export(objects, os.path.join(out, name + ".fbx"))
    parts = {"version": 1, "triangles": triangles, "total": sum(triangles.values()), "floors": works.floors, "stairs": works.stairs,
             "pieces": list(works.pieces.values())}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"total": parts["total"], "pieces": len(works.pieces)}


if __name__ == "__main__":
    print("groundworks:", main())
