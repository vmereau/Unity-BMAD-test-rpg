# CLAUDE.md — Assets/_Game/Scenes

> Loaded when Claude accesses files in this folder. Covers the boot flow, `Core.unity` managers, the active scene,
> the MCP scene-loading quirk and a StartingTown overview (site details live in `STARTING_TOWN.md`).

---

## Topic files

| File | Read when |
|------|-----------|
| `STARTING_TOWN.md` | Before placing, moving or wiring anything in StartingTown (per-site layout facts, hand-owned roots, constraints) |
| `../Editor/World/CLAUDE.md` | Before running any Area 1 tool (`Tools/World/...`): terrain, Camp Edge, Sites, hand edits, grading, one-shot authoring, rebake |

---

## Boot flow (MainMenu → Core)

Build order: `MainMenu` (0), `Core` (1), `StartingTown` (2), `Sandbox` (3, test region, reached only through the Test Sandbox scenario). `MainMenu.unity` holds only a camera (solid near-black,
culling mask Nothing), an `EventSystem` (`InputSystemUIInputModule`) and `MainMenuCanvas` (`MainMenuUI`: `KeyArt`
(`Art/UI/MainMenu/MainMenu_KeyArt.png`, envelope 16:9) + `KeyArtScrim`, `MainButtons` (bare words), `Column` (slate:
`SaveSlotList`, `OptionsUI`, `BackButton`), `OriginPick` (`OriginPickUI`, inactive until New Game), `ConfirmDialog`), all
built by `Tools/UI/Build Slate Menus`. The key art is a placeholder capture of vista V6 (`Tools/UI/Capture Main Menu Key
Art`, `Editor/UI/MainMenuKeyArtCapture`, opens Core + StartingTown); a repaint replaces the PNG in place.

- New Game opens the origin pick; Begin = `GameSession.SetOrigin(id)` + `LoadScene(Core, Single)`, so `SceneLoader` loads
  the startup region as before.
- Continue / Load Game set `GameSession.RequestLoad(slot)` first: `SceneLoader.Awake` sees it and skips the startup region,
  `SaveSystem.Start` takes it and loads the save's region directly (an unreadable file falls back to the New Game boot
  plus a toast).
