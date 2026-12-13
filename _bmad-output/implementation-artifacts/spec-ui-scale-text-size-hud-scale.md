---
title: 'UI scale: CanvasScaler, text size 100–200 %, HUD scale 75–150 %'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: 'e2bb330aa4ab1263ada4f288af43ac970de38721'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The UI uses fixed pixels with no `CanvasScaler`: at 4K everything is a quarter of its 1080p size and there is no way to enlarge text, which breaks the accessibility floor (UX 35B, decision log 27–28).

**Approach:** Scale the UI from a 1920×1080 reference. Add two device settings, applied live: text size (only text grows, rows get taller, columns and cards widen up to a cap, panels stay where they are) and HUD scale (the four HUD corners). Both are set from editor dev menus until the Options screen spec adds rows for them.

## Boundaries & Constraints

**Always:** `UICanvas` and the `MainMenu.unity` canvas: Scale With Screen Size, 1920×1080, match mode Expand. Text size range 1.0–2.0 and HUD scale range 0.75–1.5, stored in PlayerPrefs (`settings.textScale`, `settings.hudScale`) and never in save files, with the same contract as `MusicVolumeSettings`. Text size changes TMP font sizes only. Icons, wells, frames and sprites keep their size. At 100 % the text keeps its authored size (no change at all). At any scale a text is never smaller than its 100 % size. Body text is ≥ 18 px at 100 % (the quick-bar key digits, 16, are the only exception). HUD scale applies to Vitals, ActionBar, Clock and NotificationContainer, scaled toward their own corner, and not while one of them is docked by the Inventory. Slate & Bone builders stay the owners of their prefabs: any layout change goes through the builder.

**Ask First:** A screen that can't fit at 200 % without changing its layout (a stacked layout, moving a panel, dropping content). Changing any 100 % size or position.

**Never:** Options screen rows, colours, fonts, subtitle size. Bark subtitles (`SpeechBubbleLayer`) don't follow text size: they get their own setting (37B). No runtime dev UI. No generate_image / OpenRouter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Live text change | Inventory open, text 1.0 → 2.0 | Fonts ×2, rows taller (fewer visible), type/value columns and card wider up to their caps; nothing overlaps | N/A |
| Fixed box | Legacy screen label in a fixed rect at 2.0 | Grows up to what its box holds (auto-size, min = 100 % size, max = ×2) | N/A |
| Row spawned later | List refreshed after the change | New rows come in at the current scale | N/A |
| Code sets a size | `ItemDetailPanelUI` skin sets the name to 28 | 28 becomes the base, shown at 28 × scale | N/A |
| Out of range | Set(5) / Set(NaN) on either setting | Clamped into range; NaN or infinity → default 1.0 | N/A |
| HUD docked | HUD 1.5, Inventory tab open | Docked Vitals / quick bar at 1.0; back at 1.5 when undocked | N/A |
| 4K | 3840×2160, 100 % | Same layout as 1080p, ×2 physical pixels | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Audio/MusicVolumeSettings.cs` -- pattern for the settings store (PlayerPrefs, `Changed`, static reset)
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` + `Scenes/MainMenu.unity` -- root canvases, no scaler today
- `Assets/_Game/Editor/UI/*SlateLayoutBuilder.cs` -- own the Slate prefabs: InventoryRow columns, card widths, HUD corner pivots, the Vitals dock point
- `Assets/_Game/Scripts/UI/HUD/HudDockUI.cs` -- dock / undock of Vitals and ActionBar
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs` -- runtime `fontSize` writes (name 28, the MIN_TEXT_SIZE clamp)
- `Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs` -- turns on auto-size at runtime
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- offscreen capture / measure of `UICanvas` screens
- ~40 prefabs under `Prefabs/UI/` with TMP text; 25 `Instantiate` sites in `Scripts/UI` (rows, cards, entries)

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/UI/UiScaleSettings.cs` -- static store: Get/Set/Save, Clamp, `TextScaleChanged` / `HudScaleChanged`, defaults 1.0 -- one owner, like the volume settings
- [x] `Scripts/UI/UiTextScaleGroup.cs` -- component: in Awake, records the base size of every TMP_Text it owns (skipping texts owned by a nested group and texts under a `UiTextScaleIgnore`); applies the scale in OnEnable and on change. Optional: grow the rect / LayoutElement height for the text growth; width ×scale up to a cap, around the pivot. Static `Apply(Transform, scale)` for the capture tool, and `SetBaseSize(text, size)`
- [x] `Scripts/UI/UiRowColumns.cs` -- InventoryRow and the column headers: type and value widths ×scale up to a cap, right-anchored; the name cell ends before the type cell
- [x] `Scripts/UI/HUD/HudScaleUI.cs` + `HudDockUI.cs` -- localScale = HUD scale, 1 while docked; dock / undock refresh it
- [x] `ItemDetailPanelUI.cs`, `OriginPickUI.cs` -- write sizes through `SetBaseSize`, keep auto-size consistent with the group
- [x] `Editor/UI/UiScaleSetup.cs` -- `Tools/UI/Apply UI Scale Setup` (idempotent): CanvasScaler on both canvases; a group on the root of every `Prefabs/UI` prefab with TMP text (row prefabs grow their height); ignore marker on SpeechBubbleLayer; raises any body text under 18. Dev menus `Tools/UI/Text Size/{100,120,140,170,200} %` and `Tools/UI/HUD Scale/{75,100,125,150} %`, with the current value ticked
- [x] Slate builders -- card width caps (two-list lane, Inventory gap to the doll), HUD corner pivots and the dock point, `UiRowColumns` on InventoryRow + headers; re-run them
- [x] `UILayoutCapture.cs` -- `Capture(screen, w, h, textScale, hudScale)` into a scratch folder; `Check(...)` lists overflowing texts and rects outside the canvas; `Tools/UI/Check UI Scale Matrix` runs every screen × {1.0, 1.4, 2.0} × {1280×720, 2560×1440, 3840×2160}
- [x] `Tests/EditMode/UiScaleTests.cs` -- settings clamp / NaN / defaults; group math (base kept, ×scale, min = base, width cap, nested skip); every `Prefabs/UI` TMP prefab has a group; body text ≥ 18
- [x] `Scripts/UI/CLAUDE.md`, `Prefabs/UI/CLAUDE.md`, `Art/UI/CLAUDE.md` + `UI_METRICS.md` -- replace the "no CanvasScaler" rule and the review-checklist line; document the group, the settings, the dev menus and the matrix check

