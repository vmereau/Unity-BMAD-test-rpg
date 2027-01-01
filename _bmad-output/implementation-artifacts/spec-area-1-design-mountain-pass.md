---
title: 'Area 1: the mountain pass and its gorge'
type: 'feature'
created: '2026-12-30'
status: 'in-progress'
baseline_commit: 'a70ca1214bafea53d38237b4e6eb822ad79f54e8'
context:
  - '{project-root}/docs/World/Story/introduction.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/.claude/commands/world/design-area.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The game's new introduction takes place on the road to the camp, but the ground stops at x −500, the road there is flat, no spot shows the
camp, and an invisible collider closes the pass.

**Approach:** Build the pass as massing: a cart road from a tunnel mouth, past a night camp, over a stone bridge and round a corner that shows the
valley, down to today's arrival road. Strange ruins stand across the gorge. Two phases with a pause after each: plan data, then terrain and massing.

## Boundaries & Constraints

**Always:**
- **Why the road** (user, 2026-12-30): people and goods normally take the river. A recent storm brought down a landslide, which has to be cleared, so
  the player's convoy takes the road. The slide is seen from the road, and closes the river's way out in a visible way.
- **The docks are on hold until the slide is cleared** (user, 2026-12-30). No barge comes or goes. Quests about crates concern the last shipment that came in; everything
  else comes and goes by the road, so the road and its gate must work for wagons after the introduction too.
- **The way out is shut behind the convoy** by the gate of the passage mouth. That gate and the slide replace `PassBlocker`.
- Road 5 m wide, 12.5 % at most, bends about 9 m in radius at the centre line. The camp's wagon is 1.9 m wide and about 5.4 m long with its pole.
- The first corner the convoy reaches is the vista. Coming from the camp, it is the last bend of the climb.
- One stone bridge for the road, built by the Company on far older footings, 4 m clear between parapets: a wagon parked across closes it for the night.
- **The ruins** have three approaches: the old bridge's deck, whose cracked slab gives way under whoever jumps the gap; a gallery inside that bridge,
  found from the night camp's side; and the stone bridge, past the sentry, then a ledge. A place for two or three goblins has two ways in.
- A fall from the old bridge's gap lands on rock, over 21 m down, never in water deep enough to swim in (that cancels fall damage).
- **The fallen worker can be found** (user, 2026-12-30). After the introduction the player can go back to the foot of the old bridge and find his body, with some
  basic loot and maybe a note that tells a touching story about him. He lies there whether or not the player went with him.
- New ground is a second terrain beside today's, with its own tool and data. The valley's terrain keeps its size.
- Every `exists` sightline stays clear. Sites past graybox don't move.

**Ask First:** use of the Unity editor (shared); any commit; any tree felled in the Felling beyond the 5 already agreed for the view; any image or model
that costs credits; more than 8,000 trees in the valley.

**Never:** invisible walls; final builds (each site goes through `/world:build-site`); a choice of the ancients' style (pack pieces stand in); goblins,
NPCs, quests or the evening's script; `generate_image`; edits to `introduction.md` (another session's).

</frozen-after-approval>

## Spatial program

Sketch and road profile: `docs/World/Areas/area-001/mountain-pass-plan.png`. East of x −500 the present ground is measured; everything west of it is a target.

| # | Site | Where (x, z), height | Size and content |
|---|---|---|---|
| 1 | Passage mouth | (−762, 160), 64 | Tunnel, gate, room for two guards |
| 2 | Night camp | (−665, 174), 60 | Shelf 46 × 28 m: fire, wagons, a ring for the fist fight, goods to steal |
| 3 | Stone bridge | (−606, 130) → (−590, 86), 58 | 47 m, about 63 m over the bed |
| 4 | Ruins | (−673, 60), 60 | About 34 × 32 m, seen from the camp's fire; the goblins' room under them |
| 4a | Old bridge | (−664, 152) → (−669, 78), 60 | Gap about 4 m, too wide to jump once the slab is gone. Gallery about 9 m under the deck, set aside from the gap so that nobody falling lands on it |
| 5 | Ledge path | (−588, 80) → (−668, 60) | From the stone bridge's south end to the ruins' front |
| 6 | The corner (vista V8) | (−330, 37), 49 | Rock 4 m higher beside the road, for the docks and the lake |
| 7 | Hairpin | (−486, 66), 31 | Looks down on the landslide |
| 8 | Valley floor | (−262, 91), 4 | Joins today's arrival road; the road still passes (−300, 90) |
| 9 | Landslide | x −440 to −505, z 96 to 176 | Fresh scar on the north cliff, rubble across the river and its south bank, dammed water on the valley side. A way over it on foot, to be found from the valley |
| 10 | Where the worker lies | (−667, 112), −5 | Under the old bridge's gap, about 65 m down, on rock beside the stream: his body, his loot, the note |

**Road, from the passage to the gate: 1,136 m, 6 min 20 at a walk, about 3 min at a run.**

