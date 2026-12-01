---
title: 'Test sandbox scene (Play Scenario "Test Sandbox")'
type: 'feature'
created: '2026-12-01'
status: 'done'
baseline_commit: 'de282f2f'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-play-scenarios.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Testing shops, trainers, locks, pickpocketing, crafting or combat means playing StartingTown's story to reach them, with no gold or LP. The old `TestScene` runs without Core (no save, clock or beds) and is out of date.

**Approach:** A new region scene `Sandbox.unity`, loaded through Core by a fifth Play Scenario, **Test Sandbox**. The player starts with 1000 gold, 100 LP, lockpicks and potions, next to a merchant selling the whole catalog, a trainer for every skill and stat, test props for every interaction and a spider pen.

## Boundaries & Constraints

**Always:** Sandbox is a normal region scene: no directional light, no managers, `PlayerSpawnPoint`, baked NavMesh, `PersistentID` + its own `KilledFact` on every entity. It's in Build Settings (reachable only through the editor scenario). The starter kit runs once per new game: never during a save load. Dev code lives in `Game.DevTools` / `Game.Editor`. Dialogue text has no em-dashes.

**Ask First:** Changing StartingTown, Core, MainMenu or the old `TestScene`; deleting anything.

**Never:** No change to the real boot flow when the scenario isn't Test Sandbox. No sandbox NPC, fact or item referenced from game content. No spider respawning (dead bodies stay active now, so `EnemyRespawner` can't see a death; needs its own spec).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Test Sandbox Play | Any scenes open | Core boots, Sandbox loads instead of StartingTown, player at the spawn with 1000 g, 100 LP, 10 lockpicks, 5 health potions | N/A |
| Other scenarios | Open Scenes / Main Menu / Arrival / After Arrival | Unchanged | N/A |
| Sandbox not loadable | Scene missing from Build Settings | Warning, startup falls back to `_startupScene` | `GameLog.Warn` |
| Quickload / death restart | Save of the sandbox loaded | Save state restored, kit not added again | Kit skips while `SaveSystem.IsLoading` |
| No player | Sandbox opened without Core | Kit warns and does nothing | `GameLog.Warn` |
| Shop stock filter | Catalog with quest items, keys, gold | Those excluded; everything else stocked (arrows 50, lockpicks 20, other items 5) | Null entries skipped |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Core/PlayScenario.cs` -- scenario enum, `Saved` range check, pure mappings
- `Assets/_Game/Scripts/Core/SceneLoader.cs` -- `_startupScene`, `LoadStartupRegion`, `StartupAlreadyLoadedCoroutine`
- `Assets/_Game/Editor/PlayScenarios/PlayScenarioToolbar.cs` -- dropdown, menu items, start scene per scenario
- `Assets/_Game/Editor/NPCs/NpcShopEditor.cs` -- `SetStock(npc, item, count)` on the NPC's single scene instance
- `Assets/_Game/ScriptableObjects/Items/ItemSO.cs` -- `CanPlayerPart` (excludes quest items + keys), `GoldItemSO`
- `Assets/_Game/Scripts/Player/Progression/LearningPointSystem.cs` (`GiveLp`), `Scripts/Economy/GoldSystem.cs` (`Add`), `Scripts/Inventory/InventorySystem.cs` (`AddItems`)
- `Assets/_Game/Data/NPCs/TEACHING.md`, `DIALOGUE.md`, `MEMORIES.md`, `.claude/commands/NPC/shop-dialogue.md`, `teach-dialogue.md` -- authoring rules
- Prefabs: `Entities/Humanoids/NPC_base Variant`, `Entities/Monsters/Monster_DarknessSpider Variant`, `World/Containers/Base_Container`, `World/Doors/Simple door`, `World/Beds/Bed_WoodBed_01a`, `World/CookingStations/CookingStation_Fireplace`, `World/SmithingStations/SmithingStation_Anvil`

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Core/PlayScenario.cs` -- add `Sandbox = 4`; `StartupSceneFor(scenario)` ("Sandbox" or null), `ActiveStartupScene`; `OriginFor`/`ArrivalOverrideFor` give null/None -- single hand-off
- [x] `Assets/_Game/Scripts/Core/SceneLoader.cs` -- resolve the startup region once (scenario override when loadable, else warn + `_startupScene`) and use it everywhere `_startupScene` was used -- boot override
- [x] `Assets/_Game/Editor/PlayScenarios/PlayScenarioToolbar.cs` -- "Test Sandbox" entry (start scene Core) in dropdown + `Tools/Play Scenario/Test Sandbox`
- [x] `Assets/_Game/Scripts/Debug/SandboxStarterKit.cs` -- in `Start`: skip when `SaveSystem.Instance?.IsLoading`; find the Player tag; add gold, LP, item list (serialized) -- the kit
- [x] `Assets/_Game/Scripts/Debug/SandboxShopStock.cs` + `Assets/_Game/Editor/Sandbox/SandboxShopStockTool.cs` -- pure filter/count rule; menu `Tools/Sandbox/Restock Merchant` applying it via `NpcShopEditor.SetStock` -- rerunnable stock
- [x] `Assets/_Game/Data/NPCs/SandboxMerchant|SandboxTrainer|SandboxMark/` -- `NPC_*`, `KilledFact`, short dev `CLAUDE.md`, memories; merchant shop topic; trainer teach topic (5 skills at 25 g; +1 / +5 Strength, Dexterity, Endurance, Intelligence at 1 / 5 LP, 10 / 50 g); `Assets/_Game/Data/Enemies/Sandbox/` spider `KilledFact`s
- [x] `Assets/_Game/Scenes/Sandbox.unity` + Build Settings -- floor, NavMesh, spawn, kit, 3 NPCs (merchant purse 5000, mark purse 200 + `PickpocketPockets` light/heavy items), chests locked Beginner / Expert, unlocked container with food, locked door into a small room, bed, cooking fire, anvil, 6 spiders (1 + 2 + 3) in a pen 30 m away
- [x] `Assets/Tests/EditMode/PlayScenarioTests.cs`, `SandboxShopStockTests.cs` -- Sandbox mappings; stock filter rows of the matrix
- [x] `Scenes/CLAUDE.md`, `Scripts/Core/CLAUDE.md`, `Scripts/Debug/CLAUDE.md` -- scenario, Sandbox layout, kit, `EnemyRespawner` no longer working

