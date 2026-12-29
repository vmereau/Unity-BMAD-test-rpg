# Investigation: Humanoid arms rest too close to the body

## Hand-off Brief

1. **What happened.** Confirmed: since the v2 hero body (`887feb4d`, 2026-11-24), Idle, Walking and Running hold the hero's upper arms about 6° closer to the body than before, and about 9–11° closer than the Mixamo source; at rest most of the hand skin is inside the body.
2. **Where the case stands.** Root cause confirmed: `BaseHeroV2Applier.BuildAvatar` saves the model's drooped bind pose as the avatar's T-pose. Swapping only the avatar, in memory, removes the regression in the three clips. No project asset was changed.
3. **What's needed next.** Fix the avatar through `gds-quick-dev`, with a re-check of the poses tuned on the current avatar (see Fix direction), because the avatar moves the arms in every humanoid clip.

## Case Info

| Field            | Value |
| ---------------- | ----- |
| Ticket           | N/A |
| Date opened      | 2026-12-29 |
| Status           | Concluded |
| System           | Unity 6000.6.2f1, Windows 10, edit mode |
| Evidence sources | Unity measurements in a preview scene, captures, editor source, version control |

## Problem Statement

User report: "some kind of issues with the humanoid model rest / walk / run animations, especially with the arms
resting 'kind of' too close to the body".

**The premise holds** for all three animations. The clips are not at fault.

## Evidence Inventory

| Source | Status | Notes |
| ------ | ------ | ----- |
| Joint angles, 3 clips, 6 rig / avatar cases | Available | 16 samples per clip |
| Hand-inside-body ray test | Available | 4 samples per clip, 119–132 hand vertices per hand and sample |
| Captures | Available | [front](humanoid-arms-too-close/sheet_front.png), [side](humanoid-arms-too-close/sheet_side.png); single images in the same folder |
| Avatar T-pose data | Available | read from `Avatar.humanDescription` |
| Version control | Available | `887feb4d` |
| Play mode, with controller and layers | Missing | clips were played alone, without `Humanoid_Template` |
| Outfits | Missing | only the bare body was measured |

## Investigation Backlog

| # | Path to Explore | Priority | Status | Notes |
| - | --------------- | -------- | ------ | ----- |
| 1 | Source, old avatar and current avatar on the same clips | High | Done | Findings 1 and 3 |
| 2 | How the avatar is built | High | Done | Finding 2 |
| 3 | Bulkier outfits (work clothes, leather, grunt armor) | Medium | Open | less clearance expected than on the bare body |
| 4 | Poses tuned on the current avatar | High | Open | belongs to the fix |

## Timeline of Events

| Time | Event | Source | Confidence |
| ---- | ----- | ------ | ---------- |
| 2026-11-16 | Unarmed idle and block guards baked on the old avatar | `6fc16502`, `56424bfc` | Confirmed |
| 2026-11-24 12:33 | Braced one-hand guard added, still on the old avatar | `7895c6da` | Confirmed |
| 2026-11-24 17:27 | v2 body; `Player` and `Humanoid_BaseHero` switch to `BaseHeroV2Avatar.asset` | `887feb4d` | Confirmed |
| After that | Hand, bow, off-hand, shield, ladder and reaping work on the new avatar | see Fix direction | Confirmed (commit order) |

## Confirmed Findings

### Finding 1: the arms are closer than in the source, in all three clips

**Evidence:** preview-scene measurement, left / right. "Out" is the upper arm's angle away from the torso.

| Case | Idle out | Walking out | Running out | Hand skin inside body, Idle |
| ---- | -------- | ----------- | ----------- | --------------------------- |
| Mixamo source | 8.5° / 8.1° | 20.6° / 16.7° | 30.3° / 35.1° | 21% / 22% |
| **Hero today** | **−0.9° / −1.5°** | **11.2° / 7.6°** | **19.8° / 25.6°** | **67% / 98%** |
| v2 body with the old avatar | 5.2° / 4.6° | 17.2° / 13.7° | 26.5° / 31.3° | not run |
| Test A: v2 avatar with the FBX's T-pose | 5.2° / 4.6° | 17.2° / 13.7° | 26.5° / 31.3° | 6% / 31% |
| Test B: v2 avatar with arms exactly level | 8.3° / 7.7° | 20.3° / 16.8° | 29.7° / 34.1° | 14% / 33% |

Hand skin inside the body today: Walking 12% / 0%, Running 28% / 0%. In tests A and B: at most 1%.

### Finding 2: the avatar's T-pose has drooping arms

**Evidence:** `Assets/_Game/Editor/Characters/BaseHeroV2Applier.cs:82-104`; T-pose read from each avatar.

