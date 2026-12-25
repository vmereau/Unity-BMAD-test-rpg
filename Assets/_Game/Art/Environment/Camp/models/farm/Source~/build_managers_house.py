"""Area 1 farm, the manager's house: Reeve Pell's shingled house on the farm track (a hall where the tithe is written up, a chamber)
and the canteen's kitchen garden behind it.

Run in Blender (5.x):  blender -b -P build_managers_house.py [-- <another output folder>]

Reads   farm_ground.json (Tools/World/Capture Farm Ground).
Writes  ../ManagersHouse.fbx, ../ManagersHouse.json, ManagersHouse.blend. This script is the source of every size
(MANAGERS_HOUSE_CONCEPTS.md -> Build brief).
"""
import math
import os
import runpy

_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "farm_lib.py"), run_name="farm_lib")
globals().update({k: v for k, v in _LIB.items() if not k.startswith("__")})

# --- Build brief: the house's frame (+z is east, to the track; +x is south), y above its floor -----
HOUSE = (-22.0, -62.0, 90.0, 0.86)    # world x, z, yaw, floor: one easy step over the ground (0.62)
HALF = (4.5, 3.0)
WALL, PEAK, TAN = 2.9, 4.76, 0.62
PLINTH = 0.42
HEAD = 2.15
DOOR = (-2.55, -1.45)
PART = 1.6                            # the chamber's partition
PART_DOOR = (0.95, 2.0)
WINDOWS_FRONT = ((-3.95, -3.2), (0.1, 0.95))
WINDOW_BACK = (-1.5, -0.7)
WINDOW_SOUTH = (0.35, 1.1)
SILL, LINTEL = 1.12, 1.92
HEARTH = (PART - 0.15, -0.95)
DRAWS = 30
# the kitchen garden, world: layout's field-garden
GARDEN = (-31.0, -66.0)
GARDEN_HALF = (5.0, 6.0)
GATE = (-0.65, 0.65)                  # in its south fence


