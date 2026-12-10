"""Spider cave: the stream-carved shell and the pieces that dress it (spec-area-1-design-cave-stream, then
spec-area-1-spider-cave).

Run in Blender (5.x):  blender -b -P build_cave_shell.py
or from a session:      runpy.run_path(r"...\\build_cave_shell.py", run_name="__main__")

Reads   docs/World/Areas/area-001/wilds.json  -> cave (tunnel line, chamber, ledge, block) and cave.shell (outline,
        heights, channel, pool, noise)
Writes  ../CaveShell.fbx   one mesh per part, each in its piece's own frame (every object sits on the origin)
        ../Cave.json       the parts file: the pieces (first pose, meshes, colliders, bake rule, pack stand-in), anchors,
                           triangle counts. Sites builds `Cave/Pieces/<name>` from it (Area1Wilds.BuildPieces).
        CaveShell.blend    the built objects only: this script is the source.

The shell: a walk floor and a vault over one footprint (the tunnel's band from the mouth plus the chamber's outline),
joined along the footprint's edge so the volume is closed everywhere but at the mouth, over the cut blocks and under
the room's breach. The vault rises from the floor at the edge (a quarter ellipse over edge_run metres). The floor
climbs from the mouth to the chamber, with the channel and the spring pool cut into it. Under the ancient room the
vault is held down (`ROOM_CAP`), so the pool gallery passes under the room's floor.

The ancient side (door block, stub, corridor, room) is sized HERE, not in wilds.json: the constants below are the only
source of those sizes. The slot block follows wilds.json's ledge and block (Sites builds the slot's passage and the
chimney behind it from the same numbers).

Frames: a piece's meshes are modelled in Unity axes (x east, y up, z north) round the piece's own origin; the parts
file gives the origin in world metres and Unity euler angles. `to_blender` converts each vertex so the FBX (-Z forward,
Y up, Apply Transform) arrives in that frame (as the camp models: Camp/CLAUDE.md -> Custom pieces).
"""
import json
import math
import os
import random
import zlib

import bpy
import bmesh

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", "..", ".."))
WILDS = os.path.join(ROOT, "docs", "World", "Areas", "area-001", "wilds.json")
OUT = os.path.join(os.path.dirname(HERE), "CaveShell.fbx")
PARTS = os.path.join(os.path.dirname(HERE), "Cave.json")
BLEND = os.path.join(HERE, "CaveShell.blend")
VERSION = 1
COLLECTION = "CaveBuild"
MOUTH_LIP = 1.0          # the floor starts this far outside the mouth point, past the terrain hole's edge
VAULT_LIP = 0.5          # the vault starts this far out, inside the hole (out of it, it would stand in the open)
BLOCK_EASE = 1.5         # metres round a cut block over which the vault comes down from the block's top
TILE = 3.0               # metres of rock per texture repeat
STONE_TILE = 2.0         # metres of cut stone per texture repeat

# ---- the ancient side (world metres) ------------------------------------------------------------------------------
WALL = 0.6               # thickness of every cut stone wall, floor and roof
DOOR_FLOOR = 12.0        # floor of the stub, the door, the corridor and the room (the slot's is wilds.json ledge.floor)
DOOR = (140.7, 143.1)    # the doorway across x
DOOR_HEIGHT = 3.2
DOOR_BLOCK = (139.5, 144.3, -103.2, -100.6)     # x0, x1, front z, back z
BLOCK_BACK = -100.5      # the slot block's back (the chamber's north wall + Area1Wilds.SHELL_BITE)
STUB_FRONT = (-105.0, -104.5)                   # the stub's broken front edge: its west half, its east half
LIP = 0.8                # the slot's floor stands this far out of its block: the edge the jump starts from
CORRIDOR_TURN = -97.5    # the corridor runs north from the door to this z (its middle), then east
ROOM = (147.0, 153.0, -102.5, -95.5)            # the room's inside: x0, x1, z0, z1
ROOM_HEIGHT = 4.5
BREACH = (148.6, 151.2, -102.5, -100.0)         # the hole in the room's floor: x0, x1, z0, z1
ROOM_CAP = 0.7           # the shell's vault stays this far under the room's floor (its slab is WALL thick)
PLINTH = (150.0, -98.0, 0.9)                    # x, z, side
RUBBLE_TOP = 10.2        # no fallen piece stands higher: a held jump (1.27 m) from one must not reach the stub
JOINT = 0.015            # half width of a joint between two slabs
JOINT_DEPTH = 0.02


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


def rect_out(p, r):
    """How far p = (x, z) lies outside the rectangle r = (x0, x1, z0, z1); 0 inside."""
    return math.hypot(max(r[0] - p[0], p[0] - r[1], 0.0), max(r[2] - p[1], p[1] - r[3], 0.0))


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


# ---- mesh building -------------------------------------------------------------------------------------------------

def box_uv(p, n, tile):
    """Box projection: the two axes the face's normal is least along, in metres / tile."""
    ax, ay, az = abs(n[0]), abs(n[1]), abs(n[2])
    if ay >= ax and ay >= az:
        return (p[0] / tile, p[2] / tile)
    if ax >= az:
        return (p[2] / tile, p[1] / tile)
    return (p[0] / tile, p[1] / tile)


