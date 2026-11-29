---
title: 'Quest validator: outcome-logic rules V20–V24'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: 'a74af4ba'
context:
  - '{project-root}/Assets/_Game/Editor/QuestExplorer/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-warehouse-inventory-lie-semi-success.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Quest Explorer validator (V1–V19) checks wiring only. It said nothing about WarehouseInventory's outcome bugs: one completion reward paid for every outcome, a key gated on "any completion" when only the honest one should open it, a `_Failed` fact read by the crates that can never be true, no fail path when the giver dies.

**Approach:** Add five rules to `QuestValidator`. They show up in the window's Issues list and `quest_report`, which already print every `ValidationIssue`. Index `Ownership._legalWhile` / `_legalUntil` as scene readers so the crates case is visible.

## Boundaries & Constraints

**Always:** Rules stay pure over `QuestReferenceIndex` (testable with hand-built `IndexSources`). Quest-scoped, like V1–V13. Closed scenes are read as text (component blocks only), like `FactSeizure`. A KilledFact in an `Ownership` array is a reader, not a closed-scene setter (exclude the block from the KilledFact scan).

**Ask First:** A rule needs runtime / reward code changes, or the first audit run shows a rule flagging most quests (noise).

**Never:** No auto-fix for these rules (design calls). No change to runtime reward or quest code.

## I/O & Edge-Case Matrix

