# CLAUDE.md — Assets/_Game/Scripts/Rendering

> Loaded when Claude accesses files in this folder. Custom URP renderer features.
> Namespace: `Game.Rendering` (compiles into the `Game` assembly, which references
> `Unity.RenderPipelines.Universal.Runtime` + `Unity.RenderPipelines.Core.Runtime`).

---

## What's here

| File | Role |
|------|------|
| `InteractionOutlineFeature` | `ScriptableRendererFeature` registered on `Assets/Settings/PC_Renderer.asset` (after SSAO). Draws a constant-width screen-space outline around renderers on the `Outline` rendering layer — i.e. the focused interactable (`Game.World.InteractionHighlight`). |

Shaders live in `Assets/_Game/Shaders/`:

| Shader | Role |
|--------|------|
| `Hidden/Game/InteractionOutlineMask` | Override material for the mask pass — writes 1 into an R8 mask. `ZWrite Off`, `ZTest LEqual` against the camera depth, so only the visible silhouette counts (no outline through walls). |
| `Hidden/Game/InteractionOutlineComposite` | Full-screen blit (`Blit.hlsl` `Vert`). Samples the mask on 12 directions at `_OutlineWidth` and half of it; colors pixels outside the mask, alpha-blended over camera color. Interior stays clean. Color = global `_InteractionOutlineColor` (`GameConstants.INTERACTION_OUTLINE_COLOR_PROPERTY`, set by `InteractionSystem`). Texel size comes from `_OutlineMaskTexelSize` set in C#. |
| `Game/Water` | Transparent surface of `Water_Volume`. World-space procedural ripples (no texture; scale never stretches them), depth tint, shore foam, refraction, reflection, sun specular, fog. Needs the depth and opaque textures on `PC_RPAsset`. Visible from above only. Tune on `Art/Materials/Water.mat`. |
| `Game/Undergrowth` | Alpha-cut terrain details and fir needles of the designed forest (`Art/Environment/Wilds/`). `_VERTEX_LIGHT` (standing straw and ferns) moves sun, shadow and ambient to the vertices; cost rules: `Editor/World/CLAUDE.md` → Wilds → Forest patch. |

---

## Rules

- **No URP Decal renderer feature.** On the user's Radeon RX Vega (driver 31.0.21925.1001, Windows graphics API
  automatic = D3D12) it lost the GPU device three times (`d3d12: Device failed error (80004005)`, an unrecoverable
  editor crash): twice with decal rendering layers on (also with URP's own `Decal.mat`), once in DBuffer mode without
  them. Ground marks are draped alpha-blended meshes drawn right after the terrain (shader `Game/GroundMark`) instead (`Editor/World/CLAUDE.md` → Camp decals). Ask the user
  before adding the feature back; an untested test would be the editor started with `-force-d3d11`.
- **RenderGraph only** (`RecordRenderGraph`). Do not implement the legacy `Execute` path — URP 17.6 runs RenderGraph.
- **Rendering-layer contract:** the feature's `outlineLayer` and `InteractionConfig.outlineRenderingLayer` must both be `Outline` (TagManager rendering layer index 1, bit `2`). If they diverge, highlighted objects get the bit but nothing draws.
- **Shaders are serialized refs** on the feature (`maskShader`, `compositeShader`) so they ship in builds — never `Shader.Find`. A missing ref logs `GameLog.Error` once in `Create()` and the feature does nothing.
- **Early-out:** the pass is always enqueued (so `requiresIntermediateTexture` doesn't flip camera targets on every focus change), but `RecordRenderGraph` adds no passes unless `InteractionHighlight.AnyHighlighted` — the Frame Debugger shows no `InteractionOutline` passes when nothing is focused, in Play or Edit mode. Preview and Reflection cameras are always skipped.
- The mask shares the camera depth attachment: dimensions and MSAA must match. MSAA is off on `PC_RPAsset`; if it is enabled later, set the mask's `msaaSamples` to match the depth.
- Only renderers whose materials expose `UniversalForward`, `UniversalForwardOnly` or `SRPDefaultUnlit` passes appear in the mask (URP Lit/Unlit are fine).
- Width is in screen pixels (`widthPixels`, default 3) — it gets relatively thinner at 4K. Transparent materials outline their full mesh shape.

---

## Capturing the look (MCP)

**Never render a camera offscreen from `execute_code` in edit mode** (`cam.Render()` into a RenderTexture, or
`RenderPipeline.SubmitRenderRequest`). On the user's Radeon RX Vega (D3D12) the first call returned a garbage image and
the second lost the GPU device (`d3d12: Unrecoverable GPU device error`, editor crash). Capture the look in Play mode
with `manage_camera(action="screenshot")` (ScreenCapture of the game view) instead. Move the player through its
`CharacterController` (disable, set position, enable), aim through `CameraController._yaw` / `_pitch`, change the hour
with `GameClock.SkipTo` — and **check `EditorApplication.isPlaying` before trusting a shot**: any script edit recompiles
and stops Play, after which screenshots show the edit-mode game view (no Core, no day / night, characters in T-pose).

## Verifying in the editor (MCP)

With the editor unfocused, Play mode barely advances frames. To test without focus: drive
`InteractionSystem.Update` via reflection (set `_scanTimer` high first), then render
`Camera.main` into a `RenderTexture` with `cam.Render()` and compare a highlighted vs
non-highlighted frame.
