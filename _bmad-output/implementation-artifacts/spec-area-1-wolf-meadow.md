---
title: 'Area 1 wolf meadow: concept pack, then the meadow, the den and the first patch of designed forest'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: 'a9695dd7441be06ebba0a52e6aa21bc641b30ab7'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scripts/Rendering/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The wolf meadow (75, −125) is four grey boxes on a 24° slope with 23 trees within 20 m: no meadow, no den. The forest round it is three models of one beech, evenly scattered over one grass paint, with no undergrowth.

**Approach:** Two phases. First a concept pack: six captures with temporary massing, image-to-image prompts and a build brief, then a pause while the artworks are generated in Tripo Studio (Chrome) and judged. Then the build: the meadow and den in movable pieces, and data-driven forest rules proven on one patch, x 45..115, z −160..−95.

## Boundaries & Constraints

**Always:**
- **Story:** the wolves took a calf from the Company farm; a farmhand followed the drag marks and died there.
- **Meadow:** tree-free bowl, radius 14 m round (63, −126), on the flat ground at y 0.6; pale straw grass to waist height, a light opening in a dark wood. One huge bare beech at its east edge (73, −134) is the landmark.
- **Den:** a low rock overhang with torn roots in the hill face at (87, −132), opening west onto the natural shelf (80..88, −124..−130, y 4–5): flattened earth, bones, the calf. Both wolves rest on the shelf (from (72, −127) and (78, −122)).
- **Trail:** a broken length in the barley field's east wattle fence (43, −126), then drag marks → the farmhand's pack → the body → the den.
- **Reward:** healing plants in the bowl's south; a small find on the hilltop (103, −138), which looks over the cave mouth, the Tooth, the fort and the ruins. Second way in: over the hill from the cave side.
- **Forest by ground:** near road and farm, stumps, young beech, few old trees; middle, old beech in clumps with saplings, logs, ferns; hills and rock, dense firs, boulders; low wet ground, dead and leaning trees, mud, ferns. Clumps and gaps, never an even spread.
- Forest, clearing, paint and undergrowth are data in `wilds.json` read by `Area1WildsRules`, limited to the patch, reusable later. Outside it, every tree, height and paint sample stays as it is.
- Pack models first (Hivemind beech, fir, fern, stump, log); Blender for the den and a fuller straw grass clump; Tripo MCP only for what is missing (the calf). Pack assets never edited.
- Sites owns the root. Pieces under `Wilds/WolfMeadow/Pieces`, movable and kept through Hand Edits. Undergrowth has no collider and is ignored by bakes.
- Wolves keep behaviour, stats and loot. The fight has ≥ 10 m of clear ground; bowl, shelf and hilltop are walkable without a jump. The quarry road's bare verge and S10–S13 stay clear.
- Captures: Scene view grabs or Play mode, never `Camera.Render` in edit mode (it crashes the GPU).
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play.

**Ask First:** any Tripo or Meshy generation (cost first); a ninth terrain layer; raising clutter or decal caps; terrain height changes beyond the den's cut; more than 60,000 triangles of placed pieces; undergrowth costing over 2 ms a frame in Play; any other farm change.

