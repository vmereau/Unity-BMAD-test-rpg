---
note: 1
session: 2026-12-26
recorded: 2026-12-26T11:22:00
type: bug
system: world
status: done
spec: spec-farm-manager-bed-clear-of-wall.md
title: "The bed in the farm manager's house goes through the wall"
---

# The bed in the farm manager's house goes through the wall

![screenshot](001.jpg)

**Summary:** The bed clips through the wall. On the screenshot the head end is in the wall: the foot posts show, the head posts don't.

**Transcript (fr):**
> Le lit clip à travers le mur

**Context:** Day 1, 08:15 · StartingTown (the farm manager's house) · player (-21.4, 0.9, -64.8) facing 70° · aiming at `Bed_Good_Rust_0` ("Sleep") · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 3.8 s

**Warnings / errors since the previous note:**

- 11:19:51 Assert: Assertion failed on expression: 'manager != NULL'
- 11:19:51 Assert: Assertion failed on expression: 'manager != NULL'
- 11:19:51 Assert: Assertion failed on expression: 'manager != NULL'
- 11:19:51 Assert: Assertion failed on expression: 'manager != NULL'
- 11:19:58 Warning: [Ladder] Ladder_Hatch (climb): no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)

**Where to look:** `Bed_Good_Rust_0`, in the manager's house furniture under `Camp/Farm/Interior` (`Prefabs/World/Farm/CLAUDE.md`).
