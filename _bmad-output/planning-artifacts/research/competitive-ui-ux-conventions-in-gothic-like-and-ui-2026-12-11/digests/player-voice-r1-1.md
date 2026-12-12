# Digest — Player voice and accessibility — round 1

Method note: Nexus Mods pages refused automated fetches (HTTP 403), so the mod numbers come from the public Nexus
Mods v2 GraphQL API (`https://api.nexusmods.com/v2/graphql`, `mods` query sorted by downloads, top 25 per game),
queried on 2026-12-11. The `downloads` field is **total downloads, not unique downloads**. The numbers are
cited with the mod page URL built from the returned `modId`. Several press claims below come from search-result
snippets, not full reads, and are graded down.

## Findings

- C1. SkyUI (Skyrim LE, mod 3863) has 26,000,361 total downloads and 921,395 endorsements. Its own summary is "Elegant, PC-friendly interface mod with many advanced features." It was last updated 2015-08-18. | source: https://www.nexusmods.com/skyrim/mods/3863 (via Nexus API) | publisher: Nexus Mods | pub_date: 2015-08 (last update) | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C2. SkyUI for Skyrim Special Edition (mod 12604) has a further 26,908,570 total downloads and 511,335 endorsements, and was still being updated on 2026-12-06 ("full support for all modern game versions"). Across both editions that is about 52.9M downloads for one UI replacement whose pitch is "PC-friendly". | source: https://www.nexusmods.com/skyrimspecialedition/mods/12604 (via Nexus API) | publisher: Nexus Mods | pub_date: 2026-12 (last update) | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C3. Witcher 3 next-gen update 4.0 (Dec 2022) added an option to scale the font size of subtitles, NPC chatter and dialogue choices (Options → Video → HUD Configuration), and an option to pause the game during cutscenes. | source: https://www.videogameschronicle.com/news/the-witcher-3-next-gen-update-full-patch-notes/ | publisher: VGC (reproducing CDPR patch notes) | pub_date: 2022-12 | accessed: 2026-12-11 | confidence: high | class: patch-change
- C4. The same 4.0 patch added options to hide the minimap and quest objectives dynamically when the player is out of combat and not using Witcher senses. It also added a new default map filter that hides clutter icons (question marks, boats), with an "All" toggle to bring them back. | source: https://www.videogameschronicle.com/news/the-witcher-3-next-gen-update-full-patch-notes/ | publisher: VGC | pub_date: 2022-12 | accessed: 2026-12-11 | confidence: high | class: patch-change
- C5. 4.0 also changed the radial menu so bombs, bolts and pocket items switch without opening the inventory, made herbs loot in one interaction with no loot window, added Quick Sign Casting (no radial menu), and added a closer alternative camera. | source: https://www.videogameschronicle.com/news/the-witcher-3-next-gen-update-full-patch-notes/ | publisher: VGC | pub_date: 2022-12 | accessed: 2026-12-11 | confidence: high | class: patch-change
- C6. The Witcher 3 Remastered (launched 2026-09-29 per launch-day coverage) adds an "Accessibility" tab. Its options include Vitality Regeneration Boost, Infinite Breath, Unlimited Item and Boat Durability, Ignore Items' Weight, and Auto Loot Corpses. CDPR said using them does not block trophies. Coverage also mentions a "Bard's Ballad" preset in that tab, and older accessibility options moved into it. | source: https://pushsquare.com/news/2026/08/the-witcher-3-remastered-accessibility-options-include-health-regen-auto-loot-infinite-item-durability ; https://www.techradar.com/gaming/the-witcher-3-wild-hunt-remastered-adds-a-neat-bards-ballad-preset-designed-to-streamline-gameplay-by-offering-a-ton-of-custom-options-you-would-normally-need-mods-for-and-im-eager-to-try-it-out | publisher: Push Square (from CDPR Gamescom stream screenshots); TechRadar (headline/snippet only) | pub_date: 2026-08 / 2026-09 | accessed: 2026-12-11 | confidence: medium | class: patch-change
- C7. "All Quest Objectives On Map" is the 2nd most-downloaded Witcher 3 mod: 3,493,778 total downloads, 81,727 endorsements. It shows every active quest's objectives on the map ("like tracking multiple quests at the same time"). | source: https://www.nexusmods.com/witcher3/mods/943 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C8. Other top Witcher 3 mods remove friction from inventory and looting, or make the HUD configurable:
  - Over 9000 weight limit: 2,900,285 downloads.
  - AutoLoot: 1,131,186. It "eliminates the tedious loot interface".
  - Friendly HUD: 1,105,814. It lets players configure HUD modules and adds 3D markers for quest and NPC tracking.
  - Fast Travel from Anywhere: 2,377,746.

  The Remastered's official Ignore Items' Weight and Auto Loot Corpses options (C6) match the first two. | source: https://www.nexusmods.com/witcher3/mods/3 ; https://www.nexusmods.com/witcher3/mods/315 ; https://www.nexusmods.com/witcher3/mods/365 ; https://www.nexusmods.com/witcher3/mods/324 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C9. Kingdom Come: Deliverance 1's most-downloaded mod is "Bow Dot Reticle", which stops the centre dot from disappearing when using a bow (1,146,506 downloads, 26,444 endorsements). A second mod, "Show Reticle For Bows", does the same thing (162,522). Unlimited Weight has 680,821 downloads. "A Sorted Inventory" has 320,026: it renames about 99% of items with a categorisation prefix, which points to weak inventory sorting. | source: https://www.nexusmods.com/kingdomcomedeliverance/mods/13 ; /mods/636 ; /mods/12 ; /mods/290 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C10. Kingdom Come: Deliverance 2's top mods by downloads:
  - More Carry Weight: 438,955.
  - A permanent reticle for bows and crossbows: 189,020.
  - "Timed Quest Markers": 187,172. It marks quests that have timed portions.
  - "Luck Laid Bare": 169,638. It reveals the hidden weights and odds of the dice.

  The same KCD1 complaint about the aiming reticle comes back, along with demand for information the game hides. | source: https://www.nexusmods.com/kingdomcomedeliverance2/mods/63 ; /mods/12 ; /mods/1579 ; /mods/492 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C11. KCD2 press reception of the UI is split:
  - TheSixthAxis found the inventory and UI "quite nice" in a skeuomorphic medieval style, but said the map, inventory and quest log screens "slide a lot of details and important information off the side of the screens".
  - CogConnected called the UI and inventory management "fairly inelegant and not always easy to grasp".
  - Reviews.org and Roundtable Coop credit KCD2 with inventory and quality-of-life improvements. | source: https://www.thesixthaxis.com/2025/02/03/kingdom-come-deliverance-2-review/ ; https://cogconnected.com/?p=360622 ; https://www.reviews.org/au/games/kingdom-come-deliverance-2-review/ ; https://roundtablecoop.com/?p=10146 | publisher: TheSixthAxis, CogConnected, Reviews.org, Roundtable Coop | pub_date: 2025-02 | accessed: 2026-12-11 | confidence: medium (search snippets, not full reads) | class: player-sentiment
