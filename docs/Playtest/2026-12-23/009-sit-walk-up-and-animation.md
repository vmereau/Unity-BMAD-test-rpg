---
note: 9
session: 2026-12-23
recorded: 2026-12-23T15:34:32
type: improvement
system: player
status: done
spec: spec-door-and-seat-walk-up.md
title: "Sitting down should have a walk-up and an animation, like ladders"
---

# Sitting down should have a walk-up and an animation, like ladders

![screenshot](009.jpg)

**Summary:** Ideally, sitting works like using a ladder: the player walks to a point beside the chosen seat, then plays an
animation of sitting down.

**Transcript (fr):**
> Idéalement, implementer une animation pour s'asseoir, un peu similaire à celle des échelles, c'est-à-dire que le joueur se dirige à côté du spot sélectionné et joue une animation pour s'asseoir.

**Context:** Day 1, 08:24 · StartingTown (gang corner, long room) · player (25.2, 0.9, 15.2) facing 92° · aiming at
`Seat_B` ("Sit", Bench) · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 12.2 s

**Where to look:** `Scripts/Player/PlayerSeating.cs` puts the body straight on the seat's anchor
(`Scripts/World/INTERACTION.md` → Seats); each `Seat` already has an `_approach` point to walk to. The ladder walk-up:
`spec-ladder-walk-up.md`.

**Related:** [note 7](007-door-opening-walk-up-and-animation.md) (the same request for doors).
