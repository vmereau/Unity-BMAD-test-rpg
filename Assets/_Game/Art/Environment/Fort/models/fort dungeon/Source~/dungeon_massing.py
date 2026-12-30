"""Massing captures for the fort dungeon's concept pack. World frame: x east, y north (Unity z), z up (Unity y).
Throwaway shapes, not the model: the build script replaces them. Nothing is saved but the images.
blender -b "<fort walls>/Source~/FortWalls.blend" -P dungeon_massing.py -- "<fort walls>/FortWalls.json" "<out dir>" [view ids]"""
import bpy, json, math, os, sys
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
PARTS, OUT, ONLY = args[0], args[1], set(args[2:])
os.makedirs(OUT, exist_ok=True)
U, D = 0.3, -7.0

COL = dict(old=(0.045, 0.06, 0.13), mas=(0.26, 0.26, 0.26), wood=(0.62, 0.20, 0.035), plank=(0.20, 0.10, 0.045),
           iron=(0.012, 0.012, 0.014), lamp=(1.0, 0.72, 0.03), cloth=(0.62, 0.60, 0.52), straw=(0.62, 0.50, 0.16),
           stand=(0.03, 0.33, 0.30), band=(0.30, 0.42, 0.62), cask=(0.75, 0.68, 0.30), lime=(0.85, 0.85, 0.85),
           man=(0.50, 0.12, 0.22), grass=(0.10, 0.13, 0.04), earth=(0.11, 0.07, 0.04), box=(0.10, 0.045, 0.02))
MAT = {}
for n, c in COL.items():
    m = bpy.data.materials.new("P_" + n); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Roughness"].default_value = 0.95
    if n == "lamp":
        b.inputs["Emission Color"].default_value = (*c, 1); b.inputs["Emission Strength"].default_value = 1.2
    MAT[n] = m

FORT = [o for o in bpy.data.objects if o.type == 'MESH']
scene = bpy.context.scene

def coll(name):
    c = bpy.data.collections.new(name); scene.collection.children.link(c); return c
SHELL, UPPER, DEEP, BAILEY, CUT, LIGHTS = (coll(n) for n in ("Shell", "Upper", "Deep", "Bailey", "Cut", "Lights"))
into = UPPER

def mesh(name, verts, faces, mats, idx=None, c=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces)
    for m in mats: me.materials.append(MAT[m])
    if idx: me.polygons.foreach_set("material_index", idx)
    o = bpy.data.objects.new(name, me); (c or into).objects.link(o); return o

def box(x0, x1, y0, y1, z0, z1, m, yaw=0.0, at=None):
    """x, y = Unity z, z = height. With `at`, the box is local and turned round that point."""
    v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    if at:
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        v = [(at[0] + x * c - y * s, at[1] + x * s + y * c, at[2] + z) for x, y, z in v]
    return mesh("b", v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], [m])

