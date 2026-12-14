---
title: 'Item card comparison with the equipped item (UX 33A)'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: 'b7440ec5'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The item card shows an item's stats alone, so the player can't tell whether a sword or a ring is better
than what they wear without opening the worn item's card (UX EXPERIENCE.md → Comparison, decision log 26 → 33A).

**Approach:** When the carded item would replace something worn, the card shows "Compared with <item> (equipped)" under
its header, and each stat value is followed by its signed difference in moss (better) or danger (worse), with the sign.

## Boundaries & Constraints

**Always:**
- Compared items = what equipping would push out: the target slot's item (`EquipmentRules.TryGetTargetSlot`) plus the
  conflicting slot's item (`TryGetConflictingSlot`, e.g. a two-hander's shield). Nothing pushed out → no line, no diffs.
- Line text: "Compared with A (equipped)" / "Compared with A and B (equipped)", `UiSlate.TextSecond`, body face ≥ 18.
- Numeric stat: value then its difference (new − sum of compared): `+4` moss, `−2` danger (U+2212, in the body font
  atlas); a difference of 0 shows nothing. Lower-is-better stats (shield Block Stamina) flip the colour, not the sign.
- Word stat that changed (Scales with): "was Strength" in neutral bone colour. Same word → nothing.
- A numeric stat only the compared item has gets its own line: value "—" (text-second), difference = −old.
- Shown on cards of items picked in a list: Inventory tab, both lists of trade, both lists of container. Never on the
  card of a worn item (paper-doll pick), Give, or crafting cards.
- All decisions in a pure, EditMode-tested formatter; the panel and row only paint. Colour comes with a sign or word.

**Ask First:** Changing `ItemDetailPanel.prefab` beyond adding the one comparison text; changing any existing stat
row's label or value text.

**Never:** Context menu, junk, split stack, captions (deferred: deferred-work.md → spec-item-card-comparison split).
No dimmed side-by-side card, no Shift toggle. No tooltip. No new prefab per host.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior |
|----------|--------------|---------------------------|
| Better weapon | Damage 22 vs worn axe 18 | "Compared with Woodcutter's Axe (equipped)"; `Damage +22 +4` (diff moss) |
| Empty slot | Helmet, no helmet worn | No comparison line; stats as today |
| Two-hander | Worn axe + shield | "Compared with Axe and Oak Shield (equipped)"; shield's defense lines appear as `— −3` |
| Rings | Both ring slots taken | Compared with Ring1's item (the one equipping bumps) |
| Word change | Scales with Dexterity vs Strength | `Scales with Dexterity was Strength` |
| Lower is better | Block Stamina 8 vs 10 | `8 −2` in moss |
| Same item | Second copy of the worn sword | Line shown, no differences |
| Torch over shield | Torch vs worn shield | Line shown; shield's lines appear as `— −n` / Perfect Block `— −0.25 s` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs` -- builds stat lines; `AddBonus`, `Signed`, shield rows.
- `Assets/_Game/Scripts/UI/Inventory/ItemStatLine.cs` -- row data (label, value, polarity).
- `Assets/_Game/Scripts/Inventory/EquipmentRules.cs` -- target / conflicting slot rules (read only).
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs` -- paints the card; `ApplySlateSkin`, `Show`, `ColorFor`.
- `Assets/_Game/Scripts/UI/Inventory/ItemStatRowUI.cs` -- one label/value row (value TMP has rich text on).
- `Assets/_Game/Prefabs/UI/Items/ItemDetailPanel.prefab` -- root VerticalLayoutGroup: Header → StatsSection → …
- `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- `UpdateDetailPanel` (grid pick) vs `ShowEquippedDetail`.
- `Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs`, `ContainerUI.cs` -- card `Show` calls; no equipment ref yet.
- `Assets/_Game/Prefabs/Player/Player.prefab` -- nests `UICanvas`; host fields are wired as overrides here.
- `Assets/Tests/EditMode/ItemDetailFormatterTests.cs` -- existing formatter tests.

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemStatLine.cs` -- add optional numeric value, lower-is-better flag, diff
  text and diff polarity (defaults keep every current constructor call valid) -- data for the comparison.
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemComparison.cs` -- new pure static: `ComparedItems(item, worn, into)`,
  `Line(compared)` → caption or null, `Apply(lines, comparedLines)` merging diffs and lost-stat lines; numeric lines set
  by `ItemDetailFormatter` (bonuses, damage, block stamina flagged lower-is-better, perfect block with its " s" and 2
  decimals) -- the 33A rules in one tested place.
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs` -- fill the numeric fields on its numeric lines.
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemStatRowUI.cs` -- `Set` takes an optional diff + colour, appended to the
  value as a rich-text colour run after a space -- one row, no prefab change.
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs` + `ItemDetailPanel.prefab` -- `Comparison` TMP text
  right after `Header` (hidden when empty, skinned text-second); `Show(..., IReadOnlyDictionary<EquipmentSlot, ItemSO>
  worn = null)` paints line + diffs -- hosts opt in.
- [x] `InventoryUI.cs`, `NPCTradeUI.cs`, `ContainerUI.cs` (+ `_equipmentSystem` field wired in `Player.prefab` for the
  two-list hosts) -- pass `Equipped` for list picks only -- where the comparison shows.
- [x] `Assets/Tests/EditMode/ItemComparisonTests.cs` -- every I/O matrix row plus the 0-difference rule.
- [x] `Assets/_Game/Scripts/UI/Inventory/CLAUDE.md` -- document `ItemComparison`, the `worn` argument and the
  `Comparison` text; drop "comparison lines" from the not-done list.

**Acceptance Criteria:**
- Given the Inventory tab with an axe worn, when the player picks a better sword, then the card shows the comparison
  line under the header and `+N` in moss after Damage.
- Given the trade screen, when the player picks a trader's helmet while wearing one, then the card compares with it.
- Given an equipped item picked on the paper doll, when its card shows, then no comparison line or difference shows.
- Given a stat row with no comparison, then its text and colour are exactly as before this spec.

## Design Notes

The diff stays in the value text (`22 <color=#91A26D>+4</color>`) so the stat-row prefab and its pool stay unchanged;
colours come from the panel's current polarity colours (slate skin: `UiSlate.Moss` / `Danger` / `Bone` / `TextSecond`).

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode, filter `ItemComparisonTests` + `ItemDetailFormatterTests` -- expected: all pass; then
  `read_console` shows no `error CS`.

