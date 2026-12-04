# Digest oas-vfx-r2-1: Of Ash and Steel (engine, look, settings, patches) + VFX for both games

- Round: 2 (following leads). Accessed 2026-12-04.
- Questions covered: A1 (answered), A2 (partial), A3 (answered), B4 to B7 (partial for OAS, thin for Gothic Remake).
- Sources read in full: 5 (Steam store page 2893820; Steam news API feed for 2893820, which holds about 40 official dev posts; GamesCreed review; PCGH Gothic Remake tech review p.2; PC Games Gothic Remake comparison p.4). 3 searches give snippet-only claims. Failed: GamePro test (403), steamcommunity announcement redirects (not followed).
- Format: claim | source URL | publisher | pub_date | accessed | confidence | class

## A1. Of Ash and Steel engine

- Developer Q&A: "Which game engine are you using?" A: "Unreal Engine 4.27.1" | https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=2893820 (post "Q&A with the Devs №2") | Fire & Frost / tinyBuild (official Steam announcements) | 2024-12-06 | accessed 2026-12-04 | high (developer statement, pre-release, so the version may have moved later, but nothing says UE5) | engine-tech
- Q&A №1: the team grew "after finding success at the Unreal Engine Dev Contest" | same feed | Fire & Frost | 2024-11-29 | 2026-12-04 | high | engine-tech
- Wikipedia lists Unreal Engine 4 (snippet) | https://en.wikipedia.org/wiki/Of_Ash_and_Steel | Wikipedia | n/a | 2026-12-04 | medium (snippet, agrees with the dev) | engine-tech
- A GamingTrend preview says "Unreal Engine 5" (snippet). It conflicts with the developer and is probably wrong | https://gamingtrend.com/previews/of-ash-steel-first-preview-of-this-zero-hand-holding-fantasy-world | GamingTrend | n/a | 2026-12-04 | low | engine-tech
- The Steam store page does not mention Unreal Engine. It lists min GTX 1070 / RX 5700 XT, rec RTX 2080 / RX 6700, DirectX 12 | https://store.steampowered.com/app/2893820/ | Valve/tinyBuild | live | 2026-12-04 | high | settings

## A2. Of Ash and Steel look (palette, grading, lighting, fog)

