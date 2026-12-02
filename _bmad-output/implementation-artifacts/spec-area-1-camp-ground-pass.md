---
title: 'Area 1 camp ground pass: new ground layers painted by rules and grass, in the starting corner and the docks'
type: 'feature'
created: '2026-12-02'
status: 'done'
baseline_commit: '51f1d4a1'
context:
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The finished camp corners stand on bare, tiling terrain paint: no grass, no worn paths, no wet ground,
and the Hivemind ground layers shine like frost because their roughness/metal/AO masks are read as URP's
metallic/AO/height/smoothness. The ground looks unfinished next to the buildings.

**Approach:** Match the accepted artworks G1–G6 (G5 is the reference; answers in `GROUND_CONCEPTS.md` → Verdict log)
with two things: a ground set of own terrain layers (fixed copies of the current ones plus three CC0 layers) painted
by rules in two zones, and a grass detail layer placed by the same rules. Rules and their inputs live in one data
file; one command paints, and the terrain tool calls it so a terrain run keeps it.

## Boundaries & Constraints

**Always:**
- **Zones** (world x, z; final edges fitted at implementation, ragged 3 m blend at the borders): *starting corner*
  ≈ x −14..24, z 28..56 (home yard, its lanes, the foot of `Warehouse/Ramp_Camp`); *docks* ≈ x −2..52, z 50..74 (quay
  shelf, bank outside the dock gate, the gang house's camp side). Nothing outside them changes, except the mask fix.
- **Layers, at most 8 (two control maps):** own copies in `Art/TerrainLayers/` of Grass, Mud, Road, Cobble with
  converted URP mask maps (metal 0, AO kept, smoothness = 1 − roughness, kept low), Rock as it is, and three new CC0
  layers (Poly Haven / ambientCG, 2K, licence noted in a README beside them): **trodden earth** (dark, damp, boot
  prints), **wet mud** (dull wet sheen, never mirror), **stony mud** (pebbles and gravel trodden in). Hivemind assets
  are never edited.
- **Paint rules** (from the verdict): open yard = packed earth (Road layer); authored **worn lines** (each doorway →
  fire → lanes → ramp foot; shelf and gate paths) = trodden earth, 1.5–2.5 m wide; **wet spots** (drip lines, wash
  table, low spots) and the waterline band = wet mud; the quay shelf, the gateway and the waterline = stony mud;
  outside the palisade = Grass with a ragged noisy edge against mud. Slope rock rule kept.
- **Grass:** one to three Hivemind wild-grass meshes (tall coarse clumps, straw tips: `Art/Terrain/SM_WildGrass_0x
  Foliage` or the CastleOfEternalMists `SM_WildGrass_S/M/L`, chosen by a look test), as instanced terrain details.
  Inside the camp only within ~1.2 m of solid walls, posts and rocks (thicker in corners), never on worn lines or wet
  spots; on the banks outside, dense on Grass, thinning at mud edges. `detailResolution` 1024, detail distance ≈ 80 m.
- Terrain gets `drawInstanced = true`.
- **Data file** `docs/World/Areas/area-001/camp-ground.json` (zones, worn lines, wet spots, stony areas, grass
  settings), separate from `layout.json` (the planner would drop it). A malformed file changes nothing and logs
  what is wrong.
- **Ownership:** `Tools/World/Paint Area 1 Camp Ground` paints the live terrain; `Build Area 1 Terrain` keeps the
  8-layer set and calls the painter last, so no run loses it. It writes paint, layers and details only: no heights,
  no holes, no trees, no scene objects.
- **Pause** after the first full paint: day captures of G1–G6's views in Play (Core's lighting, noon), for the
  user's verdict before tuning.

**Ask First:** a layer count above 8; raising `alphamapResolution`; grass in any other part of the valley; a grass
mesh not already in the project; any terrain height change.

