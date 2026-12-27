---
note: 3
session: 2026-12-27
recorded: 2026-12-27T17:46:52
type: improvement
system: scenes
status: done
spec: spec-wretches-pitside-ground-levelled.md
title: "Wretches' Corner: the plank ways block the player, who has to jump"
---

# Wretches' Corner: the plank ways block the player, who has to jump

![screenshot](003.jpg)

**Summary:** The ditches are a good thing, but the plank ways across them stand too high to step on, so the player is blocked and has to jump. Walking from one side to the other should be seamless: either smooth the ground and the planks, or turn the planks so that they follow the path. The user wants the area rethought.

**Transcript (fr):**
> Dans le vrête cheese corner, le pathing devrait être plutôt smooth. Actuellement, il y a des fossés, c'est une bonne chose, mais les ponts pourraient traverser, bloquent le passage du joueur et il doit sauter pour se déplacer, etc. Il faudrait soit smooth tout ça pour que le joueur puisse marcher de manière similest dans un coin à un autre sans être bloqué par un pont parce que c'est trop élevé que ce soit une marche. Ou changer la orientation des ponts pour que ce soit bien dans l'aignement du chemin, etc. Il faut repenser cette zone.

**Context:** Day 1, 08:44 · StartingTown (Wretches' Corner) · player (-13.1, 0.0, 37.0) facing 323° · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 36.8 s

**Where to look:** The rain gully and its two plank ways: `camp-relief.json` and `TentCamp/Groundworks`. `Prefabs/World/Groundworks/CLAUDE.md` lists it as a known limit ("the planks cross it at knee height") and gives the player's step as 0.3 m.
