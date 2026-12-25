"""Area 1 tithe barn: the Company's grain store south of the fort hill (doors that shut by the clock, a grain side, a mow of sheaves under
a loft, a hatch barred from inside), with what stands round it and the field tally post on the farm track.

Run in Blender (5.x):  blender -b -P build_tithe_barn.py [-- <another output folder>]

Reads   farm_ground.json (Tools/World/Capture Farm Ground).
Writes  ../TitheBarn.fbx, ../TitheBarn.json, TitheBarn.blend. This script is the source of every size (FARM_CONCEPTS.md -> Build brief).
"""
import math
import os
import runpy

_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "farm_lib.py"), run_name="farm_lib")
globals().update({k: v for k, v in _LIB.items() if not k.startswith("__")})

# --- Build brief (world x, z; y above the piece's origin) -----------------------------------------
BARN = (1.0, -84.0, 0.68)             # x, z, floor
HALF = (8.0, 4.0)
WALL, PEAK, TAN = 4.5, 7.75, 0.8
PLINTH = 0.5
CART_DOOR = (-2.0, 2.0, 3.6)          # x, x, head: in the south wall
LEAF = 2.1                            # each leaf; it lies flat against the wall when open
OPEN_HOURS = (6.0, 20.0)
HATCH = (-3.5, -2.4, 2.12)            # x, x, head: in the north wall
LOFT = (2.5, 2.6)                     # its west edge, its deck
LADDER_Z = -0.4
POSTS_SOUTH = (-7.88, -5.1, -2.22, 2.22, 5.1, 7.88)
POSTS_NORTH = (-7.88, -5.6, -3.72, -2.18, 0.2, 2.6, 5.1, 7.88)
TIES = (-5.1, -2.22, 2.22, 5.1)
PROPS_SOUTH, PROPS_NORTH = (-7.6, -5.0, 5.0, 7.6), (-6.5, -0.5, 2.5, 6.5)
TALLY = (-14.0, -82.0)
CART = (7.0, -91.75)                 # backed up to the threshing floor

RESTRICTED = "RA_TitheBarn"