**Acceptance Criteria:**
- Given any screen in `UILayoutCapture.Screens` at 100 / 140 / 200 % text and 1280×720 / 2560×1440 / 3840×2160, when `Check UI Scale Matrix` runs, then no text overflows its box and no rect leaves the screen, and the 200 % captures show no overlapping panels
- Given Play with the Inventory open, when the text size is changed from the dev menu, then the change shows at once and the value is still there after restarting Play
- Given HUD scale 150 % and text 200 %, when the HUD is visible, then the four corners stay on screen and don't overlap each other or the dialogue band
- Given text size 100 % and HUD 100 % at 1920×1080, when a screen is captured, then it is pixel-identical in layout to the capture before this spec

## Design Notes

TMP measures preferred size at `fontSizeMax` when auto-size is on. So setting `fontSize = base × s` and turning on auto-size `[base, base × s]` only when `s > 1` gives the two cases from one rule: in a fitter or layout that hugs its text, the text grows fully and its box follows; in a fixed box, it grows as far as the box allows. At `s == 1` the authored settings are put back exactly. Row height grows by `maxBaseFont × (s − 1) × 1.3`, which keeps the 46 px row at 46 at 100 %.

## Verification

**Commands:**
- Unity `run_tests` EditMode `UiScaleTests` + existing UI tests -- expected: pass, no `error CS` in the console
- `Tools/UI/Check UI Scale Matrix` -- expected: 0 issues

**Manual checks:**
- 200 % captures of Inventory, Container, Dialogue, HUD and GameMenu at 3840×2160, opened and looked at

## Spec Change Log

