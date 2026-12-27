# CLAUDE.md — Assets/_Game/Prefabs/World/ForgeStore

> The Area 1 forge and Company store (`StartingTown` → `Area1_Blockout/TimberYard/ForgeStore`): one range of forge,
> cart passage with a loft over it, and store, round a court with an ox-shoeing stall. A script-built Blender model
> wrapped in a generated prefab, in pieces the user can move, plus a place command for the two men, their beds, spots,
> chests and restricted areas. Look, artworks and build brief: `Art/Environment/Camp/FORGE_STORE_CONCEPTS.md`; wood
> rules: `Art/Environment/Camp/CLAUDE.md`. Spec: `spec-area-1-forge-company-store`.

---

## Pipeline

`ForgeStore.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 0 | `Tools/World/Capture Forge Store Ground` (only after a terrain change under the plot) | `Source~/forge_store_ground.json` |
| 1 | `Art/Environment/Camp/models/forge store/Source~/build_forge_store.py` in Blender (in a session: `runpy.run_path(path, run_name="forge_store_run")["main"]()`) | `ForgeStore.fbx`, `ForgeStore.json` (parts file), `Source~/ForgeStore.blend` |
| 2 | `Tools/World/Build Forge Store Prefab` (`Editor/World/ForgeStoreBuilder`) | `ForgeStore.prefab` |
| 3 | `Tools/World/Build Area 1 Sites` (only when the instance is missing: a rebuilt prefab updates the one in the scene) | the instance under `TimberYard`, in place of the graybox `Forge` and `CompanyStore` |
| 4 | `Tools/World/Place Forge And Store` | the hand-owned objects below |
| 5 | Rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save (`Editor/World/CLAUDE.md` → Run order) | |

- The script is the only source of sizes and of each piece's first pose; the builder shares the piece code of
  `GuardPostBuilder` and the ladder code of `CampGatesBuilder` (`BuildLadder`).
- The origin is the layout's `forge` on world y 0, no turn. Sites seats the prefab only while `forge` and
  `company-store` are where the model was built (`ForgeStoreBuilder.CanSeat`); otherwise, or without the prefab, the
  model, the parts file or a slot material, it logs an error naming what is missing and builds the two graybox boxes.
- The model's earth slot is `M_Camp_Charcoal` (cinders, coal) and its cloth slot `M_Camp_SackCloth`
  (`ForgeStoreBuilder.Slots`).

## Pieces and contract

14 pieces under `ForgeStore/Pieces`: `Range` (forge, passage, loft and store in one, because they share walls and
roofs; with the hearth, counter, shelves, desk, both ladders and all seven lights), `AnvilStump`, `Workbench`,
`Grindstone`, `CharcoalBunker`, `IronRack`, `MendingHeap`, `OxStall`, `OxTrough`, `PassageCrate`, `PorchGoods`,
`PorchBench`, and the empties `EdricStool`, `StoreStool`: goods and three chests stand under `Camp/ForgeStore`
(`Editor/World/CLAUDE.md` → Interiors). The model is 59,909 triangles (cap 60,000); the two lanterns' kit meshes bring the instance to about 66,000.

- **Rooms.** Workshop (open to the lane and the court), Rainer's room behind the hearth wall, shop behind the porch, back
  room, loft. Doorways 2.1 × 1 m or more. The way behind the counter is 1.5 m wide at its north end: narrower, the
  NavMesh was cut and the Storekeeper could reach neither his post nor his bed.
- **The second way in:** ladder from the passage to the loft, ladder from the loft down into the back room
  (`Scripts/World/Ladders`). It passes neither the counter nor the shop. Both wear the `HutWood` skin; the model's own
  ladder meshes are switched off.
- **Kept clear:** the wood road, the Timberworks lane, the way past the forge at x −30, the passage.
- **Lights.** The hearth is a `ClockHearth`: a fire from 6 to 21, while Rainer works, banked to dim red embers at night. The
  passage and porch lanterns and the three candles (Rainer's room, back room, shop) are `ClockNightLight`. The candles' values are
  `ForgeStoreBuilder.SmallLights`, the hearth's are in `BuildHearth`; judge them in Play only.
- Tests: `Tests/EditMode/ForgeStorePrefabTests` check the layout as the script wrote it, not hand-moved pieces.

**The place command** settles hand-owned objects, reading the pieces as they stand:

| Follows | Objects |
|---------|---------|
| `AnvilStump` | `Camp/Forge/SmithingStation_Anvil`, Rainer (his spawn is his day spot) |
| `Range` | `Camp/Forge/EdricBed`, `Camp/CompanyYard/StorekeeperBed` (+ `Chest`, `Locked Chest`, owned by the Storekeeper), the brass scales, the Storekeeper, both `Spot_*_Night` |

Both men's block starting at 21 becomes Sleep in their own bed. `RestrictedAreas/RA_EdricRoom` (owner Rainer),
`RA_StoreBackRoom` (back room, loft and the opening between them, owner Storekeeper) and `RA_CompanyShop` (21–06) are hand-owned: built only when
missing (a warning when one no longer stands with the range); `Tools/World/Reset Forge And Store Restricted Areas`
rebuilds the three and touches nothing else. The place command also removes the old forge's and store
front's kit props, where they stood. It checks everything first (a switched-off `Range`, a turned root, a prefab older
than the parts file are refused), never saves, never bakes.

## Moving a piece by hand

Move or turn the piece itself under `ForgeStore/Pieces` (never a child), then:

1. `Tools/World/Place Forge And Store` when it was `Range` or `AnvilStump`.
2. The restricted areas do not follow: move their boxes, or run the Reset command after moving `Range`.
3. `Tools/World/Area 1 Hand Edits`: Scan, tick the `TimberYard/ForgeStore/Pieces/…` rows, Save. Sites owns the root, so
   a move that is not saved there is undone by the next Sites run.
4. Rebake the NavMesh and save the scene.
5. The ground: capture its hand edits, paint, scatter, save, place the decals, save. Grass follows the walls; worn
   lines, spots and decal routes are world points in `camp-ground.json`.

Own props go under `Camp/Forge` or `Camp/CompanyYard`, never inside `TimberYard`.

## Known limits

- The first placing replaced only the two graybox boxes instead of running Sites, to keep an unsaved hand edit
  elsewhere. Two trial Sites runs, not saved, gave the same poses.
- The passage is 2.4 m clear in a straight line between the ladder and the east posts, 2.6 m beside the ladder.
- Wall colliders end at the wall plate; above it the script's `gable()` stacks courses under the roof's slope. A straight box
  up to the ridge sticks out of the roof as an unseen wall, and none at all lets a man on the roof walk in.
- The prefab build keeps hand-moved pieces in the open scene (`FightPitBuilder.HandEdits` / `Restore`).
- The ox stall is empty (no animals yet).
- No charcoal litter outside the pieces: the clutter caps are full. The cinders are modelled into the pieces.
- An open door leaf or a wall hides a trespasser from Rainer at his anvil. He notices when he sees.
- The climb was checked in Play with the player's collider but driven by code, not by key presses.
