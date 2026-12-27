---
title: "East Court: people sit on the pit's edge"
type: 'feature'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# East Court: people sit on the pit's edge

## Intent

**Problem:** Loose logs and a stool stood in the East Court's sunk square, in front of a lining already shaped like a bench (playtest note 2026-12-27 / 1).

**Approach:** The logs and the stool are gone and the fire sits in the middle. The lining's lower tier is a stool high (0.36 m) and carries eight seats, for the player and for NPCs. Ansel's evening seat is one of them.

## Suggested Review Order

- The seat's prefab
  [`SeatAndToolPrefabBuilder.cs:90`](../../Assets/_Game/Editor/World/SeatAndToolPrefabBuilder.cs#L90)

- The tier's height
  [`build_groundworks.py:43`](../../Assets/_Game/Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py#L43)

- The fire's place
  [`build_east_court.py:61`](../../Assets/_Game/Art/Environment/Camp/models/east%20court/Source~/build_east_court.py#L61)

## Checked

`GroundworksPrefabTests`, `EastCourtPrefabTests`. In Play at 19:30: Ansel sits on the edge, feet on the ground. All eight seats are reachable on the NavMesh.
