---
title: 'Area 1 fort dungeon: concept pack, then two levels under the bailey'
type: 'feature'
created: '2026-12-30'
status: 'done'
baseline_commit: '50a61084de4a8349c74d5768ffccc9e6b9d3fd3f'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Prefabs/World/FortWalls/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md'
  - '{project-root}/docs/World/Story/story-spine.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The room under the keep ends at a barred opening that leads nowhere, so the story's main event (V5, under the keep) has no place to happen.

**Approach:** Two phases. First a concept pack: massing captures, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome) and judged. Then the build: an everyday upper level and a deep level below it, from script-built Blender models and kit props.

## Boundaries & Constraints

**Always:**
- Program (agreed 2026-12-30; world x, z; inside faces):

| Upper, floor y 0.3 | x, z | Deep, floor y −7 | x, z |
|---|---|---|---|
| Gate, in today's barred opening | 8.2, −41..−39 | Stair down, 7.3 m, from the hall's east wall | 35.6..37.8, −59.5..−42.5 |
| Gallery | 8.2..24, −41.2..−38.8 | Deep post (masked guards; no bed, no chair) | 27..35, −61..−54 |
| Turnkey's room | 10..16, −38.2..−34.2 | Eight cells on an aisle | 11..27, −62..−53 |
| Clothes store | 17..22, −38.2..−34.2 | Mage's workroom, 5.6 m high | 8..20, −52..−40 |
| Lock-up, three cells | 10..19, −44.8..−41.8 | Study | 2.5..7, −49..−43 |
| Willing men's hall | 24..35, −47..−38 | Waking room | 21..27, −51..−44 |
| Stair to the bailey, stone shelter on top | 24..28.5, −56.4..−47 | Lime room, ladder up to the turnkey's room | 8..12, −39..−36 |

- **Story in the rooms:** beds made and never slept in; the taken men's clothes sorted and not given back. An early visitor sees only the lit gallery and a pile of clogs by the gate. The place works with every cell empty.
- **Locks:** first gate and bailey door: key or expert lockpicking. Deep door: key only. The ladder's door in the turnkey's room opens freely from the ladder side only.
- **Talk through the bars:** each cell front has a real gap at face height, in the bars and in the collider.
- **Restricted ground** at all hours, the Company's: one area per level, so that each can be allowed alone.
- **Dry pocket:** the valley's water box is split round the hill so that rooms below y −2 are dry; water, swimming and NavMesh stay the same everywhere else.
- **Look:** Company masonry and timber over old blocks above; the old stone alone, larger and taller, below; one worn inscription band in the workroom, its meaning left open. `M_Fort_*` and `M_Camp_*`; kit materials never edited.
- **Named spots** for later NPCs: each cell and the place outside its bars, turnkey, four willing men, two masked guards, the mage, the player at the table.
- Doorways 2.1 × 1 m or more, steps under 0.3 m, all rooms on the NavMesh. Low lamps that always burn, no lamp lighting the level above or below.
- One Blender script is the only source of sizes and first poses. Furniture, bars and lamps are pieces the user can move by hand; the shells are fixed.
- Two pauses: after the concept pack, and after the first build, captured in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or model generation (views and cost first). Any change to `StartingTown.unity` while another session has uncommitted work in it. More than 60,000 triangles. Terrain changes other than the stair's hole. More restricted ground. Moving a neighbour.

