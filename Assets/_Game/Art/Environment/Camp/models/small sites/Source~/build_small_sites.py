"""Area 1 small sites: the finished pieces that stand in for the last graybox boxes of the camp (flag poles, the
pillory on the stage, the latrine, rail posts and bars, the moored skiffs, tip stones, the market hut's
counter, the wretches' hovels and their tarp bay).

Run in Blender (5.x):  blender -b -P build_small_sites.py

Writes ../SmallSites.fbx and SmallSites.blend (the built objects only: this script is the source).

The mesh helpers, the materials and the FBX export are the warehouse's, the skiff the fishery's: both
scripts are loaded as libraries. Each object has the frame of the box it replaces: CampSmallSites (Editor/World)
hangs it under that box's object, at the pose its table gives. The boxes' colliders stay, so keep the sizes.
"""
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_LIB = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "build_warehouse.py"), run_name="warehouse_lib")
_FISH = runpy.run_path(os.path.join(_MODELS, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")
Mesh, materials, export = (_LIB[n] for n in ("Mesh", "materials", "export"))
WOOD, FRAME, IRON, ROPE, TAR, EARTH, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
Fishery, Frame = _FISH["Fishery"], _FISH["Frame"]
UP_Z = (0.0, 0.0, 1.0)


class Yard:
    def __init__(self, seed=121):
        self.rng = random.Random(seed)
        self.meshes = {}
        self.fishery = Fishery(None)      # only its shapes that need no ground
        self.fishery.rng = self.rng

    def new(self, name):
        self.meshes[name] = Mesh(self.rng)
        return self.meshes[name]

    # -- poles, posts and bars ---------------------------------------------------------------------
    def lashing(self, m, x, y, z, radius, turns=3):
        for i in range(turns):
            m.ring((x, y + (i - (turns - 1) * 0.5) * 0.032, z), radius, 0.017, ROPE, segs=10, sides=4)

    def flag_pole(self, name, height, radius):
        """Origin on the ground. The cloth hangs from x 0.05 to 1.25, its top 0.2 m under the pole's."""
        m = self.new(name)
        rings = max(5, int(height * 1.2))
        m.log((0, -0.3, 0), (0, height * 0.55, 0), radius, FRAME, sides=9, rings=rings, wobble=0.014)
        m.log((0, height * 0.55 - 0.05, 0), (0.0, height, 0), radius * 0.82, FRAME, sides=9, rings=rings, wobble=0.012)
        m.log((0, height, 0), (0, height + 0.1, 0), radius * 0.45, IRON, sides=6, rings=2, wobble=0.0)
        arm = height - 0.165
        m.log((-0.16, arm, 0), (1.34, arm - 0.01, 0), 0.032, FRAME, sides=7, rings=4, wobble=0.006)
        self.lashing(m, 0, arm, 0, radius * 0.82 + 0.012)
        for x in (0.1, 0.48, 0.86, 1.22):
            m.log((x, arm + 0.04, 0.0), (x, arm - 0.07, 0.0), 0.04, ROPE, sides=6, rings=2, wobble=0.0, v=(0.0, 1.0))
        for i in range(6):                                                        # stones wedged round the foot
            a = i * math.pi / 3 + self.rng.uniform(-0.2, 0.2)
            r = radius + 0.12
            m.stone((r * math.cos(a), 0.03, r * math.sin(a)), (0.24, self.rng.uniform(0.14, 0.24), 0.2), yaw=a + math.pi * 0.5)

    def rail_post(self, name, length):
        """Origin at its top; the bar lies in the notch, 0 to 0.04 m over it."""
        m = self.new(name)
        m.log((0, -length, 0), (0, 0.06, 0), 0.068, FRAME, sides=8, rings=4, wobble=0.008)
        self.lashing(m, 0, -0.02, 0, 0.078, turns=2)

    def rail_bar(self):
        """3 m along z, its middle at the origin: scaled along z to the run it spans."""
        m = self.new("RailBar")
        m.log((0, 0, -1.56), (0, 0, 1.56), 0.045, FRAME, sides=7, rings=6, wobble=0.012)

    # -- the stage's pillory and whipping post ---------------------------------------------------------
    def pillory(self):
        """Origin on the deck under the middle of the board; the whipping post stands 0.2 m behind (+z)."""
        m = self.new("Pillory")
        for s in (-1, 1):
            x = s * 0.7
            m.box((x - 0.07, 0.0, -0.06), (x + 0.07, 1.86, 0.06), 1, FRAME)
            m.box((x - 0.06, 0.0, -0.5), (x + 0.06, 0.12, 0.34), 2, FRAME)
            m.beam((x, 0.1, -0.44), (x, 0.62, -0.05), 0.07, 0.07, FRAME, up=UP_Z)
        lo, mid, hi = 1.275, 1.46, 1.665
        m.box((-0.8, lo, -0.045), (0.8, mid - 0.003, 0.045), 0, WOOD)
        m.box((-0.79, mid + 0.003, -0.045), (0.8, hi, 0.045), 0, WOOD)
        m.box((-0.8, 1.74, -0.08), (0.8, 1.81, 0.08), 0, FRAME)
        for x, r in ((0.0, 0.085), (-0.36, 0.045), (0.36, 0.045)):                 # neck and wrist holes
            m.log((x, mid, -0.047), (x, mid, 0.047), r, TAR, sides=12, rings=2, wobble=0.0)
        for x in (-0.66, 0.6):                                                   # hinge and hasp
            m.box((x - 0.03, lo + 0.03, -0.056), (x + 0.03, hi - 0.03, -0.045), 1, IRON, mode="iron")
        m.log((0.6, mid - 0.05, -0.056), (0.6, mid - 0.05, -0.1), 0.03, IRON, sides=6, rings=2, wobble=0.0)
        m.log((0, -0.05, 0.2), (0, 3.2, 0.2), 0.14, FRAME, sides=10, rings=6, wobble=0.012)
        m.log((-0.52, 3.12, 0.36), (0.52, 3.12, 0.36), 0.028, FRAME, sides=6, rings=3, wobble=0.004)   # the banner's rod
        m.box((-0.03, 3.09, 0.2), (0.03, 3.15, 0.38), 2, FRAME)
        m.ring((0, 2.45, 0.2), 0.15, 0.014, IRON, segs=12, sides=4)                  # an iron band, with a chain to the deck
        m.box((-0.02, 2.36, 0.02), (0.02, 2.45, 0.06), 1, IRON, mode="iron")
        y = 2.36
        for i in range(24):
            wide, deep = (0.026, 0.008) if i % 2 else (0.008, 0.026)
            z = 0.035 + 0.02 * math.sin(i * 0.7)
            if 1.24 < y < 1.84:                                                  # over the board's back
                z = 0.075
            m.box((-wide, y - 0.055, z - deep), (wide, y, z + deep), 1, IRON, mode="iron")
            y -= 0.046
            if y < 1.3:
                break

    # -- the latrine ---------------------------------------------------------------------------------
    def latrine(self):
        """Origin on the ground in the middle of the bench; the screens stand at x -3 and 3 and z 1.1, open to -z."""
        m, rng = self.new("Latrine"), self.rng
        m.box((-2.45, -0.02, -0.52), (2.45, 0.035, 0.58), 0, EARTH, mode="stone")
        for x in (-2.42, -1.2, 0.0, 1.2, 2.42):                                      # trestles
            for z in (-0.22, 0.22):
                m.log((x, -0.15, z), (x, 0.42, z * 0.92), 0.05, FRAME, sides=7, rings=2, wobble=0.0)
            m.box((x - 0.045, 0.37, -0.28), (x + 0.045, 0.445, 0.28), 2, FRAME)
        for z0, z1 in ((-0.31, -0.13), (0.13, 0.31)):                                # the seat: two long planks, short ones between the holes
            for x0, x1 in ((-2.52, 0.03), (0.035, 2.5)):
                m.box((x0, 0.45, z0), (x1, 0.5 + rng.uniform(0.0, 0.008), z1), 0, WOOD)
        edges = [-2.5]
        for hole in (-1.8, -0.6, 0.6, 1.8):
            edges += [hole - 0.14, hole + 0.14]
        edges.append(2.5)
        for x0, x1 in zip(edges[::2], edges[1::2]):
            m.box((x0, 0.45, -0.128), (x1, 0.5, 0.128), 0, WOOD)
        for y0, y1 in ((0.05, 0.22), (0.23, 0.41)):                                  # the front is boarded
            for x0, x1 in ((-2.45, -0.02), (0.0, 2.45)):
                m.box((x0, y0 + rng.uniform(-0.01, 0.01), -0.33), (x1, y1, -0.3), 0, WOOD)
        def screen(a, b, inward):
            """Upright boards from a to b (x, z), uneven at the top, on two rails; `inward` is the rails' side."""
            length = math.hypot(b[0] - a[0], b[1] - a[1])
            dx, dz = (b[0] - a[0]) / length, (b[1] - a[1]) / length
            s = 0.0
            while s < length - 0.05:
                w = min(rng.uniform(0.15, 0.2), length - s)
                c = s + w * 0.5
                top = 1.78 + rng.uniform(-0.1, 0.09)
                lean = rng.uniform(-0.012, 0.012)
                m.beam((a[0] + dx * c, -0.12, a[1] + dz * c), (a[0] + dx * (c + lean), top, a[1] + dz * (c + lean)), 0.032, w - 0.008, WOOD, up=(dx, 0.0, dz))
                s += w
            off = (inward[0] * 0.05, inward[1] * 0.05)
            for y in (0.42, 1.42):
                m.beam((a[0] + off[0], y, a[1] + off[1]), (b[0] + off[0], y + 0.02, b[1] + off[1]), 0.05, 0.09, FRAME, extend=0.04)
        screen((-3.0, 1.1), (3.0, 1.1), (0, -1))
        screen((-3.0, -0.68), (-3.0, 1.08), (1, 0))
        screen((3.0, -0.68), (3.0, 1.08), (-1, 0))
        for x in (-2.93, -1.0, 1.0, 2.93):                                           # a pent roof over the seat
            m.log((x, -0.3, 1.0), (x, 2.02, 1.0), 0.06, FRAME, sides=8, rings=3, wobble=0.008)
        for x in (-2.93, 2.93):
            m.log((x, -0.3, -0.62), (x, 2.42, -0.62), 0.06, FRAME, sides=8, rings=3, wobble=0.008)
        m.log((-3.15, 2.05, 1.0), (3.15, 2.05, 1.0), 0.055, FRAME, sides=7, rings=5, wobble=0.012)
        m.log((-3.15, 2.45, -0.62), (3.15, 2.44, -0.62), 0.06, FRAME, sides=7, rings=5, wobble=0.012)
        x = -3.2
        while x < 3.15:                                                             # boards down the slope, lapped
            w = rng.uniform(0.17, 0.2)
            lift = 0.03 * (int((x + 3.2) * 10) % 2)
            y1, y0 = 2.53 + lift, 2.06 + lift
            m.beam((x + w * 0.5, y1, -0.92 + rng.uniform(-0.06, 0.05)), (x + w * 0.5, y0, 1.28 + rng.uniform(-0.05, 0.06)), w + 0.015, 0.024, WOOD)
            x += w

    # -- the boats and the tip ----------------------------------------------------------------
    def skiff(self):
        """Origin on the water's line amidships, +z the bow. Two oars shipped, a coil of line on the thwart."""
        m = self.new("Skiff")
        self.fishery.hull(m, Frame((0.0, -0.13, 0.0)))
        for s in (-1, 1):
            m.log((s * 0.3, 0.2, -1.25), (s * 0.2, 0.3, 1.25), 0.022, FRAME, sides=6, rings=3, wobble=0.0)
            m.box((s * 0.2 - 0.06, 0.29, 1.2), (s * 0.2 + 0.06, 0.31, 1.62), 2, WOOD)
        for i in range(3):
            m.ring((0.06, 0.215 + i * 0.03, -1.05), 0.13 - i * 0.012, 0.016, ROPE, segs=12, sides=4)

    def tip_stones(self):
        """Three quarry blocks in a 1 m cube, scaled to the box they replace."""
        rng = self.rng
        for i in range(3):
            m = self.new("TipStone_%d" % i)
            m.stone((0, -0.06, 0), (0.94, 0.84, 0.9), yaw=0.0)
            for _ in range(4):
                a = rng.uniform(0, 2 * math.pi)
                s = rng.uniform(0.2, 0.34)
                m.stone((0.52 * math.cos(a), -0.2 + rng.uniform(-0.05, 0.1), 0.52 * math.sin(a)), (s, s * 0.7, s * 0.9))

    def counter(self):
        """The market hut's counter: a plank top on a boarded front, 0.5 (x) x 1 (y) x 1.7 (z), middle at the origin."""
        m, rng = self.new("Counter"), self.rng
        for x0, x1 in ((-0.27, -0.09), (-0.085, 0.09), (0.095, 0.27)):
            m.box((x0, 0.45, -0.88 + rng.uniform(0, 0.02)), (x1, 0.5, 0.88 - rng.uniform(0, 0.02)), 2, WOOD)
        for sx in (-1, 1):
            for z in (-0.8, 0.8):
                m.box((sx * 0.2 - 0.045, -0.5, z - 0.045), (sx * 0.2 + 0.045, 0.45, z + 0.045), 1, FRAME)
        y = -0.47
        while y < 0.4:
            h = min(rng.uniform(0.16, 0.2), 0.44 - y)
            for sx in (-1, 1):
                if sx < 0 and y > -0.1:
                    continue                                                 # open shelf on the keeper's side
                m.box((sx * 0.245 - 0.012, y, -0.85), (sx * 0.245 + 0.012, y + h - 0.006, 0.85), 2, WOOD)
            for z in (-0.85, 0.85):
                m.box((-0.24, y, z - 0.012), (0.24, y + h - 0.006, z + 0.012), 0, WOOD)
            y += h
        m.box((-0.23, -0.1, -0.83), (0.23, -0.07, 0.83), 2, WOOD)

    # -- the wretches' hovels ---------------------------------------------------------------------------
    def canvas(self, m, half_z, xs, ys, sag, posts, rows=9, tile=1.4):
        """A cloth over the ridge: `xs`, `ys` its section, sagging between the rafters at `posts` (z)."""
        rng = self.rng
        wave = [rng.uniform(-0.018, 0.018) for _ in xs]
        grid = []
        for r in range(rows):
            z = -half_z + 2 * half_z * r / (rows - 1)
            near = min(abs(z - p) for p in posts)
            drop = sag * min(1.0, near / 0.4)
            row = []
            for i, (x, y) in enumerate(zip(xs, ys)):
                edge = 0.0 if i in (len(xs) // 2,) else 1.0
                row.append((x + wave[i], y - drop * edge * (0.5 + 0.5 * math.sin(i * 1.9 + r)), z + rng.uniform(-0.012, 0.012)))
            grid.append(row)
        m.sheet(grid, TARP, tile=tile)

    def hovel(self, name, seed):
        """1.9 m square, low plank walls, open at both ends (z), a canvas roof on poles. Origin: floor middle."""
        self.rng.seed(seed)
        m, rng = self.new(name), self.rng
        for sx in (-1, 1):
            for sz in (-1, 1):
                m.log((sx * 0.89, -0.25, sz * 0.84), (sx * 0.89, 2.36, sz * 0.84), 0.075, FRAME, sides=8, rings=4, wobble=0.012)
            y = 0.02
            while y < 1.2:
                h = min(rng.uniform(0.15, 0.2), 1.27 - y)
                gap = rng.uniform(0.004, 0.02)
                m.box((sx * 0.9 - 0.02 + rng.uniform(-0.008, 0.008), y, -0.92 - rng.uniform(0, 0.05)), (sx * 0.9 + 0.02, y + h - gap, 0.92 + rng.uniform(0, 0.05)), 2, WOOD)
                y += h
            for sz in (-1, 1):
                for x0, x1 in ((0.765, 0.86), (0.865, 0.96)):
                    m.box((sx * x0, 0.0, sz * 0.84 - 0.018), (sx * x1, 1.25 + rng.uniform(-0.09, 0.05), sz * 0.84 + 0.018), 1, WOOD)
            m.log((sx * 0.89, 2.35, -1.05), (sx * 0.89, 2.36, 1.05), 0.06, FRAME, sides=7, rings=4, wobble=0.012)
        for z in (-0.84, 0.84):
            m.log((-1.08, 2.33, z), (1.08, 2.33, z), 0.055, FRAME, sides=7, rings=4, wobble=0.01)
            m.log((0, 2.33, z), (0, 3.2, z), 0.05, FRAME, sides=7, rings=3, wobble=0.008)
        for z in (-1.0, 0.0, 1.0):
            for s in (-1, 1):
                m.log((s * 1.16, 2.2, z), (0, 3.23, z), 0.042, FRAME, sides=6, rings=3, wobble=0.01)
        m.log((0, 3.2, -1.14), (0, 3.21, 1.14), 0.055, FRAME, sides=7, rings=4, wobble=0.012)
        xs = [-1.24, -1.0, -0.66, -0.33, 0.0, 0.33, 0.66, 1.0, 1.24]
        ys = [3.31 - abs(x) * 0.885 for x in xs]
        ys[0] -= 0.05
        ys[-1] -= 0.05
        self.canvas(m, 1.12, xs, ys, 0.045, (-1.0, 0.0, 1.0))
        side = rng.choice((-1, 1))                                               # boards over a torn stretch, and ropes holding the cloth down
        z0 = rng.uniform(-0.8, 0.1)
        for i in range(3):
            z = z0 + i * 0.19
            m.beam((side * 1.2, 2.32, z), (side * 0.42, 3.0, z + rng.uniform(-0.03, 0.03)), 0.17, 0.022, WOOD)
        for z in (-0.55, 0.6):
            for s in (-1, 1):
                m.log((s * 1.27, 2.2, z), (0, 3.345, z), 0.012, ROPE, sides=4, rings=2, wobble=0.0, v=(0.0, 1.0))
                m.log((s * 1.27, 2.2, z), (s * 0.97, 1.3, z), 0.012, ROPE, sides=4, rings=2, wobble=0.0, v=(0.0, 1.0))

    def tarp_bay(self):
        """Four poles, a sagging cloth and two bedrolls. Origin: ground middle."""
        self.rng.seed(77)
        m, rng = self.new("TarpBay"), self.rng
        for x in (-1.0, 1.0):
            for z in (-0.9, 0.9):
                m.log((x, -0.3, z), (x * 0.97, 2.5, z), 0.055, FRAME, sides=7, rings=4, wobble=0.014)
                m.ring((x * 0.97, 2.44, z), 0.062, 0.014, ROPE, segs=8, sides=4)
        for z in (-0.9, 0.9):
            m.log((-1.1, 2.47, z), (1.1, 2.47, z), 0.04, FRAME, sides=6, rings=4, wobble=0.012)
        n = 9
        grid = []
        for r in range(n):
            z = -1.02 + 2.04 * r / (n - 1)
            row = []
            for c in range(n):
                x = -1.14 + 2.28 * c / (n - 1)
                u = max(0.0, 1.0 - (x / 1.05) ** 2) * max(0.0, 1.0 - (z / 1.0) ** 2)
                over = max(0.0, abs(x) - 1.02) * 0.9 + max(0.0, abs(z) - 0.95) * 1.2
                row.append((x, 2.53 - 0.26 * u - over + rng.uniform(-0.006, 0.006), z))
            grid.append(row)
        m.sheet(grid, TARP, tile=1.4)
        for x in (-0.5, 0.5):                                                     # sacking laid on brush, a rolled blanket at the head
            rows, cols = 7, 5
            pad = []
            for r in range(rows):
                z = -0.78 + 1.56 * r / (rows - 1)
                pad.append([(x + (c / (cols - 1) - 0.5) * 0.74, 0.02 + (0.12 + rng.uniform(-0.015, 0.02)) * (0.0 if c in (0, cols - 1) or r in (0, rows - 1) else 1.0), z) for c in range(cols)])
            m.sheet(pad, TARP, tile=0.9)
            m.log((x - 0.33, 0.17, -0.62), (x + 0.33, 0.17, -0.6), 0.09, TARP, sides=9, rings=4, wobble=0.01, v=(0.0, 0.5))

    def build(self):
        self.flag_pole("FlagPole", 6.0, 0.085)
        self.flag_pole("FlagPole_Tall", 11.3, 0.12)
        self.rail_post("RailPost", 1.0)
        self.rail_post("RailPost_Set", 1.5)
        self.rail_bar()
        self.pillory()
        self.latrine()
        self.skiff()
        self.tip_stones()
        self.counter()
        self.hovel("Hovel_A", 5)
        self.hovel("Hovel_B", 23)
        self.tarp_bay()


def main():
    out = os.path.dirname(_HERE)
    yard = Yard()
    yard.build()
    col = bpy.data.collections.new("SmallSites")
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    objects = [mesh.to_object(name, mats, col) for name, mesh in yard.meshes.items()]
    export(objects, os.path.join(out, "SmallSites.fbx"))
    bpy.data.libraries.write(os.path.join(_HERE, "SmallSites.blend"), set(objects) | set(mats), fake_user=True)
    return {name: mesh.triangles() for name, mesh in yard.meshes.items()}


if __name__ == "__main__":
    print("small sites:", main())
