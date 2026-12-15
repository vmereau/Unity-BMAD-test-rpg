---
title: 'Drop three redundant or misleading UI words'
type: 'feature'
created: '2026-12-15'
status: 'done'
route: 'one-shot'
---

# Drop three redundant or misleading UI words

## Intent

**Problem:** Playtest notes 001–003 of `docs/Playtest/2026-12-15/`: the ASKED word repeats what the grey text of a
dialogue option says, the sleep card's back-out button says "Get up" before the player sleeps, and the "quest" badge on
item rows repeats the type column's "Quest Item".

**Approach:** Remove the ASKED word and the quest badge, rename the button to "Cancel". An asked option and one that
can't be picked may look the same until hovered (accepted by the user). The "new" badge and the crafting words "in use"
stay. The layout builders are updated with the prefabs, so a rebuild keeps the result.

## Suggested Review Order

**Item rows**

- Only the crafting "in use" words are left after the name; no per-item badge
  [`ItemRowUI.cs:80`](../../Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs#L80)

- Type column: now the only mark of a quest item
  [`ItemRowRules.cs:24`](../../Assets/_Game/Scripts/UI/Inventory/ItemRowRules.cs#L24)

- Builder drops the old `Badge` child and builds `InUse` without a lozenge
  [`InventorySlateLayoutBuilder.cs:247`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L247)

**Dialogue options**

- Asked rows are greyed by the label colour alone
  [`DialogueOptionRowUI.cs:48`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueOptionRowUI.cs#L48)

- Builder removes a stale `Asked` child on rebuild
  [`DialogueSlateLayoutBuilder.cs:144`](../../Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs#L144)

**Sleep card**

- Button label, also changed in `UICanvas.prefab`
  [`MenusSlateLayoutBuilder.Screens.cs:208`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L208)

**Tests**

- A quest item says "Quest Item" in the type column, whatever its class
  [`ItemRowRulesTests.cs:82`](../../Assets/Tests/EditMode/ItemRowRulesTests.cs#L82)
