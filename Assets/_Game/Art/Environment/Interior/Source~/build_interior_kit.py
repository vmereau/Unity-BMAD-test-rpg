"""The interior kit: chests, seats, tables, beds, cooking stations, sick-house furniture and table things.

    blender -b --factory-startup -P build_interior_kit.py [-- --out <models folder> --only Bench_Table,Chair]

Writes one FBX per model and InteriorKit.json (triangles, sizes, slots, pivots, colliders, seats, lie heights).
Frame: Unity's, metres, origin on the floor under the middle; the front looks to +Z; beds lie along X, pillow at +X.
Lids are their own object `Lid` with the pivot on the hinge: they open with a negative turn round X.
Slots -> materials: MANIFEST / InteriorKit.json. Same seeds, same files.
"""
import json, math, os, sys
import bpy
_H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, _H)
from interior_lib import *

MODELS = {}
def model(seed):
    def deco(fn): MODELS[fn.__name__] = (fn, seed); return fn
    return deco
def curve(pts, n=3):
    """Catmull-Rom through pts, n steps between two of them."""
    P = [pts[0]] + list(pts) + [pts[-1]]; out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i - 1:i + 3]
        for k in range(n): t = k / n; out.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in range(3)))
    return out + [pts[-1]]
arc = lambda c, r, a0, a1, n, u, w: [add(add(c, u, r * math.cos(a0 + (a1 - a0) * k / n)), w, r * math.sin(a0 + (a1 - a0) * k / n)) for k in range(n + 1)]


# ======================================================================================= chests
def crate_sides(b, L, D, y0, y1, th, mat, courses, wob=0.0015):
    """Four sides of planks lying on one another, their ends lapped in turn like fingers."""
    for k in range(courses):
        a, c = y0 + (y1 - y0) * k / courses, y0 + (y1 - y0) * (k + 1) / courses - 0.002; full = k % 2 == 0
        for s in (-1, 1):
            z = s * (D / 2 - th / 2); hx = L / 2 if full else L / 2 - th - 0.0005
            b.box((-hx, a, z - th / 2), (hx, c, z + th / 2), 0, mat, segs=2, wob=wob)
            x = s * (L / 2 - th / 2); hz = D / 2 - th - 0.0005 if full else D / 2
            b.box((x - th / 2, a, -hz), (x + th / 2, c, hz), 2, mat)


def worker_chest(m, L, D, H, mended):
    b = m.part(); hy = H - 0.035; lid = m.part("Lid", (0, hy, -D / 2)); th = 0.02; r = m.rng
    for s in (-1, 1): b.box((s * (L / 2 - 0.09) - 0.03, 0, -D / 2 + 0.02), (s * (L / 2 - 0.09) + 0.03, 0.035, D / 2 - 0.02), 2, "Board")
    b.boards((-L / 2 + th, 0.035, -D / 2 + th), (L / 2 - th, 0.052, D / 2 - th), 0, 2, "Board", plain=True)
    crate_sides(b, L, D, 0.035, hy, th, "Board", 2 if H < 0.4 else 3)
    for s in (-1, 1):                                                                  # cleats nailed over the joints
        for z in (-1, 1): b.box((s * (L / 2 - 0.045) - 0.03, 0.03, z * (D / 2 + 0.008) - 0.009), (s * (L / 2 - 0.045) + 0.03, hy - 0.012, z * (D / 2 + 0.008) + 0.009), 1, "Board", ch=0.003)
        for y in (0.09, hy - 0.07):
            for z in (-1, 1): b.rivet((s * (L / 2 - 0.045) + r.uniform(-0.01, 0.01), y, z * (D / 2 + 0.017)), (0, 0, z), 0.006, 0.003, sides=5)
        y, x = hy * 0.72, s * L / 2                                                     # rope handles, knotted inside
        b.tube([(x - s * 0.012, y, -0.09), (x + s * 0.02, y - 0.004, -0.088), (x + s * 0.034, y - 0.04, -0.06), (x + s * 0.03, y - 0.062, 0), (x + s * 0.034, y - 0.042, 0.06), (x + s * 0.02, y - 0.004, 0.088), (x - s * 0.012, y, 0.09)], 0.011, "Rope")
        for z in (-0.09, 0.09): b.blob((x + s * 0.004, y, z), (0.024, 0.04, 0.036), "Rope", 1, 1, 6, 4)
    lid.boards((-L / 2 - 0.018, hy + 0.002, -D / 2 - 0.002), (L / 2 + 0.018, hy + 0.024, D / 2 + 0.03), 0, 2, "Board", ragged=0.012, uneven=0.0015, segs=2, wob=0.002)
    for s in (-1, 1):
        x = s * (L / 2 - 0.14); lid.box((x - 0.035, hy + 0.024, -D / 2 + 0.02), (x + 0.035, hy + 0.042, D / 2 + 0.012), 2, "Board")
        for z in (-0.3, 0.02, 0.32): lid.rivet((x, hy + 0.042, z * D), UP, 0.006, 0.003, sides=5)
        lid.strap([(s * (L / 2 - 0.22), hy + 0.026, -D / 2 + 0.07), (s * (L / 2 - 0.22), hy + 0.027, -D / 2 - 0.006), (s * (L / 2 - 0.22), hy - 0.06, -D / 2 - 0.008)], X, 0.045, 0.004, "Leather")
    if mended: lid.box((0.02, hy + 0.0245, -D * 0.28), (0.2, hy + 0.034, D * 0.02), 0, "Oak")
    lid.strap([(0, hy + 0.027, D / 2 - 0.05), (0, hy + 0.027, D / 2 + 0.034), (0, hy - 0.085, D / 2 + 0.034)], X, 0.035, 0.004, "Leather")   # a thong over a peg
    b.rod((0, hy - 0.066, D / 2 - 0.01), (0, hy - 0.066, D / 2 + 0.055), 0.008, "Board", sides=6)
    m.col("Box", (-L / 2, 0, -D / 2), (L / 2, H + 0.007, D / 2 + 0.02)); m.note(lid_axis="x", lid_open=-100, use="worker's box: huts, bunkhouse, sick house, yards; not locked by look")


@model(11)
def Chest_WorkerBox_A(m): worker_chest(m, 0.80, 0.46, 0.43, False)
@model(23)
def Chest_WorkerBox_B(m): worker_chest(m, 0.66, 0.40, 0.36, True)


def padlock(p, x, y, z):
    p.box((x - 0.034, y - 0.072, z - 0.013), (x + 0.034, y, z + 0.013), 1, "Iron", ch=0.007)
    p.tube(arc((x, y + 0.006, z), 0.021, 0, math.pi, 6, X, UP) , 0.0055, "Iron", sides=5)
    p.rivet((x, y - 0.036, z + 0.013), Z, 0.009, 0.004)


def ring_handle(p, x, y, s, r=0.05):
    p.box((x - (0.004 if s > 0 else 0.001), y - 0.03, -0.075), (x + (0.004 if s > 0 else 0.004), y + 0.03, 0.075), 2, "Iron", ch=0.002)
    for z in (-0.055, 0.055): p.rivet((x + s * 0.003, y, z), (s, 0, 0), 0.016, 0.016)
    p.tube([(x + s * 0.016, y, -0.055), (x + s * 0.024, y - 0.035, -0.052), (x + s * 0.026, y - 0.056, -0.03), (x + s * 0.026, y - 0.06, 0), (x + s * 0.026, y - 0.056, 0.03), (x + s * 0.024, y - 0.035, 0.052), (x + s * 0.016, y, 0.055)], 0.0075, "Iron", sides=6)


@model(31)
def Chest_Company(m):
    L, D, hy, top = 1.05, 0.56, 0.44, 0.545; b = m.part(); lid = m.part("Lid", (0, hy, -D / 2)); th = 0.028
    b.box((-L / 2 + 0.02, 0, D / 2 - 0.09), (L / 2 - 0.02, 0.05, D / 2 - 0.03), 0, "Oak"); b.box((-L / 2 + 0.02, 0, -D / 2 + 0.03), (L / 2 - 0.02, 0.05, -D / 2 + 0.09), 0, "Oak")
    b.box((-L / 2 + th, 0.05, -D / 2 + th), (L / 2 - th, 0.07, D / 2 - th), 0, "Oak", plain=True); crate_sides(b, L, D, 0.05, hy, th, "Oak", 3)
    crate_sides(lid, L + 0.012, D + 0.012, hy + 0.004, top - 0.03, 0.026, "Oak", 1); lid.boards((-L / 2 - 0.014, top - 0.03, -D / 2 - 0.014), (L / 2 + 0.014, top, D / 2 + 0.014), 0, 2, "Oak")
    e = 0.004; zf, zb = D / 2 + e, -D / 2 - e; lf, lb = D / 2 + 0.014 + e, -D / 2 - 0.014 - e
    for x in (-0.36, 0.36):
        b.strap([(x, 0.045, D / 2 - 0.12), (x, 0.045, zf), (x, hy - 0.004, zf)], X, 0.055, 0.006); b.strap([(x, 0.05, zb), (x, hy - 0.05, zb)], X, 0.05, 0.006)
        lid.strap([(x, hy - 0.06, lb), (x, top + e, lb), (x, top + e, lf), (x, hy + 0.012, lf)], X, 0.055, 0.006)
        b.tube([(x - 0.035, hy, zb - 0.008), (x + 0.035, hy, zb - 0.008)], 0.009, "Iron", sides=6)
        for y in (0.12, 0.33): b.rivet((x, y, zf + 0.003), Z, 0.010, 0.006)
        for z in (-0.17, 0.0, 0.17): lid.rivet((x, top + e + 0.003, z), UP, 0.010, 0.006)
    for sx in (-1, 1):                                                                  # corner irons, at the foot and under the lid
        for y in (0.085, hy - 0.035):
            for sz in (1,):
                b.strap([(sx * (L / 2 - 0.13), y, sz * (D / 2 + 0.0035)), (sx * (L / 2 + 0.0035), y, sz * (D / 2 + 0.0035)), (sx * (L / 2 + 0.0035), y, sz * (D / 2 - 0.12))], UP, 0.045, 0.005)
                b.rivet((sx * (L / 2 - 0.09), y, sz * (D / 2 + 0.006)), (0, 0, sz), 0.008, 0.005); b.rivet((sx * (L / 2 + 0.006), y, sz * (D / 2 - 0.08)), (sx, 0, 0), 0.008, 0.005)
        ring_handle(b, sx * L / 2, 0.29, sx)
    lid.strap([(0, top + e, 0.06), (0, top + e, lf), (0, hy - 0.10, lf)], X, 0.05, 0.007); lid.rivet((0, top + 0.008, 0.1), UP, 0.01, 0.006); lid.rivet((0, top + 0.008, 0.19), UP, 0.01, 0.006)
    b.box((-0.05, hy - 0.15, D / 2), (0.05, hy - 0.02, D / 2 + 0.005), 1, "Iron", ch=0.002)
    b.tube(arc((0, hy - 0.055, lf + 0.002), 0.017, -math.pi / 2, math.pi / 2, 5, Z, UP), 0.005, "Iron", sides=5); padlock(b, 0, hy - 0.076, lf + 0.018)
    m.col("Box", (-L / 2 - 0.01, 0, -D / 2 - 0.02), (L / 2 + 0.01, top + 0.01, D / 2 + 0.02)); m.note(lid_axis="x", lid_open=-95, use="iron-bound Company chest: store back room, armoury, staff house, tally room; reads as locked")


