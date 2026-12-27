"""The huts of the camp's five districts: one model for every plot, each in its builders' way of building and state of repair.
One wood for all but the log huts (spec-camp-districts-lore-looks): Wretches' Corner misses planks, the Warren is pieced together,
Pitside is sound, the Washing Yard is mended, the East Court is logs and bark.

Run in Blender (5.x):  blender -b --factory-startup -P build_district_huts.py
Writes ../DistrictHuts.fbx (every hut round its own origin), ../DistrictHuts.json (parts, colliders and measures, read by
DistrictHutBuilder and the tests) and DistrictHuts.blend (the built objects only: this script is the source).

Frame of a hut: the prefab's Unity frame, as the worker hut's (Prefabs/World/Huts/CLAUDE.md): x right, y up, +z the front
doorway, origin at the floor's middle on the ground. What stands inside the camp's huts was placed for the old shell, so
the full-size huts keep its room (2.56 m between the boards), its doorway (local x 0 to 1.05, or mirrored, 2.14 m high)
and its rear opening; what differs is the way of building, the roof, the height and what is added in front or on top.
Mesh helpers, materials and export are the warehouse's (Camp/CLAUDE.md -> One wood, by construction). In Unity the wood
slots take the camp's common wood (the East Court's log huts their own), and a few parts a material by name (DistrictHutBuilder).
"""
import json
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "warehouse", "Source~", "build_warehouse.py"), run_name="warehouse_lib")
Mesh, norm, cross, materials, export = (_LIB[n] for n in ("Mesh", "norm", "cross", "materials", "export"))
WOOD, FRAME, ROPE, TAR, CLOTH = (_LIB[n] for n in ("WOOD", "FRAME", "ROPE", "TAR", "TARP"))

INSET = 0.22                # wall centre line to the boards' inner face
BOARD, POST = 0.035, 0.14
GROUND, FOOT = -0.1, -0.35  # boards and posts go into uneven ground
DOOR = (0.0, 1.05, 2.14)
WINDOW = (-0.45, 0.4, 1.05, 1.95)
TIGHT = 0.09                # eave overhang on a packed plot: no further out than the old roofs
LOG = 0.105
NOT_WALKABLE = ("Roof", "Odd", "Bark", "Awning", "Plinth", "Logs")
IGNORED = ("Patch", "Goods", "Rag")


class _Meshes(dict):
    def __init__(self, rng):
        super().__init__()
        self.rng = rng

    def __missing__(self, key):
        self[key] = Mesh(self.rng)
        return self[key]


def r3(v):
    return [round(c, 4) for c in v]


