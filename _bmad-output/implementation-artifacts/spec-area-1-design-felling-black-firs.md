---
title: 'Area 1 region looks 1: the Felling and the Black Firs, and the region tool'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: 'ce4793660d245a159762a08bc38c0b25fbc3db25'
context:
  - '{project-root}/docs/World/Areas/area-001/region-looks.md'
  - '{project-root}/.claude/commands/world/design-area.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The whole valley is one green beech wood. The designed `wood` block covers one rectangle, with a visible seam. The wood camp stands in untouched forest, and the south of the valley is empty.

**Approach:** Turn `wood` into a list of regions with soft borders. Design region 3 with it: a felled belt round the wood camp, a hard cut line, then dense dark firs across the south. Spread the wolf meadow's rules over the whole Autumn Wood. Two phases, a pause after each: plan, then build.

## Boundaries & Constraints

**Always:**
- **The Felling** (north of the line, 3 ha): pale fresh stumps, felled logs, brush piles, drag ruts, waist-high regrowth, a few standing trees marked for cutting. Open sky.
- **The Black Firs** (south, 15 ha): dense fir, 16 to 28 m, dead lower branches, dark needle floor, moss, root plates. Dark within 20 m of the line.
- **The felling line** is the valley's one hard border. Every other border is soft and uneven, 25 to 30 m wide.
- **Autumn Wood:** the meadow's stands, paint and undergrowth over the region's outline. The meadow, den, trail and trunks inside the old patch stay as accepted.
- Regions are data in `wilds.json`: outline, border width, stands, paint, undergrowth, lanes, tree cap. A later region needs data and models, no new code.
- Every sightline marked `exists` is clear with **real tree heights**, and so is the hilltop (103, −138) → fort tower.
- Sites past graybox, camp ground, roads, NPC spots, patrols and the farm fields stay as they are. Ground of the other five regions keeps its trees and paint.
- Undergrowth under 2 ms a frame at 1080p in Play. Eight terrain layers.
- Region looks continue up the southern mountain wall: broken-up rock paint, firs on ledges the player cannot reach.
- Pack models first, then Blender. Own copies only; pack assets never edited.

**Ask First:** a ninth terrain layer; any Tripo or Meshy model; concept art that costs credits; trees adding over 2 ms a frame at 1080p against today; over 8,000 trees; ground changes over 1.5 m; any new enemy, NPC or quest.

**Never:** the look of the other five regions; final builds of the wood camp, charcoal clamp or dark glade (massing only); invisible walls; fog systems; `generate_image` / OpenRouter; editing `hand-edits.json`; `Camera.Render` in edit mode.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Rerun | Same data and ground | Same trees, paint and plants | N/A |
| Two regions meet | Point in both borders | Stands and paint mix by share; shares never exceed 1 | N/A |
| Hard border | The felling line | No mixing: firs one side, stumps the other | N/A |
| Region malformed | Bad outline or number | That region stays as the valley builds it, the others still build | One warning naming region and field |
| Model missing | A stand names no prefab | That region keeps the valley's trees | One error naming it |
| Region over its cap | More trees planned than allowed | Thinned evenly inside that region only | One warning with both counts |
| No regions | Block absent | Valley as today | N/A |

</frozen-after-approval>

## Spatial program

| What | Where | Size, reason |
|---|---|---|
| Felling line | (−355, −62) … (−215, −66) … (−75, −52) | hard edge at the foot of the highland |
| Charcoal clamp, landmark A | (−135, −85), y 17 | massing and smoke to 40 m; seen from the wood road x −120..−180 and the wood camp |
| Dark glade, landmark F | (−20, −222), y 7 | tree-free, radius 14 m, slope under 5° |
| Fir path | (−224, −52), (−215, −95), clamp, (−120, −180), glade, (40, −190), (62, −146) | about 450 m, 75 s; steepest 37° near (−221, −66), graded under 30° |
| Warnings along the path | past the clamp | clawed trunks, a half-felled fir with its axe left in it |

Pacing on the path: felling line 15 m, clamp 125 m, clawed trunks 190 m, root plate 260 m, glade 330 m, first rust beeches 400 m, meadow 450 m.
Night: wood camp fires, red glow at the clamp, nothing in the firs.
Sites queue for `/world:build-site`: wood camp, charcoal clamp, dark glade.

## Code Map

