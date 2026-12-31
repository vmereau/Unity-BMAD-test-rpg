# CLAUDE.md — Assets/_Game/Scripts/Core/Save

> Loaded when Claude accesses files in this folder. Save / load: `SaveSystem`, `SaveFileStore`, `SaveData`,
> `ISaveable`, `ItemStackConverter`, `EquipmentSaveConverter`. Namespace: `Game.Core`. Core-wide rules: `Scripts/Core/CLAUDE.md`.

---

## Save / Load (`Save/`)

Spec: `_bmad-output/implementation-artifacts/tech-spec-save-load-system.md`.

- `SaveSystem` — singleton on the `SaveSystem` GO in `Core.unity`. Captures region object state into an in-memory
  cache (on region unload and on save), writes / reads slots, F5 / F9 (own `InputSystem_Actions` enabling only
  `QuickSave` / `QuickLoad`), autosave (region transition, quest completion — deferred until `CanSave`).
  Load = facts → `SceneLoader.ReloadRegion` → objects (`RegionLoaded`, one frame after load so `PersistentID.Start`
  ran) → player → `QuestEventsManager.ReseedState`. Raises `OnLoadStarted` / `OnLoadFinished` (menus, death screen, quest banner / progress toasts,
  loading overlay listen) and `OnSaveNotification` (toasts). `FinishLoad` / `FailLoad` always reseed the quests and reset
  `Time.timeScale = 1` and lock the cursor.
- **New-game origin:** `HandleRegionLoaded(isStartup)` (not loading) resolves `GameSession.TakeOriginId()` through
  `_originCatalog` (`Data/Origins/OriginCatalog`, unknown / none → Wretch) and calls `PlayerSaveAdapter.ApplyOrigin`
  (`PlayerStats.AddBaseStat`, `PlayerSkills.GrantSkillSilently`, `WorldFact_Origin_<Id>` + `_hadBelongingsFact`; both indexed by the Quest Explorer as `[Origin]` setters) **before**
  `BuildSaveData` — so Restart keeps it. This one gate covers menu New Game, Play in Core, failed menu loads and dev skips.
  Right after, `PlayerSaveAdapter.ApplyNewGameEquipment()` wears `_newGameEquipment` (Player prefab: the Company work
  clothes) through `EquipmentSystem.RestoreEquipped` — no inventory add, no toast, never over an occupied slot.
