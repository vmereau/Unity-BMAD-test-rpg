"""Area 1 farm, the working yard: the threshing floor under its thatch, the ox mill, the well, the byre, the paddock behind it, the hay
yard and the dung heap. The field gang's own sheds: bark poles, wattle and old thatch, against the Company's boards and shingles.

Run in Blender (5.x):  blender -b -P build_farm_yard.py [-- <another output folder>]

Reads   farm_ground.json (Tools/World/Capture Farm Ground).
Writes  ../FarmYard.fbx, ../FarmYard.json, FarmYard.blend. This script is the source of every size (FARM_YARD_CONCEPTS.md -> Build brief).
The oxen and the cows are not here: they stay graybox boxes (Area1Farm) until the animals are designed.
"""
import math
import os
import runpy

_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "farm_lib.py"), run_name="farm_lib")
globals().update({k: v for k, v in _LIB.items() if not k.startswith("__")})

# --- Build brief (world x, z; y above the piece's origin) -----------------------------------------
THRESH = (13.0, -93.0)
THRESH_HALF = (4.0, 3.0)
THRESH_TOP = 0.17                     # the beaten floor above the ground: one easy step
THRESH_POSTS = ((-3.75, -2.75), (0.0, -2.75), (3.75, -2.75), (-3.75, 2.75), (0.0, 2.75), (3.75, 2.75))
THRESH_EAVE, THRESH_TAN = 2.62, 0.78  # the thatch's underside over the posts
MILL = (-16.0, -95.0)
MILL_RADIUS, MILL_POSTS = 4.75, 8
MILL_EAVE, MILL_PEAK, MILL_ROOF = 2.62, 5.75, 5.45   # at the roof's edge, at the middle, its radius
SWEEP, SWEEP_Y = 3.6, 1.2
WELL_AT = (-1.0, -95.0)
BYRE = (-2.0, -104.0)
BYRE_HALF = (7.0, 3.0)
BYRE_BACK, BYRE_FRONT = 3.35, 2.5     # the thatch's underside at the back wall and at the front posts
STALLS = 4
PADDOCK = (-2.0, -114.0)
PADDOCK_HALF = (9.0, 4.0)
HAY_AT = (10.0, -106.0)
RICKS = ((6.9, -103.5, 1.25, 2.7), (10.1, -103.35, 1.4, 3.1), (13.2, -103.6, 1.2, 2.3))   # x, z, radius, height
DUNG_AT = (-13.0, -106.0)


