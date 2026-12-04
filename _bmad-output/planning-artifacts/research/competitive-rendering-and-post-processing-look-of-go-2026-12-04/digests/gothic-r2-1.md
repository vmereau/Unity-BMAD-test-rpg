# Digest — Gothic 1 Remake look, round 2 (leads) — researcher r2-1

- Questions covered: Q1 settings list (partial), Q2 patch notes (answered for 1.0.1 / 1.0.4 / 1.0.5 full text, rest by preview),
  Q3 night darkness (second source found: PC Games review; mods by snippet only), Q4 fog (second sources: PC Games + Root Nation snippet; god rays not confirmed),
  Q5 eye adaptation (not found), Q6 dev intent (snippets only).
- Sources read in full: 6 (Wccftech tuning guide, wikily.gg patch index, official changelogs 1.0.1 / 1.0.4 / 1.0.5, PC Games review p.1).
  Fetch failures (not retried): gamepro.de (403), nexusmods.com mods 334 and 12 (403), pcgamer.com review (body not served).
  Other claims come from search-result snippets and are marked "snippet".
- Publisher note: PC Games (pcgames.de) and PC Games Hardware (pcgameshardware.de) share a parent publisher (Computec),
  so PC Games is only partly independent from the round-1 PCGH source.

## Q1 — Graphics settings of the released game

- The Graphics menu lists: Temporal upscaling, Nvidia Streamline Reflex, Motion blur, Bloom intensity, **Color correction**, Render quality, Wind quality, a quality preset (top two named "Gothic (Very High)" and "Alkimia Overdose") | https://wccftech.com/how-to/gothic-1-remake-pc-performance-analysis-tuning-guide-how-to-get-the-best-experience-on-pc/ | Wccftech (Sebastian Castellanos) | 2026-06-29 | accessed 2026-12-04 | high | settings | release
- Quality sub-settings: View distance, Anti-aliasing, Shadow, Global Illumination (Lumen), Reflection (Lumen), Post-processing, Texture, Effects, Foliage, Shading, Landscape quality; no separate fog / volumetric quality setting is listed | same URL | Wccftech | 2026-06-29 | accessed 2026-12-04 | high | settings | release
- A post-processing intensity slider covers effects "such as motion blur, depth of field, and sharpening" | same URL | Wccftech | 2026-06-29 | accessed 2026-12-04 | medium (article wording; exact menu labels not quoted) | settings | release
- The guide names **no** vignette, film grain, chromatic aberration, brightness/gamma, contrast or saturation setting (absence in this article only, not proof they are absent from the game) | same URL | Wccftech | 2026-06-29 | accessed 2026-12-04 | medium | settings | release
- Display menu: Display mode, Resolution, HDR, VSync, Frame-rate limit | same URL | Wccftech | 2026-06-29 | accessed 2026-12-04 | high | settings | release
- Wccftech verdict: the game "does not always look impressive enough to fully justify how expensive it can be on the GPU side"; Shadow Medium keeps "the game's direct lighting presentation" | same URL | Wccftech | 2026-06-29 | accessed 2026-12-04 | high | reception | release
- A Nexus mod (mod 12, "post-process tweak") removes motion blur, film grain, chromatic aberration, vignette, depth of field, bloom and lens flare, and states it does **not** force-disable exposure / eye adaptation, fog or atmosphere — implies the shipped image uses film grain, CA and vignette not all exposed in the menu (snippet; page 403) | https://www.nexusmods.com/gothic1remake/mods/12 | Nexus Mods (community) | unknown | accessed 2026-12-04 | low (snippet) | settings | release
- Guides (allthings.how preset table, GamePro "5 Einstellungen") recommend Motion blur and Depth of field Off; GamePro: off makes the image "klarer und ruhiger" (snippet) | https://allthings.how/gothic-1-remake-graphics-settings-to-stop-stutter-and-lift-fps/ ; https://www.gamepro.de/artikel/gothic-remake-einstellungsguide,3454110.html | allthings.how; GamePro | unknown | accessed 2026-12-04 | low (snippet) | settings | release

## Q2 — Did demo sliders / vignette survive? Patch history

