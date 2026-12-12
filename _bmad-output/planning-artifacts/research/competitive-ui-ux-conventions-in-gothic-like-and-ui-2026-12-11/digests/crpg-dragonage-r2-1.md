# Digest — CRPGs and Dragon Age — round 2

Scope: BG3, DOS2, Pillars 1/2, Owlcat Pathfinder, Dragon Age Origins / Inquisition / Veilguard.
Budget used: 19 tool calls, ~11 sources read or seen in search snippets. Several primary pages did not serve
(EA Answers 403, divinity.fandom 402, PC Gamer and GamesRadar bodies truncated by the fetcher), so a number of
claims rest on search-result snippets. Those are flagged "(snippet)" and graded down.

## Findings

- C1. BG3: an item is marked as a ware from its right-click context menu ("Add to Wares"), also for items not yet picked up (context menu "Pick Up" then "Add to Wares"); Shift + left-click on an inventory item is a shortcut to mark it; at a trader a "Sell Wares" button (bottom left of the trade UI) sells every marked item at once. Article describes the Early Access build, so placement may have changed since. | source: https://www.gosunoob.com/baldurs-gate-3/wares-bg3/ | publisher: GosuNoob | pub_date: 2023-07 | accessed: 2026-12-11 | confidence: medium | class: ui-fact
- C2. BG3: equipping a marked item removes its wares tag, so worn gear is never sold by "Sell Wares". (snippet) | source: https://dotesports.com/baldurs-gate/news/baldurs-gate-3-how-add-to-wares-works-and-when-to-use-it-in-bg3 | publisher: Dot Esports | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: ui-fact
- C3. BG3 (release build): Game8 states the Sell Wares button is no longer on the Barter screen and is found only on the Trade screen; conflicts with C1's EA-era "switch to Barter" description. Unresolved; Game8 is the more recent account. (snippet) | source: https://game8.co/games/Baldurs-Gate-III/archives/420520 | publisher: Game8 | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: ui-fact
- C4. BG3 hotfix 28: Larian fixed a bug letting players add items that cannot be wares (e.g. pact weapons) to wares by selecting them together with an eligible item — confirms the context menu acts on a multi-selection and that some item classes are excluded from wares. (snippet of article) | source: https://www.pcgamer.com/games/baldurs-gate/larian-teases-something-so-small-before-something-so-big-as-baldurs-gate-3-gets-its-28th-hotfix | publisher: PC Gamer | pub_date: unknown | accessed: 2026-12-11 | confidence: medium | class: patch-change
- C5. BG3 players report "Sell Wares" greyed out with gems and rings marked; a reply suggests items sent to camp do not count — the batch-sell only reads the active inventory. (snippet) | source: https://steamcommunity.com/app/1086940/discussions/0/4848777893536949612 | publisher: Steam Community | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: player-sentiment
- C6. Larian design lead Nick Pechenin (r/Games AMA) said Larian is "taking notes on all of the UI mods" for BG3, that they "worked very hard to bring the complexity of an open world DnD adventure to videogame format", and "We had more improvements in mind that we just couldn't cram into our releases". The most popular BG3 mod on Nexus is a UI overhaul with almost 8 million downloads. GamesRadar reports the same AMA (one upstream). | source: https://consolepcgaming.com/larian-is-borrowing-baldurs-gate-3-ui-mod-ideas-for-divinity | publisher: Console & PC Gaming (CPG) | pub_date: 2026-01 | accessed: 2026-12-11 | confidence: high | class: design-rationale
- C7. Same report: the mod download figure is read as players wanting better inventory management, party screens and combat UI (writer's inference, not Larian's words). | source: https://consolepcgaming.com/larian-is-borrowing-baldurs-gate-3-ui-mod-ideas-for-divinity | publisher: CPG | pub_date: 2026-01 | accessed: 2026-12-11 | confidence: low | class: mod-signal
- C8. BG3 rarity tiers, in order: Common, Uncommon, Rare, Very rare, Legendary, plus a separate "Story Item" tier (the wiki page gives no colours). | source: https://bg3.wiki/wiki/Rarity | publisher: bg3.wiki | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: ui-fact
- C9. Pathfinder: Wrath of the Righteous: the in-game encyclopedia is "hidden away in a series of menus" and split into small articles, better for reference than learning (guide by u/OwlcatStarrok, 2023). | source: https://devtrackers.gg/pathfinder/p/830eca8f-spoiler-free-new-player-guide-to-wrath-of-the-righteous-part-1-fundamentals-mechanics-and-adventuring | publisher: devtrackers.gg (Reddit post mirror) | pub_date: 2023 | accessed: 2026-12-11 | confidence: medium | class: player-sentiment
- C10. Wrath of the Righteous: hold Tab to highlight interactable objects and NPC names; press Y then hover / right-click an enemy for a full inspection panel (stats, ability scores, active spells, immunities); inventory on hotkey I; check results go to the combat log. | source: same as C9 | publisher: devtrackers.gg | pub_date: 2023 | accessed: 2026-12-11 | confidence: medium | class: ui-fact
- C11. Dragon Age: Inquisition patch 5 added a party storage chest (Skyhold Undercroft), framed by PC Gamer as an answer to players wasting limited inventory slots on keepsake items. (headline read; body via snippet) | source: https://www.pcgamer.com/dragon-age-inquisitions-fifth-patch-will-add-party-storage | publisher: PC Gamer | pub_date: 2015 (unknown month) | accessed: 2026-12-11 | confidence: medium | class: patch-change
- C12. DA:I later patch notes moved a few non-herb crafting materials that were filed under the Herbs inventory section into "Other" — the inventory is split into fixed category sections. (snippet) | source: https://forums.ea.com/discussions/dragon-age-franchise-discussion-en/dragon-age-inquisition-patch-11-notes/7407794/replies/7407800 | publisher: EA Forums (BioWare patch notes) | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: patch-change
- C13. DA:I PC patch 3 (Jan 2015) focused on bugs plus a walk key bind and mouse cursor scaling — PC-control gaps fixed after launch. (snippet) | source: https://www.pcgamer.com/walk-dont-run-with-dragon-age-inquisitions-third-pc-patch | publisher: PC Gamer | pub_date: 2015-01 | accessed: 2026-12-11 | confidence: medium | class: patch-change
- C14. Dragon Age: The Veilguard: loot items tagged "Valuable" are sold through a dedicated "sell valuables" option at a merchant with a "sell all" action. (snippet) | source: https://www.pcgamer.com/games/dragon-age/veilguard-valuables-sell | publisher: PC Gamer | pub_date: 2024-11 (approx.) | accessed: 2026-12-11 | confidence: medium | class: ui-fact
- C15. Veilguard: selling a valuable to a faction merchant yields a little gold and about +3 strength for that faction, so the junk category doubles as a faction-progress sink. (snippet) | source: https://www.gamesradar.com/games/dragon-age/dragon-age-veilguard-valuables | publisher: GamesRadar+ | pub_date: 2024-11 (approx.) | accessed: 2026-12-11 | confidence: medium | class: ui-fact
- C16. Veilguard player report: inventory "almost full" and merchants claim there are no valuables to sell. (snippet) | source: https://forums.ea.com/discussions/dragon-age-franchise-discussion-en/inventorymerchant-issues-cant-sell-valuables/7442109 | publisher: EA Forums | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: player-sentiment