| Avatar | Upper arm below horizontal | Forearm below horizontal |
| ------ | -------------------------- | ------------------------ |
| Mixamo clip | 0.0° | 0.0° |
| Old hero FBX | 4.3° | −4.4° |
| v2 hero FBX (its own avatar) | 4.3° | −4.4° |
| **`BaseHeroV2Avatar.asset` (used in game)** | **13.2°** | **2.8°** |

**Detail:** `BuildAvatar` instantiates the FBX and copies its transforms as they stand (the bind pose) into
`description.skeleton`. That replaces the straighter T-pose stored in the FBX's own avatar.

### Finding 3: the avatar alone produces the regression

**Evidence:** same prefab, same clips, only `Animator.avatar` changed. An avatar rebuilt the way the code does it gives
today's numbers exactly. Test A gives the old avatar's numbers to within 0.1°.

### Finding 4: no test on the avatar covers it

**Evidence:** `Assets/Tests/EditMode/NpcModelPrefabTests.cs:59-108` checks the avatar's path, validity, finger
mapping and which avatar is assigned. No check on its T-pose was found there.

## Deduced Conclusions

### Deduction 1: every humanoid clip on this avatar is affected

**Based on:** Findings 2 and 3.

**Reasoning:** Unity stores humanoid motion relative to the avatar's T-pose. If that reference already droops, arm
angles are applied from too low. `Player.prefab` and `Humanoid_BaseHero.prefab` both use this avatar.

**Conclusion:** the player and the NPCs built on the base hero are affected in talking, combat and activity clips too.
Only Idle, Walking and Running were measured.

## Hypothesized Paths

### Hypothesis 1: body proportions

**Status:** Refuted as the main cause

**Theory:** the hero's proportions bring the arms in, as they did for the unarmed guard's fists.

**Resolution:** with the arms level (test B), the same body matches the source's angles within 1.1°. A small remainder is
possible: the hero's hip joints are wider (12.5% of head height against 10.3%), and the right hand still touches the
body at rest (33% against 22%). That link is not proven.

### Hypothesis 2: wrong avatar T-pose

**Status:** Confirmed

**Resolution:** Findings 2 and 3. Refutation attempts: an avatar rebuilt as shipped (same result as today), and the old
avatar on the new body (regression gone).

### Hypothesis 3: the clips have tight arms

**Status:** Refuted

**Resolution:** on their own character the same clips hold the upper arms 8–35° out.

## Missing Evidence

| Gap | Impact | How to Obtain |
| --- | ------ | ------------- |
| Play mode check | Confirms the look with the real controller and layers | Compare before / after during the fix |
| Outfits | Shows whether thick clothes still touch | Repeat the captures with each outfit |

## Source Code Trace

| Element | Detail |
| ------- | ------ |
| Error origin | `Assets/_Game/Editor/Characters/BaseHeroV2Applier.cs:95-103`, `BuildAvatar` |
| Trigger | the applier's run on the v2 body (`BaseHeroV2Applier.ApplyAll`) |
| Condition | the FBX bind pose is not a true T-pose (upper arms 13.2° down) |
| Related files | `models/base hero v2/BaseHeroV2Avatar.asset`, `Player.prefab`, `Humanoid_BaseHero.prefab` |

## Conclusion

**Confidence:** High

The avatar's T-pose is wrong, and correcting it in memory removes the regression in all three clips. Not checked: the
result in Play and with outfits.

## Recommended Next Steps

### Fix direction

Make `BuildAvatar` pose the arms before recording the skeleton, rebuild `BaseHeroV2Avatar.asset` in place (same GUID),
and add a test on the T-pose. Two possible targets:

- **A, the FBX's own T-pose:** restores the arm angles from before 2026-11-24.
- **B, arms level:** closest to the Mixamo source, but new to this project.

**Side effects to check, either way:**

- Committed after the v2 avatar, so they may shift: hand poses (`2f3945ca`), bow grip and bow idle (`6848e913`,
  `b727e4f9`), off-hand arm layer (`9f102f86`), shield mounts (`19dc5cf0`), ladder contacts (`ae688529`), reaping
  clip (`ea5bed63`).
- Tuned on the old avatar, so A should bring them back to their tuned pose: unarmed idle and block guards
  (`6fc16502`, `56424bfc`), braced one-hand guard (`7895c6da`).
- Attack reach and weapon grips can move with the arms.

`ApplyAll` also rewrites the body mesh and both prefabs, so rebuild the avatar alone or check the diff.

### Diagnostic

None needed for the cause.

## Reproduction Plan

In a preview scene, play `Idle.fbx`, `Walking.fbx` and `Running.fbx` on `Humanoid_BaseHero.prefab` with
`BaseHeroV2Avatar.asset`, then with the avatar of `rigged test hero with textures.fbx`, and compare the upper-arm angles
with Finding 1. After the fix, the first case should give the numbers of test A or B.

## Side Findings

- Two earlier skin-distance metrics gave false readings (about 5 cm of penetration on the source, where the captures show
  none). They were dropped; the percentages above come from a ray test.