class Part:
    """One mesh of a piece: quads in the piece's frame (Unity axes), each with the way it faces and a material slot."""

    def __init__(self, name, materials, bake, collider, smooth_shading=False, tile=STONE_TILE):
        self.name, self.materials, self.bake, self.collider = name, materials, bake, collider
        self.smooth_shading, self.tile = smooth_shading, tile
        self.faces = []        # (corners, normal, slot, uvs or None)
        self.shared = None     # (verts, faces): a smooth mesh with shared vertices (rocks)

    def quad(self, corners, normal, slot=0, uvs=None):
        self.faces.append((corners, normal, slot, uvs))

    def to_object(self):
        bm = bmesh.new()
        uv = bm.loops.layers.uv.new("UVMap")
        if self.shared:
            verts, faces = self.shared
            vs = [bm.verts.new(to_blender(v)) for v in verts]
            for f in faces:
                face = bm.faces.new([vs[i] for i in f])
                centre = [sum(verts[i][k] for i in f) / len(f) for k in range(3)]
                face.normal_update()
                want = to_blender(centre)   # rocks are star-shaped round their origin: outward is away from it
                if face.normal.x * want[0] + face.normal.y * want[1] + face.normal.z * want[2] < 0:
                    face.normal_flip()
                    face.normal_update()
                n = (-face.normal.x, face.normal.z, -face.normal.y)
                for loop in face.loops:
                    co = loop.vert.co
                    loop[uv].uv = box_uv((-co.x, co.z, -co.y), n, self.tile)
        for corners, normal, slot, uvs in self.faces:
            face = bm.faces.new([bm.verts.new(to_blender(c)) for c in corners])
            face.material_index = slot
            face.normal_update()
            want = to_blender(normal)
            flipped = face.normal.x * want[0] + face.normal.y * want[1] + face.normal.z * want[2] < 0
            if flipped:
                face.normal_flip()
            if uvs is None:
                for loop in face.loops:
                    co = loop.vert.co
                    loop[uv].uv = box_uv((-co.x, co.z, -co.y), normal, self.tile)
            else:
                # after a flip the loops run the other way round, starting from the same vertex
                order = [0] + list(reversed(range(1, len(corners)))) if flipped else list(range(len(corners)))
                for loop, i in zip(face.loops, order):
                    loop[uv].uv = uvs[i]
        bm.normal_update()
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh)
        bm.free()
        for name, colour in self.materials:
            mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            mat.diffuse_color = colour
            mesh.materials.append(mat)
        for poly in mesh.polygons:
            poly.use_smooth = self.smooth_shading
        return bpy.data.objects.new(self.name, mesh)


ROCK = ("Cave_Rock", (0.42, 0.41, 0.39, 1.0))
FLOOR = ("Cave_Floor", (0.36, 0.34, 0.31, 1.0))
WATER = ("Cave_Water", (0.16, 0.36, 0.62, 1.0))
CUT = ("Cave_CutStone", (0.62, 0.65, 0.68, 1.0))
INSCRIBED = ("Cave_Inscription", (0.32, 0.36, 0.34, 1.0))
WEB = ("Cave_Web", (0.85, 0.85, 0.82, 1.0))
SILK = ("Cave_Silk", (0.78, 0.76, 0.68, 1.0))
MATERIAL_KEYS = {"Cave_Rock": "rock", "Cave_Floor": "floor", "Cave_Water": "water", "Cave_CutStone": "cut",
                 "Cave_Inscription": "inscription", "Cave_Web": "web", "Cave_Silk": "silk"}


def unity_rotate(p, euler):
    """p turned by Unity euler angles in degrees (applied z, then x, then y)."""
    ex, ey, ez = (math.radians(a) for a in euler)
    x, y, z = p
    x, y = x * math.cos(ez) - y * math.sin(ez), x * math.sin(ez) + y * math.cos(ez)
    y, z = y * math.cos(ex) - z * math.sin(ex), y * math.sin(ex) + z * math.cos(ex)
    x, z = x * math.cos(ey) + z * math.sin(ey), -x * math.sin(ey) + z * math.cos(ey)
    return (x, y, z)


def add(a, b, s=1.0):
    return (a[0] + b[0] * s, a[1] + b[1] * s, a[2] + b[2] * s)


def panel_face(part, o, u, v, n, rng, plain=False):
    """A dressed face: corner o, edges u and v, facing n. Large faces are cut into slabs with thin recessed joints
    (courses about 1.15 m, slabs 1.3-2.3 m, staggered); a joint never runs on the face's own edge, so boxes stay shut."""
    w, h = math.sqrt(sum(c * c for c in u)), math.sqrt(sum(c * c for c in v))
    if w < 1e-4 or h < 1e-4:
        return
    if h > w:   # courses run along the longer edge
        o, u, v, w, h = o, v, u, h, w
    ud, vd = tuple(c / w for c in u), tuple(c / h for c in v)

    def at(a, b, depth=0.0):
        return add(add(add(o, ud, a), vd, b), n, -depth)

    if plain or w < 1.4 or h < 0.9:
        part.quad([at(0, 0), at(w, 0), at(w, h), at(0, h)], n)
        return
    rows = max(1, round(h / 1.15))
    for r in range(rows):
        b0, b1 = h * r / rows, h * (r + 1) / rows
        cuts, x = [0.0], rng.uniform(0.6, 1.6) if r % 2 else rng.uniform(1.3, 2.3)
        while x < w - 0.7:
            cuts.append(x)
            x += rng.uniform(1.3, 2.3)
        cuts.append(w)
        for k in range(1, len(cuts)):
            a0, a1 = cuts[k - 1], cuts[k]

            def rim(a, b):
                edge = a in (0.0, w) or b in (0.0, h)
                return at(a, b, 0.0 if edge else JOINT_DEPTH)

            # a joint is only cut on the sides that touch another slab
            ia0 = a0 + (JOINT if a0 > 0.0 else 0.0)
            ia1 = a1 - (JOINT if a1 < w else 0.0)
            ib0 = b0 + (JOINT if b0 > 0.0 else 0.0)
            ib1 = b1 - (JOINT if b1 < h else 0.0)
            part.quad([at(ia0, ib0), at(ia1, ib0), at(ia1, ib1), at(ia0, ib1)], n)
            outer = [(a0, b0), (a1, b0), (a1, b1), (a0, b1)]
            inner = [(ia0, ib0), (ia1, ib0), (ia1, ib1), (ia0, ib1)]
            for e in range(4):
                (oa, ob), (pa, pb) = outer[e], outer[(e + 1) % 4]
                (qa, qb), (ra, rb) = inner[e], inner[(e + 1) % 4]
                if (oa, ob) == (qa, qb) and (pa, pb) == (ra, rb):
                    continue   # this side lies on the face's edge: no joint
                part.quad([rim(oa, ob), rim(pa, pb), at(ra, rb), at(qa, qb)], n)


