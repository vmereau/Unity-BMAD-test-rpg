---
title: 'WarehouseInventory P4 + P4b: cargo crates and shipment fill'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: '1e83767c'
context:
  - '{project-root}/docs/World/Quests/WarehouseInventory.md'
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** WarehouseInventory needs four owned cargo crates on the warehouse hall floor that start empty, record
"checked" on open and "goods taken" on any take, and receive the shipment when the quest starts. None exist yet.

**Approach:** Scene work only in StartingTown: a hand-owned root `WarehouseInventory` with `Crate_1..4`
(`Base_Container` instances + kit crate model) and `Shipment/Load_1..4` (hidden `InventorySystem` sources, each with a
`FactSeizure` into its crate), plus the 9 WorldFacts and 4 container KilledFacts.

## Boundaries & Constraints

**Always:** Crates owned by `NPC_WarehouseManager`, `PersistentID` (own `KilledFact`) + `SaveableObject`, authored
empty. `ContainerOpenFact._fact` and `ContainerTakeFact._fact` / `_items` set on the scene instance. Loads: no collider,
no interactable, no renderer, scene `_saveId` assigned by `Tools/Save/Validate Save IDs`. Keep the cart lane (x 15.8–18.2),
the hatch (x 14.2–15.2, z 54.3–55.3), the tally door and the guard's waypoints clear.

**Ask First:** Moving anything under `Area1_Blockout/Warehouse` or touching the NavMesh bake.

**Never:** No new code. Nothing inside the Warehouse prefab instance or `Area1_Blockout`. Don't create the QuestSO,
the QuestFacts, dialogue or memories. QuestFact slots (`Ownership._legalWhile` / `_legalUntil`,
`ContainerOpenFact._requiredFact`, `FactSeizure._facts`) stay empty while those facts don't exist.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Before quest | Player opens a crate | Empty; once wired, `_requiredFact` ignores the open | Until wired: open sets Checked (doc checklist line) |
| Quest start (after wiring) | Started turns true | Next 1 s poll moves Load_N goods into Crate_N, sets Crate{N}Filled | Seizure runs once (done fact) |
| Take | Player takes any listed item | `WorldFact_WarehouseInventory_GoodsTaken` set | N/A |
| Play before wiring | `FactSeizure._facts` empty | Seizure logs its "missing facts" error and disables | Expected until `/quests:implement` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scenes/StartingTown.unity` -- new root `WarehouseInventory`
- `Assets/_Game/Prefabs/World/Containers/Base_Container.prefab` -- crate base (reference: `SmugglersTunnel/BasementCrate`)
- `Assets/Hivemind/.../Medieval_Docks/Art/Prefabs/SM_Crate_B_01.prefab` -- kit crate model (0.9 scale = 0.54 m cube, corner pivot)
- `Assets/_Game/Data/Quests/WarehouseInventory/` -- new fact assets (quest folder, like SmugglersTunnel)
- `docs/World/Quests/WarehouseInventory.md` -- mark P4 / P4b done, checklist line

## Tasks & Acceptance

**Execution:**
- [x] `Data/Quests/WarehouseInventory/` -- create `WorldFact_WarehouseInventory_Crate{1..4}Checked`, `_GoodsTaken`, `_Crate{1..4}Filled` and `KilledFact_WarehouseInventory_Crate{1..4}` (guid `StartingTown_Container_WarehouseInventory_Crate{N}`)
- [x] `StartingTown.unity` -- `WarehouseInventory/Crate_1..4` against the hall's south wall, west of the cart lane (z ≈ 49, x ≈ 10.6–14.2, floor y 4.65): Base_Container + `CrateModel` (model recentred on the root), `BoxCollider` matching it, layer Interactable, `Ownership`, `InteractionHighlight`, `SaveableObject`, `PersistentID`, `ContainerOpenFact`, `ContainerTakeFact` (4 items, `OnContainerItemTaken`)
- [x] `StartingTown.unity` -- `WarehouseInventory/Shipment/Load_1..4`: `InventorySystem` with the shipment, `SaveableObject`, `FactSeizure` (`_containers` = Load_N, `_destination` = Crate_N, `_doneFact`, `_onFactChanged`, `_goldItem` Item_Gold)
- [x] Run `Tools/Save/Validate Save IDs`, save the scene
- [x] `docs/World/Quests/WarehouseInventory.md` -- P4 / P4b done; checklist line for the QuestFact wiring

**Acceptance Criteria:**
- Given the saved scene, when `quest_report WarehouseInventory` / the facts are queried, then each Checked fact has an `[Open]` setter, GoodsTaken four `ContainerTake` setters, each Filled fact a seizure setter.
- Given Validate Save IDs, then no duplicates and both Loads have ids; console has no new errors.

## Verification

**Manual checks:**
- Scene hierarchy and serialized fields read back via `execute_code`; console clean after save; `quest_report WarehouseInventory` output reviewed (quest not authored yet, so it may report no quest — then query a fact asset).

## Suggested Review Order

**Scene root (StartingTown → WarehouseInventory)**

- Hand-owned root; crates, loads and their fact wiring are all under it
  [`StartingTown.unity:364163`](../../Assets/_Game/Scenes/StartingTown.unity#L364163)

**Quest doc**

- P4 / P4b marked built; QuestFact wiring left for `/quests:implement`
  [`WarehouseInventory.md:22`](../../docs/World/Quests/WarehouseInventory.md#L22)

- Checklist line naming every slot to wire
  [`WarehouseInventory.md:181`](../../docs/World/Quests/WarehouseInventory.md#L181)

**Peripherals**

- Placement facts and the keep-clear band for later dressing
  [`STARTING_TOWN.md:142`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L142)

- 9 WorldFacts + 4 container KilledFacts
  [`Data/Quests/WarehouseInventory/`](../../Assets/_Game/Data/Quests/WarehouseInventory/)
