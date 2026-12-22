---
note: 1
session: 2026-12-16
recorded: 2026-12-16T18:42:19
type: improvement
system: quest
status: done
title: Sandwich quest objective should say "get" the ingredients, not "buy" them
---

# Sandwich quest objective should say "get" the ingredients, not "buy" them

![screenshot](001.jpg)

**Summary:** In "Bread, Onion and Pork", the journal's NEXT line says "Buy onion and salt pork from Tob, then cook the
sandwich at a fire." It should say something like "Get onion and salt pork (Tob sells them), then cook them at a fire",
because the player can obtain the ingredients by other means than buying them from Tob.

**Transcript (fr):**
> Pour la quête bread onion on pork, l'entrée next buy onion on salt pork from top then cook the sandwich at a fire, devrait être plus quelque chose comme obtenir onion et salt pork, top en vent et ensuite les cuisinés à en feu car le joueur peut obtenir les ingrédients par d'autres moyens que de les acheter à top

"top en vent" is read as "Tob en vend", and "cuisinés à en feu" as "cuisiner à un feu".

**Context:** Day 1, 08:36 · StartingTown · player (-12.2, 0.0, 19.5) facing 278° · nothing aimed at · no dialogue · menu
open on the Journal · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) · audio 26.8 s

**Warnings / errors since the previous note:**
- 18:37:33, 18:37:41 (×2) · Warning · `The referenced script on this Behaviour (Game Object 'Point Light (9)') is missing!`
- 18:37:36 · Assert ×4 · `Assertion failed on expression: 'manager != NULL'`
- 18:37:42 · Warning · `Mesh 'SM_RockBench_UV_LOD0' has more materials (3) than submeshes (1)`

**Where to look:** the "Cook it" step's `description` in `Data/Quests/WorkersSandwich/Quest_WorkersSandwich.asset`, and
the same line in `docs/World/Quests/WorkersSandwich.md`.
