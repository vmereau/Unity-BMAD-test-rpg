---
title: 'GangNightRun scene pass: Item_GangBundle, run and drop crates, basement legal window'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: 'fba90043e313297d0cdc7aa1d176c837e99219cf'
context:
  - '{project-root}/docs/World/Quests/GangNightRun.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Scripts/World/FACT_OBJECTS.md'
  - '{project-root}/Assets/_Game/ScriptableObjects/Items/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Quest `GangNightRun` needs its goods, the crate they start in, the crate they are stowed in and a
basement the player may enter once Brann sends them. The components exist (`ContainerPutFact`, `RestrictedArea` legal
window, `FactSeizure`), nothing is placed or wired.

**Approach:** Data and scene only (GangNightRun P3–P5): a new normal item, two hand-placed crates with their fact
components, two hidden inventories moved by `FactSeizure`, and `RA_GangBasement`'s legal window. Everything keys off
the run's own dialogue facts, so no quest asset is needed yet.

## Boundaries & Constraints

**Always:**
- `Item_GangBundle` (`Data/Items/Quest/`, **not** `isQuestItem`): "Oilcloth Bundle", "An oilcloth bundle, tied and
  heavy. You didn't open it.", `maxStacks` 5, `buyValue` / `sellValue` 0, **no world prefab** (so it can't be dropped),
  icon empty (later art pass); in `ItemCatalog`.
- Facts (`Data/Facts/`, through `QuestEditActions.GetOrCreate…`): `DialogueFact_StashOwner_Run_Accepted`,
  `DialogueFact_StashOwner_Run_Done` (set later by the quest's dialogue), `WorldFact_GangRun_CrateFilled`, `_GoodsTaken`,
  `_GoodsStowed`, `_Shipped`, `HourWindowFact_Night_21_02` (21 → 2).
- New hand-owned root `Quests/GangRun` in StartingTown:
  - `RunCrate`: `Base_Container`, chest `Visual` off, kit `SM_Crate_B_01` model, root box collider, in the gang basement
    room's south-west corner by the stairs (about x 42.5..43.2, z 50.9..51.8, floor y −0.5), clear of `BasementCrate`, the
    steps, the meeting spot and the walk path. Owned by Brann, `Ownership._legalWhile` = `Run_Accepted`, `_legalUntil` =
    `Run_Done` + `Warden_Smuggling_Reported` / `_ReportedAll` + `StashOwner_Smuggling_Refused`. Authored **empty**.
    `ContainerTakeFact` (`Item_GangBundle`) → `GoodsTaken`. "Brann's crate".
  - `DropCrate`: same build, in the north half of the warehouse cellar's side room (about x 22.4..23.1, z 55.6..56.3,
    floor y 0.1), clear of `CellarEndTrigger` (z ≤ 54.5), the tunnel door and the passage (x ≤ 21.4). Owned by Brann, legal
    while `Run_Accepted` until `GoodsStowed` / `Run_Done` / `Reported` / `ReportedAll` / `Refused` (stowing is legal,
    taking the goods back once they count is theft; renegotiated in review), put allowed. `ContainerPutFact`: `OnContainerItemPut`,
    `Item_GangBundle` ×3, `_requiredFact` = `HourWindowFact_Night_21_02` → `GoodsStowed`. "A crate marked for the barge".
  - Both: `PersistentID` with their own generated `KilledFact`, `SaveableObject`, `InteractionHighlight` targeting
    their crate model only (never copied from another object), unlocked.
  - `Load_Run` (hidden: `InventorySystem` with 3 × `Item_GangBundle`, `SaveableObject` with a scene `_saveId`, no
    collider) and `FactSeizure` on `Run_Accepted`: `Load_Run` → `RunCrate`, done fact `CrateFilled`.
  - `BargeHold` (hidden, empty, saved) and `FactSeizure` on `Run_Done`: `DropCrate` → `BargeHold`, done fact `Shipped`.
  - `SmugglersTunnel/Seizure` (the Company raid on `Reported` / `ReportedAll`) also empties `RunCrate` and `DropCrate`
    into `CompanyStrongbox` (added in review).
- `RestrictedAreas/RA_GangBasement`: `_legalWhile` = `Run_Accepted`, `_legalUntil` = `Reported` / `ReportedAll` /
  `Refused` (permanent access after the run).
- Scene saved, `Tools/Save/Validate Save IDs` clean, NavMesh untouched (crates left out of the bake if they block a path,
  as the other quest crates), captures of both crates checked by eye.
- Docs: `STARTING_TOWN.md` (new `GangRun` section, `RA_GangBasement` window), `GangNightRun.md` P3–P5 done and the facts
  used for the crate window (dialogue facts instead of the QuestFacts the spec planned).

**Ask First:** moving any existing basement / side-room object; changing `RA_WarehouseCellar` or owners of either area.

