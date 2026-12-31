# Quest directions: rules and audit

> **Status: in the game since 2026-12-28** (`spec-quest-directions`). The rules apply to every new quest. The dialogue and glossary
> texts below are not done yet. Place names
> come from [camp-districts.md](camp-districts.md). People have the names of [naming-rules.md](../../naming-rules.md), already in the game.

## Where the text has to be

The Journal page shows the entries reached so far, plus the description of **the next open step**. It never shows the quest's own description. So:

- a quest **with steps** gives the direction in the **step description**;
- a quest **with no steps** gives it in the **start entry**. Today that is the arena quests, *A Place in the Company*, *Ink, Not Chalk*, *Five a Boat*,
  *Something for the Shakes* and *Strange Note*.

## Rules

1. **Who or what + place + something to see + how to get there from a known point.**
2. **Known points:** the stage on the square, the arrival gate, the inner gate, the canteen, the warehouse ramp, the fort. Nothing else counts as known.
3. **"By the fire" is never enough.** Name the district and what stands at that fire.
4. **If the person moves, give the hours** and both places.
5. **What the player must find out stays hidden,** but the text says where to start.
6. The hero's voice, two or three short sentences. The giver says the same direction once in dialogue.

Four more rules (7 to 10) were added after this audit, on 2026-12-28: see `docs/World/Quests/QUEST_SPEC_TEMPLATE.md` → *Directions*. The texts below were
written before them.

## Audit: 34 quests, 26 to rewrite

**Fine as they are (8):** Shut the Door, Rats on the Shore, The Snare Line, Left in the Meadow, One Calf Short, Before the Count, Counted Once More, and What Was Sent
Ahead (vague on purpose; since 2026-12-31 it is *Unloaded at the Docks*, with a direction to the docks).

### The texts

The whole new text of each field, by quest id. `start` is the start entry, `step N` the description of the N-th step, `step N part M` a journal entry, `note N` a note. Fields not
listed stay as they are.

