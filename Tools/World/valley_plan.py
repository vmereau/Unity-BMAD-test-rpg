"""Area 1: the reshaped valley, checked on a copy of the terrain. Writes nothing in Unity.

    python Tools/World/valley_plan.py --before Temp/valley-before.raw            build the shape, run every check
    ... OUTDIR                                   the same, and draw valley-plan.png and valley-views.png there
    ... --only open|views|walk|draw [OUTDIR]     one part, to run them side by side
    ... --after Temp/valley-after.raw            the checks read what Unity made; also how far it is from this script's

Shapes: docs/World/Areas/area-001/valley.json. Area1ValleyRules.cs holds the same formulas: change both together.
Both raw files come from Tools/World/Dry Run Area 1 Valley in Unity: the terrain asset already has the shapes. They hold the
hand sculpt, which Unity adds last: on a spot sculpted outside the kept ground --before alone is off, --after is right.
Checks: open views and flat ground; every sightline and vista; what sees the Halt; where a player can walk; pits.
"""
import json
import os
import sys

import numpy as np

import area_views as a
import halt_plan as hp

DRAFT = a.ROOT + "/docs/World/Areas/area-001/valley.json"
V = json.load(open(DRAFT, encoding="utf-8"))
a.load()
H0 = a._H.astype(float).copy()
T0 = a._TREES.copy()
sp = a._spatial()
N = H0.shape[0]
C = 1000 / (N - 1)
c = np.linspace(-500, 500, N)
X, Z = np.meshgrid(c, c)
R = np.hypot(X, Z)
F = {f["id"]: f for f in json.load(open(a.LAYOUT, encoding="utf-8"))["features"]}


def gf(A, s):
    """Gaussian blur, for the checks only: the shapes don't use it."""
    p = int(4 * s) + 2
    B = np.pad(np.asarray(A, float), p, mode="edge")
    fz, fx = np.fft.fftfreq(B.shape[0])[:, None], np.fft.rfftfreq(B.shape[1])[None]
    return np.fft.irfft2(np.fft.rfft2(B) * np.exp(-2 * (np.pi * s) ** 2 * (fz ** 2 + fx ** 2)), B.shape)[p:-p, p:-p]


def mc(H, ij):
    """Bilinear sample at row, column."""
    i, j = ij
    i0, j0 = np.minimum(i.astype(int), H.shape[0] - 2), np.minimum(j.astype(int), H.shape[1] - 2)
    u, v = i - i0, j - j0
    return (H[i0, j0] * (1 - v) + H[i0, j0 + 1] * v) * (1 - u) + (H[i0 + 1, j0] * (1 - v) + H[i0 + 1, j0 + 1] * v) * u


def sample(H, x, z):
    return mc(H, [np.clip((np.asarray(z, float) + 500) / C, 0, N - 1), np.clip((np.asarray(x, float) + 500) / C, 0, N - 1)])


def reach(ok, s):
    f = np.zeros(ok.shape, bool)
    f[s] = ok[s]
    n = 0
    while f.sum() != n:
        n = f.sum()
        for ax in (0, 1):
            for r in (1, -1):
                B, K = np.moveaxis(f, ax, 0)[::r], np.moveaxis(ok, ax, 0)[::r]
                for q in range(1, B.shape[0]):
                    B[q] |= B[q - 1] & K[q]
    return f


# ---- the shapes: Area1ValleyRules.cs says the same, line for line --------------------------------------------------------

