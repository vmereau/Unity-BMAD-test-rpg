# CLAUDE.md — Assets/_Game/Data/Facts

> Fact SO assets. Class definitions: `Assets/_Game/ScriptableObjects/Facts/` (`Game.Core`).
> To see who sets / reads a fact: `Tools/Quests/Quest Explorer` → **Facts** mode, or right-click a
> fact asset → **Show in Quest Explorer**.

---

## Fact Types

| Type | Key (`ToString()`) | Stored? | Who sets it | Typical readers |
|---|---|---|---|---|
| `KilledFact` | `Killed.{guid}` | stored | `PersistentID.RegisterDeath(credited)` → `WorldStateManager.RegisterKill` (always; credit only gates kill XP). A container's `PersistentID` fact (`KilledFact_HiddenStashChest`, `KilledFact_HobbsBox`) is only its save key and has no setter | quest steps, memory conditions, `PlayerRewardSO` |
| `DialogueFact` | `Dialogue.Played.{nodeId}` | stored | `DialogueSystem` when a `StartDialogueNode.dialogueFact` plays or a `ChoiceOption.dialogueFact` is picked | quest start/completed parts, memory conditions, rewards |
| `WorldFact` | `World.{eventKey}` | stored | Scene / data components via `WorldStateManager.SetWorldEvent`: `PlayerSaveAdapter.ApplyOrigin` at a new game (`WorldFact_Origin_<Id>`, `WorldFact_Origin_HadBelongings`), `TollGate` (paid / deferred / Zoller beaten), `CookingUI._mealDiscoveredFact` (`WorldFact_Cooking_MealDiscovered`: first Experiment cook that learns a recipe whose output is a Meal — `CookingRules.IsMealDiscovery`), `ArrivalSequence` (`WorldFact_Arrival_Done` when event-001 ends or is dev-skipped), `PlayerSaveAdapter.ApplyOrigin` on the new-game boot (`OriginSO.originFact` + `SaveSystem._hadBelongingsFact`), `ContainerTakeFact` (first take from a container), `ContainerPutFact` (the player stowed the listed goods in a container, optional required fact), `NPCPresence` talk openers (`NpcTalkOpener.played`) and its met fact (`NPCEntity.MetFact`, set when the NPC's dialogue really opens), `WorldFactTrigger` (player inside a box volume, optional hour window / fact / NPC gates), `DoorLatch._unlatchedFact`, `FactSeizure._doneFact` (`WorldFact_Smuggling_GoodsSeized`: Brossard's seizure ran), `FactStock._doneFact` (`WorldFact_Cook_LockpickStock_Added`: Aldo's lockpicks were stocked; `WorldFact_Storekeeper_WeaponStock_Added`: Conti's weapons were). `DialogueSystem` never sets one. Per-asset setters and readers: **Quest Explorer → Facts** (a fact with no setter, e.g. `WorldFact_QuarryPassageOpened`, shows there) | toll gates, `ArrivalSequence` (plays when unset), `NPCPresence._availableAfter` / `_talkOpeners`, memory conditions, quest parts, `FactRemovedObject`, `FactSeizure`, `FactStock`, `Ownership` / `RestrictedArea` legal windows (any Fact) |
| `RecipeFact` | `Recipe.Known.{recipeId}` | stored | `CookingUI` Experiment tab on first discovery, or using a `RecipeItemSO` → `WorldStateManager.SetRecipeKnown` (setter shown as the `RecipeSO` in Quest Explorer) | cooking Recipes tab, quest parts, memory conditions |
| `QuestFact` | `Quest.{questId}.{State\|StepN}` | computed | derived from the quest's parts | memory conditions, other quests, rewards |
| `SkillFact` | `Skill.{skillId}` | computed | `PlayerSkills.HasSkill` | memory conditions |
| `StatFact` | `Stat.Requirements(n)` | computed | `PlayerStats` thresholds | memory conditions |
| `HourWindowFact` | `Hour.{start}-{end}` (debug only) | computed | true while `GameClock.Active`'s hour is in [start, end) (wraps midnight, start == end = all day, no clock = false). Raises **no** change event: pull-only, use it in memory conditions / choice gates (re-evaluated on each dialogue open), **never** in quest parts, talk openers or `FactRemovedObject` | Vogel's `Mem_BarnGuard_NightPatrol` (unlock) and `_Greeting` / `_NightTalk` (invalidation = hidden while true), fact `HourWindowFact_Night_00_03` |
| `BareHandedFact` | `Player.BareHanded` (debug only) | computed | true while the player wears nothing in Armor / Helmet (work clothes count) and holds nothing in Weapon / Offhand (rings and necklace allowed); no player = false. Pull-only like `HourWindowFact`: memory / choice conditions only, **never** quest parts (V27) | arena fighters' fight / not-ready topics (`Data/Arena/BareHandedFact_Player`, `Scripts/World/Arena/CLAUDE.md`) |
| `ArenaRungReachedFact` | `Arena.Reached.{fight}` (debug only) | computed | true while every rung before `_fight` in `_ladder` is closed out: won **and its purse claimed** (`ArenaFightSO.purseFact`; none = paid) or its man dead unbeaten (first rung = always; spec-arena-silas-dialogue-pass). Pull-only like `HourWindowFact`: memory / choice conditions only, **never** quest parts (V27; V19 if no ladder / fight not in it) | Florian's sign-up and dead-man topics (`Data/Arena/ArenaRungReachedFact_<Fighter>`, `Scripts/World/Arena/CLAUDE.md`) |
| `NpcLacksItemFact` | `Npc.Lacks.{npc}.{item}` (debug only) | computed | true while `_npc`'s live inventory (the enabled `PersistentID` with that `NPCEntity`, `PersistentID.TryGetActive`) holds none of `_item` — pickpocketed, looted, not returned; false again once returned, false while the NPC isn't loaded. Raises **no** change event: pull-only, use it in quest **notes** and memory / choice conditions, **never** in quest progress parts or event-driven scene readers — `FactRemovedObject`, `FactSeizure`, `FactStock` (validator V27; no NPC / item → V19) | quest notes for pickpocket consequences (V26) |
| `HasItemFact` | `Player.Has.{item}.{count}` (debug / event only) | computed | true while the player carries `_count` of `_item` (bag + worn), **or** once any stored fact of `_orOnceTrue` is true (he handed it over: quest parts have no "or"). No player = the "or" part alone. Once read, `WorldStateManager` polls it and raises `OnFactChanged` when it turns, so quest parts and talk openers work. A step it completes stays reported for the session; the journal opens it again if the item is lost. **Never reward a step that uses it** (lose the item, reload, take it again = paid twice). V19 without an item or with a computed "or" fact | the quest item steps of `TitheBarnShortfall` (`HasItemFact_BrannsTally`, also closes Fabien's and Aldo's leads) and `CompanyPaper` (`HasItemFact_LadingSlips`) |
| `MealEatenFact` | `Meal.Eaten.{itemId}` (debug / event only) | computed | true once `_meal`'s (`PotionItemSO`) first-meal bonus is claimed (`IsMealBonusClaimed`); the first `ClaimMealBonus` raises `OnFactChanged` with this key. A food without a bonus never makes it true (`OnValidate` warning, validator V19). Quest Explorer setter: the meal | quest parts (`WorkersRation`), memory conditions |
| `CraftedFact` | `Crafted.{recipeId}` (debug / event only) | computed | true once `GetRecipeCraftCount(_recipe) > 0` (`_recipe` = a `RecipeFact`); `AddRecipeCraft` raises `OnFactChanged` with this key on the first craft (0 → 1). An Experiment cook matching the recipe counts. Quest Explorer setter: the `RecipeSO` | quest parts (`WorkersSandwich`), memory conditions |
| `ElapsedFact` | `Elapsed.{sourceKey}.{h}h` (debug only) | computed | true once `_source` (a **stored** fact) is true and `_hours` game hours (decimals) passed since it turned true — timed dialogue | `NPCPresence._talkOpeners` (Hobb: `ElapsedFact_Hobb_BelongingsRummaged_2h`), any memory / quest condition |
| `CountFact` | none (never stored) | computed | true while at least `_needed` of `_facts` are true (`CountFact_Favours_4`, `CountFact_FortWitnesses_2`; `CountFact_OsgarOnTheMissingGoods_1`: either of his two answers). It can't count another count (V19), and raises no event of its own | memory conditions, quest parts |
| `FactionMemberFact` / `FactionRankFact` / `FactionStandingFact` | `Faction.{factionId}.Member` / `.Rank{N}` / `.Standing.{A\|B}` (debug only) | computed | player's state with `_faction` (`WorldStateManager.Factions`): member now (any rank, Former = false) / held rank N ≥ `_minRank` (N = ladder depth, every branch counts) / **effective** standing (earned or derived Shunned) is one of `_standings`. `SetFact` refuses them; changed only by faction acts (`ChoiceOption.factionActs`, `PlayerRewardSO._factionActs`; Quest Explorer `[Faction act]` / `[Reward act]` setters). Every faction change raises `OnFactChanged` (key `Faction.{factionId}`), so they're **allowed** in quest parts and talk openers; key-filtered scene readers (`FactRemovedObject`, `FactSeizure`, `FactStock`) match it through `FactKeys.Matches`. Never as a faction-relation switch fact (recursion) | memory conditions, choice gates, quest parts, talk openers, shop topics, `RestrictedArea` / `Ownership` legal windows |

