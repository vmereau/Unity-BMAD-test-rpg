---
title: "Farm manager's bed clear of the wall"
type: 'bugfix'
created: '2026-12-27'
status: 'done'
route: 'one-shot'
---

# Farm manager's bed clear of the wall

## Intent

**Problem:** The bed in the farm manager's chamber stood 0.41 m through the south wall: its headboard showed outside the
house (playtest note 2026-12-26 / 1).

**Approach:** The bed moves 0.55 m north (local x 3.72 → 3.17), so its headboard stands 0.05 m off the plinth and 1.46 m of floor stay
at its foot. The script, the parts file and the scene hold the same place; the scene one was put back with
`Tools/World/Put Selected Interior Goods Back`. NavMesh rebaked: the bed's approach is on it, with a full path from the yard.

## Suggested Review Order

- The new place in the script that writes the parts file
  [`build_managers_house.py:229`](../../Assets/_Game/Art/Environment/Camp/models/farm/Source~/build_managers_house.py#L229)

- The same place in the parts file (the script was not run again: only this number differs)
  [`ManagersHouse.json:1948`](../../Assets/_Game/Art/Environment/Camp/models/farm/ManagersHouse.json#L1948)
