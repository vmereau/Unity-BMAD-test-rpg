---
title: 'Slate & Bone final colours and body font'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: '7d8932a334f7d5a69f9107c64dc929f225e42144'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/Assets/_Game/Art/UI/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The final UX (DESIGN.md Colors / Typography, decision-log entries 28 and 30) lightened `danger` and `moss` to pass 4.5:1 and picked Source Sans 3 as the body face, but the code still uses `#C96A5E` / `#8FA06A` and the Liberation Sans placeholder.

**Approach:** Update the two `UiSlate` tokens; add Source Sans 3 Regular (and IM Fell English Italic for the later map) as OFL TTFs with TMP font assets; swap Liberation Sans for Source Sans 3 on every Slate & Bone screen and the HUD with a re-runnable editor tool; re-capture every preview and fix any overflow.

## Boundaries & Constraints

**Always:**
- `UiSlate.Danger` = `#D4887E`, `UiSlate.Moss` = `#91A26D`; no other code copy of either hex (tests included).
- TTFs + OFL licence texts in `Assets/_Game/Art/UI/Fonts/`, downloaded from the official sources (Adobe `source-sans` release, Google Fonts `imfellenglish`).
- Source Sans 3 SDF is a **static** atlas (no git churn) holding ASCII, Latin-1 Supplement, Latin Extended-A and `– — ‘ ’ “ ” • … − × ± ≈ ≤ ≥ ° → ← ↑ ↓ ↔`; its fallback is `LiberationSans SDF`. The tool logs every listed character the TTF lacks.
- IM Fell English Italic SDF: static, ASCII + Latin-1 + `’ —`; created only, used by nothing yet.
- Body swap scope = the Slate & Bone set: HUD (`UICanvas/Game` subtree, `InteractionPrompt`, `QuestProgressToast`, `ActionBarSlot`, `StatusEffectIcon`), Inventory (`InventoryUI`, `InventoryRow`, `InventoryFilterTab`, `InventoryContextMenu`, `ItemDetailPanel`, `ItemStatRow`, `EquipmentSlot`, `ActionButton`, `UICanvas/Menus/TabBar` + `Menus/InventoryUI`), Container / Trade / Give (`ContainerUI`, `ContainerContextMenu`, `NPCTradeUI`, `TradeContextMenu`, `GiveItemUI`), Dialogue (`DialoguePanel`, `TopicButtonPrefab`). Only texts whose font is Liberation Sans change (font + its default material); Barlow texts stay.
- The builders' body-font constants point to the new asset, so every rebuild keeps it.
- Overflow fixes are size / wrap / overflow-mode tweaks inside the owning builder, never moved panels.

**Ask First:** A text that only fits by changing a layout rect (panel size, row height, position). Swapping a non-Slate screen.