**Manual checks (if no CLI):**
- Play mode: Inventory tab and a trader, cards for a better / worse / unworn item, captured with `UILayoutCapture`.

## Suggested Review Order

**Comparison rules (pure)**

- Entry point: which worn items equipping would push out, via the existing equip rules.
  [`ItemComparison.cs:33`](../../Assets/_Game/Scripts/UI/Inventory/ItemComparison.cs#L33)

- Merges diffs into the carded rows; adds "—" rows for stats only the worn item has.
  [`ItemComparison.cs:64`](../../Assets/_Game/Scripts/UI/Inventory/ItemComparison.cs#L64)

- One-sided rows are coloured by what they are (review fix: gained block was red).
  [`ItemComparison.cs:117`](../../Assets/_Game/Scripts/UI/Inventory/ItemComparison.cs#L117)

- "Compared with A and B (equipped)" line.
  [`ItemComparison.cs:43`](../../Assets/_Game/Scripts/UI/Inventory/ItemComparison.cs#L43)

**Row data**

- Numeric rows carry number, lower-is-better, decimals, unit; a flag so default rows are words.
  [`ItemStatLine.cs:48`](../../Assets/_Game/Scripts/UI/Inventory/ItemStatLine.cs#L48)

- Block Stamina flagged lower-is-better; Perfect Block number parsed from its shown text.
  [`ItemDetailFormatter.cs:123`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs#L123)

**Card painting**

- `Show` gains an optional worn set; null keeps today's card.
  [`ItemDetailPanelUI.cs:114`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs#L114)

- Compared items' rows built with the same formatter, then merged.
  [`ItemDetailPanelUI.cs:205`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs#L205)

- Diff appended as a rich-text colour run: no prefab change to the row.
  [`ItemStatRowUI.cs:20`](../../Assets/_Game/Scripts/UI/Inventory/ItemStatRowUI.cs#L20)

**Hosts**

- Inventory list picks compare; the paper-doll card does not.
  [`InventoryUI.cs:492`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L492)

- Trade passes the worn set and repaints on a quick-bar equip.
  [`NPCTradeUI.cs:253`](../../Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs#L253)

- Container: same repaint rule as after a take / put.
  [`ContainerUI.cs:121`](../../Assets/_Game/Scripts/UI/Inventory/ContainerUI.cs#L121)

**Peripherals**

- Layout preview compares the first row with another item of its slot.
  [`UILayoutCapture.cs:1059`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L1059)

- Tests: every I/O matrix row, review fixes, zero-difference rule.
  [`ItemComparisonTests.cs:12`](../../Assets/Tests/EditMode/ItemComparisonTests.cs#L12)
