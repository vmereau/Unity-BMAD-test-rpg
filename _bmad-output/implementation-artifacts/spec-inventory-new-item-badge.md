---
title: 'Inventory "new" badge on items not yet looked at'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '46750a12'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** After looting, buying or being rewarded, the player can't tell which rows of the Inventory tab are new; the "new" badge of the Slate & Bone direction was deferred.

**Approach:** The player's `InventorySystem` keeps a saved set of unseen item kinds, marked on every acquisition. The Inventory tab shows a torch lozenge + "new" badge on their rows (next to "quest" when both apply), cleared when the player hovers or selects the row.

## Boundaries & Constraints

**Always:** Badge = the design system's badge (8 px torch square turned 45° + word "new"), in the row's name cell, before the quest badge when both show. Marks are per item kind (`ItemSO`), so moves, splits and stacking keep them. Every acquisition marks: world pickup, container / corpse loot, purchase, quest / dialogue reward, crafted result, harvest, pickpocket. Returns never mark: unequip / displaced-by-equip, the dialogue give-back, crafting refunds, save restore, starting items. The last unit of an item leaving the inventory drops its mark. Marks are saved; a save without them loads with nothing new.

**Ask First:** Any change to the shared `InventoryRow` layout beyond adding the second badge (column widths, name-cell spacing).

