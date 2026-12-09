"""Spider cave, natural lower part: the stream-carved shell (spec-area-1-design-cave-stream).

Run in Blender (5.x):  blender -b -P build_cave_shell.py
or from a session:      runpy.run_path(r"...\\build_cave_shell.py", run_name="__main__")

Reads   docs/World/Areas/area-001/wilds.json  -> cave (tunnel line, chamber) and cave.shell (outline, heights, channel,
        pool, noise)
Writes  ../CaveShell.fbx (two meshes: `Shell`, the rock, and `Water`, the channel's and pool's) and CaveShell.blend (the built object only: this script is the source).

The shell is a blockout, flat grey: a walk floor and a vault over one footprint (the tunnel's band from the mouth plus
the chamber's outline), joined along the footprint's edge so the volume is closed everywhere but at the mouth. The
vault rises from the floor at the edge (a quarter ellipse over edge_run metres), so walls and roof are one surface.
The floor climbs from the mouth to the chamber, with the channel and the spring pool cut into it.

Frame: Unity world metres (x east, y up, z north) less the mouth's (x, z): Sites places the model at (mouth.x, 0,
mouth.z), unrotated. `to_blender` converts each vertex so the FBX (-Z forward, Y up, Apply Transform) arrives in
that frame (as the camp models: Camp/CLAUDE.md -> Custom pieces).
"""
import json
import math
import os
import random

import bpy
import bmesh

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", "..", ".."))
WILDS = os.path.join(ROOT, "docs", "World", "Areas", "area-001", "wilds.json")
OUT = os.path.join(os.path.dirname(HERE), "CaveShell.fbx")
BLEND = os.path.join(HERE, "CaveShell.blend")
NAME = "Shell"
MOUTH_LIP = 1.0          # the floor starts this far outside the mouth point, past the terrain hole's edge
VAULT_LIP = 0.5          # the vault starts this far out, inside the hole (out of it, it would stand in the open)
BLOCK_EASE = 1.5         # metres round the ancient block over which the vault comes down from the block's top


def to_blender(p):
    return (-p[0], -p[2], p[1])


