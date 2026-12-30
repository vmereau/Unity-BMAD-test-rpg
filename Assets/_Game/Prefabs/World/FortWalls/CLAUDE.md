# CLAUDE.md — Assets/_Game/Prefabs/World/FortWalls

> Loaded when Claude accesses files in this folder. The generated Area 1 fort walls (`spec-area-1-fort-walls`): the
> stone curtain wall with its wall-walk, the keep, three low towers, the cart gatehouse, the postern bridge, two
> stairs and the breach, in movable pieces. Look, build brief and as built:
> `Art/Environment/Camp/FORT_WALLS_CONCEPTS.md`. The hollow keep, the dungeon under it and the rock face on the west
> bank (`spec-area-1-fort-keep-interior`): `Art/Environment/Camp/FORT_KEEP_CONCEPTS.md`.

---

## Pipeline

| Step | What | Writes |
|------|------|--------|
| `Tools/World/Capture Fort Ground` | World heights of the hill (x −8..56, z −77..−26, 0.5 m) | `Art/Environment/Fort/models/fort walls/Source~/fort_ground.json` |
| `Art/Environment/Fort/Source~/make_fort_textures.py` (`python`) | The stone textures no pack has (tileable coursed masonry, a plain dressed face, the worn old stone) | `Art/Environment/Fort/Textures/T_Fort_*` |
| `models/fort walls/Source~/build_fort_walls.py` (Blender: `runpy.run_path(path, run_name="fort_lib")`, then `main()`; or `blender -b -P`) | The model, fitted to the ground capture and to the layout's lines | `FortWalls.fbx`, `FortWalls.json` (parts file), `Source~/FortWalls.blend` |
| `Tools/World/Build Fort Materials` | `M_Fort_*` (URP Lit), each made only when missing | `Art/Environment/Fort/Materials/` |
| `Tools/World/Build Fort Walls Prefab` | The prefab from the model and the parts file | `FortWalls.prefab` (this folder) |
| `Tools/World/Build Area 1 Camp Edge`, then `Build Area 1 Sites` | Camp Edge leaves the `hill-palisade` panels out; Sites seats the prefab as the `Fort` root | the scene |
| `Tools/World/Place Area 1 Fort Keep` (`FortKeepBuilder`) | What the prefab can't hold: the two terrain holes, the two doors, the restricted area and the look volume when missing | the scene, the terrain (capture the sculpt after) |
| `Source~/west_cliff.py` (`python`, reads `fort_ground.json`) → `Build Fort West Cliff Prefab` → `Place Area 1 Fort West Cliff` (`FortWestCliffBuilder`) | The rock face: 36 kit rocks | `FortWestCliff.json`, `FortWestCliff.prefab` (this folder), hand-owned `Area1_Blockout/FortWestCliff` |
| Rebake (`Editor/World/CLAUDE.md` → NavMesh bake), save the scene, then the ground (paint, scatter, decals) | | |

The script is the only source of sizes and of each piece's first pose (the constants of its first block). It loads
the warehouse's script as a library (mesh helpers, timber and iron materials, FBX export) and reads the four wall
lines, `fort-tower` and `fort-cart-gate` from `layout.json`. A layout change to one of those: capture the ground if
the hill changed, run the script, build the prefab, run Camp Edge and Sites, rebake. The keep's inside and the underkeep
are in `Source~/fort_keep.py`, which `build_fort_walls.py` loads: run the latter.

## Frame and contract

- **Frame:** the prefab's is the world's, unturned, its origin at world (25, 10, −52) (the plateau; `centre` and
  `baseWorldY` in the parts file). Every piece stands unturned too, at a point of its own on the plateau.
- **Seating:** `FortWallsBuilder.CanSeat` is true only when the prefab exists, the parts file reads and every point
  of the layout's `fort-wall-north` / `-east` / `-west` / `hill-palisade`, `fort-tower` and `fort-cart-gate` is where
  the model was built (5 cm). Otherwise Sites logs an error and builds the graybox fort, and Camp Edge builds the
  hill palisade as before. The model's lines are longer than the layout's (the north line runs on to the postern,
  the east line starts there): only the layout's points are checked.
- **Camp Edge:** `hill-palisade` stays in `FenceIds` and in the layout. With the fort seated its panels are counted
  (082–113) but not built, so every later `Panel_NNN` keeps its name.