**Never:** Quests, dialogue, NPCs, routines or loot. Masks, or anything that shows who the masked guards are (it belongs to the unmasking). Real artifacts: plain empty stands until the explorers' design is settled. An answer to who the ancients were. Moving `Keep` or `Underkeep`. A Sites run. Invisible walls. `generate_image` / OpenRouter. URP decals.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Rerun of any command | Already built | Same poses, no duplicates | N/A |
| Early visitor | No key, no skill | Sees the gallery through the gate, can't pass | Usual lock message |
| Deep door | Expert lockpicking, no key | Stays shut | Says a key is needed |
| Player in the deep rooms | Any | Walks, never swims | N/A |
| Player in the lake or river | Any | Swims as today, no seam | N/A |
| Prisoner spoken to | Player outside, NPC inside a cell | Focus and talk work, nobody gets through | N/A |
| Piece moved, place command rerun | Built | The piece stays, its spots follow | N/A |
| Fixed shell moved | Built | Command refuses, nothing changed | Names the piece |
| Model, parts file or material missing | Any | Nothing changes | Names what is missing |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Fort/models/fort walls/Source~/fort_keep.py` -- `underkeep()`, `barred_opening()`: the bars become a gate; its stone helpers are the library for the new rooms
- `Assets/_Game/Editor/World/FortKeepBuilder.cs` -- holes, doors, restricted area and look volume to copy; the terrain run's hook
- `Assets/_Game/Editor/World/GangHouseBuilder.cs`, `RouteDoorLocks.cs` -- buried lamps, locked doors and their keys
- `Assets/_Game/Editor/World/CampGatesBuilder.cs` -- `BuildLadder`
- `Assets/_Game/Prefabs/World/Water_Volume.prefab`, scene `Environment/Water_Volume` -- one box, y −16..−2, whole valley; Not Walkable volumes `NotWalkable_West` / `_East`
- `Assets/_Game/Scripts/Player/PlayerSwimming.cs` -- takes the highest surface of all boxes touched, so boxes may abut
- `Assets/_Game/Scripts/World/InteractionSystem.cs` -- `_occlusionMask` is Default: a solid collider over the bars blocks a talk

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Fort dungeon/refs/` -- massing captures U1–U8, 1920 × 1080 -- inputs of the artworks
- [x] `Assets/_Game/Art/Environment/Camp/FORT_DUNGEON_CONCEPTS.md` -- place, questions, how to generate, template, views, build brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks judged; pipeline and pieces agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Fort/models/fort dungeon/Source~/build_fort_dungeon.py` -- both levels, model and parts file
- [x] `fort_keep.py`, `FortWalls.prefab` -- the barred opening becomes a gateway; nothing else moves
- [x] `Assets/_Game/Editor/World/FortDungeonBuilder.cs`, `Area1TerrainBuilder.cs` -- prefab; place command (hole, doors, locks, areas, look, spots, dry pocket); hole cut again on a terrain run
- [x] `Assets/Tests/EditMode/FortDungeonPrefabTests.cs` -- doorways, steps, bar gaps, ladder, lamps, boxes inside rooms, pocket dry and sealed under ground, malformed parts file
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- place, capture the sculpt, rebake, save
- [x] `Assets/_Game/Art/Artworks/Starting area/Fort dungeon/built/` -- every view, in Play
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, a prefab `CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `spatial-design.md` layers, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given both keys, when the player goes archway → gate → hall → deep post → workroom → ladder → turnkey's room, then the loop closes without a jump.
- Given the bailey stair, when an agent is sent from the bailey to the deep post, then its path is complete.
- Given the camp square, when the player looks at the fort, then nothing new shows above the walls.

## Spec Change Log

- **2026-12-30, phase 1.** Captures rendered in Blender by `Art/Environment/Fort/models/fort dungeon/Source~/dungeon_massing.py`
  (not in a task line). Found while drawing: the open slot in the cell bars must be 1.38–1.88 m above the floor, or it cuts a
  face; the deep door goes at the foot of the stair. Exact sizes: `FORT_DUNGEON_CONCEPTS.md` → *Build brief*.
- **2026-12-30, artworks.** U1–U8 generated by Claude in Tripo Studio at the user's request: Nano Banana 3, 160 credits, no retry. Verdicts,
  the ten answers and the build plan are proposed in `FORT_DUNGEON_CONCEPTS.md`; pause 1 stays open until the user agrees them.
