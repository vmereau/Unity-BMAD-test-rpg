---
title: 'A rocky way between the palisade and the gang house, up to the balcony'
type: 'feature'
created: '2026-12-30'
status: 'done'
baseline_commit: '8482f6e4b5465ba81c1b3bb826f002628bfd7e97'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Prefabs/World/GangHouse/CLAUDE.md', '{project-root}/Assets/_Game/Editor/World/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The gang house can only be entered by its camp door. In the planned robbery, Fabien keeps Rocco talking at the foot of the ramp while the player gets in unseen, and there is no second way in: the palisade stands 60 cm from the house, the balcony's end is railed, and the ground under it is 3 m lower.

**Approach:** Move that stretch of palisade about 1.3 m outward, lay a line of natural-looking rocks along the house's chimney end up to the balcony, and take away the rail at that end.

## Boundaries & Constraints

**Always:**
- **The route:** it starts in the pocket behind the big rock by the wilderness gate, passes between the wall and the palisade over uneven rock, and ends on the balcony after two or three jumps. A jump is needed; no skill, no item. It is open from the start of the game, quest or not.
- A missed jump drops the player on the shore by the deck, where the walkway leads back up. No spot where the player gets stuck.
- **Hidden from Rocco:** from the foot of the ramp he cannot see the pocket, the route or the balcony's end.
- **The camp stays as closed as today:** nothing new lets the player jump over the palisade, which still joins the wilderness gate and runs into the lake. Where rocks raise the ground, the logs rise too.
- It looks natural: kit rocks already used on this shore, half buried, with scree and grass; the ground may be raised, never lowered.
- Only visible geometry blocks the way.
- The smuggling tunnel, the basement, the bridge and the toll gate work as today.

**Ask First:** any image or model generation with a cost; moving the big rock `SM_Rock_06 (25)`; changing a guard's or Ketch's post; making the house or the balcony a restricted area.

**Never:** build the robbery quest or its facts; change the balcony's other end or its front rail; touch the other palisade lines; run Terrain or Sites; commit, stash, reset or switch branches.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Way in | Player walks and jumps from the pocket | Reaches the balcony, walks in by the lake door | N/A |
| Way out | Same route backwards | Reaches the pocket | N/A |
| Missed jump | Falls beside the last rock | Lands on the shore, walks back up by the deck and walkway | Never stuck |
| Over the wall | Jumps from every rock, the balcony, its rail | Never lands outside the palisade | Raise the logs or lower the rock |
| Rocco at the ramp's foot | Player anywhere on the route | No line of sight | Move or add a rock |
| Ketch on the deck | Player on the balcony | He does not see the player: the floor is between them and he faces the lake | N/A |

</frozen-after-approval>

## Code Map

House frame: `/Area1_Blockout/GangHouse`, +x = chimney end, −z = lake; balcony floor at world y 2.15.
- `docs/World/Areas/area-001/layout.json` -- `gang-fence` points; the middle ones are at local (5.4, 3.1) and (5.4, −3.0)
- `Editor/World/Area1BlockoutBuilder.cs` -- builds all of `CampEdge` at once; there is no way to rebuild one line
- `build_gang_house.py` -- `balcony()`: the +x turn of the end-rail loop
- `docs/World/Areas/area-001/palisade-foot.json` -- `gang-in`, panels 167–171; the ground at the logs' feet
- `Environment/Rocks/WarehouseShore` -- the shore's rocks, `SM_Rock_06..09`

## Tasks & Acceptance

**Execution:**
- [x] `layout.json` -- move the fence's two middle points to about local x 6.7, still 8 panels -- 1.8 m of clear width, 1.4 m left beside the bridge
- [x] `Area1BlockoutBuilder.cs` -- rebuild `gang-fence` alone, every other line's objects and meshes left as they stand; panels 171–173 raised to clear a jump from the balcony's front rail -- a full Camp Edge run would touch the user's hand edits and bring back `ShoreRail`
- [x] `build_gang_house.py` + `GangHouse.prefab` -- drop the +x end rail and its collider -- the user's marked rail
- [x] `StartingTown.unity` -- rocks, scree and grass under a hand-owned `Camp/GangHouse/BalconyPassage`; terrain raised under them, then captured; palisade feet, clutter and decals refreshed here; NavMesh rebaked -- no agent takes the route
- [x] `Assets/Tests/EditMode/` -- the end rail is gone and the other stays; the fence is closed from the gate to the lake; no rock over the tunnel is buried deeper than its roof
- [x] `GangHouse/CLAUDE.md`, `STARTING_TOWN.md` -- describe the passage and the fence's new line

