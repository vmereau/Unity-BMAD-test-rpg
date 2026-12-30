# NPC 002 — Beaten Worker

> id: npc-002
> type: npc
> name: Fabien
> status: draft
> location: area-001 — Washing Yard, by the campfire
> faction: none
> role: social-informant (secretly a thief, Aldo's accomplice)
> personality: mischievous, fond of good food, observant (2026-12-30; before: tired, gentle)
> unity-asset: Assets/_Game/Data/NPCs/BeatenWorker/
> quests-given: quest-001 (more to design)
> quests-involved: quest-001
> events: event-001
> knows-of: npc-003 (stash owner), npc-005 (worker leader — indirectly), faction-002 (existence only)

---

## Settled on 2026-12-30 (Valentin)

*The dialogue in the game still plays the old Fabien, tired and beaten by Brossard. His rewritten first quest: `docs/World/Quests/HiddenStash.md` → Rewrite.*

- **He is mischievous.** He isn't starving: he loves good food, and he knows that Rocco keeps some.
- **He dislikes Rocco** and finds him stupid.
- **His black eye comes from Rocco**, not from Brossard. Fabien tried to rob him in broad daylight, for the sport, and was caught through his own mistake. His first
  talk with the player starts from there and doesn't depend on the arrival scene.
- **He hasn't given up his plan:** he wants to take everything Rocco owns.
- **His first quest, Food for Fabien, stays.** The player asks if he is still hungry. He says he never says no to that question, and would gladly take a little something to eat.
  There is a bonus if the player takes it from Rocco's things.
- **He robs Rocco with the player**, or the player betrays him to Rocco, which ends the friendship (`docs/World/Quests/EverythingRoccoOwns.md`).
- **He dreams of an inn** with Aldo, who had one in the capital.
- Later he goes to the fort to steal an artifact of the ancients, to be rich (`docs/World/Story/story-spine.md` → *Fabien*).

---

## Identity

A long-timer in the encampment, late 30s. He is mischievous and greedy for good food, and he plays tricks on people he finds stupid, Rocco first. He is good company: he makes fun of
himself as readily as of others, and he is friendly to anyone who treats him decently.

**His flaw:** he does things for the sport, and gives himself away through his own mistakes. It got him his black eye, and it is what will lose him at the fort.

The player meets him by the campfire in the Washing Yard, near their own hut, with a black eye.

Named Fabien: an ordinary laborer's name, nothing remarkable.

**Hidden side.** He is a thief and the secret accomplice of Aldo Serra (npc-011), the camp cook. He tells anybody that he tried to rob Rocco. What he keeps quiet is that he and Aldo
work together, and later what he wants from the fort. People take him for a joker with a sweet tooth, and that is his cover. A newcomer who robs Rocco's chest and comes back to
say so is sent to Aldo, who has already heard of them.

---

## Role in Area

**A friend.** The player is encouraged to get close to him through several quests and talks, until he goes to the fort and doesn't come back.

He also knows the *people*: who to trust, who to avoid, who's hiding something. Old Hobb (npc-001) covers where things are.

He opens up once the player offers help in their first talk. A harsh answer there ("You're a thief. He should have hit you harder.") closes his friendship for good.

---

## Personality

**Tone:** Light, teasing, friendly. Serious only once: when the player brings him a cooked meal.

**Vocabulary:** Simple. Working-class.

**Quirks:**
- Makes fun of himself. Tells his failures as good stories.
- Brings the talk back to food.
- Never misses a word against Rocco.
- When hurt, he withdraws instead of hitting back.

**What he keeps quiet:** Aldo, and his plans for the fort.

**Sample lines:**
- "I'd have got away with it, too, if I hadn't stopped to eat one of his apples. He heard me chewing."
- "I never say no to that question."
- "Did he look stupid? He always looks stupid."
- "...Right. I thought you'd be better company than that. Leave me be." (when the player is harsh)

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| npc-006 (Warden) | Keeps clear of him. *Open:* whether Brossard still beats him at the arrival, which is being reworked |
| npc-003 (Rocco) | Dislikes him, finds him stupid, and wants to take everything he owns. Rocco gave him his black eye |
| faction-002 (Workers' Ring) | Knows they exist. Not a member. |
| npc-001 (Tent Mate) | Aware of each other. Different social orbit. |
| npc-011 (Aldo Serra, cook) | Secret accomplice: his eyes in the camp. Sends him newcomers who pass the stash test. Nobody knows they work together. |

---

## State Changes

| Condition | Change |
|-----------|--------|
| First talk | No longer tied to the beating of event-001. When it opens depends on the arrival's rework |
| Harsh answer in the first talk | Closed for good |
| quest-001 success | Friendly. After a cooked meal: "I won't forget it, I promise you that." |
| Later quests, his departure, the cell under the keep | To design |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| dlg-npc002-first-meeting | First interaction | "What happened to your eye?" (`HiddenStash.md` → Rewrite) |
| dlg-npc002-camp-people | After offering help | Impressions of key NPCs: warden, stash owner, guards. *To look at again with his new voice* |
| dlg-npc002-stash-hint | After offering help | "Are you still hungry?" Starts quest-001 |
| dlg-npc002-feed | quest-001 started | Food (base ending) or a cooked meal (better ending). Completes quest-001 |
| dlg-npc002-stash-reported | quest-001 started + something taken from Rocco's chest | The bonus: small XP, doesn't complete the quest, sends the player to Aldo |
| dlg-npc002-barn-tally | `TitheBarnShortfall` | Points at Rocco's slips |

---

## Open Threads

- Ready to build: the big robbery of Rocco (`EverythingRoccoOwns.md`)
- To design: the robbery at the fort, the day he goes, and the cell under the keep
  (`docs/World/Story/story-spine.md` → *Fabien*)
- `Assets/_Game/Data/NPCs/BeatenWorker/CLAUDE.md`, his character sheet for dialogue, still describes the old Fabien: update it when the rewrite is built
