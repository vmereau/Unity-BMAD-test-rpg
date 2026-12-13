---
title: 'Esc menu, save / load and confirm card in Slate & Bone'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: '11a5df6ba79de3ca99b532595550fa53c5091845'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.working/build_menus_sheet.py'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Esc menu, the save / load list and the confirm dialog are grey buttons in a centred box; saves show the scene name ("StartingTown") and no picture. The UX picks 26A, 27C and the confirm card (decision log entry 24, mockup b-compare-9) ask for the Slate & Bone column.

**Approach:** Rebuild the three with an idempotent editor builder: slate column over the dimmed paused world, word rows, save rows with a capture of the moment of saving, a framed confirm card with key caps. New save data: a small camera capture and the region's display name.

## Boundaries & Constraints

**Always:**
- Esc menu (26A): scrim over the world; column x 70, 850 wide, slate 92 %, bone edges; title GAME MENU (heading 26 over a hairline); rows Resume · Save game · Load game · Options · Quit (heading 26, 56 tall; hover / keyboard focus = row-selected + 6 px bone bar); [ESC] key cap on Resume; Save greyed with its `CanSave` reason under it. PAUSED (heading 20, text-second) top right, shown while the menu or a sub-screen is open. Save / load and Options open in the same column (title SAVE GAME / LOAD GAME / OPTIONS, a Back row with [ESC]).
- Save / load (27C): Save · Load words at the top switch the mode (Save word hidden in the main menu). Rows 84 tall: 112 × 63 well with the capture, slot name (heading caps), "region · Level n · date · played h:mm"; empty slot "Empty" in grey italics. Picking a row shows its verbs on the row: Load (valid saves) or Save, plus Delete on existing slots; double-click runs Load / Save.
- Confirm in game: overwrite ("Overwrite Slot 1? The game saved there will be lost." / Overwrite), load ("Load Slot 1? Unsaved progress will be lost." / Load), delete (Delete), Quit ("Quit without saving?" / Quit). Main-menu Load loads without asking.
- Confirm card: framed card (2 px bone edge + hairline), message in the body face, verb buttons with [ENTER] / [ESC] caps. Enter confirms, Esc cancels — except Delete save and Quit without saving: no Enter cap and Enter does nothing.
- Region display name from a `RegionCatalogSO`: StartingTown → "Alderath Camp", Sandbox → "Sandbox", TestScene → "Test scene"; unlisted → "Unknown place". Never a scene name on screen.
- Every save (manual, F5, autosave) stores a capture of the main camera (no overlay UI), 224 × 126 JPEG; saves without one show an empty well. New fields are optional: no format version bump.
- Pause rule unchanged (Esc menu, its sub-screens, death). Colours `UiSlate`, fonts `SlateFonts`, texts under `UiTextScaleGroup`, `GameLog` only, prefab layout only from the builder (no hand-edited YAML).

**Ask First:** Any change to the main menu or death screen layout beyond the shared prefabs.

