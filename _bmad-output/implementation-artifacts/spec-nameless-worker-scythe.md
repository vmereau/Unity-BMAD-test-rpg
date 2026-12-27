---
title: "A nameless worker's scythe"
type: 'chore'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# A nameless worker's scythe

## Intent

**Problem:** The scythe of *Left in the Meadow* can be picked up before its quest, and its name and description gave away Pim's story
(playtest note 2026-12-26 / 3).

**Approach:** The item is "Worker's Scythe", with a description that only says it probably belongs to a field worker. The asset, its fact and ids keep
their names. The quest's title and step already name Pim only once the player has talked to him.

## Suggested Review Order

- Name and description
  [`Item_PimsScythe.asset:16`](../../Assets/_Game/Data/Items/Quest/Item_PimsScythe.asset#L16)

- The quest's document says the same
  [`LeftInTheMeadow.md:258`](../../docs/World/Quests/LeftInTheMeadow.md#L258)
