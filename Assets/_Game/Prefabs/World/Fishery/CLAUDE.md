# CLAUDE.md — Assets/_Game/Prefabs/World/Fishery

> The Area 1 Company fishery (`StartingTown` → `Area1_Blockout/StagingYard`): the beach between the compound gate
> and the pier, and the pier that joins the warehouse quay. A script-built Blender model wrapped in a generated
> prefab, in pieces the user can move. Look and build brief: `Art/Environment/Camp/FISHERY_CONCEPTS.md`; wood rules:
> `Art/Environment/Camp/CLAUDE.md`. Spec: `spec-area-1-docks-fishery`.

---

## Pipeline

`Fishery.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 1 | `Tools/World/Capture Fishery Ground` (only after the plot's terrain changed) | `models/fishery/Source~/fishery_ground.json` (x −43..10, z 56..81, 0.5 m step) |
| 2 | `Art/Environment/Camp/models/fishery/Source~/build_fishery.py` in Blender (`blender -b -P`) | `Fishery.fbx`, `Fishery.json` (parts file), `Source~/Fishery.blend` |
| 3 | `Tools/World/Build Fishery Prefab` (`Editor/World/FisheryBuilder`) | `Fishery.prefab` |
| 4 | `Tools/World/Build Area 1 Sites` seats it as the `StagingYard` root at the layout's `staging-yard` | the scene root |
| 5 | `Tools/World/Place Area 1 Fishery` | removes the old kit deck pieces, moves the Dock Guard's three waypoints onto the pier as it stands, builds `RA_Docks/RA fishery pier` if absent |
| 6 | Rebake the NavMesh, then the ground: paint → scatter → decals (`Editor/World/CLAUDE.md` → Run order) | |

- The script loads the warehouse's as a library and is the only source of sizes and of each piece's first pose. The
  builder shares the piece code of `GuardPostBuilder` (`TryReadPieces`, `BuildPiece`).
- A missing model, a malformed parts file (`version` 1, pieces `Smokehouse` and `Pier` required) or a non-`M_Camp_`
  material stops the build. Without the prefab, Sites logs an error and builds the graybox yard and the old deck.
- When the fishery is seated, Sites no longer builds `Docks/DeckFloor_*`; it builds only the punt (`Docks/Boat`) at
  the parts file's `boat` anchor.

## Pieces and contract

Root at world (−24, 0, 65.5), y 0 = the quay's deck. 20 pieces under `StagingYard/Pieces`, 27,248 triangles (budget
50,000): `Smokehouse`, `SaltingLeanTo`, `BarrelStack`, `Firewood`, `ChoppingBlock`, `CartShed`, `Cart`, `BrokenCart`,
`Rack_0..2`, `GuttingStation`, `NetRack_0..1`, `MendingBench`, `FishTraps`, `SkiffOnRollers`, `SkiffKeelUp`, `Pier`,
`Float`. Each piece holds its mesh parts, `Colliders`, `NavMesh` (Not Walkable volumes and bake modifiers) and its
lights.

- **Moving a piece:** move, turn or switch it off in the scene, then save through `Tools/World/Area 1 Hand Edits`
  (the saved pose wins over the script's). After moving `Pier`, rerun `Place Area 1 Fishery` (waypoints follow).
  Clutter anchors name piece paths, so litter follows on the next scatter; worn lines and decal routes are world points.
- **Smokehouse:** enterable, door in the south gable (≥ 1 × 2.1 m clear), `Floor_Walk` and `Step_Door`; `SmokeFire`
  light on `ClockNightLight`. **Cart shed:** `ShedLantern`, same. Exactly two lights.
- **Pier:** `Stage_Walk` (x −2.8..6.5), `Finger_Walk`, `Head_Walk`, `BeachRamp_Walk`, `Stair_Walk`, all tops at y 0
  except the stair; the stage's east edge meets the quay at world x 6.5. The float (`Float_Walk`, y −1.75) is its own
  piece at the stair's foot.
- **Deck planks are baked.** A scene bake collects render meshes, not the walk-box colliders, so the `Deck` part must
  stay out of the script's `IGNORED` list or the head and float fall off the NavMesh.
- **Restricted area:** `RA_Docks/RA fishery pier` (x −10.2..6.5, z 63.5..77.3) is hand-owned once built;
  `Tools/World/Reset Fishery Pier Restricted Area` rebuilds it from the parts file. The beach is not restricted.
- Tests: `Tests/EditMode/FisheryPrefabTests` (parts file, doorway, deck level and quay join, lights, sight line,
  pieces and budget). The test assembly cannot see `Game.Editor` internals: it uses its own path constants.

## Known limits

- `SkiffOnRollers/Hull` is baked pitched the wrong way by the script (the `Frame` pitch sign); a saved hand edit on
  that part turns it onto the slope. If the script is fixed, untick that row in the Hand Edits window first.
- The punt (`Docks/Boat`) is pinned by a hand-edit row (north of the head's west half); the parts file's `boat`
  anchor only applies without that row.
- A `BrokenStretch` collider stands on the beach at about (−9, 63.2): walkers pass south of it to reach the ramp.
- No loot, fish items, NPC routines or stations yet: the fishery is scenery plus the pier's trespass area.
