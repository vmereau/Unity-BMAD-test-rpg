---
title: 'Hide the Cook beer topic once ManagersBottle is over'
type: 'bugfix'
created: '2026-12-01'
status: 'done'
route: 'one-shot'
---

# Hide the Cook beer topic once ManagersBottle is over

## Intent

**Problem:** Aldric Sorn's "Osgar sent me for a beer." topic (`Mem_Cook_Beer`) only hid itself after it was played, so it was still offered once the player had finished ManagersBottle another way (for example with a beer bought from the shop), or after Osgar died.

**Approach:** Add `QuestFact_ManagersBottle_Completed` and the quest's fail fact `KilledFact_WarehouseManager` to the memory's `invalidationConditions`. This is a data-only change and needs no code.

## Suggested Review Order

**Topic gating**

- Entry point: the two new invalidation facts (quest completed, Osgar dead)
  [`Mem_Cook_Beer.asset:19`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Beer.asset#L19)

**Docs**

- Cook asset reference row updated
  [`CLAUDE.md:67`](../../Assets/_Game/Data/NPCs/Cook/CLAUDE.md#L67)
