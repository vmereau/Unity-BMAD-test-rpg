# CLAUDE.md — Assets/_Game/Prefabs/World/CampGates

> The six other Area 1 camp gates, each a generated prefab in movable pieces: `ArrivalGate` (twin log towers),
> `CompoundGate` (the compound's cart gate), `FortGate` and `FieldsGate` (the ramp's twin gates), `QuarryGate` (toll
> gate) and `WoodGate` (the lumberjacks'). Look and build brief: `Art/Environment/Camp/GATES_CONCEPTS.md`; wood
> rules: `Art/Environment/Camp/CLAUDE.md`. The dock and wilderness gates are older: `Prefabs/World/DockGate/CLAUDE.md`.
> Specs: `spec-area-1-camp-gates`, `spec-climbable-ladders-arrival-towers` (the towers).

---

## Pipeline

The six prefabs are **generated**: never edit them or their scene instances' meshes by hand.

| Step | What | Writes |
|------|------|--------|
| 0 | `Tools/World/Level Arrival Tower Ground` (`CampGatesBuilder.LevelTowerGround`, safe to repeat), then the sculpt capture | the terrain under both towers and the landing before the south doorway |
| 1 | `Tools/World/Capture Camp Gates Ground` (`CampGatesBuilder.CaptureGround`) | `models/camp gates/Source~/camp_gates_ground.json`: the ground round each gate, in its frame |
| 2 | `Art/Environment/Camp/models/camp gates/Source~/build_camp_gates.py` in Blender (`blender -b -P`) | `CampGates.fbx`, `CampGates.json` (parts file), `Source~/CampGates.blend` |
| 3 | `Tools/World/Build Camp Gate Prefabs` (`CampGatesBuilder`) | `Prefabs/World/CampGates/<Gate>.prefab` |
| 4 | Camp Edge seats `CampEdge/ArrivalGate`; Sites seats `CompoundGate`, `RampGate` (the fort gate) with `RampGate/FieldsGate` under it, `QuarryGate` and `WoodGate` | the scene roots |

- **One script, one model, six gates.** The script loads the dock gate's (`build_dock_gate.py`, unchanged) through
  `runpy` as a library and takes the warehouse library from it (mesh helpers, materials, export). Each gate is a
  function (`arrival`, `compound`, `fort`, `fields`, `quarry`, `wood`) whose constants are the only source of sizes
  and of each piece's first pose; posts, leaves and props are fitted to the captured ground.
- **Parts file** (`version` 1): `{triangles, perGate, total, gates: [{name, feature, centre, yaw, groundY, pieces}]}`;
  each piece holds its pose in the gate's frame, its meshes (bake `notWalkable` or `ignore`: parts `Iron`, `Rope`,
  `Straw`, `Banner` are ignored, the rest Not Walkable), box colliders, Not Walkable boxes, lights and kit lanterns.
  The tower walls' boxes leave the loopholes open (`pierced_box`) and the hip roof's are stepped: no unseen solid. A new
  opening in the mesh needs its hole in the boxes.
  `GuardPostBuilder.BuildPiece` builds them.
- **Materials:** the importer holds the warehouse's remaps (`Wh_Frame` → `M_Camp_PalisadeLog`, `Wh_Tarp` →
  `M_Camp_Straw`, `Wh_Wood` → `M_Camp_HutShell`, …). A new slot needs a remap, or the build refuses the model.
- **Seating.** A gate is seated only while the layout's feature stands where the model was built
  (`CampGatesBuilder.CanSeat`: point and yaw within the tolerances). Otherwise the tool logs an error naming what to
  rerun and builds the graybox gate (compound, fort, fields, arrival) or nothing (quarry, wood: they had no graybox).
  The root is seated again after the hand edits are applied, so a stale edit of the old graybox root can't move it.
- **Tower ground.** Step 0 must run again after any terrain run that loses the sculpt: the towers' floors are fitted to those
  levels (`pads` in the ground capture).
- **Ladders.** The parts file's `ladders` list (name, foot position, yaw, height, half width) becomes a "Ladder (climb)" object in the
  piece, wired to `LadderConfig` and `OnLadderRequested` and dressed with the `PalisadeLog` skin, whose rungs lie where the climb
  clips put hands and feet; the model's own `Ladder` mesh is switched off (`Scripts/World/Ladders/CLAUDE.md`).
