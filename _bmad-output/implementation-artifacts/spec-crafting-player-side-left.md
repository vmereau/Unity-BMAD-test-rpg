---
title: 'Crafting screens: player''s materials on the left, station on the right'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '96ffde3a1a23c2f6a3ecbd857044dbfce96880c5'
context: ['{project-root}/Assets/_Game/Scripts/UI/Crafting/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The cooking and smithing screen puts the station (Cooking fire / Anvil, Experiment · Recipes, wells,
result, Cook) on the left and the player's Ingredients / Materials on the right. Elsewhere the player's inventory is
on the left (the Inventory tab), so the crafting screens read backwards (playtest
`docs/Playtest/2026-12-14/005-cooking-screen-inventory-on-the-left.md`, `006-crafting-screens-inventory-on-the-left.md`).

**Approach:** Swap the two columns in `CraftingSlateLayoutBuilder`: `PlayerSide` at `LeftX`, `StationSide` at
`RightX`, everything inside each column moving with it; the item card stays in the centre lane. Rerun the builder.

## Boundaries & Constraints

**Always:** Change the builder and rerun it (never hand-edit `Prefabs/UI/Cooking/`). Behaviour, references, wells,
drag-and-drop and double-click unchanged. The card follower keeps the card level with the picked row whichever side
it is on.

**Ask First:** Flipping the container, trade and give screens too (they also put the player on the right).

**Never:** Changing the column widths, the centre lane or the shared `TwoListSlateLayoutBuilder` positions.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Cooking, Experiment | open a fire | Ingredients left, Cooking fire + wells + Cook right | N/A |
| Cooking, Recipes | Recipes word | recipe list right, card centre beside the picked row | N/A |
| Anvil | open an anvil | Materials left, Anvil right | N/A |
| Drag | ingredient row → well | still fills the well | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs` -- `BuildColumn(station, T.LeftX, …)` / `BuildColumn(player, T.RightX, …)` (~L317–318); Experiment · Recipes words, wells, result, hint, Cook, message are placed inside the station column (~L371–484)
- `Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs` -- `LeftX` 30, `RightX` 1200, `ColumnW` 690 (L35)
- `Assets/_Game/Scripts/UI/DetailCardFollowerUI` -- centre card follow (check it doesn't assume the row side)
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- previews `Crafting`, `CraftingExperiment`
- `Assets/_Game/Scripts/UI/Crafting/CLAUDE.md` -- Layout section says station left, player right

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs` -- swap the X of the two columns; check every child placed in root (not column) coordinates moves with its column; update the class summary
- [x] Prefabs -- rerun `CraftingSlateLayoutBuilder.Build()`; capture `Crafting` and `CraftingExperiment` previews and look at them
- [x] `Assets/_Game/Scripts/UI/Crafting/CLAUDE.md` -- Layout: player column left, station right

**Acceptance Criteria:**
- Given the cooking fire, when the screen opens, then Ingredients is the left column and the Cooking fire panel the
  right one, with nothing overlapping in both views.
- Given the project compiles, when EditMode tests run, then all pass.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- `UILayoutCapture` previews `Crafting` / `CraftingExperiment`: columns swapped, card in the lane.

## Suggested Review Order

**Column swap**

- Entry point: the station column now built at `RightX`, the player's materials at `LeftX`.
  [`CraftingSlateLayoutBuilder.cs:320`](../../Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs#L320)

- References follow the renamed columns; viewports feed the side-agnostic card follower.
  [`CraftingSlateLayoutBuilder.cs:363`](../../Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs#L363)

- Rebuilt prefab: only the two column `m_AnchoredPosition.x` values changed (30 ↔ 1200).
  [`CookingUI.prefab`](../../Assets/_Game/Prefabs/UI/Cooking/CookingUI.prefab)

**Docs and previews**

- Folder doc layout: player left, station right, column-pixel note.
  [`CLAUDE.md:12`](../../Assets/_Game/Scripts/UI/Crafting/CLAUDE.md#L12)

- Class summary of the builder and of `CookingUI` (comments and tooltip only).
  [`CraftingSlateLayoutBuilder.cs:15`](../../Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs#L15)

- UI metrics row names the sides; previews recaptured.
  [`UI_METRICS.md:74`](../../Assets/_Game/Art/UI/UI_METRICS.md#L74)
