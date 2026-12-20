# Pending face portrait prompts: Jean, Gorm, Cassius

Deferred 2026-12-20 (AI Studio free quota ~4 images/day; not enough Meshy credits). Ebb and Silas from the
same batch are shipped; the generic worker / guard faces were made as painted variants instead.
Generate each pair (front, then side in the same chat), square it per the notes below, then run
`/characters:portrait-face <NPC>`.

## Generation notes (read before the first call)

**Budget (free tier).** 22 images minimum (11 fronts + 11 sides). Allow **one retry per image at most**; if a second try
still fails the checklist, skip that face and report it. Order: the five arena faces first (named NPCs, must be
original), then the four workers, then the two guards. One face = one chat: front in a fresh chat, side as the next
turn of that same chat.

**Model / settings (Google AI Studio).** Image model "nano banana" (Gemini 2.5 Flash Image, or whatever AI Studio
lists as the image-output Gemini model). In Run settings set **aspect ratio 1:1** if the control exists (output is then
1024 × 1024). Paste the prompt exactly as written (line breaks can stay). Don't add style words.

**Side image.** In the **same chat**, right after the front came back, send the SIDE prompt **with the front image
attached** (attach the downloaded front PNG if the chat does not keep it as input). It must be the same man, same light,
same background, same framing, profile with the **nose pointing to the LEFT edge** of the image (that shows the man's
own left side). If it comes back facing right, **mirror it horizontally** (free, allowed by the landmark tool; none of
these faces has a mark on a cheek that mirroring would misplace) rather than spending a regeneration.

**Make it square ≥ 1024 (do it BEFORE any landmark run, never after).** Previous Gemini outputs came back 768 × 1376
(portrait) or 1376 × 768 (landscape) with a small white four-point sparkle watermark in the bottom-right corner; the
pipeline accepted them, but the documented rule is square ≥ 1024, 8-bit PNG. Rules:
1. **Never pad or crop the top or bottom.** The side tool looks for the nose tip in a window measured as a fraction of
   (image height − crown row): adding or removing rows at the bottom moves that window onto the chin / chest.
   Never crop the crown: the tool refuses a head touching the top edge.
2. **Taller than wide** (e.g. 768 × 1376): pad left and right equally with the image's own background colour (median of
   the top row + left and right columns) to h × h.
3. **Wider than tall** (e.g. 1376 × 768): crop left / right to h × h, centred on the head (keep ≥ 3 % margin in front of
   the nose on the side image, the nose must not touch the left edge).
4. Then, if the square is smaller than 1024, upscale to 1024 × 1024 (Lanczos). Never downscale below 1024.
5. Sparkle watermark: if the bottom-right corner box is plain background around it, fill that box with the background
   colour; if it sits on the shoulder, leave it (it is far below the face and harmless).
6. Save as 8-bit RGB PNG. Front and side need not be the same size.

Helper (run with `python -I square_ref.py <in.png> <out.png>`, Pillow + numpy):

```python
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
```

**Reject and regenerate (or fix for free where noted) when:**
- hair over the forehead (fringe, bangs) or over the ears, long hair, hair volume standing off the scalp, a beard longer
  than a few centimetres (hair and beard must stay paintable on the scalp / jaw);
- a hood, hat, headband, earring, necklace, clothing, collar, tattoo or **brand on the neck** (guards included: the
  Company brand is added later by the head config, the portrait neck stays bare and clean);
- hands, arms raised, or any object in frame; more than one face;
- text, captions, frame, logo or a watermark other than the corner sparkle (sparkle: fill it, see rule 5);
- stylised output: cartoon, anime, painterly, illustration, 3D-render / CGI plastic skin, fantasy makeup, glow;
- expression not neutral: smile, frown, open mouth or teeth showing, squint, eyes closed or looking aside;
- head tilted or turned (front: both ears equally visible; side: exactly one eye visible — two eyes = three-quarter view,
  reject);
- side facing RIGHT (mirror it, no regeneration);
- side not the same man as the front (hair, beard, nose or scar changed): regenerate the side, keep the front;
- strong shadows, rim light, coloured light, specular shine, dark or gradient / vignetted background (the tool finds the
  head by its difference from the border colour);
- crown touching or near the top edge, nose touching the left edge on the side, head too small (much less than about
  half the image height) or cut at the chin;
- on the side image, a chest, shoulder or beard sticking out further left than the nose tip.

**After saving:** the pipeline's Step 3 also wants each `{FACE}` line added as a row of
`Tools/Blender/configs/heads/refs/PROMPTS.md` (key | `{FACE}`), committed with the images. The `{FACE}` lines are
the middle paragraph of each FRONT prompt below.

---

## Template slots used

- FRONT `{VIEW}` = `straight front view, face square to the camera`; `{REFERENCE}` = empty line.
- SIDE `{VIEW}` = `exact side profile view, facing left, only one eye visible`; `{REFERENCE}` =
  `Same man as the reference image: same face, head shape, hair, beard, scars and skin.`
- Skin tones in game (`SkinToneSO`): Fair `#CFA58A`, Olive `#B08A66`, Weathered `#A8704E`, Deep `#5A3A28`. The portrait's
  skin only needs to roughly match: skin texels are re-toned in game, hair / beard / eyes keep the portrait's colour.
  Generic worker and guard faces can be worn with any tone.
- Faces already used (kept clearly different from): Warden (square heavy jaw, bent broken nose, grey buzz, late 40s),
  Tam (slim oval, red hair, freckles), Storekeeper (long narrow, dark brown skin, black beard), Tentmate (gaunt wedge,
  white, 60s), Tob (wide round young, tight black curls), and the painted heads (Bandit, Blacksmith, Brann, Cook,
  DockGuard, GuardLeft, GuardRight — dark crop, stubble, broken nose, also worn by TimberBoss "Gorm Holl" — Harl,
  WarehouseGuard).
