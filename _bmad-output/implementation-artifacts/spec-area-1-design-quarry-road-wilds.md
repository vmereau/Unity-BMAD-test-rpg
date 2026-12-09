---
title: 'Area 1 design pass: the Quarry Road Wilds'
type: 'feature'
created: '2026-12-09'
status: done
baseline_commit: '1155a1cea7b8830822836a72b8d80049ea05a905'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/.claude/commands/world/design-area.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The ground between the fort hill, the lake, the farm and the quarry rise (x 45..200, z −170..15) is a flat table at y ≈ 1 with 251 trees, no landmark and nothing to find. The tutorial cave is a box on flat ground 23 m from the quarry road, and one of its spiders stands 17 m from that road.

**Approach:** Design the region at area scale and build its blockout: new terrain shapes (a scarp, a crag, a wash, knolls, denser forest), the cave moved into the scarp and dug under the ground, eight sites as massing, encounter markers by danger band, then checks from the road and the crag. Final looks come later, one site at a time, through `/world:build-site`.

## Boundaries & Constraints

**Always:**
- The quarry road and 25 m either side hold no enemy and no enemy marker.
- Terrain and forest changes go through the terrain tool and its data, then the run order (terrain → Camp Edge → Sites → camp ground tools → rebake). No hand-painted texture or hand-placed tree.
- New features use the planner's existing kinds (`zone`, `point`, `road`); numbers the planner would drop live in `docs/World/Areas/area-001/wilds.json`, keyed by feature id.
- Massing sits under tool-owned roots; enemies and markers under hand-owned roots outside `Area1_Blockout`.
- The farm stays 50 m or more from any spider; the Tooth stays natural rock, lower than the fort tower's read from the camp.

**Ask First:**
- Any Meshy call (4 concept views, 36 credits, prompts shown first).
- Any change to a site past graybox, to the quarry road's line, or to a sightline marked `exists`.
- Committing or reverting the scene changes already uncommitted when this spec started.

**Never:**
- Wolf or rat prefabs, quests, dialogue, loot tables, final art.
- `generate_image`. A terrain face used as a barrier.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected | Error handling |
|----------|---------------|----------|----------------|
| Layout has the wilds features and `wilds.json` | Terrain run | Scarp, wash, knolls, crag and forest zones are built | N/A |
| `wilds.json` missing or broken | Terrain run | Valley builds as before, without the wilds shapes | One error logged, nothing else changes |
| A wilds feature id has no entry in `wilds.json` (or the reverse) | Terrain run | That shape is skipped | Warning naming the id |
| Two terrain runs in a row | Same data | Identical heights and trees | N/A |
| `cave` feature moved | Sites run | Cave root built at the new mouth, facing out of the scarp | Refuses when the mouth is not on a slope face |

</frozen-after-approval>

## Brief

Fantasy: the ground where men who left the road ended up. Agreed 2026-12-09 (see Verdict log).

| Band | Holds | How it is told |
|------|-------|----------------|
| Road + 25 m verge | Nothing | Cut verge, Company posts, the gibbet |
| 30–60 m | Giant rats (marker) | Gnawed bones, the runaway's cold camp |
| South meadow | Wolf pair (marker) | Dragged carcass, dead worker |
| Scarp and cave | 3 spiders, brood mother (marker) | Webbed trees, bones at the mouth |

## Spatial program

| Id | Kind | Where | Notes |
|----|------|-------|-------|
| L9 | Landmark, secondary | The Tooth (140, −85), top y ≈ 32 | Seen from the road and the quarry opening |
| O6 | Overlook | Tooth top | Sees the fort's back, the lake, V2 |
| S10 | Sightline | Quarry opening (58, −6) → L9 | Needs the verge cut |
| S11 | Sightline | Road ford (95, −24) → L9 | |
| S12 | Sightline | O6 → fort tower | |

Routes: the road (190 m; beats at 25, 60, 100, 130, 170 m). Loop: road → hollow → up the wash → cave → chimney → the Tooth → down east to the road at (160, −52). Second loop: wolf meadow → farm fence → fields gate.
Layers: plain 1–3, knolls 5–8, scarp top 16–22, Tooth ≈ 32, cave floors 9 and 13 under the scarp top.