**Never:** the rest of the valley's forest (next spec); fog or mist systems; new quests, dialogue, NPCs, sounds; invisible walls; the URP Decal feature; `generate_image` / OpenRouter; editing `hand-edits.json`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Rerun | Same data and ground | Same trees, plants, poses; no duplicates | N/A |
| Forest block absent | `wilds.json` without it | Terrain and forest as today | N/A |
| Block malformed | Missing or out-of-range number | Patch left as today | One warning naming the field |
| Asset missing | No model, parts file or prefab | That piece graybox or skipped | One error naming it |
| Piece moved by hand | Saved, Sites rerun | Keeps its pose | Stale rows listed |
| Wolves disturbed | Player enters the shelf | Get up, fight as a pair, return to the shelf | N/A |

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/wilds.json`, `layout.json` -- `wild-forest-south`, `clearings`, `wild-wolf-meadow` point
- `Assets/_Game/Editor/World/Area1WildsRules.cs` -- `TreeFree`, `TreeChance`, paint; the forest rules go here
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- `TreePrefabs`, `ScatterTrees` (fixed random draws per cell), detail setup
- `Assets/_Game/Editor/World/CampGroundPainter.cs` -- owns grass details, refuses other prototypes
- `Assets/_Game/Editor/World/Area1Wilds.cs` -- `BuildSites` → `WolfMeadow` boxes; `LakeShoreParts.cs` -- parts-file model
- `Assets/_Game/Editor/World/Area1Farm.cs` -- wattle fence with one gap per field

## Tasks & Acceptance

**Phase 1, concept pack:**
- [x] scene, unsaved -- graybox hidden, massing and trees under one temporary root; M1–M6 to `Assets/_Game/Art/Artworks/Starting area/Wolf meadow/refs/`; all of it removed
- [x] `Assets/_Game/Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md` -- place, questions, prompts, views, build brief, empty verdict log; pointer in `Art/Environment/CLAUDE.md`; **pause**

**Phase 2, build:**
- [x] `wilds.json`, `Area1WildsRules.cs`, `Area1TerrainBuilder.cs`, `CampGroundPainter.cs` -- clearing, forest types, species mix, clumps, paint, undergrowth for the patch
- [x] `Assets/_Game/Art/Environment/Wilds/models/wolf meadow/` -- Blender script, FBX, parts file: den, roots, straw clump, bones
- [x] `Area1Wilds.cs`, `Area1Farm.cs` -- pieces from the parts file; the fence's broken length
- [x] `Assets/Tests/EditMode/WolfMeadowTests.cs`, `Area1WildsRulesTests.cs` -- matrix rows, nothing changed outside the patch
- [x] `StartingTown.unity` -- terrain → Sites → rebake; wolves to the shelf; plants, find; captures, frame cost; **pause**
- [x] docs -- *As built*, `STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, `spatial-design.md`, `spatial.json`

**Acceptance Criteria:**
- Given a player leaving the quarry road southward, when they reach (80, −98), then the pale bowl and the bare beech read against the dark hill in greyscale too.
- Given the farm's edge, when the player follows the marks, then they pass the pack and the body before the wolves notice them.
- Given a walk from the cave mouth, when the player crosses the hill, then they reach the hilltop without a jump and see the den's shelf below.

## Spec Change Log

- **2026-12-22, phase 1.** Captures taken on a separate in-memory terrain copy (built through the API, never `Instantiate`), read back from the Game view's own image; scene reloaded unsaved, terrain asset untouched. Found: the silver fir's HDRP material reads blue with black trunk bands in URP, so the build needs an own material copy.
- **2026-12-22, artworks.** M1-M6 generated in Tripo Studio (Nano Banana Pro), 7 images, 0 credits; M3 took two tries. M1 accepted by the user; verdicts, look answers and build plan in the concepts doc agreed by the user the same day ("Build it"); the calf waits for its Tripo cost.
- **2026-12-22, phase 2 build.** 144 trees, stumps, logs and boulders in the patch; 15 pieces, 56,930 triangles; heights changed only at the den's cut; trees, paint and grass outside the patch put back from a snapshot after each terrain run (the run itself also carries older camp drift).
  - *Ask First met:* the undergrowth cost 3-7 ms a frame at first. Straw and ferns are now lit per vertex, cast no shadow, and no undergrowth writes the depth-normals pass: 0.2-1.5 ms in three views.
  - *Deviations:* healing plants are hand-owned scene objects (`Environment/Harvestables/WolfMeadow`), not a piece, because each needs its own save id; small gaps in the straw round them; the find is a `Item_WhittledFigure` (`Camp/TradeGoods/Lying/HilltopCairn_WhittledFigure`); a sight lane to the old beech from (80, -98) added; no calf yet (Tripo cost to agree).
  - *Checked:* 4,244 EditMode tests; both ways in walked without a jump; S10-S13 clear; wolves notice the player past the pack and the body, fight as a pair, go back and lie down.