| Quest | Field | Text |
|---|---|---|
| PairOfCrutches | step 1 | Take the crutches to Walter. From six in the morning to ten at night he sits on a log by the fire in the Wretches' Corner: just inside the arrival gate, on the left. A crooked pole with pale rags stands over it. |
| PairOfCrutches | note 1 | Walter has been taken up to the fort. Pascal still sits by the fire in the Wretches' Corner. |
| TheSweepings | start | Gerrit gave me a sack of grain that Tellier wanted thrown away. It's for the men in the Wretches' Corner. |
| TheSweepings | step 1 | Take the sack to Walter, and he'll share it out. From six in the morning to ten at night he sits on a log by the fire in the Wretches' Corner: just inside the arrival gate, on the left. A crooked pole with pale rags stands over it. |
| TheSweepings | note 1 | Walter has been taken up to the fort. Pascal still sits by the fire in the Wretches' Corner. |
| WhatHarlTook | step 1 | Get Walter's purse back from Zoller. From nine to midnight he fishes alone on the lake: out by the quarry gate, along the road, over the stream, then down beside the water. He has a small fire there. |
| WhatHarlTook | step 2 | Give Walter his purse. From six in the morning to ten at night he sits on a log by the fire in the Wretches' Corner: just inside the arrival gate, on the left. A crooked pole with pale rags stands over it. |
| SnoringGuard | step 1 | Get the guard out of the bunkhouse in the East Court: from the square, through the gap in the log wall, under the cartwheel. It's the first building on the right. The guard is there from nine in the evening until six. |
| SnoringGuard | step 2 | Tell Ansel about the guard. By day he splits firewood in the East Court, by the bunkhouse. |
| BetterWorkBetterFood | step 1 | Ask two people about the men who went up to the fort. Stefan works at the quarry by day, and stands at the fire in the Wretches' Corner from nine to eleven in the evening. Marten's shop is in the timber yard: through the inner gate, then right, by the wood gate. He's there from six in the morning to seven in the evening, except at noon. The doctor is in the sick house at the back of that yard, the one with a white cloth on the porch. |
| BetterWorkBetterFood | step 2 | Find the list of names. The Company keeps it in the staff house, in the garrison: down the fort road, through the gate under the bell tower. It's the house with the barred pay hatch. I can sneak in, or earn a place with the Company and ask Brossard for work in there. |
| BetterWorkBetterFood | step 3 | The list says the men are taken in under the keep. Look at the archway in the rock under the fort, across the road from the garrison. A guard stands there day and night. |
| WardensErrand | start | I've just arrived. I should report to Warden Brossard for work. By day he's on the square, by the inner gate. |
| WardensErrand | step 1 | Ask Brossard for work. From six in the morning to nine at night he stands on the square, by the inner gate. |
| WardensErrand | step 2 | Hand each manager their notice in person. Krantz, at the quarry: through the inner gate, left, out by the quarry gate and up the road. Ulrich, at the wood camp: through the inner gate, right, out by the wood gate and west. Tellier, at the farm: down the fort road and through the fields gate. Esteban, at the hunting camp: out by the wilderness gate near the lake, over the bridge and north. |
| WardensErrand | step 3 | Tell Brossard the notices are delivered. From six in the morning to nine at night he stands on the square, by the inner gate. |
| CompanyAudience | start | Brossard offered me a place as a Company runner. If I take it, I can't work for any gang in this camp. The offer stands, unless I join one of the gangs first. By day he's on the square, by the inner gate. |
| ArenaEbb | start | I paid Florian ten to fight Nando in the pit. It's by the lake, at the east end of the camp, past Pitside. Fists only: no armor, no weapon. Between seven and eleven at night I talk to Nando in the ring and we fight. If I lose, or if eleven comes before we fight, I have to pay Florian again. |
| ArenaGorm | start | I paid Florian twenty to fight Gregor, the quarryman. They say his blows go straight through a guard, so I'd better not stand there and block. Same rules: fists only, in the pit by the lake, past Pitside, between seven and eleven at night. If I lose, or if eleven comes before we fight, I have to pay Florian again. |
| ArenaJean | start | I paid Florian thirty to fight Jean. He waits behind his guard and lets the other man tire himself out. I'll have to break that guard to beat him. We fight in the pit by the lake, past Pitside, between seven and eleven at night. If I lose, or if eleven comes before we fight, I have to pay Florian again. |
| ArenaCassius | start | I paid Florian fifty to fight Cesare, the Kingpin's champion. They say he kicks, he takes a potion when he's hurt, and he's on you the moment you step back. If I back off, I lose. We fight in the pit by the lake, past Pitside, between seven and eleven at night. If I lose, or if eleven comes before we fight, I have to pay Florian again. |
| GatePayment | start | Rocco gave me ten coin for Emil Maurer. After dark, not in the yard. Emil stands at the wilderness gate from nine in the evening until six. It's at the lake end of the camp, beside the gang house. |
| HiddenStash | start | Fabien is hungry. Bread or an apple would do. He sits by the fire in the Washing Yard, the one with the iron kettle, beside the warehouse ramp. He sleeps from ten at night until six. |
| HiddenStash | step 1 | Find Fabien something to eat. Aldo sells bread at the canteen, the slate roof beside the stage. |
| HiddenStash | step 1 part 1 | Fabien told me about Rocco's chest. It's in the gang house, the big lodge on the lake shore, next to the wilderness gate. From six in the evening until six in the morning Rocco is at the gang's fire in Pitside. |
| CrewLedger | start | Rocco offered to write my name in his ledger, in ink. That means joining the gang, and Brossard would never take me into the Company. By day Rocco stands in front of the gang house on the lake shore, and from six in the evening he's at the gang's fire in Pitside. |
| CompanyPaper | step 1 | Basile keeps the Company's blank paper in his desk in the tally room: up the long ramp beside the Washing Yard to the warehouse, then the small room on the right. He goes out to watch the barge at ten and at four, an hour each time, and at night he sleeps like a drunk. |
| CompanyPaper | step 1 part 1 | I have the paper from Basile's desk: a handful of blank bills, the Company's mark at the top. Now to put them in Rocco's hands. By day he stands in front of the gang house on the lake shore, and from six in the evening he's at the gang's fire in Pitside. |
| ManagersBottle | start | Basile Perrin, the warehouse clerk, wants a beer from the canteen to steady his hands. Quietly. Aldo sells it. Basile's desk is in the tally room: up the long ramp beside the Washing Yard to the warehouse, then the small room on the right. He's there from six in the morning to nine at night, except for an hour at ten and at four. |
| WarehouseCellar | step 1 | Talk to Basile Perrin about the missing goods. By day he's at his desk in the tally room: up the long ramp beside the Washing Yard to the warehouse, then the small room on the right. At ten and at four he's at the top of the river ramp instead, an hour each time. |
| WarehouseCellar | step 2 | Look around the warehouse cellar. Its door is under the warehouse, on the river side. Basile lends the key to people he trusts. Without it, I'd have to pick the lock or find another key. |
| SmugglersTunnel | step 1 | Find out how the gang gets its goods out of the camp. The Company's cargo leaves from the warehouse, so start with its cellar. The door is under the warehouse, on the river side. |
| OneThatFloatedOff | step 1 | Swim out to Jordi's crate. From the end of the pier behind the warehouse, it's downstream, to the left, stuck on the rocks near the far bank. |
| OneThatFloatedOff | step 2 | Bring the crate back to Jordi. By day he works along the river, between the warehouse and the fishery. From seven to ten in the evening he's at The Short Measure, the tavern on the fort road. |
| OtherEndOfTheSaw | step 1 | Tell Sylvain when I'm ready to saw. He's in the timber yard: through the inner gate, then right, by the wood gate. He starts between seven in the morning and three. |
| SealedPassage | step 1 | The crack is in the quarry's south face, shut behind a Company door. I could pick its lock, or take the key from Krantz's hut, the shed standing alone on the quarry floor. Or I could brave the old goat track: it starts at a pile of stones in the forest, east of the quarry. |
| SealedPassage | step 2 | Search the new cut and the old stones beyond it for Luc. If he left anything behind, bring it back to Stefan. |
| SealedPassage | step 3 | Tell Stefan what became of Luc. He works at the quarry from six in the morning to nine at night, then stands at the fire in the Wretches' Corner until eleven. |
| TitheBarnShortfall | step 1 | Tellier wants me to ask Pim and Gerrit, who work next to the barn every day, and Vogel, the guard on the fields gate. The barn is the longest roof on the farm, past Tellier's house. By day Vogel stands just outside the gate. |
| TitheBarnShortfall | step 2 | Aldo the cook hears what sells in the camp after dark. He might know where Tellier's grain goes. By day he stands outside the canteen, the slate roof beside the stage. |
| StrangeNote | start | I took a note from a chest in the canteen store. Aldo wants to see whoever reads it. By day he stands outside the canteen, the slate roof beside the stage. |
| WorkersRation | step 1 | Ask Tonio for my daily ration and eat a bowl of the Worker's Soup. He serves in the canteen, the slate roof beside the stage, from seven in the morning to nine at night. |
| WorkersRation | step 2 | Tell Tonio I ate the soup. He's at the canteen counter from seven in the morning to nine at night. |
| WorkersSandwich | step 1 | Ask Tonio for his sandwich recipe, then read it. He's at the canteen, the slate roof beside the stage, from seven in the morning to nine at night. |
| WorkersSandwich | step 2 | Get bread, onion and salt pork (Tonio sells all three), then cook them. The cauldron under the canteen's porch will do. |
| WorkersSandwich | step 3 | Tell Tonio I cooked his sandwich. He's at the canteen counter from seven in the morning to nine at night. |
| CooksExperiment | step 1 | At a fire, put ingredients together in the Experiment tab until something new comes out. The cauldron under the canteen's porch will do. Tonio's hint: onion and pork, with something from the woods. |
| CooksExperiment | step 2 | Tell Tonio I found a new dish. He's at the canteen counter from seven in the morning to nine at night. |

