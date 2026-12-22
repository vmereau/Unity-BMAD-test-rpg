---
title: 'Area 1 wolf meadow: the dead calf on the den''s shelf'
type: 'feature'
created: '2026-12-22'
status: 'done'
baseline_commit: 'ce4793660d245a159762a08bc38c0b25fbc3db25'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-wolf-meadow.md'
  - '{project-root}/Assets/_Game/Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The wolves took a calf from the Company farm and dragged it to their den. The broken fence, the drag mark, the pale hair and the bones are built, but the trail ends at nothing.

**Approach:** Generate one dead calf with the Tripo MCP from an agreed reference image, clean and reduce it in Blender, and add it to the wolf meadow as one more movable piece, `Calf`.

## Boundaries & Constraints

**Always:**
- **Look:** a small farm calf, half-grown at most, about 1.1 m from muzzle to rump, flat on its side, head and legs limp. Partly eaten but restrained: one dry, dark, dirty opening. No bright blood, no gore. It reads as a calf from about 10 m, by day and by torch.
- **Coat:** matches the hair on the trail (`Wm_Hair`, average albedo about `#5A5346`), so the player links the two.
- **Place:** on the shelf in front of the den's left boulder, about (83.7, −128.2), its back to the rock as in artwork M2. The point first given, (84.6, −127.8), is inside that boulder. It touches neither wolf at rest, (81.8, −126.6) and (83.4, −130.6), nor any bone group, and stays over 1 m off the drag mark's line.
- **In the way of nobody:** no collider, ignored by the NavMesh bake, like the farmhand's body. No loot, no interaction. So no rebake.
- **Model:** at most 3,000 triangles, the meadow at most 60,000 (56,930 today). One material, one texture set (base colour and normal), URP Lit.
- **Pattern:** the piece comes from `build_wolf_meadow.py` → `WolfMeadow.json` → `Area1WolfMeadow`. It moves by hand and survives a Sites rerun through Hand Edits. The unused `Wm_Hide` slot becomes the calf's material.
- **Shared editor:** other sessions work in the same Unity editor and scene. Agree a moment with them before a Sites run, a test run, Play or a scene save. Never save or drop their unsaved work.

**Ask First:** every paid Tripo step, with its cost, within the agreed cap; any change to the wolves, the terrain or the other pieces; going over a triangle limit.

**Never:** a terrain run; `generate_image` / OpenRouter; editing pack assets or `hand-edits.json`; an invisible collider; a commit before the user asks.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Sites run | Model and parts file present | `Pieces/Calf` stands on the shelf; the other 15 pieces as before | N/A |
| Calf model, or its material, missing | `MeadowCalf.fbx` gone | Every other piece stands | One error naming the file |
| Shared model missing | `WolfMeadow.fbx` gone | The four boxes stand in, as today | One error, as today |
| Moved by hand | Pose saved, Sites rerun | Keeps its pose | N/A |
| Wolves disturbed | Player enters the shelf | They get up, fight, come back and lie down | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Wilds/models/wolf meadow/Source~/build_wolf_meadow.py` -- `OWN` materials, `layout()`, `triangles`; the only source of first poses
- `.../Source~/build_meadow_body.py` -- the precedent: a piece with its own model and script
- `Assets/_Game/Editor/World/WolfMeadowParts.cs` -- `BODY` / `BODY_MODEL`, the one mesh with its own model today
- `Assets/_Game/Editor/World/Area1WolfMeadow.cs` -- `MATERIALS`, `Models()` (any missing model fails the whole meadow today), `TryBuild`
- `Assets/Tests/EditMode/WolfMeadowTests.cs` -- `Project_Pieces_FollowTheTrail…`, `Project_PartsFile_MatchesTheModels_AndTheBudget`

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/Artworks/Starting area/Wolf meadow/refs/Calf reference.png` -- the agreed reference image, as a real PNG
- [x] Tripo MCP -- image to model, after the user's yes; read the balance before and after to check the charge
- [x] `.../wolf meadow/Source~/build_meadow_calf.py` -- clean, scale, lay flat at the origin, reduce to about 2,900 triangles, one UV set, bake base colour and normal, match the coat to the trail hair; write `MeadowCalf.fbx` and its textures
- [x] `Assets/_Game/Art/Environment/Wilds/Materials/M_Wilds_CalfHide.mat` -- URP Lit, rough, the calf's texture set
- [x] `build_wolf_meadow.py`, `WolfMeadow.json` -- the `Calf` piece (slope seat, `ignore`, no collider) and its triangle count
- [x] `WolfMeadowParts.cs`, `Area1WolfMeadow.cs` -- meshes with their own model; one that is missing leaves out its piece only, in one error; map `Wm_Hide`
- [x] `WolfMeadowTests.cs` -- pose clear of wolves, bones, boulder and trail; no collider, not baked; triangle limits; a missing own model costs one piece
- [x] `StartingTown.unity` -- Sites run, save; Play check; captures by day and at 23:00 with a torch
- [x] `WOLF_MEADOW_CONCEPTS.md`, `Editor/World/CLAUDE.md`, `spatial-design.md`, `STARTING_TOWN.md`, `deferred-work.md` -- the calf is built, no longer missing

