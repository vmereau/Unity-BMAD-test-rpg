"""One struck gold coin, after the inventory icon (Item_Gold_Icon.png): a crown on one face, a hammer on the other,
a raised rim with chips, a ring of worn marks that spell nothing.

    E:/Blender/blender.exe -b --factory-startup -P build_gold_coin.py [-- <output folder>]

Writes GoldCoin.fbx, GoldCoin_BaseColor.png and GoldCoin_Normal.png next to Source~ (or in the folder given).
Origin: centre of the underside. Blender Z up = Unity Y up. Everything is seeded: same script, same shape and
textures (the FBX itself always differs: Blender writes the time into it, so keep the old one after an unchanged run).
"""
import math
import os
import random
import sys

import bpy
import numpy as np

SEED = 7
RADIUS = 0.024           # 4.8 cm across
THICKNESS = 0.004
RIM_IN, RIM_OUT = 0.84, 0.95   # the raised rim, in radii
FIELD_DROP = 0.0005      # the field lies this far under the rim
BEVEL = 0.0007
SEGMENTS = 48
TILE = 512               # texture pixels per face; the two faces sit side by side
OVER = 2                 # drawn this many times larger, then averaged down
MARGIN = 0.47            # one radius, in tiles
RELIEF = 0.00035         # height of the struck marks, metres (normal map only)


# --- Outline ---------------------------------------------------------------------------------------------------------

def outline():
    """Radius factor per segment: hammered by hand, so never quite round, with a few chips."""
    rng = random.Random(SEED)
    waves = [(k, rng.uniform(0.004, 0.009), rng.uniform(0, math.tau)) for k in (2, 3, 5)]
    r = [1 + sum(a * math.cos(k * math.tau * i / SEGMENTS + p) for k, a, p in waves) for i in range(SEGMENTS)]
    for i in rng.sample(range(SEGMENTS), 5):
        r[i] -= rng.uniform(0.025, 0.05)
    return r


# --- Textures --------------------------------------------------------------------------------------------------------

def blur(a, radius):
    k = np.exp(-0.5 * (np.arange(-3 * radius, 3 * radius + 1) / radius) ** 2)
    k /= k.sum()
    pad = len(k) // 2
    for axis in (0, 1):
        a = np.apply_along_axis(lambda m: np.convolve(np.pad(m, pad, mode='edge'), k, mode='valid'), axis, a)
    return a


def noise(rng, n, cells):
    g = rng.random((cells + 1, cells + 1))
    t = np.linspace(0, cells, n, endpoint=False)
    i, f = t.astype(int), t % 1
    f = f * f * (3 - 2 * f)
    rows = g[i] * (1 - f)[:, None] + g[i + 1] * f[:, None]
    return rows[:, i] * (1 - f) + rows[:, i + 1] * f


def stroke(x, y, a, b, width):
    (ax, ay), (bx, by) = a, b
    dx, dy = bx - ax, by - ay
    t = np.clip(((x - ax) * dx + (y - ay) * dy) / max(dx * dx + dy * dy, 1e-9), 0, 1)
    return np.hypot(x - ax - t * dx, y - ay - t * dy) < width / 2


def polygon(x, y, points):
    inside = np.zeros(x.shape, bool)
    for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
        crosses = (ay > y) != (by > y)
        inside ^= crosses & (x < (bx - ax) * (y - ay) / ((by - ay) or 1e-9) + ax)
    return inside


def crown(x, y):
    shape = polygon(x, y, [(-.36, -.22), (.36, -.22), (.46, .22), (.22, .02), (.13, .30), (0, .06),
                           (-.13, .30), (-.22, .02), (-.46, .22)])
    for px, py in ((-.46, .26), (-.13, .34), (.13, .34), (.46, .26)):
        shape |= np.hypot(x - px, y - py) < .05
    return shape & ~stroke(x, y, (-.34, -.10), (.34, -.10), .035)


def hammer(x, y):
    a = math.radians(35)
    u, v = x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)
    head = polygon(u, v, [(-.30, .16), (.22, .16), (.32, .22), (.32, .40), (.22, .44), (-.30, .44)])
    return head | (stroke(u, v, (0, .2), (0, -.46), .11) & (np.abs(v) < .47))


def face(emblem, seed):
    """Height (0–1) and colour of one face, over a square of side 1 / MARGIN radii."""
    rng, pick = np.random.default_rng(seed), random.Random(seed)
    n = TILE * OVER
    t = (np.arange(n) + .5) / n - .5
    x, y = np.meshgrid(t / MARGIN, t / MARGIN)
    r = np.hypot(x, y)
    marks = emblem(x, y)
    for i in range(22):  # the worn legend: strokes, no letters
        a = math.tau * (i + pick.uniform(-.15, .15)) / 22
        if pick.random() < .15:
            continue
        c, s = math.cos(a), math.sin(a)
        for _ in range(2):
            p = [(pick.uniform(-.05, .05), pick.uniform(.60, .76)) for _ in range(2)]
            marks |= stroke(x, y, *[(-s * u + c * v, c * u + s * v) for u, v in p], .028)
    ring = np.abs(r - .81) < .012
    worn = noise(rng, n, 6) * .6 + noise(rng, n, 17) * .4
    height = blur(np.where(marks | ring, 1., 0.) * np.clip(.45 + worn, 0, 1), 3 * OVER)
    height = np.maximum(height, np.clip((r - .82) / .03, 0, 1))
    pits = np.clip(noise(rng, n, 60) - .72, 0, 1) * 1.6
    scratches = np.zeros((n, n))
    for _ in range(26):
        a, d = pick.uniform(0, math.tau), pick.uniform(.1, .5)
        px, py = pick.uniform(-.8, .8), pick.uniform(-.8, .8)
        scratches[stroke(x, y, (px, py), (px + d * math.cos(a), py + d * math.sin(a)), .008)] = pick.uniform(.3, 1)
    grain = noise(rng, n, 140)
    height = height + worn * .25 + grain * .06 - pits * .35 - blur(scratches, OVER) * .12

    # Tarnish gathers beside the relief: what lies lower than its surroundings is dark, what stands out is rubbed bright.
    stand = height - blur(height, 10 * OVER)
    light = np.clip(.38 + stand * 1.1 + (worn - .5) * .35 + (grain - .5) * .12 + blur(scratches, OVER) * .2, 0, 1)
    dark, mid, bright = (np.array(c) for c in ((.24, .17, .07), (.70, .52, .21), (.95, .79, .42)))
    k = light[..., None]
    colour = np.where(k < .5, dark + (mid - dark) * k * 2, mid + (bright - mid) * (k * 2 - 1))

    def down(a):
        return a.reshape(TILE, OVER, TILE, OVER, *a.shape[2:]).mean(axis=(1, 3))
    return down(height), down(colour)


