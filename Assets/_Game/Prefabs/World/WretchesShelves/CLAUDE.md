# CLAUDE.md — Assets/_Game/Prefabs/World/WretchesShelves

> Loaded when Claude accesses files in this folder. The generated Wretches' Shelves of `TentCamp/WretchesCorner`
> (`spec-area-1-wretches-shelves`): a plank deck on posts against the bank, hovels on it and before it, a perch,
> a log stair, a plank ramp and a burrow in a terrain hole, in movable pieces. Look, build brief and *As built*:
> `Art/Environment/Camp/WRETCHES_SHELVES_CONCEPTS.md`. Piece model: `Prefabs/World/EastCourt/CLAUDE.md` and the
> guard post.

---

## Pipeline

`Tools/World/Capture Wretches Shelves Ground` (`Source~/wretches_shelves_ground.json`: the burrow's hole cells and
the bank's heights at their corners) → `Art/Environment/Camp/models/wretches shelves/Source~/build_wretches_shelves.py`
(loads the east court's script, which loads the warehouse's; `blender -b -P`) → `WretchesShelves.fbx` +
`WretchesShelves.json` → `Tools/World/Build Wretches Shelves Prefab` → `WretchesShelves.prefab` →
`Tools/World/Place Area 1 Wretches Shelves` → `Tools/World/Capture Area 1 Terrain Sculpt` (first run) → rebake → the
ground (paint, scatter, decals). All three commands are `WretchesShelvesBuilder`'s. The script is the only source of
sizes and of each piece's first pose; the hole's rectangle is the builder's (`BurrowHole`).

- **Frame.** Root at world (−22, 0.6, 44), unturned. The west arm runs along the diagonal bank: `P(s, off)` in the
  script gives the point `s` metres along the foot line from (−31, 41.5) and `off` metres out of the bank.
- **Pieces** (`Shelves/Pieces/<name>`, 27; about 30,000 triangles): `Shelf_West`, `Shelf_North`, `ShelfHovel_1..4`,
  `Perch`, `LogStair`, `PlankRamp`, `StrawHeap`, `BayBed_1..3`, `Burrow`, `Hovel_1..6`, `LeanTo`, `Fire`, `Seat_A/B`,
  `LampPost`, `Barrel`, `Sacks`.
- **One wood** as in the east court; own parts: `Blankets`, `Sacks`, `Cloth`, `Rags`, `Bark`, `Straw`, `Bank`
  (`WretchesShelvesBuilder.PartMaterials`). `Bank` is the piece of bank the hole takes away, rebuilt from the
  captured heights on `M_Camp_BankRock` (URP Lit on the terrain rock layer's textures, mapped as the terrain is).
- **Straw.** `T_Hay_01a_A` is a card: its lower 45% is empty. A modelled straw surface keeps its V inside the solid
  band (the heap folds it back and forth); a box projection shows black stripes.
- **Beds** are the game's `Bed_FloorPallet`, as goods: three bays under the west arm, the open `Hovel_4`, the
  lean-to. The other hovels are closed, solid dressing: nobody enters them (see *Known limits*).
- **Lights:** the fire and one kit lantern on a pole at the shelf's corner, both `ClockNightLight`.
- **Kit rocks.** The place command stands eleven `SM_Rock_01/02/04` once, as `Environment/Rocks/WretchesBank`
  (hand-owned from then on; never rebuilt while the group exists). Their full-detail meshes are 140k–283k triangles
  each (they have LOD groups): keep the count low. A rock hanging under 1.8 m over a walk closes it in the bake.

## The burrow and the terrain

- The hole is 3 × 2 terrain cells (x −20.51..−17.58, z 49.80..51.76): the bank is a ridge about 2 m thick with the
  palisade on it (`outer-fence-3` stands at z 52.1–52.5 there, and 0.9 m behind the west bank's foot line), so no
  room goes deeper and nothing can be cut back.
- `Area1TerrainBuilder` cuts the hole again on every terrain run (`CutBurrowHole`, from the parts file).
- **A bake collects the terrain without its holes.** The place command sinks the terrain corners that touch only
  hole cells to 0.3 m under the yard (`SINK`), or the bank's face still stands in the mouth for agents. That is a
  height edit: capture the sculpt after the first run. `BankDrift` compares the hole's rim only, and the ground
  capture writes the inner corners as a line between their row's ends, sunk or not.
- The place command refuses when the rim has moved more than 5 cm since the capture: capture, run the script,
  rebuild.

## Walks and the bake

- Deck, stair and ramp meshes are baked as they are; their walk boxes are for the player. Deck top: world y 2.8
  (north arm 2.77, lapping 3 cm under the west arm), perch 4.4.
- **A step must leave no gap at a deck's edge.** A 15 cm gap between the deck and the stair's first log is an edge
  to the bake: both sides are eroded by the agent's radius and the stair is cut off. The first log reaches under
  the deck; steps overlap.
- A stair or a platform an agent uses is at least 1.3 m wide between rails (0.8 m baked to nothing).
- Agents reach both arms (stair, ramp), the perch and the burrow. The metre where the two arms meet has no
  NavMesh (the player crosses it); agents go round by the yard.

## Known limits

- The hovels are too small to enter and the shelf hovels and the bay beds cut into the bank: to be remade with
  rooms in terrain holes (a later spec).
- The burrow is 2.9 × 1.75 m with a mouth 1.9 m clear, under the camp's 2.1 m doorway rule.
- No ground line to the latrine.
- Tests: `Tests/EditMode/WretchesShelvesPrefabTests` (pieces, part materials, walk boxes, the mouth, lights, beds,
  budget, `BankDrift`, `CutBurrowHole`, malformed parts files). Walk heights and slopes are not tested.
