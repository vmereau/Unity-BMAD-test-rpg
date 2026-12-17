# Container & Trade Screens — `ContainerUI`, `NPCTradeUI`, bulk transfer

> Read when touching `ContainerUI`, `NPCTradeUI`, `ContainerSideUI` / `TradeSideUI`, `ContainerDetailActions` /
> `TradeDetailActions` or `BulkTransferRules`. Shared detail-panel / prefab rules: `CLAUDE.md` (this folder).

---

## Slate & Bone layout (container, trade, give)

spec-two-list-screens-slate-and-bone, UX pick 13A "Centre lane" (decision log entries 12–13). Built by
`Editor/UI/TwoListSlateLayoutBuilder` (`Tools/UI/Build Slate Two-List Screens`, idempotent; runs the inventory builder
first for the shared row, then retires `InventoryPanel.prefab`). Change a constant there and rebuild; don't hand-edit.

- Each side object (`ContainerSide` / `PlayerSide`, `NpcSide` / `PlayerSide`, Give's `PlayerSide`) **is** its slate
  column, so the rows still report to its side component. Lists are `List/Viewport/Content` scroll views of
  `InventoryRow` rows; the trader's rows show the buy price (heading PRICE).
- `DetailCard` wraps the shared `ItemDetailPanel` (root `Image` cleared, skin applied in each host's `Awake` through
  `ItemDetailPanelUI.ApplySlateSkin`); `DetailCardFollowerUI` on the root keeps it level with the picked row of
  either list. Give: hint, panel and Give / Cancel all live in the card, shown with nothing picked; the panel GO is
  turned off while the hint shows so its height doesn't stay.
- Titles: "Container" / "Inventory"; the trader's name (`NPCTradeUI.Open(inv, gold, npcName)`, from `DialogueSystem`,
  "Trader" when empty); "Give to <NPC>". Gold: under the player's list (container, trade) and the trader's list;
  none under a container's list (gold lies in it as a row) and none in Give.
