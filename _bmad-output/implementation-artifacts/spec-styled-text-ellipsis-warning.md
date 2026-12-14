---
title: 'No ellipsis on italic / bold Slate texts (TMP warning)'
type: 'bugfix'
created: '2026-12-14'
status: 'ready-for-dev'
context: ['{project-root}/Assets/_Game/Art/UI/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Opening the cooking and anvil screens logs `The character used for Ellipsis is not available in font
asset [SourceSans3-Regular SDF] … Switching Text Overflow mode to Truncate.` (playtest
`docs/Playtest/2026-12-14/012-sourcesans-missing-ellipsis-glyph.md`). The glyph **is** in the asset (U+2026, glyph
1391). TMP looks the ellipsis up with the text's style: for an italic or non-Regular weight text it only searches the
font weight table's alternative typeface, which is empty, and never the regular table, so every italic / bold text
with Overflow = Ellipsis warns and silently drops to Truncate. The warned texts are the italic placeholders
("Place ingredients", "I know no recipe for this anvil.", "I carry no materials.").

**Approach:** Slate texts that are italic or bold do not use Ellipsis: set them to Truncate (what they already end up
as at runtime), in the layout builders that create them and in the built prefabs / `UICanvas`, and record the rule.

## Boundaries & Constraints

**Always:** Fix at the source: the builder that creates a text (`Editor/UI/*LayoutBuilder*`) sets the overflow, so a
rebuild keeps it; then rerun / patch the built assets. Regular-style texts keep Ellipsis.

**Ask First:** Any text that is visibly cut today and would need a real "…" (report it rather than changing its
style).

**Never:** Filling `m_FontWeightTable` with the regular asset (italic would then render upright: TMP skips the
synthetic slant for an alternative typeface); changing the font atlases; `TMP_Settings.warningsDisabled`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Cooking open | italic "Place ingredients" | no warning, same look | N/A |
| Anvil open, empty | italic empty-list lines | no warning | N/A |
| Regular long label | e.g. item name cut | "…" still shown | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/UI/` -- Slate layout builders (`CookingSlateLayoutBuilder` or equivalent, shared helpers creating TMP texts)
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` + Slate prefabs -- built texts
- `Library/PackageCache/com.unity.ugui@*/Runtime/TMP/TMP_FontAssetUtilities.cs` -- `GetCharacterFromFontAsset_Internal`: styled lookup never reads the regular table (reference only)

## Tasks & Acceptance

**Execution:**
- [ ] Unity (MCP `execute_code`) -- list every `TMP_Text` under `UICanvas` and the Slate prefabs (`SlateFonts.ScopePrefabs`) with `overflowMode == Ellipsis` and `fontStyle` Italic / Bold -- the full set to fix
- [ ] `Assets/_Game/Editor/UI/` -- in the builder(s) or shared text helper that create those texts, use `TextOverflowModes.Truncate` when the style is italic / bold -- rebuilds keep the fix
- [ ] Built assets -- apply the same overflow to the listed texts (rerun the builder when idempotent, else set the field) -- current assets fixed
- [ ] `Assets/_Game/Art/UI/CLAUDE.md` -- Fonts section: one line on the rule and why

**Acceptance Criteria:**
- Given Play, when the cooking screen and the anvil screen are opened, then no Ellipsis warning is logged.
- Given the audit query rerun, when it lists italic / bold Ellipsis texts, then the list is empty.

## Verification

**Manual checks (if no CLI):**
- Play: open cooking fire and anvil, read the console (`read_console` warnings) -- no Ellipsis warning.