**Never:** `generate_image` / OpenRouter; changing TMP Settings' default font; layout changes or new screens; `CanvasScaler`; hand-editing prefab YAML.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Swap run | Slate prefab text on Liberation | Font + material = Source Sans 3 SDF | N/A |
| Heading text | Barlow text in the same prefab | Unchanged | N/A |
| Non-Slate screen | Quest log / stats / crafting text | Unchanged (Liberation) | N/A |
| Second run | Everything already swapped | 0 texts changed, no asset dirtied | N/A |
| Missing glyph | Character not in Source Sans 3 | Drawn from the Liberation fallback | Listed in the tool log |
| TTF absent | Font file missing | Nothing swapped | Error log + "ERROR:" result |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/UiSlate.cs` -- colour tokens
- `Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs` -- `ShortfallHex` from `UiSlate.Danger`
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- `BodyFont` constant (used by HUD / Dialogue / TwoList builders), `EnsureHeadingFont` pattern
- `Assets/_Game/Editor/UI/InventoryEquipmentLayoutBuilder.cs` -- own `FontAsset` Liberation constant
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- previews (`Capture All`)
- `Assets/Tests/EditMode/DialogueOptionFormatTests.cs`, `GiveItemRulesTests.cs`, `QuestItemTests.cs` -- assert `#C96A5E`
- `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset` -- guid `8f586378…`, fallback target

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/UiSlate.cs` -- new Danger / Moss values -- 36A contrast
- [x] `Assets/Tests/EditMode/*` -- old hex → `D4887E`; add `UiSlateTests` pinning Danger / Moss hex -- guard the tokens
- [x] `Assets/_Game/Art/UI/Fonts/` -- `SourceSans3-Regular.ttf`, `SourceSans3-OFL.txt`, `IMFellEnglish-Italic.ttf`, `IMFellEnglish-OFL.txt` (+ metas) -- the faces
- [x] `Assets/_Game/Editor/UI/SlateFonts.cs` (new) -- `EnsureBodyFont`, `EnsureMapFont` (static atlases, fallback), `ApplyBodyFont()` + menu `Tools/UI/Apply Slate Body Font` over the scope list (source prefabs first, then `UICanvas` slate subtrees), returns a report -- idempotent swap
- [x] `InventorySlateLayoutBuilder.cs`, `InventoryEquipmentLayoutBuilder.cs` -- body constants → `SlateFonts.BodyFont` -- rebuilds keep the face
- [x] Previews -- capture all screens before (scratchpad) and after; fix overflow in the owning builder -- visual check
- [x] Docs -- `Art/UI/CLAUDE.md` fonts paragraph, `Scripts/UI/HUD/CLAUDE.md` ellipsis note, DESIGN.md "still hold the old values" line -- keep docs true

**Acceptance Criteria:**
- Given the swap has run, when the Slate prefabs and `UICanvas` slate subtrees are scanned, then no TMP text uses Liberation Sans, and the non-Slate prefabs are unchanged.
- Given every screen re-captured, when compared with the before captures, then no Slate screen text overflows or clips and non-Slate screens are unchanged.
- Given the EditMode suite, when run, then all pass and the console has no `error CS`.

## Spec Change Log

- **Implementation deviations (no loopback):** the scope list changed in three places. `Common/ActionButton` left it:
  the Esc menu, confirm dialog, death screen, save slots, main menu and crafting share it, so swapping it changed
  non-Slate screens. It stays on Liberation, and the Slate prefabs that hold it (`InventoryDetailActions`,
  `TradeDetailActions`) joined the list, so their instances carry the body font as an override. `SpeechBubble` (the HUD
  subtitle line, used only by `UICanvas`) joined the HUD set. The map atlas is 1024² at sampling 64 (190 glyphs; the
  2048² first build was 8.5 MB of YAML); the body atlas stays 2048² at 90.
- **Serialized colour copies:** the builders bake `UiSlate` colours into prefab fields (`EquipmentSlot` valid colours,
  `InteractionPrompt._illegalColor`, `QuestBanner._failedColor`, the pickpocket `_twitchColor`). Re-running the five
  builders refreshed them; no old danger or moss float is left in any prefab, scene or asset. The same rebuild narrowed
  three `TabBar` widths in `UICanvas` (stale measurements, Barlow tabs, not this change). They were set back to keep
  the layout (deferred).
- **Overflow:** none. Source Sans 3 is narrower than Liberation; its taller line height makes content-sized cards and
  toasts grow by a few pixels (item card prose +17 px). Two non-Slate screens change through shared Slate prefabs:
  crafting's recipe card (nested `ItemDetailPanel`; the only non-Slate preview that differs) and the Skills tab's stat rows
  (`SkillsUI._rowPrefab` = `ItemStatRow`, spawned at runtime, so the preview doesn't show it). The other non-Slate
  previews are byte-identical before and after. `TabBar` widths were set back through `PrefabUtility`, not YAML.
- **EditMode:** 3163 / 3166 pass. The three failures (`GoldLootTests.SuccessfulContainerTake…`, `LakeShoreTests` ×2)
  are already logged as pre-existing in `deferred-work.md`.
- **Review (iteration 1), patches only:** a font asset that lacks characters is now completed in place (Dynamic, add,
  Static) instead of rebuilt, so its GUID and material fileID survive (deleting it would have orphaned ~150 references;
  doc now says never delete it); a text with no font counts as Liberation; atlas texture and material are marked dirty
  before saving; the TTF is checked first (I/O row "TTF absent"); a missing map font or `UICanvas` root is a WARNING in
  the report and no longer blocks the body swap; the ranges use `\u` escapes instead of invisible literals; the map font
  gains `‘ ’ “ ” … – —` (198 glyphs, GUID kept — the in-place path, proved) and the Liberation fallback; doc lists the
  factions tab and sleep screen as still on Liberation. Deferred: the static atlases stay CPU-readable (4 MB + 1 MB).
  Rejected: the new `.cs.meta` files are minimal, as Unity 6.6 writes every script meta in this repo.
- **Skills rows (Valentin, 2026-12-13):** the Skills tab's stat rows keep Source Sans 3 through the shared `ItemStatRow`.

## Design Notes

Static atlas: build dynamic, add the characters, switch `atlasPopulationMode` to Static — glyphs stay and play never writes the asset (why the dynamic Barlow atlas is dirty in git today). Other characters go through the Liberation fallback.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- all pass; no `error CS` in the console
- `return Game.Editor.SlateFonts.ApplyBodyFont();` twice -- second report: 0 changed
- `Game.Editor.UILayoutCapture.Capture(<each screen>)` -- compared with the before set

**Manual checks:**
- Valentin judges the Slate screens in game (HUD, inventory, container, trade, dialogue) before `done`.

## Suggested Review Order

**Font swap tool**

- Entry: build or complete both faces, then swap scope prefabs nested-first, then UICanvas roots.
  [`SlateFonts.cs:96`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L96)

- Scope list: shared `ActionButton` excluded, its holders included; `SpeechBubble` is the HUD subtitle.
  [`SlateFonts.cs:35`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L35)

- Only Liberation (or font-less) texts move; Barlow headings untouched.
  [`SlateFonts.cs:138`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L138)

- Nested text whose source already has the body font: drop the override instead of writing one.
  [`SlateFonts.cs:162`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L162)

- Prefabs ordered after the scope prefabs they nest, so outer prefabs inherit.
  [`SlateFonts.cs:178`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L178)

**Static font assets**

- Built once, then completed in place so the GUID every prefab points at never changes.
  [`SlateFonts.cs:207`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L207)

- Glyph set: ASCII, Latin-1, Latin Extended-A plus the marks UI strings use.
  [`SlateFonts.cs:65`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L65)

**Colour tokens**

- Danger / moss lightened to pass 4.5:1 (36A); builders re-baked the prefab copies.
  [`UiSlate.cs:18`](../../Assets/_Game/Scripts/UI/UiSlate.cs#L18)

**Builders**

- Body constant now points at the Source Sans 3 asset, so rebuilds keep it.
  [`InventorySlateLayoutBuilder.cs:29`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L29)

- Paper doll builder had its own Liberation constant.
  [`InventoryEquipmentLayoutBuilder.cs:27`](../../Assets/_Game/Editor/UI/InventoryEquipmentLayoutBuilder.cs#L27)

**Peripherals**

- Token tests and the shortfall-hex asserts.
  [`UiSlateTests.cs:1`](../../Assets/Tests/EditMode/UiSlateTests.cs#L1)
  [`DialogueOptionFormatTests.cs:89`](../../Assets/Tests/EditMode/DialogueOptionFormatTests.cs#L89)

- Fonts doc (static atlas, never delete it, what stays on Liberation) and the baked-colour rule.
  [`Art/UI/CLAUDE.md:95`](../../Assets/_Game/Art/UI/CLAUDE.md#L95)
  [`Scripts/UI/CLAUDE.md:76`](../../Assets/_Game/Scripts/UI/CLAUDE.md#L76)
