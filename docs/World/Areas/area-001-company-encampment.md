# Area 001 — Company Encampment

> id: area-001
> type: area
> name: Company Encampment
> status: draft
> region: Frontier (remote, sealed by mountain ranges)
> npcs: npc-001, npc-002, npc-003, npc-004, npc-005, npc-006, npc-007, npc-008, npc-029, npc-030
> quests: quest-001, quest-002
> events: event-001, event-002, event-003
> factions: faction-001, faction-002, faction-003
> brainstorm-source: `_bmad-output/brainstorming-area-1-company-encampment-2026-04-30.md`

---

## Overview

> **In Unity (2026-11-07):** graybox in `StartingTown.unity`; zone map in `Assets/_Game/Scenes/CLAUDE.md`. The 1000 m valley terrain, river, lake, roads, forest and the camp's palisade ring are in, along with the quarry cliffs, the sealed Ruins 2 ring, the cleft blocker and the camp-side sites: fort wall and tower, docks, bridge rails, the Fight Pit and the hunter's fire. The remote sites are grayboxed too: the ridge ruins, quarry and Ruins 2 dressing, wood camp, hunting camp and tutorial cave, with the spiders at the cave and the bandit patrol near (−110, 30). Art replaces these one root at a time. The camp interior is grayboxed too: a tall inner palisade with one guarded gate, work-gang tents, latrine, the Timberworks by the wood opening, with Rainer's forge and the Company store, the Stoneworks by the quarry opening, and a dock warehouse built into the north palisade. The dock compound has its guard post, tally shed, lockup, smokehouse and net racks. The lake side stands open behind a broken shore rail, with the sunken Fight Pit and the gang house and its dock. The Company house stays on the south outcrop, with the garrison quarter under its ramp. The worker half has its tent camp: Wretches' Corner, the Player's Zone and the Mafia Zone, with the camp square and its sight lanes (2026-11-08).

