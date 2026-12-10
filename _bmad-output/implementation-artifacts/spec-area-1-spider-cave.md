---
title: 'Area 1 spider cave: concept pack, then the larger shell, the ancient side room and the collapse field'
type: 'feature'
created: '2026-12-10'
status: 'done'
baseline_commit: '74d1838093c4f7a83cee2faefb5971e5088243e7'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-design-cave-stream.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The spider cave is a grey shell with box pieces for its ancient part: no rock, no ruins, no light, and nothing says the stream broke into an older tunnel. The ledge leads only to the chimney.

**Approach:** Two phases. First a concept pack: captures of the cave with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from a Blender (MCP) script and pack pieces: a larger natural shell with two passages, an ancient corridor and room reached by a jump from the ledge, and the fallen junction on the chamber floor.

## Boundaries & Constraints

**Always:**
- Story: the ancients cut a junction (north: slot and chimney; east: corridor and room); the stream hollowed the rock under it and its floor fell in.
- Shell: chamber about 20 × 16 m, grown east (to x ≈ 149) and south (to z ≈ −117) only; vault up to 9 m east of x 136, 7.5 m west of it; at least 2 m of rock under the ground everywhere. Two natural passages: a pool gallery (pool → east side → chamber south, a loop) and a brood mother alcove in the south.
- Ancient side: door in the north-east wall at about (141.5, −104), floor 12, on a floor stub; reached from the ledge edge (floor 13) by a jump, never from the chamber floor. Corridor 2.4 m wide, about 8 m; room about 6 × 7 × 4.5 m round (150, −99) with an inscription wall, a plinth and an anchor for a later find. A breach in the room's floor drops into the pool gallery (the way back).
- Collapse field under the gallery: slabs, pillar drums, an arch piece, top under y 11 within 3 m of the cut face.
- Kept from `spec-area-1-design-cave-stream`: mouth (120, −112), walking line, floors 7.6 → 9, slot floor 13, chimney line and exit (129, −88), the one-way 4 m drop, stream bed walk, no shell above ground.
- Ancient pieces are `CaveOfHiddenTomb` stone plates, pillars and arches, as placeholders (listed in `STARTING_TOWN.md`); the other packs give neutral rubble only. No statue, face or carved figure.
- Light: daylight from the mouth and down the chimney onto the cut face; room and alcove dark. A local look volume `Environment/LookVolumes/Cave` (hand-owned) with hand-set exposure.
- Ownership: `Cave` stays a Sites root; one script is the only source of sizes and of each piece's first pose; dressing is built as pieces under `Cave/Pieces/<name>` the user can move, turn or switch off (kept through the Hand Edits window). Without the packs or the model, Sites warns and builds the bare shell or the box fallback.
- Doorways ≥ 2.1 × 1 m, headroom ≥ 1.95 m on walks, steps < 0.3 m; dressing out of the bake; rebake with `StartBakingSurfaces` (check for a `... 1.asset`), save the scene.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play.

**Ask First:**
- Any image or Meshy generation (cost and plan first).
- More than 150,000 triangles at full detail for the cave.
- Moving `Enemies/CaveSpiders` or `WildsMarkers/Marker_BroodMother`.
- A new terrain hole, or any terrain change outside the two existing holes.
- Committing or reverting `Core.unity` or `PL_CaveofHiddenTombSettings.lighting`.

**Never:**
- Loot, locks, quests, dialogue, the brood mother enemy, sound cues, the stream outside the mouth (`cave-stream` site).
- `generate_image` / OpenRouter; editing pack materials or `hand-edits.json`; hand-placed art inside `Area1_Blockout`.
- Camp ground data (`camp-ground.json`): the cave lies outside every zone.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First Sites run | Model, parts file, packs present | Shell, ancient pieces and dressing under `Cave`, pieces at the script's poses | N/A |
| Rerun | Same data | Same poses, no duplicates, no new assets | N/A |
| Pack piece missing | `Assets/Hivemind` absent | Shell and ancient solids built, dressing skipped | One warning naming the first missing piece |
| Model or parts file missing or malformed | — | Box fallback as today | Error naming the file, no throw |
| Piece moved by hand, saved in Hand Edits | Sites rerun | The piece keeps its pose | N/A |
| Jump from the ledge edge | Player runs and jumps toward the door | Lands on the stub | N/A |
| Jump-climb from the chamber floor | Held jump at cut face, rubble, stub | Neither ledge nor stub reached | N/A |
| Room's breach | Player drops in | Lands in the pool gallery, walks to the chamber | N/A |

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/wilds.json` -- `cave` block: shell outline, heights, new passages, side corridor and room
- `Assets/_Game/Art/Environment/Cave/Source~/build_cave_shell.py` -- shell script; becomes the source of the parts file
- `Assets/_Game/Editor/World/Area1Wilds.cs`, `Area1WildsRules.cs` -- `BuildCave`, `BuildAncient`, `FillMouth`, cave reader
- `Assets/Tests/EditMode/Area1WildsRulesTests.cs` -- cave reader tests
- `Assets/Hivemind/CaveOfHiddenTomb` -- rock walls, boulders, stalactites, stone plates, pillars, arches (gitignored)
- `Assets/_Game/Art/Artworks/Starting area/Cave stream/views/` -- graybox captures C5–C11 (the "before")

## Tasks & Acceptance

**Execution — phase 1 (concept pack):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Cave/refs/` -- seven captures V1–V7 with massing shapes, nothing saved in the scene -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Cave/CAVE_CONCEPTS.md` -- place, questions, template, views, build brief, empty verdict log -- the pack
- [x] `Assets/_Game/Art/Environment/CLAUDE.md` -- pointer to the concepts doc -- discoverability
- [x] **Pause:** the user generates and judges the artworks; verdicts, build pipeline and piece list agreed

**Execution — phase 2 (build):**
- [x] `wilds.json`, `build_cave_shell.py` → `CaveShell.fbx` + `Cave.json` -- larger shell, passages, corridor, room, breach, pieces -- one source of sizes
- [x] `Area1WildsRules.cs`, `Area1Wilds.cs` -- read the new data, build `Cave/Pieces`, pack dressing with fallback -- matrix rows
- [x] `Assets/Tests/EditMode/Area1WildsRulesTests.cs`, `CaveTests.cs` -- reader, parts file, pieces, headroom, malformed input -- matrix rows
- [x] `StartingTown.unity` -- run order, look volume, rebake, save -- the scene
- [x] `Assets/_Game/Art/Artworks/Starting area/Cave/built/` -- every view by day, the dark views at 23:00 in Play, a cutaway -- **pause**
- [x] Walk tests (edit-mode harness, then Play), docs (`CAVE_CONCEPTS.md` As built, `STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, `spatial-design.md` layers and loops, `deferred-work.md`)

