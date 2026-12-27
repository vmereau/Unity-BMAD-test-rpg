---
title: 'Field workers harvest into a basket'
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Field workers harvest into a basket

## Intent

**Problem:** The harvest clip holds the left arm round a basket and drops the crop in it, but there was no basket (playtest note 2026-12-26 / 2).

**Approach:** A work entry of the activity catalog can now also name a `wornProp`: a thing hung on a body bone while the clip plays, gone with
it, like the tool in the hand. `Harvest` wears the new `Tool_HarvestBasket`: the kit's oval basket (`SM_WickedBasket_01a`, 0.37 m) with cut wheat in it,
on the hips bone, standing on the raised thigh where the right hand opens. Every field carries wheat, the barley and oats ones too.
Checked in Play: the seven field workers carry it.

## Suggested Review Order

- What a work entry can hang on the body
  [`NpcActivityCatalogSO.cs:34`](../../Assets/_Game/ScriptableObjects/Entities/NPC/NpcActivityCatalogSO.cs#L34)

- Spawned with the clip, removed by every stop
  [`NpcActivityPerformer.cs:225`](../../Assets/_Game/Scripts/AI/NPC/NpcActivityPerformer.cs#L225)

- The basket, its crop mesh and the fitted pose
  [`SeatAndToolPrefabBuilder.cs:281`](../../Assets/_Game/Editor/World/SeatAndToolPrefabBuilder.cs#L281)

- Harvest must wear a basket, without a collider
  [`NpcActivityTests.cs:187`](../../Assets/Tests/EditMode/NpcActivityTests.cs#L187)
