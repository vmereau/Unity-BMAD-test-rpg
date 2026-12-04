# Digest: grading-reception-r1-1

- **Dimensions covered:** D2 (post-processing and colour), D4 (how players and critics received the look)
- **Date:** 2026-12-04
- **Sources:** 7 pages read in full (Steam store x2, PCGH tech test, CGMagazine, one Steam discussion thread, GamingBolt, AltChar). 4 fetches failed: PC Gamer review (body truncated), Nexus Mods (403), 3DNews (401), Game8 (403). About 12 further claims rest only on search-result snippets and are marked `[snippet]`, with confidence capped at medium.
- **Budget:** 20 tool calls used. The research stopped because the budget ran out, not because the questions were answered.

## Game facts

| Fact | Value | Source |
|---|---|---|
| Title | **Gothic 1 Remake** (the German press also writes "Gothic Remake") | https://store.steampowered.com/app/1297900/Gothic_1_Remake/ (Valve store page, accessed 2026-12-04) |
| Developer / publisher | Alkimia Interactive. Published by Alkimia Interactive and THQ Nordic. | same |
| Release | Released 2026-06-05 (full release, not early access). A demo is available. The "Nyras Prologue" demo was out by February 2025. | Steam page. GamingOnLinux 2026-02 announced the June date `[snippet]`. |
| Engine | Unreal Engine 5.4.3, modified by Alkimia, with PSO precaching back-ported from UE 5.7 | https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Release-Review-Prozessor-Grafikkarten-Benchmarks-Linux-1540130/2/ (PCGH, 2026-06-10) |
| Steam reviews | All English: Very Positive, 85% of 8,488. Last 30 days: Very Positive, 94% of 2,052. | Steam page, accessed 2026-12-04 |
| Title | **Of Ash and Steel** | https://store.steampowered.com/app/2893820/Of_Ash_and_Steel/ |
| Developer / publisher | **Fire & Frost** (not "Fireglow Games" as the brief says). Publisher: tinyBuild. | Steam page, accessed 2026-12-04 |
| Release | Released 2025-11-24. The store page does not mention early access. A demo existed before launch (Steam demo app 3708420). | Steam page |
| Engine | Unreal Engine 4 | https://www.altchar.com/reviews/of-ash-and-steel-review-ambitious-low-fantasy-rpg-undone-by-game-breaking-crashes-ak1VD4j9qSx8 (AltChar, 2025-11-26). One source only. |
| Steam reviews | All English: Mixed, 58% of 1,484. Last 30 days: Mostly Positive, 77% of 79. | Steam page, accessed 2026-12-04 |
| Minimum / recommended specs | GTX 1070 / RX 5700 XT minimum; RTX 2080 / RX 6700 recommended; DX12; SSD required | Steam page |

## Findings: Gothic 1 Remake

### D2: Grading and post-processing

- The look is desaturated and high-contrast, most visible against the light, which PCGH puts down partly to the tone mapping. The graphics are slightly stylised, not aimed at realism. | https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Release-Review-Prozessor-Grafikkarten-Benchmarks-Linux-1540130/2/ | PC Games Hardware | 2026-06-10 | accessed 2026-12-04 | medium (one outlet, but a tech-specialist one) | grading | release build
- Volumetric fog is nearly everywhere and varies by region: ground fog in forests and hollows, damp haze in the swamp, dark plumes in the orc lands. God rays come with it. PCGH: "nahezu allgegenwärtig und machen einen Großteil der Atmosphäre aus" ("almost everywhere, and they make up a large part of the atmosphere"). | same PCGH URL | PCGH | 2026-06-10 | accessed 2026-12-04 | medium | grading / post-fx | release build
- Lighting is Lumen GI with Lumen reflections, which stay on even at the Low preset (only their resolution drops). The developers appear to have tuned Lumen by hand. The top preset, "Alkimia Overdrive" (labelled experimental), adds finer shadows, higher-resolution fog raymarching and more complex GI. Virtual Shadow Maps are used. | same PCGH URL | PCGH | 2026-06-10 | accessed 2026-12-04 | medium | post-fx | release build
- The release graphics menu, per the PCGH table, has view distance, AA, shadows, global illumination, reflections, **post-processing quality** (a single scalability slider, about 2% performance cost), textures, effects, vegetation, shading, landscape and wind. Presets: Low / Medium / High / Gothic (very high) / Alkimia Overdrive. PCGH did not list separate toggles for motion blur, DOF, grain, CA, vignette or bloom. Absent from the article is not proof they are absent from the game. | same PCGH URL | PCGH | 2026-06-10 | accessed 2026-12-04 | medium | settings | release build
- In the **2025 demo (Nyras Prologue)**, players report a motion blur on/off toggle, a contrast slider, a saturation slider, brightness and gamma, and an object-outline option (Settings > Game). One player's fix was contrast about -25 and saturation +10 "to restore colours". Another blamed **vignetting** and the high contrast between bright and dark areas, and suggested changing auto-exposure. | https://steamcommunity.com/app/1297900/discussions/0/598519626423386186 | Steam Community (players) | 2025-02-25 | accessed 2026-12-04 | low (player voice, demo build) | settings / grading | **demo build, not release**
- Patch 1.0.2 (2026-06-19) is headlined as adding "graphical modes", probably the console performance and quality modes. GamePro reports a second console patch allowing more than 30 fps. | https://mp1st.com/title-updates-and-patches/gothic-1-remake-update-1-000-007-balance-changes-on-june-19-via-version-1-0-2 | MP1st | 2026-06-19 | accessed 2026-12-04 | low `[snippet]` | patch
- Feature Update 1 (build 1.000.017, around October 2026) added a Photo Mode. | https://mp1st.com/title-updates-and-patches/gothic-1-remake-update-1-000-017-released-photo-mode | MP1st | 2026-10 | accessed 2026-12-04 | low `[snippet]` | patch
- Nights use **Ultra Dynamic Sky**, a third-party UE sky and weather asset, according to a Nexus mod that gives "full control over nighttime brightness" and a separate moonlight intensity. | https://www.nexusmods.com/gothic1remake/mods/334 | Nexus Mods | n.d. | accessed 2026-12-04 | low `[snippet]`, page returned 403 | post-fx / reception | release build

