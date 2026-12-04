# Digest — D5 URP 17 translation (urp-toolkit, round 1, agent 1)

- **Dimension:** D5: what URP 17 (Unity 6.x) offers for a dark, atmospheric, realistic medieval-fantasy look, compared with UE5 and HDRP
- **Date:** 2026-12-04
- **Sources read:** 9 pages fully fetched. 4 searches; their result snippets are used only for the workaround names and are marked low confidence. 1 fetch failed (the Unity roadmap item returned 404).
- **Tool calls:** 19 of 20

Line format: claim | source URL | publisher | pub_date / doc version | accessed | confidence | class

Source keys used below:
- [EL] https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/effect-list (Unity, Manual 6000.3 LTS)
- [AV] https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/effect-availability-reference (Unity, Manual 6000.3)
- [TM] https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/effect-list/tonemapping (Unity, Manual 6000.3)
- [FC] https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/choose-a-render-pipeline/feature-comparison (Unity, Manual 6000.3 LTS)
- [WN17] https://docs.unity.com/en-us/engine/current/manual/render-pipelines/universal-render-pipeline/urp-whats-new (Unity, "What's new in URP 17", content covers Unity 6.0; served under the 6000.6 selector)
- [WN66] https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity66 (Unity, "New in Unity 6.6", 6000.6)
- [SCGI] https://discussions.unity.com/t/surface-cache-gi-preview/1720494 (Unity Discussions, staff post by rasmusn of the lighting team, 2026-05-20)
- [SSR] https://discussions.unity.com/t/preview-of-screen-space-reflections-for-urp/1721494 (Unity Discussions, staff post by Pema-Malling in an "Official" thread, 2026-05-29)
- [GIB] https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6 (Unity blog, Steven Kent, Product Manager, 2024-07-11)

---

## Q1 — URP 17 Volume post-processing overrides

