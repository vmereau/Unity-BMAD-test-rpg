---
note: 7
session: 2026-12-27
recorded: 2026-12-27T17:50:43
type: improvement
system: scenes
status: done
spec: spec-wretches-pitside-ground-levelled.md
title: "Pitside: remove the stone terrace and put everything back on the ground"
---

# Pitside: remove the stone terrace and put everything back on the ground

![screenshot](007.jpg)

**Summary:** The stone terrace makes no sense here. Remove it, and bring the hut and everything standing on it back down to ground level.

**Transcript (fr):**
> Le terrassement en pierre ici ne fait pas trop de sens le supprimer et remettre la ute au niveau et les éléments qui sont posés dessus au niveau du sol.

**Context:** Day 1, 09:14 · StartingTown (Pitside, in front of the terrace) · player (33.6, 0.9, 18.3) facing 1° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 10.0 s

**Where to look:** Pitside's terrace (y 1.6, x 32–36.5, z 11.5–14.9) under `Hut_LowTar` and the card players' `CardCorner`: `camp-relief.json`, `TentCamp/Groundworks`. A removed shape leaves its old ground: add a `rect` that fills it (`Prefabs/World/Groundworks/CLAUDE.md`).