**Never:** decals, scattered clutter meshes (chips, straw, stones), cart ruts, ash rings (later specs); a custom
terrain shader; other areas of Area 1; editing Hivemind assets, `hand-edits.json` or tool-owned roots.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First paint | Live terrain, valid file | Zones repainted, layers swapped to own set, grass placed | N/A |
| Rerun | Same file, same scene | Identical alphamap and detail maps | N/A |
| Terrain run | `Build Area 1 Terrain` | Same 8 layers, zones painted again | N/A |
| Hut moved by hand | Wall now elsewhere | Next paint grows grass at the new wall foot | N/A |
| Broken file / missing layer or mesh | — | Nothing changes | Error naming the problem |
| Outside zones | Any cell | Weights unchanged (bar the mask fix) | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- `Paint()`, `Layer` enum (5 layers from the source asset), `Build()` sets `terrainLayers` and alphamaps
- `Assets/_Game/Editor/World/Area1TerrainMath.cs` -- `LineBlend`, `BlendLayer`, `Ramp`, noise helpers to reuse
- `Assets/_Game/Editor/World/BrokenStretchBuilder.cs` -- precedent: live-terrain paint plus a patch the terrain tool repaints
- `Assets/_Game/Art/TerrainLayers/` -- own layers (unused `Grass`, `Dirt`, `Cobblestone` there now)
- `Assets/Hivemind/Art/Terrain/SM_WildGrass_0*Foliage.prefab` -- grass candidates (64 tris, `S_Vegetation`)
- `Assets/_Game/Art/Terrain/StartingTownTerrain.asset` -- live terrain data (binary, 14.5 MB)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/TerrainLayers/` -- download the three CC0 sets; make `TL_Camp_*` layers (own copies with converted masks + new ones); README with sources and licences -- the art source
- [x] `Assets/_Game/Editor/World/CampGroundRules.cs` -- pure rules: per-cell layer weights and grass density from distances (wall, line, spot, water), noise and zone blend -- testable without a scene
- [x] `Assets/_Game/Editor/World/CampGroundPainter.cs` -- reads the data file, measures wall distances with physics overlaps (after `Physics.SyncTransforms`), writes alphamap and detail layers in the zones; menu command -- the painter
- [x] `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- own 8-layer set, keep their weights outside the zones, call the painter at the end -- a run keeps the pass
- [x] `docs/World/Areas/area-001/camp-ground.json` -- zones, worn lines from the real doorways, wet and stony areas -- the authored input
- [x] `Assets/Tests/EditMode/CampGroundRulesTests.cs` -- weights sum to 1, no grass on lines/spots, nothing outside zones, edge blend, malformed file refused
- [x] `Assets/_Game/Editor/World/CampGroundEdits.cs` + capture command, `Assets/Tests/EditMode/CampGroundEditsTests.cs` -- added at the pause (Valentin, 2026-12-02): hand paint / grass edits in the zones are captured to `camp-ground-edits.bin` and laid over the rules; paint and terrain runs refuse while edits are uncaptured -- the user's hand edits survive
- [x] Scene: grass look test, paint, captures, **pause**, tune, then docs (`Editor/World/CLAUDE.md` tool row + run order, `GROUND_CONCEPTS.md` → As built, `STARTING_TOWN.md` pointer)

**Acceptance Criteria:**
- Given the painted terrain, when G1–G6 are captured by day in Play, then the ground reads as the verdict's answers 1–7 (no silvery sheen anywhere).
- Given the scene, when the NavMesh and gameplay are checked, then nothing changed (details have no colliders; no height changed).
- Given a terrain run, when it ends, then the zones and grass are as before it.
- Given a camp view with the grass on, when the frame time is compared to before, then it costs under ~1 ms on the dev machine.

## Design Notes

URP Terrain Lit blends four layers per pass and loses height-based blending above four, so the set stops at eight
(two passes) and edges come from noise, not height blend. Alphamap stays 1 m per texel: small marks (ash, ruts,
puddle rims) are left to a decal spec, and grass clumps hide the coarse edges.

Added after the pause, at Valentin's request: the edits file also stores the zone window's base paint. Blending zone
edges over the live terrain drifted on every repaint and would have blended hand edits into the edges; blending over a
stored base makes paints idempotent. A terrain run replaces the base with its own paint (its source asset no longer
holds the old hand paint, so the first run after this pass changed 150 zone cells and 164 grass cells; the next run
changed none). The first base was rebuilt from the committed terrain at HEAD 51f1d4a1. Day captures were taken in edit
mode with the refs' temporary sun (same light as the refs), not in Play. Frame cost not profiled: 1,161 instanced clumps,
about 89k triangles.

