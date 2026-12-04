# Digest — Lighting & rendering (D1) + VFX (D3), round 1

- **Dimensions:** D1 lighting & rendering, D3 visual effects
- **Games:** Gothic 1 Remake; Of Ash and Steel
- **Date:** 2026-12-04
- **Sources read in full:** 10 pages. Two fetches failed (pcgamer.com review: body truncated; wikiwand: 403). Search-result snippets from 6 queries were also used and are marked "snippet".
- **Tool calls:** 20 of 20

> **Correction to the brief:** I found no developer called "Fireglow Games". *Of Ash and Steel* is developed by **Fire & Frost** and published by **tinyBuild** (Steam store page, RPG Codex). Every OAAS claim below refers to that game.

---

## Game facts

| Fact | Value | Source | Confidence |
|---|---|---|---|
| G1R title | *Gothic 1 Remake* | https://thqnordic.com/news/gothic-1-remake-is-out-now-welcome-to-the-colony (THQ Nordic, 2026-06-05) | high |
| G1R developer / publisher | Alkimia Interactive / THQ Nordic | same | high |
| G1R engine | Unreal Engine 5 ("fully rebuilt in Unreal Engine 5"); PCGH gives **UE 5.4.3**, adapted by Alkimia, with some later UE features (PSO precaching from 5.7) backported | THQ Nordic, same page; https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Release-Review-Prozessor-Grafikkarten-Benchmarks-Linux-1540130/2/ (PCGH, 2026-06-10) | high |
| G1R release state | **Released 2026-06-05** on PC, PS5, Xbox Series X/S. Earlier slips: "early 2026", then the June 5 date (Heise, snippet) | THQ Nordic, 2026-06-05 | high |
| G1R demo | Free demo for Steam Next Fest, from 2025-02-24 on PC. It used a prologue character, not the nameless hero; PCGH does not name it "Nyras". A console demo followed later (Wccftech headline, snippet, undated) | https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Demo-Gameplay-Release-Benchmark-Unreal-Engine-5-1466282/2/ (PCGH, 2025-02-21) | high (PC demo); low (console demo) |
| OAAS title | *Of Ash and Steel* | https://store.steampowered.com/app/2893820 (Steam, accessed 2026-12-04) | high |
| OAAS developer / publisher | Fire & Frost / tinyBuild | Steam store page; https://rpgcodex.net/article.php?id=12715 (RPG Codex, 2025-11-24) | high |
| OAAS engine | **Unreal Engine 4**: tag on the GamesCreed review, plus a Wikipedia-mirror infobox (snippet). No developer statement found. | https://www.gamescreed.com/reviews/of-ash-and-steel-review (GamesCreed, 2025-11-27) | medium |
| OAAS release state | **Full release on PC, 2025-11-24**, not early access. Moved from 2025-11-06 for technical issues (RPG Site headline, snippet). DLC *Shattered Faith* is listed on Steam. PS5 / Xbox Series versions were announced in 2026-09 with no date (Gematsu headline, snippet). | Steam store page; RPG Codex 2025-11-24 | high (PC release); medium (console / DLC) |

---

## Findings — Gothic 1 Remake

### D1 Lighting & rendering

