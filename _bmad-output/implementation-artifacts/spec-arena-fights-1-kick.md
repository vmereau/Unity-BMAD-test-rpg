---
title: 'Arena fights 1 — the kick'
type: 'feature'
created: '2026-12-17'
status: 'done'
baseline_commit: 'a56a4ada'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/brownfield.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
  - '{project-root}/Assets/_Game/Scripts/Combat/PLAYER_COMBO.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Fist combat has no answer to an opponent who keeps blocking: a blocked punch costs his stance little and never knocks down, and nothing can be learned (SPEC-arena-fights CAP-1).

**Approach:** A one-tier `Kick` skill. Learned, **Q** plays the Mixamo "Male Thrust Kick With The Rear Foot" as a standalone full-body attack in any drawn mode (fists, any weapon, the bow), from the shared attack pipeline. A kick that lands **or meets a regular block** deals full stance damage that can knock down; the same attack is callable by NPCs. Every value is data in `CombatConfigSO`.

## Boundaries & Constraints

**Always:** kick values live in `CombatConfigSO` `[Header("Kick")]` (skill id, stamina cost, damage ×, stance damage, stamina drain on the player, step); nothing fighter-specific in code. Hit windows from clip events + `SMB_AttackState` / `SMB_EntityAttackState` on the kick state; every end path closes the foot hitbox. Attack timers on `AttackClock` / `HitStopBody.TimeFactor`. Player and NPC hit resolution share one pure rule. Input edits in both `InputSystem_Actions.inputactions` and the `.cs` embedded JSON.

**Ask First:** changing a shipped clip, state or transition of the unarmed combo; a perfect-block exception for kicks; Meshy generation; touching `StartingTown.unity`.

**Never:** NPC kick decisions (story 3), fistfighting tiers / fourth hit (story 2), the trainer (story 5); kicking while sheathed, airborne, swimming, blocking or mid-swing before recovery; writing `Animator.speed`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Unlearned | Q, drawn, skill not learned | Nothing happens, no stamina spent | Info log only |
| Not enough stamina | Q, learned, stamina < cost | No kick | Warn log, like a punch |
| Kick lands | Target not guarding | Health = (`unarmedDamage` + STR) × `kickDamageMultiplier`; stance `kickStanceDamage` (+ STR × `stancePerStrength`), `canKnockDown` true | — |
| Regular block | NPC guard raised, full stance 100 / threshold 0.5 | No health damage; **full** stance damage with knockdown (60 → stagger, guard down; a second kick at ≤ 40 → knockdown) | — |
| Perfect block | Parry window / NPC roll | Parried like any blow: kicker takes parry stance damage, blocker none | — |
| Dodge | Target rolling | Nothing | — |
| NPC kick on player | Landed or regular block | Player stance: full `kickStanceDamage`, knockdown allowed; stamina −`kickStaminaDrain` (block cost still paid) | Clamped at 0 |
| Bow aiming | Q while aiming | Aim stops, kick plays | — |
| Combo recovery | Q after a finisher's `ComboWindowClose` | Swing cancelled, kick starts | Outgoing exit can't end the kick |

</frozen-after-approval>

## Code Map