class Builder:
    """Collects the pieces: `piece(...)` opens one, the helpers add meshes and colliders to it in its own frame."""

    def __init__(self):
        self.pieces = []
        self.current = None
        self.objects = []
        self.anchors = {}

    def piece(self, name, position, euler=(0.0, 0.0, 0.0), pack=None):
        self.current = {"name": name, "position": [round(c, 4) for c in position], "euler": list(euler),
                        "meshes": [], "boxes": [], "lights": [], "_parts": {}, "_at": position}
        if pack:
            self.current["pack"] = pack
        self.pieces.append(self.current)
        return self.current

    def part(self, name, materials, bake, collider="none", smooth_shading=False, tile=STONE_TILE):
        parts = self.current["_parts"]
        if name not in parts:
            parts[name] = Part(name, materials, bake, collider, smooth_shading, tile)
        return parts[name]

    def local(self, p):
        o = self.current["_at"]
        return (p[0] - o[0], p[1] - o[1], p[2] - o[2])

    def slab(self, part, x0, x1, y0, y1, z0, z1, collide=True, plain=False, skip=""):
        """An axis-aligned cut stone block between world bounds, in the open piece (euler 0). skip: faces left out,
        letters among w e d u s n (west, east, down, up, south, north)."""
        # zlib, not hash(): Python salts string hashes per process, and the joints would change from run to run
        rng = random.Random(zlib.crc32(repr((part.name, round(x0, 2), round(y0, 2), round(z0, 2), round(x1, 2))).encode()))
        a, b = self.local((x0, y0, z0)), self.local((x1, y1, z1))
        dx, dy, dz = b[0] - a[0], b[1] - a[1], b[2] - a[2]
        faces = {
            "w": (a, (0, 0, dz), (0, dy, 0), (-1, 0, 0)),
            "e": ((b[0], a[1], a[2]), (0, 0, dz), (0, dy, 0), (1, 0, 0)),
            "d": (a, (dx, 0, 0), (0, 0, dz), (0, -1, 0)),
            "u": ((a[0], b[1], a[2]), (dx, 0, 0), (0, 0, dz), (0, 1, 0)),
            "s": (a, (dx, 0, 0), (0, dy, 0), (0, 0, -1)),
            "n": ((a[0], a[1], b[2]), (dx, 0, 0), (0, dy, 0), (0, 0, 1)),
        }
        for key, (o, u, v, n) in faces.items():
            if key not in skip:
                panel_face(part, o, u, v, n, rng, plain)
        if collide:
            self.current["boxes"].append({"center": [round((a[k] + b[k]) * 0.5, 4) for k in range(3)],
                                          "size": [round(abs(b[k] - a[k]), 4) for k in range(3)]})


def icosphere(level):
    t = (1.0 + math.sqrt(5.0)) / 2.0
    verts = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
             (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    verts = [tuple(c / math.sqrt(1 + t * t) for c in v) for v in verts]
    faces = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6),
             (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10),
             (8, 6, 7), (9, 8, 1)]
    for _ in range(level):
        mid, new = {}, []

        def middle(a, b):
            key = (min(a, b), max(a, b))
            if key not in mid:
                m = tuple((verts[a][k] + verts[b][k]) * 0.5 for k in range(3))
                length = math.sqrt(sum(c * c for c in m))
                verts.append(tuple(c / length for c in m))
                mid[key] = len(verts) - 1
            return mid[key]

        for a, b, c in faces:
            ab, bc, ca = middle(a, b), middle(b, c), middle(c, a)
            new += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        faces = new
    return verts, faces


def rock(part, size, seed, centre_y, rough=0.22, level=2, flat_bottom=None):
    """A boulder: a lumpy ellipsoid of the given size (x, y, z) whose middle stands centre_y over the piece's origin."""
    verts, faces = icosphere(level)
    rng = random.Random(seed)
    lumps = [((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)), rng.uniform(-1.0, 1.0)) for _ in range(9)]
    fine = [((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)), rng.uniform(-1.0, 1.0)) for _ in range(14)]
    out = []
    for v in verts:
        bump = sum(a * max(0.0, 1.0 - math.dist(v, c) / 1.1) ** 2 for c, a in lumps) * rough
        bump += sum(a * max(0.0, 1.0 - math.dist(v, c) / 0.5) ** 2 for c, a in fine) * rough * 0.45
        r = 1.0 + bump
        # a squarer section than an ellipsoid: boulders are blocks worn round, not eggs
        sq = 1.0 / max(1e-6, (abs(v[0]) ** 4 + abs(v[1]) ** 4 + abs(v[2]) ** 4) ** 0.25)
        r *= 0.55 + 0.45 * min(sq, 1.35)
        p = (v[0] * r * size[0] * 0.5, v[1] * r * size[1] * 0.5 + centre_y, v[2] * r * size[2] * 0.5)
        if flat_bottom is not None and p[1] < flat_bottom:
            p = (p[0], flat_bottom, p[2])
        out.append(p)
    part.shared = (out, faces)


def cylinder(part, radius, length, sides=28):
    """A plain drum standing on the piece's origin, its axis up (y 0..length)."""
    ring = [(math.cos(i * math.tau / sides) * radius, math.sin(i * math.tau / sides) * radius) for i in range(sides)]
    for i in range(sides):
        (x0, z0), (x1, z1) = ring[i], ring[(i + 1) % sides]
        n = ((x0 + x1) * 0.5, 0.0, (z0 + z1) * 0.5)
        part.quad([(x0, 0, z0), (x1, 0, z1), (x1, length, z1), (x0, length, z0)], n)
        part.quad([(0, length, 0), (x0, length, z0), (x1, length, z1)], (0, 1, 0))
        part.quad([(0, 0, 0), (x0, 0, z0), (x1, 0, z1)], (0, -1, 0))


def block(part, size, rng):
    """A fallen slab: a box centred on the piece's origin in x and z, standing on it (y 0..size.y)."""
    hx, hz = size[0] * 0.5, size[2] * 0.5
    a, b = (-hx, 0.0, -hz), (hx, size[1], hz)
    dx, dy, dz = size
    for o, u, v, n in ((a, (0, 0, dz), (0, dy, 0), (-1, 0, 0)), ((b[0], a[1], a[2]), (0, 0, dz), (0, dy, 0), (1, 0, 0)),
                       (a, (dx, 0, 0), (0, 0, dz), (0, -1, 0)), ((a[0], b[1], a[2]), (dx, 0, 0), (0, 0, dz), (0, 1, 0)),
                       (a, (dx, 0, 0), (0, dy, 0), (0, 0, -1)), ((a[0], a[1], b[2]), (dx, 0, 0), (0, dy, 0), (0, 0, 1))):
        panel_face(part, o, u, v, n, rng, plain=True)


# ---- the shell -----------------------------------------------------------------------------------------------------

