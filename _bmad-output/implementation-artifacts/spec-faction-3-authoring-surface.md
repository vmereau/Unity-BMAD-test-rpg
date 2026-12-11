---
title: 'Faction 3 — faction authoring surface'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: '1cdd818f4ae8649e5b555b74bdb641ac1cbb3df9'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Designers can't reach the faction state from stories 1–2. No fact tests standing, rank or membership, no dialogue choice or quest outcome can join, leave, promote or set a standing, and an exclusive join doesn't close the rival's join chain.

**Approach:** Add three computed faction facts that every existing reader can use. Add an ordered, all-or-nothing list of faction acts to `ChoiceOption` and `PlayerRewardSO`. Add a join-chain tag on `QuestSO`: an exclusive join closes the rival's chain, which is stored per faction. Add Quest Explorer setters and rules. Story 3 of `spec-player-faction-system` (CAP-7, CAP-2 acts).

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. The player keeps `Faction_Player`.
- Faction facts read the **effective** standing. They're computed, never stored, and `SetFact` refuses them.
- Every `OnPlayerFactionChanged` also raises `OnFactChanged` with the key `Faction.{factionId}`. This happens after every record of the batch has changed, and never on `Restore`.
- An act list applies in order, all or nothing. If any act is refused, no record changes and no event fires.
- A choice whose acts would be refused shows disabled, and its item, gold, facts and signal are never applied.
- A closed join chain stays closed. Leaving, or a relation fact flipping, never reopens it.

**Ask First:** Changing `PlayerRelationship` or another AI reader. Changing an existing save field's shape. Making a refused choice route to a line or node.

**Never:**
- Shunned behaviour (story 4), murder and the fine (5), UI screens (6), Company or gang content (7, 8), or the warning / back-out content.
- Reopening a closed join chain by code.
- Changing the `QuestSO` part lists.
- Any change to the Friendly-tier deferred items.

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Member fact | Member of A at any rank / not a member | true / false |
| Rank fact (min N=2) | Tier 1 / tier 2 on any branch / Former member | false / true / false |
| Standing fact {Shunned} | Earned Neutral, but derived-Shunned by a held membership | true (effective) |
| Join choice | Acts `[Join A]`, allowed | Member of A, events fire, then the choice's facts and signal apply |
| Refused batch | `[Leave A, Join B]`, B is a sub-faction of A | Choice disabled; if forced, nothing changes and nothing fires |
| Join at rank | `Join A` with rank id R | Member at R; an unknown R refuses the batch |
| Exclusive join | A–B Exclusive now; join A | B's join chain closed (saved); B-tagged quests count as failed |
| Started tagged quest | B-tagged quest in progress, chain closes | `Failed` event; quest log shows the tag's failure text |
| Unstarted tagged quest | Not started, chain closes | Not in the log; its `IsFailed` QuestFact is true (offer memory invalidated) |
| Completed tagged quest | Completed before the close | Stays completed |
| Reward acts | Quest completes with a reward holding acts | Acts applied; if refused, a warning and nothing applied |
| Load | Save with closed chains | Closed flags restored; older saves → none closed |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Factions/PlayerFactionState.cs` -- records, `TryJoin` / `Leave` / `TrySetRank` / `TrySetBaseStanding`, `Capture` / `Restore`
- `Assets/_Game/Scripts/Core/State/WorldStateManager.cs` -- `GetFact` switch, `SetFact` computed refusal, `Factions` changed callback
- `Assets/_Game/Scripts/Core/State/WorldFactPrefix.cs` -- key prefixes
- `Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs`, `Scripts/World/DialogueSystem.cs` (`SelectChoice`, `OpenGiveWindow`, `CompleteGiveChoice`, `ApplyChoice`), `Scripts/UI/Dialogue/DialogueUI.cs:551` (disabled choice)
- `Assets/_Game/ScriptableObjects/Rewards/PlayerRewardSO.cs`, `Scripts/Player/Progression/PlayerRewards.cs` (`ApplyRewards`), `Scripts/Editor/PlayerRewardSOEditor.cs`
- `Assets/_Game/ScriptableObjects/Quest/QuestSO.cs` (`IsFailed`), `Scripts/UI/Quest/QuestInfoPanelUI.cs:151` (failure text)
- `Assets/_Game/Editor/QuestExplorer/` -- `QuestIndexTypes` (sources), `QuestReferenceIndex.MapDialogueSetters` / `MapComputedFactSetters`, `QuestValidator` (V19, V22, `ComputedSourceProblem`), `QuestReport` (audit), `ExplorerStyles.FactTypeName`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Facts/FactionFact.cs` (abstract base: `_faction`, `Evaluate(PlayerFactionState)`, `Problem()`), `FactionMemberFact.cs`, `FactionRankFact.cs` (`_minRank` ≥ 1), `FactionStandingFact.cs` (`_standings` list) -- each in its own file. Keys are debug-only: `Faction.{id}.Member`, `.Rank{N}`, `.Standing.{A|B}`. Add the `Faction` prefix.
- [x] `ScriptableObjects/Factions/FactionAct.cs` -- a serializable `FactionAct` (`kind`: Join / Leave / SetRank / SetStanding; `faction`; `rankId`; `standing`), plus a static `Problem(act, catalog)`.
- [x] `PlayerFactionState.cs`:
  - `TryApply(IReadOnlyList<FactionAct>, out reason)`: snapshot the records, run the acts with events held back, then roll back on refusal or fire one event per changed faction;
  - `CanApply` (dry run, no log spam, no event);
  - a `joinChainClosed` record flag, set on a successful join for every catalog faction exclusive with the joined one now (parent chain excluded);
  - `IsJoinChainClosed`. Capture and restore the flag (new optional `FactionRecordSaveData.joinChainClosed`).
