# CLAUDE.md — Assets/_Game/Prefabs/World/GangCorner

> Loaded when Claude accesses files in this folder. The generated gang corner of `TentCamp/MafiaZone`
> (`spec-area-1-gang-corner`): the smoke den under the boss's porch, the boss's cellar behind it (reached from the
> den only), the long room, the enforcers' row (Ketch's room, a twin hut), the market front, two canvas corners and the
> gang fire, in movable pieces. Look, build brief and *As built*: `Art/Environment/Camp/GANG_CORNER_CONCEPTS.md`.
> Piece model: `Prefabs/World/EastCourt/CLAUDE.md` and the guard post.

---

## Pipeline

`Art/Environment/Camp/models/gang corner/Source~/build_gang_corner.py` (loads the boss compound's script, and through
it the east court's and the warehouse's, as its library) → `GangCorner.fbx` + `GangCorner.json` →
`Tools/World/Build Gang Corner Prefab` (`GangCornerBuilder.Build`) → `GangCorner.prefab` →
`Tools/World/Place Area 1 Gang Corner` (`GangCornerBuilder.Place`) → rebake → the ground (paint, scatter, decals).
Headless: `blender -b -P "gang corner/Source~/build_gang_corner.py"` from `Art/Environment/Camp/models`. The script
is the only source of sizes and of each piece's first pose.

- **Frame.** The prefab's origin is world (33, 0.5, 20); pieces are named in world x / z in the script.
- **The camp's common wood** (`M_Camp_HutShell` / `M_Camp_HutShellDark`): Pitside is told by sound building, not by tar on its walls. `sound` in
  the script tars the outer posts' feet of `KetchRoom` and `TwinHut` and lays a rubble foot round `KetchRoom`, all in their `Frame`.
- **Pieces** (`GangCorner/Pieces/<name>`, 17; 49,952 triangles of a 60,000 budget): `Den` (lean-to against the
  boss's rubble base, benches, pallets, the brazier and its light), `Cellar` (passage, room,
  casks and crates, the always-on lantern), `LandingCasks`, `LongRoom` (hearth and its light, bunks, table),
  `LongRoomPorch` (deck, steps, porch lantern), `CardCorner`, `TallyCorner` (both canvas on their own poles),
  `KetchRoom`, `TwinHut`, `MarketFront` (counter, awning, lantern), `GangFire` (ring, spit with a joint of meat, light; no pot: of the district fires only Washing Yard's has one), `Bench_North`,
  `Bench_South`, `Bench_West`, `LogSeat` (two flat stones each: the seat itself is a good), `DebtPost`, `FirewoodStack`. Each carries its meshes, colliders, walk boxes,
  Not Walkable volumes and lights (`GuardPostBuilder.BuildPiece`).
- **Two scripts share the cellar.** It lies under the boss's hall, whose floor is whole (the flight up into the hall
  and its railed opening were removed on 2026-12-21, `spec-gang-cellar-seal-and-porch-extension`). `CELLAR_PASSAGE`
  in `build_boss_compound.py` (the gap in the west wall's sill) must match the passage here, and the boss's `PORCH`
  west edge must be this script's `WALL_A` west face (its deck, roof and the strip out to the landing hide the den
  wall's top and the passage's cap; the script refuses otherwise). Change one, run both, build both prefabs, run the
  boss's `Reset Boss Compound Restricted Area` when its `RESTRICTED` boxes changed, then this place command.
- **The fire's seats are the game's seat prefabs** (`Seat_Bench`, `Seat_Log`), listed as goods of their pieces with a
  yaw that turns the prefab's +X to the fire; a goods kit name starting `Seat_` is instantiated from
  `Prefabs/World/Seats/` with its solid collider.
- **Nothing a player uses is modelled** except by the place command: the den's back door is `Poor small door`
  (`Door_SmokeDen`, unlocked, no key, save id `area1-smoke-den-cellar-door`); bunks and pallets are furniture.
- **Lights.** Five carry `ClockNightLight` (den brazier, hearth, porch lantern, market lantern, gang fire); the
  cellar's lantern is always on (no daylight reaches it). Shadowed ones go through `SiteLights.UseSiteShadowTier`.

## Place command

An authoring command on the hand-owned `TentCamp/MafiaZone` (it uses `GameObject.Find`); rerunnable, checks
everything before it changes anything, never saves or bakes.