def ss(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def noise(spacing, seed):
    """Gradient noise, about -2.5 to 2.5 with a spread of 1; the hash is written out so that C# gives the same ground."""
    cell, turn = spacing * 2.9, seed * 1.1
    x, z = (X * np.cos(turn) - Z * np.sin(turn)) / cell, (X * np.sin(turn) + Z * np.cos(turn)) / cell
    x0, z0 = np.floor(x), np.floor(z)
    u, v = x - x0, z - z0

    def corner(dx, dz):
        with np.errstate(over="ignore"):
            h = ((x0 + dx).astype(np.int64) * 374761393 + (z0 + dz).astype(np.int64) * 668265263 + seed * 1442695041).astype(np.uint64) & 0xFFFFFFFF
            h = ((h ^ (h >> np.uint64(13))) * np.uint64(1274126177)) & np.uint64(0xFFFFFFFF)
            h = h ^ (h >> np.uint64(16))
        t = h.astype(float) * (2 * np.pi / 4294967296.0)
        return np.cos(t) * (u - dx) + np.sin(t) * (v - dz)

    fu, fv = u * u * u * (u * (u * 6 - 15) + 10), v * v * v * (v * (v * 6 - 15) + 10)
    low = corner(0, 0) * (1 - fu) + corner(1, 0) * fu
    high = corner(0, 1) * (1 - fu) + corner(1, 1) * fu
    return (low * (1 - fv) + high * fv) * 4.0


def dline(P):
    P = np.array(P, float)
    d, al = np.full(X.shape, 1e9), np.zeros(X.shape)
    L = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]
    for i, (p, q) in enumerate(zip(P, P[1:])):
        v = q - p
        t = np.clip(((X - p[0]) * v[0] + (Z - p[1]) * v[1]) / (v @ v), 0, 1)
        e = np.hypot(X - p[0] - t * v[0], Z - p[1] - t * v[1])
        m = e < d
        d[m] = e[m]
        al[m] = ((L[i] + t * (L[i + 1] - L[i])) / L[-1])[m]
    return d, al


def rect(x, z, w, d):
    return np.hypot(np.maximum(abs(X - x) - w / 2, 0), np.maximum(abs(Z - z) - d / 2, 0))


def line(k):
    return dline(F[k]["points"])[0]


def poly(p):
    """Distance to a closed outline, negative inside."""
    m, q = np.zeros(X.shape, bool), p[-1]
    for r in p:
        if r[1] != q[1]:
            m ^= ((r[1] > Z) != (q[1] > Z)) & (X < (q[0] - r[0]) * (Z - r[1]) / (q[1] - r[1]) + r[0])
        q = r
    return np.where(m, -1, 1) * dline(p + [p[0]])[0]


K = V["keep"]
SEEDS = V["outline"]["seeds"]
for k in list(V["paths"]["half"]) + V["plateaus"]["trails"] + K["easy_lines"] + list(K["lines"]):
    if any(p == q for p, q in zip(F[k]["points"], F[k]["points"][1:])):
        sys.exit(f"{k} has the same point twice in a row: Unity leaves it out")
built = np.full(X.shape, 1e9)
for r in K["rects"]:
    built = np.minimum(built, rect(*r))
for k, w in K["lines"].items():
    built = np.minimum(built, line(k) - w)
for k, w in K["points"].items():
    built = np.minimum(built, np.hypot(X - F[k]["x"], Z - F[k]["z"]) - w)
pads = np.minimum(*[rect(F[k]["x"], F[k]["z"], F[k]["w"], F[k]["d"]) for k in K["pads"]])
front = np.minimum(rect(*[F[K["pads"][0]][q] for q in "xzwd"]), line(K["pads_road"]) - 4)
goat = line(K["track"])
wat = np.minimum(line("river") - 9, np.hypot(X - F["lake"]["x"], Z - F["lake"]["z"]) - 45)
easy = np.minimum(rect(*K["easy_rect"]), np.minimum.reduce([line(k) for k in K["easy_lines"]]) - 3)
glade = np.hypot(X - F[K["easy_point"]]["x"], Z - F[K["easy_point"]]["z"]) - 14
loop = line(K["trodden"][1])
trod = np.minimum(line(K["trodden"][0]), loop)
base = np.minimum(built, np.minimum(front, pads + 6))
near = ss(base / 26) * ss((wat - 12) / 38) * ss((goat - 3) / 16)
land = near * ss(easy / 14) * ss(glade / 30) * (.3 + .7 * ss((trod - 4) / 26))
wide = ss(base / 75) * ss((wat - 25) / 110) * ss(easy / 70) * ss(glade / 60) * ss(goat / 60)


