"""Interior texture sets for the camp's buildings: base colour, normal (OpenGL, +Y up) and mask maps, all procedural
(numpy, Pillow; no source image, so nothing to credit).

    python make_interior_textures.py [--out <textures folder>] [--only WallBoards,Timber]

WOOD LAYOUT (the camp's own, Camp/CLAUDE.md -> One wood, by construction): the grain runs along U and one tile holds ten
planks stacked in V, one per 0.2 m row. The building scripts map every board on the middle of one row, with a random
shift along U, at 2 m per UV unit. These sets keep the ten rows and cover 4 m along the grain: material tiling is
(0.5, 1), so a plain material swap on the existing meshes works.
STONE / PLASTER: the scripts box-project at 1 m per UV unit; these sets cover 2 m: tiling (0.5, 0.5). FieldStone is laid in
courses along U. The building scripts give every box its own offset and turn some faces by 90 degrees, so its courses only
read once the rubble UVs are laid from the piece's own space (MANIFEST.md -> Fieldstone).
CLOTH: 1 m per UV unit; these cover 0.5 m: tiling (2, 2).
Mask (linear): R metallic, G occlusion, B 0, A smoothness. Same seed, same files.
"""
import argparse, json, math, os
import numpy as np
from PIL import Image

ROWS = 10
HERE = os.path.dirname(os.path.abspath(__file__))
rng = np.random.default_rng(0)


# ------------------------------------------------------------------------------------------------------- noise
def noise(shape, su, sv, beta=0.0):
    """Periodic gaussian noise, mean 0 std 1; su / sv: feature size in pixels along x / y. beta adds larger octaves."""
    h, w = shape
    f = np.fft.rfft2(rng.standard_normal(shape))
    fy, fx = np.fft.fftfreq(h)[:, None], np.fft.rfftfreq(w)[None, :]
    k2 = (fx * su) ** 2 + (fy * sv) ** 2
    g = np.exp(-k2 * 9.87) if beta == 0 else (1.0 / (1.0 + k2 * 40.0) ** beta)
    g = np.array(g); g[0, 0] = 0
    n = np.fft.irfft2(f * g, s=shape)
    return n / (n.std() + 1e-9)


def gaussian_filter(a, s, mode="wrap"):
    sy, sx = s if isinstance(s, tuple) else (s, s); h, w = a.shape
    fy, fx = np.fft.fftfreq(h)[:, None], np.fft.rfftfreq(w)[None, :]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * math.pi ** 2 * ((fx * sx) ** 2 + (fy * sy) ** 2)), s=a.shape)


def lerp(a, b, t):
    return a + (b - a) * t


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def col(*c):
    return np.array(c, float) / 255.0


# ------------------------------------------------------------------------------------------------------- output
SAT = {"WallBoards": 0.72, "FloorBoards": 0.68, "Timber": 0.7, "RoofUnder": 0.55, "TableTop": 0.78, "FurnitureOak": 0.6}   # share of the hue kept


def save(name, rgb, height, du, dv, smooth, metal=0.0, ao=None, bump=1.0, ao_k=1.0, out=None):
    """height in metres; du / dv metres per pixel."""
    keep = SAT.get(name)
    if keep is not None:                                   # weathered wood is nearly grey: most of its hue goes, its value stays
        g = (rgb @ np.array([0.3, 0.59, 0.11], np.float32))[..., None]; rgb = g + (rgb - g) * keep
    h, w = height.shape
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * du) * bump
    gy = -(np.roll(height, -1, 0) - np.roll(height, 1, 0)) / (2 * dv) * bump
    n = np.stack([-gx, -gy, np.ones_like(gx)], -1).astype(np.float32)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    if ao is None:
        a = np.zeros_like(height)
        for r in (0.004, 0.015):
            b = gaussian_filter(height, (r / dv, r / du), mode="wrap")
            a += np.clip((b - height) / r, 0, None)
        ao = np.clip(1 - a * 1.6 * ao_k, 0.35, 1)
    rgb = np.clip(rgb.astype(np.float32), 0.03, 0.94)
    def png(a, suffix, mode):
        a = (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)
        Image.fromarray(a, mode).save(os.path.join(out, f"T_Int_{name}_{suffix}.png"))
    png(rgb, "BaseColor", "RGB")
    png(n * 0.5 + 0.5, "Normal", "RGB")
    m = np.zeros((h, w, 4), np.float32); m[..., 0] = metal; m[..., 1] = ao; m[..., 3] = smooth
    png(m, "Mask", "RGBA")
    lin = (rgb ** 2.2).mean((0, 1)) ** (1 / 2.2) * 255
    print(f"{name:14s} {w}x{h} mean sRGB {lin.round().astype(int)} value {lin.mean():.0f} contrast {rgb.mean(2).std() * 255:.1f}", flush=True)


