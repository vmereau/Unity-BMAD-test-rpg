# CLAUDE.md — Assets/_Game/Art/Characters/Humanoids/Controllers

> Loaded when Claude accesses `Humanoid_Template.controller`. Covers its layers, parameters, SMB wiring
> and transition rules. Shared pipeline contract: `.claude/rules/attack-pipeline.md`.

---

## Humanoid_Template.controller

Used by **the Player** (`Player.prefab` → Animator) **and humanoid NPCs**. Weapon families swap clips via
`AnimatorOverrideController`s (`../Overrides/Humanoid_Base`, `Combat/one handed/Sword_AnimatorOverride`,
`Combat/two handed/TwoHanded_AnimatorOverride`, chosen by `WeaponSO.ResolvedAnimatorOverride`). Both melee overrides
replace the weapon block (`Unarmed Block Guard` → `Sword Braced Guard` / `2hand blocking`; the shield guard `Block Idle`
plays from the base except with the sword (→ the pack's `sword shield block idle`, the same Mixamo animation in the idle's
retarget), the two-handed override maps it to `2hand blocking` too); the two-handed one also replaces
`unarmed stagger 1/2`. The bow has no block entry (right click aims).

- **Layers** (spec-full-body-attacks-root-motion): **`Base Layer`** holds locomotion (`LockOn Locomotion` free / combat
  blend, below; sneak states) **and every full-body action** — `Attack_1/2/3/4_State` (AnyState → `Attack_1`), jump/fall/land,
  dodge, `Stagger_1/2`, `KnockedDown → GettingUp`, `Death`, `GetHit`. **`UpperBody`** (index 1, `UpperBodyMask`, Override,
  default weight **0**) holds only `LockOn Locomotion` (default), `CombatIdle` (the weapon carry pose, IsInCombat),
  AnyState → `Block_State` / `Draw_State` / `Sheathe_State`, the bow aim states and the NPCs' `Gesture_*` states. No twins: **a new Base state needs
  nothing on UpperBody** — tag it instead (below).
