---
title: 'Camp fixes from the 2026-12-23 playtest'
type: 'bugfix'
created: '2026-12-23'
status: 'done'
baseline_commit: 'cedbf5e7'
context:
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The playtest of 2026-12-23 (notes 5, 8, 11, 12, 13) found a stall that shuts a hut, seats stacked at the gang fire, a peg rail across an inn door, container names that say whose they are, and two crates where one is expected.

**Approach:** Clear the doorway and the stacked seats, move the rail onto a wall, name containers by what they are, and let the gang basement's one "Crate" serve both quests.

## Boundaries & Constraints

**Always:** Fix the source as well as the scene (builder, model script, parts file), so that a rerun doesn't bring a fault back. Both gang quests keep working: opening the crate is legal only during Brann's run, taking the bundles and taking the tally each set their own fact, and the Warden's seizure empties it except the tally.

**Ask First:** Changing quest texts beyond a container's name.

**Never:** Invisible colliders. Renaming beds, bodies or quest titles. Hand edits inside generated prefabs.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Merchant's hut | Walk to its doorway from the market lane | A clear way in at least 0.9 m wide, stall still facing the lane | N/A |
| Run not accepted | Open the basement crate | Theft, as today: tally and gold inside | N/A |
| Run accepted | Open the crate | Legal, the three bundles are in it with the rest | Bundles wait if the crate is full: warning |
| Run accepted, all taken | Take the bundles, then the tally | `GangRun_GoodsTaken`, then `DockTallyTaken` | N/A |
| Reported to the Warden | Seizure | Gold and bundles gone, tally left | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scenes/StartingTown.unity` -- `MafiaZone/GangCorner` (3 stray root `Goods`), `WretchesCorner/Shelves` (3 more, on one spot), `Camp/ShortMeasure/Interior/House/PegRail_6`, containers, `Quests/GangRun`
- `Assets/_Game/Art/Environment/Camp/models/gang corner/Source~/build_gang_corner.py` -- `MARKET`, `MARKET_POSTS`, `market()`
- `Assets/_Game/Art/Environment/Camp/models/short measure/Source~/build_short_measure.py:1070` -- the dormitory rail
- `Assets/_Game/Editor/World/WretchesShelvesBuilder.cs` -- `BuildGoods` lacks the stray clean-up that `GangCornerBuilder` has
- `Assets/_Game/Editor/World/InteriorKitBuilder.cs`, `HomeYardHomes.cs` -- container names
- `Assets/_Game/Prefabs/World/Containers/` -- `Container_WorkerBox_A/B`, `Container_CompanyChest`

## Tasks & Acceptance

**Execution:**
- [x] `StartingTown.unity` + `WretchesShelvesBuilder.cs` -- delete the six stray `Goods` roots; clean them on every place run
- [x] `StartingTown.unity` + `build_gang_corner.py` -- move the market front clear of the hut's doorway
- [x] `StartingTown.unity` + `build_short_measure.py` + `ShortMeasure.json` -- rail on bare wall beside the keeper's door
- [x] Containers -- Box, Chest, Strongbox, Footlocker, Desk, Crate, Stash; same words in the builders
- [x] `StartingTown.unity` -- `BasementCrate` takes over the run: legal window, second `ContainerTakeFact`, `Load_Run`'s destination; `RunCrate` and its killed fact go
- [x] `Assets/Tests/EditMode/` -- container names carry no owner; no site root holds a stray `Goods`
- [x] Docs and playtest notes 5, 8, 11, 12, 13 -- `done`

**Acceptance Criteria:**
- Given any openable container in `StartingTown`, when it is looked at, then its name has no owner and no "Company" or "Worker's".
- Given the gang fire, when the camp loads, then no two seats overlap.
- Given `quest_report audit`, when it runs, then it shows no new issue.

## Spec Change Log

- 2026-12-23, review: a save made between accepting Brann's run and taking its bundles loses them with `RunCrate` (deferred-work.md).

## Design Notes

The stray `Goods` are added objects whose piece changed in a prefab rebuild: Unity hands them to the root. During the run the tally and gold are in a crate the player may legally open. That is accepted: Brann sent him to it, and the tally is the clue that turns him.

## Verification

**Commands:**
- Unity EditMode tests -- expected: all pass, no `error CS`
- MCP `quest_report audit` -- expected: no new issue

## Suggested Review Order

- Containers named for what they are
  [`StolenBelongingsDataTests.cs`](../../Assets/Tests/EditMode/StolenBelongingsDataTests.cs)
- One crate for both gang quests
  [`GangNightRun.md`](../../docs/World/Quests/GangNightRun.md)
- Market front, moved in its script
  [`build_gang_corner.py`](../../Assets/_Game/Art/Environment/Camp/models/gang%20corner/Source~/build_gang_corner.py)
- Peg rail, moved in its script
  [`build_short_measure.py`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py)
