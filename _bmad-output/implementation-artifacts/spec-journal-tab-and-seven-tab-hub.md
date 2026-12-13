---
title: 'Journal tab (diary page) and the seven-tab hub strip'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: 'ddf91eb534d4baef1b41db1bd98aada2d9b0b774'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The quest tab is still the pre-Slate quest log (Started / Completed / Failed tabs, collapsible steps with ticks), and the hub strip has five words. The UX spec (picks 14A, 15A, 17C; entries 16, 22, 30) makes it the Journal, a diary written by the hero, in a strip of seven words.

**Approach:** Restyle the tab in Slate & Bone with a new idempotent builder: a column holding In progress (n) · Done (n) · Failed (n) and quest rows (NEW ENTRY in torch), and a 14A page on the right. Add a `giver` field to `QuestSO`, persist the per-quest seen-entry counts in the save, add G and M actions, and give the strip seven words (GLOSSARY and MAP greyed).

## Boundaries & Constraints

**Always:** Strip INVENTORY · JOURNAL · GLOSSARY · STATS · SKILLS · FACTIONS · MAP, heading 24 px, gap 26, on the hairline. GLOSSARY and MAP are plain `disabled`-colour words with no `Button` and no `ScreenTab`. J toggles the Journal. `GlossaryToggle` (G) and `MapToggle` (M) are added to the Player map in **both** `InputSystem_Actions` files, with nothing listening to them. Page = title (heading 40) · "giver · state" line (state words: in progress / done / failed; giver empty → state only) · paragraphs (prose 20, line height 1.5) · hairline · NEXT (torch heading 18) · the lead in italics. Paragraph order: the start entry, then the entries of active step parts (step order, part order), then the active notes (only while the quest is started), then the outcome entries (active completed parts; or active failed parts + `joinChainClosedEntry`). Empty entries are skipped. NEXT = `description` of the first step not completed, only while the quest is in progress; no steps or an empty description → no NEXT block. Colours from `UiSlate`, fonts from `SlateFonts`; new texts are under a `UiTextScaleGroup`. `GameLog` only.

**Ask First:** Changing any quest entry text. Adding `ScreenTab` values. Touching the unrelated dirty files (font assets, `PL_CaveofHiddenTombSettings.lighting`, the `UI_*_Preview.png` captures): they are left out of every commit.

