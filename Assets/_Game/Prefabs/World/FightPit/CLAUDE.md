# CLAUDE.md — Assets/_Game/Prefabs/World/FightPit

> The Area 1 fight pit and the spots round it (`StartingTown` → `Area1_Blockout/FightPit/Ring`): the lined ring under
> the gang boss's box, its gateway, the fighters' corner, the betting table, the log seats, the crowd's fire, the washing
> place and the lookout. A script-built Blender model wrapped in a generated prefab, in pieces the user can move. Look
> and build brief: `Art/Environment/Camp/FIGHT_PIT_CONCEPTS.md`; wood rules: `Art/Environment/Camp/CLAUDE.md`. Spec:
> `spec-area-1-fight-pit-lakeside`.

---

## Pipeline

`FightPit.prefab` is **generated**: never edit it by hand. Its scene instance is moved piece by piece (below).

| Step | What | Writes |
|------|------|--------|
| 1 | `Tools/World/Dig Area 1 Fight Pit` (once; a rerun lowers again any ground raised by hand inside the pit), then `Capture Area 1 Terrain Sculpt` | the live terrain, `terrain-sculpt.bin` |
| 2 | `Tools/World/Capture Fight Pit Ground` (again after any sculpting there) | `models/fight pit/Source~/fight_pit_ground.json` (x 40..75, z 14..48, 0.5 m step) |
| 3 | `Art/Environment/Camp/models/fight pit/Source~/build_fight_pit.py` in Blender (`blender -b -P`) | `FightPit.fbx`, `FightPit.json` (parts file), `Source~/FightPit.blend` |
| 4 | `Tools/World/Build Fight Pit Prefab` (`Editor/World/FightPitBuilder`) | `FightPit.prefab` |
| 5 | `Tools/World/Place Area 1 Fight Pit` | removes the graybox it replaces, adds the instance `Ring` when there is none, and the empty `Camp/FightPit` for the user's own props |
| 6 | Rebake the NavMesh, save, then the ground: paint → scatter → save → decals → save (`Editor/World/CLAUDE.md` → Run order) | |

- The script loads the warehouse's as a library and is the only source of sizes and of each piece's first pose. The
  builder shares the piece code of `GuardPostBuilder` (`TryReadPieces`, `BuildPiece`).
- `Centre` and `FLOOR_Y` of `FightPitBuilder` are also in the script (`CENTRE`, `FLOOR`): change both.

## Pieces and contract

Root at world (52.5, 0, 24), no turn: y is the world's. 31 pieces under `Ring/Pieces`, 39,596 triangles (budget
45,000): `Lining_E`, `Lining_W`, `Gateway`, `GateLeaf`, `Wing_W`, `Wing_E`, `FireBasket_W`, `FireBasket_E`, `LeanTo`,
`FightersBench`, `BandageTable`, `ClubRail`, `WaterButt`, `BettingTable`, `BettingCask`, `CrowdFire`, `FireLog_W`,
`FireLog_S`, `FireBench`, `FireCask`, `LogSeat_1..5`, `Stump`, `WashSteps`, `WashPlace`, `RagLine`, `LookoutBench`,
`LookoutFence`.

- **The floor stays clear:** nothing stands within 5.5 m of (52.5, 24), y −0.83.
- **Lining:** 1.2 m, just under the player's jump (1.27 m), so the player can climb out; NPCs use the gateway (2.4 m
  clear between its posts, north side). A flat ledge runs behind it. It stops at the south rocks.
- **Washing steps:** every rise under 0.3 m, from the bank down to the gravel shelf (y −1.5).
- **Lights:** `FireBasket_W`, `FireBasket_E`, `CrowdFire` (flames shown at night only) and the lantern of
  `BettingTable`, all on `ClockNightLight`. The pit's floor itself has no light.
- **Moving a piece:** move, turn or switch off the piece itself, not a child; then rebake and save. The root is
  hand-owned, so no tool run puts it back and no Hand Edits row is needed. A rerun of the place command touches
  nothing once `Ring` stands. Litter and grass follow on the next ground run
  (the clutter anchors name piece paths); worn lines and decal routes are world points in `camp-ground.json`.
- **Rebuild the prefab with StartingTown open.** Saving a prefab again drops scene overrides on objects that share a name
  (every piece has a `Props`), so `Build` notes the hand poses of the scene instance and puts them back (`HandEdits`,
  `Restore`); save the scene afterwards. With the scene closed those poses are lost.
- **Move the piece, never its `Props`:** the colliders stay behind and become an invisible obstacle.
- **No invisible walls:** every collider follows what is visible (one box per bay on a sloping hurdle, the tally board's
  planks and posts apart); `EveryCollider_StandsBehindSomethingVisible` checks it.
- `Lining_E`, `Lining_W`, `WashSteps` are fitted to the ground where they stand: moved, they float or sink.
- Public ground: no restricted area. It ends at the boss's compound (`RA_BossCompound`).
- Tests: `Tests/EditMode/FightPitPrefabTests` check the layout as the script wrote it, not hand-moved pieces.

## Known limits

- The user sculpted the east bank after the build and lowered the five log seats and the stump onto it. The ground capture
  is older: a new capture and model run would change those pieces' first poses under the saved hand poses.
- The rock face south of the pit is no part of this prefab: `pit-cliff` in `palisade-foot.json` (`Editor/World/CLAUDE.md` → Palisade feet).
- The boss's garden can be climbed into from the pit's bank by holding jump: its invisible walls are gone for good (no
  invisible walls in the game). Everyone who climbs in lands inside `RA_BossCompound`, so trespass still works there.
- A stone under the foot of the boss stand's north post (45.7, 26.8) is part of `Lining_W`: the dig took the bank
  from under that post. Moving the lining bares it.
- Arena fights run here since spec-arena-fights-4-one-fight: `Area1_Blockout/FightPit/Arena` (`ArenaMatch`, ring centre, wait
  spot `Spot_Arena_Wait`), Florian at the betting table / outside the gateway, Nando at the fighters' corner
  (`Scripts/World/Arena/CLAUDE.md`). Jean, the Arena Fighter and trainer, stands in front of `FightersBench` by day
  (`Spot_Jean_Bench`) and by `CrowdFire` at night (`Spot_Jean_Night`). Gregor waits at the fighters' corner (`Spot_Gorm_FightersCorner`) and Cesare by the betting table
  19–23 (spec-arena-fights-6-full-ladder). Since playtest 2026-12-18: Florian spends the day by `CrowdFire` (`Spot_Silas_Fire`) and
  Cesare the evening on the boss's box above the pit (`Spot_Cassius_Stand`, 45.3, 3.3, 26.4). No bets yet.
- The crowd (spec-arena-fights-7-crowd) stands at `Arena/CrowdSpots/Spot_Crowd_1..7` on the rim, facing the ring centre,
  one per spectator of `ArenaCrowd_Area1` in order: 1–3 on the east bank (56.8, 31.4) → (61.4, 27.3), 4 (Cesare) on the boss's box
  where he spends his evenings, 5–7 on the west bank
  north of the boss stand (46–47.7, 27.8–31.3). Each is on the NavMesh, reachable from the gateway and sees the ring centre
  at head height over the lining. Moving the lining or the props means checking that again; the evening spots of the
  three camp workers are round `CrowdFire` (`NpcRoutineSpots/Spot_CampWorker_<Key>_Evening`).