def smooth(v, a, b):
    if b <= a:
        return 1.0 if v >= b else 0.0
    t = min(1.0, max(0.0, (v - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def seg_dist(p, a, b):
    ax, az = a
    dx, dz = b[0] - ax, b[1] - az
    ll = dx * dx + dz * dz
    raw = ((p[0] - ax) * dx + (p[1] - az) * dz) / ll if ll > 0 else 0.0
    t = min(1.0, max(0.0, raw))
    return math.hypot(p[0] - ax - t * dx, p[1] - az - t * dz), t, raw, math.sqrt(ll)


def line_dist(p, line):
    """Distance, metres along, and the raw projection on the first segment (< 0: behind the start)."""
    best, along, walked, first = 1e9, 0.0, 0.0, 0.0
    for i in range(1, len(line)):
        d, t, raw, length = seg_dist(p, line[i - 1], line[i])
        if i == 1:
            first = raw
        if d < best:
            best, along = d, walked + t * length
        walked += length
    return best, along, first


def length_of(line):
    return sum(math.dist(line[i - 1], line[i]) for i in range(1, len(line)))


def lerp_along(values, line, along):
    walked = 0.0
    for i in range(1, len(line)):
        length = math.dist(line[i - 1], line[i])
        if along <= walked + length or i == len(line) - 1:
            t = min(1.0, max(0.0, (along - walked) / length)) if length > 0 else 0.0
            return values[i - 1] + (values[i] - values[i - 1]) * t
        walked += length
    return values[0]


def inside_polygon(p, poly):
    x, z = p
    hit = False
    j = len(poly) - 1
    for i in range(len(poly)):
        xi, zi = poly[i]
        xj, zj = poly[j]
        if (zi > z) != (zj > z) and x < (xj - xi) * (z - zi) / (zj - zi) + xi:
            hit = not hit
        j = i
    return hit


class Noise:
    """Smooth value noise from a seeded lattice (no Blender noise module, so a run is the same everywhere)."""

    def __init__(self, seed, scale):
        self.rng = random.Random(seed)
        self.scale = scale
        self.cache = {}

    def lattice(self, i, j):
        key = (i, j)
        if key not in self.cache:
            self.cache[key] = self.rng.random() * 2.0 - 1.0
        return self.cache[key]

    def __call__(self, x, z):
        x, z = x / self.scale, z / self.scale
        i, j = math.floor(x), math.floor(z)
        fx, fz = x - i, z - j
        sx, sz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
        a = self.lattice(i, j) + (self.lattice(i + 1, j) - self.lattice(i, j)) * sx
        b = self.lattice(i, j + 1) + (self.lattice(i + 1, j + 1) - self.lattice(i, j + 1)) * sx
        return a + (b - a) * sz


def build():
    with open(WILDS, encoding="utf-8") as f:
        cave = json.load(f)["cave"]
    shell = cave["shell"]
    tunnel = [tuple(p) for p in cave["tunnel"]]
    mouth = tunnel[0]
    tunnel_len = length_of(tunnel)
    chamber = cave["chamber"]
    outline = [tuple(p) for p in shell["outline"]]
    half = shell["half_width"]
    heights = shell["heights"]
    if len(tunnel) < 2 or any(math.dist(tunnel[i - 1], tunnel[i]) < 0.01 for i in range(1, len(tunnel))):
        raise ValueError("cave.tunnel needs two or more distinct points")
    if len(heights) != len(tunnel):
        raise ValueError(f"shell.heights needs one value per tunnel point ({len(tunnel)}), has {len(heights)}")
    run_tunnel, run_chamber = shell["edge_run"]
    channel = shell["channel"]
    channel_line = [tuple(p) for p in channel["line"]]
    if len(channel_line) < 2 or any(math.dist(channel_line[i - 1], channel_line[i]) < 0.01 for i in range(1, len(channel_line))):
        raise ValueError("shell.channel.line needs two or more distinct points")
    pool = shell["pool"]
    cell = shell["cell"]
    rough = shell["noise"]
    noise_a, noise_b = Noise(shell["seed"], 2.2), Noise(shell["seed"] + 1, 0.9)
    # The ancient block stands out of the chamber's north wall: over it the vault is lifted above the slot's top and its
    # edge is left open, both hidden inside the block, so the slot opens into the chamber with nothing in front of it.
    ledge, block = cave["ledge"], cave.get("block")
    if not block:
        raise ValueError("cave.block is needed: the vault opens only over the block, so without one the slot is shut")
    if block:
        bx0, bx1 = ledge["x"] - block["width"] * 0.5, ledge["x"] + block["width"] * 0.5
        bfront = chamber["z"] + chamber["d"] * 0.5 - block["front"]
        btop = ledge["floor"] + ledge["h"] + 0.5

    def block_lift(p):
        """0..1: how far the vault at p is lifted to the block's top (1 over the block, easing out round it)."""
        if not block:
            return 0.0
        out_x = max(bx0 - p[0], p[0] - bx1, 0.0)
        return (1.0 - smooth(out_x, 0.0, BLOCK_EASE)) * smooth(p[1], bfront - BLOCK_EASE, bfront)

    def in_block(p):
        return bool(block) and bx0 + 0.5 <= p[0] <= bx1 - 0.5 and p[1] > bfront

    def in_chamber(p):
        return inside_polygon(p, outline)

    def in_tunnel(p):
        d, _, first = line_dist(p, tunnel)
        return d <= half and first * length_of(tunnel[:2]) >= -MOUTH_LIP

    def inside(p):
        return in_chamber(p) or in_tunnel(p)

    def walk_floor(p):
        if in_chamber(p):
            return chamber["floor"]
        _, along, _ = line_dist(p, tunnel)
        return shell["mouth_floor"] + (chamber["floor"] - shell["mouth_floor"]) * min(1.0, along / tunnel_len)

    def floor(p):
        y = walk_floor(p)
        dc, _, _ = line_dist(p, channel_line)
        w = channel["width"] * 0.5
        y -= channel["depth"] * (1.0 - smooth(dc, w - 0.25, w + 0.3))
        dp = math.hypot(p[0] - pool["x"], p[1] - pool["z"])
        y -= max(0.0, pool["depth"] * (1.0 - smooth(dp, 0.0, pool["radius"])) - channel["depth"] * (1.0 - smooth(dc, w - 0.25, w + 0.3)))
        return y

    def vault(p):
        """(height of the vault at the middle, metres over which it rises from the edge)."""
        _, along, _ = line_dist(p, tunnel)
        h_t = lerp_along(heights, tunnel, along)
        if in_chamber(p):
            return shell["chamber_height"], run_chamber
        return h_t, run_tunnel

    # ---- the footprint on a grid --------------------------------------------------------------------------------
    xs = [p[0] for p in outline] + [p[0] for p in tunnel]
    zs = [p[1] for p in outline] + [p[1] for p in tunnel]
    x0, x1 = min(xs) - half - 1.0, max(xs) + 1.0
    z0, z1 = min(zs) - half - 1.0, max(zs) + half + 1.0
    nx, nz = int((x1 - x0) / cell) + 2, int((z1 - z0) / cell) + 2

    def at(i, j):
        return (x0 + i * cell, z0 + j * cell)

    cells = set()
    for i in range(nx - 1):
        for j in range(nz - 1):
            c = (x0 + (i + 0.5) * cell, z0 + (j + 0.5) * cell)
            if inside(c):
                cells.add((i, j))

    corners = {}
    for (i, j) in cells:
        for c in ((i, j), (i + 1, j), (i, j + 1), (i + 1, j + 1)):
            corners.setdefault(c, 0)
            corners[c] += 1
    edge = {c for c, n in corners.items() if n < 4}

    # The mouth: corners on the open end are not joined floor-to-vault.
    into = ((tunnel[1][0] - mouth[0]), (tunnel[1][1] - mouth[1]))
    norm = math.hypot(*into)
    into = (into[0] / norm, into[1] / norm)

    def out_of(c):
        p = at(*c)
        return (p[0] - mouth[0]) * into[0] + (p[1] - mouth[1]) * into[1]

    def at_mouth(c):
        return out_of(c) < -VAULT_LIP + cell * 1.01

    def is_open(c):
        return at_mouth(c) or in_block(at(*c))

    side_edge = [at(*c) for c in edge if not is_open(c)]

    def edge_distance(p):
        best = 1e9
        for q in side_edge:
            d = (p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2
            if d < best:
                best = d
        return math.sqrt(best)

    # ---- vertices --------------------------------------------------------------------------------------------------
    bm = bmesh.new()
    floor_v, vault_v = {}, {}
    for c in corners:
        p = at(*c)
        jitter = (noise_b(p[0] + 31.0, p[1]) * cell * 0.3, noise_b(p[0], p[1] - 17.0) * cell * 0.3)
        q = (p[0] + jitter[0], p[1] + jitter[1]) if c not in edge else p
        fy = floor(q)
        floor_v[c] = bm.verts.new(to_blender((q[0] - mouth[0], fy, q[1] - mouth[1])))
        if c in edge and not is_open(c):
            vault_v[c] = floor_v[c]
            continue
        if out_of(c) < -VAULT_LIP - 1e-6:
            continue   # the floor's apron outside the hole: no vault over it
        top, run = vault(q)
        d = edge_distance(q)
        k = min(1.0, d / run)
        rise = top * math.sqrt(max(0.0, 1.0 - (1.0 - k) ** 2))
        bumps = (noise_a(q[0], q[1]) * 0.7 + noise_b(q[0], q[1]) * 0.3) * rough * min(1.0, d / 1.2)
        base = walk_floor(q)
        y = base + max(0.4, rise + bumps)
        lift = block_lift(q)
        if lift > 0.0:
            y = y + (max(y, btop) - y) * lift
        vault_v[c] = bm.verts.new(to_blender((q[0] - mouth[0], y, q[1] - mouth[1])))

    for (i, j) in cells:
        quad = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
        f = bm.faces.new([floor_v[c] for c in quad])
        f.material_index = 0
        if any(c not in vault_v for c in quad) or all(vault_v[c] is floor_v[c] for c in quad):
            continue   # a cell with every corner on the edge: its vault would lie on its floor
        g = bm.faces.new([vault_v[c] for c in reversed(quad)])
        g.material_index = 0
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.normal_update()

    # Floor faces look up, vault faces look down (Blender +Z is Unity +Y): set each by its own place, not by winding.
    for f in bm.faces:
        centre = f.calc_center_median()
        is_floor = all(abs(v.co.z - floor(( -v.co.x + mouth[0], -v.co.y + mouth[1]))) < 1e-3 for v in f.verts)
        if (f.normal.z < 0) == is_floor:
            f.normal_flip()
    bm.normal_update()

    mesh = bpy.data.meshes.new(NAME)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(NAME, mesh)
    mat = bpy.data.materials.get("Cave_Rock") or bpy.data.materials.new("Cave_Rock")
    mat.diffuse_color = (0.42, 0.41, 0.39, 1.0)
    mesh.materials.append(mat)
    for poly in mesh.polygons:
        poly.use_smooth = True
    return obj, build_water(channel_line, channel, pool, walk_floor, mouth)


def build_water(line, channel, pool, walk_floor, mouth):
    """The channel's and the pool's water: a ribbon along the channel and a disc on the pool, visual only (flat blue)."""
    bm = bmesh.new()
    half = channel["width"] * 0.5 - 0.05
    level = -channel["depth"] + channel["water"]
    total = length_of(line)
    samples = max(2, int(total / 0.5) + 1)
    rows = []
    for k in range(samples):
        along = total * k / (samples - 1)
        walked = 0.0
        for i in range(1, len(line)):
            seg = math.dist(line[i - 1], line[i])
            if along <= walked + seg or i == len(line) - 1:
                t = min(1.0, max(0.0, (along - walked) / seg))
                a, b = line[i - 1], line[i]
                break
            walked += seg
        p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        d = ((b[0] - a[0]) / seg, (b[1] - a[1]) / seg)
        side = (-d[1], d[0])
        y = walk_floor(p) + level
        rows.append([bm.verts.new(to_blender((p[0] + side[0] * s * half - mouth[0], y, p[1] + side[1] * s * half - mouth[1]))) for s in (-1, 1)])
    for k in range(1, len(rows)):
        bm.faces.new([rows[k - 1][0], rows[k - 1][1], rows[k][1], rows[k][0]])
    y = walk_floor((pool["x"], pool["z"])) + level
    centre = bm.verts.new(to_blender((pool["x"] - mouth[0], y + 0.01, pool["z"] - mouth[1])))
    ring = [bm.verts.new(to_blender((pool["x"] + math.cos(a) * pool["radius"] * 0.9 - mouth[0], y + 0.01,
                                     pool["z"] + math.sin(a) * pool["radius"] * 0.9 - mouth[1])))
            for a in (i * math.tau / 24 for i in range(24))]
    for i in range(24):
        bm.faces.new([centre, ring[i], ring[(i + 1) % 24]])
    for f in bm.faces:   # face up (Blender +Z)
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
    mesh = bpy.data.meshes.new("Water")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Water", mesh)
    mat = bpy.data.materials.get("Cave_Water") or bpy.data.materials.new("Cave_Water")
    mat.diffuse_color = (0.16, 0.36, 0.62, 1.0)
    mesh.materials.append(mat)
    return obj


def main():
    # A rerun replaces the last build: its objects and meshes go first, so the new ones keep their names (Unity keys the
    # FBX's meshes by name).
    for name in (NAME, "Water"):
        if bpy.data.objects.get(name) is not None:
            bpy.data.objects.remove(bpy.data.objects[name], do_unlink=True)
        if bpy.data.meshes.get(name) is not None:
            bpy.data.meshes.remove(bpy.data.meshes[name])
    obj, water = build()
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in (obj, water):
        bpy.context.scene.collection.objects.link(o)
        o.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                             use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_tspace=False)
    bpy.data.libraries.write(BLEND, {obj, water}, fake_user=True)
    print(f"wrote {OUT}: {len(obj.data.vertices)} vertices, {len(obj.data.polygons)} faces")
    return obj


if __name__ == "__main__":
    main()
