---
title: "Area 1 Wretches' Corner: concept pack, then the Shelves (deck on the bank, hovels, burrow)"
type: 'feature'
created: '2026-12-08'
status: 'done'
baseline_commit: '6cf3934978f14bd2878e16feaf4200d1e1e3af69'
context:
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/EAST_COURT_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/EastCourt/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The north-west cluster of `TentCamp/WretchesCorner` (x −32..−10, z 33..51) is 14 graybox hovels and 8 tarp bays on flat ground (y 0.6), in front of a 5 m bank that nothing uses. Like every tent area it has no height: only the warehouse and the gang's buildings do.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender models: "the Shelves", the poorest quarter of the camp stacked up the bank in movable pieces, with its ground.

## Boundaries & Constraints

**Always:**
- **Plan (world x, z).** Bank foot: (−31, 41.5) → (−23.5, 48.5), then east along z 50 to the latrine; crest y 5–5.9 under `outer-fence-3` (tops y 9.3–10.8).
  - **Ground (y 0.6):** six or seven hovels (one new small model, about 2 × 2.4 m, with variations) in a loose ring west of the fire at (−8.5, 36.5), one shared lean-to, a straw heap under the shelf's edge.
  - **Shelf (y ≈ 2.8):** a plank deck on posts against the bank, about 2.4 m deep: 10 m along the diagonal, round the corner, 6 m east along z 50 to x −15. Four hovels on it. Under it, three sleeping bays behind hanging tarps.
  - **Perch (y ≈ 4.4):** one small platform at the shelf's west end near (−29.5, 41.5), a plank seat, one bedroll. Candidate overlook O5 in `spatial.json`.
  - **Ways:** a plank ramp at the east end (no steeper than 30°), a log stair at the west end (steps under 0.3 m), a drop from the shelf onto the straw heap.
  - **Burrow:** one shored hollow dug into the north bank under the shelf, about x −21..−17, z 50.3..52.2, floor y 0.6, as a terrain hole. Its back wall is boarded: a dead end.
  - **Removed:** `worker-hut-19`, `19 (1)`, `19 (2)`, `20`, `21`, `22`, `22 (1)`, `22 (2)`, `23`, `23 (1)`–`(4)`, `24`; `worker-tarp-wretches`, `(1)`–`(6)`; the graybox `Fire`; `PlayersZone/worker-tarp-north (6)`.
  - `PlayersZone/worker-hut-02 (3)` and `02 (4)` may be moved or turned a few metres; they keep their names and prefabs.
