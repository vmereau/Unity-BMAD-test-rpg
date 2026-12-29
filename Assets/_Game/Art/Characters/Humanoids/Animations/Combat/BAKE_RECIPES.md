# Combat Clip Bakes — Blender edits and `.anim` bake recipes

> Read when re-editing or re-baking a combat clip: the 2H blade-line Blender edit, the unarmed foot-step leg edit,
> the unarmed idle / block guard bakes, or a two-part draw / sheathe merge. Clip events and timings: `CLAUDE.md`
> (this folder).

---

## 2H blade line (Blender edit of `2hand attack refined` / `2hand attack 2 refined`)

Attack_1 (`2hand attack refined.fbx`): only the left arm, 0.38–0.62, so the blade (left → right hand line, `TwoHandGripConstraint`)
runs horizontal through the cut: pitch +18…+35° → +1…+7°, tip 1.23–1.58 → 0.91–1.11 m. Body and right hand within 2.4 mm.

Attack_2 (`2hand attack 2 refined.fbx`, `configs/2hand_attack_2.json`, `pitch_curve`): left arm only, 0.18–0.69, yaw kept. The source swing was a near-flat descending sweep (blade never raised, flat behind the head at 0.42,
plane tilted 21°, tip above the hands +11…+19° at 0.45–0.50). Refined: blade lifts over the right shoulder from 0.21
(+48° at 0.42, tip 2.6 m), pitch falls monotonically to −38° at 0.605, then eases back to the source by 0.69; plane tilt
42°. Body and right socket within 2.7 mm. Known limit: the hands are at 0.88 m when the blade points forward (0.55), so
the tip passes the centre low (~0.7 m); raising it needs the body / right arm.

### Recipe (weapon line of a 2H clip)

Claude Code Blender MCP (`mcp__blender__*`, Blender 5.2). Script + per-clip configs: `Tools/Blender/` (repo root,
`twohand_blade_line.py`, `configs/2hand_attack_1.json` / `2hand_attack_2.json`, README with the Unity sampling snippet, the
measure → edit loop and the constant vs `pitch_curve` target).
1. Sample the clip in Unity (PlayableGraph on `Player.prefab`, `WeaponSocket` / `LeftWeaponSocket`, per frame); set
   `animator.fireEvents = false` first or the clip events throw NREs into the uninitialised instance (the one NRE from
   `EquipmentVisuals.OnEnable` → `PlayerAnimationDriver.SetInCombat` on instantiation is expected and harmless).
2. Import the FBX in Blender (`automatic_bone_orientation=False`; armature scale 0.01, armature space +Y up, +Z forward,
   −X right); wrap import / export in `temp_override(window=…)` — after `read_homefile` the context has no active object.
3. Key an empty (parented to the armature, armature space) as the left-hand IK target `R − d′ × dist`, `d′` = Unity-measured
   correction applied to the Middle1→Middle1 line; IK on `LeftForeArm` (chain 2, pole from the original elbow, pole angle
   calibrated ≈ 1.5°), influence keyed with a smoothstep ramp; bake LOCAL quats (`convert_space`) only in the window.
4. Hand bones are only a proxy for the Unity sockets (retarget + palm offsets ≈ 10° pitch, distances off by up to 70 %):
   re-measure in Unity and correct per frame — 3 passes reached 0.022 m on the hand distance. Attack_1 final values:
   target pitch +4°, pole angle 1.5°, distance scale per Blender frame 24: 1.69, 25: 1.36, 26–31: 1.07–1.28, others ≈ 1.
5. Export armature-only FBX (baked, no leaf bones, no simplify) at scene fps 30. Copy the source root-bake flags, avatar
   setup, compression and events, but keep the new take (`Scene`) and its frame range (1–56), never the source's.

---

## Unarmed foot step (Blender leg edit, spec-unarmed-attack-foot-step)
The three shipped FBX are **Blender re-exports** whose legs follow the scripted `AttackStep` (each foot world-fixed or
lifted, never sliding); the untouched Mixamo sources are in `Unarmed/old/` (own GUIDs, same import settings, unreferenced
— the edit inputs, and what an in-place user would want). Tool + recipe: `Tools/Blender/unarmed_foot_step.py`
(README → *Unarmed foot step*). Upper body / arms / events / lengths / import flags unchanged; body pose relative to the
hips identical, the whole body shifts 1.8–3.0 cm in the hit windows (Unity re-centres the body on the moved legs).

