"""
Late-autumn textures of the designed forest (spec-area-1-wolf-meadow; look: ../WOLF_MEADOW_CONCEPTS.md), made from
the vendor pack's own atlases, which are read and never changed. Same script, same input: same files.

    uv run --no-project --with pillow --with numpy --with scipy python make_wood_textures.py   (from any folder)

Writes into ../Textures:
  T_Wilds_BeechAutumn_D  the beech atlas with a third of its leaves left, yellow-brown (young beech)
  T_Wilds_BeechBare_D    the same with one leaf in twelve (big beech, the old beech)
  T_Wilds_BeechOld_D     a quarter of the leaves, pale dry brown (the Old Beeches, spec-area-1-design-old-beeches)
  T_Wilds_Straw_D        the wild grass atlas turned to straw and dull gold
  T_Wilds_FernBrown_D    the eagle fern atlas, dying back
  T_Wilds_LeafLitter_D   a loose patch of fallen beech leaves, alpha-cut (the forest floor's detail meshes)
  T_Wilds_Moss_D         a ragged moss patch, alpha-cut
  T_Wilds_TrunkMoss_D/_N moss climbing a trunk: solid at the foot, torn to nothing at the top, repeating sideways only
Same UVs as the pack's atlases for the first five, so the pack's normal and mask maps still fit.
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Textures")
PACK = os.path.join(HERE, *[".."] * 5, "Hivemind", "HDRP(Default)", "MedievalFantasyVillage", "Art", "Textures")
GRASS = os.path.join(HERE, *[".."] * 5, "Hivemind", "Art", "Textures", "T_WildGrass_01_D.PNG")
FERN = os.path.join(HERE, *[".."] * 5, "Hivemind", "CaveOfHiddenTomb", "HDRP (Default)", "Art", "AllTextures1K", "T_EagleFern_01_D.png")
SEED = 6121
# Boxes (0..1 of the beech atlas, x0 y0 x1 y1 from the top left) holding the loose fallen leaves.
LOOSE = ((0.0, 0.0, 0.135, 0.115), (0.40, 0.01, 0.49, 0.14), (0.47, 0.395, 0.585, 0.49), (0.015, 0.73, 0.085, 0.835),
         (0.01, 0.86, 0.105, 0.995), (0.43, 0.92, 0.53, 0.99))


def load(path):
    return np.asarray(Image.open(path).convert("RGBA"), dtype=np.float32) / 255.0


def save(name, rgba):
    path = os.path.join(OUT, name + ".png")
    Image.fromarray((np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(path, optimize=True)
    print(name, rgba.shape[1], "x", rgba.shape[0], "cover %.3f" % float((rgba[..., 3] > 0.5).mean()))


def bleed(rgba, threshold=0.5):
    """Colour of the nearest drawn texel under the cut-out ones, so smaller mips don't darken at the edges."""
    index = nd.distance_transform_edt(rgba[..., 3] < threshold, return_distances=False, return_indices=True)
    out = rgba.copy()
    out[..., :3] = rgba[..., :3][index[0], index[1]]
    return out


def luminance(rgb):
    return rgb @ np.array([0.299, 0.587, 0.114], dtype=np.float32)


AUTUMN = ((0.80, 0.55, 0.20), (0.70, 0.42, 0.16), (0.56, 0.33, 0.15), (0.78, 0.62, 0.28))
PALE = ((0.66, 0.52, 0.36), (0.60, 0.45, 0.30), (0.54, 0.40, 0.27), (0.70, 0.57, 0.40))


