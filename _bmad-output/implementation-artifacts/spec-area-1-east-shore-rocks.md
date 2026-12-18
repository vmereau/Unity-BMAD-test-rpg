---
title: 'Area 1 east shore: natural rocks, a reshaped bank and a closed garden wall'
type: 'feature'
created: '2026-12-17'
status: 'done'
baseline_commit: 'eee5f76342d8ccc31c289b06a72e0691fc89e13e'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** 21 of the 30 `Environment/Rocks/EastBank` rocks are one mesh (`SM_Rock_06`) whose colour texture is solid black, so the lake shore and the boss garden's wall read as a row of black columns. Behind the shore rocks the bank is a sheer 2.5 m cut with stretched ground texture.

**Approach:** Stand varied Medieval Docks rocks (already used on the shore across the lake) in uneven groups, reshape the bank behind them with a small gravel shelf for a later washing place, and keep the garden closed except for the thief's log. First of two specs; the fight pit follows.

## Boundaries & Constraints

**Always:**
- The new rocks are kit prefabs with LODs on `M_RockMossy_02`, under `Environment/Rocks/EastBank`, hand-owned: each can be moved by hand and a rerun leaves existing ones alone. Turned, sunk and scaled differently; no even row.
- Shore, (57, 37) to (73, 19): the sheer cut becomes a broken slope, with gaps between rock groups. Near (65, 31) a gravel shelf about 3 × 2.5 m at y −1.5 (water −2), reached from the bank (y 0.5) by a walkable ramp of 30° at most.
- Garden wall, (50, 17) round to (59, 7): closed to walking and jumping from outside, by vertical invisible colliders where rock alone can be climbed. The only climb in is a notched log from about (66.6, 17.6) to the rock top near (64.4, 17.1).
- The 9 black `WarehouseShore` rocks keep their place, mesh and collider, and get a project-owned stone material (`M_Camp_RockTall`) as a scene override.
- The 9 other EastBank rocks stay, re-seated only where the new ground or rocks need it.
- The east path (67..69, 13..22) stays walkable, pit to quarry opening.
- Terrain sculpt captured; ground as data (one `stony` zone, no grass); NavMesh rebaked; scene saved.

**Ask First:** More than 51,000 triangles (LOD0) for the new rocks. Moving any `BossCompound` piece, herb or restricted box. Terrain changes outside x 56..74, z 17..38. Raising a clutter or decal cap. Any image or Meshy generation.

**Never:** The pit's floor, banks, `FightPit` rocks and posts; steps, props, lights or lookout (next spec). Editing kit materials or prefabs. Moving `WarehouseShore` rocks (the tunnel runs between them). Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run | 21 black rocks in the scene | They are replaced, the bank is reshaped, the log and colliders stand | N/A |
| Rerun | New rocks present, one moved by hand | No duplicate, the moved rock stays, same heights | N/A |
| Plan file or prefab missing or malformed | Any | Nothing changes | Error names what is missing |
| Uncaptured sculpt | Live terrain differs from the capture | The command refuses before changing anything | Message names the capture command |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/FortSideEntranceBuilder.cs`, `WretchesShelvesBuilder.cs` -- models for a rock plan and for rocks stood once per layout
- `Assets/_Game/Editor/World/CookhouseBuilder.cs` (`LevelGround`) -- model for a live terrain edit by a place command
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- sculpt capture and the uncaptured-edit check
- `Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/` -- `SM_Large_Rock_C/D`, `SM_Lsarge_Rock_B`, `SM_Rock_Large_A`, `SM_RockCliff_01..04`, `SM_Small_Rock_A/B/D/E` (the small ones have no collider)
- `Assets/_Game/Art/Environment/Camp/models/boss compound/Source~/build_boss_compound.py` -- wood helpers; its planned `ThiefsLog` piece was never built
- `docs/World/Areas/area-001/camp-ground.json` -- ground zones; `boss-shelf` ends at z 17.5

## Tasks & Acceptance

**Execution:**
- [x] `docs/World/Areas/area-001/east-shore.json` -- rock plan (prefab, position, yaw, tilt, scale, group), bank line, shelf, ramp, wall colliders, log -- one source of positions
- [x] `Assets/_Game/Editor/World/EastShoreRules.cs` -- read and validate the plan, compute bank heights -- pure, testable
- [x] `Assets/_Game/Editor/World/EastShoreBuilder.cs` -- `Tools/World/Place Area 1 East Shore`: validate, reshape, stand rocks, log and colliders, assign the stone material; never saves or bakes
- [x] ~~`Assets/_Game/Art/Environment/Camp/models/thiefs log/` -- notched log (Blender script + FBX) on `M_Camp_PalisadeLog`~~ built, then removed by the user
- [x] `Assets/_Game/Art/Environment/Camp/Materials/M_Camp_RockTall.mat` -- URP Lit: kit normal map with a stone colour texture in the tone of its neighbours
- [x] `Assets/Tests/EditMode/EastShoreRulesTests.cs` -- matrix rows, ramp slope, shelf height, edits confined to the plot
- [x] `docs/World/Areas/area-001/camp-ground.json` -- `east-shore` stony zone; then paint, scatter, decals
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- run in the documented order, rebake, save
- [x] `Assets/_Game/Scenes/STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, `Camp/CLAUDE.md` -- shore facts, command, the black `SM_Rock_06` texture

