---
title: 'Sword drawn: run feet, calmer idle, low-ready shield, stepped draw / sheathe'
type: 'feature'
created: '2026-12-03'
status: 'done'
baseline_commit: 'cab9aa3c'
context:
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Animations/Combat/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Core/Animations/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Combat/CLAUDE.md'
  - '{project-root}/Tools/Blender/README.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** With the one-handed sword drawn, four things still look wrong after the combo refit: the left foot is bent while running, the legs slide between the standing pose and the sword stance on draw / sheathe, the idle's looking-around repeats visibly, and the shield does not sit relaxed and facing front outside the block.

**Approach:** Fix them in one pass, in this order, with the user's look after each: (1) find and fix the run's left foot, (2) a calmer sword idle on the same foot stance, (3) a low-ready shield arm pose for idle and locomotion, (4) a leg step that carries the stance change when drawing or sheathing while standing still.

## Boundaries & Constraints

**Always:**
- Run: report the cause before fixing. Measure all eight sword locomotion clips on the Player rig (foot yaw / pitch in stance, left against right, Foot IK on) and fix every clip that shows the fault. Target: left and right within 10° of each other in stance.
- Idle: no head or torso turn that reads as looking around (head yaw range ≤ 10° over the loop), breathing kept, seamless loop. Feet within 3 cm (root-relative) of today's `sword shield idle` frame 0: the combo's start, the finisher's end and the strafes are fitted to that stance.
- Shield (low ready): outside block, attacks, draw / sheathe, drink and full-body states, a held shield is upright (≤ 15° from vertical), faces within 30° of the character's facing in the idle, top edge below the chest, clear of the blade and the body. Same rule for the Player and NPCs, both shields. The block clip and `ShieldSO.heldPose` stay as they are.
- Draw / sheathe step: only when the switch starts standing still with a weapon whose archetype has `fullBodyCombatLocomotion` (the sword). One foot lifts (≥ 5 cm) and lands; the other stays planted (slide ≤ 3 cm); the step ends on the target stance (≤ 3 cm per foot at the exit). Moving during the step returns the legs to locomotion at once. The upper-body draw / sheathe clips, the `WeaponSwap` timing and the switch lock do not change.
- Blender edits are reproducible: one config per produced clip under `Tools/Blender/configs/sword/`. Sources stay in the project, unreferenced, for a revert.
- Animator writes only through `HumanoidAnimationBridge`; generated layers only through their builders.
- Axe, two-hander, bow and fists look and behave as before; the EditMode suite stays green.

