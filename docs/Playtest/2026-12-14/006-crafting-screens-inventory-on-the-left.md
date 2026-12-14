---
note: 6
session: 2026-12-14
recorded: 2026-12-14T17:02:39
type: improvement
system: ui
status: planned
spec: spec-crafting-player-side-left.md
title: All crafting screens should put the player's items on the left
---

# All crafting screens should put the player's items on the left

![screenshot](006.jpg)

**Summary:** Same rule as note 5, for every crafting screen (here the anvil): whatever shows the player's inventory
(Ingredients, Materials) goes on the left to stay consistent with the UI, and the station panel (recipes, wells) goes
on the right.

**Transcript (fr):**
> Comme pour la cuisine et les interfaces de crafting de manière générale, tout ce qui représente ce que contient à l'inventeur du joueur devrait se trouver à gauche afin de récepte consistant avec UI et l'interface de crafting devrait se trouver à droite de l'écran.

**Context:** Day 1, 08:37 · StartingTown · player (-27.8, 0.3, -4.2) facing 109° · at an anvil (smithing screen
open, no recipe known, no materials) · no dialogue · cursor unlocked · quests: The Warden's Errand (0/2) · audio 16.2 s

**Warnings / errors since the previous note:**
- 17:02:02–17:02:36 · Warning ×7 · `[Combat] Cannot attack — airborne, blocking or drawing / sheathing`
- 17:02:11–17:02:31 · Warning ×3 · `The character used for Ellipsis is not available in font asset [SourceSans3-Regular SDF] or any potential fallbacks. Switching Text Overflow mode to Truncate.`

**Where to look:** `Scripts/UI/Crafting/CLAUDE.md` (the cooking and smithing screens share `CookingUI`).