**Acceptance Criteria:**
- Given the built cave, when walking mouth → chamber → pool gallery → chamber, then no jump is needed and paths are `PathComplete`.
- Given the tunnel's end, when looking north-east, then the cut face, the slot and the broken door are in view.
- Given the scarp top and the mouth from 30 m west, then nothing of the cave shows but the mouth and the chimney exit.
- Given the cave at full detail, then its triangle total is reported and within the agreed budget.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: every `exists` line unchanged
- EditMode `Area1WildsRulesTests`, `CaveTests` -- expected: pass, console free of `error CS`

**Manual checks:**
- Built captures beside the artworks; a pack material rendering magenta is a failure.

## Spec Change Log

- **2026-12-10, phase 1.** Seven captures and `CAVE_CONCEPTS.md`. Artworks generated by Claude through Meshy at the
  user's request (`meshy_image_to_image`, `nano-banana-pro`): V1 twice, then V1b and V2–V7; 81 credits.
- **2026-12-10, first pause (user).** The eight answers accepted. **Deviation from the frozen text:** the ancient cut
  stone is modelled in the Blender script, not taken from CaveOfHiddenTomb (its plates, pillars and arches are dark,
  mossy, carved or brick-built); the pack gives natural rock only. So the matrix row "Pack piece missing → dressing
  skipped" reads: without the pack the script's own rock blobs are drawn, with one warning naming the first prefab.
- **Phase 2 deviations.**
  - The shell's outline reaches x 152.6 and z −122 and grows north to (150.5, −98.3) under the room, past the frozen
    "x ≈ 149, z ≈ −117, east and south only": the pool gallery has to pass under the room for the breach to land in it.
  - "Dressing out of the bake": rocks, fallen pieces and egg sacs are baked Not Walkable (agents must go round them);
    only water, stalactites, webs, the breach rim and the inscription are ignored.
  - Triangles: 136,274 at full detail measured in the scene (budget 150,000); the parts file's 32,392 count the
    script's meshes only.
  - `Mouth_Cap` stands about 1.4 m over the scarp top and the cut blocks top out at y 19 under ground at 20–22, so
    the "2 m of rock everywhere" rule is not met there. Shown in the built captures.
  - Light: one constant point light in the slot (no clock), a look volume; no daylight fill at the mouth.
  - No Play walk: routes and held-jump climbs were run with the edit-mode `CharacterController` harness (stub never
    reached from the floor, rubble, lip, boulder or ribs: highest 10.44 against 12).
- **2026-12-10, second pause (user).** Build accepted. Spiders and the brood mother marker moved (Ask First, agreed).
  The user nudged `Cave/Chimney` and `Cave/Chimney_Sill` by hand; no Sites run was made after it.
- **Review (blind hunter, edge-case hunter, acceptance auditor).** Patched: the bare-shell fallback placed every
  piece mesh at the mouth (now only `Shell` and `Water`); `FillMouth` without a shell collider walled the mouth
  silently (now an error); the reader let `OverflowException`, NaN, zero-range lights and a locked file through;
  unknown material names were silent; the materials command ran in Play, made untextured materials when its textures
  were missing, and left *Preserve Specular* on the web sheet; slab joints were seeded with Python's salted `hash`
  (now `zlib.crc32`: two runs give the same model). Deferred (`deferred-work.md`): the rest. No loopback taken: the
  outline and bake wording above are logged here rather than re-derived.
- **Files not named in a task line:** `CaveParts.cs`, `CaveMaterialsBuilder.cs`, `Cave.json`, `Materials/M_Cave_*`,
  `Textures/T_Cave_*`, `Source~/make_cave_textures.py`, `Data/Look/Look_Cave.asset`,
  `Scenes/StartingTown/NavMesh-Terrain_StartingArea.asset`, and their `.meta` files.
