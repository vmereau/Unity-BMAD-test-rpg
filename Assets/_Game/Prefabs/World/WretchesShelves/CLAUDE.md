# CLAUDE.md — Assets/_Game/Prefabs/World/WretchesShelves

> Loaded when Claude accesses files in this folder. The generated Wretches' Shelves of `TentCamp/WretchesCorner`
> (`spec-area-1-wretches-shelves`, second pass `spec-area-1-wretches-shelves-rooms`): a plank deck on posts against
> the bank, four rooms on it built into the rock, three alcoves and a burrow under it, four hovels in the yard, a
> perch, a log stair and a plank ramp, in movable pieces. The rooms, alcoves and burrow stand in terrain holes. Look,
> build brief and *As built*: `Art/Environment/Camp/WRETCHES_SHELVES_CONCEPTS.md`. Piece model:
> `Prefabs/World/EastCourt/CLAUDE.md` and the guard post.

---

## Pipeline

`Tools/World/Capture Wretches Shelves Ground` (`Source~/wretches_shelves_ground.json`: the hole cells and the
bank's heights over a window of 16 × 10 terrain corners) → `Art/Environment/Camp/models/wretches shelves/Source~/build_wretches_shelves.py`
(loads the east court's script, which loads the warehouse's; `blender -b -P`) → `WretchesShelves.fbx` +
`WretchesShelves.json` → `Tools/World/Build Wretches Shelves Prefab` → `WretchesShelves.prefab` →
`Tools/World/Place Area 1 Wretches Shelves` → `Tools/World/Capture Area 1 Terrain Sculpt` (first run) → rebake → the
ground (paint, scatter, decals). All three commands are `WretchesShelvesBuilder`'s. The script is the only source of
sizes and of each piece's first pose; the holes' rectangles are the builder's (`Holes`), and the script refuses a
capture made for other cells.

- **Frame.** Root at world (−22, 0.6, 44), unturned. The west arm runs along the diagonal bank: `P(s, off)` in the
  script gives the point `s` metres along the foot line from (−31, 41.5) and `off` metres out of the bank.
- **Pieces** (`Shelves/Pieces/<name>`, 26; about 29,700 triangles): `Shelf_West`, `Shelf_North`, `ShelfRoom_1..4`,
  `Perch`, `LogStair`, `PlankRamp`, `StrawHeap`, `Bank_West`, `Alcove_1..3`, `Burrow`, `Hovel_1..4`, `LeanTo`, `Fire`,
  `Seat_A/B`, `LampPost`, `Barrel`, `Sacks`. A room or hovel piece carries a `door` point in the parts file (the
  doorway's middle), which the tests stand a capsule in.
- **The camp's common wood, falling apart:** `wear` in the script drops about one upright wall board in six and some bark slabs, by a fixed seed; colliders stay whole. Own parts: `Blankets`, `Sacks`, `Bark`, `Straw`, `Bank`, `RockFloor`
  (`WretchesShelvesBuilder.PartMaterials`). `Bank` is the bank the holes take away, rebuilt from the captured
  heights on `M_Camp_BankRock` (`Game/FootEarth` with `_PlainRock`, the same rock as the bank's skin round it), with the
  rooms, alcoves and burrow hacked into it; `RockFloor` is the rooms' floor behind the deck, on the same material
  but walkable. The rebuilt rock is one piece per arm (`Bank_West`, and inside `Burrow`): it is fitted to its hole
  and is not meant to be moved; the rooms and alcoves in front of it are.
- **No tarps** (decided by the user): each room and hovel has a roof of its own.
- **Straw.** `T_Hay_01a_A` is a card: its lower 45% is empty. A modelled straw surface keeps its V inside the solid
  band (the heap folds it back and forth); a box projection shows black stripes.
- **Beds** are the game's `Bed_FloorPallet`, as goods, fourteen: one in each shelf room, alcove and hovel, two in
  the burrow, one under the lean-to. A bed follows its piece. `Hovel_2` / `Hovel_3`'s beds are two quarrymen's
  (spec-camp-worker-roster): hand children `NpcApproach` / `NpcSleepAnchor`, lost on a place run (re-add them,
  `Scenes/STARTING_TOWN.md` → Camp roster).
- **Lights:** the fire and one kit lantern on a pole at the shelf's corner, both `ClockNightLight`.
- **The bank round them** is the skin `wretches-bank` of `palisade-foot.json` (`Editor/World/CLAUDE.md` → Palisade feet), which took the
  place of the kit rocks. Its `openings` leave the rooms, alcoves and burrow open: move one of those and move its opening too, then
  rerun `Build Area 1 Palisade Foot`.

## The holes and the terrain

- 21 terrain cells in six rectangles: nine on the west arm, a stair of cells along the diagonal bank
  ((482,556) to (486,560)), and 6 × 2 on the north arm (x −20.54..−14.62, z 49.77..51.79). The bank is a ridge
  two to three corners thick with the palisade on it, so no room goes deeper than about 1 m into the rock.
- **No hole cell under a panel.** The place command refuses a hole cell that a `Panel_*` box of `CampEdge` overlaps
  (`Overlaps`, a turned-box test): `Panel_052` covers cell (490, 564), which is why the north hole starts at
  column 491.
- `Area1TerrainBuilder` cuts the holes again on every terrain run (`CutHoles`, from the parts file).
- **A bake collects the terrain without its holes.** The place command sinks the terrain corners that touch only
  hole cells to 0.3 m under the yard (`SINK`). The north arm has five such corners, so the burrow and the front
  1 m of the two north rooms bake. **The west arm has none** (its hole is one or two cells wide on a diagonal), so
  the bank's slab still stands there for agents: they reach the deck half of the two west rooms and the alcove
  mouths, not the rock half. The player enters everything (a terrain collider has no surface in a hole cell).
- The sinking is a height edit: capture the sculpt after the first run. `BankDrift` compares the holes' rim only.
- The place command refuses when the rim has moved more than 5 cm since the capture: capture, run the script,
  rebuild.

## Walks and the bake

- Deck, stair and ramp meshes are baked as they are; their walk boxes are for the player. Deck top: world y 2.8
  (north arm 2.77, lapping 3 cm under the west arm), perch 4.4.
- **A step must leave no gap at a deck's edge.** A 15 cm gap between the deck and the stair's first log is an edge
  to the bake: both sides are eroded by the agent's radius and the stair is cut off. The first log reaches under
  the deck; steps overlap.
- A stair or a platform an agent uses is at least 1.3 m wide between rails (0.8 m baked to nothing).
- Agents reach both arms (stair, ramp), the perch, the burrow, every room's doorway, every hovel and the three
  alcove mouths, and cross the corner between the two arms on the deck (a corner strip of planks; nothing stands
  under 1.8 m over it).
- **1.8 m clear is not enough to the centimetre.** The bake rounds heights to its voxel: a lintel 1.84 m over a
  floor closed the burrow's mouth in one bake and not in another. Keep 1.95 m or more under anything agents pass.
- Small stones modelled at a rock's foot are baked: keep them out of a mouth narrower than 1.6 m.

## Known limits

- Agents use only the front of the two west rooms and the alcove mouths (above). A bed's use point must be there.
- West rooms are 2.1 m wide (twins sharing a wall), north rooms 2.5 m; the alcoves are 1.4–1.55 m wide with the
  bed lengthwise, half out of the mouth.
- The burrow is 4.6 × 1.75 m with a mouth 1.97 m clear, under the camp's 2.1 m doorway rule.
- `Hovel_2..4` stand on spoil heaps (`camp-relief.json`, 0.76 m over the yard), each with its bed; the hovel, the heap and `CampCast`'s bed height go together.
- `Hovel_1` stands in the hollow south-east of the yard, 0.55 m lower than the others.
- Tests: `Tests/EditMode/WretchesShelvesPrefabTests` (pieces, part materials, walk boxes, the mouth, a doorway and
  one bed per room and hovel, lights, beds, budget, `BankDrift`, `Overlaps`, `CutHoles`, malformed parts files). Walk
  heights and slopes are not tested.

## Inside

Furniture, small goods and chests are hand-owned objects under `Camp/WretchesShelves/Interior` and `Camp/WretchesShelves/Chests`, put there by
`Tools/World/Furnish Area 1 Interiors`; daylight under `Environment/LookVolumes/CampInteriors` (`Editor/World/CLAUDE.md` → Interiors).
The floor beds stay goods of the prefab, at the same paths.
