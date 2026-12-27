# CLAUDE.md — Assets/_Game/Prefabs/World/Groundworks

> Loaded when Claude accesses files in this folder. The timber that lines the camp's ground shapes
> (`docs/World/Areas/area-001/camp-ground-and-huts.md`), one prefab for every district, in movable pieces: the East Court's sunk
> square (`spec-camp-relief-east-court-ground`), the Warren's deck and stair, the Wretches' planks (`spec-camp-district-huts-and-ground`), the boardwalk to the arrival
> gate's south tower (`spec-arrival-tower-path`). Pitside's terrace is gone (`spec-wretches-pitside-ground-levelled`). Piece model: `Prefabs/World/Fishery/CLAUDE.md` and the guard post.

---

## Pipeline

1. `docs/World/Areas/area-001/camp-relief.json`: the shapes, in world x, z: `rect` (one height `y`), `mound` (only raises), `hollow` and `lane` (only lower; a lane's
   points carry their own height), the last three ending in a `slope` that meets the ground at `rim`. `Tools/World/Dig Area 1 Camp Relief`
   (`CampRelief`) sets the terrain samples inside each; later shapes win; it refuses over uncaptured heights and changes nothing on a second run.
   A shape made smaller, moved or removed leaves its old ground: add a rect that fills it. Then `Capture Area 1 Terrain Sculpt`.
2. `Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py` (loads the warehouse's script as its library, reads `camp-relief.json`) →
   `Groundworks.fbx` + `Groundworks.json` → `Tools/World/Build Groundworks Prefab` (`GroundworksBuilder.Build`) → `Groundworks.prefab`.
3. `Tools/World/Place Area 1 Groundworks` → `Area1_Blockout/TentCamp/Groundworks`, at the origin; refuses on undug ground. Then bake, paint,
   scatter, decals.

A changed shape needs the script again: `GroundworksPrefabTests` compares the timber with the shapes and with the dug ground.

## Rules for a dug edge

- **The terrain has a height every 0.977 m, so a drop takes one whole cell.** The timber must fill that cell: here a kerb ledge at yard height,
  then a seat tier 0.36 m over the floor (`SEAT`, a stool's height: the sitting clip needs it).
- **A stair needs its ground cut to floor height under its whole run** (its own shape). Its clear width is at most the cut's width plus a fifth of
  a cell on each side, or the ground shows through the outer ends of the low treads.
- A rectangle's edge between two samples does nothing; one that holds no sample is refused.
- Stairs: 5 risers of 0.17 m over two cells, walked on a sloped box (`Stair_Walk`) that crosses each tread at its middle, so feet stay on the
  wood; the same stair for the player and NPCs.
- NPCs climb 0.75 m, the player steps 0.3 m: every lining, crib and stair cheek carries a Not Walkable volume, on visible timber.
- **Everything over a dug place goes down with it:** seats, pickups, discovery triggers, routine spots and patrol waypoints (`NpcPatrolRoutes/*/WP_*`).
- **Grass grows through timber** unless `floors` in `camp-ground.json` names the piece (name prefix and half sizes), then repaint.
- **No log face at an edge people walk over**, even a hidden one: parts named `Logs` are Not Walkable and grow in the bake, so they cut the mesh between a deck
  and its stair (the Warren's deck). Close that end with the stair's own boards.
- **What the bake reads:** `Risers`, `Pegs` and `Rail` are ignored, `Logs`, `Boards` and `Rubble` are Not Walkable, the rest is walked on. A Not Walkable log a hand
  under a deck cuts the deck above it too: call the logs that carry a step `Risers`, and keep `Logs` for a rail.
- **`Arrival_TowerPath`** is fitted to `docs/World/Areas/area-001/arrival-tower-ground.json` (11 × 11 terrain samples), not to a shape: capture them again after a
  change of that ground, then run the script. `GroundworksPrefabTests.TheTowerPath_IsFittedToTheGroundThatIsThere` compares them.
- **Keep a shape off the rims of the terrain holes** (Shelves, cellars): their models are fitted to the ground there and their place commands refuse past 5 cm.
  `CampReliefTests.TheDugGround_LeavesTheRimsOfTheShelvesHoles` guards the Shelves.
- A shape's slope reaches `slope` metres past its outline, and a lane's end is round: width / 2 + slope past its last point.

## Known limits

- Moving a piece by hand does not move the ground: it only suits small shifts along the edge.
- The East Court's seats are eight `Seat_PitLedge` in the scene (`Camp/EastCourt/Seats`), not in this prefab: a moved lining leaves them behind.
