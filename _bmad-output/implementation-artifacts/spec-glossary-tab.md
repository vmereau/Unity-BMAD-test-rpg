---
title: 'Glossary tab (people and places in the hero''s voice)'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: 'e3e87797c8c86e97463c2ceb894ac9d1ea9f0bbb'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/Assets/_Game/Data/Facts/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** GLOSSARY is a greyed word in the hub strip and G does nothing. The UX spec (16B, mockup b-compare-5) asks for a tab listing the people the hero has met and the places found, each with a note in the hero's voice.

**Approach:** A new data asset per entry, a met fact per person (set when a conversation with them opens), a found fact per place (a `WorldFactTrigger` at the place), and a Slate & Bone tab built by an idempotent builder. Column: People · Places words, rows under group headings. Page: name, group / role line, note, "Appears in" quests that open the Journal on that quest.

## Boundaries & Constraints

**Always:** Strip order INVENTORY · JOURNAL · GLOSSARY · STATS · SKILLS · FACTIONS · MAP; GLOSSARY becomes a real tab (`ScreenTab.Glossary = 5`, appended so other values don't move), G toggles it, MAP stays greyed. Only entries whose known fact is true are listed (person: `NPCEntity` met fact or any `introducedBy` fact; place: found fact). People headings, in this order: The Company (Voss, Pell, Venn, Edwy, Garrick Dunn, Harl, Osgar, Dace, Corvin Ash, Edric, the Storekeeper) · Brann's Crew (Brann, Ketch) · The camp (Hobb, Tam, Aldric, Tob, Pim, Gerrit, Bren, Gorm Holl). Places headings: The camp (My hut, Camp square, Fight pit, Docks, Warehouse, Gang house, Tithe barn, Arrival gate, The fort, Wretches' perch) · The valley (Lake, Quarry, Wood camp, Hunting camp, West pass, Spider cave, Cave stream falls, The Tooth, Stele row, The ruins). Row word: DEAD when the NPC's `KilledFact` is set, else TRAINER / TRADER / "TRAINER · TRADER" from baked flags. Page line: person = "group · role" (+ " · dead"); place = its heading. Note = first note, plus the later note as a second paragraph once its fact is true. Notes are first person, the hero's opinion, plain; first notes hold only what a newcomer sees, secrets go in later notes. "Appears in" (people only): baked quests filtered to those the Journal lists; clicking one opens the Journal on that quest (switching its word). Hidden when empty. Met fact set by `NPCPresence` whenever its dialogue really opens (cursor unlocked). Introduced: only Voss, by `WorldFact_Arrival_Done`. Empty column: grey line "I know no one yet." / "I have found nothing yet."; page hidden. Colours `UiSlate`, fonts `SlateFonts`, texts under `UiTextScaleGroup`, `GameLog` only, fact names per `Data/Facts/CLAUDE.md`.

**Ask First:** Any note or role text before assets are written (show a table of every entry, note, later note and its unlocking fact). Adding a person, place or group beyond the lists above. Touching the unrelated dirty files (font assets, `PL_CaveofHiddenTombSettings.lighting`, `UI_*_Preview.png` captures): left out of every commit.

**Never:** Links inside journal text, a Map screen, new save data, places in "Appears in", the bandit or the nameless guards, `generate_image` / OpenRouter, hand-edited prefab YAML, timestamps or NEW marks on glossary rows.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First talk | Player talks to Pell for the first time | `WorldFact_Met_FarmReeve` set; Pell listed under The Company | Dialogue refused (cursor stays locked) → not set |
| Introduced | Arrival done, never spoke to Voss | Voss listed | N/A |
| Dead | Venn met, then killed | Row word DEAD, line "The Company · … · dead" | N/A |
| Later note | Pell's later-note fact true | Note shows both paragraphs | Later-note text without a fact → validator warning, never shown |
| Appears in | Pell in TitheBarnShortfall (started) and a quest not started | Only TitheBarnShortfall listed; click → Journal open on it, In progress word active | Quest removed from Journal list → not shown |
| Place found | Player enters the Tithe barn trigger | `WorldFact_Found_TitheBarn` set; listed under The camp | N/A |
| Nothing known | New game, Places word | Grey empty line, no page | N/A |
| Data error | Person entry without NPC / met fact | Entry never listed | One warning per entry on open |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs` -- gains `_metFact` (`WorldFact`), like `_killedFact`
- `Assets/_Game/Scripts/AI/NPC/NPCPresence.cs` -- `RaiseDialogueRequest`: single choke point for every opened dialogue; `CursorManager.IsLocked` check pattern from `TryPlayTalkOpener`
- `Assets/_Game/Scripts/World/WorldFactTrigger.cs` -- existing box trigger that sets a `WorldFact` (found facts)
- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- `ScreenTab`, arrays indexed by it, `OpenFactions` pattern for `OpenJournal(quest)`
- `Assets/_Game/Scripts/UI/Quest/QuestLogUI.cs`, `QuestListPanelUI.cs` -- `SelectQuest` ignores quests outside the open word; `IsInTab` decides the word
- `Assets/_Game/Editor/UI/JournalSlateLayoutBuilder.cs`, `InventorySlateLayoutBuilder.cs` -- builder pattern, `BuildTabStrip`, `GreyedTabWords`, `UICanvas` width pass
- `Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs` -- `GetSetters` (`FactLink.Npc`), `GetInvolvedMemories`, `GetDialogueOwner` → appears-in and trainer / trader baking
- `Assets/_Game/InputSystem_Actions.*` -- `GlossaryToggle` (G) already exists
- `docs/World/Areas/area-001/spatial.json` -- place positions (x / z)

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Glossary/GlossaryEntrySO.cs`, `GlossaryCatalogSO.cs` (new) -- entry: kind (Person / Place), display name, group, role, `npc`, `foundFact`, `introducedBy`, note, later note + fact, baked `appearsIn` / `isTrainer` / `isTrader`, `OnValidate` warnings; catalog: ordered people and places lists (order = heading and row order) -- data
- [x] `NPCEntity.cs` + `NPCPresence.cs` -- `_metFact` + `MetFact`; set it when the request opened (cursor unlocked); no fact → nothing -- met
- [x] `Scripts/UI/Glossary/GlossaryModel.cs` (new, static) -- `IsKnown`, `Groups(entries, getFact)`, `RowWord`, `PageLine`, `NoteParagraphs`, `VisibleQuests(entry, isInJournal)`, `EmptyLine(kind)` -- testable rules
- [x] `Scripts/UI/Glossary/GlossaryUI.cs`, `GlossaryRowUI.cs`, `GlossaryPageUI.cs` (new) -- `IScreenPanel`; words People · Places; heading + rows; one selection (kept across refresh, else first row); page with "Appears in" quest buttons → `UIScreenManager.OpenJournal`; refresh on open and on `_onFactChanged` (coalesced in `LateUpdate`) -- behaviour
- [x] `UIScreenManager.cs` -- `ScreenTab.Glossary = 5`, `GlossaryToggle` handler, `OpenJournal(QuestSO)`; `QuestLogUI.ShowQuest` + `QuestListPanelUI.Reveal` (switch to the quest's word, then select) -- navigation
- [x] `Editor/UI/GlossarySlateLayoutBuilder.cs` (new, `Tools/UI/Build Slate Glossary`) -- creates `Prefabs/UI/Glossary/GlossaryUI.prefab` + `GlossaryRow.prefab` (column, words, 52 px headings, 46 px rows, page 968 / 60 / 880 × 960), nests it under `UICanvas/Menus`, fills `_tabPanelRoots[5]` / `_tabButtons[5]`; `InventorySlateLayoutBuilder` -- `TabButton_Glossary` replaces `TabWord_Glossary`, out of `GreyedTabWords` -- layout
- [x] `Editor/Glossary/GlossaryDataBuilder.cs` (new, `Tools/Glossary/Refresh Glossary`) -- creates missing met / found facts (`WorldFact_Met_{NpcFolder}` in `Data/NPCs/<Npc>/Facts/`, `WorldFact_Found_{Place}` in `Data/Glossary/Facts/`), assigns `NPCEntity._metFact`, bakes `appearsIn` (quests whose part facts the NPC sets, or whose facts gate its memories) and trainer / trader (teach / shop node reachable from its memories); idempotent -- data upkeep
- [x] `Data/Glossary/` -- catalog + 21 people + 20 places entries with the approved notes (after the Ask-First table), Voss `introducedBy` = `WorldFact_Arrival_Done` -- content
- [x] `Scenes/StartingTown.unity` -- root `GlossaryPlaces`: one `WorldFactTrigger` box per place at its `spatial.json` position, sized to the place -- found facts
- [x] `Editor/UI/UILayoutCapture.cs` -- `Glossary` screen with sample content; capture `UI_Glossary_Preview.png` -- review image
- [x] `Assets/Tests/EditMode/GlossaryModelTests.cs` -- matrix rows (known, introduced, dead word, later note, quest filter, empty line, group order) -- tests
- [x] `Scripts/UI/Glossary/CLAUDE.md` (new), `Scripts/UI/Screens/CLAUDE.md`, `Scripts/UI/CLAUDE.md`, `Data/Facts/CLAUDE.md`, `Data/NPCs/CLAUDE.md`, `Scenes/STARTING_TOWN.md`, `Art/UI/UI_METRICS.md`, root `CLAUDE.md` index, `.claude/commands/NPC/create.md` + `quests/implement.md` (run Refresh Glossary) -- docs

**Acceptance Criteria:**
- Given play with no tab open, when G is pressed, then the Glossary opens with GLOSSARY bone over its bar; G again closes it; I / J / P / K / O still switch tabs.
- Given the Glossary is open on a person with a started quest, when its "Appears in" line is clicked, then the Journal opens with that quest's page shown.
- Given the two builders run twice, then the second run changes nothing, and the preview matches 16B at 100 % and 200 % text.
- Given `Tools/Glossary/Refresh Glossary` runs twice, then the second run changes no asset.

## Design Notes

Person entries read their known fact from `NPCEntity.MetFact` rather than holding a copy, so the fact `NPCPresence` sets and the fact the tab reads cannot differ. Baking appears-in / trainer / trader in the editor keeps the runtime free of dialogue-graph walks; the cost is that quest or dialogue edits need a re-run of Refresh Glossary (recorded in the quest and NPC commands).

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass; console has no `error CS`

**Manual checks (if no CLI):**
- `UI_Glossary_Preview.png`: three people headings, row words right-aligned, page with "Appears in"; at 200 % nothing overlaps.
- Play: talk to Pell, open G → Pell listed; walk into the tithe barn → listed under Places.

## Suggested Review Order

**Entry point: the tab**

- The panel: refresh on open and on fact changes, one selection kept, links open the Journal.
  [`GlossaryUI.cs:82`](../../Assets/_Game/Scripts/UI/Glossary/GlossaryUI.cs#L82)

- Rows under headings rebuilt from the model; the selection falls back to the first row.
  [`GlossaryUI.cs:134`](../../Assets/_Game/Scripts/UI/Glossary/GlossaryUI.cs#L134)

**Who is listed (rules and data)**

- Known = met / found fact, or an introduced-by fact (Voss only).
  [`GlossaryModel.cs:28`](../../Assets/_Game/Scripts/UI/Glossary/GlossaryModel.cs#L28)

- Heading order fixed by catalog position, so headings never jump.
  [`GlossaryModel.cs:50`](../../Assets/_Game/Scripts/UI/Glossary/GlossaryModel.cs#L50)

- A person's known fact is read from the NPC, never copied onto the entry.
  [`GlossaryEntrySO.cs:64`](../../Assets/_Game/ScriptableObjects/Glossary/GlossaryEntrySO.cs#L64)

- Broken entries are never listed and are warned about.
  [`GlossaryEntrySO.cs:70`](../../Assets/_Game/ScriptableObjects/Glossary/GlossaryEntrySO.cs#L70)

**Met fact**

- Locked before, unlocked after: only a request that really opened the dialogue counts.
  [`NPCPresence.cs:324`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L324)

- One write per NPC, logged.
  [`NPCPresence.cs:346`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L346)

- The single met-fact slot both the presence and the tab use.
  [`NPCEntity.cs:32`](../../Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs#L32)

**Navigation (G, Appears in → Journal)**

- Glossary appended as value 5 so existing array slots don't move.
  [`UIScreenManager.cs:11`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L11)

- Opens the Journal tab, then asks it to reveal the quest.
  [`UIScreenManager.cs:174`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L174)

- Switches to the word holding the quest; refuses quests the Journal doesn't list.
  [`QuestListPanelUI.cs:89`](../../Assets/_Game/Scripts/UI/Quest/QuestListPanelUI.cs#L89)

- G toggle subscribed with the other hub keys.
  [`UIScreenManager.cs:58`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L58)

**Page**

- Name, line, note + later note, Appears in filtered to Journal quests.
  [`GlossaryPageUI.cs:48`](../../Assets/_Game/Scripts/UI/Glossary/GlossaryPageUI.cs#L48)

- Short notes give a short page; refits when text size changes.
  [`GlossaryPageUI.cs:75`](../../Assets/_Game/Scripts/UI/Glossary/GlossaryPageUI.cs#L75)

**Baked data (Refresh Glossary)**

- Creates met / found facts, bakes Appears in and trainer / trader; errors if the Journal list is unreadable.
  [`GlossaryDataBuilder.cs:41`](../../Assets/_Game/Editor/Glossary/GlossaryDataBuilder.cs#L41)

- Only start / step / completed parts count, so the Warden isn't in every quest.
  [`GlossaryDataBuilder.cs:97`](../../Assets/_Game/Editor/Glossary/GlossaryDataBuilder.cs#L97)

- Every teach / shop node of a file, sub-assets included.
  [`GlossaryDataBuilder.cs:120`](../../Assets/_Game/Editor/Glossary/GlossaryDataBuilder.cs#L120)

**Layout builders**

- Builds the prefabs, the strip and the canvas wiring; refuses to run without the fact channel.
  [`GlossarySlateLayoutBuilder.cs:43`](../../Assets/_Game/Editor/UI/GlossarySlateLayoutBuilder.cs#L43)

- Tab before the strip, strip forced last: stable across reruns (review fix).
  [`GlossarySlateLayoutBuilder.cs:436`](../../Assets/_Game/Editor/UI/GlossarySlateLayoutBuilder.cs#L436)

- GLOSSARY becomes a cloned real tab; the greyed word goes only once the button exists.
  [`InventorySlateLayoutBuilder.cs:637`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L637)

- Rows, headings and links grow with the text size.
  [`UiScaleSetup.cs:36`](../../Assets/_Game/Editor/UI/UiScaleSetup.cs#L36)

**Peripherals**

- Preview fill: every person met, Aldric's page.
  [`UILayoutCapture.cs:658`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L658)

- Model matrix tests, plus a catalog validity check without fixed counts.
  [`GlossaryModelTests.cs:17`](../../Assets/Tests/EditMode/GlossaryModelTests.cs#L17)

- Folder rules: who is listed, note-writing rules, baking.
  [`CLAUDE.md:26`](../../Assets/_Game/Scripts/UI/Glossary/CLAUDE.md#L26)
