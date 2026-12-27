# CLAUDE.md — Assets/_Game/Art/Characters/Humanoids

> Loaded when Claude accesses files in this folder. Humanoid character art: animations, controllers, overrides and
> AI-generated models (`models/`). Holds the character concept and face portrait prompt templates.
> Use `/characters:concept-prompt <outfit>` to get a ready-to-use prompt.
> Animator rules live in `Controllers/CLAUDE.md`; attack clip timings in `Animations/Combat/CLAUDE.md`.

---

## Topic Files

| File | Read when |
|------|-----------|
| `PIPELINE.md` | Importing a Meshy model (Meshy → Mixamo → Unity), swapping the player body, editing `Humanoid_BaseHero.prefab`, the head / body split + neck interface, the Company grunt armor |
| `HEADS_SKIN.md` | NPC heads: talking heads (what NPCs wear), their sources = head variants, portrait faces (`/characters:portrait-face`), Meshy 3D heads (`/characters:meshy-head`); skin masks and skin tones (`SG_SkinLit`) |

---

## Talking gesture clips (`Animations/Gestures/`)

Mixamo clips, one gesture per line mood (spec-dialogue-talking-gestures). To add one:

1. Download: FBX for Unity, **Without Skin**, 30 fps, no keyframe reduction, on X Bot. A download without skin imports fine:
   the avatar is copied from `Animations/Idle.fbx`.
2. Name it `<mood> <what it does>.fbx`: **the first word is the mood** (`neutral`, `explain`, `angry`, `afraid`, `refuse`,
   `sad`, `warm`). Several clips per mood = variety; two is the minimum that avoids a loop.
3. Trim in the importer to one gesture of roughly 2–7 s that starts and ends with the arms low; the builder keeps the frame range.
4. `Tools/Characters/Build Dialogue Gestures`, then look at it **in the dialogue camera on two outfits**: the hands that pass
   on the thin X Bot can sink into our wider chests (`warm thankful`), and a strong bend makes the camera follow the head
   (`sad rejected`).
5. A clip that is right except for one joint goes into the builder's `Fixes` table (muscle prefix → share of the movement
   kept); it writes a corrected copy in `Gestures/Fixed/`. Never edit that copy.

Fingers come from the hand layers: a pointing clip reads as a relaxed hand. Below ~0.95 m the text box hides the hands.

---

## Crowd clips (`Animations/Crowd/`)

The arena crowd's arm moves (spec-arena-fights-7-crowd), downloaded like the gestures (same Mixamo settings, avatar from
`Idle.fbx`). Name: `<reaction> <what it does>.fbx`, **the first word is `watch`, `cheer` or `groan`** (the builder refuses
anything else). Then `Tools/Characters/Build Crowd Clips` (`Editor/Characters/CrowdClipBuilder.cs`): it imports them and
writes the `Crowd_<clip>` states. Which clip plays on which event is data: `Data/Arena/ArenaCrowd_Area1.asset` and
`Data/Crowds/Crowd_CampBrawl.asset` (`CrowdDataTests` checks every clip there has its state). Shipped: cheer cheering / fist pump / excited, watch
clapping / yelling / short yell, groan disappointed / head shake (Mixamo, 2026-12-18). Arms only: the legs keep the idle,
so a clip with a jump or a step reads as arms over a standing man.

---

## Idle clips (`Animations/Idles/`)

What an NPC does now and then while it stands with nothing to do (spec-npc-standing-idles): `look around`, `stretch arms`, `stretch neck`
(Mixamo "Looking Around", "Arm Stretching", "Neck Stretching", 2026-12-27), same download settings and avatar as the gestures, arms only
like the crowd's. `Tools/Characters/Build Idle Clips` (`Editor/Characters/IdleClipBuilder.cs`) imports them and writes the `Idle_<clip>`
states; a new one also needs its line in `NpcActivityCatalog.idleClips` (`needsHands` when the arms work: not played with a torch, shield or
weapon in hand). A clip lasts less than the shortest pause between two (tested).

---

## Activity clips (`Animations/Activities/`)

