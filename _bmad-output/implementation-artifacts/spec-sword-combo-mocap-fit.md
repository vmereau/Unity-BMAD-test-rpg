---
title: 'One-handed sword: 3-hit combo from sword mocap, cut to the strike and stance-fitted like the unarmed combo'
type: 'feature'
created: '2026-12-03'
status: 'done'
baseline_commit: 'bf37284e'
context:
  - '{project-root}/Assets/_Game/Scripts/Combat/PLAYER_COMBO.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Animations/Combat/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
  - '{project-root}/Tools/Blender/README.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-sword-shield-take-combo.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The sword combo plays three standalone Mixamo attacks (1.5–3.0 s each) that lunge, step back to the idle and were never fitted to each other; the finisher is a leap. The user rejects it on look: feet slide, transitions are rough, the sword position may be off. The Meshy attempt before it had matched stances but no blade weight. Only the unarmed combo is accepted: short clips, forward-only travel, each start fitted to the previous clip's combo-window stance.

**Approach:** Keep sword mocap as the source (real blade weight and wrist) and give it the unarmed treatment in Blender: pick three grounded strikes, cut each to wind-up → cut → short settle, remove the step back, fit each start stance to the clip it chains from and the finisher's end to the sword idle. Build and show hit 1 alone first; hits 2–3 only after the user accepts it.

## Boundaries & Constraints

**Always:**
- Sources: Mixamo sword clips already on disk (`one handed/`, `one handed/sword and shield/`, `Assets/mixamo packs/Sword and Shield Pack/`). Grounded only: both feet on the ground through the strike, hips rise < 0.10 m, no spin.
- Combo: (1) diagonal down-cut, (2) horizontal or rising cut back, (3) grounded overhead or thrust (finisher).
- Each fitted clip: 1.0–1.4 s; hit window opens ≤ 0.50 s after state enter (≤ 0.60 s finisher); travel forward only (clip end ≥ its furthest point − 0.05 m); targets in a chain 0.40 / 0.40 / 0.60 m ± 0.08.
- Stances: hit 1 starts in `sword shield idle`; hits 2–3 start within 5 cm per foot (root-relative) of the previous clip at the middle of its combo window; hit 3 ends within 5 cm of the idle stance. Planted-foot slide ≤ 3 cm in clips and crossfades.
- Same runtime as today: clip root motion (`rootMotionScale` 1 on all three steps, root XZ unbaked, rotation and Y baked on Original), four events on hits 1–2, three on the finisher, timed on the blade on the Player rig; every window closes before its state's exit time.
- Fits are reproducible: one JSON config per clip in `Tools/Blender/configs/sword/`; the three unarmed configs still reproduce their FBX with 0 difference.
- Sword NPCs play the same clips on scripted `attackSteps` tuned to the player's in-chain travel.
- The axe, two-handed, bow and unarmed combos do not change. The three current sword clips stay in the project, unreferenced, for a revert.

**Ask First:**
- **Checkpoint 1 — after hit 1 plays in game** (single cut from the idle and back, before hits 2–3, tuning or docs): the user judges it. Report with it: the source clip chosen for each hit, and foot slide with Foot IK off / on. Rejected → stop, report, change nothing else.
- **Checkpoint 2 — after the three-hit chain first plays**, before docs.
- Keeping Foot IK on, or a combo blend other than 0.42 s: both live in the shared controller and change the unarmed combo and NPCs. Test them, show the numbers, the user decides.
- Changing the sword's `drawnPose` or re-aiming the wrist (`blade_aim`) if the blade reads wrong in the hand.
- Damage, stance, stamina values; `comboPressBufferTime`.

