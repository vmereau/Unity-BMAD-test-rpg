# CLAUDE.md — Assets/_Game/Scripts/Core/Animations

> Loaded when Claude accesses files in this folder. Covers the AI animation polymorphism
> hierarchy and the Brain → Driver → Bridge contract. Animator-controller authoring (SMBs, combo
> transitions, layers): `Art/Characters/Humanoids/Controllers/CLAUDE.md` and
> `.claude/rules/attack-pipeline.md`.

---

## Architecture

```
EntityBrain ─┐                                       ┌─ MonsterAnimationBridge   (pure parameter writes)
             ├─→ AIAnimationDriver ─┬─ MonsterAnimationDriver  ───→ ┤
EntityHealth ┘                      │                              └─ Animator (monster controller)
                                    │
                                    └─ HumanoidAIAnimationDriver ─→ HumanoidAnimationBridge (pure parameter writes)
                                                                                   │
                                                                                   └─→ Animator (Humanoid_Template)
```

`AIAnimationDriver` is the polymorphic seam. `EntityBrain` and `EntityHealth` serialize a
`[SerializeField] AIAnimationDriver _animationDriver` — Unity does not serialize C# interface
fields, so the seam is an abstract MonoBehaviour.

**The Player does NOT flow through this hierarchy.** Player uses
`PlayerAnimationDriver → HumanoidAnimationBridge` directly because the Player is not AI-driven.
Do not put the Player on `AIAnimationDriver`.

---

## Bridge vs Driver

| Layer | Responsibility |
|-------|----------------|
| **Bridge** (`MonsterAnimationBridge`, `HumanoidAnimationBridge`) | Pure animator-parameter wrapper. One method per animator parameter. No lifecycle, no smoothing, no SO logic. |
| **Driver** (`MonsterAnimationDriver`, `HumanoidAIAnimationDriver`, `PlayerAnimationDriver`) | Owns lifecycle (ragdoll, AnimatorOverride application, death-component-disable), smoothing, velocity → animator-parameter math. Calls into the bridge. |

Symmetric on both sides: bridge + driver.

---

## Rules

- **AI code never references concrete bridge or driver types.** `EntityBrain`, `EntityHealth`,
  `SMB_DeathState` must reference `AIAnimationDriver` only. Concrete bindings happen in the
  prefab inspector.
- **One Animator per entity, owned by its matching bridge.** The monster bridge owns the
  monster controller's Animator; the humanoid bridge owns `Humanoid_Template`'s Animator.
  Never write to an Animator from outside its bridge.
- **`MonsterAnimationDriver` script GUID is `bc1ff05bbb035a34cb7a7f54f833aa88`** — monster
  prefabs reference it. Do not regenerate the `.meta` or every monster prefab loses its driver reference;
  a rename moves file + `.meta` in lockstep.
- **`HumanoidAIAnimationDriver._runSpeed` must match the variant's `Entity.EngageSpeed`** —
  the 2D blend tree normalizes against `_runSpeed`. If a humanoid type uses
  `EngageSpeed = 6` but the driver's `_runSpeed` stays `4`, the blend tree saturates at 1.0
  before the agent reaches full speed.
- **`Bolt(speed)`**: a run from a standstill, now. The default is `DriveSpeed`; the monster driver skips its speed smoothing and cross-fades to `Run` in 0.08 s, out of any rest clip.
- **Combo seam:** `AIAnimationDriver.MaxComboSteps` (default 1) + `TriggerComboStep(int step)`
  (steps 2..Max; step 1 is `TriggerAttack`). `MonsterAnimationDriver` inherits 1 / no-op.
  `HumanoidAIAnimationDriver`: `MaxComboSteps = 4` (step 4 = the cross punch, fists only: `EntityMeleeAttacker` caps an
  armed combo at `AttackComboPlan.ARMED_MAX_STEPS` 3); `TriggerAttack` calls
  `HumanoidAnimationBridge.ResetAttackTriggers()` then sets `Attack_1` (a stale `Attack_2/3` would
  otherwise auto-chain the next attack); `TriggerComboStep(2..4)` sets `Attack_2..Attack_4`.
  `CancelAttack()` (called by `EntityMeleeAttacker.EndAttack`) resets the attack triggers — an
  `Attack_1` set before the Base Layer took it (disengage during the `IsInCombat`
  blend) would otherwise fire as a damage-less punch on the next combat entry. Monster: resets `Attack`.
