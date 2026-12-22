---
title: 'Area 1 region looks 2: the Old Beeches'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: '11046982443b3de088b0cc9153b7dd36b1480df0'
context:
  - '{project-root}/docs/World/Areas/area-001/region-looks.md'
  - '{project-root}/docs/World/Areas/area-001/wilds.json'
  - '{project-root}/.claude/commands/world/design-area.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** North of the river stands the same green beech wood as everywhere else. The hunting camp sees no landmark, and the north-west plateau has nothing to walk to.

**Approach:** Make the north bank west of the ruins ridge the forest nobody cuts: a tall, open hall of old beech that darkens into fir as it climbs to an old watchtower. Add one walkable loop with small sights. Two phases with a pause after each: plan, then build.

## Boundaries & Constraints

**Always:**
- **The hall** (low ground): grey trunks 25 to 30 m tall, bare below 10 m, about 120 per ha, few young ones. Leaf floor, no grass, green ferns in drifts. You see deep between the trunks.
- **The climb:** brown ferns and more mossy boulders with height; fir mixes in from y 25 and dominates from y 34.
- **Small sights:** six gaps where a giant fell, its trunk still there; a split beech; deer paths; one brook to step over; three soft swells up to 1.4 m.
- **The watchtower** is a plain placeholder, climbable to a platform about 12 m up. It is seen from the hunting camp and from parts of the arrival road, before the fort is revealed.
- **Snares** follow Corvin's words, not the brief's "torn ones": set near the camp, empty farther on, then only bare stake holes.
- **The back valley** stays an empty clearing for the elite's later spec.
- **Night:** the hunting camp's fire and the hunter's fire, nothing else.
- The region's look climbs its own mountain wall: broken-up rock paint, firs on ledges.
- Region numbers are data in `wilds.json`. Every `exists` sightline stays clear.
- Sites past graybox, camp ground, roads, NPC spots and routes, and the other regions' trees and paint stay as they are.
- At most 8,000 trees in the valley, 1,400 in the region. Undergrowth under 2 ms a frame at 1080p. Eight terrain layers.
- Pack models first, then own Blender copies. At each pause, name every accepted tree felled and every planned model replaced by an existing one.

**Ask First:** use of the Unity editor (shared); any commit; a ninth terrain layer; any Tripo or Meshy model; concept art that costs credits; trees adding over 2 ms a frame; ground changes over 1.5 m; any new enemy, NPC or quest.

**Never:** final builds of the tower, the hunting camp or the back valley; invisible walls; edits to vendor packs or `hand-edits.json`; `generate_image` / OpenRouter; camp paint restored by script.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Rerun | Same data and ground | Same trees, paint, plants and brook | N/A |
| Narrow stream | `width` 1.2, no road crossing | Water and bed only: no footbridge, falls or lake mouth | N/A |
| Cave stream | Its data unchanged | Same bed, water and pieces as today | N/A |
| Stream malformed | Bed count differs from its points | That stream is skipped, the rest builds | One warning naming it |
| Model missing | A stand names no prefab | The region keeps the valley's trees | One error naming it |
| Over the cap | More trees planned than 1,400 | Thinned evenly inside the region | One warning with both counts |

</frozen-after-approval>

## Spatial program

Drawn in `docs/World/Areas/area-001/old-beeches-plan.png`; all numbers are in `wilds.json` and `layout.json`.

| What | Where | Size, reason |
|---|---|---|
| Region | river bank to the mountain wall, x −470 to 75 | 18.3 ha with the wall, 8.4 ha plantable; border 50 m to the Heath, 12 m at the river |
| Old watchtower, L7 and V4 | (−334, 218), y 40.6 | top 20 m up; clearing 24 m |
| Split beech, landmark B | (−120, 262) | clearing 13 m |
| Back valley | (−296, 304), y 7 | clearing 15 m; way down from the tower 98 m, 27° at most |
| Fallen giants | (−44, 226), (−78, 296), (−22, 306), (−196, 304), (−56, 196), (−22, 172) | gaps of 11 m |
| Brook | (−92, 214) to the river at (−50, 101) | 1.2 m wide |
| High loop | hunting camp, split beech, tower, river scarp, hunter's fire, wilderness trail | 764 m, about 190 s; 27° at most, so no grading |

