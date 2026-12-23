# CLAUDE.md — Assets/_Game/Prefabs/World/Stoneworks

> The Area 1 Stoneworks yard inside the quarry opening (`StartingTown` → `Area1_Blockout/WorkshopYard`): the masons'
> lodge with its cutting bay, the stone yard and saw, the sharpening lean-to, the loading bank and derrick, the masons'
> row and its fire, the weighing beam, the tally post and the ox pen. A script-built Blender model wrapped in a
> generated prefab, in pieces the user can move. Look and build brief: `Art/Environment/Camp/STONEWORKS_CONCEPTS.md`;
> wood rules: `Art/Environment/Camp/CLAUDE.md`. Spec: `spec-area-1-stoneworks-yard`.

---

## Pipeline

`Stoneworks.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 1 | `Art/Environment/Camp/models/stoneworks/Source~/build_stoneworks.py` in Blender (`blender` is not on this machine's PATH: in a session, `ns = runpy.run_path(path, run_name="stoneworks_run")`, then `ns["main"]()`) | `Stoneworks.fbx`, `Stoneworks.json` (parts file), `Source~/Stoneworks.blend` |
| 2 | `Tools/World/Build Stoneworks Prefab` (`Editor/World/StoneworksBuilder`) | `Stoneworks.prefab` |
| 3 | `Tools/World/Build Area 1 Sites` | the `WorkshopYard` root: the instance's `Pieces`, plus the graybox `Oxen` and `RubbleTip` |
| 4 | Rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save (`Editor/World/CLAUDE.md` → Run order) | |

- The script loads the fishery's and the warehouse's as libraries and is the only source of sizes and of each piece's
  first pose. The builder shares the piece code of `GuardPostBuilder` (`TryReadPieces`, `BuildPiece`).
- No ground capture and no place command: the plot is level (y 0.5–0.6) and nothing hand-owned needs readying.
- The prefab's origin is the layout's `stone-lodge` (35.5, −12.5); the lodge piece stands a metre west of it. Sites
  seats the prefab only while `stone-lodge` is where the model was built (`StoneworksBuilder.CanSeat`); otherwise, or
  without the prefab, the model, the parts file or a slot material, it logs an error naming what is missing and
  builds the graybox yard (`Area1Stoneworks`). The prefab build also needs the lantern, the bed prefab and
  `DayNightConfig`, and leaves the old prefab as it was when one is missing.
- Dressed stone is `M_Fort_DressedNew` through a slot remap (`StoneworksBuilder.Slots`); straw is `M_Camp_Straw`.

## Pieces and contract

Root at world (35.5, 0, −12.5), no turn. 29 pieces under `WorkshopYard/Pieces`, 49,050 triangles (budget 60,000):
`Lodge` (the room with its interior and candle, the bay with two bankers, the scaffold, the bay lantern),
`SharpeningLeanTo`, `Stack_0..3`, `StoneSaw`, `RoughBlocks`, `LoadingBank`, `Derrick`, `Hut_0..4` (each with its
`FloorBed`, a `Bed_FloorPallet` with no owner), `FireCorner` (the fire basket and its light), `FireSeat_0..2`,
`WeighingBeam`, `Sledge`, `ToolStore`, `TallyHut`, `TallyBoard` (with its lantern), `WashTrough`, `PenRails`,
`PenShelter`, `FeedStore`, `PenTrough`.

- **Kept clear** (checked by the tests against collider reach): the quarry road's lane (z −2.7..1.3 through the yard),
  the sledge track between the lodge and the pen, the walk to the fort's drop zone.
- **Doorways** 2.1 × 1 m clear or more: the lodge room's two, each hut's, the tally hut's. Huts stand on a 0.25 m
  footing with a 0.13 m doorstep.
- **Roofs** are Not Walkable for the bake but solid: a player holding jump gets onto every roof (as anywhere in the
  camp, `Editor/World/CLAUDE.md` → Climbability). Hut ridges stay under y 3.6 and the cliff behind the row stops a
  walker at z 8.3: a jump-climb sweep (1,104 runs from the ground, 72 from the roofs) found no way over a palisade.
- **The pen** is closed to agents by a Not Walkable volume in `PenRails` (rails too thin for a bake); the player can
  jump its rails both ways. `Oxen` (two graybox boxes) stand in it until the animals are designed.
- **Lights** (`ClockNightLight`): the fire basket, the bay lantern, the tally lantern, the room's candle. Nothing else.
- **`FireSeat_*` are pieces of their own on purpose:** inside `FireCorner` they widened its bounds, and the clutter
  scatter then laid the basket's ash ring on the seats' colliders, where every piece was rejected.
- Public ground: no restricted area, no owner, no routine spot of its own.
- Tests: `Tests/EditMode/StoneworksPrefabTests` check the layout as the script wrote it, not hand-moved pieces.

## Moving a piece by hand

Move, turn or switch off the piece itself under `WorkshopYard/Pieces` (never a child: its colliders would stay behind
as an invisible obstacle). Then:

1. `Tools/World/Area 1 Hand Edits`: Scan, tick the `WorkshopYard/Pieces/…` rows, Save. Sites owns the root, so a
   move that is not saved there is undone by the next Sites run; a piece switched off comes back (delete it instead).
2. Rebake the NavMesh and save the scene.
3. The ground: capture its hand edits, paint, scatter, save, place the decals, save. Grass and the litter of the three
   anchors (`FireCorner`, `PenShelter`, `FeedStore`) follow the piece. Worn lines, wet and stony spots, the four
   litter areas (bay, saw, stacks, bank) and the decal routes are world points in `camp-ground.json`: move them there.

A hut's bed is its child and moves with it. Own props go under a hand-owned root outside `Area1_Blockout`
(`Camp/Stoneworks`), never inside `WorkshopYard`.

A change to the model goes into the script, then steps 1–4 of the pipeline. Rebuild the prefab with StartingTown
open and compare the instance afterwards: saving a prefab again can renumber children that share a name
(`Editor/World/CLAUDE.md` → Ownership).

## Known limits

- `Oxen` and `RubbleTip` are still graybox. The ox boxes are placed from the layout's `ox-pen`, the rails from the
  script (`PEN`): move both together. A hand-moved `PenRails` leaves the boxes behind.
- The sharpening lean-to and the tool store are furniture, not rooms: no NavMesh inside them.
- One clutter piece of the bank's area lies under the loading bank's ramp, out of sight.
- Two masons (`CampWorker_Quarry4` / `5`, spec-camp-worker-roster) sleep in `Hut_0` / `Hut_1`'s `FloorBed` (still
  free, no owner) and work at the rough blocks and a stack. A Sites run replaces the yard, beds included:
  `StoneworksBuilder.SettleMasons` then puts back the beds' `NpcApproach` / `NpcSleepAnchor` and the beds of their Sleep
  blocks. Another sleeper in the row goes into its `Masons` table.
- The play test was a scripted walk (edit-mode walker along NavMesh paths to 19 places, held-jump sweeps) and a
  night capture in Play, not a walk by hand.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/Stoneworks/Interior` and `Camp/Stoneworks/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The model is 52,024 triangles. The huts' `FloorBed`s are in the prefab: after a prefab rebuild `CampWorker_Quarry4` / `5` lose their
Sleep block's bed (`NpcBedDataTests` says so); give them `Hut_0` / `Hut_1`'s again.
