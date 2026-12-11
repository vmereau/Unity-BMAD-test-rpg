# Quest Spec — GatePayment

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/GatePayment.md`
> Design with `/quests:design`, build with `/quests:implement GatePayment`, check with `/quests:audit GatePayment`.
> **Company membership (spec-faction-8-join-the-crew):** every Brann memory and quest failed part below that lists `Reported` /
> `ReportedAll` / `Refused` also lists `FactionMemberFact_Company` (failed entry: "I joined the Company. Brann won't trust a Company man with Edwy's coin."). See
> `CompanyPaper.md` → Side rule. Latched by `DialogueFact_Warden_Audience_Joined` (spec-faction-9: beside it in the memories,
> in its place in the quest's failed part, same entry), which also
> closes the `RA_GangBasement` and run crate legal windows (StartingTown) for anyone who ever joined the Company.

Second gang trust quest (chain: `CompanyPaper` → `GatePayment` → `GangNightRun`). Paper was a test of the player's
hands; this one tests their pockets. Brann gives the newcomer ten coin to carry to Edwy Marl (`GateGuard`), the night
guard of the wilderness gate, paid five a boat to watch the road while the gang's boats go by on the lake. The
player can short Edwy and keep five, like the lie in `WarehouseInventory`: the quest still completes, at half the
XP, but Edwy asks Brann about the rest, and a skimmer never gets the night run (`GangNightRun` unlocks on the honest
ending only). The tunnel then stays reachable the other ways (lockpicks, looted or stolen keys).

Paying Edwy also shows the player one of the accomplices: his `SmugglersTunnel` confrontation gains a choice.

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

None. Gold-cost choices (`ChoiceOption.goldCost`) and hour-window memory conditions exist. The only new data asset is
`HourWindowFact_Night_21_06` (Edwy's gate shift), created by `/quests:implement`.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `GatePayment` (asset `Quest_GatePayment`) |
| `title` | Five a Boat |
| `description` | Brann will trust anyone with paper. Coin is another matter. He's given me ten to carry to Edwy Marl, the night guard of the wilderness gate, who watches the road while the gang's boats go by on the lake. Hand it over after dark, then tell Brann it's done. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_StashOwner_Gate_Accepted` | `DialogueFact` | "I'll take it." in `Choice_StashOwner_Gate` (reward: 10 gold) |
| `DialogueFact_GateGuard_Gate_Paid` | `DialogueFact` | "Ten, from Brann." (`goldCost` 10) in `Choice_GateGuard_Gate` |
| `DialogueFact_GateGuard_Gate_Skimmed` | `DialogueFact` | "Five, from Brann." (`goldCost` 5) in `Choice_GateGuard_Gate` |
| `DialogueFact_StashOwner_Gate_Clean` | `DialogueFact` | Start node `Start_StashOwner_GateReport_Clean` (honest ending; unlocks `GangNightRun`) |
| `DialogueFact_StashOwner_Gate_Short` | `DialogueFact` | Start node `Start_StashOwner_GateReport_Short` (skim ending) |
| `HourWindowFact_Night_21_06` | `HourWindowFact` | 21 → 6 (Edwy at the gate). Pull-only: memory conditions only, never a quest part |
| `QuestFact_GatePayment_Started` | `QuestFact` | IsStarted |
| `QuestFact_GatePayment_Completed` | `QuestFact` | IsCompleted |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_CompanyPaper_Completed` | `QuestFact` | Created by `/quests:implement CompanyPaper` |
| `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll`, `DialogueFact_StashOwner_Smuggling_Refused` | `DialogueFact` | `Data/Facts/` (SmugglersTunnel) |
| `DialogueFact_GateGuard_Smuggling_Named` | `DialogueFact` | `Data/Facts/` (SmugglersTunnel, Edwy named) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_StashOwner_Gate_Accepted
  entry: "Brann gave me ten coin for Edwy Marl at the wilderness gate. After dark, not in the yard."

completedParts:
  - fact:  DialogueFact_StashOwner_Gate_Clean
    entry: "Edwy got his ten, and Brann heard it from him. Money that goes through my hands arrives."
  - fact:  DialogueFact_StashOwner_Gate_Short
    entry: "Edwy got five and went asking Brann about the rest. Brann let me keep it, and that's all I'll get from him."

failedParts:        # completed wins once it is true
  - fact:  DialogueFact_Warden_Smuggling_Reported
    entry: "I showed Voss the tunnel. Brann's coin won't pass through my hands again."
  - fact:  DialogueFact_Warden_Smuggling_ReportedAll
    entry: "I showed Voss the tunnel. Brann's coin won't pass through my hands again."
  - fact:  DialogueFact_StashOwner_Smuggling_Refused
    entry: "I told Brann I'm with the Warden. The errand is off."
  - fact:  KilledFact_StashOwner
    entry: "Brann is dead. Nobody will ask what became of his coin."
```

