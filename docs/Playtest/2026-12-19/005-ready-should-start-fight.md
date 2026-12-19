---
note: 5
session: 2026-12-19
recorded: 2026-12-19T01:52:29
type: bug
system: dialogue
status: done
spec: spec-arena-ready-closes-dialogue.md
title: Answering "Ready." returns to the topic list instead of closing and starting the fight
---

# Answering "Ready." returns to the topic list instead of closing and starting the fight

![screenshot](005.jpg)

**Summary:** When the player answers "Ready." to the fighter's challenge, the dialogue goes back to the first choice
list instead of closing. It should close the dialogue window and start the fight (the fight only starts once the
dialogue is closed).

**Transcript (fr):**
> Lorsqu'on dit ready pour démarrer un combat, ça doit couper la fenêtre de dialogue et démarrer le combat et non pas retourner au choix initial du dialogue.

**Context:** Day 1, 20:46 · StartingTown · player (53.0, -0.8, 26.2) facing 339° (in the ring) · nothing aimed at · no
dialogue · Esc menu open (Save Game greyed: "Can't save right now", the match blocks saving) · quests: The Warden's
Errand (0/2), Ten in the Box (0/0) · audio 13.2 s

**Warnings / errors since the previous note:**
- 01:52:25 · Warning · `[NpcVoice] Voice_Male1_Wyatt: no clip for Barks_Crowd_Start #3 "Two coppers on the new man." — subtitle only`
- 01:52:25 · Warning · `[NpcVoice] Voice_Male2_Sawyer: no clip for Barks_Crowd_Start #5 "Go on, then! Show us something!" — subtitle only`

(the crowd's unvoiced lines, not about this remark)

**Where to look:** the fighter's fight topic, e.g. `Data/NPCs/Ebb/Dialogues/Fight/Choice_Ebb_Fight.asset`: the
"Ready." choice raises the challenge signal with `nextNode` empty, and an empty next node drops back to the topic list.
A choice needs a way to close the dialogue (`Scripts/World/DIALOGUE_SYSTEM.md`), for every rung's fight topic
(`ArenaLadderDataTests` could check it); `ArenaMatch` only starts the fight once the dialogue is closed
(`Scripts/World/Arena/CLAUDE.md` → Flow, step 2).
