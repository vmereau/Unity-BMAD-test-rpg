# CLAUDE.md — Assets/_Game/Prefabs/World/FortDungeon

> Loaded when Claude accesses files in this folder. The generated Area 1 fort dungeon (`spec-area-1-fort-dungeon`): two levels under the
> fort's bailey, behind the gate of the underkeep. Captures, artworks, verdicts, build brief and as built:
> `Art/Environment/Camp/FORT_DUNGEON_CONCEPTS.md`. The room in front of the gate and the keep: `Prefabs/World/FortWalls/CLAUDE.md`.
> Built empty: no NPC, loot, quest or dialogue. The keys exist, nobody holds them.

---

## Pipeline

| Step | What | Writes |
|------|------|--------|
| `Source~/make_dungeon_textures.py` (plain Python; one name as argument draws that one) | The stone and the straw, seeded | `Art/Environment/Fort/Textures/T_Fort_Dungeon*` |
| `Art/Environment/Fort/models/fort dungeon/Source~/build_fort_dungeon.py` (`blender -b -P`) | Both levels, the only source of sizes and first poses. Its library is the fort walls' `fort_keep.py` | `FortDungeon.fbx`, `FortDungeon.json` (parts file), `Source~/FortDungeon.blend` |
| `Source~/dungeon_views.py` (same way; `-- check`) | Renders the eight views, or tests the model: rooms sealed, lanes, spots, bar slots, door swings | renders |
| `Tools/World/Build Fort Dungeon Prefab` (`FortDungeonBuilder`) | The prefab with its doors, locks, ladder and lamps; the three keys, the `M_Fort_Dungeon*` materials, `M_Fort_LanternFlame`, `M_Fort_WornBand` and `Look_FortDungeon` when missing | `FortDungeon.prefab` (this folder) |
| `Tools/World/Place Area 1 Fort Dungeon` | The hand-owned `Area1_Blockout/FortDungeon`, the stair's terrain hole, the dry pocket, two restricted areas, two look volumes and the named spots; each only when missing, but spots follow their pieces | the scene, the terrain |
| Capture the sculpt, rebake (`Editor/World/CLAUDE.md` → NavMesh bake), save | | |

## Frame and rooms

Origin at world (25, 10, −52), unturned, pieces unturned. World metres, inside faces; the full table is in the concepts doc.

| Upper, floor y 0.3 | Deep, floor y −7 |
|---|---|
| Gate (8.2, −40) from the underkeep → gallery → turnkey's room, clothes store, three lock-ups → willing men's hall | Stair down from the hall's east wall → deep door → deep post → aisle with eight cells → turning → workroom → study, waking room, lime room |
| Stair from the hall to the shelter in the bailey, door at (25, −45.8) | Ladder from the lime room (10.95, −36.1) to a closet in the turnkey's room |

- **Loop:** archway → gate → hall → stair down → workroom → ladder → closet → gallery.
- **Locks** (parts file `doors`): gate and shelter `Key_FortDungeon` or expert lockpicking; cells and lock-ups `Key_FortDungeonCells` or
  expert; deep door `Key_FortDungeonDeep`, **key only**; closet barred, its latch on the ladder's side; the turnkey's room, clothes store and
  hall unlocked. Save ids `area1-fort-dungeon-<door>`.
- **Talk through the bars:** every cell front has an open slot 1.38–1.88 m above the floor, in the collider too. Don't put a solid collider
  across it (`InteractionSystem._occlusionMask`).
- **Spots** `NpcRoutineSpots/FortDungeon/Spot_Dungeon_*`, 33: a `_Prisoner` and a `_Visitor` for each of the eleven cells, `Turnkey`,
  `Turnkey_Gate`, `Willing_A`..`D`, `Masked_A` / `B`, `Mage_Table`, `Mage_Study`, `Player_Table`.
- **Restricted ground**, the Company's, every hour: `RA_FortDungeon` (upper level, gateway, stairs, ladder shaft, shelter) and
  `RA_FortDungeonDeep`, so each can be allowed alone. Hand-owned: after a change to `restricted` in the parts file run
  `Reset Fort Dungeon Restricted Areas`, the place command leaves them as they are.

