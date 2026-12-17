---
title: 'Get-up and knocked-down clips: true rest pose, softer return to idle'
type: 'bugfix'
created: '2026-12-17'
status: 'done'
baseline_commit: '660b021cea94b3a54ef0615d4fa7ef42e0e9eafa'
context:
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Animations/Combat/BAKE_RECIPES.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Playtest 2026-12-16 note 5: a humanoid that gets up stays about a second with the chest pushed out and the arms bent behind, then snaps to idle. Measured cause: `getting up.fbx` has no skin, so Unity built its avatar on the clip's first frame (crouched on the ground) and every later frame inherits that error. `knocked down.fbx` has the same fault, milder (a leg held in the air while lying).

**Approach:** Give both clips an avatar built on the file's real T-pose, with the project's existing recipe, then let `GettingUp` blend to idle earlier and longer.

## Boundaries & Constraints

**Always:**
- Same clips, names, lengths (2.70 s / 2.13 s), GUIDs, file IDs and root-bake flags: the controller and `Sword_AnimatorOverride` references stay valid.
- The return to idle is over before `getUpDuration` (2.7 s) ends, so nobody walks or fights mid-blend.
- Player and NPCs share the states: both must look right.

**Ask First:** changing `getUpDuration`, `unconsciousDuration` or the player's knockdown duration; replacing a clip.

**Never:** touching other clips' avatars (sword and block stances are matched through theirs); hand-keyed corrections; the uncommitted talking-head files; the ~1 m slide of the body when the get-up starts (separate, logged as deferred).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Knockout recovery | `IsUnconscious` true → false | rises with feet on the ground, chest neutral, eases into idle | N/A |
| Stance knockdown | `KnockDown` only | `KnockedDown → GettingUp` → idle, same look | N/A |
| Armed or in combat | `IsInCombat` true at the end | carry pose fades in with the blend, no pop | N/A |
| Hit, death while getting up | AnyState → `Death` / `KnockedDown` | still interrupts as today | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Characters/Humanoids/Animations/Combat/getting up.fbx.meta`, `knocked down.fbx.meta` -- importer skeleton (the fault)
- `Tools/Blender/mixamo_rest_pose.py`, `mixamo_rest_avatar.cs` -- existing recipe, used with other names only
- `Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller` -- `GettingUp → LockOn Locomotion` (exit 0.9, 0.25 s)
- `Assets/Tests/EditMode/HumanoidTemplateControllerTests.cs` -- controller contract tests

## Tasks & Acceptance

**Execution:**
- [x] `getting up.fbx.meta`, `knocked down.fbx.meta` -- write the rest-pose skeleton through the recipe -- root cause
- [x] `Humanoid_Template.controller` -- `GettingUp → LockOn Locomotion`: exit 0.75, 0.5 s (ends at 2.53 s), interruption `Destination` -- softer return
- [x] `HumanoidTemplateControllerTests.cs` -- test: the blend ends before `getUpDuration`; test: both clips' spine muscles are not zero on their first frame (first-frame avatar signature) -- regression
- [x] `BAKE_RECIPES.md`, `Controllers/CLAUDE.md` -- record the two clips and the timing -- docs
- [x] `deferred-work.md` -- the 1 m slide at get-up start -- found, not fixed here

**Acceptance Criteria:**
- Given an NPC getting up, when upright (1.4–2.5 s), then UpperChest Front-Back is below 0 (today +0.5) and the lowest body point stays within 5 cm of the ground (today −19 cm).
- Given the same in Play mode in StartingTown, when Tam is knocked out and recovers, then no chest-out hold shows and he resumes his routine.
- Given the player knocked out by an NPC, then the player gets up the same way and regains control as before.

## Spec Change Log

- 2026-12-17, during implementation: `GettingUp → LockOn Locomotion` also gets interruption source `Destination` (was `None`). With `None` a knockdown waits out the blend, and the blend is now 0.5 s instead of 0.25 s.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: no new failures against the run before the change

**Manual checks (if no CLI):**
- Side and front frames of the whole chain, baked meshes (a preview without baking shows a rigid body), before / after.

**Results (2026-12-17):**
- Play mode, StartingTown: Tam and the player each knocked out for 8 s (scripted damage, an NPC as the player's attacker) and recovered. No chest-out hold; idle reached and control back at 2.6 s. Player's lowest body point while upright -4.2 to +1.3 cm (idle itself: -4.2). Tam returned to his idle state, hp kept.
- Play mode, in combat: a bandit (axe and shield) and the neighbour (fists) knocked down mid-fight rise into their guard. The arms come up over 0.15 s (the existing upper-body fade), faster than the 0.5 s body blend.
- Preview, baked meshes, NPC body: lowest point -0.2 to +1.4 cm from 1.0 to 2.0 s; stance knockdown reaches idle 4.58 s after `KnockDown` (lock 4.6 s; with hit-stop on the same hit the blend can outlast the lock by about 0.06 s, was about 0.2 s before this change); a `KnockDown` sent mid-blend enters `KnockedDown` within 0.2 s.
- EditMode: 3738 of 3741 pass; the 3 failures (`GoldLootTests`, 2 × `LakeShoreTests`) are the same as before the change (3721 of 3724).

## Suggested Review Order

- The exit that now starts earlier, lasts longer and can be interrupted.
  [`Humanoid_Template.controller:1834`](../../Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller#L1834)
- Why a first-frame avatar bent the whole clip, and how to spot it.
  [`BAKE_RECIPES.md:259`](../../Assets/_Game/Art/Characters/Humanoids/Animations/Combat/BAKE_RECIPES.md#L259)
- Tests that fail if the timing or either avatar goes back.
  [`HumanoidTemplateControllerTests.cs:389`](../../Assets/Tests/EditMode/HumanoidTemplateControllerTests.cs#L389)
- The 1 m slide at the start of the get-up, left for later.
  [`deferred-work.md`](deferred-work.md)
