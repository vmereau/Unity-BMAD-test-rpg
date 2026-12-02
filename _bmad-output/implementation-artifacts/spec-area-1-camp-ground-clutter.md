---
title: 'Area 1 camp ground clutter: stones, rubble, chips, straw and charcoal scattered by rules in the camp ground zones'
type: 'feature'
created: '2026-12-02'
baseline_commit: '8b9ad430'
status: 'done'
context:
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-camp-ground-pass.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The painted camp ground (spec-area-1-camp-ground-pass) has no loose matter: the accepted artworks (G5 the
reference; verdict answer 4) show small stones at rock feet, on the quay shelf and in the gateway, chips and bark by cut
wood, straw by goods and walls, ash and charcoal round fires. The ground still reads as clean paint.

**Approach:** One editor command scatters small kit meshes as collider-free GameObjects under its own scene root, placed
by rules from `camp-ground.json` (zones, lines, spots, plus a new `clutter` block of anchors and areas) and the same
scene measures as `CampGroundPainter`. The user's moves, deletions and additions are kept by an own capture file.

## Boundaries & Constraints

**Always:**
- **Where:** only inside the camp ground zones (starting corner, dock shelf, dock bank). Rule sources: rock and cliff
  feet (camp `SM_Rock*` per `BrokenStretchBuilder.IsCampRock`, cells next to the Rock layer), Stony-layer ground (shelf,
  gateway, waterline), wall feet; authored **anchors** (fires, cut wood, goods: scene paths) and **areas** (broken
  stretch, gateway) in the `clutter` block. Never on covered or enclosed cells, inside a collider, on low props, below the
  water top, or on the escort lanes' centre lines.
- **Kinds and meshes (kit, size-checked, kit materials never edited):** stones and pebbles = `SM_Stone_Small_A_*`
  (pebbles scaled 0.3–0.5); rubble = `SM_Debris_A/B/C` scaled ≈ 0.12–0.2 (≈ 1 m heaps) at rock and cliff feet and in the
  broken stretch; `SM_BrickDebris_*` only if the look test passes; chips = the broken stretch's `Chips` mesh, bark/twigs =
  `SM_Stick_*` scaled ≈ 0.25; straw = `SM_Hay_02a` scaled ≈ 0.35 (as hut floor straw); charcoal and ash = small kit stones
  with two **own** materials (near-black charcoal; pale grey ash, flattened).
- **Own lightweight prefabs** in `Art/Environment/Camp/Clutter/`: one kit LOD mesh each, no collider, a cull distance
  that keeps stones visible to ≈ 20 m and patches to ≈ 35 m (the kit LOD groups cull a 20 cm stone at ≈ 6 m).
- **Count ≈ 600** in total (≈ 350 stones and pebbles, 25 rubble heaps, 40 chip patches, 40 straw patches, ≈ 10 charcoal
  and ash pieces per fire), capped per kind in the data file; the run logs counts and triangles per kind.
- **Placement:** on the terrain height, tilted to its normal, seeded and deterministic (same file + scene = same pieces,
  same ids). Each piece has a stable id from its source (cell or anchor) and slot.
- **Hand edits:** `Capture Area 1 Camp Clutter Hand Edits` stores moved, deleted and added pieces (prefab + transform) in
  `docs/World/Areas/area-001/camp-clutter-edits.json`; a scatter puts them back and **refuses while edits are
  uncaptured**, like the painter. A malformed data or edits file changes nothing and logs what is wrong.
- **Ownership:** `Tools/World/Scatter Area 1 Camp Clutter` replaces only the scene root `CampGroundClutter` (outside
  `Area1_Blockout`). The root is ignored by the painter's measures (no grass blocked) and carries a `NavMeshModifier`
  that ignores it from builds (no rebake). Static batching on.
- **Pause** after the first full scatter: G1, G4 and G5 captures (same poses and light as `built/`) beside the artworks,
  for the user's verdict before tuning and docs.

**Ask First:** more than ≈ 900 pieces; a mesh not already in the project; a new decal or terrain layer; editing any
kit asset; calling the scatter from `Build Area 1 Terrain`.