## Terrain and forest brief

| Feature id | Kind | Geometry | `wilds.json` |
|-----------|------|----------|--------------|
| `wild-scarp` | road | (128, −72) (124, −90) (122, −110) (128, −128) | foot 8, top 20, face west |
| `wild-tooth` | point | (140, −85) | height 12, radius 7 |
| `wild-wash` | road | (118, −100) (104, −78) (97, −50) (95, −24) (97, −5) (100, 10) | depth 2.5, width 8; 0 at the road |
| `wild-knoll-1..4` | point | (82, −52) (62, −95) (150, −25) (100, −140) | heights 6, 5, 7, 8; radii 16, 18, 14, 20 |
| `wild-forest-south` | zone | centre (95, −100), 110 × 110 | tree share 0.8 |
| `wild-verge` | — | 25 m from `quarry-road` | no trees within 12 m, thin to 25 m |
| `wild-noise` | zone | region box | ±0.8 m, 25 m wavelength, 0 on roads |

Clearings: hollow 8 m, cave mouth 10 m, Tooth 12 m. The old 20 m cave clearing follows the `cave` feature.

## Massing

Root `Area1_Blockout/Wilds` (Sites, `Area1Wilds`): `Gibbet` (75, −20), `BrokenCart` (125, −41), `RunawaysHollow` (100, −70), `WolfMeadow` (75, −125), `Stele` (120, 8; 1.2 × 2.4 × 8.4 m, tilted), `FishingSpot` (105, 12), `ToothCache`. Root `Cave` (rebuilt): mouth (120, −112) 3 × 2.2 m, bent tunnel 12 m, chamber 12 × 10 × 4 m at floor 9, ledge room 5 × 4 m at floor 13 with a one-way drop into the chamber, chimney scramble out by the Tooth. Terrain holes at the mouth and the chimney only. Flat colours as `/world:build-site` Step 4. Hand-owned: `Enemies/CaveSpiders` (moved), `Enemies/WildsMarkers` (`Marker_Rats`, `Marker_Wolves`, `Marker_BroodMother`).

## Code Map

- `docs/World/Areas/area-001/layout.json` -- features; `cave` moves here
- `docs/World/Areas/area-001/spatial.json` -- L9, O6, S10–S12, target `Spider cave`
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs`, `Area1TerrainMath.cs` -- `Land`, `ScatterTrees`, `TreeAllowed`, `Clearings`
- `Assets/_Game/Editor/World/Area1RemoteSites.cs` -- `BuildCave`
- `Assets/_Game/Editor/World/Area1SitesBuilder.cs` -- roots and validation
- `Tools/World/area_views.py` -- `check`, `eye`, `map`

## Tasks & Acceptance

**Phase 1 — plan (ends at a HALT):**
- [x] `docs/World/Areas/area-001/layout.json` -- add the wilds features and site points, move `cave` -- data first
- [x] `docs/World/Areas/area-001/wilds.json` -- create with the numbers above and an `_about` -- the planner drops extra fields
- [x] `docs/World/Areas/area-001/spatial.json` -- add L9, O6, S10–S12 as `candidate` -- checks
- [x] `docs/World/Areas/area-001/planner.html` -- refresh from the layout, republish -- user can move things
- [x] this spec -- record `area_views.py eye` results for O6 and S10–S12 and which depend on unbuilt ground; map into the scratchpad

**Phase 2 — build (ends at a HALT):**
- [x] `Assets/_Game/Editor/World/Area1WildsRules.cs` -- pure shape and tree rules from the two files -- testable
- [x] `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- apply the rules in `Land` and the tree scatter; cut the cave's two holes -- terrain
- [x] `Assets/_Game/Editor/World/Area1Wilds.cs`, `Area1RemoteSites.cs`, `Area1SitesBuilder.cs` -- `Wilds` root, new `BuildCave` -- massing
- [x] `Assets/Tests/EditMode/Area1WildsRulesTests.cs` -- the matrix rows -- regression
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- run order, move spiders, add markers, rebake -- scene
- [x] `Assets/_Game/Art/Artworks/Starting area/Quarry road wilds/views/` -- captures by day and at 23:00

