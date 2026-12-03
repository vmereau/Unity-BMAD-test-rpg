---
title: 'Area 1 camp decal routes: ruts on the cart roads, prints on the walks'
type: 'feature'
created: '2026-12-03'
status: 'done'
baseline_commit: '12910095'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-camp-ground-decals.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The cart ruts of `spec-area-1-camp-ground-decals` lie along `shelf-lane`, where the warehouse quay covers them, and boot prints exist only on `gate-path`, outside the dock gate. The rest of the camp has no marks.

**Approach:** Follow the user's sketch (`Art/Artworks/Starting area/Camp/Ground/refs/Ruts and Prints decals example.PNG`, north down, west right). Ruts leave the warehouse by its two cart ways: from the camp ramp's foot along the worn track east of the stage to the inner gate, and from the river ramp's foot west along the delivery road to the compound gate. Prints go on both of those, on the walk from the home yard to the wilderness gate, round the home fire, round the stage and along the arrival path to the arrival gate. Decal strips get their own point lists in the `decals` block, so a route needs no painted ground line, and decals may lie anywhere on the terrain.

## Boundaries & Constraints

**Always:** Everything the earlier spec fixed still holds (data only, stable ids, identical rerun, mesh decals on `Game/GroundMark`, queue 1950+, `lift` / `cell`, no shadow, NavMesh-ignored root, materials never touched), except its rule "no decals outside the camp ground zones' window", which this spec lifts with the user's approval (2026-12-03): cells are clipped only to terrain holes and the terrain's edge. A strip entry names either a ground line (`line`, as before) or its own `id` + `points`; a route may be `closed` (a loop with no gap at its joint). Points are snapped to what the scene shows (worn tracks, gateways), clear of walls and huts. The `shelf-lane` ground line and its paint stay; only its ruts go. The `gate-path` prints, the puddles and the ash rings stay. Record the new cost in the docs.

**Ask First:** A new or changed decal texture (for instance drier ruts if the wet ones look wrong on the road). Any Meshy or OpenRouter use. Any change to terrain paint, grass or clutter. Raising `MAX_DECALS` above 300.

**Never:** No hand-edit capture for decals. No URP Decal feature. No change to the shader, the materials or the renderer. No terrain run, repaint or NavMesh bake.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Own route | entry with `id`, `points` (2 or more), `kind`, `width`, `tile` | strip along the points, ids `<kind> <id> NN`, V running on across pieces | N/A |
| Closed route | the same with `closed: true` | the strip also joins its last point to its first, both ends reaching past the bend like any other joint | N/A |
| Ground line | entry with `line` | unchanged behaviour | N/A |
| Broken entry | both `line` and `points`, neither, one point, a NaN, `closed` with fewer than 3 points, an `id` equal to a ground line's or used twice for one kind | nothing changes; the old root is kept | logs the problem and refuses |
| Outside the zones | a route past the camp ground window | placed | N/A |
| Hole or terrain edge | cells over a cellar hole or off the terrain | left out; a decal with no cell left is skipped | warning naming it |

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/camp-ground.json` -- the `decals` block: `lines` entries, `segment`
- `Assets/_Game/Editor/World/CampDecalRules.cs` -- `LineDecal`, `TryParse`, `LinePlacements`, `Reach`, `MAX_DECALS`
- `Assets/_Game/Editor/World/CampDecalPlacer.cs` -- `ZoneWindow` clip in `Build`, the skip warning
- `Assets/Tests/EditMode/CampDecalRulesTests.cs` -- existing rule tests
- `Assets/_Game/Editor/World/CampGroundCapture.cs` -- `Capture` with custom poses for the checks
- `docs/World/Areas/area-001/layout.json` -- `company-road`, `delivery-road`, `path-arrival`, `path-night`, gate points (reference only, not read by the tool)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Editor/World/CampDecalRules.cs` -- `LineDecal` holds its points and id (resolved from the ground line or the entry), `closed`; parse and refuse per the matrix; `LinePlacements` handles closed routes -- routes without painted lines
- [x] `Assets/_Game/Editor/World/CampDecalPlacer.cs` -- drop the zones' window clip (holes and terrain edge only), reword the skip warning -- decals anywhere on the terrain
- [x] `Assets/Tests/EditMode/CampDecalRulesTests.cs` -- own route, closed route (reach at the joint, piece count), each refusal, ground-line entries unchanged -- coverage
- [x] `docs/World/Areas/area-001/camp-ground.json` -- remove the `shelf-lane` ruts; add ruts `camp-cart-way`, `delivery-road`; prints on the same two, `wilderness-walk`, `home-yard`, `home-fire-ring` (closed), `stage-ring` (closed), `arrival-walk`; raise `segment` to 5; update `_about` -- the routes
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- run `Place Area 1 Camp Decals`, check the console, save -- the placed meshes
- [x] `Artworks/Starting area/Camp/Ground/built/` -- a top-down capture framed like the sketch and eye-level shots of each route -- visual check
- [x] `Editor/World/CLAUDE.md`, `Art/Environment/Camp/GROUND_CONCEPTS.md` -- routes, the lifted window rule, the entry shapes, the new cost -- docs

