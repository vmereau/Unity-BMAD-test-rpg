# CLAUDE.md — Assets/_Game/Scripts/UI/Quest

> The **Journal** tab (J; code names stay `QuestLog*`), opened via `UIScreenManager`. Implements `IScreenPanel`.
> Slate & Bone layout built by `Editor/UI/JournalSlateLayoutBuilder` (`Tools/UI/Build Slate Journal`,
> spec-journal-tab-and-seven-tab-hub; UX picks 14A diary page, 15A three words, 17C the name).

---

## Scripts

| Script | Purpose |
|--------|---------|
| `QuestLogUI` | Root panel. Holds the `_allQuests` list and owns `QuestListPanelUI` + `QuestInfoPanelUI`. `IScreenPanel`; on close it stores every quest's paragraph count as seen (NEW ENTRY, below). |
| `QuestListPanelUI` | The column: the words In progress (n) · Done (n) · Failed (n) (`QuestTab` filter, the open word non-interactable = bone through its disabled tint, over its `ActiveBar`), the quest rows, the grey `_emptyLine` ("I have not written anything yet.", outside the content: the list destroys every content child on refresh). **Owns the selection** (raises `SelectionChanged`). |
| `QuestButtonUI` | One row: title, `_newEntryMark` (NEW ENTRY, torch), `_selectedBar`; hover = raised, picked = row-selected. `Bind(quest, hasNewEntry)`. |
| `QuestInfoPanelUI` | The diary page: title, "giver · state" line, all paragraphs in one text (`\n`-joined, spacing from the text's paragraph spacing), `_nextBlock` (hairline + NEXT + the lead in italics). `_page` is the panel itself, hidden while nothing is picked. |
| `JournalPageModel` | Pure rules (tested by `JournalPageModelTests`): `Paragraphs`, `ParagraphCount`, `NextLead`, `StateWord` / `StateLine`, `HasNewEntry`. |
| `QuestTab` | Enum: `Started`, `Completed`, `Failed` (shown as In progress / Done / Failed). |

---

## The page (14A)

- Paragraph order: start entry → active parts of each step (step order, part order) → active `notes` (only while
  started) → outcome (active completed parts; or active failed parts + `joinChainClosedEntry` when the chain closed).
  Empty entries are skipped. A quest completed without its start fact (the Done word lists it) shows its step and
  outcome entries; one neither started nor completed shows nothing. `QuestSO.description` is **not** shown (authoring summary only); no step titles, no ticks.
- NEXT = `description` of the first open step **after the last completed one**, only while in progress: a step the player
  went past never holds the line. None after it → the closest open step before. Steps without parts are skipped (they
  never complete); no open step / blank → no NEXT block. So a quest needs a last "tell X" step, or NEXT goes empty
  before the hand-in, and an optional step must not sit between two required ones.
- State line: `QuestSO.giver` + " · " + in progress / done / failed (giver empty → the word alone).

## NEW ENTRY

- A row is marked when `JournalPageModel.ParagraphCount(quest)` > `WorldStateManager.GetJournalSeen(questId)`.
  Counted live on every refresh; seen counts change only when the journal **closes** (`MarkAllSeen` over `_allQuests`).
- Saved as `SaveData.journalSeen`. A save without it restores as `JournalSeenUnknown`: the next open first marks all
  as seen (an old save shows no marks); while unknown, `CaptureJournalSeen` returns null so a re-save stays unknown. A new game restores an empty dictionary (nothing seen). Empty `questId` →
  never marked, one warning.
- The page and the mark share `JournalPageModel.Paragraphs`: a change to what the page shows changes the count too
  (existing saves then show NEW ENTRY once on the affected quests).

---

## Data Flow

```
QuestLogUI
  ├── QuestListPanelUI  (filters _allQuests by QuestTab, spawns QuestButtonUI per quest)
  │     └── QuestButtonUI × N  (click → QuestLogUI.SelectQuest → QuestListPanelUI.Select)
  └── QuestInfoPanelUI  (Show(quest) / Hide(), driven by QuestListPanelUI.SelectionChanged)
```

- **Selection:** `QuestListPanelUI` keeps the selected quest across refreshes / word switches while it is visible,
  otherwise falls back to the first row (or none → page hidden), and raises `SelectionChanged` after **every** refresh —
  that is what rebuilds the page on live updates.
- `QuestLogUI._allQuests` is the master list, wired in the Inspector (ScriptableObjects).
- Live refresh: `QuestLogUI` subscribes to `GameEventSO_Quest` channels (`_onQuestStarted`, `_onQuestCompleted`, `_onQuestFailed`) and `_onFactChanged` (`GameEventSO_Fact`, raised by `WorldStateManager` on every fact write) and flags a refresh, run once in `LateUpdate` (coalesces event bursts) — the fact channel is what catches a single part becoming active, which raises no quest event. Subscriptions live in `OnEnable`, so they only run while the journal is open.

---

## Layout (builder constants, 1080p)

Column x 70, 850 wide, slate 92 %, bone edges (as the Inventory column, no scrim: the world stays clear); words at
y 122 (20 px heading capitals, gap 26, 3 px bar, 32 tall) on a hairline at y 154; rows 46 px from y 160 (the title sits
in a `TitleCell` so text scaling grows and cuts it like a list name, not as a button label). Page at (968, 60), 880 × 960,
slate 95 %, 2 px edge + hairline 6 px out, padding 44, the whole body scrolls. The prefab objects `QuestListPanel` /
`QuestInfoPanel` keep their components and become the column and the page. Preview:
`UILayoutCapture.Capture("Journal")` (sample Counted Twice content).

---

## Gotchas

- `QuestButtonUI` depends on finding `QuestLogUI` in a parent — the prefab **must** be instantiated inside the `QuestLogUI` hierarchy, never as a standalone GO.
- `QuestTab` is in `namespace Game.UI` — keep it there; do not move to `Game.Quest`.
- Never hand-edit the prefabs: change `JournalSlateLayoutBuilder` and run it (idempotent).
