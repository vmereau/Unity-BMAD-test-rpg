---
title: 'Area 1 boss compound: concept pack, then the boss house, overlook box, public stand and physic garden'
type: 'feature'
created: '2026-12-03'
status: 'done'
baseline_commit: '09ff8b29'
context:
  - '{project-root}/.claude/commands/world/redesign-area.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CANTEEN_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Cookhouse/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/.claude/rules/meshy-mcp.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The gang boss's ground above the fight pit is a graybox: a stretched house on posts, a deck on stilts standing in the pit, rough decks that the public and the boss share, and a kit paddock of 138,000 triangles. It should read as the home of the man who runs the gang and the pit (above Brann), with his private box over the fights, a stand for the crowd and his physic garden.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-03, world coordinates; the shelf is flat at y 3.9 over x 46..64.5, z 9..16.5, between the inner palisade on z 9 and the pit's south rim):
  - **The boss** is the camp's old barber-surgeon; it decides the dressing only.
  - **One stair** (changed by the user on 2026-12-03, was two): a side stair from the mafia square up to a landing at x 40..46, z 15.2..18 that joins the public stand (north) and, through a gate with a lantern, the boss's porch at x 44.5 (south). A door on the house; a stand spot on the landing for a future doorman.
  - **House** about 8 × 5 m over x 45.5..53.5 on the shelf: a hall (table, benches, hearth, the surgeon's chair and jars) and a back count room (a real bed, a strongbox).
  - **The box** (overlook) about 5 × 3.5 m at y 4.65, three steps up from the porch, over the pit's south rim: hung on braces from the bank, no post on the pit floor; boss's chair, bench, announcer's rail with an iron triangle, board roof, two fire baskets.
  - **The rail** (public stand) on the pit's west rim, x 42..45.5, z 17.5..27: two rough tiers, reached from the shared landing.
  - **Physic garden** on the paddock ground, x 54..64, z 9..16: raised beds of healing herbs and smoke-leaf, mushroom logs in the rocks' shade, a drying shed on the house's east gable, rain barrel, bench, a modelled stake fence in the rock gaps, and a climbable thief's way over the east rocks from the lakeside.
- It replaces `MafiaZone/BossApproach`, `BossHouse`, `BossGarden`, `BossOverlook`, `ArenaSpectatorPlatforms` and `Outskirts/EastPaddock`.
- Gameplay: `RestrictedAreas/RA_BossCompound` covers everything behind the gate (porch, house, box, garden), all hours, owners `NPC_StashOwner` and `NPC_GangDoorman` until the boss exists. The stand, the landing and the stair are public. `Harvestable_HealingPlant` instances stand in the herb beds.
- Build quality above the huts and below the canteen, from skimmed Company timber: `M_Camp_*` on kit textures, rules of `Camp/CLAUDE.md`, kit materials never edited, kit props size- and triangle-checked. Night lights (gate lantern, hearth, two fire baskets, shed candle) use `ClockNightLight`.
- Doorways at least 2.1 m high and 1 m wide; steps under 0.3 m; house, box, garden and stand on the NavMesh. The ridge stays under y 7.6 and nothing gives a way over the inner palisade (top y 8.3–8.7). The pit's gap, floor and the lanes of huts 26 and 28 stay clear.
- Ownership: hand-owned. One Blender script is the only source of sizes and of each piece's first pose; a generated prefab stands as `MafiaZone/BossCompound`, built as **pieces the user can move, turn or switch off by hand** under `BossCompound/Pieces/<name>`; a rerunnable place command reads the pieces as they stand, so gameplay objects follow them; the restricted area is hand-owned once built; the user's own props go under `Camp/BossCompound`.
- Two pauses: after the concept pack, and after the first build is captured by day and at 23:00 in Play.
- Rebake the NavMesh (`StartBakingSurfaces`, check for a `... 1.asset`), then save the scene.
- The ground is data in `camp-ground.json` (zones `boss-shelf` and `pit-west-bank`, worn lines, spots, clutter anchors given by piece paths, decal routes), laid by the existing tools after the build in the order paint → scatter → decals, hand edits captured before every ground run, nothing changed outside the plot.

**Ask First:** Any image or Meshy generation (cost and plan first). Moving a neighbour hut, the palisade or a `FightPit` rock. Terrain changes outside the shelf and the west rim. More than 50,000 triangles for the compound. Restricting anything beyond what is listed. For the ground: the two new zones' grass (no zone covers this part of the valley), a new terrain layer, grass mesh, clutter mesh or decal texture, more than ≈ 900 clutter pieces in all, raising a cap.

**Never:** The boss NPC, routines, dialogue, quests, loot, locks, keys, new items (smoke-leaf and mushrooms are dressing), pit drugs, a betting booth. The fight pit's floor, rocks and gap posts. Other areas. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. The URP Decal renderer feature. Colliders on clutter; hand-placed pieces under `CampGroundClutter` or `CampGroundDecals`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Place, first run | Prefab and materials present | The six graybox roots gone; compound, restricted area and herbs placed | N/A |
| Rerun | Compound already placed | Same poses, no duplicates, no new assets | N/A |
| Model, parts file or material missing | Any | Nothing changes | Error names what is missing |
| Player in the house, box or garden | Any hour, Brann or Ketch sees it | Trespass warning | N/A |
| Player on the stand, the landing or the stair | Any hour | No trespass | N/A |
| Player climbs the east rocks from the lakeside | Any hour | Reaches the garden (restricted) | N/A |
| A piece moved by hand, place command rerun | Garden bed or house moved | Herbs follow their bed; an existing restricted area is left as it is | N/A |
| Ground rerun | Paint, scatter, decals run twice | Identical result | N/A |
| Piece moved, ground rerun | Any | Grass and anchored litter follow; worn lines and routes do not | N/A |
| Uncaptured ground hand edits | Paint or clutter changed by hand | The run refuses | Message names the capture command |
| Clutter anchor path gone | A piece renamed or removed | The rest is placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `Assets/_Game/Art/Environment/Camp/models/guard post/Source~/build_guard_post.py`, `Assets/Tests/EditMode/GuardPostPrefabTests.cs` -- the pieces model to copy (`piece` / `end_piece`, `BuildPiece`, `Place`)
- `Assets/_Game/Editor/World/CookhouseBuilder.cs` -- place command for a hand-owned building (graybox removal, restricted area, moved objects)
- `Assets/_Game/Art/Environment/Camp/models/warehouse/Source~/build_warehouse.py` -- helper library (mesh, wood mapping, materials, export)
- `Assets/_Game/Editor/World/Area1MafiaBlockout.cs` -- the one-shot command that authored the graybox roots (refuses when they exist; not rerun)
- `docs/World/Areas/area-001/camp-ground.json` -- ground data; the plot lies outside every zone today
- Scene: the six graybox roots (4,164 triangles + the paddock's 138,436), `Area1_Blockout/FightPit` (floor y −0.8, x 47..58.5, z 17.5..30.5; rim rocks `Rock_04 (1)`, `(2)`, `Rock_07` top the shelf's north edge), `CampEdge/inner-fence-east` Panel_141–146, `outer-fence-4` Panel_065–067, `Environment/Rocks/EastBank` (tops y 4.8), `MafiaZone/worker-hut-26`, `worker-hut-28 (1)`, `(2)`, `Fire` (32, 17.5)
- No NPC, spot, bed, restricted area, quest fact, clutter piece or decal on the plot (surveyed 2026-12-03)

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- hide the six graybox roots, add massing shapes under one temporary root, render B1–B8 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Boss compound/refs/`, reload without saving -- nothing saved in the scene
- [x] `Assets/_Game/Art/Environment/Camp/BOSS_COMPOUND_CONCEPTS.md` -- the place, what the artworks settle, how to generate, placeholder colours, template, eight views, build brief with the ground brief, empty verdict log -- the user generates from it
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the concepts doc
- [ ] **Pause 1** -- the user generates and judges the artworks; verdicts, pipeline, piece list and ground plan agreed

**Execution (phase 2, build):**
- [ ] `Assets/_Game/Art/Environment/Camp/models/boss compound/Source~/build_boss_compound.py` -- pieces, FBX, `BossCompound.json` parts file, `.blend`
- [ ] `Assets/_Game/Editor/World/BossCompoundBuilder.cs` -- `Build Boss Compound Prefab`, `Place Area 1 Boss Compound`, `Reset Boss Compound Restricted Area`; validates before changing anything
- [ ] `Assets/_Game/Prefabs/World/BossCompound/` -- generated prefab and its `CLAUDE.md`
- [ ] `Assets/Tests/EditMode/BossCompoundPrefabTests.cs` -- doorways, walk surfaces, ridge height, pieces, anchors, lights, malformed parts file; the I/O matrix rows that need no Play
- [ ] `Assets/_Game/Scenes/StartingTown.unity` -- place, rebake, save; then `camp-ground.json` + capture, paint, scatter, decals and their tests
- [ ] `Assets/_Game/Art/Artworks/Starting area/Camp/Boss compound/built/` -- captures of every view by day and the night view at 23:00 in Play, plus a top-down
- [ ] **Pause 2** -- built captures beside the artworks, Ask First items met, how to adjust by hand; then the play test (routes, jump test at the palisade, trespass rows, thief's way)
- [ ] Docs -- *As built* in the concepts doc, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `GROUND_CONCEPTS.md`, `area-001-company-encampment.md`, root `CLAUDE.md` index, `deferred-work.md`

**Acceptance Criteria:**
- Given the mafia square, when the player takes the stair, then they reach the landing and the stand and see the pit floor without entering a restricted box.
- Given the boss's gate, when the player passes it to the porch, hall, count room, box and garden, then every doorway and step is walkable and the area warns as trespass.
- Given any roof, rail or prop of the compound, when the player jumps from it toward the inner palisade, then they cannot cross it.
- Given the pit floor, when looking south, then no post of the box stands on it.
- Given 23:00 in Play, when looking from the pit gap, then the lantern, the hearth and the two fire baskets are lit, and off by day.

## Spec Change Log

- **Phase 1, 2026-12-03.** The scene held unsaved changes that were not this work's; the user had them saved before the captures, so `StartingTown.unity` shows as modified without any change from the pack. Captures B1–B7 were rendered from temporary unsaved massing shapes with the six graybox roots and the NPCs switched off for the render only. Sizes settled on the massing and written in the concepts doc's build brief: house 8 × 4.8 m (z 9.8..14.6, not 5 m: rim rocks reach y 4.5 on the north wall line), ridge y 7.52. Found on the site: the inner palisade's top is only y 6.0–7.0 west of x 48, so the ridge limit alone does not stop a way over; the brief adds a porch screen, covered eaves and a jump test.

- **One stair, 2026-12-03 (user, at pause 1).** "Keep as current, one side stair joining the two, an npc or something will guard the boss house (along with a door)." The frozen plan's two stairs became one stair to a shared landing; the gate moved from the stair's foot to the porch's north end; the house's west door gets a door leaf (the project's door prefab, unlocked; lock, key and doorman NPC stay out of scope). Captures re-rendered, B8 (the landing and the gate) added.
- 2026-12-19, closed in a spec cleanup (user): the build was committed as work in progress on 2026-12-03 (`583c5945`: `BossCompoundBuilder`, `BossCompound.prefab`, `BossCompoundPrefabTests`, placed in StartingTown) and the fight pit and east shore were built around it since. The task boxes after pause 1 were never ticked. Not done: the ground pass (`camp-ground.json` zone, paint, scatter, decals; Area 1 decals are at their cap), the built captures, pause 2 and its play test (routes, palisade jump, trespass rows, thief's way), the boss-house door guard, and the docs (`Prefabs/World/BossCompound/CLAUDE.md`, *As built*, `Editor/World/CLAUDE.md`, root index): moved to `deferred-work.md` (spec cleanup 2026-12-19).

## Design Notes

The house stands on the shelf itself; only the porch and the stair overhang the bank (ground 0.6 west of x 44). The box keeps y 4.65 because the rim rocks under it reach y 5.2 on its west side. The pit is a later design: this build touches its rim only.

## Verification

**Commands:**
- Unity EditMode tests `BossCompoundPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass
- `read_console` after each tool run -- expected: no errors, no kit-light warnings

**Manual checks (if no CLI):**
- Built captures against the artworks; top-down for worn lines, grass and litter; `Scenes/StartingTown/NavMesh*` holds no `... 1.asset`.