> **Layout planning (2026-11-04):** [zone planner](https://claude.ai/artifact/FLxhSZ4NDN1EtunT4bukyv) (source in `area-001/planner.html`). The approved valley geography and camp interior are in `area-001/layout.json`.
>
> **Spatial design (2026-12-07):** landmarks, vista points, sightlines, verticality layers and loops, measured on the terrain, are in `area-001/spatial-design.md` (data `area-001/spatial.json`, checks `Tools/World/area_views.py`).
>
> **Valley and the Halt (2026-12-26):** the valley was reshaped (spurs, ridges, a rising floor, terraces with trails and clearings round the quarry), and the Free Workers' hidden camp, the Halt, stands as massing in the southern mountain wall past the dark glade. Numbers: `area-001/valley.json` and `wilds.json`; what each place shows: `area-001/spatial-design.md`.
>
> **Art decisions:** the Company house becomes an old stone fort with a tower on the outcrop, repaired with timber. Its walls now follow the whole plateau rim: stone facing the camp and the ramp, timber palisade on the back. The interior is still to be designed. The quarry passage stays a hidden crack that a worker sealed with rubble and planks, not a visible door. Reference images: `Assets/_Game/Art/Artworks/Starting area/`, with the camp under `Camp/` and the docks under `Camp/Docks/`. The new north-west arrival gate replaces the Civilization gate. A timber palisade rings the camp, with an opening wherever a road crosses, except on the lake side, which stands open. The Company emblem is still open.

The Company Encampment is the player's arrival point and prologue zone. It is a remote frontier labor camp run by the Company — grim, barely maintained, and governed by debt bondage. The player arrives deceived and stripped of possessions, and must accumulate power, allies, and agency through any means available before choosing a path out.

This area serves as the game's tutorial, first demo, and prologue. It ends with a player-authored ending event that closes the prologue and opens the next region.

---

## Layout

### Natural Features
- Built along a **riverbank** — the docks and the fishery are the Company's; fishing itself is legal for anyone for now (decided 2026-12-23)
- **Company house** sits on elevated ground above the river, physically looming over the worker area
- **Wilderness** surrounds the camp on all other sides — dense, frontier, where workers labor by day
- **Quarry road wilds** (south of the quarry road, graybox 2026-12-09): a scarp with the Tooth crag on top (vista
  V6) and the spider cave in its face. A stream runs out of the cave, walkable ankle to knee deep, down to the lake;
  the quarry road crosses it by a ford with a plank footbridge beside it. The stream carved the cave's lower part
  (tunnel, chamber, spring pool); above the chamber an older passage cut by the ancient civilization leads up a
  ramp to an exit at the Tooth's foot, so the cave is a way through to the scarp top. Spec:
  `spec-area-1-design-cave-stream`; layout in `area-001/spatial-design.md` and `Scenes/STARTING_TOWN.md`.

### Structures
- **Company House** — the fort on the outcrop. Officers' quarters and warden's office. More maintained than the rest. Brossard stays here, out of the player's reach early on.
- **Storage Hut** — company-controlled warehouse, built into the north palisade above the docks. Its door faces the camp and its river door leads to the deck. Accessible via warden task (hauling goods).
- **Stoneworks** — the yard inside the quarry opening, on the Company side of the inner gate. It is the only part of that side workers cross every day. Stone comes in through the opening, is weighed and cut here, then goes up the hoists to the fort repairs or on through the inner gate to the warehouse.
  - **Stone mason's lodge** — half-finished stone building made from quarry offcuts, with an open cutting bay. It replaces the old shared workshop.
  - **Masons' row** — five huts against the inner palisade for skilled masons. Better than tents, worse than guards. They sleep behind the gate at night, so they can carry things the tent workers can't.
  - **Tool store** — tools are counted out through a hatch and back in.
  - **Tally post** — guard hut, tally board and wash trough beside the opening. A natural spot for the racket guard's exit tax.
  - **Sledge track and weighing beam** — ruts lead from the quarry road round the lodge to the foot crane. The beam shows how stone is counted.
  - **Fort hoists** — one timber crane at the foot of the Company cliff and one on the outcrop, roped to the rim. Scenery for now, with space kept for a later route up.
  - **Ox pen** — against the south-east wall. The oxen have a better roof than the workers.
  - **Rubble tip** — waste stone outside the east wall, north of the quarry road.
- **River's way out** — north, through a gap in the mountain wall. A landslide closed it in the last storm: no barge comes or goes, and the docks are on hold until it is cleared. (`spec-area-1-design-north-arm`)
- **Docks** — company-maintained fishing docks on the river. Off-limits at night officially. They stand inside the Company compound, so they are reached through the warehouse, the compound gate on the delivery road, or the bridge path's dock gate. Both gates stand open in the blockout and will be restricted.
- **Company compound** — the north bank, closed on the west by a fence and on the north by the river. A staging yard with a cart shed, smokehouse, net racks and a gutting table stands by the delivery road.
- **Dock guard post** — a small enterable guard house in the palisade corner by the compound gate, with a lockup cage, a tally shed where goods are counted, and an alarm bell. It watches the gate and the delivery road, and with fishing moved away, workers have no reason to be at the docks at night.
- **Company Road** — the one clean surface in the camp: 5 m of cobbles from the warehouse through the tents and the inner gate to the fort's foot entrance, past the mud the workers walk in.
- **Timberworks** — the yard inside the wood opening, on the Company side of the inner gate, doing for wood what the Stoneworks does for stone. A lane runs from the wood road to the fort road.
  - **Timber yard** — logs come in by the wood gate and roll down two skids onto a raised saw stage under the bank, with the lower sawyer working beneath it. Two sawyers hew beams in the yard. The charcoal burns in the Black Firs, not here.
  - **Drying shed** — an open-sided roof over plank stacks. Wood dries here before use.
  - **Carpenters' shop** — a closed tool room and a bay open to the wood road, turning out beams, cart wheels, crutches and coffins.
  - **Sick house** — when the Company's barber-surgeon left to run the gang, the post stood empty and the carpenter, who had the saws and the bench, set the bones. The Company has now sent a doctor, Lambert Sorel (npc-030), a newcomer who never met the old one: a porch, a ward of four cots, and a treatment room only he may enter. The carpenter still makes the crutches and the coffins.
  - **Dead-house** — a lean-to in the pocket behind it, with coffins and numbered stakes that carry no names.
  - **Forge** — Rainer's bigger forge on the lane, stone-backed and open to it, with a small room for him. It replaces the open-air anvil in the yard.
- **Company store** — the building of the storekeeper, Donato Conti (a provisional name), at the lane's east end, by the commute. He serves behind his counter by day and sleeps in the back room.
- **Garrison quarter** — the ground under the fort ramp, south of the Timberworks. A closed quarter: the backs of its buildings and short log walls shut it in. A gate tower with the alarm bell stands over the main gate on the fort road; a second gate opens on the north alley, and the tavern's guards' corner has a door to the yard. The yard is for the Company's members only. It is built to guard the ramp gate. Its armoury and the tavern's ration store are later theft targets for the worker path; the docks and warehouse hold the early ones, and the fort comes last.
  - **Barracks** — rank-and-file guards, along the palisade. The stone end nearest the ramp gate is the locked armoury.
  - **Company staff house** — shared lodging for lower employees: the Debt Manager, the steward under Brossard and other low-ranking staff. The false ledgers are in its ledger room. Workers deal with the Debt Manager at a pay hatch on the road side, behind a queue rail, and never go inside.
  - **The Short Measure** — the camp's tavern: the old alehouse and a taller hall joined into one two-storey house. A common room open to everyone, with a gallery and three guest rooms and a dormitory for travellers; a guards' corner for the Company's men, with a door to the garrison's yard; behind, a kitchen on the back alley, the ration store and a beer cellar. Workers eat at the canteen on their own side. Gaspard Bonnet (npc-029) keeps the house.
  - **Drill yard** — pells, a guards' well and straw butts with the bank behind them. The guards' mess and an arms bench stand by the fire.
  - **Workers' graves** — on the low bank, with numbers on stakes and no names (not in the scene today: left out of the garrison's art pass).
  - **Reserved ground** — plots are kept for kennels and a barber-surgeon.
