---
title: 'Place Edwy Marl and Ketch in StartingTown'
type: 'feature'
created: '2026-11-28'
status: 'done'
baseline_commit: '5f885505'
context:
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The SmugglersTunnel accomplices Edwy Marl (`GateGuard`, npc-021) and Ketch (`GangDoorman`, npc-022) have NPC
data and identity sheets but no scene instance, so their topics can't be played, the gate guard's chest and bed have no
owner, and the 02–03 meeting fires on the Dock Guard alone (quest prerequisite P8).

**Approach:** Add both as `NPC_base Variant` instances in StartingTown with a `PersistentID` + own `KilledFact`,
routines, Ketch's keys and a bed for each, then wire Ketch into `MeetingTrigger` and `RA_GangBasement`.

## Boundaries & Constraints

**Always:**
- Edwy: 21–06 Stand at a new `NpcRoutineSpots/Spot_GateGuard_Night` in the wilderness gateway (camp side, by Harl's
  `Spot_RacketGuard_WildernessGate`); 06–14 Sleep in `SmugglersTunnel/GateGuardBed` (barracks `Bunk_1`); 14–21 Stand off
  duty at a new `Spot_GateGuard_Yard` in the garrison yard by the well. `GateGuardBed` and `GateGuardChest` owned by him.
- Ketch: 06–21 Stand at a new `Spot_GangDoorman_Deck` on the gang house deck by `GangHouse/HiddenDoor`; 02–03 Stand at
  `SmugglersTunnel/Spot_SmugglingMeeting` (block label `Meeting`); 21–02 and 03–06 Sleep in a new `Bed_FloorPallet`
  `KetchBed` (owned by him, name tag "Ketch's bed") inside graybox `TentCamp/MafiaZone/worker-hut-28` (user's choice: the
  Mafia zone). `_startingItems`: `Key_GangTunnel` + `Key_GangBasement`.
- Each NPC's `PersistentID._killedFact` is a new `KilledFact_GateGuard` / `KilledFact_GangDoorman`, the same asset as
  `NPC_<Name>._killedFact`. Bed `NpcApproach` on the NavMesh, path from each NPC's other spots `PathComplete`.
- Ketch's brain in `MeetingTrigger._extraRequiredNpcs`; `NPC_GangDoorman` added to `RA_GangBasement._ownerEntities`
  (Brann kept).
- All new objects are hand-owned (outside `Area1_Blockout`), so no tool run removes them.

**Ask First:** a NavMesh rebake, moving any existing object, or a spot that fails its path check.

