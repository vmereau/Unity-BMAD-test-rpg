# CLAUDE.md — Assets/_Game/Scripts/UI/Glossary

> Loaded when Claude accesses files in this folder. The Glossary tab (G, `ScreenTab.Glossary` = 5;
> spec-glossary-tab, UX pick 16B): the people the hero has met and the places they have found, each with a note in
> the hero's voice. Hub rules (strip, `IScreenPanel`, `OpenJournal`): `Scripts/UI/Screens/CLAUDE.md`.

---

## Files

| File | Role |
|------|------|
| `GlossaryModel` | Pure rules (tested by `GlossaryModelTests`): `IsKnown`, `IsDead`, `Groups`, `RowWord`, `PageLine`, `NoteParagraphs`, `VisibleQuests`, `EmptyLine` |
| `GlossaryUI` | `IScreenPanel` on the tab root: People · Places words, heading + rows rebuilt on open and on `_onFactChanged` (coalesced in `LateUpdate`), one selection kept across refreshes (else the first row), "Appears in" click → `UIScreenManager.OpenJournal(quest)` |
| `GlossaryRowUI` / `GlossaryQuestLinkUI` | Row (name, right-hand word, hover / picked tint, `SelectedBar`) and page quest link (title, hover tint) |
| `GlossaryPageUI` | Name, "group · role" line, note paragraphs, APPEARS IN block (hidden when empty). The page **fits its content** (`FitHeight`: min 240, max 960, then the body scrolls) and fits again in `LateUpdate` when the content height changes (text size changed while open) |

Data: `ScriptableObjects/Glossary/GlossaryEntrySO` (`Game.Glossary`) + `GlossaryCatalogSO`; assets in `Data/Glossary/`
(`GlossaryCatalog.asset`, `People/Glossary_<NpcFolder>`, `Places/Glossary_<Place>`, `Facts/WorldFact_Found_*`).
Layout: `Editor/UI/GlossarySlateLayoutBuilder` (`Tools/UI/Build Slate Glossary`, idempotent) builds
`Prefabs/UI/Glossary/` (`GlossaryUI`, `GlossaryRow`, `GlossaryHeading`, `GlossaryQuestLink`), nests the tab under
`UICanvas/Menus`, fills slot 5 of `UIScreenManager`'s arrays and rebuilds the strip. Preview: `UILayoutCapture` `Glossary`.

---

## Who is listed

- **Person**: its `NPCEntity.MetFact` is true (set by `NPCPresence` when the NPC's dialogue really opens, i.e. the
  cursor unlocked) or any of its `_introducedBy` facts is true (only Brossard: `WorldFact_Arrival_Done`).
- **Place**: its `_foundFact` is true (`StartingTown` → `GlossaryPlaces/Found_<Place>`, a `WorldFactTrigger` box;
  `Scenes/STARTING_TOWN.md`).
- An entry with a `Problem()` (no name / group / NPC / known fact, later note without fact) is never listed; the tab
  warns once per entry on first open, `OnValidate` in the inspector.
- Headings come from the entries' `_group`, ordered by first appearance in the catalog list (known or not), so they
  never move. Groups are set by hand, not from the combat faction: The Company · Rocco's Crew · The camp (people),
  The camp · The valley (places). Excluded on purpose: the bandit and the nameless guards.
- Row word: DEAD (the NPC's `KilledFact`) wins over TRAINER / TRADER / TRAINER · TRADER (baked flags). A dead person's
  line ends in "· dead".

---

## Notes (writing rules)

First person, the hero's opinion, plain and short; not encyclopaedia text. The first note holds only what a newcomer
sees; secrets go in the later note, shown as a second paragraph once `_laterNoteFact` is true (the fact of the moment
the hero learns it in a quest). **Ask the user before writing anything about a character beyond their NPC data**, and
show a table (entry, note, later note, fact) before creating or changing entries.

---

## Baked data — `Tools/Glossary/Refresh Glossary`

`Editor/Glossary/GlossaryDataBuilder` (MCP: `return Game.Editor.Glossary.GlossaryDataBuilder.Refresh();`), idempotent
(a second run reports 0 changes):

- creates missing met facts (`WorldFact_Met_<Folder>` in `Data/NPCs/<Folder>/Facts/`) and wires `NPCEntity._metFact`;
  creates missing place found facts (`WorldFact_Found_<Place>` in `Data/Glossary/Facts/`);
- bakes `_appearsIn` in Journal order (`QuestLogUI.prefab` `_allQuests`): a quest whose **start / step / completed**
  part facts the NPC sets (a dialogue fact of its own, its met / killed fact, an `NpcLacksItemFact` on it) or whose
  part facts open one of its memories. Failure and note parts, computed quest facts and memories a fact only closes
  don't count (they named whoever could spoil a quest, and the "quest X completed" pointers put the Warden in every
  quest);
- bakes `_isTrainer` / `_isTrader` from the NPC owning a `TeachChoiceDialogueNode` / `ShopDialogueNode`.

Re-run it after adding an NPC, a quest, or a teach / shop topic (`/NPC:create`, `/quests:implement`,
`/NPC:teach-dialogue`, `/NPC:shop-dialogue` say so). The page shows only the baked quests the Journal lists now
(started, done or failed).

---

## Code Review Checklist — Glossary

| Severity | Pattern |
|----------|---------|
| MEDIUM | A person's known fact copied onto the entry instead of read from `NPCEntity.MetFact` — the fact `NPCPresence` sets and the one the tab reads must be one asset |
| MEDIUM | Quest / dialogue data changed without a Refresh Glossary run — stale "Appears in" or TRAINER / TRADER |
| LOW | Texts added under the tab after `OnEnable` without `UiTextScaleGroup.Refresh()` |
