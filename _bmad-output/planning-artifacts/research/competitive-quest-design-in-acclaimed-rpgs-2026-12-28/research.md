---
title: 'competitive research: quest design in RPGs acclaimed for their quests'
type: 'competitive'
topic: 'quest design in RPGs acclaimed for their quests'
decision: 'Set 10 to 20 checkable quest design rules for the quests:design command'
source: 'native run (parallel web research, 2 rounds, 5 research assistants + 1 verifier)'
status: complete
preset: 'standard'
validation: 'normal'
claims_verified: 8
claims_unverified: 14
claims_disputed: 2
created: '2026-12-28'
updated: '2026-12-28'
---

# Competitive research: quest design in RPGs acclaimed for their quests

**Decision this research serves:** set 10 to 20 checkable quest design rules that the `quests:design` command will apply to every quest.

**Scope:** Gothic 1 and 2 (with the 2026 Gothic 1 Remake), The Chronicles of Myrtana: Archolos, The Witcher 3, Kingdom Come: Deliverance (KCD) 1 and 2,
Fallout: New Vegas, Disco Elysium, Baldur's Gate 3 (BG3). Counter-examples: Dragon Age: Inquisition and Starfield. No game was swapped.
Small-team RPGs (Pentiment, Drova, Esoteric Ebb, The Age of Decadence, Citizen Sleeper) were added in round 2 as evidence on cost.

Labels, checked statements and recurring names are explained in **How to read this report**, below the rules table.

## Executive summary

**What to do:** choose from the 19 candidate rules below, detailed in **Recommendations**. Test these seven first: R1 (a turn), R3 (goal, not method), R4 (broken-state table), R6 (a visible
consequence), R7 (shared core), R9 (directions that stay available) and R12 (failure is an outcome). They have the best evidence and most cost writing time, not new systems.

Four findings drive this:

1. **Context decides, not the type of objective.** CD Projekt's "no fetch quests" rule bans the shopping list, not carrying things [1]. In one Dragon Age: Inquisition
   zone, the same reviewer accepted killing ten rams for refugees and rejected killing three bears because of a stranger's note [2]. But a written reason is not
   enough: five herbs that a clan supposedly needed to survive grew ten steps from the woman asking for them [3], and players forget context when many errands are given at once
   [4]. The errand needs a turn, a character or a visible effect.
2. **Consequences must be seen and traced, and they do not need branches.** Sasko (The Witcher 3) calls an untelegraphed consequence mostly not worth the investment [5]. The cheap
   forms found are a stored flag with a changed line [6], a hidden score read once [7], new occupants in a place, with a few barks (short lines spoken in passing) [8] and a trader who is
   gone (medium) [9]. Long exclusive branches are what a freelance designer [10] and a critic of one small team's game [11] warn about.
3. **Quests without markers fail in a few specific, checkable ways.** The complaints name an ambiguous landmark, a kill-all count with no hint of where the rest are [12], no
   way to ask the obvious question [13], a location written too late (medium) [14], wrong compass words (medium) [15], and a direction heard once and
   gone (medium) [16]. Praise goes to the same games when places are distinctive and information stays available.
4. **Every quest needs an answer to a broken state.** Larian scripts against dead NPCs, stolen items and steps done out of order [17]; Obsidian required New Vegas to survive
   killing everyone or no one [18]. A 2026 review faults a game for quests silently lost by order of play [19]. A clear, acknowledged failure is a valid and
   cheap answer. This matters most in a world where deaths are permanent.

**Biggest caveat:** rewards and faction links have the thinnest evidence. No developer explanation of reward size, of New Vegas's reputation system or of KCD's
per-town reputation was found, so R16 to R18 lean mostly on critics, guides and players. Two popular beliefs did not survive checking as stated: that delayed consequences impress *most*,
and that exclusive branches are *always* a waste.

## Candidate rules at a glance

**Evidence labels:** **Strong** = developer statements plus an independent source. **Moderate** = one developer or several critics. **Opinion** = isolated cases or our inference.

| # | Candidate rule | Evidence | Cost |
|---|---|---|---|
| R1 | Every quest has a turn | Strong | Low |
| R2 | The world agrees with the stated need | Moderate | Low |
| R3 | The objective names the goal, not the method, and two routes reach it | Strong | Medium |
| R4 | Every quest answers the broken states | Strong | Low to medium |
| R5 | Every option has a reason to be chosen | Strong | Low |
| R6 | Every outcome leaves a visible, traceable mark | Strong | Low |
| R7 | One shared core, short exclusive parts | Strong for a small team | Saves cost |
| R8 | Someone acknowledges the result | Moderate | Low |
| R9 | Directions are true, unique and stay available | Strong | Low |
| R10 | Someone can be asked | Moderate | Low |
| R11 | No hidden precondition, no blind count | Opinion | Low |
| R12 | Failure is an outcome | Strong | Low |
| R13 | Time limits are announced and rare | Moderate | Medium |
| R14 | A kill quest gives a reason, useful knowledge or a decision | Moderate | Medium |
| R15 | No repeated pattern nearby | Moderate | Free |
| R16 | The reward fits the solution and never punishes kindness | Opinion | Low |
| R17 | A faction quest says which doors it closes | Opinion | Low |
| R18 | Every quest touches another quest, NPC or faction | Moderate | Low |
| R19 | No recap scenes; key facts stand alone | Moderate | Saves cost |

## How to read this report

**Reading the labels:** an unmarked claim rests on a source graded high, which means the source clearly says it, not that it is proven. "(medium)" and "(low)" mark
weaker sources. Most evidence here is what designers and critics *say* works. Nothing found measures it. In the Source appendix, a source carries the lowest grade given to any claim taken from it.

Eleven statements were checked against independent sources (`digests/verification-r2.md`). "Verified" means supported, "narrowed" true in a smaller form, "disputed" that sources disagree, "unverified" not enough evidence:

| | Statement as first worded | Outcome |
|---|---|---|
| V1 | An errand is fine if it carries story | Verified |
| V2 | Delayed consequences impress most, if the cause is visible | Disputed |
| V3 | Exclusive story branches are a poor investment | Disputed |
| V4 | Every quest needs an answer to broken states | Verified, narrowed |
| V5 | Quests without markers need precise directions and known facts | Verified, narrowed |
| V6 | Timers are accepted if announced, resented if hidden | Verified, narrowed |
| V7 | Missing acknowledgement is resented more than missing branches | Unverified |
| V8 | Exclusive faction joining is a strength that thins out later | Verified |
| V9 | Dense skill checks early; failure leads somewhere | Early density unverified; failure verified |
| V10 | Filler harms even a good RPG | Verified, narrowed |
| V11 | Kill quests need investigation, a named target and a decision | Narrowed, thin |

**Names used often:** Sasko (CD Projekt, quest designer on The Witcher 3), Sawyer (Obsidian, director of New Vegas and Pentiment), Kostov (Larian, scripter), Keenan and Kurvitz (ZA/UM, writers of Disco Elysium),
Pankratz (Piranha Bytes, director on Gothic, Risen and Elex). Studios: Alkimia (Gothic 1 Remake), Warhorse (KCD), inkle (80 Days).

## 1. Quest structure and hooks

**Finding a quest.** In the cases found, the praised hooks come from a person or from something the player has just seen. The Witcher 3's notice boards mix contracts with mundane notices useless to the player, which
makes them a quest hub that does not feel built for the hero (medium) [20]. Night of the Raven, Gothic 2's expansion, plants its content from the start: Xardas mentions a threat in his second sentence,
Cavalorn stands a few steps from the tower, and disappearances and earthquakes point at the new area [21]. The weak version is Starfield's: quests enter the log from
overheard chatter and mean nothing until the player follows the marker [22]. The same critic's rule of thumb is that a job from a terminal, not a person, is probably bad [22].

**Opening.** Sasko's GDC 2023 talk advises withholding key information on purpose: "We want the players to want the story" [5]. The Bloody Baron does this:
he will not say what he knows about Ciri until Geralt finds his family, and the search of his own house reveals why they fled [23]. Keenan (Disco Elysium) describes the opposite failure: players see at once that an
NPC in crisis will hand out a task, and stop listening. ZA/UM made characters strange and particular first, and functional second [6].

**Turning.** The praised quests break the expectation they set:

- Starfield's UC Vanguard supply run becomes a monster siege [24].
- KCD1's *Masquerade* has you collect real Cuman armour, then learn it is no use because villagers expect a caricature [25].
- Planescape: Torment's cursed box "starts out like a standard fedex quest" until nobody wants it and the player returns to confront the giver [26].
- KCD2's *The Thunderstone* is one plain objective whose holder keeps changing, and ends in a dilemma between two needy families [27].

The Witcher 3's writers also avoided repeating one trick, so that players could not predict the pattern (pre-release, medium) [28].

