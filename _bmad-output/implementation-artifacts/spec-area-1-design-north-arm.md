---
title: 'Area 1: the river''s way out to the north, and its landslide'
type: 'feature'
created: '2027-01-01'
status: 'done'
baseline_commit: '0a27df4c5415e86d22f2ce1bf4b7e99524f393f9'
context:
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/.claude/commands/world/design-area.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-design-mountain-pass.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Water enters the valley from the pass in the west and from the waterfall in the east, and never leaves. The pass, today's way for barges, climbs
and has ledges no boat can take, so the landslide there blocks nothing.

**Approach:** The river leaves by a new arm, north through the old beeches and out by a gap in the mountain wall. The landslide moves into that gap. The pass keeps
its look; rapids take the place of its landslide. Two phases with a pause after each: plan, then terrain and massing.

## Boundaries & Constraints

**Always:**
- The pass's road, bridge, rock arch, ruins and night camp stay as they are. Only its landslide and the height of its stream bed change.
- The docks stay on hold until the landslide is cleared. Water seeps through it; no boat passes.
- Barges pass under the log bridge, and go from the docks to the gap without an obstacle but the landslide.
- Both banks of the arm are reached without swimming, by the log bridge and by the rough way over the rubble. Whoever falls in finds a landing on each side.
- From the valley nobody reaches the gorge behind the landslide: there is no way back from it. Visible rock stops them.
- The fallen worker is still reached on foot from the valley, up the rapids and the stream. A fall at the arch lands on rock, never in water deep enough to swim in.
- Every `exists` sightline stays clear. The hunting camp, the split beech, the watchtower and the back valley don't move.

**Ask First:** use of the Unity editor for the terrain run; a Sites run (it loses hand work); any commit; more than 150 trees felled; anything that costs credits.

**Never:** invisible walls; final builds; the boats' return or the clearing of the landslide; enemies or quests.

</frozen-after-approval>

## Spatial program

Map: `docs/World/Areas/area-001/north-arm-plan.png`. Every number: `north-arm.json`. Measured by laying the plan over today's terrain.

| Piece | Where (x, z) | Size and role |
|---|---|---|
| North arm | (−60, 93) → (−176, 500) | 444 m; 16–18 m wide bed, 12 m in the narrows; 4 m deep; banks 9–12 m over the water |
| Log bridge | (−58, 244) → (−88, 249) | One fallen beech, 30 m, 20.5 m free; 8.2 m over the water; on the hunters' path |
| Landings | (−58, 131), (−74, 137), (−93, 292), (−108, 285) | Gravel, 6 m wide, two on each bank. The hunters' path swims across between the first two |
| Landslide (L17: its scar) | (−192…−120, 396) | Rubble up to y 32 at mid-gap, y 66–72 at both ends, wall to wall; fresh scar y 46–146 |
| Rough way | (−124, 358) → (−158, 370) → (−140, 299) | Shelf at y 11.5–14.6 on the valley side, round the head of the water and down the west bank |
| Rapids | x −470 … −797 | Today's mound goes, its cliff stays; the bed rises by up to 4 m |

- **Seen from:** the corner (V8), the fort tower, the arrival gate and the watchtower see the scar and the gap; the square and the last of the arrival road mostly the gap. From the docks and the
  hunting camp, buildings and trees leave little or nothing of it. The rubble itself shows from the log bridge, 146 m away, and its ends from the fort tower.
- **Danger:** the east bank is the hunters'; the west bank is wild. The empty snares stand beyond the log bridge.
- **Water:** the docks' current still runs west, so the crate of *One That Floated Off* stays right.

## Terrain and forest brief

- **Valley:** `pass_plan.py` cuts the arm (`north_arm_plan.py` `shape()`) after the mountain crests, so it travels in the crests' file and `Raise Area 1 Mountain Crests` lays it. No terrain run.
- **Pass:** `pass.json`: gorge bed from `rapids`, the `slide` mound removed, `water` no longer cut at x −474; the worker, his loot and his marks rise with the bed.
- **Water:** the one `Water_Volume` fills the arm by itself. Check the gorge north of the landslide, which fills too.
- **Forest:** 144 trees went (138 planned). The brook of the beeches ends in the arm near (−76, 185).
- **Rapids:** kit rocks from `pass-dressing.json` (`PassDresser`), not flat shapes: the pass is already dressed.
- **Crags:** two rock meshes of the mountains, near (−98, 407) and (−73, 387), move or go.

