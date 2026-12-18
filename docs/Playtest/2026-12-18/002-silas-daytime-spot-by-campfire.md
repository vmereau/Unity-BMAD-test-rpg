---
note: 2
session: 2026-12-18
recorded: 2026-12-18T23:54:53
type: improvement
system: npc
status: done
title: Silas stands behind the sign by day; he should idle by the campfire
---

# Silas stands behind the sign by day; he should idle by the campfire

![screenshot](002.jpg)

**Summary:** During the day Silas stands behind the signboard by the betting table. He should rather be chilling by the
campfire (the pit's crowd fire).

**Transcript (fr):**
> Il faut fixer la position de Silas la journée, il se trouve derrière le panneau alors qu'il devrait plus se trouver en train de chill au niveau du feu de camp.

**Context:** Day 2, 09:29 · StartingTown · player (53.9, -0.1, 41.2) facing 31° · nothing aimed at · no dialogue · menu
closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 10.5 s

**Where to look:** Silas's 06–19 block `Spot_Silas_BettingTable` (`NpcRoutineSpots`); routine cast in
`Scripts/AI/NPC/CLAUDE.md`; the fire is `FightPit/Ring/Pieces/CrowdFire` (`Prefabs/World/FightPit/CLAUDE.md`).

**Done (2026-12-19):** Silas now stands 06–19 at `Spot_Silas_Fire`, by the pit's crowd fire (block label `Fire`).
