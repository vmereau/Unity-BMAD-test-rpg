---
note: 3
session: 2026-12-23
recorded: 2026-12-23T02:27:13
type: improvement
system: world
status: done
spec: spec-garrison-tower-taller.md
title: The garrison's watchtower should rise slightly above the inn's roof
---

# The garrison's watchtower should rise slightly above the inn's roof

![screenshot](003.jpg)

**Summary:** The garrison's watchtower could be a little taller, so that it just clears the roof of the inn next to it.
Said as a "maybe".

**Transcript (fr):**
> La taille de la tour de guée de la garrison devrait peut-être être légèrement augmentée pour qu'elle dépasse un tout petit peu du toit de l'auberge

**Context:** Day 1, 08:31 · StartingTown (on the tavern's lean-to roof) · player (-17.4, 3.5, -30.4) facing 204° · aiming at
`Ladder_Tower (climb)` ("Climb down") · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 12.2 s

**Decided by the user (2026-12-23):** 1.2 m taller, to clear the near ridge (south house).

**Where to look:** `TOWER_RUNGS` in `Art/Environment/Camp/models/garrison/Source~/build_garrison.py`: the deck and roof
heights follow from the ladder's rungs (0.245 m each), then `Prefabs/World/Garrison/CLAUDE.md` for the rebuild. Designed
heights: tower roof top about y 7.5; inn ridges 8.5 (south house, beside the tower) and 9.4 (north house). Clearing the
near ridge takes about 1.2 m (5 rungs), clearing both about 2.2 m (9 rungs). The inn's spec kept its ridges under y 9.5
so that the keep stays the only landmark.
