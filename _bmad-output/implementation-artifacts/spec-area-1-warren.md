---
title: 'Area 1 Warren: concept pack, then the stacked worker quarter behind the canteen built in movable pieces'
type: 'feature'
created: '2026-12-20'
status: 'done'
baseline_commit: 'e826ae94976aca832137ddcc8c0268d0fd3a2122'
context:
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/EAST_COURT_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/EastCourt/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/WretchesShelves/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The plot behind the canteen (`TentCamp`, x −50..−22, z 9..30) is 12 copies of the one board hut, 9 graybox hovels and 7 graybox tarp bays on flat ground: no theme, no use, no height, and its south-west corner is a dead end.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender (MCP) models: **the Warren**, the camp's oldest worker quarter, stacked against the west bank (gallery, loft house, stilt hut, two bridges, a lookout over the arrival gate) round a court with the workers' drinking den, with its ground.

## Boundaries & Constraints

**Always:**
- **Plan (world x, z; ground y 0.55, flat; upper level deck y 3.05).** First poses, settled after the artworks:
  - Kept where they stand: `PlayersZone/worker-hut-02 (6)`, `(7)`, `(8)`, `(9)`, `(10)`, `(11)`, `(12)`, `(13)`.
  - Removed: `PlayersZone/worker-hut-02 (14)`–`(17)`; `WretchesCorner/worker-hut-21 (1)`–`(4)`, `(6)`–`(10)`; `worker-tarp-wretches (7)`, `(8)`, `(9)`, `(10)`, `(12)`, `(13)`, `(15)`.
  - Bank row: a plank gallery on posts along the bank's foot from (−48.9, 13) to (−44.3, 26), three huts on it, three sleeping bays under it; a log stair up from the court at its south end.
  - Lookout at (−44.4, 27.2), deck y 4.25, facing the arrival gate.
  - Loft house 4.5 × 5.5 m at (−38.6, 19.5), two floors, ridge about y 6.5; its upper room is entered from the bridges only.
  - Stilt twin hut 2.8 × 6.2 m at (−33.4, 18.9), floor on posts, a landing along its west side, a plank stair down to the south lane at (−35.4, 14.6), ridge about y 5.9.
  - Two plank bridges at z 19.5: gallery ↔ loft house, loft house ↔ the landing (2.2 m clear under each).
  - Den: an open shed 6 × 3.2 m at (−44.5, 11.2) against the inner palisade, roof under y 3; a still, casks, benches.
  - Sleeping shed 7 × 2.5 m at (−34.5, 10.8) against the inner palisade; court fire at (−42, 15.4); a straw heap to drop onto from the gallery.
  - Lanes kept open: south lane (z 13.2..15.8, alley ↔ court), middle lane (x −31.3..−29.3), west lane under the gallery's edge, back lane (z 22.3..24.2), the mouth by the gate at (−42.5, 28.5).
- **Space:** the tall pieces stand west of the arrival-gate → fort-tower line (S5); on that line and beside the inner palisade nothing rises over y 4; nothing new north of the arrival sight lane's south edge. No roof gives a way over a palisade (proved by a jump run).
- The upper level is public and walkable (stairs, gallery, bridges, lookout), with rails; den and loft are places only.
- Build quality between the huts and the east court: `M_Camp_*` on kit textures, rules of `Camp/CLAUDE.md`, kit materials never edited, kit props size- and triangle-checked. Beds a player can use are `Bed_FloorPallet`, ownerless; nothing usable is modelled.
- Doorways 2.1 × 1 m, steps under 0.3 m, on the NavMesh (1.95 m clear under decks), lanes at least 1.5 m or closed with boards. Night lights with `ClockNightLight` through `SiteLights`.
- Ownership: `TentCamp` stays hand-owned. One Blender script is the only source of sizes and of each piece's first pose; a generated prefab is placed by a place command as `TentCamp/Warren`, in **pieces the user can move, turn or switch off** (`Warren/Pieces/<name>`); a rerun keeps a piece moved by hand; gameplay objects follow the pieces as they stand.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Then rebake (`StartBakingSurfaces`, check for a `... 1.asset`) and save.
- The ground as data in `camp-ground.json` (a zone `warren`, worn lines from the built doorways, spots, clutter anchors by piece path, decal routes), laid by the existing tools in order (paint → scatter → decals), hand edits captured before every ground run, nothing changed outside the plot.

