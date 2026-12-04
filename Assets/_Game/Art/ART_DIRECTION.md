# ART_DIRECTION.md — Echoes of the Fallen

> Shared art direction for every visual asset: icons, UI, characters, models, textures, environment.
> Read it **before writing any image / 3D generation prompt or designing an asset**. Prompt
> *templates* live in the folder CLAUDE.md that owns each asset type (index at the bottom); this file
> holds the "why" and the shared vocabulary they are built from.
> Source of truth: `_bmad-output/gdd.md` → *Art and Audio Direction* → *Art Style*. If the GDD
> changes, update this file and then the templates.

---

## Identity in One Paragraph

A **realistic, dark medieval fantasy** world in the spirit of **Gothic 1 & 2**. Grounded, lived-in,
worn and functional — never polished, heroic or glamorous. Atmosphere and believability beat
spectacle: things look like someone made them, used them and repaired them. Magic is rare and
physical (ore, runes, stained glass), not glowing particle effects. Magic that gives light (the Light
spell) is a light source, not a show: a plain warm or cold glow with a physical cue, no particle orb,
no sparkle.

**References:** Gothic 1 & 2 (primary — mood, materials, UI sobriety). In-engine references:
Kingdom Come: Deliverance (material realism), Gothic 1 Remake (colour grade, fog, night darkness).
Cautionary reference: Of Ash and Steel's launch look, which its developers judged "too dull and
noisy" and relit — muted must never turn murky.

---

## Pillars

| Pillar | Means | Never |
|--------|-------|-------|
| **Grounded** | Realistic proportions, plausible construction, materials with weight | Oversized weapons, giant pauldrons, cartoon proportions |
| **Worn** | Scratches, rust, stains, frayed edges, patched repairs | Pristine, shiny, factory-new surfaces |
| **Functional** | Every object looks like it has a job; a guard looks practical, a farmer weathered | Decorative excess, gold filigree, gemstones, heraldic bling |
| **Muted** | Earthy, desaturated palette; warm firelight is the only strong accent | Saturated or vibrant colors, neon, rainbow rarity tiers |
| **Diegetic** | Information looks like it belongs to the world (parchment, wood, iron) | Floating icons, glowing quest items, sci-fi / mobile-game UI |

---

## Palette

Muted and earthy. The hex values are **reference swatches** for UI and material tuning, not a locked
palette — stay in their neighbourhood.

| Family | Use | Reference swatches |
|--------|-----|--------------------|
| Earth browns | Wood, leather, soil, UI panels | `#2B2118` `#4A3828` `#6B5440` |
| Stone grays | Rock, iron, walls, neutral UI | `#2E2E2C` `#55534E` `#807C74` |
| Mossy greens | Foliage, moss, cloth dyes | `#3A4230` `#5A6346` |
| Night blues | Night sky, shadows, cold light | `#1E2533` `#34405A` |
| Bone / parchment | Paper, bone, UI text | `#D8CCB0` `#B8A988` |
| Fire / torch | Warm light, embers — the only "hot" accent | `#C27A3A` `#E0A35A` |
| Dull brass | UI selection / highlight, fittings | `#8C7343` |
| Dried blood | Health, danger, illegal actions | `#7A2A22` |

Rules: no pure black or pure white — night scenes included, the moonlight floor relies on it; no
saturated hues; accents are small and earned (torchlight, a selected slot, a health bar).

---

## Materials Vocabulary

Name **concrete materials**, then **form**, then **one or two wear cues**. This is the core prompt rule
for every asset type.

- **Metals:** aged iron, blackened iron, dull steel, rusted iron, tarnished bronze, dull brass.
- **Organics:** dark leather, boiled leather, rough undyed linen, coarse wool, fur, bone, horn.
- **Wood:** weathered wood, dark oak, split planks, pitch-stained timber.
- **Stone / earth:** rough-cut stone, mossy rock, packed dirt, clay, raw ore.
- **Paper:** aged parchment, cracked wax seals, faded ink.
- **Wear cues:** scratched, chipped, rust spots, stained, frayed, patched, soot-darkened, sun-worn.

