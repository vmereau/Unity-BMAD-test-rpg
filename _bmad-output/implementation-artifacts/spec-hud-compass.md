---
title: "A compass on the HUD"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# A compass on the HUD

## Intent

**Problem:** Characters give directions by compass points and the player had no way to tell them (playtest note 2026-12-27 / 14).

**Approach:** A small rose left of the clock. The letters go round with the view under a fixed pointer. It scales with the HUD and has its own switch in Options → Interface.

## Suggested Review Order

- The maths
  [`HudCompassMath.cs:12`](../../Assets/_Game/Scripts/UI/HUD/HudCompassMath.cs#L12)

- The element
  [`HudCompassUI.cs:9`](../../Assets/_Game/Scripts/UI/HUD/HudCompassUI.cs#L9)

- The layout
  [`HudSlateLayoutBuilder.cs:866`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L866)

- The switch
  [`HudElementSettings.cs:17`](../../Assets/_Game/Scripts/UI/HudElementSettings.cs#L17)

- Tests
  [`HudCompassMathTests.cs:8`](../../Assets/Tests/EditMode/HudCompassMathTests.cs#L8)

## Checked

`HudCompassMathTests`, `OptionsSettingsTests`. In Play, facing east, E is under the pointer. Captures at HUD scale 100 % and 150 %.
