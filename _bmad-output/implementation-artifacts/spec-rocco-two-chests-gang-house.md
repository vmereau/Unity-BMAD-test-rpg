---
title: 'Rocco''s stash in two chests, and the gang house room around them'
type: 'feature'
created: '2026-12-30'
status: 'done'
baseline_commit: '8482f6e4b5465ba81c1b3bb826f002628bfd7e97'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Prefabs/World/GangHouse/CLAUDE.md', '{project-root}/Assets/_Game/Editor/World/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Rocco's one stash, still a grey graybox cube in the middle of the gang house floor, mixes food with the papers and keys other quests need. A quest where Fabien and the player rob Rocco cannot empty one without the other.

**Approach:** Split it into a food chest and a goods chest, each in an open corner along the lake wall that reads at a glance (a larder; a corner with ledgers), and give the ironbound chest by the camp door to Rocco.

## Boundaries & Constraints

**Always:**
- **Food chest** (new): 5 bread, 2 apples. **Goods chest** (today's `BrannsStash`): 25 gold, `Item_BrannsTally`, `Key_GangTunnel`, `Key_GangBasement`, silver plate. Both Rocco's, neither locked.
- `WorldFact_HiddenStash_Taken`: food from the food chest **or** gold from the goods chest. `WorldFact_GangStash_TallyTaken`: the tally, from the goods chest.
- **Third chest** (`GangHouseChest`): same place and contents, Beginner lock (was Expert, see Spec Change Log), now owned by Rocco, so taking from it is a theft.
- **Company seizure:** empties all three chests of Rocco's, still sparing the tally and the keys.
- Rocco keeps his spot and hours (06–18) and turns to face the lake wall: both chests are in his view.
- Open room, visible geometry only. The outside of the house, the basement and the tunnel do not change.

**Ask First:** any image or model generation with a cost; changing a dialogue, quest or voice asset; moving Rocco's spot.

**Never:** rewrite Fabien's dialogues (another session does); design the robbery quest; touch restricted areas or key holders other than the goods chest; commit, stash, reset or switch branches.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Take food | Bread or apple from the food chest | `HiddenStash_Taken` true; `TallyTaken` unchanged | N/A |
| Take gold | Gold from the goods chest | `HiddenStash_Taken` true | N/A |
| Take papers | Tally, a key or the plate only | Only the tally sets a fact (`TallyTaken`) | N/A |
| Seizure | Either Warden report fact turns true | Three chests emptied into `CompanyStrongbox`; tally and both keys stay in the goods chest | N/A |
| Theft by day | Player takes from either chest, Rocco at his spot | Rocco sees it and pursues | N/A |
| Save made before this change | Loads | Goods chest comes back as saved, old food included; food chest and third chest start with their full stock | Accepted: no tally or key is lost or doubled; some food or loot may be |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scenes/StartingTown.unity` -- `Quests/HiddenStashQuest` (Rocco, `Brann_DaySpot`, `BrannsStash`), `Camp/GangHouse/{Interior,Chests}`, `SmugglersTunnel/Seizure`
- `Assets/_Game/Art/Environment/Camp/models/gang house/Source~/build_gang_house.py` -- `great_room()` (crates, rope, shelves, third chest), `kit_goods()` (barrel); writes the FBX and `GangHouse.json`
- `Assets/_Game/Editor/World/ContainerPlacer.cs` -- `Place(...)`: the only way to place a chest
- `Assets/_Game/Editor/World/SiteInteriors.cs` -- hand-owned goods; adds only what is missing
- `Assets/_Game/Data/Quests/HiddenStash/KilledFact_HiddenStashChest.asset` -- today's save key, kept by the goods chest
- `Assets/Tests/EditMode/GangHousePrefabTests.cs`, `SiteInteriorsTests.cs` -- chest position, owned chests

## Tasks & Acceptance

**Execution:** (positions in the house's frame: x+ toward the hearth, z− toward the lake)
- [x] `build_gang_house.py` -- move the crates to x −1.75 and the barrel to x −1.0; drop the rope coil; add two wall shelves with their goods after `stores()`, so the random stream of everything else holds: ledgers, paper, scales over the goods corner (x −2.6), bread, basket, jars over the larder (x −0.3); own `GangHouseChest` to `StashOwner` -- the corners need drawn shelves
- [x] `GangHouse.fbx`, `GangHouse.json`, `GangHouse.prefab` -- rebuild with Blender in background, then `Build Gang House Prefab` -- generated
- [x] `StartingTown.unity` -- replace the `BrannsStash` cube with a `Container_Strongbox` of the same name and `KilledFact`, at (−2.6, 0, −2.52), tag "Strongbox"; its two `ContainerTakeFact`s keep their item lists -- goods chest
- [x] `StartingTown.unity` + `Data/Quests/HiddenStash/KilledFact_HiddenStashFoodChest.asset` -- new `BrannsFoodChest` (`Container_WorkerBox_A`) at (−0.1, 0, −2.49), tag "Food Box", `ContainerTakeFact` on bread and apple -- food chest
- [x] `StartingTown.unity` + `Data/NPCs/StashOwner/Facts/KilledFact_GangHouseChest.asset` -- own the third chest, tag "Chest" kept -- decided by the user; a container is named for what it is, never for its owner (`StolenBelongingsDataTests`)
- [x] `StartingTown.unity` -- rewire `Seizure`; turn Rocco and his spot to the lake wall; furnish; move or remove the goods that no longer match; rebake the NavMesh; validate save ids
- [x] `Assets/Tests/EditMode/` -- both chests clear, in Rocco's view, with the agreed contents, facts and seizure list
- [x] `GangHouse/CLAUDE.md`, `STARTING_TOWN.md`, `StashOwner/CLAUDE.md`, `HiddenStash.md`, `SmugglersTunnel.md`, `TitheBarnShortfall.md` -- describe the two chests

**Acceptance Criteria:**
- Given the player enters by the camp door, when they look at the lake wall, then the larder and the goods corner tell the two chests apart before any name tag shows.
- Given Play at 08:00 and at 20:00, when Rocco changes post, then he walks between his spot and the gang fire without getting stuck.
- Given food taken and the tally left, when the game is saved and loaded, then both chests and both facts come back as they were.
- Given the model is rebuilt, when its parts file is compared with HEAD, then only the main room's furniture, goods and third chest differ.

## Design Notes

**Which chest keeps the old identity:** the goods chest. The seizure and the tally fact point at it, and an old save then never doubles the tally or the keys. Its fact list keeps bread and apple, so old food still in it counts. The third chest changes save key (scene id → its own killed fact), so in an old save it comes back locked and full: anything the player had stored in it is lost. In an old save where the Company has already seized the goods, the food chest and the third chest are full, because the seizure never runs twice.

**Texts the split makes wrong or vague** (not edited here):
- *Wrong:* `Text_BeatenWorker_BarnTally_2`, "He keeps those slips in the chest in the gang house, with his bread" (and its recorded voice line).
- *Vague, still true:* `Text_BeatenWorker_StashHint_2` ("a chest in the gang house"), `Start_BeatenWorker_StashReported` and `_AldricDead`, `Text_Cook_ThiefSide`, `Text_Cook_Tally` ("his stash chest"), `Text_StashOwner_SmugglingAfter_Reported` ("My chest is light"), `Quest_HiddenStash` (description, hint entry), `Glossary_BeatenWorker`; and, all "Rocco's stash": `Choice_FarmReeve_Shortfall`, `Quest_TitheBarnShortfall`, `Item_BrannsTally`.

## Spec Change Log

- 2026-12-30, after the build: the third chest's lock goes from Expert to Beginner (`Skill_Begginer_Lockpicking`), so that it can be opened early in the game and
  serve as a bonus in the big robbery of Rocco. Valentin's decision, given in the Fabien design session and relayed here; same line in `EverythingRoccoOwns.md`.
- 2026-12-30: Rocco no longer stands inside with both chests in view; `spec-rocco-on-the-ramp-restricted-house.md` puts him on the ramp and makes the house off limits.

## Verification

**Commands:**
- EditMode tests (`run_tests`), by assembly -- expected: no new failure
- `quest_report` `audit` -- expected: no new issue on `HiddenStash`, `TitheBarnShortfall`, `SmugglersTunnel`

**Manual checks:**
- Play: each matrix row but the last, save / load, Rocco's walk both ways; captures from the camp door and Rocco's spot by day and night

## Suggested Review Order

**What each chest holds and triggers**

- Contents, owner, save keys, facts and seizure, stated as tests on the shipped scene.
  [`RoccoChestsDataTests.cs:58`](../../Assets/Tests/EditMode/RoccoChestsDataTests.cs#L58)

- The old `BrannsStash` identity stays on the goods chest, so saves never double tally or keys.
  [`StartingTown.unity:58699`](../../Assets/_Game/Scenes/StartingTown.unity#L58699)

- The Company's seizure now empties all three chests, sparing tally and keys.
  [`StartingTown.unity:21445`](../../Assets/_Game/Scenes/StartingTown.unity#L21445)

**The room around them**

- Two shelves say "food" and "papers" before any name tag shows.
  [`build_gang_house.py:1122`](../../Assets/_Game/Art/Environment/Camp/models/gang%20house/Source~/build_gang_house.py#L1122)

- The third chest gets Rocco as owner in the parts file too.
  [`build_gang_house.py:1088`](../../Assets/_Game/Art/Environment/Camp/models/gang%20house/Source~/build_gang_house.py#L1088)

**Supporting changes**

- Both chests stay clear of walls and furniture.
  [`GangHousePrefabTests.cs:109`](../../Assets/Tests/EditMode/GangHousePrefabTests.cs#L109)

- Placement facts for the next person moving anything here.
  [`STARTING_TOWN.md:45`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L45)
