"""Area 1 east court: the worker hut family (bunkhouse, twin hut, long hut, sleeping shed), the yard's fire, seats,
lantern pole, woodpile and barrels, the gateway's cut stumps, the hidden passage's tarp, the boards closing the
gaps, and two variations laid on kept single huts (a canvas patch, a bark roof), piece by piece. Real doors and
beds are the game's prefabs, placed by the builder (EastCourtBuilder.Place): none is modelled here.

Run in Blender (5.x):  blender -b -P build_east_court.py
or from a session:      runpy.run_path(r"...\\build_east_court.py", run_name="__main__")

Writes  ../EastCourt.fbx, ../EastCourt.json (pieces with their colliders, Not Walkable volumes, lights, kit goods,
        and the doorways EastCourtBuilder and the tests read) and EastCourt.blend (the built objects only: this
        script is the source).

The mesh helpers, the materials and the FBX export are the warehouse's: this script loads
../../warehouse/Source~/build_warehouse.py as a library (Camp/CLAUDE.md -> One wood, by construction). In Unity
the wood slots are remapped to the hut shell's materials, so the court reads as the huts' wood, and a few parts
take a material of their own by name (EastCourtBuilder.PartMaterials: Cloth, Bark). Straw on
the floors is the camp's clutter straw patch, listed with the kit goods.

Frame: the prefab's root stands unturned at CENTRE on the court's flat ground; x east, z north, y up from the
ground. Every piece is modelled round its own origin (on the ground where it stands) and placed by its WORLD
x, z and yaw, as EAST_COURT_CONCEPTS.md -> Build brief gives them. Sizes the game depends on are the constants of
the first block; the huts' own sizes (eave, pitch, post) are copied from build_worker_hut.py.
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "warehouse", "Source~", "build_warehouse.py"),
                      run_name="warehouse_lib")
Mesh, norm, cross, materials, export = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export"))
WOOD, FRAME, PALE, IRON, ROPE, TAR, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "PALE", "IRON", "ROPE", "TAR", "TARP"))
CLOTH = TARP                          # every cloth part takes its own material in Unity, by part name

# --- Build brief (world x, z) ---------------------------------------------------------------------
CENTRE = (16.0, 18.0)                # the root
GROUND_WORLD_Y = 0.47                # the court is flat
BUNKHOUSE = (9.38, 13.2)             # 4.5 x 7 m, ridge north-south (moved 0.47 m west by hand on 2026-12-08)
BUNK_HALF = (2.25, 3.5)              # across the ridge (x), along it (z)
BUNK_DOOR_EAST = (-0.5, 0.5)         # along the east wall (z), to the yard
BUNK_DOOR_NORTH = (-0.5, 0.5)        # along the north gable (x), to the gateway
SHED = (18.9, 11.0)                  # 5.5 (x) x 2.5 (z) m against the inner palisade, open to the north
SHED_HALF = (2.75, 1.25)
SHED_HIGH, SHED_LOW = 2.75, 2.15     # underside of the roof boards at the palisade and at the open front
TWIN = (21.5, 28.4)                  # 6.2 (x) x 3 (z) m, ridge east-west; the long hut stands before its east half
TWIN_HALF = (1.5, 3.1)               # across the ridge (z), along it (x)
TWIN_DOORS = ((-1, -2.05, -1.05), (1, 1.05, 2.05))   # side (-1 south: the court, 1 north: the lane), from x, to x
PORCH = (-2.6, -0.5, 1.5)            # over the west door: from x, to x, depth
LONG = (23.1, 24.1)                  # 3 x 4 m, ridge north-south, door west
LONG_HALF = (1.5, 2.0)
LONG_DOOR = (-1.4, -0.4)             # along the west wall (z)
GATEWAY = (9.0, 19.9)                # the opening in Camp/WallRun: z 18.0..21.8
GATE_STUMPS = (-1.7, 1.65)           # cut stumps left at its two ends (z from the piece)
LANTERN_POLE = (9.95, 21.5, 225.0)   # at the gateway's inner edge, its arm toward the square
FIRE = (16.8, 19.7)
SEATS = ((17.1, 21.6), (18.7, 19.3), (16.2, 17.9))
STOOL = (15.05, 20.6)
FIREWOOD = (19.15, 19.42, 101.9)     # behind Seat_B, along it: on ground the seat already closes
WHEEL_POLE = 5.5                     # the lantern pole's top, over every roof from the square (camp-districts.md)
WOODPILE = (11.93, 15.6, 90.0)       # against the bunkhouse's east wall
BLOCK = (13.6, 16.6)
BARREL_SHED = (15.6, 12.3)
BARREL_LONG = (21.2, 25.5)
PASSAGE = (21.75, 21.32)             # the tarp across the gap between worker-hut-15 and the long hut
PASSAGE_HALF = 0.72                  # its posts, north and south of the middle
GAPS = (("Gap_LongTwin_W", 21.8, 26.5, 0.75), ("Gap_LongTwin_E", 24.4, 26.5, 0.75),
        ("Gap_Bunk_W", 7.33, 9.5, 0.45), ("Gap_Bunk_E", 11.43, 9.5, 0.45))   # name, x, z, length along z
# Variations on kept huts: the hut's world x, z and yaw as it stands in the scene (not followed if the hut moves)
FLOOR_BED = "Bed_FloorPallet"        # not a kit prop: the builder places the bed prefab of that name
HUT_CANVAS = (23.22, 18.85, 270.2)   # worker-hut-15: a canvas patch over a roof corner
HUT_BARK = (13.54, 27.62, 135.0)     # worker-hut-14 (2): bark slabs over the roof boards

# --- Construction (the hut shell's sizes: build_worker_hut.py) ------------------------------------
EAVE = 2.5
PITCH = math.radians(28.0)
TAN, COS, SIN = math.tan(PITCH), math.cos(PITCH), math.sin(PITCH)
DOOR_HEAD = 2.14
POST = 0.14
BOARD = 0.035
PLATE = 0.12
WALL_BOX = 0.2
EAVE_OVER, GABLE_OVER = 0.2, 0.15
HUT_HALF, HUT_REACH, HUT_GABLE = 1.5, 1.69, 1.59   # a tight hut shell: wall line, roof edge from the middle, roof end

NOT_WALKABLE = ("Roof", "Furniture", "Yard", "Porch", "Bark")
IGNORED = ("Cloth", "Sacks", "Blankets", "Marks", "Straw", "Hang")


def hut_roof_top(x):
    """Top of a kept hut's roof boards above its local x."""
    return EAVE + (HUT_HALF - abs(x)) * TAN + 0.02 + 0.03 / COS


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


class House:
    """A gabled board building in a piece's frame: `ridge` is the axis its ridge runs along ('x' or 'z'), `hc` its
    half size across the ridge, `hr` along it. Points are given as (c, y, r): across, up, along."""

    def __init__(self, ridge, hc, hr):
        self.ridge, self.hc, self.hr = ridge, hc, hr
        self.ci, self.ri = (0, 2) if ridge == "z" else (2, 0)

    def p(self, c, y, r):
        return (c, y, r) if self.ridge == "z" else (r, y, c)

    def under(self, c):
        """Underside of the roof boards above `c`."""
        return EAVE + (self.hc - abs(c)) * TAN + 0.02