# ------------------------------------------------------------------------------------------------------- wood
def plank(h, w, p, row):
    """One plank: h px of 0.2 m, w px of 4 m. Returns colour index maps and a height field (metres)."""
    LU, LV = 4.0, 0.2
    H = 256
    u = (np.arange(w) + 0.5) / w * LU
    y = (np.arange(H) + 0.5) / H * LV * (H / h) ; y = y - y[H // 2]      # metres, only the middle h rows are kept
    pu, pv = w / LU, h / LV                                              # px per metre
    U, Y = np.meshgrid(u, y)
    N = lambda a, b, **k: noise((H, w), a * pu, b * pv, **k)
    # rings of a sawn log: distance from a wandering pith, bulged round the knots
    y0, z0 = rng.uniform(-0.16, 0.16), rng.uniform(*p["pith"])
    drift = noise((1, w), 1.1 * pu, 1)[0]; drift2 = noise((1, w), 0.9 * pu, 1)[0]
    yy = Y - y0 + 0.010 * drift + 0.0022 * N(0.35, 0.05)
    zz = z0 * (1 + 0.28 * drift2)
    r = np.hypot(yy, zz) + 0.0007 * N(0.10, 0.012)
    knots = np.zeros_like(r); kcore = np.zeros_like(r)
    for _ in range(rng.poisson(p["knots"])):
        ku, ky, s = rng.uniform(0, LU), rng.uniform(-0.07, 0.07), rng.uniform(0.006, 0.016)
        d = (U - ku + LU / 2) % LU - LU / 2
        e = np.hypot(d / 3.6, (Y - ky)); e2 = np.hypot(d / 1.5, Y - ky)
        r = r + s * 1.5 * np.exp(-(e / (s * 1.5)) ** 2)
        knots = np.maximum(knots, np.exp(-(e2 / (s * 1.5)) ** 2)); kcore = np.maximum(kcore, ss(s * 1.05, s * 0.75, e2 + 0.0008 * N(0.02, 0.006)))
    sp = p["ring"] * rng.uniform(0.8, 1.3)
    ph = r / sp
    ph = ph + 0.55 * np.interp(ph % 40, np.arange(41), np.r_[(q := rng.standard_normal(40)), q[0]])
    f = ph % 1.0
    late = f ** 2.2 * ss(1.0, 0.86, f)                                   # dark band closing each year
    late = late * (0.75 + 0.25 * np.tanh(N(0.5, 0.03)))
    fibre = 0.55 * N(0.05, 0.0011) + 0.5 * N(0.16, 0.0021) + 0.3 * N(0.40, 0.006)
    pores = np.maximum(ss(1.2, 2.2, N(0.018, 0.0010)), 0.8 * ss(1.3, 2.3, N(0.22, 0.0016)))    # short pores, long dark streaks
    blot = N(0.55, 0.06, beta=1.3)
    # drying checks: thin dark splits along the grain
    crack = np.zeros_like(r)
    for _ in range(rng.poisson(p["checks"])):
        cu, cy, L = rng.uniform(0, LU), rng.uniform(-0.085, 0.085), rng.uniform(*p["check_len"])
        d = (U - cu + LU / 2) % LU - LU / 2
        path = cy + 0.006 * drift + 0.0016 * noise((1, w), 0.12 * pu, 1)[0] + 0.0005 * noise((1, w), 0.02 * pu, 1)[0]
        wd = rng.uniform(0.5, 1.0) * p["check_w"] * np.clip(1 - (2 * d / L) ** 2, 0, 1) ** 0.7
        crack = np.maximum(crack, np.clip(1.4 - np.abs(Y - path) / np.maximum(wd, 1e-5), 0, 1) * (wd > 1e-4))
    c = {"late": late, "fibre": fibre, "pores": pores, "blot": blot, "crack": crack, "kcore": kcore, "knots": knots, "Y": Y, "U": U, "N": N, "drift": np.tile(drift, (H, 1))}
    k0 = (H - h) // 2
    return {k: (v[k0:k0 + h] if isinstance(v, np.ndarray) else v) for k, v in c.items()}, (lambda a: a[k0:k0 + h])


def rough(c, h, m, N, p, W):
    """Years of use, inside one board (every noise is the board's own, so nothing runs over a joint): split and gouged grain, broken
    edges packed with dirt, stains with hard rims, trodden-in earth, flecks, scuffs across the grain. `p["rough"]` 0-1."""
    k, Y, U = p["rough"], m["Y"], m["U"]
    a, feet = np.abs(Y), p.get("feet", 0.0)
    # furrows: soft wood gone between the hard rings, 2-4 mm wide
    some = ss(-0.9, 1.2, N(0.30, 0.03))
    fur = ss(0.95, 1.9, 0.9 * N(0.22, 0.0024) + 0.35 * N(0.05, 0.0014)) * some
    ridge = ss(0.9, 2.1, 0.9 * N(0.16, 0.0021) + 0.4 * N(0.035, 0.0012))
    c = c * (1 - 0.50 * k * fur)[..., None] * (1 + 0.17 * k * ridge)[..., None]
    h = h - 0.0011 * k * fur + 0.0004 * k * ridge
    # stains: fat, water, ale; their rims follow the grain
    s = 0.62 * N(0.16, 0.026) + 0.42 * N(0.05, 0.009) + 0.30 * N(0.03, 0.0018)
    st = ss(0.55, 1.05, s) * (0.55 + 0.45 * ss(1.6, 0.9, s))
    c = lerp(c, c * np.array([0.60, 0.565, 0.53]), (k * p.get("stains", 0.8) * st)[..., None])
    old = ss(0.5, 1.3, 0.8 * N(0.22, 0.03) + 0.4 * N(0.04, 0.0025))        # greyed, washed patches
    g = c.mean(-1, keepdims=True); c = lerp(c, g * np.array([1.13, 1.12, 1.09]), (0.55 * k * old * (1 - st))[..., None])
    if feet:                                                               # earth trodden in: a film, thick in the furrows
        f = 0.60 * N(0.24, 0.035) + 0.40 * N(0.045, 0.010) + 0.35 * N(0.02, 0.0016) + 0.9 * fur
        film = ss(-0.1, 1.5, f) * feet
        c = lerp(c, col(*p["earth"]) * (1 + 0.10 * N(0.006, 0.004))[..., None], (0.62 * film)[..., None])
    # flecks and pits
    pit = (ss(2.0, 3.0, N(0.0035, 0.0018)) + 0.9 * ss(1.7, 2.6, N(0.028, 0.0019))) * ss(0.0, 1.6, N(0.14, 0.035)) + 0.7 * ss(2.6, 3.2, N(0.007, 0.004))
    c = c * (1 - 0.42 * k * np.clip(pit, 0, 1))[..., None]; h = h - 0.0006 * k * np.clip(pit, 0, 1)
    # edges: broken line, slivers gone along it, dirt packed beside the joint
    line = a + 0.0030 * N(0.035, 0.0040) + 0.0026 * N(0.16, 0.012) + 0.0012 * N(0.008, 0.0016)
    sliver = ss(0.85, 1.7, N(0.07, 0.0026) + 0.4 * N(0.018, 0.0016)) * ss(0.066, 0.088, a)
    pack = np.clip(ss(0.0875, 0.0955, line) + 0.8 * sliver, 0, 1)
    damp = ss(0.060, 0.092, line + 0.006 * N(0.10, 0.008)) * (0.6 + 0.3 * N(0.05, 0.003))        # dirt washed in from the joint, soft
    c = c * (1 - 0.38 * k * np.clip(damp, 0, 1))[..., None]
    c = lerp(c, col(*p["joint"]), (np.clip((0.50 + 0.40 * k) * pack, 0, 0.93))[..., None])
    h = h - 0.0022 * k * pack
    for _ in range(int(p.get("scuffs", 0))):                               # dragged feet, boots, barrels: thin pale scores at any angle
        cu, cy, an, L = rng.uniform(0, 4), rng.uniform(-0.09, 0.09), rng.uniform(0.15, math.pi - 0.15), rng.uniform(0.02, 0.09)
        x0 = int((cu - L) / 4 * W); ix = np.arange(x0, x0 + int(2 * L / 4 * W)) % W
        d = (U[:, ix] - cu + 2) % 4 - 2; y = Y[:, ix] - cy
        q, r = -d * math.sin(an) + y * math.cos(an), d * math.cos(an) + y * math.sin(an)
        z = ss(0.0014, 0.0003, np.abs(q + rng.uniform(-0.6, 0.6) * r * r)) * ss(L / 2, L / 3, np.abs(r)) * rng.uniform(0.10, 0.45)
        c[:, ix] *= (1 + (0.35 if rng.random() < 0.6 else -0.40) * z)[..., None]; h[:, ix] -= 0.0003 * z
    return c, h


def wood(name, out, p):
    W, Hh = p.get("size", (2048, 2048)); crisp = p.get("crisp", 0)
    img = np.zeros((Hh, W, 3), np.float32); hgt = np.zeros((Hh, W), np.float32); smo = np.zeros((Hh, W), np.float32)
    tones = np.linspace(-1, 1, ROWS); rng.shuffle(tones)
    k = int(np.argmax(tones)); tones[0], tones[k] = tones[k], tones[0]     # V row 9 is the palest: the kit's rubbed edges use it
    hues = np.linspace(-1, 1, ROWS); rng.shuffle(hues)
    b = [round(i * Hh / ROWS) for i in range(ROWS + 1)]
    for row in range(ROWS):
        a0, a1 = b[row], b[row + 1]
        m, cut = plank(a1 - a0, W, p, row)
        N = lambda *a, **k: cut(m["N"](*a, **k))
        Y, U = m["Y"], m["U"]
        t = np.full(Y.shape, 0.5)
        t -= p["late"] * m["late"]
        t += p["fibre"] * m["fibre"]
        t -= p["pores"] * m["pores"]
        t += p["blot"] * m["blot"]
        t += p["tone"] * tones[row]
        c = lerp(col(*p["dark"]), col(*p["light"]), np.clip(t, -0.25, 1.35)[..., None])
        # crisp sets (whole walls, floors, roofs): what is soft and larger than a fibre differs per board, never inside one
        warm = p["hue"] * (hues[row] + (0.12 * N(0.25, 0.004) if crisp else 0.6 * N(0.7, 0.05, beta=1.2)))
        c = c * (1 + warm[..., None] * np.array([1.0, 0.1, -1.1]))
        if crisp: grey = np.clip(rng.uniform(0.15, 0.95) + 0.16 * N(0.30, 0.0030), 0, 1) * p["weather"]
        else: grey = np.clip(0.5 + 0.45 * N(0.6, 0.05, beta=1.1), 0, 1) * p["weather"]     # silvered patches
        lum = c.mean(-1, keepdims=True)
        c = lerp(c, lum * np.array([1.0, 0.985, 0.955]) * p.get("silver", 1.05), grey[..., None])
        if crisp:                                                         # weathered grain: hair-thin dark lines, raised pale fibres
            hh = Y.shape[0]; run = (0.010 * m["drift"][0] + 0.0035 * noise((1, W), 0.35 * W / 4.0, 1)[0] + 0.0012 * noise((1, W), 0.09 * W / 4.0, 1)[0]) * hh / 0.2
            def along(a):                                                 # the lines wander with the grain instead of ruling the board
                y = np.arange(hh)[:, None] + run[None]; f = np.floor(y).astype(int); t_ = y - f; q = np.arange(W)[None]
                f = np.abs((f + hh) % (2 * hh) - hh) % hh
                return a[f, q] * (1 - t_) + a[(f + 1) % hh, q] * t_
            some = ss(-0.6, 1.4, N(0.35, 0.018))                           # more of them on some strips of the board than on others
            line = np.maximum(ss(1.25, 2.1, along(N(0.07, 0.0011))), 0.9 * ss(1.35, 2.3, along(N(0.20, 0.0015)))) * (0.25 + 0.75 * some)
            pale = ss(0.9, 2.2, along(N(0.06, 0.0012)))
            c *= (1 - p.get("stain", 0) * line)[..., None]; c *= (1 + 0.13 * crisp * pale)[..., None]
        else:
            stain = ss(0.1, 2.4, 0.75 * N(0.9, 0.012) + 0.65 * N(0.45, 0.05, beta=1.1) + 0.25 * m["fibre"]) * p.get("stain", 0)
            c *= (1 - stain)[..., None]
        c = lerp(c, col(*p["knot"]), (m["kcore"] * 0.75)[..., None]); c *= (1 - 0.16 * m["knots"] * (1 - m["kcore"]))[..., None]
        c *= (1 - p["check_dark"] * m["crack"])[..., None]
        h = -0.00022 * p["relief"] * m["late"] + 0.00010 * p["relief"] * m["fibre"] - 0.00012 * p["relief"] * m["pores"] - 0.0016 * m["crack"] + 0.0003 * m["kcore"]
        if crisp: h += 0.00030 * crisp * pale - 0.00045 * crisp * line
        # the edge of the row: rounded over and dirty (a board covers 0.15-0.2 m of it)
        e = np.abs(Y) + 0.0035 * N(0.10, 0.006)
        edge = ss(p["edge0"], 0.103, e) ** 1.4
        dirt = np.clip(edge * p["edge"] * ((0.75 + 0.8 * line + 0.35 * N(0.05, 0.0012)) if crisp else (1 + 0.45 * N(0.07, 0.004) + 0.3 * m["pores"])), 0, 0.85)
        c = lerp(c, col(*p["dirt"]) , dirt[..., None])
        h -= 0.0012 * ss(0.088, 0.1, np.abs(Y))
        if p.get("wear"):                                                 # feet: the crown of the board is rubbed pale and flat
            wear = np.clip(ss(0.085, 0.03, e) * ((rng.uniform(0.45, 1.0) + 0.22 * N(0.20, 0.0026)) if crisp else (0.62 + 0.5 * N(0.45, 0.05, beta=1.0))), 0, 1) * p["wear"]
            if crisp: wear = wear * (1 - 0.7 * line)
            c = lerp(c, col(*p["worn"]) * (0.93 + 0.06 * m["fibre"][..., None] - 0.10 * m["late"][..., None]), wear[..., None] * (1 - 0.85 * m["crack"][..., None]))
            h = h * (1 - 0.45 * wear) - 0.0008 * wear
            smo[a0:a1] += 0.07 * wear
            gr = (ss(0.7, 2.2, N(0.22, 0.0020)) if crisp else ss(-0.2, 2.6, N(0.30, 0.03, beta=1.2) + 0.35 * m["fibre"])) * p.get("grime", 0)          # trodden-in dirt follows the grain
            c = lerp(c, col(*p["dirt"]), np.clip(gr, 0, 0.5)[..., None])
        if p.get("rough"):
            c, h = rough(c, h, m, N, p, W)
        if p.get("adze"):
            h += 0.0011 * p["adze"] * N(0.10, 0.07); c *= (1 + 0.035 * p["adze"] * N(0.10, 0.07))[..., None]
        for _ in range(p.get("nails", 0) and rng.poisson(p["nails"])):    # a pair of nails where the board crosses a rail
            nu = rng.uniform(0, 4.0)
            for s in (-1, 1):
                ny = s * rng.uniform(0.038, 0.052); dn = (U - nu - rng.uniform(-0.008, 0.008) + 2) % 4 - 2
                d = np.hypot(dn, Y - ny); R = rng.uniform(0.0038, 0.0055)
                run = np.exp(-((Y - ny) / (0.0045 + 0.02 * np.abs(dn))) ** 2) * np.exp(-np.abs(dn) / 0.055) * (0.8 + 0.2 * m["fibre"])
                c = lerp(c, col(46, 36, 30), np.clip(run * 0.55, 0, 1)[..., None]); c = lerp(c, col(52, 47, 44), ss(R, R * 0.7, d)[..., None])
                h += 0.0012 * ss(R, R * 0.6, d) - 0.0008 * np.exp(-((d - R * 1.25) / 0.0016) ** 2)
        if p.get("cuts"):                                                  # knife cuts and mug rings of a table
            for _ in range(rng.poisson(p["cuts"])):
                cu, cy, an, L = rng.uniform(0, 4), rng.uniform(-0.09, 0.09), rng.normal(math.pi / 2, 0.5), rng.uniform(0.02, 0.09)
                d = (U - cu + 2) % 4 - 2; s = d * math.cos(an) + (Y - cy) * math.sin(an); q = -d * math.sin(an) + (Y - cy) * math.cos(an)
                k = ss(0.0012, 0.0003, np.abs(q + 0.03 * s * s)) * (np.abs(s) < L / 2)
                c *= (1 - 0.30 * k)[..., None]; h -= 0.0004 * k
            for _ in range(rng.poisson(1.6)):
                cu, cy, R = rng.uniform(0, 4), rng.uniform(-0.1, 0.1), rng.uniform(0.032, 0.042)
                d = np.hypot((U - cu + 2) % 4 - 2, Y - cy)
                c *= (1 - 0.17 * np.exp(-((d - R) / 0.0028) ** 2) * np.clip(0.6 + 0.6 * N(0.05, 0.03), 0, 1))[..., None]
        img[a0:a1] = c; hgt[a0:a1] = h
        smo[a0:a1] += p["smooth"] + 0.03 * np.clip(m["blot"], -2, 2) - 0.06 * m["crack"] - 0.05 * dirt
    if crisp:                                                              # one channel at a time: these are large
        for k in range(3): img[..., k] += 0.7 * (img[..., k] - gaussian_filter(img[..., k], (0.9, 1.6)).astype(np.float32))
    save(name, img, hgt, 4.0 / W, 2.0 / Hh, np.clip(smo, 0.02, 0.6), bump=p["bump"], out=out)


BASE = dict(pith=(0.02, 0.22), knots=1.3, ring=0.0075, checks=5, check_len=(0.15, 0.7), check_w=0.0011, late=0.30, fibre=0.085, pores=0.20,
            blot=0.07, tone=0.14, hue=0.02, weather=0.5, check_dark=0.6, relief=1.0, edge0=0.066, edge=0.5, bump=1.0, smooth=0.12, knot=(58, 46, 36))
WOODS = {
    # calm walls: greyed brown, faint grain, nail pairs
    "WallBoards": dict(BASE, dark=(84, 72, 59), light=(139, 124, 105), dirt=(60, 52, 45), late=0.30, fibre=0.075, blot=0.015, tone=0.26, stain=0.34, crisp=1.0, size=(4096, 2048),
                      hue=0.045, weather=0.45, nails=2.0, edge=0.75, edge0=0.071, relief=1.5, knot=(70, 58, 47), rough=0.85, stains=0.7, joint=(30, 25, 21), scuffs=8),
    # floors: the palest shell wood, worn crown, dirt toward the joints
    "FloorBoards": dict(BASE, dark=(106, 94, 78), light=(162, 147, 125), dirt=(72, 61, 50), worn=(166, 149, 124), wear=0.4, grime=0.30, edge=0.80, edge0=0.074, weather=0.55,
                        tone=0.26, stain=0.34, crisp=1.0, size=(4096, 2048), blot=0.015, relief=1.4, fibre=0.085, late=0.34, nails=1.6, smooth=0.14, checks=8, check_w=0.0016, hue=0.04, rough=1.0, stains=1.0, feet=0.75, earth=(80, 69, 56), joint=(34, 27, 21), scuffs=40),
    # posts, beams, rafters: dark, hewn, long drying checks
    "Timber": dict(BASE, dark=(47, 38, 31), light=(88, 74, 61), dirt=(38, 31, 26), ring=0.006, pith=(0.05, 0.3), checks=9, check_len=(0.4, 1.9), check_w=0.0017, weather=0.35, adze=1.0, stain=0.30, crisp=0.8, blot=0.03,
                   late=0.22, edge=0.25, knots=1.0, tone=0.10, knot=(34, 27, 22), bump=1.1, edge0=0.08, rough=0.6, stains=0.5, joint=(24, 20, 17), scuffs=6),
    # under the roof: brown split shakes, smoke and old drips
    "RoofUnder": dict(BASE, dark=(66, 50, 37), light=(114, 92, 70), dirt=(46, 36, 28), ring=0.0042, pith=(0.18, 0.4), knots=0.5, checks=8, check_w=0.0009, weather=0.12, hue=0.04, tone=0.26, stain=0.32, crisp=0.8,
                      late=0.26, blot=0.02, edge=0.5, knot=(44, 33, 25), edge0=0.074, rough=0.7, stains=0.7, joint=(22, 18, 15)),
    # scrubbed table tops, counters, cutting boards
    "TableTop": dict(BASE, dark=(104, 87, 67), light=(158, 139, 112), dirt=(74, 60, 45), late=0.26, tone=0.15, weather=0.35, silver=1.0, cuts=26, stain=0.20, edge=0.22, edge0=0.07, knots=1.0,
                     checks=5, smooth=0.2, relief=1.5, knot=(98, 76, 54), hue=0.03, rough=0.7, stains=0.9, joint=(58, 45, 33), scuffs=14),
    # oiled oak for furniture
    "FurnitureOak": dict(BASE, dark=(62, 44, 30), light=(118, 88, 61), dirt=(44, 32, 23), late=0.28, tone=0.13, weather=0.0, checks=2, check_w=0.0008, smooth=0.33, edge=0.3, knots=0.8, hue=0.045,
                         knot=(40, 28, 20)),
}


# ------------------------------------------------------------------------------------------------------- stone, plaster
def cells(W, L, n, aspect, warp, pnorm=3.2, k=12):
    """Blocky irregular cells on a periodic square: nearest id, edge distance (metres), local offset."""
    g = int(round(math.sqrt(n))); s = L / g
    pts = np.array([((i + rng.uniform(-0.42, 0.42) + (0.5 if j % 2 else 0)) * s % L, (j + rng.uniform(-0.42, 0.42)) * s) for j in range(g) for i in range(g)])
    keep = rng.random(len(pts)) > 0.14; pts = pts[keep]; m = len(pts)
    ang = rng.normal(0, 0.16, m) + rng.integers(0, 2, m) * math.pi / 2
    asp = rng.uniform(*aspect, m); siz = rng.uniform(0.78, 1.32, m)
    px = W / L; x = (np.arange(W) + 0.5) / W * L; X, Y = np.meshgrid(x, x)
    dx = warp * (0.7 * noise((W, W), 0.05 * px, 0.05 * px) + 0.35 * noise((W, W), 0.014 * px, 0.014 * px))
    dy = warp * (0.7 * noise((W, W), 0.05 * px, 0.05 * px) + 0.35 * noise((W, W), 0.014 * px, 0.014 * px))
    f1 = np.full((W, W), 9.0); f2 = np.full((W, W), 9.0); best = np.zeros((W, W), int); loc = np.zeros((W, W, 2))
    r = int(min(W // 2, (s * 2.3 + 3 * warp) * px))
    for q in range(m):                                  # each cell only looks at the window it can reach
        ix = (np.arange(-r, r) + int(pts[q, 0] * px)) % W; iy = (np.arange(-r, r) + int(pts[q, 1] * px)) % W; g_ = np.ix_(iy, ix)
        a0 = (X[g_] + dx[g_] - pts[q, 0] + L / 2) % L - L / 2; b0 = (Y[g_] + dy[g_] - pts[q, 1] + L / 2) % L - L / 2
        ca, sa = math.cos(ang[q]), math.sin(ang[q])
        a = (a0 * ca + b0 * sa) / asp[q] / siz[q]; b = (-a0 * sa + b0 * ca) * asp[q] / siz[q]
        dist = (np.abs(a) ** pnorm + np.abs(b) ** pnorm) ** (1 / pnorm)
        o1, o2 = f1[g_], f2[g_]; c = dist < o1
        f2[g_] = np.where(c, o1, np.minimum(o2, dist)); f1[g_] = np.minimum(o1, dist)
        best[g_] = np.where(c, q, best[g_]); loc[g_] = np.where(c[..., None], np.stack([a0, b0], -1), loc[g_])
    return best, (f2 - f1) * 0.5, loc, m


def courses(W, L, joint, hmin=0.12, hmax=0.22, wmin=0.25, wmax=0.45):
    """Rubble brought to rough courses on a periodic square. Id, signed distance to the joint (metres, > 0 on the stone),
    local offset, count. Rows hmin-hmax high, stones wmin-wmax wide, joints broken from row to row."""
    px = W / L; x = (np.arange(W) + 0.5) / W * L; X, Y = np.meshgrid(x, x)
    N1 = lambda a: noise((1, W), a * px, 1)[0]
    N2 = lambda a: noise((W, W), a * px, a * px)
    WX = X + 0.0062 * N2(0.055) + 0.0018 * N2(0.013); WY = Y + 0.0058 * N2(0.06) + 0.0018 * N2(0.013)

    def split(lo, hi):                                   # random parts of L between lo and hi
        n = int(round(L / ((lo + hi) / 2)))
        while True:
            v = rng.uniform(lo, hi, n); v *= L / v.sum()
            if v.min() >= lo * 0.97 and v.max() <= hi * 1.03: return v
    hs = split(hmin, hmax); ys = np.r_[0, np.cumsum(hs)]; R = len(hs)
    wob = [0.013 * N1(0.45) + 0.007 * N1(0.14) for _ in range(R)]; wob.append(wob[0])
    e = np.full((W, W), -1.0); cid = np.zeros((W, W), int); loc = np.zeros((W, W, 2)); m = 0; prev = None
    for r in range(R):
        best = None
        for _ in range(80):                              # the row whose joints fall farthest from those below
            v = split(wmin, wmax); q = (rng.uniform(0, L) + np.r_[0, np.cumsum(v)[:-1]]) % L
            k = 1 if prev is None else np.abs((q[:, None] - prev[None] + L / 2) % L - L / 2).min()
            if best is None or k > best[0]: best = (k, v, q)
        _, v, q = best; prev = q
        yc = (ys[r] + ys[r + 1]) / 2
        dy = (WY - yc + L / 2) % L - L / 2
        lo, hi = dy + hs[r] / 2 - wob[r][None], hs[r] / 2 - dy + wob[r + 1][None]           # distance above the bed, below the next
        tilt = rng.uniform(-0.30, 0.30, len(q))
        for i in range(len(q)):
            d = (WX - q[i] - v[i] / 2 + L / 2) % L - L / 2
            a = np.minimum(d + v[i] / 2 - tilt[i] * dy, v[i] / 2 - d + tilt[(i + 1) % len(q)] * dy)
            bands = [(lo, hi)]
            if hs[r] > 0.185 and rng.random() < 0.22:                                       # two thinner stones in a high course
                t = hs[r] * rng.uniform(0.42, 0.58) + rng.uniform(-0.04, 0.04) * d; bands = [(lo, t - lo), (lo - t, hi)]
            for l_, h_ in bands:
                b = np.minimum(l_ - rng.uniform(0, 0.004), h_ - rng.uniform(0, 0.004)); rad = rng.uniform(0.010, 0.034)
                f = np.where((a < rad) & (b < rad), rad - np.hypot(rad - a, rad - b), np.minimum(a, b)) - joint
                k = f > e
                e = np.where(k, f, e); cid = np.where(k, m, cid); loc = np.where(k[..., None], np.stack([d, dy], -1), loc); m += 1
    return cid, e, loc, m


def fieldstone(name, out, W=2048, L=2.0, soot=0.0):
    """Coursed rubble: stones 25-45 cm wide, 12-22 cm high, thin recessed joints close to the stone's own value."""
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    cid, e, loc, m = courses(W, L, 0.0014 + 0.0013 * N(0.06))
    ox, oy = rng.integers(0, W, m)[cid], rng.integers(0, W, m)[cid]; iy, ix = np.mgrid[0:W, 0:W]
    own = lambda a: a[(iy + oy) % W, (ix + ox) % W]        # every stone its own piece of the noise: nothing runs across a joint
    body = ss(0.0, 0.0045, e)                              # 0 in the mortar, 1 on the stone
    tone = rng.normal(0, 1, m).clip(-1.6, 1.6)[cid]; hue = rng.uniform(-1, 1, m)[cid]
    tilt = rng.normal(0, 0.045, (m, 2))[cid]
    big, mid, fine = own(N(0.07, beta=1.3)), own(N(0.018, beta=1.0)), N(0.0032, beta=0.8)
    bed = own(noise((W, W), 0.10 * px, 0.009 * px))         # the stone splits along its bed
    grain = 0.5 + 0.085 * tone + 0.07 * big + 0.08 * mid + 0.045 * bed + 0.085 * fine
    c = lerp(col(84, 83, 80), col(150, 147, 139), np.clip(grain, -0.1, 1.1)[..., None])
    c *= 1 + (0.012 * hue + 0.008 * big)[..., None] * np.array([1, 0.25, -0.9])
    face = np.abs(own(N(0.045, beta=1.1))); ridge = ss(0.13, 0.0, face)           # broken faces meet in low ridges
    pit = ss(1.6, 2.6, N(0.0022)); c *= (1 - 0.18 * pit - 0.11 * ridge)[..., None]; c *= (1 + 0.05 * np.clip(own(N(0.03, beta=1.5)), -2, 2))[..., None]
    c *= (0.84 + 0.16 * ss(0.0, 0.016, e))[..., None]
    mort = lerp(col(78, 75, 70), col(108, 104, 96), np.clip(0.5 + 0.22 * N(0.012, beta=1) + 0.14 * fine, 0, 1)[..., None])
    mort *= (0.80 + 0.20 * ss(0.0, -0.004, e))[..., None]   # shadow where it meets the stone
    c = lerp(mort, c, body[..., None])
    crown = np.sqrt(np.clip(e / 0.028, 0, 1) * (2 - np.clip(e / 0.028, 0, 1)))    # worn arrises
    h = body * (0.004 + 0.011 * crown + (loc * tilt).sum(-1) + 0.0018 * big + 0.0022 * np.minimum(face, 1.5) + 0.0008 * mid + 0.0006 * bed) + 0.0004 * fine - 0.0008 * pit * body + (1 - body) * 0.0010 * N(0.01)
    if not soot:                                           # the biggest square inside each stone, for single modelled stones
        cs = np.cumsum(np.cumsum(np.pad((body > 0.999).astype(np.int64), ((1, 0), (1, 0))), 0), 1); found = []
        for y in range(80, W - 80, 16):
            for x in range(80, W - 80, 16):
                k = 24
                while k < min(x, y, W - x, W - y) and cs[y + k, x + k] - cs[y - k, x + k] - cs[y + k, x - k] + cs[y - k, x - k] == 4 * k * k: k += 4
                if k > 44: found.append((k - 4, x, y))
        found.sort(reverse=True); kept = []
        for k, x, y in found:
            if all(abs(x - a) > k + b or abs(y - d) > k + b for b, a, d in kept): kept.append((k, x, y))
        json.dump([[round(x / W, 4), round(1 - y / W, 4), round(k / W, 4)] for k, x, y in kept[:14]], open(os.path.join(HERE, "stone_cells.json"), "w"))
    if soot:
        s = np.clip(soot + 0.10 * N(0.3, beta=1.4) + 0.05 * big, 0, 1)[..., None]
        c = lerp(c, col(30, 28, 27) * (0.85 + 0.35 * c / c.mean()), s)
    save(name, c, h, L / W, L / W, 0.10 + 0.05 * np.clip(big, -1, 1) * body, bump=0.6, ao_k=0.35, out=out)


def limewash(name, out, W=2048, L=2.0):
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    big, mid, fine = N(0.35, beta=1.5), N(0.05, beta=1.1), N(0.004, beta=0.8)
    strokes = 0.5 * noise((W, W), 0.10 * px, 0.004 * px) + 0.5 * noise((W, W), 0.004 * px, 0.10 * px)
    cid, e, loc, m = cells(W, L, 26, (0.7, 1.4), 0.05, 2.0)
    fade = ss(0.1, 1.2, N(0.25, beta=1.0)); crack = ss(0.0018, 0.0004, e) * fade
    patch = N(0.12, beta=1.5) + 0.35 * mid + 0.12 * fine; bare = ss(1.62, 1.72, patch)      # wash fallen: the daub shows
    t = np.clip(0.55 + 0.10 * big + 0.07 * mid + 0.018 * strokes + 0.03 * fine, 0, 1)
    c = lerp(col(148, 138, 119), col(193, 184, 165), t[..., None])
    c = lerp(c, col(120, 106, 86), (np.clip(0.5 * N(0.22, beta=1.4) - 0.25, 0, 0.5))[..., None])
    daub = lerp(col(98, 80, 60), col(134, 113, 86), np.clip(0.5 + 0.2 * mid + 0.2 * noise((W, W), 0.02 * px, 0.0015 * px), 0, 1)[..., None])
    c = lerp(c, daub, bare[..., None]); rim = np.exp(-((patch - 1.62) / 0.05) ** 2); c *= (1 - 0.14 * rim * (1 - bare))[..., None]
    c *= (1 - 0.42 * crack * (1 - bare))[..., None]
    h = 0.0035 * big + 0.0012 * mid + 0.00012 * strokes + 0.00012 * fine - 0.0014 * bare - 0.0009 * crack
    save(name, c, h, L / W, L / W, 0.08 + 0 * h, bump=0.9, out=out)


# ------------------------------------------------------------------------------------------------------- cloth, leather, rushes
def cloth(name, out, dark, light, pitch, twill, fuzz, W=1024, L=0.5, blot=0.05, slub=0.3, smooth=0.05):
    n = int(round(L / pitch / 4)) * 4; px = W / L
    x = np.arange(W) / W * n; X, Y = np.meshgrid(x, x)
    X = X + 0.10 * noise((W, W), 0.05 * px, 0.008 * px); Y = Y + 0.10 * noise((W, W), 0.008 * px, 0.05 * px)
    i, j = np.floor(X).astype(int), np.floor(Y).astype(int); fx, fy = X - i - 0.5, Y - j - 0.5
    over = ((i + j) % 4 < 2) if twill else ((i + j) % 2 == 0)
    prof = lambda a, b: np.sqrt(np.clip(1 - (2 * a) ** 2 * 0.95, 0, 1)) * (0.55 + 0.45 * np.cos(b * math.pi * (0.9 if not twill else 0.6)))
    warp, weft = prof(fx, fy), prof(fy, fx)
    top = np.where(over, warp, weft)
    tv = 1 + slub * 0.35 * rng.standard_normal(n)[i % n]; tw = 1 + slub * 0.35 * rng.standard_normal(n)[j % n]
    thr = np.where(over, tv, tw) * (1 + 0.25 * slub * np.where(over, noise((W, W), 0.002 * px, 0.03 * px), noise((W, W), 0.03 * px, 0.002 * px)))
    N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    fz = 0.6 * N(0.0009) + 0.4 * noise((W, W), 0.006 * px, 0.0007 * px); big = N(0.12, beta=1.4)
    t = 0.36 + 0.44 * top * thr + fuzz * 0.12 * fz + blot * 2 * big
    if fuzz > 0.8: t = lerp(t, gaussian_filter(t, 1.6, mode="wrap") + 0.06 * fz, 0.55)
    c = lerp(col(*dark), col(*light), np.clip(t, 0, 1.1)[..., None])
    h = 0.0005 * pitch / 0.002 * top + 0.00008 * fuzz * fz + 0.0006 * big
    save(name, c, h, L / W, L / W, smooth + 0 * h, bump=0.8, ao_k=0.5, out=out)


def leather(name, out, W=1024, L=0.5):
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    _, e, _, _ = cells(W, L, 5200, (0.8, 1.25), 0.0012, 2.0)
    big, mid = N(0.10, beta=1.4), N(0.02, beta=1.0); grain = ss(0.0, 0.0011, e)
    crease = ss(0.93, 0.995, 1 - np.abs(N(0.05, beta=1.1)) * 0.16) * ss(0.0, 1.0, N(0.12))
    t = 0.42 + 0.14 * big + 0.08 * mid + 0.16 * (grain - 0.6) + 0.03 * N(0.001)
    c = lerp(col(56, 40, 29), col(118, 88, 62), np.clip(t, 0, 1)[..., None]); c = lerp(c, col(142, 113, 84), (0.35 * ss(0.8, 2.0, mid + 0.6 * big))[..., None])
    c *= (1 - 0.10 * crease)[..., None]
    h = 0.00025 * grain + 0.0004 * big - 0.0001 * crease
    save(name, c, h, L / W, L / W, 0.30 + 0.05 * big - 0.04 * crease, bump=0.9, out=out)


def matting(name, out, W=1024, L=1.0):
    """Rushes woven over and under in bands of six, 1 m of mat."""
    n = 28; x = np.arange(W) / W * n; X, Y = np.meshgrid(x, x); px = W / L
    X = X + 0.09 * noise((W, W), 0.15 * px, 0.03 * px); Y = Y + 0.09 * noise((W, W), 0.03 * px, 0.15 * px)
    i, j = np.floor(X).astype(int), np.floor(Y).astype(int); fx, fy = X - i, Y - j
    over = (i + j) % 2 == 0; S = 6
    a = np.where(over, fx, fy); b = np.where(over, fy, fx)                    # across / along the band on top
    sid = np.floor(a * S).astype(int); fa = a * S - sid - 0.5
    key = (np.where(over, i, j + 97) * 13 + sid) % 997; lut = rng.standard_normal(997)
    rush = np.sqrt(np.clip(1 - (2 * fa) ** 2, 0, 1)); arch = np.sin(np.clip(b, 0, 1) * math.pi) ** 0.6
    fib = np.where(over, noise((W, W), 0.0015 * px, 0.05 * px), noise((W, W), 0.05 * px, 0.0015 * px)); big = noise((W, W), 0.25 * px, 0.25 * px, beta=1.3)
    t = 0.52 + 0.13 * lut[key] + 0.07 * fib + 0.09 * big
    c = lerp(col(104, 86, 56), col(172, 151, 108), np.clip(t, 0, 1)[..., None])
    c *= (0.42 + 0.58 * np.clip(rush * 0.75 + 0.25, 0, 1) * (0.35 + 0.65 * arch))[..., None]
    c = lerp(c, col(84, 72, 56), (0.35 * ss(0.4, 1.8, big))[..., None])
    h = 0.0035 * arch + 0.0012 * rush + 0.0001 * fib
    save(name, c, h, L / W, L / W, 0.14 + 0 * h, bump=0.8, ao_k=0.4, out=out)


# ------------------------------------------------------------------------------------------------------- iron, clay, bread
def iron(name, out, W=1024, L=1.0):
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    _, e, _, _ = cells(W, L, 900, (0.8, 1.2), 0.006, 2.0)
    ham = ss(0, 0.016, e); big, mid, fine = N(0.12, beta=1.4), N(0.02, beta=1.1), N(0.002, beta=0.7)
    rust = ss(0.75, 1.9, 0.7 * big + 0.7 * mid + 0.25 * fine)
    c = lerp(col(50, 49, 49), col(92, 89, 85), np.clip(0.42 + 0.12 * mid + 0.16 * (ham - .5) + 0.05 * fine, 0, 1)[..., None])
    c = lerp(c, lerp(col(74, 48, 34), col(112, 73, 48), np.clip(0.5 + 0.2 * fine, 0, 1)[..., None]), (rust * 0.8)[..., None])
    h = 0.0011 * ham + 0.0002 * mid + 0.0001 * fine + 0.0003 * rust
    save(name, c, h, L / W, L / W, 0.36 - 0.26 * rust + 0.03 * mid, metal=0.72 * (1 - rust), bump=0.5, out=out)


def clay(name, out, W=1024, L=0.5):
    """Thrown earthenware: turning lines run along U. U goes round the pot."""
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    turn = noise((W, W), 0.9 * px, 0.0025 * px); big, mid, fine = N(0.08, beta=1.4), N(0.012, beta=1.0), N(0.0012, beta=0.6)
    fire = ss(0.3, 2.0, big + 0.3 * mid)
    c = lerp(col(112, 77, 55), col(164, 121, 89), np.clip(0.5 + 0.09 * turn + 0.10 * mid + 0.05 * fine, 0, 1)[..., None])
    c = lerp(c, col(74, 58, 48), (0.55 * fire)[..., None]); pit = ss(1.9, 2.7, N(0.0018)); c *= (1 - 0.35 * pit)[..., None]
    h = 0.0003 * turn + 0.0002 * mid - 0.0003 * pit
    save(name, c, h, L / W, L / W, 0.16 + 0.05 * mid, bump=0.9, out=out)


def rope(name, out, W=256, L=0.1):
    """Three laid strands; U along the rope (1 UV unit = 1 m, tiling 10), V once round it."""
    x, y = np.meshgrid(np.arange(W) / W, np.arange(W) / W); f = (x * 3 + y * 3) % 1; f = np.abs(f - 0.5) * 2; round_ = np.sqrt(np.clip(1 - f ** 2, 0, 1))
    fib = np.sin((x * 3 - y * 9) * 2 * math.pi * 4) * 0.5 + 0.5; n = noise((W, W), 30, 30, beta=1.2)
    c = lerp(col(74, 61, 45), col(158, 139, 107), np.clip(0.15 + 0.6 * round_ + 0.14 * fib + 0.08 * n, 0, 1)[..., None])
    save(name, c, 0.0018 * round_ + 0.0003 * fib, L / W, 0.09 / W, 0.08 + 0 * x, bump=0.7, ao_k=0.3, out=out)


def bread(name, out, W=512, L=0.25):
    """Left half (u < 0.5): crust. Right half: crumb."""
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    big, mid, fine = N(0.03, beta=1.3), N(0.006, beta=1.0), N(0.0012)
    crust = lerp(col(98, 62, 34), col(168, 118, 70), np.clip(0.45 + 0.17 * big + 0.12 * mid + 0.05 * fine, 0, 1)[..., None])
    flour = ss(0.6, 1.8, mid + 0.7 * fine); crust = lerp(crust, col(196, 180, 152), (0.4 * flour)[..., None])
    hole = np.maximum(ss(1.2, 1.7, N(0.0035)), 0.7 * ss(1.4, 1.9, N(0.0016)))
    crumb = lerp(col(166, 139, 101), col(205, 184, 148), np.clip(0.55 + 0.12 * mid + 0.06 * fine, 0, 1)[..., None]); crumb = lerp(crumb, col(122, 94, 62), (0.75 * hole)[..., None])
    s = (np.arange(W) < W // 2)[None, :]
    save(name, np.where(s[..., None], crust, crumb), np.where(s, 0.0008 * mid + 0.0002 * fine, -0.0015 * hole + 0.0001 * fine), L / W, L / W, np.where(s, 0.2, 0.05) + 0 * mid, bump=0.8, out=out)


# ------------------------------------------------------------------------------------------------------- overlays (alpha)
def overlay(name, out, kind, W=1024):
    """Marks laid as a quad over a finished surface (alpha blend, no tiling)."""
    y, x = np.mgrid[0:W, 0:W] / (W - 1.0); N = lambda a, **k: noise((W, W), a * W, a * W, **k); r = np.random.default_rng(5)
    if kind == "soot":            # rises from the bottom middle: the wall over a hearth's mouth
        wd = 0.36 - 0.12 * (1 - y); a = np.exp(-((x - 0.5) / wd) ** 2 * 1.6) * ss(0.0, 0.75, y + 0.05 * N(0.1, beta=1.2)); a *= 0.78 + 0.16 * N(0.08, beta=1.3) + 0.08 * noise((W, W), 6, 90)
        a *= ss(0, 0.10, x) * ss(1, 0.90, x); c = np.broadcast_to(col(24, 22, 21), (W, W, 3)) * (1 + 0.15 * N(0.02)[..., None]); a = a * 0.78
    elif kind == "mud":           # carried in from a door at the bottom edge: clods and boot smears, thinning out into flecks
        big, mid, fine, tiny = N(0.13, beta=1.1), N(0.035, beta=0.9), N(0.011), N(0.0035)
        drag = noise((W, W), 0.012 * W, 0.07 * W)
        lane = np.exp(-((x - 0.5 - 0.045 * np.sin(y * 7.0)) / 0.36) ** 2) * ss(-0.10, 0.75, y)
        f = 1.35 * lane - 0.86 + 0.40 * big + 0.30 * mid + 0.15 * fine + 0.12 * drag
        rim = ss(0, 0.16, x) * ss(1, 0.84, x) * ss(0.0, 0.16, y); f = f - 0.9 * (1 - rim)
        film = ss(-0.10, 0.45, f) * (0.72 + 0.12 * drag + 0.06 * tiny); clod = ss(0.20, 0.34, f + 0.10 * fine + 0.07 * tiny)
        fleck = ss(1.9, 2.4, fine + 0.35 * tiny) * ss(-0.75, 0.05, f) * rim
        a = np.clip(np.maximum(np.maximum(film, 0.93 * clod), 0.85 * fleck), 0, 0.95)
        rel = gaussian_filter(0.5 * fine + 0.5 * tiny + 1.2 * clod, 1.2); shade = np.roll(rel, 2, 0) - np.roll(rel, -2, 0)     # lit from the door
        c = lerp(col(66, 51, 34), col(43, 32, 21), clod[..., None]) * (1 + 0.10 * mid + 0.09 * fine + 0.10 * tiny + 0.22 * shade)[..., None]
        crack = ss(0.10, 0.02, np.abs(N(0.022, beta=0.7))) * clod; c = c * (1 - 0.30 * crack)[..., None]
        dry = ss(0.7, 1.7, mid + 0.4 * fine) * (1 - 0.5 * clod); c = lerp(c, col(84, 70, 52), (0.35 * dry)[..., None])
    else:                         # the way everyone takes: earth trodden into the boards, broken up, rubbed through in its middle; tiles along V
        M = lambda u, v, **k: noise((W, W), u * W, v * W, **k)
        big, mid, fine, grain = M(0.10, 0.07, beta=1.1), M(0.030, 0.022, beta=0.9), M(0.009, 0.007), M(0.0035, 0.0028)
        wander = 0.035 * noise((1, W), 0.22 * W, 1)[0][:, None]
        f = 1.05 * np.exp(-((x - 0.5 + wander) / 0.33) ** 2) - 0.62 + 0.27 * big + 0.23 * mid + 0.10 * fine
        rim = ss(0.0, 0.16, x) * ss(1.0, 0.84, x); f = f - 0.8 * (1 - rim)
        film = ss(-0.15, 0.55, f) * (0.58 + 0.07 * fine + 0.05 * grain); spot = ss(0.34, 0.50, f + 0.09 * fine + 0.06 * grain)
        fleck = ss(2.0, 2.5, fine + 0.3 * grain) * ss(-0.6, 0.0, f) * rim
        a = np.clip(np.maximum(np.maximum(film, 0.78 * spot), 0.7 * fleck), 0, 0.85)
        c = lerp(col(66, 52, 36), col(46, 35, 24), spot[..., None]) * (1 + 0.10 * mid + 0.08 * fine + 0.08 * grain)[..., None]
        rub = ss(0.8, 1.9, M(0.045, 0.10, beta=0.8)); c = lerp(c, col(92, 80, 64), (0.35 * rub * (1 - spot))[..., None])
    im = np.dstack([np.clip(c, 0, 1), np.clip(a, 0, 1)])
    Image.fromarray((im * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(out, f"T_Int_Mark{name}_BaseColor.png"), optimize=True); print("Mark" + name, flush=True)


def embers(name, out, W=512, L=0.5):
    """Coals in a hearth: ash-grey lumps, glowing in the cracks. BaseColor + Emission."""
    px = W / L; N = lambda a, **k: noise((W, W), a * px, a * px, **k)
    _, e, _, _ = cells(W, L, 220, (0.7, 1.4), 0.006, 2.6); big, mid, fine = N(0.12, beta=1.3), N(0.012, beta=1), N(0.002)
    body = ss(0.0, 0.007, e); ash = ss(0.0, 1.5, mid + 0.5 * big)
    c = lerp(col(34, 30, 28), col(128, 121, 113), (ash * 0.75 * body)[..., None]) * (1 + 0.08 * fine)[..., None]
    heat = np.clip((1 - ss(0.001, 0.010, e)) * (0.65 + 0.45 * big) + 0.35 * ss(0.6, 1.8, -mid) * body, 0, 1)
    em = np.stack([heat ** 0.8, heat ** 1.9 * 0.42, heat ** 4 * 0.10], -1)
    save(name, c, 0.006 * body + 0.0006 * mid, L / W, L / W, 0.05 + 0 * mid, bump=0.6, out=out)
    Image.fromarray((np.clip(em, 0, 1) * 255).astype(np.uint8), "RGB").save(os.path.join(out, f"T_Int_{name}_Emission.png"))


JOBS = {n: (lambda out, n=n: wood(n, out, WOODS[n])) for n in WOODS}
JOBS.update({
    "FieldStone": lambda out: fieldstone("FieldStone", out), "SootStone": lambda out: fieldstone("SootStone", out, 1024, 2.0, 0.55), "Limewash": lambda out: limewash("Limewash", out),
    "Rope": lambda out: rope("Rope", out), "Linen": lambda out: cloth("Linen", out, (120, 111, 95), (202, 193, 174), 0.0026, False, 0.4), "Wool": lambda out: cloth("Wool", out, (96, 92, 86), (178, 172, 162), 0.0042, True, 1.0, slub=0.2, smooth=0.02),
    "Leather": lambda out: leather("Leather", out), "StrawMat": lambda out: matting("StrawMat", out), "Iron": lambda out: iron("Iron", out), "Clay": lambda out: clay("Clay", out), "Bread": lambda out: bread("Bread", out), "Embers": lambda out: embers("Embers", out),
    "Soot": lambda out: overlay("Soot", out, "soot"), "Mud": lambda out: overlay("Mud", out, "mud"), "Lane": lambda out: overlay("Lane", out, "lane")})

if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("--out", default=os.path.join(os.path.dirname(HERE), "textures")); ap.add_argument("--only")
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True)
    for k, n in enumerate(JOBS):
        if a.only and n not in a.only.split(","): continue
        rng = np.random.default_rng(1000 + k); JOBS[n](a.out)
