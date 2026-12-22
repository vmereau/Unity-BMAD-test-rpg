---
title: 'Wolf den interior: a crouch-only burrow holding the farmhand and his loot'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: 'bfd71ce053984bc9f5749a97b36660a90143699d'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Player/PLAYER_STATES.md'
  - '{project-root}/Assets/_Game/Scripts/Player/CAMERA.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The wolf den is a black sheet under a rock slab: nothing to enter. The farmhand's body, its quest event and the area's reward sit in the open meadow. Crouching also only changes the pose and speed: the player's collision stays 1.7 m tall, so no low place can be crouch-only.

**Approach:** Build a burrow behind the den's mouth: a low passage the player must crouch through, then a small chamber. Move the body and its quest trigger into the chamber, and add loot on the body and on the ground. Crouching now shrinks the player's collision, everywhere in the game.

## Boundaries & Constraints

**Always:**
- **Space:** floor level at y 5.0. Passage about 1.4 m clear and 1.6 m wide, 3–4 m long, going east under the slab; chamber about 5 × 4.5 m and 2.2 m high under the hill, where the player can stand and fight.
- **Look:** packed earth and rock, torn roots through the roof, a flattened straw nest, old bones. No blood. From outside the mouth still reads as a black hole; inside it is dark, so a torch matters.
- **Crouch:** collision about 1.2 m tall while sneaking. Under a low roof the player can't stand, sprint, jump or dodge; anything else that ends the sneak puts them back in it. Standing size and behaviour in the open are unchanged.
- **Wolves follow the player in:** through the passage, into the chamber, biting there as outside, and back to the shelf to rest once the fight is over. Humans and other creatures never path into the den. Wolf stats, senses and loot stay.
- **Camera** stays inside the burrow: never in the rock, never below the floor.
- **Body:** same model, in the chamber. "Search" opens a take-only window: 14 gold, Clay Pipe, Bone Dice, Bread.
- **On the ground:** Torch at the chamber's entrance, 6 gold, Tin Mug, Whittled Figure. All unowned and saved.
- **Quest:** `WorldFact_WolfMeadow_FarmhandFound` keeps its asset and key and is set only inside the chamber. The journal note and the player's line to Pell say the body is in the den. The calf, its trigger, both wolves, the pack and the trail stay.
- `build_wolf_meadow.py` stays the only source of sizes and first poses. Loot, container and trigger are hand-owned.
- The terrain hole is data in `wilds.json`, cut by both the terrain run and a small live command, hidden from every side.

**Ask First:** a full terrain run; more than 6,000 triangles for the interior (meadow budget goes 60,000 → 66,000); recording voice lines; any paid generation.

