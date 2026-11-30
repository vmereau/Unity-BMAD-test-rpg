---
title: 'Quest progress toast — part counts, step done, step XP'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: '6d059396'
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Quest progress inside a step is silent: checking crate 2 of 4 raises no event, a finished step shows
nothing, and step XP shows only as a bare "Experience +N" with no reason (deferred: playtest quest clarity).

**Approach:** `QuestEventsManager` counts true parts per step and raises a new `OnQuestProgressed` event; a plain,
sober quest entry (much quieter than the quest banner) in the existing toast stack shows the quest title, a short reason ("Crates checked: 1/4",
"The cellar's other door — done") and the step's XP, which replaces the generic XP toast for that gain. Steps get an
optional `progressLabel`; `/quests:audit` and `/quests:implement` learn the system.

## Boundaries & Constraints

**Always:** Same `NotificationContainer` stack, FIFO and fades as other toasts (entry prefab of its own). Sober look:
a flat dark translucent panel (plain `Image`, no sprite art), quest title small brass `#8C7343` caps, reason parchment
`#D8CCB0`, XP torch `#E0A35A` — no divider, no animation beyond the stack's fade. Nothing on save load (`ReseedState` silent; ignore quest events between `OnLoadStarted` and
`OnLoadFinished`). New event types each in their own `.cs` file. Existing `OnQuestStepCompleted` order and rewards
unchanged.

**Ask First:** Changing `QuestEventRules` behaviour for started / step / completed / failed events.