- C12. A Russian-language UI teardown of KCD2 argues that the problem is how the interface is organised and how it works, not how it is drawn. It also says text pop-ups stay on screen until the player holds Esc. | source: https://habr.com/en/articles/925516 | publisher: Habr (individual author) | pub_date: unknown (2025) | accessed: 2026-12-11 | confidence: low (snippet) | class: player-sentiment
- C13. Baldur's Gate 3's most-downloaded Nexus mod is ImpUI (ImprovedUI): 8,327,087 downloads, 90,259 endorsements, marked "NOT MAINTAINED". Its stated purpose is to support the modding scene by removing intrusive in-game warnings, not to fix the player-facing UX. Mod Configuration Menu has 1,861,904 downloads. No inventory-management mod appears in BG3's top 25 by downloads. | source: https://www.nexusmods.com/baldursgate3/mods/366 ; /mods/9162 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high (numbers) / medium (interpretation) | class: mod-signal
- C14. BG3 accessibility, reported second-hand: GamePro.de relays a review finding that the PC version is largely accessible thanks to its genre (turn-based) but that the PS5 version needs more work. VideoGamer notes that BG3 offers "extensive subtitle resizing". Family Gaming Database lists 44 accessibility features. | source: https://www.gamepro.de/artikel/baldurs-gate-3-accessibility,3400090.html ; https://www.videogamer.com/news/baldurs-gate-3-ceo-swen-vincke-praises-amazing-accessibility-tool-that-allows-disabled-gamers-to-play-larians-amazing-rpg ; https://www.familygamingdatabase.com/accessibility/Baldurs+Gate+3 | publisher: GamePro.de, VideoGamer, Family Gaming Database | pub_date: 2023 (approx.) | accessed: 2026-12-11 | confidence: low-medium (snippets) | class: accessibility
- C15. Elden Ring's top UI mod is "Map for Goblins", which marks lootable items on the map ("Loot all the things"): 406,520 downloads. A mod that swaps the button prompts to PlayStation glyphs has 266,851. Elden Ring's UI-mod numbers are an order of magnitude below Skyrim's and Witcher 3's. | source: https://www.nexusmods.com/eldenring/mods/3091 ; /mods/75 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C16. Dragon Age: Inquisition's top QoL and UI mods are "Quicker Looting", which disables the looting animation (456,518 downloads), "No More Fog of War" on maps (418,495), and "Increase Inventory Capacity" (287,167). | source: https://www.nexusmods.com/dragonageinquisition/mods/788 ; /mods/1240 ; /mods/330 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C17. Pathfinder: Wrath of the Righteous:
  - "Toy Box", "500+ cheats, tweaks and quality of life improvements": 1,134,355 downloads.
  - A buff-automation mod (BUBBLES): 252,201.
  - "Enhanced Inventory": 134,351. It adds a search bar to the inventory, stores and the spellbook.

  Players are offloading spell and inventory management. | source: https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/8 ; /mods/195 ; /mods/137 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: mod-signal
