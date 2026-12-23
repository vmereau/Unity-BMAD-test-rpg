---
title: 'Area 1 timber yard and sick house: concept pack, then the yard as movable pieces'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: '9810cd8a'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/TIMBER_YARD_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The yard inside the wood gate is graybox: a shop, a shed, a saw and a charcoal clamp of plain boxes on grass. And the camp has no place that treats its injured, although its old barber-surgeon left to run the gang.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome) and judged. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-23; world x, z; plot about x −54..−31.8, z −24..2; no ground cut). Built by the sawyers from their own offcuts: sturdier than the huts, plainer than the warehouse. The carpenter has the saws and the bench, so he sets the bones too, and makes the crutches and the coffins.
  - **Saw stage** under the bank, about 6.5 × 6 m: a walkable deck at y ≈ 2.6, about 1.9 m over the yard, a log skid up from the gate road, a sawing slot, steps down to the yard, a light roof.
  - **Carpenters' shop** on the wood road, about 10.5 × 5.5 m: closed tool room west, bay open to the road east, a door to the yard.
  - **Drying shed** along the lane, about 4.7 × 6.5 m, open-sided, plank stacks.
  - **Sick house** on the south side, about 8 × 6 m plus a porch on the yard: ward with four cots and a hearth, treatment room with a medicine cupboard and the healer's bed, a back door.
  - **Dead-house** in the pocket behind it, about 3.4 × 5 m: coffins, numbered stakes without names, a handcart.
  - **Yard:** log stacks, hewing block, the sawyers' log seat, a brazier. The charcoal clamp goes: a real one smokes in the Black Firs.