| Rule | Fires when | Severity | Doesn't fire |
|------|-----------|----------|--------------|
| V20 | Quest has ≥2 `completedParts` and a `PlayerRewardSO` reads its IsCompleted `QuestFact` | Warning | 1 completed part; reward on a part's DialogueFact |
| V21 | Quest has ≥2 `completedParts` and its IsCompleted `QuestFact` is read by a memory (unlock / invalidation), a scene reader or another quest's part | Info | Readers `QuestFactTarget`, `PlayerReward` (V20 covers it) |
| V22 | Quest has no `failedParts` and its IsFailed `QuestFact` has any reader except `QuestFactTarget` | Warning | Quest has ≥1 failed part |
| V23 | A quest part's `DialogueFact` is read by a dialogue `PlayerRewardSO` and has ≥2 setters | Warning | One setter |
| V24 | Every completed part is a `DialogueFact` set only by one NPC's dialogue (the giver), that NPC has a `KilledFact`, and no failed part uses it | Info | Giver's KilledFact in `failedParts`; giver has no KilledFact; a completion not tied to the giver |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/QuestExplorer/QuestValidator.cs` -- rules; `Validate()` calls per-group methods; `Add(issues, rule, severity, msg, context, loc)`
- `Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs` -- `GetSetters` / `GetReaders` / `GetQuestFactsTargeting`; `FactLink.Source`, `.Npc`
- `Assets/_Game/Editor/QuestExplorer/QuestIndexTypes.cs` -- `FactLinkSource` enum
- `Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs` -- loaded-scene readers (~l.65) and closed-scene text scan (~l.273, `FactGuidsInArray`)
- `Assets/_Game/Editor/QuestExplorer/QuestDetailView.cs:756` -- `SourceTag` per source
- `Assets/_Game/Scripts/World/Ownership.cs:27-29` -- `_legalWhile`, `_legalUntil` (`Fact[]`)
- `Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs:28` -- `KilledFact`
- `Assets/Tests/EditMode/QuestValidatorTests.cs` -- clean-quest fixture, one test per rule

## Tasks & Acceptance

**Execution:**
- [x] `QuestIndexTypes.cs` -- add `FactLinkSource.Ownership` (doc comment: legal-while / legal-until window) -- new reader source
- [x] `QuestIndexCollector.cs` -- loaded scenes: `AddSceneArrayReaders` for `Ownership` `_legalWhile` and `_legalUntil` (label "Legal window: {name}"); closed scenes: the `Ownership.cs` script GUID's blocks → readers from both arrays, block removed from `killedScanText` -- index the crates' facts
- [x] `QuestDetailView.cs` -- `FactLinkSource.Ownership => "[Legal]"` -- row tag
- [x] `QuestValidator.cs` -- `ValidateOutcomes(quest, index, issues)` called from `Validate`, implementing V20–V24 per the matrix; messages name the fact and the player effect (e.g. "every completion outcome pays the same reward 'X'") -- the rules
- [x] `QuestValidatorTests.cs` -- one positive and one negative test per rule (V20–V24), from the clean fixture; update the class summary to V1–V24 -- coverage
- [x] `Editor/QuestExplorer/CLAUDE.md` -- V1–V24 range, a V20–V24 gotcha entry, `Ownership` in the scene-reader list; `.claude/commands/quests/audit.md` -- rule range V1–V24 -- docs

**Acceptance Criteria:**
- Given Unity loaded with StartingTown, when `quest_report WarehouseInventory` runs, then it lists the four crates as `[Legal]` readers of `QuestFact_WarehouseInventory_Started` / `_Completed` / `_Failed`, V21 (Info) for the crates reading `_Completed` (intended: any completion ends the legal window), V22 (Warning) for `_Failed` and V24 (Info) for Osgar.
- Given the EditMode suite, when it runs, then all `QuestValidatorTests` and `QuestReferenceIndexTests` pass.
- Given `quest_report audit`, when it runs, then the new findings on other quests are listed in the summary for the user to judge (no fixes applied).

## Design Notes

After the first full audit (Ask First: noise), the user chose to trim two rules: V21 leaves out memory **invalidations** (closing a topic on any ending is the normal case; 15 of its 17 first hits), and `quest_report audit` folds V24 (9 of 11 quests) into one summary line; the single-quest report and the window still list it. V21 / V22 give one issue per fact, naming all readers (the four crates were four identical lines). `quest_report` prints the source enum (`[Ownership]`) like every other source; the window row shows `[Legal]`.

After review (both project-aware reviewers), the user chose to make V21 **and** V22 skip all **closers**: memory invalidations and `Ownership._legalUntil` (the Ownership tooltip recommends Completed + Failed there). The source is split into `OwnershipWhile` (`[Legal]`) / `OwnershipUntil` (`[Legal until]`), so WarehouseInventory now has no V21 / V22. Also patched: outcomes counted as distinct non-null facts, failed parts need a fact, setters no NPC plays are ignored by V23 / V24, readers deduplicated by label, memory-section Info added to the audit total.

## Verification

**Commands:**
- MCP `run_tests` EditMode, filter `QuestValidatorTests|QuestReferenceIndexTests` -- expected: all pass
- MCP `read_console` errors -- expected: no compile errors
- MCP `quest_report WarehouseInventory`, then `quest_report audit` -- expected: as in the ACs

## Suggested Review Order

**Outcome rules**

- Entry point: V20–V24 in one method, called from `Validate`.
  [`QuestValidator.cs:276`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L276)

- Closers (invalidations, legal-until) skipped by V21 / V22; readers deduplicated by label.
  [`QuestValidator.cs:331`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L331)

- V24's giver: one NPC sets every completion; nodes no NPC plays are ignored.
  [`QuestValidator.cs:344`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L344)

**Ownership legal windows indexed**

- Closed scenes: while / until arrays become readers, block left out of the KilledFact scan.
  [`QuestIndexCollector.cs:313`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L313)

- Loaded scenes: same two sources via SerializedObject.
  [`QuestIndexCollector.cs:80`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L80)

- Window row tags `[Legal]` / `[Legal until]`.
  [`QuestDetailView.cs:760`](../../Assets/_Game/Editor/QuestExplorer/QuestDetailView.cs#L760)

**Audit report**

- V24 folded into one summary line (fires on 9 of 11 quests); memory Info now counted.
  [`QuestReport.cs:66`](../../Assets/_Game/Editor/QuestExplorer/QuestReport.cs#L66)

**Docs and tests**

- Outcome-rules gotcha and the new reader sources.
  [`CLAUDE.md:108`](../../Assets/_Game/Editor/QuestExplorer/CLAUDE.md#L108)

- Positive and negative tests per rule, from the clean fixture.
  [`QuestValidatorTests.cs:365`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L365)