**Never:** decals, ash rings painted into the terrain, cart ruts, puddles (ground decals spec); clutter outside the
zones; colliders on clutter; changing heights, paint or grass; touching `Area1_Blockout` roots or `hand-edits.json`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First scatter | Valid file, painted terrain | Root built, ≈ 600 pieces, edits file written | N/A |
| Rerun | Same file and scene | Identical pieces, ids and transforms | N/A |
| Hand move / delete / add, captured | Live root differs, captured | Next scatter keeps them | N/A |
| Uncaptured hand edits | Live root ≠ last scatter | Nothing changes | Error: capture first |
| Hut or prop moved | Scene changed | Pieces follow the new measures | N/A |
| Anchor path missing | Data names a gone object | Other kinds placed | Warning naming the anchor |
| Broken data / edits file, missing prefab | — | Nothing changes | Error naming the problem |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/CampGroundPainter.cs` -- `Measure` (wall band, cover, enclosure), `Solid`, `LowProps`, `IgnoredRoots`: share them, add the clutter root to the ignore list
- `Assets/_Game/Editor/World/CampGroundRules.cs` -- `TryParse`, `ZoneShare`, `Hash`, `Noise`, layer indexes
- `Assets/_Game/Editor/World/CampGroundEdits.cs` -- capture / guard / atomic save precedent
- `Assets/_Game/Editor/World/BrokenStretchBuilder.cs` -- `IsCampRock`
- `docs/World/Areas/area-001/camp-ground.json` -- zones, lines, spots; gets the `clutter` block
- `Assets/_Game/Editor/World/CampGroundCapture.cs` -- new: edit-mode captures of G1–G6 with the refs' temporary sun and ambient (used for the pause)
- `Assets/_Game/Art/Environment/Camp/models/broken stretch/BrokenStretch.fbx` -- `Chips` mesh
- Scene anchors: `HomeYardDressing/Fire`, `WretchesCorner/Fire`, `BrokenStretch/FireBasket`, `DockGate/BrazierFire`, `HomeYardDressing/WoodCorner`, `MateHut/Kindling`, `BrokenStretch/NewLog_*`, `Warehouse/QuayGoods`, `Camp/Quayside` barrels and crates

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/Environment/Camp/Clutter/` -- look test of kit candidates in G1/G4/G5, then own prefabs and `M_Camp_Charcoal` / `M_Camp_Ash` -- the art
- [x] `Assets/_Game/Editor/World/CampClutterRules.cs` -- pure: parse the `clutter` block, candidates per cell and per anchor/area, kind caps, stable ids, seeded transforms -- testable without a scene
- [x] `Assets/_Game/Editor/World/CampClutterEdits.cs` -- diff live vs last scatter, apply, hash, atomic save, strict load
- [x] `Assets/_Game/Editor/World/CampClutterScatter.cs` -- menu commands (scatter, capture): validate everything first, measure with the painter's code, build the root, apply edits, log counts and triangles
- [x] `Assets/_Game/Editor/World/CampGroundPainter.cs` -- expose the measures; ignore `CampGroundClutter`
- [x] `docs/World/Areas/area-001/camp-ground.json` -- `clutter` block: caps, densities, anchors, areas
- [x] `Assets/Tests/EditMode/CampClutterRulesTests.cs`, `CampClutterEditsTests.cs` -- matrix cases, nothing outside zones or on covered cells, caps held, ids stable, malformed files refused
- [x] Scene: scatter, G1/G4/G5 captures, **pause**, tune, then docs (`Editor/World/CLAUDE.md` tool row, run order, Camp clutter section; `GROUND_CONCEPTS.md` → As built; deferred-work entry closed)

**Acceptance Criteria:**
- Given the scattered camp, when G1, G4 and G5 are captured, then clutter sits where the verdict's answer 4 puts it, small (a few cm to ≈ 1 m heaps) and flat on the ground.
- Given the scene, when paint, grass and NavMesh are compared before and after, then nothing changed.
- Given a camp view, when the frame time is compared with the clutter root on and off, then it costs under ≈ 1 ms.

## Design Notes

