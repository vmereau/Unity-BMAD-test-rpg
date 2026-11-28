---
title: 'Fact-driven seizure of containers and NPC gold (SmugglersTunnel P7)'
type: 'feature'
created: '2026-11-28'
status: 'done'
baseline_commit: 'ec265b98'
context:
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
  - '{project-root}/docs/World/Quests/SmugglersTunnel.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The SmugglersTunnel Company ending says Voss seizes Brann's goods and purse, but nothing in the world can empty a container or an NPC's gold when a fact turns true, and `FactRemovedObject` reads only one fact.

**Approach:** A new `FactSeizure` component (pure `FactSeizureRules`) that, once any of its facts is true, moves every unspared item out of its containers and every coin out of its NPC purses into a Company strongbox, then sets a stored "done" WorldFact so it never runs twice, and survives saves. `FactRemovedObject` gains optional any-of facts, and the gang house builder hides the basement stores with one.

## Boundaries & Constraints

**Always:** Pull on `Start`, on `OnWorldFactChanged` (key match → next `Update`, never inside the dispatch), and on a 1 s poll, as `FactRemovedObject` does. The done fact is the only memory: true → never seize again (a reload restores the saved, already-emptied inventories and gold through `SaveableObject`). Seized NPC gold becomes `Item_Gold` coins in the destination; items keep their stacks. Spared items stay where they are. Null / Missing slots warn and are skipped, never throw. Nobody is removed or harmed.

**Ask First:** Moving the strongbox off the tally room floor or changing its owner / lock; touching any container besides `BrannsStash` and `BasementCrate`.

