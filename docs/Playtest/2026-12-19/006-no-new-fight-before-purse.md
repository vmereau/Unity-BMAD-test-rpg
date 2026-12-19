---
note: 6
session: 2026-12-19
recorded: 2026-12-19T01:53:06
type: improvement
system: dialogue
status: done
spec: spec-arena-silas-dialogue-pass.md
title: Hide "I want to fight" until the last win's purse is claimed
---

# Hide "I want to fight" until the last win's purse is claimed

![screenshot](006.jpg)

**Summary:** After winning a fight, Silas already offers "I want to fight." again next to "I beat Ebb. Pay me.". The
next sign-up should stay hidden until the player has closed the previous fight through its purse topic.

**Transcript (fr):**
> Après avoir réussi un combat, l'option I want to fight ne devrait pas être disponible tant que le joueur n'a pas confirmé le combat précédent avec le dialogue nécessaire. Par exemple ici, I beat eb pay me.

**Context:** Day 1, 20:49 · StartingTown · player (53.6, 0.5, 34.9) facing 105° (by the fight pit) · nothing aimed at ·
in dialogue with Silas (choices: I beat Ebb. Pay me. / I want to fight. / Who are you? / Farewell) · quests: The
Warden's Errand (0/2) · audio 14.4 s

**Warnings / errors since the previous note:**
- 01:52:45 – 01:52:56 (×5) · Warning · `[NpcVoice] ... no clip for Barks_Crowd_PlayerHit / _Win ... — subtitle only` (the crowd's unvoiced lines)
- 01:52:52 – 01:52:53 (×3) · Warning · `[Combat] Cannot attack: insufficient stamina (combo step 0)`

Not about this remark.

**Where to look:** `Data/NPCs/Silas/Dialogues/SignUp_<Fighter>` unlock conditions vs the purse topics
(`Purse_<Fighter>`, one-shot `DialogueFact`): `Scripts/World/Arena/CLAUDE.md` → Flow, steps 1 and 3.
