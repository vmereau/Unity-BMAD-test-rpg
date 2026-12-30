# Free Worker Path (Area 001)

> Status: `draft` (started 2026-12-23). **Stages 1 and 2 are in the game (2026-12-24), stage 3 is designed (`ThreeNotches`, `ready`). Stages 4 and 5 are parked** (Valentin,
> 2026-12-24): too far ahead for now, to go over again when things are clearer. Don't write their quests before that.
> Everything under *Settled* comes from Valentin. The rest of the open parts are proposals.
> Lore: `../area-001-company-encampment.md` → A Thin Hold, Worker Path; `_bmad-output/narrative-design.md` → Rebels.
> Each quest gets its own spec in `docs/World/Quests/` (`/quests:design`).

---

## Settled

- The rebels are one faction: a base hidden in the wild and a cell in the camp.
- They have no link with the gang or the bandits.
- **Brossard and the Company know that the Free Workers exist.** They don't know where their camp is, don't think they are a threat, and don't talk
  about it openly. They suspect a ring in the camp. To be designed further. (2026-12-24)
- The base gathers gear and looks for ways to undermine the camp's strengths (sneaking in, assassination, poison, other
  means), until a full attack.
- The guards are few but equipped. The fort holds elite guards and mages the workers can't deal with. The elite guards
  mind only the fort, step in only in extreme cases, and answer to the mage.
