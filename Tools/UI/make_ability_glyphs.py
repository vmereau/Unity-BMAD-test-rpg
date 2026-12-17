"""Placeholder ability glyphs for the HUD ability cooldown slot (spec-hud-kick-cooldown-icon).

White silhouettes on transparent, 256 x 256, drawn at 4x and downsampled; the Image tints them (bone / TextSecond).
Bold shapes only: they read at 32 px in the 40 px well.

    python Tools/UI/make_ability_glyphs.py
writes Assets/_Game/Art/UI/Sprites/UI_AbilityKick.png. The import (Sprite, no mipmaps, Clamp) is set by
Editor/UI/HudSlateLayoutBuilder.
"""
import os
import sys

from PIL import Image, ImageDraw

SIZE = 256
SS = 4  # supersampling
OUT_DIR = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Game", "Art", "UI", "Sprites")


def kick_glyph():
    """A boot in a front thrust (sole to the right, toe up) with three speed streaks behind it."""
    n = SIZE * SS
    boot = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(boot)
    s = SS
    # Boot in side view, toe to the right, drawn upright then tilted.
    d.rounded_rectangle([96 * s, 40 * s, 150 * s, 150 * s], radius=10 * s, fill=255)        # shaft
    d.rounded_rectangle([88 * s, 34 * s, 158 * s, 56 * s], radius=6 * s, fill=255)          # cuff
    d.rounded_rectangle([96 * s, 120 * s, 214 * s, 178 * s], radius=26 * s, fill=255)       # foot, round toe
    d.rectangle([96 * s, 150 * s, 130 * s, 192 * s], fill=255)                               # heel
    d.rounded_rectangle([96 * s, 176 * s, 218 * s, 194 * s], radius=8 * s, fill=255)        # sole
    # Gaps that keep it a boot at small size: cuff seam and the sole line.
    d.rectangle([88 * s, 56 * s, 158 * s, 64 * s], fill=0)
    d.rectangle([128 * s, 168 * s, 222 * s, 176 * s], fill=0)
    # Tilt to a front thrust: the leg level, the sole pushing to the right, the toe up.
    boot = boot.rotate(68, resample=Image.BICUBIC, expand=True)
    boot = boot.crop(boot.getbbox())
    width = 168 * SS
    boot = boot.resize((width, boot.height * width // boot.width), Image.LANCZOS)

    img = Image.new("L", (n, n), 0)
    right, top = 242 * s, (n - boot.height) // 2
    img.paste(boot, (right - boot.width, top))
    d = ImageDraw.Draw(img)
    # Speed streaks behind the leg (left), rounded.
    left_of_boot = (right - boot.width) // s
    for dy, length in ((-24, 34), (0, 46), (24, 34)):
        y, x1 = 128 + dy, left_of_boot - 8
        d.rounded_rectangle([(x1 - length) * s, (y - 7) * s, x1 * s, (y + 7) * s], radius=7 * s, fill=255)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


def save(alpha, name):
    rgba = Image.new("RGBA", alpha.size, (255, 255, 255, 0))
    rgba.putalpha(alpha)
    path = os.path.normpath(os.path.join(OUT_DIR, name))
    rgba.save(path)
    print("wrote", path)


if __name__ == "__main__":
    save(kick_glyph(), "UI_AbilityKick.png")
    sys.exit(0)
