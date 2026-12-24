---
note: 14
session: 2026-12-24
recorded: 2026-12-24T15:08:32
type: improvement
system: ui
status: done
spec: spec-playtest-2026-12-24-fixes.md
title: "An armour's own stats should be plain white numbers, without a plus sign"
---

# An armour's own stats should be plain white numbers, without a plus sign

![screenshot](014.jpg)

**Summary:** Follows note 13. The selected armour's stats should have no "+": just "3", "3", "3" in white, then the difference with the worn armour in brackets. The user says "minus 9" for this example, but the card shows −12 (3 against the Leather Armor's 15), which is the right difference.

**Transcript (fr):**
> Et également par rapport à la note précédente, les stats de l'armure sélectionnés dans l'inventaire ne doivent pas avoir plus de 3 de juste avoir le chiffre du stats de l'armure en blanc de manière neutrale. C'est-à-dire ici juste 3, 3, 3 blancs. Et ensuite, à côté entre parenthèses, minus le différentiel par rapport à l'armure équipée. Donc là, normalement, c'est debout à être entre parenthèses minus 9 pour les 3 stats principales.

**Context:** Day 2, 15:54 · StartingTown · player (-1.0, 0.0, -1.0) facing 79° · nothing aimed at · no dialogue · Inventory open · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), What Harl Took (0/3) · audio 34.1 s

**Where to look:** `ItemDetailFormatter`, `ItemStatLine` and `StatPolarity` (`Scripts/UI/Inventory/CLAUDE.md`). Same change as [note 13](013-armor-comparison-value-then-difference.md).