**Never:** The badge on the container / trade / give / crafting lists. A hint outside the list (tab word, HUD) — deferred to `docs/IDEAS.md`. Sorting new items first. Raising `_onInventoryChanged` when a mark clears. Hand-editing `InventoryRow.prefab`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Pickup | Player picks up a sword, opens Inventory | Sword row shows ◆ new | N/A |
| Hover | Pointer enters the new row | Marked seen; badge stays until the pointer leaves, then hides | N/A |
| Select | Click / right-click a new row | Badge hides at once, marked seen | N/A |
| Quest + new | Quest key just received | ◆ new ◆ quest; after seen, ◆ quest only | N/A |
| Stack grows | Seen potion ×2, picks up one more | Potion row new again | N/A |
| Split stacks | Two stacks of an unseen item, hover one | Other stack's badge hides at once | N/A |
| Unequip | Equipped sword dragged back to the list | No badge | N/A |
| Old save | Save without the field | Nothing new | Null → empty set |
| Unknown id | Saved id missing from the catalog | Skipped | Warn |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Inventory/InventorySystem.cs` -- `AddItemCore` is the single acquisition funnel; `_isInitializing` already gates starting items
- `Assets/_Game/Scripts/Inventory/EquipmentSystem.cs` -- 4 `AddItem` calls (lines ~134/140/162/199) that return items from equipment
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- `GiveItemToNpc` give-back (~612)
- `Assets/_Game/Scripts/UI/Crafting/CookingUI.cs` -- `Refund` re-adds consumed materials
- `Assets/_Game/Scripts/Core/Save/SaveData.cs` -- `PlayerSaveData`
- `Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs` -- capture / restore (restore marks after `RestoreSlots`)
- `Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs` / `ItemRowRules.cs` -- badge painting and words
- `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- `RefreshSlots` binds rows (~599), `SelectSlot` (~467), `_slotViews`
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- builds `InventoryRow.prefab` badge (~213)

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Inventory/InventorySystem.cs` -- add a `HashSet<ItemSO>` of unseen kinds: `AddItemCore` marks on success unless initializing or called through new `ReturnItem(ItemSO)` (adds without marking); `IsNew(item)`, `MarkSeen(item)` (no change event); drop the mark when `CountOf` reaches 0 after `RemoveItem` / `DecrementStack`; `RestoreSlots` clears marks; `CaptureNewItemIds()` / `RestoreNewItems(IEnumerable<ItemSO>)` (keeps only items held) -- single funnel covers every acquisition path
- [x] `EquipmentSystem.cs`, `DialogueSystem.cs` (give-back), `CookingUI.cs` (`Refund`) -- use `ReturnItem` -- returns must not mark
- [x] `Core/Save/SaveData.cs` + `Player/PlayerSaveAdapter.cs` -- `List<string> newItems` (null in old saves) captured from item ids, restored via `catalog.FindById` after `RestoreSlots`, unknown ids warned and skipped
- [x] `UI/Inventory/ItemRowRules.cs` -- `NEW_BADGE = "new"` -- one source for the word
- [x] `UI/Inventory/ItemRowUI.cs` -- `_newBadgeRoot`; `Bind` resets new to off; `SetNew(bool)` (host calls after `Bind`); `Acknowledged` callback (`Action<ItemRowUI>`) raised once on pointer enter while new; hovered badge hides on pointer exit; `SetSelected(true)` hides it at once -- other hosts never call `SetNew`, so they never show it
- [x] `UI/Inventory/InventoryUI.cs` -- after each row `Bind`, `SetNew(_inventorySystem.IsNew(item))` and subscribe `Acknowledged`; on acknowledge / `SelectSlot` / context menu open: `MarkSeen(item)` and `SetNew(false)` on every other shown row of that item -- no full repaint
- [x] `Editor/UI/InventorySlateLayoutBuilder.cs` -- build `NewBadge` (lozenge + "new") as the name cell's child before `Badge`, wire `_newBadgeRoot`; rerun `Tools/UI/Build Slate Inventory` and `Tools/UI/Apply UI Scale Setup` if the builder requires it
- [x] `Assets/Tests/EditMode/InventorySystemTests.cs`, `PlayerSaveAdapterTests.cs` -- marking / `ReturnItem` / last-unit drop / restore filter / old-save null
- [x] `docs/IDEAS.md` -- entry: hint on the Inventory tab word while items are new
- [x] `Scripts/UI/Inventory/CLAUDE.md`, `Scripts/Inventory/CLAUDE.md` -- record the mark rules, `ReturnItem`, and remove "new" from the deferred list

**Acceptance Criteria:**
- Given the Inventory tab is open, when an item is added (e.g. quick-bar crafting or toast loot), then its row shows the badge after the repaint.
- Given new marks exist, when the game is saved and loaded, then the same rows show the badge.
- Given a new item, when it is shown in the container, trade, give or crafting lists, then no "new" badge appears there.
- Given the row is new, when the badge hides, then `_onInventoryChanged` is not raised.

## Design Notes

A per-kind set rather than a flag on `InventorySlot`: slots are immutable structs rebuilt by splits, swaps and stacking, and the save already stores slots by index. Marking happens in `InventorySystem` (not at each call site) so future acquisition paths mark by default; returns opt out explicitly. NPC inventories track marks too (never shown, never saved) — cheaper than a per-prefab flag.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, and no `error CS` in the console (test assembly compiled)

**Manual checks (if no CLI):**
- Play: pick up an item, open Inventory → ◆ new; hover then leave → gone; reopen → still gone; save/load keeps unseen marks.
- `UILayoutCapture.CheckMatrix()` -- the two badges fit at 200 % text size without overlapping the type column.

## Suggested Review Order

**Marking (where "new" comes from)**

- One set of unseen item kinds; every add funnels through `AddItemCore`.
  [`InventorySystem.cs:74`](../../Assets/_Game/Scripts/Inventory/InventorySystem.cs#L74)

- `ReturnItem` is the opt-out for things the player already had.
  [`InventorySystem.cs:116`](../../Assets/_Game/Scripts/Inventory/InventorySystem.cs#L116)

- Last unit leaving drops the mark (`RemoveItem` / `DecrementStack`).
  [`InventorySystem.cs:146`](../../Assets/_Game/Scripts/Inventory/InventorySystem.cs#L146)

- Equipment returns switched to `ReturnItem` (also give-back, crafting refund).
  [`EquipmentSystem.cs:140`](../../Assets/_Game/Scripts/Inventory/EquipmentSystem.cs#L140)

**Acknowledging (Inventory tab)**

- Hover counts only with pointer movement; badge stays until the pointer leaves.
  [`ItemRowUI.cs:113`](../../Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs#L113)

- Host clears the mark and hides the badge on other rows of the kind, no repaint.
  [`InventoryUI.cs:504`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L504)

- Reselect after a refresh is not a pick: a grown stack keeps its badge.
  [`InventoryUI.cs:642`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L642)

- Clicking the already-picked row acknowledges it.
  [`InventoryUI.cs:473`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L473)

- Badge state API; `Bind` resets it so other screens never show it.
  [`ItemRowUI.cs:59`](../../Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs#L59)

**Save**

- Item ids saved; null in older saves means nothing new.
  [`SaveData.cs:80`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L80)

- Restored after the slots; unknown ids warned and skipped.
  [`PlayerSaveAdapter.cs:156`](../../Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs#L156)

**Layout**

- `NewBadge` built before the quest badge, word in `text-second`, inactive by default.
  [`InventorySlateLayoutBuilder.cs:242`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L242)

**Tests**

- Mark, return, split / move, last-unit drop, restore filter.
  [`InventorySystemTests.cs:638`](../../Assets/Tests/EditMode/InventorySystemTests.cs#L638)

- Save round-trip and old-save case.
  [`PlayerSaveAdapterTests.cs:189`](../../Assets/Tests/EditMode/PlayerSaveAdapterTests.cs#L189)
