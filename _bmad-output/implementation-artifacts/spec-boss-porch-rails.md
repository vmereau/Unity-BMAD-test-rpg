---
title: 'Boss porch: rails instead of tall screens'
type: 'feature'
created: '2026-12-21'
status: 'done'
baseline_commit: 'b5b8855d'
context: ['{project-root}/Assets/_Game/Prefabs/World/GangCorner/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** On the boss compound's porch, two plank screens rise high above the deck. The south screen goes from the ground up to the roof. The strip's north screen stands 1.9 m over the deck and runs on 0.5 m west. The user wants the porch open above its deck.

**Approach:** In `build_boss_compound.py`, cut both screens off at deck level, keeping the boards below the deck that close the seams under the porch. Put a pole rail (the script's `rail` helper, like `Rail_West`) on the deck's south edge and on the strip's north edge. Rebuild the model and the prefab.

## Boundaries & Constraints

**Always:** The west skirt (`Skirt_West`) and the boards under the deck stay; the roof, its frame posts, the gate and `Rail_West` / `Rail_Steps` are unchanged. The porch's west edge (`PORCH`) and the strip (`PORCH_STRIP`) keep their numbers, so the gang corner does not need rebuilding. The landing's south rail is extended to the strip's west edge, so the landing does not get a gap where the screen's 0.5 m west run used to be.

**Ask First:** Any change to the inner palisade, the landing's cask and bench, or the restricted area.

**Never:** No invisible colliders to make up for the screens. Nothing changes in the gang corner script.

**Accepted by the user (2026-12-21):** From the new south rail (top y 5.05), a jump reaches the inner palisade (top y 6.0–6.06, 0.6 m south of the deck). From the landing's cask and bench, a jump clears the strip's rail onto the porch, past the doorman (the porch stays restricted). Both are logged in `deferred-work.md`.

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/boss compound/Source~/build_boss_compound.py` -- `porch()` (screens, skirt, rails), `landing()` (`Rail_South_W`), the constants `STRIP_SCREEN` and `PORCH_ROOF`
- `Assets/_Game/Art/Environment/Camp/models/boss compound/BossCompound.fbx` / `.json` -- its outputs
- `Assets/_Game/Editor/World/BossCompoundBuilder.cs` -- `Tools/World/Build Boss Compound Prefab`
- `Assets/_Game/Prefabs/World/BossCompound/BossCompound.prefab` -- rebuilt; the scene instance follows
- `Assets/Tests/EditMode/BossCompoundPrefabTests.cs` -- `ThePorch_CoversTheGangCornersMasonry_OutToTheLanding_AndIsRailed` looks for `Screen_North`
- `Assets/_Game/Art/Environment/Camp/BOSS_COMPOUND_CONCEPTS.md` -- the porch row, the palisade constraint, the change log

## Tasks & Acceptance

**Execution:**
- [x] `build_boss_compound.py` -- South side: boards from the ground up to `FLOOR - 0.06`, collider `Skirt_South` up to `FLOOR`, and `Rail_South` along `z0 + 0.08`, from the west rail to the house wall. Strip north side: boards from `LANDING_Y - 0.02` up to `FLOOR - 0.06` across `sx0..sx1` only, collider `Skirt_North` from `LANDING_Y` to `FLOOR`, and `Rail_Strip` along `sz1 - 0.08` (`Rail_North` is the landing's). Remove the screen's top rail, its posts and `STRIP_SCREEN`. The landing's `Rail_South_W` runs to `PORCH_STRIP[0]`. Update the comments on `PORCH_ROOF`.
- [x] Run the script in Blender -- writes the new FBX and JSON.
- [x] Run `Tools/World/Build Boss Compound Prefab` -- updates the prefab, then check the scene instance's `Porch` piece and save the scene.
- [x] `BossCompoundPrefabTests.cs` -- check for `Rail_Strip` instead of `Screen_North`, and add a probe for `Rail_South`.
- [x] `BOSS_COMPOUND_CONCEPTS.md` -- update the porch row and the palisade constraint, and add the change to *Changed by the user on 2026-12-21*.
- [x] `deferred-work.md` -- record the two accepted jumps.

**Acceptance Criteria:**
- Given the rebuilt porch, when seen from the deck, then nothing rises above the deck on the south side or on the strip's north side except a 1 m pole rail.
- Given the rebuilt porch, when seen from the ground or the landing, then boards close the space under the deck on the south and north sides, as before, down to the ground and to the landing's deck.
- Given the boss compound EditMode tests, when run, then they all pass.

## Verification

**Commands:**
- Unity `run_tests` EditMode, filter `BossCompoundPrefabTests` and `GangCornerPrefabTests` -- expected: all pass, with no `error CS` in the console

**Manual checks:**
- Take a scene-view capture of the porch from the same angle as the user's screenshot: rails on the south side and on the strip, boards only under the deck.

## Suggested Review Order

**The porch's sides**

- The south screen becomes a skirt under the deck, with a pole rail over it.
  [`build_boss_compound.py:645`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L645)

- The strip's north screen gets the same treatment; `Rail_Strip`, because the landing already has a `Rail_North`.
  [`build_boss_compound.py:652`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L652)

- The landing's south rail now runs on to the strip, where the screen's west run used to be.
  [`build_boss_compound.py:682`](../../Assets/_Game/Art/Environment/Camp/models/boss%20compound/Source~/build_boss_compound.py#L682)

**Tests and docs**

- Rails and skirts are found, and nothing above the rails anywhere along either side.
  [`BossCompoundPrefabTests.cs:256`](../../Assets/Tests/EditMode/BossCompoundPrefabTests.cs#L256)

- The as-built porch, and the jumps the user accepted.
  [`BOSS_COMPOUND_CONCEPTS.md:316`](../../Assets/_Game/Art/Environment/Camp/BOSS_COMPOUND_CONCEPTS.md#L316)

- The escapes and the cosmetic leftovers, logged.
  [`deferred-work.md:2975`](deferred-work.md#L2975)
