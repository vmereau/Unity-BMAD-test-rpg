"""Area 1 forge and Company store round one court: Edric's open workshop with his room behind the hearth, the covered
cart passage with the loft over it, the store with its back room and porch, all one range; and the yard round them
(anvil stump, workbench, grindstone, charcoal bunker, iron rack, mending heap, ox-shoeing stall, trough, goods).

Run in Blender (5.x):  blender -b -P build_forge_store.py
or from a session:      runpy.run_path(r"...\\build_forge_store.py", run_name="__main__")

Reads   forge_store_ground.json (Tools/World/Capture Forge Store Ground: the terrain's heights under the plot).
Writes  ../ForgeStore.fbx, ../ForgeStore.json (pieces with their colliders, walk surfaces, Not Walkable volumes,
        lanterns, lights and ladders; the anchors ForgeStoreBuilder and the tests read) and ForgeStore.blend (the
        built objects only: this script is the source).

The mesh helpers, materials and FBX export are the warehouse's, the piece helpers the fishery's and the rubble walls
the Stoneworks': this script loads ../../stoneworks/Source~/build_stoneworks.py as a library, which loads the others
(Camp/CLAUDE.md -> One wood, by construction). Other site scripts load this one the same way, so `ForgeStore` stays as it was
built first; `ForgeStoreSite` is the site itself: its insides come from interior_surfaces.py and interior_dressing.py, beside
build_warehouse.py (faces that look into a room take the In_* slots, the furniture is the interior kit's, named in the parts
file: `goods`, `containers`). In Unity two slots are remapped (ForgeStoreBuilder.Slots): Wh_Earth is
charcoal (the workshop's cinder floor, the bunker, the hearth), Wh_Tarp sackcloth.

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z), the layout's `forge`. The ground
steps down 0.3 m at x -18.5, inside the passage. The range is written in WORLD coordinates and shifted to its origin
when it ends (`end_range`); every yard piece is modelled round its own origin on the captured ground. Sizes the game
depends on are the constants of the first block (FORGE_STORE_CONCEPTS.md -> Build brief).
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_STONE = runpy.run_path(os.path.join(_MODELS, "stoneworks", "Source~", "build_stoneworks.py"), run_name="stoneworks_lib")
Stoneworks, Frame, I, _Meshes, _LIB, _FISH = (_STONE[n] for n in ("Stoneworks", "Frame", "I", "_Meshes", "_LIB", "_FISH"))
norm, materials, export, to_blender = (_LIB[n] for n in ("norm", "materials", "export", "to_blender"))
Ground = _FISH["Ground"]
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = (
    _LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
COAL = EARTH                          # remapped to charcoal in the model importer
CLOTH = TARP                          # remapped to sackcloth

_DRESSING = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
Room = _DRESSING["Room"]
STRAW = 26                            # this script's own slot, after the interior's (Fs_Straw)

# --- Build brief (world x, y, z) ------------------------------------------------------------------
CENTRE = (-23.5, -4.0)                # the layout's forge: the prefab's origin
STORE_FEATURE = (-12.5, -5.0)         # the layout's company-store, which the same prefab covers
DOOR_HEAD = 2.12                      # clear height of a doorway above its floor
WALL_TOP = 3.1

FORGE = (-27.5, -20.5, -8.2, 1.6)     # x, x, z, z: workshop south, Edric's room north
FORGE_RIDGE = (-24.0, 5.55, 0.65)     # x, y, slope (rise over run)
FORGE_ROOF = (-8.7, 2.0)              # z, z
SHOP_FLOOR = 0.335                    # the workshop's cinder floor
ROOM_FLOOR = 0.40                     # Edric's boards
PART_Z = (-2.1, -1.7)                 # the hearth wall
EDRIC_DOOR = (-21.9, -20.9)
WEST_WALL_FROM = -6.4                 # south of it the workshop's west side is open
HEARTH = (-26.0, -23.4, -3.5, -2.1)
HEARTH_TOP = 1.16
CHIMNEY = (-25.4, -24.0, -3.0, -1.8, 7.1)
ANVIL = (-23.1, -5.2)
STUMP = 0.535                         # its top above the cinder floor

LOFT = (-20.5, -17.0, -4.7, 1.85)
LOFT_FLOOR = 3.24                     # twelve rungs over the passage's and the back room's floor
LOFT_WALL = 4.95
LOFT_RIDGE = (-18.75, 6.25, 0.743)
LOFT_ROOF = (-20.85, -16.65, -5.2, 2.3)
HOIST = (-19.35, -18.15)              # the opening over the court
RUNG_FIRST, RUNG = 0.2, 0.245         # where the climb clips put hands and feet (build_camp_gates.py)
LADDER_H = RUNG * 12
LADDER_HALF = 0.3
LADDER_OVER = 1.05
LADDER_A = (-19.95, -1.6)             # in the passage, climbed facing +z: its rungs' plane is z -1.6
LADDER_B = (-16.45, -1.3)             # in the back room, climbed facing -x: its rungs' plane is x -16.45
LADDER_FOOT = 0.30
HATCH = (-20.35, -19.45, -2.6, -1.6)  # in the loft's floor
OPENING = (-1.85, -0.75)              # from the loft into the back room's roof space: z, z

STORE = (-17.0, -6.0, -4.2, 1.6)
STORE_FLOOR = 0.30
STORE_RIDGE = (-1.3, 5.4, 0.761)      # z, y, slope
STORE_ROOF = (-5.75, -4.65, 2.05)     # x east, z, z
WALL_T = 0.25
BACK_PART = (-12.1, -11.95)           # between back room and shop
BACK_DOOR = (0.05, 1.05)
SHOP_DOOR = (-1.75, -0.65)
TOOL_HATCH = (-11.3, -10.0, 1.25, 2.15)
COUNTER = (-9.75, -9.1, -3.9, -0.2, 1.3)       # 1.5 m left at its north end: the way behind it
PORCH = (-6.0, -3.8, -4.2, 1.6)
PORCH_FLOOR = 0.16
PORCH_ROOF = (-3.5, -4.35, 1.75, 3.1, 0.235)   # x east, z, z, height at the wall, slope

GRINDSTONE = (-19.65, -7.45, 0.0)
BUNKER = (-28.05, -5.1)
IRON_RACK = (-15.7, -4.75)
MENDING = (-12.85, -4.85)
OX_STALL = (-8.3, -6.85)
OX_TROUGH = (-5.15, -7.3, 90.0)
WORKBENCH = (-26.6, -7.15, 90.0)
CRATE = (-16.7, -6.1, 12.0)
PORCH_GOODS = (-5.4, -3.2)
PORCH_BENCH = (-5.72, 0.45, 90.0)

NOT_WALKABLE = ("Roof", "Props", "Furniture")
IGNORED = ("Iron", "Rope", "Straw", "Coal", "Ladder_Passage", "Ladder_Back", "Marks", "Hang")   # the rest is baked as it is


def forge_y(x):
    return FORGE_RIDGE[1] - abs(x - FORGE_RIDGE[0]) * FORGE_RIDGE[2]


def loft_y(x):
    return LOFT_RIDGE[1] - abs(x - LOFT_RIDGE[0]) * LOFT_RIDGE[2]


def store_y(z):
    return STORE_RIDGE[1] - abs(z - STORE_RIDGE[0]) * STORE_RIDGE[2]


# Night lights that need no mesh: a flame over a candle dish of the goods, or a kit lantern hung from a beam (piece, list, name, point in
# the piece's frame). In step with the goods: a candle that moves takes its light along.
NIGHT_LIGHTS = (
    ("Range", "lights", "ShopCandle", (14.1, 1.59, 0.45)),
    ("Range", "lanterns", "ForgeLantern", (1.5, 2.76, -1.0)),          # under the workshop's tie beam, away from the hearth
)


class ForgeStore(Stoneworks):
    def __init__(self, seed=57):
        super().__init__(seed)
        self.g = Ground(os.path.join(_HERE, "forge_store_ground.json"))

    # -- pieces ------------------------------------------------------------------------------------
    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._w = (wx, base, wz, math.radians(yaw))
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": yaw,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "ladders": [],
                   "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def end_range(self):
        """The range was written in world coordinates: brings it to its own origin (CENTRE, y 0)."""
        cx, cz = CENTRE
        p = self._p
        for mesh in p["meshes"].values():
            mesh.verts = [(v[0] + cx, v[1] + cz, v[2]) for v in mesh.verts]     # Blender's x, y are Unity's -x, -z
        for boxes in ("walk", "colliders", "notWalkable"):
            for box in p[boxes]:
                c = box["centre"]
                box["centre"] = [round(c[0] - cx, 4), c[1], round(c[2] - cz, 4)]
        for points in ("lanterns", "lights", "ladders", "goods"):
            for point in p[points]:
                c = point["position"]
                point["position"] = [round(c[0] - cx, 4), c[1], round(c[2] - cz, 4)]
        self.end()

    def at(self, name, x, y, z, *more):
        """An anchor of the range, given in world coordinates and kept in the range's frame."""
        self.anchor(name, x - CENTRE[0], y, z - CENTRE[1], *more)

    def area(self, name, x0, x1, y0, y1, z0, z1):
        """A box anchor of the range (a room, a doorway): x, x, y, y, z, z in its frame."""
        self.anchor(name, x0 - CENTRE[0], x1 - CENTRE[0], y0, y1, z0 - CENTRE[1], z1 - CENTRE[1])

    def keep_out(self, name, lo, hi):
        self._p["notWalkable"].append(self._box(name, [(lo[i] + hi[i]) * 0.5 for i in range(3)], [hi[i] - lo[i] for i in range(3)], (0.0, 0.0, 0.0)))

    # -- plank walls -------------------------------------------------------------------------------
    def planks(self, m, along_x, line, a, b, foot, top, holes=(), thick=0.035, mat=None, gone=()):
        """Upright boards from `a` to `b` on `line`; `top` is a height or a function of the place along. `holes`:
        (from, to, y from, y to). `gone`: places along where a board is missing. `mat`: a function of the place."""
        rng = self.rng
        cuts = sorted({a, b, *(c for h in holes for c in h[:2] if a < c < b)})
        k = 0
        for s0, s1 in zip(cuts, cuts[1:]):
            for r0, r1 in m.rows(s0, s1, 0.155):
                mid = (r0 + r1) * 0.5
                if any(r0 <= g < r1 for g in gone):
                    continue
                t0, t1 = (top(r0), top(r1)) if callable(top) else (top, top)
                t = min(t0, t1) if abs(t0 - t1) < 1e-6 else (t0 + t1) * 0.5
                spans = [(foot, t)]
                for h0, h1, y0, y1 in holes:
                    if h0 - 1e-6 <= mid <= h1 + 1e-6:
                        spans = [s for lo, hi in spans for s in ((lo, min(hi, y0)), (max(lo, y1), hi)) if s[1] - s[0] > 0.04]
                d = 0.012 if k % 2 else 0.0
                for lo_y, hi_y in spans:
                    wood = WOOD if mat is None else mat(mid, lo_y)
                    lo, hi = ((r0 + 0.003, lo_y, line - thick * 0.5 + d), (r1 - 0.003, hi_y, line + thick * 0.5 + d)) if along_x else \
                             ((line - thick * 0.5 + d, lo_y, r0 + 0.003), (line + thick * 0.5 + d, hi_y, r1 - 0.003))
                    skew = None
                    if hi_y == t and abs(t0 - t1) > 1e-6:       # under a roof: the board's top follows the slope
                        axis = 0 if along_x else 2

                        def skew(c, t=t, r0=r0, r1=r1, t0=t0, t1=t1, axis=axis):
                            c = list(c)
                            if abs(c[1] - t) < 1e-6:
                                c[1] = max(t0 if abs(c[axis] - r0) < abs(c[axis] - r1) else t1, foot + 0.002)
                            return c
                    m.box(lo, hi, 1, wood, skew=skew, skip=((1, 0), (1, 1)))     # the ends are under a plate or a roof
                k += 1

    def hung(self, name, along_x, l0, l1, a, b, y0, y1, holes=()):
        """Colliders of a wall between lines l0 and l1, with its holes (from, to, y from, y to) left open."""
        def put(tag, s0, s1, ya, yb):
            if s1 - s0 > 0.02 and yb - ya > 0.02:
                self.solid(name + tag, *(((s0, ya, l0), (s1, yb, l1)) if along_x else ((l0, ya, s0), (l1, yb, s1))))
        at = a
        for k, (h0, h1, ya, yb) in enumerate(sorted(holes)):
            put("_%d" % k, at, h0, y0, y1)
            put("_Under%d" % k, h0, h1, y0, ya)
            put("_Over%d" % k, h0, h1, yb, y1)
            at = h1
        put("_End", at, b, y0, y1)

    def gable(self, name, along_x, l0, l1, a, b, y0, under, step=0.3):
        """Colliders of a boarded gable between lines l0 and l1: courses that stay under the roof, so none sticks out of it."""
        for k in range(int((max(under(a + (b - a) * i / 100.0) for i in range(101)) - y0) / step)):
            top = y0 + (k + 1) * step
            inside = [a + (b - a) * i / 100.0 for i in range(101) if under(a + (b - a) * i / 100.0) >= top]
            if len(inside) < 2: break
            lo, hi = inside[0], inside[-1]
            self.solid("%s_Gable%d" % (name, k), *(((lo, top - step, l0), (hi, top, l1)) if along_x else ((l0, top - step, lo), (l1, top, hi))))

    def sill(self, a, b, out, foot, top, thick, holes=()):
        """A rubble sill on the line a -> b (x, z), its outer face looking `out`: a core and stones on both faces."""
        m = self.m("Stone")
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        ux, uz = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        cuts, at = [], 0.0
        for h0, h1 in holes:
            cuts.append((at, h0))
            at = h1
        cuts.append((at, length))
        for s0, s1 in cuts:
            p, q = (a[0] + ux * s0, a[1] + uz * s0), (a[0] + ux * s1, a[1] + uz * s1)
            c0 = (p[0] - out[0] * 0.05, foot, p[1] - out[1] * 0.05)
            c1 = (q[0] - out[0] * (thick - 0.05), top - 0.03, q[1] - out[1] * (thick - 0.05))
            m.box(c0, c1, 0, RUBBLE, skip=((1, 0),), mode="stone")
            self.face(m, p, q, foot, top, out)
            back = lambda v: (v[0] - out[0] * thick, v[1] - out[1] * thick)
            self.face(m, back(p), back(q), STORE_FLOOR, top, (-out[0], -out[1]))

    # -- shingled roofs ----------------------------------------------------------------------------
    def slope(self, ridge, c0, peak, tan, side, r0, r1, length, clip=None, rafters=(), sooty=None, pale=(), ends=(True, True),
              wide=(0.25, 0.39)):
        """One roof slope: boards down it, rafters under them, shingles over them. `ridge` is the axis the ridge runs
        along, c0 / peak its place and height, `side` the way it falls, r0..r1 its run, `length` its plan length.
        `clip(r)`: the plan distances from the ridge between which the roof exists at r (a valley, a shorter eave); `wide`: the shingles' widths."""
        roof, frame, rng = self.m("Roof"), self.m("Frame"), self.rng
        t = math.atan(tan)
        C, S = math.cos(t), math.sin(t)
        P = (lambda c, y, r: (c, y, r)) if ridge == "z" else (lambda c, y, r: (r, y, c))
        down, normal, axis = P(side * C, -S, 0.0), P(side * S, C, 0.0), P(0.0, 0.0, 1.0)
        origin = P(c0, peak, 0.0)
        clip = clip or (lambda r: (0.0, length))

        def pt(s, lift, r):
            return [origin[i] + down[i] * s + normal[i] * lift + axis[i] * r for i in range(3)]

        for ra, rb in roof.rows(r0, r1, 0.17):
            lo, hi = clip((ra + rb) * 0.5)
            if hi - lo < 0.06:
                continue
            s0, s1 = lo / C, hi / C
            wood = TAR if sooty and sooty((ra + rb) * 0.5) else WOOD
            roof.framed(pt((s0 + s1) * 0.5, -0.0125, (ra + rb) * 0.5), down, normal, axis, ((s1 - s0) * 0.5, 0.0125, (rb - ra) * 0.5 - 0.002), 0, wood,
                        skip=((1, 1),))
        for r in rafters:
            lo, hi = clip(r)
            s0, s1 = lo / C + 0.02, hi / C - 0.06
            if s1 - s0 > 0.2:
                frame.framed(pt((s0 + s1) * 0.5, -0.075, r), down, normal, axis, ((s1 - s0) * 0.5, 0.05, 0.045), 0, TAR if sooty and sooty(r) else FRAME)
        for end, r in zip(ends, (r0 - 0.014, r1 + 0.014)):      # barge boards
            if not end:
                continue
            lo, hi = clip(r0 + 0.05 if r < r0 else r1 - 0.05)
            roof.framed(pt((lo + hi) * 0.5 / C, -0.04, r), down, normal, axis, ((hi - lo) * 0.5 / C + 0.02, 0.09, 0.016), 0, FRAME)
        exposure, long, thick = 0.38, 0.58, 0.024
        tilt = math.atan2(thick, exposure)
        ax = norm([down[k] * math.cos(tilt) + normal[k] * math.sin(tilt) for k in range(3)])
        ay = norm([normal[k] * math.cos(tilt) - down[k] * math.sin(tilt) for k in range(3)])
        total = length / C
        for c in range(int(total / exposure) + 2):
            r = r0 - 0.03 + rng.uniform(0.0, 0.12)
            while r < r1 + 0.03:
                w = min(rng.uniform(*wide), r1 + 0.03 - r)
                if w < 0.06:
                    break
                mid_r = r + w * 0.5
                ends_at = [clip(min(max(q, r0), r1)) for q in (r + 0.02, mid_r, r + w - 0.02)]
                lo, hi = max(e[0] for e in ends_at), min(e[1] for e in ends_at)
                cut = hi < length - 1e-6 and any(abs(e[1] - hi) > 1e-6 for e in ends_at)      # a valley, whose board covers the rest
                butt = total + 0.04 - c * exposure
                rag = rng.uniform(-0.03, 0.035) + (rng.uniform(0.03, 0.08) if rng.random() < 0.03 else 0.0)
                foot = min(butt + rag, hi / C + (0.0 if cut else 0.04 + rag * 0.5))
                head = max(butt - long, lo / C + 0.01)
                if butt > 0.12 and foot - head > 0.14 and butt - exposure < hi / C:
                    ln = foot - head
                    mat = PALE if any(pr <= mid_r < pr + pw and pc <= c < pc + ph for pc, pr, ph, pw in pale) or rng.random() < 0.004 else SHINGLE
                    o = pt((foot + head) * 0.5, 0.004 + rng.uniform(0.0, 0.006) + ln * 0.5 * math.sin(tilt), mid_r)
                    o = [o[k] + ay[k] * thick * 0.5 for k in range(3)]
                    skew = rng.uniform(-0.012, 0.012)
                    roof.framed(o, ax, ay, axis, (ln * 0.5, thick * 0.5, (w - rng.uniform(0.004, 0.011)) * 0.5), 0, mat,
                                [(skew if (i >> 2) & 1 else -skew) if i & 1 else 0.0 for i in range(8)], skip=((1, 0), (0, 0), (2, 0)))
                r += w

    def cap(self, ridge, c0, peak, tan, r0, r1):
        """Two boards over the ridge and a slim beam under it."""
        roof, frame = self.m("Roof"), self.m("Frame")
        t = math.atan(tan)
        P = (lambda c, y, r: (c, y, r)) if ridge == "z" else (lambda c, y, r: (r, y, c))
        axis = P(0.0, 0.0, 1.0)
        for side in (-1, 1):
            down, normal = P(side * math.cos(t), -math.sin(t), 0.0), P(side * math.sin(t), math.cos(t), 0.0)
            for ra, rb in roof.pieces(r0 - 0.04, r1 + 0.04, 2.6, 3.8):
                o = P(c0, peak, (ra + rb) * 0.5)
                o = [o[k] + down[k] * 0.09 + normal[k] * (0.066 + (0.012 if side > 0 else 0.0)) for k in range(3)]
                roof.framed(o, axis, normal, down, ((rb - ra) * 0.5 - 0.004, 0.013, 0.11), 0, FRAME)
        frame.box(P(c0 - 0.05, peak - 0.2, r0 + 0.1), P(c0 + 0.05, peak - 0.05, r1 - 0.1), 2 if ridge == "z" else 0, FRAME)

    def pitched(self, name, ridge, c0, peak, tan, side, r0, r1, length):
        """The collider of a roof slope."""
        t = math.degrees(math.atan(tan))
        P = (lambda c, y, r: (c, y, r)) if ridge == "z" else (lambda c, y, r: (r, y, c))
        run = length / math.cos(math.radians(t))
        size = (run, 0.12, r1 - r0) if ridge == "z" else (r1 - r0, 0.12, run)
        self.turned(name, P(c0 + side * length * 0.5, peak - length * tan * 0.5 + 0.01, (r0 + r1) * 0.5), size,
                    (0.0, 0.0, -side * t) if ridge == "z" else (side * t, 0.0, 0.0))

    # -- small things ------------------------------------------------------------------------------
    def post(self, m, x, z, top, size=0.2, foot=None, mat=FRAME, name=None):
        foot = self.g.at(x, z) - 0.3 if foot is None else foot
        m.box((x - size * 0.5, foot, z - size * 0.5), (x + size * 0.5, top, z + size * 0.5), 1, mat)
        if name:
            self.solid(name, (x - size * 0.5, max(foot, -0.1), z - size * 0.5), (x + size * 0.5, top, z + size * 0.5))

    def knees(self, m, x, z, top, ways, reach=0.6, size=0.11):
        for dx, dz in ways:
            m.beam((x + dx * 0.05, top - reach, z + dz * 0.05), (x + dx * reach, top - 0.03, z + dz * reach), size, size, FRAME, up=(dx, 0.6, dz))

    def ladder(self, part, name, x, z, facing_x):
        """Rungs across the climber's way, stringers carried up over the deck. `facing_x`: climbed along x, else z."""
        m, rng = self.m(part), self.rng
        at = (lambda s, y: (x, y, z + s)) if facing_x else (lambda s, y: (x + s, y, z))
        for s in (-1, 1):
            m.log(at(s * LADDER_HALF, LADDER_FOOT - 0.06), at(s * LADDER_HALF, LOFT_FLOOR + LADDER_OVER), 0.038, FRAME, sides=7, rings=5, wobble=0.004)
        for k in range(12):
            y = LADDER_FOOT + RUNG_FIRST + RUNG * k
            m.log(at(-LADDER_HALF - 0.05, y), at(LADDER_HALF + 0.05, y + rng.uniform(-0.004, 0.004)), 0.02, WOOD, sides=6, rings=2, wobble=0.0)
        self._p["ladders"].append({"name": name, "mesh": part, "position": [x, LADDER_FOOT, z], "yaw": 270.0 if facing_x else 0.0,
                                   "height": round(LADDER_H, 4), "half": LADDER_HALF})

    def candle(self, x, y, z, name):
        props = self.m("Furniture")
        props.log((x, y, z), (x, y + 0.018, z), 0.07, IRON, sides=8, rings=2, wobble=0.0)
        props.log((x, y + 0.018, z), (x, y + 0.13, z), 0.02, PALE, sides=6, rings=2, wobble=0.0)
        self.light(name, (x, y + 0.3, z))

    def jar(self, m, x, y, z, r=0.09, h=0.24, mat=TAR):
        for y0, y1, k in ((0.0, h * 0.55, 1.0), (h * 0.55, h * 0.85, 0.72), (h * 0.85, h, 0.5)):
            m.log((x, y + y0, z), (x, y + y1, z), r * k, mat, sides=8, rings=2, wobble=0.0)

    def sack(self, m, x, y, z, yaw=0.0, flat=False):
        """A full sack: standing with its neck tied, or lying (`flat`), sagging on what it lies on."""
        rng = self.rng
        f = Frame((x, y, z), yaw + rng.uniform(-6.0, 6.0))
        sides = 9
        if flat:      # rings across its length
            rings = [((-0.31 + 0.62 * t, 0.0), w * 0.2, h * 0.115) for t, w, h in ((0.0, 0.35, 0.3), (0.1, 0.85, 0.8), (0.4, 1.04, 1.05), (0.75, 0.98, 0.95), (0.93, 0.72, 0.66), (1.0, 0.25, 0.25))]
        else:
            lean = rng.uniform(-0.04, 0.04)
            rings = [((h * 0.62, lean * h), w * 0.21, w * 0.165) for h, w in ((0.0, 0.86), (0.18, 1.05), (0.5, 1.0), (0.74, 0.72), (0.84, 0.3), (0.97, 0.42))]
        grid = []
        for (at, off), a, b in rings:
            row = []
            for k in range(sides):
                t = 2.0 * math.pi * k / sides
                c, d = math.cos(t), math.sin(t)
                c, d = math.copysign(abs(c) ** 0.8, c) * a * rng.uniform(0.95, 1.05), math.copysign(abs(d) ** 0.8, d) * b * rng.uniform(0.95, 1.05)
                row.append(f.pt(at, max(0.0, b * 0.9 + d), c) if flat else f.pt(c + off, at, d))
            grid.append(row)
        base = len(m.verts)
        for row in grid:
            m.verts.extend(to_blender(q) for q in row)
        middle = [sum(v[i] for v in m.verts[base:]) / (len(rings) * sides) for i in range(3)]

        def add(cells):
            quad = [base + i * sides + j % sides for i, j in cells]
            uv = [(j / sides * 1.1, i * 0.13) for i, j in cells]
            p0, p1, p2 = (m.verts[quad[i]] for i in (0, 1, 2))
            u, v = [p1[i] - p0[i] for i in range(3)], [p2[i] - p0[i] for i in range(3)]
            n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
            if sum(n[i] * (p0[i] - middle[i]) for i in range(3)) < 0.0:
                quad.reverse()
                uv.reverse()
            m.faces.append(quad)
            m.uvs.append(uv)
            m.mats.append(CLOTH)
            m.smooth.append(True)
        for i in range(len(rings) - 1):
            for j in range(sides):
                add(((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)))
        add([(len(rings) - 1, j) for j in range(sides)])
        if flat:
            add([(0, j) for j in range(sides)])

    def cloths(self, m, x, y, z, along_x, n=3):
        """Folded sacking in a pile."""
        for k in range(n):
            half = (0.2, 0.026, 0.15) if along_x else (0.15, 0.026, 0.2)
            m.framed((x + self.rng.uniform(-0.015, 0.015), y + 0.028 + k * 0.054, z + self.rng.uniform(-0.015, 0.015)), (1, 0, 0), (0, 1, 0), (0, 0, 1),
                     half, 0, CLOTH, mode="stone", jitter=0.06)

    def lumps(self, m, x, y, z, rx, rz, heap, count, mat=COAL, size=(0.09, 0.2)):
        """A heap of lumps, high in the middle."""
        rng = self.rng
        for _ in range(count):
            a, r = rng.uniform(0.0, 2.0 * math.pi), math.sqrt(rng.uniform(0.0, 1.0))
            s = rng.uniform(*size)
            f = Frame((x + rx * r * math.cos(a), y + heap * (1.0 - r * r) * rng.uniform(0.75, 1.0), z + rz * r * math.sin(a)),
                      yaw=rng.uniform(0.0, 180.0), pitch=rng.uniform(-30.0, 30.0), roll=rng.uniform(-30.0, 30.0))
            m.framed(f.o, f.ax, f.ay, f.az, (s * 0.5, s * 0.35, s * 0.42), 0, mat, mode="stone", jitter=0.25)

    def shelving(self, m, along_x, line0, line1, a, b, levels, top, foot, uprights):
        """Boards between posts against a wall; returns nothing, what stands on it is the caller's."""
        def box(s0, s1, y0, y1, l0, l1, grain, mat):
            m.box(*(((s0, y0, l0), (s1, y1, l1)) if along_x else ((l0, y0, s0), (l1, y1, s1))), grain=grain, mat=mat)
        run = 0 if along_x else 2
        for y in levels:
            mid = (line0 + line1) * 0.5
            box(a, b, y, y + 0.035, line0, mid - 0.003, run, WOOD)
            box(a, b, y, y + 0.035, mid + 0.003, line1, run, WOOD)
        for s in uprights:
            for l in (line0 + 0.03, line1 - 0.03):
                box(s - 0.035, s + 0.035, foot, top, l - 0.03, l + 0.03, 1, FRAME)

    # -- the forge ---------------------------------------------------------------------------------
    def forge(self):
        rng = self.rng
        x0, x1, z0, z1 = FORGE
        frame, walls, stone, floor, props, furn, iron, coal = (self.m(n) for n in ("Frame", "Walls", "Stone", "Floor", "Props", "Furniture", "Iron", "Coal"))
        p0, p1 = PART_Z
        d0, d1 = EDRIC_DOOR
        head = ROOM_FLOOR + DOOR_HEAD
        # rubble: the west wall, the north wall, the hearth wall and Edric's side of the passage
        self.wall("Wall_West", x0, x0 + 0.4, WEST_WALL_FROM, z1 - 0.4, WALL_TOP, "WES")
        self.wall("Wall_North", x0, x1, z1 - 0.4, z1, WALL_TOP, "SNE")
        self.wall("Wall_Hearth", x0 + 0.4, -22.3, p0, p1, WALL_TOP, "SNE")
        self.wall("Wall_Passage", x1 - 0.35, x1, p0 + 0.35, z1 - 0.4, WALL_TOP, "WE")
        # the hearth wall's timber end, with the door to his room
        self.post(frame, -22.2, -1.9, WALL_TOP, 0.2, foot=0.0)
        self.post(frame, x1 - 0.12, -1.9, WALL_TOP, 0.24, foot=0.0)
        for x in (d0 - 0.06, d1 + 0.06):
            frame.box((x - 0.06, 0.1, -1.99), (x + 0.06, head + 0.12, -1.81), 1, FRAME)
        frame.box((d0 - 0.2, head, -2.0), (d1 + 0.2, head + 0.16, -1.8), 0, FRAME)
        self.planks(walls, True, -1.9, -22.1, x1 - 0.24, 0.2, WALL_TOP, holes=((d0 - 0.1, d1 + 0.1, 0.0, head + 0.1),))
        self.hung("Wall_DoorEnd", True, -2.0, -1.8, -22.3, x1, 0.0, WALL_TOP, holes=((d0, d1, 0.0, head),))
        self.leaf("Leaf_Edric", (d0 - 0.02, ROOM_FLOOR + 0.02, p1 + 0.005), 180.0, d1 - d0 - 0.04, DOOR_HEAD - 0.06)
        # the workshop's posts, beams and braces: its south and east sides are open
        for k, (x, z) in enumerate(((x0 + 0.2, -8.0), (-24.0, -8.0), (x1 - 0.2, -8.0), (x1 - 0.2, -5.0))):
            self.post(frame, x, z, WALL_TOP - 0.12, 0.28, name="Post_%d" % k, mat=TAR if k == 3 else FRAME)     # the one nearest the fire is charred
        frame.box((x0, WALL_TOP - 0.14, -8.14), (x1, WALL_TOP + 0.1, -7.86), 0, FRAME)
        frame.box((x1 - 0.34, WALL_TOP - 0.14, -7.86), (x1 - 0.06, WALL_TOP + 0.1, -2.0), 2, FRAME)
        frame.box((x0 + 0.06, WALL_TOP - 0.14, -7.86), (x0 + 0.34, WALL_TOP + 0.1, WEST_WALL_FROM + 0.2), 2, FRAME)
        for z in (-5.0,):                                    # a tie beam and its king post
            frame.box((x0 + 0.1, WALL_TOP - 0.06, z - 0.1), (x1 - 0.1, WALL_TOP + 0.14, z + 0.1), 0, FRAME)
            frame.box((-24.09, WALL_TOP + 0.14, z - 0.08), (-23.91, FORGE_RIDGE[1] - 0.15, z + 0.08), 1, FRAME)
        top = WALL_TOP - 0.14
        self.knees(frame, x0 + 0.2, -8.0, top, ((1, 0), (0, 1)))
        self.knees(frame, -24.0, -8.0, top, ((1, 0), (-1, 0)))
        self.knees(frame, x1 - 0.2, -8.0, top, ((-1, 0), (0, 1)))
        self.knees(frame, x1 - 0.2, -5.0, top, ((0, 1), (0, -1)))
        # plates and gables; the boards over the hearth are black with soot
        for x in (x0 + 0.2, x1 - 0.14):
            frame.box((x - 0.12, WALL_TOP - 0.02, p0), (x + 0.12, WALL_TOP + 0.12, z1 - 0.02), 2, FRAME)
        for z in (1.4, -1.9):
            frame.box((x0 + 0.05, WALL_TOP - 0.02, z - 0.1), (x1 - 0.05, WALL_TOP + 0.12, z + 0.1), 0, FRAME)
        under = lambda x: forge_y(x) - 0.03
        soot = lambda x, y: TAR if abs(x + 24.7) < 1.5 else WOOD
        for line, mat in ((1.42, None), (-1.9, soot), (-8.02, None)):
            self.planks(walls, True, line, x0 + 0.02, x1 - 0.02, WALL_TOP + 0.1, under, mat=mat)
            self.gable("Forge_%s" % ("N" if line > 0 else "Mid" if line > -5 else "S"), True, line - 0.06, line + 0.06, x0 + 0.02, x1 - 0.02, WALL_TOP, under)
        # floors: cinders beaten flat, broken off at the open sides; Edric's boards
        floor.box((x0 + 0.38, 0.0, -8.05), (x1 + 0.02, SHOP_FLOOR, p0 + 0.03), 0, COAL, skip=((1, 0),), mode="stone")
        x = x0 + 0.5
        while x < x1:                                        # the south edge
            w = rng.uniform(0.35, 0.8)
            d = rng.uniform(0.05, 0.4)
            floor.box((x - 0.02, 0.0, -8.15 - d), (x + w + 0.02, SHOP_FLOOR - 0.001, -8.04), 0, COAL, skip=((1, 0),), mode="stone",
                      skew=lambda c: (c[0], c[1] if c[2] > -8.045 else min(c[1], 0.2), c[2]))
            x += w
        z = -8.0
        while z < -2.4:                                      # the east edge
            w, d = rng.uniform(0.35, 0.8), rng.uniform(0.03, 0.3)
            floor.box((x1 + 0.01, 0.0, z - 0.02), (x1 + 0.12 + d, SHOP_FLOOR - 0.001, min(z + w + 0.02, -2.1)), 0, COAL, skip=((1, 0),), mode="stone",
                      skew=lambda c: (c[0], c[1] if c[0] < x1 + 0.015 else min(c[1], 0.2), c[2]))
            z += w
        self.walk("Workshop_Walk", ((x0 + x1) * 0.5 + 0.2, SHOP_FLOOR - 0.1, (-8.05 + p0) * 0.5), (x1 - x0 - 0.36, 0.2, p0 + 8.05))
        for r0, r1 in floor.rows(p0 + 0.05, z1 - 0.4, 0.17):
            lo = d0 if r1 < p1 + 0.02 else x0 + 0.4
            hi = d1 if r1 < p1 + 0.02 else x1 - 0.35
            for a, b in floor.pieces(lo, hi):
                floor.box((a + 0.003, ROOM_FLOOR - 0.04, r0 + 0.003), (b - 0.003, ROOM_FLOOR + rng.uniform(-0.004, 0.0), r1 - 0.003), 0, WOOD)
        self.walk("Room_Walk", ((x0 + x1) * 0.5, ROOM_FLOOR - 0.1, (p0 + z1 - 0.4) * 0.5), (x1 - x0 - 0.7, 0.2, z1 - 0.4 - p0))
        self.hearth()
        # the quench trough, cut from one block, and the hollow log that feeds it from the west eave's gutter
        tx0, tx1, tz0, tz1, rim = -26.92, -26.12, -5.6, -4.0, 0.84
        stone.box((tx0, 0.2, tz0), (tx1, 0.5, tz1), 2, RUBBLE, mode="stone")
        for lo, hi in (((tx0, 0.5, tz0), (tx0 + 0.13, rim, tz1)), ((tx1 - 0.13, 0.5, tz0), (tx1, rim, tz1)),
                       ((tx0 + 0.13, 0.5, tz0), (tx1 - 0.13, rim, tz0 + 0.15)), ((tx0 + 0.13, 0.5, tz1 - 0.15), (tx1 - 0.13, rim, tz1))):
            stone.box(lo, hi, 2, RUBBLE, mode="stone")
        props.box((tx0 + 0.12, 0.6, tz0 + 0.14), (tx1 - 0.12, 0.74, tz1 - 0.14), 2, TAR, skip=((1, 0),))
        self.solid("QuenchTrough", (tx0, 0.2, tz0), (tx1, rim, tz1), block=0.1)
        gx, gy = -28.0, forge_y(-28.0) - 0.13
        for s in (-1, 1):
            props.beam((gx + s * 0.05, gy, FORGE_ROOF[0]), (gx + s * 0.05, gy + 0.03, FORGE_ROOF[1]), 0.025, 0.14, FRAME, up=(s * 0.7, 0.7, 0.0))
        for z in (-8.0, -5.6, -3.2, -0.6, 1.4):
            props.beam((x0 + 0.02, gy - 0.32, z), (gx + 0.02, gy - 0.05, z), 0.05, 0.05, FRAME)
        for s in (-1, 1):
            props.beam((gx, gy - 0.04, -4.8 + s * 0.05), (-26.62, 1.1, -4.8 + s * 0.05), 0.025, 0.12, FRAME, up=(0.0, 0.7, s * 0.7))
        # tongs and hammers on a pegged board
        furn.box((x0 + 0.4, 1.95, -5.95), (x0 + 0.44, 2.13, -4.1), 2, WOOD)
        furn.box((x0 + 0.4, 1.35, -5.95), (x0 + 0.43, 1.5, -4.1), 2, WOOD)
        for k in range(9):
            z = -5.85 + k * 0.205
            ln = rng.uniform(0.42, 0.62)
            for s in (-1, 1):
                iron.beam((x0 + 0.46, 2.02, z + s * 0.012), (x0 + 0.47, 2.02 - ln * 0.72, z + s * 0.035), 0.014, 0.02, IRON, up=(1.0, 0.0, 0.0))
                iron.beam((x0 + 0.47, 2.02 - ln * 0.72, z + s * 0.035), (x0 + 0.47, 2.02 - ln, z + s * 0.012), 0.016, 0.02, IRON, up=(1.0, 0.0, 0.0))
        self.barrel(props, -22.72, -2.5, y=SHOP_FLOOR, radius=0.3, height=0.84, name="Cask")
        self.edric_room()
        # roof
        c, peak, tan = FORGE_RIDGE
        r0, r1 = FORGE_ROOF
        rafters = [-8.55, -7.6, -6.7, -5.8, -4.9, -4.0, -3.15, -1.6, -0.7, 0.2, 1.1, 1.85]
        sooty = lambda z: -4.3 < z < -1.2
        self.slope("z", c, peak, tan, -1, r0, r1, 4.0, rafters=rafters, sooty=sooty, pale=((3, -7.2, 2, 1.1),))
        east = lambda z: (0.0, 3.8 if z < LOFT[2] - 0.12 else 3.49)      # under the loft it stops at the loft's wall
        self.slope("z", c, peak, tan, 1, r0, r1, 3.8, clip=east, rafters=rafters, sooty=sooty)
        self.cap("z", c, peak, tan, r0, r1)
        self.pitched("Roof_ForgeWest", "z", c, peak, tan, -1, r0, r1, 4.0)
        self.pitched("Roof_ForgeEast", "z", c, peak, tan, 1, r0, r1, 3.5)

    def hearth(self):
        rng = self.rng
        stone, coal, iron, props, frame, furn = (self.m(n) for n in ("Stone", "Coal", "Iron", "Props", "Frame", "Furniture"))
        x0, x1, z0, z1 = HEARTH
        top = HEARTH_TOP
        stone.box((x0 + 0.07, 0.1, z0 + 0.07), (x1 - 0.07, top - 0.05, z1), 0, RUBBLE, skip=((1, 0),), mode="stone")
        niche = ((0.95, 1.65, 0.0, 0.78),)
        self.face(stone, (x0, z0), (x1, z0), 0.2, top - 0.04, (0.0, -1.0), niche)
        self.face(stone, (x0, z0), (x0, z1), 0.2, top - 0.04, (-1.0, 0.0))
        self.face(stone, (x1, z0), (x1, z1), 0.2, top - 0.04, (1.0, 0.0))
        stone.box((x0 + 0.95, 0.3, z0 + 0.05), (x0 + 1.65, 0.78, z0 + 0.075), 0, TAR)          # the ash hole, with kindling in it
        for k in range(5):
            stone.log((x0 + 1.04 + k * 0.12, 0.42 + (k % 2) * 0.09, z0 - 0.04), (x0 + 1.06 + k * 0.12, 0.42 + (k % 2) * 0.09, z0 + 0.2), 0.045, WOOD, sides=6, rings=2, wobble=0.0)
        x = x0                                               # flat stones round the bed of coals
        while x < x1 - 0.05:
            w = min(rng.uniform(0.35, 0.6), x1 - x)
            stone.stone((x + w * 0.5, top - 0.03, z0 + 0.14), (w * 1.03, 0.14, 0.32), yaw=rng.uniform(-0.05, 0.05))
            x += w
        # cheeks, a timber across them, the hood drawing in to the stack
        hood = 2.12
        for a, b, out in ((x0, x0 + 0.34, 1.0), (x1 - 0.34, x1, -1.0)):
            stone.box((a + 0.05, top - 0.1, z0 + 0.12), (b - 0.05, hood, z1), 1, RUBBLE, mode="stone")
            self.face(stone, (a, z0 + 0.06), (b, z0 + 0.06), top, hood, (0.0, -1.0))
            self.face(stone, (a, z0 + 0.06), (a, z1), top, hood, (-1.0, 0.0))
            self.face(stone, (b, z0 + 0.06), (b, z1), top, hood, (1.0, 0.0))
        stone.box((x0 + 0.3, top - 0.02, z1 - 0.22), (x1 - 0.3, hood + 0.1, z1 + 0.0), 0, TAR)       # sooted back
        frame.box((x0 - 0.05, hood - 0.02, z0 - 0.08), (x1 + 0.05, hood + 0.22, z0 + 0.26), 0, TAR)
        cx0, cx1, cz0, cz1, high = CHIMNEY
        y, shoulder = hood + 0.18, 3.5
        lo, hi = (x0 + 0.02, z0 + 0.04, x1 - 0.02), (cx0, cz0, cx1)
        while y < shoulder - 0.05:
            h = min(rng.uniform(0.2, 0.28), shoulder - y)
            t = (y - hood - 0.18) / (shoulder - hood - 0.18)
            a, f, b = (lo[i] + (hi[i] - lo[i]) * t for i in range(3))
            stone.box((a + 0.08, y, f + 0.08), (b - 0.08, y + h, z1 + 0.1), 0, RUBBLE, mode="stone")
            self.face(stone, (a, f), (b, f), y, y + h, (0.0, -1.0))
            self.face(stone, (a, f), (a, z1), y, y + h, (-1.0, 0.0))
            self.face(stone, (b, f), (b, z1), y, y + h, (1.0, 0.0))
            y += h
        stone.box((cx0 + 0.07, shoulder - 0.1, cz0 + 0.07), (cx1 - 0.07, high - 0.08, cz1 - 0.07), 1, RUBBLE, mode="stone")
        for a, b, out in (((cx0, cz0), (cx1, cz0), (0.0, -1.0)), ((cx0, cz1), (cx1, cz1), (0.0, 1.0)), ((cx0, cz0), (cx0, cz1), (-1.0, 0.0)), ((cx1, cz0), (cx1, cz1), (1.0, 0.0))):
            self.face(stone, a, b, shoulder, high, out)
        for a, b in (((cx0 - 0.05, cz0 - 0.05), (cx1 + 0.05, cz0 + 0.22)), ((cx0 - 0.05, cz1 - 0.22), (cx1 + 0.05, cz1 + 0.05)),
                     ((cx0 - 0.05, cz0 + 0.2), (cx0 + 0.22, cz1 - 0.2)), ((cx1 - 0.22, cz0 + 0.2), (cx1 + 0.05, cz1 - 0.2))):
            stone.box((a[0], high - 0.05, a[1]), (b[0], high + 0.1, b[1]), 0, RUBBLE, mode="stone")         # the rim
        stone.box((cx0 + 0.2, high - 0.02, cz0 + 0.2), (cx1 - 0.2, high + 0.0, cz1 - 0.2), 0, TAR)
        self.lumps(coal, (x0 + x1) * 0.5, top, z0 + 0.72, 0.78, 0.42, 0.14, 46)
        coal.log(((x0 + x1) * 0.5, top - 0.03, z0 + 0.75), ((x0 + x1) * 0.5, top + 0.02, z0 + 0.75), 0.85, COAL, sides=10, rings=2, wobble=0.0)
        self.light("HearthEmbers", (-24.7, top + 0.42, z0 + 0.45))
        self.solid("Hearth", (x0, 0.1, z0), (x1, top, z1), block=0.1)
        self.solid("Hood", (x0, hood, z0 + 0.04), (x1, 3.4, z1))
        self.solid("Cheek_W", (x0, top, z0 + 0.06), (x0 + 0.34, hood, z1))
        self.solid("Cheek_E", (x1 - 0.34, top, z0 + 0.06), (x1, hood, z1))
        self.solid("Chimney", (cx0, 3.4, cz0), (cx1, high, cz1))
        # bellows on a trestle, their nozzle through the west cheek
        f = Frame((-26.58, 1.18, -2.72), yaw=0.0)
        for y, tilt in ((0.0, 0.0), (0.3, -14.0)):
            g = f.sub((0.0, y, 0.0), roll=tilt)
            for z_a, z_b in ((-0.26, -0.09), (-0.085, 0.085), (0.09, 0.26)):
                g.box(furn, (-0.42, 0.0, z_a), (0.34 if abs(z_a + z_b) < 0.1 else 0.2, 0.035, z_b), 0, WOOD)
        furn.box((-26.96, 1.21, -2.95), (-26.32, 1.5, -2.49), 0, CLOTH, mode="stone",
                 skew=lambda c: (c[0], c[1] if c[1] < 1.3 or c[0] < -26.6 else 1.27, c[2]))
        iron.log((-26.26, 1.22, -2.72), (-25.62, 1.2, -2.72), 0.035, IRON, sides=6, rings=2, wobble=0.0)
        for x in (-26.92, -26.3):
            for z in (-2.94, -2.5):
                furn.box((x - 0.035, 0.3, z - 0.035), (x + 0.035, 1.18, z + 0.035), 1, FRAME)
        furn.beam((-26.95, 1.62, -2.72), (-26.95, 2.35, -3.7), 0.05, 0.05, FRAME)                   # the pump pole
        self.solid("Bellows", (-27.05, 0.3, -3.0), (-26.0, 1.6, -2.45), block=0.1)

    def edric_room(self):
        furn, iron = self.m("Furniture"), self.m("Iron")
        y = ROOM_FLOOR
        # a table under the north wall, a stool, pegs with a leather apron, a shelf over the bed
        self.bench(furn, Frame((-23.0, y, 0.82)), 0.62, 0.32, 0.72)
        self.solid("Table", (-23.62, y, 0.5), (-22.38, y + 0.72, 1.16), block=0.05)
        self.candle(-22.65, y + 0.72, 0.9, "EdricCandle")
        self.jar(furn, -23.35, y + 0.72, 0.95, 0.075, 0.2)
        furn.log((-23.05, y + 0.72, 0.72), (-23.05, y + 0.77, 0.72), 0.1, WOOD, sides=9, rings=2, wobble=0.0)        # a bowl
        furn.log((-23.05, y, 0.05), (-23.05, y + 0.42, 0.05), 0.17, FRAME, sides=9, rings=2, wobble=0.0)            # a stool
        self.solid("Stool", (-23.2, y, -0.1), (-22.9, y + 0.42, 0.2), block=0.05)
        furn.box((-26.9, 1.95, 1.0), (-25.2, 1.985, 1.2), 0, WOOD)
        for x in (-26.75, -25.35):
            furn.box((x - 0.03, 1.72, 1.12), (x + 0.03, 1.95, 1.2), 1, FRAME)
        for k, x in enumerate((-26.6, -26.25, -25.75)):
            self.jar(furn, x, 1.985, 1.1, 0.07 + 0.012 * (k % 2), 0.2, TAR if k else PALE)
        self.cloths(furn, -25.45, 1.985, 1.1, True, 2)
        furn.box((-20.89, 1.85, -1.1), (-20.85, 1.95, 0.6), 2, WOOD)
        for z in (-0.9, -0.4, 0.1, 0.45):
            furn.log((-20.88, 1.9, z), (-20.99, 1.94, z), 0.014, FRAME, sides=5, rings=2, wobble=0.0)
        furn.framed((-20.95, 1.45, -0.4), (0, 0, 1), (0, 1, 0), (1, 0, 0), (0.24, 0.45, 0.03), 1, TAR, mode="stone", jitter=0.12)     # the apron
        furn.framed((-20.95, 1.5, 0.28), (0, 0, 1), (0, 1, 0), (1, 0, 0), (0.2, 0.4, 0.045), 1, CLOTH, mode="stone", jitter=0.14)     # a shirt
        self.sack(furn, -21.2, y, 0.86, 20.0)
        self.at("edricBed", -25.9, y, 0.6, 0.0)
        self.at("edricNight", -25.4, y, -0.45, 0.0)
        self.area("roomEdric", FORGE[0] + 0.4, FORGE[1] - 0.35, y, WALL_TOP, PART_Z[1], FORGE[3] - 0.4)
        self.area("doorEdric", EDRIC_DOOR[0], EDRIC_DOOR[1], y, y + DOOR_HEAD, PART_Z[0], PART_Z[1])

    # -- the passage and the loft ------------------------------------------------------------------
    def loft(self):
        rng = self.rng
        x0, x1, z0, z1 = LOFT
        frame, walls, floor, props, furn, rope, iron = (self.m(n) for n in ("Frame", "Walls", "Floor", "Props", "Furniture", "Rope", "Iron"))
        F = LOFT_FLOOR
        west, east = -20.35, -17.1
        for k, (x, size) in enumerate(((west, 0.26), (east, 0.22))):
            for j, z in enumerate((-4.58, 1.73)):
                self.post(frame, x, z, LOFT_WALL, size, name="PassagePost_%d%d" % (k, j))
                inward = 1 if k == 0 else -1
                self.knees(frame, x, z, 2.86, ((inward, 0), (0, 1 if j == 0 else -1)), reach=0.62, size=0.1)
            frame.box((x - 0.1, 2.84, z0 + 0.02), (x + 0.1, 3.03, z1 - 0.02), 2, FRAME)               # girders
        hx0, hx1, hz0, hz1 = HATCH
        for z in (-4.6, -3.95, -3.3, -2.67, -1.49, -0.9, -0.25, 0.4, 1.05, 1.74):                     # joists
            frame.box((x0 + 0.02, 3.03, z - 0.05), (x1 - 0.02, 3.19, z + 0.05), 0, FRAME)
        frame.box((hx1 + 0.01, 3.03, hz0 - 0.03), (hx1 + 0.1, 3.19, hz1 + 0.06), 2, FRAME)
        for r0, r1 in floor.rows(x0, x1, 0.16):
            spans = [(z0 - 0.04, z1 + 0.04)]
            if r0 < hx1 - 0.02:
                spans = [(z0 - 0.04, hz0), (hz1, z1 + 0.04)]
            for a, b in spans:
                for p, q in floor.pieces(a, b):
                    floor.box((r0 + 0.003, 3.19, p + 0.002), (r1 - 0.003, F + rng.uniform(-0.004, 0.0), q - 0.002), 2, WOOD)
        for r0, r1 in floor.rows(OPENING[0], OPENING[1], 0.16):                                       # the sill over the store's wall
            floor.box((x1 - 0.01, 3.19, r0 + 0.003), (LADDER_B[0], F - 0.002, r1 - 0.003), 0, WOOD)
        frame.box((LADDER_B[0] - 0.07, 3.03, OPENING[0] - 0.1), (LADDER_B[0] - 0.005, 3.19, OPENING[1] + 0.1), 2, FRAME)
        y = F - 0.1
        self.walk("Loft_South", ((x0 + x1) * 0.5, y, (z0 + hz0) * 0.5), (x1 - x0, 0.2, hz0 - z0))
        self.walk("Loft_North", ((x0 + x1) * 0.5, y, (hz1 + z1) * 0.5), (x1 - x0, 0.2, z1 - hz1))
        self.walk("Loft_Mid", ((hx1 + x1) * 0.5, y, (hz0 + hz1) * 0.5), (x1 - hx1, 0.2, hz1 - hz0))
        self.walk("Loft_Sill", ((x1 + LADDER_B[0]) * 0.5, y, (OPENING[0] + OPENING[1]) * 0.5), (LADDER_B[0] - x1, 0.2, OPENING[1] - OPENING[0]))
        # walls: boards outside, studs and plates inside
        opening = ((OPENING[0], OPENING[1], F - 0.05, LOFT_WALL + 1.0),)
        hoist = ((HOIST[0], HOIST[1], F, LOFT_WALL - 0.1),)
        for line, holes in ((x0 + 0.03, ()), (x1 - 0.05, opening)):
            self.planks(walls, False, line, z0, z1, 3.05, LOFT_WALL, holes=holes)
        under = lambda x: loft_y(x) - 0.03
        self.planks(walls, True, z1 - 0.03, x0, x1, 3.02, under, gone=(-18.35, -19.3))                  # two boards gone, road side
        self.planks(walls, True, z0 + 0.03, x0, x1, 3.02, under, holes=hoist)
        for x in (x0 + 0.13, x1 - 0.13):
            frame.box((x - 0.07, LOFT_WALL - 0.13, z0 + 0.05), (x + 0.07, LOFT_WALL + 0.02, OPENING[0] - 0.02 if x > -18 else z1 - 0.05), 2, FRAME)
            if x > -18:
                frame.box((x - 0.07, LOFT_WALL - 0.13, OPENING[1] + 0.02), (x + 0.07, LOFT_WALL + 0.02, z1 - 0.05), 2, FRAME)
        for z in (OPENING[0] - 0.06, OPENING[1] + 0.06):                                               # the opening's jambs
            frame.box((x1 - 0.16, F, z - 0.06), (x1 + 0.02, LOFT_WALL + 0.02, z + 0.06), 1, FRAME)
        for z in (-3.2, 0.5):
            frame.box((x0 + 0.05, F, z - 0.05), (x0 + 0.16, LOFT_WALL - 0.1, z + 0.05), 1, FRAME)
        for z, s in ((z0, -1), (z1, 1)):                                                               # outside: a rail over the passage, a tie at the eaves
            frame.box((x0 - 0.02, 2.98, z - 0.04), (x1 + 0.02, 3.22, z + 0.05), 0, FRAME)
        frame.box((x0, LOFT_WALL - 0.08, z1 - 0.08), (x1, LOFT_WALL + 0.06, z1 + 0.04), 0, FRAME)
        frame.box((x0, LOFT_WALL - 0.12, z0 - 0.05), (x1, LOFT_WALL + 0.04, z0 + 0.08), 0, FRAME)
        for x in (HOIST[0] - 0.05, HOIST[1] + 0.05):
            frame.box((x - 0.05, 3.19, z0 - 0.04), (x + 0.05, LOFT_WALL - 0.1, z0 + 0.09), 1, FRAME)
        for name, along_x, l0, l1, a, b, holes in (("Loft_W", False, x0, x0 + 0.13, z0, z1, ()), ("Loft_E", False, x1 - 0.13, x1, z0, z1, ((OPENING[0], OPENING[1], F, 6.0),)),
                                                   ("Loft_N", True, z1 - 0.13, z1, x0 + 0.13, x1 - 0.13, ()), ("Loft_S", True, z0, z0 + 0.13, x0 + 0.13, x1 - 0.13, ((HOIST[0], HOIST[1], F, LOFT_WALL - 0.1),))):
            self.hung(name, along_x, l0, l1, a, b, 3.0, LOFT_WALL, holes)
            if along_x: self.gable(name, True, l0, l1, x0, x1, LOFT_WALL, under)
        # the hoist: a bar across the opening, the beam out of the gable, a wheel, the rope down to its hook
        furn.log((HOIST[0] - 0.1, F + 0.95, z0 + 0.14), (HOIST[1] + 0.1, F + 0.95, z0 + 0.14), 0.045, FRAME, sides=7, rings=2, wobble=0.0)
        self.solid("HoistBar", (HOIST[0], F + 0.88, z0 + 0.1), (HOIST[1], F + 1.02, z0 + 0.19))
        frame.box((-18.84, 5.3, -6.0), (-18.66, 5.5, -3.2), 2, FRAME)
        for s in (-1, 1):
            props.box((-18.75 + s * 0.06 - 0.018, 4.98, -5.93), (-18.75 + s * 0.06 + 0.018, 5.32, -5.77), 1, FRAME)
        props.log((-18.8, 5.08, -5.85), (-18.7, 5.08, -5.85), 0.1, FRAME, sides=10, rings=2, wobble=0.0)
        rope.log((-18.75, 5.08, -5.95), (-18.75, 2.45, -5.95), 0.018, ROPE, sides=5, rings=3, wobble=0.006)
        rope.log((-18.75, 5.16, -5.8), (-18.08, F + 0.95, z0 - 0.04), 0.018, ROPE, sides=5, rings=3, wobble=0.006)      # its tail, tied off beside the opening
        iron.box((-18.77, 2.2, -5.97), (-18.73, 2.45, -5.93), 1, IRON, mode="iron")
        iron.box((-18.77, 2.2, -5.97), (-18.73, 2.24, -5.82), 2, IRON, mode="iron")
        iron.box((-18.77, 2.2, -5.86), (-18.73, 2.32, -5.82), 1, IRON, mode="iron")
        # rails round the hatch: its far end and its east side (the west side is the wall)
        ex, ez = hx1 + 0.04, hz0 - 0.04
        for x, z in ((ex, ez), (ex, hz1), (west + 0.12, ez)):
            frame.box((x - 0.035, F - 0.05, z - 0.035), (x + 0.035, F + 0.98, z + 0.035), 1, FRAME)
        for yy in (F + 0.48, F + 0.92):
            furn.log((ex, yy, ez - 0.06), (ex, yy, hz1 + 0.05), 0.03, FRAME, sides=6, rings=2, wobble=0.0)
            furn.log((x0 + 0.1, yy + 0.01, ez), (ex + 0.06, yy + 0.01, ez), 0.03, FRAME, sides=6, rings=2, wobble=0.0)
        self.solid("HatchRail_E", (ex - 0.035, F, ez), (ex + 0.035, F + 0.97, hz1))
        self.solid("HatchRail_S", (x0 + 0.13, F, ez - 0.035), (ex, F + 0.97, ez + 0.035))
        self.keep_out("Hatch", (x0, F - 0.3, hz0 - 0.1), (hx1 + 0.05, F + 0.9, hz1))
        self.ladder("Ladder_Passage", "Ladder_Passage", LADDER_A[0], LADDER_A[1], False)
        self.ladder("Ladder_Back", "Ladder_Back", LADDER_B[0], LADDER_B[1], True)
        ax, az = LADDER_A
        self.keep_out("Behind_Passage", (ax - 0.5, 0.0, az - 0.12), (ax + 0.42, 1.9, az + 0.5))
        bx, bz = LADDER_B
        self.keep_out("Behind_Back", (bx - 0.45, 0.2, bz - 0.42), (bx + 0.12, 1.9, bz + 0.42))
        # what is stored: sacks and crates under the low eaves, clear of both ladders' ends and the hoist
        for x, z, s, yaw in ((-20.0, 1.25, 0.6, 5.0), (-19.35, 1.3, 0.5, -8.0), (-17.65, -3.9, 0.62, 4.0), (-17.7, 1.2, 0.6, 9.0)):
            self.crate(furn, x, F, z, s, yaw)
            self.solid("LoftCrate_%d" % int(abs(x * 100)), (x - s * 0.52, F, z - s * 0.52), (x + s * 0.52, F + s * 0.85, z + s * 0.52), block=0.05)
        self.crate(furn, -17.66, F + 0.52, -3.88, 0.42, 20.0)
        for x, z, yaw in ((-17.6, -3.2, 80.0), (-17.62, -2.75, 95.0), (-17.65, 0.45, 100.0), (-20.05, 0.55, 85.0), (-20.05, 0.1, 92.0)):
            self.sack(furn, x, F, z, yaw, flat=True)
        self.sack(furn, -17.6, F + 0.2, -2.97, 88.0, flat=True)
        self.solid("LoftSacks_E", (-17.9, F, -3.5), (-17.15, F + 0.42, -2.5), block=0.05)
        self.solid("LoftSacks_W", (-20.35, F, -0.15), (-19.8, F + 0.3, 0.85), block=0.05)
        rope.ring((-18.5, F + 0.03, 1.2), 0.2, 0.03, ROPE)
        rope.ring((-18.48, F + 0.085, 1.22), 0.19, 0.03, ROPE)
        # the road side's lantern, on the store's post
        self.lantern("PassageLantern", (-17.42, 2.38, 1.68), (-1.0, 0.0, 0.0))
        frame.box((-17.5, 2.43, 1.65), (-17.2, 2.48, 1.7), 0, FRAME)
        self.area("roomLoft", x0 + 0.15, x1 - 0.15, F, LOFT_RIDGE[1], z0 + 0.15, z1 - 0.15)
        self.area("doorLoft", x1 - 0.15, x1 + 0.2, F, F + 1.8, OPENING[0], OPENING[1])     # up to the back room's air: no gap between the two
        # roof: the store's ridge runs into its east slope, and there the slope stops (the loft opens under it)
        c, peak, tan = LOFT_RIDGE
        w, e, r0, r1 = LOFT_ROOF
        rafters = [-5.05, -4.1, -3.2, -2.3, -0.3, 0.6, 1.5, 2.15]

        c_store = STORE_RIDGE[0]

        def valley(z):
            full = e - c
            return (0.0, min(full, (peak - store_y(z)) / tan)) if STORE_ROOF[1] < z < STORE_ROOF[2] else (0.0, full)

        self.slope("z", c, peak, tan, -1, r0, r1, c - w, rafters=rafters + [-1.3])
        self.slope("z", c, peak, tan, 1, r0, r1, e - c, clip=valley, rafters=rafters, pale=((2, 0.4, 2, 0.9),))
        self.cap("z", c, peak, tan, r0, r1)
        self.pitched("Roof_LoftWest", "z", c, peak, tan, -1, r0, r1, c - w)
        self.pitched("Roof_LoftEastS", "z", c, peak, tan, 1, r0, -2.2, e - c)
        self.pitched("Roof_LoftEastN", "z", c, peak, tan, 1, -0.4, r1, e - c)
        # between them the slope stops at the valley: strips as long as the shingles, or a man on the roof drops into the loft
        for k, (a, b) in enumerate(((-2.2, -1.75), (-1.75, -0.85), (-0.85, -0.4))):
            self.pitched("Roof_LoftValley_%d" % k, "z", c, peak, tan, 1, a, b, valley(c_store)[1] if k == 1 else STORE[0] - c)

    # -- the store ---------------------------------------------------------------------------------
    def store(self):
        rng = self.rng
        x0, x1, z0, z1 = STORE
        frame, walls, floor, furn, iron, props = (self.m(n) for n in ("Frame", "Walls", "Floor", "Furniture", "Iron", "Props"))
        F, T, S = STORE_FLOOR, WALL_T, 0.68
        head = F + DOOR_HEAD
        d0, d1 = SHOP_DOOR
        hx0, hx1, hy0, hy1 = TOOL_HATCH
        # the rubble sill, broken only by the shop's door
        self.sill((x0, z1), (x1, z1), (0.0, 1.0), -0.3, S, T + 0.05)
        self.sill((x0, z0), (x1, z0), (0.0, -1.0), -0.3, S, T + 0.05)
        self.sill((x1, z0), (x1, z1), (1.0, 0.0), -0.3, S, T + 0.05, holes=((d0 - z0, d1 - z0),))
        self.sill((x0, z0), (x0, z1), (-1.0, 0.0), -0.3, S, 0.22)
        # posts, sill beam, plate
        for z, xs in ((z1 - 0.12, (-14.8, -12.02, -9.2)), (z0 + 0.12, (-14.8, -12.02, hx0 - 0.1, hx1 + 0.1, -8.0))):
            for x in (x0 + 0.1, *xs, x1 - 0.12):
                frame.box((x - 0.1, S, z - 0.13), (x + 0.1, WALL_TOP - 0.1, z + 0.13), 1, FRAME)
            for a, b in frame.pieces(x0, x1, 3.0, 5.0):
                frame.box((a, S - 0.02, z - 0.13), (b, S + 0.12, z + 0.13), 0, FRAME)
                frame.box((a, WALL_TOP - 0.12, z - 0.12), (b, WALL_TOP + 0.04, z + 0.12), 0, FRAME)
        for z in (d0 - 0.07, d1 + 0.07):
            frame.box((x1 - 0.27, F - 0.1, z - 0.07), (x1 + 0.03, head + 0.14, z + 0.07), 1, FRAME)
        frame.box((x1 - 0.27, head, d0 - 0.2), (x1 + 0.04, head + 0.16, d1 + 0.2), 2, FRAME)
        frame.box((x1 - 0.25, WALL_TOP - 0.12, z0 + 0.02), (x1, WALL_TOP + 0.05, z1 - 0.02), 2, FRAME)
        frame.box((x0, 2.95, z0 + 0.02), (x0 + 0.2, 3.14, z1 - 0.02), 2, FRAME)
        for z in (-2.6, 0.2):
            frame.box((x0 + 0.02, S, z - 0.08), (x0 + 0.2, 2.95, z + 0.08), 1, FRAME)
        hatch = ((hx0, hx1, hy0, hy1),)
        door = ((d0 - 0.1, d1 + 0.1, 0.0, head + 0.1),)
        self.planks(walls, True, z1 - 0.13, x0 + 0.15, x1 - 0.15, S + 0.05, WALL_TOP)
        self.planks(walls, True, z0 + 0.13, x0 + 0.15, x1 - 0.15, S + 0.05, WALL_TOP, holes=hatch)
        self.planks(walls, False, x1 - 0.13, z0 + 0.15, z1 - 0.15, S + 0.05, WALL_TOP, holes=door)
        self.planks(walls, False, x0 + 0.1, z0 + 0.05, z1 - 0.05, S - 0.02, 2.98)
        under = lambda z: store_y(z) - 0.03
        self.planks(walls, False, x1 - 0.1, z0 + 0.02, z1 - 0.02, WALL_TOP + 0.02, under)
        # the partition: boards from the floor to the roof
        p = -12.02
        b0, b1 = BACK_DOOR
        self.planks(walls, False, p, z0 + T, z1 - T, F, under, holes=((b0 - 0.1, b1 + 0.1, 0.0, head + 0.1),), gone=(-1.05,))
        for z in (b0 - 0.05, b1 + 0.05):
            frame.box((BACK_PART[0], F, z - 0.05), (BACK_PART[1], head + 0.12, z + 0.05), 1, FRAME)
        frame.box((BACK_PART[0], head, b0 - 0.15), (BACK_PART[1], head + 0.14, b1 + 0.15), 2, FRAME)
        frame.box((BACK_PART[0], WALL_TOP - 0.05, z0 + 0.1), (BACK_PART[1], WALL_TOP + 0.09, z1 - 0.1), 2, FRAME)
        frame.box((BACK_PART[0], F, -1.4), (BACK_PART[1], store_y(-1.3) - 0.2, -1.24), 1, FRAME)
        for x in (-14.8, -9.2):                                                                        # tie beams
            frame.box((x - 0.08, WALL_TOP - 0.02, z0 + 0.1), (x + 0.08, WALL_TOP + 0.14, z1 - 0.1), 2, FRAME)
            frame.box((x - 0.07, WALL_TOP + 0.14, -1.37), (x + 0.07, store_y(-1.3) - 0.2, -1.23), 1, FRAME)
        self.hung("Wall_ShopN", True, z1 - T, z1, x0, x1, -0.1, WALL_TOP)
        self.hung("Wall_ShopS", True, z0, z0 + T, x0, x1, -0.1, WALL_TOP, holes=hatch)
        self.hung("Wall_ShopE", False, x1 - T, x1, z0 + T, z1 - T, -0.1, WALL_TOP, holes=((d0, d1, -0.1, head),))
        self.hung("Wall_ShopW", False, x0, x0 + 0.2, z0 + T, z1 - T, -0.1, 3.0)
        self.hung("Wall_Back", False, BACK_PART[0], BACK_PART[1], z0 + T, z1 - T, F - 0.1, WALL_TOP, holes=((b0, b1, F - 0.1, head),))
        self.gable("Wall_Back", False, BACK_PART[0], BACK_PART[1], z0 + T, z1 - T, WALL_TOP, under)
        self.gable("Wall_ShopE", False, x1 - 0.16, x1 - 0.04, z0, z1, WALL_TOP, under)
        self.leaf("Leaf_Shop", (x1 - T - 0.02, F + 0.02, d1 + 0.02), -90.0, d1 - d0 - 0.04, DOOR_HEAD - 0.06)
        self.leaf("Leaf_Back", (BACK_PART[1] + 0.09, F + 0.02, b0 - 0.02), 90.0, b1 - b0 - 0.04, DOOR_HEAD - 0.06)
        # the tool hatch: a counter board outside and in, its shutter propped open
        frame.box((hx0 - 0.1, hy0 - 0.1, z0 - 0.02), (hx1 + 0.1, hy0 - 0.03, z0 + 0.24), 0, FRAME)
        frame.box((hx0 - 0.1, hy1, z0 - 0.02), (hx1 + 0.1, hy1 + 0.1, z0 + 0.24), 0, FRAME)
        for r0, r1 in furn.rows(z0 - 0.42, z0 + 0.3, 0.17):
            furn.box((hx0 - 0.08, hy0 - 0.03, r0 + 0.003), (hx1 + 0.08, hy0 + 0.015, r1 - 0.003), 0, WOOD)
        for x in (hx0 + 0.05, hx1 - 0.05):
            furn.beam((x, 0.75, z0 - 0.02), (x, hy0 - 0.03, z0 - 0.36), 0.06, 0.06, FRAME)
            furn.beam((x, hy0 + 0.02, z0 - 0.38), (x, hy1 - 0.12, z0 - 0.78), 0.03, 0.03, FRAME)
        s = Frame((0.0, hy1 + 0.02, z0 - 0.03), pitch=12.0)
        for r0, r1 in walls.rows(hx0 - 0.03, hx1 + 0.03, 0.17):
            s.box(walls, (r0 + 0.003, 0.0, -0.86), (r1 - 0.003, 0.028, 0.0), 2, WOOD)
        for z in (-0.7, -0.15):
            s.box(walls, (hx0, 0.028, z - 0.05), (hx1, 0.05, z + 0.05), 0, FRAME)
        self.solid("HatchBoard", (hx0 - 0.08, hy0 - 0.08, z0 - 0.42), (hx1 + 0.08, hy0 + 0.015, z0 + 0.3))
        # floor
        for r0, r1 in floor.rows(z0 + T, z1 - T, 0.17):
            for a, b in floor.pieces(x0 + 0.2, x1 - T):
                floor.box((a + 0.003, F - 0.05, r0 + 0.003), (b - 0.003, F + rng.uniform(-0.004, 0.0), r1 - 0.003), 0, WOOD)
        floor.box((x1 - T - 0.01, F - 0.12, d0), (x1 + 0.04, F, d1), 2, FRAME)
        self.walk("Store_Walk", ((x0 + 0.2 + x1) * 0.5, F - 0.1, (z0 + z1) * 0.5), (x1 - x0 - 0.2, 0.2, z1 - z0 - 2.0 * T))
        self.shop()
        self.back_room()
        self.porch()
        # roof
        c, peak, tan = STORE_RIDGE
        e, r0, r1 = STORE_ROOF
        lc, lp, lt = LOFT_RIDGE
        west = lc + (lp - peak) / lt                          # where the ridge meets the loft's slope

        def valley(side):
            full = (c - r0) if side < 0 else (r1 - c)
            return lambda x: (0.0, full) if x > LOFT[1] else (0.0, max(0.0, (peak - loft_y(x)) / tan))

        rafters = [-15.9, -14.8, -13.8, -12.8, -11.2, -10.2, -9.2, -8.2, -7.2, -6.2]
        self.slope("x", c, peak, tan, -1, west, e, c - r0, clip=valley(-1), rafters=rafters, ends=(False, True), pale=((4, -13.6, 2, 1.2),))
        self.slope("x", c, peak, tan, 1, west, e, r1 - c, clip=valley(1), rafters=rafters, ends=(False, True), pale=((5, -9.6, 2, 0.9), (2, -14.4, 1, 1.3)))
        self.cap("x", c, peak, tan, west + 0.4, e)
        for side in (-1, 1):                                  # a board down each valley
            low = c + side * (peak - loft_y(LOFT_ROOF[1])) / tan
            self.m("Roof").beam((west, peak + 0.07, c), (LOFT_ROOF[1], loft_y(LOFT_ROOF[1]) + 0.07, low), 0.2, 0.025, FRAME)
        for side, name in ((-1, "S"), (1, "N")):               # the ridge's end over the loft's opening, down to the valley
            self.pitched("Roof_StoreEnd" + name, "x", c, peak, tan, side, west, x0, 0.45)
        self.pitched("Roof_StoreS", "x", c, peak, tan, -1, x0, e, c - r0)
        self.pitched("Roof_StoreN", "x", c, peak, tan, 1, x0, e, r1 - c)

    def shop(self):
        rng = self.rng
        furn, iron = self.m("Furniture"), self.m("Iron")
        x0, x1, z0, z1 = STORE
        F = STORE_FLOOR
        cx0, cx1, cz0, cz1, top = COUNTER
        for r0, r1 in furn.rows(cx0 - 0.03, cx1 + 0.05, 0.17):
            furn.box((r0 + 0.003, top - 0.06, cz0), (r1 - 0.003, top, cz1 + 0.04), 2, WOOD)
        self.planks(furn, False, cx1 - 0.05, cz0, cz1, F, top - 0.06)
        for z in (cz0 + 0.05, -1.85, cz1 - 0.05):
            for x in (cx0 + 0.06, cx1 - 0.11):
                furn.box((x - 0.045, F, z - 0.045), (x + 0.045, top - 0.06, z + 0.045), 1, FRAME)
        self.planks(furn, True, cz1 - 0.02, cx0 + 0.05, cx1 - 0.05, F, top - 0.06)
        furn.box((cx0 + 0.05, F + 0.45, cz0 + 0.05), (cx1 - 0.1, F + 0.485, cz1 - 0.05), 2, WOOD)
        self.cloths(furn, cx0 + 0.25, F + 0.485, -3.2, False, 3)
        self.crate(furn, -9.45, F + 0.485, -2.4, 0.36, 4.0)
        self.solid("Counter", (cx0, F, cz0), (cx1, top, cz1), block=0.1)
        # behind it: half-empty shelves against the partition
        self.shelving(furn, False, -11.94, -11.5, -3.75, -1.1, (0.75, 1.3, 1.85), 2.35, F, (-3.72, -2.42, -1.13))
        for z in (-3.45, -3.0, -1.9, -1.5):
            self.cloths(furn, -11.72, 1.885, z, False, rng.randrange(2, 5))
        for k, z in enumerate((-3.5, -3.15, -2.1, -1.75, -1.4)):
            if k < 2:
                self.barrel(furn, -11.72, z, y=1.335, radius=0.14, height=0.34)
            else:
                self.jar(furn, -11.72 + rng.uniform(-0.05, 0.05), 1.335, z, rng.uniform(0.08, 0.11), rng.uniform(0.22, 0.32))
        for z, s in ((-3.4, 0.36), (-2.85, 0.32), (-1.6, 0.38)):
            self.crate(furn, -11.72, 0.785, z, s, rng.uniform(-6.0, 6.0))
        self.solid("Shelves", (-11.95, F, -3.8), (-11.48, 2.35, -1.05), block=0.1)
        # against the north wall: two boards, boxes
        self.shelving(furn, True, 0.95, 1.33, -8.45, -6.6, (0.85, 1.5), 1.95, F, (-8.41, -6.64))
        for x, s in ((-8.1, 0.34), (-7.3, 0.36), (-6.95, 0.3)):
            self.crate(furn, x, 0.885, 1.14, s, rng.uniform(-6.0, 6.0))
        self.jar(furn, -8.2, 1.535, 1.15, 0.1, 0.28)
        self.jar(furn, -7.9, 1.535, 1.13, 0.085, 0.24, WOOD)
        self.cloths(furn, -7.2, 1.535, 1.14, True, 3)
        self.solid("SideShelves", (-8.47, F, 0.93), (-6.58, 1.95, 1.35), block=0.1)
        # goods and tools along the south wall
        self.barrel(furn, -6.72, -3.45, y=F, name="ShopCask_0")
        self.barrel(furn, -7.4, -3.52, y=F, name="ShopCask_1")
        self.sack(furn, -8.05, F, -3.55, 10.0)
        self.sack(furn, -8.45, F, -3.5, -25.0)
        self.sack(furn, -8.27, F + 0.42, -3.55, 80.0, flat=True)
        self.solid("ShopSacks", (-8.75, F, -3.9), (-7.85, F + 0.7, -3.3), block=0.05)
        wall = z0 + WALL_T
        furn.box((-8.9, 2.2, wall - 0.02), (-6.7, 2.32, wall + 0.03), 0, WOOD)
        for k, x in enumerate((-8.7, -8.3, -7.9, -7.5, -7.1)):
            furn.log((x, 2.4, wall + 0.1), (x + rng.uniform(-0.03, 0.03), 1.3, wall + 0.08), 0.019, WOOD, sides=6, rings=2, wobble=0.0)
            if k % 2 == 0:      # a spade
                iron.box((x - 0.1, 1.02, wall + 0.06), (x + 0.1, 1.32, wall + 0.085), 1, IRON, mode="iron")
            else:               # a pick
                iron.box((x - 0.24, 2.36, wall + 0.08), (x + 0.24, 2.41, wall + 0.12), 0, IRON, mode="iron")
        self.at("storekeeperDay", -10.3, F, -1.7, 90.0)
        self.at("scales", -9.42, top + 0.145, -1.05, 80.0)
        self.at("shopFloor", -7.9, F, -1.4)                       # where a customer stands
        self.area("roomShop", BACK_PART[1], x1 - WALL_T, F, WALL_TOP, z0 + WALL_T, z1 - WALL_T)
        self.area("doorShop", x1 - WALL_T, x1, F, F + DOOR_HEAD, SHOP_DOOR[0], SHOP_DOOR[1])
        self.area("doorBack", BACK_PART[0], BACK_PART[1], F, F + DOOR_HEAD, BACK_DOOR[0], BACK_DOOR[1])

    def back_room(self):
        rng = self.rng
        furn, iron = self.m("Furniture"), self.m("Iron")
        x0, _, z0, z1 = STORE
        F = STORE_FLOOR
        self.shelving(furn, True, z0 + WALL_T + 0.02, z0 + WALL_T + 0.5, -16.72, -14.75, (0.75, 1.35, 1.95), 2.45, F, (-16.68, -14.79))
        for x, s in ((-16.4, 0.36), (-15.95, 0.38), (-15.2, 0.4)):
            self.crate(furn, x, 0.785, z0 + 0.52, s, rng.uniform(-5.0, 5.0))
        for x in (-16.45, -16.1, -15.25):
            self.sack(furn, x, 1.385, z0 + 0.52, rng.uniform(-20.0, 20.0), flat=True)
        for x in (-16.4, -15.6, -15.1):
            self.jar(furn, x, 1.985, z0 + 0.5, rng.uniform(0.08, 0.1), rng.uniform(0.2, 0.28))
        self.cloths(furn, -16.0, 1.985, z0 + 0.52, True, 3)
        self.solid("StockShelves", (-16.75, F, z0 + WALL_T), (-14.72, 2.45, z0 + WALL_T + 0.52), block=0.1)
        # the ledger desk by the north wall, a log for a stool
        self.bench(furn, Frame((-14.4, F, 0.95)), 0.78, 0.35, 0.78)
        self.solid("Desk", (-15.2, F, 0.58), (-13.6, F + 0.78, 1.32), block=0.05)
        y = F + 0.78
        for s in (-1, 1):
            furn.framed((-14.5 + s * 0.115, y + 0.02, 0.86), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.112, 0.014, 0.15), 0, PALE, mode="stone")
        furn.box((-14.74, y, 0.7), (-14.26, y + 0.008, 1.02), 0, TAR)
        self.candle(-13.92, y, 0.98, "StoreCandle")
        self.jar(furn, -14.05, y, 0.75, 0.03, 0.07)
        furn.log((-14.4, F, 0.2), (-14.4, F + 0.45, 0.2), 0.19, FRAME, sides=10, rings=2, wobble=0.0)
        self.solid("LogStool", (-14.57, F, 0.03), (-14.23, F + 0.45, 0.37), block=0.05)
        # grain sacks in the corner
        for x, z, yaw in ((-16.45, 1.0, 10.0), (-16.0, 1.05, -20.0), (-16.4, 0.55, 70.0)):
            self.sack(furn, x, F, z, yaw)
        self.sack(furn, -16.2, F + 0.5, 0.95, 15.0, flat=True)
        self.solid("GrainSacks", (-16.75, F, 0.35), (-15.75, F + 0.7, 1.3), block=0.05)
        self.at("storekeeperBed", -13.3, F, -3.42, 0.0)
        self.at("storekeeperNight", -13.75, F, -2.35, 180.0)
        self.at("chest", -12.58, F, -2.12, 0.0)
        self.at("lockedChest", -12.56, F, -0.72, 0.0)
        self.area("roomBack", x0 + 0.2, BACK_PART[0], F, 5.3, z0 + WALL_T, z1 - WALL_T)

    def porch(self):
        rng = self.rng
        x0, x1, z0, z1 = PORCH
        frame, floor = self.m("Frame"), self.m("Floor")
        F = PORCH_FLOOR
        for r0, r1 in floor.rows(z0, z1, 0.17):
            floor.box((x0 + 0.02, F - 0.05, r0 + 0.003), (x1 + rng.uniform(-0.03, 0.03), F + rng.uniform(-0.004, 0.0), r1 - 0.003), 0, WOOD)
        for x in (x0 + 0.15, (x0 + x1) * 0.5, x1 - 0.1):
            frame.box((x - 0.07, -0.2, z0 + 0.03), (x + 0.07, F - 0.05, z1 - 0.03), 2, FRAME)
        self.walk("Porch_Walk", ((x0 + x1) * 0.5, F - 0.1, (z0 + z1) * 0.5), (x1 - x0, 0.2, z1 - z0))
        east, r0, r1, high, tan = PORCH_ROOF
        beam = high - (x1 - 0.15 - x0) * tan - 0.1
        line = x1 - 0.15
        for k, z in enumerate((-4.05, -2.35, -0.05, 1.45)):
            self.post(frame, line, z, beam - 0.08, 0.18, foot=-0.25, name="PorchPost_%d" % k)
            self.knees(frame, line, z, beam - 0.1, tuple((0, s) for s in (-1, 1) if r0 + 0.5 < z + s * 0.6 < r1 - 0.4), reach=0.42, size=0.08)
        frame.box((line - 0.09, beam - 0.1, r0 + 0.05), (line + 0.09, beam + 0.05, r1 - 0.05), 2, FRAME)
        frame.box((x0 - 0.02, high - 0.24, r0 + 0.05), (x0 + 0.1, high - 0.08, r1 - 0.05), 2, FRAME)
        self.slope("z", x0, high, tan, 1, r0, r1, east - x0, rafters=[-4.2, -3.2, -2.2, -1.2, -0.2, 0.8, 1.6], pale=((3, -1.5, 2, 0.8),))
        self.pitched("Roof_Porch", "z", x0, high, tan, 1, r0, r1, east - x0)
        # the lantern by the door
        frame.box((x0 - 0.02, 2.3, SHOP_DOOR[1] + 0.27), (x0 + 0.3, 2.35, SHOP_DOOR[1] + 0.32), 0, FRAME)
        self.lantern("PorchLantern", (x0 + 0.22, 2.25, SHOP_DOOR[1] + 0.295), (1.0, 0.0, 0.0))

    # -- the yard ----------------------------------------------------------------------------------
    def yard(self):
        rng = self.rng
        # the anvil's stump, on the cinder floor
        self.piece("AnvilStump", *ANVIL, 0.0, base=SHOP_FLOOR)
        props, iron = self.m("Props"), self.m("Iron")
        props.log((0.0, -0.04, 0.0), (0.0, STUMP, 0.0), 0.34, FRAME, sides=14, rings=4, wobble=0.0)
        for y in (0.1, STUMP - 0.12):
            iron.log((0.0, y, 0.0), (0.0, y + 0.05, 0.0), 0.363, IRON, sides=14, rings=2, wobble=0.0)
        props.log((0.42, 0.0, 0.1), (0.3, 0.62, 0.02), 0.017, WOOD, sides=6, rings=2, wobble=0.0)       # a sledge leaning on it
        iron.box((0.36, 0.0, 0.02), (0.5, 0.1, 0.18), 2, IRON, mode="iron")
        self.solid("Stump", (-0.31, 0.0, -0.31), (0.31, STUMP, 0.31), block=0.15)
        self.anchor("anvil", 0.0, STUMP, 0.0, 10.0)
        self.anchor("edricDay", 0.05, 0.0, 0.86, 183.0)
        self.end()

        self.piece("Workbench", *WORKBENCH, base=SHOP_FLOOR)
        props, iron = self.m("Props"), self.m("Iron")
        self.bench(props, I, 0.88, 0.36, 0.78, leg=0.12)
        self.crate(props, 0.55, 0.78, 0.02, 0.26, 8.0)
        for k in range(4):
            iron.box((-0.55 + k * 0.05, 0.78, -0.24), (-0.52 + k * 0.05, 0.8, 0.22), 2, IRON, mode="iron")
        props.log((-0.12, 0.8, -0.14), (0.16, 0.8, 0.04), 0.014, WOOD, sides=5, rings=2, wobble=0.0)      # a hammer
        iron.box((-0.17, 0.78, -0.2), (-0.09, 0.84, -0.06), 2, IRON, mode="iron")
        self.lumps(self.m("Coal"), -0.3, 0.02, 0.0, 0.3, 0.2, 0.12, 10)
        self.solid("Bench", (-0.9, 0.0, -0.38), (0.9, 0.79, 0.38), block=0.1)
        self.end()

        self.piece("Grindstone", *GRINDSTONE)
        props, iron = self.m("Props"), self.m("Iron")
        for s in (-1, 1):
            props.box((s * 0.27 - 0.045, -0.05, -0.55), (s * 0.27 + 0.045, 0.06, 0.55), 2, FRAME)
            for z in (-1, 1):
                props.beam((s * 0.27, 0.02, z * 0.42), (s * 0.27, 0.72, z * 0.08), 0.08, 0.08, FRAME, up=(1.0, 0.0, 0.0))
            props.box((s * 0.27 - 0.045, 0.64, -0.16), (s * 0.27 + 0.045, 0.74, 0.16), 2, FRAME)
        for z in (-0.4, 0.4):
            props.box((-0.27, 0.12, z - 0.04), (0.27, 0.2, z + 0.04), 0, FRAME)
        self.m("Stone").log((-0.055, 0.76, 0.0), (0.055, 0.76, 0.0), 0.39, RUBBLE, sides=18, rings=2, wobble=0.0, smooth=False)
        iron.log((-0.36, 0.76, 0.0), (0.36, 0.76, 0.0), 0.022, IRON, sides=6, rings=2, wobble=0.0)
        iron.box((0.34, 0.75, -0.015), (0.37, 0.98, 0.015), 1, IRON, mode="iron")
        props.log((0.355, 0.96, 0.0), (0.5, 0.96, 0.0), 0.02, WOOD, sides=6, rings=2, wobble=0.0)
        self.trough(props, Frame((0.0, 0.0, 0.0), yaw=90.0), 0.4, 0.2)
        self.solid("Stone", (-0.36, 0.0, -0.55), (0.42, 1.12, 0.55), block=0.1)
        self.end()

        self.piece("CharcoalBunker", *BUNKER)
        walls, coal, frame = self.m("Walls"), self.m("Coal"), self.m("Frame")
        for z in (-1.08, 1.08):
            for y0 in (-0.1, 0.17, 0.44, 0.71):
                walls.box((-0.55, y0 + 0.004, z - 0.02), (0.53, y0 + 0.26, z + 0.02), 0, WOOD)
        for y0 in (-0.1, 0.17, 0.44):
            walls.box((-0.55, y0 + 0.004, -1.06), (-0.51, y0 + 0.26, 1.06), 2, WOOD)
        for x, z in ((-0.58, -1.05), (-0.58, 1.05), (0.46, -1.14), (0.46, 1.14), (-0.6, 0.0)):
            frame.box((x - 0.05, -0.35, z - 0.05), (x + 0.05, 1.0, z + 0.05), 1, FRAME)
        for rx, rz, y in ((0.52, 1.03, 0.34), (0.44, 0.85, 0.52), (0.28, 0.55, 0.66)):
            coal.box((-rx, -0.1, -rz), (rx, y, rz), 0, COAL, skip=((1, 0),), mode="stone", skew=lambda c: (c[0] * (0.8 if c[1] > 0.2 else 1.0), c[1], c[2] * (0.85 if c[1] > 0.2 else 1.0)))
        self.lumps(coal, 0.0, 0.3, 0.0, 0.46, 0.98, 0.42, 90, size=(0.12, 0.26))
        self.solid("Bunker", (-0.6, 0.0, -1.12), (0.53, 0.95, 1.12), block=0.1)
        self.end()

        self.piece("IronRack", *IRON_RACK)
        frame, iron = self.m("Props"), self.m("Iron")
        for x in (-1.1, -0.1, 0.95):
            for z in (-0.3, 0.3):
                frame.box((x - 0.05, -0.3, z - 0.05), (x + 0.05, 1.72, z + 0.05), 1, FRAME)
            for y in (0.35, 0.82, 1.3):
                frame.box((x - 0.045, y, -0.38), (x + 0.045, y + 0.08, 0.36), 2, FRAME)
        for y, n in ((0.43, 6), (0.9, 4), (1.38, 5)):
            for k in range(n):
                a, b = -1.25 + rng.uniform(-0.12, 0.1), 1.1 + rng.uniform(-0.3, 0.15)
                w = rng.choice((0.03, 0.045, 0.06))
                z = -0.24 + k * 0.095
                iron.box((a, y, z), (b, y + 0.028, z + w), 0, IRON, mode="iron")
        for k in range(3):                       # long bars leaning against it
            iron.beam((1.12 + k * 0.05, 0.0, -0.42), (0.98 + k * 0.05, 1.95, 0.02), 0.03, 0.03, IRON)
        self.solid("Rack", (-1.3, 0.0, -0.4), (1.2, 1.75, 0.38), block=0.1)
        self.end()

        self.piece("MendingHeap", *MENDING)
        walls, props, iron = self.m("Walls"), self.m("Props"), self.m("Iron")
        for x in (-1.22, -0.41, 0.41, 1.22):
            for y0 in (-0.15, 0.14, 0.42):
                walls.box((x - 0.02, y0 + 0.003, -0.55), (x + 0.02, y0 + 0.275, 0.52), 2, WOOD)
            walls.box((x - 0.045, -0.3, -0.62), (x + 0.045, 0.78, -0.53), 1, FRAME)
        for y0 in (-0.15, 0.14, 0.42):
            walls.box((-1.24, y0 + 0.003, 0.5), (1.24, y0 + 0.275, 0.54), 0, WOOD)
        for bay, kind in ((-0.81, "pick"), (0.0, "spade"), (0.81, "bar")):      # what waits to be mended, sorted by kind
            for k in range(8):
                c = (bay + rng.uniform(-0.08, 0.08), 0.1 + k * 0.075, -0.05 + rng.uniform(-0.12, 0.12))
                f = Frame(c, yaw=rng.uniform(-24.0, 24.0), pitch=rng.uniform(-20.0, 14.0))
                f.log(props, (0.0, 0.0, -0.42), (0.0, 0.0, 0.36), 0.019, WOOD, sides=5, rings=2, wobble=0.0)
                if kind == "pick":
                    f.box(iron, (-0.26, -0.022, -0.44), (0.26, 0.022, -0.39), 0, IRON, mode="iron")
                elif kind == "spade":
                    f.box(iron, (-0.1, -0.012, -0.68), (0.1, 0.012, -0.4), 2, IRON, mode="iron")
                else:
                    f.box(iron, (-0.02, 0.02, -0.5), (0.02, 0.055, 0.42), 2, IRON, mode="iron")
        self.solid("Heap", (-1.26, 0.0, -0.62), (1.26, 0.75, 0.55), block=0.1)
        self.end()

        self.piece("OxStall", *OX_STALL)
        frame, props, rope, straps = self.m("Frame"), self.m("Props"), self.m("Rope"), self.m("Furniture")
        for k, (x, z) in enumerate(((-1.4, -0.75), (1.4, -0.75), (-1.4, 0.75), (1.4, 0.75))):
            foot = self.gl(x, z) - 0.35
            frame.box((x - 0.14, foot, z - 0.14), (x + 0.14, 2.62, z + 0.14), 1, FRAME)
            self.solid("StallPost_%d" % k, (x - 0.14, foot + 0.3, z - 0.14), (x + 0.14, 2.62, z + 0.14), block=0.1)
        for z in (-0.75, 0.75):
            frame.box((-1.72, 2.55, z - 0.11), (1.72, 2.78, z + 0.11), 0, FRAME)
            props.log((-1.72, 1.02, z), (1.72, 1.04, z), 0.075, FRAME, sides=8, rings=4, wobble=0.008)
            self.solid("StallRail_%s" % ("S" if z < 0 else "N"), (-1.6, 0.94, z - 0.08), (1.6, 1.12, z + 0.08), block=0.05)
        for x in (-1.4, 1.4):
            frame.box((x - 0.1, 2.76, -1.05), (x + 0.1, 2.94, 1.05), 2, FRAME)
        for x in (-1.4, 1.4):
            for z in (-1, 1):
                frame.beam((x, 2.05, z * 0.75), (x - math.copysign(0.45, x), 2.58, z * 0.75), 0.1, 0.1, FRAME, up=(1.0, 0.5, 0.0))
        props.log((-1.75, 2.0, 0.75 + 0.2), (1.75, 2.0, 0.75 + 0.2), 0.1, FRAME, sides=9, rings=4, wobble=0.0)     # the windlass
        for s in (-1, 1):
            props.log((s * 1.6, 1.72, 0.95), (s * 1.6, 2.28, 0.95), 0.022, WOOD, sides=6, rings=2, wobble=0.0)
        for x in (-0.55, 0.5):
            for z0_, z1_, y1_ in ((0.86, 0.42, 2.0), (-0.75, -0.42, 2.56)):
                rope.log((x, y1_, z0_), (x, 1.02, z1_), 0.016, ROPE, sides=5, rings=2, wobble=0.0)
            grid = [[(x + dx, 0.86 + 0.18 * (abs(z) / 0.44) ** 2, z) for dx in (-0.17, 0.17)] for z in (-0.44, -0.24, 0.0, 0.24, 0.44)]
            straps.sheet(grid, CLOTH)
        self.crate(props, 2.15, self.gl(2.15, -0.1) - 0.02, -0.1, 0.45, 12.0)
        self.solid("ShoeBox", (1.9, 0.0, -0.36), (2.4, 0.38, 0.16), block=0.05)
        self.keep_out("Stall", (-1.5, -0.3, -0.8), (1.5, 1.5, 0.8))
        self.end()

        self.piece("OxTrough", *OX_TROUGH)
        props = self.m("Props")
        self.trough(props, I, 0.88, 0.12)
        for x in (-0.62, 0.62):
            props.box((x - 0.07, -0.25, -0.26), (x + 0.07, 0.12, 0.26), 2, FRAME)
        props.box((-0.82, 0.3, -0.16), (0.82, 0.38, 0.16), 0, TAR, skip=((1, 0),))
        self.solid("Trough", (-0.95, 0.0, -0.26), (0.95, 0.47, 0.26), block=0.1)
        self.end()

        self.piece("PassageCrate", *CRATE)
        props = self.m("Props")
        self.crate(props, 0.0, 0.0, 0.0, 0.62)
        self.crate(props, 0.06, 0.52, -0.03, 0.4, 24.0)
        self.solid("Crate", (-0.32, 0.0, -0.32), (0.32, 0.85, 0.32), block=0.1)
        self.end()

        self.piece("PorchGoods", *PORCH_GOODS, 0.0, base=PORCH_FLOOR)
        props = self.m("Props")
        self.barrel(props, -0.2, -0.55, y=0.0, name="Cask")
        self.crate(props, -0.18, 0.0, 0.2, 0.56, 6.0)
        self.sack(props, 0.42, 0.0, -0.5, 30.0)
        self.solid("Crate", (-0.47, 0.0, -0.1), (0.12, 0.47, 0.5), block=0.1)
        self.solid("Sack", (0.2, 0.0, -0.7), (0.64, 0.58, -0.3), block=0.05)
        self.end()

        self.piece("PorchBench", *PORCH_BENCH, base=PORCH_FLOOR)
        props = self.m("Props")
        for z0_, z1_ in ((-0.17, -0.003), (0.003, 0.17)):
            props.box((-0.82, 0.4, z0_), (0.82, 0.45, z1_), 0, WOOD)
        for x in (-0.62, 0.62):
            props.box((x - 0.04, 0.0, -0.15), (x + 0.04, 0.4, 0.15), 1, FRAME)
        props.box((-0.62, 0.14, -0.025), (0.62, 0.2, 0.025), 0, FRAME)
        self.solid("Bench", (-0.82, 0.0, -0.17), (0.82, 0.45, 0.17), block=0.05)
        self.end()

    def build(self):
        self.piece("Range", CENTRE[0], CENTRE[1], 0.0, base=0.0)
        self.forge()
        self.loft()
        self.store()
        self.end_range()
        self.yard()
        self.anchor("storeFeature", *STORE_FEATURE)      # world x, z: the layout's company-store