def build_shell(B, cave):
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
    west, alcove = shell.get("chamber_height_west"), shell.get("alcove")
    noise_a, noise_b = Noise(shell["seed"], 2.2), Noise(shell["seed"] + 1, 0.9)
    # The cut blocks stand out of the chamber's north wall: over each the vault is lifted above the block's top and its
    # edge is left open, both hidden inside the block, so the slot and the door open into the chamber.
    ledge, block_ = cave["ledge"], cave.get("block")
    if not block_:
        raise ValueError("cave.block is needed: the vault opens only over the block, so without one the slot is shut")
    slot_top = ledge["floor"] + ledge["h"]
    blocks = [(ledge["x"] - block_["width"] * 0.5, ledge["x"] + block_["width"] * 0.5,
               chamber["z"] + chamber["d"] * 0.5 - block_["front"], slot_top + 0.5),
              (DOOR_BLOCK[0], DOOR_BLOCK[1], DOOR_BLOCK[2], slot_top + 0.5)]
    room_rect = (ROOM[0] - WALL, ROOM[1] + WALL, ROOM[2] - WALL, ROOM[3] + WALL)
    cap = DOOR_FLOOR - ROOM_CAP

    def in_block(p):
        return any(x0 + 0.5 <= p[0] <= x1 - 0.5 and p[1] > front for x0, x1, front, _ in blocks)

    def in_breach(p):
        return BREACH[0] <= p[0] <= BREACH[1] and BREACH[2] <= p[1] <= BREACH[3]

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
            h = shell["chamber_height"]
            if west:
                h = west["height"] + (h - west["height"]) * smooth(p[0], west["x"] - west["blend"], west["x"] + west["blend"])
            if alcove:
                h = h + (alcove["height"] - h) * smooth(alcove["z"] - p[1], -alcove["blend"], alcove["blend"])
            return h, run_chamber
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

    def vault_y(q):
        """The vault's height at q (world y), as the mesh has it."""
        top, run = vault(q)
        d = edge_distance(q)
        k = min(1.0, d / run)
        rise = top * math.sqrt(max(0.0, 1.0 - (1.0 - k) ** 2))
        bumps = (noise_a(q[0], q[1]) * 0.7 + noise_b(q[0], q[1]) * 0.3) * rough * min(1.0, d / 1.2)
        y = walk_floor(q) + max(0.4, rise + bumps)
        # under the room the gallery's roof stays below the room's floor
        y += (min(y, cap) - y) * (1.0 - smooth(rect_out(q, room_rect), 0.0, 1.0))
        for bx0, bx1, front, top_y in blocks:
            out_x = max(bx0 - q[0], q[0] - bx1, 0.0)
            lift = (1.0 - smooth(out_x, 0.0, BLOCK_EASE)) * smooth(q[1], front - BLOCK_EASE, front)
            if lift > 0.0:
                y = y + (max(y, top_y) - y) * lift
        return y

    # ---- vertices and faces -----------------------------------------------------------------------------------------
    o = (mouth[0], 0.0, mouth[1])
    B.piece("Shell", o)
    part = B.part("Shell", [ROCK, FLOOR], "walk", "mesh", smooth_shading=True, tile=TILE)
    floor_v, vault_v = {}, {}
    for c in corners:
        p = at(*c)
        jitter = (noise_b(p[0] + 31.0, p[1]) * cell * 0.3, noise_b(p[0], p[1] - 17.0) * cell * 0.3)
        q = (p[0] + jitter[0], p[1] + jitter[1]) if c not in edge else p
        floor_v[c] = (q[0] - o[0], floor(q), q[1] - o[2])
        if c in edge and not is_open(c):
            vault_v[c] = floor_v[c]
            continue
        if out_of(c) < -VAULT_LIP - 1e-6:
            continue   # the floor's apron outside the hole: no vault over it
        vault_v[c] = (q[0] - o[0], vault_y(q), q[1] - o[2])

    # Shared vertices, so the rock shades smooth: one index per corner and side.
    verts, index, faces, slots = [], {}, [], []

    def vid(key, p):
        if key not in index:
            index[key] = len(verts)
            verts.append(p)
        return index[key]

    for (i, j) in cells:
        quad = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
        faces.append([vid(("f", c), floor_v[c]) for c in quad])
        slots.append(1)
        if any(c not in vault_v for c in quad) or all(vault_v[c] is floor_v[c] for c in quad):
            continue   # a cell with every corner on the edge: its vault would lie on its floor
        if in_breach((x0 + (i + 0.5) * cell, z0 + (j + 0.5) * cell)):
            continue   # the room's floor has fallen in here: the drop into the gallery
        faces.append([vid(("f", c), floor_v[c]) if vault_v[c] is floor_v[c] else vid(("v", c), vault_v[c]) for c in reversed(quad)])
        slots.append(0)
    part.shell = (verts, faces, slots)

    def wall_axis(p):
        """Which way the wall at p = (x, z) faces: 'x' or 'z'. Read from how the edge points round p are spread (a wall
        running along x faces z), not from a face's own normal: the rock's bumps turn that either side of a diagonal,
        and the projection would change from face to face."""
        xs, zs = [], []
        for q in side_edge:
            if (p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 < 2.0 * 2.0:
                xs.append(q[0])
                zs.append(q[1])
        if len(xs) < 2:
            return None
        return "z" if max(xs) - min(xs) >= max(zs) - min(zs) else "x"

    part.wall_axis = lambda local: wall_axis((local[0] + o[0], local[2] + o[2]))

    water = B.part("Water", [WATER], "ignore", "none")
    build_water(water, channel_line, channel, pool, walk_floor, o)

    def clear_height(q):
        return vault_y(q) - walk_floor(q)

    return {"vault_y": vault_y, "walk_floor": walk_floor, "inside": in_chamber, "edge_distance": edge_distance,
            "blocks": blocks, "room_rect": room_rect, "clear": clear_height}


def shell_object(part):
    """The shell's mesh: shared vertices; floor faces look up, vault faces look down."""
    verts, faces, slots = part.shell
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    vs = [bm.verts.new(to_blender(v)) for v in verts]
    for f, slot in zip(faces, slots):
        if len(set(f)) < 3:
            continue
        try:
            face = bm.faces.new([vs[i] for i in dict.fromkeys(f)])
        except ValueError:
            continue
        face.material_index = slot
        face.normal_update()
        if (face.normal.z < 0) == (slot == 1):   # Blender +Z is Unity +Y
            face.normal_flip()
            face.normal_update()
        n = (-face.normal.x, face.normal.z, -face.normal.y)
        if abs(n[1]) < 0.75:
            centre = face.calc_center_median()
            ax, az = abs(n[0]), abs(n[2])
            axis = None if max(ax, az) > 2.0 * min(ax, az) else part.wall_axis((-centre.x, centre.z, -centre.y))
            if axis is None:   # a face square to an axis, or a step in the vault away from every wall: its own normal
                axis = "x" if ax >= az else "z"
            n = (1.0, 0.0, 0.0) if axis == "x" else (0.0, 0.0, 1.0)
        else:
            n = (0.0, 1.0, 0.0)
        for loop in face.loops:
            co = loop.vert.co
            loop[uv].uv = box_uv((-co.x, co.z, -co.y), n, part.tile)
    bm.normal_update()
    mesh = bpy.data.meshes.new(part.name)
    bm.to_mesh(mesh)
    bm.free()
    for name, colour in part.materials:
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.diffuse_color = colour
        mesh.materials.append(mat)
    for poly in mesh.polygons:
        poly.use_smooth = True
    return bpy.data.objects.new(part.name, mesh)


def build_water(part, line, channel, pool, walk_floor, o):
    """The channel's and the pool's water: a ribbon along the channel and a disc on the pool, visual only."""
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
        rows.append([(p[0] + side[0] * s * half - o[0], y, p[1] + side[1] * s * half - o[2]) for s in (-1, 1)])
    for k in range(1, len(rows)):
        part.quad([rows[k - 1][0], rows[k - 1][1], rows[k][1], rows[k][0]], (0, 1, 0))
    y = walk_floor((pool["x"], pool["z"])) + level + 0.01
    centre = (pool["x"] - o[0], y, pool["z"] - o[2])
    ring = [(pool["x"] + math.cos(a) * pool["radius"] * 0.9 - o[0], y, pool["z"] + math.sin(a) * pool["radius"] * 0.9 - o[2])
            for a in (i * math.tau / 24 for i in range(24))]
    for i in range(24):
        part.quad([centre, ring[i], ring[(i + 1) % 24]], (0, 1, 0))


# ---- the ancient side ----------------------------------------------------------------------------------------------

def build_ancient(B, cave):
    chamber, ledge, block_ = cave["chamber"], cave["ledge"], cave["block"]
    floor = chamber["floor"]
    slot_w, slot_e = ledge["x"] - ledge["w"] * 0.5, ledge["x"] + ledge["w"] * 0.5
    slot_top = ledge["floor"] + ledge["h"]
    bx0, bx1 = ledge["x"] - block_["width"] * 0.5, ledge["x"] + block_["width"] * 0.5
    front = chamber["z"] + chamber["d"] * 0.5 - block_["front"]
    top = slot_top + 1.0

    # The slot's block: the face the tunnel looks at, the tall slot through it, and the lip the jump starts from.
    B.piece("CutFace_Slot", (ledge["x"], floor, front))
    part = B.part("CutFace_Slot", [CUT], "walk")
    B.slab(part, bx0, bx1, floor - 1.0, ledge["floor"], front, BLOCK_BACK)
    B.slab(part, bx0, slot_w, ledge["floor"], top, front, BLOCK_BACK)
    B.slab(part, slot_e, bx1, ledge["floor"], top, front, BLOCK_BACK)
    B.slab(part, slot_w, slot_e, slot_top, top, front, BLOCK_BACK)
    B.slab(part, slot_w, slot_e + 0.6, ledge["floor"] - 0.4, ledge["floor"], front - LIP, front, plain=True)
    # Daylight coming down the chimney: a cold fill in the slot, washing the lip and the face below it. It moves with
    # the block. It does not follow the clock (known limit).
    B.current["lights"] = [{"position": [0.0, round(ledge["floor"] - floor + 2.6, 3), 1.6], "range": 11.0, "intensity": 2.2,
                            "color": [0.62, 0.74, 0.9]}]
    B.anchors["ledge_edge"] = [round(slot_e - 0.3, 3), ledge["floor"], round(front - LIP + 0.3, 3)]

    # The door's block, lower in the art but as tall here (the vault opens over it), and the broken stub in front.
    dx0, dx1, dfront, dback = DOOR_BLOCK
    B.piece("CutFace_Door", ((DOOR[0] + DOOR[1]) * 0.5, floor, dfront))
    part = B.part("CutFace_Door", [CUT], "walk")
    B.slab(part, dx0, DOOR[0], floor - 1.0, top, dfront, dback)
    B.slab(part, DOOR[1], dx1, floor - 1.0, top, dfront, dback)
    B.slab(part, DOOR[0], DOOR[1], floor - 1.0, DOOR_FLOOR, dfront, dback)
    B.slab(part, DOOR[0], DOOR[1], DOOR_FLOOR + DOOR_HEIGHT, top, dfront, dback)
    mid = (DOOR[0] + DOOR[1]) * 0.5 - 0.1
    B.slab(part, DOOR[0], mid, DOOR_FLOOR - WALL + 0.05, DOOR_FLOOR, STUB_FRONT[0], dfront, plain=True)
    B.slab(part, mid, DOOR[1], DOOR_FLOOR - WALL + 0.05, DOOR_FLOOR, STUB_FRONT[1], dfront, plain=True)
    B.anchors["stub"] = [round((DOOR[0] + DOOR[1]) * 0.5, 3), DOOR_FLOOR, round((STUB_FRONT[1] + dfront) * 0.5, 3)]

    # The corridor: north from the door, then east into the room. Its pieces stop where the door block and the room start.
    half = (DOOR[1] - DOOR[0]) * 0.5
    turn_s, turn_n = CORRIDOR_TURN - half, CORRIDOR_TURN + half
    room_w = ROOM[0] - WALL
    y0, y1 = DOOR_FLOOR, DOOR_FLOOR + DOOR_HEIGHT
    B.piece("Corridor", ((DOOR[0] + DOOR[1]) * 0.5, DOOR_FLOOR, dback))
    part = B.part("Corridor", [CUT], "walk")
    for ya, yb in ((y0 - WALL, y0), (y1, y1 + WALL)):
        B.slab(part, DOOR[0] - WALL, DOOR[1] + WALL, ya, yb, dback, turn_n + WALL)
        B.slab(part, DOOR[1] + WALL, room_w, ya, yb, turn_s - WALL, turn_n + WALL)
    B.slab(part, DOOR[0] - WALL, DOOR[0], y0, y1, dback, turn_n + WALL)
    B.slab(part, DOOR[0], room_w, y0, y1, turn_n, turn_n + WALL)
    B.slab(part, DOOR[1], DOOR[1] + WALL, y0, y1, dback, turn_s)
    B.slab(part, DOOR[1] + WALL, room_w, y0, y1, turn_s - WALL, turn_s)

    # The room: floor with the breach in its south side, the plinth, the inscribed east wall.
    rx0, rx1, rz0, rz1 = ROOM
    ceiling = DOOR_FLOOR + ROOM_HEIGHT
    B.piece("Room", ((rx0 + rx1) * 0.5, DOOR_FLOOR, (rz0 + rz1) * 0.5))
    part = B.part("Room", [CUT], "walk")
    B.slab(part, rx0 - WALL, rx1 + WALL, y0 - WALL, y0, BREACH[3], rz1 + WALL)
    B.slab(part, rx0 - WALL, BREACH[0], y0 - WALL, y0, rz0 - WALL, BREACH[3])
    B.slab(part, BREACH[1], rx1 + WALL, y0 - WALL, y0, rz0 - WALL, BREACH[3])
    B.slab(part, BREACH[0], BREACH[1], y0 - WALL, y0, rz0 - WALL, rz0)
    B.slab(part, rx0 - WALL, rx1 + WALL, ceiling, ceiling + WALL, rz0 - WALL, rz1 + WALL)
    B.slab(part, rx0, rx1, y0, ceiling, rz0 - WALL, rz0)
    B.slab(part, rx0, rx1, y0, ceiling, rz1, rz1 + WALL)
    B.slab(part, rx1, rx1 + WALL, y0, ceiling, rz0 - WALL, rz1 + WALL)
    B.slab(part, rx0 - WALL, rx0, y0, ceiling, rz0 - WALL, turn_s)
    B.slab(part, rx0 - WALL, rx0, y0, ceiling, turn_n, rz1 + WALL)
    B.slab(part, rx0 - WALL, rx0, y1, ceiling, turn_s, turn_n)
    px, pz, side = PLINTH
    B.slab(part, px - side * 0.5, px + side * 0.5, y0, y0 + side, pz - side * 0.5, pz + side * 0.5, plain=True)
    B.anchors["find"] = [px, round(y0 + side, 3), pz]
    # the slab that tipped into the breach, and broken rock showing at its rim: looks only
    tipped = B.part("Room_Breach", [CUT, ROCK], "ignore")
    lx, lz = BREACH[0] + 0.5 - (rx0 + rx1) * 0.5, BREACH[3] - 0.15 - (rz0 + rz1) * 0.5
    w, t, run, drop = 1.5, 0.3, 1.9, 1.1
    a = [(lx, 0.0, lz), (lx + w, 0.0, lz), (lx + w + 0.2, -drop, lz - run), (lx + 0.2, -drop, lz - run)]
    b = [(p[0], p[1] - t, p[2]) for p in a]
    tipped.quad(a, (0, 1, 0.5))
    tipped.quad(b, (0, -1, -0.5))
    for k in range(4):
        m = k + 1 if k < 3 else 0
        mid_n = ((a[k][0] + a[m][0]) * 0.5 - (lx + w * 0.5), 0.0, (a[k][2] + a[m][2]) * 0.5 - (lz - run * 0.5))
        tipped.quad([a[k], a[m], b[m], b[k]], mid_n)
    rng = random.Random(41)
    cx, cz = (BREACH[0] + BREACH[1]) * 0.5 - (rx0 + rx1) * 0.5, (BREACH[2] + BREACH[3]) * 0.5 - (rz0 + rz1) * 0.5
    hx, hz = (BREACH[1] - BREACH[0]) * 0.5, (BREACH[3] - BREACH[2]) * 0.5
    rim = [(cx - hx, cz - hz), (cx + hx, cz - hz), (cx + hx, cz + hz), (cx - hx, cz + hz)]
    for k in range(4):
        (xa, za), (xb, zb) = rim[k], rim[(k + 1) % 4]
        steps = max(2, int(math.hypot(xb - xa, zb - za) / 0.45))
        prev = None
        for s in range(steps + 1):
            f = s / steps
            x, z = xa + (xb - xa) * f, za + (zb - za) * f
            inward = (cx - x, cz - z)
            length = math.hypot(*inward) or 1.0
            jag = rng.uniform(0.05, 0.3) if 0 < s < steps else 0.05
            low = (x + inward[0] / length * jag, -WALL - rng.uniform(0.15, 0.45), z + inward[1] / length * jag)
            cur = ((x, 0.0, z), low)
            if prev:
                tipped.quad([prev[0], cur[0], cur[1], prev[1]], (cx - x, 0.3, cz - z), slot=1)
            prev = cur
    wall = B.part("Room_Inscription", [INSCRIBED], "ignore")
    ix = rx1 - 0.03 - (rx0 + rx1) * 0.5
    za, zb = -2.5, 2.5
    corners = [(ix, 0.5, za), (ix, 0.5, zb), (ix, 3.7, zb), (ix, 3.7, za)]
    wall.quad(corners, (-1, 0, 0), uvs=[(0, 0), (1.25, 0), (1.25, 0.8), (0, 0.8)])


def build_fallen(B, floor):
    """The junction's floor, fallen under the stub: every piece its own object, none standing higher than RUBBLE_TOP."""
    rng = random.Random(77)
    slabs = [("Fallen_Slab_1", (2.4, 0.45, 1.6), (141.2, floor - 0.1, -105.7), (8, 20, -6)),
             ("Fallen_Slab_2", (2.0, 0.40, 1.4), (143.1, floor - 0.05, -106.5), (-12, 70, 5)),
             ("Fallen_Slab_3", (1.8, 0.40, 1.2), (141.9, floor + 0.25, -107.0), (18, -35, 0)),
             ("Fallen_Slab_4", (1.5, 0.35, 1.1), (139.9, floor - 0.12, -107.4), (4, 110, 3)),
             ("Fallen_Lintel", (2.8, 0.60, 0.7), (142.7, floor - 0.1, -108.2), (0, -15, 6))]
    for name, size, at, euler in slabs:
        B.piece(name, at, euler)
        block(B.part(name, [CUT], "notWalkable", "convex"), size, rng)
    drums = [("Fallen_Drum_1", 1.0, (140.5, floor + 0.38, -108.8), (0, 40, 90)),
             ("Fallen_Drum_2", 0.9, (144.6, floor + 0.38, -107.3), (0, -60, 90)),
             ("Fallen_Drum_3", 0.8, (144.5, floor + 0.36, -105.5), (0, 15, 84)),
             ("Fallen_Stump", 1.0, (143.0, floor - 0.05, -109.4), (3, 0, -2))]
    for name, length, at, euler in drums:
        B.piece(name, at, euler)
        cylinder(B.part(name, [CUT], "notWalkable", "convex"), 0.45, length)


def build_rocks(B, cave, S):
    floor = cave["chamber"]["floor"]
    mouth = cave["tunnel"][0]
    mouth_floor = cave["shell"]["mouth_floor"]

    def boulder(name, at, size, seed, pack, sink=0.3, rough=0.22):
        B.piece(name, at, pack={"prefab": pack})
        rock(B.part(name, [ROCK], "notWalkable", "mesh", smooth_shading=True, tile=TILE), size, seed, size[1] * 0.5 - sink, rough)

    # Three ribs of rock the stream left standing between the chamber and the pool gallery, floor to vault.
    for k, (x, z) in enumerate(((147.0, -104.7), (147.3, -107.4), (147.6, -110.1))):
        height = S["vault_y"]((x, z)) - floor + 1.6
        boulder(f"Rib_{k + 1}", (x, floor, z), (2.9, height, 2.7), 300 + k, "SM_RockWall_C", sink=0.8, rough=0.16)
    boulder("Boulder_1", (134.2, floor, -104.7), (2.3, 1.4, 1.9), 311, "SM_Boulder_A")
    boulder("Boulder_2", (147.6, floor, -113.4), (1.7, 1.1, 1.4), 312, "SM_Stone_C")
    boulder("Boulder_3", (132.0, floor, -102.4), (1.6, 1.0, 1.5), 313, "SM_Stone_A")
    # The mouth: boulders leaning into an arch round the opening (the tunnel runs east from it).
    mx, mz = mouth
    boulder("Mouth_L", (mx + 0.3, mouth_floor - 0.4, mz + 3.5), (3.2, 5.0, 3.0), 320, "SM_Boulder_A", sink=0.0)
    boulder("Mouth_R", (mx + 0.5, mouth_floor - 0.4, mz - 3.6), (3.4, 4.6, 3.2), 321, "SM_Boulder_D", sink=0.0)
    boulder("Mouth_Top", (mx + 1.0, mouth_floor + 3.4, mz), (3.6, 2.8, 7.4), 322, "SM_Boulder_C", sink=0.0)
    # two more wedged in the crack over the arch: the terrain hole is taller than the passage (the tool fills it)
    boulder("Mouth_Crown", (mx + 1.9, mouth_floor + 5.2, mz - 0.3), (4.6, 5.0, 6.4), 325, "SM_Boulder_A", sink=0.0)
    boulder("Mouth_Cap", (mx + 2.9, mouth_floor + 9.2, mz + 0.4), (4.4, 4.6, 5.4), 326, "SM_Boulder_C", sink=0.0)
    boulder("Mouth_L2", (mx - 1.4, mouth_floor - 0.5, mz + 5.2), (2.4, 2.4, 2.4), 323, "SM_Stone_B", sink=0.0)
    boulder("Mouth_R2", (mx - 1.2, mouth_floor - 0.5, mz - 5.4), (2.6, 2.2, 2.4), 324, "SM_Stone_D", sink=0.0)


def build_stalactites(B, cave, S):
    """Short stalactites in rows on the chamber's vault, only where it is high: one mesh, no collider."""
    rng = random.Random(909)
    mouth = cave["tunnel"][0]
    o = (mouth[0], 0.0, mouth[1])
    B.piece("Stalactites", o)
    part = B.part("Stalactites", [ROCK], "ignore", "none", smooth_shading=True, tile=1.5)
    xs = [p[0] for p in cave["shell"]["outline"]]
    zs = [p[1] for p in cave["shell"]["outline"]]
    verts, faces, placed = [], [], []
    tries = 0
    while len(placed) < 90 and tries < 6000:
        tries += 1
        q = (rng.uniform(min(xs), max(xs)), rng.uniform(min(zs), max(zs)))
        if not S["inside"](q) or S["edge_distance"](q) < 1.2 or S["clear"](q) < 5.0:
            continue
        if rect_out(q, S["room_rect"]) < 1.5 or any(bx0 - 2.0 < q[0] < bx1 + 2.0 and q[1] > front - 2.5 for bx0, bx1, front, _ in S["blocks"]):
            continue
        if any(math.dist(q, p) < 0.5 for p in placed):
            continue
        placed.append(q)
        # in small groups, as they grow along a crack
        for g in range(rng.randint(1, 3)):
            p = (q[0] + rng.uniform(-0.35, 0.35) * g, q[1] + rng.uniform(-0.35, 0.35) * g)
            if not S["inside"](p):
                continue
            length, radius = rng.uniform(0.35, 1.3), rng.uniform(0.09, 0.22)
            top = S["vault_y"](p) + 0.25
            base = len(verts)
            sides = 6
            for ring, (f, r) in enumerate(((0.0, 1.0), (0.45, 0.55), (1.0, 0.0))):
                if r == 0.0:
                    verts.append((p[0] - o[0] + rng.uniform(-0.04, 0.04), top - 0.25 - length, p[1] - o[2] + rng.uniform(-0.04, 0.04)))
                    break
                for s in range(sides):
                    a = s * math.tau / sides + ring * 0.4
                    verts.append((p[0] - o[0] + math.cos(a) * radius * r, top - (0.25 + length) * f, p[1] - o[2] + math.sin(a) * radius * r))
            for s in range(sides):
                t = (s + 1) % sides
                faces.append((base + s, base + t, base + sides + t, base + sides + s))
                faces.append((base + sides + s, base + sides + t, base + sides * 2))
    part.cones = (verts, faces)


def cones_object(part):
    verts, faces = part.cones
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    vs = [bm.verts.new(to_blender(v)) for v in verts]
    for f in faces:
        face = bm.faces.new([vs[i] for i in f])
        face.normal_update()
        # outward from the cone's own axis: its tip is the last vertex of its block, so use the face's own x/z
        centre = face.calc_center_median()
        axis = vs[f[0]].co if len(f) == 4 else None
        for loop in face.loops:
            co = loop.vert.co
            loop[uv].uv = ((co.x + co.y) / part.tile, co.z / part.tile)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)   # each cone is a closed-topped surface of its own
    mesh = bpy.data.meshes.new(part.name)
    bm.to_mesh(mesh)
    bm.free()
    for name, colour in part.materials:
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.diffuse_color = colour
        mesh.materials.append(mat)
    for poly in mesh.polygons:
        poly.use_smooth = True
    return bpy.data.objects.new(part.name, mesh)