**Never:** invisible walls; new items; a renamed fact; committing the seven files that were already modified (font asset, glossary people).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Standing at the mouth | Walks east | Stopped by the slab's low edge | N/A |
| Sneaking at the mouth | Walks east | Reaches the chamber | N/A |
| Crouch, sprint, jump or dodge under a low roof | Key pressed | Nothing: stays sneaking | N/A |
| Hit under a low roof | Stagger ends | Sneaking again, not stuck | N/A |
| Load in the passage | Saved while sneaking there | Loads crouched, not pushed out | N/A |
| Wolves chasing, player goes in | Player in passage or chamber | Both wolves follow and attack; none stands in the rock or through the roof | N/A |
| Player leaves or dies inside | Fight over, wolves in the den | They walk back out to their resting places | N/A |
| Human NPC chasing, player goes in | Player in the den | Stays outside, no errors | N/A |
| Wolf killed inside | Search it | Body lies on the floor, loot reachable | N/A |
| Player on the hill above | Over the chamber | Fact not set | N/A |
| Save made before this change, body already found | Load | Fact and note kept; loot available | N/A |
| Sites run again | Same data | Same den, no duplicates, loot untouched | N/A |
| Hole block malformed | Bad number | No hole cut | One warning naming the field |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Player/PlayerSneak.cs`, `PlayerStateManager.cs` -- sneak toggle; every exit goes through `SetSneaking(false)` or `ExitSneakToSprint`; `CanJump` / `CanDodge` gates
- `Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs` -- `Restore` clears sneak, `Teleport` moves the body
- `Assets/_Game/Scripts/Player/CameraController.cs`, `CameraRigMath.cs` -- ceiling cap probes up from `CameraTarget`, fixed at 1.6 m: inside the rock in a 1.4 m passage
- `Assets/_Game/Prefabs/Player/Player.prefab` -- controller height 1.7, radius 0.3, centre 0.9, skin 0.08
- `Assets/_Game/Art/Environment/Wilds/models/wolf meadow/Source~/build_wolf_meadow.py` -- `den_dark()` is the black sheet; `layout()` holds poses
- `Assets/_Game/Editor/World/Area1WolfMeadow.cs`, `WolfMeadowParts.cs` -- builds `Wilds/WolfMeadow/Pieces`
- `docs/World/Areas/area-001/wilds.json`, `Area1WoodRules.cs`, `Area1TerrainBuilder.cs:320` -- `den` block and hole cutting
- `Assets/_Game/Scenes/StartingTown.unity` -- `Quests/WolvesAtTheFarm`, `Camp/TradeGoods/Lying`
- `ProjectSettings/NavMeshAreas.asset`, `Prefabs/Entities/` -- one agent type (1.8 m tall); areas 3–13 taken; every entity shares the area mask −16377
- `Assets/_Game/Data/Quests/WolvesAtTheFarm/Quest_WolvesAtTheFarm.asset`, `Data/NPCs/FarmReeve/Dialogues/Farmhand/Start_FarmReeve_Farmhand.asset` -- the two texts

## Tasks & Acceptance

**Execution:**
- [x] `PlayerCrouchBody.cs` (new, with pure rules), `PlayerSneak.cs`, `PlayerStateManager.cs`, `PlayerSaveAdapter.cs`, `Player.prefab` -- short capsule while sneaking, headroom probe, blocked exits, forced sneak
- [x] `CameraController.cs`, `CameraRigMath.cs` -- lower the pivot only as far as a low roof requires
- [x] `build_wolf_meadow.py`, FBX, `WolfMeadow.json` -- `DenDark` replaced by the burrow shell, nest and bones; `Body` posed in the chamber
- [x] `wilds.json`, `Area1WoodRules.cs`, `Area1TerrainBuilder.cs`, `Area1WolfMeadow.cs` -- hole data, cut in the terrain run and by `Tools/World/Place Area 1 Wolf Den`
- [x] `NavMeshAreas.asset`, entity prefabs, `Area1WolfMeadow.cs` -- new `Burrow` area, open to wolves only; the place command bakes the den's own small NavMesh (1.2 m tall) and links it to the shelf at the mouth
- [x] `StartingTown.unity` -- main NavMesh rebaked once, pieces rebuilt, hole cut, trigger moved and sized to the chamber, body container, four pickups, save ids
- [x] quest and dialogue assets, `docs/World/Quests/WolvesAtTheFarm.md` -- the two texts, the story beat, the trigger table
- [x] `WolfMeadowTests.cs`, `Area1WildsRulesTests.cs`, new `PlayerCrouchBodyTests.cs`, `CameraRigMathTests.cs` -- matrix rows, budget, body and trigger inside the chamber
- [x] `STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, `PLAYER_STATES.md`, `CAMERA.md`, `WOLF_MEADOW_CONCEPTS.md` -- as built

**Acceptance Criteria:**
- Given the quest has started, when the player crouches into the chamber, then the journal note appears once and Pell's farmhand topic opens.
- Given a player in the passage or chamber, when they turn a full circle looking up and down, then no view shows sky, the terrain's underside or a gap.
- Given both wolves chasing, when the player waits in the chamber, then both reach the player within 10 seconds and the fight can be won or lost there.
- Given the game's other low spots, when a sneaking player walks the camp's generated buildings, then no locked or restricted room opens to them.

## Spec Change Log

- **2026-12-22, the mouth (user, after the build):** "make the den entrance more natural and seamlessly adapt to the rock formation". The flat earth wall with its regular arch is replaced by one lumpy skin from the boulders and the slab's underside to the passage, two leaning stones, roots on the earth, and a shader (`Game/DenEarth`) that fades daylight and haze with the depth. KEEP: passage at least 1.45 m high and 1.7 m wide, standing player blocked, wolves follow in, 66,000 triangles.
- **2026-12-22, review (three reviewers, patched):** the roof probe gets thinner when it starts against a wall (one mesh holds walls and roof); standing asks for 2 cm of room, not the skin width; no low camera or forced sneak while swimming; the camera pivot is restored on disable; the place command refuses in Play mode, checks the baked way in and cuts the hole last; bones in the den lost their sky light; tests for the hole's cover, the terrain run's cut and the roof probe.
- **Not in the original map:** `DodgeController` (own gate list, the dodge key rolled out of the passage), `WorldFactTrigger` (idle while a save loads: facts come back before the player is moved), `Area1WolfDen.cs` (the place command).
- **Low places in the camp (acceptance):** a crouched body was swept over 21 restricted areas and 6 locked doors: none opens; only patches under about 1 m² beside walls become reachable.

