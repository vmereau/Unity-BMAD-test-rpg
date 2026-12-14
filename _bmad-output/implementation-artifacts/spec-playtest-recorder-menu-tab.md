---
title: 'Playtest recorder: report the open menu tab'
type: 'bugfix'
created: '2026-12-14'
status: 'done'
baseline_commit: '56eb83da33d7345b0321f99885f6cd2aa14f78f1'
context: ['{project-root}/Assets/_Game/Scripts/Debug/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The F8 recorder writes `"menuOpen": false` while the Inventory or Map tab is open (playtest
`docs/Playtest/2026-12-14/011-recorder-menuopen-false-with-tab-open.md`). It reads `GameMenuUI.IsOpen`, which is the
Esc pause menu only; the tabs (Inventory, Journal, Glossary, Stats, Skills, Factions, Map) belong to
`UIScreenManager`.

**Approach:** `UIScreenManager` exposes its open tab. The recorder sets `menuOpen` when the Esc menu **or** a tab is
open, and writes the new `menuTab` field: the open tab's name (`Inventory`, `QuestLog`, …, `"GameMenu"` for the Esc
menu, `""` for none).

## Boundaries & Constraints

**Always:** Lookup failures still go through the recorder's `Try` (field left empty, name added to `contextErrors`).
`menuOpen` keeps its name and meaning widened to "any game menu screen", so old session JSON stays readable.

**Ask First:** Reporting crafting / container / trade screens too.

**Never:** Changing how tabs open or close.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Inventory tab | tab open | `menuOpen: true`, `menuTab: "Inventory"` | N/A |
| Esc menu | pause menu open | `menuOpen: true`, `menuTab: "GameMenu"` | N/A |
| Nothing open | gameplay | `menuOpen: false`, `menuTab: ""` | N/A |
| No UIScreenManager | menu-less scene | Esc-menu check alone | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- private `ScreenTab? _activeTab`, `ScreenTab` enum (L11), `IsGameMenuOpen`
- `Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs` -- context capture, `Try(c, "menu", …)` (~L320) reads `GameMenuUI`
- `Assets/_Game/Scripts/Debug/PlaytestNoteContext.cs` -- serialized fields (`menuOpen` L30)
- `.claude/commands/perso/playtest-triage.md` -- documents the JSON fields

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- add `public ScreenTab? ActiveTab => _activeTab;` -- read-only access for the recorder
- [x] `Assets/_Game/Scripts/Debug/PlaytestNoteContext.cs` -- add `public string menuTab;` after `menuOpen`, and a pure `public static string MenuTabName(bool gameMenuOpen, ScreenTab? tab)` ("GameMenu" wins, else the tab name, else "")
- [x] `Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs` -- in the "menu" lookup also find `UIScreenManager`; `menuTab = MenuTabName(...)`, `menuOpen = menuTab != ""`
- [x] `Assets/Tests/EditMode/` -- tests for `MenuTabName` (the matrix rows)
- [x] `.claude/commands/perso/playtest-triage.md` + `Assets/_Game/Scripts/Debug/CLAUDE.md` -- list `menuTab`

**Acceptance Criteria:**
- Given the Inventory tab open, when F8 is pressed, then `note-NNN.json` has `menuOpen: true` and `menuTab: "Inventory"`.
- Given the project compiles, when EditMode tests run, then all pass.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS`

## Suggested Review Order

**Menu lookup in the recorder**

- Entry point: the "menu" lookup now reads both the Esc menu and the open tab.
  [`PlaytestNoteRecorder.cs:320`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L320)

- Pure rule: Esc menu wins, else the tab's enum name, else empty.
  [`PlaytestNoteContext.cs:46`](../../Assets/_Game/Scripts/Debug/PlaytestNoteContext.cs#L46)

- New JSON field next to `menuOpen`, whose meaning widens to any menu screen.
  [`PlaytestNoteContext.cs:31`](../../Assets/_Game/Scripts/Debug/PlaytestNoteContext.cs#L31)

- Read-only accessor; tab open / close flow untouched.
  [`UIScreenManager.cs:50`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L50)

**Peripherals**

- The I/O matrix rows as EditMode tests.
  [`PlaytestNoteContextTests.cs:7`](../../Assets/Tests/EditMode/PlaytestNoteContextTests.cs#L7)

- Triage command field list, with the caveat for older notes.
  [`playtest-triage.md:20`](../../.claude/commands/perso/playtest-triage.md#L20)

- Folder doc for the recorder.
  [`CLAUDE.md:36`](../../Assets/_Game/Scripts/Debug/CLAUDE.md#L36)