def cyl(x, y, z0, z1, r, m, r2=None, n=20):
    r2 = r if r2 is None else r2
    v = [(x + (r if k < n else r2) * math.cos(2 * math.pi * k / n), y + (r if k < n else r2) * math.sin(2 * math.pi * k / n),
          z0 if k < n else z1) for k in range(2 * n)]
    f = [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)] + [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    return mesh("c", v, f, [m])

def ball(x, y, z, rx, ry, rz, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, location=(x, y, z))
    o = bpy.context.object; o.scale = (rx, ry, rz); o.data.materials.append(MAT[m])
    for c in list(o.users_collection): c.objects.unlink(o)
    into.objects.link(o); return o

# ------------------------------------------------------------------ air: x0, x1, y0, y1, floor, ceiling, style
O, C, T = "old", "company", "timber"      # old stone; old foot under masonry; the same with a timber ceiling
AIR = [
    (1.2, 8.2, -43.5, -36.5, U, 3.9, O), (2.0, 3.4, -36.5, -31.6, U, 2.7, O), (-3.0, 1.2, -40.9, -39.1, U, 2.7, O),
    (8.2, 8.9, -41.0, -39.0, U, 2.7, O), (8.9, 23.3, -41.2, -38.8, U, 3.1, C), (23.3, 24.0, -41.0, -39.0, U, 2.7, C),
    (12.4, 13.5, -38.8, -38.2, U, 2.45, C), (10.0, 16.0, -38.2, -34.2, U, 2.9, C),
    (19.0, 20.1, -38.8, -38.2, U, 2.45, C), (17.0, 22.0, -38.2, -34.2, U, 2.9, C),
    (24.0, 35.0, -47.0, -38.0, U, 4.6, T),
    (26.7, 28.2, -47.6, -47.0, U, 2.5, C),
    (35.0, 35.6, -44.4, -42.9, U, 2.6, O),
    (35.0, 35.6, -59.3, -57.7, D, -4.4, O), (27.0, 35.0, -61.0, -54.0, D, -2.4, O),
    (26.3, 27.0, -58.4, -56.6, D, -4.3, O), (11.0, 26.3, -59.0, -56.0, D, -3.2, O),
    (7.0, 11.0, -59.0, -52.7, D, -3.2, O), (8.3, 10.1, -52.7, -52.0, D, -4.2, O),
    (8.0, 20.0, -52.0, -40.0, D, -1.4, O), (20.0, 21.0, -48.4, -47.0, D, -4.4, O), (21.0, 27.0, -51.0, -44.0, D, -3.6, O),
    (7.0, 8.0, -46.7, -45.3, D, -4.4, O), (2.5, 7.0, -49.0, -43.0, D, -3.6, O),
    (9.0, 10.2, -40.0, -39.0, D, -4.5, O), (8.0, 12.0, -39.0, -36.0, D, -3.8, O), (10.4, 11.5, -37.1, -36.0, -3.8, U, O),
]
LOCK = [(10.0 + 3.1 * k, 12.8 + 3.1 * k) for k in range(3)]                       # the lock-up's three cells
for a, b in LOCK:
    AIR += [(a, b, -44.8, -41.8, U, 2.9, C), (a + 0.3, b - 0.3, -41.8, -41.2, U, 2.5, C)]
PITCH = (26.3 - 11.4) / 4
CELLS = [(11.4 + PITCH * k, 11.4 + PITCH * (k + 1) - 0.5) for k in range(4)]       # deep cells, each side
for a, b in CELLS:
    for y0, y1, f0, f1 in ((-55.5, -53.0, -56.0, -55.5), (-62.0, -59.5, -59.5, -59.0)):
        AIR += [(a, b, y0, y1, D, -4.1, O), (a + 0.35, b - 0.35, f0, f1, D, -4.5, O)]
STEPS_D = 28                                                                        # the stair down
AIR += [(35.6, 37.8, -44.0, -42.5, U, 2.9, O), (35.6, 37.8, -59.5, -57.44, D, -4.4, O)]
for k in range(STEPS_D):
    y1 = -44.0 - 0.48 * k; z = U - 7.3 * (k + 1) / STEPS_D
    AIR.append((35.6, 37.8, y1 - 0.48, y1, z, z + 2.9, O))
STEPS_U, RISE = 34, 9.7 / 34                                                        # the stair to the bailey, two flights
AIR += [(26.4, 28.5, -48.0, -47.6, U, 2.9, C), (24.0, 28.5, -56.4, -54.8, U + 17 * RISE, U + 17 * RISE + 2.6, C)]
for k in range(17):
    y1 = -48.0 - 0.4 * k; z = U + RISE * (k + 1)
    AIR.append((26.4, 28.5, y1 - 0.4, y1, z, z + 2.7, C))
    y0 = -54.8 + 0.4 * k; z2 = U + RISE * (18 + k)
    AIR.append((24.0, 26.1, y0, y0 + 0.4, z2, min(z2 + 2.7, 11.95), C))
AIR += [(24.0, 26.1, -48.0, -46.4, 10.0, 11.95, C)]

def grid(boxes, name, inside=None):
    """Faces between air and solid, seen from the air. With `inside` (a cut height per box): the solid round the rooms instead."""
    src = boxes
    if inside: src = boxes + [(a - .55, b + .55, c - .55, d + .55, lo - .3, hi, s) for a, b, c, d, lo, hi, s in inside]
    xs, ys, zs = (sorted({round(v, 4) for b in src for v in b[i:i + 2]} | extra) for i, extra in ((0, set()), (2, set()), (4, {1.75, 2.0})))
    ix, iy, iz = ({v: i for i, v in enumerate(a)} for a in (xs, ys, zs))
    def fill(bs):
        cells = {}
        for b in bs:
            r = [range(m[round(b[i], 4)], m[round(b[i + 1], 4)]) for i, m in ((0, ix), (2, iy), (4, iz))]
            for i in r[0]:
                for j in r[1]:
                    for k in r[2]: cells.setdefault((i, j, k), b[6])
        return cells
    air = fill(boxes)
    body = air if not inside else {k: v for k, v in fill([(a - .55, b + .55, c - .55, d + .55, lo - .3, hi, s) for a, b, c, d, lo, hi, s in inside]).items() if k not in air}
    V, F, M = [], [], []
    names = ["old", "mas", "plank"]
    for (i, j, k), st in body.items():
        x0, x1, y0, y1, z0, z1 = xs[i], xs[i + 1], ys[j], ys[j + 1], zs[k], zs[k + 1]
        for d, q in (((1, 0, 0), ((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1))),
                     ((-1, 0, 0), ((x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1))),
                     ((0, 1, 0), ((x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1))),
                     ((0, -1, 0), ((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1))),
                     ((0, 0, 1), ((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1))),
                     ((0, 0, -1), ((x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0)))):
            if (i + d[0], j + d[1], k + d[2]) in body: continue
            n = len(V); V += q; F.append((n, n + 1, n + 2, n + 3) if inside else (n + 3, n + 2, n + 1, n))
            wall = d[2] == 0
            split = 1.75 if st != O else 99
            M.append(2 if (st == T and d[2] == 1 and not inside) else 1 if (st != O and z0 >= split and (wall or inside)) else
                     1 if (st == C and d[2] == 1 and not inside and z1 > 3.0) else 0)
    return mesh(name, V, F, names, M, SHELL if not inside else CUT)
grid(AIR, "Shell")

# ------------------------------------------------------------------ props
LAMPS = []
def lantern(x, y, z, power=60, stand=False):
    box(-.09, .09, -.09, .09, 0, .26, "lamp", at=(x, y, z)).visible_shadow = False; box(-.11, .11, -.11, .11, .26, .31, "iron", at=(x, y, z))
    if stand: cyl(x, y, z - 1.5, z, .03, "iron"); cyl(x, y, z - 1.5, z - 1.46, .22, "iron")
    LAMPS.append((x, y, z + .13, power, into))

def bars(x0, x1, y, z0, z1, gap=None, door=None):
    """A barred front along x. `gap` = (from, to height) left open between two cross bars; `door` = (x0, x1)."""
    n = max(2, round((x1 - x0) / .14))
    for k in range(n + 1):
        x = x0 + (x1 - x0) * k / n
        for a, b in ([(z0, z1)] if not gap or (door and door[0] - .02 <= x <= door[1] + .02) else [(z0, gap[0]), (gap[1], z1)]):
            box(x - .018, x + .018, y - .018, y + .018, a, b, "iron")
    for z in [z0 + .1, z1 - .06] + ([gap[0], gap[1]] if gap else [(z0 + z1) / 2]):
        box(x0, x1, y - .03, y + .03, z - .025, z + .025, "iron")
    if door:
        for x in door: box(x - .035, x + .035, y - .05, y + .05, z0, z1, "iron")
        box(door[0], door[1], y - .035, y + .035, z0 + 1.0, z0 + 1.06, "iron")
        box(door[1] - .22, door[1] - .02, y - .08, y + .08, z0 + .92, z0 + 1.14, "iron")

def bed(x, y, z, yaw):
    at = (x, y, z)
    box(-.45, .45, -1, 1, .18, .30, "wood", yaw, at)
    for a in (-.41, .41):
        for b in (-.95, .95): box(a - .05, a + .05, b - .05, b + .05, 0, .42, "wood", yaw, at)
    box(-.42, .42, .97, 1.03, .3, .75, "wood", yaw, at)
    box(-.42, .42, -.96, .55, .30, .43, "cloth", yaw, at); box(-.32, .32, .60, .92, .30, .42, "straw", yaw, at)

def bench(x, y, z, yaw, half=.8):
    at = (x, y, z); box(-half, half, -.16, .16, .38, .44, "wood", yaw, at)
    for a in (-half + .15, half - .15): box(a - .05, a + .05, -.14, .14, 0, .38, "wood", yaw, at)

def table(x, y, z, yaw, hx=1.1, hy=.4, h=.76):
    at = (x, y, z); box(-hx, hx, -hy, hy, h - .06, h, "wood", yaw, at)
    for a in (-hx + .1, hx - .1):
        for b in (-hy + .08, hy - .08): box(a - .05, a + .05, b - .05, b + .05, 0, h - .06, "wood", yaw, at)

def leaf(x, y, z, w, h, yaw):
    box(0, w, -.04, .04, 0, h, "wood", yaw, (x, y, z))
    for q in (.35, h - .35): box(0, w * .8, -.055, .055, q - .04, q + .04, "iron", yaw, (x, y, z))

def man(x, y, z, yaw):
    at = (x, y, z)
    for s in (-.11, .11): box(s - .07, s + .07, -.09, .09, 0, .85, "man", yaw, at)
    box(-.22, .22, -.13, .13, .85, 1.48, "man", yaw, at); ball(x, y, z + 1.65, .1, .115, .14, "man")
    for s in (-.28, .28): box(s - .05, s + .05, -.07, .07, .85, 1.46, "man", yaw, at)

# upper level ---------------------------------------------------------
into = UPPER
def gate():
    n = 13                                                                          # the gate in the old barred opening, across x 8.45
    for k in range(n + 1):
        y = -41 + 2 * k / n; box(8.43, 8.47, y - .018, y + .018, U, 2.7, "iron")
    for z in (U + .1, 1.35, 2.62): box(8.41, 8.49, -41, -39, z - .03, z + .03, "iron")
    for y in (-40.75, -39.65): box(8.40, 8.50, y - .035, y + .035, U, 2.7, "iron")
    box(8.36, 8.54, -39.9, -39.68, 1.2, 1.45, "iron")
gate()
for x in (11.6, 14.9, 18.0, 21.2):                                                  # the gallery's props
    for y in (-41.08, -38.92): box(x - .1, x + .1, y - .1, y + .1, U, 2.88, "wood")
    box(x - .11, x + .11, -41.2, -38.8, 2.86, 3.1, "wood")
lantern(10.9, -38.93, 2.0); lantern(17.2, -38.93, 2.0); lantern(22.4, -41.07, 2.0)
import random; R = random.Random(7)
for k in range(34):                                                                 # the clogs
    a, r = R.uniform(0, 6.28), R.uniform(0, .5); x, y = 9.75 + r * math.cos(a) * .8, -39.35 + r * math.sin(a) * .8
    box(-.13, .13, -.05, .05, 0, .1, "wood", R.uniform(0, 180), (x, y, U + max(0, .3 - r * .75) * R.uniform(.3, 1)))
for a, b in LOCK:
    bars(a + .3, b - .3, -41.4, U, 2.5, (U + 1.38, U + 1.88), (b - 1.35, b - .4))
    box(a + .1, a + .9, -44.7, -42.8, U, U + .1, "straw"); cyl(b - .35, -44.4, U, U + .32, .17, "wood", .2)
leaf(12.4, -38.24, U, 1.06, 2.12, 62); leaf(19.0, -38.24, U, 1.06, 2.12, 0)
table(13.0, -35.6, U, 0); bench(13.0, -34.75, U, 0); lantern(13.7, -35.6, U + .78, 45); lantern(18.0, -34.5, 1.9, 35)
box(10.02, 11.7, -37.35, -37.27, U, 2.9, "wood"); box(11.62, 11.7, -37.3, -34.2, U, 2.9, "wood")   # the ladder's closet
for row in range(3):                                                                # the clothes store
    box(17.2, 21.8, -34.75, -34.25, U + .35 + .75 * row, U + .4 + .75 * row, "wood")
    for k in range(8): box(17.35 + .55 * k, 17.75 + .55 * k, -34.7, -34.3, U + .4 + .75 * row, U + .62 + .75 * row, "cloth" if (k + row) % 3 else "box")
# the willing men's hall
for x in [24.6 + 1.42 * k for k in range(8)]: box(x - .11, x + .11, -47, -38, 4.32, 4.6, "wood")
box(24.0, 35.0, -42.65, -42.35, 4.05, 4.32, "wood")
for x in (27.6, 31.4): box(x - .15, x + .15, -42.65, -42.35, U, 4.05, "wood")
for x in (27.3, 29.1, 30.9, 32.7): bed(x, -39.15, U, 0)
for x in (30.0, 31.8, 33.6): bed(x, -45.85, U, 180)
table(29.5, -42.3, U, 0, 1.3); bench(29.5, -41.55, U, 0, 1.2); bench(29.5, -43.05, U, 0, 1.2)
for x in (28.9, 29.4, 30.1): cyl(x, -42.3 + .1, U + .76, U + .82, .1, "wood")
bench(24.35, -43.6, U, 90, 1.0)
cyl(25.6, -45.4, U, U + 1.75, .14, "wood"); box(25.15, 26.05, -45.45, -45.35, U + 1.25, U + 1.35, "wood")   # training corner
ball(25.6, -45.4, U + .95, .26, .26, .36, "straw")
for k in range(4): box(24.05, 24.12, -46.6 + .2 * k, -46.55 + .2 * k, U + .1, U + 1.2, "wood")
for x, y, s in ((24.5, -44.6, .2), (24.95, -44.3, .15), (24.45, -45.05, .13)): ball(x, y, U + s * .8, s * 1.2, s, s * .8, "mas")
lantern(31.4, -42.2, 2.3, 110); lantern(34.8, -42.4, 2.1, 70); lantern(26.2, -46.85, 2.1, 70); lantern(27.6, -42.2, 2.3, 60)
leaf(26.7, -47.08, U, 1.45, 2.18, 68);
# the stair down
lantern(37.65, -46.5, -.2 + 1.2, 60); lantern(35.75, -52.0, -2.2, 60); lantern(37.65, -58.0, D + 2.0, 60)

# deep level ------------------------------------------------------------
into = DEEP
box(35.25, 35.35, -59.3, -57.7, D, -4.4, "wood")
for z in (.4, 1.3, 2.2): box(35.22, 35.38, -59.3, -57.7, D + z - .05, D + z + .05, "iron")
lantern(34.0, -54.15, D + 2.1, 80); lantern(28.0, -60.85, D + 2.1, 60)
for a, b in CELLS:
    for y, s in ((-55.65, 1), (-59.35, -1)):
        bars(a + .35, b - .35, y, D, -4.5, (D + 1.38, D + 1.88), (b - 1.35, b - .42))
        yb = -54.1 if s > 0 else -60.9
        box(a + .1, a + .95, yb - .95, yb + .95, D, D + .12, "straw"); box(a + .15, a + .9, yb - .7, yb + .2, D + .12, D + .17, "cloth")
        cyl(b - .35, yb + .75 * s, D, D + .32, .17, "wood", .2)
lantern(15.1 - .25, -56.12, D + 2.2, 70); lantern(22.55 - .25, -58.88, D + 2.2, 70); lantern(25.9, -56.12, D + 2.2, 40); lantern(7.15, -56.5, D + 2.2, 60)
SITTER = []
for x in (11.4, 16.6):                                                              # the workroom's pillars
    for y in (-49.0, -43.0):
        box(x - .55, x + .55, y - .55, y + .55, D, -1.4, "old"); box(x - .75, x + .75, y - .75, y + .75, D, D + .5, "old")
        box(x - .75, x + .75, y - .75, y + .75, -2.0, -1.4, "old")
for a, b, c, d in ((8.0, 20.0, -40.05, -39.99), (7.99, 8.05, -52.0, -40.0), (19.95, 20.01, -52.0, -40.0)):
    box(a, b, c, d, -3.95, -3.4, "band")
box(13.1, 14.9, -46.75, -45.25, D, D + .16, "old")                                  # the table on a low step
box(12.95, 15.05, -46.45, -45.55, D + .68, D + .9, "old"); box(13.3, 14.7, -46.3, -45.7, D + .16, D + .68, "old")
for x in (13.4, 14.05, 14.6): box(x - .04, x + .04, -46.48, -45.52, D + .9, D + .925, "box")
for x, y in ((10.2, -41.2), (13.0, -41.0), (15.2, -41.0), (18.6, -41.8), (19.0, -44.4)):   # empty stands
    box(x - .35, x + .35, y - .35, y + .35, D, D + 1.0, "stand"); box(x - .42, x + .42, y - .42, y + .42, D + 1.0, D + 1.1, "stand")
table(18.9, -50.6, D, 90, 1.1, .42); table(16.4, -51.45, D, 0, 1.0, .4); bench(12.6, -51.6, D, 0, .9)
for x, y, h in ((18.8, -50.0, .25), (19.0, -50.5, .18), (18.8, -51.1, .3), (16.0, -51.5, .22), (16.5, -51.35, .16)):
    cyl(x, y, D + .76, D + .76 + h, .08, "cask", .05)
cyl(12.3, -45.2, D, D + .35, .2, "wood", .24); cyl(15.6, -46.9, D, D + .45, .18, "wood")
lantern(12.4, -47.0, D + 1.5, 120, True); lantern(15.6, -44.9, D + 1.5, 120, True); lantern(18.6, -51.3, D + .78, 60); lantern(8.2, -48.6, D + 2.4, 60); lantern(16.6, -42.3, D + 2.2, 60)
for x in (22.0, 23.7, 25.4): bed(x, -45.2, D, 0)
bed(25.8, -49.9, D, 180); lantern(21.2, -46.3, D + 2, 50)
table(4.2, -43.6, D, 0, 1.2, .4); box(2.55, 2.95, -48.5, -45, D, D + 2.0, "wood"); lantern(4.8, -43.6, D + .78, 45)
for k in range(4): ball(8.5 + .55 * (k % 2), -36.45 - .5 * (k // 2), D + .22, .3, .22, .22, "lime")
box(11.0, 11.8, -38.8, -38.0, D, D + .3, "cloth"); lantern(8.2, -38.5, D + 1.9, 40)
for x in (10.6, 11.3): box(x - .03, x + .03, -36.15, -36.09, D, U + 1, "iron")
for k in range(26): box(10.6, 11.3, -36.14, -36.10, D + .28 * (k + 1), D + .28 * (k + 1) + .03, "iron")

# the bailey -------------------------------------------------------------
into = BAILEY
def ground():
    hole = (23.99, 26.11, -52.9, -46.4)
    for x0, x1, y0, y1 in ((-2, hole[0], -72, -26), (hole[1], 56, -72, -26), (hole[0], hole[1], -72, hole[2]), (hole[0], hole[1], hole[3], -26)):
        mesh("g", [(x0, y0, 10), (x1, y0, 10), (x1, y1, 10), (x0, y1, 10)], [(0, 1, 2, 3)], ["grass"])
    mesh("path", [(24.4, -45.8, 10.02), (25.8, -45.8, 10.02), (21.5, -30, 10.02), (19.5, -30, 10.02)], [(0, 1, 2, 3)], ["earth"])
ground()
X0, X1, Y0, Y1 = 23.35, 26.75, -53.5, -45.8                                         # the shelter: walls 0.6 m
for b in ((X0, 24.0, Y0, Y1), (26.1, X1, Y0, Y1), (24.0, 26.1, Y0, Y0 + .6), (24.0, 24.45, -46.4, Y1), (25.65, 26.1, -46.4, Y1)):
    box(*b, 9.6, 10.7, "old"); box(b[0], b[1], b[2], b[3], 10.7, 12.0, "mas")
box(24.45, 25.65, -46.4, Y1, 12.0, 12.35, "old")
def roof():
    xm = (X0 + X1) / 2; a, b, h, t = X0 - .25, X1 + .25, 12.0, 13.05
    v = [(a, Y0 - .2, h), (xm, Y0 - .2, t), (b, Y0 - .2, h), (a, Y1 + .35, h), (xm, Y1 + .35, t), (b, Y1 + .35, h)]
    v += [(x, y, z - .14) for x, y, z in v]
    mesh("roof", v, [(0, 1, 4, 3), (1, 2, 5, 4), (6, 9, 10, 7), (7, 10, 11, 8), (0, 3, 9, 6), (2, 8, 11, 5), (0, 6, 7, 1), (1, 7, 8, 2), (3, 4, 10, 9), (4, 5, 11, 10)], ["mas"])
    for y in (Y1 - .02, Y0 + .02): mesh("gable", [(X0, y, 12), (X1, y, 12), (xm, y, 12.95)], [(0, 1, 2), (2, 1, 0)], ["mas"])
roof()
leaf(24.45, -45.95, 10.0, 1.2, 2.0, 0); lantern(26.2, -45.6, 11.6, 130)
P = json.load(open(PARTS)); cx, cz = 25.0, -52.0
def fort():
    tone = {"Ft": "mas", "Wh": "wood", "In": "wood", "Sm": "wood"}
    for p in P["pieces"]:
        pos = p.get("position") or [p.get("x"), p.get("y", 0), p.get("z")]
        for o in FORT:
            if o.name.startswith("FortWalls_" + p["name"] + "_") and "Underkeep" not in o.name and o.name[len("FortWalls_" + p["name"]) + 1:].count("_") == 0:
                o.location = (cx + pos[0], cz + pos[2], 10.0 + pos[1])
                for i, m in enumerate(o.data.materials):
                    n = m.name
                    o.data.materials[i] = MAT["old" if n in ("Ft_Worn", "Ft_Ancient", "Ft_Band") else "iron" if "Iron" in n else tone.get(n[:2], "mas")]
                for c in list(o.users_collection): c.objects.unlink(o)
                BAILEY.objects.link(o)
fort()
for o in [o for o in FORT if BAILEY not in o.users_collection]: bpy.data.objects.remove(o)

# ------------------------------------------------------------------ render
r = scene.render; r.engine = 'BLENDER_EEVEE'; r.resolution_x, r.resolution_y, r.resolution_percentage = 1920, 1080, 100
r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'
scene.view_settings.view_transform = 'Standard'; scene.eevee.taa_render_samples = 32
scene.eevee.shadow_pool_size = '1024'
try: scene.eevee.use_raytracing = False
except Exception: pass
w = scene.world or bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam); scene.camera = cam
cam.data.clip_start = .03; cam.data.clip_end = 400

def light(p, power, col=(1, .78, .5), radius=.12):
    l = bpy.data.lights.new("L", 'POINT'); l.energy = power; l.color = col; l.shadow_soft_size = radius
    o = bpy.data.objects.new("L", l); o.location = p; LIGHTS.objects.link(o)

# id, name, position, look-at, horizontal field of view, collections, ambient, fill lights
VIEWS = [
    ("U1", "willing men hall", (24.4, -38.9, 2.05), (29.9, -43.9, 1.35), 88, (SHELL, UPPER), .32, [((29.5, -42.3, 3.4), 160)]),
    ("U2", "gallery through the gate", (5.7, -40.55, 1.95), (12.0, -39.95, 1.6), 70, (SHELL, UPPER), .22, [((4.5, -38.2, 2.9), 60)]),
    ("U3", "stair down", (36.45, -44.3, 1.85), (36.75, -50.0, -1.75), 78, (SHELL, UPPER, DEEP), .25, [((36.7, -43.2, 2.5), 30), ((36.7, -55, -3.2), 40)]),
    ("U4", "cell row", (26.0, -57.05, D + 1.75), (18.0, -57.55, D + 1.6), 78, (SHELL, DEEP), .25, [((18, -57.5, -3.6), 60)]),
    ("U5", "talk at the bars", (17.05, -58.0, D + 1.68), (16.85, -55.0, D + 1.42), 72, (SHELL, DEEP), .28, [((17.4, -57.6, -3.6), 45), ((16.9, -54.6, -4.4), 14)]),
    ("U6", "workroom", (8.35, -46.9, D + 1.85), (14.6, -45.7, D + 1.75), 90, (SHELL, DEEP), .28, [((14, -46, -2.0), 260)]),
    ("U7", "cutaway from above", (18.0, -94.0, 78.0), (18.0, -39.0, -7.0), 47, (CUT, UPPER, DEEP), .9, []),
    ("U8", "bailey shelter at night", (20.3, -37.6, 11.75), (25.6, -47.4, 11.55), 66, (BAILEY,), .16, []),
]
LIFT, SHIFT = D - U, 23.0
for vid, name, pos, at, fov, show, amb, fill in VIEWS:
    if ONLY and vid not in ONLY: continue
    for o in list(LIGHTS.objects): bpy.data.objects.remove(o)
    for o in list(CUT.objects): bpy.data.objects.remove(o)
    extra = []
    if vid == "U5":
        into = DEEP; before = set(DEEP.objects); man(16.55, -55.0, D, 0); extra = [o for o in DEEP.objects if o not in before]
    for c in (SHELL, UPPER, DEEP, BAILEY, CUT, LIGHTS): c.hide_render = not (c in show or c is LIGHTS)
    for x, y, z, p, c in LAMPS:
        if c in show and vid != "U7": light((x, y, z), p)
    for p, e in fill: light(p, e, (.75, .82, 1), .8)
    moved, hidden = [], []
    if vid == "U7":                                                                 # two floors, the upper one lifted off the lower
        up = [b for b in AIR if b[4] >= U - .01 and b[4] < 3.0 and b[0] > -4 and not (b[4] == -3.8)]
        lo = [b for b in AIR if b[4] < -2.5 and b[4] != -3.8]
        upc = [(a, b, c, d, e, min(f, e + 2.4), s) for a, b, c, d, e, f, s in up]; loc = [(a, b, c, d, e, min(f, e + 2.4), O) for a, b, c, d, e, f, s in lo]
        opened = lambda bs: [(a, b, c, d, e, e + 9, s) for a, b, c, d, e, f, s in bs]
        n = set(CUT.objects); grid(opened(up), "CutUp", upc)
        for o in set(CUT.objects) - n: o.location.z += LIFT; o.location.y += SHIFT
        grid(opened(lo), "CutLow", loc)
        for o in UPPER.objects:
            top = max((o.matrix_world @ Vector(v)).z for v in o.bound_box); mid = (o.matrix_world @ Vector(o.bound_box[0]))
            if min((o.matrix_world @ Vector(v)).z for v in o.bound_box) > U + 2.4 or mid.z < 0 or mid.x > 35.4: o.hide_render = True; hidden.append(o)
            o.location.z += LIFT; o.location.y += SHIFT; moved.append(o)
        for o in DEEP.objects:
            if min((o.matrix_world @ Vector(v)).z for v in o.bound_box) > D + 2.5: o.hide_render = True; hidden.append(o)
        s = bpy.data.lights.new("S", 'SUN'); s.energy = 2.2; so = bpy.data.objects.new("S", s); so.rotation_euler = (math.radians(38), math.radians(-24), 0); LIGHTS.objects.link(so)
    if vid == "U8":
        s = bpy.data.lights.new("S", 'SUN'); s.energy = .35; s.color = (.55, .68, 1); so = bpy.data.objects.new("S", s); so.rotation_euler = (math.radians(42), math.radians(30), 0); LIGHTS.objects.link(so)
    bg.inputs[0].default_value = (.62, .70, .92, 1) if vid not in ("U7", "U8") else (.8, .8, .8, 1) if vid == "U7" else (.10, .15, .30, 1)
    bg.inputs[1].default_value = amb
    cam.location = pos; cam.rotation_euler = (Vector(at) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(fov)
    r.filepath = os.path.join(OUT, f"{vid} {name} ref.png"); bpy.ops.render.render(write_still=True); print("WROTE", r.filepath)
    for o in moved: o.location.z -= LIFT; o.location.y -= SHIFT
    for o in hidden: o.hide_render = False
    for o in extra: bpy.data.objects.remove(o)