No steps: the two endings carry the outcome (as `ManagersBottle`).

---

## Quest Dependencies

```
reads:
  - QuestFact_CompanyPaper_Completed: unlocks Brann's "Got more work?" topic
  - HourWindowFact_Night_21_06: Edwy takes the coin only at the gate, at night
read_by:
  - GangNightRun: Mem_StashOwner_Run unlocks on DialogueFact_StashOwner_Gate_Clean (the honest ending, not completion)
edits:
  - SmugglersTunnel / Edwy's Smuggling topic (Choice_GateGuard_Smuggling): add the evidence choice below, gated by
    Mem_GateGuard_GatePaid / Mem_GateGuard_GateSkimmed. Record it in docs/World/Quests/SmugglersTunnel.md
```

---

## NPC Involvement

```
npcs:
  - npc: StashOwner (Brann, npc-003)
    exists: true
    folder: Assets/_Game/Data/NPCs/StashOwner/

    memories:
      - asset: Mem_StashOwner_Gate
        unlock:     [QuestFact_CompanyPaper_Completed]
        invalidate: [DialogueFact_StashOwner_Gate_Accepted, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]
        dialogue_topic: Gate   # "Got more work?"
        dialogue:
          - NPC: "Paper's one thing. Coin's another. A man who carries paper for me might still carry my coin to the wrong pocket."
          - NPC (choice prompt): "Edwy Marl keeps the wilderness gate at night. He watches the road while my boats watch the lake, and I pay him five a boat. Two boats this week. Here's ten. Take it to him at the gate after dark, not in the yard where the sergeant can see. Will you?"
          - Player: "I'll take it."  → Text_StashOwner_Gate_Yes  [sets: DialogueFact_StashOwner_Gate_Accepted]  (+10 gold, PlayerRewardSO on the fact)
          - Player: "Not this one."  → END
          - NPC (Yes): "Ten. I counted it, and so will he."

      - asset: Mem_StashOwner_GateReport_Clean
        unlock:     [DialogueFact_GateGuard_Gate_Paid]
        invalidate: [DialogueFact_StashOwner_Gate_Clean, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]   # Company side closes it (added at implementation)
        dialogue_topic: GateReport   # "Edwy has his coin."
        # Start node sets DialogueFact_StashOwner_Gate_Clean.
        dialogue:
          - NPC: "Edwy came by the fire with his thanks, and his thanks came to ten. Good. Money that goes through your hands arrives. That's rarer than it should be, newcomer."

      - asset: Mem_StashOwner_GateReport_Short
        unlock:     [DialogueFact_GateGuard_Gate_Skimmed]
        invalidate: [DialogueFact_StashOwner_Gate_Short, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]
        dialogue_topic: GateReport   # "Edwy has his coin."
        # Start node sets DialogueFact_StashOwner_Gate_Short.
        dialogue:
          - NPC: "Edwy came by the fire asking where the other five went. I told him the road takes a toll. Keep the five, newcomer. You've earned exactly that much from me, and not a coin more."

  - npc: GateGuard (Edwy Marl)
    exists: true
    folder: Assets/_Game/Data/NPCs/GateGuard/
    # Routine: 21–06 at the gateway, 06–14 asleep, 14–21 off duty in the garrison yard.

    memories:
      - asset: Mem_GateGuard_Gate_Day
        unlock:     [DialogueFact_StashOwner_Gate_Accepted]
        invalidate: [DialogueFact_GateGuard_Gate_Paid, DialogueFact_GateGuard_Gate_Skimmed, HourWindowFact_Night_21_06]   # hidden at night
        dialogue_topic: Gate   # "Brann sent me."
        dialogue:
          - NPC: "Not here, please. Not with the sergeant across the yard. At the gate, after dark."

      - asset: Mem_GateGuard_Gate
        unlock:     [DialogueFact_StashOwner_Gate_Accepted, HourWindowFact_Night_21_06]
        invalidate: [DialogueFact_GateGuard_Gate_Paid, DialogueFact_GateGuard_Gate_Skimmed]
        dialogue_topic: Gate   # "Brann sent me."
        dialogue:
          - NPC (choice prompt): "From Brann? Then quickly, please. Before someone comes up the road."
          - Player: "Ten, from Brann."  → Text_GateGuard_Gate_Paid  [goldCost: 10]  [sets: DialogueFact_GateGuard_Gate_Paid]
          - Player: "Five, from Brann."  → Text_GateGuard_Gate_Skimmed  [goldCost: 5]  [sets: DialogueFact_GateGuard_Gate_Skimmed]
          - Player: "Not now."  → END
          - NPC (Paid): "Ten. Thank you. That's two boats. Tell him the road was clear. It always is."
          - NPC (Skimmed): "Five? It's five a boat, and there were two... No. I'm sorry, I'm not calling you a liar. I'll take it. I'll ask him myself."

      # Evidence for SmugglersTunnel (edit of the existing Mem_GateGuard_Smuggling chain):
      # Choice_GateGuard_Smuggling gains
      #   - Player: "I handed you Brann's coin myself."  → Text_GateGuard_Smuggling_Named  [sets: DialogueFact_GateGuard_Smuggling_Named]  [requires: Mem_GateGuard_GatePaid]
      #   - Player: "I handed you Brann's coin myself."  → Text_GateGuard_Smuggling_Named  [sets: DialogueFact_GateGuard_Smuggling_Named]  [requires: Mem_GateGuard_GateSkimmed]
      # Only one gate can be true, so the two rows never show together.
      - asset: Mem_GateGuard_GatePaid      # gate memory, no start dialogue
        unlock:     [DialogueFact_GateGuard_Gate_Paid]
        invalidate: []
      - asset: Mem_GateGuard_GateSkimmed   # gate memory, no start dialogue
        unlock:     [DialogueFact_GateGuard_Gate_Skimmed]
        invalidate: []
```

