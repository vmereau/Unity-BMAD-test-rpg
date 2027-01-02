"""Area 1, the mountain pass: the ruins grown into the cliff across the gorge, piece by piece (spec-area-1-pass-ruins).

Run in Blender (5.x):  blender -b --factory-startup -P build_pass_ruins.py
Reads   docs/World/Areas/area-001/pass-ground.bin (Tools/World/pass_plan.py --export)
Writes  ../PassRuins.fbx, ../PassRuins.json (pieces with their meshes and far copies, trees, plants, lights, spots and the ways the check walks)
        and PassRuins.blend (the built objects only: this script is the source).
Check   check_pass_ruins.py; previews: view_pass_ruins.py.

A library user of the pass's own script (`../../Source~/build_mountain_pass.py`): same frame (the world's, the prefab's origin is the world's origin),
same `Solid` mesh per piece, same materials. The cliff and the roots are volumes: ruin_volumes.py.
The cliff runs from under the mountain's slope west of the broken ledge (x -737) to past the chamber over the gorge (x -640); the rooms stand on the level ground behind its front, y 60.
"""
import json
import math
import os
import runpy
import sys

import bpy
import numpy as np

_HERE = os.path.dirname(os.path.abspath(__file__))
_P = runpy.run_path(os.path.join(_HERE, "..", "..", "Source~", "build_mountain_pass.py"), run_name="pass_lib")
V = runpy.run_path(os.path.join(_HERE, "ruin_volumes.py"), run_name="ruin_volumes")
Frame, Mesh, way, export, _R = (_P[n] for n in ("Frame", "Mesh", "way", "export", "_R"))
ANCIENT, WORN, CRACKED, CUT, DARK, ROCK, FRESH, SOLID = (_P[n] for n in ("ANCIENT", "WORN", "CRACKED", "CUT", "DARK", "ROCK", "FRESH", "SOLID"))
MASONRY = _P["MASONRY"]
NAME = "PassRuins"
SLOTS = tuple(_P["SLOTS"]) + (("Ps_Bark", (0.5, 0.49, 0.45)),)
BARK = MASONRY + len(SLOTS) - 1
W = Frame(0.0, 0.0, (0.0, 1.0))                               # a = x, c = z
Y = 60.0

# --- Sizes ------------------------------------------------------------------------------------------
WALL = 68.3                # how high the cliff behind the broken ledge is sheer: the rib's crest (65.6 at the most) and a jump over it
DOORWAYS = (("gate", -674.0, 70.0, "z", 2.2, 3.0), ("west room", -679.0, 61.1, "x", 1.8, 2.5), ("corridor", -668.6, 62.1, "x", 2.2, 2.6), ("window room", -661.0, 62.1, "x", 2.2, 2.6),
            ("gorge room", -654.8, 71.0, "x", 1.8, 2.5))       # the middle of each, which way one goes through, its width and height: what the tests measure
LINE = ((-687.0, 69.5), (-655.0, 75.5))                       # the user's red line: the face of the front
FRONT = (5.0, 22.4)                                           # along it: the masonry (the rock covers its ends)
DOOR = (12.1, 14.3, 63.0)                                     # along it, from and to, and its head
NICHES = ((6.75, 7.95), (9.5, 10.7), (16.0, 17.2), (18.75, 19.95))
TOP_FRONT = 65.05
HALL = (-678.0, -668.0, 57.0, 68.0, 64.2)                     # x, x, z, z, ceiling
WEST = (-686.0, -680.0, 58.0, 64.0, 63.6)
CORRIDOR = (-668.9, -661.0, 61.0, 63.2, 63.3)
EAST = (-661.0, -655.5, 61.0, 72.0, 64.0)
CHAMBER = (-654.0, -650.2, 69.6, 74.9, 63.5)
CRACK = (-674.3, 62.3, 1.45, 1.35)                            # x, z, radius across, how much longer along z
WIN_E = (-659.15, -657.85, 61.5, 63.2)                        # x, x, sill, head
WIN_G = (-652.75, -651.45, 61.5, 63.2)
BACK = (-673.9, -672.1, 62.4)
SHARE = dict(Cliff=21000, CliffFar=7000, Door=15500, East=6200, Ledge=6200, HallRoots=9800)
TRUNK = {"Beech_Door": (-.15, -.25, .92), "Beech_East": (-.05, .05, .47), "Beech_Ledge": (.12, .02, .75)}      # the kit tree as it stands here: its middle from its foot, its radius 2 to 4 m up
TREES = (("Beech_Door", "Wood_OldBeech_A", -676.0, 68.3, 1.8, 200.0), ("Beech_East", "Wood_OldBeech_C", -657.2, 72.6, 1.4, 40.0), ("Beech_Ledge", "Wood_OldBeech_B", -688.6, 75.4, 1.6, 110.0))
NOT_WALKABLE = ("Rock", "Roots", "Trim", "Ceiling", "Rubble")


def room_box(r, grow=0.0):
    return (r[0] - grow, r[1] + grow, r[2] - grow, r[3] + grow, r[4] + grow)