- Take All is the `TakeAll` button in the container's title line ("R" key well + "TAKE ALL"); R is the only key.
- Right-click opens the shared item context menu (34C, `CLAUDE.md` → Context Menu): on the container / trader list only
  Take / Buy (its total, disabled when the player can't pay); on the player's list Put / Sell, then Equip · Put on quick
  bar, then Split stack. Esc closes the menu first (`UiCancelGuard`), the window on the next press.
- Not done (deferred): search / sort, drop onto an empty list area (drop works on rows only, as before), the
  unavailable look below for Give and the Inventory tab's Use (their word stays bone).
- **Unavailable Buy / Sell** (spec-unavailable-button-look): `SlateButton.SetAvailable(button, label, available)` greys the
  word (`UiSlate.Disabled`) with the outline (the prefab's disabled tint, written by `SkinActionButtons(root, greyDisabled:
  true)`); a ColorTint button only tints its outline, so never set `interactable` alone on these. The card's price turns
  danger when the buyer can't pay (`ItemDetailPanelUI.Show(…, affordable)`, `BulkTransferRules.CanPay`). A double click on
  a row the player can't pay for → refusal toast `NPCTradeUI.NOT_ENOUGH_GOLD` on `_onTradeRefused`.

---

## ContainerUI Take-Only (Loot) Mode

- `ContainerUI.TakeItem` validates destination/source and adds successfully before removing one source item, then raises `OnContainerItemTaken` with source inventory and item. The channel is wired on `Prefabs/UI/Container/ContainerUI.prefab`; quest listeners filter the source. Opening and restoring inventories never raise it.
- `ContainerUI.Open(InventorySystem containerInventory, bool takeOnly = false)` — the two-pane take/put screen. `takeOnly = true` is **corpse loot**: the player can take from the container side but cannot deposit. World containers pass `false` (full take/put).
- The flag arrives via `ContainerOpenRequestData.takeOnly` (raised by `ContainerInteractable` = its serialized `_takeOnly`, default `false`; the WarehouseInventory crates set it so the player can't put goods in and take them back, by `EntityPresence`/`NPCPresence` corpse loot = `true`), forwarded through `ContainerSystem.HandleContainerOpenRequested` → `ContainerUI.Open(inv, takeOnly)`.
- In take-only mode all four player→container Put paths are suppressed: double-click (`OnSlotDoubleClicked`), context menu (no Put entry on the player side; Equip, quick bar and Split stay), the `PutItems` backstop guard (behind `PutItem` / `PutBatch`), and the detail-action Put button (`ContainerDetailActions.Bind(..., takeOnly)` hides it). Take paths stay fully functional; the player grid stays visible (you see your own inventory while looting).
- Auto-close: `_onPlayerDied` always; `_onLootSourceLost` (`GameEventSO_Inventory`) when the raised inventory is the open
  one — a knocked-out NPC starting to get up.
- `_takeOnly` is reset on **every** `Open`, so a corpse open never leaks take-only state into a later world-container open (and vice-versa).

---

## Bulk Transfer (Take All + Shift ×10)

- `BulkTransferRules` (pure, `BulkTransferRulesTests`): `Quantity(bulk, slotCount, unitPrice, budget)` = 1 without Shift,
  else `min(10, slot units, budget / unitPrice)`, never below 1 while the slot exists (unaffordable → ×1, button
  disabled by the caller); price ≤ 0 = no cap. `ActionLabel("Buy", 7)` → `Buy ×7`.
- `ContainerUI` / `NPCTradeUI` poll `UI.BulkModifier` in `Update` and repaint the selected slot's buttons (and the
  trade price row: `ItemDetailPanelUI.Show(item, ctx, quantity)` → `Price (×7)` + total) when Shift changes.
  Double-click / detail buttons call `TakeBatch` / `PutBatch` / `BuyBatch` / `SellBatch` (batch recomputed at click);
  the context menu captures its quantity when it opens. Each unit still goes through the one-unit rules, so
  `OnContainerItemTaken` fires once per unit.
- **Take All** (`ContainerSide/TakeAllButton`, an `ActionButton` with an added label, + `UI.TakeAll` = R): moves every
  unit, closes the window once the container is empty (a refused unit, e.g. gold, keeps it open). R is polled in
  `Update` on purpose: the Player map's R (`DrawWeapon`) callback runs first and is refused while the cursor is
  unlocked (`IsBusy`) — closing from a callback could re-lock the cursor first and draw the weapon.

---

## Sell all trade goods (spec-inventory-context-menu)

- `NPCTradeUI._sellAllButton` (`PlayerSide/SellAllTradeGoods`, built by `TwoListSlateLayoutBuilder.BuildSellAll`, right of
  the player's gold) reads "Sell all trade goods (Ng)" (`TradeGoodsSale.ButtonLabel`, N = full sell value) and is hidden
  when the player carries none (`ItemSO.isTradeGood`, can part, sell value > 0). No confirmation (user's call).
- `SellAllTradeGoods` sells stack by stack through the one-unit trade rules (`TradeUnits`), so the trader's gold caps it:
  a stack the trader can't pay in full is partly sold and the cheaper stacks after it are still tried. One titled toast
  ("SOLD" + `TradeGoodsSale.ResultLine`: "5 trade goods for 42g" / "3 of 5 trade goods for 30g") on `_onTitledToast`, one
  log line. Nothing sold → refusal toast "The trader can't pay for them." on `_onTradeRefused` (`OnTradeRefused`,
  listened to by `NotificationToastUI`).

---

## Trade Window Close Paths

- `NPCTradeUI` closes on Escape (`UI.Cancel`, unless `UiCancelGuard.Blocks`: a context menu or split card takes it), on `OnPlayerKnockedOut`, and on `OnDialogueCloseRequested`
  (`GameEventSO_DialogueCloseRequest`, wired on `UICanvas.prefab`) when the requesting `NPCPresence`'s own
  `InventorySystem` is the one being traded with, e.g. an NPC leaving the world through `FactRemovedObject`
  (`Scripts/World/FACT_OBJECTS.md`). All three are listened to only while the window is open (`OnEnable` / `OnDisable`).