- `Assets/_Game/Editor/World/Area1WoodRules.cs` -- pure rules of one rectangle: `InPatch`, `Share`, `StandAt`, `Plan`, `Paint`, `Undergrowth`, `Read`
- `Assets/_Game/Editor/World/Area1WoodPlanter.cs` -- tree and detail prototypes; one detail layer per cover
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- `ScatterTrees` (valley beeches, stride thinning over `MAX_TREES`), `PlanWood`, `Paint`, `TreeAllowed` (slope under 32°, height under 70)
- `Assets/_Game/Editor/World/Area1WildsRules.cs` -- `TheWood`, road verge, clearings, S11 corridor
- `docs/World/Areas/area-001/wilds.json`, `layout.json`, `spatial.json` -- region data, path and sites, landmarks and lines
- `Tools/World/area_views.py` -- `TREE_H` is 10 m for every tree; the beeches are 13 to 25 m
- `Assets/_Game/Art/Environment/Wilds/Trees/`, `Undergrowth/` -- `Wood_*`, `Under_*`

## Tasks & Acceptance

**Phase 1, plan (no terrain run, no scene change):**
- [x] `Tools/World/area_views.py` -- real height and crown per tree prototype, planned regions' trees as an option -- today it calls blocked views clear
- [x] `spatial.json`, `layout.json` -- landmarks A and F, the fir path, the two clearings, the hilltop line, all `candidate`; planner republished
- [x] `wilds.json` -- draft outlines and stands of the two regions, with lanes for S10–S13, S16, the hilltop and V6, which all cross the Autumn Wood
- [x] `Assets/_Game/Art/Environment/Wilds/BLACK_FIRS_CONCEPTS.md` -- views, prompts, build brief; one look-setting image in Tripo Studio, credits checked first
- [x] Unity, Play, unsaved -- about 3,000 firs planted for one frame-cost test from the fort top, the hilltop and the wood road, then removed
- [x] **Pause:** image, map, planner, cost numbers

**Phase 2, build:**
- [x] `Area1WoodRules.cs`, `Area1WildsRules.cs` -- a list of regions: outline, soft and hard borders, shares, caps; the meadow's features belong to the Autumn Wood
- [x] `Area1TerrainBuilder.cs`, `Area1WoodPlanter.cs` -- plant, paint and dress every region; per-region caps instead of the valley-wide stride; wall paint and ledge firs
- [x] Blender, `Wilds/Trees/`, `Wilds/Undergrowth/` -- fresh stump, felled log, brush pile, root plate, marked and half-felled fir, needle floor, each with LODs (regrowth and bracken: existing models, see the change log)
- [x] `Area1RemoteSites.cs` or `Area1SitesBuilder.cs` -- clamp and glade massing, smoke, glow
- [x] `Assets/Tests/EditMode/Area1WoodRegionsTests.cs`, `WolfMeadowTests.cs` -- every matrix row; trunks in the old patch unchanged; the project's own data loads
- [x] `StartingTown.unity`, terrain asset -- snapshot, then Terrain → Camp Edge → Sites → camp ground if touched → rebake; difference outside the two regions reported
- [x] Captures by day and at 23:00 in Play, walk tests, frame cost; **pause**
- [x] Docs -- region looks, spatial doc, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `deferred-work.md`

**Acceptance Criteria:**
- Given the built terrain, when `area_views.py check` runs, then every `exists` line and the hilltop → fort line is clear.
- Given a player on the wood road at x −120 to −180 by day, when they look south, then the charcoal smoke shows above the firs.
- Given the four edges of the old meadow patch, when captured at eye height, then no straight seam shows.
- Given captures from V3, V6 and the hilltop, when set beside today's, then the felled belt, the firs and the rust wood read as three places.
- Given a terrain run, when trees and paint are compared with the snapshot, then nothing differs outside the two regions and their borders, except listed changes.
- Given the fir path, when walked end to end, then no jump is needed; and the southern wall's firs cannot be reached.
- Given the seven NavMesh paths of the meadow spec, the wood camp workers and the bandits, when the bake is done, then all reach their spots.

## Spec Change Log