**Never:** Options content (own spec); `generate_image` / OpenRouter; pausing tabs; showing slot ids or scene names.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Old save | No `regionName`, no thumbnail | Region from the catalog by scene name; empty well | Unknown scene → "Unknown place" |
| Capture fails | No main camera / render error | Save still written, no thumbnail | One warning |
| Bad thumbnail | Base64 / JPEG invalid | Empty well | No exception |
| Delete confirm | Enter pressed | Nothing happens; Esc or Cancel closes | N/A |
| Overwrite confirm | Enter pressed | Saves over the slot | N/A |
| Save blocked | In combat / blocked owner | Save game row greyed, reason line; Save word in the list greyed too | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Screens/GameMenuUI.cs` -- Esc menu, pause, sub-panel routing, `HandleBack`
- `Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs`, `SaveSlotEntryUI.cs` -- slot list (shared with main menu), static formatters
- `Assets/_Game/Scripts/UI/Screens/ConfirmDialogUI.cs` -- shared modal
- `Assets/_Game/Scripts/UI/Screens/MainMenuUI.cs` -- Continue line (`FormatDetails`), main-menu load
- `Assets/_Game/Scripts/Core/Save/SaveData.cs`, `SaveSystem.cs` (`BuildSaveData`) -- `SaveMeta`
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs`, `TwoListSlateLayoutBuilder.cs`, `JournalSlateLayoutBuilder.cs` -- builder helpers (`EditPrefab`, `Child`, `Frame`, `Word`, `BuildButton`, `PrepareRoot` scrim)
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- preview screens
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` (GameMenu inline, OptionsUI), `SaveSlotList.prefab`, `SaveSlotEntry.prefab`, `ConfirmDialog.prefab`; `Scenes/MainMenu.unity` instances

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Core/RegionCatalogSO.cs` (new) + `Data/World/RegionCatalog.asset` -- scene → display name, `DisplayName(scene)` with "Unknown place" -- region names
- [x] `Scripts/Core/Save/SaveThumbnail.cs` (new, static) -- `Capture(Camera)` renders to a temp RT (UI layer culled) → base64 JPEG or null; `Decode(string)` → Texture2D or null -- picture
- [x] `SaveData.cs` + `SaveSystem.cs` -- `SaveMeta.regionName`, `SaveMeta.thumbnail`; filled in `BuildSaveData` (`_regionCatalog` serialized ref) -- new data
- [x] `ConfirmDialogUI.cs` -- `Show(message, verb, onYes, onNo = null, permanent = false)`; Enter via `UI.Submit` (own input, lifecycle guard), key caps, buttons with navigation None and nothing selected -- confirm rules
- [x] `SaveSlotListUI.cs`, `SaveSlotEntryUI.cs` -- mode words, picked row verbs, double-click, thumbnails (destroyed on refresh / hide), `FormatDetails(slot, catalog)` with " · " and region name, new confirm texts -- list
- [x] `GameMenuUI.cs`, `MainMenuUI.cs` -- titles per sub-screen, PAUSED word, Quit confirm as permanent; main menu passes its catalog / no-confirm load -- wiring
- [x] `Editor/UI/MenusSlateLayoutBuilder.cs` (new, `Tools/UI/Build Slate Menus`) -- rebuilds GameMenu (scrim, column, rows, PAUSED, Options placed in the column with slate slider colours), `SaveSlotList` / `SaveSlotEntry` / `ConfirmDialog` prefabs, catalog refs on `Core.unity` SaveSystem, and the `MainMenu.unity` list instance's rect -- layout
- [x] `UILayoutCapture.cs` -- `GameMenu`, `SaveLoad`, `Confirm` screens; previews at 100 % and 200 % -- review images
- [x] `Assets/Tests/EditMode/SaveSlotListFormatTests.cs`, `SaveDataSerializationTests.cs`, new `SaveThumbnailTests.cs` -- matrix rows (region fallback, old save, bad thumbnail, round trip) -- tests
- [x] `Scripts/Core/Save/CLAUDE.md`, `Scripts/UI/Screens/CLAUDE.md`, `Prefabs/UI/CLAUDE.md` -- docs

**Acceptance Criteria:**
- Given play, when Esc is pressed, then the world dims and stops, the column and PAUSED show; Esc again resumes and unpauses; tabs still never pause.
- Given Load game, when a row with a picture is picked and Load then Enter pressed, then that save loads.
- Given the builder run twice, then the second run changes nothing, and previews match 26A / 27C / the confirm card at 100 % and 200 % text with nothing overlapping.
- Given the main menu, when Load Game opens, then the slate list shows (no Save word) and a picked row loads at once.

## Design Notes

The capture renders the gameplay camera into its own RenderTexture rather than reading the screen, so the open Esc menu and the HUD never end up in the picture, and F5 / autosave work the same way. Base64 in `SaveMeta` keeps one atomic file per slot (~10 KB) and needs no separate delete. Enter is read by the card itself, not by uGUI Submit on a selected button, so a selected Cancel / Delete button can never be triggered by Enter.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass; console has no `error CS`

**Manual checks (if no CLI):**
- Previews `UI_GameMenu_Preview.png`, `UI_SaveLoad_Preview.png`, `UI_Confirm_Preview.png` against mockup 26A / 27C / confirm.
- Play: save to a slot, reopen Load → capture shows the world, "Alderath Camp · Level n · …"; delete → Enter ignored.

## Spec Change Log

- Implementation notes (not loopbacks): `RegionCatalogSO.cs` lives in `ScriptableObjects/World/` (SO folder convention) instead of `Scripts/Core/`. The confirm preview kept its existing screen key, `UI_ConfirmDialog_Preview.png`, and an `Options` preview was added. The Game Menu `Panel` hides the HUD (`HideHudWhileOpen`), because the play check showed the HUD clock over PAUSED.
- Review patches (iteration 1, no loopback):
  - A region missing from the catalog is stored as null, not "Unknown place", so a later catalog row still names it.
  - The capture also disables world-space canvases (entity labels are on the Default layer).
  - Thumbnails over 128 KB of base64, or larger than twice the save picture, are not decoded.
  - The capture camera is looked up again when it is disabled.
  - Menu rows read the current selection on enable.
  - Double-click means `clickCount == 2`.
  - The confirm card frames use `UI_OutlineFrame`, giving the 2 px edge and the 1 px hairline.
  - The Esc-menu prefabs and `GameMenu` are in `SlateFonts` scope.
  - The builder refuses to run in Play mode.
  - The Quit text matches the spec ("Quit without saving?").
  - A prefab-level test covers the Enter cap and Enter on permanent and non-permanent cards.
