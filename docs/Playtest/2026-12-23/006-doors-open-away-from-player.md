---
note: 6
session: 2026-12-23
recorded: 2026-12-23T15:33:18
type: improvement
system: world
status: done
spec: spec-door-and-seat-walk-up.md
title: "Doors should swing away from whoever opens them"
---

# Doors should swing away from whoever opens them

![screenshot](006.jpg)

**Summary:** A door should open in the direction the player is going through it, away from him, whichever side he opens
it from. Today it can swing towards him.

**Transcript (fr):**
> Une porte devrait pouvoir s'ouvrir dans le sens par laquelle on a travers, c'est-à-dire si j'ouvre une porte elle s'ouvre dans le sens opposé de là où je l'ouvre au lieu de s'ouvrir vers moi

**Context:** Day 1, 08:15 · StartingTown (gang boss's house, inside its open door) · player (47.6, 4.1, 12.4) facing
321° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 12.5 s

**Where to look:** `Scripts/World/DoorInteractable.cs`: the open pose is always the rest pose turned by one fixed
`_openAngle`. NPCs open the same doors (`Scripts/World/INTERACTION.md` → NPCs and doors). The door on the screenshot is
`BossCompoundFittings/Door_BossHouse`.

**Related:** [note 7](007-door-opening-walk-up-and-animation.md) (walk-up and animation for doors).