- **2026-12-13, review (acceptance audit):** three behaviours touch the "Ask First" boundary, **approved by the user on 2026-12-13**:
  (1) the inventory / two-list detail card steps its text size down (0.1 steps, never under 100 %) until it fits its
  fixed height (`FitTreeToHeight`); (2) the toast stack drops its oldest cards when it outgrows its area at a large
  text size / HUD scale (cards of the current frame kept); (3) `CharacterStatsUI/Panel_BG` becomes a clamped vertical
  scroll, and scroll viewports with a graphic-less `Mask` (quest log) get a `RectMask2D`. Also accepted: the
  narrower `TabBar` widths an inventory rebuild writes (deferred item from the colours spec). KEEP: the identity rule
  (100 % touches nothing never scaled), the cut-text one-line cap, button labels always auto-sized.

## Suggested Review Order

**Text size: the one rule**

- Entry point: group collects owned texts, grows the row / card, then applies each text.
  [`UiTextScaleGroup.cs:70`](../../Assets/_Game/Scripts/UI/UiTextScaleGroup.cs#L70)

- Per-text rule: 100 % restores or skips, above it base × s with auto-size; cut texts capped.
  [`UiTextScaleGroup.cs:255`](../../Assets/_Game/Scripts/UI/UiTextScaleGroup.cs#L255)

- Runtime size writes go through the base so the next apply does not undo them.
  [`UiTextScaleGroup.cs:194`](../../Assets/_Game/Scripts/UI/UiTextScaleGroup.cs#L194)

- Fixed-height cards: step the scale down until the card fits (Ask First item 1).
  [`UiTextScaleGroup.cs:162`](../../Assets/_Game/Scripts/UI/UiTextScaleGroup.cs#L162)

- Settings store: clamp, NaN fallback, live events; same shape as the volume settings.
  [`UiScaleSettings.cs:51`](../../Assets/_Game/Scripts/UI/UiScaleSettings.cs#L51)

**Lists and cards widen**

- Value / type columns widen to a cap; 100 % restores the authored rects and anchors.
  [`UiRowColumns.cs:56`](../../Assets/_Game/Scripts/UI/UiRowColumns.cs#L56)

- Builders wire the columns and the card caps on rows and headers.
  [`InventorySlateLayoutBuilder.cs:214`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L214)

- Cards refit when the setting changes.
  [`InventoryUI.cs:162`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L162)

**HUD scale**

- Scale toward the group's corner; toast lane keeps its width; off while docked.
  [`HudScaleUI.cs:58`](../../Assets/_Game/Scripts/UI/HUD/HudScaleUI.cs#L58)

- Dock captures the home position first, refreshes after.
  [`HudDockUI.cs:26`](../../Assets/_Game/Scripts/UI/HUD/HudDockUI.cs#L26)

- Toast stack trims oldest cards on overflow and on a setting change (Ask First item 2).
  [`NotificationToastUI.cs:381`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L381)

- Builder places the four corner groups.
  [`HudSlateLayoutBuilder.cs:638`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L638)

**Setup and canvas**

- One idempotent setup: scaler, groups, 18 px floor, masks, overflow scroll, MainMenu.
  [`UiScaleSetup.cs:82`](../../Assets/_Game/Editor/UI/UiScaleSetup.cs#L82)

- CanvasScaler 1920×1080 Expand.
  [`UiScaleSetup.cs:195`](../../Assets/_Game/Editor/UI/UiScaleSetup.cs#L195)

- Character panel scroll and scroll-view masks (Ask First item 3).
  [`UiScaleSetup.cs:42`](../../Assets/_Game/Editor/UI/UiScaleSetup.cs#L42)

**Verification tooling**

- Matrix: every screen × 3 text sizes × 3 resolutions (+ HUD scales), 4K captures.
  [`UILayoutCapture.cs:309`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L309)

- Check: overflow, cut-away labels, off-screen graphics (masks counted).
  [`UILayoutCapture.cs:347`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L347)

- HUD overlaps: corner groups, subtitles, dialogue band.
  [`UILayoutCapture.cs:423`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L423)

**Peripherals**

- Call sites converted to base sizes.
  [`ItemDetailPanelUI.cs:79`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailPanelUI.cs#L79)

- Tests: settings, math, group, HUD corner, prefab setup.
  [`UiScaleTests.cs:1`](../../Assets/Tests/EditMode/UiScaleTests.cs#L1)

- Rules: canvas, UI scale settings, checklist.
  [`Scripts/UI/CLAUDE.md:26`](../../Assets/_Game/Scripts/UI/CLAUDE.md#L26)