**Acceptance Criteria:**
- Given the lake at (84, 38), the pit gap and the shore path, when looking at the rocks by day in Play, then none reads as black and no two neighbours look like copies.
- Given a `CharacterController` holding jump, when it pushes at the garden wall from the pit bank, the east path and the south, then it enters only by the log.
- Given the bank, when the player walks down the ramp to the shelf and back, or swims to the shelf, then neither needs a jump.
- Given the rebaked NavMesh, when pathing from the pit to the quarry opening, then the path is complete.

## Spec Change Log

- **2026-12-17, review (three reviewers, no loopback; all patched).** The log's step boxes lay 28 cm over the carved notches: the trunk now
  stands one step back (moving the boxes instead blocked the walk under the top). The new ground ended in a 2 to 2.6 m underwater step at the
  plot's north and east borders: it eases out over 3 m. A run that failed half-way counted as laid, and a deleted marker doubled every rock:
  the marker comes last, and groups without it are refused. Plan checks added (NaN, whole steps, upright log, reserved names, log model
  against plan). Rechecked: 756 held-jump runs, 8 entries, all by the log; the log walked without a jump on three lines.
- **Deviations.** Log foot at (66.75, 18.35) to clear the bench. The stony zone covers x 63.5..73, z 24..35.5 only. Clutter: the stone and
  pebble caps were full, so the shore's pieces took the place of 108 others. Rerun, missing prefab and uncaptured sculpt were
  run by hand in the editor, not as EditMode tests (the command finds its objects in the open scene).
- KEEP: the rock plan, the ramp and shelf numbers, the wall boxes.
- **2026-12-17, user's changes after seeing the build.** The user removed the thief's log and the compound's mushroom logs, moved
  the garden bench, nudged a bench and a crate by the east barricade, and raised the garden's north corner (20 samples, up to 2.2 m,
  x 58.6..63.5, z 13.7..18.6). This overrides the frozen text's "except for the thief's log": the garden is now closed all round
  (wall box `North_4` in place of the log's three). The log is gone from the plan, the command, the tests and the models. Held jump
  from outside: 792 runs, none in.
- **Clutter limits raised, with the user's yes:** stone 260 → 310, pebble 400 → 455. The unused room of the other kinds was trimmed
  to keep the sum under 900; no piece was lost to that. 882 pieces stand. Pieces of the old layout still missing: 25, where the new
  garden rocks stand, and the mushroom logs' 5.
- **2026-12-17, rock off the leaf bed (user's yes).** `Garden_North/SM_Large_Rock_D_01` covered the back corner of `Bed_Leaf_2`: moved 1.2 m
  west and 1 m north, scene and plan together. Held jump again: 585 runs, none in; the steps from the box to the garden walk both ways.
- 2026-12-17, later: the user deleted `GardenWalls` (no invisible walls in the game), so the closed-garden rule and its acceptance
  criterion no longer hold; see `spec-area-1-fight-pit-lakeside`.

## Design Notes

The trial swap (14 rocks, 19,580 triangles, in memory on 2026-12-17) matched the far shore and bared the sheer cut, which is why rocks and terrain go together. A `CharacterController` can jump-climb any terrain or rock face, so only vertical boxes close the wall.

## Verification

**Commands:**
- Unity EditMode tests `EastShoreRulesTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests`, `BossCompoundPrefabTests` -- expected: all pass
- `python Tools/World/area_views.py check` -- expected: no protected sightline newly blocked
- `read_console` after each run -- expected: no errors

**Manual checks (if no CLI):**
- Before / after captures from the lake, the shore, the pit floor and above; `Scenes/StartingTown/NavMesh*` holds no `... 1.asset`.

## Suggested Review Order

**The command**

- Everything is checked first; rocks and ground are laid once.
  [`EastShoreBuilder.cs:43`](../../Assets/_Game/Editor/World/EastShoreBuilder.cs#L43)

- Upright boxes close the garden: rock alone can be climbed.
  [`EastShoreBuilder.cs:203`](../../Assets/_Game/Editor/World/EastShoreBuilder.cs#L203)

**The ground**

- Bank, ramp and shelf, eased out before the plot's border.
  [`EastShoreRules.cs:180`](../../Assets/_Game/Editor/World/EastShoreRules.cs#L180)

- Where every plan mistake is refused by name.
  [`EastShoreRules.cs:83`](../../Assets/_Game/Editor/World/EastShoreRules.cs#L83)

**Data and tests**

- One source for rocks, bank and walls.
  [`east-shore.json:24`](../../docs/World/Areas/area-001/east-shore.json#L24)

- The raised stone and pebble limits.
  [`camp-ground.json:92`](../../docs/World/Areas/area-001/camp-ground.json#L92)

- The new ground must meet the old at the border.
  [`EastShoreRulesTests.cs:158`](../../Assets/Tests/EditMode/EastShoreRulesTests.cs#L158)
