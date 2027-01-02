# CLAUDE.md — Assets/_Game/Scripts/World/Story

> Loaded when Claude accesses files in this folder. Scripted story sequences (`ArrivalSequence`,
> `ArrivalSequenceRules`, `PassOpening`, `PassOpeningRules`, and its `BreakingSlab` and `SwingGate`). Namespace: `Game.World`. Scene layout of the arrival: `Scenes/STARTING_TOWN.md` → Arrival sequence.

---

## Rules

- **Story sequences drive components directly.** Like `TollGate`, `ArrivalSequence` drives AI / Player / Core
  components directly (story-sequence exception to the event-channel rule: it needs synchronous status polling).
- `SaveSystem.BlockSaving(this)` while running; nothing saved. `PassOpening` is the exception: it is saved and resumes.
- Pure decisions go in a `*Rules` static class (`ArrivalSequenceRules`, `ArrivalSequenceRulesTests`).

---

## ArrivalSequence / ArrivalSequenceRules

event-001 (`spec-area-1-arrival-escort-beating` part 1, `spec-area-1-arrival-hut-briefing` part 2), scene root
`ArrivalSequence` in StartingTown, data `ArrivalSequenceSO` (`ScriptableObjects/World/`, asset
`Data/World/ArrivalSequence_Event001`).

**Part 1.** Runs on region load while `completedFact` is unset: suspends the cast's `NpcRoutine`s, escorts the player
down two lane routes (guards wait for a lagging player; a straying one is warned, then a guard intercepts and brawls
them; a player knocked out on the way is teleported to `_watchSpot`), holds the player
(`PlayerStateManager.SetScriptedHold`), opens the Warden's forced topic, then `StartBrawl(Tam)` → Fabien unconscious →
closing bubble → hold released, Warden / Fabien routines resumed.

**Part 2.** The same escort (a `Leg` switches lane pair, drag spot and arrival action) leads to the hut, where the tent
mate (Hobb, routine suspended and snapped to `_tentMateSpot` at the start) opens `hutBriefing` with
`RequestForcedTopic(node, thenTopics: true)` once the player is within `briefingDistance` (`EvaluateBriefing`; timeout
counted only while it could open, not while Hobb fights; Hobb down → skipped; a player stopping short hears Hobb's
`tentMateCallBarks`; a knockout restarts the briefing). Closing waits for a knocked-out player to get up; on the hut leg
the Warden doesn't hold the escort. The briefing ends on his topic list; when the player leaves (cursor relocked) →
fact set, guards / Hobb routines resumed. No hut wiring → warning, the arrival ends at the stage.

**Details**

- Stray distance is measured from the lane (nearer of the current / previous lane point), never from the guards (a
  chasing guard drags their centre).
- The hold is only applied while the player is calm (not fighting, not down); the speech timeout only counts while it
  could open.
- The beating is a **solo** brawl (`StartBrawl(Fabien, useFists: true, solo: true)`): the Company guards' mutual defense
  stays out of it (`Scripts/AI/RELATIONS.md` → Mutual defense). Making another scripted fight solo: ask first.
- `Release` ends the Warden's brawl (`EntityBrain.EndBrawl`). `OnDisable` (region unload) mid speech / briefing
  requests the speaker's dialogue close (`NPCPresence.RequestDialogueClose`) before `Release`.
- Dev: `_devStart` (None / SkipAll / SkipToHutEscort, Editor / `Debug.isDebugBuild`; an editor play scenario other
  than Open Scenes overrides it — `PlayScenarios.ArrivalOverrideFor`, see `Scenes/CLAUDE.md` → Boot flow) or context menus
  **Dev: Skip Arrival** / **Dev: Skip to Hut Escort**.

---

## PassOpening / PassOpeningRules

event-000 (`spec-area-1-design-mountain-pass`): a new game's evening in the convoy's camp on the mountain pass, the morning's march down and the
handover to `ArrivalSequence` at the camp gate. Scene root `PassOpening`, data `PassOpeningSO` (`Data/World/PassOpening_Event000`). Texts and
facts are written by `Editor/NPCs/PassCast`, people and places by `Editor/World/PassOpeningPlacer`: change those, then run their commands.

- **`ArrivalSequence` waits for `PassOpening.IsOver`** (its optional `_opening`) and then starts by itself. This class never sets `Arrival_Done`.
- **Resumed from facts, not blocked:** `StartAt` reads begun / morning / roll call / done and puts the cast back. The march starts again at the
  lane point nearest to the player. All `Pass_*` facts but `Pass_Done` are cleared at the end.
- **`Pass_Done` starts the belongings quest** (`CountFact_Belongings_Unloaded_2`). A save made at the camp before the pass existed gets it
  while it is read (`SaveMigrations`), never after: a fact set after the load reports a finished quest again and pays it twice.
- **Autosaves** at the very start, after the sergeant's welcome and after the roll call (`SaveSystem.RequestAutosave`): the pass has deadly falls.
- **Evening:** the sergeant's welcome opens by itself within `welcomeDistance`; the offer is ready after a meal, a fight or `offerPatience`, then
  Theo comes over (`NpcApproachTalk`, `_needsSight` off: he stands with his back to the camp), once the player has been free of talks and fights for a moment. Spoken to first, he opens the same topic.
- **Theo dies in every case:** asked along he leads, jumps on the loose rock (`BreakingSlab`), and both fall along `_fallWay` / `_wayDown` (`PassOpeningRules.FallAlong`: straight down to the slope, then along it); refused or ignored he is found dead at the roll call (`KillWorker`).
  He goes on when the player is ahead of him (`WorkerGoesOn`), or a player waiting at the ledge would wait for ever.
- **The loose rock breaks under the player too.** With it gone the ledge is still the only way to the ruins and back: gaps of 4.1 (a running jump), 2.4 and 2.4 m
  (walking jumps: a run overshoots the small stones). A missed jump kills a new player. The rock is not solid while it falls: against the player's feet it
  counted as ground and split a deadly fall in two harmless ones. Broken by the player it is not saved: a load before Theo's fall puts it back whole.
- **The friendly fight** ends at the first one down (`EndBrawl`); one that nobody won doesn't count and can be asked for again.
- **Morning:** any hour from `wakeHour` starts the roll call; the clock then skips to `rollCallHour` (07:00), because the road lies in the dark before it.
- **End of the road:** the player within `gateDistance` of the gate spot, or beside the leader once the convoy has arrived.
- **Skip:** `PlayerPrefs "Opening.PlayedOnce"` gives later games the answer "I know this road": the night passes and he stands at the gate at `gateHour`.
- **Dev:** play scenarios Open Scenes, Main Menu and Mountain Pass play it, the others skip it (`PlayScenarios.PlaysMountainPass`), and so does `_devSkip`. Scripts recompiled before Play clear
  `EditorSceneManager.playModeStartScene`: without Core.unity there is no player.