### D4: Reception of the look

- **Night darkness:** PC Gamer's review says night is so dark you can barely see even with a torch, and you have to put the torch away to do almost anything. | https://pcgamer.com/games/rpg/gothic-1-remake-review | PC Gamer | 2026-06 | accessed 2026-12-04 | medium `[snippet]`, the fetch returned no body | reception | release build
- **Night darkness, second signal:** a Nexus mod exists specifically to raise night brightness and moonlight. Demand for that fix supports PC Gamer's complaint. | Nexus mod above | Nexus Mods | n.d. | accessed 2026-12-04 | low to medium. Together with PC Gamer this makes two independent signals that nights are too dark for some players. | reception | release build
- **Exposure and lighting artefacts:** a camera move can turn the hero and the foreground into a black silhouette in broad daylight ("bizarre" lighting behaviour). | https://waytoomany.games/2026/06/11/review-gothic-remake/ | Way Too Many Games | 2026-06-11 | accessed 2026-12-04 | low `[snippet]`, one source | reception | release build. This points to eye adaptation and auto-exposure reacting to the sky or backlight.
- **Visual noise, contrast and eye strain:** a 27-reply thread, with several unrelated posters agreeing, reports headaches and dizziness. Their explanations: "absurd amount of visual noise", distant objects washed out and blending together, strong bright/dark contrast plus vignette, a game too dark that the brightness and gamma sliders barely fix, and a request for a "flatter" option. A moderator answered only "try different settings". | https://steamcommunity.com/app/1297900/discussions/0/598519626423386186 | Steam Community | 2025-02-25 | accessed 2026-12-04 | low to medium (many posters, but one thread and the demo build) | reception | **demo build**
- **Readability:** CGMagazine says the "neutral palette forces the atmosphere to bleed into itself". Navigating the Swamp Camp is "an absolute nightmare" and the camps need "a big EXIT sign". The same review says the game "looks better than ever" and calls the world its strongest feature. Score 6. | https://www.cgmagonline.com/review/gothic-1-remake-review/ | CGMagazine | 2026-06-12 | accessed 2026-12-04 | medium | reception | release build
- **Atmosphere kept (praise):** the Steam store quotes a reviewer: "it looks like Gothic, it feels like Gothic". Notebookcheck calls the atmosphere first-rate (flora, fauna, weather, day/night). Digitally Downloaded says it looks like a true dark fantasy setting with better atmosphere. Game Informer calls it "faithful and fresh" but says pervasive technical and performance issues are its worst part. | Steam page; https://www.notebookcheck.net/Pure-nostalgia-with-modern-tech-Gothic-1-Remake-reviewed.1319388.0.html ; https://gameinformer.com/review/gothic-1-remake/restoring-a-relic (2026-06-12) | various | 2026-06 | accessed 2026-12-04 | medium (several independent outlets, but snippets only apart from Steam) | reception | release build
- **Atmosphere diluted (dissent):** Gamereactor argues that the new approach may dilute the original's immersive atmosphere. | https://www.gamereactor.eu/gothic-remake-the-return-of-an-rpg-that-makes-perfect-sense-1427323/ | Gamereactor | 2026-06 | accessed 2026-12-04 | low `[snippet]`. Why it says so was not retrieved. | reception
- **Performance against visuals:** PCGH says the game runs remarkably smoothly with rare traversal stutter but is GPU-heavy, and the Low and Medium presets save little. One player reported 35 fps at 4K max on an RTX 5090 (demo). | PCGH URL; Steam thread | 2026-06-10 / 2025-02 | accessed 2026-12-04 | medium / low | reception

## Findings: Of Ash and Steel

### D2: Grading and post-processing

