"""Mesh helpers of the interior kit (loaded by build_interior_kit.py).

Frame: Unity's (x right, y up, z forward: a piece's front looks to +Z), metres, y 0 = floor. UVs follow the camp's rules:
wood = one plank of the ten-row layout per face (2 m per UV unit, grain along U, row 9 = the palest, kept for rubbed
edges); everything else 1 m per UV unit; single stones are mapped inside one stone of T_Int_FieldStone.
"""
import json, math, os, random
import bpy, bmesh

WOODS = {"Oak", "Top", "Board", "Timber"}
UP, X, Z = (0.0, 1.0, 0.0), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)
add = lambda a, b, k=1.0: tuple(a[i] + b[i] * k for i in range(3))
sub = lambda a, b: tuple(a[i] - b[i] for i in range(3))
dot = lambda a, b: sum(a[i] * b[i] for i in range(3))
cross = lambda a, b: (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
length = lambda a: math.sqrt(dot(a, a))
norm = lambda a: tuple(c / (length(a) or 1.0) for c in a)
mix = lambda a, b, t: tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
to_blender = lambda p: (-p[0], -p[2], p[1])
_CELLS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "stone_cells.json")
STONES = json.load(open(_CELLS)) if os.path.exists(_CELLS) else [[0.5, 0.5, 0.05]]


def wave(x, y, seed=0.0):
    """Smooth pseudo-noise, about -1..1."""
    return (math.sin(x * 1.7 + seed * 3.1) + math.sin(y * 2.3 + seed * 1.7 + x * 0.6) + math.sin((x + y) * 3.1 + seed * 5.3) * 0.6 + math.sin((x - y * 1.4) * 5.2 + seed) * 0.35) / 2.6


