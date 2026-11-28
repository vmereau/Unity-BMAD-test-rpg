---
title: 'Place Osgar Pruitt in StartingTown'
type: 'feature'
created: '2026-11-28'
status: 'done'
baseline_commit: 'fd1b86f7'
context:
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Osgar Pruitt (`WarehouseManager`, npc-023), giver of the three Company trust quests, has NPC data and an
identity sheet but no scene instance, so `ManagersBottle` can't be implemented (quest prerequisite P1).

**Approach:** Add him as an `NPC_base Variant` at the StartingTown root with a `PersistentID` + own `KilledFact`, a
routine (Desk / Ramp / Sleep), two new routine spots and an owned bed in the warehouse tally room.

## Boundaries & Constraints

**Always:**
- Routine blocks, in this order (first match wins): `Ramp` 10–11 and `Ramp` 16–17 Stand at a new
  `NpcRoutineSpots/Spot_WarehouseManager_Ramp` (east, dock end of the warehouse landing at the top of the river ramp,
  ≈ (19.4, 4.65, 59.2), facing the quay and barge); `Desk` 06–21 Stand at a new `Spot_WarehouseManager_Desk` (tally
  room, west of the stool, ≈ (22.5, 4.65, 55.1), facing the desk, yaw 90); `Sleep` 21–06 in the new bed.
- `NpcRoutine._onTimeSkipped` = `Data/Events/OnTimeSkipped.asset`, `_dayNight` = the `DayNightConfig` the other
  routines use; `_torchAtNight` off (he sleeps all night).
- Bed: a `Bed_WorkerPallet` `WarehouseManagerBed` on the tally room floor in its free south strip (≈ (22.85, 4.65, 53.45),
  yaw 0, x 21.85..23.85, z 53.0..54.1), clear of `TallyFurniture` (desk/stool z ≥ 54.4, the small iron box z ≤ 52.9) and
  `CompanyStrongbox` (z ≥ 56.6). `Ownership` = `NPC_WarehouseManager`, name tag "Osgar's bed". `NpcApproach` on the
  NavMesh on the room's open floor between the bed and the door (≈ (22.25, 4.65, 54.45)); `NpcSleepAnchor` copied from
  `HobbsBed` (local (0.2, −0.48, 0.09), yaw 270).
- The bed lives under a new hand-owned scene root `CompanyTrust` (outside `Area1_Blockout`), not under `SmugglersTunnel`.
- `PersistentID._killedFact` = a new `Data/Enemies/StartingTown/Generic/KilledFact_WarehouseManager`, the same asset as
  `NPC_WarehouseManager._killedFact`; `entityType` = `NPC_WarehouseManager`.
- `NPC_WarehouseManager` added to `RA_Warehouse._ownerEntities` (Warehouse Guard kept), so a trespasser in the tally
  room wakes him into a trespass response, like Hobb in his hut. `RA_Warehouse` is restricted 21–06 only
  (`WarehouseInventory` P5, pulled in by the user at review), so the player can reach his desk by day.

**Ask First:** a NavMesh rebake, moving any existing object, or a block whose path stays partial in play mode.