class House(Farm):
    SEED = 73

    def build(self):
        self.plot("farm-manager-house", HOUSE[0], HOUSE[1])
        self.plot("field-garden", *GARDEN)
        self.house()
        self.outside()
        self.garden()

    def at(self, x, z):
        t = math.radians(HOUSE[2])
        return HOUSE[0] + x * math.cos(t) + z * math.sin(t), HOUSE[1] - x * math.sin(t) + z * math.cos(t)

    def house(self):
        rng = self.rng
        self.piece("ManagersHouse", HOUSE[0], HOUSE[1], HOUSE[2], HOUSE[3])
        walls, frame, stone, props = (self.m(n) for n in ("Walls", "Frame", "Stone", "Props"))
        hx, hz = HALF
        T, line, foot, e = WALL, hz - 0.05, -0.6, 0.1
        under = lambda z: PEAK - abs(z) * TAN - 0.03
        d0, d1 = DOOR
        for a, b in ((-hx - e, d0 - 0.08), (d1 + 0.08, hx + e)):
            self.footing((a, hz + e), (b, hz + e), (0.0, 1.0), foot, PLINTH)
        self.footing((d0 - 0.08, hz + e), (d1 + 0.08, hz + e), (0.0, 1.0), foot, -0.03)
        self.footing((-hx - e, -hz - e), (hx + e, -hz - e), (0.0, -1.0), foot, PLINTH)
        for s in (-1, 1):
            self.footing((s * (hx + e), -hz - e), (s * (hx + e), hz + e), (float(s), 0.0), foot, PLINTH)
        self.floorboards(-hx + 0.05, hx - 0.05, -hz + 0.05, hz - 0.05)
        self.dark_under(-hx + 0.1, hx - 0.1, -0.051, -hz + 0.1, hz - 0.1)
        self.walk("Floor_Walk", (0.0, -0.1, 0.05), (hx * 2.0, 0.2, hz * 2.0 + 0.1))
        front, back, ends = (-hx + 0.12, d0 - 0.21, d1 + 0.21, PART, hx - 0.12), (-hx + 0.12, -1.9, PART, hx - 0.12), (-0.05,)
        self.timbers(hx, hz, T, front, back, (-1.7, PART))
        for s in (-1, 1):                                                                 # squared posts and rails in the gable walls
            x = s * (hx - 0.1)
            frame.box((x - 0.12, T - 0.2, -hz + 0.1), (x + 0.12, T, hz - 0.1), 2, FRAME)
            for z in ends:
                frame.box((x - 0.12, -0.02, z - 0.11), (x + 0.12, T - 0.2, z + 0.11), 1, FRAME)
            frame.box((x - 0.1, T, -0.1), (x + 0.1, PEAK - 0.2, 0.1), 1, FRAME)
            y0, y1 = PLINTH, T - 0.2
            for t in (-1, 1):                                                             # braces down to the sill
                frame.beam((s * (hx + 0.0), y1 - 0.05, t * (hz - 0.28)), (s * (hx + 0.0), y0 + 0.08, t * 1.35), 0.07, 0.15, FRAME, up=(float(s), 0.0, 0.0))
                frame.beam((s * (hx + 0.0), T + 0.08, t * (hz - 0.85)), (s * (hx + 0.0), PEAK - 0.62, t * 0.12), 0.07, 0.13, FRAME, up=(float(s), 0.0, 0.0))
        for z, a, b in ((1, hx - 0.25, PART + 1.45), (1, -hx + 0.25, d0 - 0.36), (-1, -hx + 0.25, -2.0), (-1, hx - 0.25, PART + 0.15)):
            if z > 0 and a < 0:
                continue                                                                  # the desk's window is there
            frame.beam((a, T - 0.25, z * (hz - 0.0)), (b, PLINTH + 0.08, z * (hz - 0.0)), 0.07, 0.15, FRAME, up=(0.0, 0.0, float(z)))
        door = (d0, d1, -1.0, HEAD)
        fronts = [door] + [(a, b, SILL, LINTEL) for a, b in WINDOWS_FRONT]
        backs = [(WINDOW_BACK[0], WINDOW_BACK[1], SILL, LINTEL)]
        south = [(WINDOW_SOUTH[0], WINDOW_SOUTH[1], SILL, LINTEL)]
        kw = {"thick": 0.04}
        self.planks(walls, True, line, -hx + 0.02, hx - 0.02, PLINTH - 0.03, T + 0.05, tuple(fronts), **kw)
        self.planks(walls, True, -line, -hx + 0.02, hx - 0.02, PLINTH - 0.03, T + 0.05, tuple(backs), **kw)
        self.planks(walls, False, -hx + 0.05, -hz + 0.05, hz - 0.05, PLINTH - 0.03, under, (), **kw)
        self.planks(walls, False, hx - 0.05, -hz + 0.05, hz - 0.05, PLINTH - 0.03, under, tuple(south), **kw)
        room = (PART_DOOR[0], PART_DOOR[1], 0.0, HEAD)
        self.planks(walls, False, PART, -hz + 0.1, hz - 0.1, 0.0, under, (room,), **kw)
        self.trim(True, line, d0, d1, -0.02, HEAD, sill=False)
        self.trim(False, PART, PART_DOOR[0], PART_DOOR[1], 0.0, HEAD, thick=0.14, sill=False)
        for k, (a, b) in enumerate(WINDOWS_FRONT):
            self.trim(True, line, a, b, SILL, LINTEL)
            self.shutter(a if k == 0 else b, SILL - 0.02, LINTEL + 0.02, hz + 0.03, 0.36 if k == 0 else b - a, -1.0 if k == 0 else 1.0)
        self.trim(True, -line, WINDOW_BACK[0], WINDOW_BACK[1], SILL, LINTEL)
        self.shutter(WINDOW_BACK[1], SILL - 0.02, LINTEL + 0.02, -hz - 0.03, 0.8, 1.0, -1.0)
        self.trim(False, hx - 0.05, WINDOW_SOUTH[0], WINDOW_SOUTH[1], SILL, LINTEL)
        f = Frame((hx + 0.03, 0.0, WINDOW_SOUTH[1] + 0.1), 90.0)                           # its shutter, folded back on the gable
        for k in range(5):
            f.box(props, (-0.75 + k * 0.15 + 0.003, SILL - 0.02, 0.0), (-0.75 + (k + 1) * 0.15 - 0.003, LINTEL + 0.02, 0.03), 1, WOOD)
        for y in (SILL + 0.1, LINTEL - 0.18):
            f.box(props, (-0.73, y, 0.03), (-0.02, y + 0.07, 0.05), 0, FRAME)
        for a, b in WINDOWS_FRONT + (WINDOW_BACK,):                                         # two bars in each: a counting house
            z = line if (a, b) != WINDOW_BACK else -line
            for t in (0.33, 0.67):
                props.box((a + (b - a) * t - 0.02, SILL, z - 0.02), (a + (b - a) * t + 0.02, LINTEL, z + 0.02), 1, FRAME)
        for t in (0.33, 0.67):
            z = WINDOW_SOUTH[0] + (WINDOW_SOUTH[1] - WINDOW_SOUTH[0]) * t
            props.box((hx - 0.07, SILL, z - 0.02), (hx - 0.03, LINTEL, z + 0.02), 1, FRAME)
        self.leaf("Leaf_Door", (d1 - 0.02, 0.02, line - 0.1), 90.0, 1.06, HEAD - 0.05)
        self.leaf("Leaf_Chamber", (PART + 0.1, 0.02, PART_DOOR[0] - 0.03), 90.0, 1.04, HEAD - 0.05)
        w = 0.09
        self.wall_box("Wall_Front", True, line, w, -hx, hx, -0.5, T + 0.1, tuple((a, b, -0.5 if y0 < 0 else y0, y1) for a, b, y0, y1 in fronts))
        self.wall_box("Wall_Back", True, -line, w, -hx, hx, -0.5, T + 0.1, tuple(backs))
        self.wall_box("Wall_North", False, -hx + 0.06, w, -hz, hz, -0.5, T)
        self.wall_box("Wall_South", False, hx - 0.06, w, -hz, hz, -0.5, T, tuple(south))
        self.wall_box("Wall_Room", False, PART, 0.07, -hz, hz, -0.1, T, (room,))
        for tag, x in (("N", -hx + 0.06), ("M", PART), ("S", hx - 0.06)):
            self.gable_box("Gable" + tag, x, 0.07, 0.0, hz, T, under)
        for k, (a, b) in enumerate(((-hx, d0 - 0.08), (d1 + 0.08, hx))):
            self.solid("Foot_%d" % k, (a, foot, hz - 0.24), (b, PLINTH, hz + e))
        self.solid("Foot_Back", (-hx, foot, -hz - e), (hx, PLINTH, -hz + 0.24))
        for s in (-1, 1):
            self.solid("FootEnd_%d" % (s + 1), (s * (hx + e), foot, -hz), (s * (hx - 0.24), PLINTH, hz))
        self.roof("Roof", hx, PEAK, TAN, hz + 0.5, 0.45, 11, pale=((3, 2.4, 1, 1.2), (6, -0.6, 1, 0.8)))
        # the porch: a shingled hood on two posts over a flat stone, one more stone to step up by
        zp, ze = 4.2, 4.55
        hood = lambda z: 2.62 - (z - 3.2) * 0.24
        for k, x in enumerate((d0 - 0.4, d1 + 0.4)):
            g = self.gl(x, zp)
            stone.stone((x, g + 0.02, zp), (0.36, 0.16, 0.36), yaw=rng.uniform(-0.3, 0.3))
            frame.box((x - 0.085, g + 0.03, zp - 0.085), (x + 0.085, hood(zp) - 0.14, zp + 0.085), 1, FRAME)
            frame.box((x - 0.06, hood(zp) - 0.3, hz - 0.02), (x + 0.06, hood(zp) - 0.16, zp + 0.02), 2, FRAME)
            frame.beam((x, hood(zp) - 0.75, hz + 0.03), (x, hood(zp) - 0.28, hz + 0.6), 0.08, 0.09, FRAME, up=(1.0, 0.0, 0.0))
            self.solid("PorchPost_%d" % k, (x - 0.09, -0.3, zp - 0.09), (x + 0.09, hood(zp) - 0.14, zp + 0.09), block=0.05)
        frame.box((d0 - 0.62, hood(zp) - 0.15, zp - 0.08), (d1 + 0.62, hood(zp) - 0.02, zp + 0.08), 0, FRAME)
        self.slope("x", 3.2, 2.66, 0.24, 1, d0 - 0.75, d1 + 0.75, ze - 3.2, rafters=(d0 - 0.4, (d0 + d1) * 0.5, d1 + 0.4))
        self.pitched("Roof_Porch", "x", 3.2, 2.66, 0.24, 1, d0 - 0.75, d1 + 0.75, ze - 3.2)
        flat = self.m("Steps")
        for x0, x1 in ((d0 - 0.22, d0 + 0.5), (d0 + 0.52, d1 + 0.24)):
            flat.box((x0, -0.32, hz + 0.1), (x1, -0.115 + rng.uniform(-0.008, 0.008), hz + 1.05), 0, RUBBLE, mode="stone")
        self.walk("Step_Walk", ((d0 + d1) * 0.5, -0.215, hz + 0.575), (d1 - d0 + 0.46, 0.2, 0.95))
        self.solid("Step", (d0 - 0.22, -0.4, hz + 0.1), (d1 + 0.24, -0.115, hz + 1.05))
        self.bracket("PorchLantern", d1 + 0.34, 1.98, hz + 0.02, 0.0, 1.0, reach=0.3)
        self.fireplace("Hearth", HEARTH[0], HEARTH[1], (-1.0, 0.0), 1.5, 0.6, (0.42, 0.06, 0.62, PEAK + 0.62), light="HearthLight", fire=True)
        with self.drawing(DRAWS):
            self.rng.seed(75)
            self.rooms()
        self.anchor("roomHall", -hx + 0.22, PART - 0.08, 0.0, T, -hz + 0.22, hz - 0.22)
        self.anchor("roomChamber", PART + 0.08, hx - 0.22, 0.0, T, -hz + 0.22, hz - 0.22)
        self.anchor("doorHouse", d0, d1, 0.0, HEAD, hz - 0.21, hz + 0.1)
        self.anchor("doorChamber", PART - 0.05, PART + 0.05, 0.0, HEAD, PART_DOOR[0], PART_DOOR[1])
        self.anchor("porchSteps", (d0 + d1) * 0.5, -0.25, hz + 2.2, 180.0)
        self.split["ManagersHouse"] = IN.piece(self._p["meshes"], [Room(-hx + 0.08, hx - 0.08, 0.0, 9.0, -line, line, roof=("x", 0.0, PEAK - 0.02, TAN))],
                                               hearths=[(0.9, 1.6, 0.09, 1.34, HEARTH[1] - 0.45, HEARTH[1] + 0.45)],
                                               lime=[(-hx, hx, 0.0, T - 0.2, -hz, hz), (PART - 0.2, PART + 0.2, 0.0, 9.0, -hz, hz)])
        self.end()

    def rooms(self):
        """The hall is a counting house with a table in it: the desk at the window, tallies on the wall, ledgers and sample sacks at the back."""
        rng = self.rng
        hx, hz = HALF
        furn, props = self.m("Furniture"), self.m("Props")
        top = 0.78
        x = -hx + 0.6
        self.table_top("Desk", x, 1.55, 0.36, 0.78, top)
        self.goods((("Book_06", x + 0.02, top, 1.5, 270.0), ("Inkpot_01", x - 0.14, top, 1.14, 200.0), ("Candle_Dish", x - 0.2, top, 2.18, 0.0), ("Scale_01", x - 0.08, top, 0.94, 90.0, 0.62), ("Paper_03", x + 0.12, top + 0.004, 1.98, 280.0)))
        # tally sticks by the bundle on two shelves over the desk, one long row of them hung under the lower
        for y in (1.38, 1.78):
            furn.box((-hx + 0.2, y, 0.1), (-hx + 0.42, y + 0.035, 2.4), 2, WOOD)
            for z in (0.35, 1.25, 2.15):
                furn.beam((-hx + 0.21, y - 0.2, z), (-hx + 0.38, y, z), 0.04, 0.05, FRAME)
            z = 0.22
            while z < 2.25:
                if rng.random() < 0.82:
                    for i in range(7):
                        a, r = rng.uniform(0, 6.28), rng.uniform(0.0, 0.036)
                        props.beam((-hx + 0.31 + math.cos(a) * r, y + 0.036, z + math.sin(a) * r), (-hx + 0.31 + math.cos(a) * r * 1.2, y + rng.uniform(0.2, 0.3), z + math.sin(a) * r * 1.2), 0.014, 0.012, WOOD)
                    self.m("Rope").log((-hx + 0.31, y + 0.11, z), (-hx + 0.31, y + 0.135, z), 0.046, ROPE, sides=7, rings=2, wobble=0.0)
                z += rng.uniform(0.16, 0.26)
        for i in range(16):
            z = 0.5 + i * 0.105 + rng.uniform(-0.01, 0.01)
            props.beam((-hx + 0.44, 1.365, z), (-hx + 0.44, 1.365 - rng.uniform(0.17, 0.27), z + rng.uniform(-0.01, 0.01)), 0.016, 0.008, WOOD)
        # ledgers on the back wall, sample sacks beside them
        a, b, levels = -4.1, -2.1, (0.12, 0.6, 1.08, 1.56)
        self.shelving(furn, True, -hz + 0.2, -hz + 0.54, a, b, levels, 1.96, 0.0, (a + 0.05, (a + b) * 0.5, b - 0.05))
        self.solid("Shelf_Ledgers", (a, 0.0, -hz + 0.18), (b, 1.98, -hz + 0.56), block=0.05)
        z = -hz + 0.37
        for row, kinds in enumerate((("SM_WickedBasket_01a", "", "SM_WickedBasket_01a", "Books_Preset_04"), ("Books_Preset_04", "Books_Preset_04", "Scroll_01", "Books_Preset_04"),
                                     ("Books_Preset_04", "Book_05", "Books_Preset_04", ""), ("Scroll_01", "Books_Preset_04", "", "Book_05"))):
            for k, kit in enumerate(kinds):
                if kit:
                    self.good(kit, a + 0.29 + k * 0.47 + rng.uniform(-0.03, 0.03), levels[row] + 0.035, z, {"Scroll_01": 0.0, "Book_05": 90.0}.get(kit, 0.0) + rng.uniform(-6.0, 6.0), {"Books_Preset_04": 0.7}.get(kit))
        for i, (sx, sz) in enumerate(((-1.72, -2.45), (-1.3, -2.52), (-1.52, -2.1))):
            self.good("SM_Sack_02" if i % 2 else "SM_Sack_01", sx, 0.0, sz, 40.0 * i + 15.0, 0.62 if i < 2 else 0.5)
        self.solid("SampleSacks", (-1.95, 0.0, -2.75), (-1.05, 0.5, -1.9), block=0.05)
        self.good("PegRail", -0.35, 1.72, hz - 0.19, 180.0)
        self.good("Cloak_Hung", -0.55, 1.72, hz - 0.19, 180.0)
        for i in range(9):                                                                 # split wood by the hearth
            r, c = divmod(i, 4)
            props.log((1.05 - 0.02 * r, 0.06 + r * 0.1, 0.12 + c * 0.13 + r * 0.05), (1.48, 0.06 + r * 0.1, 0.12 + c * 0.13 + r * 0.05), 0.052, LOG, sides=6, rings=2, wobble=0.0)
        self.solid("HearthWood", (1.02, 0.0, 0.05), (1.5, 0.32, 0.62), block=0.05)
        # the chamber: his chest, a shelf, a rug
        self.dresser("Dresser", 2.3, hz - 0.44, 0.5, 0.21, 0.84)
        self.goods((("Jug_01", 2.02, 0.84, hz - 0.42, 0.0, 0.42), ("Candle_Dish", 2.6, 0.84, hz - 0.46, 0.0), ("Book_05", 2.32, 0.84, hz - 0.44, 25.0), ("SM_Rug_01", 2.95, 0.004, -0.4, 0.0, 0.5)))
        self.furniture()
        self.good("PegRail", PART + 0.05, 1.72, -1.95, 90.0)
        self.good("Cloak_Hung", PART + 0.05, 1.72, -1.75, 90.0)
        f = 0.005
        door = (DOOR[0] + DOOR[1]) * 0.5
        self.mark(self.MUD, (door, hz - 0.2), (door + 0.05, 1.2), 0.6, f)
        self.mark(self.LANE, (-3.5, 1.45), (PART + 0.9, 1.47), 0.4, f + 0.001, (0.0, 2.6))
        self.mark(self.LANE, (-1.9, 1.3), (-2.9, -1.9), 0.38, f + 0.002, (0.0, 1.4))
        self.mark(self.MARK_SOOT, (HEARTH[0] - 1.0, HEARTH[1] - 0.6), (HEARTH[0] - 1.0, HEARTH[1] + 0.6), 0.34, f + 0.003)

    def furniture(self):
        """In the house's own piece, so that it follows the house when the user moves it."""
        T = 0.742
        for x0, z0, things in (
                (-3.3, 1.55, (("Seat_KitStool", 0.0, 0.0, 0.0, 270.0),)),
                (-0.55, -0.95, (("Table_Round", 0.0, 0.0, 0.0, 30.0), ("Seat_Chair", -0.74, 0.0, 0.02, 90.0), ("Seat_Chair", 0.05, 0.0, 0.74, 180.0), ("Candle_Dish", 0.06, T, -0.1, 0.0),
                                ("Meal_Plate", -0.24, T, 0.04, 0.0), ("Meal_BreadChunk", -0.24, T + 0.013, 0.04, 30.0), ("Meal_Mug", -0.1, T, 0.26, 0.0), ("Meal_Jug", 0.22, T, 0.12, 0.0))),
                (3.72, -1.6, (("Bed_Good_Rust", 0.0, 0.0, 0.0, 0.0),)),
                (4.02, 2.25, (("WashStand", 0.0, 0.0, 0.0, 270.0),))):
            self.goods(tuple((kit, x0 + x, y, z0 + z, yaw) for kit, x, y, z, yaw in things))

    def outside(self):
        rng = self.rng
        hx, hz = HALF
        q = 0.36
        self.piece("HouseBench", *self.at(1.55, hz + q), HOUSE[2])
        self.seat("Bench", 0.0, 0.0, 0.0, 0.85)
        self.end()

        self.piece("FirewoodStack", *self.at(-3.75, hz + 0.34), HOUSE[2])
        m = self.m("Logs")
        for r in range(6):
            n = 9 - r % 2
            for c in range(n):
                if r == 5 and c in (0, 1, 7):
                    continue
                x = -0.6 + c * 0.15 + (r % 2) * 0.075
                y = 0.08 + r * 0.13
                rad = rng.uniform(0.058, 0.074)
                m.log((x, y, -0.2 + rng.uniform(-0.03, 0.02)), (x, y, 0.2 + rng.uniform(-0.02, 0.04)), rad, LOG, sides=6, rings=2, wobble=0.0)
        for x in (-0.74, 0.74):
            self.pole(m, (x, -0.25, 0.0), (x, 0.95, 0.0), 0.035, rings=2)
        self.solid("Stack", (-0.76, 0.0, -0.22), (0.76, 0.8, 0.22), block=0.05)
        self.end()

        self.piece("RainCask", *self.at(-hx - 0.42, hz - 0.2))
        self.barrel(self.m("Props"), 0.0, 0.0, name="Cask")
        self.end()

        self.piece("ChoppingBlock", *self.at(-5.6, 1.2), 25.0)
        m = self.m("Logs")
        m.log((0.0, -0.05, 0.0), (0.0, 0.46, 0.0), 0.24, LOG, sides=11, rings=3, wobble=0.01)
        props, iron = self.m("Props"), self.m("Iron")
        props.beam((0.05, 0.53, 0.0), (0.52, 0.88, 0.1), 0.026, 0.036, WOOD)
        iron.box((-0.03, 0.41, -0.02), (0.1, 0.56, 0.02), 0, IRON, mode="iron")
        for k in range(6):
            a, r = rng.uniform(0, 6.28), rng.uniform(0.45, 0.85)
            x, z = r * math.cos(a), r * math.sin(a)
            m.log((x, 0.05, z), (x + 0.36 * math.cos(a * 3), 0.055, z + 0.36 * math.sin(a * 3)), 0.055, LOG, sides=5, rings=2, wobble=0.0)
        self.solid("Block", (-0.2, 0.0, -0.2), (0.2, 0.46, 0.2), block=0.05)
        self.end()

    # -- the garden ----------------------------------------------------------------------------------
    def leaf_card(self, m, p, d, up, w, h, u=(0.01, 0.49), v=(0.02, 0.98), curl=0.0):
        """One leaf from its foot `p`, `h` long along `d`, `w` wide, bent back by `curl`; `up` is the way its face looks."""
        side = norm(cross(d, up))
        n = norm(cross(side, d))
        rows = []
        for t, k in ((0.0, 0.0), (0.55, 0.0), (1.0, 1.0)):
            c = [p[i] + d[i] * h * t - n[i] * curl * k for i in range(3)]
            rows.append([tuple(c[i] - side[i] * w * 0.5 for i in range(3)), tuple(c[i] + side[i] * w * 0.5 for i in range(3))])
        for r in range(2):
            v0, v1 = v[0] + (v[1] - v[0]) * (0.0, 0.55, 1.0)[r], v[0] + (v[1] - v[0]) * (0.0, 0.55, 1.0)[r + 1]
            base = len(m.verts)
            m.verts.extend(to_blender(q) for q in (rows[r][0], rows[r][1], rows[r + 1][1], rows[r + 1][0]))
            m.faces.append([base, base + 1, base + 2, base + 3]), m.uvs.append([(u[0], v0), (u[1], v0), (u[1], v1), (u[0], v1)]), m.mats.append(LEAF), m.smooth.append(True)

    def cabbage(self, m, x, z, s=1.0, open_=1.0):
        rng, y = self.rng, self.gl(x, z) + 0.08
        for ring, n, tilt, size in ((0, 5, 0.32, 0.36), (1, 4, 0.95, 0.27), (2, 3, 1.3, 0.2)):
            for k in range(n):
                a = 2.0 * math.pi * (k + 0.5 * ring) / n + rng.uniform(-0.2, 0.2)
                t = tilt * open_ + rng.uniform(-0.1, 0.1)
                d = (math.cos(a) * math.cos(t), math.sin(t), math.sin(a) * math.cos(t))
                self.leaf_card(m, (x + 0.02 * math.cos(a), y + ring * 0.02, z + 0.02 * math.sin(a)), d, (-math.cos(a) * math.sin(t), math.cos(t), -math.sin(a) * math.sin(t)), size * s, size * s * 1.05, curl=(0.05, -0.05, -0.09)[ring] * s)

    def blades_(self, m, x, z, w, h):
        rng, y = self.rng, self.gl(x, z) + 0.05
        a = rng.uniform(0, math.pi)
        for k in range(2):
            d = (math.cos(a + k * 1.57), 0.0, math.sin(a + k * 1.57))
            u = rng.choice(((0.55, 0.75), (0.72, 0.95), (0.55, 0.95)))
            base = len(m.verts)
            for s, dy in ((-1, 0.0), (1, 0.0), (1, h), (-1, h)):
                m.verts.append(to_blender((x + d[0] * w * 0.5 * s, y + dy, z + d[2] * w * 0.5 * s)))
            m.faces.append([base, base + 1, base + 2, base + 3]), m.uvs.append([(u[0], 0.0), (u[1], 0.0), (u[1], 0.98), (u[0], 0.98)]), m.mats.append(LEAF), m.smooth.append(True)

    def bed(self, m, x0, x1, z0, z1):
        """Dug earth, raised a hand over the paths."""
        nx, nz = max(3, int((x1 - x0) / 0.5)), max(3, int((z1 - z0) / 0.42))
        rng = self.rng
        grid = []
        for i in range(nz + 1):
            row = []
            for k in range(nx + 1):
                x, z = x0 + (x1 - x0) * k / nx, z0 + (z1 - z0) * i / nz
                edge = i in (0, nz) or k in (0, nx)
                row.append((x + (rng.uniform(-0.05, 0.05) if edge else 0.0), self.gl(x, z) + (-0.03 if edge else rng.uniform(0.07, 0.12)), z + (rng.uniform(-0.05, 0.05) if edge else 0.0)))
            grid.append(row)
        self.skin(m, grid, EARTH, ((x0 + x1) * 0.5, -500.0, (z0 + z1) * 0.5), lambda i, k: (grid[i][k][0] / 1.6, grid[i][k][2] / 1.6))

    def garden(self):
        rng = self.rng
        hx, hz = GARDEN_HALF
        cx, cz = GARDEN
        for side, (a, b) in {"S": ((-hx, 0.0), (hx, 0.0)), "E": ((0.0, -hz), (0.0, hz)), "N": ((hx, 0.0), (-hx, 0.0)), "W": ((0.0, hz), (0.0, -hz))}.items():
            self.piece("Garden_Fence_" + side, cx + {"E": hx, "W": -hx}.get(side, 0.0), cz + {"N": hz, "S": -hz}.get(side, 0.0))
            if side == "S":
                self.wattle(a, (GATE[0], 0.0), 0.9, gap=0.55, rods=6, name="Fence_0")
                self.wattle((GATE[1], 0.0), b, 0.9, gap=0.55, rods=6, name="Fence_1")
                m = self.m("Wattle")
                for x in GATE:
                    m.box((x - 0.06, self.gl(x, 0.0) - 0.35, -0.06), (x + 0.06, self.gl(x, 0.0) + 1.15, 0.06), 1, FRAME)
                f = Frame((GATE[1] - 0.08, self.gl(0.0, 0.0), 0.05), -100.0)                  # the slatted gate, standing open into the garden
                for y in (0.24, 0.78):
                    f.box(m, (0.0, y, -0.02), (1.1, y + 0.07, 0.02), 0, WOOD)
                for k in range(6):
                    f.box(m, (0.02 + k * 0.2, 0.1, 0.02), (0.1 + k * 0.2, 0.96 + 0.03 * (k % 2), 0.045), 1, WOOD)
                f.beam(m, (0.05, 0.26, -0.03), (1.05, 0.8, -0.03), 0.03, 0.06, FRAME, up=(0.0, 0.0, 1.0))
                p = f.pt(0.55, 0.5, 0.0)
                self.turned("Gate", p, (1.1, 0.95, 0.08), (0.0, -100.0, 0.0))
            else:
                self.wattle(a, b, 0.9, gap=0.6, rods=6, name="Fence")
            self.end()

        def plot_(name, x0, x1, z0, z1, plant):
            self.piece(name, cx + (x0 + x1) * 0.5, cz + (z0 + z1) * 0.5)
            w, d = (x1 - x0) * 0.5, (z1 - z0) * 0.5
            self.bed(self.m("Floor"), -w, w, -d, d)
            plant(self.m("Crop"), w, d)
            self.end()

        def rows(step_x, step_z, put, miss=0.08):
            def plant(m, w, d):
                nz, nx = max(1, int((2 * d - 0.3) / step_z)), max(1, int((2 * w - 0.3) / step_x))
                for i in range(nz + 1):
                    for k in range(nx + 1):
                        if rng.random() >= miss:
                            put(m, -w + 0.2 + (2 * w - 0.4) * k / nx + rng.uniform(-0.05, 0.05), -d + 0.2 + (2 * d - 0.4) * i / nz + rng.uniform(-0.04, 0.04))
            return plant
        cabbages = rows(0.62, 0.62, lambda m, x, z: self.cabbage(m, x, z, rng.uniform(0.85, 1.2)))
        kale = rows(0.5, 0.55, lambda m, x, z: self.cabbage(m, x, z, rng.uniform(1.0, 1.35), 1.5))
        leeks = rows(0.24, 0.42, lambda m, x, z: self.blades_(m, x, z, 0.26, rng.uniform(0.38, 0.52)), 0.05)
        onions = rows(0.22, 0.34, lambda m, x, z: self.blades_(m, x, z, 0.2, rng.uniform(0.2, 0.3)), 0.12)

        def beans(m, w, d):
            poles = self.m("Wattle")
            for i in range(6):
                x = -w + 0.3 + (2 * w - 0.6) * i / 5.0
                for s in (-1, 1):
                    self.pole(poles, (x, self.gl(x, s * 0.42) - 0.2, s * 0.42), (x + 0.02, 1.95, -s * 0.07), 0.016, rings=2, sides=5)
                    for k in range(9):
                        t = 0.1 + 0.85 * k / 9.0
                        p = (x + rng.uniform(-0.08, 0.08), 0.1 + 1.8 * t, s * (0.42 - 0.46 * t) + rng.uniform(-0.05, 0.05))
                        a = rng.uniform(0, 6.28)
                        self.leaf_card(m, p, (math.cos(a) * 0.8, -0.45, math.sin(a) * 0.8), (0.0, 1.0, 0.0), 0.17, 0.19, curl=0.03)
            self.pole(poles, (-w + 0.15, 1.88, 0.0), (w - 0.15, 1.9, 0.0), 0.018, rings=3, sides=5)
            onions(m, w, 0.2)
        # paths: the middle one from the gate, one across where the field hand hoes
        plot_("Bed_Cabbages", -4.55, -0.75, -5.5, -2.95, cabbages)
        plot_("Bed_Leeks", 0.75, 4.55, -5.5, -3.0, leeks)
        plot_("Bed_Onions", -2.35, -0.75, -2.55, -1.25, onions)
        plot_("Bed_Beans", 0.85, 4.5, -2.3, -0.6, beans)
        plot_("Bed_Kale", -4.55, -0.8, -0.75, 1.6, kale)
        plot_("Bed_Dug", -4.5, -0.85, 2.5, 5.3, lambda m, w, d: [self.blades_(m, rng.uniform(-w + 0.3, w - 0.3), rng.uniform(-d + 0.3, d - 0.3), 0.2, 0.18) for _ in range(9)])
        plot_("Bed_Cabbages_2", 0.85, 3.0, 0.35, 5.2, cabbages)

        self.piece("CompostBox", cx + 3.95, cz + 4.6, 0.0)
        m = self.m("Props")
        for y in (0.06, 0.26, 0.46):
            for s in (-1, 1):
                m.box((-0.62, y, s * 0.55 - 0.02), (0.62, y + 0.17, s * 0.55 + 0.02), 0, WOOD)
                if s > 0 or y < 0.4:
                    m.box((s * 0.6 - 0.02, y + 0.02, -0.55), (s * 0.6 + 0.02, y + 0.19, 0.55), 2, WOOD)
        for sx in (-0.55, 0.55):
            for sz in (-0.5, 0.5):
                m.box((sx - 0.04, -0.2, sz - 0.04), (sx + 0.04, 0.78, sz + 0.04), 1, FRAME)
        self.heap(self.m("Grain"), 0.0, 0.0, 0.52, 0.48, 0.32, DUNG, level=0.34, rings=4, sides=12)
        self.solid("Box", (-0.62, 0.0, -0.57), (0.62, 0.65, 0.57), block=0.05)
        self.end()

        self.piece("GardenTools", cx + 3.6, cz + 2.0, 14.0)
        m, iron = self.m("Props"), self.m("Iron")
        self.basket_(m, 0.0, self.gl(0.0, 0.0) + 0.01, 0.0, 0.24)
        for k in range(3):
            a = 2.1 * k
            self.cabbage(self.m("Crop"), 0.09 * math.cos(a), 0.09 * math.sin(a), 0.55)
        m.log((0.6, 0.02, 1.3), (0.55, 0.05, -0.1), 0.017, WOOD, sides=6, rings=2, wobble=0.0)
        iron.box((0.48, 0.02, -0.14), (0.64, 0.05, -0.02), 0, IRON, mode="iron")
        self.solid("Basket", (-0.2, 0.0, -0.2), (0.2, 0.22, 0.2), block=0.02)
        self.end()

    def basket_(self, m, x, y, z, r):
        n = 11
        ring = lambda q, h: [(x + q * math.cos(2.0 * math.pi * k / n), y + h, z + q * math.sin(2.0 * math.pi * k / n)) for k in range(n)]
        uv = lambda i, k: (k * 0.18, 0.45 + 0.07 * (i % 2))
        self.skin(m, [ring(r * 0.8, 0.0), ring(r, 0.24)], TIP, (x, y + 0.5, z), uv, closed=True)
        self.skin(m, [ring(r * 0.96, 0.24), ring(r * 0.78, 0.05), ring(0.01, 0.05)], WOOD, (x, y - 20.0, z), uv, closed=True)


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


if __name__ == "__main__":
    run(House, "ManagersHouse", __file__)
