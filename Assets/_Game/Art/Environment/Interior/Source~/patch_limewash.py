"""Quieter bare patches in the limewash: they gave its 2 m repeat away in the staff house. Run once after make_interior_textures.py
(a second run on its own output pales them again).

    python patch_limewash.py [textures folder]
"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter

folder = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "textures")
path = os.path.join(folder, "T_Int_Limewash_BaseColor.png")
im = Image.open(path).convert("RGB")
a = np.asarray(im).astype(float)
med = np.median(a.reshape(-1, 3), 0)
base = np.asarray(im.filter(ImageFilter.GaussianBlur(6))).astype(float)
k = np.clip(((med - base).mean(2) / med.mean() - .12) / .2, 0, 1)[..., None]
target = med * (.8 + .2 * a.mean(2, keepdims=True) / base.mean(2, keepdims=True))
o = a * (1 - .62 * k) + target * np.array([.9, .88, .85]) * .62 * k
Image.fromarray(np.clip(o, 0, 255).astype("uint8")).save(path)
