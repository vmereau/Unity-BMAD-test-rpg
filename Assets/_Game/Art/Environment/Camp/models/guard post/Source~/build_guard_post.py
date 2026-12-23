"""Area 1 dock guard post: the guardhouse (one closed room with bunks and a hearth), the open store on its end,
the stake fence with its gateway, banner pole and sentry shelter, the cage, the fire and mess corner and the privy,
built piece by piece.

Run in Blender (5.x):  blender -b -P build_guard_post.py
or from a session:      runpy.run_path(r"...\\build_guard_post.py", run_name="__main__")

Writes  ../GuardPost.fbx, ../GuardPost.json (colliders, walk surfaces, Not Walkable volumes, lights, kit goods, the
        restricted boxes and the anchors GuardPostBuilder and the tests read) and GuardPost.blend (the built objects
        only: this script is the source).

The mesh helpers, the materials and the FBX export are the warehouse's: this script loads
../../warehouse/Source~/build_warehouse.py as a library (Camp/CLAUDE.md -> One wood, by construction). In Unity the
cloth slot (Wh_Tarp) is remapped to sackcloth for this model.

Frame (the prefab's, which stands turned 45 degrees in the scene): z along the house toward its north-east end (the
hearth and the store), x toward the palisade bank behind it (-x is the yard), y up; origin on the floor's top at the
house's centre. The pad is flat, GROUND below the floor. Everything outside the house is placed by its WORLD
coordinates (`World`), as GUARD_POST_CONCEPTS.md -> Build brief gives them. Sizes the game depends on are the
constants of the first block.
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
Mesh, norm, cross, materials, export, to_blender, _normal = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender", "_normal"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, TARP = (_LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "TARP"))
MAX_BOARD = _LIB["MAX_BOARD"]
CLOTH = TARP                          # remapped to sackcloth in the model importer

# --- Build brief ----------------------------------------------------------------------------------
CENTRE = (-30.25, 48.75)             # world x, z of the origin (layout: guard-post). The bank's foot runs on world
                                     # x - z = -76 behind it (flattened further back on 2026-11-29): the back wall stands 0.2 m inside
YAW = 45.0                           # the root's turn in the scene
GROUND_WORLD_Y = 2.5                 # the pad
GROUND = 0.15                        # the pad lies this far below the floor's top
HX, HZ = 1.9, 3.25                   # half footprint: 3.8 x 6.5 m, long axis along z
WALL = 2.4                           # top of the wall plates above the floor
PITCH = math.radians(30.0)           # ridge along z at 3.5 above the floor (world y 6.15)
EAVE_OVERHANG, GABLE_OVERHANG = 0.35, 0.3
DOOR = (-2.25, -1.25, 2.1)           # front wall (-x): z from, z to, head
WINDOW = (0.6, 1.4, 1.2, 1.8)        # front wall: z from, z to, sill, head
HEARTH = (-1.0, 0.3, 2.1, 3.01)      # fire bench against the north-east end wall: min x, max x, min z, max z
CHIMNEY = (-0.72, -0.02, 2.31, 3.01) # through the front slope
CHIMNEY_TOP = 4.0
STORE_LEN = 2.8                      # the lean-to on the north-east gable, along z
STORE_X = (-0.5, HX)                 # its open front and its back (the house's back wall line): 2.4 m deep
STORE_HIGH, STORE_LOW = 2.35, 1.95   # underside of its boards at the back and at the open front (2.1 m above the ground)
# World (x, z): the yard
FENCE_Z = 54.5
FENCE_EAST = (-33.3, -24.5)          # from the gateway to the east bank
FENCE_WEST = (-38.2, -36.7)          # from the compound gate's open leaf to the sentry shelter
GATEWAY = (-34.9, -33.3, 2.35)       # posts' axes and the lintel's underside above the ground
BANNER_TOP = 6.0
SENTRY = (-36.7, -35.1, 53.6, 54.9)  # min x, max x, min z (back), max z (open, toward the road)
SENTRY_HIGH, SENTRY_LOW = 2.35, 2.15
SENTRY_SPOT = (-35.9, 55.2, 0.0)     # where the Dock Guard stands by day: x, z, yaw
CAGE = (-37.6, 49.0, 2.0, 2.0)       # centre x, z, side, height
FIRE = (-37.0, 51.9)
STUMPS = ((-38.2, 52.1), (-37.2, 53.0), (-35.85, 51.6))   # stump seats round the fire
BENCH_LOG = (-HX - 0.32, 0.95)       # a log bench against the front wall, under the window (prefab frame: x, z)
SAW_LOG = (-35.1, 46.3, 30.0)        # a log waiting by the chopping block: x, z, yaw
MESS = (-31.6, 52.8, -45.0)          # the trestle table, in the east yard between the house and the fence: x, z, yaw
                                     # (its long side along the house's front)
PRIVY = (-34.8, 43.8, -10.0)         # in the apex of the two banks
BLOCK = (-35.8, 47.4)                # chopping block
DRY_POST = (-35.9, 44.6)
FIREWOOD = ((-36.4, 45.7), (-37.2, 46.9))   # two stacks along the west bank's foot (it runs at 45 degrees)
# The restricted ground: the pad south of the fence, in strips that stay inside the two palisades
RESTRICTED_Z = (42.4, 54.4)
RESTRICTED_Y = (1.9, 7.0)

# --- Construction ---------------------------------------------------------------------------------
POST = 0.2
BOARD = 0.04
INNER = POST                         # footprint line to the boards' outer face
PLATE = 0.16
WALL_BOX = 0.24
TAN, COS, SIN = math.tan(PITCH), math.cos(PITCH), math.sin(PITCH)
FRONT_POSTS = (-3.15, -2.35, -1.15, 0.5, 1.5, 3.15)
BACK_POSTS = (-3.15, -1.6, 0.0, 1.6, 3.15)
GABLE_POSTS = (-1.8, 0.0, 1.8)
K = math.sqrt(0.5)


def roof_plane(x):
    """Top of the roof boards above local x."""
    return WALL + (HX - abs(x)) * TAN


def to_local(wx, wz):
    """A world point (x, z) in the prefab's frame."""
    dx, dz = wx - CENTRE[0], wz - CENTRE[1]
    return ((dx - dz) * K, (dx + dz) * K)


def to_world(lx, lz):
    return (CENTRE[0] + (lx + lz) * K, CENTRE[1] + (lz - lx) * K)


class Piece:
    """One movable piece of the post, modelled round its own origin: where it stands in the world (x, z), turned
    `yaw` (Unity's sense), with `base` the height of its y 0 in the prefab's frame (the ground for everything but
    the house, whose y 0 is its floor). Its points stay in its own frame; the parts file says where it goes, so it
    can be moved by hand in the scene. With `world` its code may go on speaking in world x, z (for pieces that
    stand square to the world: the fence, the gateway, the sentry shelter)."""

    def __init__(self, wx, wz, yaw=0.0, base=None, world=False):
        base = -GROUND if base is None else base
        self.sx, self.sz = (wx, wz) if world else (0.0, 0.0)
        self.ax, self.ay, self.az = (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0)
        self.turn_in_piece = 0.0
        lx, lz = to_local(wx, wz)
        self.position = [round(lx, 4), base, round(lz, 4)]   # in the prefab's frame
        self.turn = round(yaw - YAW, 3)

    def pt(self, x, y, z):
        return [x - self.sx, y, z - self.sz]

    def vec(self, x, y, z):
        return [self.ax[0] * x + self.az[0] * z, y, self.ax[2] * x + self.az[2] * z]

    def box(self, mesh, lo, hi, grain, mat, **kw):
        lo, hi = [min(lo[i], hi[i]) for i in range(3)], [max(lo[i], hi[i]) for i in range(3)]
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        mesh.framed(self.pt(*mid), self.ax, self.ay, self.az, [(hi[i] - lo[i]) * 0.5 for i in range(3)], grain, mat, **kw)

    def log(self, mesh, a, b, radius, mat, **kw):
        mesh.log(self.pt(*a), self.pt(*b), radius, mat, **kw)

    def euler(self):
        return (0.0, self.turn_in_piece, 0.0)

    def sub(self, x=0.0, z=0.0, turn=0.0):
        """A frame inside this piece: its origin at this piece's (x, z), turned `turn` (Unity's sense)."""
        return Sub(self.pt(x, 0.0, z), turn)


class Sub(Piece):
    def __init__(self, origin, turn):
        a = math.radians(turn)
        self.o = origin
        self.ax, self.ay, self.az = (math.cos(a), 0.0, -math.sin(a)), (0.0, 1.0, 0.0), (math.sin(a), 0.0, math.cos(a))
        self.turn_in_piece = turn

    def pt(self, x, y, z):
        return [self.o[0] + self.ax[0] * x + self.az[0] * z, y, self.o[2] + self.ax[2] * x + self.az[2] * z]


class _Meshes(dict):
    """A piece's meshes by part name, made on first use."""

    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


# How each part meets the NavMesh bake: Not Walkable (no island on a roof, a table, a fence), left out (cloth and thin
# iron), or baked as it is (the frame and the walls: a modifier there would cut the floor at every post; the floor).
NOT_WALKABLE = ("Roof", "Furniture", "Hearth", "Doors", "Rubble", "Store", "Fence", "Sentry", "Yard", "Mesh")
IGNORED = ("Iron", "Cloth", "Banner", "Marks", "Straw", "Hang")


def cone(mesh, c, top, radius, mat, sides=6, lean=(0.0, 0.0)):
    """An axe-cut point on an upright stake: a ring at `c` (prefab frame), the apex at height `top`."""
    base = len(mesh.verts)
    for s in range(sides):
        a = 2.0 * math.pi * s / sides
        mesh.verts.append(to_blender((c[0] + radius * math.cos(a), c[1], c[2] + radius * math.sin(a))))
    mesh.verts.append(to_blender((c[0] + lean[0], top, c[2] + lean[1])))
    centre = to_blender(c)
    for s in range(sides):
        tri = [base + s, base + (s + 1) % sides, base + sides]
        p = [mesh.verts[i] for i in tri]
        n = _normal(p[0], p[1], p[2])
        if sum(n[k] * (p[0][k] + p[1][k] - 2.0 * centre[k]) for k in range(3)) < 0:
            tri.reverse()
        mesh.faces.append(tri)
        mesh.uvs.append([(0.3 + 0.1 * s / sides, 0.35), (0.3 + 0.1 * (s + 1) / sides, 0.35), (0.35, 0.45)])
        mesh.mats.append(mat)
        mesh.smooth.append(False)


