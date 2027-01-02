"""The bark of the pass ruins' roots: the smooth half of the kit's beech bark (its other half is peeling bark for the branches), mirrored so that it
closes round a root, a little warmer. Run: python make_ruins_textures.py"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(__file__).replace("\\", "/").split("/Assets/")[0] + "/Assets/"
PACK = ROOT + "Hivemind/CaveOfHiddenTomb/HDRP (Default)/Art/AllTextures1K/T_EuropeanBeech_Bark_01_"
OUT = ROOT + "_Game/Art/Environment/Pass/Textures/T_Ruins_Bark"
SMOOTH = .47                                                  # how much of the sheet, from the left, is smooth bark

for kind, out in (("A", ""), ("N", "_N")):
    im = Image.open(PACK + kind + ".png").convert("RGB")
    im = im.crop((8, 0, int(im.width * SMOOTH), im.height)).resize((512, 512), Image.LANCZOS)
    a = np.asarray(im).astype(float)
    b = a[:, ::-1].copy()
    if kind == "N":
        b[..., 0] = 255 - b[..., 0]
    both = np.concatenate([a, b], 1)
    if kind == "A":
        both = np.clip(both * (1.27, 1.25, 1.12), 0, 235)
    Image.fromarray(both.astype(np.uint8)).save(OUT + out + ".png")
    print(OUT + out + ".png", both.reshape(-1, 3).mean(0).round())
