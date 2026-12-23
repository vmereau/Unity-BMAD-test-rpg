"""Palisade foot: what men left, and what holds the ground, at the foot of the camp's log walls. Shoring boards and
a pole revetment, a wattle hurdle, three hangs of roots for the steep banks; a wheelbarrow, spare logs, offcuts and
the stub of an old log for the flat stretches.

Run in Blender (5.x):  blender -b -P build_palisade_foot.py

Writes ../PalisadeFoot.fbx and PalisadeFoot.blend (the built objects only: this script is the source). The mesh
helpers, the shared materials and the FBX export are the warehouse's, loaded as a library.

Each object stands on its own origin: y up from the ground, x along the wall or the bank, +z away from it. Roots hang
from their origin. docs/World/Areas/area-001/palisade-foot.json says where they go (kit "...fbx#Name").
"""
import math
import os
import random
import runpy

import bpy

_HERE = os.path.dirname(os.path.abspath(__file__))
_LIB = runpy.run_path(os.path.join(os.path.dirname(os.path.dirname(_HERE)), "warehouse", "Source~", "build_warehouse.py"), run_name="warehouse_lib")
Mesh, materials, export, to_blender = (_LIB[n] for n in ("Mesh", "materials", "export", "to_blender"))
WOOD, FRAME, IRON, ROPE = (_LIB[n] for n in ("WOOD", "FRAME", "IRON", "ROPE"))
OWN = (("Pf_Root", (0.2, 0.15, 0.11, 1.0)), ("Pf_Log", (0.4, 0.32, 0.25, 1.0)), ("Pf_New", (0.72, 0.6, 0.42, 1.0)))
ROOT, LOG, NEW = 10, 11, 12


def add(a, b, k=1.0):
    return tuple(a[i] + b[i] * k for i in range(3))


def unit(v):
    n = math.sqrt(sum(c * c for c in v)) or 1.0
    return tuple(c / n for c in v)


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def tube(m, points, radii, mat, sides=6, v_tile=1.0, u_span=0.4, caps=True):
    """A bent round piece through `points`, its thickness given at each: rods, roots, handles."""
    base, along, frames = len(m.verts), [0.0], []
    side = None
    for i, p in enumerate(points):
        ahead = points[min(i + 1, len(points) - 1)]
        behind = points[max(i - 1, 0)]
        ax = unit(add(ahead, behind, -1.0))
        side = cross(ax, side) if side else cross(ax, (0.0, 1.0, 0.0) if abs(ax[1]) < 0.9 else (1.0, 0.0, 0.0))
        side = unit(side)
        other = cross(ax, side)
        side = unit(cross(other, ax))
        frames.append((side, other))
        if i:
            along.append(along[-1] + math.dist(points[i - 1], p))
    shift = m.rng.random()
    for i, p in enumerate(points):
        s, o = frames[i]
        for k in range(sides):
            a = 2.0 * math.pi * k / sides
            q = add(add(p, s, math.cos(a) * radii[i]), o, math.sin(a) * radii[i])
            m.verts.append(to_blender(q))
    for i in range(len(points) - 1):
        for k in range(sides):
            n = (k + 1) % sides
            quad = [base + i * sides + k, base + i * sides + n, base + (i + 1) * sides + n, base + (i + 1) * sides + k]
            uv = [(shift + u_span * a, along[j] / v_tile) for a, j in ((k / sides, i), ((k + 1) / sides, i), ((k + 1) / sides, i + 1), (k / sides, i + 1))]
            c = to_blender(points[i])
            p0, p1, p2 = (m.verts[j] for j in quad[:3])
            e1, e2 = add(p1, p0, -1.0), add(p2, p0, -1.0)
            if sum(x * y for x, y in zip(cross(e1, e2), add(p0, c, -1.0))) < 0:
                quad.reverse()
                uv.reverse()
            m.faces.append(quad)
            m.uvs.append(uv)
            m.mats.append(mat)
            m.smooth.append(True)
    if caps:
        for i in (0, len(points) - 1):
            cap = [base + i * sides + k for k in range(sides)]
            c, inner = to_blender(points[i]), to_blender(points[1] if i == 0 else points[i - 1])
            p0, p1, p2 = (m.verts[j] for j in cap[:3])
            if sum(x * y for x, y in zip(cross(add(p1, p0, -1.0), add(p2, p0, -1.0)), add(c, inner, -1.0))) < 0:
                cap.reverse()
            m.faces.append(cap)
            m.uvs.append([(0.5 + 0.03 * math.cos(2 * math.pi * k / sides), 0.5 + 0.03 * math.sin(2 * math.pi * k / sides)) for k in range(sides)])
            m.mats.append(mat)
            m.smooth.append(False)


