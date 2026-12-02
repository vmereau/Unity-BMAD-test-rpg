---
title: 'Camp ground follow-ups: remove the old terrain layers, break up the grass lattice'
type: 'chore'
created: '2026-12-02'
status: 'done'
baseline_commit: '28a18319'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-camp-ground-pass.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Two leftovers of `spec-area-1-camp-ground-pass` (deferred-work, 2026-12-02). (1) `Art/TerrainLayers/` still holds
the old `Grass`, `Dirt`, `Cobblestone.terrainlayer`. Dirt and Cobblestone point at texture GUIDs that don't exist. Grass is
valid but unused. Cobblestone is still slot 3 of `StartingTownTerrain_Source.asset`. (2) Seen from high up (G6), the dock
bank's grass reads as planted rows. Clumps already sit at random spots in their cells (`positionJitter` 1 = full), but every
open-grass cell gets one to five clumps of nearly the same size, so the spacing is even.

**Approach:** (1) Point the source asset's layer 3 at `TL_Camp_Cobble`, leaving its alphamap untouched, then delete the
three old layers and their `.meta` files. (2) Gather the open-meadow counts into tufts with bare gaps using a ~2 m noise,
widen the clumps' size range and raise their `noiseSpread`. Make the painter apply the current prototype settings on an
already-painted terrain.

## Boundaries & Constraints

**Always:** The source asset's alphamap weights, size, heights and holes are byte-identical before and after the repoint. The
meadow keeps roughly its coverage: tufts move clumps around, they don't thin the bank out. The wall-foot strip inside the
camp is unchanged. Hand edits and the guard keep working: capture before the repaint (it must find no edits, or it stores
them), paint, then a second paint gives an identical window. Grass counts are still deterministic per cell. Before / after
captures of G5 and G6 (edit-mode, `CampGroundCapture`) go to `Artworks/Starting area/Camp/Ground/built/`.

**Ask First:** A detail resolution other than the alphamap's; a new grass mesh; changing `camp-ground.json` counts
(`outsideMax`, `wallMax`, `kindShare`); any change to the wall strip.

