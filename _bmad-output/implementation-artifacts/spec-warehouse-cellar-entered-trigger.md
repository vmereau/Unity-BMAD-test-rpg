---
title: 'WarehouseCellar P2: cellar entered trigger'
type: 'feature'
created: '2026-11-29'
status: 'done'
route: 'one-shot'
---

# WarehouseCellar P2: cellar entered trigger

## Intent

**Problem:** The WarehouseCellar quest needs a fact for "the player got into the warehouse cellar", by any way in
(dock door, the tunnel), and nothing set one.

**Approach:** A `WorldFactTrigger` `SmugglersTunnel/DiscoveryTriggers/CellarEnteredTrigger` with one `Shape` box over
the cellar's main room only (x 14.15..19.55, z 50.45..58.65, y −0.4..2.6: 0.3 m in from the walls, clear of the passage
and the side room, far under the hall floor) → new `WorldFact_WarehouseCellar_Entered` (`Data/Facts/`). No gates, no code.

## Suggested Review Order

- Trigger placement, who sets the fact, and its limits
  [`STARTING_TOWN.md:626`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L626)

- Prerequisite marked done
  [`WarehouseCellar.md:19`](../../docs/World/Quests/WarehouseCellar.md#L19)

- The new fact asset
  [`WorldFact_WarehouseCellar_Entered.asset`](../../Assets/_Game/Data/Facts/WorldFact_WarehouseCellar_Entered.asset)