These three clips are no longer referenced: the combo plays the `* step` clips since spec-action-root-motion-unarmed-combo
(`CLAUDE.md` → Unarmed). The recipe is kept for a revert.

| Clip | Step (m / start / dur, s) | Foot plan (clip time, s) | Planted drift on the Player (unblended) |
|------|------|------|------|
| lead jab | 0.30 / 0.07 / 0.43 | lead push-step 0.10–0.37; rear held, drags up 0.50–0.77 | rear 0.9 cm, lead 0.1 cm (lead creeps ≈ 5 cm f34–39: knee at full extension) |
| Hook | 0.35 / 0.27 / 0.37 | lead step 0.29–0.45 (plants on its f17 spot), rear steps up 0.42–0.62, lead settles 1.50–1.80 | rear 0.8 cm, lead 3.1 cm (f16, just after landing) |
| Uppercut | 0.50 / 0.10 / 0.37 | lead step 0.11–0.27, rear steps up 0.25–0.45 (shuffle) | rear 1.3 cm, lead 2.7 cm (landing frame) |

Hook / Uppercut capture bodies travel only 0.10 / 0.06 m: pinning the rear foot for the whole window over-stretches the
legs, hence the shuffle (user decision). Known limits: the 0.26 s CombatIdle → Attack_1 blend (square idle → bladed jab,
≈ 22 cm rear-foot slide) and the 0.42 s combo blends (the next step runs inside them) still slide the mixed pose
(`deferred-work.md`). NPCs play these clips in place — the step on the spot reads badly until they get the scripted step.

Gotchas:
- **Avatar after a Blender re-export:** the new FBX has an extra `Armature` node, so the source meta's `human` /
  `skeleton` fail ("Avatar creation failed"). Clear both, reimport (Unity auto-maps), then write an explicit description:
  the auto skeleton (keeps the `Armature` / root entries) with every other bone's rest transform and the `human` mapping
  copied from the `old/` importer by bone name (`EditorUtility.SetDirty(importer)` before `SaveAndReimport`, or an
  unchanged-looking description is not saved). The auto rest pose alone round-trips the jab / Hook exactly but not the
  Uppercut (5 cm off at an unedited frame: its Mixamo export is in centimetres and its stored rest skeleton differs); with
  the copied rest transforms all three match the source at unedited frames (0.00 mm).
- Play-mode foot checks: pause + `EditorApplication.Step()` is synchronous (Δt 0.02 s, ignores `captureDeltaTime`); set
  `Animator.cullingMode = AlwaysAnimate` or an unfocused editor never moves the bones; test on open ground (the
  `PlayerAttackStep` ledge probe can stop the capsule early and fake a foot slide).
- A failed import can leave the open `Humanoid_Template` with an empty attack state at runtime: see `../../Controllers/CLAUDE.md` (*Replacing an FBX in place can leave a state playing no clip*).

---

## Unarmed guard idle (`Unarmed Idle Guard.anim`, spec-unarmed-idle-posture-fix)
`CombatIdle` (UpperBody layer) plays **`Unarmed Idle Guard.anim`**, baked from `Unarmed Idle.fbx` (Mixamo, 89 frames,
loop, root rotation baked on Body orientation, Y baked on Original). The FBX itself is unreferenced, but keep it: it's
the bake source. Played raw, the guard looked wrong in game, for two reasons. Distances below are in **body heights**
(head bone height above the feet), measured from the chest bone in player-local space (x right, y up, z forward).
- **Arm proportions:** humanoid retargeting copies the arm *angles* (within 3°), but the Player's forearm/upper-arm ratio
  (1.1) is far shorter than the source rig's (1.7), so the fists sat 0.12 instead of 0.22 in front of the chest.
- **Mask:** `UpperBodyMask` takes the hips from locomotion, which drops the source's forward lean (11.6° → −4.6°).

