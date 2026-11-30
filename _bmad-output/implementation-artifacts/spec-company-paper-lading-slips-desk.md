---
title: 'CompanyPaper prerequisites: Item_LadingSlips and Osgar''s desk container in the tally room'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: '64cf06c8'
context:
  - '{project-root}/docs/World/Quests/CompanyPaper.md'
  - '{project-root}/Assets/_Game/ScriptableObjects/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Quest `CompanyPaper` (Brann asks the player to steal blank bills of lading from Osgar Pruitt) needs the
item to steal and a place to steal it from; neither exists, so the quest can start but never complete.

**Approach:** Add a quest item `Item_LadingSlips` (data only, like `Item_DockTally`) and a hand-placed
`Base_Container` on the tally room desk in `StartingTown`, owned by Osgar, holding one stack of slips, dressed with a
paper stack and an ink pot so it reads as his desk.

## Boundaries & Constraints

**Always:**
- `Item_LadingSlips` in `Assets/_Game/Data/Items/Quest/`: name "Blank Bills of Lading", description "Blank bills of
  lading, the Company's mark at the head.", `isQuestItem` on, `maxStacks` 1, `buyValue` / `sellValue` 0, no world
  prefab, icon left empty (generated later, user's art pass). `itemId` auto-filled; `ItemCatalog` synced.
- `Quests/CompanyTrust/OsgarsDesk`: `Base_Container` instance, chest `Visual` off, `BoxModel`-style child dressing
  (`Multistory Dungeons 2` `Paper_01` + `Inkpot_01`, URP Lit, no colliders of their own) on the desk top (collider
  `Desk`, top y 5.40, about x 23.5..24.1, z 54.5..55.7), box collider fitted round the paper. Unlocked, not take-only,
  `Ownership._owner` = `NPC_WarehouseManager`, `ContainerInteractable._nameTag` "Osgar's desk", `PersistentID` with its
  own `KilledFact_OsgarsDesk` (generated through `Game/World/Generate Missing KilledFacts`), `SaveableObject`,
  `InventorySystem._startingItems` = `Item_LadingSlips` ×1. Same component set as `HobbsBox`.
- Reachable for the player from the room floor: interaction range from the open strip between `TallyDoor` and the
  desk, not through the desk or the strongbox. Clear of `CompanyStrongbox` (23.35, 57.0), `WarehouseManagerBed`
  (z 53.0..54.1) and `Spot_WarehouseManager_Desk` (22.5, 55.1), which must stay free for Osgar.
- Scene saved; no NavMesh rebake needed (props on the desk only). Check it in Play: open the desk, take the slips.

**Ask First:** moving any existing tally-room object or the desk spot; anything that changes `RA_Warehouse`.

**Never:** quest data (facts, dialogue, memories, rewards: `/quests:implement CompanyPaper` does those); a
`ContainerTakeFact` (the quest reads no take fact); a lock; editing kit or `TallyFurniture` assets; image generation.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Take unseen | Osgar on the ramp (10–11 / 16–17), player opens the desk, takes the slips | Slips in the inventory as a Quest Item, marked stolen | N/A |
| Take seen | Osgar at his desk or the guard watching | Ordinary theft reaction (scold, theft return) | Existing theft flow |
| Night | Player in the tally room 21–06 | Trespass in `RA_Warehouse` as today | Existing trespass flow |
| Save / load | Slips taken, game saved and reloaded | Desk stays empty, slips still held | `SaveableObject` + `PersistentID` |
| Put back | Player tries to put the slips into the desk | Refused (quest items can't be put in containers) | `ItemSO.CanPlayerPart` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/Items/Quest/Item_DockTally.asset` -- reference quest item (no world prefab, quest flag)
- `Assets/_Game/Data/Items/ItemCatalog.asset` -- save catalog, auto-synced on import (`Tools/Save/Sync Item Catalog`)
- `Assets/_Game/Prefabs/World/Containers/Base_Container.prefab` -- container prefab (`Visual` child = chest)
- `StartingTown` → `Area1_Blockout/TentCamp/PlayersZone/HobbsBox` -- reference: chest off, kit model child, owned, unlocked
- `StartingTown` → `Quests/CompanyTrust` -- hand-owned root (Osgar's bed); the desk goes here
- `Assets/_Game/Scenes/STARTING_TOWN.md` → Company trust -- scene doc to update

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Data/Items/Quest/Item_LadingSlips.asset` -- create the `ItemSO` as above, check `itemId` filled and `ItemCatalog` lists it -- the stolen item
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- add `Quests/CompanyTrust/OsgarsDesk` with dressing, components and the slips; generate `KilledFact_OsgarsDesk`; save -- the container
- [x] `Assets/_Game/Scenes/STARTING_TOWN.md` -- Company trust: add the desk (position, owner, contents, dressing, keep-clear rules) -- scene doc
- [x] `Assets/_Game/ScriptableObjects/Items/CLAUDE.md` -- note `Item_LadingSlips` with the other quest items if they are listed -- discoverability

**Acceptance Criteria:**
- Given Play mode in StartingTown, when the player stands in the tally room and looks at the desk, then the prompt shows "Osgar's desk" and opening it lists one "Blank Bills of Lading".
- Given the slips taken, when the inventory is opened, then the item shows under Quest Item with no sell, drop or put action.
- Given the scene reopened, then `OsgarsDesk` has a non-empty `PersistentID` fact and the console has no errors.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: no new failures

**Manual checks (if no CLI):**
- Scene view capture of the desk: paper and ink pot sit on the desk top, not floating or buried; Osgar's spot clear.
- Play: open the desk unseen, take the slips; reload a save and see the desk empty.

## Suggested Review Order

**The container**

- Entry point: the desk's prefab-instance overrides (name, owner, starting slips).
  [`StartingTown.unity:157213`](../../Assets/_Game/Scenes/StartingTown.unity#L157213)

- Starting stock: one `Item_LadingSlips`, referenced by GUID.
  [`StartingTown.unity:157230`](../../Assets/_Game/Scenes/StartingTown.unity#L157230)

- Highlight targets the paper renderer only (review fix: the copy pointed at Hobb's box).
  [`StartingTown.unity:157350`](../../Assets/_Game/Scenes/StartingTown.unity#L157350)

**The item**

- Quest item, no world prefab, empty icon, as `Item_DockTally`.
  [`Item_LadingSlips.asset:16`](../../Assets/_Game/Data/Items/Quest/Item_LadingSlips.asset#L16)

- Save catalog entry so loads resolve the item.
  [`ItemCatalog.asset:48`](../../Assets/_Game/Data/Items/ItemCatalog.asset#L48)

**Docs**

- Scene contract: position, components, keep-clear ledger, and the highlight-copy gotcha.
  [`STARTING_TOWN.md:669`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L669)

- Quest doc: caught-with-the-slips outcome accepted.
  [`CompanyPaper.md:79`](../../docs/World/Quests/CompanyPaper.md#L79)

- Quest-item list and the "stowed goods must be normal items" rule.
  [`CLAUDE.md:241`](../../Assets/_Game/ScriptableObjects/Items/CLAUDE.md#L241)
