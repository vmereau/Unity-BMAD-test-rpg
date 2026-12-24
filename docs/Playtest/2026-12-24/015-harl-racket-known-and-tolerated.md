---
note: 15
session: 2026-12-24
recorded: 2026-12-24T15:12:01
type: improvement
system: npc
status: done
spec: spec-playtest-2026-12-24-dialogues.md
title: "Harl's racket should be known and tolerated, not a secret"
---

# Harl's racket should be known and tolerated, not a secret

![screenshot](015.jpg)

**Summary:** The lore says that nobody knows Harl squeezes the workers. Instead, the Warden and some of the guards know. It's pocket money: frowned upon but tolerated, because they have neither the time nor the wish to confront him about it.

**Transcript (fr):**
> Ici il faut revoir le lore autour du fait que Harle raquette les travailleurs et que personne d'autre est au courant. Il faut juste dire que le warden est au courant et certains autres gardent aussi mais c'est de la poquette money. Donc c'est from the weapon mais tolleré car ils n'ont pas forcément le temps ni l'envie de les confronter à la propos de ça.

**Context:** Day 2, 21:19 · StartingTown (fishing spot) · player (105.5, -2.2, 10.7) facing 103° · nothing aimed at · dialogue with Guard Harl · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), What Harl Took (1/3) · audio 34.5 s

**Warnings / errors since the previous note:**

- 15:09:22 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_SweepingsThanks #0 "Gerrit told me you carried his grain to the Wretches' Corner. Wat and the others have a proper meal because of you. Thank you." — subtitle only
- 15:09:27 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_ScytheThanks #0 "Pim told me you got his scythe back from the meadow. Pell had no business talking him into going after wolves. Thank you for helping him." — subtitle only
- 15:10:51 Warning: [Combat] Cannot attack: insufficient stamina (combo step 1)
- 15:10:55 Warning: [SfxPlayer] Sound cue 'Cue_PerfectBlock' has no clips — silent

**Where to look:** `Data/NPCs/RacketGuard/Dialogues/TollBeaten/Text_RacketGuard_TollBeaten` ("The Warden doesn't need to hear about any of this") and Harl's sheet `Data/NPCs/RacketGuard/CLAUDE.md` (*Fears / Flaws*: being caught skimming by the Warden).