class Hut:
    """One hut. `half`: wall centre lines (x, z). `lift`: height of its floor over the ground."""

    def __init__(self, name, district, seed, half=(1.5, 1.5), mirrored=False, door=DOOR, window=WINDOW, lift=0.0, lean=0.0):
        self.name, self.district, self.rng = name, district, random.Random(seed)
        self.hx, self.hz = half
        self.mirrored, self.lift, self.lean = mirrored, lift, lean
        self.door = (-door[1], -door[0], door[2]) if mirrored else door
        self.window = window
        self.parts = _Meshes(self.rng)
        self.walk, self.colliders, self.blocks, self.ladders = [], [], [], []
        self.under = None               # height of the roof boards' underside over (x, z)
        self.eave = 2.5
        self.roof_reach = [0.0, 0.0]
        # the state of repair; all of it off draws nothing from the random row, so a sound hut keeps its shape
        self.odd = 0.0                  # share of boards of another tree: paler (part Odd) or darker
        self.odd_dark = 0.5             # of those, how many are the darker ones
        self.missing = 0.0              # share of wall boards with a piece gone
        self.keep = []                  # (wall, a0, a1, y0, y1) left whole: a painted mark hangs there
        self.roof_holes = {}            # roof plane's name to (s0, s1, r0, r1), fractions down the slope and along it
        self.rafters = 0
        self.sag = 0.0                  # how far the ridge hangs through in its middle
        self.ridge = "z"
        self.posts = []                 # (x, z) of the squared posts that stand on the ground

    # -- parts file --------------------------------------------------------------------------------
    @staticmethod
    def _box(name, lo, hi, euler):
        return {"name": name, "centre": r3([(lo[i] + hi[i]) * 0.5 for i in range(3)]), "size": r3([abs(hi[i] - lo[i]) for i in range(3)]), "euler": r3(euler)}

    def solid(self, name, lo, hi, euler=(0.0, 0.0, 0.0)):
        self.colliders.append(self._box(name, lo, hi, euler))

    def closed(self, name, lo, hi):
        self.blocks.append(self._box(name, lo, hi, (0.0, 0.0, 0.0)))

    # -- walls -------------------------------------------------------------------------------------
    def frame_of(self, wall):
        """(half run, half depth, to_point(along, y, out)) of a wall; `out` counts from the hut's middle."""
        if wall in ("front", "rear"):
            s = 1.0 if wall == "front" else -1.0
            return self.hx, self.hz, lambda a, y, d: (a, y, s * d)
        s = 1.0 if wall == "right" else -1.0
        return self.hz, self.hx, lambda a, y, d: (s * d, y, a)

    def top_at(self, p):
        return self.under(p[0], p[2]) - 0.004

    def plank(self, part, to, a0, a1, y0, y1, d0, d1, grain, mat, sag=0.0):
        """A board of a wall, a0..a1 along it; y1 None: cut to the roof's underside."""
        lo, hi = to(a0, y0, d0), to(a1, 99.0 if y1 is None else y1, d1)

        def skew(c):
            return [c[0], self.top_at(c) - sag, c[2]] if c[1] > 50.0 else c
        self.parts[part].box(lo, hi, grain, mat, skew=skew if y1 is None else None)

    def clear(self, a0, a1, holes):
        """The part of a0..a1 no hole takes."""
        out, a = [], a0
        for h0, h1 in sorted(holes):
            if h0 > a + 0.02:
                out.append((a, min(h0, a1)))
            a = max(a, h1)
        if a1 - a > 0.02:
            out.append((a, a1))
        return out

    def boarded(self, wall, holes=(), upright=False, y0=None, eave=None, gaps=0.0, battens=False, ragged=0.0):
        """Boards of one wall, inside the posts. `upright`: boards from the ground to the roof; else laid level up to
        `eave` and upright over it. `holes`: (from, to, sill, head)."""
        rng = self.rng
        run, depth, to = self.frame_of(wall)
        ends = wall in ("front", "rear")
        grain = 0 if ends else 2
        inner = depth - INSET
        a = run - INSET if ends else run - INSET + BOARD          # the side boards close the corner outside the end boards
        y0 = self.lift + GROUND if y0 is None else y0
        eave = self.lift + self.eave if eave is None else eave
        if upright:
            for a0, a1 in self.parts["Walls"].rows(-a, a, 0.14):
                if gaps and rng.random() < gaps and getattr(self, "_gap", None) != (wall, True) and not self.kept(wall, (a0 + a1) * 0.5, 0.0, 9.0):
                    self._gap = (wall, True)
                    continue
                out = rng.uniform(0.0, 0.008)
                mid = (a0 + a1) * 0.5
                cut = [h for h in holes if h[0] < mid < h[1]]
                spans, y = [], y0 + rng.uniform(-ragged, 0.0)
                for h in sorted(cut, key=lambda q: q[2]):
                    if h[2] > y + 0.03:
                        spans.append((y, h[2]))
                    y = max(y, h[3])
                spans.append((y, None))
                part, mat = self.board()
                lost = self.lost(wall, mid) if not cut else None
                if lost:
                    spans = [(y, lost[0])] if lost[0] > y + 0.12 else []
                    if lost[1]:
                        spans.append((lost[1], None))
                for s0, s1 in spans:
                    self.plank(part, to, a0 + 0.002, a1 - 0.002, s0, s1, inner - 0.003 + out, inner + BOARD + out, 1, mat, sag=rng.uniform(0.0, ragged * 0.4))
                    if battens and s1 is None and not cut:
                        self.plank("Walls", to, a1 - 0.025, a1 + 0.025, y0, None, inner + BOARD, inner + BOARD + 0.025, 1, FRAME, sag=0.03)
            return
        cuts = sorted({y0, eave} | {min(eave, max(y0, h[2])) for h in holes} | {min(eave, h[3]) for h in holes})
        for ya, yb in zip(cuts, cuts[1:]):
            free = self.clear(-a, a, [(h[0], h[1]) for h in holes if h[2] < yb - 1e-4 and h[3] > ya + 1e-4])
            for r0, r1 in self.parts["Walls"].rows(ya, yb):
                if gaps and rng.random() < gaps:
                    continue
                part, mat = self.board()
                for s0, s1 in free:
                    out = rng.uniform(0.0, 0.007)
                    stick = 0.0 if ends else rng.uniform(0.0, 0.05)
                    lo, hi = s0 - (stick if s0 <= -a + 1e-4 else 0.0), s1 + (stick if s1 >= a - 1e-4 else 0.0)
                    self.parts[part].box(to(lo, r0, inner - 0.003 + out), to(hi, r1 - 0.003, inner + BOARD + out), grain, mat)
        rise = max(self.top_at(to(x, 0.0, inner)) for x in (-a, 0.0, a))
        if rise > eave + 0.03:
            above = [h for h in holes if h[3] > eave + 0.02]
            for a0, a1 in self.parts["Walls"].rows(-a, a, 0.14):
                if max(self.top_at(to(a0, 0.0, inner)), self.top_at(to(a1, 0.0, inner))) < eave + 0.02:
                    continue
                out = rng.uniform(0.0, 0.007)
                mid, y = (a0 + a1) * 0.5, eave - 0.03
                for h in above:
                    if h[0] < mid < h[1]:
                        if h[2] > y + 0.05:
                            self.plank("Walls", to, a0 + 0.002, a1 - 0.002, y, h[2], inner - 0.003 + out, inner + BOARD + out, 1, WOOD)
                        y = h[3]
                part, mat = self.board()
                self.plank(part, to, a0 + 0.002, a1 - 0.002, y, None, inner - 0.003 + out, inner + BOARD + out, 1, mat)

    def board(self):
        """Part and slot of the next board: most are the camp's common wood, some came from elsewhere."""
        if not self.odd or self.rng.random() >= self.odd:
            return "Walls", WOOD
        return ("Walls", FRAME) if self.rng.random() < self.odd_dark else ("Odd", WOOD)

    def kept(self, wall, a, lo, hi):
        """Whether a hole there would open under a painted mark."""
        return any(w == wall and a0 < a < a1 and lo < y1 and hi > y0 for w, a0, a1, y0, y1 in self.keep)

    def lost(self, wall, a):
        """(from, to) of the piece an upright board has lost, `to` None: up to the roof; or None. Never two boards side by side, never under a mark."""
        if not self.missing or self.rng.random() >= self.missing or (wall, True) == getattr(self, "_gap", None):
            self._gap = None
            return None
        lo, hi = self.rng.uniform(0.25, 1.0), self.rng.uniform(1.5, 2.15)
        if self.kept(wall, a, lo, hi):
            return None
        self._gap = (wall, True)
        return (lo, None) if self.rng.random() < 0.25 else (lo, hi)

    def face(self, wall):
        """(to, out, grain along the wall, outward unit vector) of a wall's boards from outside."""
        run, depth, to = self.frame_of(wall)
        a, b = to(0.0, 0.0, 0.0), to(0.0, 0.0, 1.0)
        return to, depth - INSET + BOARD, 0 if wall in ("front", "rear") else 2, [b[k] - a[k] for k in range(3)]

    def panel(self, wall, a0, a1, y0, y1, part="Odd", door=False):
        """Upright boards over a wall of level ones; `door`: an old door, its ledges and brace still on."""
        to, d, grain, out = self.face(wall)
        d += 0.012
        for b0, b1 in self.parts[part].rows(a0, a1):
            r = (0.0, 0.0) if door else (self.rng.uniform(-0.05, 0.08), self.rng.uniform(-0.12, 0.06))
            self.parts[part].box(to(b0 + 0.003, y0 + r[0], d), to(b1 - 0.003, y1 + r[1], d + 0.026), 1, WOOD)
        for y in (y0 + 0.22, y1 - 0.24):
            self.parts["Frame"].box(to(a0 + 0.03, y - 0.05, d + 0.026), to(a1 - 0.03, y + 0.05, d + 0.05), grain, FRAME)
        if door:
            self.parts["Frame"].beam(to(a0 + 0.08, y0 + 0.27, d + 0.036), to(a1 - 0.08, y1 - 0.3, d + 0.036), 0.09, 0.022, FRAME, up=out)

    def wattle(self, wall, a0, a1, y0, y1):
        """A woven panel where boards ran out."""
        to, d, grain, out = self.face(wall)
        n = max(3, round((a1 - a0) / 0.24))
        stakes = [a0 + (a1 - a0) * i / n for i in range(n + 1)]
        for a in stakes:
            self.parts["Frame"].log(to(a, y0 - 0.03, d + 0.035), to(a + self.rng.uniform(-0.01, 0.01), y1 + self.rng.uniform(0.0, 0.07), d + 0.035), 0.014, FRAME, sides=5, rings=2, wobble=0.0)
        y, k = y0, 0
        while y < y1:
            for i in range(n):              # over one stake, under the next
                s0, s1 = (1 if (i + k) % 2 else -1), (1 if (i + 1 + k) % 2 else -1)
                self.parts["Frame"].log(to(stakes[i] - 0.012, y, d + 0.035 + s0 * 0.018), to(stakes[i + 1] + 0.012, y + self.rng.uniform(-0.006, 0.006), d + 0.035 + s1 * 0.018), 0.016, FRAME if k % 5 else WOOD, sides=4, rings=2, wobble=0.0)
            y += 0.036
            k += 1

    def brace(self, wall, a, b, width=0.12):
        """A plank nailed slantwise over the posts; `a`, `b`: (along the wall, height)."""
        to, d, grain, out = self.face(wall)
        d += POST + 0.014
        self.parts["Frame"].beam(to(a[0], a[1], d), to(b[0], b[1], d), width, 0.026, WOOD, up=out)

    def rag(self, wall, a0, a1, y0, y1):
        """A torn cloth nailed over a hole by its upper corners."""
        to, d, grain, out = self.face(wall)
        rng, mesh, grid = self.rng, self.parts["Rag"], []
        rows, cols = 7, 8
        torn = [rng.uniform(-0.05, 0.24) for _ in range(cols)]
        for i in range(rows):
            t, row = i / (rows - 1), []
            for j in range(cols):
                u = j / (cols - 1)
                y = y1 - (y1 - y0) * t - 0.09 * (4 * u * (1 - u)) * (1 - t) + torn[j] * t
                fold = 0.022 * math.sin(u * 13.0 + t * 1.5) * (0.3 + 0.7 * t)
                row.append(to(a0 + (a1 - a0) * (u + (0.5 - u) * 0.12 * t), y, d + 0.045 + fold + 0.02 * t))
            grid.append(row)
        first, uv = len(mesh.faces), mesh.uvs
        mesh.sheet(grid, CLOTH)
        for k in range(first, len(mesh.faces)):     # the sheet maps from above; this one hangs
            uv[k] = [(mesh.verts[i][0] + mesh.verts[i][1], mesh.verts[i][2]) for i in mesh.faces[k]]
        for a in (a0 + 0.02, a1 - 0.02):
            self.parts["Frame"].box(to(a - 0.03, y1 - 0.05, d), to(a + 0.03, y1 + 0.04, d + 0.07), 1, FRAME)

    def feet(self, top):
        """Tar brushed on the lowest part of the posts."""
        h = POST * 0.5 + 0.004
        for x, z in self.posts:
            t = top + self.rng.uniform(-0.03, 0.03)
            self.parts["Feet"].box((x - h, FOOT, z - h), (x + h, t, z + h), 1, FRAME)

    def upright(self, x, z, top, size=POST, foot=FOOT):
        """A squared post; `top` None: to the roof."""
        h = size * 0.5
        if foot == FOOT and size == POST:
            self.posts.append((x, z))

        def skew(c):
            return [c[0], self.top_at(c), c[2]] if c[1] > 50.0 else c
        self.parts["Frame"].box((x - h, foot, z - h), (x + h, 99.0 if top is None else top, z + h), 1, FRAME, skew=skew)

    def timber(self, wall, holes=(), posts=(), plate=None, corners=True):
        """Posts, the plate and the frames of the openings of one wall, outside its boards."""
        run, depth, to = self.frame_of(wall)
        ends = wall in ("front", "rear")
        grain = 0 if ends else 2
        line = depth - INSET + BOARD
        mid = line + POST * 0.5
        plate = self.lift + self.eave if plate is None else plate
        side = run - INSET + BOARD + POST * 0.5
        at = list(posts)
        if ends and corners:
            at += [-side, side]
        for h in holes:
            at += [h[0] - POST * 0.5, h[1] + POST * 0.5]
        for a in at:
            p = to(a, 0.0, mid)
            self.upright(p[0], p[2], plate - POST * 0.9)
        self.parts["Frame"].box(to(-side - (0.0 if ends else 0.16), plate - POST, line), to(side + (0.0 if ends else 0.16), plate, line + POST), grain, FRAME)
        for h in holes:
            self.parts["Frame"].box(to(h[0] - POST - 0.05, h[3], line), to(h[1] + POST + 0.05, h[3] + 0.12, line + POST + 0.012), grain, FRAME)
            if h[2] > self.lift + 0.3:
                self.parts["Frame"].box(to(h[0], h[2] - 0.08, line - BOARD), to(h[1], h[2], line + 0.1), grain, FRAME)

    def wall_boxes(self, wall, holes=(), top=None):
        """Wall colliders, 0.2 m thick as the old shell's, open at the holes."""
        run, depth, to = self.frame_of(wall)
        d0, d1 = depth - 0.15, depth + 0.05
        top = self.lift + self.eave if top is None else top
        a = run if wall in ("front", "rear") else run + 0.05
        x = -a
        name = wall.capitalize()
        for h in sorted(holes):
            if h[0] - x > 0.02:
                self.solid(name, to(x, self.lift - 0.1, d0), to(h[0], top, d1))
            if h[2] > self.lift + 0.05:
                self.solid(name + "_Sill", to(h[0], self.lift - 0.1, d0), to(h[1], h[2], d1))
            if top - h[3] > 0.03:
                self.solid(name + "_Head", to(h[0], h[3], d0), to(h[1], top, d1))
            x = h[1]
        if a - x > 0.02:
            self.solid(name, to(x, self.lift - 0.1, d0), to(a, top, d1))

    def door_hole(self):
        return (self.door[0], self.door[1], self.lift - 1.0, self.lift + self.door[2])

    def window_hole(self):
        return None if self.window is None else (self.window[0], self.window[1], self.lift + self.window[2], self.lift + self.window[3])

    def sill(self):
        x0, x1, _ = self.door
        zi = self.hz - INSET
        self.parts["Frame"].box((x0, self.lift + GROUND, zi), (x1, self.lift + 0.08, zi + 0.14), 0, FRAME)

    def shutter(self, wall, hole, side=1):
        """A board shutter slid open along the wall beside its opening."""
        run, depth, to = self.frame_of(wall)
        w, d = hole[1] - hole[0], depth - INSET + BOARD + POST + 0.004
        a = hole[1] + 0.02 if side > 0 else hole[0] - 0.02 - w
        a = max(-run + 0.02, min(run - 0.02 - w, a))
        n = max(3, round(w / 0.18))
        for i in range(n):
            y = self.rng.uniform(-0.015, 0.015)
            self.parts["Walls"].box(to(a + w * i / n + 0.003, hole[2] + 0.01 + y, d), to(a + w * (i + 1) / n - 0.003, hole[3] - 0.01 + y, d + 0.022), 1, WOOD)
        for y in (hole[2] + 0.16, hole[3] - 0.16):
            self.parts["Frame"].box(to(a + 0.03, y - 0.04, d + 0.022), to(a + w - 0.03, y + 0.04, d + 0.045), 0 if wall in ("front", "rear") else 2, FRAME)

    # -- roofs -------------------------------------------------------------------------------------
    def plane(self, peak, down, along, slope, r0, r1, name, part="Roof", boards=True, barge=(True, True), purlins=(0.3, 0.72), poles=(0.3, 0.76),
              broken=0.1, gaps=0.2, solid=True, ragged=0.07):
        """One roof plane: `peak` its top edge's middle (boards' underside), `down` and `along` unit vectors, r0..r1 its run."""
        rng, roof, frame = self.rng, self.parts[part], self.parts["Frame"]
        normal = cross(down, along)
        if normal[1] < 0:
            normal = [-c for c in normal]
        at = lambda s, r, n: [peak[k] + down[k] * s + along[k] * r + normal[k] * n for k in range(3)]
        if boards:
            rows = roof.rows(r0, r1)
            for i, (a, b) in enumerate(rows):
                gap = rng.uniform(0.02, 0.035) if gaps and rng.random() < gaps and 0 < i < len(rows) - 1 else rng.uniform(0.002, 0.006)
                ln = slope + rng.uniform(-ragged, ragged) - (rng.uniform(0.12, 0.24) if rng.random() < broken else 0.0)
                rag = rng.uniform(-0.03, 0.03)
                w = b - a - gap
                lift = 0.015 + rng.uniform(0.0, 0.007)
                own, mat = self.board()
                mesh = roof if own == "Walls" else self.parts[own]
                pieces = [(0.0, ln)]
                for s0, s1, h0, h1 in self.roof_holes.get(name, ()):
                    if h0 < (a + w * 0.5 - r0) / (r1 - r0) < h1:
                        s0, s1 = slope * s0 + rng.uniform(-0.12, 0.12), slope * s1 + rng.uniform(-0.12, 0.12)
                        pieces = [q for p0, p1 in pieces for q in ((p0, min(p1, s0)), (max(p0, s1), p1)) if q[1] - q[0] > 0.1]
                for p0, p1 in pieces:
                    slip = rng.uniform(-0.05, 0.05) if len(pieces) > 1 or p1 < ln else rag
                    mesh.framed(at((p0 + p1) * 0.5 - 0.01, a + w * 0.5, lift), down, normal, along, ((p1 - p0) * 0.5, 0.015, w * 0.5), 0, mat,
                                ends=[(slip if (j >> 2) & 1 else -slip) if j & 1 else 0.0 for j in range(8)])
        for i in range(self.rafters if boards and part == "Roof" else 0):
            r = r0 + 0.25 + (r1 - r0 - 0.5) * i / max(1, self.rafters - 1)
            frame.log(at(0.05, r, -0.1), at(slope - 0.12, r + rng.uniform(-0.04, 0.04), -0.1), 0.032, FRAME, sides=6, rings=3, wobble=0.01)
        for t in purlins:
            frame.framed(at(slope * t, (r0 + r1) * 0.5, -0.035), along, down, normal, ((r1 - r0) * 0.5 - 0.06, 0.035, 0.034), 0, FRAME)
        for on, r, s in ((barge[0], r0, -1), (barge[1], r1, 1)):
            if on:
                roof.framed(at((slope + 0.05) * 0.5, r + s * 0.012, -0.03), down, normal, along, ((slope + 0.05) * 0.5, 0.075, 0.015), 0, FRAME)
        for t in poles:       # weight poles, lashed at both ends
            a, b = at(slope * t, r0 - (0.09 if barge[0] else 0.0), 0.075), at(slope * t, r1 + (0.09 if barge[1] else 0.0), 0.075)
            roof.log(a, b, 0.037, FRAME, sides=6, rings=5, wobble=0.012)
            for on, r in ((barge[0], r0 + 0.05), (barge[1], r1 - 0.05)):
                if on:
                    roof.framed(at(slope * t, r, 0.06), along, normal, down, (0.03, 0.06, 0.055), 0, ROPE)
        if solid:
            self.plane_box(name, at, down, along, slope, r0, r1)
        for r in (r0, r1):
            p = at(slope + ragged, r, 0.0)
            self.roof_reach = [max(self.roof_reach[0], abs(p[0])), max(self.roof_reach[1], abs(p[2]))]
        return at

    def plane_box(self, name, at, down, along, slope, r0, r1):
        mid = at(slope * 0.5, (r0 + r1) * 0.5, 0.03)
        deg = math.degrees(math.asin(max(-1.0, min(1.0, -down[1]))))
        if abs(down[0]) > abs(down[2]):
            half, euler = (slope * 0.5, 0.08, (r1 - r0) * 0.5), (0.0, 0.0, -deg if down[0] > 0 else deg)
        else:
            half, euler = ((r1 - r0) * 0.5, 0.08, slope * 0.5), (deg if down[2] > 0 else -deg, 0.0, 0.0)
        self.solid(name, [mid[i] - half[i] for i in range(3)], [mid[i] + half[i] for i in range(3)], euler)

    def gable(self, pitch, axis="z", eave_over=TIGHT, end_over=(TIGHT, TIGHT), base=None, ridge_log=True, cover=None, **kw):
        """A pitched roof with its ridge along `axis`. `end_over`: overhang at the ridge's -/+ end; None: flush, the next hut's roof goes on.
        `cover(at, side, slope, r0, r1)` lays something on each plane."""
        base = self.lift + self.eave if base is None else base
        tan, cos, sin = math.tan(math.radians(pitch)), math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
        across, run = (self.hx, self.hz) if axis == "z" else (self.hz, self.hx)
        self.ridge = axis
        self.set_gable(pitch, axis, base)
        eaves = eave_over if isinstance(eave_over, tuple) else (eave_over, eave_over)
        r0, r1 = -run - (end_over[0] or 0.0), run + (end_over[1] or 0.0)
        top = base + across * tan + 0.02
        along = (0.0, 0.0, 1.0) if axis == "z" else (1.0, 0.0, 0.0)
        for side, over in zip((-1, 1), eaves):
            down = (side * cos, -sin, 0.0) if axis == "z" else (0.0, -sin, side * cos)
            slope = (across + over) / cos
            at = self.plane((0.0, top, 0.0), down, along, slope, r0, r1, "Roof_A" if side < 0 else "Roof_B",
                            barge=(end_over[0] is not None, end_over[1] is not None), **kw)
            if cover:
                cover(at, side, slope, r0, r1)
        a, b = [0.0, top, 0.0], [0.0, top, 0.0]
        i = 2 if axis == "z" else 0
        a[i], b[i] = r0 + 0.02, r1 - 0.02
        self.parts["Frame"].beam([a[0], a[1] - 0.055, a[2]], [b[0], b[1] - 0.055, b[2]], 0.09, 0.09, FRAME)
        if ridge_log:
            a[i], b[i] = r0 - (0.08 if end_over[0] is not None else 0.0), r1 + (0.08 if end_over[1] is not None else 0.0)
            lift = 0.03 / cos + 0.035
            self.parts["Roof"].log([a[0], a[1] + lift, a[2]], [b[0], b[1] + lift, b[2]], 0.068, FRAME, sides=8, rings=6, wobble=0.012)
        return top

    def set_gable(self, pitch, axis="z", base=None):
        base = self.lift + self.eave if base is None else base
        tan, across = math.tan(math.radians(pitch)), self.hx if axis == "z" else self.hz
        self.under = (lambda x, z: base + (across - abs(x)) * tan + 0.02) if axis == "z" else (lambda x, z: base + (across - abs(z)) * tan + 0.02)

    def set_mono(self, low, high, axis, up):
        """One slope: heights over the wall lines; it rises toward `up` (-1 | 1) along `axis`."""
        half = self.hx if axis == "x" else self.hz
        k = (high - low) / (2.0 * half) * up
        mid = (high + low) * 0.5
        self.under = (lambda x, z: mid + x * k + 0.02) if axis == "x" else (lambda x, z: mid + z * k + 0.02)

    def mono(self, low, high, axis, up, over=(0.12, 0.16), end_over=TIGHT, cover=None, **kw):
        """`over`: overhang at the low and the high edge."""
        self.set_mono(low, high, axis, up)
        half, run = (self.hx, self.hz) if axis == "x" else (self.hz, self.hx)
        angle = math.atan((high - low) / (2.0 * half))
        cos, sin, tan = math.cos(angle), math.sin(angle), math.tan(angle)
        c = up * (half + over[1])
        top = high + over[1] * tan + 0.02
        peak = (c, top, 0.0) if axis == "x" else (0.0, top, c)
        down = (-up * cos, -sin, 0.0) if axis == "x" else (0.0, -sin, -up * cos)
        along = (0.0, 0.0, 1.0) if axis == "x" else (1.0, 0.0, 0.0)
        slope = (2.0 * half + over[0] + over[1]) / cos
        at = self.plane(peak, down, along, slope, -run - end_over, run + end_over, "Roof", purlins=(0.12, 0.5, 0.88), poles=kw.pop("poles", (0.2, 0.55, 0.85)), **kw)
        if cover:
            cover(at, 1, slope, -run - end_over, run + end_over)

    # -- things on a roof ----------------------------------------------------------------------------
    def mend(self, at, s0, s1, r0, r1):
        """Boards of another roof laid over a leak, two battens across them."""
        rng = self.rng
        down, normal, along = (norm([at(*d)[k] - at(0, 0, 0)[k] for k in range(3)]) for d in ((1, 0, 0), (0, 0, 1), (0, 1, 0)))
        for a, b in self.parts["Odd"].rows(r0, r1):
            p0, p1 = s0 + rng.uniform(-0.1, 0.08), s1 + rng.uniform(-0.08, 0.12)
            dark = rng.random() < 0.35
            self.parts["Roof" if dark else "Odd"].framed(at((p0 + p1) * 0.5, (a + b) * 0.5, 0.048 + rng.uniform(0.0, 0.01)), down, normal, along,
                                                         ((p1 - p0) * 0.5, 0.013, (b - a) * 0.5 - 0.004), 0, FRAME if dark else WOOD)
        for s in (s0 + 0.12, s1 - 0.12):
            self.parts["Frame"].framed(at(s, (r0 + r1) * 0.5, 0.078), along, normal, down, ((r1 - r0) * 0.5 + 0.05, 0.013, 0.03), 0, FRAME)

    def patch(self, at, s0, s1, r0, r1, lift=0.05):
        """A piece of sackcloth tied over a leak."""
        rng, grid = self.rng, []
        for i in range(6):
            row = []
            for j in range(6):
                s, r = s0 + (s1 - s0) * i / 5, r0 + (r1 - r0) * j / 5
                edge = i in (0, 5) or j in (0, 5)
                row.append(at(s + rng.uniform(-0.03, 0.03), r + rng.uniform(-0.03, 0.03), lift + (0.0 if edge else rng.uniform(0.005, 0.03))))
            grid.append(row)
        self.parts["Patch"].sheet(grid, CLOTH)
        for r in (r0 + 0.08, r1 - 0.08):       # two battens hold it
            self.parts["Roof"].framed(at((s0 + s1) * 0.5, r, lift + 0.04), norm([at(1, 0, 0)[k] - at(0, 0, 0)[k] for k in range(3)]),
                                      norm([at(0, 0, 1)[k] - at(0, 0, 0)[k] for k in range(3)]), norm([at(0, 1, 0)[k] - at(0, 0, 0)[k] for k in range(3)]),
                                      ((s1 - s0) * 0.5 + 0.04, 0.014, 0.025), 0, FRAME)

    def bark(self, at, side, slope, r0, r1):
        """Overlapping slabs of bark in three courses."""
        rng = self.rng
        down, normal, along = (norm([at(*d)[k] - at(0, 0, 0)[k] for k in range(3)]) for d in ((1, 0, 0), (0, 0, 1), (0, 1, 0)))
        for c in range(3):
            r = r0 - 0.03
            while r < r1:
                w = min(rng.uniform(0.22, 0.42), r1 + 0.04 - r)
                if w < 0.08:
                    break
                ln = slope / 3 + 0.14 + rng.uniform(-0.04, 0.05)
                mid = slope - c * slope / 3 - ln * 0.5 + rng.uniform(0.0, 0.06)
                self.parts["Bark"].framed(at(mid, r + w * 0.5, 0.05 + c * 0.016 + rng.uniform(0.0, 0.012)), down, normal, along, (ln * 0.5, 0.014, w * 0.5 + 0.01), 0, FRAME, jitter=0.05)
                r += w

    # -- log walls ---------------------------------------------------------------------------------
    def logged(self, wall, holes=(), top=None, course=0.198):
        """Round logs laid level, notched over each other at the corners, their ends out past them."""
        rng = self.rng
        run, depth, to = self.frame_of(wall)
        ends = wall in ("front", "rear")
        line = depth - INSET + LOG + 0.005
        y = LOG - 0.08 + (0.0 if ends else course * 0.5)
        while True:
            c = to(0.0, y, line)
            free = run - INSET + LOG + rng.uniform(0.2, 0.27)
            height = self.under(c[0], c[2])
            if ends and y + LOG * 0.8 > self.eave:                       # the gable: shorter logs under the slopes
                k = max(0.0, (self.under(0.0, c[2]) - y - LOG * 0.9) / max(1e-3, self.under(0.0, c[2]) - self.under(1.0, c[2])))
                if k < 0.18:
                    break
                free = min(free, k)
            elif not ends and y + LOG * 0.9 > self.under(to(0.0, 0.0, line + LOG)[0], 0.0):
                break
            for a0, a1 in self.clear(-free, free, [(h[0] - 0.02, h[1] + 0.02) for h in holes if h[2] < y + LOG * 0.6 and h[3] > y - LOG * 0.6]):
                self.parts["Logs"].log(to(a0, y, line), to(a1, y + rng.uniform(-0.006, 0.006), line), LOG * rng.uniform(0.98, 1.06), FRAME, sides=9, rings=4, wobble=0.008)
            y += course
        for h in holes:                                                   # squared jambs and head close the cut ends
            low = max(h[2], self.lift + FOOT)
            for a in (h[0] - 0.035, h[1] + 0.035):
                self.parts["Frame"].box(to(a - 0.035, low, line - LOG), to(a + 0.035, h[3] + 0.04, line + LOG + 0.02), 1, FRAME)
            self.parts["Frame"].box(to(h[0] - 0.12, h[3], line - LOG), to(h[1] + 0.12, h[3] + 0.1, line + LOG + 0.03), 0 if ends else 2, FRAME)
            if h[2] > 0.3:
                self.parts["Frame"].box(to(h[0] - 0.08, h[2] - 0.07, line - LOG), to(h[1] + 0.08, h[2], line + LOG + 0.04), 0 if ends else 2, FRAME)

    # -- additions ---------------------------------------------------------------------------------
    def floor(self, top=0.02):
        """Boards on the ground, for a hut whose plot falls away under its sides."""
        for a, b in self.parts["Floor"].rows(-self.hz + INSET - 0.02, self.hz - 0.06):
            self.parts["Floor"].box((-self.hx + INSET - 0.02, top - 0.05, a + 0.002), (self.hx - INSET + 0.02, top - self.rng.uniform(0.0, 0.004), b - 0.003), 0, WOOD)
        self.solid("Floor", (-self.hx + 0.1, top - 0.2, -self.hz + 0.1), (self.hx - 0.1, top, self.hz - 0.06))

    def ceiling(self, y):
        """Loft boards nobody walks on."""
        for a, b in self.parts["Walls"].rows(-self.hz + INSET - 0.02, self.hz - INSET + 0.02):
            self.parts["Walls"].box((-self.hx + INSET, y, a + 0.002), (self.hx - INSET, y + 0.03, b - 0.002), 0, WOOD)
        for z in (-self.hz * 0.45, self.hz * 0.45):
            self.parts["Frame"].box((-self.hx + INSET, y - 0.1, z - 0.05), (self.hx - INSET, y, z + 0.05), 0, FRAME)

    def awning(self, depth, high, low, x0, x1, cloth=False, posts=True):
        """A small roof over the front, on two posts."""
        z0 = self.hz - INSET + BOARD + 0.02
        z1 = self.hz + depth
        angle = math.atan((high - low) / (z1 - z0))
        down = (0.0, -math.sin(angle), math.cos(angle))
        slope = (z1 - z0) / math.cos(angle) + 0.12
        at = self.plane((0.0, high, z0), down, (1.0, 0.0, 0.0), slope, x0, x1, "Awning", part="Awning", purlins=(0.5,), poles=(0.6,) if not cloth else (),
                        barge=(True, True), broken=0.05)
        if cloth:
            self.patch(at, slope * 0.15, slope * 0.95, x0 + (x1 - x0) * 0.15, x0 + (x1 - x0) * 0.7)
        top = low - 0.03
        self.parts["Frame"].log((x0 - 0.06, top - 0.045, z1 - 0.06), (x1 + 0.06, top - 0.04, z1 - 0.06), 0.045, FRAME, sides=7, rings=4, wobble=0.008)
        for i, x in enumerate((x0 + 0.08, x1 - 0.08)):
            if posts:
                self.parts["Frame"].log((x, FOOT, z1 - 0.06), (x + self.rng.uniform(-0.015, 0.015), top - 0.06, z1 - 0.06), 0.055, FRAME, sides=8, rings=4, wobble=0.01)
                self.solid("AwningPost_%d" % i, (x - 0.06, -0.3, z1 - 0.12), (x + 0.06, top, z1))
            else:
                self.parts["Frame"].log((x, high - 0.75, z0 + 0.1), (x, low, z1 - 0.08), 0.032, FRAME, sides=6, rings=2, wobble=0.0)
            self.parts["Frame"].log((x, high - 0.05, z0 + 0.1), (x, low - 0.04, z1), 0.035, FRAME, sides=6, rings=2, wobble=0.0)
        self.roof_reach[1] = max(self.roof_reach[1], z1 + 0.12)

    def plinth(self, top=0.42):
        """Rubble laid round the wall's foot, open at the doorway."""
        rng, mesh = self.rng, self.parts["Plinth"]
        for wall in ("front", "rear", "left", "right"):
            run, depth, to = self.frame_of(wall)
            holes = [(self.door[0] - POST, self.door[1] + POST)] if wall == "front" else []
            for a0, a1 in self.clear(-run - 0.05, run + 0.05, holes):
                for c in range(3):
                    y, a = -0.12 + c * top / 2.6, a0
                    while a < a1 - 0.03:
                        w = min(rng.uniform(0.2, 0.42), a1 - a)
                        if a1 - a - w < 0.12:
                            w = a1 - a
                        p = to(a + w * 0.5, y + top / 5.2, depth + 0.0 - c * 0.018)
                        mesh.stone(p, (w + 0.02, top / 2.6 + 0.03, 0.22), yaw=(0.0 if wall in ("front", "rear") else math.pi * 0.5) + rng.uniform(-0.05, 0.05))
                        a += w

    def chimney(self, x, z, height):
        """A plank smoke stack through the roof, with a board cap on four legs."""
        r, y0 = 0.21, self.under(x, z) - 0.25
        top = self.under(0.0, z) + height
        m, f = self.parts["Roof"], self.parts["Frame"]
        for axis in (0, 1):
            for s in (-1, 1):
                for i in range(3):
                    a0, a1 = -r + 2 * r * i / 3 + 0.002, -r + 2 * r * (i + 1) / 3 - 0.002
                    lo, hi = ((x + a0, y0, z + s * r - 0.014), (x + a1, top, z + s * r + 0.014)) if axis else ((x + s * r - 0.014, y0, z + a0), (x + s * r + 0.014, top, z + a1))
                    m.box(lo, hi, 1, WOOD)
        for y in (top - 0.18, y0 + 0.75):
            for s in (-1, 1):
                f.box((x - r - 0.04, y, z + s * (r + 0.027) - 0.013), (x + r + 0.04, y + 0.06, z + s * (r + 0.027) + 0.013), 0, FRAME)
                f.box((x + s * (r + 0.027) - 0.013, y, z - r - 0.04), (x + s * (r + 0.027) + 0.013, y + 0.06, z + r + 0.04), 2, FRAME)
        for sx in (-1, 1):
            for sz in (-1, 1):
                f.box((x + sx * r - 0.02, top - 0.05, z + sz * r - 0.02), (x + sx * r + 0.02, top + 0.2, z + sz * r + 0.02), 1, FRAME)
        for i in range(3):
            m.box((x - r - 0.1, top + 0.2 + 0.012 * i, z - r - 0.1 + i * 0.21), (x + r + 0.1, top + 0.225 + 0.012 * i, z - r - 0.1 + (i + 1) * 0.21), 0, WOOD)
        self.solid("Chimney", (x - r, y0, z - r), (x + r, top + 0.2, z + r))

    def prop(self, wall, a, foot, top):
        """A pole set against a wall that would lean further without it."""
        run, depth, to = self.frame_of(wall)
        p, q = to(a, -0.25, foot), to(a + self.rng.uniform(-0.1, 0.1), top, depth - 0.02)
        self.parts["Frame"].log(p, q, 0.06, FRAME, sides=8, rings=5, wobble=0.014)
        self.solid("Prop", to(a - 0.07, -0.2, depth + (foot - depth) * 0.45), to(a + 0.07, top * 0.55, foot + 0.05))
        self.parts["Frame"].log(to(a, -0.2, foot + 0.06), to(a, 0.22, foot + 0.09), 0.045, FRAME, sides=6, rings=2, wobble=0.0)

    def standard(self, upright=False, window=True, gaps=0.0, battens=False, ragged=0.0, front_extra=(), posts=True, corners=True):
        """The four walls of a boarded hut with its doorway and rear opening."""
        door, win = self.door_hole(), self.window_hole() if window else None
        rear = [win] if win else []
        for wall, holes in (("front", [door] + list(front_extra)), ("rear", rear), ("left", []), ("right", [])):
            self.boarded(wall, holes, upright=upright, gaps=0.0 if wall == "front" else gaps, battens=battens, ragged=ragged)
            mid = [self.rng.uniform(-0.08, 0.08)] if wall in ("left", "right") and posts else []
            self.timber(wall, holes, mid, corners=corners)
            self.wall_boxes(wall, holes)
        self.sill()
        if win:
            self.shutter("rear", win, 1 if self.mirrored else -1)

    def finish(self):
        """Lets the ridge hang through and leans the finished hut, and gives its entry for the parts file."""
        if self.sag:
            for box in self.colliders:              # the boxes stay flat: at the mean height of the hanging boards
                if box["name"].startswith("Roof"):
                    box["centre"][1] = round(box["centre"][1] - self.sag / 3.0, 4)
            base = self.lift + self.eave
            high = max(self.under(0.0, 0.0), self.under(self.hx, 0.0), self.under(-self.hx, 0.0)) - base
            i, run = (1, self.hz) if self.ridge == "z" else (0, self.hx)
            for mesh in self.parts.values():        # Blender's z is up, its x and y are -x and -z
                mesh.verts = [(v[0], v[1], v[2] - self.sag * min(1.1, max(0.0, (v[2] - base) / high)) * max(0.0, 1.0 - (v[i] / run) ** 2)) for v in mesh.verts]
        if self.lean:
            k = self.lean
            for mesh in self.parts.values():        # Blender's x is -x
                mesh.verts = [(v[0] - k * max(0.0, v[2]), v[1], v[2]) for v in mesh.verts]
        listed = []
        for part, mesh in self.parts.items():
            if mesh.faces:
                listed.append({"object": self.name + "_" + part, "part": part, "nav": "notWalkable" if part in NOT_WALKABLE else "ignore" if part in IGNORED else "walk"})
        return {"name": self.name, "position": [0.0, 0.0, 0.0], "yaw": 0.0, "meshes": listed, "walk": self.walk, "colliders": self.colliders, "notWalkable": self.blocks,
                "lanterns": [], "lights": [], "goods": [], "ladders": self.ladders, "district": self.district, "half": [self.hx, self.hz], "eave": round(self.eave, 3), "lift": self.lift,
                "door": [round(self.door[0], 3), round(self.door[1], 3)], "mirrored": self.mirrored, "roofReach": [round(c, 2) for c in self.roof_reach],
                "top": round(max(-1e9, *(v[2] for m in self.parts.values() for v in m.verts)), 2)}