**Banned words** in any prompt: *magical, legendary, epic, glowing, mystical, ornate, heroic,
shiny, vibrant, sparkle*. They trigger glow, particles and ornament. Express magic with a **physical
cue** instead (dull-blue ore, faded runes scratched into wood, a cracked stone with veins).

---

## Lighting

- **World:** dynamic day/night, dramatic directional sun filtered through canopies; overcast, rain and
  fog shift the mood, and each region has its own fog. Interiors and night are lit by fire and torches
  (warm vs. cold-blue contrast). Nights are dark enough that a torch or the Light spell matters, but
  moonlight keeps terrain silhouettes readable. Interiors, caves and mines are each lit and exposed on
  their own. Full in-engine rules: *In-Engine Look* below.
- **2D assets vs. in-engine:** the "no bloom / no glow" rules below apply to generated 2D images
  (icons, illustrations, sprites, concept sheets). In-engine bloom stays, at a player-set intensity.
- **Item icons:** soft warm light from the **upper left**, like torchlight; subtle shadows on the object only;
  no rim light, no lens flare, no bloom.
- **UI sprites:** flat, even light with no baked highlights or shadows — Unity tints and stretches them
  (`Art/UI/CLAUDE.md`).
- **3D generation inputs** (concept sheets for image-to-3D): flat, even, shadowless studio light — the
  mesh needs readable geometry, the mood comes from in-engine lighting.

---

## In-Engine Look

How the game looks on screen: grade, fog, night, exposure, screen effects. Source: GDD *Art Style* →
*In-Engine Look* (v1.1), drawn from the look research
(`_bmad-output/planning-artifacts/research/competitive-rendering-and-post-processing-look-of-go-2026-12-04/`).
Atmosphere is where the visual effort goes.

- **Grade:** muted and contrast-forward — desaturated, warm firelight against cold shadows.
- **Readable values:** paths, doors and camp layouts stand out from their surroundings **in value**
  (light vs. dark), not in hue. Check a new area in greyscale: if the way through or a door disappears,
  fix the materials, light or ground before touching the grade. This is what lets the world guide the
  player without markers (*Diegetic*).
- **Fog is the signature:** each region has its own fog and grade identity; rain and storms thicken
  the fog. Fog density stays tunable late — expect to retune each region after playtests.
- **Night:** dark enough that a torch or the Light spell matters; moonlight stays just bright enough
  to read terrain silhouettes. The player has a brightness setting and a night-brightness setting.
- **Interiors, caves, mines:** exposure is set by hand per zone, never adapted automatically; each
  gets its own brightness and grade.
- **Screen effects:** little or no film grain, chromatic aberration or heavy vignette by default.
  Player toggles for motion blur, depth of field, film grain and vignette, plus a bloom intensity setting.
- **Effects:** restrained. Magic is rare and weighty — a cast is an event, not a stream of particles.
  Blood stays on wounded characters, enemies and player alike. Weather drives fog.

Implementation (Volume profiles, the fog feature — URP 17 has no volumetric fog, a known risk — and
GI) belongs to a `gds-quick-dev` spec, not here.

---

## By Asset Type

### Item icons
Single object, centered, three-quarter view, crisp silhouette, hand-painted realistic look, flat
neutral gray background. Consistency across the set beats individual beauty. Template:
`Art/UI/Items/CLAUDE.md` (`/items:icon-prompt`).

### UI
Sober and diegetic, like Gothic's menus: dark weathered wood / blackened iron frames, aged parchment
and worn leather panels, bone-white readable serif text, dull brass for selection. Minimal and
functional (GDD: *no UI clutter*) — information first, frames thin, no filigree. Never mobile-game
gloss, sci-fi panels or saturated rarity colors. Generated as a small shared set of full-bleed, 9-slice
sprites tinted in Unity — never as screen mockups. Template: `Art/UI/CLAUDE.md` (`/ui:create`).