- **`HitCutsWindUp`** (monsters true, humanoids false; spec-monster-bite-tells): `EntityHealth` calls `EntityMeleeAttacker.CancelWindUp()` with the
  hit reaction. Needed because the attack clip plays on under the 0.25 s blend into `GetHit` and would still open its hit window.
- **`SetWarning(bool)` is a held bool, not a trigger** (the telegraph holds for the warning timer):
  `MonsterAnimationDriver.SetWarning` → `MonsterAnimationBridge` `IsWarning` bool; `HumanoidAIAnimationDriver.SetWarning`
  is an empty no-op — the humanoid warning pose comes from `SetInCombat(true)`.
- **`DriveSpeed(float metresPerSecond)`** (spec-ox-livestock): walk speed for an entity without a NavMeshAgent. Base no-op; the monster driver's
  `DriveLocomotion` goes through it.
- **`MonsterAnimationDriver._animatorOverride`** (optional): the prefab's own clips, used instead of the `Entity`'s.
- **Monster rest (spec-wolf-pair-meadow):** `SetResting(bool resting, bool instant)` → `MonsterAnimationBridge` `IsResting`
  bool; `EntityBase.controller` Idle → `LieDown` (`GoToRest`) → `Resting` (loop) → `GetUp` (`GoBackUp`, on `IsResting`
  false, from `LieDown` too) → Idle. `instant` `Play`s `Resting` at a random time. Returns false when the controller has
  no `Base Layer.Resting` state (humanoid default: false), or when the override leaves one of the three rest slots unmapped
  (the controller's originals are the wolf's clips). **`Dead` plays the `Death` clip held at its last frame** (motion time
  `DeadTime` = 0.999): a monster without a ragdoll (wolf) keeps its death pose, even one that died culled out of view (an
  empty `Dead` writes nothing, so a culled body stayed standing). `HoldDeathPose` jumps a restored corpse there.
- **Stance seam:** `TriggerStagger(int variant)` / `TriggerKnockDown()` default to `TriggerGetHit()` (monsters: GetHit
  fallback); `ClearStanceReaction()` default no-op. Humanoid → `HumanoidAnimationBridge.PlayStagger` / `PlayKnockDown` /
  `ResetStanceTriggers`. Like `ResetAttackTriggers`, these bridge methods write several parameters on purpose: one hit
  sets `GetHit` then `Stagger` in the same frame, and the pending `GetHit` must be cleared in the same write or it cuts
  the stagger clip.
- **UpperBody layer weight: drivers step it, the bridge reads tags.** `HumanoidAnimationBridge` exposes
  `IsBaseFullBody` / `IsUpperBodyAction` (destination-state tags, `Controllers/CLAUDE.md`) and `SetUpperBodyWeight`;
  `PlayerAnimationDriver` and `HumanoidAIAnimationDriver` each call `UpperBodyWeight.Target` + `Step` in `Update` with
  their own `IsInCombat` (NPC: cached in `SetInCombat`). Same rule for Player and NPCs — never write the weight elsewhere.
  Same `Update` steps the `CombatLocomotion` float (`SetCombatLocomotion`, Base free / combat locomotion). The archetype's
  `fullBodyCombatLocomotion` reaches the drivers through `HumanoidAnimationBridge.FullBodyCombatLocomotion`, written every
  frame by `HandPoseDriver` (the one component that reads `EquipmentVisuals`); `IsFullBodyCombatLocomotion` adds "Base heads
  into `LockOn Locomotion`" (state name, not a tag). Without a `HandPoseDriver` the flag stays false (carry pose as before).
  `HumanoidAnimationBridge.TriggerGetHit` is skipped while `IsBaseFullBody` (GetHit has no clip and must not latch).
