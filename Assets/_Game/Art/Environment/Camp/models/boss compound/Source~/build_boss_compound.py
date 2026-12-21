"""Area 1 boss compound: the gang boss's house (hall and count room), its porch and gate, the landing and the one
stair from the mafia square, the public stand on the fight pit's west rim, the box hung over the pit, the drying
shed and the physic garden (beds, fence, bench, rain barrel, firewood, mushroom logs), built piece by piece. The box
is a wing of the house: its gable roof runs back into the house's north slope (two valleys), so the two pieces move
together.

Run in Blender (5.x):  blender -b -P build_boss_compound.py
or from a session:      runpy.run_path(r"...\\build_boss_compound.py", run_name="__main__")

Reads   boss_compound_ground.json (Tools/World/Capture Boss Compound Ground: `heights` is the terrain, `solid` the
        terrain or the camp rocks standing on it).
Writes  ../BossCompound.fbx, ../BossCompound.json (pieces with their colliders, walk surfaces, Not Walkable
        volumes, lights and kit goods; the anchors, the herb spots, the door and the restricted boxes
        BossCompoundBuilder and the tests read) and BossCompound.blend (the built objects only: this script is the
        source).

The mesh helpers, the materials and the FBX export are the warehouse's, the piece helpers the fishery's: this script
loads both scripts as libraries (Camp/CLAUDE.md -> One wood, by construction). In Unity the cloth slot (Wh_Tarp) is
remapped to sackcloth for this model.

Frame (the prefab's): the world's axes, origin at world (CENTRE x, y 0, CENTRE z). Every piece is authored in world
coordinates (x east, y up, z north) and moved to its own origin when it ends: the parts file gives its position, its
yaw is 0. Sizes the game depends on are the constants of the first block (BOSS_COMPOUND_CONCEPTS.md -> Build brief).
"""
import json
import math
import os
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_MODELS = os.path.dirname(os.path.dirname(_HERE))
_LIB = runpy.run_path(os.path.join(_MODELS, "warehouse", "Source~", "build_warehouse.py"), run_name="warehouse_lib")
_FISH = runpy.run_path(os.path.join(_MODELS, "fishery", "Source~", "build_fishery.py"), run_name="fishery_lib")
Mesh, norm, cross, materials, export, to_blender, MAX_BOARD = (
    _LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export", "to_blender", "MAX_BOARD"))
WOOD, FRAME, SHINGLE, PALE, RUBBLE, IRON, ROPE, TAR, EARTH, TARP = (
    _LIB[n] for n in ("WOOD", "FRAME", "SHINGLE", "PALE", "RUBBLE", "IRON", "ROPE", "TAR", "EARTH", "TARP"))
Fishery, Frame, _Meshes = (_FISH[n] for n in ("Fishery", "Frame", "_Meshes"))
CLOTH = TARP

# --- Build brief (world x, y, z) ------------------------------------------------------------------
CENTRE = (50.0, 13.0)
FLOOR = 4.05                                   # the house's and the porch's floor
HOUSE = (46.0, 54.0, 9.8, 15.4)                # min x, max x, min z, max z (outer faces)
WALL_TOP = 7.1
RIDGE_Z = 12.6
PITCH = math.radians(23.0)
EAVE, GABLE_OVER = 0.35, 0.3
PARTITION = 51.0                               # hall west of it, count room east
PARTITION_DOOR = (13.2, 14.2)
DOOR_H = 2.1
DOOR_WEST = (11.63, 12.77)                     # the one with the project's door leaf (1.08 m) in it
DOOR_NORTH = (49.75, 50.85)                    # to the box, off the dais
DAIS_Z = 14.5                                  # north of it the floor is the box's: the pit's rim rocks stand under it
DAIS_STEPS = (48.5, 49.6)
DOOR_EAST = (12.9, 13.8)                       # to the drying shed
# the gang corner's cellar lies under the hall, reached only from the smoke den (build_gang_corner.py reads these)
CELLAR_PASSAGE = (12.45, 13.59)                # its passage under the porch and through the west wall's sill: min z, max z
WINDOWS = ((47.2, 48.0), (52.0, 52.8))         # north wall, sill 1.2, 0.6 high
HEARTH = (50.35, 50.92, 10.5, 11.9)
CHIMNEY = (50.42, 50.92, 10.9, 11.5)
CHIMNEY_TOP = 9.0
PORCH = (41.95, 46.0, 9.8, 14.6)               # its west edge on the den's back wall (build_gang_corner.py WALL_A's west face)
PORCH_STRIP = (41.95, 44.57, 14.6, 15.2)       # west of the gate, out to the landing: hides the den wall's north end
PORCH_SKIRT_FOOT = 3.3                         # the skirt's boards end in the den wall's top (y 3.35)
STRIP_SCREEN = (1.9, 0.5)                      # the strip's north screen: height over its deck (the landing's casks, top
                                               # 4.14, and bench give a jump (1.27) plus the step offset (0.3) to 5.71, under
                                               # its top) and how far it runs on west of the strip, over the den's roof, so no
                                               # jump goes round its end onto the porch's west rail
PORCH_ROOF = (6.57, 6.87)                      # the roof boards' underside at the west edge (no lower: rail tops are 5.05) and at the house
GATE_POSTS = (44.48, 45.92)
GATE_LINTEL = 6.15
LANDING = (40.0, 46.0, 15.2, 18.0)
LANDING_Y = 3.3
STAIR = (40.0, 41.6, 18.0, 22.2)               # min x, max x, head z, foot z
STAND_FRONT = (44.2, 45.8)
STAND_BACK = (42.4, 44.2)
STAND_Z = (18.0, 27.0)
STAND_BACK_Y = 3.8
BOX = (49.5, 54.5, 15.4, 18.9)
BOX_Y = 4.65
WING_PLATE = BOX_Y + 2.3                       # the top of the plates the box's roof rests on
WING_EAVE = 0.3
GARDEN_STEPS = (15.6, 16.6)                    # off the box's east side
SHED = (54.0, 56.0, 9.9, 14.5)
BED_TOP = 0.3                                  # a raised bed's frame above its ground
# the walks between the beds are 1.1 m or more: an agent (radius 0.3) passes, and the bake keeps the garden's NavMesh
BEDS = (("Bed_Herbs_1", 57.5, 60.5, 10.7, 11.7, "herb"), ("Bed_Herbs_2", 57.5, 60.5, 13.0, 14.0, "herb"),
        ("Bed_Leaf_1", 61.6, 62.7, 11.0, 14.2, "leaf"), ("Bed_Leaf_2", 57.8, 60.6, 15.1, 16.1, "leaf"))
FENCE = (56.3, 59.3, 9.4)
BENCH = (59.3, 16.75)
RAIN_BARREL = (55.7, 14.95)                    # at the shed roof's north drip line, clear of the garden walk
FIREWOOD = (57.4, 9.75)
MUSHROOMS = (62.5, 15.7)
DOORMAN = (44.6, 16.0, 315.0)                  # a future doorman's stand spot on the landing: x, z, yaw
# the restricted area: world boxes (min x, max x, min z, max z, min y, max y)
RESTRICTED = ((41.95, 46.0, 9.5, 14.75, 3.6, 7.0), (41.95, 44.57, 14.75, 15.2, 3.6, 7.0), (46.0, 56.4, 9.4, 15.45, 3.4, 9.0), (49.3, 55.6, 15.45, 19.1, 3.6, 8.3),
              (55.6, 64.2, 9.2, 17.6, 3.0, 6.6))

POST = 0.16
BOARD = 0.03
PLANK = 0.05
WALL_BOX = 0.2
NOT_WALKABLE = ("Roof", "Props", "Furniture", "Hearth", "Rails")
IGNORED = ("Iron", "Cloth", "Herbs")
TAN, COS, SIN = math.tan(PITCH), math.cos(PITCH), math.sin(PITCH)


def roof_y(z):
    """The underside of the house roof's boards over z."""
    return WALL_TOP + (HOUSE[3] - HOUSE[2]) * 0.5 * TAN - abs(z - RIDGE_Z) * TAN


WING_X = (BOX[0] + BOX[1]) * 0.5                                   # the box roof's ridge, running north from the house roof
WING_PEAK = WING_PLATE + ((BOX[1] - BOX[0]) * 0.5 - 0.1) * TAN     # the underside of its boards at the ridge
VALLEY_Z = RIDGE_Z + (roof_y(RIDGE_Z) - WING_PEAK) / TAN           # where that ridge meets the house's north slope
MAIN_EAVE_Z = HOUSE[3] + EAVE


class Ground:
    def __init__(self, path, key):
        with open(path) as f:
            d = json.load(f)
        self.h, self.min_x, self.min_z, self.step = d[key], d["minX"], d["minZ"], d["step"]
        self.columns, self.rows = d["columns"], d["rows"]

    def at(self, x, z):
        fx, fz = (x - self.min_x) / self.step, (z - self.min_z) / self.step
        if not (0.0 <= fx <= self.columns - 1 and 0.0 <= fz <= self.rows - 1):
            raise ValueError("ground asked at (%.2f, %.2f), outside the capture" % (x, z))
        ix, iz = min(int(fx), self.columns - 2), min(int(fz), self.rows - 2)
        tx, tz = fx - ix, fz - iz
        a = self.h[iz][ix] * (1 - tx) + self.h[iz][ix + 1] * tx
        b = self.h[iz + 1][ix] * (1 - tx) + self.h[iz + 1][ix + 1] * tx
        return a * (1 - tz) + b * tz


class Compound(Fishery):
    def __init__(self, ground, solid, seed=131):
        super().__init__(ground, seed)
        self.rock = solid
        self.herbs = []
        self.door = None

    # -- pieces: authored in world coordinates, moved to their origin at the end -------------------
    def piece(self, name, wx, wz, yaw=0.0, base=None):
        if self._p is not None:
            raise RuntimeError("piece '%s' started inside '%s'" % (name, self._p["name"]))
        base = self.g.at(wx, wz) if base is None else base
        self._o = (wx, base, wz)
        self._w = (0.0, 0.0, 0.0, 0.0)
        self._p = {"name": name, "position": [round(wx - CENTRE[0], 4), round(base, 4), round(wz - CENTRE[1], 4)], "yaw": 0.0,
                   "walk": [], "colliders": [], "notWalkable": [], "lanterns": [], "lights": [], "goods": [], "meshes": _Meshes(self.rng)}
        self.pieces[name] = self._p

    def end(self):
        o = self._o
        d = to_blender(o)
        for mesh in self._p["meshes"].values():
            mesh.verts = [(v[0] - d[0], v[1] - d[1], v[2] - d[2]) for v in mesh.verts]
        for key in ("walk", "colliders", "notWalkable"):
            for box in self._p[key]:
                box["centre"] = [round(box["centre"][i] - o[i], 4) for i in range(3)]
        for key in ("lanterns", "lights", "goods"):
            for point in self._p[key]:
                point["position"] = [round(point["position"][i] - o[i], 4) for i in range(3)]
        self._p = None

    def local(self, p):
        return [round(p[i] - self._o[i], 4) for i in range(3)]

    def rk(self, x, z):
        return self.rock.at(x, z)

    def light(self, name, x, y, z):
        self._p["lights"].append({"name": name, "position": [x, y, z]})

    def lantern(self, name, x, y, z, out):
        self._p["lanterns"].append({"name": name, "position": [x, y, z], "out": list(out)})

    def good(self, kit, x, y, z, yaw=0.0, scale=1.0, solid=False):
        self._p["goods"].append({"kit": kit, "position": [x, y, z], "euler": [0.0, round(yaw, 2), 0.0], "scale": scale, "solid": solid})

    # -- carpentry ---------------------------------------------------------------------------------
    def post(self, m, x, z, top, radius=0.075, to=None, mat=FRAME):
        foot = (self.g.at(x, z) if to is None else to) - 0.4
        m.log((x, foot, z), (x + self.rng.uniform(-0.01, 0.01), top, z), radius, mat, sides=7, rings=3, wobble=0.006)

    def rail(self, name, a, b, deck, height=1.0, collide=True):
        """A pole rail from a to b (x, z) over a deck at `deck`: squared posts, a top pole and a mid pole."""
        m = self.m("Rails")
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        n = max(1, int(math.ceil(length / 1.7)))
        for i in range(n + 1):
            t = i / n
            x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            m.box((x - 0.045, deck - 0.3, z - 0.045), (x + 0.045, deck + height, z + 0.045), 1, FRAME)
        for h, r in ((height - 0.04, 0.04), (height * 0.5, 0.032)):
            m.log((a[0], deck + h, a[1]), (b[0], deck + h + self.rng.uniform(-0.015, 0.015), b[1]), r, FRAME, sides=6, rings=3, wobble=0.006)
        if collide:
            yaw = math.degrees(math.atan2(b[0] - a[0], b[1] - a[1]))
            self.turned(name, ((a[0] + b[0]) * 0.5, deck + height * 0.5, (a[1] + b[1]) * 0.5), (0.1, height, length), (0.0, yaw, 0.0))

    def platform(self, name, x0, x1, z0, z1, top, along_z, post_at, rock=False):
        """A plank deck on bearers and round posts that end in the ground (or the rock) under them."""
        deck, frame = self.m("Deck"), self.m("Frame")
        self.deck(deck, x0, x1, z0, z1, along_z, top=top)
        under = top - PLANK
        if along_z:   # bearers cross the planks
            zs = sorted({z for _, z in post_at})
            for z in zs:
                frame.box((x0 + 0.03, under - 0.16, z - 0.07), (x1 - 0.03, under, z + 0.07), 0, FRAME)
        else:
            xs = sorted({x for x, _ in post_at})
            for x in xs:
                frame.box((x - 0.07, under - 0.16, z0 + 0.03), (x + 0.07, under, z1 - 0.03), 2, FRAME)
        for x, z in post_at:
            g = self.rk(x, z) if rock else self.g.at(x, z)
            if under - 0.16 - g > 0.12:
                frame.log((x, g - 0.4, z), (x, under - 0.16, z), 0.085, FRAME, sides=7, rings=3, wobble=0.006)
        self.walk(name, ((x0 + x1) * 0.5, top - 0.1, (z0 + z1) * 0.5), (x1 - x0, 0.2, z1 - z0))

    def stair(self, name, lo, hi, head, y_head, steps, rise, going, axis, sign, sill=False):
        """Treads from `head` (the top edge's place along `axis`) down toward `sign`, across lo..hi on the other axis.
        `sill` adds a last tread at the foot's own level (a threshold board, where no deck carries on there)."""
        deck, frame = self.m("Deck"), self.m("Frame")

        def p(along, across, y):
            return (along, y, across) if axis == 0 else (across, y, along)

        for i in range(steps if sill else steps - 1):
            y = y_head - rise * (i + 1)
            a0, a1 = head + sign * going * i, head + sign * (going * (i + 1) + 0.03)
            deck.box(p(a0, lo, y - 0.045), p(a1, hi, y), 0 if axis == 2 else 2, WOOD)
        foot, y_foot = head + sign * going * steps, y_head - rise * steps
        for c in (lo + 0.05, hi - 0.05):
            frame.beam(p(head, c, y_head - 0.2), p(foot, c, y_foot - 0.2), 0.07, 0.2, FRAME)
        angle = math.degrees(math.atan2(rise, going))
        run = math.hypot(going * steps, rise * steps)
        mid = p((head + foot) * 0.5, (lo + hi) * 0.5, (y_head + y_foot) * 0.5 - 0.1 * math.cos(math.radians(angle)))
        size = (run, 0.2, hi - lo) if axis == 0 else (hi - lo, 0.2, run)
        euler = (0.0, 0.0, -sign * angle) if axis == 0 else (sign * angle, 0.0, 0.0)
        self.walk(name, mid, size, euler)
        return foot, y_foot

    def wall(self, name, runs_x, line, out, a, b, extra, openings=(), base=FLOOR, top=WALL_TOP, gable=False, sill=True, collide=True, no_sill=None):
        """A framed wall with its outer face on `line` (`out` +1 / -1 says which side is outside): squared posts,
        a top plate, horizontal boards on the posts' inner face cut round the openings (from, to, sill, head: along
        the wall, heights above `base`), a rubble sill outside from the ground up to the floor. `no_sill` (from, to)
        is a stretch where something passes under the wall: no sill stones, and the collider starts at the floor."""
        frame, walls, rng = self.m("Frame"), self.m("Walls"), self.rng
        grain = 0 if runs_x else 2
        centre = line - out * POST * 0.5
        posts = sorted({round(a + POST * 0.5, 4), round(b - POST * 0.5, 4)} | {round(q, 4) for q in extra}
                       | {round(o[0] - POST * 0.5, 4) for o in openings} | {round(o[1] + POST * 0.5, 4) for o in openings})

        def p(along, across, y):
            return (along, y, across) if runs_x else (across, y, along)

        def box(mesh, a0, a1, c0, c1, y0, y1, g, mat, **kw):
            mesh.box(p(a0, c0, y0), p(a1, c1, y1), g, mat, **kw)

        for at in posts:
            box(frame, at - POST * 0.5, at + POST * 0.5, centre - POST * 0.5, centre + POST * 0.5, base - 0.1, top - 0.14, 1, FRAME)
        box(frame, a, b, centre - POST * 0.5, centre + POST * 0.5, top - 0.14, top, grain, FRAME)
        for o in openings:
            box(frame, o[0] - 0.02, o[1] + 0.02, centre - 0.07, centre + 0.07, base + o[3], base + o[3] + 0.12, grain, FRAME)
            if o[2] > 0.01:
                box(frame, o[0], o[1], centre - 0.07, centre + 0.07, base + o[2] - 0.1, base + o[2], grain, FRAME)
        inner = line - out * POST
        edges = sorted({0.0, top - base - 0.02} | {y for o in openings for y in (o[2], o[3]) if 0.0 < y < top - base - 0.02})
        for ya, yb in zip(edges, edges[1:]):
            spans, x = [], a + 0.02
            for o in sorted(openings):
                if o[2] < ya + 1e-3 and o[3] > yb - 1e-3:
                    spans.append((x, o[0]))
                    x = o[1]
            spans.append((x, b - 0.02))
            for r0, r1 in walls.rows(base + ya, base + yb):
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
                    return [c[0], roof_y(c[2]) - 0.02 + lift, c[2]] if c[1] > top else c

                walls.box(p(r0 + 0.002, c0, top - 0.07), p(r1 - 0.002, c1, top + 1.0), 1, WOOD, skew=skew)
        if sill:
            rubble, x = self.m("Rubble"), a - 0.05
            while x < b + 0.05:
                n = min(rng.uniform(0.3, 0.52), b + 0.05 - x)
                if n < 0.12:
                    break
                mid = x + n * 0.5
                g = self.g.at(*((mid, line) if runs_x else (line, mid))) - 0.25
                y = base if no_sill and no_sill[0] - n * 0.5 < mid < no_sill[1] + n * 0.5 else g
                while base - 0.06 - y > 0.04:
                    h = min(rng.uniform(0.17, 0.24), base - 0.06 - y)
                    c = p(mid + rng.uniform(-0.03, 0.03), centre + out * rng.uniform(0.0, 0.05), y + h * 0.5)
                    rubble.stone(c, (n * 1.04, h * 1.04, rng.uniform(0.27, 0.33)) if runs_x else (rng.uniform(0.27, 0.33), h * 1.04, n * 1.04), yaw=0.0)
                    y += h
                x += n
        if not collide:
            return
        mid_c = line - out * WALL_BOX * 0.5
        low = base - 1.0 if sill else base

        def solid(tag, a0, a1, y0, y1):
            cuts = [a0, a1] if not (no_sill and y0 < base) else sorted({a0, a1} | {c for c in no_sill if a0 < c < a1})
            for s0, s1 in zip(cuts, cuts[1:]):
                under = no_sill and y0 < base and no_sill[0] - 1e-6 <= s0 and s1 <= no_sill[1] + 1e-6
                self.solid(tag, p(s0, mid_c - WALL_BOX * 0.5, base if under else y0), p(s1, mid_c + WALL_BOX * 0.5, y1))

        x = a
        for o in sorted(openings):
            if o[0] - x > 0.02:
                solid(name, x, o[0], low, top)
            solid(name + "_Header", o[0], o[1], base + o[3], top)
            if o[2] > 0.01:
                solid(name + "_Sill", o[0], o[1], low, base + o[2])
            x = o[1]
        if b - x > 0.02:
            solid(name, x, b, low, top)
        if gable:
            solid(name + "_Gable", a + 0.9, b - 0.9, top, top + 0.55)

    def masonry(self, mesh, lo, hi):
        """Rough rubble laid in courses filling a box: a plain core, faced with separate stones."""
        rng = self.rng
        mesh.box([lo[i] + 0.05 for i in range(3)], [hi[i] - 0.05 for i in range(3)], 0, RUBBLE, mode="stone")
        along_x = (hi[0] - lo[0]) >= (hi[2] - lo[2])
        la, lb = (lo[0], hi[0]) if along_x else (lo[2], hi[2])
        ca, cb = (lo[2], hi[2]) if along_x else (lo[0], hi[0])
        y = lo[1]
        while hi[1] - y > 0.03:
            h = rng.uniform(0.16, 0.24)
            if hi[1] - y - h < 0.1:
                h = hi[1] - y
            x = la
            while lb - x > 0.02:
                n = rng.uniform(0.26, 0.46)
                if lb - x - n < 0.14:
                    n = lb - x
                c_along, c_across = x + n * 0.5, (ca + cb) * 0.5
                size = (n * 1.03, h * 1.03, (cb - ca) * 1.03)
                centre = (c_along, y + h * 0.5, c_across) if along_x else (c_across, y + h * 0.5, c_along)
                mesh.stone(centre, size if along_x else (size[2], size[1], size[0]), yaw=0.0)
                x += n
            y += h

    def leaf(self, mesh, iron, hinge, along, out, width, height, planks=5):
        """A ledged plank door: `along` runs from the hinge to the free edge, `out` is its face."""
        rng, up = self.rng, (0.0, 1.0, 0.0)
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

    def bench(self, m, x0, x1, z0, z1, top, feet=None, name=None, block=0.1):
        """A plank seat or work bench on four squared legs."""
        along_x = (x1 - x0) >= (z1 - z0)
        if along_x:
            for a, b in m.rows(z0, z1, 0.14):
                m.box((x0, top - 0.045, a + 0.003), (x1, top, b - 0.003), 0, WOOD)
        else:
            for a, b in m.rows(x0, x1, 0.14):
                m.box((a + 0.003, top - 0.045, z0), (b - 0.003, top, z1), 2, WOOD)
        for x in (x0 + 0.08, x1 - 0.08):
            for z in (z0 + 0.07, z1 - 0.07):
                foot = self.g.at(x, z) - 0.05 if feet is None else feet
                m.box((x - 0.035, foot, z - 0.035), (x + 0.035, top - 0.045, z + 0.035), 1, FRAME)
        if name:
            foot = self.g.at((x0 + x1) * 0.5, (z0 + z1) * 0.5) if feet is None else feet
            self.solid(name, (x0, foot, z0), (x1, top, z1), block=block)

    def chair(self, m, x, z, floor, yaw, name, tall=False):
        """A heavy armchair facing `yaw` (0 = +z)."""
        f = Frame((x, floor, z), yaw)
        f.box(m, (-0.3, 0.4, -0.28), (0.3, 0.46, 0.3), 0, WOOD)
        back = 1.45 if tall else 1.15
        for sx in (-1, 1):
            f.box(m, (sx * 0.3 - 0.04, 0.0, -0.32), (sx * 0.3 + 0.04, back, -0.24), 1, FRAME)
            f.box(m, (sx * 0.3 - 0.04, 0.0, 0.24), (sx * 0.3 + 0.04, 0.68, 0.32), 1, FRAME)
            f.box(m, (sx * 0.3 - 0.045, 0.66, -0.3), (sx * 0.3 + 0.045, 0.72, 0.34), 2, FRAME)
        for y0, y1 in ((0.55, 0.78), (0.84, back - 0.06)):
            f.box(m, (-0.27, y0, -0.3), (0.27, y1, -0.265), 0, WOOD)
        c = f.pt(0.0, 0.0, 0.0)
        self.solid(name, (c[0] - 0.36, floor, c[2] - 0.36), (c[0] + 0.36, floor + 0.8, c[2] + 0.36), block=0.1)

    def fire_basket(self, name, x, z, foot, top):
        """An iron fire basket on a pole fixed to the box's corner: strips round a ring, charred wood, a night light."""
        iron, props = self.m("Iron"), self.m("Props")
        props.log((x, foot, z), (x, top - 0.34, z), 0.045, TAR, sides=6, rings=2, wobble=0.0)
        r0, r1, n = 0.13, 0.22, 8
        for k in range(n):
            a = 2.0 * math.pi * k / n
            iron.beam((x + r0 * math.cos(a), top - 0.34, z + r0 * math.sin(a)), (x + r1 * math.cos(a), top, z + r1 * math.sin(a)), 0.03, 0.008, IRON,
                      up=(math.cos(a), 0.0, math.sin(a)))
        for y, r in ((top - 0.33, r0), (top - 0.02, r1)):
            iron.ring((x, y, z), r, 0.012, IRON, segs=8, sides=4)
        for k in range(4):
            a = self.rng.uniform(0.0, math.pi)
            props.log((x - 0.14 * math.cos(a), top - 0.22 + k * 0.04, z - 0.14 * math.sin(a)), (x + 0.14 * math.cos(a), top - 0.17 + k * 0.04, z + 0.14 * math.sin(a)),
                      0.035, TAR, sides=5, rings=2, wobble=0.0)
        self.light(name, x, top + 0.18, z)

    def jar(self, m, x, y, z, r, h, mat):
        m.log((x, y, z), (x, y + h * 0.75, z), r, mat, sides=7, rings=2, wobble=0.0)
        m.log((x, y + h * 0.75, z), (x, y + h, z), r * 0.6, mat, sides=7, rings=2, wobble=0.0)

    def bunch(self, m, x, top, z):
        """A bunch of leaves hung by its stalks to dry."""
        rng = self.rng
        ln, w = rng.uniform(0.3, 0.42), rng.uniform(0.07, 0.11)

        def skew(c, mid=(x, z)):
            return [mid[0] + (c[0] - mid[0]) * 0.25, c[1], mid[1] + (c[2] - mid[1]) * 0.25] if c[1] > top - ln * 0.5 else c

        m.box((x - w, top - ln, z - w * 0.7), (x + w, top, z + w * 0.7), 1, ROPE, skew=skew, mode="stone")

    def cover(self, roof, peak, ridge, down, normal, r0, r1, slope, run_at=None, r_min=None, hole=None):
        """One roof slope: boards down the slope, then shingle courses. `ridge` coordinates run r0..r1 from `peak`.
        `run_at(r)` is the slope's plan run at r and `r_min(u)` the first r a shingle whose butt is at plan run u may
        stand at (both for a slope that dies into another roof); `hole(point)` leaves a shingle out."""
        rng = self.rng
        for ra, rb in roof.rows(r0, r1, 0.17):
            ln = slope if run_at is None else min(slope, run_at((ra + rb) * 0.5) / COS)
            if ln < 0.15:
                continue
            o = [peak[k] + down[k] * ln * 0.5 - normal[k] * 0.0125 + ridge[k] * (ra + rb) * 0.5 for k in range(3)]
            roof.framed(o, down, normal, ridge, (ln * 0.5, 0.0125, (rb - ra) * 0.5 - 0.002), 0, WOOD, skip=((1, 1),))
        exposure, shingle_len, thick = 0.33, 0.52, 0.022
        tilt = math.atan2(thick, exposure)
        ax = norm([down[k] * math.cos(tilt) + normal[k] * math.sin(tilt) for k in range(3)])
        ay = norm([normal[k] * math.cos(tilt) - down[k] * math.sin(tilt) for k in range(3)])
        courses = int((slope + 0.03) / exposure) + 1
        pale = [(rng.randrange(1, courses - 2), rng.uniform(r0 + 0.5, r1 - 1.6), rng.randrange(1, 3), rng.uniform(0.5, 1.1)) for _ in range(3)]
        for c in range(courses):
            butt = slope + 0.03 - c * exposure
            if butt < 0.12:
                break
            x = (r0 - 0.03 if r_min is None else max(r0 - 0.03, r_min(butt * COS))) + rng.uniform(0.0, 0.1)
            while x < r1 + 0.03:
                w = min(rng.uniform(0.17, MAX_BOARD), r1 + 0.03 - x)
                if w < 0.05:
                    break
                gap, roll = rng.uniform(0.003, 0.009), rng.random()
                at = [peak[k] + down[k] * (butt - shingle_len * 0.5) + ridge[k] * (x + w * 0.5) for k in range(3)]
                if roll > 0.006 and not (hole and hole(at)):
                    rag = rng.uniform(-0.03, 0.035) + (rng.uniform(0.03, 0.07) if roll < 0.03 else 0.0)
                    ln = min(shingle_len, butt + rag - 0.02)
                    mid = butt + rag - ln * 0.5
                    lift = rng.uniform(0.0, 0.006)
                    o = [peak[k] + down[k] * mid + normal[k] * (0.004 + lift + (ln * 0.5) * math.sin(tilt)) + ay[k] * thick * 0.5 + ridge[k] * (x + w * 0.5) for k in range(3)]
                    mat = PALE if any(pc <= c < pc + ph and px <= x < px + pw for pc, px, ph, pw in pale) or rng.random() < 0.012 else SHINGLE
                    sk = rng.uniform(-0.012, 0.012)
                    ends = [(sk if (i >> 2) & 1 else -sk) if i & 1 else 0.0 for i in range(8)]
                    roof.framed(o, ax, ay, ridge, (ln * 0.5, thick * 0.5, (w - gap) * 0.5), 0, mat, ends, skip=((1, 0), (0, 0)))
                x += w

    # -- the house ---------------------------------------------------------------------------------
    def house(self):
        x0, x1, z0, z1 = HOUSE
        self.piece("House", x0, z0, base=FLOOR)
        frame, floor, roof, furn, iron, hearth, cloth, props = (self.m(n) for n in ("Frame", "Floor", "Roof", "Furniture", "Iron", "Hearth", "Cloth", "Props"))
        rng = self.rng
        door = (0.0, DOOR_H)
        win = (1.5, 2.2)   # above the dais
        self.wall("Wall_South", True, z0, -1, x0, x1, (48.0, 50.0, 52.0))
        self.wall("Wall_North", True, z1, 1, x0, x1, (49.0, 51.4),
                  [(WINDOWS[0][0], WINDOWS[0][1]) + win, (DOOR_NORTH[0], DOOR_NORTH[1], BOX_Y - FLOOR, BOX_Y - FLOOR + DOOR_H), (WINDOWS[1][0], WINDOWS[1][1]) + win])
        self.wall("Wall_West", False, x0, -1, z0, z1, (), [(DOOR_WEST[0], DOOR_WEST[1]) + door], gable=True, no_sill=CELLAR_PASSAGE)
        self.wall("Wall_East", False, x1, 1, z0, z1, (11.4,), [(DOOR_EAST[0], DOOR_EAST[1]) + door], gable=True)
        self.wall("Partition", False, PARTITION + POST * 0.5, 1, z0 + POST, z1 - POST, (10.4, 12.0), [(PARTITION_DOOR[0], PARTITION_DOOR[1]) + door], sill=False)
        for x in (48.0, PARTITION, 52.6):   # tie beams
            frame.box((x - 0.08, WALL_TOP - 0.16, z0 + POST), (x + 0.08, WALL_TOP - 0.01, z1 - POST), 2, FRAME)
        # floor: whole (the gang corner's cellar under the hall has no way up into it)
        for a, b in floor.rows(z0 + POST, z1 - POST, 0.16):
            for q0, q1 in floor.pieces(x0 + POST, x1 - POST, 2.2, 3.8):
                floor.box((q0 + 0.002, FLOOR - 0.045, a + 0.002), (q1 - 0.002, FLOOR - rng.uniform(0.0, 0.004), b - 0.002), 0, WOOD, skip=((1, 0),))
        self.walk("Floor_Walk", ((x0 + x1) * 0.5, FLOOR - 0.1, (z0 + z1) * 0.5), (x1 - x0 - 0.1, 0.2, z1 - z0 - 0.1))
        # the dais: the north end of both rooms stands at the box's height, over the pit's rim rocks; steps up in the hall
        inner = z1 - POST - BOARD
        for a, b in floor.rows(DAIS_Z, inner, 0.16):
            for q0, q1 in floor.pieces(x0 + POST, x1 - POST, 2.2, 3.8):
                floor.box((q0 + 0.002, BOX_Y - 0.045, a + 0.002), (q1 - 0.002, BOX_Y - rng.uniform(0.0, 0.004), b - 0.002), 0, WOOD)
        floor.box((x0 + POST, FLOOR - 0.02, DAIS_Z - 0.03), (x1 - POST, BOX_Y - 0.045, DAIS_Z), 0, WOOD)   # its front
        floor.box((DOOR_NORTH[0], BOX_Y - 0.045, inner - 0.01), (DOOR_NORTH[1], BOX_Y, z1 + 0.02), 0, WOOD)   # the threshold
        self.solid("Dais", (x0 + POST, FLOOR, DAIS_Z - 0.03), (x1 - POST, BOX_Y, z1 - POST))
        self.walk("Dais_Walk", ((x0 + x1) * 0.5, BOX_Y - 0.1, (DAIS_Z + z1) * 0.5), (x1 - x0 - 0.1, 0.2, z1 - DAIS_Z))
        self.stair("DoorSteps_Walk", DAIS_STEPS[0], DAIS_STEPS[1], DAIS_Z - 0.03, BOX_Y, 4, (BOX_Y - FLOOR) / 4.0, 0.26, 2, -1)
        # roof: boards, rafters, shingles; the ridge runs along x
        length = (x1 - x0) + GABLE_OVER * 2.0
        mid_x = (x0 + x1) * 0.5
        peak_y = roof_y(RIDGE_Z)
        ridge = (1.0, 0.0, 0.0)
        half = (z1 - z0) * 0.5
        slope = (half + EAVE) / COS
        for side in (-1, 1):
            down, normal = (0.0, -SIN, side * COS), (0.0, COS, side * SIN)
            peak = (mid_x, peak_y, RIDGE_Z)
            self.cover(roof, peak, ridge, down, normal, -length * 0.5, length * 0.5, slope,
                       hole=lambda q: CHIMNEY[0] - 0.02 < q[0] < CHIMNEY[1] + 0.02 and CHIMNEY[2] - 0.1 < q[2] < CHIMNEY[3] + 0.1)
            n = 9
            for i in range(n):
                x = -(x1 - x0) * 0.5 + POST * 0.5 + i * ((x1 - x0) - POST) / (n - 1)
                o = [peak[k] + down[k] * (slope * 0.5 - 0.05) - normal[k] * 0.09 + ridge[k] * x for k in range(3)]
                frame.framed(o, down, normal, ridge, (slope * 0.5 - 0.05, 0.065, 0.045), 0, FRAME)
            for e in (-1, 1):   # barge boards
                o = [peak[k] + down[k] * (slope * 0.5 - 0.02) - normal[k] * 0.05 + ridge[k] * e * (length * 0.5 + 0.016) for k in range(3)]
                roof.framed(o, down, normal, ridge, (slope * 0.5 + 0.02, 0.09, 0.016), 0, FRAME)
            self.turned("Roof_%s" % ("South" if side < 0 else "North"), (mid_x, WALL_TOP + half * TAN * 0.5, RIDGE_Z + side * half * 0.5),
                        (length, 0.2, half / COS + 0.75), (side * math.degrees(PITCH), 0.0, 0.0))
        frame.box((x0 - GABLE_OVER + 0.05, peak_y - 0.28, RIDGE_Z - 0.06), (x1 + GABLE_OVER - 0.05, peak_y - 0.1, RIDGE_Z + 0.06), 0, FRAME)
        for side in (-1, 1):
            down, normal = (0.0, -SIN, side * COS), (0.0, COS, side * SIN)
            for xa, xb in roof.pieces(-length * 0.5 - 0.04, length * 0.5 + 0.04, 2.6, 3.8):
                o = [mid_x + (xa + xb) * 0.5, peak_y + down[1] * 0.085 + normal[1] * (0.062 + (0.012 if side > 0 else 0.0)),
                     RIDGE_Z + down[2] * 0.085 + normal[2] * 0.062]
                roof.framed(o, ridge, normal, down, ((xb - xa) * 0.5 - 0.004, 0.012, 0.1), 0, FRAME)
        self.anchor("ridgeWorldY", peak_y + 0.1)
        # hearth against the partition, on the hall side
        hx0, hx1, hz0, hz1 = HEARTH
        bench = FLOOR + 0.36
        self.masonry(hearth, (hx0, FLOOR - 0.02, hz0), (hx1, bench, hz1))
        for a, b in ((hz0, hz0 + 0.28), (hz1 - 0.28, hz1)):
            self.masonry(hearth, (hx0 + 0.2, bench, a), (hx1, FLOOR + 1.36, b))
        self.masonry(hearth, (hx1 - 0.16, bench, hz0 + 0.28), (hx1, FLOOR + 1.36, hz1 - 0.28))
        frame.box((hx0 + 0.12, FLOOR + 1.36, hz0 - 0.06), (hx0 + 0.32, FLOOR + 1.52, hz1 + 0.06), 2, FRAME)
        c0, c1, cz0, cz1 = CHIMNEY
        lo_y, hi_y = FLOOR + 1.52, FLOOR + 2.3
        corners, local = [], []
        for i in range(8):
            up = (i >> 1) & 1
            x = (c1 if i & 1 else c0) if up else (hx1 if i & 1 else hx0 + 0.18)
            z = (cz1 if (i >> 2) & 1 else cz0) if up else (hz1 if (i >> 2) & 1 else hz0)
            y = hi_y if up else lo_y
            corners.append([x, y, z])
            local.append([x - (hx0 + hx1) * 0.5, y - (lo_y + hi_y) * 0.5, z - (hz0 + hz1) * 0.5])
        hearth.hexa(corners, local, 0, RUBBLE, mode="stone")
        self.masonry(hearth, (c0, hi_y, cz0), (c1, CHIMNEY_TOP, cz1))
        self.solid("Hearth", (hx0, FLOOR, hz0), (hx1, FLOOR + 1.52, hz1), block=0.1)
        self.solid("Chimney", (c0, FLOOR + 1.52, cz0), (c1, CHIMNEY_TOP, cz1))
        for k in range(3):
            a = rng.uniform(-0.4, 0.4)
            hearth.log((hx0 + 0.3, bench + 0.05 + k * 0.03, 11.2 - 0.25 + a * 0.2), (hx0 + 0.36, bench + 0.07 + k * 0.03, 11.2 + 0.25 + a * 0.2), 0.045, TAR, sides=5, rings=2, wobble=0.0)
        hz = (hz0 + hz1) * 0.5
        iron.box((hx0 + 0.36, FLOOR + 1.24, hz0 + 0.2), (hx0 + 0.385, FLOOR + 1.265, hz1 - 0.2), 2, IRON, mode="iron")
        iron.box((hx0 + 0.365, FLOOR + 0.95, hz - 0.008), (hx0 + 0.38, FLOOR + 1.24, hz + 0.008), 1, IRON, mode="iron")
        iron.log((hx0 + 0.37, FLOOR + 0.68, hz), (hx0 + 0.37, FLOOR + 0.95, hz), 0.14, IRON, sides=8, rings=2, wobble=0.0)   # the pot
        self.light("HearthFire", hx0 + 0.2, bench + 0.4, hz)
        self.anchor("chimneyTop", (c0 + c1) * 0.5, CHIMNEY_TOP, (cz0 + cz1) * 0.5)
        # the hall: table and benches, the surgeon's chair and its stand, two jar shelves
        tx, tz = 48.5, 10.9   # one bench, against the wall
        for a, b in furn.rows(tz - 0.4, tz + 0.4, 0.17):
            furn.box((tx - 0.9 + rng.uniform(-0.02, 0.02), FLOOR + 0.72, a + 0.003), (tx + 0.9, FLOOR + 0.78, b - 0.003), 0, WOOD)
        for sx in (-1, 1):
            furn.box((tx + sx * 0.7 - 0.04, FLOOR + 0.63, tz - 0.34), (tx + sx * 0.7 + 0.04, FLOOR + 0.72, tz + 0.34), 2, FRAME)
            for sz in (-1, 1):
                furn.box((tx + sx * 0.7 - 0.045, FLOOR, tz + sz * 0.3 - 0.045), (tx + sx * 0.7 + 0.045, FLOOR + 0.72, tz + sz * 0.3 + 0.045), 1, FRAME)
        self.solid("Table", (tx - 0.9, FLOOR, tz - 0.4), (tx + 0.9, FLOOR + 0.78, tz + 0.4), block=0.1)
        self.bench(furn, tx - 0.8, tx + 0.8, tz - 0.72 - 0.15, tz - 0.72 + 0.15, FLOOR + 0.44, feet=FLOOR, name="Bench_0")
        for i, (jx, jz, r, h, mat) in enumerate(((48.1, 10.8, 0.06, 0.2, TAR), (48.75, 11.05, 0.05, 0.15, PALE), (49.0, 10.75, 0.07, 0.12, RUBBLE))):
            self.jar(props, jx, FLOOR + 0.78, jz, r, h, mat)
        self.chair(furn, 47.6, 14.0, FLOOR, 180.0, "SurgeonsChair")   # under the north window
        furn.box((46.75, FLOOR + 0.7, 13.75), (47.1, FLOOR + 0.74, 14.3), 2, WOOD)   # the instrument stand
        for x in (46.79, 47.06):
            for z in (13.8, 14.25):
                furn.box((x - 0.025, FLOOR, z - 0.025), (x + 0.025, FLOOR + 0.7, z + 0.025), 1, FRAME)
        iron.box((46.82, FLOOR + 0.74, 13.85), (46.85, FLOOR + 0.75, 14.1), 2, IRON, mode="iron")
        iron.box((46.9, FLOOR + 0.74, 13.9), (46.94, FLOOR + 0.75, 14.2), 2, IRON, mode="iron")
        props.log((47.0, FLOOR + 0.74, 13.9), (47.0, FLOOR + 0.8, 13.9), 0.08, PALE, sides=8, rings=2, wobble=0.0)   # the basin
        self.solid("Stand", (46.75, FLOOR, 13.75), (47.1, FLOOR + 0.74, 14.3), block=0.05)
        sz0 = z0 + POST + BOARD
        for y in (FLOOR + 1.1, FLOOR + 1.55):
            furn.box((46.5, y, sz0), (47.9, y + 0.03, sz0 + 0.22), 0, WOOD)
            x = 46.58
            while x < 47.85:
                r = rng.uniform(0.04, 0.065)
                self.jar(props, x, y + 0.03, sz0 + 0.11, r, rng.uniform(0.12, 0.22), rng.choice((TAR, PALE, RUBBLE, FRAME)))
                x += r * 2.0 + rng.uniform(0.03, 0.12)
        for x in (46.52, 47.88):
            furn.box((x - 0.02, FLOOR + 0.95, sz0), (x + 0.02, FLOOR + 1.6, sz0 + 0.2), 1, FRAME)
        # the count room: bed, strongbox, small table, crate
        bx0, bx1, bz0, bz1 = 51.5, 53.5, sz0 + 0.03, sz0 + 1.03
        for a, b in furn.rows(bz0, bz1, 0.17):
            furn.box((bx0, FLOOR + 0.34, a + 0.003), (bx1, FLOOR + 0.38, b - 0.003), 0, WOOD)
        for x in (bx0 + 0.04, bx1 - 0.04):
            for z in (bz0 + 0.04, bz1 - 0.04):
                furn.box((x - 0.04, FLOOR, z - 0.04), (x + 0.04, FLOOR + (0.85 if x > 53.0 else 0.6), z + 0.04), 1, FRAME)
        furn.box((bx1 - 0.06, FLOOR + 0.45, bz0 + 0.08), (bx1 - 0.03, FLOOR + 0.8, bz1 - 0.08), 2, WOOD)
        cloth.framed(((bx0 + bx1) * 0.5 - 0.05, FLOOR + 0.45, (bz0 + bz1) * 0.5), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.9, 0.07, 0.44), 0, CLOTH, mode="stone", jitter=0.05)
        cloth.framed((bx1 - 0.28, FLOOR + 0.56, (bz0 + bz1) * 0.5), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.16, 0.06, 0.3), 0, CLOTH, mode="stone", jitter=0.12)
        self.solid("Bed", (bx0, FLOOR, bz0), (bx1, FLOOR + 0.5, bz1), block=0.1)
        sx, sz = 53.45, 11.6   # the strongbox: iron-bound
        furn.box((sx - 0.3, FLOOR, sz - 0.4), (sx + 0.3, FLOOR + 0.5, sz + 0.4), 2, FRAME)
        for z in (sz - 0.28, sz, sz + 0.28):
            iron.box((sx - 0.31, FLOOR, z - 0.025), (sx + 0.31, FLOOR + 0.51, z + 0.025), 0, IRON, mode="iron")
        iron.box((sx - 0.325, FLOOR + 0.3, sz - 0.05), (sx - 0.3, FLOOR + 0.42, sz + 0.05), 0, IRON, mode="iron")
        self.solid("Strongbox", (sx - 0.3, FLOOR, sz - 0.4), (sx + 0.3, FLOOR + 0.5, sz + 0.4), block=0.1)
        self.bench(furn, 51.35, 52.0, 12.0, 12.6, FLOOR + 0.72, feet=FLOOR, name="CountTable")
        for i in range(3):   # a few stacked coins' worth of tally sticks and a candle stub
            props.box((51.45 + i * 0.12, FLOOR + 0.72, 12.15), (51.5 + i * 0.12, FLOOR + 0.735, 12.45), 2, PALE)
        props.log((51.85, FLOOR + 0.72, 12.2), (51.85, FLOOR + 0.8, 12.2), 0.02, PALE, sides=5, rings=2, wobble=0.0)
        self.crate(furn, 52.7, FLOOR, 14.05, 0.6, 8.0)
        self.solid("Crate", (52.4, FLOOR, 13.75), (53.0, FLOOR + 0.5, 14.35), block=0.1)
        # boards closing the gap between the west gable and the inner palisade
        self.boards(self.m("Walls"), False, 9.25, z0, x0 + 0.05, WALL_TOP - 0.1, lambda z: self.g.at(x0, z) - 0.15)
        self.solid("PalisadeGap_West", (x0 - 0.05, FLOOR - 1.0, 9.2), (x0 + 0.15, WALL_TOP, z0))
        self.door = {"piece": "House", "position": self.local((x0 + POST * 0.5, FLOOR, DOOR_WEST[0] + 0.03)), "yaw": 270.0, "scaleY": 1.045,
                     "opening": [DOOR_WEST[0], DOOR_WEST[1], DOOR_H]}
        self.end()

    # -- the porch, its roof and screen, the gate and its steps ------------------------------------
    def porch(self):
        x0, x1, z0, z1 = PORCH
        sx0, sx1, sz0, sz1 = PORCH_STRIP
        gx0, gx1 = GATE_POSTS
        if abs(sx0 - x0) > 1e-6 or abs(sz0 - z1) > 1e-6 or abs(sz1 - LANDING[2]) > 1e-6 or abs(sx1 - (gx0 + 0.09)) > 1e-6:
            raise RuntimeError("the porch's strip must run from its west edge to the gate post's east face, from its north edge to the landing")
        lo_y, hi_y = PORCH_ROOF
        slope = (hi_y - lo_y) / (x1 - x0)
        self.piece("Porch", x0, z1, base=FLOOR)
        frame, walls, roof, doors, iron = (self.m(n) for n in ("Frame", "Walls", "Roof", "Doors", "Iron"))
        # the deck: its west posts stand in the den's back wall, the middle ones on the cellar passage's walls or the bank
        xs = (x0 + 0.15, 43.65, x1 - 0.12)
        self.platform("Porch_Walk", x0, x1, z0, z1, FLOOR, True, [(x, z) for x in xs for z in (z0 + 0.1, 12.2, z1 - 0.1)])
        self.platform("Porch_Walk_Strip", sx0, sx1, sz0, sz1, FLOOR, True, [(x, sz1 - 0.2) for x in (sx0 + 0.15, 43.65, sx1 - 0.12)])
        for z in (z0 + 0.1, 12.2, z1 - 0.1):
            frame.box((x0 + 0.02, FLOOR - 0.3, z - 0.07), (x0 + 0.16, lo_y - 0.02, z + 0.07), 1, FRAME)
        frame.box((x0 + 0.02, lo_y - 0.12, z0), (x0 + 0.16, lo_y, z1 - 0.03), 2, FRAME)
        self.lean_roof_x(roof, x0 - 0.05, x1 - 0.02, lo_y, hi_y, z0, z1 - 0.2, "Porch_Roof")
        # the screen on the south side (toward the palisade), from the ground up to the roof
        self.boards(walls, True, x0, x1, z0 + 0.03, lambda x: lo_y - 0.02 + (x - x0) * slope, lambda x: self.g.at(x, z0) - 0.15)
        low = min(self.g.at(x0 + (x1 - x0) * t / 8.0, z0) for t in range(9)) - 0.15   # the boards reach the ground: so does the box
        self.solid("Screen_South", (x0, low, z0 - 0.05), (x1, hi_y - 0.02, z0 + 0.12))
        # the skirt: on the west down into the den wall's top (the cellar's passage runs under the deck), on the strip's
        # north face down to the landing's deck
        self.boards(walls, False, z0, sz1, x0 + 0.03, FLOOR - 0.06, PORCH_SKIRT_FOOT)
        self.solid("Skirt_West", (x0, PORCH_SKIRT_FOOT, z0), (x0 + 0.1, FLOOR, sz1))
        # the strip's north side: one plank screen from the landing's deck to well over a jump from its cask and bench
        top, west = FLOOR + STRIP_SCREEN[0], sx0 - STRIP_SCREEN[1]
        self.boards(walls, True, west, sx1, sz1 - 0.03, top, LANDING_Y - 0.02)
        self.solid("Screen_North", (west, LANDING_Y, sz1 - 0.1), (sx1, top, sz1))
        frame.box((west, top - 0.12, sz1 - 0.12), (sx1, top, sz1 - 0.04), 0, FRAME)   # its top rail
        for x in (west + 0.06, sx0 + 0.04, (sx0 + sx1) * 0.5, sx1 - 0.12):
            frame.box((x - 0.05, FLOOR - 0.3, sz1 - 0.14), (x + 0.05, top, sz1 - 0.04), 1, FRAME)
        self.rail("Rail_West", (x0 + 0.08, z0 + 0.1), (x0 + 0.08, sz1 - 0.16), FLOOR)
        self.rail("Rail_Steps", (sx1 - 0.07, z1 + 0.12), (sx1 - 0.07, sz1 - 0.14), FLOOR)   # beside the gate's steps, north of its post
        # the gate: two posts and a lintel on the porch's north edge, the leaf standing open against the house wall
        for i, x in enumerate((gx0, gx1)):
            frame.box((x - 0.09, self.g.at(x, z1) - 0.4, z1 - 0.09), (x + 0.09, GATE_LINTEL + 0.2, z1 + 0.09), 1, FRAME)
            self.solid("GatePost_%d" % i, (x - 0.09, FLOOR - 1.0, z1 - 0.09), (x + 0.09, GATE_LINTEL, z1 + 0.09))
        frame.box((gx0 - 0.25, GATE_LINTEL, z1 - 0.1), (gx1 + 0.2, GATE_LINTEL + 0.2, z1 + 0.1), 0, FRAME)
        self.solid("GateLintel", (gx0, GATE_LINTEL, z1 - 0.1), (gx1, GATE_LINTEL + 0.25, z1 + 0.1))
        a = math.radians(6.0)
        self.leaf(doors, iron, (gx1 - 0.1, FLOOR + 0.03, z1 - 0.1), (-math.sin(a), 0.0, -math.cos(a)), (-math.cos(a), 0.0, math.sin(a)), gx1 - gx0 - 0.2, 2.0)
        self.turned("GateLeaf", (gx1 - 0.16, FLOOR + 1.0, z1 - 0.1 - (gx1 - gx0 - 0.2) * 0.5), (0.08, 2.0, gx1 - gx0 - 0.26), (0.0, 6.0, 0.0))
        iron.box((gx0 - 0.01, 5.5, z1 + 0.09), (gx0 + 0.01, 5.53, z1 + 0.34), 2, IRON, mode="iron")   # the lantern's bracket
        self.lantern("GateLantern", gx0, 5.45, z1 + 0.3, (0.0, 0.0, 1.0))
        rise = (FLOOR - LANDING_Y) / 4.0
        self.stair("GateSteps_Walk", gx0 + 0.09, gx1 - 0.09, z1 + 0.02, FLOOR, 4, rise, 0.26, 2, 1)
        self.anchor("gate", gx0, gx1, z1, GATE_LINTEL)
        self.end()

    # -- the landing and the stair from the square -------------------------------------------------
    def landing(self):
        x0, x1, z0, z1 = LANDING
        self.piece("Landing", x0, z0, base=LANDING_Y)
        props = self.m("Props")
        posts = [(x, z) for x in (x0 + 0.12, 42.0, 44.0, x1 - 0.12) for z in (z0 + 0.12, z1 - 0.12)]
        self.platform("Landing_Walk", x0, x1, z0, z1, LANDING_Y, False, posts)
        self.rail("Rail_South_W", (x0 + 0.06, z0 + 0.06), (PORCH_STRIP[0] - STRIP_SCREEN[1], z0 + 0.06), LANDING_Y)   # east of it, the porch strip's screen
        self.rail("Rail_West", (x0 + 0.06, z0 + 0.06), (x0 + 0.06, z1 - 0.06), LANDING_Y)
        self.rail("Rail_North", (STAIR[1] + 0.06, z1 - 0.06), (STAND_BACK[0], z1 - 0.06), LANDING_Y)
        self.rail("Rail_East", (x1 - 0.06, z0 + 0.06), (x1 - 0.06, z1 - 0.06), LANDING_Y)
        self.bench(props, 42.7, 43.9, z0 + 0.14, z0 + 0.46, LANDING_Y + 0.45, feet=LANDING_Y, name="DoormansBench")
        self.barrel(props, 42.2, z0 + 0.42, y=LANDING_Y, name="Cask")
        self.end()
        self.anchor("doorman", DOORMAN[0] - x0, 0.0, DOORMAN[1] - z0, DOORMAN[2])   # the landing's frame

        sx0, sx1, head, foot = STAIR
        self.piece("Stair", sx0, head, base=LANDING_Y)
        ground = min(self.g.at(sx0 + 0.3, foot), self.g.at(sx1 - 0.3, foot))
        steps = int(math.ceil((LANDING_Y - ground) / 0.2))
        rise, going = (LANDING_Y - ground) / steps, (foot - head) / steps
        self.stair("Stair_Walk", sx0, sx1, head, LANDING_Y, steps, rise, going, 2, 1)
        frame, rails = self.m("Frame"), self.m("Rails")
        for t in (0.35, 0.7):
            z, y = head + (foot - head) * t, LANDING_Y - (LANDING_Y - ground) * t
            for x in (sx0 + 0.06, sx1 - 0.06):
                self.post(frame, x, z, y - 0.25, 0.07)
        for i, x in enumerate((sx0 + 0.05, sx1 - 0.05)):
            for t in (0.0, 0.5, 1.0):
                z, y = head + (foot - head) * t, LANDING_Y - (LANDING_Y - ground) * t
                rails.box((x - 0.04, y - 0.4, z - 0.04), (x + 0.04, y + 0.98, z + 0.04), 1, FRAME)
            for h, r in ((0.94, 0.04), (0.5, 0.032)):
                rails.log((x, LANDING_Y + h, head), (x, ground + h, foot), r, FRAME, sides=6, rings=3, wobble=0.006)
            run = math.hypot(foot - head, LANDING_Y - ground)
            self.turned("StairRail_%d" % i, (x, (LANDING_Y + ground) * 0.5 + 0.5, (head + foot) * 0.5), (0.1, 1.0, run),
                        (math.degrees(math.atan2(LANDING_Y - ground, foot - head)), 0.0, 0.0))
        self.end()
        self.anchor("stairFoot", (sx0 + sx1) * 0.5, ground, foot)   # world
        self.anchor("stairSteps", steps, rise, going)

    # -- the public stand on the pit's west rim ----------------------------------------------------
    def stand(self):
        (fx0, fx1), (bx0, bx1), (z0, z1) = STAND_FRONT, STAND_BACK, STAND_Z
        self.piece("Stand", bx0, z0, base=LANDING_Y)
        zs = (z0 + 0.15, 20.25, 22.5, 24.75, z1 - 0.15)
        self.platform("Front_Walk", fx0, fx1, z0, z1, LANDING_Y, True, [(x, z) for x in (fx0 + 0.25, fx1 - 0.1) for z in zs])
        self.platform("Back_Walk", bx0, bx1 - 0.3, z0, z1, STAND_BACK_Y, True, [(x, z) for x in (bx0 + 0.1, bx1 - 0.4) for z in zs])
        deck = self.m("Deck")
        mid = (LANDING_Y + STAND_BACK_Y) * 0.5
        deck.box((bx1 - 0.3, mid - 0.05, z0), (bx1 + 0.02, mid, z1), 2, WOOD)   # the step between the tiers
        deck.box((bx1 - 0.32, LANDING_Y - 0.05, z0), (bx1 - 0.29, STAND_BACK_Y - 0.05, z1), 2, WOOD)
        deck.box((bx1, LANDING_Y - 0.05, z0), (bx1 + 0.03, mid - 0.05, z1), 2, WOOD)
        self.walk("Step_Walk", (bx1 - 0.14, mid - 0.1, (z0 + z1) * 0.5), (0.32, 0.2, z1 - z0))
        self.rail("Rail_Pit", (fx1 - 0.06, z0), (fx1 - 0.06, z1 - 0.06), LANDING_Y)
        self.rail("Rail_North_Front", (fx0, z1 - 0.06), (fx1 - 0.06, z1 - 0.06), LANDING_Y)
        self.rail("Rail_North_Back", (bx0 + 0.06, z1 - 0.06), (bx1, z1 - 0.06), STAND_BACK_Y)
        self.rail("Rail_Back", (bx0 + 0.06, z0 + 0.06), (bx0 + 0.06, z1 - 0.06), STAND_BACK_Y)
        self.rail("Rail_South_Back", (bx0 + 0.06, z0 + 0.06), (bx1 - 0.35, z0 + 0.06), STAND_BACK_Y, height=0.9)
        self.end()
        self.anchor("stand", bx0, fx1, z0, z1, LANDING_Y, STAND_BACK_Y)   # world

    # -- the box over the pit ----------------------------------------------------------------------
    def box(self):
        x0, x1, z0, z1 = BOX
        self.piece("Box", x0, z0, base=BOX_Y)
        frame, deck, roof, furn, iron, props = (self.m(n) for n in ("Frame", "Deck", "Roof", "Furniture", "Iron", "Props"))
        self.deck(deck, x0, x1, z0, z1, True, top=BOX_Y)
        under = BOX_Y - PLANK
        for z in (z0 + 0.15, 16.6, 17.8, z1 - 0.1):
            frame.box((x0 + 0.03, under - 0.16, z - 0.07), (x1 - 0.03, under, z + 0.07), 0, FRAME)
        for x in (x0 + 0.2, 52.0, x1 - 0.2):   # joists out over the pit, and a brace each down to the rock
            frame.box((x - 0.08, under - 0.34, z0 - 0.3), (x + 0.08, under - 0.16, z1), 2, FRAME)
            foot_z = 17.0
            foot_y = min(self.rk(x, foot_z), under - 1.0) - 0.5
            frame.beam((x, under - 0.3, z1 - 0.25), (x, foot_y, foot_z), 0.14, 0.14, FRAME, extend=0.1)
            if under - 0.34 - self.rk(x, z0 + 0.3) > 0.1:
                frame.log((x, self.rk(x, z0 + 0.3) - 0.3, z0 + 0.3), (x, under - 0.34, z0 + 0.3), 0.09, FRAME, sides=7, rings=2, wobble=0.0)
        self.walk("Box_Walk", ((x0 + x1) * 0.5, BOX_Y - 0.1, (z0 + z1) * 0.5), (x1 - x0, 0.2, z1 - z0))
        # steps down to the garden, off the east side
        g0, g1 = GARDEN_STEPS
        ground = self.g.at(x1 + 0.9, (g0 + g1) * 0.5)
        self.stair("GardenSteps_Walk", g0, g1, x1, BOX_Y, 3, (BOX_Y - ground) / 3.0, 0.3, 0, 1)
        # the roof: a gable on two plates, its ridge running back into the house's north slope
        plate, north = WING_PLATE, z1 + 0.3
        for i, (x, z) in enumerate(((x0 + 0.1, z0 + 0.1), (x1 - 0.1, z0 + 0.1), (x0 + 0.1, z1 - 0.1), (x1 - 0.1, z1 - 0.1))):
            frame.box((x - 0.07, BOX_Y - 0.3, z - 0.07), (x + 0.07, plate - 0.14, z + 0.07), 1, FRAME)
            self.solid("RoofPost_%d" % i, (x - 0.07, BOX_Y, z - 0.07), (x + 0.07, plate, z + 0.07))
        for x in (x0 + 0.1, x1 - 0.1):
            frame.box((x - 0.07, plate - 0.14, HOUSE[3]), (x + 0.07, plate, north - 0.05), 2, FRAME)
        frame.box((x0 + 0.03, plate - 0.15, z1 - 0.17), (x1 - 0.03, plate - 0.01, z1 - 0.03), 0, FRAME)   # the tie at the open gable
        frame.box((WING_X - 0.06, plate - 0.01, z1 - 0.16), (WING_X + 0.06, WING_PEAK - 0.26, z1 - 0.04), 1, FRAME)   # its king post
        frame.box((WING_X - 0.06, WING_PEAK - 0.28, VALLEY_Z - 0.1), (WING_X + 0.06, WING_PEAK - 0.1, north - 0.05), 2, FRAME)   # the ridge beam
        half = (x1 - x0) * 0.5
        run = half + WING_EAVE
        slope = run / COS
        ridge, peak = (0.0, 0.0, 1.0), (WING_X, WING_PEAK, 0.0)
        for side in (-1, 1):
            down, normal = (side * COS, -SIN, 0.0), (side * SIN, COS, 0.0)
            self.cover(roof, peak, ridge, down, normal, VALLEY_Z, north, slope,
                       run_at=lambda z: run if z >= MAIN_EAVE_Z else max(0.0, z - VALLEY_Z),
                       r_min=lambda u: min(VALLEY_Z + u, MAIN_EAVE_Z))
            z = z1 - 0.1
            while z > HOUSE[3] + 0.3:   # rafters, from the open gable back to the house wall
                o = [peak[k] + down[k] * (slope * 0.5 - 0.05) - normal[k] * 0.09 + ridge[k] * z for k in range(3)]
                frame.framed(o, down, normal, ridge, (slope * 0.5 - 0.05, 0.065, 0.045), 0, FRAME)
                z -= 0.82
            o = [peak[k] + down[k] * (slope * 0.5 - 0.02) - normal[k] * 0.05 + ridge[k] * (north + 0.016) for k in range(3)]
            roof.framed(o, down, normal, ridge, (slope * 0.5 + 0.02, 0.09, 0.016), 0, FRAME)   # barge board
            for za, zb in roof.pieces(VALLEY_Z - 0.1, north + 0.04, 2.6, 3.8):   # ridge cap
                o = [WING_X + down[0] * 0.085 + normal[0] * 0.062, WING_PEAK + down[1] * 0.085 + normal[1] * (0.062 + (0.012 if side > 0 else 0.0)), (za + zb) * 0.5]
                roof.framed(o, ridge, normal, down, ((zb - za) * 0.5 - 0.004, 0.012, 0.1), 0, FRAME)
            self.turned("Roof_%s" % ("West" if side < 0 else "East"), (WING_X + side * run * 0.5, WING_PEAK - run * TAN * 0.5, (HOUSE[3] + north) * 0.5),
                        (slope, 0.2, north - HOUSE[3]), (0.0, 0.0, -side * math.degrees(PITCH)))
        self.rail("Rail_North", (x0 + 0.06, z1 - 0.06), (x1 - 0.06, z1 - 0.06), BOX_Y)
        self.rail("Rail_West", (x0 + 0.06, z0 + 0.06), (x0 + 0.06, z1 - 0.06), BOX_Y)
        self.rail("Rail_East", (x1 - 0.06, g1 + 0.06), (x1 - 0.06, z1 - 0.06), BOX_Y)
        self.rail("Rail_South_E", (HOUSE[1] + 0.02, z0 + 0.06), (x1 - 0.06, z0 + 0.06), BOX_Y)
        # the boss's chair, a bench along the west rail, the announcer's triangle, two fire baskets outside the rail
        self.chair(furn, 52.0, 16.55, BOX_Y, 0.0, "BossChair", tall=True)
        self.bench(furn, x0 + 0.2, x0 + 0.55, 16.2, 18.2, BOX_Y + 0.45, feet=BOX_Y, name="Bench")
        tx, tz, ty = 53.05, z1 - 0.12, 6.0
        frame.box((tx - 0.03, ty + 0.3, tz - 0.03), (tx + 0.03, WING_PLATE - 0.14, tz + 0.03), 1, FRAME)
        s = 0.2
        pts = ((tx - s, ty - s * 0.6, tz), (tx + s, ty - s * 0.6, tz), (tx, ty + s * 1.1, tz))
        for a, b in zip(pts, pts[1:] + pts[:1]):
            iron.beam(a, b, 0.018, 0.018, IRON, up=(0.0, 0.0, 1.0))
        iron.box((tx - 0.004, ty + s * 1.1, tz - 0.004), (tx + 0.004, ty + 0.32, tz + 0.004), 1, IRON, mode="iron")
        for name, x in (("FireBasket_West", x0 - 0.2), ("FireBasket_East", x1 + 0.2)):
            frame.box((x - 0.04 if x < x0 else x1 - 0.1, BOX_Y - 0.2, z1 - 0.01), (x0 + 0.1 if x < x0 else x + 0.04, BOX_Y - 0.1, z1 + 0.09), 0, FRAME)
            self.fire_basket(name, x, z1 + 0.05, BOX_Y - 0.2, 5.7)
        self.end()
        self.anchor("box", x0, x1, z0, z1, BOX_Y)   # world

    # -- the drying shed on the east gable ---------------------------------------------------------
    def shed(self):
        x0, x1, z0, z1 = SHED
        self.piece("DryingShed", x0, z0)
        frame, walls, roof, props, cloth, herbs = (self.m(n) for n in ("Frame", "Walls", "Roof", "Props", "Cloth", "Herbs"))
        hi, lo = 6.25, 5.75
        for i, z in enumerate((z0 + 0.1, 12.2, z1 - 0.1)):
            self.post(frame, x1 - 0.1, z, lo - 0.02, 0.08)
            self.solid("Post_%d" % i, (x1 - 0.18, self.g.at(x1, z), z - 0.08), (x1 - 0.02, lo, z + 0.08))
        frame.log((x1 - 0.1, lo + 0.03, z0 - 0.1), (x1 - 0.1, lo + 0.03, z1 + 0.1), 0.065, FRAME, sides=6, rings=3)
        frame.box((x0 + 0.02, hi - 0.06, z0), (x0 + 0.1, hi + 0.06, z1), 2, FRAME)
        self.lean_roof_x(roof, x1 + 0.05, x0 + 0.04, lo + 0.1, hi + 0.08, z0, z1, "Shed_Roof")
        rise = (hi - lo) / (x1 - x0)
        self.boards(walls, True, x0, x1, z0 + 0.02, lambda x: hi - (x - x0) * rise + 0.02, lambda x: self.g.at(x, z0) - 0.12)   # the south end, toward the palisade
        self.solid("Wall_South", (x0, 3.5, z0 - 0.05), (x1, hi, z0 + 0.12))
        self.boards(walls, False, FENCE[2] - 0.05, z0, x1 - 0.03, lo, lambda z: self.g.at(x1, z) - 0.12)   # closes the slot behind the shed
        self.solid("Wall_Return", (x1 - 0.1, 3.5, FENCE[2] - 0.05), (x1 + 0.05, lo, z0))
        for i, x in enumerate((x0 + 0.55, x0 + 1.15, x0 + 1.75)):   # drying poles with hung bunches
            y = 5.5 + (0.06 if i == 0 else 0.0)
            herbs.log((x, y, z0 + 0.05), (x, y, z1 - 0.3), 0.028, FRAME, sides=5, rings=3, wobble=0.004)   # with the bunches: left out of the bake (head height)
            z = z0 + 0.4
            while z < z1 - 0.6:
                if not (i == 0 and DOOR_EAST[0] - 0.3 < z < DOOR_EAST[1] + 0.3):
                    self.bunch(herbs, x, y - 0.03, z)
                z += self.rng.uniform(0.2, 0.42)
        self.bench(props, x0 + 0.12, x0 + 0.72, 10.1, 11.9, self.g.at(x0 + 0.4, 11.0) + 0.85, name="WorkBench")
        top = self.g.at(x0 + 0.4, 11.0) + 0.85
        props.box((x0 + 0.2, top, 10.4), (x0 + 0.5, top + 0.02, 10.9), 2, PALE)   # the cutting board
        props.log((x0 + 0.45, top, 11.3), (x0 + 0.45, top + 0.1, 11.3), 0.09, RUBBLE, sides=8, rings=2, wobble=0.0)   # the mortar
        props.log((x0 + 0.47, top + 0.06, 11.32), (x0 + 0.55, top + 0.22, 11.4), 0.018, FRAME, sides=5, rings=2, wobble=0.0)
        props.log((x0 + 0.3, top, 11.7), (x0 + 0.3, top + 0.09, 11.7), 0.022, PALE, sides=5, rings=2, wobble=0.0)   # the candle
        self.light("ShedCandle", x0 + 0.3, top + 0.2, 11.7)
        for i, (x, z, yaw, flat) in enumerate(((55.5, 10.35, 20.0, False), (55.85, 10.5, -30.0, False), (55.6, 10.9, 70.0, True))):
            self.sack(cloth, x, self.g.at(x, z), z, yaw, flat)
        self.solid("Sacks", (55.3, self.g.at(55.6, 10.6), 10.2), (56.0, self.g.at(55.6, 10.6) + 0.5, 11.1), block=0.1)
        self.end()
        self.anchor("shed", x0, x1, z0, z1, lo)   # world

    # -- the garden --------------------------------------------------------------------------------
    def garden(self):
        rng = self.rng
        for name, x0, x1, z0, z1, kind in BEDS:
            cx, cz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
            self.piece(name, cx, cz)
            g = self._o[1]
            low = min(self.g.at(x, z) for x in (x0, x1) for z in (z0, z1)) - 0.12
            m, earth = self.m("Props"), self.m("Earth")
            top = g + BED_TOP
            for z in (z0, z1):
                for q0, q1 in m.pieces(x0 - 0.02, x1 + 0.02, 1.6, 2.6):
                    m.box((q0, low, z - 0.025), (q1, top + rng.uniform(-0.02, 0.01), z + 0.025), 0, WOOD)
            for x in (x0, x1):
                for q0, q1 in m.pieces(z0, z1, 1.6, 2.6):
                    m.box((x - 0.025, low, q0), (x + 0.025, top + rng.uniform(-0.02, 0.01), q1), 2, WOOD)
            for x in (x0, cx, x1) if x1 - x0 > 2.0 else (x0, x1):
                for z in (z0, cz, z1) if z1 - z0 > 2.0 else (z0, z1):
                    if x in (x0, x1) or z in (z0, z1):
                        m.box((x - 0.045, low - 0.2, z - 0.045), (x + 0.045, top + 0.05, z + 0.045), 1, FRAME)
            earth.box((x0 + 0.02, low, z0 + 0.02), (x1 - 0.02, top - 0.06, z1 - 0.02), 0, EARTH, mode="stone", skip=((1, 0),))
            self.solid("Bed", (x0, low, z0), (x1, top, z1), block=0.05)
            along_x = (x1 - x0) >= (z1 - z0)
            la, lb = (x0, x1) if along_x else (z0, z1)
            ca, cb = (z0, z1) if along_x else (x0, x1)
            count = 6 if kind == "herb" else 8
            for i in range(count):
                a = la + (lb - la) * (i + 0.5) / count + rng.uniform(-0.05, 0.05)
                c = ca + (cb - ca) * (0.3 if i % 2 else 0.7) + rng.uniform(-0.04, 0.04)
                x, z = (a, c) if along_x else (c, a)
                if kind == "herb":
                    self.herbs.append({"piece": name, "position": self.local((x, top - 0.06, z)), "yaw": round(rng.uniform(0.0, 360.0), 1)})
                else:
                    self.good(rng.choice(("SM_Plant_03", "SM_Plant_03", "SM_Plant_01")), x, top - 0.08, z, rng.uniform(0.0, 360.0), round(rng.uniform(0.75, 0.95), 2))
            self.end()

        fx0, fx1, fz = FENCE
        self.piece("GardenFence", fx0, fz)
        m = self.m("Props")
        x = fx0
        while x < fx1:
            r = rng.uniform(0.035, 0.05)
            g = self.g.at(x, fz)
            lean = rng.uniform(-0.03, 0.03)
            m.log((x, g - 0.3, fz), (x + lean, g + 1.3 + rng.uniform(-0.12, 0.08), fz + rng.uniform(-0.02, 0.02)), r, FRAME, sides=5, rings=2, wobble=0.0)
            x += r * 2.0 + rng.uniform(0.05, 0.1)
        for h in (0.45, 1.0):
            m.log((fx0 - 0.05, self.g.at(fx0, fz) + h, fz + 0.05), (fx1 + 0.05, self.g.at(fx1, fz) + h, fz + 0.05), 0.03, FRAME, sides=5, rings=4, wobble=0.008)
        self.solid("Fence", (fx0, self.g.at(fx0, fz) - 0.3, fz - 0.06), (fx1, self.g.at(fx0, fz) + 1.3, fz + 0.1), block=0.1)
        self.end()

        self.piece("GardenBench", *BENCH)
        bx, bz = BENCH
        self.bench(self.m("Props"), bx - 0.8, bx + 0.8, bz - 0.17, bz + 0.17, self._o[1] + 0.45, name="Bench")
        self.end()

        self.piece("RainBarrel", *RAIN_BARREL)
        m = self.m("Props")
        self.barrel(m, RAIN_BARREL[0], RAIN_BARREL[1], radius=0.36, height=0.98, name="RainBarrel")
        m.log((RAIN_BARREL[0], self._o[1] + 0.86, RAIN_BARREL[1]), (RAIN_BARREL[0], self._o[1] + 0.9, RAIN_BARREL[1]), 0.31, TAR, sides=10, rings=2, wobble=0.0)   # the water
        self.end()

        self.piece("Firewood", *FIREWOOD)
        m = self.m("Props")
        wx, wz = FIREWOOD
        x, top = wx - 0.9, -9.0
        while x < wx + 0.85:
            r = rng.uniform(0.055, 0.08)
            h = self.g.at(x, wz) - 0.02
            for _ in range(6 + rng.randrange(-1, 2)):
                rr = r * rng.uniform(0.85, 1.1)
                dz = rng.uniform(-0.04, 0.04)
                m.log((x + rr, h + rr, wz - 0.22 + dz), (x + rr, h + rr, wz + 0.22 + dz), rr, FRAME, sides=5, rings=2, wobble=0.0)
                h += rr * 1.75
            top = max(top, h)
            x += r * 2.0
        for sx in (-1, 1):
            m.log((wx + sx * 0.94, self.g.at(wx + sx * 0.94, wz) - 0.3, wz), (wx + sx * 0.95, top + 0.1, wz), 0.03, FRAME, sides=5, rings=2, wobble=0.0)
        self.solid("Firewood", (wx - 0.9, self._o[1] - 0.2, wz - 0.24), (wx + 0.9, top, wz + 0.24), block=0.15)
        self.end()

        mx, mz = MUSHROOMS
        self.piece("MushroomLogs", mx, mz)
        m = self.m("Props")
        for i, (dx, dz, yaw, ln, r) in enumerate(((-0.5, 0.25, 20.0, 1.7, 0.17), (0.35, -0.3, -35.0, 1.4, 0.14), (0.1, 0.75, 80.0, 1.2, 0.15))):
            a = math.radians(yaw)
            ends = [(mx + dx + s * ln * 0.5 * math.cos(a), mz + dz + s * ln * 0.5 * math.sin(a)) for s in (-1, 1)]
            pa, pb = [(e[0], self.g.at(*e) + r * 0.8, e[1]) for e in ends]
            m.log(pa, pb, r, TAR, sides=8, rings=4, wobble=0.012)
            for k in range(3):
                t = (k + 0.6) / 3.2
                p = [pa[j] + (pb[j] - pa[j]) * t for j in range(3)]
                self.good("SM_Mushroom_01d", p[0] + rng.uniform(-0.05, 0.05), p[1] + r * 0.75, p[2] + rng.uniform(-0.05, 0.05), rng.uniform(0.0, 360.0), round(rng.uniform(0.8, 1.3), 2))
            self.turned("Log_%d" % i, [(pa[j] + pb[j]) * 0.5 for j in range(3)], (ln, r * 2.0, r * 2.0),
                        (0.0, -yaw, math.degrees(math.atan2(pb[1] - pa[1], ln))))
        self.end()

    def build(self):
        self.house()
        self.porch()
        self.landing()
        self.stand()
        self.box()
        self.shed()
        self.garden()
        self.anchor("house", *HOUSE, FLOOR, WALL_TOP)
        self.anchor("porch", *PORCH)
        self.anchor("landing", *LANDING, LANDING_Y)


def main():
    out = os.path.dirname(_HERE)
    path = os.path.join(_HERE, "boss_compound_ground.json")
    site = Compound(Ground(path, "heights"), Ground(path, "solid"))
    site.build()

    name = "BossCompound"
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
    mats = materials()
    objects = [mesh.to_object(part, mats, col) for part, mesh in meshes.items()]
    export(objects, os.path.join(out, name + ".fbx"))
    triangles = {part: mesh.triangles() for part, mesh in meshes.items()}
    per_piece = {p["name"]: sum(triangles[m["object"]] for m in p["meshes"]) for p in site.pieces.values()}
    # the parts file goes out with the FBX, before anything else can fail: the two must never be a version apart
    parts = {"version": 1, "centre": list(CENTRE), "triangles": triangles, "total": sum(triangles.values()),
             "pieces": list(site.pieces.values()), "anchors": site.anchors, "herbs": site.herbs, "door": site.door,
             "restricted": [list(b) for b in RESTRICTED]}
    with open(os.path.join(out, name + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = name + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": per_piece, "total": parts["total"]}


if __name__ == "__main__":
    result = main()
    print("boss compound:", result)
