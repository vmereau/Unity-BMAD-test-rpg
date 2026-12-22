import sys
import numpy as np
from PIL import Image

src, dst = sys.argv[1], sys.argv[2]
img = Image.open(src).convert("RGB")
a = np.asarray(img).astype(np.int32)
h, w = a.shape[:2]
border = np.concatenate([a[0], a[:, 0], a[:, -1]])            # top + sides (the bottom row is shoulders)
bg = np.median(border, axis=0).astype(np.int32)
fg = np.abs(a - bg).max(axis=2) > 28                            # same threshold as face_landmarks.py

# 5. sparkle watermark: fill the bottom-right box when it is mostly background
by, bx = int(h * 0.88), int(w * 0.88)
if (~fg[by:, bx:]).mean() > 0.85:
    a[by:, bx:] = bg
img = Image.fromarray(a.astype(np.uint8))

if h > w:                                                       # 2. pad sides
    out = Image.new("RGB", (h, h), tuple(int(v) for v in bg))
    out.paste(img, ((h - w) // 2, 0))
elif w > h:                                                     # 3. crop sides around the head
    cols = np.where(fg[: int(h * 0.6)].any(axis=0))[0]          # head columns in the upper 60 %
    cx = (cols[0] + cols[-1]) // 2 if len(cols) else w // 2
    x0 = int(min(max(cx - h // 2, 0), w - h))
    if len(cols) and cols[0] - x0 < int(0.03 * h):              # keep margin in front of the face / nose
        x0 = max(cols[0] - int(0.03 * h), 0)
    out = img.crop((x0, 0, x0 + h, h))
else:
    out = img
if out.size[0] < 1024:                                          # 4. upscale only
    out = out.resize((1024, 1024), Image.LANCZOS)
out.save(dst, format="PNG")
print(src, (w, h), "->", out.size)