**Ask First:**
- **Checkpoint after each of the four parts** (in game, before the next part): the user judges it. Rejected → rework or drop that part; later parts still proceed if they do not depend on it.
- The run fix, if it is anything other than an import / avatar correction or a Blender edit of the affected clips.
- The shield facing outside the limit in walk / run / strafes (their torso yaw differs from the idle's): show the numbers, the user decides between accepting and a second pose.
- Changing `heldPose`, the block clip, `WeaponSwitchSpeed`, or the 0.15 s free / combat locomotion blend.
- Switching the shield to the rest carry (arm hanging) after the capture.

**Never:** Meshy generations or any paid asset; new runtime IK or constraint components; `applyRootMotion` changes; events on files inside `Assets/mixamo packs/`; a step for other weapon families or for NPCs; changes to the attack clips or their timings.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Run | Sword drawn, run forward | Both feet land alike, no bent left foot | Report cause if not fixable in clip / import |
| Idle | Sword drawn, stand 30 s | No visible repeated look-around; attacks start and end without a foot jump (≤ 5 cm) | Re-fit the stance |
| Shield idle / move | Sword + round or kite shield, idle, walk, run, strafe | Low ready, upright, facing front | Report walk / run numbers |
| Shield block | Right click, then release | Block as today; returns to low ready in the layer blend | N/A |
| No shield | Sword alone, or torch | Left arm as today (clip / torch hold) | N/A |
| Draw standing | R, no move input, sword sheathed | Leg step into the stance while the arm draws | N/A |
| Sheathe standing | R, sword drawn | Leg step back to the standing pose | N/A |
| Draw / sheathe moving | R while walking or running | Legs keep walking, as today | N/A |
| Interrupt | Move, dodge, jump, stagger, attack after `WeaponSwap` during the step | Step ends that frame's transition, no stuck state, switch completes | Existing safety nets |
| Other weapons | Axe, two-hander, bow, fists: draw, idle, block | Unchanged | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/` -- `sword and shield run` (measured 2026-12-03 on the Player rig: left foot yawed ~40° out and flat in stance, right ~3°, Foot IK on and off), the 7 other locomotion clips, `sword and shield idle` (110 frames)
- `Assets/mixamo packs/Sword and Shield Pack/` -- untracked `sword and shield idle (2)` / `(3)` / `(4)` (idle candidates; copy into the project before use)
- `.../Combat/one handed/Draw Sword.fbx`, `Sheath Sword.fbx`, `Sword_AnimatorOverride.overrideController` -- UpperBody draw (0.77 s) / sheathe (1.27 s) at `WeaponSwitchSpeed` 1.5; override keys for `Combat Idle` and `CombatIdle`
- `.../Controllers/Humanoid_Template.controller` -- Base `LockOn Locomotion` (free / combat blend on `CombatLocomotion`, Foot IK on), UpperBody `Draw_State` / `Sheathe_State`, `LeftArm` layer (one state, `TorchHold`)
- `Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs` -- builds the `LeftArm` layer; "a second pose = a new state + an int parameter"
- `Assets/_Game/ScriptableObjects/Items/OffhandArmPose.cs`, `EquipableItemSO.cs` -- `offhandArmPose` (append-only ints); shields are `None` today
- `Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs` -- `OffhandArmPose`, `ResolveOffhandArmPose` (torch only while held), `ShieldInHand`
- `Assets/_Game/Scripts/Core/Animations/` -- `OffhandArmRule` (weight, torch fist), `HandPoseDriver` (steps the layer), `HumanoidAnimationBridge.PlayWeaponSwitch`
- `Assets/_Game/Scripts/Combat/PlayerCombat.cs` (`OnDrawWeaponStarted`, `BeginDraw`), `Scripts/Player/PlayerStateManager.cs` (`BeginWeaponSwitch`), `PlayerAnimationDriver.cs` -- the switch entry points
- `Tools/Blender/mixamo_motion_fit.py`, `mixamo_fit_measure.cs` -- fit tool and Player-rig sampler (Foot IK on / off)
- `Assets/Tests/EditMode/` -- `HumanoidTemplateControllerTests`, `OffhandArmRuleTests`, `SwordShieldLocomotionTests`, `SwordShieldComboTests`, `WeaponSwitchGateTests`

## Tasks & Acceptance

**Execution:**
- [x] `sword and shield/*.fbx` (8 locomotion clips) -- sample feet on the Player rig, inspect the source in Blender, name the cause, fix (import / avatar first, else a Blender edit with a config) -- part 1; **Checkpoint (HALT)**
- [x] `sword and shield/` new idle clip (+ `.meta`, config) -- measure the three pack idles and the current one (head / spine yaw range, foot stance), pick the calmest or damp the current one in Blender, fit the stance -- part 2
- [x] `Sword_AnimatorOverride.overrideController` -- re-key `Combat Idle` and `CombatIdle` to the new idle -- part 2; **Checkpoint (HALT)**
- [x] `OffhandArmPose.cs`, `OffhandArmLayerBuilder.cs`, `Humanoid_Template.controller` (rebuilt) -- add `ShieldLowReady`: muscle values fitted on the Player rig over the new idle with the existing `heldPose`, a second state and the int parameter that selects it -- part 3
- [x] `EquipmentVisuals.cs`, `OffhandArmRule.cs`, `HumanoidAnimationBridge.cs`, `HandPoseDriver.cs` -- a shield's pose counts only while `ShieldInHand`; the driver writes the pose index; fingers stay `ShieldHold` -- part 3
- [x] `Data/Items/Shields/Shield_RoundWoodShield.asset`, `Shield_KiteWoodShield.asset` -- `offhandArmPose` = `ShieldLowReady` -- part 3; capture idle + walk / run / strafe facing numbers; **Checkpoint (HALT)**
- [x] `sword and shield/` two leg-step clips (+ `.meta`, configs) -- standing pose → sword stance and back, timed to the draw / sheathe clips at speed 1.5 -- part 4
- [x] `Humanoid_Template.controller` -- Base `DrawStep_State` / `SheatheStep_State` from `LockOn Locomotion` on their own triggers, Foot IK on, movement early-outs like the sneak transition clips, exit to `LockOn Locomotion`; no `FullBody` tag (the arm clip must show) -- part 4
- [x] `HumanoidAnimationBridge.cs`, `PlayerAnimationDriver.cs`, `PlayerStateManager.cs`, `PlayerCombat.cs` -- request the step with the switch when the pure rule allows (standing still, sword archetype, weapon involved); clear the triggers with the switch triggers -- part 4; **Checkpoint (HALT)**
- [x] `Assets/Tests/EditMode/` -- pose rule (shield in hand / stowed / torch), layer states and parameter, shield assets, step rule, step states / transitions / Foot IK, override keys, clip lengths -- regression net
- [x] Docs -- `Combat/CLAUDE.md`, `BAKE_RECIPES.md`, `Controllers/CLAUDE.md`, `Scripts/Core/Animations/CLAUDE.md`, `Scripts/Combat/CLAUDE.md`, `ScriptableObjects/Items/CLAUDE.md`, `Tools/Blender/README.md`; close the matching `deferred-work.md` shield entry

**Acceptance Criteria:**
- Given the sword drawn, when the player runs, idles, holds a shield, and draws / sheathes standing still, then each of the four parts the user accepted at its checkpoint is in the game and the rejected ones leave no trace.
- Given a three-hit sword chain after the idle change, when it plays from and back to the idle, then planted feet slide ≤ 3 cm at the start and the exit (re-measured in play).
- Given the EditMode suite, when run, then it passes.

## Implementation Notes

**Part 1 — run feet (2026-12-03).** Cause: the pack's FBX files have no skin, so Unity builds each file's avatar on the
model's default pose, which is the clip's first frame, and its automatic T-pose only straightens the limbs. In
`sword and shield run` the left foot is in the air on that frame: the reference kept it pointing straight down
(ankle → toes (−0.13, −0.93, 0.35) against the right foot's (0.22, −0.09, 0.97)), so the left foot played with a
constant offset. Not Foot IK: the same numbers with it on and off. Borrowing `Idle.fbx`'s avatar fails (bone lengths
differ: the pack's figure is 16 mm tall in file units; the hips collapse to the ground).

Fix: an explicit importer skeleton on the file's real T-pose, read in Blender (`Tools/Blender/mixamo_rest_pose.py`) and
written in Unity (`mixamo_rest_avatar.cs`; 0 position error against Blender's rest pose), for the eight locomotion
files. Only their `.meta` changed. Stance on the Player rig, Foot IK on (`mixamo_feet_measure.cs`), left / right:

| Clip | Before: yaw, pitch, toe height | After |
|---|---|---|
| run | 43° / 3°, −3° / −58°, 0.07 / −0.07 m | 6° / 3°, −29° / −33°, 0.02 / 0.01 m |
| run back | 3° / 5°, −2° / −44°, 0.06 / −0.06 | 6° / 25°, −33° / −34°, 0.01 / 0.01 |
| walk | 14° / 8°, −14° / −40°, 0.05 / −0.01 | 16° / 12°, −27° / −26°, 0.03 / 0.03 |
| walk back | 20° / 5°, −14° / −43°, 0.04 / −0.03 | 22° / 7°, −29° / −30°, 0.01 / 0.02 |
| strafes (4) | pitch −7…−27° / −33…−42°, right toes −0.01…−0.02 | pitch −25…−32° / −31…−34°, toes 0.01…0.03 |

Every clip had the fault (one foot flat and high, the other on its toes in the ground). After: pitch within 6° and no
toe in the ground. Yaw still differs by 12–21° in run back, walk back and three strafes: the source's own footwork
(10° target not met there). The whole body of these clips is re-read on the new reference (hips yaw of the walk now
−6…9° instead of 5…19°), arms included. `sword and shield idle`, `block idle` and the attack sources / fits keep their
first-frame avatars: the idle is judged in part 2, the others are out of scope.

**Part 2 — idle (2026-12-03).** The current `sword shield idle` (3.67 s) turns the head through 179° and the hips
through 64° every loop, the hands moving 26–38 cm: a look over each shoulder. Pack candidates, same start pose:
`idle (2)` (7.5 s, head 125°, hips 50°), `idle (3)` (8.7 s, head 117°, hips 18°), `idle (4)` (2.53 s, head 3.4°, hands
2 cm, feet 0.5 cm, seamless). Kept: `sword and shield idle (4).fbx`, clip `sword shield idle calm`, copied into the
project; no Blender edit needed. It keeps the **automatic first-frame avatar** like the old idle and the fitted
attacks, on purpose: its frame 0 is then the old idle's frame 0 and hit 1's start to 0.01 cm (hips, feet, toes, hands,
head), so the combo fit is untouched. On the true T-pose avatar the same clip stands 6 cm lower at the hips, which
would bob at every attack start and exit. `Sword_AnimatorOverride`: `Combat Idle` and `Unarmed Idle Guard`
(= CombatIdle) re-keyed. The old idle stays in the folder, unreferenced. The chain was not re-measured in play: the
start pose is identical by measurement.

## Design Notes

**Shield through the `LeftArm` layer, not a second grip.** The layer already replaces the left arm in idle and locomotion and releases it for block, attacks and actions, which is exactly where low ready applies. Fitting the arm's muscles around the existing `heldPose` leaves the block untouched. A fixed arm follows the chest, so its facing moves with each clip's torso yaw: fitted on the idle, reported for the rest.

**Step as Base states.** The slide is the 0.15 s `CombatLocomotion` blend between two foot stances. A Base state that plays a leg clip over the same moment hides that blend (the float finishes underneath) and exits onto the stance the float has reached. The UpperBody mask keeps the draw arm on top. The step uses its own triggers: whether one trigger is consumed by two layers in one frame is not relied on.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all green
- `read_console` after each reimport / rebuild -- expected: no errors

**Manual checks:**
- `mixamo_fit_measure.cs` variants: foot yaw / pitch per locomotion clip; idle head yaw range and stance; shield normal and up vector per clip; step foot slide and exit stance
- `sword_combo_play_measure.cs`: chain start / exit slide after the idle change
- The user's look at the four checkpoints

### Part 3 — shield low ready (accepted by the user)

- `heldPose` is solved for the block, where the shield's face lies along the forearm. Low ready therefore points the
  forearm forward and down and bends the wrist; the fit caps both wrist muscles at 0.6 (uncapped, Hand Down-Up went to 1).
- Fit tool: `Editor/Characters/OffhandArmPoseFit` (`Fit` / `Check` / `Capture`, base hero in a preview scene, the same
  two-layer mix as the Animator). Values in `OffhandArmLayerBuilder.ShieldLowReady`.
- Idle (both shields): face 5° left of front, 7° down, 15–16° from upright, grip 0.97 m up, 0.41 m ahead. Before: face
  90° to the right, 78° from upright (lying flat).
- Same constant pose over locomotion (face yaw, + = right; worst tilt from upright): walk −49…−40 / 28°, walk back
  −51…−46 / 33°, run −89…−39 / 56°, run back −47…−19 / 28°, strafe walks 0…13 / 35°, strafe runs −12…30 / 37°.
  Cause: the idle stands bladed (left shoulder 56° ahead), the walk and run square up (13°, 1°), and the arm pose is
  relative to the chest. Outside the 30° limit in walk / run: **Ask First** item, put to the user at checkpoint 3.
- Layer: states `TorchHold` (default) and `ShieldLowReady`, Any State transitions on the int `OffhandArmPose`
  (0.12 s); the bridge does not write `None`, so the pose holds while the weight fades out.
- EditMode: 2634 / 2634.
- The user accepted the single pose on look (option A): no second pose for moving.

### Part 4 — draw / sheathe leg step (awaiting the user's look)

- **Deviations from the frozen text, to confirm at checkpoint 4.** (1) The standing stance and the sword stance differ on
  **both** feet (left 0.40 m forward, right 0.46 m back, each turned ~55°) with no root travel, so "one foot steps, the
  other stays planted, both end within 3 cm" cannot hold. The clips are **two steps in a row**: one foot lifts and lands
  while the other is planted, then the other. (2) The clips are baked in Unity from the two idles' humanoid curves
  (`Editor/Characters/WeaponSwitchStepBaker`), not edited in Blender: the two idles sit on different avatars, and the foot
  goals of a humanoid clip can be written exactly. The constants in the baker are the config; no file under
  `Tools/Blender/configs/sword/`.
- Clips: `Sword Draw Step.anim` 0.66 s (left foot forward, then right back), `Sword Sheathe Step.anim` 0.75 s (the same
  path reversed). At `WeaponSwitchSpeed` 1.5: 0.44 s and 0.50 s.
- Measured on the Player rig, Foot IK on (`WeaponSwitchStepBaker.Measure`): lift 9 cm per foot, the other foot slides
  0.000 m meanwhile, start and end 0.000 m from the two idles' frame 0.
- Base states `DrawStep_State` / `SheatheStep_State` built by `Tools/Characters/Build Weapon Switch Step States`
  (triggers `DrawStep` / `SheatheStep`, entered from `LockOn Locomotion` in 0.08 s, exit at 0.9 or on any velocity).
- Rule `WeaponSwitchStepRule.ShouldStep` (own-stance weapon, not moving, grounded, not sneaking, not swimming), asked by
  `PlayerCombat` at its three switch starts (R, equip-swap sheathe, equip-swap draw). NPCs never fire the triggers.
- Not run in play mode by me: trigger consumption, the look under the draw arm, and the exit onto the stance are for
  the user's look.
- EditMode: 2646 / 2646 (two of the new tests fixed after a first run).

### Review (step 4)

Three reviewers (blind, edge case, acceptance). No loopback: the declared deviations were accepted by the user on look.
Patched:
- Step trigger fired only when Base is settled in `LockOn Locomotion` with the velocity parameters under 0.05
  (`HumanoidAnimationBridge.CanPlayWeaponSwitchStep`): no late or instantly-cut step.
- The step states count as locomotion for the UpperBody weight (`IsBaseWeaponStep`); exit to `Stand To Sneak` on sneak.
- No step on the fists → weapon action-bar swap (the legs already stand in the combat stance).
- `SetOffhandArmPose` remembers the last pose and `Play`s the state after a controller swap or at weight 0: no blend
  through the default `TorchHold` state.
- Low ready limited to the weapon's own stance (`OffhandArmRule.Effective`): over the default legs (axe, NPC carry pose)
  it measured 61–63° outward.
- Step clips on whole frames (20 / 22 frames; the last key was cut by `stopTime`), curve-set check before a bake.
- Stale doc lines, `mixamo_feet_measure.cs` idle file.
Deferred: see `deferred-work.md` → From spec-sword-drawn-animation-polish. EditMode 2647 / 2647 after the patches. The
patches after the user's last look (trigger gate, pose snap, axe limit) were not seen in game.

## Suggested Review Order

**Run feet (avatar on the true rest pose)**

- Cause and recipe: first-frame avatars of skinless Mixamo clips, fixed from Blender's rest pose
  [`BAKE_RECIPES.md:246`](../../Assets/_Game/Art/Characters/Humanoids/Animations/Combat/BAKE_RECIPES.md#L246)

- Writes the explicit skeleton into the eight locomotion importers
  [`mixamo_rest_avatar.cs:1`](../../Tools/Blender/mixamo_rest_avatar.cs#L1)

**Shield low ready**

- Entry point: pose int written on change, snapped after a controller swap or at weight 0
  [`HumanoidAnimationBridge.cs:143`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs#L143)

- Low ready only over the sword's own stance; the axe keeps the clips' arm
  [`OffhandArmRule.cs:27`](../../Assets/_Game/Scripts/Core/Animations/OffhandArmRule.cs#L27)

- The driver applies that rule, then writes the pose and steps the weight
  [`HandPoseDriver.cs:69`](../../Assets/_Game/Scripts/Core/Animations/HandPoseDriver.cs#L69)

- A shield's pose counts only while the shield is in the hand
  [`EquipmentVisuals.cs:103`](../../Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs#L103)

- Fitted muscle values and the two-state layer build
  [`OffhandArmLayerBuilder.cs:56`](../../Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs#L56)

- The fit: coordinate descent through the Animator's own two-layer mix
  [`OffhandArmPoseFit.cs:61`](../../Assets/_Game/Editor/Characters/OffhandArmPoseFit.cs#L61)

**Draw / sheathe leg step**

- When a switch asks for the step: sword family, standing still, grounded
  [`PlayerCombat.cs:1288`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1288)

- The pure rule behind it
  [`WeaponSwitchStepRule.cs:14`](../../Assets/_Game/Scripts/Combat/WeaponSwitchStepRule.cs#L14)

- Trigger gate: Base settled in locomotion, velocity parameters near zero
  [`HumanoidAnimationBridge.cs:223`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs#L223)

- The bake: foot goals rebuilt per frame from a path in character space
  [`WeaponSwitchStepBaker.cs:239`](../../Assets/_Game/Editor/Characters/WeaponSwitchStepBaker.cs#L239)

- Base states, their exits (end, movement, sneak)
  [`WeaponSwitchStepBaker.cs:90`](../../Assets/_Game/Editor/Characters/WeaponSwitchStepBaker.cs#L90)

- Player driver forwards the optional step
  [`PlayerAnimationDriver.cs:102`](../../Assets/_Game/Scripts/Player/PlayerAnimationDriver.cs#L102)

**Tests**

- Step rule, clips and state wiring
  [`WeaponSwitchStepTests.cs:62`](../../Assets/Tests/EditMode/WeaponSwitchStepTests.cs#L62)

- Arm layer states and the pose int
  [`HumanoidTemplateControllerTests.cs:73`](../../Assets/Tests/EditMode/HumanoidTemplateControllerTests.cs#L73)
