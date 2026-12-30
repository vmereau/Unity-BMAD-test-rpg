# Quest Spec — GatePayment

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/GatePayment.md`
> Design with `/quests:design`, build with `/quests:implement GatePayment`, check with `/quests:audit GatePayment`.
> **Company membership (spec-faction-8-join-the-crew):** every Rocco memory and quest failed part below that lists `Reported` /
> `ReportedAll` / `Refused` also lists `FactionMemberFact_Company` (failed entry: "I joined the Company. Rocco won't trust a Company man with Emil's coin."). See
> `CompanyPaper.md` → Side rule. Latched by `DialogueFact_Warden_Audience_Joined` (spec-faction-9: beside it in the memories,
> in its place in the quest's failed part, same entry), which also
> closes the `RA_GangBasement` and run crate legal windows (StartingTown) for anyone who ever joined the Company.

Second gang trust quest (chain: `CompanyPaper` → `GatePayment` → `GangNightRun`). Paper was a test of the player's
hands; this one tests their pockets. Rocco gives the newcomer ten coin to carry to Emil Maurer (`GateGuard`), the night
guard of the wilderness gate, paid five a boat to watch the road while the gang's boats go by on the lake. The
player can short Emil and keep five, like the lie in `WarehouseInventory`: the quest still completes, at half the
XP, but one of Rocco's men watches the handover, and a skimmer never gets the night run (`GangNightRun` unlocks on the honest
ending only). The tunnel then stays reachable the other ways (lockpicks, looted or stolen keys).

Paying Emil also shows the player one of the accomplices: his `SmugglersTunnel` confrontation gains a choice.

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

None. Gold-cost choices (`ChoiceOption.goldCost`) and hour-window memory conditions exist. The only new data asset is
`HourWindowFact_Night_21_06` (Emil's gate shift), created by `/quests:implement`.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `GatePayment` (asset `Quest_GatePayment`) |
| `title` | Five a Boat |
| `description` | Rocco wants to see if he can trust me with his money. He gave me ten coins for Emil Maurer, the night guard of the wilderness gate, who watches the road while the gang's boats go by on the lake. I hand it over after dark, then tell Rocco it's done. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_StashOwner_Gate_Accepted` | `DialogueFact` | "I'll take it." in `Choice_StashOwner_Gate` (reward: 10 gold) |
| `DialogueFact_GateGuard_Gate_Paid` | `DialogueFact` | "Ten, from Rocco." (`goldCost` 10) in `Choice_GateGuard_Gate` |
| `DialogueFact_GateGuard_Gate_Skimmed` | `DialogueFact` | "Five, from Rocco." (`goldCost` 5) in `Choice_GateGuard_Gate` |
| `DialogueFact_StashOwner_Gate_Clean` | `DialogueFact` | Start node `Start_StashOwner_GateReport_Clean` (honest ending; unlocks `GangNightRun`) |
| `DialogueFact_StashOwner_Gate_Short` | `DialogueFact` | Start node `Start_StashOwner_GateReport_Short` (skim ending) |
| `HourWindowFact_Night_21_06` | `HourWindowFact` | 21 → 6 (Emil at the gate). Pull-only: memory conditions only, never a quest part |
| `DialogueFact_StashOwner_Gate_EmilDead` | `DialogueFact` | Start node `Start_StashOwner_EmilDead` (Emil died before he was paid) |
| `CountFact_GatePayment_Delivered_1` | `CountFact` | 1 of `_Gate_Paid` / `_Gate_Skimmed` |
| `CountFact_GatePayment_Told_1` | `CountFact` | 1 of `_Gate_Clean` / `_Gate_Short` |
| `QuestFact_GatePayment_Started` | `QuestFact` | IsStarted |
| `QuestFact_GatePayment_Completed` | `QuestFact` | IsCompleted |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_CompanyPaper_Completed` | `QuestFact` | Created by `/quests:implement CompanyPaper` |
| `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll`, `DialogueFact_StashOwner_Smuggling_Refused` | `DialogueFact` | `Data/Facts/` (SmugglersTunnel) |
| `DialogueFact_GateGuard_Smuggling_Named` | `DialogueFact` | `Data/Facts/` (SmugglersTunnel, Emil named) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_StashOwner_Gate_Accepted
  entry: "Rocco gave me ten coin for Emil Maurer. After dark, not in the yard. Emil stands at the wilderness gate from nine in the evening until six. It's at the lake end of the camp, beside the gang house."

completedParts:
  - fact:  DialogueFact_StashOwner_Gate_Clean
    entry: "Emil got all ten, and one of Rocco's men saw it. Now Rocco knows I don't steal from him."
  - fact:  DialogueFact_StashOwner_Gate_Short
    entry: "Emil got five, and one of Rocco's men saw it. Rocco let me keep the rest, but I won't carry anything for him again."

failedParts:        # completed wins once it is true
  - fact:  DialogueFact_Warden_Smuggling_Reported
    entry: "I showed Brossard the tunnel. Rocco's coin won't pass through my hands again."
  - fact:  DialogueFact_Warden_Smuggling_ReportedAll
    entry: "I showed Brossard the tunnel. Rocco's coin won't pass through my hands again."
  - fact:  DialogueFact_StashOwner_Smuggling_Refused
    entry: "I told Rocco I'm with the Warden. The errand is off."
  - fact:  KilledFact_StashOwner
    entry: "Rocco is dead. Nobody will ask what became of his coin."
  - fact:  DialogueFact_StashOwner_Gate_EmilDead      # told to Rocco, never KilledFact_GateGuard: Emil may die after he was paid
    entry: "Emil Maurer is dead, so Rocco let me keep the ten coins. Without a man on that gate, he has no more work for me."
```

