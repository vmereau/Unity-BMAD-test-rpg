"""Pictures of the planned mountains, no Unity needed: python Tools/World/mountains_view.py OUT.jpg [view number ...]"""
import sys

import numpy as np
from PIL import Image

import mountains as mt

args = sys.argv[1:]
sys.argv = sys.argv[:1] + ["--only", "none"]
import pass_plan as p

H, C, ss = p.NEW, p.C, mt.ss
GX, GZ = np.meshgrid(p.XS, p.ZS)
RING = mt.ring(lambda x, z: p.at(x, z))
VIEWS = [("bridge, west", -598, 112, 60.2, 275, 0, 75), ("road, west", -700, 172, 63.5, 262, 0, 75), ("bend", -850, 153, 74.5, 340, 10, 75), ("V8, the valley", -326, 36, 51.8, 92, 0, 75),
         ("lake, north", 60, 20, 2, 355, 10, 75), ("camp, west", 20, 45, 9, 278, 10, 75), ("above the pass", -520, 0, 190, 300, -14, 70), ("quarry road, east", 100, -60, 14, 60, 10, 75)]


def ray(view, W=960, HH=540):
    name, x, z, y, yaw, pitch, fov = view
    f = W / 2 / np.tan(np.radians(fov / 2))
    off = np.arctan((np.arange(W) - W / 2) / f)
    g = np.gradient(H, C)
    slope = np.degrees(np.arctan(np.hypot(*g)))
    lit = np.clip((-g[1] * .55 - g[0] * .35 + .62) / np.sqrt(1 + g[0] ** 2 + g[1] ** 2), .1, 1.1)
    snow = ss((H - 105 + 30 * mt.noise(GX, GZ, 30, 9)) / 60) * (1 - ss((slope - 42) / 12))
    k = ss((slope - 34) / 14)[..., None]
    col = np.array([.33, .33, .22]) * (1 - k) + np.array([.44, .43, .42]) * k
    col = (col * (1 - snow[..., None]) + np.array([.88, .90, .94]) * snow[..., None]) * (.35 + .8 * lit[..., None])
    near = (GX > -1010) & (GX < -230) & (GZ > -60) & (GZ < 470)
    for w in p.WAYS:
        d = p.along(GX[near], GZ[near], w["points"])[0]
        c = col[near]
        c[d < w["half"]] = [.50, .42, .32]
        col[near] = c
    sky = np.array([.70, .75, .80])
    img = np.linspace(0, 1, HH)[:, None, None] * (sky - [.42, .53, .68]) * 1.3 + np.array([.42, .53, .68])
    img = np.clip(np.repeat(img, W, 1), 0, .85)
    # the far ring first, as points splatted into columns
    P0 = np.array([x, y, z])
    sh = np.tan(np.radians(pitch)) * f
    R = RING
    nx = np.roll(R, -1, 1) - R
    nr = np.concatenate([R[1:] - R[:-1], R[-1:] - R[-2:-1]])
    N = np.cross(nr, nx)
    N /= np.linalg.norm(N, axis=2, keepdims=True) + 1e-9
    N *= np.sign(N[..., 1:2])
    for i in range(R.shape[0] - 2, -1, -1):
        q = R[i:i + 2]
        for jn in range(R.shape[1]):
            j2 = (jn + 1) % R.shape[1]
            v = np.stack([q[0, jn], q[0, j2], q[1, j2], q[1, jn]]) - P0
            a, b = np.arctan2(v[:, 0], v[:, 2]) - np.radians(yaw), np.hypot(v[:, 0], v[:, 2])
            a = (a + np.pi) % (2 * np.pi) - np.pi
            if np.abs(a).max() > 1.2:
                continue
            sx, sy = W / 2 + f * np.tan(a), HH / 2 + sh - f * v[:, 1] / (b * np.cos(a))
            x0, x1 = int(max(sx.min(), 0)), int(min(sx.max() + 1, W))
            if x1 <= x0:
                continue
            y0, y1 = int(np.clip(sy.min(), 0, HH)), int(np.clip(sy.max(), 0, HH))
            n = N[i, jn]
            s = ss((n[1] - .45) / .2) * ss((q[0, jn, 1] - 90) / 120)
            c = (np.array([.40, .40, .42]) * (1 - s) + np.array([.90, .92, .96]) * s) * (.35 + .75 * np.clip(n @ [-.5, .62, -.4], 0, 1))
            h = np.exp(-b.mean() * .00045)
            img[y0:y1, x0:x1] = c * h + sky * (1 - h)
    top, d = np.full(W, HH), 1.5
    while d < 1500:
        px, pz = x + np.sin(np.radians(yaw) + off) * d, z + np.cos(np.radians(yaw) + off) * d
        ok = (np.abs(px + 500) < 999) & (np.abs(pz) < 499)
        px, pz = np.clip(px, -1499, 499), np.clip(pz, -499, 499)
        r = np.clip((HH * .5 + sh - f * (p.at(px, pz, H) - y) / (d * np.cos(off))).astype(int), 0, HH)
        r = np.where(ok, r, HH)
        h = np.exp(-.0011 * d)
        q = col[((pz + 500) / C).astype(int), ((px + 1500) / C).astype(int)] * h + sky * (1 - h)
        for j in np.nonzero(r < top)[0]:
            img[r[j]:top[j], j] = q[j]
        top = np.minimum(top, r)
        d += max(.5, d * .005)
    return np.clip(img, 0, 1)


pick = [VIEWS[int(i)] for i in args[1:]] or VIEWS
out = [Image.fromarray((ray(v) * 255).astype(np.uint8)) for v in pick]
cols = 1 if len(out) == 1 else 2
sheet = Image.new("RGB", (960 * cols, 540 * -(-len(out) // cols)))
for i, m in enumerate(out):
    sheet.paste(m, (i % cols * 960, i // cols * 540))
sheet.save(args[0], quality=85)
