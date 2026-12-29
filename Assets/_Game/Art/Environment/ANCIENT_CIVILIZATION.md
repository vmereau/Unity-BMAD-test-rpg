# ANCIENT_CIVILIZATION.md — The Vanished Civilization and Its Ruins

> Art direction for what the ancient civilization left behind. **Status: open, not final** (reopened 2026-12-09,
> `spec-area-1-design-cave-stream`). The first-pass design language (seamless stone, bores and slots, 1 : 7,
> sevenfold notation, "intact but displaced") is archived whole in
> `_bmad-output/archive/ancient-civilization-design-v1.md`: a source of options, not a rule set.
> Lore source of truth: `_bmad-output/narrative-design.md` (*The Ancient Civilization*, *The Ruins*).

---

## What Holds

Fixed by `narrative-design.md`, whatever the look becomes:

- They mastered magic and were destroyed by magic itself; no one living understands why they vanished. The answer, and the warnings
  their last survivors built for the player to decipher: `docs/World/Story/story-spine.md` (D5, 2026-12-29).
- Their ruins are the only real source of magical knowledge (the inscriptions scholars copy).
- Ruins are "ancient, silent, and wrong in ways that are hard to name".
- Factions build on top of the ruins (temporal layering): later human and natural additions read as later.

Still open: the architecture's grammar (forms, proportions, notation), its materials and wear, and what the
structures were for. Do not answer the open lore questions (their name, what they looked like) in an asset.

---

## Placeholders

Until the direction is settled, ancient sites may be blocked out and dressed with **pack pieces as placeholders**:

- `Assets/Hivemind/ModularDungeon` (halls, corridors, arches, pillars, rubble), `HallowedDepths` (crypt walls,
  columns, debris), `CaveOfHiddenTomb` (stone plates and patterns, pillars, arches; its rock walls, boulders and
  stalactites also serve natural caves).
- They are HDRP-default packs: check each piece renders in URP before placing it (their Shader Graphs mostly have
  URP targets; `S_Foliage` does not, see the magenta-tree incident of 2026-12-09), or import the pack's
  `*URP.unitypackage` first. `Assets/Hivemind` is gitignored: pieces resolve only on a machine with the packs.
- A placeholder piece marks a site as *not final*: list it in the site's file (`Scenes/STARTING_TOWN.md`) so a later
  pass can swap it once the direction is chosen.

---

## Sites Placed So Far

| Site | Where | What stands there | Notes |
|------|-------|-------------------|-------|
| Ruins ridge (L2) | (127, 146) | Arch and tower graybox | `Scenes/STARTING_TOWN.md` → Remote sites |
| Ruins 2 / sealed passage | Quarry | Ring, sealed cleft | `docs/World/Quests/SealedPassage.md` |
| Stele row (L10) | (118.6, 16.2) → (120.4, 44.1) | Five standing slabs (2.4 × 1.2 × 8.4 m, one piece each, `M_Cave_CutStone` with one inscription band), sunk and leaning, stepping into the lake toward the ruins arch | Placeholder look. `Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md`; what the row was for is left open |
| Cave passage | Spider cave, ledge → Tooth exit | Tall passage ending at a cut edge over the natural chamber, tilted ramp, exit slot | `spec-area-1-design-cave-stream`: the stream carved the rock round the passage and broke into it |

---

## Before Choosing a Direction

- Reread the v1 archive and the look-test log (`RUINS_LOOK_TEST.md`): its prompts and verdicts belong to v1.
- Decide with the user before writing a new rule set here; record the choice and its date at the top.