class Barn(Farm):
    SEED = 61

    def build(self):
        self.plot("tithe-barn", 1.0, -84.0)
        self.plot("farm-tally", -14.0, -82.0)
        self.barn()
        self.outside()
        self.tally()

    def ladder(self, part, name, x, z, height, top_over, yaw):
        """Climbed along +x (yaw 90): rungs along z, the stringers carried up over the deck."""
        m, rng, half = self.m(part), self.rng, 0.23
        for s in (-1, 1):
            m.log((x, 0.0, z + s * half), (x, height + top_over, z + s * half), 0.036, FRAME, sides=7, rings=4, wobble=0.004)
        y = 0.3
        while y < height + 0.05:
            m.log((x, y, z - half - 0.05), (x, y + rng.uniform(-0.004, 0.004), z + half + 0.05), 0.02, WOOD, sides=6, rings=2, wobble=0.0)
            y += 0.29
        self._p["ladders"].append({"name": name, "mesh": part, "position": [x, 0.0, z], "yaw": yaw, "height": height, "half": half})

    def barn(self):
        rng = self.rng
        self.piece("TitheBarn", BARN[0], BARN[1], 0.0, BARN[2])
        walls, frame, stone, iron, furn, props = (self.m(n) for n in ("Walls", "Frame", "Stone", "Iron", "Furniture", "Props"))
        hx, hz = HALF
        T, line, foot, e = WALL, hz - 0.05, -0.45, 0.1
        d0, d1, head = CART_DOOR
        h0, h1, hatch_head = HATCH
        under = lambda z: PEAK - abs(z) * TAN - 0.03
        # the rubble foot, knee high, broken at the two doorways
        for a, b in ((-hx - e, d0 - 0.1), (d1 + 0.1, hx + e)):
            self.footing((a, -hz - e), (b, -hz - e), (0.0, -1.0), foot, PLINTH)
        for a, b in ((-hx - e, h0 - 0.06), (h1 + 0.06, hx + e)):
            self.footing((a, hz + e), (b, hz + e), (0.0, 1.0), foot, PLINTH)
        for a, b, z, out in ((d0 - 0.1, d1 + 0.1, -hz - e, -1.0), (h0 - 0.06, h1 + 0.06, hz + e, 1.0)):
            self.footing((a, z), (b, z), (0.0, out), foot, -0.03)                          # worn sills, level with the floor
        for s in (-1, 1):
            self.footing((s * (hx + e), -hz - e), (s * (hx + e), hz + e), (float(s), 0.0), foot, PLINTH)
        # frame
        self.timbers(hx, hz, T, POSTS_NORTH, POSTS_SOUTH, TIES, foot=-0.02)
        for x in TIES:                                                                     # a king post and two braces on every tie
            frame.box((x - 0.09, T - 0.04, -0.09), (x + 0.09, PEAK - 0.2, 0.09), 1, FRAME)
            for s in (-1, 1):
                frame.beam((x, T + 0.1, s * 0.1), (x, under(1.75) - 0.12, s * 1.75), 0.12, 0.13, FRAME, up=(1.0, 0.0, 0.0))
                self.knees(frame, x, s * (hz - 0.12), T - 0.2, ((0, -s),), reach=0.85, size=0.13)
        for s in (-1, 1):                                                                  # purlins
            frame.box((-hx, under(2.1) - 0.24, s * 2.1 - 0.08), (hx, under(2.1) - 0.1, s * 2.1 + 0.08), 0, FRAME)
        # upright boards over the foot, an owl hole in each gable
        cart, hatch, owl = (d0, d1, -1.0, head), (h0, h1, -1.0, hatch_head), (-0.24, 0.24, 6.05, 6.5)
        kw = {"thick": 0.04}
        self.planks(walls, True, -line, -hx + 0.02, hx - 0.02, PLINTH - 0.03, T + 0.05, (cart,), mat=lambda a, y: PALE if -6.5 < a < -6.2 or 5.9 < a < 6.1 else WOOD, **kw)
        self.planks(walls, True, line, -hx + 0.02, hx - 0.02, PLINTH - 0.03, T + 0.05, (hatch,), **kw)
        for s in (-1, 1):
            self.planks(walls, False, s * (hx - 0.05), -hz + 0.05, hz - 0.05, PLINTH - 0.03, under, (owl,), **kw)
            frame.box((s * (hx - 0.12) - 0.1, T - 0.2, -hz + 0.1), (s * (hx - 0.12) + 0.1, T, hz - 0.1), 2, FRAME)
            self.trim(False, s * (hx - 0.05), *owl, thick=0.12, w=0.06)
        for y in (1.7, 3.05):                                                              # rails the boards are pegged to, on the inside
            for a, b in ((-hx + 0.1, d0 - 0.1), (d1 + 0.1, hx - 0.1)):
                frame.box((a, y, -line + 0.02), (b, y + 0.13, -line + 0.1), 0, FRAME)
            for a, b in ((-hx + 0.1, h0 - 0.1), (h1 + 0.1, hx - 0.1)):
                frame.box((a, y, line - 0.1), (b, y + 0.13, line - 0.02), 0, FRAME)
            for s in (-1, 1):
                frame.box((s * (hx - 0.19), y, -hz + 0.1), (s * (hx - 0.07), y + 0.13, hz - 0.1), 2, FRAME)
        self.trim(True, -line, d0, d1, -0.02, head, w=0.13, sill=False)
        self.trim(True, line, h0, h1, -0.02, hatch_head, sill=False)
        # raking props against the thrust of the roof
        for z, places in ((-1, PROPS_SOUTH), (1, PROPS_NORTH)):
            for x in places:
                g = self.gl(x, z * (hz + 1.0))
                stone.stone((x, g + 0.03, z * (hz + 1.02)), (0.42, 0.22, 0.42), yaw=rng.uniform(-0.3, 0.3))
                frame.beam((x, g + 0.06, z * (hz + 1.0)), (x, 3.55, z * (hz + 0.06)), 0.2, 0.2, FRAME, up=(0.0, 0.4, -z))
                self.turned("Prop_%s%d" % ("S" if z < 0 else "N", places.index(x)), (x, 1.4, z * (hz + 0.62)), (0.24, 2.9, 0.3), (-z * 15.5, 0.0, 0.0))
                self._p["notWalkable"].append(self._box("Prop_%s%d" % ("S" if z < 0 else "N", places.index(x)), (x, 1.0, z * (hz + 0.6)), (0.34, 2.4, 1.1), (0.0, 0.0, 0.0)))
        w = 0.09
        self.wall_box("Wall_South", True, -line, w, -hx, hx, -0.4, T + 0.1, ((d0, d1, -0.4, head),))
        self.wall_box("Wall_North", True, line, w, -hx, hx, -0.4, T + 0.1, ((h0, h1, -0.4, hatch_head),))
        for tag, s in (("W", -1), ("E", 1)):
            self.wall_box("Wall_" + tag, False, s * (hx - 0.06), w, -hz, hz, -0.4, T)
            self.gable_box("Gable" + tag, s * (hx - 0.06), 0.08, 0.0, hz, T, under)
        for s in (-1, 1):                                                                  # the foot stands out of the boards on both faces
            for a, b in (((-hx, d0 - 0.1), (d1 + 0.1, hx)) if s < 0 else ((-hx, h0 - 0.06), (h1 + 0.06, hx))):
                self.solid("Foot_%d_%d" % (s + 1, int(a * 10)), (a, foot, s * (hz + e)), (b, PLINTH, s * (hz - 0.24)))
            self.solid("FootEnd_%d" % (s + 1), (s * (hx + e), foot, -hz), (s * (hx - 0.24), PLINTH, hz))
        self.roof("Roof", hx, PEAK, TAN, hz + 0.6, 0.5, 15, pale=((2, 1.0, 2, 1.5), (5, -5.4, 1, 1.1), (8, 4.6, 1, 0.8)), south=hz + 0.5)
        # floor: trodden earth where the carts come in, boards under the grain and the straw
        earth = self.m("Floor")
        self.flat(earth, -2.3, 2.3, -hz - 0.05, hz - 0.1, -0.005, EARTH, 2.6, 0.012)
        self.floorboards(-hx + 0.1, -2.3, -hz + 0.1, hz - 0.1, 0.0, along_x=True)
        self.floorboards(2.3, hx - 0.1, -hz + 0.1, hz - 0.1, 0.0, along_x=True)
        for s in (-1, 1):
            frame.box((s * 2.3 - 0.07, -0.12, -hz + 0.12), (s * 2.3 + 0.07, 0.012, hz - 0.12), 2, FRAME)
        self.walk("Floor_Walk", (0.0, -0.1, -0.02), (hx * 2.0, 0.2, hz * 2.0 + 0.16))
        self.doors_()
        self.grain_side()
        self.mow()
        self.anchor("doorCart", d0, d1, 0.0, head, -hz - e, -hz + 0.1)
        self.anchor("doorHatch", h0, h1, 0.0, hatch_head, hz - 0.1, hz + e)
        self.anchor("hingeHatch", h0 + 0.02, 0.02, hz + 0.02, 0.0)
        self.anchor("latchHatch", (h0 + h1) * 0.5, 1.08, hz - 0.16, 180.0)
        self.anchor("roomBarn", -hx + 0.12, hx - 0.12, 0.0, T, -hz + 0.12, hz - 0.12)
        self.anchor("cartBay", 0.0, 0.0, -1.0, 0.0)
        self.anchor("loft", 5.6, LOFT[1], -2.6, 0.0)
        self.anchor("guard", 0.0, 0.0, -5.6, 180.0)
        self.end()
        self.area(RESTRICTED, "Inside", "TitheBarn", (-hx + 0.25, hx - 0.25, -0.3, 7.0, -hz + 0.25, hz - 0.25))

    def doors_(self):
        """The two leaves, modelled shut, each turned about its hinge by ClockDoors; and the bar that crosses them at night."""
        hz, rng, z = HALF[1], self.rng, -HALF[1] - 0.24
        head = CART_DOOR[2] + 0.02
        leaves = []
        for part, s, yaw in (("LeafW", -1, 178.5), ("LeafE", 1, -178.5)):
            m = self.m(part)
            for x0, x1 in m.rows(0.02, LEAF - 0.012, 0.17):
                m.box((s * (LEAF - x0 - 0.003), 0.03 + rng.uniform(0.0, 0.02), z), (s * (LEAF - x1 + 0.003), head + rng.uniform(-0.015, 0.0), z + 0.045), 1, WOOD)
            lo, hi = sorted((s * 0.05, s * (LEAF - 0.14)))
            for y in (0.4, 1.75, 3.1):
                m.box((lo, y - 0.08, z + 0.045), (hi, y + 0.08, z + 0.09), 0, FRAME)
                m.box((s * (LEAF + 0.04), y - 0.03, z - 0.008), (s * 0.9, y + 0.03, z), 0, IRON, mode="iron")
            for y in (0.48, 1.83):                                                         # braces up from the hinge
                m.beam((s * (LEAF - 0.2), y, z + 0.067), (s * 0.12, y + 1.19, z + 0.067), 0.04, 0.13, FRAME, up=(0.0, 1.0, 0.0))
            leaves.append({"mesh": part, "hinge": [s * LEAF, 0.0, z], "openYaw": yaw,
                           "centre": [s * LEAF * 0.5, head * 0.5, z + 0.04], "size": [LEAF, head, 0.1]})
        iron = self.m("Iron")
        for s in (-1, 1):                                                                  # hooks on the jambs for the bar
            iron.box((s * 2.36 - 0.025, 1.17, z - 0.14), (s * 2.36 + 0.025, 1.21, z + 0.12), 2, IRON, mode="iron")
            iron.box((s * 2.36 - 0.025, 1.17, z - 0.14), (s * 2.36 + 0.025, 1.36, z - 0.115), 1, IRON, mode="iron")
        shut = self.m("BarShut")
        shut.box((-2.55, 1.21, z - 0.112), (2.55, 1.36, z - 0.012), 0, FRAME)
        shut.box((-0.09, 1.16, z - 0.135), (0.09, 1.41, z - 0.112), 0, IRON, mode="iron")   # the lock plate, and the lock that is never forced
        shut.box((-0.055, 1.02, z - 0.165), (0.055, 1.17, z - 0.115), 0, IRON, mode="iron")
        rest = self.m("BarOpen")                                                            # by day it leans on the wall past the west leaf
        rest.beam((-6.9, 0.0 + self.gl(-6.9, -4.75), -4.75), (-6.0, 4.35, -4.22), 0.1, 0.15, FRAME, up=(0.0, 0.0, 1.0))
        self._open_doors = leaves
        self.doors.append({"name": "CartDoors", "piece": "TitheBarn", "leaves": leaves, "openHour": OPEN_HOURS[0], "shutHour": OPEN_HOURS[1], "swingSeconds": 3.5,
                           "shownShut": ["BarShut"], "shownOpen": ["BarOpen"],
                           "clear": {"centre": [0.0, 1.0, -4.2], "size": [4.2, 1.8, 0.9]},
                           "obstacle": {"centre": [0.0, 1.2, -4.15], "size": [4.4, 2.6, 0.5]}})

    def grain_side(self):
        """West: bins along the end and the back wall, sacks, and the table where the reeve counts them."""
        hx, hz = HALF
        rng = self.rng
        self.bin("Bin_0", -7.7, -6.25, -1.15, 0.55, 1.05, 0.86)
        self.bin("Bin_1", -7.7, -6.25, 0.62, 2.3, 1.05, 0.72)
        self.bin("Bin_2", -7.7, -5.75, 2.4, 3.75, 1.05, 0.9)
        self.bin("Bin_3", -5.68, -3.95, 2.4, 3.75, 1.05, 0.34)
        props, furn, iron = self.m("Props"), self.m("Furniture"), self.m("Iron")
        cloth = self.m("Sacks")
        for i, (x, z, yaw) in enumerate(((-7.35, -3.4, 10.0), (-6.9, -3.45, 70.0), (-7.4, -2.92, 100.0), (-6.92, -2.9, 30.0), (-7.38, -2.4, 0.0))):
            self.sack(cloth, x, 0.0, z, yaw)
        for x, y, z, yaw in ((-7.2, 0.62, -3.25, 80.0), (-7.1, 0.62, -2.7, 95.0)):
            self.sack(cloth, x, y, z, yaw, flat=True)
        self.solid("SacksCorner", (-7.75, 0.0, -3.72), (-6.65, 0.85, -2.15), block=0.05)
        for i, (x, z, yaw) in enumerate(((-3.0, -3.4, 20.0), (-3.48, -3.42, 60.0))):
            self.sack(cloth, x, 0.0, z, yaw)
        self.solid("SacksDoor", (-3.72, 0.0, -3.66), (-2.76, 0.6, -3.16), block=0.05)
        # the counting table: tally sticks, a strike measure, a scoop
        f = Frame((-5.1, 0.0, -2.95))
        self.bench(furn, f, 0.85, 0.38, 0.8)
        self.solid("Table", (-5.97, 0.0, -3.35), (-4.23, 0.8, -2.55), block=0.05)
        furn.log((-4.72, 0.8, -3.0), (-4.72, 1.02, -3.0), 0.17, FRAME, sides=10, rings=2, wobble=0.0)
        self.m("Grain").log((-4.72, 1.0, -3.0), (-4.72, 1.024, -3.0), 0.15, GRAIN, sides=10, rings=2, wobble=0.0)
        for i in range(9):
            x = -5.75 + i * 0.055
            furn.box((x, 0.8, -3.02 + rng.uniform(-0.02, 0.02)), (x + 0.022, 0.815, -2.78 + rng.uniform(-0.03, 0.03)), 2, TIP if i % 3 else PALE)
        furn.box((-5.4, 0.8, -3.2), (-5.14, 0.84, -3.06), 0, TIP)
        furn.log((-5.14, 0.82, -3.13), (-4.98, 0.83, -3.13), 0.014, WOOD, sides=5, rings=2, wobble=0.0)
        # the wooden shovel, a broom and a fork against the partition post
        props.beam((-4.05, 0.02, -3.45), (-4.1, 1.35, -3.78), 0.035, 0.035, WOOD)
        props.box((-4.17, 0.0, -3.5), (-3.93, 0.34, -3.46), 1, TIP)
        self.blades(-5.0, 0.0, 0.2, 2.2, 1.7, 90)
        self.heap(self.m("Grain"), -5.95, 1.55, 0.42, 0.6, 0.09, GRAIN, level=0.004, rings=3, sides=10)
        for r in range(6):                                                                 # six rows of notches cut in the post by the table
            iron.box((-5.16 + 0.02 * (r % 2), 1.35 + r * 0.055, -3.77), (-5.04, 1.362 + r * 0.055, -3.765), 0, IRON, mode="iron")

    def mow(self):
        """East: sheaves laid butts out as high as the loft, the loft's deck over them with the rest and loose hay."""
        hx, hz = HALF
        rng = self.rng
        x0, deck = LOFT
        frame, props, sheaves = self.m("Frame"), self.m("Props"), self.m("Sheaves")
        for z in (-hz + 0.35, -1.35, 1.35, hz - 0.35):                                     # posts and beams of the loft
            if abs(z) < 2.0:
                frame.box((x0 + 0.02, -0.02, z - 0.09), (x0 + 0.2, deck - 0.26, z + 0.09), 1, FRAME)
                self.solid("LoftPost_%d" % int(z * 10), (x0 + 0.02, 0.0, z - 0.09), (x0 + 0.2, deck - 0.2, z + 0.09), block=0.05)
            frame.box((x0, deck - 0.2, z - 0.07), (hx - 0.12, deck - 0.05, z + 0.07), 0, FRAME)
        frame.box((x0, deck - 0.3, -hz + 0.1), (x0 + 0.2, deck - 0.05, hz - 0.1), 2, FRAME)
        self.floorboards(x0 - 0.02, hx - 0.12, -hz + 0.12, hz - 0.12, deck, part="Deck", along_x=False, under=True)
        self.walk("Loft_Walk", ((x0 + hx) * 0.5, deck - 0.1, 0.0), (hx - x0, 0.2, hz * 2.0 - 0.2))
        for a, b in ((-hz + 0.2, LADDER_Z - 0.42), (LADDER_Z + 0.42, hz - 0.2)):           # the rail, open at the ladder
            for z in (a, b):
                frame.box((x0 + 0.0, deck, z - 0.05), (x0 + 0.1, deck + 1.0, z + 0.05), 1, FRAME)
            for y in (0.5, 0.95):
                frame.box((x0 + 0.02, deck + y - 0.05, a), (x0 + 0.08, deck + y + 0.05, b), 2, WOOD)
            self.solid("LoftRail_%d" % int(a * 10), (x0, deck, a - 0.05), (x0 + 0.1, deck + 1.02, b + 0.05))
        self.ladder("Ladder", "LoftLadder", x0 - 0.1, LADDER_Z, deck, 0.95, 90.0)
        # the mow below: its face a step back up, so the front reads as laid by hand
        y, layer = 0.0, 0
        while y < deck - 0.62:
            face = 4.5 + layer * 0.13
            z = -hz + 0.42 + (layer % 2) * 0.17
            while z < hz - 0.3:
                g = Frame((face + rng.uniform(-0.09, 0.05), y + 0.185, z), rng.uniform(-6.0, 6.0), 0.0, -90.0 + rng.uniform(-3.0, 3.0))
                self.sheaf(sheaves, g, 1.0, 0.19, sides=6)
                z += 0.36
            y += 0.3
            layer += 1
        self.flat(sheaves, 4.9 + 0.13 * layer, hx - 0.15, -hz + 0.15, hz - 0.15, y - 0.02, SHEAF, 1.0, 0.05, 0.7)
        self.solid("Mow", (4.55, 0.0, -hz + 0.12), (hx - 0.1, y, hz - 0.12), block=0.1)
        # on the loft: two courses at the back, a loose heap by the gable where someone could lie unseen
        for layer in range(3):
            z = 0.75 + (layer % 2) * 0.17
            while z < hz - 0.3:
                g = Frame((5.6 + layer * 0.12 + rng.uniform(-0.06, 0.06), deck + 0.185 + layer * 0.3, z), rng.uniform(-6.0, 6.0), 0.0, -90.0)
                self.sheaf(sheaves, g, 1.0, 0.19, sides=6)
                z += 0.36
        self.flat(sheaves, 6.2, hx - 0.15, 0.6, hz - 0.15, deck + 0.94, SHEAF, 1.0, 0.05, 0.7)
        self.solid("LoftStack", (5.65, deck, 0.6), (hx - 0.1, deck + 0.95, hz - 0.12), block=0.05)
        self.heap(self.m("Hay"), 6.55, -2.35, 1.15, 1.25, 0.62, HAY, level=deck, rings=5, sides=14)
        self.solid("LoftHay", (6.0, deck, -3.1), (7.7, deck + 0.4, -1.5), block=0.05)
        self.fork(props, (3.4, 0.0, -3.5), (3.2, 1.75, -3.8))
        self.fork(props, (3.05, 0.0, 3.5), (3.2, 1.7, 3.78), 3)
        for i, z in enumerate((0.95, 1.42, 1.93, 2.42, 2.95)):                              # the last load, stood on end along the loft's edge
            self.sheaf(sheaves, Frame((5.2 + rng.uniform(-0.12, 0.08), deck, z), rng.uniform(0.0, 90.0), rng.uniform(-5.0, 5.0), rng.uniform(-3.0, 5.0)), 1.05, 0.19, ears=WHEAT)
        self.solid("LoftSheaves", (4.95, deck, 0.7), (5.6, deck + 0.95, 3.2), block=0.05)
        self.heap(self.m("Straw"), 3.35, 2.75, 1.0, 0.8, 0.27, SHEAF, level=0.0, rings=4, sides=12)
        self.blades(3.3, 0.0, 0.0, 1.0, 3.3, 130)
        self.blades(0.0, 0.0, -0.4, 1.9, 3.2, 90)
        self.blades(4.2, deck, -0.6, 1.4, 2.6, 60)

    def outside(self):
        rng = self.rng
        self.piece("SheafCart", CART[0], CART[1], -90.0)                                   # its pole to the west: it came in from the wheat
        m, g = self.m("Props"), self.gl(0.0, 0.0)
        r = 0.62
        tip = self.gl(0.0, 3.7)
        pitch = math.degrees(math.asin(max(-0.4, min(0.4, (tip + 0.06 - (g + r - 0.04)) / 3.7))))
        f = Frame((0.0, g + r, 0.0), pitch=pitch)
        self.harvest_cart(m, f, 26, self.m("Sheaves"), r)
        self.solid("Cart", (-1.05, g, -1.6), (1.05, g + 1.7, 1.6), block=0.15)
        self.solid("Pole", (-0.1, g, 1.6), (0.1, g + 0.5, 3.75), block=0.2)
        self.blades(0.0, 0.03 + g, -1.8, 1.7, 1.2, 70)
        self.end()

        self.piece("DoorSacks", -4.05, -89.2)
        m = self.m("Sacks")
        for x, z, yaw in ((0.0, 0.0, 12.0), (-0.52, 0.08, 40.0), (0.46, 0.14, 95.0)):
            self.sack(m, x, self.gl(x, z) - 0.02, z, yaw)
        self.solid("Sacks", (-0.78, 0.0, -0.2), (0.72, 0.62, 0.34), block=0.05)
        self.end()

        self.piece("RainCask", -7.75, -88.75)
        m = self.m("Props")
        self.barrel(m, 0.0, 0.0, radius=0.36, height=1.0, name="Cask")
        y = self.gl(0.0, 0.0) + 0.88
        m.log((0.0, y, 0.0), (0.0, y + 0.012, 0.0), 0.31, TAR, sides=10, rings=2, wobble=0.0)
        self.end()

        self.piece("BackLogs", 5.3, -79.55)                                                # spare prop timbers in the strip behind
        m = self.m("Logs")
        for i, (y, z) in enumerate(((0.13, -0.22), (0.13, 0.08), (0.34, -0.08))):
            a, b = -1.5 + rng.uniform(-0.15, 0.15), 1.5 + rng.uniform(-0.2, 0.2)
            m.log((a, self.gl(a, z) + y, z), (b, self.gl(b, z) + y, z), 0.13, LOG, sides=8, rings=4, wobble=0.012)
            m.mats[-1] = m.mats[-2] = TIP
        self.solid("Logs", (-1.6, -0.1, -0.36), (1.6, 0.46, 0.22), block=0.05)
        self.end()

    def tally(self):
        """The post where the field gangs are counted out and in. Its board is blank: nobody writes the count down for them to see."""
        rng = self.rng
        self.piece("FieldTally", TALLY[0], TALLY[1], 90.0)                                 # its board faces the track, to the east
        frame, iron, props, roof = self.m("Frame"), self.m("Iron"), self.m("Props"), self.m("Roof")
        for x in (-0.62, 0.62):
            g = self.gl(x, 0.0)
            frame.box((x - 0.075, g - 0.4, -0.075), (x + 0.075, 2.35, 0.075), 1, FRAME)
        for y0, y1 in ((0.95, 1.2), (1.2, 1.46), (1.46, 1.7), (1.7, 1.92)):
            frame.box((-0.74 + rng.uniform(-0.02, 0.02), y0 + 0.003, 0.075), (0.74 + rng.uniform(-0.02, 0.02), y1 - 0.003, 0.105), 0, WOOD)
        frame.box((-0.8, 2.28, -0.06), (0.8, 2.4, 0.06), 0, FRAME)
        self.slope("x", 0.0, 2.66, 0.62, 1, -0.95, 0.95, 0.52, rafters=(-0.7, 0.7))
        self.slope("x", 0.0, 2.66, 0.62, -1, -0.95, 0.95, 0.42, rafters=(-0.7, 0.7))
        self.cap("x", 0.0, 2.66, 0.62, -0.95, 0.95)
        self.solid("Board", (-0.76, 0.0, -0.09), (0.76, 2.4, 0.12), block=0.05)
        self.solid("BoardRoof", (-0.95, 2.4, -0.42), (0.95, 2.72, 0.52))
        self.bracket("TallyLantern", 0.62, 2.12, 0.07, 0.0, 1.0)
        self.anchor("tally", 0.0, 0.0, 1.3, 180.0)
        self.end()

        self.piece("ScytheRack", TALLY[0] - 0.1, TALLY[1] - 2.0, 90.0)
        frame, iron, props = self.m("Frame"), self.m("Iron"), self.m("Props")
        for x in (-0.95, 0.95):
            g = self.gl(x, 0.0)
            self.pole(frame, (x, g - 0.3, 0.0), (x, g + 1.55, 0.0), 0.05)
        for y in (0.55, 1.4):
            self.pole(frame, (-1.12, y, 0.02), (1.12, y + 0.02, 0.02), 0.035)
        for i in range(4):
            x = -0.72 + i * 0.42
            if i == 2:
                continue                                                                    # one is out in the wheat
            self.scythe(props, iron, Frame((x, self.gl(x, 0.3) + 0.02, 0.3), 0.0, -9.0, rng.uniform(-3.0, 3.0)))
        self.fork(props, (0.72, self.gl(0.7, 0.34), 0.34), (0.78, 1.72, 0.08), 3)
        self.solid("Rack", (-1.05, 0.0, -0.08), (1.05, 1.5, 0.4), block=0.05)
        self.end()

        self.piece("WaterBarrel", TALLY[0] + 0.05, TALLY[1] + 1.65)
        m = self.m("Props")
        self.barrel(m, 0.0, 0.0, radius=0.33, height=0.92, name="Barrel")
        y = self.gl(0.0, 0.0) + 0.8
        m.log((0.0, y, 0.0), (0.0, y + 0.012, 0.0), 0.28, TAR, sides=10, rings=2, wobble=0.0)
        self.end()


if __name__ == "__main__":
    run(Barn, "TitheBarn", __file__)