- **2026-12-30, pause 1 closed.** The user agreed all proposals and asked for the model only: no Unity work, no scene.
- **2026-12-30, model.** Both levels built and checked in Blender: 59,564 triangles of 60,000. Also written, not in a task line:
  `Source~/dungeon_views.py` (renders and checks). Differences from the brief: `FORT_DUNGEON_CONCEPTS.md` → *The model*. Not checked: anything
  that needs Unity (NavMesh, real doors and locks, lantern light in Play).

- **2026-12-30, prefab, tests and scene.** The user asked for the prefab, then to go all the way into the scene. Files not in a task line: `WaterPocket.cs`, the
  key-only lock (`Lockable`, `LockpickRules`, `DoorSystem`, `ContainerSystem`), `BuriedLight._reachDown` with `SiteLights.Bury`, the `FortDungeon` site of
  `SiteInteriors`, `Look_FortDungeon`, `M_Fort_WornBand`, three key items. `FortWalls.prefab` was edited in place, not rebuilt: a rebuild renumbers it
  and the scene loses references.
- **2026-12-30, light.** The dungeon got its own look and 28 weak lights without shadows: with the lanterns alone a prisoner couldn't be seen through the bars.
- **2026-12-30, not built.** The worn line and the grass at the shelter: the cobbled road already passes its door.
- **2026-12-30, checks.** 71 walks with a player-sized body between the ways in and the 33 spots, both ways, none stuck (doors taken out of the way);
  the ladder climbed by the real player and the closet's latch lifted; the deep door stays shut without its key; no water in the deep level; 323 EditMode tests pass. Not tested:
  a talk through the bars with a real NPC, and trespass with a guard watching (nobody stands there yet).
- **2026-12-30, pause 2, first verdict: "bring it closer".** Stone, cell straw, blankets and workroom lamps reworked; 57,372 triangles. Files not in a task
  line: `Source~/make_dungeon_textures.py`, `T_Fort_Dungeon*`, `M_Fort_Dungeon*`, `M_Fort_LanternFlame`. Rooms, doors, spots and colliders are as before, but for
  the lamp stands' box. The new bake showed two faults, fixed: loose straw cut seven prisoners' spots off, and the walk ran through the lamp stands (from the first build).
  NavMesh baked again: 33 dungeon spots and 183 camp spots on it. The 71 walks were not run again.
- **2026-12-30, pause 2 closed.** The user accepted the reworked look.
- **2026-12-30, review** (blind, edge cases, acceptance). No loopback. *Fixed:* restricted ground had gaps at the gateway, in the ladder shaft and at a stair seam (three
  boxes; areas rebuilt in the scene); the place command checks everything before its first change and refuses a renamed or moved dungeon and an old
  prefab; the build command checks its inputs before it makes or imports anything; the water split refuses what it can't split; stricter parts file. New tests: no gap on the ways in, ground
  over the pocket stays above the water. *Deferred:* `deferred-work.md` → Fort dungeon.
- **2026-12-30, found by walking it again.** The prisoner's place in cell N4 was cut off from its door, though on the NavMesh: a door link's end lay exactly on the
  mesh's edge. Fixed at its source, `DoorNavLink` (ends 5 cm in), which every door in the camp uses: of 34 doors, 33 can be crossed, 32 before; the last, in the quarry cleft, is an older fault.
- **2026-12-30, tested in Play.** 71 walks of 71; no body pushed or jumped out of the dungeon or through bars (528 tries); a talk with a real NPC at all eleven cells and
  lock-ups; a guard's reaction to a trespasser in the deep level; an NPC with both keys from the bailey to the deep post and back, the locked doors
  shut and locked behind them. Without the keys there is no path.
- **2026-12-30, differs from the frozen text, as agreed at pause 1:** the cells' bars and the hall's two post lanterns are fixed, not movable. Cells and lock-ups have a third
  key, and an expert can pick them. The ladder closet is too small for the NavMesh: NPCs never take the ladder.