# --- The shapes -----------------------------------------------------------------------------------
def mends(hut, *spots):
    """`spots` as in `patches`, but mended with boards."""
    def cover(at, side, slope, r0, r1):
        for s, a, b, c, d in spots:
            if s == side:
                hut.mend(at, slope * a, slope * b, r0 + (r1 - r0) * c, r0 + (r1 - r0) * d)
    return cover


def patches(hut, *spots):
    """`spots`: (side, from down the slope, to, from along the ridge, to), as fractions of the plane."""
    def cover(at, side, slope, r0, r1):
        for s, a, b, c, d in spots:
            if s == side:
                hut.patch(at, slope * a, slope * b, r0 + (r1 - r0) * c, r0 + (r1 - r0) * d)
    return cover


def row(name, seed, join, half=(1.5, 1.5), mirrored=False, pitch=32.0, spots=(), door=DOOR, window=WINDOW, front=0.3, bench=False):
    """Half of a two-room hut: the ridge runs on into the next half at its `join` side (-1 | 1)."""
    h = Hut(name, "kettle-yard", seed, half, mirrored, door, window)
    h.odd, h.odd_dark = 0.08, 0.3
    h.set_gable(pitch, "x")
    h.standard()
    h.gable(pitch, "x", eave_over=(TIGHT, front), end_over=(None if join < 0 else TIGHT, None if join > 0 else TIGHT), cover=patches(h, *spots))
    return h