## Stone, straw, cloth

- **Old stone is one drawn block a stone:** `T_Fort_DungeonBlocks` is a sheet of 12 wall blocks and 3 flagstones, each mapped whole on one stone. The cells
  of the sheet are written twice, in the texture script and in `WALL_CELLS` / `FLOOR_CELLS` of the model's: change both.
- The Company's small masonry (`M_Fort_DungeonRubble`) and plain old stone (`M_Fort_DungeonStone`) tile. The dungeon maps `Ft_Worn` and `Ft_Old` to
  its own materials, not to the fort walls'.
- **Tuning:** a material is made only when missing. Change it in the asset, and the constant in `FortDungeonBuilder` with it.
- **What the bake sees:** straw is part `Straw` (ignored: one walks over it), the blanket `Cloth` and the lamp stands `Furniture` (Not Walkable). Loose
  straw in `Cloth` once cut seven prisoners' spots off the NavMesh, and only a new bake showed it.

## Dry pocket

The rooms below y −2 lie inside the valley's water box. `WaterPocket` splits `Environment/Water_Volume` into four boxes round x 1.5..40,
z −64..−34 and does the same to `NotWalkable_East` / `_West`. The nearest visible water is about 50 m away. Never put the single box back:
the player would swim in the cells. `WaterPocket` refuses, and names the problem, when the pocket misses
or covers the water or a Not Walkable volume can't be split.

## Light

- 26 lanterns burn at all hours, with shadows; the shelter's is a `ClockNightLight`. A lamp lights its own level alone.
- `Fill_<room>_<n>` under the two shells: 28 weak cold lights **without shadows**, one per 7 m of room. Without them a cell is pitch black and
  a talk through the bars shows no face. They would shine through a floor: each stays within its level's reach (`BuriedLight`), and the 1.7 m of stone
  between the levels is why their range is short.
- The workroom's two stand lamps are stronger than the wall lanterns (`STAND_*` in the builder): the light sits inside the lantern, so its shadow near plane
  passes the glass and the tray. The candle's `Flame` meshes cast no shadow.
- `Look_FortDungeon` on both look volumes: the keep's grim look, a stop brighter and without its warm tint. The keep's own look made this place unreadable.

## Moving a piece by hand

Move, turn or switch off a piece under `Area1_Blockout/FortDungeon/Pieces` (the piece, not a child): beds, tables, benches, shelves, stands,
the other lanterns, buckets, straw, the training post, clogs, sacks. Then rerun the place command (`Spot_Dungeon_Turnkey` and `_Mage_Study` follow their table and
desk), rebake, save. The root is hand-owned: no Sites run touches it, and Hand Edits isn't needed.

**Fixed:** `Shell_*`, `Stair_*`, `Front_*` (the cells' bars), `Door_*`, `Workroom_Table`. The hall's two post lanterns are part of `Shell_Upper`. The
place command checks everything before its first change and refuses, by name, a fixed piece moved, a dungeon renamed or moved in the hierarchy,
a prefab without a piece the parts file names.

## Known limits

- **One warning in Play:** `[Ladder] Ladder_Lime (climb): no NavMesh at the foot or on the deck`. The closet is too small for a bake, so
  NPCs never take this ladder. The player does. For the same reason its door has no `DoorNavLink`.
- Doors join the NavMesh in Play only: in edit mode the rooms read as cut off. **After a bake, check in Play that each spot has a path to the gate**, not
  only that it lies on the NavMesh: a cell once passed the second test and failed the first.
- NPCs go through a locked door only with its key in their inventory. Its three keys take `DoorNavAreas` to **7 of 8** slots: one more NPC door key fits.
- 57,372 triangles of the 60,000 allowed.
- The place command opens terrain cells and sinks corners, never the reverse (as for the keep: `FortWalls/CLAUDE.md`).
- Open, waiting for the explorers' group: where their base stands in the bailey (keep it off the shelter's door), and what lies on the
  workroom's five empty stands.
- Tests (`Tests/EditMode/FortDungeonPrefabTests`) check the prefab as the script builds it, not hand-moved pieces.
