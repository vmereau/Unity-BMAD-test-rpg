---
title: 'competitive research: Faction systems in Gothic-like RPGs'
type: 'competitive'
topic: 'Faction systems in Gothic-like RPGs'
decision: 'Design of the player faction system: joining via quests, ranks, faction equipment, NPC reactions, lock-out, faction UI'
source: 'native run'
status: complete
preset: 'standard'
validation: 'normal'
claims_verified: 11
claims_unverified: 8
created: '2026-12-10'
updated: '2026-12-10'
---

# competitive research: Faction systems in Gothic-like RPGs

**Decision this research serves:** Design of the player faction system: joining via quests, ranks, faction equipment, NPC reactions, lock-out, faction UI

**Games covered:** Gothic 1, Gothic 2 + Night of the Raven (NotR), Gothic 1 Remake (2026), Gothic 3, Risen 1–3, ELEX, ELEX II, The Chronicles of Myrtana: Archolos, Of Ash and Steel (2025), Drova: Forsaken Kin (2024).

## Executive summary

**What the evidence says to do:** have one exclusive faction choice, made through a chain of quests in the world, with a point of no return that the game announces in dialogue. Pay out each rank as a visible bundle (title, armor, trainers, merchants), and make most NPC reactions gate access rather than turn hostile. Every game studied except Gothic 3 works this way. The Gothic 1 Remake (2026), Of Ash and Steel (2025), and Drova (2024) all kept it [7][35][43].

Three findings drive that answer:

1. **Joining is a social test, not a menu.** The recurring pattern is a sponsor, then approval or votes from several members, then a trial built on the faction's own trade, and finally an audience with the leader. It appears in Gothic 1, the Gothic 1 Remake, the Gothic 2 Mercenaries, the Drova Remnants, and the Of Ash and Steel Hunters [1][2][5][37][43]. Of Ash and Steel's Order turns the votes into "bring the scattered knights back by solving each one's problem" [36].
2. **Lock-out works mostly by closing access, not by making enemies.** After you join, the other factions' quests fail or are cancelled [7][28]. Their guards refuse entry [44], some traders refuse to deal [24], and some NPCs are cool toward you [31]. Rivals attack on sight because of *acts*, such as murder, liberating a city, or a crime that an escaping witness reports, not because of membership itself [8][19].
3. **None of the games studied has a real faction screen.** Standing shows only through the armor you are handed [10], a faction flag on the HUD [35], a camp glossary with an NPC filter [9], or reputation values listed under the map [18]. A dedicated screen showing rank, standing and lore would be a differentiator, not a genre convention.
4. **The top complaint is a choice that changes little.** Critics punish factions that share one story spine and differ only in armor [26][41]. Where membership changes the build (trainers, spells, gear), the choice feels weighty.

**Biggest caveat:** no developer published official documentation of its game's faction mechanics. Most evidence comes from fan guides and Steam forum posts. Of Ash and Steel and Drova are thinly documented, and their ranks and armor tiers were not found. The rank ladders of Gothic 2 and of the original Gothic 1 were not retrieved, and no source showed a status-screen guild line. Eight of the 19 tracked claims rest on a single source and are flagged `unverified` below; other notes such as "snippet" or "low" mark weak sources. Seven dated claims are past their freshness window, including the Drova lock-out and all Of Ash and Steel mechanics: re-check those first (see the staleness map).

### Comparison at a glance

| Game | How you join | What locks the choice | Ranks | Rival reaction after joining | Standing shown |
|---|---|---|---|---|---|
| Gothic 1 / Remake | Sponsor, votes, trial, leader audience [1][2] | Joining: one camp per playthrough [7] | Shadow → Guard or Fire Mage, and others [10] | Snub; their quests fail [7] | First armor; Remake glossary [9][10] |
| Gothic 2 + NotR | Apprenticeship or letter, votes, gold + sheep [5][6] | Wearing the armor [3] | Not retrieved | Not retrieved | Not found |
| Gothic 3 | No joining; reputation [15][16] | No lock; acts such as liberation [19] | None; 0–100 reputation [18] | Attack on sight after liberation [19] | Values under the map [18] |
| Risen 1 | Don's package or the monastery [22][23] | That concrete act [23] | Not found | Not found | Not found |
| Risen 2 / 3 | Faction quests [24][25] | "Irreversible" [24][25] | Not found | Some traders refuse (R2) [24]; not hostile (R3) [25] | Not found |
| ELEX / ELEX II | Sponsor quests; trust of key members [28][33] | Joining cancels other quests [28] | Runner → Enforcer → Captain, and others [29][30] | Not hostile; some NPCs cool [31] | Cold (morality) value on the character sheet only [32] |
| Archolos | Guild introduction quests [13] | Joining one guild [13] | ~40% weapon skill + bounties (disputed) [14] | Not found | Not found |
| Of Ash and Steel | Trade trials / scattered knights [36][37] | Trial of the Tree [37] | Rises with the story; armor per rank [35] | Not documented | HUD flag, map colors [35] |
| Drova | Labor, then an approval web [42][43] | Final join after a warning [43] | Not found | Gate guards refuse entry [44] | Dialogue warning [43] |