def outline(H):
    """The wall's line: the ground is read from further out (the wall comes in) or further in (it goes out)."""
    b, P = np.degrees(np.arctan2(Z, X)) % 360, V["outline"]["pull"]
    D = np.zeros(X.shape)
    for p, q in zip(P, P[1:]):
        m = (b >= p[0]) & (b <= q[0])
        D[m] = (p[1] + (q[1] - p[1]) * ss((b - p[0]) / (q[0] - p[0])))[m]
    (w1, h1), (w2, h2) = V["outline"]["wobble"]
    D = D + h1 * noise(w1, SEEDS[0]) + h2 * noise(w2, SEEDS[1])
    square = (np.abs(X) ** 6 + np.abs(Z) ** 6) ** (1 / 6)
    D *= ss(np.minimum(base, goat) / 45) * ss((wat - 5) / 45) * ss(easy / 30) * ss((square - 205) / 130) * (.15 + .85 * ss((loop - 4) / 45)) * ss((np.minimum(pads, goat) - 6) / 30)
    k = 1 + D / np.maximum(R, 1)
    return sample(H, X * k, Z * k)


def ridges(H):
    E = H.copy()
    for n, r in enumerate(V["ridges"]):
        d, al = dline(r["line"])
        h0, h1 = r["heights"]
        top = (h0 + (h1 - h0) * al ** .75) * (1 + .105 * noise(18, 40 + n) + .05 * noise(7, 60 + n))
        up = top * (1 - ss((d * (1 + .12 * noise(20, 80 + n)) - r["crest"]) / (r["reach"] - r["crest"])))
        E = np.where(up > 0, np.maximum(E, 6 + up * .92), E)
    return H + (E - H) * land


def climb(H):
    v = V["floor"]
    return H + ss((wat - v["start"]) / v["run"]) * (v["rise"] + .8 * noise(60, 21)) * wide * (1 - ss((H - 14) / 20))


flat = np.zeros(X.shape)  # how much of a spot is a plateau's level top


def plateaus(H):
    """Level shelves, low to high, each over a step of rock: they cut into higher ground and stand out of lower ground."""
    global flat
    v = V["plateaus"]
    E = H.copy()
    flat = np.zeros(X.shape)
    for n, p in enumerate(v["steps"]):
        o = poly(p["line"]) + 2.6 * noise(15, 90 + n) + 1.3 * noise(6, 110 + n)
        top = p["height"] + .7 * noise(24, 130 + n)
        inside = 1 - ss((o + 6) / 6)
        E = np.where(E > top, E + (top - E) * inside, np.maximum(E, top - np.maximum(o, 0) * v["scarp"]))
        flat = np.maximum(flat * (1 - inside), inside)
    m = ss(base / 14) * ss((wat - 12) / 30) * ss((goat - 6) / 9)
    flat = flat * m
    return H + (E - H) * m


def quarry(H):
    """The mass behind the quarry and Ruins 2: it climbs in benches from their rim to the wall; the goat track is a ravine in it."""
    q = V["quarry_shoulder"]
    o = poly(q["outline"]) + 4.5 * noise(14, 61) + 2.5 * noise(6, 62)
    rise = q["rim"] + np.maximum(pads - 24, 0) + (6 * noise(22, 63) + 10 * noise(46, 65)) * ss((pads - 24) / 22)
    st = float(q["bench"])
    f = rise / st - np.floor(rise / st)
    cut = .85 * ss((noise(36, 66) + .4) / 1.2)  # the benches come and go, or they read as a contour map
    rise = np.where(rise < 100, (rise - f * st + st * ss((f - .6) / .28)) * cut + rise * (1 - cut), rise)
    outer = 8 + np.maximum(-o, 0) * 1.75 + np.maximum(-o - 14, 0) * q["face"]  # steeper above the shelves: no ledge to jump up
    M = np.minimum(np.minimum(rise, outer), 118 + .45 * np.maximum(pads - 85, 0) + 6 * noise(24, 64))
    M = np.minimum(M, track_height() + np.where(goat < 5, 0, (goat - 5) * q["ravine"] / 35))
    return np.where(o < 0, H + np.maximum(M - H, 0) * ss((pads - 21) / 7) * ss((goat - 4.5) / 9) * ss((built - 4) / 14), H)