**Never:** A sound for progress toasts. Banner art (backdrop / divider), scaling or ornament. Toasts from part entries
(journal sentences are too long). Generating art.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Part progress | started quest, crate 2 checked, step labelled | Toast "COUNTED ONCE MORE" / "Crates checked: 2/4" | N/A |
| Step done, XP | last part of a step with a 50 XP reward | Toast "<label>: n/n" or "<title> — done" + "+50 XP"; no "Experience +50" toast | N/A |
| No label | multi-part step, empty `progressLabel` | Reason uses the step title | N/A |
| Uncountable parts | part fact = the quest's start fact, or a `QuestFact` on the same quest | Excluded from done and total; 0 countable → only the done toast | N/A |
| Start evaluation | parts / steps already true when the quest starts | No part toasts; done steps toast after the banner | N/A |
| Quest ending | quest completes / fails this evaluation, or already ended | No progress toast (banner covers it); generic XP toast stays | N/A |
| Fast repeat | same quest + step toast still visible | Text updated in place, hold restarted | N/A |
| Missing wiring | channel / prefab / text child null | That feature silent | `GameLog.Warn`, never throws |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Quest/QuestEventRules.cs` -- pure state + transitions (unchanged; progress rules sit beside it)
- `Assets/_Game/Scripts/Quest/QuestEventsManager.cs` -- raises quest channels
- `Assets/_Game/ScriptableObjects/Quest/QuestSO.cs` -- `QuestStep` (add `progressLabel`)
- `Assets/_Game/Scripts/Player/Progression/PlayerRewards.cs` -- step rewards → XP
- `Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs` -- toast stack (dedup, FIFO, fades)
- `Assets/_Game/Prefabs/UI/UICanvas.prefab`, `Prefabs/Player/Player.prefab` -- channel wiring
- `Assets/_Game/Editor/QuestExplorer/{QuestEditActions,QuestDetailView,QuestReport,QuestValidator}.cs` -- tooling
- `.claude/commands/quests/{audit,implement}.md`, `docs/World/Quests/QUEST_SPEC_TEMPLATE.md` -- skills

## Tasks & Acceptance

**Execution:**
- [x] `QuestSO.cs` -- `QuestStep.progressLabel` (string, tooltip) -- short counter label
- [x] new `QuestProgressRules.cs` (Scripts/Quest) -- `IsCountable`, `CountableTotals`, `Progress(prev, now, prevDone,
  nowDone, totals)` (prev started, not ended, count up, step not done / step done), `Reason`, `Header`, `FormatXp`,
  `TryConsumeXp`; part counts kept by `QuestEventsManager` beside the reported state, `QuestEventRules` untouched
  -- pure, testable
- [x] `GameEventSO_QuestProgress.cs` (`QuestProgressData`: quest, stepIndex, done, total, stepCompleted) and
  `GameEventSO_QuestStepReward.cs` (`QuestStepRewardData`: quest, stepIndex, xp) + `Data/Events/OnQuestProgressed`,
  `OnQuestStepRewarded` assets -- channels
- [x] `QuestEventsManager.cs` -- raise `OnQuestProgressed` for Progressed and for each StepCompleted (just before
  `OnQuestStepCompleted`), skipped when the quest ends this evaluation
- [x] `PlayerRewards.cs` -- on a step completion, sum matched XP, raise `OnQuestStepRewarded` before applying
- [x] `NotificationToastUI.cs` + `Prefabs/UI/QuestProgressToast.prefab` -- quest entry (flat dark panel, title, reason, XP
  line hidden when 0); on `OnQuestStepRewarded` with a visible entry for that step: set XP and swallow the
  same frame's XP toasts up to that amount; load gate; wire in `UICanvas.prefab` / `Player.prefab`
- [x] Quest data -- labels: WarehouseInventory "Crates checked", WardensErrand "Errand progress" (its step counts the notices hand-over too), SmugglersTunnel
  steps 2 "Tunnel followed" / 3 "Men named", TitheBarnShortfall step 1 "People asked"
- [x] Explorer -- `QuestEditActions.SetStepProgressLabel`, field in `QuestDetailView`, label in `QuestReport` step
  header, validator **V25** (Info): step with ≥ 2 countable parts and no label
- [x] `.claude/commands/quests/implement.md`, `audit.md`, `QUEST_SPEC_TEMPLATE.md` -- set labels on multi-part steps;
  audit design check: progress the player makes with no part fact (one fact for many actions, counts outside facts)
- [x] Tests: `QuestEventRulesTests` / new `QuestProgressRulesTests` (matrix), `QuestValidatorTests` (V25)
- [x] Docs: `Scripts/UI/HUD/CLAUDE.md`, `Data/Quests/CLAUDE.md`, `Editor/QuestExplorer/CLAUDE.md` (V25),
  `deferred-work.md` (strike both quest-clarity bullets)

**Acceptance Criteria:**
- Given WarehouseInventory started, when crate 1 is opened, then a quest toast reads "Crates checked: 1/4".
- Given SmugglersTunnel started, when step 2 completes, then one toast shows "Tunnel followed: 2/2" and its XP, and no
  "Experience +N" toast appears for that gain.
- Given a save loaded with progress made, then no quest toast shows.

## Spec Change Log

- Review (3 reviewers): XP attached to a stale "k/n" entry when the step completed with the quest (matrix "Quest
  ending"). Patched: entries carry `StepDone`; XP attaches only to a done entry. Also: open updates clear the XP line,
  load start drops quest entries, open steps don't toast "n/n", high-water counts, open entries raised after the step
  events, no totals cache. Deferred: `FailLoad` reseed and rewards paid during a region reload (pre-existing).

## Design Notes

Raise order per quest stays started → steps → completed → failed; a step's Progressed (done) entry sits right before its
StepCompleted, so `PlayerRewards` → `XPSystem` → `OnXPGained` runs after the entry exists and after the swallow is armed.
The swallow is per frame (`Time.frameCount`) and per amount budget, so an unrelated kill XP on the same frame still toasts
once the budget is spent.

## Verification

**Commands:**
- Unity `run_tests` EditMode `QuestEventRulesTests`, `QuestProgressRulesTests`, `QuestValidatorTests` -- pass; no
  console compile errors
- `quest_report audit` -- V25 only where expected

**Manual checks:**
- Play: set crate facts / SmugglersTunnel facts (dev tool) → screenshot of the quest toasts in the stack.

## Suggested Review Order

**Progress detection**

- Entry point: counts countable parts per evaluation, keeps high-water marks, raises done entries before rewards.
  [`QuestEventsManager.cs:127`](../../Assets/_Game/Scripts/Quest/QuestEventsManager.cs#L127)

- Done entry raised just before `OnQuestStepCompleted`, so the XP finds a toast.
  [`QuestEventsManager.cs:161`](../../Assets/_Game/Scripts/Quest/QuestEventsManager.cs#L161)

- Pure rules: started, not ending, count up, open step not yet n/n.
  [`QuestProgressRules.cs:63`](../../Assets/_Game/Scripts/Quest/QuestProgressRules.cs#L63)

- Start fact and own QuestFacts excluded from k/n.
  [`QuestProgressRules.cs:33`](../../Assets/_Game/Scripts/Quest/QuestProgressRules.cs#L33)

- High-water: a part flipping back on doesn't toast twice.
  [`QuestProgressRules.cs:101`](../../Assets/_Game/Scripts/Quest/QuestProgressRules.cs#L101)

**Toast and XP**

- Quest entry spawned or updated in place; open updates clear the XP line.
  [`NotificationToastUI.cs:197`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L197)

- XP attaches only to a "done" entry, then arms the same-frame swallow.
  [`NotificationToastUI.cs:229`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L229)

- Generic "Experience +N" skipped while the budget covers it.
  [`NotificationToastUI.cs:174`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L174)

- Step XP announced before it is paid.
  [`PlayerRewards.cs:163`](../../Assets/_Game/Scripts/Player/Progression/PlayerRewards.cs#L163)

- Load start drops quest entries; events ignored until load finished.
  [`NotificationToastUI.cs:181`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L181)

- Reason text: label k/n, n/n, or "title — done".
  [`QuestProgressRules.cs:88`](../../Assets/_Game/Scripts/Quest/QuestProgressRules.cs#L88)

**Authoring and tooling**

- New optional step field.
  [`QuestSO.cs:30`](../../Assets/_Game/ScriptableObjects/Quest/QuestSO.cs#L30)

- V25 Info: 2+ counted parts without a label.
  [`QuestValidator.cs:134`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L134)

- Undo-aware setter, used by the Explorer field and the skills.
  [`QuestEditActions.cs:65`](../../Assets/_Game/Editor/QuestExplorer/QuestEditActions.cs#L65)

- Audit design check for progress with no part fact.
  [`audit.md:55`](../../.claude/commands/quests/audit.md#L55)

- Implement guidance: labels, one fact per action.
  [`implement.md:70`](../../.claude/commands/quests/implement.md#L70)

**Peripherals**

- Matrix tests (progress, countable, texts, XP budget, high-water).
  [`QuestProgressRulesTests.cs:51`](../../Assets/Tests/EditMode/QuestProgressRulesTests.cs#L51)

- V25 tests.
  [`QuestValidatorTests.cs:763`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L763)

- Label data, e.g. WarehouseInventory.
  [`Quest_WarehouseInventory.asset:34`](../../Assets/_Game/Data/Quests/WarehouseInventory/Quest_WarehouseInventory.asset#L34)