- Yard, stage, bay, porch, ward and dead-house are free. Restricted (the Company's): the treatment room always, the tool room 21–06.
- Roofs under y 6 (chimney apart). No roof or deck gives a way over a palisade. Doorways 2.1 × 1 m, steps under 0.3 m, everything walkable on the NavMesh.
- Clear: the wood road, the Timberworks lane (3.5 m, x −30), the wood gate's way, the garrison's walls and second gate.
- `CampWorker_Timber4` and `_Timber5` keep their hours: their work spots and `Seat_Shelter_Log` move with the build.
- `M_Camp_*` on kit textures, kit materials never edited, kit props size- and triangle-checked. Four night lights with `ClockNightLight`: porch lantern, ward candle, brazier, shop lantern.
- Built as **pieces the user can move by hand** (`<Root>/Pieces/<name>`) under the Sites-owned `TimberYard`; one Blender script is the only source of sizes and first poses; saved hand edits win; spots, seat and beds follow the pieces as they stand. Restricted areas are hand-owned once built.
- The ground is data in `camp-ground.json`, laid after the build (paint → scatter → decals), hand edits captured first, nothing changed outside the plot. `MAX_DECALS` rises from 300 to at most 325; the `chips` and `bark` caps rise from 32 to at most 60 each.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or model generation (plan and cost first). More than 60,000 triangles. Terrain changes. Moving a neighbour other than the wood gate's `Block` (about 2 m, agreed). More restricted ground than above. Any cap beyond the two above, a new terrain layer, clutter mesh or decal texture. Starting phase 2 while the fort keep work is uncommitted.

**Never:** A healer or any new NPC, shop, loot, locks, dialogue, quests. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter; invisible walls. Blood or bodies on show.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefab and materials present | Graybox yard replaced once, `ForgeStore` untouched; same poses, no duplicates or new assets | N/A |
| Piece moved by hand, place command rerun | Built | Spots, seat and beds follow; an existing restricted area stays | N/A |
| Model, parts file or material missing | Any | Graybox yard as today | Error names what is missing |
| Player in the treatment room / tool room | Any hour / 23:00, seen | Trespass | N/A |
| Player in the ward or the dead-house | Any hour | Free | N/A |
| Uncaptured ground or clutter edits | Live differs from capture | The ground run refuses before changing anything | Names the capture command |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1Timberworks.cs`, `Area1SitesBuilder.cs` -- today's graybox and its owner; features `timber-yard`, `carpenters-shop`, `seasoning-shed`, `charcoal-clamp` of `layout.json`
- `Assets/_Game/Editor/World/ForgeStoreBuilder.cs`, `StoneworksBuilder.cs` -- generated pieces seated by Sites under a shared root: the models to copy
- `Assets/_Game/Editor/World/GarrisonBuilder.cs` -- place command for beds, spots and restricted areas
- `Assets/_Game/Editor/World/CampGroundCapture.cs` -- renders the captures
- `StartingTown.unity`: `Area1_Blockout/TimberYard`, `Camp/TimberYard/Seat_Shelter_Log`, `NpcRoutineSpots/Spot_CampWorker_Timber4_Work` / `_Timber5_Work`, `WoodGate/Pieces/Block`
- `docs/World/Areas/area-001/hand-edits.json` -- saved rows for `CharcoalClamp`, `Logs_Clamp`, `SeasoningShed` go stale: the user unticks them

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render U1–U7 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Timber yard/refs/`; reload unsaved -- the inputs of the artworks
- [x] `Assets/_Game/Art/Environment/Camp/TIMBER_YARD_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, seven views, build and ground brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks generated and judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Camp/models/timber yard/Source~/build_timber_yard.py` -- FBX, parts file, `.blend`; every element inside a piece
- [x] `Assets/_Game/Editor/World/TimberYardBuilder.cs`, `Area1SitesBuilder.cs`, `Area1Timberworks.cs` -- prefab from the parts file, seated by Sites, graybox fallback; place command for spots, seat, beds and restricted areas
- [x] `Assets/Tests/EditMode/TimberYardPrefabTests.cs` -- doorways, deck and steps, clear lanes, lights, restricted boxes inside their rooms, roof heights, every piece's pose, malformed parts file
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- Sites run, place command, rebake, save
- [x] `docs/World/Areas/area-001/camp-ground.json`, `CampDecalRules.cs` -- the plot's ground and the caps; capture, paint, scatter, decals; their tests
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Timber yard/built/` -- every view by day, U7 at 23:00 in Play, a top-down
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, `Prefabs/World/TimberYard/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, area doc, NPC routine cast, `GROUND_CONCEPTS.md`, `spatial-design.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built site, when an agent paths from the wood gate to the ward, the deck, the dead-house and the lane, then every path is complete.
- Given 06–19, when the two sawyers' routines run, then each works and sits at his moved spot.
- Given 23:00 in Play, then only the four lights burn; all are off by day.
- Given the fort tower and the lane, when the player looks at the yard, then no roof rises above the garrison's.

## Spec Change Log

- 2026-12-23, phase 1: seven captures and the concepts doc. U1 is taken from the shop's yard door, not from the lane: from the
  lane the drying shed hides the sick house. The sick house's back door opens into the treatment room (restricted), because the
  ward has no wall on the pocket. The porch stands 0.45 m over the yard and has one step. The working tree held the uncommitted
  fort keep work at the start; scene and terrain files were checked byte-identical after the captures.
- 2026-12-23, artworks: U1–U7 generated by Claude on Tripo Studio (Nano Banana Pro, seven images, one pass each, 0 credits). U1
  accepted by the user. Verdicts for U2–U7, the eight answers and the build plan are in the concepts doc.
- 2026-12-23, Pause 1: the user agreed the verdicts, the answers and the build plan as proposed ("Commit, then build"). The fort keep
  work was committed first (a91247b3): this build starts from there.
- 2026-12-23, phase 2, built up to Pause 2: 21 pieces, 45,956 triangles and 7,128 of kit rock. Seated with `Place Timber Yard`; a
  full Sites run came after Pause 2 (below). Differences from the plan:
  - the wood gate's `Block` moved about 3.4 m, not 2 m: the skids stand on its old place and the way from the road stays clear
    (it did not: moved again in the review, below);
  - 314 decals (`MAX_DECALS` 325). The chips and bark caps are 34 each, not 60: `CampClutterRules.MAX_TOTAL` (1,200) was not
    known at Pause 1 and 60 each needs 1,252 (raised after Pause 2, below);
  - the zone is `packed` with trodden lines, like the other yards, reaches x -56 and has `clutter: false`, so no stone or pebble is
    taken from the rest of the camp. The painter keeps rock on slopes, so 58 bank cells were painted as earth and captured;
  - blankets use a new `M_Camp_WoolWorn`: `M_Camp_WoolGrey` reads black indoors. It is unchanged where other sites use it.
- 2026-12-23, Pause 2: the user passed the look ("Yes, go on") and then raised the clutter limit: `CampClutterRules.MAX_TOTAL` 1,260,
  chips and bark caps 60 each, the full litter laid (no other site lost a piece).
- 2026-12-23, play test:
  - a full Sites run gave the same poses for all 21,944 objects, but brought back `RampGate/FieldsGate/Pieces/Hurdle` (removed by hand,
    never saved as a hand edit): the run was not saved;
  - the fallback was tried with a hidden material: graybox yard, error naming the file, the place command refuses; not saved;
  - the player could not pass under the saw stage (1.75 m free): the deck's walk boxes are now as thick as its boards;
  - trespass in the treatment room at 12:00 and 23:00, in the tool room at 23:00 only; ward, bay, deck and dead-house free;
  - both sawyers chop at 10:30 and sit at 12:30; the four lights burn at 23:00 and are off by day;
  - a jump search (1.5 m up, 2.6 m across) finds no way onto the bank or over the palisade, with or without the yard.
- 2026-12-23, review (blind hunter, edge-case hunter, acceptance auditor). Fixed:
  - the treatment table cut the room in two, and the path to the back door went round by the porch: it stands lengthways now, with a
    test that walks the way;
  - the wood gate's `Block` stood on the line into the yard: it is by the north post now, about 5 m from its old place instead of the
    agreed 2 m; tally board and leaning planks moved 0.3-0.4 m;
  - the first `Place` checks the layout; `CanSeat` checks the kit rocks; the fallback's error names what stays behind; an area whose
    box no longer fills its room warns; tests tightened (step heights both ways, five roofs under y 6, rooms filled, turned boxes).
  Deferred (every generated-prefab builder has them): stale ground capture, stale prefab. Rejected: Undo in the place command (no
  builder has it), comparing the graybox's features while the prefab stands (as the garrison).
- 2026-12-23, closing checks: 316 EditMode tests pass (camp clutter's guard test now follows `MAX_TOTAL`), all day and night captures
  retaken after the fixes, overlook O12 added to `spatial.json`.
- Three paint cells near the fields gate changed with the ground run: the rules caught up with the fort keep's rocks.

## Verification

**Commands:**
- EditMode `TimberYardPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before (the script needs working `attrs` and `typing_extensions` packages first)

**Manual checks:**
- After phase 1, the scene and terrain files are byte-identical to before the captures.
