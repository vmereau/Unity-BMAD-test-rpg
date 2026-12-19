---
note: 1
session: 2026-12-19
recorded: 2026-12-19T01:46:50
type: improvement
system: dialogue
status: done
spec: spec-arena-silas-dialogue-pass.md
title: Hide "I want to fight" until the player has asked Silas who he is
---

# Hide "I want to fight" until the player has asked Silas who he is

![screenshot](001.jpg)

**Summary:** Silas offers "I want to fight." on the first talk, next to "Who are you?". The fight option should stay
hidden until the player has been introduced to Silas through his "Who are you?" topic.

**Transcript (fr):**
> Le joueur ne devrait pas avoir l'option de se battre dans l'arène tant qu'il ne s'est pas introduit auprès de Silas avec le dialogue who are you

**Context:** Day 1, 20:03 · StartingTown · player (53.9, 0.4, 35.7) facing 140° (by the fight pit) · nothing aimed at ·
in dialogue with Silas (choices: Who are you? / I want to fight. / Farewell) · quests: The Warden's Errand (0/2) · audio 11.8 s

**Warnings / errors since the previous note:**
- 01:45:59, 01:46:17 (×2) · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 01:46:11 (×4) · Assert · `Assertion failed on expression: 'manager != NULL'`

Neither is about this remark.

**Where to look:** Silas's sign-up topics (`Data/NPCs/Silas/Dialogues/SignUp_<Fighter>`, unlock facts in
`Scripts/World/Arena/CLAUDE.md` → Flow, step 1) and his greeting topic (`Data/NPCs/Silas/Dialogues/Greeting`): add the
greeting's "met" fact to the sign-up unlock.
