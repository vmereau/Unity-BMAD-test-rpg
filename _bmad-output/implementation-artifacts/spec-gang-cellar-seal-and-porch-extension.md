---
title: 'Seal the gang cellar from the boss hall and extend the boss porch over its masonry'
type: 'chore'
created: '2026-12-21'
status: 'done'
baseline_commit: '7cb1779cbab73072228fad694f00cc594d5e10bf'
context:
  - '{project-root}/Assets/_Game/Prefabs/World/GangCorner/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The gang corner's cellar (under the boss's hall, `spec-area-1-gang-corner`) has a plank flight up into the hall through an opening railed on three sides (`Cellar/Stair`, the boss house's `Rail_Cellar_*`); the user wants it gone and the hall's floor whole. From above, the rubble of the den's back wall and the passage's cap shows between the den's roof and the boss's porch (x 41.95..44.4, z 9.9..15.1).

**Approach:** In the two generating scripts, drop the flight, its opening, rails and trimming (the cellar is reached only from the den), and widen the boss's porch west to the den wall's face, with a strip north to the landing, so deck and roof hide the masonry. Rebuild both prefabs, place both, rebake.

## Boundaries & Constraints

**Always:** The scripts stay the only source of sizes; the gang corner keeps reading the boss's constants (never copied). The cellar room, passage, den door, terrain holes and `Box_Cellar` keep their places. The porch stays level with the hall floor (y 4.05), railed on every edge that drops, with visible rails and boards (no invisible colliders). The gate, its steps and the landing stay where they are. Both place commands rerun, NavMesh rebaked, scene saved.

**Ask First:** Moving the hall's furniture back to where it stood before the stair; changing the den, its roof or its back wall; raising the porch roof above the house's eave line.

