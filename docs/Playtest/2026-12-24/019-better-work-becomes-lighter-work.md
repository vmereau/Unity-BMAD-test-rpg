---
note: 19
session: 2026-12-24
recorded: 2026-12-24T15:17:02
type: improvement
system: quest
status: done
spec: spec-playtest-2026-12-24-dialogues.md
title: "\"Better work\" should become lighter work: maintenance and cleaning"
---

# "Better work" should become lighter work: maintenance and cleaning

![screenshot](019.jpg)

**Summary:** In Hobb's line about Wat, "better work" should become something like lighter work, maintenance and cleaning duties: apparently a place came free, and Wat was picked to fill it.

**Transcript (fr):**
> Ici, better work devrait être changé pour quelque chose comme lighter work, maintenance and cleaning duties car apparemment un spot s'est libéré et Watt a été sélectionné pour remplacer ce rôle, ce spot manquant.

**Context:** Day 2, 21:55 · StartingTown · player (-0.4, 0.5, 44.7) facing 259° · nothing aimed at · dialogue with Old Hobb · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1) · audio 26.8 s

**Warnings / errors since the previous note:**

- 15:15:38 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_SnoringThanks #0 "Ansel told me you got that guard out of the bunkhouse. They hadn't slept properly in weeks. That was good of you." — subtitle only
- 15:16:31 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_SawThanks #0 "You worked the big saw all afternoon so Emmet could rest his hand. You kept him out of the Corner. Thank you for that." — subtitle only
- 15:16:35 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_WatReport_Faced #0 "You stood up to Harl, and you gave Wat back every coin. Most men here look at the ground when Harl goes by, and I'm one of them. Be careful now, he won't forget it. And thank you." — subtitle only
- 15:16:45 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Fort #0 "They've told Wat he's moving up to the fort. He's the quarryman with the ruined back, in the Wretches' Corner. Better work and better food, they said. Wat can't lift a bucket. What work do they want him for?" — subtitle only

**Where to look:** `Data/NPCs/TentMate/Dialogues/Fort/Text_TentMate_Fort` and `Fort_Jory/Text_TentMate_Fort_Jory`. The same words are in the quest's title and description (*Better Work, Better Food*), the ledger pages (`Data/Readables/MovingList/`), a quarry worker's line (`Text_QuarryWorker_SouthFace_Men`) and the specs.