- **Materials** are mapped by Blender material name: `Wh_*` to `M_Camp_*` (the warehouse importer's map), `Ft_*` to
  `M_Fort_*` (`FortWallsBuilder.OwnMaterials`). A new material in the script needs a row there.
  `M_Fort_Masonry` is the one wall stone; `M_Fort_MasonryNew` / `M_Fort_DressedNew` (a paler back, artwork C4) are no
  longer used by the model (`NEW, DRESSED_NEW = OLD, DRESSED` in the script: the user asked for one stone all round); `M_Fort_Ancient`
  and `M_Fort_AncientBand` are the cave's cut stone and inscription textures tinted blue-grey.
- **Masonry is mapped continuously** along a wall (2.5 m per tile, `MASONRY_TILE` = `TILE` in the texture script), so
  courses run on from stretch to stretch; ancient blocks and dressed stones are modelled boxes.
- **Wall-walk** at world y 14.5, 1.27 m clear between the parapet (outer side; merlons to 16.3, one box collider per
  stretch) and the inner pole rail (0.95 m; stops a walk, a held jump clears it). Walls 1.8 m thick.
- **Ways up:** `Stair_West` (foot (1.1, −46.5), climbing north) and `Stair_South` (reaching the walk at x 28.9,
  climbing west): 18 steps of 0.25 × 0.42 m, walked on a ramp box through the treads' middles (`Stair_Walk`); from the
  walk, two unlocked doors lead into the keep's guardroom.
- **One circuit:** the keep stands on the north-west corner and would cut the walk in two, so a timber gallery
  (`KEEP_GALLERY` 1.3 m, part of the `Keep` piece) goes round its inner corner from the west walk to the north walk.
  The postern bridge, the gatehouse platform and the breach's scaffold deck close the rest of the loop for the
  player; agents take everything but the scaffold deck (no NavMesh on it).
- **Gatehouse join:** the hill line meets the gatehouse at about 40°, so the last back stretch (in `Wall_Back_4`) runs
  1.6 m into the pier (`GATE_JOIN_BODY`: further and its corner stands in the cart passage), its top 4 mm under the
  walk; the platform's end wall is its parapet. The two board roofs (gatehouse, hoarding) carry pitched box colliders.
- **Gatehouse:** passage 5.5 m wide, 3.4 m high; the leaves stand open against the passage's sides (colliders, a Not
  Walkable volume each). The wall-walk crosses the platform over the passage; a door leads onto the timber gallery.
- **Postern:** the hand-built ruin pillars (`CompanyCliff`) keep their place; the piece is the timber bridge that
  joins the two wall ends at the walk's height, on four legs, with one lantern under its outer side (no stone).
- **Base:** the ancient base stands 1.5 m over the plateau (top y 11.5) under every wall, inside and out, and under
  the towers; in the breach it is broken down to the plateau (`BREACH_BASE`).
- **Breach** (x 48.8, z −45.4..−40.6): the lowest stub (y 10.5) is two steps under 0.3 m from the bailey, between two
  scaffold poles; outside it the bank drops 6 m. The scaffold's upper deck (y 14.4) joins the two ends of the walk.
  A Not Walkable volume keeps agents out of the gap.
- **Lights** (`ClockNightLight`; the keep's and the underkeep's are listed below): two fire baskets at the gate, the postern lantern, one lantern per stair head,
  the upper room's north arrow loop (`windows` in the parts file: a glow quad; the watch room's windows are open, so they have none).

## The keep and the underkeep

- **Keep:** 8 × 8 m at (0.8, −31), rooms 6 × 6 m. Floors at y 5.2 (undercroft), 10 (store), 14.5 (guardroom, level with the
  wall-walk), 17.95 (upper room), 21.4 (watch room), 24.8 (roof); top 26.6. Its foot is a podium of old cut blocks
  (`M_Fort_AncientWorn`) up to y 11.5.
- **Underkeep:** floor y 0.3. Ladder foot (2.6, −29.2) → corridor (x 2..3.4) → room (x 1.2..8.2, z −43.5..−36.5, a gateway
  in its east wall: the dungeon's gate, `Prefabs/World/FortDungeon/CLAUDE.md`) → passage → archway (front x −3.2, z −41.3..−38.7, crown y 3.9). The
  iron gate is a shape hung at y 2.75: no lever, it never moves.
- **Six ladders** (`ladders` per piece in the parts file, built by `CampGatesBuilder.BuildLadder`): iron up to y 10, hut wood
  above. No two hatches in line, so a fall is one storey. Drop, climb and NavMesh rules: `Scripts/World/Ladders/CLAUDE.md`.
- **Terrain holes** (`holes` in the parts file: x, z, x, z on whole hole cells, then the height the inner corners are sunk
  to): inside the keep's walls and behind the archway. `Area1TerrainBuilder` cuts them again on a terrain run. The
  bank's own surface just behind the archway stays in the bake as a phantom slope: `links` (a `NavMeshLink`,
  `Underkeep`) carries agents over it, and must start west of it.
