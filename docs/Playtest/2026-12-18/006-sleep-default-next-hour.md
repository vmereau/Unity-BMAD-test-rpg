---
note: 6
session: 2026-12-18
recorded: 2026-12-18T23:57:46
type: improvement
system: ui
status: done
title: Sleep dialog should default to the next full hour, not 06:00
---

# Sleep dialog should default to the next full hour, not 06:00

![screenshot](006.jpg)

**Summary:** When the player goes to sleep, the hour picker opens on 06:00 (21 hours from 09:52 in the screenshot). It
should open on the current hour plus one, rounded (10:00 here).

**Transcript (fr):**
> Lorsqu'on essaye de dormir, l'heure par défaut devrait être l'heure actuelle plus 1 arrondi, au lieu de 6 heures sous le temps.

"6 heures sous le temps" is read as "6 heures tout le temps".

**Context:** Day 2, 09:52 · StartingTown · player (-0.2, 0.5, 46.7) facing 354° · nothing aimed at · no dialogue · sleep
dialog open (cursor free) · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 10.7 s

**Where to look:** `SleepSystem` opens the UI with `_config.morningHour` (`Scripts/World/SleepSystem.cs:64`); hour math in
`SleepRules` (`Scripts/World/INTERACTION.md` → beds and sleep).
