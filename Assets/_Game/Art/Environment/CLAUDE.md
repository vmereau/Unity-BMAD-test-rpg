# CLAUDE.md — Assets/_Game/Art/Environment

> Loaded when Claude accesses files in this folder. Environment art: ruins of the ancient civilization; the worker
> camp kit has its own `Camp/CLAUDE.md`.
> **Ancient-civilization direction is open** (`ANCIENT_CIVILIZATION.md`, this folder: what holds, pack pieces allowed
> as placeholders). The templates below follow the archived first pass (v1,
> `_bmad-output/archive/ancient-civilization-design-v1.md`): use them only when the user picks that direction.
> This file holds the prompt templates and the Meshy prop notes.
> Claude writes prompts and save paths only — the user runs image and Meshy generation.

---

## Topic Files

| File | Read when |
|------|-----------|
| `ANCIENT_CIVILIZATION.md` | Before any ruins prompt, ruin piece or placeholder (status, what holds, placeholder packs) |
| `RUINS_LOOK_TEST.md` | Generating or judging look-test batch 1 (M1–M3, P1–P3), filling the verdict log |
| `Cave/CAVE_CONCEPTS.md` | Generating or judging a spider cave artwork (V1–V7), or before building the cave (captures, prompts, build brief, verdicts, as built) |
| `Wilds/STREAM_CONCEPTS.md` | Generating or judging a wilds stream artwork (S1–S5), or before building the cave stream, its ford and footbridge (captures, prompts, build brief, verdicts) |
| `Wilds/LAKE_SHORE_CONCEPTS.md` | Generating or judging a lake shore artwork (B1–B7), or before building the stream's inlet, the night fishing cove, the stele row and the banks (captures, prompts, build brief, verdicts) |
| `Wilds/WOLF_MEADOW_CONCEPTS.md` | Generating or judging a wolf meadow artwork (M1–M6), or before building the wolves' bowl, den, drag trail and the first patch of designed forest (captures, prompts, build brief, verdicts) |
| `Wilds/BLACK_FIRS_CONCEPTS.md` | Generating or judging an artwork of the Felling or the Black Firs (B1–B5), or before building the wood camp, the charcoal clamp or the dark glade (captures, prompts, build brief, as built) |
| `Wilds/OLD_BEECHES_CONCEPTS.md` | Generating or judging an artwork of the Old Beeches (O1–O4), or before building the hunting camp, the old watchtower or the back valley (captures, prompts, build brief, as built) |

---

## Folder Layout

```
Art/Environment/
├── ANCIENT_CIVILIZATION.md      — direction status (open), what holds, placeholders; v1 archived
├── RUINS_LOOK_TEST.md           — look-test batch 1 prompts + verdict log
├── Camp/                        — worker camp kit (own CLAUDE.md)
├── Cave/                        — spider cave: `CaveShell.fbx` (one mesh per part) and the parts file `Cave.json`,
                                   both written by `Source~/build_cave_shell.py` from `wilds.json`'s `cave` block;
                                   `Materials/M_Cave_*`, `Textures/T_Cave_*` (`Source~/make_cave_textures.py`).
                                   Rules: `Editor/World/CLAUDE.md` → Wilds → Cave pieces; look: `CAVE_CONCEPTS.md`
└── Wilds/                       — quarry road wilds: `Materials/M_Stream_*`, `Textures/`, `models/footbridge/` and
                                   `models/lake shore/` (`LakeShore.fbx` + parts file `LakeShore.json`, both written by
                                   `Source~/build_lake_shore.py`: standing stones, fishing kit, drift logs, and where the
                                   pack rocks and ferns go), `models/wolf meadow/` (same pattern), `models/felling/`
                                   (`Felling.fbx` by its `Source~/build_felling.py`: stumps, logs, brush, root plate, axed firs), `models/old beeches/`
                                   (`OldBeeches.fbx`, `BeechFinds.fbx` + JSON by `Source~/build_old_beeches.py` and `build_beech_finds.py`), `Trees/Wood_*` and
                                   `Undergrowth/Under_*` (terrain trees and details of the designed forest), textures
                                   by `Source~/make_wood_textures.py` and `make_felling_textures.py`. Rules: `Editor/World/CLAUDE.md` → Wilds; look:
                                   `STREAM_CONCEPTS.md`, `LAKE_SHORE_CONCEPTS.md`, `WOLF_MEADOW_CONCEPTS.md`, `BLACK_FIRS_CONCEPTS.md`
Art/Artworks/Ruins/              — mood concepts (full scenes). `Artworks/Starting area/Ruins.png`
                                   is the pre-design concept, kept as the "before"
└── Concepts/                    — ruin piece image-to-3D sheets (one object, off-white background) and their
                                   FBX (`P3 slot gateway.fbx`, hand-repaired `P3 slot gateway repaired.blend` / `.fbx`)
```