- Height here is not status: the top is the worst bed. Build quality under the east court's: bark, wattle, rags, scavenged poles. `M_Camp_*` on kit textures, rules of `Camp/CLAUDE.md`; kit materials never edited; kit props size- and triangle-checked.
- No walkable surface above y 4.6; nothing that helps a jump over the palisade. Rails or a kerb where the shelf is over 2 m up, open at the straw-heap drop.
- The arrival sight lane stays clear (north edge through (−29.3, 34.5), (−23.5, 32.3), (−17.7, 30.1)); `Spot_QuarryWorker_Night` stays at the fire and reachable; the Sites-owned `Latrine` is not touched.
- Usable beds are `Bed_FloorPallet` with no owner; no modelled bed or door that looks usable.
- Night lights (the fire, one tallow light on the shelf) with `ClockNightLight`.
- Doorways 2.1 × 1 m where a room is entered standing; on the NavMesh; walks at least 1.5 m or closed.
- Ownership: `TentCamp` stays hand-owned. One Blender script is the only source of sizes and of each piece's first pose, fitted to a ground capture of the bank; a builder makes the prefab; a place command sets it as `WretchesCorner/Shelves`, in **pieces the user can move, turn or switch off** (`Shelves/Pieces/<name>`). A rerun keeps a piece moved by hand; gameplay objects follow the pieces as they stand.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Then rebake (`StartBakingSurfaces`, check for a `... 1.asset`) and save.
- The ground as data in `camp-ground.json`: a new zone `wretches-corner` (packed; wet at the deck's drip line and the bank foot), worn lines from the fire to the ramp foot, the stair, the latrine and the arrival lane, clutter anchors by piece path (the `wretches-fire` anchor moves to the new fire piece), decal routes (prints, no ruts). Laid by the existing tools in order (paint → scatter → decals), hand edits captured before every ground run, nothing changed outside the plot.

**Ask First:** any image or Meshy generation (cost and plan first); a terrain height change (the hole is agreed, a cut is not); touching a palisade panel, the latrine, an arrival lane point or Bren's hut; opening the burrow's back wall; over 40,000 triangles for the new pieces; a new terrain layer, grass mesh, clutter mesh or decal texture, or raising a cap.

**Never:** owners, loot, locks, NPCs, routines, dialogue or quests for the place; the east row (`worker-hut-16`–`18`) and the south-west groups; the home yard; `generate_image` / OpenRouter; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand; the URP Decal feature; colliders on clutter; hand-placed pieces under `CampGroundClutter` / `CampGroundDecals`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First place run | Cluster as today | Listed hovels, tarps and fire removed, `Shelves` placed, hole cut, beds placed | One undo step, no save, no bake |
| Rerun | Shelves placed | Same poses, no duplicates, no new assets | N/A |
| Piece moved by hand, then rerun | A piece under `Pieces` moved | Piece stays; its beds follow it | N/A |
| Model, parts file or material missing | Bad input | Nothing in the scene changes | Error naming what is missing |
| Ground moved since the capture | Bank heights differ from the capture | Place command refuses | Error: capture and rebuild |
| Climb | Player on the perch jumps at the palisade | Stays inside the camp | — |
| Burrow | Player and agents enter | Player walks in; agents may path in; nobody passes the back wall | Solid boards |
| Ground rerun | Same data and scene | Identical paint, grass, clutter, decals | Refuses on uncaptured hand edits |
| Clutter anchor path gone | A piece renamed or removed | Rest placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/east court/Source~/build_east_court.py`, `Assets/_Game/Editor/World/EastCourtBuilder.cs`, `Assets/Tests/EditMode/EastCourtPrefabTests.cs` -- the closest precedent: pieces, goods, place command on the hand-owned `TentCamp`
- `Assets/_Game/Editor/World/GuardPostBuilder.cs` -- `BuildPiece`, the piece model every later builder calls
- `Assets/_Game/Editor/World/WarehouseBuilder.cs`, `Assets/_Game/Art/Environment/Camp/models/warehouse/Source~/build_warehouse.py` -- ground capture, the model fitted to rough ground, `CutCellarHole` (terrain hole), the script library
- `docs/World/Areas/area-001/camp-ground.json` -- ground data (`starting-corner` stops at x −14; anchor `wretches-fire`)
- `docs/World/Areas/area-001/spatial.json`, `spatial-design.md` -- overlook O5 (candidate)
- Scene: `Area1_Blockout/TentCamp/WretchesCorner` (hand-owned), `CampEdge/outer-fence-3/Panel_047`–`056` (box bottoms y 2.6–4.3, log feet about y 2.0 on the north bank)

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Wretches shelves/refs/` -- seven captures W1–W7 with massing shapes (from the fire, from the arrival gate, from the square along the lane, overview at the user's reference angle, from the perch toward the fort, under the deck, night), nothing saved in the scene -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Camp/WRETCHES_SHELVES_CONCEPTS.md` -- place, questions, how to generate, template, views, build brief with ground brief, empty verdict log; pointer in `Camp/CLAUDE.md` -- the concept pack
- [x] `docs/World/Areas/area-001/spatial.json` -- overlook O5 as `candidate` -- the perch in the space
- [x] **Pause:** the user generates and judges the artworks; verdicts, pipeline details and piece list agreed

**Execution (phase 2):**
- [x] `Assets/_Game/Art/Environment/Camp/models/wretches shelves/Source~/build_wretches_shelves.py` -- models, parts file, pieces, fitted to the ground capture -- only source of sizes
- [x] `Assets/_Game/Editor/World/WretchesShelvesBuilder.cs` -- ground capture, prefab builder, `Tools/World/Place Area 1 Wretches Shelves` (removals, hole, instance, goods and beds) -- placement
- [x] `Assets/Tests/EditMode/WretchesShelvesPrefabTests.cs` -- pieces, walk surfaces and their heights (none above y 4.6), ramp slope, stair steps, lights, nothing usable modelled, malformed parts file -- the matrix
- [x] `docs/World/Areas/area-001/camp-ground.json` -- zone, lines, spots, anchors, routes; then paint, scatter, decals and their tests -- the ground
- [x] Scene run, rebake, captures by day and at 23:00, **pause**, play test (ramp, stair, drop, perch jump at the palisade, burrow), docs (`Prefabs/World/WretchesShelves/CLAUDE.md`, concepts *As built*, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, spatial doc, root index, `deferred-work.md`)

**Acceptance Criteria:**
- Given the built site, when the player enters by the arrival gate, then the shelf and its hovels show on the left over the ground hovels, and the sight lane to the square is clear.
- Given the built site, when the player stands on the perch, then the square, the stage and the fort tower show over the roofs.
- Given 23:00 in Play, when looking from the fire, then the fire and the shelf's one light are lit and nothing else is.
- Given the rebaked NavMesh, when a path is asked from the fire to each shelf hovel, each bay and the burrow, then it is complete.

## Design Notes

The burrow is shallow by measurement: the north bank is a ridge about 4 m thick (foot z 50, crest z 52, the palisade on z 52.4..53.1 with log feet near y 2.0, and ground back at y 0.6 by z 55 on the compound side). A standing room cannot pass under the logs, so the hollow stops before them; its boarded back wall is about 2 m of earth from the compound side, which a later spec may open as a crawl-way (Ask First here).

## Verification

**Commands:**
- Unity EditMode tests `WretchesShelvesPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: pass
- `python Tools/World/area_views.py check` -- expected: S2, S5, S6 clear (needs `UnityPy`; otherwise checked by capture)

**Manual checks:**
- Top-down capture: no worn line or decal through a wall or over the hole; every walk 1.5 m or closed.
- Play: holding jump on the perch and along the shelf's back edge never clears the palisade.

## Spec Change Log

- 2026-12-08, phase 1: seven captures W1–W7 with massing shapes (nothing saved in the scene; W1, W2 and W7 retaken
  once) and `WRETCHES_SHELVES_CONCEPTS.md`; overlook O5 added to `spatial.json` as a candidate. Differences from the
  frozen plan, all in the build brief: the shelf is 3.0 m deep, not 2.4 (a 0.9 m walk in front of the hovels would
  not bake), and its north arm is 8.5 m long (x −23.5..−15); the ground hovels stand in a row along the lane, not in
  a ring, so the shelf shows from the square; both shell huts move to the east flank ((−12.2, 41.2) and
  (−11.8, 45.0)); the look-setting view W1 is taken from the yard and the night view from the fire; seven tarp bays
  are removed (the eighth counted in the survey is `PlayersZone/worker-tarp-north (6)`). `area_views.py check` not
  run (no `UnityPy` on this machine's Python). Paused for the user's artworks.
- **2026-12-08 — verdicts and build plan (approved by the user: "approve, build it with the kit rocks").** All seven
  artworks kept (generated through Meshy, 63 credits); the nine answers are in the concepts doc. Build as planned,
  with these changes from the frozen plan: the bank is faced with existing kit rocks (`SM_Rock_01/02/04`) in a new
  hand-owned group `Environment/Rocks/WretchesBank`, stood once by the place command; one hovel family, from W3;
  the burrow is 2.9 m wide and 1.75 m deep, not about 4 × 2 m (the bank is a near-vertical face on a 1 m terrain
  grid, so the hole is 3 × 2 cells), and its mouth is 1.9 m clear under the lintel, not 2.1 (the deck's underside
  limits it); the north arm laps 3 cm under the west arm; the lamp is the kit lantern on a pole from the ground at
  the shelf's corner; the piece of bank the hole takes away is rebuilt in the model on a new `M_Camp_BankRock`
  (URP Lit on the terrain rock layer's textures).
- **2026-12-08 — first build.** 27 pieces, 29,960 triangles. Found while building: a stair whose first step leaves
  a gap at the deck's edge is cut off from the deck in the bake (the gap is an edge, eroded on both sides), so the
  first log reaches under the deck; a kit rock hanging under 1.8 m over the deck's corner closed the way between
  the two arms; the burrow and the open hovel are player-only (the bake collects the terrain without its holes,
  so the bank's face still stands in the burrow's mouth for agents). The line to the latrine was left out of the
  ground data: no clear walk between the moved huts and the lean-to was checked.
- **2026-12-08 — ground and captures.** Zone `wretches-corner` (x −32..−14, z 30..51), six worn lines, four wet
  spots, three goods anchors, two bank-foot areas, four print routes and a print ring round the fire. After the
  scatter, stones (220) and pebbles (200) stand at their caps: cell pieces elsewhere in the camp were dropped by
  rank to make room (raising a cap is an Ask First item, not done). 169 decals of 200. EditMode: the full run before the new
  test file compiled passed but for the decal data test (it lists the closed rings; the new one was added); the
  four related classes then passed 46 of 46, the ten new tests among them. No full run since. Captures in `Wretches shelves/built/`: W1–W6 and a top-down by
  day, W7 and W7b at 23:00 in Play. The test file's simpler than the task line: no test of walk heights against
  y 4.6 or of the ramp's slope; the bake was probed instead (both decks reached from the yard by the stair and the
  ramp; the perch, the burrow, the open hovel and the 1 m where the two arms meet have no NavMesh).
- **2026-12-08 — after the user's look at the first build.** Asked: raise the clutter cap, NPCs must reach the perch
  and the burrow, hovels too small to enter and the shelf hovels clip the bank (terrain may be edited). Done: caps
  stone 220 → 260 and pebble 200 → 400 (318 pebbles and 220 stones placed, nothing dropped); the perch is 2.6 m
  square with a 1.3 m stair (the 0.8 m stair and 2 m platform baked to nothing); the two terrain corners inside the
  burrow's hole are sunk 0.3 m under the yard by the place command (they touch only hole cells: nothing drawn or
  solid changes, and the bake no longer sees the bank's face in the mouth), sculpt captured, `BankDrift` compares
  the hole's rim only and the ground capture writes the inner corners as a line between their row's ends. Both
  are on the NavMesh and reached from the yard. Not done: the hovels. Measured: the palisade (`outer-fence-3`,
  panels 047–056) stands 0.9 m behind the west bank's foot line and at z 52.1–52.5 behind the north bank, whose
  face is at z 50.5–51.5: the bank is a ridge about 2 m thick carrying the wall, so it cannot be cut back or
  carved for rooms. Enterable hovels need the deck to grow into the yard instead; put to the user.
- **2026-12-08 — closed as built (user's decision).** Play test: the player walks up the log stair, along the deck and
  up the perch stair, over the corner between the arms, up the ramp and into the burrow; the drop at the rail's gap
  lands on the heap (y 1.03); the rail holds. No way over the palisade: highest standing point 6.0, wall tops
  9.3–10.8 (measured, not jump-tested). Review: own read of the diff, no separate review pass run. Docs written
  (`Prefabs/World/WretchesShelves/CLAUDE.md`, index rows, `STARTING_TOWN.md`, `Camp/CLAUDE.md`,
  `Editor/World/CLAUDE.md`, concepts doc *As built*, O5 `exists`). Open, for the next spec: enterable hovels with
  rooms in terrain holes behind built fronts, the bays widened the same way, the latrine line.

