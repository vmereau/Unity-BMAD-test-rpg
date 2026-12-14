---
title: 'Every menu tab hides the HUD and darkens the world like the Inventory'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '722b3ae5837f45b97aafd8f6c9d519ed1de7956f'
context: ['{project-root}/Assets/_Game/Scripts/UI/CLAUDE.md', '{project-root}/Assets/_Game/Scripts/UI/Screens/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Inventory tab hides the HUD and lays a dark bluish scrim over the world; Journal, Glossary, Stats,
Skills, Factions and Map do neither, so the clock, vitals and action bar sit on top of them (the Map footer is
overlapped) and the world behind looks brighter (playtest
`docs/Playtest/2026-12-14/002-menu-tabs-hide-hud-like-inventory.md`).

**Approach:** `UIScreenManager` hides the HUD (`HudVisibilityUI.AddHider(this)`) while any tab is open and releases
it on close. Every tab root gets the Inventory's `Scrim` (full-screen `UiSlate.Scrim` at 55 %, first child), added by
the tab's layout builder.

## Boundaries & Constraints

**Always:** The Inventory keeps its docking (vitals and quick bar docked into its screen); its own hider stays and
the shared one is harmless (hider set). The hider is removed on every close path (`CloseAll`, load / death /
knockout close, `OnDisable`). Toasts stay visible (unchanged `NotificationContainer` rule). Builders stay idempotent:
a rerun finds the existing `Scrim`.

**Ask First:** Docking vitals / quick bar into the other tabs.

**Never:** Writing the `Game` CanvasGroup alpha directly; one shared scrim outside the tab roots.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Open Map | M | HUD hidden, world darkened like Inventory | N/A |
| Switch tab | Journal → Stats | HUD stays hidden | N/A |
| Close | Esc / toggle key | HUD back | N/A |
| Death while open | tab open, player dies | tabs close, HUD hider released (death screen hides it itself) | N/A |
| No HUD wired | `_hud` null | warning once in Awake, tabs still work | warn |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- `OpenTab` (~L131), `CloseAll` (~L210), `OnDisable`
- `Assets/_Game/Scripts/UI/HUD/HudVisibilityUI.cs` -- `AddHider` / `RemoveHider` (set of hiders)
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- Inventory `Scrim` (~L372: `Child`, `Stretch`, `Flat(UiSlate.WithAlpha(UiSlate.Scrim, 0.55f))`, sibling 0); `BuildTabStrip`; wires `UIScreenManager`
- `Assets/_Game/Editor/UI/JournalSlateLayoutBuilder.cs`, `GlossarySlateLayoutBuilder.cs`, `HubTabsSlateLayoutBuilder.cs` (Stats / Skills / Factions), `MapSlateLayoutBuilder.cs` -- tab root builders
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` -- `Menus` tab roots, `Game` (`HudVisibilityUI`)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- `[SerializeField] HudVisibilityUI _hud` (warn when null); `AddHider(this)` when a tab opens from none, `RemoveHider(this)` in `CloseAll` and `OnDisable` -- one place for all tabs
- [x] `Assets/_Game/Editor/UI/` -- a shared `EnsureTabScrim(RectTransform tabRoot)` (find-or-create `Scrim`, same look as the Inventory's, sibling 0); call it from the Journal, Glossary, Stats / Skills / Factions and Map builders; wire `UIScreenManager._hud` where the builder wires the manager
- [x] `UICanvas.prefab` -- apply: rerun the affected builders (or call the helper on each root) and wire `_hud`
- [x] `Assets/_Game/Scripts/UI/Screens/CLAUDE.md` -- note that `UIScreenManager` hides the HUD for every tab and each tab root has a `Scrim`

**Acceptance Criteria:**
- Given gameplay, when each tab is opened in turn, then no HUD element is visible and the world is darkened the same
  as behind the Inventory (layout previews / Play capture).
- Given a tab open, when it is closed, then the HUD is back.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- Play: open each tab, compare with the Inventory; close, HUD visible.

## Suggested Review Order

**HUD hidden while a tab is open**

- One hider for every tab, added once a tab really opens (after the gate check).
  [`UIScreenManager.cs:167`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L167)

- Released in `CloseAll`, the path for Esc, toggles, load, death, knockout and the gate.
  [`UIScreenManager.cs:228`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L228)

- Released on disable, re-added on enable if a tab stayed open.
  [`UIScreenManager.cs:64`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L64)

- New serialized reference, warned when missing.
  [`UIScreenManager.cs:32`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L32)

**Scrim on every tab root**

- Shared find-or-create helper, same look as the Inventory's.
  [`InventorySlateLayoutBuilder.cs:824`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L824)

- Called after each builder's own sibling moves so the scrim stays first.
  [`JournalSlateLayoutBuilder.cs:140`](../../Assets/_Game/Editor/UI/JournalSlateLayoutBuilder.cs#L140)

- Stats, Skills and the inline Factions root.
  [`HubTabsSlateLayoutBuilder.cs:179`](../../Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs#L179)

- Glossary and Map.
  [`GlossarySlateLayoutBuilder.cs:215`](../../Assets/_Game/Editor/UI/GlossarySlateLayoutBuilder.cs#L215)
  [`MapSlateLayoutBuilder.cs:115`](../../Assets/_Game/Editor/UI/MapSlateLayoutBuilder.cs#L115)

**Wiring**

- `_hud` wired in the tab-strip pass every tab builder runs.
  [`InventorySlateLayoutBuilder.cs:780`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L780)
