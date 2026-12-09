---
title: "Area 1 Wretches' Shelves, second pass: concept pack, then enterable hovels and alcoves built into the bank"
type: 'feature'
created: '2026-12-08'
status: done
baseline_commit: '968d9408'
context:
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/WRETCHES_SHELVES_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/WretchesShelves/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Shelves of `TentCamp/WretchesCorner/Shelves` (first pass, `spec-area-1-wretches-shelves`) were closed as built with hovels nobody can enter: six ground hovels and four shelf hovels are solid boxes, and the shelf hovels and the three bay beds under the west arm cut into the bank.

**Approach:** Two phases. First a short concept pack: four captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks (the seven W artworks stand). Then the build, by reworking the existing script, builder, prefab and tests: every hovel becomes a room with a doorway, a floor on the NavMesh and a floor bed, the shelf rooms and the yard-level alcoves set about 1 m into the bank through terrain holes behind built fronts framed in stone.

## Boundaries & Constraints

**Always:**
- **Measured limits** (world x east, z north; `s` / `off` = metres along and out of the west bank's foot line from (−31, 41.5), as in the concepts doc). West wall (`outer-fence-3` panels 047–051): camp face at off −0.94, log feet y 3.4–4.3, the guard post on a terrace at y 2.5 right behind it. North wall (052–056): camp face z 52.4, log feet y 2.0–2.1 under 053 and 054. Bank face: off +0.35 at deck level and +0.7 at yard level on the west arm; z 50.7–51.3 and z 50.0–51.0 on the north arm. No room passes these walls: back boards no further than off −0.7 (west) and z 52.15 (north).
- **Shelf rooms** (4, `ShelfHovel_1..4` remade): about 2.6 m wide and 2.3 m deep inside, about 1 m of it in the rock; a built front of boards and wattle on the deck, a lean-to roof from the front plate (about y 5.05) into the rock under the crest; doorway 1.0 × 2.1 m; one `Bed_FloorPallet`.
- **West deck** deepened 0.8 m into the yard (off −0.6..3.2) so 1.5 m or more stays to walk before the fronts; its posts, rail, the lamp post, the log stair and the straw heap move out with it. North deck unchanged.
- **Alcoves** (3, replacing `BayBed_1..3`): one per bay under the west arm, about 2.4 m wide, 1.4 m into the rock, 2.0 m clear, a bed in each. Under a shelf room the alcove shares its hole; its roof is the room's floor.
- **Burrow** widened to five terrain cells (about 4.9 m), same depth, two beds, ceiling lowered about 10 cm so a shelf room sits over it; its mouth stays 1.9 m clear.
- **Ground hovels:** four, enterable (about 2.6 × 2.9 m outside, doorway 1.0 × 2.1 m, one bed each), door-height as in artwork W1; 1.2 m or more north of the arrival sight lane's north edge ((−29.3, 34.5), (−23.5, 32.3), (−17.7, 30.1)), 1.5 m or more from the log stair's foot.
- **Stone:** each front and alcove mouth carries a modelled rock collar on `M_Camp_BankRock`, part of its piece. The place command stands the kit rocks of `Environment/Rocks/WretchesBank` again for the new layout, once (hand moves in that group are lost, agreed).
- **Terrain:** a list of holes instead of one (ground capture, parts file, rim drift check per hole, the terrain tool's cut); the bank rebuilt over each from captured heights; corners inside a hole sunk so the bake sees the room. No sunk corner may change the terrain height under a palisade panel's box: the place command refuses such a plan before changing anything.
- **Agents:** every room, alcove and the burrow is entered by the player and by NavMesh agents; a path from the west deck to the north deck stays on the decks.
- **Kept:** the perch and its stair, the log stair, the plank ramp, the heap drop, the fire and seats, the lean-to, one lamp, the two moved shell huts; no way over the palisade (tops y 9.3–10.8); pieces under `Shelves/Pieces/<name>` (a piece moved by hand survives a rerun, its bed follows it); one script as the only source of sizes and first poses; usable beds are `Bed_FloorPallet` with no owner; night lights with `ClockNightLight`; rules of `Camp/CLAUDE.md`.
- **Ground as data** in `camp-ground.json`: a worn line with prints fire → east of the lean-to → latrine; the stair and bay lines moved to the new stair foot and alcove mouths; stale anchors removed. Laid by the existing tools after the build (capture hand edits, paint, scatter, save, decals, save); nothing changed outside the plot.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Capture the terrain sculpt after the place run, rebake (`StartBakingSurfaces`, check for a `... 1.asset`), save.

**Ask First:** any image or Meshy generation (cost and plan first); over 40,000 triangles for the prefab (estimate 38,600); touching a palisade panel, `layout.json`, Camp Edge, the guard post or the latrine; a hole cell under a panel; a terrain height change other than sunk corners inside holes; raising a clutter or decal cap; a new terrain layer, grass mesh, clutter mesh or decal texture.

**Never:** moving the palisade (option b); owners, loot, locks, NPC routines, dialogue or quests for the place; the east row (`worker-hut-16`–`18`) and the south-west groups; `generate_image` / OpenRouter; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand; the URP Decal feature; colliders on clutter; hand-placed pieces under `CampGroundClutter` / `CampGroundDecals`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First place run | The first pass's scene | Pieces the new parts file no longer names removed, new holes opened, corners sunk, kit rocks stood again once | One undo step, no save, no bake |
| Rerun | Second pass placed | Same poses, no duplicates, no new assets, rocks left alone | N/A |
| Piece moved by hand, then rerun | A piece under `Pieces` moved | Piece stays; its bed follows it | N/A |
| Model, parts file or material missing | Bad input | Nothing in the scene changes | Error naming what is missing |
| Bank moved since the capture | A hole's rim differs by more than 5 cm | Place command refuses | Error: capture and rebuild |
| Hole under the wall | A sunk corner would change the height under a panel's box | Place command refuses | Error naming the hole and the panel |
| Enter | Player and an agent go to each bed | Both reach it through the doorway | — |
| Climb | Player on a front's roof or the perch jumps at the palisade | Stays inside the camp | — |
| Ground rerun | Same data and scene | Identical paint, grass, clutter, decals | Refuses on uncaptured hand edits |
| Clutter anchor path gone | A piece renamed or removed | Rest placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/wretches shelves/Source~/build_wretches_shelves.py` -- the model: `hovel`, `shelf_hovels`, `bay_beds`, `burrow` (hole, rebuilt bank, cheeks), `west_arm`, constants as first poses
- `Assets/_Game/Editor/World/WretchesShelvesBuilder.cs` -- `BurrowHole`, `CaptureGround`, `TryRead` / `Facts`, `BankDrift`, `CutBurrowHole`, `Place` (holes, `SINK`, `StandRocks`, `BuildGoods`), `Rocks`
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- calls `CutBurrowHole` on every terrain run
- `Assets/Tests/EditMode/WretchesShelvesPrefabTests.cs` -- pieces, walk boxes, the mouth, beds, budget, `BankDrift`, malformed parts files
- `Assets/_Game/Editor/World/GuardPostBuilder.cs` -- `BuildPiece`, `TryReadPieces`: the piece model, unchanged
- `docs/World/Areas/area-001/camp-ground.json` -- zone `wretches-corner`, lines `wretches-*`, anchors on `Shelves/Pieces/*`
- Scene: `Area1_Blockout/TentCamp/WretchesCorner/Shelves`, `CampEdge/outer-fence-3/Panel_047`–`056`, `Environment/Rocks/WretchesBank`

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Wretches shelves/refs/` -- four captures with massing shapes: R1 a west shelf front in the rock (look-setting), R2 a north front over the burrow, R3 an alcove under the shelf, R4 a room interior; nothing saved in the scene -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Camp/WRETCHES_SHELVES_CONCEPTS.md` -- a *Second pass* section: the program, the questions, how to generate (W1 as the material reference), the four view paragraphs, the build brief with the measured limits, verdict rows -- the concept pack
- [x] **Pause:** the user generates and judges R1–R4; verdicts, piece list and ground plan agreed

**Execution (phase 2):**
- [x] `Assets/_Game/Art/Environment/Camp/models/wretches shelves/Source~/build_wretches_shelves.py` -- enterable hovel family, shelf rooms and alcoves in holes, rock collars, wider burrow, deeper west deck, the corner; holes and their captured heights in the parts file -- only source of sizes
- [x] `Assets/_Game/Editor/World/WretchesShelvesBuilder.cs`, `Area1TerrainBuilder.cs` -- holes as a list (capture, read, drift, cut, sink), the panel check, removal of pieces no longer named, rocks stood again once -- placement
- [x] `Assets/Tests/EditMode/WretchesShelvesPrefabTests.cs` -- doorway sizes, a walk box and a bed in every room, rooms short of the wall limits, the panel check, holes list read and refused when malformed, budget -- the matrix
- [x] Scene: ground capture, script, prefab, place run, sculpt capture, rebake, path probes to every bed and across the corner -- the build in place
- [x] `docs/World/Areas/area-001/camp-ground.json` -- latrine line, moved lines, anchors; then paint, scatter, decals and their tests -- the ground
- [x] Captures by day and at 23:00 in Play to `Wretches shelves/built/`, **pause**, play test (every doorway, roofs and perch against the palisade), docs (`Prefabs/World/WretchesShelves/CLAUDE.md`, concepts *As built*, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `GROUND_CONCEPTS.md`)

**Acceptance Criteria:**
- Given the rebaked NavMesh, when a path is asked from the fire to each of the beds, then every path is complete and ends inside its room.
- Given the built site seen from the yard, when looking at a shelf front, then stone closes round it and no wall, bed or roof shows cut by the terrain.
- Given a Camp Edge run after the build, when it finishes, then panels 047–056 stand and draw as before it.
- Given 23:00 in Play, when looking from the fire, then the fire and the one lamp are lit and nothing else is.

## Design Notes

The west bank runs at 47° across a square terrain grid of 0.98 m cells: its holes are staircases of cells, wider than the rooms. The rebuilt bank covers each hole's cells; the room is modelled inside them. Sunk corners are the ones the bake needs out of a room; a corner within a cell of a panel's box stays at its height, and the room is kept short of it rather than the corner sunk.

## Verification

**Commands:**
- Unity EditMode tests `WretchesShelvesPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: pass, with no `error CS` in the console
- `blender -b -P build_wretches_shelves.py` -- expected: FBX and parts file written, total under 40,000 triangles

**Manual checks:**
- Top-down capture: no worn line or decal through a wall or over a hole; every walk 1.5 m or closed.
- Play: holding jump on each front's roof and on the perch never clears the palisade.

## Spec Change Log

- 2026-12-08, phase 1: four captures R1-R4 with massing shapes (R1, R2 and R4 retaken once; scene reloaded without
  saving, `git status` clean but for the captures) and the *Second pass* section of `WRETCHES_SHELVES_CONCEPTS.md`.
  As massed: west shelf rooms at s 4.3 and 8.3, north ones at x -20.2 and -16.6, alcoves at s 4.3, 6.7 and 9.0; the
  west arm, the log stair, the heap and the lamp post moved 0.8 m out; the four kit rocks that cross a front and
  the tarps hidden. Not in the captures: the ground hovels (W1 and W3 give their look) and the burrow's wider
  mouth (it read as slabs stuck on the bank). `area_views.py check` not run (no `UnityPy` on this machine).
  Paused for the user's artworks.
- **2026-12-08 — verdicts and build plan (approved by the user).** All four artworks kept (generated by the user);
  the six answers are in the concepts doc. A roof per room; no tarps. Pieces: `ShelfRoom_1..4`, `Alcove_1..3`,
  `Burrow`, `Hovel_1..4` remade; `ShelfHovel_*`, `BayBed_*`, `Hovel_5`, `Hovel_6` gone. If a west room cannot bake
  at full depth without a sunk corner under a panel, the room is shortened.

### 2026-12-09 — first build in place (second pause)

Built, placed, baked and captured (`built/R1`–`R9`, day and 23:00). 26 pieces, 30,963 triangles, 14 beds; 74 EditMode tests pass (the Shelves' and the three ground suites). Agents reach every room doorway, hovel, alcove mouth and the burrow, cross the corner between the arms on the deck (4.3 m) and walk fire → latrine.

Differences from the frozen plan, to be judged at the pause:
- West arm: no terrain corner touches only hole cells, so none is sunk; agents use the deck half of the two west rooms and the alcove mouths only. The player enters everything.
- West rooms 2.1 m wide (twins sharing a wall), north rooms 2.5 m wide and 2.3 m deep; alcoves 1.4–1.55 m wide with the bed lengthwise, mouths squared (R1 showed rounded mouths).
- The north hole starts at column 491: `Panel_052` overlaps cell (490, 564). 21 hole cells in all.
- The rebuilt rock is one piece per arm (`Bank_West`, and inside `Burrow`), not a collar per front.
- Burrow 4.6 m wide with two beds, ceiling kept at 2.05 m; its lintel raised to 1.97 m clear (1.84 m closed the mouth in one bake).
- Perch stair run 1.9 m; north deck 0.2 m deeper; west deck planks stop at off 0.0 past s 3.0; barrel and sacks moved.
- `Hovel_1` stands in the hollow south-east of the yard (0.55 m lower): the slope between is too steep for a floor. A worn line `wretches-hollow` leads to it.
- No tarps and a roof per room (user, 2026-12-08).

### 2026-12-09 — approved at the second pause, play test, review

The user approved the look and the west-arm limit for agents. Play test: the player walks through every room and hovel doorway, into each alcove and the burrow; jump runs from the decks, the perch, the roofs and the crest stay inside the palisade. Review done inline on the builder and test diff (no subagents): no finding to patch.

## Suggested Review Order

**The holes and the terrain**

- The six hole rectangles: 21 cells, none under a palisade panel
  [`WretchesShelvesBuilder.cs:68`](../../Assets/_Game/Editor/World/WretchesShelvesBuilder.cs#L68)

- Which corners touch only hole cells and get sunk for the bake
  [`WretchesShelvesBuilder.cs:250`](../../Assets/_Game/Editor/World/WretchesShelvesBuilder.cs#L250)

- Place refuses a hole cell under any Camp Edge panel box
  [`WretchesShelvesBuilder.cs:585`](../../Assets/_Game/Editor/World/WretchesShelvesBuilder.cs#L585)

- Turned-box overlap test behind that check
  [`WretchesShelvesBuilder.cs:277`](../../Assets/_Game/Editor/World/WretchesShelvesBuilder.cs#L277)

- Drift compares rim corners only, over the captured window
  [`WretchesShelvesBuilder.cs:262`](../../Assets/_Game/Editor/World/WretchesShelvesBuilder.cs#L262)


**The model**

- Room, alcove, hovel and burrow sizes: the only source
  [`build_wretches_shelves.py:68`](../../Assets/_Game/Art/Environment/Camp/models/wretches%20shelves/Source~/build_wretches_shelves.py#L68)

- A built front with its doorway; sets the piece's door point
  [`build_wretches_shelves.py:397`](../../Assets/_Game/Art/Environment/Camp/models/wretches%20shelves/Source~/build_wretches_shelves.py#L397)

- A shelf room: boards on the deck, rock behind, its own roof
  [`build_wretches_shelves.py:421`](../../Assets/_Game/Art/Environment/Camp/models/wretches%20shelves/Source~/build_wretches_shelves.py#L421)

- The west bank rebuilt over its holes, alcoves hacked in
  [`build_wretches_shelves.py:663`](../../Assets/_Game/Art/Environment/Camp/models/wretches%20shelves/Source~/build_wretches_shelves.py#L663)

- The burrow and the north rock; lintel kept 1.97 m clear
  [`build_wretches_shelves.py:748`](../../Assets/_Game/Art/Environment/Camp/models/wretches%20shelves/Source~/build_wretches_shelves.py#L748)


**Rocks and ground**

- Kit rocks re-stood once for the new layout
  [`WretchesShelvesBuilder.cs:121`](../../Assets/_Game/Editor/World/WretchesShelvesBuilder.cs#L121)

- New worn line to the latrine; stair, bay and hovel lines moved
  [`camp-ground.json:53`](../../docs/World/Areas/area-001/camp-ground.json#L53)


**Tests**

- A doorway that stands clear and one bed per room and hovel
  [`WretchesShelvesPrefabTests.cs:143`](../../Assets/Tests/EditMode/WretchesShelvesPrefabTests.cs#L143)

- The 21 cells and what CutHoles opens
  [`WretchesShelvesPrefabTests.cs:243`](../../Assets/Tests/EditMode/WretchesShelvesPrefabTests.cs#L243)
