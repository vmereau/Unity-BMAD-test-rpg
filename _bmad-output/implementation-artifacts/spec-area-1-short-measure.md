---
title: 'Area 1 Short Measure: concept pack, then the two-storey tavern as movable pieces'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: '58f42978'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Garrison/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Short Measure is one small alehouse room beside a barred grain store and a graybox carpenters' shop. The camp has no place where everyone meets, and none where a traveller can sleep.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome) and judged. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-22; world x, z; +x is the fort road, +z the Timberworks lane). The Company joined two buildings: the old alehouse, raised by a floor, and a taller hall on the carpenters' plot. Two gables side by side on the road; the old road door is boarded up.
  - **Footprint** x −27.4..−11.6, z −28.9..−13.6. North house z −22.4..−13.6, ridge y ≈ 9.3; south house z −28.9..−22.4, ridge y ≈ 8.4. Floor y ≈ 0.85, upper floor y ≈ 4.05.
  - **Common room** x −21.9..−11.6 of the north house, open to the roof: main door on the road (z ≈ −19.6), bar by the kitchen, hearth on the south wall, stair on the north wall, about 6 m clear in the middle.
  - **Guards' corner** x −19..−11.6 of the south house: a hearth back to back with the common room's, a door to it and one to the garrison yard (x ≈ −15).
  - **Kitchen** x −27.4..−21.9 of the north house: door on the back alley, service stair to the dormitory. **Ration store** (the old grain store) x −27.4..−22.3 of the south house, entered from the kitchen. **Cask room** between it and the guards' corner.
  - **Cellar** under the cask room and the ration store, floor y ≈ −1.7: way down from the cask room, barrel hatch on the alley north of the second gate.
  - **Upstairs:** a gallery round the west and south sides of the common room; three guest rooms over the guards' corner, a six-pallet dormitory over the kitchen, the keeper's room over the ration store.
  - **Balcony** on the road from room 3, over the boarded door. **Yard window** in room 2 over a lean-to roof in the garrison yard.
  - **Carpenters' shop** moves to the timber yard, about (−41, −1.5), 9 × 6 m with a cooper's corner, in the tool shelter's place: graybox, finished later with the timber yard. The carts, tally board and logs it meets shift a few metres.
- Common room, gallery and stair are free to all. The guards' corner is restricted until the player joins the Company (`FactionMemberFact_Company`). Kitchen, ration store, cask room, cellar and keeper's room belong to the house. Boxes of different areas never overlap.
- The garrison stays closed: the tavern's south and west walls replace the alehouse and the grain store in its ring; its other pieces keep their poses. Harl's `Spot_RacketGuard_Night` stays on the road side.
- On the NavMesh and clear: the fort road, the Timberworks lane, the alley from the lane to the pay hatch and the second gate, the wood road. Doorways 2.1 × 1 m, steps under 0.3 m, both stairs walked by NPCs.
- No sightline of `spatial.json` blocked; ridges under y 9.5, so the keep stays the only landmark.
- `M_Camp_*` on kit textures, kit materials never edited, kit props size- and triangle-checked. Night lights with `ClockNightLight`.
- Built as **pieces the user can move by hand** (`<Root>/Pieces/<name>`); one Blender script is the only source of sizes and first poses; saved hand edits win; gameplay objects follow the pieces as they stand. Restricted areas are hand-owned once built.
- The ground is data in `camp-ground.json`, laid after the build (paint → scatter → decals), hand edits captured first, nothing changed outside the plots: worn lines road → main door and lane → kitchen door → second gate, mud at the hatch and the kitchen door, grass at wall feet.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** An image or model generation that costs credits. More than 75,000 triangles for tavern and cellar. Terrain changes other than the cellar's hole. Moving the user's food rack (`SM_FoodStorage_01a`, inside the footprint) other than about 1.5 m into the yard. Moving any other neighbour, road, lane or waypoint. More restricted ground than above. A raised clutter or decal cap, a new terrain layer, clutter mesh or decal texture.

