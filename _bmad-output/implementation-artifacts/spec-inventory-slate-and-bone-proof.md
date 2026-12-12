---
title: 'Inventory screen in the Slate & Bone look (proof on one screen)'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: 'e054d70c8bfc5825cd3c76f2d2181eab04b78232'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.decision-log.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.working/build_directions.py'
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The game-wide UI direction "Slate & Bone" was picked on HTML mockups only (decision log entries 3–8). It must be judged in the running game on one real screen before any other screen is restyled.

**Approach:** Rebuild the Inventory tab to the settled mockup (`.working/b-compare-2.html`, section 1): a slate column holding a one-row-per-stack item list, a detail card beside the selected row, the paper doll unframed on the right over the visible world, the quick bar docked in the column. Every current interaction keeps working; new list features are deferred.

## Boundaries & Constraints

**Always:**
- Tokens: slate `#171B24`, raised `#232936`, selected row `#2C3342`, well `#0E1118`, bone `#E4DCC8`, second text `#A7A9AC`, torch `#E0A35A`, moss `#8FA06A`, danger `#C96A5E`. One source for them in code.
- Headings (tabs, screen title, item name, "Equipment"): condensed capitals, Barlow Condensed SemiBold (OFL, added to the project). Body: the existing LiberationSans. No text under 18 px on this screen except key labels on quick-bar slots.
- Layout at 1920×1080 follows `B_CSS` in `build_directions.py`: column x 70, w 850, full height; rows 46 px (icon 42, name + badge, type, key stat, value); card x 944, w 430; paper doll at 1396,150; quick bar centred in the column at y 960.
- Selected row: 6 px bone bar on the left + `#2C3342` fill. Hover: `#232936`.
- Kept as today: click select, double-click primary action, right-click context menu, drag to a paper-doll slot, drag to a quick-bar slot, equipment drag back onto the list to unequip, filter tabs with counts, one selection across list and paper doll, paper-doll slots / leader lines / states.
- `InventoryPanel.prefab`, `ItemSlot.prefab`, `ContainerUI`, `NPCTradeUI`, `GiveItemUI`, `CookingUI` look and behave exactly as before.
- Built by an idempotent editor command, like the paper-doll builder.

**Ask First:**
- Any Meshy generation (cost shown first). Any change to a HUD element other than docking the quick bar while the Inventory tab is open.

**Never:**
- `generate_image` / OpenRouter. A `CanvasScaler`. Search, sortable columns, multi-select, mark-as-junk, comparison lines in the card, stolen / new badges, tab renames (Diary, Map, Character), restyling the other tab panels, the context menu or the HUD.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Row text | Sword (damage 18, sell 45) | "Sword" · "One-handed" (its category line) · "Damage 18" · "45" | N/A |
| Stack | Trout ×2 | Name "Trout ×2"; value is the unit value | N/A |
| No stat | Item with no stat rows | Key stat "—" | N/A |
| Quest item | `QuestItemSO` | Badge "❖ quest" after the name (glyph + word, not colour alone) | N/A |
| Card follows row | Select row n | Card top = that row's top, clamped so the card stays inside y 20–1060 | N/A |
| Row scrolled away | Selected row scrolled out of the list viewport | Card stays at the clamped edge nearest the row | N/A |
| Equipment selected | Click an occupied paper-doll slot | Card at y 150, same x | N/A |
| Nothing selected | No selection | Card hidden | N/A |
| Tab opened / closed | I pressed twice | HUD hidden and quick bar docked in the column; on close both restored | Also restored when the tab is closed by death, load or another tab |
| Other tab | J, P, K or O | HUD and quick bar as today | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- spawns slots into `_contentRoot`, selection, detail, context menu; open / close hooks
- `Assets/_Game/Scripts/UI/Inventory/ItemSlotUI.cs` -- grid slot shared by every item grid; base for the row
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs` -- `GetCategory`, `BuildStatLines` (pure) feed the row columns
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs` + `Prefabs/UI/Items/` -- shared detail panel; hosts override only its root
- `Assets/_Game/Editor/UI/InventoryEquipmentLayoutBuilder.cs` -- paper-doll builder (positions, colours, `Surface` frame)
- `Assets/_Game/Prefabs/UI/Inventory/InventoryUI.prefab`, `Prefabs/UI/TabBar.prefab`, `Prefabs/UI/UICanvas.prefab` -- hierarchy to rebuild / restyle
- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- tab button states
- `Assets/_Game/Scripts/UI/HUD/HudVisibilityUI.cs`, `ActionBarUI.cs` -- HUD hiding, quick bar
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- offscreen preview of the screen

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/UiSlate.cs` -- static colour tokens -- one source for scripts and the builder
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemRowRules.cs` -- pure: type text, key stat (first stat line with a value, else "—"), value text, name with "×N", badge text -- testable row content
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemSlotUI.cs` -- make `Bind`, `SetSelected`, pointer enter / exit virtual -- lets a row reuse click and drag
- [x] `Assets/_Game/Scripts/UI/Inventory/ItemRowUI.cs` -- `ItemSlotUI` subclass: fills the columns from `ItemRowRules`, paints selected bar / hover fill -- the list row
- [x] `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- place the card beside the selected row (pure clamp in `ItemRowRules`), re-place on scroll; register as HUD hider and dock / undock the quick bar on open / close -- card and HUD behaviour
- [x] `Assets/_Game/Scripts/UI/HUD/ActionBarDockUI.cs` -- `Dock(position)` / `Undock()`: moves the bar and lets it ignore the hidden HUD group while docked -- quick bar inside the inventory
- [x] `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- active tab label dark on bone, others second-text on slate -- tab strip states
- [x] `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- `Tools/UI/Build Slate Inventory`: font asset, `InventoryRow.prefab`, scrim + column + title + gold line + filter rail + column header + scroll list + footer in `InventoryUI.prefab`; the shared `InventoryPanel` instance left inactive; detail card restyle on the instance root plus a slate skin applied at runtime by `InventoryUI` (no child overrides); tab strip moved into the column and restyled; rewire `_contentRoot`, `_goldText`, `_filterBar`, `_gridDropArea` -- the layout
- [x] `Assets/_Game/Editor/UI/InventoryEquipmentLayoutBuilder.cs` -- panel at 1396,150, no surface frame, flat wells with a 2 px bone edge, slate tokens -- paper doll per pick 6A
- [x] `Assets/Tests/EditMode/ItemRowRulesTests.cs` -- matrix rows for row text, stack, no stat, quest badge, card clamp
- [x] `Assets/_Game/Art/UI/UI_METRICS.md`, `Scripts/UI/Inventory/CLAUDE.md`, `Scripts/UI/HUD/CLAUDE.md` -- record the new layout, row, dock

