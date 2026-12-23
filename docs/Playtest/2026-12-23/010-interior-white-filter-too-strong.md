---
note: 10
session: 2026-12-23
recorded: 2026-12-23T15:35:45
type: improvement
system: world
status: done
spec: spec-interior-and-torch-light.md
title: "The white filter on entering a building is too strong and too sudden"
---

# The white filter on entering a building is too strong and too sudden

![screenshot](010.jpg)

**Summary:** The whitish glow / filter that comes on when the player enters a building is too strong and arrives too
abruptly. Remove it or find an alternative. The user links this to [note 4](004-strange-glow-entering-huts.md) (huts).

**Transcript (fr):**
> La lueur ou le filtre blanc appliqué lorsqu'un joueur rentre dans un bâtiment est trop fort et trop brétal. Voir pour le supprimer ou trouver une alternative. Cette note est similaire à une note enregistrée précédemment concernant les lueurs blanches lorsqu'on rentre dans un bâtiment.

**Context:** Day 1, 20:38 · StartingTown (warehouse hall) · player (16.2, 4.7, 52.5) facing 309° · nothing aimed at ·
no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 21.5 s

**Warnings / errors since the previous note** (not about this remark):
- 15:35:27 · Warning · `[Ladder] Ladder_Hatch (climb): no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)`

**Where to look:** most likely the interior look volumes, `Environment/LookVolumes/CampInteriors` with
`Data/Look/Look_CampInterior`: post exposure +1.9 indoors against 0 outside, reached over a 0.6 m blend
(`Editor/World/InteriorDaylightBuilder.cs`: `EXPOSURE`, `BLEND`). `InteriorDaylight` sets the weight by the hour, full by
day. It is there because closed rooms are black at noon without it (`Scripts/World/FACT_OBJECTS.md` → InteriorDaylight), so
removing it needs another source of light.
