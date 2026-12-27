---
title: "Level ground at Wretches' Corner and Pitside"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Level ground at Wretches' Corner and Pitside

## Intent

**Problem:** The Wretches' gully and its raised planks tripped the walk to and fro, and Pitside's terrace was in the way for no reason (playtest notes 2026-12-27 / 3 and 7).

**Approach:** Two level areas take the ground back on each side of a softer gully, with its planks flush with the paths. The terrace, its stair and its lining are removed; hut 26, its room and the card players came down with it.

## Suggested Review Order

- The shapes
  [`camp-relief.json:8`](../../docs/World/Areas/area-001/camp-relief.json#L8)

- The planks
  [`build_groundworks.py:329`](../../Assets/_Game/Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py#L329)

## Checked

`CampReliefTests`, `GroundworksPrefabTests`. NavMesh paths along the whole gully and into hut 26 are complete.
