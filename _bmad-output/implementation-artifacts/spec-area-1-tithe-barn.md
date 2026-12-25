---
title: 'Area 1 tithe barn: concept pack, then the barn as movable pieces (farm site 1 of 4)'
type: 'feature'
created: '2026-12-25'
status: 'done'
baseline_commit: '0b6580d0'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/FARM_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The camp's main grain store is a sealed graybox box on grass, and the farm round it has no look of its own.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then artworks (Tripo Studio, Claude in Chrome) and their verdicts. Then the build, from kit assets and Blender models, with a builder the three later farm sites reuse.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-25; world x, z). The user asked for an autonomous run with the recommended option at each pause; the choices are logged for them to check afterwards.
  - Farm: harvest under way. Company buildings (barn, manager's house) on rubble, squared timber, grey shingle; the field gang's sheds of poles and wattle under thatch.
  - **Barn** on its graybox plot, (1, -84), 16 x 8 m: rubble foot, upright boards, raking props, an owl hole in each gable, ridge under y 9 (the fort's ground is at y 10).
  - **Cart doors** south, 4 x 3.6 m, two leaves that fold flat outside: open 06-20, shut by night, from the game clock.
  - **Inside:** cart bay in the middle; bins, sacks and Pell's counting table west; sheaves east under a loft with a ladder.
  - **Back hatch** north, a full-height plank door barred from inside. The existing latch opens it from within, and it then stays unbarred.
  - **Outside:** cart of sheaves, sacks, rain cask; the tally post (board, scythe rack, water barrel) with the only night light.
- The inside is the Company's at every hour; the yard is free. The doors never shut on the player or an NPC in the doorway.
- Clear: the space before the cart doors (Venn 00-03, both triggers) with no lamp there; FarmWatch's lane behind the barn; the walk round the west corner; the gate track.
- Doorways at least 2.1 x 1 m, steps under 0.3 m, on the NavMesh. `M_Camp_*` materials, kit materials never edited.
- Pieces the user can move by hand under the Sites-owned `Farm`; one Blender script is the only source of sizes; saved hand edits win; the graybox stays as fallback; restricted areas are hand-owned once built.
- The ground is data in `camp-ground.json`, laid after the build, within the caps, nothing changed outside the plot. NavMesh rebaked, scene saved.
- Artworks only while they cost no credits.

**Ask First:** Any generation that costs credits. More than 60,000 triangles. Terrain changes. Moving a neighbour. Raising a cap; a new terrain layer, clutter mesh or decal texture.

**Never:** Loot, new NPC routines, dialogue, quests. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter; invisible walls. A commit without the user's word.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefab and materials present | Graybox barn, cart, sacks and tally replaced once, the rest of the farm untouched; same poses | N/A |
| Model, parts file or material missing | Any | Graybox barn as today | Error names what is missing |
| 20:00, doorway clear | Doors open | They swing shut, colliders block, agents path round | N/A |
| 20:00, player in the doorway | Doors open | They wait, then shut | N/A |
| Sleep or load across 06:00 / 20:00 | Any | Doors stand right for the hour at once | No clock: doors stay open |
| Player inside after 20:00 | Hatch barred | "Lift the latch" opens it; it stays unbarred, saved | N/A |
| Player outside, hatch barred | Any hour | Barred prompt, cannot be picked | N/A |
| Player seen inside | Any hour | Trespass | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1Farm.cs`, `Area1SitesBuilder.cs` -- the graybox and its owner
- `Assets/_Game/Editor/World/TimberYardBuilder.cs`, `GuardPostBuilder.cs`, `CampGatesBuilder.cs` (ladders) -- the pipeline to copy
- `Assets/_Game/Scripts/World/DoorInteractable.cs`, `DoorLatch.cs`, `Lockable.cs`, `ClockNightLight.cs` -- hatch and clock patterns
- `Art/Environment/Camp/models/timber yard/Source~/build_timber_yard.py` -- modelling library

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Artworks/Starting area/Camp/Farm/refs/` -- seven captures with massing, scene reloaded unsaved
- [x] `Art/Environment/Camp/FARM_CONCEPTS.md` -- shared farm plan, then the barn's place, prompts, views, brief, verdict log
- [x] Artworks generated and judged

**Execution (phase 2):**
- [x] `Art/Environment/Camp/models/farm/Source~/farm_lib.py`, `build_tithe_barn.py` -- FBX and parts file
- [x] `Assets/_Game/Scripts/World/ClockDoors.cs` -- leaves turned by the hour, pure rules tested
- [x] `Assets/_Game/Editor/World/FarmBuilder.cs`, `Area1SitesBuilder.cs` -- prefab, seating, fallback, place command
- [x] `Assets/Tests/EditMode/FarmPrefabTests.cs`, `ClockDoorsTests.cs` -- the matrix rows a test can hold
- [x] `StartingTown.unity`, `camp-ground.json` -- placed, rebaked, ground laid, saved
- [x] `Artworks/Starting area/Camp/Farm/built/` -- every view, the night one in Play
- [x] Docs -- as built, prefab `CLAUDE.md`, world tools, site file, indexes

**Acceptance Criteria:**
- Given the built barn, when an agent paths from the fields gate to the doors, the tally and behind the barn, then each path is complete.
- Given 00-03 in Play, when the player walks to Venn, then `BarnDoorTrigger` fires as before.
- Given the fort ramp, when the player jumps, then no way leads onto the barn's roof.

## Spec Change Log

- **2026-12-25, autonomy.** The user asked for the four farm sites in one run, with the recommended option at every pause, and checks
  afterwards. The two pauses of phase 1 and 2 were therefore not held.
- **Artworks.** T1, T7 and T3 generated in Tripo Studio (20 credits each, approved), kept. T2, T3b, T4, T5 and T6 built without one.
- **Deviations.** The latch reads "Lift the bar", as what it lifts is a bar. **Not met: "no way leads onto the barn's roof"**: a running
  jump from the lip of the fort's ramp lands on the north eave (simulated against the scene's colliders). The roof leads nowhere; closing it means a
  tall barrier along the ramp, a neighbour. Left for the user.
- **Review** (blind, edge-case, acceptance; one pass). Patched: a static-initialisation ring between `SiteInteriors` and
  `FarmBuilder`; the doors checked the doorway only when they began to swing, and saw no NPC at all (now by position, all
  through the swing, leaves included); a load near closing time decided before the player was back in place; the hatch's bar stayed across the
  open doorway; a rehung hatch lost its latch; one unusable site blocked the whole place command; one lost material sent all four sites back to
  graybox; a stale prefab's doors passed as current. Kept as a limit: an NPC shut in at 20:00.

## Verification

**Commands:**
- EditMode `FarmPrefabTests`, `ClockDoorsTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: pass, no `error CS`

## Suggested Review Order

**Four prefabs, one builder**

- The four sites: what each replaces, needs and lights.
  [`FarmBuilder.cs:72`](../../Assets/_Game/Editor/World/FarmBuilder.cs#L72)

- One site that fails falls back alone.
  [`FarmBuilder.cs:625`](../../Assets/_Game/Editor/World/FarmBuilder.cs#L625)

- Settles hatch, area, furniture and herd from the pieces as they stand.
  [`FarmBuilder.cs:679`](../../Assets/_Game/Editor/World/FarmBuilder.cs#L679)

**Doors of the barn**

- Clock decides; nobody is shut on, by position.
  [`ClockDoors.cs:89`](../../Assets/_Game/Scripts/World/ClockDoors.cs#L89)

- Player and conscious NPCs, without colliders.
  [`NpcDoorUser.cs:249`](../../Assets/_Game/Scripts/World/NpcDoorUser.cs#L249)

- A bar is a lock nothing opens from outside.
  [`Lockable.cs:33`](../../Assets/_Game/Scripts/World/Lockable.cs#L33)

- The bar disappears once lifted.
  [`DoorLatch.cs:65`](../../Assets/_Game/Scripts/World/DoorLatch.cs#L65)

**Models**

- Shared thatch, wattle and crops.
  [`farm_lib.py:174`](../../Assets/_Game/Art/Environment/Camp/models/farm/Source~/farm_lib.py#L174)

- Barn sizes, doors and the box that must be clear.
  [`build_tithe_barn.py:174`](../../Assets/_Game/Art/Environment/Camp/models/farm/Source~/build_tithe_barn.py#L174)

- The house and its furniture.
  [`build_managers_house.py:222`](../../Assets/_Game/Art/Environment/Camp/models/farm/Source~/build_managers_house.py#L222)

**Tests and data**

- The layout as built: ways, doorways, heights, doors.
  [`FarmPrefabTests.cs:19`](../../Assets/Tests/EditMode/FarmPrefabTests.cs#L19)

- Farm zones, worn lines and ruts.
  [`camp-ground.json:39`](../../docs/World/Areas/area-001/camp-ground.json#L39)
