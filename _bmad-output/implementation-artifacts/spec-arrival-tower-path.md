---
title: "A path up to the arrival gate's south tower"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# A path up to the arrival gate's south tower

## Intent

**Problem:** The slope to the south tower's doorway was awkward to walk (playtest note 2026-12-27 / 5).

**Approach:** A stepped plank boardwalk with a rail on the drop side, fitted to a capture of the ground.

## Suggested Review Order

- The boardwalk
  [`build_groundworks.py:333`](../../Assets/_Game/Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py#L333)

- Test
  [`GroundworksPrefabTests.cs:180`](../../Assets/Tests/EditMode/GroundworksPrefabTests.cs#L180)

## Checked

`GroundworksPrefabTests`. The NavMesh path to the tower's inside is complete, and in Play both guards went up and came down for their watch.
