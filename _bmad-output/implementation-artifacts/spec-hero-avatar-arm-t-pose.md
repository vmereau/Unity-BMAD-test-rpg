---
title: 'Hero avatar arm T-pose fix (arms no longer rest inside the body)'
type: 'bugfix'
created: '2026-12-29'
status: 'done'
baseline_commit: 'add37046cec542149ccc02fd1e56d5a040527732'
context: ['{project-root}/_bmad-output/implementation-artifacts/investigations/humanoid-arms-too-close-investigation.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Since the v2 body (`887feb4d`), every humanoid clip holds the hero's upper arms about 6° closer to the body than before; at rest most of the hand skin is inside the thighs. `BaseHeroV2Applier.BuildAvatar` records the drooped bind pose (upper arms 13.2° down) as the avatar's T-pose, instead of the FBX avatar's (4.3°).

**Approach:** Record the FBX avatar's T-pose for the four arm bones, rebuild `BaseHeroV2Avatar.asset` in place, then bring the poses tuned on the wrong avatar back to the look and contacts they were tuned for.

## Boundaries & Constraints

**Always:** Keep the avatar's GUID. Only `LeftArm`, `LeftForeArm`, `RightArm`, `RightForeArm` change in the avatar: the fingers keep the bind pose, because the FBX T-pose turns the finger roots 14–32° and every hand pose and weapon grip was tuned on the current ones. Measure before and after with the same code. Generated clips change only through their own builder. Keep Unity calls short: another session uses the same editor.

**Ask First:** Any change to weapon seats (`drawnPose`, `carryPose`), shield mounts, attack clips or hitboxes. Re-calibrating the bow's arrow line.

**Never:** Run `ApplyAll` (it rewrites the body mesh and both prefabs). Edit `Idle`, `Walking` or `Running`. Level the arms fully (option B). Touch the monster bite session's files.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Idle / Walking / Running | base hero, new avatar | upper-arm angles within 0.5° of test A in the case file | N/A |
| Hands | any hand pose | finger bones' local rotations unchanged (≤ 0.1°) | N/A |
| Torch / shield hold | `LeftArm` layer pose | arm bones within 0.5° of today's pose | re-convert the values |
| Ladder | both climb clips | `LadderClipTests` limits hold (contact and slide < 2 cm) | re-run the builder |
| Avatar rebuild | FBX avatar lacks one of the four bones | throws, asset left as it was | exception names the bone |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/Characters/BaseHeroV2Applier.cs:82` -- `BuildAvatar`, the cause; saves in place with `CopySerialized`
- `Assets/_Game/Art/Characters/Humanoids/models/base hero v2/BaseHeroV2Avatar.asset` -- used by `Player.prefab` and `Humanoid_BaseHero.prefab` only
- `Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs` -- `TorchHold`, `ShieldLowReady` constants, fitted on the wrong avatar
- `Assets/_Game/Editor/Characters/OffhandArmPoseFit.cs` -- `Check` / `Capture` for shields
- `Assets/_Game/Editor/Characters/ClimbClipBuilder.cs` -- `Build`, `Measure` (baseline: contact 1.7 cm, slide 0.8 cm)
- `Assets/_Game/Editor/Characters/ReapClipBaker.cs` -- `Bake`, `MeasureOnly`
- `Assets/_Game/Editor/Characters/HandPoseCapture.cs` -- `bowidle` seat clearance
- `Assets/_Game/Scripts/Combat/BowAimCorrection.cs`, `BOW.md:48` -- arrow line calibrated on the old avatar (2026-10-29 / 11-17)
- `Assets/Tests/EditMode/NpcModelPrefabTests.cs`, `LadderClipTests.cs` -- tests

## Tasks & Acceptance

**Execution:**
- [x] Baseline (no file) -- record with today's avatar: arm bone rotations for torch and shield holds, shield check, reaping reach, bow seat, arrow line, finger rotations, guard fists -- needed for the comparison
- [x] `BaseHeroV2Applier.cs` -- take the four arm bones' rotations from the FBX avatar's skeleton; add `RebuildAvatar()` with a menu item that writes only the avatar -- the fix, and a safe way to apply it
- [x] `BaseHeroV2Avatar.asset` -- rebuild through it -- applies the fix
- [x] `NpcModelPrefabTests.cs` -- the four arm bones match the FBX avatar's T-pose, the finger bones match the bind pose -- regression guard
- [x] `OffhandArmLayerBuilder.cs`, the two `OffhandPoses` clips -- convert both tables so the arm lands where it does today, rebuild -- keeps the torch and shield holds
- [x] `Climb Ladder.anim`, `Climb Top.anim` -- measure; re-run the builder if a limit fails -- keeps hands on the rungs
- [x] `work reap scythe.anim` -- measure; re-bake if the grip moved -- keeps the hands on the scythe
- [x] Bow idle, bow aim, unarmed and braced guards, sword and two-handed idles -- measure and capture before / after; report, ask before changing any
- [x] `PIPELINE.md`, `BAKE_RECIPES.md`, `deferred-work.md` -- the avatar rule, what must be re-fitted when it changes, leftovers

**Acceptance Criteria:**
- Given the rebuilt avatar, when Idle, Walking and Running play on the hero, then the arms hang clear of the torso in the captures and match the matrix.
- Given a torch, a shield, a ladder or a scythe, when its clip plays, then hands and props sit as they did before the fix.
- Given the finished change, when the EditMode tests run, then no test fails that passed before.
- Given `git status`, then no prefab, body mesh or file of another session was changed by this work.

## Spec Change Log

- 2026-12-29, review (three reviewers). No loopback: the intent holds, but two matrix rows ask for more than Unity allows, and the task list missed values fitted on the wrong avatar.
  - **Not met, "Hands" (0.1°):** the avatar's finger bones are unchanged, but Unity derives the finger axes from the arm's T-pose. Thumb tips move 3-5 mm, the others under 2 mm.
  - **Not met, "Torch / shield" (0.5°):** the elbow bends in a slightly different plane. Best fit: elbow and wrist 1.2-1.5 cm, forearm 2-2.6°, upper arm 4.5-5° (mostly twist).
  - **Added:** the three eating clips (re-solved by `seated_eating_clips.py`, hands within 0.2 cm and 0.3° of before) and the harvest basket (moved with the hand; arm 2.2 cm into it, 2.3 before).
  - **Asked, then changed:** the bow's `sheathedPose` (weapon seat). The user chose the hand's angle, moved out of the back. 4 cm out still dipped 1.1-1.3 cm into the bare back, so it sits 5 cm out, as clear as the old seat.
  - Other leftovers: `deferred-work.md`.
  - `Tool_Scythe.prefab` changed by 0.3 mm: the reaping builder writes it with its clip.

## Results

| What | Before the fix | After |
|------|----------------|-------|
| Idle, Walking, Running, bow, guards, sword and two-handed idles | 2-9 cm too close | hands 0.00 cm from the pre-v2 avatar (= test A) |
| Bow arrow line | 1.3° off | `Player.prefab`'s calibrated value again (0.0001) |
| Ladder contact / slide | 1.7 / 0.8 cm | 1.9 / 0.9 cm (7.9 / 10.0 before the re-bake) |
| Shield in the idle | 0-1° off front, 3° from upright | 0-1° off front, 4° from upright, not in the body |
| Bow draw from the back | jump 0 cm | 5.0 cm, 0° (10.4 cm, 17° with the old seat) |
| Bow sheathe | jump 4.9 cm | 9.7 cm (14.9 with the old seat) |
| Reaping, arms' reach | - | 92 % / 76 % |
| Hips, feet, head (127 clips) | - | moved 0.6 cm at most |

## Design Notes

A humanoid pose is stored as muscle values relative to the avatar's T-pose, so changing the T-pose moves every arm that uses existing values. Constant muscles give constant arm rotations: today's rotations can be read back as muscles through the new avatar, an exact conversion with no new fitting. Ladder and reaping clips are solved against real contacts, so their builders redo them.

## Verification

**Commands:**
- Unity EditMode tests (`run_tests`, relevant classes first, then the full set) -- expected: no new failure, no `error CS` in the console

**Manual checks (if no CLI):**
- Before / after captures of the three locomotion clips and the re-checked poses
- In Play (user): walk, run, torch, shield, bow, ladder

## Suggested Review Order

**The avatar fix**

- Four arm bones take the FBX T-pose; missing ones throw before anything is written.
  [`BaseHeroV2Applier.cs:115`](../../Assets/_Game/Editor/Characters/BaseHeroV2Applier.cs#L115)

- Rebuilds the avatar alone: no mesh, no prefab.
  [`BaseHeroV2Applier.cs:92`](../../Assets/_Game/Editor/Characters/BaseHeroV2Applier.cs#L92)

**Poses fitted again**

- Torch and shield tables, closest fit through the new avatar.
  [`OffhandArmLayerBuilder.cs:38`](../../Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs#L38)

- Bow seat on the back: slanted, clear of the body.
  [`Archetype_Bow.asset:19`](../../Assets/_Game/Data/Items/Weapons/Archetypes/Archetype_Bow.asset#L19)

- Harvest basket follows the left hand.
  [`SeatAndToolPrefabBuilder.cs:349`](../../Assets/_Game/Editor/World/SeatAndToolPrefabBuilder.cs#L349)

**Builders that write clips only**

- Both ladder clips solved before either is saved.
  [`ClimbClipBuilder.cs:90`](../../Assets/_Game/Editor/Characters/ClimbClipBuilder.cs#L90)

- Clips from the tables, controller untouched.
  [`OffhandArmLayerBuilder.cs:126`](../../Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs#L126)

**Tests and rules**

- Arms in the T-pose, fingers in the bind pose.
  [`NpcModelPrefabTests.cs:85`](../../Assets/Tests/EditMode/NpcModelPrefabTests.cs#L85)

- What to refit when the T-pose changes.
  [`PIPELINE.md:52`](../../Assets/_Game/Art/Characters/Humanoids/PIPELINE.md#L52)
