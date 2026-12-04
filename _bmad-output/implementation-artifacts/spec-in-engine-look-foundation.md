---
title: 'In-engine look foundation — grade, screen effects, day/night fog, cellar exposure'
type: 'feature'
created: '2026-12-04'
status: 'done'
baseline_commit: 'ee2a7250'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The game has no colour grade and no fog. The only look is URP's base profile (`SampleSceneProfile`: Neutral
tonemapping, bloom 0.25, vignette 0.2), and dark interiors share the outdoor exposure. GDD v1.1 *In-Engine Look* asks
for a muted, contrast-forward grade, fog, and per-zone exposure (research recs 1, 2 base, 4, 5).

**Approach:** Keep screen effects in the base profile, put the region grade (desaturation, warm-light / cold-shadow
split) on StartingTown's existing global Volume, and give the warehouse cellar a local Volume with hand-set Post
Exposure and grade. Add one global distance fog, blended day → night by `DayNightController` from `DayNightConfig`.
Add an editor greyscale toggle for the readability check. Valentin judges captures before values are final.

## Boundaries & Constraints

**Always:** Fog values live in `DayNightConfigSO` (no magic numbers); `DayNightController` stays the only
`RenderSettings` writer. Scene Volumes stay below the parry pulse (priority 10). The cellar Volume lives under a
hand-owned scene root, never under `Area1_Blockout` (tools rebuild it). Builds must keep fog: Core.unity's Lighting
fog is on, in the same mode the code writes, so fog shader variants are not stripped.

**Ask First:** Final grade, exposure and fog values (show captures first). Turning off bloom or vignette entirely.
Any change to the parry pulse profile.

