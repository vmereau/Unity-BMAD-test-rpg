---
note: 7
session: 2026-12-24
recorded: 2026-12-24T14:53:17
type: improvement
system: ui
status: done
spec: spec-playtest-2026-12-24-fixes.md
title: "A choice that hands over an item should say \"Give Pim's Scythe\", not just \"Pim's Scythe\""
---

# A choice that hands over an item should say "Give Pim's Scythe", not just "Pim's Scythe"

![screenshot](007.jpg)

**Summary:** With Pim, the replies end with "(Pim's Scythe)", which is confusing. It should read "(Give Pim's Scythe)" or similar. Note 9 asks for the same rule in every dialogue.

**Transcript (fr):**
> Ce dialogue n'a pas de sens par rapport aux réponses entre parenthèses PIM-SITE et c'est confus, il faudrait plus que ce soit marqué entre parenthèses Give PIM-SITE ou Give THE SITE ou quelque chose en genre et pas juste PIM-SITE

**Context:** Day 2, 09:57 · StartingTown (farm) · player (20.7, 0.6, -98.3) facing 283° · nothing aimed at · dialogue with Pim · menu closed · quests: The Warden's Errand (0/2), One Calf Short (0/1), The Sweepings (0/1), Left in the Meadow (1/2), What Harl Took (0/3) · audio 62.1 s

**Where to look:** `DialogueOptionFormat.ChoiceCostLabel` (`Scripts/UI/Dialogue/`) builds the suffix for every paid choice, so one change covers notes 7 and 9. `QuestItemTests` and `GiveItemRulesTests` use it.