@model(37)
def Chest_Strongbox(m):
    L, D, hy = 0.62, 0.42, 0.31; b = m.part(); lid = m.part("Lid", (0, hy, -D / 2)); th = 0.03; e = 0.004
    b.box((-L / 2, 0, -D / 2), (L / 2, 0.035, D / 2), 0, "Oak", plain=True); crate_sides(b, L, D, 0.035, hy, th, "Oak", 2, 0)
    rise = 0.055; y1 = hy + 0.05; prof = [(-D / 2, hy + 0.004), (-D / 2, y1), (-D / 2 + 0.10, y1 + rise), (D / 2 - 0.10, y1 + rise), (D / 2, y1), (D / 2, hy + 0.004)]     # coffered lid
    for (z0, a), (z1, c) in zip(prof, prof[1:]):
        n = norm((0, z1 - z0, -(c - a))); p = lambda x: (x, (a + c) / 2 - n[1] * 0.011, (z0 + z1) / 2 - n[2] * 0.011); lid.board(p(-L / 2), p(L / 2), math.hypot(z1 - z0, c - a), 0.022, "Oak", up=n, ch=0.002)
    for s in (-1, 1):
        x = s * (L / 2 - 0.013); lid.box((x - 0.013, hy + 0.004, -D / 2 + 0.02), (x + 0.013, y1 + 0.004, D / 2 - 0.02), 2, "Oak"); lid.board((x, y1 + 0.028, -D / 2 + 0.07), (x, y1 + 0.028, D / 2 - 0.07), 0.026, 0.05, "Oak")
    off = [(z + (-e if z < 0 else e) * (1 if abs(abs(z) - D / 2) < 1e-6 else 0), y + (e if y > hy + 0.02 else 0)) for z, y in prof]
    for x in (-L / 2 + 0.03, -0.12, 0.12, L / 2 - 0.03):
        lid.strap([(x, y, z) for z, y in off], X, 0.055, 0.006); b.strap([(x, 0.0, D / 2 + e), (x, hy - 0.002, D / 2 + e)], X, 0.055, 0.006); b.strap([(x, 0.0, -D / 2 - e), (x, hy - 0.002, -D / 2 - e)], X, 0.055, 0.006)
        for z in (-0.08, 0.08): lid.rivet((x, y1 + rise + 0.007, z), UP, 0.011, 0.007)
        for y in (0.032, 0.16, 0.278): b.rivet((x, y, D / 2 + 0.010), Z, 0.011, 0.007)
    for y in (0.032, 0.16, 0.278):
        b.strap([(-L / 2 - e, y, -D / 2 - e - 0.002), (-L / 2 - e, y, D / 2 + e + 0.002), (L / 2 + e, y, D / 2 + e + 0.002), (L / 2 + e, y, -D / 2 - e - 0.002)], UP, 0.05, 0.006)
        for s in (-1, 1):
            for z in (-0.17, 0.17): b.rivet((s * (L / 2 + 0.007), y, z), (s, 0, 0), 0.010, 0.006)
    for s in (-1, 1): ring_handle(b, s * (L / 2 + 0.006), 0.17, s)
    b.box((-0.075, 0.075, D / 2 + 0.008), (0.075, 0.245, D / 2 + 0.018), 1, "Iron", ch=0.006); b.rivet((0, 0.17, D / 2 + 0.018), Z, 0.016, 0.006, sides=8); b.box((-0.004, 0.125, D / 2 + 0.017), (0.004, 0.165, D / 2 + 0.0195), 1, "Soot", plain=True)
    lid.strap([(0, y1 + 0.01, D / 2 + e + 0.004), (0, hy - 0.03, D / 2 + 0.022), (0, hy - 0.085, D / 2 + 0.024)], X, 0.05, 0.008); lid.rivet((0, hy + 0.028, D / 2 + 0.014), Z, 0.012, 0.006)
    m.col("Box", (-L / 2 - 0.01, 0, -D / 2 - 0.01), (L / 2 + 0.01, y1 + rise + 0.01, D / 2 + 0.025)); m.note(lid_axis="x", lid_open=-95, use="strongbox: pay office, ledger room, armoury, boss, keep; two men to carry it")


@model(41)
def Chest_Footlocker(m):
    L, D, hy, top = 0.86, 0.42, 0.30, 0.365; b = m.part(); lid = m.part("Lid", (0, hy, -D / 2)); th = 0.02
    for s in (-1, 1): b.box((s * (L / 2 - 0.1) - 0.035, 0, -D / 2 + 0.01), (s * (L / 2 - 0.1) + 0.035, 0.025, D / 2 - 0.01), 2, "Oak")
    b.box((-L / 2 + th, 0.025, -D / 2 + th), (L / 2 - th, 0.04, D / 2 - th), 0, "Oak", plain=True); crate_sides(b, L, D, 0.025, hy, th, "Oak", 5, 0)
    crate_sides(lid, L, D, hy + 0.003, top - 0.02, th, "Oak", 1); lid.boards((-L / 2 - 0.008, top - 0.02, -D / 2 - 0.004), (L / 2 + 0.008, top, D / 2 + 0.008), 0, 2, "Oak", sizes=(0.18, 0.22))
    for x in (-0.25, 0.25):                                                             # two belts right round
        lid.strap([(x, hy - 0.02, -D / 2 - 0.009), (x, top + 0.003, -D / 2 - 0.009), (x, top + 0.003, D / 2 + 0.012), (x, hy - 0.05, D / 2 + 0.012), (x, hy - 0.13, D / 2 + 0.006)], X, 0.04, 0.004, "Leather")
        b.strap([(x, 0.018, -D / 2 - 0.003), (x, hy - 0.01, -D / 2 - 0.003)], X, 0.04, 0.004, "Leather"); b.strap([(x, 0.03, D / 2 + 0.003), (x, hy - 0.09, D / 2 + 0.003)], X, 0.04, 0.004, "Leather")
        y = hy - 0.075; b.tube([(x - 0.028, y - 0.02, D / 2 + 0.014), (x + 0.028, y - 0.02, D / 2 + 0.014), (x + 0.028, y + 0.02, D / 2 + 0.014), (x - 0.028, y + 0.02, D / 2 + 0.014), (x - 0.028, y - 0.021, D / 2 + 0.014)], 0.004, "Iron", sides=5, cap=False); b.tube([(x, y - 0.022, D / 2 + 0.017), (x, y + 0.024, D / 2 + 0.017)], 0.003, "Iron", sides=5)
    for s in (-1, 1):
        x = s * L / 2; b.strap([(x + s * 0.003, 0.205, -0.085), (x + s * 0.022, 0.20, -0.045), (x + s * 0.026, 0.198, 0), (x + s * 0.022, 0.20, 0.045), (x + s * 0.003, 0.205, 0.085)], UP, 0.034, 0.007, "Leather")
        for z in (-0.082, 0.082): b.rivet((x + s * 0.007, 0.205, z), (s, 0, 0), 0.009, 0.004)
        for z in (-1, 1): lid.strap([(s * (L / 2 - 0.05), top + 0.002, z * (D / 2 + 0.006)), (s * (L / 2 + 0.010), top + 0.002, z * (D / 2 + 0.006)), (s * (L / 2 + 0.010), top + 0.002, z * (D / 2 - 0.05))], UP, 0.03, 0.004)
    b.box((-0.03, hy - 0.09, D / 2), (0.03, hy - 0.02, D / 2 + 0.004), 1, "Iron", ch=0.0015); lid.strap([(0, hy + 0.045, D / 2 + 0.003), (0, hy - 0.075, D / 2 + 0.009)], X, 0.032, 0.005); b.tube(arc((0, hy - 0.055, D / 2 + 0.01), 0.012, -math.pi / 2, math.pi / 2, 4, Z, UP), 0.004, "Iron", sides=5)
    m.col("Box", (-L / 2, 0, -D / 2), (L / 2, top, D / 2 + 0.015)); m.note(lid_axis="x", lid_open=-100, use="soldier's footlocker: at the foot of barracks beds, guard house, keep guard room")


# ======================================================================================= tables and seats
def trestles(b, xs, top, spread0, spread1, mat, half):
    """Splayed trestles as in the canteen's TableSet: bearer, two legs, low rail; one stretcher wedged through them."""
    for x in xs:
        b.box((x - 0.04, top - 0.08, -half), (x + 0.04, top, half), 2, mat, ch=0.006)
        for s in (-1, 1): b.board((x, top - 0.07, s * spread0), (x, 0, s * spread1), 0.07, 0.06, mat, up=X, ch=0.007, segs=2, wob=0.002)
        b.box((x - 0.03, 0.26, -spread1 + 0.06), (x + 0.03, 0.32, spread1 - 0.06), 2, mat, ch=0.005)
    b.box((xs[0] - 0.09, 0.265, -0.03), (xs[-1] + 0.09, 0.315, 0.03), 0, mat, ch=0.005)
    for s, x in ((-1, xs[0]), (1, xs[-1])): b.board((x + s * 0.052, 0.34, 0), (x + s * 0.052, 0.235, 0), 0.022, 0.016, mat, up=X, w2=0.014, plain=True)


@model(51)
def Table_Trestle_A(m):
    b = m.part(); b.boards((-1.1, 0.715, -0.38), (1.1, 0.76, 0.38), 0, 2, "Top", sizes=(0.17, 0.2), ragged=0.02, uneven=0.001, segs=3, wob=0.002, ch=0.006); trestles(b, (-0.8, 0.8), 0.715, 0.2, 0.34, "Oak", 0.34)
    m.col("Top", (-1.1, 0.70, -0.38), (1.1, 0.76, 0.38)); m.col("Trestle_L", (-0.85, 0, -0.34), (-0.75, 0.70, 0.34)); m.col("Trestle_R", (0.75, 0, -0.34), (0.85, 0.70, 0.34)); m.note(use="canteen and tavern long table; bench centres at z +/-0.68")