- Patch timeline: 1.0.1 (2026-06-12), FSR/audio hotfix (06-18), 1.0.2 (06-19), 1.0.3 (07-02, hotfixes 07-10 / 07-14), 1.0.4 (07-31, hotfix 08-06), 1.0.5 (08-27, hotfixes 09-14 / 09-25), Photo Mode feature update + Modkit beta (10-29), 1.1 hotfix (11-04) | https://wikily.gg/gothic-1-remake/patches | wikily.gg (aggregator of Steam news) | continuously updated | accessed 2026-12-04 | medium | patch | patches 1.0.1–1.1
- Official changelog 1.0.1 (CL 168781): no line about lighting, brightness, exposure, night, fog, grading or post-process toggles (only a lightning-strike sound fix) | https://files.gothic-game.com/changelogs/G1R_Patch_1.0.1.txt | Alkimia / THQ Nordic (primary) | 2026-06-12 (per wikily) | accessed 2026-12-04 | high | patch | patch 1.0.1
- Official changelog 1.0.4 (CL 171261): no lighting / exposure / fog / graphics-option lines; torches only as loot and a ladder bug | https://files.gothic-game.com/changelogs/G1R_Patch_1.0.4.txt | Alkimia / THQ Nordic (primary) | 2026-07-31 (per wikily) | accessed 2026-12-04 | high | patch | patch 1.0.4
- Official changelog 1.0.5 (CL 172709): no line on lighting, graphics, weather or any listed term | https://files.gothic-game.com/changelogs/G1R_Patch_1.0.5.txt | Alkimia / THQ Nordic (primary) | 2026-08-27 (per wikily) | accessed 2026-12-04 | high | patch | patch 1.0.5
- Preview text of all other patches shows only DLSS/FSR crash fixes and the Photo Mode ("an extensive Photo Mode") as graphics-related changes; 1.0.2, 1.0.3 and 1.1 full notes not read | https://wikily.gg/gothic-1-remake/patches | wikily.gg | — | accessed 2026-12-04 | medium | patch | patches
- Conclusion for the decision: across the patches read, the lighting / night / fog look shipped on day one was **not retuned** by patch. Whether contrast / saturation sliders and the vignette from the 2025 demo exist in release is **not answered**: the release settings list read here shows a single "Color correction" option and "Bloom intensity", not contrast/saturation sliders (medium confidence, one source).

## Q3 — Night darkness, torches, Light spell, night mods

- Second full-text source: "Allgemein sind die Nächte und auch die Höhlen im Gothic-Remake schön düster" (nights and caves are properly dark); "Gerade nachts ist die Stimmung noch mal eine Schippe mystischer und geheimnisvoller" | https://www.pcgames.de/Gothic-Remake-Spiel-73829/Tests/review-wertung-fazit-minental-khorinis-1539846/ | PC Games (Carlo Siebenhüner) | 2026-06-05 | accessed 2026-12-04 | high | atmosphere | release
- Torch is worth carrying: "eins der Spiele, wo es sich mal lohnt, eine Fackel in die Hand zu nehmen"; reviewer calls the darkness treatment "hervorragend umgesetzt und eine tolle Eigeninterpretation"; criticises that the hero always rams the torch into the ground instead of stowing it | same URL | PC Games | 2026-06-05 | accessed 2026-12-04 | high | lighting / reception | release
- A German guide: nights are "dunkel, richtig dunkel", always carry a torch; without light you see almost nothing at night and in mines (snippet) | https://space4games.com/de/games/gothic-1-tipps-guide/ | space4games | unknown | accessed 2026-12-04 | low (snippet) | atmosphere | release
- Nexus mod 334 (AlhimikPh): separate control of moonlight and night brightness via hotkeys / console, persists; author recommends night brightness 0.25–0.45; "works with Ultra Dynamic Sky in Gothic 1 Remake" — suggests the game's sky is Ultra Dynamic Sky (snippet; page 403) | https://www.nexusmods.com/gothic1remake/mods/334 | Nexus Mods (community) | unknown | accessed 2026-12-04 | low (snippet) | lighting | release
- Nexus mod 377 (AN0N1MUS228): sun / moon / sky lighting overhaul, nights brighter or darker, five presets on F1, needs UE4SS (snippet) | https://www.nexusmods.com/gothic1remake/mods/377 | Nexus Mods (community) | unknown | accessed 2026-12-04 | low (snippet) | lighting | release
- A "heller Fackel" (brighter torch) mod exists — players want a stronger torch radius (snippet, title only) | https://vgtimes.com/games/gothic-1-remake/files/95331-heller-fackel.html | VGTimes (mod mirror) | unknown | accessed 2026-12-04 | low (snippet) | lighting | release
- The Light spell: not described in any source retrieved.

## Q4 — Volumetric fog / god rays