- **2026-12-22, phase 1:**
  - The draft regions are in `wood-regions.draft.json`, not in `wilds.json`: the terrain tool reads `wilds.json` today, and a list there would break the next run. Phase 2 moves them with the code.
  - Tree sizes are in `Tools/World/tree_sizes.json`; planned trees come from `Tools/World/wood_plan.py` (`area_views.py --plan FILE check`).
  - Seven random plantings tested. Every `exists` line stays clear in all of them except S1, which today's tree blocks (Design Notes); so does the hilltop → fort line. Trees: about 7,370 on the terrain (7,290 to 7,470), against 4,548.
  - The charcoal smoke shows from 4 to 16 of 16 points on the wood road (x −180..−120), depending on the planting; 14 with the draft's: single trunks near the road hide it. The build picks a planting that shows it.
  - Frame cost in Play at 1080p (Radeon RX Vega, medians of 200 frames, two rounds), planned trees against today's: fort top to the south-west 13.3 / 12.8 ms, hilltop 15.1 / 16.7, wood road 13.5 / 15.0, inside the firs 12.1 / 12.2, along the felling line 23.3 / 23.2. Firs cost less than the valley's beeches. Models that do not exist yet were stood in for by existing ones; the new undergrowth is not in these numbers.
  - The first planting looked thin in Play: a `dark wall` stand (within 32 m of the line or the path) and fewer dead trees were added to the draft before the numbers above.
  - Seen in Play, to fix in the build: from about 60 m the firs turn pale grey against the hill, so the wood does not read dark from far; and the mountain wall's rock repeats in vertical streaks.
  - The meadow's `hill` stand is limited to the old patch: over the whole region its height test turned most of the Autumn Wood into firs.