def track_height():
    P, h = np.array(F[K["track"]]["points"], float), F[K["track"]]["heights"]
    best, out = np.full(X.shape, 1e9), np.zeros(X.shape)
    for p, q, g, e in zip(P, P[1:], h, h[1:]):
        v = q - p
        t = np.clip(((X - p[0]) * v[0] + (Z - p[1]) * v[1]) / (v @ v), 0, 1)
        d = np.hypot(X - p[0] - t * v[0], Z - p[1] - t * v[1])
        m = d < best
        out[m], best[m] = (g + (e - g) * t)[m], d[m]
    return out


def folds(H):
    v = V["folds"]
    f = v["height"] * np.clip(1 - np.abs(.75 * noise(v["spacing"], 31)) * 1.25, -1.1, 1) + 1.1 * noise(8, 32) - .9
    return H + f * land * ss((easy - 6) / 20) * (1 - ss((H - 30) / 25)) * (1 - .75 * flat)


STEP = 3.


def grade(H, k, half, shoulder=9.):
    """A walked line keeps a smooth profile, no steeper than asked, over the new ground."""
    Q, q = np.array(F[k]["points"], float), []
    for p, r in zip(Q, Q[1:]):
        n = max(int(np.hypot(*(r - p)) / STEP), 1)
        q += [p + (r - p) * i / n for i in range(n)]
    q = np.array(q + [Q[-1]])
    o = np.array([-4., -2., 0., 2., 4.])
    h = np.mean([sample(H, q[:, 0] + dx, q[:, 1] + dz) for dx in o for dz in o], 0)
    n, s = len(q), np.zeros(len(q))
    for i in range(n):
        t = np.arange(i - 12, i + 13)
        w = np.exp(-.5 * ((t - i) / 6.) ** 2)
        s[i] = (w * h[np.clip(t, 0, n - 1)]).sum() / w.sum()
    fixed = sample(base, q[:, 0], q[:, 1]) <= 4  # the lock below blends over this edge: start from the ground of today
    s[fixed] = sample(H0, q[:, 0], q[:, 1])[fixed]
    most = np.tan(np.radians(V["paths"]["steepest"])) * STEP
    for _ in range(200):  # the slope is shared out from the ground that can't move
        moved = 0.
        for i in range(n - 1):
            over = abs(s[i + 1] - s[i]) - most
            if over > 1e-3 and not (fixed[i] and fixed[i + 1]):
                over *= np.sign(s[i + 1] - s[i])
                a_, b_ = (0., 1.) if fixed[i] else (1., 0.) if fixed[i + 1] else (.5, .5)
                s[i] += over * a_
                s[i + 1] -= over * b_
                moved = max(moved, abs(over))
        if moved < .01:
            break
    d, to = np.full(X.shape, 1e9), np.zeros(X.shape)
    b = int((half + shoulder + STEP) / C) + 2
    for k_ in range(n - 1):  # the height runs along each piece: taken from the nearest point it would make stairs
        (x, z), (vx, vz) = q[k_], q[k_ + 1] - q[k_]
        i, j = a._idx(z), a._idx(x)
        w = (slice(max(i - b, 0), i + b + 1), slice(max(j - b, 0), j + b + 1))
        t = np.clip(((X[w] - x) * vx + (Z[w] - z) * vz) / (vx * vx + vz * vz), 0, 1)
        e = np.hypot(X[w] - x - t * vx, Z[w] - z - t * vz)
        m = e < d[w]
        d[w][m], to[w][m] = e[m], (s[k_] + (s[k_ + 1] - s[k_]) * t)[m]
    w = (1 - ss((d - half) / shoulder)) * ss(base / 6) * ss((wat - 12) / 38)
    return H * (1 - w) + to * w


