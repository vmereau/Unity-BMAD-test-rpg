"""Area 1, the Company yard between the inner gate, the store, the Stoneworks and the fort: the muster board, the well and its trough,
the tailor's house, its wash tub and its two rows of cloth frames, the convoy shed with its wagon, bunk, crates and barrels, and
the rocks, dead wood and low plants at the fort's foot (kit prefabs: this file only says where they lie).

Run in Blender (5.x):  blender -b -P build_company_yard.py [-- <another output folder>]

Reads   company_yard_ground.json (Tools/World/Capture Company Yard Ground).
Writes  ../CompanyYard.fbx, ../CompanyYard.json, CompanyYard.blend. This script is the source of every size
(COMPANY_YARD_CONCEPTS.md -> Build brief).
Library: farm_lib.py (its frame, its pieces). People are the scene's.
"""
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "farm", "Source~", "farm_lib.py"), run_name="farm_lib")
globals().update({k: v for k, v in _LIB.items() if not k.startswith("__") and k != "_HERE"})
_farm_slots = _LIB["slots"]
OWN = (("Cy_RoofMoss", (0.25, 0.3, 0.14, 1.0)), ("Cy_RustCloth", (0.42, 0.2, 0.12, 1.0)), ("Cy_WoolWorn", (0.6, 0.57, 0.5, 1.0)), ("Cy_WoolGrey", (0.36, 0.34, 0.31, 1.0)))
FIRST = len(_farm_slots())
MOSS, RUST, WOOL, WOOL_GREY = range(FIRST, FIRST + len(OWN))

# --- Build brief (world x, z; y above the piece's origin) -----------------------------------------
BOARD, BOARD_YAW = (-7.4, 1.82), 90.0  # against the store's north wall, west of its porch; it looks north
BOARD_HALF, BOARD_TOP, BOARD_POST = 1.12, 2.3, 2.42   # all under the store's eave (2.5)
BOARD_BACK, BOARD_DRAWS = 0.28, 2088  # to the wall's boards; random draws of the board the yard was approved with
WELL = (7.2, -3.2)
WELL_R, WELL_H = 0.85, 0.85
TROUGH = (7.2, -4.72)
# the tailor's house: +x is east, +z is north; its floor is y 0.55 in the world
HOUSE, FLOOR = (14.65, -7.75), 0.55
HALF = (3.15, 2.75)
WALL, TAN = 2.53, 0.86
PEAK = WALL + TAN * HALF[1] + 0.03
SILL_STONE = 0.12                     # the fieldstone sill's top
HEAD = 2.1
DOOR = (1.05, 2.05)                   # in the west gable, along z
WINDOW, W_SILL, W_HEAD = (-2.15, 0.45), 0.85, 2.05
BACK_DOOR = (-2.05, -1.05)            # in the south wall, along x
HATCH, H_SILL, H_HEAD = (-0.38, 0.38), 2.85, 3.65
LOFT_X, LOFT = -0.05, 2.25            # its open edge, its deck
HEARTH = (HALF[0] - 0.12, 1.82)
LADDER_Z = 0.5                        # off the middle, still with headroom above its top
TUB = (11.95, -11.05)
FRAMES = (("ClothFrames_West", 14.2, -14.1, -11.4), ("ClothFrames_East", 16.3, -14.9, -11.4))
DRAWS = 40
# the convoy shed, open to the road (south); its roof falls to the back
SHED = (15.3, 6.3)                    # its back against the palisade (z 8.7)
SHED_X = (-4.1, -1.35, 1.4, 4.1)      # its posts
SHED_FRONT, SHED_BACK = -2.1, 2.1
SHED_TOP, SHED_TAN = 3.56, 0.205      # its front edge in the world, its fall
WAGON = (15.9, 6.0)
BUNK = (12.35, 7.8)
CRATES = (18.65, 5.15)
CASKS = (18.8, 7.2)
TRUNK, STUMP = (-2.1, -24.2), (2.0, -23.7)
# the kit rocks: piece, kit, world position, rotation, scale. The slabs clad the slope as the rest of the fort's cliff is clad,
# the grey ones have come down from it. Add a rock or a plant at the end of its piece's: a rock is named by its place in
# the list, and a pose set by hand goes back to that name after a rebuild
ROCKS = (
    ("Rocks_KeepFoot", "SM_Rock_08", (1.892, 1.945, -26.167), (-0.31172, 0.74927, 0.56035, -0.16564), (0.672, 0.647, 0.672)),
    ("Rocks_KeepFoot", "SM_Rock_09", (-0.496, 1.841, -26.294), (0.41664, -0.61645, -0.41821, 0.52106), (0.646, 0.620, 0.646)),
    ("Rocks_KeepFoot", "SM_Rock_09", (-2.183, 1.231, -26.528), (0.55148, 0.21212, 0.13226, 0.79585), (0.418, 0.392, 0.418)),
    ("Rocks_KeepFoot", "SM_Rock_08", (3.608, 2.349, -25.984), (0.66193, -0.27485, -0.09788, 0.69045), (0.538, 0.497, 0.538)),
    ("Rocks_KeepFoot", "SM_Rock_08", (0.603, 0.767, -25.429), (-0.31172, 0.74927, 0.56035, -0.16564), (0.360, 0.347, 0.360)),
    ("Rocks_KeepFoot", "SM_Rock_09", (4.104, 2.056, -24.496), (0.41664, -0.61645, -0.41821, 0.52106), (0.635, 0.609, 0.635)),
    ("Rocks_KeepFoot", "SM_Rock_09", (5.421, 1.922, -24.214), (0.55148, 0.21212, 0.13226, 0.79585), (0.498, 0.467, 0.498)),
    ("Rocks_KeepFoot", "SM_Rock_08", (0.799, 2.623, -26.594), (0.66193, -0.27485, -0.09788, 0.69045), (0.491, 0.454, 0.491)),
    ("Rocks_KeepFoot", "SM_Rock_09", (1.753, 1.106, -25.671), (0.41664, -0.61645, -0.41821, 0.52106), (0.485, 0.465, 0.485)),
    ("Rocks_CliffFoot", "SM_Rock_09", (9.205, 2.857, -22.572), (0.41664, -0.61645, -0.41821, 0.52106), (0.785, 0.753, 0.785)),
    ("Rocks_CliffFoot", "SM_Rock_09", (9.450, 0.750, -22.350), (0.55148, 0.21212, 0.13226, 0.79585), (0.640, 0.600, 0.640)),
    ("Rocks_CliffFoot", "SM_Rock_08", (10.494, 1.760, -21.799), (0.66193, -0.27485, -0.09788, 0.69045), (0.468, 0.432, 0.468)),
    ("Rocks_CliffFoot", "SM_Rock_08", (9.844, 3.234, -23.000), (-0.31172, 0.74927, 0.56035, -0.16564), (0.504, 0.486, 0.504)),
    ("Rocks_BandWest", "SM_bigRockA_a1", (0.568, 0.616, -25.620), (0.0, 0.08716, 0.0, 0.99619), (0.75, 0.75, 0.75)),
    ("Rocks_BandWest", "SM_bigRockB_a1", (-1.826, 0.541, -25.951), (0.0, 0.57358, 0.0, 0.81915), (0.5, 0.5, 0.5)),
    ("Rocks_BandWest", "SM_smallStoneC_a1", (-2.979, 0.444, -26.242), (0.0, 0.90631, 0.0, 0.42262), (2.6, 2.6, 2.6)),
    ("Rocks_BandWest", "SM_smallStoneA_a1", (-0.705, 0.211, -24.422), (0.0, 0.5, 0.0, 0.86603), (1.7, 1.7, 1.7)),
    ("Rocks_BandWest", "SM_smallStoneE_a1", (-1.247, 0.261, -24.748), (0.0, 0.98481, 0.0, -0.17365), (1.3, 1.3, 1.3)),
    ("Rocks_BandMiddle", "SM_smallStoneC_a1", (2.457, 0.219, -24.995), (0.0, 0.17365, 0.0, 0.98481), (2.8, 2.8, 2.8)),
    ("Rocks_BandMiddle", "SM_smallStoneC_a1", (3.389, 0.124, -22.650), (0.0, 0.5, 0.0, -0.86603), (2.4, 2.4, 2.4)),
    ("Rocks_BandMiddle", "SM_smallStoneD_a1", (4.142, 0.047, -22.905), (0.0, 0.34202, 0.0, 0.93969), (1.6, 1.6, 1.6)),
    ("Rocks_BandMiddle", "SM_smallStoneB_a1", (5.219, 0.024, -22.413), (0.0, 0.81915, 0.0, 0.57358), (1.9, 1.9, 1.9)),
    ("Rocks_BandEast", "SM_bigRockA_a1", (8.781, 0.382, -21.882), (0.0, 0.98481, 0.0, -0.17365), (0.6, 0.6, 0.6)),
    ("Rocks_BandEast", "SM_smallStoneC_a1", (10.304, 0.310, -21.259), (0.0, 0.81915, 0.0, 0.57358), (2.6, 2.6, 2.6)),
    ("Rocks_BandEast", "SM_smallStoneA_a1", (6.606, 0.061, -21.387), (0.0, 0.70711, 0.0, 0.70711), (2.6, 2.6, 2.6)),
    ("Rocks_BandEast", "SM_smallStoneE_a1", (7.397, 0.160, -21.004), (0.0, 0.13053, 0.0, 0.99144), (1.8, 1.8, 1.8)),
)
# low plants, from the wilds' kit: piece, kit, world x, z, yaw, scale
PLANTS = (
    ("Rocks_KeepFoot", "Under_FernBrown", -2.5, -25.25, 40.0, 0.75), ("Rocks_KeepFoot", "Under_FernBrown", -0.35, -24.95, 200.0, 0.8),
    ("Rocks_KeepFoot", "Under_FernGreen", 0.15, -24.55, 95.0, 0.5), ("Rocks_KeepFoot", "Under_FernBrown", 2.2, -24.45, 310.0, 0.7),
    ("Rocks_KeepFoot", "Under_FernGreen", 3.2, -23.75, 15.0, 0.6), ("Rocks_KeepFoot", "Under_FernBrown", 4.45, -22.95, 130.0, 0.85),
    ("Rocks_CliffFoot", "Under_FernBrown", 7.55, -21.75, 250.0, 0.7), ("Rocks_CliffFoot", "Under_FernGreen", 9.65, -20.95, 60.0, 0.65),
    ("ConvoyShed", "Under_FernGreen", 10.75, 4.85, 20.0, 0.62), ("ConvoyShed", "Under_FernBrown", 10.6, 5.7, 170.0, 0.6), ("ConvoyShed", "Under_FernGreen", 19.95, 4.6, 280.0, 0.5),
)


def slots():
    out = _farm_slots()
    for name, tint in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = tint
        out.append(m)
    return out