**Never:** quest asset, dialogue, memories or rewards (`/quests:implement GangNightRun`); code changes; a quest-item
bundle; image generation.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Before the run | Player opens `RunCrate` | Empty; opening is theft | Existing theft flow |
| Run accepted | `Run_Accepted` true | `Load_Run`'s 3 bundles move into `RunCrate` (next poll); basement and crate legal | N/A |
| Load up | Player takes a bundle | `GoodsTaken` set, no theft | N/A |
| Stow at 23:00 | 3 bundles put in `DropCrate` | `GoodsStowed` set | N/A |
| Stow at 10:00 | 3 put by day | Not set until a put at night (take one out and put it back, legally) | Documented quest behaviour |
| Take back | Player opens `DropCrate` after `GoodsStowed` | Theft from Brann | Existing theft flow |
| Warden told mid-run | `Reported` true, bundles in a crate | Raid moves them to `CompanyStrongbox` | N/A |
| Report | `Run_Done` true | `DropCrate` emptied into `BargeHold`, `Shipped` set | N/A |
| Company side | `Reported` / `Refused` true | Basement restricted again, `RunCrate` owned again | N/A |

</frozen-after-approval>

## Spec Change Log

- **Review loop 1 (2026-11-30).** Trigger: edge case hunter, confirmed in `InteractionSystem` (theft raised at the E
  press for any owned container whose `IsIllegal` is true): with no legal window, opening `DropCrate` to stow was itself
  a theft from Brann, and a day-time stow could only be redone by stealing. Amended (frozen, renegotiated with the human):
  `DropCrate` legal while `Run_Accepted` until `GoodsStowed` / `Run_Done` / Company facts; the Company raid also takes
  both crates (second finding: contraband left in place after a report). Known-bad state avoided: the requested stow
  raising a theft. KEEP: crate placement, all other wiring; the fix is additive, so no code was reverted.

## Code Map

- `StartingTown` → `Quests/WarehouseInventory` (`Crate_N`, `Shipment/Load_N`, their `FactSeizure`s) -- the pattern to copy
- `StartingTown` → `SmugglersTunnel/BasementCrate` -- kit crate model on a `Base_Container`, chest off
- `Assets/_Game/Scripts/World/FactSeizure.cs` -- `_facts`, `_containers`, `_destination`, `_doneFact` (+ spare lists)
- `StartingTown` → `RestrictedAreas/RA_GangBasement` -- owners Brann + Ketch, now with a legal window
- `Assets/_Game/Data/Items/Quest/Item_DockTally.asset` -- item asset layout

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Data/Items/Quest/Item_GangBundle.asset` -- item + catalog sync
- [x] `Assets/_Game/Data/Facts/` -- the seven facts
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- `Quests/GangRun` (two crates, two hidden inventories, two seizures), `RA_GangBasement` window, KilledFacts, save ids; save
- [x] `Assets/_Game/Scenes/STARTING_TOWN.md`, `docs/World/Quests/GangNightRun.md`, `ScriptableObjects/Items/CLAUDE.md` -- docs

**Acceptance Criteria:**
- Given StartingTown loaded, when `quest_report WorldFact_GangRun_GoodsStowed` runs, then it lists the `[ContainerPut]` setter on `DropCrate`; `DialogueFact_StashOwner_Run_Accepted` lists the seizure, the `RunCrate` legal window and the `RA_GangBasement` legal window as readers.
- Given the scene, then `Tools/Save/Validate Save IDs` reports no missing or duplicate ids and the console has no errors.
- Given Play with `Run_Accepted` toggled in the Quest Explorer, then `RunCrate` holds 3 bundles and Ketch / Brann don't treat the player in the basement as a trespasser.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass
- `quest_report audit` -- expected: no new issues

**Manual checks (if no CLI):**
- Captures of `RunCrate` and `DropCrate` in place (on the floor, clear of steps, door and triggers).

## Suggested Review Order

**The stow (drop crate)**

- Entry point: 3 bundles, counted only 21–02, set `GoodsStowed`.
  [`StartingTown.unity:107089`](../../Assets/_Game/Scenes/StartingTown.unity#L107089)

- Legal from accept until stowed: stowing is no theft, taking back is (review amendment).
  [`StartingTown.unity:107154`](../../Assets/_Game/Scenes/StartingTown.unity#L107154)

**Loading up (run crate and basement)**

- Authored empty, legal for the run, take sets `GoodsTaken`.
  [`StartingTown.unity:385316`](../../Assets/_Game/Scenes/StartingTown.unity#L385316)

- Hidden holder whose seizure fills `RunCrate` on `Run_Accepted`.
  [`StartingTown.unity:269055`](../../Assets/_Game/Scenes/StartingTown.unity#L269055)

- Basement legal from accept until the player sides with the Company.
  [`StartingTown.unity:107237`](../../Assets/_Game/Scenes/StartingTown.unity#L107237)

**Endings**

- Report ships the drop crate into the hidden barge hold.
  [`StartingTown.unity:417284`](../../Assets/_Game/Scenes/StartingTown.unity#L417284)

- Company raid now also takes both run crates.
  [`StartingTown.unity:13573`](../../Assets/_Game/Scenes/StartingTown.unity#L13573)

**Data and docs**

- Normal item, values 0, no world prefab.
  [`Item_GangBundle.asset:16`](../../Assets/_Game/Data/Items/Quest/Item_GangBundle.asset#L16)

- Layout facts, the 205° room frame, placement reasons.
  [`STARTING_TOWN.md:687`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L687)

- Quest spec P3–P5 marked done, dialogue-fact windows.
  [`GangNightRun.md:28`](../../docs/World/Quests/GangNightRun.md#L28)

- Deferred for the quest pass.
  [`deferred-work.md:1812`](deferred-work.md#L1812)