**Never:** The keeper or any new NPC, routine, dialogue, quest, room rent, loot, lock or key. The final look of the carpenters' shop or the timber yard. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter; invisible walls.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefab and materials present | Old pieces replaced once; same poses, no duplicates or new assets | N/A |
| Piece moved by hand, place command rerun | Built | Beds and spots follow; an existing restricted area stays | N/A |
| Model, parts file or material missing | Any | Nothing changed, or the graybox fallback | Error names what is missing |
| Worker in the common room or gallery | Any hour | No trespass | N/A |
| Outsider in the guards' corner | Seen by a guard | One trespass warning, then a fight | N/A |
| Ground rerun after a moved piece | Built | Grass and anchored litter follow; worn lines and decals do not | N/A |
| Uncaptured ground or clutter edits | Live differs from capture | The ground run refuses before changing anything | Names the capture command |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/GarrisonBuilder.cs`, `Art/Environment/Camp/models/garrison/Source~/build_garrison.py` -- hold `ShortMeasure`, `GrainStore`, `Casks`, `AlehouseBench`, and the log walls that meet them; the script is the library to load
- `Assets/_Game/Editor/World/Area1SitesBuilder.cs`, `Area1Garrison.cs`, `Area1Timberworks.cs` -- owner and grayboxes; features `short-measure`, `grain-store`, `carpenters-shop` of `layout.json`
- `Assets/_Game/Editor/World/GangCornerBuilder.cs`, `Area1TerrainBuilder.cs` -- a cellar under a terrain hole, `CutHoles`
- `Assets/_Game/Editor/World/GuardPostBuilder.cs` -- `BuildPiece`, `Place`: the shared piece code
- `Assets/Tests/EditMode/GarrisonPrefabTests.cs` -- names both removed buildings
- `StartingTown.unity`: `RestrictedAreas/RA_Garrison`, `NpcRoutineSpots/Spot_RacketGuard_Night`, `Outskirts/SouthWestCamp`

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render M1–M7 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Short Measure/refs/`; reload unsaved -- the inputs of the artworks. M1 front from the fort road (sets the look), M2 common room from the door, M3 common room from the gallery, M4 guards' corner, M5 back alley, M6 overview, M7 front at night
- [x] `Assets/_Game/Art/Environment/Camp/SHORT_MEASURE_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, seven views, build and ground brief, verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks generated and judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Camp/models/short measure/Source~/build_short_measure.py` -- FBX, parts file, `.blend`; every element inside a piece
- [x] `build_garrison.py`, `GarrisonBuilder.cs` -- the garrison without its alehouse and grain store, walls refitted
- [x] `Assets/_Game/Editor/World/ShortMeasureBuilder.cs`, `Area1SitesBuilder.cs`, `Area1TerrainBuilder.cs` -- prefab, seating, cellar hole, place command
- [x] `Area1Timberworks.cs`, `layout.json` -- the smaller carpenters' shop at the wood gate
- [x] `Assets/Tests/EditMode/ShortMeasurePrefabTests.cs`, `GarrisonPrefabTests.cs` -- doorways, stairs, walk surfaces, clear lanes, closed garrison, lights, restricted boxes, every piece's pose, malformed parts file
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- place, rebake, save
- [x] `docs/World/Areas/area-001/camp-ground.json` -- the ground data; capture, paint, scatter, decals; their tests
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Short Measure/built/` -- every view by day, M7 at 23:00 in Play, a top-down
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, `Prefabs/World/ShortMeasure/CLAUDE.md`, `Prefabs/World/Garrison/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, area doc, `GROUND_CONCEPTS.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built site, when an agent paths from the fort road, then it reaches the bar, the gallery, every room upstairs, the kitchen, the cellar and the guards' corner.
- Given the built site, when an agent paths from the Timberworks lane, then it reaches the pay hatch and the second gate without entering the tavern.
- Given the garrison's flood test, when it runs from the yard, then the only ways out are the main gate, the second gate and the guards' corner.

## Spec Change Log

- **2026-12-22, approval.** The user agreed the program in conversation ("Yes, go ahead") before this file was written; it was not shown again before the captures. The working tree held eight modified files that are not part of this work (two font assets, six glossary assets): left alone.
- **2026-12-22, phase 1.** Seven captures, concepts doc, seven artworks (Tripo Studio, Nano Banana Pro, ten generations, 0 credits). M2 keeps its first pass for the look only. The brief raises the eaves 0.35 m over the captures: the guest room doors had 1.9 m under the valley. Waiting at pause 1; the triangle estimate (73,000) comes with a proposal to raise the cap to 85,000.
- **2026-12-22, pause 1.** The user agreed the look and the build plan ("Yes, build it"), with the triangle cap at 85,000 instead of the 75,000 of the frozen block.
- **2026-12-22, phase 2.** Built: 21 pieces, 65,015 triangles; the garrison without its alehouse and grain store, 27 pieces, 53,930. Deviations: the yard window goes down to the floor; the terrain corners inside the cellar's hole are sunk under its floor and the sculpt recaptured; `RA_Garrison` lost its box `StoreSteps` and `SecondGate` is narrower; the kitchen door has no mud spot of its own (the two agreed wet spots are at the tub and the hatch); a fourth worn line keeps grass out of the hatch; decals stand at 300 of 300; the hearths have coals, no flames. `Logs_0` stays: it meets nothing.
- **2026-12-22, pause 2.** Accepted by the user ("Its good").
- **2026-12-22, other work on main.** A batch committed during the build brought ladder skins and one rung rule: both ladders of this work now wear `LadderSkin_HutWood`.
- **2026-12-22, review.** Three reviewers, 22 findings, none high. Patched: the food rack was levelled after the cellar's ground had been sunk; the place command accepted a prefab older than its parts file, and a scaled house; a saved hand edit could move `House` or `Cellar` (Sites puts them back and warns); a ladder skin that is missing or lacks a material stops the build; the hole test now checks which cells open, on the real 1000 m grid; the wall test counts walls only; the graybox fallback's error names what stays behind; stale texts. Deferred: a changed hole layout, the model and the parts file from two runs, the fallback's door (`deferred-work.md`). Not taken: the garrison's flood test stops at the tavern's footprint, whose walls and guards' corner the tavern's own tests check; a rerun leaves an existing door's lock alone, so a later lock set by hand survives.
- **2026-12-22, review, open for the user.** The common room's clear floor is 6.3 m from the bar to the window table, but 3.9 m from the gallery's posts to `Table_Stair`; without that table it would be 5.6 m. The frozen block says about 6 m, and it was not pointed out at pause 2.

## Design Notes

- The alley between the old alehouse and the carpenters' shop was already closed to walking: road → pay hatch paths through the garrison (31 m), lane → pay hatch is 18 m. Joining the two buildings closes no route in use.
- A brawl's crowd stands 4.5 m from the player and drops to about 3 m when blocked: hence the clear floor.

## Verification

**Commands:**
- EditMode `ShortMeasurePrefabTests`, `GarrisonPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before (S3 blocked)