**Never:** Glossary content or screen, Map screen, a toast or other behaviour on G / M, timestamps, a main / side flag, quest markers, step headings or ticks on the page, `generate_image` / OpenRouter, hand-edited prefab YAML, renaming `ScreenTab.QuestLog` / `QuestLogToggle`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Open quest | Counted Twice, steps 0–1 done, step 2 open with no active part | Start entry + 4 step paragraphs; NEXT "Whoever empties the barn… after midnight." | N/A |
| Done / failed | Quest completed or failed | Paragraphs end with the outcome entries; no hairline / NEXT | N/A |
| New entry | Seen count 2, quest now has 3 paragraphs | Row shows NEW ENTRY; closing the journal stores 3 → no mark next time | Empty `questId` → never marked, one warning |
| New quest | Started since the journal was last closed (seen 0) | NEW ENTRY on its row | N/A |
| Old save | `journalSeen` missing (null) | Next journal open stores the current counts first: no marks | N/A |
| New game / failed start-menu load | Seen state restored as an empty dictionary | Quests started later are marked | N/A |
| Empty tab | No quest in the picked word | Grey line "I have not written anything yet."; page hidden | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Quest/QuestSO.cs` -- quest data; gains `giver`
- `Assets/_Game/Scripts/UI/Quest/*` -- `QuestLogUI` (IScreenPanel, live refresh), `QuestListPanelUI` (word filter, counts, selection), `QuestButtonUI` (row), `QuestInfoPanelUI` (page), `QuestStepUI` / `QuestPartUI` (to delete)
- `Assets/_Game/Prefabs/UI/QuestLog/*.prefab` -- tab prefab, row, step / part prefabs
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- owns `TabBar.prefab` and the `UICanvas` tab widths (`TabFont` 26, `TabGap` 38 today)
- `Assets/_Game/Scripts/Core/State/WorldStateManager.cs`, `Scripts/Core/Save/SaveData.cs`, `SaveSystem.cs` -- `recipeCrafts` is the pattern for capture / restore
- `Assets/_Game/InputSystem_Actions.inputactions` + `.cs` -- dual-file actions
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- `QuestLog` screen definition (preview captures)
- `Assets/_Game/Editor/QuestExplorer/QuestValidator.cs` -- `SoleStartNpc` (who sets the start fact), used to fill `giver`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Quest/QuestSO.cs` -- add `public string giver` (display name, tooltip) -- the page line
- [x] `Data/Quests/*/Quest_*.asset` -- fill `giver` for all 17 quests from `SoleStartNpc` + the NPC's display name (editor script, not YAML); list them for the user -- data
- [x] `Scripts/UI/Quest/JournalPageModel.cs` (new, static) -- `Paragraphs(quest, list)`, `NextLead(quest)`, `StateLine(quest)`, `HasNewEntry(count, seen)` -- testable rules
- [x] `Scripts/Core/State/WorldStateManager.cs` -- `_journalSeen` (questId → count), `GetJournalSeen`, `MarkJournalSeen`, `JournalSeenUnknown`, `CaptureJournalSeen` / `RestoreJournalSeen` (null → unknown) -- persisted seen state
- [x] `Scripts/Core/Save/SaveData.cs`, `SaveSystem.cs` -- optional `journalSeen`; capture in `BuildSaveData`, restore in `BeginLoad`, empty dictionary in `FailLoad` -- save
- [x] `Scripts/UI/Quest/QuestLogUI.cs`, `QuestListPanelUI.cs`, `QuestButtonUI.cs`, `QuestInfoPanelUI.cs` -- word labels "In progress" / "Done" / "Failed" with counts (active bone + 3 px bar), Slate row with NEW ENTRY, empty line, page from `JournalPageModel`; baseline on open when unknown, mark all quests seen on close -- behaviour
- [x] `QuestStepUI.cs`, `QuestPartUI.cs`, `QuestStepPrefab`, `QuestPartPrefab` -- delete (asset + `.meta`) -- unused
- [x] `Editor/UI/JournalSlateLayoutBuilder.cs` (new, `Tools/UI/Build Slate Journal`) -- column (x 70, 850, slate 92 %, bone edges), words at y 122, rows 46 px, page (968, 60, 880 × 960, slate 95 %, edge + hairline, padding 44, scrolling body); rewire refs; runs the strip build -- layout
- [x] `Editor/UI/InventorySlateLayoutBuilder.cs` -- strip 24 / 26, "Journal" label, `TabWord_Glossary` after Journal and `TabWord_Map` last (greyed labels, sized to their word, also in the `UICanvas` width pass); expose the strip build for the journal builder -- seven words
- [x] `InputSystem_Actions.inputactions` + `.cs` -- `GlossaryToggle` <Keyboard>/g, `MapToggle` <Keyboard>/m (field, `FindAction`, property) -- keys
- [x] `Editor/UI/UILayoutCapture.cs` -- update the QuestLog definition's paths; capture `UI_Journal_Preview.png` -- review image
- [x] `Assets/Tests/EditMode/JournalPageModelTests.cs` -- matrix rows, null vs empty restore (the seen-count tests live in the same file) -- tests
- [x] `Scripts/UI/Quest/CLAUDE.md`, `Scripts/UI/Screens/CLAUDE.md`, `Assets/_Game/CLAUDE.md`, `Scripts/Core/Save/CLAUDE.md`, `Data/Quests/CLAUDE.md`, `Scripts/UI/CLAUDE.md`, `Art/UI/CLAUDE.md` + `UI_METRICS.md`, `.claude/commands/quests/implement.md` -- record the journal, the seven-word strip, the actions, `journalSeen`, `giver` -- docs

**Acceptance Criteria:**
- Given play with no tab open, when J is pressed, then the Journal opens with JOURNAL bone over its bar and seven words in the strip, GLOSSARY and MAP greyed; pressing J again closes it.
- Given the Journal is open, when GLOSSARY or MAP is clicked or G / M is pressed, then nothing happens.
- Given a quest gained an entry and the game was saved and loaded before the journal was opened, when J is pressed, then its row shows NEW ENTRY.
- Given the tab built by `Tools/UI/Build Slate Journal`, when it is run twice, then the second run changes nothing, and the preview matches 14A / 15A.

## Design Notes

The seen count is "how many paragraphs the player has seen". The model is the only thing that counts paragraphs, so the row mark and the page can never disagree. Keyed by `questId`, like quest facts. `null` from an old save and `{}` from a new game must stay different: the first means "unknown, take a baseline", the second means "nothing seen yet".

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass; console has no `error CS`

**Manual checks (if no CLI):**
- `UI_Journal_Preview.png` at 100 % and 200 % text: no overlap, the strip fits the column, NEXT in torch.

## Suggested Review Order

**Page rules (the one source of paragraphs)**

- Entry point: paragraph order, start / steps / notes / outcome, never-started-but-completed case.
  [`JournalPageModel.cs:25`](../../Assets/_Game/Scripts/UI/Quest/JournalPageModel.cs#L25)

- NEXT = first open step with parts; null once done / failed.
  [`JournalPageModel.cs:64`](../../Assets/_Game/Scripts/UI/Quest/JournalPageModel.cs#L64)

- NEW ENTRY is count > seen, so the row and the page cannot disagree.
  [`JournalPageModel.cs:88`](../../Assets/_Game/Scripts/UI/Quest/JournalPageModel.cs#L88)

**Seen counts and save (null ≠ empty)**

- Baseline on open when unknown; everything marked seen on close.
  [`QuestLogUI.cs:49`](../../Assets/_Game/Scripts/UI/Quest/QuestLogUI.cs#L49)

- Capture returns null while unknown, so re-saving an old save keeps it unknown.
  [`WorldStateManager.cs:480`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L480)

- Restore: null → unknown, dictionary → known.
  [`WorldStateManager.cs:487`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L487)

- Captured in BuildSaveData, restored in BeginLoad, empty on FailLoad (new game).
  [`SaveSystem.cs:253`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L253)

- Optional field; absent in older saves.
  [`SaveData.cs:153`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L153)

**Journal UI behaviour**

- Row mark from the model; empty questId never marked.
  [`QuestListPanelUI.cs:146`](../../Assets/_Game/Scripts/UI/Quest/QuestListPanelUI.cs#L146)

- Open word: non-interactable (bone via disabled tint) over its bar.
  [`QuestListPanelUI.cs:189`](../../Assets/_Game/Scripts/UI/Quest/QuestListPanelUI.cs#L189)

- Page: title, giver · state, joined paragraphs, NEXT block.
  [`QuestInfoPanelUI.cs:33`](../../Assets/_Game/Scripts/UI/Quest/QuestInfoPanelUI.cs#L33)

- Row bind with NEW ENTRY and selection bar.
  [`QuestButtonUI.cs:46`](../../Assets/_Game/Scripts/UI/Quest/QuestButtonUI.cs#L46)

- New authored field shown on the state line.
  [`QuestSO.cs:57`](../../Assets/_Game/ScriptableObjects/Quest/QuestSO.cs#L57)

**Layout builders**

- Builds row, column + page, then the strip; errors stop before saving.
  [`JournalSlateLayoutBuilder.cs:34`](../../Assets/_Game/Editor/UI/JournalSlateLayoutBuilder.cs#L34)

- Row title moved into TitleCell so text scaling cuts it, not shrinks it.
  [`JournalSlateLayoutBuilder.cs:53`](../../Assets/_Game/Editor/UI/JournalSlateLayoutBuilder.cs#L53)

- Column words at y 122, rows from 160; page 968, 60, 880 × 960.
  [`JournalSlateLayoutBuilder.cs:122`](../../Assets/_Game/Editor/UI/JournalSlateLayoutBuilder.cs#L122)

- Strip 24 / 26 and the two greyed words (no Button, no ScreenTab).
  [`InventorySlateLayoutBuilder.cs:45`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L45)

- Strip build exposed for the journal builder.
  [`InventorySlateLayoutBuilder.cs:59`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L59)

**Peripherals**

- G / M actions, in the .inputactions and the embedded JSON.
  [`InputSystem_Actions.inputactions:225`](../../Assets/_Game/InputSystem_Actions.inputactions#L225)
  [`InputSystem_Actions.cs:1873`](../../Assets/_Game/InputSystem_Actions.cs#L1873)

- Greyed-word token.
  [`UiSlate.cs:23`](../../Assets/_Game/Scripts/UI/UiSlate.cs#L23)

- Preview fill (Counted Twice two steps in).
  [`UILayoutCapture.cs:581`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L581)

- Tests: page rules, seen counts, re-save of an old save.
  [`JournalPageModelTests.cs:231`](../../Assets/Tests/EditMode/JournalPageModelTests.cs#L231)
