# CLAUDE.md — Assets/_Game/Prefabs/World/CampSquare

> Loaded when Claude accesses files in this folder. The camp's square (`spec-area-1-camp-square`): stage, seven Company flags, inner gate with its
> guard's corner, the split-log wall towards the East Court and the goods along it, one prefab in movable pieces. Stands in
> StartingTown as `Area1_Blockout/CampSquare`. Look, build brief and verdicts: `Art/Environment/Camp/SQUARE_CONCEPTS.md`.

---

## Pipeline

1. `Tools/World/Capture Camp Square Ground` (StartingTown open) → `models/camp square/Source~/camp_square_ground.json`. Again after that ground changes.
2. `blender -b --factory-startup -P build_camp_square.py` (same folder; loads the camp gates' script as its library) → `CampSquare.fbx`, `CampSquare.json`,
   `CampSquare.blend`. The script's constants are the only source of sizes.
3. `Tools/World/Build Camp Square Prefab` (`CampSquareBuilder.Build`) → `CampSquare.prefab`. Refuses a malformed parts file and touches no scene.
4. First time only: `Tools/World/Place Area 1 Camp Square` (below). Then rebake if a mesh changed.

Checks: `CampSquarePrefabTests`. Fires: six entries of `FireEffectBuilder`.

## Contract

- **The root stands unturned at the world's origin**: a piece's pose in the prefab is its pose in the scene.
- 37 pieces under `Pieces`, each with its own meshes, `Colliders`, `NavMesh` volumes and lights: moving a piece takes them along.
- **Library slots with another meaning here** (`CampSquareBuilder.Slots`): cloth = the cart's sheet, earth = bark, pale shingle = freshly cut wood. A part
  called `Banner` takes `M_Camp_FlagCloth`.
- **What the bake reads:** `Deck` and `Steps` are walked on; `Iron`, `Rope`, `Banner`, `Skirt`, `Under`, `Rail`, `Sheet` are left out (Not Walkable timber
  right under or beside the deck's edge would cut the deck); the rest is Not Walkable. The whole deck stays walkable: the arrival scene plays on it.
- **The Warden stands 0.35 m inside the deck's east edge**: the east rail runs outside the deck. **The signpost stands just behind the north edge**: the north
  rail runs inside its posts.
- `Wall_N1` carries a `MarkBoard`, a flat board for the East Court's painted wheel.
- `CartCover` is only the load and its sheet: the cart is the kit's `SM_Cart_02` of `Camp/WallRun`, which has to stay.

## In the scene (placed 2026-12-27)

`Tools/World/Place Area 1 Camp Square` (`CampSquareBuilder.Place`) stands the prefab as the hand-owned `Area1_Blockout/CampSquare`.

- **The first time** it removes the graybox (`Graybox`: `InnerGate`, `CampCentre/Stage`, seven flags) and the kit pieces (`Camp/CampCentre/StageKit`,
  `Camp/InnerFence`, `Camp/WallRun` but its cart, one barrel of `Decor`). **Later runs** only clear graybox that came back: the instance, moved pieces and any
  new prop stay. To take the prefab's own poses again, revert the piece's overrides.
- It refuses, with nothing changed, without the model, parts file, prefab or scene, or while the East Court's gateway is still closed.
- **Sites leaves the same graybox out while the prefab exists** (`Stands`), and skips the hand edits saved for it (`Replaces`). `CampCentre` holds only
  `Flag_Warehouse` now; `Camp/WallRun` only the cart (the East Court's place command needs that root).
- Afterwards: `Place Area 1 Camp Marks` (the wheel is painted on `MarkBoard`; the signpost stands at (0.6, 27.8), moved 0.6 m north off `Basket_NE`), rebake,
  then the ground.
- Ground: zones `camp-square`, `inner-gate`, `inner-gate-guard` and everything `square-*` in `camp-ground.json`. Lines are world points: move them when a
  piece moves; the anchors `square-firewood` and `square-guard-basket` follow theirs.
- After a change of the stage or its bake, play the arrival scene (`Scenes/STARTING_TOWN.md` → Arrival sequence).
- `CourtPost_N` and the end of `Wall_N1` stand on `Stump_1` of the East Court's gateway.

## Known limits

- A piece moved by hand keeps its height: posts, skirt and wall are cut to the ground where they were modelled.
- The leaves do not open or shut.