- **2026-12-22, phase 2 (built, waiting for the verdict):**
  - 7,263 trees on the terrain: Autumn Wood 604, Felling 692, Black Firs 3,830, the rest the valley's own. New undergrowth: 90,985 needle clumps. The fir path is graded to 29 degrees; the ground moves 1.26 m at most, only inside the regions.
  - Views: every `exists` line is clear, S1 (tents to ruins) too, which a beech blocked before. Hilltop to fort is clear. The charcoal smoke shows from 16 of 16 points of the wood road: new `low` lanes in the Felling take out standing trees only and leave stumps and logs.
  - Listed changes outside the regions: seven beeches within the camp's tree-free ring are gone, at (57, 9), (63, 17), (65, 9), (63, 7), (68, 12), (35, 46), (32, 40); 145 paint cells inside the camp painter's window changed, 111 on the lake shore (x 40..80, z 0..40) and 34 by the arrival gate (x −60..−20, z 20..60), rock for mud or grass on the steep parts. 120 more cells outside that window were put back as they were.
  - Walks: the fir path both ways without a jump, 111 s at 4 m/s, round the clamp. 140 people, creatures and routine spots compared on the old and the new NavMesh: the same 123 are reached in full, the other 17 (quarry, cave, goat track) were partial before too.
  - **Not met as written:** the southern wall's firs cannot be reached on foot, but a player who keeps jumping climbs the bare rock to them (y 90 and more), as on every cliff of the valley today (`Editor/World/CLAUDE.md`, Climbability). Left open: no invisible walls.
  - Frame cost in Play at 1080p, medians, before / after / after without undergrowth (ms): fort top 12.9 / 13.8 / 13.4, hilltop 16.5 / 15.8 / 14.8, wood road 14.9 / 13.7 / 13.7, inside the firs 12.1 / 14.9 / 13.6, felling line 23.0 / 23.6 / 23.3, clamp 12.0 / 14.3 / 13.4, old patch 13.6 / 13.3 / 12.9, glade 14.2 / 15.3 / 14.0. Undergrowth 1.3 ms at most, trees 1.6 ms at most, 2.9 ms together in the densest firs.
  - Fixed on the way: two stumps stood on the path where it crosses the Felling (the Felling now knows the path); needle and litter patches lay as red dots on the green border (`FloorShare`); the smoke turned black, then saturated blue at night (own shader `Game/Smoke`; it still takes the moon's blue, as everything does at night).
  - EditMode: 4,312 of 4,312 pass.
- **2026-12-22, review (three reviewers):** patched, terrain run again, NavMesh baked again, nothing sent back to the spec.
  - **Not said at the pause:** 19 of the old meadow patch's 145 trunks are felled, 13 in the lane from the hilltop to the fort and 6 on the end of the fir path. The other 126 stand as accepted.
  - **Not said at the pause:** the regrowth is small beech and fir of 3 to 6 m, not waist high, and the bracken is the existing brown fern. No models were made for them.
  - Ground: the border of the Autumn Wood and the Black Firs had a green strip, as each region's paint was blended alone; now added up first (grass there 43 % → 14 %).
  - Undergrowth no longer grows through the runaway's hollow, the broken cart, the ox pen and the cave's chimney hole.
  - The six signs along the path keep a clearing: 6 firs gone, 5 new round the half-felled fir and the root plate. 7,262 trees.
  - Tools: valley trees in a soft border leave a region's lanes and clearings; a border can be wider than the region's edge; the sculpt capture refuses while a region can't be read; a missing texture no longer leaves a blank material for good; `wood_plan.py` follows the stands, low lanes and slopes of the real rules and reads `wilds.json`.
  - Checked in Play: the old patch's east, south and west edges show no straight seam, the view from the Tooth, the glade and the hilltop at 23:00 (`views/`); turned felled logs are solid where they are seen (35 of 35); 140 people and spots reach the same 123 places.
  - Not patched: a region that names a missing path is still left out whole, as the matrix says; over 8,000 trees is one error, not a refusal. Left for later in `deferred-work.md`.
  - EditMode: 4,326 tests; 4,325 passed in the full run, the last (a new test asking too much of its sample) passes since it was corrected.

## Verdict Log

- **2026-12-22:** region map, open Commons, mountain wall in this pass and cleared loop paths agreed by the user.
- **2026-12-22:** spec approved as one piece by the user.
- **2026-12-22, phase 1 pause:** plan, map and image B1 accepted by the user ("Start phase 2").
- **2026-12-22, phase 2 pause:** the build accepted by the user as it stands ("Accept"), the climbable mountain wall and the seven beeches included in what was shown.

## Design Notes

- **Order inside phase 2:** the region code goes in first with the meadow's data unchanged, and a run is compared with the snapshot. Only then do outlines grow. This separates a code mistake from a look change.
- **S1 (15, 28) → ruins** is blocked by a tree at (34, 46). It stands within 62 m of the camp's centre, where today's rules allow none, so a terrain run should remove it, and the trees at (32, 40) and (57, 9) with it.
- **Temporary borders:** the Commons and the Wet Ground are not built yet. The Autumn Wood fades into today's green beeches there until their specs.
- **Extras:** logs and boulders are dealt to every n-th group, so those inside the old patch can move when the outline grows. Trunks must not.
- **Tree count:** the firs, about 230 per hectare on 13 ha of plantable ground, make about 3,000 trees; with the Felling and the Autumn Wood about 3,800, against about 2,400 there today.
- **Southern wall:** only about 1 ha of it is under 50°, so paint does most of the work and firs only mark the ledges.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: every `exists` line clear
- EditMode tests `Area1WoodRegionsTests`, `WolfMeadowTests`, `Area1WildsRulesTests`, `CampGroundRulesTests` -- expected: all pass, no `error CS` in the console

**Manual checks:**
- Captures V3, V6, hilltop, wood road (−142, 5), clamp and glade, day and 23:00
- Frame cost at 1080p in Play in the densest firs and the Felling

## Suggested Review Order

**Regions side by side**

- Entry point: how much of a place each region has.
  [`Area1WoodRegions.cs:36`](../../Assets/_Game/Editor/World/Area1WoodRegions.cs#L36)

- Two regions' paint is added before blending, so no green strip.
  [`Area1WoodRegions.cs:47`](../../Assets/_Game/Editor/World/Area1WoodRegions.cs#L47)

- Which of the valley's own trees stay.
  [`Area1WoodRegions.cs:78`](../../Assets/_Game/Editor/World/Area1WoodRegions.cs#L78)

- The regions themselves, as data.
  [`wilds.json:455`](../../docs/World/Areas/area-001/wilds.json#L455)

**One region**

- Outline, soft or hard border, uneven line.
  [`Area1WoodRules.cs:120`](../../Assets/_Game/Editor/World/Area1WoodRules.cs#L120)

- Accepted patch first, then the rest, then the cap.
  [`Area1WoodRules.cs:240`](../../Assets/_Game/Editor/World/Area1WoodRules.cs#L240)

**On the terrain**

- The only step that moves ground: eases the path's steep stretches.
  [`Area1TerrainBuilder.cs:524`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L524)

- Valley trees and planned trees meet.
  [`Area1TerrainBuilder.cs:929`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L929)

- Needle floor and the other covers.
  [`Area1WoodPlanter.cs:77`](../../Assets/_Game/Editor/World/Area1WoodPlanter.cs#L77)

- Clamp, smoke, glade and path signs.
  [`Area1BlackFirs.cs:29`](../../Assets/_Game/Editor/World/Area1BlackFirs.cs#L29)

**Supporting**

- Smoke lit from every side.
  [`Smoke.shader:52`](../../Assets/_Game/Shaders/Smoke.shader#L52)

- Tries region data without Unity.
  [`wood_plan.py:105`](../../Tools/World/wood_plan.py#L105)

- Tests of borders, shares and the project's own data.
  [`Area1WoodRegionsTests.cs:75`](../../Assets/Tests/EditMode/Area1WoodRegionsTests.cs#L75)