The two `Gate` memories of Edwy never show together (the day one is closed by the night window the other needs).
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
      gold: 10        # Edwy's money, handed to the player to carry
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
- [x] QuestSO created — `Assets/_Game/Data/Quests/GatePayment/Quest_GatePayment.asset` (no steps, 2 completed parts,
  3 failed parts)
- [x] Dialogue chains + memories created
  - `Data/NPCs/StashOwner/Dialogues/Gate/` (`Start_StashOwner_Gate`, `Text_StashOwner_Gate`, `Choice_StashOwner_Gate`,
    `Text_StashOwner_Gate_Yes`), `Dialogues/GateReport/` (`Start_` + `Text_StashOwner_GateReport_Clean` / `_Short`)
  - `Data/NPCs/StashOwner/Memories/Mem_StashOwner_Gate`, `_GateReport_Clean`, `_GateReport_Short` (the two reports also
    close on `Reported` / `ReportedAll` / `Refused`, added at implementation so a player who sided with the Company can't
    complete a failed quest through Brann)
  - `Data/NPCs/GateGuard/Dialogues/Gate/` (`Start_` + `Text_GateGuard_Gate_Day`, `Start_GateGuard_Gate`,
    `Choice_GateGuard_Gate` with `goldCost` 10 / 5, `Text_GateGuard_Gate_Paid`, `_Skimmed`)
  - `Data/NPCs/GateGuard/Memories/Mem_GateGuard_Gate_Day`, `_Gate`, `_GatePaid`, `_GateSkimmed`
  - Two rows "I handed you Brann's coin myself." inserted before "Nothing." in `Choice_GateGuard_Smuggling` (indices
    2–3; "Nothing." moved from 2 to 4, so its seen state moves with it)
- [x] PlayerRewardSO assets created — `Data/Rewards/PlayerReward_GatePayment_Coin` (10 gold, on `_Gate_Accepted`),
  `_Clean` (100 XP), `_Short` (50 XP), all dialogue-fact rewards; synced to `Player.prefab`
- [x] Registered — `QuestEventsManager` (synced) and `QuestLogUI._allQuests`
- [x] Edwy's and Brann's `CLAUDE.md` Asset Reference updated; `SmugglersTunnel.md` records the evidence choice
- [x] `quest_report GatePayment` shows no Error / Warning (Info V13: "ten" in the description read as a count, there
  are no steps; Info V24: killing Brann leaves it open). Audit: no new issue, all 119 memories clean
