---
note: 5
session: 2026-12-14
recorded: 2026-12-14T17:01:41
type: improvement
system: ui
status: planned
spec: spec-crafting-player-side-left.md
title: Cooking screen should put the player's ingredients on the left
---

# Cooking screen should put the player's ingredients on the left

![screenshot](005.jpg)

**Summary:** The cooking screen shows the cooking panel (Experiment / Recipes) on the left and the player's
ingredients on the right, which is inconsistent with the rest of the UI. The player's inventory should be on the left,
like everywhere else, and the cooking panel on the right. See note 6 for the same rule across all crafting screens.

**Transcript (fr):**
> Lors de la cuisine, l'écran de crafting est à gauche et l'inventaire est à droite dans une manière consistante. L'inventaire du joueur devrait être à gauche comme le reste de l'UI et l'interface de crafting, donc expérimente aux recites, devrait se trouver à droite.

**Context:** Day 1, 08:30 · StartingTown · player (-15.7, 0.2, 11.8) facing 312° · at a cooking fire (cooking screen
open) · no dialogue · cursor unlocked · quests: The Warden's Errand (0/2) · audio 18.2 s

**Warnings / errors since the previous note:**
- 17:01:20–17:01:58 · Warning ×8 · `[Combat] Cannot attack — airborne, blocking or drawing / sheathing`
- 17:01:30, 17:01:57 · Warning ×2 · `The character used for Ellipsis is not available in font asset [SourceSans3-Regular SDF] or any potential fallbacks. Switching Text Overflow mode to Truncate.`

**Where to look:** `Scripts/UI/Crafting/CLAUDE.md` (`CookingUI`, `CookingInventorySideUI`, `CraftingScreenRules`).