- New arrivals stop because of the war (it closed the pass just after the player's batch, 2026-12-29), but the Company and its guards keep their greedy habits.
- What becomes of the camp can depend on the player's actions.
- **The leader of the cell is Old Hobb** (npc-001 is npc-005). (2026-12-23)
- **Before the reveal, an acceptance chain like the Company's with Brossard:** eight favours, of which four are needed, plus
  `WhatHarlTook`. (2026-12-24)
- **The favours are goodwill, not rebel work:** fairly simple quests, one worker helping another, and Hobb hears about them.
  Stefan's lost worker (`SealedPassage`) can be one. This replaces the first design (2026-04-30), where the player ran errands
  for the network without knowing it. (2026-12-24)
- **Only kind endings of a favour count**, and work for the Company doesn't count. (2026-12-24)
- **Hobb acknowledges the favours**, so the player sees that his actions lead to something. (2026-12-24)
- **`WhatHarlTook` is Hobb's own quest** in that chain, to see the player's bravery and goodwill. (2026-12-24)
- **The investigation into the fort and the workers taken there** comes after them, as the introduction quest. (2026-12-24)
- **Getting in under the keep early starts the investigation sooner**, before the favours lead to it. Not on the Company path, which may
  lead there in its own way later. Designed later. (2026-12-24)
- **Preparation:** a small minimum opens the attack. Every extra strength undermined makes it easier and improves the
  camp's fate. (2026-12-23)
- **Memberships:** a gang member can join the rebels. (2026-12-23)
- **Both sides stay open until a final choice** (2026-12-24, replaces "a Company member can't join the rebels"). Agreeing to help Hobb doesn't close the
  Company, and joining the Company through Brossard doesn't close Hobb. In between, the player can act as a spy. See *Two points of no return*.

## Proposed: why Hobb

- Every newcomer gets the hut next to his. He sees each man off the cart, and sizes him up while he shows him the bed.
- "If you want to know about the people here, ask Fabien." is how he keeps clear of any talk about the Company.
- His taboo topic, how he came to the camp, already hides something.
- Being old, tired and afraid of the Corner is true, and it is also his cover.
- He has watched many newcomers fail. "See one newcomer survive their first season" becomes: find one worth trusting.

## Proposed: the whole path

| Stage | What happens | Ends with |
|---|---|---|
| 1. Acceptance | Four favours for workers, Hobb's test, then the men taken to the fort. Nobody mentions rebels | Hobb: "Come and sit a minute. Shut the door." |
| 2. The word | One evening in his hut, Hobb tells the player who he is and answers questions | Agreeing to help. Nothing is final yet |
| 3. The base | **Point of no return.** The way-marks: a night walk through the wild to the hidden base, marking the trail for the men who will follow | The list of the camp's strengths, and freedom to choose |
| 4. Undermining | One quest per strength, in any order: four in the camp, then three for the fort | Hobb judges the camp ready; the player picks the night |
| 5. The attack | event-002. Each strength left standing makes the fight harder | The camp's fate |

### Stage 1: the acceptance chain

**Four favours out of eight + What Zoller Took → Lighter work → the reveal.**

#### The eight favours

| # | Giver | Favour | State |
|---|---|---|---|
| 1 | Stefan (quarry) | **The Sealed Passage:** find out what became of Luc, his missing lad | In the game (`SealedPassage`) |
| 2 | Fabien (campfire) | **Food for Fabien:** he never says no to something to eat. Bring him some | In the game (`HiddenStash`), rewrite ready |
| 3 | Marten, the carpenter (timber yard, `CampWorker_Timber7`) | **A pair of crutches:** he made them for Walter, who can't come and fetch them. Take them to the Wretches' Corner | New, spec ready: `docs/World/Quests/PairOfCrutches.md`. Introduces Walter |
| 4 | Pim (farm) | **Left in the meadow:** Reeve Tellier hinted that he should deal with the wolves. He went, ran at the first one, and left his scythe behind. It goes on his debt if Tellier finds out. Bring it back to him | New, spec ready: `docs/World/Quests/LeftInTheMeadow.md` |
| 5 | Jordi, a porter (quay, `CampWorker_Dock1`) | **The one that floated off:** he dropped a crate of beer in the river, and it's stuck near the far bank. He can't swim, and he pays for it if it's lost. Swim out and bring it back | New, spec ready: `docs/World/Quests/OneThatFloatedOff.md` |
| 6 | Ansel, a new worker (East Court) | **The snoring guard:** the night patrol guard walks into the bunkhouse every night, takes a bed at random and snores. Nobody can sleep. Scare him with the sergeant, tempt him out with a beer, or throw him out | New, spec ready: `docs/World/Quests/SnoringGuard.md` |
| 7 | Sylvain, a sawyer (timber yard, `CampWorker_Timber5`) | **The other end of the saw:** the big saw takes two men, and Remi (`CampWorker_Timber4`) has crushed his hand and is hiding it. If the planks come up short, he goes to the Corner. Take his end of the saw for an afternoon | New, spec ready: `docs/World/Quests/OtherEndOfTheSaw.md` |
| 8 | Gerrit (farm) | **The sweepings:** spilled grain that Tellier wants on the dung heap. He is out in the fields all day and has no time to take it. Carry the sack to Walter and the hungry men of the Corner | New, spec ready: `docs/World/Quests/TheSweepings.md` |

- Simple by design: one or two places, no fight needed (the wolves near Pim's scythe can be sneaked past, or killed first).
- Offered from the start, in any order, whatever path the player is on. No giver mentions the others or hints at rebels.
- **What counts is a kind ending.** Selling Gerrit's grain, or keeping Jordi's crate, finishes the quest without the
  credit. So does letting the guard snore for ten coins, charging Walter for his crutches, or giving
  Pim's scythe to Tellier. Every ending of `SealedPassage` counts, the kind lie included.
- Company quests don't count, `WolvesAtTheFarm` included: Tellier pays for it.
- In **The other end of the saw**, Remi won't go to the doctor: men who see him are written down, then moved up to the fort. It's
  the first hint of the investigation, which shows who asks Lambert for names. Asking the two men for their coins gives no credit.

**Hobb acknowledges each favour** (approved 2026-12-24). It's the sign that the player's actions are leading somewhere. One
line each, the next time they talk. He speaks to the player directly: what the player did, and what it changed. No hints or
vague phrases (Valentin, 2026-12-24). First drafts:

| Favour | Hobb |
|---|---|
| The Sealed Passage | "Stefan told me you went in after Luc. Nobody else here would have done that for him. Thank you." |
| Food for Fabien | "Fabien told me you brought him something to eat. That was good of you." |
| A pair of crutches | "You took Walter his crutches. He's already trying them out. Thank you for that." |
| Left in the meadow | "Pim told me you got his scythe back from the meadow. Tellier had no business talking him into going after wolves. Thank you for helping him." |
| The one that floated off | "Jordi told me you swam across the river for his crate. He'd have been paying for it until spring. Thank you for doing that." |
| The snoring guard | "Ansel told me you got that guard out of the bunkhouse. They hadn't slept properly in weeks. That was good of you." |
| The other end of the saw | "You worked the big saw for four hours so Remi could rest his hand. You kept him out of the Corner. Thank you for that." |
| The sweepings | "You carried Gerrit's grain to the Wretches' Corner. Walter and the others have a proper meal because of you. Thank you." |

#### How the chain opens

- **What Zoller Took** (`docs/World/Quests/WhatHarlTook.md`): after two favours. Required, all the money returned.
- **Lighter work:** after four favours and What Zoller Took.
- **The reveal:** the player tells Hobb what he found. Giving Hobb's name to Brossard instead closes the path.

Rules:

- The theft in the test is real, not staged: Hobb only chooses to mention it.
- **Leaving the camp isn't hard, and nobody investigates a missing worker** (Valentin, 2026-12-24). Fear of the wild keeps the
  men in. So no quest is about hiding an escape: the risk comes from the wild, or from meddling in the Company's own business.
- **A favour must not look suspicious** (Valentin, 2026-12-24), and it should be fun to do on its own.
- Four of eight leaves room for lost ones: a rude answer closes Stefan, and framing Pim (`TitheBarnShortfall`) costs Pim's
  favour and Gerrit's.
- If Hobb dies, the path closes. Joining the Company doesn't close it.
- If Zoller is already dead, Hobb skips the test and goes on to the investigation, which asks for courage too.

Beside the Company's chain:

| | Company | Rebels |
|---|---|---|
| Trust quests | Basile's three, Tellier's one | Four favours out of eight, Hobb's test, then the investigation |
| What it ends with | Brossard's audience: the player is a runner | Hobb's reveal: the player agrees to help |
| Final choice | In the fort, later (to design) | At the camp in the wild (stage 3) |
| Does the player know what he is working towards? | Yes | No, not until the reveal |

#### The introduction quest: Lighter work

It picks up Walter from the test: the man the player helped is the next one on the list.

Full spec, ready: `docs/World/Quests/BetterWorkBetterFood.md`. In short:

1. **Hobb.** Walter has been told he's moving up to the fort, and he can't lift a bucket. Hobb has seen nine men go and none come down.
2. **Asking around**, two of three: Stefan (there are no cutters at the fort), Marten (he has never made a coffin for it), Lambert (he
   writes down the men who won't work again).
3. **The list** in the ledger room of the Company staff house: twenty-three men went up, none came back, and Walter is next.
   The player sneaks in, or becomes Brossard's runner and gets sent there by Brossard himself.
4. **Walter's name.** Cross it out, or leave it. If it's left, Walter is taken for good.
5. **The archway under the keep.** The men's bedding is piled on a handcart outside. The day guard thinks they leave at night, the night
   guard thinks they leave by day. What happens inside stays unknown. That is for stage 4.
6. **Back to Hobb.** He asks the player to come to his hut that night: "Come and sit a minute. Shut the door." The reveal.

Why it works as the introduction: the player finds out by himself what the Company does, so Hobb doesn't have to convince him.

### Stage 2: the word

**Shut the Door** (`docs/World/Quests/ShutTheDoor.md`, ready):

- After nine, in Hobb's hut. He tells the player plainly that he keeps the camp's rebels together, that others live in the wild, and that
  they mean to take the camp.
- The player asks what they want to know, and can bring up what they did: Walter's purse, Hobb's box, the name left on the list, Zoller's death.
- Agreeing to help closes nothing. The player isn't a member yet, and can still work for Brossard. "Not yet" leaves the offer open, any night.
- A player who works for Brossard can say so. Hobb asks him to keep the job and to listen.
- Nobody but Hobb knows. The faction's name: **the Free Workers**.

### Stage 3: the camp in the wild

**Three Notches** (`docs/World/Quests/ThreeNotches.md`, ready):

- Hobb sends the player to the Free Workers' camp. On the way, the player hangs five marks through the firs, for the men who will follow.
- Marten, the carpenter, carved them. He's the first Free Worker the player gets to know.
- The camp, **the Halt**, is an old explorers' resting place, hidden on a small plateau up in the rocks, by a stream (Valentin, 2026-12-24). It stands as
  massing since 2026-12-26. **Sandro** leads its eleven men.
- He says what it costs, then asks for the player's word. A runner can answer that he's more use with Brossard, and nothing closes.
- Once the word is given, the Company turns its back on the player within half a day. Nobody attacks him or explains why.
- If the player saved Walter and gave him his crutches, Walter follows the marks and gets there two days later.

### Two points of no return

*(Valentin, 2026-12-24.)*

| | Free Workers | Company |
|---|---|---|
| First step, not final | Hobb's reveal: "I'll help you." | Brossard's audience: the player becomes a runner |
| In between | Can spy on the Company for Hobb | Can spy on Hobb's people for Brossard |
| **Final choice** | At the Free Workers' camp in the wild (stage 3): the player gives his word and becomes a member | In the fort (to design) |
| What it closes | The Company, for good | The Free Workers and the spy road, for good |

- Whichever final choice comes first closes the other.
- Each one says clearly, before the player answers, that there's no going back.
- Before that, Hobb encourages the player to rise in the Company and help from inside.
- **Once the player gives his word in the wild, the Company finds out.** He can't stay on as a hidden runner. How the guards treat him in the camp
  afterwards is in `ThreeNotches`.
- To build: both final choices set the same fact (`DialogueFact_SideChosen`). It closes the other side's topics and refuses a later join. No new system.
- The gang is outside of this: Rocco's ledger still closes the Company, as in the game today.

### Kept for later stages

**Kept for stage 4**, when the player already knows who he works for: "the parcel" (iron carried past the inner gate for Stefan) becomes the way the stolen
weapons get out in *Blunt Steel*. "The wager" (which night guard falls asleep first), too suspicious for a favour, becomes a way to get the Watchman to sleep in *The Wooden Pin*.

### Stage 4: the camp's strengths

> **Parked on 2026-12-24.** A first outline, not approved: Valentin wants to go over it again later, when things are clearer. Each quest then
> gets its own spec.

The player has given his word. Sandro names what keeps the camp strong, and Hobb gives the work, in his hut after nine. One quest per
strength, **in any order**. The camp comes first, the fort after.

#### The camp: four quests

| Quest | Strength | Who helps | What the player does | The choice |
|---|---|---|---|---|
| **Blunt Steel** | The guards' weapons | Jordi, the porter (quay). He carries the crates to the garrison | Gets into the armoury at night, by the alley gate | **Steal the weapons:** they arm the workers, but the guards notice. **Spoil them:** straps cut, rivets loosened. Nobody notices, but the workers get nothing |
| **Bread for the Fort** | The food | Gerrit, who threshes at the farm | Gets into the tithe barn, where the fort's wheat is kept | **Hide the grain** for the workers: several trips at night. **Burn it:** quick, but the workers go hungry too |
| **The Wooden Pin** | The alarm bell | Marten, the carpenter | Climbs the garrison's gate tower and changes the iron pin of the clapper for a wooden one. It breaks at the first ring. The Watchman stands by the bell from 20:00 to 06:00: make him drunk at night, or go up by day, when the yard is full of guards | **Do the same at the dock guards' bell**, on the other side of the camp, or leave it |
| **Who Would Fight** | The men | Stefan, at the quarry | Asks men, one by one, whether they'd fight. Gregor, Nando and Jean at the pit are worth ten each | **Whom to trust.** One of those who say yes works for Brossard |

- **The favours pay off here.** A man the player helped says yes at once, and brings others. One he cheated says no. Gregor wants to be beaten
  in the pit first.
- **The man who works for Brossard** is where Brossard's suspicion leads: he pays somebody to find who sends men out. He asks too many questions, and always about names. If the player tells him about Hobb,
  Hobb is in danger. He could be npc-008, the False Friend, who has no quest yet.

#### The fort: three quests, after the camp

| Quest | Strength | Idea | State |
|---|---|---|---|
| **A Drink for the Fort** | The elite guards | Their ale comes from the cellar of the Short Measure. **Make them sleep**, and some wake up during the fight. **Poison them**, and the servants who drink it die too | Can be designed now |
| **Under the Keep** | The closed fort | Go in by the archway, find what became of the twenty-three men, and leave a way open from inside | Waits for what is under the keep (`docs/IDEAS.md`) |
| **The Mage** | The mage | Unknown. Something found under the keep could be the answer | Waits for the same thing |

#### How the camp reacts

- **There aren't enough guards** (*A Thin Hold*). When something is noticed, Brossard puts a guard on that place, and takes him from another one. So a stolen
  armoury can empty the gate tower. The player can use it.
- **Quiet ways** (spoiled weapons, the wooden pin) change nothing in the camp until the attack.
- **The Company still doesn't take the Free Workers seriously.** Brossard blames thieves or the gang first. Only the man he pays can turn his eyes to Hobb.

#### When the attack can start

- **The minimum:** enough men (*Who Would Fight*) and one other strength. Hobb then says the camp is ready, and the player picks the night.
- **Every other strength is optional.** It makes the fight easier and saves people.

| Strength taken away | In the attack |
|---|---|
| Weapons stolen / spoiled | More armed workers / guards who hit weakly |
| Food | The fort can't shut its doors and wait |
| Bell | The guards asleep in the barracks don't come at first. With the dock bell too, the dock guards come late |
| Men | More fighters, and the strong ones hold a gate each |
| Elite guards | Few or none come out of the fort |
| The way under the keep | Sandro's men come up inside the fort |
| The mage | He isn't there, or he's already hurt |

#### What a runner can do before giving his word

He walks freely in the garrison, so what he learns there still helps afterwards: when the Watchman leaves the tower, where the armoury's key hangs (it needs a lock first), which
barrels go up to the fort. He tells Hobb, and the quest that needs it gets an easier way in. It gives the spy something to do for Hobb, and a reason not to hurry.

### Stage 5: the camp's fate

> **Parked with stage 4.** The attack itself (event-002) isn't designed. These are only its possible endings.

- **Free camp:** the fort falls and the workers keep the camp.
- **Empty camp:** the fort holds, but the men get out to the base and leave the Company nobody to work.
- **Broken revolt:** the attack comes too early. The Company stays, harder than before.

### What it needs that doesn't exist yet

- Stage 1: six small quests; names, sheets and voices for Ansel, Marten, Jordi, Sylvain and Remi (Walter is new too); a
  floating crate; a routine that follows a fact, for the guard asleep in the bunkhouse; the list in the staff house (a book the player can read, with choices: a new small system); Pascal; new lines for Stefan, the carpenter and
  Lambert. No fact can count finished quests today ("four of eight"): the Company audience idea in `docs/IDEAS.md` needs the
  same one, so it is built once for both. Characters can't follow the player, so no quest here is an escort.
- Stage 2: the rebels' faction asset with its first rank, and Hobb staying up at night (the same routine that
  follows a fact).
- Stage 3: the camp in the wild (a new site), two new people, a spot where the player hangs a mark, two wolves in the firs.
- Stage 4: things to steal or spoil in the armoury, a lock on it, bells that can be spoiled, sacks to carry or burn in the tithe barn, a guard who changes post on a
  fact (the routine that follows a fact), the count of men who said yes (the counting fact), the man who works for Brossard.
- Stage 5 and the fort: the elite guards, the mage, poison, and a large staged fight.

So stages 1 and 2 can be built first and played on their own.

## Open points

- **What the Company's suspicion changes in play:** who among the Company men mentions the ring, what makes Brossard take it seriously, and what he then does. It leads
  to the spy's role.
- **What the spy does.** What Brossard and Hobb each ask of him, what he can tell or hide, and what happens if one side finds out.
- **The final choice in the fort:** a definitive act, taking part in what is done under the keep or killing for it (2026-12-29, to design). Hobb's name can't be the price: it
  can already be sold to Brossard for thirty coins, and Hobb may be dead.
- What the player finds under the keep is settled (2026-12-29, `docs/World/Story/story-spine.md`): sick men made strong again who forget who they are, Fabien among them.
  How the chain goes on from there: `docs/IDEAS.md` → *Under the keep*.
- **The unmasking** (2026-12-29, to design with stage 4): the Free Workers abduct one of the mage's masked guards, and find a fellow worker under the mask.
- **How the Company learns** that the player gave his word at the Halt: `ThreeNotches` only says that it knows half a day later.