**Acceptance Criteria:**
- Given a player who followed the drag mark, when they reach the shelf's edge, then they see a pale calf and recognise the hair from the trail.
- Given both wolves asleep, when seen from any side, then neither touches the calf.
- Given the captures by day and at 23:00 by torch, when shown to the user, then they are accepted before the spec is `done`.

## Spec Change Log

- **2026-12-22, pose:** built at (83.25, −128.35), yaw −15, 0.47 m from the planned (83.7, −128.2). At the planned side of the shelf the head lay in the boulder's noon shadow. The calf's middle is 1.14 m off the drag mark's line; its hindquarters come to about 0.55 m, the edge of the mark. No collider, so nothing is blocked.
- **2026-12-22, credits:** one Tripo generation, balance 3,000 to 2,960 (40 credits). Cap agreed: 80. No retry.
- **2026-12-22, checks:** 4,266 of 4,266 EditMode tests. In Play at the final pose both wolves rest 1.4 and 1.3 m from the calf, wake, fight beside it, and lie down again 0.26 m off their spots.
- **2026-12-22, reading distance:** clear from the shelf's edge (about 4 m) by day and by torch. From 10 m on the trail it is a small pale shape by day, and a torch does not light it. Shown to the user with the captures, who accepted the calf as it is.

## Design Notes

- **Tripo HD v3.5 with a 2K texture, not a low-poly Smart Mesh:** the full shape is baked to a normal map on our own 2,900 triangles, which keeps ribs, ears and knees readable. Smart Mesh gives no normal map.
- **The body follows the same rule:** `MeadowBody.fbx` missing would also cost only its piece, instead of the whole meadow. One rule for both, and what the meadow spec's matrix already asks for.

## Verification

**Commands:**
- `run_tests` EditMode -- all pass, no `error CS` in the console

**Manual checks:**
- Play: both wolves asleep, woken, fought, back and lying down; no clipping with the calf at rest

## Suggested Review Order

**The rule: a missing own model costs only its piece**

- Entry point: own models skipped, shared model still stops the meadow
  [`Area1WolfMeadow.cs:145`](../../Assets/_Game/Editor/World/Area1WolfMeadow.cs#L145)

- One error names every missing file and warns about Hand Edits
  [`Area1WolfMeadow.cs:85`](../../Assets/_Game/Editor/World/Area1WolfMeadow.cs#L85)

- Body and calf share one table of own models
  [`WolfMeadowParts.cs:25`](../../Assets/_Game/Editor/World/WolfMeadowParts.cs#L25)

**The calf piece**

- Pose out of the boulder's shadow, no collider, ignored by the bake
  [`build_wolf_meadow.py:498`](../../Assets/_Game/Art/Environment/Wilds/models/wolf%20meadow/Source~/build_wolf_meadow.py#L498)

- Tripo model reduced to 2,900 triangles, detail kept in the normal map
  [`build_meadow_calf.py:66`](../../Assets/_Game/Art/Environment/Wilds/models/wolf%20meadow/Source~/build_meadow_calf.py#L66)

- Coat matched to the trail hair, wound turned dry brown
  [`build_meadow_calf.py:120`](../../Assets/_Game/Art/Environment/Wilds/models/wolf%20meadow/Source~/build_meadow_calf.py#L120)

**Tests**

- Pose clear of wolves, bones, boulder and drag mark
  [`WolfMeadowTests.cs:320`](../../Assets/Tests/EditMode/WolfMeadowTests.cs#L320)

- Missing model, then missing material
  [`WolfMeadowTests.cs:348`](../../Assets/Tests/EditMode/WolfMeadowTests.cs#L348)
