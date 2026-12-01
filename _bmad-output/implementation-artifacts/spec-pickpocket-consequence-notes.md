---
title: 'Pickpocket consequences: quest-log notes for stolen key / quest items, validator V26, quest skills'
type: 'feature'
created: '2026-12-01'
status: 'done'
baseline_commit: 'e6655335'
context:
  - '{project-root}/_bmad-output/forge/pickpocket-npcs/forged-idea.md'
  - '{project-root}/Assets/_Game/Editor/QuestExplorer/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/Quests/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Part 1 lets the player pickpocket items an NPC needs, such as Ketch's `Key_GangTunnel`. `NpcDoorUser` already re-gates the NPC without the key, but nothing tells the player what the theft broke, and nothing makes quest design account for it.

**Approach:** Part 2 of 3. A `PickpocketPockets` entry gets an optional `takenFact` (`WorldFact`), which the take sets. `QuestSO` gets a `notes` list (fact + entry). The quest log shows a **Notes** section listing each note whose fact is true, only while the quest is started (e.g. GangNightRun note "I took Ketch's tunnel key. He won't be able to use the tunnel anymore."). Quest Explorer rule **V26** flags pocketable items the NPC needs (keys to NPC-crossable doors, items feeding a quest-part fact) that have no `takenFact` read by a quest note. `/quests:design` and `/quests:audit` ask for that note.

## Boundaries & Constraints

**Always:**
- No toast and no other HUD feedback for a consequence. The note lives only in the quest log of the quest that reads the fact.
- Notes never count toward steps, completion, failure, progress toasts or quest events. They are shown in started, completed and failed quests alike, after the steps and before the outcome section. A fact set before the quest started shows its note once the quest starts (the fact is saved).
- `takenFact` is set to true when at least one unit of that entry's item leaves the mark in a take. It stays true (no unset on give-back).
- **"Needs" derivation (V26):**
  - *Door key:* the item is the `KeyItem` of a `Lockable` on a door with a `DoorNavLink`, in a loaded scene or a prefab.
  - *Quest item:* the item is a `ChoiceOption.requiredItem` whose `dialogueFact` / `extraFacts` is read by a quest part (not a note), or a `ContainerPutFact` good whose `_fact` is read by a quest part.
- **V26 (Warning):** a flagged pocket entry with no `takenFact`, or one whose `takenFact` is read by no quest note. It is reported by `QuestValidator.ValidatePockets(index)`, which `quest_report audit` prints in its own section. Pockets come from loaded scenes and prefabs only; closed scenes are not scanned (documented limit).
- The pocket's `takenFact` is indexed as a setter (new `FactLinkSource.Pickpocket`, tag `[Pickpocket]`). Notes are indexed as readers through a new `QuestPartSlot.Note` ("Note #n"), so the existing V2 / V3 / V8 checks cover notes.
- Quest Explorer shows and edits notes like the completed / failed part lists.

**Ask First:** a change to how notes are displayed beyond one section built from the existing `QuestStepUI.BindSection`.

**Never:** a toast or HUD popup for consequences; consequence text on the pocket entry; marking real NPC pockets or authoring content notes (part 3); Aldric's teaching; event-driven `NpcDoorUser` key checks (deferred); changes to the theft / give-back flow.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Stolen, quest started | take key, entry has `takenFact`, quest note reads it | fact true; note shown under Notes | — |
| Stolen before the quest | fact true, quest not started | quest not in log; note appears once started | — |
| Entry without `takenFact` | take key | nothing beyond part 1 behaviour | — |
| V26: door key, no fact | entry `Key_GangTunnel`, tunnel door has `DoorNavLink` | V26 Warning "… no takenFact" | — |
| V26: fact, no note | `takenFact` read only by a memory | V26 Warning "… read by no quest note" | — |
| V26: ordinary item | entry item feeds nothing | no issue | — |
| Note with empty entry / no fact | note row | V8 Warning / V2 Error | — |

</frozen-after-approval>

## Code Map