def build_alcove(B, cave, S):
    """The brood mother's alcove: old webs across its mouth and corners, and three egg sacs. Looks only."""
    floor = cave["chamber"]["floor"]
    B.piece("Webs", (137.5, floor, -118.5))
    part = B.part("Webs", [WEB], "ignore", "none")
    sheets = [((-3.2, 2.0, 1.2), (2.9, 1.7, 1.6), 2.6), ((-2.9, 0.4, -1.4), (-0.6, 2.9, -3.2), 2.2),
              ((0.9, 0.3, -3.1), (2.9, 2.6, -1.2), 2.0), ((-1.4, 2.6, -2.6), (1.6, 2.9, -2.4), 1.2)]
    for a, b, drop in sheets:
        c, d = (b[0], b[1] - drop * 0.25, b[2]), (a[0], a[1] - drop * 0.25, a[2])
        top_a, top_b = (a[0], a[1] + drop * 0.75, a[2]), (b[0], b[1] + drop * 0.75, b[2])
        quad = [d, c, top_b, top_a]
        uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
        n = (-(b[2] - a[2]), 0.0, b[0] - a[0])
        part.quad(quad, n, uvs=uvs)
        part.quad(list(reversed(quad)), (-n[0], 0.0, -n[2]), uvs=list(reversed(uvs)))
    for k, (x, z, size) in enumerate(((136.6, -120.2, (0.9, 1.1, 0.9)), (138.4, -120.5, (0.8, 1.0, 0.85)), (137.6, -121.0, (1.0, 1.25, 0.95)))):
        B.piece(f"EggSac_{k + 1}", (x, floor, z))
        rock(B.part(f"EggSac_{k + 1}", [SILK], "notWalkable", "convex", smooth_shading=True, tile=1.0), size, 500 + k, size[1] * 0.5 - 0.08, rough=0.06, level=1)


