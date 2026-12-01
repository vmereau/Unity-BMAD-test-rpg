---
title: 'Pickpocket consequences 2b: computed NpcLacksItemFact replaces the pocket takenFact'
type: 'refactor'
created: '2026-12-01'
status: 'done'
baseline_commit: 'b7fc6375'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-pickpocket-consequence-notes.md'
  - '{project-root}/Assets/_Game/Editor/QuestExplorer/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/Facts/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Part 2's `takenFact` is set on a pickpocket and never unset. A give-back that returns Ketch's key leaves the note "He won't be able to use the tunnel anymore" in the journal, and a key looted from a knocked-out or dead Ketch writes no note. Keys exist in copies (Brann gives the player a `Key_GangTunnel`), so "player holds the item" can't stand in.

**Approach:** Replace `takenFact` with a computed **`NpcLacksItemFact`** (NPC + item): true while that NPC's live inventory holds none of the item, however it left and whether or not it came back. Quest notes read it. V26 now requires a quest note reading an `NpcLacksItemFact` for that NPC + item.

## Boundaries & Constraints

**Always:**
- `NpcLacksItemFact` (`Game/Facts/Npc Lacks Item Fact`): `_npc` (`NPCEntity`), `_item` (`ItemSO`). It is true only when an active `PersistentID` whose `Entity` is `_npc` has an `InventorySystem` with `CountOf(_item) == 0`. If the NPC is not loaded (scene unloaded, killed and hidden) it is **false**. It is computed: nothing is stored or saved (NPC inventories already are).
- It is **pull-only**, like `HourWindowFact`: it raises no change event. Allowed readers are quest notes and memory / choice conditions. The quest log already rebuilds when it opens.
- Lookup: `PersistentID` registers itself by `Entity` on enable and unregisters on disable (static, reset on `SubsystemRegistration`). If several instances share an entity, the first one wins and a warning is logged once.
- Remove `PocketableItem.takenFact`, `PickpocketPockets.TakenFactOf`, `PlayerPickpocket.MarkTaken`, and the closed-scene `takenFact` scan. No `NpcLacksItemFact` asset exists yet, so nothing needs migrating.
- **V26 (Warning):** a needed pocket entry (same "needed" derivation as part 2) is flagged unless a quest note reads an `NpcLacksItemFact` with the same NPC + item. A pocket on a GameObject without an `NPCEntity` is reported as "no NPCEntity, can't be matched".
- **V19** (existing computed-source Error) also covers an `NpcLacksItemFact` with no NPC or no item.
- **V27 (Warning, new):** an `NpcLacksItemFact` in a quest start / step / completed / failed part, or in a reward, never fires (no event). Use it in a note or a memory condition.
- Quest Explorer: the fact lists each matching pocket entry as its `[Pickpocket]` setter; it gets a type name.

**Ask First:** making the fact event-driven, i.e. an inventory change event (this is the deferred `NpcDoorUser` item).

**Never:** a stored "taken" flag; a "player holds the item" fact; consequence text on the pocket entry; authoring real pockets or notes (part 3).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Pickpocketed | Ketch had `Key_GangTunnel`, now 0 | fact true; note shown when the log opens | — |
| Give-back | key returned to Ketch | fact false; note hidden | — |
| Knockout loot | key looted from a downed Ketch | fact true | — |
| Player got another copy | Brann's reward; Ketch still holds his | fact false | — |
| NPC not loaded / killed and hidden | no registered `PersistentID` | false | — |
| V26 handled | note reads `NpcLacksItemFact`(Ketch, key) | no issue | — |
| V26 wrong fact | note reads a fact for another NPC or item | V26 Warning | — |
| Fact in a completed part | `completedParts` reads it | V27 Warning | — |
| Fact with no NPC | `_npc` null | V19 Error | — |

</frozen-after-approval>

## Code Map