| Stretch | Length | Slope |
|---|---|---|
| Passage → night camp → bridge | 98 + 76 m | 4 %, 3 % |
| Bridge | 47 m | 0 |
| Bridge → corner | 265 m | 3 % |
| Corner | 35 m | 3 % |
| Down to the hairpin, the hairpin, down to the floor | 132 + 31 + 217 m | 12 %, 5 %, 12 % |
| Valley road to the gate | 235 m | 1 % |

- **Vista V8** shows the camp square, the arrival gate, the fort tower, the ruins ridge, the old watchtower, the east end and the wood camp, at about 330 m. From
  the rock: the docks and the lake too. 80 of today's trees rise into the view, 75 in the future Commons and 5 in the Felling.
- **Fog:** 37 % of the contrast is left at 332 m with today's density (0.003), 55 % at 0.0018. A local density is needed there; today there is one for the whole valley.
- **River:** dammed at y −2 east of the slide, swimmable as today. West of it, a thin stream over rocks, too shallow to swim, bed about y −5.
- **Layers:** road and sites 49 to 64; gallery about 51; gorge bed −5. The gorge's floor is walked from the slide to a little past the old bridge
  (about 170 m), where the walls close in on fallen rock.
- **Way to the worker:** from the valley, over the slide on foot, then down the bed of the stream, under the stone bridge. During the night, only a
  player who slips past the sentry could get that far: the introduction has to say how far he may go. A long way for a man alone, and nobody in the camp sends the player there.
- **Loop:** camp → old bridge's gallery → ruins → ledge → stone bridge → camp.
- **Beats:** gate, camp, first sight of the ruins, bridge, cornice, corner, slide, valley floor: one every 75 to 265 m. The cornice needs one of its own at mid-way.
- **Danger:** the ruins only. The road is safe while the escort is there.
- **Night:** the camp's fire, a lantern at the bridge and one at the corner. None at the ruins.
- **Later visits (*proposed*):** approved convoys, a closed level of the ruins, the slide being cleared, the ending that leaves by the road (V7 of the story).

**Options set aside:** no bridge (nothing to close the camp at night, no crossing); two bridges (near the corner the gorge is over 100 m wide); one larger terrain (the
terrain tool, the sculpt file and the checks all assume 1000 m); a separate scene (loading between night and morning, against the GDD); carving into today's
ground (150 m of gorge, the camp almost in the valley).

## Terrain and forest brief

- **Valley terrain** (`valley.json`, `layout.json`, `Area1TerrainBuilder`): raise and lengthen the ridge `pass, south` into the corner's shoulder (ground at the corner today:
  about 23); move `arrival-road` west of x −300 onto the new line, with retaining walls between its levels; narrow the gap in the wall to the river; the slide's mound and scar.
- **Pass terrain** (new asset and data file): 1000 m square, same sample spacing and heights, origin (−1500, −500), so that the two edges match sample for sample.
  Its edge row is copied from the valley's, so the valley is built first. How the seam looks is not tested yet.
- **Forest:** the view's trees in the Commons go with that region's thinning (244 to about 40 trees, `region-looks.md`) or in this pass. 60 plantings stand within 8 m of the
  new road and 39 on the shoulder, 31 of those in the Felling: more than the 5 the user agreed to, so ask before phase 2.
- **The slide** has one way over it on foot, too rough for a cart or a beast, and steep faces elsewhere. The gorge's sides can't be climbed, and its west end is closed by rock.
  Prove all three with the player's real body (*Climbability*).

## Massing

All in the flat colours of `/world:build-site`, under one new tool-owned root for the pass: gate and tunnel mouth, stone bridge (arch, footings, parapets), old bridge (deck, gap, cracked
slab, gallery, hidden stair), ruins and goblins' room, two wagons, rubble of the slide, a marker where the worker lies, the corner's rock and a stone seat, retaining walls.

## Code Map

- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs`, `Area1ValleyRules.cs`, `Area1TerrainSculpt.cs` -- the valley's ground; refuse any size but 1000 m
- `Tools/World/area_views.py`, `valley_plan.py` -- read one terrain only today
- `docs/World/Areas/area-001/valley.json`, `layout.json`, `spatial.json` -- ridge, road, targets
- `Assets/_Game/Scripts/Core/Time/DayNightController.cs`, `DayNightMath.cs` -- the one fog
- `StartingTown.unity` -- `PassBlocker` at (−470, 40, 107), 190 m wide; the NavMesh surface collects the whole scene, so a second terrain is baked with it
- `Assets/_Game/Editor/World/StreamWaterMesh.cs` -- shallow running water without swimming

## Tasks & Acceptance

**Phase 1, plan (no terrain run, no scene change):**
- [x] `docs/World/Areas/area-001/pass.json` (new) -- road, gorge, sites, slide, as data
- [x] `spatial.json` -- V8, its sightlines to the camp square, the gate and the fort tower, a landmark for the stone bridge; the target `West pass` moved onto the new road
- [x] `layout.json`, `valley.json` -- drafts kept beside the real files until phase 2, because another session's terrain run would build them; planner updated
- [x] `area_views.py` and a planner for the pass -- read two terrains and test the drafts
- [x] **Pause:** plan, checks, exact list of trees felled

**Phase 2, build:**
- [x] Capture the sculpt and paint, then the valley's changes, the pass's terrain tool and its tests
- [x] Massing, water on both sides of the slide; `PassBlocker` removed
- [x] Local fog in the gorge
- [ ] Terrain → Camp Edge → Sites → ground tools if touched → rebake (read *A Sites run today loses hand work* first)
- [ ] Captures by day and at 23:00, walk tests, frame cost (done 2026-12-30); **pause**: the user's verdict
- [ ] Docs named in `/world:design-area` Step 6

**Acceptance Criteria:**
- Given the built ground, when `area_views.py check` runs, then every `exists` line is clear and V8 sees each place listed for it.
- Given a player at the passage mouth, when they walk to the gate, then no jump is needed and no stretch is steeper than 12.5 %.
- Given a wagon parked across the stone bridge, when the player looks for a way past, then only the sentry's side and the old bridge remain.
- Given a player in the night camp, when they search the old bridge's end, then they can reach the ruins without the gap and without the stone bridge.
- Given a new player who falls at the old bridge's gap, when they land, then they die.
- Given the player's body, when it is driven at the slide, the gate and the gorge's sides from every spot it can reach, then it never leaves the region, and the
  slide is crossed by its one way only.
- Given a player in the valley after the introduction, when they cross the slide and follow the stream, then they reach the spot under the old bridge's gap and can walk back.
- Given the new NavMesh, when the NPC spots of the last check are tested, then each is reached as before.

## Sites queue

For `/world:build-site`, in this order: night camp; old bridge and ruins (after a choice of placeholder pieces); stone bridge; the corner; landslide; the gorge's bed with the worker's spot; passage mouth.

## Open

- How far a player who slips past the sentry may go that night: the road to the camp is open beyond the bridge.
- The worker's name, his loot and his note: the introduction's session. The note should be short and plain, and *proposed*: about somebody waiting for him.
- When the slide is cleared, and what that opens.
- What the player finds in the ruins, and what they say of the ancients.

## Verdict log

- **2026-12-30:** the user agreed to the plan as a whole: the corner, one stone bridge and the broken one, a second terrain, the Company as builder on older footings, the changes to the
  present valley. They added the storm, the landslide and the river as the usual way. The river's fall out of the valley, in the first sketch, was dropped: barges could not have passed it.
- **2026-12-30:** the way the worker dies (the stone gives way), the second way round and the goblins came from the introduction's session.
- **2026-12-30:** the user settled the barges: the docks are on hold until the slide is cleared, and goods go by the road. The idea of carrying loads over the slide is dropped.
  Game texts that still say barges leave are outside this spec (proposed as their own task).
- **2026-12-30:** the user approved the spec, and asked that the place where the worker falls can be found after the introduction, with basic loot and maybe a note. The slide,
  first meant to be impassable, now has a way over it on foot: my choice for how the player gets there.

## Spec Change Log

- 2026-12-30: the user asked for every phase in a row, without the two pauses, up to a first playable pass from a new game to the camp's gate, and allowed the existing assets and Tripo / ElevenLabs credits. The verdict on plan, ground and massing comes with that review.
- 2026-12-30: `valley.json` did not need to change. The valley's west end is shaped by the pass's own data (`pass.json` -> `pass-ground.bin`), applied by both terrain runs, so the two sides cannot part.
- 2026-12-30: the bridges, gates and ruins are modelled at once, instead of massing first (`MountainPass`, plain masonry; no choice of the ancients' style).

- 2026-12-30: the opening is played through once in Play, from a new game to the arrival's first line. Fixed on the way: Theo never came over (he needed to see the player),
  the roll call was in the dark (now 07:00), the handover hung when the player stood by the sergeant, Theo lay under water, no save before the first talk.
- 2026-12-30: the user allowed `/world:build-site` for every site of the pass without further approval, except the ruins, which he designs himself.
- 2026-12-30: six sites dressed from six concept paintings (120 Tripo credits): `pass-dressing.json`, `PassDresser`, `PASS_CONCEPTS.md`. Cliffs got relief (`relief` in `pass.json`)
  and a terrain shader of their own (`Game/CliffTerrain`: no smeared rock on steep ground); `Area1PassTerrain` writes the valley's strip of the pass too, or a gap opened between the
  two terrains. New `HazeArea` (`Scripts/Core/Time`): thinner fog at the vista, thicker in the gorge. No new way out over the rocks; opening replayed after the bake.
- 2026-12-31: the old broken bridge, its gap, its gallery and the hidden stair to the ruins are replaced at the user's request by a natural rock arch and a storm-broken ledge, the only way to the ruins (`spec-area-1-rock-bridge`). The acceptance lines above that name the old bridge no longer apply: the other spec's do.
- 2027-01-01: **the landslide left the pass** (`spec-area-1-design-north-arm`): it now closes the river's new way out in the north. Site 9 is the rapids, done; every line above that
  puts the landslide in the gorge (site 9, its acceptance lines, its place in the `/world:build-site` order) is replaced by that spec.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: every `exists` line clear (use `python`, version 3.14 here: `python3` lacks a module)

**Manual checks:**
- Captures from V8, the night camp, both bridges and three points of the road, by day and at 23:00, in Play.
