---
note: 1
session: 2026-12-22
recorded: 2026-12-22T21:18:37
type: improvement
system: assets
status: done
spec: spec-gold-coin-model.md
title: The gold pickup is too big and needs a real coin model
---

# The gold pickup is too big and needs a real coin model

![screenshot](001.jpg)

**Summary:** Gold lying in the world is far too big (each disc is nearly as wide as the dead man's boot is long) and
its model should be remade to look more like real coins.

**Transcript (fr):**
> l'or est trop gros et le modèle doit être refait pour plus ressembler à des pièces de rangs

("pièces de rangs" is misheard: gold pieces, confirmed by the user on 2026-12-23.)

**Context:** Day 1, 08:25 · StartingTown (wolf den) · player (93.0, 5.0, -132.2) facing 197° · aiming at
`WolfDen_Gold_5` ("Pick Up") · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 8.5 s

**Warnings / errors since the previous note** (not about this remark):
- 21:15:16, 21:15:22 (×2) · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 21:15:18 (×4) · Assert · `Assertion failed on expression: 'manager != NULL'`
- 21:15:44 · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 2)`
- 21:17:48 · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 1)`
- 21:17:50 · Warning · `[SfxPlayer] Sound cue 'Cue_PerfectBlock' has no clips — silent`

**Where to look:** `Prefabs/Items/Item_Gold.prefab`: its `Coin` child is still the placeholder, Unity's built-in cylinder
scaled to 18 cm across and 3 cm thick, with `Art/Items/Gold/M_Gold.mat`. One pickup is one gold (`Scripts/Inventory/CLAUDE.md`
→ Gold loot), so a coin at true size will be hard to see and aim at: keep a larger pickup collider or show a few coins.