**Acceptance Criteria:**
- Given Test Sandbox, when the player talks to the merchant, then the trade window lists every catalog item but quest items, keys and gold, and purchases work with the starting gold.
- Given Test Sandbox, when the player trains a skill or stat, then LP and gold drop and the skill / stat shows on the stats screen.
- Given Beginner Lockpicking learned, when the player picks the Beginner chest and the door, then both open; the Expert chest needs Expert.
- Given Beginner Pickpocket learned and sneaking, when the player robs the mark, then gold / items move to the player or the mark catches them.
- Given Test Sandbox, when the player sleeps, cooks, smiths with bought recipes and kills spiders, then each works as in StartingTown.

## Design Notes

The kit calls the player's components directly: a dev tool, like `EnemyRespawner`, so the event-channel rule is waived here. It runs in the region's `Start`, before `RegionLoaded`, so the new-game snapshot (death restart) already has it.

## Verification

**Commands:**
- `run_tests` EditMode -- expected: all pass incl. the two test classes
- `read_console` -- expected: no errors after compile and after a Test Sandbox Play

**Manual checks:**
- Play Test Sandbox and walk the acceptance criteria

## Suggested Review Order

**Boot override (scenario → Sandbox region)**

- Entry point: the startup region resolves the scenario override, falling back with one warning
  [`SceneLoader.cs:32`](../../Assets/_Game/Scripts/Core/SceneLoader.cs#L32)

- Both boot paths use the resolved name instead of `_startupScene`
  [`SceneLoader.cs:72`](../../Assets/_Game/Scripts/Core/SceneLoader.cs#L72)

- Pure mapping: only Sandbox overrides the region; null outside Play and in builds
  [`PlayScenario.cs:98`](../../Assets/_Game/Scripts/Core/PlayScenario.cs#L98)

- Saved-pref range check widened, else Sandbox would read back as Open Scenes
  [`PlayScenario.cs:63`](../../Assets/_Game/Scripts/Core/PlayScenario.cs#L63)

- Toolbar / menu entry; start scene Core like the arrival scenarios
  [`PlayScenarioToolbar.cs:89`](../../Assets/_Game/Editor/PlayScenarios/PlayScenarioToolbar.cs#L89)

**Starter kit**

- Given in the region's Start, skipped during save loads so quickload / death restart keep state
  [`SandboxStarterKit.cs:24`](../../Assets/_Game/Scripts/Debug/SandboxStarterKit.cs#L24)

**Merchant stock**

- Pure rule: catalog minus gold, quest items, keys; deduped, per-item overrides
  [`SandboxShopStock.cs:24`](../../Assets/_Game/Scripts/Debug/SandboxShopStock.cs#L24)

- Editor tool applies it via `NpcShopEditor.SetStock`, stops on any non-success
  [`SandboxShopStockTool.cs:33`](../../Assets/_Game/Editor/Sandbox/SandboxShopStockTool.cs#L33)

- Removes items no longer sold; scene restored in finally, never closed while dirty
  [`SandboxShopStockTool.cs:69`](../../Assets/_Game/Editor/Sandbox/SandboxShopStockTool.cs#L69)

**Scene and data (assets)**

- Layout, pen, NavMesh rebake rule, shared-save caveat
  [`Scenes/CLAUDE.md:45`](../../Assets/_Game/Scenes/CLAUDE.md#L45)

- Trainer choices: 5 skills, +1 / +5 on four stats; confirm loops back
  [`TeachChoice_SandboxTrainer_Train.asset`](../../Assets/_Game/Data/NPCs/SandboxTrainer/Teachings/Train/TeachChoice_SandboxTrainer_Train.asset)

**Peripherals**

- Scenario mapping cases for Sandbox
  [`PlayScenarioTests.cs:29`](../../Assets/Tests/EditMode/PlayScenarioTests.cs#L29)

- Stock filter rows of the I/O matrix
  [`SandboxShopStockTests.cs:42`](../../Assets/Tests/EditMode/SandboxShopStockTests.cs#L42)