SiteDressing, IN = _DRESSING["bind"](first=10, centre=CENTRE, lib=globals())
EDRIC_DRAWS, SHOP_DRAWS, BACK_DRAWS = 1214, 4153, 2697   # random numbers the first furniture took: what is built after it keeps its shape


class ForgeStoreSite(SiteDressing, ForgeStore):
    """The forge and store themselves; `ForgeStore` alone is what the other site scripts build on."""
    def __init__(self, seed=57):
        super().__init__(seed)
        self.containers, self.split = [], {}

    def build(self):
        self.piece("Range", CENTRE[0], CENTRE[1], 0.0, base=0.0)
        self.forge()
        with self.drawing(0):
            self.rng.seed(70)
            self.workshop()
        self.loft()
        self.store()
        self.insides()
        self.end_range()
        self.yard()
        self.furniture()
        self.anchor("storeFeature", *STORE_FEATURE)      # world x, z: the layout's company-store

    def insides(self):
        """World coordinates, as the range is written: every room's air, under its own roof."""
        forge, loft, store = ("z", FORGE_RIDGE[0], FORGE_RIDGE[1] - 0.02, FORGE_RIDGE[2]), ("z", LOFT_RIDGE[0], LOFT_RIDGE[1] - 0.02, LOFT_RIDGE[2]), ("x", STORE_RIDGE[0], STORE_RIDGE[1] - 0.02, STORE_RIDGE[2])
        x0, x1, z0, z1 = HEARTH
        self.split["Range"] = IN.piece(self._p["meshes"], [
            Room(FORGE[0] + 0.2, -21.05, 0.25, WALL_TOP - 0.1, -7.6, -1.9), Room(FORGE[0] + 0.05, FORGE[1] - 0.05, WALL_TOP - 0.1, 9.0, -8.0, -1.9, roof=forge),
            Room(FORGE[0] + 0.2, FORGE[1] - 0.17, 0.35, 9.0, -1.9, 1.42, roof=forge),
            Room(LOFT[0] + 0.03, LOFT[1] - 0.05, 3.12, 9.0, LOFT[2] + 0.03, LOFT[3] - 0.03, roof=loft),
            Room(STORE[0] - 0.05, STORE[1] - 0.13, 0.25, 9.0, STORE[2] + 0.13, STORE[3] - 0.13, roof=store)],
            hearths=[(x0 + 0.3, x1 - 0.3, HEARTH_TOP - 0.08, 2.3, z0 + 0.1, z1 + 0.05)], cut=("Roof",), min_cut=0.4)

    def table_top(self, name, x, z, hx, hz, top, y=0.0):
        """A plank table on four legs with the kit's scrubbed top."""
        furn = self.m("Furniture")
        for r0, r1 in furn.rows(*((z - hz, z + hz) if hx >= hz else (x - hx, x + hx)), 0.17):
            a, b = ((x - hx, r0 + 0.001), (x + hx, r1 - 0.001)) if hx >= hz else ((r0 + 0.001, z - hz), (r1 - 0.001, z + hz))
            furn.box((a[0], y + top - 0.05, a[1]), (b[0], y + top, b[1]), 0 if hx >= hz else 2, self.TOP)
        for sx in (-1, 1):
            for sz in (-1, 1):
                a, b = x + sx * (hx - 0.1), z + sz * (hz - 0.08)
                furn.box((a - 0.04, y, b - 0.04), (a + 0.04, y + top - 0.05, b + 0.04), 1, self.OAK)
        for sz in (-1, 1):
            furn.box((x - hx + 0.1, y + top - 0.16, z + sz * (hz - 0.08) - 0.014), (x + hx - 0.1, y + top - 0.05, z + sz * (hz - 0.08) + 0.014), 0, self.OAK)
        self.solid(name, (x - hx, y, z - hz), (x + hx, y + top, z + hz), block=0.05)

    def peg_rail(self, a, b, y, line, out):
        """A rail of pegs on a wall square to z: from x `a` to `b`; `out`: +1 or -1, the way the pegs point."""
        props = self.m("Props")
        lo, hi = sorted((line, line + out * 0.03))
        props.box((a, y, lo), (b, y + 0.09, hi), 0, self.OAK)
        n = max(2, int(round((b - a) / 0.4)) + 1)
        for k in range(n):
            x = a + 0.08 + (b - a - 0.16) * k / (n - 1)
            props.log((x, y + 0.045, line + out * 0.02), (x, y + 0.075, line + out * 0.13), 0.012, WOOD, sides=6, rings=2, wobble=0.0)
        return [a + 0.08 + (b - a - 0.16) * k / (n - 1) for k in range(n)]

    def box_of(self, x, y, z, hx, hz, h, yaw=0.0, lid=True):
        """A nailed goods box: planks on battens, half its lid left off."""
        rng, f, m = self.rng, Frame((x, y, z), yaw), self.m("Furniture")
        for s in (-1, 1):
            f.box(m, (s * (hx - 0.012) - 0.012, 0.01, -hz + 0.012), (s * (hx - 0.012) + 0.012, h, hz - 0.012), 2, self.BOARD)
            f.box(m, (-hx, 0.01, s * hz - 0.012), (hx, h, s * hz + 0.012), 0, self.BOARD)
            for k in range(2):
                f.box(m, (-hx + 0.05 + (hx * 2 - 0.15) * k, 0.0, s * (hz + 0.012) - 0.01), (-hx + 0.1 + (hx * 2 - 0.15) * k, h, s * (hz + 0.012) + 0.01), 1, self.OAK)
        f.box(m, (-hx + 0.02, 0.01, -hz + 0.01), (hx - 0.02, 0.03, hz - 0.01), 0, self.BOARD)
        n = 3
        for k in range(n if lid else 1):
            z0, z1 = -hz - 0.01 + (2 * hz + 0.02) * k / n, -hz - 0.01 + (2 * hz + 0.02) * (k + 1) / n
            f.box(m, (-hx - 0.012, h, z0 + 0.002), (hx + 0.012 + rng.uniform(-0.01, 0.01), h + 0.018, z1 - 0.002), 0, self.BOARD)

    def folded(self, x, y, z, hx, hz, h, mat=None):
        self.m("Cloth").framed((x, y + h * 0.5, z), (1, 0, 0), (0, 1, 0), (0, 0, 1), (hx, h * 0.5, hz), 0, CLOTH if mat is None else mat, mode="stone", jitter=0.07)

    def pile(self, x, y, z, hx, hz, n, h=0.045):
        for k in range(n):
            self.folded(x + self.rng.uniform(-0.015, 0.015), y + k * h, z + self.rng.uniform(-0.015, 0.015), hx, hz, h + 0.004)

    def tag(self, x, y, z, along_x, strokes):
        """A price tag on a shelf's edge: a pale chip on a nail, tallied in charcoal. Its face looks along +x, or (along_x) -z."""
        props, r = self.m("Props"), self.rng.uniform(-0.004, 0.004)
        lo, hi = ((x - 0.035, y - 0.05, z - 0.006), (x + 0.035, y, z)) if along_x else ((x, y - 0.05, z - 0.035), (x + 0.006, y, z + 0.035))
        props.box(lo, hi, 0 if along_x else 2, PALE)
        for k in range(strokes):
            d = -0.022 + k * 0.011
            if along_x:
                props.box((x + d - 0.0018, y - 0.04 + r, z - 0.0072), (x + d + 0.0018, y - 0.012 + r, z - 0.0055), 1, TAR, skip=((0, 0), (0, 1), (1, 0), (1, 1), (2, 1)))
            else:
                props.box((x + 0.0055, y - 0.04 + r, z + d - 0.0018), (x + 0.0072, y - 0.012 + r, z + d + 0.0018), 1, TAR, skip=((0, 0), (1, 0), (1, 1), (2, 0), (2, 1)))

    # -- the workshop ------------------------------------------------------------------------------
    def workshop(self):
        """What lies about round Edric's fire; the anvil, its stump, the bench and the grindstone are pieces or the scene's own."""
        F, rim = SHOP_FLOOR, HEARTH_TOP + 0.045
        self.goods((("Bucket_01", -26.5, F, -3.62, 30.0), ("SM_ToolTong_01a", -24.05, rim, -3.34, 78.0, 0.85, (90.0, 0.0)), ("SM_ToolHammer_01a", -25.25, rim, -3.36, 100.0, 0.75, (90.0, 0.0)),
                    ("SM_WickedBasket_01a", -23.62, F, -3.85, 15.0, 1.25)))
        self.lumps(self.m("Coal"), -23.62, F + 0.1, -3.85, 0.16, 0.1, 0.09, 12, size=(0.05, 0.09))
        for a, b, y in ((-25.9, -25.42, 2.9), (-23.98, -23.45, 2.9)):                                   # smoke on the wall beside the stack
            self.mark(self.MARK_SOOT, (a, -2.115), (b, -2.115), 0.5, 0.0, (0.0, 1.0), up=(2.35, 3.1, (0.0, -1.0)))
        self.mark(self.MARK_SOOT, (CHIMNEY[0] + 0.05, CHIMNEY[2] - 0.03), (CHIMNEY[1] - 0.05, CHIMNEY[2] - 0.03), 0.5, 0.0, (0.0, 1.0), up=(3.5, 5.2, (0.0, -1.0)))

    # -- Edric's room ------------------------------------------------------------------------------
    def edric_room(self):
        with self.drawing(EDRIC_DRAWS):
            self.rng.seed(71)
            self.edric_inside()
        y = ROOM_FLOOR
        self.at("edricBed", -25.9, y, 0.6, 0.0)
        self.at("edricNight", -25.4, y, -0.45, 0.0)
        self.area("roomEdric", FORGE[0] + 0.4, FORGE[1] - 0.35, y, WALL_TOP, PART_Z[1], FORGE[3] - 0.4)
        self.area("doorEdric", EDRIC_DOOR[0], EDRIC_DOOR[1], y, y + DOOR_HEAD, PART_Z[0], PART_Z[1])

    def edric_inside(self):
        """A bed against the wall the chimney warms, a table for one, his box; tools and iron have come in with him."""
        rng, furn = self.rng, self.m("Furniture")
        y, wall = ROOM_FLOOR, FORGE[3] - 0.4
        self.dark_under(FORGE[0] + 0.45, FORGE[1] - 0.4, y - 0.051, PART_Z[1] + 0.1, wall - 0.05)
        self.table_top("Table", -23.0, 0.83, 0.62, 0.33, 0.72, y=y)
        self.candle(-22.65, y + 0.72, 0.9, "EdricCandle")
        t = y + 0.72
        self.goods((("Meal_Bowl", -23.05, t, 0.68, 0.0), ("Meal_Spoon", -22.88, t, 0.66, 20.0), ("Meal_Mug", -22.78, t, 0.64, 60.0), ("Meal_BreadChunk", -23.3, t, 0.72, 30.0), ("Jug_02", -23.4, t, 0.98, 40.0, 0.42)))
        # a shelf over the bed, on brackets
        s = 1.985
        furn.box((-26.95, 1.95, wall - 0.27), (-25.0, s, wall + 0.02), 0, self.BOARD)
        for x in (-26.75, -25.2):
            furn.beam((x, 1.7, wall - 0.01), (x, 1.95, wall - 0.22), 0.045, 0.05, self.OAK)
        self.goods((("Jug_03", -26.7, s, wall - 0.14, 0.0, 0.5), ("Jug_01", -26.42, s, wall - 0.13, 70.0, 0.42), ("SM_ToolHammer_01a", -25.95, s, wall - 0.13, 95.0, 0.7, (90.0, 0.0)), ("SM_Bottle_03a", -25.62, s, wall - 0.12, 0.0)))
        self.pile(-25.27, s, wall - 0.13, 0.17, 0.12, 3)
        # pegs by the door: his apron, a cloak, a shirt
        self.goods((("PegRail", -20.9, 1.95, -0.25, 270.0), ("Cloak_Hung", -20.92, 1.95, 0.05, 270.0)))
        furn.framed((-20.97, 1.5, -0.55), (0, 0, 1), (0, 1, 0), (1, 0, 0), (0.24, 0.42, 0.022), 1, TAR, mode="stone", jitter=0.1)
        # iron stock standing in the corner, a sack of charcoal
        iron = self.m("Iron")
        for k in range(4):
            iron.box((-27.02 + k * 0.05, y, -1.52 + k * 0.03), (-26.99 + k * 0.05, y + 1.25 + rng.uniform(-0.25, 0.2), -1.48 + k * 0.03), 1, IRON, mode="iron",
                     skew=lambda c: (c[0] - (0.06 if c[1] > 1.0 else 0.0), c[1], c[2] - (0.1 if c[1] > 1.0 else 0.0)))
        self.good("SM_Sack_01", -21.25, y, 0.85, 20.0)
        self.solid("CharcoalSack", (-21.5, y, 0.6), (-20.95, y + 0.55, 1.1), block=0.05)
        self.rushes(-25.7, y, 0.0, 0.85, 0.22, 16)
        door = (EDRIC_DOOR[0] + EDRIC_DOOR[1]) * 0.5
        self.mark(self.MUD, (door, PART_Z[1] + 0.02), (door - 0.25, -0.2), 0.6, y + 0.005)
        self.mark(self.LANE, (door - 0.1, -1.2), (-24.6, -0.45), 0.36, y + 0.008, (0.0, 1.0))
        self.mark(self.MUD, (-22.6, -0.6), (-23.6, 0.1), 0.45, y + 0.006)

    # -- the shop ----------------------------------------------------------------------------------
    def shop(self):
        with self.drawing(SHOP_DRAWS):
            self.rng.seed(72)
            self.shop_inside()
        F, top = STORE_FLOOR, COUNTER[4]
        self.at("storekeeperDay", -10.3, F, -1.7, 90.0)
        self.at("scales", -9.42, top + 0.145, -1.05, 80.0)
        self.at("shopFloor", -7.9, F, -1.4)                       # where a customer stands
        self.area("roomShop", BACK_PART[1], STORE[1] - WALL_T, F, WALL_TOP, STORE[2] + WALL_T, STORE[3] - WALL_T)
        self.area("doorShop", STORE[1] - WALL_T, STORE[1], F, F + DOOR_HEAD, SHOP_DOOR[0], SHOP_DOOR[1])
        self.area("doorBack", BACK_PART[0], BACK_PART[1], F, F + DOOR_HEAD, BACK_DOOR[0], BACK_DOOR[1])

    def shop_inside(self):
        """J4: a barrier of a counter, half-empty shelves behind it with the price on every board, tools on a pegged rail."""
        rng, furn, props, iron = self.rng, self.m("Furniture"), self.m("Props"), self.m("Iron")
        x0, x1, z0, z1 = STORE
        F = STORE_FLOOR
        self.dark_under(x0 + 0.25, x1 - WALL_T, F - 0.061, z0 + WALL_T, z1 - WALL_T)
        cx0, cx1, cz0, cz1, top = COUNTER
        for r0, r1 in furn.rows(cx0 - 0.04, cx1 + 0.06, 0.26):
            furn.box((r0 + 0.002, top - 0.075, cz0), (r1 - 0.002, top, cz1 + 0.06 + rng.uniform(-0.015, 0.015)), 2, self.TOP)
        self.planks(furn, False, cx1 - 0.05, cz0, cz1, F, top - 0.075)
        for z in (cz0 + 0.05, -1.85, cz1 - 0.05):
            for x in (cx0 + 0.06, cx1 - 0.11):
                furn.box((x - 0.045, F, z - 0.045), (x + 0.045, top - 0.075, z + 0.045), 1, self.OAK)
        self.planks(furn, True, cz1 - 0.02, cx0 + 0.05, cx1 - 0.05, F, top - 0.075)
        for y in (F, top - 0.19):                                                              # a kick board, a rail under the top
            furn.box((cx1 - 0.03, y, cz0), (cx1 + 0.005, y + 0.11, cz1), 2, self.OAK)
        shelf = F + 0.485
        furn.box((cx0 + 0.05, F + 0.45, cz0 + 0.05), (cx1 - 0.1, shelf, cz1 - 0.05), 2, self.BOARD)
        self.pile(cx0 + 0.26, shelf, -3.25, 0.15, 0.2, 4)
        self.box_of(-9.45, shelf, -2.5, 0.2, 0.24, 0.24, 4.0)
        self.goods((("SM_WickedBasket_01a", -9.45, shelf, -0.75, 90.0), ("Books_Preset_04", -9.45, shelf, -1.4, 90.0, 0.6),
                    ("Candle_Dish", -9.4, top, -3.55, 0.0), ("Book_06", -9.55, top, -2.0, 90.0, 0.8), ("Inkpot_01", -9.42, top, -2.35, 20.0),
                    ("Paper_03", -9.3, top + 0.004, -2.75, 70.0)))
        self.solid("Counter", (cx0, F, cz0), (cx1, top, cz1), block=0.1)
        # behind it: shelves against the partition, sacking over kegs and jugs over boxes
        self.shelving(furn, False, -11.94, -11.5, -3.75, -1.1, (0.75, 1.3, 1.85), 2.35, F, (-3.72, -2.42, -1.13))
        x, l0, l1, l2, edge = -11.72, 0.785, 1.335, 1.885, -11.499
        for z, n in ((-3.42, 5), (-2.95, 3), (-1.95, 4)):
            self.pile(x, l2, z, 0.15, 0.2, n)
        self.goods((("SM_Sack_01", x, l2, -1.52, 30.0, 0.62), ("SM_Sack_01", x - 0.02, l2, -1.28, 200.0, 0.55), ("SM_Sack_01", x, l2, -2.6, 100.0, 0.6)))
        for z in (-3.5, -3.12, -2.74):
            self.barrel(furn, x, z, y=l1, radius=0.145, height=0.36)
        self.goods((("Jug_01", x, l1, -2.18, 0.0, 0.55), ("Jug_02", x, l1, -1.86, 50.0, 0.55), ("Jug_03", x, l1, -1.5, 0.0, 0.6), ("Jug_03", x + 0.05, l1, -1.28, 90.0, 0.5)))
        for z, hz in ((-3.42, 0.22), (-2.8, 0.26), (-1.62, 0.24)):
            self.box_of(x, l0, z, 0.16, hz, 0.25, rng.uniform(-3.0, 3.0), lid=z != -2.8)
        self.solid("Shelves", (-11.95, F, -3.8), (-11.48, 2.35, -1.05), block=0.1)
        for z, y, n in ((-3.3, l2, 4), (-1.9, l2, 3), (-3.1, l1, 5), (-1.9, l1, 2), (-3.4, l0, 4), (-1.6, l0, 5)):
            self.tag(edge, y - 0.002, z, False, n)
        # the slate of what every man owes, on the partition beside the shelves' end
        # against the north wall: two boards with little on them
        self.shelving(furn, True, 0.95, 1.33, -8.45, -6.6, (0.85, 1.5), 1.95, F, (-8.41, -6.64))
        self.box_of(-8.08, 0.885, 1.14, 0.24, 0.15, 0.24, 3.0)
        self.box_of(-7.0, 0.885, 1.14, 0.2, 0.15, 0.22, -4.0, lid=False)
        self.goods((("SM_WickedBasket_01a", -7.55, 0.885, 1.14, 5.0), ("Jug_02", -8.2, 1.535, 1.14, 20.0, 0.55), ("Jug_01", -7.88, 1.535, 1.13, 80.0, 0.5), ("SM_Rope_Bundle_01", -7.42, 1.535, 1.14, 0.0, 0.4)))
        self.pile(-6.95, 1.535, 1.14, 0.2, 0.14, 3)
        for x, y, n in ((-8.1, 0.883, 3), (-7.0, 0.883, 5), (-8.0, 1.533, 4), (-6.95, 1.533, 2)):
            self.tag(x, y, 0.948, True, n)
        self.solid("SideShelves", (-8.47, F, 0.93), (-6.58, 1.95, 1.35), block=0.1)
        # goods and tools along the south wall
        self.goods((("SM_Barrel_01", -6.72, F, -3.45, 0.0), ("SM_Barrel_01", -7.42, F, -3.5, 50.0)))
        for x, z, up, yaw, flat in ((-8.05, -3.55, 0.0, 10.0, False), (-8.47, -3.5, 0.0, -25.0, False), (-8.27, -3.55, 0.42, 80.0, True)):
            self.sack(furn, x, F + up, z, yaw, flat=flat)
        self.solid("ShopCask_0", (-7.02, F, -3.75), (-6.42, F + 0.79, -3.15), block=0.05)
        self.solid("ShopCask_1", (-7.72, F, -3.8), (-7.12, F + 0.79, -3.2), block=0.05)
        self.solid("ShopSacks", (-8.8, F, -3.9), (-7.78, F + 0.7, -3.28), block=0.05)
        wall = z0 + WALL_T
        for k, x in enumerate(self.peg_rail(-8.95, -6.65, 2.2, wall - 0.02, 1)):
            if k in (0, 3, 5):
                self.good("SM_ToolShovel_01a", x, 0.98, wall + 0.12, 0.0, 0.92)
            elif k in (1, 2, 4):                                                               # a pick, its head over the peg
                props.log((x, 2.36, wall + 0.09), (x + rng.uniform(-0.03, 0.03), 1.38, wall + 0.07), 0.018, WOOD, sides=6, rings=2, wobble=0.0)
                for sgn in (-1, 1):
                    iron.beam((x, 2.345, wall + 0.09), (x + sgn * 0.15, 2.33, wall + 0.09), 0.035, 0.04, IRON)
                    iron.beam((x + sgn * 0.14, 2.332, wall + 0.09), (x + sgn * 0.23, 2.285, wall + 0.09), 0.024, 0.026, IRON)
        # the floor: mud from the door to the counter, none behind it; the keeper's own path is only worn
        f, d = F + 0.005, (SHOP_DOOR[0] + SHOP_DOOR[1]) * 0.5
        self.mark(self.MUD, (x1 - WALL_T - 0.02, d), (-7.6, d - 0.05), 0.75, f)
        self.mark(self.MUD, (-8.95, -2.0), (-7.2, -1.5), 0.95, f + 0.001)
        self.mark(self.MUD, (-8.95, -2.9), (-7.7, -2.3), 0.7, f + 0.002)
        self.mark(self.MUD, (-6.4, -1.9), (-7.9, -2.7), 0.6, f + 0.003)
        self.mark(self.MUD, (-6.3, -0.7), (-8.2, 0.1), 0.6, f + 0.002)
        self.mark(self.MUD, (-7.0, 0.55), (-7.6, -0.9), 0.55, f + 0.001)
        self.mark(self.LANE, (-6.4, d), (-8.7, -1.45), 0.42, f + 0.004, (0.0, 0.8))
        self.mark(self.LANE, (-10.35, -3.3), (-10.35, 0.3), 0.4, f, (0.0, 1.4))
        self.mark(self.LANE, (-8.6, 0.42), (-11.6, 0.52), 0.36, f + 0.001, (0.0, 1.2))

    # -- the back room -----------------------------------------------------------------------------
    def back_room(self):
        with self.drawing(BACK_DRAWS):
            self.rng.seed(73)
            self.back_inside()
        x0, _, z0, z1 = STORE
        F = STORE_FLOOR
        self.at("storekeeperBed", -13.3, F, -3.42, 0.0)
        self.at("storekeeperNight", -13.75, F, -2.35, 180.0)
        self.at("chest", -12.58, F, -2.12, 0.0)
        self.at("lockedChest", -12.56, F, -0.72, 0.0)
        self.area("roomBack", x0 + 0.2, BACK_PART[0], F, 5.3, z0 + WALL_T, z1 - WALL_T)

    def back_inside(self):
        """J5: the stock, the Company's two chests, the ledger, and the storekeeper's bed between them."""
        rng, furn = self.rng, self.m("Furniture")
        x0, _, z0, z1 = STORE
        F, wall = STORE_FLOOR, z0 + WALL_T
        self.shelving(furn, True, wall + 0.02, wall + 0.5, -16.72, -14.75, (0.75, 1.35, 1.95), 2.45, F, (-16.68, -14.79))
        z, l0, l1, l2 = z0 + 0.52, 0.785, 1.385, 1.985
        for x, hx in ((-16.36, 0.24), (-15.75, 0.25), (-15.14, 0.24)):
            self.box_of(x, l0, z, hx, 0.18, 0.28, rng.uniform(-3.0, 3.0))
        for x, hx in ((-16.4, 0.22), (-15.2, 0.25)):
            self.box_of(x, F, z, hx, 0.18, 0.3, rng.uniform(-3.0, 3.0), lid=hx > 0.23)
        self.goods((("SM_Sack_02", -16.3, l1, z, 5.0, 0.8), ("SM_Sack_01", -15.72, l1, z, 0.0, 0.75), ("SM_Sack_01", -15.36, l1, z, 80.0, 0.7), ("SM_Sack_01", -15.04, l1, z, 190.0, 0.66),
                    ("Jug_03", -16.42, l2, z, 0.0, 0.6), ("Jug_01", -16.1, l2, z, 40.0, 0.5), ("SM_Sack_01", -15.1, l2, z, 60.0, 0.6)))
        self.pile(-15.62, l2, z, 0.2, 0.15, 4)
        self.solid("StockShelves", (-16.75, F, wall), (-14.72, 2.45, wall + 0.52), block=0.1)
        # the ledger desk by the north wall
        self.table_top("Desk", -14.37, 0.95, 0.74, 0.36, 0.78, y=F)
        y = F + 0.78
        self.candle(-13.92, y, 0.98, "StoreCandle")
        self.goods((("Book_06", -14.46, y, 0.86, 0.0, 1.0), ("Inkpot_01", -14.1, y, 0.78, 200.0), ("Books_Preset_04", -14.98, y, 1.08, 10.0, 0.6), ("Paper_03", -14.86, y + 0.004, 0.76, 15.0)))
        # grain sacks in the corner
        self.good("SM_Sack_01", -16.48, F, 0.5, 100.0)
        self.good("SM_Sack_01", -16.48, F, 1.03, 10.0)
        self.sack(furn, -16.47, F + 0.46, 0.8, 85.0, flat=True)
        self.solid("GrainSacks", (-16.75, F, 0.25), (-16.2, F + 0.7, 1.3), block=0.05)
        # over the bed: his pegs, a shelf with what is his
        self.goods((("PegRail", -13.0, 2.05, wall + 0.0, 0.0), ("Cloak_Hung", -13.3, 2.05, wall + 0.0, 0.0)))
        furn.box((-14.35, 1.62, wall - 0.02), (-13.7, 1.655, wall + 0.22), 0, self.BOARD)
        for x in (-14.25, -13.8):
            furn.beam((x, 1.42, wall + 0.0), (x, 1.62, wall + 0.17), 0.04, 0.045, self.OAK)
        self.goods((("Candle_03", -14.2, 1.655, wall + 0.1, 0.0), ("Book_05", -13.95, 1.655, wall + 0.11, 85.0)))
        self.rushes(-13.3, F, -2.8, 0.8, 0.22, 18)
        f = F + 0.005
        self.mark(self.MUD, (-12.2, 0.55), (-13.2, 0.1), 0.45, f)
        self.mark(self.LANE, (-12.0, 0.5), (-15.4, -1.1), 0.38, f + 0.003, (0.0, 1.5))
        self.mark(self.LANE, (-14.4, -0.1), (-13.8, -2.4), 0.34, f + 0.001, (0.0, 1.0))
        self.mark(self.MUD, (-15.4, -2.4), (-15.4, -3.3), 0.6, f + 0.001)

    # -- the furniture that is prefabs only ---------------------------------------------------------
    def furniture(self):
        """The seats, in pieces of their own, and the chests that are not the scene's."""
        put = self.set_piece
        put("EdricStool", -23.05, 0.12, ROOM_FLOOR, (("Seat_KitStool", 0.0, 0.0, 0.0, 0.0),))
        put("StoreStool", -14.4, 0.22, STORE_FLOOR, (("Seat_KitStool", 0.0, 0.0, 0.0, 0.0),))
        self.container("EdricBox", "Container_WorkerBox_A", "roomEdric", -24.75, -1.4, ROOM_FLOOR, 0.0, (("Item_Gold", 12), ("Item_ClayPipe", 1), ("Item_Beer", 1)), "Beginner", "Blacksmith")
        self.container("KeeperBox", "Container_WorkerBox_B", "roomBack", -15.66, 1.02, STORE_FLOOR, 180.0, (("Item_Gold", 14), ("Item_BoneComb", 1), ("Item_TallowCandle", 2)), "Beginner", "Storekeeper")
        self.container("TillBox", "Container_Strongbox", "roomShop", -10.65, -3.62, STORE_FLOOR, 0.0, (("Item_Gold", 35), ("Item_PewterGoblet", 1)), "Expert", "Storekeeper")


