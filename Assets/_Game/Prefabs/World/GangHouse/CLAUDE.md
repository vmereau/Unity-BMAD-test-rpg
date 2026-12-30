# CLAUDE.md — Assets/_Game/Prefabs/World/GangHouse

> The Area 1 gang house (`StartingTown` → `Area1_Blockout/GangHouse`): the lodge on its rubble base, the camp ramp,
> the balcony, the deck, the walkway, the pier, the net frame, the basement behind a hidden door and the smuggling
> tunnel to the warehouse cellar, as one script-built Blender model wrapped in a generated prefab, plus a command
> that readies its site. The wilderness gate beside it is a second generated prefab
> (`Prefabs/World/DockGate/WildernessGate.prefab`). Look and build brief:
> `Art/Environment/Camp/GANG_HOUSE_CONCEPTS.md`; wood rules: `Art/Environment/Camp/CLAUDE.md`.
> Spec: `spec-area-1-gang-river-house`.

---

## Pipeline

`GangHouse.prefab` and `WildernessGate.prefab` are **generated**: never edit them or their scene instances by hand.

| Step | What | Writes |
|------|------|--------|
| 1 | `Art/Environment/Camp/models/gang house/Source~/build_gang_house.py` in Blender (`blender -b -P`, or in a session `runpy.run_path(path, run_name="__main__")`) | `GangHouse.fbx`, `GangHouse.json` (parts file), `Source~/GangHouse.blend` |
| 2 | `Tools/World/Build Gang House Prefab` (`Editor/World/GangHouseBuilder`) | `GangHouse.prefab` |
| 3 | `models/wilderness gate/Source~/build_wilderness_gate.py`, then `Tools/World/Build Wilderness Gate Prefab` (`DockGateBuilder`) | `WildernessGate.fbx`, `.json`, `WildernessGate.prefab` |
| 4 | `Tools/World/Place Area 1 Gang House`, with `StartingTown` open (once; again if the deck's, the basement's or the tunnel's plan changes) | Live terrain: the bank under the deck lowered, the hole over the basement; the old opening's barricades removed; `TollGates/TollGate_Wilderness` moved into the gateway |
| 5 | `Tools/World/Capture Area 1 Terrain Sculpt` if step 4 lowered anything, then `Rebuild Area 1 Gang Fence` and `Build Area 1 Sites` (both prefabs, the goods, the boat), rebake, save | The scene roots, `terrain-sculpt.bin`, the palisade's meshes, the NavMesh |

- The house's script loads the warehouse's (`models/warehouse/Source~/build_warehouse.py`) as a library: mesh
  helpers, materials, export. The gate's script loads the **dock gate's** and builds its `gate` and `leaf` parts
  with another seed: a change to the dock gate's sizes changes both gates.
- **Sizes are written once**, in the scripts. The builder reads colliders, walk surfaces, Not Walkable volumes,
  lanterns, lights and the hidden door from `GangHouse.json` (`version` 2); Sites reads the house's pose
  (`centre`, `yaw`, `floorWorldY`), the kit goods (`goods`) and the boat's place (`anchors.boat`); the place
  command reads the ground rectangles (`anchors.groundCut`, `groundCutInside`), the hole (`basement.hole`) and the
  tunnel's line (`tunnel.nodes`). **Written twice:** the house's pose (`CENTRE`, `YAW` in the script and the
  layout's `gang-house`: Sites builds the graybox house when they differ by more than 5 cm or 0.5°); the gate's
  (`CENTRE`, `YAW` and the layout's `wilderness-gate`, which is what places it); the palisade's line (the layout's
  `gang-fence`, laid about 2 m off the house's west gable by hand); the tunnel's first point (`TUNNEL_PATH[0]` here and
  `SIDE_TUNNEL` in the warehouse's script: a test and the place command compare them); the two chests'
  world positions (the tests).
- **No ground capture.** The base, the piles and the ramp's feet are modelled deeper than the ground. The heights
  the script assumes (`CAMP_GROUND`, `WALKWAY_HEAD_Y`, `WATER`) were measured on the site: after a sculpt there,
  check the ramp's foot and the walkway's head.
- Materials: the builder copies the warehouse importer's remap (`Wh_*` → `M_Camp_*`) onto `GangHouse.fbx`, and the
  dock gate's onto `WildernessGate.fbx` (round logs on `M_Camp_PalisadeLog`), on every build.
- A missing model, a model object the parts file names, a malformed parts file, a non-`M_Camp_` material or a
  missing door prefab stops a build before saving. Without the house's prefab Sites logs an error and builds the
  graybox house and dock; without the gate's it builds no gate.

## Frame and contract

Local frame of the house: x along the house toward its **west** end (the chimney), y up, z toward the **camp**
(−z is the lake); origin on the main floor's top at the house's centre (world (43.5, 2.15, 53.5), turned 205°).

- **Root children:** `Model` (`Frame`, `Walls`, `Floor`, `Roof`, `Doors`, `Hearth`, `Base`, `Iron`, `Furniture`,
  `Shelters`, `Decks`, `Piles`, `Nets`, `Basement`, `BasementWalls`, `Tunnel`, `TunnelTimber`), the walk boxes
  `Floor`, `Balcony`, `Deck`, `Walkway`, `Ramp`, `Pier`, `Basement`, `Basement_Lake`, `BasementSteps`,
  `BasementLanding`, `Tunnel_0`…`Tunnel_5`, `Colliders` (`Walls`, `Roof`, `Doors`, `Base`, `Furniture`,
  `Structure`, `Rails`, `Tunnel`), `NavMesh` (the net frame, `TunnelStrip`), `HiddenDoor`, `DoorLantern`,
  `DeckLantern`, `HearthFire`, `BasementLantern`, `TunnelLantern_West` / `_Middle` / `_East`. Sites adds `Goods`.
- **Room** 9 × 6 m, plates 2.6 m above the floor, ridge at world y 6.8, chimney top 7.45 (limit 10: the
  tents-to-ruins line). Camp door local x −2.55..−1.45 in the +z wall, balcony door x 0.55..1.65 in the −z wall,
  both 2.1 m high with fixed leaves standing open inward. **No hatch**: nothing joins the room and the basement.
- **Kept clear for `HiddenStashQuest`** (hand-owned): Rocco's day spot at the top of the ramp, local (−2, −0.16, 3.45), facing the camp
  (spec-rocco-on-the-ramp-restricted-house), and his two chests against the lake wall: the goods chest at (−2.6, 0, −2.52), the food chest at
  (−0.1, 0, −2.49). The table and benches are west of the middle, the bunks along the east gable.
- **Deck** local x −5.8..4.8, z −6.5..−3.05 at world y −0.5; **pier** x 0..2.4 out to z −15, same height, with
  mooring stubs on its east side; **balcony** z −4.5..−3 at the main floor, railed along the front and at its east
  end, open at its west end onto the rocks (see **Rocky way**), else reached through the balcony door; **walkway** along the east end from the ground at z 0.6 down to the deck (10.8°), a pole rail on
  its outer side. The ground south of the walkway's head is the path: nothing is built on it.
- **Net frame** local x 0.9..3.3 at z −4.0, 0.95 m in front of the hidden door: solid, Not Walkable. The player
  slips behind it from either end.
- **NavMesh:** roofs, furniture, hearth, door leaves, base, piles and rails, nets, basement walls and the tunnel's
  timber carry a Not Walkable `NavMeshModifier`; `Frame`, `Walls`, `Iron`, `Floor`, `Decks`, `Basement` and
  `Tunnel` carry none. Goods and the door roots are left out of the bake (the doors' own `NavCut` volumes still cut
  their doorways, spec-npc-door-traversal).
- **Night lights** (`ClockNightLight`, dark by day): a kit lantern on a bracket left of the camp door, one on the
  balcony's second post over the deck, and `HearthFire`, a shadow-casting point light. Values: the constants at
  the top of `GangHouseBuilder`.
- **Wilderness gate:** the dock gate's gateway (2.5 m clear, 3.2 m under the lintel, two leaves standing open) at
  the layout's `wilderness-gate` (31.95, 52), turned 90° so its leaves stand on the camp side. No lean-to, no fire.
- Tests: `Tests/EditMode/GangHousePrefabTests` (doorways, walk boxes, deck above the water, Rocco's chests
  clear, heights, night and always-on lights, bake modifiers, the hidden door, the tunnel clear from end to end
  and meeting the warehouse's opening, the hole's cells, malformed parts refused, the gateway's opening).

## Basement

A rubble room under the house's lake side and middle: inside faces local x −3..3, z −2.4..1.5 (6 × 3.9 m), floor
at world y −0.5 (the deck's), 2.35 m to the joists.

- **The terrain has a hole over it.** `basement.hole` is a rectangle of the prefab's frame, which stands turned:
  every hole cell whose four corners lie inside it is cut (`GangHouseBuilder.HoleCells`; 35 cells today). The
  place command cuts it in the scene; the terrain tool cuts it again on every run (`CutBasementHole`, after the
  warehouse cellar's). A hole is not a height: the sculpt capture does not hold it.
- **The camp wall and both end walls are 1.5 m thick** (the lake wall 0.65 m). A hole is cut in whole cells, so up
  to 1.3 m of ground is left inside the rectangle's edge: the thick walls hide it. Along the lake wall the ground
  is lowered instead (`anchors.groundCutInside`, inside the footprint only, no bank round it). Before growing the
  room, run `GangHousePrefabTests.BasementHole_LiesInsideTheFootprint_AndOverTheRoom`.
- **Hidden door:** `HiddenDoor`, a nested `Prefabs/World/Doors/Poor small door` in the lake wall at local
  x 1.45..2.59, on the deck, behind the nets (hinge on the east jamb, opens into the room, stretched
  1.06 in height, save id `area1-gang-house-hidden-door`), **locked**: `Key_GangBasement` or a pick at Lockpicking 1
  (the builder sets the lock, `RouteDoorLocks`; spec-smuggling-route-locks-and-keys).
- **Stair well** at the west end (local x 0.45..3, z −0.27..1.5): a landing at the tunnel's level and five plank
  treads up to the room's floor, under one smooth ramp collider (`BasementSteps`, 28°).
- A beam on two posts under the joists, a slatted panel leaning beside the tunnel's mouth, boards closing the
  joists from below over the whole footprint (the floor's boards have no underside).
- **`BasementLantern`** on the east post always burns, with shadows (no clock: there is no daylight down there), while the camera is under the
  floor (`BuriedLight`, `BURIED_EYE_TOP`).
- **Stores** (`Goods`): three casks against the lake wall, three crates and three sacks along the east wall. Sites puts
  every goods prop below local y −1 (the basement's) under `Goods/BasementStores`, and adds a `FactRemovedObject` on
  `Goods` that hides it once `WorldFact_Smuggling_GoodsSeized` is true (set by Brossard's seizure,
  `SmugglersTunnel/Seizure`, spec-fact-driven-seizure); the room's three props stay. Wired by `GangHouseBuilder.BuildGoods`, so a rerun keeps it.
- Off limits too: `RA_GangBasement` (see `Scenes/STARTING_TOWN.md`, Restricted areas).

## Off limits

`RestrictedAreas/RA_GangHouse` (hand-owned; boxes `Room` and `Balcony`, local x −4.5..4.5, z −4.5..2.9, floor to plates), owners `NPC_StashOwner` and
`NPC_GangDoorman`, at any hour, never legal, for the gang's members too. The ramp, the deck, the walkway and the rocky way are outside it. Rocco gives his
work on the ramp, so no talk needs the player inside (what is in his chests does). By day he stands on the ramp's middle, before the
door: an agent pushes him aside and he steps back to his place. The basement has its own area (`RA_GangBasement`), with a legal window.

Who hears (flat distance, halved through a wall or a floor: a walker 4 m or 2 m, a runner 8 m or 4 m, a sneaker never):

| Hours | Rocco | Ketch |
|---|---|---|
| 06–18 | on the ramp: the room near his door | on the deck: the balcony's middle (local x −1..3) and the room round the food chest |
| 18–21 | at the gang fire | still on the deck, same places |
| 21–02, 03–06 | at the gang fire | asleep in the gang's hut: nobody hears |
| 02–03 | at the gang fire | in the basement, under the room's middle: he hears it and comes up |

The balcony's open end, where the rocky way arrives, is out of Ketch's hearing for a walker.

## Rocky way

A way in for the player only (spec-gang-house-balcony-passage), open at all times: from the pocket behind the big rock by
the wilderness gate, between the west gable and the palisade, over three step rocks to the balcony's open end, two or
three jumps. A missed jump lands on the bank beside the deck, which can be reached that way too. No NavMesh joins it to the balcony.

- **Rocks:** hand-owned `Camp/GangHouse/BalconyPassage`, twelve kit rocks (`SM_Rock_06`, `08`, `09`, one `07`), no terrain change:
  `Step_Upper`, `Step_Middle`, `Step_Lower` are the way; `Flank_*`, `Foot_*`, `Lean_*` make it a bank; `Screen_Corner`, against the
  house's corner, hides the pocket from the ramp and its foot (only a head standing at the pocket's mouth shows, from 8.5 m; Rocco's sight range is 8 m, and he faces the camp).
- **The palisade is part of it:** the layout's `leastTops` keep its last three panels above a jump from the balcony's rail.
  Moving a rock, the rail or the fence means trying again, with the walk harness, that nobody gets over.
- **Who sees:** the racket guard sees the pocket (walking there is no crime). Ketch stands under the balcony's floor: he can't.
- Tests: `Tests/EditMode/GangHousePassageTests`.

## Tunnel

A drift shored with pole frames, split planks and packed earth, about 23 m: from the outer face of the south wall
of the warehouse cellar's side room, east under the terrace along world z 51.6, north under the wilderness
gateway itself (x 32.4), east again along z 54.2 into the house's west wall. Its line and depths are `TUNNEL_PATH`
(world coordinates) in the script; 1.3 m between the lagging, 2.1 m under the caps.

- **Depth:** its floor is at world y 0.1 at the side room, falls to −1.55 by x 30 and runs at **−1.7** from the
  gateway to the house (the water is at −2; no swimming starts there). It has to: the gate's west post is buried
  to y 1.04 at x 30.4, and the gang fence's logs to y 1.0 where the tunnel passes under them (x 33.6, then 36.5..37).
- **The gang fence is shallow for that reason:** `Area1BlockoutBuilder.LineBury` gives `gang-fence` panels 0.4 m
  under their lowest ground instead of 1.5 m. Lowering the ground under that line (a wider ground cut did, once)
  drops its panels into the tunnel: after any terrain change near local x 4.5..7.5, z −1..3, run `Rebuild Area 1 Gang Fence`, rebuild the
  palisade feet, rebake, run `GangHousePrefabTests` and `GangHousePassageTests`, and sweep the tunnel in the scene.
- **Route chosen against the rocks:** `SM_Rock_06 (17)`, `(18)`, `(19)` are buried from x 24 to 32, z 52 to 57,
  and the clump at x 34..39, z 46..53 goes deeper than the tunnel. Before moving the line, ray-test it against
  every collider from y −2.3 up.
- **Where it meets the warehouse:** the warehouse's model leaves an opening in the side room's south wall
  (`cellar.tunnel` in `Warehouse.json`: local x 6.7..7.9, 2 m high). The place command refuses when the tunnel's
  first point is more than 5 cm from that opening's middle with the warehouse where it stands.
- **Where it meets the house:** on the slant (25° off square). Its walls end on the west face; floor and roof run
  0.4 m further. The west wall's own colliders leave the way through (`Base_West_South` / `_North` / `_Header` /
  `_Foot`); the tunnel's walls (`Colliders/Tunnel`) line it.
- **No seam:** stretches that meet in line overlap by 8 cm, corners are closed by 0.2 m of packed earth behind
  the planks, and the earth layer runs behind every wall and over the roof.
- **Agents walk it when they hold the key** (spec-npc-door-traversal): `TunnelStrip` is gone. The tunnel lies between
  two locked doors (`Key_GangTunnel`), whose key-gated links are the only ways in, so a keyless NPC never paths into it.
  The basement is reached the same way, through the hidden door's link (`Key_GangBasement`).
- **The hidden door's NPC way:** no NavMesh is left between the lake wall and the net frame, so `BuildHiddenDoorNavPath`
  gives its `DoorNavLink` an authored deck end (`NavMesh/HiddenDoor_DeckEnd`, 0.6 m past the nets' east end) and a via
  point outside the door (`NavMesh/HiddenDoor_Via`). NPCs walk behind the nets like the player. Rerunning the prefab
  build keeps both.
- Three lanterns always burn in it (`TunnelLantern_*`), with shadows, buried like the basement's. `TunnelLantern_East` hangs one frame short of
  the door's frame (`door_leg - 1`), clear of the leaf.
- **Door at the basement's end:** `TunnelDoor_Basement`, a nested `Poor small door` hung on the house side of the
  last stretch's shoring frame outside the west wall (about 1.65 m from its outer face): the leaf (1.1 m) covers the
  frame's props (1.04 m apart), swings toward the house along the straight tunnel, nothing is modelled for it. The
  script picks the frame (`tunnel_door`, which raises when no frame leaves room for the leaf's swing) and writes
  `tunnel.door` (hinge position, yaw, scaleY, openAngle) to the parts file; the builder refuses a parts file
  without it. Locked with `Key_GangTunnel` (Lockpicking 1), save id `area1-gang-house-tunnel-door`, out of the bake.
  The slanted mouth on the wall itself (about 1.59 m wide, a landing only 0.3 m deep in front of it) has no room
  for a leaf. The tunnel's other door is the warehouse's (`Warehouse/CLAUDE.md` → Tunnel opening).

## What the place command does

`GangHouseBuilder.Place` edits hand-owned objects by design (it uses `GameObject.Find`); it never saves or bakes.

- **Ground:** lowers the bank inside `anchors.groundCut` (under the deck) to world y −0.9, under a bank that rises
  0.6 m over 1.2 m, and the ground inside `anchors.groundCutInside` (the basement's lake side) with no bank. It
  never fills; a second run changes nothing.
- **Hole:** opens the basement's cells.
- **Removes** every scene root named `SM_Barricade_*` standing in the old opening (world x 27..39, z 49..58).
- **Moves** `TollGates/TollGate_Wilderness` so that its zone box is centred on the gateway.
- **Refuses** (nothing changed) without the terrain, the toll gate, both parts files, or when the tunnel does not
  meet the warehouse's opening.

## Known limits

- `hand-edits.json` pins the old graybox (`GangHouse/BackDeck`, `Post_*`, `Skirt_*`, `Ramp`): each Sites run warns
  that they match nothing. It also pins `Barricades/NotWalkable_0` and `_1` to where two of the removed barricades
  stood: one of them now lies across the west half of the gateway, and the two barricades left at (70, 18) have no
  volume of their own. Untick all of them in the Hand Edits window, rerun Sites and rebake.
- The palisade's panels follow the terrain: between the gate and the house's corner the `gang-fence` logs start
  inside two boulders (`SM_Rock_07 (7)`, `SM_Rock_06 (25)`).
- The palisade ends in the lake about 1 m deep: the player can swim round it.
- From the top of the big rock by the gate (`SM_Rock_06 (25)`) one jumps onto the house's roof, and from the roof over
  the palisade. It was so before the rocky way; not closed.
- The camp and balcony doors are fixed open leaves; they never close; what keeps people out is the restricted area.
- The balcony's lean-to roof is rough boards on pole rafters (the artwork drew shingles).
- The nets are two layers of cord: the hidden door shows through them from close by.
- 19 kit props (`Goods`) are 24,280 triangles at LOD 0 and the six kit lanterns about 12,000: with them the whole
  site is about 94,000 triangles, over the 90,000 planned.
- A camera render from inside the tunnel crashed the editor once in Play (cause unknown); edit-mode captures of
  the same views work.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/GangHouse/Interior` and `Camp/GangHouse/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The model is 48,344 triangles. The quest containers (`CompanyStrongbox`, `BasementCrate`, `DropCrate`, Rocco's two chests…) are not part of it.

**Rocco's corners** (`rocco_corners()` in the model's script) say what each chest holds: a larder shelf (bread, basket, jar, jug) at x −0.3 over the
food chest, a shelf with ledgers, scales and a candle dish at x −2.6 over the goods chest, a barrel and two crates between them. Rocco also owns
`GangHouseChest`, by the camp door (Beginner lock): if it is ever deleted and furnished again, put it back in
`SmugglersTunnel/Seizure._containers` by hand. In Play the room's daylight only comes on with the **player's camera** inside: a capture from a
temporary camera shows it dark otherwise.