**Seen markers** (`Dialogue.Seen.{nodeId}` / `Dialogue.Seen.{nodeId}.{choiceIndex}`) also live in
`_worldFacts` so they are saved, but they are **not facts**: written only by
`WorldStateManager.MarkDialogueSeen` (from `DialogueSystem` when a topic / choice is picked), raise **no**
event, and must never be used as quest / memory conditions. UI-only (`DialogueUI` dimming).

**Knockout XP claims** (`Knockout.XpClaimed.{killedFactKey}`) too: written only by `WorldStateManager.RegisterKnockout`
(first player knockout of an NPC), read by `IsKnockoutClaimed`, no fact event, not a fact, not a kill.

**Meal bonus claims** (`Meal.BonusClaimed.{itemId}`) follow the same rule: saved in `_worldFacts`, written only by
`WorldStateManager.ClaimMealBonus` (first eat of a `PotionItemSO` with a permanent bonus), read by
`IsMealBonusClaimed`, not a fact. The first claim raises `OnFactChanged` with the `MealEatenFact` key (the computed fact that reads it). The max-HP part of the bonus is saved separately
(`PlayerSaveData.bonusMaxHealth`); stat bonuses are in the saved base stats.

**Daily rations** (`Ration.{nodeId}` → `DailyRationState { period, taken }`) are not facts either: kept in their own
`WorldStateManager` store (`GetDailyRationRemaining` / `TakeDailyRation`), saved as the optional `SaveData.dailyRations`
(null in older saves = every ration full), no event. Rules: `Scripts/World/DIALOGUE_SYSTEM.md` → Daily ration topic.

