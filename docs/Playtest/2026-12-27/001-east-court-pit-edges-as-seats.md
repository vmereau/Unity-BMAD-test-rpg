---
note: 1
session: 2026-12-27
recorded: 2026-12-27T17:45:49
type: improvement
system: scenes
status: done
spec: spec-east-court-ledge-seats.md
title: "East Court: remove the logs, centre the fire, and make the edges of the pit the seats"
---

# East Court: remove the logs, centre the fire, and make the edges of the pit the seats

![screenshot](001.jpg)

**Summary:** The logs around the fire repeat what the edges of the pit already offer. Remove the logs, put the fire back in the centre of the pit, and make the edges work as benches that the player and NPCs can sit on.

**Transcript (fr):**
> Dans ce coin, les bûches sur lesquelles le joueur peut s'asseoir autour du feu sont un peu redondantes avec les bords du fossé. Donc il faudrait retirer les bûches, recentrer le feu au centre du fossé et faire en sorte que les bords du fossé agissent comme des bains sur lesquels les humanoïdes peuvent s'installer, s'asseoir comme le joueur ou les NPCs.

**Context:** Day 1, 08:35 · StartingTown (East Court, the sunk square) · player (18.3, -0.3, 16.7) facing 64° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 26.2 s

**Warnings / errors since the previous note:**

- 17:41:17 Assert: Assertion failed on expression: 'manager != NULL'
- 17:41:17 Assert: Assertion failed on expression: 'manager != NULL'
- 17:41:17 Assert: Assertion failed on expression: 'manager != NULL'
- 17:41:17 Assert: Assertion failed on expression: 'manager != NULL'

**Where to look:** `Prefabs/World/Groundworks/CLAUDE.md`: the seat tiers are "for the look" today, with no `Seat` on them. The fire and logs belong to the East Court (`Prefabs/World/EastCourt/CLAUDE.md`); NPC routines that use the logs as seats must move too.
