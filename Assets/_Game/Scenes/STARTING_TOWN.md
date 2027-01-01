# StartingTown — Area 1 site layout facts

> Read before placing, moving or wiring anything in `StartingTown.unity` (the Company Encampment). Per-site layout
> facts, hand-owned roots and gameplay constraints. Zone table: `Scenes/CLAUDE.md`. How the tools that build
> `Area1_Blockout` run, what each one owns, rebuild order and rebake: `Editor/World/CLAUDE.md`.

NPC day/night spots and routines of the StartingTown cast: `Scripts/AI/NPC/CLAUDE.md` → StartingTown routine cast.

Ground of the starting corner and the docks (terrain layers, worn paths, wet spots, grass; hand edits must be captured):
`Editor/World/CLAUDE.md` → Camp ground, data in `docs/World/Areas/area-001/camp-ground.json`.

---

## Hand-owned scene roots

### WorkSiteManagers

Hand-owned root outside the builders (Warden's errand): the four work-site managers (`NPC_base Variant` instances) and
their all-day Stand spots:

- `QuarryOverseer` by the quarry sledge (219, −99)
- `TimberBoss` by the wood camp's east shelter (−214, 2)
- `LeadHunter` by the hunting camp fire (31, 222.5) from 07:00 to 19:00; his snares at dawn (24.3, 228.8), a log in the evening, the lodge at night
- `FarmReeve` outside the farm manager's house east door (−17.5, −62)

Recheck them if a site layout moves.

### SealedPassage (quest-002)

Hand-owned root outside the builders:

- `DaceHut` — graybox shed at (210.5, −95) with Krantz's owned key pickup on the table.
- `NewCut` — Company scaffold, tools and survey stakes at the cleft's ring end.
- `SurveyNumbers` — red marks on the Ruins 2 altar.
- `OdoRemains` — graybox seated body facing the altar + `OdoBundle`: a `Base_Container` with its chest visual off,
  `ContainerTakeFact` → `TokenTaken`, Luc's ring + bread + mushroom.
- `RingEntryTrigger` — `WorldFactTrigger` → `RingEntered`: `Shape` 17 m past the door, `Shape_GoatTrack` at the goat
  track's foot, `Shape_GoatTrackDrop` over the landing pit.
- `GoatTrack` — three cairns, and three `Monster_DarknessSpider Variant` on the shelf east of the ring, each with its own
  generated KilledFact.

Stefan (`WorkSiteManagers/QuarryWorker`) stands at `QuarryWorker_Spot` on the quarry floor 06:00–21:00 and at
`NpcRoutineSpots/Spot_QuarryWorker_Night` (Wretches' Corner fire) at night.

### HiddenStashQuest

Hand-owned root outside the builders: Rocco, two routine spots, and his two chests inside the gang house (spec-rocco-two-chests-gang-house).

- Rocco stands before his camp door, at the top of the ramp, 06:00–18:00, facing the camp (his chests are behind him, in
  `RestrictedAreas/RA_GangHouse`: the room and the balcony, his and Ketch's, never legal), then stands at the gang fire in Pitside 18:00–06:00.
- `BrannsFoodChest` (worker box, "Food Box"): five bread, two apples. `BrannsStash` (strongbox): 25 gold coins, the grain tally,
  `Key_GangTunnel`, `Key_GangBasement`, a silver plate. Both his, persistent, with no lock. Food from the first or gold from the second sets
  `WorldFact_HiddenStash_Taken`; `BrannsStash`'s list keeps bread and apple for saves older than the split.
- His third chest is `Camp/GangHouse/Chests/GangHouseChest` (Beginner lock), by the camp door.
- Recheck these placements if the gang house moves; do not run a builder to author this quest.

### Restricted areas

`RestrictedAreas` (scene root, hand-owned) holds `RestrictedArea` volumes: `RA_Warehouse` (warehouse interior, owners
`NPC_WarehouseGuard` and `NPC_WarehouseManager` (Basile, who sleeps in its tally room), 21–06 only since spec-place-warehouse-manager: the warehouse is open by day), `RA_WarehouseCellar` (the cellar under it, owner `NPC_WarehouseGuard` only, always, legal for the player once Basile lent its key; rebuilt by
`Tools/World/Place Warehouse Cellar`) and `RA_Docks` (layout `docks` rect clipped north of the warehouse, owner
`Faction_Company`, 21–06) and `RA_CookhouseStore` (the cookhouse's store room inside its boards, owners `NPC_Cook` and
`NPC_KitchenHand`, always; rebuilt by `Tools/World/Place Area 1 Canteen`) and `RA_GangBasement` (hand-placed,
owners `NPC_StashOwner` and `NPC_GangDoorman` by entity, always, 1 warning before a fight; boxes `Basement` in the house's 205° frame from the
stair landing to the lake wall, top under the main floor and clear of the deck, `TunnelNorthLeg` and `TunnelEastLeg`:
the tunnel's gang half from the leg under the gateway to the landing; legal for the player while
`DialogueFact_StashOwner_Run_Accepted`, until `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` /
`DialogueFact_StashOwner_Smuggling_Refused`: quest `GangNightRun`, see Gang run below) and `RA_GangHouse` (hand-placed, the house's room and balcony, same two owners,
always, never legal, 1 warning before a fight). An area's shape is every box under it:
`RA_Warehouse/TallyRoom`, `RA_WarehouseCellar/SideRoom` and `/Passage` and `RA_Docks/Quay` (the deck and the barge)
are child boxes rebuilt by `Tools/World/Place Warehouse Cellar`. Guards' waypoints live under `NpcPatrolRoutes/<NPC>`; routine spots under `NpcRoutineSpots`.
Keep all three out of `Area1_Blockout` (tool-rebuilt).

### GlossaryPlaces (spec-glossary-tab)

Hand-owned root: one `Found_<Place>` per Glossary place (`WorldFactTrigger` → `WorldFact_Found_<Place>`, poll 0.5 s,
child `Shape` box on Ignore Raycast), placed at its `docs/World/Areas/area-001/spatial.json` point on the terrain:
ground − 4 m to ground + 12 m, landmarks up to their height + 6 (the fort tower, the Tooth); `Found_WretchesPerch` only
around the perch (y 4–10) so the shelves below don't count. Two moved off their point: `Found_Lake` stands on the shore
east of the fight pit (67, 30; the lake point is mid-water) and the boxes are wide for open places (quarry 50 m, lake
shore 14 × 24, hut 6). The five camp districts (`Found_KettleYard`, `_WretchesCorner`, `_Warren`, `_EastCourt`,
`_Pitside`) are boxes over the whole district, kept off one another. A moved site: move its trigger with it. Not on Core, no save data of its own (the fact is saved).

### CampMarks (spec-camp-district-names-marks-post)

Tool-owned root, rebuilt whole by `Tools/World/Place Area 1 Camp Marks`: ten painted marks, two ways into each district,
and `Signpost` off the stage's north-east corner (0.6, 27.8; seven boards on four arms, a capsule on the pole). `SignNames` on the root shows the name of
the mark, board or trade sign the player looks at. Moving a hut that carries a mark, or the stage: change `camp-marks.json` and
run the tool again (`Editor/World/CLAUDE.md` → Camp marks). A new district: also a glossary place and its trigger.

**Landmarks** (`spec-camp-district-landmarks`), under the same root: washing lines over Washing Yard's way in from the square and by its water
corner (the second on the player's own hut, `worker-player`), the rag pole on `worker-hut-02 (4)` (7 m), the ox skull on the tall hut `worker-hut-02 (7)`, a water barrel between the
two logs of the Wretches' fire, and `TradeSigns` on the Company store, the forge, The Short Measure and the sick house. The East Court's
wheel is on its own `LanternPole` (5.5 m). Of the five district fires only Washing Yard's has a pot (the guard post's yard fire, outside the wall, keeps its own).

### District ground and huts (`spec-camp-district-huts-and-ground`)

Each worker district has one ground shape and one way of building. Shapes: `camp-relief.json`; timber on them: `TentCamp/Groundworks`; huts:
`Prefabs/World/Huts/CLAUDE.md` → District huts (names and plots are the old `worker-hut-*` objects).

| District | Ground | Moved with it |
|---|---|---|
| Washing Yard | Round hollow at (6.2, 39.6), floor y −0.1, about 0.6 m deep, soft slopes | Fire, repair trunk, card game, chopping block, the lane boards, Tam's box, a club pickup, `Spot_BeatenWorker_Campfire`, `Found_KettleYard`, a tent mate waypoint |
| Wretches' Corner | Three heaps under `Hovel_2..4` (floors at y 1.36); a shallow rain gully from the north bank past the fire, crossed by two plank ways level with the paths; the ground either side is flat, so it can be walked anywhere | The three hovels with beds, look volumes and two trade goods; `CampCast` `Shelves4` |
| The Warren | The lane from the canteen sunk to y −0.25 (x −31..−21, z 14.6); a bank at y 1.22 under the two `Stack` huts (x −25.5..−22.3, z 16.4..23.5), with a deck over the lane and a stair at its east end | `WP_3_Warren` |
| East Court | Sunk square (below) | see East court |
| Pitside | Level: the terrace under `Hut_LowTar` (26) and the card players was taken away (`spec-wretches-pitside-ground-levelled`) | `CardCorner`, the hut's interior and look volume |

- `CompanyGuard_NightPatrol/WP_4_Shelves` stands at (−11.2, 37.2), off the planks.
- The arrival walk crosses the gully's mouth and passes the hollow's rim: rerun it after a change of either shape.

---

## Camp edge

Built by Camp Edge (`Editor/World/CLAUDE.md` → Camp Edge for the procedure).

- The ring has four open gaps, plus the warehouse doors as a guarded way through: arrival (−38.4, 36.3, open towers, no
  blocker: the road beyond it climbs to the mountain pass, below), wood (−51, 5.6), quarry (55.8, −5.8) and `RampGate` (−6.9, −51). The hill
  closes it on the south (see **Fort hill**). The way to the bridge now passes a fifth opening, the `WildernessGate`
  (see **Lakeside**).
- Since `spec-area-1-camp-gates` all six are generated prefabs in movable pieces: twin log towers with a gangway at
  the arrival (torch basket per tower at night; hollow towers with a ladder each, decks at 8.2 m joined by the gangway;
  a plank boardwalk up to the south tower's doorway), the compound's cart gate (lantern), the fort gate (leaves open inward, two torches), the fields gate,
  the quarry toll gate (propped posts, toll bar aside) and the wood gate (one sapling leaf). Each has a small trodden
  ground zone and a worn line through its opening in `camp-ground.json`.
- West of (−31.5, −43.3) `outer-fence` runs along the hilltop, then turns east along the hill's north foot into the wood
  opening, because anywhere at the bank's foot a running jump from the hill clears the panels. Inside, that leaves a
  bank about 7 m high in front of the wall, and an empty shelf on the hill behind it. Test this line with a running start
  from 5 m out.
- East of the north palisade's end at (30, 51.9) stands the wilderness gate, and `gang-fence` carries the palisade on
  from it into the lake (see **Lakeside**). South of that it is still open round to the inner fence's east end,
  along the lake shore.
- The docks are outside the ring, inside the Company compound (below).
- `BrokenStretch` (x −1..7 on the north fence) is the collapsed wall under repair (`Editor/World/CLAUDE.md` → Broken
  stretch): stumps, leaning end logs, scaffold, hoist, quarry stone, a rope with rags, and new logs on the shore.
  **The player can walk out through it**, onto the shelf and the shore inside `RA_Docks` (restricted 21–06); agents
  cannot path through. The hunter's fire shows through it from the rock bank at its foot (x 1..8, z 47–51), and
  only as a sliver from the yard: the tarp bay's canvas and hut `worker-hut` hide it there
  (`Art/Environment/Camp/BROKEN_STRETCH_CONCEPTS.md` → Where the fire shows from). Add nothing tall on the shelf
  between the gap and (−24, 109): the scaffold and the hoist already stand at the west edge of that view.
- `outer-fence-4` has five panels; on the bank at its east end the panel tops reach y 8.6.
- All 13 palisade lines draw log walls (the 165 panels left standing by the saved edits, about 190,000 triangles); the colliders are still the 0.6 m boxes,
  so the player stops about 0.15 m short of the logs' face. The arrival towers and every gate are
  generated prefabs (`Prefabs/World/CampGates/CLAUDE.md`, `DockGate/CLAUDE.md`). Rails and lashings are on the camp side of each line (`Editor/World/CLAUDE.md` → Palisade log walls).
- **Feet of the walls:** the root `PalisadeFoot` (tool-owned, `Editor/World/CLAUDE.md` → Palisade feet) holds spoil, packing stones,
  digging vignettes and the skins of the six steep banks (west, north-west, river, compound, gang, east);
  `Environment/Rocks/PalisadeBanks` (hand-owned) holds 37 rocks in 11 groups. The banks are Not Walkable. The Company's side of the
  inner fence is kept clearer than the workers'. Nothing of it stands at x 22..39, z 50.8..55 but low spoil.

---

## Camp sites

`Fort`, `RampGate`, `Docks`, `BridgeRails`, `Barricades` and `HuntersFire` are built by Sites; the hand-built
`CampBridge`, `CompanyCliff` and `FightPit` are not (ownership: `Editor/World/CLAUDE.md`).

- **Docks:** the pier is part of the fishery prefab (`StagingYard/Pieces/Pier`): landing stage x −2.8..6.5 joining the
  quay at x 6.5 on the same deck level (y 0), finger to a T-head (x −5..6, z 73.5..76), a stair down to the float
  (`Pieces/Float`, y −1.75, x −9.9..−7.6), a plank ramp onto the beach at the stage's west end. `Docks` holds only the
  punt (`Boat`, hand-placed north of the head's west half). The Dock Guard's waypoints stand on the pier
  (`WP_0_Shore` (0.9, 64.6), `WP_1_WestTip` (−4, 74.6), `WP_2_EastTip` (5.2, 74.6)); `RA_Docks/RA fishery pier` covers
  the pier and float, not the beach.
- `StagingYard` is the **Company fishery**, an instance of the generated fishery prefab in 20 movable pieces
  (`Prefabs/World/Fishery/CLAUDE.md`): enterable smokehouse (door south, toward the road) with a salting lean-to, cart
  shed, drying racks, gutting station, net yard, two skiffs, west of the tents-to-fire strip and north of the delivery
  road. Ground zones `fishery-bank` (grass) and `fishery-beach` (trodden) in `camp-ground.json`.
- `GuardPost` (`guard-post`, which has a `yaw`, like `gang-house`) is the enterable house in the corner by the gate, with
  `Lockup` and `TallyShed` as closed shapes under it. The ground falls about 3 m across the house, so its floor sits at
  the highest point, a skirt closes the underside, and the 1.6 m ramp lengthens up to 7 m of plan until it is no steeper
  than 30°, with a warning if it can't (4.25 m of plan, 4.9 m along the slope, today). `walkway-guard-post` starts at a
  fixed point by the ramp foot, so move it if the ramp moves.
- The old `GuardPost` lean-to under `CompoundGate` is a separate object with the same name (the dock gate's is now
  part of its prefab).

---

## Fort hill

The plateau at y 10 is the fort, about 50 × 37 m.

- The perimeter runs about 1.5 m inside the rim, because a panel's bottom follows the ground and a line on the rim stands
  on the slope.
- Stone (`fort-wall-*`, Sites) faces the camp and the ramp: from the junction with `outer-fence-5` at (39, −37.7) along
  the north rim, through the ruin pillars and the tower, down the west rim to the cart gate. It must not reach down into
  the chamber around (−3, −44).
- The back (`hill-palisade`: from the cart gate round the south and east rims to that junction) is stone too since
  `spec-area-1-fort-walls`, the same masonry and base as the rest. The whole circuit is one generated prefab in movable pieces under
  `Fort/Pieces` (`Prefabs/World/FortWalls/CLAUDE.md`): keep at (0.8, −31) (top 26.6), three low towers on the back,
  the cart gatehouse, a timber bridge over the ruin pillars, a wall-walk at y 14.5 all round reached by two stairs
  in the bailey (west wall, south wall), and a breach under repair on the east wall at (48.8, −43) that the player
  can leave by (a 6 m bank outside). Without the prefab, or with a moved layout line, the graybox fort and the
  timber palisade come back.
- **Keep and dungeon** (`spec-area-1-fort-keep-interior`, contract in `Prefabs/World/FortWalls/CLAUDE.md`): the keep is
  hollow (8 × 8 m, floors at y 5.2, 10, 14.5, 17.95, 21.4, roof 24.8, joined by ladders) and stands over a dungeon at
  y 0.3 (room x 1.2..8.2, z −43.5..−36.5, corridor to the ladder at (2.6, −29.2)). Way in from the camp: the archway in
  the west bank at (−3.2, −40), facing the garrison, its iron gate raised for good, a Company guard beside it at
  (−4.6, −38.1) day and night. `RA_FortKeep` covers the rooms and the roof at all hours, not the threshold, the
  wall-walks or the bailey. Two terrain holes (inside the keep; behind the archway). Look volume
  `Environment/LookVolumes/FortKeep`.
- **Fort dungeon** (`spec-area-1-fort-dungeon`, contract in `Prefabs/World/FortDungeon/CLAUDE.md`): hand-owned `Area1_Blockout/FortDungeon`, behind the gate in
  the underkeep's east wall (8.2, −40). Upper level at y 0.3 (x 8..35, z −47..−34), deep level at y −7 (x 2..38, z −62..−36). Second way in: the stone
  shelter in the bailey (x 23.35..26.75, z −53.5..−45.8, door north onto the cobbled road from the cart gate). Both ways are locked and nobody holds a key
  yet. `RA_FortDungeon`, `RA_FortDungeonDeep`; spots `NpcRoutineSpots/FortDungeon`; the valley's water is split round it.
- **West bank rocks:** hand-owned `Area1_Blockout/FortWestCliff`, 36 kit rocks in five groups (`Rocks_North`, `_Podium`,
  `_Arch`, `_Portal`, `_Ramp`) from the keep's north-west foot to the gatehouse. Keep the archway, the guard's place and the
  road (x < −6) clear.
- The hand-placed tree `CompanyCliff/SM_LeafTree_01_2` at (29.2, −32.8) stands in the east wall-walk beside the
  postern and blocks it.
- `outer-fence-stub` runs from `RampGate` to the west wall, so the ways onto the plateau are the ruin pillars at
  (23.3, −34.6), the cart gate at (9.2, −66.2) (`Fort/Pieces/Gatehouse`), the dungeon's archway and
  the keep's ladders (restricted, guarded; out by the guardroom doors onto the wall-walk) and, for the player only, the breach.
- `ramp-gate` and `fort-cart-gate` have a `yaw`, and `BuildGate` turns everything with it. Keep a gate square to its
  road, because the leaves swing back along local +X and stand in the lane at an angle. `RampGate` has no lean-to: there
  are rocks on the camp side and the road on the other.
- The ramp's lower half is outside the palisade on purpose, with `RampRail` on its outer edge, so the cart gate is the
  real defence.
- The hill's rim notch keeps the stone line at z ≈ −37.
- **Side entrance** (`spec-area-1-fort-side-entrance`, hand-owned `Area1_Blockout/FortSideEntrance`, contract in
  `Prefabs/World/FortSideEntrance/CLAUDE.md`): the north cliff (x 20..42, z −37..−20) is clad in kit rocks; a
  treadwheel crane stands on a plank stage on the promontory (x 22.2..26.7, z −29.6..−24.1, deck y 9.26), its jib
  over the drop zone at (24.7, −19.8); a wall hoist hangs over the gully at (35.1, −35.9); the foot path (22, −21) →
  (13, −26.3) → (22.5, −33.8) has log risers, a rail and two lantern posts; a sentry lean-to stands against the wall
  end by the postern. Keep the path lines and the stage's west lane clear. The bench, cairn, brazier and lime
  corner stand where the user moved them, and the user raised the ground a little at x 24..27, z −33.5..−29.5.
- The old inner fort walls are gone, so `House` and the big building stand in an open bailey until the interior is
  designed.
- `path-fort-ramp` is both paint and a sculpt: the hill is hand-sculpted, so a generated ramp would add to those edits
  instead of replacing them. Grade it with `Tools/World/Grade Area 1 Fort Ramp` (`Editor/World/CLAUDE.md` → Grading
  tools).
- No trees grow in the fort rectangle (`zone-3`) or within 6.5 m of the ramp line.

---

## Lakeside

The camp's east side is open.

- `outer-fence-4` joins the inner fence's east end at a diagonal, and north of that the lake side has no palisade, only
  the hand-placed `SM_Rock_*`.
- The knee-high graybox `ShoreRail` was deleted from the scene by the user (2026-12-17). The blockout tool still builds it and
  `hand-edits.json` still pins its parts: save it as removed in the Hand Edits window before a Camp Edge run.
- **Fight pit:** the bank comes from the terrain tool (`fight-pit` feature; capture rule in `Editor/World/CLAUDE.md` →
  Valley terrain), but the `FightPit` root is hand-owned: Sites doesn't build it, so edit it
  freely. `FightPit/Ring` is the generated pit in 31 movable pieces (`Prefabs/World/FightPit/CLAUDE.md`), with the lakeside's
  fire, lean-to and betting table, the washing place and the lookout. The rock face behind it, up to the boss's garden, is `PalisadeFoot`'s `pit-cliff`. The
  user's own props go under `Camp/FightPit`. The crest is highest towards `fort-tower` and the gap faces
  north. Arena fights: `FightPit/Arena` (`ArenaMatch`, at the ring centre (52.5, −0.83, 24), ring radius 7 as a rule, wait spot
  2.5 m south of the centre); `Scripts/World/Arena/CLAUDE.md`. The tower looks down into the bowl, so from a top eye at y 26.6 the bank alone hides only the near half of the
  floor.
- **GangHouse** (`spec-area-1-gang-river-house`) is an instance of the generated
  `Prefabs/World/GangHouse/GangHouse.prefab` (contract, pipeline and known limits: that folder's `CLAUDE.md`; look:
  `Art/Environment/Camp/GANG_HOUSE_CONCEPTS.md`), at (43.5, 2.15, 53.5) turned 205°: one room on a rubble base, a
  ramp to its camp door, a balcony over the lake, a deck at y −0.5 along the base's foot, a pier out to the boat
  (`GangDock` now holds the boat alone) and a walkway down its east end, the way to the deck on foot (the rocky way at the other end also comes down there). It
  stands on the tents-to-ruins line, with the ridge at y 6.8 and the chimney at y 7.45; keep both under y 10.
  `HiddenStashQuest`'s two chests are on the main floor's east half; Rocco's day spot is on the ramp.
- **Basement and smuggling tunnel:** behind the nets on the deck a door (`GangHouse/HiddenDoor`, locked: `Key_GangBasement` or Lockpicking 1) opens
  into a rubble basement under the house (a terrain **hole**: heights unchanged, sculpting under the house shows
  nothing). From its west end a shored tunnel runs about 23 m underground, under the gang fence, the wilderness
  gateway and the terrace, to an opening in the south wall of the warehouse cellar's side room. Its floor is at
  y −1.7 from the gateway to the house, 0.3 m above the lake. Agents cannot path through it or through the hidden
  door. A locked door at each end of the tunnel (`Key_GangTunnel`; see Smuggling route holders below). Restricted: `RestrictedAreas/RA_GangBasement` (basement + the
  tunnel's gang half). The NavMesh reaches partway into the tunnel from the basement: an agent whose routine target is
  unreachable walks in to about (32.7, −1.65, 51.7) and stops. Add nothing buried or heavy on its line (x 22..39, z 50.8..55; the
  rocky way's rocks there end above its roof, `GangHousePassageTests`) and
  do not lower the ground along the gang fence: the fence's panels would drop into it.
- **Wilderness gate:** `Area1_Blockout/WildernessGate` at (31.95, 52), a cart gateway (2.5 m clear, leaves open
  toward the camp) between the north palisade's end and `CampEdge/gang-fence`, which runs over the rock clump, down
  the bank about 2 m west of the gang house (the rocky way to its balcony runs between: `Prefabs/World/GangHouse/CLAUDE.md`)
  and into the lake about 1 m deep (the player can swim round it). The five
  hand-placed barricades of the old opening are gone; `TollGates/TollGate_Wilderness` stands in the gateway and
  the racket guard's post (`Spot_RacketGuard_WildernessGate`, (33, 49)) is 3 m inside it. The bridge is outside.
- **East shore** (`spec-area-1-east-shore-rocks`; plan: `docs/World/Areas/area-001/east-shore.json`; command and
  ownership: `Editor/World/CLAUDE.md` → One-shot authoring commands). `Environment/Rocks/EastBank` holds the Medieval
  Docks rocks of the shore (`Shore_*`) and one older rock; the garden's rocks gave way to the bank `pit-cliff`. The bank from
  (59, 35) to (70, 20) falls to the water over 2–3 m; a ramp from (64.8, 24.2) goes down to a gravel shelf at
  (65.2, 31.2), y −1.5, with the fight pit's washing place on it, also reached by swimming.
- **The boss garden can be climbed into:** no invisible wall closes it (the user deleted `GardenWalls`, 2026-12-17). Walking
  never gets in; holding jump does, over the bank. Every way in measured lands inside
  `RA_BossCompound`, so it counts as trespass. The thief's log was built and removed by the user: don't add it again.
- **East path:** open, with the pit's lookout beside it (`Ring/Pieces/LookoutBench`, `LookoutFence`, about (70, 18)). Keep
  rocks off x 66.5–68, where the NavMesh path to the quarry opening runs.
- The nine black `SM_Rock_06` of `Environment/Rocks/WarehouseShore` draw with `M_Camp_RockTall` as a scene override.
- `lakeside` is open ground with no trees and no tents (`Area1TentCamp.TryRead` keeps points off it), with the pit crowd's
  fire near (50, 40.5).

---

## Stoneworks

The yard inside the quarry opening keeps the root name `WorkshopYard`. Since `spec-area-1-stoneworks-yard`
(2026-12-20) Sites seats the generated Stoneworks prefab there, in 29 movable pieces under `WorkshopYard/Pieces`
(`Prefabs/World/Stoneworks/CLAUDE.md`; look and as built: `Art/Environment/Camp/STONEWORKS_CONCEPTS.md`), and still
builds the two ox boxes (`Oxen`) and `RubbleTip` from `Editor/World/Area1Stoneworks`. The features `stone-lodge`,
`masons-row`, `tally-post`, `fort-hoist`, `ox-pen` and `rubble-tip` of `layout.json` lay out the graybox yard, which
Sites builds only when the prefab cannot be seated; of them the built yard reads `stone-lodge` alone (its origin). Reference: `Art/Artworks/Starting area/Camp/Camp carry entrance.png`.

- It stands on the Company side of the inner gate, which is why the huts are for skilled masons and there are no worker
  tents.
- Hut ridges stay under y 3.6: the palisade top is at about y 5.5 and `jumpForce` 5 gives 1.27 m, so a roof is no way
  over.
- Built layout (world x, z): lodge (34.5, −12.5) with its room in the west and the cutting bay in the east; stone
  yard x 22..27.5, z −17..−3; loading bank and derrick along the lodge's south wall; five masons' huts at x 23..43
  (5 m apart), z 6.5, doors south, a free `Bed_FloorPallet` in each; fire basket (35.5, 3.1); weighing beam
  (43.2, −5.2) and sledge (31.6, −6.4) south of the road; tool store (47.9, 5.5); tally hut (51.8, 2.2); ox pen
  (46.9, −18.3). Kept clear: the road's lane (z −2.7..1.3), the sledge track between lodge and pen. Public ground.
- In the graybox fallback the tool store, weighing beam and sledge are laid out from `masons-row`, and the trough and
  tally board from `tally-post`.
- `fort-hoist` lists four points (foot crane, its rim frame, outcrop crane, its rim frame) for the graybox hoists,
  which Sites builds only while the fort side entrance prefab is missing: the cranes are that site's now
  (**Fort hill** → Side entrance).
- `path-sledge` is paint only, so moving it needs a terrain run.
- The pen's rails are too thin for a bake, so a Not Walkable volume closes it (in the `PenRails` piece; `NotWalkable_Pen`
  in the graybox).
- Ground: zones `stoneworks` and `stoneworks-pen` of `camp-ground.json` (`STONEWORKS_CONCEPTS.md` → As built).

---

## Timberworks

The yard inside the wood opening keeps the root name `TimberYard`, a Sites root holding two generated prefabs in movable
pieces: `Yard` and `ForgeStore`.

- **`TimberYard/Yard`** (plot x −54..−31.8, z −24..2; `Prefabs/World/TimberYard/CLAUDE.md`, look `TIMBER_YARD_CONCEPTS.md`): logs
  roll from the gate road down the skids onto the saw stage under the bank (deck y 2.6, a way under it), planks dry in the
  shed along the lane, the carpenters' shop opens on the wood road. The carpenter (Marten, `CampWorker_Timber7`) set the camp's bones until
  the doctor came: the sick house (porch, ward with four cots, treatment room) on the south side, the dead-house in the pocket behind it.
- The way in from the wood gate is x −46..−44, z 4.6 → −9; the passage to the dead-house runs at x −47.5 between the sick
  house and the bank. Keep both clear.
- `CampWorker_Timber4` chops at `HewingBlock`, `_Timber5` at `HewingBeam`; both sit on `Camp/TimberYard/Seat_Shelter_Log` at
  noon. After moving either piece run `Tools/World/Place Timber Yard`.
- `RA_SickHouseTreatment` (always) and `RA_CarpentersToolRoom` (21–06), the Company's, are hand-owned. The rest is free. The
  doctor (Lambert Sorel, `NPCs/Company/Doctor`) works in the ward and sleeps in the treatment room; its owner list names him. The cots are free.
- Ground: zone, lines and spots `timber-*` of `camp-ground.json`.
- `path-timberworks` is paint only, so moving it needs a terrain run. It leaves the wood road at x −30 and joins the fort
  road at z −10.5.
- The forge and the Company store are one generated range, `TimberYard/ForgeStore` (forge, cart passage with a loft over
  it, store, round a court with an ox stall), in movable pieces: `Prefabs/World/ForgeStore/CLAUDE.md`, look
  `FORGE_STORE_CONCEPTS.md`. The passage joins the wood road to the court; a ladder in it leads through the loft down
  into the store's back room.
- Rainer, the Storekeeper, their beds and night spots, `SmithingStation_Anvil`, both chests, the scales and the areas
  `RA_EdricRoom`, `RA_StoreBackRoom` (back room and loft) and `RA_CompanyShop` (21–06) are hand-owned: after moving
  `Range` or `AnvilStump`, run `Tools/World/Place Forge And Store`. Both men's day spot is their spawn position.
- Ground: zone `forge-court`, lines and spots `forge-*` of `camp-ground.json`.

---

## Garrison quarter

The guards' closed quarter under the fort ramp, south of the Timberworks. The Sites root `Garrison` is an instance of
the generated garrison prefab (27 movable pieces, `Prefabs/World/Garrison/CLAUDE.md`; spec `spec-area-1-garrison`). The
graybox of `Editor/World/Area1Garrison` (features `garrison-barracks`, `staff-house`,
`drill-yard`, `workers-graves`, `garrison-well`, `garrison-bell` of `layout.json`) is its fallback.

- **Closed:** the buildings' backs, six log walls and the tavern's south and west walls. Ways in: the main gate on the fort road (−12.4, −34.9), the second
  gate in the north alley (−30, −25.4), and the tavern's guards' corner. No locks.
- **Restricted:** `RA_Garrison` (yard, barracks, staff house, gate tower) until the player joins the Company;
  `RA_GarrisonStores` (armoury, ledger room) always. The alley with the pay hatch is free.
- **Emil** (`GateGuard`, 14–21 at the well) can be reached there only by trespassing; he is at his gate 21–06.
- The gate tower's deck (y about 5.5) looks down the fort road, onto the fields gate and into the yard. The alarm bell
  hangs on it.

- `reserve-kennels` and `reserve-barber` are empty plots that no tool reads.
- `path-garrison` and `path-drill-yard` are paint only, so moving them needs a terrain run. The worn lines on the ground
  now come from `camp-ground.json` (`garrison-*`).
- `Camp/CompanyHouse` is the fort, so the new house is `staff-house` in the tools and "Company staff house" in the docs.
- The armoury (the barracks' stone east end) and the staff house's ledger room stand open behind their restricted area,
  with no loot yet, like the tavern's ration store. Later theft quests use all three.
- Graybox only: `BuildHouseShell` takes an optional door position and minimum ramp, because the default 4 m ramp would cross the spine
  on flat ground. The fixed doors and props set each plot's minimum size, which Sites checks.
- The north alley, east of the staff house, runs outside the walls from the fort road to the pay hatch and the second gate.
- Keep props at the barracks under 1.2 m: its eave is out of jump reach, and from the ridge a jump could clear the
  palisade 4 m away.

---

## The Short Measure

The tavern on the fort road, north of the garrison (x −27.4..−11.6, z −28.9..−13.6). The Sites root `ShortMeasure` is an instance of
the generated tavern prefab (21 movable pieces, `Prefabs/World/ShortMeasure/CLAUDE.md`; look `SHORT_MEASURE_CONCEPTS.md`).

- **Free to all:** porch, common room (open to the roof, middle kept empty for brawls), gallery, three guest rooms, dormitory, balcony on
  the road, back alley.
- **`RA_ShortMeasureGuards`:** the guards' corner, until the player joins the Company. It leads to the garrison's yard.
- **`RA_ShortMeasure`:** the house's rooms: kitchen, ration store, cask room, cellar, keeper's room.
- **Ways in:** main door (road), kitchen door and barrel hatch (back alley, the hatch down a ladder into the cellar), yard door.
- The balcony stands 2.1 m from the gate tower's deck, which is 1.5 m higher since 2026-12-23: no jump joins them either way (tested in Play). Only from the east end of the balcony's rail do three hops reach the tower's roof. Room 2's window looks over a lean-to in the yard, and is too small to get through.
- Gaspard Bonnet (`NPCs/Workers/Innkeeper`) keeps it: behind the bar till midnight, asleep in the keeper's room; both areas name him an owner. Three
  workers and two guards drink there from 18 or 19 to 21 or 22. No shop, no paid bed yet. Zoller stands outside at night (`Spot_RacketGuard_Night`).
- The cellar is a room under a terrain hole. A terrain rebuild must replay the sculpt capture, or the ground comes back in it.
- The graves are on the low bank at the toe of the moved fence, with mounds along the contour. That bank is gullied from
  the hand flatten, so some mounds overhang. Their numbers are TextMeshPro objects, because a legacy `TextMesh` with the
  built-in font material draws through the ground.
- The queue rail is too thin for a bake and has no Not Walkable volume, as it only marks a line.

---

## Farm

The Company farm on the plain behind the fort hill. Sites seats four generated prefabs under the root `Farm` (`Barn`, `Yard`, `House`,
`Fields`: `Prefabs/World/Farm/CLAUDE.md`) and the animals (`Herd`: four stalled oxen, the mill's ox, two cows, two calves). Each falls back alone to its graybox from
`Editor/World/Area1Farm`, built from these `layout.json` features: `farm-manager-house`, `tithe-barn`, `threshing-floor`, `ox-mill`, `ox-byre`, `ox-paddock`,
`hay-yard`, `dung-heap`, `farm-well`, `farm-tally` and the five `field-*` (each with a `crop`: wheat, barley, oats, hay,
garden).

- The field gang leaves the camp by the fields gate. The ramp top has twin gates, both built by Sites under `RampGate`:
  the fort gate (`ramp-gate`, with leaves) leads up the cart ramp, and the fields gate (`fields-gate`, child
  `RampGate/FieldsGate`, no leaves, a wattle hurdle aside) opens onto the plain, where `path-farm` (paint only) starts.
- `ramp-rail` runs unbroken from beside the fort gate's south leaf to the cart gate.
- `CampEdge/outer-fence/Panel_001` and `Panel_002` are saved as removed hand edits to let the track through.
- Moving either gate means rechecking the walk to the farm on the NavMesh.
- The manager's house stands outside the palisade, at least 9 m from it.
- The barn's cart doors stand open from 06:00 to 20:00 (`ClockDoors`, which waits for anyone in the way) and carve the NavMesh while
  shut. Inside is the Company's at every hour (`RA_TitheBarn`). The second way is the hatch at the back
  (`/Camp/Farm/Door_BarnHatch`), barred: only its latch inside opens it, for good.
- The manager's house is open to anyone, with nothing to take. Tellier stands before the porch.
- The yard has no light at night on purpose: Tellier and Vogel use the dark by the barn's doors.
- Standing crops, stubble and garden beds have no colliders and no part in the bake, so the gang walks through. Stooks and
  haycocks are solid.
- The wheat, barley and oats are half cut. The hurdle pushed over on the barley's fence is where the wolves' drag trail starts.
- The wattle fences (0.9 m) have colliders and a 3 m gap on the field's `gate` side (n, s, e or w), or else on the side
  facing the well, and the paddock has a Not Walkable volume.
- The terrain tool keeps the `farm` rectangle tree-free and paints each `field-*` except hay in Mud. It stops on a field
  outside `farm` (trees would grow in it) and on a `field-*` the Sites tool's `FarmFields` doesn't list.
- The Stoneworks pen keeps its own oxen.
- Keep the farm west of x 44, at least 50 m from the cave spiders.

---

## Remote sites

Sites builds them from `Editor/World/Area1RemoteSites` (a run replaces these roots whole: `Editor/World/CLAUDE.md` →
Ownership).

- `Ruins` centres on the `ruins-arch` feature (127, 146). The arch sits 2 m north of that and turns square to the tents,
  so its opening reads from there and (127, 143) stays walkable. Measured from the tents' eye (15, 2.17, 28), the
  palisade hides y 40–44 at x 118–138 and the lip is y 35, so an 18 m tower shows its top 9–13 m. Foliage partly screens
  the lower piece at x 140.
- `Cave` and `Wilds` are the quarry road wilds (below). Without `wilds.json`'s `cave` block, `Cave` falls back to the old
  box chamber on the ground at the `cave` feature.
- `Ruins2Dressing` stays within 10 m of the centre, where the pad is flat.

### Quarry road wilds (graybox, spec-area-1-design-quarry-road-wilds)

South of the quarry road, x 62..200, z −170..14 (`wilds` zone). Shapes and numbers: `layout.json` `wild-*` features +
`docs/World/Areas/area-001/wilds.json` (`Editor/World/CLAUDE.md` → Wilds).

- **Ground:** a scarp facing west (foot y 8, top y 20) with the cave mouth in its face at (120, −112); the Tooth, a 12 m
  crag on the scarp top at (140, −85), summit y 32 (landmark L9, vista V6); four knolls. The road keeps a 12 m bare
  verge and thin trees to 25 m; a tree-free corridor keeps the ford → Tooth line (S11).
- **Stream** (`wild-stream` + `wilds.json` `stream`, spec-area-1-design-cave-stream): from the cave mouth (120, −112)
  down the scarp foot to the lake at (100, 10), where the bed runs out into the lake with no sill, bed and water depth per point (water ankle to knee deep, never over
  the head: lowest walk y −1.79 over the valley water at −2). Crosses the quarry road at (95, −24) by a ford (0.2 m of open water, no
  stones: carts pass); a trestle footbridge bank to bank at (94.5, −16.3), clear of the road; a winding channel and
  gravel bars from the `relief` block; falls under the scarp at the largest drop (S13's target). A tree-free band 5 m past
  the bank tops. The terrain rule never cuts the stream into the rock round the cave passage (`InCaveRock`).
- **`Area1_Blockout/Cave`** (Sites): the natural lower part is an instance of `Art/Environment/Cave/CaveShell.fbx`
  (children `Shell`: double-sided rock with a mesh collider; `Water`: channel and spring pool, no collider, ignored by
  bakes). It runs from the mouth (floor 7.6, matched to the stream bed) to the chamber (floor 9, pool at (141, −107)).
  Since `spec-area-1-spider-cave` the shell is larger (about 22 × 24 m with a pool gallery east at (150, −106) and a
  brood alcove south at (137.5, −119); pool at (145.5, −112)) and everything shaped lives in 32 movable pieces under
  `Cave/Pieces` (list, look and limits: `Art/Environment/Cave/CAVE_CONCEPTS.md` → As built): the cut face with the
  slot, a second block with a doorway and a broken stub (floor 12) reached by a 3.5 m jump from the ledge, a corridor
  to a room at (150, −99) whose floor breach drops into the pool gallery, the collapse field under the stub, pack
  rocks (ribs, boulders, seven round the mouth), stalactites, webs and egg sacs. Placeholder pack: CaveOfHiddenTomb,
  natural rock only. One cold light in the slot; `Environment/LookVolumes/Cave` (hand-owned).
  Still boxes from the tool: `Ledge` (the slot's floor 13, with a 4 m one-way drop into the chamber), `Chimney` ramp with `Rope` and
  `TimberStep_*` (dressing, no collider), `Chimney_Sill`, `ExitSlot_L/R` cut blocks 0.5 m out of the ground beside the
  exit at (129, −88). `Mouth_Fill/Fill_*` (six rock columns) close the terrain hole above the arch, behind the mouth
  boulders. Two `NavMeshLink`s. Without the parts file Sites builds the bare shell and its own block; without the FBX,
  the old box tunnel and chamber.
- **`Area1_Blockout/Wilds/Stream/Pieces`** (Sites, spec-area-1-wilds-stream): `Water` (flow ribbon), `Bed` (pebble
  strip), `Footbridge` (deck x 87.4..100.2 at z −16.3, top y 0.39, 0.75 m over the water, three trestles in the
  stream, a 2.6 m ramp down the low west bank to x 84.8), and the dressing groups `MouthApron`, `Reach_1..6`, `Falls`
  (boulders on both edges of the cascade; the west bank stays the dry path), `LakeMouth`, `Ford` (two boulders set
  back from the road). The walk up the bed leaves the water at the ford and passes round the bridge's west end.
  Move a piece, then Hand Edits (Scan, tick, Save) and rebake.
- **`Area1_Blockout/Wilds`** (Sites): `Gibbet` (75, −20), `BrokenCart` (125, −41), `RunawaysHollow` (110.5, −68),
  `WolfMeadow` (below), `Tooth` (nine 1 m ledges, cairn, cache).
- **Lake shore, x 84..140, z −4..24** (Sites, spec-area-1-wilds-lake-shore; look and as built:
  `Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md`). Ground from the `shore` block of `wilds.json`: the stream's inlet
  (bed −2.25 → −2.6 from (98.4, 2) to (100.8, 14), 5 → 10 m wide, wading depth 0.6 m at most, no NavMesh in it), a
  gravel shelf at y −1.5 round (109.6, 11.4) under a 2 m cut bank, a rock headland to y 3.4 at (120.5, 10.2), a
  2.9 m knoll at (91.5, 4), gravel beaches at (89.5, 11.3) and (133, 18.5), a bank line that swings up to 3 m.
  `Wilds/Stele/Pieces`: `Stele` at (118.6, 16.2) and `RowStone1..4` every 7 m toward the ruins arch, the last at
  (120.4, 44.1) with its top 0.35 m out of the water; one cut-stone slab each (cave materials, **placeholders for
  the open ancient direction**), all with colliders. `Wilds/FishingSpot/Pieces`: `FirePit` (cold, ring of pack
  stones), `LogSeat`, `RodWest`, `RodEast`, `Creel`, `FishTrap` (in the water), `Punt` under cut ferns. No light: the
  cove is dark at night. `Wilds/Shore/Pieces`: seven boulder groups, four fern groups, two drift logs.
  `Stream/Pieces/LakeMouth` is empty while the shore is built. Walks proven with the harness: road ↔ shelf (by the
  ramp at the shelf's east end), shelf ↔ headland top (its south slope), both beaches, the knoll. Move a piece, then
  Hand Edits (Scan, tick, Save) and rebake. The shelf's middle shows from the fort tower's top; whether fishing here
  is forbidden is not decided.
- **Wolf meadow, x 45..115, z −160..−95** (terrain run and Sites, spec-area-1-wolf-meadow; look and as built:
  `Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md`). In the Autumn Wood (region of the `wood` block, `wilds.json`):
  a tree-free straw bowl 14 m round (63, −126) at y ≈ 0.6; the old bare beech at (73, −134), the landmark seen from
  (80, −98); a natural shelf (80..88, −124..−130, y 4–5) before the den at (87, −132), its floor cut to y 5.0.
  Trail: the trodden fence length in the barley field's east side (43, −126) → drag mark → `Pack` (56.5, −126.3) →
  den. **Inside the den** (spec-wolf-den-interior), floor y 5.0: a passage x 87.3..91.3 round z −131.84, 1.48 m high, crouched
  only; a chamber x 91.3..96.3, z −134.75..−130.25, 2.3 m high, with a straw nest and `Body` (93.35, −133.65). Six terrain cells are open over
  the passage (`den.hole` in `wilds.json`), under the slab and the burrow's own earth. The wolves follow in: `Environment/WolfDenNavMesh` holds a
  small NavMesh and the link at the mouth, area `Burrow`, theirs only. Second way in: from the cave side over the hill, past the cairn at (103, −138), y ≈ 17.
  `Wilds/WolfMeadow/Pieces`: `Den`, `OldBeech`, `Pack`, `Body`, `Calf` (83.25, −128.35, between the wolves; no
  collider, not in the bake), `Bones_A..D`, `Cairn`, `Hair_0..5`. Both walks proven
  with the harness, no jump. The wolves first notice a player at x ≈ 77, past the pack. Move a piece,
  then Hand Edits (Scan, tick, Save) and rebake; after moving `Den`, run `Tools/World/Place Area 1 Wolf Den` too (it reads
  `Den`'s pose, but the hole stays where `wilds.json` puts it).
- **Felling and Black Firs, the west and the whole south** (terrain run and Sites, spec-area-1-design-felling-black-firs;
  look: `Art/Environment/Wilds/BLACK_FIRS_CONCEPTS.md`). Stumps, logs and a few marked trees round the wood camp up to the
  hard felling line (z ≈ −52..−66), dense fir south of it. Fir path (2.2 m, no jump, 111 s walking): (−224, −52) → (−215, −95) →
  clamp → (−120, −180) → glade → (40, −190) → (62, −146), the meadow. Massing under `Area1_Blockout/BlackFirs`: charcoal
  clamp (−135, −85, y 17; smoke to 40 m, seen from the whole wood road; red glow at night), its hut and billets, dark glade
  (−20, −222, tree-free 14 m), signs along the path. Keep clear: the three smoke lanes south of the wood road
  (x −154..−120), the bandits' camp (−110, 28), 14 m. The firs high on the southern wall can't be reached.
- **The Halt** (terrain and massing, spec-area-1-design-the-halt; root `Area1_Blockout/Halt`, `hollow.wild-halt` in `wilds.json`): the Free
  Workers' hidden camp in the southern wall. Five stone piles from the glade (−20, −236) to the stream (−101, −284), stream up to
  the pool (−42.5, −352, y 12), barred door (−46.5, −354), steps in a cleft, plateau y 22 (−69..−32, −381..−358) with four huts, thirteen
  beds, workbench, store and spring, fire (−57, −365) lit at night only. A stepped way and an 11.5 m ladder (foot (−102.3, −360), y 36.5) lead to
  the lookout (−107, −360, y 48). Lost man's place: (6, −258), y 12.6.
  **Keep:** the door is the only way in (no roof, crate or boulder near the rim or the gully that gives a foothold); nothing that burns at the lookout or
  higher than the rim (y 26): no vista sees the fire today; the lanes of `hollow.lanes` tree-free. The leaf is out of the bake, so agents' paths go through the shut door.
- **Old Beeches, the north bank and the NW plateau** (terrain run and Sites, spec-area-1-design-old-beeches; look:
  `Art/Environment/Wilds/OLD_BEECHES_CONCEPTS.md`). Tall bare beech over a leaf floor, fir from y 25 up. High loop (1.8 m, 779 m, no
  jump, 130 s at a run): hunting camp → log bridge → split beech (−120, 262) → watchtower (−334, 218, y 40.5) → river scarp → across the north arm (down one landing, 24 m of swimming, up the other) → hunter's fire → wilderness
  trail. Massing under `Area1_Blockout/OldBeeches`: `Watchtower` (door in its east wall, stair inside, platform at 12 m, top 20 m),
  `SplitBeech`, `FallenGiants`, `Snares` (only the stake holes past the split beech: the three set and three empty snares nearer the camp are
  hand-owned under `/Quests/SnareLine`, and the Sites run skips a snare that stands there). Brook to step over:
  (−92, 214) → north arm near (−76, 185), `Wilds/Stream_beeches`. The hunting camp's fire burns at night. Keep clear: tower 24 m, split beech 13 m, back valley
  (−296, 304) 15 m, left empty for the elite. **The camp square is not seen from the tower** until the Commons region cuts seven trees.
- **Company hunting camp** (32, 222), spec-company-hunting-camp: `Area1_Blockout/HuntingCamp` (generated: `Prefabs/World/HuntingCamp/CLAUDE.md`), beds and
  log seats under `/Camp/HuntingCamp`, two hunters from the camp cast (`HunterSkinner`, `HunterFletcher`). **Keep:** low pieces on sightline S8.
- **North arm** (`spec-area-1-design-north-arm`, 2027-01-01; numbers: `docs/World/Areas/area-001/north-arm.json`): the river's way out, (−60, 93) → (−176, 500), water y −2, bed y −6, banks about 12 m high.
  Massing under `Area1_Blockout/NorthArm` (`LogBridge`, `Landslide`, `Scar`), tool-owned: `Tools/World/Place Area 1 North Arm` and every Sites run make it anew. Dry ways over: the log bridge
  (−58.5, 243.5) → (−88, 249), and the rough way under the landslide, (−124, 358) → (−158, 370) → (−140, 299). Landings: (−58, 131), (−74, 137), (−93, 292), (−108, 285).
  **Keep:** nothing on the landslide or its flanks that helps a player up (the crest stands at y 32 in the middle; the west flank is walked up to y 62); the gorge behind it has no way back.
  Nothing lower than y 0.6 over the water south of z 343: barges pass there. `Snare_Empty_1` and `_2` moved west of the log.
- **North lake shore** below the ruins (x 60–130, z 78–92): five giant rats (`/Enemies/ShoreRats`), three chewed snares (`/Quests/ShoreRats`).
  Hand-owned. The bank climbs from y 0.5 to 5 within 15 m.
- **Hand-owned in the meadow** (a piece moved by hand does not take them along): `Enemies/MeadowWolves` at
  (81.8, −126.6) and (83.4, −130.6), clear of `Calf` (`WolfMeadowTests` holds the same two points); `Environment/Harvestables/WolfMeadow/Meadow_HealingPlant_0..3` (their gaps in the
  straw are `clear` entries in `wilds.json`); `Camp/TradeGoods/Lying/HilltopCairn_WhittledFigure`;
  `Quests/WolvesAtTheFarm`: `FarmhandTrigger` filling the den's chamber (never up to the hill above it), `CalfTrigger` round
  `Calf`, 5 × 5 m, and `FarmhandBody`, the search box over `Body` (take-only: 14 gold, pipe, dice, bread); the den's pickups
  under `Camp/TradeGoods/Lying/WolfDen_*` (torch by the way in, 6 coins, tin mug, whittled figure).
- **Hand-owned:** `Enemies/CaveSpiders` (two in the chamber, one at the mouth) and `Enemies/WildsMarkers` (EditorOnly
  capsules for rats near the hollow, the brood mother in the cave's alcove at (137.5, −117.5)).
  Spiders: one by the collapse field at (138.3, −107.2), one by the pool at (143.6, −113.4), one outside the mouth at (114, −113). Nothing moves them when
  the data changes.
- **Keep:** no enemy within 25 m of the quarry road; the scarp face can't be climbed, but the cave mouth's
  boulders can (jumps to y 17), and the scarp's top is walked to from about (112, −77), so the
  ledge drop and the jump to the stub are the only one-way steps (the room is left by its floor breach); knoll 2 ends about a metre east of the farm's edge (x 44).
- `RuinsRing`'s north wall runs along z ≈ −118.6, so test the ring from outside it.
- The `Bandit` root's `waypoint 1`–`5` children are the child `bandit`'s route: one all-day Patrol block in its
  scene-added `NpcRoutine._blocks` (`waypoints`): a loop north of the wood road, (−108.6, 59.4) → (−118.4, 62.1) → (−123.8, 53.7) → (−117.7, 45.8) →
  (−111.1, 51.1). It detects at 8 m and must stay clear of the woodcutters' 5 h and 18 h walk (19 m or more): on the road it killed them.
- Walk times between all sites are in `spec-area-1-blockout-remote-sites.md`, with the changes from the inner palisade
  in `spec-area-1-blockout-camp-interior.md`.

---

## Valley relief (spec-area-1-reshape-valley)

Shapes and numbers: `valley.json` (`Editor/World/CLAUDE.md` → Valley shapes). The wall has spurs and side valleys, the floor climbs about 15 m from
the river, nine ridges and low folds break the views. Built sites, roads, water and the goat track stand on the ground they had.

- **Terraces round the quarry:** four shelves south (y 15, 25, 34, 40), four east (y 11, 21, 31, 40), two in the goat gully (y 12, 21), with 11
  tree-free clearings. Trails: `wild-quarry-woods-path` (from the fir path to the quarry floor), `wild-quarry-heights-path` (from the quarry
  road round the north side), `wild-goat-gully-path`, and the spur `wild-quarry-lookout-path`. Lookouts over the pit: (220, −129) and (268, −80).
- **Keep:** the terraces are open to all, up to y 44.7. The flat top behind the quarry (y 56), the rim over Ruins 2 and Ruins 2 are reached by the goat
  track only: no prop or rock with a flat top on the rock's west face above y 40.
- The old watchtower sees the west pass over the ridge `pass, north`: keep that ridge's west end low.

## Quarry and Ruins 2

`Area1TerrainBuilder.Cliffs` raises one rock mass along the quarry's south and east edges and around Ruins 2, up to
y 56. Its outer face is steep all the way round, which stops walking, agents and jumps (`SlopeSlide`,
`Editor/World/CLAUDE.md` → Climbability). `Quarry/RuinsRing` (invisible colliders on `Ignore Raycast`) and the seal's
`Cap` stay from before the slide; whether they are still needed wasn't checked.

**Ways in:**

- `quarry-cleft` (`layout.json`), 4 m wide and open to the sky. List its points from the quarry to Ruins 2: the blocker
  and the ring's ends depend on that order.
- The goat track (`path-goat-track`, quest-002): from the forest edge at (326, −66) up the north flank onto the natural
  shelf east of the ring (x 310–340, y ≈ 47), over the rim in a notch at y 50 onto a ledge at (298, −148) y 47, then a
  drop due west across the ring gap into a pit at y 31 (`drops: [7]` in the layout), and on through a cut to the pad at
  (277, −158). Graded by `Tools/World/Grade Area 1 Goat Track` (`Editor/World/CLAUDE.md` → Grading tools).

**The drop is one-way since the slope slide** (2026-12-26): the pit's face can't be climbed back, so the player leaves
through the cleft door's `InsideLatch`. The hand-placed `SealedPassage/GoatTrack/DropBlockers` stay removed by design.
Under the drop a berm's crest is too steep to stand on: the player slides into the hollow behind it and walks out round
its south end, about (284, −161).

- The terrain tool keeps trees 3 m off the track, and Sites' `BuildRuinsRing` splits whichever ring wall it crosses
  (today `Wall_1_A` / `Wall_1_B`, a 7.8 m gap along the east wall, z −144.3 to −152, 5 m square to the track; Sites logs
  it; cut ends stop flush, only corners overlap), so moving the line moves the gap.
- The NavMesh doesn't link the shelf to the pad across the drop (edit-mode paths go round through the cleft, closed
  at runtime), so the shelf spiders can't follow the player down.

**`CleftBlocker`** (Sites-owned, in `Quarry`; its height comes from the ground, so rerun Sites after a terrain run):

- `FactRemovedObject` hides its `Seal` child while `WorldFact_QuarryPassageOpened` is true.
- The `Seal` is a wall (three box colliders round a 1.3 m doorway) holding `CompanyDoor` (a `Simple door` instance:
  locked, beginner lockpicking, key `Item_Key_QuarrySouthDoor`, owned by Krantz, swings into the cleft, fixed save id
  `area1-quarry-south-face-door` so a rebuild keeps its saved state) and `InsideLatch` (`DoorLatch`); its `Cap` starts
  3.2 m over the ground so the doorway stays open.
- The `NavMeshObstacle` still spans the whole width: NPCs never path through the cleft. The bake ignores the blocker
  (`NavMeshModifier`) and a carving `NavMeshObstacle` closes the cleft at runtime, so removing it needs no rebake. That
  obstacle stays disabled in the scene, because a bake cuts an enabled carving obstacle into the NavMesh even under an
  ignore modifier; `FactRemovedObject` enables it in `Awake`. Edit-mode paths therefore go through the cleft: test
  sealing in play mode.

---

## Worker settlement (hand-owned)

`Area1_Blockout/TentCamp` is hand-owned, including its Canteen and Ditch children (flag and tool behaviour:
`Editor/World/CLAUDE.md` → Settlement hand-owned flag).

- The saved scene contains 75 huts and 26 tarp bays. Historical worker plots do not reproduce the current scene.
- 43 of the huts are board-built shells (**Hut rollout**, below). Wretches' Corner's northern cluster is built
  (**Wretches' Shelves**, below); its east row (16–18) and south-west groups, four huts and the tarp bays outside the
  home yard are still graybox. The hut and tarp counts above predate the Shelves (14 hovels and 8 bays removed).
- `CampCentre` and `Walkways` remain tool-owned.
- The player's hut, bed and `DevPlayerSpot` moved with the home yard art pass (below), and `PlayerSpawnPoint` is outside
  the arrival gate; do not assume they share an anchor. `Bed`, `PlayerSpawnPoint`, TentMate's spots and BeatenWorker
  are hand-placed and don't follow the layout's `players-tent` point. `Bed` is in the player's hut (0.38, 48.15),
  TentMate's routine is round his hut `worker-mate` next door, BeatenWorker stands at the campfire (7.4, 40.4).
- The canteen (`TentCamp/Canteen`) is built: see **Canteen** below. `Cook`, `KitchenHand` and
  `CookingStation_Fireplace` are still scene roots, placed by the canteen command.
- Hut doors stay at least 2.1 m high and steps under 0.3 m (see **Camp centre**).

### Canteen (`spec-area-1-canteen-cookhouse`)

`TentCamp/Canteen` holds `Cookhouse` (an instance of the generated prefab, at (−15.75, 0.15, 20)), `Dressing` (kit
props) and `KitchenHandBed`. `Tools/World/Place Area 1 Canteen` rebuilds the first two and moves the gameplay objects;
contract, pipeline and what a rerun discards: `Prefabs/World/Cookhouse/CLAUDE.md`. Look: `Art/Environment/Camp/CANTEEN_CONCEPTS.md`.

- **Cookhouse** x −18.5..−13, z 15.5..24.5, long side to the square. Kitchen in the south (door in the south gable,
  into the porch; serving hatch in the east wall, z 18.6..20.8), store in the north (inner door in the partition at
  z 20.8..21, back door in the west wall, z 22.23..23.37). The store is `RestrictedAreas/RA_CookhouseStore`; the
  kitchen, porch, mess and alley are free to enter. The back door (`Cookhouse/StoreBackDoor`, part of the prefab) is
  locked with no key: Expert Lockpicking from the alley, a latch from inside (StrangeNote), so the way in is through
  the kitchen past Tonio. `Canteen/StoreChest` (Aldo's: 3 beers and `Item_AldricsNote`, two `ContainerTakeFact`s →
  `WorldFact_Cook_NoteTaken` / `WorldFact_Cook_StoreBeerTaken`) stands against the store's east wall at (−13.7, 22.9),
  north of the inner door: hand-placed, the place command leaves it alone.
- **The north end is fixed by the arrival sight lane** (6 m wide, post → `arrival-gate`): its south edge is at z 26.0
  over x −13 and z 27.4 over x −18.5. Nothing taller than the alley's fence (z 25) may stand north of the building.
- **Cook porch** z 12.5..15.5: `CookingStation_Fireplace` (the tripod and cauldron) at (−16.6, 0, 13.9), open to the
  east and south, a wind wall on the west.
- **Mess shelter** x −11.5..−5.5, z 10..14.5 against the inner palisade, four tables under it, two in the open near
  (−9.6, 16.9) and (−6.9, 16.3).
- **Back alley** x −22..−18.5 between the cookhouse and huts `worker-hut-02 (7)` / `(9)`: fence and open gate on z 25,
  `Decor/SM_cartB_a1` at (−20.6, 0, 18.3), the fish rack at its south end.
- **Ground:** the command cut the plot down to y 0 (x −21..−12, z 12.4..25.2 and x −12.5..−5, z 9.9..15.2); it is in the
  captured sculpt. The strip against the palisade south of the porch stays about 0.4 m higher (the wood corner).
- **People:** Tonio (`KitchenHand`) stands behind the counter at (−13.95, 0.15, 19.7) and sleeps on `KitchenHandBed` in
  the kitchen's south-west corner (−17.3, 0.15, 16.3); Aldo (`Cook`) stands outside north of the hatch at
  (−11.3, 0, 21.7) and spends the night at `Spot_Cook_Night`, by the hearth (−14.8, 0.15, 19.4).
- `CampCentre/Flag_0` stands at (−5.5, 19), clear of the hatch (Sites owns it). `Camp/CanteenYard/SM_Trough` stands at
  (−21.85, 11.05), against `worker-hut-02 (6)`; the yard and its alley are the ground zone `canteen-yard`.

### Gang corner (`spec-area-1-gang-corner`) and the boss's compound

The graybox *Mafia buildings* (`MafiaQuarters`, `BossHouse`, `BossGarden`, `BossOverlook`, the spectator platforms)
are gone. Two generated prefabs in movable pieces stand in `TentCamp/MafiaZone`:

- **`MafiaZone/BossCompound`** (`spec-area-1-boss-compound`; look: `Art/Environment/Camp/BOSS_COMPOUND_CONCEPTS.md`):
  the boss's house on its rubble base (hall floor y 4.05), overlook box, public stand, garden, the stair and landing
  from the square. Its restricted area is `RestrictedAreas/RA_BossCompound`.
- **`MafiaZone/GangCorner`** (contract: `Prefabs/World/GangCorner/CLAUDE.md`), x 21..46, z 9..32:
  - the **smoke den** under the boss's porch (x 37.9..42, z 9.9..15.1), public; its back door `Door_SmokeDen`
    (`MafiaZone/GangCornerFittings`, unlocked) opens on a passage of stone steps to the **boss's cellar** (room
    x 46.3..50.7, z 11..14.5, floor y 1.85, in two terrain holes), with no way up into the hall (removed 2026-12-21).
    The room is `RA_BossCompound/Box_Cellar`; the boss's porch is widened over the den's back wall (x 41.95..46) with a
    strip out to the landing; the passage and the den are not restricted;
  - the **long room** (x 21.9..28, z 9.5..17, door east at z 12.3..14.3) with its porch: `Spot_Silas_Night` and
    `Spot_Cassius_Night` are inside;
  - **Ketch's room** (`SmugglersTunnel/KetchBed` and his bottle are inside) and the **twin hut** north of the fire;
  - the **market front** against hut 30, the card and tally corners under canvas, the debt post, the firewood;
  - the **gang fire** at (34.7, 19.9) with three `Seat_Bench` and a `Seat_Log`;
    `Quests/HiddenStashQuest/Brann_GangFireSpot` stands at (33, 19.5), between the ring and the west bench.
- Keep clear: the boss's stair foot (40.8, 22.2), the north way (x 32.8, z 24..31.5), the hidden passage from the
  east court (21.75, 21.3), hut 26's door.
- The inner palisade runs behind the long room and the den (tops 5.2..6.0): nothing new may give a standing place
  within a jump of it (the long room's chimney is 2.2 m over its roof for that reason).
- These are distinct from the lakeside `Area1_Blockout/GangHouse`, whose stash quest remains in place.
- The older one-shot commands `Rebuild Mafia Quarters` and `Author Mafia Buildings And Overlooks` describe geometry
  that no longer stands: don't run them.

### Home yard art pass (`spec-area-1-home-yard-beauty-corner`)

The first spot of Area 1 at final quality, and the visual reference for the rest (concepts
`Art/Artworks/Starting area/Camp/H1`–`H4`).

- `PlayersZone/worker-player` and `worker-mate` are instances of `Prefabs/World/Huts/WorkerHut_Home` (3 × 3 m; contract
  in that folder's `CLAUDE.md`).
- The player's hut stands 0.5 m forward of the graybox one, at (−0.30, 47.52), because the ground rises steeply right
  behind it: a 4 m hut does not fit there without terrain work.
- Its doorway is off-centre, at about (−0.11, 45.94); Hobb's is at about (−0.59, 44.76). The two doors open onto the same
  1.5 m pocket, so keep it clear.
- `Bed` (root, now `Bed_WorkerPallet`) lies along the hut's east wall, head to the back.
- `PlayersZone/HomeYardDressing` holds every prop and both night lights and is rebuilt by `Tools/World/Dress Home Yard`
  (`Editor/World/CLAUDE.md` → One-shot authoring commands).
- The graybox `Campfire`, `RepairTrunk` and `CardGame` groups are inactive, not deleted.
- The escort's `HutLanes` pass 1.6 m either side of the fire at (5.55, 38.95): the card game's logs already narrow the
  west lane, so add nothing solid south of the fire or on the lanes, and check lane-to-lane paths after a rebake.
- `ArrivalSequence/DevPlayerSpot` is 1.4 m outside the player's door at (0.51, 44.69), `TentMateSpot` beside the door at
  (1.41, 45.30), and `Spot_TentMate_Night` inside Hobb's hut (below).
- `FireLight` and `CandleLight` are point lights driven by `ClockNightLight`, so they are off by day and in edit mode.
- The other huts of the zone were swapped by the hut rollout (below).

**Hut shell (`spec-area-1-worker-hut-board-shell`):** both huts are now the board-built Blender shell on one wood
(same footprint, doorway and rear opening; the walls end 1.455 m from the middle and their colliders at 1.55 m, 10 cm
inside the old ones). The dressing followed: wall-hung rope
and peg rail at 1.25 m, the spade against Hobb's front boards, the drying line tied to the player hut's top plate end.

**Pass 2 (`spec-area-1-home-yard-pass-2`, concepts `H5`–`H7`):** one wood tone on both huts and weight poles instead
of roof stones (hut builder); the rest is built by `Dress Home Yard`:

- `TarpBayEast` at (4.3, 47.11), open side south toward the fire (2.16 m clear under the front flap): tarp from two
  2.4 m poles at its front to stakes at its back, two sleepable `Bed_FloorPallet`s, bowl, cup, a `ClothBundle` and
  boards in front. Poles and stakes are solid thin capsules with Not Walkable volumes; with the guy stakes the bay
  spans about 2.9 × 3.2 m. It replaces the graybox
  `worker-tarp-north (3)` (inactive) and stands 1.26 m west of it: the north-west wall of the hut then called hut-07 (now the shell `worker-hut`), from (5.62, 45.63)
  to (7.45, 47.88), cut through the old spot. Its east side clears that wall by about 0.5 m.
- `LeanTo`, in Hobb's hut frame: a tarp from Hobb's south-east eave to hut-02's north wall over one `Bed_FloorPallet`,
  in the wedge where the graybox `worker-tarp-north (1)` (inactive) overlapped the kit hut. No posts: the escort's
  `HutLane_L_6` (0.11, 43.10) is at the wedge's mouth, about 0.3 m past the bed's foot (the bed has no solid collider).
  The tarp's outer edge is tied under the eave of hut-02's shell (`EaveTie`, two ropes round the roof's edge), at the
  two spots along the wedge where it met the graybox wall; it follows hut-02 on the next dresser run.
- A drying line with two shirts from the end of the player's hut's top plate (its front corner on the bay's side) to the bay's west pole (shirts hang above
  1.8 m), a wooden spade against Hobb's front wall left of his door, a plank bench north of the fire between the two
  lanes and a log seat east of the east lane, and boards over the mud east of the doors' pocket.
- After the rebake the escort's lane paths are as before (only the pre-existing L3→4 detour round hut-03 and the
  missing NavMesh at R_1), and the beds, both doors and Hobb's night spot are reachable.

### Hut rollout and east yard (`spec-area-1-worker-hut-rollout`)

`Tools/World/Replace Graybox Worker Huts` swapped 40 graybox huts for shells in place (35 in `PlayersZone`, 5 in
`MafiaZone`): same names, positions and yaw, no hut moved. Rules and variants: `Prefabs/World/Huts/CLAUDE.md` → Rollout. **History:** the
30 huts of the five districts have since been replaced (→ District ground and huts).

- Every swapped hut has the **tight roof** (`WorkerHut_Tight` to `_Tight_D`): neighbours stand 2.9–3.8 m apart, and
  the few huts with no hut in reach (06, 09, 11, 25, 26) meet a rock, `MafiaQuarters` or a graybox tarp bay, so no
  plot clears the normal 1.9 m roof. 33 pairs of shell roofs still cross, as the graybox roofs did, about half of
  them into the neighbour's wall line (closest: `worker-hut-14` / `14 (3)` at 2.94 m, `03` / `03 (1)` at 3.08 m);
  closing those needs huts moved, which nothing has done yet.
- `MafiaZone/worker-hut-30` (the market hut) keeps its `TradingCounter` box, now a child of the shell, standing on
  the ground inside (the plank floor it stood on is gone). The counter fills the west half behind the front wall, so
  this hut has the default doorway (`WorkerHut_Tight`), not a mirrored one.
- The shells' wall colliders end 1.55 m from the middle, 4 cm further out than the graybox walls: `worker-hut-03`,
  `02 (2)` and `03 (1)` stand that much closer to the escort's lanes (0.34–0.55 m, already under 0.7 m before).
- `PlayersZone/worker-hut-02 (9)` was swapped by hand for `WorkerHut_Tight_B` (the tool refuses it: 0.34 m drop), at
  (−23.95, 0.49, 21.44). Left graybox: `MafiaZone/worker-hut-28`, `28 (1)`, `28 (2)` (narrower boxes, walls on ±1.29 m, two of them on a bank).
- The Mafia huts lost their graybox plank floor: the shell has none.
- After the rebake every shell's room is reachable through its doorway (43 of 43), and the escort's lane paths are
  as before.

East side of the home yard, built by `Dress Home Yard` in `HomeYardDressing/EastYard` (world space, no poles):

- The *porch* sheet of the ramp shelter below is gone since hut-06 has a porch of its own (`Hut_Porch_C`).
- **Eaves tarp** between the facing side walls of `worker-hut` and `worker-hut-06` (a wedge 2.6 m wide at its mouth,
  1.25 m at the back), one sleepable `Bed_FloorPallet` along hut-06's wall and a `ClothBundle`. Replaces the graybox
  `worker-tarp-north` (inactive).
- **Ramp shelter**, replacing `worker-tarp-north (4)` and `(5)` (inactive), in two sheets that meet at hut-06's
  south-east corner. The *porch* runs from the ends of hut-06's top plates (its front gable) to hut-05's north eave,
  over the lane between the two huts: hut-06's doorway opens under it, 2.4 m clear, with boards over the mud. The
  *ramp bay* runs from hut-06's east eave up to the west edge of `Warehouse/Ramp_Camp` (ropes round the deck), over
  the pocket between the hut, the ramp and the rocks: one floor bed under the tarp, one under the ramp's deck (about
  2.9 m up there), a bowl, a cup and a bundle.
- The pocket is a dead end (rocks to the north, hut-05's corner 0.4 m from the ramp), reached through the porch lane.
- Moving hut-05, hut-06, `worker-hut` or the ramp moves the tarps on the next dresser run; a hut swapped back to
  graybox makes the dresser skip its tarp.

### Wretches' Shelves (`spec-area-1-wretches-shelves`, second pass `spec-area-1-wretches-shelves-rooms`)

`WretchesCorner/Shelves` (root at (−22, 0.6, 44); x −32..−8, z 30..52) replaced fourteen graybox hovels, seven tarp
bays, `PlayersZone/worker-tarp-north (6)` and the graybox `Fire`. Contract: `Prefabs/World/WretchesShelves/CLAUDE.md`.

- A plank deck on bark posts in two arms against the bank (top y 2.8): the west arm on the diagonal from
  (−31, 41.5) toward (−23, 49), the north arm x −23.5..−15, z 47.4..50.6. Four rooms on it built into the rock (two
  twins on the west arm, two on the north arm; a doorway and a floor bed each), three alcoves with a bed each hacked
  into the bank under the west arm, a perch above the west end (y 4.4, overlook O5), a log stair down to (−26, 38.5), a plank
  ramp down to (−17.5, 43), a straw heap under the rail's gap to drop onto.
- The burrow: a room 4.6 m wide in the north bank under the north arm (mouth at (−18.1, 49.9)), two beds, a dead end.
- Rooms, alcoves and burrow stand in 21 terrain hole cells (nine along the west bank, 6 × 2 in the north bank).
  NPCs reach every doorway and mouth, but only the deck half of the two west rooms: put a use point there.
- In the yard: four enterable hovels with a bed each (`Hovel_2..4` north of the arrival sight lane, `Hovel_1` in
  the hollow at (−12, 31.1), 0.55 m lower), a lean-to with a bed at (−8.8, 42.3), the fire at (−8.5, 36.5) with two
  log seats (`Spot_QuarryWorker_Night` stands by it), one lamp on a pole at the shelf's corner. Fourteen beds, no
  owner. Agents cross the corner between the two arms on the deck and walk from the fire to the latrine east of
  the lean-to.
- `PlayersZone/worker-hut-02 (4)` and `02 (3)` moved to (−12.2, 41.2) and (−11.8, 45.0); `Hovel_2..4` now stand 0.76 m up on spoil heaps (→ District ground and huts).
- The bank round the rooms: `PalisadeFoot`'s `wretches-bank`, from the tower to the broken stretch.
- The palisade stands on the bank, 0.9 m behind the west foot line and at z 52.1–52.5 in the north: the bank cannot
  be cut back. Highest standing point 6.0 (a rock), wall tops 9.3–10.8: no way over.
- Ground: zone `wretches-corner` (x −32..−14, z 30..51) and the `wretches-*` lines, anchors, areas and print routes
  of `camp-ground.json`.

### Camp square (`spec-area-1-camp-square`)

`Area1_Blockout/CampSquare` replaced the graybox stage, flags and inner gate and the kit log wall. Pieces, place command and limits:
`Prefabs/World/CampSquare/CLAUDE.md`; look: `Art/Environment/Camp/SQUARE_CONCEPTS.md`.

- Stage centre (−1.7, 24.05), deck 6.1 m square at y 1.55, steps on its south side (foot at (−1.7, 19.4)), rail on the north and east sides only.
- Inner gate at (0, 9), leaves always open on the Company side; the guard's shelter and fire basket east of it at (8.2, 6.3) and (5.1, 7).
- Kept clear: the Warden's day place (−3, 12), `WP_2_Square` on the deck, sightlines S2 (square to arrival gate) and S6 (fort tower over the gate).
- Night: six fires (four stage baskets, the gate's west torch, the guard's basket).
- Ground: zones `camp-square`, `inner-gate`, `inner-gate-guard`, everything `square-*` in `camp-ground.json`.

### Company yard (`spec-area-1-company-yard`)

`Area1_Blockout/CompanyYard` (hand-owned), outside the inner gate between the store, the Stoneworks and the fort: nothing stood there. Pieces, how to move
them and limits: `Prefabs/World/CompanyYard/CLAUDE.md`; look: `Art/Environment/Camp/COMPANY_YARD_CONCEPTS.md`.

- Muster ground x −4.5..11, z −20.5..1, empty in the middle so that a cart can turn; board on the store's north wall (−7.4, 1.8); well (7.2, −3.2).
- Tailor's house (14.65, −7.75), doors west and south, a ladder to the loft; cloth frames behind it. Convoy shed (15.3, 6.3), back against the palisade.
- Rocks against the keep's north wall and the cliff's foot, z −27..−20.5; the three healing plants beside them, x 8.9..11.2, z −17.6..−16.1, stay free to pick.
- Kept clear: gate way x −2..2, quarry road z −2.7..1.3 (3.6 m wide at the well), 3 m south of the tailor, fort road 5 m, tavern lane and store front 3 m, sightline S6.
- `CompanyGuard_CompanyYard` passes (15, −0.7) and (10.2, −12.4) at night. Nobody else has a spot there: no tailor, no carter.
- Open: the rocks give a jump route onto the fort's cliff, to the side entrance's foot path.
- Night: two lanterns, the tailor's and the shed's. Ground: zones `company-yard`, `yard-shed`, `yard-fort-foot` of `camp-ground.json`; its lines are listed in the
  prefab's `CLAUDE.md` (some `yard-*` lines are the home yard's).

### East court (`spec-area-1-east-court-hut-family`)

`PlayersZone/EastCourt` (x 7..25, z 9.5..30) replaced ten huts, `worker-tarp-south` and the graybox `Fire` with a
court round one fire: a bunkhouse (five pallets, doors east and north), a twin hut (west room to the court under a
porch, east room to the lane north), a long hut with a bark roof, an open sleeping shed against the inner palisade
with three `Bed_FloorPallet` (places to sleep, no owner; Nando and two crowd workers sleep in them), log seats, a woodpile and a lantern pole. Pieces, place
command and limits: `Prefabs/World/EastCourt/CLAUDE.md`; look: `Art/Environment/Camp/EAST_COURT_CONCEPTS.md`.

- **Ways in:** the gateway in the camp square's log wall at (9, 19.9), in line with its `Flag_3` (clear way about 2.2 m); the
  north entrance at (17, 28.5); a hidden 1.3 m passage behind the tarp at (21.75, 21.3), between `worker-hut-15`
  and the long hut, toward the mafia tarp bay (Not Walkable to agents).
- Kept huts: `worker-hut-13` (now with a real, unlocked `Door`), `worker-hut-15` (canvas patch), `worker-hut-14 (2)`
  (bark roof). Moving 15 or 14 (2) leaves its roof piece behind.
- The bunkhouse stands at (9.38, 13.2), moved west by hand on 2026-12-08; the script holds the same pose.
- Ground: zone `east-court`, lines `east-court-*`, decal routes `east-court-walk` and `east-court-fire-ring` in
  `camp-ground.json`. Lines and routes are world points: move them when a doorway moves.
- `hand-edits.json` still lists the removed huts and fire: untick those rows in the Hand Edits window.

### The Warren (`spec-area-1-warren`)

`TentCamp/Warren` (x −49..−25, z 9..30, behind the canteen, against the west bank and the inner palisade) replaced
four huts of `PlayersZone`, nine hovels and nine tarps of `WretchesCorner` and the old latrine with a stacked
quarter round one fire: a plank gallery on posts along the bank's foot with three huts on it and sleeping bays
under it, a lookout above its north end (floor y 4.3), a two-floor loft house and a twin hut on stilts joined to
the gallery by two plank bridges, a den with a still and an open sleeping shed against the inner palisade, a
lean-to and a latrine corner. Nine `Bed_FloorPallet` (places to sleep, no owner; three camp workers sleep in them, → Camp roster); no seller, loot or restricted
area. Pieces, place command and limits: `Prefabs/World/Warren/CLAUDE.md`; look:
`Art/Environment/Camp/WARREN_CONCEPTS.md`.

- **Ways in:** the canteen's back alley into the south lane at (−22, 14.3); the middle lane (x −30) north to the
  arrival lane. **Ways up:** the log stair at the gallery's south end (foot (−46.2, 12.0), stepped on from the
  east) and the plank stair to the stilt hut's landing (foot (−31.4, 15.7)).
- Kept huts: `worker-hut-02 (6)`–`(13)`, untouched. The lookout overhangs `(13)`'s eave.
- Ground: zones `warren` and `warren-north` and the `warren-*` lines, spots, anchors and print routes of
  `camp-ground.json`.

### Hobb's hut and bed

**Hobb owns his hut (`spec-hobb-hut-ownership`):**

- `worker-mate/RestrictedArea` is switched on (owner `NPC_TentMate`, all day, one warning before a fistfight).
- `PlayersZone/HobbsBox` (hand-owned, outside `HomeYardDressing`) is a `Base_Container` with its chest visual off and
  `SM_TallSquareWoodBoxClosed` as `BoxModel`, between Hobb's bed head and his crate table. It is unlocked, owned by Hobb
  (`Ownership`), keyed for saves by `PersistentID` → `KilledFact_HobbsBox`, holds 8 gold, 2 bread and 1 apple, and its
  `ContainerTakeFact` sets `WorldFact_Hobb_BelongingsRummaged` (Hobb's talk opener).
- `Spot_TentMate_Night` is inside the hut beside the stool, facing the door (unused since Hobb sleeps, below).
- `PlayersZone/HobbsStool` (−2.25, 0.49, 44.02) is a `Seat` on the hut's stool: his evenings after the reveal's invitation. While they last the hut's area is legal.

**Hobb sleeps (`spec-npc-routine-sleep`):**

- `PlayersZone/HobbsBed` (hand-owned, outside `HomeYardDressing`) is a `Bed_WorkerPallet` instance
  (the dresser doesn't place it), owned by Hobb (`Ownership`), name tag "Hobb's bed".
- Children `NpcApproach` (−2.32, 0.72, 44.28, on the NavMesh, facing the bed) and `NpcSleepAnchor` (local 0.2, −0.48,
  0.09, yaw −90 — head toward the bed's +X end, by `HobbsBox`).
- His 21–06 routine block is Sleep in it.
- Moving the bed or the box means rechecking the approach on the NavMesh. Moving the box or rerunning the dresser with
  new prop positions means rechecking the NavMesh path to that spot.

---

## Camp roster (spec-camp-worker-roster, hand-owned)

Fifteen nameless workers (`NPCs/Workers/CampWorker_<Field|Quarry|Timber><1..5>`) and five nameless guards
(`NPCs/Company/CompanyGuard_<FarmWatch|QuarryRoad|SideEntrance|NorthPost|NightPatrol>`), all `NPC_base Variant` instances.
Routines: `Scripts/AI/NPC/CLAUDE.md` → routine cast; data, heads, purses: `Data/NPCs/CampWorker/` and `Data/NPCs/CampGuard/`.
Spots `NpcRoutineSpots/Spot_CampWorker_<Key>_<Work|Noon|Evening>` / `Spot_CompanyGuard_<Post>_<Post|Yard|Drill>`, routes
`NpcPatrolRoutes/CompanyGuard_FarmWatch`, `_NightPatrol` (his stroll through the camp) and `_NightPatrol_Fields` (his real round; at least 20 m
from the barn door, where Vogel stands 00–03).

| Root (hand-owned) | Holds |
|-------------------|-------|
| `Camp/WorkGangTents` | `Bed_Field1..5` (`Bed_FloorPallet` in `WorkGangTents/Tent_0..4`, owned, "Worker's bed"; `Bed_Field5`'s approach is on the tent's back side, a sack blocks the front), `Seat_FireRing_Log_A` / `_Log_B` / `_Stool` round the fire ring (−59.4, 28.2) |
| `Camp/Garrison` | `GuardBed_FarmWatch` / `_QuarryRoad` / `_SideEntrance` / `_NorthPost` (`Bed_WorkerPallet` on the barracks floor, seated by `Place Area 1 Garrison`, owned, "Guard's bunk"; NightPatrol hot-bunks in FarmWatch's), `Seat_Well_Bench` by the garrison well (under 1.2 m) |
| `Camp/Farm` | `Seat_Well_Bench` by the farm well (the field hands' noon) |
| `Camp/TimberYard` | `Seat_Shelter_Log` (the sawyers' noon, by the hewing block; seated by `Place Timber Yard`) |
| `Camp/Warren` | `Seat_CourtFire_Bench`, `Seat_CourtFire_Stool` by the Warren's court fire |

- Own board huts: `PlayersZone/worker-hut-02 (4)` (Quarry3), `(11)` (Timber1), `(12)` (Timber2): `WorkerBed_<Key>`
  (`Bed_WorkerPallet`, owned) under `Area1_Blockout/TentCamp/PlayersZone`, each hut's `RestrictedArea` switched on
  with its owner and one warning.
- Generated beds slept in (left **free**, no owner: the site docs call them places to sleep for anyone): Shelves
  `Hovel_2` / `Hovel_3` (Quarry1 / 2), Stoneworks `Hut_0` / `Hut_1` (Quarry4 / 5), Warren `BankRow` two beds (Timber3 / 4)
  and `StiltHut` (Timber5), the east court shed's middle / east (crowd workers Quarry / Timber), the home yard's
  `TarpBayEast` bed (crowd worker Field). Each got hand children `NpcApproach` (local (−0.95, 0.03, 0), yaw 90) and
  `NpcSleepAnchor` ((0.2, −0.82, 0), yaw 270) wired into `Bed`: **a place-command or Dress Home Yard rerun rebuilds the
  goods and drops them** — re-add them, or the NPC stands by the bed all night (`NpcRoutine` warns, `NpcBedDataTests`
  fails). Only the Stoneworks pair is put back by its builder (`StoneworksBuilder.SettleMasons`, in the Sites run).
- **Camp cast** (spec-camp-polish-and-life; `Data/NPCs/CLAUDE.md` → Camp cast): six more workers (`Quarry6`, `Quarry7`, `Field6`,
  `Timber6`, `Timber7`, `Dock1`), four guards (`Sergeant`, `FortRoad`, `Watchman`, `CompanyYard`), the innkeeper and the doctor. Their generated beds (Stoneworks
  `Hut_2` / `Hut_3`, Shelves `Hovel_1` / `Hovel_4`, Warren `SleepingShed` and `StiltHut`) get their two points from `Tools/NPCs/3. Settle Camp Cast`: run it
  again after those places are rebuilt. Interior beds and seats: `Camp/<Site>/Interior`.
- The field hands' work spots stand in the furrows between crop rows (the graybox rows have no collider, an NPC
  placed on a row stands inside it).

---

## Camp trade goods (`Camp/TradeGoods`, spec-camp-trade-goods, hand-owned)

42 kit-prop trade goods (`Item_WoodenBowl` … `Item_SilverPlate`, `ScriptableObjects/Items/CLAUDE.md`) and three small
owned boxes, placed with `Editor/Items/ItemPlacementUtility` (`PlacePickup` / `PlaceOwnedBox`: ray down onto Default
colliders, collider bottom 3 mm above the hit, overlap warning). Each pickup has a `SaveableObject` (ids by
`Tools/Save/Validate Save IDs`) and a **kinematic** Rigidbody (scene override: placed goods never settle or fall through
a thin table; a dropped copy of the prefab still falls). An `Ownership` makes taking one a theft.

| Group | Holds |
|-------|-------|
| `FieldTents` | One or two cheap goods beside `Bed_Field1/2/3/5`, each owned by the bed's worker; `Field4Box` ("Box", owned by Field4) |
| `WorkerHuts` | Goods beside `WorkerBed_Quarry3` / `_Timber1` / `_Timber2` (owned); `Timber2Box` on the bed's approach side, 1.25 m out (clear of the window sill) |
| `SharedBeds` | One good beside each free generated bed a roster worker sleeps in (Hovel_2/3, Stoneworks Hut_0/1, Warren BankRow ×2, StiltHut), **owned by that worker** although the bed is free |
| `Garrison` | Four goods on the barracks `Table` (owned by four guards); `GuardFootlocker_QuarryRoad` at `GuardBed_QuarryRoad`'s foot (12 gold, tin mug, candles, bone dice) — that bed's `NpcApproach` moved to local x −2.2, past the footlocker, as on `GateGuardBed` |
| `WarehouseTallyRoom` | Basile's goblet (tally stool) and inkpot (strongbox lid) |
| `Canteen` | Jug and mug on the kitchen work table, owned by the Cook |
| `CompanyStore` | Brass scales on the store's counter (moved there by `Place Forge And Store`), owned by the Storekeeper |
| `GangHouse` | Goblet, jug, mug on the lodge table (owned by Rocco); an empty bottle by `KetchBed` (owned by Ketch) |
| `Lying` | Unowned: Shelves fire, Warren court fire and den table, east court, mess tables, tent-camp fire, quarry floor by `QuarryWorker_Spot` |

Containers that got a good in their `_startingItems`: `Quests/CompanyTrust/OsgarsDesk` (Old Ledger),
`TentCamp/Canteen/StoreChest` (Silver Plate), `Quests/HiddenStashQuest/BrannsStash` (Silver Plate). Pockets
(`_startingItems` + `PickpocketPockets`, Light): Field2 and FarmWatch (candles), Quarry1 and Timber3 (spoon). The
Storekeeper stocks 6 tallow candles. The boxes' save keys are `KilledFact_<BoxName>` in
`Data/Enemies/StartingTown/Generic/` (`StartingTown_Container_<BoxName>`). The NavMesh was not rebaked: the boxes are
small and sit off the beds' approach points. **A place-command or Dress Home Yard rerun that rebuilds a generated bed
leaves its good floating or buried**: re-run the placement for that group.

---

## Smuggling route holders (`SmugglersTunnel`, hand-owned)

Root `SmugglersTunnel` (spec-smuggling-route-locks-and-keys; quest `docs/World/Quests/SmugglersTunnel.md` P2–P3). Every
container is a `Base_Container` with `Ownership`, `SaveableObject`, a `PersistentID` (its own `KilledFact` save key) and a
`ContainerTakeFact` on its key / tally.

- `DockGuardBed` (`Bed_FloorPallet`, owned by the Dock Guard) lies over the graybox `CompoundGate/GuardPost/Bedroll`,
  along it; `DockGuardChest` (owned) stands east of it under the lean-to, reached from outside its north posts (the roof
  is about 1.2 m up): a `Key_GangTunnel` copy → `WorldFact_Smuggling_DockGuardKeyFound`. Not west of the lean-to: the
  compound gate's `Leaf_South` stands there.
- `GateGuardBed` (`Bed_WorkerPallet`) and `BarnGuardBed`, the two western beds on the barracks floor; `GateGuardChest` at its foot:
  a `Key_GangTunnel` copy → `WorldFact_Smuggling_GateGuardKeyFound`. Both owned by Emil (`NPC_GateGuard`, name tags
  "Emil's bed" / "Chest"); the bed's `NpcApproach` stands past the chest at the bunk's foot (local x −2.2).
- `KetchBed` (`Bed_FloorPallet`, owned by Ketch, "Ketch's bed") in the graybox `TentCamp/MafiaZone/worker-hut-28`, along
  its east wall (hut local x +0.65), head to the back wall; `NpcApproach` in the middle of the hut. The anchor sits 0.3 m
  lower than a worker pallet's (`Bed_FloorPallet` is 0.3 m lower). Swapping the hut for a shell means moving the bed.
- `BasementCrate` (kit `SM_Crate_B_01`, the container's chest model off) in the gang basement against the camp wall,
  between the stacked crates and the stair well, owned by Rocco: `Item_DockTally` → `WorldFact_Smuggling_DockTallyTaken`.
  It also serves Rocco's run: `Quests/GangRun/Load_Run` puts the three `Item_GangBundle` in it, a second
  `ContainerTakeFact` sets `WorldFact_GangRun_GoodsTaken`, and opening it is legal while
  `DialogueFact_StashOwner_Run_Accepted`, until `_Run_Done` / Warden `Reported` / `ReportedAll` / Rocco `Refused` /
  `Audience_Joined`. In that window the tally and the gold are legal to take too (accepted).
  The kit crate's pivot is off-centre: its box collider is fitted to the mesh, not the root.
- `DiscoveryTriggers` (spec-smuggling-discovery-triggers-and-basement-area, quest P4), `WorldFactTrigger`s with one
  `Shape` box each: `CellarEndTrigger` (the side room's south half, in front of `TunnelDoor_Cellar`) →
  `WorldFact_Smuggling_CellarEndFound`; `CellarEnteredTrigger` (WarehouseCellar P2, spec-warehouse-cellar-entered-trigger: the cellar's
  main room, x 14.15..19.55, z 50.45..58.65, y −0.4..2.6 (below the floor so the feet are inside), 0.3 m in from its walls, clear of the passage and the side
  room; a step past the dock door or out of the passage fires it, the hall floor above doesn't) →
  `WorldFact_WarehouseCellar_Entered`; `TunnelWalkedTrigger` (the whole north leg under the gateway, x 32.4, the only
  way through; polled every 0.1 s so a running player can't cross it between polls) → `_TunnelWalked`; `GangEndTrigger` (the basement room past the stair well) → `_GangEndFound`;
  `MeetingTrigger` (the whole basement, landing included; hours 2→3; NearSpot 1.8 m at
  `SmugglersTunnel/Spot_SmugglingMeeting`, by `BasementCrate`; flat distance. 1.8 m, not 3 (spec-pickpocket-teaching-and-marks):
  a Ketch without `Key_GangBasement` stops behind the nets outside the hidden door, 2.6 m flat from the spot, and must
  not count; the Dock Guard stands 0.8 m from it) → `_MeetingSeen`. `_requiredNpc` = scene `DockGuard`;
  `_extraRequiredNpcs` = scene `GangDoorman` (Ketch): it fires only while both men are there (02–03, both by the hidden
  door).
- **Accomplices** (spec-place-smuggling-accomplices): scene-root `GateGuard` (Emil Maurer) and `GangDoorman` (Ketch),
  `NPC_base Variant` + `NpcRoutine`, killed facts `KilledFact_GateGuard` / `_GangDoorman` (`Data/Enemies/StartingTown/Generic/`).
  Spots under `NpcRoutineSpots`: `Spot_GateGuard_Night` (the gateway's camp side, 2 m west of Zoller's post),
  `Spot_GateGuard_Yard` (garrison yard by the well), `Spot_GangDoorman_Deck` (deck, beside the hidden door, facing the lake).
  `RA_GangBasement` is owned by `NPC_StashOwner` and `NPC_GangDoorman`. Its legal window and the `BasementCrate` /
  `Quests/GangRun/DropCrate` windows also close on `DialogueFact_Warden_Audience_Joined` (anyone who ever joined the Company, spec-faction-9).
- Keys elsewhere: `Key_WarehouseCellar` in `WarehouseGuard`'s starting items, `Key_GangTunnel` + `Key_GangBasement` in
  `GangDoorman`'s, `Key_GangBasement` in `DockGuard`'s
  (his way into the meeting, spec-npc-door-traversal), `Key_GangTunnel` + `Key_GangBasement` in
  `HiddenStashQuest/BrannsStash`. NPCs path through a locked door only with its key in their inventory
  (`Scripts/World/INTERACTION.md` → NPCs and doors).
- `CompanyStrongbox` (spec-fact-driven-seizure, quest P7): `Base_Container` chest on the warehouse tally room floor
  against its north side (23.35, 4.65, 57.0, yaw 90), empty, owned by the Warehouse Guard, locked (Lockpicking 1 or
  `Key_WarehouseCellar`), `PersistentID` → `KilledFact_CompanyStrongbox`. Keep it clear of `TallyFurniture` (z < 55.8).
- `Seizure` (`FactSeizure`): on `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` it empties `BrannsStash`
  (sparing `Item_BrannsTally` and both gang keys), `BrannsFoodChest`, `GangHouseChest`, `BasementCrate` (sparing `Item_DockTally`: its gold and any bundles go),
  the run's `DropCrate` (the bundles, wherever they are when the Warden hears)
  and Rocco's purse (`GoldSystem`, authored 25) into `CompanyStrongbox`, then sets `WorldFact_Smuggling_GoodsSeized`.
  The basement's goods props vanish on that done fact (`Prefabs/World/GangHouse/CLAUDE.md` → Stores).

---

## Company trust (`CompanyTrust`, hand-owned)

Basile Perrin, the warehouse clerk (spec-place-warehouse-manager; quest `docs/World/Quests/ManagersBottle.md` P1).

- Scene-root `WarehouseManager` (`NPC_base Variant` + `NpcRoutine`, killed fact `KilledFact_WarehouseManager` in
  `Data/Enemies/StartingTown/Generic/`), spawned on his desk spot.
- `CompanyTrust/WarehouseManagerBed` (`Bed_WorkerPallet`, owned by Basile, "Basile's bed") along the tally room's south
  wall at (22.85, 4.65, 53.45), yaw 0 (x 21.85..23.85, z 53.0..54.1): the room's only free strip, south of the desk and
  stool (z ≥ 54.4) and north of `TallyFurniture`'s iron box (z ≤ 52.9). `NpcApproach` on the open floor between the bed
  and `TallyDoor` (22.25, 54.45); `NpcSleepAnchor` as `HobbsBed`'s.
- Spots under `NpcRoutineSpots`: `Spot_WarehouseManager_Desk` (22.5, 4.65, 55.1, yaw 90: west of the stool, facing the
  desk) and `Spot_WarehouseManager_Ramp` (19.4, 4.65, 59.2, yaw 345: the landing's east end at the top of the river
  ramp, facing the quay and the barge).
- `CompanyTrust/OsgarsDesk` (spec-company-paper-lading-slips-desk; quest `CompanyPaper` P2): a `Base_Container` on the
  desk top's south end at (23.78, 5.40, 54.66), yaw 90, chest `Visual` off, child `PaperStack` (`Multistory Dungeons 2`
  `Paper_01`, the sealed stack), child `Inkpot` (`Inkpot_01`, dressing, no collider) at world (24.0, 5.40, 54.95), and a
  root box collider round the paper (the base prefab's collider is on `Visual`). Added per instance as on `HobbsBox`:
  `Ownership` (Basile), `InteractionHighlight` (`_targets` = the `PaperStack` renderer only), `SaveableObject`,
  `PersistentID` → `KilledFact_OsgarsDesk`. Unlocked, "Desk", holds `Item_LadingSlips` ×1, no take fact.
  `CompanyTrust` and `Quests` sit at the origin, so these positions are world ones. The desk's ledger (x 23.6..23.94,
  z 54.85..55.58) and candle are part of `TallyFurniture`: keep new props off them.
- **Copying `InteractionHighlight` from another instance copies its `_targets`** (they point at that instance's
  renderers): set the new object's own targets, or empty the list so `Awake` collects its child renderers.
- The tally room joins the hall only through `TallyDoor`'s runtime door link: in edit mode every path out of it is
  partial. Check paths in play mode.

---

## Stolen belongings (`Quests/StolenBelongings`, hand-owned)

What came on the convoy's wagon (spec-stolen-belongings-quest; `docs/World/Quests/StolenBelongings.md`). `BelongingsCrate`, unlocked and
nobody's, on the south side of the warehouse cellar's main room (17.35, 0.1, 51.3), inside `RA_WarehouseCellar`: opening it sets
`WorldFact_Belongings_Found`. The root's `FactStock` fills it with the picked origin's belongings (done fact
`WorldFact_Belongings_CrateFilled`); a `FactRemovedObject` hides it for the Wretch. It cuts its own hole in the NavMesh.

`UnloadedWagon` on the beach west of the quay (-6.9, 61): a copy of the Company yard's `ConvoyWagon` without its load, with one carving obstacle in place
of its bake volumes. It stands clear of the dock worker's way. It is there from the start: nobody can see it before the arrival.

---

## Free worker path (`Quests/<QuestId>`, hand-owned)

The quests of `docs/World/Areas/area-001/free-worker-path.md`. A thing not listed under a quest's root sits with its site.

| Quest | In the scene |
|---|---|
| `PairOfCrutches` | `Camp/WretchesShelves/Seats/Seat_Fire_Wat` (−10.27, 0.60, 36.10), `WatCrutches` against the log once given |
| `TheSweepings` | `Sack_Gerrit` (12.75, 0.72, −93.85) |
| `LeftInTheMeadow` | `PimsScythe_Pickup` (75.29, 3.23, −129.20); `Spot_FieldHand_Reap` (31.50, 0.65, −102.70, facing the standing wheat 1.3 m ahead) |
| `OneThatFloatedOff` | `BeerCrate_Pickup` (−13.00, −2.13, 90.30) between three rocks by the far bank |
| `SnoringGuard` | `Spot_Ansel_ChoppingBlock` (14.00, 0.50, 13.20), `Camp/EastCourt/Seats/Seat_Fire_Ansel` (16.20, -0.36, 17.90), the bunkhouse's beds |
| `OtherEndOfTheSaw` | `PlankStack` (−34.90, 0.29, −6.50), Remi's `Camp/TimberYard/Seat_Shelter_Log` (−40.60, 0.32, −5.00) |
| `WhatHarlTook` | `FishingFire` (108.60, −1.05, 11.20): the cove's fire pit burns while Zoller fishes; his seat is on the cove's log |
| `BetterWorkBetterFood` | `MovingList`, the book in the ledger room (−44.33, 1.93, −23.10); `MovedMensCart` (−6, 0.21, −43) and `ArchwaySeen` at the archway; `WatTaken`, `WatsCrutchesGone`, `JoryTaken`; `Seat_Fire_Jory` (−9.38, 0.60, 37.87); area `RA_GarrisonLedgerRoom` |
| `ShutTheDoor` | `HobbsCandle` (−2.81, 1.21, 43.91), lit 21–02 once he has asked the player in (`CandleAfterInvitation`, `CandleHours`). Its light hangs in front of him (−1.55, 1.75, 44.05): at the wick his face stayed black |

---

## Gang run (`Quests/GangRun`, hand-owned)

Rocco's night smuggling run (spec-gang-night-run-crates-and-bundle; quest `docs/World/Quests/GangNightRun.md` P3–P4).
`Quests/GangRun` sits at the origin. Its crate is a copy of `SmugglersTunnel/BasementCrate` (`Base_Container`, chest
`Visual` off, kit `SM_Crate_B_01` model, root box collider fitted to the off-centre mesh), with its own
`PersistentID` → `KilledFact_GangDropCrate` (`Data/Enemies/StartingTown/Generic/`), a
`SaveableObject`, `InteractionHighlight` on its four `CrateModel` LOD renderers, unlocked, owned by `NPC_StashOwner`.

- The run is loaded into `SmugglersTunnel/BasementCrate`: the basement holds one crate for both quests (playtest
  2026-12-23, note 13; the former `RunCrate` is gone). See its entry above.
- `DropCrate` ("Crate"): pivot (23.165, 0.1, 55.30), yaw 0, box x 22.63..23.17, z 54.76..55.30:
  on the cellar side room's east wall, between the two barrels (z ≥ 55.48) and the stacked cellar crates (z ≤ 54.35),
  north of `CellarEndTrigger` (z ≤ 54.5). Legal while `Run_Accepted`, until `WorldFact_GangRun_GoodsStowed` / `Run_Done`
  / `Reported` / `ReportedAll` / `Refused`: the stow is legal (a day-time stow can be redone), taking the goods back
  once they count is theft (a visit opened legally stays legal to its end). `ContainerPutFact`
  (`OnContainerItemPut`, `Item_GangBundle` ×3, `_requiredFact` = `HourWindowFact_Night_21_02`) →
  `WorldFact_GangRun_GoodsStowed`.
- `Load_Run` (no collider, no renderer, at `BasementCrate`): `InventorySystem` with 3 × `Item_GangBundle`, scene `_saveId`,
  and the `FactSeizure` that moves them into `BasementCrate` on `Run_Accepted` (done fact `WorldFact_GangRun_CrateFilled`).
- `BargeHold` (same, empty, at `DropCrate`): its `FactSeizure` empties `DropCrate` into it on
  `DialogueFact_StashOwner_Run_Done` (done fact `WorldFact_GangRun_Shipped`): the goods have left.
- **The basement is a 205° room:** an axis-aligned box from its colliders' bounds lands in the walls (`Base_Camp` is a
  rotated slab). Place props in the room's frame (centre (44.40, −0.5, 52.40), right (−0.906, 0, 0.423), forward
  (−0.423, 0, −0.906)), and check them against both colliders and the `BasementStores` sacks, which have none.
- `DropCrate` stands on baked NavMesh, out of the NPCs' paths.

---

## Arrival sequence

event-001, `spec-area-1-arrival-escort-beating` + `spec-area-1-arrival-hut-briefing`. The scene root `ArrivalSequence`
(`Game.World.ArrivalSequence`, data `Data/World/ArrivalSequence_Event001`) is hand-owned.

- `PlayerSpawnPoint` stands outside the arrival gate at (−40.8, 37.0), facing the camp; `ArrivalSequence/DevPlayerSpot`
  (dev skip target) is outside the player hut's south door.
- `Lanes/Lane_L_*` / `Lane_R_*` (same count; the last pair flanks `WatchSpot` at (−9.5, 25), west of the stage) follow
  the arrival sight lane.
- `WardenStageSpot` (1.2, 23.6) and `TamStageSpot` (−0.1, 24.8) stand on the stage's deck (all of it walkable, checked
  2026-12-27); recheck them if the stage or its bake changes. The whole arrival was played on the new stage that day.
- `HutLane_R_1` stands at (−6.2, 27.2), clear of the stage (moved 2026-12-27 from under the deck, where the right guard climbed the stage).
  Keep lane points off the deck's footprint: the nearest walkable spot there is the deck itself.
- `CompanyGuard_ArrivalLeft` / `Right` (`NPC_base Variant`, own `NPC_CompanyGuard_Arrival*` entities and killed facts)
  stand at `NpcRoutineSpots/Spot_ArrivalGuard_Left` (in the gateway, looking out) and `_Right` (−34.29, 36.44: inside, looking at the square),
  and take turns on a tower (block `TowerWatch`): Left 20–02 and 10–12, Right 02–08 and 15–17; Right holds the gateway 10–12.
- BeatenWorker has an all-day routine to `Spot_BeatenWorker_Campfire` and `_availableAfter` = `WorldFact_Arrival_Done`.
- Part 2: `HutLanes/HutLane_L_*` / `HutLane_R_*` (7 each; index 0 = the stage lane ends) run east across the square,
  north past the campfire, to the yard shared by the player hut's south door and Hobb's hut `worker-mate` east door — the
  yard is only reachable from the east (the west way goes through Hobb's hut). The last pair flanks `TentMateSpot`
  (1.41, 45.30, Hobb's briefing spot) and `HutWatchSpot` (1.09, 44.70).
- Set `_devStart` on the `ArrivalSequence` component to SkipAll (start by the hut) or SkipToHutEscort (start at part 2),
  or use the context menus **Dev: Skip Arrival** / **Dev: Skip to Hut Escort** in Play.

## Pickpocket marks (spec-pickpocket-teaching-and-marks)

`PickpocketPockets` on the scene roots; every item is also in the root's `InventorySystem._startingItems`. Coins
(`GoldSystem._startingGold`, the trade purse) are always the first layer and need no entry.

| NPC (root) | Purse | Light | Heavy |
|---|---|---|---|
| `QuarryWorker` | 12 | `Item_SaltPork`, `Item_ClayPipe` | — |
| `BeatenWorker` (Fabien) | 3 | `Item_Bread`, `Item_Lockpick`, `Item_BoneComb` | — |
| `FieldHand_Pim` | 5 | `Item_Apple` ×2, `Item_WhittledFigure` | — |
| `BarnWorker_Gerrit` | 8 | `Item_Bread`, `Item_BoneDice` | — |
| `TentMate` (Hobb) | 6 | `Item_Apple`, `Item_TinWhistle` | — |
| `GangDoorman` (Ketch) | 30 | — | `Key_GangTunnel`, `Key_GangBasement` |
| `GateGuard` (Emil) | 18 | — | `Key_GangTunnel` (a copy; `GateGuardChest` keeps its own) |

Shop purses (they never refill): `Storekeeper` 200, `Blacksmith` 150, `Cook` 120, `KitchenHand` 40.
**Starter weapons** (`Camp/StarterWeapons`, spec-starter-weapons, hand-owned): `HomeYard_WoodenClub` leaning on the log seat by the home yard's fire (Hobb's "old branch")
(the scenery axe that stood in it is gone, from `Dress Home Yard` too) and `Kitchen_ButchersKnife` on the canteen's work table (owned
by Tonio). `NPCs/Company/Storekeeper_WeaponStock` puts the Storekeeper's bow, arrows and Flamberge on sale once the player joins the Company.

The Storekeeper's stock holds the one Area 1 map, `Item_MapOfTheValley` ×1 (60 gold; spec-map-tab): the only way to get
the Map tab in StartingTown.