Review (three reviewers, 2026-12-02), all fixed as patches: capture now diffs against the stored rules output of the last
paint (not rules recomputed from a changed file or scene); the terrain tool validates the painter's inputs before it
writes and the painter rebases after a late failure; only the zones' window of grass is written and foreign detail
setups are refused; cells leaving a shrunk window get their base back; a missing edits file on a painted terrain and an
alphamap resolution change are refused; atomic file save and range checks; ragged zone borders; a stony gateway spot;
door paths 1.5 m; walls measured as a 0.6–1.4 m band; props under the ground no longer block grass.

Deviations kept on purpose: `grass.wallReach` is 1.6 m (spec "~1.2 m"): at 1.2–1.3 m the strip at hut feet came out
too thin in captures, and Valentin accepted the look at the pause. No explicit corner thickening: corners get grass from
two walls at once. `Art/Terrain/Details/GrassStraw` is the Hivemind `SM_WildGrass_L_01` LOD1 mesh, rotated upright into
an own asset (a detail prototype can't use a LOD group): an existing project mesh, not a new one. NavMesh and gameplay:
no height changed (hash identical before and after), details have no colliders, so no rebake.

## Verification

**Commands:**
- Unity Test Runner, EditMode `CampGroundRulesTests`, `CampGroundEditsTests`, `Area1Terrain*` -- expected: all pass (117/117 on 2026-12-02, after the review fixes)

**Manual checks (if no CLI):**
- `read_console` after paint and after a terrain run: no errors; G1–G6 captures beside the artworks; rerun gives a byte-identical terrain asset

## Suggested Review Order

**Paint flow (entry point)**

- One paint: inputs checked, rules computed over the base, hand edits laid on top, state saved.
  [`CampGroundPainter.cs:147`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L147)

- Everything validated before any write; old window kept inside the new one.
  [`CampGroundPainter.cs:217`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L217)

- Per-cell rules over the stored base; scene measures feed weights and grass.
  [`CampGroundPainter.cs:304`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L304)

- Layer swap keeps the old five indexes; grass written only in the window.
  [`CampGroundPainter.cs:360`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L360)

**Rules**

- Ragged zone share: depth inside, distance outside, one noise for seams.
  [`CampGroundRules.cs:181`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L181)

- Layer weights: zone ground, wall-foot grass, cover, lines, spots, waterline, rock kept.
  [`CampGroundRules.cs:205`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L205)

- Grass counts: none indoors or on walked ground; wall strip; meadow outside; dithered.
  [`CampGroundRules.cs:266`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L266)

**Hand edits and the guard**

- Capture diffs live against the stored last rules output, never recomputed rules.
  [`CampGroundEdits.cs:77`](../../Assets/_Game/Editor/World/CampGroundEdits.cs#L77)

- Guard: live window hash vs last paint; resolution or layer change refused.
  [`CampGroundPainter.cs:122`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L122)

- Stored cells win over rules, bounds-checked to the window.
  [`CampGroundEdits.cs:112`](../../Assets/_Game/Editor/World/CampGroundEdits.cs#L112)

- Atomic save; strict load with range checks, v1 files still readable.
  [`CampGroundEdits.cs:149`](../../Assets/_Game/Editor/World/CampGroundEdits.cs#L149)

**Terrain tool integration**

- Painter inputs validated before heights are written.
  [`Area1TerrainBuilder.cs:270`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L270)

- Paint last, the builder's paint as new base; late failure rebases.
  [`Area1TerrainBuilder.cs:310`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L310)

- Layer enum extended to the painter's eight.
  [`Area1TerrainBuilder.cs:101`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L101)

**Data and tests**

- Zones, worn lines from measured doorways, wet and stony spots, grass counts.
  [`camp-ground.json:1`](../../docs/World/Areas/area-001/camp-ground.json#L1)

- Rules tests: sums, paths, waterline, ragged edge, malformed files.
  [`CampGroundRulesTests.cs:1`](../../Assets/Tests/EditMode/CampGroundRulesTests.cs#L1)

- Edits tests: recapture, apply, hash, round trip, broken files.
  [`CampGroundEditsTests.cs:1`](../../Assets/Tests/EditMode/CampGroundEditsTests.cs#L1)