---

## Template A — Mood Concept (full scene)

For judging the *feel*. Keep every line verbatim; only the slots change.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
{SCENE}
The structure is one seamless piece of the same grey stone as the surrounding cliffs: no blocks, no joints, no mortar, no tool marks, a honed matte surface, razor-sharp edges and geometrically perfect circles, with the natural strata of the bedrock running unbroken through it.
The stone itself is not eroded, not cracked and not crumbled. {DISPLACEMENT}
A few thin incised grooves of constant width form sparse concentric rings and radial tick marks, like a measuring diagram; most of the stone is blank.
{OVERLAY}
{SCALE}
{LIGHT}
Muted earthy palette: stone grays, mossy greens, earth browns; no saturated colors, no glow, no light coming from the stone, no particles.
No statues, no faces, no creatures, no carved figures, no ornament, no columns, no arches, no bricks, no rubble, no concrete, no metal structures, no text, no frame. Wide 16:9 composition.
```

| Slot | Content |
|------|---------|
| `{SCENE}` | Where we are and the main form(s), using the form names and metrics of `ANCIENT_CIVILIZATION.md` (monolith, bore, slot, ring, shaft, disc, ramp, cut plane) |
| `{DISPLACEMENT}` | One or two displacement types, described physically (tilted / sunk / sheared / swallowed / scattered) |
| `{OVERLAY}` | The worn layers on top: nature first, then at most one faction. Materials + wear, per `ART_DIRECTION.md` |
| `{SCALE}` | One or a few small human figures that make the size readable |
| `{LIGHT}` | Weather and light. Exterior: overcast or low sun. Interior: a hard disc of daylight through a bore, or a single torch |

## Template B — Image-to-3D Input Sheet (one piece)

For Meshy image-to-3D. Written for **geometry**: bare ancient stone only. Moss, soil, timber and
banners are separate assets or in-engine dressing — baked in, they become lumps on the mesh.

```
Single isolated object, three-quarter view from slightly above, reference image for a 3D model, for a dark medieval fantasy RPG in the style of Gothic 1 and 2.
{OBJECT}
Made of one seamless piece of matte grey stone with faint natural strata lines: no blocks, no joints, no mortar, no tool marks, no cracks, no chips, no erosion. Razor-sharp outside edges, smooth rounded inside corners, perfectly flat faces and geometrically perfect circles.
{NOTATION}
Clean bare stone: no moss, no plants, no dirt, no ground, no people.
Muted cool stone gray, no saturated colors, no glow.
Flat, even, shadowless studio lighting, no rim light, no dramatic shadows.
Centered, the entire object visible with margin around it, orthographic-like camera with no perspective distortion.
Plain solid off-white background, no floor, no floor shadow, no text, no frame.
```

| Slot | Content |
|------|---------|
| `{OBJECT}` | One form, with proportions stated as ratios (image models ignore metres) |
| `{NOTATION}` | Empty line, or one sentence placing a single groove diagram on one face |

The background is **off-white**, not the light gray of the character template — the stone is gray and
must separate from it.

---

## Meshy Props — Notes for Ruin Pieces

- Image-to-3D, download the full zip (FBX + textures). No Mixamo step: these are static props.
- **Scale:** Meshy output has no reliable size. Scale in Unity to the metric in
  `ANCIENT_CIVILIZATION.md` → *Proportions and Metrics* (module 1.2 m).
- **What to judge** — the design depends on exactness, and image-to-3D tends to soften it. On each
  result check: are the flat faces flat, the edges sharp, the circle round, the surface free of
  invented cracks and blocks? Record the answer in the verdict log (`RUINS_LOOK_TEST.md`).
- **Fallback if Meshy cannot hold the geometry:** the forms are simple solids — model the piece exactly
  (Blender or ProBuilder, both reachable by MCP) and use the generated image / Meshy texture only for
  the stone material. Decide after the first three pieces, not before.
- Unity import of validated pieces (prefabs, colliders, materials) is a follow-up spec — nothing in
  this folder is wired into a scene yet.