## Patterns across games

- **Batch-sell junk is the convergent convention**: BG3 (player-marked "wares" + "Sell Wares", C1–C4) and Veilguard (system-tagged "Valuables" + "sell all", C14) both separate "stuff to sell" from gear and sell it in one click. BG3 lets the player mark (context menu or Shift+click); Veilguard tags at the source. Both keep equipped or excluded items out (C2, C4).
- **Batch actions need clear scope**: BG3's greyed button when items sit in camp (C5) and the multi-select wares bug (C4) show that one-click actions must state what they read (carried vs stash) and which classes they skip.
- **Storage arrives as a patch fix when inventory is capped**: DA:I added party storage after launch (C11); BG3 relies on a camp stash and "send to camp" (not evidenced this round).
- **Developers concede the UI gap**: Larian's lead says UI improvements were cut, and the top BG3 mod is a UI overhaul (C6). Budget UI QoL as a first-class feature, not polish.
- **Deep rules text lives in an encyclopedia that players find buried** (Owlcat, C9); in-context inspection (Y + hover, C10) carries the load.

## Leads worth chasing

- BG3 current build wares behaviour: Larian's own Patch 1–8 notes on larian.com / Steam news (search "wares" in each), to resolve C1 vs C3.
- Nested / lockable tooltips are evidenced for other games in snippets (Crusader Kings 3, Old World lock a tooltip and open one above it; Path of Exile 2 pinned tooltips chained to a second layer, and a Third Edict patch broke deeper chaining — pathofexile.com forum thread 3831203). A good reference set if Owlcat evidence stays thin.
- The r/Games Pechenin AMA thread itself (linked from CPG) for any concrete UI items.
- BioWare blog patch 5 notes for DA:I (blog.bioware.com) for exact inventory cap numbers and storage details.
- BG3 tooltip options: Larian patch notes on "tooltip delay" / expanded tooltips (T to expand), not reached.

## Looked for, not found

- Owlcat encyclopedia links inside tooltips ("tooltip in tooltip"): no source found this round; only the buried-encyclopedia remark (C9).
- BG3 tooltip expand / pin and delay settings: not reached.
- BG3 area loot / loot-all, stack splitting, "send to camp" context-menu list from a primary source: not found (bg3.wiki "Wares" redirects to Traders and "Trading and item pricing" has no wares or stack content).
- Item rarity colours: BG3 colours absent from bg3.wiki Rarity page; DOS2 rarity page refused (HTTP 402) and search found no source. Pathfinder and Dragon Age rarity colours not reached. No colour claim is made.
- DA:I 2014 PC launch community concerns post (EA Answers, 403) and the exact DA:I inventory cap: not retrieved.
- Veilguard HUD, radial and toast placement; Pillars of Eternity stash / inventory; DA:Origins: not reached within budget.
- BG3 PC vs console UI statements from Larian: none found.
