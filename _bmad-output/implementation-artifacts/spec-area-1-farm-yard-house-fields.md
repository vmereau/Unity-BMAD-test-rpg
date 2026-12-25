---
title: 'Area 1 farm: working yard, manager''s house and fields as movable pieces (farm sites 2 to 4 of 4)'
type: 'feature'
created: '2026-12-25'
status: 'done'
baseline_commit: '0b6580d0'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/FARM_CONCEPTS.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-tithe-barn.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Round the finished tithe barn the farm is still graybox: a yard, a house and four fields of plain boxes.

**Approach:** The user asked for the three remaining sites in the same autonomous run, with the recommended option at each pause ("Can you do all 4 sessions autonomously ? go with your reccomended suggestions, concepts arts etc."). One artwork per site (Tripo Studio, credits approved), then three prefabs through the barn's builder, then the whole farm's ground.

## Boundaries & Constraints

**Always:**
- The barn spec's shared farm look and rules: harvest under way; Company buildings on rubble, squared timber and shingle; the gang's sheds on poles, with wattle and thatch; the barn stays the tallest roof.
- **Yard:** threshing shed, ox mill, well with trough and bench, byre of four stalls, paddock, hay yard, dung heap, on their graybox plots. No night light.
- **House:** (-22, -62), a hall with desk, table, shelves and hearth, a bedchamber, a porch with a lantern; a kitchen garden of seven beds behind wattle.
- **Fields:** wheat, barley and oats half cut (standing blocks, stubble, stooks, sheaves), hay in cocks and windrows, wattle fences with their gates, one hurdle down where the wolves' drag trail starts.
- Animals stay boxes, in a group of their own (`Farm/Herd`), until they are designed.
- Every existing spot, seat, patrol point and trigger of the farm works from where it is.
- At most 60,000 triangles per site. Ground as data in `camp-ground.json`, inside the caps.

**Never:** Loot, locks, new NPC routines, dialogue, quests, colliders on standing crops, invisible walls.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run / rerun | Prefabs and materials present | Each site's graybox replaced once; same poses, nothing twice | N/A |
| A model, parts file or material missing | Any | That site alone keeps its graybox | Error names what is missing |
| Trail and broken hurdle apart | `wilds.json` or the script changed | The rest is built | A warning names both files |
| A piece moved by hand, command rerun | Any | The house's furniture follows the house | N/A |

</frozen-after-approval>

## Tasks & Acceptance

**Execution:**
- [x] `Artworks/Starting area/Camp/Farm/` -- Y1, H1, F1 generated and judged
- [x] `Art/Environment/Camp/models/farm/Source~/build_farm_yard.py`, `build_managers_house.py`, `build_farm_fields.py`
- [x] `Editor/World/FarmBuilder.cs`, `Area1SitesBuilder.cs`, `Area1Farm.cs`, `SiteInteriors.cs`, `InteriorDaylightBuilder.cs`
- [x] `Assets/Tests/EditMode/FarmPrefabTests.cs`
- [x] `StartingTown.unity`, `camp-ground.json` -- placed, rebaked, ground laid, saved
- [x] `Artworks/Starting area/Camp/Farm/built/` -- by day and at 23:00 in Play
- [x] Docs

**Acceptance Criteria:**
- Given the built farm, when an agent paths from the fields gate to each work spot, seat, patrol point and room of the house, then each path is complete.
- Given the house's door, when the player walks in, then nothing is trespass and nothing can be stolen.

## Spec Change Log

- **2026-12-25.** Written after the models, from the plan of the barn's spec: the three sites went through the same script, builder and
  review as the barn, in the same run. The user has not reviewed this text.
- **Artworks.** Y1, H1 and F1 generated in Tripo Studio (20 credits each, approved), kept. 120 credits for the whole farm.
- **Choices to check.** House open to all, no chest; mill ox unyoked in the paddock; no light in the yard; two windows added to the house;
  barley and oats cut in part; stooks and haycocks solid ("crops" above means the standing corn).
- **Review.** Patched: table, chairs, bed and wash stand did not follow a moved house (now in its piece); the hearth had no flame or
  smoke; the herd ignored a moved byre; the worn track crossed the barn's rain cask.

## Verification

**Commands:**
- EditMode, whole suite -- expected: pass, no `error CS`

## Suggested Review Order

The four sites share it: see `spec-area-1-tithe-barn.md`.
