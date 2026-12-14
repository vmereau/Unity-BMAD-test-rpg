---
title: 'Inventory context menu (UX 34C), split stack and the Trade Goods type'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: 'b2287358'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CONTAINER_TRADE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Right-click opens three different bare button prefabs (inventory, container, trade) and a relabelled one
on the paper doll; there is no way to put an item on the quick bar without dragging, to split a stack, or to sell
the items that only exist to be sold in one go (UX EXPERIENCE.md → Context menu, Tomas; DESIGN.md → context-menu).

**Approach:** One slate context menu (34C) shared by every list, built from a pure, tested entry model; a split-stack
count card; the `isTrinket` flag becomes `isTradeGood` with its own **Trade Goods** filter type and a "Sell all trade
goods" button at traders. Junk marking is dropped (user decision 2026-12-14): Trade Goods replaces it.

## Boundaries & Constraints

**Always:**
- Menu at the cursor, clamped to the screen; title = item name, heading face capitals, `TextSecond`; 42px rows,
  hover = `RowSelected` + 6px bone bar (picked-row look); frame slate 97 %, 2px bone edge + hairline 4px outside;
  separators 1px bone 25 %, only between non-empty groups; disabled rows in `UiSlate.Disabled`; Drop in `Danger`.
- Groups — Inventory list: Equip / Use · Put on quick bar › | Split stack | Drop. Paper doll: Unequip · Put on quick
  bar › | Drop. Container or trader list: Take ×N / Buy ×N (Ng). Player list on container / trade: Put ×N / Sell ×N
  (Ng) | Equip · Put on quick bar › | Split stack. Shift ×10 labels and quantity captured at open, as today; take-only
  loot has no Put; Buy / Sell disabled when unaffordable.
- Use shown for usable items, disabled when `CanUse()` is false. Split stack only when count > 1. Quest items / keys:
  no Drop, no Sell, no quick bar (as today). Esc or a click outside closes the menu; that Esc closes nothing else.
- Quick-bar submenu: six rows "Slot N" + what it holds (`TextSecond`, "empty"), beside the menu (flips left at the
  screen edge); picking a slot assigns it, replacing what it held; the HUD quick bar repaints.
- Split card: item name, − count + (Shift ±10), [ENTER] Split / [ESC] Cancel caps, crafting-stepper look; default
  ⌊count/2⌋, range 1…count−1. The new stack (chosen count) is inserted right after the original; one change event.
- Trade Goods: `isTradeGood` keeps the old data (`FormerlySerializedAs("isTrinket")`); filter type "Trade Goods"
  just before Misc; detail category "Trade Good"; same precedence as the old trinket rule. Flag the five trinkets and
  both Darkness Spider parts.
- Sell all: "Sell all trade goods (Ng)" under the player's trade list beside the gold, hidden when none are carried,
  no confirmation; sells stacks in list order through the one-unit sell rule until the trader's gold runs out; one log
  line and one toast ("Sold" — "5 trade goods for 42g" / "3 of 5 trade goods for 30g"); none sold → Not possible toast.
- All menu content, split and sale arithmetic in pure EditMode-tested classes; MonoBehaviours only paint and route.

**Ask First:** changing the detail card's action buttons; adding verbs not listed here; any `ItemSO` asset other than
the seven named.