def porch(name, seed, half=(1.5, 1.5), mirrored=False, pitch=26.0, spots=(), door=DOOR, window=WINDOW, depth=1.05, cloth=True):
    h = Hut(name, "kettle-yard", seed, half, mirrored, door, window)
    h.odd, h.odd_dark = 0.08, 0.3
    h.set_gable(pitch)
    h.standard()
    h.gable(pitch, cover=patches(h, *spots), end_over=(TIGHT, 0.0))
    h.awning(depth, 2.62, 2.3, -h.hx + 0.02, h.hx - 0.02, cloth=cloth)
    return h


def loft(name, seed, half=(1.5, 1.5), mirrored=False, pitch=47.0, door=DOOR, window=WINDOW, spots=()):
    """A steep roof with a store under it: a hatch in the gable, a beam and a rope to haul sacks up."""
    h = Hut(name, "kettle-yard", seed, half, mirrored, door, window)
    h.odd, h.odd_dark = 0.08, 0.3
    h.set_gable(pitch)
    x = -0.05 if mirrored else 0.05
    hatch = (x - 0.38, x + 0.38, 2.72, 2.72 + min(0.85, h.hx * 0.55))
    h.standard(front_extra=())
    walls = h.parts["Walls"]
    # the gable's boards again, with the hatch: the plain ones are not drawn
    top = h.gable(pitch, end_over=(TIGHT, 0.16), cover=patches(h, *spots), poles=(0.24, 0.52, 0.8))
    h.ceiling(2.5)
    z = h.hz - INSET + BOARD
    f = h.parts["Frame"]
    # a hatch standing open: its frame, a dark board behind it, and the leaf turned back against the gable
    f.box((hatch[0], hatch[2], z + 0.004), (hatch[1], hatch[3], z + 0.012), 1, TAR)
    for a in (hatch[0] - 0.04, hatch[1] + 0.04):
        f.box((a - 0.04, hatch[2] - 0.06, z), (a + 0.04, hatch[3] + 0.06, z + 0.06), 1, FRAME)
    for y in (hatch[2] - 0.04, hatch[3] + 0.04):
        f.box((hatch[0] - 0.09, y - 0.04, z), (hatch[1] + 0.09, y + 0.04, z + 0.065), 0, FRAME)
    f.beam((0.0, top - 0.16, h.hz - 0.4), (0.0, top - 0.14, h.hz + 0.62), 0.1, 0.12, FRAME)
    rope = h.parts["Frame"]
    end = 2.75
    rope.log((0.02, top - 0.2, h.hz + 0.5), (0.03, end, h.hz + 0.5), 0.012, ROPE, sides=5, rings=3, wobble=0.006)
    rope.ring((0.03, end - 0.03, h.hz + 0.5), 0.05, 0.012, ROPE, segs=8, sides=4)
    return h