- **Moving the archway** (script): the place command opens cells but never closes old ones. Close them and raise the
  sunk corners by hand, `Capture Area 1 Terrain Sculpt`, run `Reset Fort Keep Restricted Area`, delete
  `LookVolumes/FortKeep` and place again, move `Spot_CompanyGuard_Underkeep_Post`, run `west_cliff.py` (its keep-out boxes repeat the
  archway's sizes) and the worn line in `camp-ground.json`.
- **Doorway floors:** cut an opening 0.5 m below the floor it stands on (`to_floor` in the script). A wall face level
  with the floor bakes as its own strip and cuts the doorway.
- **Restricted area** `RestrictedAreas/RA_FortKeep` (five boxes, the Company, every hour, everyone): rooms, passage and
  roof. Not the threshold, the wall-walks or the bailey. Hand-owned once built.
- **Doors:** `Camp/FortKeep/Door_WestWalk` and `Door_NorthWalk`, unlocked, fixed save ids. **Look:** `Look_FortKeep` on
  `Environment/LookVolumes/FortKeep`, stopping under the guardroom.
- **Light:** four lanterns burn at all hours (`allHours`: guardroom, store, undercroft, dungeon room); the watch room's
  lantern and the archway's are `ClockNightLight`.
- **Guards:** `CompanyGuard_UnderkeepDay` / `Night` (`Data/NPCs/CampGuard/CLAUDE.md`).

## The rock face (FortWestCliff)

Hand-owned, no tool run replaces it; it stays an instance of its prefab. `Pieces/Rocks_North`, `Rocks_Podium`, `Rocks_Arch`, `Rocks_Portal`, `Rocks_Ramp`: move a group or a
single rock, then rebake and save. Rocks are the kit's (`SM_Rock_07/08/09`), Not Walkable, with their own colliders. The
script plans them with the side entrance's `cliff_cladding.py`; budget 40,000 triangles (39,812 used:
no rock fits any more without dropping one). Round the archway the rocks are `FITTED` in the script, one by one, in place of the planned
ones in `DROPPED`: they lie over the block's top and edges so the entrance looks set into the cliff, and hide the slab and the dark
`Backing` sheet that closes the terrain hole behind it. After moving one of `Rocks_Arch`, look from above for the sheet. To take a new
plan: build the prefab (the scene's instance follows it, except the rocks moved by hand).
**After moving a rock or a group by hand, don't plan again:** rocks are named by their place in the list and a group's
origin is its first rock, so a new plan can put the move on another rock.

## Pieces

`Keep`, `Wall_North`, `Wall_NorthHoarding`, `Wall_West_A`, `Wall_West_B`, `Wall_East`, `Wall_Back_1` to `_4`,
`Tower_NE`, `Tower_SE`, `Tower_S`, `Gatehouse`, `PosternBridge`, `Stair_West`, `Stair_South`, `Breach`, `Underkeep`, and the furniture
(`Keep_*`, `Underkeep_*`: tables, benches, chests, bedding, casks, lanterns): each one object
under `Fort/Pieces/<name>` with its meshes by part (`Stone` and `Steps` are walked on; `Parapet`, `Tower`, `Timber`,
`Roof`, `Rubble`, `Doors` are Not Walkable; `Iron` and `Joists` are left out of the bake: a beam right under a walked
deck that carries a Not Walkable modifier cuts the deck's NavMesh above it), its box colliders, volumes and lights.

**`Keep` and `Underkeep` can't be moved** (the holes and the wall-walks are tied to them): the place command refuses and
names the piece. **Moving any other piece by hand:** move, turn or switch off the piece (not a child), then `Tools/World/Area 1 Hand Edits` →
Scan, tick `Fort/Pieces/<name>`, Save; rebake and save the scene. A piece switched off comes back on the next Sites
run: delete it instead. What does not follow: the neighbouring stretches (walls are mitred to each other: a moved
stretch leaves a gap), the stair's opening in the rail, the tower standing on a corner, the ground.

## Known limits

- The hand-placed tree `CompanyCliff/SM_LeafTree_01_2` stands in the east wall-walk beside the postern and blocks it.
- The three low towers' decks are not enterable (their ladders are shapes only).
- Chests, casks and beds in the keep are furniture: no loot, nobody sleeps there. Nobody watches the two wall-walk doors.
- For two to three in-game minutes at 06:00 and 18:00, between two guards, the archway stands unguarded.
- The ancient base is buried to the lowest ground of each stretch at capture time: after a sculpt on the hill, capture
  the ground and rerun the script. The capture keeps its old heights over the keep's holes and at the archway's sill (lowered
  for the bake and the doorway): read as they are, they reshuffle the rock plan. The committed capture is older than the ground
  by the postern (x 23..27, z −34.5..−29.5): a new one changes the east and back walls' feet a little.
- **Don't rebuild `FortWalls.prefab` for a small change:** a rebuild renumbers its objects and the scene loses five references into it. Edit the prefab with
  `PrefabUtility.LoadPrefabContents` and change the script to match (done for the underkeep's bars, 2026-12-30).
- **Changing `HOLES`:** the place command only opens cells and sinks corners. Close the old cells and raise their corners by hand,
  then capture the sculpt.
- Sites and Hand Edits accept a moved `Keep` or `Underkeep`; only the place command refuses it.
- Tests (`Tests/EditMode/FortWallsPrefabTests`) check the prefab as the script builds it, not hand-moved pieces.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/FortKeep/Interior` and `Camp/FortKeep/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The model is 60,036 triangles. The guardroom's settle and the rope stand clear of the head of `Ladder_Store`: a good within 0.6 m of it
cuts the upper floors off for NPCs.
