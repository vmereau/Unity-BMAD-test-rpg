---
note: 16
session: 2026-12-24
recorded: 2026-12-24T15:13:54
type: improvement
system: dialogue
status: done
spec: spec-playtest-2026-12-24-dialogues.md
title: "Ebb and Gorm should say they are training when spoken to during a bout"
---

# Ebb and Gorm should say they are training when spoken to during a bout

![screenshot](016.jpg)

**Summary:** When the player speaks to Ebb or Gorm during their sparring, the man should answer that he is training and has no time right now. The bout kept going, which is fine: the user confirmed on 2026-12-24 that only the dialogue has to change to fit what is happening (the clip also asked for the bout to stop).

**Transcript (fr):**
> Ici, si Hebb et Gorm sont en train de s'entraîner et que le joueur vient leur parler, c'est censé interrompre le sparring et le NPC concerné est censé lui répondre et qu'il est en train de s'entraîner et qu'il n'a pas le temps à le concentrer pour l'instant.

**Context:** Day 2, 21:29 · StartingTown (fight pit) · player (52.7, -0.8, 27.6) facing 182° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), What Harl Took (1/3) · audio 19.9 s

**Where to look:** the dialogues in `Data/NPCs/Ebb` and `Data/NPCs/Gorm` (no line about training was found), and `ArenaSparring` (`Scripts/World/Arena/CLAUDE.md` → *Sparring*), which knows when a bout is on.
