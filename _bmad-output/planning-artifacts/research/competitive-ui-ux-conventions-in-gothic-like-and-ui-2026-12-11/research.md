---
title: 'competitive research: UI/UX conventions in Gothic-like and UI-acclaimed RPGs'
type: 'competitive'
topic: 'UI/UX conventions in Gothic-like and UI-acclaimed RPGs'
decision: 'Set the game-wide UI rules and visual direction for the gds-ux run (DESIGN.md tokens + EXPERIENCE.md information architecture, interactions, QoL, HUD)'
source: 'native run (parallel web research, 2 rounds, 8 assistants + 1 verifier)'
status: complete
preset: 'standard'
validation: 'normal'
claims_verified: 10
claims_unverified: 15
claims_disputed: 2
created: '2026-12-11'
updated: '2026-12-11'
---

# Competitive research: UI/UX conventions in Gothic-like and UI-acclaimed RPGs

**Decision this research serves:** Set the game-wide UI rules and visual direction for the gds-ux run (DESIGN.md tokens + EXPERIENCE.md information architecture, interactions, QoL, HUD).

**Scope:** Gothic 1/2 and the Gothic 1 Remake (2026), Risen, Elex, Kingdom Come: Deliverance 1/2, The Witcher 3, Baldur's Gate 3,
Divinity: Original Sin 2, Pillars of Eternity, Pathfinder, Skyrim (vanilla vs SkyUI), Elden Ring, Dragon Age. Evidence comes from
patch notes, developer statements, reviews, mod download counts (Nexus API, 2026-12-11) and platform accessibility guidance.
Risen 1–3, Elex 1 and Gothic 3 were not reached (see Open questions).

**Reading the labels:** unmarked claims rest on a high-confidence source; labels in brackets give lower confidence or
the verification status (verified = confirmed by an independent source). Each source's grade is in the Source appendix.

## Executive summary

