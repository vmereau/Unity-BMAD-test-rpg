---
title: 'Area 1 garrison: concept pack, then the closed guards'' quarter as movable pieces'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: 'ce479366'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/ForgeStore/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The garrison is four graybox buildings round an open yard. Anyone walks through it, nothing says who lives there, and joining the Company opens no door.

**Approach:** Two phases. First a concept pack: captures with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome) and judged. Then the build, from kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-22; world x, z; +x is the fort road, +z the Timberworks). The Company's men live better than the workers and know it: sound roofs, clean water, meat on the fire. Sturdier than the huts, rougher than the warehouse, slack because nobody inspects it.
  - **Enclosure:** building backs are the wall; upright logs close the four gaps: the front (x −12.4, z −36.2 to the barracks' corner at (−15, −41.3)), the north alley (x −32.6..−27, z ≈ −25.4), the staff house's west end to the bank (x −49..−45.7), and the armoury's back corner to the fields gate.
  - **Main gate:** 3 m on the fort road, z −36.2..−33.2, Company banner. **Second gate:** 2 m in the north alley. Both stand open, no lock.
  - **Gate tower** against the alehouse side of the main gate, x −14..−10.8, z −33.2..−30: sergeant's room at the foot (cot, desk, armoury key hook), ladder, deck about 4 m, roof under 7.5 m, the alarm bell on it.
  - **Barracks:** same footprint, six bunks, the stone armoury at the east end.
  - **Staff house** (the chiefs), where the user moved it: raised porch on the yard; the end rooms swap, so the pay office is at the east end with its hatch on the alley, north of the second gate, and the ledger room is at the west end.
  - **The Short Measure:** public front door on the fort road; guards' back door on the yard, the player's second way in.
  - **Yard:** pells, butts, well and fire stay; new guards' mess under canvas by the fire, new arms bench (grindstone, shields, spears). The grain store stays on its stilts, closed to the alley.
- Restricted: the yard, barracks, staff house and tower at all hours until the player joins the Company (`_legalWhile` = `FactionMemberFact_Company`); armoury and ledger room always, for everyone. Boxes never overlap. The alehouse and the pay hatch are free.
- Beds, seats, chests, trade goods and quest objects inside keep their save ids and work; every guard reaches bed, yard spot and post. Harl's `Spot_RacketGuard_Night` moves to the alehouse's road side. A spot each for a watchman (deck) and a sergeant (room), unused for now.
- On the NavMesh and clear: the fort road, the walk inner gate → fields gate, the Timberworks lane. Doorways 2.1 × 1 m, steps under 0.3 m. Props within 2 m of the palisade stay under 1.2 m; no roof gives a jump over it.
- `M_Camp_*` / fort stone on kit textures, kit materials never edited, kit props size- and triangle-checked. Night lights with `ClockNightLight`: gate, second gate, porch, alehouse door, barracks, sergeant's room.
- Built as **pieces the user can move by hand** (`Garrison/Pieces/<name>`); one Blender script is the only source of sizes and first poses; saved hand edits win; beds, spots, seats and ladder follow the pieces as they stand. Restricted areas are hand-owned once built.
- The ground is data in `camp-ground.json`, laid after the build (paint → scatter → decals), hand edits captured first, nothing changed outside the plot: a new zone, worn lines gate → barracks, well, fire, porch, second gate; mud at the well and gates; grass only at wall feet and the bank. `MAX_DECALS` rises from 279 to at most 300.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or model generation (views and cost first). More than 60,000 triangles. Terrain changes. Moving a neighbour, road, lane or palisade panel. More restricted ground than above. A raised clutter cap, a new terrain layer, clutter mesh or decal texture; more than 300 decals.

**Never:** Locks, keys, loot, dialogue, quests, NPCs or routines beyond Harl's spot. A muster board, baggage cart, kennels, barber-surgeon or workers' graves. The Timberworks, the fields gate. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter; invisible walls.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefab and materials present | Graybox replaced once; same poses, no duplicates or new assets | N/A |
| Piece moved by hand, place command rerun | Built | Beds, seats, spots, ladder follow; an existing restricted area stays | N/A |
| Model, parts file or material missing | Any | Graybox garrison as today | Error names what is missing |
| Outsider in the yard | Any hour, seen by a guard | One trespass warning, then a fight | N/A |
| Company member | Yard / armoury | Free / trespass | N/A |
| Outsider in the alehouse or at the pay hatch | Any hour | No trespass | N/A |
| Uncaptured ground or clutter edits | Live differs from capture | The ground run refuses before changing anything | Names the capture command |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1Garrison.cs`, `Area1SitesBuilder.cs` -- today's graybox and its owner; the garrison features of `docs/World/Areas/area-001/layout.json`, with moved roots in `hand-edits.json`
- `Assets/_Game/Editor/World/ForgeStoreBuilder.cs`; `Art/Environment/Camp/models/forge store/Source~/` -- a Sites root seated as movable pieces with a place command: the model to copy
- `Assets/_Game/Editor/World/CampGatesBuilder.cs` -- hollow log tower with a ladder, `BuildLadder`; `PalisadeKit.cs` -- log walls
- `Assets/_Game/Scripts/World/INTERACTION.md` -- `RestrictedArea` legal window; `RestrictedAreas/RA_GuardPost` -- the Company precedent
- `StartingTown.unity`: `Camp/Garrison`, `Camp/TradeGoods/Garrison`, `Quests/TitheBarnShortfall/BarnGuardBed`, `SmugglersTunnel/GateGuardBed` and `/GateGuardChest`, `NpcRoutineSpots`, `Outskirts/SouthWestCamp` (hand-placed dressing)

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render L1–L7 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Garrison/refs/`; reload unsaved -- the inputs of the artworks. L1 gate from the fort road (sets the look), L2 yard from the gate, L3 porch and north alley, L4 barracks, L5 tower and sergeant's room, L6 overview, L7 gate at night
- [x] `Assets/_Game/Art/Environment/Camp/GARRISON_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, seven views, build and ground brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks generated and judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py` -- FBX, parts file, `.blend`; every element inside a piece
- [x] `Assets/_Game/Editor/World/GarrisonBuilder.cs`, `Area1SitesBuilder.cs` -- prefab from the parts file, seated by Sites, graybox fallback; place command for beds, seats, chests, spots, ladder and restricted areas
- [x] `Assets/Tests/EditMode/GarrisonPrefabTests.cs` -- doorways, walk surfaces, clear lanes, closed enclosure, lights, restricted boxes inside their rooms and apart, every piece's pose, malformed parts file
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- Sites run, place command, rebake, save
- [x] `docs/World/Areas/area-001/camp-ground.json`, `CampDecalRules.cs` -- the plot's ground data and the cap; capture, paint, scatter, decals; their tests
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Garrison/built/` -- every view by day, L7 at 23:00 in Play, a top-down
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, `Prefabs/World/Garrison/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, area docs (what was left out), NPC sheets and routine cast, `spatial.json` (tower overlook, `candidate`), `GROUND_CONCEPTS.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built site, when an agent paths from the fort road, then it enters the yard only by the main gate, the second gate or the alehouse, and reaches all six bunks, the well, the fire, the porch and the drill spots.
- Given 14:00 and 23:00 in Play, when the guards' routines have run, then each stands at his spot or sleeps in his bed, and Harl is outside the yard.
- Given the closed yard, when an agent paths from the wood opening to the fort gate, then the path is complete round the outside.

## Spec Change Log

- **2026-12-22, phase 1.** Seven captures L1-L7 from temporary massing shapes; the scene was reloaded unsaved (checksum unchanged). Found while massing: a sixth small gap, 0.8 m between the tower and the alehouse, closed with logs; the six beds stand on the graybox's 0.7 m bunk blocks and must come down to the floor; a barrel and a crate of the user's `Outskirts/SouthWestCamp` stand in the front log wall (ask before moving). L1 generated in Tripo Studio, first pass, 0 credits.
- **2026-12-22, artworks.** The user took L1 as the look. L2-L7 generated in Tripo Studio with L1 as second reference, 0 credits; one retry of three used (L3, whose first pass dropped the log wall; its paragraph was reworded). Verdicts, answers to the nine questions and the build plan are in the concepts doc. To settle at pause 1: about 65,000-75,000 triangles against 60,000, and moving the user's barrel and crate.
- **2026-12-22, pause 1.** The user agreed the plan, raised the triangle cap to 75,000 and allowed the barrel and the crate of `Outskirts/SouthWestCamp` to move beside the arms bench.
- **2026-12-22, phase 2 build.** 31 pieces, 74,558 triangles (cap 75,000). Ground: no litter piece added or lost camp-wide (1,178), 294 decals (cap 279 -> 300). Deviations: Sites was not run on the live scene (only the `Garrison` root was swapped), because it would bring back `RampGate/FieldsGate/Pieces/Hurdle`, removed by hand and not saved as a hand edit; the grain store's door stands off centre because of the user's food rack; the barrel moved 0.55 m, the crate about 5 m; new material `M_Camp_StrawPale`. After the first captures: battens under the lowest shingles, tighter stones, the log wall at the tower lengthened, the banner clear of its beam, straw butts with rope rings.
- **2026-12-22, pause 2 and play test.** The user judged the captures ("Looks right"). Walked: every route, six beds; trespass, warning then fight, member access, guards at 14:00 and 23:00. Fixed on the way: the armoury's step (0.28 below its floor), porch steps widened to 2.6 m, rails at the porch's ends.
- **2026-12-22, review** (blind, edge cases, acceptance). Patched: the bench and five guards' spots follow `Well` and `Pell_0`; a stale prefab is refused (poses, colliders, meshes); a small piece deleted by hand no longer stops the commands; a missing or turned box is reported; the tower's ladder, the thresholds and the wall feet are now restricted ground; Harl's spot moved 0.4 m clear of the road; missing barracks plates; the tower's east window is open; the parts file is checked before the import. Tests: a flood of the yard for ways out and unrestricted ground, all three lanes. Final model 74,244 triangles. Play was not run again after these; walks were redone in edit mode.
- **Rejected or deferred at review:** the old `Garrison/...` rows of `hand-edits.json` stay (the graybox needs them); in the fallback the beds stand in its bunk blocks (its error says so); duplicate names in the parts file and building with StartingTown closed (`deferred-work.md`). "Boxes never overlap" is read as the two areas: boxes of one area may. The main gate is 3.1 m between post middles, 2.76 m clear.
- **2026-12-22, the user's decision:** "no roof gives a jump over it" does not hold: from inside, a player can climb to the barracks' roof and jump `outer-fence` panels 003-009. The user keeps the palisade as it is.
- **Files not named in a task line:** `GuardPostBuilder.cs` (shared piece code), `build_forge_store.py` (optional slope width), `M_Camp_StrawPale.mat`, `CampDecalRules.cs`.

## Design Notes

- **Tower on the alehouse side:** beside the barracks, a roof-to-roof jump would clear the palisade 4 m behind the ridge. Under 7.5 m it shows from neither the camp square nor the arrival gate, so the fort keep stays the only landmark.
- **Known effects:** Edwy in the yard, 14–21, can be reached only by trespassing; he is still at his gate 21–06. Nobody is awake inside 22:00–06:00 or 08:00–14:00 until a later spec adds the watchman and the sergeant.

## Verification

**Commands:**
- EditMode `GarrisonPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before (S1 and S3 blocked)

**Manual checks:**
- `git status` after phase 1 shows no scene, terrain or data change.

## Suggested Review Order

**The layout: one script, movable pieces**

- Every size and first pose starts here.
  [`build_garrison.py:140`](../../Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py#L140)
- Six log walls close what the buildings' backs leave open.
  [`build_garrison.py:93`](../../Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py#L93)

**Who may stand where**

- The restricted boxes: which follow a piece, which are fixed.
  [`build_garrison.py:112`](../../Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py#L112)
- Builds an area only when missing; warns when a box is out of step.
  [`GarrisonBuilder.cs:800`](../../Assets/_Game/Editor/World/GarrisonBuilder.cs#L800)

**Settling the scene's own objects**

- Reads the pieces as they stand; checks everything before moving anything.
  [`GarrisonBuilder.cs:642`](../../Assets/_Game/Editor/World/GarrisonBuilder.cs#L642)
- The bench and five guards' spots follow the well and a pell.
  [`GarrisonBuilder.cs:121`](../../Assets/_Game/Editor/World/GarrisonBuilder.cs#L121)

**When the prefab may be used**

- The graybox stands in when anything is missing or moved.
  [`GarrisonBuilder.cs:567`](../../Assets/_Game/Editor/World/GarrisonBuilder.cs#L567)
- A prefab older than its parts file is refused, piece by piece.
  [`GarrisonBuilder.cs:349`](../../Assets/_Game/Editor/World/GarrisonBuilder.cs#L349)
- Sites seats the prefab, or logs why it built the graybox.
  [`Area1SitesBuilder.cs:640`](../../Assets/_Game/Editor/World/Area1SitesBuilder.cs#L640)

**Peripherals**

- Floods the yard: no way out, no unrestricted ground.
  [`GarrisonPrefabTests.cs:247`](../../Assets/Tests/EditMode/GarrisonPrefabTests.cs#L247)
- The decal cap, raised from 279 to 300.
  [`CampDecalRules.cs:23`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L23)
- How to move a piece, and the known limits.
  [`CLAUDE.md:94`](../../Assets/_Game/Prefabs/World/Garrison/CLAUDE.md#L94)