class Foot:
    def __init__(self, seed=307):
        self.rng = random.Random(seed)
        self.meshes = {}

    def new(self, name):
        self.meshes[name] = Mesh(self.rng)
        return self.meshes[name]

    def cut_log(self, m, a, b, radius, rings=4, tip=None):
        """A piece of palisade log with pale sawn or axed ends; `tip` draws the end at b to a point over that length."""
        axis = unit(add(b, a, -1.0))
        if tip:
            shoulder = add(b, axis, -tip)
            m.log(a, shoulder, radius, LOG, sides=9, rings=rings, wobble=0.012)
            tube(m, [add(shoulder, axis, -0.01), add(shoulder, axis, tip * 0.55), b], [radius * 0.97, radius * 0.6, radius * 0.08], NEW, sides=9)
        else:
            m.log(a, b, radius, LOG, sides=9, rings=rings, wobble=0.012)
            m.log(add(b, axis, -0.02), add(b, axis, 0.006), radius * 0.9, NEW, sides=9, rings=2, wobble=0.0)
        m.log(add(a, axis, 0.02), add(a, axis, -0.006), radius * 0.9, NEW, sides=9, rings=2, wobble=0.0)

    # -- holding the banks ---------------------------------------------------------------------------
    def shoring_boards(self):
        """3.2 m of split boards behind four stakes, 1.35 m high: sagged, one board gone."""
        m, r = self.new("Shoring_Boards"), self.rng
        lean = 0.13
        for x, top in ((-1.42, 1.5), (-0.5, 1.62), (0.46, 1.4), (1.36, 1.56)):
            m.log((x, -0.5, 0.1 + lean * 0.5), (x + r.uniform(-0.04, 0.04), top, 0.1 - lean * top), 0.055, FRAME, sides=7, rings=4, wobble=0.012)
        y = -0.06
        for row in range(6):
            w = r.uniform(0.2, 0.27)
            if row != 4:
                x0, x1 = -1.62 - r.uniform(0.0, 0.18), 1.6 + r.uniform(0.0, 0.2)
                if row == 3:
                    x1 = 0.62
                sag, twist = r.uniform(-0.025, 0.02), r.uniform(-0.02, 0.02)
                m.box((x0, y, 0.0), (x1, y + w - 0.012, 0.04), 0, WOOD,
                      skew=lambda c, s=sag, t=twist: [c[0], c[1] + s * (c[0] / 1.6), c[2] - lean * c[1] + t * c[0]])
            y += w

    def shoring_poles(self):
        """2.6 m of round poles laid one on the other behind three stakes, 0.9 m high."""
        m, r = self.new("Shoring_Poles"), self.rng
        for x, top in ((-1.05, 1.12), (0.1, 1.0), (1.08, 1.2)):
            m.log((x, -0.45, 0.2), (x + r.uniform(-0.05, 0.05), top, 0.06), 0.05, FRAME, sides=7, rings=4, wobble=0.012)
        y = 0.03
        for row in range(6):
            rad = r.uniform(0.07, 0.095)
            x0, x1 = -1.3 - r.uniform(0.0, 0.25), 1.28 + r.uniform(0.0, 0.25)
            z = 0.06 - 0.14 * y
            m.log((x0, y + rad + r.uniform(-0.02, 0.02), z), (x1, y + rad + r.uniform(-0.02, 0.02), z), rad, FRAME, sides=7, rings=5, wobble=0.02)
            y += rad * 1.85

    def hurdle(self):
        """2.4 m of wattle: rods woven round seven stakes, 1.05 m high, the top rods come loose at one end."""
        m, r = self.new("Hurdle"), self.rng
        xs = [-1.14 + 0.38 * i for i in range(7)]
        lean = 0.1
        for x in xs:
            tube(m, [(x, -0.4, 0.04), (x + r.uniform(-0.02, 0.02), 0.5, 0.0), (x + r.uniform(-0.03, 0.03), r.uniform(1.1, 1.28), -lean)],
                 [0.028, 0.025, 0.02], FRAME, sides=6)
        rows = 19
        for row in range(rows):
            y = 0.02 + row * 0.055
            short = r.uniform(0.3, 0.9) if row > rows - 4 else 0.0
            phase = 1.0 if row % 2 else -1.0
            points, radii = [], []
            x0, x1 = xs[0] - r.uniform(0.05, 0.16), xs[-1] + r.uniform(0.05, 0.16) - short
            steps = 24
            for i in range(steps + 1):
                x = x0 + (x1 - x0) * i / steps
                weave = math.cos(math.pi * (x - xs[0]) / 0.38) * phase * 0.034
                points.append((x, y + r.uniform(-0.006, 0.006) + 0.012 * math.sin(x * 2.0 + row), weave - lean * max(0.0, y - 0.5) * 1.6))
                radii.append(0.0165 * (1.1 - 0.35 * i / steps if row % 2 else 0.75 + 0.35 * i / steps))
            tube(m, points, radii, FRAME if row % 5 else WOOD, sides=4, u_span=0.15)

    def roots(self, name, count, length, spread):
        """Roots washed out of a bank: they leave it at the origin, run over the lip and hang down its face (+z out)."""
        m, r = self.new(name), self.rng
        for i in range(count):
            x = (i / max(1, count - 1) - 0.5) * spread * 0.5 + r.uniform(-0.1, 0.1)
            thick = r.uniform(0.022, 0.06) * (1.25 if i % 3 == 0 else 0.8)
            self._root(m, (x, 0.05, -0.35), (x * 0.9, -0.15, 0.55), length * r.uniform(0.5, 1.0), thick, spread, 0)

    def _root(self, m, start, heading, length, thick, spread, depth):
        r = self.rng
        steps = 6 if depth else 8
        p, h, points, radii = start, unit(heading), [start], [thick]
        for k in range(1, steps + 1):
            t = k / steps
            pull = (r.uniform(-0.5, 0.5), -1.3 if t > 0.2 else -0.1, r.uniform(-0.35, 0.18) if t > 0.3 else 0.3)
            h = unit(add(h, pull, 0.75))
            p = add(p, h, length / steps)
            points.append((p[0], p[1], max(p[2], -0.02 if t > 0.25 else -0.4)))
            radii.append(thick * (1.0 - 0.82 * t) + 0.004)
            if depth < 2 and k in (2, 4, 5) and r.random() < 0.7:
                side = r.choice((-1.0, 1.0))
                self._root(m, points[-1], (side * 0.9, -0.5, 0.15), length * (1.0 - t) * r.uniform(0.5, 0.95), radii[-1] * 0.62, spread, depth + 1)
        tube(m, points, radii, ROOT, sides=6 if depth == 0 else 4, caps=False)

    # -- left lying about ----------------------------------------------------------------------------
    def barrow(self):
        """A one-wheeled barrow, 1.9 m long, its handles toward +x, a board of its tray split."""
        m = self.new("Barrow")
        for side in (-1.0, 1.0):
            tube(m, [(-0.72, 0.24, side * 0.1), (0.0, 0.36, side * 0.21), (0.55, 0.42, side * 0.27), (1.1, 0.47, side * 0.3)],
                 [0.034, 0.036, 0.034, 0.024], FRAME, sides=6)
            m.beam((0.48, 0.43, side * 0.27), (0.56, 0.0, side * 0.31), 0.05, 0.05, FRAME)
            m.beam((-0.26, 0.33, side * 0.2), (0.62, 0.72, side * 0.33), 0.03, 0.03, FRAME)
        for i, (x0, x1) in enumerate(((-0.24, -0.02), (0.0, 0.2), (0.22, 0.41), (0.43, 0.6))):
            y = 0.385 + 0.06 * (x0 + 0.24)
            m.box((x0, y, -0.29), (x1, y + 0.025, 0.29 if i != 2 else 0.17), 2, WOOD)
        for side in (-1.0, 1.0):
            for k in range(2):
                m.box((-0.28, 0.4 + k * 0.15, side * 0.27 - 0.012), (0.64, 0.54 + k * 0.15, side * 0.27 + 0.012), 0, WOOD,
                      skew=lambda c, s=side: [c[0], c[1] + 0.07 * c[0], c[2] + s * (c[1] - 0.4) * 0.28])
        m.box((-0.3, 0.39, -0.3), (-0.275, 0.66, 0.3), 2, WOOD, skew=lambda c: [c[0] - (c[1] - 0.39) * 0.25, c[1], c[2] * (1.0 + (c[1] - 0.39) * 0.3)])
        wheel, radius, segs = (-0.72, 0.235, 0.0), 0.235, 18
        tube(m, [(wheel[0], wheel[1], -0.03), (wheel[0], wheel[1], 0.03)], [radius, radius], WOOD, sides=segs, u_span=1.0)
        for side in (-1.0, 1.0):
            m.box((wheel[0] - 0.19, wheel[1] - 0.035, side * 0.03), (wheel[0] + 0.19, wheel[1] + 0.035, side * 0.05), 0, FRAME)
        tube(m, [(wheel[0], wheel[1], -0.15), (wheel[0], wheel[1], 0.15)], [0.028, 0.028], IRON, sides=7)

    def spare_logs(self):
        """Three palisade logs waiting on two baulks, 4.6 m long, pointed one way."""
        m, r = self.new("Spare_Logs"), self.rng
        for x in (-1.3, 1.35):
            m.log((x, 0.05, -0.5), (x + 0.08, 0.05, 0.55), 0.075, FRAME, sides=7, rings=3, wobble=0.01)
        for z, y, x in ((-0.27, 0.26, 0.0), (0.03, 0.27, 0.15), (0.32, 0.25, -0.12)):
            self.cut_log(m, (-2.2 + x, y, z + r.uniform(-0.03, 0.03)), (2.35 + x, y, z + r.uniform(-0.03, 0.03)), 0.135, rings=6, tip=0.42)

    def offcuts(self):
        """Sawn ends of logs, a split half and the chips round them."""
        m, r = self.new("Offcuts"), self.rng
        self.cut_log(m, (-0.42, 0.1, 0.05), (0.02, 0.11, 0.2), 0.125, rings=3)
        self.cut_log(m, (0.3, 0.0, -0.16), (0.32, 0.29, -0.15), 0.14, rings=3)
        self.cut_log(m, (0.2, 0.09, 0.42), (0.62, 0.1, 0.2), 0.11, rings=3)
        for i in range(16):
            a, d = r.uniform(0, 6.28), r.uniform(0.25, 0.95)
            x, z, w = d * math.cos(a), d * math.sin(a), r.uniform(0.03, 0.09)
            t = r.uniform(0, 6.28)
            ax, az = (math.cos(t), r.uniform(-0.12, 0.12), math.sin(t)), None
            ax = unit(ax)
            az = unit(cross(ax, (0.0, 1.0, 0.0)))
            m.framed((x, 0.012, z), ax, cross(az, ax), az, (w, 0.007, w * 0.45), 0, NEW)

    def stub(self):
        """An old log sawn off low, rotted and split, left where the wall was moved."""
        m = self.new("Stub")
        m.log((0.0, -0.3, 0.0), (0.02, 0.34, 0.02), 0.14, LOG, sides=9, rings=4, wobble=0.012)
        for a, h in ((0.4, 0.46), (1.6, 0.4), (3.0, 0.5), (4.6, 0.38)):
            x, z = 0.085 * math.cos(a), 0.085 * math.sin(a)
            tube(m, [(x, 0.28, z), (x * 1.05, h, z * 1.05)], [0.045, 0.006], LOG, sides=5)

    def build(self):
        self.shoring_boards()
        self.shoring_poles()
        self.hurdle()
        self.roots("Roots_A", 5, 1.5, 1.6)
        self.roots("Roots_B", 7, 1.1, 2.4)
        self.roots("Roots_C", 3, 2.2, 0.8)
        self.barrow()
        self.spare_logs()
        self.offcuts()
        self.stub()


def main():
    foot = Foot()
    foot.build()
    col = bpy.data.collections.new("PalisadeFoot")
    bpy.context.scene.collection.children.link(col)
    mats = materials()
    for name, tint in OWN:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.diffuse_color = tint
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = tint
        mats.append(m)
    objects = [mesh.to_object(name, mats, col) for name, mesh in foot.meshes.items()]
    export(objects, os.path.join(os.path.dirname(_HERE), "PalisadeFoot.fbx"))
    bpy.data.libraries.write(os.path.join(_HERE, "PalisadeFoot.blend"), set(objects) | set(mats), fake_user=True)
    return {name: mesh.triangles() for name, mesh in foot.meshes.items()}


if __name__ == "__main__":
    print("palisade foot:", main())
