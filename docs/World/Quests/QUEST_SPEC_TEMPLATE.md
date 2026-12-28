# Quest Spec — {QuestId}

> Template version: 1.4
> Status: `draft` | `ready` | `implemented`
> Spec path: `docs/World/Quests/{QuestId}.md`
> Design with `/quests:design`, build with `/quests:implement {QuestId}`, check with `/quests:audit {QuestId}`.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | Unique PascalCase key — e.g. `FindHerbalist` (asset `Quest_{questId}`) |
| `title` | Display name shown in Quest Log |
| `description` | Full quest description shown in Quest Log (2–4 sentences). Counts in it ("kill five") should match a step's part count (validator V13) |

---

## Design

Fill this in before the facts. Rules, limits and examples: `docs/World/Quests/quest-design-rules.md`. A rule broken on purpose
gets one line saying why.

```
weight:  full | light        # light = a short errand with no turn; say why
story:   none | <event V.. or mystery clue of docs/World/Story/story-spine.md that this quest carries>
turn:    "<what the player learns, or the choice they make, that the offer did not announce>"
routes:                      # two or more; one is enough for a quest of one or two steps, say why
  - <route>: <system it uses: talk, trade, theft, pickpocket, stealth, fight, craft>
exclusive_steps:  0          # steps only one path sees (ceiling 2)
facts_read_later: 0          # facts made for this quest that another quest reads (ceiling 2)
```

**Broken states** (no empty cell; each answer is *continues*, *changes to* or *fails*):

| Case | Answer |
|---|---|
| Giver dead, before the offer / during the quest | |
| Each other person the quest needs, one row each (target, hand-in, seller, teacher, key holder) | |
| Goal already met before the offer | |
| Goal item lost (eaten, sold, stored, taken back) | |
| Steps out of order | |

**Outcomes** (one row per completed / failed part, and per version of the ending):

| Outcome | Mark: what the player sees, where, when | Earlier line that lets them link it |
|---|---|---|
| | | |

The giver's reply at the hand-in is not a mark. Each mark also appears in *NPC Involvement*, *Quest Dependencies* or the scene work.

---

## Facts

List every Fact asset this quest depends on. Mark whether it needs to be created or already exists.
Who sets each type: `Assets/_Game/Data/Facts/CLAUDE.md`. **`WorldFact` has no setter in code yet** — a quest
part using one can never complete (V3) until a setter is built.

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| e.g. `DialogueFact_Herbalist_QuestDone` | `DialogueFact` | Set when `Start_Herbalist_QuestDone` plays, or a choice with this `dialogueFact` is picked |
| e.g. `KilledFact_BanditBoss` | `KilledFact` | Set when the scene object `BanditBoss` (its `PersistentID`) dies — one fact per entity |
| e.g. `QuestFact_FindHerbalist_Step0` | `QuestFact` | Computed from another quest's state / step |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| e.g. `DialogueFact_Warden_Errand_Reported` | `DialogueFact` | `Assets/_Game/Data/Facts/` |

---

## Quest Conditions

```
startPart:
  fact:  <FactAssetName>
  entry: "<text shown in Quest Log when quest is active>"

completedParts:     # ANY true → completed
  - fact:  <FactAssetName>
    entry: "<text shown in Quest Log>"

failedParts:        # ANY true → failed. Always the giver's KilledFact (and the hand-in NPC's) — validator V24
  - fact:  <FactAssetName>
    entry: "<text shown in Quest Log>"

notes:              # Journal notes: shown under Notes while the quest is started and the fact is true. No progress,
                    # no toast. Required for every pocketable key / quest item an NPC needs (validator V26)
  - fact:  <NpcLacksItemFact_Npc_Item>   # computed: true while the NPC holds none of the item (never in other parts, V27)
    entry: "<player's voice, true while it's missing: Ketch no longer has his tunnel key. He can't use the tunnel.>"
    pocket: <NPC> → <ItemAsset> (<Light|Heavy>)   # the PickpocketPockets entry to add on the NPC
```

---

## Steps

```
steps:
  - title: "<step title>"
    description: "<step objective description>"
    progressLabel: "<short counter, e.g. Crates checked>"   # toast "Crates checked: 2/4"; empty = step title (V25 Info at 2+ counted parts)
    parts:
      - fact:  <FactAssetName>
        entry: "<text shown in Quest Log for this part>"   # may be empty (V8 Info)
      # All parts must be true for the step to be completed.
      # Any part true = step is shown as active in the log.
```

Each step part the player makes true shows a quest progress toast: "<label>: k/n" while the step is open, then
"<label>: n/n" (counted step) or "<step title> — done", with the step's reward XP. The quest's start fact and its own
`QuestFact`s are not counted. Give each separate player action its own part fact: one fact set by several actions, or a
count kept outside facts, gives the player no progress feedback.

