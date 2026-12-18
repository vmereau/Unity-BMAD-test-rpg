---
title: 'Arena fights 2 — fistfighting tiers and the fourth hit'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: '66295235'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/brownfield.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
  - '{project-root}/Assets/_Game/Scripts/Combat/PLAYER_COMBO.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Fists have nothing to learn: every punch costs 20 stamina and the combo stops at the uppercut (SPEC-arena-fights CAP-2). Quicker attacks are wanted but undesigned.

**Approach:** Two skills, Fistfighting Beginner and Expert, that make punches cheaper and stronger; Expert adds a fourth, clip-driven hit, Mixamo "Cross Punch" (right hand), the new finisher. Two quicker-attack variants are built behind config switches on a state speed parameter and compared in game; the user's verdict decides what ships.

## Boundaries & Constraints

**Always:** all values in `CombatConfigSO` `[Header("Fistfighting")]` (skill ids, per-tier stamina × and damage ×, Expert combo length, speed mode and speeds); pure rules for tier and speed; tiers touch the four punches only, never the kick or weapons. Tiers: Beginner `fistfighting_beginner` 10 LP, STR 15, stamina × 0.8, damage × 1.15; Expert `fistfighting_expert` 20 LP, STR 30, requires Beginner, stamina × 0.65, damage × 1.3, combo 4. Steps 1–3 keep their data (uppercut × 1.5 / × 2); cross punch × 2 damage / × 2.5 stance, right hand, `rootMotionScale` 1. Every unarmed step stays clip-driven. Speed via an `AttackSpeed` float on `Attack_1..4_State` (default 1), written only for unarmed attacks.

**Ask First:** a Blender fit of the cross punch (start-pose mismatch, travel); which speed variant ships, its values, and whether a tier grants it; any change to `Attack_1..3` clips or their transitions beyond the uppercut's new `ComboWindowOpen` and the `Attack_3 → Attack_4` transition; touching `StartingTown.unity`.

