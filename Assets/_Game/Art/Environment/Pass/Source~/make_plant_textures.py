"""The mountain plants' colours (spec-area-1-nordic-mountains): python make_plant_textures.py, from the project's root.
The pack's fir and heather atlases, same layout and cut-out, in the pass's late autumn: a larch's old gold, a heather gone over."""
import numpy as np
from PIL import Image

PACK, OUT = "Assets/Hivemind/", "Assets/_Game/Art/Environment/Pass/Textures/"


def ramp(source, name, low, high, keep, size=1024):
    im = np.asarray(Image.open(PACK + source).convert("RGBA").resize((size, size), Image.LANCZOS)).astype(float) / 255
    rgb, a = im[..., :3], im[..., 3:]
    l = rgb @ [.3, .59, .11]
    solid = a[..., 0] > .4
    lo, hi = np.percentile(l[solid], [5, 96])
    t = np.clip((l - lo) / (hi - lo), 0, 1)[..., None]
    out = (np.array(low) * (1 - t) + np.array(high) * t) * (1 - keep) + rgb * keep
    Image.fromarray((np.concatenate([out, a], 2) * 255).round().astype("uint8")).save(OUT + name)


ramp("CastleOfEternalMists/HDRP(Default)/Art/Textures/T_SilverFir_01_D.PNG", "T_Mountain_Larch.png", (.20, .12, .04), (.72, .50, .19), .12)
ramp("HDRP/TheMessengerMountain/Art/Textures/T_HeatherFlower_BaseColor.png", "T_Mountain_Heather.png", (.10, .07, .06), (.46, .30, .33), .30)
ramp("HDRP/TheMessengerMountain/Art/Textures/T_Plants01_BaseColor.png", "T_Mountain_Shrub.png", (.09, .05, .03), (.50, .26, .12), .30)