**Ask First:** any image or Meshy generation (cost and plan first); moving or re-dressing a kept hut, the canteen's fence, cart or trough, a `CampCentre` flag or an arrival `Lane`; over 60,000 triangles for the new pieces; a terrain height change or hole; raising `MAX_DECALS` (219 of 220 used) or a clutter cap (1,026 of 1,050), a new terrain layer, grass mesh, clutter mesh or decal texture.

**Never:** loot, locks, owners, sellers, drink items, NPCs, routines, dialogue or quests for the Warren; a restricted area; the Wretches' Shelves, the canteen, the arrival gate; cutting the west bank; invisible walls; `generate_image` / OpenRouter; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand; the URP Decal feature; colliders on clutter; hand-placed pieces under `CampGroundClutter` / `CampGroundDecals`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First place run | Plot as today | Listed huts, hovels and tarps removed, `Warren` placed, kept huts untouched | One undo step, no save, no bake |
| Rerun | Warren placed | Same poses, no duplicates, no new assets | N/A |
| Piece moved by hand, then rerun | A piece under `Pieces` moved | Piece stays; its floor beds and goods follow it | N/A |
| Model, parts file or material missing | Bad input | Nothing in the scene changes | Error naming what is missing |
| Upper level walk | Player and an agent | Both reach gallery, bridges, landing and lookout by either stair | Not Walkable volumes on rails, roofs, furniture |
| Wall jump | Held jump from every roof and the lookout | No palisade crossed | Lower or move the piece |
| Ground rerun | Same data and scene | Identical paint, grass, clutter, decals | Refuses on uncaptured hand edits |
| Clutter anchor path gone | A piece renamed or removed | Rest placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/east court/Source~/build_east_court.py` -- hut family on the one wood, `piece` / `end_piece`; the library to load
- `Assets/_Game/Art/Environment/Camp/models/wretches shelves/Source~/build_wretches_shelves.py` -- decks on bark posts, stairs, rails against a bank, ground capture
- `Assets/_Game/Editor/World/EastCourtBuilder.cs`, `WretchesShelvesBuilder.cs`, `GuardPostBuilder.cs` (`BuildPiece`) -- prefab builder and place command to copy
- `Assets/Tests/EditMode/EastCourtPrefabTests.cs` -- the test shape
- `docs/World/Areas/area-001/camp-ground.json` -- ground data (the plot is outside every zone today)
- `docs/World/Areas/area-001/spatial.json` -- S5 crosses the plot; a new overlook goes here

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Warren/refs/` -- seven captures N1–N7 with massing shapes, nothing saved in the scene -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Camp/WARREN_CONCEPTS.md` -- place, questions, how to generate, template, views, build brief, empty verdict log; pointer in `Camp/CLAUDE.md` -- the concept pack
- [x] `docs/World/Areas/area-001/spatial.json` -- overlook `O9` Warren lookout as `candidate` -- the space
- [x] **Pause:** the user generates and judges the artworks; verdicts, pipeline and piece list agreed

**Execution (phase 2):**
- [x] `Assets/_Game/Art/Environment/Camp/models/warren/Source~/build_warren.py` -- models, parts file, pieces -- only source of sizes
- [x] `Assets/_Game/Editor/World/WarrenBuilder.cs` -- `Tools/World/Build Warren Prefab` and `Place Area 1 Warren` -- placement
- [x] `Assets/Tests/EditMode/WarrenPrefabTests.cs` -- doorways, walk surfaces, pieces, lights, lanes, malformed parts file -- the matrix
- [x] `docs/World/Areas/area-001/camp-ground.json` -- zone, lines, spots, anchors, routes; then paint, scatter, decals -- the ground
- [x] Scene run, rebake, captures by day and at 23:00, **pause**, play test (walks, jump run), docs (`Prefabs/World/Warren/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, spatial doc, root index)