**Never:** No new kit art or generation. No change to the cellar room's walls, floor or holes.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Hall floor | Player walks over the old opening (x 47.25..50.25, z 11.6..12.6) | Solid boards, no rail, no hole | N/A |
| Cellar way | Player goes through the den door | Passage → room, a dead end; no way up into the hall | N/A |
| From above | Camera over x 41.9..44.5, z 9.8..15.2 | Porch roof and deck, no rubble | N/A |
| Porch edges | Player on the widened porch | Rails west and north, screen south; gate open as before | N/A |
| Stale boss prefab | Gang corner place run while the house still has `Rail_Cellar_*` | Refuses before any change, says to rebuild the boss compound | Logged error |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/boss compound/Source~/build_boss_compound.py` -- `CELLAR_OPENING` (floor cut, walks, rails in `house()`), `PORCH`, `porch()`, `landing()` `Rail_South_W`, `RESTRICTED`
- `Assets/_Game/Art/Environment/Camp/models/gang corner/Source~/build_gang_corner.py` -- `cellar()`: opening skip in the ceiling deck, trimmers, beam and post, flight, flight rails, `flightHead` anchor; parts `cellar.opening` / `flightFoot`; `WALL_A`
- `Assets/_Game/Editor/World/GangCornerBuilder.cs` -- `TryRead` needs `cellar.opening`; `Check` looks for `Rail_Cellar_East` over the flight
- `Assets/Tests/EditMode/GangCornerPrefabTests.cs` -- den→hall walk route, `TheBossHall_IsOpenOverTheFlight_AndRailedOnThreeSides`, malformed-file cases
- `Assets/Tests/EditMode/BossCompoundPrefabTests.cs` -- porch level, restricted boxes
- `Assets/_Game/Prefabs/World/GangCorner/CLAUDE.md`, `Art/Environment/Camp/GANG_CORNER_CONCEPTS.md` (*As built*) -- docs naming the flight

## Tasks & Acceptance

**Execution:**
- [x] `build_boss_compound.py` -- remove `CELLAR_OPENING`: whole floor, one `Floor_Walk`, no `Rail_Cellar_*`; `PORCH` west edge 41.95 (the den wall's west face) plus a north strip x 41.95..44.57 (to the gate post's east face), z 14.6..15.2 meeting the landing; posts footed on the masonry, skirt only down to the wall top (y 3.35), screen and roof widened, rails west and beside the gate steps, a plank screen 1.9 m high on the strip's north side running 0.5 m on west (review: the landing's casks and bench gave a jump over a rail); landing `Rail_South_W` ends at that screen; porch restricted box widened -- hides the masonry, keeps edges railed
- [x] `build_gang_corner.py` -- drop the flight, its rails, walk, anchor, opening skip, trimmers, beam and post; continuous joists; parts keep `room` / `passage`; check that `PORCH[0]` is `WALL_A[0]` -- the cellar becomes a dead-end store
- [x] `GangCornerBuilder.cs` -- stop reading `opening`; refuse when the boss's `House` piece is missing or still has a `Rail_Cellar_*` collider -- catches a boss prefab a version apart
- [x] Both test files -- route ends in the room; new test: hall floor closed over the cellar; boss tests: porch walk covers the masonry strip, rails on its west and north edges -- guard the new layout
- [x] Run both scripts headless, `Build Boss Compound Prefab`, `Build Gang Corner Prefab`, the boss's restricted-area reset, both place commands, rebake, save -- puts it in the scene
- [x] Gang corner `CLAUDE.md`, concepts *As built*, the old spec's notes untouched -- docs say there is no stair

**Acceptance Criteria:**
- Given the rebuilt scene, when EditMode `GangCornerPrefabTests` and `BossCompoundPrefabTests` run, then all pass.
- Given the scene view from the user's angle, when captured, then no rubble shows between the den roof and the porch.

## Design Notes

The strip north of the porch exists because the den wall runs to z 15.1 while the porch stops at 14.6 and the landing starts at 15.2; at deck height (4.05) it sits 0.75 m over the landing, so the landing's south rail west of the gate becomes the strip's own north rail at deck height. The porch roof keeps its 6.87 high end at the house and keeps 6.57 at the new west edge (review: lower would bring it nearer a jump from the rail tops).

## Verification

**Commands:**
- `blender -b -P "boss compound/Source~/build_boss_compound.py"` then `"gang corner/Source~/build_gang_corner.py"` (from `Art/Environment/Camp/models`) -- expected: both write FBX + JSON, no RuntimeError
- Unity EditMode `GangCornerPrefabTests`, `BossCompoundPrefabTests` -- expected: all pass, no `error CS` in the console

**Manual checks (if no CLI):**
- Screenshots from above and from the porch; walk the hall and the cellar in an edit-mode walker or Play.

## Suggested Review Order

**The porch over the den wall**

- Entry point: the porch's new west edge and strip, tied to the gang corner's den wall.
  [`build_boss_compound.py:65`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L65)

- Deck, skirt, roof and screens of the widened porch; strip guarded against a jump from the landing.
  [`build_boss_compound.py:631`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L631)

- The strip's north screen (height and western run-on, from the review).
  [`build_boss_compound.py:660`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L660)

**The cellar sealed**

- The hall's floor laid whole, one walk box, no rails.
  [`build_boss_compound.py:493`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L493)

- Continuous joists; flight, rails, beam and post gone.
  [`build_gang_corner.py:639`](../../Assets/_Game/Art/Environment/Camp/models/gang%20corner/Source~/build_gang_corner.py#L639)

- The script refuses a porch that no longer sits on the den wall.
  [`build_gang_corner.py:577`](../../Assets/_Game/Art/Environment/Camp/models/gang%20corner/Source~/build_gang_corner.py#L577)

**Place command**

- Checks the boss's House over the cellar instead of the old stair rail.
  [`GangCornerBuilder.cs:618`](../../Assets/_Game/Editor/World/GangCornerBuilder.cs#L618)

- Refuses a boss prefab still carrying `Rail_Cellar_*`.
  [`GangCornerBuilder.cs:628`](../../Assets/_Game/Editor/World/GangCornerBuilder.cs#L628)

**Tests**

- Hall floor whole over the cellar; cellar walks stay at its floor.
  [`GangCornerPrefabTests.cs:201`](../../Assets/Tests/EditMode/GangCornerPrefabTests.cs#L201)

- Den door to the cellar room, no longer to the hall.
  [`GangCornerPrefabTests.cs:167`](../../Assets/Tests/EditMode/GangCornerPrefabTests.cs#L167)

- Porch deck covers the masonry out to the landing; rail and screen present.
  [`BossCompoundPrefabTests.cs:238`](../../Assets/Tests/EditMode/BossCompoundPrefabTests.cs#L238)