class GuardPost:
    def __init__(self, seed=59):
        self.rng = random.Random(seed)
        self.pieces = {}      # every piece of the post, each its own object(s) on its own pivot
        self._piece = None    # the piece being built: meshes, boxes, goods and lights go with it
        self.anchors = {}

    # the lists and meshes of the piece being built
    parts = property(lambda self: self._piece["meshes"])
    colliders = property(lambda self: self._piece["colliders"])
    not_walkable = property(lambda self: self._piece["notWalkable"])
    walk = property(lambda self: self._piece["walk"])
    lights = property(lambda self: self._piece["lights"])
    lanterns = property(lambda self: self._piece["lanterns"])
    goods = property(lambda self: self._piece["goods"])

    # -- parts file --------------------------------------------------------------------------------
    def collider(self, name, group, centre, size, euler=(0.0, 0.0, 0.0), into=None):
        (self.colliders if into is None else into).append({
            "name": name, "group": group, "centre": [round(c, 4) for c in centre],
            "size": [round(abs(c), 4) for c in size], "euler": [round(c, 3) for c in euler]})

    def piece(self, name, wx, wz, yaw=0.0, mesh="Mesh", base=None, world=False):
        """Starts a piece standing at world (wx, wz), turned `yaw`: returns its frame and its mesh `mesh` (None: the
        caller takes its meshes from `self.parts`). Everything recorded until `end_piece` belongs to it."""
        if self._piece is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._piece["name"]))
        w = Piece(wx, wz, yaw, base, world)
        self._piece = {"name": name, "position": w.position, "yaw": w.turn, "walk": [], "colliders": [], "notWalkable": [],
                       "lanterns": [], "lights": [], "goods": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._piece
        return w, (self.parts[mesh] if mesh else None)

    def end_piece(self):
        self._piece = None

    def light(self, name, p):
        self.lights.append({"name": name, "position": [round(c, 3) for c in p]})

    def box_collider(self, name, group, lo, hi):
        self.collider(name, group, [(lo[i] + hi[i]) * 0.5 for i in range(3)], [hi[i] - lo[i] for i in range(3)])

    def world_collider(self, w, name, group, lo, hi, solid=True, block=None):
        """A box of a piece's frame: a solid collider, and a Not Walkable volume grown by `block` (None: none)."""
        mid = [(lo[i] + hi[i]) * 0.5 for i in range(3)]
        size = [abs(hi[i] - lo[i]) for i in range(3)]
        if solid:
            self.collider(name, group, w.pt(*mid), size, w.euler())
        if block is not None:
            self.collider(name, "NotWalkable", w.pt(mid[0], max(mid[1], 0.6), mid[2]), (size[0] + block, max(size[1], 1.2), size[2] + block),
                          w.euler(), into=self.not_walkable)

    def anchor(self, name, *values):
        self.anchors[name] = [round(v, 3) for v in values]

    def put(self, kit, p, yaw=0.0, scale=1.0, solid=False, lay=0.0):
        """A kit prop the Sites tool stands at `p` (prefab frame); `yaw` is in the prefab's frame."""
        self.goods.append(
            {"kit": kit, "position": [round(c, 3) for c in p], "euler": [lay, yaw, 0.0], "scale": scale, "solid": solid})

    # -- walls -------------------------------------------------------------------------------------
    def wall(self, name, runs_x, line, out, a, b, posts, openings=(), gable=False):
        """One framed wall: squared posts with their outer face on `line`, a sill beam, a girt and a top plate
        between them, horizontal boards on the posts' inner face, cut round the openings
        (from, to, sill, head along the wall). `out` is +1 / -1: the side of `line` that is outside."""
        frame, walls, rng = self.parts["Frame"], self.parts["Walls"], self.rng
        grain = 0 if runs_x else 2
        centre = line - out * POST * 0.5
        for o in openings:   # an opening stands between two posts' faces: anything else would leave a post in a doorway
            if not (any(abs(o[0] - (q + POST * 0.5)) < 1e-6 for q in posts) and any(abs(o[1] - (q - POST * 0.5)) < 1e-6 for q in posts)) \
                    or any(o[0] < q < o[1] for q in posts):
                raise ValueError("%s: the opening %s does not stand between two posts" % (name, (o[0], o[1])))

        def p(along, across, y):
            return (along, y, across) if runs_x else (across, y, along)

        def box(mesh, a0, a1, c0, c1, y0, y1, g, mat, **kw):
            mesh.box(p(a0, c0, y0), p(a1, c1, y1), g, mat, **kw)

        for at in posts:
            box(frame, at - POST * 0.5, at + POST * 0.5, centre - POST * 0.5, centre + POST * 0.5, -0.05, WALL - PLATE, 1, FRAME)
        box(frame, a, b, centre - POST * 0.5, centre + POST * 0.5, WALL - PLATE, WALL, grain, FRAME)
        for pa, pb in zip(posts, posts[1:]):
            lo, hi = pa + POST * 0.5, pb - POST * 0.5
            cut = [o for o in openings if o[0] < hi - 0.01 and o[1] > lo + 0.01]
            if not any(o[2] < 0.01 for o in cut):       # no sill across a doorway
                box(frame, lo, hi, centre - 0.08, centre + 0.08, -0.04, 0.1, grain, FRAME)
            if not cut:
                box(frame, lo, hi, centre + out * 0.02, centre + out * 0.1, 0.95, 1.06, grain, FRAME)
            for o in cut:
                box(frame, lo - 0.02, hi + 0.02, centre - 0.08, centre + 0.08, o[3], o[3] + 0.12, grain, FRAME)
                if o[2] > 0.01:
                    box(frame, lo, hi, centre - 0.08, centre + 0.08, o[2] - 0.1, o[2], grain, FRAME)
        inner = line - out * INNER
        edges = sorted({0.0, WALL - 0.02} | {y for o in openings for y in (o[2], o[3]) if 0.0 < y < WALL - 0.02})
        for ya, yb in zip(edges, edges[1:]):
            spans, x = [], a + POST
            for o in sorted(openings):
                if o[2] < ya + 1e-3 and o[3] > yb - 1e-3:
                    spans.append((x, o[0]))
                    x = o[1]
            spans.append((x, b - POST))
            for r0, r1 in walls.rows(ya, yb):
                for s0, s1 in spans:
                    if s1 - s0 < 0.05:
                        continue
                    for q0, q1 in walls.pieces(s0, s1):
                        d = rng.uniform(0.0, 0.005)
                        box(walls, q0 + 0.002, q1 - 0.002, inner - out * (BOARD + d), inner - out * d, r0, r1 - 0.003, grain, WOOD)
        if gable:   # vertical boards up to the roof, standing a little proud of the wall boards
            for r0, r1 in walls.rows(a + 0.02, b - 0.02, 0.16):
                d = rng.uniform(0.0, 0.005)
                c0, c1 = inner - out * (BOARD + d) + out * 0.045, inner - out * d + out * 0.045

                def skew(c, lift=rng.uniform(-0.01, 0.0)):
                    return [c[0], roof_plane(c[0]) - 0.03 + lift, c[2]] if c[1] > WALL else c

                walls.box(p(r0 + 0.002, c0, WALL - 0.07), p(r1 - 0.002, c1, WALL + 1.0), 1, WOOD, skew=skew)
        # a single course of rubble under the sill, outside
        rubble, x = self.parts["Rubble"], a - 0.05
        while x < b + 0.05:
            n = min(rng.uniform(0.28, 0.5), b + 0.05 - x)
            if n < 0.12:
                break
            mid = x + n * 0.5
            if not any(o[2] < 0.01 and o[0] - 0.05 < mid < o[1] + 0.05 for o in openings):
                h = rng.uniform(0.17, 0.22)
                c = p(mid, centre + out * rng.uniform(0.0, 0.05), -GROUND - 0.08 + h * 0.5)
                rubble.stone(c, (n * 1.04, h, rng.uniform(0.26, 0.32)) if runs_x else (rng.uniform(0.26, 0.32), h, n * 1.04), yaw=0.0)
            x += n
        # colliders: solid runs between the openings, a header over each, a sill box under the window
        mid_c = line - out * WALL_BOX * 0.5
        x = a
        for o in sorted(openings):
            if o[0] - x > 0.02:
                self.box_collider(name, "Walls", p(x, mid_c - WALL_BOX * 0.5, -GROUND), p(o[0], mid_c + WALL_BOX * 0.5, WALL))
            self.box_collider(name + "_Header", "Walls", p(o[0], mid_c - WALL_BOX * 0.5, o[3]), p(o[1], mid_c + WALL_BOX * 0.5, WALL))
            if o[2] > 0.01:
                self.box_collider(name + "_Sill", "Walls", p(o[0], mid_c - WALL_BOX * 0.5, -GROUND), p(o[1], mid_c + WALL_BOX * 0.5, o[2]))
            x = o[1]
        if b - x > 0.02:
            self.box_collider(name, "Walls", p(x, mid_c - WALL_BOX * 0.5, -GROUND), p(b, mid_c + WALL_BOX * 0.5, WALL))
        if gable:   # narrow enough to stay under the roof
            self.box_collider(name + "_Gable", "Walls", p(a + 0.9, mid_c - WALL_BOX * 0.5, WALL), p(b - 0.9, mid_c + WALL_BOX * 0.5, WALL + 0.5))

    def shell(self):
        frame = self.parts["Frame"]
        self.wall("Wall_Front", False, -HX, -1, -HZ, HZ, FRONT_POSTS, [(DOOR[0], DOOR[1], 0.0, DOOR[2]), WINDOW])
        self.wall("Wall_Back", False, HX, 1, -HZ, HZ, BACK_POSTS)
        self.wall("Wall_SouthWest", True, -HZ, -1, -HX, HX, GABLE_POSTS, gable=True)
        self.wall("Wall_NorthEast", True, HZ, 1, -HX, HX, GABLE_POSTS, gable=True)
        for z in (-1.15, 1.5):   # tie beams across the room, on the front wall's posts
            frame.box((-HX + POST, WALL - PLATE, z - 0.08), (HX - POST, WALL - 0.01, z + 0.08), 0, FRAME)

    def floor(self):
        floor = self.parts["Floor"]
        for x0, x1 in floor.rows(-HX + INNER, HX - INNER, 0.16):
            for z0, z1 in floor.pieces(-HZ + INNER, HZ - INNER, 2.2, 3.8):
                d = self.rng.uniform(0.0, 0.004)
                floor.box((x0 + 0.002, -0.045, z0 + 0.002), (x1 - 0.002, -d, z1 - 0.002), 2, WOOD, skip=((1, 0),))
        self.walk.append({"name": "Floor_Walk", "centre": [0.0, -0.1, 0.0], "size": [HX * 2 - 0.1, 0.2, HZ * 2 - 0.1], "euler": [0.0, 0.0, 0.0]})
        lo, hi = (-HX - 0.6, DOOR[0] - 0.05), (-HX - 0.02, DOOR[1] + 0.05)   # a plank doorstep
        floor.box((lo[0], -GROUND - 0.02, lo[1]), (hi[0], -0.075, hi[1]), 2, FRAME)
        self.walk.append({"name": "Step_Door", "centre": [(lo[0] + hi[0]) * 0.5, -0.125, (lo[1] + hi[1]) * 0.5],
                          "size": [hi[0] - lo[0], 0.1, hi[1] - lo[1]], "euler": [0.0, 0.0, 0.0]})

    def roof(self):
        roof, frame, rng = self.parts["Roof"], self.parts["Frame"], self.rng
        length = (HZ + GABLE_OVERHANG) * 2.0
        slope = (HX + EAVE_OVERHANG) / COS
        peak = (0.0, roof_plane(0.0), 0.0)
        ridge = (0.0, 0.0, 1.0)
        for side in (-1, 1):
            down = (side * COS, -SIN, 0.0)
            normal = (side * SIN, COS, 0.0)
            for za, zb in roof.rows(-length * 0.5, length * 0.5, 0.17):   # boards seen from inside
                o = [peak[k] + down[k] * slope * 0.5 - normal[k] * 0.0125 + ridge[k] * (za + zb) * 0.5 for k in range(3)]
                roof.framed(o, down, normal, ridge, (slope * 0.5, 0.0125, (zb - za) * 0.5 - 0.002), 0, WOOD, skip=((1, 1),))
            n = 8
            for i in range(n):
                z = -HZ + POST * 0.5 + i * (2.0 * (HZ - POST * 0.5)) / (n - 1)
                o = [peak[k] + down[k] * (slope * 0.5 - 0.05) - normal[k] * 0.09 + ridge[k] * z for k in range(3)]
                frame.framed(o, down, normal, ridge, (slope * 0.5 - 0.05, 0.065, 0.045), 0, FRAME)
            for end in (-1, 1):   # barge boards
                o = [peak[k] + down[k] * (slope * 0.5 - 0.02) - normal[k] * 0.05 + ridge[k] * end * (length * 0.5 + 0.016) for k in range(3)]
                roof.framed(o, down, normal, ridge, (slope * 0.5 + 0.02, 0.09, 0.016), 0, FRAME)
            # shingles, course by course from the eave up
            exposure, shingle_len, thick = 0.31, 0.5, 0.022
            tilt = math.atan2(thick, exposure)
            ax = norm([down[k] * math.cos(tilt) + normal[k] * math.sin(tilt) for k in range(3)])
            ay = norm([normal[k] * math.cos(tilt) - down[k] * math.sin(tilt) for k in range(3)])
            courses = int((slope + 0.03) / exposure) + 1
            pale = [(rng.randrange(1, courses - 2), rng.uniform(-length * 0.5 + 0.5, length * 0.5 - 1.6), rng.randrange(1, 3), rng.uniform(0.5, 1.1))
                    for _ in range(2)]
            for c in range(courses):
                butt = slope + 0.03 - c * exposure
                if butt < 0.12:
                    break
                z = -length * 0.5 - 0.03 + rng.uniform(0.0, 0.1)
                while z < length * 0.5 + 0.03:
                    w = min(rng.uniform(0.15, MAX_BOARD), length * 0.5 + 0.03 - z)
                    if w < 0.05:
                        break
                    gap = rng.uniform(0.003, 0.009)
                    roll = rng.random()
                    px = side * (butt - shingle_len * 0.5) * COS   # butt is measured down the slope from the ridge
                    in_chimney = CHIMNEY[0] + 0.05 < px < CHIMNEY[1] - 0.05 and CHIMNEY[2] + 0.05 < z + w * 0.5 < CHIMNEY[3] - 0.05
                    if roll > 0.006 and not in_chimney:
                        rag = rng.uniform(-0.03, 0.035) + (rng.uniform(0.03, 0.07) if roll < 0.03 else 0.0)
                        ln = min(shingle_len, butt + rag - 0.02)
                        mid = butt + rag - ln * 0.5
                        lift = rng.uniform(0.0, 0.006)
                        o = [peak[k] + down[k] * mid + normal[k] * (0.004 + lift + (ln * 0.5) * math.sin(tilt)) + ay[k] * thick * 0.5
                             + ridge[k] * (z + w * 0.5) for k in range(3)]
                        mat = SHINGLE
                        if any(pc <= c < pc + ph and pz <= z < pz + pw for pc, pz, ph, pw in pale) or rng.random() < 0.012:
                            mat = PALE
                        skew = rng.uniform(-0.012, 0.012)
                        ends = [(skew if (i >> 2) & 1 else -skew) if i & 1 else 0.0 for i in range(8)]
                        roof.framed(o, ax, ay, ridge, (ln * 0.5, thick * 0.5, (w - gap) * 0.5), 0, mat, ends, skip=((1, 0), (0, 0)))
                    z += w
            self.collider("Roof_%s" % ("Front" if side < 0 else "Back"), "Roof",
                          (side * HX * 0.5, WALL + HX * TAN * 0.5, 0.0), (HX / COS + 0.7, 0.2, HZ * 2.0 + 0.6),
                          (0.0, 0.0, -side * math.degrees(PITCH)))
        top = peak[1]
        frame.box((-0.06, top - 0.28, -HZ - GABLE_OVERHANG + 0.05), (0.06, top - 0.1, HZ + GABLE_OVERHANG - 0.05), 2, FRAME)
        for side in (-1, 1):
            down = (side * COS, -SIN, 0.0)
            normal = (side * SIN, COS, 0.0)
            for za, zb in roof.pieces(-length * 0.5 - 0.04, length * 0.5 + 0.04, 2.6, 3.8):
                o = [peak[k] + down[k] * 0.085 + normal[k] * (0.062 + (0.012 if side > 0 else 0.0)) + ridge[k] * (za + zb) * 0.5 for k in range(3)]
                roof.framed(o, ridge, normal, down, ((zb - za) * 0.5 - 0.004, 0.012, 0.1), 0, FRAME)
        self.anchor("ridge", top + 0.1)

    # -- door and window ---------------------------------------------------------------------------
    def leaf(self, mesh, hinge, along, out, width, height, planks=5, name=None, iron=None):
        """A ledged plank door: `along` runs from the hinge to the free edge, `out` is its face."""
        iron, rng = iron or self.parts["Iron"], self.rng
        up = (0.0, 1.0, 0.0)
        x = 0.01
        for _ in range(planks):
            w = (width - 0.02) / planks
            o = [hinge[k] + along[k] * (x + w * 0.5) + up[k] * (height * 0.5 + rng.uniform(-0.008, 0.008)) + out[k] * 0.018 for k in range(3)]
            mesh.framed(o, up, along, out, (height * 0.5, w * 0.5 - 0.002, 0.018), 0, WOOD)
            x += w
        for y in (0.3, height - 0.3):
            o = [hinge[k] + along[k] * width * 0.5 + up[k] * y + out[k] * 0.052 for k in range(3)]
            mesh.framed(o, along, up, out, (width * 0.5 - 0.03, 0.06, 0.016), 0, FRAME)
            o = [hinge[k] + along[k] * min(0.3, width * 0.4) + up[k] * y + out[k] * 0.072 for k in range(3)]
            iron.framed(o, along, up, out, (min(0.3, width * 0.4), 0.024, 0.004), 0, IRON, mode="iron")
        a = [hinge[k] + along[k] * 0.06 + up[k] * 0.37 + out[k] * 0.052 for k in range(3)]
        b = [hinge[k] + along[k] * (width - 0.06) + up[k] * (height - 0.37) + out[k] * 0.052 for k in range(3)]
        mesh.beam(a, b, 0.1, 0.03, FRAME, up=out)
        if name:
            c = [hinge[k] + along[k] * width * 0.5 + up[k] * height * 0.5 + out[k] * 0.02 for k in range(3)]
            self.collider(name, "Doors", c, (0.08, height, width - 0.06), (0.0, math.degrees(math.atan2(along[0], along[2])), 0.0))

    def doors(self):
        doors, iron = self.parts["Doors"], self.parts["Iron"]
        # the door: hung on the north jamb, standing open against the front wall
        a = math.radians(12.0)
        along = (-math.sin(a), 0.0, math.cos(a))
        self.leaf(doors, (-HX - 0.03, 0.02, DOOR[1] + 0.06), along, (-math.cos(a), 0.0, -math.sin(a)), DOOR[1] - DOOR[0], DOOR[2] - 0.06, name="Leaf_Door")
        # the window's shutter: hinged at the head, propped open like an awning
        z0, z1, sill, head = WINDOW
        tilt = math.radians(38.0)
        s = (-math.sin(tilt), -math.cos(tilt), 0.0)
        n = (-math.cos(tilt), math.sin(tilt), 0.0)
        hinge = (-HX - 0.03, head + 0.04, 0.0)
        length = head - sill + 0.06
        for za, zb in doors.rows(z0 - 0.03, z1 + 0.03, 0.16):
            o = [hinge[k] + s[k] * length * 0.5 + n[k] * 0.016 for k in range(3)]
            o[2] = (za + zb) * 0.5
            doors.framed(o, s, n, (0.0, 0.0, 1.0), (length * 0.5 + self.rng.uniform(-0.01, 0.01), 0.016, (zb - za) * 0.5 - 0.002), 0, WOOD)
        for t in (0.2, 0.82):
            o = [hinge[k] + s[k] * length * t - n[k] * 0.016 for k in range(3)]
            o[2] = (z0 + z1) * 0.5
            doors.framed(o, (0.0, 0.0, 1.0), n, s, ((z1 - z0) * 0.5, 0.016, 0.04), 0, FRAME)
        for z in (z0 + 0.15, z1 - 0.15):
            o = [hinge[k] + s[k] * 0.18 + n[k] * 0.036 for k in range(3)]
            o[2] = z
            iron.framed(o, s, n, (0.0, 0.0, 1.0), (0.18, 0.004, 0.02), 0, IRON, mode="iron")
        tip = [hinge[k] + s[k] * (length - 0.05) - n[k] * 0.03 for k in range(3)]
        doors.log((-HX - 0.02, sill + 0.02, z1 - 0.08), (tip[0], tip[1], z1 - 0.08), 0.018, FRAME, sides=6, rings=2, wobble=0.0)
        self.anchor("door", DOOR[0], DOOR[1], DOOR[2], -HX + POST * 0.5)
        self.anchor("window", *WINDOW)

    # -- hearth ------------------------------------------------------------------------------------
    def masonry(self, lo, hi):
        """Rough rubble laid in courses filling a box: a plain core, faced with separate stones."""
        mesh, rng = self.parts["Hearth"], self.rng
        mesh.box([lo[i] + 0.05 for i in range(3)], [hi[i] - 0.05 for i in range(3)], 0, RUBBLE, mode="stone")
        along_x = (hi[0] - lo[0]) >= (hi[2] - lo[2])
        la, lb = (lo[0], hi[0]) if along_x else (lo[2], hi[2])
        ca, cb = (lo[2], hi[2]) if along_x else (lo[0], hi[0])
        y = lo[1]
        while hi[1] - y > 0.03:
            h = rng.uniform(0.15, 0.22)
            if hi[1] - y - h < 0.1:
                h = hi[1] - y
            rows = [(ca, cb)] if cb - ca < 0.5 else [(ca, ca + (cb - ca) * rng.uniform(0.42, 0.58)), None]
            if rows[-1] is None:
                rows[-1] = (rows[0][1], cb)
            for r0, r1 in rows:
                x = la
                while lb - x > 0.02:
                    n = rng.uniform(0.24, 0.44)
                    if lb - x - n < 0.14:
                        n = lb - x
                    c_along, c_across = x + n * 0.5, (r0 + r1) * 0.5
                    size = (n * 1.03, h * 1.03, (r1 - r0) * 1.03)
                    centre = (c_along, y + h * 0.5, c_across) if along_x else (c_across, y + h * 0.5, c_along)
                    mesh.stone(centre, size, yaw=0.0 if along_x else math.pi * 0.5)
                    x += n
            y += h

    def hearth(self):
        mesh, frame, iron = self.parts["Hearth"], self.parts["Frame"], self.parts["Iron"]
        x0, x1, z0, z1 = HEARTH
        bench = 0.36
        self.masonry((x0, -0.02, z0), (x1, bench, z1))                      # the raised fire bench
        for a, b in ((x0, x0 + 0.3), (x1 - 0.3, x1)):                         # cheeks carrying the hood
            self.masonry((a, bench, z0 + 0.22), (b, 1.36, z1))
        self.masonry((x0 + 0.3, bench, z1 - 0.16), (x1 - 0.3, 1.36, z1))     # fire back
        frame.box((x0 - 0.06, 1.36, z0 + 0.14), (x1 + 0.06, 1.52, z0 + 0.34), 0, FRAME)   # the timber mantel
        c0, c1, cz0, cz1 = CHIMNEY
        lo_y, hi_y = 1.52, 2.25
        corners, local = [], []
        for i in range(8):
            top = (i >> 1) & 1
            x = (c1 if i & 1 else c0) if top else (x1 if i & 1 else x0)
            z = (cz1 if (i >> 2) & 1 else cz0) if top else (z1 if (i >> 2) & 1 else z0 + 0.2)
            y = hi_y if top else lo_y
            corners.append([x, y, z])
            local.append([x - (x0 + x1) * 0.5, y - (lo_y + hi_y) * 0.5, z - (z0 + z1) * 0.5])
        mesh.hexa(corners, local, 0, RUBBLE, mode="stone")
        self.masonry((c0, hi_y, cz0), (c1, CHIMNEY_TOP, cz1))
        hx, hz = (x0 + x1) * 0.5, (z0 + z1) * 0.5 - 0.05
        iron.box((x0 + 0.2, 1.24, hz), (x1 - 0.2, 1.265, hz + 0.025), 0, IRON, mode="iron")   # pot bar and hook
        iron.box((hx - 0.008, 0.92, hz + 0.005), (hx + 0.008, 1.24, hz + 0.02), 1, IRON, mode="iron")
        self.box_collider("Hearth", "Furniture", (x0, -GROUND, z0), (x1, 1.52, z1))
        self.box_collider("Chimney", "Furniture", (c0, 1.52, cz0), (c1, CHIMNEY_TOP, cz1))
        self.put("SM_MetalKitPot_02a", (hx, 0.62, hz + 0.01), 0.0, 0.95)
        self.lights.append({"name": "HearthFire", "position": [round(hx, 3), 0.72, round(z0 + 0.3, 3)]})
        self.anchor("chimneyTop", (c0 + c1) * 0.5, CHIMNEY_TOP, (cz0 + cz1) * 0.5)

    # -- furniture ---------------------------------------------------------------------------------
    def bunk(self, name, z0):
        """A double bunk along the back wall: 1.9 m long from `z0`, 0.8 m wide."""
        f, cloth, rng = self.parts["Furniture"], self.parts["Cloth"], self.rng
        x1 = HX - INNER - BOARD - 0.02
        x0, z1 = x1 - 0.8, z0 + 1.9
        for x in (x0 + 0.04, x1 - 0.04):
            for z in (z0 + 0.04, z1 - 0.04):
                f.box((x - 0.04, 0.0, z - 0.04), (x + 0.04, 1.72 + rng.uniform(-0.02, 0.02), z + 0.04), 1, FRAME)
        for y in (0.36, 1.3):
            for x in (x0 + 0.02, x1 - 0.02):
                f.box((x - 0.02, y - 0.11, z0 + 0.08), (x + 0.02, y + 0.03, z1 - 0.08), 2, FRAME)
            for z in (z0 + 0.02, z1 - 0.02):
                f.box((x0 + 0.08, y - 0.11, z - 0.02), (x1 - 0.08, y + 0.03, z + 0.02), 0, FRAME)
            for xa, xb in f.rows(x0 + 0.04, x1 - 0.04, 0.17):
                f.box((xa + 0.003, y - 0.03, z0 + 0.04), (xb - 0.003, y, z1 - 0.04), 2, WOOD)
            # a straw mattress in sackcloth, a little slack, and a folded blanket at the foot
            cloth.box((x0 + 0.07, y, z0 + 0.08), (x1 - 0.07, y + 0.09 + rng.uniform(0.0, 0.02), z1 - 0.1), 2, CLOTH, mode="stone")
            cloth.box((x0 + 0.12, y + 0.1, z0 + 0.14), (x1 - 0.14, y + 0.15, z0 + 0.5), 2, CLOTH, mode="stone")
        f.box((x0 - 0.02, 0.5, z1 - 0.3), (x0 + 0.02, 1.2, z1 - 0.24), 1, FRAME)   # a rung up to the top bed
        f.box((x0 - 0.03, 0.82, z1 - 0.5), (x0 + 0.01, 0.87, z1 - 0.06), 2, FRAME)
        self.box_collider(name, "Furniture", (x0, -GROUND, z0), (x1, 1.72, z1))

    def furniture(self):
        f, frame, cloth, rng = self.parts["Furniture"], self.parts["Frame"], self.parts["Cloth"], self.rng
        self.bunk("Bunk_A", -1.85)
        self.bunk("Bunk_B", 0.1)
        # a plank table and two stump stools
        cx, cz, hw, hd, top = -0.6, 0.9, 0.35, 0.6, 0.76
        for x0, x1 in f.rows(cx - hw, cx + hw, 0.17):
            f.box((x0 + 0.002, top - 0.05, cz - hd), (x1 - 0.002, top, cz + hd), 2, WOOD)
        for sz in (-1, 1):
            for sx in (-1, 1):
                f.box((cx + sx * (hw - 0.09) - 0.04, 0.0, cz + sz * (hd - 0.12) - 0.04), (cx + sx * (hw - 0.09) + 0.04, top - 0.05, cz + sz * (hd - 0.12) + 0.04), 1, FRAME)
            f.box((cx - hw + 0.06, top - 0.13, cz + sz * (hd - 0.12) - 0.03), (cx + hw - 0.06, top - 0.05, cz + sz * (hd - 0.12) + 0.03), 0, FRAME)
        self.box_collider("Table", "Furniture", (cx - hw, -GROUND, cz - hd), (cx + hw, top, cz + hd))
        self.anchor("table", cx, top, cz)
        for i, (x, z) in enumerate(((0.2, 0.75), (-0.6, -0.05))):
            f.log((x, 0.0, z), (x, 0.44, z), 0.17, FRAME, sides=9, rings=2, wobble=0.0)
            self.box_collider("Stool_%d" % i, "Furniture", (x - 0.15, -GROUND, z - 0.15), (x + 0.15, 0.44, z + 0.15))
        # a peg rail between the door and the window, with two cloaks
        wx = -HX + INNER + BOARD
        frame.box((wx, 1.62, -0.95), (wx + 0.03, 1.7, 0.3), 2, FRAME)
        for i, z in enumerate((-0.8, -0.45, -0.1, 0.2)):
            frame.box((wx + 0.03, 1.64, z - 0.012), (wx + 0.11, 1.665, z + 0.012), 0, FRAME)
            if i in (0, 2):
                w = 0.2 + rng.uniform(0.0, 0.04)
                grid = [[(wx + 0.07 + 0.05 * math.sin(r * 1.7 + c), 1.66 - r * 0.27, z - w + c * w) for c in range(3)] for r in range(5)]
                cloth.sheet(grid, CLOTH)
        self.put("SM_Mug", (cx - 0.12, top, cz - 0.15), 0.0)
        self.put("SM_Mug", (cx + 0.14, top, cz - 0.3), 110.0)
        self.put("SM_Sack_02", (-HX + INNER + BOARD + 0.35, 0.0, 2.75), 40.0)
        self.put("SM_Sack_01", (-HX + INNER + BOARD + 0.4, 0.0, 2.25), 130.0)

    # -- lean-to roofs -----------------------------------------------------------------------------
    def lean_roof(self, w, mesh, name, x0, x1, z_high, z_low, y_high, y_low, rafter_step=0.75, poles=True):
        """Rough boards on pole rafters in frame `w`, falling from z_high to z_low; y values are the boards'
        underside above the ground."""
        frame, rng = mesh, self.rng
        d = norm((0.0, y_low - y_high, z_low - z_high))
        n = norm(cross(d, (1.0, 0.0, 0.0)))
        if n[1] < 0:
            n = [-c for c in n]
        over_low, over_high = 0.25, 0.1
        run = math.sqrt((y_low - y_high) ** 2 + (z_low - z_high) ** 2)
        length = run + over_low + over_high
        start = (0.0, y_high - d[1] * over_high, z_high - d[2] * over_high)
        count = max(1, int((x1 - x0 - 0.3) / rafter_step) + 1)
        for i in range(count + 1):
            x = x0 + 0.12 + i * (x1 - x0 - 0.24) / count
            a = (x, start[1] - n[1] * 0.05, start[2] - n[2] * 0.05)
            b = (x, a[1] + d[1] * length, a[2] + d[2] * length)
            w.log(frame, a, b, 0.045, FRAME, sides=6, rings=3, wobble=0.008)
        k = 0
        wd, wn = w.vec(*d), w.vec(*n)
        for xa, xb in mesh.rows(x0 - 0.15, x1 + 0.15, 0.16):
            lift = 0.022 if k % 2 else 0.0
            rag_low, rag_high = rng.uniform(-0.1, 0.05), rng.uniform(-0.03, 0.03)
            ln = length + rag_low + rag_high
            mid = -rag_high + ln * 0.5
            o = w.pt((xa + xb) * 0.5, start[1] + d[1] * mid + n[1] * (0.012 + lift), start[2] + d[2] * mid + n[2] * (0.012 + lift))
            half = (xb - xa) * 0.5 + (0.012 if k % 2 else -0.004)
            mesh.framed(o, wd, wn, w.ax, (ln * 0.5, 0.012, half), 0, WOOD)
            k += 1
        if poles:
            for t in (0.3, 0.75):   # bark poles holding the boards down
                c = (start[1] + d[1] * length * t + n[1] * 0.09, start[2] + d[2] * length * t + n[2] * 0.09)
                w.log(mesh, (x0 - 0.25, c[0], c[1]), (x1 + 0.25, c[0], c[1]), 0.05, FRAME, sides=7, rings=4, wobble=0.012)
        pitch = math.degrees(math.atan2(y_high - y_low, abs(z_high - z_low))) * (1.0 if z_low > z_high else -1.0)
        self.collider(name, "Roof", w.pt(0.5 * (x0 + x1), (y_high + y_low) * 0.5 + 0.05, (z_high + z_low) * 0.5),
                      (x1 - x0 + 0.3, 0.14, length), (pitch, w.euler()[1], 0.0))

    def plank_wall(self, w, mesh, runs_x, a, b, line, top, thick=0.03, foot=-0.05, ragged=0.04):
        """Vertical boards of frame `w` from `a` to `b` on `line`; `top` is a height or a function of the place along."""
        for r0, r1 in mesh.rows(a, b, 0.15):
            t = top((r0 + r1) * 0.5) if callable(top) else top
            t -= self.rng.uniform(0.0, ragged)
            lo, hi = ((r0 + 0.003, foot, line - thick * 0.5), (r1 - 0.003, t, line + thick * 0.5)) if runs_x else \
                     ((line - thick * 0.5, foot, r0 + 0.003), (line + thick * 0.5, t, r1 - 0.003))
            w.box(mesh, lo, hi, 1, WOOD)

    def barrel(self, w, mesh, name, x, z, radius=0.29, height=0.82, solid="Yard"):
        """A stave barrel standing on the ground of frame `w`: three rings of staves and two iron hoops. Modelled:
        the kit's barrels are 3,000 triangles each."""
        for y0, y1, r in ((0.0, height * 0.3, radius * 0.93), (height * 0.3, height * 0.7, radius), (height * 0.7, height, radius * 0.93)):
            w.log(mesh, (x, y0, z), (x, y1, z), r, FRAME, sides=12, rings=2, wobble=0.0)
        for y in (height * 0.22, height * 0.78):
            mesh.ring(w.pt(x, y, z), radius * 0.97, 0.014, IRON, segs=12, sides=4)
        self.world_collider(w, name, solid, (x - radius, 0.0, z - radius), (x + radius, height, z + radius))

    def firewood(self, w, y, name, length=1.3, rows=5):
        """Split firewood stacked across frame `w`'s x axis, between two stakes."""
        rng = self.rng
        x = -length * 0.5
        top = 0.0
        while x < length * 0.5 - 0.05:
            r = rng.uniform(0.055, 0.08)
            h = 0.0
            for _ in range(rows + rng.randrange(-1, 2)):
                rr = r * rng.uniform(0.85, 1.1)
                dz = rng.uniform(-0.04, 0.04)
                w.log(y, (x + rr, h + rr, -0.22 + dz), (x + rr + rng.uniform(-0.01, 0.01), h + rr, 0.22 + dz), rr, FRAME, sides=5, rings=2, wobble=0.0)
                h += rr * 1.75
            top = max(top, h)
            x += r * 2.0
        for sx in (-1, 1):
            w.log(y, (sx * (length * 0.5 + 0.04), -0.3, 0.0), (sx * (length * 0.5 + 0.05), top + 0.12, 0.0), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
        self.world_collider(w, name, "Yard", (-length * 0.5, 0.0, -0.24), (length * 0.5, top, 0.24), block=0.15)

    # -- the store on the north-east gable ---------------------------------------------------------
    def store(self):
        rng = self.rng
        # its own frame: x along the gable from the open front (0) to the back (HX), z out from the gable
        x0, x1 = STORE_X
        gable = to_world(0.0, HZ)
        w, s = self.piece("Store", gable[0], gable[1], YAW, mesh="Store")   # origin on the gable's line at the house's x 0; axes as the house's
        z1 = STORE_LEN
        high, low = STORE_HIGH + GROUND, STORE_LOW + GROUND     # above the ground
        tan = (high - low) / (x1 - x0)
        for i, (x, z, top) in enumerate(((x0 + 0.07, 0.12, low), (x0 + 0.07, z1 - 0.07, low), (x1 - 0.07, z1 - 0.07, high))):
            w.log(s, (x, -0.3, z), (x, top - 0.02, z), 0.075, FRAME, sides=8, rings=4, wobble=0.008)
            self.world_collider(w, "StorePost_%d" % i, "Store", (x - 0.075, 0.0, z - 0.075), (x + 0.075, top, z + 0.075))
        for x, top in ((x0 + 0.07, low), (x1 - 0.07, high)):    # plates along the store, front and back
            w.log(s, (x, top + 0.03, -0.05), (x, top + 0.03, z1 + 0.15), 0.06, FRAME, sides=7, rings=4)
        # back wall and end wall: vertical boards on two rails
        for y in (0.5, 1.5):
            w.box(s, (x1 - 0.12, y, 0.05), (x1 - 0.06, y + 0.08, z1 - 0.1), 2, FRAME)
            w.box(s, (x0 + 0.5, y, z1 - 0.12), (x1 - 0.1, y + 0.08, z1 - 0.06), 0, FRAME)
        self.plank_wall(w, s, False, 0.02, z1, x1 - 0.03, high - 0.02)
        self.plank_wall(w, s, True, x0 + 0.45, x1, z1 - 0.03, lambda x: low + (x - x0) * tan - 0.04)
        self.world_collider(w, "Store_Back", "Store", (x1 - 0.14, 0.0, 0.0), (x1 + 0.02, high, z1))
        self.world_collider(w, "Store_End", "Store", (x0 + 0.45, 0.0, z1 - 0.14), (x1, low, z1 + 0.02))
        # the roof falls toward the open front: the lean_roof's slope runs along its z, so it gets a turned frame
        r = w.sub(turn=-90.0)   # x along the store (away from the gable), z toward the yard
        self.lean_roof(r, s, "Roof_Store", 0.0, z1, -(x1 + 0.1), -(x0 - 0.1), high + 0.1 * tan, low - 0.1 * tan, poles=True)
        # the spear rack on the gable: a rail on two pegs, three spears
        gx = 0.35
        w.box(s, (gx, 1.25, 0.03), (gx + 1.1, 1.32, 0.09), 0, FRAME)
        for i in range(3):
            fx = gx + 0.2 + i * 0.32
            w.log(s, (fx, 0.0, 0.38 + i * 0.03), (fx + 0.02, 2.0 + i * 0.04, 0.1), 0.016, WOOD, sides=5, rings=2, wobble=0.0)
            tip_a, tip_b = w.pt(fx + 0.02, 2.0 + i * 0.04, 0.1), w.pt(fx + 0.022, 2.2 + i * 0.04, 0.072)
            s.beam(tip_a, tip_b, 0.035, 0.008, IRON, extend=0.0)
        # seized goods, on the pad
        g = -GROUND

        def at(x, y, z):
            return w.pt(x, y, z)

        # the kit crate is 0.85 m at scale 1
        self.put("SM_Crate_B_01", at(1.4, 0.0, 0.75), 6.0, 0.7, solid=True)
        self.put("SM_Crate_B_01", at(1.42, 0.0, 1.42), -12.0, 0.65, solid=True)
        self.put("SM_Crate_B_01", at(1.4, 0.49, 0.8), 20.0, 0.55)
        self.barrel(w, s, "Store_Cask", 1.4, 2.25, solid="Store")
        self.put("SM_Sack_02", at(0.62, 0.02, 2.2), 95.0)
        self.put("SM_Sack_01", at(0.7, 0.0, 1.6), 30.0)
        self.put("SM_Sack_02", at(0.8, 0.02, 1.05), 150.0)
        self.end_piece()
        self.anchor("store", x0, x1, HZ, HZ + z1, STORE_LOW)
        _ = (g, rng)

    # -- the fence, the gateway and the banner -----------------------------------------------------
    def stakes(self, name, x0, x1):
        """Sharpened stakes roped to two pole rails between heavier posts, along world x on the fence's line."""
        rng = self.rng
        w, fence = self.piece(name, x0, FENCE_Z, 0.0, mesh="Fence", world=True)
        z = FENCE_Z
        x = x0 + 0.06
        while x < x1 - 0.04:
            r = rng.uniform(0.04, 0.056)
            h = rng.uniform(1.18, 1.4)
            dz = rng.uniform(-0.012, 0.012)
            tip = h - rng.uniform(0.15, 0.22)
            w.log(fence, (x, -0.25, z + dz), (x + rng.uniform(-0.015, 0.015), tip, z + dz + rng.uniform(-0.01, 0.01)), r, FRAME, sides=6, rings=3, wobble=0.004)
            cone(fence, w.pt(x, tip - 0.004, z + dz), h, r * 0.98, FRAME, lean=(rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02)))
            x += r * 2.0 + rng.uniform(0.004, 0.03)
        for y in (0.36, 0.98):   # rails on the yard side, a rope band round rail and stakes on the road side
            w.log(fence, (x0 - 0.05, y, z - 0.085), (x1 + 0.05, y + rng.uniform(-0.03, 0.03), z - 0.085), 0.034, FRAME, sides=6, rings=5, wobble=0.008)
            for k in range(2):
                w.box(fence, (x0 + 0.02, y - 0.03 + k * 0.035, z + 0.05), (x1 - 0.02, y - 0.005 + k * 0.035, z + 0.066), 0, ROPE)
        count = max(1, int(round((x1 - x0) / 2.2)))
        for i in range(count + 1):
            px = x0 + (x1 - x0) * i / count
            w.log(fence, (px, -0.4, z - 0.16), (px, 1.5 + rng.uniform(-0.05, 0.05), z - 0.16), 0.075, FRAME, sides=8, rings=3, wobble=0.006)
        self.world_collider(w, name, "Fence", (x0, 0.0, z - 0.24), (x1, 1.5, z + 0.08), block=0.3)
        self.end_piece()

    def gateway(self):
        rng = self.rng
        xa, xb, clear = GATEWAY
        w, fence = self.piece("Gateway", xa, FENCE_Z, 0.0, mesh="Fence", world=True)
        iron = self.parts["Iron"]
        z = FENCE_Z
        P = 0.2
        for i, x in enumerate((xa, xb)):
            w.box(fence, (x - P * 0.5, -0.4, z - P * 0.5), (x + P * 0.5, clear + 0.32, z + P * 0.5), 1, FRAME)
            self.world_collider(w, "GatePost_%d" % i, "Fence", (x - P * 0.5, 0.0, z - P * 0.5), (x + P * 0.5, clear + 0.3, z + P * 0.5), block=0.1)
        w.box(fence, (xa - 0.3, clear, z - 0.09), (xb + 0.3, clear + 0.18, z + 0.09), 0, FRAME)
        for x, s in ((xa + P * 0.5, 1.0), (xb - P * 0.5, -1.0)):   # knee braces
            fence.beam(w.pt(x, clear - 0.4, z), w.pt(x + s * 0.4, clear, z), 0.08, 0.08, FRAME, up=w.az, extend=0.02)
        self.world_collider(w, "GateLintel", "Fence", (xa, clear, z - 0.09), (xb, clear + 0.18, z + 0.09))
        # the banner pole, lashed to the east post on the yard side
        px, pz = xb + 0.02, z - 0.19
        w.log(fence, (px, -0.5, pz), (px + 0.03, BANNER_TOP, pz), 0.07, FRAME, sides=8, rings=8, wobble=0.012)
        for y in (0.7, 1.9, 2.5):
            for k in range(3):
                w.box(fence, (px - 0.09, y + k * 0.03, z - 0.27), (xb + 0.11, y + 0.022 + k * 0.03, z + 0.11), 0, ROPE)
        arm_y = BANNER_TOP - 0.2
        # the arm runs east along the fence, so the cloth faces the road
        w.log(fence, (px - 0.1, arm_y, pz), (px + 1.18, arm_y + 0.03, pz), 0.03, FRAME, sides=6, rings=3, wobble=0.004)
        grid = []
        for r in range(7):
            y = arm_y - 0.03 - r * 0.31
            grid.append([w.pt(px + 0.2 + c * 0.3, y - (0.05 * rng.random() if r == 6 else 0.0), pz + 0.03 * math.sin(r * 0.9 + c * 0.8) * (r / 6.0)) for c in range(4)])
        self.parts["Banner"].sheet(grid, CLOTH)
        # lantern on an iron bracket, on the east post's road face
        by = 2.12
        w.box(iron, (xb - 0.012, by - 0.012, z + P * 0.5), (xb + 0.012, by + 0.012, z + P * 0.5 + 0.42), 2, IRON, mode="iron")
        iron.beam(w.pt(xb, by - 0.24, z + P * 0.5), w.pt(xb, by - 0.01, z + P * 0.5 + 0.27), 0.018, 0.018, IRON, up=w.ax)
        w.box(iron, (xb - 0.008, by - 0.07, z + P * 0.5 + 0.37), (xb + 0.008, by, z + P * 0.5 + 0.386), 1, IRON, mode="iron")
        hang = w.pt(xb, by - 0.07 - 0.27, z + P * 0.5 + 0.378)
        self.lanterns.append({"name": "GateLantern", "position": [round(c, 3) for c in hang], "out": [round(c, 3) for c in w.az]})
        # the alarm bell on the west post's road face, with its pull rope
        w.box(iron, (xa - 0.012, by - 0.012, z + P * 0.5), (xa + 0.012, by + 0.012, z + P * 0.5 + 0.3), 2, IRON, mode="iron")
        bz = z + P * 0.5 + 0.26
        w.box(iron, (xa - 0.008, by - 0.1, bz - 0.008), (xa + 0.008, by - 0.01, bz + 0.008), 1, IRON, mode="iron")
        for y0, y1, r in ((by - 0.19, by - 0.1, 0.06), (by - 0.33, by - 0.19, 0.095)):   # two tiers, each two boxes turned 45 degrees: eight sides
            for turn in (0.0, 45.0):
                t = w.sub(xa, bz, turn)
                t.box(iron, (-r, y0, -r), (r, y1, r), 1, IRON, mode="iron")
        w.log(fence, (xa, by - 0.75, bz + 0.02), (xa, by - 0.33, bz), 0.01, ROPE, sides=4, rings=2, wobble=0.0)
        self.end_piece()
        self.anchor("gateway", xa + P * 0.5, xb - P * 0.5, clear, z)   # world: clear from x, to x, height, the fence's z

    def sentry(self):
        x0, x1, z0, z1 = SENTRY
        w, s = self.piece("Sentry", x0, z0, 0.0, mesh="Sentry", world=True)
        P = 0.1
        tan = (SENTRY_HIGH - SENTRY_LOW) / (z1 - z0)
        for i, (x, z, top) in enumerate(((x0 + P * 0.5, z0 + P * 0.5, SENTRY_LOW), (x1 - P * 0.5, z0 + P * 0.5, SENTRY_LOW),
                                         (x0 + P * 0.5, z1 - P * 0.5, SENTRY_HIGH), (x1 - P * 0.5, z1 - P * 0.5, SENTRY_HIGH))):
            w.box(s, (x - P * 0.5, -0.3, z - P * 0.5), (x + P * 0.5, top, z + P * 0.5), 1, FRAME)
        for y in (0.5, 1.5):
            w.box(s, (x0 + P, y, z0 + 0.03), (x1 - P, y + 0.07, z0 + 0.08), 0, FRAME)
            for x in (x0 + 0.03, x1 - 0.08):
                w.box(s, (x, y, z0 + P), (x + 0.05, y + 0.07, z1 - P), 2, FRAME)
        for x, top in ((x0 + P * 0.5, None), (x1 - P * 0.5, None)):   # plates down the slope
            s.beam(w.pt(x, SENTRY_LOW + 0.04, z0), w.pt(x, SENTRY_HIGH + 0.04, z1), 0.08, 0.08, FRAME, extend=0.06)
        self.plank_wall(w, s, True, x0, x1, z0 + 0.015, SENTRY_LOW - 0.02)
        for x in (x0 + 0.015, x1 - 0.015):
            self.plank_wall(w, s, False, z0 + 0.03, z1 - 0.02, x, lambda z: SENTRY_LOW + (z - z0) * tan - 0.03)
        self.world_collider(w, "Sentry_Back", "Sentry", (x0, 0.0, z0 - 0.02), (x1, SENTRY_LOW, z0 + 0.12))
        self.world_collider(w, "Sentry_West", "Sentry", (x0 - 0.02, 0.0, z0), (x0 + 0.12, SENTRY_LOW, z1))
        self.world_collider(w, "Sentry_East", "Sentry", (x1 - 0.12, 0.0, z0), (x1 + 0.02, SENTRY_LOW, z1))
        self.lean_roof(w, s, "Roof_Sentry", x0, x1, z1 + 0.15, z0 - 0.1, SENTRY_HIGH + 0.15 * tan + 0.08, SENTRY_LOW - 0.1 * tan + 0.08, poles=False)
        # the bench: a plank on two blocks
        bx0, bx1, bz0, bz1 = x0 + 0.16, x1 - 0.16, z0 + 0.1, z0 + 0.44
        w.box(s, (bx0, 0.42, bz0), (bx1, 0.47, bz1), 0, WOOD)
        for x in (bx0 + 0.2, bx1 - 0.2):
            w.box(s, (x - 0.05, -0.05, bz0 + 0.04), (x + 0.05, 0.42, bz1 - 0.04), 1, FRAME)
        self.world_collider(w, "Sentry_Bench", "Sentry", (bx0, 0.0, bz0), (bx1, 0.47, bz1))
        self.collider("Sentry", "NotWalkable", w.pt((x0 + x1) * 0.5, 1.0, (z0 + z1) * 0.5 - 0.25), (x1 - x0 + 0.3, 2.0, z1 - z0 - 0.3), w.euler(),
                      into=self.not_walkable)
        self.end_piece()
        self.anchor("sentry", x0, x1, z0, z1)   # world
        # where the Dock Guard stands, in the sentry shelter's own frame: x, y, z, yaw
        self.anchor("sentrySpotLocal", SENTRY_SPOT[0] - x0, 0.0, SENTRY_SPOT[1] - z0, SENTRY_SPOT[2])

    # -- the cage ----------------------------------------------------------------------------------
    def cage(self):
        rng = self.rng
        cx, cz, side, height = CAGE
        w, c = self.piece("Cage", cx, cz, 0.0)
        iron = c
        h = side * 0.5
        for sx in (-1, 1):
            for sz in (-1, 1):
                w.box(c, (sx * h - 0.07, -0.3, sz * h - 0.07), (sx * h + 0.07, height + 0.02, sz * h + 0.07), 1, FRAME)
        for y0, y1 in ((0.05, 0.17), (height - 0.14, height - 0.02)):
            for s in (-1, 1):
                w.box(c, (-h + 0.07, y0, s * h - 0.055), (h - 0.07, y1, s * h + 0.055), 0, FRAME)
                w.box(c, (s * h - 0.055, y0, -h + 0.07), (s * h + 0.055, y1, h - 0.07), 2, FRAME)
        n = 9
        for i in range(1, n):
            a = -h + side * i / n
            for s in (-1, 1):
                t = rng.uniform(0.03, 0.038)
                w.box(c, (a - t, 0.17, s * h - t), (a + t, height - 0.14, s * h + t), 1, WOOD)
                if s > 0 and i in (3, 6):
                    continue   # the door's stiles stand here, on the east side
                w.box(c, (s * h - t, 0.17, a - t), (s * h + t, height - 0.14, a + t), 1, WOOD)
        # the door in the east side: two stiles, two ledges, an iron hasp
        da, db = -h + side * 3 / n, -h + side * 6 / n
        for z in (da, db):
            w.box(c, (h - 0.05, 0.17, z - 0.05), (h + 0.05, height - 0.14, z + 0.05), 1, FRAME)
        for y in (0.55, 1.45):
            w.box(c, (h + 0.03, y, da - 0.04), (h + 0.075, y + 0.1, db + 0.04), 2, FRAME)
        w.box(iron, (h + 0.075, 0.98, db - 0.02), (h + 0.085, 1.06, db + 0.2), 2, IRON, mode="iron")
        # plank roof on two battens
        for xa, xb in c.rows(-h - 0.15, h + 0.15, 0.17):
            ln = h + 0.15 + rng.uniform(-0.04, 0.04)
            w.box(c, (xa + 0.003, height + 0.02, -ln), (xb - 0.003, height + 0.055, ln), 2, WOOD)
        for z in (-h * 0.55, h * 0.55):
            w.box(c, (-h - 0.1, height + 0.055, z - 0.04), (h + 0.1, height + 0.11, z + 0.04), 0, FRAME)
        for name, lo, hi in (("Cage_N", (-h, 0.0, h - 0.07), (h, height, h + 0.07)), ("Cage_S", (-h, 0.0, -h - 0.07), (h, height, -h + 0.07)),
                             ("Cage_E", (h - 0.07, 0.0, -h), (h + 0.07, height, h)), ("Cage_W", (-h - 0.07, 0.0, -h), (-h + 0.07, height, h)),
                             ("Cage_Roof", (-h - 0.15, height, -h - 0.15), (h + 0.15, height + 0.11, h + 0.15))):
            self.world_collider(w, name, "Cage", lo, hi)
        self.world_collider(w, "Cage", "Cage", (-h, 0.0, -h), (h, height, h), solid=False, block=0.3)
        self.end_piece()
        self.anchor("cage", cx, cz, side, height)   # world

    # -- fire, seats, table ------------------------------------------------------------------------
    def fire(self):
        rng = self.rng
        w, y = self.piece("Fire", *FIRE)
        stones = 11
        for i in range(stones):
            a = 2.0 * math.pi * i / stones + rng.uniform(-0.08, 0.08)
            r = 0.52 + rng.uniform(-0.03, 0.03)
            y.stone(w.pt(r * math.cos(a), 0.07, r * math.sin(a)), (rng.uniform(0.22, 0.3), rng.uniform(0.15, 0.2), rng.uniform(0.17, 0.22)), yaw=a + math.pi * 0.5)
        w.log(y, (0.0, -0.02, 0.0), (0.0, 0.035, 0.0), 0.44, TAR, sides=12, rings=2, wobble=0.0)   # ash
        for i in range(4):   # charred ends
            a = rng.uniform(0.0, math.pi)
            w.log(y, (-0.24 * math.cos(a), 0.06 + i * 0.02, -0.24 * math.sin(a)), (0.24 * math.cos(a), 0.09 + i * 0.03, 0.24 * math.sin(a)), 0.04, TAR, sides=6, rings=2, wobble=0.0)
        for s in (-1, 1):    # the spit: two forked posts and a bar
            x = s * 0.78
            w.log(y, (x, -0.3, 0.0), (x + s * 0.02, 1.02, 0.0), 0.03, FRAME, sides=6, rings=3, wobble=0.006)
            for f in (-1, 1):
                w.log(y, (x + s * 0.02, 0.98, 0.0), (x + s * 0.02, 1.16, f * 0.07), 0.02, FRAME, sides=5, rings=2, wobble=0.0)
        w.log(y, (-0.95, 1.06, 0.0), (0.95, 1.08, 0.0), 0.02, FRAME, sides=6, rings=3, wobble=0.004)
        w.box(y, (-0.006, 0.78, -0.006), (0.006, 1.06, 0.006), 1, IRON, mode="iron")
        self.put("SM_MetalKitPot_02a", w.pt(0.0, 0.47, 0.0), 0.0, 1.0)
        self.world_collider(w, "FireRing", "Yard", (-0.62, 0.0, -0.62), (0.62, 0.25, 0.62), block=0.2)
        self.light("YardFire", w.pt(0.0, 0.45, 0.0))
        self.end_piece()
        self.anchor("fire", *FIRE)   # world
        for i, (sx, sz) in enumerate(STUMPS):   # upright stumps to sit on
            h = rng.uniform(0.4, 0.46)
            w0, y = self.piece("Stump_%d" % i, sx, sz)
            w0.log(y, (0.0, -0.05, 0.0), (rng.uniform(-0.01, 0.01), h, 0.0), rng.uniform(0.17, 0.2), FRAME, sides=9, rings=2, wobble=0.0)
            self.world_collider(w0, "Stump_%d" % i, "Yard", (-0.17, 0.0, -0.17), (0.17, h, 0.17), block=0.1)
            self.end_piece()

    def logs(self):
        """A log bench under the window and a log waiting to be sawn by the chopping block."""
        bench = to_world(*BENCH_LOG)
        for i, (name, (lx, lz, yaw), lift) in enumerate((("LogBench", (bench[0], bench[1], YAW - 90.0), 0.24), ("SawLog", SAW_LOG, 0.2))):
            s, y = self.piece(name, lx, lz, yaw)
            s.log(y, (-0.65, lift, 0.0), (0.65, lift + 0.01, 0.0), 0.2, FRAME, sides=9, rings=4, wobble=0.012)
            if lift > 0.2:
                for x in (-0.42, 0.42):
                    s.log(y, (x, 0.05, -0.22), (x, 0.05, 0.22), 0.07, FRAME, sides=6, rings=2, wobble=0.0)
            self.world_collider(s, name, "Yard", (-0.65, 0.0, -0.2), (0.65, lift + 0.2, 0.2), block=0.15)
            self.end_piece()

    def mess(self):
        w, t = self.piece("MessTable", *MESS)
        half, top = 0.85, 0.76
        for z0, z1 in t.rows(-0.38, 0.38, 0.17):
            ln = half + self.rng.uniform(-0.03, 0.03)
            w.box(t, (-ln, top - 0.05, z0 + 0.003), (ln, top, z1 - 0.003), 0, WOOD)
        for x in (-0.58, 0.58):
            w.box(t, (x - 0.04, top - 0.13, -0.34), (x + 0.04, top - 0.05, 0.34), 2, FRAME)
            for s in (-1, 1):
                t.beam(w.pt(x, top - 0.13, s * 0.2), w.pt(x, -0.05, s * 0.36), 0.07, 0.06, FRAME, up=w.ax, extend=0.02)
            w.box(t, (x - 0.03, 0.26, -0.3), (x + 0.03, 0.32, 0.3), 2, FRAME)
        w.box(t, (-0.58, 0.265, -0.03), (0.58, 0.315, 0.03), 0, FRAME)
        self.world_collider(w, "MessTable", "Yard", (-half, 0.0, -0.38), (half, top, 0.38))
        for i, s in enumerate((-1, 1)):   # benches: a split plank on two short logs
            z = s * 0.68
            w.box(t, (-half + 0.02, 0.38, z - 0.14), (half - 0.02, 0.44, z + 0.14), 0, WOOD)
            for x in (-0.55, 0.55):
                w.log(t, (x, 0.19, z - 0.16), (x, 0.19, z + 0.16), 0.19, FRAME, sides=8, rings=2, wobble=0.0)
            self.world_collider(w, "MessBench_%d" % i, "Yard", (-half, 0.0, z - 0.14), (half, 0.44, z + 0.14))
        self.world_collider(w, "Mess", "Yard", (-half, 0.0, -0.82), (half, top, 0.82), solid=False, block=0.15)
        self.put("SM_Mug", w.pt(-0.3, top, 0.1), 40.0)
        self.put("SM_Bowl_01", w.pt(0.45, top, 0.14), 0.0)
        self.end_piece()
        self.anchor("mess", *MESS)   # world

    # -- the back corner ---------------------------------------------------------------------------
    def privy(self):
        w, y = self.piece("Privy", *PRIVY)
        iron = y
        h, front, back = 0.6, 2.0, 1.78
        tan = (front - back) / (2.0 * h)
        for sx in (-1, 1):
            for sz, top in ((-1, back), (1, front)):
                w.box(y, (sx * (h - 0.04) - 0.04, -0.3, sz * (h - 0.04) - 0.04), (sx * (h - 0.04) + 0.04, top, sz * (h - 0.04) + 0.04), 1, FRAME)
        self.plank_wall(w, y, True, -h, h, -h + 0.015, back - 0.02)
        for x in (-h + 0.015, h - 0.015):
            self.plank_wall(w, y, False, -h, h, x, lambda z: back + (z + h) * tan - 0.03)
        # the front: a board each side of a ledged door, shut
        for a, b in ((-h, -h + 0.16), (h - 0.16, h)):
            self.plank_wall(w, y, True, a, b, h - 0.015, front - 0.03)
        self.leaf(y, w.pt(-h + 0.17, 0.04, h - 0.03), w.ax, w.az, 2.0 * h - 0.34, front - 0.16, planks=4, iron=y)
        w.box(iron, (h - 0.3, 1.0, h + 0.01), (h - 0.14, 1.03, h + 0.03), 0, IRON, mode="iron")
        self.lean_roof(w, y, "Roof_Privy", -h, h, h + 0.12, -h - 0.1, front + 0.12 * tan + 0.05, back - 0.1 * tan + 0.05, rafter_step=0.6, poles=False)
        self.world_collider(w, "Privy", "Yard", (-h, 0.0, -h), (h, back, h), block=0.2)
        self.end_piece()
        self.anchor("privy", *PRIVY)   # world

    def corner(self):
        rng = self.rng
        bx, bz = BLOCK
        b, y = self.piece("ChoppingBlock", bx, bz)
        b.log(y, (0.0, -0.05, 0.0), (0.0, 0.5, 0.0), 0.24, FRAME, sides=10, rings=2, wobble=0.0)
        self.world_collider(b, "ChoppingBlock", "Yard", (-0.22, 0.0, -0.22), (0.22, 0.5, 0.22), block=0.15)
        for i in range(5):   # split billets lying round the block
            a = rng.uniform(0.0, math.pi)
            cx, cz = rng.uniform(-0.75, 0.75), -rng.uniform(0.38, 0.7)
            b.log(y, (cx - 0.2 * math.cos(a), 0.05, cz - 0.2 * math.sin(a)), (cx + 0.2 * math.cos(a), 0.05, cz + 0.2 * math.sin(a)), 0.055, FRAME, sides=5, rings=2, wobble=0.0)
        self.end_piece()
        for i, (x, z) in enumerate(FIREWOOD):
            f, y = self.piece("Firewood_%d" % i, x, z, 45.0)
            self.firewood(f, y, "Firewood_%d" % i)
            self.end_piece()
        rain = to_world(-HX - 0.4, 2.75)                                   # the rain barrel at the front wall's north-east end, under the eave
        r, y = self.piece("RainBarrel", rain[0], rain[1])
        self.barrel(r, y, "RainBarrel", 0.0, 0.0, radius=0.31, height=0.85)
        self.end_piece()
        # the drying line: a post, a rope to the house's south-west gable, two shirts
        px, pz = DRY_POST
        w, y = self.piece("DryingLine", px, pz, 0.0, mesh="Yard", world=True)
        cloth = self.parts["Cloth"]
        w.log(y, (px, -0.4, pz), (px + 0.03, 2.2, pz), 0.045, FRAME, sides=7, rings=4, wobble=0.008)
        end = to_world(-1.2, -HZ - GABLE_OVERHANG + 0.02)   # the house's south-west gable (the line parts from it if either is moved)
        a, b = w.pt(px + 0.03, 2.12, pz), w.pt(end[0], 2.1 + GROUND, end[1])
        n = 6
        line = []
        for i in range(n + 1):
            t = i / n
            line.append([a[k] + (b[k] - a[k]) * t - (0.22 * 4.0 * t * (1.0 - t) if k == 1 else 0.0) for k in range(3)])
        for p, q in zip(line, line[1:]):
            y.log(p, q, 0.009, ROPE, sides=4, rings=2, wobble=0.0)
        along = norm([b[0] - a[0], 0.0, b[2] - a[2]])
        for t in (0.34, 0.62):
            i = int(t * n)
            f = t * n - i
            top = [line[i][k] + (line[i + 1][k] - line[i][k]) * f for k in range(3)]
            wd, ln = 0.27, rng.uniform(0.62, 0.72)
            body = [[(top[0] + along[0] * c * wd, top[1] - r * ln / 3.0, top[2] + along[2] * c * wd + 0.015 * math.sin(r * 2.0 + c)) for c in (-1, 0, 1)] for r in range(4)]
            cloth.sheet(body, CLOTH)
            for s in (-1, 1):   # sleeves hanging
                sleeve = [[(top[0] + along[0] * s * (wd + c * 0.11), top[1] - 0.02 - r * 0.2 - c * 0.07, top[2] + along[2] * s * (wd + c * 0.11)) for c in (0, 1)] for r in range(3)]
                cloth.sheet(sleeve, CLOTH)
        self.world_collider(w, "DryPost", "Yard", (px - 0.05, 0.0, pz - 0.05), (px + 0.08, 2.2, pz + 0.05), block=0.2)
        self.end_piece()

    # -- what the place command reads --------------------------------------------------------------
    def restricted(self):
        """The pad south of the fence in strips along world z, each kept inside the compound fence (west) and
        clear of the camp palisade (south-east)."""
        z, boxes = RESTRICTED_Z[0], []
        while z < RESTRICTED_Z[1] - 0.01:
            z1 = min(z + 1.5, RESTRICTED_Z[1])
            x_max = min(z - 75.5, FENCE_EAST[1] + 0.1)          # the palisade runs on x - z = -74
            x_min = max(-36.1 - (z1 - 40.1) * 0.5 + 0.7, -40.3)  # the compound fence, from (-36.1, 40.1) to (-41, 53.4)
            if x_max - x_min > 0.3:
                boxes.append([round(x_min, 2), round(x_max, 2), round(z, 2), round(z1, 2)])
            z = z1
        return {"boxes": boxes, "y": list(RESTRICTED_Y)}

    def build(self):
        # the house: its frame is the prefab's (y 0 on the floor's top), so it stands at the origin, unturned
        self.piece("House", CENTRE[0], CENTRE[1], YAW, mesh=None, base=0.0)
        self.shell()
        self.floor()
        self.roof()
        self.doors()
        self.hearth()
        self.furniture()
        self.end_piece()
        self.store()
        self.stakes("Fence_East", *FENCE_EAST)
        self.stakes("Fence_West", *FENCE_WEST)
        self.gateway()
        self.sentry()
        self.cage()
        self.fire()
        self.logs()
        self.mess()
        self.privy()
        self.corner()
        inner = INNER + BOARD
        self.anchor("room", -HX + inner, HX - inner, -HZ + inner, HZ - inner, WALL)
        # the Dock Guard's pallet along the south-west end wall, head to the back; his chest at its foot, beside the door
        self.anchor("bed", 0.55, 0.0, -HZ + inner + 0.55, 0.0)           # x, y, z, yaw in the prefab's frame
        self.anchor("chest", -1.1, 0.0, -HZ + inner + 0.4, 180.0)
        self.anchor("sentrySpot", SENTRY_SPOT[0], GROUND_WORLD_Y, SENTRY_SPOT[1], SENTRY_SPOT[2])   # world
        self.anchor("fence", FENCE_WEST[0], FENCE_EAST[1], FENCE_Z)       # world: from x, to x, z


def _site():
    """The guard post with the inside of its house. The guard's bed and his chest are the scene's own.
    For this script's own `main` only (the scripts that load this one take `GuardPost`). interior_dressing.py names prefabs (`goods`) and real
    chests (`containers`); interior_surfaces.py gives the faces that look into a room the interior kit's slots. The outside, and everything
    the random stream builds, stays as it was."""
    models = os.path.dirname(os.path.dirname(_HERE))
    dr = runpy.run_path(os.path.join(models, "warehouse", "Source~", "interior_dressing.py"), run_name="dressing_lib")
    fish = runpy.run_path(os.path.join(models, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")   # its frame turns by a yaw
    Room, first = dr["Room"], len(materials())
    SiteDressing, IN = dr["bind"](first=first, centre=CENTRE, lib=dict(Frame=fish["Frame"], norm=norm, TAR=TAR, ROPE=ROPE, STRAW=dr["straw_slot"](first)))

    class PostSite(dr["CourtRooms"], SiteDressing, GuardPost):
        WORLD_FRAME, GROUND_Y = False, GROUND_WORLD_Y + GROUND

        def __init__(self, *args):
            super().__init__(*args)
            self.start()

        goods = GuardPost.goods                                       # the open piece's list, not the dressing's `goods(...)`

        def solid(self, name, lo, hi, block=None):
            self.box_collider(name, "Furniture", lo, hi)

        def inside_House(self):
            """Four sleep here: the table laid, wood and water by the hearth, one footlocker for the lot of them."""
            x1, z1, top = HX - INNER - BOARD, HZ - INNER - BOARD, 0.76
            f = self.m("Furniture")
            for kit, x, z, yaw in (("Meal_Jug", -0.55, 1.2, 60.0), ("Candle_Dish", -0.62, 0.86, 0.0), ("Meal_BreadChunk", -0.4, 0.95, 20.0), ("Meal_Plate", -0.72, 0.5, 0.0)):
                self.good(kit, x, top, z, yaw)
            for k in range(11):                                       # split wood beside the hearth, three courses
                row, i = (0, k) if k < 4 else (1, k - 4) if k < 8 else (2, k - 8)
                x, y = 0.42 + i * 0.115 + row * 0.05, 0.056 + row * 0.1
                f.log((x, y, z1 - 0.6 + self.rng.uniform(-0.04, 0.04)), (x + self.rng.uniform(-0.02, 0.02), y, z1 - 0.06), 0.055, FRAME, sides=6, rings=2, wobble=0.004)
            self.solid("Firewood", (0.36, 0.0, z1 - 0.65), (0.86, 0.34, z1))
            self.standing(f, x1 - 0.27, z1 - 0.28, 0.0, 0.23, 0.62, name="Cask_A")
            self.standing(f, x1 - 0.25, z1 - 0.76, 0.0, 0.2, 0.52, name="Cask_B")
            self.good("Meal_Mug", x1 - 0.3, 0.6, z1 - 0.3, 30.0)
            self.good("Bucket_01", -x1 + 0.24, 0.0, 1.75, 0.0)
            self.chest("GuardPostFootlocker", "Container_Footlocker", "GuardPostHouse", -x1 + 0.26, 0.0, -0.5, 90.0, (("Item_Bread", 1), ("Item_BoneDice", 1), ("Item_Arrow", 8), ("Item_Gold", 6)), "Beginner", "CompanyGuard_NorthPost")
            self.mark(self.MUD, (-x1, -1.75), (0.35, -1.5), 0.55, 0.014)
            self.mark(self.LANE, (0.25, -1.6), (0.3, 1.9), 0.5, 0.012, (0.0, 2.6))
            self.mark(self.MARK_SOOT, (-0.35, HEARTH[2] - 0.75), (-0.35, HEARTH[2]), 0.6, 0.016)
            IN.piece(self._piece["meshes"], self.hut_rooms("z", HX, HZ, (0.0, 0.0, 0.0), WALL, TAN, wall=INNER + BOARD * 0.5), hearths=[(HEARTH[0] + 0.25, HEARTH[1] - 0.25, 0.3, 1.36, HEARTH[2], HEARTH[3])],
                     cut=("Frame",), skip=("Doors", "Iron", "Cloth", "Marks"))
            for g in self.goods:
                g.setdefault("solid", False)

    return PostSite, dr["straw_material"]


def main():
    out = os.path.dirname(_HERE)
    PostSite, straw = _site()
    post = PostSite()
    post.build()

    name = "GuardPost"
    old = bpy.data.collections.get(name)
    kept = set(old.objects) if old else set()
    meshes = {}
    for piece in post.pieces.values():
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
    mats = materials() + PostSite.materials(bpy) + [straw(bpy)]
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 3, "centre": list(CENTRE), "yaw": YAW, "floorWorldY": GROUND_WORLD_Y + GROUND, "floorAboveGround": GROUND,
             "triangles": triangles, "total": sum(triangles.values()), "pieces": list(post.pieces.values()),
             "restricted": post.restricted(), "anchors": post.anchors, "containers": post.containers}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"triangles": triangles, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("guard post:", result)