@model(53)
def Table_Trestle_B(m):
    b = m.part()                                                                        # wider old boards between breadboard ends, one patch
    b.boards((-1.0, 0.718, -0.37), (1.0, 0.76, 0.37), 0, 2, "Top", sizes=(0.23, 0.26), gap=0.005, uneven=0.0015, segs=3, wob=0.002, ch=0.007)
    for s in (-1, 1):
        b.box((s * 1.05 - 0.05, 0.716, -0.385), (s * 1.05 + 0.05, 0.763, 0.38), 2, "Top", ch=0.007)
        for z in (-0.26, 0.0, 0.26): b.rivet((s * 1.05, 0.763, z), UP, 0.009, 0.002, "Oak", sides=6)
    b.box((0.18, 0.7595, -0.17), (0.52, 0.767, -0.06), 0, "Oak", ch=0.003); [b.rivet((x, 0.767, z), UP, 0.005, 0.002, sides=5) for x in (0.2, 0.5) for z in (-0.155, -0.075)]
    trestles(b, (-0.8, 0.8), 0.718, 0.2, 0.34, "Oak", 0.34)
    m.col("Top", (-1.1, 0.70, -0.38), (1.1, 0.765, 0.38)); m.col("Trestle_L", (-0.85, 0, -0.34), (-0.75, 0.70, 0.34)); m.col("Trestle_R", (0.75, 0, -0.34), (0.85, 0.70, 0.34)); m.note(use="same footprint as A: alternate them")


@model(57)
def Bench_Table(m):
    b = m.part(); b.box((-1.08, 0.392, -0.13), (1.08, 0.44, 0.13), 0, "Top", segs=4, wob=0.0025, ch=0.009)
    for x in (-0.8, 0.8):
        s = 1 if x > 0 else -1; b.board((x, 0.394, 0), (x + s * 0.045, 0, 0), 0.19, 0.045, "Oak", up=X, w2=0.25, ch=0.006, segs=2)        # splayed board legs
        b.box((x - 0.035, 0.36, -0.115), (x + 0.035, 0.393, 0.115), 2, "Oak"); b.rivet((x, 0.44, -0.05), UP, 0.011, 0.002, "Oak"); b.rivet((x, 0.44, 0.05), UP, 0.011, 0.002, "Oak")
    b.box((-0.88, 0.16, -0.0175), (0.88, 0.235, 0.0175), 0, "Oak", segs=2, wob=0.002)
    for x in (-0.72, 0.0, 0.72): m.seat(x, 0.44, 0)
    m.col("Seat", (-1.08, 0.38, -0.13), (1.08, 0.44, 0.13)); m.col("Leg_L", (-0.86, 0, -0.12), (-0.78, 0.38, 0.12)); m.col("Leg_R", (0.78, 0, -0.12), (0.86, 0.38, 0.12))
    m.note(use="3 places 0.72 m apart; symmetrical, so the yaw is the side of the table it stands on; two at z +/-0.68 of a trestle table replace TableSet's benches")


@model(59)
def Table_Round(m):
    b = m.part(); R, n = 0.48, 5; cuts = [-R + 2 * R * k / n + (0 if k in (0, n) else m.rng.uniform(-0.012, 0.012)) for k in range(n + 1)]
    for k in range(n):
        z0, z1 = cuts[k] + 0.0015, cuts[k + 1] - 0.0015; pts = []
        for i in range(13): z = z0 + (z1 - z0) * i / 12; pts.append((math.sqrt(max(R * R - z * z, 0.0004)), z))
        for i in range(12, -1, -1): z = z0 + (z1 - z0) * i / 12; pts.append((-math.sqrt(max(R * R - z * z, 0.0004)), z))
        b.poly(pts, 0.70 + m.rng.uniform(-0.001, 0.001), 0.74 + m.rng.uniform(-0.001, 0.001), "Top", 0.005)
    b.box((-0.045, 0.655, -0.42), (0.045, 0.70, 0.42), 2, "Oak", ch=0.006); b.box((-0.36, 0.665, -0.18), (0.36, 0.70, -0.11), 0, "Oak"); b.box((-0.36, 0.665, 0.11), (0.36, 0.70, 0.18), 0, "Oak")
    for k in range(3):
        a = math.radians(90 + 120 * k); d = (math.cos(a), 0, math.sin(a)); b.rod(add((0, 0.66, 0), d, 0.2), add((0, 0, 0), d, 0.36), 0.032, "Oak", r2=0.026, sides=8, swell=0.08)
        a2 = a + math.radians(120); e = (math.cos(a2), 0, math.sin(a2)); q = 0.2 + 0.16 * (0.66 - 0.24 - 0.02 * k) / 0.66; b.rod(add((0, 0.24 + 0.02 * k, 0), d, q), add((0, 0.24 + 0.02 * k, 0), e, q), 0.014, "Oak", sides=6)
    m.col("Top", (-0.46, 0.66, -0.46), (0.46, 0.74, 0.46)); m.col("Foot", (-0.2, 0, -0.2), (0.2, 0.66, 0.2)); m.note(use="tavern small table: stools / chairs at 0.68 m from its middle")


@model(61)
def Chair(m):
    b = m.part(); sh = 0.45; hw = 0.21
    for s in (-1, 1):
        b.rod((s * hw, 0, 0.19), (s * (hw - 0.005), sh + 0.012, 0.18), 0.019, "Oak", r2=0.021, sides=8); b.rod((s * (hw - 0.012), 0, -0.19), (s * (hw - 0.012), sh, -0.175), 0.02, "Oak", sides=8); b.rod((s * (hw - 0.012), sh - 0.02, -0.176), (s * (hw - 0.022), 0.94, -0.255), 0.02, "Oak", r2=0.015, sides=8)
        b.rod((s * hw, 0.19, 0.187), (s * (hw - 0.012), 0.19, -0.184), 0.011, "Oak", sides=6, swell=0.2); b.rod((s * hw, 0.32, 0.184), (s * (hw - 0.012), 0.32, -0.18), 0.011, "Oak", sides=6, swell=0.2)
    b.rod((-hw, 0.23, 0.187), (hw, 0.23, 0.187), 0.012, "Oak", sides=6, swell=0.25); b.rod((-hw, 0.23, -0.184), (hw, 0.23, -0.184), 0.011, "Oak", sides=6)
    def seat(x, y, z): return (x, y + (0.0 if y < 0 else -0.55 * (1 - x * x) * (1 - z * z)), z)
    b.blob((0, sh - 0.014, 0.0), (0.44, 0.042, 0.385), "Mat", 0.4, 0.25, 16, 6, seat)                                                       # rush seat, sagged by use
    for y, w in ((0.62, 0.075), (0.74, 0.075), (0.865, 0.085)):                                                                            # bowed slats
        t = (y - sh) / 0.49; z = -0.176 - 0.079 * t; p = [(-0.195, y, z), (-0.10, y + 0.003, z - 0.018), (0, y + 0.004, z - 0.024), (0.10, y + 0.003, z - 0.018), (0.195, y, z)]
        for q, r in zip(p, p[1:]): b.board(q, r, w, 0.011, "Oak", up=norm((0, 0.16, 1)), ch=0.003, plain=True, row=4)
    m.seat(0, sh, 0.02); m.col("Seat", (-0.22, 0, -0.2), (0.22, 0.45, 0.2)); m.col("Back", (-0.21, 0.45, -0.28), (0.21, 0.95, -0.17)); m.note(use="tavern, keeper's room, staff house, Edric's room, ledger desks")


@model(67)
def Stool(m):
    b = m.part(); b.lathe([(0, 0.415), (0.145, 0.415), (0.158, 0.425), (0.16, 0.444), (0.15, 0.452), (0.09, 0.449), (0, 0.447)], "Top", sides=18, plan=True, wob=0.006); tops = []
    for k in range(3):
        a = math.radians(90 + 120 * k); d = (math.cos(a), 0, math.sin(a)); b.rod(add((0, 0.424, 0), d, 0.10), add((0, 0, 0), d, 0.185), 0.019, "Oak", r2=0.016, sides=8, swell=0.12); tops.append(d)
    for k in range(3): y = 0.17 + 0.025 * k; q = 0.10 + 0.085 * (0.424 - y) / 0.424; b.rod(add((0, y, 0), tops[k], q), add((0, y, 0), tops[(k + 1) % 3], q), 0.0095, "Oak", sides=6, swell=0.15)
    m.seat(0, 0.45, 0); m.col("Seat", (-0.13, 0, -0.13), (0.13, 0.45, 0.13)); m.note(use="everywhere; any yaw")


@model(71)
def Settle(m):
    b = m.part(); L, top = 1.66, 0.44
    for s in (-1, 1):                                                                   # shaped ends: two uprights boards, a wing, an arm
        x = s * (L / 2 - 0.018); b.box((x - 0.018, 0, -0.24), (x + 0.018, 1.27, -0.045), 1, "Oak", ch=0.006, segs=2, wob=0.001); b.box((x - 0.018, 0, -0.043), (x + 0.018, 0.70, 0.15), 1, "Oak", ch=0.006); b.box((x - 0.018, 0, 0.152), (x + 0.018, 0.68, 0.235), 1, "Oak", ch=0.006)
        b.board((x, 1.24, -0.06), (x, 0.70, 0.07), 0.036, 0.10, "Oak", up=(0, 0.25, 1), ch=0.006); b.box((x - 0.032, 0.68, -0.05), (x + 0.032, 0.712, 0.255), 2, "Top", ch=0.008)
    b.boards((-L / 2 + 0.037, top - 0.036, -0.2), (L / 2 - 0.037, top, 0.235), 0, 2, "Top", sizes=(0.2, 0.22), segs=2, wob=0.0015, ch=0.006)
    b.box((-L / 2 + 0.037, 0.03, 0.185), (L / 2 - 0.037, top - 0.037, 0.207), 0, "Oak", ch=0.004)                                           # closed front, a box under the seat
    for x in (-0.4, 0.4): b.box((x - 0.03, 0.03, 0.208), (x + 0.03, top - 0.04, 0.222), 1, "Oak")
    b.boards((-L / 2 + 0.037, 0.05, -0.225), (L / 2 - 0.037, 1.22, -0.203), 1, 0, "Oak", sizes=(0.17, 0.2), ragged=0.0)
    b.box((-L / 2 - 0.01, 1.215, -0.255), (L / 2 + 0.01, 1.262, -0.17), 0, "Oak", ch=0.008, segs=2); b.box((-L / 2 + 0.037, 0.86, -0.203), (L / 2 - 0.037, 0.93, -0.184), 0, "Oak"); b.box((-L / 2 + 0.037, 0.455, -0.203), (L / 2 - 0.037, 0.52, -0.184), 0, "Oak")
    for x in (-0.4, 0.4): m.seat(x, top, 0.03)
    m.col("Seat", (-0.83, 0, -0.24), (0.83, 0.44, 0.235)); m.col("Back", (-0.83, 0.44, -0.255), (0.83, 1.26, -0.18)); m.col("End_L", (-0.83, 0.44, -0.24), (-0.79, 0.71, 0.25)); m.col("End_R", (0.79, 0.44, -0.24), (0.83, 0.71, 0.25)); m.note(use="tavern hearth and guards' corner, 2 places; its back to the draught")