GameObjects, not terrain details (Valentin, 2026-12-02): details are random per 1 m cell, can't sit at a fire ring and
can't be moved one by one, and the painter owns the detail prototypes. Own capture, not the Hand Edits window: it keeps
added pieces and survives count changes that would renumber generated names. The scatter reads the live alphamap, so
hand-painted Stony ground gets stones too. A terrain run doesn't call it: after a terrain or Sites run in the zones,
rerun the scatter (captured moves keep their absolute transforms).

**As built (2026-12-02, accepted by Valentin on the G1/G4/G5 captures):** 386 pieces after review (stone 157, pebble
160, rubble 8, chips 6, bark 10, straw 7, charcoal 21, ash 17), 101k triangles at full detail. Below the ≈ 600 target: the rules stop
at cover, walls and low props, and the user accepted the count. Deviations from the plan:
- Anchor and area pieces only need to be inside the zones' outer window (the broken stretch lies in the gap between
  the starting corner and the dock shelf); cell pieces still need zone share ≥ 0.4.
- Cover is tested 0.3–2.5 m overhead, not the painter's 9 m: the warehouse ramp high over the shelf hid half of it.
  Anchors marked `underCover` (fire basket, brazier) skip it, and enclosure is tested for cell pieces only: an
  anchor's litter belongs at the anchor wherever it stands.
- Sizes and counts as tuned: pebbles scaled 0.2–0.38, rubble 0.1–0.15 (heaps ≈ 0.7–1.4 m), chips cap 30, 21 fire
  pieces per yard fire (12 charcoal, 9 ash), stones + pebbles capped at 380. Wall-foot straw and chips are weighted by
  Stony (litter by walls on the shelf and in the gateway, not on packed yard earth). Pebbles vanish at ≈ 7–12 m
  (stone prefabs' cull).
- The quay deck covers most of G4's shelf, so the shelf strip got three areas (`quay-shelf-west/middle/east`) and the
  gate path one; `QuayGoods` stand on the deck and are not anchors (the shelf's `CellarGoods`, `HoistGoods` and the
  quayside barrels and crate are).
- The dock gate fire anchors on `DockGate/Model/Brazier` (`BrazierFire` has no mesh); fires take a `footprint` override
  (their bounds include benches and logs).
- Ash and charcoal materials are matte (no ORM map, metallic 0, normals 0.3): with the kit map, ash flakes read as glass.
  Ash is a dark grey tint (0.45), not pale.
- Stones got an own tinted material (`M_Camp_ClutterStone`): the kit stone read white on the mud.
- Review patches: the root carries a stamp of the file's `placedHash` (scene and file from different scatters are
  refused), the "uncaptured edits" test uses the capture's tolerances (not the rounded hash), the new root is built
  before the old one is destroyed, the live root is read strictly (loose objects, nested or switched-off pieces, a
  duplicate or reparented root are refused), pieces over terrain holes are dropped (3 over the warehouse cellar),
  anchor and area ids are restricted so piece ids can't collide, the cell densities' sum per kind is checked, the
  cap's rank depends on the seed, the edits file is swapped in with `File.Replace`.
- Frame cost, edit-mode `Camera.Render` alternating the root on and off (1280×720, 30 renders each): minimum +0.07 ms
  (G1), −0.47 ms (G5), +0.17 ms (G4); medians +0.17 / +0.4 / +1.1 ms, within the editor's noise. Not profiled in Play.

## Verification

**Commands:**
- Unity Test Runner, EditMode `CampClutter*`, `CampGround*` -- expected: all pass

**Manual checks (if no CLI):**
- `read_console` after scatter and rerun: no errors; rerun gives identical root; G1/G4/G5 captures beside the artworks

## Suggested Review Order

**Scatter flow and its guards**

- Entry point: guards, compute, build-then-swap, stamp, per-kind log.
  [`CampClutterScatter.cs:251`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L251)

- Scene and file from different scatters are refused before any capture or scatter.
  [`CampClutterScatter.cs:555`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L555)

- Strict read of the live root: nothing a scatter would destroy unseen.
  [`CampClutterScatter.cs:584`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L584)