def autumn(atlas, keep, rng, colours=AUTUMN):
    r, g, b, a = (atlas[..., i] for i in range(4))
    fallen = np.zeros(a.shape, dtype=bool)
    for x0, y0, x1, y1 in LOOSE:
        fallen[int(y0 * a.shape[0]):int(y1 * a.shape[0]), int(x0 * a.shape[1]):int(x1 * a.shape[1])] = True
    leaf = (g > r * 0.97) & (g > b * 1.25) & (a > 0.1) & ~fallen
    leaf = nd.binary_opening(leaf, iterations=1)
    leaf = nd.binary_dilation(leaf, iterations=3) & (a > 0.0) & (g > b * 1.04) & ~fallen
    # Leaves that touch are split at their narrow places, so that single leaves are dropped, not whole sprays.
    core, _ = nd.label(nd.distance_transform_edt(leaf) > 7.0)
    index = nd.distance_transform_edt(core == 0, return_distances=False, return_indices=True)
    owner = np.where(leaf, core[index[0], index[1]], 0)
    count = int(core.max())
    kept = rng.random(count + 1) < keep
    hues = np.array(colours, dtype=np.float32)
    tint = hues[rng.integers(0, len(hues), count + 1)] * rng.uniform(0.75, 1.1, (count + 1, 1)).astype(np.float32)
    out = atlas.copy()
    light = luminance(atlas[..., :3])
    mean = float(light[leaf].mean())
    shade = np.clip(0.35 + 0.65 * light / mean, 0.2, 1.6)[..., None]
    out[..., :3] = np.where(leaf[..., None], tint[owner] * shade * 0.8, out[..., :3])
    out[..., 3] = np.where(leaf & ~kept[owner], 0.0, out[..., 3])
    return bleed(out), count


def straw(atlas):
    light = luminance(atlas[..., :3])
    drawn = atlas[..., 3] > 0.5
    lo, hi = np.percentile(light[drawn], (3, 97))
    t = np.clip((light - lo) / (hi - lo), 0, 1)[..., None]
    dark, mid, pale = (np.array(c, dtype=np.float32) for c in ((0.24, 0.19, 0.12), (0.55, 0.46, 0.30), (0.84, 0.76, 0.56)))
    rgb = np.where(t < 0.5, dark + (mid - dark) * t * 2, mid + (pale - mid) * (t * 2 - 1))
    out = atlas.copy()
    out[..., :3] = rgb
    return bleed(out)


def fern(atlas, rng):
    light = luminance(atlas[..., :3])
    drawn = atlas[..., 3] > 0.5
    shade = (light / light[drawn].mean())[..., None]
    patch = nd.gaussian_filter(rng.random(light.shape), 24)
    patch = (patch - patch.min()) / (patch.max() - patch.min())
    k = np.clip((patch - 0.25) / 0.3, 0, 1)[..., None]                      # some fronds stay half green
    brown = np.array((0.46, 0.29, 0.13), dtype=np.float32) * shade
    out = atlas.copy()
    out[..., :3] = atlas[..., :3] * (1 - k) + brown * k
    return bleed(out)


def litter(atlas, rng, size=1024, leaves=3400):
    """Leaves strewn at random turns and sizes, thinning toward the patch's edge; later ones cover earlier ones."""
    h, w = atlas.shape[:2]
    pieces = []
    for x0, y0, x1, y1 in LOOSE:
        cut = atlas[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)]
        pieces.append(Image.fromarray((cut * 255).astype(np.uint8), "RGBA"))
    canvas = Image.new("RGBA", (size, size), (70, 45, 26, 0))
    placed = 0
    while placed < leaves:
        u, v = rng.uniform(-1, 1, 2)
        d = np.hypot(u, v)
        if d > 0.93 or rng.random() < max(0.0, (d - 0.35) / 0.62):
            continue
        piece = pieces[rng.integers(len(pieces))]
        s = rng.uniform(0.2, 0.34)   # a leaf about 8 cm long on a 2.1 m patch
        piece = piece.resize((max(8, int(piece.width * s)), max(8, int(piece.height * s))), Image.LANCZOS)
        piece = piece.rotate(float(rng.uniform(0, 360)), expand=True, resample=Image.BICUBIC)
        px = np.asarray(piece, dtype=np.float32).copy()
        wet = rng.uniform(0.4, 1.0)
        grey = luminance(px[..., :3])[..., None]
        px[..., 0] = np.maximum(px[..., 0], px[..., 1] * 1.18)                  # the green ones have browned too
        px[..., :3] = (px[..., :3] * 0.5 + grey * 0.5) * wet * np.array((0.96, 0.84, 0.74), dtype=np.float32)
        piece = Image.fromarray(np.clip(px, 0, 255).astype(np.uint8), "RGBA")
        canvas.alpha_composite(piece, (int(np.clip((u + 1) / 2 * size - piece.width / 2, 0, size - piece.width)),
                                       int(np.clip((v + 1) / 2 * size - piece.height / 2, 0, size - piece.height))))
        placed += 1
    return bleed(np.asarray(canvas, dtype=np.float32) / 255.0)


