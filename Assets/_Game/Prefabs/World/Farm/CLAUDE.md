# CLAUDE.md — Assets/_Game/Prefabs/World/Farm

> The Area 1 farm behind the fort hill (`StartingTown` → `Area1_Blockout/Farm`): tithe barn, working yard, manager's house
> with its garden, fields in harvest. Four script-built Blender models wrapped in four generated prefabs, in pieces the user
> can move, with one builder and one place command. Look, artworks and brief: `Art/Environment/Camp/FARM_CONCEPTS.md`; wood and
> thatch rules: `Art/Environment/Camp/CLAUDE.md`. Specs: `spec-area-1-tithe-barn`, `spec-area-1-farm-yard-house-fields`.

---

## Pipeline

The four prefabs are **generated**: never edit them by hand. Their scene instances are moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 0 | `Tools/World/Capture Farm Ground` (only after a terrain change under the farm) | `Source~/farm_ground.json` |
| 1 | In `Art/Environment/Camp/models/farm/Source~/`: `build_tithe_barn.py`, `build_farm_yard.py`, `build_managers_house.py`, `build_farm_fields.py` in Blender (`blender -b --factory-startup -P`, 2–5 s each, can run together) | one `.fbx`, `.json` (parts file) and `.blend` each |
| 2 | `Tools/World/Build Farm Prefabs` (`Editor/World/FarmBuilder`) | `TitheBarn`, `FarmYard`, `ManagersHouse`, `FarmFields` `.prefab` |
| 3 | `Tools/World/Place Farm` | the instances that are missing (in place of their graybox), then the hand-owned objects below |
| 4 | Rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save | |

- **Step 2 rewrites all four prefabs** with new file ids for most objects, also the ones whose model didn't change: restore those with git if nothing in them changed.
- `farm_lib.py` holds what the four share (thatch, wattle, sheaves, crops) and loads the garrison's script as its library. The cut-out
  textures come from `make_farm_textures.py`.
- `Tools/World/Build Area 1 Sites` seats them as `Farm/Barn`, `Yard`, `House`, `Fields`, each only while its plots of
  `layout.json` are where its model was built (`FarmBuilder.CanSeat`). A site that can't be seated logs an error and gets its
  graybox **alone**; the place command leaves such a site as it stands and settles the others.
- The animals (`Farm/Herd`) are the livestock prefabs (`Prefabs/Entities/Monsters/CLAUDE.md`), placed by `Area1Farm.BuildHerd`, in none of the four
  farm prefabs. Keep their names: each finds its `KilledFact_<name>` by it.
- `HOUSE_PARTS` is a `const` for `SiteInteriors`: any other member of `FarmBuilder` read there starts the two classes in a ring.

## Pieces and contract

| Prefab | Pieces | Triangles |
|--------|--------|-----------|
| `TitheBarn` | `TitheBarn` (with its inside, cart doors, loading door and hoists), `SheafCart`, `DoorSacks`, `RainCask`, `BackLogs`, `FieldTally`, `ScytheRack`, `WaterBarrel` | 43,394 |
| `FarmYard` | `ThreshingShed`, `OxMill`, `Well`, `OxByre`, `OxPaddock`, `PaddockTrough`, `PaddockHay`, `Rick_0`–`2`, `HayShed`, `HayBarrow`, `DungHeap`, `MuckBarrow`, `Hurdles` | 34,081 |
| `ManagersHouse` | `ManagersHouse` (its furniture under `Camp/Farm/Interior`), `HouseBench`, `FirewoodStack`, `RainCask`, `ChoppingBlock`, four `Garden_Fence_*`, seven `Bed_*`, `CompostBox`, `GardenTools` | 25,596 |
| `FarmFields` | per field: four `_Fence_*`, `_Standing_*`, `_Stubble`, `_Stook_*`, `_Sheaves`; `Haycock_0`–`11`, `Windrows` | 46,586 |

- **Cart doors** (`ClockDoors`): open 06:00–20:00. They wait while the player or a conscious NPC is in the doorway or in a leaf's
  way, found **by position** (an NPC's solid colliders are its ragdoll's, on no layer of their own). A sleep skip or a load sets
  them at once. Shut, they carve the doorway out of the NavMesh. Without a clock they stay open.
- **Loading door** in the east gable (`LoadingDoor`, a second `ClockDoors`, same hours), level with the loft, under a fixed hoist; a second hoist hangs over the
  loft's edge. The player can drop out of it by day. `FarmPrefabTests` keeps the sill and the hanging load more than a jump over the straw below.
- **Barn guard's spot** (1, −89.6) lies just outside the leaves' sweep: 5 cm of room. Move it only outwards.
- **Back hatch** (`Camp/Farm/Door_BarnHatch`, `Lockable._isBarred`): no key, skill or pick opens it, only `Latch_BarnHatch` inside;
  it stays unbarred, saved.
- **Restricted:** `RA_TitheBarn`, the Company's, inside the barn at every hour. The house and the yard are free.
- **Lights:** tally lantern, porch lantern, hearth (`FarmBuilder.Site.Lights`; its flame and smoke: `FireEffectBuilder.Fires`).
  None in the yard or by the barn's doors, on purpose.
- **Walked through:** standing crops, stubble, garden beds, windrows. Solid: stooks, haycocks, ricks, fences.
- **The pushed-over hurdle** on the barley's fence is where the wolves' drag trail starts (`wilds.json`): move one, move both.
- Heights: the barn's ridge stays under y 9, the tallest of the farm.
- Tests: `Tests/EditMode/FarmPrefabTests`, `ClockDoorsTests` check the layout as the scripts wrote it, not hand-moved pieces.

## Moving a piece by hand

Move, turn or switch off the piece itself under `Farm/<Site>/Pieces` (never a child, never the root), then:

1. `Tools/World/Place Farm`: the hatch follows `TitheBarn`, the furniture follows `ManagersHouse`.
2. After moving `TitheBarn`: `Tools/World/Reset Farm Restricted Areas`.
3. `Tools/World/Area 1 Hand Edits`: Scan, tick the `Farm/<Site>/Pieces/…` rows, Save, or the next Sites run undoes the move.
4. Rebake the NavMesh and save the scene.
5. The ground: capture its hand edits, paint, scatter, save, place the decals, save. Worn lines, wet spots and ruts are world points
   (`farm-*` in `camp-ground.json`).

What does not follow on its own: the herd (delete `Farm/Herd` and place again: it goes to `OxByre` and `OxPaddock`), the people's
spots, the garden (four fences and seven beds), the small pieces that stand against a building, and the day light of the barn and
the house (`Environment/LookVolumes/CampInteriors/TitheBarn`, `ManagersHouse`: delete, then `Place Interior Daylight`).

`TitheBarn`, `FieldTally`, `ThreshingShed`, `OxMill`, `Well`, `OxByre`, `OxPaddock` and `ManagersHouse` must stay, switched on.
Own props go under `Camp/Farm`.

## Known limits

- **The barn's roof can be reached** by a running jump from the lip of the fort's ramp, over its rail. Nothing opens up there.
- An NPC still inside the barn at 20:00 (a chase) is shut in until 06:00, or until the player lifts the bar. No routine goes in.
- The loading door's south leaf swings through the hoist's rope for a moment at 06:00 and 20:00; open and shut it stands clear.
- From the fort's tower the standing crops show as rows of cards.
- The loft has no NavMesh way up for NPCs but its ladder's link.
