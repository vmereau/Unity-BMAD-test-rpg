---
title: 'NPC post-fight recovery: eat or drink back to health after a fight or a knockdown; food durations shown in real time'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: '3134a9bc'
context:
  - '{project-root}/Assets/_Game/Scripts/AI/COMBAT.md'
  - '{project-root}/Assets/_Game/Scripts/AI/KNOCKOUT.md'
  - '{project-root}/Assets/_Game/Scripts/StatusEffects/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPCs never regain health outside the knockout recovery, so a wounded NPC stays wounded until the region reloads
(playtest 2026-12-18 notes 004 / 005). Food item details and the HUD effect timer show game time, which players can't read.

**Approach:** After a fight ends, and when an NPC gets up from a knockdown, a humanoid NPC missing health consumes items
until the heal covers what it's missing. Potion NPCs drink potions the game gives them; everyone else eats their own ready
food first, then food the game gives. Eating plays a new Mixamo eat clip. Food item details and the HUD timer show the
game-time duration converted to real time; the food mechanics stay unchanged.

## Boundaries & Constraints

**Always:**
- Potion NPC = its `CombatStyleSO.drinkHealthThreshold > 0` (Trained / Expert). After a fight it drinks potions the game
  gives (`CombatConfigSO.recoveryPotion`) and **never touches its own potions**, which stay for combat.
- Food NPC: eats its own ready-to-eat food (`PotionItemSO`, not `IsDrunk`, `HealAmount > 0`, `IsReadyToEat` or kind `Meal`)
  one item at a time until the healing it has queued covers the missing HP. If it is still short, the game gives
  `recoveryFood` items, one per bite, until the heal is covered.
- A given item enters the NPC `InventorySystem` and is consumed through it (the same path as carried items).
- A potion heals at once, at the sip (the drink clip, `drinkHealTime`). Food heals over the item's `DurationMinutes` of
  game time on `GameClock` (a sleep or wait skip pays it out). With no clock, food heals at once. Recovery state isn't saved.
- Triggers: the brain leaves combat while the NPC is alive and conscious, and `RegainedConsciousness`. The first item
  comes `recoveryDelay` seconds later.
- Consuming waits while the NPC is in combat, asleep or in dialogue. Entering combat cancels the remaining sequence, and
  an item still in the clip before its heal moment is lost (like the combat drink). Death or disable clears everything,
  including food heals still pending.
- Display: real seconds = game seconds ÷ the `GameClock` rate. With no clock, show game time as today.

**Ask First:**
- Which Mixamo eat clip to download, before downloading anything (through Claude in Chrome; Valentin signs in to Mixamo).

**Never:**
- No recovery for monsters (no component on monster prefabs).
- No change to the food mechanics: `StatusEffectHost`, tick rate, durations, sleep payout and save stay as they are.
- No combat drinking changes (`EntityPotionDrinker` keeps its rules).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Guard after fight | Trained guard, 40/100 HP, 1 own potion | Given 2 potions (50 each), drinks both, own potion kept | N/A |
| Worker knocked down | Untrained, gets up at 30/100, carries 1 Bread (10) | Eats Bread, then is given food until queued ≥ 70 | N/A |
| Full health | Fight ends at max HP | Nothing consumed | N/A |
| Fight restarts mid-meal | Clip before the heal moment | Item lost, sequence stops, food heals already queued keep paying | N/A |
| Missing config | `recoveryFood` / `recoveryPotion` null | No gift of that kind; carried food still eaten | Warn once |

</frozen-after-approval>

## Code Map

