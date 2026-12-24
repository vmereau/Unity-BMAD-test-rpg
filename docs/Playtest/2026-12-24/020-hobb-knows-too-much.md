---
note: 20
session: 2026-12-24
recorded: 2026-12-24T15:18:23
type: improvement
system: dialogue
status: done
spec: spec-playtest-2026-12-24-dialogues.md
title: "Hobb's directions about the fort are too specific"
---

# Hobb's directions about the fort are too specific

![screenshot](020.jpg)

**Summary:** Hobb can't know everything. He should advise the player to do Voss some favours and get on well with the Company's people, to perhaps earn a place and rise in rank. That would open the garrison and let them investigate without being stopped for trespassing in restricted areas.

**Transcript (fr):**
> Ici, les dialogues sont trop spécifiques. Hob ne peut pas forcément tout savoir. Mais, par contre, il peut conseiller aux joueurs de rendre service à Voss et de se faire bien voir auprès des employés de la compagnie pour peut-être se faire une place et monter en grade ce qui lui accorde à relaxer la guérison et de pouvoir enquêter sans se faire gêner par le fait de trespace dans des zones restreintes, etc.

**Context:** Day 2, 22:05 · StartingTown · player (-0.4, 0.5, 44.7) facing 259° · nothing aimed at · dialogue with Old Hobb · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), Better Work, Better Food (0/4) · audio 34.3 s

**Warnings / errors since the previous note:**

- 15:17:30 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Fort_Nine #0 "I've seen nine men go up there, and every one of them was too old or too hurt to work. Not one has come back down, not even to say hello." — subtitle only
- 15:17:34 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Choice_TentMate_Fort_Ask #0 "I want to know where they go, before Wat goes too. Bren lost men from the quarry that way. Marten the carpenter and the doctor might know something. Would you ask them?" — subtitle only
- 15:17:41 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Fort_Why #0 "Because you've helped people here when you had nothing to gain by it. And if I start asking, I'll be on the next cart. I'm old enough for it." — subtitle only
- 15:17:50 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Fort_Yes #0 "Thank you. Be careful who hears you. The Company doesn't like that question." — subtitle only
- 15:17:58 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Choice_TentMate_FortWhere #0 "They write everything down. Look in the staff house, in the garrison. The ledger room is at the west end. There's a gate on the alley side, and hardly anybody about at night. If a guard sees you in there, he won't ask you to leave twice." — subtitle only
- 15:18:08 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_FortWhere_Way #0 "Voss is short of runners, and a runner can walk into the garrison in daylight. Do a few jobs for Osgar at the warehouse and for Pell at the farm, and he'll ask to see you. It takes longer, and you'd have to wear their armour." — subtitle only

**Where to look:** `Data/NPCs/TentMate/Dialogues/FortWhere/`: `Choice_TentMate_FortWhere` (staff house, ledger room at the west end, gate on the alley side) and `Text_TentMate_FortWhere_Way` (Osgar, Pell, then Voss); quest spec `docs/World/Quests/BetterWorkBetterFood.md`.
