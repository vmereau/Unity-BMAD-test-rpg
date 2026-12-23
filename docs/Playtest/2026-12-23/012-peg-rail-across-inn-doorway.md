---
note: 12
session: 2026-12-23
recorded: 2026-12-23T15:45:18
type: bug
system: world
status: done
spec: spec-camp-playtest-fixes.md
title: "A peg rail hangs across a doorway upstairs in the Short Measure"
---

# A peg rail hangs across a doorway upstairs in the Short Measure

![screenshot](012.jpg)

**Summary:** A coat rail in the inn's dormitory is fixed half across the open doorway. It should move to the left or to
the right, onto the wall.

**Transcript (fr):**
> Il y a une sorte de porte manteau qui est accrochée en travers de la porte, il faudrait le déplacer à gauche ou à droite

**Context:** Day 1, 21:54 · StartingTown (the Short Measure, upstairs dormitory) · player (-25.0, 4.1, -21.4) facing 1° ·
nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Strange Note (0/0) · audio 7.3 s

**Warnings / errors since the previous note** (not about this remark):
- 15:41:25 (×6) · Warning · `Too many additional punctual lights shadows to look good, URP removed 20–38 shadow maps ...` → [note 18](018-shadow-atlas-warnings-back.md)
- 15:41:29–15:41:31 (×4) · Warning · `[NpcVoice] ... no clip for Barks_Crowd_PlayerHit / _Win ... — subtitle only`

**Where to look:** `Camp/ShortMeasure/Interior/House/PegRail_6` at (-24.6, 5.7, -22.3), in front of `Door_Keeper` (hinge at
x -25.6). It is a good of the inn's model script (`build_short_measure.py`, `PegRail` entries): move it there, or a rebuild
puts it back.
