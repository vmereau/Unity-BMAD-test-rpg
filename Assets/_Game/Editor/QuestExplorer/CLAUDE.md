# CLAUDE.md — Assets/_Game/Editor/QuestExplorer

> Quest Explorer editor tool. Assembly **`Game.Editor`** (editor-only), namespace
> `Game.Editor.QuestExplorer`. Specs: `_bmad-output/implementation-artifacts/tech-spec-quest-explorer-editor-window.md`,
> `tech-spec-quest-explorer-npc-memories.md`.

---

## Menus

- `Tools/Quests/Quest Explorer` — the window (Quests | Facts modes)
- `Assets/Show in Quest Explorer` — on a `QuestSO` or any `Fact` asset
- Inspector header context: `CONTEXT/QuestSO/Open in Quest Explorer`, `CONTEXT/Fact/Show in Quest Explorer`,
  `CONTEXT/PersistentID/Show KilledFact in Quest Explorer`

---

## Architecture (each layer usable alone)

```
QuestIndexCollector.Collect()   editor I/O: AssetDatabase, loaded scenes, prefabs, closed-scene text scan,
        │                        QuestEventsManager / QuestLogUI prefab lists (SerializedObject reads)
        ▼
IndexSources                    plain arrays/lists — tests fill it by hand
        ▼
QuestReferenceIndex.Build()     pure: Fact → setters / readers, dialogue node → (NPC, memory),
        │                        NPC → scene objects, quest → QuestFacts targeting it, memory → gating
        │                        choices (MemoryGateLink), memory ownership, quest → involved memories
        │                        (reads / sets quest facts), static EvaluateMemory. UI-agnostic
        ▼                        (reuse it for a future graph view)
QuestValidator.Validate()       pure rules V1–V25, V27, V29, V30 (+ V26: ValidatePockets, V28 / V30 / V31: ValidateFactions) → ValidationIssue (sorted Error → Warning → Info).
                                V14–V17 are memory rules, scoped to memories involved in the quest;
                                V20–V24 are outcome-logic rules (ValidateOutcomes);
                                V26 is global (ValidatePockets), like ValidateAllMemories
        ▼
QuestExplorerWindow / QuestDetailView (UI Toolkit, inline styles) · QuestSceneHighlighter (Scene GUI)
QuestEditActions (Undo-aware SerializedObject edits) · QuestStepRemap (pure) · QuestExplorerNamePrompt
QuestReport (Markdown text of the same data — for Claude) · ../Mcp/QuestReportTool (MCP `quest_report`)
```

---

## Using It From Claude (no UI)

Claude can't click the window — it reads the same data as text:

- **MCP tool `quest_report`** (`Assets/_Game/Editor/Mcp/`, assembly `Game.Editor.Mcp`, compiled only when the Unity
  MCP package is installed). `target`: `list` · `audit` (every quest + V14–V17 over **every** memory + V26 over every
  pickpocket entry, section *Pickpocket consequences*) · a quest
  (questId / asset name / title) · a fact asset name · a memory asset name.
- Fallback via `execute_code`: `return Game.Editor.QuestExplorer.QuestReport.Run("WardensErrand");`
- Custom queries: `var idx = Game.Editor.QuestExplorer.QuestIndexCollector.BuildIndex();` then `idx.GetSetters(f)`,
  `GetReaders`, `GetInvolvedMemories(q)`, `GetGates(m)`, `QuestValidator.Validate(q, idx, idx.Quests)`,
  `QuestValidator.ValidateAllMemories(idx)`.
- Edits: `QuestEditActions` (Undo-aware). Non-interactive creators for scripts: `CreateQuest`,
  `GetOrCreateDialogueFact / WorldFact / QuestFact`. The `Create*Fact(quest, loc)` variants open dialogs — UI only.
- Workflow commands: `/quests:design`, `/quests:implement`, `/quests:audit`.

- Index rebuild: window open, **Refresh**, and debounced (one `delayCall`) on `projectChanged`,
  `hierarchyChanged` (ignored while playing), scene opened/closed, play-mode enter/exit, undo/redo.
- Quest detail **NPC Memories** section: memories grouped by NPC, with reason badges, editable unlock /
  invalidation conditions (`QuestEditActions.Add/Set/RemoveMemoryCondition`), start dialogue, gated
  choices, and a live state badge in Play Mode (locked / active / active · dialogue played / invalidated).
  A memory is involved if a condition reads a quest part fact (or a QuestFact targeting the quest), or its
  start dialogue chain sets a part fact. Not transitive.
