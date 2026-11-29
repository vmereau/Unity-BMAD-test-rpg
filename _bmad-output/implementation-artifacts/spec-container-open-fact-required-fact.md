---
title: 'ContainerOpenFact required fact gate'
type: 'feature'
created: '2026-11-29'
status: 'done'
route: 'one-shot'
---

# ContainerOpenFact required fact gate

## Intent

**Problem:** WarehouseInventory crates are empty before the quest starts, but opening one then still set its
`Crate{N}Checked` fact for good, so the "Check the crates" step completed the moment the quest started (a quest step
part holds one fact, so the step can't be gated in data).

**Approach:** `ContainerOpenFact` gains an optional `_requiredFact` (any Fact, computed allowed): an open while it is
false is ignored and not remembered, so the first open after it turns true counts. A Missing (deleted) reference blocks
the gate instead of loosening it.

## Suggested Review Order

- The gate: Missing blocks, null = no gate, otherwise read through `GetFact`.
  [`ContainerOpenFact.cs:59`](../../Assets/_Game/Scripts/World/ContainerOpenFact.cs#L59)

- Missing-reference detection (fake-null vs truly empty slot).
  [`ContainerOpenFact.cs:26`](../../Assets/_Game/Scripts/World/ContainerOpenFact.cs#L26)

- Pure decision.
  [`ContainerOpenFact.cs:66`](../../Assets/_Game/Scripts/World/ContainerOpenFact.cs#L66)

- Open before the gate is ignored, then counts once.
  [`ContainerOpenFactTests.cs:111`](../../Assets/Tests/EditMode/ContainerOpenFactTests.cs#L111)

- A Missing gate blocks every open.
  [`ContainerOpenFactTests.cs:129`](../../Assets/Tests/EditMode/ContainerOpenFactTests.cs#L129)