**Never:** Meshy generations or any paid asset; new runtime IK or constraint components; `applyRootMotion` or root motion for NPCs; events on files still inside `Assets/mixamo packs/`; new attack states or a second controller for the sword.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Single cut | Sword, one press, no chain | Hit 1 plays, stays forward, blends to the idle with no leg snap (foot jump ≤ 5 cm in the exit blend) | Re-fit the end stance |
| Chain, buffered and latest press | Three presses | Three clips, travel within targets, never backward, sideways ≤ 8 cm, slide ≤ 3 cm | Re-fit start match / travel |
| Shield | Round or kite in the off-hand | Shield-to-blade ≥ the idle's own value outside the first 0.1 s of a blend | Report |
| Cancels | Dodge, block, jump, recovery move / restart on each step | Movement stops that frame, hitbox closed | N/A |
| Other weapons | Axe, two-hander, bow, fists | Clips, steps and timings unchanged | N/A |
| NPC | Sword guard, 1–3 hits | New clips on scripted steps, path within 10 cm of the player's | Tune `attackSteps` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/` -- `AttackLeft` / `AttackOverhead` / `AttackThrust` (in place, used by the axe: copy, never edit), `Sword_AnimatorOverride` (keys `lead jab step` / `hook step` / `uppercut step`)
- `.../one handed/sword and shield/` -- current combo (`slash`, `slash (3)`, `sword shield overhead`), `sword and shield idle` (start / end stance), import template `.meta`
- `Assets/mixamo packs/Sword and Shield Pack/` -- untracked candidates: `attack` … `attack (4)`, `slash (2)`, `slash (5)`
- `Tools/Blender/meshy_motion_fit.py` -- travel scale, `start_match` / `end_match`, `time_map`, `backtrack_scale`, leg IK; SMPL-H bone names only today
- `Tools/Blender/mixamo_retime.py`, `unarmed_foot_step.py` -- Mixamo-skeleton handling (units detection, leg IK, pole calibration)
- `Tools/Blender/meshy_motion_measure.cs`, `sword_blade_measure.cs`, `sword_combo_play_measure.cs`, `action_root_motion_analyse.py` -- measurement harness
- `Assets/_Game/Data/Items/Weapons/Archetypes/Archetype_OneHandedSword.asset` -- `attackSteps` (0.52 / 0.39 / 0.78, scale 1)
- `Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller` -- Attack_1/2/3 states (`m_IKOnFeet` 0 on all 49 states), combo transitions 0.42 s, exits 0.81 / 0.89 / 0.90
- `Assets/Tests/EditMode/SwordShieldComboTests.cs` -- clip, event, archetype and override asserts

## Tasks & Acceptance

**Execution:**
- [x] Measure candidates on the Player rig (edit mode) -- per clip: strike start / hit / end, root travel curve, hips height, feet contact, blade path -- pick three by the grounded rule, record the table in this spec
- [x] `Tools/Blender/meshy_motion_fit.py` (or a sibling `mixamo_motion_fit.py` sharing its functions) -- accept the Mixamo skeleton and centimetre exports -- same fit on mocap sources
- [x] `Tools/Blender/configs/sword/mocap_cut.json` → `one handed/sword and shield/sword cut fit.fbx` (+ `.meta`) -- trim, forward-only travel, start / end on the idle stance, events -- hit 1
- [x] `Sword_AnimatorOverride.overrideController` + `Archetype_OneHandedSword.asset` step 1 -- wire hit 1 only
- [x] Play measure hit 1, Foot IK off / on (temporary toggle) -- **Checkpoint 1 (HALT)**
- [x] `configs/sword/mocap_cut2.json`, `mocap_finisher.json` → `sword cut 2 fit.fbx`, `sword finisher fit.fbx` -- start matched to the previous window, finisher ends on the idle -- hits 2–3
- [x] Override keys 2–3, archetype steps 2–3 (NPC distances = in-chain travel) -- wiring
- [x] Play measure the matrix rows (single cut and chain measured at both blends; shield, cancels, NPC, other weapons only partly: see Implementation Notes), with the 0.42 s blend and one shorter value (temporary) -- **Checkpoint 2 (HALT)**; apply only what the user accepts
- [x] `Assets/Tests/EditMode/SwordShieldComboTests.cs` -- new clip names, lengths, events before exits, stall gaps, Foot IK and blend, NPC steps -- regression net (travel is measured in play, not asserted)
- [x] Docs -- `Combat/CLAUDE.md`, `BAKE_RECIPES.md`, `PLAYER_COMBO.md`, `Controllers/CLAUDE.md`, `attack-pipeline.md`, `Tools/Blender/README.md`

**Acceptance Criteria:**
- Given a sword, when three attacks chain, then the three fitted clips play, the player only moves forward, and the finisher keeps its stance bonus and recovery cancel.
- Given the user rejects a checkpoint, when work stops, then the sword plays the previous combo and nothing shared has changed.
- Given the EditMode suite, when run, then it passes.

## Implementation Notes

**Candidates (Player rig, edit mode, 2026-12-03).** Kept: `sword and shield slash` (down-cut, hit 1) and `slash (3)`
(rising cut, hit 2): both feet down, hips rise ≤ 0.12 m, hips yaw within ±65°. Finisher candidate: `AttackThrust` (in
place, grounded, tip 1.43 m ahead at 0.83 s). Rejected: `slash (4)` and `attack` (leaps, feet up to 1.1–1.7 m),
`attack (2)`, `attack (3)`, `AttackOverhead` (full spins), `slash (5)` (crouched, hips 0.45 m), `attack (4)` (a 1 s
flourish, tip never ahead), `AttackLeft` (hips twist 133°); `slash (2)` and `kick` are not imported as Humanoid.