**Acceptance Criteria:**
- Given the game in play with items carried, when I press I, then the world stays visible right of the column behind a dark scrim and the screen matches the mockup's structure.
- Given a selected sword, when I double-click it, drag it to the Weapon slot, or drag a potion to a quick-bar slot, then each acts as before this change.
- Given a container, a shop, the give window or a cooking station, when opened, then nothing has changed.
- Given the EditMode suite, when run, then all tests pass and the console has no `error CS`.

## Spec Change Log

- 2026-12-11, review (3 reviewers, no high finding, no loopback). Patched: card laid out before it is placed (no
  one-frame jump); quick bar docked at a marker in the column, not a 1080p constant; unequip drop area = the list only;
  context-menu blocker back under the HUD branch; well sprite centre from `UiSlate.Well`, rewritten on each build;
  empty-slot and filter fallback labels fixed at 18 px; quest badge keeps its width; first-meal row never a key stat;
  list scroll reset on open; footer says "stacks"; slate builder also runs the paper-doll builder; tests tightened (15).
  Files touched beyond the task list: `ItemDetailPanelUI.cs`, `ItemStatRowUI.cs`, `ItemDetailFormatter.cs`,
  `UILayoutCapture.cs`, `EquipmentSlotUI.cs` / `InventoryFilterBarUI.cs` (comments), `ActionBar.prefab`,
  `Art/UI/Fonts/*`, `UI_SlateWell.png`, the `Art/UI`, `Prefabs/UI`, `Scripts/UI/Screens` notes.
- Open for Valentin (deviations from the frozen block): quick-bar stack counts are 12 px (changing them is a HUD
  change); empty-slot labels use the heading face. Accepted small offsets from the mockup: flat scrim, square tab ends.
- 2026-12-12, Valentin's verdict on the first build. Decided: quick-bar stack counts go to 18 px while the bar is
  docked (`ActionBarSlotUI.SetLargeStackCount`, 12 px in play); empty-slot labels keep the heading face; the **key stat
  column is removed** (`ItemRowRules.KeyStat` and its tests deleted; name 370, type at 450). The boxed tab strip, the
  lozenge filter rail and the centred title with its rule were judged too close to the Gothic Remake inventory and
  replaced after a comparison sheet (`.working/b-compare-3.html`): **11A** screen tabs as words on a hairline, **12C**
  the TYPE heading is the filter (menu with counts, cross to clear). This supersedes the frozen block's "filter rail of
  lozenges" and "sortable … key stat" wording. Extra files: `ActionBarSlotUI.cs`, `InventoryFilterBarUI.cs` /
  `InventoryFilterTabUI.cs` (rewritten), `ItemFilter.cs` (`HeaderText` replaces `TooltipText`), `ItemFilterRulesTests.cs`.
- 2026-12-12, second verdict: the look is accepted ("rest is good"). The "N of M stacks" footer is removed and the gold
  moves to its place under the list; the column header and list move up (header 122, list 154).

## Design Notes

The detail panel prefab is shared by four hosts and only its root may be overridden. The card look is therefore applied by `InventoryUI` at open (background, edge, text colours, heading font) through a small skin method on `ItemDetailPanelUI`, defaulting to today's look for the other hosts.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all pass; `read_console` shows no `error CS`
- `Game.Editor.UILayoutCapture.Capture("Inventory")` -- expected: preview matches the mockup's column, card, paper doll

**Manual checks (if no CLI):**
- Play mode: open the inventory with I; select, double-click, drag, right-click, filter, scroll; open a container and a shop to confirm they are unchanged.
