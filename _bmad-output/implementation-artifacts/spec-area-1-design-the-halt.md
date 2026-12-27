---
title: 'Area 1 region: the Halt, the Free Workers'' hidden camp'
type: 'feature'
created: '2026-12-26'
status: 'done'
baseline_commit: '1ce25d4a57d7bb7caec1712e865d1c9044084c90'
context:
  - '{project-root}/docs/World/Quests/ThreeNotches.md'
  - '{project-root}/.claude/commands/world/design-area.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/docs/World/Areas/area-001/region-looks.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** *Three Notches*, the quest where the player joins the Free Workers, is ready but has no place to happen: the southern mountain wall holds no plateau, no stream and no way up.

**Approach:** Cut a hidden plateau into a natural bay of the wall, with a stream, a barred door in a cleft and a lookout, as terrain and massing only. Two phases, a pause after each: plan, then build. `/world:build-site` gives it its final look later.

## Boundaries & Constraints

**Always:**
- **Hidden:** no vista or overlook sees the fire, its light on the rock or a man on the rim. The fire itself stays hidden even with every tree gone. It burns at night only.
- **One way in** while the door is shut. Nothing there can be reached on foot round it.
- **No light at the lookout, ever:** the fort tower sees it.
- The stream sinks into gravel in the firs and never reaches Company ground.
- Every sightline marked `exists` stays clear. The fir path, the dark glade and every built site stay as they are.
- Shapes are data (`wilds.json`, `layout.json`) read by the terrain tool, like the other wilds.

**Ask First:** any other site moving; over 8,000 trees; a generated image or model (credits); an enemy, NPC or quest change beyond `ThreeNotches.md`.

**Never:** building before `spec-player-steep-slope-slide` is `done`; invisible walls; final art; quest logic, people or dialogue; the old way past the rockfall; `generate_image`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| No `hollow` block | Key absent | The wall as today | N/A |
| Malformed | Missing number, line and heights of different lengths | That hollow left out, the rest of the valley builds | One warning naming the field |
| Feature moved | `wild-halt-stream` gains a point without a bed height | Stream left out | One warning with both counts |
| Rerun | Same data | Same ground, trees and massing | N/A |

</frozen-after-approval>

## Brief and spatial program

The one place in the valley where nobody works for the Company. First visit: at night, in *Three Notches*. Afterwards a bed, a fire and friends. Brief agreed by the user on 2026-12-26.

| Place | Where | Size, reason |
|---|---|---|
| Stone piles | (−20, −236) → (−101, −284), 5 piles | 95 m, one every 21 to 25 m, each seen from the last. Marks 4 and 5 hang at the two ends |
| Stream | (−102, −286) → (−42.5, −350) | 2.4 m bed. From its last bend the fall shows (S22, landmark L14) |
| Apron and pool | (−42.5, −352), y 12 | stony ramp, 24° at most; a 10 m fall |
| Barred door | (−46.5, −354) | behind cut branches; Nye's shelter beside it |
| Steps | door → (−65, −367) | 30 m in a closed cleft, 33° at most, y 12 → 22 |
| Plateau | (−69..−32, −381..−358), y 22 | 654 m² level: four stone huts, thirteen beds, workbench, store, spring at y 28 on the east side |
| Fire | (−57, −365) | in the lee of the rim (y 26), the only stretch the rock alone hides |
| Lookout V7 | (−107, −360), y 48 | a way to y 36.5 (graded at 24°), then an 11.5 m ladder. Fort tower, ruins, watchtower, Tooth, charcoal smoke. Stone seat, a small find |
| Old way | foot of the back wall, (−56, −379) | eight steps and a rockfall: massing, no terrain cut |
| Lost man | (6, −258) | missed the first pile, walked south-east |

- **Pacing** (walk 3 m/s): glade 0 s, stream 32 s, fall in view 50 s, door 65 s, plateau 75 s, lookout about two minutes (ladder included, an estimate).
- **Fast way down:** off the rim into the gully, 10 m; falls hurt past 11 m.
- **Danger:** the quest's two wolves stay north of the glade. Past it, silence. **Night:** no light until the plateau opens.

## Code Map

- `docs/World/Areas/area-001/wilds.json`, `hollow.wild-halt` -- every height and width of the site
- `Assets/_Game/Editor/World/Area1HollowRules.cs` -- reads and applies it, pure; same formulas as the planner
- `Assets/_Game/Editor/World/Area1Halt.cs` -- the massing
- `Tools/World/halt_plan.py` -- those shapes on a copy of the terrain, walk and hiding tests; its `shape` is the rule to port
- `Tools/World/area_views.py` -- `check` now reports `hidden` points
- `Assets/_Game/Editor/World/Area1WildsRules.cs` -- `TryRead`, `Height`, `TreeFree`, `StreamHeight`
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- `SculptHeights`, `Paint`, `ScatterTrees`
- `Assets/_Game/Editor/World/Area1BlackFirs.cs` -- pattern for a massing root called by Sites

