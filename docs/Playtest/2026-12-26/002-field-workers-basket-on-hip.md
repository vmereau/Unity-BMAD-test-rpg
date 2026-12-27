---
note: 2
session: 2026-12-26
recorded: 2026-12-26T11:24:24
type: improvement
system: assets
status: done
spec: spec-field-worker-harvest-basket.md
title: "Field workers should carry a basket on the hip while they harvest"
---

# Field workers should carry a basket on the hip while they harvest

![screenshot](002.jpg)

**Summary:** The harvest animation looks as if the worker holds a basket on the hip and puts the crop in it, but there is no basket. Use one from the assets if it fits, otherwise model one in Blender.

**Transcript (fr):**
> L'animation des travailleurs dans les champs devrait comporter une sorte de panier qu'ils portent sur leur hanche comme l'animation le suggère dans lequel ils prennent la récolte et ils la mettent dans le panier. Regardez si dans les assets il existe un panier qui ferait l'offaire ou sinon le modéliser avec Blender.

**Context:** Day 1, 08:34 · StartingTown (the wheat fields) · player (-2.4, 0.7, -133.2) facing 85° · aiming at `CampWorker_Field4` ("Talk") · no dialogue · menu closed · quests: The Warden's Errand (0/2), The Sweepings (0/1) · audio 25.4 s

**Where to look:** Work kind `Harvest` has no tool prop (`Scripts/AI/NPC/CLAUDE.md` → activities; clips `work harvest pick ground` / `work harvest pull plant`). Baskets already in the project, not tried yet: `SM_WickedBasket_01a`, `SM_Basket_UV` and `SM_basketA_a1` under `Assets/Hivemind`.
