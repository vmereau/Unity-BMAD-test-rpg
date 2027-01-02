# CLAUDE.md — Assets/_Game/Editor/World

> Loaded when Claude accesses files in this folder. Covers the Area 1 (StartingTown) build tools under `Tools/World/...`:
> valley terrain, Camp Edge, Sites, hand edits, grading, one-shot authoring commands, run order, root ownership,
> NavMesh rebake and play tests. Per-site layout facts live in `Scenes/STARTING_TOWN.md`.

---

## Tools

| Menu (`Tools/World/...`) | Class | Writes |
|--------------------------|-------|--------|
| `Build Area 1 Terrain` | `Area1TerrainBuilder` (+ `Area1TerrainMath`, `Area1TerrainSculpt`) | `StartingTownTerrain.asset`: sculpt, paint, forest |
| `Dry Run Area 1 Valley` | `Area1TerrainBuilder` (+ `Area1ValleyRules`, `Area1HollowRules`) | `Temp/valley-before.raw`, `valley-after.raw`, `hollows-after.raw` for the planners; the terrain is unchanged (see **Valley shapes**) |
| `Place Area 1 Halt` | `Area1Halt` | `Area1_Blockout/Halt` alone, the Free Workers' camp as massing; Sites calls the same builder. Rebake afterwards |
| `Capture Area 1 Terrain Sculpt` | `Area1TerrainSculpt` | `docs/World/Areas/area-001/terrain-sculpt.bin` |
| `Paint Area 1 Camp Ground` | `CampGroundPainter` (+ `CampGroundRules`, `CampGroundEdits`) | Live terrain: the 8-layer set, paint and grass in the zones of `camp-ground.json`, and `camp-ground-edits.bin` (see **Camp ground**); also run at the end of every terrain build |
| `Capture Area 1 Camp Ground Hand Edits` | `CampGroundPainter` | `docs/World/Areas/area-001/camp-ground-edits.bin`: hand paint and grass changes in the zones |
| `Build Camp Clutter Prefabs` | `CampClutterScatter` | `Art/Environment/Camp/Clutter/` prefabs (one kit LOD mesh, own cull, no collider) and, once, `M_Camp_ClutterStone` / `M_Camp_Charcoal` / `M_Camp_Ash` (see **Camp clutter**) |
| `Scatter Area 1 Camp Clutter` | `CampClutterScatter` (+ `CampClutterRules`, `CampClutterEdits`) | The scene root `CampGroundClutter` and `docs/World/Areas/area-001/camp-clutter-edits.json` |
| `Capture Area 1 Camp Clutter Hand Edits` | `CampClutterScatter` | `camp-clutter-edits.json`: pieces moved, deleted or added by hand under `CampGroundClutter` |
| `Build Camp Decal Textures` | `CampDecalTextures` | `Art/Environment/Camp/Decals/`: the four decal texture sets (every run) and, when missing, their `M_Decal_*` materials (see **Camp decals**) |
| `Place Area 1 Camp Decals` | `CampDecalPlacer` (+ `CampDecalRules`) | The scene root `CampGroundDecals`: draped decal meshes from the `decals` block of `camp-ground.json` |
| `Place Area 1 Camp Marks` | `CampMarksPlacer` (+ `CampMarksRules`, `CampLandmarks`) | The scene root `CampMarks`: district marks, signpost, sign names, landmarks and trade signs from `docs/World/Areas/area-001/camp-marks.json` (see **Camp marks**) |
| `Build Area 1 Camp Edge` | `Area1BlockoutBuilder` (+ `PalisadeMesh`, `PalisadeKit`, `BrokenStretchBuilder`, `BrokenStretchLayout`) | `Area1_Blockout/CampEdge` only, and the wall meshes in `Art/Environment/Camp/Generated/Palisade.asset` |
| `Rebuild Area 1 Gang Fence` | `Area1BlockoutBuilder.RebuildLine` | `CampEdge/gang-fence` and its wall meshes only: every other line, rail and hand edit stays (a full Camp Edge run replaces them all). Other lines carry a gate, the broken stretch or a shared post: full run |
| `Build Area 1 Palisade Foot` | `PalisadeFootBuilder` (+ `PalisadeFootRules`) | The scene root `PalisadeFoot`, replaced whole, and its meshes in `Art/Environment/Camp/Generated/PalisadeFoot.asset`, from `docs/World/Areas/area-001/palisade-foot.json` (see **Palisade feet**); after Camp Edge and Sites, then rebake |
| `Build Palisade Bank Rocks Prefab`, `Place Area 1 Palisade Bank Rocks` | `PalisadeRocksBuilder` | `Prefabs/World/PalisadeBanks/PalisadeBankRocks.prefab` from `palisade-rocks.json`, then the hand-owned `Environment/Rocks/PalisadeBanks` when missing; rebake |
| `Sink Area 1 Broken Stretch Ground` | `BrokenStretchBuilder` | Live terrain: a 0.3 m hollow and bare-earth paint outside the broken stretch (one-time; see **Broken stretch**) |
| `Build Area 1 Sites` | `Area1SitesBuilder` (+ `Area1CampInterior`, `Area1TentCamp`, `Area1Stoneworks`, `Area1Timberworks`, `Area1Garrison`, `Area1Farm`, `Area1RemoteSites`, `Area1Worker*`) | The site roots under `Area1_Blockout` (see **Ownership**) |
| `Build Area 1 Worker Settlement` | `Area1WorkerSettlement` | Scoped settlement build; refuses while the settlement is hand-owned |
| `Build Cave Materials` | `CaveMaterialsBuilder` | `Art/Environment/Cave/Materials/M_Cave_*` (rock, floor, water, cut stone, inscription, web, silk), each made only when missing; sets the import of `Textures/T_Cave_*` (see **Wilds** → Cave pieces) |
| `Area 1 Hand Edits` | `Area1HandEditsWindow` / `Area1HandEdits` | `docs/World/Areas/area-001/hand-edits.json` |
| `Grade Area 1 Fort Ramp` / `Grade Area 1 Goat Track` | `Area1FortRamp` | Live terrain heights along one path |
| `Rebuild Mafia Quarters`, `Author Mafia Buildings And Overlooks` | `Area1MafiaBlockout` | One-shot authoring (see below) |
| `Dress Home Yard` | `HomeYardDresser` | `PlayersZone/HomeYardDressing` |
| `Build Worker Hut Kit Prefabs` | `WorkerHutKitBuilder` | `Prefabs/World/Huts/` from the shell models in `Art/Environment/Camp/models/worker hut/` (see the Huts folder's `CLAUDE.md`); rebake afterwards |
| `Capture Warehouse Ground`, `Build Warehouse Prefab` | `WarehouseBuilder` | The ground capture the warehouse model is fitted to, then `Prefabs/World/Warehouse/Warehouse.prefab` from the model and its parts file (pipeline: that folder's `CLAUDE.md`); Sites places the prefab, rebake afterwards |
| `Place Warehouse Cellar` | `WarehouseBuilder` | The terrain holes over the warehouse's cellar and its side room (live terrain), `RestrictedAreas/RA_WarehouseCellar` and the child boxes `RA_Warehouse/TallyRoom` and `RA_Docks/Quay`, all from the parts file (see **One-shot authoring commands**); rebake afterwards |
| `Capture Forge Store Ground`, `Build Forge Store Prefab`, `Place Forge And Store`, `Reset Forge And Store Restricted Areas` | `ForgeStoreBuilder` | `Prefabs/World/ForgeStore/ForgeStore.prefab` from the model and its parts file; Sites seats it as `TimberYard/ForgeStore` in movable pieces; the place command settles Rainer, the Storekeeper, their beds, spots, chests, the anvil, the scales and three restricted areas (pipeline: that folder's `CLAUDE.md`); rebake, then paint, scatter and decals |
| `Capture Garrison Ground`, `Build Garrison Prefab`, `Place Area 1 Garrison`, `Reset Garrison Restricted Areas` | `GarrisonBuilder` | `Prefabs/World/Garrison/Garrison.prefab` from the garrison model and its parts file; Sites seats it as the `Garrison` root in movable pieces; the place command settles the six beds, two chests, the table's things, two unused spots and three restricted areas (pipeline: that folder's `CLAUDE.md`); rebake, then paint, scatter and decals |
| `Capture Short Measure Ground`, `Build Short Measure Prefab`, `Place Area 1 Short Measure`, `Reset Short Measure Restricted Areas` | `ShortMeasureBuilder` | `Prefabs/World/ShortMeasure/ShortMeasure.prefab` from the tavern model and its parts file; Sites seats it as the `ShortMeasure` root in movable pieces; the place command cuts the cellar's terrain hole and settles four doors, Zoller's night spot, the food rack and two restricted areas (pipeline: that folder's `CLAUDE.md`); capture the terrain sculpt, rebake, then paint, scatter and decals |
| `Capture Timber Yard Ground`, `Build Timber Yard Prefab`, `Place Timber Yard`, `Reset Timber Yard Restricted Areas` | `TimberYardBuilder` | `Prefabs/World/TimberYard/TimberYard.prefab` from the timber yard model and its parts file (pipeline: that folder's `CLAUDE.md`); Sites seats it as `TimberYard/Yard` in movable pieces. The place command settles the two sawyers, their spots, their noon seat and the two restricted areas; rebake, then the ground |
| `Capture Hunting Camp Ground`, `Build Hunting Camp Prefab`, `Place Hunting Camp` | `HuntingCampBuilder` | `Prefabs/World/HuntingCamp/HuntingCamp.prefab` (on `FarmBuilder`'s code; pipeline: that folder's `CLAUDE.md`); Place also sets the beds, the log seats and, once, the lead hunter's day |
| `Capture Farm Ground`, `Build Farm Prefabs`, `Place Farm`, `Reset Farm Restricted Areas` | `FarmBuilder` | `Prefabs/World/Farm/` `TitheBarn`, `FarmYard`, `ManagersHouse`, `FarmFields` from the farm's four models and parts files (pipeline: that folder's `CLAUDE.md`); Sites seats them as `Farm/Barn`, `Yard`, `House`, `Fields` in movable pieces. The place command settles the barn's hatch, the barn's restricted area, the house's furniture and a missing herd; rebake, then the ground |
| `Build Stoneworks Prefab` | `StoneworksBuilder` | `Prefabs/World/Stoneworks/Stoneworks.prefab` from the Stoneworks model and its parts file (pipeline: that folder's `CLAUDE.md`); Sites seats the prefab as the `WorkshopYard` root in movable pieces and keeps the graybox `Oxen` and `RubbleTip` under it; rebake afterwards, then paint, scatter and decals |
| `Capture Camp Gates Ground`, `Build Camp Gate Prefabs` | `CampGatesBuilder` | The ground capture the six gates' model is fitted to, then `Prefabs/World/CampGates/<Gate>.prefab` from the model and its parts file (pipeline: that folder's `CLAUDE.md`); Camp Edge seats `ArrivalGate`, Sites seats `CompoundGate`, `RampGate` (+ `FieldsGate`), `QuarryGate`, `WoodGate`; rebake, then paint, scatter and decals |
| `Capture Camp Square Ground`, `Build Camp Square Prefab`, `Place Area 1 Camp Square` | `CampSquareBuilder` | The ground capture the square's model is fitted to, then `Prefabs/World/CampSquare/CampSquare.prefab` from the model and its parts file, then the hand-owned `Area1_Blockout/CampSquare` in place of the graybox stage, flags and inner gate (Sites leaves them out) and the kit deck and log wall (pipeline: that folder's `CLAUDE.md`); `Place Area 1 Camp Marks`, rebake, then paint, scatter and decals |
| `Capture Company Yard Ground`, `Build Company Yard Prefab`, `Place Company Yard` | `CompanyYardBuilder` | `Prefabs/World/CompanyYard/CompanyYard.prefab` (on `FarmBuilder`'s code; pipeline: that folder's `CLAUDE.md`), then the hand-owned `Area1_Blockout/CompanyYard` when missing; rebake, then paint, scatter and decals |
| `Build Dock Gate Prefab` | `DockGateBuilder` | `Prefabs/World/DockGate/DockGate.prefab` from the dock gate model and its parts file (pipeline: that folder's `CLAUDE.md`); Sites places the prefab as the `DockGate` root |
| `Capture Fishery Ground`, `Build Fishery Prefab`, `Place Area 1 Fishery`, `Reset Fishery Pier Restricted Area` | `FisheryBuilder` | `Prefabs/World/Fishery/Fishery.prefab` from the fishery model and its parts file (pipeline: that folder's `CLAUDE.md`); Sites seats the prefab as the `StagingYard` root in movable pieces; the place command removes the old kit deck, moves the Dock Guard's waypoints onto the pier and builds `RA_Docks/RA fishery pier` (hand-owned afterwards) |
| `Build Gang House Prefab`, `Build Wilderness Gate Prefab`, `Place Area 1 Gang House` | `GangHouseBuilder`, `DockGateBuilder` | `Prefabs/World/GangHouse/GangHouse.prefab` and `Prefabs/World/DockGate/WildernessGate.prefab` from their models and parts files; then, in the scene, the lowered bank under the gang house's deck, the terrain hole over its basement, the old wilderness opening's barricades removed and `TollGates/TollGate_Wilderness` moved into the gateway (pipeline: `Prefabs/World/GangHouse/CLAUDE.md`); capture the sculpt, run Camp Edge and Sites, rebake afterwards |
| `Build Cookhouse Prefab`, `Place Area 1 Canteen` | `CookhouseBuilder` | `Prefabs/World/Cookhouse/Cookhouse.prefab` from the cookhouse model and its parts file, then the canteen in the scene: levelled ground, the instance, `Canteen/Dressing`, moved gameplay objects, `RestrictedAreas/RA_CookhouseStore` (pipeline: that folder's `CLAUDE.md`); capture the sculpt and rebake afterwards |
| `Build East Court Prefab`, `Place Area 1 East Court` | `EastCourtBuilder` | `Prefabs/World/EastCourt/EastCourt.prefab` from the east court model and its parts file, then the court in the hand-owned `TentCamp/PlayersZone`: ten graybox huts, a tarp and a fire removed, two `Camp/WallRun` logs removed for the gateway, the instance, its goods and floor beds, the door of `worker-hut-13` (pipeline: that folder's `CLAUDE.md`); rebake, then paint, scatter and decals |
| `Build Gang Corner Prefab`, `Place Area 1 Gang Corner` | `GangCornerBuilder` | `Prefabs/World/GangCorner/GangCorner.prefab` from the gang corner model and its parts file, then the corner in the hand-owned `TentCamp/MafiaZone`: the graybox lodge, four huts, two tarps and the fire removed, the instance as `MafiaZone/GangCorner`, its goods and seat prefabs, the terrain holes of the boss's cellar, the den's door, Ketch's bed, three NPC spots, `RA_BossCompound/Box_Cellar` when missing (pipeline: that folder's `CLAUDE.md`); rebake, then paint, scatter and decals |
| `Capture Wretches Shelves Ground`, `Build Wretches Shelves Prefab`, `Place Area 1 Wretches Shelves` | `WretchesShelvesBuilder` | The ground capture the Shelves' model is fitted to, `Prefabs/World/WretchesShelves/WretchesShelves.prefab` from the model and its parts file, then the Shelves in the hand-owned `TentCamp/WretchesCorner`: graybox hovels, tarps and fire removed, two huts moved, the terrain holes of the burrow, the shelf rooms and the alcoves, the instance, its goods and floor beds (pipeline: that folder's `CLAUDE.md`); capture the sculpt, rebake, then paint, scatter and decals |
| `Build Warren Prefab`, `Place Area 1 Warren` | `WarrenBuilder` | `Prefabs/World/Warren/Warren.prefab` from the Warren model and its parts file, then the quarter in the hand-owned `TentCamp`: 23 graybox huts, hovels, tarps and the old latrine removed, the instance as `TentCamp/Warren`, its goods and floor beds (pipeline: that folder's `CLAUDE.md`); rebake, then paint, scatter and decals |
| `Capture Fort Ground`, `Build Fort Materials`, `Build Fort Walls Prefab` | `FortWallsBuilder` | The ground capture the fort walls' model is fitted to, `Art/Environment/Fort/Materials/M_Fort_*` (each made only when missing), then `Prefabs/World/FortWalls/FortWalls.prefab` from the model and its parts file (pipeline: that folder's `CLAUDE.md`); Sites seats the prefab as the `Fort` root in movable pieces and Camp Edge leaves the `hill-palisade` panels out; rebake afterwards |
| `Place Area 1 Fort Keep`, `Reset Fort Keep Restricted Area` | `FortKeepBuilder` | What the scene owns in the fort's keep and the dungeon under it: two terrain holes (cut again by a terrain run), two doors under `Camp/FortKeep`, `RA_FortKeep` and `LookVolumes/FortKeep` when missing (pipeline: `Prefabs/World/FortWalls/CLAUDE.md`); run after Sites; capture the sculpt, rebake, then paint, scatter and decals |
| `Build Fort West Cliff Prefab`, `Place Area 1 Fort West Cliff` | `FortWestCliffBuilder` | `Prefabs/World/FortWalls/FortWestCliff.prefab` from the rock plan of `west_cliff.py`, then the hand-owned `Area1_Blockout/FortWestCliff` when missing; rebake, then paint, scatter and decals |
| `Build Fort Dungeon Prefab`, `Place Area 1 Fort Dungeon`, `Reset Fort Dungeon Restricted Areas` | `FortDungeonBuilder` (+ `WaterPocket`) | `Prefabs/World/FortDungeon/FortDungeon.prefab` from the dungeon model and its parts file, then the hand-owned `Area1_Blockout/FortDungeon`, its stair's terrain hole (cut again by a terrain run), the dry pocket in the valley's water, two restricted areas, two look volumes and 33 spots (pipeline: that folder's `CLAUDE.md`); capture the sculpt, rebake |
| `Capture Fort Side Ground`, `Build Fort Side Entrance Prefab`, `Place Area 1 Fort Side Entrance` | `FortSideEntranceBuilder` | The ground capture the side entrance's model and rock plan are fitted to, `Prefabs/World/FortSideEntrance/FortSideEntrance.prefab` from the model and its parts file (which also places 61 kit rocks), then the hand-owned `Area1_Blockout/FortSideEntrance` in movable pieces, with the graybox `WorkshopYard/Hoists` removed (pipeline: that folder's `CLAUDE.md`); rebake, then paint, scatter and decals |
| `Place Area 1 East Shore` | `EastShoreBuilder` (+ `EastShoreRules`) | Hand-owned `Environment/Rocks/EastBank`: the rocks of `docs/World/Areas/area-001/east-shore.json`, the live terrain of the bank, and `M_Camp_RockTall` on the black `WarehouseShore` rocks; capture the sculpt, rebake, then paint, scatter and decals |
| `Place Area 1 Wolf Den` | `Area1WolfDen` | The den's opening in the live terrain (`den.hole` of the wolf meadow in `wilds.json`), its own NavMesh `StartingTown/NavMesh-WolfDen.asset` and the link at its mouth (`Environment/WolfDenNavMesh`), and the farmhand's outline. Run after Sites; does not save the scene |
| `Dig Area 1 Camp Relief` | `CampRelief` | Live terrain heights inside the shapes of `docs/World/Areas/area-001/camp-relief.json` (the districts' ground: rects, mounds, hollows, lanes; `Prefabs/World/Groundworks/CLAUDE.md`); refuses over uncaptured heights. Capture the sculpt, put objects on moved ground back down, bake, then paint, scatter and decals |
| `Build Groundworks Prefab`, `Place Area 1 Groundworks` | `GroundworksBuilder` | `Prefabs/World/Groundworks/Groundworks.prefab` from the groundworks model and its parts file, then its instance `TentCamp/Groundworks` when missing (pipeline: that folder's `CLAUDE.md`); rebake |
| `Build District Hut Prefabs`, `Place Area 1 District Huts` | `DistrictHutBuilder` | The 30 `Prefabs/World/Huts/Hut_*` from the district huts model and its parts file, then those huts on their plots (`Plots`), taking along what stands in each room (`Prefabs/World/Huts/CLAUDE.md` → District huts); no undo; rebake, then camp marks, paint, scatter and decals |
| `Set Area 1 District Woods` | `DistrictWoods` | The common wood on the districts' site prefabs, the East Court's own on its site, in place, no object renumbered. The site builders name the same materials, so a rebuild keeps them |
| `Dig Area 1 Fight Pit`, `Capture Fight Pit Ground`, `Build Fight Pit Prefab`, `Place Area 1 Fight Pit` | `FightPitBuilder` | The pit's wider floor (live terrain; capture the sculpt), the ground capture its model is fitted to, `Prefabs/World/FightPit/FightPit.prefab` from the model and its parts file, then the hand-owned `Area1_Blockout/FightPit/Ring` in movable pieces, with the graybox it replaces removed (pipeline: that folder's `CLAUDE.md`); rebake afterwards |
| `Build Area 1 Wood Models` | `WoodModelBuilder` | `Wilds/Trees/Wood_*` and `Undergrowth/Under_Needles` of the Felling and the Black Firs, with their materials, from `Wilds/models/felling/Felling.fbx`; then run Terrain and Sites |
| `Build Area 1 Old Beeches` | `OldBeechBuilder` | `Wilds/Trees/Wood_OldBeech_A..C` and the finds (`Wood_FallenGiant`, `Wood_SplitBeech`, `Wood_Boulder_Mossy`, `Wood_Snare_*`) with their materials, from `Wilds/models/old beeches/`; then run Terrain and Sites |
| `Build Interior Kit` | `InteriorKitBuilder` | `Art/Environment/Interior/Materials/M_Int_*`, `Prefabs/World/Interior/` (tables, small furniture, meal things), the kit's beds, cooking stations and chests (`Art/Environment/Interior/CLAUDE.md`); no scene change. Chests in a scene: `ContainerPlacer.Place` (`Prefabs/CLAUDE.md` → Containers) |
| `Place Interior Daylight` | `InteriorDaylightBuilder` | `Environment/LookVolumes/CampInteriors`: the day light and look of every furnished building and hut, missing ones only (see **Interiors**) |
| `Furnish Area 1 Interiors` | `SiteInteriors` | The missing goods and chests of all 16 furnished sites under `Camp/<Site>`, with their cloak tones and seat approaches (see **Interiors**) |
| `Put Selected Interior Goods Back` | `SiteInteriors` | The selected goods, groups or chests under `Camp/<Site>/Interior` and `/Chests`, back where the parts file has them (see **Interiors**) |
| `Build Seat And Tool Prefabs` | `SeatAndToolPrefabBuilder` | `Prefabs/World/Seats/` (bench, log, stool, the interior kit's bench, chair, stool, settle), `Prefabs/World/Tools/` (axe, pickaxe + `Art/Environment/Camp/models/tools/Pickaxe_Mesh.asset`), `Data/Events/OnSeatRequested`, `Data/Config/NpcActivityCatalog` (filled only while it has no work entry: hand edits survive); no scene change (`Prefabs/CLAUDE.md` → Seats and held tools) |
| `Dress Area 1 Fires` | `FireEffectBuilder` | The shared `Prefabs/VFX/Fx_Fire` and `Fx_ChimneySmoke`, then flames and chimney smoke on every fire of its `Fires` table in the site prefabs, the home yard's fire and the outskirts camp's (see Fires and smoke) |
| `Finish Area 1 Small Sites` | `CampSmallSites` | The finished look of the last graybox boxes (see Small sites); Sites and Camp Edge call it themselves |
| `Replace Graybox Worker Huts` | `WorkerHutRollout` (+ `WorkerHutRolloutRules`) | Swaps the graybox 3 × 3 m huts of `TentCamp/PlayersZone` and `MafiaZone` for shell prefabs, in place (rules: Huts folder's `CLAUDE.md` → Rollout); rebake afterwards |

Sites, river, lake, ford, roads and site features are read from `docs/World/Areas/area-001/layout.json`
(`Area1BlockoutBuilder.TryReadLayout`).

---

## Run order

**Terrain → (capture first if you sculpted) → Camp Edge → Sites → rebake the NavMesh.** The terrain run paints the camp
ground against the scene as it stands: if Sites then moved anything in its zones, run `Paint Area 1 Camp Ground` last.
Then `Scatter Area 1 Camp Clutter` (capture its hand edits first): no run calls it, and its pieces don't follow a new
ground or a moved prop on their own. `Place Area 1 Camp Decals` likewise: rerun it after a sculpt or a terrain run, or
its meshes float over or sink into the new ground.

- **Palisade feet last of the geometry:** `Build Area 1 Palisade Foot` reads the standing panels, the ground and whatever
  stands beside them. Rerun it after a sculpt, a Camp Edge or a Sites run, or a building moved near a wall; then rebake,
  paint, scatter and decals.
- Re-run Camp Edge after any terrain re-run, because panels follow the ground; re-run Sites after any terrain re-run,
  because heights (e.g. the quarry blocker) come from the ground. Then rebake.
- Rerun the tools after a sculpt or layout change, before you hand-edit (a hand-edit scan treats any stale object as
  moved).
- Moving a paint-only `path-*` / road line (`company-road`, `delivery-road`, `path-sledge`, `path-timberworks`,
  `path-garrison`, `path-farm`…) needs a terrain run, then Camp Edge and Sites. These lines never reach `CarveRoads`.
- Rebake after a run if a render mesh changed.
- **A Sites run today loses hand work** (found 2026-12-26, not run since): the bed anchors in `WorkshopYard/Pieces/Hut_0..3/FloorBed`
  go, and the hurdle removed from `RampGate/FieldsGate/Pieces` comes back. Move or capture them first. After a change to the valley's
  data alone, run Terrain, put the objects on moved ground back down, `Place Area 1 Halt`, rebake.

---

## Valley terrain

1000 m square (1025 heightmap, about 1 m per sample), origin (−500, −500), with the object at y = −30 and heights +30
so ground can sit below y = 0. The sculpt, paint and forest come from `Tools/World/Build Area 1 Terrain`.

- Sites, river, lake, ford and roads are read from `layout.json`; ridges, pad heights and the camp footprint are
  constants in the tool, so moving the ruins or quarry far means moving their ridge too.
- Every run rewrites `StartingTownTerrain.asset` but keeps hand edits stored in `terrain-sculpt.bin`: **after sculpting,
  run `Tools/World/Capture Area 1 Terrain Sculpt`.** The tool refuses to run while the terrain has uncaptured height
  edits.
- That check and the capture cover heights only: hand-painted textures and hand-placed trees are overwritten without
  warning, so those changes go into `layout.json` or the tool.
- The camp's ground, paint and holes come from `Art/Terrain/StartingTownTerrain_Source.asset` (the original 500 m
  terrain): don't delete it, and make lasting camp ground edits there.
- One hole is not in the source asset: the warehouse cellar's. After copying the source's holes, a run opens the
  cells the warehouse parts file names (`WarehouseBuilder.CutCellarHole`). Without a readable parts file it logs an
  error, leaves that ground solid and goes on: the cellar is then filled with terrain until `Place Warehouse Cellar`
  is run again. No terrain run has exercised this yet. The gang house's basement has a hole of its own, cut the
  same way right after (`GangHouseBuilder.CutBasementHole`; `Place Area 1 Gang House` cuts it in the scene), and so
  have the Wretches' burrow, shelf rooms and alcoves (`WretchesShelvesBuilder.CutHoles`) and the boss's cellar
  (`GangCornerBuilder.CutHoles`), the Short Measure's cellar (`ShortMeasureBuilder.CutHoles`) and the fort keep's rooms with the
  passage behind the underkeep's archway (`FortKeepBuilder.CutHoles`: only when Sites would seat the generated fort), and the fort
  dungeon's stair (`FortDungeonBuilder.CutHoles`).
- A rebuild scatters the forest from the current heights, so the first run after a sculpt changes trees on the sculpted
  ground, and a sculpt's whole-centimetre rounding can move heights by one heightmap step (1.83 cm).
- Water is one `Water_Volume` covering the valley, top at y = −2. Any non-water ground must stay above that, and
  `NotWalkable_West` / `NotWalkable_East` leave x 31..39 open for the ford. `Area1_Blockout` holds the pass blocker and
  the waterfall placeholder.
- **Fight pit:** the `fight-pit` feature's `w` is the floor's diameter, 7–16 m, or the terrain tool refuses it.
  `Area1TerrainMath.FightPit.Offset` is added last in `SculptHeights`, so sculpts stay offsets over it, but moving the
  pit changes what a capture subtracts: **capture hand edits before changing that code or the feature**, or the capture
  stores the old pit as a hand edit and the next build cancels the new one.
- Tree-free rectangles and field paint (`compound`, `zone-3`, `farm`, `field-*`) and the checks on them are listed per
  site in `Scenes/STARTING_TOWN.md`.

### Valley shapes (`valley.json`)

`spec-area-1-reshape-valley`. The wall's outline, the rising floor, nine ridges, the quarry's shoulder, the terraces round it with their
clearings and trails, the folds, and the paths graded over all that. `Area1ValleyRules` reads and applies them (pure, tested by
`Area1ValleyRulesTests`) after the base sculpt and the wilds shapes, before the hollows.

- **Same formulas in two languages.** `Area1ValleyRules` and `Tools/World/valley_plan.py`, `Area1HollowRules` and
  `Tools/World/halt_plan.py`: change both together. The planners print the largest difference (0.00001 m and 0.0004 m).
- **To change a shape:** edit the data → `Dry Run Area 1 Valley` →
  `python Tools/World/valley_plan.py --before Temp/valley-before.raw --after Temp/valley-after.raw` (parts side by side with
  `--only open|views|walk`) → `Build Area 1 Terrain` → rebake → `area_views.py check`.
- **Capture hand sculpts and paint before editing `layout.json`, `valley.json` or `wilds.json`.** A capture stores every difference from the
  ground the data gives, so one made after the edit stores the edit's inverse and the next build cancels it.
- `keep` lists the ground that never moves (built sites, goat track, roads, water). A new site needs its own entry before a shape comes near.
- **Broken data:** a part that can't be read is left out with one warning naming it. Without the file or its `keep`, nothing is shaped.
  Dry run and capture refuse while a part is missing.
- `paths.half` is graded in order, a later path over an earlier one: a side path stands before the path it leaves.
- Low flat ledges on a rock face are jump routes: `quarry_shoulder.face` steepens it. Prove a closed place with the body search in **Climbability**,
  and **start only from ground that can be walked to**: a start on a ridge top gave a false way up.
- Never read the terrain asset from Python while Unity saves it. `EditorApplication.delayCall` doesn't fire in an idle background editor.

**Hollows** (`hollow` block of `wilds.json`): a plateau cut into the wall with its rim, face, stony apron, walks, stream and tree-free lanes. One stands,
`wild-halt` (`Scenes/STARTING_TOWN.md` → The Halt). They are cut last, so `halt_plan.py` needs ground without them once built:
`--ground Temp/valley-after.raw --compare Temp/hollows-after.raw`. A hollow that can't be read is left out with one warning, a bad
stream alone; `lanes` and `stream` must both be there (an empty `lanes` list is fine). The camp's own places (fire, huts, bench, store) are constants of `Area1Halt`, not data: move
the plateau, and move them too (`Area1HaltTests` holds every hut's corner on it).

### Wilds (quarry road)

`spec-area-1-design-quarry-road-wilds`. Data-driven shapes for one region: `wild-*` features in `layout.json` (where)
plus `docs/World/Areas/area-001/wilds.json` (numbers the planner would drop: scarp foot / top / crest / blend, crag
height, the stream (bed and depth per point), knoll heights, forest share, road verge, noise, clearings, sight
corridors, the cave's rooms in world metres). `Area1WildsRules` reads both (pure, tested by `Area1WildsRulesTests`); `Area1Wilds` builds the massing.

- **Order in `SculptHeights`:** land, roads, sight lines, fight pit, then **`terrain-sculpt-base.bin`** (the hand sculpt
  frozen on 2026-12-09), then the wilds shapes; `terrain-sculpt.bin` (later hand edits) goes on top as before. A hand
  sculpt stored *over* a rule-made shape cancels it when the rule changes, so a new feature kind over sculpted ground
  needs the old offsets frozen under it. Never capture into the base file.
- A missing or unreadable `wilds.json` logs one error and builds the valley without the wilds; a broken base file
  refuses the run.
- The terrain run cuts two holes for the cave (mouth strip, chimney top; `Area1WildsRules.HoleStrips`). Sites refuses
  the cave when the mouth isn't in a face (`Area1Wilds.MouthIsInAFace`).
- **Cave massing rules** (`Area1Wilds.Tube`), each found by a blocked walk: a pitched wall leans back over its start,
  so a steep tube starts its walls past the joint and upright jambs close the sides; a roof or block lower than 1.8 m
  over the walk shuts the NavMesh; the hole starts a metre before the ramp's top, so a level sill fills it and ends
  flush (an overlap is a step over 0.3 m); the low rock mesh is 6–7 m across, keep it 5.5 m from a ramp's line; the
  hole in the face is taller than the tunnel: the box fallback closes it with a lintel, the shell with the mouth
  fill (below).
- **Stream** (`spec-area-1-design-cave-stream`): `wild-stream`'s points in `layout.json`, one `bed` and one `depth`
  per point in `wilds.json` (the counts must match the points). The terrain run carves the bed and banks last among
  the wilds shapes, except inside the rock round the cave passage (`InCaveRock`: past the mouth, within the passage
  half-width + 1.5 m of the tunnel line), where cutting would open the shell to the sky (nor paints it). Behind the
  first point nothing is cut; past the last the bed runs out round its end point and only cuts, so it opens into the
  lake with no sill. Ground under the bed inside the line is filled to it (a level walk). Banks are a fixed `bank` run,
  so a deep cut gives a steep bank (44–55° in places today). A line that runs into the scarp foot stalls the
  walk: add a point rather than deepen the bed. An optional `relief` block (`meander`, `wavelength`, `channel`, `bar`,
  `bar_at`, `clear_road`) adds a winding deeper channel and a gravel bar inside each bend, eased out at the banks, the
  ends, the ford road and the cascade; a missing or out-of-range number warns and leaves the bed flat.
- **Stream pieces** (`spec-area-1-wilds-stream`; look and as built: `Art/Environment/Wilds/STREAM_CONCEPTS.md`). Sites
  builds `Wilds/Stream/Pieces`, each one movable through the Hand Edits window: `Water` (one flow ribbon,
  `StreamWaterMesh`, `M_Stream_Water` on `Game/StreamWater`: white on slopes, froth below them and room for the ledges by
  vertex colour, faded out at the lake),
  `Bed` (a pebble strip draped on the ground, `M_Stream_Bed` on `Game/StreamBed`, cover and wetness by vertex colour),
  `Footbridge` (model + `Footbridge.json` from `Art/Environment/Wilds/models/footbridge/Source~/build_footbridge.py`,
  the only source of its sizes; seated `overWater` above the surface at `wild-footbridge`, the ramp pitched to the
  ground), and one group per span (`MouthApron`, `Reach_1..6`, `Falls`, `LakeMouth`, `Ford`) of pack rocks and ferns
  planned by `StreamLayout.Plan` (pure, seeded; `LakeMouth` is left empty when the lake shore's pieces are built). Only bank boulders and the bridge collide; the 1.5 m lane along the
  channel, the ford road and the bridge line are kept clear by the plan. Missing material, model or pack prefab: box
  water / box bridge / that dressing skipped, one error naming them. Rules found building it:
  - The bridge stands on trestles in the water, so the ground under its deck is closed: the bed walk leaves the water
    at the ford and passes round the bridge's west end. Moving `wild-footbridge` changes which rocks the plan drops.
  - The pieces don't follow a terrain change: after a terrain run, run Sites again (the bed strip and the rocks are
    seated on the ground at build time).
  - Pack rocks carry up to five detail levels; count the first only against a budget. The mountain pack's plants
    (`SM_Plant_0x`, `SM_Fern_01`) render straw and rust coloured in URP: the greens are `SM_EagleFern_*` copies of
    one detail level (no LOD group).
  - Water tuning lives on the material: `_Clarity` 1.5 with `_MinTint` 0.22 and `_MaxTint` 0.72 (at 1 a knee-deep
    pool seen at a low angle goes black). Set values again after a shader reimport and `SaveAssets`: a value set in
    the same call as the import was lost once.
  - **The cascade** (`spec-stream-cascade-look`) is an even ramp in the mesh and the terrain; `Game/StreamWater` makes its
    ledges: the vertex stage lifts the surface toward each lip (`_LedgeLift`, `_LedgeLength`; visual only, up to 0.3 m, none
    at the banks), the fragment stage draws curtains, dark wet gaps and churned feet. `_WhiteCover` is how much of it is
    white, `_FoamColor` / `_FoamThinColor` how bright, `_FrothStrength` the foam in the pool below. The mesh has four
    sections per metre there. All foam is lit by the scene: never give it a light floor again (it shone white by day in
    the shade and at night). Judge it in Play: the open scene has no sun.
  - In the shader, blend two noise patterns, never their frequencies: a frequency varying over the surface aliases into dots.
- **Lake shore** (`spec-area-1-wilds-lake-shore`; look and as built: `Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md`).
  The optional `shore` block of `wilds.json` (`Area1WildsRules.Shore`, its `_about` explains each field) shapes the
  ground inside its `zone` only, **after every other wilds shape** (`Area1TerrainBuilder.AddShore`): a bank line taken
  from ground up to 4 m north or south (`bank.waves`, held still round the `keep` x values), `beaches` and the `inlet`
  (both only cut), `shelves` (level, a short `bank` run on the south, a longer `ease` on the north), `headlands` and
  `rises` (added). It paints too (`Shore.Paint`: Stony under and at the waterline, on beaches and shelves; WetMud on
  the banks up to 2 m over the water; Rock on a headland's steep sides) and keeps trees off those shapes. No block:
  the shore as before. A number missing or a shape outside the zone: one warning, the shore left unshaped.
  - **Pieces.** `Art/Environment/Wilds/models/lake shore/Source~/build_lake_shore.py` (run in Blender:
    `runpy.run_path(path, run_name="lake_shore")`, then `main()`) writes `LakeShore.fbx` and `LakeShore.json`
    (`LakeShoreParts`): each piece's site (`Stele`, `FishingSpot`, `Shore`), world x / z, seat (`ground` + offset or a
    `level` world height), lean, model meshes (bake and collider each), pack rocks and pack plants in the piece's
    frame. `Area1Wilds.BuildShore` builds `Wilds/<site>/Pieces/<name>`; the stream's `LakeMouth` group then stays
    empty. Without the file, the model, a mesh or a material of the model: one error, and the box stele and box
    fishing camp stand in. A missing pack prefab leaves those rocks or plants out, named in one error.
  - **Model materials are mapped by Blender material name** (`Area1Wilds.SHORE_MATERIALS`: `Wh_*` → `M_Camp_*`,
    `Ls_CutStone` / `Ls_Inscription` → the cave's): a new material in the script needs a row there, or Sites falls
    back to the boxes.
  - **Pack rocks lean with the ground** (four height samples at 0.7 of the rock's reach, 40° at most) and sit at the
    lower of the centre and the samples' mean, less `sunk` of their height. A level rock hangs in the air on a bank;
    the flat `SM_Small_Rock_E` still bridges a 2 m cut bank: keep wide flat rocks on even ground.
  - **Order of the shapes matters for the walk:** the shelf's `ease` (3.2) and the inlet's `bank` (2.8) are as
    short as the walker can climb; shorter stalls it. A boulder at a ramp's top or a beach's way out blocks the
    route: rerun the walk harness (**Play tests**) after moving one.
  - Plants whose ground lies under the water are left out; cut ferns laid over the punt (`lift` > 0) are not seated.
  - Tests: `Tests/EditMode/LakeShoreTests` (rule, parts file, the project's files), not hand-moved pieces.
- **Forest regions** (`spec-area-1-design-felling-black-firs`; looks: `docs/World/Areas/area-001/region-looks.md`). The
  optional `wood` block of `wilds.json` lists `regions` (built: `autumn-wood`, `felling`, `black-firs`, `old-beeches`), each read by the
  pure `Area1WoodRules`, put side by side by the pure `Area1WoodRegions`; the block's `_about` lines explain each field. A
  new region needs data and tree prefabs, no code (a new *kind* of undergrowth does: `Cover`, `Stand`, `Kinds`). The terrain run applies them (`Area1WoodPlanter`): the valley's own trees
  give way to a region's (their random draws still happen, so the rest keeps its trees).
  - **Shape:** `outline` is the middle of a border `edge` metres wide, bent a little so it never runs straight; a line in
    `borders` has its own edge (0: hard, the felling line; `fence`: trunks at full strength up to it). Neighbours write the
    same line, and their shares never pass 1. Litter, needles and moss start only where the ground is mostly the forest's
    own paint (`FloorShare`): on green ground each patch reads as a dot from the fort. The regions' paint is added up before
    it is blended (`BlendLayer` takes the larger share, so one region after the other left a green strip between two).
  - **Trees:** `stands` by ground (first whose test passes, the last has none), one seed per group, `cap` per region (thinned
    evenly in that region, one warning). `MAX_TREES` (8,000) is the user's limit for the valley: over it, one error.
  - **Open ground:** `clear` circles, `lanes`, the `path` and `tracks` of a region hold for that region's trees
    and the valley's own still standing in its soft border: a path through two regions needs a `path` in both (`grade` in one). A lane marked `low` fells only standing trees and
    leaves stumps, logs and brush. After a change run `area_views.py check` on the saved terrain; before one,
    `python Tools/World/area_views.py --plan docs/World/Areas/area-001/wilds.json check` tries the data without Unity.
  - **`accepted`** (Autumn Wood) keeps the wolf meadow's trunks where the user accepted them when the region grows.
  - No block: the valley's own forest. A bad value: one warning naming the field in quotes, that region left out. A model
    missing: one error, that region left out, but its cuts are still made (a sculpt capture must not store them filled).
  - Own models of the cut and the firs: `models/felling/Source~/build_felling.py` (Blender) → `Felling.fbx` →
    `Tools/World/Build Area 1 Wood Models` (prefabs, materials). Crowns past the shadow distance are darkened by
    `_FarShade` (`Game/Undergrowth`), or firs turn pale grey from the vistas.
  - Trees are terrain trees from `Wilds/Trees/Wood_*` (prefab variants of pack trees with own materials, an LOD group
    each), prototypes after the valley's three. Undergrowth is terrain details from `Wilds/Undergrowth/Under_*`
    (`Game/Undergrowth`), after the camp ground's three grasses: `CampGroundPainter` keeps what follows its own three.
  - **Undergrowth cost** (limit 2 ms at 1080p in Play): standing plants keep `_VERTEX_LIGHT` on and their `ShadowCaster`
    and `DepthNormals` passes off; flat leaves and moss keep `DepthNormals` off. With all of them on it cost 3-7 ms.
  - A plant, find or site the player must see needs its own small `clear` with a `bare` radius; a model placed among the
    planted trees needs one too (the fir path's signs). Nothing grows in the camp ground's zones or over a terrain hole.
  - `Capture Area 1 Terrain Sculpt` refuses while a region can't be read: its cuts would be stored as hand edits.
  - **Outside the regions a terrain run still repaints and replants the valley** from today's rules, which had drifted from
    the saved terrain. Known: 120 paint cells of the lake's south shore (x 70..120, z 10..20) turn to rock; the last run put
    them back from a snapshot by a throwaway script. Compare before and after a run, and never restore camp paint by script: the painter then sees uncaptured hand edits and refuses.
- **Black Firs massing** (`Area1BlackFirs`, called by Sites, root `Area1_Blockout/BlackFirs`): charcoal clamp with its
  hut, billets, smoke and night glow, the dark glade's stone, the signs along the fir path (`Signs`: metres along it). Its
  smoke is `Game/Smoke`: URP's lit particles turn black from the side away from the sun (a billboard has one normal).
- **Old Beeches** (`Area1OldBeeches`, called by Sites, root `Area1_Blockout/OldBeeches`; `spec-area-1-design-old-beeches`): the
  watchtower's massing (inside stair of 0.25 m steps to a platform at 12.1 m), the split beech, the fallen giants (`Giants`: laid
  along the ground, terrain trees can only stand) and the snares along the high loop (`Snares`: metres along it). Each place has its
  own `clear` in the region: move both. The tower wears its own dark `Blockout_AncientDark`: pale blockout
  stone can't be told from the hazy mountain wall past 100 m, whatever `area_views.py` says. A tower stair needs 2 m under the platform: walk it with the harness after a change.
- **A narrow stream** (`Stream.StepOver`: under 2 m wide, no ford) ends its water and pebbles by its bed; every stream but the cave's is water and bed only, its group `Wilds/Stream_<id>`; the cave
  stream keeps `Wilds/Stream`. A run's white water is capped (`RUN_WHITE`), so it only glints and never breaks into ledges.
- **A tree planted over a terrain hole is dropped by Unity:** the autumn wood plans a beech over the cave's chimney
  (129.2, −90.6), so the log says one tree more than the terrain holds. Nothing is missing.
- **Wolf meadow** (`spec-area-1-wolf-meadow`). `Area1WolfMeadow` builds `Wilds/WolfMeadow/Pieces` from `WolfMeadow.json`
  (`WolfMeadowParts`), written with `WolfMeadow.fbx` by `Art/Environment/Wilds/models/wolf meadow/Source~/build_wolf_meadow.py`
  (Blender; the body and the calf have their own models, `build_meadow_body.py` and `build_meadow_calf.py`): the only source of sizes and first poses. Materials are
  mapped by Blender name in `Area1WolfMeadow.MATERIALS`. File, shared model or its material unusable: one error, the four
  boxes stand in; a missing pack prefab or own model (`WolfMeadowParts.OWN_MODELS`) is named and only its piece left out.
  Budget 66,000 triangles (about 64,900 used), 38,400 of them the old beech.
  **The den's inside** (`spec-wolf-den-interior`): the piece `Den` holds the burrow shell (passage 1.48 m high, chamber 2.3 m,
  floor at y 5). The hill's surface crosses the passage, so `den.hole` opens six terrain cells there; the terrain run cuts
  them too (`Area1WildsRules.CutHoles`), a malformed hole gives one warning and none is cut. The main NavMesh is baked for a
  1.8 m agent and stays out of the shell: the den has its own 1.2 m bake in area `Burrow` (14), which only the wolf prefab's
  agent mask allows. No other bake or tool makes it: run `Place Area 1 Wolf Den` after Sites, a terrain run or a new model.
  The shell is one skin from the boulders to the back wall; its uv.x is the depth, which `Game/DenEarth` turns into darkness
  (a part that starts a new skin inside passes `depth`, or it glows grey). At its north wall the hole's edge is right behind the
  earth: never dig that side wider. Check a change with rays: no terrain or gap from inside, no back face from outside.
  Its loot, trigger and body container are hand-owned (`Camp/TradeGoods/Lying/WolfDen_*`, `Quests/WolvesAtTheFarm`).
  The den stands on the floor the `wood` block cuts: Sites warns when the terrain there is over 0.5 m off. The farm's
  pushed-over hurdle is a part of the fields' model at the trail's first point (`build_farm_fields.py`): Sites warns when the two part
  (`FarmBuilder.TrampledAt`). In the graybox it is the nearest fence length (`Area1Farm.Trample`).
  Tests: `Tests/EditMode/WolfMeadowTests`.
- **Cave pieces** (`spec-area-1-spider-cave`; look and as built: `Art/Environment/Cave/CAVE_CONCEPTS.md`). The same
  script also writes the parts file `Art/Environment/Cave/Cave.json` (named by `shell.parts` in `wilds.json`, read by
  the pure `CaveParts`): 32 pieces, each with its first pose, meshes (materials by name, how each meets the bake:
  walk / notWalkable / ignore, its collider: mesh / convex / none), box colliders, point lights and an optional pack
  stand-in. With a readable parts file `Area1Wilds.BuildCave` builds `Cave/Pieces/<name>`, leaves out its own block
  (`CutFace`, `Block_*`) when the file has `CutFace_Slot` and its own mouth rocks when it has `Mouth_*` pieces, and
  retiles the boxes it still builds (ledge, kerbs, mouth fill). Without one it builds the bare shell as before.
  - The script is the only source of sizes and first poses: change it, run it in Blender, run Sites, rebake when a
    walk surface or a blocker moved. A piece moved by hand survives a Sites run only through the Hand Edits window; one switched off comes back (delete it instead).
  - **Cut stone is modelled** (slabs with recessed joints); the CaveOfHiddenTomb pack gives natural rock only. A
    piece with `pack` gets the pack prefab as a `Pack` child scaled to the script blob's bounds; the blob then draws
    shadows only but still collides and bakes. Without the pack the blob is drawn. Pack rocks are 5–8k triangles
    each: 14 of them are 100k of the cave's 136k (budget 150k).
  - Run `Build Cave Materials` once before Sites; a missing material warns and the Sites graybox material stands in for it.
  - Rock UVs are box-projected per face from the wall's direction (how the edge points near the face are spread),
    not from the face's own bumpy normal: the normal flips either side of a diagonal, and a projection along the
    wall draws streaks.
  - The importer drops the zero-area triangles of the recessed joints, so a model mesh can hold fewer triangles than
    the parts file says (`CaveTests` allows it).
  - The stub (floor 12) is reached by a jump from the ledge only: fallen pieces must stay under `rubble_top` (10.2;
    the script refuses otherwise). After moving one by hand, rerun the held-jump walk (**Play tests**).
  - The slot's light is constant (no clock). `Environment/LookVolumes/Cave` is hand-owned.
  - Tests: `Tests/EditMode/CaveTests` check the parts file and the model as the script wrote them, not hand-moved pieces.
- **Cave shell:** `Art/Environment/Cave/Source~/build_cave_shell.py` builds `CaveShell.fbx` (`Shell`, `Water`) from
  the `cave` block's `shell` (outline, heights, channel, pool, noise, seed) and `block` (where the ancient block stands
  out of the chamber wall: the vault lifts over it to the slot top + 0.5 and opens; the script refuses a shell without
  a block, and the reader warns). Run it in Blender (`runpy`; a rerun removes the last `Shell` / `Water` objects and
  meshes so the names stay, exports with −Z forward, Y up), then Sites. Frame: world metres less the mouth's x and z;
  the FBX is placed at (mouth.x, 0, mouth.z). `mouth_floor` must equal the stream's first bed value, or the mouth
  shows a lip the walk snags on (the reader warns). Without the FBX, Sites warns and builds the old boxes, with an
  opening in the chamber's north wall for the slot.
- **Mouth fill:** the terrain hole is taller than the arch; `FillMouth` closes every hole cell above it with a rock
  column from the shell's vault (raycast up, the `Shell` instance's collider only: the mouth rocks have mesh colliders too) to the cell's highest corner + 5 cm.
  The columns read as steps from outside (a site pass hides them with rocks).
- **Dressing** (water, rope, timber steps) gets `NavMeshModifier.ignoreFromBuild` and no collider (`Area1Wilds.Dressing`):
  the bake collects render meshes, so a water ribbon or a rope would otherwise become walkable ground.
- **A bake collects the terrain without its holes**, so the mouth and the chimney top each carry a `NavMeshLink` on the
  `Cave` root; call `UpdateLink()` on them after a bake before testing paths in the editor.
- Check a passage with `Physics.OverlapCapsule` (radius 0.3, 0.3–1.4 m over the floor) along its line before baking:
  it names the blocker at once.

### Mountain pass

The ground west of x −500 (`Terrain_MountainPass`) has one source, `docs/World/Areas/area-001/pass.json`, and none of the camp ground tools reach it. After a change there, in this order:

1. `python Tools/World/pass_plan.py --export`: works out the heights, writes `pass-ground.bin`. `--only road`, `--only walk` and `--only views` check without writing.
2. `python Tools/World/pass_camp_rocks.py` if the night camp's walls changed: slab poses, `pass-camp-rocks.json`. Then delete the `Rock_*` groups under `PassDressing/NightCamp`, or the old ones stay.
3. `Build Mountain Pass Ground` (heights, paint, firs, grass; about 40 s, and an MCP call reports a lost connection while it goes on: wait for `[Area1PassTerrain] Done` in `Logs/Editor.log`).
4. `Place Mountain Pass` → `Place Pass Ruins` → `Place Mountain Pass Water` → `Place Pass Camp` → `Place Pass Dressing`.
5. Bake `Terrain_StartingArea` alone → `Place Pass Opening` → save. Tests: `PassHollowTests`, `PassOpeningRulesTests`, `PassRuinsPrefabTests`.

- **The ruins** (`PassRuins`, `Prefabs/World/PassRuins/CLAUDE.md`) are a generated prefab. Step 3 reads their parts file: no grass on their floors, no tree in their rock; without the file it refuses.
- **A shelf's change moves ground far round it.** The ruins' shelf raised the mountain behind it and sank the gorge's wall by up to 20 m, and two crags hung in the air. Compare `pass-ground.bin` with the committed one
  and lower only the crags whose ground moved: a fresh run of `pass_crags.py` shuffles nearly all of them.

- **A shape laid in a window must fade out at every side of it.** The night camp's hollow (`hollow`) once faded in the west only: at the east end the mountain stood 18 m high in a dead-straight cliff,
  which no walk, view or road check noticed. `west` / `ease` and `east` / `eastEase` now rule ground and paint alike (`Hollow.Share`); `PassHollowTests.Ends_JoinTheMountain_WithoutAStep` guards it.
- **A stream's line must run downhill all the way.** The surface fills every dip up to its outflow, which is right for a pool, but over a rib on an open slope the water hangs in the air.
- **Check a climb with the player's own movement, not with ground samples.** A search over points every 0.5 m found nothing above y 74, while the player got to y 112 over one rock and a few small flat
  triangles of a steep wall. A plain `CharacterController` is wrong the other way: it jumps off any slope, the player slides. In Play, by reflection on `PlayerController`: `ApplyGravity(dt)` and
  `MoveBody(velocity, dt)`, a jump (`_verticalVelocity` = `jumpForce`, `_slope.NotifyJump()`) wherever he is grounded and not `_slope.IsSliding`, twelve headings from every new spot where he *stands* until none is left.
  Slices of 20 s: a call that blocks Unity for 45 s loses the MCP connection.
- The camp's stream takes its pebbles from the pool to the last point on the floor, both read from the data: points can be added.
- `PassDressing` and `PassCamp`: who owns what is in `Art/Environment/Pass/PASS_CONCEPTS.md` and `NIGHT_CAMP_CONCEPTS.md`.

#### North arm (the river's way out, its landslide)

`docs/World/Areas/area-001/north-arm.json` rules; `Tools/World/north_arm_plan.py` holds the shapes, which `pass_plan.py` cuts into the valley **after** the crests, so the arm travels in the crests' file: no terrain run.
**After a terrain run, do 2 and 3 again:** the crests' file holds differences to the ground as it was, and the valley's shapes now move the ground where the old beech run lay (estimated: up to 2 m of the arm's bed near (−71, 159)).

1. `python Tools/World/north_arm_plan.py check` (ways, barge, landings), `views`, `map OUT.png`. 2. `python Tools/World/pass_plan.py --export`. 3. `Raise Area 1 Mountain Crests` (moves only what changed).
4. `Place Area 1 North Arm` (log bridge, blocks, scar: **tool-owned**, Sites makes them too) → bake → save. Tests: `Area1NorthArmTests`.

- `brook` is the beech run's bed down the arm's bank: same points and heights as `wild-stream-beeches` in `layout.json` and `wilds.json`; change all three, then rebuild its `Stream_beeches`.
- `Area1NorthArm` reads the same file for paint, grass and trees (`Weigh`, `TreeFree`).
- **The plan's checks only walk a height grid.** They called the landslide closed while a jumping player got onto its crest from the hillside beside it, and a landing good that no swimmer could leave: a ramp must
  meet the bank below a swimmer's feet (y −3.45). After any change to `slide` or `landings`, search again with the player's body (*Check a climb*).
- A way that must be walked may not cross ground over 45° in **any** direction, not only along the way.
- Between the rough way and the crest lies a trough: `bench.fall`'s second number keeps its side walkable, or whoever drops in is stuck but for a lucky jump.
- **`Water_Volume` is scaled by its size (×1000):** its boxes' own x isn't metres. `Place Mountain Pass Water` once drew the piece east of the fort dungeon's dry pocket over the dungeon; compare in world metres,
  and after any change to the volume look that the dungeon (20, −5, −50) lies in no box.

#### Mountains (look: `Art/Environment/Pass/NORDIC_MOUNTAINS_CONCEPTS.md`)

The crests on the valley's walls, the pass's high ground, the far peaks and the crags come from `docs/World/Areas/area-001/mountains.json` (its `_about` lines explain each field), worked out by
`Tools/World/mountains.py`, which `pass_plan.py --export` calls. `python Tools/World/mountains_view.py OUT.jpg` draws the plan without Unity.

| Command | Class | Writes |
|---|---|---|
| `Raise Area 1 Mountain Crests` | `Area1Mountains` | The valley terrain's walls. It takes off exactly what it laid last, so hand sculpts stay, and paints and plants only where the ground moves in this run |
| `Dress Area 1 Mountain Crests` | `Area1Mountains` | Paint and firs on **all** of the crests, hand work there included (it asks first). After `Build Area 1 Terrain`: that run lays the crests' heights itself (`AddLaid`) but not their look |
| `Place Area 1 Far Peaks` | `Area1Mountains` | The ring of peaks round both terrains (`Art/Terrain/FarPeaks.asset`). Run it again after any change to the crests or the pass: its inner edge follows them |
| `Build Area 1 Crag Prefabs` | `Area1Crags` | `Prefabs/World/Crags/` from `Crags.fbx` (`models/crags/Source~/build_crags.py`) |
| `Place Area 1 Crags` | `Area1Crags` | The **tool-owned** root `MountainCrags`, replaced whole, from `pass-crags.json` (`python Tools/World/pass_crags.py`) |
| `Build Area 1 Mountain Plants` | `MountainPlantBuilder` | Larches, heather, shrubs (`Pass/Plants/`); the pass ground's run plants them |
| `Place Area 1 Mountain Life` | `MountainLifePlacer` | What is missing under the **hand-owned** root `MountainLife`: hares, raven flocks, eagles, wind, water and calls |

- **After a change to `mountains.json`:** export → crests → far peaks → `pass_crags.py` → crags → steps 3 to 5 above. Then the way checks of `area_views.py`.
- **Crags are tested against every way with their volume**, not their footprint: a leaning rock closed the road once while its foot stood clear. `keep` in the `crags` block holds the arch,
  the ruins, the camp and the bridge free of them.
- **Rocks beside a road can close a gully into a pit.** Between the road's bends the crags left pits with no way out: a player who fell off the road was stuck. `footholds` (blocks to step out on) and
  `brink` (boulders along the corner shelf's inside edge) are laid by hand in the data. After a change to the crags there, search the way out with the player's own movement (above).
- **`mountain-crests-laid.bin.gz` says what stands in the terrain.** Commit it with the terrain, never one without the other. Terrain run, dry run and sculpt capture refuse without it.
- **A moved river, road or perch:** delete that object under `MountainLife`, run its command again. A hare's place needs `Tools/Save/Validate Save IDs` and its own `KilledFact`; the command makes it.
- **Rock layer:** the terrains' Rock layer is our own `TL_Camp_Rock` (`CampGroundPainter`), and `Game/CliffTerrain` lays the Nordic cliff and the snow over steep and high ground.
- **`MountainCapture.Run(folder, suffix, hour, "N1", …)`** takes the named views in Play. The first picture after a shader change can be cyan: take a throwaway one.

### NavMesh bake

Bake with `NavMeshAssetManager.StartBakingSurfaces`, on `Terrain_StartingArea` only: `NavMeshSurface.BuildNavMesh()`
keeps the data in memory, so a scene save drops the reference and the next bake writes a second asset named
`... 1.asset`. A second `StartBakingSurfaces` in the same editor session did it too (pass 2): after every bake, list
`Scenes/StartingTown/NavMesh*`. If a `... 1.asset` appeared, the surface now points at it: remove the old file (+ `.meta`)
on disk, refresh, then `AssetDatabase.MoveAsset` the new one onto the old name (a disk rename leaves the binary
asset's internal name stale). The `.meta` GUID then changes in git, which is expected.

From MCP `execute_code`: `NavMeshAssetManager` (`Unity.AI.Navigation.Editor`, internal) is a `ScriptableSingleton`, so
its `instance` lives on the base type: `mgrType.BaseType.GetProperty("instance", BindingFlags.Static | BindingFlags.Public
| BindingFlags.FlattenHierarchy)`, then invoke `StartBakingSurfaces(new UnityEngine.Object[] { surface })`.

- Scene bakes collect render meshes, so an invisible collider never blocks the NavMesh: add a Not Walkable
  `NavMeshModifierVolume` where agents could reach it. Rails, bars and posts too thin for a bake need one too.
- A `MeshRenderer` on `ShadowsOnly` draws only into the shadow map but is collected; a disabled renderer isn't.
- **A script compile during a bake drops it silently**: the domain reload ends the async bake, the asset keeps its old
  time stamp and paths run through whatever was built since. Check `NavMeshAssetManager.IsSurfaceBaking` (or the
  asset's write time) before testing paths.
- **A bake collects the terrain without its holes.** A room in a hole under flat ground bakes (the phantom ground is
  a ceiling); one dug into a bank's face does not: sink the terrain corners that touch only hole cells
  (`Prefabs/World/WretchesShelves/CLAUDE.md` → The holes and the terrain; a thin diagonal bank may have none).
- **A lane beside a Not Walkable frame needs about 1.4 m clear**: the 1.0 m lanes beside the side entrance's crane
  baked to nothing (the frame's mesh and the rail are each eroded by the agent's radius).
- **A gap is an edge.** A stair whose first step stands 15 cm off a deck's edge is cut off from the deck (both sides
  are eroded by the agent's radius): overlap steps and edges. Anything hanging under 1.8 m over a walk closes it, and heights are
  rounded to the bake's voxel: keep 1.95 m (a lintel 1.84 m over a floor closed a mouth in one bake, not in the next).
- **A beam right under a walked deck must be ignored, not Not Walkable**: a Not Walkable modifier on the joists cut the
  deck's NavMesh above them (fort walls: the keep gallery, the postern bridge). Give such meshes `ignoreFromBuild`.
- **A wall face level with a doorway's floor bakes as a strip of its own** and cuts the doorway (fort keep): cut the opening
  at least 0.5 m below the floor and let the floor slab run through.
- **A bank right behind a doorway stays in the bake as a phantom slope** when its cells have no inner corner to sink: a
  `NavMeshLink` that starts before the slope and ends past it carries agents (fort keep's archway).
- Sparse meshes with box colliders (e.g. barricades) leave NavMesh inside them; close it with a Not Walkable volume.
- **Every door cuts its doorway:** `Door Base/NavCut` (Not Walkable volume over the closed leaf). NPCs cross a doorway only
  by the runtime `NavMeshLink` that `DoorNavLink` builds (`Scripts/World/INTERACTION.md` → NPCs and doors). A door whose
  doorway can't be probed (no NavMesh within 1.6 m on one side) warns at play, and needs authored ends / via points.

### Camp ground

`spec-area-1-camp-ground-pass` (look: `Art/Environment/Camp/GROUND_CONCEPTS.md`). The terrain has **8 layers**, in
`CampGroundRules` order: own copies of Grass, Mud, Road (packed earth), Cobble with fixed mask maps, the Hivemind Rock,
then Trodden, WetMud, Stony (CC0; `Art/TerrainLayers/Textures/README.md`). The terrain tool takes the set from
`CampGroundPainter.LayerPaths` and paints only the first five, except along the wilds stream (WetMud banks, Stony
bed: `Area1WildsRules.StreamPaint`, far outside the camp ground window); the painter owns the last three in the camp.

- **Zones, worn lines, wet / stony spots, grass counts** live in `docs/World/Areas/area-001/camp-ground.json` (not in
  `layout.json`: the planner would drop them). Outside the zones nothing changes. Edit the file, then run
  `Paint Area 1 Camp Ground`. A broken file, layer or grass prefab changes nothing and logs what is wrong.
- **Scene measures:** walls are colliders standing in the band 0.6–1.4 m over the ground (fire stones and benches are not); a cell
  with a collider over it (hut roofs, floors, the ramp) is bare damp earth with no grass; low small renderers (beds,
  boards) block grass. Characters, `NPCs`, `Enemies`, `ArrivalSequence`, `RestrictedAreas` are ignored. Moving a hut
  or prop needs a repaint for the grass to follow.
- **Grass** is three terrain details (instance count, `detailResolution` = alphamap 1024, one measure per cell): two
  Hivemind olive clumps and `Art/Terrain/Details/GrassStraw.prefab` (the LOD1 mesh of `SM_WildGrass_L_01`, rotated
  upright: a detail prototype can't use a LOD group or a child's transform). About 1,200 clumps, 90k triangles.
- **Grass spacing:** clumps already land anywhere in their cell (`positionJitter` runs 0..1; 1 = full), so a finer
  detail grid doesn't break up even spacing. Even spacing comes from the counts: the open meadow is gathered into
  tufts with bare gaps by `CampGroundRules.Tuft` (a ~2 m world noise, mean about 1, about 23% bare). Only the meadow
  term takes it: inside the camp (packed ground) the wall strip is unchanged; at a wall foot on grass the count is the
  larger of the tufted meadow and the strip. A cell holds at most 16 clumps (`MAX_PER_CELL`, Unity's cap per cell).
  Clump sizes (`GrassKinds`, `GRASS_NOISE_SPREAD`) are written to the prototypes on **every** paint, so a change
  there only needs `Paint Area 1 Camp Ground` (reassigning the same three prototypes keeps the detail layers).
- **Grass** belongs to the painter: it refuses when the terrain's first three detail prototypes aren't its own or the
  detail resolution differs, and writes only the zones' window. The forest regions' undergrowth follows as prototypes 3-8
  (Wilds → Forest regions): kept, never written here.
- **Floors:** the `floors` list of `camp-ground.json` keeps grass off the floors of huts, hovels, canvas bays and sleeping sheds. A row is a name prefix and
  half sizes, so a floor follows its moved object; cells within `CampGroundRules.FLOOR_SPILL` (0.7 m) are cleared too, as a clump stands anywhere
  in its cell and is up to 1.3 m wide. Grass only, the paint is untouched: no scatter or decal run needed after it.
- **Hand edits:** paint or grass changed by hand in the zones is kept only once captured
  (`Capture Area 1 Camp Ground Hand Edits` → `camp-ground-edits.bin`; a stored cell wins over the rules). The file also
  holds the window's **base** (the paint before the pass: zone edges blend over it, and cells that leave the window when
  a zone shrinks get it back), **what the rules painted last time** (a capture diffs the live terrain against that, so a
  changed data file or a moved hut is never taken for a hand edit) and the hash of the last paint.
  `Paint Area 1 Camp Ground` and `Build Area 1 Terrain` **refuse while the zones have uncaptured edits**, like the height
  sculpt check. Change the data file or move things, then paint, then hand-edit, then capture.
- **A missing `camp-ground-edits.bin` on a painted terrain** is refused: restore the file from git, or run a terrain
  build to start from fresh paint (hand edits are then lost).
- **A terrain run** checks the painter's inputs before it writes anything, repaints the base from the source asset, then
  repaints the zones over it and puts captured edits back: two runs in a row give identical zones and grass. If the
  paint still fails late, the window's current paint becomes the base so the next Paint isn't blocked.
- **Restoring hand-painted camp ground after a terrain run** (below): leave the camp ground window alone, the painter
  owns it (window in `camp-ground-edits.bin`, about x −18..55, z 23..75); and widen a 5-layer saved alphamap to 8
  layers before putting samples back.

### Camp clutter

`spec-area-1-camp-ground-clutter`: about 390 small kit pieces (stones, pebbles, rubble heaps, chips, bark, straw,
charcoal, ash) as collider-free prefab instances under the scene root **`CampGroundClutter`** (outside
`Area1_Blockout`), one group per kind. Data: the `clutter` block of `camp-ground.json` (caps per kind, densities per
cell, recipes, anchors, areas; the file's `_about` explains each).

- **Sources.** Per terrain cell in the zones (zone share ≥ 0.4): the Stony weight, a rock foot (a cell next to the
  Rock layer, or a camp rock (`BrokenStretchBuilder.IsCampRock`) 0.1–0.7 m above the ground within 1.3 m) and a wall
  foot (the painter's `Measure`; wall-foot straw and chips are weighted by Stony too, so a wall on packed earth gets none). **Anchors** are scene objects found by path (fires, the fire basket, the brazier, the woodpile,
  the lean-to, goods) with a recipe of pieces round their footprint; a missing one warns and is skipped. The
  footprint is the object's bounds: an anchor piece that also holds seats or benches throws its ring onto their
  colliders, where every piece is rejected (no ash at the Stoneworks basket). Make the seats pieces of their own, or
  give the anchor a `footprint` and `underCover`. A `fire` ring with a square box collider needs a `footprint` past
  the box's corner (1.15 for a 1.3 m box): at 0.6 the Warren's fire kept 4 pieces of 23. Read the anchor's count in
  the scene after a scatter. **Areas** are
  discs with fixed counts (broken stretch, gateway, gate path, the shelf strip). Anchor and area pieces only need to
  be inside the zones' outer window: the broken stretch lies in the gap between the two zones.
- **Kept off:** covered ground (a solid collider 0.3–2.5 m overhead: shorter than the painter's 9 m, so the warehouse
  ramp high over the shelf doesn't hide it; anchors with `underCover` skip this, for ash under a fire basket),
  enclosed cells (cell pieces only), terrain holes (the cellars), the inside of any solid collider, low props, ground
  under the water top, and 0.35 m round the escort lanes (`ArrivalSequence/HutLanes`).
  The painter ignores the root, so clutter never blocks grass. The root has a `NavMeshModifier` that ignores it from
  bakes: no rebake after a scatter.
- **Stable.** Ids come from the source and slot (`c{x}_{z}.stone3`, `home-fire.ash2`, `quay-shelf-east.pebble8`); a
  rerun on the same file and scene gives identical pieces. A cell's slot keeps its piece when the density changes.
  Over a cap, anchor and area pieces are kept first, then cell pieces by a seeded rank.
- **Hand edits:** move, delete or duplicate pieces (or drop a clutter prefab in a group), then run `Capture Area 1
  Camp Clutter Hand Edits`: it stores moved and added pieces with their absolute transforms and removed ids, and
  renames added objects `hand-NNN`. The scatter puts them back and **refuses while the root differs from the last
  scatter** (beyond the capture's 2 mm / 0.2° tolerance), and refuses when the edits file is missing but the root
  holds pieces. A captured edit whose piece the rules no longer place is dropped and counted as stale in the log.
- **Scene and file go together.** A scatter or capture writes `camp-clutter-edits.json` at once but only dirties the
  scene: **save the scene right after**, and commit or revert the two together. The root carries an inactive,
  EditorOnly child `ScatterStamp <hash>` with the file's `placedHash`; when they differ (scene saved or reverted apart
  from the file) both commands refuse, because a capture would turn the old pieces into hand edits. Fix: restore both
  from git, or delete the root and scatter again.
- **The root is strict.** It must stay a root object of the terrain's scene named exactly `CampGroundClutter` (a
  duplicate or a reparented root is refused), and hold only the kind groups, the stamp and active clutter prefab
  instances (no loose objects, no piece inside a piece, no switched-off piece: delete it instead). A scatter builds
  the new root first and destroys the old one only once the new root and the file are written; it has no undo.
- **Prefabs and materials.** `Build Camp Clutter Prefabs` rebuilds the 26 prefabs from kit meshes: stones, charcoal
  and ash from `SM_Stone_Small_A_*` LOD2/LOD3, rubble from `SM_Debris_A/B/C` LOD3, bark from sticks, chips from the
  broken stretch's `Chips`, straw from `SM_Hay_02a` LOD1. Each is offset so its footprint's middle is on the origin
  and its bottom on y 0, with one LOD that culls it (stones ≈ 20 m, patches ≈ 35 m). The three own materials are
  copies of the kit stone's and are made only when missing (a hand tune survives). Ash and charcoal are **matte**: the
  kit stone's ORM map made flat ash flakes shine like glass and charcoal like metal.
- **Cost:** about 101k triangles at full detail (the log gives them per kind), static batching on; in edit mode the
  root costs well under 1 ms of render time in G1, G4 and G5. Pebbles reuse the stone prefabs and their cull, so they
  vanish at about 7–12 m, full-size stones at about 18–33 m.
- **Anchor children are keyed by name**, a repeated name by its order (`shelf-casks/SM_WoodBarrel_01a~14`): reordering
  `CellarGoods` (a Sites run) can move captured edits onto another barrel's pieces.
- Tests: `Tests/EditMode/CampClutterRulesTests`, `CampClutterEditsTests`. Captures with the refs' light:
  `CampGroundCapture.CaptureViews(folder, suffix, "G1", ...)` (poses G1–G6 of `GROUND_CONCEPTS.md`).

### Camp marks

`spec-camp-district-names-marks-post`: a limewash mark at every way into a camp district and the signpost on the square
(four arms, places of one direction on one arm: `spec-signpost-grouped-arms`).
Design: `docs/World/Areas/area-001/camp-districts.md`. Textures: `python Tools/World/build_tally_marks.py
Assets/_Game/Art/Environment/Camp/Marks` (Pillow, seeded); one alpha-tested `M_Tally_*` each, made when missing. Tests:
`Tests/EditMode/CampMarksTests`.

- **A mark is a line of sight:** `eye` (where somebody arrives) to `aim` (the wall), `on` the painted object's name. The
  tool drapes a thin mesh on the drawn boards it hits (finest LOD, no collider needed), so it follows log curves and
  overlaps. The whole run is refused, and nothing changes, when a mark is hidden behind something else, looks at nothing, or
  covers less than 85 % of its size (a window or a doorway: pick another spot).
- **`"soot": true` draws a mark dark**, for pale wood, where limewash is lost. No mark uses it today.
- **Only the ways in are marked, never every hut** (the user's word). Not a URP decal, for the reason under Camp decals.
- **Data only:** hand changes under the root are lost; the meshes live in the scene: save it after a run. Moving a marked
  hut leaves its paint in the air until the next run. Bakes ignore the root; the pole stands where the NavMesh already stops.
- **Signpost:** each board carries its arm's `yaw`. The run is refused when a board points more than 40° off its place (`MAX_OFF`) or two arms stand closer than 60° (`MIN_APART`).
- **Names:** the run fills `SignNames` (`Scripts/World/`) with each mark, board and trade sign. A board without a district (cup,
  fish) needs a `name` in the file.
- **Landmarks** (`CampLandmarks`, `spec-camp-district-landmarks`), from the same file: `poles`, `lines`, `tradeSigns`, `props`. Shapes:
  `models/district signs/Source~/build_district_signs.py` (Blender); slots map to existing materials in `CampLandmarks.Slots`.
  - A pole is lashed to a hut's **gable, its foot over 2.6 m**, never stood at a corner: the NavMesh runs 5 to 25 cm from the
    corners, so people would walk through it. `end` is the gable: 1 / −1 front / back (local Z), 2 / −2 right / left (local X, for a roof whose ridge runs across). Its `height` must be its model's: a taller one is made in the script.
  - Washing stays over 2.6 m, measured on the ground under it, and a prop off the NavMesh; the run is refused otherwise.
  - Linen, bone and tin use `M_Int_Wax`: the camp's own linen and bone come out dark grey against the sky.
  - A new landmark: count how many lane points see it before choosing its height (a metre more took the rag pole from 52 to 68 % of the square).
- **After a hut was swapped or moved, run the command again and read its refusals**: marks and poles stand by eye and gable, so a new roof or wall refuses them.
- A capture or bake can add a `UniversalAdditionalLightData` to a light in the open scene: look at the scene's diff
  before saving, and take out only the ones that weren't committed.

### Camp decals

`spec-area-1-camp-ground-decals`, routes from `spec-area-1-camp-decal-routes`: wet cart ruts on the two cart ways out
of the warehouse (`camp-cart-way` to the inner gate, `delivery-road` to the compound gate), boot prints on both and on
the walks (`wilderness-walk`, `home-yard`, `home-fire-ring`, `stage-ring`, `arrival-walk`, `gate-path`), a puddle on
each `wet` spot, an ash ring under each clutter anchor of recipe `fire` / `basket` (104 in all). Data: the `decals`
block of `camp-ground.json` (its `_about` explains each field). Pure rules in `CampDecalRules`; tests
`Tests/EditMode/CampDecalRulesTests`.

- **Routes.** A strip entry follows either a ground line (`line`: its id) or points of its own (`id` + `points`, no
  ground painted; `closed: true` joins the last point to the first, with a bend at that joint like any other; a
  ground-line entry takes neither `id` nor `closed`). A route must be cut into more than one piece (over 5 m, or with a
  bend): `LinePlacements_RunOnWithoutJumpsAndAreStable` fails on a shorter straight one. One id is one route: its ruts and prints entries must give the
  same points, or the file is refused. A
  route may leave the camp ground zones: nothing clips a decal but terrain holes and the terrain's edge. Points were
  set against a top-down capture (worn tracks, gateways); nothing checks them against walls, so after moving a hut
  or a route look at it from above. Seats and props standing on a route are fine: they draw over it. Don't put ruts
  back on `shelf-lane`: the quay and the river ramp cover it.
- **Meshes, not URP decals.** The URP Decal renderer feature (DBuffer) took the GPU down on the user's Radeon RX Vega
  (D3D12 device lost, with and without decal layers): see `Scripts/Rendering/CLAUDE.md`. Each decal is a grid of
  `cell` metres (0.25) over its rectangle, every vertex `lift` metres (0.03) over `SampleHeight` with the terrain's
  normal; a cell with a corner or its middle over a terrain hole, or off the terrain, is left out
  (a decal with no cell left is skipped with a warning). The placer refuses without an enabled `TerrainCollider` (it
  finds holes by raycast) and with a second root such as a `CampGroundDecals (1)` copy.
- **Placement.** Strips are cut into pieces of at most `segment` metres (5), one span at a time, reaching past a bend by
  the half-width × tan(half the turn) (at most 0.5 m); V runs on from piece to piece. Squares (puddles, ash) get a
  seeded turn, size (±10%) and mirror. Ids: `ruts camp-cart-way 00`, `puddle 10.40_41.30`, `ash home-fire`. An anchor
  missing from the scene warns and is skipped; a decal wholly over a hole or off the terrain is skipped. At most
  `MAX_DECALS` (365, raised for one site after another, last the Company yard) in all, **349 used**: raising it again needs the user's word.
- **Data only, no hand-edit capture.** Every run builds a new root, then destroys the old one: hand changes under it
  are lost. The meshes are stored in the scene (no asset): **save the scene after a run.** The root has a
  `NavMeshModifier` that ignores it from bakes, and the painter ignores it (`IgnoredRoots`), so decals never block
  grass or clutter.
- **Draw order: right after the terrain.** The materials are alpha blended without depth write at queue 1950–1953
  (terrain 1900, other opaques 2000+), so everything lying on the ground, however thin (pebbles, ash flakes,
  charcoal: 80 clutter pieces sit inside decals), the grass and the interaction outline draw over the marks. At 3 cm in the transparent queue (the first build) the decals painted over those
  pieces. The shader has no depth, depth-normals or shadow pass: in the depth prepass a mark would hide what
  lies under it from SSAO and the depth texture. This needs `m_DepthPrimingMode: 0` on `PC_Renderer` (with depth
  priming, opaques test Equal against the prepass and a mesh not in it never draws).
- **Cull.** A one-level `LODGroup` per decal, its size measured from its renderer, culls it at `drawDistance` (60 m,
  worked out for a 60° field of view, with the quality level's LOD bias folded in: PC has bias 2). Cost as placed:
  104 meshes, 14,884 triangles, 4 materials, about 104 draws (fewer with static batching), no extra render target or
  pass. Known limit: the drawn terrain is simplified with distance (`heightmapPixelError` 5), so far decals can sink
  into it in patches; none showed in G1/G4/G5 or along the routes. Prints are faint on pale ground: they read within
  a few metres on trodden earth and hardly at all on the Road layer.
- **Shader `Game/GroundMark`, not URP Lit** (`Shaders/GroundMark.shader`, generated from URP's `Lit.shader` by
  `Tools/Shaders/make_ground_mark.py`: rerun it after a URP upgrade). URP 17.6 Lit can't hold these materials: its
  material validation (on every import) puts a transparent material back at queue 3000 + `_QueueOffset` (−50..50;
  Lit has no `_QueueControl` in 17.6), and switches a new transparent material to *Preserve Specular*, which adds
  reflections at full strength where alpha is 0 and lights the whole mesh rectangle as a pale sheet. The generated
  shader keeps Lit's property names and forward pass, fixes the blend, depth and keywords, and has no ShaderGUI, so
  the queue set on the material stays. Materials are made only when missing and never touched afterwards.
- **Captures** (`CampGroundCapture`, and any `Camera.Render` capture from `execute_code`: set
  `ShaderUtil.allowAsyncCompilation = false` round it and render twice) turn off async shader compilation while they render: a variant not compiled yet
  is skipped by `Camera.Render` (objects vanish, their shadows stay). The first capture after a change can take a
  minute or more, and the MCP connection may drop meanwhile; the files still arrive. The first shot of a
  `CampGroundCapture.Capture` call can miss objects created in the same editor call: put a throwaway shot first.
  **`Camera.Render` in edit mode crashed the user's GPU** on the planted terrain (2026-12-22): for a view with the forest,
  enter Play, place the main camera (Cinemachine brain and canvases off) and read the Game view's image back. Take one
  throwaway shot first: new shader variants show cyan or missing plants until compiled.

### Hand-painted camp ground

The live terrain carries hand paint in the camp (Road at the centre and elsewhere) that isn't in
`StartingTownTerrain_Source.asset`, so every terrain run repaints the camp from the source asset.

1. Before a run, save the alphamap.
2. Afterwards, put back every sample outside the old and new lines of the paths you changed.
3. The Company Road is hand-painted Road through the centre, so also put back samples within 3.5 m of `company-road`
   when a changed path crosses it, or the tool's Cobble shows there.

Moving that paint into the source asset would end this.

### Site lights

Every shadowed point light a builder places (fires, braziers, always-on lanterns) goes through
`SiteLights.UseSiteShadowTier`: the **Medium** shadow tier (512 px per cube face). At URP's default High tier a
handful of point lights in view (6 maps each) overflowed the additional-lights atlas (`PC_RPAsset`, now 4096) and
URP cut every shadow in the frame to a quarter ("Reduced additional punctual light shadows resolution by 4…"). The
atlas holds 64 maps at 512 px, about 10 shadowed point lights in view. URP's `additionalLightsShadowResolutionTier`
setter throws outside Play mode: the helper writes the serialized field. A new builder light with shadows calls it
too. The furnished camp holds far more than ten: at runtime `SiteShadowBudget` keeps shadows for the nearest
(`Scripts/World/FACT_OBJECTS.md`).

A lantern that always burns in a room under the ground also goes through `SiteLights.Bury` (`BuriedLight`, out while the camera is above its
rooms; an optional second height puts it out for a camera on a level below): its shadows draw every building over it. Five of them cost the gang house 2 ms and 2,000 shadow casters at noon.

### Fires and smoke

- One table, `FireEffectBuilder.Fires`: prefab, the light's holder, drop to the coals, size, chimney mouth, hours. Every site builder calls
  `FireEffectBuilder.Dress(root, path)` before it saves its prefab, so a rebuild keeps the fires. A new hearth is a new row.
- The effect only reads its light (`FireEffect`, `Scripts/World/FACT_OBJECTS.md`): hours stay in `ClockHearth` / `ClockNightLight`. A row with
  `Hours` swaps the night light for a `ClockHearth`; `NewLight` gives one to a hearth modelled without a light.
- `SmokeOnly`: the chimney alone, for a hearth that holds a cooking station of the scene (its light would double the station's). It smokes at all hours.
- `M_Fx_Flame`'s tint is set by the builder. Less green than red × 0.7 comes out **pink** through the tone mapping, more than red comes out green.
- Kit particles (`PS_FireParticle`, a Built-in shader) read as blue-grey smoke at night: the tool switches them off.
- The kit's `SM_FireCamp_01b` prefab holds a missing script: a scene copy still tied to it warns at every load, so the tool unpacks it.
- A fire needs a `trodden` spot in `camp-ground.json`, or grass grows through it.

### Interiors

`SiteInteriors` furnishes 16 sites (tavern, timber yard, garrison, forge store, worker huts, warehouse, gang house, gang corner, guard post,
keep, east court, Warren, Stoneworks, Wretches' Shelves, the farm's house, the Company yard's tailor) from the `goods` and `containers` of their parts files, in the first four's place
commands and in `Tools/World/Furnish Area 1 Interiors`. A new site is a new `Site` entry there, with its `Parts` path from a **`const`** of its builder:
a static field would start the builder's class, whose `Slots` need `SiteInteriors`' own lists, still null (whichever class loads first decides). The huts' goods come from
`Art/Environment/Camp/models/worker hut/Source~/dress_huts.py` → `WorkerHutInteriors.json`, no model of their own.

- **Hand-owned, not in the prefab nor under its Sites root:** `Camp/<Site>/Interior/<Piece>/<kit>_<n>` and `Camp/<Site>/Chests/<name>`.
  A Sites run replaces its root whole, which would drop the seats and beds an NPC's day points at.
- **A rerun only adds what is missing.** What stands keeps its place and contents; what the file doesn't list is named, never deleted
  (after a rename in the script, delete the old one by hand). A good deleted by hand comes back: switch it off instead.
- **Moving:** a piece with walls carries its goods and new chests on the next run of the place command (a chest already standing stays). A piece of
  goods alone (`Table_Bar`, `Cot_2`…) is an empty in the prefab: move its group under `Interior`, not the piece.
- **Bake:** kit furniture (`Seat_`, `Bed_`, `Table_`, `Screen_`, `CookingStation_`, `WashStand`) is Not Walkable; the rest is ignored, with colliders
  off: its boxes are in the parts file.
- **`by: base`** in a goods entry puts the middle of the prop's drawn underside at `position`: pack pivots are anywhere.
- **Two kinds of goods in one parts file:** an entry with `by` is `SiteInteriors`'; one without is the site tool's (`NotOurs`: `Goods` under the
  piece, replaced on a rerun). The `FloorBed`s NPCs sleep in are the second kind: keep their paths.
- `Site.Approaches` holds the seats and beds whose usual side is against a wall, `ApproachPoints` a single seat no side fits (the tavern settle's inner place). Move one, and check its approach point. Any other seat whose
  approach stands in a wall or a good gets the first free side (`ClearApproaches`); no free side is a warning.
- **Hung cloaks** take one of `CloakTones` by their place, and only some rooms have one: a rope, tool or basket hangs in the others.
- **Keep a ladder's two landings clear** (`FootStand`, `TopStand`): one good there cuts the NavMesh and NPCs lose the ladder without an error.
- **Rebuilding a generated prefab renumbers its changed pieces**: scene overrides, hand children and *references into it* (an NPC's `bed`)
  become null without a word. After a rebuild run `NpcBedDataTests` and compare the scene's references with HEAD. When only the FBX
  changed (parts file identical), the prefab needs no rebuild.
- A chest whose owner has no `NPC_<Owner>.asset` is left out with a warning; run the command again once he has one.
- `ContainerPlacer.Reskin` redraws an existing chest (same object, id, contents); its old look stays on it, switched off.

- **Light** (`InteriorDaylightBuilder`, `Tools/World/Place Interior Daylight`): `Environment/LookVolumes/CampInteriors` holds one object a
  building: a look volume (`Look_CampInterior`) and a cold spot behind each window or open door (`Scripts/World/FACT_OBJECTS.md` →
  InteriorDaylight). Hand-owned: a rerun adds only the missing ones, so delete a building's object to have it placed again after moving
  its walls. `Stands` ties a light to an object's frame (huts: `HutPlaces`, from their `door`); `Small` ones cast no shadow and reach 4.5 m at
  most. A hut or den sleeps dark: only rooms with a lamp in their script are lit at night. At night the rooms live on the `NIGHT_LIGHTS` of each `Source~/build_*.py` (written to the parts file) and the builder's `Lights`.
- Doors join the NavMesh in Play only: rooms behind one read as cut off in edit mode.

### Small sites

`CampSmallSites` (model `Art/Environment/Camp/models/small sites/`, `Source~/build_small_sites.py`) keeps each graybox object with its name,
pose and collider, switches its renderer off and hangs a `Finish_*` child on it: the warehouse's flag pole, latrine, bridge and ramp rails, the two
moored boats, the rubble tip, the market counter, four hovels, a tarp, the tents' fire. A hand-edit scan skips `Finish_*`. Still boxes: the
workshop yard's oxen, the warehouse's flag cloth (the emblem is open).

---

## Ownership

Each build tool replaces only the roots it owns; anything else in the scene is hand-owned.

- **`CampGroundClutter`** (a scene root outside `Area1_Blockout`) belongs to `Scatter Area 1 Camp Clutter`; it is
  never replaced by Camp Edge or Sites (see **Camp clutter**).
- **`CampGroundDecals`** (a scene root outside `Area1_Blockout`) belongs to `Place Area 1 Camp Decals`, which
  replaces it whole on every run (see **Camp decals**).
- **`CampMarks`** (a scene root outside `Area1_Blockout`) belongs to `Place Area 1 Camp Marks`, which replaces it whole
  on every run (see **Camp marks**).
- **Camp Edge** replaces only `Area1_Blockout/CampEdge` (`outer-fence*`, `hill-palisade`, `inner-fence-*`,
  `dock-fence-*`, `compound-fence-*`, `shore-rail`, `ramp-rail`).
- **Sites** replaces `Quarry`, `Fort`, `RampGate`, `Docks`, `BridgeRails`, `Barricades`, `HuntersFire`, the camp
  interior roots, `TimberYard`, `WorkshopYard`, `Garrison`, `ShortMeasure`, `Farm`, `CampCentre`, `Walkways`, the remote-site roots
  (`Ruins`, `QuarryDressing`, `Ruins2Dressing`, `WoodCamp`, `HuntingCamp`, `Cave`, `Wilds`, `BlackFirs`, `OldBeeches`, `Halt`) and — only when not hand-owned —
  `TentCamp`.
- `Warehouse` is a Sites root whose content is an **instance of the generated warehouse prefab**
  (`Area1SitesBuilder.NewRoot(parent, name, prefab)`), plus `HoistGoods` and `CellarGoods` (the cellar's casks,
  crates and sacks, placed in the root's frame) and `QuayGoods` (the quay's and the barge's, each placed where the
  parts file's `quay.goods` says). Change the model script or
  `WarehouseBuilder`, never the instance; a hand-edit scan compares the prefab's children like any built object.
- `DockGate` is a Sites root too, an **instance of the generated dock gate prefab** seated on the lane's ground at
  the layout's `dock-gate`; without the prefab Sites builds the graybox gate there.
- `GangHouse` is a Sites root holding an **instance of the generated gang house prefab** at the pose its parts
  file gives (which must match the layout's `gang-house`, or Sites builds the graybox house), plus `Goods` (kit
  props placed where the parts file's `goods` says). `GangDock` then holds the boat alone: the deck and the pier
  are the prefab's. `WildernessGate` is a Sites root too, an instance of the generated gateway at the layout's
  optional `wilderness-gate` (a point with a `yaw`); without that prefab no gate is built.
- `CompoundGate`, `RampGate` (with `FieldsGate` under it), `QuarryGate` and `WoodGate` are Sites roots holding
  **instances of the generated camp gate prefabs** in movable pieces, seated only while the layout's feature is where
  the model was built (`CampGatesBuilder.CanSeat`); otherwise Sites logs an error and builds the graybox gate (none
  for the quarry and wood gates). `CampEdge/ArrivalGate` likewise belongs to Camp Edge.
- `Fort` is a Sites root holding an **instance of the generated fort walls prefab** in movable pieces, seated only
  while the layout's four wall lines, `fort-tower` and `fort-cart-gate` are where the model was built
  (`FortWallsBuilder.CanSeat`); otherwise Sites logs an error and builds the graybox fort.
- `PalisadeFoot` (a scene root) is **tool-owned**, replaced whole; `Environment/Rocks/PalisadeBanks` is hand-owned.
- `FortWestCliff` (the rocks on the fort's west bank), `Camp/FortKeep` (the keep's two doors) and `FortDungeon` (the rooms under the bailey) are hand-owned.
- `WorkshopYard` is a Sites root holding an **instance of the generated Stoneworks prefab** in movable pieces, seated
  only while the layout's `stone-lodge` is where the model was built (`StoneworksBuilder.CanSeat`); otherwise Sites
  logs an error and builds the graybox yard. The two ox boxes (`Oxen`) and `RubbleTip` are still built by
  `Area1Stoneworks` under the same root.
- `TimberYard/ForgeStore` is an **instance of the generated forge and store prefab** in movable pieces inside the Sites root
  `TimberYard`, seated only while the layout's `forge` and `company-store` are where the model was built
  (`ForgeStoreBuilder.CanSeat`); otherwise Sites logs an error and builds the graybox `Forge` and `CompanyStore`.
- `TimberYard/Yard` is an **instance of the generated timber yard prefab** in movable pieces in the same root, seated only while
  the layout's `timber-yard` is where the model was built (`TimberYardBuilder.CanSeat`); otherwise Sites logs an error and
  builds the graybox yard, shed, shop and clamp.
- `Farm/Barn`, `Farm/Yard`, `Farm/House` and `Farm/Fields` are **instances of the four generated farm prefabs** in movable pieces, each seated only
  while its plots are where its model was built (`FarmBuilder.CanSeat`); otherwise Sites logs an error and builds that one's
  graybox. `Farm/Herd` (the livestock prefabs) is built by `Area1Farm.BuildHerd` beside them.
- `Garrison` is a Sites root, an **instance of the generated garrison prefab** in movable pieces, seated only while the
  layout's `garrison-barracks` is where the model was built (`GarrisonBuilder.CanSeat`); otherwise
  Sites logs an error and builds the graybox (`Area1Garrison`).
- `ShortMeasure` is a Sites root, an **instance of the generated tavern prefab** in movable pieces, seated only while the
  layout's `short-measure` is where the model was built. The cellar's terrain hole and the doors come from its place command.
- `Area1_Blockout/FortSideEntrance` is **hand-owned** (placed by `Place Area 1 Fort Side Entrance`, never replaced by a
  run). While its prefab exists, Sites builds no `WorkshopYard/Hoists` (`FortSideEntranceBuilder.Stands`); that
  skip has not been through a Sites run yet.
- Sites never touches the hand-built `CampBridge`, `CompanyCliff`, `FightPit` or the root `SM_Barricade_*`. In `Docks`
  it replaces only its own parts, by name (`DeckFloor_*`, `Boat`, `MooringPost`, `MooringRope`; never rebuild
  `Walkway_*`).
- A run replaces its roots whole, with no undo, and hand edits only survive through a capture (**Hand edits**), so move
  any art out of a root and take that root out of the tool before rerunning.
- **Rebuilding a generated prefab can hand a piece's added children to the instance's root:** when a piece changes in
  the prefab, objects added under it in the scene (a `Goods` holder) lose their parent and land on the root, at its
  origin. `GangCornerBuilder.BuildGoods` removes root-level `Goods`; check the root's children after a rebuild.
- **Rebuilding a generated prefab can drop the scene's hand-moved poses:** `SaveAsPrefabAsset` renumbers objects that share a name
  (`Props`, `Colliders`). Compare the instance before and after a rebuild; `FightPitBuilder` restores them itself.
- `Area1_Blockout/CompanyYard` is **hand-owned** (placed once by `Place Company Yard`). A `FarmBuilder` site's parts file can also place kit rocks and plants
  (`rocks`, `plants` of a piece, named in the site's `Kit`): `Prefabs/World/CompanyYard/CLAUDE.md`. A piece of rocks alone passes `GuardPostBuilder.TryReadPieces`
  only with `rocksAlone`: give it from a builder that builds them, or it saves an empty piece.
- `Area1_Blockout/FightPit/Ring` is **hand-owned** too (placed by `Place Area 1 Fight Pit`, left as it stands by a rerun).
- Hand-owned roots outside the builders (`WorkSiteManagers`, `SealedPassage`, `HiddenStashQuest`, `RestrictedAreas`,
  `NpcPatrolRoutes`, `NpcRoutineSpots`, `ArrivalSequence`, enemies) are never authored by running a builder.
- **Ask before you replace:** a builder that can refuse gets a `CanBuild` called before the old root goes (`Area1Halt`, `Area1Wilds.MouthIsInAFace`): there is no undo.
  A command that places one root alone also puts its saved hand edits back (`Area1HandEdits.Apply`), and a scan (`applyEdits` off) writes no asset.
- **Keep `GameObject.Find` out of the builders:** `Run` takes its root, and anything a builder writes outside that root
  would be changed by every scan.

### Camp Edge specifics

- A panel deleted by hand comes back on the next Camp Edge run unless `layout.json` loses it too or a hand-edit capture
  saves it, so prefer changing the layout.
- Each line in `FenceIds` has its own seeded jitter, so changing one leaves the others' heights alone.
- The numbers on `Panel_NNN` count across lines, so adding length to an early line shifts every later name, and saved
  `hand-edits.json` paths must move with them. A new line goes **last** in `FenceIds` for that reason (`gang-fence`).
- `hill-palisade` is stone now: while the fort walls are seated (`FortWallsBuilder.CanSeat`), Camp Edge counts its
  panels (082–113) without building them, so every later `Panel_NNN` keeps its name. Its jitter is still drawn.
- A line can be buried less deep than the others (`LineBury`): `gang-fence` panels reach 0.4 m under their lowest
  ground, not 1.5 m, because the smuggling tunnel passes under them (`Prefabs/World/GangHouse/CLAUDE.md` → Tunnel).

- A fence may carry `leastTops` in `layout.json`: per panel along the line, the world height its top never comes under
  (null: none). `gang-fence` uses it beside the gang house's balcony.

### Palisade log walls

Every `Panel_NNN` is still the tool's box: its transform and `BoxCollider` are what the game collides with and what
hand edits pin. Camp Edge only changes what the panel **draws**: after the hand edits are applied, each standing panel
gets a wall of logs assembled from the palisade kit (`Art/Environment/Camp/models/palisade/`, built by
`build_palisade.py`; look and sizes: `Art/Environment/Camp/PALISADE_CONCEPTS.md`).

- **Per panel:** a heavier flat-topped post on its start point, ordinary logs pressed together to the next joint, two
  pole rails on the camp side, a rope lashing where a rail crosses a post. A panel with nothing running on from it
  (a line's end, a gap, a removed neighbour) also gets a closing post.
- **Corners:** the panel that ends on a joint draws no closing post there (`SharesPost`), and the rails of both are cut or carried to meet on
  the bisector (`PalisadeMesh.RailMitre`).
- **Fitted to the ground:** each log's lowest shoulder (where its point starts; the kit's sizes file gives it per
  log) stands 2 cm above the panel's box top, so the notches between points clear it too. The top line climbs to a
  taller neighbour at a joint; the high rail hangs 0.75 m under the *lower* of the two tops there, so rails meet at
  the joint and never rise above the logs. A log's foot goes 0.7 m under the lowest ground across the wall's thickness
  and never ends above the box's own bottom. The kit holds only the top metre of a log; the shaft is carried down with its U, so the
  grain keeps its scale on a 14 m wall.
- **Read from the panel as it stands**, so a panel raised or removed by hand decides its own logs. Two panels count
  as joined only while their ends are within 5 cm: one moved or turned by hand closes on its own post, and so does
  its old neighbour. A panel moved or resized by hand *after* a run keeps its old mesh, stretched with the box, until
  the next run.
- **Camp side** (rails and lashings) is decided per line from `Area1BlockoutBuilder.CampSide`: the outer ring faces the
  camp, `hill-palisade` the fort, the inner fences the Company yard, the dock and compound spurs the compound. A new
  line that is not in that table faces the camp's middle.
- **At the warehouse** the two clipped panels end without a post, 0.06 m outside the footprint, against the hall's
  round junction logs (`WAREHOUSE_LOG_CLEAR` mirrors `build_warehouse.py`).
- **Meshes** are written in the panel's local space (a panel is a scaled box) and saved as sub-assets of
  `Generated/Palisade.asset`, named `<line>_Panel_NNN`. A mesh already there is refilled, so a rerun on the same ground
  leaves the file and the scene's references byte-identical; one no panel asks for is removed. The file is about 20 MB.
- **The asset is written during the run, the scene is not: save the scene after every Camp Edge run**, and commit or
  revert the two together. A scene on disk that is older than the asset draws meshes made for other panel poses.
- **Without the kit** (no model, no sizes file or one with a size missing or not above 0, a missing
  `M_Camp_PalisadeLog`, `M_Camp_PalisadeFoot` or `M_Camp_Rope`, model and sizes a version apart) the run logs an
  error and leaves the boxes graybox; the saved meshes stay on disk, unreferenced. A hand-edit scan builds boxes only
  and writes no asset (`Run` returns before the log pass when `applyEdits` is off).
- Palisade panels are clipped at the arrival towers' walls (`Area1TerrainMath.ClipOutsideRect`, `CampGatesBuilder.TOWER_FENCE_HALF`),
  as at the warehouse. A panel wholly inside a tower is still counted, so the others keep their names (hand edits).
- `ArrivalGate` is an instance of the generated arrival gate (`Prefabs/World/CampGates/CLAUDE.md`), seated while the layout's `arrival-gate` matches the model, else the graybox towers with an error; both rails are finished by `CampSmallSites`.
- Look test on one line: `Area1BlockoutBuilder.Run(root, true, out problem, "outer-fence-3")` (internal; the other
  lines draw boxes until the next full run, their saved meshes are kept; an unknown line is refused before anything
  is rebuilt).
- Sizes (log, post and rail radii, the head's length, offsets across the wall) live in `build_palisade.py` and reach
  Unity through `Palisade.json`. The assembly's own numbers (bury depth, raggedness, rail heights) are the constants at
  the top of `PalisadeMesh`. Tests: `Tests/EditMode/PalisadeMeshTests` (a stand-in kit, no model needed).

### Palisade feet

What makes the logs look dug in. Data: `palisade-foot.json` (`styles`, `runs`, `banks`, `heaps`, `props`, `keepOut`, `kit`; its
`_about` explains each). Rules and meshes: `PalisadeFootRules` (pure, tested); scene work: `PalisadeFootBuilder`.

- **`PalisadeFoot/Feet`** (no collider, out of the bake, gone past 75 m): spoil thrown against the logs, a broken ditch lip on
  the outside faces, packing stones, scree, heaps and begun post holes. It sinks away round colliders, low props, terrain
  holes and 0.75 m round every `NpcRoutineSpots` / `NpcPatrolRoutes` point.
- **`PalisadeFoot/Banks`** (mesh collider, Not Walkable): one skin per steep bank. The terrain is a 1 m grid, so such a
  bank is a row of blades; the skin is the ground's farthest reach at each height, smoothed, plus beds of rock (all tilted
  by `DIP`) and rain-cut earth. It keeps behind buildings, but always covers the terrain: where it can't do both, the ground wins.
  A new gap of terrain showing through means the sculpt moved: rerun.
- **A bank on a line of its own** (`path` in place of `line` / `panels`): `pit-cliff`, round the fight pit's south and the boss's garden. The points
  run about a metre behind the lip, **on the plateau**: further out, the rim hides under the plateau's edge. `rim` raises rock over the
  ground behind, `cut` turns weathered rock into quarried faces with pick marks (uv.x), `lean` faces a slope too gentle for rock, `soil` is earth on
  top. End it inside a wall: beside the logs a strip of plain slope stays, and one walks up it.
- **Openings** (`wretches-bank`): the skin folds back where a room, alcove or burrow opens. Over terrain holes it follows the hill as captured
  (`WretchesShelvesBuilder.TryReadBank`), not the sunk corners. `overhang` keeps it from bulging over a deck.
  The last opening folds the foot away behind the boulder at the bank's east end: the lane beside it, by the player's hut, is one NPCs use.
- **After a bank changes, compare agent paths before and after** (`CalculatePath` to the spots near it): a foot 0.6 m from a hut's corner closed that
  lane without a warning.
- **`PalisadeFoot/Digging`**: kit props. `solid` ones keep a collider and are Not Walkable; the others have none.
- **The run logs the least height between a step it added and a panel's top** and warns under 1.55 m (3.75 m on 2026-12-25).
- **Look:** shader `Game/FootEarth` (`M_Camp_FootEarth`, `M_Camp_FootTurf` for walls on grass, `M_Camp_BankFace`). Vertex colour: r rock, g the
  ground's own layer on top, b wet, a open sky. uv.x: dressed by tools. `_PlainRock` (`M_Camp_BankRock`) is for a model without that data.
- **Rocks** (`PalisadeBanks`): `centre` is the middle of the rock, not the kit's pivot. Placed once, then hand-owned.


### Broken stretch

`CampEdge/BrokenStretch` (the collapsed 8 m at the layout's `fence-break`) is dressed by `BrokenStretchBuilder` from
`Art/Environment/Camp/models/broken stretch/` (`build_broken_stretch.py` writes `BrokenStretch.fbx` and
`BrokenStretch.json`). Look, layout rules and where the fire shows from: `Art/Environment/Camp/BROKEN_STRETCH_CONCEPTS.md`.

- **The script owns the layout.** The parts file lists every part: its mesh, where it stands in the stretch's own
  frame (x along the wall, z out of the camp), how it meets the ground (`ground`, `surface` = terrain or a camp rock,
  `span` = a log resting on two points, `strut` = a unit pole stretched between two points) and its colliders. Move
  a prop there, run the script (`blender -b -P`), then Camp Edge. `BrokenStretchLayout` is the pure placement.
- **No invisible wall.** Every part big enough to stop a person has capsule or box colliders of its own shape
  (child `Col_N`): logs, stumps, stones, the scaffold's uprights and deck, the hoist's legs, props, trestles, the
  rope line's stakes. The rope itself, the ladder, bearers, boards and chips have none. The player walks through
  the torn-out middle; nothing is on Ignore Raycast. A strut's capsule is sized for its stretched length.
- **Agents stay out of the gap**: `BrokenStretch/NotWalkable` is a strip across it (the file's `notWalkable`). It does
  not cover the work yard, because the walk from the warehouse ramp to the dock crosses the shelf.
- **Walks kept clear** (`Tests/EditMode/BrokenStretchTests` checks every collider's reach against them, in the
  stretch's frame): a 2.5 m walk from the gap to the ramp's foot (boards on the mud mark it), the walk from the
  ramp's foot west to the dock, and the ground east of the ramp that the docks' other entrance crosses. The hoist
  stands west of the gap walk, not over it: its legs lean, and narrow anything under them at head height. The new
  logs lie on the west shore (world x -3..-10, z 62-66), a place chosen by hand: the ramp's foot lands on the shelf
  at world (4, 56.2-59.7), and the east shore is the docks' other entrance. The script holds that group as one
  turned block (`SHORE_AT`, `SHORE_TURN`).
- **A part moved by hand is reset by the next Camp Edge run.** Put the new place in the script, or save it as a hand
  edit (a saved part stops following the ground).
- The log radii in the script are copied from `build_palisade.py`: change both together.
- **Rocks count as ground** only when they are the camp's hand-placed `SM_Rock*` objects (grouped under `Environment/Rocks`) outside `Area1_Blockout`
  (`IsCampRock`): a scan builds a second copy of every tool root, so anything else under a ray would differ between
  a scan and a run.
- **It writes no asset**, so a hand-edit scan runs it (without logging). Without the model, a usable parts file (a
  wrong shape anywhere in it, another `version`, or triangle counts that differ from the model's), or a material,
  the run logs an error and builds the old rail, posts and blocker.
- **Ground:** `Tools/World/Sink Area 1 Broken Stretch Ground` lowered the shelf by up to 0.3 m outside the old line
  and painted it Mud, and wrote `docs/World/Areas/area-001/broken-stretch-ground.json`: while that file exists the
  command only repaints. The hollow is in the captured sculpt, and the terrain tool paints the same patch
  (`BrokenStretchBuilder.ScarWeight` at `ScarCentre`) whenever the layout has `fence-break`, so a terrain run should
  keep both; no terrain run has exercised that yet. Hollow and paint stay where they were sunk (`SunkAt`): if
  `fence-break` moves, Camp Edge warns.
- `hand-edits.json` still holds four entries for the old `Blocker`, `Post_A`, `Post_B` and `Rail`: each run warns that
  they match nothing. Untick them in the Hand Edits window to drop them.

### Settlement hand-owned flag

`settlement-hand-owned.enabled` in `layout.json` and `layout.seed.json` makes full Sites builds skip
`Area1_Blockout/TentCamp` (site facts: `Scenes/STARTING_TOWN.md` → Worker settlement). The scoped Worker Settlement
command refuses to overwrite it. Keep this flag enabled when rebuilding unrelated sites. `hand-edits.json` cannot
preserve added child geometry, so it is not the source for finalized housing. `Area1TentCamp.TryRead` still validates
the layout's tent / fire points and builds `CampCentre`.

---

## Hand edits

`Tools/World/Area 1 Hand Edits` (`Area1HandEditsWindow`) keeps edits made inside tool-owned roots.

- **Scan** builds both tools into a temporary clone of `Area1_Blockout` and lists what differs from the live scene;
  **Save** writes the ticked rows to `docs/World/Areas/area-001/hand-edits.json` and replaces the whole file.
- Sites and Camp Edge reapply it at the end of each run, with `CampEdge/*` going to Camp Edge and the rest to Sites.
- It lives beside `layout.json`, not in it, because the planner exports a fixed field list and would drop it.
- Saved objects are pinned: they keep their stored local transform and stop following the ground themselves, though a
  saved child still moves with its parent, so a later sculpt can leave them floating.
- Rerun the tools after a sculpt or layout change, before you hand-edit, because a scan treats any stale object as
  moved. New height-only rows (position y and scale y, as a panel's height comes from the ground) start unticked for
  that reason, so tick the ones you moved yourself.
- Only transforms and existence are compared: materials, components and a disabled object aren't kept.
- A renamed or reparented object reads as removed plus added, so saving deletes the built original. An object added
  inside a tool root is listed as lost and can't be saved, so move it out of the root.
- **Before any Sites run, search `Area1_Blockout` for prefab instances that the builders don't create, and move them
  out first.** A run gives no warning: the hand-built stage deck under `CampCentre/Stage` was lost this way in the gang
  house run and restored outside it (`spec-restore-camp-stage-kit`; the generated camp square has replaced it since).
- Saved edits with no difference in the scene stay listed and ticked: untick them to drop them.
- Each moved entry also stores where the tool built it, because generated names like `Panel_140` count across lines and
  shift with the layout: a run warns when that changes. A removed entry has no such check.
- An edit doesn't reach what was built from it, so pinning `GangHouse/GangDeck` leaves `GangDock` at its built height.
- A part of a prefab instance can't be destroyed, so a removal switches it off.
- A scan can mark the scene modified, because it builds a clone there.
- A broken file stops a run before anything is destroyed, and a path that no longer resolves only logs a warning.
- **Index-named objects are pinned by name, not by what they stand for.** `Barricades/NotWalkable_N` follows the
  scene's root order: removing a hand-placed `SM_Barricade_*` renumbers the rest, and a saved edit then moves
  another barricade's volume. Untick those rows before removing a barricade.

---

## Grading tools

Both live in `Area1FortRamp` and grade the **live** terrain; capture the sculpt after each.

**`Tools/World/Grade Area 1 Fort Ramp`** grades along `path-fort-ramp` (site: `Scenes/STARTING_TOWN.md` → Fort hill),
from its `foot` to `head` heights in the layout.

- Those heights live in the layout because sampling them from the ground shifts them by a few centimetres each pass.
- A heightmap sample's grade comes from its nearest point on the line, so sharp bends tilt the road: keep them rounded.
- The tool only reshapes ground around the current line, so moving it leaves the old cut in the sculpt: smooth that by
  hand first. Then regrade, capture, run Terrain, Camp Edge and Sites, and rebake.

**`Tools/World/Grade Area 1 Goat Track`** grades `path-goat-track` (site: `Scenes/STARTING_TOWN.md` → Quarry and
Ruins 2) from its per-point `heights`.

- Steepest segment 35° max, warns over 40° on any 2 m run; a `drops` segment is left out of both checks (it measures
  33.2°, 33.4° max).
- Paints it in Mud and clears trees, and cuts a pit behind each drop down to the foot height (7 m deep, 12 m wide,
  starting 1.5 m past the ledge) as a clean landing floor.

---

## Climbability

- **Ground over 45° stops the player** (since 2026-12-26, `SlopeSlide`): he slides off it and can't jump from it, however he
  holds jump. A terrain face can be one-way on its own. NPCs aren't concerned: the NavMesh decides for them.
- **What still gets him up is footholds:** boulders, ledges and roofs with a top under 45°, within a jump (about 1.2 m up)
  of each other. Look for them when a place must stay closed (the cave mouth's boulders lead to y 17).
- **No new invisible walls** (the user's rule, 2026-12-17): close a place with a steep face or something visible, or leave it
  open and let a restricted area guard it. `Quarry/RuinsRing`, the seals of `Quarry/CleftBlocker` and `PassBlocker` are older.
- Don't prove a player can't climb with a heightmap flood fill or slope checks: they gave a false pass here. Prove it with
  the real `PlayerController` body (pattern: `SlopeSlideTests`), searching from every spot it reaches by walks and jumps. A
  bare `CharacterController` still climbs.
- Ground slope, not path grade, decides what the player can climb, so check reachability against surface slope.

---

## One-shot authoring commands

These author hand-owned geometry once; they are not part of the run order.

- **The two Mafia commands below describe graybox that no longer stands** (replaced by the boss's compound and the
  gang corner, 2026-12): don't run them. Kept for history until `Area1MafiaBlockout` is removed.

- **`Tools/World/Rebuild Mafia Quarters`** moves `TentCamp/MafiaZone/MafiaQuarters` to fixed coordinates and replaces
  its children. It refuses when another solid collider stands inside the wall footprint, a coarse check that does not
  cover the roof overhang, the doorstep or `GapBoards`; rerunning it discards hand edits made inside the root.
- **`Tools/World/Author Mafia Buildings And Overlooks`** (`Area1MafiaBlockout.cs`) is a one-time additive authoring
  command with grouped Undo. It refuses if any of its five roots exists and requires both settlement ownership flags.
  Do not remove roots just to rerun it: edit the saved geometry by hand. Its `QUARTERS_*` constants describe the
  original small hut, not the rebuilt hall (`HALL_*`). It never saves or bakes automatically. Navigation uses the
  existing `Terrain_StartingArea` surface and asset-manager bake path.
- **`Tools/World/Sink Area 1 Broken Stretch Ground`** (`BrokenStretchBuilder.SinkGround`) is done: see **Broken
  stretch** → Ground. It refuses outside the Area 1 scene.
- **`Tools/World/Dress Home Yard`** (`HomeYardDresser`) rebuilds `PlayersZone/HomeYardDressing` (every home-yard prop,
  both night lights, the tarp bay, the lean-to, the east yard tarps, the drying line and the mud boards): rerunning asks first, then discards
  hand edits inside it with no undo; rebake afterwards. It refuses unless both huts are unscaled `WorkerHut_Home`
  instances. The east yard tarps hang from huts `worker-hut`, `worker-hut-06` and `worker-hut-05` and the lean-to from
  `worker-hut-02`: run `Replace Graybox Worker Huts` first, or the east yard tarps are skipped with an error (their graybox tarps then stay on) and the lean-to keeps its old graybox tie line with a warning. It doesn't place Hobb's bed (hand-owned `PlayersZone/HobbsBed`). Tarps and ropes are generated by
  `CampClothMesh` and saved under `Art/Environment/Camp/Generated/` (same assets reused on every run). At the end it
  warns for every solid collider in the dressing within 0.7 m of an escort lane (`ArrivalSequence/HutLanes`); the
  card game, trunk and doorstep props from the first pass are listed every run (known, the escort walks round them).

- **`Tools/World/Place Area 1 Canteen`** (`CookhouseBuilder.Place`) edits the hand-owned `TentCamp/Canteen` and other
  hand-owned objects by design (`RestrictedAreas/RA_CookhouseStore`, `NpcRoutineSpots/Spot_Cook_Night`, `Cook`,
  `KitchenHand`, `CookingStation_Fireplace`, `Decor/SM_cartB_a1`, the children of `Camp/Canteen`): it is
  an authoring command, not a builder, so it uses `GameObject.Find`. Rerunnable; it cuts the live terrain on its first
  run (capture the sculpt), never saves and never bakes. What it replaces: `Prefabs/World/Cookhouse/CLAUDE.md`.

- **`Tools/World/Place Warehouse Cellar`** (`WarehouseBuilder.PlaceCellar`) cuts the terrain holes over the cellar
  under the warehouse and over its side room, rebuilds the hand-owned `RestrictedAreas/RA_WarehouseCellar` (the
  warehouse guard's, at all hours, with child boxes for the side room and its passage) and the child boxes
  `RA_Warehouse/TallyRoom` and `RA_Docks/Quay` (each takes its parent's owner and hours), so it uses
  `GameObject.Find`. It refuses without `RA_Warehouse` or `RA_Docks`. Rerunnable; it refuses when the scene's `Warehouse` root stands more
  than 5 cm from where the model was fitted, never saves and never bakes. A hole is not a height: the sculpt
  capture does not hold it, and the terrain tool cuts it again itself. Contract:
  `Prefabs/World/Warehouse/CLAUDE.md` → Cellar.

- **`Tools/World/Place Area 1 Gang House`** (`GangHouseBuilder.Place`) lowers the live terrain under the gang
  house's deck and the lake side of its basement, opens the terrain hole over the basement, deletes the scene
  roots named `SM_Barricade_*` in the old wilderness opening and moves the hand-owned
  `TollGates/TollGate_Wilderness` into the gateway, so it uses `GameObject.Find`. Rerunnable; it refuses when the
  smuggling tunnel no longer meets the opening in the warehouse cellar's side room, never saves and never bakes.
  Contract: `Prefabs/World/GangHouse/CLAUDE.md`.

- **`Tools/World/Replace Graybox Worker Huts`** (`WorkerHutRollout`) edits the hand-owned `TentCamp` by design: it
  deletes each graybox hut it swaps (one undo step, no save, no bake) and never moves one. It measures plots with
  `Physics.OverlapBox` in edit mode, so it calls `Physics.SyncTransforms()` first; inactive objects are not seen.
  Order for the camp: `Build Worker Hut Kit Prefabs` → `Replace Graybox Worker Huts` → `Dress Home Yard` → rebake.

- **`Tools/World/Place Area 1 East Court`** (`EastCourtBuilder.Place`) edits the hand-owned `TentCamp/PlayersZone`
  and `Camp/WallRun` by design, so it uses `GameObject.Find`. Rerunnable: an existing `EastCourt` root and pieces
  moved by hand stay as they are; goods and beds are rebuilt. Never saves, never bakes. Contract:
  `Prefabs/World/EastCourt/CLAUDE.md`.

- **`Tools/World/Place Area 1 Gang Corner`** (`GangCornerBuilder.Place`) edits the hand-owned `TentCamp/MafiaZone`,
  `SmugglersTunnel/KetchBed`, Ketch's bottle, `Spot_Silas_Night`, `Spot_Cassius_Night`, `Brann_GangFireSpot` and
  `RA_BossCompound` by design, so it uses `GameObject.Find`. Rerunnable: an existing `GangCorner` root and pieces moved
  by hand stay; goods and seats are rebuilt; the bed and the spots are put on their pieces. It opens the cellar's
  terrain holes, and refuses before any change when those holes don't fall on the terrain's cells, when the boss's
  `House` piece is not over the cellar or still has its old `Rail_Cellar_*` (a boss prefab built before the stair was
  removed), or when the `Cellar` piece was moved. Never saves, never bakes. Contract:
  `Prefabs/World/GangCorner/CLAUDE.md`.

- **`Tools/World/Place Area 1 Warren`** (`WarrenBuilder.Place`) edits the hand-owned `TentCamp` (`PlayersZone`,
  `WretchesCorner`) and removes `Area1_Blockout/Latrine (1)` by design, so it uses `GameObject.Find`. Rerunnable: an
  existing `Warren` root and pieces moved by hand stay; goods and beds are rebuilt. It changes no terrain, never
  saves, never bakes. Contract: `Prefabs/World/Warren/CLAUDE.md`.

- **`Tools/World/Place Area 1 Wretches Shelves`** (`WretchesShelvesBuilder.Place`) edits the hand-owned
  `TentCamp/WretchesCorner` and `PlayersZone` by design, so it uses `GameObject.Find`.
  Rerunnable: an existing `Shelves` root and pieces moved by hand stay; goods and beds are rebuilt; the two huts are
  moved on the first run only. The bank's face round the rooms is `PalisadeFoot`'s (`wretches-bank`).
  It opens the holes and sinks the corners that touch only hole cells (a height edit: capture the sculpt), refuses
  when a rim has moved since the ground capture or when a hole cell lies under a `CampEdge` panel's box, never
  saves, never bakes. Contract: `Prefabs/World/WretchesShelves/CLAUDE.md`.

- **`Tools/World/Place Area 1 Fort Side Entrance`** (`FortSideEntranceBuilder.Place`) creates the hand-owned
  `Area1_Blockout/FortSideEntrance` on the world's origin and deletes `WorkshopYard/Hoists`, so it uses
  `GameObject.Find`. Rerunnable: an existing root and pieces moved by hand stay. Never saves, never bakes. Contract:
  `Prefabs/World/FortSideEntrance/CLAUDE.md`.

- **`Tools/World/Place Area 1 Fort Keep`** (`FortKeepBuilder.Place`) opens the keep's two terrain holes and sinks their inner
  corners (a height edit: capture the sculpt), hangs the two guardroom doors under the hand-owned `Camp/FortKeep`, and builds
  `RA_FortKeep` and `Environment/LookVolumes/FortKeep` only when they don't exist (delete the look volume to rebuild it;
  `Reset Fort Keep Restricted Area` for the area). Everything is checked first: a moved, turned or switched-off `Keep` or
  `Underkeep` is refused by name. Never saves, never bakes. **`Place Area 1 Fort West Cliff`** stands the rocks once and never
  touches them again. Contract: `Prefabs/World/FortWalls/CLAUDE.md`.

- **`Tools/World/Place Area 1 Fort Dungeon`** (`FortDungeonBuilder.Place`) stands the hand-owned `Area1_Blockout/FortDungeon`, opens its stair's
  terrain hole (sinks corners: capture the sculpt), splits `Environment/Water_Volume` and the two `NotWalkable_*` volumes round the hill,
  and builds the areas, look volumes and spots that are missing. It refuses while `Underkeep` still has its old bars, or when a fixed piece was
  moved. No undo, never saves, never bakes. Contract: `Prefabs/World/FortDungeon/CLAUDE.md`.

- **`Tools/World/Place Area 1 East Shore`** (`EastShoreBuilder.Place`) edits the hand-owned `Environment/Rocks` by
  design, so it uses `GameObject.Find`. The rocks and the bank's new heights are laid once, while
  `EastBank/Layout_EastShore` is missing: after that a change to a rock, the bank, the shelf or the ramp in the plan
  does not reach the scene. Move the rock by hand and write its new place in the plan. It refuses on a bad plan, a missing asset, uncaptured
  heights, or rock groups standing without the marker; never saves, never bakes.
  New ground must ease out before the plot's border (`PLOT_EASE`), or a sheer step stays in the lake bed.
  Measure the ramp on the terrain, not in the plan: samples lie
  about 1 m apart, and a plan of 24° came out at 37° where the shelf cut into the ramp. Tests: `EastShoreRulesTests`.
- **`"keepCobble": true` on a zone** leaves the cobbles already painted there as they are, under its lines and spots too (the Company
  road through `camp-square` and `inner-gate`). A worn line there clears the grass but doesn't show: where feet should have worn the
  road's edge to earth, give the spot a small zone of its own without it (`inner-gate-guard`).
- **A new stony zone takes clutter from the rest of the camp** (a zone with `"clutter": false` in `camp-ground.json` takes none:
  painted, but no rule stones or pebbles; the fort keep's two zones use it): stones and pebbles already sit at their caps, so each
  new one drops a cell piece elsewhere unless the caps rise with it. The caps add up to 1,252 of the 1,260
  `CampClutterRules.MAX_TOTAL` allows (raised from 900 site by site, on the user's word, last for the timber yard; 1,195
  pieces placed). **A cap is taken over the candidates, before the scene rejects any**: four new
  straw candidates under a cap one above the count placed dropped two straws of other sites: run a trial scatter, set each cap just above what it used, and compare the pieces before and after by id
  to prove no other site lost one. `CampClutterRulesTests.Parse_RefusesBrokenData` holds a total over the guard. Beside big rocks it also gets wall-foot straw and grass (a rock's collider
  counts as a wall): delete those and capture. Rock-layer paint left from an old cliff stays through a repaint
  (`CampGroundRules.Weights` keeps it): paint it over, then capture.

Site facts for all of them: `Scenes/STARTING_TOWN.md` → Gang corner and the boss's compound / Home yard art pass / Hut rollout.

---

## Play tests

- Set `Application.runInBackground = true` in one call, then test in the next: `Time.frameCount` stays at 2 for the rest
  of the first call.
- **The main camera is a child of the player:** for a capture from a chosen point, move the player first, then the camera, on every update
  (Cinemachine brain, `PlayerController` and canvases off). The other way round the view is off by the player's move.
- **A test that holds a move key while the player walks up to a ladder, door or seat cancels that walk:** press it once the climb has begun.
- **Random pushes miss climb routes.** To prove no roof or prop gives a jump over a wall, search every standable surface
  (a grid of rays, then jumps of the player's reach, about 1.55 m up, between neighbours): it found chains of props and
  roofs that held-jump pushes did not (garrison). **Search the terrain's own places too, and more than the highest point of each collider**: a search over
  highest points alone missed the way from the Company yard's rocks onto the fort's cliff, which lands on a slope.
  **Search again with the new thing switched off, then with the old rocks off too:** a way that is still there is not the new thing's, and moving it closes nothing.
- **Place the player about 3 s after Play starts:** the arrival's start overwrites an earlier placement.
- Agents walk up a deck's unrailed end that the player can't climb (a 0.47 m porch): rail it, or close it in the bake.
- Walk the player by `CharacterController.Move` along NavMesh corners, and start inside the opening, because camp props
  snag a simple walker.
- Include run-offs from high ground as well as pushes at the wall.
- **Edit-mode walk harness** (no Play needed): a temporary `CharacterController` (radius 0.3, height 1.7, step 0.3,
  slope 45, skin 0.08, centre y 0.9) moved by `Move` at 1/60 s steps toward waypoints, gravity −9.81, jump 5 when a
  climb test holds jump; call `Physics.SyncTransforms()` after a run, stop a walk after 2 s without progress and report
  how far it got. It found every snag of the cave stream pass (a lip, a deck, a post, a bank).
- `Tools/World/area_views.py` runs with `python`; `python3` on this machine lacks its packages.
- Test sealing (cleft blocker) in play mode: edit-mode paths go through the cleft.

---

## Checklist — before / after an Area 1 tool run

1. Capture the terrain sculpt if you sculpted (and before changing `fight-pit` / `FightPit.Offset`), and the camp ground
   hand edits if you painted in its zones.
2. Save the alphamap if the run touches hand-painted camp ground.
3. Move any art out of a tool-owned root (or save it as a hand edit) — the run replaces the root with no undo.
4. Keep `settlement-hand-owned.enabled` on.
5. Run Terrain → Camp Edge → Sites; restore hand paint.
6. Rebake with `NavMeshAssetManager.StartBakingSurfaces` on `Terrain_StartingArea`; recheck spots listed in
   `Scenes/STARTING_TOWN.md` for the sites you moved.
