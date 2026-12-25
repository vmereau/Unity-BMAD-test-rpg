"""Area 1 farm, the fields at harvest: wheat (half cut, stooks drying in the stubble), barley, oats and the hay meadow, each in its
low wattle fence with one gap.

Run in Blender (5.x):  blender -b -P build_farm_fields.py [-- <another output folder>]

Reads   farm_ground.json (Tools/World/Capture Farm Ground).
Writes  ../FarmFields.fbx, ../FarmFields.json, FarmFields.blend. This script is the source of every size (FARM_FIELDS_CONCEPTS.md).
The crops are cut-out cards with no collider: everybody walks through them.
"""
import math
import os
import runpy

_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "farm_lib.py"), run_name="farm_lib")
globals().update({k: v for k, v in _LIB.items() if not k.startswith("__")})

# --- Build brief (world x, z) ---------------------------------------------------------------------
FENCE, GAP = 0.9, 3.0                 # its height (a jump clears it), the gate's width
# name: feature, centre, size, the side the gap is on
FIELDS = {"Wheat": ("field-wheat", (31.0, -100.0), (24.0, 34.0), "W"), "Barley": ("field-barley", (31.0, -132.0), (24.0, 24.0), "N"),
          "Oats": ("field-oats", (2.0, -133.0), (26.0, 18.0), "N"), "Hay": ("field-hay", (-30.0, -100.0), (16.0, 30.0), "N")}
BROKEN = ("Barley", "E", -126.0)      # the length the wolves dragged the calf over (wilds.json, TheWood.Trail[0])
# standing blocks x0, x1, z0, z1: the field gang works along their edges (NpcRoutineSpots/Spot_CampWorker_Field*_Work)
STANDING = {"Wheat": ((20.2, 34.6, -116.0, -104.0), (20.2, 25.8, -94.0, -84.2), (38.2, 41.9, -116.0, -84.2)),
            "Barley": ((20.2, 41.9, -143.0, -128.4),),
            "Oats": ((-10.0, 0.3, -130.8, -125.1), (3.8, 14.0, -141.0, -125.1))}
CUT = {"Wheat": ((20.2, 38.0, -103.6, -94.3), (26.2, 38.0, -94.3, -84.2), (35.0, 38.0, -116.0, -103.6)),
       "Barley": ((20.2, 41.9, -128.0, -121.0),),
       "Oats": ((-10.0, 3.5, -141.0, -131.4),)}
STOOKS = {"Wheat": ((23.0, -96.4), (22.6, -99.0), (26.9, -101.8), (27.2, -97.0), (31.8, -95.2), (33.0, -98.6), (29.4, -89.4), (33.4, -88.0), (36.2, -92.6), (36.4, -101.6), (30.6, -85.8)),
          "Barley": ((22.4, -123.2), (25.6, -124.4), (36.4, -122.8), (39.8, -124.6), (34.4, -125.2), (22.0, -126.3)),
          "Oats": ((-8.2, -134.0), (-5.0, -136.2), (-8.0, -139.0), (-1.6, -138.6), (1.4, -135.0))}
LYING = {"Wheat": ((20.9, -101.7, 25.0), (24.6, -103.3, 80.0), (26.4, -103.3, 100.0), (28.9, -103.2, 70.0), (35.6, -106.0, 10.0), (35.8, -111.0, 160.0), (26.9, -91.0, 0.0), (26.8, -87.6, 20.0), (37.3, -97.0, 0.0)),
         "Barley": ((24.0, -127.6, 90.0), (29.6, -127.7, 75.0), (33.0, -127.6, 100.0), (38.2, -127.6, 88.0)),
         "Oats": ((-7.0, -131.9, 90.0), (-3.6, -131.9, 80.0), (3.0, -139.5, 10.0))}
CROP = {"Wheat": (WHEAT, 1.08), "Barley": (BARLEY, 0.98), "Oats": (OATS, 1.02)}
HAYCOCKS = ((-34.6, -89.4, 1.0), (-26.0, -88.6, 1.1), (-30.6, -92.6, 0.95), (-35.4, -95.0, 1.15), (-23.6, -93.4, 0.9), (-31.6, -98.4, 1.1), (-24.0, -99.6, 1.0),
            (-35.0, -101.6, 0.95), (-29.4, -103.8, 1.1), (-33.6, -107.6, 1.0), (-26.2, -108.6, 1.15), (-30.2, -112.4, 0.95))


