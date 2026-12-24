---
title: 'Bugs and interface labels from the 2026-12-24 playtest'
type: 'bugfix'
created: '2026-12-24'
status: 'done'
baseline_commit: '6426a8a5'
context:
  - '{project-root}/Assets/_Game/Scripts/Player/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The playtest of 2026-12-24 (notes 7, 9, 13, 14, 22, 23) found a prop by the tavern that traps the player, a settle standing in a gallery post, item choices that don't say the item is given, and an armour card that is hard to read.

**Approach:** Let a player caught inside a hollow prop walk out, move the settle clear, write "Give …" on every choice that takes an item, and show an armour's own value plainly with the difference in brackets.

## Boundaries & Constraints

**Always:** Fix the trap for every hollow prop, not only the one in the note. Keep the tavern's parts script and the scene in step.

**Ask First:** Moving or removing the user's props.

**Never:** Invisible colliders. Turning overlap recovery off in normal play. Dialogue rewrites (notes 1, 2, 4, 6, 12, 15, 16, 19, 20): separate work, lines approved first.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Inside a hollow prop | Push back the way he came | He walks out after 0.25 s; still held after 1 s, he is put back where he last stood clear | Info log when put back |
| Inside a hollow prop | Push deeper in | Held, never let further in | N/A |
| Against a wall or a solid prop | Push into it | Stops as before, recovery stays on | N/A |
| Choice that takes an item | Item held / not held | "(Give Pim's Scythe)", red when missing | N/A |
| Lie about the item held | "It's gone. The river took it." | No "(Give …)", the crate is still taken | N/A |
| Armour compared with a better one | 3 against 15 | `3 (−12)`, value white, bracket red | N/A |
| Stat lost altogether | None against 1 | `— (−1)` | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Player/PlayerController.cs` -- `ApplyMovement`, `ReleaseWhenWedged`, `IsInsideShell`, `_clearSpot`
- `Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs` -- `ChoiceCostLabel`, `ChoiceGoodsName`
- `Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs` -- `ChoiceOption.hideGoodsLabel`
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs`, `ItemStatRowUI.cs` -- `AddStat`, bracketed difference
- `Assets/_Game/Editor/World/SiteInteriors.cs` -- `Site.ApproachPoints`
- `Assets/_Game/Art/Environment/Camp/models/short measure/` -- `Source~/build_short_measure.py`, `ShortMeasure.json`
- `Assets/_Game/Scenes/StartingTown.unity` + `NavMesh-Terrain_StartingArea.asset` -- settle, left hearth stool, inner seat's approach, bake

## Tasks & Acceptance

**Execution:**
- [x] `PlayerController.cs` + `PlayerWedgeTests.cs` -- held in a non-convex shell, he can walk back to where he last stood clear, or is put back there
- [x] Settle and stool -- moved in the script, the parts file and the scene; approach point; NavMesh baked
- [x] `DialogueOptionFormat.cs` -- "Give" before the item; `hideGoodsLabel` on Colm's lie
- [x] `ItemDetailFormatter.cs`, `ItemStatRowUI.cs` -- plain own stats, difference in brackets

**Acceptance Criteria:**
- Given the spot of note 23, when the player pushes away from the wall and the rack, then he walks out.
- Given the settle by the hearth, when the player sits on its inner place, then he reaches it and nothing cuts through it.

## Spec Change Log

- 2026-12-24, review: the first version let him go whichever way he pushed. Pushing inward shut him in the hollow for good, and its test passed without the fix. Now only the way back is open, and the test runs on the real rack with a control run.
- 2026-12-24, Play: the recovery shakes him about, so progress judged frame by frame never counted him as held. It is judged on distance covered.

## Design Notes

The food rack's pack collider is a hollow shell. Inside it the `CharacterController` finds an overlap on every side, and its recovery cancels each step. 137 props in the scene share such colliders. Making them convex would fill gaps the player sees as open (invisible walls), so the controller handles it instead.

## Verification

**Commands:**
- Unity EditMode tests -- expected: all pass, no `error CS`

**Manual checks:**
- Play, at (−22.84, 0.95, −29.73), where every direction gave 0 m before: 16 tries, each pushing one direction after another for 1 s. He was a metre away every time, 14 of them within 1.4 s, the slowest after 3.6 s. He was never put back.
- Play: he walks to the settle's inner seat and sits. Card of the Company Work Clothes against Leather Armor: `3 (−12)`, `— (−1)`, nothing cut.
