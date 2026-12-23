---
note: 8
session: 2026-12-23
recorded: 2026-12-23T15:34:05
type: bug
system: scenes
status: done
spec: spec-camp-playtest-fixes.md
title: "Two benches and a log are stacked on each other at the gang fire"
---

# Two benches and a log are stacked on each other at the gang fire

![screenshot](008.jpg)

**Summary:** Beside the gang's fire, two benches cross each other and a log seat lies under them. One of the benches also
reaches into the fire's stone ring.

**Transcript (fr):**
> Il y a deux bancs et une bûche. On pile les uns sur les autres.

("On pile" is probably "empilés".)

**Context:** Day 1, 08:21 · StartingTown (gang corner, at the fire) · player (33.3, 0.6, 17.4) facing 318° · aiming at
`Seat_A` ("Sit", Log) · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 5.0 s

**Where to look:** the gang corner's `Bench_*` and `LogSeat` pieces in `StartingTown`
(`Prefabs/World/GangCorner/CLAUDE.md`). They don't overlap at the places written in the prefab, so compare with where
the seats stand in the scene.