- `ScriptableObjects/Config/CombatConfigSO.cs` -- kick header; `ResolveAttackStep` returns the kick step for the kick index whatever the weapon
- `Scripts/Combat/KickRules.cs` (new) -- pure `HitResult` → health? / stance amount / knockdown / stamina drain
- `Scripts/Combat/PlayerCombat.cs` -- `TryKick` (gates, stamina, recovery cancel), foot hitbox select, kick damage in `OnWeaponHit` / `ResolveHit`
- `Scripts/Player/PlayerStateManager.cs` + `PlayerAnimationDriver` / `HumanoidAnimationBridge` -- `Kick` trigger, cleared with the attack triggers
- `Scripts/AI/EntityMeleeAttacker.cs` -- `BeginKick(damage, target)`, kick resolution in `HandleHit` (stamina on a target's `StaminaSystem`)
- `Scripts/Core/Animations/AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs` -- `TriggerKick()`
- `Humanoid_Template.controller` -- `Kick_State`, Base, tag `Attack`, both SMBs (index = kick)
- `Prefabs/Player/Player.prefab`, `Prefabs/Entities/Humanoids/NPC_base Variant.prefab` -- foot `WeaponHitbox` (`Kick` id for NPCs)

## Tasks & Acceptance

**Execution:**
- [x] `Art/.../Combat/Unarmed/thrust kick.fbx` -- import Humanoid (own avatar), root rotation + Y baked (Original), XZ unbaked; trim; events `HitboxEnable("Kick")`, `HitboxDisable("Kick")`, `ComboWindowClose`; record timings + measured travel in the folder CLAUDE.md -- clip-driven like the unarmed combo
- [x] `CombatConfigSO.cs` + `Data/Config` asset -- kick header and defaults (cost 35, damage × 1, stance 60, drain 30, step with `rootMotionScale` 1 and scripted values matched to the clip for NPCs), `KICK_ATTACK_INDEX` constant
- [x] `Scripts/Combat/KickRules.cs` -- pure rule from the matrix
- [x] Input `Kick` action bound to Q in both files
- [x] `PlayerCombat.cs` / state manager / driver / bridge -- the player kick; Q unlearned = no-op; kick ignores further attack presses until its recovery
- [x] `EntityMeleeAttacker.cs`, AI drivers -- the NPC kick tool
- [x] Controller, `Player.prefab`, `NPC_base Variant.prefab` -- state, transitions (block / recovery cancels like `Attack_N`), foot hitboxes
- [x] `Data/Skills/Combat/Skill_Kick.asset` (`kick`, 10 LP, line "Combat") + `SkillCatalog.asset`
- [x] `Editor/Dev/` -- menu items: learn the kick; make the selected NPC kick its target (play mode)
- [x] `Tests/EditMode/KickTests.cs` -- `KickRules` matrix, config defaults, controller state + SMBs + transitions, prefab hitboxes, input binding, skill in catalog
- [x] Folder docs: `PLAYER_COMBO.md`, `Scripts/AI/COMBAT.md`, `Controllers/CLAUDE.md`, `Data/Skills/CLAUDE.md`, `Assets/_Game/CLAUDE.md` (Q)

**Acceptance Criteria:**
- Given the kick learned and fists, a sword or a bow drawn, when Q is pressed in combat, then the kick clip plays once, stamina drops by the cost, and the player moves by the clip.
- Given an ordinary NPC blocking in a brawl, when the player kicks him twice, then the first kick staggers him and the second knocks him down.
- Given the dev "NPC kicks" command, when the kick hits the player, then his stance and stamina drop as in the matrix.
- Given any interruption (dodge, block, stagger, equip, load), when the kick is cut, then the foot hitbox is closed and `IsAttacking` is false.

## Design Notes

The target cannot tell a kick from a punch (`TryReceiveHit(attacker)`), so the attacker decides: on `Blocked` the kick calls `ApplyStanceDamage(full, true)` instead of `ApplyBlockedStanceDamage`. NPC kick health damage = `Entity.AttackDamage` × `kickDamageMultiplier`. Weapon overrides don't map the kick clip, so it plays with the weapon in hand.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all green, no `error CS` in the console

**Manual checks:**
- Play mode: learn via dev menu, kick a guarding NPC (stagger then knockdown), dev NPC kick on the player, kick with sword and bow.

## Spec Change Log

- **2026-12-18 — kick cooldown (Valentin, after the review).** Added `CombatConfigSO.kickCooldown` (3 s, from the start of
  a kick; player on `AttackClock`, NPCs on `Time.time` in `EntityMeleeAttacker.BeginKick`) and the pure
  `KickRules.CooldownRemaining`. New matrix row: Q on cooldown → no kick, no stamina spent, info log. Exposed
  `PlayerCombat.KickCooldownRemaining` for the HUD icon, which is its own spec (`spec-hud-kick-cooldown-icon`). Known
  consequence: with 3 s, Q in the kick's own recovery (~1.4 s) is always on cooldown. KEEP: everything else in this spec.

## Suggested Review Order

**Player kick**

- Entry point: Q gates (skill, CanAttack, recovery-only cancel, stamina), then the Kick trigger.
  [`PlayerCombat.cs:368`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L368)

- The guard break: a regular block takes the full stance, knockdown included.
  [`PlayerCombat.cs:949`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L949)

- Kick damage and stance, the same in every mode.
  [`PlayerCombat.cs:915`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L915)

- The foot window opens instead of the weapon's while kicking.
  [`PlayerCombat.cs:1290`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1290)

- Foot hitbox bound once, independent of equipment rebinding.
  [`PlayerCombat.cs:241`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L241)

- Attack presses dropped until the kick's recovery; `_isKick` cleared on every end path.
  [`PlayerCombat.cs:602`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L602)
  [`PlayerCombat.cs:728`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L728)

- NPC guards read a bow-drawn kick as a melee threat.
  [`PlayerCombat.cs:1060`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1060)

**Shared rule and data**

- One pure rule by hit result for both attackers.
  [`KickRules.cs:41`](../../Assets/_Game/Scripts/Combat/KickRules.cs#L41)

- Kick index resolves the kick step whatever the weapon.
  [`CombatConfigSO.cs:230`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L230)
  [`CombatConfigSO.cs:256`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L256)

- Cooldown: pure rule, read by the player gate and the HUD.
  [`PlayerCombat.cs:1057`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1057)

- Outside stamina loss that never fails (the kick's drain on the player).
  [`StaminaSystem.cs:110`](../../Assets/_Game/Scripts/Combat/StaminaSystem.cs#L110)

**NPC kick tool**

- Brain entry: when a kick is allowed; the decision stays with the caller.
  [`EntityBrain.cs:2821`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2821)

- Starts the kick; warns once when the entity can't kick.
  [`EntityMeleeAttacker.cs:234`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L234)

- Weapon clips' empty-id events never open the foot (review fix).
  [`EntityMeleeAttacker.cs:321`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L321)

- Kick contact: KickRules, full stance, stamina drain; parries take the usual branch.
  [`EntityMeleeAttacker.cs:374`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L374)
  [`EntityMeleeAttacker.cs:415`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L415)

**Animation plumbing**

- AI driver plays the kick; the bridge clears a latched Kick trigger.
  [`HumanoidAIAnimationDriver.cs:159`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs#L159)
  [`HumanoidAnimationBridge.cs:439`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs#L439)

- Q action in the embedded JSON (mirrored in the .inputactions file).
  [`InputSystem_Actions.cs:375`](../../Assets/_Game/InputSystem_Actions.cs#L375)

**Peripherals**

- Dev commands: learn the kick, selected NPC kicks.
  [`KickDevMenu.cs:22`](../../Assets/_Game/Editor/Dev/KickDevMenu.cs#L22)

- Tests: rule matrix, config, drain, clip events, controller state + exits, prefabs, input, skill.
  [`KickTests.cs:18`](../../Assets/Tests/EditMode/KickTests.cs#L18)