- Scene WorldFact setters (`ContainerTakeFact`, `ContainerOpenFact`, `ContainerPutFact` (`[Put]`), `WorldFactTrigger`: their `_fact` field; `DoorLatch`: `_unlatchedFact`; `SnareCheck`: `_checkedFact`) go into
  `IndexSources.SceneFactSetters`, from loaded scenes and as text from closed ones.
- Scene fact readers (`FactRemovedObject._fact` and `_anyOfFacts`, any `Fact`; `FactSeizure._facts`, tag `[Seizes]`; `FactStock._facts`, tag `[Stocks]`; `Ownership._legalWhile`, tag `[Legal]`, and `_legalUntil`, tag `[Legal until]`; `RestrictedArea._legalWhile` / `_legalUntil`, tags `[Area legal]` / `[Area legal until]`, enum `AreaLegalWhile` / `AreaLegalUntil`; `quest_report` prints the enum
names `[OwnershipWhile]` / `[OwnershipUntil]`) go
  into `IndexSources.SceneFactReaders` the same way (`FactLinkSource.FactRemovedObject`, tag `[Removes]`), and
  `FactSeizure._doneFact` / `FactStock._doneFact` into the setters; arrays are read from closed scenes by `FactGuidsInArray`; their blocks are left out of the closed-scene KilledFact GUID
  scan, so a `KilledFact` used as a removal fact is not mistaken for a setter. Closed-scene text scans read only
  `--- !u!114` component blocks: a setter / reader whose fact is a **prefab-instance override** shows up only while its
  scene is loaded.
- Closed scenes (`Assets/_Game/Scenes/` not loaded) are scanned as text for KilledFact asset GUIDs →
  `ClosedScene` setters ("Open scene & select" opens additively after the save prompt).

---

## Add a New Fact Type / Setter Source

1. Add a `FactLinkSource` value (`QuestIndexTypes.cs`) and a tag in `LinkRowFactory.SourceTag`.
2. Collect the raw data in `QuestIndexCollector` (into `IndexSources`, add a field if needed).
3. Map it to `FactLink`s in `QuestReferenceIndex.Build`.
4. If the type is stored and can be orphaned, include it in `QuestValidator.IsStored` (V3) and add a rule if needed.
5. Add a case to `ExplorerStyles.FactTypeName` and a test in `Assets/Tests/EditMode/QuestReferenceIndexTests.cs`.

---

## Rules / Gotchas

- `QuestPart` / `QuestStep` are **structs** — edit via `SerializedObject` only (`QuestEditActions`).
- Removing / moving a step remaps step-state `QuestFact._questState` in the same Undo group. The
  QuestFacts are written **before** the quest because `QuestFact.OnValidate` clamps `_questState`
  against the quest's current step count (undo replays in reverse, so the order stays safe).
- Play-mode **Toggle** = raw `WorldStateManager.SetFact` (fires `OnFactChanged`, no XP / rewards, no
  despawn). Only stored facts (Killed / Dialogue / World / Recipe) get a toggle.
- Asset creation (KilledFact / DialogueFact / WorldFact / QuestFact) is not undoable — only the
  assignment is. Created files must be deleted by hand.
- In the editor, `GetComponent<T>()` returns a *fake null* when missing — `??` does not catch it; use
  `TryGetComponent` (see `AssignKilledFactFromSelection`).
- `TopicUnlockEvaluator` **skips null conditions**: a missing unlock reference makes a memory unlock
  early, a missing invalidation reference never closes it. That's why V14 is an Error.
- **Computed facts with a setter** (spec-tob-cooking-prerequisites): a `MealEatenFact` lists its meal (`[Meal]`), a
  `CraftedFact` every `RecipeSO` whose `knownFact` is its recipe (`[Recipe]`); `WorldFact_Cooking_MealDiscovered` lists
  `CookingUI.prefab` (`[Cooking]`, read from `COOKING_UI_PREFAB_PATH` → `_mealDiscoveredFact`, `IndexSources.AssetFactSetters`).
  **V19** (Error, quest parts and memory conditions): a `MealEatenFact` with no meal / no itemId / no first-meal bonus, or
  a `CraftedFact` with no recipe fact / id — it can never be true (`QuestValidator.ComputedSourceProblem`); in quest parts
  also a `CraftedFact` whose recipe fact no `RecipeSO` uses (no setter).