def slant(name, seed, mirrored=False):
    """One slope across the front: planks gone from the walls, the roof open over its rafters, a cloth over one leak."""
    h = Hut(name, "wretches-corner", seed, mirrored=mirrored)
    up = 1 if mirrored else -1              # the low side over the doorway's half
    h.eave = 2.36
    h.odd, h.missing, h.rafters, h.sag, h.ridge = 0.16, 0.27, 5, 0.13, "z"
    h.roof_holes = {"Roof": [(0.4, 0.74, 0.56, 0.8), (0.72, 1.2, 0.06, 0.2)]}
    h.set_mono(2.36, 3.15, "x", up)
    h.standard(upright=True, ragged=0.14, gaps=0.05)
    h.mono(2.36, 3.15, "x", up, over=(0.14, 0.12), broken=0.35, gaps=0.4, ragged=0.13, cover=patches(h, (1, 0.12, 0.42, 0.12, 0.45)))
    for wall, a, y, w in (("front", -0.75 if not mirrored else 0.75, 1.2, 0.5), ("rear", 0.9, 0.6, 0.4), ("left", 0.4, 1.5, 0.6), ("right", -0.5, 0.8, 0.55)):
        nailed(h, wall, a, y, w)
    h.rag("right", 0.25, 1.0, 0.75, 1.85)
    h.rag("left", -1.05, -0.45, 0.6, 1.6)
    return h


