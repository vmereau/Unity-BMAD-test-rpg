"""Area 1 fight pit and the spots round it: the pit's lining with its ledge, the gateway and its wings, the fire
baskets, the fighters' corner, the betting table, the crowd's fire, the cheap side's log seats, the washing place and
the lookout, built piece by piece.

Run in Blender (5.x):  blender -b -P build_fight_pit.py
or from a session:      runpy.run_path(r"...\\build_fight_pit.py", run_name="__main__")

Reads   fight_pit_ground.json (Tools/World/Capture Fight Pit Ground, taken after Tools/World/Dig Area 1 Fight Pit).
Writes  ../FightPit.fbx, ../FightPit.json (pieces with their colliders, walk surfaces, Not Walkable volumes and
        lights, and the anchors FightPitBuilder and the tests read) and FightPit.blend (the built objects only: this
        script is the source).

The mesh helpers, the materials and the FBX export are the warehouse's, the piece helpers the boss compound's and the
fishery's: they are loaded as libraries (Camp/CLAUDE.md -> One wood, by construction).

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z). Pieces are authored in world
coordinates (x east, y up, z north) and moved to their own origin when they end; every yaw is 0. Angles round the pit
are degrees from east, counter-clockwise. Sizes: FIGHT_PIT_CONCEPTS.md -> Build brief.
"""
import json
import math
import os
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_BOSS = runpy.run_path(os.path.join(_MODELS, "boss compound", "Source~", "build_boss_compound.py"), run_name="boss_lib")
Compound, Ground, Frame, Mesh, norm, materials, export, to_blender = (
    _BOSS[n] for n in ("Compound", "Ground", "Frame", "Mesh", "norm", "materials", "export", "to_blender"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = range(10)
OWN = (("Fp_Canvas", (0.5, 0.45, 0.35, 1.0)), ("Fp_Patch", (0.42, 0.36, 0.27, 1.0)), ("Fp_Rag", (0.3, 0.1, 0.07, 1.0)),
       ("Fp_Linen", (0.6, 0.57, 0.5, 1.0)), ("Fp_Ash", (0.45, 0.45, 0.44, 1.0)), ("Fp_Charcoal", (0.05, 0.05, 0.05, 1.0)))
CANVAS, PATCH, RAG, LINEN, ASH, CHARCOAL = range(10, 16)

# --- Build brief (world x, y, z) ------------------------------------------------------------------
CENTRE = (52.5, 24.0)
FLOOR = -0.83                      # FightPitBuilder.FLOOR_Y
R = 6.2                            # the lining's face
TOP = 0.4                          # the ledge
HEAD = 0.65                        # the tallest pile heads
LEDGE_OUT = 7.65
EAST, WEST = (-42.0, 71.0), (109.0, 229.0)
BAYS = 8
RUBBLE_EAST, RUBBLE_WEST = {0, 3, 6}, {1, 4, 7}
WAY = (50.5, 54.5)                 # the passage's sides
WAY_Z = (29.9, 32.8)
WAY_TOP = 0.75
GATE = (51.1, 53.9, 33.0)          # post x, post x, z
GATE_R = 0.19
LINTEL_Y = 3.45                    # its underside
BASKETS = ((50.15, 34.0), (54.85, 34.0))
LEAN = (44.4, 48.4, 33.0, 35.7)    # min x, max x, back z, front z
LEAN_Y = (2.2, 2.86)               # the canvas: back, front
BUTT = (43.85, 35.4)
RACK = ((48.5, 35.9), (49.6, 35.7))
TABLE = (54.4, 37.2)
BOARD_X = 55.5
FIRE = (50.0, 40.5)
SEATS = ((-24.0, 7.95, 2.2), (-6.5, 7.85, 2.3), (11.5, 7.85, 2.2), (-15.0, 9.0, 2.0), (4.0, 9.0, 2.1))
STUMP = (21.0, 7.9)
STEPS = 8
MAT = (65.7, 31.9)
LINE = ((66.05, 29.3), (67.25, 30.9))
LOOKOUT = (70.25, 17.8, 68.0)     # along the hurdle, facing the lake over it
HURDLE = ((71.5, 16.5), (70.7, 18.5), (69.5, 20.3))

NOT_WALKABLE = ("Roof", "Props", "Rails", "Lining", "Posts")
IGNORED = ("Iron", "Cloth", "Rope")


def at(angle, r):
    a = math.radians(angle)
    return (CENTRE[0] + r * math.cos(a), CENTRE[1] + r * math.sin(a))


class Round(Mesh):
    """The library's mesh, with round timber wrapped there and back inside one plank of the texture (half a wave is about
    a plank's width), so no dark seam between two planks runs down a trunk. `staves`: one plank per side (casks)."""

    def __init__(self, rng):
        super().__init__(rng)
        self.staves = False

    def log(self, a, b, radius, mat, sides=8, rings=5, wobble=0.012, smooth=True, v=(0.3, 0.5)):
        if mat not in (WOOD, FRAME, TAR):
            return super().log(a, b, radius, mat, sides=sides, rings=rings, wobble=wobble, smooth=smooth, v=v)
        waves = max(1, round(2.0 * math.pi * radius / 0.45))
        if not self.staves:
            sides = max(1, round(sides / (2.0 * waves))) * 2 * waves
        first = len(self.uvs)
        super().log(a, b, radius, mat, sides=sides, rings=rings, wobble=wobble, smooth=smooth, v=(0.0, 1.0))
        row = self.rng.randrange(10)

        def across(t, side):
            if self.staves:
                f = (t * sides - side) * 0.84 + 0.08
                return ((row + side * 3) % 10 + f) / 10.0
            f = (t * waves) % 1.0
            return (row + 0.1 + 0.8 * (1.0 - abs(2.0 * f - 1.0))) / 10.0

        for i in range((rings - 1) * sides):
            side = i % sides
            self.uvs[first + i] = [(u, across(t, side)) for u, t in self.uvs[first + i]]
        for i in (-2, -1):   # the sawn ends
            self.uvs[i] = [(u, (row + 0.5) / 10.0 + (t - 0.5) * 0.6) for u, t in self.uvs[i]]


class Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Round(self.rng)
        return self[key]


class Pit(Compound):
    def __init__(self, ground, seed=52):
        super().__init__(ground, ground, seed)

    def piece(self, name, wx, wz, base=None):
        super().piece(name, wx, wz, 0.0, base)
        self._p["meshes"] = Meshes(self.rng)
        self._p["position"] = [round(wx - CENTRE[0], 4), round(self._o[1], 4), round(wz - CENTRE[1], 4)]

    # -- helpers -----------------------------------------------------------------------------------
    def tbox(self, name, centre, size, yaw=0.0, block=None, collide=True):
        """A box turned about y: a collider, and a Not Walkable volume grown by `block`."""
        half = [s * 0.5 for s in size]
        self.solid(name, [centre[i] - half[i] for i in range(3)], [centre[i] + half[i] for i in range(3)], (0.0, yaw, 0.0), block, collide)

    def between(self, name, a, b, y0, y1, thick, block=None):
        """tbox from a to b (x, z)."""
        yaw = math.degrees(math.atan2(b[0] - a[0], b[1] - a[1]))
        self.tbox(name, ((a[0] + b[0]) * 0.5, (y0 + y1) * 0.5, (a[1] + b[1]) * 0.5), (thick, y1 - y0, math.hypot(b[0] - a[0], b[1] - a[1])), yaw, block)

    def pile(self, m, x, z, foot, top, r, mat=FRAME, sides=9, lean=0.02):
        """A round pile with a chamfered head."""
        rng = self.rng
        dx, dz = rng.uniform(-lean, lean), rng.uniform(-lean, lean)
        m.log((x, foot, z), (x + dx, top - 0.05, z + dz), r, mat, sides=sides, rings=4, wobble=0.008)
        m.log((x + dx, top - 0.055, z + dz), (x + dx, top, z + dz), r * 0.84, mat, sides=sides, rings=2, wobble=0.0)

    def lash(self, x, y, z, r, turns=3, tube=0.013):
        m = self.m("Rope")
        for i in range(turns):
            m.ring((x, y + i * tube * 1.9, z), r + tube * 0.4, tube, ROPE, segs=9, sides=4)

    def cord(self, a, b, sag=0.0, parts=4, radius=0.012):
        prev = a
        for i in range(1, parts + 1):
            t = i / parts
            p = [a[k] + (b[k] - a[k]) * t for k in range(3)]
            p[1] -= sag * 4.0 * t * (1.0 - t)
            self.m("Rope").log(prev, p, radius, ROPE, sides=5, rings=2, wobble=0.0, v=(0.0, 1.0))
            prev = p

    def cloth(self, grid, mat, tile=1.0):
        """A two-sided cloth through rows of points, its UVs measured along the cloth (Mesh.sheet projects from above)."""
        m = self.m("Cloth")
        rows, cols = len(grid), len(grid[0])
        u0, v0 = self.rng.random(), self.rng.random()
        u = [u0 + math.dist(grid[0][0], grid[0][c]) / tile for c in range(cols)]
        v = [v0 + math.dist(grid[0][0], grid[r][0]) / tile for r in range(rows)]
        for flip in (False, True):
            base = len(m.verts)
            for row in grid:
                m.verts.extend(to_blender(p) for p in row)
            for r in range(rows - 1):
                for c in range(cols - 1):
                    cells = [(r, c), (r, c + 1), (r + 1, c + 1), (r + 1, c)]
                    if flip:
                        cells.reverse()
                    m.faces.append([base + i * cols + j for i, j in cells])
                    m.uvs.append([(u[j], v[i]) for i, j in cells])
                    m.mats.append(mat)
                    m.smooth.append(True)

    def strip(self, x, y, z, width, length, mat, along=(1.0, 0.0)):
        """A rag hanging from a point, a little twisted, torn at its end."""
        rng = self.rng
        sway, twist = rng.uniform(-0.05, 0.05), rng.uniform(-0.5, 0.5)
        grid = []
        for r in range(6):
            t = r / 5.0
            w = width * (1.0 - 0.25 * t) * 0.5
            c, s = math.cos(twist * t), math.sin(twist * t)
            dx, dz = along[0] * c - along[1] * s, along[0] * s + along[1] * c
            mid = (x + along[0] * sway * t * t, z + 0.03 * math.sin(t * 5.0 + sway * 40.0))
            row = []
            for k in (-1, 0, 1):
                torn = rng.uniform(0.0, 0.1) if r == 5 else 0.0
                row.append((mid[0] + dx * w * k, y - length * t + torn, mid[1] + dz * w * k))
            grid.append(row)
        self.cloth(grid, mat)

    def hurdle(self, m, a, b, foot_a, foot_b, height, name=None, stake_up=0.14, block=0.2, posts=True):
        """A panel of woven rods between stakes from a to b (x, z); its foot runs from height foot_a to foot_b."""
        rng = self.rng
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        d = ((b[0] - a[0]) / length, (b[1] - a[1]) / length)
        n = (-d[1], d[0])
        count = max(2, int(length / 0.42) + 1)

        def p(t, h, off=0.0):
            return (a[0] + (b[0] - a[0]) * t + n[0] * off, foot_a + (foot_b - foot_a) * t + h, a[1] + (b[1] - a[1]) * t + n[1] * off)

        for i in range(count):
            t = i / (count - 1)
            end = i in (0, count - 1)
            m.log(p(t, -0.35 if posts else 0.0), p(t, height + rng.uniform(0.03, stake_up) + (0.06 if end else 0.0)), 0.045 if end and posts else 0.022, FRAME,
                  sides=6, rings=2, wobble=0.0)
        y, k = 0.05, 0
        while y < height - 0.02:
            h = rng.uniform(0.03, 0.044)
            tone = FRAME if rng.random() < 0.72 else WOOD
            for s in range(count - 1):   # each rod goes before one stake and behind the next
                off = 0.024 if (s + k) % 2 else -0.024
                m.beam(p(s / (count - 1), y, off), p((s + 1) / (count - 1), y + rng.uniform(-0.006, 0.006), -off), 0.02, h * 0.82, tone, extend=0.012)
            y += h
            k += 1
        if name:
            # one upright box per bay, so that on a slope nothing solid stands over the rods the player sees
            bays = count - 1 if abs(foot_b - foot_a) > 0.1 else 1
            for i in range(bays):
                p0, p1 = p(i / bays, 0.0), p((i + 1) / bays, 0.0)
                self.between(name if bays == 1 else "%s_%d" % (name, i), (p0[0], p0[2]), (p1[0], p1[2]), min(p0[1], p1[1]) - 0.1, (p0[1] + p1[1]) * 0.5 + height, 0.12, block)

    def seat(self, m, f, half, depth, top, name):
        """A thick plank on two block legs, in frame f (origin on the ground)."""
        for z0, z1 in m.rows(-depth * 0.5, depth * 0.5, 0.15):
            e = self.rng.uniform(-0.02, 0.02)
            f.box(m, (-half + e, top - 0.06, z0 + 0.003), (half + e, top, z1 - 0.003), 0, WOOD)
        for s in (-1, 1):
            q = f.pt(s * (half - 0.22), 0.0, 0.0)
            f.box(m, (s * (half - 0.22) - 0.06, self.g.at(q[0], q[2]) - 0.1 - f.o[1], -depth * 0.42), (s * (half - 0.22) + 0.06, top - 0.06, depth * 0.42), 1, FRAME)
        yaw = math.degrees(math.atan2(-f.ax[2], f.ax[0]))
        self.tbox(name, f.pt(0.0, top * 0.5, 0.0), (half * 2.0, top, depth), yaw, 0.1)

    def lying(self, name, x, z, dirx, dirz, length, r):
        """A log lying on the ground along (dirx, dirz), chocked with stones."""
        m = self.m("Props")
        ends = [(x + s * dirx * length * 0.5, z + s * dirz * length * 0.5) for s in (-1, 1)]
        pa, pb = [(e[0], max(self.g.at(*e), self.g.at(x, z) - 0.12) + r * 0.82, e[1]) for e in ends]
        m.log(pa, pb, r, FRAME, sides=10, rings=5, wobble=0.015)
        for t in (0.2, 0.8):
            p = [pa[k] + (pb[k] - pa[k]) * t for k in range(3)]
            for s in (-1, 1):
                q = (p[0] - dirz * s * r * 0.95, p[2] + dirx * s * r * 0.95)
                m.stone((q[0], self.g.at(*q) + 0.04, q[1]), (0.16, 0.13, 0.13))
        mid = [(pa[k] + pb[k]) * 0.5 for k in range(3)]
        yaw = math.degrees(math.atan2(-dirz, dirx))
        self.turned(name, mid, (length, r * 1.9, r * 1.9), (0.0, yaw, math.degrees(math.atan2(pb[1] - pa[1], length))))
        self.tbox(name, mid, (length, r * 2.0, r * 2.0), yaw, 0.1, collide=False)

    def stump(self, name, x, z, r=0.2, h=0.45):
        m = self.m("Props")
        g = self.g.at(x, z)
        m.log((x, g - 0.12, z), (x, g + 0.12, z), r * 1.14, TAR, sides=10, rings=2, wobble=0.0)
        m.log((x, g + 0.1, z), (x, g + h, z), r, FRAME, sides=10, rings=3, wobble=0.006)
        self.tbox(name, (x, g + h * 0.5, z), (r * 1.8, h, r * 1.8), 0.0, 0.1)
        return g + h

    def cask(self, x, z, radius, height, name, water):
        m = self.m("Props")
        y = self.g.at(x, z) - 0.03
        m.staves = True
        self.barrel(m, x, z, y, radius=radius, height=height, name=name)
        m.staves = False
        if water:
            m.log((x, y + height - 0.1, z), (x, y + height + 0.004, z), radius * 0.8, TAR, sides=10, rings=2, wobble=0.0)

    # -- the pit -----------------------------------------------------------------------------------
    def rubble_bay(self, wall, a0, a1):
        rng, y = self.rng, FLOOR - 0.15
        while TOP - 0.03 - y > 0.05:
            h = min(rng.uniform(0.11, 0.21), TOP - 0.03 - y)
            a = a0 + 0.4
            while a < a1 - 0.41:
                n = math.degrees(rng.uniform(0.15, 0.36) / (R + 0.2))
                if a1 - 0.4 - a - n < 1.2:
                    n = a1 - 0.4 - a
                x, z = at(a + n * 0.5, R + 0.25 + rng.uniform(-0.085, 0.04))
                wall.stone((x, y + h * 0.5 + rng.uniform(-0.015, 0.015), z), (math.radians(n) * (R + 0.2) * 0.97, h * 0.98, 0.34), yaw=math.radians(a + n * 0.5 + 90.0) + rng.uniform(-0.2, 0.2))
                a += n
            y += h
        (x0, z0), (x1, z1) = at(a0, R + 0.4), at(a1, R + 0.4)   # what shows between the stones is dark
        wall.beam((x0, (FLOOR + TOP) * 0.5 - 0.1, z0), (x1, (FLOOR + TOP) * 0.5 - 0.1, z1), 0.1, TOP - FLOOR + 0.1, TAR)

    def plank_bay(self, wall, a0, a1):
        rng, y = self.rng, FLOOR - 0.12
        while TOP - 0.02 - y > 0.06:
            h = rng.uniform(0.2, 0.31)
            if TOP - 0.02 - y - h < 0.12:
                h = TOP - 0.02 - y + rng.uniform(-0.02, 0.03)
            d, t = R + 0.17 + rng.uniform(-0.012, 0.012), rng.uniform(-0.012, 0.012)
            (x0, z0), (x1, z1) = at(a0, d), at(a1, d)
            wall.beam((x0, y + h * 0.5 - t, z0), (x1, y + h * 0.5 + t, z1), 0.06, h - 0.006, WOOD, extend=0.05)
            y += h

    def lining(self, name, span, rubble, way_x):
        """Half of the lining with its ledge, and the side of the way in that carries on from it at x `way_x`."""
        rng = self.rng
        east = way_x > CENTRE[0]
        self.piece(name, *at((span[0] + span[1]) * 0.5, R), base=FLOOR)
        wall, deck = self.m("Lining"), self.m("Deck")
        step = (span[1] - span[0]) / BAYS
        for i in range(BAYS + 1):   # the piles, and short ones lashed to their feet
            a = span[0] + step * i
            x, z = at(a, R + 0.02)
            top = HEAD - (0.0 if i % 2 else rng.uniform(0.05, 0.14))
            self.pile(wall, x, z, FLOOR - 0.35, top, rng.uniform(0.125, 0.15))
            self.lash(x, top - 0.16, z, 0.145)
            if i == (BAYS if east else 0):   # the way in stays clear
                continue
            for k in ((-1, 1) if i % 2 else (1,)):
                sx, sz = at(a + k * rng.uniform(2.5, 3.0), R - 0.15)
                h = rng.uniform(0.34, 0.66)
                self.pile(wall, sx, sz, FLOOR - 0.3, FLOOR + h, rng.uniform(0.105, 0.135), sides=8)
                self.lash(sx, FLOOR + h * 0.6, sz, 0.125, turns=2)
        for i in range(BAYS):
            a0, a1 = span[0] + step * i, span[0] + step * (i + 1)
            (self.rubble_bay if i in rubble else self.plank_bay)(wall, a0, a1)
            # one block per bay stands for the lining, the ledge and the earth under it
            am, half = (a0 + a1) * 0.5, math.radians(step * 0.5)
            near = R * math.cos(half) + 0.03
            x, z = at(am, (near + LEDGE_OUT) * 0.5)
            self.walk("Ledge_%d_Walk" % i, (x, (FLOOR - 0.4 + TOP) * 0.5, z), (LEDGE_OUT - near, TOP - FLOOR + 0.4, 2.0 * LEDGE_OUT * math.tan(half)), (0.0, -am, 0.0))
        # the ledge: short planks laid toward the pit's middle, running on past the arc's end as far as the way in
        inner = abs(way_x - CENTRE[0]) + 0.1
        a, end = (span[0], 74.0) if east else (106.0, span[1])
        while a < end - 0.2:
            w = rng.uniform(0.17, 0.235)
            da = math.degrees(w / LEDGE_OUT)
            c = a + da * 0.5
            r0 = R + 0.12
            if math.sin(math.radians(c)) > 0.9:
                r0 = max(r0, inner / max(abs(math.cos(math.radians(c))), 1e-3))
            r1 = LEDGE_OUT + rng.uniform(-0.08, 0.05)
            if r1 - r0 > 0.15:
                (x0, z0), (x1, z1) = at(c, r0), at(c, r1)
                y = TOP - 0.0275 + rng.uniform(-0.012, 0.0)
                deck.beam((x0, y, z0), (x1, y + rng.uniform(-0.006, 0.006), z1), w - 0.004, 0.055, WOOD)
            a += da * 0.97
        # the side of the way in
        s = 1.0 if east else -1.0
        z0, z1 = WAY_Z
        for z in (z0 + 0.95, z0 + 1.95, z1):
            top = WAY_TOP + rng.uniform(0.08, 0.22)
            self.pile(wall, way_x + s * 0.02, z, self.g.at(way_x, z) - 0.5, top, 0.115)
            self.lash(way_x + s * 0.02, top - 0.14, z, 0.115)
        y = FLOOR - 0.15
        while WAY_TOP - y > 0.06:
            h = rng.uniform(0.22, 0.3)
            if WAY_TOP - y - h < 0.12:
                h = WAY_TOP - y
            wall.beam((way_x + s * 0.15, y + h * 0.5, z0 - 0.06), (way_x + s * 0.15, y + h * 0.5 + rng.uniform(-0.015, 0.015), z1 + 0.12), 0.06, h - 0.006, WOOD)
            y += h
        self.solid("WayIn", (min(way_x - s * 0.08, way_x + s * 0.2), FLOOR - 0.3, z0 - 0.05), (max(way_x - s * 0.08, way_x + s * 0.2), WAY_TOP, z1 + 0.12))
        if not east:   # the dig left the north post of the boss's stand 0.1 m over the bank: a stone under its foot
            wall.stone((45.703, self.g.at(45.703, 26.844) + 0.03, 26.844), (0.46, 0.32, 0.42), yaw=0.4)
        self.end()

    # -- the gateway -------------------------------------------------------------------------------
    def gateway(self):
        rng = self.rng
        x0, x1, z = GATE
        mid = (x0 + x1) * 0.5
        self.piece("Gateway", mid, z)
        posts = self.m("Posts")
        for x in (x0, x1):   # the posts are split at the top: the lintel lies in the fork
            g = self.g.at(x, z)
            posts.log((x, g - 0.5, z), (x, LINTEL_Y, z), GATE_R, FRAME, sides=12, rings=7, wobble=0.014)
            for s in (-1, 1):
                top = LINTEL_Y + rng.uniform(0.46, 0.62)
                posts.beam((x + rng.uniform(-0.02, 0.02), LINTEL_Y - 0.1, z + s * 0.19), (x + rng.uniform(-0.04, 0.04), top, z + s * 0.215), 0.1, 0.22, FRAME, up=(1.0, 0.0, 0.0))
            self.lash(x, g + 0.5, z, GATE_R + 0.01, turns=4, tube=0.016)
            self.lash(x, LINTEL_Y - 0.28, z, GATE_R + 0.01, turns=5, tube=0.016)
            for s in (-1, 1):   # crossed lashing over the lintel
                for side in (-1, 1):
                    zz = z + side * (GATE_R + 0.09)
                    self.cord((x - 0.2 * s, LINTEL_Y - 0.12, zz), (x + 0.2 * s, LINTEL_Y + 0.38, zz), parts=1, radius=0.016)
            self.tbox("Post_W" if x == x0 else "Post_E", (x, (g + LINTEL_Y) * 0.5, z), (GATE_R * 1.9, LINTEL_Y - g, GATE_R * 1.9), 0.0, 0.1)
        first, sides, rings = len(posts.verts), 12, 11   # one bowed trunk, thinner at its east end
        posts.log((mid - 2.0, LINTEL_Y + 0.17, z), (mid + 2.0, LINTEL_Y + 0.17, z), 0.17, FRAME, sides=sides, rings=rings, wobble=0.006)
        for i in range(rings * sides):
            t = (i // sides) / (rings - 1)
            bx, by, bz = posts.verts[first + i]
            up = 0.1 * math.sin(math.pi * t) ** 2 + 0.02 * math.sin(t * 11.0)
            off = to_blender((0.0, up, 0.03 * math.sin(t * 7.0)))
            posts.verts[first + i] = (bx + off[0], by + off[1], bz + off[2])
        self.tbox("Lintel", (mid, LINTEL_Y + 0.2, z), (4.0, 0.34, 0.34))
        for dx, w, ln, mat in ((-1.0, 0.11, 0.6, RAG), (-0.72, 0.15, 0.82, LINEN), (-0.42, 0.1, 0.55, RAG), (-0.05, 0.12, 0.9, RAG),
                               (0.36, 0.17, 0.7, LINEN), (0.66, 0.1, 0.5, RAG), (0.95, 0.14, 0.85, PATCH)):
            self.strip(mid + dx, LINTEL_Y + 0.24, z - 0.2, w, ln + 0.2, mat)
        # the sill, and boards laid across the way down
        walk = self.m("Deck")
        for dz in (-0.13, 0.12):
            g = self.g.at(mid, z + dz)
            walk.box((x0 + 0.16, g - 0.06, z + dz - 0.11), (x1 - 0.16, g + 0.05, z + dz + 0.11), 0, FRAME)
        zz = z - 0.55
        while zz > WAY_Z[0] + 0.25:
            xa, xb = WAY[0] + 0.3 + rng.uniform(0.0, 0.16), WAY[1] - 0.3 - rng.uniform(0.0, 0.16)
            g0, g1 = self.g.at(mid, zz - 0.1), self.g.at(mid, zz + 0.1)
            ga, gb = self.g.at(xa, zz), self.g.at(xb, zz)
            f = Frame((0.5 * (xa + xb), max((g0 + g1) * 0.5, (ga + gb) * 0.5), zz), rng.uniform(-2.5, 2.5), math.degrees(math.atan2(g1 - g0, 0.2)),
                      math.degrees(math.atan2(gb - ga, xb - xa)))
            f.box(walk, ((xa - xb) * 0.5, -0.04, -0.1), ((xb - xa) * 0.5, 0.035, 0.1), 0, WOOD)
            zz -= rng.uniform(0.36, 0.46)
        self.end()

        # the leaf hangs level on the west post, pushed open over the way down, tied to a post there
        a, b = (51.1, 32.72), (50.86, 30.65)
        self.piece("GateLeaf", a[0], a[1], base=0.66)
        m = self.m("Rails")
        self.hurdle(m, a, b, 0.7, 0.7, 1.1, "Leaf", stake_up=0.05, posts=False)
        for y in (0.72, 1.8):
            m.log((a[0], y, a[1] + 0.06), (b[0], y, b[1] - 0.06), 0.035, FRAME, sides=6, rings=3, wobble=0.004)
        for p in (a, b):
            m.log((p[0], 0.62, p[1]), (p[0], 1.9, p[1]), 0.04, FRAME, sides=6, rings=2, wobble=0.0)
        g = self.g.at(b[0], b[1] - 0.12)
        m.log((b[0] - 0.02, g - 0.4, b[1] - 0.12), (b[0] - 0.02, 1.95, b[1] - 0.12), 0.06, FRAME, sides=7, rings=3, wobble=0.006)
        for y in (0.82, 1.7):
            self.cord((a[0] - 0.02, y, a[1] - 0.02), (a[0] + 0.02, y + 0.02, a[1] + 0.16), parts=1, radius=0.02)
            self.lash(b[0] - 0.01, y, b[1] - 0.07, 0.085, turns=2)
        self.end()

        for name, p, q in (("Wing_W", (50.86, 33.03), (48.8, 33.2)), ("Wing_E", (54.14, 33.03), (56.0, 33.2))):
            self.piece(name, *p)
            self.hurdle(self.m("Rails"), p, q, self.g.at(*p), self.g.at(*q), 1.2, "Wing", stake_up=0.2)
            self.end()
        for name, (x, zb) in zip(("FireBasket_W", "FireBasket_E"), BASKETS):
            self.piece(name, x, zb)
            self.basket(x, zb)
            self.end()

    def basket(self, x, z):
        """An iron fire basket on three legs crossing under it, full of charred wood."""
        rng = self.rng
        iron, coal = self.m("Iron"), self.m("Props")
        g = self.g.at(x, z)
        top = g + 1.42
        for k in range(3):
            a = 2.0 * math.pi * k / 3 + 0.4
            foot = (x + 0.32 * math.cos(a), z + 0.32 * math.sin(a))
            iron.beam((foot[0], self.g.at(*foot) - 0.05, foot[1]), (x - 0.13 * math.cos(a), top - 0.36, z - 0.13 * math.sin(a)), 0.028, 0.028, IRON)
        for k in range(10):
            a = 2.0 * math.pi * k / 10
            c, s = math.cos(a), math.sin(a)
            iron.beam((x + 0.13 * c, top - 0.38, z + 0.13 * s), (x + 0.23 * c, top + 0.03, z + 0.23 * s), 0.03, 0.01, IRON, up=(c, 0.0, s))
        for y, r in ((top - 0.37, 0.13), (top - 0.19, 0.18), (top - 0.02, 0.222), (top - 0.78, 0.055)):
            iron.ring((x, y, z), r, 0.013, IRON, segs=10, sides=4)
        coal.log((x, top - 0.36, z), (x, top - 0.16, z), 0.15, CHARCOAL, sides=8, rings=2, wobble=0.0)
        for k in range(5):
            a = rng.uniform(0.0, math.pi)
            coal.log((x - 0.15 * math.cos(a), top - 0.16 + k * 0.03, z - 0.15 * math.sin(a)), (x + 0.15 * math.cos(a), top - 0.1 + k * 0.03, z + 0.15 * math.sin(a)),
                     0.034, CHARCOAL, sides=5, rings=2, wobble=0.0)
        self.light("Fire", x, top + 0.2, z)
        self.tbox("Basket", (x, (g + top) * 0.5, z), (0.42, top - g, 0.42), 0.0, 0.1)

    # -- the fighters' corner ----------------------------------------------------------------------
    def drop(self, a, b, ya, yb, gap):
        """A canvas wall hung from a (x, z; height ya) to b (yb), nearly to the ground."""
        nc, nr = 12, 7
        d = norm((-(b[1] - a[1]), 0.0, b[0] - a[0]))
        grid = []
        for r in range(nr + 1):
            t, row = r / nr, []
            for c in range(nc + 1):
                u = c / nc
                x, z = a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u
                low = self.g.at(x, z) + gap + 0.05 * math.sin(c * 2.1)
                top = ya + (yb - ya) * u
                bulge = (0.05 * math.sin(c * 1.4 + r * 0.6) + 0.02 * math.sin(c * 3.7)) * t
                row.append((x + d[0] * bulge, top - (top - low) * t, z + d[2] * bulge))
            grid.append(row)
        self.cloth(grid, CANVAS)

    def lean_to(self):
        x0, x1, zb, zf = LEAN
        self.piece("LeanTo", (x0 + x1) * 0.5, (zb + zf) * 0.5)
        m = self.m("Posts")
        for x in (x0 + 0.15, x1 - 0.15):
            for z, top in ((zb + 0.1, LEAN_Y[0] - 0.02), (zf - 0.2, LEAN_Y[1] - 0.06)):
                g = self.g.at(x, z)
                m.log((x, g - 0.4, z), (x, top + 0.1, z), 0.07, FRAME, sides=7, rings=4, wobble=0.012)
                self.lash(x, top - 0.1, z, 0.075, turns=2)
                self.solid("Post_%d%d" % (x > 46.0, z > 34.0), (x - 0.07, g, z - 0.07), (x + 0.07, top, z + 0.07), block=0.1)
        for z, y in ((zb + 0.1, LEAN_Y[0] - 0.03), (zf - 0.2, LEAN_Y[1] - 0.07)):
            m.log((x0 - 0.2, y, z), (x1 + 0.25, y + 0.02, z), 0.05, FRAME, sides=7, rings=5, wobble=0.015)
        for x in (x0 + 0.15, (x0 + x1) * 0.5, x1 - 0.15):
            m.log((x, LEAN_Y[0] - 0.02, zb - 0.1), (x, LEAN_Y[1] - 0.04, zf + 0.1), 0.035, FRAME, sides=6, rings=3, wobble=0.008)

        def roof(u, t, up=0.0):   # u along x, t from back to front; it sags between the poles
            sag = 0.07 * math.sin(math.pi * t) * abs(math.sin(2.0 * math.pi * u)) + 0.012 * math.sin(u * 37.0 + t * 9.0)
            edge = 0.06 * math.sin(u * 23.0) if t in (0.0, 1.0) else 0.0
            return (x0 - 0.12 + (x1 - x0 + 0.24) * u, LEAN_Y[0] + (LEAN_Y[1] - LEAN_Y[0]) * t + 0.03 - sag + up, zb - 0.1 + (zf - zb + 0.25) * t + edge)

        self.cloth([[roof(u / 16, t / 8) for u in range(17)] for t in range(9)], CANVAS)
        for u0, u1, t0, t1, mat in ((0.1, 0.32, 0.35, 0.75, PATCH), (0.55, 0.72, 0.1, 0.5, TARP), (0.74, 0.95, 0.55, 0.95, PATCH)):
            self.cloth([[roof(u0 + (u1 - u0) * i / 6, t0 + (t1 - t0) * j / 5, 0.025) for i in range(7)] for j in range(6)], mat)
        self.drop((x0 + 0.05, zb + 0.03), (x1 - 0.05, zb + 0.03), LEAN_Y[0], LEAN_Y[0], 0.06)
        self.drop((x0 + 0.08, zb + 0.05), (x0 + 0.08, zf - 0.25), LEAN_Y[0], LEAN_Y[1] - 0.08, 0.1)
        for px, w, h, y in ((45.5, 0.6, 0.55, 1.6), (47.3, 0.45, 0.6, 1.5)):
            self.cloth([[(px + w * (i / 3 - 0.5), y + h * (0.5 - j / 3), zb + 0.11 + 0.01 * math.sin(i * 2.0)) for i in range(4)] for j in range(4)], PATCH)
        low = self.g.at((x0 + x1) * 0.5, zb)
        self.solid("Back", (x0, low - 0.3, zb - 0.03), (x1, LEAN_Y[0], zb + 0.07), block=0.1)
        self.solid("West", (x0 + 0.03, low - 0.3, zb), (x0 + 0.13, LEAN_Y[0], zf - 0.3), block=0.1)
        run, rise = zf - zb, LEAN_Y[1] - LEAN_Y[0]
        self.turned("Roof", ((x0 + x1) * 0.5, (LEAN_Y[0] + LEAN_Y[1]) * 0.5, (zb + zf) * 0.5), (x1 - x0, 0.05, math.hypot(run, rise)), (-math.degrees(math.atan2(rise, run)), 0.0, 0.0))
        self.end()

    def corner(self):
        rng = self.rng
        self.lean_to()

        self.piece("FightersBench", 45.75, 33.75)
        g = self._o[1]
        self.seat(self.m("Props"), Frame((45.75, g, 33.75)), 0.9, 0.32, 0.44, "Bench")
        self.cloth([[(45.3 + 0.1 * i, g + 0.45 + 0.006 * math.sin(i * 2.2) - 0.11 * max(0, j - 2), 33.72 + (0.0, 0.1, 0.2, 0.205, 0.21)[j]) for i in range(4)] for j in range(5)], RAG)
        self.end()

        self.piece("BandageTable", 47.4, 34.0)
        m, g = self.m("Props"), self._o[1]
        top = g + 0.77
        for z0, z1 in m.rows(33.7, 34.3, 0.17):
            m.box((46.85, top - 0.05, z0 + 0.003), (47.95, top, z1 - 0.003), 0, WOOD)
        for x in (46.98, 47.82):
            m.box((x - 0.035, top - 0.13, 33.75), (x + 0.035, top - 0.05, 34.25), 2, FRAME)
            for z in (33.79, 34.21):
                m.box((x - 0.035, self.g.at(x, z) - 0.08, z - 0.035), (x + 0.035, top - 0.05, z + 0.035), 1, FRAME)
        for x, z, yaw, up in ((47.1, 33.95, 0.2, 0.05), (47.12, 34.06, 0.2, 0.05), (47.11, 34.005, 0.25, 0.135)):   # rolled bandages
            c, s = 0.12 * math.cos(yaw), 0.12 * math.sin(yaw)
            m.log((x - c, top + up, z - s), (x + c, top + up, z + s), 0.05, LINEN, sides=7, rings=2, wobble=0.0)
        self.cloth([[(47.34 + 0.08 * i, top + 0.008 - 0.1 * max(0, j - 2), (34.12, 34.22, 34.305, 34.31, 34.315)[j]) for i in range(4)] for j in range(5)], LINEN)
        self.jar(m, 47.62, top, 34.1, 0.075, 0.24, EARTH)
        m.log((47.78, top, 33.88), (47.78, top + 0.07, 33.88), 0.12, FRAME, sides=10, rings=2, wobble=0.0)
        m.log((47.78, top + 0.05, 33.88), (47.78, top + 0.074, 33.88), 0.095, TAR, sides=10, rings=2, wobble=0.0)
        self.solid("Table", (46.85, g, 33.7), (47.95, top, 34.3), block=0.1)
        self.end()

        a, b = RACK
        self.piece("ClubRail", (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5)
        m, g = self.m("Props"), self._o[1]
        for p in (a, b):
            h = self.g.at(*p)
            m.log((p[0], h - 0.35, p[1]), (p[0], g + 1.12, p[1]), 0.05, FRAME, sides=7, rings=3, wobble=0.006)
            self.lash(p[0], g + 0.93, p[1], 0.055, turns=2)
        m.log((a[0] - 0.15, g + 1.0, a[1] + 0.055), (b[0] + 0.15, g + 1.0, b[1] + 0.055), 0.04, FRAME, sides=7, rings=3, wobble=0.006)
        for i in range(4):   # clubs leaning on the rail
            t = 0.16 + 0.22 * i
            x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            foot = (x + rng.uniform(-0.05, 0.05), z + 0.38)
            p, q = (foot[0], self.g.at(*foot) + 0.02, foot[1]), (x, g + 1.12, z + 0.09)
            knee = [p[k] + (q[k] - p[k]) * 0.55 for k in range(3)]
            m.log(p, knee, 0.048, WOOD, sides=7, rings=2, wobble=0.0)
            m.log(knee, q, 0.026, WOOD, sides=6, rings=2, wobble=0.0)
        self.between("Rail", a, b, g, g + 1.05, 0.14, 0.2)
        self.end()

        self.piece("WaterButt", *BUTT)
        self.cask(BUTT[0], BUTT[1], 0.36, 0.95, "Butt", water=True)
        self.end()

    # -- the crowd's ground ------------------------------------------------------------------------
    def betting(self):
        rng = self.rng
        x, z = TABLE
        self.piece("BettingTable", x, z)
        m = self.m("Props")
        z0, z1 = z - 1.1, z + 1.1
        top = self.g.at(x, z0) + 0.9
        for a, b in m.rows(x - 0.35, x + 0.35, 0.17):
            e = rng.uniform(-0.03, 0.03)
            m.box((a + 0.003, top - 0.06, z0 + e), (b - 0.003, top, z1 + e), 2, WOOD)
        for zz in (z0 + 0.25, z1 - 0.25):
            m.box((x - 0.3, top - 0.14, zz - 0.04), (x + 0.3, top - 0.06, zz + 0.04), 0, FRAME)
            for s in (-1, 1):
                m.box((x + s * 0.25 - 0.045, self.g.at(x + s * 0.25, zz) - 0.12, zz - 0.045), (x + s * 0.25 + 0.045, top - 0.06, zz + 0.045), 1, FRAME)
        m.box((x - 0.03, top - 0.62, z0 + 0.25), (x + 0.03, top - 0.54, z1 - 0.25), 2, FRAME)
        self.solid("Counter", (x - 0.35, min(self.g.at(x, z0), self.g.at(x, z1)), z0), (x + 0.35, top, z1), block=0.1)
        f = Frame((x + 0.03, top, z - 0.45), 12.0)   # the money box and a jug
        f.box(m, (-0.13, 0.0, -0.19), (0.13, 0.15, 0.19), 2, TAR)
        f.box(m, (-0.14, 0.15, -0.2), (0.14, 0.2, 0.2), 2, TAR)
        for s in (-0.1, 0.1):
            f.box(self.m("Iron"), (-0.145, 0.0, s - 0.015), (0.145, 0.205, s + 0.015), 2, IRON, mode="iron")
        self.jar(m, x - 0.08, top, z + 0.35, 0.08, 0.24, EARTH)
        # the tally board on two posts
        b0, b1 = z - 0.7, z + 0.7
        for zz in (b0, b1):
            m.log((BOARD_X, self.g.at(BOARD_X, zz) - 0.4, zz), (BOARD_X, top + 1.15, zz), 0.055, FRAME, sides=7, rings=4, wobble=0.008)
        for y0, y1 in m.rows(top + 0.12, top + 1.0, 0.16):
            m.box((BOARD_X - 0.095, y0 + 0.002, b0 - 0.08), (BOARD_X - 0.06, y1 - 0.002, b1 + 0.08), 2, TAR)
        face = BOARD_X - 0.098
        for row in range(5):   # tallies in fives, scratched pale
            y, zz = top + 0.86 - row * 0.15, b1 - 0.1
            for group in range(rng.randrange(2, 5)):
                n = 5 if group < 2 else rng.randrange(2, 5)
                for k in range(min(n, 4)):
                    m.box((face - 0.002, y - 0.045, zz - 0.004), (face + 0.004, y + 0.04, zz + 0.004), 1, LINEN)
                    zz -= 0.035
                if n == 5:
                    m.beam((face - 0.001, y - 0.035, zz + 0.155), (face - 0.001, y + 0.03, zz + 0.02), 0.006, 0.008, LINEN)
                zz -= 0.06
        self.solid("Board", (BOARD_X - 0.1, self.g.at(BOARD_X, b1), b0 - 0.1), (BOARD_X + 0.06, top + 1.1, b1 + 0.1), block=0.1, collide=False)
        self.solid("Board_Planks", (BOARD_X - 0.1, top + 0.12, b0 - 0.08), (BOARD_X + 0.06, top + 1.0, b1 + 0.08))
        for i, zz in enumerate((b0, b1)):
            self.solid("Board_Post_%d" % i, (BOARD_X - 0.055, self.g.at(BOARD_X, zz), zz - 0.055), (BOARD_X + 0.055, top + 1.15, zz + 0.055))
        m.beam((BOARD_X, top + 1.08, b0), (BOARD_X - 0.3, top + 1.1, b0), 0.04, 0.05, FRAME)
        self.lantern("Lantern", BOARD_X - 0.27, top + 1.06, b0, (-1.0, 0.0, 0.0))
        self.stump("Stump", 55.0, 36.75, r=0.17, h=0.46)
        self.end()

        self.piece("BettingCask", 55.02, 37.75)
        self.cask(55.02, 37.75, 0.28, 0.82, "Cask", water=False)
        self.end()

    def crowd(self):
        rng = self.rng
        fx, fz = FIRE
        self.piece("CrowdFire", fx, fz)
        m, g = self.m("Props"), self._o[1]
        for i in range(14):
            a = 2.0 * math.pi * i / 14 + rng.uniform(-0.06, 0.06)
            r = 0.6 + rng.uniform(-0.05, 0.05)
            m.stone((fx + r * math.cos(a), g + 0.05, fz + r * math.sin(a)), (rng.uniform(0.17, 0.25), rng.uniform(0.13, 0.2), rng.uniform(0.14, 0.2)), yaw=a + math.pi * 0.5 + rng.uniform(-0.5, 0.5))
        m.log((fx, g - 0.05, fz), (fx, g + 0.045, fz), 0.52, ASH, sides=12, rings=2, wobble=0.0)
        m.log((fx, g, fz), (fx, g + 0.065, fz), 0.28, CHARCOAL, sides=9, rings=2, wobble=0.0)
        for i in range(6):   # half-burnt billets leaning together
            a = 2.0 * math.pi * i / 6 + rng.uniform(-0.2, 0.2)
            m.log((fx + 0.34 * math.cos(a), g + 0.06, fz + 0.34 * math.sin(a)), (fx - 0.04 * math.cos(a), g + rng.uniform(0.26, 0.34), fz - 0.04 * math.sin(a)), 0.042, CHARCOAL, sides=6, rings=2, wobble=0.0)
        self.light("Fire", fx, g + 0.5, fz)
        self.tbox("Ring", (fx, g + 0.09, fz), (1.2, 0.18, 1.2), 0.0, 0.2)
        self.end()
        for name, deg, ln in (("FireLog_W", 200.0, 1.9), ("FireLog_S", 285.0, 1.8)):
            a = math.radians(deg)
            x, z = fx + 1.75 * math.cos(a), fz + 1.75 * math.sin(a)
            self.piece(name, x, z)
            self.lying("Log", x, z, -math.sin(a), math.cos(a), ln, 0.2)
            self.end()
        x, z = fx - 0.9, fz + 1.6
        self.piece("FireBench", x, z)
        self.seat(self.m("Props"), Frame((x, self._o[1], z), -28.0), 0.8, 0.32, 0.45, "Bench")
        self.end()
        self.piece("FireCask", 47.9, 41.4)
        self.cask(47.9, 41.4, 0.3, 0.82, "Cask", water=False)
        self.end()

    # -- the cheap side, the washing place, the lookout --------------------------------------------
    def cheap(self):
        for i, (a, r, ln) in enumerate(SEATS):
            x, z = at(a, r)
            t = math.radians(a + 90.0)
            self.piece("LogSeat_%d" % (i + 1), x, z)
            self.lying("Log", x, z, math.cos(t), math.sin(t), ln, 0.21)
            self.end()
        x, z = at(*STUMP)
        self.piece("Stump", x, z)
        top = self.stump("Stump", x, z, r=0.22)
        self.jar(self.m("Props"), x + 0.05, top, z - 0.04, 0.06, 0.2, EARTH)
        self.end()

    def washing(self):
        rng = self.rng
        self.piece("WashSteps", 64.9, 26.8)
        deck, pegs = self.m("Deck"), self.m("Props")
        for i in range(STEPS):
            z = 24.5 + 0.66 * i
            x = 64.8 + 0.2 * (z - 24.2) / 5.4 + rng.uniform(-0.06, 0.06)
            top = self.g.at(x, z + 0.12) + 0.1
            for z0, z1 in ((z - 0.21, z - 0.005), (z + 0.005, z + 0.21)):
                deck.box((x - 0.72, top - 0.07, z0), (x + 0.72 + rng.uniform(-0.03, 0.03), top, z1), 0, WOOD)
            for s in (-1, 1):   # pegs on the downhill side hold the plank
                pegs.log((x + s * 0.55, top - 0.4, z + 0.245), (x + s * 0.55, top + 0.015, z + 0.245), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
            self.walk("Step_%d_Walk" % i, (x, top - 0.1, z), (1.44, 0.2, 0.42))
        self.end()

        x, z = MAT
        self.piece("WashPlace", x, z)
        deck, m = self.m("Deck"), self.m("Props")
        f = Frame((x, -1.4, z), 54.0)
        for s in (-0.5, 0.5):
            f.log(m, (s, -0.1, -0.66), (s, -0.1, 0.66), 0.06, FRAME, sides=7, rings=3)
        for k in range(4):
            e = rng.uniform(-0.05, 0.05)
            f.box(deck, (-0.75 + e, -0.04, -0.6 + 0.3 * k + 0.008), (0.75 + e, 0.015, -0.6 + 0.3 * (k + 1) - 0.008), 0, WOOD)
        self.walk("Mat_Walk", (x, -1.485, z), (1.5, 0.2, 1.2), (0.0, 54.0, 0.0))
        sx, sz = 66.45, 32.5
        g = self.g.at(sx, sz)
        for dx, dz, y, size, yaw in ((-0.16, -0.05, 0.08, (0.34, 0.3, 0.36), 0.9), (0.17, 0.06, 0.07, (0.32, 0.28, 0.34), 0.2), (0.0, 0.0, 0.29, (0.74, 0.15, 0.46), 0.5)):
            m.stone((sx + dx, g + y, sz + dz), size, yaw=yaw)   # a slab on two stones
        self.tbox("Stone", (sx, g + 0.18, sz), (0.55, 0.46, 0.42), -28.0, 0.1)
        bx, bz = 65.95, 31.5
        m.log((bx, -1.385, bz), (bx, -1.1, bz), 0.15, FRAME, sides=10, rings=2, wobble=0.0)
        m.log((bx, -1.13, bz), (bx, -1.096, bz), 0.125, TAR, sides=10, rings=2, wobble=0.0)
        m.ring((bx, -1.3, bz), 0.15, 0.01, ROPE, segs=10, sides=4)
        self.end()

        a, b = LINE
        self.piece("RagLine", (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5)
        m = self.m("Props")
        for p in (a, b):
            g = self.g.at(*p)
            m.log((p[0], g - 0.4, p[1]), (p[0], 0.42, p[1]), 0.05, FRAME, sides=7, rings=4, wobble=0.012)
            self.solid("Post_W" if p is a else "Post_E", (p[0] - 0.06, g, p[1] - 0.06), (p[0] + 0.06, 0.4, p[1] + 0.06), block=0.1)
        self.cord((a[0], 0.3, a[1]), (b[0], 0.3, b[1]), sag=0.06, parts=6)
        ln = math.hypot(b[0] - a[0], b[1] - a[1])
        d = ((b[0] - a[0]) / ln, (b[1] - a[1]) / ln)
        for t, w, h, mat in ((0.17, 0.36, 0.72, LINEN), (0.39, 0.26, 0.5, RAG), (0.6, 0.42, 0.85, LINEN), (0.83, 0.28, 0.45, PATCH)):
            self.strip(a[0] + (b[0] - a[0]) * t, 0.31 - 0.24 * t * (1.0 - t), a[1] + (b[1] - a[1]) * t, w, h, mat, along=d)
        self.end()

    def lookout(self):
        x, z, yaw = LOOKOUT
        self.piece("LookoutBench", x, z)
        self.seat(self.m("Props"), Frame((x, self._o[1], z), yaw), 0.75, 0.34, 0.45, "Bench")
        self.end()
        self.piece("LookoutFence", *HURDLE[1])
        m = self.m("Rails")
        for i, (p, q) in enumerate(zip(HURDLE, HURDLE[1:])):
            self.hurdle(m, p, q, self.g.at(*p), self.g.at(*q), 0.9, "Hurdle_%d" % i, stake_up=0.16)
        self.end()

    def build(self):
        self.lining("Lining_E", EAST, RUBBLE_EAST, WAY[1])
        self.lining("Lining_W", WEST, RUBBLE_WEST, WAY[0])
        self.gateway()
        self.corner()
        self.betting()
        self.crowd()
        self.cheap()
        self.washing()
        self.lookout()
        self.anchor("floor", CENTRE[0], CENTRE[1], FLOOR, R)   # world x, z, y, radius of the lining's face
        self.anchor("gate", *GATE, LINTEL_Y)                   # post x, post x, z, the lintel's underside
        self.anchor("ledge", TOP, R, LEDGE_OUT)


def own_materials():
    out = []
    for name, colour in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = colour
            bsdf.inputs["Roughness"].default_value = 0.9
        out.append(m)
    return out


def main():
    out = os.path.dirname(_HERE)
    site = Pit(Ground(os.path.join(_HERE, "fight_pit_ground.json"), "heights"))
    site.build()

    name = "FightPit"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in site.pieces.values():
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
    mats = materials() + own_materials()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "anchors": site.anchors}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("fight pit:", result)