**Never:** No new save fields (the done fact is saved with the facts). No change to `SaveableObject`, `GoldSystem` semantics beyond a "take all" method, or `FactRemovedObjectRules.Decide`. Don't add hand-placed components inside tool roots (`Area1_Blockout/...`).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Report | `Reported` or `ReportedAll` turns true, done false | `BrannsStash`: bread ×5, apples ×2, gold ×25 → strongbox; tally + both keys stay. `BasementCrate`: gold ×12 → strongbox, dock tally stays. Brann's 25 gold → 25 coins in strongbox, his balance 0. Done fact true | N/A |
| Already done | done true (reload, or a second report fact) | Nothing moves | N/A |
| Load after seizure | save made after; facts restored first | `Start` sees done → no-op; saved inventories restore | N/A |
| Player refilled stash | done true, player put items back | Stay in the stash | N/A |
| No facts true | new game | Nothing happens | N/A |
| Misconfigured | no facts / no done fact / no event | Error log, component disabled | `enabled = false` |
| No destination | `_destination` null | Items and gold destroyed, warning once | warn |
| Destination full / refuses | `AddItems` adds fewer | Rest destroyed, warning | warn |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/FactRemovedObject.cs` / `FactRemovedObjectRules.cs` -- model to copy; gets `_anyOfFacts`
- `Assets/_Game/Scripts/Inventory/InventorySystem.cs` -- `Items`, `RemoveItem(index)`, `AddItems`
- `Assets/_Game/Scripts/Economy/GoldSystem.cs` -- NPC purse (`Gold`, saved by `SaveableObject`)
- `Assets/_Game/Editor/World/GangHouseBuilder.cs` -- `BuildGoods` (basement props sit at local y −2.65, room props at 0)
- `Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs` -- scene readers / setters (loaded + closed scenes)
- `StartingTown.unity` -- `HiddenStashQuest/BrannsStash`, `HiddenStashQuest/Brann` (`_startingGold` 500), `SmugglersTunnel/BasementCrate`; tally room x 21..24.3, z 52.2..57.6, floor y 4.65

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/World/FactSeizureRules.cs` -- pure: `ShouldSeize(anyTrue, done)`, `PlanTakes(slots, spare)` (`AnyTrue` dropped in review: unused) → slot indices to take (highest first) -- testable core
- [x] `Assets/_Game/Scripts/World/FactSeizure.cs` -- `_facts` (any-of), `_doneFact` (WorldFact), `_containers`, `_spareItems`, `_purses` (GoldSystem[]), `_goldItem`, `_destination`, `_onFactChanged`, `_pollInterval`; seize, log, set done -- the component
- [x] `Assets/_Game/Scripts/Economy/GoldSystem.cs` -- `int TakeAll()`: zero the balance, raise `_onGoldChanged`, return amount -- purse removal
- [x] `Assets/_Game/Scripts/World/FactRemovedObject.cs` -- optional `_anyOfFacts` (Fact[]): fact true = `_fact` or any of them; key match covers all -- basement goods need two facts
- [x] `Assets/_Game/Editor/World/GangHouseBuilder.cs` -- props below the room floor go under `Goods/BasementStores`; `Goods` gets a `FactRemovedObject` (target `BasementStores`, fact `WorldFact_Smuggling_GoodsSeized` after review, fact event), missing assets → error like `RouteDoorLocks` -- survives rebuilds
- [x] `Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs` (+ `QuestIndexTypes.cs`, `QuestDetailView.cs`) -- index `_anyOfFacts` as readers, `FactSeizure._facts` readers (`[Seizes]`), `_doneFact` setter, in loaded and closed scenes -- keep the explorer complete
- [x] `Assets/_Game/Data/Facts/` -- `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` (nodeIds `Warden_Smuggling_Reported` / `_ReportedAll`), `WorldFact_Smuggling_GoodsSeized`; `KilledFact_CompanyStrongbox` went to `Data/Quests/SmugglersTunnel/` with the other container killed facts -- assets the quest will reuse
- [x] `StartingTown.unity` -- `SmugglersTunnel/CompanyStrongbox` (`Base_Container`, empty, `_nameTag` "Company strongbox", owner `NPC_WarehouseGuard`, locked: `Skill_Begginer_Lockpicking` + `Key_WarehouseCellar`, `PersistentID` → `KilledFact_CompanyStrongbox`) on the tally room floor; `SmugglersTunnel/Seizure` with `FactSeizure` wired as the matrix says; Brann `_startingGold` 25; `Goods` rebuilt by `GangHouseBuilder.BuildGoods` on the scene house (the Sites path; the full Sites command was not run, to leave the rest of `Area1_Blockout` alone), Validate Save IDs (all valid) -- scene wiring
- [x] `Assets/Tests/EditMode/FactSeizureRulesTests.cs` -- matrix rules: spare kept, all-taken, empty, null slots / spare entries, done blocks, any-of -- rule coverage
- [x] `FACT_OBJECTS.md`, `Data/Facts/CLAUDE.md`, `Prefabs/World/GangHouse/CLAUDE.md`, `STARTING_TOWN.md`, `SmugglersTunnel.md` (P7 done) -- docs

**Acceptance Criteria:**
- Given a fresh game, when the player picks a Voss report choice, then within a second the stash and crate hold only the spared items, Brann's gold is 0, the strongbox holds the seized goods and 62 coins, and the basement stores are hidden.
- Given that state saved and reloaded, then nothing is seized again and the strongbox keeps its contents.
- Given a Gang House prefab rebuild and Sites run, then `Goods/BasementStores` and its `FactRemovedObject` are rebuilt wired.

## Spec Change Log

- **Review 1 (patch, no loopback).** Edge case hunter: the report choice can close the dialogue and trigger the quest autosave (or F5) in the same frame, before the seizure's next `Update`; that save holds "report true, done false", and loading it seized the authored goods, then the restore put the saved goods back with the done fact set. Amended: a matching fact event calls `SaveSystem.BlockSaving` until the seizure ran, and `Evaluate` skips while `SaveSystem.IsLoading` (first poll after the load picks it up). The basement props now hide on the done fact, not the report facts (props and inventories can't disagree); `FactRemovedObject._anyOfFacts` stays as a general option. Also: deleted item assets are left in place with a warning, a destination listed among the containers is not emptied, the unused `AnyTrue` rule was dropped. KEEP: done fact as the only memory, highest-index-first takes, builder-owned wiring, Quest Explorer indexing.