- C18. DOS2 Definitive Edition's Nexus QoL mods are small: Toggle Sprint 89,000, carry-weight buff 73,673, "Better Item Borders" (improves the clarity of rarity-coloured borders) 65,671. Nexus is probably not DOS2's main mod venue (unverified belief: Steam Workshop is), so these numbers understate demand. | source: https://www.nexusmods.com/divinityoriginalsin2definitiveedition/mods/11 ; /mods/69 ; /mods/38 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: medium | class: mod-signal
- C19. Gothic, Gothic 2 and Elex barely exist on Nexus. Gothic has 50 mods in total, and its top mod is an HD "User interface replacer" with 1,980 downloads. Gothic 2 has 153 mods, the top one at 3,201 downloads. Elex has 152 mods; its top includes a rebalance that allows stims to be used from outside the inventory (4,641). Nexus is not a valid signal for the Gothic scene (its mods live on other community sites, unverified). | source: https://www.nexusmods.com/gothic/mods/17 ; https://www.nexusmods.com/elex/mods/34 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: high (numbers) | class: mod-signal
- C20. Dragon Age: The Veilguard's official accessibility set:
  - Subtitles: Never, Conversations Only or Always, with size, speaker names, background opacity and name colours.
  - HUD: the Objective Tracker, Mini Map, Combat Text, Player Health and Abilities can each be hidden.
  - First launch: a curated settings screen (UI text size, subtitles, controls, display) is shown. Text size has only two options.
  - Colour blindness: Protanopia, Deuteranopia and Tritanopia filters.
  - Threat: a halo around the player's head warns of incoming melee attacks.
  - Exploration guidance presets: No Assists, Pulse Only, Standard, Directed, Custom.
  - Controls: full keyboard and controller remapping; hold inputs can be switched to tap. | source: https://www.ea.com/games/dragon-age/news/accessibility-spotlight ; https://www.ea.com/en-gb/news/dragon-age-veilguard-accessibility | publisher: EA / BioWare (primary, developer-published) | pub_date: 2024-10 (approx.) | accessed: 2026-12-11 | confidence: medium (read via search summary; developer claims, not tested) | class: accessibility
- C21. Veilguard's Nexus activity is tiny (the top mod has 25,640 downloads) and no UI mod is in its top 25. There is no mod evidence of unmet UI needs, but also little modding at all. | source: https://www.nexusmods.com/dragonagetheveilguard/mods/731 (via Nexus API) | publisher: Nexus Mods | pub_date: unknown | accessed: 2026-12-11 | confidence: medium | class: mod-signal
- C22. Gothic 1 Remake has shipped: early June 2026 (5 June per G2A, 6 June per WellPlayed). PC Gamer, Game Informer, RPGSite and others reviewed it. | source: https://www.g2a.com/news/reviews/gothic-1-remake-review/ ; https://www.well-played.com.au/?p=453709 ; https://pcgamer.com/games/rpg/gothic-1-remake-review | publisher: G2A News, WellPlayed, PC Gamer | pub_date: 2026-06 | accessed: 2026-12-11 | confidence: medium-high | class: ui-fact
- C23. Player feedback on the Gothic 1 Remake UI (Steam discussions):
  - The near-absent HUD (only a health bar, other elements appear when needed) is praised as part of the immersion.
  - Complaints: item-pickup symbols are cluttered, there is no visual cue when stealing, the UI is "too clean and generic", and players want options to configure and move UI elements.
  - Gamespace says the UI changes make it feel smoother than the original. | source: https://steamcommunity.com/app/1297900/discussions/0/600771501980961320 ; https://steamcommunity.com/app/1297900/discussions/0/600771833432704125 ; https://gamespace.com/all-articles/news/gothic-1-remake-pc-review/ | publisher: Steam Community (players), Gamespace | pub_date: 2026-06 | accessed: 2026-12-11 | confidence: low-medium (search snippets) | class: player-sentiment