### Directions

The Journal shows the entries reached so far and the `description` of the next open step, never the quest's own
`description`. So the direction goes in each **step `description`**, or in the **`startPart.entry`** of a quest with no
steps. Once the last step is done there is no NEXT, so where to hand the quest in goes in that step's last part `entry`. If
that step has several parts that can come true in any order (five rats, six snares), no entry is surely the last one: add a
separate last step for the hand-in, with its own direction.
Rules and examples: `docs/World/Areas/area-001/quest-directions.md`.

1. Who or what + place + something to see + how to get there from a known point.
2. Known points (Area 1): the stage on the square, the arrival gate, the inner gate, the canteen, the warehouse ramp, the
   fort. Nothing else counts as known.
3. "By the fire" is never enough: name the district and what stands at that fire.
4. If the person moves, give the hours and both places.
5. What the player must find out stays hidden, but the text says where to start.
6. The hero's voice, two or three short sentences. The giver says the same direction once in dialogue.
7. The landmark fits one place only.
8. An item has its exact in-game name.
9. A long route says what the player sees if they have gone too far.
10. The hand-in has a direction too, even when it is the giver.

Use one name per place (`docs/World/Areas/area-001/camp-districts.md`). Check each direction in the scene: the route, the
person's `NpcRoutine` hours, and that the landmark is seen from the known point.

---

## Quest Dependencies

Other quests this one reads (via `QuestFact`), and quests / NPC memories that react to this one.

```
reads:        # e.g. startPart requires QuestFact_FindHerbalist_Completed
  - <QuestFactAssetName>: <why>
read_by:      # e.g. Mem_Elder_Thanks unlocks on QuestFact_{QuestId}_Completed
  - <asset>: <why>
```

---

## NPC Involvement

One block per NPC. If the NPC already exists, note its folder path.

```
npcs:
  - npc: <NPCName>
    exists: true | false
    folder: Assets/_Game/Data/NPCs/<NPCName>/    # if exists
    identity_notes: "<brief notes if NPC needs to be created>"

    memories:
      - asset: Mem_<NPC>_<Topic>               # saved in <NPCName>/Memories/ → auto-added to NPCEntity.memories
        unlock:     [<FactAssetName>, ...]     # ALL must be true (empty = always unlocked)
        invalidate: [<FactAssetName>, ...]     # ANY true → closed
        dialogue_topic: <TopicName>            # omit for a gate memory (no start dialogue)

        dialogue:
          # Write the chain as a script. Prefix lines with NPC: / Player: / [END]
          # Flag choices with →, note which DialogueFact (if any) each choice sets,
          # and which memory (if any) must be active for the choice to show.
          - NPC: "<speech line>"
          - Player: "<choice text>"  → <nextNode or END>  [sets: DialogueFact_X]  [requires: Mem_<NPC>_<Gate>]
          - Player: "<choice text>"  → <nextNode or END>
```

Gate memories (`requires:` above) must belong to the **same NPC** as the choice (validator V17), and every
memory needs a start dialogue or a gated choice (V15).

---

## Rewards

```
rewards:
  onStart:            # null if none
    xp: 0
    lp: 0
    gold: 0
    stats: []         # e.g. [{stat: Strength, points: 1}]

  onStepCompleted:    # one block per step index
    - stepIndex: 0
      xp: 0
      lp: 0
      gold: 0
      stats: []

  onCompleted:
    xp: 0
    lp: 0
    gold: 0
    stats: []

  onFailed:           # null if none
    xp: 0
    lp: 0
    gold: 0
    stats: []
```

---

## Implementation Checklist

Fill in asset paths as they are created.

- [ ] Fact assets created — Dialogue / World / Quest facts in `Assets/_Game/Data/Facts/`; KilledFacts via
      `Game/World/Generate Missing KilledFacts` (`Data/Enemies/{Scene}/`) and wired on each `PersistentID`
- [ ] QuestSO created — `Assets/_Game/Data/Quests/{QuestId}/Quest_{QuestId}.asset`
- [ ] NPC exists or created — `Assets/_Game/Data/NPCs/<NPCName>/`
- [ ] Dialogue chains created — `Assets/_Game/Data/NPCs/<NPCName>/Dialogues/<Topic>/`
- [ ] Memory entries created under `Data/NPCs/<NPC>/Memories/` (auto-synced to `NPCEntity.memories`)
- [ ] PlayerRewardSO assets created — `Assets/_Game/Data/Rewards/` (auto-synced to `PlayerRewards`)
- [ ] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests` (`QuestEditActions.AddToQuestLog`)
- [ ] `quest_report {QuestId}` shows no Error / Warning (or each remaining one is explained here)