## Design Notes

The done WorldFact replaces a custom save field: facts load before the region, and the seizure never runs while a load is in progress, so the saved (already emptied) inventories restored one frame later are never seized twice. Saving is blocked from the trigger fact's event to the seizure, so no save holds "report true, done false". Taking slots highest index first keeps the remaining indices valid while removing.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode `FactSeizureRulesTests`, `FactGuidsInArrayTests`, `FactRemovedObjectRulesTests`, `DoorLatchTests`, `QuestReferenceIndexTests`, `QuestValidatorTests`, `GangHousePrefabTests` -- 137/137 pass
- `read_console` errors after compile -- none

**Manual checks:**
- Play mode: set `DialogueFact_Warden_Smuggling_Reported` through `WorldStateManager.SetFact`, inspect the stash, crate, Brann's gold, strongbox and `Goods/BasementStores`; `CanSave` is false in the same frame and true after; save + load keeps everything and seizes nothing again (done for both report facts).

## Suggested Review Order

**Seizure flow and save safety**

- Entry point: one check gates everything — skip mid-load, done fact stops it, then seize.
  [`FactSeizure.cs:128`](../../Assets/_Game/Scripts/World/FactSeizure.cs#L128)

- Fact event blocks saving until the next Update applies the seizure.
  [`FactSeizure.cs:104`](../../Assets/_Game/Scripts/World/FactSeizure.cs#L104)

- Config validation: misconfiguration disables; missing destination / gold item only warns.
  [`FactSeizure.cs:55`](../../Assets/_Game/Scripts/World/FactSeizure.cs#L55)

**Moving goods**

- Containers then purses; purse gold becomes coins in the destination.
  [`FactSeizure.cs:159`](../../Assets/_Game/Scripts/World/FactSeizure.cs#L159)

- Missing item assets stay put; whole slots removed highest index first.
  [`FactSeizure.cs:191`](../../Assets/_Game/Scripts/World/FactSeizure.cs#L191)

- Pure take plan: spares kept, null slots skipped.
  [`FactSeizureRules.cs:19`](../../Assets/_Game/Scripts/World/FactSeizureRules.cs#L19)

- Only new GoldSystem API: empty the purse, return the amount.
  [`GoldSystem.cs:130`](../../Assets/_Game/Scripts/Economy/GoldSystem.cs#L130)

**Basement props**

- Builder owns the wiring so a rerun keeps it; hides on the done fact.
  [`GangHouseBuilder.cs:605`](../../Assets/_Game/Editor/World/GangHouseBuilder.cs#L605)

- Basement props picked by height below the room floor.
  [`GangHouseBuilder.cs:589`](../../Assets/_Game/Editor/World/GangHouseBuilder.cs#L589)

- Optional any-of facts on FactRemovedObject (general option, unused in the scene).
  [`FactRemovedObject.cs:116`](../../Assets/_Game/Scripts/World/FactRemovedObject.cs#L116)

**Quest Explorer**

- Loaded scenes: seizure readers and done-fact setter.
  [`QuestIndexCollector.cs:68`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L68)

- Closed scenes: seizure block parsed, its facts kept out of the KilledFact scan.
  [`QuestIndexCollector.cs:277`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L277)

- YAML array scanner for fact lists.
  [`QuestIndexCollector.cs:316`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L316)

**Tests**

- Matrix rules for the take plan and done gate.
  [`FactSeizureRulesTests.cs:29`](../../Assets/Tests/EditMode/FactSeizureRulesTests.cs#L29)

- Array scanner: entries, empty arrays, CRLF, whole field names.
  [`FactGuidsInArrayTests.cs:16`](../../Assets/Tests/EditMode/FactGuidsInArrayTests.cs#L16)