Routine work and sitting loops (spec-npc-activities-seats), Mixamo, same download settings as the gestures, avatar copied
from `Idle.fbx` by the builder. Name `work <what>.fbx` or `sit <what>.fbx`; then `Tools/Characters/Build Activity Clips`
writes the `Activity_<clip>` Base states (`Controllers/CLAUDE.md` → Activity states). A long take is cut into loops in
the builder's `Takes` table (`sit talking` → `sit talking 1..3`), a slow-down goes in `Speeds` (`work chop wood` 0.65).
Shipped (2026-12-20): `work chop wood` (a two-hand sword slash standing in for a chop), `work pickaxe mining` (frames
0–98), `work harvest pick ground` (110–155), `work harvest pull plant`, `work dig shovel`, `sit idle relaxed`, `sit idle
upright`, `sit talking 1..3`; `Transitions/`: `sit stand to sit` (the player sitting down) and `open door` (push
with the right hand; the builder adds a mirrored `open door left`) are one-shots; `sit to stand` is still unused. Sit clips: hips 0.57 m
over the root, seat surface ≈ 0.47 m over it, so a seat's `SitAnchor` is the seat top − 0.47 m.

**`work reap scythe.anim` is baked, not downloaded** (spec-pim-reaps-the-strips): `Tools/Characters/Bake Reaping Clip`
(`Editor/Characters/ReapClipBaker.cs`), then `Build Activity Clips`. Mixamo's "Harvesting" (`Activities/Sources/harvesting.fbx`; the builder
reads only the top folder) walks a metre a loop and holds its shaft like a sword, so only its turn of the body is used: the feet stay planted, the
scythe swings on a drawn path and both hands hold its grips. The baker also writes `Tool_Scythe` with its pose in the hand and the catalog's
Reap entry. Its numbers are at the top of the file; its report says how far each arm reaches (over 100 % = a hand off its grip). The model is
`quest props/ScytheHeld.fbx`, whose blade is laid at `HELD_SLOPE` = the baker's `SLOPE`: change both.

**Looking at a baked clip in edit mode:** `SampleAnimation` + `Camera.Render` several times in one call draws the skinned body one sample
late, while a held prop is up to date, so hands look off their grips. Draw `SkinnedMeshRenderer.BakeMesh` copies instead.

---

## Turn clips (`Animations/Turning/`)

Four Mixamo clips (`turn left / right 90 / 180`, same relaxed idle family: motions 117800907, 117800908, 117800901, 117800902),
downloaded like the gestures. After adding or replacing one: `Tools/Characters/Build Turn In Place`.

- Import (set by the builder): root rotation **not** baked into the pose, Y and XZ baked, rotation **based upon Body
  Orientation**. "Original" left the stance up to 7° off `Idle.fbx` and both feet crept 4 cm in every blend.