## Massing

Flat colours, under one tool-owned root `Area1_Blockout/NorthArm`: log bridge (walkable, 1.4 m), rubble blocks, scar, rapids' boulders.

## Code Map

- `Area1TerrainBuilder.cs` (`SculptHeights`), `Area1Mountains.cs` -- order of the shapes; crests laid last
- `Area1PassGround.cs`, `Area1PassWater.cs`, `Area1PassTerrain.cs`, `Tools/World/pass_plan.py` -- all need `slide` today
- `Assets/_Game/Editor/NPCs/PassCast.cs:277` -- Hartmann's lines on the road; texts are written here, never in the assets
- `/Quests/SnareLine` in `StartingTown.unity` -- hand-owned snares

## Tasks & Acceptance

**Phase 1, plan (no terrain run, no scene change):**
- [x] `docs/World/Areas/area-001/north-arm.json`, `Tools/World/north_arm_plan.py` -- the plan as data, its checks and its map
- [x] `layout.json` (8 planned features), `spatial.json` (L17, three targets, S29–S35) -- added only; planner republished
- [x] **Pause:** the user's verdict

**Phase 2, build:**
- [x] Capture sculpt and paint **before** any existing feature changes (a later capture stores the inverse)
- [x] `Area1NorthArm.cs` (paint, trees), `Area1NorthArmBuilder.cs` (massing), `Area1NorthArmTests.cs` -- no heights in C#: the crests' file carries them
- [x] `pass.json`, pass tools, `pass_plan.py` -- rapids in place of the landslide
- [x] `layout.json`, `wilds.json` -- hunters' path over the log and the landings, brook shortened, `pass-slide` replaced
- [x] Terrain, pass chain, massing, then the NavMesh; no Sites run was needed
- [x] `StartingTown.unity` -- moved `Snare_Empty_1` to (−95.8, 249.1), `Snare_Empty_2` to (−111.1, 254.1), a hare to (−104, 262); remove `FallenGiant_4`
- [x] `PassCast.cs` -- the landslide line moved from the hairpin to the corner: "Look north, at the bare rock. That cliff fell in the storm and closed the river. No barge gets out until it's cleared, so everything comes over this road."
- [x] `introduction.md`, layout notes, area docs; S28 retired
- [x] Captures by day and at 23:00 (`Art/Artworks/Starting area/North arm/views/`), walk tests
- [x] **Pause:** the user's verdict
- [x] Review, fixes

**Acceptance Criteria:**
- Given the built ground, when `area_views.py check` runs, then every `exists` line and S29–S35 are clear.
- Given a barge 3.4 m wide and 2.6 m high, when it is moved from the docks to the landslide, then it touches nothing.
- Given a player at the hunting camp, when they take the log bridge or the rough way, then they reach the west bank dry.
- Given a player in the arm, when they swim to a landing, then they walk out, on either bank.
- Given the player's body driven at the landslide and the gap's sides from every spot it reaches, then it never gets behind the landslide.
- Given a player in the valley, when they walk up the rapids and the stream, then they reach the worker and can walk back.
- Given the eyes at V8, the fort tower and the south landing, when they look through the gap, then they see mountains or sky, never the edge of the world.
- Given the new NavMesh, when the NPC spots are tested, then each is reached as before.

## Sites queue

For `/world:build-site`: landslide and scar; log bridge and narrows; rapids at the pass's foot.

## Open

- Close, the landslide is seen only from the arm. From the fort tower only trees hide the rubble: a cut through them would show it.
- The height grid proves the climbs that must fail only roughly; the player's real body decides in phase 2.

## Verdict log

- **2027-01-01:** the user keeps the pass as it is and wants the boats' way and the landslide elsewhere.
- **2027-01-01:** river exit: north gorge (I had suggested the east).
- **2027-01-01:** crossing: log bridge and rubble. The rest of the brief counts as agreed with that choice, as announced.
- **2027-01-01:** the user approved the plan as it is: build it, asking before any Sites run. No cut through the trees for the fort tower.
- **2027-01-01:** the user saw the built ground and its captures and asked for no change: on to the review, then the commit is offered.

## Spec Change Log

- 2027-01-01: in the first draft the landslide stood at the foot of the wall, around (−142, 354), and a player could walk round its end into the gorge. It moved 40 m back, to the narrowest part of the gap, with steeper sides. Keep: crest at z 396, sides at 3.2, rough way at z 350–370. At 2.6, or with the way at z 384, it is climbed.

