# CLAUDE.md — Assets/_Game/Prefabs/World/FortSideEntrance

> Loaded when Claude accesses files in this folder. The generated Area 1 fort side entrance: the cliff under the
> fort's north wall clad in kit rocks, the treadwheel crane on its stage, the wall hoist, the dressed foot path to
> the postern, the sentry corner and the drop zone, in movable pieces. Look, verdicts and as built:
> `Art/Environment/Camp/FORT_SIDE_ENTRANCE_CONCEPTS.md`. Spec: `spec-area-1-fort-side-entrance`.

---

## Pipeline

| Step | What | Writes |
|------|------|--------|
| 1 | `Tools/World/Capture Fort Side Ground` (`FortSideEntranceBuilder.CaptureGround`) | `Art/Environment/Fort/models/fort side entrance/Source~/fort_side_ground.json` (x 4..48, z −40..−12, 0.5 m step) |
| 2 | `Source~/build_fort_side_entrance.py` in Blender (`runpy.run_path(path, run_name="fse")`, then `main()`; or `blender -b -P`) | `FortSideEntrance.fbx`, `FortSideEntrance.json` (parts file), `Source~/FortSideEntrance.blend` |
| 3 | `Tools/World/Build Fort Side Entrance Prefab` | `FortSideEntrance.prefab` here |
| 4 | `Tools/World/Place Area 1 Fort Side Entrance` | the hand-owned `Area1_Blockout/FortSideEntrance` (on the world's origin); removes the graybox `WorkshopYard/Hoists` |
| 5 | Rebake (`Editor/World/CLAUDE.md` → NavMesh bake), save, then the ground: capture hand edits, paint, scatter, save, decals, save | |

- `Source~/cliff_cladding.py` is the rock plan (pure Python, `python cliff_cladding.py` prints the counts): it reads
  the ground capture, finds the faces steeper than 50°, and lays the mountain pack's slab rocks
  (`TheMessengerMountain/SM_Rock_07/08/09`, about 1,200 triangles each, no LOD) flat against them in columns, foot
  to rim, about a metre proud, clear of the path lines (`PATH_*`) and never over the stage's deck (`STAGE`). The
  model script loads it and writes each rock's pose into its group's `rocks`.
- The model script loads the warehouse's script as a library (mesh helpers, `Wh_*` materials, export). Its own slot
  `Fs_Dressed` is remapped to `M_Fort_Dressed` by the builder (run `Build Fort Materials` first).
- The script is the only source of sizes and of each piece's first pose (the constants of its first block). The
  path points are written twice: `PATH_*` in `cliff_cladding.py` and the worn lines in `camp-ground.json`.

## Frame and contract

- The prefab's root stands on the world's origin, unturned: a piece's local position is its world position.
- Root → `Pieces` → one object per piece, with its meshes (by part name), `Colliders`, Not Walkable volumes, lights
  and, for a rock group, `Rocks` (kit prefab instances with the kit's own collider, under a Not Walkable modifier).
- Pieces: `Stage` (deck y 9.26, walk box, pole rails, block stacks, sled), `Crane` (treadwheel, mast, jib, hanging
  block with a collider, `Lantern_Jib`), `WallHoist` (scenery on the east wall's outer face, no collider),
  `Risers_Lower` / `Risers_Upper` (half-buried logs, no collider, ignored by the bake), `PathRail`, `RailLantern`,
  `Bench`, `Cairn`, `BendLantern`, `LeanTo`, `Brazier` (light `Fire`), `LimeCorner`, `DropZone`, `RockProps`,
  `Ladder` (scenery, not climbable), `Cliff_Promontory`, `Cliff_Rim`, `Cliff_Gully`, `Cliff_Scree`.
- The four lights carry `ClockNightLight` (they can only be judged in Play).
- The crane stays under the fort's merlons (y 16.3); its jib tip is over the drop zone, the block 0.75 m over the
  yard. The hoists are scenery: nothing is usable.
- Sites builds no graybox hoists while this prefab exists (`FortSideEntranceBuilder.Stands`); without it the old
  hoists come back on a Sites run.
- Budget 100,000 triangles (model about 8,200, rocks about 70,700).

## Moving a piece by hand

Move, turn or switch off the piece under `FortSideEntrance/Pieces` (the piece, not a child), or a single rock under a
group's `Rocks`; add rocks of your own there too. The root is hand-owned: no tool run replaces it, and the place
command leaves an existing root and its pieces as they stand. Then rebake and save, and run the ground again
(capture, paint, scatter, save, decals, save): grass and anchored litter follow the piece; the worn lines, spots and
decal routes are world points in `camp-ground.json`. In the scene the bench, cairn, brazier and lime corner stand
where the user put them (2026-12-15), not where the script does.

A rebuilt prefab reaches the scene instance on its own, except for what was overridden by hand: a moved piece keeps
its pose, a rock added by hand stays. A rock whose pose changed in a new plan moves unless it was moved by hand.

## Known limits

- **A sculpt of the cliff needs the whole pipeline again** (capture → script → prefab): rocks and posts are seated
  on the capture, not on the live ground.
- The stage's west lane is on the NavMesh; the east side (block stacks) and the deck north of the crane are not.
  A lane beside a Not Walkable frame needs about 1.4 m clear to bake.
- The gully's east spur and some rim ground stay bare grass between rocks.
- Not built: ivy, seep streaks, the drain spout, a dead tree.
- Tests (`Tests/EditMode/FortSideEntrancePrefabTests`) check the prefab as the script builds it, not hand-moved
  pieces: parts file, budget, crane height, the path line and the west lane free of the prefab's colliders, night
  lights, every piece and rock where the parts file says.