**Never:** quest assets, memories or dialogue; code changes.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Desk | 08:00 / 13:00 / 19:00 | At the desk spot, facing the desk | N/A |
| Ramp | 10:30 / 16:30 | On the landing's dock end, facing the quay; walks there through `TallyDoor` and the hall | N/A |
| Night | 23:00 / 05:00 | Asleep in `WarehouseManagerBed` | N/A |
| Night trespass | Player walks into the tally room at 23:00 | Woken, trespass response (RA_Warehouse) | N/A |
| Day visit | Player in the tally room at 13:00 | Osgar and the guard ignore him (area open by day) | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scenes/StartingTown.unity` -- NPC instance, spots, bed, `RA_Warehouse` owners
- `Assets/_Game/Data/NPCs/WarehouseManager/NPC_WarehouseManager.asset` -- `_killedFact`
- `Assets/_Game/Data/Enemies/StartingTown/Generic/` -- `KilledFact_WarehouseManager` (copy of `KilledFact_GateGuard`'s type)
- `Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab` -- instance source (as `GateGuard`)
- `Assets/_Game/Prefabs/World/Beds/Bed_WorkerPallet.prefab` -- the bed; `HobbsBed` shows the children
- `Warehouse/TallyDoor` (`DoorNavLink`) -- the tally room's only NavMesh link to the hall, created at runtime

## Tasks & Acceptance

**Execution:**
- [x] `Data/Enemies/StartingTown/Generic/` -- create `KilledFact_WarehouseManager`, set it on `NPC_WarehouseManager` -- one fact per entity
- [x] `StartingTown.unity` -- `CompanyTrust/WarehouseManagerBed` with `Ownership`, name tag, `NpcApproach` / `NpcSleepAnchor` -- his bed
- [x] `StartingTown.unity` -- `Spot_WarehouseManager_Desk` / `_Ramp` under `NpcRoutineSpots`, sampled on the NavMesh -- routine targets
- [x] `StartingTown.unity` -- `WarehouseManager` instance at the scene root on the desk spot: `PersistentID`, `NpcRoutine` (blocks above) -- placement
- [x] `StartingTown.unity` -- `RA_Warehouse._ownerEntities` += `NPC_WarehouseManager`, `_useHours` 21–06 -- night trespass, open by day (P5)
- [x] `docs/World/Quests/WarehouseInventory.md` (P5 done), `Data/NPCs/WarehouseGuard/CLAUDE.md` -- record the night-only area
- [x] `Scenes/STARTING_TOWN.md`, `Scripts/AI/NPC/CLAUDE.md` (routine cast), `Data/NPCs/WarehouseManager/CLAUDE.md`, `docs/World/NPCs/npc-023-osgar-pruitt.md`, `docs/World/Quests/ManagersBottle.md` (P1 done) -- record the placement

**Acceptance Criteria:**
- Given the scene saved, when `quest_report audit` runs, then no new issue appears and `KilledFact_WarehouseManager` has its entity.
- Given play mode with the clock skipped to 08:00 / 10:30 / 13:00 / 16:30 / 19:00 / 23:00, when Osgar settles, then he is at the block's spot or asleep in his bed, with no partial-path or bed warnings in the console.

## Spec Change Log

- **Review 1 (edge case hunter):** with Osgar co-owning an all-day `RA_Warehouse`, he warned and then fought a player
  who came to his desk, blocking `ManagersBottle`'s start until `WarehouseInventory` P5. The user chose to ship P5 here:
  the frozen intent now makes the area 21–06 and drops the "never night-only" rule. Avoids: a quest giver hostile to
  anyone who talks to him. KEEP: Osgar as co-owner, the bed, spots and block order (all verified in play mode).

## Verification

**Manual checks:**
- `read_console` clean after the edits and the play test; in play mode `NavMesh.CalculatePath` desk ↔ ramp and ramp → bed approach is `PathComplete` (through the `TallyDoor` link).

## Suggested Review Order

**Placement and routine**

- Osgar's scene instance: killed fact, then the four blocks (Ramp twice before Desk, first match wins).
  [`StartingTown.unity:223232`](../../Assets/_Game/Scenes/StartingTown.unity#L223232)

- Why the bed sits on the south strip, and the door-link caveat for paths.
  [`STARTING_TOWN.md:648`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L648)

- The bed: owned by Osgar, name tag, approach and anchor children.
  [`StartingTown.unity:483012`](../../Assets/_Game/Scenes/StartingTown.unity#L483012)

- The two spots under `NpcRoutineSpots`.
  [`StartingTown.unity:42690`](../../Assets/_Game/Scenes/StartingTown.unity#L42690)
  [`StartingTown.unity:136686`](../../Assets/_Game/Scenes/StartingTown.unity#L136686)

**Restricted area (P5 pulled in at review)**

- `RA_Warehouse`: Osgar added as owner, restricted 21–06 only.
  [`StartingTown.unity:386597`](../../Assets/_Game/Scenes/StartingTown.unity#L386597)

- The area's description, and the cellar now named guard-only.
  [`STARTING_TOWN.md:53`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L53)

**Docs**

- Routine cast entry.
  [`CLAUDE.md:159`](../../Assets/_Game/Scripts/AI/NPC/CLAUDE.md#L159)

- Identity sheet's scene row.
  [`CLAUDE.md:70`](../../Assets/_Game/Data/NPCs/WarehouseManager/CLAUDE.md#L70)

- P1 and P5 marked done.
  [`ManagersBottle.md:17`](../../docs/World/Quests/ManagersBottle.md#L17)
  [`WarehouseInventory.md:22`](../../docs/World/Quests/WarehouseInventory.md#L22)