- AltChar: "UE4 has all the vibrance and colour grading needed to make this game shine". The visuals are "just the sweet spot for these types of games". This suggests a fairly vibrant grade, not a heavily desaturated one. | https://www.altchar.com/reviews/of-ash-and-steel-review-ambitious-low-fantasy-rpg-undone-by-game-breaking-crashes-ak1VD4j9qSx8 | AltChar | 2025-11-26 | accessed 2026-12-04 | low (one sentence, one outlet) | grading | launch build
- NoobFeed credits the lighting and day/night cycle with making some scenes attractive. Another review says lighting rarely forms a genuinely dramatic or atmospheric scene. | https://noobfeed.com/reviews/of-ash-and-steel-review | NoobFeed | 2025-11/12 | accessed 2026-12-04 | low `[snippet]` | grading / reception
- No graphics settings list, post-effect toggle or grading description was found for this game (see "Looked for, not found").

### D4: Reception of the look

- **Dated look:** Game8 says it is "not a good-looking game" and reminiscent of PS3-era RPGs, scoring visuals 5 or 6 (the review is inconsistent). | https://game8.co/articles/reviews/of-ash-and-steel-review | Game8 | 2025-11 | accessed 2026-12-04 | low `[snippet]`, fetch returned 403 | reception | launch build
- **Acceptable but generic:** GamingBolt says "it doesn't look too bad at all", but environments feel "overtly barren" and "generic". Facial animation "take[s] away from the immersion quite extensively". Floating sleeping bodies. Score 6/10. | https://gamingbolt.com/of-ash-and-steel-review-gothic-at-home | GamingBolt | 2025-11-25 | accessed 2026-12-04 | medium | reception | launch build
- **Faces and hair:** another review describes hair as wispy translucent threads. NoobFeed calls the environments bland but the area with the most potential. | search snippets (NoobFeed / unnamed) | 2025-11/12 | accessed 2026-12-04 | low `[snippet]` | reception
- **Expectations gap:** before launch, PCGamesN called it a "stunning fantasy RPG with The Witcher energy" that looked amazing in the trailer and screenshots. The search engine's summary inferred that the released visuals fell short; that inference is unverified. | https://www.pcgamesn.com/of-ash-and-steel/fantasy-rpg-reveal | PCGamesN | pre-launch | accessed 2026-12-04 | low | reception
- **Performance and cost:** Steam Deck HQ rated it 0/5, "unplayable", likely because of high RAM and VRAM use. AltChar saw no stutter on an RTX 4070 with everything maxed, apart from entering town once. Crashes and save corruption dominate the negative reviews, not the visuals. | https://steamdeckhq.com/game-reviews/of-ash-and-steel/ ; AltChar URL ; https://intoindiegames.com/features/news/of-ash-and-steel-launched-to-over-6k-concurrent-players-on-steam-with-mixed-reviews/ | various | 2025-11/12 | accessed 2026-12-04 | medium | reception

## Leads

1. **Brief correction:** the Of Ash and Steel developer is **Fire & Frost**, published by tinyBuild, on UE4 (AltChar, one source). It is not "Fireglow Games". Worth checking a second source for the engine.
2. **Gothic 1 Remake's release options menu:** check whether the demo's contrast and saturation sliders, motion blur toggle and vignette survived into the release build. Read a PC settings guide or patch notes 1.0.1 to 1.1 (the changelog files are listed at https://wikily.gg/gothic-1-remake/patches and files.gothic-game.com).
3. **Ultra Dynamic Sky in Gothic 1 Remake:** if confirmed, the night look comes from an off-the-shelf sky asset plus Lumen. Night darkness is the recurring complaint (PC Gamer plus the Nexus mod). Check whether any patch raised the night brightness floor or moonlight.
4. **Auto-exposure silhouetting** (Way Too Many Games) and **vignette or contrast eye strain** (demo thread) are concrete things to avoid. Check whether the release-build Steam reviews repeat them.
5. **Gamereactor's "diluted atmosphere" argument:** read the full article for why. Also look for GameStar or PC Games pieces comparing the look with the 2001 original. The PC Games test page "So läuft die Technik im Gothic Remake" (pcgames.de …/1539846/2/) was not read.
6. **Of Ash and Steel:** Steam news and patch notes (steamdb patchnotes for app 2893820) and a 3DNews or PCGH tech piece. 3DNews returned 401; try the print URL https://3dnews.ru/1133396/of-ash-and-steel-review/print.

## Looked for, not found

- A full release-build Gothic 1 Remake graphics menu listing separate toggles for film grain, chromatic aberration, DOF, vignette, bloom, sharpening, lens flare or HDR. PCGH lists only a "post-processing quality" slider.
- Gothic 1 Remake patch notes changing brightness, grading, fog or night exposure. Searched patch coverage (MP1st, GameStar, PCGH, GamePro): none mention it, though the changelog texts themselves were not read.
- Any Of Ash and Steel graphics settings list, patch note on brightness, gamma or fog, or description of its palette by time of day, interiors or caves.
- Detailed per-region or day/night/interior grading descriptions for either game beyond PCGH's fog-by-region note.
- PC Gamer's full review text (fetch truncated) and any Digital Foundry-style analysis of either game.
- Bloom strength, film grain, chromatic aberration or lens flare observations for either game in any retrieved source.
