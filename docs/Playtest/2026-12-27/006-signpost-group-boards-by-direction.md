---
note: 6
session: 2026-12-27
recorded: 2026-12-27T17:48:53
type: improvement
system: world
status: done
spec: spec-signpost-grouped-arms.md
title: "The signpost's boards point everywhere, group them by direction"
---

# The signpost's boards point everywhere, group them by direction

![screenshot](006.jpg)

**Summary:** The signpost itself is fine, but boards pointing in every direction can't be read. Boards that lead roughly the same way should share one direction and be stacked above one another. The user offered to explain in more detail if needed.

**Transcript (fr):**
> Le panneau de signe est ok, mais les flèches qui vont dans tous les sens ce n'est pas possible. Il faut regrouper les flèches par sens, c'est-à-dire si c'est à peu près dans la direction les mettre les unes au dessus des autres pour éviter qu'il y ait des flèches qui partent dans tous les sens et que ce soit impossible à lire. Je ne sais pas si c'est très clair, si ce n'est pas clair, ce n'est pas grave, on le respectera plus précisément une fois.

**Context:** Day 1, 09:00 · StartingTown (the square) · player (2.9, 0.5, 28.2) facing 81° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 32.0 s

**Where to look:** `Signpost` under `CampMarks`: one board per target, each with its own `target` and `height` in `docs/World/Areas/area-001/camp-marks.json` (`Tools/World/Place Area 1 Camp Marks`). Its kettle board also changes with note 2.
