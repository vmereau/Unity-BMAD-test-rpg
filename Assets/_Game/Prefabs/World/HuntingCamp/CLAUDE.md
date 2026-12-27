# CLAUDE.md — Assets/_Game/Prefabs/World/HuntingCamp

> The Company hunting camp in the Old Beeches (`StartingTown` → `Area1_Blockout/HuntingCamp`, about (32, 222)): one script-built
> Blender model in one generated prefab, in pieces the user can move. Spec: `spec-company-hunting-camp`. Its two quests:
> `docs/World/Quests/SnareLine.md`, `ShoreRats.md`. Wood rules: `Art/Environment/Camp/CLAUDE.md`.

---

## Pipeline

Same code as the farm (`FarmBuilder.Site`): never edit the prefab by hand.

| Step | What |
|------|------|
| 0 | `Tools/World/Capture Hunting Camp Ground` (only after a terrain change under the camp) → `Source~/hunting_camp_ground.json` |
| 1 | `Art/Environment/Camp/models/hunting camp/Source~/build_hunting_camp.py` in Blender (`blender -b --factory-startup -P`) |
| 2 | `Tools/World/Build Hunting Camp Prefab` (`Editor/World/HuntingCampBuilder`) |
| 3 | `Tools/World/Place Hunting Camp`: the instance if missing, then the three beds, the three log seats and Esteban's day |
| 4 | Rebake the NavMesh, **run step 3 again** (the beds' approaches need it), then `Tools/NPCs/3. Settle Camp Cast`; save |

`Tools/World/Build Area 1 Sites` seats it, or builds the graybox when its plot moved.

## Pieces and contract

- `Lodge`, `Fire`, `MeatPole`, `SkinningTable`, `ChoppingBlock`, `SaltBarrel`, `SmokeRack`, `HideFrame_0`–`2`, `ArrowBench`, `SpareSnares`, `Woodpile`,
  `Sledge`.
- Beds and seats belong to the scene (`/Camp/HuntingCamp`: `HunterBed_0`–`2`, `FireSeat_0`–`2`). They stand on the marks of the lodge and the fire
  **as those stand in the scene**: after moving either by hand, run Place again.
- The men's work spots are **not** tied to the pieces: Esteban's are under `/Quests/WorkSiteManagers`, his men's in `CampCast.cs`.
- Lights: `CampFire`, `SmokeFire`, `LodgeLantern`, all at night only.
- Everything stays low: sightline S8 (camp → watchtower) crosses it.
- The six snares of the quest are not part of the camp: `/Quests/SnareLine` (`Scenes/STARTING_TOWN.md`).

## Known limits

- The hanging deer and hares are still models: they don't sway, and nobody can take them.
- No restricted area: the camp is open to anybody, and its beds have owners only through the routines.