**Never:** NPC four-hit combo or decisions (story 3: the AI driver's `MaxComboSteps` stays 3); the trainer (story 5); writing `Animator.speed`; mapping the cross punch in weapon overrides (weapons never reach step 4).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| No tier | Punch, STR 10 | 20 stamina, (10 + 10) × step × | — |
| Beginner | Punch | 16 stamina, damage × 1.15; combo 3 | — |
| Expert | Fourth press in a chain | Cross punch plays, 13 stamina, (10 + STR) × 2 × 1.3, finisher hit-stop | — |
| Not Expert | Press during the uppercut's window | Ignored (max combo) as today | Info log |
| Weapon / kick | Any tier | Cost and damage unchanged | — |
| Speed Off | Any punch | `AttackSpeed` 1 | — |
| Speed Recovery | Unarmed punch | × `recoverySpeed` before `HitboxEnable` and after `HitboxDisable`, × 1 between | Reset to 1 on attack end / cancel |
| Speed Clip | Unarmed punch | Whole state × `clipSpeed` | Reset to 1 on attack end / cancel |
| Weapon drawn | Any speed mode | `AttackSpeed` 1 | — |

</frozen-after-approval>

## Code Map

- `ScriptableObjects/Config/CombatConfigSO.cs` -- Fistfighting header; fourth `unarmedAttacks` entry
- `Scripts/Combat/FistfightingRules.cs` (new) -- pure tier → stamina ×, damage ×, combo steps; speed mode + phase → speed
- `Scripts/Combat/PlayerCombat.cs` -- `IsMaxCombo` / `MeleeAttackStaminaCost` / `ComputeEffectiveDamage` read the tier; `Attack_4` trigger; `AttackSpeed` writes on enter / hit events / end
- `Scripts/Core/Animations/HumanoidAnimationBridge.cs`, `PlayerAnimationDriver` -- `Attack_4` hash and reset, `SetAttackSpeed`
- `Humanoid_Template.controller` -- `Attack_4_State`, `AttackSpeed` param
- `Art/.../Combat/Unarmed/cross punch.fbx`, `uppercut step.fbx` -- import and events
- `Data/Skills/Combat/`, `SkillCatalog.asset` -- the two tiers

## Tasks & Acceptance

**Execution:**
- [x] `cross punch.fbx` -- Humanoid own avatar, root rotation + Y baked (Original), XZ unbaked, trim to one cross; measure travel and start pose against `uppercut step`'s end; events `HitboxEnable("Unarmed")`, `HitboxDisable("Unarmed")`, `ComboWindowClose`; record in `Combat/CLAUDE.md`
- [x] `uppercut step.fbx` -- add `ComboWindowOpen` at its `HitboxDisable` (0.516)
- [x] `CombatConfigSO.cs` + `Data/Config` asset -- Fistfighting header, defaults above, cross punch entry (scripted step matched to the clip for later NPCs)
- [x] `FistfightingRules.cs` -- pure rules from the matrix
- [x] `PlayerCombat.cs`, bridge, driver, state manager -- tiered cost / damage / combo length, `Attack_4`, `AttackSpeed`
- [x] Controller -- `Attack_4_State` (cross punch, tag `Attack`, both SMBs index 4, Foot IK, speed param), `Attack_3 → Attack_4` (0.20 s, `Destination`), exits like `Attack_N`; speed param on `Attack_1..4`
- [x] `Skill_Fistfighting_Beginner/Expert.asset` (line "Combat", effect text with the numbers) + catalog
- [x] `Editor/Dev/` -- learn each tier; switch the speed mode (play mode)
- [x] `SandboxTrainer` teach choice -- both tiers after the kick (25 g + LP), as for every skill
- [x] `Tests/EditMode/FistfightingTests.cs` -- rules matrix, config defaults, every step clip-driven, controller state / transitions / param, clip events, skills in catalog
- [x] Play: measure press → each `HitboxEnable` and finisher → recovery for Off / Recovery / Clip, then the user plays all three
- [x] Docs: `PLAYER_COMBO.md`, `Combat/CLAUDE.md`, `Controllers/CLAUDE.md`, `Data/Skills/CLAUDE.md`

**Acceptance Criteria:**
- Given Expert and fists drawn, when the player chains four presses, then jab, hook, uppercut and cross punch play, each moving the player by its clip, and the cross punch is the finisher.
- Given each tier learned in turn, when the player punches, then the stamina spent and damage dealt match the matrix.
- Given a speed mode, when the player chains with fists and then with a sword, then only the unarmed chain changes pace and `AttackSpeed` reads 1 after every end path.

## Design Notes

The finisher follows `IsMaxCombo()`, so making the max tier-dependent moves the finisher hit-stop and stance rule to step 4 for Expert only. Speed phases ride the existing hit events; the parameter is shared by the two states of a crossfade, which is acceptable because both are then in wind-up or recovery.

**Measured in play (Sandbox, Expert, earliest four-press chain, 2026-12-18):**

| Mode | Hits land at (s) | Hit to hit (s) | Chain over (s) |
|---|---|---|---|
| Off | 0.30 / 0.93 / 1.50 / 2.16 | 0.64 / 0.57 / 0.66 | 3.36 |
| Recovery (×1.3 outside the strike) | 0.23 / 0.75 / 1.23 / 1.78 | 0.52 / 0.48 / 0.55 | 2.82 |
| Clip (×1.12) | 0.27 / 0.83 / 1.36 / 1.93 | 0.57 / 0.53 / 0.58 | 3.02 |

The cross lands 0.50 s after `Attack_4` starts (Off), fist 0.69 m ahead at head height (1.36 m). Clip travel is unchanged across modes (1.20–1.25 m over the chain). Uppercut → cross blend: both feet slide ≈ 11 cm sideways in 0.2 s with the body still (the cross stance sits 10 cm to the right of the uppercut's end); the hook → uppercut blend moves the feet 19–28 cm, though the body travels 8 cm there.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all green, no `error CS` in the console

**Manual checks:**
- Play: four-hit chain, foot slide in `Attack_3 → Attack_4`, the three speed modes timed and played.

## Suggested Review Order

**Tier rules (entry point)**

- Pure rules: tier, stamina / damage multipliers, combo length (capped at 4 states), punch speed per phase.
  [`FistfightingRules.cs:39`](../../Assets/_Game/Scripts/Combat/FistfightingRules.cs#L39)

- Combo length: Expert makes the cross the finisher; capped by entries and states.
  [`FistfightingRules.cs:76`](../../Assets/_Game/Scripts/Combat/FistfightingRules.cs#L76)

- All values as data under one header; Recovery shipped after the play test.
  [`CombatConfigSO.cs:283`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L283)

**PlayerCombat wiring**

- Finisher follows the tier through `IsMaxCombo`, fists only.
  [`PlayerCombat.cs:686`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L686)

- Step 4 fires `Attack_4` only with fists; weapons keep re-firing `Attack_3`.
  [`PlayerCombat.cs:670`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L670)

- Tier read from skills each time; Expert wins.
  [`PlayerCombat.cs:1313`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1313)

- Punch damage and stamina take the tier multiplier; kick and weapons untouched.
  [`PlayerCombat.cs:1563`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1563)
  [`PlayerCombat.cs:1592`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1592)

**Punch pace (AttackSpeed, never Animator.speed)**

- Speed written per phase: enter = wind-up, HitboxEnable = strike, HitboxDisable = recovery.
  [`PlayerCombat.cs:1317`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1317)
  [`PlayerCombat.cs:1296`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1296)

- Every end path resets it to 1 in `EndAttack`.
  [`PlayerCombat.cs:734`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L734)

- Animator write goes through state manager → driver → bridge.
  [`HumanoidAnimationBridge.cs:403`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs#L403)
  [`PlayerStateManager.cs:277`](../../Assets/_Game/Scripts/Player/PlayerStateManager.cs#L277)

**Animator and clips**

- `Attack_4_State`: cross punch, both SMBs index 4, speed param, `Attack_N` exits.
  [`Humanoid_Template.controller:4497`](../../Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller#L4497)

- Clip import, uppercut window and controller wiring are pinned by tests.
  [`FistfightingTests.cs:152`](../../Assets/Tests/EditMode/FistfightingTests.cs#L152)

**Peripherals**

- Config asset values (cross entry, tiers, Recovery).
  [`CombatConfig.asset:138`](../../Assets/_Game/Data/Config/CombatConfig.asset#L138)

- Dev menu: learn tiers, switch pace in play.
  [`FistfightingDevMenu.cs:27`](../../Assets/_Game/Editor/Dev/FistfightingDevMenu.cs#L27)

- Sandbox Trainer teaches both tiers.
  [`TeachChoice_SandboxTrainer_Train.asset:142`](../../Assets/_Game/Data/NPCs/SandboxTrainer/Teachings/Train/TeachChoice_SandboxTrainer_Train.asset#L142)
