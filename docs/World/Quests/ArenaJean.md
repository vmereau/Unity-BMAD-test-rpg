# Quest Spec — ArenaJean

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/ArenaJean.md`
> Design with `/quests:design`, build with `/quests:implement ArenaJean`, check with `/quests:audit ArenaJean`.

One fight of the arena ladder (spec-arena-fights-6-full-ladder; rules: `Assets/_Game/Scripts/World/Arena/CLAUDE.md`).
Florian offers Jean only once his rung is reached (`ArenaRungReachedFact_Jean`: the last fight won and its purse claimed), after the player has picked "Understood." at the end of his "Who are you?" (`DialogueFact_Silas_Introduced`), and only 19:00–23:00. The quest starts when the
player pays the fee (30 g), completes on the knockout win (`WorldFact_Arena_Won_Jean`, set by `ArenaMatch`), and pays
150 XP once. A loss or a forfeit leaves it open: the player signs up again, paying again
(Florian's `SignUpAgain` topic, which says the last fee is gone). Eleven striking before the fight costs the fee too. A man dead before his fight is
never offered (Florian's one-shot `Mem_Silas_Dead_Jean` line stands in for it), so his quest never starts; if he dies after
the fee was paid, the quest fails. The purse (80 g) is Florian's one-shot topic `Mem_Silas_Purse_Jean`, not a quest reward.
No steps: the start entry tells the player what to do, and a step on the won fact would toast twice with the completion.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ArenaJean` (asset `Quest_ArenaJean`) |
| `title` | The Old Fighter |
| `description` | Jean has fought in the pit for years and gives nothing away. I paid Florian thirty to face him. A win pays eighty. |
| `giver` | Florian |

---

## Facts

### To create

None (created with the arena data of spec-arena-fights-6-full-ladder).

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_Silas_SignUp_Jean_Paid` | `DialogueFact` | `Assets/_Game/Data/Facts/` — the pay choice of `Choice_Silas_SignUp_Jean` |
| `WorldFact_Arena_Won_Jean` | `WorldFact` | `Assets/_Game/Data/Arena/` — set by `ArenaMatch` on the win |
| `KilledFact_Jean` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |
| `KilledFact_Silas` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Silas_SignUp_Jean_Paid
  entry: "I paid Florian thirty to fight Jean. He waits behind his guard and lets the other man tire himself out. I'll have to break that guard to beat him. We fight in the pit by the lake, past Pitside, between seven and eleven at night. If I lose, or if eleven comes before we fight, I have to pay Florian again."

completedParts:
  - fact:  WorldFact_Arena_Won_Jean
    entry: "I put Jean down in the pit. He's been fighting here for years, and tonight I was better. Florian owes me eighty. He's at the pit's gate until eleven, and by the fire outside it in the daytime."

failedParts:
  - fact:  KilledFact_Jean
    entry: "Jean is dead. The fight is off, and Florian keeps my thirty."
  - fact:  KilledFact_Silas
    entry: "Florian is dead. No one is left to keep the book or pay the purse."
```

---

## Steps

None.

---

## Quest Dependencies

```
reads: []
read_by:
  - Mem_Silas_Purse_Jean: unlocks on WorldFact_Arena_Won_Jean (the purse)
  - Mem_Jean_Respect: closes on WorldFact_Arena_Won_Jean; Mem_Jean_Beaten unlocks on it (and opens his teaching)
```

---

## NPC Involvement

```
npcs:
  - npc: Silas
    exists: true
    folder: Assets/_Game/Data/NPCs/Silas/
    memories:
      - asset: Mem_Silas_SignUp_Jean
        unlock:     [HourWindowFact_Arena_19_23, ArenaRungReachedFact_Jean, DialogueFact_Silas_Introduced]
        invalidate: [WorldFact_Arena_SignedUp, WorldFact_Arena_Won_Jean, KilledFact_Jean, DialogueFact_Silas_SignUp_Jean_Paid]
        dialogue_topic: SignUp_Jean   # pay choice sets DialogueFact_Silas_SignUp_Jean_Paid, goldCost 30
      - asset: Mem_Silas_SignUpAgain_Jean   # every sign-up after the first: same unlocks + the Paid fact, same fee and signal, says the last fee is gone
      - asset: Mem_Silas_Purse_Jean
      - asset: Mem_Silas_Dead_Jean
  - npc: Jean
    exists: true
    folder: Assets/_Game/Data/NPCs/Jean/
    memories:
      - asset: Mem_Jean_Fight      # unlock WorldFact_Arena_SignedUp_Jean + BareHandedFact_Player
      - asset: Mem_Jean_NotReady   # unlock WorldFact_Arena_SignedUp_Jean; invalidate BareHandedFact_Player
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 150
    lp: 0
    gold: 0      # the purse is Florian's topic (PlayerReward_Arena_Purse_Jean)
    stats: []
  onFailed: null
```

---

## Implementation Checklist

- [x] QuestSO created — `Assets/_Game/Data/Quests/ArenaJean/Quest_ArenaJean.asset` (giver Florian, no steps)
- [x] PlayerRewardSO — `Assets/_Game/Data/Rewards/PlayerReward_ArenaJean_Completed.asset` (`QuestFact_ArenaJean_Completed`, synced to `Player.prefab`)
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `quest_report ArenaJean` shows no Error / Warning. The won fact's setter is listed as `[Arena]` (`ArenaFightSO`, Quest Explorer)