- **Outcome rules V20–V24** (spec-quest-validator-outcome-rules, found in WarehouseInventory): with ≥2 completed parts,
  a reward on the IsCompleted `QuestFact` pays every outcome the same (V20 Warning) and anything else gated on it opens
  for every outcome (V21 Info); an IsFailed `QuestFact` read while the quest has no failed parts is never true
  (V22 Warning). Both skip **closers** (memory invalidations, `Ownership._legalUntil`, `RestrictedArea._legalUntil`): closing on any ending is
  normal, and a closer that never fires does no harm — `Ownership`'s tooltip recommends Completed + Failed there.
  V23 (a dialogue reward on a fact with two setters pays twice) was retired: `OnDialoguePlayed` is raised only when the
  fact turns true, so it pays once however many nodes set it.
  **V24** (Warning, project rule: a quest fails when its giver dies): the **giver** (the one NPC whose dialogue sets
  the start `DialogueFact`) and the **hand-in NPC** (the one NPC whose dialogue sets every completed part) must each
  have their `KilledFact` as a failed part. No giver when the start is not a `DialogueFact` (WardensErrand:
  `WorldFact_Arrival_Done`) or several NPCs set it. Fix: add the `KilledFact` as a failed part with an entry like
  "Stefan is dead. There is no one left to tell." Safe after the hand-in: `QuestSO.IsFailed` is false once completed,
  and nothing reports before the start (`QuestEventRules`).
  Per-outcome rewards go on the completed parts' facts (SealedPassage, WarehouseInventory).
- **Notes** (`QuestSO.notes`, slot `QuestPartSlot.Note`, "Note #n"): enumerated last by `EnumerateParts`, so V2 / V3
  ("never shows") / V8 (Warning) cover them and they are `QuestPart` readers. They are not outcomes (no outcome rule reads them);
  `IsReadByQuestProgress` (any other slot) vs `IsReadByQuestNote` tell them apart. Window: *Notes* list after Failed.
- **V26** (Warning, spec-pickpocket-consequence-notes + -npc-lacks-item-fact): a `PickpocketPockets` entry whose item
  the NPC needs — the `KeyItem` of a `Lockable` on a door with a `DoorNavLink` (NPCs path through any door whose key
  they carry, so this stands in for "a door on its routine") — with no quest note reading an `NpcLacksItemFact` for the same NPC
  (`PocketBinding.Npc`, the `PersistentID` entity) + item; a pocket with no `NPCEntity` is reported too. Each pocket is
  listed as `[Pickpocket]` setter of its matching `NpcLacksItemFact`s (`GetLacksFacts`). Inputs `IndexSources.Pockets`
  / `NpcDoorKeys` / `ItemPuts` come from **loaded scenes and prefabs only**. A prefab's component is skipped when a
  loaded scene instance of it exists, and reported once across a base prefab and its variants
  (`PocketBinding.SourceKey` = original prefab source). Notes are skipped by V12 / V21 / V22 (they gate nothing).
  `QuestValidator.PocketNeed` gives the reason text. An item the **player** hands over or stows for a quest part
  (`ChoiceOption.requiredItem`, `ContainerPutFact` good) is not a need of the NPC and raises nothing: the audit only
  lists it ("player can use it in a quest", `PocketQuestUse`).