- URP's built-in Volume overrides are these 18: Bloom, Channel Mixer, Chromatic Aberration, Color Adjustments, Color Curves, Color Lookup (LUT texture), Depth of Field, Film Grain, Lens Distortion, Lift Gamma Gain, Motion Blur, Panini Projection, Screen Space Lens Flare, Shadows Midtones Highlights, Split Toning, Tonemapping, Vignette, White Balance | [EL] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- URP has no Exposure override and no Screen Space Reflection override in its integrated post-processing. Ambient Occlusion is provided as the URP SSAO feature, not as a post override | [AV] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- Tonemapping has three modes: None, Neutral ("range-remapping with minimal impact on color hue & saturation… good starting point for extensive color grading") and ACES ("close approximation of the reference ACES tonemapper… more contrasted… Unity does all the grading operations in the ACES color spaces") | [TM] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- With HDR Output enabled, Tonemapping gains extra properties: for Neutral, a range reduction mode (BT2390 / Reinhard), Hue Shift Amount, paper white and min/max nits; for ACES, presets of 1000, 2000 and 4000 nits | [TM] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- Inconsistency between pages: the feature comparison table lists URP "Color grading: Split Toning" as **No**, while the effect list includes a URP Split Toning override. The effect list is the more specific page, so trust it | [FC] vs [EL] | Unity | 6000.3 | accessed 2026-12-04 | medium | feature-availability
- URP supports HDR rendering and HDR output, the latter on certain devices only | [FC] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- **Not verified this run:** which overrides need HDR enabled (for example the URP asset's "Grading Mode: High Dynamic Range" and Bloom thresholds above 1). None of the pages read states an HDR requirement per override | — | — | — | — | unverified belief | —

## Q2 — Exposure / eye adaptation

- URP has no Auto Exposure. Its integrated solution is marked "No", while HDRP has it (Exposure override set to Automatic) and so does the Built-in PPv2 package | [AV] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- URP exposure: "Supported types: Fixed". HDRP exposure: Fixed, Automatic (eye adaptation), Curve Mapping, Physical Camera and Histogram | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- Neither the URP 17 what's-new page nor the Unity 6.6 what's-new page mentions auto exposure, so nothing shows it was added in 6.1–6.6 | [WN17], [WN66] | Unity | 6.0 / 6000.6 | accessed 2026-12-04 | medium (evidence of absence from two pages) | version
- Unity's public roadmap has an item called "automatic exposure" (activation.unity3d.com/roadmap/221-automatic-exposure). The page returned 404, so its status is unknown | search result only | Unity | n/a | accessed 2026-12-04 | low | version
- Workarounds: no primary source found this run. Two are believed common but were **not evidenced**: (a) a fixed Post Exposure value in Color Adjustments, blended per zone with local Volumes (interiors vs exteriors); (b) a custom render pass that measures average luminance and drives Post Exposure. Asset Store auto-exposure packages show up in search results but none was read | — | — | — | — | unverified belief | workaround

## Q3 — Global illumination and lighting

- URP supports Adaptive Probe Volumes (APV): per-pixel lighting yes, per-vertex lighting yes (HDRP has no per-vertex), disk streaming yes (including a non-compute path for low-end devices) | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- URP 17 (Unity 6.0) added APV Lighting Scenario Blending, APV sky occlusion support and APV disk streaming | [WN17] | Unity | URP 17 / Unity 6.0 | accessed 2026-12-04 | high | version
- Lighting Scenario blending blends baked probe data (for example day and night) at runtime through the `ProbeReferenceVolume` API. It needs one bake per scenario. Sky, lights, fog and reflection probes are not covered and must be updated by your own script | [GIB] | Unity blog | 2024-07-11 | accessed 2026-12-04 | high | feature-availability / workaround
- Sky Occlusion needs only one bake. It stores how much sky each area sees, so sky light colour and intensity can change at runtime, which suits time of day. It only affects sky light, not bounce from the sun or torches. In URP with Skybox ambient mode the ambient probe does not follow the sky: you animate it by hand in Gradient or Color mode | [GIB] | Unity blog | 2024-07-11 | accessed 2026-12-04 | high | feature-availability / workaround
- Realtime GI (Enlighten, precomputed) works in URP, but "Support ends after Unity 6". The blog calls Unity 6 its last supported release | [FC], [GIB] | Unity | 6000.3 / 2024-07-11 | accessed 2026-12-04 | high | version
- URP has no Screen Space GI and no Screen Space Reflections in the 6000.3 table. Both exist in HDRP | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- **Surface Cache GI (SCGI)**, a dynamic diffuse GI that needs no baking (moving geometry, day/night, torches), is in preview and targeted at **6.7 LTS**. It is shown in URP. It uses the UnifiedRayTracing library: hardware ray tracing when available, otherwise a compute fallback (no hardware RT on Metal or Vulkan). It is diffuse-only, meant to be paired with reflection probes or SSR, and positioned as the dynamic alternative to Enlighten and APV scenarios | [SCGI] | Unity Discussions (staff) | 2026-05-20 | accessed 2026-12-04 | high (staff post) for its existence and target; low for the ship date | version
- **URP Screen Space Reflections** is in preview, "aim to ship in Unity 6.7". It traces rays in screen space and falls back to reflection probes or the sky when a ray leaves the screen, and needs no hardware RT. The post says it can be tried in "at least 6000.6.0a7", which conflicts with the 6.7 target. Its availability in a released 6000.6.x build such as 6.6.2f1 is **not verified** | [SSR] | Unity Discussions (staff) | 2026-05-29 | accessed 2026-12-04 | medium | version
- Unity 6.6 adds the **Unity Compute Light Baker** (for SRPs, Unified Ray Tracing API) for lightmaps, light probes and APV data. The Progressive CPU Light Baker is deprecated in its favour, and switching bakers may need retuned settings | [WN66] | Unity | 6000.6 | accessed 2026-12-04 | high | version
- URP SSAO: "Screen Space Ambient Occlusion (Depth or normal)". HDRP has GTAO with multi-bounce and specular occlusion, plus ray-traced AO. Baked AO is also available | [FC], [AV] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- URP light limits per object: in Forward, 1 directional light plus up to 8 per object; in Deferred and Deferred+, unlimited for opaque objects; in Forward+ the per-object limit does not apply. Per camera: 256 on non-mobile platforms (32 on mobile), configurable | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- The maximum number of visible lights can be changed through the URP Config package | [WN17] | Unity | URP 17 | accessed 2026-12-04 | high | workaround
- URP shadows: 1–4 directional cascades (percentage or metres), point-light shadows, PCF Tent 5x5 filtering (no PCSS; HDRP has PCSS), no contact shadows. Shadow resolution up to 8192 for the main and additional lights since URP 17 | [FC], [WN17] | Unity | 6000.3 / URP 17 | accessed 2026-12-04 | high | feature-availability
- URP area lights are baked only (rectangle and disc). It has RGB light cookies, rendering-layer light culling (32 layers), and decals (projector or screen-space, no emissive decals) | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability

## Q4 — Fog and atmosphere

- URP's built-in fog is Linear, Exponential and Exponential Squared, set in the Lighting/Graphics settings. The table has no height-fog row | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- URP has no Volumetric Clouds, no Local Volumetrics (fog volumes) and no fog or atmospheric scattering. HDRP has all three | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- The URP integrated solution has no Fog post effect. HDRP's Fog is a Volume override (not a post effect) | [AV] | Unity | 6000.3 | accessed 2026-12-04 | high | feature-availability
- Neither URP 17 nor Unity 6.6 adds volumetric fog or volumetric lighting: neither what's-new page mentions them | [WN17], [WN66] | Unity | 6.0 / 6000.6 | accessed 2026-12-04 | medium (absence) | version
- Third-party alternatives, named without endorsement and seen only in search results (not read): **CristianQiu "Unity-URP-Volumetric-Light"** (open source; main and additional lights; claims Unity 6 render graph support) https://github.com/CristianQiu/Unity-URP-Volumetric-Light. **sinnwrig "urp-fog-volumes"** (open source, single-bounce raymarched fog) https://github.com/sinnwrig/urp-fog-volumes. Paid Asset Store packages: **HAZE** (volumetric fog & lighting for URP), **Luminate Volumetrics**, **Ethereal URP 2026**, **Volumetric Fog FX**, **Fast Volumetric Area Fog**. Compatibility claims are the vendors' own | search results only | vendors / GitHub | n/a | accessed 2026-12-04 | low | workaround

## Q5 — Sky and time of day

- URP sky options: Procedural Skybox, and the 6-sided or cubemap skybox. **No Physical Sky** (HDRP only). No dedicated HDRI Sky row for URP | [FC] | Unity | 6000.3 LTS | accessed 2026-12-04 | high | feature-availability
- For time of day, APV Sky Occlusion with a hand-animated ambient (Gradient or Color mode) is Unity's documented URP route. Lighting Scenario blending covers baked day/night switches, with sky, fog and reflection probes scripted by you | [GIB] | Unity blog | 2024-07-11 | accessed 2026-12-04 | high | workaround
- **Not verified this run:** day/night grading by blending Volume weights or per-time Volume profiles. This is believed common (it follows from the Volume framework's weight and priority blending), but no source was read for it | — | — | — | — | unverified belief | workaround

## Q6 — Unity 6.x (6.0 → 6.6) URP additions relevant to the look

- URP 17 (6.0) added the render graph system and Render Graph Viewer, STP upscaling, GPU Resident Drawer, GPU occlusion culling, the camera history API (colour and depth history for custom passes, useful for custom temporal effects), alpha in post-processing, the APV additions listed in Q3, 8192 shadow maps and the URP Config package | [WN17] | Unity | URP 17 / 6.0 | accessed 2026-12-04 | high | version
- From 6.2 onward, URP changes are no longer listed on the URP what's-new page but in the general "What's new in Unity" pages | [WN17] | Unity | — | accessed 2026-12-04 | high | version
- 6.6's graphics additions: removal of dynamic batching, a URP Settings Analyzer in Project Auditor, GRD Profiler stats, DXC shader compiler, depth read through input attachment (DX12 and Vulkan), the Unity Compute Light Baker, and Shader Graph preprocessor directives and particle shader graphs. **No new post effect, fog, sky or exposure feature** | [WN66] | Unity | 6000.6 | accessed 2026-12-04 | high | version
- Staff describe SSR as part of "a larger initiative to improve the graphical fidelity of URP", with SSR and SCGI targeted at 6.7 | [SSR], [SCGI] | Unity Discussions (staff) | 2026-05 | accessed 2026-12-04 | medium | version
- **Not read:** the what's-new pages for 6.1, 6.3, 6.4 and 6.5 (a press article, not read, mentions on-tile post-processing and mobile HDR in 6.5) | — | — | — | — | gap | —

---

## URP vs UE5 gaps

| UE5 feature | URP 17 status (Unity 6.3–6.6) | Usual workaround | Cite |
|---|---|---|---|
| Lumen dynamic GI | No SSGI or dynamic GI. Enlighten is still usable but its support ends after Unity 6 | Baked lightmaps / APV, with Lighting Scenario blending or Sky Occlusion for time of day. Surface Cache GI is in preview for 6.7 LTS | [FC], [GIB], [SCGI] |
| Lumen / screen-space reflections | No SSR in URP (6000.3 table) | Reflection probes. URP SSR is in preview for 6.7 | [FC], [SSR] |
| Volumetric fog and light shafts | None. Linear, Exp and Exp2 distance fog only; no local volumetrics or scattering | Third-party render features or assets (CristianQiu, sinnwrig, HAZE, Luminate…) | [FC], search results (low) |
| Eye adaptation (auto exposure) | None. Exposure is "Fixed" only | Manual Post Exposure per Volume or zone, or a custom luminance pass (unverified) | [AV], [FC] |
| Filmic tonemapping | Yes: ACES and Neutral, plus HDR output settings | Use as is, plus a LUT through Color Lookup | [TM], [EL] |
| Physically based sky / atmosphere, volumetric clouds | Procedural or cubemap skybox only. No physical sky or clouds | Skybox shaders or assets; ambient animated by hand in Gradient or Color mode with Sky Occlusion | [FC], [GIB] |
| Many dynamic lights (torches) | Forward+ / Deferred: no per-object limit; 256 visible lights per camera on desktop, configurable | Forward+ or Deferred; raise the limit with the URP Config package | [FC], [WN17] |
| Contact shadows, PCSS soft shadows | None (PCF Tent 5x5 only) | Higher shadow resolution (up to 8192), SSAO | [FC], [WN17] |
| Realtime area lights | Baked only | Bake them; fake with point or spot lights | [FC] |

## Leads

1. **SSR in 6.6.x:** the staff post says SSR can be tried from "6000.6.0a7" but ships in 6.7. Check the 6000.6.x release notes or the Manual 6000.6 for "Screen Space Reflections" before assuming it is absent on 6.6.2f1. [SSR]
2. **Surface Cache GI** (6.7 LTS target) is the most decision-relevant item for torch-lit, day/night interiors without baking. Follow the Manual 6000.7 page `lighting-overview/lighting/surface-cache-gi/set-up` and the forum thread for the release state. [SCGI]
3. **Auto exposure roadmap** item 221 (the Unity roadmap / productboard portal) returned 404. Retry through `unity.com/roadmap` to see its status.
4. **HDR grading mode:** read the URP asset post-processing settings page (6000.3+) to confirm which effects need HDR (Grading Mode HDR, bloom intensities above 1).
5. **Dynamic GI roadmap thread** (discussions.unity.com/t/feedback-request-changes-to-unitys-dynamic-gi-roadmap/1660897): Unity staff on the replacement for Enlighten. Not read.
6. What's-new pages for 6.3, 6.4 and 6.5 (graphics sections) were not read. They may hold URP rendering additions.

## Looked for, not found

- An official URP volumetric fog or volumetric lighting feature in any Unity 6.x release: not found in the 6000.3 comparison table or the URP 17 and 6.6 what's-new pages.
- Official URP auto exposure: not found. The docs say "Fixed" only.
- An official URP physically based sky: not found (HDRP only).
- An official URP screen-space GI: not found. Only a third-party open-source SSGI thread showed up in search.
- A per-override HDR requirement list for URP post-processing: not found on the pages read.
- A primary source for the volume-weight day/night grading workaround: not found this run.
