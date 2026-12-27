# NPC Heads and Skin — head variants, portrait faces, Meshy heads, talking heads, skin tones

> Read when making or editing an NPC head (painted variant, portrait face, Meshy head or talking head), its skin mask, or skin tones
> (`SG_SkinLit`, `SkinToneSO`). **NPCs wear talking heads** (*NPC talking heads* below): the other kinds are only their sources.
> Run the portrait flow with `/characters:portrait-face`. Portrait prompt: `CLAUDE.md` → *Face Portrait Prompt*; neck contract: `PIPELINE.md` → *Head / body split*.

---

## NPC head variants (spec-npc-head-variants)

Per-NPC faces derived from the neck-prepared base head, with no new geometry: reshaping plus repainting a copy of the
skin texture. The painted skin keeps the base hero's colour; per-NPC skin colour comes from *NPC skin tones* below.
Every variant head has its own skin mask (spec-npc-faces-second-batch), so a variant face takes the NPC's tone like the
body; hair, beard, eyes and ink keep their colour.

1. **Config:** `Tools/Blender/configs/heads/<name>.json`. `deforms` = soft ellipsoid scale / offset regions (jaw, brow,
   nose, cheeks, skull). `paint` = layers `skin` (bald / receding / shaved), `grey` / `tint` (hair recolour), `fill`
   (beard, scar), `darken` (eye bags), `iris` (eye colour), `decal` (image projected along ±X: the Company neck brand);
   any layer takes `noise`, `detail`, `mirror_x`, `exclude`; an ellipsoid takes `rot_y` (degrees, tilt in the face
   plane: diagonal scars). Each layer also sets the **skin weight** of the texels it paints (see the mask gotchas below):
   per-op default, or `skin` 0–1 (scars 0.5, freckles 0.8, bruises 0.4 keep part of their hue once toned). Optional
   `preview_tone` (`#RRGGBB`) renders the mockup through the `SG_SkinLit` maths. Recolour the brows (`BROW` region)
   whenever the hair colour changes.