**Acceptance Criteria:**
- Given the built region, when the player runs the road from the quarry opening to the rise, then no enemy detects them.
- Given the cave, when seen from 30 m west, then only the mouth in the scarp shows: no box or wall above ground.
- Given the ledge room, when the player drops into the chamber, then they cannot climb back up there (jump-climb run), and the chimney leads out.
- Given the rebake, when paths are tested, then the mouth, chamber, hollow and both shore spots are reachable and the farm, quarry and camp routes are unchanged.

## Phase 1 results (2026-12-09)

Plan map: `docs/World/Areas/area-001/wilds-plan.png` (today's terrain under the planned shapes). `area_views.py check`: every `exists` line unchanged.

| Line | Result | Depends on |
|------|--------|-----------|
| S10 quarry opening → Tooth (114 m) | clear with a 25 m clearing | the Tooth (not built), the verge cut |
| S11 wash ford → Tooth (76 m) | **blocked by trees** | a tree-free corridor, added to `wilds.json` (`corridors.S11`, half-width 4 m) |
| S12 Tooth top → fort tower (149 m) | clear | the Tooth (eye stands in at +13.7 m) |
| O6 Tooth top, eye y ≈ 33.7 | sees the cave mouth (34 m), V2 lookout, tithe barn, fort tower, gang house, camp square (177 m), player's hut, arrival gate, ruins (233 m), hunter's fire | the Tooth |
| Cave mouth, eye 1.7 | sees the Tooth; the camp roofs and ruins only over today's sparse trees | scarp and forest not built |

Findings: (1) the Tooth top is a stronger view than planned: it shows the camp square and the player's hut, so it works as a real vista, close to V2's; (2) the Tooth at y 32 shows from the camp square, the player's hut and the arrival gate (177–216 m, natural rock, 5 m above the fort tower's top but far behind it); (3) the published planner artifact is stale (58 of 192 features, stored copy of 2026-11-06 overrides `layout.json`): refreshing it waits for the user's word.

## Phase 2 results (2026-12-09)

Built and saved: terrain (4,477 trees; scarp foot 8 m / top 20 m, Tooth top 32.0 m, chimney exit 20.0 m), `Area1_Blockout/Cave` and `Area1_Blockout/Wilds`, the three spiders moved (two in the chamber, one at the mouth), `Enemies/WildsMarkers` (rats ×3, wolves ×2, brood mother), NavMesh rebaked (same asset name). Built map: `docs/World/Areas/area-001/wilds-built.png`. Captures: 13 views by day and at 23:00 in `Assets/_Game/Art/Artworks/Starting area/Quarry road wilds/views/`.

`area_views.py check`: every `exists` line clear; S10, S11, S12 clear; V6 Tooth top sees the camp square (177 m), fort tower, tithe barn and arrival gate. Only misses: V5 (rejected) and S3 (`check`, replaced by S3b), both as before. EditMode suite: 2852 passed (15 in `Area1WildsRulesTests`).

| Walk (5 m/s, `CharacterController`) | Result |
|------|--------|
| Camp gate → quarry road top (156 m) | 30.9 s |
| Road (95, −24) → runaways' hollow / wolf meadow / cave mouth | 9.2 s / 21.3 s / 19.3 s |
| Mouth → chamber | 5.2 s |
| Chamber → ledge room, jump-climb at the 4 m wall | fails (top reached 10.5 m of 13 m) |
| Ledge room → chimney → scarp top; and back down, dropping into the chamber | 3.5 s; 4.5 s |
| Quarry road top → Tooth foot; Tooth ledges, jumping | 9.8 s; 5.9 s to the top (walking alone fails: 1 m steps) |
| Scarp face at z −100, jump-climb | **passes** in 6.3 s (terrain faces never block, see *Climbability*) |
| Scarp top, run off the edge | lands at the foot, 10 m drop |

