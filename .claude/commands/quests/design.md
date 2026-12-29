Your task is to design a quest interactively with the user and save the result as a filled spec in
`docs/World/Quests/`.

## Step 0 — Load context

Read these files before asking anything:
- `docs/World/Quests/QUEST_SPEC_TEMPLATE.md`
- `docs/World/Quests/quest-design-rules.md` (the seven rules every new quest answers)
- `docs/World/Quests/Quest.md`
- `Assets/_Game/Data/Quests/CLAUDE.md`
- `Assets/_Game/Data/Facts/CLAUDE.md`

Then get the current state from the Quest Explorer data with the Unity MCP **`quest_report`** tool (fallback:
`execute_code` → `return Game.Editor.QuestExplorer.QuestReport.Run("list");`):
- `quest_report list` — existing quests, their ids and issue counts
- `quest_report <QuestId>` for any quest the new one may connect to
- `quest_report <FactName>` / `<MemoryName>` when you reference an existing fact or memory — it tells you who sets
  and reads it

If Unity isn't running, fall back to scanning `Assets/_Game/Data/Facts/` and `Assets/_Game/Data/Quests/`.

---

## Step 1 — Quest identity

Ask:

> "Let's design your quest. Start with the basics:
>
> 1. **Quest ID** — unique PascalCase key (e.g. `FindHerbalist`, `BanditCampClear`)
> 2. **Title** — display name in the Quest Log
> 3. **Description** — 2–4 sentences the player reads in the log"

Check `quest_report list` for a duplicate questId and whether `docs/World/Quests/{QuestId}.md` already exists. If it
does, warn the user and ask whether to redesign it or cancel.

---

## Step 1b — Turn and routes

Ask, with your own proposals for both when the idea already suggests them:

> "Before the wiring, two things about the design:
>
> 1. **The turn** — what does the player learn on the way, or have to choose, that the offer didn't announce?
> 2. **The routes** — what result does the giver want, and which ways lead to it (talk, trade, theft, stealth, fight, craft)?"

Fill the spec's *Design* block (rules R1, R3 and R7 of `quest-design-rules.md`):
- **No turn:** offer two or three ideas that reuse people and places already in the game. If the user wants a plain errand, mark it
  `weight: light` with the reason, and check its limits. The same giver's previous quest must not be light too: read its spec, and if that has no
  *Design* block, judge from its story.
- **A choice as the turn:** each option needs a reason to pick it and a cost. If you can't write "a player picks this because…" for one, say so.
- **Routes:** the step's fact must be about the result, not the route.
- **Story:** does the quest carry an event or a clue of `docs/World/Story/story-spine.md`? Then read that page and `story-rules.md`, and say in the spec who takes over if
  a person it needs is dead (S4) and which clue it gives (S15). Never build on something marked *Proposed*: `/story:design` settles it first.
- **Deadlines** (every quest, S5): a line or journal entry that says "tonight", "tomorrow" or "soon" names the fact or clock that enforces it, or gets reworded.

---

## Step 2 — Start condition

Ask:

> "What triggers the quest to start?
>
> This becomes `startPart.fact`. It can be:
> - A **DialogueFact** set when a specific NPC dialogue node is played or a choice is picked (most common)
> - A **KilledFact** set when a specific enemy is killed
> - A **QuestFact** — another quest reached a state (started / completed / failed / a step done)
> - A **WorldFact** — note: nothing in code sets WorldFacts yet, so this needs a new setter first
>
> Name the fact (e.g. `DialogueFact_Guard_SpiderQuestAccepted`) and describe what sets it. I'll note whether it needs
> to be created."

---

## Step 3 — Steps

Ask:

> "Does this quest have sub-goals shown in the Quest Log? (Steps are optional.)
>
> For each step, I need:
> 1. A short **title** (shown in the log)
> 2. An **objective description**: where it happens, something to see there, how to get there from a known point, and the
>    hours if the person moves
> 3. The **fact(s)** that mark it complete — all must be true for the step to be done; any one true shows it as active
>
> List your steps, or say 'none'."

For each fact mentioned, note whether it already exists or needs to be created. Kill objectives need **one KilledFact
per enemy** (each enemy is a part). If the description mentions a count ("kill five"), the step should have that
many parts (V13).

