---
title: 'Container, trade and give screens in the Slate & Bone look'
type: 'feature'
created: '2026-12-12'
status: 'in-review'
baseline_commit: '534119b720c4348f067b603bf0f27e093d6ef9ff'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.decision-log.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-inventory-slate-and-bone-proof.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Inventory tab is accepted in Slate & Bone (decision log entry 11), but the container / loot, trade and give windows are still grey icon grids around a fixed centre panel, so the item screens no longer read as one game.

**Approach:** Rebuild `ContainerUI`, `NPCTradeUI` and `GiveItemUI` in the accepted look, layout **13A Centre lane** (`.working/b-compare-4.html`, entries 12–13): each list becomes a slate column of `InventoryRow` rows; the framed detail card sits centred in the lane between the columns, its top level with the picked row of either list. Every behaviour stays.

## Boundaries & Constraints

**Always:**
- Reuse: `UiSlate` colours, Barlow Condensed headings in capitals, body ≥ 18 px, `UI_SlateWell`, `InventoryRow.prefab` / `ItemRowUI`, selected row (bone bar + raised fill), framed card (2 px bone edge + hairline 6 px out), `ItemDetailPanelUI.ApplySlateSkin`, `ItemRowRules.CardTop`.
- Layout at 1920×1080: columns x 30 and 1200, each 690 wide, full height, list padding 28; column title as a word on a hairline (y 44, h 54, bone bar under it, left-aligned); column header 122; list 154–904; footer line 908; card x 745, w 430, clamped to y 20–1060. Dark scrim over the world.
- Titles: Container screen "Container" (left) / "Inventory" (right); Trade the trader's name / "Inventory"; Give "Give to <NPC>" (one column, left).
- Gold: under the player's list (container, trade) and under the trader's list (trade). None under a container's list and none in the Give window (gold lies in containers as an item row).
- Trader's list value column is the buy price (heading "Price"); every other list shows the unit value ("Value").
- Kept as today: click select, double-click Take / Put / Buy / Sell, right-click context menu, drag between the two lists, Shift ×10 (labels and price row), Take All on R and its button, take-only loot (no Put path), quest items never put / sold, all close paths. R is used by Take All only; no other key on these screens.
- Give: the card is always shown; with nothing picked it holds the hint "Select an item to give." at the list top, Give disabled; Give / Cancel sit in the card.
- Built by an idempotent editor command (`Tools/UI/Build Slate Two-List Screens`), no hand-edited prefabs. No `CanvasScaler`; cursor only through `CursorManager`; `TMP_Text` only.
- `InventoryPanel.prefab` is retired: no screen uses it after this change (the inactive instance in `InventoryUI.prefab` goes too). `ItemSlot.prefab` stays: `CookingUI` still uses it; it retires when crafting gets the look.

**Ask First:**
- Any Meshy generation (cost shown first). Any change to the Inventory tab's look or behaviour beyond pixel-identical row anchoring.

