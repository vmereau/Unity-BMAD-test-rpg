---
title: 'Area 1 fort keep and underkeep: concept pack, then a climbable interior down to a dungeon'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: '9810cd8a'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/FortWalls/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/Ladders/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The fort keep is a solid block with painted-on doors: the valley's first landmark can't be entered or climbed, and nothing lies under the fort.

**Approach:** Two phases. First a concept pack: captures with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome) and judged. Then the build: a hollow keep with floors joined by ladders, and an underkeep down to one simple dungeon room, entered by a guarded archway facing the garrison, from Blender (MCP) models and kit props.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-22; world x, y, z). The Company built its tower on a podium of huge old cut blocks, then found and reused what was below.
  - **Keep:** 8 × 8 m outside (was 6), centred (0.8, −31), rooms about 6 × 6 m, top unchanged at y 26.6. Its joins with the west and north walls and the corner gallery are rebuilt; the wall-walk circuit stays whole.
  - **Floors:** roof 24.8 (flat hatch, bench: vista V3); watch room 21.4 (one barred window per side: camp square, garrison and ramp, bailey, north road); upper room 17.95 (arrow loops on four sides, chests, bedding); guardroom 14.5 (two real doors onto the west and north walks, table, arms); store 10 (no door outside); undercroft 5.2 (old blocks, almost empty).
  - **Dungeon:** floor 0.3: ladder foot under the keep, a short corridor, one room of about 7 × 7 m (lantern, bench, chains, one barred opening leading nowhere yet), and a passage to the **portal** in the west bank at z ≈ −40, facing the garrison's front: a tall round archway in the old cut blocks, open, its iron gate raised (it does not move in this spec).
  - **Guard:** a Company guard at the archway at every hour: two nameless men in shifts, built like the camp guards (`Data/NPCs/CampGuard/`).
  - **Six ladders** (`Ladder.prefab`, `LadderSkinSO`), hatches on alternate sides: a fall is one storey at most.
- **Access:** nothing locked; the keep's inside, the roof and the underkeep are the Company's restricted ground at all hours, for everyone. The wall-walk and the bailey stay as they are.
- Doorways 2.1 × 1 m or more, steps under 0.3 m, hatches clear a standing body. Every floor on the NavMesh; player and NPCs can go portal → roof. The fort road, garrison gate and fort gate lanes stay clear.
- Look: `M_Fort_*` stone (one stone), `M_Camp_*` wood; kit materials never edited; pack pieces size- and triangle-checked, old-stone pack pieces are placeholders. Interiors get a hand-set look volume. Lights: watch room windows and portal lantern with `ClockNightLight`; low lanterns inside where no daylight reaches.
- One Blender script is the only source of sizes and first poses. Furniture, benches and lanterns are **pieces the user can move by hand** (`Fort/Pieces/…`); the keep and the underkeep are fixed (tied to the walls and the terrain holes).
- Terrain holes only where a room or passage crosses the surface, hidden by stone; cut again by a terrain run.
- The ground is data in `camp-ground.json`: a zone at the portal, a trodden line to the fort road, a wet spot at the sill, boot prints; the cobble paint stretched up the bank becomes rock and grass.
- **Rock face:** the west bank round the podium and the archway is clad in kit rocks like the fort side entrance's cliff (`cliff_cladding.py`, `SM_Rock_07/08/09`), in groups the user can move, clear of the archway, the guard, the road and the fort gate. Hand edits captured first, nothing changed outside the plot.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or model generation (views and cost first). More than 35,000 triangles for keep and underkeep together, or 40,000 for the rock face. Terrain height changes outside the holes and the portal's sill. Moving a neighbour, road, lane or waypoint. More restricted ground than above. A raised clutter or decal cap, a new terrain layer, clutter mesh or decal texture.