def moss(rng, size=512):
    def noise(sigma):
        n = nd.gaussian_filter(rng.random((size, size)), sigma)
        return ((n - n.min()) / (n.max() - n.min())).astype(np.float32)
    y, x = np.mgrid[-1:1:size * 1j, -1:1:size * 1j]
    d = np.hypot(x, y)
    body = 1.0 - d + (noise(26) - 0.5) * 0.9 + (noise(5) - 0.5) * 0.5
    fine = noise(1.4) * 0.6 + noise(5) * 0.4
    deep, tip = np.array((0.10, 0.12, 0.045), dtype=np.float32), np.array((0.40, 0.42, 0.16), dtype=np.float32)
    rgb = deep + (tip - deep) * (fine[..., None] ** 1.3)
    alpha = np.clip((body - 0.28) * 7 + (fine - 0.5) * 2.2, 0, 1) * (d < 0.97)
    return bleed(np.dstack([rgb, alpha.astype(np.float32)]))


def trunk_moss(rng, size=1024):
    """4 m of trunk from the foot (bottom of the picture) up, and the bumps that go with it."""
    def noise(sigma, stretch=1.0):
        n = nd.gaussian_filter(rng.random((size, size)), (sigma * stretch, sigma), mode=("nearest", "wrap"))
        return ((n - n.min()) / (n.max() - n.min())).astype(np.float32)
    up = 1.0 - (np.arange(size, dtype=np.float32) + 0.5)[:, None] / size
    fine = noise(1.6) * 0.55 + noise(5) * 0.45
    cover = 1.55 - 1.25 * up + np.clip(1 - up / 0.18, 0, 1) * 0.6
    cover = cover + (noise(40, 3.0) - 0.5) * 2.3 + (noise(13, 1.6) - 0.5) * 1.0 - np.clip((up - 0.6) * 4, 0, 1) * 3
    high = nd.gaussian_filter(np.clip(cover * 3, 0, 1), 5) * 0.5 + fine * 0.8
    deep, tip = np.array((0.07, 0.085, 0.03), dtype=np.float32), np.array((0.36, 0.38, 0.14), dtype=np.float32)
    tone = (0.75 + 0.5 * noise(60))[..., None]
    rgb = (deep + (tip - deep) * (fine[..., None] ** 1.35)) * tone
    alpha = np.clip((cover - 0.12) * 6 + (fine - 0.5) * 2.4, 0, 1)
    alpha[:2] = 0
    dx = (np.roll(high, -1, 1) - np.roll(high, 1, 1)) * 5
    dy = np.gradient(high, axis=0) * 10
    n = np.dstack([-dx, dy, np.ones_like(high)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return bleed(np.dstack([rgb, alpha.astype(np.float32)])), np.dstack([n * 0.5 + 0.5, np.ones_like(high)])


def main():
    beech = load(os.path.join(PACK, "T_EuropeanBeech_01_D.PNG"))
    for name, keep in (("T_Wilds_BeechAutumn_D", 0.36), ("T_Wilds_BeechBare_D", 0.08)):
        image, count = autumn(beech, keep, np.random.default_rng(SEED))
        save(name, image)
    print("leaves found", count)
    save("T_Wilds_BeechOld_D", autumn(beech, 0.25, np.random.default_rng(SEED + 4), PALE)[0])
    save("T_Wilds_Straw_D", straw(load(GRASS)))
    save("T_Wilds_FernBrown_D", fern(load(FERN), np.random.default_rng(SEED + 1)))
    save("T_Wilds_LeafLitter_D", litter(beech, np.random.default_rng(SEED + 2)))
    save("T_Wilds_Moss_D", moss(np.random.default_rng(SEED + 3)))
    colour, bumps = trunk_moss(np.random.default_rng(SEED + 5))
    save("T_Wilds_TrunkMoss_D", colour)
    save("T_Wilds_TrunkMoss_N", bumps)


if __name__ == "__main__":
    main()