## Steps

```
steps:
  - title: "Emil's coin"
    description: "Give Emil Maurer his ten coins at the wilderness gate, between nine in the evening and six. The gate is at the lake end of the camp, beside the gang house."
    parts:
      - fact:  CountFact_GatePayment_Delivered_1      # Gate_Paid or Gate_Skimmed
        entry: "Emil Maurer has taken Rocco's coin at the gate."

  - title: "Tell Rocco"
    description: "Tell Rocco that Emil has his coin. By day he stands in front of the gang house on the lake shore, and from six in the evening he's at the gang's fire in Pitside."
    parts:
      - fact:  CountFact_GatePayment_Told_1           # Gate_Clean or Gate_Short; hand-in step, no entry
```

No step reward: the two endings carry the pay.

---

## Quest Dependencies

```
reads:
  - QuestFact_CompanyPaper_Completed: unlocks Rocco's "Got more work?" topic
  - HourWindowFact_Night_21_06: Emil takes the coin only at the gate, at night
read_by:
  - GangNightRun: Mem_StashOwner_Run unlocks on DialogueFact_StashOwner_Gate_Clean (the honest ending, not completion)
edits:
  - SmugglersTunnel / Emil's Smuggling topic (Choice_GateGuard_Smuggling): add the evidence choice below, gated by
    Mem_GateGuard_GatePaid / Mem_GateGuard_GateSkimmed. Record it in docs/World/Quests/SmugglersTunnel.md
```

---

## NPC Involvement

