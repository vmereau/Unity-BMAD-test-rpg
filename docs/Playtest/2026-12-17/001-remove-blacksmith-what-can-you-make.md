---
note: 1
session: 2026-12-17
recorded: 2026-12-17T20:08:46
type: improvement
system: dialogue
status: open
title: Remove the Blacksmith's old "What can you make?" test topic
---

# Remove the Blacksmith's old "What can you make?" test topic

![screenshot](001.jpg)

**Summary:** The Blacksmith's "What can you make?" topic is an old test dialogue and should be removed. The start of the
clip points at something at the top of the screen that "will be removed anyway" and is left aside.

**Transcript (fr):**
> Là tu peux voir, en haut ça met ça, là. Bon c'est pas grave, ça sera supprimé dans le truc et du coup là je dis, quand je parle au blacksmith, le dialogue What can you make est un dialogue de test qui est vieux et il doit être retiré.

**Context:** Day 1, 09:32 · StartingTown · player (-24.0, 0.3, -4.4) facing 347° · nothing aimed at · in dialogue with
Blacksmith · menu closed · quests: The Warden's Errand (0/2) · audio 14.9 s

**Warnings / errors since the previous note:**
- 19:57:10 · Warning · `The referenced script (Unknown) on this Behaviour is missing!`
- 19:57:10, 19:57:16 (×3) · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 19:57:53 · Warning · `[NpcVoice] Voice_Male1_Wyatt: no clip for Barks_Warden_ArrivalClosing #1 "Output is owed. Remember that." — subtitle only`
- 20:01:01–20:01:05 · Warning · `[SfxPlayer] Sound cue 'Cue_Block' / 'Cue_WaterSplash' / 'Cue_SwimStroke' / 'Cue_WaterExit' has no clips — silent`
- 20:03:36 · Warning · `[Combat] Cannot attack — drawing / sheathing`

**Where to look:** `Data/NPCs/BlackSmith/Dialogues/Make/` (`Start_What_can_you_make.asset` and the memory that offers it).
