"""The pass ruins' cliff and roots, modelled as volumes (spec-area-1-pass-ruins). A library of build_pass_ruins.py.

A shape is a field on a grid (numpy, negative inside), turned into a mesh by OpenVDB. World coordinates (x east, y up, z north).
The cliff is then given the beds and breaks of the broken ledge beside it (`Rock.skin` of pass_rocks.py), so that both read as one rock.
"""
import math

import bpy
import numpy as np
import openvdb
from mathutils import Vector
from mathutils.bvhtree import BVHTree


# ---------------------------------------------------------------------------------------- fields
class Field:
    def __init__(self, lo, hi, step):
        self.lo, self.step = np.array(lo, float), step
        self.n = tuple(int(math.ceil((b - a) / step)) + 1 for a, b in zip(lo, hi))
        self.f = np.full(self.n, 9.0, np.float32)

    def axes(self):
        x, y, z = (self.lo[i] + self.step * np.arange(self.n[i], dtype=np.float32) for i in range(3))
        return x[:, None, None], y[None, :, None], z[None, None, :]

    def window(self, lo, hi):
        """The slices of the grid that hold a box, and its axes."""
        i0 = [max(0, int((lo[k] - self.lo[k]) / self.step)) for k in range(3)]
        i1 = [min(self.n[k], int((hi[k] - self.lo[k]) / self.step) + 2) for k in range(3)]
        if any(b <= a for a, b in zip(i0, i1)):
            return None, None
        ax = [self.lo[k] + self.step * np.arange(i0[k], i1[k], dtype=np.float32) for k in range(3)]
        return tuple(slice(a, b) for a, b in zip(i0, i1)), (ax[0][:, None, None], ax[1][None, :, None], ax[2][None, None, :])

    def mesh(self):
        """Closed: the grid's border always counts as outside. World points and quads, facing out."""
        f = self.f
        for k in range(3):
            edge = [slice(None)] * 3
            for end in (0, -1):
                edge[k] = end
                f[tuple(edge)] = np.maximum(f[tuple(edge)], self.step)
        g = openvdb.FloatGrid(9.0)
        g.copyFromArray(f)
        p, q = g.convertToQuads(isovalue=0.0)
        p = np.asarray(p, float) * self.step + self.lo
        q = np.asarray(q, int)
        a, b, c = (p[q[:, k]] for k in range(3))
        if float(np.einsum("ij,ij->i", np.cross(b - a, c - a), a - p.mean(0)).sum()) < 0:     # a volume's signed size tells which way it faces
            q = q[:, ::-1]
        return p, q