## Tasks & Acceptance

**Phase 1, plan (no terrain run, no scene change):**
- [x] `halt.draft.json`, `Tools/World/halt_plan.py` -- shape the ground on a copy and test it -- no guess reaches the build
- [x] `layout.json` -- `wild-halt`, `-door`, `-lookout`, `-stream`, `-trail`, `wild-lost-man`
- [x] `spatial.json`, `area_views.py` -- V7, L14, S22 (`candidate`) and the `hidden` list
- [x] `halt-plan.png`; planner republished
- [x] **Pause:** plan, map, planner

**Phase 2, build (after the slope spec is done):**
- [x] `Area1HollowRules.cs`, `Area1TerrainBuilder.cs` -- read and apply a `hollow` after the wilds' other shapes; rock paint on its faces, stony apron; lanes and tree-free ground -- the terrain run makes it
- [x] `wilds.json` -- the draft's `hollow`, `stream` and lanes move in; the draft file is deleted
- [x] `Assets/_Game/Editor/World/Area1Halt.cs`, called by Sites, root `Area1_Blockout/Halt` -- massing: piles, door and branches, shelter, huts, fire (night hours), workbench, store, spring and fall, seat, ladder, old steps and rockfall, lost man's place
- [x] `Assets/Tests/EditMode/Area1HaltTests.cs` -- the matrix, and the project's own data loads without a warning
- [x] `StartingTown.unity`, terrain asset -- snapshot, Terrain → `Place Area 1 Halt` → rebake (Camp Edge and Sites not run, change log); differences outside the site reported
- [x] Captures by day and at 23:00 in Play, walk and climb tests
- [x] **Pause:** the user's verdict on the built massing: kept
- [x] Docs -- `ThreeNotches.md` (positions, piles every 24 m), spatial doc and map, area doc, `STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, `deferred-work.md`

**Acceptance Criteria:**
- Given the built terrain, when `area_views.py check` runs, then every `exists` line, V7 and S22 are clear and every hidden point is hidden.
- Given 23:00 in Play with the fire lit, when captured from V3, V4, V6 and O10, then no glow shows on the southern wall.
- Given the door shut, when a player walks, sprints and jumps at the gully, the front and both shoulders with the slope slide on, then they never reach the steps, the plateau, the ladder or the lookout, and nothing over y 13 at the site itself (the open ridge north of it climbs to y 36 and shows neither camp nor fire).
- Given the door open, when the player walks from the glade to the fire, then no jump is needed; and an NPC path runs from the pool to the fire and to the ladder's foot.
- Given a drop from the rim beside the fall, then the player lands unhurt in the gully and can walk out.
- Given a pile of stones by day, when standing at it, then the next one shows.

## Spec Change Log

- **2026-12-26, phase 1.** Changed from the brief while testing it on the real ground:
  - Lookout y 46 → 47 and at the ledge's edge: farther back its own lip hid the watchtower and the fort. The ladder is 11.5 m, not 8: longer steps would pass 40°, too near the 45° limit.
  - Fire moved from the middle to the west, under the rim: in the middle, only trees hid it from the Tooth (V6), O7 and O10, which look through the gap of the fall.
  - The old way is massing against the back wall: a cut slot would have been 80 m deep and seen from the fort.
  - Results: 47 trees go (15 on the site, 15 on the stream, 17 in lanes); 7,582 stand today. Ground moves +18.5 / −77.8 m, only at the site. All 22 existing sightline results are unchanged.

- **2026-12-26, phase 2 (built on the reshaped valley).**
  - Lookout moved from (−93, −363) y 47 to (−107, −360) y 48: from the old place the new ridges hid four of its five views. Four tree-free lanes added for it.
  - Camp Edge and Sites were not run: Sites would drop the Stoneworks huts' bed anchors and bring back a removed hurdle. `Tools/World/Place Area 1 Halt` builds this root alone; Sites calls the same code.
  - The first placement stood the ladder on the leaning rock, 5 m up: it now stands where the rock begins to rise.
  - `area_views.py check`: every `exists` line, V7 and S22 clear, every hidden point hidden. At 23:00, fire on against fire off changes no pixel from V1, V3, V4, V6, O10 and the glade.
  - Real player body in Play: glade → piles → stream → pool, no jump; door open: steps, plateau, lookout way both ways, no slide; ladder up and down. Door shut: jump search over 5,195 spots from the glade, the pool and the ridge's foot never gets in; at the site nothing over y 13 is reached. The new ridge north of it is walked up to y 36, and the fire can't be seen from there.
  - Drops beside the fall: 8.4 to 10.2 m, under the 11 m that hurts.
  - NavMesh: pool → fire → every one of the 13 beds, bench, spring and ladder's foot. The lookout is not reached by NavMesh in edit mode (the ladder's link is made in Play).
  - Trees 6,018. EditMode 4,891 of 4,891. Pictures: `halt-built.jpg`, `halt-plan.png`.
  - Left: the plateau is in the wall's shade all day and very dark. Differences outside the site: none from the hollow (it moves ground only within x −111..−28, z −384..−283).
- **2026-12-26, review (three reviewers: blind, edge cases, acceptance).** Built ground and camp match this spec. Fixed:
  - Rowan's hut stood with a corner 1.5 m in the rock and a bed under it: moved to (−63.4, −375.3). A test holds every hut on the plateau.
  - `Place Area 1 Halt` and Sites removed the old camp before they could refuse: `CanBuild` asks first. The menu command puts saved hand edits back, a hand-edit scan writes no mesh.
  - The fire's glow reached y 26.9, which the fort tower would see with every tree gone: now no higher than the flame (y 25.4), and `spatial.json` checks that height.
  - A `stream` or `lanes` that is missing or of the wrong kind was dropped without a word, so a sculpt capture could store its cut as a hand edit. Also refused: NaN, numbers too large, the same point twice in a row.
  - A lookout moved without its walk is refused, named. The dry run no longer adds hand edits twice when there is no hollow. The planner takes the door and lookout from the layout and refuses the ground that already holds the Halt.
  - Tests: walks between their points and as cut, stream, paint, rerun, every lane, bad values (13 → 29 cases).
  - AC3 named a height (y 15) that the reshaped ridge passes; it now names the places. Stale "planned" notes corrected.
  - Checked again after the rebuild: `area_views.py check`, all Halt paths, 218 of 229 NPC places (the same 11 as before the valley changed), rerun identical. EditMode 4,907 of 4,907.
  - Accepted: agents path through the shut door until the quest wires it; camp positions are constants of `Area1Halt`. The walks, jump search and night captures in Play were not repeated: ground, door and ladder did not change.

## Verdict Log

- **2026-12-26:** brief agreed ("Agreed, plan it"): high lookout, the climbing fix first, the old way shown but blocked.
- **2026-12-26:** plan approved, with the changes listed above ("Approve the plan, build it once the climbing fix is done").
- **2026-12-26:** on hold: the user wants the valley reshaped first (`spec-area-1-reshape-valley`). Its Halt ridge hides this site by rock. On that ground the door test still passes; rerun `halt_plan.py` on the built terrain before phase 2.
- **2026-12-26:** valley kept, the Halt built on it. Built massing kept as it is ("Keep it, review the Halt's code and close its spec"); the dark plateau is left to the site pass.

## Design Notes

- **What still leans on the trees:** the fire's light on the back wall (y 33) and a man on the rim are hidden by firs, not by rock. The terrain run replants, so `check` must run on the saved terrain; if a gap opens, move the fire's light down or add firs, never raise the rim into view.
- **The back wall** is about 75 m of nearly upright terrain: stretched texture until the site pass puts rock over it. It shows from the fort as bare cliff among cliffs.
- **The walk test** goes by surface slope (45°). It says nothing about jumping: the climb tests in Play do.
- **Id:** the stream is `wild-halt-stream`, not `wild-stream-…`: the reader warns about a `wild-stream*` line without numbers, and tests read that warning.

## Verification

**Commands:**
- `python Tools/World/halt_plan.py --ground Temp/valley-after.raw --compare Temp/hollows-after.raw` -- expected: door shut → plateau, ladder and lookout not reached; `none` seen for the fire
- `python Tools/World/area_views.py check` -- expected: every `exists` line as before
- EditMode tests `Area1HaltTests`, `Area1WildsRulesTests`, `Area1WoodRegionsTests` -- expected: all pass

## Suggested Review Order

**The ground**

- Rim, floor, walks, stream, in the order they are cut
  [`Area1HollowRules.cs:111`](../../Assets/_Game/Editor/World/Area1HollowRules.cs#L111)

- Broken data: one hollow left out, one warning
  [`Area1HollowRules.cs:51`](../../Assets/_Game/Editor/World/Area1HollowRules.cs#L51)

- Cut last, into the wall as the valley leaves it
  [`Area1TerrainBuilder.cs:524`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L524)

**The camp**

- Every refusal comes before the old camp goes
  [`Area1Halt.cs:63`](../../Assets/_Game/Editor/World/Area1Halt.cs#L63)

- The one way in, and what agents make of it
  [`Area1Halt.cs:127`](../../Assets/_Game/Editor/World/Area1Halt.cs#L127)

- Ladder and stage fitted to the rock as it stands
  [`Area1Halt.cs:215`](../../Assets/_Game/Editor/World/Area1Halt.cs#L215)

**Data, planner, tests**

- Every height and width of the site
  [`wilds.json:905`](../../docs/World/Areas/area-001/wilds.json#L905)

- Same formulas, with the walk and hiding tests
  [`halt_plan.py:70`](../../Tools/World/halt_plan.py#L70)

- Holds the hut that stood in the rock
  [`Area1HaltTests.cs:84`](../../Assets/Tests/EditMode/Area1HaltTests.cs#L84)