- **Files not in a task line:** `Ladder_Iron_7300.asset`, `ItemCatalog.asset`, `DoorNavLink.cs`, `Tests.EditMode.asmdef` (reference to `Unity.AI.Navigation`).

## Design Notes

- **Depth:** the nearest visible water is about 50 m from the hill, and the ground over the pocket is nowhere below y 2.2, so a pocket at x 1.5..40, z −64..−34 never opens onto water.
- **Closed until the quests:** nobody holds the keys yet, so in normal play the deep level can't be reached before they do. That is intended: this spec builds the place only.
- **No Sites run:** it loses hand work today (`Editor/World/CLAUDE.md` → Run order). The fort's scene instance follows its rebuilt prefab.
- **Captures from Blender**, not Unity: the rooms don't exist yet, and the editor is shared with another session.

## Verification

**Commands:**
- EditMode `FortDungeonPrefabTests`, `FortWallsPrefabTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before

**Manual checks:**
- After phase 1, `git status` shows no scene or terrain change made by this work

## Suggested Review Order

**What stands in the scene**

- Entry point: checks all, then hole, dry pocket, areas, look, spots.
  [`FortDungeonBuilder.cs:740`](../../Assets/_Game/Editor/World/FortDungeonBuilder.cs#L740)

- Areas are hand-owned: only this command rebuilds them.
  [`FortDungeonBuilder.cs:814`](../../Assets/_Game/Editor/World/FortDungeonBuilder.cs#L814)

**Dry rooms under the lake's level**

- Splits the one water box into four; refuses what it can't split.
  [`WaterPocket.cs:56`](../../Assets/_Game/Editor/World/WaterPocket.cs#L56)

- A terrain run cuts the stair's hole again.
  [`Area1TerrainBuilder.cs:338`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L338)

**Doors and locks (shared code)**

- Link ends step off the mesh's edge; touches every door in the camp.
  [`DoorNavLink.cs:153`](../../Assets/_Game/Scripts/World/DoorNavLink.cs#L153)

- Key-only lock: neither skill nor lockpick opens it.
  [`LockpickRules.cs:26`](../../Assets/_Game/Scripts/World/LockpickRules.cs#L26)

- Each door's lock and fixed save id come from the parts file.
  [`FortDungeonBuilder.cs:625`](../../Assets/_Game/Editor/World/FortDungeonBuilder.cs#L625)

**Model and prefab**

- The only source of sizes and first poses.
  [`build_fort_dungeon.py:1189`](../../Assets/_Game/Art/Environment/Fort/models/fort%20dungeon/Source~/build_fort_dungeon.py#L1189)

- Cell fronts: the open slot a talk goes through.
  [`build_fort_dungeon.py:728`](../../Assets/_Game/Art/Environment/Fort/models/fort%20dungeon/Source~/build_fort_dungeon.py#L728)

- Inputs checked before any asset is made.
  [`FortDungeonBuilder.cs:295`](../../Assets/_Game/Editor/World/FortDungeonBuilder.cs#L295)

**Light**

- Weak lights without shadows, so that a prisoner can be seen.
  [`FortDungeonBuilder.cs:573`](../../Assets/_Game/Editor/World/FortDungeonBuilder.cs#L573)

- A lamp goes out for a camera on the level below.
  [`BuriedLight.cs:41`](../../Assets/_Game/Scripts/World/BuriedLight.cs#L41)

**Tests**

- Bars let a talk through and no body.
  [`FortDungeonPrefabTests.cs:254`](../../Assets/Tests/EditMode/FortDungeonPrefabTests.cs#L254)

- No gap in the restricted ground on the ways in.
  [`FortDungeonPrefabTests.cs:345`](../../Assets/Tests/EditMode/FortDungeonPrefabTests.cs#L345)
