---
title: 'competitive research: Rendering and post-processing look of Gothic 1 Remake and Of Ash and Steel'
type: 'competitive'
topic: 'Rendering and post-processing look of Gothic 1 Remake and Of Ash and Steel'
decision: 'What to change in the art direction and in-engine look (lighting, post-processing, VFX) of a URP 17 dark medieval RPG to match these games'
source: 'native run'
status: complete
preset: 'standard'
validation: 'normal'
created: '2026-12-04'
updated: '2026-12-04'
claims_verified: 8
claims_unverified: 5
claims_disputed: 1
---

# Competitive research: the look of Gothic 1 Remake and Of Ash and Steel

**Decision this research serves:** what to change in the art direction and in-engine look (lighting,
post-processing, VFX) of a Unity 6.6 / URP 17 dark medieval RPG to get a look in the spirit of these two games.

**Scope note:** the brief named the Of Ash and Steel developer "Fireglow Games". The developer is
**Fire & Frost**, published by tinyBuild [22][23]. All Of Ash and Steel findings refer to that game.

## Executive summary

**What to do.** Build the look on three things the evidence ties to both games' best-received visuals:
**a muted, contrast-forward grade** (recommendation 1), **fog that changes by region and by weather**
(recommendation 2), and **nights dark enough that a torch matters** (recommendation 3). Hold back on screen
noise (grain, vignette, heavy contrast) and keep a brightness floor (recommendations 3 and 4). In URP 17 the
grade and the per-zone variation are fully covered by built-in Volume overrides; **volumetric fog and light
shafts are not**, so fog is the one signature element that needs a third-party or custom solution. Exposure,
global illumination and effects follow in recommendations 5–7.

**The three findings that drive it:**

1. **Reviewers praise the atmosphere and criticise the characters.** Gothic 1 Remake's look is described as
   desaturated and high-contrast, with volumetric fog and haze that vary by region, appear "almost
   everywhere" and make up "a large part of the atmosphere" [2][5][17]. Of Ash and Steel's most-praised
   visual is its lighting through the day/night cycle, at night, in mines and in swamps [30][31]; those
   reviews describe the launch build, before the developers rebuilt its lighting in Update 2.0 [28]. Of Ash
   and Steel is also criticised for faces and character rendering [30][32]; no criticism of Gothic 1
   Remake's characters was found.
2. **Muted turned into murky in both games, and both had to answer for it.** Of Ash and Steel's developers
   admitted that the launch look was "too dull and noisy" and rebuilt global and indoor lighting from scratch
   a year later, aiming for "softer, cleaner" [28]; they also toned down swamp fog and the Red Sky effect,
   then made the Red Sky optional [25][26]. Gothic 1 Remake drew complaints that its neutral palette makes
   the atmosphere "bleed into itself" and camps hard to navigate [10], and demo players reported eye strain
   from visual noise, contrast and vignette [11].
3. **Dark nights split opinion.** Gothic 1 Remake's nights and caves are dark enough that a torch or the
   Light spell is needed [5][6]. PC Games calls this an excellent reinterpretation [5]; PC Gamer says you
   "can barely see even with a torch" (snippet) [7], and players made mods to brighten nights and moonlight
   [13]. None of the patches reviewed changed it [15][16].

**Biggest caveat.** The evidence on **visual effects** is thin: no source describes Gothic 1 Remake's hit
feedback, fire or spell visuals in detail, and Of Ash and Steel's VFX evidence is design intent from the
developers, not descriptions of what appears on screen. Claims about exact grading values (how desaturated,
which LUT) rest on prose descriptions; first-hand screenshots would sharpen them.

## D1: Lighting and rendering

**Gothic 1 Remake** (Alkimia Interactive / THQ Nordic, released 2026-06-05 [1][4]) runs on a modified
Unreal Engine 5.4.3 with **Lumen global illumination and Lumen reflections**, which stay on even at the
lowest preset; virtual shadow maps are used at the top settings [2]. The art director has called real-time
global lighting a major step for the project (low: snippet) [19]. Whether the shipped build uses hardware or
software Lumen is unresolved [3].