- `Scripts/AI/EntityBrain.cs` -- `SetCombatState(false)`, `HandleRegainedConsciousness`, optional same-GO components (`_drinker`)
- `Scripts/AI/EntityPotionDrinker.cs` -- combat drink: the model for the clip timeline, interrupt and item consumption
- `ScriptableObjects/Config/CombatConfigSO.cs` + `Data/Config/CombatConfig.asset` -- drink timings; new recovery fields go here
- `ScriptableObjects/Items/PotionItemSO.cs` -- `ApplyHeal(EntityHealth)`, `IsDrunk`, `IsReadyToEat`, `Kind`, `DurationMinutes`
- `Scripts/StatusEffects/StatusEffectMath.cs` -- `PaidBy` (reuse for the NPC food heal), `FormatDuration` / `FormatRemaining`
- `Scripts/Core/Time/GameClock.cs` -- private `_rate`, `Active`
- `Scripts/UI/HUD/StatusEffectIconUI.cs`, `Scripts/UI/Inventory/ItemDetailFormatter.cs` -- where durations are shown
- `Scripts/Core/Animations/AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `HumanoidAnimationBridge.cs` -- `SetDrinking` pattern
- `Art/Characters/Humanoids/Controllers/Humanoid_Template.controller` -- UpperBody `Drink_State` to mirror
- `Prefabs/Entities/NPC_base Variant.prefab` -- gets the new component

## Tasks & Acceptance

**Execution:**
- [x] ~~Mixamo eat clip, `IsEating` / `Eat_State`, `SetEating`~~ -- dropped: Mixamo has no eating clip; food reuses the drink clip (Spec Change Log)
- [x] `CombatConfigSO` + asset -- header "Post-fight recovery": `recoveryPotion` (Item_Health_Potion), `recoveryFood` (Item_WorkersSandwich), `recoveryDelay` 2 s, `recoveryMaxItems` 8, `recoveryHealthMargin` 1 -- data
- [x] `Scripts/AI/RecoveryRules.cs` -- pure plan: missing HP, potion NPC or not, carried food → next item and whether it is given -- testable core
- [x] `Scripts/AI/EntityRecovery.cs` -- same-GO component: sequence, clip timeline, interrupts, food heal over time on `GameClock` (`StatusEffectMath.PaidBy`) -- runtime
- [x] `EntityBrain.cs` -- start recovery on leaving combat (alive, conscious) and on `RegainedConsciousness`; cancel on entering combat -- triggers
- [x] `NPC_base Variant.prefab` -- add `EntityRecovery` -- every humanoid NPC
- [x] `GameClock.cs` -- public `Rate`; `StatusEffectMath` -- real-time formatters taking the rate; `ItemDetailFormatter` + `StatusEffectIconUI` use them (the HUD repaints per shown second) -- display
- [x] `Tests/EditMode/RecoveryRulesTests.cs`; update `StatusEffectMathTests`, `ItemDetailFormatterTests` -- matrix rows + formats
- [x] `Scripts/AI/COMBAT.md` (new "Post-fight recovery" section), `KNOCKOUT.md`, `Controllers/CLAUDE.md`, `Scripts/AI/CLAUDE.md`, `StatusEffects/CLAUDE.md`; playtest notes 004 / 005 `status: done` -- docs

**Acceptance Criteria:**
- Given a wounded NPC that just won a fight in play, when 2 s pass, then it plays the eat or drink clip and its health rises.
- Given Bread (30 game min) in the item details, when shown, then the duration reads in real time (3 min 45 s at 180 min/day).
- Given a food effect on the HUD, when the player sleeps, then the effect still pays out and expires as before.

## Spec Change Log

- 2026-12-19 (implementation, human decision): Mixamo has no eating clip ("eating", "food", "bite", "snack", "sandwich",
  "chew", "hand to mouth" all empty; nearest was "Drinking — Male Drinking"). Valentin chose to reuse the potion drink
  clip for food. Amended: the eat-clip, `IsEating` and `SetEating` tasks dropped; food plays `IsDrinking` with
  `drinkHealTime` / `drinkDuration`. The frozen Approach line "Eating plays a new Mixamo eat clip" is superseded by this
  decision. KEEP: one clip path for both items, no new animator parameter.
- 2026-12-19 (review, specLoopIteration 1): three reviewers. Patched: (a) the item now leaves the inventory at the sip,
  not at the start: a clip cut before it takes nothing. This differs from the frozen "an item still in the clip before its
  heal moment is lost" and is pending Valentin's OK. Why: a warning flickering on and off (each one a `SetCombatState`
  edge) drained carried food or shop stock one item per cycle and reset the cap. (b) Self-start every
  `recoveryCheckInterval` for a wounded, free NPC no edge reports (a load restoring a fighter's health, a fleeing witness
  hit). (c) A landed hit or the NPC turning busy (dialogue, bed, chase) cuts the clip. (d) Ingredient drinks are not food.
  (e) Real-time rounding: halves round up, hours round up. (f) Static warn-once flags; `Begin` is silent at full health.
  (g) Stale HUD and clock docs. Deferred: a gift can split a full potion stack in the loot window (9 + 1).
- 2026-12-19 (Valentin's answers to the review's intent gaps): consuming at the sip is kept. Traders
  (`NPCEntity.RunsShop`, a topic leading to a shop node) never eat carried food: their inventory is their stock, so they
  get given food only. Tam: `NPCEntity.RecoveryConditions` = HiddenStash FedFood / FedMeal, so he stays hurt until his
  quest is done, then recovers like anyone. Hunting: no recovery while `MurderFight.IsHunting`, and a 30 s hold after
  a search for an enemy ends (`recoveryAfterSearchDelay`). KEEP: the gates live in data (`RecoveryConditions`, the shop
  topic), with no per-NPC code.

## Design Notes

The given items' kind follows the combat style, not wealth: there is no wealth or status data on NPCs. Potion NPCs keep their own
potions so the after-fight heal never disarms them for the next fight (decision 3c). Food covers the missing HP over time,
so an NPC that gets up at 30 % reaches full health a few real minutes later, not at once.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all green, no `error CS` in the console

**Manual checks (if no CLI):**
- StartingTown: knock out a worker and fight a guard; check the F3 / log lines for the eat / drink sequence and the health bar rising.

## Suggested Review Order

**Recovery triggers (the brain)**

- Entry point: a real combat edge starts or cuts recovery; one call each way.
  [`EntityBrain.cs:147`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L147)

- Getting up from a knockout starts it too (the knockout already left combat).
  [`EntityBrain.cs:2942`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2942)

- "Free to eat" gate: routine, no combat, not talking, not hunting a murderer.
  [`EntityBrain.cs:74`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L74)

- A search for an enemy holds items 30 s, so a kited hunter stays worn.
  [`EntityBrain.cs:1124`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1124)

**The recovery loop**

- Begin: refuses when down, gated by story facts, silent when unhurt.
  [`EntityRecovery.cs:125`](../../Assets/_Game/Scripts/AI/EntityRecovery.cs#L125)

- Update: cuts the clip when busy, waits for the delay / hold, else self-starts.
  [`EntityRecovery.cs:187`](../../Assets/_Game/Scripts/AI/EntityRecovery.cs#L187)

- Self-start covers wounds no edge reports (load restores, fleeing witnesses).
  [`EntityRecovery.cs:218`](../../Assets/_Game/Scripts/AI/EntityRecovery.cs#L218)

- Plans the next item; traders never eat their stock.
  [`EntityRecovery.cs:230`](../../Assets/_Game/Scripts/AI/EntityRecovery.cs#L230)

- The sip takes the item and heals; a cut clip takes nothing.
  [`EntityRecovery.cs:274`](../../Assets/_Game/Scripts/AI/EntityRecovery.cs#L274)

- Pure plan: potion NPC vs food NPC, margin, item cap.
  [`RecoveryRules.cs:34`](../../Assets/_Game/Scripts/AI/RecoveryRules.cs#L34)

**Data: who heals and with what**

- Trader detection from the shop topic; Tam's recovery conditions.
  [`NPCEntity.cs:99`](../../Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs#L99)

- What counts as NPC food (ready food or meals, never drinks).
  [`PotionItemSO.cs:87`](../../Assets/_Game/ScriptableObjects/Items/PotionItemSO.cs#L87)

- Given items, delay, cap, margin, check interval, search hold.
  [`CombatConfigSO.cs:105`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L105)

**Food timers shown in real time**

- Game minutes to real time at the clock rate; game time without a clock.
  [`StatusEffectMath.cs:144`](../../Assets/_Game/Scripts/StatusEffects/StatusEffectMath.cs#L144)

- HUD countdown, rounded up.
  [`StatusEffectMath.cs:116`](../../Assets/_Game/Scripts/StatusEffects/StatusEffectMath.cs#L116)

- Icon caches the shown value to avoid string churn.
  [`StatusEffectIconUI.cs:25`](../../Assets/_Game/Scripts/UI/HUD/StatusEffectIconUI.cs#L25)

- Tooltip durations take the clock rate.
  [`ItemDetailFormatter.cs:102`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs#L102)

- The clock exposes its rate.
  [`GameClock.cs:30`](../../Assets/_Game/Scripts/Core/Time/GameClock.cs#L30)

**Tests**

- Plan, food truth table, RunsShop.
  [`RecoveryRulesTests.cs`](../../Assets/Tests/EditMode/RecoveryRulesTests.cs)

- Real-time formatting and rounding.
  [`StatusEffectMathTests.cs`](../../Assets/Tests/EditMode/StatusEffectMathTests.cs)

