---
note: 23
session: 2026-12-24
recorded: 2026-12-24T15:21:30
type: bug
system: world
status: done
spec: spec-playtest-2026-12-24-fixes.md
title: "The player gets stuck inside a prop next to the tavern"
---

# The player gets stuck inside a prop next to the tavern

![screenshot](023.jpg)

**Summary:** Walking or running past a prop, the player ended up inside it and couldn't get out: jumping, moving and crouching did nothing. Check the colliders, and find out why the player can enter some props and stay stuck there.

**Transcript (fr):**
> Ici, j'ai un souci où le joueur est bloqué à travers un des objets du décor, alors que j'ai eu le malheur de courir ou de marcher à côté. Il faut vérifier les collisions et identifier pourquoi le joueur peut rentrer dans certains assets props dans le décor et s'y retrouver bloqué. J'essaie de sauter et de me déplacer de crotch, mais rien n'y fait.

**Context:** Day 2, 22:30 · StartingTown (south side of the Short Measure) · player (-22.8, 0.9, -29.7) facing 109° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2), Bigger Than It Looks (1/6), A Look in the Cellar (0/1), One Calf Short (0/1), Better Work, Better Food (0/4) · audio 25.6 s

**Warnings / errors since the previous note:**

- 15:21:52 Warning: [Combat] Cannot dodge while airborne

**Where to look:** Outside the south wall of the Short Measure, on the garrison yard's side, at the position above. Which prop holds the player isn't identified: the screenshot shows grass, the wall and planks at the player's feet.