**Manual checks:**
- `git status` after phase 1 shows no scene, terrain or data change.

## Suggested Review Order

**Seating and placing**

- Entry point: checks everything, then settles hole, doors, spot and areas.
  [`ShortMeasureBuilder.cs:760`](../../Assets/_Game/Editor/World/ShortMeasureBuilder.cs#L760)
- When Sites may use the prefab, and what makes it refuse.
  [`ShortMeasureBuilder.cs:672`](../../Assets/_Game/Editor/World/ShortMeasureBuilder.cs#L672)
- House and cellar go back to their place after hand edits.
  [`ShortMeasureBuilder.cs:723`](../../Assets/_Game/Editor/World/ShortMeasureBuilder.cs#L723)
- The tavern as a Sites root of its own, with its graybox fallback.
  [`Area1SitesBuilder.cs:653`](../../Assets/_Game/Editor/World/Area1SitesBuilder.cs#L653)

**The cellar under the terrain**

- Opens the hole and sinks the ground inside it.
  [`ShortMeasureBuilder.cs:639`](../../Assets/_Game/Editor/World/ShortMeasureBuilder.cs#L639)
- Keeps the hole open through a terrain run.
  [`Area1TerrainBuilder.cs:330`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L330)

**Who may be where**

- Two areas: the house's rooms, and the guards' corner.
  [`build_short_measure.py:96`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L96)
- Built only when missing, so hand changes stay.
  [`ShortMeasureBuilder.cs:939`](../../Assets/_Game/Editor/World/ShortMeasureBuilder.cs#L939)

**The model**

- Origin and sizes: the only source of both.
  [`build_short_measure.py:39`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L39)
- Gallery round the open common room.
  [`build_short_measure.py:558`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L558)
- Tables and beds, each a piece to move by hand.
  [`build_short_measure.py:908`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L908)

**Neighbours, ground and tests**

- The smaller carpenters' shop at the wood gate.
  [`Area1Timberworks.cs:108`](../../Assets/_Game/Editor/World/Area1Timberworks.cs#L108)
- Ground zones; worn lines and prints follow in the same file.
  [`camp-ground.json:33`](../../docs/World/Areas/area-001/camp-ground.json#L33)
- A body walks to every room on the prefab.
  [`ShortMeasurePrefabTests.cs:208`](../../Assets/Tests/EditMode/ShortMeasurePrefabTests.cs#L208)
- The garrison stays closed behind the tavern's walls.
  [`ShortMeasurePrefabTests.cs:278`](../../Assets/Tests/EditMode/ShortMeasurePrefabTests.cs#L278)
