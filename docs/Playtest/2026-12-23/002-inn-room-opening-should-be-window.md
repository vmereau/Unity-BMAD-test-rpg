---
note: 2
session: 2026-12-23
recorded: 2026-12-23T02:26:55
type: improvement
system: world
status: done
spec: spec-short-measure-yard-window.md
title: The Short Measure's upstairs opening on the yard looks like a door, it should be a window
---

# The Short Measure's upstairs opening on the yard looks like a door, it should be a window

![screenshot](002.jpg)

**Summary:** One of the inn's guest rooms has a door-sized opening in its outer wall, above the lean-to roof on the
garrison side. It reads as a door leading nowhere; it should be a window.

**Transcript (fr):**
> Pourquoi il y a une porte qui sort de l'une des chambres de l'auberge ? Ce devrait être une fenêtre.

**Context:** Day 1, 08:29 · StartingTown (on the tavern's lean-to roof) · player (-17.3, 3.5, -30.4) facing 177° ·
nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 8.2 s

**Why it is there:** it was built as room 2's "yard window", cut down to the floor on purpose so that the player can step
out onto the lean-to (`Art/Environment/Camp/SHORT_MEASURE_CONCEPTS.md`). **Decided by the user (2026-12-23):** a
real window, and the way out onto the lean-to is closed.

**Where to look:** `YARD_WINDOW` in `Art/Environment/Camp/models/short measure/Source~/build_short_measure.py` (1.1 m wide,
from just above the upper floor to 5.13), then the rebuild steps of `Prefabs/World/ShortMeasure/CLAUDE.md`.
