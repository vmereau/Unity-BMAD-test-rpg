---
title: 'Hit-stop and camera impulse on melee hits involving the player'
type: 'feature'
created: '2026-12-04'
status: 'done'
baseline_commit: 'b7ae5241'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Melee hits have no weight: a sword landing, a hit taken and a block all read the same as a whiff, with no
pause in the bodies and no camera reaction.

**Approach:** On every melee hit the player is part of, freeze the attacker's and the victim's Animators (~50–100 ms,
`Animator.speed` ≈ 0) and their movement, and fire a Cinemachine Impulse. The player landing a hit is the strongest
freeze (finisher / stagger / kill / knockout stronger still), the player taking a hit and blocks (either direction)
get the bigger camera kick. Every duration and strength is in a config SO you can tune in play.

## Boundaries & Constraints

**Always:** Melee only. Triggers: the player lands a hit, the player takes a hit, a block or perfect block where the
player is the attacker or the defender. Freeze = Animator speed to the config value + player horizontal move × the
same factor + NPC agent velocity zeroed each frozen frame. A new freeze extends the running one to the max of the two
(never adds up). Scripted attack steps, the stall watchdog and the combo press buffer run on the frozen character's
clock (frozen time doesn't count). AI notifies through a typed `GameEventSO` channel. No magic numbers.

**Ask First:** Changing `Time.timeScale`, touching the perfect-parry follow-up (longer stop, slow-mo, ring sound).

**Never:** Hit-stop or impulse on NPC-vs-NPC hits, on arrows (player's or NPCs'), on dodged hits, or on executions.
No global slow-mo. No VFX. No Deoccluder / Decollider on the camera.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Player lands a hit | Sword step 1 `NotBlocked`, target survives | Both freeze `landedHit` s; small impulse | Body without `HitStopBody` → only the other freezes |
| Heavy landed hit | Finisher, stance reaction Stagger/KnockDown, kill or knockout | Freeze = max of the matching heavy durations; heavy impulse | N/A |
| Player takes a hit | NPC swing `NotBlocked` on the player | Both freeze `hitTaken` s; big impulse | N/A |
| Block / perfect block | Either side blocks / parries | Both freeze `block` / `perfectBlock` s; block impulse | N/A |
| NPC vs NPC | Guard hits bandit | Nothing | Event ignored |
| Arrow / dodge | Arrow hit, or `Dodged` | Nothing | N/A |
| Overlap | Freeze 0.04 s left, new 0.06 s request | Remaining = 0.06 | N/A |
| Disabled mid-freeze | Body disabled / killed while frozen | Animator speed restored | N/A |
| Step during freeze | Attack step 0.3 s long, 0.08 s freeze inside | Step ends 0.08 s later, same distance | N/A |
| Watchdog during freeze | 1.45 s since last event, 0.1 s freeze | No stall forced | N/A |

</frozen-after-approval>

## Code Map

- `Scripts/Combat/PlayerCombat.cs` -- `ResolveHit` (melee + arrows, `NotBlocked` / Blocked / PerfectBlock), watchdog `IsStalled(.., Time.time, ..)`, press buffer, `IsMaxCombo()`
- `Scripts/AI/EntityMeleeAttacker.cs` -- `HandleHit` (switch on `HitResult`); has `_onSfxRequested` precedent
- `Scripts/Player/PlayerAttackStep.cs`, `Scripts/AI/EntityAttackStep.cs` -- `_elapsed += Time.deltaTime`
- `Scripts/Player/ActionRootMotion.cs` -- reads `Animator.deltaPosition` (0 at speed 0: no change needed)
- `Scripts/Player/PlayerController.cs:243` -- `velocity = moveDir * speed + up * vertical` → `Move`
- `Scripts/Combat/IStanceTarget.cs` + `EntityStance`, `PlayerStance` -- `ApplyStanceDamage` returns void; `StanceMeter.Apply` returns `StanceReaction`
- `ScriptableObjects/Events/GameEventSO_SfxRequest.cs` -- struct + channel pattern (concrete channel in its own file)
- `Prefabs/Player/Player.prefab` (Animator on root, `Virtual Camera` child), `Prefabs/Entities/Entity_base.prefab` (Animator on `Character` / `CreatureVisual` child)

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Config/HitStopConfigSO.cs` + `Data/Config/HitStopConfig.asset` -- toggles (hit-stop, impulse), frozen Animator speed, durations (landed, finisher, stagger, kill, taken, block, perfect block, max clamp), impulse forces (landed, heavy landed, taken, block, perfect block) + impulse duration; tooltips
- [x] `Scripts/Combat/HitStopRules.cs` -- pure: `HitStopClock` (request = max-extend, `Tick(dt)` → local time advances × factor, ended-this-tick flag) and `Resolve(config values, role, kind, heavy flags)` → (duration, force)
- [x] `Assets/Tests/EditMode/HitStopRulesTests.cs` -- every matrix row that is pure: profiles, max-extend, clamp, local time, step/watchdog drift
- [x] `Scripts/Combat/CombatImpact.cs` + `ScriptableObjects/Events/GameEventSO_CombatImpact.cs` + `Data/Events/OnCombatImpact.asset` -- payload attacker GO, victim GO, kind (Hit/Block/PerfectBlock), heavy flags
- [x] `Scripts/Combat/HitStopBody.cs` -- on each character root, order −20: resolves its Animator, freezes / restores speed, zeroes its `NavMeshAgent` velocity while frozen, exposes `TimeFactor`, `LocalTime`, `IsFrozen`; restores in `OnDisable`
- [x] `Scripts/Combat/CombatImpactFeedback.cs` -- player root: subscribes `OnCombatImpact`, ignores events without the player, resolves the profile, freezes both bodies (`GetComponentInParent<HitStopBody>`), fires the impulse (`CinemachineImpulseSource`, attacker→victim direction)
- [x] `Scripts/Combat/PlayerCombat.cs` -- melee `ResolveHit` raises the impact (finisher / stance reaction / dead / knocked out flags); watchdog, tracker and press buffer use the body's `LocalTime`
- [x] `Scripts/AI/EntityMeleeAttacker.cs` -- `HandleHit` raises the impact for Hit / Block / PerfectBlock
- [x] `IStanceTarget`, `EntityStance`, `PlayerStance` -- `ApplyStanceDamage` returns the `StanceReaction` it caused
- [x] `PlayerAttackStep`, `EntityAttackStep`, `PlayerController`, `DodgeController` -- scale elapsed / horizontal move / turn / roll by `TimeFactor`
- [x] Prefabs -- Player: `HitStopBody`, `CombatImpactFeedback`, `CinemachineImpulseSource`, `CinemachineImpulseListener` on `Virtual Camera`, channel refs; `Entity_base`: `HitStopBody`, `EntityMeleeAttacker._onCombatImpact`; scene NPCs not from these prefabs wired too
- [x] Docs -- `Scripts/Combat/CLAUDE.md` (hit-stop section), `CAMERA.md` (impulse listener), `attack-pipeline.md` (clock rule), deferred-work entries closed

**Acceptance Criteria:**
- Given a sword combo on a guard, when each step lands, then both bodies visibly pause and the camera nudges; the third step pauses longer.
- Given a hit-stop inside a swing, when the swing ends, then the attack ends normally (no "Attack stalled" warning) and a buffered combo press still chains.
- Given the player running when hit, when the freeze plays, then the capsule does not slide.
- Given `HitStopConfig` edited in play, when the next hit lands, then the new values apply.
- Given the EditMode suite, when run, then all tests pass.

## Design Notes

`LocalTime` = scaled time minus frozen time: tracker / buffer timestamps compare on one clock, so a freeze never ages
a press or an attack. Hit-stop starts mid-frame (sweep in the Animator / physics step); bodies tick first next frame.
Impulse force is applied to the source's default velocity direction overridden per event: `GenerateImpulseWithVelocity
(dir × force)`, `dir` = horizontal attacker→victim (fallback down). NPC agent creep while frozen ≤ acceleration × dt² per
frame (velocity is re-zeroed every frame; the brain's `isStopped` / `speed` writes are untouched).

## Verification

**Commands:**
- Unity MCP `read_console` after compile -- expected: no errors
- Unity MCP `run_tests` (EditMode) -- expected: all pass

**Manual checks (if no CLI):**
- Play test checklist in the final summary (sword combo, unarmed, hit taken while running, block, parry, NPC brawl far off).

## Spec Change Log

- **Review loop 1 (2026-12-04)** — patches only, no spec loopback. Kick queued once per frame (strongest wins: the listener
  adds impulses, multi-target sweeps kicked ×N); local time = `Time.time` − frozen total (a disabled `HitStopBody` no longer
  stops the watchdog / buffer clock); player turn and dodge roll scaled by `TimeFactor` (boundary "player move × factor");
  drift tests now run in production order through `AttackStep.DisplacementBetween` and assert both sides (no stall / stall,
  kept / expired). Deferred: NPC brain facing, other scaled-time player timers, arrows, attack-speed stat.

## Suggested Review Order

**Feedback entry point**

- Player-side listener: filters NPC-vs-NPC, resolves the profile, freezes both bodies.
  [`CombatImpactFeedback.cs:48`](../../Assets/_Game/Scripts/Combat/CombatImpactFeedback.cs#L48)

- One camera kick per frame — impulses add up on the listener.
  [`CombatImpactFeedback.cs:63`](../../Assets/_Game/Scripts/Combat/CombatImpactFeedback.cs#L63)

- Profile rules: blocks either way, heavy landed hit = longest matching duration.
  [`HitStopRules.cs:37`](../../Assets/_Game/Scripts/Combat/HitStopRules.cs#L37)

**Freezing a body**

- Animator speed captured / frozen; longer request wins, never adds.
  [`HitStopBody.cs:49`](../../Assets/_Game/Scripts/Combat/HitStopBody.cs#L49)

- Release on end or disable; agent velocity re-zeroed each frozen frame.
  [`HitStopBody.cs:65`](../../Assets/_Game/Scripts/Combat/HitStopBody.cs#L65)

- Frozen-time total, so local time survives a disabled component.
  [`HitStopRules.cs:104`](../../Assets/_Game/Scripts/Combat/HitStopRules.cs#L104)

**Raising contacts**

- Player melee: finisher / stagger / kill-or-knockout flags after damage and stance.
  [`PlayerCombat.cs:807`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L807)

- Channel raise; Dodged and arrows raise nothing.
  [`PlayerCombat.cs:824`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L824)

- AI raise for every contact; the listener drops NPC vs NPC.
  [`EntityMeleeAttacker.cs:326`](../../Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs#L326)

- Stance damage now reports the reaction it started (stagger flag).
  [`IStanceTarget.cs:13`](../../Assets/_Game/Scripts/Combat/IStanceTarget.cs#L13)

**Drift fixes (attack timing on the frozen clock)**

- Watchdog / tracker / buffer read the attack clock, not `Time.time`.
  [`PlayerCombat.cs:539`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L539)

- Scripted steps pause with the swing.
  [`PlayerAttackStep.cs:63`](../../Assets/_Game/Scripts/Player/PlayerAttackStep.cs#L63)
  [`EntityAttackStep.cs:83`](../../Assets/_Game/Scripts/AI/EntityAttackStep.cs#L83)

- Walk, turn and dodge roll pause with the frozen pose; gravity keeps running.
  [`PlayerController.cs:168`](../../Assets/_Game/Scripts/Player/PlayerController.cs#L168)
  [`DodgeController.cs:112`](../../Assets/_Game/Scripts/Combat/DodgeController.cs#L112)

**Wiring and tuning**

- All durations, forces and A/B switches.
  [`HitStopConfigSO.cs:21`](../../Assets/_Game/ScriptableObjects/Config/HitStopConfigSO.cs#L21)

- Impulse listener, world-space (`UseCameraSpace` off).
  [`Player.prefab:2257`](../../Assets/_Game/Prefabs/Player/Player.prefab#L2257)

- NPC melee raise wired on the humanoid variant (spider too).
  [`NPC_base Variant.prefab:573`](../../Assets/_Game/Prefabs/Entities/Humanoids/NPC_base%20Variant.prefab#L573)

**Tests**

- Step during freeze: same distance, ends later by the freeze.
  [`HitStopRulesTests.cs:261`](../../Assets/Tests/EditMode/HitStopRulesTests.cs#L261)

- Watchdog ignores the freeze but still fires on a real stall.
  [`HitStopRulesTests.cs:272`](../../Assets/Tests/EditMode/HitStopRulesTests.cs#L272)