## Design Notes

The slab spans x 83.5–91.7 and covers the hole (about x 89–91), where the hill's surface crosses the passage. East of x 91 the ground is already over 8 m high, so the chamber needs no hole.

A wolf stands 1.13 m tall with a 1.2 m agent, so it fits the passage, but the project's only NavMesh is baked for 1.8 m. The den therefore gets its own data, built from the same agent type with a 1.2 m height, plus a link at the mouth. The shell is not walkable in the main bake; that bake must be redone because today's leaves a stray patch at (88.9, −130.5), inside the new passage.

## Verification

**Commands:**
- `run_tests` EditMode -- all green, no `error CS` in the console
- `quest_report WolvesAtTheFarm` -- no new issue

**Manual checks (Play):**
- Walk in and out crouched, try each blocked key, take a hit, save and load in the passage and the chamber
- Fight both wolves in the passage and in the chamber; leave, die and reload mid-fight; lead a human NPC to the mouth
- Captures from the shelf, passage and chamber, by day, at 23:00 and with a torch

## Suggested Review Order

**Crouching makes the player low**

- The capsule shrinks while sneaking and stays low under a roof
  [`PlayerCrouchBody.cs:60`](../../Assets/_Game/Scripts/Player/PlayerCrouchBody.cs#L60)

- Pure step rule: shrink, grow, or crouch again after a stagger
  [`CrouchRules.cs:17`](../../Assets/_Game/Scripts/Player/CrouchRules.cs#L17)

- Roof probe thins itself when it starts against a wall
  [`PlayerCrouchBody.cs:103`](../../Assets/_Game/Scripts/Player/PlayerCrouchBody.cs#L103)

- Jump and dodge closed under a low roof
  [`PlayerStateManager.cs:644`](../../Assets/_Game/Scripts/Player/PlayerStateManager.cs#L644)

- The dodge key has its own gate list
  [`DodgeController.cs:134`](../../Assets/_Game/Scripts/Combat/DodgeController.cs#L134)

- Camera pivot comes down with the roof
  [`CameraController.cs:311`](../../Assets/_Game/Scripts/Player/CameraController.cs#L311)

- A load fits the body before the controller is back
  [`PlayerSaveAdapter.cs:322`](../../Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs#L322)

**The den and its mouth**

- One earth skin from the boulders to the passage
  [`build_wolf_meadow.py:377`](../../Assets/_Game/Art/Environment/Wilds/models/wolf%20meadow/Source~/build_wolf_meadow.py#L377)

- Whole shell: funnel, passage, chamber, hump over the hole
  [`build_wolf_meadow.py:448`](../../Assets/_Game/Art/Environment/Wilds/models/wolf%20meadow/Source~/build_wolf_meadow.py#L448)

- Daylight and haze fade with depth, so no edge
  [`DenEarth.shader:91`](../../Assets/_Game/Shaders/DenEarth.shader#L91)

**Hole and wolves**

- Place command: bake, link, check the way in, cut last
  [`Area1WolfDen.cs:43`](../../Assets/_Game/Editor/World/Area1WolfDen.cs#L43)

- The same cells for the command and the terrain run
  [`Area1WoodRules.cs:674`](../../Assets/_Game/Editor/World/Area1WoodRules.cs#L674)

- Terrain run cuts them too
  [`Area1WildsRules.cs:681`](../../Assets/_Game/Editor/World/Area1WildsRules.cs#L681)

**Quest event**

- Fact triggers wait until a load has moved the player
  [`WorldFactTrigger.cs:136`](../../Assets/_Game/Scripts/World/WorldFactTrigger.cs#L136)

**Tests and data**

- Probe against one-mesh passages, crouched-only passage
  [`PlayerCrouchBodyTests.cs:95`](../../Assets/Tests/EditMode/PlayerCrouchBodyTests.cs#L95)

- Earth over the hole, floor along the passage, body in the chamber
  [`WolfMeadowTests.cs:321`](../../Assets/Tests/EditMode/WolfMeadowTests.cs#L321)

- The hole's range
  [`wilds.json:507`](../../docs/World/Areas/area-001/wilds.json#L507)
