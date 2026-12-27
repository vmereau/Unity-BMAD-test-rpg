# CLAUDE.md — Assets/_Game/Prefabs/World/Garrison

> The Area 1 garrison (`StartingTown` → `Area1_Blockout/Garrison`): the guards' closed quarter under the fort ramp. A
> script-built Blender model wrapped in a generated prefab, in pieces the user can move, plus a place command for the
> beds, chests, spots and restricted areas. The tavern that closes its north side is a prefab of its own
> (`Prefabs/World/ShortMeasure/CLAUDE.md`). Look, artworks and build brief: `Art/Environment/Camp/GARRISON_CONCEPTS.md`;
> wood rules: `Art/Environment/Camp/CLAUDE.md`. Spec: `spec-area-1-garrison`.

---

## Pipeline

`Garrison.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 0 | `Tools/World/Capture Garrison Ground` (only after a terrain change under the plot) | `Source~/garrison_ground.json` |
| 1 | `Art/Environment/Camp/models/garrison/Source~/build_garrison.py` in Blender (`blender -b -P`, a few seconds) | `Garrison.fbx`, `Garrison.json` (parts file), `Source~/Garrison.blend` |
| 2 | `Tools/World/Build Garrison Prefab` (`Editor/World/GarrisonBuilder`) | `Garrison.prefab` |
| 3 | `Tools/World/Build Area 1 Sites` (only when the instance is missing: a rebuilt prefab updates the one in the scene) | the root `Garrison`, in place of the graybox |
| 4 | `Tools/World/Place Area 1 Garrison` | the hand-owned objects below |
| 5 | Rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save (`Editor/World/CLAUDE.md` → Run order) | |

- The script is the only source of sizes and of each piece's first pose. It loads the forge and store's script as its
  library; the builder shares the piece code of `GuardPostBuilder` and the ladder code of `CampGatesBuilder`.
- The origin is the layout's `garrison-barracks` on world y 0, no turn. Sites seats the prefab only while
  `garrison-barracks` is where the model was built (`GarrisonBuilder.CanSeat`); otherwise, or
  without the prefab, the model, the parts file or a material, it logs an error naming what is missing and builds the
  graybox (`Area1Garrison`). `staff-house` and the other garrison features are not compared.
- The model's earth slot is `M_Camp_Charcoal`, its cloth slot `M_Camp_SackCloth`; its own slots (`Ga_*`) are in
  `GarrisonBuilder.Slots`. The banner takes `Blockout_CompanyFlag`.

## Pieces and contract

39 pieces under `Garrison/Pieces`, 59,104 triangles of model (cap 75,000, set by the user):

- **Buildings:** `Barracks` (with the stone armoury and the hearth), `StaffHouse` (pay office at the east end with its
  hatch, hall, ledger room at the west end, porch).
- **Gate and walls:** `Tower` (sergeant's room, ladder, deck, bell), `MainGate`, `MainGate_Leaf_N`, `MainGate_Leaf_S`,
  `SecondGate`, `SecondGate_Leaf`, `Wall_Front`, `Wall_Alley_W`, `Wall_Alley_E`, `Wall_Bank`, `Wall_Armoury`, `Wall_Tower`.
- **Yard:** `MessShelter`, `Grindstone`, `ArmsRack`, `Well`, `QueueRail`, `Pell_0`–`4`,
  `Butt_0`–`2`.

- **Furniture:** `BarracksTable`, `HearthPot`, `Armoury*`, `ClerksBed`, `Hall*`, `PayStool`, `LedgerStool`, `Sergeants*`: empties here, their furniture and seven
  chests stand under `Camp/Garrison` (`Editor/World/CLAUDE.md` → Interiors).

- **Closed by what stands there.** The backs of the buildings are the wall; six log walls close the gaps, and the tavern's
  south and west walls close the north side: without the `ShortMeasure` root the quarter is open. The ways in are the main gate, the
  second gate and the tavern's guards' corner. No lock anywhere.
- **Doorways** 2.1 × 1 m or more, steps under 0.3 m. **Measure a door step from the ground in front of it**, not from
  the yard's level: the ground falls toward the armoury, whose step sits 0.28 below the floor for that reason
  (`DoorSteps_AreLowEnoughToWalkUp_FromTheGroundInFrontOfThem`).
- **Lights:** the four candles (tower room, clerk, ledger room, armoury) and the lanterns are `ClockNightLight`, values in `GarrisonBuilder.Lights`, the staff house's hearth a `ClockHearth`; the barracks'
  fire is the hearth pot's, a cooking station (the prefab keeps its smoke); judge them
  in Play at 23:00 only.
- `Interior/HallSettle/Seat_Settle_0`: its `Seat_A` approach was moved in the scene, beside the settle; the usual one is against the hearth.
- **The tower's ladder** wears `LadderSkin_HutWood`; the model's own rungs are hidden behind it.
- Tests: `Tests/EditMode/GarrisonPrefabTests` check the layout as the script wrote it, not hand-moved pieces.

**The place command** settles hand-owned objects, reading the pieces as they stand:

| Follows | Objects |
|---------|---------|
| `Barracks` | The six beds (`BarnGuardBed`, `GateGuardBed`, `GuardBed_FarmWatch` / `_QuarryRoad` / `_SideEntrance` / `_NorthPost`) with their approach points, `GateGuardChest`, `GuardFootlocker_QuarryRoad`, the four things on the table |
| `Well` | `Camp/Garrison/Seat_Well_Bench`, `Spot_GateGuard_Yard`, `Spot_CompanyGuard_FarmWatch_Yard`, `Spot_CompanyGuard_QuarryRoad_Yard` |
| `Pell_0` | `Spot_CompanyGuard_NorthPost_Drill`, `Spot_CompanyGuard_NightPatrol_Drill` |
| `Tower` | `Spot_Garrison_Watchman` (deck), `Spot_Garrison_Sergeant` (room): the camp cast's Watchman (20–06) and Sergeant |

`RestrictedAreas/RA_Garrison` (yard, barracks, staff house, tower; the Company's at all hours, legal while
`FactionMemberFact_Company` holds), `RA_GarrisonStores` (armoury; never legal) and `RA_GarrisonLedgerRoom` (legal once Brossard
sent his runner there: `DialogueFact_Warden_BookErrand_Given`, `BetterWorkBetterFood`) are hand-owned: built
only when missing (a warning when a box no longer stands with its piece);
`Tools/World/Reset Garrison Restricted Areas` rebuilds the three and touches nothing else. The areas never overlap; boxes of one
area may. Every spot a man can stand on inside lies in one of them
(a test floods the yard to check it).
The alley with the pay hatch is free. When the tavern came, the box `StoreSteps` was removed and `SecondGate` narrowed to
x −33..−27.55, off the tavern's wall. The command also moved the user's barrel and crate
(`Outskirts/SouthWestCamp`) out of the front log wall, once. It checks everything first, never saves, never bakes.

## Moving a piece by hand

Move or turn the piece itself under `Garrison/Pieces` (never a child), then:

1. `Tools/World/Place Area 1 Garrison` when it was `Barracks`, `Tower`, `Well` or `Pell_0`: it also puts back
   the bench and the spots of the table above when they were moved on their own.
2. The restricted areas do not follow. The Reset command rebuilds them: the boxes of the rooms, the porch, the tower and
   the front wall round their pieces, but those of the open yard and the two gates at fixed points. After moving a gate or
   another log wall, move those boxes by hand.
3. `Tools/World/Area 1 Hand Edits`: Scan, tick the `Garrison/Pieces/…` rows, Save. Sites owns the root, so a move that
   is not saved there is undone by the next Sites run.
4. Rebake the NavMesh and save the scene.
5. The ground: capture its hand edits, paint, scatter, save, place the decals, save. Grass follows the walls; worn
   lines, spots and decal routes are world points in `camp-ground.json`.

What does not follow on its own: the log walls
between two buildings, a gate's leaves, and the hand-placed props of `Outskirts/SouthWestCamp` (fire, table, fences,
archery gear). Own props go under `Camp/Garrison`, never inside the root.

A small piece (a pell, a butt…) can be deleted: the commands go on without it. `Barracks`, `StaffHouse`
and `Tower` must stay, switched on.

## Known limits

- **Leave the old `Garrison/…` rows of `hand-edits.json`** (`StaffHouse`, `Well`, `Pell_*`, `Butt_*`): each
  Sites run warns that they match nothing, but the graybox fallback needs them to stand where the user moved it. `GrainStore` alone serves nothing any more: untick it.
- With the graybox fallback the six beds stand inside its bunk blocks (they came down to the floor).
- **Sites has not been run on the live scene with this prefab:** only the `Garrison` root was swapped, because a run
  would bring back `RampGate/FieldsGate/Pieces/Hurdle`, removed by hand and not saved as a hand edit.
- **The palisade behind the barracks can be jumped, from inside only** (accepted by the user, 2026-12-22). From the mess poles, the
  pells, the well, the arms rack, a door leaf or the tower deck a player reaches the barracks' roof (eave 3.5, ridge 5.8)
  and clears `outer-fence` panels 003-009 (tops 5.4-6.2). Moving props does not close it, the tower deck is a way too.
- The main gate is 3.1 m between its posts' middles, 2.76 m clear.
- The arms rack gives a jump out over the front log wall, from inside only.
- **Getting in at night** (sneaking, 23 h and 2 h, played 2026-12-23): by the alley gate to the ledger room, the armoury and Emil's chest, nobody notices. The Watchman
  on the tower cannot see the ground (deck and breastwork). By the main gate, Zoller (outside, from 21) catches a sneaking player in front of it. By day the Sergeant and
  `FortRoad` walk the yard. An outsider is caught only when a guard sees them.
- Guards path up a porch's open end that the player can't climb (0.47 m): both ends have a rail for that reason.
- The staff house's hearth burns from 6 to 21 (`FireEffectBuilder.Fires`), the barracks' chimney smokes at all hours.