def normal(height):
    metres = RADIUS / MARGIN / TILE
    dy, dx = np.gradient(height * RELIEF / metres)
    v = np.dstack((-dx, -dy, np.ones_like(dx)))
    return v / np.linalg.norm(v, axis=2, keepdims=True) * .5 + .5


def save(path, name, rgb):
    h, w, _ = rgb.shape
    image = bpy.data.images.new(name, w, h, alpha=False)
    image.colorspace_settings.name = 'Non-Color'  # the values are written as they are
    image.pixels.foreach_set(np.dstack((rgb, np.ones((h, w)))).astype(np.float32).ravel())
    image.file_format = 'PNG'
    image.filepath_raw = path
    image.save()


# --- Mesh ------------------------------------------------------------------------------------------------------------

def mesh():
    factor = outline()
    top = THICKNESS
    # (radius, height, radius in the texture) from the middle of the upper face to the middle of the edge
    rings = [(RIM_IN - .05, top - FIELD_DROP, None), (RIM_IN, top, None), (RIM_OUT, top, None),
             (1, top - BEVEL, None)]
    verts, faces, uvs = [], [], []

    def uv(px, py, side):
        u = .5 + MARGIN * (px if side == 0 else -px) / RADIUS
        return ((u + side) / 2, .5 + MARGIN * py / RADIUS)

    def point(ring, i, side):
        rr, z, _ = rings[ring]
        edge = factor[i % SEGMENTS]
        scale = edge if rr >= RIM_OUT else 1 + (edge - 1) * .3
        a = math.tau * i / SEGMENTS
        return RADIUS * rr * scale * math.cos(a), RADIUS * rr * scale * math.sin(a), z if side == 0 else THICKNESS - z

    index = {}

    def vertex(key, p):
        if key not in index:
            index[key] = len(verts)
            verts.append(p)
        return index[key]

    def add(corners, coords, flip):
        faces.append(corners[::-1] if flip else corners)
        uvs.extend(coords[::-1] if flip else coords)

    for side in (0, 1):
        flip = side == 1
        z = rings[0][1] if side == 0 else THICKNESS - rings[0][1]
        middle = vertex(('c', side), (0, 0, z))
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            p, q = point(0, i, side), point(0, j, side)
            add([middle, vertex((0, i, side), p), vertex((0, j, side), q)], [uv(0, 0, side), uv(*p[:2], side), uv(*q[:2], side)], flip)
            for k in range(len(rings) - 1):
                quad = [(k, i), (k + 1, i), (k + 1, j), (k, j)]
                ps = [point(a, b, side) for a, b in quad]
                add([vertex((a, b, side), p) for (a, b), p in zip(quad, ps)], [uv(*p[:2], side) for p in ps], flip)
    last = len(rings) - 1
    for i in range(SEGMENTS):  # the edge borrows the rim's texture
        j = (i + 1) % SEGMENTS
        low, high = [point(last, k, 1) for k in (i, j)], [point(last, k, 0) for k in (i, j)]
        def rim(p, share):
            return uv(p[0] * share, p[1] * share, 0)
        add([vertex((last, i, 1), low[0]), vertex((last, j, 1), low[1]), vertex((last, j, 0), high[1]), vertex((last, i, 0), high[0])],
            [rim(low[0], .88), rim(low[1], .88), rim(high[1], .98), rim(high[0], .98)], False)

    me = bpy.data.meshes.new('GoldCoin')
    me.from_pydata(verts, [], faces)
    layer = me.uv_layers.new(name='UVMap')
    for loop, coord in zip(layer.data, uvs):
        loop.uv = coord
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    me.set_sharp_from_angle(angle=math.radians(40))
    assert not me.validate(), "the mesh had to be repaired"
    o = bpy.data.objects.new('GoldCoin', me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(bpy.data.materials.new('M_Gold'))
    return o


def main():
    source = os.path.dirname(os.path.abspath(__file__))
    out = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.dirname(source)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sides = [face(crown, SEED), face(hammer, SEED + 1)]
    save(os.path.join(out, 'GoldCoin_BaseColor.png'), 'BaseColor', np.hstack([c for _, c in sides]))
    save(os.path.join(out, 'GoldCoin_Normal.png'), 'Normal', np.hstack([normal(h) for h, _ in sides]))
    coin = mesh()
    coin.select_set(True)
    bpy.context.view_layer.objects.active = coin
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'GoldCoin.fbx'), use_selection=True, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='OFF',
                             use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_tspace=False)
    coin.data.calc_loop_triangles()
    print('COIN', len(coin.data.loop_triangles), 'triangles', [round(v, 4) for v in coin.dimensions])


main()