### What the scene check changed

Routes, hours and views were checked in StartingTown on 2026-12-27. The first proposal, written from coordinates, was wrong or unclear here:

- **East Court:** another building there is called the long hut, so the bunkhouse is now "the first building on the right".
- **Jordi** works along the river between the warehouse and the fishery, not on the quay.
- **Hunting camp:** the road starts at the wilderness gate, and the ruins are off to its right, so they are no landmark for it.
- **Krantz's hut** is 14 m from the sledge. It is the only shed on the quarry floor.
- **Goat track:** it starts at a pile of stones in the forest, east of the quarry.
- **Fishing spot:** it is on the far side of the stream, and Zoller's fire burns while he is there.
- **The gang house and the gang's fire** are 40 m apart, so "two minutes away" is gone.
- **The cellar's side room** is what the player has to find: the text gives only the cellar's door.
- **Walter** can be gone (*Lighter Work*). Only then does Pascal take the grain or the crutches: the steps name Walter, and the note
  that says he was taken sends the player to Pascal, with the place.

## Texts outside the quests

- **Dialogue:** 35 lines send the player somewhere. The ones to change say "by the fire", "the Corner", "the gang's tent" or "down there" with nothing else
  (Marten, Gerrit, Hobb, Aldo). Hobb's are recorded.
- **Glossary:** *Walter*, *Pascal*, *Ansel*, *Night guard*, *Wretches' perch*. New place entries (the five districts and *My hut* are done): canteen, The Short Measure, garrison, timber yard, sick house, Company store.
- **Quest template and commands:** `QUEST_SPEC_TEMPLATE.md`, `/quests:design` and `/quests:audit` have the rules above, so new quests follow them (done).