**Never:** quest assets, memories or dialogue (that's `/quests:implement SmugglersTunnel`); changes to Harl's toll gate;
code changes.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Night gate | 22:00 | Edwy stands in the gateway; Harl is at his night spot | N/A |
| Meeting | 02:30, player in the basement | Ketch and the Dock Guard by `Spot_SmugglingMeeting`; `MeetingSeen` set | Ketch killed or knocked out: the meeting never fires (accepted: his evidence path is gone) |
| Ketch's way in | 02:00 from `KetchBed` | Walks to the deck, unlocks and relocks `HiddenDoor` with his key | N/A |
| Edwy's chest | Player takes the key while Edwy sleeps by day | Theft of an owned item, `GateGuardKeyFound` set | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scenes/StartingTown.unity` -- scene: NPC instances, spots, bed, trigger and area wiring
- `Assets/_Game/Data/NPCs/GateGuard/NPC_GateGuard.asset`, `GangDoorman/NPC_GangDoorman.asset` -- `_killedFact`
- `Assets/_Game/Data/Enemies/StartingTown/Generic/` -- `KilledFact_GateGuard`, `KilledFact_GangDoorman`
- `Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab` -- instance source (as `DockGuard`, `BarnGuard`)
- `Assets/_Game/Prefabs/World/Beds/Bed_FloorPallet.prefab` -- Ketch's bed; `HobbsBed` shows the `NpcApproach` / `NpcSleepAnchor` children
- `SmugglersTunnel/GateGuardBed` -- has no `NpcApproach` / `NpcSleepAnchor` yet (copy `BarnGuardBed`'s on `Bunk_0`)

## Tasks & Acceptance

**Execution:**
- [x] `Data/Enemies/StartingTown/Generic/` -- create `KilledFact_GateGuard` / `_GangDoorman`, set them on the NPC assets -- one fact per entity (V5)
- [x] `StartingTown.unity` -- instantiate `GateGuard` and `GangDoorman` at the scene root (like `DockGuard`): `PersistentID` entity type + killed fact, `NpcRoutine` blocks above, Ketch's starting items -- placement
- [x] `StartingTown.unity` -- add the three spots under `NpcRoutineSpots`, sampled on the NavMesh, facing their post -- routine targets
- [x] `StartingTown.unity` -- `KetchBed` under `SmugglersTunnel` inside worker-hut-28, `Ownership` Ketch; `NpcApproach` / `NpcSleepAnchor` for it and `GateGuardBed`; `Ownership` Edwy on `GateGuardBed` / `GateGuardChest` -- beds and owned goods
- [x] `StartingTown.unity` -- `MeetingTrigger._extraRequiredNpcs` += Ketch, `RA_GangBasement._ownerEntities` += `NPC_GangDoorman` -- meeting and trespass
- [x] `Scenes/STARTING_TOWN.md`, `Scripts/AI/NPC/CLAUDE.md` (routine cast), `GateGuard/CLAUDE.md`, `GangDoorman/CLAUDE.md`, `docs/World/Quests/SmugglersTunnel.md` (P8 done) -- record the placement, drop the TODOs

**Acceptance Criteria:**
- Given the scene saved, when `quest_report audit` runs, then no new issue appears and both killed facts have their entity.
- Given play mode with the clock skipped to 22:00 / 08:00 / 16:00 / 02:30, when each NPC settles, then he is at the block's spot or asleep in his bed, with no partial-path or bed warnings in the console.
- Given 02:30 and the player in the basement, when both men are at the meeting spot, then `WorldFact_Smuggling_MeetingSeen` is set.

## Verification

**Manual checks:**
- `read_console` clean after the edits and after the play test; `NavMesh.CalculatePath` from each spot to the next block's spot and each bed approach returns `PathComplete`.

## Suggested Review Order

**Placement and routines**

- Where each new object sits and why (accomplices paragraph, beds, spots).
  [`STARTING_TOWN.md:628`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L628)

- Ketch's scene instance: keys, killed fact, routine blocks (Deck / Meeting / Sleep ×2).
  [`StartingTown.unity:362565`](../../Assets/_Game/Scenes/StartingTown.unity#L362565)

- Edwy's scene instance: Gate / Sleep / Yard blocks, night torch.
  [`StartingTown.unity:499652`](../../Assets/_Game/Scenes/StartingTown.unity#L499652)

- Ketch's pallet in worker-hut-28; anchor 0.3 m lower than a worker pallet's (low mattress).
  [`STARTING_TOWN.md:613`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L613)

**Meeting and trespass wiring**

- Meeting now needs Ketch as well as the Dock Guard.
  [`StartingTown.unity:7391`](../../Assets/_Game/Scenes/StartingTown.unity#L7391)

- Ketch co-owns the gang basement with Brann.
  [`StartingTown.unity:112237`](../../Assets/_Game/Scenes/StartingTown.unity#L112237)

**Docs**

- Routine cast entry and night-torch list.
  [`CLAUDE.md:159`](../../Assets/_Game/Scripts/AI/NPC/CLAUDE.md#L159)

- P8 marked done in the quest spec.
  [`SmugglersTunnel.md:87`](../../docs/World/Quests/SmugglersTunnel.md#L87)

- Identity sheets' scene rows.
  [`GangDoorman/CLAUDE.md:69`](../../Assets/_Game/Data/NPCs/GangDoorman/CLAUDE.md#L69)
