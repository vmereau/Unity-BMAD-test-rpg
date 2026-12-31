# CLAUDE.md — Assets/_Game/Scripts/World

> Loaded when Claude accesses files in this folder. Interaction, dialogue, containers,
> and world-entity persistence. Namespace: `Game.World`.

---

## What's here

| File | Role |
|------|------|
| `IInteractable` | Contract for anything the player can interact with (`CanInteract`, `Interact()`); implementers under Rules |
| `EntityPresence` | Base `IInteractable` for every entity (namespace `Game.World`, file `Scripts/AI/EntityPresence.cs`) → `Scripts/AI/CLAUDE.md` |
| `InteractionSystem` | Player-side raycast: reach, occlusion, focus / highlight, theft hook, `Interact()` dispatch → `INTERACTION.md` |
| `InteractionFocus` | **Static, pure.** Focus-change detection, verb/name, `IsAlive`, layer bits, outline/crosshair colour → `INTERACTION.md` |
| `InteractionHighlight` | **Opt-in** outline on an interactable root (`Outline` rendering-layer bit) → `INTERACTION.md` |
| `SignNames` | On the scene root `CampMarks`: the name of the painted mark, signpost board or trade sign under the crosshair, one world-space label kept the same size on screen; no prompt, not an `IInteractable`. Off with Focus names, a free cursor or a Default-layer collider between; drawn over everything otherwise. Range and aim: `InteractionConfigSO.signNameRange` / `signAimRadius`. Pure pick: `LookedAt` |
| `InteractableObject` | Generic scene interactable. |
| `Ownership` | Owner marker on pickups / harvestables / containers / doors; `IsIllegal` drives theft (optional legal-while / legal-until facts) → `INTERACTION.md` |
| `StolenGoodsTracker` | On `Player.prefab`; records each theft's goods in `StolenGoodsLedger` → `INTERACTION.md` |
| `TheftIds` | **Static.** The one theft incident counter (`InteractionSystem`, `PlayerPickpocket`) → `INTERACTION.md` |
| `PickpocketRules` / `PickpocketPockets` / `PickpocketGate` | Pickpocketing: pure rules, an NPC's reachable pockets (purse + marked items), the static tier / config gate → `INTERACTION.md` → Pickpocketing |
| `RestrictedArea` / `RestrictedAreaRules` | Trespass zones (box shapes, owners, hours, warnings) + pure rules → `INTERACTION.md` |
| `Harvestable` | Fixed world resource on layer Harvestable (9), never regrows → `INTERACTION.md` |
| `ContainerSystem` / `ContainerInteractable` | Lootable container state + its interactable surface. Reads lock data from a sibling `Lockable` (optional). `ContainerSystem` calls `NotifyOpened()` once the window is open (past the lock gate) → `Opened` event. Optional `_takeOnly`: the window opens take-only, like corpse loot (no put) |
| `DoorInteractable` / `DoorSystem` | Re-closeable door + player-side locked-door resolver → `INTERACTION.md`, Locks below |
| `ClockDoors` | Doors that open and shut by the clock, used by nobody (the tithe barn's cart doors); wait for anyone in the way → `INTERACTION.md` |
| `DoorLatch` | Inner-face latch that unlocks + opens a locked door with no skill / key / pick → `INTERACTION.md` |
| `Lockable` | Lock-data holder shared by doors and containers; absence = never locked → `INTERACTION.md`, Locks below |
| `DoorNavLink` / `NpcDoorUser` / `DoorNavRules` / `DoorNavAreas` | NPC door use: doorway link + key-gated areas, the NPC-side crossing, pure rules, area registry → `INTERACTION.md` → NPCs and doors |
| `LockpickRules` | **Static, pure.** Key / skill / lockpick evaluation + failure toast text → `INTERACTION.md` |
| `Bed` / `SleepSystem` / `SleepRules` | Bed prompt (player + NPC beds), player sleep flow, pure hour-picker math → `INTERACTION.md` |
| `Seat` | Sit prompt (player + NPC routine Sit), one per place; player side `Scripts/Player/PlayerSeating` → `INTERACTION.md` → Seats |
| `Ladders/Ladder` / `LadderClimb` / `LadderRules` / `NpcLadderUser` | Ladders the player climbs and NPCs path over → `Ladders/CLAUDE.md` |
| `DialogueSystem` | Drives NPC dialogue flow: forced lines / topics, choices, give-item, close requests → `DIALOGUE_SYSTEM.md` |
| `ChoiceItemRules` | **Static, pure.** `Locate` a choice's required item in bag or equipment → `DIALOGUE_SYSTEM.md` |
| `TopicUnlockEvaluator` | **Static, pure.** Evaluates memory unlock/invalidation by querying `WorldStateManager` world facts. No instance state. |
| `WorldFactTrigger` / `WorldFactTriggerRules` | Sets a WorldFact once when the player stands in a box (optional fact / hour / NPC gates) → `FACT_OBJECTS.md` |
| `FactRemovedObject` / `FactRemovedObjectRules` | Hides a target (e.g. an NPC leaving) while a fact (or any of several) is true → `FACT_OBJECTS.md` |
| `FactSeizure` / `FactSeizureRules` | Once a fact is true, moves containers' unspared items and NPC purses into a destination, once (done fact) → `FACT_OBJECTS.md` |
| `FactStock` / `FactStockRules` | Once a fact is true, adds authored items to an inventory (NPC trade stock), once (done fact) → `FACT_OBJECTS.md` |
| `ContainerLid` | Turns a chest's lid open while its window is open: sibling `ContainerInteractable.Opened`, shut once the cursor is locked again. Pure `Step`; stateless |
| `ContainerTakeFact` | Sets a WorldFact on the first take of an allowlisted item from its container → `FACT_OBJECTS.md` |
| `ContainerOpenFact` | Sets a WorldFact the first time the player opens its container → `FACT_OBJECTS.md` |
| `ContainerPutFact` | Sets a WorldFact once the player has put the listed goods into its container (optional required fact) → `FACT_OBJECTS.md` |
| `ReadableObject` | Something to read (a ledger): opens the dialogue window with no speaker, on the first page whose facts are true → `FACT_OBJECTS.md` |
| `WorkShift` | Hours of work the player lends an NPC: fade, sound, clock skip, fact, closing topic → `FACT_OBJECTS.md` |
| `WaterBob` | Rocks a floating thing's model a little; its collider stays put |
| `ClockNightLight` | Fades a light + glow quads by night level from `GameClock.Active` → `FACT_OBJECTS.md` |
| `BuriedLight` | An always-on lamp under the ground, out while the camera is above its rooms → `FACT_OBJECTS.md` |
| `InteriorDaylight` | Day spots and look volume of a furnished building, by hour and camera distance → `FACT_OBJECTS.md` |
| `Wildlife/BirdFlock` / `BirdFlightRules` | Birds that perch, scatter and circle; scenery only → `FACT_OBJECTS.md` |
| `SiteShadowBudget` | Shadows only for the nearest lamps, up to what the shadow atlas holds; one per region → `FACT_OBJECTS.md` |
| `WalkUp` / `WalkUpConfigSO` | Plain walk to a ladder, door or seat, and its tuning; moved by `Player/PlayerWalkUp` → `INTERACTION.md` → Doors |
| `DoorSwing` / `IDoorOpener` | **`DoorSwing` pure.** Which way a leaf turns and where the hand pushes; who walks up to it → `INTERACTION.md` |
| `PersistentID` | Marks an entity as permanently tracked by `WorldStateManager` → Persistence below |
| `SaveableObject` | Save participant (`ISaveable`) for world objects → Persistence below |
| `Arena/ArenaMatch` / `ArenaRules` | Arena fights at the fight pit (sign-up, challenge, solo fist fight, win / loss / forfeit) → `Arena/CLAUDE.md` |
| `Crowd/CrowdGathering` / `CrowdRules` / `BrawlCrowd` | Fight crowds: the shared spectator core and the brawl crowd that rings any player brawl → `Crowd/CLAUDE.md` |
| `Story/ArrivalSequence` / `ArrivalSequenceRules` | event-001 arrival escort + hut briefing → `Story/CLAUDE.md` |

---

## Topic files

| File | Read when |
|------|-----------|
| `INTERACTION.md` | Touching interaction focus / reach / occlusion / highlight, ownership & theft, stolen goods, restricted areas, harvestables, doors / latches / locks, beds & sleep |
| `DIALOGUE_SYSTEM.md` | Touching `DialogueSystem` / `ChoiceItemRules`, or anything that opens or closes NPC dialogue |
| `FACT_OBJECTS.md` | Touching `WorldFactTrigger`, `FactRemovedObject`, `FactSeizure`, `FactStock`, `ContainerTakeFact`, `ContainerOpenFact` or `ClockNightLight` |

---

## Rules

- New interactables implement `IInteractable` and are discovered by `InteractionSystem`'s raycast — no manual
  registration. Implemented by `InteractableObject`, `ContainerInteractable`, `ItemPickup`, `Harvestable`,
  `CookingStation` (`Scripts/Crafting/`), `EntityPresence` (and its subclass `NPCPresence`; corpse loot: `Scripts/AI/CLAUDE.md` →
  EntityPresence loot; dialogue subclass: `Scripts/AI/NPC/CLAUDE.md` → NPCPresence).
- **Outline is opt-in:** add `InteractionHighlight` to an interactable root; list only the meshes to outline (e.g. a
  door handle); no component = prompt-only. Every world item pickup carries one. The outline layer bit comes from
  `InteractionConfig.outlineRenderingLayer` and must match `InteractionOutlineFeature.outlineLayer` on `PC_Renderer`
  (both = `Outline`, bit 2) — see `Scripts/Rendering/CLAUDE.md`.
- Persistence facts are read/written only through `WorldStateManager` → see `Scripts/Core/CLAUDE.md`.

---

## Locks

- **Lock pattern:** `Lockable` is the data; a locked interactable routes a `GameEventSO` to a player-side system that
  owns `PlayerSkills` (`DoorInteractable`→`DoorSystem`, `ContainerInteractable`→`ContainerSystem`) for the skill
  check. Never read `PlayerSkills` directly from an interactable — keep the cross-system touch in the player-side
  resolver (the `Interact()` signature stays parameterless).
- **Lockpick gate (both resolvers):** any locked request needs the skill **and** ≥1 `_lockpickItem`
  (`Item_Lockpick`) in `_playerInventory` (`LockpickRules`). Failure → `OnLockpickFailed` (`GameEventSO_String`,
  message shown verbatim by `NotificationToastUI`), nothing consumed. Success → `InventorySystem.TryConsume` one
  lockpick **before** `Unlock()`, then `OnLockUnlocked`. A picked lock stays unlocked (no further cost). **Key:** a
  `Lockable._keyItem` travels in the open request (`keyItem`); if the player holds it, `LockpickResult.Key` wins over
  skill + pick: unlock with nothing consumed and no skill needed. `_isKeyOnly` leaves the key as the only way.

---

## Persistence and save ids

- **Every world enemy, NPC and owned container MUST have a `PersistentID` with a `KilledFact` assigned** — otherwise
  death/looted state won't persist across save/scene reload. Plain (unowned) containers don't: they use a
  scene-instance `SaveableObject._saveId` (below).
- `PersistentID` also keeps a static registry of enabled **NPC** instances by `NPCEntity` (`TryGetActive`, enable
  order, the next takes over when the first goes; monsters not registered; reset on `SubsystemRegistration`), read by
  the computed `NpcLacksItemFact` (`Data/Facts/CLAUDE.md`).
- `PersistentID`: on `Awake` deactivates silently if its `KilledFact` is already set. Call
  `RegisterDeath(playerCredited)` before death effects (credit = `Game.AI.KillCredit`, resolved by `EntityHealth`).
- `SaveableObject` captures / restores whichever siblings exist (`InventorySystem`, `GoldSystem`, `Lockable`,
  `DoorInteractable`, `EntityHealth`). Killed entity with saved loot → restored as a ragdoll corpse; empty → stays
  hidden. Alive entities restore inventory / gold only (they reset to spawn); an NPC fighting the player at save time is
  put back by the fight record instead (`Scripts/Core/Save/CLAUDE.md`).
- **Every container, door, harvestable and scene-authored `ItemPickup` needs a `SaveableObject`** (otherwise its
  state isn't saved, and an authored pickup is captured as a runtime drop and duplicates on load). Entities get it
  from `Entity_base.prefab` and use their `PersistentID` `KilledFact` GUID as key — no `_saveId`; so does any object
  with a `PersistentID` (owned containers such as `BrannsStash` / `HobbsBox`: `SaveableObject.SaveKey` prefers the
  fact's GUID, and the validator skips `_saveId` for them). Everything else needs a **scene-instance** `_saveId`
  (never set it on a prefab asset — every instance would share it): run `Tools/Save/Validate Save IDs` after adding /
  duplicating objects (assigns missing IDs, reports duplicates; also runs report-only on scene save).
- `ItemPickup.Interact()` marks a saveable pickup consumed (`SaveSystem.MarkConsumed`) so it isn't respawned on load;
  runtime drops (no `SaveableObject`) are saved as `{itemId, position, rotation}`.