- Budget: 27,642 triangles for the six (arrival 17,414, compound 2,592, fort 1,829, fields 2,059, quarry 1,392, wood
  2,356); the tests hold 35,000.

## Pieces

| Gate | Pieces (under `<Root>/Pieces`) | Lights |
|------|--------------------------------|--------|
| `ArrivalGate` | `Tower_S`, `Tower_N` (hollow log towers 3.4 m wide: doorway on the camp side, ladder inside, hatch, deck at 8.2 m with a breastwork, hip roof, each with a torch basket), `Gangway` (with the banner), `Leaf_S`, `Leaf_N`, `NoticePost` | one `Torch` per tower |
| `CompoundGate` | `Gateway`, `Leaf_S`, `Leaf_N`, `Fenders`, `DropBar`, `Lantern` (kit lantern), `Crates` | the kit lantern's |
| `FortGate` | `Gateway` (squared posts, 13 pointed logs on the lintel), `Torches`, `Leaf_S`, `Leaf_N` | two on `Torches` |
| `FieldsGate` | `Gateway` (with the straw sheaf), `Hurdle`, `Box` | — |
| `QuarryGate` | `Gateway` (propped posts, no lintel), `PropStones` (chalk tallies), `TollBar`, `Bucket` | — |
| `WoodGate` | `Gateway` (with the horn), `Leaf` (saplings, flat against the outside wall), `Block` (with the axe; since 2026-12-23 by the north post: the timber yard's skids and way in took its place in the south) | — |

Lights carry `ClockNightLight` (off by day and in edit mode); judge them in Play only. The gangway
joins the two arrival decks, so either ladder reaches both.

## Moving a piece by hand

1. Move, turn or switch off the piece under `<Root>/Pieces/` (the piece, not a child).
2. `Tools/World/Area 1 Hand Edits`: Scan, tick the piece's row, Save. Without it the next Sites / Camp Edge run puts
   the piece back.
3. Rebake the NavMesh and save the scene.
4. The ground: capture its hand edits, `Paint Area 1 Camp Ground`, `Scatter Area 1 Camp Clutter`, save, `Place Area 1
   Camp Decals`, save. Litter anchored on a piece follows it (`wood-gate-block`, `fields-gate-box`); the worn lines
   (`<gate>-gate-way`), stony spots and decal routes do not: move their points in `camp-ground.json`.

A change to a gate itself goes into the script, then the prefab build, Camp Edge / Sites, rebake and the ground.

## Contract and tests

`Tests/EditMode/CampGatesPrefabTests`: parts file read and malformed ones refused, the layout still on the fitted
poses, every opening clear (cart-high box), the guards' spots free (`Spot_ArrivalGuard_Left` / `_Right`,
`Spot_RacketGuard_QuarryGate`, `Spot_BarnGuard_Gate`, `WP_Docks_GuardPost_Gate`, by collider reach), lights are night
lights, every piece where the parts file says with its meshes, modifiers, colliders and volumes, budget,
each arrival tower climbable from its doorway to its deck. They check
the layout as the script builds it, not hand-moved pieces.

## Known limits

- The boardwalk up to `Tower_S`'s doorway is a groundworks piece, `Arrival_TowerPath` (`Prefabs/World/Groundworks/CLAUDE.md`): it stays when the tower is moved.
- Moving an arrival tower by hand leaves the palisade clip behind: Camp Edge cuts the logs where the layout puts the tower.
- The fort gate's leaves open into the camp (downhill): outward they would hit the rising ramp.
- The fort lintel's pointed logs stand apart: a picket rather than A3's logs pressed together.
- The leaves don't move; shutting a gate is later gameplay.
- `hand-edits.json` still holds six rows for the old graybox `CompoundGate` (`Leaf_North`, `Leaf_South`, `Lintel`,
  `Post_North`, `Post_South`, `GuardPost`): each Sites run warns that they match nothing. Untick them in the Hand
  Edits window.
- From the square, NavMesh paths to the quarry floor and the wood camp leave by other openings (shorter); the gates
  themselves are open to agents and the player.
