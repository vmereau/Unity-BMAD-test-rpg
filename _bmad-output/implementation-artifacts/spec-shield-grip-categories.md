---
title: 'Shield grip categories: forearm mount, per-shield adjustment'
type: 'bugfix'
created: '2026-12-25'
status: 'done'
baseline_commit: '6fc271d8'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A held shield follows the wrist with one pose shared by both shields. In the sword block it faces 54° right and 21° down (the pose was solved for a block clip that was replaced on 2026-11-25), and in attacks it lies flat and cuts through the thigh. The kite hangs from its carry strap instead of its forearm pad.

**Approach:** Two shield categories, Strapped (kite) and CentreGrip (round), each an asset holding where the shield mounts and its pose there, plus a small position / angle adjustment on each shield. Both categories mount on the left forearm for now. The low-ready arm pose is refitted to the new mount.

## Boundaries & Constraints

**Always:** player and humanoid NPCs share the same code and assets; `ShieldInHand`, block values, back pose and loot behave as before; pose values live in assets, never in `EquipmentVisuals`; editor capture / fit tools read the same mount as the game.

**Ask First:** new or changed animation clips other than `Shield Low Ready.anim`; changing the block or attack clips; changing character prefabs.

**Never:** a true hand-held block pose for the round shield (later work); right-hand shield poses; changes to block balance.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Held, forearm category | shield + drawn one-hander | `Drawn` parented under the forearm of the shield arm, at category pose × shield adjustment | N/A |
| Held, hand category | category mount = Hand | parented to the offhand socket, as before | N/A |
| No category on the shield | `archetype` null | offhand socket, adjustment used as the whole pose | N/A |
| Forearm not found | no humanoid Animator | offhand socket, still counts as held | one warning per equipped shield |
| Sheathed / hands free | weapon not in hand | back socket, `backPose` unchanged | as before |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Items/ShieldSO.cs` -- `heldPose` / `backPose` today
- `Assets/_Game/ScriptableObjects/Items/Weapons/WeaponPose.cs` -- pose struct; `WeaponArchetypeSO` is the precedent for category assets
- `Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs` -- `RefreshShield` / `PlaceShield`
- `Assets/_Game/Editor/Characters/OffhandArmPoseFit.cs`, `OffhandArmLayerBuilder.cs`, `HandPoseCapture.cs` -- fit, build and capture tools that attach a shield
- `Assets/_Game/Data/Items/Shields/` -- the two shield assets

## Tasks & Acceptance

**Execution:**
- [x] `ShieldArchetypeSO.cs`, `ShieldSO.cs`, `WeaponPose.cs` -- category (mount + pose), `archetype` + `heldAdjustment` on the shield, pose composition -- data
- [x] `EquipmentVisuals.cs` -- mount on the forearm bone of the shield arm, fallback to the hand -- runtime
- [x] `Data/Items/Shields/Archetypes/` + both shield assets -- values solved in the real block -- content
- [x] `OffhandArmPoseFit.cs`, `HandPoseCapture.cs` -- attach through the same rule -- tools match the game
- [x] `OffhandArmLayerBuilder.cs`, `Shield Low Ready.anim` -- refitted muscles -- idle / locomotion
- [x] `Assets/Tests/EditMode/ShieldGripTests.cs` -- the matrix, composition, both shields have a category -- regression guard
- [x] folder `CLAUDE.md` files, `deferred-work.md` -- new rules, stale notes removed

**Acceptance Criteria:**
- Given either shield and the sword, when the player or an NPC blocks, then the shield faces within 10° of forward and stands within 10° of upright.
- Given the same, when standing in the combat idle, then it faces within 30° of forward, within 15° of upright.
- Given the sword combo, when any of the three hits plays, then the shield no longer lies flat across the thigh; remaining body clipping is measured and reported.
- Given an axe instead of the sword, when idling and blocking, then the shield stands no worse than before (measured before / after).

## Spec Change Log

- 2026-12-25, found in Play: on the axe the forearm mount turned the block 57° outward (hand mount: −1°). The forearm mount now applies only with weapons that have `fullBodyCombatLocomotion`; others keep the hand socket with the category's `handPose`. The matrix rows "Held, forearm category" (sword) and "Forearm not found" (uses `handPose`) read accordingly. KEEP: the solved forearm poses and the refitted arm pose.
- 2026-12-25, reviews: the low-ready arm pose now counts only with the shield on the forearm (it is fitted for that mount); a visual without a `Drawn` child stays in the hand socket; own warning for a missing forearm bone, only where the forearm was wanted; `OffhandArmPoseFit` refuses a shield that is not on its forearm; `sword_blade_measure.cs` uses the game's mount rule. `Humanoid_Template.controller` changed only by new ids of the rebuilt `LeftArm` layer.

## Results

- Final code, Play, player: both shields with the sword, idle and block, within 2° of forward and upright. NPC (before the last review fixes): within 2°. Axe unchanged: block 0 / −11 / 12, idle 31 / −29 / 72 (yaw / pitch / tilt).
- Hits: no longer flat across the thigh (worst pitch −33°, was −86°), but still cutting the body: about 8 cm or more; the kite passes through the right thigh in hit 1. Kept in `deferred-work.md`.
- Walk and run measured in the edit-mode fit tool only, not in Play: walk 35–44° and run 32–82° to the left.

## Design Notes

The adjustment is applied in the shield's own axes (x right, y up, z out of the front face), after the category pose, so "2 cm further from the arm" is `z = 0.02` for any shield. The pack's block clip holds the forearm across the chest (7° off the front plane), with the fist's grip line pointing front to back: a shield held by a centre handle would lie flat there, which is why CentreGrip also mounts on the forearm for now.

## Verification

**Commands:**
- Unity EditMode tests -- expected: all pass, no `error CS` in the console

**Manual checks:**
- Play, Test Sandbox: idle, walk, run, block, three hits with each shield; an NPC; the axe. Shield facing logged, screenshots compared.

## Suggested Review Order

**Where a held shield goes**

- The rule: forearm only with weapons that have their own side-on stance.
  [`EquipmentVisuals.cs:369`](../../Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs#L369)

- Applies mount and pose on every placement, since a weapon swap changes both.
  [`EquipmentVisuals.cs:320`](../../Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs#L320)

- The standing arm pose counts only while the shield is on the forearm.
  [`EquipmentVisuals.cs:102`](../../Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs#L102)

**Categories and adjustment**

- Category asset: mount, its pose, and the hand pose kept for the axe.
  [`ShieldArchetypeSO.cs:20`](../../Assets/_Game/ScriptableObjects/Items/ShieldArchetypeSO.cs#L20)

- Category pose plus the shield's own adjustment, for the mount it got.
  [`ShieldSO.cs:36`](../../Assets/_Game/ScriptableObjects/Items/ShieldSO.cs#L36)

- Adjustment composed in the shield's own axes.
  [`WeaponPose.cs:19`](../../Assets/_Game/ScriptableObjects/Items/Weapons/WeaponPose.cs#L19)

**Arm pose and tools**

- Refitted left arm for idle and locomotion.
  [`OffhandArmLayerBuilder.cs:56`](../../Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs#L56)

- New clipping measure; a lower bound, see its summary.
  [`OffhandArmPoseFit.cs:268`](../../Assets/_Game/Editor/Characters/OffhandArmPoseFit.cs#L268)

**Tests**

- Mount matrix, then the real sword and axe archetypes.
  [`ShieldGripTests.cs:57`](../../Assets/Tests/EditMode/ShieldGripTests.cs#L57)
