---
title: 'Area 1 dock guard post: concept pack, then the fenced guard yard (guardhouse, storage lean-to, cage, fire and mess, privy, sentry shelter)'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: '847a4dc4'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CANTEEN_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Cookhouse/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/DockGate/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/.claude/rules/meshy-mcp.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The dock guard post in the palisade corner by the compound gate is a graybox: a house on stilts astride the bank, a cage, a tally shed and loose shapes. It should read as the place where the dock guards sleep, eat and idle, closed off from the delivery road by a fence, and it should be off limits to the player.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-11-29, world coordinates, on the flat pad at y 2.5 between the compound fence's bank at x −39 and the palisade's bank, whose foot runs from (−33, 45) to (−25, 53)):
  - **Fence** along z 54.5 from the east bank (x −24.5) to the compound gate's south post, chest-high, wood, with a 1.6 m gateway at x −34.9..−33.3.
  - **Guardhouse** 6.5 × 3.8 m, back wall 0.4 m off the palisade bank, corners near (−31.7, 46.6), (−27.1, 51.2), (−29.8, 53.9), (−34.4, 49.3); door in the long front wall facing the yard; one room with two double bunks, a small hearth and a table.
  - **Storage lean-to** about 2.5 × 3 m on the house's north-east gable, replacing the tally shed: seized crates, sacks, a cask, a weapon rack.
  - **Cage** (the lockup) about 2 × 2 m near (−38, 48.5), closed scenery.
  - **Fire and mess** near (−36.8, 51): fire pit with spit and pot, log seats, a trestle table with benches.
  - **Privy** near (−35.5, 45), with the woodpile and chopping block.
  - **Sentry shelter** at the gateway, replacing the graybox lean-to `CompoundGate/GuardPost`.
  - Bell post, rain barrel, drying line; the banner pole is kept.
- Gameplay: `RestrictedAreas/RA_GuardPost` covers the whole fenced yard and the house, owner `Faction_Company`, all hours; the old child box `RA_Docks/RA Guard post` is removed. `SmugglersTunnel/DockGuardBed` and `DockGuardChest` move into the guardhouse and keep their ownership, save keys and take-fact. `NpcRoutineSpots/DockGuard_GuardPost` moves to just outside the gateway. The Dock Guard's routine and patrol still work.
- Build quality between the huts and the warehouse, in the same wood (`M_Camp_*` on kit textures, rules of `Camp/CLAUDE.md`). Kit materials are never edited; kit props are size- and triangle-checked. Night lights (yard fire, gateway lantern, hearth) use `ClockNightLight`.
- One Blender script is the only source of sizes (FBX and parts file beside it, `Source~` for the script and `.blend`), wrapped in a generated prefab. The ownership of `Area1_Blockout/GuardPost` by Sites and the tools' run order are unchanged; hand-owned objects are moved by a rerunnable place command.
- Doorways at least 2.1 m high and 1 m wide; steps under 0.3 m. The yard and the house are on the NavMesh. The delivery road and the compound gate's opening stay clear. No roof or prop gives a way over the palisade.
- Capture the terrain sculpt before the build phase (approved 2026-11-29).
- Two pauses: after the concept pack, and after the first build is captured by day and at 23:00 in Play.
- Rebake the NavMesh (`StartBakingSurfaces`, check for a `... 1.asset`), then save the scene.

**Ask First:** Any image or Meshy generation (cost and plan first). Moving another neighbour, lane, patrol waypoint or the compound gate's posts and leaves. Terrain changes outside the pad. More than 40,000 triangles for the whole post. Restricting anything outside the fence.

