---
note: 5
session: 2026-12-23
recorded: 2026-12-23T15:32:22
type: bug
system: world
status: done
spec: spec-camp-playtest-fixes.md
title: "The gang merchant's stall blocks the entrance of his hut"
---

# The gang merchant's stall blocks the entrance of his hut

![screenshot](005.jpg)

**Summary:** The counter of the gang's market stall stands right in front of the doorway of the merchant's hut, so the
player can't get in.

**Transcript (fr):**
> l'entrée de la hut du marchand du gang est bloqué par son étal

**Context:** Day 1, 08:07 · StartingTown (gang corner, in front of the market stall) · player (26.5, 0.5, 33.4) facing
10°, camera on the stall behind him · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) ·
audio 6.9 s

**Where to look:** the `MarketFront` piece of the gang corner (`Prefabs/World/GangCorner/CLAUDE.md`), centred on
(26.1, 30.6), and the hut behind it, `TentCamp/MafiaZone/worker-hut-30`, whose doorway is at about (26.9, 29.6).