```
npcs:
  - npc: StashOwner (Rocco, npc-003)
    exists: true
    folder: Assets/_Game/Data/NPCs/StashOwner/

    memories:
      - asset: Mem_StashOwner_Gate
        unlock:     [QuestFact_CompanyPaper_Completed]
        invalidate: [DialogueFact_StashOwner_Gate_Accepted, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused, KilledFact_GateGuard]
        dialogue_topic: Gate   # "Got more work?"
        dialogue:
          - NPC: "I might. You brought me the paper, but that doesn't mean I trust you with my coin. So let's find out."
          - NPC (choice prompt): "Emil Maurer keeps the wilderness gate at night. He watches the road while my boats watch the lake, and I pay him five a boat. Two boats this week. Here's ten. Take it to him at the gate after dark, not in the yard where the sergeant can see. Will you?"
          - Player: "I'll take it."  → Text_StashOwner_Gate_Yes  [sets: DialogueFact_StashOwner_Gate_Accepted]  (+10 gold, PlayerRewardSO on the fact)
          - Player: "Not this one."  → END
          - NPC (Yes): "Ten. I counted it, and so will he."

      - asset: Mem_StashOwner_GateReport_Clean
        unlock:     [DialogueFact_GateGuard_Gate_Paid]
        invalidate: [DialogueFact_StashOwner_Gate_Clean, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]   # Company side closes it (added at implementation)
        dialogue_topic: GateReport   # "Emil has his coin."
        # Start node sets DialogueFact_StashOwner_Gate_Clean.
        dialogue:
          - NPC: "One of my men watched you at the gate. You gave Emil all ten, so now I know you don't steal from me. Good. I can't say that of every man I've sent with my coin, newcomer."

      - asset: Mem_StashOwner_GateReport_Short
        unlock:     [DialogueFact_GateGuard_Gate_Skimmed]
        invalidate: [DialogueFact_StashOwner_Gate_Short, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]
        dialogue_topic: GateReport   # "Emil has his coin."
        # Start node sets DialogueFact_StashOwner_Gate_Short.
        dialogue:
          - NPC: "One of my men watched you at the gate. You gave Emil five and kept the other five. Keep them, newcomer, but you've carried my coin for the last time."

      - asset: Mem_StashOwner_EmilDead
        unlock:     [DialogueFact_StashOwner_Gate_Accepted, KilledFact_GateGuard]
        invalidate: [DialogueFact_GateGuard_Gate_Paid, DialogueFact_GateGuard_Gate_Skimmed, DialogueFact_StashOwner_Gate_EmilDead, DialogueFact_StashOwner_Gate_Clean, DialogueFact_StashOwner_Gate_Short, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]
        dialogue_topic: EmilDead   # "Emil is dead."
        # Start node sets DialogueFact_StashOwner_Gate_EmilDead (the quest fails). Kept while the gang shuns the player.
        dialogue:
          - NPC: "Dead. Then nobody on that gate looks the other way for my boats. Keep the ten, newcomer. Without Emil I've nothing more for you."

  - npc: GateGuard (Emil Maurer)
    exists: true
    folder: Assets/_Game/Data/NPCs/GateGuard/
    # Routine: 21–06 at the gateway, 06–14 asleep, 14–21 off duty in the garrison yard.

    memories:
      - asset: Mem_GateGuard_Gate_Day
        unlock:     [DialogueFact_StashOwner_Gate_Accepted]
        invalidate: [DialogueFact_GateGuard_Gate_Paid, DialogueFact_GateGuard_Gate_Skimmed, HourWindowFact_Night_21_06]   # hidden at night
        dialogue_topic: Gate   # "Rocco sent me."
        dialogue:
          - NPC: "Not here, please. Not with the sergeant across the yard. At the gate, after dark."

      - asset: Mem_GateGuard_Gate
        unlock:     [DialogueFact_StashOwner_Gate_Accepted, HourWindowFact_Night_21_06]
        invalidate: [DialogueFact_GateGuard_Gate_Paid, DialogueFact_GateGuard_Gate_Skimmed]
        dialogue_topic: Gate   # "Rocco sent me."
        dialogue:
          - NPC (choice prompt): "From Rocco? Then quickly, please. Before someone comes up the road."
          - Player: "Ten, from Rocco."  → Text_GateGuard_Gate_Paid  [goldCost: 10]  [sets: DialogueFact_GateGuard_Gate_Paid]
          - Player: "Five, from Rocco."  → Text_GateGuard_Gate_Skimmed  [goldCost: 5]  [sets: DialogueFact_GateGuard_Gate_Skimmed]
          - Player: "Not now."  → END
          - NPC (Paid): "Ten. Thank you. That's two boats. Tell him the road was clear. It always is."
          - NPC (Skimmed): "Five? It's five a boat, and there were two... No. I'm sorry, I'm not calling you a liar. I'll take it. I'll ask him myself."

      # Evidence for SmugglersTunnel (edit of the existing Mem_GateGuard_Smuggling chain):
      # Choice_GateGuard_Smuggling gains
      #   - Player: "I handed you Rocco's coin myself."  → Text_GateGuard_Smuggling_Named  [sets: DialogueFact_GateGuard_Smuggling_Named]  [requires: Mem_GateGuard_GatePaid]
      #   - Player: "I handed you Rocco's coin myself."  → Text_GateGuard_Smuggling_Named  [sets: DialogueFact_GateGuard_Smuggling_Named]  [requires: Mem_GateGuard_GateSkimmed]
      # Only one gate can be true, so the two rows never show together.
      - asset: Mem_GateGuard_GatePaid      # gate memory, no start dialogue
        unlock:     [DialogueFact_GateGuard_Gate_Paid]
        invalidate: []
      - asset: Mem_GateGuard_GateSkimmed   # gate memory, no start dialogue
        unlock:     [DialogueFact_GateGuard_Gate_Skimmed]
        invalidate: []
```