- **Talking gestures (spec-dialogue-talking-gestures, NPCs only).** `EntityBrain.PushSpeaking` → `SetSpeaking(speaking,
  toPlayer)` every frame → `HumanoidAIAnimationDriver` ticks a `DialogueGesturePlayer`, which polls `DialogueStage` and
  asks the pure `DialogueGestureRules.Next` (Wait / Keep / Start / Release). No started / ended event: whatever clears the
  line releases the gesture, and a state left alone ends by itself.
  - Same mood while one plays → it continues (fast skipping never restarts it), unless it has under `minTimeLeft` 1 s left:
    the line then gets its own as it ends. One gesture per line, even a long one.
  - Waits for the Base blend and the turn to the player (`facingAngle` 35°, at most 0.5 s), then picks with
    `DialogueGestureSetSO.Pick`: never the last one again, never one that reaches into a counter (`lowReach` vs the room in
    the 0.35 m band under `counterHeight` 1.05 m) or a wall (`reach` vs the band above it); none left = idle. The probe looks
    **toward the player**, not along the forward (the body may still be turning), and skips the NPC's own ragdoll bones.
  - **A hit must call `Interrupt()`** (`TriggerGetHit`): a passive NPC keeps talking when struck and GetHit has no full-body
    state, so nothing else would stop the gesture. A fight leaves through the state's own `IsInCombat` transition.
  - The gesture's weight fades with the set's `blendTime` (0.3 s), not `_upperBodyBlendTime`, until the weight is back at 0.
- **Turn in place (spec-dialogue-turn-in-place, spec-npc-turn-in-place-outside-dialogue, NPCs only).** Every turn of a standing
  NPC out of combat goes through `EntityBrain.TurnTo` / `TurnToTarget`, which asks `AIAnimationDriver.TryTurnInPlace(angle,
  tracking, out yaw)` every frame → `TurnInPlacePlayer` (pure `TurnInPlaceRules`, data `TurnInPlaceSetSO`, serialized on the
  driver of `NPC_base Variant`). **The clip leads:** the brain rotates the root by the returned `yaw` and by nothing else, or
  the planted foot slides. False (monsters, states missing, in combat) = the root rotates at the speed the call site gives.
  - **Fixed goal** (post facing, talk, toll, scold): steps from `minAngle` (10°). **`tracking`** (suspicious, watching, keeping
    watch, pickpocket glare, woken sleeper): stands still up to `trackAngle` (30°; 10° while the
    player talks to it), or it would shuffle without a stop.
  - `TurnTo` remembers the **thing faced** (spot or target transform, not the brain state): another one calls `EndTurn`, so
    a talk closed mid-turn turns back at once, and Suspicious → Watching → talk keeps one turn going.
  - **A stopped NavMeshAgent still coasts ~0.15 s and rotates the root along that drift**: the turn ended up to 11° past its
    goal. `StopCoasting` zeroes the velocity under 0.2 m/s while a clip plays (`IsTurning`), and only then: a standing NPC must
    still give way when others push it. No turn at all on an off-mesh link (`NpcDoorUser` moves and turns the root), except waiting
    at a ladder (`NpcLadderUser.IsQueueing`).
  - Kept plain on purpose: combat (`FaceTarget`), looting (the pick-up clip holds Base: a request would never turn it), search.
  - Polled like the gestures: a turn lives while it is asked for; `Tick` blends it out once two frames pass without a request
    (one can be missed when the brain changes state; the two `Update` orders are not fixed).
  - Starts only from settled Base locomotion and under `maxWalkSpeed` (an NPC pushed around waits 1 s at most). The angle is
    fixed at the start and never exceeds the clip's own (`Reach`); a rest above the start angle starts another turn.
  - **A reaction must call `Cut()` before its trigger** (stagger, knockdown, unconscious, death: done in the driver). AnyState
    can't interrupt a `CrossFade` started from code: the reaction waited up to 0.2 s for the blend to end.
  - The root uses the clip time the Animator is **about to** show (`NextTime`): it evaluates after `Update`.
  - The turn states have **no tag** on purpose: `FullBody` would drop the torch arm and block the gestures.
