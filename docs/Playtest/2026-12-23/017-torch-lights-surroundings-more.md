---
note: 17
session: 2026-12-23
recorded: 2026-12-23T16:47:23
type: improvement
system: inventory
status: done
spec: spec-interior-and-torch-light.md
title: "The torch should light the surroundings a little more"
---

# The torch should light the surroundings a little more

![screenshot](017.jpg)

**Summary:** At night and in dark places, the torch doesn't light enough around the player. The brightness of the area it
lights directly is fine as it is. What is missing is a little more light beyond that area, on the surroundings, where
everything falls to black.

**Transcript (fr):**
> Je trouve que dans les envois sombres et la nuit, la torche ne s'en éclaire pas assez autour du joueur. En ce qui concerne la lumière directe, je trouve que la situation actuelle est raisonnable, mais je ne sais pas trop m'expliquer ça. Mais en dehors de la surface éclairée directement autour du joueur actuellement, il devrait y avoir un peu plus de lumière pour un peu plus éclairer là dans l'entour. Je ne sais pas trop comment expliquer ça, mais voilà. Sinon, tout simplement, la torche devrait un peu plus éclairer là dans l'entour qu'actuellement.

**Context:** Day 1, 23:02 · StartingTown (under a tree, away from the camp's lights) · player (-60.0, 2.3, 63.3) facing
353°, lit torch in hand · nothing aimed at · no dialogue · menu closed · quests: The Warden's Errand (0/2) · audio 46.8 s

**Warnings / errors since the previous note** (not about this remark):
- 16:47:16–16:47:17 (×4) · Warning · `Too many additional punctual lights shadows to look good, URP removed 2–32 shadow maps ...` → [note 18](018-shadow-atlas-warnings-back.md)

**Where to look:** the torch's point light in `Prefabs/Items/Torch/Torch_Visual.prefab` (range 8 m, intensity 4), driven by
`Scripts/Inventory/TorchLight.cs`. Raising the intensity alone would also brighten the near area, which should stay as it is.

**Follow-up (user, 2026-12-23, with a drawing):** the lit area itself has to extend, out to a ring about 7 m from the player. Done: the
light is shaped, unchanged at the feet and stronger toward the far ground.
