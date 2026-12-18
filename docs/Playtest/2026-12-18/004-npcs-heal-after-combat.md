---
note: 4
session: 2026-12-18
recorded: 2026-12-18T23:56:28
type: suggestion
system: ai
status: open
title: NPCs should eat food or drink a potion to heal once out of combat
---

# NPCs should eat food or drink a potion to heal once out of combat

![screenshot](004.jpg)

**Summary:** Once out of combat, an NPC missing health should eat food to heal over time. NPCs rich enough, or whose
status allows it (guards, for example), should drink a healing potion instead to restore their health at once. Note 5
extends this to NPCs getting up after a knockdown.

**Transcript (fr):**
> Une fois hors de combat, les NPC devraient consommer de la nourriture pour se soigner si il leur manque des points de vie ou s'ils sont assez riches et leur statut le permet, comme par exemple des gardes, consommer une potion de soins pour directement restaurer leur vitalité.

**Context:** Day 2, 09:42 · StartingTown · player (9.5, 0.5, 35.6) facing 144° · nothing aimed at · no dialogue · menu
closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 19.8 s

**Warnings / errors since the previous note:**
- 23:56:14 · Warning · `[Combat] Cannot kick — drawing / sheathing`

**Where to look:** `Scripts/AI/EntityPotionDrinker.cs` (drinks potions in combat today, `Scripts/AI/COMBAT.md`), food heal
over time in `Scripts/StatusEffects/CLAUDE.md` (`StatusEffectHost`).