class Yard(Farm):
    SEED = 97

    def __init__(self):
        Stoneworks.__init__(self, self.SEED)                                                # Farm's own reads the farm's ground
        self.containers, self.split, self.restricted, self.doors, self.plots = [], {}, [], [], {}
        self.g = Ground(os.path.join(_HERE, "company_yard_ground.json"))

    def build(self):
        self.board()
        self.well()
        self.trough_piece()
        self.house()
        self.wash_tub()
        for k, (name, x, z0, z1) in enumerate(FRAMES):
            self.frames(name, x, z0, z1, ((RUST, WOOL_GREY), (WOOL, WOOL_GREY))[k])
        self.shed()
        self.wagon()
        self.bunk()
        self.shed_goods()
        self.rock_pieces()
        self.dead_wood()

    # -- shapes ------------------------------------------------------------------------------------
    def cord(self, m, points, radius=0.012, mat=ROPE, sides=5):
        for a, b in zip(points, points[1:]):
            m.log(a, b, radius, mat, sides=sides, rings=2, wobble=0.0, v=(0.0, 1.0))

    def mossy(self, low, draw, share=0.3):
        """Runs `draw`, then lays ragged moss over the shingles it made, the more the lower: `low(point)` is 0 at the ridge, 1 at the
        eave. One cut-out picture each, its middle on a shingle's butt, turned and sized at random; it runs over several shingles."""
        roof, rng, laid = self.m("Roof"), random.Random(5), {}
        plain = roof.framed

        def framed(o, ax, ay, az, half, grain, mat, *a, **k):
            if mat == SHINGLE:
                laid.setdefault(tuple(round(c, 3) for c in ax), []).append((o, ax, ay, az, half))
            return plain(o, ax, ay, az, half, grain, mat, *a, **k)
        roof.framed = framed
        draw()
        del roof.framed
        tilt = math.atan2(0.024, 0.38)                                                       # a shingle's lean against its roof (the library's slope)
        for shingles in laid.values():
            ax, ay, az = shingles[0][1:4]
            down = [ax[k] * math.cos(tilt) - ay[k] * math.sin(tilt) for k in range(3)]
            up = [ay[k] * math.cos(tilt) + ax[k] * math.sin(tilt) for k in range(3)]
            along = lambda p, v: sum(p[k] * v[k] for k in range(3))
            butts = [[o[k] + ax[k] * h[0] + ay[k] * h[1] for k in range(3)] for o, _, _, _, h in shingles]
            d1 = max(along(b, down) for b in butts)
            r0, r1 = min(along(b, az) for b in butts), max(along(b, az) for b in butts)
            for b in butts:
                t = low(b)
                patch = 0.5 + 0.5 * math.sin(b[0] * 2.3 + 1.0) * math.sin(b[0] * 0.9 + b[2] * 1.7)
                if rng.random() >= (t - 0.5) * 2.0 * (0.25 + 1.2 * patch) * share:
                    continue
                q, turn, lift = rng.uniform(0.2, 0.5), rng.uniform(0.0, 6.28), rng.uniform(0.003, 0.009)
                q = min(q, (r1 - r0) * 0.7)
                d = min(along(b, down), d1 - 0.5 * q)                                        # nothing hangs over the eave or the gable
                r = min(max(along(b, az), r0 + 0.5 * q), r1 - 0.5 * q)
                c = [b[k] + down[k] * (d - along(b, down)) + az[k] * (r - along(b, az)) + up[k] * lift for k in range(3)]
                u, v = math.cos(turn), math.sin(turn)
                pts = [[c[k] + down[k] * q * (x * u - y * v) + az[k] * q * (x * v + y * u) for k in range(3)] for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
                self.quad(roof, pts, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)], MOSS, away=[c[k] - up[k] * 50.0 for k in range(3)], smooth=False)

    def loop(self, m, f, x, y, r, tube, mat):
        """A closed ring in the x, y plane of a frame."""
        n = 8
        at = lambda k: f.pt(x + r * math.cos(2.0 * math.pi * k / n), y + r * 1.15 * math.sin(2.0 * math.pi * k / n), 0.0)
        for k in range(n):
            m.log(at(k), at(k + 1), tube, mat, sides=5, rings=2, wobble=0.0)

    def shears(self, m, f, s):
        """A tailor's shears in the x, y plane of `f`, points down, `s` long, its pivot at the origin."""
        for side in (-1, 1):
            f.beam(m, (0.0, 0.03 * s, side * 0.012 * s), (side * 0.085 * s, -0.55 * s, side * 0.012 * s), 0.02 * s, 0.075 * s, IRON, up=f.az)
            f.beam(m, (0.0, -0.02 * s, side * 0.012 * s), (-side * 0.1 * s, 0.24 * s, side * 0.012 * s), 0.024 * s, 0.04 * s, IRON, up=f.az)
            self.loop(m, f, -side * 0.13 * s, 0.33 * s, 0.075 * s, 0.016 * s, IRON)
        a, b = f.pt(0.0, 0.0, -0.035 * s), f.pt(0.0, 0.0, 0.035 * s)
        m.log(a, b, 0.03 * s, IRON, sides=6, rings=2, wobble=0.0)

    def hanging(self, m, a, b, foot, mat, seed, sag=0.05, belly=0.05, n=9, tile=1.5, pinch=0.04):
        """A cloth from the line a -> b down to the height `foot`, slack between its ties, seen from both sides."""
        r = random.Random(seed)
        ln = math.hypot(b[0] - a[0], b[2] - a[2])
        ox, oz = (b[2] - a[2]) / ln, -(b[0] - a[0]) / ln
        p1, p2, p3 = (r.uniform(0.0, 6.28) for _ in range(3))
        grid = []
        for i in range(n):
            t, row = i / (n - 1.0), []
            for k in range(n):
                u = k / (n - 1.0)
                hang = math.sin(math.pi * u)
                in_ = pinch * math.sin(math.pi * t) * (1.0 - 2.0 * u)                          # the sides draw in between the corners
                w = u + in_
                off = belly * math.sin(math.pi * t) * hang + 0.022 * math.sin(u * 9.0 + p1 + t * 2.0) * (0.3 + t) + 0.014 * math.sin(u * 17.0 + p2 - t * 5.0) * (1.0 - 0.5 * t)
                tie = 0.03 * abs(math.sin(u * math.pi * 4.0)) * (1.0 - t) ** 3                 # it dips between the ties
                y = a[1] + (b[1] - a[1]) * u
                y = y + (foot - y) * t - sag * hang * (1.0 - t) * 0.4 - tie + (0.035 * math.sin(u * 7.0 + p3) if i == n - 1 else 0.0)
                row.append((a[0] + (b[0] - a[0]) * w + ox * off, y, a[2] + (b[2] - a[2]) * w + oz * off))
            grid.append(row)
        turn = (r.random(), r.random())
        uv = lambda i, k: (turn[0] + k / (n - 1.0) * ln / tile, turn[1] - i / (n - 1.0) * (a[1] - foot) / tile)
        mid = (a[0] + b[0]) * 0.5, (a[1] + foot) * 0.5, (a[2] + b[2]) * 0.5
        for s in (-60.0, 60.0):
            self.skin(m, grid, mat, (mid[0] + ox * s, mid[1], mid[2] + oz * s), uv)
        return grid

    # -- the muster ground -------------------------------------------------------------------------
    def board(self):
        """Where the gangs are counted, against the store's wall and under its eave: a plank wall with a peg for each hand that turned up."""
        rng, before = self.rng, self.rng.getstate()
        self.piece("MusterBoard", *BOARD, BOARD_YAW)
        frame, walls, props = self.m("Frame"), self.m("Walls"), self.m("Props")
        h, top = BOARD_HALF, BOARD_TOP
        for s in (-1, 1):
            z = s * (h + 0.09)
            g = self.gl(0.0, z)
            frame.log((0.0, g - 0.5, z), (0.0, BOARD_POST, z), 0.095, FRAME, sides=9, rings=5, wobble=0.012)
            for k in range(3):                                                              # packed with stones
                a = rng.uniform(1.8, 4.5)                                                   # on the side away from the wall
                self.m("Stone").stone((0.16 * math.cos(a), g + 0.01, z + 0.16 * math.sin(a)), (0.17, 0.12, 0.14))
            frame.box((0.04, 2.1, z - 0.04), (BOARD_BACK, 2.18, z + 0.04), 0, FRAME)          # what holds it to the wall
            self.solid("Post_%d" % (s + 1), (-0.1, g - 0.3, z - 0.09), (0.1, BOARD_POST, z + 0.09))
        y = 0.92
        for k, w in enumerate((0.27, 0.31, 0.24, 0.29, 0.27)):                             # five wide planks, the ends not flush
            a, b = -h - 0.03 + rng.uniform(-0.03, 0.02), h + 0.03 + rng.uniform(-0.02, 0.03)
            walls.box((-0.035 + (k % 2) * 0.006, y + 0.004, a), (0.012 + (k % 2) * 0.006, y + w - 0.004, b), 2, WOOD)
            y += w
        for z in (-0.62, 0.6):                                                             # battens on the back
            walls.box((0.018, 0.9, z - 0.05), (0.06, top - 0.02, z + 0.05), 1, FRAME)
        face, step = -0.036, 0.445
        for k in range(5):                                                                  # five gangs, one row of pegs each, some pulled
            z, row = 2.0 * step - k * step, 1.55 + rng.uniform(-0.01, 0.01)
            for i in range(4):
                pz = z + 0.135 - i * 0.09 + rng.uniform(-0.008, 0.008)
                if (k, i) in ((1, 3), (2, 2), (2, 3), (4, 0), (4, 1), (4, 3)):
                    props.box((face - 0.002, row - 0.013, pz - 0.013), (face + 0.004, row + 0.013, pz + 0.013), 0, TAR)
                    continue
                props.log((face + 0.01, row, pz), (face - 0.085, row + 0.018 + rng.uniform(-0.008, 0.008), pz), 0.014, TIP, sides=6, rings=2, wobble=0.0)
        props.box((face - 0.05, 0.985, -h + 0.1), (face, 1.02, h - 0.1), 2, WOOD)            # the ledge the pulled pegs lie on
        for k in range(7):
            z = rng.uniform(-h + 0.25, h - 0.25)
            props.log((face - 0.03 + rng.uniform(-0.008, 0.008), 1.034, z), (face - 0.024, 1.034, z + 0.09), 0.013, TIP, sides=6, rings=2, wobble=0.0)
        self.solid("Board", (-0.09, 0.9, -h), (0.06, top, h), block=0.05)
        self.anchor("musterBoard", -1.3, 0.0, 0.0, 90.0)
        self.end()
        rng.setstate(before)                                                                # the well and the house keep the draws they were approved with
        for _ in range(BOARD_DRAWS):
            rng.getrandbits(32)

    def well(self):
        """The workers' well: a round of fieldstones, a windlass between two posts, a small roof to keep the leaves out."""
        rng = self.rng
        self.piece("Well", *WELL)
        frame, stone, props, iron, rope = (self.m(n) for n in ("Frame", "Stone", "Props", "Iron", "Rope"))
        R, H, thick = WELL_R, WELL_H, 0.27
        courses = ((-0.25, 0.2), (0.2, 0.42), (0.42, 0.63), (0.63, H))
        for c, (y0, y1) in enumerate(courses):
            n, turn = 13 - (c % 2), rng.random()
            for k in range(n):
                a = 2.0 * math.pi * (k + turn) / n
                rad = R - thick * 0.5 + rng.uniform(-0.018, 0.018) + (0.02 if c == 3 else 0.0)
                out, along = (math.cos(a), 0.0, math.sin(a)), (-math.sin(a), 0.0, math.cos(a))
                half = (math.pi * rad / n + 0.035, (y1 - y0) * 0.5 + 0.008, thick * 0.5 + 0.02)
                stone.framed((out[0] * rad, (y0 + y1) * 0.5, out[2] * rad), along, (0.0, 1.0, 0.0), out, half, 0, RUBBLE, mode="stone", jitter=0.13)
        n = 14                                                                             # the dark shaft, and the water a little way down
        inner = R - thick + 0.012
        ringed = [[(inner * math.cos(2.0 * math.pi * k / n), y, inner * math.sin(2.0 * math.pi * k / n)) for k in range(n)] for y in (H - 0.12, 0.1)]
        m, base = stone, len(stone.verts)
        for row in ringed:
            m.verts.extend(to_blender(p) for p in row)
        for k in range(n):
            j = (k + 1) % n
            pts = [ringed[0][k], ringed[0][j], ringed[1][j], ringed[1][k]]
            self.quad(m, pts, [(0.02 * i, 0.1) for i in range(4)], TAR, away=tuple(9.0 * v if i != 1 else v for i, v in enumerate(pts[0])))
        del m.verts[base:base + 2 * n]
        for f in range(len(m.faces) - n, len(m.faces)):
            m.faces[f] = [i - 2 * n for i in m.faces[f]]
        for k in range(1, n - 1):
            self.quad(stone, [ringed[1][0], ringed[1][k], ringed[1][k + 1]], [(0.0, 0.02), (0.05, 0.02), (0.05, 0.06)], TAR)
        for k in range(8):                                                                 # the curb's box, as eight slabs round the shaft
            a = 45.0 * k
            t = math.radians(a)
            r = R - thick * 0.5
            self.turned("Curb_%d" % k, (r * math.cos(t), H * 0.5 - 0.1, r * math.sin(t)), (thick + 0.04, H + 0.2, 0.74), (0.0, -a, 0.0))
        self.solid("Shaft", (-0.62, -0.2, -0.62), (0.62, H - 0.1, 0.62), block=0.5)
        px = R + 0.11
        for s in (-1, 1):
            g = self.gl(s * px, 0.0)
            frame.log((s * px, g - 0.45, 0.0), (s * (px - 0.015), 2.62, 0.0), 0.085, FRAME, sides=9, rings=5, wobble=0.01)
            frame.box((s * px - 0.05, 2.3, -0.62), (s * px + 0.05, 2.39, 0.62), 2, FRAME)
            for d in (-1, 1):
                frame.beam((s * px, 1.92, 0.02 * d), (s * px, 2.32, d * 0.46), 0.06, 0.06, FRAME, up=(1.0, 0.0, 0.0))
            self.solid("Post_%d" % (s + 1), (s * px - 0.08, -0.2, -0.08), (s * px + 0.08, 2.62, 0.08), block=0.05)
        y = 1.55
        props.log((-px - 0.16, y, 0.0), (px + 0.2, y, 0.0), 0.095, FRAME, sides=9, rings=5, wobble=0.006)
        for k in range(10):                                                                # the rope wound on it
            x = -0.24 + k * 0.042
            rope.log((x, y, 0.0), (x + 0.036, y, 0.0), 0.117 + 0.008 * (k in (3, 4, 5)), ROPE, sides=9, rings=2, wobble=0.0)
        self.cord(rope, ((0.0, y - 0.02, 0.118), (0.0, 1.32, 0.125)), 0.015)
        x = px + 0.2                                                                       # the crank
        iron.log((x - 0.02, y, 0.0), (x + 0.1, y, 0.0), 0.02, IRON, sides=6, rings=2, wobble=0.0)
        iron.beam((x + 0.09, y, 0.0), (x + 0.09, y - 0.3, 0.13), 0.028, 0.03, IRON)
        props.log((x + 0.08, y - 0.3, 0.13), (x + 0.3, y - 0.3, 0.13), 0.022, TIP, sides=6, rings=2, wobble=0.0)
        self.bucket(0.0, 0.96, 0.125)
        self.bucket(-0.32, H + 0.02, -R + 0.13, 0.13, 0.24)
        self.mossy(lambda o: abs(o[2]) / 0.8 * 0.95, lambda: self.little_roof(px + 0.24, 2.9, 0.62, 0.8))
        self.anchor("well", 0.0, 0.0, 1.35, 180.0)
        self.end()

    def little_roof(self, half, peak, tan, length):
        for side in (-1, 1):
            self.slope("x", 0.0, peak, tan, side, -half, half, length, rafters=(-half + 0.15, 0.0, half - 0.15))
            self.pitched("Roof_%d" % (side + 1), "x", 0.0, peak, tan, side, -half, half, length)
        self.cap("x", 0.0, peak, tan, -half, half)

    def bucket(self, x, y, z, r=0.14, h=0.28):
        props, iron = self.m("Props"), self.m("Iron")
        self.lathe(props, (x, y, z), (0.0, 1.0, 0.0), [(0.0, 0.0), (0.0, r * 0.86), (h, r), (h, r - 0.02), (h * 0.7, r * 0.93 - 0.02), (h * 0.7, 0.0)], WOOD, 11, smooth=False)
        for t in (0.2, 0.8):
            iron.log((x, y + h * t - 0.011, z), (x, y + h * t + 0.011, z), r * (0.88 + 0.14 * t) + 0.004, IRON, sides=11, rings=2, wobble=0.0)
        top = (x, y + h + 0.13, z)
        for s in (-1, 1):
            iron.beam((x + s * r * 0.96, y + h - 0.03, z), (x + s * r * 0.5, y + h + 0.1, z), 0.011, 0.011, IRON)
            iron.beam((x + s * r * 0.5, y + h + 0.1, z), top, 0.011, 0.011, IRON)

    def trough_piece(self):
        """Half a trunk hollowed out, with a little water in it."""
        self.piece("WellTrough", *TROUGH, 4.0)
        m, n = self.m("Logs"), 9
        half, y, z = 0.85, 0.07, 0.0
        for x in (-half * 0.7, half * 0.7):
            m.box((x - 0.09, -0.12, z - 0.24), (x + 0.09, y + 0.04, z + 0.24), 2, FRAME)
        outer, inner = 0.27, 0.2
        arc = lambda r, x: [(x, y + 0.27 - r * math.sin(math.pi * k / (n - 1)) * (1.0 if r == outer else 0.92) + (0.08 if k in (0, n - 1) else 0.0), z - r * math.cos(math.pi * k / (n - 1))) for k in range(n)]
        self.skin(m, [arc(outer, -half + 2.0 * half * i / 4) for i in range(5)], LOG, (0.0, y + 0.3, z), lambda i, k: (i * half * 0.25, 0.05 + 0.1 * k * 0.5))
        self.skin(m, [arc(inner, -half + 0.12 + (2.0 * half - 0.24) * i / 2) for i in range(3)], FRAME, (0.0, y - 50.0, z), lambda i, k: (i * half * 0.5, 0.05 + 0.1 * k * 0.5))
        for s in (-1, 1):
            a, b, c = arc(outer, s * half), arc(inner, s * (half - 0.12)), arc(inner, s * half)
            self.skin(m, [a, c], WOOD, (0.0, y + 0.1, z), lambda i, k: (k * 0.05, 0.42 + 0.06 * i))
            self.quad(m, c, [(p[2] * 0.6, 0.1 + (p[1] - y) * 0.5) for p in c], FRAME, (0.0, y + 0.1, z))
            self.quad(m, b, [(p[2] * 0.6, 0.1 + (p[1] - y) * 0.5) for p in b], FRAME, (s * 9.0, y + 0.1, z))
            rim = [[(x, y + 0.352, z + s * outer), (x, y + 0.352, z + s * inner)] for x in (-half, 0.0, half)]
            self.skin(m, rim, WOOD, (0.0, -50.0, z), lambda i, k: (i * half * 0.5, 0.42 + 0.06 * k))
        m.box((-half + 0.13, y + 0.2, z - 0.19), (half - 0.13, y + 0.23, z + 0.19), 0, TAR)
        self.solid("Trough", (-half, -0.1, -0.27), (half, y + 0.36, 0.27), block=0.1)
        self.end()

    # -- the tailor's ------------------------------------------------------------------------------
    def house(self):
        """A freed worker's house: small, patched, tight. The west gable is the shop, the loft over the back is where he sleeps."""
        rng = self.rng
        self.piece("TailorHouse", *HOUSE, 0.0, FLOOR)
        walls, frame, stone, props, iron = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props", "Iron"))
        hx, hz = HALF
        T, foot, e = WALL, -0.75, 0.1
        lx, lz = hx - 0.05, hz - 0.05
        under = lambda z: PEAK - abs(z) * TAN - 0.03
        d0, d1 = DOOR
        b0, b1 = BACK_DOOR
        # the fieldstone sill
        for a, b, top in (((-hz - e), d0 - 0.08, SILL_STONE), (d0 - 0.08, d1 + 0.08, -0.03), (d1 + 0.08, hz + e, SILL_STONE)):
            self.footing((-hx - e, a), (-hx - e, b), (-1.0, 0.0), foot, top)
        for a, b, top in ((-hx - e, b0 - 0.08, SILL_STONE), (b0 - 0.08, b1 + 0.08, -0.03), (b1 + 0.08, hx + e, SILL_STONE)):
            self.footing((a, -hz - e), (b, -hz - e), (0.0, -1.0), foot, top)
        self.footing((-hx - e, hz + e), (hx + e, hz + e), (0.0, 1.0), foot, SILL_STONE)
        self.footing((hx + e, -hz - e), (hx + e, hz + e), (1.0, 0.0), foot, SILL_STONE)
        for name, lo, hi in (("Foot_W0", (-hx - e, -hz - e), (-hx + 0.24, d0 - 0.08)), ("Foot_W1", (-hx - e, d1 + 0.08), (-hx + 0.24, hz + e)),
                             ("Foot_S0", (-hx - e, -hz - e), (b0 - 0.08, -hz + 0.24)), ("Foot_S1", (b1 + 0.08, -hz - e), (hx + e, -hz + 0.24)),
                             ("Foot_N", (-hx - e, hz - 0.24), (hx + e, hz + e)), ("Foot_E", (hx - 0.24, -hz - e), (hx + e, hz + e))):
            self.solid(name, (lo[0], foot, lo[1]), (hi[0], SILL_STONE, hi[1]))
        # floor
        self.floorboards(-hx + 0.05, hx - 0.05, -hz + 0.05, hz - 0.05, along_x=False)
        self.dark_under(-hx + 0.1, hx - 0.1, -0.051, -hz + 0.1, hz - 0.1)
        self.walk("Floor_Walk", (-0.025, -0.1, -0.025), (hx * 2.0 + 0.05, 0.2, hz * 2.0 + 0.05))
        # frame
        self.timbers(hx, hz, T, (-hx + 0.12, -0.05, hx - 0.12), (-hx + 0.12, b1 + 0.2, 1.3, hx - 0.12), (-2.25,))
        for s in (-1, 1):
            x = s * (hx - 0.1)
            frame.box((x - 0.12, T - 0.2, -hz + 0.1), (x + 0.12, T, hz - 0.1), 2, FRAME)
            frame.box((x - 0.09, T, (0.62 if s < 0 else 0.0) - 0.08), (x + 0.09, under(0.62 if s < 0 else 0.1) - 0.1, (0.62 if s < 0 else 0.0) + 0.08), 1, FRAME)
            if s < 0:
                frame.box((x - 0.09, T, -0.7), (x + 0.09, under(0.62) - 0.1, -0.54), 1, FRAME)
            for t in (-1, 1):                                                              # round corner posts, as the camp's own houses have
                frame.log((s * (hx + 0.0), -0.3, t * (hz + 0.0)), (s * hx, T + 0.05, t * hz), 0.15, FRAME, sides=10, rings=6, wobble=0.014)
        frame.box((hx - 0.2, -0.02, -0.75), (hx, T - 0.2, -0.55), 1, FRAME)
        for z in (WINDOW[0] - 0.2, 0.75):                                                    # the shop front's own posts
            frame.box((-hx - 0.0, SILL_STONE, z - 0.08), (-hx + 0.2, T - 0.2, z + 0.08), 1, FRAME)
        # boards of uneven width, a few of them newer
        door = (d0, d1, -1.0, HEAD)
        window, hatch = (WINDOW[0], WINDOW[1], W_SILL, W_HEAD), (HATCH[0], HATCH[1], H_SILL, H_HEAD)
        back = (b0, b1, -1.0, HEAD)
        new = lambda *at: (lambda mid, y: TIP if any(abs(mid - a) < 0.075 for a in at) else WOOD)
        kw = {"thick": 0.04}
        y0 = SILL_STONE - 0.03
        self.planks(walls, False, -lx, -lz, lz, y0, under, (door, window, hatch), mat=new(-2.35), **kw)
        self.planks(walls, False, lx, -lz, lz, y0, under, (), mat=new(0.9), **kw)
        self.planks(walls, True, lz, -hx + 0.02, hx - 0.02, y0, T + 0.05, (), mat=new(-1.2, 1.9), **kw)
        self.planks(walls, True, -lz, -hx + 0.02, hx - 0.02, y0, T + 0.05, (back,), mat=new(0.4), **kw)
        self.trim(False, -lx, d0, d1, -0.02, HEAD, sill=False)
        self.trim(False, -lx, WINDOW[0], WINDOW[1], W_SILL, W_HEAD)
        self.trim(False, -lx, HATCH[0], HATCH[1], H_SILL, H_HEAD, w=0.07)
        self.trim(True, -lz, b0, b1, -0.02, HEAD, sill=False)
        self.patches()
        w = 0.09
        low = lambda h: (h[0], h[1], -0.75 if h[2] < 0 else h[2], h[3])
        self.wall_box("Wall_West", False, -hx + 0.06, w, -hz, hz, -0.75, T, (low(door), window))
        self.wall_box("Wall_East", False, hx - 0.06, w, -hz, hz, -0.75, T)
        self.wall_box("Wall_North", True, hz - 0.06, w, -hx, hx, -0.75, T + 0.1)
        self.wall_box("Wall_South", True, -hz + 0.06, w, -hx, hx, -0.75, T + 0.1, (low(back),))
        self.gable_box("GableW", -hx + 0.06, 0.07, 0.0, hz, T, under)
        self.gable_box("GableE", hx - 0.06, 0.07, 0.0, hz, T, under)
        self.leaf("Leaf_Door", (-hx + 0.12, 0.02, d1 - 0.0), -4.0, 0.98, HEAD - 0.05)
        self.leaf("Leaf_Back", (b1 + 0.02, 0.02, -hz + 0.13), -84.0, 0.98, HEAD - 0.05)
        self.mossy(lambda o: abs(o[2]) / (hz + 0.36), lambda: self.roof("Roof", hx, PEAK, TAN, hz + 0.36, 0.42, 9, pale=((4, 1.2, 1, 0.8),)))
        self.steps()
        self.front()
        self.loft()
        self.fireplace("Hearth", HEARTH[0], HEARTH[1], (-1.0, 0.0), 1.24, 0.6, (0.36, 0.06, 0.6, PEAK + 0.1))                         # cold: nobody lives here yet
        with self.drawing(DRAWS):
            self.rng.seed(31)
            self.shop()
        self.anchor("roomShop", -hx + 0.22, hx - 0.22, 0.0, LOFT - 0.25, -hz + 0.22, hz - 0.22)
        self.anchor("roomLoft", LOFT_X, hx - 0.22, LOFT, PEAK - 0.2, -hz + 0.4, hz - 0.4)
        self.anchor("doorShop", -hx - e, -hx + 0.21, 0.0, HEAD, d0, d1)
        self.anchor("doorBack", b0, b1, 0.0, HEAD, -hz - e, -hz + 0.21)
        self.anchor("window", -hx - e, -hx + 0.21, W_SILL, W_HEAD, WINDOW[0], WINDOW[1])
        mid = (WINDOW[0] + WINDOW[1]) * 0.5
        self.anchor("counterOutside", -hx - 1.45, self.gl(-hx - 1.45, mid), mid, 90.0)
        self.anchor("counterInside", -1.62, 0.0, mid, 270.0)
        self.anchor("loom", 0.2, 0.0, -1.62, 180.0)
        self.anchor("bed", 1.55, LOFT, -1.35, 0.0)
        z = HEARTH[1]
        self.split["TailorHouse"] = IN.piece(self._p["meshes"], [Room(-hx + 0.08, hx - 0.08, 0.0, 9.0, -lz, lz, roof=("x", 0.0, PEAK - 0.02, TAN))],
                                             hearths=[(HEARTH[0] - 0.64, HEARTH[0] + 0.06, 0.09, 1.34, z - 0.3, z + 0.3)], lime=[])
        self.end()

    def patches(self):
        """Short boards nailed over the worst gaps."""
        rng, hx, hz = self.rng, HALF[0], HALF[1]
        m = self.m("Walls")
        west = Frame((-hx + 0.012, 0.0, 0.0), -90.0)                                       # its x runs north, its z out of the wall
        for z, y, w, h, mat in ((0.86, 3.05, 0.17, 0.62, WOOD), (-1.15, 2.72, 0.2, 0.5, TIP), (-2.42, 0.62, 0.16, 0.55, WOOD), (2.4, 1.1, 0.15, 0.7, WOOD)):
            west.box(m, (z - w * 0.5, y, 0.0), (z + w * 0.5, y + h, 0.024), 1, mat)
        for x, y, w, h, mat in ((0.9, 0.55, 0.17, 0.6, WOOD), (2.3, 1.35, 0.7, 0.16, TIP), (-2.5, 1.2, 0.16, 0.6, WOOD)):
            m.box((x - w * 0.5, y, -hz - 0.012), (x + w * 0.5, y + h, -hz + 0.012), 1 if h > w else 0, mat)
        for x, y, w, h, mat in ((-1.9, 0.9, 0.8, 0.17, WOOD), (1.1, 1.5, 0.16, 0.6, TIP)):
            m.box((x - w * 0.5, y, hz - 0.012), (x + w * 0.5, y + h, hz + 0.012), 1 if h > w else 0, mat)
        for z, y, w, h in ((-1.4, 1.1, 0.17, 0.7), (0.5, 2.8, 0.7, 0.16)):
            m.box((hx - 0.012, y, z - w * 0.5), (hx + 0.012, y + h, z + w * 0.5), 1 if h > w else 2, WOOD)

    def steps(self):
        flat, rng = self.m("Steps"), self.rng
        hx, hz = HALF
        top = -0.12
        z0, z1 = DOOR[0] - 0.2, DOOR[1] + 0.18
        for a, b in ((z0, z0 + 0.8), (z0 + 0.82, z1)):
            flat.box((-hx - 0.86, -0.5, a), (-hx - 0.1, top + rng.uniform(-0.01, 0.0), b), 2, RUBBLE, mode="stone")
        self.walk("Step_Walk", (-hx - 0.46, top - 0.1, (z0 + z1) * 0.5), (0.78, 0.2, z1 - z0))
        self.solid("Step", (-hx - 0.86, -0.5, z0), (-hx - 0.1, top, z1))
        x0, x1 = BACK_DOOR[0] - 0.12, BACK_DOOR[1] + 0.12
        flat.box((x0, -0.5, -hz - 0.68), (x1, top, -hz - 0.1), 0, RUBBLE, mode="stone")
        self.walk("BackStep_Walk", ((x0 + x1) * 0.5, top - 0.1, -hz - 0.38), (x1 - x0, 0.2, 0.6))
        self.solid("BackStep", (x0, -0.5, -hz - 0.68), (x1, top, -hz - 0.1))

    def front(self):
        """The west gable: the counter let down on its struts, the awning propped over it, the hatch and the sign."""
        rng = self.rng
        hx = HALF[0]
        props, frame, iron = self.m("Props"), self.m("Frame"), self.m("Iron")
        f = Frame((-hx, 0.0, 0.0), -90.0)                                                  # x north, z out of the wall
        a, b, y, reach = WINDOW[0] - 0.06, WINDOW[1] + 0.06, W_SILL, 0.74
        for z0, z1 in props.rows(0.03, reach, 0.17):
            s = rng.uniform(-0.02, 0.02)
            f.box(props, (a + s, y - 0.05, z0 + 0.003), (b + s, y + rng.uniform(-0.004, 0.0), z1 - 0.003), 0, WOOD)
        for x in (a + 0.22, b - 0.22):
            f.box(props, (x - 0.04, y - 0.11, 0.04), (x + 0.04, y - 0.05, reach - 0.04), 2, FRAME)
            f.beam(props, (x, 0.2, 0.0), (x, y - 0.1, reach - 0.12), 0.055, 0.06, FRAME, up=f.ax)
            f.box(iron, (x - 0.02, y - 0.005, -0.02), (x + 0.02, y + 0.008, 0.2), 2, IRON, mode="iron")
        self.solid("Counter", (-hx - reach, y - 0.12, a), (-hx, y, b), block=0.05)
        self.solid("CounterStruts", (-hx - 0.4, -0.35, a + 0.18), (-hx, y - 0.12, b - 0.18), block=0.05)
        # the awning: the upper shutter, boards on two battens, held up by two poles
        y0, y1, out = 2.21, 1.98, 0.92
        drop = lambda d: y0 + (y1 - y0) * d / out
        for r0, r1 in props.rows(a - 0.1, b + 0.08, 0.17):
            ln = out + rng.uniform(-0.03, 0.03)
            f.beam(props, ((r0 + r1) * 0.5, drop(0.03) + 0.02, 0.03), ((r0 + r1) * 0.5, drop(ln) + 0.02, ln), r1 - r0 - 0.006, 0.028, WOOD if rng.random() < 0.85 else PALE, up=f.ay)
        for d in (0.22, 0.8):
            f.beam(props, (a - 0.05, drop(d) - 0.02, d), (b + 0.03, drop(d) - 0.02, d), 0.07, 0.045, FRAME, up=f.ay)
        for x in (a + 0.02, b - 0.04):
            props.log(f.pt(x, 1.06, 0.03), f.pt(x, drop(0.8) - 0.03, 0.8), 0.028, FRAME, sides=6, rings=3, wobble=0.004)
        t = math.degrees(math.atan((y0 - y1) / out))
        self.turned("Awning", (-hx - out * 0.5, (y0 + y1) * 0.5 + 0.01, (a + b) * 0.5), (out / math.cos(math.radians(t)), 0.06, b - a + 0.18), (0.0, 0.0, t))
        # the loft hatch and its small shutters
        for z, s in ((HATCH[0], -1), (HATCH[1], 1)):
            lo, hi = sorted((z + s * 0.09, z + s * 0.45))
            for r0, r1 in props.rows(lo, hi, 0.15):
                f.box(props, (r0 + 0.003, H_SILL - 0.02, 0.05), (r1 - 0.003, H_HEAD + 0.02, 0.076), 1, WOOD)
            for h in (H_SILL + 0.1, H_HEAD - 0.17):
                f.box(props, (lo + 0.02, h, 0.076), (hi - 0.02, h + 0.06, 0.096), 0, FRAME)
        # the sign: a pair of iron shears on an arm between the door and the window
        z, h = 0.75, 2.62                                                                  # its points stay over head height
        iron.beam(f.pt(z, h, 0.0), f.pt(z, h, 0.72), 0.026, 0.034, IRON)
        iron.beam(f.pt(z, h - 0.0, 0.42), f.pt(z, h + 0.2, 0.0), 0.02, 0.022, IRON)
        iron.box((-hx - 0.012, h - 0.1, z - 0.035), (-hx + 0.0, h + 0.26, z + 0.035), 1, IRON, mode="iron")
        g = f.sub((z, h - 0.36, 0.6))
        for s in (-1, 1):
            iron.log(g.pt(s * 0.08, 0.29, 0.0), g.pt(0.0, 0.36, 0.0), 0.007, IRON, sides=4, rings=2, wobble=0.0)
        self.shears(iron, g, 0.62)

    def loft(self):
        rng = self.rng
        hx, hz = HALF
        x0, x1, deck = LOFT_X, hx - 0.09, LOFT
        frame, beams = self.m("Frame"), self.m("Under")
        cut_x, cut_z = HEARTH[0] - 0.68, HEARTH[1] - 0.68                                  # the chimney breast's corner of the deck
        self.floorboards(x0, x1, -hz + 0.09, cut_z, top=deck, part="Deck", under=True)
        self.floorboards(x0, cut_x, cut_z, hz - 0.09, top=deck, part="Deck", under=True)
        beams.log((x0 + 0.13, deck - 0.165, -hz + 0.12), (x0 + 0.13, deck - 0.165, hz - 0.12), 0.115, FRAME, sides=10, rings=7, wobble=0.012)
        for x, z in ((1.05, hz - 0.12), (2.05, hz - 0.12), (2.95, 1.1)):
            beams.box((x - 0.05, deck - 0.18, -hz + 0.12), (x + 0.05, deck - 0.05, z), 2, FRAME)
        for z in (-hz + 0.25, hz - 0.25):                                                  # what carries the round beam
            frame.box((x0 + 0.03, 0.0, z - 0.08), (x0 + 0.23, deck - 0.26, z + 0.08), 1, FRAME)
            self.solid("LoftPost_%d" % int(z), (x0 + 0.03, 0.0, z - 0.08), (x0 + 0.23, deck - 0.26, z + 0.08), block=0.0)
        self.walk("Loft_Walk", ((x0 + x1) * 0.5, deck - 0.1, (-hz + 0.09 + cut_z) * 0.5), (x1 - x0, 0.2, cut_z + hz - 0.09))
        self.walk("Loft_Walk_N", ((x0 + cut_x) * 0.5, deck - 0.1, (cut_z + hz - 0.09) * 0.5), (cut_x - x0, 0.2, hz - 0.09 - cut_z))
        # the ladder: upright, as one that can be climbed must be
        m, x, half = self.m("Ladder"), x0 - 0.1, 0.23
        for s in (-1, 1):
            m.log((x, 0.0, LADDER_Z + s * half), (x, deck + 0.9, LADDER_Z + s * half), 0.036, FRAME, sides=7, rings=5, wobble=0.006)
        y = deck - 0.245
        while y > 0.1:
            m.log((x, y, LADDER_Z - half - 0.05), (x, y + rng.uniform(-0.003, 0.003), LADDER_Z + half + 0.05), 0.021, WOOD, sides=6, rings=2, wobble=0.0)
            y -= 0.245
        self._p["ladders"].append({"name": "LoftLadder", "mesh": "Ladder", "position": [x, 0.0, LADDER_Z], "yaw": 90.0, "height": deck, "half": half})
        # where he sleeps: a straw pallet under the south slope. A mesh of its own, so that a real bed can take its place
        hang, bx, bz = self.m("Hang"), 1.55, -1.55
        hang.framed((bx, deck + 0.07, bz), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.92, 0.07, 0.38), 0, CLOTH, mode="stone", jitter=0.05)
        hang.framed((bx - 0.24, deck + 0.155, bz + 0.01), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.66, 0.028, 0.42), 0, WOOL_GREY, mode="stone", jitter=0.05)
        hang.framed((bx + 0.7, deck + 0.18, bz), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.16, 0.05, 0.27), 0, LINEN, mode="stone", jitter=0.12)
        self.solid("Pallet", (bx - 0.92, deck, bz - 0.38), (bx + 0.92, deck + 0.14, bz + 0.38), block=0.0)

    def shop(self):
        rng = self.rng
        hx, hz = HALF
        furn, props, cloth, iron = self.m("Furniture"), self.m("Props"), self.m("Cloth"), self.m("Iron")
        # the cutting table under the window
        mid, tx, top = (WINDOW[0] + WINDOW[1]) * 0.5, -2.5, 0.84
        self.bench(furn, Frame((tx, 0.0, mid), 90.0), 1.2, 0.42, top)
        self.solid("CuttingTable", (tx - 0.42, 0.0, mid - 1.2), (tx + 0.42, top, mid + 1.2), block=0.05)
        for k, mat in enumerate((WOOL, WOOL_GREY)):
            self.folded(tx + 0.02, top + k * 0.062, mid - 0.78, 0.25, 0.19, 0.06, mat)
        # a length of cloth across the table, down over its edge
        rows = []
        for i, (x, y) in enumerate(((tx - 0.3, top + 0.012), (tx, top + 0.016), (tx + 0.3, top + 0.014), (tx + 0.425, top + 0.004), (tx + 0.45, top - 0.14), (tx + 0.46, top - 0.38))):
            rows.append([(x + (0.012 * math.sin(k * 2.1 + i) if i > 3 else 0.0), y + (0.0 if i > 3 else rng.uniform(0.0, 0.008)), mid - 0.3 + 0.62 * k / 6.0 + 0.03 * math.sin(i * 1.3)) for k in range(7)])
        for away in ((tx - 0.5, -30.0, mid), (tx + 0.4, 30.0, mid)):
            self.skin(cloth, rows, WOOL, away, lambda i, k: (0.3 + k * 0.07, 0.1 + i * 0.12))
        flat = Frame((tx + 0.08, top + 0.022, mid + 0.78))                                  # his shears, laid flat
        flat.ax, flat.ay, flat.az = (0.5, 0.0, 0.866), (0.866, 0.0, -0.5), (0.0, 1.0, 0.0)
        self.shears(iron, flat, 0.34)
        self.lamp("TailorLantern", (-2.25, WALL - 0.22, mid), (0.0, 0.0, 0.0), 0.1)
        self.loom(0.2, -hz + 0.36)
        # the wool and the finished cloth: shelves on the east wall, south of the hearth
        a, b, levels = -2.45, -0.75, (0.12, 0.62, 1.1, 1.56)
        self.shelving(furn, False, hx - 0.56, hx - 0.2, a, b, levels, 1.88, 0.0, (a + 0.05, (a + b) * 0.5, b - 0.05))
        self.solid("Shelf_Cloth", (hx - 0.58, 0.0, a), (hx - 0.18, 1.9, b), block=0.05)
        tones = (WOOL, WOOL_GREY, WOOL_GREY, WOOL, WOOL_GREY, RUST, WOOL, WOOL_GREY)
        k = 0
        for y in levels[:3]:
            z = a + 0.26
            while z < b - 0.15:
                for i in range(rng.choice((1, 2, 3))):
                    self.folded(hx - 0.38, y + 0.037 + i * 0.075, z, 0.14, 0.16, 0.072, tones[k % len(tones)])
                    k += 1
                z += 0.4
        for z in (a + 0.3, a + 0.75, b - 0.4):                                              # rolls on the top board
            cloth.log((hx - 0.53, 1.66, z), (hx - 0.22, 1.66, z), 0.065, tones[k % len(tones)], sides=9, rings=2, wobble=0.0)
            k += 1
        self.coat(-1.42, 2.22)
        for i, (x, z) in enumerate(((1.35, 2.2), (1.62, 2.28), (1.48, 2.02))):              # fleece in sacks, wood for the fire
            self.good("SM_Sack_02" if i % 2 else "SM_Sack_01", x, 0.0, z, 60.0 * i, 0.6)
        self.solid("Sacks", (1.1, 0.0, 1.85), (1.8, 0.5, 2.5), block=0.05)
        self.goods((("Seat_KitStool", -1.9, 0.0, -0.3, 250.0), ("SM_WickedBasket_01a", 1.32, 0.0, -2.2, 20.0), ("SM_WickedBasket_01a", 1.2, 0.0, -1.75, 75.0, 0.8),
                    ("Candle_Dish", 0.45, LOFT, -1.5, 0.0), ("Meal_Bowl", hx - 0.36, 1.137, b - 0.2, 0.0), ("Meal_Mug", hx - 0.42, 1.137, b - 0.42, 40.0),
                    ("SM_KettlePot_01", 2.2, 0.1, HEARTH[1] - 0.75, 30.0, 0.7)))
        # scraps and threads on the planks
        for x, z in ((-1.2, -1.5), (-0.95, -1.2), (-1.35, -1.0), (-0.7, -1.62), (-1.6, -1.25), (0.75, -1.5), (-1.0, 0.7)):
            t, s = rng.uniform(0.0, 6.28), rng.uniform(0.05, 0.1)
            cloth.framed((x, 0.009, z), (math.cos(t), 0.0, math.sin(t)), (0.0, 1.0, 0.0), (-math.sin(t), 0.0, math.cos(t)), (s, 0.006, s * 0.4), 0, rng.choice((WOOL, CLOTH, RUST)), mode="stone", jitter=0.4)
        for x, z in ((-0.45, -1.45), (0.55, -1.2), (-1.1, -0.7)):
            p, t, pts = [x, z], rng.uniform(0.0, 6.28), []
            for _ in range(7):
                pts.append((p[0], 0.008, p[1]))
                t += rng.uniform(-1.3, 1.3)
                p = [p[0] + 0.1 * math.cos(t), p[1] + 0.1 * math.sin(t)]
            self.cord(cloth, pts, 0.005, LINEN, 3)
        f = 0.005
        dm, bm = (DOOR[0] + DOOR[1]) * 0.5, (BACK_DOOR[0] + BACK_DOOR[1]) * 0.5
        self.mark(self.MUD, (-hx + 0.2, dm), (-hx + 1.5, dm - 0.1), 0.45, f)
        self.mark(self.LANE, (-1.6, 1.4), (bm, -hz + 0.35), 0.38, f + 0.001, (0.0, 2.2))
        self.mark(self.MARK_SOOT, (HEARTH[0] - 1.0, HEARTH[1] - 0.5), (HEARTH[0] - 1.0, HEARTH[1] + 0.5), 0.3, f + 0.002)

    def loom(self, x, z):
        """An upright loom against the wall, half a cloth woven on it."""
        furn, cloth, rng = self.m("Furniture"), self.m("Cloth"), self.rng
        half, top = 0.82, 1.92
        lean = lambda y: z - 0.16 * y / top                                                  # it leans on the wall
        for s in (-1, 1):
            furn.log((x + s * half, 0.0, lean(0.0)), (x + s * half, top, lean(top)), 0.058, FRAME, sides=8, rings=4, wobble=0.008)
            furn.box((x + s * half - 0.05, 0.0, z - 0.2), (x + s * half + 0.05, 0.09, z + 0.22), 2, FRAME)
        warp_y, cloth_y, foot_y = top - 0.1, 1.02, 0.42
        for y, r, over in ((warp_y, 0.055, 0.12), (0.3, 0.05, 0.1), (1.42, 0.022, 0.05)):
            furn.log((x - half - over, y, lean(y) + 0.075), (x + half + over, y, lean(y) + 0.075), r, FRAME, sides=8, rings=4, wobble=0.004)
        for k in range(9):                                                                  # the warp wound on the upper beam
            c = x - 0.56 + k * 0.125
            cloth.log((c, warp_y, lean(warp_y) + 0.075), (c + 0.118, warp_y, lean(warp_y) + 0.075), 0.064 + rng.uniform(0.0, 0.005), LINEN, sides=8, rings=2, wobble=0.0)
        z_at = lambda y: lean(y) + 0.14
        for k in range(30):                                                                 # threads
            c = x - 0.55 + k * 1.1 / 29.0
            g = c + (c - x) * 0.04
            pts = [(c - 0.0022, warp_y, z_at(warp_y)), (c + 0.0022, warp_y, z_at(warp_y)), (g + 0.0022, cloth_y - 0.01, z_at(cloth_y)), (g - 0.0022, cloth_y - 0.01, z_at(cloth_y))]
            self.quad(cloth, pts, [(0.0, 0.0), (0.01, 0.0), (0.01, 0.5), (0.0, 0.5)], LINEN, away=(c, 1.0, -30.0), both=True)
        rows, n = [], 7
        for i in range(6):
            y = cloth_y + (foot_y - cloth_y) * i / 5.0
            w = 0.575 - 0.03 * math.sin(math.pi * i / 5.0)
            rows.append([(x - w + 2.0 * w * k / (n - 1), y + (rng.uniform(-0.01, 0.01) if i in (0, 5) else 0.0), z_at(y) + 0.01 * math.sin(k * 1.7 + i)) for k in range(n)])
        for away in (-30.0, 30.0):
            self.skin(cloth, rows, WOOL, (x, 0.7, away), lambda i, k: (k * 0.13, 0.9 - i * 0.08))
        for k in range(5):                                                                  # weights on the last threads
            c = x - 0.44 + k * 0.22
            self.cord(cloth, ((c, foot_y, z_at(foot_y)), (c + 0.01, 0.2, z_at(0.2) + 0.02)), 0.005, LINEN, 3)
        self.solid("Loom", (x - half - 0.12, 0.0, z - 0.22), (x + half + 0.12, top, z + 0.22), block=0.05)

    def coat(self, x, z):
        """A finished coat on a post on crossed blocks."""
        props, cloth = self.m("Props"), self.m("Cloth")
        for a, b in (((x - 0.27, z), (x + 0.27, z)), ((x, z - 0.27), (x, z + 0.27))):
            props.box((min(a[0], b[0]) - (0.04 if a[0] == b[0] else 0.0), 0.0 if a[0] != b[0] else 0.0, min(a[1], b[1]) - (0.04 if a[1] == b[1] else 0.0)),
                      (max(a[0], b[0]) + (0.04 if a[0] == b[0] else 0.0), 0.075 if a[0] != b[0] else 0.074, max(a[1], b[1]) + (0.04 if a[1] == b[1] else 0.0)), 0 if a[0] != b[0] else 2, FRAME)
        props.log((x, 0.05, z), (x, 1.66, z), 0.034, FRAME, sides=7, rings=3, wobble=0.004)
        props.log((x - 0.2, 1.5, z), (x + 0.2, 1.5, z), 0.018, FRAME, sides=6, rings=2, wobble=0.0)
        shape = ((1.54, 0.06, 0.055), (1.5, 0.15, 0.08), (1.44, 0.215, 0.1), (1.25, 0.2, 0.115), (1.02, 0.18, 0.11), (0.78, 0.225, 0.135), (0.56, 0.255, 0.15))
        n, rows = 12, []
        for i, (y, a, b) in enumerate(shape):
            rows.append([(x + a * math.cos(2.0 * math.pi * k / n) * (1.0 + (0.07 * math.sin(k * 3.0) if i > 3 else 0.0)), y, z + b * math.sin(2.0 * math.pi * k / n)) for k in range(n)])
        self.skin(cloth, rows, WOOL, (x, 1.0, z), lambda i, k: (0.1 + k * 0.1, 0.9 - i * 0.13), closed=True)
        for s in (-1, 1):
            cloth.log((x + s * 0.2, 1.44, z), (x + s * 0.29, 0.92, z - 0.03), 0.058, WOOL, sides=8, rings=4, wobble=0.012, v=(0.1, 0.6))
        self.solid("CoatStand", (x - 0.2, 0.0, z - 0.15), (x + 0.2, 1.6, z + 0.15), block=0.05)

    # -- behind the house --------------------------------------------------------------------------
    def wash_tub(self):
        self.piece("Tub", *TUB, 12.0)
        r, h = 0.42, 0.62
        furn, iron = self.m("Furniture"), self.m("Iron")
        self.lathe(furn, (0.0, -0.04, 0.0), (0.0, 1.0, 0.0), [(0.0, 0.0), (0.0, r * 0.88), (h, r), (h, r - 0.03), (h * 0.72, r * 0.965 - 0.03), (h * 0.72, 0.0)], WOOD, 18, smooth=False, turns=6)
        for a in (0.08, 0.3, h - 0.09):
            k = r * (0.88 + 0.12 * a / h) + 0.006
            iron.log((0.0, a - 0.05, 0.0), (0.0, a - 0.02, 0.0), k, IRON, sides=18, rings=2, wobble=0.0)
        for s in (-1, 1):                                                                   # two staves longer than the rest: its handles
            furn.box((s * (r - 0.018) - 0.016, h - 0.1, -0.08), (s * (r - 0.018) + 0.016, h + 0.1, 0.08), 1, WOOD)
        cloth = self.m("Cloth")                                                             # a cloth left over the rim
        rows = []
        for i, (d, y) in enumerate(((-0.12, h - 0.2), (-0.03, h - 0.06), (0.005, h - 0.018), (0.04, h - 0.05), (0.062, h - 0.2), (0.085, h - 0.36))):
            rows.append([((r + d) * math.cos(t), y + 0.01 * math.sin(k * 2.0 + i), (r + d) * math.sin(t)) for k, t in enumerate(math.radians(215.0 + 9.0 * j) for j in range(6))])
        for y in (-30.0, 30.0):
            self.skin(cloth, rows, WOOL_GREY, (0.0, y, 0.0), lambda i, k: (k * 0.06, i * 0.1))
        self.solid("Tub", (-r * 0.9, -0.1, -r * 0.9), (r * 0.9, h - 0.04, r * 0.9), block=0.1)
        self.end()

    def frames(self, name, wx, z0, z1, tones):
        """Three posts and two rails, and two cloths tied out on them to dry."""
        rng = self.rng
        mid, half = (z0 + z1) * 0.5, (z1 - z0) * 0.5
        self.piece(name, wx, mid)
        wood, rope, cloth = self.m("Props"), self.m("Rope"), self.m("Cloth")
        posts = (-half, 0.0, half)
        tops = []
        for k, z in enumerate(posts):
            g = self.gl(0.0, z)
            self.pole(wood, (rng.uniform(-0.03, 0.03), g - 0.45, z), (rng.uniform(-0.04, 0.04), 2.05 + rng.uniform(-0.04, 0.05), z), 0.062, FRAME, rings=4)
            tops.append(g)
            self.solid("Post_%d" % k, (-0.07, g - 0.2, z - 0.07), (0.07, 2.05, z + 0.07))
        hi, lo = 1.9, 0.42
        for y in (hi, lo):
            self.pole(wood, (0.075, y + rng.uniform(-0.02, 0.02), -half - 0.14), (0.075, y + rng.uniform(-0.02, 0.02), half + 0.14), 0.036, FRAME, rings=5)
            for z in posts:
                rope.log((0.02, y - 0.05, z - 0.05), (0.08, y + 0.05, z + 0.05), 0.05, ROPE, sides=6, rings=2, wobble=0.0)
        for k, mat in enumerate(tones):
            a, b = posts[k] + 0.13, posts[k + 1] - 0.13
            top, foot = hi - 0.1, lo + 0.14 + rng.uniform(0.0, 0.12)
            grid = self.hanging(cloth, (0.08, top, a), (0.08, top - rng.uniform(0.0, 0.03), b), foot, mat, 11 * k + int(wx * 10.0))
            n = len(grid[0])
            for i in range(0, n, 2):                                                        # its ties
                for row, y in ((grid[0], hi), (grid[-1], lo)):
                    p = row[i]
                    rope.log(p, (0.075, y, p[2] + rng.uniform(-0.02, 0.02)), 0.007, ROPE, sides=4, rings=2, wobble=0.0, v=(0.0, 1.0))
            self.solid("Cloth_%d" % k, (0.03, lo - 0.03, a - 0.05), (0.13, hi + 0.03, b + 0.05), block=0.05)
        self.end()

    # -- the convoy shed ---------------------------------------------------------------------------
    def up(self, y):
        """A height of the world, in the piece's frame."""
        return y - self._w[1]

    def shed(self):
        """Where the Company's supply wagon waits for its next run: four stout posts, one roof, a back wall, half walls at the ends."""
        rng = self.rng
        self.piece("ConvoyShed", *SHED)
        frame, walls = self.m("Frame"), self.m("Walls")
        half, z0, z1 = SHED_X[-1], SHED_FRONT, SHED_BACK
        front = z0 - 0.45
        under = lambda z: self.up(SHED_TOP - (z - front) * SHED_TAN) - 0.13                   # the rafters' lower side
        for k, x in enumerate(SHED_X):
            for z, r in ((z0, 0.14), (z1, 0.115)):
                g, top = self.gl(x, z), under(z) - 0.2
                frame.log((x, g - 0.5, z), (x + rng.uniform(-0.015, 0.015), top + 0.03, z), r, LOG, sides=10, rings=6, wobble=0.014)
                self.solid("Post_%d%s" % (k, "F" if z < 0 else "B"), (x - r, g - 0.3, z - r), (x + r, top, z + r))
            frame.log((x, under(z0) - 0.09, front + 0.12), (x, under(z1) - 0.09, z1 + 0.3), 0.09, LOG, sides=9, rings=5, wobble=0.008)     # its end shows over the post
        for z, r in ((z0 + 0.2, 0.085), (z1 - 0.18, 0.075)):                                     # along the front and the back, housed behind the posts
            frame.log((-half - 0.22, under(z) - 0.2, z), (half + 0.22, under(z) - 0.2, z), r, LOG, sides=9, rings=8, wobble=0.012)
        for x, way in ((SHED_X[0], 1), (SHED_X[3], -1)):
            y = under(z0) - 0.22
            frame.beam((x + way * 0.08, y - 0.62, z0 + 0.12), (x + way * 0.68, y, z0 + 0.18), 0.09, 0.09, FRAME, up=(0.0, 0.0, 1.0))
        # the back wall, the lower half of both ends
        foot = min(self.gl(x, z) for x in (-half, 0.0, half) for z in (z0, z1)) - 0.12
        top = under(z1) - 0.16
        self.planks(walls, True, z1 + 0.13, -half - 0.08, half + 0.08, foot, top, thick=0.03, mat=lambda mid, y: PALE if abs(mid + 0.6) < 0.09 else WOOD, gone=(2.55,))
        for y in (self.gl(0.0, z1) + 0.45, top - 0.35):
            walls.box((-half, y - 0.045, z1 + 0.06), (half, y + 0.045, z1 + 0.115), 0, FRAME)
        self.solid("Wall_Back", (-half - 0.08, foot, z1 + 0.06), (half + 0.08, top, z1 + 0.16))
        for s in (-1, 1):
            x, g = s * (half + 0.16), self.gl(s * half, 0.0)
            self.planks(walls, False, x, z0 + 0.16, z1 + 0.12, foot, g + 1.2, thick=0.03)
            walls.box((x - 0.05, g + 1.17, z0 - 0.02), (x + 0.05, g + 1.23, z1 + 0.14), 2, FRAME)
            for z in (z0 + 0.7, z1 - 0.7):
                walls.box((x - s * 0.02 - 0.03 * (s > 0), foot, z - 0.04), (x - s * 0.02 + 0.03 * (s < 0), g + 1.15, z + 0.04), 1, FRAME)
            self.solid("Wall_%s" % ("E" if s > 0 else "W"), (x - 0.05, foot, z0 - 0.02), (x + 0.05, g + 1.23, z1 + 0.14))
        length, r = z1 + 0.22 - front, half + 0.42                                                # its low edge stops at the palisade's logs
        lay = lambda: self.slope("x", front, self.up(SHED_TOP), SHED_TAN, 1, -r, r, length, rafters=(-3.45, -2.75, -2.05, -0.65, 0.05, 0.75, 2.1, 2.75, 3.4), wide=(0.3, 0.44))
        self.mossy(lambda o: 0.45 + 0.55 * (o[2] - front) / length, lay, 0.2)
        self.pitched("Roof", "x", front, self.up(SHED_TOP), SHED_TAN, 1, -r, r, length)
        self.lamp("ShedLantern", (-2.35, under(z0 + 0.2) - 0.27, z0 + 0.2), (0.0, 0.0, 0.0), 0.36)
        self.litter(0.4, -0.1, 2.3, 1.15)
        self.litter(-2.9, 0.6, 1.0, 1.0)
        self.end()

    def wagon(self):
        """The supply wagon, loaded and roped, its wheels chocked and its drawbar on a block: it hasn't moved for weeks."""
        rng = self.rng
        self.piece("ConvoyWagon", *WAGON)
        wood, iron, cloth, rope = self.m("Props"), self.m("Iron"), self.m("Cloth"), self.m("Rope")
        L, W, bed, R = 1.72, 0.66, 0.84, 0.5
        ground = min(self.gl(x, z) for x in (-1.15, 1.15) for z in (-0.9, 0.9))
        y = lambda h: ground + h
        for z in (-0.4, 0.4):                                                                  # the long beams, the bolsters, the axles
            wood.box((-L + 0.05, y(bed - 0.13), z - 0.05), (L - 0.05, y(bed - 0.03), z + 0.05), 0, FRAME)
        for x in (-1.15, 1.15):
            wood.box((x - 0.07, y(R + 0.03), -W), (x + 0.07, y(bed - 0.13), W), 2, FRAME)
            wood.log((x, y(R), -W - 0.33), (x, y(R), W + 0.33), 0.052, FRAME, sides=7, rings=2, wobble=0.0)
            for s in (-1, 1):
                self.spoked(wood, iron, Frame((x, y(R), s * (W + 0.21)), 90.0, 0.0, rng.uniform(-2.0, 2.0)), R)
                chock = (x + (0.52 if x > 0 else -0.52), s * (W + 0.21))
                self.m("Stone").stone((chock[0], self.gl(*chock) + 0.08, chock[1]), (0.24, 0.22, 0.22))
        for r0, r1 in wood.rows(-W, W, 0.2):
            wood.box((-L, y(bed - 0.03), r0 + 0.003), (L, y(bed), r1 - 0.003), 0, WOOD)
        out = lambda h: W + 0.02 + h * 0.2                                                     # the sides lean out
        for s in (-1, 1):
            for h0, h1 in ((0.0, 0.25), (0.26, 0.52)):
                wood.beam((-L - 0.04 + rng.uniform(-0.03, 0.02), y(bed + (h0 + h1) * 0.5), s * out((h0 + h1) * 0.5)), (L + 0.04, y(bed + (h0 + h1) * 0.5), s * out((h0 + h1) * 0.5)), 0.03, h1 - h0, WOOD, up=(0.0, 1.0, s * 0.2))
            for x in (-1.5, -0.5, 0.5, 1.5):
                wood.beam((x, y(bed - 0.1), s * (out(-0.1) + 0.045)), (x, y(bed + 0.53), s * (out(0.53) + 0.045)), 0.07, 0.05, FRAME, up=(0.0, 0.2, s))
            wood.box((s * L - 0.02, y(bed), -W), (s * L + 0.02, y(bed + 0.27), W), 2, WOOD)
            wood.box((s * L - 0.02, y(bed + 0.28), -W - 0.05), (s * L + 0.02, y(bed + 0.4), W + 0.05), 2, WOOD)
            for z in (-0.4, 0.4):
                wood.box((s * (L + 0.035) - 0.02, y(bed - 0.05), z - 0.035), (s * (L + 0.035) + 0.02, y(bed + 0.37), z + 0.035), 1, FRAME)
        self.load(cloth, rope, y, bed, L, W)
        # the drawbar, laid on a sawn block
        rest = (-3.55, -0.2)
        g = self.gl(*rest)
        wood.log((rest[0], g - 0.06, rest[1]), (rest[0], g + 0.3, rest[1]), 0.19, LOG, sides=10, rings=3, wobble=0.01)
        a, b = (-1.1, y(R + 0.09), 0.0), (rest[0] - 0.12, g + 0.355, rest[1] - 0.01)
        wood.beam(a, b, 0.1, 0.1, FRAME)
        for s in (-1, 1):                                                                      # its two hounds, back to the axle
            wood.beam((a[0] - 0.02, a[1] - 0.02, s * 0.38), (a[0] + (b[0] - a[0]) * 0.36, a[1] + (b[1] - a[1]) * 0.36, (b[2] - a[2]) * 0.36 + s * 0.05), 0.07, 0.07, FRAME)
        iron.box((b[0] - 0.05, b[1] - 0.06, b[2] - 0.06), (b[0] + 0.06, b[1] + 0.06, b[2] + 0.06), 0, IRON, mode="iron")
        self.solid("Bed", (-L - 0.06, y(bed - 0.15), -W - 0.18), (L + 0.06, y(bed + 0.6), W + 0.18), block=0.05)
        self.solid("Load", (-L + 0.1, y(bed + 0.6), -W + 0.05), (L - 0.1, y(1.78), W - 0.05))
        for x in (-1.15, 1.15):
            self.solid("Wheels_%d" % (x > 0), (x - R, ground - 0.05, -W - 0.27), (x + R, y(bed - 0.15), W + 0.27), block=0.05)
        self.solid("Block", (rest[0] - 0.19, g - 0.1, rest[1] - 0.19), (rest[0] + 0.19, g + 0.4, rest[1] + 0.19), block=0.1)
        run, rise = math.hypot(a[0] - b[0], a[2] - b[2]), a[1] - b[1]
        self.solid("Drawbar", ((a[0] + b[0]) * 0.5 - run * 0.5, (a[1] + b[1]) * 0.5 - 0.06, (a[2] + b[2]) * 0.5 - 0.06),
                   ((a[0] + b[0]) * 0.5 + run * 0.5, (a[1] + b[1]) * 0.5 + 0.06, (a[2] + b[2]) * 0.5 + 0.06), (0.0, -math.degrees(math.atan2(a[2] - b[2], a[0] - b[0])), math.degrees(math.atan2(rise, run))), block=0.1)
        self.litter(0.0, 0.0, 1.9, 0.95)
        self.anchor("wagon", 0.0, y(0.0), -1.75, 0.0)
        self.end()

    def spoked(self, wood, iron, f, radius, n=12, spokes=10):
        """A cart wheel, its axle along the frame's x: felloes, an iron tyre, turned hub."""
        for k in range(n):
            a = 2.0 * math.pi * k / n
            d, t = (0.0, math.cos(a), math.sin(a)), (0.0, -math.sin(a), math.cos(a))
            wood.framed(f.pt(0.0, d[1] * (radius - 0.045), d[2] * (radius - 0.045)), f.vec(*t), f.vec(*d), f.ax, ((radius - 0.01) * math.tan(math.pi / n), 0.035, 0.032), 0, FRAME)
            iron.framed(f.pt(0.0, d[1] * (radius - 0.005), d[2] * (radius - 0.005)), f.vec(*t), f.vec(*d), f.ax, (radius * math.tan(math.pi / n), 0.006, 0.034), 0, IRON, mode="iron", skip=((1, 0),))
        for k in range(spokes):
            a = 2.0 * math.pi * (k + 0.5) / spokes
            wood.beam(f.pt(0.0, 0.05 * math.cos(a), 0.05 * math.sin(a)), f.pt(0.0, (radius - 0.07) * math.cos(a), (radius - 0.07) * math.sin(a)), 0.034, 0.045, WOOD, up=f.ax)
        wood.log(f.pt(-0.12, 0.0, 0.0), f.pt(0.12, 0.0, 0.0), 0.085, FRAME, sides=9, rings=3, wobble=0.0)

    def load(self, cloth, rope, y, bed, L, W):
        """The load under its cover: humps of sacks and crates, the cloth's edge over the wagon's sides, three ropes, the autumn's leaves."""
        rng = random.Random(12)
        nx, nz = 15, 13
        lx, lz = L + 0.07, W + 0.27
        humps = [(-1.05, -0.15, 0.62, 0.36), (-0.35, 0.2, 0.7, 0.3), (0.45, -0.1, 0.66, 0.42), (1.05, 0.12, 0.55, 0.3)]

        def height(u, v):
            """u, v from -1 to 1 over the load."""
            x, z = u * lx, v * W
            low = (1.0 - abs(u) ** 5) * (1.0 - abs(v) ** 4)
            h = 0.55 + 0.27 * low + max(k * math.exp(-((x - a) ** 2 + (z - b) ** 2) / (r * r)) for a, b, r, k in humps) * low
            return h + 0.018 * math.sin(x * 7.0 + z * 3.0) + 0.012 * math.sin(z * 13.0 - x * 4.0)
        grid = []
        for i in range(nx):
            u, row = -1.0 + 2.0 * i / (nx - 1), []
            for k in range(nz):
                w = -1.34 + 2.68 * k / (nz - 1)
                v = max(-1.0, min(1.0, w))
                over = abs(w) - 1.0
                if over <= 0.001:
                    row.append((u * lx, y(bed + height(u, v)), v * lz))
                else:                                                                          # it hangs over the side, more in some places
                    drop = over / 0.34 * (0.27 + 0.1 * math.sin(u * 5.0 + w) + 0.05 * math.sin(u * 13.0))
                    row.append((u * (lx + 0.03), y(bed + height(u, v) - drop), math.copysign(lz + 0.02 + 0.03 * math.sin(u * 11.0 + w * 2.0) * over / 0.34, w)))
            grid.append(row)
        for r, s in ((grid[0], -1), (grid[-1], 1)):                                              # tucked down at both ends
            for k, p in enumerate(r):
                r[k] = (p[0] + s * 0.03, p[1] - 0.16 + 0.04 * math.sin(k * 1.9), p[2])
        uv = lambda i, k: (0.2 + i * 0.16, 0.1 + k * 0.12)
        self.skin(cloth, grid, WOOL, (0.0, y(0.0), 0.0), uv)
        for s in (0, nz - 3):                                                                    # the hem's other side
            self.skin(cloth, [row[s:s + 3] for row in grid], WOOL, (0.0, y(bed + 0.4), -30.0 if s == 0 else 30.0), uv)
        for i in (3, 7, 11):
            pts = [(p[0] + 0.02 * math.sin(k), p[1] + 0.012, p[2] * 1.012) for k, p in enumerate(grid[i])]
            end = [(pts[0][0], y(bed - 0.1), -W - 0.06), *pts, (pts[-1][0], y(bed - 0.1), W + 0.06)]
            self.cord(rope, end, 0.014, sides=3)
        self.cord(rope, [(p[0], p[1] + 0.012, p[2]) for p in (grid[i][nz // 2] for i in range(nx))], 0.014, sides=3)
        for _ in range(26):                                                                       # dead leaves in its hollows
            i, k = rng.randrange(1, nx - 1), rng.randrange(3, nz - 3)
            p, q = grid[i][k], grid[i + 1][k + 1] if i + 1 < nx else grid[i][k]
            t = rng.random()
            c = [p[j] + (q[j] - p[j]) * t for j in range(3)]
            a, r = rng.uniform(0.0, 6.28), rng.uniform(0.028, 0.05)
            pts = [(c[0] + r * math.cos(a + b) * e, c[1] + 0.022 + 0.01 * (j % 2), c[2] + r * math.sin(a + b) * e) for j, (b, e) in enumerate(((0.0, 1.0), (1.2, 0.6), (3.14, 1.0), (4.7, 0.6)))]
            self.quad(cloth, pts, [(0.0, 0.0), (0.1, 0.0), (0.1, 0.1), (0.0, 0.1)], RUST, smooth=False)

    def bunk(self):
        """Where the carter slept beside the load: planks on two trestles, two sacks for a pillow, a blanket half off."""
        rng = self.rng
        self.piece("CarterBunk", *BUNK)
        furn, cloth = self.m("Furniture"), self.m("Cloth")
        hx, hz = 0.95, 0.4
        g = max(self.gl(x, z) for x in (-hx, hx) for z in (-hz, hz))
        top = g + 0.44
        for x in (-hx + 0.18, hx - 0.18):
            for s in (-1, 1):
                furn.beam((x, self.gl(x, s * 0.34) - 0.05, s * 0.36), (x, top - 0.05, s * 0.3), 0.07, 0.07, FRAME, up=(1.0, 0.0, 0.0))
            furn.box((x - 0.04, top - 0.11, -hz + 0.02), (x + 0.04, top - 0.04, hz - 0.02), 2, FRAME)
        for z0, z1 in furn.rows(-hz, hz, 0.2):
            furn.box((-hx + rng.uniform(-0.03, 0.02), top - 0.04, z0 + 0.003), (hx + rng.uniform(-0.02, 0.03), top - rng.uniform(0.0, 0.004), z1 - 0.003), 0, WOOD)
        self.sack(self.m("Sacks"), -0.58, top, 0.03, 84.0, True)
        self.sack(self.m("Sacks"), -0.62, top + 0.17, 0.0, 95.0, True)
        rows = []
        for i, (z, y) in enumerate(((0.26, 0.025), (0.08, 0.04), (-0.12, 0.03), (-0.34, 0.032), (-hz - 0.012, 0.005), (-hz - 0.035, -0.13), (-hz - 0.03, -0.27))):
            rows.append([(-0.22 + 0.86 * k / 8.0 + 0.05 * math.sin(i * 1.4) + 0.05 * i * (k / 8.0 - 0.4), top + y + (0.016 * math.sin(k * 1.9 + i * 0.8) if i < 4 else 0.03 * math.sin(k * 0.9) * (i - 4)), z + 0.015 * math.sin(k * 2.3) * (i > 4)) for k in range(9)])
        for away in ((0.2, top - 30.0, 25.0), (0.2, top + 30.0, 25.0)):
            self.skin(cloth, rows, WOOL_GREY, away, lambda i, k: (k * 0.09, i * 0.13))
        self.solid("Bunk", (-hx, g - 0.1, -hz), (hx, top, hz), block=0.05)
        self.anchor("bunk", 0.1, top, 0.0, 180.0)
        self.end()

    def shed_goods(self):
        """What the last convoy left to be carried in: three crates, two casks."""
        self.piece("ShedCrates", *CRATES)
        furn, rope = self.m("Furniture"), self.m("Rope")
        for k, (x, y, z, yaw, w, d, h) in enumerate(((0.05, 0.0, -0.42, 8.0, 0.76, 0.72, 0.66), (0.02, 0.0, 0.45, -5.0, 0.72, 0.7, 0.62), (0.04, 0.655, -0.36, 15.0, 0.64, 0.6, 0.52))):
            low = min(self.gl(x, z), self.gl(x, z - 0.3)) - 0.01 if k < 2 else self.gl(0.05, -0.72) - 0.01
            self.packing(furn, x, low + y, z, yaw, w, d, h, "Crate_%d" % k, brace=k == 0)
            f = Frame((x, low + y, z), yaw)
            for side in ((-1,) if k != 1 else (1,)):                                              # a rope handle on the side that is seen
                q = side * (d * 0.5 + 0.012)
                self.cord(rope, [f.pt(0.11 * math.cos(math.pi * i / 6.0), h * 0.62 - 0.09 * math.sin(math.pi * i / 6.0), q + side * 0.02 * math.sin(math.pi * i / 6.0)) for i in range(7)], 0.013)
        self.end()
        self.piece("ShedCasks", *CASKS)
        for k, (x, z) in enumerate(((0.03, -0.35), (-0.04, 0.37))):
            self.standing(self.m("Furniture"), x, z, self.gl(x, z) - 0.02, 0.31, 0.88, "Cask_%d" % k)
        self.end()

    # -- the fort's foot ---------------------------------------------------------------------------
    def rock_pieces(self):
        """Kit rocks and low plants: no mesh here, only where each prefab lies in its piece."""
        for name in dict.fromkeys(r[0] for r in ROCKS):
            mine = [r for r in ROCKS if r[0] == name]
            mid = [sum(r[2][k] for r in mine) / len(mine) for k in (0, 2)]
            self.piece(name, round(mid[0], 1), round(mid[1], 1), 0.0, 0.0)
            o = self._p["position"]
            self._p["rocks"] = [{"kit": kit, "position": [round(at[k] - o[k], 3) for k in range(3)], "rotation": list(turn), "scale": list(scale)} for _, kit, at, turn, scale in mine]
            self.end()
        for name, kit, x, z, yaw, scale in PLANTS:
            piece = self.pieces[name]
            o, half = piece["position"], math.radians(yaw) * 0.5
            piece.setdefault("plants", []).append({"kit": kit, "position": [round(x - o[0], 3), round(self.g.at(x, z) - o[1] - 0.03, 3), round(z - o[2], 3)],
                                                   "rotation": [0.0, round(math.sin(half), 5), 0.0, round(math.cos(half), 5)], "scale": [scale] * 3})

    def dead_wood(self):
        """A trunk that came down with the rocks, bleached, and the stump of a tree that stood here before the fort did."""
        rng = random.Random(8)
        self.piece("DeadTrunk", *TRUNK)
        wood = self.m("Logs")
        a, b = (-1.35, self.gl(-1.35, -0.45) + 0.13, -0.45), (1.3, self.gl(1.3, 0.35) + 0.42, 0.35)
        wood.log(a, b, 0.2, PALE, sides=10, rings=8, wobble=0.03)
        d = norm([b[k] - a[k] for k in range(3)])
        for end, s in ((a, -1), (b, 1)):                                                            # torn, not sawn
            for k in range(6):
                t = 2.0 * math.pi * k / 6 + rng.uniform(-0.3, 0.3)
                r = rng.uniform(0.07, 0.14)
                p = (end[0] - d[2] * r * math.cos(t), end[1] + r * math.sin(t), end[2] + d[0] * r * math.cos(t))
                wood.beam([p[j] - d[j] * s * 0.12 for j in range(3)], [p[j] + d[j] * s * rng.uniform(0.06, 0.26) for j in range(3)], 0.05, 0.06, PALE, up=(0.0, 1.0, 0.1))
        for t, reach, side in ((0.3, 0.3, 1), (0.62, 0.42, -1)):                                      # two broken branches
            p = [a[j] + (b[j] - a[j]) * t for j in range(3)]
            wood.log(p, (p[0] + 0.12, p[1] + reach * 0.75, p[2] + side * reach * 0.7), 0.045, PALE, sides=6, rings=3, wobble=0.01)
        c = (0.15, 0.95)                                                                               # the length broken off it
        wood.log((c[0] - 0.75, self.gl(c[0] - 0.75, c[1]) + 0.08, c[1] + 0.12), (c[0] + 0.7, self.gl(c[0] + 0.7, c[1]) + 0.09, c[1] - 0.1), 0.125, PALE, sides=9, rings=5, wobble=0.02)
        yaw = math.degrees(math.atan2(b[2] - a[2], b[0] - a[0]))
        ln = math.dist(a, b)
        self.solid("Trunk", (-ln * 0.5, (a[1] + b[1]) * 0.5 - 0.17, (a[2] + b[2]) * 0.5 - 0.17), (ln * 0.5, (a[1] + b[1]) * 0.5 + 0.17, (a[2] + b[2]) * 0.5 + 0.17),
                   (0.0, -yaw, math.degrees(math.asin((b[1] - a[1]) / ln))), block=0.1)
        g = self.gl(*c)
        self.solid("Broken", (c[0] - 0.75, g - 0.05, c[1] - 0.12), (c[0] + 0.72, g + 0.2, c[1] + 0.12), (0.0, 8.0, 0.0), block=0.1)
        self.end()
        self.piece("OldStump", *STUMP)
        wood, n, top = self.m("Logs"), 14, 0.48
        phase = [rng.uniform(-0.25, 0.25) for _ in range(5)]

        def ring(y, r, flare):
            row = []
            for k in range(n):
                t = 2.0 * math.pi * k / n
                root = max(0.0, math.cos(5.0 * t + phase[0])) ** 2
                q = r + flare * root
                x, z = q * math.cos(t), q * math.sin(t)
                row.append((x, (self.gl(x, z) - 0.08 if y is None else y + 0.02 * math.sin(3.0 * t)), z))
            return row
        g = self.gl(0.0, 0.0)
        self.skin(wood, [ring(None, 0.36, 0.3), ring(g + 0.12, 0.3, 0.13), ring(g + 0.28, 0.265, 0.05), ring(g + top, 0.25, 0.02)], PALE, (0.0, g + 0.2, 0.0), lambda i, k: (i * 0.09, 0.05 + 0.9 * abs(2.0 * k / n - 1.0) * 0.4), closed=True)
        rim = ring(g + top, 0.25, 0.02)
        for k in range(n):
            m = (0.0, g + top - 0.025, 0.0)
            self.quad(wood, [rim[k], rim[(k + 1) % n], m], [(p[0] * 0.5 + 0.5, p[2] * 0.3 + 0.35) for p in (rim[k], rim[(k + 1) % n], m)], WOOD, smooth=False)
        self.solid("Stump", (-0.27, g - 0.1, -0.27), (0.27, g + top, 0.27), block=0.1)
        self.end()


# farm_lib's run reads its own folder and slots: point both at this script's
run.__globals__["_HERE"] = _HERE
run.__globals__["slots"] = slots
run(Yard, "CompanyYard", __file__)
