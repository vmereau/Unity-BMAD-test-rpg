---
note: 3
session: 2026-12-26
recorded: 2026-12-26T11:25:52
type: improvement
system: quest
status: done
spec: spec-nameless-worker-scythe.md
title: "Pim's scythe should be a nameless worker's scythe, since it can be found before the quest"
---

# Pim's scythe should be a nameless worker's scythe, since it can be found before the quest

![screenshot](003.jpg)

**Summary:** The player can find the scythe before getting the quest, so the item should not name Pim. Call it something like "Worker's Scythe", with a description saying that it probably belongs to workers in the field.

**Transcript (fr):**
> Sachant que le joueur peut tomber sur la site de PIM avant même d'avoir l'aquête, l'objet devrait être anonymisé, comparé aux workers site et ensuite en description, site d'a probablement belong to workers in the field.

**Context:** Day 1, 08:46 · StartingTown (the wolves' meadow) · player (68.4, 0.9, -128.0) facing 106° · nothing aimed at · no dialogue · Inventory open · quests: The Warden's Errand (0/2), The Sweepings (0/1) · audio 23.1 s

**Where to look:** `Data/Items/Quest/Item_PimsScythe.asset`: the name is "Pim's Scythe" and the description says "Pim dropped it in the wolves' meadow and ran". The "Give …" choice labels and any test on the old name follow.
