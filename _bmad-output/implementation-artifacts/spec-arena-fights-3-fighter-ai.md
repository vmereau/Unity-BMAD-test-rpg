---
title: 'Arena fights 3 — fighter AI'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: 'deef0dd1'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/fighters.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/brownfield.md'
  - '{project-root}/Assets/_Game/Scripts/AI/COMBAT.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPC fighters only differ by numbers: none kicks, none chains past three hits, and none reacts to a player who turtles, backs off or drinks. The ladder needs fighters that get harder by fighting better (SPEC-arena-fights CAP-4, `fighters.md`).

**Approach:** Three opt-in tools on `CombatStyleSO` (`[Header("Fighter tools")]`), driven by `EntityCombatTactics` and pure rules: kick a target whose guard has been up for a set time; with fists, chain the four-hit combo up to the cross punch; press (attack at once, skipping circling) a target who backs off or drinks. Fighting skill comes in three tiers, each a style asset (no tier enum in code): **Untrained**, **Trained**, **Expert**. The ladder uses them: worker and quarryman Untrained, Arena Fighter Trained, champion Expert; stats and combo length stay on each NPC's Entity SO. Potions stay the existing `EntityPotionDrinker` data.

## Boundaries & Constraints

**Always:** every tool off by default (`kickGuardTime` 0, press flags false), so the guard and bandit styles are unchanged. Values per fighter live in styles / Entity SOs, never in code. The target's state is read through a new `Game.Combat` interface (`IsGuarding`, `IsHealing`) that `PlayerCombat` implements — no player types in `Game.AI`. Backing off is measured from the target's positions (any target). The kick goes through `EntityBrain.TryKick` and its cooldown; a tactical swing still needs a token. Step 4 only with fists: an armed NPC stays capped at 3 (weapon overrides don't map `Attack_4`).

**Ask First:** changing the guard / bandit styles or any existing NPC; values of the tier styles after the playtest; touching `StartingTown.unity`; giving NPCs stamina.

**Never:** assigning tiers to the world's NPCs (a follow-up spec, after this one ships); a tier enum or tier checks in code; the arena flow, organiser or real fighter NPCs (stories 4, 6); the trainer (story 5); NPC kick or press outside a tactical fight; `Animator.speed`.

## I/O & Edge-Case Matrix

| Tier | Style asset | Behaviour |
|------|-------------|-----------|
| Untrained | `CombatStyle_Untrained` | Short circling, high aggression, block 0.1, no perfect block, no potion, no kick, no press — predictable |
| Trained | `CombatStyle_Trained` | Patient, block 0.5, some perfect blocks, drinks at 35 %, kicks a guard held 2 s (chance 0.5), no press |
| Expert | `CombatStyle_Expert` | Block 0.45, more perfect blocks, drinks at 40 %, kicks a guard held 1.5 s (chance 0.8), presses a target who backs off or drinks |

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Turtling player | Style `kickGuardTime` 1.5, player guard up ≥ 1.5 s, NPC's swing due | Kick instead of the combo, on `kickChance` | Kick refused (cooldown, no hitbox) → normal combo |
| Guard tapped | Guard up < `kickGuardTime`, or dropped in between | Normal combo; the held time restarts at 0 | — |
| No kick style | `kickGuardTime` 0 | Never kicks | — |
| Four hits, fists | `ComboHitsMax` 4, unarmed | Jab, hook, uppercut, cross; the cross is the finisher (stance × `_finisherStanceMultiplier`) | — |
| Four hits, armed | `ComboHitsMax` 4, weapon drawn | Clamped to 3 | — |
| Backing off | `pressRetreatingTarget`, target opening the distance ≥ `retreatSpeed` for ≥ `retreatTime` | Next decision: Attack (token, run in, swing), no circle time, no aggression roll, even beyond the ring | No token free → usual decision |
| Healing | `pressHealingTarget`, target drinking | Same as backing off | — |
| Press off | Flags false | Usual circle / approach | — |
| NPC drinks | Style threshold + potion in inventory | Existing back-off and drink | — |

</frozen-after-approval>

## Code Map

- `ScriptableObjects/.../CombatStyleSO.cs` (`Scripts/AI/`) -- new "Fighter tools" header
- `Scripts/AI/CombatTacticsRules.cs` -- press input in `Decide`; new pure `FighterRules` (kick wish, retreat measure)
- `Scripts/AI/EntityCombatTactics.cs` -- guard-held timer, retreat timer, `ShouldKick()` read by the brain
- `Scripts/AI/EntityBrain.cs` -- `HandleAttack`: kick via `TryKick` when tactics want it, else `ExecuteAttack`
- `Scripts/AI/EntityMeleeAttacker.cs`, `AttackComboPlan.cs` -- step cap 4 unarmed / 3 armed; `KickReady`
- `Scripts/Core/Animations/HumanoidAIAnimationDriver.cs` -- `MAX_COMBO_STEPS` 4
- `Scripts/Combat/ICombatTells.cs` (new), `PlayerCombat.cs` -- `IsGuarding` = blocking, `IsHealing` = drinking
- `Data/Entities/CombatStyles/` -- the three tier styles
- `Data/NPCs/SandboxFighter/`, `Scenes/Sandbox.unity` -- dev test fighter

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Combat/ICombatTells.cs`, `PlayerCombat.cs` -- the tell interface and its player side
- [x] `CombatStyleSO.cs` -- `kickGuardTime` (0 = never), `kickChance`, `pressRetreatingTarget`, `pressHealingTarget`, `retreatSpeed` (1.2 m/s), `retreatTime` (0.5 s)
- [x] `CombatTacticsRules.cs` -- `Press` input: Attack before the Approach / circle-time checks when ready and a token is free; `FighterRules.WantsKick`, `FighterRules.OpeningSpeed`
- [x] `EntityCombatTactics.cs` -- track guard-held and retreat time per target (reset on retarget / `End`), fill `Press`, expose `ShouldKick()`
- [x] `EntityBrain.cs` -- kick on the tactical swing when `ShouldKick()` and `TryKick()` succeeds
- [x] `AttackComboPlan.cs`, `EntityMeleeAttacker.cs`, `HumanoidAIAnimationDriver.cs` -- the 4 / 3 step cap; `KickReady` (config, hitbox, off cooldown)
- [x] `Data/Entities/CombatStyles/CombatStyle_{Untrained,Trained,Expert}.asset` -- the tier table's values (potions need one in the NPC's inventory; four hits need `ComboHitsMax` 4 on the Entity SO)
- [x] `Data/NPCs/SandboxFighter/` + `Sandbox.unity` -- dev NPC (copy of the Mark's setup, fists, `ComboHitsMax` 4, two health potions, Expert style), not story content
- [x] `Editor/Dev/FighterDevMenu.cs` -- set the Sandbox fighter's tier style (combo max 2 Untrained, 3 Trained, 4 Expert); make the selected NPC brawl the player
- [x] `Tests/EditMode/FighterAiTests.cs` -- matrix rules, step cap, tool defaults off, tell interface on `PlayerCombat`, the three tier styles match the table
- [x] Docs: `Scripts/AI/COMBAT.md` (fighter tools + tiers: which style is which tier, how to pick one for an NPC), `Data/NPCs/SandboxFighter/CLAUDE.md`, ladder mapping in `_bmad-output/specs/spec-arena-fights/fighters.md`

**Acceptance Criteria:**
- Given the Expert style and a player holding his guard, when the fighter's next swing comes, then he kicks, and the second kick knocks a blocking player down.
- Given the Expert style, when the player backs off or drinks a potion, then the fighter closes and swings within one decision interval plus the run-in.
- Given the Trained style, when the player backs off or drinks, then he keeps circling; when the player turtles, he kicks later and less often than the Expert.
- Given the Untrained style, when he fights, then he never kicks, never presses, never drinks, and blocks rarely.
- Given a guard or a bandit in StartingTown, when he fights, then he behaves as before (no tool set).

## Design Notes

Tiers are assets, not code, so an NPC can sit between tiers (a Trained guard with no potion) through his own style or inventory. Kick and press are decided at different moments on purpose: press changes *when* the swing happens (tactics decision), the kick only *what* it is (at the swing, so a guard dropped meanwhile gets the combo). Opening speed is the target's own flat displacement per second along the NPC → target direction, so the NPC's own back-off never counts as the player retreating.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all green, no `error CS` in the console

**Manual checks:**
- Sandbox: each tier against the player — turtle (kick), back off and drink (press), four-hit chain with fists; then the user plays all three tiers.

## Suggested Review Order

**Kick a held guard (entry point)**

- The brain swaps the combo for a kick on a tactical swing; a refused kick falls back.
  [`EntityBrain.cs:1021`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1021)

- Kick wish: style on, guard up now and held long enough, kick ready, one roll.
  [`EntityCombatTactics.cs:186`](../../Assets/_Game/Scripts/AI/EntityCombatTactics.cs#L186)
  [`FighterRules.cs:19`](../../Assets/_Game/Scripts/AI/FighterRules.cs#L19)

**Reading the target (review fix: sampled through the NPC's own swing)**

- Tells measured once per frame over real elapsed time; retreat latched until the next decision.
  [`EntityCombatTactics.cs:380`](../../Assets/_Game/Scripts/AI/EntityCombatTactics.cs#L380)

- Attacking keeps sampling, so a guard held or dropped during the combo counts.
  [`EntityBrain.cs:956`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L956)
  [`EntityCombatTactics.cs:199`](../../Assets/_Game/Scripts/AI/EntityCombatTactics.cs#L199)

- Opening speed: the target's own displacement only, never the NPC's back-off.
  [`FighterRules.cs:30`](../../Assets/_Game/Scripts/AI/FighterRules.cs#L30)

- Tells interface keeps Game.AI free of player types; the player's side.
  [`ICombatTells.cs:9`](../../Assets/_Game/Scripts/Combat/ICombatTells.cs#L9)
  [`PlayerCombat.cs:1072`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1072)
  [`EntityCombatTactics.cs:252`](../../Assets/_Game/Scripts/AI/EntityCombatTactics.cs#L252)

**Pressing**

- Press outranks circle time, aggression and distance, right after a held token.
  [`CombatTacticsRules.cs:87`](../../Assets/_Game/Scripts/AI/CombatTacticsRules.cs#L87)

- Press input from the style flags, the latched retreat and the live heal.
  [`EntityCombatTactics.cs:416`](../../Assets/_Game/Scripts/AI/EntityCombatTactics.cs#L416)
  [`FighterRules.cs:57`](../../Assets/_Game/Scripts/AI/FighterRules.cs#L57)

**Four hits with fists**

- Armed combos stay at 3: weapon overrides have no Attack_4.
  [`AttackComboPlan.cs:24`](../../Assets/_Game/Scripts/AI/AttackComboPlan.cs#L24)
  [`EntityMeleeAttacker.cs:225`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L225)

- The roll stays inside the cap (review fix), driver now plays four steps.
  [`EntityBrain.cs:2860`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2860)
  [`HumanoidAIAnimationDriver.cs:23`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs#L23)

**Tiers as data**

- New style fields, all off by default so guards and bandits are unchanged.
  [`CombatStyleSO.cs:89`](../../Assets/_Game/ScriptableObjects/Entities/CombatStyleSO.cs#L89)

- Expert tier asset (Untrained / Trained beside it).
  [`CombatStyle_Expert.asset:43`](../../Assets/_Game/Data/Entities/CombatStyles/CombatStyle_Expert.asset#L43)

- `KickReady` shared with `BeginKick` (review fix).
  [`EntityMeleeAttacker.cs:259`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L259)

**Peripherals**

- Dev menu: Sandbox fighter tier, selected NPC brawls the player.
  [`FighterDevMenu.cs:32`](../../Assets/_Game/Editor/Dev/FighterDevMenu.cs#L32)

- Tests: rules, press decision, step cap via BeginAttack, tier assets.
  [`FighterAiTests.cs:12`](../../Assets/Tests/EditMode/FighterAiTests.cs#L12)

- Docs: fighter tools and tiers.
  [`COMBAT.md:55`](../../Assets/_Game/Scripts/AI/COMBAT.md#L55)