## D1 — Joining and lock-out

**How you join.** In the games studied, you join through a chain of quests with several gatekeepers:

- **Gothic 1 and the Gothic 1 Remake (Old Camp).**
  - Diego sponsors you, and Shadows give their votes through errands.
  - The Trial of Trust in the Old Mine is mandatory.
  - The Remake also requires level 5.
  - Gomez admits you in an audience where lying about your contacts gets you attacked [1][2].
- **Gothic 2 + Night of the Raven** opens three paths in Chapter 1:
  - **Militia:** an apprenticeship approved by the city masters (or, in Night of the Raven, a recommendation letter from Martin), then enlisting with Lord Andre.
  - **Mercenaries:** Torlof's trial plus votes from several mercenaries, each with his own demand.
  - **Monastery:** 1,000 gold and a sheep, then the Trial of Fire.
  - Joining any of them opens the Upper Quarter [3][5][6].
- **ELEX:** you join through a sponsor's quest line. William sponsors the Outlaws, and the chain includes a debt to settle. Quest outcomes that hurt the faction make joining harder [28]. ELEX II requires winning the trust of named key members ("The Berserker's Trust"), and the elite factions open only after a base faction plus level 30 [33] (`unverified`: one source).
- **Of Ash and Steel:**
  - **Free Hunters:** a fee of mauler hides, which needs the Skinning skill; three sub-guild "falcons" (herbalist, craftsman, hunter), each giving a feather; then the Trial of the Tree ritual [37].
  - **Order of the Seven:** you bring the scattered knights back one by one by solving each knight's personal problem (a lost uniform traced through three lovers, a 100-coin debt, a sword, a burial), then pass an initiation ceremony [36] (confirmed by a second source, a PatchCrazy snippet [40]).
- **Drova:**
  - You prove yourself through labor first: farm work for Nemeton, mine work for the Remnants [42].
  - The Remnants then need the approval of the leader, two sub-leaders and two members of each sub-group [43] (`unverified`: one thread).

**When the choice locks.** In every game except Gothic 3, the choice is exclusive and permanent:

- **Gothic 2.** Lord Andre: "Once you wear the armor of the Militia, you cannot simply take it off" [3].
- **Gothic 1 Remake.** "Pledge allegiance to one and the others won't want you"; the game "doesn't let you join all of the camps in a single playthrough" [7]. Joining fails quests tied to the other camps [9][10]. No source read in full establishes that the choice is permanent: only a Niche Gamer review snippet says "once you choose, that choice is permanent" (`unverified`).
- **Risen 1.** The lock fires on a concrete act: handing the Don a package (Bandits) or first entering the monastery (Order). Being captured forces you into the Order [22][23].
- **Risen 2 and 3.** The choice is "irreversible" [24][25].
- **ELEX.** "All quests given by the rest are canceled upon entering one of them" [28][34]. Forum posters report a narrower lock that mostly affects other factions' promotion quests [31].
- **Of Ash and Steel.** The store page promises two factions "each with its own unique storyline, quests, and exclusive rewards" [38]. Starting the Trial of the Tree is the point of no return, and finishing it ends Act One [35][37].
- **Drova.** Before the final step, an in-game warning says: "If you join us now, there is no going back. The others will not take you anymore", with several chances to back out [43].

**The counter-model, Gothic 3.** You never join in the Gothic 1/2 sense. You "interact with all factions", and reputation percentages gate progress and the choice of ending [15][16]. Helping one side raises your standing with its enemy [19][20].

**Player behavior around the lock.** Players do every faction's pre-join quests and save before the binding act (guides for Risen 1, ELEX, Gothic 2, and the Remake) [6][9][23].

## D2 — Ranks

- **ELEX** has the clearest documented ladders [29][30]:
  - Outlaws: Runner → Enforcer → Captain.
  - Clerics: Acolyte → Legate → Regent.
  - Berserkers: Cultivator → Warrior → Paladin, inferred from armor names.

  Captain needs level 25, three quests for camp members, and the leader's approval. The promotion pays 4,000 XP and unlocks the right to *buy* Captain armor (20,000 Elexit) [30]. Joining itself pays an entry rank, the faction armor and one faction skill point [28].
- **Gothic 1 Remake** promotion paths [10]:
  - Old Camp: Shadow → Guard or Fire Mage.
  - New Camp: → Mercenary or Water Mage.
  - Swamp Camp: → Templar.

  Magic circles come through the magic guild's storyline (snippet, low).