**Acceptance Criteria:**
- Given the placed decals, when the camp is captured from above, then ruts run from the camp ramp's foot to the inner gate and from the river ramp's foot to the compound gate, and none remain on the quay shelf.
- Given the same capture, then prints show on every red route of the sketch, the stage and home-fire loops close without a gap, and the `gate-path` prints are still there.
- Given any route, when walked at eye level, then no strip climbs a wall, crosses a hut or floats visibly over the ground.
- Given the tool is run twice, then the second root is identical to the first.

## Spec Change Log

- 2026-12-03 -- **Review patches** (no loopback). `Reach` returned a huge negative length at an exact reversal (single-precision tan of 90°): half the turn is capped at 89° and the reach clamped to 0..0.5 m. `closed` and `id` are refused on a ground-line entry; one id must give the same points for its ruts and its prints; a JSON null field counts as absent; a closed route drops every trailing point crowding its first. `stage-ring` was first built as an open arc ending on the cart way: it is now a closed 12-point ring whose east side runs beside the cart way, as the task says. Three eye-level captures added (stage ring, wilderness walk, arrival walk). As built: 104 decals, 14,884 triangles. Found while building: prints are faint on pale ground (they read within a few metres on trodden earth only); a stronger print texture is an Ask First item and was not made. Not covered by tests: the placer's hole / terrain-edge clip (it needs the scene). KEEP: routes as data, the lifted window clip, the route points snapped to the worn tracks.

## Design Notes

Routes are data, so the look can be tuned without code: `width` 1.9 for ruts (the cart's track) and 1.0 for prints, as now. On the two cart ways the prints are drawn over the ruts on the same points (Prints sort after Ruts). With `segment` 5 the count stays under `MAX_DECALS` (about 300 m of strip, roughly 90–110 meshes, about 12,000 triangles; as built 104 and 14,884); the stage's closed 12-point ring is 13 pieces.

A closed route's first and last spans take their reach from each other, so the joint looks like every other bend. Its V does not wrap: the texture has one seam at the joint, which the irregular prints hide.

## Verification

**Commands:**
- Unity Test Runner EditMode `CampDecalRulesTests` (MCP `run_tests`) -- expected: all pass; no regression in `CampGround*` / `CampClutter*`
- `read_console` after compile and after the menu run -- expected: no errors, no skipped decal

**Manual checks:**
- The top-down capture laid beside the user's sketch; eye-level captures of the camp ramp foot, the stage ring, the home fire, the delivery road and the wilderness gate

## Suggested Review Order

**Routes as data**

- The `decals` block: two rut routes, prints on eight, two closed rings.
  [`camp-ground.json:83`](../../docs/World/Areas/area-001/camp-ground.json#L83)

- An entry is a ground line or its own id and points; the refusals.
  [`CampDecalRules.cs:119`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L119)

- One id is one route: ruts and prints must share their points.
  [`CampDecalRules.cs:152`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L152)

- Own points parsed strictly: pairs of finite numbers within range.
  [`CampDecalRules.cs:302`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L302)

**Closed loops and bends**

- Spans wrap round for a closed route; every joint gets its reach.
  [`CampDecalRules.cs:195`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L195)

- Reach clamped to 0..0.5 m, safe at an exact reversal.
  [`CampDecalRules.cs:319`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L319)

- Trailing points crowding a closed route's first point are dropped.
  [`CampDecalRules.cs:290`](../../Assets/_Game/Editor/World/CampDecalRules.cs#L290)

**Decals anywhere on the terrain**

- The zones' window clip is gone: only holes and the terrain's edge cut cells.
  [`CampDecalPlacer.cs:163`](../../Assets/_Game/Editor/World/CampDecalPlacer.cs#L163)

**Peripherals**

- Tests: route refusals, closed square, exact reversal, the project file.
  [`CampDecalRulesTests.cs:143`](../../Assets/Tests/EditMode/CampDecalRulesTests.cs#L143)
  [`CampDecalRulesTests.cs:212`](../../Assets/Tests/EditMode/CampDecalRulesTests.cs#L212)
  [`CampDecalRulesTests.cs:181`](../../Assets/Tests/EditMode/CampDecalRulesTests.cs#L181)

- Docs: the Routes rule, entry shapes and the new cost.
  [`CLAUDE.md:213`](../../Assets/_Game/Editor/World/CLAUDE.md#L213)