**Structuring a group of quests.** In the Gothic 1 Remake, admission to the Old Camp bundles small jobs from different residents under one goal, impressing the camp's Shadows, and at least one job can be skipped (medium) [29].
The New Camp's admission ends in a collective test, a rank and armour; its guide calls the process "very long-winded", with much running back and forth [30].

**Closing.** Sasko advises cutting the conversations where several characters in turn repeat what just happened, and giving key information in quiet, focused moments [5]. He now says the almost
four-hour Baron quest needed better pacing; later practice was beats of about 40 minutes, then a breather [31]. A Starfield reviewer names the missing close as the fault: "promising starts frequently come to
disappointing conclusions" [32].

**Surviving the player.** Larian's stated goals are that the game can always be finished and that the story stays consistent [17]. Its quest logic stores arrival, not route: "We just know that you arrived
at B" [33]. When a needed NPC is dead, Larian uses one the player has met, then another, then a new one [17]. Substitutes have a cost: one stand-in later speaks as if the dead man were
alive [34]. The cheaper form is an object: if both leads to Act 2 die, a journal appears on the last body [35].

## 2. Choices, consequences and what they cost

**What makes a choice feel real**

- *Every option has a reason to be picked.* Sawyer's test for an option is "Why would anyone want to pick c?" [36]. Sasko asks for dilemmas that match what the player would naturally want to do, with stakes set up first [5].
- *There is something between the extremes.* One reviewer blamed a Starfield crime investigation for offering only killing the culprit or taking a bribe, with no way back to the quest giver to discuss it [37].
- *The game does not label the right answer.* A BG3 critic praised it for having "the confidence to let you simply not know" [38].
- *The choice has an aftermath.* BG3's launch evil ending lasted seconds and was called "a choice for choice's sake" [39]. Larian's later epilogue, added for the abrupt ending in general, was mostly talk and paper: a reunion party, letters and newspaper clippings [40].
- *It can matter with no later effect.* One critic valued Avowed's choices that led nowhere else, and disliked The Veilguard's pop-ups proving that choices mattered [41].

**Delay and visibility (V2, disputed as first worded).** Sasko says delayed consequences make the biggest impression and must be visible [5]; Cyberpunk's discreet ones went unnoticed, while The Witcher 3 had
Geralt recap the link [42]. An independent case supports the effect: a town in Avowed burns hours after a missed hint, and the writer could work out why [16]. Nothing found
shows delayed consequences impress *most*. How to signal is also contested. Sawyer always tells the player that something counted, without saying who or how [43], while Gearbox removed its
"will remember that" message on purpose (medium) [44]. The common ground is that the player can trace the cause inside the fiction.

**What it costs.** The figures below are the ones found:

| Item | Figure |
|---|---|
| Letting the player pick one of four call signs (Disco Elysium) | 428 new dialogue cards, all voiced and localized [6] |
| All of Disco Elysium's writing | one million words, five years, about 70% rewritten once and 50% twice [45] |
| New Vegas | 18 months, about 65,000 lines; "It's triage." [46] |
| A big Witcher 3 quest script | one to two weeks for a first draft, then months of iteration [42] |
| A Witcher 3 open-world side quest | mostly built around existing assets; target of at most 15 lines, often broken [47] |
| Pentiment | about 15 people, three years, "as scrappy as possible" [48] |
| Esoteric Ebb | one writer, 2018 to 2026, over 1.25 million words written (medium) [49], 700,000 shipped [50] |

**Branch or share the core? (V3, disputed in general, sound for a small team.)** CD Projekt's co-CEO calls The Witcher 2's split middle act "a waste of resources" from a production view [51]. Cannon, a freelance narrative
designer, says consequence-driven branching costs "so much time, money, crunch, and wasted content" [10]. An essay on The Age of Decadence blames multiplying branches for a late game that feels "short and curiously empty", partly fixed by later patches [11].
On the other side, inkle saw 80 Days' unseen content as an advantage [52], and Larian invests in content that "maybe 0.001% of the audience will see" [53]. inkle's content was made of short city episodes, with only a few variables
tracked between them [54], and Larian was approaching 500 people [55]. Our reading: exclusive content works when it is short and self-contained, or when the studio is very large.

**Cheap reactivity, from cheapest to dearest** (the order is ours)

1. *A changed line.* One stored yes/no, read by a later line: Disco Elysium's shaved beard [6]. In Gothic 2, the bully who bars the port tavern shows respect if you return as a mage [26].
2. *A shared history score.* Pentiment adds up what an NPC liked and disliked, reads it at one moment, and shows what the NPC remembers (from a student paper) [7].
3. *Who stands in a place.* Obsidian's design document for a site in The Outer Worlds 2 lets the cleared site fill with the winning faction's troops: "a few of these troops should have barks, but that's it" [8]. In Kenshi, handing in a leader empties their camp [56].
4. *One object, two recipients.* In the Gothic 1 Remake, Diego's list can go to the rival camp, which opens a new quest with a falsified list [30].
5. *Simulation reused.* KCD1's theft quest draws on routines, noise and dogs, not scripted options [57]. The hidden bill was large: almost 14 months of finishing work after launch [58].

The form to avoid is a recurring variable that every speaker must use, such as the call sign above.

Two warnings. Micro-reactivity raises expectations: "The player starts noticing when it's not happening" [45]. And acknowledgement does not rescue a dull choice [41]. The claim that
players resent missing acknowledgement *more* than missing branches stays **unverified** (V7); that small acknowledgements are noticed is supported [26][59].

**Failure and time.** CD Projekt never fails a main quest because of a choice: "We treat those things as outcomes" [60]. In KCD1, most quests bend when an appointment is missed [61], and one quest lets a failed objective be won back because the
fugitive really is on the road [62]. A critic praised Disco Elysium because failures are "not dead-ends" [63]. On time limits (V6, narrowed), quests cut off by story progress without warning felt "rather unfair" in Hell is Us [64], and a guide warns players of the same in The Veilguard [65], while KCD2's audible
twelve-bell countdown was called "deeply memorable" after three game-overs [66]. In KCD1, timers start only on acceptance [61], but no independent source says that this is what makes them fair.

## 3. Guidance without quest markers

**The remake changed the journal, not the principle.** Alkimia refused a minimap even as an option, but judged that the original's guidance "just wasn't enough". It added a diary and an objective view, written as
"what would the hero know" (pre-release) [67]. Disco Elysium's journal needed "a complete overhaul one year before release" [45].

**What works**

- *A place relative to something visible.* Assassin's Creed Odyssey's exploration mode has the giver place the target by landmark, and the clue stays on screen [68]. KCD1 marks an area, never the answer, though some find the areas too large [57].
- *Being walked there.* Some Gothic Remake NPCs lead the way [12].
- *Someone to ask.* KCD2's hardcore mode replaces position markers with NPCs who say roughly where you are, plus sun, moon and stars [69]. Warhorse also placed a beggar as a "road sign" where the player is set free [70].
- *A map to find or buy, and a record of people met* [67][71]. Elden Ring's lack of an NPC record was a major frustration, and a patch added map icons within weeks [72].
- *A compact, distinctive world.* PC Games credits Khorinis's dense, memorable places [73]. Vague trails worked in FromSoftware's small worlds and failed on Elden Ring's map [74].

**How it fails**

| Failure | Case |
|---|---|
| Landmark that fits several places | "the cave near the pond" in the Gothic Remake [12] |
| Kill-all count with no hint of what is left | bloodflies "within 20 paces" [12] |
| No option to ask an NPC who clearly knows | the free bed in the Old Camp [13] |
| Location written only at a later state (medium) | "I need to talk to Lester", who stood outside the mine [14] |
| Word in the text differs from the item (medium) | "swampweed", when only one named variety counted [14] |
| Unstated precondition (medium) | Klaasje's window in Disco Elysium [75] |
| Wrong direction (medium) | two wrong compass words and one wrong place name in Morrowind [15] |
| Overshoot cue missed (our reading; a reply says the journal gives one) | six in-game days past the ruins in Morrowind [76] |
| Solution that contradicts the brief | recruiting Old Camp people without going there [13] |

V5 is verified in a narrower form: without markers, facts must stay available after the conversation and places must be readable. Precise text is not the only way. Hell is Us mostly works with no stated
objectives, but going back for a missed spot "can become tedious", with no way to place your own marks [64]. The uncounted kill-all rests on one review only.

**The limit.** Directions must be written in from the start: a critic argues that Skyrim is unplayable with markers off because nobody says where things are [77]. Many players still could not find Morrowind's first contact despite a full briefing (medium, the author's impression) [77].
The Elder Scrolls Online's director says very few people would play a game with such directions today [78]. Archolos draws both verdicts, a superb journal (medium) [79] and "vague" logs (medium) [80].

## 4. Objective variety, fetch and kill quests