class Ruins(_P["Pass"]):
    def __init__(self):
        super().__init__()
        self.fr = way(LINE)
        self.trees, self.lights, self.spots = [], [], {}

    # ---- helpers ------------------------------------------------------------------------------------
    def ubox(self, part, at, u0, u1, v0, v1, w0, w1, mat, skip=((2, 0),), jitter=0.0, solid=False, tilt=0.0):
        """A block on a face: u along it, v up, w out of it."""
        rng = self.rng
        corners, local = [], []
        mu, mv = (u0 + u1) / 2, (v0 + v1) / 2
        for i in range(8):
            u, v, w = (u1 if i & 1 else u0), (v1 if (i >> 1) & 1 else v0), (w1 if (i >> 2) & 1 else w0)
            du, dv = u - mu, v - mv
            u, v = mu + du * math.cos(tilt) - dv * math.sin(tilt), mv + dv * math.cos(tilt) + du * math.sin(tilt)
            j = [rng.uniform(-jitter, jitter) for _ in range(3)] if jitter else (0, 0, 0)
            corners.append(at(u + j[0], v + j[1], w + j[2]))
            local.append([u, v, w])
        self.m(part).hexa([self.P(c) for c in corners], local, 0, mat, skip=skip, mode="stone")
        if solid:
            self.shexa(corners)

    def band(self, part, at, u0, u1, v0, v1, mat, step=.46, out=.05, gaps=()):
        """A worn band of lozenges: a strip that stands out a little, one flat pyramid after another."""
        for a, b in self.without(u0, u1, gaps):
            self.ubox(part, at, a, b, v0, v1, 0, out, mat)
            n = max(1, int((b - a) / step))
            s, h, m = (b - a) / n, (v1 - v0) / 2, (v0 + v1) / 2
            for k in range(n):
                if self.rng.random() < .16:                   # worn away
                    continue
                c = a + s * (k + .5)
                q = [(c - s * .44, m, out), (c, m - h * .8, out), (c + s * .44, m, out), (c, m + h * .8, out)]
                top = (c, m, out + .035)
                for i in range(4):
                    tri = [q[i], q[(i + 1) % 4], top]
                    self.poly(part, [at(*p) for p in tri], [(p[0] / 2, p[1] / 2) for p in tri], mat, self.out(at, c, m))

    @staticmethod
    def without(u0, u1, gaps):
        out, a = [], u0
        for g0, g1 in sorted(gaps):
            if g0 > a:
                out.append((a, min(g0, u1)))
            a = max(a, g1)
        if a < u1:
            out.append((a, u1))
        return [(a, b) for a, b in out if b - a > .05]

    def wall(self, at, u0, u1, y1, holes=(), mat=WORN, other=CRACKED, band=None, thick=.9, row=(.55, .85), size=(.9, 1.8), ends=1):
        """One inside face of a room: great blocks, its openings, its band, and the body behind it. holes: u, u, y, y."""
        must = [y for h in holes for y in h[2:] if Y + .05 < y < y1]
        if band:
            must += list(band)
        courses = self.rows(Y - .1, y1, *row, must=must)
        courses[-1] = y1 + .14                                                 # past the corners and the ceiling: no light in the joints
        self.ashlar("Stone", at, u0 - .12 * ends, u1 + .12 * ends, courses, mat, holes=[(h[0], h[1], min(h[2], Y - .1) if h[2] <= Y else h[2], h[3]) for h in holes], size=size, worn=other, jitter=.02, groove=.035, depth=.06)
        if band:
            self.band("Trim", at, u0, u1, *band, WORN, gaps=[(h[0] - .35, h[1] + .35) for h in holes if h[3] > band[0] and h[2] < band[1]])
        block = lambda a, b, c, d: self.shexa([at(b if i & 1 else a, d if (i >> 1) & 1 else c, 0 if (i >> 2) & 1 else -thick) for i in range(8)])
        behind = lambda u, v, w: at(u, v, w - .13)                            # dark behind the joints
        back = lambda a, b, c, d: self.plain("Stone", behind, [a, b], c, d, DARK)
        for a, b in self.without(u0, u1, [h[:2] for h in holes]):
            block(a, b, Y - .5, y1)
            back(a - .14 * ends * (a == u0), b + .14 * ends * (b == u1), Y - .1, y1 + .14)
        for h in holes:
            if h[2] > Y:
                block(h[0], h[1], Y - .5, h[2])
                back(h[0], h[1], Y - .1, h[2])
            if h[3] < y1:
                block(h[0], h[1], h[3], y1)
                back(h[0], h[1], h[3], y1 + .14)

    def floor(self, x0, x1, z0, z1, size=(1.3, 2.2), part="Floor"):
        n = max(1, int(round((x1 - x0) / 1.5)))
        self.ashlar(part, self.flat(W, Y + .035, 1), z0, z1, [x0 + (x1 - x0) * k / n for k in range(n + 1)], ANCIENT, size=size, jitter=.012, groove=.04, depth=.07, worn=CRACKED)
        self.solid(W, x0, x1, Y - .5, Y + .035, z0, z1)

    def ceiling(self, x0, x1, z0, z1, y, mat=CRACKED, hole=None):
        """Slabs side by side; `hole(x, z)` leaves out those of the crack, and the ones beside it hang."""
        nx, nz = max(1, int(round((x1 - x0) / 1.7))), max(1, int(round((z1 - z0) / 1.8)))
        for i in range(nx):
            for k in range(nz):
                a0, a1, c0, c1 = x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, z0 + (z1 - z0) * k / nz, z0 + (z1 - z0) * (k + 1) / nz
                near = hole((a0 + a1) / 2, (c0 + c1) / 2) if hole else 9.0
                if near < 0:
                    continue
                hang = near < 1.0
                up = self.rng.uniform(0, .05)
                self.plain("Ceiling", self.flat(W, y + .3, -1), [c0 - .1, c1 + .1], a0 - .1, a1 + .1, DARK)
                self.box("Ceiling", W, a0 + .01, a1 - .01, y + up, y + .5 + up, c0 + .01, c1 - .01, mat if self.rng.random() < .7 else WORN, skip=("y+",), jitter=.05 if hang else .012, tilt=self.rng.uniform(-.06, .06) if hang else 0)
        if hole is None:
            self.solid(W, x0, x1, y, y + .5, z0, z1)
        else:
            m = CRACK
            self.solid(W, x0, x1, y, y + .5, z0, m[1] - 1.9)
            self.solid(W, x0, x1, y, y + .5, m[1] + 1.9, z1)
            self.solid(W, x0, m[0] - 1.6, y, y + .5, m[1] - 1.9, m[1] + 1.9)
            self.solid(W, m[0] + 1.6, x1, y, y + .5, m[1] - 1.9, m[1] + 1.9)

    def passage(self, x0, x1, z0, z1, y1, along, skew=None):
        """A way through a thick wall. along: 'x' or 'z'. skew(x): where its north end is, when the front cuts it at a slant."""
        if along == "z":
            sides = [(self.side(W, x0, 1), z0, skew(x0) if skew else z1), (self.side(W, x1, -1), z0, skew(x1) if skew else z1)]
        else:
            sides = [(self.end(W, z0, 1), x0, x1), (self.end(W, z1, -1), x0, x1)]
        for at, a, b in sides:
            self.ashlar("Stone", at, a, b, self.rows(Y - .1, y1, .55, .85), WORN, size=(.9, 1.5), worn=CRACKED, jitter=.015, groove=.03, depth=.05)
            self.shexa([at(b if i & 1 else a, y1 if (i >> 1) & 1 else Y - .5, 0 if (i >> 2) & 1 else -.6) for i in range(8)])
        z2 = max(skew(x0), skew(x1)) if skew else z1
        self.plain("Ceiling", self.flat(W, y1, -1), [z0, z2 - (.35 if skew else 0)], x0, x1, CRACKED, tile=2.0)
        self.solid(W, x0, x1, y1, y1 + .4, z0, z1)
        self.floor(x0, x1, z0, z2 - (.25 if skew else 0))

    def frame(self, at, u0, u1, y1, mat=ANCIENT, steps=((.42, .07), (.28, .13), (.14, .2)), foot=Y):
        """A stepped frame round a doorway."""
        for wide, out in steps:
            self.ubox("Trim", at, u0 - wide, u0, foot, y1 + wide, 0, out, mat, jitter=.006)
            self.ubox("Trim", at, u1, u1 + wide, foot, y1 + wide, 0, out, mat, jitter=.006)
            self.ubox("Trim", at, u0, u1, y1, y1 + wide, 0, out, mat, jitter=.006)

    # ================================================================================ the cliff
    def outline(self):
        f = lambda a, c: self.fr.w(a, c)
        return [(-737, 60.0), (-732, 64.5), (-727.5, 69.0), (-723.5, 73.3), (-720, 77.0), (-716.5, 80.0), (-712.5, 82.0), (-708, 82.9), (-700, 83.0), (-692, 82.8), (-688.5, 82.1), (-686.3, 80.8), (-684.9, 78.8), (-684.5, 76.0), (-684.7, 73.7), (-684.2, 72.0), f(-1.0, 4.6), f(-.7, 5.5), f(.1, 6.1), f(.1, 21.5), f(-.7, 22.1),
                f(-1.1, 23.5), f(-.8, 26), f(-1.3, 29), f(-1.5, 31), (-656.4, 77.8), (-654.7, 78.2), (-652.3, 78.9), (-649.5, 78.8), (-646, 77.8), (-640, 76), (-640, 36), (-737, 36)]

    @staticmethod
    def lowest(a, n):
        for axis in (0, 1):
            pad = np.pad(a, [(n, n) if k == axis else (0, 0) for k in (0, 1)], mode="edge")
            a = np.minimum.reduce([np.take(pad, np.arange(k, k + a.shape[axis]), axis) for k in range(2 * n + 1)])
        return a

    @staticmethod
    def mountainside(x, z, d, low, noise):
        """West of the ledge beech the rock is the mountain's own foot: its height, and how far that counts (0 by the ruins).
        Leaning benches of uneven height, cut by three gullies; it goes under the real slope wherever that is higher, and runs out into it in the west."""
        ease = lambda t: (lambda c: c * c * (3 - 2 * c))(np.clip(t, 0, 1))
        beside = ease((-689.5 - x) / 7.5)
        line = x + .35 * (z - 83) + 1.6 * noise(6.0, 61)                       # the gullies come down aslant
        gully = 3.6 * np.exp(-((line + 701.5) / 1.7) ** 2) + 4.2 * np.exp(-((line + 712.5) / 1.5) ** 2) + 3.0 * np.exp(-((line + 720.5) / 1.3) ** 2)
        s = np.maximum(d - gully + 2.6 * noise(9.0, 62) + 1.0 * noise(3.7, 63), 0)
        h = 63.2 + 1.06 * s + 1.5 * noise(5.0, 64)
        high = 5.4
        u = (h + .24 * (x + 706) + 2.4 * noise(8.0, 65)) / high
        f = u - np.floor(u)
        h = h + high * (np.floor(u) + ease(f / .45) - u - .25) * (.75 + .3 * noise(7.0, 66))
        h = np.minimum(h, np.interp(x, (-730, -712, -704, -698, -692, -687), (85, 83, 80, 76.5, 72, 69)) + .04 * d + 1.1 * noise(6.0, 67))
        foot = WALL + .9 * noise(5.0, 74) + .25 * np.clip(d, 0, 6)
        h = np.maximum(h, foot)                                               # the gullies and benches hang over a sheer foot: nobody gets up from the ledge's rib
        past = h - 2.4 * np.clip(-712.5 - x + 1.8 * noise(4.0, 75) + .9 * noise(2.0, 76), 0, 30)      # and past the rib's west end, where it falls away as a slanting buttress
        under = low - 5.0                                                     # running out it goes well under the slope, or flakes of it would show
        h = under + (h - under) * (1 - np.clip((-706.0 - x + 5.5 * noise(8.5, 68) + 2.2 * noise(3.4, 69)) / 27, 0, 1) ** .8)
        h = np.maximum(h, past)
        return V["smax"](h, low - .9, 3.4), beside

    @staticmethod
    def buttresses(x, y):
        """How far the mountain's face stands back (+) or out (-), by where one looks at it: broad ribs and hollows, none by the ruins."""
        flat = np.stack([x.ravel(), y.ravel() * .45, x.ravel() * 0], 1).astype(float)
        n = lambda size, seed: _R["value_noise"](flat, size, seed).reshape(x.shape)
        return np.clip((-690 - x) / 6, 0, 1) * np.clip((y - 61) / 3, 0, 1) * (1.9 * n(6.5, 71) + .8 * n(2.8, 72) + .7)

    @staticmethod
    def broken(q):
        """How rough the rock is: as the ledge by the ruins, quieter and in patches up the mountain, where the slope beside it is smooth."""
        up = np.clip((-690 - q[:, 0]) / 7, 0, 1) * np.clip((q[:, 1] - 61) / 5, .35, 1)
        return .5 * (1 - up) + up * np.clip(.2 + .2 * _R["value_noise"](q, 6.0, 73), .06, .42)

    @staticmethod
    def sheer(q):
        """Up to where the rock has no foothold: over a jump from the ledge's rib, none by the terrace, whose front is masonry."""
        return np.interp(q[:, 0], (-692, -688, -683.5, -680.5), (WALL, WALL - .4, 67.0, 60.0))

    def cliff(self):
        """The rock over and round the rooms, as one skin: its field, and what of the skin is never seen."""
        F = V["Field"]((-738, 22.0, 38.0), (-641, 88.0, 86.0), .3)
        X, Yy, Z = F.axes()
        x, z = X[:, 0, :] * np.ones_like(Z[:, 0, :]), Z[:, 0, :] * np.ones_like(X[:, 0, :])
        D = V["polygon"](x, z, self.outline())
        d = np.maximum(-D, 0)
        flat = np.stack([x.ravel(), x.ravel() * 0, z.ravel()], 1).astype(float)
        noise = lambda size, seed: _R["value_noise"](flat, size, seed).reshape(x.shape)
        base = np.interp(x, (-692, -688, -684.5, -664, -655, -649), (64.0, 64.4, 65.9, 65.9, 65.4, 64.6))
        rise = np.interp(x, (-696, -690, -684, -681), (1.55, 1.5, 1.0, .0))
        over = base + 1.5 * (1 - np.exp(-d / 1.6)) + .17 * d                 # over the rooms: a shoulder, then a slope trees can stand on
        west = base + rise * d                                               # beside the ledge: too steep for a foot, up to the mountain
        cap = np.interp(x, (-718, -704, -698, -692, -687, -681), (87, 82.5, 78, 72.5, 69.5, 67)) + .12 * d
        top = np.where(rise > .01, np.minimum(np.maximum(west, over), np.maximum(cap, over)), over)
        top = top + .9 * noise(6.5, 5) * np.clip(d / 2, .25, 1) + .35 * noise(2.3, 6)
        land = np.array([self.g.at(a, b) for a, b in zip(x.ravel(), z.ravel())]).reshape(x.shape)
        low = self.lowest(land, 4)                                           # the lowest ground within 1.2 m: what lies under it is hidden on a steep slope too
        corner = np.interp(x, (-691, -687, -685, -684), (WALL, 67.8, 66.6, 60)) + .4 * noise(3.0, 77)      # sheer over the ledge's far end too
        top = np.where(d > .05, np.maximum(top, corner), top)
        mountain, beside = self.mountainside(x, z, d, low, noise)
        top = top + (mountain - top) * beside
        bulge = .55 * noise(7.0, 8)[:, None, :]
        out = np.clip((-711.5 - X) / 2.5, 0, 1)                              # past the ledge's end it stands on the slope, its foot wider
        lean = D[:, None, :] + bulge + np.where(Yy > 60, .12, np.where(X < -684, -.05 + .2 * out, .12)) * np.clip(Yy - 60, -10 - 24 * out, 8)
        lean = lean + self.buttresses(X[:, :, 0] * np.ones_like(Yy[:, :, 0]), Yy[:, :, 0] * np.ones_like(X[:, :, 0]))[:, :, None]
        body = V["smax"](lean, (Yy - top[:, None, :]) * .75, .9)
        body = np.maximum(body, np.where(x < -711.5, np.minimum(low - 2.0, 52.0), 52.0)[:, None, :] - Yy)
        # what is taken out of it
        box = lambda r, grow: np.maximum(np.maximum(np.maximum(r[0] - grow - X, X - r[1] - grow), np.maximum(r[2] - grow - Z, Z - r[3] - grow)), Yy - r[4] - grow)
        rooms = [box(r, .9) for r in (HALL, CORRIDOR, EAST)] + [box(CHAMBER, .75)]
        rooms.append(box((-675.1, -672.9, 60, 74, 63.0), .7))
        rooms.append(box((-681, -677, 60.2, 62.0, 62.5), .6))
        rooms.append(box((-656, -653.5, 70.2, 71.8, 62.6), .6))
        rooms.append(box((BACK[0], BACK[1], 55.2, 58, BACK[2]), .6))
        rooms.append(box((WIN_E[0], WIN_E[1], 71, 74.6, WIN_E[3]), .5))
        rooms.append(box((WIN_G[0], WIN_G[1], 75, 76.6, WIN_G[3]), .5))
        lump = (Y - .2 + np.maximum(-683.6 - X, -3) * 1.9 + .5 * np.sin(Z * 1.3) - Yy) * .47       # the rock that came in over the west room
        inner = np.maximum(box(WEST, .9), lump)
        void = np.minimum.reduce([np.broadcast_to(r, F.n) for r in rooms] + [inner])
        u = (X - CRACK[0]) ** 2 + ((Z - CRACK[1]) / CRACK[3]) ** 2
        crack = np.maximum(np.sqrt(u) - CRACK[2] - .25 * np.clip(Yy - 64.2, 0, 4), 63.0 - Yy)
        a = (X - self.fr.o[0]) * self.fr.ax[0] + (Z - self.fr.o[1]) * self.fr.ax[1]
        c = (X - self.fr.o[0]) * self.fr.az[0] + (Z - self.fr.o[1]) * self.fr.az[1]
        ragged = .35 * np.sin(c * 1.1 + 1) + .2 * np.sin(c * 2.7)
        opening = np.maximum(np.maximum(np.abs(c - 13.75) - 8.35 + .35 * np.sin(Yy * 2.1), Yy - 65.15 - .5 * ragged), a - 1.35)
        torn = lambda w: .22 * np.sin(Yy * 2.3 + w[0]) + .16 * np.sin(Yy * 5.1 + 1) + .2 * np.sin(X * 2.9 + w[0]) + .12 * np.sin(X * 6.3)
        hole = lambda w, z0: np.maximum(V["smax"](np.abs(X - (w[0] + w[1]) / 2 - .12) - 1.25, np.abs(Yy - 62.25) - 1.45, .5) + torn(w), z0 - Z)
        holes = np.minimum(hole(WIN_E, 74.0), hole(WIN_G, 76.3))
        out = np.maximum(np.minimum.reduce([void, crack, opening, holes]), 59.0 - Yy)
        void = np.maximum(void, 59.0 - Yy)
        F.f[...] = np.maximum(body, -out)
        q, f = F.mesh()
        r = _R["Rock"](43)                                                    # the ledge's own seed: its beds run on into this face
        r.v, r.f = [tuple(p) for p in q], [tuple(int(i) for i in t) for t in f]
        q, f = r.skin(.27, 10 ** 9, self.broken, [], sheer=self.sheer)
        tris = np.array([t for k in f for t in ((k[0], k[1], k[2]), (k[0], k[2], k[3]))[:len(k) - 2]])
        m = q[tris].mean(1)
        i = [np.clip(((m[:, k] - F.lo[k]) / F.step).round().astype(int), 0, F.n[k] - 1) for k in range(3)]
        at = lambda g: np.broadcast_to(g, F.n)[i[0], i[1], i[2]]
        inside = np.abs(at(void)) < np.abs(at(body))
        seen = ~((at(void) < .75) & inside & ~((at(crack) < .8) & (m[:, 1] > 64.0)) & ~((m[:, 0] < -681.2) & (m[:, 2] < 66)) & ~(at(holes) < .5))
        seen &= ~((at(opening) < .7) & (at(a) > .55) & (m[:, 1] < 65.0))
        seen &= ~((at(holes) < .6) & (((m[:, 0] < -655) & (m[:, 2] < 74.35)) | ((m[:, 0] > -655) & (m[:, 2] < 76.5))))
        ground = np.where(m[:, 0] < -690, low[i[0], i[2]], np.array([self.g.at(x, z) for x, z in m[:, [0, 2]]]))
        seen &= m[:, 1] > ground - .8
        seen &= (m[:, 0] > -737) & (m[:, 2] > 38.6)
        q, f = V["used"](q, tris[seen])
        q, f = V["whole"](q, f, 3000)
        near = V["thin"](q, f, SHARE["Cliff"])
        return near, V["thin"](q, f, SHARE["CliffFar"])

    def rock(self, part, q, faces, solid):
        """A skin into a part (box-mapped by pass_rocks.add, which also gives it its body)."""
        if solid:
            _R["add"](self, part, q, faces, ROCK, None, FRESH)
            return
        keep = self.now["meshes"].pop(SOLID, None)
        _R["add"](self, part, q, faces, ROCK, None, FRESH)
        self.now["meshes"].pop(SOLID)
        if keep:
            self.now["meshes"][SOLID] = keep

    # ================================================================================ the front
    def front(self):
        fr, rng = self.fr, self.rng
        mid = fr.w(0, 13.2)
        self.piece("Front", mid[0], Y, mid[1])
        at = self.side(fr, 0.0, -1)
        c0, c1 = FRONT
        door = (DOOR[0], DOOR[1], Y - .8, DOOR[2])
        holes = [door] + [(a, b, Y + 1.3, Y + 2.7) for a, b in NICHES]
        courses = self.rows(Y - .8, Y + 3.3, .5, .75, must=[Y + 1.3, Y + 2.7, Y + 3.0])
        self.ashlar("Stone", at, c0, c1, courses, WORN, holes=holes, size=(.9, 1.7), worn=CRACKED, jitter=.03, groove=.04, depth=.07)
        for a, b in NICHES:                                                   # blind: dark, with a broken bar or two
            deep = -.75
            self.ubox("Stone", at, a, b, Y + 1.3, Y + 2.7, deep - .1, deep, DARK, skip=((2, 0), (0, 0), (0, 1), (1, 0), (1, 1)))
            for u, s in ((a, 1), (b, -1)):
                pts = [(u, Y + 1.3, 0), (u, Y + 2.7, 0), (u, Y + 2.7, deep), (u, Y + 1.3, deep)]
                n = [p - q for p, q in zip(at(u + s, Y, 0), at(u, Y, 0))]
                self.poly("Stone", [at(*p) for p in pts], [(p[2] / 2, p[1] / 2) for p in pts], WORN, n)
            for v, s in ((Y + 1.3, 1), (Y + 2.7, -1)):
                pts = [(a, v, 0), (b, v, 0), (b, v, deep), (a, v, deep)]
                self.poly("Stone", [at(*p) for p in pts], [(p[0] / 2, p[2] / 2) for p in pts], WORN, (0, s, 0))
            self.frame(at, a, b, Y + 2.7, steps=((.2, .06),), foot=Y + 1.15)
            self.ubox("Trim", at, a - .25, b + .25, Y + 1.12, Y + 1.3, 0, .14, ANCIENT, jitter=.01)
            for k in range(3):
                u = a + (b - a) * (k + 1) / 4
                h = 1.4 if rng.random() < .55 else rng.uniform(.3, .8)
                self.ubox("Trim", at, u - .07, u + .07, Y + 1.3, Y + 1.3 + h, -.32, -.18, WORN, skip=(), jitter=.01)
        gap = [(DOOR[0] - .5, DOOR[1] + .5)]
        for a, b in self.without(c0, c1, gap):                                # plinth, in blocks
            n = max(1, int((b - a) / 1.5))
            for k in range(n):
                self.ubox("Trim", at, a + (b - a) * k / n + .01, a + (b - a) * (k + 1) / n - .01, Y - .8, Y + .5 + rng.uniform(-.03, .03), 0, .24, ANCIENT if rng.random() < .6 else CRACKED, jitter=.02)
                self.ubox("Trim", at, a + (b - a) * k / n + .01, a + (b - a) * (k + 1) / n - .01, Y + .5, Y + .68, 0, .14, WORN, jitter=.02)
        for c in (5.85, 8.72, 11.35, 15.05, 17.98, 20.8):                     # pilasters
            self.ubox("Trim", at, c - .36, c + .36, Y + .68, Y + 2.95, 0, .17, WORN, jitter=.012)
            self.ubox("Trim", at, c - .45, c + .45, Y + .68, Y + .95, 0, .25, ANCIENT, jitter=.012)
            self.ubox("Trim", at, c - .43, c + .43, Y + 2.95, Y + 3.12, 0, .24, ANCIENT, jitter=.012)
            self.ubox("Trim", at, c - .52, c + .52, Y + 3.12, Y + 3.3, 0, .32, ANCIENT, jitter=.012)
        self.frame(at, DOOR[0], DOOR[1], DOOR[2], steps=((.5, .1), (.34, .19), (.17, .28)))
        # the mouldings over it, in lengths; some have come down
        y = Y + 3.3
        for v0, v1, out, lost, mat in ((0, .4, .13, 0, WORN), (.4, .5, .22, 0, ANCIENT), (.5, .95, .1, 0, WORN), (.95, 1.1, .24, .05, ANCIENT), (1.1, 1.42, .52, .2, WORN), (1.42, TOP_FRONT - y, .4, .4, CRACKED)):
            u = c0
            while u < c1 - .2:
                e = min(c1, u + rng.uniform(1.5, 2.6))
                if rng.random() >= lost:
                    self.ubox("Trim", at, u + .012, e - .012, y + v0, y + v1, -.5, out + rng.uniform(-.03, .03), mat, jitter=.018, tilt=rng.uniform(-.012, .012))
                u = e
        self.band("Trim", self.side(fr, 0.0 - .1, -1), c0 + .2, c1 - .2, y + .53, y + .92, WORN, out=.03)
        # its body
        for a, b, v0, v1 in ((c0, DOOR[0], Y - .8, TOP_FRONT), (DOOR[1], c1, Y - .8, TOP_FRONT), (DOOR[0], DOOR[1], DOOR[2], TOP_FRONT)):
            self.shexa([at(b if i & 1 else a, v1 if (i >> 1) & 1 else v0, .2 if (i >> 2) & 1 else -1.4) for i in range(8)])
        self.shexa([at(c1 if i & 1 else c0, y + 1.42 if (i >> 1) & 1 else y + 1.1, .5 if (i >> 2) & 1 else 0) for i in range(8)])
        # the two windows further on: older, rougher masonry where the rock has opened
        for w, back in ((WIN_E, 74.5), (WIN_G, 76.4)):
            m = (w[0] + w[1]) / 2
            see = self.end(W, back, 1)
            hole = (w[0], w[1], w[2], w[3])
            self.ashlar("Stone", see, m - 2.1, m + 2.1, self.rows(Y - .3, Y + 4.4, .3, .5, must=[w[2], w[3]]), CRACKED, holes=[hole], size=(.45, .95), worn=WORN, jitter=.05, groove=.05, depth=.1)
            self.ubox("Trim", see, w[0] - .35, w[1] + .35, w[3], w[3] + .32, -.1, .12, WORN, jitter=.03, skip=())
            self.ubox("Trim", see, w[0] - .3, w[1] + .3, w[2] - .2, w[2], -.1, .14, WORN, jitter=.03, skip=())
            for s in (1, 2):
                u = w[0] + (w[1] - w[0]) * s / 3
                self.ubox("Trim", see, u - .08, u + .08, w[2], w[3], -.45, -.29, ANCIENT, skip=(), jitter=.015, solid=True)
            inner = EAST[3] if w is WIN_E else CHAMBER[3]
            for at2, a, b in ((self.side(W, w[0], 1), inner, back), (self.side(W, w[1], -1), inner, back)):
                self.plain("Stone", at2, [a, b], w[2], w[3], CRACKED, tile=2.0)
            self.plain("Stone", self.flat(W, w[2], 1), [inner, back], w[0], w[1], WORN, tile=2.0)
            self.plain("Stone", self.flat(W, w[3], -1), [inner, back], w[0], w[1], WORN, tile=2.0)
            for a, b, v0, v1 in ((m - 2.1, w[0], Y - .5, Y + 4.4), (w[1], m + 2.1, Y - .5, Y + 4.4), (w[0], w[1], Y - .5, w[2]), (w[0], w[1], w[3], Y + 4.4)):
                self.solid(W, a, b, v0, v1, inner + .05, back)
        # far copy: flat, one length each
        self.plain("StoneFar", at, [c0, DOOR[0], DOOR[1], c1], lambda u: DOOR[2] if DOOR[0] < u < DOOR[1] else Y - .5, Y + 3.3, WORN, tile=2.0)
        for a, b in (*NICHES, DOOR[:2]):
            self.ubox("StoneFar", at, a, b, Y + (1.3 if b - a < 2 else -.2), Y + 2.7 if b - a < 2 else DOOR[2], 0, .02, DARK)
        for c in (5.85, 8.72, 11.35, 15.05, 17.98, 20.8):
            self.ubox("StoneFar", at, c - .4, c + .4, Y, Y + 3.3, 0, .2, WORN)
        for v0, v1, out in ((0, .95, .12), (.95, 1.1, .24), (1.1, 1.42, .5), (1.42, 1.75, .3)):
            self.ubox("StoneFar", at, c0, c1, y + v0, y + v1, -.4, out, WORN)
        for w, back in ((WIN_E, 74.5), (WIN_G, 76.4)):
            m = (w[0] + w[1]) / 2
            self.ubox("StoneFar", self.end(W, back, 1), m - 2.1, m + 2.1, Y, Y + 4.4, -.1, 0, CRACKED)
            self.ubox("StoneFar", self.end(W, back, 1), w[0], w[1], w[2], w[3], -.1, .02, DARK)

    # ================================================================================ the rooms
    def hall(self):
        x0, x1, z0, z1, y1 = HALL
        rng = self.rng
        self.piece("Hall", (x0 + x1) / 2, Y, (z0 + z1) / 2)
        band = (Y + 1.55, Y + 1.9)
        west_door, east_door = (60.2, 62.0, Y, Y + 2.5), (61.0, 63.2, Y, Y + 2.6)
        self.wall(self.side(W, x0, 1), z0, z1, y1, [west_door], band=band)
        self.wall(self.side(W, x1, -1), z0, z1, y1, [east_door], band=band)
        self.wall(self.end(W, z1, -1), x0, x1, y1, [(-675.1, -672.9, Y, DOOR[2])], band=band, thick=.6)
        self.wall(self.end(W, z0, 1), x0, x1, y1, [(BACK[0], BACK[1], Y, BACK[2])], band=band)
        self.frame(self.end(W, z0, 1), BACK[0], BACK[1], BACK[2])
        self.frame(self.side(W, x0, 1), 60.2, 62.0, Y + 2.5, steps=((.3, .07),))
        self.frame(self.side(W, x1, -1), 61.0, 63.2, Y + 2.6, steps=((.3, .07),))
        line = lambda x: LINE[0][1] + (x - LINE[0][0]) * (LINE[1][1] - LINE[0][1]) / (LINE[1][0] - LINE[0][0])
        self.passage(-675.1, -672.9, z1, 71.6, DOOR[2], "z", skew=line)
        self.passage(-680.0, x0, 60.2, 62.0, Y + 2.5, "x")
        # the blocked door: dark behind its rubble
        for at, a, b in ((self.side(W, BACK[0], 1), 55.3, z0), (self.side(W, BACK[1], -1), 55.3, z0)):
            self.plain("Stone", at, [a, b], Y - .1, BACK[2], CRACKED, tile=2.0)
        self.plain("Stone", self.end(W, 55.3, 1), [BACK[0], BACK[1]], Y - .1, BACK[2], DARK, tile=2.0)
        self.plain("Ceiling", self.flat(W, BACK[2], -1), [55.3, z0], BACK[0], BACK[1], CRACKED, tile=2.0)
        self.solid(W, BACK[0], BACK[1], Y - .2, BACK[2], 55.0, 55.9)
        for k, x in enumerate((-675.9, -670.1)):
            for j, z in enumerate((60.0, 65.0)):
                self.column(x, z, y1)
        self.floor(x0, x1, z0, z1)
        cx, cz, r, long = CRACK
        self.ceiling(x0, x1, z0, z1, y1, hole=lambda x, z: math.hypot(x - cx, (z - cz) / long) - r - .35)
        self.lights.append({"name": "Crack", "position": [cx, 66.6, cz], "room": self.now["name"], "range": 12.0, "intensity": 9.0, "euler": [90, 0, 0]})
        self.lights.append({"name": "Door", "position": [-674.0, 62.2, 70.4], "room": self.now["name"], "range": 12.0, "intensity": 6.0, "euler": [12, 180, 0]})
        for x, z, s in ((-669.0, 58.2, .7), (-677.2, 66.9, .6), (-671.5, 66.6, .45), (-676.9, 57.9, .5)):
            self.chunk(x, z, s)

    def column(self, x, z, y1):
        rng, w = self.rng, .46
        b = lambda half, v0, v1, mat, j=.012: self.box("Stone", W, x - half, x + half, v0, v1, z - half, z + half, mat, skip=() if v0 > Y + 1 else ("y-",), jitter=j, turn=rng.uniform(-.02, .02))
        b(.68, Y - .1, Y + .26, ANCIENT)
        b(.57, Y + .26, Y + .42, ANCIENT)
        y, top = Y + .42, y1 - .55
        while y < top - .05:
            n = min(rng.uniform(.75, 1.05), top - y)
            n = top - y if top - y - n < .3 else n
            b(w, y + .006, y + n - .006, WORN if rng.random() < .6 else CRACKED, .02)
            y += n
        b(.55, top, top + .17, ANCIENT)
        b(.65, top + .17, top + .36, ANCIENT)
        b(.76, top + .36, y1 + .02, WORN)
        self.solid(W, x - .68, x + .68, Y - .5, Y + .26, z - .68, z + .68)
        self.solid(W, x - .5, x + .5, Y - .5, y1, z - .5, z + .5)

    def chunk(self, x, z, s, part="Rubble", y=Y):
        rng = self.rng
        h, t = s * rng.uniform(.55, .8), rng.uniform(-.7, .7)
        self.box(part, W, x - s * .5, x + s * .5, y - .12, y + h, z - s * .42, z + s * .42, CRACKED if rng.random() < .6 else WORN, skip=(), jitter=s * .07, tilt=rng.uniform(-.14, .14), turn=t)
        f = Frame(x, z, (-math.sin(t), math.cos(t)))
        self.solid(f, -s * .45, s * .45, y - .12, y + h, -s * .38, s * .38)

    def rooms(self):
        x0, x1, z0, z1, y1 = WEST
        self.piece("WestRoom", (x0 + x1) / 2, Y, (z0 + z1) / 2)
        self.wall(self.side(W, x1, -1), z0, z1, y1, [(60.2, 62.0, Y, Y + 2.5)])
        self.wall(self.end(W, z1, -1), x0, x1, y1)
        self.wall(self.end(W, z0, 1), x0, x1, y1)
        self.ceiling(-684.6, x1, z0, z1, y1)
        self.floor(-684.4, x1, z0, z1)
        for x, z, s in ((-683.0, 59.0, .8), (-682.9, 63.2, .7), (-682.3, 58.6, .45)):
            self.chunk(x, z, s)

        x0, x1, z0, z1, y1 = CORRIDOR
        self.piece("Corridor", (x0 + x1) / 2, Y, (z0 + z1) / 2)
        self.wall(self.end(W, z0, 1), HALL[1], x1, y1, thick=.7, ends=0)
        self.wall(self.end(W, z1, -1), HALL[1], x1, y1, thick=.7, ends=0)
        self.ceiling(HALL[1], x1, z0, z1, y1)
        self.floor(HALL[1], x1, z0, z1)
        for a, b in ((HALL[1] + .005, HALL[1] + .2), (x1 - .2, x1 - .005)):     # the lintels over the doors at both ends
            self.box("Stone", W, a, b, Y + 2.6, y1 + .1, z0 - .05, z1 + .05, WORN, skip=())
        self.chunk(-662.6, 61.35, .45)

        x0, x1, z0, z1, y1 = EAST
        self.piece("WindowRoom", (x0 + x1) / 2, Y, (z0 + z1) / 2)
        band = (Y + 1.55, Y + 1.9)
        self.wall(self.side(W, x0, 1), z0, z1, y1, [(61.0, 63.2, Y, Y + 2.6)], band=band)
        self.wall(self.side(W, x1, -1), z0, z1, y1, [(70.1, 71.9, Y, Y + 2.5)], band=band)
        self.wall(self.end(W, z0, 1), x0, x1, y1, band=band)
        self.wall(self.end(W, z1, -1), x0, x1, y1, [WIN_E], thick=.5)
        self.ceiling(x0, x1, z0, z1, y1)
        self.floor(x0, x1, z0, z1)
        for x, z, s in ((-660.3, 70.9, .7), (-656.2, 65.9, .6), (-660.4, 66.4, .4)):
            self.chunk(x, z, s)
        self.lights.append({"name": "WindowEast", "position": [-658.5, 62.6, 73.4], "room": self.now["name"], "range": 12.0, "intensity": 5.0, "euler": [14, 180, 0]})
        self.spots["Den"] = [-658.6, Y + .04, 66.2, 20.0]
        self.spots["Chest"] = [-656.4, Y + .04, 62.2, 300.0]

        x0, x1, z0, z1, y1 = CHAMBER
        self.piece("GorgeRoom", (x0 + x1) / 2, Y, (z0 + z1) / 2)
        self.wall(self.side(W, x0, 1), z0, z1, y1, [(70.1, 71.9, Y, Y + 2.5)])
        self.wall(self.side(W, x1, -1), z0, z1, y1)
        self.wall(self.end(W, z0, 1), x0, x1, y1)
        self.wall(self.end(W, z1, -1), x0, x1, y1, [WIN_G], thick=.5)
        self.passage(EAST[1], x0, 70.1, 71.9, Y + 2.5, "x")
        self.ceiling(x0, x1, z0, z1, y1)
        self.floor(x0, x1, z0, z1)
        self.chunk(-650.9, 74.5, .6)
        self.lights.append({"name": "WindowGorge", "position": [-652.1, 62.6, 75.9], "room": self.now["name"], "range": 9.0, "intensity": 4.0, "euler": [14, 180, 0]})

    # ================================================================================ the trees
    def standing(self, *names):
        """What roots lie on: the cliff as it is seen, the front and the ground."""
        meshes = [self.cliff_mesh]
        for name in names:
            piece = self.pieces[name]
            for part in ("Stone", "Trim", "Floor"):
                mesh = piece["meshes"].get(part)
                if mesh:
                    o = piece["position"]
                    meshes.append((np.array([(-v[0] + o[0], v[2] + o[1], -v[1] + o[2]) for v in mesh.verts]), [t[::-1] for f in mesh.faces for t in [(f[0], f[i], f[i + 1]) for i in range(1, len(f) - 1)]]))
        vs, fs, n = [], [], 82
        for i in range(n):
            for j in range(n):
                x, z = -722 + j, 30 + i * .8
                vs.append((x, self.g.at(x, z), z))
        for i in range(n - 1):
            for j in range(n - 1):
                a = i * n + j
                fs += [(a, a + n, a + 1), (a + 1, a + n, a + n + 1)]
        meshes.append((np.array(vs), fs))
        return V["tree_of"](meshes)

    def bark(self, part, q, faces, uv):
        m = self.m(part)
        b = len(m.verts)
        m.verts.extend(self.to_blender(self.P(v)) for v in q)
        for t, c in zip(faces, uv):
            m.faces.append([b + i for i in t[::-1]])
            m.uvs.append([tuple(p) for p in c[::-1]])
            m.mats.append(BARK)
            m.smooth.append(True)

    def roots_into(self, R, share, step, k=.2, body=None):
        """body: (x, z, reach): only this far from there do they stop a body. Roots laid down a rock would be its ladder; the rock under them stops it."""
        q, f, uv = R.mesh(step, k, share)
        self.bark("Roots", q, f, uv)
        solid, bf = V["thin"](q, f, int(share * .42))
        if body:
            bf = [t for t in bf if all(math.hypot(solid[i][0] - body[0], solid[i][2] - body[1]) < body[2] for i in t)]
        m = self.m(SOLID)
        b = len(m.verts)
        m.verts.extend(self.to_blender(self.P(v)) for v in solid)
        for t in bf:
            m.faces.append([b + i for i in t[::-1]])
            m.uvs.append([(0, 0)] * 3)
            m.mats.append(DARK)
            m.smooth.append(False)
        q, f = V["thin"](q, f, int(share * .3))
        self.bark("RootsFar", q, f, R.unwrap(q, f))

    def trunk(self, R, x, z, y, girth, thick):
        """The flare of the trunk, round the kit tree that stands in it: it ends inside that tree."""
        h = np.linspace(-.25, 2.0, 9) * girth
        r = thick * np.interp(h, (0, 1.3 * girth, 2.0 * girth), (1.04, 1.0, .72)) + girth * .5 * np.exp(-np.maximum(h, 0) / (.62 * girth))
        R.raw(np.stack([h * 0 + x, y + h, h * 0 + z], 1), r)

    def fall(self, probe, c, e, out, r, k, y0=65.15):
        """One root down the front: out over the mouldings, then back to the wall it grows along, wandering, and out over the ground. Never in the doorway."""
        pts, cs = [], []
        n = 15
        for i in range(n + 1):
            t = i / n
            y = y0 + (60.25 - y0) * t
            u = c + (e - c) * (t ** 1.3) + min(1, 4 * t * (1 - t) * 1.6) * (.2 * math.sin(k * 1.7 + t * 5.5) + max(.02, .14 - .25 * r) * math.sin(k * 3.1 + t * 12))
            if y < 63.9 + r:
                u = min(u, DOOR[0] - .2 - r * 1.1) if u < (DOOR[0] + DOOR[1]) / 2 else max(u, DOOR[1] + .2 + r * 1.1)
            face = np.interp(y, (60.0, 60.7, 61.0, 62.8, 63.2, 64.2, 64.7, 65.05), (.34, .3, .12, .1, .3, .2, .5, .46))
            a = -(face + r * .62)
            x, z = self.fr.w(a, u)
            pts.append((x, y, z))
            cs.append(u)
        side = math.copysign(1, e - c) if abs(e - c) > .2 else (1 if k % 2 else -1)
        if abs(e - (DOOR[0] + DOOR[1]) / 2) < 3:
            side = math.copysign(1, e - (DOOR[0] + DOOR[1]) / 2)
        a0 = -(.34 + r * .62)
        for t in (.25, .5, .75, 1):
            x, z = self.fr.w(a0 + (-out - a0) * t, cs[n] + side * (.25 * t + .5 * t * t) + .12 * math.sin(k + t * 7))
            h = probe.height(x, z)
            pts.append((x, h + r * (.35 - .5 * t), z))
            cs.append(cs[n])
        return pts, cs

    def hang(self, R, probe, plan, drop, r, k):
        """A root over the ground to the terrace's edge and down the gorge's rock, wandering and thinning."""
        pts = []
        for (a, b), (c, d) in zip(plan, plan[1:]):
            pts += [(a + (c - a) * t, b + (d - b) * t) for t in (0, .25, .5, .75)]
        (a, b), (c, d) = plan[-2:]
        n = math.hypot(c - a, d - b)
        pts += [(c + (c - a) / n * t, d + (d - b) / n * t) for t in np.arange(0, 4, .2)]
        line = []
        for q in pts:
            h = probe.height(*q)
            if line and h < 59.4:
                break
            line.append((q[0] + .12 * math.sin(k * 3 + len(line) * .9), h + r * .3, q[1]))
        x0 = line[-1][0]
        for y in np.arange(line[-1][1] - .3, line[-1][1] - drop, -.3):
            t = (line[0][1] - y) / drop
            x = x0 + t * (.9 * math.sin(k * 2.2 + t * 4.5) + .35 * math.sin(k * 5 + t * 13))
            hit = probe.t.ray_cast(V["Vector"]((x, y, 96)), V["Vector"]((0, 0, -1)))
            line.append((x, y, hit[0].z + r * (.45 if int(t * 7 + k) % 3 else 1.0)))
        R.raw(*V["smooth"](line, np.linspace(r, r * .22, len(line)), turns=8))

    def beeches(self):
        ground = self.standing("Front")
        noise = _R["value_noise"]
        probe = V["Roots"](ground, noise, 1)
        f = self.fr
        for name, prefab, x, z, scale, yaw in TREES:
            y = min(probe.height(x + a, z + b) for a in (-.6, 0, .6) for b in (-.6, 0, .6)) + .25
            self.piece(name, x, round(y, 2), z)
            R, rng = V["Roots"](ground, noise, len(name)), self.rng
            girth = {"Beech_Door": 1.5, "Beech_East": .85, "Beech_Ledge": 1.15}[name]
            cx, cz, thick = TRUNK[name]
            foot = (x, z)
            x, z = x + cx, z + cz
            self.trunk(R, x, z, y, girth, thick)
            start = lambda a, h=1.0: [(x + math.cos(a) * girth * .5, y + 1.9 * girth * h, z + math.sin(a) * girth * .5), (x + math.cos(a) * girth * .95, y + .8 * girth * h, z + math.sin(a) * girth * .95)]
            if name == "Beech_Door":
                # c along the front where each comes over the cornice, where it ends (c, metres in front), how thick, and where a branch of it goes
                over = ((4.9, 3.6, 2.3, .22, None), (5.6, 5.0, 2.9, .3, 6.2), (6.5, 6.3, 1.7, .2, None), (7.3, 7.9, 2.2, .33, None), (8.1, 7.3, 2.6, .24, 9.0), (8.9, 9.3, 1.9, .36, None), (9.8, 9.0, 3.1, .23, None), (10.6, 10.6, 2.6, .34, 9.6),
                        (11.4, 11.3, 1.8, .2, None), (14.9, 15.1, 1.9, .24, None), (15.5, 15.9, 2.8, .37, 16.9), (16.5, 15.3, 3.3, .2, None), (17.2, 17.9, 2.1, .33, None), (18.0, 17.3, 2.7, .22, None), (18.8, 19.3, 2.3, .34, 18.3), (19.8, 21.2, 2.0, .26, None),
                        (20.6, 20.2, 2.9, .2, None), (21.3, 22.9, 2.6, .27, None))
                for k, (c, e, out, r, fork) in enumerate(over):
                    x1, z1 = f.w(.45, c)
                    a = math.atan2(z1 - z, x1 - x)
                    far = math.hypot(x1 - x, z1 - z)
                    up = max(66.3, y + (2.2 + .5 * math.sin(k * 2.3)) * girth * min(1, .45 + 2.2 / far) * (1 if r > .25 else .62))      # it leaves the trunk high and comes down in one arc
                    line = [(x + math.cos(a) * thick * .5, up + .3, z + math.sin(a) * thick * .5)]
                    for t in (.18, .32, .46, .6, .74, .87, 1):
                        p, q = x + (x1 - x) * t + .3 * math.sin(k * 2.1 + t * 5) * (1 - t) * min(1, t * 4), z + (z1 - z) * t
                        line.append((p, max(probe.height(p, q) + r * .45, 65.05 + r * .8 + (up - 65.05) * (1 - t) ** 2.7), q))
                    line.append((*f.w(-.1, c)[:1], 65.05 + r * .7, f.w(-.1, c)[1]))
                    down, t0 = self.fall(probe, c, e, out, r, k, 64.95)
                    R.raw(*V["smooth"](line + down[1:], list(np.linspace(r * (1.2 if r > .25 else .95), r * 1.02, len(line))) + list(np.linspace(r, r * .38, len(down) - 1) * (1 + .09 * np.sin(np.arange(len(down) - 1) * 1.1 + k))), turns=14))
                    if fork:
                        m = len(down) // 4
                        y0 = down[m][1]
                        arm, _ = self.fall(probe, t0[m], fork, out * .75, r * .55, k + 30, y0)
                        R.raw([down[m]] + arm[1:], np.linspace(r * .62, r * .2, len(arm)))
                for k, (c, e, r, y0) in enumerate(((5.9, 8.3, .13, 64.7), (8.9, 6.4, .12, 64.9), (9.9, 11.0, .11, 64.3), (11.2, 8.8, .1, 64.9), (14.9, 17.5, .13, 64.9), (17.6, 15.6, .12, 64.6), (18.6, 21.3, .12, 64.8), (21.3, 18.9, .11, 64.9), (7.2, 4.6, .09, 64.1), (16.4, 18.9, .09, 64.0), (10.9, 9.9, .07, 63.9), (15.2, 15.9, .07, 64.2))):
                    down, _ = self.fall(probe, c, e, 1.1 + .1 * (k % 4), r, k + 50, y0)
                    R.raw(down, np.linspace(r, r * .45, len(down)))
                for c, c1, l, r in ((16.4, 16.9, 7.0, .13), (17.3, 17.9, 9.2, .17), (18.8, 18.2, 7.6, .14), (19.6, 20.5, 6.4, .11), (20.9, 20.6, 9.6, .17), (21.7, 22.6, 8.0, .13)):              # on over the terrace's edge, east of the way in
                    self.hang(R, probe, [f.w(-1.6, c), f.w(-2.6, c + .3), f.w(-3.4, c1)], l - 3, r, c)
                for a, l, r in ((2.75, 5.5, .34), (3.4, 5.0, .3), (4.2, 4.5, .28), (5.2, 4.6, .28), (5.9, 5.5, .33), (.25, 6.5, .3)):       # back over the roof
                    R.lay([(x + math.cos(a) * 1.3, z + math.sin(a) * 1.3), (x + math.cos(a) * l * .6, z + math.sin(a) * l * .6), (x + math.cos(a + .25) * l, z + math.sin(a + .25) * l)], r, .07, start(a, .8), wiggle=.4)
            elif name == "Beech_East":
                for c, e, out, r in ((25.3, 23.9, 1.6, .2), (26.6, 26.0, 1.7, .25), (27.6, 27.3, 1.5, .2), (28.35, 28.45, 1.6, .16), (29.9, 29.6, 1.5, .24), (30.7, 31.0, 1.4, .2), (31.7, 32.3, 1.3, .17)):
                    x1, z1 = f.w(-.2, c)
                    a = math.atan2(z1 - z, x1 - x)
                    R.lay([(x + math.cos(a) * .7, z + math.sin(a) * .7), (x1, z1), f.w(-1.1, c + (e - c) * .5), f.w(-out - .5, e)], r, r * .4, start(a), wiggle=.35, hang=.1)
                for a, l, r in ((3.0, 5.5, .2), (3.5, 6.5, .17), (4.3, 4.5, .18), (5.3, 4.5, .18), (6.1, 5.5, .2), (.3, 5.0, .17), (2.6, 6.0, .16)):
                    R.lay([(x + math.cos(a) * .7, z + math.sin(a) * .7), (x + math.cos(a) * l * .6, z + math.sin(a) * l * .6), (x + math.cos(a + .35) * l, z + math.sin(a + .35) * l)], r, .05, start(a, .8), wiggle=.5)
            else:
                # down the rock beside the ledge's end, clear of the way (x -683 to -680)
                for pts, r in ((((-686.3, 74.2), (-684.9, 73.2), (-684.15, 72.3), (-682.9, 71.5)), .34), (((-686.0, 75.6), (-684.7, 75.4), (-684.1, 75.0), (-684.0, 73.9)), .36), (((-686.2, 77.0), (-684.9, 77.6), (-684.4, 77.9), (-684.25, 76.9)), .3),
                               (((-686.9, 78.6), (-685.6, 80.2), (-685.2, 80.7)), .28), (((-688.6, 78.6), (-688.3, 81.2), (-687.6, 82.3)), .33), (((-690.4, 78.3), (-691.5, 81.3), (-692.6, 82.5)), .3),
                               (((-690.9, 76.8), (-692.6, 78.6), (-694.2, 80.6)), .26), (((-690.6, 73.9), (-692.4, 73.0), (-694.0, 73.0)), .24), (((-688.3, 72.3), (-688.0, 69.0), (-690.0, 65.5)), .28), (((-686.4, 73.0), (-684.4, 70.9), (-683.0, 68.6)), .27),
                               (((-687.4, 72.6), (-685.4, 69.2), (-685.0, 66.0)), .22)):
                    a = math.atan2(pts[0][1] - z, pts[0][0] - x)
                    R.lay([(x + math.cos(a) * 1.1, z + math.sin(a) * 1.1), *pts], r, r * .38, start(a), wiggle=.3, hang=.1)
            for k, (p, q) in enumerate(R.lines):                                # nothing may stand in the doorway or the passage
                d = [(round(float(v[0]), 1), round(float(v[1]), 1), round(float(v[2]), 1)) for v, w in zip(p, q) if -675.2 - w < v[0] < -672.8 + w and 67.5 < v[2] < 73.8 and v[1] < 63.0 + w]
                if d:
                    raise ValueError("%s: root %d stands in the doorway, at %s" % (name, k, d))
            self.roots_into(R, SHARE[name.split("_")[1]], .08, k=.11 if name == "Beech_Door" else .16, body=(x, z, 1.9) if name == "Beech_Ledge" else None)
            self.trees.append({"piece": name, "prefab": prefab, "position": [foot[0], round(y - .9 * girth, 3), foot[1]], "yaw": yaw, "scale": scale, "tall": round(scale * .74, 2)})      # old: thick for its height
            self.probe = ground

    def hall_roots(self):
        cx, cz = CRACK[:2]
        self.piece("HallRoots", cx, Y, cz)
        ground = V["tree_of"]([self.floor_mesh()])
        R, rng = V["Roots"](ground, _R["value_noise"], 9), self.rng
        for a, r, l, k in ((.3, .36, 2.6, 1.0), (1.2, .3, 3.0, .9), (2.1, .33, 2.3, 1.0), (3.1, .3, 2.5, .9), (4.0, .38, 2.9, 1.0), (4.9, .27, 2.4, .8), (5.6, .31, 2.8, 1.0)):
            rim = []
            to = math.atan2(68.3 - cz, -676.0 - cx)
            for out in (4.6, 3.6, 2.75, 2.1):                                   # over the rock from the side of the great tree
                t = a + (out - 2.1) * .28 * math.sin(to - a)
                px, pz = cx + math.cos(t) * out, cz + math.sin(t) * out * 1.25
                rim.append((px, self.probe.ray_cast(V["Vector"]((px, 95, pz)), V["DOWN"])[0].y + r * (.05 if out > 2.2 else .45) - (.3 if out > 4 else 0), pz))
            top = rim + [(cx + math.cos(a) * 1.35 * k, 65.5, cz + math.sin(a) * 1.7 * k), (cx + math.cos(a) * .95 * k, 64.5, cz + math.sin(a) * 1.15 * k),
                   (cx + math.cos(a + .3) * .62, 63.1, cz + math.sin(a + .3) * .66), (cx + math.cos(a + .5) * .55, 61.7, cz + math.sin(a + .5) * .55), (cx + math.cos(a + .6) * .85, 60.6, cz + math.sin(a + .6) * .85)]
            e = a + .75
            R.lay([(cx + math.cos(a + .65) * 1.25, cz + math.sin(a + .65) * 1.25), (cx + math.cos(e) * l * .65, cz + math.sin(e) * l * .65), (cx + math.cos(e + .2) * l, cz + math.sin(e + .2) * l)], r, .05, top, wiggle=.25, sink=.75, below=61.0, power=1.6)
        # a mat over the crack: no gap in it lets a body through, or the roots under it would be a way out
        for k, off in enumerate((-2.1, -1.55, -1.0, -.45, .1, .65, 1.2, 1.75, 2.2)):
            half, r = math.sqrt(max(.3, 1 - (off / 2.7) ** 2)) * 2.3, .1 + .035 * ((k * 5) % 3)
            line = []
            for s in np.linspace(-1, 1, 11):
                px, pz = cx + half * s, cz + off + .13 * math.sin(s * 3.1 + k * 2.3) + .05 * math.sin(s * 8 + k)
                high = self.probe.ray_cast(V["Vector"]((px, 95, pz)), V["DOWN"])[0]
                line.append((px, max(66.0 - .3 * (1 - s * s) + .06 * math.sin(k * 1.9), high.y + r * .3 if high is not None and high.y > 65 else 0), pz))
            R.raw(line, np.linspace(r * (1.15 if k % 2 else .75), r * (.75 if k % 2 else 1.15), 11))
        # along the ceiling and round the pillars
        for (px, pz), a0 in (((-675.9, 60.0), .8), ((-675.9, 65.0), 5.2), ((-670.1, 65.0), 3.6)):
            d = np.array([px - cx, pz - cz])
            pts = [(cx + d[0] * .25, 64.55, cz + d[1] * .3), (cx + d[0] * .55, 64.02, cz + d[1] * .6), (px - d[0] / np.hypot(*d) * .95, 63.75, pz - d[1] / np.hypot(*d) * .95)]
            n = 13
            for k in range(n):
                t = a0 + k * .42
                pts.append((px + math.cos(t) * (.76 if k < 2 else .66) * 1.05, 63.3 - k * .26, pz + math.sin(t) * (.76 if k < 2 else .66) * 1.05))
            R.raw(pts, np.linspace(.17, .05, len(pts)))
        for a, l in ((.1, 3.9), (1.9, 3.3), (4.6, 3.4), (5.5, 4.0), (2.6, 2.7)):
            pts = [(cx + math.cos(a) * (.9 + l * s), 64.45 - .32 * min(1, s * 4) + .02 * math.sin(s * 19), cz + math.sin(a) * (1.1 + l * s) + .25 * math.sin(s * 9 + a)) for s in np.linspace(0, 1, 12)]
            R.raw(pts, np.linspace(.16, .045, 12))
        self.roots_into(R, SHARE["HallRoots"], .075, k=.16)

    @staticmethod
    def floor_mesh():
        return np.array([(-679, Y + .035, 56), (-667, Y + .035, 56), (-667, Y + .035, 69), (-679, Y + .035, 69)]), [(0, 3, 2), (0, 2, 1)]

    # ================================================================================ what lies about
    def blocks_about(self):
        g = lambda x, z: self.g.at(x, z)
        rows = ((-677.9, 76.0, 1.05, .9, .8), (-676.5, 76.4, .8, .6, .6), (-675.6, 75.4, .6, .5, .45), (-670.3, 75.9, 1.15, .85, .8), (-668.9, 76.3, .7, .6, .5), (-666.6, 75.6, .9, .8, .65), (-665.0, 76.4, 1.1, .8, .55),
                (-662.7, 76.5, .8, .65, .6), (-661.2, 76.2, .55, .5, .4), (-679.9, 73.0, .7, .6, .5), (-667.9, 74.6, .5, .45, .4), (-658.9, 76.8, .75, .6, .5))
        for k, (x, z, a, b, h) in enumerate(rows):
            y = min(g(x + i, z + j) for i in (-.4, .4) for j in (-.4, .4))
            self.piece("Block_%02d" % (k + 1), x, round(y, 2), z)
            rng = self.rng
            t = rng.uniform(-1.2, 1.2)
            self.box("Stone", W, x - a / 2, x + a / 2, y - .2, y + h, z - b / 2, z + b / 2, WORN if k % 3 else CRACKED, skip=(), jitter=.06, tilt=rng.uniform(-.2, .2), turn=t)
            f = Frame(x, z, (-math.sin(t), math.cos(t)))
            self.solid(f, -a * .46, a * .46, y - .2, y + h * .95, -b * .46, b * .46)
        self.piece("BackDoorRubble", -673.0, Y, 57.2)
        for x, z, s, y in ((-673.6, 56.7, .95, Y), (-672.5, 56.6, 1.0, Y), (-673.1, 57.5, .8, Y), (-672.1, 57.7, .6, Y), (-674.1, 57.6, .55, Y), (-673.0, 56.5, .9, Y + .6), (-673.5, 56.7, .7, Y + 1.15), (-672.5, 56.5, .75, Y + 1.2),
                           (-673.0, 56.3, .8, Y + 1.7), (-673.9, 58.2, .3, Y), (-672.6, 58.3, .28, Y)):
            self.chunk(x, z, s, "Stone", y)
        h = lambda x, z: self.probe.ray_cast(V["Vector"]((x, 95, z)), V["DOWN"])[0].y
        for name, parts in (("Upper_Pillar_1", ((-667.0, 65.4, .95, 2.9, .95, .12),)), ("Upper_Pillar_2", ((-683.2, 65.0, .95, 2.2, .95, -.16),)),
                            ("Upper_Wall", ((-663.9, 64.6, 1.5, 1.5, .8, .05), (-662.2, 64.3, 1.4, 1.05, .8, -.07), (-660.9, 64.0, 1.0, .6, .8, .1)))):
            x, z = parts[0][:2]
            self.piece(name, x, round(h(x, z), 2), z)
            for x, z, a, high, b, lean in parts:
                y = h(x, z)
                self.box("Stone", W, x - a / 2, x + a / 2, y - .7, y + high * .55, z - b / 2, z + b / 2, WORN, skip=(), jitter=.05, tilt=lean, turn=.18)
                if high > 1.2:
                    self.box("Stone", W, x - a / 2 - lean * high * .55, x + a / 2 - lean * high * .55, y + high * .56, y + high, z - b / 2, z + b / 2, CRACKED, skip=(), jitter=.07, tilt=lean * 1.15, turn=.24)
                f = Frame(x, z, (-math.sin(.18), math.cos(.18)))
                self.solid(f, -a / 2, a / 2, y - .7, y + high, -b / 2, b / 2)

    def planted(self):
        """Trees, shrubs and ferns on the rock over the rooms: prefab, place, turn, size. Each finds its own ground."""
        rng, out = self.rng, []
        rng.seed(2027)
        taken = [(t["position"][0], t["position"][2], 3.2) for t in self.trees] + [(CRACK[0], CRACK[1], 2.9), (-667.0, 65.4, 1.4), (-683.2, 65.0, 1.4), (-663.0, 64.4, 1.8)]

        def spots(n, x, z, gap, steep, low, kinds, size, high=90, sunk=.15, patch=None, lean=4):
            got = 0
            for _ in range(n * 40):
                if got == n:
                    break
                px, pz, kind, s, yaw, a, b = rng.uniform(*x), rng.uniform(*z), rng.choice(kinds), rng.uniform(*size), rng.uniform(0, 360), rng.uniform(-lean, lean), rng.uniform(-lean, lean)
                hit = self.probe.ray_cast(V["Vector"]((px, 95, pz)), V["DOWN"])
                if hit[0] is None or hit[1].y < steep or not low < hit[0].y < high or any(math.hypot(px - t[0], pz - t[1]) < max(gap, t[2]) for t in taken):
                    continue
                if lean == 0 and high > 80 and px < -686:                         # leaves don't lie on the mountain's bare rock
                    continue
                if lean == 0 and high > 80 and px > -686 and pz > 66.5:          # not among the roots and over the cornice: it would jut out
                    continue
                if patch and _R["value_noise"](np.array([[px, 0.0, pz]]), 4.0, 31)[0] < patch:
                    continue
                if gap > .8:
                    taken.append((px, pz, gap))
                if lean == 0:                                                     # flat things lie as the rock does
                    t, m = math.radians(yaw), hit[1]
                    u = (m.x * math.cos(t) - m.z * math.sin(t), m.y, m.x * math.sin(t) + m.z * math.cos(t))
                    a, b = math.degrees(math.atan2(u[2], u[1])), -math.degrees(math.asin(max(-1, min(1, u[0]))))
                out.append({"prefab": kind, "position": [round(px, 2), round(hit[0].y - sunk, 2), round(pz, 2)], "euler": [round(a, 1), round(yaw, 1), round(b, 1)], "scale": round(s, 2)})
                got += 1
            return got
        n = spots(15, (-685, -648), (41, 62), 2.9, .7, 66, ("Wood_Fir_L_02", "Mountain_Larch_L", "Wood_Fir_M_01", "Mountain_Larch_M"), (.8, 1.2), sunk=.35)
        n += spots(20, (-686, -648), (54, 71), 1.9, .6, 65.5, ("Wood_Fir_S_01", "Mountain_Larch_S", "Mountain_Larch_M", "Wood_Fir_M_01", "Mountain_Larch_M", "Wood_Dead_M_02"), (.8, 1.4), sunk=.25)
        n += spots(13, (-713, -687), (62, 81), 2.2, .55, 64, ("Wood_Fir_S_01", "Mountain_Larch_S", "Mountain_Larch_M", "Wood_Fir_M_01"), (.7, 1.2), sunk=.35)
        n += spots(9, (-700, -647), (58, 77), 1.3, .5, 64.5, ("Mountain_Shrub",), (1.1, 1.8), sunk=.05, lean=10)
        woody = n
        top = (-713, -647), (44, 78)
        m = spots(80, *top, .7, .84, 64.2, ("Under_LeafLitter", "Under_LeafLitter", "Under_Needles", "Under_Moss"), (.8, 1.5), sunk=-.04, patch=-.3, lean=0)
        m += spots(150, *top, .62, .45, 64.2, ("Under_FernBrown", "Under_FernBrown", "Under_FernGreen", "Under_Straw", "Mountain_Heather", "Mountain_Heather"), (.8, 1.45), sunk=.05, patch=-.2, lean=10)
        m += spots(45, (-686, -652), (69, 77.5), .5, .35, 64.2, ("Under_FernBrown", "Mountain_Heather", "Under_FernGreen"), (.7, 1.2), sunk=.05, lean=14)      # along the brow, seen from below
        lane = [(-681.5, 79, 1.4), (-681.5, 76.5, 1.4), (-679, 74.6, 1.2), (-677, 74.2, 1.2), (-674, 73.5, 1.5), (-674, 75.2, .9)]
        taken += lane
        m += spots(22, (-683.5, -657), (72.5, 77.2), .75, .8, 59.5, ("Under_FernBrown", "Mountain_Heather", "Under_Straw"), (.45, .8), high=60.6, sunk=.04, lean=8)
        del taken[-len(lane):]
        m += spots(20, (-683.5, -657), (71.5, 76.4), .6, .96, 59.5, ("Under_LeafLitter",), (.8, 1.3), high=60.6, sunk=-.02, lean=0)
        print("plants: %d woody, %d low" % (woody, m))
        return out

    # ------------------------------------------------------------------------------------------------
    def build(self):
        near, far = self.cliff()
        self.cliff_mesh = near
        self.piece("Cliff", -673.0, Y, 66.0)
        self.rock("Rock", *near, True)
        self.rock("RockFar", *far, False)
        self.front()
        self.hall()
        self.rooms()
        self.beeches()
        self.hall_roots()
        self.blocks_about()
        self.spots["Terrace"] = [-671.5, Y, 74.9, 330.0]
        self.plants = self.planted()

    def ways(self):
        return {"in": [[-681.5, 60, 79.5], [-681.5, 60, 75.9], [-679.0, 60, 74.85], [-676.2, 60, 74.5], [-674.0, 60, 74.0], [-674.0, 60, 66.3], [-671.6, 60, 65.2], [-671.1, 60, 62.1], [-666, 60, 62.1], [-661, 60, 62.1], [-658.4, 60, 62.1], [-658.2, 60, 69.0], [-656.6, 60, 71.0], [-652.2, 60, 71.0], [-652.1, 60, 74.2]],
                "west": [[-674.0, 60, 66.6], [-677.1, 60, 66.5], [-677.25, 60, 65.0], [-677.1, 60, 62.6], [-676.9, 60, 61.1], [-682.0, 60, 61.1]]}