- `Turning/Steps/*.anim` are generated (first frame held + the clip's foot lift): never edit them. Blending a clip with a plain
  held frame flattens its steps, and a 45° turn skims the ground.
- Check a new clip against `Idle.fbx`: same feet at its first and last frame, and which foot leads.

---

## Character Concept Prompt (image → Meshy image-to-3D)

The concept image is the input for Meshy image-to-3D, so it is written for **geometry and rigging**,
not for beauty. Art direction comes from `Art/ART_DIRECTION.md` (realistic, dark medieval,
muted earthy palette, grounded and worn). Keep every line **verbatim** — only `{VIEW}`, `{OUTFIT}`
and the optional reference line change.

**Base hero:** front / back views in `models/`
(`test hero front view.png`, `test hero back view.png`) → `models/test base hero/` (old body; its canonical skeleton and
head remain the contract). Current body: `models/base hero v2/` (`PIPELINE.md` → *Base hero v2 body*).
Generated with Gemini 2.5 Flash Image. Its fingers touch, and Meshy fused them into a mitten (torn fists):
the hands line now asks for visible gaps, palms toward the camera (palms down shows the fingers edge-on, so they
overlap). The fit turns the hands palms-down onto the canonical rig. v2 refs (same man, Meshy image-to-image
`nano-banana-pro`, 9 credits each; back view from the new front + old back): `models/base hero v2/refs/`.

### Prompt template

```
Full-body character reference sheet, {VIEW}, of a realistic adult male human for a dark
medieval fantasy RPG in the style of Gothic 1 and 2.
{REFERENCE}
Strict T-pose: standing straight, arms extended horizontally to the sides at shoulder height,
palms facing forward toward the camera, legs straight with feet shoulder-width apart, head facing
forward, neutral expression.
Hands open and flat, all five fingers straight and spread wide apart with a clear gap of background
between every finger, thumb held well away from the index finger, hands fully visible and sharp.
Average build, lean and wiry with realistic proportions, about 30 years old, a weathered commoner,
not a hero and not a bodybuilder.
Short cropped dark brown hair close to the scalp, short stubble beard, no long hair.
{OUTFIT}
No weapons, no shield, no cape, no accessories held in the hands.
Realistic texture detail, muted earthy colors, slightly dirty and sun-worn.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows.
Centered, entire body visible from head to toes with margin around it, orthographic-like camera
at chest height with no perspective distortion.
Plain solid light gray background, no floor shadow, no text, no frame.
```

| Slot | Value |
|------|-------|
| `{VIEW}` | `front view` — or `back view, seen from behind` (second image for Meshy multi-image) |
| `{REFERENCE}` | Empty line for a new character. With a reference image attached (image-to-image): `Same man as the reference image: same face, hair, beard, skin tone and body proportions.` |
| `{OUTFIT}` | Base hero: `Shirtless. Wearing only plain knee-length undyed rough linen trousers that fit close to the legs, held by a simple cord at the waist. Barefoot. No armor, no belt pouches, no jewelry.` |

### Writing `{OUTFIT}`

Two or three sentences: **each garment's material + fit + one wear cue**, head to toe. Rules come
from what image-to-3D and auto-rigging can handle:

- **Close-fitting only.** Loose robes, skirts, tabards past mid-thigh and capes fuse the legs or
  arms into one blob and rig badly. Capes / cloaks are separate assets.
- **Keep the armpits, the gap between the legs and the hands clear** — no huge pauldrons, no bulky
  sleeves at the wrist.
- **No helmet or hood** when the face must stay the same (helmets are rigid socket items —
  `EquipmentVisuals._helmetSocket`).
- **End with a neck cue** (`a padded leather collar`, `a mail coif lowered around the neck`) — a
  collar hides the seam if the head is later swapped onto another body (see `PIPELINE.md` → *Head / body split*).
- Concrete materials and wear only, never "magical / legendary / epic" (they trigger glow and
  ornament). Muted colors — no saturated dyes.

| Outfit | `{OUTFIT}` |
|--------|------------|
| Leather armor | `Wearing a fitted dark brown boiled-leather cuirass over a short-sleeved padded linen gambeson, close-fitting dark wool trousers and knee-high laced leather boots. Plain leather bracers on the forearms, a thick leather collar around the neck. Scuffed and stained with use.` |
| Light mail | `Wearing a short-sleeved iron mail shirt reaching mid-thigh over a padded gambeson, belted at the waist, fitted leather trousers and plain leather boots. A lowered mail coif around the neck. Dull, slightly rusted iron.` |

---

## Face Portrait Prompt (NPC portrait faces → `make_head_variant.py` `portrait`)

Two images per NPC, a front and a side profile of the same man. They feed MediaPipe landmarks (shape) and a texture
projection (face detail), so they are written for **measurement**, not mood. Keep every line verbatim; only
`{VIEW}`, `{FACE}` and the reference line change. Generate the front first, then the side **image-to-image from
the front** so it is the same man. Save as `Tools/Blender/configs/heads/refs/<name>_front.png` / `<name>_side.png`
(square, ≥ 1024 px).

```
Head-and-shoulders photographic portrait, {VIEW}, of a realistic adult man for a dark medieval fantasy RPG
in the style of Gothic 1 and 2.
{REFERENCE}
{FACE}
Neutral relaxed expression, mouth closed, eyes open looking straight ahead, head level, not tilted.
Forehead, eyebrows, ears and jawline fully visible, nothing covering the face, no hood, no hat, no jewelry.
Bare neck and shoulders, no clothing visible.
Realistic skin texture with pores, natural muted skin colour, no makeup.
Flat, even, shadowless studio lighting from the front, no rim light, no dramatic shadows, no specular shine.
Long-lens orthographic-like camera at eye level with no perspective distortion, head centered and filling
about two thirds of the image height, with margin above the hair.
Plain solid light gray background, no text, no frame.
```

| Slot | Value |
|------|-------|
| `{VIEW}` | `straight front view, face square to the camera` — or `exact side profile view, facing left, only one eye visible` |
| `{REFERENCE}` | Front: empty line. Side: `Same man as the reference image: same face, head shape, hair, beard, scars and skin.` |
| `{FACE}` | Age, build of the face (jaw, cheekbones, brow, nose, lips, eyes), then hair / beard, then marks. Sides are the **man's own** left / right. Concrete shapes only, no qualities ("handsome", "menacing"). Hair must match the head config's scalp paint (the projection stops at the hairline). |