class Part:
    """One object: faces with UVs and a slot name."""

    def __init__(self, rng, pivot=(0, 0, 0)):
        self.rng, self.pivot = rng, pivot
        self.v, self.f, self.uv, self.m = [], [], [], []
        self.pieces = []                                    # (first face, last face, how to orient)

    def _emit(self, verts, faces, uvs, mat, orient="volume"):
        """orient: 'volume' (closed shape), ('from', p) faces look away from p, ('to', d) faces look along d."""
        b, f0 = len(self.v), len(self.f)
        self.v += [tuple(p) for p in verts]
        for f, u in zip(faces, uvs):
            self.f.append([b + i for i in f]); self.uv.append(list(u)); self.m.append(mat)
        P = [to_blender(p) for p in verts]
        def nrm(f):
            n = (0.0, 0.0, 0.0)
            for i in range(1, len(f) - 1): n = add(n, cross(sub(P[f[i]], P[f[0]]), sub(P[f[i + 1]], P[f[0]])))
            return n
        if orient == "volume":
            s = 0.0
            for f in faces:
                for i in range(1, len(f) - 1): s += dot(P[f[0]], cross(P[f[i]], P[f[i + 1]]))
            flip = [s < 0] * len(faces)
        else:
            flip = []
            for f in faces:
                c = tuple(sum(P[i][k] for i in f) / len(f) for k in range(3)); n = nrm(f)
                d = sub(c, to_blender(orient[1])) if orient[0] == "from" else to_blender(orient[1])
                flip.append(dot(n, d) < 0)
        for k, fl in enumerate(flip):
            if fl: self.f[f0 + k].reverse(); self.uv[f0 + k].reverse()

    # -- planks, bars, stones --------------------------------------------------------------------------
    def board(self, a, b, w, t, mat, up=UP, ch=0.004, segs=1, wob=0.0, row=None, w2=None, plain=False, skew=0.0):
        """A squared piece from a to b: `t` along `up`, `w` across; rubbed (chamfered) edges, `wob` lets it run uneven."""
        rng = self.rng; ax = norm(sub(b, a)); L = length(sub(b, a))
        side = cross(up, ax)
        if length(side) < 1e-5: side = cross(X, ax)
        side = norm(side); top = norm(cross(ax, side))
        w2 = w if w2 is None else w2
        c = min(ch, 0.3 * min(w, w2, t))
        ts = [0.0, 1.0] if plain else [0.0, c / L] + [k / segs for k in range(1, segs)] + [1 - c / L, 1.0]
        verts, xs = [], []
        for k, q in enumerate(ts):
            ww = (w + (w2 - w) * q); end = not plain and k in (0, len(ts) - 1)
            hw, ht = ww * 0.5 - (c if end else 0), t * 0.5 - (c if end else 0); cc = c * (0.35 if end else 1)
            ds, dt = (rng.uniform(-wob, wob), rng.uniform(-wob, wob) * 0.5) if wob and 1 < k < len(ts) - 2 else (0, 0)
            g = rng.uniform(-wob, wob) if wob else 0; hw += g * 0.5
            o = add(add(a, ax, q * L), add((0, 0, 0), side, ds), 1); o = add(o, top, dt)
            for s, h in ((-hw + cc, ht), (hw - cc, ht), (hw, ht - cc), (hw, -ht + cc), (hw - cc, -ht), (-hw + cc, -ht), (-hw, -ht + cc), (-hw, ht - cc)):
                verts.append(add(add(add(o, side, s), top, h), ax, skew * s)); xs.append((q * L, s, h))
        R = len(ts); faces, uvs = [], []
        wood, stone = mat in WOODS, mat == "Rock"
        r0 = (rng.randrange(9) if row is None else row); shift, flip = rng.random() * 2, rng.choice((-1, 1)); off = (rng.random(), rng.random())
        cell = rng.choice(STONES); sq = min(1.0, 0.184 / max(w, w2, 1e-4)); sq2 = min(1.0, 0.184 / t)
        k_st = min(1.0, cell[2] * 2 * 0.95 / max(L, w, t)) if stone else 1
        def uvof(i, e):
            x, s, h = xs[i]
            if wood:
                if e % 2: return (shift + flip * x / 2, (9.5 + (0.12 if (s + h) > 0 else -0.12)) / 10)
                return (shift + flip * x / 2, (r0 + 0.5) / 10 + (s * sq if e in (0, 4) else h * sq2) / 2)
            p = s if e in (0, 1, 4, 5) else h
            if stone: return (cell[0] * 2 + (x - L / 2) * k_st, cell[1] * 2 + p * k_st)
            return (off[0] + x, off[1] + p + (0.31 * (e // 2)))
        for k in range(R - 1):
            for e in range(8):
                n = (e + 1) % 8; q = [k * 8 + e, k * 8 + n, (k + 1) * 8 + n, (k + 1) * 8 + e]
                faces.append(q); uvs.append([uvof(i, e) for i in q])
        for k in (0, R - 1):
            q = [k * 8 + e for e in range(8)]; faces.append(q if k else q[::-1])
            def cap(i):
                _, s, h = xs[i]
                if wood: return (shift + h / 2, (r0 + 0.5) / 10 + s * sq / 2)
                return (cell[0] * 2 + h * k_st, cell[1] * 2 + s * k_st) if stone else (off[0] + h, off[1] + s)
            uvs.append([cap(i) for i in faces[-1]])
        self._emit(verts, faces, uvs, mat)

    def box(self, lo, hi, grain, mat, **k):
        """An axis-aligned piece; grain 0 x, 1 y, 2 z."""
        c = [(lo[i] + hi[i]) / 2 for i in range(3)]; a, b = list(c), list(c); a[grain], b[grain] = lo[grain], hi[grain]
        up = UP if grain != 1 else Z; s = [hi[i] - lo[i] for i in range(3)]
        w, t = {0: (s[2], s[1]), 1: (s[0], s[2]), 2: (s[0], s[1])}[grain]
        self.board(tuple(a), tuple(b), w, t, mat, up=up, **k)

    def boards(self, lo, hi, grain, across, mat, sizes=(0.13, 0.19), gap=0.003, ragged=0.0, uneven=0.0, **k):
        """A run of planks side by side filling a box."""
        n = max(1, round((hi[across] - lo[across]) / self.rng.uniform(*sizes))); cuts = [0.0] + sorted((i + self.rng.uniform(-0.14, 0.14)) / n for i in range(1, n)) + [1.0]
        flat = 3 - grain - across
        for i in range(n):
            l, h = list(lo), list(hi); d = hi[across] - lo[across]
            l[across], h[across] = lo[across] + cuts[i] * d + gap / 2, lo[across] + cuts[i + 1] * d - gap / 2
            l[grain] += self.rng.uniform(0, ragged); h[grain] -= self.rng.uniform(0, ragged)
            u = self.rng.uniform(-uneven, uneven); l[flat] += u; h[flat] += u
            self.box(tuple(l), tuple(h), grain, mat, **k)

    def strap(self, pts, wdir, w, t, mat="Iron"):
        """A flat bar bent along `pts` (its middle line), `w` wide along wdir."""
        n = len(pts); verts, d = [], [0.0]
        for i in range(1, n): d.append(d[-1] + length(sub(pts[i], pts[i - 1])))
        for i, p in enumerate(pts):
            a = norm(sub(pts[i], pts[i - 1])) if i else None; b = norm(sub(pts[i + 1], pts[i])) if i < n - 1 else None
            na = norm(cross(a, wdir)) if a else None; nb = norm(cross(b, wdir)) if b else None
            m = norm(add(na, nb)) if a and b else (na or nb); k = 1 / max(0.35, dot(m, na or nb))
            for s, h in ((-1, 1), (1, 1), (1, -1), (-1, -1)): verts.append(add(add(p, wdir, s * w / 2), m, h * t / 2 * k))
        o = (self.rng.random(), self.rng.random()); faces, uvs = [], []
        prof = (0, w, w + t, 2 * w + t, 2 * w + 2 * t)
        for i in range(n - 1):
            for e in range(4):
                faces.append([i * 4 + e, i * 4 + (e + 1) % 4, (i + 1) * 4 + (e + 1) % 4, (i + 1) * 4 + e])
                uvs.append([(o[0] + d[i], o[1] + prof[e]), (o[0] + d[i], o[1] + prof[e + 1]), (o[0] + d[i + 1], o[1] + prof[e + 1]), (o[0] + d[i + 1], o[1] + prof[e])])
        for i in (0, n - 1):
            q = [i * 4 + e for e in range(4)]; faces.append(q[::-1] if i == 0 else q); uvs.append([o] * 4)
        self._emit(verts, faces, uvs, mat)

    def rivet(self, p, n, r=0.008, h=0.005, mat="Iron", sides=5):
        u = norm(cross(n, UP if abs(n[1]) < 0.9 else X)); w = cross(n, u); verts = []
        for rr, hh in ((r, -0.001), (r * 0.62, h)):
            for k in range(sides): a = 2 * math.pi * k / sides; verts.append(add(add(add(p, u, rr * math.cos(a)), w, rr * math.sin(a)), n, hh))
        o = (self.rng.random(), self.rng.random()); faces = [[k, (k + 1) % sides, sides + (k + 1) % sides, sides + k] for k in range(sides)] + [[sides + k for k in range(sides)]]
        uv = lambda i: (o[0] + dot(verts[i], u), o[1] + dot(verts[i], w))
        self._emit(verts, faces, [[uv(i) for i in f] for f in faces], mat, ("from", add(p, n, -0.02)))

    # -- round things ----------------------------------------------------------------------------------
    def lathe(self, prof, mat, at=(0, 0, 0), sides=16, axis=UP, plan=False, arc=(0.0, 2 * math.pi), wob=0.0, closed=True):
        """Turned round `axis` through `at`; prof = [(radius, height)]. A profile that starts and ends at radius 0 is closed."""
        u = norm(cross(axis, X if abs(axis[0]) < 0.9 else Z)); w = cross(axis, u); rng = self.rng; full = abs(arc[1] - arc[0] - 2 * math.pi) < 1e-6
        verts, rings, s = [], [], 0.0; ph = rng.random() * 6; o = (rng.random(), rng.random()); row = rng.randrange(9); R = max(p[0] for p in prof); cols = sides if full else sides + 1
        for i, (r, h) in enumerate(prof):
            if i: s += math.hypot(r - prof[i - 1][0], h - prof[i - 1][1])
            if r < 1e-6: rings.append(([len(verts)] * (cols + 1), s, r, h)); verts.append(add(at, axis, h)); continue
            ids = []
            for k in range(cols):
                a = arc[0] + (arc[1] - arc[0]) * k / sides; rr = r * (1 + wob * math.sin(2 * a + ph) + wob * 0.6 * math.sin(3 * a + ph * 2 + h * 9))
                ids.append(len(verts)); verts.append(add(add(add(at, u, rr * math.cos(a)), w, rr * math.sin(a)), axis, h))
            rings.append((ids + ([ids[0]] if full else [ids[-1]]), s, r, h))
        faces, uvs = [], []
        for (i0, s0, r0, h0), (i1, s1, r1, h1) in zip(rings, rings[1:]):
            for k in range(sides):
                ids, uu = [], []
                for (I, ss, r, kk) in ((i0, s0, r0, k), (i0, s0, r0, k + 1), (i1, s1, r1, k + 1), (i1, s1, r1, k)):
                    if I[kk] in ids: continue
                    ids.append(I[kk]); a = arc[0] + (arc[1] - arc[0]) * kk / sides
                    if mat in WOODS:                                    # cut from one plank seen from above, or grain along the axis
                        if plan: uu.append((o[0] + r * math.cos(a) / 2, (row + 0.5) / 10 + r * math.sin(a) * min(1, 0.092 / R) / 2))
                        else: uu.append((o[0] + ss / 2, (row + 0.5) / 10 + 0.045 * abs(((2 * kk / sides) % 2) - 1) - 0.022))
                    elif mat == "BreadCrust": uu.append((0.04 + 0.42 * abs(((2 * kk / sides) % 2) - 1), o[1] + ss * 2.2))
                    elif mat == "Rock":
                        c = STONES[0]; uu.append((c[0] * 2 + math.cos(a) * r * 0.2, c[1] * 2 + math.sin(a) * r * 0.2))
                    else: uu.append((o[0] + (a / (2 * math.pi)) * max(1, round(2 * math.pi * R * 2)) / 2, o[1] + ss))
                if len(ids) > 2: faces.append(ids); uvs.append(uu)
        self._emit(verts, faces, uvs, mat, "volume" if closed and full else ("from", add(at, axis, (prof[0][1] + prof[-1][1]) / 2)))

    def rod(self, a, b, r, mat, r2=None, sides=8, swell=0.0, end=0.15):
        """A turned or shaved stick from a to b with rounded ends."""
        L = length(sub(b, a)); r2 = r if r2 is None else r2; e = min(r, r2) * end * 3
        self.lathe([(0, 0), (r * 0.8, 0), (r, e), ((r + r2) / 2 * (1 + swell), L / 2), (r2, L - e), (r2 * 0.8, L), (0, L)], mat, at=a, axis=norm(sub(b, a)), sides=sides)

    def tube(self, pts, r, mat, sides=6, cap=True):
        n = len(pts); verts, d = [], [0.0]; ref = None
        for i in range(1, n): d.append(d[-1] + length(sub(pts[i], pts[i - 1])))
        for i in range(n):
            t = norm(sub(pts[min(i + 1, n - 1)], pts[max(i - 1, 0)]))
            ref = norm(cross(t, UP if abs(t[1]) < 0.9 else X)) if ref is None else norm(sub(ref, tuple(c * dot(ref, t) for c in t))); w = cross(t, ref)
            for k in range(sides): a = 2 * math.pi * k / sides; verts.append(add(add(pts[i], ref, r * math.cos(a)), w, r * math.sin(a)))
        faces, uvs = [], []
        for i in range(n - 1):
            for k in range(sides):
                faces.append([i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k])
                uvs.append([(d[i], k / sides), (d[i], (k + 1) / sides), (d[i + 1], (k + 1) / sides), (d[i + 1], k / sides)])
        if cap:
            for i in (0, n - 1): q = [i * sides + k for k in range(sides)]; faces.append(q[::-1] if i == 0 else q); uvs.append([(0.1 * math.cos(k), 0.1 * math.sin(k)) for k in range(sides)])
        self._emit(verts, faces, uvs, mat)

    def blob(self, c, size, mat, n1=0.5, n2=0.5, nu=14, nv=8, deform=None, uvscale=1.0):
        """A rounded box (superellipsoid): pillow, mattress, sack, loaf."""
        sgn = lambda v, e: math.copysign(abs(v) ** e, v); verts, param = [], []
        for j in range(nv + 1):
            ph = -math.pi / 2 + math.pi * j / nv
            for i in range(nu):
                th = 2 * math.pi * i / nu; p = (sgn(math.cos(ph), n1) * sgn(math.cos(th), n2), sgn(math.sin(ph), n1), sgn(math.cos(ph), n1) * sgn(math.sin(th), n2))
                if deform: p = deform(*p)
                verts.append(tuple(c[k] + p[k] * size[k] / 2 for k in range(3)))
        faces, uvs = [], []; o = (self.rng.random(), self.rng.random())
        for j in range(nv):
            for i in range(nu):
                q = [j * nu + i, j * nu + (i + 1) % nu, (j + 1) * nu + (i + 1) % nu, (j + 1) * nu + i]
                if j == 0: q = [i, (nu + (i + 1) % nu), nu + i]
                if j == nv - 1: q = [j * nu + i, j * nu + (i + 1) % nu, (j + 1) * nu]
                faces.append(q); per = 2 * (size[0] + size[2]); ii = {j * nu + i: (i, j), j * nu + (i + 1) % nu: (i + 1, j), (j + 1) * nu + (i + 1) % nu: (i + 1, j + 1), (j + 1) * nu + i: (i, j + 1)}
                topf = 0.25 < (j + 0.5) / nv < 0.75 and size[1] > 0.4 * size[2]
                if topf: uvs.append([(o[0] + per * a / nu * uvscale, o[1] + size[1] * b / nv * uvscale) for a, b in (ii.get(k, (i, j)) for k in q)])
                else: uvs.append([(o[0] + verts[k][0] * uvscale, o[1] + verts[k][2] * uvscale) for k in q])
        used = sorted({k for f in faces for k in f}); re = {k: i for i, k in enumerate(used)}
        self._emit([verts[k] for k in used], [[re[k] for k in f] for f in faces], uvs, mat)

    def sheet(self, grid, mat, thick=0.008, toward=UP, back=True):
        """Cloth through rows of points, with a rim; `toward`: the side that is seen."""
        R, C = len(grid), len(grid[0]); o = (self.rng.random(), self.rng.random()); P = [p for row in grid for p in row]
        U = [[0.0] * C for _ in range(R)]; V = [[0.0] * C for _ in range(R)]
        for r in range(R):
            for c in range(C):
                if c: U[r][c] = U[r][c - 1] + length(sub(grid[r][c], grid[r][c - 1]))
                if r: V[r][c] = V[r - 1][c] + length(sub(grid[r][c], grid[r - 1][c]))
        uv = lambda i: (o[0] + U[i // C][i % C], o[1] + V[i // C][i % C])
        nr = []
        for r in range(R):
            for c in range(C):
                a = sub(grid[r][min(c + 1, C - 1)], grid[r][max(c - 1, 0)]); b = sub(grid[min(r + 1, R - 1)][c], grid[max(r - 1, 0)][c]); n = norm(cross(a, b)); nr.append(n)
        mid = nr[(R // 2) * C + C // 2]; s = 1 if dot(mid, toward) >= 0 else -1
        Q = [add(p, n, -s * thick) for p, n in zip(P, nr)]; N = len(P); faces, uvs = [], []
        for r in range(R - 1):
            for c in range(C - 1):
                q = [r * C + c, r * C + c + 1, (r + 1) * C + c + 1, (r + 1) * C + c]; faces.append(q); uvs.append([uv(i) for i in q])
        edge = [c for c in range(C)] + [r * C + C - 1 for r in range(1, R)] + [(R - 1) * C + c for c in range(C - 2, -1, -1)] + [r * C for r in range(R - 2, 0, -1)]
        n0 = len(faces)
        for k in range(len(edge)):
            i, j = edge[k], edge[(k + 1) % len(edge)]; q = [i, i + N, j + N, j]; faces.append(q); uvs.append([uv(i), add((*uv(i), 0), (thick, thick, 0))[:2], add((*uv(j), 0), (thick, thick, 0))[:2], uv(j)])
        for r in range(R - 1):
            for c in range(C - 1):
                q = [r * C + c, (r + 1) * C + c, (r + 1) * C + c + 1, r * C + c + 1]; faces.append([i + N for i in q]); uvs.append([uv(i) for i in q])
        if s < 0: faces = [f[::-1] for f in faces]; uvs = [u[::-1] for u in uvs]
        # winding: the top must look along `toward` once mirrored into Blender
        self._emit_sheet(P + Q, faces, uvs, mat, toward, (R // 2) * (C - 1) + C // 2 if R > 1 else 0, back, n0 + len(edge))

    def _emit_sheet(self, verts, faces, uvs, mat, toward, probe, back, upto):
        P = [to_blender(p) for p in verts]; f = faces[min(probe, len(faces) - 1)]
        n = cross(sub(P[f[1]], P[f[0]]), sub(P[f[2]], P[f[0]]))
        if dot(n, to_blender(toward)) < 0: faces = [q[::-1] for q in faces]; uvs = [u[::-1] for u in uvs]
        if not back: faces, uvs = faces[:upto], uvs[:upto]
        b = len(self.v); self.v += verts
        for q, u in zip(faces, uvs): self.f.append([b + i for i in q]); self.uv.append(list(u)); self.m.append(mat)

    def poly(self, pts2, y0, y1, mat, ch=0.004, grain_x=True):
        """A flat convex plate (x, z outline) with rubbed top edge: the boards of a round table."""
        cx = sum(p[0] for p in pts2) / len(pts2); cz = sum(p[1] for p in pts2) / len(pts2); n = len(pts2); row = self.rng.randrange(9); sh = self.rng.random() * 2
        def inset(p, k): d = math.hypot(p[0] - cx, p[1] - cz) or 1; return (p[0] - (p[0] - cx) / d * k, p[1] - (p[1] - cz) / d * k)
        verts = [(p[0], y0, p[1]) for p in pts2] + [(p[0], y1 - ch, p[1]) for p in pts2] + [(q[0], y1, q[1]) for q in (inset(p, ch * 1.4) for p in pts2)]
        w = max(p[1] for p in pts2) - min(p[1] for p in pts2); sq = min(1, 0.184 / w); uv = lambda i, d=0: (sh + verts[i][0] / 2, (row + 0.5) / 10 + ((verts[i][2] - cz) * sq + d) / 2)
        faces = [[k for k in range(n)][::-1], [2 * n + k for k in range(n)]]; uvs = [[uv(i) for i in f] for f in faces]
        for k in range(n):
            j = (k + 1) % n; faces.append([k, j, n + j, n + k]); uvs.append([uv(i, verts[i][1] - y0) for i in faces[-1]])
            faces.append([n + k, n + j, 2 * n + j, 2 * n + k]); uvs.append([(sh + verts[i][0] / 2, 0.95) for i in faces[-1]])
        self._emit(verts, faces, uvs, mat)

    # -- output ----------------------------------------------------------------------------------------
    def triangles(self): return sum(len(f) - 2 for f in self.f)

    def to_object(self, name, materials, sharp=50.0):
        me = bpy.data.meshes.new(name); pv = self.pivot
        me.from_pydata([to_blender(sub(p, pv)) for p in self.v], [], self.f); lay = me.uv_layers.new(name="UVMap")
        lay.data.foreach_set("uv", [c for f in self.uv for p in f for c in p]); slots = sorted(set(self.m))
        for s in slots: me.materials.append(materials[s])
        me.polygons.foreach_set("material_index", [slots.index(m) for m in self.m]); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.update()
        bm = bmesh.new(); bm.from_mesh(me)
        for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(sharp))
        bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); ob.location = to_blender(pv)
        mod = ob.modifiers.new("wn", "WEIGHTED_NORMAL"); mod.keep_sharp = True; mod.weight = 60
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.ops.object.modifier_apply(modifier="wn")
        return ob, slots


class Model:
    def __init__(self, name, seed):
        self.name, self.rng, self.parts = name, random.Random(seed), {}
        self.info = {"colliders": [], "seats": [], "notes": []}

    def part(self, name="Body", pivot=(0, 0, 0)):
        if name not in self.parts: self.parts[name] = Part(self.rng, pivot)
        return self.parts[name]

    def col(self, name, lo, hi): self.info["colliders"].append({"name": name, "centre": [round((lo[i] + hi[i]) / 2, 3) for i in range(3)], "size": [round(hi[i] - lo[i], 3) for i in range(3)]})
    def seat(self, x, top, z, yaw=0): self.info["seats"].append({"seatTop": [round(x, 3), round(top, 3), round(z, 3)], "yaw": yaw})
    def note(self, **k): self.info.update(k)
