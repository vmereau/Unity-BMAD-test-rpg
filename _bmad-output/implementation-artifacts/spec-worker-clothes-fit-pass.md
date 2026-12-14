---
title: 'Company worker clothes — fitting pass on the back and nape'
type: 'bugfix'
created: '2026-12-14'
status: 'done'
baseline_commit: '0145802c3d1931abb5ad1c00ba90dff31f8742b0'
context:
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/PIPELINE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-company-worker-clothes.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Company work clothes sit badly on the humanoid: the shirt rises in a hump behind the neck and the back is much bulkier than the body under it. Measured on the current fit against the canonical body: back clearance 3–4.6 cm median (up to 8.7 cm) against 0.5–1 cm on the chest, and behind the neck the cloth top is 9–16 cm above the shoulders line (the Meshy source stands hunched, head forward).

**Approach:** Add a conforming step to the Blender fit (`fit_company_worker.py`) that pulls the shirt's back, shoulder tops and nape toward the canonical body down to a natural cloth clearance while keeping the folds, then re-run the fit, rebuild the Unity assets in place and check the result in poses.

## Boundaries & Constraints

**Always:** Work from the existing local Meshy source (`Tools/Blender/sources/company_worker/`); the fit stays one reproducible `run()`. Weights are transferred after the conforming step. Unity assets are rebuilt in place by `CompanyWorkerClothesBuilder.Build()` (GUIDs, `itemId`, stats, prefabs and wearers unchanged). The front, sleeves, cuffs, hands, belt, trousers and boots keep their current look. No body skin shows through the cloth in idle, walk, run, overhead attack or dodge roll. Restore the editor scene after verification.

**Ask First:** a pass that makes the collar / neck worse than today (new hole, flap, or the accepted deep-bend slivers getting wider); a hump or bulk that can only be removed by deleting or rebuilding geometry rather than moving it; any change to `prepare_armor_neck.py` or the Unity builder.

**Never:** Any Meshy spend or regeneration; edits to `fit_company_grunt.py`, the grunt assets, the canonical / split base hero FBX, `configs/leather_neck.json`; changes to item stats, loadouts or `PlayerSaveAdapter`; touching the two modified TMP font assets.

</frozen-after-approval>

## Code Map

- `Tools/Blender/fit_company_worker.py` -- the fit. `run()` order: decimate → hand skin → chest cover → `_fit_arms` (world positions in metres) → scale to canonical units → head cut → `_transfer_weights` → `prepare_armor_neck.outfit` (collar rebuilt from the opening above `COLLAR_CUT_M` 1.53, r 0.095) → `conforming_neck` → export `CompanyWorker_Fitted.fbx`.
- `Assets/_Game/Art/Characters/Humanoids/models/test base hero/base hero canonical split.fbx` -- body + head the cloth is measured against (import world is 1/100 m; +Y is the back, Z up).
- `Assets/_Game/Editor/Characters/CompanyWorkerClothesBuilder.cs` -- `Build()` rebakes mesh, pickup, prefabs, item in place (run through Unity MCP).
- `Tools/Blender/verify_company_worker.cs` -- four-sided pose captures into `Temp/CompanyWorkerAudit` (existing `final_*` captures = the "before").
- `Assets/_Game/Art/Characters/Humanoids/PIPELINE.md`, `Tools/Blender/README.md` -- *Company worker clothes* sections.

## Tasks & Acceptance

**Execution:**
- [x] `Tools/Blender/fit_company_worker.py` -- torso fit after the head cut, before the weights. *Done differently from the first plan* (one nearest-surface compression of the whole back): that printed the body's shape into the cloth and crushed the belt. Shipped as three moves: `_straighten_torso` (forward shear above the belt), `_slide_back` (one smooth slide per height, aimed at a 1.3 cm mid-strip median), `_conform_yoke` (nape and shoulder tops only, smoothed; mid-chest eased out of the body). `_open_collar_pinches` guards against points where the moved collar opening touches itself (the neck tool stopped on "branched" in a first version; the shipped fit needs none opened: 0 faces removed).
- [x] `Tools/Blender/fit_company_worker.py` -- `measure()` (back / front clearance per 5 cm band, nape, shoulder tops, shirt vertices inside the body, sharp folds at the shoulders), its summary in `run()`'s report; `run(keep_fitted=)` for debugging.
- [x] Blender + Unity -- `run()`, then `CompanyWorkerClothesBuilder.Build()` (passes its bind-space, neck-UV, extent and normal checks; same `itemId`). Head cut / collar constants unchanged. Refit `CompanyWorker_Fitted.fbx` (+ `.meta`: Unity wrote the `globalScale: 100` the builder already set), `CompanyWorker_baked.asset`, `CompanyWorker_Pickup.asset`, `CompanyWorkerClothes_World.prefab` (pickup collider bounds).
- [x] `Tools/Blender/verify_company_worker.cs` -- `prefix` option; idle, walk, run, overhead attack, dodge roll captured as `refit_full_*` / `refit_neck_*` next to the `final_*` set.
- [x] `PIPELINE.md`, `Tools/Blender/README.md` -- torso fit, constants, measured before / after, what did not work.

