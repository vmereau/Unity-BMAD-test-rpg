---
note: 3
session: 2026-12-16
recorded: 2026-12-16T18:44:07
type: improvement
system: ui
status: done
spec: spec-unavailable-button-look.md
title: Cook button should look disabled when ingredients are missing
---

# Cook button should look disabled when ingredients are missing

![screenshot](003.jpg)

**Summary:** As with the Buy button, the Cook button doesn't look unavailable when the player lacks the ingredients. Its
outline and the word "Cook" should both be greyed, so that it reads as a disabled button.

**Transcript (fr):**
> Pareil pour l'entrée précédente, concernant l'achat des objets et un marchand en ayant pas assez d'argent, le bouton COOK, lorsqu'on n'a pas assez d'ingrédients, devrait être grisé, donc les contours peut-être grisé et les mots COOK aussi grisé, comme si ce n'était pas disponible, comme si le bouton était disabled.

**Context:** Day 1, 08:51 · StartingTown · player (-15.4, 0.1, 12.5) facing 313° · Cooking Fire screen, Recipes view,
Worker's Sandwich selected (MISSING 3) · menu closed · quests: The Warden's Errand (0/2), Bread, Onion and Pork (1/2) ·
audio 28.3 s

**Where to look:** `Scripts/UI/Crafting/CookingRecipeActions.cs` (`SetButton` sets `interactable` but leaves the label
colour alone) and `Prefabs/UI/Cooking/CookingRecipeActions.prefab`. The same card serves Forge. Worth one shared disabled
look with [note 2](002-buy-button-unaffordable-state.md).
