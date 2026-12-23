# CLAUDE.md — Assets/_Game/Prefabs/World/TimberYard

> The Area 1 timber yard and sick house (`StartingTown` → `Area1_Blockout/TimberYard/Yard`), inside the wood gate: saw
> stage, carpenters' shop, drying shed, sick house, dead-house. A script-built Blender model wrapped in a generated
> prefab, in pieces the user can move, plus a place command for the two sawyers and the restricted areas. The forge and
> store under the same root are a prefab of their own (`Prefabs/World/ForgeStore/CLAUDE.md`). Look, artworks and build
> brief: `Art/Environment/Camp/TIMBER_YARD_CONCEPTS.md`; wood rules: `Art/Environment/Camp/CLAUDE.md`. Spec:
> `spec-area-1-timber-yard`.

---

## Pipeline

`TimberYard.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 0 | `Tools/World/Capture Timber Yard Ground` (only after a terrain change under the plot) | `Source~/timber_yard_ground.json` |
| 1 | `Art/Environment/Camp/models/timber yard/Source~/build_timber_yard.py` in Blender (`blender -b -P`, a few seconds) | `TimberYard.fbx`, `TimberYard.json` (parts file), `Source~/TimberYard.blend` |
| 2 | `Tools/World/Build Timber Yard Prefab` (`Editor/World/TimberYardBuilder`) | `TimberYard.prefab` |
| 3 | `Tools/World/Place Timber Yard` | the instance when it is missing (in place of the graybox yard), then the hand-owned objects below |
| 4 | Rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save (`Editor/World/CLAUDE.md` → Run order) | |

- `Tools/World/Build Area 1 Sites` seats the prefab too, as `TimberYard/Yard`, beside `ForgeStore`.
- The script is the only source of sizes and of each piece's first pose. It loads the garrison's script as its library;
  the builder shares the piece code of `GuardPostBuilder` and `GarrisonBuilder` and the rock code of
  `FortSideEntranceBuilder`.
- The origin is the layout's `timber-yard` (−39, −3) on world y 0, no turn. Sites seats the prefab only while the
  feature is there (`TimberYardBuilder.CanSeat`); otherwise, or without the prefab, the model, the parts file or a
  material, it logs an error naming what is missing and builds the graybox (`Area1Timberworks`). The other features of
  the yard (`carpenters-shop`, `seasoning-shed`, `charcoal-clamp`) only feed that graybox.
- **After a fallback** the two restricted areas and the log seat stay where the prefab's rooms were (Sites says so): switch them
  off, or repair the prefab, run Sites, then the place command.
- **`Place` seats the first poses:** it does not read `hand-edits.json`. When pieces have saved moves, seat the yard with Sites,
  then run `Place Timber Yard` so that the men follow.
- Its own slots (`Ty_*`) and the ones it uses differently are in `TimberYardBuilder.Slots`. `M_Camp_WoolWorn` is
  `M_Camp_WoolGrey` made lighter: the grey reads black indoors.

## Pieces and contract

33 pieces under `Yard/Pieces`, 46,712 triangles of model and 7,128 of kit rock (cap 60,000):

- **Buildings:** `SawStage` (deck at world y 2.6, slot, steps, roof, sawdust), `Skid`, `CarpentersShop` (tool room west, bay
  open to the road), `DryingShed` (with its plank stacks), `SickHouse` (porch, ward, treatment room), `DeadHouse`.
- **In the shop:** `ShopCoffin`, `ShopCrutches`, `ShopCasks`, `ShopWheel`.
- **In the sick house:** `Cot_0`–`3`, `Screen_0` / `_1`, `HearthBrazier`, `WardWashStand`, `BedsideStool`, `DoctorsBed`, `DoctorsStool`: empties here, their
  furniture and two chests stand under `Camp/TimberYard` (`Editor/World/CLAUDE.md` → Interiors).
- **Yard:** `LeanPlanks`, `BlankBoard`, `PorchBench`, `RainCask`, `Stakes`, `Handcart`, `LogStack`, `HewingBeam`, `HewingBlock`,
  `Brazier`, `BankRocks`.

- **Doorways** 2.1 × 1 m or more, steps under 0.3 m. No lock anywhere.
- **The player is taller than the bake's agent:** 1.7 m and 0.08 m of skin at each end. The way under the stage is 1.9 m
  high, so its deck's walk boxes are only as thick as the boards. A complete NavMesh path does not prove the
  player passes (`ThePlayer_PassesUnderTheSawStage`), nor that it goes the way you think: compare its length with the straight line.
- **Lights:** five `ClockNightLight` (porch lantern, ward candle, treatment room candle, brazier, shop lantern), values in
  `TimberYardBuilder.Lights`; the ward's hearth fire is the sick brazier's, a cooking station; judge them in Play at 23:00 only.
- **Kept clear:** the wood road, the wood gate's way, the lane, the way between the shop and the drying shed, the
  passage to the dead-house, and the way through the sick house round the treatment table. The wood gate's `Block` stands
  by the north post for the same reason (`TheWoodGatesBlock_StandsClearOfTheWayIn`).
- Tests: `Tests/EditMode/TimberYardPrefabTests` check the layout as the script wrote it, not hand-moved pieces.

**The place command** settles hand-owned objects, reading the pieces as they stand:

| Follows | Objects |
|---------|---------|
| `HewingBlock` | `CampWorker_Timber4`, `Spot_CampWorker_Timber4_Work`, `Camp/TimberYard/Seat_Shelter_Log` (both men's noon seat) |
| `HewingBeam` | `CampWorker_Timber5`, `Spot_CampWorker_Timber5_Work` |

`RestrictedAreas/RA_SickHouseTreatment` (the Company's, always) and `RA_CarpentersToolRoom` (the Company's, 21–06) are
hand-owned: built only when missing (a warning when a box no longer stands with its building);
`Tools/World/Reset Timber Yard Restricted Areas` rebuilds the two and touches nothing else. Yard, stage, bay, porch,
ward and dead-house are free. The command checks everything first, never saves, never bakes.

## Moving a piece by hand

Move or turn the piece itself under `TimberYard/Yard/Pieces` (never a child, never `Yard`), then:

1. `Tools/World/Place Timber Yard` when it was `HewingBlock` or `HewingBeam`.
2. After moving `SickHouse` or `CarpentersShop`: `Tools/World/Reset Timber Yard Restricted Areas`.
3. `Tools/World/Area 1 Hand Edits`: Scan, tick the `TimberYard/Yard/Pieces/…` rows, Save. Sites owns the root, so a move
   that is not saved there is undone by the next Sites run.
4. Rebake the NavMesh and save the scene.
5. The ground: capture its hand edits, paint, scatter, save, place the decals, save. Grass follows the walls, chips and
   bark follow `HewingBeam`, `HewingBlock` and `LogStack`; worn lines, spots, the litter by the stage and the bay, and decal routes are world points (`timber-*` in `camp-ground.json`).

What does not follow on its own: `Skid` and `SawStage` meet at the deck's edge, the four `Shop*` pieces stand in the shop,
`PorchBench` on the porch, `RainCask` under the sick house's eave, `Stakes` and `Handcart` by the dead-house. Own props go
under `Camp/TimberYard`, never inside the root.

A small piece can be deleted: the commands go on without it. `SickHouse`, `CarpentersShop`, `HewingBlock` and
`HewingBeam` must stay, switched on.

## Known limits

- **Nobody works the saw:** there is no sawing clip. The doctor (Lambert Sayle, `Data/NPCs/Doctor/`) has the ward and the bed in the treatment
  room, the carpenter (`CampWorker_Timber7`) the shop's block; the cots are free.
- **The sick house's porch step** runs to the porch's east end (`STEP_EAST`): NPC paths cut that corner, 0.5 m high without it.
- **The saw stage's steps from the side:** the NavMesh lets an agent climb onto them sideways (its climb is 0.75 m), the player only from
  the foot. Nobody has a spot on the deck today; watch the first one who gets one.
- **The bank's earth is hand paint** (58 cells): the painter keeps rock on slopes, so it lives in `camp-ground-edits.bin`.
- The old rows `TimberYard/CharcoalClamp`, `Logs_Clamp` and `SeasoningShed` of `hand-edits.json` match nothing while the
  prefab stands; the graybox fallback still uses them.
- A full Sites run brings back `RampGate/FieldsGate/Pieces/Hurdle`, removed by hand and not saved as a hand edit.
