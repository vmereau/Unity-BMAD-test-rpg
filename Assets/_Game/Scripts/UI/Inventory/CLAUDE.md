# CLAUDE.md — Assets/_Game/Scripts/UI/Inventory

> Loaded when Claude accesses files in this folder. Inventory and equipment screens, opened via `UIScreenManager`
> (`InventoryUI` implements `IScreenPanel`), plus the shared item detail panel, container and trade screens.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `InventoryUI` | Root inventory panel. Reads `InventorySystem.Items`; calls `UseItem` / `DropItem` / `SplitStack`. Spawns `ItemSlotUI` from prefab, opens the context menu (list + paper doll), selection state, and wires `EquipmentUI` + `ActionBarUI`. Implements `IScreenPanel`. Repaints on `_onInventoryChanged` / action-bar / equipment events **only while open**. Selection follows its **item** (`_selectedItem`): same index if it still holds it, else the first slot holding it, else cleared. Spawns only the slots matching `_filterBar.Active`; `_slotViews[inventoryIndex]` → its `ItemSlotUI` or null when filtered out — **never `_contentRoot.GetChild(index)`** (grid order ≠ inventory index). Selection hidden by the filter is cleared. |
| `InventoryFilterBarUI` / `InventoryFilterTabUI` | Type filter of the list (UX pick 12C). The bar (on `Column/FilterBar`) owns `Active`; the **TYPE column heading** (`ColumnHeader/HeadTypeFilter`) opens `Column/FilterMenu` (click catcher + panel), whose rows (`InventoryFilterTab.prefab`: label + count, bone bar on the picked one) are spawned in `Awake` from the `ItemFilter` values. A type with no slot is dimmed and ignores clicks. While a type is picked the heading shows its name in bone (`ItemFilterRules.HeaderText`) and a torch cross that clears it. `ResetToAll()` on every `OnScreenOpen` (no event, closes the menu); `FilterChanged` → `InventoryUI` closes the context menu and repaints. The chevron and cross are rotated `Image` strokes (the body font has no such glyphs). The filter glyph sprites in `Art/UI/Inventory/` are no longer used by this screen. |
| `ItemContextMenuUI` / `ContextMenuRowUI` / `ItemContextMenuRules` | The item context menu (34C) — see Context Menu below. `ItemContextMenuRules.cs` also holds `SplitStackRules` and `TradeGoodsSale` (Sell all trade goods, `CONTAINER_TRADE.md`). |
| `SplitStackCardUI` | Split stack count card — see Context Menu below |
| `DocumentWindowUI` / `DocumentText` | The reading window of a readable item (sheet / book / slate) — see Reading window below |
| `ItemFilter` / `ItemFilterRules` | Pure tab logic: `Classify` (same precedence as `ItemDetailFormatter.GetCategory` — keep the two in sync), `Matches`, `Label`, `HeaderText`. Covered by `ItemFilterRulesTests`. |
| `ItemSlotUI` | Single inventory slot. Supports drag-and-drop, hover highlight, selection, stack count display. Notifies parent `InventoryUI` on click/drag events. |
| `ItemRowUI` / `ItemRowRules` | List row of the Inventory tab (`InventoryRow.prefab`, an `ItemSlotUI` subclass: same click / drag / drop): name with "×N" and, after `SetInUse(true)`, the plain words "in use" (`_inUseRoot`, no lozenge: the crafting screen's materials of the picked recipe / in the pot, with the `Raised` fill; reset by `Bind`), type (the category line; the only mark of a quest item, the "quest" badge was removed on the user's call), unit value (no key-stat column: removed on the user's call, stats live in the detail card); selected = 6 px bone bar + `UiSlate.RowSelected` fill (hover = `Raised`). `ItemRowRules` is pure (texts + `CardTop`), covered by `ItemRowRulesTests`. Also the row of the container / trade / give lists (`ShowBuyValue()` after `Bind` = the trader's buy price); cells after the name are anchored to the row's right edge, so the row fits any list width. `CookingUI` uses it too (the materials list). |
| `ItemDetailPanelUI` | Shared display-only detail panel: paints an `ItemSO` (category, comparison line, stat rows, description, price) from `ItemDetailFormatter` / `ItemComparison`. Call `Show(ItemSO, ItemPriceContext = Value, int quantity = 1, worn = null)` / `Hide()` (quantity > 1 totals the price row; `worn` = `EquipmentSystem.Equipped` turns the comparison on). Paints only. |
| `ItemComparison` | Pure rules of the card's comparison with what is worn (UX 33A, spec-item-card-comparison; `ItemComparisonTests`): `ComparedItems` (target slot's item + conflicting slot's item, via `EquipmentRules`), `Line` ("Compared with A and B (equipped)"), `Apply` (diff after each numeric value, "was X" for a changed word, a "—" row for a stat only the worn item has). A number on one side only is coloured by what it is: gaining a bonus or a lower-is-better stat (block) is good, gaining a penalty bad, losing them the reverse. `Apply(lines, null)` = no comparison; an empty list = compared with a stat-less item (torch). Differences use the real minus `−`. |
| `ItemDetailFormatter` | Pure static display logic for the panel: category line, stat rows, skill description (tome: taught skill's description + effect text), price label/value. Player-dependent rows get their state injected (`BuildStatLines(item, into, isRecipeKnown, isMealBonusClaimed)` → recipe "Status: Already known / Not learned", food "First meal: +5 Max HP" / Muted "… (gained)"; the panel passes `WorldStateManager` checks) so it stays pure. Covered by `ItemDetailFormatterTests`. |
| `ItemStatRowUI` | One label/value stat row (`ItemStatRow.prefab`). Hides the value for tag rows (empty value). A comparison diff is appended in brackets, "3 (−12)", as a rich-text colour run (no extra prefab child). |
| `ItemStatLine` / `StatPolarity` | Row data (label, value, polarity → green/red/neutral/muted gray). Numeric rows (`ItemStatLine.Numeric`: number, lower-is-better, decimals, unit) are what the comparison subtracts — a new numeric stat row in `ItemDetailFormatter` must use it or it is compared as a word. `Diff` / `DiffPolarity` are set only by `ItemComparison`. Stats of worn gear are plain neutral numbers, no "+" (`AddStat`; a penalty stays red); the diff carries the sign and colour. Gold and healing keep "+" (`AddBonus`). |
| `ItemPriceContext` | `Value` ("Value", sellValue) / `Buy` ("Price", buyValue) / `Sell` ("Sells for", sellValue) / `None` (price section hidden — crafting recipe card; `ItemDetailFormatter.ShowsPrice`). |
| `GiveItemUI` | One-item **Give window** (`Prefabs/UI/Give/GiveItemUI.prefab`, built from the trade prefab; `UICanvas` sibling right after `DialoguePanel`, `HideHudWhileOpen`, dimming `Image` on the root blocks clicks on the dialogue). Opened by `DialogueSystem` for a `ChoiceOption.requiredCategory` choice: one slate column titled "Give to <NPC>" with the player's items matching the category (`GiveItemRules.Matches`; slot index = inventory index, implements `IItemSlotContainer` itself) and the framed card beside it as the give slot (`ItemPriceContext.None`; `EmptyHint` while nothing is selected), holding Give (disabled until a selection) / Cancel — layout in `CONTAINER_TRADE.md`. Click / double-click / right-click only select. Give → callback → `DialogueSystem.CompleteGiveChoice`; Cancel / Escape → closes with nothing given. Not an `IScreenPanel`: the dialogue stays open behind it and owns the cursor. While open, `DialogueUI` ignores keys / clicks (`DialogueSystem.IsGiveWindowOpen`); `DialogueSystem.Close` (knockout, close request) closes it. |
| `DetailCardFollowerUI` | On the container / trade / give root: shows the framed card while the panel is shown (Give: always) and keeps it level with the followed row (`Follow(row, viewport)`, `Clear()`, `MarkLayoutDirty()`, placed in `LateUpdate` with `ItemRowRules.CardTop`). `InventoryUI` keeps its own `PlaceCard` (equipped items). |
| `ContainerUI` | Two-pane take / put container screen (world containers + corpse loot), `IScreenPanel` — `CONTAINER_TRADE.md` |
| `NPCTradeUI` | NPC shop buy / sell screen, `IScreenPanel` — `CONTAINER_TRADE.md` |
| `ContainerSideUI` / `TradeSideUI` | `IItemSlotContainer` adapters on each grid side (`ContainerSide` / `TradeSide`): forward slot events to the owning `ContainerUI` / `NPCTradeUI` |
| `InventoryDetailActions` / `TradeDetailActions` / `ContainerDetailActions` | Per-host action buttons nested under the detail panel's `ActionsContainer` (Use / Equip / Drop, Buy / Sell, Take / Put) |
| `BulkTransferRules` | Pure Shift ×10 batch-size + label rules (`BulkTransferRulesTests`) — `CONTAINER_TRADE.md` |
| `IItemSlotContainer` | Interface `ItemSlotUI` reports to (`SelectSlot`, `ShowContextMenu`, `PrimaryAction`, `SwapSlots`) — decouples slots from their host |
| `EquipmentUI` | Paper-doll equipment section (spec-inventory-equipment-paper-doll; UX `planning-artifacts/ux-designs/ux-…-2026-11-26/`). Owns the equipment-side selection, the valid-target highlight (grid selection via `SetHeldItem`, grid drag via `SetGridDragItem`, equipment drag = `CanSwap` targets) and the Offhand ghost; turns slot events into `EquipmentSystem` calls (`Equip(index, slot)`, `SwapEquipped`, `Unequip`). Reports selection / context-menu requests to its owner `InventoryUI` (`SetOwner` in `InventoryUI.Awake`). Slot dragged and released over `_gridDropArea` (`Column/List/Viewport`, an `InventoryUI.prefab` override) = unequip. Repaints on `_onEquipmentChanged` and in `OnEnable`. |
| `EquipmentSlotUI` | One 88×88 `UI_SlateWell` slot: icon, empty-well label, caption, outer ring, leader line (an `Image` under `EquipmentPanel/LeaderLines`). Paints the state `EquipmentUI` gives it (`SetState`) and forwards click / double-click (own 0.3 s timer) / right-click / drag / drop; no equip logic. Drag ghost like `ItemSlotUI` (root canvas, `raycastTarget` off, cleared in `OnDisable`). |
| `EquipmentPanelRules` | Pure paper-doll rules (`EquipmentPaperDollTests`): `IsValidTarget` (= `EquipmentRules.FitsSlot`), `IsValidSwapTarget`, `ShowsOffhandGhost`, `ActionSlot` (ghost → Weapon), `ResolveFrame` (valid-hover > valid > selected > hover), captions / empty labels. |
| `IItemDragListener` | Optional host interface `ItemSlotUI` calls on drag begin / end (`InventoryUI` → equipment highlight). Container / trade hosts don't implement it. |

---

## Data Flow

```
InventoryUI  (IScreenPanel)
  ├── ItemSlotUI × N    (spawned from _itemSlotPrefab into _contentRoot)
  ├── ItemDetailPanelUI (shared between inventory slots and equipment slots)
  ├── ActionBarUI       (cross-panel drop target for action bar assignment)
  └── EquipmentUI       (paper doll: Surface, Header, Divider, Silhouette, LeaderLines)
        └── EquipmentSlotUI × 7
```

---

## IScreenPanel & Drag & Drop

- `IScreenPanel`, cursor and drag-ghost rules: `Scripts/UI/CLAUDE.md`. `InventoryUI.OnScreenOpen()` also refreshes the
  slots; `OnScreenClose()` also closes the context menu.
- Both `ItemSlotUI` (inventory) and `ActionBarSlotUI` (HUD) can be drag sources and drop targets.
- Cross-panel drops (inventory → action bar) are handled by `ActionBarUI.HandleDrop`.

---

## Context Menu (34C, spec-inventory-context-menu)

- **One menu everywhere:** `ItemContextMenuUI.Open(prefab, canvas, screenPos, model, quickBarHoldings, onPick,
  onQuickBarSlot, onClosed, blockerSiblingIndex)` on the Inventory list, the paper doll (Unequip menu) and the container /
  trade lists. Prefab `Prefabs/UI/Inventory/ItemContextMenu.prefab` (`_contextMenuPrefab` on the three hosts), built by
  `Editor/UI/ItemContextMenuLayoutBuilder` (`Tools/UI/Build Item Context Menu`, idempotent; also builds the split card,
  the trade screen's Sell all button and the wiring). The old Inventory / Container / Trade context-menu prefabs are gone.
- **What it lists** = pure `ItemContextMenuRules.Build(ContextMenuHost, ContextMenuFacts)` (`ItemContextMenuRulesTests`):
  groups split by hairlines; Inventory list `Equip · Read · Use · Put on quick bar | Split stack | Drop` (Drop danger, last);
  paper doll `Unequip · Put on quick bar | Drop`; other list = the transfer verb only (Take / Buy with its total);
  player list on a two-list screen = `Put / Sell | Equip · Put on quick bar | Split stack` (no Use / Drop there).
  Quest / key items (`!CanPlayerPart`) get no Drop / quick bar / transfer; an empty model opens **no** menu (right-click never
  changes the pick). Use shows disabled when `UsableItemSO.CanUse()` is false.
- **Quick-bar submenu:** six rows "Slot N" + what each holds (`ActionBarUI.SlotHoldings()`, "empty"); opens on hover or
  click, flips left at the screen edge. Picking a slot = `ActionBarUI.AssignFromMenu(slot, index, item)` (replaces what it
  held; an equipped item passes `ActionBarSystem.EQUIPPED_INDEX`). Container / trade reach the bar through `_actionBarUI`
  (a `UICanvas` override).
- **Every pick revalidates**: the host checks the captured slot index still holds the item before acting (the list may
  have changed while the menu was open). The menu closes **before** the callback runs.
- **Split stack** = `SplitStackCardUI` (`SplitStackCard.prefab`, `_splitCardPrefab`): − count + (Shift ×10), Enter
  confirms, Esc / a click outside cancels. `SplitStackRules`: default half, range 1…count−1. Confirm →
  `InventorySystem.SplitStack(index, count)`: the new stack goes on the row right after; a later pickup stacks into the
  first stack with room.
- **Esc ownership:** `Scripts/UI/UiCancelGuard` (static Push / Pop) — the menu and the split card push while open; every
  other Cancel listener (`UIScreenManager`, `ContainerUI`, `NPCTradeUI`) returns while `UiCancelGuard.Blocks` (open, or
  released this frame — all Cancel listeners fire on the same press in no fixed order).
- Blocker: a transparent full-screen `Image` + `AnyButtonClickListener` made by the menu (Inventory: just above the
  `Menus` branch, so the docked quick bar stays clickable). The chevron is two `Image` strokes (the body font has no "›").
- `ContextMenuRowUI`: 42 px row, hover = `UiSlate.RowSelected` fill + 6 px bone bar, label bone / danger / disabled.

## Reading window (spec-readable-documents)

An item with a `DocumentSO` (`ItemSO.document`, `ScriptableObjects/Items/CLAUDE.md` → Documents) opens in `DocumentWindowUI`
(`Prefabs/UI/Inventory/DocumentWindow.prefab`, built by `Tools/UI/Build Document Window`): `InventoryUI.ReadItem(slot)`, from a
double-click, the menu's Read row or the card's Read button. **Inventory tab only**: a double-click in a container / trade list still moves the item.

- **Double-click order:** Equip, then Read, then Use. A recipe is therefore shown, and its window has **Learn** (`DocumentText.UseVerb`).
- **Pages:** one TMP text in `TextOverflowModes.Page`, cut at `<page>` and wherever a page is full; a book's facing page holds the same text one page on.
  The page texts sit under `UiTextScaleIgnore`: the window sizes them itself, so larger text runs on to more pages and never shrinks.
  TMP marks letters of the pages not on show as `isVisible = false`: a check has to turn the pages (`DocumentTextTests`).
- **Hands:** `_hands` gives each `DocumentHand` its font, material, size and line pitch; tables are set by `DocumentText.Row` (`Art/UI/CLAUDE.md` → Document pages).
- **Closing:** Esc (`UiCancelGuard`), Close, a click beside the page, the tab closing or changing, the item leaving the inventory.
- World objects that ask for a decision (`ReadableObject`, a dialogue with choices) are something else and don't use it.

## Paper Doll (Equipment)

- **One selection** across grid + equipment: `InventoryUI.SelectSlot` clears the equipment selection; an equipment click
  (`OnEquipmentSelected`) clears the grid one without hiding the detail; an empty-slot click clears both and the detail.
  `RefreshSlots` re-shows the equipment detail when the grid has no selection, so `HandleEquipmentSlotsChange` refreshes
  `EquipmentUI` **first** (listener order isn't fixed). An equipment selection drops when its slot's item changes.
- Frame tints multiply `UI_SlateWell` (normal bone, hover white, selected torch; set by the equipment builder) plus valid / valid-hover
  moss tints; selected and valid also turn on the outer ring, widen the leader line to 3 px and brighten the caption.
- Layout lives in `EquipmentPanel.prefab` / `EquipmentSlot.prefab`, built by `Editor/UI/InventoryEquipmentLayoutBuilder`
  (`Tools/UI/Build Equipment Paper Doll`, idempotent). Change positions / line ends there and rebuild; it also reverts the
  slot-rect overrides the old `VerticalLayoutGroup` left in `InventoryUI.prefab`.
- The UI adds no equip rules: drops call `EquipmentSystem.Equip(index, slot)` (refused unless `FitsSlot`) and
  `SwapEquipped` (`EquipmentRules.CanSwap`: only Ring1 ↔ Ring2 passes). Equipment → action bar drag stays unsupported.

---

## ItemDetailPanelUI Notes

- No per-type sections (new rows / categories go in `ItemDetailFormatter`). Action buttons live in the per-host actions prefabs (`InventoryDetailActions`,
  `TradeDetailActions`, `ContainerDetailActions`).
- Layout (root `VerticalLayoutGroup`): `Header` (icon + name + category) → `Comparison` (TMP, hidden when nothing is compared) → `StatsSection` → `DescriptionSection` → `Spacer` (flexible) → `PriceSection` → `ActionsContainer`. Empty sections hide with their divider.
- `Show(item, ItemPriceContext)`: `NPCTradeUI` passes `Buy` (NPC side) / `Sell` (player side); inventory, equipment and containers use the default `Value`; `CookingUI`'s recipe card passes `None` (`_priceSection` → `PriceSection` hidden). The trade buttons read `Buy` / `Sell` (`Buy ×N` with Shift — see `CONTAINER_TRADE.md` → Bulk Transfer; price lives in the panel).
- All display decisions (category, rows, order, polarity, price) live in `ItemDetailFormatter` — change and test them there, not in the MonoBehaviour.
- **Comparison (33A):** only cards of items picked in a list pass `worn`: `InventoryUI.UpdateDetailPanel`, `NPCTradeUI` and `ContainerUI` (their `_equipmentSystem` is a `Player.prefab` override; they also listen to `OnEquipmentChanged`, wired in their own prefabs, because the quick bar still equips while they are open: lists refreshed, the carded item reselected if still at its index). The paper-doll card (`ShowEquippedDetail`), Give and crafting never do. The Inventory layout preview compares the first row with another item of its slot (`UILayoutCapture.PreviewWorn`).
- Stat rows are pooled under `StatsSection/StatRows`: instantiated only when more are needed, extras `SetActive(false)`. Never destroy rows on `Show`.
- **`ActionsContainer` must never be deleted/recreated** — each host statically nests its actions prefab under it (by fileID). Move/reorder only. It has no `ContentSizeFitter` (the root layout group sizes it).
- Host prefabs (`InventoryUI`, `NPCTradeUI`, `ContainerUI`, `CookingUI`) must only override the nested panel's **root** RectTransform/GameObject. Child overrides orphan on the next panel rebuild.
- `EquipmentUI._itemDetailPanel` points at the same shared panel inside `InventoryUI.prefab`.
- Item descriptions are flavour text; numeric effects belong in stat rows (`ItemDetailFormatter.BuildStatLines`).

---

## Slate & Bone layout (Inventory tab; container / trade / give in `CONTAINER_TRADE.md`)

spec-inventory-slate-and-bone-proof: the first screen in the game-wide UI direction (UX decision log
`planning-artifacts/ux-designs/ux-…-2026-12-11/`). Colours come from `Scripts/UI/UiSlate.cs`.

- Built by `Editor/UI/InventorySlateLayoutBuilder` (`Tools/UI/Build Slate Inventory`, idempotent): heading font asset,
  `InventoryRow.prefab`, the type-menu row, `Scrim` / `Column` / `DetailCard` in `InventoryUI.prefab`, the tab words, the quick-bar dock,
  and the `UICanvas` wiring. The paper doll keeps its own builder (`Tools/UI/Build Equipment Paper Doll`), now at
  1396,150 with no frame. Change a constant there and rebuild; don't hand-edit the prefab.
- `Column` holds the column header (its TYPE heading is the filter), the filter's component host `FilterBar` and
  its `FilterMenu` (last sibling), no title: the screen tabs sit above as words, `List/Viewport/Content` (`_contentRoot`,
  a `ScrollRect`) and, under the list, the gold (where the stack count was until 2026-12-12). The old `InventoryPanel` instance was removed with the prefab (spec-two-list-screens-slate-and-bone).
- `DetailCard` (`_detailCard`) wraps the shared `ItemDetailPanel` (reparented, root `Image` cleared). `InventoryUI`
  shows it while the panel is active and places it in `LateUpdate` with `ItemRowRules.CardTop` (beside the selected row,
  clamped to the list and the screen; y 150 for an equipped item). The panel's colours and heading font are applied in
  code (`ItemDetailPanelUI.ApplySlateSkin`, called from `InventoryUI.Awake`) because hosts may only override its root.
- While the tab is open the HUD is hidden (`HudVisibilityUI.AddHider`), the quick bar is docked in the column
  (`HudDockUI`, at the marker `Column/QuickBarDock` so it follows the column at any screen size) and the vitals under
  the paper doll (`_vitalsDock` at the `VitalsDock` marker, 1474,1060 bottom-left); all are released in
  `OnScreenClose` and `OnDisable`. `_hud` / `_quickBarDock` / `_vitalsDock` are `UICanvas` overrides. The quest banner,
  toasts and bark subtitles still show over the open tab (spec-hud-slate-and-bone).
- `EquipmentUI._gridDropArea` is `Column/List/Viewport`: an equipped item released on the list unequips; released on
  the quick bar, the tab strip or the title it does nothing.
- The context-menu blocker sits just above the `Menus` branch (below `Game`), so the docked quick bar stays clickable
  while a menu is open.
- The card is placed by `InventoryUI.PlaceCard` (from `LateUpdate`): it forces the list and card layout when rows or
  the card content changed, because `LateUpdate` runs before the canvas layout pass. It shows the card from
  `ItemDetailPanelUI.IsShown`, not from the panel's active state.
- Not done yet (deferred): search, sortable columns, multi-select, stolen badge, captions instead of tooltips
  (32C). Junk marking was dropped for the **Trade Goods** type (`ItemSO.isTradeGood`, spec-inventory-context-menu).

---

## "New" badge (spec-inventory-new-item-badge)

- Row name cell = `Name` · `NewBadge` (torch lozenge + "new" in `text-second`, like every badge word; built inactive) · `InUse` ("in use", crafting only; built inactive).
- **Inventory tab only:** `InventoryUI.RefreshSlots` calls `ItemRowUI.SetNew(_inventorySystem.IsNew(item), handler)` after
  `Bind`; `Bind` resets it, so the container / trade / give / crafting lists never show it.
- Acknowledged per item kind: the first hover **with pointer movement** (enter or `IPointerMoveHandler`; a row scrolled or
  rebuilt under a still cursor gets a zero-delta enter and does not count) calls the handler (`InventorySystem.MarkSeen`,
  other rows of the item hide at once) and the hovered row keeps its badge until the pointer leaves; `SelectSlot` (also
  a click on the already-picked row) and the context menu mark seen and hide at once. The reselect in `RefreshSlots` is
  not a pick: a stack grown while picked shows its badge again. `MarkSeen` raises **no** `_onInventoryChanged`.
- The marks themselves (what marks, `ReturnItem`, save): `Scripts/Inventory/CLAUDE.md`.

---

## Topic files

| File | Read when |
|------|-----------|
| `CONTAINER_TRADE.md` | Touching `ContainerUI` / `NPCTradeUI` / their side + detail-action classes / `BulkTransferRules` (loot mode, Shift ×10, Take All, trade close paths) |

---

## Gotchas

- `InventoryPanel.prefab` is retired (spec-two-list-screens-slate-and-bone): no screen used it after the slate layouts. `InventoryUI._goldText` → `Column/GoldValue`. `ItemSlot.prefab` is retired too (spec-crafting-slate-and-bone, `CraftingSlateLayoutBuilder.RetireItemSlot`): the crafting screen lists materials as `InventoryRow`s. `ItemSlotUI` (the script) stays: `ItemRowUI` derives from it.
- A host that rebuilds its rows and reselects in the same call must detach the old rows before `Destroy` (it is deferred): `root.GetChild(index)` would otherwise return the dying row (`ContainerUI` / `NPCTradeUI` / `GiveItemUI.RefreshGrid`).
- `ItemSlotUI.Bind` / `SetSelected` / pointer enter-exit are `virtual` for `ItemRowUI`. A subclass must not declare its own `OnDisable` (Unity would stop calling the base one, which drops the drag ghost).
- `EquipmentSlotUI` does **not** subscribe to events — `EquipmentUI.Refresh` calls `Bind(item, ghost)` + `SetState` on each slot after `_onEquipmentChanged` fires.
- `EquipmentPanel` starts inactive: its slots are initialized in `EquipmentUI.Awake` on the first open, so anything painted before activation is lost — `EquipmentUI.OnEnable` repaints.
- `InventoryUI` adds an `AnyButtonClickListener` component to `_panelRoot` at runtime in `Awake` — do not add it manually in the prefab.