- **Pressing Play with `Core` open skips the menu** (no request = today's flow, default origin Wretch).
- The origin is applied by `SaveSystem.HandleRegionLoaded` on the startup (new-game) region, before the new-game snapshot
  (spec-player-origins).
- The way back is the death screen's Quit to main menu: `MainMenuReturn.Go` destroys the two `DontDestroyOnLoad`
  managers and resets the session statics before loading `MainMenu` (`Scripts/UI/Screens/CLAUDE.md` → Back to the main menu).

**Editor play scenarios (spec-play-scenarios):** a `Game/Play Scenario` dropdown on the main toolbar (and `Tools/Play
Scenario/...`; `Editor/PlayScenarios/PlayScenarioToolbar`) picks what Play starts, saved per machine in EditorPrefs:

- **Open Scenes** (default: no start scene, the scene's `ArrivalSequence._devStart` applies)
- **Main Menu** (`playModeStartScene` = MainMenu, mountain pass then arrival forced to play)
- **Mountain Pass (Wretch)** (start scene Core, origin Wretch: the same start as a new game, without the menu and the origin pick)
- **Arrival (Wretch)** / **After Arrival (Wretch)** (start scene Core, origin Wretch, the pass skipped, arrival forced to play / `SkipAll`)
- **Test Sandbox** (start scene Core; `SceneLoader.StartupScene` loads `Sandbox` instead of `_startupScene` through
  `PlayScenarios.ActiveStartupScene`, falling back with a warning when Sandbox isn't in the build settings)

`playModeStartScene` isn't persisted, so it's reapplied on every editor load. The game reads the choice through
`Game.Core.PlayScenarios` (editor Play only; builds = Open Scenes).

### Sandbox.unity (spec-test-sandbox-scene)

Flat test region (80 m ground cube, its own `NavMeshSurface` on `Environment` collecting all objects, data
`Sandbox/NavMesh-Sandbox.asset`). **Rebake with Sandbox open alone**: with StartingTown also open the bake swallows its
terrain (a 6 MB asset with paths across both). Not story content: no game asset references its NPCs or facts. Open it
only through the Test Sandbox scenario: with Open Scenes and Core + Sandbox open by hand, Core still loads StartingTown
beside it. Layout around the spawn (0, 0):

| Root | Holds |
|------|-------|
| `Environment` | `Ground`, `PlayerSpawnPoint`, `LockedRoom` at (0, −12): `Door_BeginnerLock` + `Bed` inside |
| `NPCs` | `SandboxMerchant` (−4, 6; whole catalog via `Tools/Sandbox/Restock Merchant`, purse 5000), `SandboxTrainer` (4, 6; every skill, +1 / +5 stats), `SandboxMark` (0, 14; faces away, purse 200 + `PickpocketPockets`), `SandboxFighter` (6, 10; faces the spawn, fists, two health potions, fighter tier set by `Tools/Combat/Dev/Sandbox Fighter/<tier>`) |
| `Props` | x = −10: `Crate_Supplies` (food + ingots), `Chest_BeginnerLock`, `Chest_ExpertLock`; x = 10: `CookingStation_Fireplace`, `SmithingStation_Anvil` |
| `Enemies` | `Spider_1..6` (1 + 2 + 3) inside `Environment/SpiderPen` (x −18..18, z 25..39, 1.5 m walls, 4 m gate facing the spawn), `KilledFact_Sandbox_Spider_N` in `Data/Enemies/Sandbox/` |
| `SandboxStarterKit` | `Game.DevTools.SandboxStarterKit`: 1000 gold, 100 LP, 10 lockpicks, 5 health potions on a new game |

Sandbox saves use the normal slots (a quicksave there overwrites the real one). No spider respawn: restart Play.

---

## Core.unity Manager GameObjects

Manager GameObjects in `Core.unity`:
`WorldStateManager`, `GameEventBus`, `SaveSystem`, `SceneLoader`, `GameClock`, `DayNightController`, `AudioManager`,
`VfxManager`, `StealthDebugOverlay`

| GO | Status |
|----|--------|
| `WorldStateManager` | Scripted — `Game.Core.State.WorldStateManager` |
| `SceneLoader` | Scripted — `Game.Core.SceneLoader` |
| `SaveSystem` | Scripted — `Game.Core.SaveSystem` (refs wired to the Player instance's components and `UICanvas/ConfirmDialog`; see `Scripts/Core/Save/CLAUDE.md`) |
| `GameClock` | Scripted — `Game.Core.GameClock` (world time; `TimeConfig`, `OnHourChanged`, `OnTimeSkipped`). Referenced by `SaveSystem` and the Player instance's `SleepSystem` / `StatusEffectHost` (scene overrides — `Player.prefab` itself has no clock, so beds refuse with a warning in scenes without one, e.g. `TestScene`) |
| `DayNightController` | Scripted — `Game.Core.DayNightController` (`GameClock`, `DayNightConfig`, children `Sun` / `Moon` directional lights). **Region scenes must not contain a directional light** — the sun lives here (StartingTown's was removed). `TestScene` keeps its own (it runs without Core) |
| `AudioManager` | Scripted — `MusicPlayer` + `AudioSource` (Output = `MainMixer/Music`), `SfxPlayer` (pooled one-shots), `NpcVoicePlayer` (what NPCs say), `AudioMixerVolumes`; see `Scripts/Audio/CLAUDE.md` |
| `VfxManager` | Scripted — `Game.Combat.HitEffectPlayer` (pooled combat hit effects: `OnHitEffectRequested`, `Data/VFX/HitEffectSet`); pools are its children at runtime. See `Scripts/Combat/CLAUDE.md` → Hit effects |
| `StealthDebugOverlay` | Scripted — `Game.DevTools.StealthDebugOverlay` (F3 overlay); child `StealthDebugCanvas` (Screen Space Overlay canvas, sort order 500, `Summary` text) is its `_canvas`; see `Scripts/Stealth/CLAUDE.md` |
| `GameEventBus` | Empty stub |

**Active scene / `RenderSettings`:** no code calls `SetActiveScene`, so in a build Core stays active and its Lighting
settings (skybox: built-in Default-Skybox) apply; in the editor the active scene is whichever you made active (often
StartingTown, skybox `SkyboxLite`). Lighting set in a region's Lighting window is therefore editor-only — tune the
look through `DayNightConfig` / Core instead.

`Core.unity` also contains a `Player.prefab` instance — the `PlayerStats` / `PlayerSkills` references in
the scene YAML are that instance's components, not separate scene components.

---

## MCP Tool Quirk — Scene Loading

**`manage_scene(action="load")`** only resolves scene names at `Assets/{name}.unity`. It **cannot** load scenes in
sub-folders (e.g. `Assets/_Game/Scenes/Core.unity`). Edit `.unity` files directly for sub-folder scenes, then call
`refresh_unity`.

---

## StartingTown = Altenau Camp (Area 1 graybox)

> **Read `STARTING_TOWN.md` before placing or moving anything in StartingTown; read `Editor/World/CLAUDE.md` before
> running an Area 1 tool.** Tool-built roots under `Area1_Blockout` are replaced on every run.

The scene keeps the name `StartingTown` (`SceneLoader`, `GameConstants`, save data use it) but is the Company Encampment.
New props sit under `Camp/<Zone>`. Design source: `docs/World/Areas/area-001-company-encampment.md`.

**Post-processing layers** (spec-in-engine-look-foundation; ART_DIRECTION → In-Engine Look):

| Layer | Where | Priority | Holds |
|-------|-------|----------|-------|
| Base | `PC_RPAsset` → `Assets/Settings/SampleSceneProfile` (every scene, menu included) | — | Screen effects: Neutral tonemapping, bloom 0.25, vignette 0.2, film grain and chromatic aberration 0 |
| Region | `Environment/Global Lighting` → `Data/Look/Look_StartingTown` | 0 | The region grade: saturation −22, contrast +12, split toning (cold shadows, warm highlights) |
| Interior | `Environment/LookVolumes/<Place>` (local, trigger boxes on Default, blend ~1.2 m) → `Data/Look/Look_<Place>` | 1 | Hand-set Post Exposure + grade. `WarehouseCellar`: three boxes (cellar, passage, side room), exposure −1, saturation −10, warm filter. `WolfDen`: two boxes (passage, chamber), exposure −0.4, contrast 5: its materials take no sky light, so without a torch it is black anyway. `CampInteriors/*`: the camp's furnished buildings, one shared `Look_CampInterior` (exposure +1.0, contrast 9, blend 3 m), weight driven by the hour (`InteriorDaylight`) |
| Parry pulse | Core, on the Player | 10 | `Data/VFX/ParryPulseProfile` |
| Greyscale check | `Tools/Rendering/Greyscale Check` (editor, never saved) | 100 | Saturation −100, for the readability check |

Grading runs in HDR mode. **Overrides replace, they don't add:** inside the cellar its saturation −10 / contrast 15 win
over the region's −22 / 12 (approved on sight — the cellar keeps more colour so lantern light stays warm); write an
interior's full values, not a delta. Local Volumes are judged from the **camera** position (`m_VolumeTrigger` unset on
the Player camera), so the blend shows where the camera crosses the boxes, not the player. A new dark interior gets its own local Volume under `Environment/LookVolumes` (hand-owned —
never under `Area1_Blockout`); ambient light is global, so exposure is the only thing that darkens it. Fog is not a
Volume: it comes from `DayNightController` (`Scripts/Core/Time/CLAUDE.md`).

### Scene hierarchy (top level)

| Root | Holds |
|------|-------|
| `Environment` | `Water_Volume`, `Global Lighting`, `PlayerSpawnPoint`, `Harvestables`, `Rocks/{NorthShore, WarehouseShore, EastBank}` (the hand-placed `SM_Rock*`) |
| `Camp/<Zone>` | Hand-placed camp dressing: `CompanyHouse`, `CompanyYard`, `Forge`, `CanteenYard`, `WallRun`, `Quayside`, `Lakeside`, `WorkerBeds`, `Canteen`, `GuardPost` |
| `Outskirts/<Zone>` | Dressing outside the palisade: `EastPaddock`, `EastBarricade`, `SouthWestCamp` |
| `NPCs/{Company, Workers, Gang}` | Every camp NPC instance (`Cook_LockpickStock` sits beside the Cook) |
| `Enemies` | `CaveSpiders`, `WildsMarkers`, `Bandit` |
| `Quests` | `HiddenStashQuest`, `SealedPassage`, `TitheBarnShortfall`, `WarehouseInventory`, `CompanyTrust`, `WorkSiteManagers` |

**Kept at the top level on purpose** (tools find them there, don't fold them away): `Terrain_StartingArea`,
`Area1_Blockout`, `Decor` (`/Decor/SM_cartB_a1`), `ArrivalSequence`, `SmugglersTunnel`, `RestrictedAreas`,
`NpcRoutineSpots`, `NpcPatrolRoutes`, `TollGates`, `CookingStation_Fireplace`, and every `SM_Barricade_*` (Sites and
`Place Area 1 Gang House` scan the scene's top level for them). Moving an NPC means updating the absolute paths in
`CookhouseBuilder` (`/NPCs/Workers/Cook`, `/NPCs/Workers/KitchenHand`) and `GuardPostBuilder` (`/NPCs/Company/DockGuard`).
Relative `GameObject.Find("Parent/Child")` paths (e.g. `WorkSiteManagers/QuarryWorker`) still resolve under a folder.

| Zone | Where (x, z) | Notes |
|------|--------------|-------|
| `CompanyHouse` | Outcrop y≈10, (0..30, −33..−45) | Hall + flags; `House` (lockable, door faces the camp) is the Warden's office; ramp on the north side |
| Company yard | South of the inner fence | Chests, Storekeeper's table; the store building and Rainer's forge are in the Timberworks; muster ground, tailor's house, convoy shed: `STARTING_TOWN.md` → Company yard |
| `Area1_Blockout/CampSquare` | Stage (−1.7, 24), inner gate (0, 9), wall towards the East Court x≈9 | Hand-owned instance of the generated `Prefabs/World/CampSquare/CampSquare.prefab` in movable pieces: stage, flags, inner gate with a guard's corner, log wall and goods (that folder's `CLAUDE.md`). The tall inner palisade is in `CampEdge`. The Warden stands just inside the gate by day, at (−3, 12) |
| `Area1_Blockout/TentCamp/Canteen` | (−15.75, 20) | The cookhouse (kitchen + restricted store), cook porch with `CookingStation_Fireplace`, mess shelter and back alley: an instance of the generated `Prefabs/World/Cookhouse/Cookhouse.prefab` plus `Dressing`, placed by `Tools/World/Place Area 1 Canteen` (that folder's `CLAUDE.md`); see `STARTING_TOWN.md` → Canteen. `Camp/Canteen` is now empty |
| `Area1_Blockout/TentCamp`, `CampCentre` | Worker half, (−25..40, 10..48) | Hand-owned timber housing; `CampCentre` holds only the warehouse's flag; see `STARTING_TOWN.md` → Worker settlement and Home yard |
| `Area1_Blockout/CampEdge` | Ring at about 50 m | Graybox palisade from `Tools/World/Build Area 1 Camp Edge`; see `STARTING_TOWN.md` → Camp edge |
| `Area1_Blockout/Quarry` | Cleft at (255, −125) | Site roots from `Tools/World/Build Area 1 Sites`; see `STARTING_TOWN.md` → Quarry and Ruins 2 |
| `Area1_Blockout/Fort`, `RampGate`, `CampEdge/RampRail` | Fort hill, (0..50, −31..−71) | Same tool; see `STARTING_TOWN.md` → Fort hill |
| `Area1_Blockout/Docks`, `BridgeRails`, `Barricades`, `HuntersFire` | Camp side | Same tool; see `STARTING_TOWN.md` → Camp sites |
| `Area1_Blockout/FightPit` | Lake side | Hand-owned; `Ring` is the generated pit in movable pieces (`Prefabs/World/FightPit/CLAUDE.md`); see `STARTING_TOWN.md` → Lakeside |
| `Area1_Blockout/GangHouse`, `GangDock`, `WildernessGate`, `CampEdge/gang-fence`, `CampEdge/ShoreRail` | Lake side | Same tools; the gang house (with its basement and the smuggling tunnel to the warehouse cellar) and the wilderness gate are instances of generated prefabs (`Prefabs/World/GangHouse/CLAUDE.md`); see `STARTING_TOWN.md` → Lakeside |
| `Area1_Blockout/Warehouse`, `DockGate`, `CompoundGate`, `StagingYard`, `GuardPost`, `WorkGangTents`, `Latrine`, `TimberYard`, `WorkshopYard`, `Garrison`, `Walkways` | Camp interior | Same tool; see `STARTING_TOWN.md` → Camp interior, Company compound, Stoneworks, Timberworks, Garrison quarter |
| `Area1_Blockout/Farm` | Plain south of the fort hill, (−48..44, −50..−148) | Same tool; see `STARTING_TOWN.md` → Farm |
| `Area1_Blockout/Ruins`, `QuarryDressing`, `Ruins2Dressing`, `WoodCamp`, `HuntingCamp`, `Cave`, `Wilds` | Remote | Same tool; see `STARTING_TOWN.md` → Remote sites |
| `RestrictedAreas` | Scene root (hand-owned) | `RA_Warehouse` / `RA_WarehouseCellar` / `RA_Docks` / `RA_CookhouseStore` volumes; guard waypoints under `NpcPatrolRoutes/<NPC>`, routine spots under `NpcRoutineSpots`. Keep all three out of `Area1_Blockout`; see `STARTING_TOWN.md` → Restricted areas |

Other hand-owned scene objects (no tool touches them): `Quests/WorkSiteManagers`, `Quests/SealedPassage`,
`Quests/HiddenStashQuest`, `ArrivalSequence`, `CompanyTrust`, `WarehouseInventory` — see `STARTING_TOWN.md`.

Enemies live outside the basin: spiders in and at the mouth of the cave in the quarry road wilds' scarp (mouth (120, −112)),
placeholder capsules under `Enemies/WildsMarkers`, bandit patrol around (−110, 30). They aren't tool-owned: a Sites run leaves them alone, and moving a site doesn't move them.