The bake copies every curve and the clip settings, and adds **constant** muscle offsets: Spine / Chest / UpperChest
Front-Back −0.22; Left Arm Front-Back −0.38, Down-Up +0.42, Forearm Stretch +0.38; Right Arm Front-Back −0.34, Down-Up
+0.11, Forearm Stretch +0.37; Neck Nod Down-Up +0.36, Head Nod Down-Up +0.18 (added with the block guard: the
source looks 36° down, now ~14°). Result on the Player (base `Idle` + mask, mean of t = 0.2 / 1.0 / 1.8 / 2.6 s):
lean 9.7°, fists L (−0.18, 0.03, 0.23), R (−0.04, 0.06, 0.20) vs source (−0.18, 0.03, 0.23), (−0.05, 0.06, 0.20).
Over `Walking` / `Running` the fists keep ≥ 0.18 forward and the shoulder line stays within ±8° (the lean rises to
15–20°, the run's own hip tilt). No committed bake tool: re-bake from `execute_code` and re-fit the offsets by
coordinate descent against the source pose (instantiate the FBX for the target, `Player.prefab` + `AnimationLayerMixerPlayable`
with the mask for the result) if the FBX or the player body changes. The Sword / TwoHanded overrides are keyed on the `.anim`.

---

## Unarmed block high guard (`Unarmed Block Guard.anim`, spec-unarmed-high-guard-block)
`Block_State` (UpperBody) plays **`Unarmed Block Guard.anim`**: a second bake from **`Unarmed Idle Guard.anim`** (so it
keeps the proportion fix, lean, breathing and loop), with more constant muscle offsets. Pose targets:
`Unarmed/refs/high guard front.png` / `high guard side.png` (Gemini, image-to-image from the base hero). Offsets:
- Head: Neck Nod Down-Up +0.36, Head Nod Down-Up +0.18 — the old idle guard looked 36° down (head into the fists).
  **These now live in `Unarmed Idle Guard.anim` itself** (the shipped block clip already contains them): a re-bake from the
  current idle guard adds only the arm offsets below, or the head is raised twice.
- Left: Shoulder Down-Up +0.19, Front-Back −0.03; Arm Down-Up −0.59, Front-Back −0.24, Twist −0.08; Forearm Stretch −0.33;
  Hand Down-Up −0.10, In-Out +0.74.
- Right: Shoulder Down-Up +0.29, Front-Back +0.40; Arm Down-Up −0.48, Front-Back +0.24, Twist +0.17; Forearm Stretch −0.48,
  Twist +0.36; Hand Down-Up +0.24.
Result on the Player (current body; base `Idle` + mask, from the head bone, metres): index knuckles L (−0.05, +0.01, +0.26),
R (+0.07, +0.01, +0.22) — in front of the mouth / chin; elbows L (−0.17, −0.34, +0.05), R (+0.18, −0.35, +0.02).
Over Walking / Running / Walking Backwards the knuckles stay ≥ 0.20 in front of the head bone.
Fitting: coordinate descent per arm (steps 0.1 → 0.02, shoulder offsets capped at ±0.4, every muscle kept within ±1)
on knuckle (weight 3), wrist (1) and elbow (0.5) targets, then front / side renders against the refs. Gotchas:
- Fit fist targets **after** fixing the head pitch: a hanging head moves the face 5–10 cm forward / down into the fists.
- Don't touch the finger curves: the source fingers are already curled past −1 (clamped). "Closing" them to −0.75
  opens the fists. The Mixamo rig has index fingers only, so a fist never looks fully closed.
- Muscle offsets are unbounded in the solver unless capped: an uncapped fit pushed Right Shoulder Front-Back to +2.05.
Re-bake from `execute_code` like the idle guard (copy curves + settings, add the constants) if the idle guard changes.


---

## One-hand braced guard (`one handed/Sword Braced Guard.anim`, spec-one-hand-braced-block)
`Block_State` for a one-hander **without a shield** (Sword override, `ShieldInHand` 0): blade diagonal up-left across the
face line, hilt in front of the right chest, left palm flat behind the blade at mid-length. Source: Meshy text-to-motion
`sword braced guard source.fbx` (prompt log: `MESHY_PROMPTS.md`), armature-only, avatar copied from `Unarmed/meshy smplh
rig.fbx` (like `lead jab step`), root baked, loop. The bake keeps every source curve (spine / neck / head breathing,
loop seam ≤ 0.06 muscle units) and **replaces** both arms with constants (a brace is rigid; the source arms drift 13 cm):
- Right: Shoulder Down-Up −0.812, Front-Back 0.234; Arm Down-Up −0.438, Front-Back −0.207, Twist 0.269; Forearm Stretch
  −0.484, Twist −0.821; Hand Down-Up −0.715, In-Out 0.826. Right fingers (`RightHand.*`, thumb excluded): Stretched −0.8,
  Spread 0 (a fist; the `SwordIdle` values splay the fingers). Thumb from `SwordIdle` at t 0.
- Left: Shoulder Down-Up −0.564, Front-Back −0.429; Arm Down-Up 0.613, Front-Back −0.855, Twist 0.067; Forearm Stretch
  0.303, Twist −0.609; Hand Down-Up −0.159, In-Out 0.049. Left fingers (thumb excluded): Stretched 0.15, Spread 0 (positive
  over-extends: 0.6 looked clawed).
Targets (Player-local, x right, y up, z forward; base `Idle` + `UpperBodyMask`, sword = archetype `drawnPose` in
`WeaponSocket`, blade = `Drawn` +Y, edge = +Z): grip (0.15, 1.32, 0.32), blade (−0.62, 0.68, 0.25), edge forward ⟂ blade,
right elbow (0.28, 1.12, 0.10); left palm centre (lerp hand → middle proximal, 0.6) at grip + 0.42 × blade − 0.045 × edge,
palm normal (cross(thumb − middle, fingers)) along the edge, fingers across the blade (up), left elbow below the palm.
Result: grip within 3 cm, blade within 2°, edge 31° off forward, palm 4 mm; over Idle / Walking / Running the palm stays
on the blade (≤ 4.6 cm from its axis = the contact offset) and the blade ≥ 0.28 m from the head centre.
**Edge forward, not flat forward:** with a one-hand grip the flat-forward orientation is out of reach (edge 100° off,
every wrist muscle at ±1); the classic parry edge is what the wrist allows.
Fitting: random search (600 samples in ±0.9) then coordinate descent (steps 0.2 → 0.012), weights pos / 0.02–0.03 m,
blade / 4–5°, edge / 15–20°, elbow / 0.06 m, plus a penalty for |muscle| > 0.8. Evaluate by writing constant curves into
an in-memory copy of the clip and re-creating its `AnimationClipPlayable` (≈ 4 ms per pose). Gotchas:
- **`HumanPoseHandler.SetHumanPose` does nothing on an instantiated `Player.prefab`** (bones unchanged, Animator enabled or
  not) — `GetHumanPose` works. Fit through clip curves instead.
- **The raw Meshy download doesn't take the shared SMPL-H avatar** ("Transform 'Reference' not found"): strip it first
  (`meshy_motion_fit.strip_source` logic). The Blender MCP session may hold other work: import / export in a temporary
  scene (`bpy.data.scenes.new`, `window.scene = …`) and delete it, rather than running the script's `_clear()`.
- `AnimatorOverrideController.ApplyOverrides` serialises an empty `m_Clips` entry for every unmapped clip: delete the
  null-override entries through `SerializedObject` afterwards.
Re-bake from `execute_code` (copy the source clip, set the constants above, copy `AnimationClipSettings`) if the source or
the player body changes; re-fit if the arms no longer meet the targets.

---

## Two-part draw / sheathe → one baked `.anim`
Draw / sheathe is **one** UpperBody-layer state with one clip, so a vendor draw split in two parts (reach to the back →
bring forward) is merged, not given a second state. No committed bake tool yet — the clips were baked once from `execute_code`. Recipe: for every
`AnimationUtility.GetCurveBindings(part1)` (Humanoid muscle curves) copy part 1's keys, then part 2's keys shifted by
`part1.length + 0.1 s`; set Auto tangents on the two seam keys (smooths the small pose jump); copy part 1's
`AnimationClipSettings` (loopTime off, `stopTime` = total); one `WeaponSwap` event **in seconds** at the middle of the gap
(the hand is at the back there). Re-bake after changing the source parts' import settings. Keep the longest clip under
`CombatConfigSO.weaponSwitchTimeout` (2.5 s at speed 1).

---

## Bow wrist (`Bow/Bow Draw Arrow|Aim Overdraw|Fire Arrow.anim`, spec-bow-hand-grip)
The UpperBody bow states play bakes of the three Mixamo FBX made by **`Tools/Characters/Bake Bow Wrist Clips`**
(`Editor/Characters/BowClipWristBaker`, idempotent, GUIDs kept; rewires the states). The bake copies every curve and the
clip settings and adds **one constant offset set to all three clips** (no wrist turn at the state transitions):
`Left Hand Down-Up` +0.819, `Left Hand In-Out` +0.594, `Left Forearm Twist In-Out` +0.488. Each value is clamped to
±1, or to the source's own value where the clip already goes past it (Draw arrow's In-Out reaches 1.54: 15 keys held).
Why: `Archetype_Bow.drawnPose` puts the handle across the palm (a real grip), which turns the bow ~80° from where the
clips' pronated wrist held it. Fitted (coordinate descent, `HumanPoseHandler`, **restore `bodyPosition` /
`bodyRotation` per sample**) against the previous in-hand orientation over Aim Overdraw: 11° residual (3° on the
limbs' axis). Fire arrow: mean 23°, max 33° (ends 14–16°); Draw arrow ends 11° off (its middle, with the bow low, up to 55°: no target
there). Wrist / forearm-twist muscles don't move the hand bone (0 mm), so `BowAimCorrection`'s arrow line stays
calibrated. Re-fit if `drawnPose`, the clips or the body change.