def build():
    H = folds(quarry(plateaus(climb(ridges(outline(H0))))))
    for k, half in V["paths"]["half"].items():
        H = grade(H, k, half)
    lock = ss((np.minimum(np.minimum(pads, built), goat - 2) - .5) / 6)  # built ground and the goat track keep their exact heights
    return H0 * (1 - lock) + H * lock


# ---- the checks ----------------------------------------------------------------------------------------------------------

def slope(H): g=np.gradient(H,C); return np.degrees(np.arctan(np.hypot(*g)))
def floor(H):
    ok=(slope(gf(H,.7))<42)&(H>-2); return reach(ok,(a._idx(-60),a._idx(-70)))
wild=lambda m:m&(R>105)
def measure(H,trees=False):
    m=wild(floor(H)); s=slope(H); rng=np.random.default_rng(5); ii=np.argwhere(m); q=ii[rng.integers(0,len(ii),9000)]; w=ii[rng.integers(0,len(ii),9000)]
    a._H=H.astype(np.float32); a._TREES=T0 if trees else T0[:0]; hit=n=0
    for (z0,x0),(z1,x1) in zip(q,w):
        d=np.hypot(c[x1]-c[x0],c[z1]-c[z0])
        if 50<d<250:
            n+=1; hit+=bool(a.line_clear(c[x0],c[z0],H[z0,x0]+1.7,c[x1],c[z1],H[z1,x1]+1.5,3)[0])
    f=floor(H)&(R<480); box=f.sum()/(np.ptp(np.where(f.any(0))[0])*np.ptp(np.where(f.any(1))[0]))
    return dict(open=round(100*hit/n),flat=round(100*(s[m]<5).mean()),p5=round(np.percentile(H[m],5),1),p50=round(np.percentile(H[m],50),1),p95=round(np.percentile(H[m],95),1),ha=round(f.sum()*C*C/1e4,1),fill=round(box,2),n=n)
def lines(H):
    a._H=H.astype(np.float32); a._TREES=T0[:0]; tg=a._all_targets(sp); bad=[]
    for s in sp['sightlines']:
        if s['status']=='exists':
            x,z=s['from']; r=a.line_clear(x,z,float(a.ground(x,z))+s['eye'],*tg[s['to']],s.get('clear',8))
            if not r[0]: bad.append(s['id'])
    return bad
def haltview(H):
    hh=json.load(open(hp.WILDS,encoding='utf-8'))['hollow']['wild-halt']; st=hh['stream']; i0,i1,j0,j1=a._idx(-400),a._idx(-205),a._idx(-140),a._idx(40)
    G=H.astype(np.float32).copy(); G[i0:i1+1,j0:j1+1]=hp.shape(G[i0:i1+1,j0:j1+1].copy(),X[i0:i1+1,j0:j1+1],Z[i0:i1+1,j0:j1+1],hh,st,F['wild-halt-stream']['points']); a._H=G; a._TREES=T0[:0]
    V=[v for v in sp['vistas']+sp['overlooks'] if v['id']!='V7' and v['status']!='rejected']; r={}
    for p in sp['hidden']: r[p['name'][-14:]]=[v['id'] for v in V if a.line_clear(v['x'],v['z'],float(v['y']) if 'y' in v else float(a.ground(v['x'],v['z']))+v['eye'],p['x'],p['z'],p['y'])[0]]
    return r

def run(G,trees):
    a._H=G.astype(np.float32); a._TREES=T0 if trees else T0[:0]; tg=a._all_targets(sp); o={}
    for q in sp['sightlines']:
        x,z=q['from']
        if q['to'] in tg: o[q['id']]=bool(a.line_clear(x,z,float(a.ground(x,z))+q['eye'],*tg[q['to']],q.get('clear',8))[0])
    for v in sp['vistas']+sp['overlooks']:
        if v['status']!='rejected' and v['id']!='V7':
            y=float(v['y']) if 'y' in v else float(a.ground(v['x'],v['z']))+v['eye']
            for n in v.get('reveals',[]):
                if n in tg: o[v['id']+' '+n]=bool(a.line_clear(v['x'],v['z'],y,*tg[n],v.get('clear',8))[0])
    return o


