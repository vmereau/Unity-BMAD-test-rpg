---
title: 'Crafting (cooking fire and anvil) in the Slate & Bone look'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: 'a5e46545b14e8d9b7687a2ef87c47c1fcb208528'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-two-list-screens-slate-and-bone.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Every item screen is in Slate & Bone except crafting: `CookingUI` is still a grey grid with boxed tab buttons and the last user of `ItemSlot.prefab`.

**Approach:** Rebuild `CookingUI` in the two-list layout of the container screen (13A), with Recipes as 21A and Experiment as 22A (decision log entry 20, `mockups/b-compare-7.html`), from an idempotent editor command. Every crafting behaviour stays; a quantity stepper is added to the recipe card (Valentin, 2026-12-13).

## Boundaries & Constraints

**Always:**
- Layout and parts of `TwoListSlateLayoutBuilder` (columns x 30 / 1200 × 690, title line, header 122, list 154–904, footer 908, card x 745 w 430 following the picked row, scrim); `UiSlate` tokens, heading capitals, body ≥ 18 px, `UI_SlateWell`, framed card, `ItemDetailPanelUI.ApplySlateSkin`, `DetailCardFollowerUI`.
- Left column title by kind: "Cooking fire" / "Anvil" (not the station's name tag); Experiment · Recipes words beside it on the title line (Glossary sub-word look); anvil: no words, Recipes only. Right column: "Ingredients" / "Materials", the player's station materials as `InventoryRow` rows.
- Recipes: rows = output icon, name, word CAN MAKE n (grey) / MISSING n (danger, n = units short). Picking a recipe raises its materials in the right list with the word "in use". Card = item card (no price) + NEEDS lines "Name  have / need" (short ones danger) + quantity stepper − n + (1…CAN MAKE n, reset to 1 on pick) + "Cooked N times" + Cook / Forge (makes n, disabled at CAN MAKE 0).
- Experiment: three 128 px wells in the station column with the item name under a filled well, EMPTY under an empty one (dashed edge); RESULT line (state texts kept: *Unknown result* until the mix matches a known recipe); hint "Double-click an ingredient to add it; click a well to empty it."; Cook; the last cook / refusal message under Cook. Pot items are raised "in use". Picking an ingredient shows its card with "Add to the pot" (fills the first empty well; disabled when full).
- Kept: double-click adds, drag row → well, drag well → well / out, right- and double-click empty (single left click now empties too), one unit per well, references reset on open, failed dish, learning + meal fact, craft count store, refund on failure, Esc / death / knock-out close, `OnActionBarUsed` refresh.
- The card belongs to the last list picked: on Recipes a material pick shows its plain item card (no buttons). Nothing picked → no card.
- Empty lists: "I know no recipe for this fire." / "… for this anvil."; "I carry no ingredients." / "I carry no materials."
- `ItemSlot.prefab` deleted once no prefab / scene / asset references it (`ItemSlotUI` script stays: base of `ItemRowUI`). `InventoryPanel.prefab` is already gone.

**Ask First:** any Meshy generation; any change to the Inventory / container / trade / give screens beyond shared helpers made reusable.

**Never:** `generate_image` / OpenRouter; a crafting key; hand-edited prefabs; boxed tabs; new recipe rules; double-click crafting a recipe.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Can make | Recipe Bread+Onion, have 3 / 2 | CAN MAKE 2; stepper max 2 | N/A |
| Missing | Need Bread, Apple, Trout ×1; no Trout | MISSING 1 (danger); Cook disabled; stepper shows 1 | N/A |
| Duplicates | Need Ingot ×2, have 5 | CAN MAKE 2; NEEDS "Iron Ingot 5 / 2" | N/A |
| Craft n | Stepper 2, Cook | 2 outputs, 4 ingredients used, count +2, stepper re-clamped | A failing unit refunds itself and stops the batch |
| Pot click | Click a filled well | Well empties, RESULT re-evaluated | N/A |
| Pot full | Three wells filled, pick an ingredient | "Add to the pot" disabled | N/A |
| Unknown mix | Ready mix of an unknown recipe | RESULT *Unknown result*; Cook gives output and teaches it | No match → failed dish |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Crafting/CookingUI.cs` -- host: tabs, lists, selection, Cook paths, refresh
- `Assets/_Game/Scripts/UI/Crafting/CookingIngredientSlotUI.cs` / `CookingRecipeRowUI.cs` / `CookingRecipeActions.cs` / `CookingInventorySideUI.cs` -- well, recipe row, card actions, right-list adapter
- `Assets/_Game/Scripts/Crafting/CookingRules.cs` -- pure recipe rules (`HasIngredients`, `CountIn`)
- `Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs`, `DetailCardFollowerUI.cs` -- row look, card follow
- `Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs`, `InventorySlateLayoutBuilder.cs`, `JournalSlateLayoutBuilder.Word` -- layout parts to reuse
- `Assets/_Game/Prefabs/UI/Cooking/*.prefab`, `Prefabs/UI/Items/ItemSlot.prefab`, `UICanvas.prefab` -- rebuilt / retired
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- `Crafting` preview def

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Crafting/CookingRules.cs` -- `MaxCrafts(needs, countOf)`, `MissingUnits(needs, countOf)` -- row words and stepper cap
- [x] `Assets/_Game/Scripts/UI/Crafting/CraftingScreenRules.cs` -- pure texts: recipe word, NEEDS line, stepper clamp, titles, empty lines -- testable copy
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs` -- `SetInUse(bool)`: raised fill + "in use" word in the badge, lozenge hidden -- materials in use
- [x] `Assets/_Game/Scripts/UI/Crafting/*.cs` -- host rewrite: two lists of rows, words, card follow (recipe / material / ingredient), stepper and batch craft, wells with caption + empty edge + click-to-empty, result / hint / message lines, Add to the pot -- the behaviour above
- [x] `Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs` (`Tools/UI/Build Slate Crafting`) -- rebuilds `CookingUI.prefab`, `CookingRecipeRow.prefab` (46 px slate row) and `CookingRecipeActions.prefab` in place, dashed well sprite, stretches the canvas instance, retires `ItemSlot.prefab`; shared parts in `TwoListSlateLayoutBuilder` become `internal` -- the layout
- [x] `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- `Crafting` (Recipes) and `CraftingExperiment` previews -- review captures
- [x] `Assets/Tests/EditMode/CookingRulesTests.cs`, `CraftingScreenRulesTests.cs` -- matrix rows (max crafts, missing units, duplicates, clamp, words)
- [x] `Scripts/UI/Crafting/CLAUDE.md`, `Scripts/UI/Inventory/CLAUDE.md`, `Scripts/UI/CLAUDE.md`, `Prefabs/UI/CLAUDE.md`, `Art/UI/UI_METRICS.md` -- layout, stepper, retired prefab

**Acceptance Criteria:**
- Given the cooking fire and the anvil in play, when each opens, then they match 21A / 22A and every matrix row behaves as stated.
- Given the Inventory, container, trade and give screens, when opened, then nothing has changed.
- Given the EditMode suite, when run, then all tests pass and the console has no `error CS`.

## Design Notes

One `ItemDetailPanel` + one actions block serve all three cards: `CookingRecipeActions.Show(...)` hides the NEEDS / stepper / count parts when given nothing, and the host routes its button by the current card (craft recipe / add to pot); the material card hides the whole block. Batch craft = n calls of the existing `TryCraft`, one inventory notify at the end.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- all pass; `read_console` -- no `error CS`
- `Game.Editor.CraftingSlateLayoutBuilder.Build()` twice -- same result (idempotent); `UILayoutCapture.Capture("Crafting")` / `("CraftingExperiment")` -- match the mockup

**Manual checks:**
- Play mode at the cooking fire (both views, stepper, pot) and the anvil (Smithing learned). Valentin judges in game before `done`.

## Suggested Review Order

**Screen state and picks (entry point)**

- Station title, words and tab reset on open; the station's name is only logged.
  [`CookingUI.cs:188`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L188)

- Rebuild only on inventory change, repaint on a pick — keeps uGUI's double-click intact.
  [`CookingUI.cs:484`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L484)

- Repaint re-finds a picked stack that moved, else drops the pick.
  [`CookingUI.cs:493`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L493)

- One card, four modes: recipe, material, ingredient ("Add to the pot"), none.
  [`CookingUI.cs:621`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L621)

- Material pick routes by view: plain card on Recipes, pot card on Experiment.
  [`CookingUI.cs:275`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L275)

**Crafting n at once**

- Batch = n × TryCraft, stop on first failure, one notify per batch.
  [`CookingUI.cs:406`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L406)

- Unchanged consume / add / refund-all rule every unit goes through.
  [`CookingUI.cs:428`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L428)

- Stepper clamps to 1…CAN MAKE and drops focus so Enter can't repeat it.
  [`CookingUI.cs:301`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L301)

- CAN MAKE / MISSING math, duplicates counted once per distinct item.
  [`CookingRules.cs:66`](../../Assets/_Game/Scripts/Crafting/CookingRules.cs#L66)

- Pure screen texts and the quantity clamp.
  [`CraftingScreenRules.cs:49`](../../Assets/_Game/Scripts/UI/Crafting/CraftingScreenRules.cs#L49)

**Experiment pot**

- Add only with a free well and a spare unit not already in the pot.
  [`CookingUI.cs:345`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L345)

- Any click empties a filled well — except the click uGUI sends after a drag.
  [`CookingIngredientSlotUI.cs:87`](../../Assets/_Game/Scripts/UI/Crafting/CookingIngredientSlotUI.cs#L87)

- RESULT line: known recipe name, else italic "Unknown result".
  [`CookingUI.cs:593`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L593)

**Rows and card pieces**

- "in use" word replaces the quest badge, raised fill; reset by Bind.
  [`ItemRowUI.cs:50`](../../Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs#L50)

- Recipe row word in danger when short.
  [`CookingRecipeRowUI.cs:50`](../../Assets/_Game/Scripts/UI/Crafting/CookingRecipeRowUI.cs#L50)

- NEEDS lines, stepper buttons and craft button state from one call.
  [`CookingRecipeActions.cs:38`](../../Assets/_Game/Scripts/UI/Crafting/CookingRecipeActions.cs#L38)

**Layout builder**

- Builds row, card block and screen in place; reuses the two-list helpers.
  [`CraftingSlateLayoutBuilder.cs:39`](../../Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs#L39)

- Screen: salvages wells and panel, moves the column parts out and back for idempotency.
  [`CraftingSlateLayoutBuilder.cs:291`](../../Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs#L291)

- ItemSlot retirement checks the dependency graph and path strings first.
  [`CraftingSlateLayoutBuilder.cs:547`](../../Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs#L547)

- Two-list helpers made internal; column headings now parameters.
  [`TwoListSlateLayoutBuilder.cs:246`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L246)

**Peripherals**

- Preview fill for both crafting views, real recipes.
  [`UILayoutCapture.cs:1001`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L1001)

- Shared row gets its badge glyph reference.
  [`InventorySlateLayoutBuilder.cs:252`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L252)

- Crafting prefabs in the body-font scope.
  [`SlateFonts.cs:53`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L53)

- Rules tests.
  [`CookingRulesTests.cs:132`](../../Assets/Tests/EditMode/CookingRulesTests.cs#L132)
  [`CraftingScreenRulesTests.cs:11`](../../Assets/Tests/EditMode/CraftingScreenRulesTests.cs#L11)
