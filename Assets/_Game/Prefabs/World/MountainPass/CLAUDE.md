# CLAUDE.md — Assets/_Game/Prefabs/World/MountainPass

> Loaded when Claude accesses files in this folder. The generated structures of the mountain pass west of Area 1
> (`spec-area-1-design-mountain-pass`): the Company's stone bridge and its gate, the passage mouth, the ancient broken bridge with a gallery
> inside it, the ruins, the road's dry stone walls. Loose rocks, props and cloth round them are not in the prefab: `Place Pass Dressing`,
> hand-owned root `PassDressing` (`Art/Environment/Pass/PASS_CONCEPTS.md`). The ruins are left plain: the user designs them.
> The ground: `Tools/World/pass_plan.py`, `docs/World/Areas/area-001/pass.json`. Camp, spots, gates in motion, falling slab: `PassOpeningPlacer`.

## Pipeline

| Step | What | Writes |
|------|------|--------|
| `Art/Environment/Pass/models/Source~/build_mountain_pass.py` (`blender -b --factory-startup -P`) | Every piece, the only source of sizes. Reads `pass-ground.bin`; helpers from the fort walls' and the warehouse's scripts | `MountainPass.fbx`, `MountainPass.json`, `Source~/MountainPass.blend` |
| `Source~/check_mountain_pass.py` (same way) | Walks a body over the exported colliders and the ground | nothing: PASS / FAIL, exit 1 |
| `Source~/view_mountain_pass.py` (`-- <folder> [view]`) | Twenty views on the planned ground, with Unity's textures | the renders |
| `Tools/World/Build Mountain Pass Prefab` (`MountainPassBuilder`) | The prefab; materials of the fort, the cave and the camp, none of its own | `MountainPass.prefab` (this folder) |
| `Tools/World/Place Mountain Pass` | The scene root `MountainPass`, and the terrain hole at the passage mouth, cut on every run | the scene, `MountainPassTerrain.asset` |
| `PassOpeningPlacer`, rebake, save | | |

- **After a change to pass.json near a structure:** export the ground, run the model script and its check, then the two commands.
- **After `Build Mountain Pass Ground`** run the place command again: the ground's heights close the tunnel.
- **After a prefab rebuild** run `PassOpeningPlacer`'s opening step again: its gates and falling slab point into the prefab, which a rebuild renumbers.

## Pieces (world x, z; root and pieces unturned, root at the origin)

| Piece | Where | What |
|---|---|---|
| `StoneBridge` | (−606, 130) → (−590, 86), roadway 58.0 | One arch, 36 m wide, on two ancient footings; parapets 1 m |
| `BridgeApproach` | its far end | Paving over the broken rim, the wall along the drop up to the gate, a low wall on the ledge's side |
| `BridgeGate` | (−583.4, 77.2) | 3.6 m clear, 11 m past the bridge: the foot ledge begins before it |
| `PassPortal` | (−766, 162.6), floor 64.03 | Gate 4 m wide, a tunnel 11 m long closed by fallen rock |
| `OldBridge`, `CrackedSlab`, `FarSlab` | (−664, 152) → (−669, 78), deck 60.04 | Gap 4 m; 6.6 m once `FarSlab` has fallen |
| `OldBridge_Gallery`, `FallenBlock` | along its east side, floor 51 | The hidden way: stairs of 37 steps at both ends, 1.6 m wide, 2.4 m high |
| `RuinsArch`, `RuinsHall`, `RuinsDen`, `RuinsSlabs` | shelf (−673, 60), y 60 | The den: x −676.5..−669.5, z 45.6..51.6, doorway 1.8 m at x −673 |
| `RetainingWall_A` / `_B` / `_C` | upper road | Kerbs 0.5 m where it is most exposed |
| `CornerWall`, `VistaRock`, `StoneSeat` | corner shelf (−331, 34) | Rock top 49.5, walked up from the shelf |

## Contract

- **`Solid`** is each piece's body: closed boxes, wedges and ramps in one `MeshCollider`, no renderer. The drawn parts have no collider. A bake reads the drawn parts; `Parapet`, `Roof`, `Kerbs` and `Frame` are Not Walkable.
- **`Leaf_L` / `Leaf_R`** of `BridgeGate` and `PassPortal` stand **shut and unturned**, pivot on the hinge line at the foot. Open: `Leaf_L` −90°, `Leaf_R` +90° round y. A bake ignores them: a shut gate stops bodies, not paths.
- **`CrackedSlab`, `FarSlab`** are whole: hide or drop the piece and its collider goes with it.
- **The gallery lies beside the gap, not under it**, and is roofed. With `FarSlab` gone the check finds no other way over: run it after any change there.
- **The hole** is 3 × 5 cells of `Terrain_MountainPass`, x −769.53..−766.60, z 160.16..165.04; inner corners sink to 63.4.

## Moving pieces by hand

Slabs, kerbs, the seat and the fallen block can be moved in the scene; a rebuild puts hand edits back. The bridges, gallery, gates and passage mouth can't: they fit the ground, the hole and each other.

## Known limits

- The passage mouth's rock wings and the rock over it are stacked blocks, and they still show as steps; only their feet are dressed.
- No LOD and no light. The gallery has only its slits and the daylight at the stairs.
- The kerbs guard three stretches, not the whole upper road.