def check_open(H):
    for k, G in (("today", H0), ("planned", H)):
        m = measure(G)
        print(f"{k}: two spots 50-250 m apart see each other {m['open']} % (no trees); under 5 degrees {m['flat']} %; walkable {m['ha']} ha")


def check_built(H):
    d = abs(H - H0)
    parts = {"camp": rect(0, 0, 150, 170), "farm": rect(-2, -99, 100, 110), "quarry floor": rect(226, -96, 60, 45), "Ruins 2 floor": rect(272, -147, 30, 30),
             "wood camp": rect(-224, -8, 88, 75), "ruins": rect(149, 166, 70, 45), "goat track": goat - 2,
             "all kept ground": np.minimum(np.minimum(built, pads), goat - 2)}
    print("built ground moved at most (m):", {k: round(float(d[m <= 0].max()), 2) for k, m in parts.items()})


def check_views(H):
    for trees in (True, False):
        A, B = run(H0, trees), run(H, trees)
        print("sightlines and vistas,", "with trees:" if trees else "ground only:", f"{len(A)} lines, {sum(A.values())} clear today; lost {[k for k in A if A[k] and not B[k]]}, gained {[k for k in A if B[k] and not A[k]]}")
    print("seen at the Halt with no tree standing:", haltview(H))


PLACES = {"camp road": (-70, -60), "wood camp": (-224, -8), "hunting camp": (32, 215), "quarry floor": (226, -96), "glade": (-20, -222), "clamp": (-148, -85),
          "watchtower": (-326, 226), "back valley": (-280, 290), "split beech": (-120, 250), "goat track foot": (326, -66), "goat ledge": (303, -141),
          "end of the stone piles": (-101, -284), "ruins": (149, 166), "south floor": (120, -300), "north floor": (0, 300)}


def at(x, z):
    return a._idx(z), a._idx(x)


def check_walk(H):
    rock = (poly(V["quarry_shoulder"]["outline"]) < -20) & (H > 45)  # the mass behind the plateaus
    ring = (rect(272, -147, 30, 30) < 24) & (H > 36)  # the rim over Ruins 2
    walk = lambda G, shut=None: reach((slope(gf(G, .7)) < 44) & (G > -2.6) & (True if shut is None else ~shut), at(-70, -60))
    for k, G in (("today", H0), ("planned", H)):
        r = walk(G)
        print(f"{k}: not reached on foot", [n for n, q in PLACES.items() if not r[at(*q)[0] - 3:at(*q)[0] + 4, at(*q)[1] - 3:at(*q)[1] + 4].any()])
        for p in list(V["paths"]["half"]) + ["path-goat-track"]:
            Q = np.array(F[p]["points"], float)
            q = np.concatenate([u + (v - u) * np.linspace(0, 1, max(int(np.hypot(*(v - u)) / 2), 2), endpoint=False)[:, None] for u, v in zip(Q, Q[1:])])
            h = mc(G, [(q[:, 1] + 500) / C, (q[:, 0] + 500) / C])
            s = np.degrees(np.arctan(abs(np.diff(h)) / np.maximum(np.hypot(*np.diff(q, axis=0).T), .5)))
            print(f"   {p}: steepest {s.max():.0f} degrees at {q[s.argmax()].round().tolist()}, y {h.min():.1f} to {h.max():.1f}")
        g, inn, n = gf(G, .7), r, 0
        ok = slope(g) < 44
        while inn.sum() != n:  # every spot from which a player walks or slides back into the valley
            n = inn.sum()
            for _ in range(12):
                for ax in (0, 1):
                    for d in (1, -1):
                        inn = inn | (np.roll(inn, d, ax) & ((np.roll(g, d, ax) < g) | (ok & np.roll(ok, d, ax))))
        bad = ~inn & (R < 430) & (G < 60) & (rect(0, 0, 150, 170) > 0)
        print("   pits outside the camp:", int(bad.sum()), "m2", [(round(float(X[tuple(i)])), round(float(Z[tuple(i)]))) for i in np.argwhere(bad)[::20]])
    shut = dline(F["path-goat-track"]["points"][1:4])[0] < 14
    r = walk(H, shut | (line("quarry-cleft") < 5))
    print("goat track and cleft shut, reached (m2): the rock behind the quarry", int((r & rock).sum()), "| the rim over Ruins 2", int((r & ring).sum()), "| Ruins 2", int((r & (rect(272, -147, 30, 30) < 2)).sum()))
    print("plateau clearings reached:", [bool(r[at(x, z)]) for x, z, _ in V["plateaus"]["clearings"]])
    haltview(H)  # leaves the Halt's own ground in a._H
    G = a._H.astype(float)
    door = (abs(X + 46.5) < 1.6) & (abs(Z + 354) < 3.6)
    ok = (slope(G) < 45) & (G > -2.6)  # unsmoothed: the cleft is too narrow for the smoothing above
    for k, r in (("open", reach(ok, at(-70, -60))), ("shut", reach(ok & ~door, at(-70, -60)))):
        print(f"Halt's door {k}: plateau", bool(r[at(-50, -368)]), "| ladder foot", bool(r[at(*hp.LADDER)]), "| lookout", bool(r[at(*hp.LOOKOUT)]), "| pool", bool(r[at(-42.5, -352)]))


