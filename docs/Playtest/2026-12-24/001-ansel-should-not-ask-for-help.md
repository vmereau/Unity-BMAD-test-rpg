---
note: 1
session: 2026-12-24
recorded: 2026-12-24T14:43:30
type: improvement
system: dialogue
status: done
spec: spec-playtest-2026-12-24-dialogues.md
title: "Ansel should not ask the player to get the guard out, the player should offer"
---

# Ansel should not ask the player to get the guard out, the player should offer

![screenshot](001.jpg)

**Summary:** In *The Snoring Guard*, Ansel asks "Would you get him out?", but he has no reason to expect another worker to do that for him. The player should take the initiative ("If you want, I can see what I can do"), and Ansel thanks them without expecting anything.

**Transcript (fr):**
> Pour cette quête-là, Ansel ne devrait pas dire quelque chose comme vous, you get him out parce qu'il ne s'attend pas à ce qu'un autre travailleur fasse quelque chose pour lui. Par contre c'est aux joueurs de prendre l'initiative et de lui proposer quelque chose comme si tu veux je peux essayer de voir ce que je peux faire en anglais évidemment et Ansel le remercie, mais il ne s'attend rien spécialement.

**Context:** Day 1, 08:16 · StartingTown (East Court) · player (14.4, 0.5, 18.7) facing 178° · nothing aimed at · dialogue with Ansel · menu closed · quests: The Warden's Errand (0/2), The Snoring Guard (0/1) · audio 25.3 s

**Warnings / errors since the previous note:**

- 14:41:21 Assert (×4): Assertion failed on expression: 'manager != NULL'
- 14:41:28 Warning: [Ladder] Ladder_Hatch (climb): no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)
- 14:42:47 Warning: [NpcVoice] Voice_OldMale1_Finley: no clip for Text_TentMate_TamThanks #0 "Tam told me you brought him something to eat. That was good of you." — subtitle only

**Where to look:** `Data/NPCs/Ansel/Dialogues/Snoring/`: `Choice_Ansel_Snoring` ("…Would you get him out?", "I'll get him out.") and `Text_Ansel_Snoring_Yes`; quest spec `docs/World/Quests/SnoringGuard.md`.