- Uses **Lumen global illumination and Lumen reflections** in the release build. Reflections stay on even at the "Niedrig" (low) preset, at reduced resolution. GI is one of the most expensive settings: about 15% saved going to the "Gothic" preset, about 25% at low. | https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/Specials/Release-Review-Prozessor-Grafikkarten-Benchmarks-Linux-1540130/2/ | PCGH | 2026-06-10 | accessed 2026-12-04 | high (one technical source read in full; the 2025 demo analysis matches) | engine-tech | release build
- **Hardware vs software Lumen is unresolved.** Before release the developer told PCGH it used **software Lumen** and that this "could still change, possibly after release". PCGH suspected the demo's Cinematic preset used hardware Lumen. GameGPU lists a "Hardware Lumen" option (snippet). | PCGH news "Nachgefragt beim Entwickler" (snippet only, undated, pre-release); PCGH demo 2025-02-21 | PCGH | 2025 / pre-release | accessed 2026-12-04 | low–medium | engine-tech | demo / pre-release
- **Virtual Shadow Maps** at the top settings. Shadows are among the most expensive options: about 10% saved at the "Gothic" preset, about 20% at low. | PCGH release analysis | PCGH | 2026-06-10 | accessed 2026-12-04 | medium (single source) | engine-tech | release build
- **Nanite: no evidence either way.** Not mentioned in either PCGH analysis. | — | — | — | — | — | engine-tech
- **Volumetric fog is a defining feature:** ground fog in forests and marshes, dense haze in the Orc lands, raymarched fog with **god rays**. | PCGH release analysis | PCGH | 2026-06-10 | accessed 2026-12-04 | medium (single source) | atmosphere | release build
- The demo's **Cinematic preset adds "extended Lumen"**, with visible indirect bounce light on trees. Presets also set the resolution scale (Epic about 75%). | PCGH demo analysis | PCGH | 2025-02-21 | accessed 2026-12-04 | medium | lighting | 2025 Next Fest demo
- Release presets are "Alkimia Overdrive/Overdose" (experimental), "Gothic" (very high), High, Medium and Low. Settings include vegetation quality (about 3% cost) and effect quality (about 10–15%). | PCGH release analysis | PCGH | 2026-06-10 | accessed 2026-12-04 | medium | engine-tech | release build
- **Nights are very dark: you need a torch or the Light spell to see.** "It's also quite dark at night, so you'll need a torch or the Light spell to see anything", which the reviewer calls a nice detail that pushes the player to rest at night like the NPCs. | https://intoindiegames.com/reviews/gothic-1-remake-review/ | Into Indie Games | 2026-06-15 | accessed 2026-12-04 | **medium-high** (two independent outlets, see next line) | lighting | release, PC
- PC Gamer's review (60/100): it "gets so dark at night you can barely see even with a torch". The torch alone is described as **barely enough**. | https://pcgamer.com/games/rpg/gothic-1-remake-review (snippet only; the full fetch failed) | PC Gamer | 2026-06 (approx.) | accessed 2026-12-04 | medium | lighting | release
- **Overall look is gritty and muted.** "Although it uses Unreal Engine 5, the game doesn't look very advanced, with a look reminiscent of fan-made remakes"; "the gritty aesthetic serves the world well" but "a little more vibrancy would have helped". | https://wccftech.com/gothic-1-remake-preserves-the-originals-soul-in-unreal-engine-5-but-the-first-hours-will-divide-players/ | Wccftech | 2026-05-07 | accessed 2026-12-04 | medium | lighting | **preview build** (Old Camp only, about 4 h)
- The **neutral palette hurts readability**: "neutral palette forces the atmosphere to bleed into itself and makes navigation very difficult in these small areas". | https://www.cgmagonline.com/review/gothic-1-remake-review/ (snippet only) | CGMagazine | 2026-06 (approx.) | accessed 2026-12-04 | low–medium | lighting | release
- **Counterpoint on the visuals:** "The visuals of Gothic 1 Remake are absolutely stunning"; underwater "looks like an entirely different world". | Into Indie Games | 2026-06-15 | accessed 2026-12-04 | low (subjective) | lighting | release
- The **day/night cycle** "feels separated from the rest of the systems". This is a design remark, not a visual one. | well-played.com.au (snippet only) | Well Played | 2026-06 (approx.) | accessed 2026-12-04 | low | lighting | release
- **Moonlight colour, interior and mine torch treatment, rain and overcast weather: no evidence retrieved.** PCGH (demo, 2025) only speculated that the swamp camp at night would be lit by "moonlight, fire, torches and glowing ore". This is speculation, not an observation. | PCGH demo | PCGH | 2025-02-21 | accessed 2026-12-04 | low | atmosphere | demo

### D3 VFX

- **Wave / ocean simulation** is listed as an extended effect. Lumen-traced reflections are on water and mirrored surfaces. | PCGH demo 2025-02-21 + release 2026-06-10 | PCGH | — | accessed 2026-12-04 | medium | vfx | demo + release
- **Magic is organised by school** (fire bolt and fireball as fire magic, plus water / ice, psionic and death circles). The sources found are gameplay-only; **no description of how spells look** (colour, intensity) was retrieved. | https://pcgamer.com/games/rpg/learning-magic-early-in-gothic-remake-saved-me-from-constantly-getting-mauled-by-wolves (snippet) + fan wikis (snippet) | PC Gamer / fan wikis | 2026 | accessed 2026-12-04 | low for anything visual | vfx | release
- **The Light spell is a core night-visibility tool** alongside the torch (Into Indie Games, above). This makes it a gameplay-relevant light VFX. | Into Indie Games | 2026-06-15 | medium | vfx | release
- **Blood, sparks, hit flashes, fire / ember / smoke treatment: nothing retrieved.** The PC Gamer review's image caption mentions "a blood-covered man". Blood on characters exists but is not described. | pcgamer.com (search result title) | PC Gamer | 2026-06 | low | vfx | release

---

## Findings — Of Ash and Steel

### D1 Lighting & rendering