### Illustrations
Mood art shown in UI (origin pick): painted realistic scenes of the hero, 3:4, medium-full length, absorbed in
what he does, never posing. The one 2D type where scene lighting is wanted: warm firelight against cold daylight,
still no glow or bloom. Template: `Art/UI/Origins/CLAUDE.md`.

### Characters
Realistic adult proportions, weathered commoners rather than heroes; outfits close-fitting, layered,
practical, muted and dirty. Role is readable from clothing (guard = functional armor, farmer = linen
and dirt). Template: `Art/Characters/Humanoids/CLAUDE.md` (`/characters:concept-prompt`); Meshy pipeline:
`Art/Characters/Humanoids/PIPELINE.md`.

### Props, weapons, 3D models
Plausible real-world construction (a sword has a real crossguard and a wrapped grip), believable scale,
modest polycount suited to a PC prototype. Weapons are tools, not trophies — no oversized blades,
no spikes for show. Pipeline: `/items:create`, `Prefabs/Items/CLAUDE.md`.

### Textures & materials
URP Lit, PBR-plausible values. Roughness high on almost everything (leather, wood, cloth, rust);
metals dull, never mirror-like. Albedo desaturated with grime in crevices; no baked strong lighting
in albedo.

### Environment
History in every detail: ruins, repaired fences, worn paths, soot above hearths. Nature is
overgrown and slightly hostile. Act changes are visible (camps, opened gates, scorched areas).
No floating markers or glowing quest objects — the world itself guides the player.

**Ancient ruins** are the one deliberate exception to *Worn*: seamless local grey stone, perfect
circles, razor edges, non-human proportions, no erosion — displaced (tilted, sunk, sheared), never
crumbled, and never figurative. All wear belongs to the natural and human layers on top. Design
language: `Art/Environment/ANCIENT_CIVILIZATION.md`; templates: `Art/Environment/CLAUDE.md`.

---

## Writing Any Prompt — Checklist

1. Open with the style anchor: *"… for a dark medieval fantasy RPG in the style of Gothic 1 and 2."*
2. Describe the subject with **materials + form + wear**, never qualities.
3. Restate the palette: *muted earthy palette … no saturated colors, no glow.*
4. Specify the light for that asset type (see *Lighting*).
5. Specify framing / background required by the pipeline (icon gray, concept-sheet gray, UI sprite
   full-bleed with no background).
6. Keep shared template lines **verbatim** — set consistency comes from identical wording.

---

## Template Index

| Asset | Template (single source of truth) | Command |
|-------|-----------------------------------|---------|
| Item icons | `Art/UI/Items/CLAUDE.md` | `/items:icon-prompt` |
| UI sprites (slots, panels, buttons, bars) | `Art/UI/CLAUDE.md` | `/ui:create` |
| UI filter glyphs (inventory filter tabs) | `Art/UI/Inventory/CLAUDE.md` | — |
| Origin illustrations (hero in his past) | `Art/UI/Origins/CLAUDE.md` | — |
| Character concept sheets | `Art/Characters/Humanoids/CLAUDE.md` | `/characters:concept-prompt` |
| NPC face portraits (front + side, for portrait faces) | `Art/Characters/Humanoids/CLAUDE.md` → *Face Portrait Prompt* | `/characters:portrait-face` |
| Ancient ruins (mood concepts, image-to-3D sheets) | `Art/Environment/CLAUDE.md` (design: `Art/Environment/ANCIENT_CIVILIZATION.md`; look-test batch: `Art/Environment/RUINS_LOOK_TEST.md`) | — |
| Camp kit (wall modules, roofs, custom Blender pieces) | `Art/Environment/Camp/CLAUDE.md` | — |