class Court:
    def __init__(self, seed=83):
        self.rng = random.Random(seed)
        self.pieces = {}
        self._piece = None
        self.doors = []

    parts = property(lambda self: self._piece["meshes"])

    # -- parts file --------------------------------------------------------------------------------
    def piece(self, name, wx, wz, yaw=0.0):
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        self._piece = {"name": name, "position": [round(wx - CENTRE[0], 4), 0.0, round(wz - CENTRE[1], 4)], "yaw": yaw,
                       "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [],
                       "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        return self.parts

    def end_piece(self):
        self._piece = None

    def collider(self, name, lo, hi, euler=(0.0, 0.0, 0.0), solid=True, block=None):
        """A box of the piece's frame: a solid collider, and a Not Walkable volume grown by `block` (None: none)."""
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        size = [abs(hi[i] - lo[i]) for i in range(3)]
        if solid:
            self._piece["colliders"].append({"name": name, "centre": [round(c, 4) for c in mid], "size": [round(c, 4) for c in size],
                                             "euler": [round(c, 3) for c in euler]})
        if block is not None:
            self._piece["notWalkable"].append({"name": name, "centre": [round(mid[0], 4), round(max(mid[1], 0.6), 4), round(mid[2], 4)],
                                               "size": [round(size[0] + block, 4), round(max(size[1], 1.2), 4), round(size[2] + block, 4)],
                                               "euler": [round(c, 3) for c in euler]})

    def put(self, kit, p, yaw=0.0, scale=1.0):
        self._piece["goods"].append({"kit": kit, "position": [round(c, 3) for c in p], "euler": [0.0, yaw, 0.0], "scale": scale, "solid": False})

    # -- walls -------------------------------------------------------------------------------------
    @staticmethod
    def posts_for(a, b, openings, corners):
        ends = [a + POST * 0.5, b - POST * 0.5]
        pts = set(ends) if corners else set()
        for o in openings:
            pts |= {o[0] - POST * 0.5, o[1] + POST * 0.5}
        marks = sorted(pts | set(ends))
        out = list(pts)
        for p, q in zip(marks, marks[1:]):
            if any(o[0] - POST <= p and q <= o[1] + POST for o in openings):
                continue
            n = int((q - p) / 1.7)
            out.extend(p + (q - p) * i / (n + 1) for i in range(1, n + 1))
        return sorted(out)

    def wall(self, h, name, run, line, out, openings=(), plain=False):
        """One wall of house `h`: `run` 'r' is a side wall (along the ridge, at across = line), 'c' a gable (across
        the ridge, at along = line). Posts outside, horizontal boards inside, cut round the doorways (from, to,
        head); a gable is boarded vertically above the eave. `plain`: boards only, no posts (a partition)."""
        frame, walls, rng = self.parts["Frame"], self.parts["Walls"], self.rng
        gable = run == "c"
        a, b = (-h.hc, h.hc) if gable else (-h.hr, h.hr)
        grain = h.ci if gable else h.ri

        def p(along, across, y):
            return h.p(along, y, across) if gable else h.p(across, y, along)

        centre = line - out * POST * 0.5
        if not plain:
            for at in self.posts_for(a, b, openings, corners=not gable):
                frame.box(p(at - POST * 0.5, centre - POST * 0.5, -0.3), p(at + POST * 0.5, centre + POST * 0.5, EAVE - PLATE), 1, FRAME)
            frame.box(p(a + (POST if gable else 0.0), centre - POST * 0.5, EAVE - PLATE), p(b - (POST if gable else 0.0), centre + POST * 0.5, EAVE),
                      grain, FRAME)
            for o in openings:
                frame.box(p(o[0] - 0.02, centre - 0.05, o[2]), p(o[1] + 0.02, centre + 0.05, o[2] + 0.1), grain, FRAME)
        inner = line - out * POST if not plain else line
        top = EAVE - 0.02
        for ya, yb in ((-0.1, DOOR_HEAD), (DOOR_HEAD, top)) if openings else ((-0.1, top),):
            spans, x = [], a + 0.02
            for o in sorted(openings):
                if yb <= o[2] + 1e-3:
                    spans.append((x, o[0]))
                    x = o[1]
            spans.append((x, b - 0.02))
            for r0, r1 in walls.rows(ya, yb):
                for s0, s1 in spans:
                    if s1 - s0 < 0.05:
                        continue
                    for q0, q1 in walls.pieces(s0, s1):
                        d = rng.uniform(0.0, 0.006)
                        if rng.random() < 0.012:
                            continue   # a board missing: a gap to the light
                        walls.box(p(q0 + 0.002, inner - out * (BOARD + d), r0), p(q1 - 0.002, inner - out * d, r1 - 0.004), grain, WOOD)
        if gable or plain:   # vertical boards up to the roof
            for r0, r1 in walls.rows(a + 0.02, b - 0.02, 0.16):
                d = rng.uniform(0.0, 0.005)
                c0, c1 = inner - out * (BOARD + d) + out * 0.04, inner - out * d + out * 0.04
                lift = rng.uniform(-0.012, 0.0)

                def skew(c, lift=lift):
                    return [c[i] if i != 1 else h.under(c[h.ci]) - 0.012 + lift for i in range(3)] if c[1] > EAVE else c

                walls.box(p(r0 + 0.002, c0, EAVE - 0.06), p(r1 - 0.002, c1, EAVE + 1.0), 1, WOOD, skew=skew)
        mid = line - out * WALL_BOX * 0.5 if not plain else line
        x = a
        for o in sorted(openings):
            if o[0] - x > 0.02:
                self.collider(name, p(x, mid - WALL_BOX * 0.5, -0.1), p(o[0], mid + WALL_BOX * 0.5, EAVE))
            self.collider(name + "_Header", p(o[0], mid - WALL_BOX * 0.5, o[2]), p(o[1], mid + WALL_BOX * 0.5, EAVE))
            self.doors.append({"piece": self._piece["name"], "wall": name, "from": round(o[0], 3), "to": round(o[1], 3), "head": o[2]})
            x = o[1]
        if b - x > 0.02:
            self.collider(name, p(x, mid - WALL_BOX * 0.5, -0.1), p(b, mid + WALL_BOX * 0.5, EAVE))
        if gable or plain:
            self.collider(name + "_Gable", p(a + 0.8, mid - WALL_BOX * 0.5, EAVE), p(b - 0.8, mid + WALL_BOX * 0.5, EAVE + (h.hc - 0.8) * TAN))

    def shell(self, h, side_doors=(), gable_doors=()):
        """The four walls. `side_doors`: (side -1 | 1, from, to) along the ridge; `gable_doors` likewise across it."""
        names = {("r", -1): "Wall_West", ("r", 1): "Wall_East", ("c", -1): "Wall_South", ("c", 1): "Wall_North"} if h.ridge == "z" else \
                {("r", -1): "Wall_South", ("r", 1): "Wall_North", ("c", -1): "Wall_West", ("c", 1): "Wall_East"}
        for run, half, doors in (("r", h.hc, side_doors), ("c", h.hr, gable_doors)):
            for side in (-1, 1):
                self.wall(h, names[(run, side)], run, side * half, side, [(d[1], d[2], DOOR_HEAD) for d in doors if d[0] == side])
        frame = self.parts["Frame"]
        for t in (-0.34, 0.34):   # tie poles across the room
            frame.log(h.p(-h.hc + POST, EAVE - 0.05, t * 2.0 * h.hr * 0.5), h.p(h.hc - POST, EAVE - 0.04, t * 2.0 * h.hr * 0.5), 0.05, FRAME, sides=6, rings=3, wobble=0.008)

    def roof(self, h, bark=False, eave_over=EAVE_OVER):
        """Rough boards down each slope on pole rafters, a bark ridge log, two lashed weight poles a slope."""
        roof, frame, rng = self.parts["Roof"], self.parts["Frame"], self.rng
        length = (h.hr + GABLE_OVER) * 2.0
        slope = (h.hc + eave_over) / COS
        peak = h.p(0.0, h.under(0.0), 0.0)
        ridge = h.p(0.0, 0.0, 1.0)
        for side in (-1, 1):
            down, normal = h.p(side * COS, -SIN, 0.0), h.p(side * SIN, COS, 0.0)
            for za, zb in roof.rows(-length * 0.5, length * 0.5, 0.16):
                if rng.random() < 0.03:
                    continue   # a board gone: a stripe of sun
                rag = rng.uniform(-0.12, 0.05)
                ln = slope + rag
                o = [peak[k] + down[k] * ln * 0.5 + normal[k] * (0.015 + rng.uniform(0.0, 0.006)) + ridge[k] * (za + zb) * 0.5 for k in range(3)]
                roof.framed(o, down, normal, ridge, (ln * 0.5, 0.015, (zb - za) * 0.5 - 0.003), 0, WOOD)
            n = max(3, int(length / 1.1) + 1)
            for i in range(n):   # pole rafters
                z = -h.hr + POST * 0.5 + i * (2.0 * h.hr - POST) / (n - 1)
                a = [peak[k] - normal[k] * 0.05 + ridge[k] * z for k in range(3)]
                b = [a[k] + down[k] * (slope - 0.08) for k in range(3)]
                frame.log(a, b, 0.04, FRAME, sides=6, rings=3, wobble=0.006)
            for end in (-1, 1):   # barge boards
                o = [peak[k] + down[k] * (slope * 0.5 - 0.02) - normal[k] * 0.03 + ridge[k] * end * (length * 0.5 + 0.014) for k in range(3)]
                roof.framed(o, down, normal, ridge, (slope * 0.5, 0.07, 0.014), 0, FRAME)
            if bark:
                self.bark(self.parts["Bark"], peak, down, normal, ridge, slope, length, 0.04)
            for t in (0.3, 0.74):   # weight poles, lashed at their ends
                c = [peak[k] + down[k] * slope * t + normal[k] * (0.1 if bark else 0.075) for k in range(3)]
                a = [c[k] - ridge[k] * (length * 0.5 + 0.12) for k in range(3)]
                b = [c[k] + ridge[k] * (length * 0.5 + 0.12) for k in range(3)]
                roof.log(a, b, 0.04, FRAME, sides=6, rings=5, wobble=0.012)
                for end in (a, b):
                    q = [end[k] + ridge[k] * (0.14 if end is a else -0.14) for k in range(3)]
                    roof.framed(q, ridge, normal, down, (0.03, 0.06, 0.06), 0, ROPE)
            self.collider("Roof_%s" % ("A" if side < 0 else "B"), *self.slab(h, side, slope, length))
        top = [peak[k] + (0.06 if k == 1 else 0.0) for k in range(3)]
        roof.log([top[k] - ridge[k] * (length * 0.5 + 0.08) for k in range(3)], [top[k] + ridge[k] * (length * 0.5 + 0.08) for k in range(3)],
                 0.06, FRAME, sides=7, rings=6, wobble=0.012)

    @staticmethod
    def slab(h, side, slope, length):
        """A roof slope as a turned box: lo, hi and euler for `collider`."""
        mid = h.p(side * h.hc * 0.5, EAVE + h.hc * TAN * 0.5 + 0.03, 0.0)
        half = (slope * 0.5, 0.08, length * 0.5) if h.ridge == "z" else (length * 0.5, 0.08, slope * 0.5)
        euler = (0.0, 0.0, -side * math.degrees(PITCH)) if h.ridge == "z" else (side * math.degrees(PITCH), 0.0, 0.0)
        return [mid[i] - half[i] for i in range(3)], [mid[i] + half[i] for i in range(3)], euler

    def bark(self, mesh, peak, down, normal, ridge, slope, length, lift):
        """Overlapping slabs of rough bark over a slope, in three courses from the eave up."""
        rng = self.rng
        courses = 3
        step = slope / courses
        for c in range(courses):
            z = -length * 0.5 - 0.03
            while z < length * 0.5:
                w = min(rng.uniform(0.22, 0.42), length * 0.5 + 0.04 - z)
                if w < 0.08:
                    break
                ln = step + 0.14 + rng.uniform(-0.04, 0.05)
                mid = slope - c * step - ln * 0.5 + rng.uniform(0.0, 0.06)
                up = lift + (courses - 1 - c) * 0.0 + (0.012 if int(z * 7) % 2 else 0.0) + c * 0.014
                o = [peak[k] + down[k] * mid + normal[k] * up + ridge[k] * (z + w * 0.5) for k in range(3)]
                mesh.framed(o, down, normal, ridge, (ln * 0.5, 0.014, w * 0.5 + 0.01), 0, FRAME, jitter=0.05)
                z += w

    # -- furniture and yard things -----------------------------------------------------------------
    def pallet(self, name, x, z, along_z=True, solid=True):
        """A low pallet bed of rough planks, 0.8 x 1.9 m, with a blanket: centre x, z."""
        f, rng = self.parts["Furniture"], self.rng
        hx, hz = (0.4, 0.95) if along_z else (0.95, 0.4)
        for s in (-1, 1):   # two bearers
            lo, hi = ((x + s * (hx - 0.1) - 0.05, 0.0, z - hz), (x + s * (hx - 0.1) + 0.05, 0.16, z + hz)) if along_z else \
                     ((x - hx, 0.0, z + s * (hz - 0.1) - 0.05), (x + hx, 0.16, z + s * (hz - 0.1) + 0.05))
            f.box(lo, hi, 2 if along_z else 0, FRAME)
        a, b = (z - hz, z + hz) if along_z else (x - hx, x + hx)
        for r0, r1 in f.rows(a, b, 0.15):
            d = rng.uniform(0.0, 0.008)
            lo, hi = ((x - hx, 0.16, r0 + 0.008), (x + hx, 0.19 + d, r1 - 0.008)) if along_z else ((r0 + 0.008, 0.16, z - hz), (r1 - 0.008, 0.19 + d, z + hz))
            f.box(lo, hi, 0 if along_z else 2, WOOD)
        top = 0.2
        if along_z:   # the blanket leaves the head end bare
            self.blanket(x, z + 0.12, hx - 0.02, hz - 0.2, top)
        else:
            self.blanket(x + 0.12, z, hx - 0.2, hz - 0.02, top)
        if solid:
            self.collider(name, (x - hx, 0.0, z - hz), (x + hx, 0.26, z + hz))

    def sack(self, x, z, size=0.42, y=0.0):
        """A full sack slumped on the ground: a wide belly, narrower shoulders, a tied neck."""
        mesh, rng, s = self.parts["Sacks"], self.rng, size
        a = rng.uniform(0.0, math.pi)
        ax, az = (math.cos(a), 0.0, math.sin(a)), (-math.sin(a), 0.0, math.cos(a))
        for cy, half in ((0.2, (0.5, 0.2, 0.42)), (0.5, (0.4, 0.14, 0.33)), (0.7, (0.2, 0.08, 0.16))):
            mesh.framed((x, y + s * cy, z), ax, (0.0, 1.0, 0.0), az, (s * half[0], s * half[1], s * half[2]), 0, CLOTH, mode="stone", jitter=0.14)

    def straw(self, lo, hi, patches=5):
        """Trodden straw over a floor rectangle (x, z): the camp's clutter straw patch, placed by the builder."""
        rng = self.rng
        for _ in range(patches):
            self.put("Clutter_Straw", (rng.uniform(lo[0], hi[0]), 0.0, rng.uniform(lo[1], hi[1])), round(rng.uniform(0.0, 360.0), 1), round(rng.uniform(0.4, 0.5), 2))

    def blanket(self, x, z, hx, hz, top):
        """A coarse blanket thrown over a bed: a rumpled sheet hanging a little over its long sides."""
        rng, rows, cols = self.rng, 7, 5
        along_z = hz >= hx
        grid = []
        for r in range(rows):
            row = []
            for c in range(cols):
                u, v = c / (cols - 1) * 2.0 - 1.0, r / (rows - 1) * 2.0 - 1.0
                edge = abs(u) > 0.99
                y = top + (0.0 if edge else 0.035 + rng.uniform(0.0, 0.025)) - (0.1 if edge else 0.0)
                a, b = (u * (hx + (0.03 if edge else 0.0)), v * hz * rng.uniform(0.97, 1.0)) if along_z else (v * hx * rng.uniform(0.97, 1.0), u * (hz + (0.03 if edge else 0.0)))
                row.append((x + a, y, z + b))
            grid.append(row)
        self.parts["Blankets"].sheet(grid, CLOTH)

    def crate(self, name, x, z, size=0.5, height=0.45, yaw=0.0):
        f = self.parts["Furniture"]
        a = math.radians(yaw)
        ax, az = (math.cos(a), 0.0, -math.sin(a)), (math.sin(a), 0.0, math.cos(a))
        h = size * 0.5
        f.framed((x, height * 0.5, z), ax, (0.0, 1.0, 0.0), az, (h - 0.02, height * 0.5 - 0.01, h - 0.02), 0, WOOD)
        for s in (-1, 1):
            for y in (0.06, height - 0.06):
                o = [x + az[0] * s * (h - 0.012), y, z + az[2] * s * (h - 0.012)]
                f.framed(o, ax, (0.0, 1.0, 0.0), az, (h, 0.035, 0.012), 0, FRAME)
        self.collider(name, (x - h, 0.0, z - h), (x + h, height, z + h), (0.0, yaw, 0.0))

    def plank_wall(self, mesh, runs_x, a, b, line, top, thick=0.03, foot=-0.08, ragged=0.05):
        for r0, r1 in mesh.rows(a, b, 0.15):
            t = (top((r0 + r1) * 0.5) if callable(top) else top) - self.rng.uniform(0.0, ragged)
            lo, hi = ((r0 + 0.003, foot, line - thick * 0.5), (r1 - 0.003, t, line + thick * 0.5)) if runs_x else \
                     ((line - thick * 0.5, foot, r0 + 0.003), (line + thick * 0.5, t, r1 - 0.003))
            mesh.box(lo, hi, 1, WOOD)

    def barrel(self, mesh, name, x, z, radius=0.29, height=0.82):
        for y0, y1, r in ((0.0, height * 0.3, radius * 0.93), (height * 0.3, height * 0.7, radius), (height * 0.7, height, radius * 0.93)):
            mesh.log((x, y0, z), (x, y1, z), r, FRAME, sides=12, rings=2, wobble=0.0)
        for y in (height * 0.22, height * 0.78):
            mesh.ring((x, y, z), radius * 0.97, 0.014, TAR, segs=12, sides=4)
        self.collider(name, (x - radius, 0.0, z - radius), (x + radius, height, z + radius), block=0.15)

    # -- the buildings -----------------------------------------------------------------------------
    def bunkhouse(self):
        self.piece("Bunkhouse", *BUNKHOUSE)
        hc, hr = BUNK_HALF
        h = House("z", hc, hr)
        self.shell(h, side_doors=[(1, BUNK_DOOR_EAST[0], BUNK_DOOR_EAST[1])], gable_doors=[(1, BUNK_DOOR_NORTH[0], BUNK_DOOR_NORTH[1])])
        self.roof(h)
        f, frame = self.parts["Furniture"], self.parts["Frame"]
        wall = hc - POST - BOARD - 0.45           # a pallet's middle, against a side wall
        for i, z in enumerate((-2.3, -0.1, 2.1)):
            self.pallet("Pallet_W%d" % i, -wall, z)
        for i, z in enumerate((-2.3, 2.1)):
            self.pallet("Pallet_E%d" % i, wall, z)
        end = -hr + POST + BOARD
        self.crate("CrateTable", 0.0, end + 0.32, 0.5, 0.46)
        f.box((-0.03, 0.46, end + 0.27), (0.03, 0.47, end + 0.33), 0, TAR)                     # a clay dish
        f.log((0.0, 0.47, end + 0.3), (0.0, 0.53, end + 0.3), 0.014, PALE, sides=6, rings=2, wobble=0.0)   # a tallow stub
        self.put("SM_Bowl_01", (0.16, 0.46, end + 0.4), 30.0)
        self.sack(-0.52, end + 0.3)
        self.sack(0.55, end + 0.28)
        self.crate("Box", 1.3, 0.9, 0.55, 0.34, 20.0)
        wx = -hc + POST + BOARD                   # a peg rail on the west wall
        frame.box((wx, 1.6, 0.6), (wx + 0.03, 1.68, 1.7), 2, FRAME)
        for z in (0.75, 1.05, 1.35, 1.6):
            frame.box((wx + 0.03, 1.62, z - 0.012), (wx + 0.1, 1.645, z + 0.012), 0, FRAME)
        self.straw((-0.7, -hr + 1.0), (0.7, hr - 1.2), 4)
        self.end_piece()

    def twin_hut(self):
        self.piece("TwinHut", *TWIN)
        hc, hr = TWIN_HALF
        h = House("x", hc, hr)
        self.shell(h, side_doors=TWIN_DOORS)
        self.roof(h)
        self.wall(h, "Partition", "c", 0.0, 1, plain=True)
        back = hc - POST - BOARD - 0.45
        for i, (x, side) in enumerate(((-1.7, 1), (1.7, -1))):   # each room: a pallet along the wall facing its door, a sack, straw
            self.pallet("Pallet_%d" % i, x, side * back, along_z=False)
            self.sack(x + (1.0 if x < 0 else -1.0), side * (back + 0.05))
            self.straw((x - 0.5, -0.5), (x + 0.5, 0.2), 1)
        # the porch over the west door: boards on two pole rafters, on two posts with the bark half on
        porch = self.parts["Porch"]
        x0, x1, depth = PORCH
        z0, z1 = -hc - 0.02, -hc - depth
        y0, y1 = EAVE - 0.12, 2.2
        for i, x in enumerate((x0 + 0.1, x1 - 0.1)):
            porch.log((x, -0.3, z1 + 0.1), (x + 0.02, y1 + 0.02, z1 + 0.1), 0.06, FRAME, sides=7, rings=4, wobble=0.01)
            self.collider("PorchPost_%d" % i, (x - 0.07, 0.0, z1 + 0.03), (x + 0.07, y1, z1 + 0.17), block=0.1)
            porch.log((x, y0 + 0.02, z0), (x, y1 + 0.02, z1 - 0.15), 0.04, FRAME, sides=6, rings=3, wobble=0.006)
        porch.log((x0 - 0.1, y1 + 0.03, z1 + 0.1), (x1 + 0.1, y1 + 0.04, z1 + 0.1), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        d = norm((0.0, y1 - y0, z1 - z0))
        n = norm(cross((1.0, 0.0, 0.0), d))
        n = n if n[1] > 0 else [-c for c in n]
        run = math.sqrt((y1 - y0) ** 2 + (z1 - z0) ** 2) + 0.2
        for xa, xb in porch.rows(x0 - 0.1, x1 + 0.1, 0.16):
            ln = run + self.rng.uniform(-0.12, 0.04)
            o = [(xa + xb) * 0.5, y0 + d[1] * ln * 0.5 + n[1] * 0.07, z0 + d[2] * ln * 0.5 + n[2] * 0.07]
            porch.framed(o, d, n, (1.0, 0.0, 0.0), (ln * 0.5, 0.014, (xb - xa) * 0.5 - 0.003), 0, WOOD)
        pitch = math.degrees(math.atan2(y0 - y1, z0 - z1))
        self.collider("Porch", (x0 - 0.1, (y0 + y1) * 0.5 + 0.05, (z0 + z1) * 0.5 - run * 0.5), (x1 + 0.1, (y0 + y1) * 0.5 + 0.17, (z0 + z1) * 0.5 + run * 0.5),
                      (-pitch, 0.0, 0.0))
        # the bench by the court door: a plank on two blocks
        f = self.parts["Furniture"]
        bz0, bz1 = -hc - 0.42, -hc - 0.1
        f.box((-0.75, 0.4, bz0), (0.75, 0.45, bz1), 0, WOOD)
        for x in (-0.55, 0.55):
            f.log((x, 0.2, bz0 + 0.02), (x, 0.2, bz1 - 0.02), 0.2, FRAME, sides=8, rings=2, wobble=0.0)
        self.collider("Bench", (-0.75, 0.0, bz0), (0.75, 0.45, bz1), block=0.1)
        self.end_piece()

    def long_hut(self):
        self.piece("LongHut", *LONG)
        hc, hr = LONG_HALF
        h = House("z", hc, hr)
        self.shell(h, side_doors=[(-1, LONG_DOOR[0], LONG_DOOR[1])])
        self.roof(h, bark=True, eave_over=0.12)
        wall = hc - POST - BOARD - 0.45
        self.pallet("Pallet", wall, 0.6)
        self.crate("Crate", -0.75, 1.45, 0.5, 0.45, 8.0)
        self.sack(0.5, -1.45)
        self.straw((-0.4, -0.2), (0.2, 1.0), 1)
        self.end_piece()

    def shed(self):
        """A board roof on six posts against the palisade (-z), open to the yard (+z), boarded at its two ends."""
        self.piece("SleepingShed", *SHED)
        s, rng = self.parts["Yard"], self.rng
        hx, hz = SHED_HALF
        tan = (SHED_HIGH - SHED_LOW) / (2.0 * hz)
        for i, x in enumerate((-hx + 0.08, 0.0, hx - 0.08)):
            for j, (z, top) in enumerate(((-hz + 0.08, SHED_HIGH), (hz - 0.08, SHED_LOW))):
                s.log((x, -0.3, z), (x + rng.uniform(-0.02, 0.02), top - 0.02, z), 0.07, FRAME, sides=8, rings=4, wobble=0.01)
                self.collider("Post_%d%d" % (i, j), (x - 0.08, 0.0, z - 0.08), (x + 0.08, top, z + 0.08), block=0.08)
        for z, top in ((-hz + 0.08, SHED_HIGH), (hz - 0.08, SHED_LOW)):   # plates
            s.log((-hx - 0.1, top + 0.03, z), (hx + 0.1, top + 0.04, z), 0.055, FRAME, sides=7, rings=5, wobble=0.01)
        for x in (-hx + 0.02, hx - 0.02):   # the end walls: vertical boards on two rails
            for y in (0.5, 1.5):
                s.box((x - 0.04, y, -hz + 0.1), (x + 0.04, y + 0.07, hz - 0.15), 2, FRAME)
            self.plank_wall(s, False, -hz + 0.05, hz - 0.1, x, lambda z: SHED_HIGH - (z + hz) * tan - 0.04)
        self.collider("End_W", (-hx - 0.06, 0.0, -hz), (-hx + 0.1, SHED_LOW, hz))
        self.collider("End_E", (hx - 0.1, 0.0, -hz), (hx + 0.06, SHED_LOW, hz))
        roof = self.parts["Roof"]
        z0, z1 = -hz - 0.1, hz + 0.3
        d = norm((0.0, -(z1 - z0) * tan, z1 - z0))
        n = (0.0, d[2], -d[1])
        run = (z1 - z0) / d[2]
        y0 = SHED_HIGH + 0.1 * tan + 0.07
        for xa, xb in roof.rows(-hx - 0.2, hx + 0.2, 0.16):
            if rng.random() < 0.025:
                continue
            ln = run + rng.uniform(-0.14, 0.04)
            o = [(xa + xb) * 0.5, y0 + d[1] * ln * 0.5 + n[1] * 0.02, z0 + d[2] * ln * 0.5 + n[2] * 0.02]
            roof.framed(o, d, n, (1.0, 0.0, 0.0), (ln * 0.5, 0.015, (xb - xa) * 0.5 - 0.003), 0, WOOD)
        for i in range(6):   # pole rafters
            x = -hx + 0.1 + i * (2.0 * hx - 0.2) / 5
            roof.log((x, y0 - 0.04, z0), (x, y0 - 0.04 + d[1] * run, z1), 0.04, FRAME, sides=6, rings=3, wobble=0.006)
        for t in (0.3, 0.75):
            roof.log((-hx - 0.3, y0 + d[1] * run * t + 0.085, z0 + d[2] * run * t), (hx + 0.3, y0 + d[1] * run * t + 0.085, z0 + d[2] * run * t),
                     0.04, FRAME, sides=6, rings=5, wobble=0.012)
        mid_y = y0 + d[1] * run * 0.5
        self.collider("Roof", (-hx - 0.2, mid_y - 0.07, (z0 + z1) * 0.5 - run * 0.5), (hx + 0.2, mid_y + 0.07, (z0 + z1) * 0.5 + run * 0.5),
                      (math.degrees(math.atan(tan)), 0.0, 0.0))
        for x in (-1.75, 0.0, 1.75):   # three beds on the ground: the game's floor bed (pillow at its +X), heads to the palisade
            self.put(FLOOR_BED, (x + rng.uniform(-0.05, 0.05), 0.0, -0.1), round(90.0 + rng.uniform(-6.0, 6.0), 1))
        # a kit lantern on a rope from the fourth rafter, over the beds' feet: the shed was black at night.
        # The stream is put back after it, so the pieces drawn later keep their boards.
        kept = rng.getstate()
        lz = 0.35
        ly = y0 - 0.04 + d[1] / d[2] * (lz - z0) - 0.03
        lx = -hx + 0.1 + 3 * (2.0 * hx - 0.2) / 5
        for k in range(2):
            s.box((lx - 0.05, ly - 0.02, lz - 0.02 + k * 0.03), (lx + 0.05, ly + 0.08, lz + k * 0.03), 0, ROPE)
        self._piece["lanterns"].append({"name": "ShedLantern", "position": [round(lx, 3), round(ly - 0.03, 3), lz], "out": [0.0, 0.0, 1.0]})
        rng.setstate(kept)
        self.end_piece()

    # -- the yard ----------------------------------------------------------------------------------
    def fire(self):
        y, rng = self.piece("Fire", *FIRE)["Yard"], self.rng
        stones = self._piece["meshes"]["Yard"]
        for i in range(11):
            a = 2.0 * math.pi * i / 11 + rng.uniform(-0.08, 0.08)
            r = 0.52 + rng.uniform(-0.03, 0.03)
            stones.stone((r * math.cos(a), 0.07, r * math.sin(a)), (rng.uniform(0.22, 0.3), rng.uniform(0.15, 0.2), rng.uniform(0.17, 0.22)), yaw=a + math.pi * 0.5)
        y.log((0.0, -0.02, 0.0), (0.0, 0.035, 0.0), 0.44, TAR, sides=12, rings=2, wobble=0.0)   # ash
        for i in range(4):
            a = rng.uniform(0.0, math.pi)
            y.log((-0.24 * math.cos(a), 0.06 + i * 0.02, -0.24 * math.sin(a)), (0.24 * math.cos(a), 0.09 + i * 0.03, 0.24 * math.sin(a)), 0.04, TAR, sides=6, rings=2, wobble=0.0)
        gone = Mesh(rng)     # the tripod, chain and pot that stood here: still drawn from the random stream, so the rest stays as it was
        for i in range(3):
            a = 2.0 * math.pi * i / 3 + 0.4
            gone.log((0.62 * math.cos(a), -0.05, 0.62 * math.sin(a)), (-0.03 * math.cos(a), 1.42, -0.03 * math.sin(a)), 0.016, TAR, sides=5, rings=2, wobble=0.0)
        gone.log((0.0, 0.84, 0.0), (0.0, 1.34, 0.0), 0.007, TAR, sides=4, rings=2, wobble=0.0)
        self.collider("FireRing", (-0.62, 0.0, -0.62), (0.62, 0.25, 0.62), block=0.2)
        self._piece["lights"].append({"name": "YardFire", "position": [0.0, 1.5, 0.0]})   # high: lower, the stones shadow the whole yard
        self.end_piece()
        for i, (sx, sz) in enumerate(SEATS):   # log seats, each turned to face the fire
            yaw = math.degrees(math.atan2(sx - FIRE[0], sz - FIRE[1]))
            y = self.piece("Seat_%s" % "ABC"[i], sx, sz, round(yaw, 1))["Yard"]
            half = rng.uniform(0.7, 0.85)
            y.log((-half, 0.21, 0.0), (half, 0.22, 0.0), 0.21, FRAME, sides=9, rings=4, wobble=0.012)
            self.collider("Seat", (-half, 0.0, -0.2), (half, 0.42, 0.2), block=0.12)
            self.end_piece()
        y = self.piece("Stool", *STOOL)["Yard"]
        y.log((0.0, -0.05, 0.0), (0.01, 0.42, 0.0), 0.18, FRAME, sides=9, rings=2, wobble=0.0)
        self.collider("Stool", (-0.17, 0.0, -0.17), (0.17, 0.42, 0.17), block=0.1)
        self.end_piece()

    def wheel(self, m, centre, axis, up, radius):
        """A cartwheel: `axis` along its hub, `up` a direction in its plane. Two slots only, FRAME and ROPE, so a mesh's materials don't change."""
        n = norm(axis)
        w = norm(cross(n, up))
        u = cross(w, n)
        at = lambda a, r, d=0.0: tuple(centre[i] + r * (u[i] * math.cos(a) + w[i] * math.sin(a)) + d * n[i] for i in range(3))
        m.log(at(0.0, 0.0, -0.11), at(0.0, 0.0, 0.11), 0.085, FRAME, sides=10, rings=2, wobble=0.0)     # the hub
        for k in range(16):                                                                             # the rim
            a, b = 2.0 * math.pi * k / 16, 2.0 * math.pi * (k + 1.12) / 16
            m.log(at(a, radius), at(b, radius), 0.042, FRAME, sides=6, rings=2, wobble=0.0)
        for k in range(8):                                                                              # the spokes
            a = 2.0 * math.pi * k / 8
            m.log(at(a, 0.06), at(a, radius), 0.026, FRAME, sides=5, rings=2, wobble=0.0)

    def firewood(self):
        """Split logs stacked behind the log seat, a cartwheel standing on them against two stakes: the one thing no other fire has."""
        rng = self.rng
        kept = rng.getstate()
        y = self.piece("Firewood", *FIREWOOD)["Yard"]
        length, x, top = 1.2, -0.6, 0.0
        while x < length * 0.5 - 0.06:
            r = rng.uniform(0.055, 0.075)
            hgt = 0.0
            for _ in range(4):
                rr = r * rng.uniform(0.9, 1.08)
                dz = rng.uniform(-0.01, 0.01)
                y.log((x + rr, hgt + rr, -0.17 + dz), (x + rr, hgt + rr, 0.05 + dz), rr, FRAME, sides=6, rings=2, wobble=0.0)
                hgt += rr * 1.75
            top = max(top, hgt)
            x += r * 2.0
        for sx in (-1, 1):
            y.log((sx * 0.3, -0.35, 0.075), (sx * 0.3, 1.3, 0.095), 0.025, FRAME, sides=6, rings=3, wobble=0.004)
            for k in range(2):
                y.box((sx * 0.3 - 0.05, 1.12 + k * 0.03, -0.04), (sx * 0.3 + 0.05, 1.142 + k * 0.03, 0.125), 0, ROPE)
        self.wheel(y, (0.02, top + 0.48, 0.02), (0.0, -0.05, 1.0), (0.0, 1.0, 0.0), 0.46)
        self.collider("Firewood", (-length * 0.5, 0.0, -0.18), (length * 0.5, top, 0.09), block=0.1)
        self.collider("Wheel", (-0.48, top, -0.06), (0.48, top + 0.96, 0.1))
        self.end_piece()
        rng.setstate(kept)

    def lantern_pole(self):
        y = self.piece("LanternPole", *LANTERN_POLE)["Yard"]
        Mesh(self.rng).log((0.0, -0.5, 0.0), (0.03, 3.1, 0.0), 0.06, FRAME, sides=8, rings=7, wobble=0.012)     # the old pole's share of the random stream
        y.log((0.02, 2.88, -0.08), (0.02, 2.94, 0.68), 0.032, FRAME, sides=6, rings=3, wobble=0.004)   # the arm
        y.log((0.02, 2.4, 0.05), (0.02, 2.9, 0.45), 0.025, FRAME, sides=5, rings=2, wobble=0.0)         # its brace
        for k in range(3):
            y.box((-0.07, 2.84 + k * 0.03, -0.07), (0.1, 2.862 + k * 0.03, 0.07), 0, ROPE)
        self._piece["lanterns"].append({"name": "Lantern", "position": [0.02, 2.87, 0.6], "out": [0.0, 0.0, 1.0]})
        self.collider("Pole", (-0.07, 0.0, -0.07), (0.07, WHEEL_POLE, 0.07), block=0.15)
        kept = self.rng.getstate()
        y.log((0.0, -0.5, 0.0), (0.03, WHEEL_POLE, 0.0), 0.07, FRAME, sides=8, rings=9, wobble=0.012)
        lean = math.radians(54.0)                                   # the wheel shows its face to the square, west of the pole
        face = (0.707 * math.sin(lean), math.cos(lean), 0.707 * math.sin(lean))
        self.wheel(y, (0.03, WHEEL_POLE - 0.02, 0.0), face, (0.707, 0.0, -0.707), 0.68)
        for k in range(3):
            y.box((-0.06, WHEEL_POLE - 0.27 + k * 0.03, -0.09), (0.12, WHEEL_POLE - 0.248 + k * 0.03, 0.09), 0, ROPE)
        self.rng.setstate(kept)
        self.end_piece()

    def wood(self):
        y, rng = self.piece("Woodpile", *WOODPILE)["Yard"], self.rng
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
        for i, z in enumerate((-0.12, 0.1)):   # loose boards over the stack
            y.box((-0.8, top + 0.01 + i * 0.012, z - 0.09), (0.84, top + 0.04 + i * 0.012, z + 0.09), 0, WOOD)
        self.collider("Woodpile", (-length * 0.5, 0.0, -0.24), (length * 0.5, top, 0.24), block=0.15)
        self.end_piece()
        y = self.piece("ChoppingBlock", *BLOCK)["Yard"]
        y.log((0.0, -0.05, 0.0), (0.0, 0.5, 0.0), 0.24, FRAME, sides=10, rings=2, wobble=0.0)
        for i in range(5):   # split billets lying round the block
            a = rng.uniform(0.0, math.pi)
            cx, cz = rng.uniform(-0.75, 0.75), -rng.uniform(0.38, 0.7)
            y.log((cx - 0.2 * math.cos(a), 0.05, cz - 0.2 * math.sin(a)), (cx + 0.2 * math.cos(a), 0.05, cz + 0.2 * math.sin(a)), 0.055, FRAME, sides=5, rings=2, wobble=0.0)
        self.collider("ChoppingBlock", (-0.22, 0.0, -0.22), (0.22, 0.5, 0.22), block=0.15)
        self.end_piece()

    def water(self):
        y = self.piece("Barrel_Shed", *BARREL_SHED)["Yard"]
        self.barrel(y, "Barrel", 0.0, 0.0, radius=0.31, height=0.86)
        y.log((0.6, 0.0, 0.3), (0.6, 0.27, 0.3), 0.14, FRAME, sides=10, rings=2, wobble=0.0)   # the bucket
        y.ring((0.6, 0.2, 0.3), 0.14, 0.01, TAR, segs=10, sides=4)
        self.end_piece()
        y = self.piece("Barrel_LongHut", *BARREL_LONG)["Yard"]
        self.barrel(y, "Barrel", 0.0, 0.0)
        self.end_piece()

    def gateway(self):
        y, rng = self.piece("Gateway", *GATEWAY)["Yard"], self.rng
        for i, z in enumerate(GATE_STUMPS):   # logs cut off near the ground where the wall was opened
            for k, dz in enumerate((0.0, 0.3 if z > 0 else -0.3)):
                if k == 1 and i == 0:
                    continue
                hgt = rng.uniform(0.14, 0.3)
                y.log((rng.uniform(-0.05, 0.05), -0.3, z + dz), (rng.uniform(-0.05, 0.05), hgt, z + dz), rng.uniform(0.13, 0.16), FRAME, sides=9, rings=2, wobble=0.0)
            lo, hi = (min(z, z + (0.3 if z > 0 else 0.0)) - 0.16, max(z, z + (0.3 if z > 0 else 0.0)) + 0.16)
            self.collider("Stump_%d" % i, (-0.18, 0.0, lo), (0.18, 0.3, hi), block=0.1)
        self.end_piece()

    def passage(self):
        """An old tarp on a pole between two posts, across the gap: cloth only, so it is walked through."""
        self.piece("Passage", *PASSAGE)
        y, cloth, rng = self.parts["Yard"], self.parts["Cloth"], self.rng
        hz = PASSAGE_HALF
        for i, z in enumerate((-hz, hz)):
            y.log((0.0, -0.3, z), (0.0, 2.3, z), 0.045, FRAME, sides=6, rings=4, wobble=0.008)
            self.collider("Post_%d" % i, (-0.05, 0.0, z - 0.05), (0.05, 2.3, z + 0.05))
        y.log((0.0, 2.2, -hz - 0.12), (0.0, 2.22, hz + 0.12), 0.03, FRAME, sides=6, rings=4, wobble=0.008)
        rows, cols = 9, 7
        grid = []
        for r in range(rows):
            t = r / (rows - 1)
            row = []
            for c in range(cols):
                z = -hz + 0.06 + (2.0 * hz - 0.12) * c / (cols - 1)
                foot = 0.14 + 0.07 * math.sin(c * 1.9) + (0.1 if c in (2, 5) else 0.0)
                row.append((-0.035 + 0.05 * math.sin(c * 1.3 + r * 0.7) * t + rng.uniform(-0.006, 0.006), 2.17 - t * (2.17 - foot), z))
            grid.append(row)
        cloth.sheet(grid, CLOTH)
        self.end_piece()

    def gaps(self):
        for name, x, z, length in GAPS:
            y = self.piece(name, x, z)["Yard"]
            h = length * 0.5
            for ry in (0.45, 1.4):
                y.box((-0.07, ry, -h), (-0.02, ry + 0.07, h), 2, FRAME)
            self.plank_wall(y, False, -h, h, 0.0, 1.95, ragged=0.12)
            self.collider(name, (-0.08, 0.0, -h), (0.05, 1.95, h), block=0.1)
            self.end_piece()

    # -- variations laid on kept huts (the hut's frame: +z its doorway, ridge along z) ------------
    def variants(self):
        cloth = self.piece("Hut15_Canvas", *HUT_CANVAS)["Cloth"]
        grid = []
        for r in range(6):   # from near the ridge down over the eave
            x = 0.45 + r * (HUT_REACH + 0.22 - 0.45) / 5
            over = max(0.0, x - HUT_REACH)
            row = []
            for c in range(5):
                z = 0.35 + c * (HUT_GABLE + 0.1 - 0.35) / 4
                drop = max(0.0, z - HUT_GABLE) * 2.2
                row.append((x - over * 0.4, hut_roof_top(min(x, HUT_REACH)) + 0.1 - over * 1.6 - drop + 0.02 * math.sin(r * 1.7 + c * 2.1), z))
            grid.append(row)
        cloth.sheet(grid, CLOTH)
        rope = self.parts["Yard"]
        for x, z in ((0.5, 0.4), (HUT_REACH + 0.1, 0.4)):   # tied down at two corners
            rope.log((x, hut_roof_top(min(x, HUT_REACH)) + 0.08 - (0.3 if x > HUT_REACH else 0.0), z), (x + 0.05, hut_roof_top(min(x, HUT_REACH)) - 0.1 - (0.5 if x > HUT_REACH else 0.0), z - 0.25),
                     0.008, ROPE, sides=4, rings=2, wobble=0.0)
        self.end_piece()

        bark = self.piece("Hut14_Bark", *HUT_BARK)["Bark"]
        peak = (0.0, hut_roof_top(0.0), 0.0)
        for side in (-1, 1):
            down, normal = (side * COS, -SIN, 0.0), (side * SIN, COS, 0.0)
            self.bark(bark, peak, down, normal, (0.0, 0.0, 1.0), HUT_REACH / COS + 0.03, HUT_GABLE * 2.0, 0.02)
        self.end_piece()

    def build(self):
        self.bunkhouse()
        self.twin_hut()
        self.long_hut()
        self.shed()
        self.fire()
        self.firewood()
        self.lantern_pole()
        self.wood()
        self.water()
        self.gateway()
        self.passage()
        self.gaps()
        self.variants()


def _site():
    """The east court with the insides of its three huts.
    For this script's own `main` only (the scripts that load this one take `Court`). interior_dressing.py names prefabs (`goods`) and real
    chests (`containers`); interior_surfaces.py gives the faces that look into a room the interior kit's slots. The outside, and everything
    the random stream builds, stays as it was."""
    models = os.path.dirname(os.path.dirname(_HERE))
    dr = runpy.run_path(os.path.join(models, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    fish = runpy.run_path(os.path.join(models, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")   # its frame turns by a yaw
    Room, first = dr["Room"], len(materials())
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=fish["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=dr["straw_slot"](first)))

    class CourtSite(dr["CourtRooms"], SiteDressing, Court):
        WORLD_FRAME, GROUND_Y = False, GROUND_WORLD_Y

        def __init__(self, *args):
            super().__init__(*args)
            self.start()

        def rooms(self, h):
            IN.piece(self._piece["meshes"], self.hut_rooms(h.ridge, h.hc, h.hr, (0.0, 0.0, 0.0), EAVE, TAN), cut=("Frame",), skip=("Porch", "Bark", "Cloth"))

        def inside_Bunkhouse(self):
            """Five sleep here: a bed each, one box between them, whatever hangs on the pegs."""
            hc, hr = BUNK_HALF
            wx, wz = hc - POST - BOARD, hr - POST - BOARD                 # the boards' inner faces
            self.drop(("Furniture", "Blankets", "Sacks"), ("Pallet_*", "CrateTable", "Box"))
            self._piece["goods"][:] = [g for g in self._piece["goods"] if g["kit"] == "Clutter_Straw"]
            for z, yaw in ((-2.27, 90.0), (-0.12, 270.0), (2.05, 90.0)):
                self.good("Bed_WorkerPallet", -wx + 0.56, 0.0, z, yaw)
            for z, yaw in ((-2.27, 90.0), (2.12, 270.0)):
                self.good("Bed_WorkerPallet", wx - 0.56, 0.0, z, yaw)
            self.chest("BunkhouseBox", "Container_WorkerBox_B", "Bunkhouse", -0.52, 0.0, -wz + 0.26, 0.0, (("Item_Bread", 1), ("Item_BoneDice", 1), ("Item_Gold", 3)), "Beginner", None)
            f = self.m("Furniture")
            self.packing(f, 0.16, 0.0, -wz + 0.27, 4.0, 0.5, 0.46, 0.46, name="CrateTable")
            self.goods((("Candle_Dish", 0.06, 0.46, -wz + 0.3, 0.0), ("Meal_Bowl", 0.25, 0.46, -wz + 0.3, 30.0), ("SM_Sack_01", 0.68, 0.0, -wz + 0.27, 20.0)))
            self.solid("Sack", (0.45, 0.0, -wz), (0.94, 0.5, -wz + 0.52))
            self.goods((("Cloak_Hung", -wx + 0.06, 1.64, 1.05, 90.0), ("SM_Rope_Bundle_01", -wx + 0.13, 1.18, 1.62, 90.0, 0.5, (90.0, 0.0))))
            self.pegs(wx, 1.7, -2.3, 270.0, cloak=0.3)
            at = self.shelf(wx, 2.1, 1.35, 1.1, 270.0)
            for kit, a, yaw in (("Meal_Mug", -0.4, 0.0), ("Meal_Bowl", 0.05, 0.0), ("Jug_01", 0.4, 60.0)):
                self.good(kit, at(a)[0], 1.35, at(a)[1], yaw, *((0.5,) if kit == "Jug_01" else ()))
            for z, rx, rz, n in ((-2.2, 0.5, 0.8, 34), (0.3, 0.45, 1.0, 34), (2.4, 0.5, 0.5, 20)):
                self.rushes(0.0, 0.006, z, rx, rz, n)
            self.mark(self.LANE, (1.72, 0.0), (-0.3, -0.1), 0.5, 0.012, (0.0, 1.5))
            self.mark(self.LANE, (0.05, 2.95), (0.0, -1.9), 0.55, 0.014, (0.0, 3.0))
            self.rooms(House("z", hc, hr))

        def inside_TwinHut(self):
            hc, hr = TWIN_HALF
            wx, wz = hr - POST - BOARD, hc - POST - BOARD
            self.drop(("Blankets", "Sacks"), ("Pallet_*",))
            self.keep_faces("Furniture", lambda pts: max(p[2] for p in pts) < -hc + 0.02)      # the bench by the door
            for name, s, side, kind, items in (("TwinWest", -1, 1, "Container_WorkerBox_A", (("Item_ClayPipe", 1), ("Item_Onion", 2), ("Item_Gold", 4))),
                                               ("TwinEast", 1, -1, "Container_WorkerBox_B", (("Item_WoodenBowl", 1), ("Item_SaltPork", 1), ("Item_Gold", 3)))):
                bed_x, bed_z = s * (wx - 1.06), side * (wz - 0.56)
                self.good("Bed_WorkerPallet", bed_x, 0.0, bed_z, 0.0 if s > 0 else 180.0)
                self.chest(name + "Box", kind, "East" + name, s * 0.34, 0.0, -side * 0.45, 90.0 if s > 0 else 270.0, items, "Beginner", None)
                x = s * 0.3
                self.side_stool("Stand_" + name, x, side * (wz - 0.24))
                self.goods((("Candle_Dish", x, 0.44, side * (wz - 0.24), 0.0), ("Meal_Mug", x + 0.09, 0.44, side * (wz - 0.34), 40.0)))
                self.pegs(s * wx, 1.7, -side * 0.55, 270.0 if s > 0 else 90.0, cloak=0.2 if s > 0 else None, rope=None if s > 0 else -0.2)
                self.rushes(bed_x, 0.006, side * 0.05, 0.8, 0.3, 26)
                door = s * 1.55
                self.mark(self.LANE, (door, -side * 1.0), (door, side * 0.2), 0.45, 0.012, (0.0, 1.5))
            self.goods((("Bucket_01", -wx + 0.24, 0.0, -wz + 0.24, 0.0), ("SM_WickedBasket_01a", wx - 0.3, 0.0, wz - 0.28, 50.0)))
            self.rooms(House("x", hc, hr))

        def inside_LongHut(self):
            hc, hr = LONG_HALF
            wx, wz = hc - POST - BOARD, hr - POST - BOARD
            self.drop(("Furniture", "Blankets", "Sacks"), ("Pallet", "Crate"))
            self.good("Bed_WorkerPallet", wx - 0.56, 0.0, wz - 1.06, 270.0)
            self.chest("LongHutBox", "Container_WorkerBox_A", "EastLongHut", -wx + 0.5, 0.0, wz - 0.29, 180.0, (("Item_TinMug", 1), ("Item_Apple", 2), ("Item_Gold", 5)), "Beginner", None)
            self.side_stool("Stand", wx - 0.24, wz - 2.36)
            self.good("Candle_Dish", wx - 0.24, 0.44, wz - 2.36, 0.0)
            self.standing(self.m("Furniture"), wx - 0.36, -wz + 0.34, 0.0, 0.28, 0.72, name="Cask")
            self.goods((("Meal_Jug", wx - 0.36, 0.69, -wz + 0.34, 200.0), ("SM_Sack_01", 0.3, 0.0, -wz + 0.28, 0.0)))
            self.pegs(0.0, 1.7, -wz, 0.0, cloak=-0.3)
            at = self.shelf(-wx, 0.75, 1.35, 1.2, 90.0)
            for kit, a, yaw in (("Meal_Plate", -0.4, 0.0), ("Meal_Bowl", 0.0, 0.0), ("Glass_Jar_01", 0.36, 0.0)):
                self.good(kit, at(a)[0], 1.35, at(a)[1], yaw)
            self.rushes(-0.1, 0.006, 0.5, 0.35, 0.7, 26)
            self.mark(self.LANE, (-1.0, -0.9), (0.5, -0.8), 0.5, 0.012, (0.0, 1.3))
            self.rooms(House("z", hc, hr))

        def inside_SleepingShed(self):
            """Its frame and its three beds are the accepted ones: only what the sleepers keep beside them."""
            hz = SHED_HALF[1]
            self.goods((("Bucket_01", 0.87, 0.0, -hz + 0.42, 0.0), ("Meal_Mug", -0.95, 0.0, -hz + 0.7, 20.0), ("Meal_Bowl", -0.78, 0.0, -hz + 0.62, 0.0), ("SM_Sack_01", -0.86, 0.0, -hz + 0.28, 90.0)))

    return CourtSite, dr["straw_material"]


def main():
    out = os.path.dirname(_HERE)
    CourtSite, straw = _site()
    court = CourtSite()
    court.build()

    name = "EastCourt"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in court.pieces.values():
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
    mats = materials() + CourtSite.materials(bpy) + [straw(bpy)]
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    hut = lambda v: {"position": [v[0], v[1]], "yaw": v[2]}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "groundWorldY": GROUND_WORLD_Y, "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(court.pieces.values()), "doors": court.doors,
             "huts": {"Hut15_Canvas": hut(HUT_CANVAS), "Hut14_Bark": hut(HUT_BARK)},
             "gateway": {"x": GATEWAY[0], "from": GATEWAY[1] + GATE_STUMPS[0] + 0.2, "to": GATEWAY[1] + GATE_STUMPS[1] - 0.2},
             "passage": {"x": PASSAGE[0], "from": PASSAGE[1] - PASSAGE_HALF + 0.05, "to": PASSAGE[1] + PASSAGE_HALF - 0.05},
             "containers": court.containers}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"triangles": triangles, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("east court:", result)