**Fetch.** The banned form is "get me 10 bear pelts, 5 eggs, 6 candles"; carrying one object is fine if it leads to a conversation, a choice or a secret [1]. Kotaku's critics say of the Baron quest that the play is ordinary and "the context it's wrapped in" is
everything [81]. V1 is verified by designers from other studios [4][26]. Techniques seen:

- *Temptation.* Whistler gives you 100 ore to buy back his sword for 110, and you may keep the money; Diego is impressed by the swindle [29].
- *Several verbs on one small problem.* New Vegas's *Flags of Our Foul-Ups* can be solved with Speech, Science, training or drugs [82].
- *First rung of a job.* Starfield's Ryujin line starts with fetching coffee and moves to spying [24].
- *A weak hero.* Turnip picking in Gothic 2 is welcome because every early fight can kill you [83]. The model breaks when safe quests run out [12].

**Kill (V11, narrowed, thin evidence).** The Witcher 3 dropped generated contracts because the result was "very unsatisfying" [47]. The handmade *Devil by the Well* goes from notice to haggling, a search of the village and well, the bestiary, a ritual, the fight,
then the report [84]. The research gives both the weakness and the victim's past, which gave one critic "a real sense of empathy" [85]. It also has to pay off in play: Kotaku's reviewer says it matters because equipment cannot change
during the fight, but that the mysteries rarely need the player's own deduction [86]. Another way is to make the target a decision, such as Avowed's traitor (medium) [41]. Nothing found shows that a *named* target is what does it.

**Variety.** Repetition is blamed even in the best games: The Witcher 3's clue trails were "overcooked" [87], and Starfield's temples are "interesting exactly once" [32]. Assassin's Creed Origins
allowed only one "eradicate" quest per hub [88]. Tailing is the worst case found: following Bullit for slow laps with no risk of being noticed tests only patience [13].

**Filler (V10, narrowed).** Inquisition's Hinterlands holds fifty-four side quests, but the designer who counted them blames lost momentum, not the number [89]. Its creative director admits "We underestimated, to some degree, the completionist drive"
[90]. Light quests are useful "buffers" between heavy ones [3].

## 5. Rewards, and links between quests, NPCs and factions

*This is the thinnest dimension: mostly critics, guides and players.*

**Rewards that carry meaning**

- *A person.* Gothic's learning points are worthless without a teacher, so players remember who teaches what [91]. KCD1's miller turns a debt into a fence, a lockpicking teacher and a questline [92].
- *A reward that fits the solution.* Cass's bonus in New Vegas depends on a bloody or a peaceful ending (medium) [93].
- *A lasting cost.* The unique rifle This Machine is available on both paths, but turning in the smuggler removes a trader (medium) [9].
- *Reporting back pays.* In *Devil by the Well*, the return visit gives as much XP as the kill [84].
- *A refused reward.* Citizen Sleeper's creator still recalls a Witcher 3 quest in which an old man, shown that his dragon is a wyvern, "won't be paying you the dragon money" [94].

**Economy.** CD Projekt put most XP in quests and little in kills, to predict the player's strength, and kept Geralt poor so that payment matters [95]. Two Kotaku critics still out-levelled the game [86][81]. Two player reports show rewards going wrong: Archolos's
kind solution to a family quarrel became a net loss (medium) [80], and in Drova better gear lying on the main path made side quests feel wasted (medium) [96].

**Links.** Asked what made him proudest in Gothic and Risen, Pankratz named "a network of missions and NPCs that depend on each other, who know each other" [97]. The hinge quests between Gothic's camps are the concrete form: ordered to remove Mordrag, you can let him walk you to his
own camp instead [30]. Sharing NPCs also creates bugs: one KCD1 side quest was blocked if the main story moved first (medium) [25].

**Factions.** V8 is verified: exclusive joining is a strength, and its payoff then thins out. In the Gothic 1 Remake, PC Games' templar had nothing to do in the Swamp Camp from early chapter 3 of 6 [98]. The same is reported for Risen [99], Risen 3 [100] and Fallout 4 (medium) [101], though the Risen 3 reviewer remembers Risen 1's choice as a real commitment. In
Gothic 1 one of its makers reported the production cause: about 80% of the game was built in the last four months, and late camp quests were cut [102]. Other findings:

