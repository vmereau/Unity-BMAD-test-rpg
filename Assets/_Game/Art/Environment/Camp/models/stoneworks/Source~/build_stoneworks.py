"""Area 1 Stoneworks yard: the masons' lodge (a rubble-stone room and an open cutting bay), the sharpening lean-to,
the stone yard (four stacks, the saw, rough blocks), the loading bank and its derrick, the masons' row (five huts on
a stone footing) and its fire corner, the weighing beam, a loaded sledge, the tool store, the tally post and the ox
pen's structures, built piece by piece.

Run in Blender (5.x):  blender -b -P build_stoneworks.py
or from a session:      runpy.run_path(r"...\\build_stoneworks.py", run_name="__main__")

Writes  ../Stoneworks.fbx, ../Stoneworks.json (pieces with their colliders, walk surfaces, Not Walkable volumes,
        lights and beds; the anchors StoneworksBuilder and the tests read) and Stoneworks.blend (the built objects
        only: this script is the source).

The mesh helpers, the materials and the FBX export are the warehouse's, and the piece helpers (frames, boards, lean
roofs, barrels, troughs, the parts-file boxes) are the fishery's: this script loads ../../fishery/Source~/
build_fishery.py as a library, which loads the warehouse's (Camp/CLAUDE.md -> One wood, by construction). In Unity
two slots are remapped for this model (StoneworksBuilder.Slots): Wh_ShinglePale is dressed stone, Wh_Tarp straw.

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z). The yard is nearly flat (world
y 0.49 in the west to 0.62 from x 33 east): `Ground` is that plane, each piece stands on it at its own origin and
its feet reach 0.3 m below. Each piece is modelled round its own origin, unturned: the parts file gives its position
and yaw. Sizes the game depends on are the constants of the first block (STONEWORKS_CONCEPTS.md -> Build brief).
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_FISH = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "fishery", "Source~", "build_fishery.py"),
                       run_name="fishery_lib")
Fishery, Frame, I, _Meshes, _LIB = (_FISH[n] for n in ("Fishery", "Frame", "I", "_Meshes", "_LIB"))
Mesh, norm, cross, materials, export = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = (
    _LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
STONE = PALE                          # remapped to dressed stone in the model importer
STRAW = TARP                          # remapped to straw

# --- Build brief (world x, z) ---------------------------------------------------------------------
CENTRE = (35.5, -12.5)               # the layout's stone-lodge: the prefab's origin
LODGE = (34.5, -12.5)                # the lodge's centre, a metre west of it (clear of the weighing beam's lane)
LODGE_HALF = (6.0, 4.0)
LODGE_WALL = 3.0                     # top of the rubble walls above the lodge's floor
LODGE_T = 0.5                        # wall thickness
LODGE_PART = (-0.75, -0.25)          # the partition between room and bay: x from, x to
LODGE_PITCH = 30.0
DOOR_WEST = (1.5, 2.7, 2.1)          # in the west wall: z from, z to, head
DOOR_BAY = (1.2, 2.4, 2.1)           # in the partition
LOW_WALL = 1.2                       # the unfinished east wall
BAY_ROOF = (3.02, 2.55)              # underside of the lean-to at the south wall and over the posts
SHARPEN = (27.6, -14.6)
STACKS = ((23.6, -12.6, 4.0, (0.8, 0.4, 1.2), 3, 3), (26.3, -13.3, -6.0, (0.6, 0.3, 0.9), 4, 4),
          (23.4, -9.4, 85.0, (1.0, 0.45, 0.8), 2, 3), (26.2, -8.6, 0.0, (0.7, 0.35, 1.3), 3, 2))   # x, z, yaw, block, along, courses
SAW = (25.0, -5.5, 0.0)
ROUGH = (22.6, -3.9)                 # south of the road lane (z -2.7 .. 1.3)
BANK = (34.5, -17.3)                 # 5 x 1.6 m against the lodge's south wall
BANK_TOP = 0.7
DERRICK = (37.8, -17.3)
HUTS = ((23.0, 6.5, -0.3), (28.0, 6.5, 0.3), (33.0, 6.5, -0.3), (38.0, 6.5, 0.3), (43.0, 6.5, -0.3))   # x, z, the door's offset
HUT_HALF = (2.0, 1.75)               # across the ridge (x), along it (z)
HUT_FLOOR = 0.25                     # on a rubble footing
HUT_EAVE = 1.95
HUT_PITCH = 22.0
HUT_DOOR = 1.0
DOOR_HEAD = 2.1                      # above the floor
FIRE = (35.5, 3.1)
BEAM = (43.2, -5.2, 6.0)
SLEDGE = (31.6, -6.4, 4.0)
STORE = (47.9, 5.5)
TALLY_HUT = (51.8, 2.2, -0.3)
TALLY_BOARD = (53.6, -0.6)
WASH = (49.0, 0.9, 90.0)
PEN = (46.9, -18.3, -59.7)           # 14 x 4.8 m: its x runs along the palisade, its z toward the yard
PEN_HALF = (7.0, 2.4)
PEN_SHELTER = (-4.5, -0.4)           # in the pen's frame
PEN_STORE = (5.8, -0.6)
PEN_TROUGH = (-1.0, 1.6)
OXEN = ((-1.5, -0.5), (2.0, 0.1))    # the animal placeholders Sites keeps, in the pen's frame

WALL_BOX = 0.2
NOT_WALKABLE = ("Roof", "Props", "Furniture")
IGNORED = ("Iron", "Chips", "Straw", "Rope", "Marks", "Rushes", "Hang")   # everything else (Frame, Walls, Stone, Floor) is baked as it is


class Ground:
    """The yard's ground: flat from x 33 east, falling 13 cm to the west."""

    @staticmethod
    def at(x, z):
        return min(0.62, max(0.49, 0.49 + (x - 21.0) * 0.0105))


