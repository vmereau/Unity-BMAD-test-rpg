---
title: 'Tiered stat training costs with a per-trainer override'
type: 'feature'
created: '2026-12-15'
status: 'done'
baseline_commit: 'd06fb37ac3ed7542caa49b5e5f190cd9608bc9f0'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Data/NPCs/TEACHING.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Training a base stat costs the same at any value (1 LP + 50 g per point at the Blacksmith and the Cook), so early training is too expensive in gold and late training too cheap in LP. Source: playtest 2026-12-14, note 8.

**Approach:** Price each trained point from a cost curve by band of the current base stat. One default curve serves every trainer; a teach choice can reference another curve instead. This replaces the "no rising LP cost per stat point" rule of `spec-stat-scaling-balance.md`.

## Boundaries & Constraints

**Always:**
- Default curve, by base stat before the point is bought (equipment excluded, origin / meal / reward points included):

| Base stat | LP per point | Gold per point |
|---|---|---|
| below 15 | 1 | 0 |
| 15 to 24 | 1 | 15 |
| 25 to 39 | 2 | 25 |
| 40 to 59 | 3 | 40 |
| 60 and up | 4 | 60 |

- A purchase of several points sums the price of each point in its own band: +5 costs the same as five +1.
- A purchase never goes past `limitStat`: only the points left are sold and priced, and the row says so.
- At the cap the row shows no price, stays clickable and plays `denyNextNode`; nothing is spent.
- One pure calculation gives the points, LP and gold used by the label, the affordability check and the payment.
- All or nothing: LP and gold are both checked before either is spent (stat and skill choices).
- The override is a reusable curve asset on the choice, so it applies to that choice's stat only.
- Training always costs LP: at least 1 per point in every curve, overrides included. Gold may be 0 (a special trainer can train for 0 gold).
- Blacksmith and Cook use the default curve and keep cap 30. SandboxTrainer keeps its current prices (1 LP + 10 g per point) through an override.

**Ask First:** changing a default curve value; changing a trainer's cap or a dialogue text.