**Never:** Loot beyond the moved chest, locks or keys, a cage that opens, prisoners, new NPCs or routines, dialogue, quests (later specs). Other areas, the staging yard, the compound gate itself. `generate_image` / OpenRouter. Hand-placed art inside a tool-owned root. Editing `hand-edits.json` by hand.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Build and place, first run | Prefab and materials present | Graybox house, cage, tally shed, yard shapes and gate lean-to gone; guard post, dressing, restricted area placed; bed, chest and spot moved | N/A |
| Rerun | Post already built | Same poses, no duplicates, no new assets | N/A |
| Model, parts file or material missing | Any | Nothing changes, or Sites builds the graybox post | Error names what is missing |
| Player inside the fence or the house | Any hour, a Company guard sees it | Trespass warning | N/A |
| Player on the delivery road or at the gateway's outside | By day | No trespass | N/A |
| Player takes the key from `DockGuardChest` | In the house | `WorldFact_Smuggling_DockGuardKeyFound` set, as before | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1CampInterior.cs` -- `BuildGuardPost` (graybox house, `Lockup`, `TallyShed`, yard shapes), `BuildGate` → `BuildLeanTo("GuardPost", …)` (the compound gate's lean-to)
- `Assets/_Game/Editor/World/Area1SitesBuilder.cs` -- `GUARD_POST` root from the layout's `guard-post`; `NewRoot(parent, name, prefab)` as used for `DockGate`
- `Assets/_Game/Editor/World/DockGateBuilder.cs`, `CookhouseBuilder.cs` -- patterns: generated prefab placed by Sites; place command for hand-owned objects and a restricted area
- `Assets/_Game/Art/Environment/Camp/models/warehouse/Source~/build_warehouse.py` -- helper library (mesh, wood mapping, materials, export)
- `docs/World/Areas/area-001/layout.json` -- `guard-post` (−30.5, 48.5, 8 × 5, yaw −43), `walkway-guard-post`; `hand-edits.json` pins 25 `GuardPost/*` parts (stale after the build: untick in the window)
- Scene: `Area1_Blockout/GuardPost` (984 triangles), `CompoundGate/GuardPost` lean-to (−38.4..−35.2, 53.3..54.9), `SmugglersTunnel/DockGuardBed` (−36.8, 2.5, 53.9), `DockGuardChest` (−35.7, 2.5, 54.1), `NpcRoutineSpots/DockGuard_GuardPost` (−34.4, 2.5, 53.5), `NpcPatrolRoutes/DockGuard/WP_Docks_GuardPost_Gate` (−36.4, 57.2), `RestrictedAreas/RA_Docks/RA Guard post`
- Ground: flat y 2.5 on the pad and north to z 59 (x ≤ −30); palisade bank top y 5.5, palisade about 4 m above it

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `StartingTown.unity` (nothing saved) -- hide the graybox post and the gate lean-to, add temporary massing shapes for the plan, take six 1920 × 1080 captures under a temporary sun, reload unsaved -- inputs for the artworks
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Docks/Guard Post/refs/` -- `G1 from the delivery road`, `G2 yard through the gateway`, `G3 fire mess and cage`, `G4 guardhouse interior`, `G5 overview`, `G6 night from the road`, each checked by eye
- [x] `Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md` -- story, what the artworks should settle, template and one view paragraph per capture, build brief, verdict log; pointer from `Camp/CLAUDE.md` -- **pause for the user's artworks and verdict**

**Execution (phase 2, build; pipeline confirmed with the user after the verdicts):**
- [x] `Tools/World/Capture Area 1 Terrain Sculpt` -- record the hand-made pad
- [x] `Assets/_Game/Art/Environment/Camp/models/guard post/Source~/build_guard_post.py` -- house with interior, storage lean-to, cage, privy, fence and gateway, sentry shelter, fire pit, table; writes `GuardPost.fbx`, `GuardPost.json`, `GuardPost.blend`
- [x] `Assets/_Game/Editor/World/GuardPostBuilder.cs` -- `Tools/World/Build Guard Post Prefab` (colliders, walk surfaces, Not Walkable volumes, lights from the parts file → `Prefabs/World/GuardPost/GuardPost.prefab`) and `Tools/World/Place Area 1 Guard Post` (dressing, bed, chest, spot, `RA_GuardPost`, old box removed)
- [x] `Assets/_Game/Editor/World/Area1SitesBuilder.cs`, `Area1CampInterior.cs`, `layout.json` -- Sites places the prefab as the `GuardPost` root (graybox fallback kept); the compound gate no longer builds its lean-to
- [x] `Assets/Tests/EditMode/GuardPostPrefabTests.cs` -- doorway sizes from the parts file, walk surfaces, gateway clear, restricted box covers yard and house and stays south of the fence, lights carry `ClockNightLight`, malformed parts refused
- [ ] `StartingTown.unity` -- run the commands, rebake, captures from every G view by day and G6 at 23:00 in Play; **pause**; play test
- [ ] `Assets/_Game/Prefabs/World/GuardPost/CLAUDE.md`, `GUARD_POST_CONCEPTS.md` (*As built*), `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `Scenes/CLAUDE.md`, `Scripts/AI/NPC/CLAUDE.md`, root index, `deferred-work.md` -- pipeline, contract, moved objects, what was left

**Acceptance Criteria:**
- Given the concept pack, when the user opens `GUARD_POST_CONCEPTS.md`, then each of the six views has a capture, a ready-to-paste prompt and a save name, and the scene is unchanged on disk.
- Given the built post in Play by day, when the player walks the delivery road from the compound gate to the staging yard, then nothing blocks him and no trespass is raised.
- Given the Dock Guard in sight, when the player steps through the gateway, then he is warned at any hour.
- Given a full day in Play, when the clock passes 06:00, 21:00 and 02:00, then the Dock Guard reaches his spot at the gateway, his patrol and the basement meeting.
- Given the day captures beside the accepted artworks, then the fence, house and yard read as in them.

## Spec Change Log

- 2026-11-29, phase 1. Six captures (`G1`-`G6`) under `Guard Post/Refs/` (the folder already existed with a capital
  R), taken with temporary massing shapes, a temporary sun and the Dock Guard hidden (he stands in a T-pose in edit
  mode); the scene was reloaded unsaved and `git status` shows no scene change. The terrain was not touched.
- **Found on site, inside the frozen plan's "near":** the guardhouse stands 0.7 m further south-west than the
  agreed corners (centre (-31.25, 49.75), yaw -45), so that the store lean-to on its north-east gable stays south
  of the fence; the store is 2.8 x 1.9 m, not 2.5 x 3 m (3 m deep would cross the fence line). The fence's west
  part ends at x -38.2, where the compound gate's open south leaf takes over. The banner pole is the gateway's east
  post (the old pole stood where the store now is). The cage stands at (-37.6, 49.3): at (-38, 48.5) its corner
  was on the bank. Brief: `GUARD_POST_CONCEPTS.md` -> *Build brief*.
- **For phase 2:** `walkway-guard-post` (tool-owned, in the layout) crosses the yard and needs re-laying or
  dropping; 25 `GuardPost/*` rows of `hand-edits.json` will match nothing.

- 2026-11-29, artworks. Generated by the user with their own tool (no credits spent here). Verdict: "overall the
  feel is good with some minor discrepancies"; the open wall of G4 is ignored (four closed walls). On the build
  proposed from them: "agreed, drop the walkway. proceed" (`GUARD_POST_CONCEPTS.md` -> *Verdict log*).
- 2026-11-29, phase 2 (build). Pipeline: `build_guard_post.py` -> `GuardPost.fbx` + `GuardPost.json` ->
  `Tools/World/Build Guard Post Prefab` -> Sites places the prefab as the `GuardPost` root with its kit goods ->
  `Tools/World/Place Area 1 Guard Post` moves the hand-owned objects. 38,260 triangles (model 23,912, kit goods
  11,176, lantern 3,172), under the 40,000 line. Deviations and things found:
  - **Budget:** the first run was 62,300 (kit barrels 3,000 each, firewood stacks 6,000 each, a 6,500 sack): the
    barrels and the firewood are modelled in the script instead, the jug and one mug dropped.
  - **Hand edits:** `hand-edits.json` pins the old graybox `GuardPost` root; applied to the prefab it would move it
    back. Sites seats the generated root again after the edits (`GuardPostBuilder.Seat`). 27 rows (`GuardPost/*`,
    `CompoundGate/GuardPost`, `Walkways/walkway-guard-post*`) now warn that they match nothing on every run: to
    be unticked by the user in the Hand Edits window (the file is not edited by hand).
  - **Sites limits:** `GUARD_POST_MIN_WIDTH` / `_DEPTH` lowered to 6 / 3.5 for the 6.5 x 3.8 m layout; the layout's
    `guard-post` yaw is now the prefab's turn (45), not the old "front to the road" angle.
  - **Banner:** takes the camp flags' `Blockout_CompanyFlag` material, not an `M_Camp_*` one (as `CampCentre`'s flags).
  - **The Dock Guard himself** (scene root `DockGuard`) is moved with his spot, as the canteen command moves the cooks.
  - **Terrain capture:** run as approved; `terrain-sculpt.bin` came out byte-identical (the pad was already in it).
  - Day captures were taken in edit mode under a temporary sun; the night view at 23:00 in Play.
- **Open at the second pause:** play test (trespass, the Dock Guard's day, his night patrol and the 02:00 meeting),
  review, docs. From the road at night only the lantern reads strongly; the yard fire lights the fire corner and
  the hearth the room (values at the top of `GuardPostBuilder`, to be judged by the user).

- **Decided by the user at the second pause (2026-11-29):** the user flattened the pad further back (the bank's
  foot now runs on world x - z = -76, 1.4 m nearer the palisade) and asked for the hut and the privy moved back,
  the two logs taken away from the fire and the yard spaced more evenly. Done in the script: house centre
  (-30.25, 48.75); store 2.4 m deep; privy in the apex at (-34.8, 43.8); the trestle table in the east yard
  between the house and the fence (-31.6, 52.8); fire at (-37.0, 51.9) with three stump seats; one log as a bench
  under the window, the other by the chopping block; firewood along the west bank's foot; rain barrel at the front
  wall's north-east end; cage 0.3 m south. Layout files moved with it; the flatten is captured in
  `terrain-sculpt.bin`. 38,296 triangles; tests pass; rebaked; captures retaken (`built/`, plus `G7 top down`).
  The build brief in `GUARD_POST_CONCEPTS.md` still gives the first positions: *As built* will list the new ones.

- **Asked by the user (2026-11-29): the yard made editable by hand.** The yard elements are now 13 separate pieces
  under `GuardPost/Pieces` (Cage, Fire, Stump_0-2, LogBench, SawLog, MessTable, Privy, ChoppingBlock, Firewood_0-1,
  RainBarrel), each modelled round its own origin, with its mesh, colliders, Not Walkable volume, light and kit
  props as children (parts file version 2, `pieces`). A piece moved or switched off in the scene is kept through a
  Sites run by the Hand Edits window (its scan lists `GuardPost/Pieces/<name>`; no edit was saved to prove the
  round trip). The house, the store, the fence, the gateway, the sentry shelter and the drying line stay fixed. An
  empty hand-owned root `Camp/GuardPost` holds the user's own additions. 36,776 triangles; 9 guard post tests pass;
  rebaked and saved.

- **Asked by the user (2026-11-29): the rest made movable too.** The whole post is now 20 pieces under
  `GuardPost/Pieces` (parts file version 3): `House` (its meshes, walk surfaces, colliders, hearth light and props),
  `Store`, `Fence_East`, `Fence_West`, `Gateway` (posts, lintel, banner pole, lantern, bell), `Sentry`,
  `DryingLine` and the 13 yard pieces. Nothing is left outside a piece. `Place Area 1 Guard Post` now reads the
  pieces **as they stand in the scene**: the bed and the chest go to the `House` piece's frame, the Dock Guard's
  spot to the `Sentry` piece's (checked: both follow a moved piece and return). **This changes the frozen "one
  script is the only source of sizes" rule for poses**: a piece moved by hand and saved in the Hand Edits window
  wins over the script. `RA_GuardPost` is hand-owned: the place command builds it from the script's boxes only
  when it is missing; `Tools/World/Reset Guard Post Restricted Area` rebuilds it on request. 36,776 triangles;
  10 guard post tests pass (65 with the hand-edit and restricted-area groups); rebaked and saved.
- 2026-12-19, closed in a spec cleanup (user): the prefab and its builder shipped on 2026-11-30 (`64cf06c8`) and the post is placed in StartingTown. Not done: the built captures (G1–G6, G6 at 23:00), the play test (trespass, the Dock Guard's day, night patrol, 02:00 meeting), `Prefabs/World/GuardPost/CLAUDE.md` and its root index row: moved to `deferred-work.md` (spec cleanup 2026-12-19).

## Verification

**Commands:**
- Unity EditMode tests (`run_tests`, `GuardPostPrefabTests` + `RestrictedAreaRulesTests`) -- expected: all pass
- `read_console` after each command -- expected: no errors, no missing-script warnings from kit lights

**Manual checks:**
- NavMesh covers the yard and the house; no `NavMesh 1.asset`
- Triangle count of the post reported at the second pause