class Stoneworks(Fishery):
    def __init__(self, seed=29):
        super().__init__(Ground(), seed)

    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "beds": [],
                   "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def pen_world(self, x, z):
        a = math.radians(PEN[2])
        return (PEN[0] + x * math.cos(a) + z * math.sin(a), PEN[1] - x * math.sin(a) + z * math.cos(a))

    # -- stone -------------------------------------------------------------------------------------
    def face(self, m, a, b, y0, y1, out, holes=(), top_of=None):
        """Random rubble on the upright face a -> b (x, z) from y0 to y1; `out` is the way the face looks. `holes`:
        (from, to, y from, y to) along the line. A stone has no back face: the wall's core stands behind it."""
        rng = self.rng
        dx, dz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dz)
        ux, uz = dx / length, dz / length
        az = (out[0], 0.0, out[1])
        y = y0
        while y < y1 - 0.06:
            h = min(rng.uniform(0.17, 0.34), y1 - y)
            if y1 - (y + h) < 0.12:
                h = y1 - y
            spans = [(0.0, length)]
            for s0, s1, ya, yb in holes:
                if y + h > ya + 0.01 and y < yb - 0.01:
                    spans = [p for lo, hi in spans for p in ((lo, min(hi, s0)), (max(lo, s1), hi)) if p[1] - p[0] > 0.05]
            for lo, hi in spans:
                s = lo
                while s < hi - 0.01:
                    w = rng.uniform(0.3, 0.78)
                    if hi - (s + w) < 0.22:
                        w = hi - s
                    mid = s + w * 0.5
                    if top_of is None or y + h <= top_of(mid) + 0.05:
                        back = 0.13 + rng.uniform(-0.05, 0.03)
                        c = (a[0] + ux * mid - out[0] * back, y + h * 0.5, a[1] + uz * mid - out[1] * back)
                        along = norm((ux + out[0] * rng.uniform(-0.08, 0.08), rng.uniform(-0.06, 0.06), uz + out[1] * rng.uniform(-0.08, 0.08)))
                        m.framed(c, along, (0.0, 1.0, 0.0), az, (w * 0.5 + 0.01, h * 0.5 + 0.008, 0.15), 0, RUBBLE,
                                 skip=((2, 0),), mode="stone", jitter=0.18)
                    s += w
            y += h

    def wall(self, name, x0, x1, z0, z1, top, sides, holes=(), foot=-0.3, solid=True):
        """A rubble wall on the rectangle x0..x1, z0..z1: a core and a stone face on each of `sides` ('S', 'N', 'W',
        'E'). `holes`: (from, to, head) along its long axis, in the piece's frame: doorways from the foot up."""
        m = self.m("Walls")
        along_x = (x1 - x0) >= (z1 - z0)
        a0, a1 = (x0, x1) if along_x else (z0, z1)
        cuts = sorted(holes)
        segments, at = [], a0
        for h0, h1, head in cuts:
            segments.append((at, h0, foot, top, ""))
            segments.append((h0, h1, head, top, "_Header"))
            at = h1
        segments.append((at, a1, foot, top, ""))
        for k, (s0, s1, ya, yb, tag) in enumerate(segments):
            if s1 - s0 < 0.02:
                continue
            lo, hi = ((s0, ya, z0), (s1, yb, z1)) if along_x else ((x0, ya, s0), (x1, yb, s1))
            inset = [0.07, 0.0, 0.07]
            m.box([lo[i] + inset[i] for i in range(3)], [hi[i] - inset[i] - (0.02 if i == 1 else 0.0) for i in range(3)], 0, RUBBLE, mode="stone")
            if solid:
                self.solid("%s%s_%d" % (name, tag, k), lo, hi)
        for side in sides:
            a, b, out = {"S": ((x0, z0), (x1, z0), (0.0, -1.0)), "N": ((x0, z1), (x1, z1), (0.0, 1.0)),
                         "W": ((x0, z0), (x0, z1), (-1.0, 0.0)), "E": ((x1, z0), (x1, z1), (1.0, 0.0))}[side]
            long_side = (side in "SN") == along_x
            self.face(m, a, b, foot, top, out, [(h0 - a0, h1 - a0, foot, head) for h0, h1, head in cuts] if long_side else ())

    def quoins(self, x, z, dx, dz, top, foot=-0.3):
        """Squared corner stones at (x, z) of a wall running `dx` along x and `dz` along z from it, long and short in turn."""
        m, rng = self.m("Stone"), self.rng
        y, k = foot, 0
        while y < top - 0.05:
            h = min(rng.uniform(0.27, 0.36), top - y)
            lx, lz = (0.66, 0.36) if k % 2 else (0.36, 0.66)
            lo = (min(x - dx * 0.05, x + dx * lx), y + 0.006, min(z - dz * 0.05, z + dz * lz))
            hi = (max(x - dx * 0.05, x + dx * lx), y + h - 0.006, max(z - dz * 0.05, z + dz * lz))
            mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
            m.framed(mid, (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0), [(hi[i] - lo[i]) * 0.5 for i in range(3)], 0, STONE, mode="stone", jitter=0.03)
            y += h
            k += 1

    def jambs(self, along_x, line0, line1, a, head, foot=-0.05):
        """Squared stones up one side of a doorway through a wall from line0 to line1; `a` is the opening's edge and
        its sign the side the stones lie on."""
        m, rng = self.m("Stone"), self.rng
        side = 1.0 if a[1] > 0 else -1.0
        y, k = foot, 0
        while y < head - 0.05:
            h = min(rng.uniform(0.28, 0.38), head - y)
            w = 0.46 if k % 2 else 0.28
            s0, s1 = sorted((a[0] - side * 0.02, a[0] + side * w))
            lo, hi = ((s0, y + 0.006, line0 - 0.05), (s1, y + h - 0.006, line1 + 0.05)) if along_x else ((line0 - 0.05, y + 0.006, s0), (line1 + 0.05, y + h - 0.006, s1))
            mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
            m.framed(mid, (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0), [(hi[i] - lo[i]) * 0.5 for i in range(3)], 0, STONE, mode="stone", jitter=0.03)
            y += h
            k += 1

    def block(self, m, f, c, size, mat=STONE, jitter=0.03, yaw=0.0):
        g = f.sub(c, yaw=yaw)
        m.framed(g.o, g.ax, g.ay, g.az, (size[0] * 0.5, size[1] * 0.5, size[2] * 0.5), 0, mat, mode="stone", jitter=jitter)

    def chips(self, m, x, z, radius, count, y=0.0, heap=0.0):
        """Stone chips: a low heap (if any) and loose chips thinning outward."""
        rng = self.rng
        for k in range(int(heap * 40)):   # the heap: offcuts thrown on one another
            a, r = rng.uniform(0.0, 2.0 * math.pi), radius * 0.3 * rng.uniform(0.0, 1.0)
            s = rng.uniform(0.16, 0.3)
            f = Frame((x + r * math.cos(a), y + 0.04 + heap * (1.0 - r / (radius * 0.3)) * rng.uniform(0.3, 1.0), z + r * math.sin(a)),
                      yaw=rng.uniform(0.0, 180.0), pitch=rng.uniform(-25.0, 25.0), roll=rng.uniform(-25.0, 25.0))
            m.framed(f.o, f.ax, f.ay, f.az, (s, s * 0.45, s * 0.7), 0, STONE, mode="stone", jitter=0.25)
        for _ in range(count):
            a, r = rng.uniform(0.0, 2.0 * math.pi), radius * math.sqrt(rng.uniform(0.05, 1.0))
            s = rng.uniform(0.07, 0.16)
            m.framed((x + r * math.cos(a), y + 0.02, z + r * math.sin(a)), (math.cos(a), 0.0, math.sin(a)), (0.0, 1.0, 0.0), (-math.sin(a), 0.0, math.cos(a)),
                     (s, 0.03, s * 0.7), 0, STONE, mode="stone", jitter=0.3, skip=((1, 0),))

    # -- timber ------------------------------------------------------------------------------------
    def gable_roof(self, ridge, hc, hr, eave, pitch, r_mid=0.0, over_c=0.24, over_r=0.2, name="Roof"):
        """Rough boards down both slopes on pole rafters. `ridge` is the axis the ridge runs along ('x' or 'z'), `hc`
        the half span across it, `hr` the half length, `r_mid` the roof's middle along the ridge."""
        roof, frame, rng = self.m("Roof"), self.m("Frame"), self.rng
        t = math.radians(pitch)
        C, S, T = math.cos(t), math.sin(t), math.tan(t)

        def P(c, y, r):
            return (c, y, r) if ridge == "z" else (r, y, c)

        peak = eave + hc * T + 0.02
        slope, length = (hc + over_c) / C, (hr + over_r) * 2.0
        axis = P(0.0, 0.0, 1.0)
        for side in (-1, 1):
            down, normal = P(side * C, -S, 0.0), P(side * S, C, 0.0)
            k = 0
            for ra, rb in roof.rows(r_mid - length * 0.5, r_mid + length * 0.5, 0.16):
                lift = 0.022 if k % 2 else 0.0
                ln = slope + rng.uniform(-0.1, 0.05)
                o = [down[i] * ln * 0.5 + normal[i] * (0.014 + lift) + axis[i] * (ra + rb) * 0.5 for i in range(3)]
                o[1] += peak
                roof.framed(o, down, normal, axis, (ln * 0.5, 0.014, (rb - ra) * 0.5 + (0.01 if k % 2 else -0.003)), 0, WOOD)
                k += 1
            n = max(3, int(2.0 * hr / 1.1) + 1)
            for i in range(n):
                r = r_mid - hr + 0.1 + i * (2.0 * hr - 0.2) / (n - 1)
                a = [-normal[j] * 0.05 + axis[j] * r for j in range(3)]
                a[1] += peak
                frame.log(a, [a[j] + down[j] * (slope - 0.08) for j in range(3)], 0.045, FRAME, sides=6, rings=2, wobble=0.0)
            for part in (0.32, 0.76):
                o = [down[i] * slope * part + normal[i] * 0.06 + axis[i] * r_mid for i in range(3)]
                o[1] += peak
                roof.framed(o, axis, normal, down, (length * 0.5 + 0.05, 0.018, 0.035), 0, FRAME)
            mid = P(side * hc * 0.5, eave + hc * T * 0.5 + 0.04, r_mid)
            size = (slope, 0.14, length) if ridge == "z" else (length, 0.14, slope)
            euler = (0.0, 0.0, -side * pitch) if ridge == "z" else (side * pitch, 0.0, 0.0)
            self.turned("%s_%s" % (name, "A" if side < 0 else "B"), mid, size, euler)
        roof.log(P(0.0, peak + 0.05, r_mid - length * 0.5 - 0.05), P(0.0, peak + 0.05, r_mid + length * 0.5 + 0.05), 0.06, FRAME, sides=7, rings=4, wobble=0.01)
        return peak + 0.11

    def roof_stones(self, ridge, hc, eave, pitch, spots):
        """Small flat offcuts weighing a roof: (across, along) each."""
        roof, T = self.m("Roof"), math.tan(math.radians(pitch))
        for c, r in spots:
            y = eave + (hc - abs(c)) * T + 0.1
            p = (c, y, r) if ridge == "z" else (r, y, c)
            roof.stone(p, (self.rng.uniform(0.24, 0.34), 0.09, self.rng.uniform(0.18, 0.26)))

    def leaf(self, name, hinge, yaw, w, h):
        """A ledged and braced plank door standing open: it runs along +x of a frame at `hinge`, turned `yaw`."""
        walls, iron, rng = self.m("Walls"), self.m("Iron"), self.rng
        f = Frame(hinge, yaw=yaw)
        for x0, x1 in walls.rows(0.0, w, 0.17):
            f.box(walls, (x0 + 0.003, rng.uniform(0.0, 0.015), -0.04), (x1 - 0.003, h + rng.uniform(-0.01, 0.01), -0.005), 1, WOOD)
        for y in (0.3, h - 0.3):
            f.box(walls, (0.03, y - 0.06, -0.075), (w - 0.03, y + 0.06, -0.04), 0, FRAME)
            f.box(iron, (0.0, y - 0.022, -0.083), (0.34, y + 0.022, -0.075), 0, IRON, mode="iron")
        f.beam(walls, (0.08, 0.38, -0.058), (w - 0.08, h - 0.38, -0.058), 0.035, 0.1, FRAME, up=(0.0, 0.0, 1.0))
        self.turned(name, f.pt(w * 0.5, h * 0.5, -0.04), (w, h, 0.09), (0.0, yaw, 0.0))

    def bench(self, m, f, hx, hz, top, thick=0.07, leg=0.1):
        """A heavy trestle top of split planks in frame `f`, long along its x."""
        for z0, z1 in m.rows(-hz, hz, 0.17):
            ln = hx + self.rng.uniform(-0.03, 0.03)
            f.box(m, (-ln, top - thick, z0 + 0.003), (ln, top, z1 - 0.003), 0, WOOD)
        for sx in (-1, 1):
            for sz in (-1, 1):
                x, z = sx * (hx - 0.16), sz * (hz - 0.09)
                f.box(m, (x - leg * 0.5, -0.12, z - leg * 0.5), (x + leg * 0.5, top - thick, z + leg * 0.5), 1, FRAME)
            f.box(m, (sx * (hx - 0.16) - 0.03, top * 0.35, -hz + 0.09), (sx * (hx - 0.16) + 0.03, top * 0.35 + 0.08, hz - 0.09), 2, FRAME)
        f.box(m, (-hx + 0.16, top * 0.35 + 0.08, -0.035), (hx - 0.16, top * 0.35 + 0.15, 0.035), 0, FRAME)

    def lantern(self, name, p, out):
        self._p["lanterns"].append({"name": name, "position": [round(c, 3) for c in p], "out": list(out)})

    def light(self, name, p):
        self._p["lights"].append({"name": name, "position": [round(c, 3) for c in p]})

    # -- the lodge ---------------------------------------------------------------------------------
    def lodge(self):
        rng = self.rng
        (hx, hz), H, T = LODGE_HALF, LODGE_WALL, LODGE_T
        p0, p1 = LODGE_PART
        self.piece("Lodge", LODGE[0], LODGE[1], 0.0, base=0.62)
        frame, walls, roof, stone, floor, props, furn, iron, chips = (self.m(n) for n in ("Frame", "Walls", "Roof", "Stone", "Floor", "Props", "Furniture", "Iron", "Chips"))
        w0, w1, wh = DOOR_WEST
        b0, b1, bh = DOOR_BAY
        # walls: the room's four, the bay's back, the unfinished east wall
        self.wall("Wall_South", -hx, hx, -hz, -hz + T, H, "SN")
        self.wall("Wall_West", -hx, -hx + T, -hz + T, hz - T, H, "WE", holes=((w0, w1, wh),))
        self.wall("Wall_North", -hx, p1, hz - T, hz, H, "SN")
        self.wall("Wall_Partition", p0, p1, -hz + T, hz - T, H, "WE", holes=((b0, b1, bh),))
        self.wall("Wall_East", hx - T, hx, -hz + T, 1.5, LOW_WALL, "WEN")
        for _ in range(9):   # its ragged top: the next course, never laid
            z = rng.uniform(-hz + T + 0.2, 1.2)
            walls.stone((hx - T * 0.5 + rng.uniform(-0.08, 0.08), LOW_WALL + 0.09, z), (rng.uniform(0.3, 0.5), rng.uniform(0.14, 0.24), rng.uniform(0.28, 0.4)))
        for x, z, dx, dz in ((-hx, -hz, 1, 1), (-hx, hz, 1, -1), (p1, hz, -1, -1), (hx, -hz, -1, 1)):
            self.quoins(x, z, dx, dz, H)
        self.quoins(hx, 1.5, -1, -1, LOW_WALL + 0.35)       # the pier that ends the low wall
        self.jambs(False, -hx, -hx + T, (w0, -1), wh)
        self.jambs(False, -hx, -hx + T, (w1, 1), wh)
        self.jambs(False, p0, p1, (b0, -1), bh)
        self.jambs(False, p0, p1, (b1, 1), bh)
        frame.box((-hx - 0.04, wh, w0 - 0.3), (-hx + T + 0.04, wh + 0.2, w1 + 0.3), 2, FRAME)     # lintels
        frame.box((p0 - 0.04, bh, b0 - 0.3), (p1 + 0.04, bh + 0.2, b1 + 0.3), 2, FRAME)
        # the room's roof: ridge east-west, gables boarded above the rubble
        tan = math.tan(math.radians(LODGE_PITCH))
        mid = (-hx + p1) * 0.5
        half = (p1 + hx) * 0.5
        for z in (-hz + T * 0.5, hz - T * 0.5):   # wall plates
            frame.box((-hx, H - 0.02, z - 0.1), (p1, H + 0.12, z + 0.1), 0, FRAME)
        ridge = self.gable_roof("x", hz, half, H + 0.1, LODGE_PITCH, r_mid=mid, name="Roof_Room")
        for x in (-hx + 0.06, p1 - 0.06):
            self.boards(walls, False, -hz + 0.1, hz - 0.1, x, lambda z: H + 0.1 + (hz - abs(z)) * tan, H - 0.04)
            self.solid("Gable_%s" % ("West" if x < mid else "East"), (x - 0.1, H, -hz + 1.0), (x + 0.1, H + (hz - 1.0) * tan, hz - 1.0))
        for z in (-1.4, 1.4):   # tie beams
            frame.box((-hx + T, H - 0.12, z - 0.07), (p0, H + 0.02, z + 0.07), 0, FRAME)
        # the room: an earth floor, the tracing floor, the tool board, a chest, templates, the master's table
        floor.box((-hx + T, -0.3, -hz + T), (p0, 0.03, hz - T), 0, EARTH, skip=((1, 0),), mode="stone")
        self.walk("Floor_Walk", ((-hx + T + p0) * 0.5, -0.07, 0.0), (p0 + hx - T, 0.2, 2.0 * (hz - T)))
        for a, b in ((-hx, -hx + T), (p0, p1)):   # thresholds
            floor.box((a, -0.3, (w0 if a < p0 else b0)), (b, 0.03, (w1 if a < p0 else b1)), 0, RUBBLE, skip=((1, 0),), mode="stone")
        self.walk("Step_West", (-hx + T * 0.5, -0.07, (w0 + w1) * 0.5), (T + 0.3, 0.2, w1 - w0))
        self.walk("Step_Bay", ((p0 + p1) * 0.5, -0.07, (b0 + b1) * 0.5), (T + 0.3, 0.2, b1 - b0))
        tx0, tx1, tz0, tz1 = -5.2, -2.5, -3.2, -0.2
        floor.box((tx0, 0.0, tz0), (tx1, 0.075, tz1), 0, STONE, skip=((1, 0),), mode="stone")
        furn.box((tx0 + 0.3, 0.08, tz1 - 0.5), (tx0 + 2.3, 0.1, tz1 - 0.42), 0, WOOD)       # a straightedge on it
        bx0, bx1 = -4.8, -1.6
        for y0, y1 in furn.rows(1.0, 2.0, 0.17):
            furn.box((bx0, y0 + 0.003, -hz + T), (bx1, y1 - 0.003, -hz + T + 0.035), 0, WOOD)
        for y in (1.35, 1.8):
            furn.box((bx0 + 0.1, y, -hz + T + 0.035), (bx1 - 0.1, y + 0.04, -hz + T + 0.075), 0, FRAME)
        x = bx0 + 0.3
        while x < bx1 - 0.2:   # chisels and mallets on the pegs
            ln = rng.uniform(0.2, 0.3)
            iron.box((x - 0.012, 1.8 - ln, -hz + T + 0.08), (x + 0.012, 1.8, -hz + T + 0.1), 1, IRON, mode="iron")
            if rng.random() < 0.3:
                furn.box((x + 0.1, 1.22, -hz + T + 0.08), (x + 0.24, 1.33, -hz + T + 0.19), 0, FRAME)
                furn.box((x + 0.155, 1.0, -hz + T + 0.11), (x + 0.185, 1.22, -hz + T + 0.14), 1, WOOD)
            x += rng.uniform(0.2, 0.34)
        self.crate(furn, -1.45, 0.0, -hz + T + 0.4, 0.6, 4.0)
        self.solid("Chest", (-1.8, 0.0, -hz + T + 0.05), (-1.1, 0.5, -hz + T + 0.75), block=0.1)
        for k, z in enumerate((-1.9, -1.2)):   # moulding templates leaning on the partition
            lean = Frame((p0 - 0.02, 0.0, z), roll=10.0 + k * 4.0)
            lean.box(furn, (-0.03, 0.0, -0.4), (0.0, 1.5 - k * 0.3, 0.4), 1, WOOD)
        table = Frame((-3.3, 0.0, hz - T - 0.5))
        self.bench(furn, table, 0.95, 0.4, 0.8)
        self.solid("Table", (-4.25, 0.0, hz - T - 0.9), (-2.35, 0.8, hz - T - 0.1), block=0.1)
        furn.log((-2.7, 0.8, hz - T - 0.45), (-2.7, 0.83, hz - T - 0.45), 0.07, FRAME, sides=7, rings=2, wobble=0.0)
        furn.log((-2.7, 0.83, hz - T - 0.45), (-2.7, 0.92, hz - T - 0.45), 0.018, STRAW, sides=5, rings=2, wobble=0.0)
        self.light("RoomCandle", (-2.7, 1.1, hz - T - 0.6))
        furn.log((-3.3, 0.0, hz - T - 1.35), (-3.3, 0.44, hz - T - 1.35), 0.17, FRAME, sides=8, rings=2, wobble=0.0)
        # the bay: a lean-to on posts, two bankers, offcuts, the scaffold inside the low wall, a lantern
        self.lean_roof_z(roof, -hz + T - 0.1, hz - 0.05, BAY_ROOF[0], BAY_ROOF[1], p1 + 0.05, hx, "Roof_Bay")
        posts = ((2.7, hz - 0.2), (hx - 0.25, hz - 0.2), (hx - 0.25, 1.25))
        for k, (x, z) in enumerate(posts):
            foot = LOW_WALL + 0.3 if k == 2 else -0.3
            frame.box((x - 0.11, foot, z - 0.11), (x + 0.11, BAY_ROOF[1] - 0.14 + (0.1 if k == 2 else 0.0), z + 0.11), 1, FRAME)
            if k < 2:
                self.solid("Post_%d" % k, (x - 0.11, 0.0, z - 0.11), (x + 0.11, BAY_ROOF[1], z + 0.11))
        frame.box((p1, BAY_ROOF[1] - 0.14, hz - 0.31), (hx, BAY_ROOF[1] + 0.02, hz - 0.09), 0, FRAME)
        frame.box((hx - 0.36, BAY_ROOF[1] - 0.04, -hz + T), (hx - 0.14, BAY_ROOF[1] + 0.12, hz - 0.1), 2, FRAME)
        for k, (x, z, yaw, size) in enumerate(((1.7, -1.2, 0.0, (1.0, 0.55, 0.6)), (4.0, 0.9, 90.0, (1.1, 0.5, 0.55)))):
            f = Frame((x, 0.0, z), yaw=yaw)
            self.bench(props, f, 0.9, 0.42, 0.78, thick=0.09, leg=0.13)
            self.block(props, f, (0.05, 0.78 + size[1] * 0.5, 0.0), size, yaw=rng.uniform(-8.0, 8.0))
            props.box(f.pt(-0.75, 0.78, -0.3), f.pt(-0.45, 0.9, -0.18), 0, FRAME)          # a mallet
            iron.box(f.pt(-0.7, 0.78, 0.15), f.pt(-0.45, 0.8, 0.18), 0, IRON, mode="iron")   # a chisel
            r = 0.95 if yaw == 0.0 else 0.5
            self.solid("Banker_%d" % k, (x - r, 0.0, z - (1.45 - r)), (x + r, 0.8, z + (1.45 - r)), block=0.1)
        for _ in range(7):   # offcuts against the partition
            s = rng.uniform(0.2, 0.42)
            self.block(props, I, (p1 + 0.3 + rng.uniform(0.0, 0.5), s * 0.3, rng.uniform(-0.6, 0.9)), (s, s * 0.6, s * 0.8), jitter=0.2, yaw=rng.uniform(0.0, 180.0))
        sx = hx - T - 0.3
        for z in (-3.1, -1.2, 0.7):
            frame.log((sx, -0.2, z), (sx + rng.uniform(-0.04, 0.04), 2.9, z), 0.045, FRAME, sides=6, rings=3, wobble=0.01)
            frame.log((sx - 0.75, -0.2, z), (sx - 0.75, 2.9, z), 0.045, FRAME, sides=6, rings=3, wobble=0.01)
            frame.log((sx - 0.85, 1.55, z + 0.05), (sx + 0.1, 1.55, z + 0.05), 0.035, FRAME, sides=6, rings=2, wobble=0.0)
        for xa, xb in frame.rows(sx - 0.7, sx - 0.05, 0.2):
            frame.box((xa + 0.004, 1.59, -3.3), (xb - 0.004, 1.63, 0.9), 2, WOOD)
        self.solid("Scaffold", (sx - 0.85, 0.0, -3.2), (sx + 0.1, 1.7, 0.8), block=0.1)
        self.lantern("BayLantern", (2.7, 2.05, hz - 0.03), (0.0, 0.0, 1.0))
        self.chips(chips, 3.6, hz + 1.0, 1.7, 60, heap=0.2)
        self.chips(chips, 2.6, -2.0, 0.9, 22)
        self.end()
        self.anchor("lodgeDoorWest", w0, w1, wh, -hx + T * 0.5)      # the lodge's frame: z from, z to, head, x
        self.anchor("lodgeDoorBay", b0, b1, bh, (p0 + p1) * 0.5)
        self.anchor("lodgeRoom", -hx + T, p0, -hz + T, hz - T, H)
        self.anchor("lodgeRidgeWorldY", 0.62 + ridge)

    def sharpening(self):
        self.piece("SharpeningLeanTo", *SHARPEN)
        frame, roof, props, iron = (self.m(n) for n in ("Frame", "Roof", "Props", "Iron"))
        self.lean_roof_x(roof, -1.05, 0.85, 1.9, 2.35, -1.7, 1.7, "Roof")
        for z in (-1.6, 1.6):
            frame.box((-0.98, -0.3, z - 0.07), (-0.84, 1.9, z + 0.07), 1, FRAME)
        frame.box((-0.98, 1.78, -1.7), (-0.84, 1.9, 1.7), 2, FRAME)
        g = Frame((-0.1, 0.0, -0.6))   # the grindstone in its trough frame, a treadle under it
        for sz in (-1, 1):
            g.box(props, (-0.55, 0.0, sz * 0.2 - 0.04), (0.55, 0.08, sz * 0.2 + 0.04), 0, FRAME)
            for sx in (-1, 1):
                g.box(props, (sx * 0.45 - 0.04, 0.08, sz * 0.2 - 0.04), (sx * 0.45 + 0.04, 0.62, sz * 0.2 + 0.04), 1, FRAME)
            g.box(props, (-0.55, 0.62, sz * 0.2 - 0.04), (0.55, 0.7, sz * 0.2 + 0.04), 0, FRAME)
        g.log(props, (0.0, 0.72, -0.07), (0.0, 0.72, 0.07), 0.4, RUBBLE, sides=14, rings=2, wobble=0.0)
        g.log(iron, (0.0, 0.72, -0.3), (0.0, 0.72, 0.3), 0.02, IRON, sides=5, rings=2, wobble=0.0)
        g.box(props, (-0.2, 0.05, 0.3), (0.5, 0.09, 0.42), 0, WOOD)
        self.solid("Grindstone", (-0.65, 0.0, -0.9), (0.45, 1.1, -0.3), block=0.1)
        self.trough(props, Frame((0.05, 0.0, 0.95), yaw=90.0), 0.55, 0.0)
        self.solid("QuenchTrough", (-0.2, 0.0, 0.4), (0.3, 0.36, 1.5), block=0.1)
        props.box((0.82, 1.25, -0.2), (0.86, 1.6, 1.2), 2, WOOD)      # the chisel rack on the lodge's wall
        for k in range(7):
            z = -0.05 + k * 0.18
            iron.box((0.78, 1.3, z - 0.012), (0.8, 1.3 + self.rng.uniform(0.16, 0.28), z + 0.012), 1, IRON, mode="iron")
        self.end()

    # -- the stone yard ----------------------------------------------------------------------------
    def stacks(self):
        rng = self.rng
        for k, (x, z, yaw, (L, Hh, W), n, courses) in enumerate(STACKS):
            self.piece("Stack_%d" % k, x, z, yaw)
            props = self.m("Props")
            total = n * (L + 0.03)
            for bz in (-W * 0.3, W * 0.3):
                props.box((-total * 0.5 - 0.15, -0.1, bz - 0.07), (total * 0.5 + 0.15, 0.12, bz + 0.07), 0, FRAME)
            for c in range(courses):
                count = n - (1 if c == courses - 1 and n > 2 else 0)
                start = -count * (L + 0.03) * 0.5 + (rng.uniform(-0.1, 0.1) if c else 0.0)
                for i in range(count):
                    self.block(props, I, (start + (i + 0.5) * (L + 0.03), 0.12 + Hh * (c + 0.5) + c * 0.006, rng.uniform(-0.03, 0.03)),
                               (L, Hh, W * rng.uniform(0.93, 1.0)), yaw=rng.uniform(-1.5, 1.5))
            self.solid("Stack", (-total * 0.5, 0.0, -W * 0.5), (total * 0.5, 0.12 + courses * Hh, W * 0.5), block=0.15)
            self.chips(self.m("Chips"), rng.uniform(-0.5, 0.5), -W * 0.5 - 0.4, 0.7, 10)
            self.end()

    def saw(self):
        self.piece("StoneSaw", *SAW)
        frame, props, iron, chips = (self.m(n) for n in ("Frame", "Props", "Iron", "Chips"))
        for sx in (-1, 1):
            x = sx * 1.5
            frame.box((x - 0.1, -0.3, -0.1), (x + 0.1, 2.4, 0.1), 1, FRAME)
            for sz in (-1, 1):
                frame.beam((x, 1.75, sz * 0.08), (x, -0.15, sz * 1.0), 0.1, 0.1, FRAME, up=(1.0, 0.0, 0.0))
            self.solid("Post_%s" % ("W" if sx < 0 else "E"), (x - 0.12, 0.0, -0.6), (x + 0.12, 2.4, 0.6), block=0.05)
        frame.log((-1.85, 2.46, 0.0), (1.85, 2.46, 0.0), 0.09, FRAME, sides=7, rings=3, wobble=0.01)
        frame.box((-1.5, 1.05, -0.04), (1.5, 1.15, 0.04), 0, FRAME)
        for bz in (-0.3, 0.3):
            props.box((-0.95, -0.1, bz - 0.07), (0.95, 0.12, bz + 0.07), 0, FRAME)
        self.block(props, I, (0.0, 0.52, 0.0), (1.6, 0.8, 0.8))
        self.solid("Block", (-0.8, 0.0, -0.4), (0.8, 0.92, 0.4), block=0.1)
        # the frame saw: a long blade in a wooden bow, slung from the beam, resting in its cut
        frame.box((-1.2, 0.98, -0.015), (1.2, 1.02, 0.015), 0, WOOD)
        iron.box((-1.15, 0.72, -0.004), (1.15, 0.86, 0.004), 0, IRON, mode="iron")
        for sx in (-1, 1):
            frame.box((sx * 1.17 - 0.02, 0.7, -0.02), (sx * 1.17 + 0.02, 1.02, 0.02), 1, WOOD)
            self.m("Rope").log((sx * 0.6, 1.02, 0.0), (sx * 0.6, 2.4, 0.0), 0.012, ROPE, sides=4, rings=2, wobble=0.0)
        self.barrel(props, 2.1, 0.75, y=-0.03, name="Cask")
        chips.log((0.0, -0.04, 0.0), (0.0, 0.015, 0.0), 1.1, STONE, sides=11, rings=2, wobble=0.0)   # slurry
        self.chips(chips, 0.2, 0.1, 1.6, 26)
        self.end()

    def rough(self):
        rng = self.rng
        self.piece("RoughBlocks", *ROUGH)
        props = self.m("Props")
        for k, (x, z, yaw, size) in enumerate(((-0.6, 0.0, 25.0, (1.4, 0.7, 0.8)), (1.1, 0.5, 70.0, (1.1, 0.6, 0.75)), (0.3, -1.3, 110.0, (0.9, 0.5, 0.6)))):
            f = Frame((x, size[1] * 0.5 - 0.06, z), yaw=yaw, roll=rng.uniform(-5.0, 5.0))
            props.framed(f.o, f.ax, f.ay, f.az, (size[0] * 0.5, size[1] * 0.5, size[2] * 0.5), 0, RUBBLE, mode="stone", jitter=0.12)
            n = 4
            for i in range(n):   # the wedge holes along one top edge
                wx = -size[0] * 0.5 + (i + 0.6) * size[0] / n
                f.box(props, (wx - 0.045, size[1] * 0.5 - 0.07, size[2] * 0.5 - 0.11), (wx + 0.045, size[1] * 0.5 + 0.012, size[2] * 0.5 + 0.02), 0, TAR)
            r = max(size[0], size[2]) * 0.5
            self.solid("Block_%d" % k, (x - r * 0.8, 0.0, z - r * 0.8), (x + r * 0.8, size[1], z + r * 0.8), block=0.1)
        self.end()

    def bank(self):
        rng = self.rng
        self.piece("LoadingBank", *BANK, 0.0, base=0.6)
        stone, props = self.m("Stone"), self.m("Props")
        top = BANK_TOP
        stone.box((-2.5, -0.3, -0.8), (2.5, top - 0.06, 0.8), 0, RUBBLE, skip=((1, 0),), mode="stone")
        walls = self.m("Walls")
        self.face(walls, (-2.5, -0.8), (2.5, -0.8), -0.3, top - 0.04, (0.0, -1.0))
        self.face(walls, (2.5, -0.8), (2.5, 0.8), -0.3, top - 0.04, (1.0, 0.0))
        z = -0.8
        while z < 0.8 - 0.05:   # flat stones on top
            d = min(rng.uniform(0.42, 0.62), 0.8 - z)
            x = -2.5
            while x < 2.5 - 0.05:
                w = min(rng.uniform(0.45, 0.8), 2.5 - x)
                stone.stone((x + w * 0.5, top - 0.06, z + d * 0.5), (w * 1.04, 0.14, d * 1.04), yaw=rng.uniform(-0.1, 0.1))
                x += w
            z += d
        self.walk("Bank_Walk", (0.0, top - 0.1, 0.0), (5.0, 0.2, 1.6))
        run = 2.2
        pitch = math.degrees(math.atan2(top + 0.05, run))
        ramp = Frame((-2.5 - run * 0.5, (top - 0.05) * 0.5, 0.0), roll=pitch)
        ramp.box(stone, (-run * 0.56, -0.5, -0.8), (run * 0.56, 0.0, 0.8), 0, EARTH, mode="stone")
        self.walk("Ramp_Walk", (-2.5 - run * 0.5, (top - 0.05) * 0.5 - 0.1, 0.0), (math.hypot(run, top) + 0.1, 0.2, 1.6), (0.0, 0.0, pitch))
        for x in (-1.5, -0.7, 0.1):
            props.log((x, top + 0.08, -0.6), (x, top + 0.08, 0.6), 0.075, FRAME, sides=7, rings=3, wobble=0.006)
        self.block(props, I, (-0.7, top + 0.16 + 0.3, 0.0), (1.2, 0.6, 0.8), yaw=3.0)
        self.solid("Block", (-1.3, top, -0.4), (-0.1, top + 0.78, 0.4), block=0.05)
        props.beam((1.3, top + 0.03, -0.3), (2.3, top + 0.1, 0.5), 0.06, 0.06, FRAME)     # a lever
        self.end()
        self.piece("Derrick", *DERRICK, 0.0, base=0.6)
        frame, rope, iron = self.m("Frame"), self.m("Rope"), self.m("Iron")
        for a, b in (((-0.8, 0.0, 0.0), (0.8, 0.0, 0.0)), ((0.0, 0.0, -0.8), (0.0, 0.0, 0.8))):
            frame.beam((a[0], 0.05, a[2]), (b[0], 0.05, b[2]), 0.16, 0.16, FRAME)
        frame.log((0.0, 0.0, 0.0), (0.0, 3.8, 0.0), 0.09, FRAME, sides=7, rings=5, wobble=0.012)
        for x, z in ((0.75, 0.0), (-0.75, 0.0), (0.0, 0.75), (0.0, -0.75)):
            frame.beam((x, 0.12, z), (x * 0.08, 1.5, z * 0.08), 0.08, 0.08, FRAME)
        tip = (-1.7, 3.55, -0.35)
        frame.log((0.0, 1.2, 0.0), tip, 0.06, FRAME, sides=6, rings=4, wobble=0.01)
        rope.log((0.0, 3.7, 0.0), tip, 0.014, ROPE, sides=4, rings=2, wobble=0.0)
        rope.log(tip, (tip[0], 1.5, tip[2]), 0.014, ROPE, sides=4, rings=2, wobble=0.0)
        iron.box((tip[0] - 0.02, 1.32, tip[2] - 0.02), (tip[0] + 0.02, 1.5, tip[2] + 0.02), 1, IRON, mode="iron")
        iron.box((tip[0] - 0.02, 1.32, tip[2] - 0.02), (tip[0] + 0.1, 1.36, tip[2] + 0.02), 0, IRON, mode="iron")
        self.solid("Mast", (-0.14, 0.0, -0.14), (0.14, 3.8, 0.14), block=0.3)
        self.end()

    # -- the masons' row ---------------------------------------------------------------------------
    def hut(self, name, wx, wz, door, bed=True, base=None):
        rng = self.rng
        (hc, hr), FL, eave = HUT_HALF, HUT_FLOOR, HUT_EAVE
        tan = math.tan(math.radians(HUT_PITCH))
        self.piece(name, wx, wz, 0.0, base=base)
        frame, walls, stone, floor, furn = (self.m(n) for n in ("Frame", "Walls", "Stone", "Floor", "Furniture"))
        d0, d1, head = door - HUT_DOOR * 0.5, door + HUT_DOOR * 0.5, FL + DOOR_HEAD
        # the footing: dry rubble, spreading a little wider than the wall
        stone.box((-hc - 0.06, -0.35, -hr - 0.06), (hc + 0.06, FL - 0.03, hr + 0.06), 0, RUBBLE, skip=((1, 0),), mode="stone")
        for a, b, out in (((-hc - 0.16, -hr - 0.16), (hc + 0.16, -hr - 0.16), (0.0, -1.0)), ((-hc - 0.16, -hr - 0.16), (-hc - 0.16, hr + 0.16), (-1.0, 0.0)),
                          ((hc + 0.16, -hr - 0.16), (hc + 0.16, hr + 0.16), (1.0, 0.0))):
            self.face(stone, a, b, -0.3, FL - 0.02, out)
        floor.box((-hc + 0.08, FL - 0.1, -hr + 0.08), (hc - 0.08, FL + 0.02, hr - 0.08), 0, EARTH, skip=((1, 0),), mode="stone")
        self.walk("Floor_Walk", (0.0, FL - 0.08, 0.0), (hc * 2.0 - 0.16, 0.2, hr * 2.0 - 0.16))
        stone.stone((door, 0.04, -hr - 0.55), (1.3, 0.18, 0.7), yaw=rng.uniform(-0.06, 0.06))      # a doorstep
        self.walk("Step_Door", (door, 0.03, -hr - 0.5), (1.3, 0.2, 0.8))
        self.walk("Sill_Door", (door, FL - 0.08, -hr), (HUT_DOOR, 0.2, 0.5))

        def under(x):
            return eave + (hc - abs(x)) * tan

        P = 0.12
        for sx in (-1, 1):
            for sz in (-1, 1):
                x, z = sx * (hc - P * 0.5), sz * (hr - P * 0.5)
                frame.box((x - P * 0.5, FL - 0.05, z - P * 0.5), (x + P * 0.5, eave - 0.1, z + P * 0.5), 1, FRAME)
            frame.box((sx * (hc - P * 0.5) - P * 0.5, eave - 0.1, -hr), (sx * (hc - P * 0.5) + P * 0.5, eave, hr), 2, FRAME)
            self.boards(walls, False, -hr + P, hr - P, sx * (hc - 0.03), eave - 0.01, FL - 0.06)
        self.boards(walls, True, -hc + 0.01, hc - 0.01, hr - 0.03, under, FL - 0.06)
        self.boards(walls, True, -hc + 0.01, hc - 0.01, -hr + 0.03, under, FL - 0.06, skip=(d0, d1, head + 0.1))
        for x in (d0 - 0.05, d1 + 0.05):   # the door frame
            frame.box((x - 0.05, FL - 0.05, -hr - 0.03), (x + 0.05, head + 0.1, -hr + 0.09), 1, FRAME)
        frame.box((d0 - 0.16, head, -hr - 0.03), (d1 + 0.16, head + 0.1, -hr + 0.09), 0, FRAME)
        tie = eave + 0.38   # a collar tie, over head height
        frame.log((-hc + (tie - eave) / tan + 0.1, tie, 0.0), (hc - (tie - eave) / tan - 0.1, tie, 0.0), 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        ridge = self.gable_roof("z", hc, hr, eave, HUT_PITCH)
        self.roof_stones("z", hc, eave, HUT_PITCH, [(rng.choice((-1, 1)) * rng.uniform(0.5, 1.7), rng.uniform(-1.4, 1.4)) for _ in range(4)])
        self.leaf("Leaf_Door", (d1 + 0.02, FL + 0.02, -hr - 0.05), 78.0 + rng.uniform(-6.0, 10.0), HUT_DOOR - 0.04, DOOR_HEAD - 0.05)
        low = -0.3
        for sx, n in ((-1, "Wall_West"), (1, "Wall_East")):
            self.solid(n, (sx * hc - (WALL_BOX if sx > 0 else 0.0), low, -hr), (sx * hc + (WALL_BOX if sx < 0 else 0.0), eave, hr))
        self.solid("Wall_North", (-hc, low, hr - WALL_BOX), (hc, eave, hr))
        self.solid("Wall_South_W", (-hc, low, -hr), (d0, eave, -hr + WALL_BOX))
        self.solid("Wall_South_E", (d1, low, -hr), (hc, eave, -hr + WALL_BOX))
        self.solid("Wall_South_Header", (d0, head, -hr), (d1, eave + 0.45, -hr + WALL_BOX))
        # the doorway's head is above the eave: the south gable's box starts over it, the boards beside it are the wall boxes'
        self.solid("Gable_North", (-hc + 0.8, eave, hr - WALL_BOX), (hc - 0.8, eave + (hc - 0.8) * tan, hr))
        for sx, x0, x1 in ((-1, -hc, d0), (1, d1, hc)):
            self.solid("Gable_South_%s" % ("W" if sx < 0 else "E"), (x0, eave, -hr), (x1, eave + (hc - max(abs(x0), abs(x1))) * tan + 0.15, -hr + WALL_BOX))
        if bed:
            self._p["beds"].append({"position": [0.0, FL + 0.02, round(hr - 0.62, 3)], "yaw": 0.0 if door > 0 else 180.0})
            side = 1.0 if door < 0 else -1.0
            self.crate(furn, side * (hc - 0.5), FL + 0.02, -hr + 0.55, 0.45, rng.uniform(-10.0, 10.0))
            furn.log((side * (hc - 0.5), FL + 0.39, -hr + 0.55), (side * (hc - 0.5), FL + 0.47, -hr + 0.55), 0.02, STRAW, sides=5, rings=2, wobble=0.0)
        else:   # the tally clerk's table and stool
            self.bench(furn, Frame((0.4, FL + 0.02, hr - 0.55)), 0.7, 0.35, 0.78)
            self.solid("Table", (-0.3, FL, hr - 0.9), (1.1, FL + 0.8, hr - 0.2), block=0.1)
            furn.log((0.4, FL, hr - 1.25), (0.4, FL + 0.42, hr - 1.25), 0.16, FRAME, sides=8, rings=2, wobble=0.0)
        self.end()
        return {"piece": name, "from": round(d0, 3), "to": round(d1, 3), "head": round(head, 3), "floor": FL, "z": -HUT_HALF[1] + WALL_BOX * 0.5,
                "ridgeWorldY": round(self._w[1] + ridge, 3)}

    def fire(self):
        rng = self.rng
        self.piece("FireCorner", *FIRE)
        props, iron = self.m("Props"), self.m("Iron")
        self.fire_ring(props, 0.0, 0.0, 0.5)
        iron.log((0.0, 0.0, 0.0), (0.0, 0.55, 0.0), 0.025, IRON, sides=5, rings=2, wobble=0.0)
        for k in range(3):
            a = 2.0 * math.pi * k / 3
            iron.beam((0.0, 0.3, 0.0), (0.3 * math.cos(a), 0.0, 0.3 * math.sin(a)), 0.03, 0.03, IRON)
        for k in range(8):   # the basket: iron straps and two hoops
            a = 2.0 * math.pi * k / 8
            iron.beam((0.1 * math.cos(a), 0.55, 0.1 * math.sin(a)), (0.24 * math.cos(a), 1.0, 0.24 * math.sin(a)), 0.035, 0.012, IRON,
                      up=(math.cos(a), 0.0, math.sin(a)))
        for y, r in ((0.72, 0.16), (0.98, 0.24)):
            for k in range(8):
                a = 2.0 * math.pi * (k + 0.5) / 8
                iron.framed((r * math.cos(a), y, r * math.sin(a)), (-math.sin(a), 0.0, math.cos(a)), (0.0, 1.0, 0.0), (math.cos(a), 0.0, math.sin(a)),
                            (r * math.tan(math.pi / 8) + 0.01, 0.018, 0.008), 0, IRON, mode="iron")
        self.solid("Basket", (-0.26, 0.0, -0.26), (0.26, 1.0, 0.26), block=0.3)
        self.light("FireBasket", (0.0, 0.95, 0.0))
        self.end()
        for k, (a, r) in enumerate(((200.0, 1.5), (330.0, 1.55), (85.0, 1.6))):   # three log seats, each its own piece
            t = math.radians(a)
            self.piece("FireSeat_%d" % k, FIRE[0] + r * math.cos(t), FIRE[1] + r * math.sin(t), -a + rng.uniform(-10.0, 10.0))
            self.m("Props").log((0.0, 0.19, -0.85), (0.0, 0.19, 0.85), 0.21, FRAME, sides=9, rings=3, wobble=0.012)
            self.solid("Seat", (-0.21, 0.0, -0.85), (0.21, 0.4, 0.85))
            self.end()

    # -- weighing, sledge, store, tally post -------------------------------------------------------
    def weighing(self):
        self.piece("WeighingBeam", *BEAM)
        frame, iron, props = self.m("Frame"), self.m("Iron"), self.m("Props")
        frame.box((-0.11, -0.3, -0.11), (0.11, 3.0, 0.11), 1, FRAME)
        for a, b in (((-0.9, 0.0, 0.0), (0.9, 0.0, 0.0)), ((0.0, 0.0, -0.9), (0.0, 0.0, 0.9))):
            frame.beam((a[0], 0.05, a[2]), (b[0], 0.05, b[2]), 0.14, 0.14, FRAME)
        for x, z in ((0.8, 0.0), (-0.8, 0.0), (0.0, 0.8), (0.0, -0.8)):
            frame.beam((x, 0.12, z), (x * 0.1, 1.3, z * 0.1), 0.08, 0.08, FRAME)
        iron.box((-0.02, 2.62, -0.02), (0.02, 2.8, 0.4), 2, IRON, mode="iron")              # the bracket
        iron.box((-1.25, 2.56, 0.36), (1.25, 2.61, 0.4), 0, IRON, mode="iron")              # the beam
        for sx in (-1, 1):
            x = sx * 1.2
            for dx, dz in ((0.3, 0.0), (-0.15, 0.26), (-0.15, -0.26)):
                iron.beam((x, 2.56, 0.38), (x + dx, 0.95, 0.38 + dz), 0.012, 0.012, IRON)
            props.log((x, 0.9, 0.38), (x, 0.94, 0.38), 0.36, TAR, sides=10, rings=2, wobble=0.0)   # the pans
        self.block(props, I, (1.2, 0.94 + 0.22, 0.38), (0.5, 0.44, 0.42), yaw=12.0)
        for k in range(3):
            props.log((-1.2 + k * 0.16 - 0.16, 0.94, 0.38), (-1.2 + k * 0.16 - 0.16, 1.12 + k * 0.03, 0.38), 0.07, RUBBLE, sides=7, rings=2, wobble=0.0)   # weights
        self.solid("Post", (-0.14, 0.0, -0.14), (0.14, 3.0, 0.14), block=0.4)
        for sx, n in ((-1, "Pan_W"), (1, "Pan_E")):                  # one box per pan: nothing solid in the air between
            self.solid(n, (sx * 1.2 - 0.4, 0.85, 0.0), (sx * 1.2 + 0.4, 1.4, 0.76))
        self.end()

    def sledge(self):
        self.piece("Sledge", *SLEDGE)
        props, rope = self.m("Props"), self.m("Rope")
        for sz in (-1, 1):
            z = sz * 0.5
            props.box((-1.3, 0.0, z - 0.08), (1.25, 0.2, z + 0.08), 0, FRAME)
            props.beam((1.25, 0.1, z), (1.65, 0.3, z), 0.16, 0.2, FRAME)
        for x in (-1.1, -0.35, 0.4, 1.1):
            props.box((x - 0.06, 0.2, -0.62), (x + 0.06, 0.29, 0.62), 2, FRAME)
        for z0, z1 in props.rows(-0.55, 0.55, 0.17):
            props.box((-1.2, 0.29, z0 + 0.003), (1.2, 0.33, z1 - 0.003), 0, WOOD)
        self.block(props, I, (-0.15, 0.33 + 0.4, 0.0), (1.3, 0.8, 0.9), yaw=2.0)
        for x in (-0.55, 0.3):
            rope.box((x - 0.02, 0.3, -0.49), (x + 0.02, 1.15, 0.49), 1, ROPE)
        self.solid("Sledge", (-1.3, 0.0, -0.6), (1.65, 1.15, 0.6), block=0.15)
        self.end()

    def store(self):
        self.piece("ToolStore", *STORE)
        frame, walls, roof, furn, iron = (self.m(n) for n in ("Frame", "Walls", "Roof", "Furniture", "Iron"))
        hx, hz, high, low = 1.5, 1.25, 2.35, 2.05
        for sx in (-1, 1):
            for sz in (-1, 1):
                frame.box((sx * (hx - 0.06) - 0.06, -0.3, sz * (hz - 0.06) - 0.06), (sx * (hx - 0.06) + 0.06, (high if sz > 0 else low) - 0.02, sz * (hz - 0.06) + 0.06), 1, FRAME)
            self.boards(walls, False, -hz + 0.12, hz - 0.12, sx * (hx - 0.03), lambda z: low + (high - low) * (z + hz) / (2.0 * hz) - 0.02, -0.08)
        self.boards(walls, True, -hx + 0.12, hx - 0.12, hz - 0.03, high - 0.02, -0.08)
        self.boards(walls, True, -hx + 0.12, hx - 0.12, -hz + 0.03, 1.0, -0.08)       # under the counter
        self.boards(walls, True, -hx + 0.12, hx - 0.12, -hz + 0.03, low - 0.02, 1.85)  # over the hatch
        furn.box((-hx + 0.05, 1.0, -hz - 0.3), (hx - 0.05, 1.06, -hz + 0.2), 0, WOOD)
        for x in (-1.0, 1.0):
            furn.beam((x, 1.0, -hz - 0.25), (x, 0.6, -hz), 0.05, 0.05, FRAME)
        for y in (1.2, 1.7):   # shelves of tools seen through the hatch
            furn.box((-hx + 0.1, y, hz - 0.5), (hx - 0.1, y + 0.035, hz - 0.08), 0, WOOD)
            x = -hx + 0.3
            while x < hx - 0.3:
                iron.box((x, y + 0.035, hz - 0.4), (x + 0.03, y + 0.06, hz - 0.14), 2, IRON, mode="iron")
                x += self.rng.uniform(0.14, 0.3)
        self.lean_roof_z(roof, hz, -hz, high, low, -hx, hx, "Roof")
        self.solid("Store", (-hx, -0.3, -hz), (hx, low, hz), block=0.1)
        self.solid("Counter", (-hx, 0.0, -hz - 0.3), (hx, 1.06, -hz))
        self.end()

    def tally(self):
        x, z, door = TALLY_HUT
        door_fact = self.hut("TallyHut", x, z, door, bed=False, base=0.68)
        self.piece("TallyBoard", *TALLY_BOARD)
        frame, props = self.m("Frame"), self.m("Props")
        for sx in (-1, 1):
            frame.box((sx * 1.0 - 0.07, -0.3, -0.07), (sx * 1.0 + 0.07, 2.25, 0.07), 1, FRAME)
        for y0, y1 in props.rows(0.95, 2.0, 0.17):
            props.box((-0.93, y0 + 0.004, -0.02), (0.93, y1 - 0.004, 0.015), 0, TAR)
        rng = self.rng
        for row in range(5):   # rows of tally cuts: four strokes and a slash, no writing
            y, x = 1.86 - row * 0.19, -0.8
            for _ in range(rng.randrange(3, 8)):
                for k in range(4):
                    props.box((x + k * 0.035, y - 0.1, -0.026), (x + k * 0.035 + 0.01, y, -0.02), 1, STONE, mode="stone")
                props.beam((x - 0.02, y - 0.09, -0.026), (x + 0.14, y - 0.02, -0.026), 0.01, 0.008, STONE)
                x += 0.22
        self.solid("Board", (-1.07, 0.0, -0.07), (1.07, 2.25, 0.07), block=0.1)
        self.lantern("TallyLantern", (1.0, 1.95, -0.1), (0.0, 0.0, -1.0))
        self.end()
        self.piece("WashTrough", *WASH)
        props = self.m("Props")
        self.trough(props, I, 1.1, 0.12)
        for sx in (-0.8, 0.8):
            props.box((sx - 0.07, -0.1, -0.24), (sx + 0.07, 0.12, 0.24), 2, FRAME)
        self.solid("Trough", (-1.16, 0.0, -0.25), (1.16, 0.48, 0.25), block=0.1)
        self.end()
        return door_fact

    # -- the ox pen --------------------------------------------------------------------------------
    def pen(self):
        rng = self.rng
        hx, hz = PEN_HALF
        self.piece("PenRails", PEN[0], PEN[1], PEN[2], base=0.62)
        frame = self.m("Frame")
        gate = (0.0, 3.5)
        posts = [(-hx + 3.5 * i, hz) for i in range(5)] + [(-hx, -hz), (hx, -hz), (-hx, 0.0), (hx, 0.0)]
        for x, z in posts:
            frame.log((x, -0.4, z), (x, 1.15 + rng.uniform(-0.04, 0.06), z), 0.085, FRAME, sides=7, rings=3, wobble=0.008)
        for y in (0.45, 0.9):
            for i in range(4):
                a, b = -hx + 3.5 * i, -hx + 3.5 * (i + 1)
                d = rng.uniform(-0.03, 0.03)
                frame.log((a - 0.15, y + d, hz + 0.09), (b + 0.15, y - d, hz + 0.09), 0.05, FRAME, sides=6, rings=3, wobble=0.01)
            for sx in (-1, 1):
                for a, b in ((-hz, 0.0), (0.0, hz)):
                    frame.log((sx * (hx + 0.09), y, a - 0.15), (sx * (hx + 0.09), y + rng.uniform(-0.03, 0.03), b + 0.15), 0.05, FRAME, sides=6, rings=3, wobble=0.01)
        frame.beam((gate[0] + 0.1, 0.4, hz + 0.16), (gate[1] - 0.1, 0.95, hz + 0.16), 0.03, 0.08, FRAME)   # the gate's brace: it lifts out
        self.solid("Rail_Front", (-hx, 0.0, hz - 0.02), (hx, 1.1, hz + 0.16))
        for sx, n in ((-1, "Rail_West"), (1, "Rail_East")):
            lo, hi = sorted((sx * (hx - 0.08), sx * (hx + 0.24)))     # the same 0.32 m on both sides
            self.solid(n, (lo, 0.0, -hz), (hi, 1.1, hz))
        self._p["notWalkable"].append(self._box("Pen", (0.0, 0.8, 0.0), (hx * 2.0 + 0.4, 2.0, hz * 2.0 + 0.4), (0.0, 0.0, 0.0)))
        self.end()

        sx_, sz_ = PEN_SHELTER
        self.piece("PenShelter", *self.pen_world(sx_, sz_), PEN[2], base=0.62)
        frame, roof, straw = self.m("Frame"), self.m("Roof"), self.m("Straw")
        high, low = 2.5, 1.7
        for i, x in enumerate((-2.1, 2.1)):
            for j, (z, top) in enumerate(((1.6, high), (-1.6, low))):
                frame.log((x, -0.4, z), (x, top - 0.02, z), 0.09, FRAME, sides=7, rings=3, wobble=0.008)
                self.solid("Post_%d" % (i * 2 + j), (x - 0.1, 0.0, z - 0.1), (x + 0.1, top, z + 0.1))
        for z, top in ((1.6, high), (-1.6, low)):
            frame.log((-2.4, top - 0.04, z), (2.4, top - 0.04, z), 0.07, FRAME, sides=6, rings=3, wobble=0.008)
        self.lean_roof_z(roof, 1.6, -1.6, high, low, -2.3, 2.3, "Roof")
        for k in range(5):   # hay
            s = rng.uniform(0.5, 0.9)
            straw.framed((rng.uniform(-1.2, 1.2), s * 0.32, rng.uniform(-1.3, -0.5)), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0),
                         (s * 0.8, s * 0.42, s * 0.6), 0, STRAW, mode="stone", jitter=0.25)
        self.end()

        sx_, sz_ = PEN_STORE
        self.piece("FeedStore", *self.pen_world(sx_, sz_), PEN[2], base=0.62)
        frame, walls, roof = self.m("Frame"), self.m("Walls"), self.m("Roof")
        h, high, low = 1.0, 2.0, 1.7
        for sx in (-1, 1):
            for sz in (-1, 1):
                frame.box((sx * (h - 0.05) - 0.05, -0.3, sz * (h - 0.05) - 0.05), (sx * (h - 0.05) + 0.05, (high if sz > 0 else low) - 0.02, sz * (h - 0.05) + 0.05), 1, FRAME)
            self.boards(walls, False, -h + 0.1, h - 0.1, sx * (h - 0.03), lambda z: low + (high - low) * (z + h) / (2.0 * h) - 0.02, -0.08)
        self.boards(walls, True, -h + 0.1, h - 0.1, h - 0.03, high - 0.02, -0.08)
        self.boards(walls, True, -h + 0.1, h - 0.1, -h + 0.03, low - 0.02, -0.08)
        for y in (0.4, 1.45):   # the shut door's ledges, on the yard side
            frame.box((-0.45, y, h - 0.01), (0.45, y + 0.1, h + 0.03), 0, FRAME)
        self.lean_roof_z(roof, h, -h, high, low, -h, h, "Roof")
        self.solid("Store", (-h, -0.3, -h), (h, low, h), block=0.1)
        self.end()

        sx_, sz_ = PEN_TROUGH
        self.piece("PenTrough", *self.pen_world(sx_, sz_), PEN[2], base=0.62)
        props = self.m("Props")
        self.trough(props, I, 1.1, 0.1)
        for sx in (-0.8, 0.8):
            props.box((sx - 0.07, -0.1, -0.24), (sx + 0.07, 0.1, 0.24), 2, FRAME)
        self.solid("Trough", (-1.16, 0.0, -0.25), (1.16, 0.46, 0.25))
        self.end()

    def build(self):
        self.lodge()
        self.sharpening()
        self.stacks()
        self.saw()
        self.rough()
        self.bank()
        doors = [self.hut("Hut_%d" % i, x, z, door) for i, (x, z, door) in enumerate(HUTS)]
        self.fire()
        self.weighing()
        self.sledge()
        self.store()
        doors.append(self.tally())
        self.pen()
        self.anchor("pen", PEN[0], PEN[1], PEN[2], PEN_HALF[0], PEN_HALF[1])     # world: x, z, yaw, half sizes
        for i, (x, z) in enumerate(OXEN):
            self.anchor("ox%d" % i, x, z)                                          # the pen's frame
        return doors


