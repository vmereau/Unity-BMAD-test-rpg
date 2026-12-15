---
note: 3
session: 2026-12-15
recorded: 2026-12-15T22:27:49
type: improvement
system: ui
status: done
spec: spec-drop-redundant-ui-words.md
title: Remove the "quest" badge next to item names
---

# Remove the "quest" badge next to item names

![screenshot](003.jpg)

**Summary:** In the inventory list, quest items show a lozenge + "quest" badge after their name while the type column
already says "Quest Item". The badge is redundant and should be removed.

**Transcript (fr):**
> le tag quest à côté du nom de l'item est redondant avec le type quest item il faut donc le supprimer

**Context:** Day 1, 09:00 · StartingTown · player (0.4, 0.0, 6.0) facing 1° · nothing aimed at · no dialogue · menu open
on `Inventory`, Misc filter, Brann's Grain Tally selected (Folded Note has the badge too) · quests: Food for Tam (1/1),
The Warden's Errand (0/2) · audio 9.6 s

**Warnings / errors since the previous note:**
- 22:19:55 · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 22:20:13 · Assert ×4 · `Assertion failed on expression: 'manager != NULL'`
- 22:20:15 · Warning ×2 · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 22:20:15 · Warning · `Mesh 'SM_RockBench_UV_LOD0' has more materials (3) than submeshes (1)`
- 22:26:02 · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 2)`

**Where to look:** `Scripts/UI/Inventory/ItemRowRules.cs` (`Badge`, `QUEST_BADGE`) and `ItemRowUI.PaintBadge`.
`ItemDetailFormatter.GetCategory` returns "Quest Item" for every item flagged `isQuestItem`, so no row loses
information. Keep the badge object itself: the crafting screen uses it for "in use". The row is shared with the
container / trade / give lists and `CookingUI`, and `ItemRowRulesTests.QuestItem_HasTheQuestBadge_OthersNone` asserts
the badge.