- [x] `WorldStateManager.cs` -- `GetFact` evaluates `FactionFact` against `Factions`, and `SetFact` refuses it. The changed callback also raises `OnFactChanged("Faction.{id}")`.
- [x] `ChoiceDialogueNode.cs` + `DialogueSystem.cs` + `DialogueUI.cs`:
  - `ChoiceOption.factionActs`;
  - `DialogueSystem.CanApplyFactionActs(choice)`, checked before the item / gold in all three entry points;
  - `TryApply` runs first in `ApplyChoice`;
  - the UI disables the choice when the check fails.
  - Teaching choices ignore the acts.
- [x] `PlayerRewardSO.cs` + editor + `PlayerRewards.cs` -- `_factionActs`, applied through `TryApply` in `ApplyRewards`. A refusal is a warning.
- [x] `QuestSO.cs` + `QuestInfoPanelUI.cs` -- `joinChainOf` (FactionSO) and `joinChainClosedEntry`; `IsJoinChainClosed`; `IsFailed` also true while the chain is closed (completion still wins). The info panel shows the entry when the quest failed that way.
- [x] Quest Explorer:
  - **Setters:** the sources `FactionChoiceAct` (`[Faction act]`) and `FactionRewardAct` (`[Reward act]`) make each act a setter of every faction fact on the same faction.
  - **V19:** extended through `ComputedSourceProblem` (no faction or id, `minRank` < 1 or above the faction's deepest tier, empty standing set).
  - **V28 (Error, audit):** an act or faction fact naming no faction, a faction outside the catalog, an unknown rank, or a non-settable standing. The catalog comes from `IndexSources.FactionCatalog`.
  - **V29 (Warning, per quest):** a tagged quest whose offering memory (the one whose dialogue sets the start `DialogueFact`) lacks the quest's IsFailed QuestFact among its invalidations.
  - **V22:** treats a tagged quest as having failed parts.
  - The report prints the tag in the quest header. `FactTypeName` covers the new types.
- [x] `Assets/Tests/EditMode/FactionAuthoringTests.cs` -- every matrix row (pure state + facts + `QuestSO` through a `WorldStateManager` test object); `QuestReferenceIndexTests` / `QuestValidatorTests` -- act setters, V19 / V28 / V29.
- [x] Docs:
  - `Scripts/Factions/CLAUDE.md`, `Data/Facts/CLAUDE.md` (fact rows, naming `FactionMemberFact_{Faction}` …);
  - `Scripts/World/DIALOGUE_SYSTEM.md`, `Data/Quests/CLAUDE.md`, `Editor/QuestExplorer/CLAUDE.md`.

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then `FactionAuthoringTests` and the Quest Explorer tests pass, no test regresses, and the console shows no `error CS`.
- Given play mode, when a test choice with `[Join Company]` is picked, then a memory gated on `FactionMemberFact_Company` unlocks without a reload, and F5 / F9 keeps the membership.
- Given `quest_report audit`, when it runs, then it completes and lists no new issue on existing content.

## Design Notes

```
TryApply(acts): snap = copy(records); hold events
  foreach act: ok = Join|Leave|SetRank|SetStanding   // existing rules
    if !ok: records = snap; drop held; return false
  fire held (distinct factions, in order); return true
```

Leave of a non-member is a refusal inside a batch, so a list can't silently do nothing — except a sub-faction an earlier Leave of its parent already cascaded (review fix). An act that throws rolls back like a refusal (review fix).

Review fixes (kept): `ApplyChoice` returns false and applies nothing if the acts became refusable during the item / gold hand-over. The quest log's Failed tab skips a tagged quest closed before it started (`QuestListPanelUI.IsInTab`). `FactionActStanding` (Neutral = 0) replaces `FactionStanding` on acts, so a zero-filled Inspector entry isn't Hostile. Nested fact reads through the faction state stop at depth 8 (a faction fact driving a relation switch would otherwise overflow the stack). Key-filtered scene readers match the faction change key through `FactKeys.Matches`. V28 checks a fact's faction only (V19 owns the rest). Setters are deduplicated per choice / reward. V29 Info when there is no closed-chain entry. A single `OnFactChanged` per faction is enough: `QuestEventsManager` and `QuestLogUI` re-check everything on any key, and memory conditions, choice gates, talk openers and legal windows are pull reads. A relation fact that flips already raises its own `OnFactChanged`.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode: `FactionAuthoringTests`, `QuestReferenceIndexTests`, `QuestValidatorTests`, then the full suite) -- expected: all pass. Then reopen the scene.
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.
- `mcp__UnityMCP__quest_report` (`audit`) -- expected: runs, no new issue.

## Suggested Review Order

**All-or-nothing act lists (the core)**

- Entry point: snapshot, run acts with events held, roll back on refusal or throw.
  [`PlayerFactionState.cs:252`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L252)

- One act → the existing single-act rules; Leave after a parent's cascade succeeds.
  [`PlayerFactionState.cs:294`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L294)

- Act data and its static problems (V28); Neutral-first standing enum.
  [`FactionAct.cs:67`](../../Assets/_Game/ScriptableObjects/Factions/FactionAct.cs#L67)

**Join chains**

- A successful join closes every exclusive rival's chain, stored, never reopened.
  [`PlayerFactionState.cs:485`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L485)

- Tagged quest fails while its chain is closed; completion still wins.
  [`QuestSO.cs:124`](../../Assets/_Game/ScriptableObjects/Quest/QuestSO.cs#L124)

- Quest log hides a tagged quest closed before it started.
  [`QuestListPanelUI.cs:145`](../../Assets/_Game/Scripts/UI/Quest/QuestListPanelUI.cs#L145)

- Failure text added to the "Quest failed" section.
  [`QuestInfoPanelUI.cs:155`](../../Assets/_Game/Scripts/UI/Quest/QuestInfoPanelUI.cs#L155)

- Saved flag; older saves read false.
  [`SaveData.cs:124`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L124)

**Computed faction facts and change events**

- Faction facts evaluated against the live state; `SetFact` refuses them.
  [`WorldStateManager.cs:144`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L144)

- Every faction change also raises `OnFactChanged` keyed per faction.
  [`WorldStateManager.cs:50`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L50)

- Standing fact reads the effective standing (derived shunning included).
  [`FactionStandingFact.cs:28`](../../Assets/_Game/ScriptableObjects/Facts/FactionStandingFact.cs#L28)

- Rank fact: minimum ladder depth, every branch counts.
  [`FactionRankFact.cs:26`](../../Assets/_Game/ScriptableObjects/Facts/FactionRankFact.cs#L26)

- Key-filtered scene readers match the per-faction key.
  [`FactKeys.cs:10`](../../Assets/_Game/ScriptableObjects/Facts/FactKeys.cs#L10)

- Loop guard: a faction fact driving a relation switch can't overflow the stack.
  [`PlayerFactionState.cs:424`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L424)

**Dialogue and rewards**

- Checked before item and gold; a refused choice applies nothing.
  [`DialogueSystem.cs:404`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L404)

- Acts run first in the shared choice tail; abort if they became refusable.
  [`DialogueSystem.cs:474`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L474)

- Button disabled while the acts would be refused (no line).
  [`DialogueUI.cs:556`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L556)

- Reward acts: all or nothing, refusal is a warning.
  [`PlayerRewards.cs:215`](../../Assets/_Game/Scripts/Player/Progression/PlayerRewards.cs#L215)

**Quest Explorer**

- Acts become setters of every faction fact on their faction (one per owner).
  [`QuestReferenceIndex.cs:654`](../../Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs#L654)

- V29: offer memory must close on the quest's IsFailed fact.
  [`QuestValidator.cs:515`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L515)

- V28: acts, facts and tags outside the catalog.
  [`QuestValidator.cs:546`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L546)

- V22 treats the tag as a failure path.
  [`QuestValidator.cs:372`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L372)

**Tests**

- Rollback with no event when a later act is refused.
  [`FactionAuthoringTests.cs:147`](../../Assets/Tests/EditMode/FactionAuthoringTests.cs#L147)

- Exclusive join closes the rival chain and raises for it.
  [`FactionAuthoringTests.cs:228`](../../Assets/Tests/EditMode/FactionAuthoringTests.cs#L228)

- Tagged quest fails started or not; completion wins.
  [`FactionAuthoringTests.cs:339`](../../Assets/Tests/EditMode/FactionAuthoringTests.cs#L339)

- Validator V29 and act setters.
  [`QuestValidatorTests.cs:1128`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L1128)