# ======================================================================================= cooking stations and fires
def rubble(b, lo, hi, faces, size=(0.17, 0.30), proud=0.02, mat="Rock"):
    """Single stones laid up a box's faces: ('x', side) or ('z', side)."""
    r = b.rng
    for ax, s in faces:
        a = 2 if ax == 0 else 0; y = lo[1]; plane = hi[ax] if s > 0 else lo[ax]
        while y < hi[1] - 0.03:
            h = r.uniform(0.11, 0.18); h = hi[1] - y if hi[1] - y - h < 0.08 else h; x = lo[a]
            while x < hi[a] - 0.02:
                w = r.uniform(*size); w = hi[a] - x if hi[a] - x - w < 0.11 else w; d = r.uniform(0.06, 0.09)
                l, u = [0, y + 0.004, 0], [0, y + h - 0.004, 0]; l[a], u[a] = x + 0.004, x + w - 0.004; o = plane + s * r.uniform(0.0, proud); l[ax], u[ax] = min(o, o - s * d), max(o, o - s * d)
                c = [(l[i] + u[i]) / 2 for i in range(3)]; g = [u[i] - l[i] for i in range(3)]; j = lambda: r.uniform(-0.006, 0.006); p, q = list(c), list(c); p[a], q[a] = l[a], u[a]; p[1] += j(); q[1] += j(); p[ax] += j(); q[ax] += j()
                b.board(tuple(p), tuple(q), g[ax], g[1], mat, up=UP, ch=r.uniform(0.014, 0.024), segs=1); x += w
            y += h


def coals(b, x0, x1, z0, z1, y, h=0.05):
    n, k = 9, 7; g = [[(x0 + (x1 - x0) * i / (n - 1), y + h * (max(0, (1 - (2 * i / (n - 1) - 1) ** 2) * (1 - (2 * j / (k - 1) - 1) ** 2)) ** 0.5) * b.rng.uniform(0.75, 1.15), z0 + (z1 - z0) * j / (k - 1)) for i in range(n)] for j in range(k)]
    b.sheet(g, "Embers", 0.01, back=False)


def log(b, a, c, r): b.rod(a, c, r, "Timber", sides=7, end=0.02)


def pot(b, c, r, h, mat="Iron", lid=False, stew=True):
    """A cast cauldron on its base centre, three stub feet, a bail."""
    b.lathe([(0, 0.02), (r * 0.62, 0.028), (r * 0.93, h * 0.28), (r, h * 0.52), (r * 0.90, h * 0.82), (r * 0.85, h * 0.9), (r * 0.97, h), (r * 0.93, h + 0.004), (r * 0.80, h * 0.9), (r * 0.86, h * 0.5), (0, h * 0.45)], mat, at=c, sides=16)
    for k in range(3): a = 2 * math.pi * k / 3 + 0.4; d = (math.cos(a), 0, math.sin(a)); b.rod(add(add(c, d, r * 0.62), UP, 0.05), add(add(c, d, r * 0.72), UP, -0.005), 0.013, mat, r2=0.009, sides=5)
    if stew: b.lathe([(r * 0.84, h * 0.76), (0, h * 0.77)], "Stew", at=c, sides=14, closed=False)


def bail(b, c, r, h, top):
    b.tube([add(c, (-r * 0.93, h * 0.92, 0)), add(c, (-r * 0.98, h * 0.92 + (top - h) * 0.45, 0)), add(c, (-r * 0.55, h + (top - h) * 0.86, 0)), add(c, (0, top, 0)), add(c, (r * 0.55, h + (top - h) * 0.86, 0)), add(c, (r * 0.98, h * 0.92 + (top - h) * 0.45, 0)), add(c, (r * 0.93, h * 0.92, 0))], 0.006, "Iron", sides=5)


@model(83)
def Station_BreadOven(m):
    """Front +Z. A rubble base with a wood niche, a stone hearth slab, a clay dome limewashed long ago, coals in the mouth."""
    b = m.part(); W, D = 1.56, 1.50; hw, hd = W / 2, D / 2; nx = 0.32; base = 0.72
    b.box((-hw + 0.04, 0, -hd + 0.03), (-nx, base, hd - 0.05), 1, "Stone", plain=True); b.box((nx, 0, -hd + 0.03), (hw - 0.04, base, hd - 0.05), 1, "Stone", plain=True); b.box((-nx, 0, -hd + 0.03), (nx, base, -0.05), 1, "Soot", plain=True); b.box((-nx, 0.55, -0.06), (nx, base, hd - 0.05), 0, "Soot", plain=True)
    rubble(b, (-hw, 0, -hd), (-nx, base, hd), [(2, 1)]); rubble(b, (nx, 0, -hd), (hw, base, hd), [(2, 1)]); rubble(b, (-hw, 0, -hd + 0.05), (hw, base, hd - 0.09), [(0, 1), (0, -1)])
    b.box((-nx - 0.12, 0.53, hd - 0.15), (nx + 0.12, base - 0.01, hd + 0.03), 0, "Timber", ch=0.012, segs=2, wob=0.003)                       # lintel over the niche
    r = m.rng
    for k in range(9): x, y = -0.23 + 0.115 * (k % 5) + (0.055 if k > 4 else 0), 0.055 + (0.10 if k > 4 else 0); log(b, (x, y, -0.02), (x + r.uniform(-.01, .01), y, 0.60 + r.uniform(-0.03, 0.05)), r.uniform(0.044, 0.054))
    b.boards((-hw - 0.02, base, hd - 0.46), (hw + 0.02, base + 0.075, hd + 0.04), 2, 0, "Rock", sizes=(0.36, 0.44), gap=0.006, ch=0.012, uneven=0.003); b.box((-hw + 0.02, base, -hd + 0.02), (hw - 0.02, base + 0.07, hd - 0.44), 0, "Stone", plain=True)
    # the dome: rings of a flattened half ball, open where the mouth is
    cy, cz = base + 0.06, -0.12; rx, ry, rz = 0.70, 0.68, 0.61; mw, mh = 0.25, 0.36; nu, nv = 40, 13; V, F, U = [], [], []
    for j in range(nv + 1):
        t = math.pi / 2 * j / nv
        for i in range(nu): a = 2 * math.pi * i / nu; k = 1 + 0.016 * wave(3 * math.cos(a) + j * 0.5, 3 * math.sin(a), 2.0); V.append((rx * k * max(math.cos(t), 0.0) ** 0.8 * math.sin(a), cy + ry * k * math.sin(t), cz + rz * k * max(math.cos(t), 0.0) ** 0.8 * math.cos(a)))
    for j in range(nv):
        for i in range(nu):
            q = [j * nu + i, j * nu + (i + 1) % nu, (j + 1) * nu + (i + 1) % nu, (j + 1) * nu + i]; c = [sum(V[k][n] for k in q) / 4 for n in range(3)]
            if c[2] > cz + 0.3 and abs(c[0]) < mw and c[1] < cy + mh: continue
            if j == nv - 1: q = q[:2] + [nv * nu]
            u = [(2.2 * (i + e) / nu * 2, 1.1 * (j + g) / nv) for e, g in ((0, 0), (1, 0), (1, 1), (0, 1))][:len(q)]; F.append(q); U.append(u)
    b._emit(V, F, U, "Daub", ("from", (0, cy, cz)))
    fz = cz + rz + 0.035                                                               # the mouth: an arch of stones with a throat behind
    A = [(-mw, 0.0), (-mw, 0.20)] + [(-mw * math.cos(math.pi * k / 8), 0.20 + 0.17 * math.sin(math.pi * k / 8)) for k in range(1, 8)] + [(mw, 0.20), (mw, 0.0)]
    y0 = base + 0.075; back = cz + rz - 0.32
    TV = [(x, y0 + y, z) for z in (fz - 0.02, back) for x, y in A]; n = len(A); TF = [[i, i + 1, n + i + 1, n + i] for i in range(n - 1)]; TU = [[(TV[k][2], 0.11 * (i + (k % n != i))) for k in f] for i, f in enumerate(TF)]
    b._emit(TV, TF, TU, "Soot", ("from", (0, y0 + 0.16, (fz + back) / 2))); k0 = len(b.f) - len(TF)
    for k in range(k0, len(b.f)): b.f[k].reverse(); b.uv[k].reverse()                  # seen from inside
    b.box((-mw - 0.02, y0 - 0.01, back - 0.03), (mw + 0.02, y0 + 0.42, back), 0, "Soot", plain=True); b.box((-mw, y0 - 0.005, back), (mw, y0 + 0.004, fz - 0.1), 0, "Soot", plain=True)
    pts = [(-mw - 0.06, -0.075 + 0.075), (-mw - 0.06, 0.10), (-mw - 0.055, 0.20)] + [(-(mw + 0.06) * math.cos(math.pi * k / 7), 0.205 + 0.23 * math.sin(math.pi * k / 7)) for k in range(1, 7)] + [(mw + 0.055, 0.20), (mw + 0.06, 0.10), (mw + 0.06, 0.0)]
    for p, q in zip(pts, pts[1:]):
        a, c = (p[0], y0 + p[1], fz - 0.06), (q[0], y0 + q[1], fz - 0.06); d = norm(sub(c, a)); b.board(add(a, d, 0.003), add(c, d, -0.003), 0.17 + r.uniform(-0.01, 0.015), 0.105, "Rock", up=norm(cross(d, Z)), ch=0.014)
    coals(b, -mw + 0.02, mw - 0.02, back + 0.02, fz - 0.13, y0, 0.045); log(b, (-0.16, y0 + 0.05, back + 0.09), (0.13, y0 + 0.06, back + 0.17), 0.028); log(b, (0.17, y0 + 0.055, back + 0.06), (-0.05, y0 + 0.085, back + 0.2), 0.024)
    # a soot tongue over the mouth, a wooden door leaning by, two loaves on the shelf, the peel
    for s, z in ((-1, 0), (1, 0)): b.board((0.62 + s * 0.082, y0, 0.60), (0.62 + s * 0.082, y0 + 0.36, 0.50), 0.158, 0.028, "Oak", up=(0, 0.27, 1), ch=0.005)
    b.board((0.49, y0 + 0.20, 0.572), (0.75, y0 + 0.20, 0.572), 0.05, 0.03, "Oak", up=(0, 0.27, 1), ch=0.004); b.rod((0.55, y0 + 0.2, 0.60), (0.69, y0 + 0.2, 0.60), 0.012, "Oak", sides=6)
    loaf(b, (-0.60, y0, 0.60), 0.115, 0.085); loaf(b, (-0.43, y0, 0.70), 0.10, 0.075)
    b.rod((-0.86, 0.0, 0.58), (-0.80, 1.28, 0.30), 0.016, "Board", sides=7); b.board((-0.80, 1.25, 0.306), (-0.785, 1.60, 0.23), 0.21, 0.014, "Top", up=(1, 0, 0), w2=0.17, ch=0.004)
    m.col("Base", (-0.8, 0, -0.76), (0.8, 0.80, 0.79)); m.col("Dome", (-0.62, 0.80, -0.68), (0.62, 1.36, 0.50)); m.note(use="tavern kitchen: cooking station skin; stands against a wall or in a corner", fire=[0.0, round(y0 + 0.12, 2), round(fz - 0.12, 2)], trigger={"centre": [0, 0.9, 0.35], "size": [1.7, 1.8, 1.3]})