- **Activities (spec-npc-activities-seats).** `HumanoidAnimationBridge.PlayActivity(stateHash, crossfade)` crossfades
  into a Base `Activity_*` state (only when Base is heading into `LockOn Locomotion` or another activity: a reaction or an
  attack is never cut) and sets `InActivity`. The activity just let go counts too: a time skip stops one and asks for the
  next in one frame, before the Animator can leave it. `StopActivity()` clears it (the state's own transition goes back to
  locomotion); false = the state is missing. NPCs reach it through `AIAnimationDriver.SetActivity(hash, blend)` (0 =
  stop; base no-op for monsters) / `IsInActivity`; the player through `PlayerAnimationDriver` while
  `PlayerStateManager.IsSeated`. Activity states are `FullBody`, so the UpperBody weight falls to 0 and the hand layers
  relax. **`CutTurn()` also drops the activity blend** (`DropActivityBlend`): the same AnyState-vs-code-CrossFade rule as
  the turn clips. A held tool asks for its grip each frame with `HandPoseDriver.RequestHeldToolGrip(pose)` (right hand,
  lapses after one frame, ignored with a weapon in hand or Base down); a clip that moves the fingers
  itself (eating) asks `HandPoseDriver.RequestClipFingers()` each frame: both finger layers fade out.
- **Climbing (spec-climbable-ladders-arrival-towers).** `PlayClimb(LadderPose)` every frame of a climb (which of the two clips, both clip times: `LadderRules`), then `StopClimb`:
  `cut` true when a reaction's trigger follows, the same AnyState-vs-code-CrossFade rule as `CutTurn`. Monsters: base no-op.
  States: `Controllers/CLAUDE.md` → Climb states. Measuring a pose in Play: an Animator no camera sees keeps its last pose, point
  one at the NPC first.
