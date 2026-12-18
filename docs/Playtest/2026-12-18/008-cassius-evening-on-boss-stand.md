---
note: 8
session: 2026-12-18
recorded: 2026-12-18T23:59:56
type: improvement
system: npc
status: done
title: Cassius should spend the evening on the stand above the arena
---

# Cassius should spend the evening on the stand above the arena

![screenshot](008.jpg)

**Summary:** In the evening Cassius stands by the water. He should rather be on the platform overlooking the arena, where
the player stands in the screenshot.

**Transcript (fr):**
> Le soir Cassius ne devrait pas se trouver au bord de l'eau mais plutôt sur l'estrade sur plombant l'arène, là où se trouve le joueur actuellement.

"sur plombant" is read as "surplombant".

**Context:** Day 2, 20:15 · StartingTown · player (45.3, 3.3, 26.4) facing 52° (on the boss stand) · nothing aimed at · no
dialogue · menu closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 11.1 s

**Where to look:** Cassius's 19–23 block `Spot_Cassius_Pit` (56.0, -0.7, 39.0) in `NpcRoutineSpots`; the stand and the
crowd spots 5–7 next to it: `Prefabs/World/FightPit/CLAUDE.md`.

**Done (2026-12-19):** Cassius now spends 19–23 on the boss's box (`Spot_Cassius_Stand`, label `Stand`), and watches other fights from there (crowd spot 4 moved onto the box).
