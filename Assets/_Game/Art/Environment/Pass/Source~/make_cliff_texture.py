"""The mountains' stone (spec-area-1-nordic-mountains): python make_cliff_texture.py, from the project's root.
From nordic_cliff_tripo.jpg (this folder; Tripo Studio, Nano Banana 3, 2026-12-31) to a tiling set, about 8 m a tile on the terrain:
T_Nordic_Cliff_C (colour, its shading taken out), _N (normal), _M (terrain mask: metal 0, occlusion, height, smoothness) and
_R (rock models: occlusion, roughness, height). The picture is lit from above: what faces up is bright, which gives the relief its slope."""
import numpy as np
from PIL import Image

HERE = "Assets/_Game/Art/Environment/Pass/"
OUT, N, SEAM = HERE + "Textures/T_Nordic_Cliff_", 2048, 230
im = np.asarray(Image.open(HERE + "Source~/nordic_cliff_tripo.jpg").convert("RGB").resize((N + SEAM, N + SEAM), Image.LANCZOS)).astype(np.float32) / 255


def wrap(a):
    """The first SEAM rows fade into those past the end, along the path where the two differ least."""
    head, tail = a[:SEAM], a[N:N + SEAM]
    cost = ((head - tail) ** 2).sum(-1).T                     # (along, across)
    best = cost.copy()
    for i in range(1, len(best)):
        p = np.pad(best[i - 1], 1, constant_values=1e9)
        best[i] += np.minimum(np.minimum(p[:-2], p[1:-1]), p[2:])
    cut = np.empty(len(best), int)
    cut[-1] = best[-1, 20:-20].argmin() + 20
    for i in range(len(best) - 2, -1, -1):
        lo = max(cut[i + 1] - 1, 20)
        cut[i] = lo + best[i, lo:min(cut[i + 1] + 2, SEAM - 20)].argmin()
    k = np.clip((np.arange(SEAM)[:, None] - cut[None, :]) / 8 + .5, 0, 1)[..., None]
    return np.concatenate([tail * (1 - k) + head * k, a[SEAM:N]])


im = wrap(wrap(im).swapaxes(0, 1)).swapaxes(0, 1)
f = np.fft.rfftfreq(N)[None, :] ** 2 + np.fft.fftfreq(N)[:, None] ** 2
blur = lambda G, r: np.fft.irfft2(np.fft.rfft2(G) * np.exp(-2 * np.pi ** 2 * r * r * f), (N, N)).astype(np.float32)
lin = np.where(im < .04045, im / 12.92, ((im + .055) / 1.055) ** 2.4)
L = lin @ np.array([.3, .59, .11], np.float32)
L /= blur(L, 260)                                            # one brightness all over, or the tile shows from afar
log = np.log(np.clip(L, .03, 6))
bands = [blur(log, r) for r in (1, 5, 22, 80)]
# Dark is deep: cracks, and the shade under a ledge.
H = 1.0 * (bands[2] - bands[3]) + .75 * (bands[1] - bands[2]) + .28 * (bands[0] - bands[1])
slope = lambda G, a: (np.roll(G, -1, a) - np.roll(G, 1, a)) / 2
up = .55 * (bands[1] - bands[3]) + .20 * (bands[0] - bands[1])        # brighter than its surroundings: faces up
wide = blur(H, 2.5)
gx, gy = -(11 * slope(wide, 1) + 3.5 * slope(H, 1)), 11 * slope(wide, 0) + 3.5 * slope(H, 0)
n = np.stack([gx, gy + up, np.ones_like(H)], -1)             # green up
n /= np.linalg.norm(n, axis=-1, keepdims=True)
occ = np.clip(1 + 1.15 * np.minimum(bands[1] - bands[3], 0) + .5 * np.minimum(bands[0] - bands[1], 0), .15, 1)
lo, hi = np.percentile(H, [.5, 99.5])
tall = np.clip((H - lo) / (hi - lo), 0, 1)

flat = lin / blur(lin @ np.array([.3, .59, .11], np.float32), 260)[..., None]
flat = flat / np.exp(.55 * (bands[1] - bands[3]))[..., None]          # half its shading out: the game's light brings it back
rgb = np.clip(flat * .100 / (flat @ np.array([.3, .59, .11])).mean(), .003, .8)
srgb = np.where(rgb < .0031308, rgb * 12.92, 1.055 * rgb ** (1 / 2.4) - .055)
smooth = np.clip(.10 + .16 * tall, 0, 1)
save = lambda name, a: Image.fromarray((np.clip(a, 0, 1) * 255).round().astype("uint8")).save(OUT + name + ".png", compress_level=4)
save("C", srgb)
save("N", n * .5 + .5)
save("M", np.stack([np.zeros_like(H), occ, tall, smooth], -1))
save("R", np.stack([occ, 1 - smooth, tall], -1))
print("mean", (srgb.reshape(-1, 3).mean(0) * 255).round(), "occlusion", occ.mean().round(2), "slope", np.degrees(np.arccos(n[..., 2])).mean().round(1))