def nailed(h, wall, a, y, w):
    """Odd boards nailed over a hole."""
    run, depth, to = h.frame_of(wall)
    d = depth - INSET + BOARD + 0.01
    out = h.face(wall)[3]
    for i in range(3):
        t, tilt = h.rng.uniform(-0.05, 0.05), h.rng.uniform(-0.07, 0.07)
        y0 = y + 0.075 + i * h.rng.uniform(0.17, 0.24)
        h.parts["Odd" if i == 1 else "Walls"].beam(to(a - w * 0.5 + t, y0 - tilt, d + 0.011 + i * 0.004), to(a + w * 0.5 + t, y0 + tilt, d + 0.011 + i * 0.004), 0.14, 0.022, WOOD, up=out)


def prop(name, seed, mirrored=False):
    """A gabled hut that has begun to lean, held up by three poles on the side it leans to; its ridge hangs and its roof is open."""
    h = Hut(name, "wretches-corner", seed, mirrored=mirrored, lean=-0.035 if mirrored else 0.035)
    side, other = ("left", "right") if mirrored else ("right", "left")
    h.eave = 2.5
    h.odd, h.missing, h.rafters, h.sag = 0.16, 0.27, 5, 0.26
    h.keep = [(side, -1.45, -0.15, 0.9, 2.1)]                       # the district's mark
    h.roof_holes = {"Roof_B": [(0.22, 0.62, 0.3, 0.52), (0.8, 1.2, 0.72, 0.86)], "Roof_A": [(0.7, 1.2, 0.5, 0.62)]}
    h.set_gable(31.0)
    h.standard(upright=True, ragged=0.12, gaps=0.04)
    h.gable(31.0, eave_over=0.1, broken=0.35, gaps=0.4, ragged=0.13, cover=patches(h, (1, 0.45, 0.9, 0.55, 0.72)))
    for a, foot, top in ((-1.36, 2.35, 2.05), (0.1, 2.5, 2.25), (1.1, 2.3, 1.95)):      # clear of the mark
        h.prop(side, a, foot, top)
    nailed(h, "front", 0.72 if mirrored else -0.72, 1.35, 0.55)
    nailed(h, "rear", -0.85, 0.5, 0.45)
    nailed(h, other, 0.75, 1.1, 0.7)
    h.rag(other, -0.95, -0.2, 0.7, 1.8)
    return h