- **V27** (Warning): an `NpcLacksItemFact`, `ArenaRungReachedFact` or `BareHandedFact` (pull-only, no change event) in a start / step / completed / failed part
  (per quest), or read by a `FactRemovedObject` / `FactSeizure` / `FactStock` (audit, `ValidatePockets`; rewards can't key on it) — never fires. Allowed: notes, memory / choice
  conditions. **V19** also covers an `NpcLacksItemFact` with no NPC / no item and an `ArenaRungReachedFact` whose fight is not in its ladder.
- **Arena setters** (spec-arena-fights-6-full-ladder): every `ArenaFightSO`'s `wonFact` / `signedUpFact` is an `[Arena]` setter (`FactLinkSource.ArenaFight`, `IndexSources.AssetFactSetters`, owner = the fight asset), so the arena quests' won parts have a setter (V3).
- **Origin setters** (spec-stolen-belongings-quest): every `OriginSO`'s `originFact`, and `SaveSystem._hadBelongingsFact`, is an `[Origin]` setter (`FactLinkSource.Origin`, `AddOriginSetters`), so a quest can start on one (V3).
- **V25** (Info, spec-quest-progress-toast): a step with ≥ 2 counted parts (`QuestProgressRules.CountableTotals` — the
  start fact and the quest's own `QuestFact`s don't count) and no `progressLabel`: its progress toast reads
  "<step title>: k/n". Set one with `QuestEditActions.SetStepProgressLabel` or the step's *Progress label* field; the
  report prints it in the step header (`· progress "…"`). Known: HiddenStash's optional step (hint + taken).
- A choice's `extraFacts` are indexed as `ChoiceOption` setters with the same owner / NPC / memory / label as its
  `dialogueFact` (a slot repeating `dialogueFact` is not a second setter), so V3 counts them like it.
- **Faction authoring** (spec-faction-3-authoring-surface): every `ChoiceOption.factionActs` entry (not on teaching choices)
  and `PlayerRewardSO` faction act is collected as a `FactionActBinding` (`index.FactionActs`) and listed as a setter of
  every faction fact (`FactionMemberFact` / `FactionRankFact` / `FactionStandingFact`) on its faction — tags `[Faction act]`
  (`FactionChoiceAct`) / `[Reward act]` (`FactionRewardAct`); a Leave also sets its sub-factions' facts. Effects on other
  factions (derived shunning, a closed join chain) are not listed. **V19** covers faction facts that can never be true (no
  faction / id, `minRank` < 1 or above the ladder, empty standing set). **V28** (Error, audit, `ValidateFactions`): an act
  that is always refused (no faction, a faction outside `IndexSources.FactionCatalog`, unknown rank, a non-settable
  standing), a faction fact or a `joinChainOf` tag on a faction outside the catalog. **V29** (Warning, per quest): a
  `joinChainOf` quest whose offering memory (sets the start fact through its dialogue) lacks the quest's IsFailed
  `QuestFact` among its invalidations (Info when it has no `joinChainClosedEntry`). Several acts of one choice / reward on the
  same faction make one setter. **V22** treats a tagged quest as having failed parts. The report prints the tag
  under the quest header.
- **V30** (spec-faction-4-shunned-behavior): in the memory rules, a start topic marked `QuestInProgress` with no
  `shunnedQuest` (Error), or whose quest is the join chain of a faction that isn't the owner's combat / service faction
  (Warning, never kept), or `FineTopic` on an NPC that is no catalog faction's `AuthorityNpc` (Warning, never shown); in `ValidateFactions`, an NPC whose `ServiceFaction` is outside the catalog
  (Warning, over `index.Npcs`). The report prints a non-Hidden mark as "While shunned: …" in the memory body.
- **V31** (Warning, audit, `ValidateFactions` — spec-faction-5-witnessed-murder-and-fine): a `PayFine` choice act on an NPC
  that isn't that faction's `AuthorityNpc` (a reward `PayFine` is a pardon, not checked); a catalog faction whose authority
  NPC has no `FineTopic` memory, no choice with `[PayFine]` for **that** faction (the topic shows for any faction the NPC is
  authority of), or whose `_fineGold` is 0. Info: a catalog faction with no authority NPC (a witnessed murder then shuns
  for good). The audit's faction section prints each authority's fine formula and every `PayFine` act.
- `ChoiceOption.requiredMemory` must be in the **owning NPC's** `memories` list (runtime checks only that
  NPC's active memories), or the choice never shows (V17).
- Memory condition rows capture array indices: after an edit the row is disabled until the debounced
  rebuild redraws it. An edited memory stays listed ("edited — no longer involved") for the session, even
  if the edit removed its last quest link (`QuestExplorerWindow.EditedMemories`).
- Scene links become fake-null after scene unload / play-mode transitions; link rows show "object no
  longer loaded" instead of acting on them.

- **Whole quest in one call:** `QuestEditActions.WriteQuest(id, title, description, giver, start, steps, completed, failed)` (`StepText` =
  title, description, progress label, parts) and `WriteReward(name, fact, xp, gold, item, count)`; both can be run again.
- **Pages read in the world:** the topics of a scene `ReadableObject` are `IndexSources.ReadablePages` ("Read in the world"), so V4 accepts a
  fact set by an answer that no NPC owns.