- 2027-01-01, build: the rough way ended on a 55° slope in the west, a swimmer could not leave any landing, and a jumping player got onto the landslide's west end from the hillside. The height
  grid had passed all three; the player's own body found them. The way now runs down the west bank, the ramps start at y −4.8, the crest's west end stands at y 66–72. Keep: search with the real
  body after every change here. S31 moved 4 m out of the gateway, where the palisade hid the scar.
- 2027-01-01, review (blind, edge cases, acceptance; all patches, no loopback). Fixed: **the fort dungeon stood under water** (`Place Mountain Pass Water` compared metres with the volume's own ×1000 units and drew
  the piece east of the dry pocket over it: world metres now, a test, an error when pieces overlap); an 11 m deep trough between rough way and crest that only a lucky jump left (`bench.fall`);
  the beech run's water hanging over the arm's bank (`brook`); two scar slabs without colliders within reach; a Sites run that could drop the bridge when a file is missing (`CanBuild`);
  saved hand edits skipped by `Place Area 1 North Arm`; a ruler-straight paint edge at z 372; `pass-slide`, the river's notes and the first rough way still in `layout.json`; Hartmann's line that the
  worker can be reached once the river is open; heights and times in six documents; the forest planner without the arm. Keep: after every water tool, look that the dungeon is dry.
- 2027-01-01, left open: Hartmann's evening line still has "half a cliff" down "right next to the road", beside the landslide in the north: the user's choice. After a terrain run the arm needs export and Raise again.

## Measured on the built ground (2027-01-01)

- **Player's real movement, at a run, no jump:** rough way end to end 24 s each way; hunting camp → log → split beech side 22 s each way; out of the water at all four landings; arrival road's foot → fallen
  worker 47 s, and back.
- **Climbs that must fail:** from 1,760 standing spots (the blocks' tops and the trough under the crest among them) round the landslide (walks and jumps in twelve directions, until none was left) nobody stands on its crest or behind it.
- **Barge** 3.4 × 2.6 m, 8 m long: free from the docks to (−135, 343), the foot of the rubble.
- **NavMesh:** camp → west bank 122 m, split beech 139 m, watchtower 351 m. 104 routine spots: 99 reached from the square; the other five stand behind doors or ladders and are not
  reached by a plain path on the committed NavMesh either.
- **High loop:** 779 m, 130 s at a run, 24 m of it swum, both ways without a jump.
- **Convoy's opening** (march started at lane point 17 in Play): three lines at the corner one after another, the sergeant faces north for the landslide, then walks on.

## Verification

**Commands** (`python`, not `python3`):
- `python Tools/World/north_arm_plan.py check` -- expected: bench blocked "cut off", gorge and crest "closed", both banks "yes"
- `python Tools/World/north_arm_plan.py views` -- expected: every `exists` line and S29–S35 clear

## Suggested Review Order

**The river's new shape**

- Entry point: every shape of the arm, its landslide and its ways, from one data file
  [`north_arm_plan.py:46`](../../Tools/World/north_arm_plan.py#L46)
- Cut in after the mountain crests, so no terrain run is needed
  [`pass_plan.py:302`](../../Tools/World/pass_plan.py#L302)
- Paint and trees follow the same file
  [`Area1NorthArm.cs:106`](../../Assets/_Game/Editor/World/Area1NorthArm.cs#L106)

**What stands on it**

- Log bridge, blocks and scar, made anew by the command and by Sites
  [`Area1NorthArmBuilder.cs:43`](../../Assets/_Game/Editor/World/Area1NorthArmBuilder.cs#L43)
- Sites asks before it drops the old pieces
  [`Area1SitesBuilder.cs:559`](../../Assets/_Game/Editor/World/Area1SitesBuilder.cs#L559)

**The pass**

- Which river pieces end at the rapids; the rule that once flooded the dungeon
  [`Area1PassWater.cs:31`](../../Assets/_Game/Editor/World/Area1PassWater.cs#L31)
- The sergeant points north from the corner
  [`PassCast.cs:279`](../../Assets/_Game/Editor/NPCs/PassCast.cs#L279)

**Tests**

- The slide closes, the ways stay open, the dungeon stays dry
  [`Area1NorthArmTests.cs:48`](../../Assets/Tests/EditMode/Area1NorthArmTests.cs#L48)