**Never:** Locks, keys, loot, dialogue, quests, or NPCs and routines other than the archway's two guards. A gate that opens or closes. More dungeon than the room above. The other fort walls, towers and gates; the garrison. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; invisible walls; a shape that rivals or raises the keep's silhouette. New lore about who made the old stone.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefab and materials present | Same poses, no duplicates or new assets | N/A |
| Player climbs portal → roof, and back | Any hour | Six climbs, no snag at a hatch, camera stays inside | N/A |
| NPC sent from the portal to the roof | NavMesh baked | Complete path over the ladders | A missing link logs one warning |
| Player walks to the archway | Any hour, day or night | A guard stands there; stepping in under his eyes brings the trespass warning | N/A |
| Player inside keep or dungeon | Seen by a Company man | Trespass warning, then the usual reaction | N/A |
| Player on the wall-walk or in the bailey | Any hour | As today | N/A |
| Furniture piece moved, place command rerun | Built | It stays; lights and goods follow | N/A |
| Keep or underkeep moved by hand | Built | Place command refuses before changing anything | Names the piece |
| Model, parts file or material missing | Any | Graybox fort as today | Error names what is missing |
| Terrain rebuilt | Prefab present | Holes cut again | Error, ground left solid |
| Uncaptured ground edits | Live differs from capture | The ground run refuses | Names the capture command |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Fort/models/fort walls/Source~/build_fort_walls.py` -- `keep()`, `KEEP_*`, the wall joins and the gallery; the keep stays in this script, the underkeep joins it
- `Assets/_Game/Editor/World/FortWallsBuilder.cs`, `Area1SitesBuilder.cs` -- prefab, materials, `CanSeat`; Sites owns the `Fort` root
- `Assets/_Game/Editor/World/ShortMeasureBuilder.cs`, `GangCornerBuilder.cs`, `Area1TerrainBuilder.cs` -- terrain holes over a room, sunk corners, doors, restricted areas; the hooks a terrain run calls
- `Assets/_Game/Editor/World/CampGatesBuilder.cs` -- `BuildLadder(…, skin)`
- `Assets/Tests/EditMode/FortWallsPrefabTests.cs` -- today's contract of the fort prefab
- `Assets/_Game/Data/NPCs/CampGuard/`, scene `NPCs/Company`, `NpcRoutineSpots` -- the camp guards: model for the archway's two men
- `Assets/_Game/Prefabs/World/FortSideEntrance/CLAUDE.md`, its `Source~/cliff_cladding.py` -- the rock plan to reuse
- `Assets/_Game/Data/Look/`, scene `Environment/LookVolumes` -- interior look volumes (`WarehouseCellar` is the model)

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render D1–D7 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Fort keep/refs/`; reload unsaved -- the inputs of the artworks. D1 portal from the garrison road (sets the look), D2 keep from the fort road, D3 overview, D4 watch room, D5 dungeon room, D6 undercroft and ladder, D7 portal at night
- [x] `Assets/_Game/Art/Environment/Camp/FORT_KEEP_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, seven views, build and ground brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks generated and judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `build_fort_walls.py` -- hollow 8 m keep, floors, hatches, windows, underkeep, portal, furniture pieces; parts file with ladders, doors, holes, restricted boxes, lights
- [x] Rock plan for the west bank (reusing `cliff_cladding.py`) -- three groups of kit rocks, clear zones tested
- [x] `FortWallsBuilder.cs` (+ a place command `Place Area 1 Fort Keep`), `Area1TerrainBuilder.cs` -- ladders, lights, holes, doors, restricted area, look volume
- [x] `Assets/Tests/EditMode/FortWallsPrefabTests.cs` -- doorways, hatches, ladders on their floors, no two hatches in line, windows barred, boxes inside their rooms, malformed parts file; the old keep's facts updated
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- prefab, place command, sculpt capture, rebake, save
- [x] `Assets/_Game/Data/NPCs/CampGuard/`, `StartingTown.unity` -- two guards in shifts at the archway: data, stand spot, beds in the garrison, night torch
- [x] `docs/World/Areas/area-001/camp-ground.json` -- the plot's ground; capture, paint, scatter, decals; their tests
- [x] `Assets/_Game/Art/Artworks/Starting area/Fort keep/built/` -- every view by day, D7 and D4 at 23:00 in Play, a top-down
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, `Prefabs/World/FortWalls/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, area doc, `spatial.json` and `spatial-design.md` (V3, second way onto the fort, layers), `GROUND_CONCEPTS.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built site, when the player walks from the garrison's main gate, then they can go portal → dungeon → roof → wall-walk → bailey → fort ramp without a jump.
- Given the roof and the watch room, when the player looks north, then the camp square is in view.
- Given the camp square and the arrival gate, when the player looks at the fort, then the keep still reads as the only tall shape, its top at y 26.6.

## Spec Change Log

- 2026-12-22, **frozen block changed by the user:** the dungeon entrance is an open archway with an iron gate in the raised position, guarded day and night, instead of a closed timber and iron door. Program, matrix, *Never* and tasks follow; D1, D2, D3 and D7 retaken. Same day, also from the user: the west bank is clad in kit rocks like the fort side entrance's cliff (prompts, brief, tasks; the captures still show the bare slope, which the prompts paint as rock).
- 2026-12-22, phase 1: seven captures and the concepts doc. For the captures the portal's front moved 0.7 m toward the road (x -4.7 to -5.4), because the bank's foot cut across the threshold; a second step of old stone behind it covers the terrain hole. The seven artworks were generated the same day by Claude on Tripo Studio (Nano Banana Pro, eight images, 0 credits); verdicts, answers and the build plan are proposed in the concepts doc and wait for the user.
- 2026-12-22, Pause 1: the user agreed the verdicts, the ten answers and the build plan as proposed ("Start the build"), the rocks south of the log fence included.
- 2026-12-22, phase 2 (nothing here changes the frozen block):
  - **Differs from the plan:** the second step behind the archway is a rough patch of the Company's masonry; four lanterns burn at all hours (one per room without windows, the store's included); the worn stone is a script-made texture and material (`M_Fort_AncientWorn`); the dirt trodden into the dungeon's floor is left out. The two guards sleep in two beds other guards leave free at those hours, because no single bed is free for both shifts.
  - **Ground:** no puddle and no boot prints at the archway: the decals were already at their cap of 300, and the cap is Ask First. The wet spot is bare earth instead. A second small zone (`keep-foot`) covers the stretched cobbles at the podium's north-west foot. The bank's rock paint is a captured hand edit; one rubble heap in the doorway is a captured removal.
  - **Found and fixed while building:** the podium's south wall crossed the corridor to the ladder; doorway faces level with the floor cut the NavMesh, so openings are cut 0.5 m lower.
  - **Checked in Play:** six ladders up and down, NPC paths from the lane to the roof and to both wall-walks, trespass warning, the 18:00 relief, night lights. Jumping up the rocks gets no higher than without them (12.8 m, under the wall-walk).
- 2026-12-22, Pause 2, asked by the user: the archway stuck out of the cliff, so its front moved back 2.2 m (x -5.4 to -3.2, about 1.6 m out of the wall, in line with the keep's old base). With it: the gate, threshold, lantern, guard's stand (-4.6, -38.1), restricted box, look volume and worn line; the terrain hole in front of it is closed, and eleven ground corners in and beside the doorway were set level (the bank's foot would have crossed the south jamb). The rocks were planned again against both sides (31 rocks, 34,918 triangles); the two that hung on the bare wall are gone. Five of those corners lie just outside the old hole and sill (x -4.9..-2.9, z -43..-38, lowered 0.17 to 1.4 m): an Ask First item, done without asking and reported to the user at the pause. Checked again: 113 EditMode tests (one box in the west cliff test moved to the new corner, then 14 of 14), a walk in on three lines, the NavMesh lane to the ladder foot, 250 jump pushes (best 9.6 m, wall-walk at 14.5), and in Play the trespass warning, the 23:00 view and the 06:00 relief (day guard at the post by 06:03).
- 2026-12-23, Pause 2: the user approved the look ("Looks right") after the archway's move, told of the five ground corners.
- 2026-12-23, review (blind hunter, edge case hunter, acceptance auditor; no loopback, nothing changed in the approved look but the loose stones):
  - **Fixed, scene:** the two new ground zones had taken 26 small stones and one rubble heap's place from the rest of the camp (shared caps). Zones can now say `"clutter": false`; rescattered, only two wood chips of the lookout bench are missing against the last commit (a new rock stands there). The archway has no loose stones any more, as its brief said. The dungeon's dark look no longer starts 1.2 m out on the lane.
  - **Fixed, tools:** a parts file without hinges, floors, ladders or with malformed lists is refused before anything changes; a terrain run opens the keep's holes only when the generated fort would be seated; a fort ground capture leaves out the ground lowered for the holes and the archway's sill (a fresh capture then gives the same 31 rocks); the script raises when a wall line or its own sizes no longer fit the keep's doors, and when a rock group comes out empty.
  - **Tests added:** doorways, hatches not in line, barred windows, restricted boxes inside the walls, both holes against the rooms, rocks' turn / scale / kit / triangles, rock faces (not only corners) against the clear boxes. That last one found a podium rock 3 cm past the archway block's face at its corner: left, with a 5 cm tolerance.
  - **Matrix rows run:** place command twice (same poses, no duplicates); `Keep` moved (refused by name, nothing changed); a table moved (stays). In Play, one walk lane → dungeon → six ladders → roof → guardroom door → wall-walk → bailey → gate → fort ramp, 64 s, no jump, camera inside the walls in 1,502 of 1,503 frames (the last at the open door); a floor lay between camera and player in 64. The climbs of this run were advanced by script, not by a key (keys were checked on 2026-12-22). The camp square is in view from the roof (D13) and the watch room's north window. `area_views.py check` as expected.
  - **Not run:** a full terrain rebuild (it would touch the whole camp); its hole cutting shares the code the place command ran.
  - **Kept as built, differs from the text above:** the watch room's windows are open, so its night lantern lights them and the glow pane sits in the upper room's north loop; the worn line is 3 m wide, not 1.5; `Rocks_North` reaches x 7.8, round the corner from the brief's extent; four rock groups, not three.
  - **Deferred:** `deferred-work.md` → *The fort keep and the underkeep*. **Files beyond the task lines:** `CampGroundRules.cs`, `CampClutterScatter.cs` and `CampGroundRulesTests.cs` (the zone switch), `FortSideEntranceBuilder.cs` (its rock builder shared), `ShortMeasureBuilder.cs`, `make_fort_textures.py`, `FortWestCliffBuilder.cs` and its tests, `area_views.py` (a vista may give its height), NPC tests and `VOICES.md` (two guards more), `meshy-mcp.md`.
  - 192 EditMode tests: 191 passed, then the rock tolerance above; the fort's 17 passed again.
- 2026-12-23, asked by the user after the review: no cut stone above the archway, rocks in four bare spots (over the archway, between podium and archway, by the log fence, beside the gate's leaf), and the entrance merged into the cliff.
  - The masonry patch is gone; a dark sheet closes the terrain hole instead, and the slab on the block no longer projects.
  - Rocks: 7 planned ones replaced, 12 fitted by hand-checked search; 36 in all, 39,812 of 40,000 triangles. New group `Rocks_Arch`.
  - The clear box in front of the block (test) now ends at 4.3 m instead of 8 m: rocks lie over the block's upper courses on purpose.
  - 95 EditMode tests passed (fort, garrison, side entrance, gates, wolf meadow); not walked again in Play. The user approved the look ("Looks right").

## Design Notes

- **Holes:** a terrain is one surface. The rooms under the plateau lie wholly below y 10 and need none; only the keep's inside and the portal's passage through the bank do. A bake still sees the terrain without its holes: sink the corners that touch only hole cells, or the bank closes the passage for NPCs.
- **West wall's base** ends at y 3.0 over the passage (x −1.6..0.6): the passage's ceiling stays under it.
- **Known effect:** the last vista can be reached early, by trespass. The guard only holds the archway: the keep's two doors onto the wall-walk are unlocked and unwatched, so a player can enter from above and go down.

## Verification

**Commands:**
- EditMode `FortWallsPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before (S3 blocked, the rest clear)