**Timed facts:** `WorldStateManager` records `GameClock.Now` when a stored fact turns false → true (`_factSetTimes`, saved
as `SaveData.factSetTimes`). Setting it true again keeps the first time; false clears it. No time (older save, set while no
clock ran) → counts as long elapsed. Evaluation is lazy (pull readers need nothing for sleep skips / loads). For
event-driven readers (`QuestEventsManager`, `QuestLogUI`, `NPCMemoryComponent`): an `ElapsedFact` evaluated while its delay
runs is remembered with its deadline, and `WorldStateManager.Update` raises `OnFactChanged` (key = the ElapsedFact's
`ToString()`) once when the clock passes it — so quest parts complete on time. Pending deadlines aren't saved: cleared on
restore, re-registered by the quest reseed. A computed source (Quest /
Skill / Stat / Elapsed) has no time → validator V18. Quest Explorer lists no readers for the source through an `ElapsedFact`.

Computed facts are never written to `WorldStateManager._worldFacts` and cannot be toggled (`SetFact` refuses a
`MealEatenFact` / `CraftedFact` / `NpcLacksItemFact` / `HasItemFact` / faction fact with a warning).
Never build a fact key by hand — always go through the typed `WorldStateManager` API.

---

## Reverse Links (facts hold no back-references)