- Update 2.0 (anniversary) notes: "The game initially shipped with a number of graphics issues that made the overall visual experience somewhat too dull and noisy." Also: "Global lighting system reworked from scratch", "Indoor lighting system reworked from scratch", and "The warm atmosphere is still there, but it's become softer, cleaner and more pleasant to look at." | Steam news feed 2893820 (anniversary post / Update 2.0) | Fire & Frost | ~2026-11-24 | 2026-12-04 | high (developer's own admission that the launch look was dull and noisy, and that the target is warm, soft and clean) | lighting / grading / patch
- Launch post: "Our studio focused heavily on crafting a visually appealing, immersive world with a distinct atmosphere". Also: "wanted to recreate that 2000s PC gaming feeling" and "The tavern welcomes you with warmth and chatter, while murky swamps remind you that danger is never far." | Steam news feed ("Your Journey Begins…") | Fire & Frost | 2025-11-21 | 2026-12-04 | high (marketing tone) | grading / reception
- Lore and fog: "heavy ashfall caused by many active volcanoes" and "The resulting fog is simply impossible to penetrate" | Steam news feed (Devlog #04) | Fire & Frost | 2025-11-12 | 2026-12-04 | medium (lore text, not a rendering statement) | lighting
- Torches are needed in dark places: "Bring a torch — you'll need it!" (Q&A №2) and "Beware of crypts, and don't go in without a torch." (Q&A №4). Thrown torches keep burning on the ground and can be picked up again (patch 1.05) | Steam news feed | Fire & Frost | 2024-12 / 2025-12-19 | 2026-12-04 | high | lighting
- GamesCreed: "Lighting and sound effects help you feel like you're really in the scene … especially at night or in dangerous places like mines or swamps." Also: "The graphics don't do anything new". The review says nothing on palette, fog, weather, fire or magic VFX | https://www.gamescreed.com/reviews/of-ash-and-steel-review | GamesCreed (Maisie Scott) | 2025-11-27 | 2026-12-04 | medium | reception / lighting
- Other reviews (snippet, publisher not attributed per claim; candidates NoobFeed / COGconnected / GamingBolt / TheSixthAxis): "decent lighting and the day-night cycle" make some scenes attractive; another says lighting "rarely forms a genuinely dramatic or atmospheric scene"; grass wind is singled out as a standout; character skin is "glossy, mannequin-like" with "glassy eyes" | search results incl. https://noobfeed.com/reviews/of-ash-and-steel-review, https://cogconnected.com/?p=376494, https://gamingbolt.com/?p=632343 | various | 2025-11 to 2026-01 | 2026-12-04 | low (snippet) | reception

## A3. Of Ash and Steel graphics settings and visual patches

- Patch 1.05: "Reduced the intensity of the Red Sky effect." Also "Reduced fog intensity in swamp weather." and "Fixed post-processing in the swamps." | Steam news feed (Patch 1.05) | Fire & Frost | 2025-12-19 | 2026-12-04 | high | patch / lighting
- Patch 1.06: "Significantly reduced light intensity for notice boards and the city map." Also memory cuts "without any visual downgrade" | Steam news feed (Patch 1.06) | Fire & Frost | 2026-02-17 | 2026-12-04 | high | patch
- Patch 1.07: "Added an option to disable Red Sky effects under Video settings." | Steam news feed (Update 1.07) | Fire & Frost | 2026-04-27 | 2026-12-04 | high | settings / patch
- Patch 1.08: "Fixed post-processing in the snowy location that could switch off too early." (per-biome post-process volumes); "Optimized particles and lighting on some enemies that were causing FPS drops." Hotfix: an experimental setting that forces max textures, plus 40/50 FPS caps | Steam news feed (Patch 1.08 + hotfix) | Fire & Frost | 2026-07-09 / 07-14 | 2026-12-04 | high | patch / settings
- Update 2.0: new "Epic" preset, "FSR and DLSS updated to the most recent versions", hair shaders reworked (Shader Quality Medium+), texture-streaming option, crowd-density option, plus the lighting rework above | Steam news feed | Fire & Frost | ~2026-11-24 | 2026-12-04 | high | settings / patch
- Shattered Faith DLC (announced): "For the first time in Of Ash and Steel, Tristan will be able to wield magic." Two schools: "the purifying fire of the Order of the Seven" or "command the forces of nature alongside the Free Hunters". No visual description | Steam news feed ("Shattered Faith DLC & Console Versions Coming Soon!") | Fire & Frost | 2026-09-14 | 2026-12-04 | high | patch
- No full list of toggleable post effects (motion blur, DoF, grain, CA, vignette) was found. Only the Red Sky toggle is evidenced.

## B4. Magic / spells

- OAS: magic is deliberately restrained. "Traditionally, magic is about casting fireballs left and right… In the Of Ash and Steel universe, magic is a very delicate matter that isn't used casually for combat. Every use of magical arts is a significant event." (Q&A №3). "Magic works similarly to how Jedi use the Force … or how Geralt uses signs" (Q&A №2). There is no pure-mage build in the base game | Steam news feed | Fire & Frost | 2024-12-06/13 | 2026-12-04 | high (design intent, not a description of the visuals) | vfx
- OAS: Ancient Knowledge abilities: "Some are subtle, like sensing treasures buried beneath the ground. Others are explosive, like knocking enemies down with a surge of raw energy." | Steam news feed (Devlog #03) | Fire & Frost | 2025-10-06 | 2026-12-04 | medium | vfx
- Gothic Remake: schools follow the original (fire, water, Sleeper magic that manipulates people or channels wind). The Fire Arrow is strong early. Image caption: "Der Held wirkt eine Eiswelle. Um ihn herum sind alle zu Eis erstarrt." (enemies frozen in ice) | https://www.pcgames.de/Gothic-Remake-Spiel-73829/Specials/vergleich-original-neuauflage-grafik-gameplay-sprachausgabe-1545116/4/ | PC Games (Carlo Siebenhüner) | 2026-06-13 | 2026-12-04 | medium | vfx
- Gothic Remake: a German review calls the spell effects "echt schick" (really smart-looking) (snippet, outlet not attributed) | search results (GamePro / GIGA / PC Games) | n/a | 2026-06 | 2026-12-04 | low (snippet) | vfx

## B5. Fire, torches, embers, smoke

- OAS: torches are a gameplay light source (see A2). Update 2.0 "Fixed the torchlight at the Grotto". No description of how the flames or embers look | Steam news feed | Fire & Frost | 2025-12 / 2026-11 | 2026-12-04 | medium | vfx
- Gothic Remake: nothing found.

## B6. Combat hit feedback

- OAS: "Blood remains on both the enemy and the player." (Q&A №3: persistent blood decals). Update 2.0 "Fixed several blood stains texture placement errors". Hit sounds depend on the armour type and the weapon type (Q&A №4). Bleed damage numbers are shown on enemies (1.05). Update 2.0 shows the stun meter on screen and makes kicks push enemies further. Heavy hammer finisher "as brutal as it sounds" (Devlog #01) | Steam news feed | Fire & Frost | 2024-12 to 2026-11 | 2026-12-04 | high (blood persistence), medium (rest) | vfx
- OAS: reviewers cite hit-registration problems and slow, stiff attack animations (GamesCreed). Update 2.0 admits "attacks would often not register properly" | GamesCreed + Steam news feed | 2025-11-27 / 2026-11 | 2026-12-04 | high | reception
- Gothic Remake: nothing found on blood, sparks, camera shake or hit flashes. The PC Games combat comparison page does not mention them.

## B7. Weather

- OAS: "The weather turns on a whim, with a gentle breeze becoming a violent storm in moments." (marketing). Swamp weather has fog (tuned down in 1.05). Thunder exists (1.08 audio tweak). Per-biome post-processing (swamp, snow) | Steam news feed | Fire & Frost | 2025-05-27 / 2025-12 / 2026-07 | 2026-12-04 | medium | vfx / lighting
- Gothic Remake (tech): UE 5.4.3 with extended Lumen at the top preset. Volumetric fog and god rays are "nahezu allgegenwärtig und machen einen Großteil der Atmosphäre aus" (almost everywhere, and most of the atmosphere): ground fog in woods and hollows, dense damp haze in the swamp. The fog "akzentuiert … die bereits starken Kontraste". The grading is a "desaturierte, kontraststarke Look", seen most in backlight, "leicht stilisiert", with only a limited "Unreal-Look". The Lumen rendering is "sehr offensichtlich". Shadows under volumetric fog are the most costly setting | https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Release-Review-Prozessor-Grafikkarten-Benchmarks-Linux-1540130/2/ | PC Games Hardware (Vötter, Reuther, Krausbauer, Hauck) | 2026-06-10 | 2026-12-04 | high | grading / lighting / engine-tech
- Gothic Remake settings: presets "Alkimia Overdrive/Overdose" (experimental), "Gothic", High, Medium, Low. Sliders: view distance, AA, shadows, global illumination, reflections, post-processing, textures, effects, vegetation, shading, landscape and wind quality. TSR native is used for the comparison shots. The article does not mention toggles for motion blur, DoF, grain, CA or vignette | same PCGH page | PCGH | 2026-06-10 | 2026-12-04 | high | settings
- Gothic Remake: GamePro's reviewer: "Vor allem die Licht- und Wettereffekte haben mich begeistert" (what impressed them most was the light and weather), especially a storm in the Minental (snippet; the page returned 403) | https://www.gamepro.de/artikel/gothic-remake-test,3454092.html | GamePro | 2026-06 | 2026-12-04 | low-medium (snippet) | reception / vfx
- Gothic Remake: GIGA: "Wenn der Nebel durch dichte Wälder zieht, Licht durch die Baumkronen bricht oder starke Unwetter über die Kolonie hereinbrechen, entfaltet die Spielwelt eine starke Atmosphäre." (when fog drifts through dense forest, light breaks through the treetops or heavy storms hit the Colony, the world has a strong atmosphere) (snippet) | https://www.giga.de/games/gothic-remake-im-test-auch-ohne-nostalgiebrille-einen-blick-wert--01KV5SSDDXFY0MR8XM559PQ1J1 | GIGA | 2026-06 | 2026-12-04 | low-medium (snippet) | reception / vfx

## Leads

- OAS Update 2.0 post (Steam announcement "Celebrating the game's first anniversary!", 2026-11-24): the full lighting-rework notes. Before/after screenshots would show the shift from "dull and noisy" to "softer, cleaner".
- GamePro and GIGA Gothic Remake tests: storm and weather descriptions (GamePro blocked automated fetch; try GIGA).
- PC Games Gothic Remake review p.2 "So läuft die Technik im Gothic Remake" and the comparison p.1 (graphics comparison with the original). Notebookcheck test (DLSS settings).
- NoobFeed, COGconnected, GamingBolt and TheSixthAxis OAS reviews: per-claim attribution of the snippet lines on lighting and character skin.
- OAS Steam "Anniversary Photo Mode Contest" (2026-11-25): there is a photo mode, so community screenshots of the post-2.0 look exist.

## Looked for, not found

- Developer or interview statement from Fire & Frost on art direction, palette or grading beyond the launch and Update 2.0 posts.
- An OAS post-effects toggle list (motion blur, DoF, grain, CA, vignette). Only the Red Sky toggle and the presets are evidenced.
- A text description of how OAS spells, fire or embers look (base-game magic is Ancient Knowledge; DLC magic is not described visually).
- Gothic Remake combat hit feedback (blood, sparks, camera shake, hit flash), and any description of the fire, torch or Light-spell VFX.
- 3DNews OAS technical review (not reached within budget).