**Its nights are very dark:** "you'll need a torch or the Light spell to see anything" [6]; nights and caves
are "schön düster" (properly dark), and the torch is worth carrying [5] (verified: two full-text reviews). A
community mod that controls moonlight and night brightness says it "works with Ultra Dynamic Sky", which
suggests the game's sky and night lighting come from that Unreal asset (low: snippet) [13]. **Weather is
dynamic:** fog drifts through forests and light breaks through the treetops [17], fog rolls off the mines
[18], storms bring dense fog [47], and one reviewer was most impressed by the light and weather effects [48]
(low to medium: snippets). No source describes moonlight colour or how torches light interiors.

**Of Ash and Steel** (Fire & Frost / tinyBuild, released 2025-11-24 [22]) runs on **Unreal Engine 4.27.1**,
according to the developers' own Q&A (high: developer source; a preview's "UE5" contradicts it) [23].
**Reviewers credit its lighting:** "particularly effective lighting through its day and night cycle" [30] and
lighting that carries the mood "especially at night or in dangerous places like mines or swamps" [31]
(medium-high: two reviews agree; one dissenting review says it "rarely produces a dramatic scene" [49]).
Torches are a gameplay light source ("Bring a torch — you'll need it!") [23]. Update 2.0 (2026-11-24)
reworked global and indoor lighting from scratch because the launch look was "too dull and noisy" [28]
(high: developer source).

## D2: Post-processing and colour

**Gothic 1 Remake's grade is desaturated and high-contrast**; the contrast is most visible against the light
and partly attributed to the tonemapping, and the look is "lightly stylised" rather than photoreal [2]. A
preview calls the look "gritty" and wishes for "a little more vibrancy" [9]; CGMagazine calls the palette
neutral [10] (verified: three outlets agree that the look is muted). The **fog accentuates the already strong
contrasts** [2]. The art director describes the look as a "fine line" between realism and dark fantasy, with
Baroque painting as an inspiration (low: snippet) [19].

Release graphics settings expose motion blur, bloom intensity, one colour-correction option and a
post-processing quality slider (covering motion blur, depth of field and sharpening); the guide lists no
vignette, grain, chromatic aberration, contrast or saturation controls [8]. A popular mod removes film grain,
chromatic aberration, vignette, depth of field, bloom and lens flare but leaves eye adaptation and fog alone,
which implies the game ships with the removed effects enabled (low: snippet) [14]. The 2025 demo had
contrast and saturation sliders [11]; whether they survived into release is not settled.

**Of Ash and Steel uses per-biome post-processing**: patches fixed post-processing in the swamps and in the
snow area, reduced swamp fog intensity and the Red Sky effect, and later added a Video-settings toggle to
disable the Red Sky [25][26][27] (high: developer patch notes). One review calls its grade vibrant and "well
colour-graded" (low: one sentence in one review) [33]. After Update 2.0 the developers describe the target
as "warm … softer, cleaner and more pleasant to look at" [28].

## D3: Visual effects

Evidence is thin for both games.

- **Magic.** Of Ash and Steel treats magic as rare by design: "Every use of magical arts is a significant
  event", not "fireballs left and right" [24]; player magic arrives only with the Shattered Faith DLC [29]
  (high: developer intent, not a visual description). Gothic 1 Remake keeps the original's schools of magic;
  a screenshot caption shows an ice wave freezing enemies [20]. No source describes spell colours or
  intensity.
- **Blood and hit feedback.** In Of Ash and Steel, "blood remains on both the enemy and the player" [24]
  (high). Nothing was found on Gothic 1 Remake's blood, sparks, camera shake or hit flashes.
- **Fire and torches.** Of Ash and Steel's thrown torches keep burning on the ground and can be picked up
  [25]. Nothing describes either game's flames, embers or smoke.
- **Weather and fog as effects.** See D1 (Gothic 1 Remake weather) and D2 (Of Ash and Steel swamp fog).

## D4: How players and critics received the look