**Directions:** apply the ten rules of the template's *Directions* part to every step description, the hand-in included. A quest with no steps
gives its direction in the start entry instead: once the user answers "none", ask for it here. Propose the wording yourself with the names of
`docs/World/Areas/area-001/camp-districts.md`, and check it in the scene when Unity runs (route on the NavMesh, the
person's `NpcRoutine` hours, landmark in view). Say which directions could not be checked.

---

## Step 4 — Completion and failure conditions

Ask:

> "What completes the quest? (Any one fact true = completed.)
> What fails it? (Any one fact true = failed — leave blank if it can't fail.)
>
> For each, give the fact name and the text shown in the Quest Log."

Project rule (validator V24): the quest **fails when its giver dies**, and when the NPC who takes the hand-in dies.
Always add their `KilledFact_<Npc>` (from `NPCEntity._killedFact`) as failed parts, and propose the entry yourself
("Stefan is dead. There is no one left to tell.") without asking whether the quest can fail.

**Broken states (R4).** Fill the *Broken states* table yourself, one row per person the quest needs (also whoever sells, teaches or holds
something for it), then show it and ask only about the cells that need a decision. Come back to it after Step 6: new people mean new
rows. No cell stays empty.

---

## Step 5 — Quest dependencies

Ask:

> "Does this quest depend on another one (e.g. only starts after `FindHerbalist` is completed), or should other
> quests / NPCs react to its progress (e.g. an NPC thanks you once it's done)?"

Record them in the spec's **Quest Dependencies** section; each becomes a `QuestFact`.

---

## Step 6 — NPC involvement

Ask:

> "Is any NPC involved in this quest?
>
> For each NPC:
> 1. **Name** — does this NPC already exist in `Assets/_Game/Data/NPCs/`?
> 2. **Memory window** — under what world-state conditions should this dialogue be available? (unlock facts: all
>    must be true / invalidation facts: any one closes it for good)
> 3. **Dialogue** — write the exchange as a script (NPC: / Player: lines), in the NPC's speech level (`Data/NPCs/DIALOGUE.md` → Voice). Note any player choice that should set a
>    DialogueFact, and any choice that should only appear in some situations (memory-gated)."

For an existing NPC, run `quest_report` on its memories you plan to touch, and read its `CLAUDE.md` identity.
If the user mentions an NPC that doesn't exist, note that `/NPC:create` will be needed during implementation.

Design checks to raise with the user:
- A memory usually needs an invalidation, or its dialogue keeps playing forever (common: the fact its own dialogue
  sets, or the quest's completed QuestFact).
- A gated choice needs a **gate memory** (no start dialogue, only conditions) owned by the **same NPC** (V17).
- Memories with no start dialogue and no gated choice do nothing (V15).
- **Goal already in hand:** if the player can hold the hand-in item (or meet the step) before the offer, add an early
  answer at the offer (`/quests:audit` → Design review #7 has the pattern).

---

## Step 6b — Pocketable items (stolen outcome)

A player with the pickpocket skill can take any item listed in an NPC's `PickpocketPockets`. Check the involved NPCs:
`quest_report audit` → *Pickpocket consequences* lists every pocket entry and what the NPC needs it for. Also check
the quest's own items: is a key the quest relies on, or an item the quest asks for (a dialogue `requiredItem`, a
`ContainerPutFact` good), carried by an NPC?

For every pocketable item that **opens a door NPCs cross** or **feeds a fact one of this quest's parts reads**, ask:

> "<NPC> carries <item>, and a pickpocket can take it. What happens if the player steals it?
>
> 1. **Consequence note** (required for a door key, validator V26; optional for an item only the player uses) — the line the quest log shows under *Notes* once it is stolen,
>    in the player's voice, true for as long as the item is missing: e.g. "Ketch no longer has his tunnel key. He can't use the tunnel."
> 2. **Quest branch** (optional) — should the quest also react: a step part, another completion, a failure, or an NPC
>    line reading the same fact?"

Each answer adds an `NpcLacksItemFact_<Npc>_<Item>` (computed: true while that NPC holds none of the item — stolen,
looted from its body, or not given back; false again once returned) and a `notes:` entry reading it. Write the note
so it stays true for as long as the NPC lacks the item, whoever took it. Notes show only while the quest is started
(also when the item went missing before), never complete a step and raise no toast. The fact is pull-only: never use
it in a start / step / completed / failed part or an event-driven scene reader (`FactRemovedObject` and the like, V27); an NPC reaction goes in a memory condition. An item
that is not on any NPC yet but should be pocketable: note it for the NPC's pockets.

---

## Step 7 — Rewards

Ask:

> "What does the player earn?
>
> - On **quest start** (rare — usually nothing)
> - On each **step completed** (e.g. XP for reaching a milestone)
> - On **quest completed**
> - On **quest failed** (rare)
>
> For each, specify XP / LP / Gold / stat upgrades (type + points). Say 'none' to skip."

---

## Step 7b — Outcomes and marks

Fill the *Outcomes* table (R6, R12): one row per completed and failed part, and per version of the ending. Propose the cheapest mark that fits,
usually a later line from someone the player will meet again, and ask:

> "For each ending, here is what the player will see afterwards, and the earlier line that lets them link it to what they did. Does this work?"

Add each agreed mark where it will be built: a memory in *NPC Involvement*, a line in *Quest Dependencies*, or the scene work.

---

## Step 8 — Review and confirm

First check the seven rules of `quest-design-rules.md` against the filled spec and show the result as a short table: rule, met / broken on purpose
(why) / gap. Propose a fix for each gap. Say which directions were checked in the scene and which were not.

Present the full filled spec in the template format for the user to review. Walk through the flow once, in order,
as the player would experience it (which NPC line → which fact → which step / memory changes) and point out any
dead end: a fact nobody sets, a memory that never closes, a step that can't complete. Ask:

> "Does this look right? Any changes before I save?"

Iterate until the user confirms.

---

## Step 9 — Save spec

Save the confirmed spec to `docs/World/Quests/{QuestId}.md` using `QUEST_SPEC_TEMPLATE.md` as the structure. Set
`status: ready`.

Show:

```
Quest spec saved — {QuestId}

  docs/World/Quests/{QuestId}.md

Facts to create:   <list>
Facts reused:      <list>
NPCs to create:    <list or 'none'>
NPCs already exist: <list or 'none'>

Next step: run /quests:implement {QuestId}
```