- `Scripts/World/PickpocketPockets.cs` -- `PocketableItem` struct (add `takenFact`), static layer helpers
- `Scripts/Player/PlayerPickpocket.cs` -- `TakeStack` (~267): where a stack leaves the mark
- `ScriptableObjects/Quest/QuestSO.cs` -- `QuestPart`, part lists; add `notes`
- `Scripts/UI/Quest/QuestInfoPanelUI.cs` -- `BuildContent`: Accepted / steps / outcome sections
- `Editor/QuestExplorer/QuestIndexTypes.cs` -- `FactLinkSource`, `QuestPartSlot`, `QuestPartLocation`, `IndexSources`
- `Editor/QuestExplorer/QuestIndexCollector.cs` -- loaded-scene component scan (~52), prefab scan
- `Editor/QuestExplorer/QuestReferenceIndex.cs` -- `EnumerateParts` (200), `Build`
- `Editor/QuestExplorer/QuestValidator.cs` -- rules; slot ordering (~262); `ValidateAllMemories` as the global-rule model
- `Editor/QuestExplorer/QuestReport.cs` -- `Audit` (61), part printing
- `Editor/QuestExplorer/QuestDetailView.cs` (148, `PartListSection`, `SourceTag` 766), `QuestEditActions.cs` (`PartsProp` 531)
- `Scripts/World/ContainerPutFact.cs` (`_items`, `_fact`), `Scripts/World/Lockable.cs`, `Scripts/World/DoorNavLink.cs`, `ScriptableObjects/Dialogue/ChoiceDialogueNode.cs`
- `.claude/commands/quests/design.md`, `audit.md`, `implement.md`; `docs/World/Quests/QUEST_SPEC_TEMPLATE.md`
- Tests: `Assets/Tests/EditMode/QuestValidatorTests.cs`, `QuestReferenceIndexTests.cs`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Quest/QuestSO.cs` -- add `public List<QuestPart> notes` (tooltip: shown in the log while started, never affects state) -- note storage
- [x] `Scripts/World/PickpocketPockets.cs` + `Scripts/Player/PlayerPickpocket.cs` -- `PocketableItem.takenFact` (`WorldFact`) + `TakenFactOf(item)`; `TakeStack` sets it after units move -- runtime consequence
- [x] `Scripts/UI/Quest/QuestInfoPanelUI.cs` -- `_notesSectionLabel` "Notes"; section of the active notes when `IsStarted`, between steps and outcome -- player-facing note
- [x] `Editor/QuestExplorer/QuestIndexTypes.cs`, `QuestReferenceIndex.cs` -- `QuestPartSlot.Note` + `QuestPartLocation.Note(i)` ("Note #n"); `EnumerateParts` yields notes; `FactLinkSource.Pickpocket`; `IndexSources.Pockets` (NPC label, owner, item, takenFact), `NpcDoorKeys` (item, door label), `ItemPuts` (item, fact, label) -- index data
- [x] `Editor/QuestExplorer/QuestIndexCollector.cs` -- loaded scenes: `PickpocketPockets` (+ `takenFact` setters), `DoorNavLink` + `Lockable.KeyItem`, `ContainerPutFact._items`; prefabs under `Prefabs/`: pockets + door keys -- collection
- [x] `Editor/QuestExplorer/QuestValidator.cs` -- slot ordering for Note; `ValidatePockets(index)` (V26); outcome rules (V20–V24) skip notes -- the rule
- [x] `Editor/QuestExplorer/QuestReport.cs` -- `Audit` prints a "Pickpocket consequences" section (entries + V26 issues); notes in quest output -- Claude-facing report
- [x] `Editor/QuestExplorer/QuestDetailView.cs`, `QuestEditActions.cs` -- Notes part list (add / remove / edit), `[Pickpocket]` tag -- editing
- [x] `Assets/Tests/EditMode/QuestValidatorTests.cs` (+ `QuestReferenceIndexTests.cs`) -- V26 matrix rows; note indexed as a reader; pocket as a setter -- coverage
- [x] `.claude/commands/quests/design.md`, `audit.md`, `implement.md`, `QUEST_SPEC_TEMPLATE.md` -- design: ask which NPCs carry pocketable keys / quest items and author `takenFact` + note; audit: explain V26 and the fix; implement: create notes + pocket facts; template: `notes:` block -- workflow
- [x] Docs -- `Editor/QuestExplorer/CLAUDE.md` (V26, Note slot, Pickpocket source), `Data/Quests/CLAUDE.md` (notes), `World/INTERACTION.md` (takenFact), `UI/Quest/CLAUDE.md`; `deferred-work.md`: event-driven `NpcDoorUser` key check

**Acceptance Criteria:**
- Given GangNightRun with a note on `WorldFact_X` and Ketch's pocket entry `Key_GangTunnel` → `WorldFact_X`, when the player pickpockets the key with the quest started, then the quest log shows the note under Notes and no toast besides part 1's take toast.
- Given `quest_report audit`, when a pocketable door key has no handled outcome, then V26 lists the NPC, item and door, and `quest_report` on the fact lists the pocket as `[Pickpocket]` setter.
- Given existing quests (no notes), when validated, then no new issue appears and EditMode tests stay green.

## Spec Change Log

- **2026-12-01, review (3 reviewers), patches:** prefab / scene de-dupe of pocket entries by the component's original
  prefab source (`PocketBinding.SourceKey`) instead of the NPC label (a prefab without its entity, a scene instance that
  removed the entry, base prefab + variant), and one entry per item per component; closed scenes now contribute the
  `takenFact` setters (text scan), so a note isn't a false V3 orphan while its NPC's scene is closed; notes skipped by
  V12 / V21 / V22 (they gate nothing); V26 text "leaves nothing in the journal" (stealing a quest item can help the
  quest); explicit slot switch in the Notes list; ordered sort; `pocket:` template line explained in `implement.md`;
  tests for V2 on a note, the note reader slot, V12 skip, prefab de-dupe. Rejected: a `Lockable` on another
  GameObject than the `DoorNavLink` (runtime only uses the same one), log refresh (fact channel already rebuilds it),
  V26 in the window (spec: audit). Raised with Valentin, not changed (frozen rule): the fact stays true after a
  give-back returns the key; a key looted from a knocked-out NPC sets no fact (pickpocket only).

## Design Notes

A note is a `QuestPart` in its own list rather than a step part, because a step part would complete steps and raise progress toasts. Routine-specific door detection is impossible statically (routines are NavMesh spots), and `NpcDoorUser` paths through any door whose key it holds, so "a key to a `DoorNavLink` door" is the honest proxy.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all green incl. new V26 tests
- `read_console` after compile -- expected: no errors
- MCP `quest_report audit` -- expected: runs; "Pickpocket consequences" section present (no pockets authored yet → none)

**Manual checks:**
- Temporarily give Ketch a pocket entry without `takenFact`: audit shows V26; add fact + a GangNightRun note, play, grant Expert, steal the key: note appears in the log. Revert the temporary content (part 3 authors it).

## Suggested Review Order

**Runtime: the take sets the fact, the log shows the note**

- Entry point: a moved stack sets its entry's takenFact once; no toast.
  [`PlayerPickpocket.cs:281`](../../Assets/_Game/Scripts/Player/PlayerPickpocket.cs#L281)

- Optional takenFact per pocket entry, looked up by item.
  [`PickpocketPockets.cs:17`](../../Assets/_Game/Scripts/World/PickpocketPockets.cs#L17)

- Notes list: own list so they never touch steps, outcomes or toasts.
  [`QuestSO.cs:77`](../../Assets/_Game/ScriptableObjects/Quest/QuestSO.cs#L77)

- Notes section, started quests only, between steps and outcome.
  [`QuestInfoPanelUI.cs:136`](../../Assets/_Game/Scripts/UI/Quest/QuestInfoPanelUI.cs#L136)

**Validator V26**

- The rule: needed item without takenFact, or takenFact read by no note.
  [`QuestValidator.cs:218`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L218)

- "Needed" = key to an NPC-crossable door, or feeds a quest-part fact.
  [`QuestValidator.cs:240`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L240)

- Pocket setters, door keys, item feeds; prefab / scene de-dupe by source.
  [`QuestReferenceIndex.cs:450`](../../Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs#L450)

- Progress vs note readers tell the two kinds of quest reads apart.
  [`QuestReferenceIndex.cs:111`](../../Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs#L111)

- Notes are skipped by V12 and by the outcome gates.
  [`QuestValidator.cs:193`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L193)

**Index plumbing**

- Loaded scenes + prefabs: pocket entries and DoorNavLink keys.
  [`QuestIndexCollector.cs:131`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L131)

- Closed scenes: takenFact setters only, so notes aren't false orphans.
  [`QuestIndexCollector.cs:396`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L396)

- Note slot: enumerated last, so V2 / V3 / V8 cover notes.
  [`QuestReferenceIndex.cs:247`](../../Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs#L247)

- New slot, source and binding types.
  [`QuestIndexTypes.cs:113`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexTypes.cs#L113)

**Report, window, workflow**

- Audit section listing every pocket entry, its need and note.
  [`QuestReport.cs:96`](../../Assets/_Game/Editor/QuestExplorer/QuestReport.cs#L96)

- Notes list in the Quest Explorer, edited like completed / failed parts.
  [`QuestDetailView.cs:150`](../../Assets/_Game/Editor/QuestExplorer/QuestDetailView.cs#L150)

- `/quests:design` asks for each pocketable key / quest item's note.
  [`design.md:126`](../../.claude/commands/quests/design.md#L126)

- `/quests:audit` explains V26 and its fix.
  [`audit.md:32`](../../.claude/commands/quests/audit.md#L32)

**Tests**

- V26 matrix, note slot, de-dupe and V12 skip.
  [`QuestValidatorTests.cs:848`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L848)

