---
note: 2
session: 2026-12-24
recorded: 2026-12-24T14:45:25
type: improvement
system: quest
status: done
spec: spec-playtest-2026-12-24-dialogues.md
title: "Lying about the sergeant is too easy a solution to The Snoring Guard"
---

# Lying about the sergeant is too easy a solution to The Snoring Guard

![screenshot](002.jpg)

**Summary:** Telling the sleeping guard that the sergeant is coming doesn't make sense as the solution: any worker could tell him the same lie. The quest needs a cleverer way.

**Transcript (fr):**
> La solution de cette quête, où on dit simplement au soldat qu'il dort dans le lit que le sergent l'arrive, ne fait pas de sens. Il faut trouver une solution plus astucieuse, car n'importe quel travailleur pourrait lui mentir de la même manière.

**Context:** Day 2, 02:10 · StartingTown (East Court bunkhouse) · player (8.7, 0.5, 16.0) facing 155° · nothing aimed at · dialogue with Ansel · menu closed · quests: The Warden's Errand (0/2), The Snoring Guard (1/1) · audio 15.5 s

**Warnings / errors since the previous note:**

- 14:44:04 Warning: [AI] CompanyGuard_NightPatrol: bed Bed_WorkerPallet_4 is taken by Ansel — standing instead
- 14:44:25 Warning: [AI] Ansel: bed Bed_WorkerPallet_4 is taken by CompanyGuard_NightPatrol — standing instead

**Where to look:** The choice "The sergeant's coming down the road." in `Data/NPCs/NightGuard/Dialogues/` (`Choice_NightGuard_Bunk`, `Text_NightGuard_Bunk_Sergeant`); the four ways are in `docs/World/Quests/SnoringGuard.md` → *Story beats*.