- **UpperBody weight** is not authored: `PlayerAnimationDriver` / `HumanoidAIAnimationDriver` step it every frame with
  `UpperBodyWeight` (`Scripts/Core/Animations/`) from the Animator's **state tags**, read on each layer's destination
  state (next state during a transition): Base tag `Attack` or `FullBody` → 0; else UpperBody tag `UpperBodyAction` **or** the
  driver's in-combat flag (the `IsInCombat` bool param; `CombatIdle` itself has no tag) → 1, except in combat with a
  full-body combat locomotion archetype while Base heads into `LockOn Locomotion` (below) → 0; else 0 (blend `PlayerConfigSO.upperBodyBlendTime` / the NPC driver's `_upperBodyBlendTime`, 0.15 s).
  Tags: `Attack` = the three attack states; `FullBody` = JumpRise, Falling, Dodging, Dodge back, Stagger_1/2,
  KnockedDown, GettingUp, Death, Dead, Unconscious, Sleeping, Swim Locomotion, PickUp, Execute (not Landing: a block / draw
  pressed on landing must show); `UpperBodyAction` = Block, Draw, Sheathe, Drink, BowDrawArrow/Aim/Fire; `Gesture` = the talking
  gestures (weight 1 unless Base is full-body, and the `LeftArm` layer keeps the torch arm up, which `UpperBodyAction`
  would release). **A new
  full-body Base state must get the `FullBody` tag** or the carry pose plays over it in combat.
- **Hand layers** (spec-hand-pose-layer): **`LeftHand`** (index 2) / **`RightHand`** (index 3), Override, weight **1**,
  finger-only masks (`Animations/HandPoses/HandMask_Left/Right`). They always replace the clips' fingers: one state per
  `HandPose` (`Relaxed` default, `Fist`, `OneHandGrip`, `TwoHandGrip`, `BowGrip`, `ShieldHold`, `BowCarry`), AnyState → state on the int
  `LeftHandPose` / `RightHandPose` == pose (0.12 s, no self-transition). **Built by `Tools/Characters/Build Hand Poses`**
  (`Editor/Characters/HandPoseBuilder`, values in code): never hand-edit these layers or the clips. Driven by `HandPoseDriver`
  (`Scripts/Core/Animations/CLAUDE.md`). Pose clips carry no events. A rebuild keeps each hand layer at its index; a new layer goes after them
  (update the indices in `HumanoidTemplateControllerTests`).
- **Off-hand arm layer** (spec-sword-shield-take-combo): **`LeftArm`** (index 4), Override, default weight **0**, mask
  `Animations/OffhandPoses/LeftArmMask` (left arm only, no fingers). One state per pose, `TorchHold` (default, `Torch Hold.anim`) and `ShieldLowReady` (`Shield Low Ready.anim`), constant
  muscles, picked from Any State by the int **`OffhandArmPose`** (the enum value, 0.12 s; `None` is never written, so the
  pose holds while the weight fades out). `HandPoseDriver` steps the weight to 1 while the off-hand item's `offhandArmPose` isn't None, 0 in `Attack` /
  `FullBody` states, `UpperBodyAction` states and while down: actions play the clip's own left arm (attacks swing it clear of the blade). **Built by `Tools/Characters/Build Offhand Arm Layer`**
  (`Editor/Characters/OffhandArmLayerBuilder`, muscle values in code): never hand-edit it. A new pose = an `OffhandArmPose`
  value, a muscle table and an entry in the builder's pose list (and its state hash in `HumanoidAnimationBridge.SetOffhandArmPose`).
- **Attacks are full-body.** Every attack state exits to `LockOn Locomotion` on `IsBlocking` (listed first — block-cancel),
  then the recovery cancels (`AttackCancel` bool, player-only — NPCs never set it, spec-attack-recovery-cancel):
  `→ Attack_1_State` on `AttackCancel` + `Attack_1` (0.15 s, restart; self-transition on Attack_1), `→ LockOn Locomotion`
  on `AttackCancel` (0.2 s), then the combo / exit-time transitions. AnyState → `Attack_1` also requires `AttackCancel` false
  (AnyState is evaluated first — it would otherwise shadow the 0.15 s restart from Attack_2/3). Attack clips stay root-baked (`applyRootMotion` off everywhere): the Mixamo clips
  are in place (net root travel 0), so the player's forward step is scripted (`PlayerAttackStep`, `Scripts/Combat/PLAYER_COMBO.md`). Exception: the three base
  attack clips (`lead jab step`, `hook step`, `uppercut step`) keep root XZ unbaked and the player reads their travel
  through `ActionRootMotion` (`PLAYER_COMBO.md` → Action root motion). The attack transitions are shared by every weapon
  override: retiming one for the unarmed clips retimes the sword and two-handed combos too. Re-keying the weapon overrides after a base clip change: *Base attack
  clips and override keys* below.
- **Parameters:** `VelocityX`, `VelocityZ`, `IsGrounded`, `IsRising`, `IsBlocking`, `IsDodging`,
  `IsDodgingBackwards`, `IsInCombat`, `Attack_1/2/3/4`, `AttackSpeed` (float, default 1: speed parameter of
  `Attack_1..4_State` only, written by `PlayerCombat` for punches, `Scripts/Combat/PLAYER_COMBO.md` → Fistfighting, and by `EntityMeleeAttacker` for an NPC finisher's slow wind-up, `Scripts/AI/COMBAT.md` → Heavy-blow warnings), `Attack` (trigger — unused by humanoid code; only
  `MonsterAnimationBridge` sets an `Attack` trigger, on monster controllers), `GetHit`, `Death`, `IsSneaking`, `SneakToSprint`,
  `DrawWeapon`, `SheatheWeapon` (triggers), `WeaponSwitchSpeed` (float, default 1.5 — written from `CombatConfigSO`),
  `IsAiming` (bool), `BowFire` (trigger), `Stagger` / `KnockDown` (triggers), `StaggerIndex` (int 0/1), `IsSwimming` (bool),
  `IsUnconscious` (bool), `PickUp` (trigger), `IsExecuting` (bool, player only), `AttackCancel` (bool, player only),
  `IsDrinking` (bool, player + NPCs), `IsSleeping` (bool, NPCs only — routine Sleep), `CombatLocomotion` (float 0..1, the
  `LockOn Locomotion` free / combat blend — stepped by the drivers), `ShieldInHand` (float 0 / 1, the
  `Block_State` blend — written only on a raise, see below), `LeftHandPose` / `RightHandPose` (int `HandPose`, hand layers).
  There is **no** `Speed` or `IsLockedOn` — don't add them. NPCs never set `IsSneaking` / `SneakToSprint`,
  so every sneak path is player-only.

### Combat locomotion (Base Layer — player and NPCs, spec-sword-shield-pack-locomotion)

Base `LockOn Locomotion` plays a 1D tree `Locomotion (free / combat)` on `CombatLocomotion`: **0 = the free 2D tree**
(`Idle`, `Walking`, … — unchanged, also plays with a sheathed weapon), **1 = `Combat Locomotion`**, the same 9 positions and
time scales over `.anim` **copies** of those clips (`Animations/CombatLocomotion/Combat <name>.anim`). The copies exist only
to be distinct override keys: an override applies whether the weapon is drawn or sheathed, so a weapon's combat stance can
never override `Walking` itself. Sword → the pack (`Combat Idle` → `sword shield idle calm`, walk / walk back / run / run back /
strafe walk L R / strafe run L R → `walk`, `walk (2)`, `run`, `run (2)`, `strafe (2)`, `strafe`, `strafe (3)`, `strafe (4)`);
every other override leaves them (= today's legs). Both drivers step the float toward `IsInCombat` over the UpperBody
blend time and re-push it every frame (a controller swap resets it). **Built by `Tools/Characters/Build Combat Locomotion`**
(`Editor/Characters/CombatLocomotionBuilder`, idempotent, keeps the free tree and the copies' GUIDs): never hand-edit the
wrapper. The copies are snapshots: rebuild after a free clip is added, renamed or re-imported (a removed clip's copy and
its override entries stay — delete them by hand). `WeaponArchetypeSO.fullBodyCombatLocomotion` (sword
only): while the weapon is in hand with its own override (not an NPC's forced fists) and Base heads into `LockOn Locomotion`,
the UpperBody carry pose stays off so the pack's arms play; draw / block /
drink still show (`UpperBodyWeight.Target`, `HumanoidAnimationBridge.IsFullBodyCombatLocomotion`). Sneak, swim and the
other Base states keep the carry pose. Tests: `SwordShieldLocomotionTests`.

### Draw / sheathe states (UpperBody layer, player only)

AnyState → `Draw_State` (`DrawWeapon`) / `Sheathe_State` (`SheatheWeapon`), 0.1 s, no self-transition; speed multiplier
`WeaponSwitchSpeed`; each carries `SMB_WeaponSwitchState` (`drawState` true / false). `Draw_State → CombatIdle` and
`Sheathe_State → LockOn Locomotion`, exit time 0.85. Attacks unlock at the `WeaponSwap` event, before the clip ends: the
Base AnyState → `Attack_1` takes the swing and the UpperBody weight drops to 0 (the draw tail is hidden).
AnyState transitions are evaluated before `LockOn Locomotion → CombatIdle (IsInCombat)`, so the draw wins the frame
`IsInCombat` flips. Base clips = `Draw unarmed` / `sheath unarmed` (spec-unarmed-combo-rework); `Sword_AnimatorOverride`
maps them to `draw sword` / `sheath sword`; `Bow_AnimatorOverride`
(→ `Archetype_Bow`) maps them to `Draw Bow` / `Sheathe Bow`; `TwoHanded_AnimatorOverride` to the baked `2hand draw` /
`2hand sheath` `.anim` (two-part vendor draws are merged, never given a second state — `../Animations/Combat/CLAUDE.md`). NPCs never set the triggers.

### Bow aim states (UpperBody layer — player and NPC archers)

`CombatIdle → BowDrawArrow_State` (`Bow Draw Arrow.anim`, IsAiming, 0.15 s) `→ BowAim_State` (`Bow Aim Overdraw.anim`,
looping, exit 0.9) `→ BowFire_State` (`Bow Fire Arrow.anim`, BowFire trigger) `→ BowDrawArrow_State` (exit 0.85,
IsAiming). The three clips are left-wrist bakes of the Mixamo FBX (`Tools/Characters/Bake Bow Wrist Clips`,
`Combat/BAKE_RECIPES.md` → Bow wrist): re-bake, don't hand-edit. Each of the three states
also has `→ CombatIdle` (IsAiming false, 0.15 s), listed **first**. `BowAim_State` carries `SMB_BowAimState`: its enter =
arrow nocked (the Animator GO's `IBowNockListener`). The bow clips sit directly in the base controller (not in an override):
only a bow sets `IsAiming` — the player, and NPC archers through `AIAnimationDriver.SetAiming` / `TriggerBowFire`
(`EntityArcher`, spec-ai-ranged-combat-style). Because the IsAiming-false exit is listed first, `IsAiming` must stay true for a
moment after `BowFire` or the release clip never plays (`CombatConfigSO.npcBowReleaseHold`). A dodge / jump / fall plays full-body (weight 0) and `PlayerCombat` clears `IsAiming`, which returns the aim states to `CombatIdle`.

### Swim state (Base Layer, player only)

AnyState → `Swim Locomotion` (`IsSwimming`, 0.25 s, no self-transition), listed after Death and the stance reactions, before
`Attack_1`; exit → `LockOn Locomotion` (`IsSwimming` false, 0.25 s). Tag `FullBody`. 1D blend tree on `VelocityZ`:
`swimming idle` (0), `swimming` (0.33 = `swimSpeed / runSpeed`), `swimming` at time scale 1.5 (0.58 = `swimSprintSpeed / runSpeed`);
update the thresholds if the speeds change. Both clips: root rotation / Y / XZ baked into pose, looping. **The idle is upright
but `swimming` is prone** (shoulders 0.9 m against 1.5 m), so `swimming.fbx` has a clip **height offset of −0.6** to share one
waterline. Negative raises the body. Re-measure the shoulders if the clip changes.

### Sleeping state (Base Layer, NPCs only — spec-npc-routine-sleep)

AnyState → `Sleeping` (`IsSleeping`, 0.4 s, no self-transition), listed right after `Swim Locomotion` (Death / knockdown /
stagger win); exit → `LockOn Locomotion` (`IsSleeping` false, 0.4 s — no get-up clip). Tag `FullBody`. Clip `Sleeping Level.anim`,
baked from `sleeping.fbx` (Mixamo) by `Tools/Characters/Build Sleep Clip` (`SleepClipBuilder`): the source lies head down on a
slope (heels 20 cm over the mattress), the bake turns the body 9° about its lying line. Looping, root rotation / Y / XZ baked,
**based on original**. The body lies 0.94 m above the root, so the bed's `NpcSleepAnchor` sits that much **below** the mattress
top (Hobb's: local y −0.48, a floor bed −0.82) and stays upright: never tilt an anchor. The body's head points along the root's −Z.
To check a sleeper, measure bones or the baked mesh with `Animator.cullingMode` on AlwaysAnimate: a culled one reads as a T-pose.

### Activity states (Base Layer — player seats and NPC routines, spec-npc-activities-seats)

`Activity_<clip>` states, written by `Tools/Characters/Build Activity Clips` (`Editor/Characters/ActivityClipBuilder`):
one looping state per clip in `Animations/Activities/` (the clips of `Transitions/` listed in the builder's `OneShots` don't loop), tag `FullBody` (UpperBody weight 0), write defaults off, foot IK
off, one exit → `LockOn Locomotion` on `InActivity` false (0.4 s fixed, no exit time). **No entry transition**: the bridge
crossfades into them by code (`HumanoidAnimationBridge.PlayActivity`, only from `LockOn Locomotion` or another activity)
and sets `InActivity`. A rebuild removes only `Activity_` states and adds the `InActivity` bool if missing. Clips are named
`work …` / `sit …`; the state name is the contract with `NpcActivityCatalog` and `Seat._sitState` (`NpcActivityTests`
check both). Speeds per clip and take ranges live in the builder's `Speeds` / `Takes` tables.

### Climb states (Base Layer — player and NPCs, spec-climbable-ladders-arrival-towers)

`Climb_Ladder` (loop) and `Climb_Top` (step onto the deck; played backwards going down), written with their clips by
`Tools/Characters/Build Climb Clips` (`Editor/Characters/ClimbClipBuilder`) from two Mixamo FBX in `Animations/Climbing/`.
**They run on motion time** (`ClimbPhase`, `ClimbTop`), set each frame from the climber's height, so hands stay on the rungs
at any speed. No entry transition (`HumanoidAnimationBridge.PlayClimb` crossfades), one exit on `IsClimbing` false. The
builder takes the travel out of the clips with the same curve the code moves the body by (`LadderRules.TopStep`): change
one and rebuild, never edit the clips.

**Hands and feet are baked onto the rungs** (`ClimbContactBaker`, spec-ladder-climb-contacts): each palm or sole is pinned to its rung for a
list of holds (`LoopHolds`, `TopHolds`), eased in between, solved on the player's rig and written back as muscles. No runtime IK.
- `Climb_Top` holds the **last three loops and the step** (0.49 m each): the hands go from the rungs to the stringers above the deck. The
  code changes over to it `approachHeight` below the top, on the same pose.
- `ClimbClipBuilder.Measure(report)` gives the distance of every hold; `LadderClipTests` keeps it under 2 cm. A hold that reads far off at
  its **end** lasts longer than the limb can reach: shorten it.
- `HumanPoseHandler` wants the **skeleton's parent** (`Character`), not the player's root: given the root it reads a T-pose, writes nothing and
  raises no error.

### Sneak states (Base Layer)

`LockOn Locomotion` → `Stand To Sneak` → `Sneak Locomotion` (2D freeform blend tree on VelocityX/Z:
idle (0,0), walk (0,±0.25 — backward = `sneak walk` at time scale −1), left (−0.25,0), right (0.25,0);
0.25 = `sneakSpeed / runSpeed`) → `Sneak To Stand` / `Sneak To Sprint` → `LockOn Locomotion`. In combat the UpperBody
`CombatIdle` carry pose plays over them. The blend tree is a sub-asset owned by its state — deleting a state that
references a shared blend tree deletes it for every state (rebuilt once this way; check `motion` after removing states).

- **Order matters:** `SneakToSprint` transitions are listed **before** `IsSneaking == false` ones — both
  conditions are true on the same frame and the trigger must win.
- Transition clips get four movement early-outs (`|VelocityX|` or `|VelocityZ|` > 0.05) so the player never
  slides in a static pose. `Sneak To Stand → Stand To Sneak` (IsSneaking) handles a fast re-toggle.
- Sneak clips (`Animations/Sneaking/`): root rotation / Y / XZ baked into pose (like `Walking.fbx`), the four
  locomotion clips loop. Change them through `ModelImporter.clipAnimations`, never raw `.meta` YAML.
- Known: after `GetHit` or an attack the Base layer returns to `LockOn Locomotion` and replays `stand to sneak`.
- Animator writes go only through `HumanoidAnimationBridge` (`Scripts/Core/Animations/CLAUDE.md`).

### Base attack clips and override keys (spec-unarmed-combo-rework)

Base motions: `Attack_1_State` = `lead jab step`, `Attack_2_State` = `hook step`, `Attack_3_State` = `uppercut step` (three
distinct clips). Overrides are keyed on the **base clip**, so every weapon override must map all three, or that state plays the
unarmed punch with a weapon in hand: sword `lead jab step` → `sword cut fit`, `hook step` → `sword cut 2 fit`,
`uppercut step` → `sword finisher fit` (axe override: `SwordAttackLeft` / `SwordAttackThrust` / `SwordAttackLeft`); two-handed `lead jab step` / `uppercut step` → `2hand attack refined`, `hook step` →
`2hand attack 2 refined`.
**Changing a base state's motion orphans the override entries keyed on the old clip** — re-key them in the same change
and delete the stale `m_Clips` entries (`SerializedObject`), or the old clip stays referenced (or re-key in place: set
each entry's `m_OriginalClip` to the new base clip, which leaves no stale entry). Same for `CombatIdle`
(= `Unarmed Idle Guard.anim`; sword → `sword shield idle calm`, axe → `SwordIdle`, two-handed → `2hand idle`, bow → `Bow Idle.anim`, the
yaw-compensated bake of the Mixamo idle, played with the bow's carry seat — spec-bow-idle-compensated-bake) and `Block_State` (= `Unarmed Block
Guard.anim`, the unarmed high guard; sword → `Sword Braced Guard`, two-handed → `2hand blocking`). The player and styled
NPCs (`EntityGuard` → `AIAnimationDriver.SetBlocking`, spec-ai-npc-blocking) set `IsBlocking`.

**`Block_State` is a 1D blend tree on `ShieldInHand`** (spec-one-hand-braced-block): `Unarmed Block Guard` @0 = the
weapon's own guard (each override maps it), `Block Idle` @1 = the shield guard (shield in hand; the sword maps it to the
pack's `sword shield block idle`). The shield is an
offhand that changes the block clip, not a separate override controller (a controller swap resets every parameter). Written
only through `HumanoidAnimationBridge.SetBlocking(value, shieldInHand)`, which sets the float **only when raising**: the exit
blend must keep the clip it raised with. Player: `PlayerCombat` passes `_blockShield != null` (raise + re-push after a
controller reset); NPCs: `EntityGuard` passes `NpcArmament.ShieldInHand` (raise + per-tick re-send). A new weapon
family's override maps `Unarmed Block Guard` to its guard and leaves `Block Idle` unless it can never hold a shield
(`TwoHanded_AnimatorOverride` maps both). Tests: `HumanoidTemplateControllerTests` (blend tree, overrides).

**Replacing an FBX in place can leave a state playing no clip.** The editor's compiled controller keeps the destroyed
old clip: `state.motion` and the YAML look right, but at runtime the state reports `length` 1.00 and an empty
`GetCurrentAnimatorClipInfo`, and the clip is missing from `ctrl.animationClips`. Reimporting the FBX or the controller
doesn't fix it. Reassigning `state.motion` (null → clip) or restarting the editor does.

### Attack_4_State (Base Layer, spec-arena-fights-2-fistfighting)

`cross punch`, the Expert Fistfighting finisher. Reached only from `Attack_3_State` on the `Attack_4` trigger (0.20 s fixed,
no exit time, interruption `Destination`, listed before the uppercut's exit-time transition). Tag `Attack`, both SMBs
`attackIndex` 4, Foot IK on, speed parameter `AttackSpeed`. Exits like `Attack_N_State`: `IsBlocking`, `AttackCancel` +
`Attack_1`, `AttackCancel`, exit time 0.9. No weapon override maps `cross punch`: NPCs reach it only with fists and `ComboHitsMax` 4
(`MaxComboSteps` 4, an armed combo capped at 3 — spec-arena-fights-3-fighter-ai).

### Kick_State (Base Layer — player and NPCs, spec-arena-fights-1-kick)

`thrust kick` (Mixamo "Male Thrust Kick With The Rear Foot", `Animations/Combat/Unarmed/thrust kick.fbx`, 64 frames, root
XZ not baked). Entered from AnyState on the `Kick` trigger (and `AttackCancel` off; can transition to itself — a kick from
the kick's recovery), tag `Attack`, both SMBs with
`attackIndex` 10 (`CombatConfigSO.KICK_ATTACK_INDEX`). Exits like `Attack_N_State`: `IsBlocking`, `AttackCancel` + `Attack_1`,
`AttackCancel`, and exit time 0.9. Clip events (normalized): `HitboxEnable("Kick")` 0.375, `HitboxDisable("Kick")` 0.5,
`ComboWindowClose` 0.656 — no `ComboWindowOpen`. No weapon override maps the clip: the kick is the same in every mode.
`HumanoidAnimationBridge.ResetAttackTriggers` also resets `Kick`.

---

## Weapon switch leg step (spec-sword-drawn-animation-polish)

Base `DrawStep_State` / `SheatheStep_State` (`Sword Draw Step.anim` / `Sword Sheathe Step.anim`): entered from `LockOn
Locomotion` only, on the triggers `DrawStep` / `SheatheStep` (0.08 s), **Foot IK on** (the feet follow the clips' foot
goals), speed × `WeaponSwitchSpeed`, back to `LockOn Locomotion` at 0.9 or as soon as `VelocityX/Z` passes ±0.05 (as the
sneak transition clips), to `Stand To Sneak` on `IsSneaking`. The bridge fires the trigger only when Base is settled in
`LockOn Locomotion` with both velocity parameters under 0.05 (`CanPlayWeaponSwitchStep`): a latched trigger would start the
step late. The states count as locomotion for the UpperBody weight (`IsBaseWeaponStep`). **No tag**: the UpperBody draw / sheathe arm must stay on top, and Any State (dodge, attack,
stagger, jump) interrupts as usual. They hide the 0.15 s `CombatLocomotion` blend, which slid the feet between the
standing and sword stances; the float finishes underneath. Only the player fires the triggers
(`WeaponSwitchStepRule`, `Scripts/Combat/CLAUDE.md`). **Built by `Tools/Characters/Build Weapon Switch Step States`**
(`Editor/Characters/WeaponSwitchStepBaker.BuildStates`): never hand-edit them. The clips are fitted to the sword idle: a
second family with `fullBodyCombatLocomotion` needs its own clips (override keys) before it uses them.

## SMB Wiring

`Attack_1/2/3/4_State` each carry **`SMB_AttackState`** (player; `attackIndex` = 1/2/3/4, logging only —
default 0 is harmless) **and `SMB_EntityAttackState`** (AI). SMBs are `!u!114` blocks appended to the
`.controller` YAML and referenced from the state's `m_StateMachineBehaviours`
(`SMB_AttackState` script GUID `be56e776511a4e3458f4511c065cbeac`). Missing SMB on an attack state = no
interrupt cleanup (hitbox and `IsAttacking` stay on).

---

## Transition Rules

- **Combo blend = 0.20 s** (`Attack_1 → Attack_2`, `Attack_2 → Attack_3`, `Attack_3 → Attack_4`, fixed duration; was 0.42 s until
  spec-sword-combo-mocap-fit). Shared by every weapon and by NPCs. Older notes in these docs that say "the 0.42 s combo
  blend" describe measurements made before the change.
- **Foot IK is on for `Attack_1/2/3/4_State` and `LockOn Locomotion`**, off on the other states. Off, Unity's Humanoid
  retarget does not keep a Mixamo clip's feet where the source has them on the Player (the sword pack: stance 14 cm
  shorter, a planted foot wandering 5–9 cm); on, the feet land on the source's positions. A clip fitted in Blender
  space (`mixamo_motion_fit.py`) needs it on. The unarmed clips were tuned with it off and shift by up to 11 cm with it
  on (accepted on look, 2026-12-03).
- **Chaining clips with planted feet.** A planted foot stays put through a crossfade only if both clips hold the same
  foot position *relative to the root* for the whole blend (slide speed = blend rate × the difference). So: (1) match
  the next clip's first frame to the previous clip's window pose in **FBX-origin** coordinates: Unity anchors a
  clip's first frame on the file origin, not on the body, and the root then follows the centre of mass, arms included;
  (2) the next clip must not shift its weight before the blend is over; (3) the previous clip must hold its pose from
  the window open to the end of the latest blend. A foot in the air during the blend is free.

- **Attack transitions use `interruptionSource = Destination`** (every Base attack-state transition + AnyState →
  `Attack_1`; tested). **Never `None` on the Base Layer**: a non-interruptible transition blocks AnyState too, so a dodge,
  stagger or death waited out the whole 0.42 s combo blend (measured with a manual `Animator.Update` loop). **Never
  `Source` on combo transitions**: with `Source`, the old step-2 Uppercut's (1.33 s) 0.42 s blend to Attack_3, requested at
  ComboWindowOpen (0.63), was cancelled by `Attack_2 → CombatIdle` (now `→ LockOn Locomotion`) at exit time 0.89, so step 3 never
  played. When adding/retiming combo clips, check `requestTime + blendDuration < exitTime` (normalized),
  or keep the combo transition at `Destination`.
- **Plain hits don't interrupt attacks:** `GetHit` (no clip yet) is reached from `LockOn Locomotion` only, never from
  AnyState, and `HumanoidAnimationBridge.TriggerGetHit` skips while Base is in a full-body state (a latched trigger would
  fire once the swing ends). Death stays safe via `EntityBrain.TransitionToDead → EndAttack` + the ragdoll.
- **Stance reactions and death interrupt attacks (AI + Player):** AnyState → `Death`, `KnockedDown` → `GettingUp`
  (`KnockDown`), `Stagger_1/2` (`Stagger` + `StaggerIndex` 0/1), all listed before AnyState → `Attack_1`; exit →
  `LockOn Locomotion`. Clips: `Combat/Unarmed/stagger 1/2.fbx` (placeholder for every weapon), `Combat/knocked
  down.fbx` → `Combat/getting up.fbx` — Humanoid, root rotation / Y / XZ baked into pose (NPC Animators have
  `applyRootMotion` off; so does the Player). Both read through a rest-pose avatar (`Combat/BAKE_RECIPES.md` → *Mixamo "without
  skin" avatars*). `GettingUp → LockOn Locomotion`: exit 0.75, 0.5 s, so idle is reached at 2.53 s, before `getUpDuration`
  (2.7 s) gives control back; interruption `Destination`, or a knockdown waits out the blend. The Player sets them through `PlayerStance` → `PlayerStateManager` →
  `PlayerAnimationDriver` (`Scripts/Player/PLAYER_STATES.md` → Stance).
- **Unconscious** (spec-unconscious-knockout): AnyState → `Unconscious` (`KnockDown` + `IsUnconscious`, listed just before
  AnyState → `KnockedDown`, which now requires `IsUnconscious == false`). `Unconscious` plays the same `Knocked Down` clip
  (non-looping → holds the last, on-the-ground frame) and goes to `GettingUp` on `IsUnconscious == false` with **no exit
  time** (an exit-time transition with a condition is unreliable past the end of a non-looping clip). Tag `FullBody`. Written
  only through `HumanoidAnimationBridge.SetUnconscious(bool)` (false also drops an unconsumed `KnockDown`).
- **PickUp** (spec-knockout-gold-looting): Base Layer `LockOn Locomotion → PickUp` on the `PickUp` trigger (0.25 s), `PickUp →
  LockOn Locomotion` at exit time 0.9 (0.4 s). Tag `FullBody`. Clip `Animations/picking up.fbx` trimmed to frames 15–165
  (5 s; lowest point / grab at 1.75 s), root rotation / Y / XZ baked into pose. Timings mirrored in `CombatConfigSO`
  `knockoutLootGrabTime` / `knockoutLootClipDuration` — re-measure both if the trim changes. Written only through
  `HumanoidAnimationBridge.PlayPickUp()` (NPC knockout loot; the player doesn't use it yet).
- **Talking gestures** (spec-dialogue-talking-gestures, NPCs only): **UpperBody** `Gesture_<clip>`, one state per clip of
  `Animations/Gestures/`, tag `Gesture`, no incoming transition (`HumanoidAnimationBridge.PlayGesture` crossfades to the
  state); exits: end of clip → `LockOn Locomotion`, `IsInCombat` → `CombatIdle`. **Built by `Tools/Characters/Build Dialogue
  Gestures`** (`Editor/Characters/DialogueGestureBuilder.cs`), never by hand: it imports the clips, makes the corrected
  copies, rebuilds the states, measures the reaches and fills `Data/Config/DialogueGestureSet.asset`. Adding a clip:
  `Art/Characters/Humanoids/CLAUDE.md` → *Talking gesture clips*.
- **Crowd clips** (spec-arena-fights-7-crowd, NPCs only): **UpperBody** `Crowd_<clip>`, one per clip of `Animations/Crowd/`,
  tag `Gesture` (so `UpperBodyWeight` gives them the arms), same exits as the talking gestures. **Built by
  `Tools/Characters/Build Crowd Clips`**, which removes only `Crowd_` states (the dialogue builder removes only `Gesture_`
  ones: never give one the other's prefix). Played through `EntityBrain.PlayCrowdClip` → `HumanoidAIAnimationDriver`,
  which keeps the dialogue gesture player from cutting a crowd clip short.
- **Standing idles** (spec-npc-standing-idles, NPCs only): **UpperBody** `Idle_<clip>`, one per clip of `Animations/Idles/`, built like the
  crowd clips by `Tools/Characters/Build Idle Clips` (removes only `Idle_` states) and played the same way.
- **Turns in place** (spec-dialogue-turn-in-place, NPCs only): **Base** `Turn_<clip>`, one state per clip of
  `Animations/Turning/`, **no tag**, no incoming transition (`HumanoidAnimationBridge.PlayTurn` crossfades to it: the player
  shares the controller and must never enter one). Motion = 1D tree on `TurnAmount`: the clip's copy that steps on the spot
  (0) → the clip (1); speed × `TurnSpeed`; Foot IK on. Exits → `LockOn Locomotion`: end of clip, `IsInCombat`. Never blend a
  90° clip with a 180° one: they start on opposite feet. **Built by `Tools/Characters/Build Turn In Place`**
  (`Editor/Characters/TurnInPlaceBuilder.cs`), never by hand; it also fills `Data/Config/TurnInPlaceSet.asset` (measured angle
  and progress). Adding a clip: `Art/Characters/Humanoids/CLAUDE.md` → *Turn clips*.
- **Drink** (spec-potion-drink-animation, player + NPCs; NPCs also play it to **eat** after a fight — no eating clip,
  spec-npc-post-fight-recovery): **UpperBody** `Drink_State` (tag `UpperBodyAction`, speed 1.5),
  AnyState → it on `IsDrinking` (0.2 s, no self-transition); exit on `IsDrinking == false` → `LockOn Locomotion` /
  `CombatIdle` by `IsInCombat` (0.25 s, like `Block_State`). Legs keep walking. Clip `Animations/drink potion.fbx` trimmed to
  frames 57–177 (4 s, **left hand** drinks — the sword hand stays free), root rotation / Y / XZ baked. Timings mirrored in
  `CombatConfigSO` `drinkHealTime` 1.55 s (head tilted back) / `drinkDuration` 2.5 s (arm lowered) at speed 1.5 —
  re-measure both if the trim or the state speed changes. Written only through `HumanoidAnimationBridge.SetDrinking`.
- **Execute** (spec-execute-unconscious-npc, player only): AnyState → `Execute` on `IsExecuting` (0.15 s, no self-transition),
  listed after `Swim Locomotion`, just before AnyState → `Attack_1`; `Execute → LockOn Locomotion` on `IsExecuting == false`,
  no exit time, 0.2 s (cancel and normal end — `PlayerExecution` clears the bool at the `ExecuteEnd` event). Clip
  `Combat/execute stomp.fbx` (`Execute Stomp`), tag `FullBody`. Written only through `HumanoidAnimationBridge.SetExecuting`.
  NPCs never set it (their receiver has no `ExecuteImpact`).