def loaf(b, c, r, h):
    b.lathe([(0, 0.0), (r * 0.86, 0.0), (r, h * 0.3), (r * 0.93, h * 0.62), (r * 0.62, h * 0.9), (0, h)], "BreadCrust", at=c, sides=14, wob=0.02)


@model(89)
def Station_HearthRange(m):
    """Front +Z, back against a wall. A raised hearth between two cheeks, grate of coals, a crane with a pot, a trivet and pan."""
    b = m.part(); hw, zb, zf = 0.86, -0.44, 0.44; bench = 0.40
    b.box((-hw + 0.03, 0, zb), (hw - 0.03, bench - 0.05, zf - 0.04), 0, "Stone", plain=True); rubble(b, (-hw, 0, zb), (hw, bench - 0.05, zf), [(2, 1)]); rubble(b, (-hw, 0, zb), (hw, bench - 0.05, zf - 0.09), [(0, 1), (0, -1)])
    b.boards((-hw - 0.02, bench - 0.05, zb), (hw + 0.02, bench + 0.02, zf + 0.03), 2, 0, "Rock", sizes=(0.4, 0.48), gap=0.006, ch=0.012, uneven=0.003)
    b.box((-hw + 0.05, bench, zb), (hw - 0.05, 1.42, zb + 0.13), 0, "Soot", plain=True)
    for s in (-1, 1):
        x0, x1 = sorted((s * (hw - 0.21), s * hw)); b.box((x0 + 0.03, bench, zb), (x1 - 0.03, 1.40, 0.12), 1, "Stone", plain=True)
        rubble(b, (x0, bench + 0.02, zb), (x1, 1.42, 0.16), [(2, 1)], (0.20, 0.24), 0.012); rubble(b, (x0, bench + 0.02, zb), (x1, 1.42, 0.07), [(0, s)], (0.17, 0.27), 0.012); rubble(b, (x0, bench + 0.02, zb + 0.12), (x1, 1.42, 0.07), [(0, -s)], (0.17, 0.27), 0.005)
    b.box((-hw - 0.05, 1.42, zb), (hw + 0.05, 1.56, 0.24), 0, "Timber", ch=0.014, segs=3, wob=0.004); b.box((-hw - 0.09, 1.56, zb), (hw + 0.09, 1.60, 0.29), 0, "Oak", ch=0.007, segs=2)     # mantel beam and shelf
    b.boards((-hw + 0.21, 1.36, zb + 0.1), (hw - 0.21, 1.42, 0.10), 0, 2, "Soot", plain=True)
    y = bench + 0.02; coals(b, -0.34, 0.30, -0.26, 0.10, y, 0.10)                                                                                                                              # fire
    for x in (-0.30, 0.26):                                                                                                                                                                     # firedogs
        b.strap([(x, y + 0.10, -0.28), (x, y + 0.10, 0.13)], X, 0.018, 0.016); b.strap([(x, y, 0.14), (x, y + 0.27, 0.14)], X, 0.02, 0.018); b.lathe([(0, 0), (0.017, 0.004), (0.021, 0.02), (0.014, 0.036), (0, 0.04)], "Iron", at=(x, y + 0.265, 0.14), sides=8)
        for s in (-1, 1): b.strap([(x, y + 0.055, 0.14), (x + s * 0.05, y + 0.03, 0.15), (x + s * 0.062, y, 0.155)], Z, 0.018, 0.014)
    log(b, (-0.40, y + 0.145, -0.10), (0.38, y + 0.15, -0.06), 0.045); log(b, (-0.36, y + 0.145, 0.02), (0.35, y + 0.14, 0.0), 0.04); log(b, (-0.31, y + 0.215, -0.07), (0.30, y + 0.205, -0.02), 0.037)
    px, pz = -0.585, 0.0; top = 1.26                                                                                                                                                            # crane: post, arm, brace, hook
    b.rod((px, y, pz), (px, top + 0.05, pz), 0.016, "Iron", sides=8, end=0.02); b.strap([(px, top, pz), (0.12, top, pz + 0.03)], norm((0, 0, 1)), 0.016, 0.026); b.tube([(px, top - 0.36, pz), (px + 0.14, top - 0.30, pz + 0.005), (px + 0.30, top - 0.13, pz + 0.012), (px + 0.38, top - 0.012, pz + 0.016)], 0.008, "Iron", sides=6)
    for q in (0.55, 1.2): b.strap([(px - 0.09, q, pz - 0.03), (px + 0.018, q, pz - 0.03), (px + 0.018, q, pz + 0.018), (px - 0.09, q, pz + 0.018)], UP, 0.03, 0.006) if q < 1 else None
    hx = -0.02; b.tube([(hx, top + 0.018, pz + 0.025), (hx + 0.014, top - 0.02, pz + 0.025), (hx, top - 0.09, pz + 0.025), (hx, top - 0.19, pz + 0.025), (hx + 0.022, top - 0.215, pz + 0.025), (hx + 0.03, top - 0.19, pz + 0.025)], 0.0065, "Iron", sides=6)
    c = (hx + 0.012, y + 0.29, pz + 0.025); pot(b, c, 0.165, 0.235); bail(b, c, 0.165, 0.235, top - 0.205 - c[1])
    tx, tz = 0.44, 0.27                                                                                                                                                                         # trivet with a pan, warming on raked coals
    b.lathe([(0.10, 0.10), (0.108, 0.10), (0.108, 0.112), (0.10, 0.112), (0.10, 0.10)], "Iron", at=(tx, y, tz), sides=14)
    for k in range(3): a = 2.09 * k + 0.5; b.rod((tx + 0.10 * math.cos(a), y + 0.106, tz + 0.10 * math.sin(a)), (tx + 0.115 * math.cos(a), y, tz + 0.115 * math.sin(a)), 0.007, "Iron", sides=5)
    b.lathe([(0, 0.112), (0.105, 0.112), (0.135, 0.145), (0.131, 0.146), (0.102, 0.117), (0, 0.117)], "Iron", at=(tx, y, tz), sides=16); b.strap([(tx + 0.12, y + 0.138, tz + 0.03), (tx + 0.22, y + 0.165, tz + 0.055), (tx + 0.36, y + 0.17, tz + 0.09)], norm((-0.25, 0, 1)), 0.022, 0.007)
    b.lathe([(0, 0), (0.055, 0), (0.078, 0.05), (0.08, 0.10), (0.058, 0.155), (0.04, 0.175), (0.046, 0.19), (0.04, 0.19), (0.034, 0.17), (0, 0.16)], "Clay", at=(-0.62, 1.60, 0.02), sides=14); b.lathe([(0, 0), (0.05, 0), (0.066, 0.04), (0.062, 0.10), (0.05, 0.125), (0.054, 0.135), (0.047, 0.135), (0.045, 0.12), (0, 0.11)], "Clay", at=(-0.40, 1.60, 0.05), sides=14)
    for k, l in ((0.30, 0.34), (0.42, 0.30), (0.54, 0.36)): tools(b, k, 1.50, 0.262, l)
    m.col("Hearth", (-0.88, 0, -0.44), (0.88, 0.42, 0.47)); m.col("Cheek_L", (-0.87, 0.42, -0.44), (-0.64, 1.42, 0.17)); m.col("Cheek_R", (0.64, 0.42, -0.44), (0.87, 1.42, 0.17)); m.col("Mantel", (-0.95, 1.42, -0.44), (0.95, 1.6, 0.29)); m.col("Back", (-0.64, 0.42, -0.44), (0.64, 1.42, -0.31))
    m.note(use="garrison hearth, keep, gang long room, or a tavern wall; needs a chimney or a hood above", fire=[0.0, 0.62, -0.02], trigger={"centre": [0, 0.9, 0.35], "size": [1.9, 1.8, 1.2]})


def tools(b, x, y, z, l):
    b.rod((x, y + 0.02, z - 0.03), (x, y + 0.025, z + 0.02), 0.005, "Iron", sides=5); b.strap([(x, y + 0.03, z + 0.012), (x + 0.004, y - l * 0.6, z + 0.010), (x, y - l, z + 0.012)], X, 0.012, 0.005)
    if l > 0.35: b.lathe([(0, 0), (0.028, 0.008), (0.042, 0.03), (0.039, 0.03), (0.026, 0.012), (0, 0.005)], "Iron", at=(x, y - l - 0.03, z + 0.03), sides=10)
    elif l > 0.32: b.box((x - 0.035, y - l - 0.09, z + 0.009), (x + 0.035, y - l, z + 0.013), 1, "Iron", plain=True)
    else: [b.rod((x + s * 0.012, y - l + 0.01, z + 0.012), (x + s * 0.014, y - l - 0.07, z + 0.02), 0.0035, "Iron", sides=5) for s in (-1, 1)]