def slots():
    """The camp's slots, the interior's, then this script's own straw."""
    m = bpy.data.materials.get("Fs_Straw") or bpy.data.materials.new("Fs_Straw")
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Roughness"].default_value = 0.9
        bsdf.inputs["Base Color"].default_value = (0.42, 0.34, 0.16, 1.0)
    return materials() + SiteDressing.materials(bpy) + [m]


def main():
    out = os.path.dirname(_HERE)
    site = ForgeStoreSite()
    site.build()

    name = "ForgeStore"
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
    mats = slots()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    for piece, points, light, at in NIGHT_LIGHTS:   # not `name`: that is the files'
        site.pieces[piece][points].append({"name": light, "position": list(at), **({"out": [0.0, 0.0, 0.0]} if points == "lanterns" else {})})
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    parts = {"version": 1, "centre": list(CENTRE), "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "anchors": site.anchors, "containers": site.containers}
    # written out in full first, so nothing can fail between the FBX and its parts file: the two must never be a version apart
    text = json.dumps(parts, indent=1)
    export(objects, os.path.join(out, name + ".fbx"))
    with open(os.path.join(out, name + ".json"), "w") as f:
        f.write(text)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "range": {k: v for k, v in triangles.items() if k.startswith("Range_")}, "total": parts["total"], "split": site.split}


if __name__ == "__main__":
    result = main()
    print("forge store:", result)