**Acceptance Criteria:**
- Given a walker with the player's size and jump, when it tries the route both ways, then it arrives each time, and a held-jump search from every standable surface finds no way over the wall.
- Given captures from the ramp's foot, the pocket, the bridge and the lake, when the user looks at them, then the place looks like a natural bank, before the spec is closed.
- Given the rebuilt model, when its parts file is compared with the one before, then only the end rail differs.

## Spec Change Log

- **Terrain not raised.** Twelve half-buried rocks were enough, so there is no sculpt to capture. The grass is the terrain's own.
- **Fence panels 172-174 (not 171-173) have a least height** (5.2, 5.0, 4.9; the layout's `leastTops`): the last one could be landed on from the balcony. They keep the project's 1.55 m under a panel's top, from the balcony's rail and from every rock.
- **Palisade feet:** only the `gang-in` strip was refreshed. A full run also adds a missing `sw-out` strip and drops a `gang-bank` scree, elsewhere: not kept.
- **Clutter:** the twelve pieces lying under the rocks were removed and captured; no full scatter, which would also have changed the far shore. No decal was here to refresh. The scree is the palisade feet's own strip, no other was added.
- **Tried in Play with real input:** way in (three jumps), way out (two), missed jump back by the deck and walkway, Rocco's evening and morning walks, Ketch's night in the basement, the dock guard through the wilderness gate; the tunnel swept in the live scene, clear but for its own locked door.
- **There before this work:** from the big rock by the gate one can jump onto the house's roof and from there over the palisade. Searched with the old fence and no new rock: the same way out, from the gate, in three jumps. Closing it means moving that rock (Ask First).
- **Exception to "hidden from Rocco", accepted by the user with the captures (2026-12-30):** from the ramp's foot, standing 9 m away or more, he can see a standing head at the pocket's mouth, beside the fence. The rest of the pocket, the way and the balcony's end are hidden. His sight range is 8 m.
- **Review (three readers):** `RebuildLine` checks the log kit first and builds before it removes the old line; it warns about missing panels and about a `leastTops` list of the wrong length; tests tightened (joints, feet in the ground, rocks under the fence, step heights, tunnel roof); documents corrected.

## Design Notes

**Measured on 2026-12-30:**
- Ground along the wall falls from y 1.6 (middle) to −0.8 (balcony's end), so the rocks matter only from the middle on, away from the tunnel (its roof is at y 0.8, under 1.4 m or more of earth, at local z 1.4..3).
- From the ramp's foot, the house and the big rock already hide everything but the pocket, seen in a gap over the rock from two of three places. One more rock closes it.
- The racket guard at the toll (5.6 m away) sees the pocket. Nothing comes of it: walking there is no crime, and he can't see inside.
- Ketch stands right under the balcony: he is no risk by sight. Making him hear steps overhead means a restricted area, which changes how the house works for everybody: left to the robbery quest.

## Verification

**Commands:**
- EditMode tests (`run_tests`) -- expected: no new failure
- `Tools/Save/Validate Save IDs` -- expected: all valid

**Manual checks:**
- Play: the route in and out by hand input, the missed jump, Rocco's and Ketch's daily walks, a convoy or patrol through the wilderness gate, the tunnel from end to end

## Suggested Review Order

**The way**

- What stands where, who sees it, what not to move
  [`CLAUDE.md:112`](../../Assets/_Game/Prefabs/World/GangHouse/CLAUDE.md#L112)

**The palisade**

- The line two metres off the house, and its least heights
  [`layout.json:813`](../../docs/World/Areas/area-001/layout.json#L813)

- One line rebuilt, everything else on the edge left standing
  [`Area1BlockoutBuilder.cs:208`](../../Assets/_Game/Editor/World/Area1BlockoutBuilder.cs#L208)

- A panel's top never comes under its least height
  [`Area1BlockoutBuilder.cs:332`](../../Assets/_Game/Editor/World/Area1BlockoutBuilder.cs#L332)

**The balcony**

- No rail, no collider at the palisade end
  [`build_gang_house.py:820`](../../Assets/_Game/Art/Environment/Camp/models/gang%20house/Source~/build_gang_house.py#L820)

**Tests**

- Closed from the gate to the lake, feet in the ground
  [`GangHousePassageTests.cs:82`](../../Assets/Tests/EditMode/GangHousePassageTests.cs#L82)

- Step heights, and no rock a jump from a panel's top
  [`GangHousePassageTests.cs:124`](../../Assets/Tests/EditMode/GangHousePassageTests.cs#L124)