**What to do:** keep the HUD and the world sparse in the Gothic way (no minimap, no quest markers, a map you own, a
diary in the hero's voice), and invest the saved effort in making **menus fast**. The lineage keeps its identity in the
HUD and world rules, and fails in menu mechanics.

Three findings drive this:

1. **Gothic players accept and defend the sparse world but punish clumsy menus.** The Gothic 1 Remake shipped (5 June
   2026) with no minimap "very strictly kept" [29], no waypoints [25] and a map that is an owned item (medium) [30], the
   same rule the Gothic 2 manual documents [23]. RPG Site praises the marker-less map and two reviews praise the new
   glossary [25][26]. Most of the criticism lands on menus: the map opens only through the inventory, has no zoom and
   can't be read while moving [27]; quests have no categories [26]; sorting was missing (medium) [72], since patched
   [32][31]; and mods add trade sorting and a hotbar visible inside the inventory [34]. Elex
   2's menus were panned as "cluttered" [38].
2. **The quality-of-life (QoL) features that won are the ones that cut steps, and studios had to patch them in.**
   Witcher 3's patch 4.0 added quick use without the inventory, one-press herb looting and HUD that hides out of combat [3][4]; SkyUI
   (about 53M downloads [12][13]) replaced console menus with one searchable, sortable list [10]; carry-weight mods
   rank near the top for Witcher 3, both KCDs and Inquisition, and loot-speed mods for Witcher 3 and Inquisition
   [44][45][46][47]; CD Projekt shipped both as options in the 2026 Witcher 3 Remastered [42][43]. Larian's design lead says the BG3 team is "taking notes on all of
   the UI mods" [18].
3. **Readability is judged apart from beauty.** KCD's period look is carried by type and illustration [36][20], yet its
   serif subtitles, Witcher 3's and Elden Ring's small text, and Gothic's bitmap font drew complaints and fixes
   [20][3][40][37]. Platform guidance gives hard floors: 18 px body text at 1080p on PC, scalable to 200%, contrast
   4.5:1 measured at the worst patch of a textured panel [54][55].

The rules derived from this, R1–R17, grouped by the `gds-ux` document they feed, are in **Recommendations**; R7–R11
(menu speed) carry the main finding.

**Biggest caveat:** few primary sources describe the *look* of the Gothic Remake's menus, original Gothic 1/2 HUD
positions, or Risen/Elex 1 UIs; the visual direction must come from the user's own reference picks in `gds-ux`, not
from this report. Several BG3 and Remake facts rest on guide sites or search excerpts (confidence flagged per claim).

## 1. Information and item feedback

**Layered tooltips are the acclaimed pattern.** BG3 shows a short tooltip by default, expands it in place on Left Alt
and opens a pinned examine view on T [1][2]; a mod making Alt a toggle shows demand for a no-hold option (medium) [65].
Owlcat's Pathfinder: Wrath of the Righteous (WotR) puts deep rules in an encyclopedia players call "hidden away in a series of menus", and
relies on in-context inspection (Y + hover) instead [53]. No evidence of nested "tooltip in tooltip" links was found this
run. For timing, a primary source recommends hover feedback within 100 ms, reveal after the pointer rests 300–500 ms, keep it open
until the pointer has been away more than 500 ms [57]; tooltips must not be the only home of essential information and
should support keyboard focus [58]. No game exposes a tooltip-delay setting in the sources read (BG3's options list has
none [1]).

**Comparison: players complain about not knowing what an item is compared against, not about the colours.** Elden Ring shows the new value beside the current
one, blue for better and red for worse (medium, single source; unverified) [7]. Veilguard's shop comparison "doesn't show
whether or not that item is equipped" (EA community manager) [8]; Pillars backers asked which character a comparison
refers to (low, titles only) [9]; KCD1 lacked easy armour comparison (low) [63]. A comparison must name what it compares
against.

**Quality without loot colours.** KCD2 shows item quality as a Roman numeral (I–III, plus a crafted "M"/master tier)
beside the name [5][6] (verified); whether the badge also uses colour is disputed — a search snippet from another guide
describes bronze/silver/gold seals (low, no source row) and neither [5] nor [6] mentions colour. KCD2 icons also carry state badges: stolen (red hand), bloodied, dirty, quest, perk-upgraded [5], and its
1.2 patch fixed the stolen marker being lost in the stash [14] — players notice when state markers fail. BG3 uses
Common → Legendary tiers plus a separate Story Item tier [66]. Rarity colours descend from Angband and Diablo and were spread by
WoW, whose ladder runs grey, white, green, blue, purple, orange (medium) [74]; the account of their origin gives no readability
rationale for them [59], and accessibility guidance advises against relying on colour alone [55].

**Notifications.** No authoritative source on toast placement or duration in RPGs was found. KCD2 puts minor
notifications (merchant, reputation, items) in screen corners and keeps tips top-left until Esc is held [19]; the same author,
in a second UI analysis, faults hint text that stays until Esc is held (medium) [20]. The Gothic
Remake pre-release drew complaints about redundant pickup symbols ("just give us the name") and a nagging new-item "!"
marker, with a request to make the marker toggleable (low–medium, one poster) [33].

## 2. Interaction and quality of life

**Quick use without opening the inventory is the most-patched QoL axis.** Patch 4.0 lets Witcher 3 players switch bombs,
bolts and pocket items from the radial menu, adds Quick Sign Casting and loots herbs with one press, without a loot
window [3]; KCD2 1.2 added numpad binds for its quick-access wheel [14]; a
Gothic Remake mod keeps the hotbar visible while the inventory is open [34]. Gothic 2's number keys held weapons and
spells [23].

**The convergent inventory toolkit is SkyUI's:** one panel instead of two lists, full-text search, sortable stat columns,
columns the player can show or hide, category icons, status icons (favourite, stolen, enchanted, poisoned), configurable
text size, and prompts that follow the current key bindings [10]. Barter and container screens reuse the same panel with
two tabs and a carry-weight readout, and SkyUI moved "Take All" so players no longer press it by mistake when they mean "Store" [10]. Its stated
aim is mouse-and-keyboard comfort and less wasted screen space [10]. Search and sorting are recurring gaps elsewhere:
Pathfinder WotR's "Enhanced Inventory" adds a search bar [48], KCD2 has no search [19], and KCD1's "A Sorted Inventory"
renames items with category prefixes to work around weak sorting [45]. The Gothic Remake shipped without sorting options (medium) [72];
patch 1.0.2 improved sorting [32] and Feature-Update #1 (October 2026) reworked the inventory again [31].

**Batch-selling junk is a shared convention.** BG3: right-click "Add to Wares" (or Shift+click), then one "Sell Wares"
button at the trader sells all marked items [15] (verified); equipping an item removes its mark (low) [73]. Whether the button sits on the
trade view or the barter screen in the release build is disputed [16]; a hotfix closed a multi-selection exploit, which
confirms the context menu acts on several items at once [17]. Veilguard pre-tags loot as "Valuable" and sells it with
"sell all" [52].

**Storage and weight are patched in when missing.** Dragon Age: Inquisition added party storage in patch 5 [51] and
Witcher 3 Remastered ships options to ignore item weight and auto-loot (substance verified, exact labels not) [42][43].

**Gothic's own input history.** Gothic 2 Gold was keyboard-first: TAB opens the inventory, movement keys move the
selected slot, Ctrl/left mouse uses, ALT trades a whole stack, and mouse use was an option in the settings [23]. A 2002
review (Gameswelt) found Gothic 2's trade and inventory much easier than Gothic 1's "back-and-forth shuffling" [24].

## 3. Screen architecture and HUD

**HUD: minimal by default, contextual, configurable per element.** Witcher 3's patch 4.0 added options to hide the minimap and
objectives outside combat or Witcher senses [3][4] (verified), plus a map filter that hides clutter icons [3]. Elden Ring's
Auto HUD hides everything but the compass, though guides tell players to turn it to On [21][22]. Veilguard lets each HUD
element be hidden [50]. The Gothic Remake HUD "only activates when needed or when you interact with something" (medium)
[64]; the claim that bars appear only with a weapon drawn is **unverified**: the only hint is a mod page that mentions a vanilla "Show HUD Bar"
setting with a dynamic value. KCD2's always-on HUD (compass, bottom status bar, horse placeholder) is criticised as not
contextual [19].

**The compass survives minimalism; the minimap does not.** The Gothic Remake has no minimap and no waypoints by design
[29][25]; mods add a compass and a map overlay [34]. KCD2's Hardcore mode keeps a marker-less compass (medium)
[77], and KCD1 mods add cardinal directions (low–medium) [71]. Elden Ring's Auto mode keeps only the compass [21].

**Menu architecture: one hub with tabs, plus direct keys.** KCD2 uses one horizontal hub (map, quests, inventory,
character, crafting, codex) cycled with A/D or top tabs [19]. Gothic 2 used one key per screen: C character, L/N logbook,
M map "if you own one" [23]. The Gothic Remake routes the map through the inventory, which a reviewer faults [27].

**Inventory: a list with columns beats a grid for large RPG inventories on PC.** SkyUI [10] and KCD2's categorised table
[19] are lists. KCD2 is faulted for putting the detail panel on the left, the right or both sides, depending on the screen [19]; SkyUI lets the player place
the item card [10]. (Counterpoints are under Contrary evidence.)

**The Gothic inventory does not take over the world.** One pre-release player praised an inventory that leaves the world
visible (low) [33]; the game does not pause while it is open (low, pre-release) [69].

**Journal and knowledge.** Gothic 2's manual answers "what do I do next?" with "read the logbook" [23]; the Remake's
diary is written from the hero's perspective [30] and its new Glossary (every NPC and place met, by camp, with friendly /
trainer / dead status) was praised [25][26]. Its weak point is categorisation: main and side quests are not separated
[26]. Elex 2 is panned for making the player return to the menu to select each quest step [39].