@model(97)
def Station_SickBrazier(m):
    """An iron fire bowl on three legs with a covered pot over it: water for the ward, poultices, broth."""
    b = m.part(); r = m.rng
    b.lathe([(0, 0.33), (0.12, 0.335), (0.21, 0.38), (0.262, 0.47), (0.272, 0.47), (0.272, 0.482), (0.25, 0.482), (0.20, 0.395), (0.11, 0.355), (0, 0.35)], "Iron", sides=18)
    for k in range(3):
        a = math.radians(90 + 120 * k); d = (math.cos(a), 0, math.sin(a)); w = (-d[2], 0, d[0]); p = lambda q, y: add((0, y, 0), d, q)
        b.strap([p(0.262, 0.50), p(0.275, 0.40), p(0.235, 0.22), p(0.27, 0.06), p(0.33, 0.004), p(0.36, 0.02)], w, 0.03, 0.010); b.strap([p(0.265, 0.48), p(0.265, 0.60), p(0.10, 0.605)], w, 0.022, 0.008); b.rivet(add(p(0.281, 0.42), d, 0), d, 0.010, 0.006)
        q = a + math.radians(120); e = (math.cos(q), 0, math.sin(q)); b.tube([add((0, 0.17, 0), d, 0.245), add((0, 0.17, 0), norm(add(d, e)), 0.16), add((0, 0.17, 0), e, 0.245)], 0.006, "Iron", sides=5)
    coals(b, -0.17, 0.17, -0.17, 0.17, 0.375, 0.085); log(b, (-0.17, 0.45, -0.05), (0.15, 0.47, 0.08), 0.022); log(b, (0.14, 0.45, -0.10), (-0.06, 0.48, 0.14), 0.02)
    c = (0, 0.61, 0); pot(b, c, 0.155, 0.20, stew=False); b.lathe([(0, 0.192), (0.146, 0.196), (0.150, 0.206), (0.10, 0.226), (0, 0.234)], "Oak", at=c, sides=16, plan=True); b.rod((-0.045, 0.61 + 0.243, 0), (0.045, 0.61 + 0.243, 0), 0.010, "Oak", sides=6)
    for s in (-1, 1): b.tube(arc((s * 0.15, 0.61 + 0.165, 0), 0.026, -math.pi / 2, math.pi / 2, 5, (s, 0, 0), UP), 0.005, "Iron", sides=5)
    m.col("Bowl", (-0.27, 0, -0.27), (0.27, 0.60, 0.27)); m.col("Pot", (-0.16, 0.60, -0.16), (0.16, 0.86, 0.16)); m.note(use="sick ward: cooking station skin; stands free, one step from the cots", fire=[0, 0.52, 0], trigger={"centre": [0, 0.6, 0], "size": [1.1, 1.3, 1.1]})


# ======================================================================================= beds
def mattress(b, x0, x1, z0, z1, y0, h, mat="Sack", sag=0.12, seed=1.0):
    def d(x, y, z): return (x, y - (sag * (1 - z * z) * (1 - abs(x) ** 3) if y > 0 else 0) + 0.03 * wave(x * 5, z * 3, seed) * (1 if y > 0 else 0), z * (1 + 0.02 * wave(x * 6, 1, seed)))
    b.blob(((x0 + x1) / 2, y0 + h / 2, (z0 + z1) / 2), (x1 - x0, h, z1 - z0), mat, 0.35, 0.18, 28, 8, d)


def pillow(b, x, y, z, sx, sz, h=0.12, mat="Linen", seed=2.0):
    def d(a, c, e): k = 1 - 0.13 * (1 - abs(a * e)) ** 1.0; return (a * (k if abs(a) > 0.5 else 1), c * (1 - 0.35 * max(0, 1 - ((a - 0.1) ** 2 + (e * 0.8) ** 2) * 2.4) * (c > 0)) + 0.05 * wave(a * 4, e * 4, seed), e * (k if abs(e) > 0.5 else 1))
    b.blob((x, y + h / 2, z), (sx, h, sz), mat, 0.75, 0.42, 18, 8, d)


def blanket(b, x0, x1, z0, z1, top, front, back, mat, seed, thick=0.012, nx=18, fold=0.0, sag=0.012, rim=0.045):
    """Over a mattress whose top is at `top`: falls `front` over the +Z edge, `back` over the -Z edge."""
    P = []; w = z1 - z0; path = []
    if back > 0: path += [(z0 - 0.018, top - back), (z0 - 0.02, top - back * 0.5)]
    path += [(z0 - 0.012, top - 0.035), (z0 + rim, top + 0.012)] + [(z0 + w * k / 6, top + 0.016) for k in range(1, 6)] + [(z1 - rim, top + 0.012), (z1 + 0.012, top - 0.035)]
    if front > 0: path += [(z1 + 0.022, top - front * 0.45), (z1 + 0.024, top - front * 0.8), (z1 + 0.022, top - front)]
    for j, (z, y) in enumerate(path):
        row = []; hang = max(0.0, (top - y) / max(front, back, 0.01)); q = (z - z0) / w; s = 1 if q > 0.5 else -1
        for i in range(nx):
            t = i / (nx - 1); x = x0 + (x1 - x0) * t; f = wave(t * 11, seed + s, seed); g = wave(t * 7, q * 5, seed + 3)
            yy = y - sag * (1 - (2 * min(max(q, 0), 1) - 1) ** 2) * (hang < 0.1) + 0.008 * g * (hang < 0.3) + hang * 0.03 * wave(t * 5, 1, seed + 9) * (1 if front > 0.08 else 0.3)
            row.append((x + 0.02 * hang * g + 0.012 * wave(q * 4, 2, seed) * (i in (0, nx - 1)), yy, z + s * hang * (0.012 + 0.018 * f)))
        P.append(row)
    b.sheet(P, mat, thick)
    if fold:                                                                            # the turned-back end near the pillow
        for k, (dx, h) in enumerate(((fold, 0.028),)):
            Q = [[(x1 - dx + (dx + 0.004) * c / 4 , top + 0.030 + 0.012 * math.sin(math.pi * c / 4) + 0.004 * wave(q * 6, c, seed), z0 + 0.0 + (w) * q) for q in [n / 9 for n in range(10)]] for c in range(5)]; b.sheet(Q, "Linen" if mat != "Linen" else mat, 0.014, back=False)


@model(101)
def Bed_Bunk(m):
    """Soldiers' bunk: two places, posts, side boards, a ladder at the foot (-X)."""
    b = m.part(); L, W, H = 2.02, 0.90, 1.78; hx, hz = L / 2, W / 2; low, up = 0.44, 1.30
    for sx in (-1, 1):
        for sz in (-1, 1): b.box((sx * (hx - 0.035) - 0.035, 0, sz * (hz - 0.035) - 0.035), (sx * (hx - 0.035) + 0.035, H + (0.03 if sx > 0 else 0), sz * (hz - 0.035) + 0.035), 1, "Oak", ch=0.008, segs=2, wob=0.001)
        for y in (low - 0.17, up - 0.17): b.box((sx * (hx - 0.03) - 0.02, y, -hz + 0.07), (sx * (hx - 0.03) + 0.02, y + 0.15, hz - 0.07), 2, "Oak")
    for y in (low - 0.17, up - 0.17):
        for s in (-1, 1): b.box((-hx + 0.07, y, s * (hz - 0.024) - 0.018), (hx - 0.07, y + 0.15, s * (hz - 0.024) + 0.018), 0, "Oak", segs=2, wob=0.0015)
        for k in range(7): x = -hx + 0.16 + (L - 0.32) * k / 6; b.box((x - 0.075, y + 0.03, -hz + 0.05), (x + 0.075, y + 0.05, hz - 0.05), 2, "Board", plain=True)
        mattress(b, -hx + 0.075, hx - 0.075, -hz + 0.05, hz - 0.05, y + 0.05, 0.13, seed=y)
    b.box((hx - 0.05, up + 0.02, -hz + 0.07), (hx - 0.025, up + 0.24, hz - 0.07), 2, "Oak"); b.box((-0.45, up + 0.16, hz - 0.045), (hx - 0.07, up + 0.24, hz - 0.018), 0, "Oak"); b.box((-0.47, up - 0.05, hz - 0.018), (-0.41, up + 0.25, hz + 0.006), 1, "Oak"); b.box((-hx + 0.07, up + 0.16, -hz + 0.018), (hx - 0.07, up + 0.24, -hz + 0.045), 0, "Oak")
    for k in range(4): y = 0.32 + 0.30 * k; b.rod((-hx + 0.045 - 0.055, y, -0.29), (-hx - 0.01, y, 0.29), 0.018, "Oak", sides=7)
    for s in (-1, 1): b.box((-hx - 0.028, 0.10, s * 0.27 - 0.025), (-hx + 0.006, up + 0.10, s * 0.27 + 0.025), 1, "Oak")
    pillow(b, hx - 0.24, low + 0.0, 0, 0.30, 0.56, 0.10, "Sack", 1.3); pillow(b, hx - 0.25, up + 0.0, 0.02, 0.30, 0.56, 0.10, "Sack", 4.1)
    blanket(b, -hx + 0.09, 0.42, -hz + 0.085, hz - 0.085, low + 0.016, 0.10, 0, "WoolGrey", 1.0); blanket(b, -hx + 0.09, 0.05, -hz + 0.085, hz - 0.085, up + 0.016, 0.09, 0, "WoolGrey", 5.0)
    m.note(lie_height=[low, up], bed_trigger={"centre": [0, 0.36, 0], "size": [2.02, 0.72, 0.92]}, sleep_anchor=[0.2, round(low - 0.94, 2), 0.0], use="barracks, guard house: the lower place is the usable bed; the upper is dressing (no clip climbs into it)"); m.col("Lower", (-hx, 0, -hz), (hx, low, hz)); m.col("Upper", (-hx, up - 0.17, -hz), (hx, up, hz)); m.col("Ladder", (-hx - 0.03, 0.10, -0.30), (-hx + 0.01, up + 0.10, 0.30))
    for n, x in (("Foot", -hx), ("Head", hx - 0.07)):
        for q, z in (("L", -hz), ("R", hz - 0.07)): m.col(f"Post_{n}_{q}", (x, 0, z), (x + 0.07, H, z + 0.07))


@model(103)
def Bed_Good(m): good_bed(m, "WoolMoss", 1.0)
@model(107)
def Bed_Good_Rust(m): good_bed(m, "WoolRust", 6.0)