- One-sided marks are kept on the brow, forehead, nose bridge, lip or chin (front-projection area). None is on a cheek
  or the jaw, so no head config needs `"side_mirror": false`.

---

## 3. `jean` — Jean, the Arena Fighter, rung 3 and trainer (early 40s, Weathered)

Rationale: "looks brutish and is not": a heavy, scar-thickened fighter's face (flattened wide nose, scarred brows,
thick neck) with a tidy boxed beard; the flattened nose is wide and straight, not the Warden's bent bridge.

FRONT
```
Head-and-shoulders photographic portrait, straight front view, face square to the camera, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.

A thick-set veteran fist fighter in his early forties with a broad heavy face, wide flat cheekbones, a low thick brow ridge roughened by old scar tissue, small deep-set brown eyes, a wide flattened nose with a low broad straight bridge and thick nostrils, full lips, a broad rounded chin and a thick short neck. Dark brown hair buzzed very short with grey at the temples, and a short boxed dark brown beard trimmed close along the jaw and chin, streaked with grey at the chin, with a short moustache. Weathered tanned skin with a pale crescent scar on the forehead above his own left eyebrow and a few fine pale scars across the bridge of the nose.
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

SIDE (same chat, front image attached)
```
Head-and-shoulders photographic portrait, exact side profile view, facing left, only one eye visible, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.
Same man as the reference image: same face, head shape, hair, beard, scars and skin.
A thick-set veteran fist fighter in his early forties with a broad heavy face, wide flat cheekbones, a low thick brow ridge roughened by old scar tissue, small deep-set brown eyes, a wide flattened nose with a low broad straight bridge and thick nostrils, full lips, a broad rounded chin and a thick short neck. Dark brown hair buzzed very short with grey at the temples, and a short boxed dark brown beard trimmed close along the jaw and chin, streaked with grey at the chin, with a short moustache. Weathered tanned skin with a pale crescent scar on the forehead above his own left eyebrow and a few fine pale scars across the bridge of the nose.
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

---

## 4. `gorm` — Gorm, the quarryman, arena rung 2 (late 30s, Weathered)

Rationale: a slow, proud stone-breaker: massive long lower face, small light eyes, sandy clipped beard and stone-chip
pits — deliberately nothing like TimberBoss "Gorm Holl" (who wears GuardRight's dark crop, stubble and broken nose).

FRONT
```
Head-and-shoulders photographic portrait, straight front view, face square to the camera, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.

A heavily built quarryman in his late thirties with a long heavy lower face, a very wide jaw and a massive square chin, a low sloping forehead, a long upper lip, a thick bulbous nose with a wide rounded tip, a wide thin-lipped mouth, and small light blue eyes set close under pale straight eyebrows. Sandy light-brown hair cropped short and flat with a low straight hairline, and a full sandy-brown beard clipped short to the length of a fingernail along the jaw, chin and upper lip. Weathered ruddy skin, sun-reddened across the nose and cheeks, with small pale pitted scars from stone chips scattered over the forehead and both cheeks.
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

SIDE (same chat, front image attached)
```
Head-and-shoulders photographic portrait, exact side profile view, facing left, only one eye visible, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.
Same man as the reference image: same face, head shape, hair, beard, scars and skin.
A heavily built quarryman in his late thirties with a long heavy lower face, a very wide jaw and a massive square chin, a low sloping forehead, a long upper lip, a thick bulbous nose with a wide rounded tip, a wide thin-lipped mouth, and small light blue eyes set close under pale straight eyebrows. Sandy light-brown hair cropped short and flat with a low straight hairline, and a full sandy-brown beard clipped short to the length of a fingernail along the jaw, chin and upper lip. Weathered ruddy skin, sun-reddened across the nose and cheeks, with small pale pitted scars from stone chips scattered over the forehead and both cheeks.
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

Watch on the side: the massive chin must not stick out further left than the nose tip (reject if it does).

---

## 5. `cassius` — Cassius, the pit's champion (early 30s, Olive)

Rationale: a vain, quick, never-beaten champion: sharp high cheekbones, hollow cheeks, an unbroken high-bridged nose and
an exactly trimmed jawline beard — the cleanest, sharpest face in the pit, nearly unmarked.

FRONT
```
Head-and-shoulders photographic portrait, straight front view, face square to the camera, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.

A lean athletic fighter in his early thirties with a sharp angular face, high pronounced cheekbones over hollow cheeks, a strong straight jaw tapering to a narrow pointed chin, a narrow straight nose with a high bridge, full sharply outlined lips, and light amber-brown almond-shaped eyes under straight, thick black eyebrows. Black hair cut short and neat with a crisp straight hairline and short square-cut sideburns, and a thin precisely trimmed black beard line running along the jawline and joining a short neat moustache, cheeks clean-shaven. Smooth olive skin with a small neat pale scar on the point of his chin.
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

SIDE (same chat, front image attached)
```
Head-and-shoulders photographic portrait, exact side profile view, facing left, only one eye visible, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.
Same man as the reference image: same face, head shape, hair, beard, scars and skin.
A lean athletic fighter in his early thirties with a sharp angular face, high pronounced cheekbones over hollow cheeks, a strong straight jaw tapering to a narrow pointed chin, a narrow straight nose with a high bridge, full sharply outlined lips, and light amber-brown almond-shaped eyes under straight, thick black eyebrows. Black hair cut short and neat with a crisp straight hairline and short square-cut sideburns, and a thin precisely trimmed black beard line running along the jawline and joining a short neat moustache, cheeks clean-shaven. Smooth olive skin with a small neat pale scar on the point of his chin.
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

---

