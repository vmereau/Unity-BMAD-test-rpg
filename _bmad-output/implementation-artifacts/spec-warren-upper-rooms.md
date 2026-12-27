---
title: "The Warren's tall huts have a room upstairs"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# The Warren's tall huts have a room upstairs

## Intent

**Problem:** The two tall huts looked two storeys high but had nothing above the ground floor (playtest note 2026-12-27 / 4).

**Approach:** Each has a floor, a hatch and a climbable ladder, for the player and for NPCs, with a few things lying upstairs, a window and its daylight.

## Suggested Review Order

- The floor and the hatch
  [`build_district_huts.py:622`](../../Assets/_Game/Art/Environment/Camp/models/district%20huts/Source~/build_district_huts.py#L622)

- The ladder
  [`DistrictHutBuilder.cs:26`](../../Assets/_Game/Editor/World/DistrictHutBuilder.cs#L26)

- What lies upstairs
  [`dress_huts.py:46`](../../Assets/_Game/Art/Environment/Camp/models/worker%20hut/Source~/dress_huts.py#L46)

- The window's light
  [`InteriorDaylightBuilder.cs:501`](../../Assets/_Game/Editor/World/InteriorDaylightBuilder.cs#L501)

- Test
  [`DistrictHutTests.cs:111`](../../Assets/Tests/EditMode/DistrictHutTests.cs#L111)

## Checked

`DistrictHutTests`, `InteriorDaylightTests`, `SiteInteriorsTests`. In Play the player climbed into hut 02 (7) and stood on its floor. Hut 02 (9) was only checked on the NavMesh.