**Never:** Editing Hivemind assets; touching other layers of the source asset, terrain heights or holes; a terrain build
run (not needed: Paint alone applies this).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Repaint after the change | Painted terrain, edits captured | Bank in tufts, new prototype sizes applied, hand-edited cells kept | N/A |
| Rerun | Same file, same scene | Identical window and grass | N/A |
| First paint (no prototypes) | Fresh terrain run | Same prototypes as a repaint | N/A |
| Foreign detail prototypes | Other details on the terrain | Refused as today | Error, nothing changed |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/CampGroundRules.cs` -- `GrassCounts` (meadow term × `Tuft`, per-cell thinning, `MAX_PER_CELL` clamp), `Tuft`, `Noise`, `Hash`
- `Assets/_Game/Editor/World/CampGroundPainter.cs` -- `GrassKinds` sizes, `GRASS_NOISE_SPREAD`; `Write` reassigns `GrassPrototypes()` on every paint
- `Assets/_Game/Editor/World/CampGroundCapture.cs` -- G1–G6 poses, `CaptureViews(folder, suffix, ids)`
- `Assets/_Game/Art/Terrain/StartingTownTerrain_Source.asset` -- layers: Hivemind TL_Grass / TL_Mud / TL_Road + `TL_Camp_Cobble` (was the old Cobblestone)
- `Assets/Tests/EditMode/CampGroundRulesTests.cs` -- grass count tests

## Tasks & Acceptance

**Execution:**
- [x] `StartingTownTerrain_Source.asset` -- via `execute_code`: hash the alphamaps, set `terrainLayers[3]` = `TL_Camp_Cobble`, save, hash again (must match) -- the only user of the old layer
- [x] `Assets/_Game/Art/TerrainLayers/{Grass,Dirt,Cobblestone}.terrainlayer` (+ `.meta`) -- delete (done with `git rm` + refresh: the MCP tool blocks `DeleteAsset`), after a dependency check over all assets finds no user -- dead assets
- [x] `CampGroundRules.cs` -- tuft factor on the meadow term from a ~2 m Perlin noise on `cell.Position`: zero in the gaps, boosted in tufts so mean coverage stays about the same; wall term untouched -- breaks the even spacing
- [x] `CampGroundPainter.cs` -- wider `GrassKinds` size ranges, higher `noiseSpread`; build the prototypes in one helper and assign them on every paint when the terrain's are ours (detail layers survive the reassignment, checked 2026-12-02) -- repaint applies sizes
- [x] `CampGroundRulesTests.cs` -- meadow test: over a grid of open-grass cells, a share of cells is empty, some hold ≥ 4 clumps, the mean is within ±25 % of the untufted mean; wall-strip counts unchanged -- locks the behaviour
- [x] Scene -- capture G5/G6 before, check that no edits are uncaptured, paint, capture after, rerun paint (identical hash), save scene and assets; show the user the before/after pairs -- verdict
- [x] Docs -- `Editor/World/CLAUDE.md` Camp ground (grass bullet: tufts, prototypes reapplied), deferred-work entries struck as resolved

**Acceptance Criteria:**
- Given the repainted bank, when G6 is captured, then the grass reads as irregular tufts and gaps with mixed sizes, not evenly spaced clumps.
- Given the repaint, when the guard runs (`HasUncapturedEdits`), then it reports no edits, and a second paint leaves the window hash unchanged.
- Given the project after the deletions, when the console and a terrain-build input check (`TryValidateForTerrainRun`) run, then there are no missing-reference errors.

## Design Notes

A 2048 detail grid was ruled out: positions are already random within each cell, so a finer grid wouldn't change the
spacing, and it would split the painter's single per-cell measure and the edits file's single resolution. The tuft noise
works on world position, so it doesn't follow the cell grid.

As built: `Tuft` = 2 × Ramp(two-octave Perlin at 0.45 / m, 0.36, 0.56). The blended Perlin averages under 0.5, so the
first thresholds (0.4–0.6) gave a mean of 0.82 and a bank ~18% thinner (review); 0.36–0.56 gives 1.02 and ~23% bare
ground. 1,259 clumps in the zones after (1,161 at the pass). Sizes: olive clumps 0.6–1.25 m high, 0.5–1.3 m wide,
straw 0.4–0.85 / 0.45–1.0, `noiseSpread` 1.5 (was 0.4). The source asset's file shrank by 263 KB: Unity dropped an
all-solid holes texture when it saved; alphamap, heights, holes, trees and sizes compare equal to HEAD's copy.

Review (three reviewers, 2026-12-02), fixed as patches: the tuft mean (above); counts clamped to Unity's 16 per cell
(an extreme json would have been clamped on write and read back as hand edits); the meadow test compares tufted and
untufted counts and its dense check only passes with tufts; the full-tuft search kept clear of the fixture's path and
spot; the wall-strip doc wording (on grass a wall foot takes the larger of tuft and strip); stale deferred-work text;
before captures kept in `built/` as `… before tufts.png`. Rejected after checking: detail layers do survive the
prototype reassignment (live hash unchanged); reordering `GrassKinds` is already refused by the prefab check.

## Verification

**Commands:**
- Unity Test Runner, EditMode `CampGroundRulesTests`, `CampGroundEditsTests`, `Area1Terrain*` -- expected: all pass (120/120 on 2026-12-02)

**Manual checks (if no CLI):**
- `read_console` after the deletion and the paint: no errors (only the editor's Burst pipe hiccup); `TryValidateForTerrainRun` true; guard clean and a rerun gives a byte-identical `camp-ground-edits.bin`; G5/G6 before/after side by side

## Suggested Review Order

**Grass tufts (entry point)**

- The meadow term is multiplied by the tuft noise; the wall term isn't.
  [`CampGroundRules.cs:285`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L285)

- Tuft: two-octave world Perlin, ramped to bare gaps and doubled tufts, mean ≈ 1.
  [`CampGroundRules.cs:337`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L337)

- Thresholds sit low because the blended Perlin averages under 0.5.
  [`CampGroundRules.cs:27`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L27)

- Clamp to Unity's 16 per cell, so rules output equals what the terrain stores.
  [`CampGroundRules.cs:292`](../../Assets/_Game/Editor/World/CampGroundRules.cs#L292)

**Clump sizes reach a painted terrain**

- Prototypes reassigned every paint; the same three prefabs keep their detail layers.
  [`CampGroundPainter.cs:392`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L392)

- Wider size ranges and a faster size noise.
  [`CampGroundPainter.cs:41`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L41)

- One prototype builder for the first paint and every repaint.
  [`CampGroundPainter.cs:406`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L406)

**Tests and docs**

- Tufted vs untufted counts: same total, gaps from tufts, cells past the old maximum.
  [`CampGroundRulesTests.cs:160`](../../Assets/Tests/EditMode/CampGroundRulesTests.cs#L160)

- Extreme json stays under the per-cell cap.
  [`CampGroundRulesTests.cs:188`](../../Assets/Tests/EditMode/CampGroundRulesTests.cs#L188)

- The camp's wall strip still grows everywhere along a wall.
  [`CampGroundRulesTests.cs:204`](../../Assets/Tests/EditMode/CampGroundRulesTests.cs#L204)

- Folder rule: why a finer grid doesn't help, tufts, prototypes on every paint.
  [`CLAUDE.md:126`](../../Assets/_Game/Editor/World/CLAUDE.md#L126)

- As-built note and capture names.
  [`GROUND_CONCEPTS.md:30`](../../Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md#L30)
