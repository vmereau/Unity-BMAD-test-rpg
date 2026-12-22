---
title: 'Area 1 forge and Company store: concept pack, then the shared court as movable pieces'
type: 'feature'
created: '2026-12-21'
status: 'done'
baseline_commit: 'a67da46c'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/FORGE_STORE_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Edric's forge and the Company store are two graybox boxes a metre apart. The forge turns its back on the morning walk, the Storekeeper trades outside his own building, and both men stand up all night.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated and judged. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-21; world x, z; inside x −28.6..−3.8, z −8.8..2; no ground cut). One Company business: iron and tools go out on the worker's debt, come back broken, are mended. Better built than the huts, plainer than the warehouse.
  - **Forge wing**, north–south, x −27.5..−20.5, z −8.2..1.6: workshop 6.3 m deep open to the lane and court (hearth, anvil, quench trough); Edric's room 7 × 3.5 m at the north end behind the hearth wall (bed, table, his own work). Chimney about y 7.
  - **Store**, x −17..−6, z −4.2..1.6: shop at the east (counter, shelves, scales) behind a 2.2 m porch; back room 5 m at the west (bed, ledger desk, stock, both yard chests).
  - **Covered passage**, x −20.5..−17, a cart way from the wood road to the court; **loft** above, ridge about y 6, hoist door over the court, one ladder up from the passage and one down into the back room (`Ladder`).
  - **Court:** ox-shoeing stall, mending heap by a tool hatch in the store's court wall, iron rack, charcoal bunker, grindstone, quench trough fed by the roof gutter.
- Restricted: Edric's room (owner Edric), back room and loft (owner Storekeeper) always; the shop 21–06. Workshop, porch, passage and court are free; the anvil is reached without trespass.
- 06–21 the Storekeeper stands behind his counter and Edric at his anvil; 21–06 each sleeps in his own bed. Shops, stock, save ids and `SmithingStation_Anvil` keep working. The Locked Chest gets the Storekeeper as owner.
- Clear and on the NavMesh: the wood road (3 m) and commute, the Timberworks lane (3.5 m), the way past the forge's west side at x −30, the passage (2.5 m). Doorways 2.1 × 1 m, steps under 0.3 m.
- `M_Camp_*` / fort stone on kit textures, kit materials never edited, kit props size- and triangle-checked. Night lights with `ClockNightLight`: hearth embers, passage lantern, porch lantern, a candle in each private room.
- Built as **pieces the user can move by hand** (`…/Pieces/<name>`); one Blender script is the only source of sizes and first poses; saved hand edits win; beds, spots, stations and ladders follow the pieces as they stand. Restricted areas are hand-owned once built.
- The ground is data in `camp-ground.json`, laid after the build (paint → scatter → decals), hand edits captured first, nothing changed outside the plot. Scrap and cinders are modelled into the pieces. `MAX_DECALS` rises from 262 to at most 285.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or Meshy / Tripo generation (plan and cost first). More than 60,000 triangles. Terrain changes. Moving a neighbour, road or lane. More restricted ground than above. A raised clutter cap, a new terrain layer, clutter mesh or decal texture; more than 285 decals. Starting phase 2 while the ladder and gate work is uncommitted.