- **KilledFact → entity:** the only link is `PersistentID._killedFact` on the scene object (usually a
  prefab-instance override). The fact itself only has a GUID. Find the entity with Quest Explorer, or
  right-click the `PersistentID` → **Show KilledFact in Quest Explorer**.
- **DialogueFact → NPC:** attributed by walking `NPCEntity.memories[] → effects.startdialog → nextNode /
  choices[].nextNode / confirmNextNode / denyNextNode`. A dialogue unreachable from any memory is
  "unattributed" (validator V4).
- `QuestFact._questState`: 0 IsStarted, 1 IsCompleted, 2 IsFailed, ≥3 = step index + 3. Removing or
  reordering quest steps shifts these — edit steps through Quest Explorer, which remaps them.

---

## `RegisterKill` vs `SetFact`

`RegisterKill(fact, entity, playerCredited)` records the kill **and** raises `OnEntityKilled` (rewards; kill XP only when `playerCredited` — `Game.AI.KillCredit`).
`SetFact(killedFact, true)` only records it — no XP, no rewards, no despawn (Quest Explorer's play-mode Toggle:
`Editor/QuestExplorer/CLAUDE.md` → Rules / Gotchas).

---

## Naming / Folders

| Fact | Name | Folder |
|---|---|---|
| DialogueFact | `DialogueFact_{NPC}_{Name}` | `Data/Facts/`, or the NPC's own `Data/NPCs/<Npc>/Facts/` / the quest folder (e.g. `TentMate/Facts/`, `Data/Quests/HiddenStash/`). `DialogueFact_blacksmith_smithing_recipe_given` (`BlackSmith/Facts/`) predates the naming rule |
| WorldFact | `WorldFact_{eventKey}` | `Data/Facts/` (some live in a per-NPC `Facts/` subfolder, e.g. `TentMate/Facts/`, or a quest folder) |
| Glossary met / found | `WorldFact_Met_{NpcFolder}` (eventKey `Met_{NpcFolder}`) / `WorldFact_Found_{Place}` (`Found_{Place}`, the entry name without `Glossary_`) | `Data/NPCs/<Npc>/Facts/` / `Data/Glossary/Facts/`; created by `Tools/Glossary/Refresh Glossary`, never by hand |
| RecipeFact | `RecipeFact_{RecipeOutput}` (`_recipeId` = same, never renamed) | `Data/Facts/` |
| QuestFact | `QuestFact_{QuestId}_{State}` (`Started` / `Completed` / `Failed` / `Step{i}`) | `Data/Facts/` |
| ElapsedFact | `ElapsedFact_{SourceName}_{N}h` (source name without its type prefix) | next to the source |
| NpcLacksItemFact | `NpcLacksItemFact_{Npc}_{Item}` (NPC folder name without `NPC_`, item asset name) | `Data/Facts/` |
| HasItemFact | `HasItemFact_{Item}` (item asset name without `Item_`) | `Data/Facts/` |
| CountFact | `CountFact_{What}_{N}` | `Data/Facts/` |
| Faction facts | `FactionMemberFact_{Faction}`, `FactionRankFact_{Faction}_{N}`, `FactionStandingFact_{Faction}_{Standings}` (e.g. `_Shunned`, `_FriendlyMember`) | `Data/Facts/Factions/` |
| KilledFact | `KilledFact_{GameObjectName}` | `Data/Enemies/{Scene}/Generic/` (`Game/World/Generate Missing KilledFacts`; `{Scene}` is the **active** scene: with `Core` active it writes `Data/Enemies/Core/`. Move the files (with `.meta`) to the region's folder, GUIDs kept) |

Some older facts live under `Data/Quests/{Quest}/` — location is not significant; the index finds
facts anywhere via the AssetDatabase.

One `KilledFact` per tracked entity: sharing one between entities (or baking one into a prefab) makes
every instance share a GUID (validator V5).

`DialogueFact_SideChosen` is read by the `FactionCatalog` (Company ↔ Free Workers exclusive) and set by nothing yet: the camp in the wild's quest will set it.