def picture(H, x, z, eye, yaw, fov, up, W=760, HH=300):
    """The bare ground from an eye: no trees, no buildings."""
    G = np.gradient(H, C)
    lit = np.clip((G[1] * .55 - G[0] * .45 + .7) / np.sqrt(1 + G[0] ** 2 + G[1] ** 2), .08, 1.2)
    k = ss((slope(H) - 34) / 14)[..., None]
    col = (np.array([.36, .40, .22]) * (1 - k) + np.array([.50, .47, .44]) * k) * (.45 + .75 * lit[..., None])
    col[H < -2] = [.25, .38, .48]
    H, sky = np.maximum(H, -2), np.array([.72, .77, .80])
    f = W / 2 / np.tan(np.radians(fov / 2))
    off = np.arctan((np.arange(W) - W / 2) / f)
    img, top, d = np.ones((HH, W, 3)) * sky, np.full(W, HH), 2.
    y0 = float(mc(H, [np.array([(z + 500) / C]), np.array([(x + 500) / C])])[0]) + eye
    while d < 800:
        i = [np.clip((z + np.cos(np.radians(yaw) + off) * d + 500) / C, 0, N - 1), np.clip((x + np.sin(np.radians(yaw) + off) * d + 500) / C, 0, N - 1)]
        r = np.clip((HH * .5 + up - f * (mc(H, i) - y0) / (d * np.cos(off))).astype(int), 0, HH)
        q = np.stack([mc(col[..., b], i) for b in range(3)], -1)
        w = np.exp(-.0026 * d)
        q = q * w + sky * (1 - w)
        for j in np.nonzero(r < top)[0]:
            img[r[j]:top[j], j] = q[j]
        top = np.minimum(top, r)
        d += max(.5, d * .006)
    return np.clip(img, 0, 1)


VIEWS = [("Fort tower top, looking south", 1, -31, 22, 180, 85, 0), ("Dark glade side (0, -205), looking to the Halt", 0, -205, 1.7, 205, 80, 40),
         ("Hunting camp, looking north-west", 20, 235, 1.7, -50, 80, 40), ("Quarry floor, looking at its back wall", 205, -84, 1.7, 128, 85, 90),
         ("The quarry from the south-west (120, -190)", 120, -190, 8, 62, 75, 60)]


