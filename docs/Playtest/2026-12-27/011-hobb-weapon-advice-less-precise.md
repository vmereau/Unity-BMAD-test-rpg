---
note: 11
session: 2026-12-27
recorded: 2026-12-27T17:55:59
type: improvement
system: dialogue
status: done
spec: spec-camp-dialogue-lines-playtest.md
title: "Old Hobb's advice about the first weapons is far too precise"
---

# Old Hobb's advice about the first weapons is far too precise

![screenshot](011.jpg)

**Summary:** Hobb should stay general: workers aren't allowed to own weapons, but some work tools are tolerated, and nobody will say anything about a wooden club. The player should have no trouble getting a tool from the people who work in the camp. Otherwise, there is an old branch lying by the fire that the player can take.

**Transcript (fr):**
> Ici, le dialogue de Old Hope concernant les potentielles armes que le joueur peut acquérir au début de la partie est beaucoup trop précis. Il faudrait juste de manière générale lui dire qu'il dit que les travailleurs ne sont pas autorisés à avoir d'armes, mais que certains outils de travail sont tolérés et que si jamais tu te balades avec une masseue en bois, ils ne te diront rien. Et que si jamais je souhaite en trouver un, je n'aurai aucun problème à me procurer un auprès des gens qui travaillent dans le camp. Et que sinon, il a une vieille branche qui traîne contre le feu que le joueur peut récupérer.

**Context:** Day 1, 09:57 · StartingTown (Kettle Yard) · player (5.8, -0.1, 39.9) facing 340° · nothing aimed at · dialogue with Old Hobb · menu closed · quests: The Warden's Errand (0/2) · audio 55.2 s

**Warnings / errors since the previous note:**

- 17:54:31 Warning: [NpcVoice] Voice_OldMale1_Finley: clip outdated, its words changed for Text_TentMate_AboutPlace #0 "Altenau Camp. It all belongs to the Company, the tent, the bed, even your boots, and by the end of the week you'll owe them for the lot. They call it a frontier posting, but you're here to work off a debt." — subtitle only
- 17:55:03 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_FindYourWay_1 #0 "Look for the paint. The Company counts us by where we sleep, so each part of the camp has its own mark, painted at every way in. Ours is the kettle, because this is Kettle Yard." — subtitle only
- 17:55:09 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_FindYourWay_2 #0 "The wheel is the East Court. The ladder is the Warren, behind the canteen. A crossed-out stroke is the Wretches' Corner, where they put the men who can't work any more." — subtitle only
- 17:55:14 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_FindYourWay_3 #0 "Past the East Court it's Pitside. The gang scraped the paint off there, so stay out unless you have business with them. If you get lost, go to the square. There's a post by the stage with a board for each way." — subtitle only
- 17:55:37 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Weapon #0 "Not from Conti's store. The Company doesn't let workers own real weapons, so he won't sell you one unless you join them. If you carry a club or a tool, the guards leave you alone." — subtitle only
- 17:55:50 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Weapon_2 #0 "There are three you can get. The first is a club. It's leaning against the chopping block, next to the firewood in our yard. It belongs to nobody, so just pick it up." — subtitle only
- 17:56:44 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Weapon_3 #0 "Tonio, the kitchen hand, has a butcher's knife. It's on the work table in the canteen's kitchen. It's his, so if you take it, that's stealing. Don't let anyone see you." — subtitle only
- 17:56:48 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_Weapon_4 #0 "The third is a hatchet. Go to Brossard and tell him you're here for work. He'll give you notices to deliver, and one of them is for Ulrich Holtz, at the wood camp. Once Ulrich has it, ask him for a hatchet. His felling crew has spares." — subtitle only

**Where to look:** `Data/NPCs/TentMate/Dialogues/Weapon/`: `Text_TentMate_Weapon` to `_4` list the club, Tonio's knife and Ulrich Holtz's hatchet with their exact places. The club leans on the yard's chopping block today (`Camp/StarterWeapons/HomeYard_WoodenClub`), not by the fire. These lines have no voice clip yet.