**Never:** skill costs, tomes, new trainers or factions, XP or LP gain, origin bonuses, pricing that ignores origin points. Don't edit the old done spec.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First band | STR 10, +1 | 1 LP, 0 g; label ` (1 LP)` | N/A |
| Band edge | STR 14 / 15, +1 | 1 LP, 0 g / 1 LP, 15 g | N/A |
| Crosses a band | STR 13, +5 | 5 LP, 45 g | N/A |
| Past the last band | STR 70, +1 | 4 LP, 60 g | N/A |
| Passes the cap | STR 27, +5, cap 30 | +3 for 6 LP, 75 g; label ` (only +3, 6 LP, 75g)` | N/A |
| At or over the cap | STR 30, cap 30, 0 LP, 0 g | No price, clickable, deny line, nothing spent | N/A |
| Short on one currency | Enough gold, not enough LP (or the reverse) | Row unavailable, short part in red | Apply refused, neither spent |
| Gold-free override | Curve 1 LP / 0 g, STR 39, cap 40 | +1 for 1 LP, no gold; label ` (1 LP)` | N/A |
| Curve authored with 0 LP | `lpPerPoint` 0 or less | Priced as 1 LP per point | Clamped in the inspector and in the quote |
| No usable curve | Curve missing or without bands | Row unavailable, nothing spent | `GameLog.Error` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Dialogue/TeachChoiceDialogueNode.cs` -- `TeachChoiceOption`, `TeachCostShortfall`
- `Assets/_Game/ScriptableObjects/Config/ProgressionConfigSO.cs`, `Data/Config/ProgressionConfig.asset` -- progression tuning
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- `GetTeachCostShortfall` (L787), `ApplyTeachChoice` (L844)
- `Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs` -- `CostLabel` (L126)
- `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- `AddTeachChoiceButton` (L616); rows are rebuilt each time the confirm text loops back, so prices refresh
- `Assets/_Game/Scripts/Player/Progression/LearningPointSystem.cs` -- `TrySpendLP` returns false for a cost of 0
- `Assets/_Game/Prefabs/Player/Player.prefab` -- `DialogueSystem` references (L1038)
- `Assets/Tests/EditMode/GiveItemRulesTests.cs` -- pattern for building a `DialogueSystem` in a test

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Config/StatTrainingCurveSO.cs` -- new SO (`Game.Progression`): bands of `fromStat`, `lpPerPoint`, `goldPerPoint`; the highest `fromStat` at or below the stat applies, the first band also covers anything lower -- one type for default and overrides
- [x] `Scripts/Player/Progression/StatTraining.cs` -- new pure static quote: curve, base stat, points, cap → points sold, LP, gold, at-cap, valid -- single calculation
- [x] `ScriptableObjects/Config/ProgressionConfigSO.cs` -- reference the default curve
- [x] `ScriptableObjects/Dialogue/TeachChoiceDialogueNode.cs` -- add the optional curve override; fix the `statPoints`, `limitStat` and `goldCost` comments and tooltips
- [x] `Scripts/World/DialogueSystem.cs` -- add the progression config reference and one public cost query for skill and stat choices; use it in the shortfall and in `ApplyTeachChoice`; skip a spend of 0
- [x] `Scripts/UI/Dialogue/DialogueOptionFormat.cs`, `DialogueUI.cs` -- `CostLabel` takes the computed cost, adds the "only +N" part
- [x] `Scripts/Editor/TeachChoiceOptionDrawer.cs` -- show `goldCost` for skills only, the override for stats only; fix row counts
- [x] `Data/Config/` -- create `StatTrainingCurve_Default`, `StatTrainingCurve_Sandbox` (one band: 1 LP, 10 g); wire `ProgressionConfig`, `Player.prefab` and the 8 SandboxTrainer stat rows; set the unused `goldCost` of all stat rows to 0
- [x] `Assets/Tests/EditMode/` -- new `StatTrainingTests` (matrix, +5 = five +1, shipped curve and trainer data); rewrite `TrainerTransactionTests` against the real `DialogueSystem`; update `DialogueOptionFormatTests`
- [x] Docs -- `_bmad-output/balance.md` (curve, player baseline, out-of-scope list), `TEACHING.md`, `.claude/commands/NPC/teach-dialogue.md` (also drop its stale `lpCost` field), Blacksmith / Cook / SandboxTrainer / `Progression` / `UI/Dialogue` CLAUDE.md; resolve "Teach at-cap line unreachable" in `deferred-work.md`
- [x] `docs/Playtest/2026-12-14/` -- note 8 `done` with its `spec:` line, and its README row

**Acceptance Criteria:**
- Given the player trains Strength from 14 to 15 at the Blacksmith, when the list comes back, then the row's price has changed from 1 LP to 1 LP and 15 g.
- Given any teach row, when it is bought, then the LP and gold removed equal the price that was shown.
- Given a trainer should be cheaper for one stat, when its choice references another curve, then no code change is needed and other choices keep the default.

## Design Notes

Running totals from 10: 5 LP / 0 g at 15, 15 LP / 150 g at 25, 25 LP / 275 g at 30 (today 20 LP / 1,000 g), 45 LP / 525 g at 40, 105 LP / 1,325 g at 60, 185 LP / 2,525 g at 80. The level 25 / STR 80 example in `balance.md` has about 240 LP, so it still holds.

## Verification

**Commands:**
- `mcp__UnityMCP__refresh_unity`, then `read_console` -- expected: no compile errors
- `mcp__UnityMCP__run_tests` (EditMode) -- expected: all green, new tests listed. It saves the open scene: check first that `StartingTown` has no unsaved edits

**Manual checks:**
- Play: buy Strength across 15 at the Blacksmith and up to the cap; SandboxTrainer prices unchanged

## Review Notes (2026-12-15)

Three reviews (blind, edge cases, acceptance): no intent or spec change. Patched:
- A skill row whose `skillRequirements` aren't learned looked buyable and did nothing on click (SandboxTrainer's Expert rows): it is now unavailable and names the missing skill in red.
- `teachingType` alone decides skill or stat: a skill row with no skill no longer sells a stat point, a leftover skill on a stat row is ignored.
- Defense can't be sold; clearer errors for a missing config; inspector clamp and duplicate-band warning on curves; confirm / deny routing tests.

## Suggested Review Order

**Pricing (entry point)**

- The whole rule: each point in its own band, stopped at the cap.
  [`StatTraining.cs:48`](../../Assets/_Game/Scripts/Player/Progression/StatTraining.cs#L48)

- Band lookup; the last band is open-ended, order doesn't matter.
  [`StatTrainingCurveSO.cs:43`](../../Assets/_Game/ScriptableObjects/Config/StatTrainingCurveSO.cs#L43)

- The agreed default prices.
  [`StatTrainingCurve_Default.asset:15`](../../Assets/_Game/Data/Config/StatTrainingCurve_Default.asset#L15)

**One quote for label, check and payment**

- Chooses the override or the default curve, refuses bad data.
  [`DialogueSystem.cs:793`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L793)

- Everything is checked before anything is spent.
  [`DialogueSystem.cs:893`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L893)

- What the player can't meet, now including skill prerequisites.
  [`DialogueSystem.cs:833`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L833)

- Label from the same quote, with the "only +N" part.
  [`DialogueOptionFormat.cs:129`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs#L129)

- The row asks for the quote each time the list is built.
  [`DialogueUI.cs:617`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L617)

**Authoring**

- Per-choice override slot; the type decides what is sold.
  [`TeachChoiceDialogueNode.cs:43`](../../Assets/_Game/ScriptableObjects/Dialogue/TeachChoiceDialogueNode.cs#L43)

- Inspector rows per type: gold for skills, curve for stats.
  [`TeachChoiceOptionDrawer.cs:21`](../../Assets/_Game/Scripts/Editor/TeachChoiceOptionDrawer.cs#L21)

- Default curve reference.
  [`ProgressionConfigSO.cs:33`](../../Assets/_Game/ScriptableObjects/Config/ProgressionConfigSO.cs#L33)

**Peripherals**

- Pricing matrix and shipped data.
  [`StatTrainingTests.cs:60`](../../Assets/Tests/EditMode/StatTrainingTests.cs#L60)

- Real purchases through `DialogueSystem`.
  [`TrainerTransactionTests.cs:114`](../../Assets/Tests/EditMode/TrainerTransactionTests.cs#L114)

- Balance table and totals.
  [`balance.md:41`](../balance.md#L41)
