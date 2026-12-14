---
note: 2
session: 2026-12-14
recorded: 2026-12-14T16:58:35
type: improvement
system: ui
status: planned
spec: spec-menu-tabs-hide-hud-and-scrim.md
title: Every menu tab should hide the HUD and use the Inventory's tinted background
---

# Every menu tab should hide the HUD and use the Inventory's tinted background

![screenshot](002.jpg)

**Summary:** The Inventory tab hides the game HUD, but the Journal, Glossary, Stats, Skills and Factions tabs do not.
All tabs should hide the HUD the same way and share the Inventory's slightly bluish background tint. The Map tab
shows the same problem (note 9's screenshot: health / stamina bars, action bar and clock drawn over the menu).

**Transcript (fr):**
> Les écrans de l'inventaire cachent le HUD de jeu, alors que les autres écrans Journal Glossary Stats Kids Faction ne le cachent pas, il faut que les autres écrans cachent le HUD de la même manière que l'inventaire et qu'il a même teinte de fond un peu bleuté.

**Context:** Day 1, 08:05 · StartingTown · player (-37.1, 2.4, 35.5) facing 110° · nothing aimed at · no dialogue ·
Inventory tab open on screen (context says `menuOpen: false`) · cursor unlocked · no active quest · audio 19.2 s

**Warnings / errors since the previous note:**
- 16:58:45–16:58:52 · Warning ×10 · `[Combat] Cannot attack — airborne, blocking or drawing / sheathing`

**Where to look:** `Scripts/UI/HUD/HideHudWhileOpen.cs` + `HudVisibilityUI` (its doc lists the Game Menu Panel as a
HUD hider, yet the HUD shows over the Map tab); `Scripts/UI/Screens/CLAUDE.md` for the tab panels.