- PC Games review praises "schicken Dunst- und Nebeleffekten" (haze and fog) with dense vegetation; in the swamp camp "Die Luft ist zum Schneiden dick" and canopy "lässt das Sonnenlicht dadurch nur durch kleine Lücken strömen" (light shafts through gaps) | https://www.pcgames.de/Gothic-Remake-Spiel-73829/Tests/review-wertung-fazit-minental-khorinis-1539846/ | PC Games (Computec, sister of PCGH) | 2026-06-05 | accessed 2026-12-04 | high | atmosphere | release
- Region variation: the swamp camp is singled out as thick / canopy-shaded; snowy mountains are a new framing element | same URL | PC Games | 2026-06-05 | accessed 2026-12-04 | medium | atmosphere | release
- Root Nation: "dynamic lighting, volumetric fog rolling off the mines, reactive weather" (snippet) | https://root-nation.com/en/games-en/games-review-en/en-gothic-1-remake-review/ | Root Nation | unknown | accessed 2026-12-04 | low (snippet) | atmosphere | release
- Well Played: rain and storms render the Valley in dense fog that interrupts NPC routines — fog is weather-driven (snippet) | https://www.well-played.com.au/?p=453709 | Well Played | unknown | accessed 2026-12-04 | low (snippet) | atmosphere | release
- CGMagazine: the neutral palette "forces the atmosphere to bleed into itself" and makes navigation difficult in small areas — a readability cost of the murky look (snippet) | https://www.cgmagonline.com/review/game/gothic-1-remake-review/ | CGMagazine | unknown | accessed 2026-12-04 | low (snippet) | reception | release
- No source retrieved uses the words "god rays" for this game.

## Q5 — Auto-exposure / eye adaptation

- Only indirect: mod 12 says it leaves exposure / eye adaptation on, i.e. the game ships with eye adaptation (snippet) | https://www.nexusmods.com/gothic1remake/mods/12 | Nexus Mods | unknown | accessed 2026-12-04 | low (snippet) | settings | release
- No complaint about silhouetting or interior/exterior exposure swings was found.

## Q6 — Developer intent

- Art director Daniel Candil: real-time global lighting a major step; move from UE4 to UE5 was a risk taken for it (snippet) | https://www.gamereactor.eu/how-baroque-painting-and-walt-disney-became-the-main-inspiration-for-gothic-remake-1453763/ | Gamereactor | unknown | accessed 2026-12-04 | low (snippet) | dev-intent | pre-release
- Candil: the look is a "fine line" between realism and dark fantasy; Baroque painting is a stated inspiration (snippet, title) | https://gamingbolt.com/?p=623700 ; Gamereactor URL above; https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/News/Barock-Optik-Entwickler-erklaeren-1527667/ | GamingBolt; Gamereactor; PCGH | unknown | accessed 2026-12-04 | low (snippet) | dev-intent | pre-release
- Reinhard Pollice (game director): not aiming for an HD version of the original's art style (snippet) | https://wccftech.com/alkimia-interactive-delves-into-its-approach-to-art-in-the-gothic-remake/ | Wccftech | unknown | accessed 2026-12-04 | low (snippet) | dev-intent | pre-release
- PC Games: camps keep the original's architecture and "versprühen ganz viel vom originalen Flair"; the swamp camp was rebuilt | PC Games review URL above | PC Games | 2026-06-05 | accessed 2026-12-04 | high | reception | release

## Leads

- Gamereactor "Baroque painting and Walt Disney" article + Gamelab video, and PCGH "Was hat das alles mit Barock zu tun?" — full text would give the palette / chiaroscuro intent (not read).
- THQ Nordic making-of pages (thqnordic.com/news/beyond-an-hd-remaster-..., /behind-the-scenes-...) — primary dev statements on lighting.
- PC Games review pages 2–5 (…/1539846/2/ "Hardware & world detail") for night/fog/performance detail.
- Official changelogs 1.0.2, 1.0.3 and 1.1 at files.gothic-game.com/changelogs/G1R_Patch_<v>.txt (same naming worked for 1.0.1/1.0.4/1.0.5).
- Nexus mods 334 / 377 / 12 pages (403 to the fetcher) — confirm Ultra Dynamic Sky and vanilla night values; gamegpu.com settings comparison screenshots.

## Looked for, not found

- Any patch-note change to brightness, exposure, night darkness, fog, grading or post toggles (none in 1.0.1, 1.0.4, 1.0.5 full text; none in other previews).
- Vignette, film grain, chromatic aberration, contrast or saturation sliders in a release settings list.
- Any review or thread on eye-adaptation / silhouetting complaints.
- How the Light spell works and how bright it is.
- The phrase "god rays" applied to this game.
- Full text of the PC Gamer review (page served without the body).
