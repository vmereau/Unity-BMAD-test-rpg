---
title: "Pim mows the wheat once he has his scythe back"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Pim mows the wheat once he has his scythe back

## Intent

**Problem:** After the player brought Pim's scythe back, his day didn't change (playtest note 2026-12-26 / 4).

**Approach:** A new work kind, Reap: by day Pim stands at the edge of the standing wheat and mows, scythe in both hands. Mixamo's Harvesting clip walks and holds its shaft like a sword, so only its turn of the body is used; the rest is baked by an editor tool that keeps the feet planted and both hands on the grips. His routine changes on the fact set when he gets the scythe back.

## Suggested Review Order

- The baker
  [`ReapClipBaker.cs:21`](../../Assets/_Game/Editor/Characters/ReapClipBaker.cs#L21)

- The work kind
  [`NpcRoutineBlock.cs:44`](../../Assets/_Game/Scripts/AI/NPC/NpcRoutineBlock.cs#L44)

- The fingers follow the clip
  [`NpcActivityPerformer.cs:178`](../../Assets/_Game/Scripts/AI/NPC/NpcActivityPerformer.cs#L178)

- The scythe as held
  [`build_quest_props.py:67`](../../Assets/_Game/Art/Environment/Camp/models/quest%20props/Source~/build_quest_props.py#L67)

- Tests
  [`NpcActivityTests.cs:238`](../../Assets/Tests/EditMode/NpcActivityTests.cs#L238)

## Checked

Full EditMode suite: 5097 of 5098, the one failure being a list of allowed UpperBody states that did not know the new idles; fixed, and its class passes with `NpcActivityTests` and `CampMarksTests` (98 of 98). In Play, with the fact set by hand: Pim walks to the wheat and mows 9 s later, blade in the stalks. The quest was not played from start to end.