## Patterns across games

- **Carry weight and looting friction is the single most-modded complaint.** Weight-limit mods sit near the top for Witcher 3, KCD1, KCD2, DAI and DOS2. Loot-speed and auto-loot mods sit near the top for Witcher 3 and DAI. CDPR made both official options in the Witcher 3 Remastered (C6, C8, C9, C10, C16, C18). Plan an official carry and loot QoL toggle rather than leave it to mods.
- **Quest and objective visibility on the map is a strong unmet need.** Witcher 3's #2 mod puts all quest objectives on the map; KCD2 adds markers for timed quests; DAI removes fog of war; Elden Ring maps loot (C7, C10, C15, C16).
- **The HUD converges on "minimal by default, configurable per element, contextual".** Examples: W3 4.0's dynamic minimap and objective hiding, Veilguard's per-element hiding, Friendly HUD's modular HUD, and praise for the Gothic 1 Remake's near-absent HUD paired with requests for configurability (C4, C8, C20, C23).
- **Subtitle and text scaling is now standard and was patched in where it was missing.** W3 added it in 2022; Veilguard ships size, background opacity and speaker names; BG3 is noted for subtitle resizing (C3, C14, C20).
- **Immersion-first games split from players on aiming aids and hidden information.** KCD hides the bow reticle and the dice odds, and its most-downloaded fixes put them back. The Gothic 1 Remake's lack of a stealing cue drew complaints (C9, C10, C23). Removing a feedback cue for immersion gets modded back in.
- **Inventory sort and search is missing in dense RPGs.** See KCD1 "A Sorted Inventory", Pathfinder "Enhanced Inventory" (search bar), and DOS2 rarity-border clarity (C9, C17, C18).
- **"PC-friendly" is a selling point when the base UI is console-first.** SkyUI has about 53M downloads (C1, C2).

## Leads worth chasing

- SkyUI's feature list: Nexus pages return 403. Query the Nexus API `description` field for mod 3863 or 12604, or the SkyUI GitHub/wiki (columns, sorting, search, item icons, MCM).
- The original Can I Play That reviews of BG3, Elden Ring, KCD2 and Veilguard (only second-hand found). Also the Game Accessibility Guidelines basic/intermediate lists, to map against C20.
- Official Witcher 3 Remastered patch notes on thewitcher.com: full UI/HUD list and the Bard's Ballad contents.
- GameStar and PC Games (DE) reviews of the Gothic 1 Remake for UI and controls remarks. The PC Gamer review body did not load.
- Elex 1/2 and Risen reviews (GameStar, RPS) for UI and controls criticism.
- DAI PC launch inventory and controls complaints (2014 PC Gamer / RPS).
- Reddit "best RPG UI" threads (r/rpg_gamers, r/truegaming) for the most-praised UI.
- Nexus unique-downloads field (if the API exposes it), and Steam Workshop subscriber counts for DOS2 and Pathfinder.

## Looked for, not found

- Q1 (which RPG UI players most often call the best, and why): no source retrieved this round.
- What SkyUI adds feature by feature: the page was blocked (403). Only the "PC-friendly" summary is evidenced.
- Complaints about the DAI PC inventory, the pre-4.0 Witcher 3 inventory, Elden Ring's cryptic UI, Gothic 1/2 controls jank, and Elex/Risen UI: not reached within budget.
- Veilguard UI reception from players or the press: only EA's own accessibility pages surfaced.
- GameStar, Eurogamer and RPS review remarks: none retrieved.
- Pillars of Eternity 1/2, Pathfinder Kingmaker, Risen 1–3: no material gathered (Nexus for WotR only).
- Gothic and Elex mod signal: Nexus has almost nothing (C19). The real venues were not checked.