**Acceptance Criteria:**
- Given the built Warren, when the player walks from the canteen alley to the arrival gate through the court, then the way passes under a bridge and is never narrower than 1.5 m.
- Given the arrival gate's eye, when looking at the fort tower, then the keep above its wall-walk shows clear of every Warren roof.
- Given the lookout, when looking north, then the arrival gate and the lane to the square are in view.
- Given 23:00 in Play, when standing in the court, then the fire, the still's glow and the bridge lantern are lit and nothing else is.

## Verification

**Commands:**
- Unity EditMode tests `WarrenPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: pass
- `python Tools/World/area_views.py check` -- expected: S2, S5, S6 clear

**Manual checks:**
- Top-down capture: no worn line or decal through a wall; every lane 1.5 m or closed.
- Capture from the arrival gate's eye: tower clear over the roofs.

## Spec Change Log

- **2026-12-20, phase 1 (concept pack).** Captures N1–N7 taken with massing shapes (nothing saved in the scene),
  `WARREN_CONCEPTS.md` written, overlook `O9` added as `candidate` (also in `spatial-design.md`'s table). First poses
  that differ from the frozen plan, all inside it in kind, recorded in the doc's build brief:
  - stilt twin hut at (−32.4, 19.4) instead of (−33.4, 18.9), its plank stair along its south gable (foot at
    (−31.4, 15.7)); south lane z 13.2..15.2, middle lane x −31.0..−29.0;
  - den at (−42.3, 11.2) instead of (−44.5, 11.2); court fire at (−41.2, 14.6); the bridge lantern on the west
    bridge; the lookout at (−43.26, 27.69), with the mouth by the gate passing under it;
  - the gallery's ends as built from the bank frame: (−48.4, 16.4) → (−45.2, 26.8).
- **Survey miss, found at the captures (open, for the user):** a hand-placed `Area1_Blockout/Latrine (1)` stands at
  (−47.4, 15.3), under the planned gallery, with `worker-tarp-wretches (11)` and `(14)` beside it (not in the frozen
  removed list). The massing replaces them with a small latrine corner at (−47.5, 10.0) behind the den's end wall.
  Moving a neighbour is Ask First: asked at the phase-1 pause.
- **2026-12-20, decided by the user:** the latrine moves to the south-west corner behind the den (as in the
  captures); `Latrine (1)` and `worker-tarp-wretches (11)`, `(14)` join the removed list. The build fits the corner
  to the bank's foot.
- **2026-12-20, artworks and second decision.** The user generated N1–N7 with their own tool (no credits spent
  here) and judged them: N1, N3, N4, N5, N6 kept, N2 and N7 failed and dropped. Verdicts, the nine answers and the
  pipeline are in `WARREN_CONCEPTS.md` → Verdict log. Agreed: build as proposed; caps may rise by up to 20 decals
  and 80 clutter pieces (Ask First item answered).
- **2026-12-20, phase 2 first build (before the second pause).** Built: `build_warren.py` (14 pieces, 43,120
  triangles, 9 floor beds), `WarrenBuilder` (prefab + place command), `WarrenPrefabTests` (8 tests), the scene run
  (23 graybox objects removed, `TentCamp/Warren` stood at (-38, 0.5, 19)), two rebakes (no `... 1.asset`), the
  ground, captures by day and at 23:00 in Play (`Warren/built/`). Deviations from the brief:
  - Huts on the upper level use the east court shell (eave 2.5 m over their floor: a 2.1 m doorway does not fit
    under the brief's 2.0 m eave), so roofs stand 0.3-0.6 m higher than briefed. S5 checked on the build: the fort
    tower is clear from the arrival gate down to y 14.
  - Lookout moved out of the bank to u 13..15.6, v 1.1..4.1 (floor y 4.3, eye 6.0); it overhangs the eave of kept
    hut `(13)`. There is no walk under it to the arrival gate: the way north is the middle lane.
  - West bridge lands at gallery u 5.75..7.3; bridges 1.4 m wide; the plank stair has a head platform and runs
    along z 15.7. The stair painted from the loft's upper door (N4) is not built.
  - Ground 0.44-0.60 instead of a flat 0.55 (root at 0.5, pieces offset by a few centimetres). No ground capture
    file: the bank is not cut, its foot was sampled.
  - Found by the walk check: the log stair's foot was closed in by the den. Den and shed moved east and set end
    to end (`Gap_DenShed` dropped: 14 pieces, not 15), fire and seats moved, so the stair opens onto the court.
  - Caps: `CampClutterRules.MAX_TOTAL` 1050 -> 1130, `CampDecalRules.MAX_DECALS` 220 -> 240 (the user's +80 /
    +20). Placed: 1,052 clutter pieces (+26), 239 decals (+20). `CampClutterRulesTests.Parse_RefusesBrokenData`
    now breaks the total with 1200.
  - Three clutter pieces at the Stoneworks changed id in the scatter (`c537_500.chips0`, `c536_502.stone0`,
    `stoneworks-stacks.stone1` replaced by neighbours): the scene there had been changed by hand since the last
    scatter. Not caused by the caps (raised so no site loses a piece to them).
  - Open: the game's `Bed_FloorPallet` is about 23,900 triangles; nine of them add 215,000 to the scene. Not a
    Warren model, but worth a lighter bed (deferred, the user's call).
  - Files not named in a task: `CampClutterRules.cs`, `CampDecalRules.cs`, `CampClutterRulesTests.cs`,
    `camp-clutter-edits.json`, `camp-ground-edits.bin`, `StartingTownTerrain.asset`, the NavMesh asset,
    `Prefabs/World/Warren/Warren.prefab`, `models/warren/Warren.fbx` + `Warren.json`.
- **2026-12-20, second pause and play test.** The user looked at the built captures and said "Finish it". Play
  test by the edit-mode walker (not walked by hand): every stop reached; both stairs walked up and down; the log
  stair is stepped on from the east of its foot only (the latrine's screen stands 0.2 m south of it: logged in
  `deferred-work.md`, not changed). Held-jump runs from the lookout (three ways), the gallery (two), the stilt
  landing and the shed all ended inside the camp. Tests after the last change: `WarrenPrefabTests` 8,
  `CampClutterRulesTests` 11, `CampDecalRulesTests` 18, `CampGroundRulesTests` 14, all passing.
  Docs: `Prefabs/World/Warren/CLAUDE.md` (new), `Editor/World/CLAUDE.md`, `Scenes/STARTING_TOWN.md`,
  `WARREN_CONCEPTS.md` (As built), `GROUND_CONCEPTS.md`, `Camp/CLAUDE.md`, `Prefabs/CLAUDE.md`, root `CLAUDE.md`,
  `spatial.json` + `spatial-design.md` (O9 built at (-42.3, 27.4), eye 6.0; `area_views.py check` clean),
  `deferred-work.md`.
- **2026-12-20, review.** One independent adversarial pass over the builder, the tests and the script (read-only):
  nothing serious. Patched: the doorway test now probes the stilt hut's second door (its header is numbered `_2`);
  the place command checks, before it removes anything, that the prefab holds every piece of the parts file and
  that every kit prop of the goods exists (`WorkerHutKitBuilder.KitPath` made internal for it). Rerun after the
  patch: 8 tests pass, 14 pieces unmoved, 9 beds, scene saved. Not taken, logged in `deferred-work.md`: no
  hand-pose restore round `SaveAsPrefabAsset` in `Build` (not reproduced; piece names are unique); a graybox
  object switched off is not found by the removal; no `try` / `finally` round the undo group; the tests do not
  measure tread rise, stair / deck overlap or lanes; `TryRead` does not validate `doors`; the name numbering
  does not check for an authored `_2`.