2. **Mockup:** `Tools/Blender/make_head_variant.py` `run(config)` renders front / ¾ / side / eye close-up to
   `Temp/HeadVariants/`. Get approval, then `run(config, export=True)` → `models/heads/<Name>/Head_<Name>.fbx` +
   `T_Head_<Name>_BaseColor.png` + `T_SkinMask_Head_<Name>.png`. `export=["mask"]` / `["texture", "mask"]` rewrites only
   those files (a shipped head's FBX never needs re-exporting for a paint or mask change). Renders include a left-neck
   close-up (brand side).
3. **Bake:** `Tools/Characters/Bake Head Variants` (`SkinnedHeadVariantBaker.BakeAll()`) bakes every `heads/` folder against
   the canonical target. It validates the exact join with the canonical body (baked in memory from `base hero split.fbx`;
   `base_hero_body_baked` is the v2 body, whose seam matches that ring) plus neck UV and bind space, then
   writes `Head_<Name>_baked.asset`, `M_Head_<Name>.mat` (copy of `M_TestBaseHero` with the variant texture, the variant's
   mask imported Single Channel R / linear, and the **base** `_SkinRefLuminance`: same tone transform on both sides of the
   neck seam) and
   `Data/Characters/Heads/HeadAppearance_<Name>.asset`.
4. **Assign:** `NPCEntity._head`. `NpcHeadAppearance` on `NPC_base Variant` swaps the Head SMR in `Awake`.
5. **Verify:** `Tools/Blender/verify_head_variants.cs` (posed join gap + neck / portrait sheets, bare and Company armor);
   `Tools/Blender/verify_head_tones.cs` (untoned diff of every head = 0, tone sheet of each planned face + tone).

Landmarks (game metres, face toward −Y in Blender): seam 1.585, chin underside ≈ 1.595, mouth line ≈ 1.648 (lower lip
1.638–1.648, upper lip to ≈ 1.653, under the nose ≈ 1.669, corners x ±0.025; measured with marker `fill` lines), nose tip 1.68,
iris centres x ±0.0353 / z 1.7197 (r ≈ 3 mm), brows z 1.735, crown 1.86; side of the neck x ≈ 0.062 at y 0–0.03,
z 1.60–1.64 (the Company collar hides everything below z ≈ 1.615 from the side: keep a neck decal above it).
Shipped heads: the `HeadAppearanceSO` assets in `Data/Characters/Heads/` (who uses which: `NPCEntity.Head` / `_head`).
Several NPCs can wear the same head (the four site leads and the sandbox NPCs borrow one). Company brand only on the rank-and-file guards' heads, not on the Warden (officer).

Gotchas:
- Frozen = within 12 mm of any vertex at or below the seam (distance-based; the chin overhangs the neck).
  Read smooth normals from a mesh **copy**: zeroing custom normals on the real mesh re-bases its fans and shifts the
  frozen normals by ~1°.
- The Meshy atlas is fragmented, so painting goes through a baked texel → rest-position map (`Temp/HeadVariants/_posmap.npz`).
  Coverage comes from a margin-0 **colour** bake (Cycles fills alpha over the whole image), dilated 3 px, minus every
  texel a body face covers (otherwise speckles appear on the chest).
- Base hair is about 0.4 luminance darker than skin, and its edges are blurred. Recolour hair as a skin/hair mix with a
  luminance ratio capped at 1, or the hairline gets a light halo or a cyan cast.
- Shape changes above ~9 mm stretch the texture's eye / nose detail (painted variants). Portrait faces re-project
  the texture after the warp, so they go further (see *NPC portrait faces*). For bigger silhouettes, use new geometry
  (image-to-3D + fitting).
- **Head masks:** the skin weight starts from the **unblurred** base head rule (`_base_head_skin`, shared with
  `make_skin_masks.py`) and is blurred once at the end. Tracking from the blurred base PNG leaves a half-masked, untoned
  band wherever paint moves a hair edge (receding / shaved hairlines).
- Mixed hair / skin edge texels: for **dark** hair, tone everything but clearly-hair texels (toning a mixed texel keeps it
  dark; leaving it untoned shows its light skin share as a halo on dark tones). For **light** hair (blonde, grey, white),
  the reverse: a toned light texel turns tone-coloured (salmon band on Deep), so a noticeable hair share stays untoned.
  `grey` / `tint` pick the range from the hair colour's lightness (`skin_hair_range` overrides).
- **Moustache:** a `fill` between the upper lip (≈ 1.653) and the nose (≈ 1.669), excluding the upper lip, with `noise` +
  `detail` (a flat fill reads as a painted bar); drooping ends = a small tilted ellipsoid per side at x ≈ 0.026 (`workerc.json`).
- The base hero's sideburn keeps a dark front edge, temple to jaw angle, that `skin` clears with `hair_range` [0.02, 0.1] miss:
  a tight `[0.0, 0.04]` clear over it (`workera.json`). A large sideburn tint region shows the base sideburn's blocky shape.
- Light / red hair: also recolour the base hero's jaw beard shadow, or a brown "beard" shows under blonde hair.
  Clean-shaven = a `skin` layer with a tight `hair_range` over the jaw and lower sideburns (see `dockguard.json`).
- The Blender mockup lights wash Fair / Olive out (both are lighter than the base hero's average skin); judge tones on
  the Unity sheet (`verify_head_tones.cs`).

---

## NPC portrait faces (spec-npc-portrait-faces)

Run it end to end with `/characters:portrait-face [NPC]` (prompts → landmarks → config → mockups → bake → verify).

Fixes the "same man, different hair" look: the face's eyes, nose, lips and skin come from a portrait instead of the
shared Meshy texture, and its shape follows the portrait's landmarks. Same neck contract (`PIPELINE.md` → *Head / body split*) and bake as the head variants
above.

1. **Portraits:** prompts from `CLAUDE.md` → *Face Portrait Prompt* (the filled `{FACE}` lines are kept in `refs/PROMPTS.md`);
   the user generates `refs/<name>_front.png` and `refs/<name>_side.png` (side made image-to-image from the front),
   8-bit PNG, face pointing left on the side image.
2. **Landmarks:** `uv run Tools/FaceRef/face_landmarks.py <front> <side> --out
   Tools/Blender/configs/heads/refs/<name>_landmarks.json`. Check the `_debug_front` / `_debug_side` overlays (gitignored).
   Base landmarks (`refs/_base_landmarks.json`) come from `render_base_refs()` (flat ortho renders of the base head); redo
   them only if the base head changes.
3. **Config:** `"portrait": {"landmarks": ".../refs/<name>_landmarks.json"}` (+ overrides of `PORTRAIT_DEFAULTS`), `deforms: []`,
   paint only for what the portrait doesn't cover: scalp hair, the back of the head, sideburns. Clear the base hero's own
   sideburn with a `skin` layer if the portrait has none (`tam.json`).
4. Then mockup → export → `Bake Head Variants` → `verify_head_variants.cs` / `verify_head_tones.cs`, as for any variant.

How it works (`make_head_variant.py`, portrait section):
- **Shape:** front landmarks are aligned on the eye corners + nasion (so the face's own proportions survive), then a 3D
  RBF warp (kernel r + affine, ~130 landmark anchors ray-cast on the base head) moves them; back of the skull and crown
  pinned, the neck held by the freeze weight. Ears and the back of the head are not anchored. Depth: midline landmarks follow the side profile
  (scaled crown → nose tip, calibrated on the base), re-centred on the median, capped at `max_depth_mm` (8), chin underside
  skipped. Whole warp capped at `max_mm` (25).
- **Texture:** front portrait where the face points forward (MediaPipe oval, raised to the hairline; tight edge at the
  jaw, wide at the forehead), side profile on the cheeks / jaw below the eyes (both sides unless `side_mirror` is off),
  painted texture elsewhere. Lighting
  gradients divided out (`delight`). Only **skin** texels move to the base skin colour (they get toned in game); hair,
  beard and eyes keep the portrait's colour. Skin weight (the mask) from the portrait: eyes 0, lips 0.7.

Gotchas:
- **Seam tolerance:** the neck ring is stored at z = 1.5850001, so a strict `<= 1.585` test left it out of the frozen seed
  and a large warp moved it ~0.3 mm (bake: "No compatible opposite vertex"). Portrait configs seed within `SEAM_TOL_M`
  (legacy configs keep the strict seed, so they regenerate unchanged); `run()` fails on any config if the ring moves.
- **Side mirroring:** the side projection ignores x, so the profile (the man's left) also lands on his right cheek. Set
  `"side_mirror": false` when a one-sided mark (scar, bruise) falls in the side region (cheeks / jaw, below the eyes).
- **Inputs are checked against their landmarks:** a portrait replaced or resized after `face_landmarks.py` ran is refused
  (size mismatch). The landmark tool refuses a profile with no nose point on its left edge (facing right: mirror it),
  a crown or nose touching the image edge, and zero or several faces. Always look at the `_debug_side` overlay: the nose
  tip window is a fraction of the image height, so a jutting beard or chest can win it on loose framing.
- **Generated profiles are not exact** (slight pitch, a brow level with the nose tip): never trust a single profile point.
  A nasion-based scale was 1.7x off on the Warden (broken nose). Crown → tip is robust.
- Side exposure: match skin to skin (lighter half of each projection). Matching on the overlap band uses the front's
  shaded grazing edge and darkens the side.
- Per-channel std matching tints dark hair teal; auto contrast overshoots. Use white balance + mean luminance only.
- Identity test: `_base_landmarks.json` as its own portrait → warp 0, texture within ~1.3/255 of the base.
- Blender lights wash out Fair tones; judge on the Unity sheet.
- **Base hero beard / sideburn behind the side projection:** the side region stops in front of the ear, so the base
  hero's own sideburn and jaw-angle beard survive there. A `grey` / `tint` beard or sideburn layer recolours them into a
  light band (white hair: a white stripe at the jaw angle). When the portrait shows skin there, clear them first with
  `skin` + `hair_only` layers (one over the sideburn, one centred on the jaw angle ≈ x 0.066, y −0.04, z 1.625), placed
  **before** the beard layer (`tentmate.json`). Light hair: keep `grey` `contrast` ≤ 0.5 or the base hair's dark detail
  shows as speckles.
- **Throat stubble belongs to the body:** the grey stubble under the jaw continues below the seam in the body texture,
  so clearing it with a head `skin` layer leaves a hard line at z 1.585 (tried on Tob). Leave it; every NPC on this body
  has it.
- **High hairline** (receding, combed back): raise `forehead_extend_m` (Silas 0.05) so the portrait's own forehead and
  hairline are projected; with the default 0.02 the band between the oval and the cleared base hair shows as a light stripe.
- **Soft round face:** the default `facing` [0.25, 0.55] projects the portrait's shaded cheek edge, a dark grey band on the
  3/4 view; `[0.4, 0.7]` leaves those texels to the side projection (Silas). A clean-shaven jowl also needs the base
  beard cleared under the jaw sides down to the seam (`z_above` [1.5855, 1.59]), or it reads as a chinstrap.
- `run()` renders only the man's left; to see his right, exec the script with `("r34", -40), ("rside", -90)` added to
  the `_render` angle tuple in memory (rendering after `run()` returns gives magenta: the preview image is freed).

---

## NPC Meshy heads (spec-npc-meshy-heads)

Run it end to end with `/characters:meshy-head [NPC]` (cost → generate → trim → refs / landmarks → ear fit → bake → verify → assign).

A Meshy multi-image-to-3D head, made from the NPC's existing `refs/` front + side portraits, is used as a **shape +
texture source only**: never rigged, never shipped as a mesh. The canonical head is shrinkwrapped onto it (neck frozen)
and its colours are baked into the canonical UVs, so the export, `Bake Head Variants`, skin mask, tones and verify
scripts are those of every other head. `StorekeeperMeshy`, `TamMeshy`,
`TentMateMeshy`, `WardenMeshy`: no longer worn, they are the sources of the talking heads (below); configs `configs/heads/<name>meshy.json`. The portrait
heads they replaced stay shipped, unused.

1. **Generate:** `meshy_multi_image_to_3d` with `[<name>_front, <name>_side]`, `meshy-7.1` + texture `meshy-7` 4K,
   `remove_lighting`, GLB (30 credits; rules in `.claude/rules/meshy-mcp.md`). Download to the scratchpad.
2. **Trim:** `meshy_trim_source(glb, "Tools/Blender/sources/meshy_heads/<name>", keep_above=-0.45, stem="<name>_meshy")`
   → `<stem>.obj` (200k faces, LFS) + `<stem>_BaseColor.png` (2048). The raw GLB (~60 MB) is not kept.
3. **Refs:** `render_meshy_refs(config)` → `refs/<stem>_front.png` / `_side.png` / `_frame.json` (flat ortho renders framed
   on the source's own bbox; the frame stores hashes of the source and both renders, and old landmarks are deleted),
   then `uv run Tools/FaceRef/face_landmarks.py refs/<stem>_front.png --front-only --out refs/<stem>_landmarks.json`
   (the fit uses the front only; the profile detector is tuned for portrait framing and refused TentMate's render). `run()` refuses a changed
   source or render.
4. **Config:** `"meshy": {"source", "texture", "landmarks"}` (+ `MESHY_DEFAULTS` overrides), `paint: []`. Then mockup →
   export → bake → verify, as for any variant (`<Name>_meshy.png` sheet = mockups beside the Meshy renders).

How it works (`make_head_variant.py`, meshy section): front similarity on eye corners + nasion (as portraits, scale
applied to depth too; `head_ratio_range` refuses an aligned head whose crown-above-eyes is off by more than 0.7–1.4×)
+ a depth offset (median front-plane gap over the upper face, `depth_band_m`, so a sculpted beard does not bias it;
`skin_patches` overrides the forehead / cheek colour patches); every moving vertex goes to the nearest
surface hit along ± its normal (`ray_mm`), Laplacian-smoothed, capped at `max_mm`. Texels take the colour of their nearest
point on the aligned source; inside the eyes (`eye_front_scale` × the skin-mask eye ellipsoids) a straight front
projection instead. Skin moves to the base skin colour (white balance + luminance from forehead / cheek patches, as
portraits), fading to the painted base over `seam_fade_m` (1.585 → 1.61) so the neck matches the body.

Gotchas:
- **Ears:** a Meshy ear does not sit where the base ear does (Storekeeper 19, TentMate 20, Tam and Warden 15 mm lower) and nearest-point prints it on the
  skull. Exclude the base ears from the shrinkwrap (`meshy.exclude`) and move them with a `deforms` offset (wide region,
  rz ≈ 0.14, or the ear is squashed). Measure on a side overlay of the aligned source vs the base head (ortho 0.36 m).
- **Eyes:** nearest-point on the base eyeball stretches the Meshy iris into a dark blot: hence the front projection.
  Meshy heads also skip `_paint`'s forced eye zero (`force_eyes=False`): the Meshy lids cover part of the base eyeball,
  and forced untoned they show as dark rings on Fair / pale rings on Deep. Sclera and grey hair stay untoned through the
  skin weight instead (much lighter than the skin **and** neutral grey; a plain brightness test leaves skin highlights
  untoned: blotches on Fair).
- Judge tones on a Unity sheet with a **light** tone too (Fair): a Deep-only check hides untoned texels.
- `verify_head_tones.cs` on a fresh preview scene can report a large untoned diff on the first head rendered (Bandit,
  227/255) that a second pass shows as 0: re-check per head before blaming a mask.

---

## NPC talking heads (spec-npc-talking-head-prototype, spec-npc-talking-heads-batch-1, -2)

**Rule: every head put on an NPC is a talking head** (it blinks, looks at the player, moves its lips). A painted, portrait or Meshy head is
its source: exported and baked, never assigned. `/characters:portrait-face` and `/characters:meshy-head` end with the steps below.
An NPC without a face of their own borrows one of the talking heads listed here.

Shipped: `TamTalking` (NPC_BeatenWorker), `WardenTalking`, `TentMateTalking`, `StorekeeperTalking` from their Meshy
sources; `Cook`, `Blacksmith` (+ the sandbox NPCs), `Brann` (NPC_StashOwner), `Harl` (NPC_RacketGuard), `DockGuard`,
`GuardLeft`, `GuardRight` (+ TimberBoss), `WarehouseGuard` (+ FarmReeve), `Bandit` (+ QuarryOverseer), `Tob` (NPC_KitchenHand) + `Talking` from the
head they wore. Since spec-camp-worker-roster also `EbbTalking` and `SilasTalking` (portrait sources `ebb` / `silas`) and the generic
`WorkerA..DTalking` / `GuardA..BTalking` (painted sources with deforms, guards branded), worn by the camp work gangs and guards
(cast in `Data/NPCs/CampWorker/CLAUDE.md`, `CampGuard/CLAUDE.md`), and `JeanTalking`, `GormTalking`, `CassiusTalking` (portrait sources) for the pit's fighters. `CorvinTalking` (NPC_LeadHunter, portrait source `corvin`, 2026-12-26). For the camp cast: `InnkeeperTalking`, `DoctorTalking`, the generic `WorkerE..GTalking` (E, B also worn by the two hunters) and `GuardC..DTalking` (portrait sources; baked by `Tools/NPCs/1. Bake Camp Cast Heads`). The older heads stay as shape and colour source, and to go back (`_head` on the NPC): they share a closed
mesh with a painted mouth and lids, so they can't talk. This is **another base head** (MakeHuman, CC0: mouth interior, teeth, tongue, eyeballs) on the same neck ring.

1. Config `configs/heads/<npc>talking.json`: `"extends": "tamtalking.json"`, `name` (`<Npc>Talking`, the `<Name>` below), `base_config` = the NPC's *meshy* config
   (none: see the shipped-head route below),
   `fit.skull_from: "today"`, and his own `paint.iris` / `iris_inner` (and `sclera`): match the eyes of the head he wears today.
2. `blender -b --factory-startup -P Tools/Blender/make_talking_head.py -- Tools/Blender/configs/heads/<npc>talking.json` (~2.5 min,
   several at once are fine) → `Temp/TalkingHead/<Name>/_neutral.png` (today above, new below) and `_poses.png`. Show the user
   both before Unity. `--export` writes the files.
3. `SkinnedHeadVariantBaker.BakeOne("<Name>")`, or `Tools/Characters/Bake Head Variants` for all. Refresh Unity first, or a re-exported
   FBX bakes as it was before. The bake saves every unsaved asset.
4. `HeadAppearance_<Name>`: set `_face` to `FaceAnimationConfig` (blend shapes and `_face` go together, tested); `_head` on the NPC.
5. `Tools/Audio/Make Lip Sync Data` on the NPC's voice (`Scripts/Audio/CLAUDE.md` → Lip sync).
6. Tests: the NPC's head in `NpcHeadAppearanceTests` (`Assigned`), the material count in `NpcSkinToneTests` (+1 per new `M_Head_*`: a new
   source counts too).
7. Checks: `verify_head_variants.cs` (posed join gap ≤ 0.02 mm), `verify_head_tones.cs` (untoned diff 0/255; old and new head in the NPC's
   tone, dressed in what they wear, from the back and side), the EditMode tests, then a voiced line and a blink in game.

**The source changed** (portrait redone, a Meshy head bought for someone who already talks): point `base_config` at the new source
(for a *meshy* one add `fit.skull_from: "today"`), then redo steps 2, 3 and 7. `_head` stays: the talking head keeps its name.

- Shapes: `Mouth_A`–`Mouth_H` (Rhubarb's letters), `Blink`, `LookLeft/Right/Up/Down` (the character's own left / right),
  `Smile`, `Sad`. 100 = the intended maximum. The baker refuses a shape that moves anything at or below the neck ring.
- **One normal map for all:** `heads/T_TalkingHead_Normal.png` (2048, ~5.3 MB on the GPU), flat except for the neck, whose texels
  sit at the same place in every head. The script keeps each head's own UV islands out of that area and refuses a layout that
  touches it; the baker refuses to bake without the map. If the base hero's neck or its normal map changes, rewrite it
  with `--shared-normal` and rebuild **every** talking head (`--export` refuses an out-of-date map).
- Cost: 11,044 triangles and 2.1 MB of mesh (Meshy heads: 6,380 and 0.9 MB). Frame cost about that of a still head (40 on
  screen, in the editor: within the noise); `NpcFace` ~1 µs, no allocation.
- **Ears and skull:** hair that bulges over a Meshy ear hides its top (torn or pointed ears), and the Warden's source has a dent in
  the crown. `skull_from: "today"` takes both from the head worn today, which already bridges them. Tam keeps `"source"`.
- **Jaw folds when the mouth opens:** a landmark at the jaw's edge can miss the face and land on the neck (TentMate: 47 and
  69 mm back). The fit skips any landmark that moves more than `LANDMARK_DEPTH_M` front to back: check `_poses.png` there.
- **The jaw:** MakeHuman's jaw edge sits higher than ours and reads as a mask over the face. `fit.jaw` relaxes that zone
  and projects it back on today's head; check the three-quarter view first.
- **Imported corner normals are in the object's axes** (the FBX rotation): use `world_normals()` when comparing with the neck.
- Beard and lips are painted from the closed mouth; the mouth interior has UVs of its own: no smearing at full opening.

### A head without a Meshy source: the shipped head as source

For a painted variant or a portrait head (`base_config` without a `meshy` block), no purchase needed: the script takes shape, landmarks,
colours and skin mask from the shipped head. The new face is as soft as the old one; buy a Meshy head (30 credits) only for a man
who should look **sharper**. A new portrait head (`/characters:portrait-face`) gets its talking version the same way.

- Config: `extends`, `name`, `base_config` and `paint.iris` / `iris_inner`; `skull_from` has no effect here. A painted head states its eye
  colour in its `iris` paint layer. A very dark iris hides the pupil: lighten it a little (WarehouseGuard, Tob).
- The script rebuilds the shipped shape from its config and refuses to go on if it isn't the one in the shipped FBX (a config
  edited after its export would give another man): export that head again first.
- **Ear lobes:** the ear is matched on eight outline points (`EAR_OUTLINE`), not on its extremes, which miss the MakeHuman lobe and leave it as
  a spike; `EAR_LOBE` keeps the shrinkwrap and the jaw off it.
- **Neck and collars:** the MakeHuman faces are large and bridge the hollow of the neck, up to 4 mm outside the shipped surface: skin came out
  through the Company collar. `NECK_TUCK` holds the sides and back inside it (`mesh.neck_outside_mm` in the report: before, after;
  the second must be about 0; the front, under the jaw, is neither held nor measured). The Meshy route doesn't do it.
  Check every head someone wears with a collar on the **dressed** columns of the Unity sheets, from the back and the side.
- **Eyelids:** the shipped mask leaves an untoned oval around the painted eyes, which showed as pale crescents on a blink of a toned
  man: the script fills it from the skin beside it.

## NPC skin tones (spec-npc-skin-tones)

Skin colour is a shader parameter, not a texture: no per-tone textures or material assets.

- **Shader:** `Assets/_Game/Shaders/SG_SkinLit.shadergraph` (`Game/SG_SkinLit`, URP Lit target, Lit property names) +
  `_SkinMask` (R8, 1 = skin), `_SkinTone`, `_SkinToneStrength` (0 = untoned), `_SkinRefLuminance`. Masked texels become
  `tone × luminance / ref` (detail kept), so average skin lands exactly on the tone colour. Untoned it renders
  pixel-identical to URP Lit. Used by `M_BaseHeroV2Body` (v2 body + grafted outfit hands), `M_TestBaseHero` (base head +
  the v2 body's neck band), every `M_Head_*` (own mask, base ref luminance) and
  `M_CompanyGrunt`. Generated by a scratch script from the Shader Graph sample `DefaultMaterial` (Lit blocks + one inline
  Custom Function); edit it in the Shader Graph window.
- **Masks:** `Tools/Blender/make_skin_masks.py` + `configs/skin_masks.json` → `T_SkinMask_BaseHero.png`,
  `T_SkinMask_BaseHeroV2.png` (`bodies` entry: same trouser rule, neck-band faces skipped; `run(cfg, only=["BaseHeroV2"])`,
  then copy `ref_luminance` into `BaseHeroV2Applier.SKIN_REF_LUMINANCE` and re-apply),
  `T_SkinMask_CompanyGrunt.png` (import: Single Channel Red, not sRGB). Body = everything outside the trouser band
  (hem 0.28–0.31 m, waist 1.00–1.09 m, where saturation decides: the waistline isn't level); head = all but eyes and
  clearly dark hair; outfit = vertices weighted to hand / finger bones. Copy each printed `ref_luminance` to its material's
  `_SkinRefLuminance`. **New outfit that shows skin:** add an `armor` entry, run, assign the mask + ref luminance — any number
  of tones then works on it.
- **Tones:** `SkinToneSO` (`Data/Characters/SkinTones/Tone_*`: Fair `#CFA58A`, Olive `#B08A66`, Weathered `#A8704E`, Deep
  `#5A3A28`) on `NPCEntity._skinTone`. Runtime: `NpcSkinTone` (on `NPC_base Variant`) → `SkinToneMaterials` (static cache,
  one material copy per source × tone, SRP Batcher-safe). Which NPC uses which
  tone: `NPCEntity.SkinTone` / `_skinTone` on each `NPC_*.asset` (null = untoned; every baked head is toneable).
- **Verify:** `Tools/Blender/verify_skin_tones.cs` → `Temp/SkinTones/` (untoned diff must be 0).

Gotchas:
- The head's inset neck stump reuses the body's skin UVs: shared texels follow the body rule. Subtracting both
  coverages from each other leaves an untoned collar band on the chest.
- Excluding hair too eagerly (soft threshold near skin luminance) leaves a light halo at the hairline on dark tones.
  Exclude only clearly dark hair (≥ 35–55 % darker than the forehead): dark hair stays dark when toned.
- Blender: set a generated image's colour space **before** writing its pixels; changing it afterwards resets the buffer
  (the PNG saves all black).
- Editor preview renders: set `ShaderUtil.allowAsyncCompilation = false`, or a not-yet-compiled Shader Graph variant
  renders nothing on its first use.