- **Hand poses: one driver for the Player and NPCs** (spec-hand-pose-layer). `HandPoseDriver` (on `Player` and `NPC_base
  Variant`, beside the bridge and `EquipmentVisuals`) runs the pure `HandPoseRule` every frame and writes the result with
  `HumanoidAnimationBridge.SetHandPoses` (ints, written on change). Inputs: weapon in hand = `EquipmentVisuals.IsDrawn &&
  ActiveWeaponGO != null`, the archetype's `drawnHand` / `twoHandedGrip`, `ShieldInHand`, and "fighting" = the Animator's
  `IsInCombat` (`bridge.IsInCombat`), not `IsDrawn`: NPC brawls fight with the weapon sheathed. Empty hands stay relaxed
  while `bridge.IsSwitchingWeapon` (UpperBody `Draw_State` / `Sheathe_State`: `IsInCombat` flips at the press, the weapon
  arrives at WeaponSwap) and `bridge.IsBaseDown` (KnockedDown / Unconscious / Death / Dead / GettingUp). `HandPose` values are the
  Animator ints — append new poses, never renumber (Relaxed = 0 = the default after a controller swap).
  **Off-hand arm (spec-sword-shield-take-combo):** the same driver reads `EquipmentVisuals.OffhandArmPose` (the Offhand
  item's `offhandArmPose`) and steps the `LeftArm` layer weight with the pure `OffhandArmRule` (0.15 s): 1 for a pose in
  idle / locomotion, 0 while `IsBaseFullBody` (attacks + `FullBody` states), `IsUpperBodyAction` (block, draw / sheathe,
  drink, bow aim) or down — every action plays the clip's own left arm (a fixed torch pose came within 2–6 cm of the sword). `TorchHold` also forces the left fingers to `Fist`, attacks
  included. Bridge: `SetOffhandArmWeight` (layer looked up by name, cached). A torch asks for `TorchHold` only while
  `EquipmentVisuals.TorchInHand` (hidden while a two-hander / bow is drawn → `None`). NPC off-hand items other than shields have no pose today.
  **Shield low ready (spec-sword-drawn-animation-polish, refitted in spec-shield-grip-categories):** shields ask for `ShieldLowReady`, only while
  `EquipmentVisuals.ShieldInHand` (on the back → `None`) and only over the weapon's own stance (`OffhandArmRule.Effective`:
  `fullBodyCombatLocomotion` weapon in hand, the sword — over the default legs and the axe's carry pose the same muscles
  turn the shield ~60° outward, so the axe keeps the clips' arm); same weight rule, so block, attacks and draw / sheathe keep the
  clips' arm, and the fingers stay `ShieldHold`. The driver writes the pose with `SetOffhandArmPose` (Animator int
  `OffhandArmPose`, on change; `None` keeps the last pose; a change at layer weight 0 or after a controller swap `Play`s the
  state, since the layer's default state is `TorchHold`). Player and NPCs alike.
  **Leg step:** `PlayWeaponSwitchStep(draw)` fires `DrawStep` / `SheatheStep` (Base, `Controllers/CLAUDE.md`);
  skipped unless `CanPlayWeaponSwitchStep` (Base settled in `LockOn Locomotion`, velocity parameters under 0.05);
  `ResetWeaponSwitchTriggers` clears them with the switch triggers. Player only (`PlayerAnimationDriver.PlayWeaponSwitch(draw, speed, legStep)`).
  **Bow carry seat (spec-bow-idle-compensated-bake):** for a left-hand, rigid archetype with `hasCarryPose`
  (`EquipmentVisuals.UsesCarrySeat`), `HandPoseRule.CarrySeat` is true only in the combat idle: bow in hand, UpperBody heading
  into `CombatIdle` (`bridge.IsUpperBodyCombatIdle`) and the Base Layer not full-body (`IsBaseFullBody`). It picks
  `BowCarry` fingers, and the driver eases a weight 0 → 1 in 0.15 s (scaled time) into `EquipmentVisuals.SetCarryWeight`
  (Drawn child: `drawnPose` → `carryPose`). Aim, draw / sheathe, drink, dodge, stagger, knockdown and death keep `drawnPose`.
  A new weapon visual, or a weapon appearing in the hand without a draw clip (NPCs), snaps to the target;
  `RefreshWeapon` keeps the weight when it rebuilds the same family. Same component on the Player and NPCs.
- **NPC Animators never apply root motion.** `HumanoidAIAnimationDriver.Awake` forces `applyRootMotion = false` (warns,
  before any early return; it uses `HumanoidAnimationBridge.Animator` — drivers do lifecycle work on the bridge's Animator,
  only animator *parameters* are bridge-only):
  attacks play full-body on the Base Layer, so root motion would move the `Character` child away from the agent root
  (lock-on, colliders and hitbox owners stay at the root). NPC swings still step forward: `EntityAttackStep`
  (`Scripts/AI`, on `NPC_base Variant`; monsters have none) moves the root via `NavMeshAgent.Move` — see
  `.claude/rules/attack-pipeline.md`.
- **NavMeshAgent humanoid AI is always grounded** — `HumanoidAIAnimationDriver.DriveLocomotion`
  hard-codes `IsGrounded = true`, `IsRising = false`. Revisit if AI ever leaves the navmesh.

---

## Code Review Checklist — Animations

| Severity | Pattern |
|----------|---------|
| HIGH | `EntityBrain`, `EntityHealth`, or `SMB_DeathState` referencing a concrete driver/bridge type instead of `AIAnimationDriver` |
| HIGH | `Animator.Set*` call from outside the matching bridge component |
| HIGH | Player code routed through `AIAnimationDriver` — Player is not AI |
| HIGH | New monster base controller whose attack state lacks `SMB_EntityAttackState` — an interrupted attack leaves the hit window open (phantom bites) |
| MEDIUM | `HumanoidAIAnimationDriver._runSpeed` left at default `4f` on a variant whose `Entity.EngageSpeed > 4` |
| MEDIUM | New monster `Trigger*` parameter added to `MonsterAnimationBridge` but not exposed via `AIAnimationDriver` virtual method — humanoid driver can't no-op-stub it |
| MEDIUM | `IsWarning` animator param missing on a monster controller using warning detection — `SetBool` no-ops silently, so the warning telegraph never plays (no error, no clip). Verify the param name matches exactly (case-sensitive). |
