---
title: 'Every menu tab hides the HUD and darkens the world like the Inventory'
type: 'feature'
created: '2026-12-14'
status: 'ready-for-dev'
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
- [ ] `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- `[SerializeField] HudVisibilityUI _hud` (warn when null); `AddHider(this)` when a tab opens from none, `RemoveHider(this)` in `CloseAll` and `OnDisable` -- one place for all tabs
- [ ] `Assets/_Game/Editor/UI/` -- a shared `EnsureTabScrim(RectTransform tabRoot)` (find-or-create `Scrim`, same look as the Inventory's, sibling 0); call it from the Journal, Glossary, Stats / Skills / Factions and Map builders; wire `UIScreenManager._hud` where the builder wires the manager
- [ ] `UICanvas.prefab` -- apply: rerun the affected builders (or call the helper on each root) and wire `_hud`
- [ ] `Assets/_Game/Scripts/UI/Screens/CLAUDE.md` -- note that `UIScreenManager` hides the HUD for every tab and each tab root has a `Scrim`

**Acceptance Criteria:**
- Given gameplay, when each tab is opened in turn, then no HUD element is visible and the world is darkened the same
  as behind the Inventory (layout previews / Play capture).
- Given a tab open, when it is closed, then the HUD is back.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- Play: open each tab, compare with the Inventory; close, HUD visible.