The two `Gate` memories of Emil never show together (the day one is closed by the night window the other needs).
Hour-window facts raise no change event: they are re-read each time a dialogue opens, which is all a memory needs.

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted: null   # paid per ending instead, so a skim doesn't earn the full 100
  onDialogue:         # PlayerRewardSO with RewardFactType = Dialogue
    - fact: DialogueFact_StashOwner_Gate_Accepted
      gold: 10        # Emil's money, handed to the player to carry
    - fact: DialogueFact_StashOwner_Gate_Clean
      xp: 100
    - fact: DialogueFact_StashOwner_Gate_Short
      xp: 50          # the skimmer also keeps the 5 they held back
  onFailed: null
```

---

## Implementation Checklist

- [x] Fact assets created — `Data/Facts/`: `DialogueFact_StashOwner_Gate_Accepted` / `_Clean` / `_Short`,
  `DialogueFact_GateGuard_Gate_Paid` / `_Skimmed`, `HourWindowFact_Night_21_06` (21 → 6), `QuestFact_GatePayment_Started` /
  `_Completed`
- [x] QuestSO created — `Assets/_Game/Data/Quests/GatePayment/Quest_GatePayment.asset` (2 steps, 2 completed parts,
  6 failed parts)
- [x] Dialogue chains + memories created
  - `Data/NPCs/StashOwner/Dialogues/Gate/` (`Start_StashOwner_Gate`, `Text_StashOwner_Gate`, `Choice_StashOwner_Gate`,
    `Text_StashOwner_Gate_Yes`), `Dialogues/GateReport/` (`Start_` + `Text_StashOwner_GateReport_Clean` / `_Short`)
  - `Data/NPCs/StashOwner/Memories/Mem_StashOwner_Gate`, `_GateReport_Clean`, `_GateReport_Short` (the two reports also
    close on `Reported` / `ReportedAll` / `Refused`, added at implementation so a player who sided with the Company can't
    complete a failed quest through Rocco)
  - `Data/NPCs/GateGuard/Dialogues/Gate/` (`Start_` + `Text_GateGuard_Gate_Day`, `Start_GateGuard_Gate`,
    `Choice_GateGuard_Gate` with `goldCost` 10 / 5, `Text_GateGuard_Gate_Paid`, `_Skimmed`)
  - `Data/NPCs/GateGuard/Memories/Mem_GateGuard_Gate_Day`, `_Gate`, `_GatePaid`, `_GateSkimmed`
  - Two rows "I handed you Rocco's coin myself." inserted before "Nothing." in `Choice_GateGuard_Smuggling` (indices
    2–3; "Nothing." moved from 2 to 4, so its seen state moves with it)
- [x] PlayerRewardSO assets created — `Data/Rewards/PlayerReward_GatePayment_Coin` (10 gold, on `_Gate_Accepted`),
  `_Clean` (100 XP), `_Short` (50 XP), all dialogue-fact rewards; synced to `Player.prefab`
- [x] Registered — `QuestEventsManager` (synced) and `QuestLogUI._allQuests`
- [x] Emil's and Rocco's `CLAUDE.md` Asset Reference updated; `SmugglersTunnel.md` records the evidence choice
- [x] `quest_report GatePayment` shows no Error / Warning (Info V13: "ten" in the description read as a count; Info V24: killing Rocco leaves it open). Audit: no new issue, all 119 memories clean