- One root, at the scene root, exactly named; duplicates refused.
  [`CampClutterScatter.cs:531`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L531)

- Capture diffs live against the last scatter, renames additions, restamps.
  [`CampClutterScatter.cs:311`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L311)

**Placement from the scene measures**

- Cells, anchors and areas proposed, filtered, capped, placed.
  [`CampClutterScatter.cs:379`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L379)

- Every piece's scene tests: zone, water, hole, solids, cover, low props, lanes.
  [`CampClutterScatter.cs:441`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L441)

- Short cover reach so the ramp high over the shelf doesn't hide it.
  [`CampClutterScatter.cs:38`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L38)

- Terrain normal tilt and sink by prefab height.
  [`CampClutterScatter.cs:460`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L460)

- Rock foot: rocky neighbour cell or a camp rock near the ground.
  [`CampClutterScatter.cs:634`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L634)

- Terrain holes: the collider, not SampleHeight, knows them.
  [`CampClutterScatter.cs:719`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L719)

**Pure rules (deterministic ids and transforms)**

- Strict parse of the `clutter` block: sums, ids, finite values.
  [`CampClutterRules.cs:95`](../../Assets/_Game/Editor/World/CampClutterRules.cs#L95)

- Per-cell slots draw every number, so a slot keeps its piece.
  [`CampClutterRules.cs:192`](../../Assets/_Game/Editor/World/CampClutterRules.cs#L192)

- Anchor ring; fire litter biased toward the hearth.
  [`CampClutterRules.cs:216`](../../Assets/_Game/Editor/World/CampClutterRules.cs#L216)

- Caps: authored first, then cell pieces by seeded rank.
  [`CampClutterRules.cs:254`](../../Assets/_Game/Editor/World/CampClutterRules.cs#L254)

- Ids restricted so piece ids from different sources never collide.
  [`CampClutterRules.cs:318`](../../Assets/_Game/Editor/World/CampClutterRules.cs#L318)

**Hand edits file**

- "Uncaptured edits" uses the capture tolerances, not the rounded hash.
  [`CampClutterEdits.cs:136`](../../Assets/_Game/Editor/World/CampClutterEdits.cs#L136)

- Diff of live against last scatter; duplicates and strays become `hand-NNN`.
  [`CampClutterEdits.cs:89`](../../Assets/_Game/Editor/World/CampClutterEdits.cs#L89)

- Edits laid over the rules; stale ones counted.
  [`CampClutterEdits.cs:69`](../../Assets/_Game/Editor/World/CampClutterEdits.cs#L69)

- Temp file swapped in with `File.Replace`.
  [`CampClutterEdits.cs:168`](../../Assets/_Game/Editor/World/CampClutterEdits.cs#L168)

**Art: prefabs and materials**

- Kit LOD meshes recentred, one culling LOD, no collider.
  [`CampClutterScatter.cs:138`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L138)

- Own materials made once; ash and charcoal matte.
  [`CampClutterScatter.cs:179`](../../Assets/_Game/Editor/World/CampClutterScatter.cs#L179)

**Shared measures and data**

- Painter ignores the clutter root; measures shared as internal.
  [`CampGroundPainter.cs:62`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L62)

- Camp rock test made internal for the rock foot.
  [`BrokenStretchBuilder.cs:328`](../../Assets/_Game/Editor/World/BrokenStretchBuilder.cs#L328)

- Densities, recipes, anchors and areas.
  [`camp-ground.json:38`](../../docs/World/Areas/area-001/camp-ground.json#L38)

**Peripherals**

- G1–G6 captures with the refs' temporary light.
  [`CampGroundCapture.cs:29`](../../Assets/_Game/Editor/World/CampGroundCapture.cs#L29)

- Rules tests: parse refusals, stability, dither, caps, seed.
  [`CampClutterRulesTests.cs:1`](../../Assets/Tests/EditMode/CampClutterRulesTests.cs#L1)

- Edits tests: recapture, apply, matches, hash, round trip.
  [`CampClutterEditsTests.cs:1`](../../Assets/Tests/EditMode/CampClutterEditsTests.cs#L1)