Pacing on the loop: split beech 125 m, tower 350 m, scarp foot 465 m, brook 660 m, hunter's fire 705 m, trail 765 m.
Snares: set within 60 m of the camp, empty to the split beech, stake holes from there to the plateau.
Lanes: 16, 7 m wide: S8, S4, S9, V1 (hut, square, docks), and the tower's views (fort, arrival gate, square, gang house, docks, lake, ruins, west pass, arrival road twice).
Sites queue for `/world:build-site`: hunting camp, old watchtower, split beech, back valley (after the elite's spec), hunter's fire.

## Code Map

- `Assets/_Game/Editor/World/Area1WoodRules.cs`, `Area1WoodRegions.cs`, `Area1WoodPlanter.cs` -- region rules and planting; the draft fits them unchanged
- `Assets/_Game/Editor/World/Area1WildsRules.cs`, `StreamLayout.cs` -- streams and knolls as data; stream bed cut
- `Assets/_Game/Editor/World/Area1Wilds.cs` -- `BuildStream`: fixed widths, group name, footbridge and lake mouth of the cave stream
- `Assets/_Game/Editor/World/Area1BlackFirs.cs` -- pattern for a region's placeholder pieces
- `Assets/_Game/Editor/World/Area1RemoteSites.cs` -- `BuildHuntingCamp`: its fire has no light today
- `Tools/World/area_views.py`, `wood_plan.py`, `tree_sizes.json` -- sightline check and stand-in planter
- `docs/World/Areas/area-001/wilds.json`, `layout.json`, `spatial.json` -- region data, features, landmarks and lines

## Tasks & Acceptance

**Phase 1, plan (no terrain run, no scene change):**
- [x] `Tools/World/wood_plan.py` -- add the tree-free rules it lacks (river, lake, wilderness trail, hunting camp, hunter's fire, ruins, fixed corridors, planned path, valley trees in lanes) -- it over-plants the north bank by about 80 today
- [x] `spatial.json`, `layout.json` -- landmark B, the loop, the points, tower from the arrival road, all `candidate`; S8's `clear` 60 → 22; planner republished
- [x] Blender, `Assets/_Game/Art/Environment/Wilds/Trees/` -- `Wood_OldBeech_A/B/C` with LODs and a pale-brown leaf material, from `Wood_Beech_XL_01`, `XL_03` and `L_03`: low branches off, `L_03` grown 1.6 times; add to `tree_sizes.json`
- [x] `Assets/_Game/Art/Environment/Wilds/OLD_BEECHES_CONCEPTS.md` -- views, prompts, build brief; one look-setting image of the hall in Tripo Studio, credits checked first
- [x] Unity, Play, unsaved -- plant the draft for one look and frame-cost test (hall, tower, wilderness trail, fort top to the north-west), then remove it
- [x] **Pause:** image, plan, tree models, cost numbers

**Phase 2, build:**
- [x] `Area1Wilds.cs`, `Area1WildsRules.cs` -- a stream's width and pieces come from its data, group named by id
- [x] `wilds.json`, `layout.json` -- move the draft in with the new tree names; delete the draft
- [x] Blender, `Wilds/Trees/` -- fallen giant (trunk 18 to 20 m, root plate, solid where seen), split beech, large mossy boulder, snare, empty snare, stake holes
- [x] `Area1OldBeeches.cs` (new), `Area1RemoteSites.cs` -- tower placeholder, split beech, fallen giants, snares; night light on the hunting camp's fire
- [x] `Assets/Tests/EditMode/Area1WoodRegionsTests.cs`, `Area1WildsRulesTests.cs` -- every matrix row; the project's own data loads
- [x] `StartingTown.unity`, terrain asset -- snapshot, then Terrain → Camp Edge → Sites → camp ground if touched → rebake; report what differs outside the region
- [x] Captures, walk tests, frame cost (Verification); **pause**
- [x] `region-looks.md`, `spatial-design.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `deferred-work.md` -- record the result

**Acceptance Criteria:**
- Given the built terrain, when `area_views.py check` runs, then every `exists` line and S8 are clear.
- Given a player at the hunting camp by day, when they look west, then the tower shows between the trunks.
- Given a player on the tower's platform, when they look south and east, then they see the fort, docks, lake and ruins. (The camp square moved to the Commons region's spec, agreed by the user on 2026-12-22: seven of today's trees there hide it.)
- Given a player on the arrival road, when they walk it by day, then the tower shows from at least 6 of 19 points 20 m apart (x −400 to −40 on the road), and the fort is still revealed where it is today.
- Given a player in the hall, when they look between the trunks, then they see 45 m or more in at least half the directions (50 to 76 m on the draft).
- Given the loop, when walked both ways, then no jump is needed, the brook included.
- Given a terrain run, when compared with the snapshot, then nothing differs outside the region and its borders, except listed changes.
- Given the new NavMesh, when Corvin and the 140 spots of the last check are tested, then each is reached as before.
- Given 23:00 in Play, when looking north from the docks, then only the region's fires show. (Accepted 2026-12-22: the ground hides the hunting camp's, so only the hunter's fire is seen from there.)

## Spec Change Log

- **2026-12-22, phase 1:**
  - The three swells and the brook stay in the draft until phase 2: in `layout.json` without numbers in `wilds.json` they would warn at every terrain run.
  - `wood_plan.py` now knows the north bank's tree-free ground: 1,268 planned for the region, 7,618 in the valley. With the new, taller trees, seven plantings (1,242 to 1,292) keep every `exists` line, S8, S20 and S21 clear; 7 or 8 of 19 arrival-road points see the tower.
  - **The camp square is hidden from the tower** by seven of today's trees south of the river, between (−93, 77) and (−48, 56). They stand in the future Commons, which this region must not touch. The region's own lane to it is open.
  - **Trees made:** `OldBeechBuilder` (`Tools/World/Build Area 1 Old Beeches`) builds `Wood_OldBeech_A/B/C` and `M_Wilds_BeechOld` from the Blender model.
  - **Planted unsaved with the terrain builder's own code:** 1,214 for the region, 7,580 in the valley; 897 of today's stock green beeches go, no accepted tree does. Every `exists` line, S8, S20 and S21 clear on those trees. The tower shows from 6 of 19 arrival-road points: just enough, so check it again after the build.
  - **Ferns thinned** in the draft after the first look (hall 1.1 → 0.4, high beech 0.9 → 0.45): they hid the leaf floor.
  - **Frame cost** in Play at 1080p (Radeon RX Vega, medians of 240 frames over two rounds, ms), today / draft / draft without undergrowth: hall west 11.4 / 12.9 / 11.7, hall middle 10.4 / 11.1 / 11.2, hall east 10.5 / 11.6 / 10.8, tower 24.8 / 23.4 / 24.5, high ground 10.9 / 11.0 / 10.4. Before the thinning: fort top 16.7 / 15.9 / 17.5, wilderness trail 11.5 / 11.9 / 11.8.
  - **For the next terrain run:** the builder also plants a beech of the accepted autumn wood at (129.2, −90.6) that today's terrain lacks. Find out whether it was taken off on purpose before the run puts it back.

- **2026-12-22, phase 2 (built):**
  - **Planted:** 1,217 for the region, 7,582 in the valley (limit 8,000). 897 stock green beeches gone; no accepted tree felled; no tree changed outside the region.
  - **The autumn wood's beech at (129.2, −90.6)** stands over the cave chimney's terrain hole: Unity drops it at every run. Nothing was taken off by hand, nothing to put back.
  - **Added on the user's yes:** moss on the lower trunks and long spreading roots on the three beeches (O1).
  - **Outside the region:** the lake shore's 120 known paint cells were put back from the snapshot, the fields gate's hurdle (removed by hand earlier) taken off again; three fern cells at the border.
  - **Measured on the built scene:** every `exists` line, S8, S20, S21 clear; tower seen from 6 of 19 arrival-road points; hall sight 45 m or more in 51 to 65 % of the directions at six points (median 48 to 71 m); loop 191 s both ways, no jump, brook stepped over; deer paths 24, 42 and 30 s; tower to back valley 21 s; stair up and down 12 s. The 160 people and spots of the last NavMesh check are reached as before.
  - **Frame cost** (Play, 1080p, ms, before / now / now without undergrowth): hall west 11.4 / 12.6 / 11.4, middle 10.1 / 11.1 / 10.4, east 10.2 / 11.6 / 10.5, tower 22.5 / 23.1 / 22.7, fort top 15.6 / 15.7 / 15.5, trail 11.4 / 12.4 / 11.9. Again with the last boulders, before / now: hall west 11.4 / 12.8, east 10.5 / 11.9, tower 23.4 / 23.8, the climb 10.7 / 10.7, fort top 16.0 / 16.0, trail 11.9 / 12.4.
  - **Night:** from the docks only the hunter's fire shows in the region: the ground hides the hunting camp's, which burns and lights its clearing.
  - **Found by the captures:** the brook's foam shone white on the river bank at night; a run to step over now barely foams (`StreamWaterMesh.RUN_WHITE`).
  - **Found by the review:** the beeches' roots changed shape between detail levels, and the split beech had no open wood at two of its five; both models made again, near view unchanged. `OldBeechBuilder` now refuses an unknown material or a missing collider. Mossy boulders grew rarer with height, against the spec: now 6 per ha in the hall, about 34 near the tower (terrain run again; no tree moved). The brook's water reached past its bank and its pebbles were 8 m wide: both now end by its bed. Ground showed through the tower's floor: raised, with a doorstep.
  - **The tower could not be told from the mountain** by day, though every line to it was open: its pale blockout stone was the haze's own grey. It now has its own dark one (`Blockout_AncientDark`). Clear from the arrival road; from the hunting camp, 366 m off, a faint shape.
  - **Heights:** the old beeches stand 21 to 33 m, not all 25 to 30 as the spec says: the regions' tool varies every tree by 0.8 to 1.2.
  - **Planned models replaced by existing ones:** none beyond those the spec names (firs, plain boulders, logs, ferns, leaf litter, moss).

## Verdict Log

- **2026-12-22, pause after phase 1:** the user said to build it, with the camp-square view moved to the Commons region's spec, and moss and long spreading roots on the beeches (O1).
- **2026-12-22, pause after phase 2: accepted by the user as built**, with its three differences from the spec: the tower is a faint shape from the hunting camp (366 m); from the docks at night only the hunter's fire shows; the old beeches stand 21 to 33 m.
- **2026-12-22:** spec approved as one piece by the user, with its five recommended choices.
- **2026-12-22:** the brief, the region map, the wall treatment and the cleared loop agreed by the user (`region-looks.md`).

## Design Notes

- **Tested without Unity:** seven random plantings gave 1,242 to 1,292 trees, stumps, logs and boulders, and 7,596 to 7,647 in the valley (7,262 today). In all seven, every `exists` line and S8 were clear, V1 missed only the waterfall, and 9 of 19 arrival-road points saw the tower. The official check plans 1,327 (7,679) until its rules are completed.
- **Trees that go:** about 880 of today's stock green beeches inside the outline, and up to 90 in the soft border. None was accepted one by one; no site past graybox stands here.
- **Why new trunks:** of the pack's beeches, XL_01 branches from 6 m, XL_03 from 4 m, and L_03 is only 16.5 m tall. As they are, they make a wall, not pillars.
- **Fallen giants** are placed pieces, because terrain trees can only stand upright.
- **Known limit:** a player who keeps jumping can climb the mountain wall, as everywhere in the valley.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: every `exists` line and S8 clear
- EditMode tests `Area1WoodRegionsTests`, `Area1WildsRulesTests`, `WolfMeadowTests` -- expected: all pass, no `error CS` in the console

**Manual checks:**
- Captures before and after, by day: hunting camp looking west, inside the hall, split beech, tower platform, back valley, V1 looking west, fort top and docks looking north-west, arrival road at x −300 and −160; hunting camp and docks again at 23:00
- Walks: loop both ways with times, three deer paths, tower to back valley and back
- Frame cost at 1080p in Play, before, after and without undergrowth: hall, tower, wilderness trail, fort top to the north-west
