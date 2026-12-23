---
note: 7
session: 2026-12-23
recorded: 2026-12-23T15:33:34
type: improvement
system: player
status: done
spec: spec-door-and-seat-walk-up.md
title: "Opening a door should have a walk-up and an animation, like ladders"
---

# Opening a door should have a walk-up and an animation, like ladders

![screenshot](007.jpg)

**Summary:** Ideally, using a door works like using a ladder: the player walks to a spot in front of the door, then plays
a door-opening animation.

**Transcript (fr):**
> et idéalement implémenter une animation d'ouverture de portes similaire aux échelles, c'est-à-dire que le joueur se déplace devant la porte pour l'ouvrir et joue une animation d'ouverture de portes.

**Context:** Day 1, 08:17 · StartingTown (gang boss's house, inside its open door) · player (47.7, 4.1, 12.5) facing
68° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 16.1 s

**Where to look:** the ladder walk-up (`spec-ladder-walk-up.md`, `Scripts/Player/PLAYER_STATES.md` → Climbing):
`LadderApproach` and `PlayerController.Drive`. Doors: `Scripts/World/DoorInteractable.cs`.

**Related:** [note 6](006-doors-open-away-from-player.md) (which way the door swings),
[note 9](009-sit-walk-up-and-animation.md) (the same request for seats).
