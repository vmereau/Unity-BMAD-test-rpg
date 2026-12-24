---
note: 13
session: 2026-12-24
recorded: 2026-12-24T15:07:31
type: improvement
system: ui
status: done
spec: spec-playtest-2026-12-24-fixes.md
title: "The armour comparison should show the item's value in white, then the difference in brackets"
---

# The armour comparison should show the item's value in white, then the difference in brackets

![screenshot](013.jpg)

**Summary:** On the item card, the comparison with the equipped armour should show the selected item's own stats in plain white, followed in brackets by the difference with what is worn: green with a plus when it is better, red with a minus when the worn armour is stronger. Today it shows two coloured numbers side by side ("+15 +12").

**Transcript (fr):**
> Ici, la différence de comparations entre les stats d'une armure équipée et une armure dans l'inventaire doit changer. Je préférais plutôt que sur la colonne de gauche soit affiché en blanc normal les stats de l'item sélectionnée Et ensuite entre parenthèses en plus rouge, en plus vert le différentiel par rapport à l'armure équipée Si c'est au-dessus, par exemple plus 3 slash defense, plus 4 blunt, et ensuite moins le chiffre si l'armure actuelle est plus forte.

**Context:** Day 2, 15:46 · StartingTown · player (-1.0, 0.0, -1.0) facing 79° · nothing aimed at · no dialogue · Inventory open · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), What Harl Took (0/3) · audio 43.0 s

**Warnings / errors since the previous note:**

- 15:06:59 Warning: [Combat] Cannot attack: insufficient stamina (combo step 2)
- 15:07:00 Warning (×4): [Combat] Cannot attack: insufficient stamina (combo step 0)
- 15:07:02 Warning: [Combat] Cannot attack: insufficient stamina (combo step 1)

**Where to look:** `ItemComparison` and `ItemDetailPanelUI` (`Scripts/UI/Inventory/CLAUDE.md`); `ItemComparisonTests` checks the current rules. To do together with [note 14](014-armor-stats-neutral-white-no-plus.md).