**Focus names.** Classic Gothic labels the targeted NPC, monster or item with a focus name; community extensions colour it
by attitude (friendly green, neutral white, angry orange, hostile red) [35] and show the target's health bar only on
focus (low–medium) [75] — mod ideas, not vanilla. KCD2 offers an Alt quick-interaction (greet, trade, shout) without a
full dialogue [19]. Gothic 2 shows pickpocket risk as text in the dialogue, not a HUD meter [23].

## 4. Visual identity

**Period look through type and illustration, not frames.** KCD uses the blackletter Maximilian for its logo and the
Renaissance roman 1529 Champ Fleury for menus and stats [36], on manuscript-style map and codex pages; a 2025 breakdown
praises how KCD2's UI is drawn ("with soul") and criticises how it is built [20]. KCD keeps blackletter out of running text.

**Where it breaks: readability.** KCD2's serif subtitles are hard to read while riding [20]; Witcher 3 had to add
subtitle and dialogue font scaling in 2022 [3][4]; Elden Ring's small text draws a Eurogamer critique (low, snippet) [40]
and a larger-font mod (medium) [41]; Gothic 1/2's bitmap font is "almost unreadable" at high resolutions (medium) [37].

**The Gothic Remake's look.** Alkimia, the Remake's studio, draws its art direction from Baroque painting (light, colour, strong contrast) [61];
its demo patch reworked UI textures to look more "worn down" (medium) [62]. One fan called the pre-release UI "too clean
and generic" [33]; Notebookcheck found the saturated palette "somewhat exaggerated" [28]. No source describes the
Remake's menu colours, typeface or frames.

No source states a preference between dark-on-parchment and light-on-dark panels; the rule that applies is contrast
measured at the lowest-contrast area of a textured background [55].

## 5. Player voice and accessibility

**Mods show the unmet needs, with numbers** (Nexus API, total downloads, 2026-12-11):