**Never:** junk flag or badge; captions instead of tooltips (32C, next spec); search, sortable columns, multi-select;
Use / Drop on the two-list screens; generate_image / OpenRouter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior |
|----------|--------------|---------------------------|
| Sword row | Inventory, unworn sword | SHORT IRON SWORD · Equip · Put on quick bar › — Drop |
| Potion stack | Health Potion ×4 | Use · Put on quick bar › — Split stack — Drop (Use disabled only when `CanUse()` is false, e.g. a known recipe) |
| Quest item | Brann's Grain Tally, Inventory tab | no entry applies → no menu opens (row still picked) |
| Submenu | Slot 1 holds the axe | "Slot 1 Woodcutter's Axe"; picking it replaces the axe |
| Split | Onion ×5 → card at 2, confirm | Onion ×3, then Onion ×2 on the next row |
| Split bounds | ×2 stack | card fixed at 1; − / + do nothing |
| Sell all, rich trader | 5 trade goods, 42g, trader 100g | all sold, player +42g, toast "5 trade goods for 42g" |
| Sell all, poor trader | trader 20g | sells while affordable, toast "N of 5 …"; trader 0g → Not possible |
| Take-only loot | corpse, player row | Put absent; Equip / quick bar / split remain |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- `ShowContextMenu`, `ShowEquipmentContextMenu`, `OpenContextMenu` (blocker sibling rule), `UseItem`, `DropItem`, `DropEquipped`, `_actionBarUI`.
- `Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs`, `NPCTradeUI.cs` -- own context menus, `BatchSize`, `SellItems` / `TradeUnits`, Cancel handlers, gold texts.
- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- hub Esc routing (`HandleCancel`).
- `Assets/_Game/Scripts/Inventory/InventorySystem.cs` -- slots; add `SplitStack`. `ActionBarSystem.cs` -- `Assign`, `ValidateSlots` (re-finds indices), `EQUIPPED_INDEX`.
- `Assets/_Game/Scripts/UI/HUD/ActionBarUI.cs` -- `OnInventorySlotDroppedOnActionBar` (assign + repaint).
- `Assets/_Game/ScriptableObjects/Items/ItemSO.cs` -- `isTrinket` + `OnValidate`. `ItemFilter.cs`, `ItemDetailFormatter.cs` -- classify / category.
- `Assets/_Game/Editor/UI/CraftingSlateLayoutBuilder.cs` -- stepper look to copy. `TwoListSlateLayoutBuilder.cs` -- trade layout. `SlateFonts.cs` -- prefab list naming the old menus.
- `Assets/_Game/Scripts/UI/Screens/ConfirmDialogUI.cs` -- Enter / key-cap pattern for the split card.
- `Assets/_Game/Scripts/UI/HUD/CLAUDE.md` -- toast kinds and channels (`OnTitledToast`, Not possible).

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Items/ItemSO.cs` + seven item assets -- rename to `isTradeGood` (FormerlySerializedAs), update `OnValidate`; flag the two spider parts; reserialize -- the Trade Goods data.
- [x] `Scripts/UI/Inventory/ItemFilter.cs`, `ItemDetailFormatter.cs` -- `TradeGoods` filter before Misc, "Trade Good" category -- the new type.
- [x] `Scripts/Inventory/InventorySystem.cs` -- `bool SplitStack(int index, int count)` inserting after `index` -- split.
- [x] `Scripts/UI/Inventory/ItemContextMenuRules.cs` (new) -- pure model: title, groups of entries (label, enabled, danger, submenu, action id) per host / side from injected facts; `SplitStackRules`, `TradeGoodsSale` (total, plan, toast text) -- tested rules.
- [x] `Scripts/UI/Inventory/ItemContextMenuUI.cs` + `SplitStackCardUI.cs` (new) -- paint the model, blocker, clamp, submenu, Esc / Enter, a shared "Esc consumed this press" check -- one menu everywhere.
- [x] `InventoryUI.cs`, `ContainerUI.cs`, `NPCTradeUI.cs`, `UIScreenManager.cs` -- build menus from the rules, route actions, skip Esc the menu or card consumed; trade: Sell all button + toast; container / trade get an `ActionBarUI` reference -- hosts.
- [x] `Editor/UI/ItemContextMenuLayoutBuilder.cs` (new, `Tools/UI/Build Item Context Menu`) + `TwoListSlateLayoutBuilder.cs` -- build `Prefabs/UI/Inventory/ItemContextMenu.prefab` and `SplitStackCard.prefab`, wire hosts, add the Sell all button; delete the three old menu prefabs and their `SlateFonts` entries; check the TYPE menu fits one more row -- assets.
- [x] `Assets/Tests/EditMode/` -- `ItemContextMenuRulesTests` (every matrix row), split + sale tests, `InventorySystem` split test, update trinket tests in `ItemFilterRulesTests` / `ItemDetailFormatterTests`.
- [x] Docs -- `UI/Inventory/CLAUDE.md`, `CONTAINER_TRADE.md`, `ScriptableObjects/Items/CLAUDE.md`, `World/INTERACTION.md` (trinket mentions); UX `EXPERIENCE.md` / `DESIGN.md` junk lines → Trade Goods; mark the deferred entry done.

**Acceptance Criteria:**
- Given any of the four lists, when the player right-clicks a row, then the 34C menu opens at the cursor with exactly the groups above and no old menu prefab remains in the project.
- Given the menu open on the Inventory tab, when Esc is pressed, then only the menu closes; a second Esc closes the tab.
- Given a split or a quick-bar assignment, when the game is saved and loaded, then both stacks and the slot are restored.
- Given the TYPE filter, when Trade Goods is picked, then only flagged items show and the bone dice reads "Trade Good".

## Design Notes

Esc: every Cancel listener fires on the same press, so the menu / card records the frame it consumed Esc and the hub,
container and trade handlers return early on that frame. Quest row: the menu does not open when no entry applies
(a quest note has none on the Inventory tab).

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode (new + touched test classes) -- all pass; `read_console` shows no `error CS`.

**Manual checks (if no CLI):**
- Play mode with `UILayoutCapture`: menu + submenu on the Inventory tab, split card, trade with Sell all; Esc order.

## Spec Change Log

- **2026-12-14 — review (acceptance audit).** Matrix row "Potion stack" assumed Use is disabled at full HP; the game has
  no such rule (a potion can be drunk at full HP; `PotionItemSO` never overrides `CanUse`). Valentin chose to keep Use
  enabled: the row now reads Use enabled, disabled only when `CanUse()` is false. No code change; KEEP the
  `UseEnabled` fact and its test (it proves the disabled look for recipes already known).
- **2026-12-14 — review patches.** Quick-bar row click opens the submenu (never toggles it shut after a hover); a
  disabled row's hover closes the submenu; Sell all's plan moved to the pure `TradeGoodsSale.Plan` (Always rule), sold
  from the last stack back, and the picked row follows its item afterwards; 0g Buy / Sell rows show disabled; null
  guards on `InventoryUI`'s public menu methods; `PlayerSide` check in the builder. Five findings deferred
  (`deferred-work.md` → "From spec-inventory-context-menu").

## Suggested Review Order

**Menu content (pure rules)**

- Entry point: which verbs each list shows, grouped by hairlines; empty model = no menu.
  [`ItemContextMenuRules.cs:81`](../../Assets/_Game/Scripts/UI/Inventory/ItemContextMenuRules.cs#L81)

- Split count bounds: default half, range 1…count−1, Shift ×10.
  [`ItemContextMenuRules.cs:137`](../../Assets/_Game/Scripts/UI/Inventory/ItemContextMenuRules.cs#L137)

- Sell all plan in list order, capped by the trader's gold.
  [`ItemContextMenuRules.cs:190`](../../Assets/_Game/Scripts/UI/Inventory/ItemContextMenuRules.cs#L190)

**Menu and card UI**

- One static Open for every host; blocker, Esc guard push, rows cloned from templates.
  [`ItemContextMenuUI.cs:51`](../../Assets/_Game/Scripts/UI/Inventory/ItemContextMenuUI.cs#L51)

- Idempotent close: guard popped, blocker destroyed, callback after hiding.
  [`ItemContextMenuUI.cs:88`](../../Assets/_Game/Scripts/UI/Inventory/ItemContextMenuUI.cs#L88)

- Placement at the cursor, clamped inside the canvas.
  [`ItemContextMenuUI.cs:225`](../../Assets/_Game/Scripts/UI/Inventory/ItemContextMenuUI.cs#L225)

- Esc ownership across all Cancel listeners on the same press.
  [`UiCancelGuard.cs:16`](../../Assets/_Game/Scripts/UI/UiCancelGuard.cs#L16)

- Split card: − / count / +, Enter confirms, outside click cancels.
  [`SplitStackCardUI.cs:41`](../../Assets/_Game/Scripts/UI/Inventory/SplitStackCardUI.cs#L41)

- 42 px row: picked-row hover, danger / disabled colours.
  [`ContextMenuRowUI.cs:30`](../../Assets/_Game/Scripts/UI/Inventory/ContextMenuRowUI.cs#L30)

**Hosts**

- Inventory list: facts built, picks revalidated against the captured index.
  [`InventoryUI.cs:356`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L356)

- Pick routing: Equip / Use / Split / Drop.
  [`InventoryUI.cs:387`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L387)

- Paper doll replaces the old Unequip menu.
  [`InventoryUI.cs:431`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L431)

- Container: Take on its list, Put (not in loot) + Equip / quick bar / Split on the player's.
  [`ContainerUI.cs:334`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L334)

- Trade: Buy / Sell with totals, disabled when unaffordable or 0g.
  [`NPCTradeUI.cs:351`](../../Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs#L351)

- Sell all trade goods: executes the plan, one toast or one refusal.
  [`NPCTradeUI.cs:459`](../../Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs#L459)

- Hub Esc yields to an open menu or card.
  [`UIScreenManager.cs:373`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L373)

**Data and systems**

- Split inserts the new stack right after the source.
  [`InventorySystem.cs:266`](../../Assets/_Game/Scripts/Inventory/InventorySystem.cs#L266)

- Quick-bar submenu assignment, replacing what the slot held.
  [`ActionBarUI.cs:110`](../../Assets/_Game/Scripts/UI/HUD/ActionBarUI.cs#L110)

- `isTrinket` → `isTradeGood`, serialized name kept.
  [`ItemSO.cs:30`](../../Assets/_Game/ScriptableObjects/Items/ItemSO.cs#L30)

- Trade Goods filter type before Misc; "Trade Good" category.
  [`ItemFilter.cs:16`](../../Assets/_Game/Scripts/UI/Inventory/ItemFilter.cs#L16)
  [`ItemDetailFormatter.cs:79`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs#L79)

- Refusal toast channel for Sell all.
  [`NotificationToastUI.cs:38`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L38)

**Builders and tests**

- Builds both prefabs and wires hosts, trade toasts and the quick bar.
  [`ItemContextMenuLayoutBuilder.cs:49`](../../Assets/_Game/Editor/UI/ItemContextMenuLayoutBuilder.cs#L49)

- Sell all button beside the player's gold.
  [`TwoListSlateLayoutBuilder.cs:444`](../../Assets/_Game/Editor/UI/TwoListSlateLayoutBuilder.cs#L444)

- Matrix rows as rule tests.
  [`ItemContextMenuRulesTests.cs:36`](../../Assets/Tests/EditMode/ItemContextMenuRulesTests.cs#L36)

- Rich / poor / broke trader through NPCTradeUI.
  [`SellAllTradeGoodsTests.cs:110`](../../Assets/Tests/EditMode/SellAllTradeGoodsTests.cs#L110)

- Split order and later pickups.
  [`InventorySystemTests.cs:560`](../../Assets/Tests/EditMode/InventorySystemTests.cs#L560)