def _site():
    """The stone yard with the insides of the masons' lodge room, of the five huts and of the tally hut.
    For this script's own `main` only (the scripts that load this one take `Stoneworks`). interior_dressing.py names prefabs (`goods`) and real
    chests (`containers`); interior_surfaces.py gives the faces that look into a room the interior kit's slots. The outside, and everything
    the random stream builds, stays as it was."""
    models = os.path.dirname(os.path.dirname(_HERE))
    dr = runpy.run_path(os.path.join(models, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    fish = runpy.run_path(os.path.join(models, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")   # its frame turns by a yaw
    Room, first = dr["Room"], len(materials())
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=fish["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=dr["straw_slot"](first)))
    for part in ("Floor", "Walls", "Stone", "Frame", "Furniture"):       # this yard's Wh_Pale is dressed stone: it stays, and so does its candle wax
        IN.rules.setdefault(part, {})[STONE] = None
    IN.rules["Roof"][RUBBLE] = None                                    # the stones that weigh the roofs down
    (HX, HZ), T, FLOOR = LODGE_HALF, LODGE_T, 0.03

    class StoneworksSite(dr["YardRooms"], SiteDressing, Stoneworks):
        WORLD_FRAME, GROUND_Y = False, 0.0

        def __init__(self, *args):
            super().__init__(*args)
            self.start()

        def m(self, part):                                            # the ox pen's straw is a part called Straw
            return super().m("Rushes" if part == "Straw" and self._p["name"] != "PenShelter" else part)

        def inside_Lodge(self):
            """The masons' room: the drawing on the tracing floor, the templates cut from it, the master's table and chest."""
            z0, z1, p0 = -HZ + T, HZ - T, LODGE_PART[0]
            tz = z1 - 0.5
            crate = lambda c: -1.95 < c[0] < -0.95 and c[2] < z0 + 0.9 and c[1] < 0.75
            candle = lambda c: abs(c[0] + 2.7) < 0.09 and c[1] > 0.79 and c[2] > 2.5
            stump = lambda c: abs(c[0] + 3.3) < 0.25 and abs(c[2] - (tz - 0.85)) < 0.25 and c[1] < 0.5
            self.keep_faces("Furniture", lambda pts: not any(old([sum(p[k] for p in pts) / len(pts) for k in range(3)]) for old in (crate, candle, stump)))
            self.drop((), ("Chest",))
            self.chest("LodgeChest", "Container_CompanyChest", "MasonsLodge", -1.6, FLOOR, z0 + 0.42, 0.0, (("Item_TallowCandle", 2), ("Item_IronIngot", 1), ("Item_Gold", 12)), "Beginner", "QuarryOverseer")
            f, iron, stone = self.m("Furniture"), self.m("Iron"), 0.079
            # the tracing floor: an arch and its joints, scratched and rubbed with soot
            cx, cz = -3.75, -2.75
            line = lambda a, b, w=0.009: f.beam((a[0], stone, a[1]), (b[0], stone, b[1]), w, 0.004, TAR)
            at = lambda r, d: (cx + r * math.cos(math.radians(d)), cz + r * math.sin(math.radians(d)))
            for r in (0.75, 1.15):
                for d in range(10, 170, 20):
                    line(at(r, d), at(r, d + 20))
            for d in range(10, 171, 20):
                line(at(0.75, d), at(1.15, d), 0.007)
            line((-5.05, cz), (-2.65, cz)), line((cx, -3.1), (cx, -0.75), 0.006)
            for s in (-1, 1):                                         # the dividers left on it
                iron.beam((-2.95, 0.092, -1.0), (-2.95 + s * 0.05, 0.088, -1.34), 0.012, 0.01, IRON)
            iron.log((-2.95, 0.086, -0.99), (-2.95, 0.104, -0.99), 0.016, IRON, sides=6, rings=2, wobble=0.0)
            # long templates against the west wall, a square of boards on the stone
            for k, (z, high, wide) in enumerate(((-2.95, 2.1, 0.12), (-2.75, 1.85, 0.16), (-2.52, 2.2, 0.1), (-2.3, 1.6, 0.2))):
                lean = self.lib["Frame"]((-HX + T + 0.36, 0.0, z), roll=9.0 + k * 1.3)
                lean.box(f, (-0.012, FLOOR, -wide * 0.5), (0.012, high, wide * 0.5), 1, self.BOARD)
            self.solid("Templates", (-HX + T, 0.0, -3.1), (-HX + T + 0.42, 2.0, -2.15))
            # the master's table
            self.goods((("Candle_Dish", -2.7, 0.8, tz + 0.05, 0.0), ("Seat_KitStool", -3.3, FLOOR, tz - 0.85, 180.0), ("Meal_Jug", -4.05, 0.8, tz + 0.18, 40.0), ("Meal_Mug", -3.88, 0.8, tz + 0.02, 0.0),
                        ("Meal_BreadChunk", -3.68, 0.8, tz + 0.2, 20.0)))
            for k, (x, z, yaw, w, d) in enumerate(((-3.2, tz - 0.08, 6.0, 0.62, 0.42), (-3.05, tz + 0.02, -14.0, 0.44, 0.36))):
                sheet = self.lib["Frame"]((x, 0.8 + k * 0.004, z), yaw)
                sheet.box(f, (-w * 0.5, 0.0, -d * 0.5), (w * 0.5, 0.006, d * 0.5), 0, self.LIME)
                for q in (-0.1, 0.02, 0.12):
                    f.beam(sheet.pt(-w * 0.36, 0.0075, q), sheet.pt(w * 0.3, 0.0075, q * 0.6), 0.0035, 0.002, TAR)
            # by the west door
            self.pegs(-HX + T, 1.75, -0.2, 90.0, cloak=0.25)
            self.goods((("Bucket_01", -1.05, FLOOR, z1 - 0.32, 0.0), ("SM_WickedBasket_01a", -1.55, FLOOR, z1 - 0.34, 40.0), ("SM_Rope_Bundle_01", -5.1, FLOOR, z1 - 0.4, 0.0, 0.8)))
            for x, z, rx, rz, n in ((-2.05, -1.5, 0.35, 1.4, 34), (-3.8, 0.35, 1.3, 0.4, 34), (-1.2, 0.3, 0.3, 0.6, 14)):
                self.spalls(x, z, rx, rz, n)
            self.mark(self.LANE, (-HX + T, 2.1), (p0, 1.8), 0.6, FLOOR + 0.012, (0.0, 3.0))
            tan = math.tan(math.radians(LODGE_PITCH))
            IN.piece(self._p["meshes"], [Room(-HX + T - 0.06, p0 + 0.06, 0.0, 9.0, z0 - 0.06, z1 + 0.06, roof=("x", 0.0, LODGE_WALL + 0.1 + HZ * tan + 0.02, tan))],
                     cut=("Frame",), skip=("Props", "Chips", "Iron", "Stone", "Marks"))

        def spalls(self, x, z, rx, rz, count):
            """Small chips trodden into the floor, thick along the stone's edge."""
            m, rng = self.m("Chips"), self.rng
            for _ in range(count):
                a, s = rng.uniform(0.0, math.tau), rng.uniform(0.018, 0.05)
                m.framed((x + rng.uniform(-rx, rx), FLOOR + 0.006, z + rng.uniform(-rz, rz)), (math.cos(a), 0.0, math.sin(a)), (0.0, 1.0, 0.0), (-math.sin(a), 0.0, math.cos(a)),
                         (s, 0.012, s * 0.7), 0, STONE, mode="stone", jitter=0.3, skip=((1, 0),))

        def mason(self, k, items=None, kind="Container_WorkerBox_A"):
            """One of the five huts, whose bed and crate stay: what its man hung up, and in two of them his box."""
            (hc, hr), fl, side = HUT_HALF, HUT_FLOOR + 0.02, 1.0 if HUTS[k][2] < 0 else -1.0     # `side`: the crate's
            x, z = side * (hc - 0.5), -hr + 0.55                       # the crate, 0.37 high, a candle stub at its middle
            self.good(("Meal_Bowl", "Meal_Mug", "Meal_Jug", "Meal_Mug", "Meal_Bowl")[k], x + 0.12, fl + 0.36, z + 0.11, 40.0 * k)
            wall = hc - 0.045
            self.pegs(side * wall, 1.7, 0.0, 270.0 if side > 0 else 90.0, cloak=(0.2, None, 0.25, None, None)[k], rope=(None, -0.2, None, None, None)[k])
            if items:
                self.chest("MasonBox_%d" % k, kind, "MasonHut_%d" % k, -side * (hc - 0.36), fl, -0.62, 90.0 if side > 0 else 270.0, items, "Beginner", None)
            else:
                self.good(("", "SM_Sack_01", "SM_WickedBasket_01a", "", "Bucket_01")[k], -side * (hc - 0.36), fl, -hr + 0.42, 25.0)
            self.good("SM_Rope_Bundle_01" if k == 3 else "SM_WickedBasket_01a", side * (hc - 0.3), fl, hr - 0.32, 0.0, 0.6 if k == 3 else 0.8)
            self.rushes(side * 0.3, fl + 0.006, 0.35, 0.9, 0.22, 22)
            self.mark(self.LANE, (HUTS[k][2], -hr + 0.52), (0.0, 0.45), 0.46, fl + 0.012)
            self.hut_inside()

        def hut_inside(self):
            (hc, hr), fl, tan = HUT_HALF, HUT_FLOOR + 0.02, math.tan(math.radians(HUT_PITCH))
            IN.piece(self._p["meshes"], self.hut_rooms("z", hc, hr, (0.0, fl, 0.0), HUT_EAVE - fl, tan, wall=0.03), cut=("Frame",), skip=("Iron", "Stone", "Chips", "Marks", "Rushes"))

        def inside_Hut_0(self):
            self.mason(0, (("Item_WhittledFigure", 1), ("Item_Bread", 1), ("Item_Gold", 4)))

        def inside_Hut_1(self):
            self.mason(1)

        def inside_Hut_2(self):
            self.mason(2)

        def inside_Hut_3(self):
            self.mason(3, (("Item_TinWhistle", 1), ("Item_Onion", 2), ("Item_Gold", 6)), "Container_WorkerBox_B")

        def inside_Hut_4(self):
            self.mason(4)

        def inside_TallyHut(self):
            """The clerk's room: his ledgers, and what he keeps under lock."""
            (hc, hr), fl = HUT_HALF, HUT_FLOOR + 0.02
            top, tz = fl + 0.78, hr - 0.55
            self.keep_faces("Furniture", lambda pts: not (max(p[1] for p in pts) < fl + 0.5 and max(p[2] for p in pts) < hr - 1.05))     # the stump: a real stool
            self.goods((("Seat_KitStool", 0.4, fl, hr - 1.25, 0.0), ("Candle_Dish", 0.95, top, tz + 0.12, 0.0), ("Meal_Mug", -0.12, top, tz + 0.16, 0.0), ("Book_05", 0.72, top, tz + 0.2, 180.0)))
            f = self.m("Furniture")
            page = self.lib["Frame"]((0.36, top, tz - 0.08), 4.0)
            page.box(f, (-0.3, 0.0, -0.19), (0.3, 0.02, 0.19), 0, self.OAK), page.box(f, (-0.28, 0.02, -0.175), (-0.005, 0.034, 0.175), 0, self.LIME), page.box(f, (0.005, 0.02, -0.175), (0.28, 0.034, 0.175), 0, self.LIME)
            for x0 in (-0.25, 0.04):
                for q in range(5):
                    f.beam(page.pt(x0, 0.0355, 0.12 - q * 0.055), page.pt(x0 + 0.2, 0.0355, 0.12 - q * 0.055), 0.0035, 0.002, TAR)
            self.chest("TallyHutStrongbox", "Container_Strongbox", "TallyHut", -hc + 0.34, fl, 0.75, 90.0, (("Item_OldLedger", 1), ("Item_Inkpot", 1), ("Item_Gold", 25)), "Expert", "QuarryOverseer")
            at = self.shelf(hc - 0.045, 0.2, fl + 1.3, 1.1, 270.0)
            for a in (-0.3, 0.12):
                self.good("Book_05", at(a)[0], fl + 1.3, at(a)[1], 270.0)
            self.good("Meal_Jug", at(0.42)[0], fl + 1.3, at(0.42)[1], 200.0)
            self.pegs(-hc + 0.045, 1.7, -0.55, 90.0)
            self.good("Bucket_01", hc - 0.34, fl, -hr + 0.4, 0.0)
            self.mark(self.LANE, (TALLY_HUT[2], -hr + 0.52), (0.2, 0.2), 0.46, fl + 0.012)
            self.hut_inside()

    return StoneworksSite, dr["straw_material"]


def main():
    out = os.path.dirname(_HERE)
    StoneworksSite, straw = _site()
    site = StoneworksSite()
    doors = site.build()

    name = "Stoneworks"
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
    mats = materials() + StoneworksSite.materials(bpy) + [straw(bpy)]
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "doors": doors, "anchors": site.anchors, "containers": site.containers}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("stoneworks:", result)