- Engine is **UE4** (see Game facts). This rules out Lumen and Nanite. No developer statement on GI, baked vs dynamic lighting, or any rendering feature was found. | GamesCreed tag | 2025-11-27 | accessed 2026-12-04 | medium | engine-tech | release 1.0
- **Lighting through the day/night cycle is the most-praised visual element**: "particularly effective lighting through its day and night cycle". The reviewer also cites "fields of flowers and shadowy forests". | https://cogconnected.com/review/of-ash-and-steel-review/ | COGconnected | 2025-11-21 | accessed 2026-12-04 | **medium-high** (corroborated by GamesCreed and NoobFeed) | lighting | review code (pre-launch PC)
- **Lighting carries mood at night and in mines and swamps**: "Lighting and sound effects help you feel like you're really in the scene, especially at night" and in "dangerous places like mines or swamps". | https://www.gamescreed.com/reviews/of-ash-and-steel-review | GamesCreed | 2025-11-27 | accessed 2026-12-04 | medium | lighting | release
- NoobFeed calls the lighting and day/night cycle **"decent"** within otherwise **"bland"** visuals that look "overscoped and underproduced". | https://noobfeed.com/reviews/of-ash-and-steel-review (snippet only) | NoobFeed | 2025-11/12 | accessed 2026-12-04 | low–medium | lighting | release
- **Dissent:** lighting "rarely produces a dramatic or atmospheric scene". | https://thegeek.games/?p=120980 (snippet only) | The Geek Games | 2025-11/12 | accessed 2026-12-04 | low | lighting | release
- **Foliage:** grass is animated by wind and singled out as notable. "The graphics, at least, are pretty nice." Over 6 GB of VRAM at the first load, even on the lowest settings. | https://steamdeckhq.com/game-reviews/of-ash-and-steel/ | Steam Deck HQ | 2025-12-04 | accessed 2026-12-04 | medium | atmosphere | release PC
- **Character rendering is the weak point**: "truly horrendous faces", "character design shambles back several generations in quality", poor lip sync, "a poster child for jank". | COGconnected | 2025-11-21 | accessed 2026-12-04 | medium-high (GamesCreed and The Geek Games agree on stiff, mannequin-like models) | lighting (presentation) | review code
- Steam store copy describes "A vibrant, open-world island with diverse biomes" (marketing register). GamesCreed lists biomes: woods, swamps, beaches, ruins. | Steam store page; GamesCreed | 2025 | accessed 2026-12-04 | medium | atmosphere | release
- **Night darkness level, moonlight colour, torch use, weather and fog: no evidence retrieved.** | — | — | — | — | — | —

### D3 VFX

- **Nothing about fire, magic VFX, blood, hit feedback or weather particles was retrieved.** GamesCreed mentions "a detailed method for injuries that goes along with combat" (a mechanic, not a visual) and cites "hit registration problems" as a con. | GamesCreed | 2025-11-27 | accessed 2026-12-04 | low for visuals | vfx | release
- Combat has "three distinct battle stances, multiple weapon types, and active skills" (marketing copy, says nothing about the visuals). | Steam store page | accessed 2026-12-04 | — | vfx | release

---

## Leads (for round 2)

1. **G1R hardware vs software Lumen in the shipped build.** Read the PCGH news piece "Nachgefragt beim Entwickler: Systemanforderungen…" (pcgameshardware.de/.../News/Systemanforderungen-Unreal-Engine-5-1525137/) and check post-launch patch notes for a "Hardware Lumen" toggle. GameGPU's settings list says one exists.
2. **G1R Wccftech PC Performance Analysis & Tuning Guide** (wccftech.com/how-to/gothic-1-remake-pc-performance-analysis-tuning-guide-...). Likely the best single list of settings (volumetric fog, AO method, foliage, effects) with comparison screenshots.
3. **G1R night look in detail:** read the full PC Gamer review (fetch failed) and Game Informer "restoring a relic" for moonlight, torch radius and Light-spell descriptions. Also check Steam discussions or Nexus mods that brighten nights (nexusmods.com/gothic1remake): a "brighter nights" mod would confirm darkness and show what players change.
4. **G1R timeweb.com graphics-settings guide (RU)** and gamegpu, for setting names such as Lumen GI quality and Hardware Lumen.
5. **OAAS dev updates and patch notes** on Steam (app 2893820, update history / news). Patch notes may mention lighting, night brightness, torch or weather changes. The Steam "Shattered Faith" DLC page may describe new areas and weather.
6. **OAAS engine confirmation:** look for a Fire & Frost or tinyBuild statement ("Unreal Engine 4") or an Unreal Engine showcase. Today it rests on a review tag and a wiki-mirror infobox.
7. **Name check:** the brief's "Fireglow Games" and a "Nyras prologue" demo were not confirmed by name. PCGH only says "prologue character". Search "Nyras Gothic demo" in round 2.
8. **Contradiction to resolve:** G1R looks "not very advanced / fan-remake-like" (Wccftech preview, CGMagazine palette complaint) vs "absolutely stunning" (Into Indie). Digital Foundry or a GameStar tech piece would settle it; none was found this round. A GameStar video "Gothic Remake mit Raytracing in 4K" exists (gamestar.de/artikel/...,3352781.html). It is probably old (Playable Teaser era), so check its date.

## Looked for, not found

- A Digital Foundry or equivalent analysis of either game (not seen in any result).
- Any G1R statement on **Nanite**, ambient-occlusion method, baked vs dynamic lighting, or weather (rain / overcast / snow).
- Moonlight colour or night tint for either game.
- Torch / firelight treatment in interiors, caves and mines for either game (beyond "lighting helps in mines" for OAAS).
- Any descriptive account of **spell VFX** (colour, intensity, flashy vs restrained) for either game.
- **Combat hit feedback** (blood decals, sparks, hit flash, screen effects) for either game.
- **Weather particles** (rain, snow, dust, leaves) for either game.
- An OAAS developer interview or devlog about rendering. A search for an Unreal developer interview returned only other games.
- OAAS night darkness and torch usage. A search for "torch night too dark" returned only other games.