**Foot IK is the main finding.** Every state of `Humanoid_Template.controller` has Foot IK off. Off, Unity's Humanoid
retarget does not keep the source's foot positions on the Player: `sword and shield slash` shows a stance 14 cm shorter
and its planted lead foot wanders 5–9 cm; on, that foot stays on one spot (0 cm) from landing to the step back. The
fit is done in the source's space, so the fitted clip needs Foot IK on (off: the lead foot slides 13 cm at the end).

**Hit 1 — `sword cut fit.fbx`** (`mixamo_motion_fit.py` + `configs/sword/mocap_cut.json`): wind-up × 1.25, cut at real
time, recovery × 1.5, last 0.2 s held; the source's step back is dropped (feet pinned from the end of the cut), feet
kept in their lanes, rear foot follows 10 % less. 1.40 s. Events: hit 0.45–0.63 s, window 0.65–1.05 s (exit at 1.13 s).
In play (flat ground, Foot IK on for `Attack_1/2/3_State` and `LockOn Locomotion`, temporary): lead foot within 1.1 cm
and rear foot within 2.7 cm from their landing to the end of the exit blend; root peak 0.53 m, end 0.25 m, sideways
peak 0.18 m (the body leans into the cut, the hips stay within 4 cm of the line), end 0.01 m.

**Deviation to accept or reject at checkpoint 1:** the clip ends 0.28 m behind its furthest point (constraint: 0.05 m).
The feet do not step back: the weight settles from the lead leg back to the idle stance, which stands 0.27 m ahead of
the start. A chained hit starts from the lunge, before that settle.

**Checkpoint 1 (2026-12-03): accepted.** The user keeps Foot IK on (attack states and `LockOn Locomotion`), accepts
the weight settling back after a single cut, and a grounded overhead from `AttackThrust` as the finisher.

**Hits 2–3.** `sword cut 2 fit.fbx` (`mocap_cut2.json`, from `slash (3)`): the source's step through with the right
foot is scaled to a gather step (65 %), the lead foot never moves; 1.40 s, hit 0.42–0.65 s, window 0.67–0.80 s.
`sword finisher fit.fbx` (`mocap_finisher.json`, from `AttackThrust`, which comes down from above: an overhead cut):
the lead foot is given a 0.57 m step during the wind-up (the source has none), the rear foot stays; 1.37 s, hit
0.52–0.66 s. Hit 1's window now closes at 0.80 s (before its weight settles).