NavMesh: camp gate → quarry, road → chamber, exit → ledge, chamber → ledge (round by the top, 103 m), road → Tooth foot, hollow and wolf meadow all `PathComplete`.

Not tested in Play: AC 1 (no enemy detects a player on the road). The nearest real enemy is the spider at the mouth, 77 m from the road; rats and wolves are markers.

Open points for the verdict: (1) the scarp can be jump-climbed anywhere, so the chimney is a shortcut, not the only way up; (2) knoll 2 spills up to 4.7 m of height west to x ≈ 45, a metre short of the farm's edge; (3) the chimney exit shows the terrain hole's jagged edge and the flat tops of the curbs; (4) the cave has no light of its own (site pass); (5) harvestables are not placed; (6) from the Tooth top the lake is hidden by the forest north of the road; (7) two of the three tree prefabs render magenta since the `CaveOfHiddenTomb` pack was imported on 2026-12-09 12:18: its HDRP-only `S_Foliage` graph took over their materials (not part of this work; the captures show it).

## Sites queue

`cave` (footprint and levels fixed here; must hide everything but the mouth), `tooth`, `runaways-hollow`, `gibbet-and-road-dressing`, `wolf-meadow`, `stele`, `fishing-spot`. Follow-up specs: wolf prefab, rat prefab, brood mother.

## Verdict log

- 2026-12-09 — Brief agreed. Cave in the scarp, 77 m from the road. Wildlife as markers now, prefabs later. North shore strip in scope (stele and fishing spot). Four concept views after the blockout (36 credits), to be confirmed before spending.
- 2026-12-09 — Phase 1 verdict: plan accepted. The Tooth stays 12 m and becomes a full vista (V6, to be added to `spatial.json` in phase 2). Planner republished (version 1796818235-8352) and its stored 2026-11-06 layout deleted so it loads `layout.json`. The user's earlier scene changes were committed first (21b8d3be).
- 2026-12-09 — Phase 2 verdict: blockout accepted as it stands. The magenta beeches were fixed by the user. The sites will be specced one by one in other sessions; the concept paintings and the adversarial review step were not run (user closed the pass). Open points are in `deferred-work.md`.

## Spec Change Log

- 2026-12-09 — Phase 1 done (data, numbers file, spatial entries, plan map, sightline tests). Planner refresh pending the user's decision.
- 2026-12-09 — Phase 2 built. Deviations from the plan:
  - **Two sculpt files.** The stored hand sculpt flattened the old ridge by up to 20 m where the scarp now stands, and it applied over the new shapes. It is frozen as `terrain-sculpt-base.bin`, applied before the wilds shapes; `terrain-sculpt.bin` restarts empty for later hand edits. Capture is unchanged.
  - Numbers changed after the first build: scarp `crest` 22 / `blend` 30, chamber height 7, wash depth 1.8 (it reached the water level), hollow moved to (108, −68) out of the wash bed, wilds box x 62..200.
  - Cave geometry is in `wilds.json` in world metres. The chimney is a level stub through the ledge room's wall, then a ramp (`chimney.path`), 2.4 m wide.
  - Two `NavMeshLink`s (mouth, chimney top): a bake collects the terrain without its holes. A lintel block over the mouth and a sill at the chimney top close what the holes leave open.
  - A missing or unreadable `wilds.json` builds the valley without the wilds and logs one error; the cave refuses to build when its mouth is not in a face.
  - V6 Tooth top added to `spatial.json` (targets: camp square, fort tower, tithe barn, arrival gate).
  - The camp ground painter's window was put back to its stored state after a terrain run found it changed (same 777 paint and 44 grass cells captured as before).
- 2026-12-09 — Docs updated (spatial doc and `spatial.json` statuses to `exists`, site file, `Editor/World/CLAUDE.md` → Wilds, `Scenes/CLAUDE.md`, `deferred-work.md`). Status `done`.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: S10–S12 clear, every `exists` line unchanged
- EditMode tests `Area1WildsRulesTests` -- expected: pass, console free of `error CS`

**Manual checks:**
- Captures from the road (3 points), the Tooth and the cave mouth; walk times camp → cave and the loop; the jump-climb run at the ledge.