def upper_floor(h, lower, s):
    """The upper room's floor on four joists whose ends show over the front and the rear, with a hatch over a ladder. `s`: the hatch's side (-1 | 1),
    the door's. The ladder leans on the hatch's rear edge: climbed facing the rear, straight in from the door, stepped off onto the floor behind it."""
    f, w = h.parts["Frame"], h.parts["Floor"]
    top, in_x, in_z = lower + 0.16, h.hx - INSET, h.hz - INSET
    x0, x1, z0, z1 = 0.5, in_x, -0.1, 0.88                      # the hatch, on the right; mirrored by `s`
    span = lambda a, b: (min(s * a, s * b), max(s * a, s * b))
    for x in (-1.0, -0.35, 0.35, 1.0):
        for a, b in (((-h.hz - 0.1, z0 - 0.04), (z1 + 0.04, h.hz + 0.1)) if x == 1.0 else ((-h.hz - 0.1, h.hz + 0.1),)):
            f.box((s * x - 0.06, lower, a), (s * x + 0.06, lower + 0.13, b), 2, FRAME)
    for z in (z0 - 0.04, z1 + 0.04):                            # trimmers carry the cut joist
        a, b = span(0.41, in_x)
        f.box((a, lower, z - 0.04), (b, lower + 0.13, z + 0.04), 0, FRAME)
    for part, a, b in (("rear", -in_z, z0), ("hatch", z0, z1), ("front", z1, in_z)):
        lo, hi = span(-in_x, x0 if part == "hatch" else in_x)
        for r0, r1 in w.rows(a, b):
            w.box((lo, top - 0.03, r0 + 0.002), (hi, top - h.rng.uniform(0.0, 0.004), r1 - 0.002), 0, WOOD)
        h.solid("UpperFloor_" + part, (lo - (0.1 if lo < -1.0 else 0.0), lower, a - (0.1 if part == "rear" else 0.0)), (hi + (0.1 if hi > 1.0 else 0.0), top, b + (0.1 if part == "front" else 0.0)))
    h.ladders.append({"name": "Ladder", "position": [round(s * 0.88, 3), 0.0, z0], "yaw": 180.0, "height": round(top, 3), "half": 0.25})


def stack(name, seed, mirrored=False, shutter_side=1, pitch=30.0):
    """Two rooms one over the other, a ladder between them: the upper one has a shuttered window over the door and stands out a hand over the lower."""
    h = Hut(name, "warren", seed, mirrored=mirrored)
    h.odd = 0.34
    lower, upper = 2.5, 4.55
    h.set_gable(pitch, "z", upper)
    f = h.parts["Frame"]
    door, win = h.door_hole(), h.window_hole()
    hatch = (-0.9, -0.2, 3.25, 4.05) if not mirrored else (0.2, 0.9, 3.25, 4.05)
    for wall, holes in (("front", [door]), ("rear", [win]), ("left", []), ("right", [])):
        run, depth, to = h.frame_of(wall)
        ends = wall in ("front", "rear")
        open_too = [hatch] if wall == "front" else []
        h.boarded(wall, holes + open_too, eave=upper)
        h.timber(wall, holes, [0.0] if not ends else [], plate=lower + 0.12)
        side = run - INSET + BOARD + POST * 0.5
        for a in ((-side, side) if ends else (0.0,)):
            p = to(a, 0.0, depth - INSET + BOARD + POST * 0.5)
            h.upright(p[0], p[2], upper - 0.1, foot=lower)
        f.box(to(-side, upper - POST, depth - INSET + BOARD), to(side, upper, depth - INSET + BOARD + POST), 0 if ends else 2, FRAME)
        h.wall_boxes(wall, holes + open_too, top=upper)
    h.sill()
    h.shutter("rear", win, 1 if mirrored else -1)
    h.shutter("front", hatch, shutter_side)
    z = h.hz - INSET + BOARD
    for a in (hatch[0] - 0.035, hatch[1] + 0.035):
        f.box((a - 0.035, hatch[2] - 0.05, z), (a + 0.035, hatch[3] + 0.05, z + 0.07), 1, FRAME)
    f.box((hatch[0] - 0.1, hatch[2] - 0.09, z), (hatch[1] + 0.1, hatch[2], z + 0.12), 0, FRAME)
    upper_floor(h, lower, -1 if mirrored else 1)
    h.eave = lower
    h.gable(pitch, "z", base=upper, eave_over=0.16, end_over=(0.12, 0.16), broken=0.2, ragged=0.11, cover=mends(h, (-1, 0.3, 0.8, 0.15, 0.45), (1, 0.45, 0.95, 0.5, 0.85)))
    s = -1 if mirrored else 1
    h.panel("left", 0.12, 0.98, 0.12, 1.95, door=True)
    h.panel("right", -1.05, -0.2, 2.8, 4.1)
    h.wattle("left", *sorted((-1.1, -0.15)), 2.75, 4.05)
    h.panel("rear", *sorted((s * 0.55, s * 1.05)), 0.3, 1.9)
    for wall in ("left", "right"):
        h.brace(wall, (0.12, 2.72), (1.25, 4.4))
        h.brace(wall, (-1.25, 0.25), (-0.12, 2.35))
    h.brace("rear", (-1.25, 2.7), (1.25, 4.3))
    return h


def stilt(name, seed, mirrored=False, lift=0.55, pitch=30.0):
    """A boarded hut on posts, its floor over the wet, with three steps to the door."""
    h = Hut(name, "warren", seed, mirrored=mirrored, lift=lift)
    h.odd = 0.34
    h.set_gable(pitch)
    h.standard()
    h.gable(pitch, broken=0.2, ragged=0.11, cover=mends(h, (-1, 0.35, 0.9, 0.5, 0.85), (1, 0.2, 0.65, 0.1, 0.4)))
    h.wattle("left", 0.2, 1.1, lift + 0.95, lift + 1.95)
    h.panel("right", 0.15, 1.05, lift + 0.05, lift + 1.6)
    h.brace("right", (-1.25, lift + 0.15), (-0.12, lift + 2.25))
    h.brace("left", (-0.12, lift + 0.15), (-1.25, lift + 2.25))
    side = -1 if mirrored else 1                                     # beside the rear opening, off its shutter
    h.brace("rear", (side * 0.62, lift + 0.2), (side * 1.28, lift + 2.2))
    f, w = h.parts["Frame"], h.parts["Floor"]
    for a, b in w.rows(-h.hz + INSET - 0.02, h.hz - 0.04):       # the floor
        w.box((-h.hx + INSET - 0.02, lift - 0.04, a + 0.002), (h.hx - INSET + 0.02, lift, b - 0.003), 0, WOOD)
    for x in (-1.2, 0.0, 1.2):                                    # its joists, on posts of their own
        f.box((x - 0.06, lift - 0.17, -h.hz + 0.05), (x + 0.06, lift - 0.04, h.hz - 0.05), 2, FRAME)
    for x in (-1.3, 0.0, 1.3):
        for z in (-1.25, 0.0, 1.25):
            f.log((x, FOOT - 0.25, z), (x, lift - 0.15, z), 0.09, FRAME, sides=8, rings=3, wobble=0.008)
    for s in (-1, 1):                                             # braces under the sides
        f.log((s * 1.4, 0.02, -1.2), (s * 1.4, lift - 0.12, -0.1), 0.035, FRAME, sides=6, rings=2, wobble=0.0)
        f.log((s * 1.4, lift - 0.12, 0.1), (s * 1.4, 0.02, 1.2), 0.035, FRAME, sides=6, rings=2, wobble=0.0)
    h.solid("Floor", (-h.hx + 0.1, lift - 0.2, -h.hz + 0.1), (h.hx - 0.1, lift, h.hz - 0.02))
    x0, x1 = h.door[0] - 0.12, h.door[1] + 0.12
    steps, run = 3, 0.3
    zf = h.hz - 0.02
    for i in range(steps - 1):                                    # treads; the floor itself is the last step
        y = lift * (steps - 1 - i) / steps
        w.box((x0, y - 0.05, zf + run * i + 0.01), (x1, y, zf + run * (i + 1) + 0.03), 0, WOOD)
        for x in (x0 + 0.1, x1 - 0.1):
            f.log((x, FOOT - 0.2, zf + run * (i + 0.5)), (x, y - 0.04, zf + run * (i + 0.5)), 0.05, FRAME, sides=7, rings=2, wobble=0.0)
    # walked on a sloped box from the ground to the floor, crossing each tread at its middle
    a, b = (0.0, zf + run * (steps - 0.5)), (lift, zf - run * 0.5)
    ln = math.hypot(b[0] - a[0], b[1] - a[1])
    deg = math.degrees(math.atan2(lift, a[1] - b[1]))
    ny, nz = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    mid = ((a[0] + b[0]) * 0.5 - ny * 0.05, (a[1] + b[1]) * 0.5 - nz * 0.05)
    h.walk.append(h._box("Steps_Walk", ((x0, mid[0] - 0.05, mid[1] - ln * 0.5)), ((x1, mid[0] + 0.05, mid[1] + ln * 0.5)), (deg, 0.0, 0.0)))
    return h


def low(name, seed, mirrored=False, kind="mono", keep=()):
    """A low hut pieced together from what others left: one slope down to the back, or a flat gable. `keep`: walls that carry a mark."""
    h = Hut(name, "warren", seed, mirrored=mirrored)
    h.odd = 0.36
    if kind == "mono":
        h.eave = 2.2
        h.set_mono(2.2, 2.95, "z", 1)
        h.standard()
        h.mono(2.2, 2.95, "z", 1, over=(0.1, 0.24), broken=0.2, ragged=0.1, cover=mends(h, (1, 0.15, 0.5, 0.1, 0.4), (1, 0.6, 0.95, 0.5, 0.8)))
    else:
        h.eave = 2.38
        h.set_gable(20.0, "x")
        h.standard()
        h.gable(20.0, "x", eave_over=(0.1, 0.22), broken=0.2, ragged=0.1, cover=mends(h, (1, 0.25, 0.85, 0.12, 0.42), (-1, 0.3, 0.9, 0.5, 0.85)))
    if "right" not in keep:
        h.panel("right", 0.15, 1.0, 0.1, 1.75, door=True)
        h.brace("right", (-1.25, 1.95), (-0.12, 0.2))
    h.wattle("left", 0.15, 1.1, 0.75, 1.8)
    h.brace("left", (-1.25, 0.2), (-0.12, 1.95))
    if "front" not in keep:
        a = (0.2, 1.2) if mirrored else (-1.2, -0.2)
        h.brace("front", (a[0], 0.25), (a[1], 1.7))
    return h