| Need | Evidence |
|------|----------|
| PC-friendly menus | SkyUI ≈ 26.0M (LE) + 26.9M (SE) [12][13]; 1.48M Workshop subscribers [11] |
| Carry weight | Witcher 3 "Over 9000" 2.90M, KCD1 Unlimited Weight 0.68M, KCD2 More Carry Weight 0.44M [44][45][46] |
| Looting friction | Witcher 3 AutoLoot 1.13M, Inquisition Quicker Looting 0.46M [44][47] |
| Quest objectives on the map | Witcher 3 "All Quest Objectives On Map" 3.49M (its #2 mod) [44] |
| Restored aiming feedback | KCD1 "Bow Dot Reticle" 1.15M (its #1 mod), KCD2 reticle 0.19M [45][46] |
| Hidden information revealed | KCD2 "Luck Laid Bare" (dice odds) 0.17M, "Timed Quest Markers" 0.19M [46] |
| Inventory search | Pathfinder WotR "Enhanced Inventory" 0.13M [48] |
| UI overhaul | BG3 ImpUI 8.3M (aimed at modding warnings, not UX) [49] |

Gothic and Elex barely exist on Nexus (top Gothic mod ≈ 2k downloads), so Nexus is not a signal for that scene [68].

**Removing feedback for immersion gets modded back.** KCD1's most-downloaded mod restores the bow reticle; KCD2 mods reveal
dice odds and quest timers [45][46]; Gothic Remake players asked for options to configure the UI [33] and to move the HUD
(medium) [76].

## 6. Accessibility floor

Primary guidance:
- body text: ≥ 18 px body height at 1080p on PC, scalable to 200%; glyph text inside button prompts counts too [54];
- a plain sans-serif option alongside stylised fonts; sentence case for running text; left-aligned blocks; ≤ 80
  characters per line, line spacing ≥ 1.5 [54];
- toasts, notifications and in-world prompts meet the same size rules; an outline lets prompts read over any background
  [54];
- contrast 4.5:1 (3:1 for text ≥ 36 px or inactive), 7:1 in a high-contrast mode; measured at the worst patch of a
  textured background; never colour alone [55];
- subtitles: about 38 characters per line, two lines, 50% backplate by default plus a stroke, speaker names, light
  speaker colours (no mid-red), about 2–2.5 s per line, bottom centre and moved up when UI would overlap [56].

Veilguard is the current shipped reference: subtitle size, background and speaker-name options, per-element HUD hiding,
colour-blind filters, full key remapping and a settings screen on first launch [50].

## Cross-dimension insights

1. **Be sparse in the world, generous in the menus.** Every dimension points the same way: the Gothic identity (no
   minimap, map as an item, a diary in the hero's voice, focus names, skill info in dialogue) is documented [23], kept on
   purpose [29] and praised by RPG Site for the marker-less map [25], while most criticised points are menu mechanics —
   map access [27], sorting [72], quest categories [26], Elex clutter [38]. (The Remake also drew combat complaints such
   as lock-on and aim assist; those are outside the UI.) The design budget should go into menu speed, not HUD widgets.
2. **Immersive defaults need an escape hatch.** Minimap, reticle and dice odds were removed for immersion and
   modded back [45][46][34], and Remake players asked to move and configure the HUD [33][76]; guides advise turning off Elden Ring's Auto HUD [22]. Ship the
   immersive choice as the default and the informative one as an option.
3. **Period style and readability live in different layers.** KCD shows that a display face and illustration can carry
   the period look [36][20], while body text, numbers and subtitles must meet the 18 px / 4.5:1 floor [54][55]. Fonts
   players found too small or illegible got mods or patches later [3][37][41].
4. **Grounded tone and accessibility agree on quality signals.** Colour-only rarity is a loot-game convention with no
   readability basis [59] and fails the colour-alone rule [55]; KCD2's numeral plus state badges [5] suit a game with
   theft, trespass and grounded loot.
5. **What studios patched in later is the cheapest QoL to build in now:** quick use from the bar, one-press single-item
   pickups, text scaling, HUD hiding, sorting, party/remote storage, weight options [3][14][32][51][42].

## Contrary evidence

The red-team pass was off for this run. Disagreements in the sources: Diablo II's grid inventory is often named the best
inventory (low) [60] against the list-with-columns trend; some players find SkyUI's dense list a "cognitive overload"
[70]; Elden Ring's sparse UI is defended by some critics as fitting discovery [67]; the studio frames the
Gothic Remake's map-through-inventory as immersion [30] while one reviewer calls it poor UX [27].

## Recommendations

Bound to the `gds-ux` spines. Confidence basis in brackets.

**EXPERIENCE.md — HUD & Diegetic UI**
- R1. Default HUD: no minimap, no quest markers; bars and target info appear in context (combat, damage, focus); every
  HUD element can be hidden or shown in options; offer an optional marker-less compass. [high: [3][4][21][29][50]; compass option medium: [34][77]]
- R2. The map stays an owned item (lineage rule) but gets its own key and zoom, and can be read without opening the
  inventory first. [high for the complaint [27]; the fix is a design inference]
- R3. Focus name on targeted NPCs and items is the primary interaction cue; consider attitude-tinted names as an option
  (never colour alone). [medium: [35][55]]

**EXPERIENCE.md — Information Architecture**
- R4. One menu hub with tabs (cycled by keys) plus a direct key per screen (inventory, diary, map, character). [medium:
  [19][23]]
- R5. Diary in the hero's voice plus a glossary of people and places (by camp, with friendly / trainer / dead status);
  quests split into main / side / done. [high: [25][26][30]]
- R6. Detail panel always in the same place on every inventory-like screen (inventory, loot, trade, crafting). [medium:
  [19][10]]

**EXPERIENCE.md — Component and interaction patterns**
- R7. Inventory as one list panel with category filters, text search, sortable columns (value, weight, key stat), and
  state badges (stolen, quest, equipped, new). Trade and container screens reuse it as two sides with a weight readout.
  [high: [10][19][48][45]]
- R8. Tooltips in layers: short on hover after a 300–500 ms rest, expanded with a held or toggled key, pinned in an
  examine view with another key; keyboard-reachable. Essential data also appears in the detail panel. [high: [1][2][57][58]]
- R9. Comparison next to the current value with direction (sign or arrow plus colour), naming what it compares against.
  [medium: [7][8][9]]
- R10. Right-click context menu on every item with its verbs (use, equip, drop, mark as junk, split); multi-select with
  Shift; "sell all junk" at traders; "Take All" never shares a key with "Store". [medium: [15][17][10]; "split" is a
  design inference]
- R11. Quick bar usable from the HUD and visible inside the inventory; single-item world pickups skip the loot window.
  [high: [3][14]; hotbar inside the inventory medium: [34]]
- R12. Options for carry weight and loot speed, with the immersive setting as the default. [high: [42][43][44][45][46][47]]

**DESIGN.md — Typography, colours, components**
- R13. Two type roles: a period display face for titles and headings only; a highly legible body face (and a plain sans
  option) for everything read. Body ≥ 18 px at 1080p, UI scale to 200%. [high: [36][20][54]]
- R14. Panel textures allowed (parchment, wood, leather) only if text holds 4.5:1 at the worst patch; outline or
  backplate for any text over the world. [high: [55][56]]
- R15. Item quality as a numeral or badge on the icon, colour optional; state badges as shapes. [medium: [5][6][55][59]]
- R16. Subtitles per Ian Hamilton's guidance (38 characters × 2 lines, backplate, speaker names). [high: [56]]

**Process**
- R17. Collect 5–10 reference screenshots of UIs the user likes into the `gds-ux` run's `imports/`: this report found
  too little primary evidence on the visual look of Gothic-lineage menus to pick a style for them. [—]

## Open questions

- **Gothic Remake menu look** (colours, typeface, frames), HUD bar behaviour and focus names: answer by playing it or from
  the user's own screenshots.
- **Original Gothic 1/2 HUD positions and Risen 1–3 / Elex 1 / Gothic 3 UIs:** not reached; check the Game UI
  Database (gameuidatabase.com) by hand, because it refuses automated fetches, or do a Deepen run on German sources.
- **Toast placement and duration conventions:** no authoritative source; decide in `gds-ux` and playtest.
- **Nested tooltips (Owlcat, BG3 keyword links):** no evidence retrieved; check in game.
- **Which RPG UI players rate best:** only weak sources (Diablo II's grid in press lists [60]).
- **BG3 "Sell Wares" placement** in the release build, and Elden Ring's blue/red comparison: single-source.

## Source appendix

| # | Supports | Publisher | Pub date | Accessed | Confidence |
|---|----------|-----------|----------|----------|------------|
| [1] | BG3 tooltip keys (Left Alt expand, T examine/pin), no delay option; Alt-toggle mod | [bg3.wiki — Options](https://bg3.wiki/wiki/Options) | unknown | 2026-12-11 | high |
| [2] | BG3 Expand Tooltip = Left Alt (independent check) | [Shacknews](https://shacknews.com/article/136508/pc-controller-buttons-baldurs-gate-3) | unknown | 2026-12-11 | medium |
| [3] | Witcher 3 4.0: HUD hide out of combat, map filter, font scaling, radial quick use, Quick Sign, one-press herbs | [VGC (CDPR notes)](https://www.videogameschronicle.com/news/the-witcher-3-next-gen-update-full-patch-notes/) | 2022-12 | 2026-12-11 | high |
| [4] | Witcher 3 4.0 HUD hide + font scaling (independent check) | [Pure Xbox](https://www.purexbox.com/news/2022/12/cdpr-details-the-witcher-3-next-gen-feature-list-with-update-4-0-patch-notes) | 2022-12 | 2026-12-11 | high |
| [5] | KCD2 Roman-numeral quality, state badges on icons | [Method.gg](https://www.method.gg/kcd2/item-quality-explained-in-kingdom-come-deliverance-2) | 2025-02 | 2026-12-11 | high |
| [6] | KCD2 numeral tier (verified); coloured seals (disputed) | [AltChar](https://www.altchar.com/guides/kingdom-come-deliverance-2how-to-get-best-quality-weapons-auyRh5E5g07P) | 2025-02 | 2026-12-11 | medium |
| [7] | Elden Ring blue/red comparison | [Gamepur](https://www.gamepur.com/guides/can-you-compare-armor-stats-in-elden-ring-answered) | 2022 | 2026-12-11 | medium (unverified) |
| [8] | Veilguard comparison doesn't say what is equipped | [EA Forums](https://forums.ea.com/discussions/dragon-age-the-veilguard-discussion-en/compare-shop-items-to-equipped/5009500) | 2024-11 | 2026-12-11 | medium |
| [9] | Pillars comparison doesn't say which character | [Obsidian forums](https://forums.obsidian.net/topic/74587-508-merchant-interface-doesnt-give-feedback-on-which-charaters-gear-is-used-when-an-item-is-being-compared) | 2014 | 2026-12-11 | low |
| [10] | SkyUI feature set: one panel, search, sortable/toggle columns, status icons, shared barter panel, Take All fix, M+K aim; item card placement | [SkyUI team (GitHub wiki)](https://github.com/schlangster/skyui/wiki/Nexus-Description) | unknown | 2026-12-11 | high |
| [11] | SkyUI Workshop 1.48M subscribers | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=8122) | 2015-08 | 2026-12-11 | high |
| [12] | SkyUI LE 26.0M downloads | [Nexus Mods (API)](https://www.nexusmods.com/skyrim/mods/3863) | 2015-08 | 2026-12-11 | high |
| [13] | SkyUI SE 26.9M downloads | [Nexus Mods (API)](https://www.nexusmods.com/skyrimspecialedition/mods/12604) | 2026-12 | 2026-12-11 | high |
| [14] | KCD2 1.2: numpad QAM binds, overload colour, drag & drop equip, stolen marker kept | [PSU (Warhorse notes)](https://www.psu.com/news/kingdom-come-deliverance-ii-brings-over-1000-in-update-1-2-full-patch-notes-listed/) | 2025-03 | 2026-12-11 | high |
| [15] | BG3 Add to Wares + Sell Wares | [GosuNoob](https://www.gosunoob.com/baldurs-gate-3/wares-bg3/) | 2023-07 | 2026-12-11 | medium (verified) |
| [16] | BG3 Sell Wares only on trade view (disputes placement) | [Game8](https://game8.co/games/Baldurs-Gate-III/archives/420520) | unknown | 2026-12-11 | low |
| [17] | BG3 hotfix 28 wares multi-selection fix | [PC Gamer](https://www.pcgamer.com/games/baldurs-gate/larian-teases-something-so-small-before-something-so-big-as-baldurs-gate-3-gets-its-28th-hotfix) | unknown | 2026-12-11 | medium |
| [18] | Larian "taking notes on all of the UI mods" | [Console & PC Gaming](https://consolepcgaming.com/larian-is-borrowing-baldurs-gate-3-ui-mod-ideas-for-divinity) | 2026-01 | 2026-12-11 | high |
| [19] | KCD2 hub, always-on HUD critique, list inventory without search, moving detail panel, Alt quick interaction, corner notifications (same author as [20]) | [Habr (N. Posvezhny)](https://habr.com/en/articles/925516) | 2025-07 | 2026-12-11 | medium-high |
| [20] | KCD2 UI "drawn with soul", structure criticised, serif subtitles hard to read, hint text until Esc (same author as [19]) | [DTF](https://dtf.ru/3876402-razbor-interfeisa-kingdom-come-deliverance-ii) | 2025-07 | 2026-12-11 | high |
| [21] | Elden Ring HUD elements, Auto HUD keeps compass | [Elden Ring Wiki (wiki.gg)](https://eldenring.wiki.gg/wiki/HUD) | 2024-10 | 2026-12-11 | high |
| [22] | Guides recommend Elden Ring HUD On, not Auto | [Samurai Gamers](https://samurai-gamers.com/elden-ring/recommended-game-settings) | 2022 | 2026-12-11 | medium |
| [23] | Gothic 2 Gold: TAB inventory, keyboard slots, ALT stack trade, C/L/M keys, map only if owned, logbook FAQ, pickpocket in dialogue, mouse optional | [Gothic 2 Gold manual (mogelpower.de)](https://www.mogelpower.de/manuals/Gothic_2_Gold_Edition_Handbuch.pdf) | c. 2003 | 2026-12-11 | high |
| [24] | Gothic 2 trade/inventory easier than G1 | [Gameswelt](https://www.gameswelt.de/gothic-2/test/gothic-2-3816/2) | 2002-11 | 2026-12-11 | high |
| [25] | Gothic Remake: no waypoints, no minimap, quest log, glossary praised | [RPG Site](https://rpgsite.net/review/20727-gothic-1-remake-review) | 2026-06 | 2026-12-11 | high |
| [26] | Gothic Remake: glossary praised, no quest categories | [Gameswelt](https://www.gameswelt.de/gothic-remake/test/gothic-ist-zurueck-mit-ecken-und-kanten-wie-wir-es-gewohnt-sind-und-lieben-333931) | 2026-06 | 2026-12-11 | high |
| [27] | Gothic Remake map only via inventory, no zoom, not while moving | [Impulse Gamer](https://www.impulsegamer.com/gothic-remake-review/) | 2026-06 | 2026-12-11 | high (one reviewer) |
| [28] | Gothic Remake inventory more pleasant; palette exaggerated | [Notebookcheck](https://www.notebookcheck.net/Pure-nostalgia-with-modern-tech-Gothic-1-Remake-reviewed.1319388.0.html) | 2026-06 | 2026-12-11 | high |
| [29] | Gothic Remake "no minimap, we very strictly kept that"; 5 June 2026 release | [GamingBolt](https://gamingbolt.com/gothic-remake-doesnt-have-a-minimap-to-stay-immersive-like-the-original-says-director) | 2026-04 | 2026-12-11 | high (verified) |
| [30] | Gothic Remake map as an inventory item; diary in the hero's voice | [iXBT Games](https://ixbt.games/en/news/2026/04/28/411576-gothic-1-remake-bez-poblazhek-karta-v-inventare-i-zhiostkii-realizm.html) | 2026-04 | 2026-12-11 | medium |
| [31] | Gothic Remake Feature-Update #1 inventory rework | [PC Games](https://www.pcgames.de/Gothic-Remake-Spiel-73829/News/Feature-Update-1-kleine-Neuerungen-1558552/) | 2026-11 | 2026-12-11 | high |
| [32] | Gothic Remake 1.0.2 improved inventory sorting | [TwistedVoxel](https://twistedvoxel.com/gothic-1-remake-update-1-0-2-adds-graphics-modes-balance-changes-and-story-fixes/) | 2026-06 | 2026-12-11 | medium |
| [33] | Gothic Remake pre-release feedback: world visible, redundant pickup symbols, "!" marker toggle, wants UI options | [Steam Community](https://steamcommunity.com/app/1297900/discussions/0/600771501980961320) | 2025-02 | 2026-12-11 | low–medium (one voice) |
| [34] | Gothic Remake mods: hotbar in inventory, trade sort, compass, map overlay | [VGTimes (mod mirror)](https://vgtimes.com/games/gothic-1-remake/files/mods-skins/interface/) | 2026 | 2026-12-11 | low-medium |
| [35] | Gothic focus names; attitude colours and focus-only health bar are community extensions | [Gothic Modding Community](https://gothic-modding-community.github.io/gmc/zengin/scripts/extenders/lego/applications/focusnames) | unknown | 2026-12-11 | medium |
| [36] | KCD fonts: Maximilian logo, 1529 Champ Fleury menus | [Fonts In Use](https://www.fontsinuse.com/uses/25082/kingdom-come-deliverance) | 2019-02 | 2026-12-11 | high |
| [37] | Gothic 1/2 bitmap font unreadable at high resolution | [GOG forum](https://www.gog.com/forum/gothic_series/high_res_font_patch) | 2013-02 | 2026-12-11 | medium |
| [38] | Elex 2 inventory and quest menus "confusing and cluttered" | [Ungeek](https://ungeek.ph/2022/03/elex-2-review-needs-some-fixing) | 2022-03 | 2026-12-11 | medium |
| [39] | Elex 2 quest tracking poor, back to the menu per step | [Gamepressure](https://gamepressure.com/editorials/reviews/elex-2-review-a-flawed-improvement/z9531) | 2022-02 | 2026-12-11 | medium |
| [40] | Elden Ring as tiny-text example | [Eurogamer](https://www.eurogamer.net/why-do-so-many-modern-games-have-tiny-text) | unknown | 2026-12-11 | low (snippet) |
| [41] | Elden Ring larger-font mod | [Nexus Mods](https://www.nexusmods.com/eldenring/mods/650) | unknown | 2026-12-11 | medium |
| [42] | Witcher 3 Remastered options: ignore weight, auto-loot | [Push Square](https://pushsquare.com/news/2026/08/the-witcher-3-remastered-accessibility-options-include-health-regen-auto-loot-infinite-item-durability) | 2026-08 | 2026-12-11 | medium |
| [43] | Witcher 3 Remastered 29 Sept launch, item weight off, auto-loot (independent check) | [PCGamesN](https://www.pcgamesn.com/the-witcher-3-wild-hunt/remastered-accessibility-bards-ballad) | 2026-08 | 2026-12-11 | high |
| [44] | Witcher 3 top mods (objectives on map 3.49M, weight 2.90M, AutoLoot 1.13M); Nexus API query, mods 943 / 3 / 315 / 365 | [Nexus Mods (API)](https://www.nexusmods.com/witcher3/mods/943) | unknown | 2026-12-11 | high |
| [45] | KCD1 top mods (reticle 1.15M, weight 0.68M, sorted inventory 0.32M); Nexus API query, mods 13 / 12 / 290 | [Nexus Mods (API)](https://www.nexusmods.com/kingdomcomedeliverance/mods/13) | unknown | 2026-12-11 | high |
| [46] | KCD2 top mods (weight, reticle, timed quests, dice odds) | [Nexus Mods (API)](https://www.nexusmods.com/kingdomcomedeliverance2/mods/63) | unknown | 2026-12-11 | high |
| [47] | Inquisition Quicker Looting 0.46M, inventory capacity 0.29M | [Nexus Mods (API)](https://www.nexusmods.com/dragonageinquisition/mods/788) | unknown | 2026-12-11 | high |
| [48] | Pathfinder WotR Enhanced Inventory (search) 0.13M | [Nexus Mods (API)](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/137) | unknown | 2026-12-11 | high |
| [49] | BG3 ImpUI 8.3M, aimed at modding warnings | [Nexus Mods (API)](https://www.nexusmods.com/baldursgate3/mods/366) | unknown | 2026-12-11 | high |
| [50] | Veilguard accessibility: subtitles, per-element HUD hide, colour-blind filters, remapping, first-launch settings | [EA / BioWare](https://www.ea.com/games/dragon-age/news/accessibility-spotlight) | 2024-10 | 2026-12-11 | medium |
| [51] | Inquisition patch 5 party storage | [PC Gamer](https://www.pcgamer.com/dragon-age-inquisitions-fifth-patch-will-add-party-storage) | 2015 | 2026-12-11 | medium |
| [52] | Veilguard "Valuable" loot + sell all | [PC Gamer](https://www.pcgamer.com/games/dragon-age/veilguard-valuables-sell) | 2024-11 | 2026-12-11 | medium |
| [53] | WotR encyclopedia buried; Y + hover inspection | [devtrackers.gg (Owlcat guide)](https://devtrackers.gg/pathfinder/p/830eca8f-spoiler-free-new-player-guide-to-wrath-of-the-righteous-part-1-fundamentals-mechanics-and-adventuring) | 2023 | 2026-12-11 | medium |
| [54] | XAG 101: 18 px at 1080p PC, 200% scale, glyphs, sans option, spacing, toasts and prompts | [Microsoft Xbox Accessibility Guidelines 101](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101) | 2026-12 | 2026-12-11 | high |
| [55] | XAG 102: contrast 4.5:1 / 3:1 / 7:1, worst patch of textured background, no colour alone | [Microsoft Xbox Accessibility Guidelines 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102) | 2026-12 | 2026-12-11 | high |
| [56] | Subtitle practice: 38 chars × 2 lines, backplate, speaker names and colours, timing, position | [Game Developer (Ian Hamilton)](https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices) | 2015-07 | 2026-12-11 | high |
| [57] | Hover timing: 100 ms feedback, 300–500 ms reveal, 500 ms grace | [Nielsen Norman Group](https://www.nngroup.com/articles/timing-exposing-content/) | 2015-01 | 2026-12-11 | high |
| [58] | Tooltip guidelines: brief, not the only home of essentials, keyboard focus | [Nielsen Norman Group](https://www.nngroup.com/articles/tooltip-guidelines/) | 2019-01 | 2026-12-11 | high |
| [59] | Rarity colour lineage (Angband → Diablo → WoW), no readability rationale | [Game Informer](https://www.gameinformer.com/2019/05/18/the-surprising-origins-of-loot-rarity-colors) | 2019-05 | 2026-12-11 | medium |
| [60] | Diablo II grid named a great inventory | [PC Gamer](https://www.pcgamer.com/why-i-love-well-organised-inventory-systems/) | unknown | 2026-12-11 | low |
| [61] | Gothic Remake art direction from Baroque painting | [PCGH](https://www.pcgameshardware.de/Gothic-Remake-Spiel-73829/News/Barock-Optik-Entwickler-erklaeren-1527667/) | 2022–2024 | 2026-12-11 | medium |
| [62] | Gothic Remake demo patch: UI textures more "worn down" | [THQ Nordic](https://thqnordic.com/news/update-to-nyras-prologue-gothic-1-remake-demo-changelog) | 2025-05 | 2026-12-11 | medium |
| [63] | KCD1 no easy armour comparison | [Steam Community](https://steamcommunity.com/app/379430/discussions/0/596260472619018485) | unknown | 2026-12-11 | low |
| [64] | Gothic Remake interface "only activates when needed" | [Gamepressure](https://www.gamepressure.com/editorials/i-dont-care-its-clunky-gothic-remake-is-looking-great/zc723) | 2026 | 2026-12-11 | medium |
| [65] | BG3 mod making Alt a tooltip toggle | [Nexus Mods](https://www.nexusmods.com/baldursgate3/mods/723) | unknown | 2026-12-11 | medium |
| [66] | BG3 rarity tiers incl. Story Item | [bg3.wiki — Rarity](https://bg3.wiki/wiki/Rarity) | unknown | 2026-12-11 | high |
| [67] | Elden Ring's sparse UI defended as fitting discovery | [Kotaku](https://kotaku.com/1848638038) | 2022-03 | 2026-12-11 | medium |
| [68] | Gothic / Elex near-absent on Nexus (top Gothic mod ≈ 2k) | [Nexus Mods (API)](https://www.nexusmods.com/gothic/mods/17) | unknown | 2026-12-11 | high |
| [69] | Gothic Remake inventory doesn't pause (pre-release demo) | [PC Games](https://www.pcgames.de/Gothic-Remake-Spiel-73829/Kolumnen/gameplay-demo-meinung-release-termin-veroeffentlichung-1430759/3/) | unknown | 2026-12-11 | low |
| [70] | SkyUI spreadsheet look as "cognitive overload" | [Game Rant](https://gamerant.com/skyrim-best-inventory-mods/) | unknown | 2026-12-11 | medium |
| [71] | KCD Hardcore compass mods add cardinal directions | [Nexus Mods](https://www.nexusmods.com/kingdomcomedeliverance/mods/852) | unknown | 2026-12-11 | low-medium |
| [72] | Gothic Remake inventory lacks sorting options | [Sunrise Parabellum (OpenCritic)](https://opencritic.com/sunrise-parabellum/review/20135/gothic-1-remake) | 2026-06 | 2026-12-11 | medium (snippet) |
| [73] | BG3: equipping an item removes its wares mark | [Dot Esports](https://dotesports.com/baldurs-gate/news/baldurs-gate-3-how-add-to-wares-works-and-when-to-use-it-in-bg3) | unknown | 2026-12-11 | low (snippet) |
| [74] | Rarity colour lineage; WoW ladder grey/white/green/blue/purple/orange | [Wikipedia — Loot (video games)](https://en.wikipedia.org/wiki/Loot_(video_games)) | unknown | 2026-12-11 | medium (summary) |
| [75] | Focus-only NPC health bar (GothicFreeAim feature) | [GitHub (szapp/GothicFreeAim)](https://github.com/szapp/GothicFreeAim/issues/12) | unknown | 2026-12-11 | low–medium |
| [76] | Gothic Remake player asks to move the HUD | [Steam Community](https://steamcommunity.com/app/1297900/discussions/0/600771833432704125) | 2025–2026 | 2026-12-11 | medium (snippet) |
| [77] | KCD2 Hardcore mode: no interface, marker-less compass | [ITC.ua](https://itc.ua/en/news/kingdom-come-deliverance-2-will-get-a-hardcore-mode-without-interface-compass-and-autosave) | 2025-08 | 2026-12-11 | medium (snippet) |

## Staleness map

Computed with `recon_kit.py staleness` from the 27 ledger claims (`claims.json`), windows adapted to UI work:
patch-change 6 mo, mod-signal 6 mo, ui-fact 12 mo, player-sentiment 12 mo, design-rationale 24 mo, guidance 24 mo.

13 claims are past their window by publication date. Most describe a game or guide that no longer changes (Gothic 2
manual [23], Elden Ring comparison [7], SkyUI [10], NN/g timing [57], Hamilton subtitles [56]): that is history, not drift,
and needs no re-check. The ones that can actually have moved, because the game is still being patched:

| Re-check | Claim | Why |
|----------|-------|-----|
| now | BG3 "Sell Wares" placement and wares flow [15][16] | guide sources date from 2023; BG3 kept patching through 2025 |
| now | BG3 tooltip keys [1] | default keybinds can change with patches |
| now | KCD2 quality badge and state badges [5][6]; KCD2 hub / inventory critique [19] | KCD2 still receives updates; colour dispute open |
| now | Gothic Remake inventory sorting [32] | superseded in part by Feature-Update #1 [31] |
| 2027-02 | Witcher 3 Remastered options [42] | recent release, labels unconfirmed |
| 2027-04 → 2027-06 | Gothic Remake map, HUD, glossary, quest log [25][26][27][30][64]; Feature-Update #1 [31] (2027-05) | live game, post-launch updates |
| 2027-06 | Nexus download counts [13][44][45] | counts grow; ranking may shift |
| 2028-12 | Xbox Accessibility Guidelines [54][55] | guidance revisions |

**Earliest re-check:** now (2026-12) for the BG3, KCD2 and Gothic Remake inventory items above. A Refresh run handles
them; none of them would change a recommendation; only new map or HUD options in the Gothic Remake would.
