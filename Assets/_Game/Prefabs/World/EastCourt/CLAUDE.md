# CLAUDE.md — Assets/_Game/Prefabs/World/EastCourt

> Loaded when Claude accesses files in this folder. The generated east court of `TentCamp/PlayersZone`
> (`spec-area-1-east-court-hut-family`): bunkhouse, twin hut, long hut, sleeping shed, yard fire, gateway, hidden
> passage and two roof variations, in movable pieces. Look, build brief and *As built*:
> `Art/Environment/Camp/EAST_COURT_CONCEPTS.md`. Piece model: `Prefabs/World/Fishery/CLAUDE.md` and the guard post.

---

## Pipeline

`Art/Environment/Camp/models/east court/Source~/build_east_court.py` (loads the warehouse's script as its library)
→ `EastCourt.fbx` + `EastCourt.json` → `Tools/World/Build East Court Prefab` (`EastCourtBuilder.Build`) →
`EastCourt.prefab` → `Tools/World/Place Area 1 East Court` (`EastCourtBuilder.Place`) → rebake → the ground
(paint, scatter, decals). The script is the only source of sizes and of each piece's first pose. In a Blender
session: `runpy.run_path(path, run_name="east_court_lib")`, then `ns["main"]()`.

- **The district's wood** (`DistrictWoods`, bark): the library's wood slots are remapped to `M_Camp_BarkBoard` / `M_Camp_BarkFrame`; parts named
  `Cloth`, `Bark` take `M_Camp_Tarp`,
  `M_Camp_PalisadeLog` (`EastCourtBuilder.PartMaterials`).
- **Pieces** (`Root/Pieces/<name>`, 19; about 22,200 triangles): `Bunkhouse`, `TwinHut`, `LongHut`,
  `SleepingShed`, `Fire`, `Firewood`, `LanternPole`, `Woodpile`, `ChoppingBlock`, `Barrel_Shed`,
  `Barrel_LongHut`, `Gateway`, `Passage`, `Gap_LongTwin_W/E`, `Gap_Bunk_W/E`. Each
  carries its meshes, colliders, Not Walkable volumes and lights, built by `GuardPostBuilder.BuildPiece`.
- **Lights:** the fire, the pole's lantern and `ShedLantern` in the sleeping shed (black at night without it), all `ClockNightLight`.
- **Nothing a player uses is modelled.** Beds and doors are the game's prefabs, placed by the place command: the
  shed's three beds are `Bed_FloorPallet` (listed as goods of `SleepingShed`, kit name `Bed_FloorPallet`), the door
  of `worker-hut-13` is `Poor small door`. Never model a door leaf or a bed that looks usable into a piece
  (`EastCourtPrefabTests.NothingAPlayerUses_IsModelled…`). The bunkhouse's and the huts' pallets are plain furniture.
- **Goods** (`<piece>/Goods`, rebuilt on every place run, out of the bake): a bowl (kit prop), the
  straw on floors (`Clutter_Straw` prefabs at 0.4–0.5: modelled straw read as striped boards) and the floor beds.

## Place command

An authoring command on the hand-owned `TentCamp` (it uses `GameObject.Find`); rerunnable, never saves or bakes.

- Removes the ten graybox huts, `worker-tarp-south` and `Fire` it replaces, and `Camp/WallRun/SM_Wall_A (1)` and
  `(2)` for the gateway. Only on the run that opens the wall it shifts `SM_Cart_02`, `SM_Crate_02` and
  `SM_crateLogs` aside.
- Instantiates the prefab as `PlayersZone/EastCourt` when absent; an existing root and its hand-moved pieces are
  left as they stand.
- Rebuilds every piece's `Goods`, and hangs `worker-hut-13/Door` (a child of the hut, so it follows it): unlocked,
  no key, no owner, save id `area1-east-court-hut-13-door`, fitted to the variant's doorway
  (`WorkerHutKitBuilder.TryGetVariant`). An existing door is only put back in the doorway. **Rebake after the
  first run:** the door's `NavCut` closes the doorway and NPCs cross by its runtime link.

## Known limits

- **The yard round the fire is a sunk square** (floor y −0.38, 0.85 m under the court; `Prefabs/World/Groundworks/CLAUDE.md`). `Fire` and `Firewood`
  stand on its floor (`SQUARE_DROP` in the script). **People sit on the lining itself** (`spec-east-court-ledge-seats`): eight `Seat_PitLedge` under the scene's
  `Camp/EastCourt/Seats`; the loose log seats and the stool are gone. `ChoppingBlock` moved to the open yard south of it (13.2, 13.2): between the
  woodpile and the lining there is no room for a man on the NavMesh. These poses were written into the prefab in place, without a rebuild.
- The shed's west bed (17.2, 10.9) is Nando's NPC bed: its `NpcApproach` (north side, on the NavMesh) and `NpcSleepAnchor`
  are scene children added by hand (spec-arena-fights-4-one-fight), copied from `KetchBed`. A rerun of the place command
  that replaces the beds drops them: add them again.
- The middle (18.92, 10.90) and east (20.63, 10.90) beds are the crowd workers `CampWorker_Quarry` / `_Timber`'s, wired
  the same way (spec-camp-worker-roster): approach at the foot (local (−0.95, 0.03, 0)), anchor (0.2, −0.82, 0).
- The three small huts of the court (13, 14 (2), 15) are not in this prefab: `Hut_Log_*`, `Prefabs/World/Huts/CLAUDE.md` → District huts.
- The twin hut's east room opens north, onto the lane: the long hut stands before its south wall.
- The gateway's clear way is about 2.2 m: `Flag_3`'s pole and the log crate stand in its south part.
- `YardFire`'s light sits 1.5 m up: at fire height the stone ring shadows the yard.
- **No pot on this fire**: of the five district fires only Washing Yard's has one (`docs/World/Areas/area-001/camp-districts.md`). Its own thing is `Firewood`, a cartwheel on a
  wood stack in the north-east corner of the square (18.85, 21.31); the district's landmark is the wheel on `LanternPole` (5.5 m).
- What the script no longer draws is still drawn into a throwaway `Mesh(self.rng)`, or every later piece changes shape.
- The landmark change was made by hand in the prefab (`LoadPrefabContents`: collider, new piece, meshes from the FBX), not by a rebuild:
  the scene's bed anchors and references stay.
- The clutter anchor on `Fire` uses footprint 0.8: the ring's box collider (0.62 half) rejects pieces nearer.
- `EveryDoorway_…StandsClear` tests the prefab alone: it does not see a doorway shut in by another piece. Ask the
  NavMesh for a path into every room after a layout change.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/EastCourt/Interior` and `Camp/EastCourt/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The bunkhouse, twin hut and long hut have eight `Bed_WorkerPallet`; the shed's three floor beds stay the place command's.
