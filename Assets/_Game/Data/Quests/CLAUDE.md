# CLAUDE.md — Assets/_Game/Data/Quests

> Quest ScriptableObject assets live here. Full system doc: `docs/World/Quests/Quest.md`.
> Inspect / validate a quest (setters, readers, orphan facts, registration): `Tools/Quests/Quest Explorer`
> (see `Assets/_Game/Editor/QuestExplorer/CLAUDE.md`). Fact types: `Assets/_Game/Data/Facts/CLAUDE.md`.
> **Claude:** read quest data with the MCP `quest_report` tool (`list` / `audit` / quest / fact / memory) instead of
> parsing `.asset` YAML. Workflow: `/quests:design` → `/quests:implement` → `/quests:audit`. Specs live in
> `docs/World/Quests/{QuestId}.md`; the seven design rules every new quest answers: `docs/World/Quests/quest-design-rules.md`. New quests go in `Data/Quests/{QuestId}/Quest_{QuestId}.asset`.

---

## QuestSO Structure

`Assets/_Game/ScriptableObjects/Quest/QuestSO.cs` — `namespace Game.Quest`

A quest has **no mutable state**. All status is derived at runtime by reading `WorldStateManager` facts.

```
QuestSO
├── questId          string — unique key, used by QuestFact and in log keys
├── title / description   — description = authoring summary (Quest Explorer); the Journal page does not show it
├── giver            string — display name of who gives it (NPC `entityName`), journal "giver · state" line; empty = state only
│
├── startPart        QuestPart { Fact, entry }   — quest is started when fact is true
├── completedParts[] QuestPart list              — completed when ANY fact is true
├── failedParts[]    QuestPart list              — failed when ANY fact is true
├── notes[]          QuestPart list              — journal notes: shown while started + fact true; no progress
└── steps[]          QuestStep list
      ├── title / description   — description = the step's lead, shown under NEXT in the Journal while it is the first open step
      ├── progressLabel string — progress toast counter ("Crates checked: 2/4"); empty = step title
      └── parts[]    QuestPart list              — step active if ANY true; done if ALL true
```

**Progress toasts** (spec-quest-progress-toast): every step part a started quest gains shows a HUD toast
("<label>: k/n", then "<label>: n/n" or "<step title> — done" with the step's reward XP). The start fact and the quest's
own `QuestFact`s are not counted. Give each player action its own part fact, and a `progressLabel` to every step with
2+ counted parts (Quest Explorer V25). "Fetch this item" is a part too: a `HasItemFact` (item, or once handed over),
on a step without a reward. Rules: `Scripts/UI/HUD/CLAUDE.md` → Quest progress toasts.

**Journal page** (spec-journal-tab-and-seven-tab-hub): the entries the player has reached read as one diary in the
hero's voice (first person, past tense): start entry, step part entries, notes, outcome entry, with no step titles.
Write each `entry` so it reads on from the one before, and each step `description` as the next thing to do.

**Directions** (spec-quest-directions): each step `description` (or the start entry of a quest with no steps) says where to go. Rules:
`docs/World/Quests/QUEST_SPEC_TEMPLATE.md` → *Directions*; `QuestDirectionsDataTests` refuses a fire with no place. Moving an NPC,
their hours or a landmark means rereading the texts that name them.

**Notes** (spec-pickpocket-consequence-notes): `QuestSO.notes` entries show as journal paragraphs while the
quest is started and the note's fact is true (a fact set before the start shows once the quest starts). They never
complete a step, never complete / fail the quest, raise no quest event and no toast. Main use: the consequence of an
NPC losing a key / quest item (pickpocketed, looted), read through an `NpcLacksItemFact` (NPC + item, pull-only, the
log re-reads it on open; validator V26 / V27).

**Faction join chain** (spec-faction-3-authoring-surface): `QuestSO.joinChainOf` (a `FactionSO`) tags a quest that leads
to joining that faction; `joinChainClosedEntry` is its quest-log failure text. Once joining a faction exclusive with it
closes the chain (`PlayerFactionState.IsJoinChainClosed`, stored, never reopens), `IsFailed` is true — started or not —
unless already completed. In progress → `Failed` event + the entry under "Quest failed". Not started → never reported, so
**hide its offer**: put the quest's IsFailed `QuestFact` in the offering memory's invalidations (validator V29) — the
Journal's Failed word skips it too, as it skips every quest that failed before it started (`QuestListPanelUI.IsInTab`). That IsFailed fact is therefore true **before the start**:
gate a "you let me down" topic on it together with the quest's IsStarted fact. Only the binding acts carry the tag
(faction-rules.md); a tagged quest with no `joinChainClosedEntry` is V29 Info.

`QuestPart.entry` is the paragraph the Journal page shows for that condition. It may be empty on step parts
(the validator only reports that as Info); keep it filled on start / completed / failed parts.

---

## Connecting to Other Systems

| System | How to wire |
|---|---|
| **Facts** | Every `QuestPart.fact` must be a `Fact` SO asset (`WorldFact`, `KilledFact`, `DialogueFact`, etc.). The fact is written externally (kill, dialogue played, etc.) — `QuestSO` only reads it. |
| **QuestFact** | Create a `QuestFact` SO (`Game/Facts/Quest Fact`) referencing this quest + a state (IsStarted / IsCompleted / IsFailed / step index). Use it as an unlock/invalidation condition on `NPCMemoryEntrySO` or as a `QuestPart.fact` in another quest. |
| **QuestEventsManager** | Prefab `Prefabs/QuestEventsManager.prefab` — `_quests` is **auto-synced** with every `QuestSO` by `QuestEventsManagerAutoSync` (manual: `Game/Dev/Sync Quests to QuestEventsManager Prefab`). It fires `_onQuestStarted/Completed/Failed/StepCompleted` on transitions, and `_onQuestProgressed` for step progress (toast). |
| **PlayerRewardSO** | Create a `PlayerRewardSO` (`Game/Rewards/Player Reward`) with `FactType = Quest`, point it at this quest + state. `PlayerRewards._rewards` on `Prefabs/Player/Player.prefab` is auto-synced (it can miss an asset, which then pays nothing: `Game/Dev/Sync Player Rewards to Prefab`; `PlayerRewardItemTests` checks). `_itemRewards` grants items (e.g. `PlayerReward_blacksmith_smithing_recipe` → `Item_Recipe_ShortIronSword`) with a "Received: …" toast; have the turn-in dialogue mention them. See `docs/World/Quests/Quest.md`. |
| **NPC Memory** | Create a `QuestFact` for the desired state and add it to an `NPCMemoryEntrySO.unlockConditions` or `invalidationConditions` to gate NPC dialogue on quest progress. See `Assets/_Game/ScriptableObjects/Entities/NPC/`. |
| **Quest Log UI** | Prefab `Prefabs/UI/QuestLog/QuestLogUI.prefab` — add this `QuestSO` to `_allQuests` **manually** (or Quest Explorer's "QuestLog ✗ → Fix"). No other wiring needed — the UI reads state directly from the SO. |

---

## Naming Convention

`Quest_{QuestId}.asset` — e.g. `Quest_WardensErrand.asset`

`questId` must match the filename suffix and be unique across all quests (used as the key in `QuestFact.ToString()`).

Per-quest flows (start / completion facts, optional steps): `docs/World/Quests/<QuestId>.md` (`WardensErrand`,
`HiddenStash`, `SealedPassage`, `TitheBarnShortfall`, `WolvesAtTheFarm`, `CompanyAudience` (the Company join chain)).
