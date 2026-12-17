---
title: 'Buy, Sell, Cook and Forge look unavailable when they are'
type: 'feature'
created: '2026-12-17'
status: 'done'
baseline_commit: '660b021cea94b3a54ef0615d4fa7ef42e0e9eafa'
context:
  - '{project-root}/Assets/_Game/Scripts/UI/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CONTAINER_TRADE.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Crafting/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Playtest 2026-12-16 notes 2 and 3: Buy without the gold and Cook without the ingredients look clickable. The buttons are already disabled, but only the outline fades a little and the label stays at full bone. Double-clicking an item that costs too much does nothing and says nothing.

**Approach:** One shared disabled look (outline and label in `UiSlate.Disabled`) for the trade and crafting action buttons, the price in the danger colour when the buyer can't pay, and a refusal toast when a purchase is attempted without the gold.

## Boundaries & Constraints

**Always:**
- Same rules as today for when a button is enabled; only the look and the toast change.
- Colours from `UiSlate`; the label colour is restored when the button becomes available again (gold gained, Shift batch, ingredient added).
- Toast through the existing `_onTradeRefused` channel: "You don't have enough gold." One per attempt.
- The prefab builders write the same colours, so a rebuild doesn't undo them.

**Ask First:** changing buttons outside trade and crafting (inventory Use, Give, Take all, menus).

**Never:** new event channels, new prefabs, enabling the button to catch the click, red buttons.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Can't afford | 0 g, item 6 g selected | Buy outline and word grey, price in danger | N/A |
| Can afford | 10 g, item 6 g | as today: bone button, bone price | N/A |
| Double-click, no gold | trader row, 0 g | nothing bought, toast "You don't have enough gold." | no `TrySpend` warning |
| Trader can't pay | player item above the trader's gold | Sell grey, "Sells for" in danger | no toast (as today) |
| Missing ingredients | recipe MISSING 3 | Cook / Forge outline and word grey | N/A |
| Experiment view | pot empty or full | Cook / "Add to the pot" grey | N/A |
| Gold changes while selected | sells an item, can now pay | Buy and price back to bone at once | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Inventory/TradeDetailActions.cs` -- Buy / Sell `interactable`
- `Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs` -- `BuyItems`, double-click path, `_onTradeRefused`, card `Show`
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs` -- price line
- `Assets/_Game/Scripts/UI/Crafting/CookingRecipeActions.cs`, `CookingUI.cs` -- `SetButton`, experiment Cook
- `Prefabs/UI/Trade/TradeDetailActions.prefab`, `Prefabs/UI/Cooking/CookingRecipeActions.prefab`, `CookingUI.prefab` -- disabled tint `A7A9AC80`
- `Assets/_Game/Editor/` slate layout builders -- button colours they write

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/SlateButton.cs` -- static helper: set `interactable` and the label colour together -- one look
- [x] `TradeDetailActions.cs`, `CookingRecipeActions.cs`, `CookingUI.cs` -- use it -- notes 2 and 3
- [x] `ItemDetailPanelUI.cs`, `NPCTradeUI.cs` -- price colour by affordability; refusal toast before spending -- note 2
- [x] the three prefabs and their builder -- disabled outline = `UiSlate.Disabled` -- same grey as the word
- [x] `Assets/Tests/EditMode/SlateButtonTests.cs` -- label and state both ways -- matrix
- [x] `CONTAINER_TRADE.md`, `Crafting/CLAUDE.md`, `HUD/CLAUDE.md` -- look, toast, remove the "Not done" line -- docs

**Acceptance Criteria:**
- Given Tob's shop with 0 g, when Salt Pork is selected, then Buy reads as unavailable next to an affordable item's Buy in a screenshot.
- Given the cooking fire without ingredients, when Worker's Sandwich is selected, then Cook's outline and word are both grey.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: no new failures

**Manual checks (if no CLI):**
- Play: trade and cooking screens captured with and without the means.

**Results (2026-12-17):**
- Play mode, StartingTown: Tob's shop at 0 g (Buy grey, price danger, toast on double click, nothing bought), then 10 g added while the item is selected (bone again at once, purchase works); Tam with 3 g against a 25 g sword (Sell grey, "Sells for" danger); cooking fire: Experiment empty / filled, Worker's Sandwich with and without its ingredients.
- EditMode: 3743 of 3746 pass; the 3 failures (`GoldLootTests`, 2 × `LakeShoreTests`) are the same as before the change (3721 of 3724).
- Not looked at in game: the anvil (same button and code as Cook) and "Add to the pot" with a full pot.

## Suggested Review Order

**One unavailable look**

- The word and the button change together; the tint alone only reached the outline.
  [`SlateButton.cs:13`](../../Assets/_Game/Scripts/UI/SlateButton.cs#L13)
- Buy and Sell use it, each with its own buyer's purse.
  [`TradeDetailActions.cs:50`](../../Assets/_Game/Scripts/UI/Inventory/TradeDetailActions.cs#L50)
- Cook, Forge and "Add to the pot".
  [`CookingRecipeActions.cs:73`](../../Assets/_Game/Scripts/UI/Crafting/CookingRecipeActions.cs#L73)
- The Experiment view's Cook.
  [`CookingUI.cs:622`](../../Assets/_Game/Scripts/UI/Crafting/CookingUI.cs#L622)

**Not enough gold**

- Refused before any spending, with the toast.
  [`NPCTradeUI.cs:526`](../../Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs#L526)
- The price turns red for whoever is paying.
  [`ItemDetailPanelUI.cs:256`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs#L256)

**Peripherals**

- A rebuild keeps the grey; the inventory, container and give buttons keep their look.
  [`InventorySlateLayoutBuilder.cs:330`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L330)
- Tests: helper, prefabs, wiring, price, refused purchase.
  [`SlateButtonTests.cs:52`](../../Assets/Tests/EditMode/SlateButtonTests.cs#L52)