def log_hut(name, seed, mirrored=False, pitch=30.0):
    """Round logs notched at the corners, a roof of bark slabs."""
    h = Hut(name, "east-court", seed, mirrored=mirrored)
    h.set_gable(pitch)
    door, win = h.door_hole(), h.window_hole()
    for wall, holes in (("front", [door]), ("rear", [win]), ("left", []), ("right", [])):
        h.logged(wall, holes)
        h.wall_boxes(wall, holes)
    h.sill()
    h.gable(pitch, end_over=(0.14, 0.2), cover=h.bark, poles=(0.3, 0.76))
    return h


def tar(name, seed, mirrored=False, pitch=43.0, chimney=(0.55, -0.75)):
    """The gang's best: tight boards with battens on a rubble foot, tarred post feet, a steep roof, a hood over the door, a plank smoke stack."""
    h = Hut(name, "pitside", seed, mirrored=mirrored)
    h.set_gable(pitch)
    h.standard(upright=True, battens=True)
    h.plinth()
    h.feet(0.56)
    h.gable(pitch, end_over=(TIGHT, 0.14), gaps=0.0, broken=0.0, ragged=0.02)
    h.awning(0.72, 2.66, 2.4, h.door[0] - 0.24, h.door[1] + 0.24, posts=False)
    if chimney:
        h.chimney(chimney[0], chimney[1], 0.45)
    return h


def shop(name, seed, mirrored=False):
    """The market hut: a serving hatch beside the doorway, its board propped up as a roof."""
    h = Hut(name, "pitside", seed, mirrored=mirrored)
    h.set_gable(27.0)
    hole = (-1.2, -0.17, 0.98, 2.02) if not mirrored else (0.17, 1.2, 0.98, 2.02)
    h.standard(upright=True, battens=True, front_extra=[hole])
    h.plinth(0.3)
    h.feet(0.48)
    h.gable(27.0, end_over=(TIGHT, 0.14), gaps=0.0, broken=0.0, ragged=0.03)
    z = h.hz - INSET + BOARD + POST
    f, w = h.parts["Frame"], h.parts["Awning"]
    for i in range(2):                                            # the counter board
        w.box((hole[0] - 0.1, hole[2] - 0.045, z - 0.2 + i * 0.19), (hole[1] + 0.1, hole[2], z - 0.02 + i * 0.19), 0, WOOD)
    n, reach, rise = 4, 0.62, 0.1
    d = norm((0.0, -rise, reach))
    up = (0.0, d[2], -d[1])
    for i in range(n):                                            # the leaf, propped up
        s = (i + 0.5) * 0.165
        w.framed(((hole[0] + hole[1]) * 0.5, hole[3] + 0.17 + d[1] * s, z + d[2] * s), (1.0, 0.0, 0.0), up, d, ((hole[1] - hole[0]) * 0.5 + 0.04, 0.014, 0.08), 0, WOOD)
    for x in (hole[0] + 0.12, hole[1] - 0.12):
        f.framed((x, hole[3] + 0.15 + d[1] * 0.33, z + d[2] * 0.33), d, up, (1.0, 0.0, 0.0), (0.32, 0.016, 0.03), 0, FRAME)
        f.log((x, hole[2] + 0.02, z + 0.1), (x, hole[3] + 0.1, z + 0.5), 0.02, FRAME, sides=5, rings=2, wobble=0.0)
    h.solid("Counter", (hole[0] - 0.1, hole[2] - 0.05, z - 0.1), (hole[1] + 0.1, hole[2], z + 0.17))
    return h


def low_tar(name, seed, mirrored=False):
    """Squat under the log wall: tight boards on a rubble foot, tarred post feet, a flat pitch with its eave to the front."""
    h = Hut(name, "pitside", seed, mirrored=mirrored)
    h.eave = 2.36
    h.set_gable(17.0, "x")
    h.standard(upright=True, battens=True)
    h.floor()
    h.plinth(0.28)
    h.feet(0.46)
    h.gable(17.0, "x", eave_over=(TIGHT, 0.3), gaps=0.0, broken=0.0, ragged=0.02)
    return h


SMALL_DOOR = (-0.5, 0.5, 2.14)


def huts():
    """One entry a plot: DistrictHutBuilder.Plots hangs these on the scene's huts."""
    return [
        row("Hut_Row_A", 201, 1, spots=((1, 0.25, 0.75, 0.1, 0.42),)), row("Hut_Row_B", 202, -1, mirrored=True, spots=((-1, 0.2, 0.7, 0.45, 0.8),)),
        row("Hut_Row_C", 203, 1, spots=((1, 0.3, 0.9, 0.5, 0.85),)), row("Hut_Row_D", 204, -1),
        row("Hut_RowSmall_A", 205, 1, (1.3, 1.35), door=(-0.35, 0.7, 2.14), window=None, pitch=30.0), row("Hut_RowSmall_B", 206, -1, (1.3, 1.35), door=(-0.35, 0.7, 2.14), mirrored=True, window=None, pitch=30.0, spots=((1, 0.2, 0.8, 0.3, 0.75),)),
        porch("Hut_Porch_A", 211, spots=((-1, 0.3, 0.8, 0.1, 0.5),)), porch("Hut_Porch_B", 212, mirrored=True, cloth=False, spots=((1, 0.25, 0.75, 0.4, 0.85), (-1, 0.5, 0.95, 0.55, 0.9))),
        porch("Hut_Porch_C", 213, spots=((1, 0.4, 0.9, 0.2, 0.6),), cloth=False), porch("Hut_PorchSmall", 214, (1.4, 1.3), door=(-0.3, 0.75, 2.14), window=None, depth=0.85),
        loft("Hut_Loft_A", 221, mirrored=True),
        loft("Hut_LoftSmall", 223, (1.3, 1.3), door=(-0.35, 0.7, 2.14), window=None, pitch=48.0),
        slant("Hut_Slant", 231), prop("Hut_Prop", 232, mirrored=True),
        stack("Hut_Stack_A", 241), stack("Hut_Stack_B", 242, mirrored=True, shutter_side=-1, pitch=34.0),
        stilt("Hut_Stilt_A", 243, mirrored=True), stilt("Hut_Stilt_B", 244, pitch=33.0),
        low("Hut_Low_A", 251, mirrored=True, kind="gable", keep=("right",)), low("Hut_Low_B", 253, mirrored=True, keep=("front",)),
        log_hut("Hut_Log_A", 261), log_hut("Hut_Log_B", 262, mirrored=True, pitch=33.0), log_hut("Hut_Log_C", 263, pitch=28.0),
        # built by the same hands outside the East Court: two for the timber workers in the Warren, one in the Washing Yard
        log_hut("Hut_Log_D", 264, pitch=29.0), log_hut("Hut_Log_E", 265, mirrored=True, pitch=31.0), log_hut("Hut_Log_F", 266, mirrored=True, pitch=33.0),
        tar("Hut_Tar_A", 271, mirrored=True), tar("Hut_Tar_B", 272, mirrored=True, pitch=46.0, chimney=(-0.6, 0.4)), shop("Hut_Shop", 273, mirrored=False), low_tar("Hut_LowTar", 274),
    ]


def main():
    out, name = os.path.dirname(_HERE), "DistrictHuts"
    built = huts()
    names = [h.name for h in built]
    if len(set(names)) != len(names):
        raise RuntimeError("two huts share a name")
    entries = [h.finish() for h in built]
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    objects, triangles = [], {}
    for h in built:
        for part, mesh in h.parts.items():
            if mesh.faces:
                objects.append(mesh.to_object(h.name + "_" + part, mats, col))
                triangles[h.name] = triangles.get(h.name, 0) + mesh.triangles()
    export(objects, os.path.join(out, name + ".fbx"))
    with open(os.path.join(out, name + ".json"), "w", newline="\n") as f:
        json.dump({"version": 1, "triangles": triangles, "total": sum(triangles.values()), "pieces": entries}, f, indent=1)
    bpy.data.libraries.write(os.path.join(_HERE, name + ".blend"), set(objects) | set(mats), fake_user=True)
    return triangles


if __name__ == "__main__":
    result = main()
    print("district huts:", len(result), "huts,", sum(result.values()), "triangles;", result)
