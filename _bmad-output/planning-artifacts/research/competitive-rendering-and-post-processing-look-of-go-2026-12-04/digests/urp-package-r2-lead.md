# Digest — URP package source check (round 2, lead) — lead, inline

Dimension: D5 (URP translation). Date 2026-12-04. Source: the installed package source of
`com.unity.render-pipelines.universal` 17.6.0 (Unity 6000.6.2f1), read from the local package cache.
Primary source (Unity's shipped code). It answers the round-1 leads on SSR and Surface Cache GI.

## Findings

- Installed URP is version 17.6.0 | package.json of com.unity.render-pipelines.universal | Unity Technologies | 17.6.0 | accessed 2026-12-04 | high | version
- The Volume overrides shipped in 17.6.0 are: Bloom, Channel Mixer, Chromatic Aberration, Color Adjustments, Color Curves, Color Lookup, Depth Of Field, Film Grain, Lens Distortion, Lift Gamma Gain, Motion Blur, Panini Projection, SSAO, Screen Space Lens Flare, Shadows Midtones Highlights, Split Toning, Surface Cache GI, Tonemapping, Vignette, White Balance. There is no Exposure / auto-exposure override and no fog / volumetric override | Runtime/Overrides/ folder listing | Unity Technologies | 17.6.0 | accessed 2026-12-04 | high | feature-availability
- A Screen Space Reflection renderer feature ships in 17.6.0 ("produces realtime reflections without the need for reflection probes"), but its whole source is compiled only under the scripting define `URP_SCREEN_SPACE_REFLECTION`: it is present but off unless the project defines that symbol (preview) | Runtime/RendererFeatures/ScreenSpaceReflectionRendererFeature/ScreenSpaceReflectionRendererFeature.cs | Unity Technologies | 17.6.0 | accessed 2026-12-04 | high | feature-availability
- A Surface Cache Global Illumination renderer feature and a "Lighting/Surface Cache Global Illumination" Volume override (multi-bounce, quality presets) ship in 17.6.0, compiled only under the scripting define `SURFACE_CACHE`, with its resource set marked HideInInspector: hidden / experimental in 6.6 | Runtime/Overrides/SurfaceCacheGIVolumeOverride.cs; Runtime/RendererFeatures/SurfaceCacheGIRendererFeature/SurfaceCacheGIRendererFeature.cs | Unity Technologies | 17.6.0 | accessed 2026-12-04 | high | feature-availability
- Resolves the round-1 contradiction: SSR is testable in 6.6 (matching the staff post's "from 6000.6.0a7"), but only as a define-gated preview; the 6.7 date is the official release target.

## Looked for, not found
- No volumetric fog, height fog volume, physical sky or auto-exposure code in the Overrides or RendererFeatures folders.
- No mention of either preview in the package CHANGELOG.