def draw(H, out):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.colors import LightSource
    ls = LightSource(315, 38)
    fig, ax = plt.subplots(2, 2, figsize=(17, 17))
    for q, G, title, w in ((ax[0, 0], H0, "The valley today", 440), (ax[0, 1], H, "The valley as planned", 440), (ax[1, 0], H0, "Quarry today", 0), (ax[1, 1], H, "Quarry as planned", 0)):
        q.imshow(ls.shade(np.clip(G, -8, 170), plt.cm.gist_earth, vert_exag=1.5, blend_mode="soft", vmin=-25, vmax=180), origin="lower", extent=(-500, 500, -500, 500))
        q.contour(X, Z, G, [10, 20, 30, 40, 56, 75, 100], colors="k", linewidths=.35, alpha=.6)
        q.set_title(title)
        for k, c1 in (("wild-fir-path", "w"), ("wild-high-loop", "w"), ("path-goat-track", "r"), ("arrival-road", ".85"), ("quarry-road", ".85")):
            q.plot(*zip(*F[k]["points"]), color=c1, lw=1, ls="--")
        q.set_xlim((-w, w) if w else (150, 420))
        q.set_ylim((-w, w) if w else (-320, -20))
        for x, z, n in ((0, 0, "Camp"), (-224, -8, "Wood camp"), (226, -96, "Quarry"), (272, -147, "Ruins 2"), (149, 166, "Ruins"), (32, 222, "Hunting camp"), (-50, -368, "The Halt"), (-20, -222, "Dark glade"), (-334, 218, "Watchtower")):
            if w or n in ("Quarry", "Ruins 2"):
                q.annotate(n, (x, z), color="w", fontsize=9, ha="center", bbox=dict(fc=(0, 0, 0, .5), ec="none", pad=1.5))
    plt.tight_layout()
    plt.savefig(out + "/valley-plan.png", dpi=62)
    fig, ax = plt.subplots(len(VIEWS), 2, figsize=(17, 3.6 * len(VIEWS)))
    for r, (n, *v) in enumerate(VIEWS):
        for c1, (k, G) in enumerate((("today", H0), ("planned", H))):
            ax[r, c1].imshow(picture(G, *v))
            ax[r, c1].set_title(f"{n}: {k}", fontsize=11)
            ax[r, c1].axis("off")
    plt.tight_layout()
    plt.savefig(out + "/valley-views.png", dpi=62)


if __name__ == "__main__":
    args = sys.argv[1:]
    opt = {k: args[args.index(k) + 1] for k in ("--only", "--before", "--after") if k in args}
    args = [q for q in args if q not in opt and q not in opt.values()]
    only = opt.get("--only")
    if only not in (None, "open", "views", "walk", "draw") or (only == "draw" and not args):
        sys.exit("--only takes open, views, walk or draw; draw needs a folder")
    if "--before" not in opt:
        sys.exit("--before is missing: run Tools/World/Dry Run Area 1 Valley in Unity, then pass Temp/valley-before.raw")
    for f in (opt.get("--before"), opt.get("--after")):
        if f and os.path.getmtime(f) < max(os.path.getmtime(DRAFT), os.path.getmtime(a.LAYOUT)):
            print(f"note: {f} is older than valley.json or layout.json")
    raw = lambda f: np.fromfile(f, np.float32).reshape(N, N).astype(float)
    H0 = raw(opt["--before"])
    new = raw(opt["--after"]) if "--after" in opt else build()
    if "--after" in opt and only in (None, "open"):
        off = np.abs(build() - new)
        k = np.unravel_index(off.argmax(), off.shape)
        print(f"Unity's ground against this script's: at most {off.max():.6f} m apart, at ({X[k]:.0f}, {Z[k]:.0f})")
    for name, part in (("open", lambda H: (check_open(H), check_built(H))), ("views", check_views), ("walk", check_walk)):
        if only in (None, name):
            part(new)
    if args and only in (None, "draw"):
        draw(new, args[0])