- **2026-12-22, verdict and review.** The user accepted the build ("Good, finish it"). Three reviews (blind, edge cases, acceptance), then fixes:
  - *Against this spec:* the wet ground had no dead tree and one log (now 6 and 4); firs hid the cave mouth, the Tooth and the ruins from the hilltop (two lanes in `wilds.json`). The fort stays hidden by valley trees outside the patch, which this spec does not touch.
  - *Code:* malformed `wood` data can no longer throw or pass silently; foreign terrain details are refused; the den stays cut when a tree model is missing; warnings for a den off its floor and for a fence broken in no place or in several.
  - *Corrected:* a review counted 7 beeches added outside the patch. Compared with the committed terrain (4,403 trees outside) none was added or removed. Terrain heights outside the den's cut: 12 samples differ by one storage step (1.8 cm).
  - *Checked after the rebuild:* 4,263 EditMode tests; seven NavMesh paths, six walks without a jump; S10-S14 and S16 clear; undergrowth 1.1-1.5 ms; wolves as before.
  - *Deferred:* `deferred-work.md` -> Wolf meadow.

## Verification

- `run_tests` EditMode -- all green, no `error CS` in the console
- Play: both ways in, the wolf fight, frame time in the patch before and after

## Suggested Review Order

**The forest as data**

- The design: stands by ground, clears, lanes, straw bowl, trail, den cut
  [`wilds.json:453`](../../docs/World/Areas/area-001/wilds.json#L453)

- Clumps from one seed per group, so a rerun plants the same wood
  [`Area1WoodRules.cs:113`](../../Assets/_Game/Editor/World/Area1WoodRules.cs#L113)

- Paint by ground; the drag mark stays wet to the patch edge
  [`Area1WoodRules.cs:168`](../../Assets/_Game/Editor/World/Area1WoodRules.cs#L168)

- Any bad value gives one warning naming it, never a throw
  [`Area1WoodRules.cs:247`](../../Assets/_Game/Editor/World/Area1WoodRules.cs#L247)

**Planting it without touching the rest**

- Valley trees are skipped inside the patch, their random draws kept
  [`Area1TerrainBuilder.cs:828`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L828)

- A missing model drops the forest but keeps the den cut
  [`Area1TerrainBuilder.cs:252`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L252)

- Undergrowth follows the camp's grasses; foreign details are refused
  [`Area1WoodPlanter.cs:67`](../../Assets/_Game/Editor/World/Area1WoodPlanter.cs#L67)

- The camp painter keeps what the forest owns
  [`CampGroundPainter.cs:253`](../../Assets/_Game/Editor/World/CampGroundPainter.cs#L253)

**The meadow's pieces**

- Validate everything, then build movable pieces; boxes if anything is missing
  [`Area1WolfMeadow.cs:37`](../../Assets/_Game/Editor/World/Area1WolfMeadow.cs#L37)

- Only source of sizes and first poses
  [`build_wolf_meadow.py:477`](../../Assets/_Game/Art/Environment/Wilds/models/wolf%20meadow/Source~/build_wolf_meadow.py#L477)

- The farm fence's trampled length
  [`Area1Farm.cs:352`](../../Assets/_Game/Editor/World/Area1Farm.cs#L352)

**Look and cost**

- Per-vertex light keeps the undergrowth under 2 ms
  [`Undergrowth.shader:129`](../../Assets/_Game/Shaders/Undergrowth.shader#L129)

**Tests**

- Matrix rows, malformed data, and the live terrain's mix
  [`WolfMeadowTests.cs:55`](../../Assets/Tests/EditMode/WolfMeadowTests.cs#L55)