**Never:** Locks, keys, new loot, dialogue, quests, ox animals, other routines. The sawpit, seasoning shed, carpenters' shop, clamp. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter; invisible walls.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefab and materials present | Graybox pair replaced once; same poses, no duplicates or new assets | N/A |
| Piece moved by hand, place command rerun | Built | Bed, spot, station, ladder follow; an existing restricted area stays | N/A |
| Model, parts file or material missing | Any | Graybox forge and store as today | Error names what is missing |
| Player enters a private room or the loft | Any hour, seen | Trespass warning from the owner | N/A |
| Player in the shop | 12:00 / 23:00 | Free / trespass | N/A |
| Uncaptured ground or clutter edits | Live differs from capture | The ground run refuses before changing anything | Names the capture command |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1Timberworks.cs`, `Area1SitesBuilder.cs` -- today's graybox (`BuildForge`, `BuildCompanyStore`) and its owner; features `forge`, `company-store` of `layout.json`
- `Assets/_Game/Editor/World/StoneworksBuilder.cs`; `Art/Environment/Camp/models/stoneworks/Source~/` -- a Sites root seated as movable pieces: the model to copy
- `Assets/_Game/Editor/World/CookhouseBuilder.cs` -- place command that moves NPCs, spots, beds and a restricted area
- `Assets/_Game/Scripts/World/Ladders/`, `CampGatesBuilder.cs` -- ladders and how a builder places them (uncommitted)
- `StartingTown.unity`: `Camp/Forge`, `Camp/CompanyYard`, `Camp/TradeGoods/CompanyStore`, `Decor` table set, `NPCs/Company/Blacksmith` and `/Storekeeper`, `NpcRoutineSpots`, `RestrictedAreas`

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render J1–J7 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Forge and store/refs/`; reload unsaved -- the inputs of the artworks
- [x] `Assets/_Game/Art/Environment/Camp/FORGE_STORE_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, seven views, build and ground brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Camp/models/forge store/Source~/build_forge_store.py` -- FBX, parts file, `.blend`; every element inside a piece
- [x] `Assets/_Game/Editor/World/ForgeStoreBuilder.cs`, `Area1SitesBuilder.cs` -- prefab from the parts file, seated by Sites, graybox fallback; place command for NPCs, beds, chests, station, ladders and restricted areas
- [x] `Assets/Tests/EditMode/ForgeStorePrefabTests.cs` -- doorways, walk surfaces, clear lanes, lights, restricted boxes inside their rooms, every piece's pose, malformed parts file
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- Sites run, place command, rebake, save
- [x] `docs/World/Areas/area-001/camp-ground.json`, `CampDecalRules.cs` -- the plot's ground data and the cap; capture, paint, scatter, decals; their tests
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Forge and store/built/` -- every view by day, J7 at 23:00 in Play, a top-down
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, `Prefabs/World/ForgeStore/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, both NPC sheets, NPC routine cast, `GROUND_CONCEPTS.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built site, when an agent paths from the inner gate to the anvil, the counter and both beds, and from the wood road through the passage to the lane, then every path is complete.
- Given 23:00 in Play, when both routines have run, then each man sleeps in his own room and only the five lights burn; all are off by day.
- Given the dark, when the player climbs from the passage, then they reach the back room through the loft without passing the counter.

## Spec Change Log

- **2026-12-21, phase 1.** Seven captures J1–J7 from temporary massing shapes; the scene was reloaded unsaved (scene and terrain checksums unchanged). J7 is lit by day; its prompt turns it to night. The template gains a line against leftover placeholder colours, which the Stoneworks artworks kept.
- **2026-12-21, artworks.** Generated in the user's Tripo Studio account through Chrome (Nano Banana Pro, 16:9), J1 accepted by the user as the look, J2–J7 with J1 as second image; seven images, no retry, 0 credits. Verdicts, answers and the build proposal are in `FORGE_STORE_CONCEPTS.md`; the user agreed the build plan the same day ("Yes, build it").
- **2026-12-22, phase 2 build.** Range of 12 pieces, 59,627 triangles. The scene was seated without a full Sites run (only `TimberYard/Forge` and `CompanyStore` replaced), so an unsaved hand edit elsewhere (`FieldsGate/Pieces/Hurdle`) survived. The counter is 0.4 m shorter than drawn: the way behind it was too narrow for the NavMesh. Loft floor 0.2 m higher and both ladders upright, for the climb system. Ground: zone `forge-court`, 4 worn lines, 7 spots (2 more than the brief, round the ox stall and mid-court), 17 decals (278 in all, cap 279), no clutter and no ash patch. Embers and candles have their own light values. In Play: both men walk to bed at 21:00, five lights at 23:00 and none at 12:00, the shop restricted at 23:00 only, Edric warns a trespasser, passage to loft to back room climbs through (climb driven by code, the key press needs the focused window).

- **2026-12-22, Pause 2 and review.** The user asked for the hearth to burn by day: `ClockHearth` (new, `ClockHearthTests`) burns 06-21 and is banked to embers at night. This replaces "all off by day" and `ClockNightLight` for the hearth only; the other four lights are as agreed. The instance is 65,971 triangles with the two lanterns' kit meshes (model 59,627): told to the user at the pause. Review (blind hunter, edge-case hunter, acceptance auditor), patched: a strip of the loft's roof and all the plank gables had no collider (a man on a roof got into the loft or the shop), and the back wall's stuck out of the roof (an unseen wall): `gable()` in the script, `TheRoofs_HaveNoHole`; the loft opening was in no restricted box; Place refuses a switched-off range, a turned root, a bed without `Bed`, a prefab older than its parts file; Build refuses a missing light and keeps hand-moved pieces; Reset touches only the areas; old props are removed only where they stood; wider tests (boxes, roofs, lanes, public places). Two trial Sites runs, unsaved, gave the scene's poses. Left as is: the passage is 2.4 m clear in a straight line (2.6 m beside the ladder); the black cinder apron out to the iron rack is not built. Files beyond the tasks: `CampGatesBuilder`, `HomeYardOwners`, `FightPitBuilder` (helpers shared), `FACT_OBJECTS.md`.

## Verification

**Commands:**
- EditMode `ForgeStorePrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before

**Manual checks:**
- `git status` after phase 1 shows no scene, terrain or data change beyond what was already uncommitted.