**Acceptance Criteria:**
- Given the refit FBX, when `measure()` runs, then the back clearance (z 1.00–1.60 m, |x| < 0.20) has a median ≤ 1.5 cm and a 90th percentile ≤ 2.5 cm, the cloth behind the neck is within 2.5 cm of the body, and no shirt vertex of the mid-torso is inside the body. *Measured* (rebuilt collar left out of every figure): back median 3.71 → 1.43 cm; 90th percentile 4.76 → 2.53 cm, **0.03 cm over the limit** (the 1.15 m band above the belt, p90 3.6 cm, where the cloth hangs over the hollow of the back); cloth behind the neck median 5.3 → 1.2 cm, max 6.6 → 2.0 cm; vertices inside the body 825 → 0, counted on the mid strip only (|x| < 0.10, 1.05–1.47 m: the strip the fit eases out; elsewhere the hidden body is not a criterion). Sharp folds at the shoulders 3 → 6 (a first version reached 27).
- Given the player in the clothes, when seen from the side and back in idle, then there is no rise behind the neck and the back follows the body like the chest does.
- Given the five poses, when captured from four sides, then no skin pokes through the shirt and the collar is no worse than in the `final_*` captures.
- Given the builder has run, when `git status` is read, then `Armor_CompanyWorkClothes.asset`'s `itemId` and every `.meta` GUID are unchanged.

## Design Notes

The source's problem is posture, not size: the shirt is only ~2.3 cm thicker than the body front to back, but sat ~2.3 cm behind it (chest inside the body, back far off it). So most of the fix is moving cloth as a block (shear, slide), which keeps every fold and the belt; only the yoke, where the hunched source really has extra cloth, is conformed to the body. The body under the clothes is hidden in game, so the canonical body is a fit guide, not a surface that will be seen; weights are transferred after the moves so the cloth follows the bones it now sits on.

## Verification

**Commands:**
- Blender MCP: `runpy.run_path(root + "Tools/Blender/fit_company_worker.py")["run"]()` -- expected: `fit` report as measured above (back p90 0.03 cm over its limit), `collar_pinch_faces_removed` 0, no exception from the collar rebuild.
- Unity MCP: `Game.Editor.Characters.CompanyWorkerClothesBuilder.Build()` -- expected: bind-space, neck-UV and normal checks pass; console free of `error CS`.

**Manual checks:**
- Read the new `Temp/CompanyWorkerAudit` captures next to the `final_*` ones: nape, back silhouette in profile, collar.

## Review Notes

- Three reviewers (blind, edge case, acceptance), 2026-12-14. No intent gap, no spec loopback. Patched: `measure()` no longer counts the rebuilt collar as shirt (it flattered the nape and back figures), guards an empty selection and takes its path at call time; `_slide_back` fills sparse bands from their neighbours and caps the slide; the ease-out stops under the collar; pinch detection only looks where the cut passes; doc wordings.
- Collar in the dodge roll, compared frame by frame with the earlier captures (`Temp/CompanyWorkerAudit/collar_before_after_dodge.png`): slivers in the same places and of the same size, inside the limit accepted on 2026-12-14. Shown to the user at hand-off.
- The baked and pickup meshes now store UV0 with 4 components instead of 2 (+8 bytes per vertex): Unity's neck UV repair (`SkinnedNeckBaker.RepairNeckUV`) rewrote the channel this time. Harmless, the shader reads the first two.
- The back of the belt moves forward with the back panel (up to 3 cm at 1.18 m); the front of the belt does not move. Intended: the belt keeps its shape.

## Suggested Review Order

**The torso fit**

- Entry point: the three moves in order, after the head cut and before the weights.
  [`fit_company_worker.py:607`](../../Tools/Blender/fit_company_worker.py#L607)

- Why three moves: the constants and what each is for.
  [`fit_company_worker.py:48`](../../Tools/Blender/fit_company_worker.py#L48)

- Forward shear above the belt; sleeves keep their own shift.
  [`fit_company_worker.py:221`](../../Tools/Blender/fit_company_worker.py#L221)

- Back panel slid per height as a block, so folds and belt keep their shape.
  [`fit_company_worker.py:227`](../../Tools/Blender/fit_company_worker.py#L227)

- Nape and shoulder tops conformed with a smoothed displacement; mid-chest eased out.
  [`fit_company_worker.py:261`](../../Tools/Blender/fit_company_worker.py#L261)

**Collar safety**

- Simulates the neck tool's cut and opens self-touching points before it runs.
  [`fit_company_worker.py:314`](../../Tools/Blender/fit_company_worker.py#L314)

**Measuring the result**

- Clearance against the canonical body, collar left out; the numbers the fit is judged on.
  [`fit_company_worker.py:680`](../../Tools/Blender/fit_company_worker.py#L680)

- Sharp-fold count at the shoulders: the guard against creasing.
  [`fit_company_worker.py:660`](../../Tools/Blender/fit_company_worker.py#L660)

**Peripherals**

- Capture script: file prefix so an earlier set is kept for comparison.
  [`verify_company_worker.cs:4`](../../Tools/Blender/verify_company_worker.cs#L4)

- Pipeline doc: the fit, its numbers, what did not work.
  [`PIPELINE.md`](../../Assets/_Game/Art/Characters/Humanoids/PIPELINE.md)

- Tools readme: `measure()`, `keep_fitted`, capture options.
  [`README.md`](../../Tools/Blender/README.md)