- New Vegas gives a warning quest before lock-out and one pardon for earlier crimes (medium, one player's account) [103].
- Factions convince when members disagree with each other [104].
- Lasting membership is liked: a finished Starfield questline keeps giving extra dialogue options [22].
- Reputation per settlement (KCD1) keeps trouble local [105].

## 6. Reception: what is praised and blamed

| Game | Praised in the quests | Blamed in the quests |
|---|---|---|
| Gothic 1 Remake | People and places you learn by heart [71]; the admission web of small jobs | Unclear directions [12], no one to ask [13], empty home camp late [98]. 83% positive on Steam at launch [106] |
| Archolos | 98% positive on Steam in its first two weeks [107]; several solutions per quest (medium) [79] | Backtracking, vague logs (medium) [80]; an ending that ignores deeds (medium) [108] |
| The Witcher 3 | Context and characters [81] | Question marks, repeated clue trails [81] |
| KCD1 / KCD2 | KCD2: alternate endings in nearly every quest [27]; investigations [109] | KCD1's monastery timetable and missing NPCs [62]; KCD2's linear story stretches (medium) [110] |
| Fallout: New Vegas | Depth of missions; one faction can close another's [111] | Entry gate felt like "a mandatory fetch quest hunt" (medium) [112] |
| Disco Elysium | Failure that opens scenes [63]; dialogue [113] | Little lasting consequence [113], a railroaded last act [114] |
| Baldur's Gate 3 | Uncertain moral choices [38] | Act 3 bugs and reactions that never fired [115]; no aftermath to the evil ending [39] |
| DA: Inquisition | Main missions, "distinct, memorable" [2] | Collect / kill / find filler in every zone [3] |
| Starfield | UC Vanguard, Ryujin, Crimson Fleet [24] | Extreme options, skills ignored by scripts [37]; repeated temples [32] |

**Weak last acts are a pattern, and it has production causes.** Gothic 1 ran out of time [102]. Larian notes that the beginning is what testers play most [33]. Starfield's team found its missing
finale only once the whole game could be played, and saved it cheaply by revisiting earlier places [116].

## Cross-dimension insights

1. **The cheapest fixes and the most-blamed faults meet in the text.** Most failures in sections 3 and 5 are missing or wrong sentences: a direction, a precondition, a warning, a line after the event. They can be checked on a spec before anything is built.
2. **Open solutions fight precise journals.** Larian could not make its log more precise "because there are so many ways you can approach things" [33]. A way out is to write what the hero knows and wants, not the route. This is our inference; it matches the remake's "what would the hero know" principle.
3. **Permanent deaths raise the value of clean failure.** Large studios answer a dead NPC with understudies. A small one can answer with a failure that is acknowledged, or with a journal on the body. The evidence for that option is Larian's journal [35], CD Projekt's "outcomes" [60] and the resentment of *silent* locks [19].
4. **Do not promise what later chapters cannot keep.** Early density of skill checks makes a promise [117] (early faction content does too, in our reading), and The Age of Decadence and the Gothic line are both blamed for not meeting it later [11][98]. A rule on the *last* act is worth more than one more early branch.
5. **Consequence as occupancy suits a persistent world.** Who stands in a place, who no longer trades and what is said there are the low-cost forms that recur in Obsidian's games and Kenshi, and they can use facts and memories, not cutscenes.

## Recommendations

These feed the `quests:design` command and `QUEST_SPEC_TEMPLATE.md`, once the user has chosen which to adopt. "Fit" judges cost for this project (project context, not evidence).
The overview table and the evidence labels are at the top, after the executive summary.

### Story and objective

**R1. Every quest has a turn: something the player learns, or that changes, which the offer did not announce (or a real choice or story effect in its place).** *Evidence: strong (V1 verified).*

- *Why:* context without a twist, a character or an effect fades, and the same task can be loved or hated for it.
- *Example:* KCD2's *The Thunderstone*, where each holder has lost the stone in a new way [27]; Torment's cursed box [26].
- *Check:* the spec has a "Turn" line in one sentence. The line may be replaced by a named choice (R5) or a visible effect on the story (R6). Fails if there is none of the three; a link (R18) is not enough. A failing quest is cut or merged.
- *Fit:* low cost, writing only.

**R2. The world agrees with the stated need.** *Evidence: moderate (two critics, one game).*

- *Why:* the fiction collapses when the world contradicts the request.
- *Example:* bad, five "vital" herbs growing beside the woman who needs them, in Inquisition [3].
- *Check:* the spec states why the giver cannot do it alone; which person wants it (or, if it comes from a note, what mystery the note starts); and where the nearest copy of the item is, marked "checked in scene" or "to check". Fails if one is missing.
- *Fit:* low cost; needs a look at the scene.

**R3. The objective names the goal, not the method, and at least two routes reach it, one through an existing system (theft, trade, talk, fight).** *Evidence: strong.*

- *Why:* a critic praises it in KCD2 [27], New Vegas's director describes it as his team's practice [82], and Starfield is blamed for the opposite [37]. Storing the arrival, not the route, keeps it affordable [33].
- *Example:* *Flags of Our Foul-Ups*, one small problem and four verbs [82].
- *Check:* the completing fact is about the result ("has the ledger"), never the route. List the routes, each with the system it uses.
- *Fit:* medium cost; low when the second route is stealing or buying. Exception: a quest of one or two steps may have one route if the spec says why (our number).

**R4. Every quest answers the broken states: giver dead, target dead, item already held, item lost, steps out of order.** *Evidence: strong (V4 verified, narrowed).*

- *Why:* players do all of these, and a silent lock is resented [19].
- *Example:* Kostov's edge-case list [17]; the journal placed on the last dead lead in BG3 [35].
- *Check:* a five-line table in the spec. Each cell is "continues", "changes to…" or "fails, with this journal line". No empty cell.
- *Fit:* low cost with clean failure, medium with substitutes. The project already fails a quest when its giver dies and asks about a goal already in hand; the table adds the other cases.

### Choice and consequence

**R5. Every option has a reason to be chosen, and no option is marked as the right one.** *Evidence: strong (developers at two studios, critics on two games).*

- *Why:* an option nobody would take is wasted work; a labelled one is not a dilemma.
- *Example:* Sawyer's "Why would anyone want to pick c?" [36]; Starfield's kill-or-bribe as the failure [37].
- *Check:* for each option, write "a player picks this because…" with a gain *and* a cost. The stakes are stated before the choice. No dialogue, journal or reward text says which option is right.
- *Fit:* low cost. Not every quest needs a choice.

**R6. Every outcome leaves one visible mark that the player can trace to what they did.** *Evidence: strong on visibility; the primacy of delay is disputed (V2).*

- *Why:* an untelegraphed consequence is mostly wasted investment [5].
- *Example:* Avowed's town, whose cause the player could rebuild from an earlier hint [16]; a camp that changes occupants [8].
- *Check:* for each outcome: what is seen, where, when, and which earlier line lets the player link them. Optional: one mark comes later, in another act. A quest without one does not fail.
- *Fit:* low cost with a line, a missing trader or a changed occupant.

**R7. One shared core: outcomes differ in scenes and lines, and exclusive parts are short and self-contained.** *Evidence: strong for a small team, disputed as a general truth (V3).*

- *Why:* branches multiply in cost [10]. By a critic's account, they left one small team's late game thin, until later patches [11].
- *Example:* bad, The Witcher 2's split act, judged "a waste of resources" by its own studio [51]; good, 80 Days, where short exclusive episodes work, although its three months became nine and one region shipped thin [54].
- *Check:* count the steps seen by only one path and the facts that later quests must read. Set a ceiling (for instance two steps and two facts; the numbers are ours) and justify anything above it.
- *Fit:* it saves cost.

**R8. Someone acknowledges the result: the giver, and one other person it concerns.** *Evidence: moderate (small acknowledgements are noticed; V7's comparison is unverified).*

- *Why:* a missing reaction reads as missing content; Larian found this in BG3 [115].
- *Example:* Gothic 2's tavern bully, who changes tone when you return as a mage [26].
- *Check:* per outcome, name two NPCs and their new line. For a big event, list who should have heard of it.
- *Fit:* low cost with NPC memories; count voice lines. One changed line can satisfy both R6 and R8 if the player will meet it.

### Guidance

**R9. Directions are true, unique, and stay available after the conversation.** *Evidence: strong (V5 verified, narrowed).*

- *Why:* in our reading, most of the failures in section 3 come from breaking one of these three words; R10 and R11 cover the others.
- *Example:* bad, "the cave near the pond", when there are several [12], and Morrowind's wrong compass words (medium) [15].
- *Check:* on the spec: the location is in the first journal entry; the text uses the item's exact in-game name; long routes have a "you have gone too far" cue. In the scene, each marked "checked" or "to check": the landmark fits only one place; the compass words are right.
- *Fit:* low cost. The template's six direction rules already cover much of this; the new parts are uniqueness, exact item names and the overshoot cue.

**R10. For each search step, someone in the world can be asked.** *Evidence: moderate.*

- *Why:* if dialogue is the compass, the question must exist.
- *Example:* bad, only one NPC in the Old Camp could say where the free bed was [13]; good, KCD2 hardcore relies on asking [69].
- *Check:* for each search step, name one person other than the giver with a "where is…?" line, or say what sign replaces them.
- *Fit:* low cost with a generic line per district.

**R11. No hidden precondition and no blind count.** *Evidence: opinion (one review and one player thread; no independent source on counts).*

- *Why:* a player who follows the text and sees nothing happen thinks the quest is broken.
- *Example:* both bad, the bloodflies that could not be found [12] and Klaasje's window (medium) [75].
- *Check:* if a step needs something first, its text says so. For "clear" steps, show the count and tell where the last ones are, or stop at "enough".
- *Fit:* low cost; the project's progress toasts already show counts.

### Failure and time

**R12. Failure is an outcome: a lost fight, a failed check or a missed step leads to another scene, or closes the quest with its own line.** *Evidence: strong.*

- *Why:* it is content the player remembers and, in our view, it discourages reloading.
- *Example:* KCD1's fugitive, who can still be caught on the road after the objective has failed [62]; Disco Elysium's failures [63].
- *Check:* each failure cause has a journal line in the hero's voice, and counts as an outcome for R6, so it also leaves a visible mark. Fails if a failure cause has no journal line.
- *Fit:* low cost, and close to the project's permanent consequences.

**R13. A time limit is stated in the dialogue and the journal, has a cause in the story, and is rare.** *Evidence: moderate (V6 verified, narrowed).*

- *Why:* cut-offs the player was not told about feel unfair [64]; stated clocks can make the most memorable quests [66].
- *Example:* KCD2's twelve-bell countdown, a clock you hear [66].
- *Check:* the spec quotes the dialogue line and the journal line that state the limit, its cause in the story, and what happens at zero. The clock starts only after the player has read or heard the limit. Across quests, at most two timed quests per act (our number).
- *Fit:* medium cost (clock-driven facts). Some players skip timed quests, as a Prey reviewer did (medium) [120], so do not put one on the main path lightly.

### Objectives

**R14. A kill quest gives a personal reason, knowledge that helps in the fight, or a decision about the target.** *Evidence: moderate and thin (V11 narrowed).*

- *Why:* the fight itself is rarely new; one of the three makes it matter.
- *Example:* *Devil by the Well* [84], where the search gives the weakness and the victim's story [85].
- *Check:* which of the three does the quest use? If it is knowledge, name its effect in combat.
- *Fit:* medium cost. With no respawn, each target is unique and its death is permanent, so scarcity already helps.

**R15. No objective pattern repeats back to back, and "clear the place" is limited to one per area.** *Evidence: moderate.*

- *Why:* repetition is blamed even in acclaimed games [87][81].
- *Example:* one "eradicate" quest per hub in Assassin's Creed Origins [88].
- *Check:* the spec gives one main verb (carry, find, persuade, steal, kill, escort, watch), compared with the list of quests of the same area and act. Fails if the quest expected just before or after it has the same verb, if the area already has a "clear the place" quest, or if the player must follow someone with no risk of being noticed.
- *Fit:* free; it needs a list of quests by verb.

### Rewards and links

**R16. The reward fits the solution, and the decent solution is never a net loss unless the quest says so.** *Evidence: opinion (guides, single players, one developer on economy).*

- *Why:* rewards tell the player what the game values.
- *Example:* good, Cass's two bonuses (medium) [93]; bad, Archolos's peacemaker who loses money (medium) [80].
- *Check:* total each path's gains and costs. At least one reward in the quest is not gold or XP: a teacher, access, a trader, information, a relationship.
- *Fit:* low cost. An unpaid reward is allowed when it is the point ("dragon money") [94].

**R17. A faction quest says which doors it closes before it closes them.** *Evidence: opinion (one player's account and one developer's principle); the fault is only partly sourced.*

- *Why:* exclusivity is a strength only if the player understands it. Pankratz accepts hidden consequences on one condition, that the player can understand what the faction believes (pre-release, medium) [97].
- *Example:* good, New Vegas's warning quests (medium) [103].
- *Check:* the spec lists the quests this one closes and quotes the line that says so beforehand, or states "closes nothing".
- *Fit:* low cost, one line. The expensive part, keeping factions alive in later acts, is a plan for the whole game (see below).

**R18. Every quest reads or feeds something outside itself: another quest, an NPC's memory or a faction.** *Evidence: moderate (one developer, several cases).*

- *Why:* the web of people who know each other is what Gothic's own director was proudest of [97].
- *Example:* Diego's list, which works for two camps [30]; the KCD1 miller [92].
- *Check:* the "Quest Dependencies" section has at least one entry, and an object or person useful to a rival has a planned second use. For each shared NPC, say what happens if the other quest moves first.
- *Fit:* low cost with facts, but each link adds a state to R4.

**R19. No recap scenes, and key facts stand alone.** *Evidence: moderate (one studio).*

- *Why:* repeated summaries waste lines, and facts get lost in noise [5].
- *Example:* Sasko's own case: in many questlines several characters in turn summarise the same events, and most of those talks can go [5]. As a yardstick, The Witcher 3 aimed for 15 lines at most per open-world quest and often broke the target [47].
- *Check:* no line repeats what the player just did or read. The direction or the clue is alone in its line, not inside a joke or a list. The spec gives its line count; above 15 for a side quest, it says why.
- *Fit:* it saves writing and voice cost.

### Kept out of the per-quest rules

- **Skill checks early and steady.** Sawyer front-loads checks and later has them counted per skill [117][118]. This comes from one studio and concerns the whole game, so track it as a count across quests (V9: early density unverified).
- **The last act first (strong, V8 verified).** Late thinning is a repeated criticism of the Gothic line [98][99][100], and weak endings have production causes (section 6). Keep a table by faction and act, with at least one quest or main-quest variation in each cell, and fill the late acts before adding early faction quests.
- **Loot on the main path.** Better gear lying free on the way made one player's side quests feel wasted (medium) [96]. This is a level design check.
- **XP in quests more than kills** [95]. An economy decision for the GDD, not a quest rule.

**How to adopt:** try the seven starting rules (R1, R3, R4, R6, R7, R9, R12) on three existing specs of different kinds before writing them into the command. A rule that cannot be answered in one line of the spec is not checkable yet.

## Open questions

- **How are rewards sized?** No developer figure was found. It would take developer interviews or a count from game data.
- **How did New Vegas and KCD design reputation?** Sawyer's GDC talk on choice architecture is members-only on GDC Vault; only its abstract could be read.
- **How does Gothic steer the player through dialogue?** GameStar's language analysis is the most relevant article found, but the site refused access, so only a search excerpt was seen (low) [119]. Reading it by hand is worth the time.
- **How does the Archolos team design quests?** No interview was found on a readable site. Its evidence here is votes, scores, player reviews and short forum posts.
- **How did Drova's six-person team keep scope?** Interviews exist on hosts this run could not open.
- **Do "clock starts at acceptance" and "uncounted kill-all" hold beyond single cases?** Playtests of the project's own quests would answer this faster than more reading.

**Access limits.** YouTube, Reddit, Eurogamer and Rock Paper Shotgun could not be read, and age-gated Steam threads were left closed. Talks were read through written reports, except one slide deck. Several PC Gamer and GamesRadar pieces re-report a podcast or video that was not checked. PC Gamer, GamesRadar and Kotaku supply a large share of the sources, so publisher diversity is limited.

## Source appendix

| [n] | Claim or finding it supports | Publisher | Pub date | Accessed | Confidence |
|---|---|---|---|---|---|
| [1] | Fetch-quest rule | [MCV/Develop (type: developer interview)](https://mcvuk.com/development-news/the-witcher-3-quest-designers-talk-balancing-story-with-gameplay-and-declaring-war-on-fetch-quests/) | 2016-05 | 2026-12-28 | high |
| [2] | DA:I review: rams, bears, main missions | [PC Gamer (type: criticism)](https://www.pcgamer.com/dragon-age-inquisition-review/) | 2014-11 | 2026-12-28 | high |
| [3] | DA:I filler, the five herbs, buffers | [Kotaku (type: criticism)](https://kotaku.com/dragon-age-inquisition-has-a-filler-problem-1667277518) | 2014-12 | 2026-12-28 | high |
| [4] | Collecting needs an effect; stacked quests are forgotten | [Game Developer (type: developer talk, reported)](https://www.gamedeveloper.com/pc/gdc-learning-from-i-world-of-warcraft-i-s-quest-design-mistakes) | 2009-03 | 2026-12-28 | high |
| [5] | Ten lessons from The Witcher 3 and Cyberpunk 2077 | [Game Developer (type: developer talk)](https://www.gamedeveloper.com/marketing/10-key-takeaways-from-the-quest-design-of-cyberpunk-2077-and-the-witcher-3) | 2023-03 | 2026-12-28 | high |
| [6] | Micro-reactivity, quest givers, call sign cost | [Game Developer (type: developer talk, GDC 2021 write-up)](https://www.gamedeveloper.com/business/understanding-the-meaningless-micro-reactive-and-marvellous-writing-of-i-disco-elysium-i-) | 2021-07 | 2026-12-28 | high |
| [7] | Pentiment's hidden score | [GDC Vault, Game Narrative Review (type: criticism, student paper)](https://media.gdcvault.com/gdc2025/GNR/Papers/CrisseyNoah_DIGIPEN_GNR2024.pdf) | 2024 | 2026-12-28 | medium |
| [8] | Occupants and barks as consequence | [GDC Vault (type: developer talk)](https://media.gdcvault.com/gdc2026/Slides/Qiao_Dan_Designing+POIs+(Points+of+Interest)+for++%E2%80%98The+Outer+Worlds+2%E2%80%99.pdf) | 2026-03 | 2026-12-28 | high |
| [9] | This Machine, two paths | [GamesRadar+ (type: criticism, guide)](https://www.gamesradar.com/fallout-new-vegas-unique-weapons-guide/) | 2011-01 | 2026-12-28 | medium |
| [10] | Cost of consequence-driven branching | [Game Developer (type: developer talk, reported)](https://www.gamedeveloper.com/design/how-to-build-branching-narrative-when-you-don-t-have-a-big-budget-) | 2024-04 | 2026-12-28 | high |
| [11] | The Age of Decadence's thin later acts | [Game Developer (type: criticism)](https://www.gamedeveloper.com/design/the-fanatic-and-his-rpg) | 2015-11 | 2026-12-28 | medium |
| [12] | Gothic Remake review: pond, bloodflies, escorts | [PC Gamer (type: criticism)](https://www.pcgamer.com/games/rpg/gothic-1-remake-review/) | 2026-06 | 2026-12-28 | high |
| [13] | Gothic Remake review: asking, tailing | [GamesRadar+ (type: criticism)](https://www.gamesradar.com/games/rpg/gothic-1-remake-review/) | 2026-06 | 2026-12-28 | medium |
| [14] | "Where is Lester?!", swampweed | [Steam (type: player)](https://steamcommunity.com/app/1297900/discussions/0/563658656216005788/) | 2026-06 | 2026-12-28 | medium |
| [15] | Morrowind's wrong directions | [Steam Community (type: player)](https://steamcommunity.com/app/22320/discussions/0/613938575208094687/) | 2014-10 | 2026-12-28 | medium |
| [16] | A town burned after a missed hint | [Kotaku (type: criticism)](https://kotaku.com/avowed-steel-garrote-cave-fior-mes-iverno-burns-1851767974) | unknown | 2026-12-28 | medium |
| [17] | Larian's edge-case list and fallbacks | [GamesRadar (type: developer talk, Sofia Game Jam write-up)](https://www.gamesradar.com/games/rpg/baldurs-gate-3-dev-explains-in-painstaking-detail-how-and-why-players-get-to-break-the-game-the-easy-thing-would-be-to-block-players-but-we-dont-like-that-at-larian/) | 2024-07 | 2026-12-28 | high |
| [18] | New Vegas must survive killing everyone | [PC Gamer (type: developer interview)](https://www.pcgamer.com/games/fallout/fallout-new-vegas-lead-writer-loved-writing-yes-man-but-thinks-his-questline-may-have-been-a-mistake-it-lets-you-get-through-the-game-without-getting-your-hands-dirty/) | 2026-01 | 2026-12-28 | high |
| [19] | Quests silently broken by order of play | [Kotaku (type: criticism)](https://kotaku.com/phantom-blade-zero-the-kotaku-review-2000756640) | 2026-11 | 2026-12-28 | high |
| [20] | Notice boards | [Game Developer (type: criticism)](https://www.gamedeveloper.com/design/opinion-breaking-down-the-success-of-i-the-witcher-3-i-s-open-world) | 2015-05 | 2026-12-28 | medium |
| [21] | Night of the Raven's hooks | [PC Games (type: criticism)](https://www.pcgames.de/Gothic-2-Die-Nacht-des-Raben-Spiel-4363/Specials/erweiterung-retro-addon-mods-jharkendar-piranha-bytes-1451014/2/) | 2024-07 | 2026-12-28 | high |
| [22] | Starfield: overheard quests, terminals, membership | [PC Gamer (type: criticism)](https://www.pcgamer.com/like-all-bethesda-rpgs-starfield-is-a-lot-more-fun-once-you-get-off-the-main-quest/) | 2023-09 | 2026-12-28 | high |
| [23] | Bloody Baron hook and turn | [PC Gamer (type: developer interview)](https://www.pcgamer.com/how-the-witcher-3s-best-quest-was-made/) | 2015 | 2026-12-28 | high |
| [24] | Starfield's praised quests | [PC Gamer (type: criticism)](https://www.pcgamer.com/the-best-starfield-quests-from-corporate-espionage-to-alien-inspired-horror/) | 2023-09 | 2026-12-28 | high |
| [25] | KCD1 Masquerade and its blocked NPC | [RPG Site (type: criticism)](https://www.rpgsite.net/feature/6860-kingdom-come-deliverance-masquerade-quest-guide) | 2018-03 | 2026-12-28 | medium |
| [26] | Side quests that work: Mar's Box, Gothic 2's bully | [Game Developer (type: developer interview)](https://www.gamedeveloper.com/design/designing-side-quests-study-these-7-games-and-some-chris-avellone-pointers-) | 2018-02 | 2026-12-28 | high |
| [27] | The Thunderstone; alternate endings | [PC Gamer (type: criticism)](https://www.pcgamer.com/games/rpg/kingdom-come-deliverance-2s-masterful-quest-design-can-be-summed-up-by-one-wonderfully-weird-search-for-a-magic-stone/) | 2025-03 | 2026-12-28 | high |
| [28] | Avoiding a predictable trick | [PC Gamer (type: developer interview)](https://www.pcgamer.com/the-witcher-3-preview-how-to-build-an-rpg-with-36-endings/2/) | 2014-05 | 2026-12-28 | medium |
| [29] | Old Camp admission, Whistler's sword | [PC Gamer (type: criticism, guide)](https://www.pcgamer.com/games/rpg/gothic-1-remake-casting-shadows-admission-to-the-old-camp/) | 2026-06 | 2026-12-28 | medium |
| [30] | New Camp admission, Mordrag, Diego's list | [PC Gamer (type: criticism, guide)](https://www.pcgamer.com/games/rpg/gothic-1-remake-new-camp/) | 2026-06 | 2026-12-28 | high |
| [31] | Pacing of the Baron, 40-minute beats | [Kotaku (type: developer interview)](https://kotaku.com/a-witcher-3-dev-reflects-on-its-most-memorable-quest-the-bloody-baron-quest-i-made-so-many-mistakes-2000730612) | 2026-09 | 2026-12-28 | high |
| [32] | Starfield review: conclusions, temples | [PC Gamer (type: criticism)](https://www.pcgamer.com/starfield-review/) | 2023-08 | 2026-12-28 | high |
| [33] | Store arrival, not route; journal precision; testing | [PC Gamer (type: developer interview)](https://www.pcgamer.com/how-larian-revised-divinity-original-sin-2s-final-act/) | 2018-09 | 2026-12-28 | high |
| [34] | BG3 understudies and wrong lines | [PC Gamer (type: criticism, from a player's tests)](https://www.pcgamer.com/just-in-case-you-murder-everyone-baldurs-gate-3-has-back-up-npcsand-even-back-ups-for-its-back-ups/) | 2023-09 | 2026-12-28 | high |
| [35] | The journal placed on the last body | [PC Gamer (type: criticism, from a player's video)](https://www.pcgamer.com/games/baldurs-gate/baldurs-gate-3s-offscreen-secrets-include-an-asylum-for-plot-critical-npcs-and-a-magical-teleporting-death-journal-to-help-particularly-murderous-players-find-act-2/) | 2024-11 | 2026-12-28 | high |
| [36] | "Why would anyone want to pick c?" | [GamesRadar (type: developer interview, reporting a Bluesky thread)](https://www.gamesradar.com/games/fallout/rpg-legend-behind-fallout-new-vegas-does-everything-he-can-to-stop-save-scumming-but-he-wishes-hed-been-more-cynical-about-player-behavior-in-pillars-of-eternity/) | 2026-10 | 2026-12-28 | high |
| [37] | Starfield review: extreme options, ignored skills | [Kotaku (type: criticism)](https://kotaku.com/starfield-the-kotaku-review-1850883627) | 2023-09 | 2026-12-28 | high |
| [38] | Uncertain choices in BG3 | [Kotaku (type: criticism)](https://kotaku.com/baldurs-gate-3-larian-rpg-pc-steam-story-choices-dnd-1850743459) | 2023-08 | 2026-12-28 | medium |
| [39] | The evil ending at launch | [Kotaku (type: criticism)](https://kotaku.com/baldurs-gate-3-evil-ending-control-netherbrain-betray-1850813355) | 2023-09 | 2026-12-28 | high |
| [40] | The epilogue patch | [Kotaku (type: criticism)](https://kotaku.com/baldurs-gate-3-bg3-new-ending-epilogue-patch-5-1851063292) | 2023-11 | 2026-12-28 | high |
| [41] | Choices that matter without effects | [PC Gamer (type: criticism)](https://www.pcgamer.com/games/rpg/too-many-rpgs-dont-get-that-choices-that-matter-isnt-just-about-cause-and-effect-but-avowed-does/) | 2025-02 | 2026-12-28 | medium |
| [42] | Visible links, script time | [Gamepressure (type: developer interview)](https://www.gamepressure.com/editorials/interview-with-cd-projekt-reds-lead-quest-designer-pawel-sasko/zd661) | 2023-06 | 2026-12-28 | high |
| [43] | "This will be remembered" | [GamesRadar+/Edge (type: developer interview)](https://www.gamesradar.com/how-a-parchment-of-ideas-evolved-into-the-rpg-work-of-art-that-is-pentiment/) | 2023-12 | 2026-12-28 | high |
| [44] | Dropping the "will remember" message | [GamesRadar (type: developer interview)](https://www.gamesradar.com/new-tales-from-the-borderlands-keeps-the-best-and-cuts-the-worst-of-the-telltale-formula/) | 2022-09 | 2026-12-28 | medium |
| [45] | Disco Elysium's writing cost and journal | [GCORES (type: developer essay, English original with Chinese translation)](https://www.gcores.com/articles/158712) | unknown | 2026-12-28 | high |
| [46] | New Vegas triage and scale | [PCGamesN (type: developer interview / postmortem)](https://www.pcgamesn.com/fallout-new-vegas/making-of) | 2017-10 | 2026-12-28 | medium |
| [47] | 15-line target, generated contracts dropped | [Kotaku (type: developer interview)](https://kotaku.com/how-the-witcher-3s-developers-ensured-their-open-world-1735034176) | 2015-10 | 2026-12-28 | high |
| [48] | Pentiment team and method | [Game Developer (type: developer interview, reporting Bloomberg)](https://www.gamedeveloper.com/production/pentiment-director-offers-advice-to-develop-games-quicker) | 2026-03 | 2026-12-28 | high |
| [49] | Esoteric Ebb's timeline | [Wikipedia (type: criticism, tertiary; start year from the developer's Steam FAQ)](https://en.wikipedia.org/wiki/Esoteric_Ebb) | unknown | 2026-12-28 | medium |
| [50] | Esoteric Ebb's 700,000 words | [PC Gamer (type: developer interview)](https://www.pcgamer.com/games/rpg/esoteric-ebbs-creator-reckons-most-players-only-saw-half-the-game-and-thats-fine-by-him-youve-got-to-miss-stuff-in-order-to-feel-like-the-world-is-bigger/) | 2026-04 | 2026-12-28 | high |
| [51] | The Witcher 2's split act | [PC Gamer (type: developer interview)](https://www.pcgamer.com/games/rpg/cd-projekts-co-ceo-says-the-witcher-2s-momentous-midgame-choice-was-an-experiment-and-now-regards-it-as-a-waste-of-resources/) | 2025-11 | 2026-12-28 | high |
| [52] | 80 Days: unseen content as an advantage | [Game Developer (type: developer talk, reported)](https://www.gamedeveloper.com/design/narrative-and-design-insights-from-i-80-days-i-writing-lead) | 2015-03 | 2026-12-28 | high |
| [53] | Content for 0.001% of players | [GamesRadar (type: developer interview, reporting the D&D YouTube channel)](https://www.gamesradar.com/like-the-best-dandd-dms-baldurs-gate-3-devs-obsessed-over-things-that-maybe-0001-of-the-audience-will-see/) | 2023-09 | 2026-12-28 | high |
| [54] | 80 Days: few variables, slipped scope | [Game Developer (type: developer postmortem)](https://www.gamedeveloper.com/business/postmortem-inkle-s-i-80-days-i-) | 2015-10 | 2026-12-28 | high |
| [55] | Larian approaching 500 people | [PC Gamer (type: developer interview)](https://www.pcgamer.com/games/baldurs-gate/i-call-it-chaos-at-scale-for-the-first-anniversary-of-baldurs-gate-3-we-spoke-exclusively-to-swen-vincke-about-the-past-present-and-future-of-larian-studios/) | 2024-08 | 2026-12-28 | high |
| [56] | Bounties and camps in Kenshi | [GDC Vault, Game Narrative Review (type: criticism, student paper)](https://media.gdcvault.com/GDC+2022/Game+Narrative+Poster+Review/Knezek+Paper.pdf) | 2022 | 2026-12-28 | high |
| [57] | KCD1 review: areas, theft quest | [PC Gamer (type: criticism)](https://www.pcgamer.com/kingdom-come-deliverance-review/) | 2018-02 | 2026-12-28 | high |
| [58] | KCD1's 14 months of repairs | [PC Gamer (type: developer interview)](https://www.pcgamer.com/games/rpg/warhorses-new-creative-director-tells-us-why-the-secret-sauce-for-kingdom-come-deliverance-is-making-things-difficult-for-players-the-usual-answer-is-ok-lets-get-rid-of-the-friction-we-dont-work-like-that/) | 2026-05 | 2026-12-28 | high |
| [59] | Companion comments in Avowed | [Kotaku (type: criticism)](https://kotaku.com/avowed-xbox-pc-rpg-game-pass-skyrim-review-kotaku-1851761525) | 2025-02 | 2026-12-28 | high |
| [60] | Choices are outcomes, not failures | [Game Developer (type: developer interview)](https://www.gamedeveloper.com/design/from-i-the-witcher-3-i-to-i-cyberpunk-i-the-evolution-of-cd-projekt-s-quest-design) | 2019-06 | 2026-12-28 | high |
| [61] | KCD1 partial failure and timers | [Gamepressure (type: criticism)](https://www.gamepressure.com/kingdom-come-deliverance/why-did-i-fail-a-quest/z3aa01) | 2018-02 | 2026-12-28 | high |
| [62] | KCD1 review: fugitive, monastery, bugs | [Kotaku (type: criticism)](https://kotaku.com/kingdom-come-deliverance-the-kotaku-review-1823606430) | 2018-03 | 2026-12-28 | high |
| [63] | Failure in Disco Elysium | [PC Gamer (type: criticism)](https://www.pcgamer.com/why-i-love-failing-in-disco-elysium/) | 2020-01 | 2026-12-28 | high |
| [64] | Hell is Us: no objectives, hidden limits | [GamesRadar (type: criticism)](https://www.gamesradar.com/games/action/hell-is-us-review/) | 2025-09 | 2026-12-28 | high |
| [65] | The Veilguard's unannounced cut-offs | [PC Gamer (type: criticism)](https://www.pcgamer.com/games/dragon-age/veilguard-point-of-no-return-quests/) | 2024-11 | 2026-12-28 | high |
| [66] | For Whom the Bell Tolls | [GamesRadar (type: criticism)](https://www.gamesradar.com/games/rpg/getting-too-drunk-in-kingdom-come-deliverance-2-led-to-one-of-the-most-stressful-quests-ive-ever-played-in-an-rpg/) | 2025-02 | 2026-12-28 | high |
| [67] | The remake's journal, no minimap | [PC Gamer (type: developer interview, pre-release)](https://www.pcgamer.com/games/rpg/gothic-remake-is-committed-to-the-originals-immersive-open-world-you-dont-have-a-minimap-we-very-strictly-kept-that/) | 2026-04 | 2026-12-28 | high |
| [68] | Odyssey's exploration mode | [PC Gamer (type: criticism)](https://www.pcgamer.com/assassins-creed-odysseys-exploration-mode-kills-quest-markers-and-its-about-damn-time/) | 2018-10 | 2026-12-28 | high |
| [69] | KCD2 hardcore mode | [PCGamesN (type: criticism)](https://www.pcgamesn.com/kingdom-come-deliverance-2/hardcore-mode) | 2025-04 | 2026-12-28 | high |
| [70] | The beggar as a road sign | [GamesRadar+ (type: developer interview)](https://www.gamesradar.com/games/rpg/instant-gratification-in-gaming-has-become-a-problem-kingdom-come-deliverance-2-dev-says-the-rpg-is-meant-to-feel-like-a-spiritual-successor-to-oblivion-and-morrowind/) | 2025-02 | 2026-12-28 | high |
| [71] | Gothic Remake review: memory, glossary | [RPG Site (type: criticism)](https://www.rpgsite.net/review/20727-gothic-1-remake-review) | 2026-06 | 2026-12-28 | high |
| [72] | Elden Ring's NPC icons | [Kotaku (type: criticism / patch notes)](https://kotaku.com/elden-ring-update-patch-nerf-npc-fromsoftware-namcoband-1848665226) | 2022-03 | 2026-12-28 | high |
| [73] | Khorinis's distinctive places | [PC Games (type: criticism)](https://www.pcgames.de/Gothic-2-Spiel-4360/Specials/retro-rueckschau-rollenspiel-piranha-bytes-khorinis-minental-xardas-1408146/4/) | 2022-11 | 2026-12-28 | high |
| [74] | Vague NPC trails and world size | [PC Gamer (type: criticism)](https://www.pcgamer.com/elden-rings-npc-quest-markers-are-just-a-band-aid/) | 2022-03 | 2026-12-28 | high |
| [75] | Klaasje's window | [Steam Community (type: player)](https://steamcommunity.com/app/632470/discussions/0/1744512563930095409/) | 2019-12 | 2026-12-28 | medium |
| [76] | Overshooting the ruins | [Steam Community (type: player)](https://steamcommunity.com/app/22320/discussions/0/2962796621645956476/) | 2021-09 | 2026-12-28 | high |
| [77] | History of the quest compass | [Game Developer (community blog) (type: criticism)](https://www.gamedeveloper.com/business/the-history-of-the-quest-compass-its-dreadful-convenience) | 2016-04 | 2026-12-28 | medium |
| [78] | "Very few people would play it" | [PC Gamer (quoting Rock Paper Shotgun) (type: developer interview)](https://www.pcgamer.com/games/the-elder-scrolls/very-few-people-would-play-a-morrowind-style-rpg-with-no-compass-no-map-and-a-reliance-on-quest-text-says-eso-director-which-is-kind-of-sad/) | 2024-07 | 2026-12-28 | high |
| [79] | Archolos: positive Steam reviews | [Steam (type: player)](https://steamcommunity.com/app/1467450/positivereviews/?browsefilter=toprated) | unknown | 2026-12-28 | medium |
| [80] | Archolos: negative Steam reviews | [Steam (type: player)](https://steamcommunity.com/app/1467450/negativereviews/?l=english&browsefilter=toprated) | 2026 | 2026-12-28 | medium |
| [81] | Why The Witcher 3's quests work, and complaints | [Kotaku (type: criticism)](https://kotaku.com/we-talk-about-the-witcher-3s-awesome-quests-1720490972) | 2015-07 | 2026-12-28 | medium |
| [82] | Flags of Our Foul-Ups | [PC Gamer (type: developer interview, reporting Sawyer's own video)](https://www.pcgamer.com/games/fallout/a-minor-fallout-new-vegas-quest-got-its-own-ending-slide-because-the-team-was-transfixed-by-the-choice-where-you-make-the-ncrs-worst-soldiers-take-psycho/) | 2026-04 | 2026-12-28 | high |
| [83] | Humble work when weak | [PC Games (type: criticism)](https://www.pcgames.de/Gothic-2-Spiel-4360/Specials/retro-rueckschau-rollenspiel-piranha-bytes-khorinis-minental-xardas-1408146/2/) | 2022-11 | 2026-12-28 | high |
| [84] | Devil by the Well, step by step | [gamepressure (type: criticism, walkthrough)](https://www.gamepressure.com/thewitcher3/witcher-contracts-devil-by-the-well-walkt/z277d0) | 2021-12 | 2026-12-28 | high |
| [85] | Empathy for the noonwraith | [PC Gamer (type: criticism)](https://www.pcgamer.com/the-witcher-3-best-quests/) | 2020-08 | 2026-12-28 | high |
| [86] | The Witcher 3 review: preparation, over-levelling | [Kotaku (type: criticism)](https://kotaku.com/the-witcher-3-wild-hunt-the-kotaku-review-1703766283) | 2015-05 | 2026-12-28 | high |
| [87] | Witcher sense overused | [GamesRadar+ (type: developer interview)](https://www.gamesradar.com/games/rpg/cd-projekt-dev-defends-the-witcher-3s-overdone-witcher-sense-clue-mechanic-at-the-time-it-was-really-fresh-even-if-weve-kind-of-overcooked-it-by-the-end/) | 2024-07 | 2026-12-28 | high |
| [88] | One "eradicate" quest per hub | [Kotaku, quoting the AIAS Game Maker's Notebook podcast (type: developer interview)](https://kotaku.com/three-rules-the-makers-of-assassins-creed-origins-used-1828425785) | 2018-08 | 2026-12-28 | high |
| [89] | Fifty-four side quests, lost momentum | [Game Developer (community blog) (type: criticism)](https://www.gamedeveloper.com/design/open-world-rpgs-and-the-hinterlands-problem) | 2017-10 | 2026-12-28 | high |
| [90] | "We underestimated… the completionist drive" | [PC Gamer (type: developer interview)](https://www.pcgamer.com/the-making-of-dragon-age-inquisition/) | 2015-05 | 2026-12-28 | medium |
| [91] | Trainers tie rewards to people | [PC Games (type: criticism)](https://www.pcgames.de/Gothic-Spiel-4359/Specials/retro-rueckschau-history-minental-Khorinis-1536709/3/) | 2026-06 | 2026-12-28 | high |
| [92] | The miller, trainers, town reputation | [PC Gamer (type: criticism)](https://www.pcgamer.com/kingdom-come-deliverance-beginners-guide/) | 2018-02 | 2026-12-28 | high |
| [93] | Cass's two bonuses | [GamesRadar+ (type: criticism, guide)](https://www.gamesradar.com/fallout-new-vegas-companion-guide/) | 2010-10 | 2026-12-28 | medium |
| [94] | "Dragon money" | [PC Gamer (type: developer interview)](https://www.pcgamer.com/games/rpg/i-played-citizen-sleeper-2-starward-vector-and-talked-to-its-creator-about-quests-that-don-t-give-you-the-dragon-money-mass-effect-2-as-an-anti-reference-and-making-rpgs-that-aren-t-based-on-d-d/) | 2024-06 | 2026-12-28 | high |
| [95] | XP in quests, a poor hero | [GamesRadar+/Edge (type: developer interview)](https://www.gamesradar.com/witcher-3s-world-building-and-quest-design-explained-cd-projekt-red-2/) | 2015-06 | 2026-12-28 | high |
| [96] | Drova: gear on the main path | [Steam reviews (type: player)](https://steamcommunity.com/app/1585180/negativereviews/?browsefilter=toprated) | unknown | 2026-12-28 | medium |
| [97] | The inter-connected quest system | [Gamepressure (type: developer interview)](https://www.gamepressure.com/editorials/elex-interview-if-we-were-to-do-another-gothic-title-we-feel-like/z94e) | 2015-08 | 2026-12-28 | medium |
| [98] | Empty home camp from chapter 3 | [PC Games (type: criticism)](https://www.pcgames.de/Gothic-Remake-Spiel-73829/Tests/review-wertung-fazit-minental-khorinis-1539846/5/) | 2026-06 | 2026-12-28 | high |
| [99] | Risen's faction choice fades | [PC Games (type: criticism)](https://www.pcgames.de/Risen-Spiel-30275/Tests/Risen-Review-696003/) | 2009-10 | 2026-12-28 | high |
| [100] | Risen 3's faction choice | [GameBanshee (type: criticism)](https://www.gamebanshee.com/reviews/114248-risen-3-titan-lords-review/page-2.html) | unknown | 2026-12-28 | high |
| [101] | Fallout 4's factions after the story | [Game Developer (type: criticism, contributor article)](https://www.gamedeveloper.com/design/what-makes-fallout-new-vegas-factions-feel-more-alive-then-fallout-4-s-) | unknown | 2026-12-28 | medium |
| [102] | 80% of Gothic 1 in four months | [PC Games (type: criticism, with developer testimony)](https://www.pcgames.de/Gothic-Spiel-4359/Specials/retro-rueckschau-history-minental-Khorinis-1536709/5/) | 2026-06 | 2026-12-28 | high |
| [103] | Warning quests and pardon | [Steam Community (type: player)](https://steamcommunity.com/app/22380/discussions/0/3953658554139584145/) | 2023-11 | 2026-12-28 | medium |
| [104] | Factions whose members disagree | [PC Gamer (type: developer interview, reporting The Examined Game podcast)](https://www.pcgamer.com/games/fallout/fallout-new-vegas-director-josh-sawyer-says-the-ncr-and-caesars-legion-feel-so-real-because-their-members-disagree-and-challenge-each-other-you-have-to-wrestle-with-the-fact-that-it-contains-multitudes/) | 2026-06 | 2026-12-28 | high |
| [105] | Reputation per settlement | [gamepressure (type: criticism, guide)](https://www.gamepressure.com/kingdom-come-deliverance/world-exploration-npcs/z7a886) | 2022-10 | 2026-12-28 | high |
| [106] | Remake Steam rating | [Automaton (type: criticism, news)](https://automaton-media.com/articles/newsjp/20260609-448488/) | 2026-06 | 2026-12-28 | high |
| [107] | Archolos's Steam score | [Gamepressure (type: news)](https://www.gamepressure.com/games/the-chronicles-of-myrtana-archolos/ze61a6) | 2021-12 | 2026-12-28 | high |
| [108] | Archolos's forced ending | [Steam (type: player)](https://steamcommunity.com/app/1467450/discussions/0/600775554275230896/) | 2025-04 | 2026-12-28 | medium |
| [109] | The Fifth Commandment | [GamesRadar+ (type: criticism)](https://www.gamesradar.com/games/rpg/kingdom-come-deliverance-2s-best-side-quest-transformed-the-rpg-into-medieval-la-noire-and-now-i-wish-henry-could-keep-on-solving-crimes/) | 2025-09 | 2026-12-28 | high |
| [110] | KCD2 player review | [Steam review (type: player)](https://steamcommunity.com/id/soulmyr/recommended/1771300/) | 2025-02 | 2026-12-28 | medium |
| [111] | New Vegas launch reviews | [Game Developer (type: criticism, review round-up)](https://www.gamedeveloper.com/pc/critical-reception-bethesda-s-i-fallout-new-vegas-i-) | 2010-10 | 2026-12-28 | high |
| [112] | New Vegas entry gate complaint | [Steam Community (type: player)](https://steamcommunity.com/app/22380/discussions/0/3282573272835980567/) | unknown | 2026-12-28 | medium |
| [113] | Disco Elysium review: little consequence | [RPG Site (type: criticism)](https://www.rpgsite.net/review/9157-disco-elysium-review) | 2019-11 | 2026-12-28 | high |
| [114] | Disco Elysium review: last act | [Kotaku (type: criticism)](https://kotaku.com/disco-elysium-the-kotaku-review-1839723176) | 2019-11 | 2026-12-28 | high |
| [115] | Act 3 and missing reactions | [GamesRadar (type: developer statement, reporting a Larian blog post)](https://www.gamesradar.com/baldurs-gate-3-devs-address-act-3-criticism-including-cut-content-and-performance-and-promise-a-better-ending-for-karlach/) | 2023-08 | 2026-12-28 | high |
| [116] | Starfield's missing finale | [PC Gamer (type: developer talk (GDC 2024, reported))](https://www.pcgamer.com/games/rpg/starfields-lead-quest-designer-had-absolutely-no-time-and-had-to-hit-the-panic-button-so-the-game-would-have-a-satisfying-final-quest/) | 2024-03 | 2026-12-28 | high |
| [117] | Skill checks in the first area | [GamesRadar (type: developer interview, reporting Sawyer's own video)](https://www.gamesradar.com/games/fallout/fallout-new-vegas-director-josh-sawyer-explains-why-the-rpgs-opening-is-a-perfect-example-of-respecting-the-players-skill-choices/) | 2024-08 | 2026-12-28 | high |
| [118] | Counting checks per skill | [PC Gamer (type: developer interview, reporting the Human Can Opener podcast)](https://www.pcgamer.com/games/fallout/fallout-new-vegas-director-josh-sawyer-says-obsidian-has-karma-police-who-go-through-the-game-making-sure-every-skill-gets-enough-cool-stuff-to-do-were-not-gonna-leave-you-out-to-dry/) | 2026-06 | 2026-12-28 | high |
| [119] | Gothic's language analysis (excerpt only) | [GameStar (type: criticism)](https://www.gamestar.de/artikel/gothic-dialoge-open-world-sprachanalyse,3365886.html) | unknown | 2026-12-28 | low |
| [120] | Errands as a chore; timed quests skipped | [Kotaku (type: criticism)](https://kotaku.com/prey-the-kotaku-review-1795167006) | 2017-05 | 2026-12-28 | medium |

## Staleness map

Per the brief, design lessons are dated but do not expire. Only claims about games still being patched need a re-check (six-month window, computed with `recon_kit.py staleness`).

| Claim | Class | Published | Re-check |
|---|---|---|---|
| Gothic 1 Remake: no option to ask NPCs, tailing quest [13] | live game | 2026-06 | 2026-12-01, already due |
| Gothic 1 Remake: 83% positive on Steam [106] | live game | 2026-06 | 2026-12-01, already due |

**Earliest re-check:** now. Look at the remake's later patch notes for changes to quest directions. The round 1 search found bug fixes, but no rewritten directions, in the notes for 1.0.4. The other Gothic 1 Remake review claims (section 3) age the same way.