class Yard(Farm):
    SEED = 67

    def build(self):
        for feature, (x, z) in (("threshing-floor", THRESH), ("ox-mill", MILL), ("farm-well", WELL_AT), ("ox-byre", BYRE), ("ox-paddock", PADDOCK), ("hay-yard", HAY_AT), ("dung-heap", DUNG_AT)):
            self.plot(feature, x, z)
        self.threshing()
        self.mill()
        self.well()
        self.byre()
        self.paddock()
        self.hay_yard()
        self.dung()

    def bark_post(self, m, x, z, top, r=0.1, name=None, foot=None):
        """A forked pole set in the ground."""
        rng = self.rng
        self.pole(m, (x, (self.gl(x, z) if foot is None else foot) - 0.4, z), (x + rng.uniform(-0.03, 0.03), top, z + rng.uniform(-0.03, 0.03)), r, rings=5)
        if name:
            self.solid(name, (x - r, -0.3, z - r), (x + r, top, z + r), block=0.05)

    def threshing(self):
        rng = self.rng
        hx, hz = THRESH_HALF
        self.piece("ThreshingShed", *THRESH)
        frame, floor, props, top = self.m("Frame"), self.m("Floor"), self.m("Props"), THRESH_TOP
        self.flat(floor, -hx + 0.05, hx - 0.05, -hz + 0.05, hz - 0.05, top, EARTH, 2.4, 0.008)
        for s in (-1, 1):                                                                 # the kerb of split logs that holds the clay
            frame.box((-hx - 0.02, -0.2, s * (hz - 0.02) - 0.08), (hx + 0.02, top + 0.012, s * (hz - 0.02) + 0.08), 0, FRAME)
            frame.box((s * (hx - 0.02) - 0.08, -0.2, -hz + 0.06), (s * (hx - 0.02) + 0.08, top + 0.01, hz - 0.06), 2, FRAME)
        self.walk("Floor_Walk", (0.0, top - 0.15, 0.0), (hx * 2.0 + 0.1, 0.3, hz * 2.0 + 0.1))
        z = 2.75
        peak = THRESH_EAVE + z * THRESH_TAN
        for i, (x, pz) in enumerate(THRESH_POSTS):
            self.bark_post(frame, x, pz, THRESH_EAVE - 0.12, 0.105, "Post_%d" % i)
        for s in (-1, 1):
            self.pole(frame, (-hx - 0.35, THRESH_EAVE - 0.1, s * z), (hx + 0.35, THRESH_EAVE - 0.08, s * z), 0.09, rings=6)
        for x in (-3.75, 0.0, 3.75):                                                      # ties, a short king post, braces from the posts
            self.pole(frame, (x, THRESH_EAVE - 0.06, -z - 0.25), (x, THRESH_EAVE - 0.05, z + 0.25), 0.085)
            self.pole(frame, (x, THRESH_EAVE, 0.0), (x, peak - 0.16, 0.0), 0.07)
            for s in (-1, 1):
                self.pole(frame, (x, THRESH_EAVE - 0.85, s * (z - 0.05)), (x, THRESH_EAVE - 0.1, s * (z - 0.8)), 0.05)
        for x in (-3.75, 3.75):
            for s in (-1, 1):
                self.pole(frame, (x, THRESH_EAVE - 0.8, s * z), (x - math.copysign(0.75, x), THRESH_EAVE - 0.14, s * z), 0.05)
        self.pole(frame, (-hx - 0.3, peak - 0.12, 0.0), (hx + 0.3, peak - 0.1, 0.0), 0.075, rings=6)
        length, r0, r1 = z + 0.55, -hx - 0.4, hx + 0.4
        for s in (-1, 1):
            n = 9
            for k in range(n):                                                            # rafters of thin poles
                x = r0 + 0.25 + (r1 - r0 - 0.5) * k / (n - 1)
                self.pole(frame, (x, peak - 0.05, s * 0.05), (x + rng.uniform(-0.06, 0.06), peak - (length - 0.12) * THRESH_TAN - 0.05, s * (length - 0.12)), 0.04, rings=3)
            self.thatch("x", 0.0, peak, THRESH_TAN, s, r0, r1, length, name="Roof_%s" % ("S" if s < 0 else "N"))
        self.thatch_ridge("x", 0.0, peak, THRESH_TAN, r0, r1)
        for s in (-1, 1):                                                                 # gable ends left open above a pole
            self.pole(frame, (s * (hx + 0.2), THRESH_EAVE + 0.95, -1.35), (s * (hx + 0.2), THRESH_EAVE + 0.97, 1.35), 0.04, rings=3)
        # east: hurdles against the wind the chaff goes with; sheaves waiting; west: the swept heap
        self.wattle((hx - 0.22, -2.6), (hx - 0.22, 2.6), 1.15, foot=lambda x, z: top, name="WindHurdle")
        sheaves = self.m("Sheaves")
        for layer in range(3):
            z = 0.25 + (layer % 2) * 0.18
            while z < 2.45 - layer * 0.1:
                self.sheaf(sheaves, Frame((2.35 + layer * 0.1 + rng.uniform(-0.06, 0.05), top + 0.18 + layer * 0.3, z), rng.uniform(-6.0, 6.0), 0.0, -90.0), 1.05, 0.19, sides=6)
                z += 0.37
        self.solid("Waiting", (2.3, top, 0.05), (3.6, top + 0.95, 2.6), block=0.05)
        for x, z, yaw in ((1.95, -0.35, 20.0), (1.7, 2.1, -40.0)):
            self.sheaf(sheaves, Frame((x, top + 0.17, z), yaw, 0.0, -90.0), 1.05, 0.18, ears=WHEAT)
        for i in range(6):                                                                 # a loosened spread under the flails
            a = rng.uniform(-0.5, 0.5)
            self.sheaf(sheaves, Frame((0.75 + rng.uniform(-0.2, 0.2), top + 0.05, -1.95 + i * 0.22), math.degrees(a), 0.0, -90.0), 1.0, 0.09, sides=5, open_=1.6)
        grain = self.m("Grain")
        self.heap(grain, -2.5, 1.55, 0.95, 0.8, 0.42, GRAIN, level=top, rings=5, sides=14)
        self.solid("GrainHeap", (-3.0, top, 1.15), (-2.0, top + 0.3, 1.95), block=0.1)
        self.heap(self.m("Straw"), 2.9, -1.75, 0.85, 0.8, 0.55, SHEAF, level=top, rings=5, sides=12)
        self.solid("StrawHeap", (2.45, top, -2.2), (3.5, top + 0.35, -1.3), block=0.05)
        for x, z, rx, rz in ((0.7, -0.9, 1.5, 1.5), (-1.0, -1.6, 1.2, 0.9), (1.0, 1.5, 1.1, 0.9)):
            self.litter(x, z, rx, rz, level=top)
        for i, x in enumerate((-3.42, -3.3, -3.5)):                                        # flails against the north-west post
            self.flail(props, (x, top, 2.2 + i * 0.12), (-3.68 + i * 0.05, 1.62, 2.62))
        self.flail(props, (-0.35, top + 0.03, -2.0), (0.3, top + 0.04, -0.7), lying=True)
        self.basket(props, -1.55, top, 2.25, 0.34)                                         # winnowing baskets, one in the other
        self.basket(props, -1.52, top + 0.07, 2.27, 0.33)
        props.beam((-1.35, top + 0.02, 0.95), (-2.05, top + 1.0, 1.35), 0.035, 0.035, WOOD)      # the wooden shovel, stuck in the heap
        props.beam((-2.05, top + 0.42, 1.42), (-1.0, top + 1.25, 0.72), 0.034, 0.034, WOOD)
        self.sack(self.m("Sacks"), -3.35, top, 0.35, 10.0)
        self.sack(self.m("Sacks"), -3.4, top, -0.15, 80.0)
        self.solid("Sacks", (-3.62, top, -0.4), (-3.12, top + 0.6, 0.55), block=0.05)
        self.anchor("threshing", 0.0, top, 0.0, 270.0)
        self.anchor("threshingFloor", -hx, hx, 0.0, THRESH_EAVE - 0.2, -hz, hz)
        self.end()

    def flail(self, m, a, b, lying=False):
        """A staff from a to b, and its swingel hanging from the top on a thong."""
        m.log(a, b, 0.016, WOOD, sides=6, rings=3, wobble=0.004)
        d = norm([b[i] - a[i] for i in range(3)])
        t = [b[i] + d[i] * 0.05 for i in range(3)]
        m.log(b, t, 0.01, TAR, sides=5, rings=2, wobble=0.0)
        end = (t[0] + 0.5, t[1], t[2] + 0.35) if lying else (t[0] + 0.05, t[1] - 0.62, t[2] - 0.07)
        m.log(t, end, 0.023, FRAME, sides=6, rings=2, wobble=0.0)

    def basket(self, m, x, y, z, r):
        """A shallow winnowing basket."""
        n = 12
        ring = lambda q, h: [(x + q * math.cos(2.0 * math.pi * k / n), y + h, z + q * math.sin(2.0 * math.pi * k / n)) for k in range(n)]
        uv = lambda i, k: (k * 0.18, 0.45 + 0.07 * (i % 2))
        self.skin(m, [ring(r * 0.72, 0.0), ring(r, 0.17)], TIP, (x, y + 0.5, z), uv, closed=True)
        self.skin(m, [ring(r * 0.97, 0.17), ring(r * 0.7, 0.025), ring(0.01, 0.02)], WOOD, (x, y - 20.0, z), uv, closed=True)

    def mill(self):
        rng = self.rng
        self.piece("OxMill", *MILL)
        frame, props, stone, iron = self.m("Frame"), self.m("Props"), self.m("Stone"), self.m("Iron")
        tan = (MILL_PEAK - MILL_EAVE) / MILL_ROOF
        under = lambda r: MILL_PEAK - r * tan
        n, R = MILL_POSTS, MILL_RADIUS
        head = under(R) - 0.14
        pts = []
        for i in range(n):
            a = (i + 0.5) * 2.0 * math.pi / n
            pts.append((R * math.cos(a), R * math.sin(a)))
            self.bark_post(frame, pts[-1][0], pts[-1][1], head, 0.115, "Post_%d" % i)
        for i in range(n):
            (x0, z0), (x1, z1) = pts[i], pts[(i + 1) % n]
            self.pole(frame, (x0 - (x1 - x0) * 0.06, head, z0 - (z1 - z0) * 0.06), (x1 + (x1 - x0) * 0.06, head + 0.02, z1 + (z1 - z0) * 0.06), 0.085)
            self.pole(frame, (x0 * 1.13, under(R * 1.13) - 0.05, z0 * 1.13), (x0 * 0.03, under(0.15) - 0.06, z0 * 0.03), 0.065, rings=5)
            mx, mz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
            q = 1.0 / math.cos(math.pi / n)
            self.pole(frame, (mx * q * 1.12, under(R * 1.12) - 0.05, mz * q * 1.12), (mx * 0.05, under(0.25) - 0.06, mz * 0.05), 0.045, rings=4)
        r2 = 2.3                                                                           # a ring of poles half way up ties the rafters
        for i in range(n):
            a, b = i * 2.0 * math.pi / n, (i + 1) * 2.0 * math.pi / n
            self.pole(frame, (r2 * math.cos(a), under(r2) - 0.14, r2 * math.sin(a)), (r2 * math.cos(b), under(r2) - 0.14, r2 * math.sin(b)), 0.045, rings=3)
        self.thatch_cone(0.0, 0.0, MILL_EAVE, MILL_PEAK, MILL_ROOF, name="Roof")
        self.pole(self.m("Thatch"), (0.0, MILL_PEAK - 0.1, 0.0), (0.02, MILL_PEAK + 0.62, 0.0), 0.09, FRAME)
        self.pole(frame, (-R * 0.93, head + 0.1, -0.02), (R * 0.93, head + 0.12, 0.02), 0.12, rings=6)      # the beam the shaft turns in
        # the drum, the stones, the hopper
        sides = 14
        for k in range(sides):
            a, b = 2.0 * math.pi * k / sides, 2.0 * math.pi * (k + 1) / sides
            c, half = (a + b) * 0.5, 1.12 * math.tan(math.pi / sides)
            props.framed((1.12 * math.cos(c), 0.33, 1.12 * math.sin(c)), (-math.sin(c), 0.0, math.cos(c)), (0.0, 1.0, 0.0), (math.cos(c), 0.0, math.sin(c)), (half, 0.36, 0.035), 1, WOOD)
        for y in (0.14, 0.58):
            props.log((0.0, y - 0.025, 0.0), (0.0, y + 0.025, 0.0), 1.175, IRON if y > 0.5 else TAR, sides=sides, rings=2, wobble=0.0)
        props.log((0.0, 0.6, 0.0), (0.0, 0.68, 0.0), 1.13, FRAME, sides=sides, rings=2, wobble=0.0)
        for y0, y1, r in ((0.66, 0.84, 0.86), (0.86, 1.06, 0.8)):
            self.millstone(stone, y0, y1, r)
        self.solid("Drum", (-1.15, 0.0, -0.8), (1.15, 1.06, 0.8), block=0.1)
        self.solid("Drum_2", (-0.8, 0.0, -1.15), (0.8, 1.06, 1.15), block=0.1)
        frame.log((0.0, 1.0, 0.0), (0.0, head + 0.05, 0.0), 0.12, FRAME, sides=8, rings=4, wobble=0.0)
        self.solid("Shaft", (-0.12, 1.0, -0.12), (0.12, head, 0.12))
        for k, (dx, dz) in enumerate(((-0.62, 0.62), (0.62, 0.62))):                       # the hopper on its legs, beside the shaft
            frame.beam((dx, 0.68, dz + 0.3), (dx, 1.62, dz + 0.1), 0.07, 0.07, FRAME, up=(1.0, 0.0, 0.0))
        frame.box((-0.68, 1.56, 0.66), (0.68, 1.64, 0.76), 0, FRAME)
        hop = lambda h, y: [(-h, y, 0.62 - h), (h, y, 0.62 - h), (h, y, 0.62 + h), (-h, y, 0.62 + h)]
        uv = lambda i, k: (k * 0.4, 0.46 + 0.08 * i)
        self.skin(props, [hop(0.09, 1.2), hop(0.42, 1.8)], WOOD, (0.0, 1.9, 0.62), uv, closed=True)
        self.skin(props, [hop(0.4, 1.8), hop(0.33, 1.68)], WOOD, (0.0, -9.0, 0.62), uv, closed=True)
        self.heap(self.m("Grain"), 0.0, 0.62, 0.33, 0.33, 0.06, GRAIN, level=1.69, rings=2, sides=8)
        # the sweep, and the yoke that hangs from its end
        self.pole(props, (-0.7, SWEEP_Y + 0.12, 0.0), (SWEEP + 0.25, SWEEP_Y - 0.02, 0.0), 0.075, WOOD, rings=6)
        props.beam((0.0, 2.1, 0.0), (2.0, SWEEP_Y + 0.05, 0.0), 0.05, 0.06, FRAME)
        self.solid("Sweep", (0.0, SWEEP_Y - 0.12, -0.1), (SWEEP + 0.25, SWEEP_Y + 0.16, 0.1), block=0.1)
        rope = self.m("Rope")
        for s in (-1, 1):
            rope.log((SWEEP + 0.05, SWEEP_Y, 0.0), (SWEEP + s * 0.42, SWEEP_Y - 0.2, 0.16), 0.012, ROPE, sides=5, rings=2, wobble=0.0)
        props.log((SWEEP - 0.55, SWEEP_Y - 0.22, 0.16), (SWEEP + 0.55, SWEEP_Y - 0.22, 0.16), 0.045, FRAME, sides=7, rings=4, wobble=0.01)
        # meal bins, a sack, the miller's broom; the flour's own dust
        for i, z in enumerate((-0.62, 0.62)):
            self.bin("MealBin_%d" % i, -2.35, -1.6, z - 0.45, z + 0.45, 0.72, 0.5 if i else None)
        self.sack(self.m("Sacks"), -1.95, 0.0, 1.5, 30.0)
        self.solid("Sack", (-2.2, 0.0, 1.25), (-1.7, 0.6, 1.75), block=0.05)
        for x, z in ((1.6, -1.5), (-0.8, -1.9)):
            self.litter(x, z, 0.9, 0.8)
        self.anchor("mill", 2.4, 0.0, -2.2, 0.0)
        self.end()

    def millstone(self, m, y0, y1, r):
        n, rng = 18, self.rng
        ring = lambda q, y: [(q * math.cos(2.0 * math.pi * k / n), y, q * math.sin(2.0 * math.pi * k / n)) for k in range(n)]
        lo, hi, eye = ring(r, y0), ring(r * rng.uniform(0.985, 1.0), y1), ring(0.1, y1)
        self.skin(m, [lo, hi], RUBBLE, (0.0, (y0 + y1) * 0.5, 0.0), lambda i, k: (k * 0.27, y0 + i * (y1 - y0)), closed=True)
        self.skin(m, [hi, eye], RUBBLE, (0.0, -30.0, 0.0), lambda i, k: ((lo, eye)[i][k % n][0] * 0.9, (lo, eye)[i][k % n][2] * 0.9), closed=True)

    def well(self):
        rng = self.rng
        self.piece("Well", *WELL_AT)
        frame, stone, props, iron, rope = (self.m(n) for n in ("Frame", "Stone", "Props", "Iron", "Rope"))
        e, h, w = 0.72, 0.78, 0.24
        for a, b, out in (((-e, -e), (e, -e), (0.0, -1.0)), ((-e, e), (e, e), (0.0, 1.0)), ((-e, -e), (-e, e), (-1.0, 0.0)), ((e, -e), (e, e), (1.0, 0.0))):
            self.footing(a, b, out, -0.3, h, thick=w)
        for s in (-1, 1):                                                                  # worn coping stones
            for k in range(3):
                x = -0.48 + k * 0.48
                stone.stone((x, h + 0.03, s * (e - 0.1)), (0.5, 0.13, 0.32), yaw=rng.uniform(-0.06, 0.06))
            stone.stone((s * (e - 0.1), h + 0.03, 0.0), (0.32, 0.13, 0.86), yaw=rng.uniform(-0.05, 0.05))
        props.box((-e + 0.2, 0.2, -e + 0.2), (e - 0.2, 0.24, e - 0.2), 0, TAR)              # dark water far enough down not to be looked into
        self.solid("Curb", (-e - 0.04, -0.3, -e - 0.04), (e + 0.04, h + 0.08, e + 0.04), block=0.1)
        for s in (-1, 1):
            x = s * (e + 0.12)
            frame.box((x - 0.07, -0.4, -0.08), (x + 0.07, 2.1, 0.08), 1, FRAME)
            self.solid("Post_%d" % (s + 1), (x - 0.07, 0.0, -0.08), (x + 0.07, 2.1, 0.08))
        props.log((-e - 0.3, 1.78, 0.0), (e + 0.36, 1.78, 0.0), 0.085, WOOD, sides=8, rings=4, wobble=0.004)
        iron.beam((e + 0.34, 1.78, 0.0), (e + 0.34, 1.45, 0.12), 0.03, 0.03, IRON)
        iron.beam((e + 0.34, 1.45, 0.12), (e + 0.62, 1.45, 0.12), 0.03, 0.03, IRON)
        for k in range(6):
            x = -0.16 + k * 0.055
            rope.log((x, 1.78, 0.0), (x + 0.045, 1.78, 0.0), 0.105, ROPE, sides=8, rings=2, wobble=0.0)
        rope.log((0.15, 1.72, 0.095), (0.15, 1.36, 0.1), 0.014, ROPE, sides=5, rings=2, wobble=0.0)
        self.bucket(props, iron, 0.15, 0.98, 0.1)
        # the ox trough: half a trunk, hollowed
        self.log_trough(1.6, 1.1)
        self.solid("Trough", (-1.12, 0.0, 1.34), (1.12, 0.52, 1.88), block=0.1)
        self.bucket(props, iron, 1.12, 0.0, 0.85)
        self.anchor("well", 0.0, 0.0, 0.9, 180.0)
        self.end()

    def bucket(self, m, iron, x, y, z, r=0.14, h=0.27):
        m.log((x, y, z), (x, y + h, z), r, WOOD, sides=9, rings=2, wobble=0.0)
        m.log((x, y + h - 0.012, z), (x, y + h + 0.004, z), r * 0.86, TAR, sides=9, rings=2, wobble=0.0)
        for t in (0.25, 0.75):
            iron.log((x, y + h * t - 0.012, z), (x, y + h * t + 0.012, z), r * 1.03, IRON, sides=9, rings=2, wobble=0.0)
        for s in (-1, 1):
            iron.beam((x + s * r, y + h, z), (x + s * r * 0.2, y + h + 0.12, z), 0.012, 0.012, IRON)

    def log_trough(self, z, half, y=0.09):
        """A trunk hollowed out along x, on two bearers."""
        m, n, rng = self.m("Logs"), 9, self.rng
        for x in (-half * 0.7, half * 0.7):
            m.box((x - 0.09, -0.1, z - 0.24), (x + 0.09, y + 0.04, z + 0.24), 2, FRAME)
        outer, inner = 0.27, 0.2
        arc = lambda r, x: [(x, y + 0.27 - r * math.sin(math.pi * k / (n - 1)) * (1.0 if r == outer else 0.92) + (0.08 if k in (0, n - 1) else 0.0), z - r * math.cos(math.pi * k / (n - 1))) for k in range(n)]
        self.skin(m, [arc(outer, -half + 2.0 * half * i / 4) for i in range(5)], LOG, (0.0, y + 0.3, z), lambda i, k: (i * half * 0.25, 0.05 + 0.1 * k * 0.5))
        self.skin(m, [arc(inner, -half + 0.12 + (2.0 * half - 0.24) * i / 2) for i in range(3)], FRAME, (0.0, y - 50.0, z), lambda i, k: (i * half * 0.5, 0.05 + 0.1 * k * 0.5))
        for s in (-1, 1):
            a, b, c = arc(outer, s * half), arc(inner, s * (half - 0.12)), arc(inner, s * half)
            self.skin(m, [a, c], TIP, (0.0, y + 0.1, z), lambda i, k: (k * 0.05, 0.42 + 0.06 * i))
            self.quad(m, c, [(p[2], 0.45 + (p[1] - y) * 0.15) for p in c], TIP, (0.0, y + 0.1, z))
            self.quad(m, b, [(p[2], 0.45 + (p[1] - y) * 0.15) for p in b], FRAME, (s * 9.0, y + 0.1, z))
        for s in (-1, 1):
            rim = [[(x, y + 0.352, z + s * outer), (x, y + 0.352, z + s * inner)] for x in (-half, 0.0, half)]
            self.skin(m, rim, TIP, (0.0, -50.0, z), lambda i, k: (i * half * 0.5, 0.42 + 0.06 * k))
        m.box((-half + 0.13, y + 0.2, z - 0.19), (half - 0.13, y + 0.23, z + 0.19), 0, TAR)

    def byre(self):
        rng = self.rng
        hx, hz = BYRE_HALF
        self.piece("OxByre", *BYRE)
        frame, furn, straw = self.m("Frame"), self.m("Furniture"), self.m("Straw")
        tan = (BYRE_BACK - BYRE_FRONT) / (hz * 2.0 - 0.4)
        under = lambda z: BYRE_BACK - (z + hz - 0.2) * tan                                 # front is +z, to the yard
        xs = [-hx + 0.25 + (hx * 2.0 - 0.5) * i / STALLS for i in range(STALLS + 1)]
        for i, x in enumerate(xs):
            self.bark_post(frame, x, hz - 0.2, under(hz - 0.2) - 0.18, 0.115, "Post_%d" % i)
            self.bark_post(frame, x, -hz + 0.2, under(-hz + 0.2) - 0.18, 0.105)
            self.pole(frame, (x, under(-hz - 0.1) - 0.1, -hz - 0.1), (x, under(hz + 0.15) - 0.1, hz + 0.15), 0.075, rings=5)
        for z in (-hz + 0.2, hz - 0.2):
            self.pole(frame, (-hx - 0.3, under(z) - 0.2, z), (hx + 0.3, under(z) - 0.19, z), 0.09, rings=9)
        for z in (-1.4, 0.0, 1.4):
            self.pole(frame, (-hx - 0.3, under(z) - 0.03, z), (hx + 0.3, under(z) - 0.03, z), 0.045, rings=6)
        length = hz * 2.0 + 0.95
        self.thatch("x", -hz - 0.4, under(-hz - 0.4), tan, 1, -hx - 0.45, hx + 0.45, length, thick=0.27, name="Roof")
        # wattle to the weather, daubed in part; the west end shut, the east end half shut
        self.wattle((-hx + 0.25, -hz + 0.1), (hx - 0.25, -hz + 0.1), 2.45, foot=lambda x, z: 0.0, rods=15)
        self.wattle((-hx + 0.15, -hz + 0.2), (-hx + 0.15, hz - 0.3), 2.2, foot=lambda x, z: 0.0, rods=13)
        self.wattle((hx - 0.15, -hz + 0.2), (hx - 0.15, 0.6), 1.45, foot=lambda x, z: 0.0, rods=9)
        daub = self.m("Walls")
        for x0, x1, y1 in ((-hx + 0.35, -3.6, 1.7), (-3.4, -0.2, 1.25), (3.6, hx - 0.35, 1.9)):   # what is left of the mud, on the inside
            n = max(3, int((x1 - x0) / 0.5))
            top = [y1 + rng.uniform(-0.35, 0.2) for _ in range(n + 1)]
            grid = [[(x0 + (x1 - x0) * k / n, t * top[k], -hz + 0.19 + rng.uniform(0.0, 0.025)) for k in range(n + 1)] for t in (0.0, 0.5, 1.0)]
            self.skin(daub, grid, EARTH, (0.0, 1.0, -hz - 30.0), lambda i, k: (grid[i][k][0] / 1.6, grid[i][k][1] / 1.6))
        w = 0.07
        self.wall_box("Wall_Back", True, -hz + 0.1, w, -hx, hx, -0.3, 2.6)
        self.wall_box("Wall_West", False, -hx + 0.15, w, -hz, hz - 0.3, -0.3, 2.3)
        self.wall_box("Wall_East", False, hx - 0.15, w, -hz, 0.6, -0.3, 1.6)
        # stalls: low plank partitions, a manger the length of the back wall
        for i in range(1, STALLS):
            x = xs[i]
            self.pole(frame, (x, -0.3, -0.2), (x, 1.45, -0.2), 0.075, rings=3)
            for y0, y1 in ((0.12, 0.42), (0.47, 0.76), (0.82, 1.1)):
                furn.box((x - 0.025, y0, -hz + 0.9), (x + 0.025, y1, -0.14), 2, WOOD)
            self.solid("Stall_%d" % i, (x - 0.08, 0.0, -hz + 0.2), (x + 0.08, 1.25, -0.1), block=0.05)
        z0, z1 = -hz + 0.24, -hz + 0.84
        furn.box((-hx + 0.25, 0.32, z0), (hx - 0.25, 0.38, z1), 0, WOOD)
        for z in (z0, z1):
            for y0, y1 in ((0.38, 0.6), (0.61, 0.82)):
                for a, b in furn.pieces(-hx + 0.25, hx - 0.25, 2.6, 3.9):
                    furn.box((a + 0.004, y0, z - 0.025), (b - 0.004, y1, z + 0.025), 0, WOOD)
        for i in range(9):
            x = -hx + 0.4 + (hx * 2.0 - 0.8) * i / 8.0
            furn.box((x - 0.05, -0.1, z1 + 0.026), (x + 0.05, 0.86, z1 + 0.09), 1, FRAME)
        self.solid("Manger", (-hx + 0.2, 0.0, z0), (hx - 0.2, 0.85, z1 + 0.08), block=0.1)
        for x, r in ((-5.6, 1.0), (-2.3, 1.2), (1.5, 1.1), (4.9, 1.3)):
            self.heap(self.m("Hay"), x, (z0 + z1) * 0.5, r, 0.27, 0.3, HAY, level=0.66, rings=3, sides=10)
        for i in range(STALLS):                                                             # deep litter
            x = (xs[i] + xs[i + 1]) * 0.5
            self.heap(straw, x, 0.1, 1.5, 1.7, 0.1, SHEAF, level=0.005, rings=4, sides=14, tile=1.3)
            self.litter(x + rng.uniform(-0.3, 0.3), 1.9, 1.7, 1.3)
        self.litter(-2.5, hz + 0.5, 1.6, 1.0), self.litter(3.6, hz + 0.3, 1.5, 0.9)
        rope = self.m("Rope")
        for i in range(STALLS):                                                             # tethers on the manger
            x = (xs[i] + xs[i + 1]) * 0.5 + 0.45
            rope.log((x, 0.78, z1 + 0.1), (x + 0.08, 0.3, z1 + 0.22), 0.012, ROPE, sides=5, rings=2, wobble=0.0)
        props = self.m("Props")
        self.fork(props, (hx - 0.42, 0.0, hz - 0.75), (hx - 0.3, 1.66, hz - 0.35), 3)
        self.yoke(props, rope, -hx + 0.42, 1.62, 1.3)
        self.anchor("byre", 0.0, 0.0, hz + 0.6, 180.0)
        self.anchor("stalls", *[round((xs[i] + xs[i + 1]) * 0.5, 3) for i in range(STALLS)])
        self.end()

    def yoke(self, m, rope, x, y, z):
        """A double yoke hung on the west hurdles."""
        m.log((x, y, z - 0.75), (x, y + 0.02, z + 0.75), 0.055, FRAME, sides=7, rings=5, wobble=0.02)
        for s in (-1, 1):
            c = z + s * 0.42
            pts = [(x, y, c - 0.15), (x + 0.02, y - 0.34, c - 0.12), (x + 0.03, y - 0.42, c), (x + 0.02, y - 0.34, c + 0.12), (x, y, c + 0.15)]
            for a, b in zip(pts, pts[1:]):
                m.log(a, b, 0.016, WOOD, sides=5, rings=2, wobble=0.0)

    def paddock(self):
        """Railed all round. The bake can't see rails: a volume keeps the agents out."""
        rng = self.rng
        hx, hz = PADDOCK_HALF
        self.piece("OxPaddock", *PADDOCK)
        frame = self.m("Frame")
        corners = ((-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz))
        for side in range(4):
            a, b = corners[side], corners[(side + 1) % 4]
            ln = math.hypot(b[0] - a[0], b[1] - a[1])
            n = int(math.ceil(ln / 3.0))
            at = lambda t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
            ox, oz = (b[1] - a[1]) / ln * 0.09, -(b[0] - a[0]) / ln * 0.09
            for i in range(n):
                x, z = at(i / n)
                g = self.gl(x, z)
                self.pole(frame, (x, g - 0.4, z), (x + rng.uniform(-0.03, 0.03), g + 1.2 + rng.uniform(-0.04, 0.1), z), 0.085, rings=3)
                x1, z1 = at((i + 1) / n)
                g1 = self.gl(x1, z1)
                if side == 2 and i == 1:                                                   # the slip rails by the byre: one end down in the grass
                    self.pole(frame, (x + ox, g + 0.95, z + oz), (x1 + ox, g1 + 0.97, z1 + oz), 0.045, rings=4)
                    self.pole(frame, (x + ox * 2, g + 0.5, z + oz * 2), (x1 - 0.5, g1 + 0.06, z1 + oz * 4 + 0.35), 0.045, rings=4)
                else:
                    for y in (0.5, 0.95):
                        d = rng.uniform(-0.05, 0.05)
                        self.pole(frame, (x - (x1 - x) * 0.05 + ox, g + y + d, z - (z1 - z) * 0.05 + oz), (x1 + (x1 - x) * 0.05 + ox, g1 + y - d, z1 + (z1 - z) * 0.05 + oz), 0.045, rings=4)
                mx, mz, dy = (x + x1) * 0.5, (z + z1) * 0.5, g1 - g
                yaw = -math.degrees(math.atan2(z1 - z, x1 - x))
                run = math.hypot(x1 - x, z1 - z)
                self.turned("Rail_%d_%d" % (side, i), (mx, (g + g1) * 0.5 + 0.52, mz), (math.hypot(run, dy), 1.15, 0.2), (0.0, yaw, math.degrees(math.atan2(dy, run))))
        self._p["notWalkable"].append(self._box("Paddock", (0.0, 1.0, 0.0), (hx * 2.0 + 0.8, 4.0, hz * 2.0 + 0.8), (0.0, 0.0, 0.0)))
        self.end()

        self.piece("PaddockTrough", PADDOCK[0] + 1.0, PADDOCK[1] + 2.9)
        self.log_trough(0.0, 1.2)
        self.solid("Trough", (-1.22, 0.0, -0.28), (1.22, 0.5, 0.28))
        self.end()

        self.piece("PaddockHay", PADDOCK[0] - 5.2, PADDOCK[1] + 2.6, 12.0)                  # a rack of crossed poles
        frame = self.m("Frame")
        for x in (-0.8, 0.8):
            for s in (-1, 1):
                self.pole(frame, (x, self.gl(x, s * 0.5) - 0.1, s * 0.5), (x, 1.25, -s * 0.42), 0.045, rings=3)
        self.pole(frame, (-1.05, 0.72, 0.0), (1.05, 0.73, 0.0), 0.045)
        for s in (-1, 1):
            self.pole(frame, (-1.0, 1.15, s * 0.42), (1.0, 1.16, s * 0.42), 0.035)
        self.heap(self.m("Hay"), 0.0, 0.0, 0.95, 0.36, 0.55, HAY, level=0.78, rings=4, sides=12)
        self.solid("Rack", (-0.95, 0.0, -0.45), (0.95, 1.2, 0.45))
        self.end()

    def rick(self, name, wx, wz, r, h, cut=False):
        """A round rick built about a pole, on a bed of brushwood, its top combed down as thatch."""
        rng = self.rng
        self.piece(name, wx, wz)
        hay, thatch, frame = self.m("Hay"), self.m("Thatch"), self.m("Frame")
        for k in range(7):
            a = math.pi * k / 7.0
            q = r * 1.02
            self.pole(frame, (q * math.cos(a), 0.05, q * math.sin(a)), (-q * math.cos(a), 0.07, -q * math.sin(a)), 0.045, rings=2, sides=5)
        n = 18
        edge = [rng.uniform(0.95, 1.05) for _ in range(n)]
        rings = []
        for t, w in ((0.03, 0.9), (0.18, 1.0), (0.42, 1.07), (0.6, 1.02)):
            rings.append([(r * w * edge[k] * rng.uniform(0.975, 1.025) * math.cos(2.0 * math.pi * k / n), h * t, r * w * edge[k] * math.sin(2.0 * math.pi * k / n)) for k in range(n)])
        fold = lambda q: 0.4 + 0.54 * abs(((q / 0.54) % 2.0) - 1.0)
        self.skin(hay, rings, HAY, (0.0, h * 0.4, 0.0), lambda i, k: (k * 0.42, fold(rings[i][k % n][1] * 0.75)), closed=True)
        self.thatch_cone(0.0, 0.0, h * 0.56, h * 0.98, r * 1.12, courses=3, sides=18, thick=0.13, rag=0.07)
        self.pole(frame, (0.0, h * 0.9, 0.0), (0.03, h + 0.45, 0.02), 0.05, rings=2)
        self.solid("Rick", (-r * 0.82, 0.0, -r * 0.82), (r * 0.82, h * 0.85, r * 0.82), block=r * 0.4)
        self.turned("Rick_2", (0.0, h * 0.425, 0.0), (r * 1.64, h * 0.85, r * 1.64), (0.0, 45.0, 0.0))
        self.litter(r * 0.7, r * 0.7, 1.1, 0.9)
        self.end()

    def hay_yard(self):
        rng = self.rng
        for i, (x, z, r, h) in enumerate(RICKS):
            self.rick("Rick_%d" % i, x, z, r, h)
        self.piece("HayShed", HAY_AT[0], HAY_AT[1] - 0.6)
        frame = self.m("Frame")
        hx, hz, eave, tan = 2.2, 1.0, 2.55, 0.8
        peak = eave + hz * tan
        for i, (x, z) in enumerate(((-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz))):
            self.bark_post(frame, x, z, eave - 0.1, 0.095, "Post_%d" % i)
        for s in (-1, 1):
            self.pole(frame, (-hx - 0.3, eave - 0.08, s * hz), (hx + 0.3, eave - 0.07, s * hz), 0.075)
            self.pole(frame, (s * hx, eave - 0.03, -hz - 0.2), (s * hx, eave - 0.02, hz + 0.2), 0.07)
            self.pole(frame, (s * hx, eave, 0.0), (s * hx, peak - 0.14, 0.0), 0.055)
        self.pole(frame, (-hx - 0.3, peak - 0.1, 0.0), (hx + 0.3, peak - 0.1, 0.0), 0.06)
        for s in (-1, 1):
            self.thatch("x", 0.0, peak, tan, s, -hx - 0.4, hx + 0.4, hz + 0.5, name="Roof_%d" % (s + 1))
        self.thatch_ridge("x", 0.0, peak, tan, -hx - 0.4, hx + 0.4)
        self.wattle((-hx, -hz), (hx, -hz), 1.5, foot=lambda x, z: 0.0, rods=9, name="Back")
        hay = self.m("Hay")
        self.heap(hay, 0.45, -0.15, 1.75, 0.95, 1.45, HAY, level=0.0, rings=6, sides=16, power=2.6)
        self.solid("Hay", (-0.8, 0.0, -0.8), (1.75, 1.05, 0.45), block=0.1)
        self.fork(self.m("Props"), (-1.5, 0.0, 0.35), (-1.85, 1.66, -0.35), 2)
        self.litter(0.2, 1.3, 1.8, 0.9)
        self.end()

        self.piece("HayBarrow", 6.35, -107.4, 118.0)                                         # a handcart half loaded for the byre
        f = Frame((0.0, self.gl(0.0, 0.0) + 0.4, 0.0), pitch=7.0)
        self.cart(self.m("Props"), f)
        self.heap(self.m("Hay"), 0.0, -0.05, 0.62, 0.85, 0.5, HAY, level=0.62, rings=4, sides=12, power=2.2)
        self.solid("Barrow", (-0.72, 0.0, -0.9), (0.72, 0.95, 0.9), block=0.1)
        self.end()

    def dung(self):
        rng = self.rng
        self.piece("DungHeap", DUNG_AT[0], DUNG_AT[1], 20.0)
        m = self.m("Grain")
        self.heap(m, 0.0, 0.0, 1.95, 1.6, 1.0, DUNG, rings=6, sides=18, power=1.7, rough=0.12)
        self.heap(m, 1.2, -0.75, 1.0, 0.85, 0.45, DUNG, rings=4, sides=12, rough=0.12)
        self.solid("Heap", (-1.3, 0.0, -1.05), (1.3, 0.55, 1.05), block=0.3)
        self.solid("Heap_Top", (-0.75, 0.5, -0.6), (0.75, 0.9, 0.6))
        for x, z, rx, rz in ((0.3, 0.2, 1.3, 1.0), (-0.9, 1.0, 1.0, 0.7)):
            self.litter(x + 1.6, z + 1.0, rx * 0.7, rz * 0.7)
        self.fork(self.m("Props"), (0.75, 0.55, 0.45), (1.35, 1.85, 0.95), 0)
        for a, b in (((-2.0, -1.75), (1.9, -1.75)), ((-2.05, -1.7), (-2.05, 0.6))):           # two old hurdles keep it off the grass
            self.wattle(a, b, 0.85, name="Hurdle_%d" % int(b[0] > 0), tilt=-0.08)
        self.end()

        self.piece("MuckBarrow", -10.75, -104.9, -62.0)
        m, rngs = self.m("Props"), self.rng
        g = self.gl(0.0, 0.0)
        self.wheel(m, Frame((0.0, g + 0.21, 0.62)), (0.0, 0.0, 0.0), radius=0.21)
        for s in (-1, 1):
            m.beam((s * 0.12, g + 0.21, 0.66), (s * 0.3, g + 0.42, -1.05), 0.045, 0.05, FRAME)
            m.beam((s * 0.27, g + 0.36, -0.42), (s * 0.3, g, -0.5), 0.045, 0.045, FRAME)
            m.beam((s * 0.3, g + 0.5, 0.36), (s * 0.36, g + 0.58, -0.45), 0.025, 0.26, WOOD, up=(0.0, 1.0, 0.0))
        m.box((-0.29, g + 0.34, -0.45), (0.29, g + 0.38, 0.4), 2, WOOD)
        m.box((-0.31, g + 0.38, 0.38), (0.31, g + 0.62, 0.41), 0, WOOD)
        self.heap(self.m("Grain"), 0.0, -0.05, 0.27, 0.4, 0.2, DUNG, level=g + 0.4, rings=3, sides=10)
        self.solid("Barrow", (-0.38, 0.0, -0.6), (0.38, 0.62, 0.8), block=0.1)
        self.end()

        self.piece("Hurdles", -9.55, -101.55, 0.0)                                           # spare hurdles, leaning on the byre's west end
        for i in range(3):
            z0 = -2.4 + i * 0.12
            self.lean_hurdle((-0.42 - i * 0.09, z0), (-0.42 - i * 0.09, z0 + 1.9), 1.15, 0.3)
        self.solid("Hurdles", (-0.75, 0.0, -2.5), (-0.05, 1.15, -0.2), block=0.05)
        self.end()

    def lean_hurdle(self, a, b, height, lean):
        self.wattle(a, b, height, rods=7, tilt=-lean, foot=lambda x, z: 0.0, thick=0.03)


if __name__ == "__main__":
    run(Yard, "FarmYard", __file__)
