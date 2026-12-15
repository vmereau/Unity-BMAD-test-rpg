# CLAUDE.md — Assets/_Game/Prefabs/World/FortWalls

> Loaded when Claude accesses files in this folder. The generated Area 1 fort walls (`spec-area-1-fort-walls`): the
> stone curtain wall with its wall-walk, the keep, three low towers, the cart gatehouse, the postern bridge, two
> stairs and the breach, in movable pieces. Look, build brief and as built:
> `Art/Environment/Camp/FORT_WALLS_CONCEPTS.md`.

---

## Pipeline

| Step | What | Writes |
|------|------|--------|
| `Tools/World/Capture Fort Ground` | World heights of the hill (x −8..56, z −77..−26, 0.5 m) | `Art/Environment/Fort/models/fort walls/Source~/fort_ground.json` |
| `Art/Environment/Fort/Source~/make_fort_textures.py` (`python`) | The two stone textures no pack has (tileable coursed masonry, a plain dressed face) | `Art/Environment/Fort/Textures/T_Fort_*` |
| `models/fort walls/Source~/build_fort_walls.py` (Blender: `runpy.run_path(path, run_name="fort_lib")`, then `main()`; or `blender -b -P`) | The model, fitted to the ground capture and to the layout's lines | `FortWalls.fbx`, `FortWalls.json` (parts file), `Source~/FortWalls.blend` |
| `Tools/World/Build Fort Materials` | `M_Fort_*` (URP Lit), each made only when missing | `Art/Environment/Fort/Materials/` |
| `Tools/World/Build Fort Walls Prefab` | The prefab from the model and the parts file | `FortWalls.prefab` (this folder) |
| `Tools/World/Build Area 1 Camp Edge`, then `Build Area 1 Sites` | Camp Edge leaves the `hill-palisade` panels out; Sites seats the prefab as the `Fort` root | the scene |
| Rebake (`Editor/World/CLAUDE.md` → NavMesh bake), save the scene | | |

The script is the only source of sizes and of each piece's first pose (the constants of its first block). It loads
the warehouse's script as a library (mesh helpers, timber and iron materials, FBX export) and reads the four wall
lines, `fort-tower` and `fort-cart-gate` from `layout.json`. A layout change to one of those: capture the ground if
the hill changed, run the script, build the prefab, run Camp Edge and Sites, rebake.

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
  climbing west): 18 steps of 0.25 × 0.42 m, walked on a ramp box through the treads' middles (`Stair_Walk`); the keep's
  two doors are shut boards (no interior yet).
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
- **Lights** (all `ClockNightLight`): two fire baskets at the gate, the postern lantern, one lantern per stair head,
  one lit slit in the keep (`windows` in the parts file: a glow quad).

## Pieces

`Keep`, `Wall_North`, `Wall_NorthHoarding`, `Wall_West_A`, `Wall_West_B`, `Wall_East`, `Wall_Back_1` to `_4`,
`Tower_NE`, `Tower_SE`, `Tower_S`, `Gatehouse`, `PosternBridge`, `Stair_West`, `Stair_South`, `Breach`: each one object
under `Fort/Pieces/<name>` with its meshes by part (`Stone` and `Steps` are walked on; `Parapet`, `Tower`, `Timber`,
`Roof`, `Rubble`, `Doors` are Not Walkable; `Iron` and `Joists` are left out of the bake: a beam right under a walked
deck that carries a Not Walkable modifier cuts the deck's NavMesh above it), its box colliders, volumes and lights.

**Moving a piece by hand:** move, turn or switch off the piece (not a child), then `Tools/World/Area 1 Hand Edits` →
Scan, tick `Fort/Pieces/<name>`, Save; rebake and save the scene. A piece switched off comes back on the next Sites
run: delete it instead. What does not follow: the neighbouring stretches (walls are mitred to each other: a moved
stretch leaves a gap), the stair's opening in the rail, the tower standing on a corner, the ground.

## Known limits

- The hand-placed tree `CompanyCliff/SM_LeafTree_01_2` stands in the east wall-walk beside the postern and blocks it.
- The keep and the tower decks are not enterable (ladders and doors are shapes only).
- The ancient base is buried to the lowest ground of each stretch at capture time: after a sculpt on the hill, capture
  the ground and rerun the script.
- Tests (`Tests/EditMode/FortWallsPrefabTests`) check the prefab as the script builds it, not hand-moved pieces.