def good_bed(m, wool, seed):
    """Tavern room / keeper: a panelled head, turned posts, a filled mattress, linen and a dyed blanket."""
    b = m.part(); L, W, lie = 2.08, 1.08, 0.52; hx, hz = L / 2, W / 2
    for sx, h in ((-1, 0.72), (1, 1.12)):
        for sz in (-1, 1):
            p = (sx * (hx - 0.04), 0, sz * (hz - 0.04)); b.box((p[0] - 0.036, 0, p[2] - 0.036), (p[0] + 0.036, h - 0.10, p[2] + 0.036), 1, "Oak", ch=0.008); b.lathe([(0, 0), (0.034, 0), (0.024, 0.018), (0.036, 0.045), (0.034, 0.066), (0.016, 0.088), (0.02, 0.10), (0, 0.112)], "Oak", at=(p[0], h - 0.10, p[2]), sides=10)
        z0, z1 = -hz + 0.077, hz - 0.077; x = sx * (hx - 0.04)
        b.box((x - 0.02, h - 0.17, z0), (x + 0.02, h - 0.10, z1), 2, "Oak", ch=0.006); b.box((x - 0.02, 0.26, z0), (x + 0.02, 0.36, z1), 2, "Oak"); b.boards((x - 0.009, 0.355, z0), (x + 0.009, h - 0.165, z1), 1, 2, "Oak", sizes=(0.16, 0.19))
    for s in (-1, 1): b.box((-hx + 0.077, 0.25, s * (hz - 0.035) - 0.02), (hx - 0.077, 0.42, s * (hz - 0.035) + 0.02), 0, "Oak", ch=0.006, segs=2, wob=0.001)
    b.boards((-hx + 0.08, 0.33, -hz + 0.055), (hx - 0.08, 0.35, hz - 0.055), 2, 0, "Board", plain=True, sizes=(0.19, 0.2)); mattress(b, -hx + 0.07, hx - 0.07, -hz + 0.045, hz - 0.045, 0.35, lie - 0.35 + 0.015, "Linen", 0.10, seed)
    pillow(b, hx - 0.27, lie, 0.0, 0.36, 0.74, 0.15, "Linen", seed); blanket(b, -hx + 0.09, 0.44, -hz, hz, lie + 0.018, 0.27, 0.24, wool, seed, fold=0.22)
    m.note(lie_height=[lie], bed_trigger={"centre": [0, 0.35, 0], "size": [2.1, 0.7, 1.1]}, sleep_anchor=[0.2, round(lie - 0.94, 2), 0.0], use="tavern guest rooms, keeper's room, staff house, Edric"); m.col("Bed", (-hx, 0, -hz), (hx, lie, hz)); m.col("Head", (hx - 0.08, lie, -hz), (hx, 1.02, hz)); m.col("Foot", (-hx, lie, -hz), (-hx + 0.08, 0.65, hz))


@model(109)
def Bed_SickCot(m):
    """A low plank cot: straw-filled sack, a clean linen sheet, the blanket folded at the foot."""
    b = m.part(); L, W, lie = 1.96, 0.78, 0.42; hx, hz = L / 2, W / 2
    for sx in (-1, 1):
        for sz in (-1, 1): b.box((sx * (hx - 0.05) - 0.03, 0, sz * (hz - 0.035) - 0.03), (sx * (hx - 0.05) + 0.03, 0.40 if sx < 0 else 0.62, sz * (hz - 0.035) + 0.03), 1, "Board", ch=0.007)
        b.box((sx * (hx - 0.05) - 0.014, 0.17, -hz + 0.066), (sx * (hx - 0.05) + 0.014, 0.31, hz - 0.066), 2, "Board")
    b.box((hx - 0.064, 0.44, -hz + 0.066), (hx - 0.036, 0.59, hz - 0.066), 2, "Board")
    for s in (-1, 1): b.box((-hx + 0.0, 0.20, s * (hz - 0.012) - 0.013), (hx, 0.32, s * (hz - 0.012) + 0.013), 0, "Board", segs=3, wob=0.002)
    b.boards((-hx + 0.02, 0.235, -hz + 0.026), (hx - 0.02, 0.253, hz - 0.026), 2, 0, "Board", plain=True, sizes=(0.19, 0.2)); mattress(b, -hx + 0.03, hx - 0.09, -hz + 0.03, hz - 0.03, 0.253, lie - 0.253, "Sack", 0.12, 3.0)
    blanket(b, -hx + 0.05, 0.50, -hz + 0.03, hz - 0.03, lie + 0.012, 0.095, 0.095, "Linen", 2.0, thick=0.006); pillow(b, hx - 0.25, lie - 0.005, 0, 0.30, 0.54, 0.11, "Linen", 5.0)
    g = []                                                                              # one blanket folded in three: a roll of cloth seen from its folded edge
    for k, (x0, x1, y) in enumerate(((0, 0.33, 0.020), (0.33, 0.004, 0.044), (0.006, 0.325, 0.068))):
        for i in range(5): t = i / 4; e = math.sin(math.pi * t) ** 0.4; g.append([(-hx + 0.11 + x0 + (x1 - x0) * t, lie + y - 0.006 * (1 - e) + 0.004 * wave(z * 9, k + t * 3, 1.0) + 0.004, z + 0.01 * k) for z in (-0.30, -0.18, -0.06, 0.06, 0.18, 0.30)])
    b.sheet(g, "WoolGrey", 0.016, back=True)
    m.note(lie_height=[lie], bed_trigger={"centre": [0, 0.32, 0], "size": [1.98, 0.64, 0.82]}, sleep_anchor=[0.13, round(lie - 0.94, 2), 0.0], use="sick ward, treatment room"); m.col("Cot", (-hx, 0, -hz), (hx, lie, hz))


# ======================================================================================= room things
@model(127)
def WashStand(m):
    b = m.part(); hx, hz, h = 0.40, 0.22, 0.78
    for sx in (-1, 1):
        for sz in (-1, 1): b.box((sx * (hx - 0.045) - 0.022, 0, sz * (hz - 0.04) - 0.022), (sx * (hx - 0.045) + 0.022, h - 0.03, sz * (hz - 0.04) + 0.022), 1, "Oak", ch=0.005)
        b.box((sx * (hx - 0.045) - 0.012, h - 0.12, -hz + 0.062), (sx * (hx - 0.045) + 0.012, h - 0.03, hz - 0.062), 2, "Oak")
    for s in (-1, 1): b.box((-hx + 0.067, h - 0.12, s * (hz - 0.04) - 0.012), (hx - 0.067, h - 0.03, s * (hz - 0.04) + 0.012), 0, "Oak")
    b.boards((-hx, h - 0.03, -hz), (hx, h, hz), 0, 2, "Top", sizes=(0.2, 0.23), ch=0.006, segs=2, wob=0.001); b.boards((-hx + 0.03, 0.20, -hz + 0.025), (hx - 0.03, 0.222, hz - 0.025), 0, 2, "Board", sizes=(0.17, 0.2)); b.box((-hx, h, -hz), (hx, h + 0.11, -hz + 0.02), 0, "Oak", ch=0.006)
    b.lathe([(0, 0), (0.09, 0), (0.10, 0.012), (0.165, 0.075), (0.185, 0.082), (0.185, 0.090), (0.158, 0.086), (0.088, 0.022), (0, 0.018)], "Clay", at=(-0.10, h, 0.01), sides=20); b.lathe([(0.143, 0.066), (0, 0.066)], "Water", at=(-0.10, h, 0.01), sides=16, closed=False); jug(b, (0.25, h, -0.02), 1.0)
    b.rod((hx - 0.005, h - 0.09, -0.16), (hx + 0.045, h - 0.09, -0.16), 0.007, "Oak", sides=6); b.rod((hx - 0.005, h - 0.09, 0.14), (hx + 0.045, h - 0.09, 0.14), 0.007, "Oak", sides=6); b.rod((hx + 0.035, h - 0.09, -0.18), (hx + 0.035, h - 0.09, 0.16), 0.008, "Oak", sides=6)
    g = [[(hx + 0.035 + s * 0.011 + 0.006 * wave(k, j, 2), y, -0.12 + 0.23 * k / 6 + 0.004 * wave(j * 2, k, 1)) for k in range(7)] for j, (s, y) in enumerate(((1, h - 0.44), (1, h - 0.30), (1, h - 0.16), (1, h - 0.088), (0, h - 0.079), (-1, h - 0.088), (-1, h - 0.18), (-1, h - 0.33)))]; b.sheet(g, "Linen", 0.004, toward=X)
    b.lathe([(0, 0), (0.10, 0), (0.135, 0.17), (0.127, 0.17), (0.093, 0.012), (0, 0.012)], "Board", at=(-0.14, 0.222, 0), sides=14); [b.lathe([(r0, y), (r0 + 0.006, y), (r1 + 0.006, y + 0.018), (r1, y + 0.018), (r0, y)], "Iron", at=(-0.14, 0.222, 0), sides=14) for r0, r1, y in ((0.105, 0.108, 0.03), (0.127, 0.130, 0.13))]
    m.col("Stand", (-0.4, 0, -0.22), (0.4, 0.78, 0.22)); m.note(use="tavern rooms, treatment room, staff house; back to a wall")


@model(131)
def PegRail(m):
    """On a wall: origin on the wall's face at the rail's middle (hang it 1.65 m up); +Z into the room."""
    b = m.part(); b.box((-0.6, -0.045, 0), (0.6, 0.045, 0.024), 0, "Oak", ch=0.006, segs=3, wob=0.0015)
    for k in range(5): x = -0.48 + 0.24 * k; b.rod((x, 0.0, 0.015), (x + b.rng.uniform(-.004, .004), 0.035, 0.125), 0.011, "Oak", r2=0.013, sides=7)
    for x in (-0.55, 0.55): b.rivet((x, 0, 0.024), Z, 0.007, 0.004)
    m.note(use="any wall; wall piece, no collider", wall=True)


@model(137)
def Cloak_Hung(m):
    """Hangs from a peg: origin on the wall's face at the peg's height (the peg stands 0.12 m out)."""
    b = m.part(); g = []; C = 25
    for j in range(12):
        t = j / 11; y = 0.035 - 1.15 * t; w = 0.035 + 0.215 * min(1, t * 1.7) ** 0.75 + 0.05 * t; row = []
        for i in range(C): a = i / (C - 1) * 2 - 1; f = 0.5 + 0.5 * math.cos(a * 13 + 0.7 * math.sin(t * 3)); row.append((a * w * (1 - 0.05 * math.sin(t * 5)), y - 0.07 * abs(a) * (1 - t) * min(1, t * 4) - 0.012 * wave(a * 4, 1, 2.0) * t, 0.022 + (0.085 - 0.045 * t) * (1 - a * a) ** 0.6 + f * 0.034 * min(1, 0.25 + t)))
        g.append(row)
    b.sheet(g, "WoolBlue", 0.010, toward=Z); hood = []
    for j in range(7): q = j / 6; w = 0.045 + 0.085 * math.sin(math.pi * min(1, q * 0.9 + 0.05)) ** 0.8 * (1 - 0.5 * q * q); hood.append([((i / 10 * 2 - 1) * w, 0.03 - 0.30 * q - 0.02 * (1 - (i / 10 * 2 - 1) ** 2) * q, 0.118 + 0.045 * math.sin(math.pi * q) * (1 - (i / 10 * 2 - 1) ** 2) + 0.007 * math.cos(i * 1.9) * q - 0.05 * abs(i / 10 * 2 - 1) ** 2.5 - 0.012 * q) for i in range(11)])
    b.sheet(hood, "WoolBlue", 0.010, toward=Z); b.tube([(-0.012, 0.03, 0.10), (-0.008, 0.055, 0.112), (0.008, 0.055, 0.112), (0.012, 0.03, 0.10)], 0.004, "WoolBlue", sides=5)
    m.note(use="put it at a PegRail peg: rail origin + (-0.48 / -0.24 / 0 / 0.24 / 0.48, 0.0, 0); retint the wool slot", wall=True)


