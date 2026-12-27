# CLAUDE.md — Assets/_Game/Prefabs/World/ShortMeasure

> The Short Measure, the Area 1 tavern (`StartingTown` → `Area1_Blockout/ShortMeasure`): two joined houses of two storeys on
> the fort road, with a cellar. A script-built Blender model wrapped in a generated prefab, in pieces the user can move, plus a
> place command for the terrain hole, the doors, a spot and the restricted areas. Look, artworks and build brief:
> `Art/Environment/Camp/SHORT_MEASURE_CONCEPTS.md`; wood rules: `Art/Environment/Camp/CLAUDE.md`. Spec: `spec-area-1-short-measure`.

---

## Pipeline

`ShortMeasure.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 0 | `Tools/World/Capture Short Measure Ground` (only after a terrain change under the plot; see Known limits first) | `Source~/short_measure_ground.json` |
| 1 | `Art/Environment/Camp/models/short measure/Source~/build_short_measure.py` in Blender (`blender -b -P`, a few seconds) | `ShortMeasure.fbx`, `ShortMeasure.json` (parts file), `Source~/ShortMeasure.blend` |
| 2 | `Tools/World/Build Short Measure Prefab` (`Editor/World/ShortMeasureBuilder`) | `ShortMeasure.prefab` |
| 3 | `Tools/World/Build Area 1 Sites` (only when the instance is missing: a rebuilt prefab updates the one in the scene) | the root `ShortMeasure` |
| 4 | `Tools/World/Place Area 1 Short Measure` | the terrain hole and the hand-owned objects below |
| 5 | `Capture Area 1 Terrain Sculpt` when step 4 moved ground, rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save (`Editor/World/CLAUDE.md` → Run order) | |

- The script is the only source of sizes and of each piece's first pose. The origin is the layout's `short-measure`
  (−19.5, −21.25) on world y 0, no turn; the ground floor is at y 0.85, the upper floor at 4.05, the cellar's at −1.7.
- Sites seats the prefab only while `short-measure` is where the model was built; otherwise, or without the prefab, the model,
  the parts file or a material, it logs an error naming what is missing
  and builds a graybox (`Area1Garrison.BuildShortMeasure`): one open floor, no upper storey, cellar or guards' corner. The hatch's
  hole, the four doors and the two areas then stay behind: the error says what to switch off.
- **The garrison's ring depends on it:** the tavern's south and west walls close the quarter where its alehouse and grain store
  stood. Its two log walls `Wall_Alley_E` and `Wall_Tower` end on the tavern's corners.
- Own model slots (`Sm_*`) are in `ShortMeasureBuilder.Slots`; jugs and crocks take `M_Camp_Clay`.

## Pieces and contract

30 pieces under `ShortMeasure/Pieces`, 69,450 triangles (cap 85,000, set by the user):

- `House`: both houses with floors, roofs, gallery, stairs, bar, hearths, hood, balcony and lean-tos. `Cellar`: sits in the
  terrain hole, with the stair from the cask room and the ladder under the hatch. **Neither may be moved,**
  turned or scaled: the place command refuses, and a Sites run puts them back with a warning.
- **Rooms:** the tables, `Settle`, `HearthStools`, the kitchen's (`KitchenOven`, `KitchenTable`…), `StoreShelf`, `Room_1`–`3`, `KeeperRoom`: most are
  empties here, their furniture stands under `Camp/ShortMeasure/Interior` (`Editor/World/CLAUDE.md` → Interiors).
- **Alley:** `WashTub`, `AlleyCasks`, `Firewood`.

- **The middle of the common room stays empty** (6.3 m from the bar to the window table, 3.9 m from the gallery's posts to
  `Table_Stair`; a test checks it): a brawl's crowd rings it.
- **Room 2's yard window is no way out** (spec-short-measure-yard-window, the user's choice): sill 0.95 m over the floor,
  opening 0.9 × 0.75 m, lower than a crouched player. It used to go down to the floor, onto the lean-to, and read as a door.
- Doorways 2.1 × 1 m or more, steps under 0.3 m. Street door, guards' door, yard door and kitchen door are modelled standing open.
- **Lights:** lanterns and candles (one in each guest room, the dormitory, the keeper's room, the kitchen, the store and the cask room) are `ClockNightLight` (`Lights`; a light may sit in another piece, column `piece`), the two hearths `ClockHearth` (`Hearths`):
  09:00–23:54; the kitchen's fire is the bread oven's, a cooking station. Each hearth has a coal glow (`Glow`, `Blockout_FireGlow`); flames and chimney smoke come from `FireEffectBuilder`.
- **The hatch ladder** wears `LadderSkin_HutWood`; the model's own rungs are hidden behind it. Keep the shaft's mouth in the cellar clear
  (1.2 m, tested): stores there cut its floor off, the bake drops it (under 2 m²), and NPCs lose the ladder.
- Tests: `Tests/EditMode/ShortMeasurePrefabTests` check the layout as the script wrote it, not hand-moved pieces.

**The place command** settles hand-owned objects. It checks everything first, never saves, never bakes:

| What | Notes |
|------|-------|
| Terrain holes over the cellar | 44 cells; the corners inside are sunk 0.5 m under the cellar's floor, or the terrain shows in it. Needs the sculpt capture after |
| `Camp/ShortMeasure/Door_Keeper`, `Door_Room1`–`3` | `Poor small door`, unlocked, save ids `area1-short-measure-door-…` |
| `Camp/ShortMeasure/Interior`, `Camp/ShortMeasure/Chests` | the goods and six chests of the parts file |
| `NpcRoutineSpots/Spot_RacketGuard_Night` (Zoller) | On the road side of the old house (−10, −28.3) |
| `Outskirts/SouthWestCamp/SM_FoodStorage_01a` | The user's food rack, 1.7 m into the yard, once |
| `RestrictedAreas/RA_ShortMeasure` | The house's own rooms: kitchen, ration store, cask room, cellar, keeper's room |
| `RestrictedAreas/RA_ShortMeasureGuards` | The guards' corner, legal while `FactionMemberFact_Company` holds |

The two areas are built only when missing; `Tools/World/Reset Short Measure Restricted Areas` rebuilds them and touches nothing
else. Common room, gallery, stair, guest rooms, dormitory, balcony and alley are free to all.

## Moving a piece by hand

Move or turn the piece itself under `ShortMeasure/Pieces` (never a child, never `House` or `Cellar`), then:

1. `Tools/World/Area 1 Hand Edits`: Scan, tick the `ShortMeasure/Pieces/…` rows, Save. Sites owns the root, so a move that is
   not saved there is undone by the next Sites run.
2. Rebake the NavMesh and save the scene.
3. For the alley pieces, the ground: capture its hand edits, paint, scatter, save, place the decals, save. Worn lines, wet spots
   and decal routes (`short-measure-*` in `camp-ground.json`) are world points and don't follow.

Small pieces can be deleted. Own props go under `Camp/ShortMeasure`, never inside the root. Restricted areas follow nothing.

## Known limits

- **Capturing the ground again reads the sunk corners** inside the cellar's hole: the script must not take a height there.
- **Sites has not been run on the live scene with this prefab** (see the garrison's file): the roots were seated one by one.
- **Beds are real; only the keeper has one** (Gaspard Bonnet, `Data/NPCs/Innkeeper/`). Paid rooms are a later spec. The casks and the store hold no loot.
- Rooms behind the four doors and the hatch ladder were checked by NavMesh path in Play, not walked by the player.
- NavMesh paths cut the foot of the service stair's rail and the low end of the cellar stair close: a test capsule snagged
  there, and passed when it kept to the middle.
- After a change of `HOLES` in the script, the old hole stays open and its ground sunk: close and raise it by hand, then capture the sculpt.
- From the road an outsider reaches the garrison's yard through the common room and the guards' corner. Meant: that is the
  Company's own door, and both grounds behind it are restricted.
- Night outside is darker than the artwork M7.
