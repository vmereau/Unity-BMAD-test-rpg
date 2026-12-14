---
note: 9
session: 2026-12-14
recorded: 2026-12-14T17:05:14
type: improvement
system: ui
status: planned
spec: spec-map-tab-drop-heading.md
title: Remove the redundant "Maps I carry" header in the Map tab
---

# Remove the redundant "Maps I carry" header in the Map tab

![screenshot](009.jpg)

**Summary:** In the Map tab, the "MAPS I CARRY" line above the list of owned maps is redundant and should be removed.

**Transcript (fr):**
> Dans l'interface de cartes, la ligne de texte maths-hikari est redondante et devrait être supprimée.

**Context:** Day 1, 08:58 · StartingTown · player (-12.1, 0.0, 2.3) facing 292° · nothing aimed at · no dialogue ·
Map tab open on screen (context says `menuOpen: false`) · quests: The Warden's Errand (0/2) · audio 8.1 s

**Warnings / errors since the previous note:**
- 17:04:09–17:05:07 · Warning ×9 · `[Combat] Cannot attack — airborne, blocking or drawing / sheathing`

**Where to look:** `Scripts/UI/Map/MapScreenUI.cs` (the "Maps I carry" column header); `Scripts/UI/Map/CLAUDE.md`.
Also, the HUD is drawn over this tab (see note 2).