- **Gothic 2** rank ladders (Militia → Paladin, Novice → Fire Mage, Mercenary → Dragon Hunter) appear only indirectly, as chapter quests addressed "as a Paladin" or "as a Dragon Hunter" [4]. Promotion conditions were not retrieved.
- **Of Ash and Steel:** the rank title rises with main-story progress, with no separate rank quests, and each rank gives a unique armor set [35] (`unverified`: one source, no rank names found).
- **Archolos:** promotion seems to need a weapon skill of about 40% and a number of bounty jobs. Players disagree, and a 91-reply thread of guesses shows the conditions are opaque [13][14].
- **Gothic 3, Drova, Risen 2/3:** no rank tiers found. Gothic 3 uses reputation percentages instead [18].

## D3 — Equipment gating

- **Armor is the membership token, handed over by the leader or a lieutenant when you join:**
  - Gothic 1: the Shadow garb from Raven.
  - Gothic 2: the militia leathers from Andre (the weapon comes from the armorer Peck), or the Light Mercenary Armor for the Mercenaries.
  - The Remake: one armor per camp.
  - ELEX: armor at the entry rank.

  Sources: [1][3][5][9][10][28].
- **In the Remake, most armors cannot be bought.** They unlock as faction rank rises [47] (snippet, low-medium). [9] confirms that each camp provides its own armor.
- **Armor at higher ranks is often bought, not given.** ELEX Captain armor is sold by the Camp Master [30]. In Gothic 3, armor can be bought only past a reputation threshold: Rebel paladin armor needs 50 Rebel reputation [15][18].
- **Faction identity is carried by a kit, so faction choice doubles as build choice:**
  - ELEX: Berserker magic, Outlaw firearms and crafting, or Cleric PSI powers [29].
  - ELEX II: fire magic, ice spells, chem boosts [33].
  - Risen 2: voodoo or firearms trainers [24].
  - Risen 3: rune, voodoo or crystal magic [25].
  - Of Ash and Steel: "a Knight cannot build an archer-assassin" [35].
- **Armor changes how NPCs see you:**
  - Gothic 3: Nordmar armor makes desert NPCs call you "the warrior from the North" [15].
  - Gothic 1 Remake: Thorus would not let another camp's member through the castle gate [7].
  - Gothic 2: Lobart's worker outfit lets you pass the city gate without being taken for a convict [4].
  - Drova: an owner recognizes stolen armor worn in front of him [46].
  - No evidence was found of a full disguise system in any of the games.

## D4 — NPC reactions and reputation

- **Allies defend each other.** In the Gothic 1 Remake, members of a faction defend each other and shared property, and friendly NPCs ignore small offenses [8] (`unverified`: one guide).
- **Crime is witness-based and scoped to the faction.**
  - In the Remake, a witness may warn, attack, call armed allies or flee to report. If the witness escapes, the whole faction turns against you for good. Knocking the witness out first avoids it [8] (`unverified`). PC Gamer reports the Remake is "just as strict on murder as the original" (headline only) [12].
  - In the Remake, magnates act with near impunity while diggers are punished harshly ("law of the stronger") [8].
  - Gothic 2's Lord Andre settles crimes for a fine (50 gold for attacking a citizen) [3].
  - Drova: some camps fine you or take reparations through a designated guard, and the Bonded sell redemption tokens. NPCs refuse to deal with you until you are forgiven [42][46].
- **Membership rarely creates open hostility:**
  - Gothic 1 Remake: other camps snub you and their quests fail [7].
  - ELEX: "Nobody will be hostile to you just for joining a faction", though some NPCs are cool toward you [31] (`unverified`: forum).
  - Risen 2: some traders refuse to deal with you [24] (`unverified`: one source).
  - Risen 3: the factions are "not hostile towards each other" [25].
  - Drova: the rival camp's gate guards refuse entry and cannot be attacked. With the gate bypassed, the NPCs inside still talk and give quests [44][45].
  - Of Ash and Steel: what happens to the other faction after you join is not documented.
- **Attack on sight comes from acts.**
  - In Gothic 3, liberating or crushing a city makes that faction attack you on sight. A reviewer puts the threshold at three liberated cities (low confidence) [19].