**Never:** Volumetric fog / third-party fog (separate spike). Per-region fog data. Night brightness floor, player
settings toggles, GI / APV, day/night grade changes. Editing tool-owned roots or tool scripts.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Day | Daylight 1 | Fog = day colour / density | N/A |
| Night | Daylight 0 | Fog = night colour / density (dark, not grey) | N/A |
| Twilight | Daylight 0.5 | Colour and density halfway | N/A |
| Fog off in config | `fogEnabled` false | `RenderSettings.fog` false | N/A |
| Region becomes active scene | `activeSceneChanged` | Fog mode / state re-applied with the rest | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Config/DayNightConfigSO.cs` -- day/night tunables; gains a Fog header.
- `Assets/_Game/Scripts/Core/Time/DayNightController.cs` -- only `RenderSettings` writer; `ApplyRenderSettings` + per-frame lerps.
- `Assets/_Game/Scripts/Core/Time/DayNightMath.cs` -- pure math (tested by `DayNightMathTests`).
- `Assets/Settings/SampleSceneProfile.asset` -- base profile on `PC_RPAsset` (applies in every scene).
- `Assets/Settings/PC_RPAsset.asset` -- `m_ColorGradingMode` 0 (LDR).
- `Assets/_Game/Scenes/StartingTown.unity` -- `Environment/Global Lighting` Volume (global, priority 0, no profile); `CellarEnteredTrigger` (world box of the cellar, Default layer).
- `Assets/_Game/Scenes/Core.unity` -- Lighting fog off today (`m_Fog: 0`, mode 3).
- `Assets/_Game/Data/VFX/ParryPulseProfile.asset` -- parry pulse, priority 10 (must still read after the change).
- `Assets/_Game/Shaders/GroundMark.shader`, `Water.shader` -- already compile fog variants.

## Tasks & Acceptance

**Execution:**
- [x] `DayNightConfigSO.cs` -- add `fogEnabled`, `dayFogColor`, `nightFogColor`, `dayFogDensity`, `nightFogDensity` (tooltips, `[Min(0)]`) -- tunable fog, exponential mode.
- [x] `DayNightMath.cs` + `Tests/EditMode/DayNightMathTests.cs` -- pure `FogAt(daylight, …)` (colour + density lerp, clamped) with tests for the matrix rows -- testable logic out of the MonoBehaviour.
- [x] `DayNightController.cs` -- `ApplyRenderSettings` sets `fog` / `fogMode` (Exponential, a named constant); `Update` writes colour / density from `FogAt` -- fog follows day/night and scene switches.
- [x] `Core.unity` -- Lighting fog on, mode Exponential -- keeps fog variants in builds.
- [x] `Data/Config/DayNightConfig.asset` -- first fog values: cold grey-blue day haze, near-black blue night, low density -- placeholder for the verdict.
- [x] `PC_RPAsset.asset` -- colour grading mode HDR -- documented pairing with Neutral tonemapping.
- [x] `SampleSceneProfile.asset` -- keep Neutral, bloom, vignette ≤ 0.2; add Film Grain 0 and Chromatic Aberration 0 overrides explicitly -- screen-noise defaults (rec 4).
- [x] `Assets/_Game/Data/Look/Look_StartingTown.asset` (new) + StartingTown `Global Lighting` -- Color Adjustments (saturation down, contrast up), Split Toning (warm highlights, cold shadows), Shadows-Midtones-Highlights if needed; assign to the Volume -- region grade (rec 1).
- [x] `Assets/_Game/Data/Look/Look_WarehouseCellar.asset` (new) + StartingTown `Environment/LookVolumes/WarehouseCellar` (new GO, Default layer, trigger BoxCollider covering the cellar and side room from `CellarEnteredTrigger` / `RA_WarehouseCellar` bounds, local Volume priority 1, blend distance ~1.5 m) -- Post Exposure + cellar grade (rec 5).
- [x] `Assets/_Game/Editor/Rendering/GreyscaleCheck.cs` (new, `Game.Editor`) -- `Tools/Rendering/Greyscale Check` toggle: a hidden `DontSave` global Volume, priority 100, saturation −100, checkmark state -- one-click readability check.
- [x] Captures for the verdict -- camp centre by day, a camp lane with doors in greyscale, cellar interior by day, camp at night -- Valentin approves or asks for changes; then lock values.
- [x] `Scenes/CLAUDE.md`, `Scripts/Core/Time/CLAUDE.md`, `Scripts/Rendering/CLAUDE.md` -- record profiles, layering, fog ownership and the stripping rule.

**Acceptance Criteria:**
- Given StartingTown by day, when the camera looks across the camp, then the image is desaturated with warm-lit / cold-shadow separation and distant terrain fades into fog.
- Given the greyscale check on, when looking down a camp lane, then paths and doors stay distinguishable from their surroundings.
- Given the player walks into the warehouse cellar, when the camera enters its Volume, then exposure and grade blend over the doorway and the interior reads dark, lanterns still lit.
- Given a perfect parry, when the pulse plays, then its vignette / desaturation still reads on top of the new grade.
- Given a development build, when StartingTown loads, then fog renders as in the editor.
- Given night, when the camera looks at the horizon, then fog is dark, never a bright grey band.

## Design Notes

Layering: base profile = screen effects (all scenes, menu included); region global Volume = that region's grade;
local Volumes = interiors (priority 1); parry pulse = 10; greyscale check = 100. Ambient light is global, so the cellar
still receives sky ambient by day — Post Exposure darkens the whole view evenly. That is the unverified workaround the
research flags; if it isn't enough, note it in `deferred-work.md` for the GI step rather than adding lights.

As built: the planned `FogAt` became `DayNightMath.FogDensity` (floats only — `DayNightMath` has no UnityEngine
dependency); the colour blend stays an inline `Color.Lerp` beside the ambient blends. Fog-off and scene-change rows are
MonoBehaviour behaviour, checked in play, not EditMode-tested. Dev-build fog (AC) not verified in the session.

## Verification

**Commands:**
- Unity EditMode tests (`run_tests`, `DayNightMathTests`) -- expected: all pass.
- `read_console` after compile -- expected: no errors.

**Manual checks (if no CLI):**
- Frame Debugger / captures at the four views above; Volume blend visible when the camera crosses the cellar door.

## Suggested Review Order

**Fog driven by the day/night cycle**

- Fog mode is a constant that must match Core's saved fog, or builds strip it.
  [`DayNightController.cs:22`](../../Assets/_Game/Scripts/Core/Time/DayNightController.cs#L22)

- Fog on / mode re-applied with the other RenderSettings on every active-scene change.
  [`DayNightController.cs:74`](../../Assets/_Game/Scripts/Core/Time/DayNightController.cs#L74)

- Per-frame colour and density blend, beside the ambient and sky blends.
  [`DayNightController.cs:125`](../../Assets/_Game/Scripts/Core/Time/DayNightController.cs#L125)

- Pure density blend: clamped daylight, NaN = night, never negative.
  [`DayNightMath.cs:65`](../../Assets/_Game/Scripts/Core/Time/DayNightMath.cs#L65)

- Core keeps fog on (Exponential, day values) so build stripping keeps the variants.
  [`Core.unity:17`](../../Assets/_Game/Scenes/Core.unity#L17)

**Volume layering (base → region → interior)**

- Region grade assigned to StartingTown's existing global Volume (priority 0).
  [`StartingTown.unity:123386`](../../Assets/_Game/Scenes/StartingTown.unity#L123386)

- Cellar local Volume: three trigger boxes, priority 1, blend 1.2 m.
  [`StartingTown.unity:181251`](../../Assets/_Game/Scenes/StartingTown.unity#L181251)

- Region grade values: saturation −22, contrast +12, cold/warm split toning.
  [`Look_StartingTown.asset:28`](../../Assets/_Game/Data/Look/Look_StartingTown.asset#L28)

- Cellar values: exposure −1, saturation −10, warm filter (approved on captures).
  [`Look_WarehouseCellar.asset:16`](../../Assets/_Game/Data/Look/Look_WarehouseCellar.asset#L16)

- Grading switched to HDR, the documented pairing with Neutral tonemapping.
  [`PC_RPAsset.asset:79`](../../Assets/Settings/PC_RPAsset.asset#L79)

- Screen-noise defaults made explicit: grain and chromatic aberration at 0.
  [`SampleSceneProfile.asset:63`](../../Assets/Settings/SampleSceneProfile.asset#L63)

**Greyscale readability check**

- Overrides saturation only, so scene exposure and contrast still show.
  [`GreyscaleCheck.cs:47`](../../Assets/_Game/Editor/Rendering/GreyscaleCheck.cs#L47)

- Finds the DontSave Volume outside any scene (Play-mode objects have none).
  [`GreyscaleCheck.cs:76`](../../Assets/_Game/Editor/Rendering/GreyscaleCheck.cs#L76)

**Peripherals**

- Fog tunables with approved values; tooltips carry the build-stripping rule.
  [`DayNightConfigSO.cs:52`](../../Assets/_Game/ScriptableObjects/Config/DayNightConfigSO.cs#L52)

- Density tests for the I/O matrix's day / night / twilight / clamp rows.
  [`DayNightMathTests.cs:114`](../../Assets/Tests/EditMode/DayNightMathTests.cs#L114)