- `SaveSystem.BlockSaving(owner)` / `UnblockSaving(owner)` (static, reset on play): `CanSave` refuses ("Can't save right
  now") while any owner holds a block — for region-scene story sequences that can't be saved mid-way (`ArrivalSequence`).
  Loading stays allowed; the owner must unblock from `OnDisable` too. **Never for a fight**: fights go through the fight record.
- `CanSave(out reason)` reasons are player-facing (F5 toast, Game Menu Save button subtitle). Refused while dead or knocked
  out ("Can't save while knocked out": a load would stand him up before the winner robs him). Loading is allowed
  while dead but not in dialogue / trade / looting. A trade is read from `DialogueStage.IsStaged` (the dialogue it was
  opened from is closed, its staging is not).
- **Fight record** (spec-save-in-combat): saving is allowed in any fight or chase, the arena included. Optional
  `SaveData.fight` (`FightSaveData`; null in older saves) holds `fighters` (NPCs engaging / attacking the player: save key,
  position, rotation, health, fists, solo) and `arena` (`ArenaMatchSaveData`: fight asset name, phase). A record, not a
  snapshot: no brain state, attack phase, stance, path or perception. Filled by `FightRecord.Capture()` in `BuildSaveData`
  only, applied by `FightRecord.Restore(data.fight)` in `FinishLoad` only (after the player is placed, before
  `ReseedState`; every `Start` ran, so routines have already snapped NPCs home) — **never in `ObjectSaveData`**, which
  region transitions re-apply (a fight stored there would restart on re-entry). Participants (`IFightRecordParticipant`:
  `EntityBrain`, `ArenaMatch`) register in `OnEnable` / `OnDisable` with the static `FightRecord`; each gets the record or an
  empty one (older save) on every load, in any order; a throw is logged and never strands the load. **Extension point:** a
  new fight feature adds its own field to `FightSaveData` and its own participant — `FightSaveData.murder`
  (`MurderSaveData`, participant `MurderFight`: victims with their shown name and owning law, witness roles, fleers' spots;
  `Scripts/AI/KNOCKOUT.md` → Murder fight).
- `SaveFileStore` — static, synchronous, never throws. Files `Application.persistentDataPath/Saves/save_{slot}.json`
  (slots `quick`, `auto`, `slot_1..10`), written to `*.tmp` then replaced. Error strings are public constants.
- World time: optional `SaveData.worldTimeSeconds` (`double?`, null in older saves → no version bump), captured in
  `BuildSaveData`, restored with the facts in `BeginLoad` (`GameClock.Restore`, no events). Save / load are refused while
  `SleepUI.IsOpen` (panel or fade).
- Fact times: optional `SaveData.factSetTimes` (fact key → game seconds it turned true; null in older saves → every true
  fact counts as long elapsed), restored with the facts in `BeginLoad`, cleared on a failed start-menu load.
- Player factions: optional `SaveData.factions` (`FactionStateSaveData`: per faction id, base standing name, earned-Shunned
  (cast-out) flag, rank id, closed join chain; plus `fineRecords` (spec-fine-records: victim name + owner faction ids). A
  save without `fineRecords` (null, never defaulted) is older: each earned-Shunned record's legacy `unpaidMurders` N becomes
  N unnamed records and the flag is cleared; `unpaidMurders` is always written as 0 now. Null `factions` → fresh state),
  captured in `BuildSaveData`, restored with the facts in `BeginLoad`
  (`WorldStateManager.RestoreFactions`, no events), reset in `FailLoad`. Derived shunning and discovery are not saved
  (computed from facts). Rules: `Scripts/Factions/CLAUDE.md`.
- Journal seen counts: optional `SaveData.journalSeen` (quest id → paragraphs seen, for NEW ENTRY;
  spec-journal-tab-and-seven-tab-hub), captured in `BuildSaveData`, restored in `BeginLoad`. **Null ≠ empty**: null (older
  saves) → `WorldStateManager.JournalSeenUnknown`, the Journal takes the current counts as seen on its next open (and a
  save made meanwhile writes null again); `FailLoad`
  restores an empty dictionary (new game: nothing seen). Rules: `Scripts/UI/Quest/CLAUDE.md`.
- Status effects: `PlayerSaveData.statusEffects` (`StatusEffectSaveData`: effectId, absolute appliedAt / expiresAt,
  total, paid; missing in older saves → none), restored by `PlayerSaveAdapter` after `RestoreHealth` via
  `StatusEffectHost.Restore` — they resume from the clock restored in `BeginLoad`. See `Scripts/StatusEffects/CLAUDE.md`.
- Save rows (spec-esc-menu-save-load-slate-and-bone): optional `SaveMeta.regionName` (display name from
  `_regionCatalog` = `Data/World/RegionCatalog`, `RegionCatalogSO.DisplayName`: unknown scene → "Unknown place") and
  `SaveMeta.thumbnail` (base64 JPEG 224×126, `SaveThumbnail.Capture(Camera.main)`; skipped for the new-game save). Both
  null in older saves → the list falls back to the catalog name and shows an empty well. The picture is rendered from
  the camera into its own RenderTexture with the UI layer culled and world-space canvases (entity labels, on the
  Default layer) disabled for the render, so neither the menus, the HUD nor labels are in it; a failed
  capture logs a warning and saves without one. Decode with `SaveThumbnail.Decode`, free with `DestroyTexture`. Adding a
  region scene: add its row to the region list in `MenusSlateLayoutBuilder` and re-run it (the builder rewrites the
  catalog, so a row added only to the asset is lost).
- `SaveData` — plain classes, no Unity types (`SVector3` / `SQuaternion`); Newtonsoft Json.
- **A new fact that older saves should already have** goes into `SaveMigrations.Facts` (applied before `RestoreFacts`), never into a scene component after the load: the quest
  events compare with the state at the end of the load, so a late fact raises started / completed and pays the reward again.
- **Restore without events:** restore methods set state directly and raise only value-changed events — never
  `_onLevelUp`, `_onSkillLearned`, `_onXPGained`, `RegisterKill` / `RegisterDeath` (they grant LP / XP / toasts).
- Object identity: `SaveableObject` (`Scripts/World/CLAUDE.md` → Persistence and save ids); item identity: `ItemSO.itemId` + `ItemCatalog`
  (`ScriptableObjects/Items/CLAUDE.md`).