def smax(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.maximum(a, b) + h * h * k * .25


def smin(a, b, k):
    return -smax(-a, -b, k)


def polygon(x, z, points):
    """Signed distance in plan to a closed outline, negative inside."""
    best, inside = np.full(np.broadcast(x, z).shape, 1e9), np.zeros(np.broadcast(x, z).shape, bool)
    for (x0, z0), (x1, z1) in zip(points, points[1:] + points[:1]):
        vx, vz = x1 - x0, z1 - z0
        t = np.clip(((x - x0) * vx + (z - z0) * vz) / (vx * vx + vz * vz), 0, 1)
        best = np.minimum(best, np.hypot(x - x0 - t * vx, z - z0 - t * vz))
        if z0 != z1:
            inside ^= ((z0 > z) != (z1 > z)) & (x < vx * (z - z0) / vz + x0)
    return np.where(inside, -best, best)


# ---------------------------------------------------------------------------------------- meshes
def thin(p, faces, triangles):
    """The same surface with fewer triangles."""
    me = bpy.data.meshes.new("thin")
    me.from_pydata([(a, -c, b) for a, b, c in p], [], [tuple(int(i) for i in f) for f in faces])
    o = bpy.data.objects.new("thin", me)
    bpy.context.scene.collection.objects.link(o)
    count = sum(len(f) - 2 for f in faces)
    d = o.modifiers.new("thin", "DECIMATE")
    d.ratio, d.use_collapse_triangulate = min(1.0, triangles / max(count, 1)), True
    got = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    q = np.empty(len(got.vertices) * 3)
    got.vertices.foreach_get("co", q)
    q = q.reshape(-1, 3)
    got.calc_loop_triangles()
    f = [tuple(t.vertices) for t in got.loop_triangles]
    bpy.data.objects.remove(o)
    return np.stack([q[:, 0], q[:, 2], -q[:, 1]], 1), f


def used(p, faces):
    """Drops the points no face uses."""
    f = np.array(faces)
    keep, back = np.unique(f.ravel(), return_inverse=True)
    return p[keep], [tuple(int(i) for i in t) for t in back.reshape(f.shape)]


def whole(p, faces, least):
    """Without the scraps: pieces of fewer faces than `least` that hang on nothing."""
    f = np.array(faces)
    own = np.arange(len(p))
    while True:                                                                 # every point takes the lowest number it is joined to
        low = own[f].min(1)
        new = own.copy()
        for k in range(3):
            np.minimum.at(new, f[:, k], low)
        new = new[new]
        if (new == own).all():
            break
        own = new
    kind, count = np.unique(own[f[:, 0]], return_counts=True)
    return used(p, f[np.isin(own[f[:, 0]], kind[count >= least])])


def tree_of(meshes):
    vs, fs = [], []
    for p, f in meshes:
        n = len(vs)
        vs += [Vector(v) for v in p]
        fs += [tuple(int(i) + n for i in t) for t in f]
    return BVHTree.FromPolygons(vs, fs)


# ---------------------------------------------------------------------------------------- roots
DOWN = Vector((0, -1, 0))


def smooth(points, radii, step=.25, turns=4):
    """A line through points, evened out: no knuckle where it bends over an edge."""
    p, r = np.array(points, float), np.array(radii, float)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
    t = np.linspace(0, s[-1], max(4, int(s[-1] / step)) + 1)
    p, r = np.stack([np.interp(t, s, p[:, k]) for k in range(3)], 1), np.interp(t, s, r)
    for _ in range(turns):
        p[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
        r[1:-1] = (r[:-2] + 2 * r[1:-1] + r[2:]) / 4
    return p, r


class Roots:
    """The foot and the roots of one tree, fused: each root is a line in plan that lies on what is under it and hangs over what it falls from."""

    def __init__(self, ground, noise, seed):
        self.t, self.noise, self.seed, self.lines = ground, noise, seed, []

    def raw(self, points, radii):
        """A root (or a trunk) through points of the world as they are."""
        self.lines.append((np.array(points, float), np.array(radii, float)))

    def height(self, x, z, top=95.0):
        hit = self.t.ray_cast(Vector((x, top, z)), DOWN)
        return hit[0].y if hit[0] is not None else None

    def lay(self, plan, r0, r1, start=None, wiggle=.22, sink=.35, hang=.12, below=95.0, power=.8):
        """plan: (x, z) from the foot outwards. start: points of the world it comes down through before that. below: how high the search for ground starts."""
        q = np.array(plan, float)
        cuts = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))])
        n = max(4, int(cuts[-1] / .28))
        s = np.linspace(0, cuts[-1], n + 1)
        x, z = np.interp(s, cuts, q[:, 0]), np.interp(s, cuts, q[:, 1])
        k = len(self.lines)
        bend = np.minimum(1, np.minimum(s, cuts[-1] - s) / 1.0)
        off = np.stack([s, np.full_like(s, k * 7.7), np.full_like(s, self.seed)], 1)
        dx, dz = np.gradient(x), np.gradient(z)
        l = np.hypot(dx, dz) + 1e-9
        w = wiggle * bend * self.noise(off, 1.5, 3 + k)
        x, z = x - dz / l * w, z + dx / l * w
        pts, last = [list(map(float, p)) for p in (start or [])], None
        for a, c in zip(x, z):
            h = self.height(a, c, below)
            if h is None:
                continue
            r = r0 if last is None else r0 + (r1 - r0) * .5
            y = h + r * (1 - sink) * .6
            if last is not None and last - y > .4:                              # it goes out to where there is nothing, then down
                m = int((last - y) / .3)
                pts += [[a, last - (last - y) * i / m, c] for i in range(m)]
            pts.append([float(a), y, float(c)])
            last = y
        p = np.array(pts)
        cum = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
        r = r0 + (r1 - r0) * (cum / cum[-1]) ** power
        first = len(start or [])
        for turn in range(5):
            for _ in range(2):
                p[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
            for i in range(first, len(p)):                                      # never further in the rock than it is sunk, a little off it where it hangs
                co, no, _, d = self.t.find_nearest(Vector(p[i]))
                side = (Vector(p[i]) - co).dot(no)
                d = d if side >= 0 else -d
                want = r[i] * (1 - 2 * sink * .6) if abs(no.y) > .6 else r[i] * (1 - sink) + hang * .3
                if d < want:
                    p[i] += np.array(no) * min(want - d, .6)
        self.lines.append((p, r * (1 + .1 * self.noise(np.stack([cum, cum * 0 + k, cum * 0], 1), .9, 5 + k))))
        return p

    def mesh(self, step, k, triangles):
        """Points, triangles and UVs (metres round and along) of the fused roots."""
        lo = np.min([(p - r[:, None]).min(0) for p, r in self.lines], 0) - .4
        hi = np.max([(p + r[:, None]).max(0) for p, r in self.lines], 0) + .4
        F = Field(lo, hi, step)
        for p, r in self.lines:
            at, ax = F.window((p - r[:, None]).min(0) - .35, (p + r[:, None]).max(0) + .35)
            own = np.full(tuple(a.size for a in ax), 9.0, np.float32)
            base = np.array([float(a.flat[0]) for a in ax])
            for a, b, ra, rb in zip(p, p[1:], r, r[1:]):
                m = max(ra, rb) + .35
                i0 = np.maximum(((np.minimum(a, b) - m - base) / step).astype(int), 0)
                i1 = ((np.maximum(a, b) + m - base) / step).astype(int) + 2
                sl = tuple(slice(u, v) for u, v in zip(i0, i1))
                X, Y, Z = ax[0][sl[0]] - a[0], ax[1][:, sl[1]] - a[1], ax[2][:, :, sl[2]] - a[2]
                v = b - a
                t = np.clip((X * v[0] + Y * v[1] + Z * v[2]) / max(v @ v, 1e-9), 0, 1)
                d = np.sqrt((X - t * v[0]) ** 2 + (Y - t * v[1]) ** 2 + (Z - t * v[2]) ** 2) - (ra + (rb - ra) * t)
                own[sl] = np.minimum(own[sl], d.astype(np.float32))
            F.f[at] = smin(F.f[at], own, k)
        q, f = F.mesh()
        q, f = thin(q, f, triangles)
        return q, f, self.unwrap(q, f)

    def unwrap(self, q, faces):
        """Bark runs along the nearest root and round it; a seam only where two roots meet."""
        f = np.array(faces)
        mid = q[f].mean(1)
        best, who = np.full(len(f), 1e9), np.zeros(len(f), int)
        rows = []
        for k, (p, r) in enumerate(self.lines):
            t = np.gradient(p, axis=0)
            t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9
            u = np.cross(t[0], (0, 0, 1.0) if abs(t[0][2]) < .8 else (1.0, 0, 0))
            side = []
            for d in t:                                                         # carried along without a twist
                u = u - d * (u @ d)
                u /= np.linalg.norm(u) + 1e-9
                side.append(u.copy())
            side = np.array(side)
            s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
            rows.append((p, r, side, np.cross(t, side), s, max(1, round(2 * math.pi * float(np.mean(r)) / 1.1))))
            d, _ = self.near(mid, p, r)
            better = d < best
            best[better], who[better] = d[better], k
        uv = np.zeros((len(f), 3, 2))
        for k, (p, r, a, b, s, turns) in enumerate(rows):
            on = np.nonzero(who == k)[0]
            if not len(on):
                continue
            def place(v):
                _, (i, t) = self.near(v, p, r)
                o = v - (p[i] + (p[i + 1] - p[i]) * t[:, None])
                return np.arctan2((o * b[i]).sum(1), (o * a[i]).sum(1)), s[i] + (s[i + 1] - s[i]) * t
            m, _ = place(mid[on])
            for c in range(3):
                g, along = place(q[f[on, c]])
                g = m + (g - m + math.pi) % (2 * math.pi) - math.pi
                uv[on, c] = np.stack([g / (2 * math.pi) * turns + k * .37, along / 1.8 + k * .61], 1)
        return uv

    @staticmethod
    def near(v, p, r):
        d = np.empty((len(v), len(p) - 1), np.float32)
        ts = np.empty_like(d)
        for i in range(len(p) - 1):
            w = p[i + 1] - p[i]
            t = np.clip(((v - p[i]) @ w) / max(w @ w, 1e-9), 0, 1)
            d[:, i] = np.linalg.norm(v - p[i] - t[:, None] * w, axis=1) - (r[i] + (r[i + 1] - r[i]) * t)
            ts[:, i] = t
        i = d.argmin(1)
        k = np.arange(len(v))
        return d[k, i], (i, ts[k, i])