- **Company farm** — the plain behind the fort hill, outside the palisade. It feeds the camp and the oxen. A field gang from the tents goes out each morning through the inner gate and the fields gate, the western of the twin gates at the foot of the fort ramp, under the fort's eye.
  - **Farm manager's house** — the Company reeve's house beside the track, just outside the palisade by the fields gate, with a kitchen garden behind it.
  - **Tithe barn** — the camp's main grain store, locked. It is the target for the worker path's "secure food reserves" preparation quest. The tavern's ration store holds only the guards' ration.
  - **Threshing floor, ox mill** — grain is threshed under an open roof, then ground by an ox walking the sweep of a round mill shed.
  - **Ox byre and paddock** — the farm's oxen turn the mill and are bred here, with cows and calves in the paddock. The Stoneworks pen keeps the team that hauls stone. Haystacks, a dung heap, the well and the gang's tally post fill the yard.
  - **Fields** — wheat (bread for the fort), barley (ale for The Short Measure and the workers' gruel), oats and a hay meadow (fodder), and the kitchen garden (the canteen). Low wattle fences keep the animals out.
- **Latrine** — trench behind Wretches' Corner.
- **Gang house** — a small timber house on the lake shore near the wilderness opening, with its own short dock behind it. The camp's top gang members are "allowed" a real roof, and it overlooks the night path and the bridge. npc-003 lives here.

### Fences
- **Outer fence** — tall timber palisade around the camp, with openings where roads cross. West of the fort it stands on top of the bank above the garrison quarter. The fort hill closes it on the south: the palisade runs up onto the hill and round its back, and the fort's stone walls take over on the camp side. An 8 m collapsed stretch on the north side keeps the hunter's fire in view from the tents; it can't be walked through. On the east side the palisade runs from the inner fence's end towards the lake and stops short of the shore, so it marks a line more than it closes one.
- **Fort entrances** — a narrow foot entrance through the ruin pillars above the Company Road, and a wide cart gate on the south-west of the plateau.
- **Fort ramp** — a railed 5 m cart ramp from the fort gate (the eastern of the twin ramp gates) up to the cart gate. It runs outside the palisade, under the fort's west wall, so anyone climbing it is exposed; the cart gate is the real defence.
- **Shore rail** — knee-high broken rail with gaps along the lake side. Workers can reach the water. The Company marks the line but doesn't defend it.
- **Inner fence** — tall palisade with one guarded gate, separating the worker area from the company area. The real social divide: everyone walks through it each morning.

### Camp Center
- A cleared square at about (1.5, 25), where the arrival path meets the Company Road, between the canteen and Washing Yard.
- **Punishment post** (stocks / pillory) on a 1.2 m stage with steps facing the inner gate. Used for punishments and warden announcements.
- **Sight lanes:** three 6 m strips with no tents run from the post to the arrival gate, the wilderness opening and the inner gate, so the post is seen from both entrances and the Company gate. The arrival walk follows the arrival lane: the Company keeps its own lines of view open.
- Company flags on poles round the square, on the inner gate and on the warehouse, turned so some always face the viewer.
- Workers do not gather here voluntarily: the daily path skirts the square.
- **Arrival walk (event-001):** arrival gate, down the lane to the square (the beating), then on to the player's hut in Washing Yard, where Hobb briefs them.

### Tent Camp Zones (Worker Area)

The five districts, with the Warren and East Court, their marks and what tells them apart: `area-001/camp-districts.md`.
| Zone | Description |
|------|-------------|
| Washing Yard (working name: Player's Zone) | The middle, round the Company Road. Neutral. Worn but not destitute: standard tents with crates. The player's tent is at (10, 40), with the tent mate's tent next door, the tool repair trunk between them, and the campfire and card game in front. The tent's back opening faces the hunter's fire, which shows through the broken palisade. A second group of tents shares a fire between the square and the inner fence. |
| Wretches' Corner | The north-west, between the arrival lane and the latrine. Poorest workers: low lean-tos with bedrolls round one shared fire pit. Social bottom of the camp. |
| Pitside (working name: Mafia Zone) | The east, past a drainage ditch with plank crossings, in line with the dock spur (x 24.5). Workers with leverage or muscle: wall tents on plank platforms with awnings, round the gang's fire. The black market is its gang-run tent at the north end, on the night path towards the gang house. Stash owner's territory, run from the gang house. |
| Fight Pit | About (52.5, 24), by the lake: a round sunken floor inside a raised earth bank, with a gap to the north. A placeholder until the detailed pit is designed: mostly out of sight from the fort, but no secret. Runs at dusk, after work hours. See **The Company's Tolerance**. |
| Lakeside | The open ground between the tents and the shore. No tents for now; the evening crowd, the gang and the fishing pass through it. |

### Exits
| Exit | Direction | Status | Notes |
|------|-----------|--------|-------|
| Civilization Road | Back toward towns / Company camps | Gated | Guarded post at the new north-west gate. The gate stands open, but the war has closed the pass at the valley's west end, just after the player's batch came in (decided 2026-12-29; before, the Company sold the passage to anyone who could pay). Only what is approved gets through, such as the resource convoys. A guarded Company / Kingdom outpost holds it. |
| Mountain paths | Over the mountains | To design | No roads: a way that is hard to find, dangerous creatures and foes, jumps. Only for a man on foot, with no cargo, cart or beast (2026-12-29). |
| Wilderness Path | Into the unknown | Open | Curves behind a hill, disappears from sight. Reads as danger, then as freedom. |

---

## Atmosphere

**By day:** Grim and functional. Workers move in silence. Guards visible at the posts that matter. Company flags everywhere. The elevated company house watches over everything. Ruins visible on a distant hillside.

**At dusk:** Work stops and the pit fills. The workers shout, drink and bet on the fights, with off-duty guards among them.

**By night:** The camp breathes. Fewer guards, some asleep. Men fish on the far side of the lake. Across the river — a warm light in the treeline. The independent hunter's fire.

**Tone:** Oppressive but not hopeless. The injustice is immediate and personal. Freedom is visible — literally — across the river.

**Population:** Men only. No women or girls live in the Company encampment, workers and guards alike. Anyone's family lives back in the kingdom, and money for them goes home with the barges. NPC backstories and dialogue must not put a wife, daughter or mother in the camp.

### A Thin Hold

*(Decided 2026-12-23.)*

The camp is crowded and chaotic, with a lot going on at once, and the Company tries to keep order around it. Its hold
looks stronger than it is.

- **Guards are understaffed.** There are not enough of them for everything that happens in the camp.
- **There is a lot of slack in the ranks.** Drink, stupidity and corruption are common among the guards and the other
  Company men above the workers. Skilled Company staff is scarce.
- **Workers are plenty and disposable.** New faces came every week, until the succession war closed the pass, just after the player's
  batch (2026-12-29). The guards and the Company stay greedy and keep their old habits even then. One man who disappears is not really investigated,
  he is replaced (`docs/World/Quests/WolvesAtTheFarm.md`: Klaas).
- **The gang gets some leeway**, the fight pit for example, as long as it does not interfere with Company business. The
  smuggling through the dock warehouse does (`docs/World/Quests/SmugglersTunnel.md`), so there the Company acts.
- **Deep networks live in the gaps:** the black market, and a rebel network (*Factions* in
  `_bmad-output/narrative-design.md`). The rebels are one faction: a base hidden in the wild and a cell in the camp. The
  gang does not care about them.
- **What the Company knows about the rebels** *(2026-12-24, to be designed further)*. Brossard and the Company know that the Free Workers exist.
  They don't know where their camp is, don't think they are a threat, and don't talk about it openly. They suspect that there is a ring
  in the camp, but not that Old Hobb leads it.

**Why workers stay:** they fear the wild, they have no weapons, and they need the shelter and the food. Not everyone
can survive out there, and most of them need the money. The debt can be paid off: some workers have done it, live in the camp as free people and
are paid for their work (2026-12-29, nobody like that is in the game yet). Getting out is not the hard part: a worker could slip away, but
most are afraid and never try *(2026-12-24)*.

**Where the Company is strong:** the few guards are well equipped, and the fort holds people the workers can't deal
with: elite guards, a mage, and **the Director**, the high Company executive who commands the whole valley and the area's main antagonist. The mage works
for him, with a few masked guards as a close escort. A small, mostly independent group of explorers who study the ancient remnants has its base there too (*The
Expeditional Corps* in the narrative doc). Under the keep, the mage experiments on the weak, the hurt and the sick; the quarry's six best cutters, "moved up
to the fort" and never seen again (`docs/World/Quests/SealedPassage.md`), had fallen ill behind the south face, and ended there. All of it is in
`docs/World/Story/story-spine.md` (2026-12-29). *(None of them is designed or in the game yet.)*

**The elite guards** do not care about the camp's day-to-day life. They care about the fort's security and its objectives,
and step in only in extreme cases. They answer to the Director and the mage, not to
Brossard. They are ordinary men, tougher and higher in the Company; the masked guards are apart. That is why Brossard has "no men to spare".

### Weapons

*(Decided 2026-12-23. In the game since 2026-12-25, spec-starter-weapons; what stays open: `docs/IDEAS.md` → Weapon rule for
workers.)*

- Workers may not own or buy weapons.
- Primitive ones are allowed. The player's three starter weapons, one a way of getting things in this camp:
  - **Wooden club**, found: an old branch that leans on the log seat by the home yard's fire and belongs to nobody.
  - **Butcher's knife**, stolen: it is Tonio's, on the canteen's kitchen table.
  - **Hatchet**, earned: Ulrich Holtz gives his crew's spare one to whoever brought him Brossard's notice.
- The Company store sells no weapons to a worker. Conti stocks a bow, arrows and a big sword once the player joins the Company.
- Old Hobb tells the player the rule, that people in the camp have tools, and about the branch by the fire, for as long as they are a worker. The knife and the hatchet are for the player to find (2026-12-27). Brossard says nothing of it yet.

### The Company's Tolerance

The fights are not illegal. The Company frowns on them and tolerates them: the pit lets the workers vent and keeps them occupied after work hours. The one condition is that the men can still work the next day. As long as they can, the Company does not intervene. The pit stays tucked out of sight, so nobody has to look at it, and some guards even bet on the outcomes.

*(Decided 2026-12-17. Replaces the earlier "illegal in name only", night-time version.)*

---

## Wilderness Mystery Signals

| Signal | Time | Location | Meaning |
|--------|------|----------|---------|
| Ruins on hillside | Day | Visible from camp | Ancient civilization — to be designed. Quiet question mark. |
| Light in treeline | Night | Across the river | Independent hunter's camp. Proof freedom exists now. |

---

## NPCs

| ID | Name | Role | Zone |
|----|------|------|------|
| npc-001 | Tent Mate | Logistics informant. Knows where everything is. | Washing Yard |
| npc-002 | Beaten Worker | Social informant. Knows people and secrets. | Recovers in Washing Yard after event-001 |
| npc-003 | Stash Owner | Worker with leverage. Intimidation or snitch connections. | Gang house / Pitside |
| npc-004 | Independent Hunter | Free operator. Camp is across the river. | Wilderness / river crossing |
| npc-005 | Worker Leader | Hidden leader of the rebel cell in the camp. He is Old Hobb, the tent mate (npc-001), decided 2026-12-23. | Washing Yard |
| npc-006 | The Warden | Camp authority, below the Director. The face of the first hours. Issues tasks, enforces order. | Company house / camp center |
| npc-007 | Racket Guard | Extorts newcomers at exits. | Camp exits |
| npc-008 | The False Friend | Befriends player, leads them to robbery. | Neutral zone / camp |
| npc-029 | Gaspard Bonnet | Innkeeper, generic for now. Knows what everybody knows. | The Short Measure |
| npc-030 | Lambert Sorel | Doctor sent by the Company, new in camp. Generic for now. | Sick house |

---

## Events

| ID | Name | Trigger | Description |
|----|------|---------|-------------|
| event-001 | Arrival Beating | Scripted on player arrival | Player escorted by guards, forced to watch warden beat a worker (npc-002) in the camp center for underperformance. Worker left unconscious. No one helps. Player escorted to tent. The origin belongings never arrive; asking about them gets denials (`docs/World/player-origins.md`). |
| event-002 | Workers' Revolt | Player-triggered — worker path completion | Workers rise after preparation quests complete. Player fights alongside them. What becomes of the camp can depend on the player's actions (2026-12-23); a free workers camp is one outcome. |
| event-003 | Company Crackdown | Player-triggered — company path completion | The player commits to the Company in the fort, by a definitive act (to design, `docs/World/Story/story-spine.md`). Guards move on the rebels' leaders, and maybe on the Halt. Camp locked down tighter. |

---

## Quests

| ID | Name | Giver | Type | Notes |
|----|------|-------|------|-------|
| quest-001 | The Hidden Stash | npc-002 | Stealth / social | Steal from npc-003. Teaches stealth and social consequence. |
| quest-002 | The Sealed Passage | npc-009 | Exploration / mystery | Find out what became of Luc behind the Company door in the south face (`docs/World/Quests/SealedPassage.md`). |

### Warden's Tasks (Non-quest work assignments)
| Task | Type | Hidden Value |
|------|------|-------------|
| Hauling goods to warehouse | Access task | Unlocks storage area, reveals guard positions |
| Delivering notices to work sites | Access task (quest `WardensErrand`, implemented) | Forces a tour of the four work sites and introduces each manager; ends with a report to Brossard; every site stays open to the player, with no assignment |
| Latrine cleaning | Degrading | None — atmospheric |
| Canteen cleanup | Degrading | None — atmospheric |

---

## Faction Paths

### Company Path
**Seeds:** Reporting rule-breakers, informing on the quarry passage, complying with warden tasks.
**Pivot moment:** Warden offers the player an insider role — spy on the suspected rebel ring using newcomer status as cover.
**Ending trigger:** the commit step in the fort: the player takes part in what is done under the keep, or kills for it (2026-12-29, to design) → event-003.
**No lock at Brossard's audience (2026-12-24):** becoming a runner doesn't close Hobb's path, so the player can spy for either side.
**Point of no return (2026-12-24, to design):** a later choice in the fort. It closes the free workers and the spy road for good. The free
workers have their own, at their camp in the wild (`area-001/free-worker-path.md` → *Two points of no return*).

### Worker Path
**Design in progress:** `area-001/free-worker-path.md` (2026-12-23). It replaces what differs below.
**Seeds:** Helping npc-002, socializing in the neutral zone, completing worker quests, doing their assigned work.
**Entry:** Multiple accomplices (worker network members) across the camp. Whichever the player trusts first becomes their entry point.
**Reveal:** Mundane network quests eventually lead to an offer → introduction to npc-005 (worker leader).
**Preparation quests:** Steal weapons/armor, secure food reserves, recruit able-bodied workers.
**How the revolt can win (2026-12-23):** the base outside the camp gathers gear and looks for ways to undermine the camp's
strengths (sneaking in, assassination, poison, other means, to be designed), until the full attack.
**Ending trigger:** npc-005 judges readiness → player chooses when to begin → event-002.

### Independent Path
**Seeds:** Finding npc-004 (independent hunter), avoiding defining quests of either faction, exploring the wilderness.
**Ending:** an early ending (*The Escapee*, 2026-12-29). The player leaves by a mountain path and nothing resolves the plot. Camp fate unchanged, no ending event
triggered; a text epilogue says that he knows nothing of the valley's events, and that they go on without him.

---

## Economy

### Official (barely survivable)
- Wages from assigned work
- Warden payment for information

### Unofficial (where real money is)
- Gambling — card games in the neutral zone
- Fight club winnings and bets, with some guards taking wagers
- Smuggling goods in or out
- Doing other workers' assigned labor for pay
- Selling stolen goods via black market

---

## Day/Night Cycle

| Activity | Time | Location | Notes |
|----------|------|----------|-------|
| Fishing | Any time | The cove on the lake shore; the docks stay closed to workers at night | Legal for now (2026-12-23; it was illegal and night-only before). |
| Fight club | Dusk, after work hours | Fight Pit | Not illegal: frowned upon but tolerated by the Company, as long as the men can work the next day. Some guards bet. |
| Hunter's fire visible | Night | Across river | First contact incentive for independent path. |
| Black market | Night | Gang tent at Pitside's north end | Different inventory than official shop. Run by the gang. |
| Theft / sneaking | Night | Camp-wide | Reduced guard coverage. Some guards asleep. |

---

## Exit Conditions

No hard resource gate. Endings become available when player's actions and completed quests push a path far enough:
- **Company ending** → insider offer accepted and acted on
- **Worker ending** → preparation quests complete, player triggers revolt
- **Independent ending** → hunter questline far enough, player leaves by a mountain path (early ending)

---

## Work Sites (Sub-areas)

| ID | Name | Flavor | Key Hook |
|----|------|--------|----------|
| area-002 | Stone Quarry | Hardest work, desperate workers; manager Overseer Krantz | Sealed passage to ruins (quest-002); the men won't work the south face |
| area-003 | Wood Camp | Physical labor, forest edge; boss Ulrich Holtz | Notched trees fall against the cut |
| — | Company farm | Field gang, under the fort's eye; Reeve Tellier | Tithe barn: the food the revolt needs; the counts come up short every week |
| area-004 | Hunting Grounds | Tracker/ranger flavor | Lead hunter Esteban Ibarra (npc-010) — independent-minded, speaks to player as equal; something takes his snares whole |

---

## Open Threads

- **Quarry passage interior** — what's inside, civilization lore connection (needs separate ruins/lore session)
- **Ruins design** — hillside layout, what's inside, the vanished civilization's identity
- **Black market operator** — the gang runs it from its tent; who stands at the counter and what they sell are open
- **Gang house stash** — where npc-003 keeps it and how quest-001 gets in
- **Lakeside** — what the open ground is for, and where the field gang sleeps
- **Camp official shop/trader** — run by a Company employee, Donato Conti; his story is still to be designed
- **Fight club design** — rules, opponent roster, reward structure, reputation effects, which guards bet, and what the Company does when a fighter can't work the next day
- **NPC roster completion** — names for all stub NPCs, full dialogue seeds
- **Wood camp quest details** — beyond basic flavor
- **Field gang** — the farm's workers have no roster yet (the reeve is Tellier)
- **Work site manager quests** — Krantz, Holtz, Ash and Tellier each have a planted hook but no quest yet

## Finalized worker settlement (2026-11-11)

The saved `StartingTown.unity` scene is now authoritative for `Area1_Blockout/TentCamp`, including PlayersZone, WretchesCorner, MafiaZone, Ditch and Canteen. Valentin expanded and arranged the base into 75 timber huts and 26 canvas bays. The timber cookhouse and covered dining space are west of the square. The player hut remains near (-0.52,47.97), bed (-0.50,47.89); the spawn remains separately placed near (11.06,37.85). Cook (-6,20) and fireplace (-7,22) remain hand-owned.

### Mafia buildings and arena overlooks

Pitside's communal building is the gang's barracks and warehouse at (24.9,13.2): a rough timber hall of about 6 × 7.5 m, taller than the worker huts, that fills its whole plot against the inner palisade. Its single door faces east, towards the gang's fire, and the plot no longer offers a way through from Washing Yard. Bunks line the rear wall and stores stand at the palisade end. Rough raised viewing decks stand along the arena's west bank, accessed by stairs from the mafia square. Above the arena's south side, the better-built timber boss residence at (45.5,12.5) connects to an enclosed rear garden and a shaded private overlook with seating and room for an eventual announcer. The private deck projects over the bowl; its floor clears the existing rim rocks. These are blockout spaces, without new NPCs or arena gameplay.

All five additions belong to the hand-owned `TentCamp/MafiaZone` scene hierarchy. The existing lakeside `GangHouse` and Rocco's hidden-stash quest are separate and unchanged. Preserve the nearby hut entrances, fire benches and arena entry when refining the new buildings. The one-time editor authoring command refuses to replace existing additions; subsequent layout work edits the saved scene directly.

`settlement-hand-owned` in both layout files protects the entire TentCamp root: full Sites builds skip it, and Build Area 1 Worker Settlement refuses to regenerate it. Edit its scene geometry directly. The earlier `worker-*` plots are historical generation inputs, not a complete current layout: they cannot reproduce duplicates, child edits or current placements. Do not disable ownership merely to refresh another site. Other roots, including CampCentre and Walkways, retain their existing ownership.

Current checks and any remaining navigation/sightline work are recorded in `worker-settlement-verification.md`. The older Tent Camp Zones table above describes the prior tent iteration; the updated scene supersedes its individual placement descriptions.
