---
title: "The arrival guards watch the gate and the square"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# The arrival guards watch the gate and the square

## Intent

**Problem:** Both guards stood beside the gate, looking at nothing (playtest note 2026-12-27 / 9).

**Approach:** One stands in the gateway looking out, the other inside looking at the square. Each also takes a day watch up his tower (10–12 and 15–17); while the first is up, the second holds the gateway.

## Suggested Review Order

- The routine cast
  [`CLAUDE.md:268`](../../Assets/_Game/Scripts/AI/NPC/CLAUDE.md#L268)

## Checked

In Play at 08:00, 11:00 and 16:00: both guards at the right place, facing the right way. Scene data only: the spots and the two routines in `StartingTown.unity`.
Afterwards the left guard's all-day block was split into 02–10 and 12–20 (same behaviour), so no spot is booked twice: `NpcBedDataTests`.