def materials():
    out = []
    for name, tint in SLOTS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = m.node_tree.nodes.get("Principled BSDF")
        b.inputs["Base Color"].default_value = (*tint, 1.0)
        b.inputs["Roughness"].default_value = 0.9
        m.diffuse_color = (*tint, 1.0)
        out.append(m)
    return out


def main():
    p = Ruins()
    p.build()
    out = os.path.dirname(_HERE)
    col = bpy.data.collections.new(NAME)
    bpy.context.scene.collection.children.link(col)
    mats, objects, near, far, solid = materials(), [], {}, {}, 0
    for piece in p.pieces.values():
        listed = []
        for part, mesh in piece.pop("meshes").items():
            if not mesh.faces:
                continue
            name = piece["name"] + "_" + part
            mesh.mats = [k - MASONRY for k in mesh.mats]
            used = sorted(set(mesh.mats))
            mesh.mats = [used.index(k) for k in mesh.mats]
            o = mesh.to_object(name, [mats[k] for k in used], col)
            if part.startswith(("Rock", "Roots")):
                o.data.set_sharp_from_angle(angle=math.radians(38 if part.startswith("Rock") else 75))
            objects.append(o)
            count = mesh.triangles()
            if part == SOLID:
                solid += count
            else:
                (far if part.endswith("Far") else near)[name] = count
            listed.append({"object": name, "part": part, "nav": "ignore" if part.endswith("Far") else "notWalkable" if part in NOT_WALKABLE else "walk"})
        piece["meshes"] = listed
    export(objects, os.path.join(out, NAME + ".fbx"))
    parts = {"version": 1, "total": sum(near.values()), "farTriangles": sum(far.values()), "solidTriangles": solid, "triangles": {**near, **far}, "slots": [s for s, _ in SLOTS],
             "pieces": list(p.pieces.values()), "trees": p.trees, "plants": p.plants, "lights": p.lights, "spots": p.spots, "ways": p.ways(),
             "rooms": {n: list(r) for n, r in (("Hall", HALL), ("WestRoom", WEST), ("Corridor", CORRIDOR), ("WindowRoom", EAST), ("GorgeRoom", CHAMBER))},
             "doorways": [{"name": n, "position": [x, Y, z], "along": a, "width": w, "height": h} for n, x, z, a, w, h in DOORWAYS],
             "rock": [[-690.0, 38.0]] + [[round(float(x), 2), round(float(z), 2)] for x, z in p.outline() if x >= -690 and z > 38] + [[-640.0, 38.0]],      # where it hides the ground: no tree of the terrain grows there
             "windows": {"WindowRoom": list(WIN_E), "GorgeRoom": list(WIN_G)}}
    with open(os.path.join(out, NAME + ".json"), "w") as f:
        json.dump(parts, f, indent=1)
    for o in objects:
        o.name = NAME + "_" + o.name
    bpy.data.libraries.write(os.path.join(_HERE, NAME + ".blend"), set(objects) | set(mats), fake_user=True)
    return {"pieces": len(p.pieces), "total": parts["total"], "far": parts["farTriangles"], "solid": solid, "by": near}


if __name__ == "__main__":
    try:
        print("pass ruins:", main())
    except Exception:
        import traceback
        traceback.print_exc()
        sys.stdout.flush()
        os._exit(1)