----

## Bow idle (`Bow/Bow Idle.anim`, spec-bow-idle-compensated-bake)
The bow's `CombatIdle` (through `Bow_AnimatorOverride`) is a bake of the Mixamo `Standing Bow Idle.fbx` made by
**`Tools/Characters/Bake Bow Idle Clip`** (`Editor/Characters/BowIdleBaker`, idempotent, GUID kept; offsets in code).
Why: the source is a side-on stance (hips 63°, shoulders 55°, head forward), and `UpperBodyMask` takes the hips from
locomotion, so unbaked the chest faces −6° and the head −57°. The bake adds constant offsets so that, over the `Idle`
legs, the masked UpperChest equals the source's full-body UpperChest turned to **25° right of the root** (0.3° residual)
and the head equals the source's head turned to forward. Only part of the 58° is given back: the full turn over forward
legs reads as a wrung torso. Turn alone is not enough — the clip's lean was authored for the side-on hips, so the fit
covers Front-Back, Left-Right and Twist (three equal steps on Spine / Chest / UpperChest) and Nod, Tilt and Turn (Head,
Neck at half). Fitted by coordinate descent on bone rotations with `BowIdleBaker.Rig` (the two-layer playable the Animator
runs; `SampleAnimation` can't read a masked layer). `BowIdleBaker.Measure` returns the yaws; a test pins them.
- **The source FBX has no skin, so its avatar must be `Copy From Other Avatar` (`Idle.fbx`).** With `Create From This
  Model` Unity takes the idle pose as the T-pose and every muscle reads ~0 (Head Turn 0.03 instead of −1.34): the clip
  plays as a flat, wrong pose with no error. Check any Mixamo "without skin" download the same way.
- The bow's carry seat and `BowCarry` fingers are fitted on this clip (`Prefabs/Items/Weapons/CLAUDE.md`): re-check
  both (`HandPoseCapture bowidle`, which also renders the body) after a re-fit.

---

## Sword combo fit (`sword cut fit` / `sword cut 2 fit` / `sword finisher fit`, spec-sword-combo-mocap-fit)

`Tools/Blender/mixamo_motion_fit.py` + `Tools/Blender/configs/sword/mocap_cut.json` / `mocap_cut2.json` /
`mocap_finisher.json` (`Tools/Blender/README.md` → Mixamo motion fit). Re-run a config, then `refresh_unity`; the
`.meta` next to each FBX holds the events.

- **Hit 1** (`sword and shield slash`): wind-up × 1.25, cut at real time, recovery × 1.5, last 0.2 s held; feet pinned
  from the end of the cut (`plant_from`: the source's step back is dropped), feet kept in their lanes.
- **Hit 2** (`slash (3)`): wind-up × 1.8, strike at real time; rear foot's step through scaled to 65 %, hips forward
  80 %; start written around the FBX origin (feet 0.27 m back and 0.17 m right, hips eased onto them after frame 6, a
  0.16 m counter shift against the sword arm's swing over frames 1–12); hips and rear foot held through the window
  (`part_time_map`), then they return together.
- **Finisher** (`AttackThrust`, a copy of the motion: the axe still uses the original): wind-up × 1.8, strike at real
  time, recovery × 2.35; a 0.57 m lead-foot step over frames 2–10 (offsets: the source has none), hips lowered 7 cm
  through the strike so the longer stance reaches, hips eased 0.14 m forward in the recovery to end on the idle stance.
- Check after a re-fit: `mixamo_fit_measure.cs` (edit mode, feet and blade), then the stance of each clip's first frame
  against the previous clip's window (root-relative, within 5 cm), then a chain in play
  (`sword_combo_play_measure.cs`): each planted foot within 3 cm through the seams.

## Previous sword finisher ending (`one handed/sword and shield/sword shield overhead.fbx`, spec-sword-shield-take-combo, unreferenced)
`slash (4)` (Mixamo sword-and-shield pack, 2.43 s) ended abruptly in game: `Attack_3_State` leaves at 0.8958 normalized,
while the character was still rising from the landing crouch. `Tools/Blender/mixamo_retime.py` +
`Tools/Blender/configs/sword/sword_shield_overhead.json` resample every bone through a piecewise time map — source frames
1–51 unchanged (wind-up, leap, strike, landing), 51–74 stretched ×1.52 (the rise), then 6 frames held — and export an
armature-only FBX (same export settings as the unarmed / 2H edits). Result: 3.03 s, exit at 2.72 s once standing; up to
the landing it matches the source within 0.2 cm on the Player rig. Unity cannot do this: a `lastFrame` past the take's
end is clamped (and the importer still rescales the normalized events). Import like the other pack clips (Humanoid,
avatar from the model); events in seconds are in `CLAUDE.md` → One handed — sword. `slash (4)` stays as the source.

---

## Torch hold (`OffhandPoses/Torch Hold.anim`, spec-sword-shield-take-combo)
The `LeftArm` layer's clip, written by **`Tools/Characters/Build Offhand Arm Layer`** (`Editor/Characters/OffhandArmLayerBuilder`,
values in code, idempotent). Nine constant left-arm muscles fitted by coordinate descent on the Player rig over
`sword and shield idle` frame 0: hand 0.40 m left / 0.26 m above / 0.14 m ahead of the chest bone, elbow out to the side,
forearm 45° up, fist knuckles near vertical; the shoulder muscles keep the idle's values (fitting them drove Down-Up to
−1). Pose a temp clip through a `PlayableGraph` (`AnimationClipPlayable`) in a preview scene — `HumanPoseHandler.SetHumanPose`
on an Animator instance in edit mode moved no bone. A first fit (hand at waist-front) and this one both met the sword
during attacks (6 cm / 1.7 cm), so attacks release the layer and play the clip's arm (hand ≥ 0.16 m from the blade).
Re-fit if the body, its avatar's T-pose or the idle changes. **Refitted 2026-12-29** for the avatar's arm T-pose
(spec-hero-avatar-arm-t-pose), torch and shield low ready: reading the pose back through the new avatar (`GetHumanPose`) left
4–5° of twist, so the elbow, wrist, forearm and hand were fitted from there: elbow and wrist within 1.5 cm of the old
pose, forearm 2–2.6°, hand 0.5–1.1°, upper arm 4.5–5° (mostly its twist). Longer searches found nothing closer: the elbow bends
in a slightly different plane. The shield's forearm twist is past −1 on purpose:
clips are not clamped, and stopping at −1 put the elbow 3 cm off. `WriteClips()` writes the two clips without rebuilding the controller layer.

---

## Mixamo "without skin" avatars (sword locomotion, spec-sword-drawn-animation-polish)
A Mixamo clip downloaded without skin has no bind pose: Unity builds the avatar on the model's default pose, which is the
clip's **first frame**, and its automatic T-pose only straightens the limbs. A foot that was in the air at frame 0 stays
pointing down in the avatar, so that foot reads wrong for the whole clip (the sword run: left foot 40° out and flat, toes
of the other 1–7 cm in the ground, on all eight locomotion clips). `Copy From Other Avatar` (`Idle.fbx`) does not work
for the Sword and Shield Pack (bone lengths differ, the hips collapse). Fix: read the file's real rest pose in Blender
and write it as the importer's explicit skeleton.
1. `blender -b --factory-startup -P Tools/Blender/mixamo_rest_pose.py -- <out_dir> <fbx>...` → one table per clip.
2. `Tools/Blender/mixamo_rest_avatar.cs` (`execute_code`; set `tables`): checks Unity's default pose against Blender's
   frame 1, turns every bone to the rest pose, puts the toes on the ground, writes `humanDescription.skeleton`.
3. `Tools/Blender/mixamo_feet_measure.cs`: both feet should show the same pitch in stance, toes at or above the ground.
- **The sword idle, block idle and the fitted attacks keep first-frame avatars on purpose**: their stances were matched to
  each other through those avatars (`sword and shield idle (4)` frame 0 equals hit 1's start to 0.01 cm). Don't "fix" one alone.
- **`getting up` and `knocked down` got the same fix** (spec-get-up-clip-rest-pose): `getting up` starts crouched on the ground, so
  its first-frame avatar read that crouch as "straight": once standing, the chest was pushed out and the arms bent behind, and the
  feet sank 19 cm. `knocked down` (also the `Unconscious` pose) kept a leg raised while lying. Signature: every spine muscle is 0 on frame 0. To look at such a clip outside Play, bake the skinned meshes
  (`SkinnedMeshRenderer.BakeMesh`) for each frame: a plain preview render draws a stale, rigid body.
- The 12–21° of foot yaw left in run back, walk back and three strafes is the mocap's own footwork.

## Shield low ready (`OffhandPoses/Shield Low Ready.anim`, spec-shield-grip-categories)
The `LeftArm` layer's second clip (`OffhandArmLayerBuilder.ShieldLowReady`), fitted with
**`Editor/Characters/OffhandArmPoseFit`** (`Fit` / `Check` / `Capture`, called from `execute_code`; base hero in a preview
scene, the same two-layer mix as the Animator) over `sword shield idle calm` frame 0, for a shield on the forearm.
- The shield follows the forearm only, so facing forward means the forearm level across the front. Wrist kept straight
  (`Target.WristLimit` 0.001). Forearm twist ends at −1.06, past its nominal limit. One pose serves both shields.
- Result in the idle: face 0–1° off front, 4° from upright, arm 1.17 m up. Changing a category's `heldPose` means fitting again.
- A constant arm pose turns with the chest: walk −44…−35°, run −82…−32° (idle stands side-on, walk and run square up).
  Fitting the idle 12° to the right gains as much in the walk and loses it in the strafes. A second pose is the real fix.
- `Check` also gives the deepest shield vertex inside the naked body (left arm and shoulder left out), on the shield's real mount.
  **It is a lower bound**: depth is taken to the nearest skin, so a limb the shield passes right through reads as half its
  thickness. In the three sword hits it stayed near 8 cm at every offset tried, and the kite does pass through the right thigh in hit 1.
- A call over ~30 s times out at the MCP while Unity finishes it: one fit or two checks per call.
- `Capture` renders one pose per call (several in one editor frame draw stale skinning).

## Weapon switch leg step (`Sword Draw Step.anim` / `Sword Sheathe Step.anim`, spec-sword-drawn-animation-polish)
Baked by **`Tools/Characters/Bake Weapon Switch Steps`** (`Editor/Characters/WeaponSwitchStepBaker`, constants in code,
idempotent) from frame 0 of `Idle.fbx` and `sword and shield idle (4).fbx`, in the humanoid curves' own space: muscles and
`RootT/Q` eased from one pose to the other, the foot goals rebuilt per frame.
- The two stances differ on **both** feet (left 0.40 m forward, right 0.46 m back, each turned ~55°) with no root travel, so
  each clip is two steps: left then right on the draw, the reverse on the sheathe; 8 cm lift, windows 4–48 % and 52–96 %.
- **Foot goals (`LeftFootT/Q`, `RightFootT/Q`) are stored relative to the body (`RootT` / `RootQ`), in units of the
  avatar's `humanScale`**, not relative to the character root. Design the path in character space
  (`RootT + RootQ * FootT`) and convert each frame back through that frame's body. The playing state needs Foot IK on.
- A source clip with root rotation on Body Orientation / position on Center of Mass plays with its first frame's yaw and
  XZ removed (`Idle.fbx`): `Pose.Read` applies that so the baked clip keeps everything on Original.
- `WeaponSwitchStepBaker.Measure(clip, startClip, endClip)`: lift, the other foot's slide and the distance to both
  stances on the Player rig (all 0.000 m slide / end error at the bake). Lengths 20 / 22 frames (0.667 s / 0.733 s) at
  speed 1 (× 1.5 in game).
  Re-bake when either idle or the player body changes.
