# CLAUDE.md — Assets/_Game/Prefabs/World/Warren

> Loaded when Claude accesses files in this folder. The generated Warren of `TentCamp` (`spec-area-1-warren`): the
> worker quarter behind the canteen stacked against the west bank (gallery with three huts, lookout, loft house,
> stilt hut, two bridges, den, sleeping shed, court fire), in movable pieces. Look, build brief and *As built*:
> `Art/Environment/Camp/WARREN_CONCEPTS.md`. Piece model: `Prefabs/World/EastCourt/CLAUDE.md` and the guard post.

---

## Pipeline

`Art/Environment/Camp/models/warren/Source~/build_warren.py` (loads the Wretches' Shelves' script as its library,
which loads the east court's and the warehouse's) → `Warren.fbx` + `Warren.json` → `Tools/World/Build Warren Prefab`
(`WarrenBuilder.Build`) → `Warren.prefab` → `Tools/World/Place Area 1 Warren` (`WarrenBuilder.Place`) → rebake →
the ground (paint, scatter, decals). The script is the only source of sizes and of each piece's first pose. There
is no `blender` on the PATH of this machine: run it in a Blender session,
`runpy.run_path(path, run_name="warren_run")`, then `ns["main"]()`.

- **Frames.** The root stands unturned at (−38, 0.5, 19). The bank row and the lookout are modelled in the bank's
  frame (`BANK_O`, `BANK_D`, yaw 17.14°: u along the bank's foot, v out of it); everything else in world axes.
  Upper floors are at one height (`DECK` 2.6, world y 3.1), the lookout at 3.8 (world 4.3).
- **The camp's common wood, mismatched:** `mismatch` in the script gives some boards of `Walls` and `Roof` the darker frame wood or the paler `Wh_ShinglePale`
  (`M_Camp_HutShellPale`), by a fixed seed, and `nail` puts a short board over some wall boards, inside their own
  length. No part, box or bed moves. After a run of the script, set the prefab's `Walls` and `Roof` materials from the model's in place (their slots change order). Parts named
  `Sacks`, `Cloth`, `Straw` take `M_Camp_SackCloth`, `M_Camp_Tarp`, `M_Camp_Straw`
  (`WarrenBuilder.PartMaterials`).
- **Pieces** (`Warren/Pieces/<name>`, 14; 44,336 triangles): `BankRow` (deck, three huts `Hut1_`–`Hut3_`, the bays
  under it, the log stair), `Lookout` (platform, bench, steps down to the gallery), `LoftHouse` (two floors, the
  upper one reached by the bridges only), `Bridge_West` (with the lantern), `Bridge_East`, `StiltHut` (two rooms,
  landing, head platform, plank stair), `Den` (still with its night glow, casks, table), `SleepingShed`,
  `CourtFire`, `Seat_A`, `Seat_B`, `StrawHeap`, `LeanTo`, `LatrineCorner`. Each carries its meshes, walk boxes,
  colliders, Not Walkable volumes and lights, built by `GuardPostBuilder.BuildPiece`.
- **Huts inside a piece** are built round the origin and shifted by `Warren.moved`, which prefixes the names of
  their boxes; `main` then numbers any two boxes of one piece that still share a name (a prefab save renumbers
  same-named objects, which loses a hand-moved pose).
- **Nothing a player uses is modelled.** The nine beds are `Bed_FloorPallet` goods (three under the gallery, two
  under the stilt hut, three in the shed, one under the lean-to): places to sleep, no owner. The Warren has no
  door, loot, seller or restricted area. Three camp workers sleep in its beds (two `BankRow`, one `StiltHut`) through
  hand children `NpcApproach` / `NpcSleepAnchor` on those goods, lost on a place run: re-add them
  (`Scenes/STARTING_TOWN.md` → Camp roster).
- **Goods** (`<piece>/Goods`, rebuilt on every place run, out of the bake): the floor beds, `Clutter_Straw` under
  the gallery, two bowls in the den.

## Place command

An authoring command on the hand-owned `TentCamp` (it uses `GameObject.Find`); rerunnable, never saves or bakes.

- Removes what the Warren replaces (`WarrenBuilder.Replaced`): `PlayersZone/worker-hut-02 (14)`–`(17)`,
  `WretchesCorner/worker-hut-21 (1)`–`(10)`, `worker-tarp-wretches (7)`–`(15)`,
  `Area1_Blockout/Latrine (1)`. `worker-hut-02 (6)`–`(13)` stay.
- Instantiates the prefab as `TentCamp/Warren` when absent; an existing root and its hand-moved pieces are left
  as they stand.
- Rebuilds every piece's `Goods` where the piece stands now.

## Moving a piece by hand

Move, turn or switch off the piece under `Warren/Pieces` (never a child), run the place command, rebake, save, then
the ground again (capture its hand edits, paint, scatter, save, decals, save). What does not follow on its own:

- **The upper level is one walk.** `BankRow`, `Bridge_West`, `LoftHouse`, `Bridge_East`, `StiltHut` and `Lookout`
  meet edge to edge: move one and the bridges no longer land. Move them together, or change the script.
- Worn lines, wet spots and print routes (`warren-*` in `camp-ground.json`) are world points. Grass and the litter
  anchored on `CourtFire`, `StrawHeap` and `Den` follow.
- A rebuild of the prefab moves every piece not overridden in the scene to the script's pose.

## Known limits

- **`Rail_Landing_S`** closes the stilt landing over the log stair: without it NPC paths cut from the stair up onto the landing's side, 0.5 m the
  player cannot climb. The stair's top is the only way on.
- **The log stair is stepped on at its foot from the east**, between its foot and the den's west end (1.9 m). The
  latrine's east screen stands 0.2 m south of the foot, so there is no way onto it from the south, and the stair's
  flank is too high to step on. Agents enter it from its west side.
- **No way under the lookout to the arrival gate**: it overhangs the eave of `worker-hut-02 (13)`. The way north is
  the middle lane (x −30).
- The den's floor is mostly closed to agents (table, benches, casks, still); the player walks it.
- The upper huts use the east court shell (eave 2.5 m over their floor): ridges reach world y 6.9. Checked on the
  build: the fort tower is clear from the arrival gate (S5), and the inner palisade's tops (5.2–5.8) stand 1.5 m
  or more over the den's and the shed's roofs. Jump runs from the lookout, the gallery, the landing and the sheds
  all ended inside the camp.
- `Bed_FloorPallet` is about 23,900 triangles: the nine beds weigh five times the Warren's model.
- The clutter anchor on `CourtFire` uses footprint 1.15: its ring collider is a 1.3 m square, and a smaller
  footprint loses most of the recipe (12 of 23 pieces placed).
- `WarrenPrefabTests` check the prefab as the script builds it, not hand-moved pieces, and
  `EveryDoorway_…StandsClear` does not see a doorway shut in by another piece: ask the NavMesh for a path into
  every room after a layout change.
- Not walked by hand: the play test was the edit-mode walker and jump sweeps.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/Warren/Interior` and `Camp/Warren/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The nine `FloorBed`s stay goods of the place command, at the same paths.