- `ScriptableObjects/Facts/` -- computed fact pattern (`HourWindowFact`, `MealEatenFact` + `Problem`)
- `Scripts/Core/State/WorldStateManager.cs` -- `GetFact` switch (~108), `SetFact` refusal of computed facts (~131)
- `Scripts/World/PersistentID.cs` -- `Entity`; where the registry goes
- `Scripts/World/PickpocketPockets.cs`, `Scripts/Player/PlayerPickpocket.cs` -- takenFact / `MarkTaken` to remove
- `Editor/QuestExplorer/` -- `QuestIndexTypes` (`PocketBinding`), `QuestIndexCollector` (pockets, closed-scene scan), `QuestReferenceIndex.MapPockets`, `QuestValidator` (V19 `ComputedSourceProblem`, V26, new V27), `QuestReport`, `QuestDetailView` (`ExplorerStyles.FactTypeName`)
- Tests: `QuestValidatorTests.cs` (V26 block), new `NpcLacksItemFactTests.cs`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Facts/NpcLacksItemFact.cs` + pure `NpcLacksItemFactRules.IsTrue(bool found, int count)` + `Problem(npc, item)` -- the fact
- [x] `Scripts/World/PersistentID.cs` -- static registry `TryGetActive(Entity, out PersistentID)`; `Game/Facts` lookup via `NpcLacksItemFact.IsTrueNow()` -- live NPC inventory
- [x] `Scripts/Core/State/WorldStateManager.cs` -- `GetFact` case; `SetFact` refuses it -- computed
- [x] `PickpocketPockets.cs`, `PlayerPickpocket.cs` -- remove `takenFact`, `TakenFactOf`, `MarkTaken` -- superseded
- [x] `Editor/QuestExplorer/*` -- `PocketBinding.Npc` (`NPCEntity`) instead of `TakenFact`; remove the closed-scene takenFact scan; `MapPockets` adds `[Pickpocket]` setters to matching `NpcLacksItemFact`s; V26 match on NPC + item through a note; V19 problem; V27; report and type name -- validator
- [x] Tests -- `NpcLacksItemFactTests` (rules, Problem); V26 / V27 / V19 cases in `QuestValidatorTests`; remove the takenFact ones -- coverage
- [x] Docs + skills -- `Data/Facts/CLAUDE.md` (row + naming `NpcLacksItemFact_{Npc}_{Item}`), `Editor/QuestExplorer/CLAUDE.md`, `Data/Quests/CLAUDE.md`, `World/INTERACTION.md`, `.claude/commands/quests/{design,audit,implement}.md`, `QUEST_SPEC_TEMPLATE.md` -- the new fact replaces takenFact everywhere

**Acceptance Criteria:**
- Given a note reading `NpcLacksItemFact`(Ketch, `Key_GangTunnel`) in a started quest, when Ketch loses the key by any route, then the note shows the next time the log opens, and when the key is returned it no longer shows.
- Given `quest_report audit`, when a needed pocket entry has no matching note, then V26 names the NPC, item and door / feed; and when a matching fact exists, `quest_report <fact>` lists the pocket as `[Pickpocket]` setter.
- Given all EditMode tests, then they pass.

## Spec Change Log

- **2026-12-01, review (3 reviewers), patches:** the registry keeps every enabled instance in enable order
  (`FirstActiveRegistry`, tested), so when the first is disabled the next takes over (a reload enables the new Ketch
  before the old one goes), and the shared-entity warning is logged once per entity; `Problem` (V19) rejects an
  equipable item (an NPC's equipped item leaves its inventory); V27 covers the event-driven scene readers
  (`FactRemovedObject`, `FactSeizure`, `FactStock`) instead of rewards (a `PlayerRewardSO` can't key on this fact);
  suggested name strips only the `NPC_` prefix; tests for a wrong-item note, the scene-reader V27, the registry;
  `World/CLAUDE.md` Persistence mentions the registry. Rejected: V3 false orphans (V3 skips computed facts), migration
  (no takenFact data existed), `InventorySystem` on another GameObject (same root in `Entity_base`). Raised with
  Valentin (frozen rule "not loaded → false"): a killed NPC looted bare is hidden after a reload, so its note
  disappears; a note also hides while the NPC's region isn't loaded.

## Design Notes

The fact reads the NPC's side, not the player's, because items come in copies: the player can legitimately hold another `Key_GangTunnel` while Ketch keeps his own. Pull-only is enough for notes, because `QuestInfoPanelUI` rebuilds when the log opens or a fact changes, and an NPC's inventory can't change while the log is open.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all green
- `read_console` -- expected: no compile errors

**Manual checks:**
- In StartingTown via `execute_code`: create an in-memory `NpcLacksItemFact`(Ketch, `Key_GangTunnel`) → false; remove the key from Ketch's inventory → true; put it back → false. Restore the inventory; leave no asset or scene change.

## Suggested Review Order

**The fact**

- Entry point: reads the NPC's live inventory; false when the NPC isn't loaded.
  [`NpcLacksItemFact.cs:36`](../../Assets/_Game/ScriptableObjects/Facts/NpcLacksItemFact.cs#L36)

- NPC lookup by entity, NPCs only; the next instance takes over.
  [`PersistentID.cs:41`](../../Assets/_Game/Scripts/World/PersistentID.cs#L41)

- Pure enable-order registry behind it.
  [`FirstActiveRegistry.cs:11`](../../Assets/_Game/Scripts/Core/FirstActiveRegistry.cs#L11)

- Computed in GetFact, refused by SetFact.
  [`WorldStateManager.cs:115`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L115)

**Validator**

- V26 matches a quest note's NpcLacksItemFact on NPC + item; V27 scene readers.
  [`QuestValidator.cs:220`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L220)

- V27 in quest progress parts.
  [`QuestValidator.cs:264`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L264)

- Facts for an NPC + item; pockets become their [Pickpocket] setters.
  [`QuestReferenceIndex.cs:115`](../../Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs#L115)

- Pocket binding now carries the NPCEntity.
  [`QuestIndexCollector.cs:133`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L133)

**Tests**

- Rule, Problem, registry.
  [`NpcLacksItemFactTests.cs:14`](../../Assets/Tests/EditMode/NpcLacksItemFactTests.cs#L14)

- V26 / V27 / V19 cases.
  [`QuestValidatorTests.cs:851`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L851)