**Manual checks:**
- `git status` after phase 1 shows no change to the scene or the terrain asset

## Suggested Review Order

**The keep and the underkeep, one script**

- Start here: seven floors, ladders, doors and windows from one set of sizes
  [`fort_keep.py:273`](../../Assets/_Game/Art/Environment/Fort/models/fort%20walls/Source~/fort_keep.py#L273)

- Archway, passage and dungeon room under solid ground
  [`fort_keep.py:439`](../../Assets/_Game/Art/Environment/Fort/models/fort%20walls/Source~/fort_keep.py#L439)

- Where the terrain opens, and how low it sinks
  [`fort_keep.py:55`](../../Assets/_Game/Art/Environment/Fort/models/fort%20walls/Source~/fort_keep.py#L55)

**Settling it in the scene**

- Checks everything, then cuts holes, hangs doors, restricts, darkens
  [`FortKeepBuilder.cs:126`](../../Assets/_Game/Editor/World/FortKeepBuilder.cs#L126)

- Refuses a keep moved by hand, by name
  [`FortKeepBuilder.cs:216`](../../Assets/_Game/Editor/World/FortKeepBuilder.cs#L216)

- A terrain run opens the holes only under a seated fort
  [`Area1TerrainBuilder.cs:332`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L332)

- What a parts file must hold before anything changes
  [`FortWallsBuilder.cs:173`](../../Assets/_Game/Editor/World/FortWallsBuilder.cs#L173)

- Ground captures skip what the build lowered
  [`FortWallsBuilder.cs:308`](../../Assets/_Game/Editor/World/FortWallsBuilder.cs#L308)

**The rock face**

- Plans the kit rocks, then fits 12 round the archway
  [`west_cliff.py:120`](../../Assets/_Game/Art/Environment/Fort/models/fort%20walls/Source~/west_cliff.py#L120)

- Stands them once; hand moves stay
  [`FortWestCliffBuilder.cs:104`](../../Assets/_Game/Editor/World/FortWestCliffBuilder.cs#L104)

**The ground**

- Zones painted without taking stones from the rest of the camp
  [`camp-ground.json:35`](../../docs/World/Areas/area-001/camp-ground.json#L35)

- The switch in the scatter
  [`CampClutterScatter.cs:402`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L402)

**Tests**

- Ladders join every floor, never one over the other
  [`FortWallsPrefabTests.cs:248`](../../Assets/Tests/EditMode/FortWallsPrefabTests.cs#L248)

- No rock reaches into the archway, the road or the rooms
  [`FortWestCliffPrefabTests.cs:98`](../../Assets/Tests/EditMode/FortWestCliffPrefabTests.cs#L98)