class Fields(Farm):
    SEED = 71

    def build(self):
        for name, (feature, c, size, gap) in FIELDS.items():
            self.plot(feature, *c)
            self.fences(name, c, size, gap)
            if name == "Hay":
                self.meadow()
                continue
            for k, block in enumerate(STANDING[name]):
                self.standing("%s_Standing_%d" % (name, k), block, *CROP[name])
            self.cut(name)

    def fences(self, name, c, size, gap):
        hx, hz = size[0] * 0.5, size[1] * 0.5
        for side, (a, b) in {"S": ((-hx, -hz), (hx, -hz)), "E": ((hx, -hz), (hx, hz)), "N": ((hx, hz), (-hx, hz)), "W": ((-hx, hz), (-hx, -hz))}.items():
            mid = ((a[0] + b[0]) * 0.5 + c[0], (a[1] + b[1]) * 0.5 + c[1])
            self.piece("%s_Fence_%s" % (name, side), *mid)
            along_x = side in "SN"
            half = hx if along_x else hz
            spans = [(-half, half)]
            if side == gap:
                spans = [(-half, -GAP * 0.5), (GAP * 0.5, half)]
            if (name, side) == BROKEN[:2]:
                t = BROKEN[2] - mid[1]
                spans = [(-half, t - 1.9), (t + 1.9, half)]
                self.trampled(t)
            line = (lambda t: (t, 0.0)) if along_x else (lambda t: (0.0, t))
            for k, (t0, t1) in enumerate(spans):
                self.wattle(line(t0), line(t1), FENCE, gap=0.62, rods=5, name="Fence_%d" % k)
            if side == gap:                                                                 # stouter posts at the gap, and the hurdle that shuts it, set aside
                m = self.m("Wattle")
                for s in (-1, 1):
                    x, z = line(s * GAP * 0.5)
                    self.pole(m, (x, self.gl(x, z) - 0.35, z), (x, self.gl(x, z) + 1.25, z), 0.06, rings=3)
                out = {"N": (0.0, -1.0), "S": (0.0, 1.0), "W": (1.0, 0.0), "E": (-1.0, 0.0)}[side]
                x0, z0 = line(GAP * 0.5 + 0.25)
                x1, z1 = line(GAP * 0.5 + 2.75)
                q = 0.36
                self.wattle((x0 + out[0] * q, z0 + out[1] * q), (x1 + out[0] * q, z1 + out[1] * q), 0.95, gap=0.62, rods=5, tilt=0.24 if side in "NW" else -0.24, thick=0.03)
            self.end()

    def trampled(self, t):
        """One hurdle pushed over outward, flat on the ground between two snapped stakes."""
        m, rng = self.m("Wattle"), self.rng
        self.anchor("trampled", self._p["position"][0], 0.0, self._p["position"][2] + t, 90.0)   # in the world: wilds.json's drag trail starts there
        for s, lean in ((-1, 0.3), (1, 0.42)):
            z = t + s * 1.8
            g = self.gl(0.0, z)
            m.log((0.0, g - 0.2, z), (lean, g + 0.55, z + 0.04 * s), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
        n, rods = 6, 6
        up = lambda x, z: self.gl(x, z) + 0.05
        for i in range(n + 1):
            z = t - 1.65 + 3.3 * i / n + rng.uniform(-0.05, 0.05)
            if i != 3:
                m.log((0.1, up(0.1, z), z), (1.0 + rng.uniform(-0.12, 0.1), up(1.0, z) + rng.uniform(0.0, 0.05), z + 0.08), 0.022, FRAME, sides=5, rings=2, wobble=0.0)
        for k in range(rods):
            x0 = 0.14 + 0.13 * k
            row = rng.randrange(10) / 10.0 + 0.05
            for i in range(n):
                if (k, i) in ((5, 2), (5, 3), (4, 3), (2, 5)):
                    continue
                z0, z1 = t - 1.65 + 3.3 * i / n, t - 1.65 + 3.3 * (i + 1) / n
                h = lambda j: 0.045 if (j + k) % 2 else 0.0
                p = [(x0, up(x0, z0) + h(i), z0), (x0, up(x0, z1) + h(i + 1), z1), (x0 + 0.14, up(x0, z1) + h(i + 1), z1), (x0 + 0.14, up(x0, z0) + h(i), z0)]
                self.quad(m, p, ((i * 0.3, row - 0.035), (i * 0.3 + 0.3, row - 0.035), (i * 0.3 + 0.3, row + 0.035), (i * 0.3, row + 0.035)), WOOD if (k + i) % 4 else FRAME, None, smooth=False, both=True)

    def card(self, m, a, b, h, mat, u0, v0=0.02, v1=0.985, lean=(0.0, 0.0), sink=0.04):
        """A standing cut-out from a to b (x, z), on the ground."""
        base = len(m.verts)
        ga, gb = self.gl(*a) - sink, self.gl(*b) - sink
        for x, z, y in ((a[0], a[1], ga), (b[0], b[1], gb), (b[0] + lean[0], b[1] + lean[1], gb + h), (a[0] + lean[0], a[1] + lean[1], ga + h)):
            m.verts.append(to_blender((x, y, z)))
        u1 = u0 + math.hypot(b[0] - a[0], b[1] - a[1]) / 1.35
        m.faces.append([base, base + 1, base + 2, base + 3]), m.uvs.append([(u0, v0), (u1, v0), (u1, v1), (u0, v1)]), m.mats.append(mat), m.smooth.append(True)

    def standing(self, name, block, mat, height):
        """A block of standing corn: rows of cards both ways, thickest along its edges."""
        rng = self.rng
        x0, x1, z0, z1 = block
        cx, cz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        self.piece(name, cx, cz)
        m = self.m("Crop")
        hx, hz = (x1 - x0) * 0.5, (z1 - z0) * 0.5
        for along_x, across, reach in ((True, hz, hx), (False, hx, hz)):
            rows = int(round(across * 2.0 / 0.62))
            for r in range(rows + 1):
                t = -across + 2.0 * across * r / rows + (rng.uniform(-0.12, 0.12) if 0 < r < rows else 0.0)
                s = -reach
                while s < reach - 0.05:
                    e = min(reach, s + rng.uniform(1.7, 2.3))
                    h = height * rng.uniform(0.92, 1.08)
                    j0, j1 = rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1)
                    lean = rng.uniform(-0.1, 0.1)
                    p, q = ((s, t + j0), (e, t + j1)) if along_x else ((t + j0, s), (t + j1, e))
                    self.card(m, p, q, h, mat, rng.random(), lean=(0.0, lean) if along_x else (lean, 0.0))
                    s = e
        self.end()

    def cut(self, name):
        """The stubble in its rows, the stooks, the sheaves still lying where they were bound."""
        rng = self.rng
        mat = CROP[name][0]
        c = FIELDS[name][1]
        self.piece(name + "_Stubble", *c)
        m = self.m("Crop")
        for x0, x1, z0, z1 in CUT[name]:
            z = z0 + 0.2
            while z < z1:
                x = x0
                while x < x1 - 0.1:
                    e = min(x1, x + rng.uniform(1.8, 2.6))
                    if rng.random() < 0.93:
                        self.card(m, (x - c[0], z - c[1] + rng.uniform(-0.04, 0.04)), (e - c[0], z - c[1] + rng.uniform(-0.04, 0.04)), rng.uniform(0.16, 0.24), mat, rng.random(), v0=0.0, v1=0.17, sink=0.02)
                    x = e
                z += 0.42
        for x, z, yaw in LYING[name]:
            self.litter(x - c[0], z - c[1], 1.3, 0.9)
        for x, z in STOOKS[name]:
            self.litter(x - c[0] + rng.uniform(-0.4, 0.4), z - c[1] + rng.uniform(-0.4, 0.4), 1.4, 1.2)
        self.end()
        for k, (x, z) in enumerate(STOOKS[name]):
            self.piece("%s_Stook_%d" % (name, k), x, z, round(rng.uniform(0.0, 180.0), 1))
            self.stook("Stook", 0.0, 0.0, 0.0, pairs=3 + k % 2, ears=mat)
            self.end()
        self.piece(name + "_Sheaves", *c)
        sheaves = self.m("Sheaves")
        for x, z, yaw in LYING[name]:
            px, pz = x - c[0], z - c[1]
            self.sheaf(sheaves, Frame((px, self.gl(px, pz) + 0.16, pz), yaw, 0.0, -90.0 + rng.uniform(-3.0, 3.0)), 1.1, 0.17, ears=mat)
        self.end()

    def meadow(self):
        """Mown and turned: haycocks, a windrow or two not yet cocked, a fork left standing in one."""
        rng = self.rng
        c = FIELDS["Hay"][1]
        for k, (x, z, s) in enumerate(HAYCOCKS):
            self.piece("Haycock_%d" % k, x, z)
            m = self.m("Hay")
            self.heap(m, 0.0, 0.0, 0.95 * s, 0.95 * s, 1.25 * s, HAY, rings=5, sides=13, power=2.3, rough=0.05)
            self.solid("Haycock", (-0.5 * s, -0.1, -0.5 * s), (0.5 * s, 0.85 * s, 0.5 * s), block=0.35)
            if k in (5, 9):
                self.fork(self.m("Props"), (0.35, 0.55, 0.1), (0.75, 2.0, 0.35), 0)
            self.end()
        self.piece("Windrows", *c)
        m = self.m("Straw")
        for x, z0, z1 in ((-28.4, -96.6, -87.4), (-33.4, -114.0, -109.6), (-37.0, -99.4, -87.2), (-24.2, -113.8, -110.4)):
            n = max(3, int((z1 - z0) / 0.9))
            rows = []
            for i in range(n + 1):
                pz = z0 + (z1 - z0) * i / n - c[1]
                w, h, px = rng.uniform(0.4, 0.62), (0.03 if i in (0, n) else rng.uniform(0.16, 0.3)), x - c[0] + rng.uniform(-0.12, 0.12)
                rows.append([(px + w * t, self.gl(px + w * t, pz) + h * (1.0 - t * t) - 0.02, pz) for t in (-1.0, -0.5, 0.0, 0.5, 1.0)])
            self.skin(m, rows, HAY, (x - c[0], -500.0, 0.0), lambda i, j: (i * 0.8, 0.42 + 0.12 * j))
        self.end()


if __name__ == "__main__":
    run(Fields, "FarmFields", __file__)