- Removes the graybox it replaces (the lodge, hut 25, the three hut 28s, two tarps, the graybox fire).
- Instantiates the prefab as `MafiaZone/GangCorner` when absent; an existing root and its hand-moved pieces stay.
- Rebuilds every piece's `Goods`; cuts the cellar's terrain holes (also cut by a terrain run:
  `GangCornerBuilder.CutHoles` from `Area1TerrainBuilder`; cells are 0.98 m, so the holes are the script's `holes`
  cells, not the room's outline).
- Reads the pieces **as they stand**: hangs the door in the `Cellar` piece's frame, moves `SmugglersTunnel/KetchBed`
  and Ketch's bottle into `KetchRoom`, `Spot_Silas_Night` / `Spot_Cassius_Night` into `LongRoom`, and
  `Quests/HiddenStashQuest/Brann_GangFireSpot` beside `GangFire` (between the ring and the west bench).
- **Refuses before any change** when: a scene object, the prefab, the door or a seat prefab is missing; the holes
  don't fall on the terrain's hole cells; the boss's `House` piece is not where the parts file's `cellar.hall` says
  (house moved, or the two scripts a version apart) or still has a `Rail_Cellar_*` (a boss prefab built before the
  stair was removed); a corner already placed has its `Cellar` piece moved, switched off or deleted.
- Adds `RestrictedAreas/RA_BossCompound/Box_Cellar` only when the area has none (hand-owned afterwards). The box
  covers the room, not the passage or the den.
- Creates the empty hand-owned `Camp/GangCorner` for the user's own props.

## Moving a piece by hand

Move, turn or switch off the object under `GangCorner/Pieces` (the piece, not a child), rerun the place command,
rebake, save, then the ground (capture its hand edits, paint, scatter, save, decals, save). What does not follow:

- `Cellar` is tied to the boss's house and to the terrain holes: the place command refuses when it has moved. `Den`
  leans on it: leave both where they are, or change both scripts. `Box_Cellar` does not follow either.
- `LongRoom` and `LongRoomPorch` are two pieces: move them together.
- Worn lines, wet spots and boot-print routes are world points in `camp-ground.json`; anchored litter (fire,
  firewood, market, landing casks) follows its piece.
- A rebuild of the prefab can renumber same-named children: compare hand-moved pieces before and after. It can also
  hand a changed piece's old `Goods` holder to the root (two seats stood in the middle of the square): the place
  command removes root-level `Goods`, so run it after every rebuild.
- `Reset Boss Compound Restricted Area` rebuilds `RA_BossCompound` without `Box_Cellar`: run this place command after it.

## Known limits

- **Walk rules found by the bake** (all in the script now): masonry is not Not Walkable (a sill under a doorway cut
  the floor above it); porch roofs stand 2.95 m over their decks.
- **The twin hut's porch:** the lowest step runs to the porch's west end and `PorchRail_W` closes that end, so NPC paths climb where the player can.
  Two `trodden` spots of `camp-ground.json` keep the grass off it.
- **The chimney stands 2.2 m over the roof.** At 0.85 m it was a step up, at 1.6 m a jump plus the controller's step
  offset still got onto it, and from its top a running jump clears the palisade
  (`TheChimney_IsNoStepUpFromTheRoof`).
- **The passage's walk ramp runs through the stone steps' noses** (the stone has no collider); its ceiling beams
  give 1.97 m.
- **A wall under a sloping roof gets several short collider boxes** (`plank_side`): one box as high as the high end
  stood a metre over the long room's roof at its low end, unseen, and gave a foothold beside the palisade.
- **Helpers that draw into the piece's `Furniture` mesh must be called inside `self.at(...)` through `self.cask`**,
  not with a mesh taken before the block: the market's two casks were drawn at the world's origin (colliders right,
  bounds 27 m wide), which threw the piece's clutter anchor into the east court. `EveryMesh_StaysNearItsPiece` guards it.
- Doors are runtime NavMesh links: in edit mode a path from the cellar stops at the den's door, and one from the
  landing at the hall's door. The cellar has no way into the hall (2026-12-21).
- From the boss's landing a running jump reaches hut 26's roof, and from its ridge the inner palisade can be jumped
  (the panels behind it are 5.3 m, the ridge 4.1 m). Older than this build (the den's roof is not needed for it);
  listed in `deferred-work.md`. The long room's roof (3.4 m at the palisade) does not give the jump.
- The den's brazier has no clutter anchor and no ash decal (the caps were raised for the fire, the firewood, the
  market and the casks only).
- Tests (`Tests/EditMode/GangCornerPrefabTests`) check the layout as the script builds it, not hand-moved pieces.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/GangCorner/Interior` and `Camp/GangCorner/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The model is 49,952 triangles. `BossStrongbox` in the cellar is an expert lock.