- **Numeric reputation is rare:**
  - Gothic 3 is the only game with one: 0–100 per town and per faction [18][19]. Quests add small steps (about +6 or +7) [20]. Towns turn friendly at 75, and two areas are gated at 75 (Ishtar, Kan's quarter). Key town NPCs sit behind town reputation [17]. Reputation never decreases [18] (`unverified`: one source).
  - ELEX keeps a separate morality meter, Cold, which gates dialogue lines [32].
  - The Gothic 1 Remake, Gothic 2, Of Ash and Steel, and Drova describe no reputation meter [8][35].

## D5 — Faction screen

No game studied has a dedicated faction screen. What exists:

- **Gothic 1 Remake:**
  - A glossary tab collects camp information, and NPCs can be filtered by camp or trainer [9].
  - The developers' interface reveal showed a quest log, the glossary and a forging screen, and no faction or reputation screen [11].
  - You know you have joined when you receive your first guild armor [10].
- **Of Ash and Steel:** a faction flag above the health bar, and a world map colored by faction territory [35] (`unverified`).
- **Gothic 3:** the six global reputation values are listed under the map on the mission screen [18] (`unverified`: one source).
- **ELEX:** the Cold value is shown on the character sheet, with a notice each time it changes [32].
- **Drova:** only the in-dialogue warning before the final join [43].
- **Not found:** the "Guild" line on the Gothic 1/2 status screen. StrategyWiki and the World of Players forum could not be read, and the Fandom wikis were not used.

## D6 — Player reception

- **Exclusivity is praised.**
  - Shacknews on the Remake: "it's often the restrictions which yield the most creativity" [7].
  - No source criticizes the one-faction rule itself.
- **The top complaint: a choice that barely changes the story.**
  - Drova: progression is "largely identical regardless of the choice made" [41].
  - Of Ash and Steel: the main quests and the ending are the same for both factions [35]. Its Update 2.0 (November 25, 2026) reworked combat and crowds, and the coverage reports no faction change [39].
  - Risen 3: reviewers called the choice "a flavor choice" with rare consequences [26][27] (snippets).
  - Gothic 3: a critic wrote that the factions "aren't paying any attention to the player" [21] (low).
- **Other friction:**
  - Join instructions with no hints (Of Ash and Steel: the "ice petal", the knights to find) [35].
  - Opaque promotion conditions (Archolos) [14] (`unverified`: one thread).
  - A lock-out that isn't signposted (Drova): players asked what they would lose [44], and one felt "railroaded" into a joining conversation they could not opt out of [43].
- **The joining work itself is good content.** Reviewers praised Drova's farm and mine tasks [42]. Archolos players enjoy the guilds' own substories [13].

## Cross-dimension insights

- **The lock-out and the payoff must be the same size.** Every game but Gothic 3 locks you out hard (D1), but the payoff is often cosmetic: same story spine, a different armor (D6). That mismatch is what critics punish. Where membership changes the build (D3: trainers, spells, gear), the choice feels weighty even if the story spine is shared.
- **Gating is cheaper than hostility, and players accept it.** Refused gates, cancelled quests and refusing traders (D4) give a strong sense of belonging without destabilizing the world. Hostility is kept for crimes and acts with a witness. This separates "what faction you are in" from "what you did", which is also what lets ally solidarity work (allies defend you, rivals don't attack you on sight).
- **The faction screen gap and the signposting complaints are one problem.** Players can't see what they will lose (Drova) or what earns a promotion (Archolos) because no game shows it (D5). A screen with rank, next promotion and closed doors answers the most common friction with UI rather than more content.
- **Ranks tied to story progress (Of Ash and Steel) are simple but invisible.** Ranks tied to explicit conditions (ELEX: level + quests + leader approval) are legible and give mid-game goals. No game combined explicit conditions with a screen that shows them.

## Recommendations

Each recommendation names its confidence basis.

1. **Exclusive, quest-joined factions with an announced point of no return.** Confidence: high (verified across Gothic 2, the Remake, Of Ash and Steel, and ELEX [3][7][28][35]).
   - Make the binding act a concrete, readable act in the world: an audience, a ritual or receiving the armor.
   - Precede it with a leader's warning in dialogue and a way to back out.
   - Before that act, let the player do every faction's introductory quests.
2. **A join chain of a sponsor, member approvals, and a trade trial.** Confidence: high for the pattern, medium for the Drova details [1][2][5][36][37][43].
   - Each approval is a small personal quest from a named member.
   - The trial exercises the faction's own trade (labour, hunting, smithing), so the joining work doubles as an introduction to the faction.
3. **Ranks with explicit, visible conditions; each rank a bundle.** Confidence: medium (ELEX verified [30]; Of Ash and Steel and Gothic 2 partial).
   - Conditions: level + faction quests + the leader's approval.
   - Each rank pays a title, an armor (given at entry; later ranks unlock the *right* to buy), and access to trainers, merchants and areas.
   - Avoid Archolos-style hidden thresholds [14].
4. **The membership effect is closing access, not hostility; hostility comes from witnessed acts.** Confidence: medium (several games, mostly forum and guide evidence [24][31][44]).
   - **Allied NPCs:** help you in fights and defend members, as in the Remake's guild solidarity [8].
   - **Rival NPCs:** refuse trade, quests and guarded areas, but don't attack on sight.
   - **Attack on sight:** reserved for crimes that were witnessed and reported, and for story acts against the faction.
   - **Forgiveness:** a priced route through an authority NPC (a fine, as with Lord Andre [3], or reparations, as in Drova [46]).
5. **Faction choice changes the build and part of the story.** Confidence: medium (reception evidence [26][41], several outlets).
   - Give each faction its own skills or trainers and gear (D3), so the choice matters mechanically.
   - Give each faction at least one mid-game quest that resolves differently, as Of Ash and Steel's "Impenetrable Fort" does [35].
   - Budget for both: they answer the genre's top complaint.
6. **A faction screen, as a deliberate differentiator.** Confidence: medium (the absence of a faction screen across the games studied is well evidenced [9][11][18]; that players would value it is an inference from the signposting complaints [14][44]).
   - What to show: membership and rank, the next rank's conditions, your standing with each faction, the lore of each faction, and which doors joining has closed.
   - Keep standing as tiers (Hostile / Neutral / Friendly / Member and rank) rather than raw percentages. Gothic 3's percentages are the one precedent, and its gates (50, 75) read as hidden thresholds to players [19].

### Mapping to the existing project (design input, not evidence)

Project context shaped the questions only. The notes below match the recommendations to systems recorded in the project's own docs, so the next step can weigh them:

- **The relationship tiers already exist.** The player relationship query returns Hostile, Neutral or Friendly from faction hostility and alliances, with fact-gated per-NPC overrides. Allied NPCs already help the player in fights, and faction members already defend each other.
  - Recommendations 4 and 6 add a fourth state, *Member + rank*.
  - They also need the "tier dialogue condition", which the relations doc lists as future work, to close shops and quests to rivals.
- **One faction per entity is already the rule,** and faction holders are already read live because a runtime faction change is planned. Joining would be that runtime change on the player.
- **Restricted areas and trespass already exist,** as do theft witnesses and toll gates. They fit recommendation 4: rival gates refuse entry, and hostility comes from witnessed crimes.
- **The narrative design already names three factions:** the Company (antagonist), the Workers' Ring (rebels, player-joinable) and the Independents (player-joinable). It also makes the faction fork a required Act 1 beat. This matches Of Ash and Steel's "joining ends Act One" structure [37].

Docs referred to: `Assets/_Game/Scripts/AI/RELATIONS.md`, `Assets/_Game/Scripts/AI/CLAUDE.md`, `_bmad-output/narrative-design.md`, `docs/World/world-index.md`.

### Next steps

These recommendations feed `bmad-forge-idea`, then `bmad-spec`. After that:

- **GDD:** update the "No faction reputation system in this prototype" line (`gds-gdd`, update intent).
- **Narrative design:** rank names and join chains per faction (`gds-create-narrative`).
- **UX:** the faction screen (`gds-ux`, extending the 2026-11-26 design spine).
- **Implementation:** quick specs (`gds-quick-dev`).

## Open questions

- **Gothic 2 rank ladders and promotion conditions, and the status-screen "Guild" line in Gothic 1/2.** To answer: colony-guide chapter 2–4 pages, a gameswelt.de walkthrough, or the World of Gothic almanac once the site is restored. Do not visit it until then: the server was compromised on November 2, 2026.
- **Of Ash and Steel:** rank names, what each rank unlocks, whether the rival faction refuses or turns hostile, and the official 2.0 patch notes. To answer: Russian walkthroughs (wotpack, dtf, VGTimes full walkthrough) and Steam news for app 2893820.
- **Drova:** Nemeton's join requirements (fragments only: a druid, a "lost weapons" invitation, a "high fee"), ranks and faction armor. To answer: German guides or Deck13 posts; the Steam threads cited in D1 and D4 [43]–[46].
- **Gothic 3 reputation screen detail.** To answer: the game manual's "The Hero's Reputation" section (the copy read was truncated).
- **Whether any game has a real disguise system.** To answer: guides on wearing rival armor in Gothic 3 and ELEX (a Gothic 3 Steam snippet hints at it).
- **Whether players want a faction screen.** No route identified in the sources; that it would help is this report's inference. To answer: a playtest of the screen.

## Source appendix

| # | Claim / finding it supports | Publisher | Pub date | Accessed | Confidence |
|---|---|---|---|---|---|
| [1] | Gothic 1 Old Camp join: votes, Trial of Trust, Gomez audience, Shadow garb | [colony-guide.com — Joining the Old Camp](https://colony-guide.com/gothic-1/quests/joining-the-old-camp/) | undated | 2026-12-10 | medium |
| [2] | Remake Old Camp join, level 5, same structure as 2001 | [colony-guide.com — Casting Shadows (Remake)](https://colony-guide.com/gothic-1-remake/quests/casting-shadows/) | 2026 | 2026-12-10 | medium |
| [3] | Gothic 2 militia: Andre's lock-out line, Martin's recommendation, armor handed over, 50-gold fine | [LP Archive — Gothic II Update 11](https://lparchive.org/Gothic-II/Update%2011) | undated | 2026-12-10 | high |
| [4] | Gothic 2 Mercenaries armor, Lobart's outfit at the gate, "as a Paladin" chapter quests | [colony-guide.com — Gothic 2 NotR walkthrough](https://colony-guide.com/gothic-2-notr/walkthrough/) | undated | 2026-12-10 | medium |
| [5] | Gothic 2 three join paths, monastery 1,000 gold + sheep, Upper Quarter opens | [colony-guide.com — Gothic 2 NotR Chapter 1](https://colony-guide.com/gothic-2-notr/chapter/1/) | 2026-11 | 2026-12-10 | high |
| [6] | Gothic 2 militia apprenticeship route; finish farm quests before joining | [Gaming House — How to join the Militia](https://www.gaminghouse.community/en/guides-tutorials-1003/gothic-2-how-to-join-militia-246) | 2025-10 | 2026-12-10 | high |
| [7] | Remake camp choice exclusive (one camp per playthrough); praise of restrictions; Thorus' gate | [Shacknews — Gothic 1 Remake teaches choices and consequences](https://www.shacknews.com/article/149967/gothic-1-remake-teaches-choices-and-consequences) | 2026-07 | 2026-12-10 | high |
| [8] | Remake crime: witnesses, faction-wide spread, guild solidarity, law of the stronger, no reputation meter | [PPE.pl — Gothic 1 Remake reputation guide](https://www.ppe.pl/poradniki/412220/gothic-1-remake-reputacja-czlonkowie-gildii-swiadkowie-prawo-silniejszego-przylapanie.html) | 2026-06 | 2026-12-10 | medium |
| [9] | Remake: joining blocks quests; each camp provides armor; glossary tab with NPC filter by camp | [Space4Games — Gothic 1 Remake beginner's guide](https://space4games.com/en/games-en/gothic-1-remake-tips-guide/) | 2026-06 | 2026-12-10 | high |
| [10] | Remake promotion paths, armor per camp, first armor as membership signal | [AllThingsHow — Gothic 1 Remake camps explained](https://allthings.how/gothic-1-remake-camps-explained-old-new-or-swamp-camp/) | 2026-06 | 2026-12-10 | medium |
| [11] | Remake interface reveal: quest log, glossary, forging; no faction screen | [ixbt.games — Remake interface](https://ixbt.games/en/news/2026/01/12/sozdateli-remeika-gothic-pokazali-obnovlennyi-interfeis.amp.html) | 2026-01 | 2026-12-10 | high |
| [12] | Remake as strict on murder as the original (headline only) | [PC Gamer — Gothic Remake strict on murder](https://www.pcgamer.com/games/rpg/gothic-remake-will-be-just-as-strict-on-murder-as-the-original-and-if-you-get-caught-npcs-will-remember-youre-kind-of-a-rude-guy/) | undated | 2026-12-10 | low |
| [13] | Archolos: City Watch vs Merchants' Guild, own substories, build doesn't matter | [Steam Community — What guild should i choose?](https://steamcommunity.com/app/1467450/discussions/0/3596716230233285072/) | 2022-11 | 2026-12-10 | medium |
| [14] | Archolos promotion conditions unclear; players guessing | [Steam Community — In Guild Promotion](https://steamcommunity.com/app/1467450/discussions/0/5845107457318514541/) | 2021-12 | 2026-12-10 | low |
| [15] | Gothic 3: interact with all factions; reputation gates armor; armor changes address | [GameBanshee — Gothic 3 review](http://www.gamebanshee.com/x3wk) | 2008-06 | 2026-12-10 | high |
| [16] | Gothic 3 three end paths (Rebels, Orcs, Hashishin) | [Gamepressure — Gothic 3 three possible paths](https://www.gamepressure.com/gothic3/three-possible-paths/z479d) | undated | 2026-12-10 | high |
| [17] | Gothic 3 town key NPCs gated by town reputation | [Gamepressure — Gothic 3 Path of the Rebels](https://www.gamepressure.com/gothic3/path-of-the-rebels/z579e) | 2016-05 | 2026-12-10 | medium |
| [18] | Gothic 3 thresholds (50 armor, 75 areas), reputation never drops, values listed on the mission screen | [UHS — Gothic 3 six global reputation values](https://www.uhs-hints.com/uhsweb/hints/gothic3/17698) | undated | 2026-12-10 | medium |
| [19] | Gothic 3: 75 makes a city friendly; liberation makes a faction attack on sight | [Steam Community — Gothic 3 challenge run](https://steamcommunity.com/app/39500/discussions/0/3130541122086889599) | 2021-04 | 2026-12-10 | medium |
| [20] | Gothic 3 per-quest reputation (+7 Orc for destroying Reddock) | [PC Games — Gothic 3 Komplettlösung](https://www.pcgames.de/Gothic-3-Spiel-4368/Tipps/Gothic-3-Komplettloesung-So-ueberstehen-Sie-das-Abenteuer-als-Rebell-Ork-und-Assassine-699981/) | 2009 | 2026-12-10 | medium |
| [21] | Gothic 3 critic: factions don't pay attention to the player | [Metacritic — Gothic 3 critic reviews](https://legacy.prod.metacritic.com/game/pc/gothic-3/critic-reviews) | undated | 2026-12-10 | low |
| [22] | Risen 1 classes; capture forces the Order | [Gamepressure — Risen character classes](https://gamepressure.com/risen/character-classes/z0208f) | undated | 2026-12-10 | high |
| [23] | Risen 1 lock on a concrete act (Don's package, monastery) | [GOG forum — Risen 1 choosing faction](https://gog.com/forum/risen_series/risen_1_choosing_faction) | 2015 | 2026-12-10 | medium |
| [24] | Risen 2 irreversible choice; traders refuse; voodoo vs firearms | [Gamepressure — Risen 2 choosing faction](https://www.gamepressure.com/risen2/choosing-faction/zd3bbf) | 2016-05 | 2026-12-10 | high |
| [25] | Risen 3 three factions, irreversible, not hostile to each other; unique spells and outfits | [Gamepressure — Risen 3 factions](https://gamepressure.com/risen3/factions/z3682c) | 2016-05 | 2026-12-10 | high |
| [26] | Risen 3 choice seen as flavor | [GamesRadar — Risen 3 review](https://www.gamesradar.com/risen-3-titan-lords-review/) | 2014 | 2026-12-10 | medium |
| [27] | Risen 3 consequences rare | [GameBanshee — Risen 3 review](https://gamebanshee.com/kkxy8) | 2014 | 2026-12-10 | medium |
| [28] | ELEX: one faction, other quests cancelled; sponsor chain; entry rank + armor + skill point | [Gamepressure — ELEX Outlaws](https://www.gamepressure.com/elex/outlaws/z4a388) | undated | 2026-12-10 | high |
| [29] | ELEX faction kits; rank names | [Gamepressure — ELEX choosing a faction](https://www.gamepressure.com/elex/choosing-a-faction/zfa383) | 2022-11 | 2026-12-10 | high |
| [30] | ELEX Captain: level 25, three quests, leader approval, 4,000 XP, armor bought for 20,000 | [Gamepressure — ELEX receiving Captain rank](https://www.gamepressure.com/elex/receiving-captain-rank/zfa3e6) | 2022-11 | 2026-12-10 | high |
| [31] | ELEX: no hostility for joining; some NPCs cool; partial quest lock | [Steam Community — Does joining a faction lock you?](https://steamcommunity.com/app/411300/discussions/0/1483233503860087606) | 2017-12 | 2026-12-10 | medium |
| [32] | ELEX Cold meter gates dialogue; shown on character sheet with change notices | [Gamepressure — ELEX Cold](https://gamepressure.com/elex/cold-what-is-it/zba41e) | undated | 2026-12-10 | high |
| [33] | ELEX II: optional, permanent; elite factions need base faction + level 30; faction powers | [Gamepressure — ELEX II factions](https://www.gamepressure.com/elex-2/factions/z2f71d) | 2022 | 2026-12-10 | high |
| [34] | ELEX: joining cancels other faction quests (second source) | [HyperX blog — ELEX how to join each faction](https://blog.hyperx.com/article/3271/elex-how-to-join-each-faction) | undated | 2026-12-10 | medium |
| [35] | Of Ash and Steel: two factions, final choice, rank per story, armor per rank, trainers/merchants, HUD flag, same spine | [VGTimes — Order of the Seven or Free Hunters](https://vgtimes.ru/guides/141845-orden-semi-ili-volniki-v-of-ash-and-steel-kakuyu-frakciyu-vybrat.html) | 2025-12 | 2026-12-10 | medium |
| [36] | Of Ash and Steel Order join: scattered knights, personal problems, ceremony | [VGTimes — How to join the Order of the Seven](https://vgtimes.ru/guides/140423-kak-vstupit-v-orden-semi-v-of-ash-and-steel.html) | 2025-12 | 2026-12-10 | medium |
| [37] | Of Ash and Steel Hunters trials; Trial of the Tree point of no return, ends Act One | [Into Indie Games — Joining the Free Hunters](https://intoindiegames.com/walkthroughs/of-ash-and-steel-walkthrough-joining-the-free-hunters-the-trials-of-resolve/) | 2025-12 | 2026-12-10 | high |
| [38] | Of Ash and Steel: two factions with exclusive rewards; Steam review score | [Steam — Of Ash and Steel store page](https://store.steampowered.com/app/2893820/Of_Ash_and_Steel/) | undated | 2026-12-10 | high |
| [39] | Of Ash and Steel Update 2.0 contents; no faction changes reported | [ixbt.games — Of Ash and Steel anniversary update](https://ixbt.games/en/news/2026/11/25/rossiiskaia-gotika-polucila-ulucseniia-boevoi-sistemy-grafiki-i-novyi-rezim-vyslo-obnovlenie-v-cest-godovshhiny-of-ash-and-steel.html) | 2026-11 | 2026-12-10 | medium |
| [40] | Of Ash and Steel: reunite the knights to join (second source) | [PatchCrazy — How to recruit Beltran](https://patchcrazy.co.uk/how-to-recruit-beltran-in-of-ash-and-steel/) | undated | 2026-12-10 | low |
| [41] | Drova: story largely identical whatever the choice | [RPG Site — Drova review](https://rpgsite.net/review/18612-drova-forsaken-kin-review) | 2025-10 | 2026-12-10 | high |
| [42] | Drova: labour to prove yourself; trainers gated by quests; crime forgiveness | [GamingTrend — Drova review](https://gamingtrend.com/reviews/drova-forsaken-kin-review-survival-and-solidarity/) | 2024-10 | 2026-12-10 | medium |
| [43] | Drova Remnants approval web; "no going back" warning; railroaded conversation | [Steam Community — joining a faction question](https://steamcommunity.com/app/1585180/discussions/0/4695658272798164125) | 2024-10 | 2026-12-10 | medium |
| [44] | Drova: rival gate guards refuse entry, can't be attacked; NPCs inside still talk | [Steam Community — get into Nemeton after joining the Remnants?](https://steamcommunity.com/app/1585180/discussions/0/4695658272798166948) | 2024-10 | 2026-12-10 | medium |
| [45] | Drova: lose access to the other camp's area (second source) | [Steam Community — Difference between fractions](https://steamcommunity.com/app/1585180/discussions/0/4695658272798025627) | 2024-10 | 2026-12-10 | medium |
| [46] | Drova: fines, reparations, redemption tokens; stolen armor recognised | [Steam Community — Stealing, any consequences?](https://steamcommunity.com/app/1585180/discussions/0/4695657593802096421) | 2024-10 | 2026-12-10 | medium |
| [47] | Remake: most armors not sold; new armors unlock with faction rank (snippet only) | [gamingbolt — Gothic Remake, everything you need to know](https://gamingbolt.com/?p=645402) | undated | 2026-12-10 | low |

## Staleness map

Freshness windows by claim class: mechanics of recent games (Gothic 1 Remake, Of Ash and Steel, Drova) 12 months, UI 12 months, reception 12 months, mechanics of older games 240 months. Computed by `recon_kit.py staleness`:

| Claim | Class | Published | Re-check by | Stale |
|---|---|---|---|---|
| Archolos opaque promotion frustrates players | reception | 2022-01 | 2023-01-01 | yes |
| Drova Remnants approval web and "no going back" warning | mechanic-recent | 2024-10 | 2025-10-01 | yes |
| Drova spatial lock-out by gate guards | mechanic-recent | 2024-10 | 2025-10-01 | yes |
| Faction choice that changes little is the main criticism | reception | 2025-10 | 2026-10-01 | yes |
| Of Ash and Steel exclusive choice, Trial of the Tree ends Act One | mechanic-recent | 2025-12 | 2026-12-01 | yes |
| Of Ash and Steel Order join via scattered knights | mechanic-recent | 2025-12 | 2026-12-01 | yes |
| Of Ash and Steel rank per story, armor per rank, HUD flag | mechanic-recent | 2025-12 | 2026-12-01 | yes |
| Gothic 1 Remake Old Camp join structure | mechanic-recent | 2026-06 | 2027-06-01 | no |
| Gothic 1 Remake witness-based crime spread | mechanic-recent | 2026-06 | 2027-06-01 | no |
| Gothic 1 Remake glossary tab, no faction screen | ui | 2026-06 | 2027-06-01 | no |
| Gothic 1 Remake exclusive permanent membership | mechanic-recent | 2026-07 | 2027-07-01 | no |
| Of Ash and Steel Update 2.0, no faction changes | mechanic-recent | 2026-11 | 2027-11-01 | no |
| Gothic 3 reputation gates armor and areas | mechanic-classic | 2008-06 | 2028-06-01 | no |
| ELEX ranks and Captain promotion | mechanic-classic | 2022-11 | 2042-11-01 | no |

Seven claims are past their window. They concern games that may have been patched since the sources were written (Drova 2024 posts, Of Ash and Steel guides from before Update 2.0). A refresh run (`bmad-deep-recon` refresh) should re-check the Drova and Of Ash and Steel claims against current patch notes first.