@model(139)
def Screen_Sick(m):
    """Three laced linen panels: privacy for one cot. Folded in a zigzag; a visible, solid thing."""
    b = m.part(); w, h, r = 0.62, 1.70, 0.018; pts = [(-0.90, 0.09), (-0.30, -0.09), (0.30, 0.09), (0.90, -0.09)]
    for k in range(3):
        (ax, az), (cx, cz) = pts[k], pts[k + 1]; d = norm((cx - ax, 0, cz - az)); n = cross(d, UP); A = add((ax, 0, az), d, 0.024); C = add((cx, 0, cz), d, -0.024)
        for p in (A, C): b.rod(p, add(p, UP, h), r, "Board", sides=7)
        for y in (0.16, h - 0.07): b.rod(add(A, UP, y), add(C, UP, y), r * 0.8, "Board", sides=7)
        g = [[add(add(add(A, d, 0.035 + (length(sub(C, A)) - 0.07) * i / 8), UP, 0.20 + (h - 0.32) * j / 9 - 0.012 * math.sin(math.pi * i / 8) * (1 if j in (0, 9) else 0)), n, 0.028 * math.sin(math.pi * j / 9) * math.sin(math.pi * i / 8) + 0.006 * wave(i * 0.9, j * 0.7, k + 1.0)) for i in range(9)] for j in range(10)]; b.sheet(g, "Linen", 0.004, toward=n)
        for y in (0.28, 0.65, 1.05, 1.45):
            for p, s in ((A, 1), (C, -1)): b.tube([add(add(p, UP, y), n, 0.020), add(add(p, d, s * 0.045), UP, y + 0.014), add(add(p, UP, y + 0.03), n, -0.020)], 0.003, "Rope", sides=4)
    for x, z in pts[1:3]:
        for y in (0.45, 1.25): b.lathe([(0.030, 0), (0.040, 0.004), (0.040, 0.022), (0.030, 0.026), (0.030, 0)], "Leather", at=(x, y, z), sides=10)
    m.col("Panels", (-0.92, 0, -0.11), (0.92, 1.70, 0.11)); m.note(use="beside one cot of the ward; keep 0.9 m of passage")


# ======================================================================================= on the table (sizes and origins of seated_eating_clips.py)
@model(151)
def Meal_Bowl(m):
    b = m.part(); b.lathe([(0, 0), (.035, 0), (.040, .006), (.062, .030), (.074, .062), (.070, .062), (.058, .032), (.036, .012), (0, .010)], "Top", sides=24, plan=True); s = m.part("Stew"); s.lathe([(.063, .043), (.03, .0445), (0, .0445)], "Stew", sides=20, closed=False); m.note(use="held by the seated eating clip; origin = base centre; hide `Stew` for an empty bowl")


@model(153)
def Meal_Spoon(m):
    b = m.part(); st = [(-.150, .0045, .004, 0), (-.13, .0065, .004, 0), (-.06, .0045, .0035, 0), (-.03, .0045, .0035, -.002), (-.022, .010, .003, -.004), (-.010, .018, .003, -.006), (.006, .020, .003, -.007), (.018, .014, .003, -.004), (.026, .004, .002, 0)]; n = 10; V, F, U = [], [], []
    # clip frame: +Y toward the tip, +Z the open side -> model frame: tip along +Z, open side up (+Y)
    for y, w, h, z in st:
        for k in range(n): a = 2 * math.pi * k / n; x = w * math.cos(a); V.append((x, h * math.sin(a) - ((-z) * (1 - (x / w) ** 2) if w > .008 else 0), y))
    for i in range(len(st) - 1):
        for k in range(n): F.append([i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k])
    F += [list(range(n))[::-1], list(range((len(st) - 1) * n, len(st) * n))]; U = [[(V[i][2] / 2 + 0.3, 0.45 + V[i][0] / 2) for i in f] for f in F]; b._emit(V, F, U, "Oak"); m.note(use="origin = centre of the spoon's bowl; tip along +Z, open side +Y (the clip's own prop frame is +Y tip, +Z open side)")


@model(157)
def Meal_BreadChunk(m):
    """A torn heel of a loaf: crust round it, crumb at the bitten end (+Z)."""
    b = m.part(); n, k = 16, 10; V, F, U, M = [], [], [], []; r = m.rng
    for i in range(k):
        t = -1 + 2 * i / (k - 1); q = max(0, 1 - abs(t) ** 3.2) ** .5 if abs(t) < 1 else 0
        if t > 0.55: q = max(q, 0.80 - 0.25 * (t - 0.55))                               # torn, not rounded
        for j in range(n): a = 2 * math.pi * j / n; e = 1 + .05 * wave(i * 0.8, j * 0.8, 3.0) + (r.uniform(-0.08, 0.04) if t > 0.7 else 0); s = lambda v: math.copysign(abs(v) ** .8, v); V.append((.0375 * q * e * s(math.cos(a)), .0225 * q * e * (s(math.sin(a)) * (1 if math.sin(a) > 0 else 0.9)), .0575 * min(t, 0.93 + (r.uniform(-0.05, 0.07) if t > 0.7 else 0))))
    tip = len(V); V.append((0.002, 0.0, .049))
    for i in range(k - 1):
        for j in range(n): f = [i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j]; F.append(f if i else [f[0], f[2], f[3]]); M.append(i >= k - 2)
    for j in range(n): F.append([(k - 1) * n + j, (k - 1) * n + (j + 1) % n, tip]); M.append(True)
    for f, c in zip(F, M):
        U.append([(0.75 + V[i][0] * 4, 0.5 + V[i][1] * 4) if c else (0.05 + 0.35 * ((i % n) / n if not (i % n == 0 and any(v % n == n - 1 for v in f)) else 1.0), 0.1 + V[i][2] * 4) for i in f])
    b._emit(V, F, U, "BreadCrust"); m.note(use="origin = centre; bitten end +Z (+Y in the clip's prop frame); 75 x 45 x 115 mm")


@model(163)
def Meal_Mug(m):
    b = m.part(); b.lathe([(0, 0), (.035, 0), (.037, .01), (.0365, .055), (.036, .100), (.032, .100), (.032, .012), (0, .012)], "Clay", sides=22); b.tube(curve([(0.034, .080, 0), (.052, .084, 0), (.062, .068, 0), (.060, .045, 0), (.048, .028, 0), (0.035, .026, 0)], 2), .0055, "Clay", sides=6); m.part("Beer").lathe([(.0325, .082), (0, .083)], "Beer", sides=16, closed=False)
    m.note(use="origin = base centre; handle at +X; hide `Beer` for an empty mug; the clip holds the body, turn the handle away from the hand")


@model(167)
def Meal_Plate(m): m.part().lathe([(0, 0), (.07, 0), (.082, .006), (.112, .014), (.113, .019), (.082, .013), (.068, .007), (0, .006)], "Top", sides=24, plan=True); m.note(use="origin = base centre; wooden trencher")


def jug(b, at, k=1.0):
    P = lambda *p: [(r * k, h * k) for r, h in p]; n0 = len(b.v); b.lathe(P((0, 0), (.055, 0), (.062, .012), (.088, .07), (.090, .11), (.070, .17), (.046, .205), (.044, .225), (.054, .245), (.049, .245), (.040, .225), (.040, .20), (0, .19)), "Clay", at=at, sides=20); b.tube(curve([add(at, (0.046 * k, .228 * k, 0)), add(at, (.085 * k, .235 * k, 0)), add(at, (.112 * k, .20 * k, 0)), add(at, (.112 * k, .15 * k, 0)), add(at, (.086 * k, .115 * k, 0))], 2), .0085 * k, "Clay", sides=6)
    for i in range(n0, len(b.v)):                                                       # the lip, pulled out by a thumb
        x, y, z = sub(b.v[i], at)
        if y > 0.222 * k and x < -0.2 * abs(z) and x < 0: q = max(0, 1 - (abs(z) / (0.030 * k)) ** 2); b.v[i] = add(b.v[i], (-0.020 * k * q, 0.004 * k * q, 0))


@model(173)
def Meal_Jug(m): jug(m.part(), (0, 0, 0)); m.note(use="origin = base centre; 0.25 m, spout -X, handle +X")


@model(179)
def Candle_Dish(m):
    b = m.part(); b.lathe([(0, 0), (.042, 0), (.060, .012), (.064, .018), (.060, .019), (.042, .006), (0, .005)], "Clay", sides=18); b.tube(arc((0.068, .012, 0), .016, 0, 2 * math.pi, 8, X, Z), .0045, "Clay", sides=5, cap=False)
    b.lathe([(0, .005), (.030, .005), (.024, .010), (.0135, .018), (.0125, .056), (.0135, .060), (.010, .058), (0, .055)], "Wax", sides=12, wob=0.04); b.tube([(0, .053, 0), (.001, .064, 0), (.003, .070, 0)], .0014, "Wick", sides=4)
    for a, l in ((0.6, 0.03), (2.4, 0.022), (4.4, 0.036)): b.blob((0.0135 * math.cos(a), .055 - l / 2, 0.0135 * math.sin(a)), (.007, l, .007), "Wax", 1, 1, 6, 5)
    m.note(use="origin = base centre; flame / light at (0.003, 0.078, 0)")


# ======================================================================================= output
def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; get = lambda k, d: a[a.index(k) + 1] if k in a else d
    out = get("--out", os.path.join(os.path.dirname(_H), "models")); only = get("--only", ""); only = only.split(",") if only else None; os.makedirs(out, exist_ok=True)
    path = os.path.join(out, "InteriorKit.json"); facts = json.load(open(path)) if os.path.exists(path) and only else {}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name, (fn, seed) in MODELS.items():
        if only and name not in only: continue
        m = Model(name, seed); fn(m)
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        mats = {s: bpy.data.materials.get(s) or bpy.data.materials.new(s) for p in m.parts.values() for s in p.m}; obs, parts, lo, hi = [], {}, [9] * 3, [-9] * 3
        for pn, p in m.parts.items():
            ob, slots = p.to_object(name if pn == "Body" else f"{name}_{pn}", mats); obs.append(ob)
            for v in p.v: lo = [min(lo[i], v[i]) for i in range(3)]; hi = [max(hi[i], v[i]) for i in range(3)]
            parts[ob.name] = {"triangles": p.triangles(), "pivot": [round(c, 3) for c in p.pivot], "slots": slots}
        bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
        bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_tspace=False)
        facts[name] = {"triangles": sum(p["triangles"] for p in parts.values()), "min": [round(c, 3) for c in lo], "max": [round(c, 3) for c in hi], "objects": parts, **{k: v for k, v in m.info.items() if v}}; print(f"{name:22s} {facts[name]['triangles']:5d} tris  {[round(hi[i] - lo[i], 2) for i in range(3)]}", flush=True)
    json.dump(facts, open(path, "w"), indent=1)


if __name__ == "__main__": main()