**What a seam needs (learned the hard way).** A planted foot stays put through a crossfade only if both clips hold the
same foot position relative to the root for the whole blend. Three consequences: (1) Unity anchors a clip's first frame
on the FBX origin, not on the body, so the start match is written around the origin (feet moved back, hips left where
the source has them); (2) the next clip must not shift its weight before the blend is over (hips held, a small counter
shift against the sword arm's swing); (3) the previous clip must hold its pose from the window to the end of the blend
(`part_time_map`).

**Combo blend: 0.42 s cannot do this, 0.20 s can** (play, flat ground, Foot IK on, same clips):

| Seam / measure | blend 0.42 s | blend 0.20 s |
|---|---|---|
| Lead foot, hit 1 → 2 (earliest / latest press) | 9 cm / 17 cm | 2 cm / 2 cm |
| Rear foot, hit 2 → 3 (earliest / latest press) | 10 cm / 19 cm | 2 cm / 2 cm |
| Chain travel, end (earliest / latest press) | 0.63 / ~0.5 m | 0.88 / 0.87 m |
| Exit to the idle after 1, 2, 3 hits | — | ≤ 3 cm per foot |
| Unarmed chain travel (Foot IK on) | 1.22 m | 1.34 m |

In-chain root travel at 0.20 s: 0.51 / +0.17 / +0.28 at the strike (0.20 kept), against targets 0.40 / 0.40 / 0.60. The
sources keep the lead foot planted in hits 2–3; more ground would need invented steps. NPC `attackSteps` are set to
0.51 / 0.17 / 0.21. The controller currently holds 0.20 s on `Attack_1 → 2` and `Attack_2 → 3` (was 0.423): shared,
the user decides at checkpoint 2. Not measured yet: shield-to-blade, cancels, an NPC's path.

**Checkpoint 2 (2026-12-03): accepted.** The user keeps the 0.20 s combo blend for every weapon and accepts the
shorter travel. Matrix rows left partly unmeasured: shield (round shield through hits 1–2 only: the blade crosses the
shield box 0.12 s into hit 2, idle clearance 0.10 m; kite shield and finisher not measured — the play harness did not
start its attacks reliably), cancels (no code changed; not re-measured in play), NPC path (steps set from the player's
travel, not play-measured), axe / two-hander / bow with the 0.20 s blend (not measured).

**Review (2026-12-03, three reviewers).** Patched: travel figures stated consistently (0.28 m to the finisher's strike,
0.20 kept), the over-claimed "settle ends before the exit" line, config validation in `mixamo_motion_fit.py` (unknown
keys, `part_time_map`, offset shape), tighter tests (every combo transition, per-step NPC distances, hit after the
0.2 s blend). EditMode suite: 2,624 / 2,624 before the review patches, re-run after them.

**Deviations from the frozen constraints that were shown but not each accepted by name:** kept sources rise the hips
up to 0.12 m (rule: < 0.10); hit 1's root leans 0.18 m sideways (rule: ≤ 8 cm; the hips stay within 4 cm); hit 1 travels
0.51 m (target 0.40 ± 0.08); the finisher gives 0.08 m back as it settles (rule: 0.05); the blade crosses the round
shield for a moment early in hit 2. **Behaviour change to know:** the combo windows now close at 0.80 s, so a press
between 0.80 s and the exit (1.13 / 1.25 s) restarts at hit 1 instead of chaining (before: chained until 1.18 / 1.45 s).

## Design Notes

Why this differs from the two failed attempts: the Meshy combo had the fit but a weaponless source; the pack combo had the source but no fit and whole idle-to-idle clips. The buffered press fires at the window open, so the seam of a chained clip is the same every time: match the start to that pose first, then check the latest press.

Removing the step back: end the clip at the settle after the cut (`time_map` hold or `backtrack_scale` 0), then `end_match` moves the feet onto the next stance while they are light.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all green
- `read_console` after each reimport -- expected: no errors

**Manual checks:**
- `sword_combo_play_measure.cs` + `action_root_motion_analyse.py`: travel, backward frames, slide, crossfade jumps
- `sword_blade_measure.cs`: blade path, shield-to-blade
- The user's look at both checkpoints

## Suggested Review Order

**The seam rule and the shared controller**

- Why the blend is 0.20 s and Foot IK is on: the rule every chained clip follows
  [`CLAUDE.md:186`](../../Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md#L186)

- The shared controller: four `m_IKOnFeet`, two combo transition durations
  [`Humanoid_Template.controller`](../../Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller)

**The three clips**

- Clip table, footwork, travel, short windows and what a late press does
  [`CLAUDE.md:71`](../../Assets/_Game/Art/Characters/Humanoids/Animations/Combat/CLAUDE.md#L71)

- Hit 2: start match around the FBX origin, counter shift, hold through the window
  [`mocap_cut2.json:1`](../../Tools/Blender/configs/sword/mocap_cut2.json#L1)

- Finisher: the invented lead-foot step and the end on the idle stance
  [`mocap_finisher.json:1`](../../Tools/Blender/configs/sword/mocap_finisher.json#L1)

- Hit 1: retime and pinned feet
  [`mocap_cut.json:1`](../../Tools/Blender/configs/sword/mocap_cut.json#L1)

**The fit tool**

- Wanted hips and ankle positions: scaling, part time maps, offsets, planting
  [`mixamo_motion_fit.py:159`](../../Tools/Blender/mixamo_motion_fit.py#L159)

- Config validation added in review
  [`mixamo_motion_fit.py:91`](../../Tools/Blender/mixamo_motion_fit.py#L91)

**Wiring, tests, docs**

- Override keys now point at the fitted clips
  [`Sword_AnimatorOverride.overrideController`](../../Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one%20handed/Sword_AnimatorOverride.overrideController)

- NPC scripted steps set to the player's chain travel
  [`Archetype_OneHandedSword.asset:33`](../../Assets/_Game/Data/Items/Weapons/Archetypes/Archetype_OneHandedSword.asset#L33)

- Foot IK, blend, window and NPC-step asserts
  [`SwordShieldComboTests.cs:164`](../../Assets/Tests/EditMode/SwordShieldComboTests.cs#L164)

- Recipes per clip and the re-fit checklist
  [`BAKE_RECIPES.md:203`](../../Assets/_Game/Art/Characters/Humanoids/Animations/Combat/BAKE_RECIPES.md#L203)

- Running the fit and its gotchas
  [`README.md:112`](../../Tools/Blender/README.md#L112)