# ---- main -----------------------------------------------------------------------------------------------------------

def build():
    with open(WILDS, encoding="utf-8") as f:
        cave = json.load(f)["cave"]
    B = Builder()
    S = build_shell(B, cave)
    build_ancient(B, cave)
    build_fallen(B, cave["chamber"]["floor"])
    build_rocks(B, cave, S)
    build_stalactites(B, cave, S)
    build_alcove(B, cave, S)
    for piece in B.pieces:   # nothing fallen may give a foothold up to the stub
        if piece["name"].startswith("Fallen_"):
            part = next(iter(piece["_parts"].values()))
            top = max(piece["position"][1] + unity_rotate(corner, piece["euler"])[1]
                      for corners, _, _, _ in part.faces for corner in corners)
            if top > RUBBLE_TOP:
                raise ValueError(f"{piece['name']} stands {top:.2f} m high, over {RUBBLE_TOP}: a jump from it would reach the stub")
    return B, cave


def make_object(part):
    if hasattr(part, "shell"):
        return shell_object(part)
    if hasattr(part, "cones"):
        return cones_object(part)
    return part.to_object()


def main():
    # A rerun replaces the last build: its objects and meshes go first, so the new ones keep their names (Unity keys the
    # FBX's meshes by name).
    old = bpy.data.collections.get(COLLECTION)
    names = {"Shell", "Water"}
    if old is not None:
        names |= {o.name for o in old.objects}
    for name in names:
        if bpy.data.objects.get(name) is not None:
            bpy.data.objects.remove(bpy.data.objects[name], do_unlink=True)
        if bpy.data.meshes.get(name) is not None:
            bpy.data.meshes.remove(bpy.data.meshes[name])
    if old is None:
        old = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(old)

    B, cave = build()
    objects, pieces, total = [], [], 0
    for piece in B.pieces:
        entry = {k: v for k, v in piece.items() if not k.startswith("_")}
        for part in piece["_parts"].values():
            obj = make_object(part)
            if obj.name != part.name:
                raise RuntimeError(f"mesh name '{part.name}' is taken in this Blender session (got '{obj.name}')")
            objects.append(obj)
            triangles = sum(len(p.vertices) - 2 for p in obj.data.polygons)
            total += triangles
            entry["meshes"].append({"mesh": part.name, "materials": [MATERIAL_KEYS[m[0]] for m in part.materials],
                                    "bake": part.bake, "collider": part.collider, "triangles": triangles})
        pieces.append(entry)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in objects:
        old.objects.link(o)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                             use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_tspace=False)
    parts = {"version": VERSION,
             "_about": "Written by Source~/build_cave_shell.py: do not edit. pieces: first pose in world metres and Unity "
                       "euler angles; meshes are FBX mesh names in the piece's frame (bake: walk | notWalkable | ignore; "
                       "collider: mesh | convex | none); boxes are box colliders in the piece's frame; pack: a pack "
                       "prefab drawn in the mesh's place when the pack is installed; lights are point lights in the piece's "
                       "frame. anchors are world points.",
             "fbx": os.path.relpath(OUT, ROOT).replace("\\", "/"),
             "door": {"floor": DOOR_FLOOR, "x": list(DOOR), "height": DOOR_HEIGHT, "front": DOOR_BLOCK[2]},
             "room": {"inside": list(ROOM), "height": ROOM_HEIGHT, "breach": list(BREACH)},
             "rubble_top": RUBBLE_TOP,
             "anchors": B.anchors,
             "triangles": total,
             "pieces": pieces}
    with open(PARTS, "w", encoding="utf-8", newline="\n") as f:
        json.dump(parts, f, indent=1)
        f.write("\n")
    bpy.data.libraries.write(BLEND, set(objects), fake_user=True)
    print(f"wrote {OUT}: {len(pieces)} pieces, {total} triangles")
    return {"pieces": len(pieces), "triangles": total}


if __name__ == "__main__":
    main()
