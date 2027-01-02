# CLAUDE.md — Assets/_Game/Prefabs/World/PassRuins

> Loaded when Claude accesses files in this folder. The generated ruins across the gorge of the mountain pass west of Area 1 (`spec-area-1-pass-ruins`): an ancient front in the cliff,
> gripped by three old beeches, five plain rooms behind it, and the cliff itself from the ruins to past the broken ledge. Look, verdicts, as built: `Art/Environment/Pass/RUINS_CONCEPTS.md`.
> The way in (rock arch, broken ledge) is in `MountainPass` (`../MountainPass/CLAUDE.md`). **The rooms are plain on purpose: the user designs them.**

## Pipeline

| Step | What | Writes |
|------|------|--------|
| `Art/Environment/Pass/models/pass ruins/Source~/build_pass_ruins.py` (`blender -b --factory-startup -P`) | Every piece, the only source of sizes. Reads `pass-ground.bin`; masonry and rock from the pass's own script, volumes from `ruin_volumes.py` | `PassRuins.fbx`, `PassRuins.json`, `Source~/PassRuins.blend` |
| `Source~/check_pass_ruins.py` (`-- walks`, `climb`, `rooms`, `outside`: run the four at the same time) | Walks a body, looks for holes and for ways out | nothing: PASS / FAIL, exit 1 |
| `Source~/view_pass_ruins.py` (`-- FOLDER [view]`, or `name=eye,target,lens`) | Renders on the planned ground | the renders |
| `Source~/make_ruins_textures.py` | `T_Ruins_Bark` | `Pass/Textures/` |
| `Tools/World/Build Pass Ruins Prefab` (`PassRuinsBuilder`) | The prefab, far copies, plants, the rooms' daylight | `PassRuins.prefab` (this folder) |
| `Tools/World/Place Pass Ruins` | The scene root `PassRuins` when it is missing; the chest on its spot | the scene |
| Bake `Terrain_StartingArea` alone → `Place Pass Opening` (the goblins) → save | | |

- **After a change to the rooms or the ways**, run `Build Mountain Pass Ground` too: it keeps the grass off the floors and the trees out of the rock, both read from the parts file (`PassRuinsBuilder.TryGround`).
- Tests: `PassRuinsPrefabTests`. They check the layout as the script builds it, not a hand-moved one.

## Frame and contract

- Root and pieces unturned, root at the world's origin. Floor y 60, no terrain hole: the shelf `pass-ruins` of `pass.json` is the ground, the cliff is a modelled roof over it.
- **Rooms** (`rooms` in the parts file: x, x, z, z, ceiling): `Hall`, `WestRoom`, `Corridor`, `WindowRoom`, `GorgeRoom`. `doorways` (1.8 × 2.5 m or more), `windows` (bars and roots: nobody fits through),
  `spots` (`Den`, `Chest`, `Terrace`, read by `PassOpeningPlacer`), `ways` (walked by the check), `rock` (where the cliff hides the ground).
- **Back door** of the hall (x −673, z 57): blocked by rubble. The user's deeper interior can start there, with a terrain hole from there on.
- `Solid` is each piece's body, no renderer. `Rock`, `Roots`, `Trim`, `Ceiling`, `Rubble` are Not Walkable; `…Far` copies are ignored by a bake.
- **The ledge beech's roots have no body** beyond its foot: laid down the rock they were a ladder. The rock under them stops the player.
- No lamp and no fire. `Daylight/<room>`: the camp interiors' components, weak light by the door, the crack and the windows, off at night.

## Nobody climbs out

The arch and the broken ledge are meant to be the only way. What keeps it so, all of it seen:

- The cliff behind the ledge is **sheer up to `WALL`** (y 68.3: over the rib's crest of 65.6 and a jump). Gullies and benches hang above it. The west end falls away as a slanting buttress.
- A **mat of roots over the hall's crack**: gaps under 0.6 m.
- **The model's check does not prove it.** Its 0.25 m grid called the rock closed while the player got up three ways. After any change to the cliff, the roots or the crack, search in Play with the player's own
  `SlopeSlide` and jump, from the terrace, the hall and the arch's foot (`Editor/World/CLAUDE.md` → Mountain pass → *Check a climb*). On 2027-01-02 nothing got over y 65.5.

## Moving pieces by hand

`Block_*`, `BackDoorRubble`, `Upper_*` and everything under `Plants` can be moved, turned or switched off in the scene; a prefab build puts those edits back. A block near the brink or the cliff's foot can become a
step: search again. Cliff, front, rooms, beeches and hall roots fit each other and the ground: don't move them. The chest moved by hand goes back to its spot with `Place Pass Ruins`.

## Known limits

- **The ledge's rib can be walked round the gaps** (older than these ruins, and the same without them): from the arch's foot over the crest at y 62.5 to 65, a few hops lead past the missing stones, both ways.
  `LedgeFace` belongs to `MountainPass`.
- A save made in the old den (z 46..54) loads under the risen ground; a goblin killed there leaves its body in the mountain (`deferred-work.md`).
- Budget: 75,000 triangles close up (71,446 used), 60 trees and shrubs (57 and the three beeches).