| Game | Praised | Criticised |
|---|---|---|
| Gothic 1 Remake | Atmosphere kept from the 2001 original ("looks like Gothic, feels like Gothic") [4][21]; fog, haze and dark nights [5]; light and weather [17] | Nights too dark even with a torch [7][13]; neutral palette hurts navigation [10]; "doesn't look very advanced … like fan-made remakes" (preview) [9]; demo eye strain from noise, contrast and vignette [11]; characters silhouetted in daylight by the exposure (low: one snippet) [12]; GPU cost not always justified by the image [8] |
| Of Ash and Steel | Lighting through day/night, at night, in mines and swamps (launch build) [30][31]; wind-animated grass [34] | Faces and character models [30][32]; generic, barren environments [32]; launch look "too dull and noisy" (developers' own words) [28] |

Steam reception (accessed 2026-12-04): Gothic 1 Remake Very Positive (85%) [4]; Of Ash and Steel Mixed (58%),
with crashes and save corruption, not visuals, dominating negative reviews [33].

## D5: Translating it to URP 17 (Unity 6.6)

The project runs URP **17.6.0** (read from the installed package) [44]. Fog evidence for both games is in D1
and D2.

- **Grading: fully covered.** URP's Volume overrides include Tonemapping (None, Neutral, ACES), Color
  Adjustments (with Post Exposure), Split Toning, Color Lookup (LUT), Bloom, Vignette, Film Grain, Chromatic
  Aberration, Depth of Field and Motion Blur, and others [35][44] (verified: docs and package source).
  Neutral tonemapping is the documented starting point for extensive grading; ACES has more contrast [37].
- **Exposure: fixed only.** URP has no auto-exposure or eye adaptation; exposure is "Fixed" [36][38], and
  17.6.0 ships no Exposure override [44] (verified). Exposure for interiors, exteriors and caves must be set
  by hand, for example through Post Exposure in local Volumes (unverified: no source read for this
  workaround).
- **Fog: the main gap.** URP has linear, exponential and exponential-squared distance fog only: no volumetric
  fog, local fog volumes, light shafts or atmospheric scattering [38], and no 6.x release added them
  [39][40][44] (verified). Third-party options exist (open-source CristianQiu URP-Volumetric-Light,
  sinnwrig urp-fog-volumes; paid HAZE, Luminate and others), seen only in search results [45][46] (low:
  compatibility unverified).
- **GI today (6.6).** URP's documented route is baked lighting with Adaptive Probe Volumes: Lighting Scenario
  blending for baked day/night, or Sky Occlusion for time of day, with ambient lighting animated by hand
  [39][43]. Enlighten realtime GI support ends after Unity 6 [38][43].
- **GI and reflection previews (6.7 target).** **Surface Cache GI** (dynamic diffuse GI, aimed at day/night
  and torches, the closest to Lumen) and **Screen Space Reflections** are in previews announced by Unity staff
  for Unity 6.7 [41][42]; both ship in 17.6.0 but compile only behind the scripting defines `SURFACE_CACHE`
  and `URP_SCREEN_SPACE_REFLECTION` [44] (verified).
- **Many torches.** Forward+ and Deferred have no per-object light limit; 256 visible lights per camera on
  desktop, raisable through the URP Config package [38][39]. Shadows are PCF only, no PCSS or contact shadows
  [38].
- **Sky.** Procedural or cubemap skybox only; no physical sky or volumetric clouds [38].

## Cross-dimension insights

1. **The signature element is the one URP lacks.** The most-cited ingredient of Gothic 1 Remake's
   atmosphere is volumetric fog and haze [2][5], and it is exactly the feature URP 17 does not ship [38][44].
   Grading, per-zone variation and dark nights are all reachable with built-in tools; fog is where custom
   work or a third-party dependency goes.
2. **Atmosphere is cheap leverage; characters are expensive risk.** Lighting and atmosphere drew the praise
   and characters the criticism [2][30][32]. For a solo URP project, grading, fog and light placement return
   more perceived quality per hour than character fidelity.
3. **Fixed exposure is a constraint and a protection.** URP's lack of eye adaptation [36] means interiors and
   caves need hand-set exposure, but it also avoids the daylight-silhouette artefact reported for Gothic 1
   Remake (low: one snippet) [12].
4. **Both developers tuned atmosphere per zone; Of Ash and Steel then had to retune it.** Per-biome
   post-processing and fog in Of Ash and Steel were adjusted in four patches [25][26][27][28]; Gothic 1
   Remake varies fog by region [2] and none of the patches reviewed retuned it [15]. Per-zone Volume profiles
   should be designed to be tuned late.

## Contrary evidence

No dedicated counter-evidence (red-team) pass ran for this research. Dissent found during research is
reported where it applies: Gothic 1 Remake's visuals called "absolutely stunning" [6] against "doesn't look
very advanced" [9]; its dark nights praised [5] against "barely see even with a torch" [7]; Of Ash and
Steel's lighting praised [30][31] against "rarely produces a dramatic scene" [49].

## Recommendations

In priority order. Each feeds the GDD's *Art and Audio Direction* section (through a `gds-gdd` update), then a
new in-engine look section in `Assets/_Game/Art/ART_DIRECTION.md`, then a `gds-quick-dev` spec for the Volume
profiles and fog.

1. **Grade: muted and contrast-forward, but with a readable value range.** Neutral tonemapping as the base,
   desaturation and split toning toward warm firelight and cold shadows, a LUT once the look settles. Keep a
   minimum value contrast between paths, doors and backgrounds so the palette does not "bleed into itself".
   *Basis: verified (muted grade [2][9][10]); the readability risk rests on one review [10] and the Of Ash
   and Steel rework [28].*
2. **Make fog the signature, per region and per weather, and budget for it.** Evaluate a volumetric fog or
   light-shaft feature (open-source first) against URP's distance fog plus local Volumes. Give each region its
   own fog and grade profile, and keep fog density tunable late. The same per-zone Volumes carry exposure
   (recommendation 5). *Basis: verified for Gothic's fog [2][5]; third-party options are low confidence
   [45][46].*
3. **Dark nights where the torch matters, with a floor.** Keep moonlight just bright enough to read terrain
   silhouettes, make torches and light spells the real light source, and ship brightness and night-brightness
   options. *Basis: verified darkness [5][6]; reception disputed [5][7], so a floor plus an option hedges
   both sides.*
4. **Go light on screen noise and give toggles.** Low or no film grain, chromatic aberration and heavy
   vignette by default; toggles for motion blur, depth of field, grain, vignette and bloom intensity.
   *Basis: medium (demo eye-strain thread [11], Of Ash and Steel "noisy" admission [28], Gothic's settings
   [8] and mods [14]).*
5. **Exposure by hand.** In the per-zone Volumes of recommendation 2, give each interior, cave and mine its own
   Post Exposure and grade. *Basis: URP fixed exposure verified [36][44]; the workaround itself is
   unverified.*
6. **GI: build on baked APV today; watch Surface Cache GI.** Do not build on the define-gated previews in
   6.6; re-evaluate Surface Cache GI and SSR when Unity 6.7 ships them. *Basis: verified [41][42][44].*
7. **Restrained effects.** Rare, weighty magic (already in the project's art direction), persistent blood,
   weather that drives fog. *Basis: Of Ash and Steel design intent only [24]; Gothic VFX not evidenced.*

## Open questions

Ordered by the recommendation each would change.

- **How dark "dark" is in numbers** (night exposure, moonlight intensity) for either game (recommendation 3).
  To resolve: measure the luminance of first-hand screenshots.
- **Of Ash and Steel before and after Update 2.0** (recommendation 1). To resolve: the anniversary post's
  screenshots and photo-mode community shots [28].
- **URP workarounds for exposure and day/night grading**, and which overrides need HDR grading mode
  (recommendation 5). To resolve: Unity URP asset documentation and a quick test in the project.
- **How Gothic 1 Remake's spells, fire and hit feedback look** (recommendation 7). No text source describes
  them. To resolve: capture or collect screenshots and clips and review them first-hand.
- **Whether Gothic 1 Remake uses Ultra Dynamic Sky** and what its vanilla night values are [13]. To resolve:
  the Nexus mod pages (they blocked automated retrieval) or the game's modkit.
- **Alkimia's stated lighting intent (Baroque chiaroscuro)** in full text [19]. To resolve: the Gamereactor
  and PCGH interview articles.

## Source appendix

| # | Claim / finding it supports | Publisher | Pub date | Accessed | Confidence |
|---|---|---|---|---|---|
| [1] | Gothic 1 Remake release, developer, publisher, UE5 | [THQ Nordic](https://thqnordic.com/news/gothic-1-remake-is-out-now-welcome-to-the-colony) | 2026-06-05 | 2026-12-04 | high |
| [2] | UE 5.4.3, Lumen GI/reflections, VSM, volumetric fog almost everywhere by region, desaturated high-contrast grade, settings | [PC Games Hardware](https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Release-Review-Prozessor-Grafikkarten-Benchmarks-Linux-1540130/2/) | 2026-06-10 | 2026-12-04 | high |
| [3] | Demo analysis; hardware vs software Lumen unresolved | [PC Games Hardware](https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Demo-Gameplay-Release-Benchmark-Unreal-Engine-5-1466282/2/) | 2025-02-21 | 2026-12-04 | medium |
| [4] | Gothic 1 Remake store page, Steam rating, "looks like Gothic" quote | [Steam](https://store.steampowered.com/app/1297900/Gothic_1_Remake/) | live | 2026-12-04 | high |
| [5] | Dark nights and caves, torch worth carrying, haze and fog, swamp light shafts | [PC Games](https://www.pcgames.de/Gothic-Remake-Spiel-73829/Tests/review-wertung-fazit-minental-khorinis-1539846/) | 2026-06-05 | 2026-12-04 | high |
| [6] | Nights need a torch or the Light spell; "absolutely stunning" | [Into Indie Games](https://intoindiegames.com/reviews/gothic-1-remake-review/) | 2026-06-15 | 2026-12-04 | medium |
| [7] | "Barely see even with a torch" (snippet) | [PC Gamer](https://pcgamer.com/games/rpg/gothic-1-remake-review) | 2026-06 | 2026-12-04 | medium |
| [8] | Release settings list; cost not always justified | [Wccftech](https://wccftech.com/how-to/gothic-1-remake-pc-performance-analysis-tuning-guide-how-to-get-the-best-experience-on-pc/) | 2026-06-29 | 2026-12-04 | high |
| [9] | Gritty, muted look, "like fan-made remakes" (preview build) | [Wccftech](https://wccftech.com/gothic-1-remake-preserves-the-originals-soul-in-unreal-engine-5-but-the-first-hours-will-divide-players/) | 2026-05-07 | 2026-12-04 | medium |
| [10] | Neutral palette bleeds, hard navigation | [CGMagazine](https://www.cgmagonline.com/review/gothic-1-remake-review/) | 2026-06-12 | 2026-12-04 | medium |
| [11] | Demo sliders; eye strain from noise, contrast, vignette | [Steam Community](https://steamcommunity.com/app/1297900/discussions/0/598519626423386186) | 2025-02-25 | 2026-12-04 | low |
| [12] | Daylight silhouette from exposure (snippet) | [Way Too Many Games](https://waytoomany.games/2026/06/11/review-gothic-remake/) | 2026-06-11 | 2026-12-04 | low |
| [13] | Night/moonlight brightness mod; Ultra Dynamic Sky (snippet) | [Nexus Mods](https://www.nexusmods.com/gothic1remake/mods/334) | n.d. | 2026-12-04 | low |
| [14] | Post-process mod removes grain, CA, vignette; leaves eye adaptation, fog (snippet) | [Nexus Mods](https://www.nexusmods.com/gothic1remake/mods/12) | n.d. | 2026-12-04 | low |
| [15] | Official changelogs 1.0.1 / 1.0.4 / 1.0.5: no lighting or grading change | [Alkimia / THQ Nordic](https://files.gothic-game.com/changelogs/G1R_Patch_1.0.5.txt) | 2026-06 to 2026-08 | 2026-12-04 | high |
| [16] | Patch timeline to 1.1 | [wikily.gg](https://wikily.gg/gothic-1-remake/patches) | live | 2026-12-04 | medium |
| [17] | Fog through forests, light through canopies, storms (snippet) | [GIGA](https://www.giga.de/games/gothic-remake-im-test-auch-ohne-nostalgiebrille-einen-blick-wert--01KV5SSDDXFY0MR8XM559PQ1J1) | 2026-06 | 2026-12-04 | low |
| [18] | Volumetric fog off the mines, reactive weather (snippet) | [Root Nation](https://root-nation.com/en/games-en/games-review-en/en-gothic-1-remake-review/) | n.d. | 2026-12-04 | low |
| [19] | Art director: real-time GI, realism vs dark fantasy, Baroque (snippet) | [Gamereactor](https://www.gamereactor.eu/how-baroque-painting-and-walt-disney-became-the-main-inspiration-for-gothic-remake-1453763/) | n.d. | 2026-12-04 | low |
| [20] | Spell schools; ice wave caption | [PC Games](https://www.pcgames.de/Gothic-Remake-Spiel-73829/Specials/vergleich-original-neuauflage-grafik-gameplay-sprachausgabe-1545116/4/) | 2026-06-13 | 2026-12-04 | medium |
| [21] | Atmosphere first-rate (snippet) | [Notebookcheck](https://www.notebookcheck.net/Pure-nostalgia-with-modern-tech-Gothic-1-Remake-reviewed.1319388.0.html) | 2026-06 | 2026-12-04 | low |
| [22] | Of Ash and Steel developer, publisher, release, Steam rating | [Steam](https://store.steampowered.com/app/2893820/Of_Ash_and_Steel/) | live | 2026-12-04 | high |
| [23] | Q&A №2: Unreal Engine 4.27.1; torches in crypts | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2024-12-06 | 2026-12-04 | high |
| [24] | Q&A №3: magic rare and significant; persistent blood | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2024-12-13 | 2026-12-04 | high |
| [25] | Patch 1.05: red sky and swamp fog reduced, swamp post-processing fixed, thrown torches | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2025-12-19 | 2026-12-04 | high |
| [26] | Update 1.07: red sky toggle in Video settings | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2026-04-27 | 2026-12-04 | high |
| [27] | Patch 1.08: snow-area post-processing fix | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2026-07-09 | 2026-12-04 | high |
| [28] | Update 2.0: launch look "too dull and noisy", lighting rebuilt, "softer, cleaner" | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2026-11-24 | 2026-12-04 | high |
| [29] | Shattered Faith DLC: first player magic | [Fire & Frost (Steam news)](https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820) | 2026-09-14 | 2026-12-04 | high |
| [30] | Lighting through day/night praised; faces panned | [COGconnected](https://cogconnected.com/review/of-ash-and-steel-review/) | 2025-11-21 | 2026-12-04 | medium |
| [31] | Lighting at night, in mines and swamps | [GamesCreed](https://www.gamescreed.com/reviews/of-ash-and-steel-review) | 2025-11-27 | 2026-12-04 | medium |
| [32] | Generic, barren environments; facial animation | [GamingBolt](https://gamingbolt.com/of-ash-and-steel-review-gothic-at-home) | 2025-11-25 | 2026-12-04 | medium |
| [33] | "Well colour-graded"; crashes dominate | [AltChar](https://www.altchar.com/reviews/of-ash-and-steel-review-ambitious-low-fantasy-rpg-undone-by-game-breaking-crashes-ak1VD4j9qSx8) | 2025-11-26 | 2026-12-04 | low |
| [34] | Wind-animated grass | [Steam Deck HQ](https://steamdeckhq.com/game-reviews/of-ash-and-steel/) | 2025-12-04 | 2026-12-04 | medium |
| [35] | URP Volume override list | [Unity Manual 6000.3](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/effect-list) | 6000.3 | 2026-12-04 | high |
| [36] | URP has no auto exposure | [Unity Manual 6000.3](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/effect-availability-reference) | 6000.3 | 2026-12-04 | high |
| [37] | Tonemapping modes Neutral vs ACES | [Unity Manual 6000.3](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/effect-list/tonemapping) | 6000.3 | 2026-12-04 | high |
| [38] | URP vs HDRP: fixed exposure, no volumetric fog, sky, lights, shadows, Enlighten end | [Unity Manual 6000.3](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/choose-a-render-pipeline/feature-comparison) | 6000.3 | 2026-12-04 | high |
| [39] | URP 17 additions: APV scenario blending, sky occlusion, URP Config | [Unity Manual](https://docs.unity.com/en-us/engine/current/manual/render-pipelines/universal-render-pipeline/urp-whats-new) | URP 17 | 2026-12-04 | high |
| [40] | Unity 6.6: no new post, fog, sky or exposure feature | [Unity Manual 6000.6](https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity66) | 6000.6 | 2026-12-04 | high |
| [41] | Surface Cache GI preview, 6.7 LTS target | [Unity Discussions (staff)](https://discussions.unity.com/t/surface-cache-gi-preview/1720494) | 2026-05-20 | 2026-12-04 | high |
| [42] | URP SSR preview, 6.7 target | [Unity Discussions (staff)](https://discussions.unity.com/t/preview-of-screen-space-reflections-for-urp/1721494) | 2026-05-29 | 2026-12-04 | medium |
| [43] | APV scenarios, sky occlusion, Enlighten end | [Unity Blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6) | 2024-07-11 | 2026-12-04 | high |
| [44] | Installed URP 17.6.0: override list, no exposure or fog, SSR and Surface Cache GI define-gated | [Unity Technologies, URP 17.6.0 package source (local package cache)](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.6/manual/index.html) | 17.6.0 | 2026-12-04 | high |
| [45] | Open-source URP volumetric light (search result only) | [GitHub, CristianQiu](https://github.com/CristianQiu/Unity-URP-Volumetric-Light) | n.d. | 2026-12-04 | low |
| [46] | Open-source URP fog volumes (search result only) | [GitHub, sinnwrig](https://github.com/sinnwrig/urp-fog-volumes) | n.d. | 2026-12-04 | low |
| [47] | Rain and storms bring dense fog (snippet) | [Well Played](https://www.well-played.com.au/?p=453709) | 2026-06 | 2026-12-04 | low |
| [48] | Light and weather effects most impressive, storm in the Minental (snippet) | [GamePro](https://www.gamepro.de/artikel/gothic-remake-test,3454092.html) | 2026-06 | 2026-12-04 | low |
| [49] | Lighting "rarely produces a dramatic or atmospheric scene" (snippet) | [The Geek Games](https://thegeek.games/?p=120980) | 2025-11 | 2026-12-04 | low |

## Staleness map

Computed by `recon_kit.py staleness` from publication dates. Windows (months): look 12, reception 12,
settings and patches 3, engine 12, URP features 6, URP previews 3.

| Claim | Class | Published | Re-check by | Note |
|---|---|---|---|---|
| Of Ash and Steel runs UE 4.27.1 | engine | 2024-12-06 | 2025-12-06 | Past window; no later source says UE5 |
| Of Ash and Steel per-biome post-processing patches | settings | 2025-12-19 | 2026-03-19 | Past window; superseded in part by Update 2.0 |
| URP SSR and Surface Cache GI previews (6.7 target) | urp-preview | 2026-05-29 | 2026-08-29 | Past window by post date; confirmed still define-gated in 17.6.0 on 2026-12-04 |
| Of Ash and Steel lighting praised | reception | 2025-11-21 | 2026-11-21 | Past window; predates the Update 2.0 relight |
| Gothic 1 Remake settings and no visual patch | settings | 2026-08-27 | 2026-11-27 | Past window; patch index checked to 1.1 (2026-11-04) |
| Of Ash and Steel Update 2.0 relight | settings | 2026-11-24 | 2027-02-24 | |
| URP 17.6 grading overrides, no exposure, no volumetric fog | urp-feature | 2026-12-04 | 2027-06-04 | Re-check when Unity 6.7 ships |
| Gothic 1 Remake reception of dark nights | reception | 2026-06-05 | 2027-06-05 | |
| Gothic 1 Remake fog, grade, night darkness | look | 2026-06-10 | 2027-06-10 | |
| Gothic 1 Remake UE 5.4.3 + Lumen | engine | 2026-06-10 | 2027-06-10 | |

Earliest re-check: **2025-12-06** (already past). The practical first re-check is **Unity 6.7's release**, which
decides recommendation 6 (Surface Cache GI, SSR) and may change the fog and exposure gaps.