- Matrix row "Save blocked — In combat": `CanSave` has no combat reason (none existed before). The row covers every
  `CanSave` refusal (loading, dead, dialogue, looting, cooking, sleeping, `BlockSaving` owners). Adding a combat rule is
  a separate gameplay change.
- `SlateMenuRowUI` (new runtime component for the word rows) and the `SaveLoad` / `Options` previews were not in the
  Code Map.

## Suggested Review Order

**Confirm card: Enter never confirms a permanent loss**

- Entry point: verb, key caps and the permanent flag, selection cleared on open.
  [`ConfirmDialogUI.cs:69`](../../Assets/_Game/Scripts/UI/Screens/ConfirmDialogUI.cs#L69)

- The card reads Enter itself; a permanent card ignores it.
  [`ConfirmDialogUI.cs:99`](../../Assets/_Game/Scripts/UI/Screens/ConfirmDialogUI.cs#L99)

- Delete asks with `permanent: true`; overwrite / in-game load allow Enter.
  [`SaveSlotListUI.cs:171`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs#L171)

- Quit without saving is permanent.
  [`GameMenuUI.cs:178`](../../Assets/_Game/Scripts/UI/Screens/GameMenuUI.cs#L178)

**Save picture and region name (new save data)**

- Camera rendered into its own RT: no menus, HUD or world labels in the picture.
  [`SaveThumbnail.cs:25`](../../Assets/_Game/Scripts/Core/Save/SaveThumbnail.cs#L25)

- Decode guards: bad base64, oversize strings, images bigger than a save picture.
  [`SaveThumbnail.cs:96`](../../Assets/_Game/Scripts/Core/Save/SaveThumbnail.cs#L96)

- Filled in BuildSaveData; the new-game snapshot has no picture.
  [`SaveSystem.cs:245`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L245)

- A scene missing from the catalog is stored as null, so it stays fixable.
  [`SaveSystem.cs:283`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L283)

- Optional meta fields, null in older saves (no version bump).
  [`SaveData.cs:55`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L55)

- Scene → display name, "Unknown place" fallback.
  [`RegionCatalogSO.cs:41`](../../Assets/_Game/ScriptableObjects/World/RegionCatalogSO.cs#L41)

**Save / load list (27C)**

- Main menu forces Load only; Save word refused while CanSave is false.
  [`SaveSlotListUI.cs:57`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs#L57)

- Rows rebuilt per refresh; pictures decoded, tracked and destroyed.
  [`SaveSlotListUI.cs:83`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs#L83)

- Stored name, else the catalog, else Unknown place.
  [`SaveSlotListUI.cs:217`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs#L217)

- Picked row shows its verbs; a double-click runs the primary verb.
  [`SaveSlotEntryUI.cs:82`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotEntryUI.cs#L82)

**Esc menu column (26A)**

- Word row look: lit on hover / focus, greyed when blocked.
  [`SlateMenuRowUI.cs:57`](../../Assets/_Game/Scripts/UI/Screens/SlateMenuRowUI.cs#L57)

- Continue line uses the region name and " · ".
  [`MainMenuUI.cs:113`](../../Assets/_Game/Scripts/UI/Screens/MainMenuUI.cs#L113)

**Layout builder (prefabs and scenes)**

- Idempotent build; refuses Play mode; wires catalogs in Core and MainMenu.
  [`MenusSlateLayoutBuilder.cs:65`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L65)

- The region list the catalog is rewritten from.
  [`MenusSlateLayoutBuilder.cs:41`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L41)

- Menu Panel hides the HUD (clock covered PAUSED in play).
  [`MenusSlateLayoutBuilder.cs:414`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L414)

- Confirm card frames: 2 px edge and 1 px hairline.
  [`MenusSlateLayoutBuilder.cs:365`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L365)

**Peripherals**

- Preview sample data for GameMenu / SaveLoad / ConfirmDialog.
  [`UILayoutCapture.cs:186`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L186)

- New prefabs in body-font scope.
  [`SlateFonts.cs:57`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L57)

- Prefab-level Enter test, decode guards.
  [`SaveThumbnailTests.cs:75`](../../Assets/Tests/EditMode/SaveThumbnailTests.cs#L75)

- Region name storage and fallbacks.
  [`SaveSlotListFormatTests.cs:82`](../../Assets/Tests/EditMode/SaveSlotListFormatTests.cs#L82)

- Older saves load with null name / picture.
  [`SaveDataSerializationTests.cs:75`](../../Assets/Tests/EditMode/SaveDataSerializationTests.cs#L75)