**Never:**
- `generate_image` / OpenRouter. Boxed tab strip, lozenge icon rail, centred title over a rule with a lozenge. Search, sorting, multi-select, junk, comparison lines, context-menu restyle, new keys, restyling `CookingUI`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Pick in either list | Row n of the left or right list | Card at x 745, top = row n's top | Clamped inside y 20–1060 |
| Row scrolled away | Picked row scrolled out of its list | Card at the nearest end of that list | N/A |
| Nothing picked | Container / trade, no selection | Card hidden | N/A |
| Give, nothing picked | Window opened | Card at list top with the hint, Give disabled | N/A |
| Trader row value | Shield buy 40, sell 20 | Trader row "40"; same item in the player list "20" | N/A |
| Take all | R or the button | Every unit taken; closes when empty | Refused units keep the window open |
| Loot | Corpse open | Player list visible, no Put anywhere | N/A |
| Empty list | Container with no items | Empty column, Take All disabled | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- helpers, row prefab (cells get right anchors), detail-actions button skin
- `Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs`, `NPCTradeUI.cs`, `GiveItemUI.cs` -- hosts: selection, refresh, gold, open
- `Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs`, `ItemRowRules.cs` -- row content; value column
- `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` (`PlaceCard`, `TopOf`) -- the card-follow logic to mirror
- `Assets/_Game/Prefabs/UI/{Container,Trade,Give}/*.prefab`, `ContainerDetailActions` / `TradeDetailActions` prefabs, `UICanvas.prefab` -- rebuilt by the command
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- opens trade (pass the trader's name)
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- previews of Container / Trade / Give

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Inventory/DetailCardFollowerUI.cs` -- on a screen root: shows the card while the panel is shown (or always), places it level with a followed row via `ItemRowRules.CardTop`, forces layout when dirty -- one follow logic for three screens
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemRowRules.cs` + `ItemRowUI.cs` -- `BuyValue` text; `ItemRowUI.ShowBuyValue()` -- trader price column
- [x] `ContainerUI.cs` / `NPCTradeUI.cs` / `GiveItemUI.cs` -- follow / clear the card on select / clear / refresh; skin the panel; player gold on the container screen (`GoldSystem` + `_onGoldChanged`); trade gold as "Ng"; `NPCTradeUI.Open(inv, gold, npcName)` sets the title; give card always shown -- host wiring
- [x] `Assets/_Game/Scripts/World/DialogueSystem.cs` -- pass the NPC name to the trade open -- trader title
- [x] `Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs` -- the command: scrim, columns, titles, headers, scroll lists, footers, gold, Take All (key well "R" + word, in the container title line), card wrapping the panel, Give / Cancel and hint in the give card, actions-button skin, root stretched, `InventoryRow` as slot prefab, refs rewired, `InventoryPanel` instances and the prefab removed -- the layout
- [x] `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- row cells anchored right (inventory pixel-identical); expose shared helpers -- rows fit 634-wide lists
- [x] `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- Container / Trade / Give as flat slate screens with placeholder rows -- previews
- [x] `Assets/Tests/EditMode/ItemRowRulesTests.cs` -- buy value; card top for a row in the right list -- matrix rows
- [x] `Art/UI/UI_METRICS.md`, `Scripts/UI/Inventory/CLAUDE.md`, `CONTAINER_TRADE.md`, `Prefabs/UI/CLAUDE.md` -- record layout, follower, retired prefab

**Acceptance Criteria:**
- Given a chest, a corpse, a shop and a give choice in play, when each opens, then it matches the 13A mockup structure and every action in the matrix works as before.
- Given the Inventory tab, when opened, then it looks and behaves exactly as accepted.
- Given the cooking station, when opened, then nothing has changed.
- Given the EditMode suite, when run, then all tests pass and the console has no `error CS`.

## Design Notes

The detail panel is shared by four hosts and only its root may be overridden: the builder wraps it in a `DetailCard` and the host applies the skin at `Awake`, as the inventory does. `InventoryUI` keeps its own `PlaceCard` (it has the equipment case); the follower serves the three new screens only.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- all pass; `read_console` shows no `error CS`
- `Game.Editor.UILayoutCapture.Capture("Container" / "Trade" / "Give")` -- previews match 13A

**Manual checks:**
- Play mode screenshots: chest (take, put, Shift, R), corpse loot, shop (buy, sell, Shift), give choice; inventory and cooking unchanged. Valentin judges in game before `done`.

## Suggested Review Order

**Builder (the layout lives here)**

- Entry point: checks every host first, then builds the three screens, canvas, player, retires the panel.
  [`TwoListSlateLayoutBuilder.cs:48`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L48)

- Preflight so a failure never leaves prefabs half-built.
  [`TwoListSlateLayoutBuilder.cs:77`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L77)

- The side object becomes its slate column; title, header, scroll list, gold.
  [`TwoListSlateLayoutBuilder.cs:244`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L244)

- Framed card wraps the shared panel; only the panel's root changes.
  [`TwoListSlateLayoutBuilder.cs:433`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L433)

- Give: hint, panel, Give / Cancel inside the card, always shown.
  [`TwoListSlateLayoutBuilder.cs:164`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L164)

- Take All as key well + word; CanvasGroup dims both.
  [`TwoListSlateLayoutBuilder.cs:376`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L376)

- Deletes InventoryPanel.prefab only when nothing references it.
  [`TwoListSlateLayoutBuilder.cs:542`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L542)

**Card that follows the picked row**

- Follow / Clear API the three hosts call.
  [`DetailCardFollowerUI.cs:33`](../../Assets/_Game/Scripts/UI/Inventory/DetailCardFollowerUI.cs#L33)

- Forced layout when dirty, then CardTop clamp; rests at the list top otherwise.
  [`DetailCardFollowerUI.cs:60`](../../Assets/_Game/Scripts/UI/Inventory/DetailCardFollowerUI.cs#L60)

- Root-space top from world corners, so either column works.
  [`DetailCardFollowerUI.cs:97`](../../Assets/_Game/Scripts/UI/Inventory/DetailCardFollowerUI.cs#L97)

**Hosts**

- Picks follow the row; bounds-guarded against stale rows.
  [`ContainerUI.cs:179`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L179)

- Rows detached before Destroy so reselect finds the new row.
  [`ContainerUI.cs:403`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L403)

- Batch take stops if the window closes mid-batch.
  [`ContainerUI.cs:225`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L225)

- Player gold under the player's list; dash when no gold system.
  [`ContainerUI.cs:112`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L112)

- Trader's name as title; trader rows show the buy price.
  [`NPCTradeUI.cs:139`](../../Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs#L139)
  [`NPCTradeUI.cs:286`](../../Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs#L286)

- Name kept before Close() clears it.
  [`DialogueSystem.cs:241`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L241)

- Give: select fills and follows; clear shows the hint.
  [`GiveItemUI.cs:170`](../../Assets/_Game/Scripts/UI/Inventory/GiveItemUI.cs#L170)

**Shared row and inventory builder**

- Buy price text for trader rows.
  [`ItemRowUI.cs:45`](../../Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs#L45)

- Right-anchored cells: the row fits any list width, inventory unchanged.
  [`InventorySlateLayoutBuilder.cs:768`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L768)

**Peripherals**

- Previews fill real rows and place the card.
  [`UILayoutCapture.cs:98`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L98)

- Price column and either-list CardTop cases.
  [`ItemRowRulesTests.cs:53`](../../Assets/Tests/EditMode/ItemRowRulesTests.cs#L53)
