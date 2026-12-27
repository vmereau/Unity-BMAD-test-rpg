---
title: "NPCs look about and stretch now and then"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# NPCs look about and stretch now and then

## Intent

**Problem:** NPCs with nothing to do stood motionless (playtest note 2026-12-27 / 10).

**Approach:** Three Mixamo clips (look around, stretch the neck, stretch the arms), arms and head only, every 25 to 70 seconds and never the same twice running. Only for an NPC standing on its own routine, not in a crowd, a fight or a story scene. With a torch, shield or weapon in hand the arm stretch is left out.

## Suggested Review Order

- When one plays
  [`NpcActivityPerformer.cs:130`](../../Assets/_Game/Scripts/AI/NPC/NpcActivityPerformer.cs#L130)

- Which ones
  [`NpcActivityRules.cs:93`](../../Assets/_Game/Scripts/AI/NPC/NpcActivityRules.cs#L93)

- Settings
  [`NpcActivityCatalogSO.cs:123`](../../Assets/_Game/ScriptableObjects/Entities/NPC/NpcActivityCatalogSO.cs#L123)

- The builder
  [`IdleClipBuilder.cs:18`](../../Assets/_Game/Editor/Characters/IdleClipBuilder.cs#L18)

- Tests
  [`NpcActivityTests.cs:204`](../../Assets/Tests/EditMode/NpcActivityTests.cs#L204)

## Checked

Full EditMode suite: 5097 of 5098, the one failure being a list of allowed UpperBody states that did not know the new idles; fixed, and its class passes with `NpcActivityTests` and `CampMarksTests` (98 of 98). In Play: 52 idles in 75 s over 72 NPCs, 3 at most for one of them. Captures of the arm stretch.
