# Quest Spec — ArenaCassius

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/ArenaCassius.md`
> Design with `/quests:design`, build with `/quests:implement ArenaCassius`, check with `/quests:audit ArenaCassius`.

One fight of the arena ladder (spec-arena-fights-6-full-ladder; rules: `Assets/_Game/Scripts/World/Arena/CLAUDE.md`).
Florian offers Cesare only once his rung is reached (`ArenaRungReachedFact_Cassius`: the last fight won and its purse claimed), after the player has picked "Understood." at the end of his "Who are you?" (`DialogueFact_Silas_Introduced`), and only 19:00–23:00. The quest starts when the
player pays the fee (50 g), completes on the knockout win (`WorldFact_Arena_Won_Cassius`, set by `ArenaMatch`), and pays
250 XP once. A loss or a forfeit leaves it open: the player signs up again, paying again
(Florian's `SignUpAgain` topic, which says the last fee is gone). Eleven striking before the fight costs the fee too. A man dead before his fight is
never offered (Florian's one-shot `Mem_Silas_Dead_Cassius` line stands in for it), so his quest never starts; if he dies after
the fee was paid, the quest fails. The purse (150 g) is Florian's one-shot topic `Mem_Silas_Purse_Cassius`, not a quest reward.
No steps: the start entry tells the player what to do, and a step on the won fact would toast twice with the completion.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ArenaCassius` (asset `Quest_ArenaCassius`) |
| `title` | The Champion |
| `description` | One name is left in Florian's book: Cesare, the Kingpin's champion. I paid fifty to fight him. Beat him and the pit has a new champion, and Florian pays a hundred and fifty. |
| `giver` | Florian |

---

## Facts

### To create

None (created with the arena data of spec-arena-fights-6-full-ladder).

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_Silas_SignUp_Cassius_Paid` | `DialogueFact` | `Assets/_Game/Data/Facts/` — the pay choice of `Choice_Silas_SignUp_Cassius` |
| `WorldFact_Arena_Won_Cassius` | `WorldFact` | `Assets/_Game/Data/Arena/` — set by `ArenaMatch` on the win |
| `KilledFact_Cassius` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |
| `KilledFact_Silas` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Silas_SignUp_Cassius_Paid
  entry: "I paid Florian fifty to fight Cesare, the Kingpin's champion. They say he kicks, he takes a potion when he's hurt, and he's on you the moment you step back. If I back off, I lose. We fight in the pit by the lake, past Pitside, between seven and eleven at night. If I lose, or if eleven comes before we fight, I have to pay Florian again."

completedParts:
  - fact:  WorldFact_Arena_Won_Cassius
    entry: "Cesare is on his back in the dirt and the whole pit saw it. I'm the champion now. Florian owes me a hundred and fifty. He's at the pit's gate until eleven, and by the fire outside it in the daytime."

failedParts:
  - fact:  KilledFact_Cassius
    entry: "Cesare is dead. The pit has no champion left to beat, and Florian keeps my fifty."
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
  - Mem_Silas_Purse_Cassius: unlocks on WorldFact_Arena_Won_Cassius (the purse)
  - Mem_Cassius_Greeting: closes on WorldFact_Arena_Won_Cassius; Mem_Cassius_Beaten unlocks on it, after his Champion line
  - Mem_Cassius_Champion, Mem_Cook_Champion, Mem_Ebb_Champion_Repaid, Mem_Ebb_Champion_ToldOff, Mem_Gorm_Champion, Mem_Jean_Champion, Mem_TentMate_Champion: one-shot lines about the new champion
```

---

## NPC Involvement

```
npcs:
  - npc: Silas
    exists: true
    folder: Assets/_Game/Data/NPCs/Silas/
    memories:
      - asset: Mem_Silas_SignUp_Cassius
        unlock:     [HourWindowFact_Arena_19_23, ArenaRungReachedFact_Cassius, DialogueFact_Silas_Introduced]
        invalidate: [WorldFact_Arena_SignedUp, WorldFact_Arena_Won_Cassius, KilledFact_Cassius, DialogueFact_Silas_SignUp_Cassius_Paid]
        dialogue_topic: SignUp_Cassius   # pay choice sets DialogueFact_Silas_SignUp_Cassius_Paid, goldCost 50
      - asset: Mem_Silas_SignUpAgain_Cassius   # every sign-up after the first: same unlocks + the Paid fact, same fee and signal, says the last fee is gone
      - asset: Mem_Silas_Purse_Cassius
      - asset: Mem_Silas_Dead_Cassius
  - npc: Cassius
    exists: true
    folder: Assets/_Game/Data/NPCs/Cassius/
    memories:
      - asset: Mem_Cassius_Fight      # unlock WorldFact_Arena_SignedUp_Cassius + BareHandedFact_Player
      - asset: Mem_Cassius_NotReady   # unlock WorldFact_Arena_SignedUp_Cassius; invalidate BareHandedFact_Player
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 250
    lp: 0
    gold: 0      # the purse is Florian's topic (PlayerReward_Arena_Purse_Cassius)
    stats: []
  onFailed: null
```

---

## Implementation Checklist

- [x] QuestSO created — `Assets/_Game/Data/Quests/ArenaCassius/Quest_ArenaCassius.asset` (giver Florian, no steps)
- [x] PlayerRewardSO — `Assets/_Game/Data/Rewards/PlayerReward_ArenaCassius_Completed.asset` (`QuestFact_ArenaCassius_Completed`, synced to `Player.prefab`)
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `quest_report ArenaCassius` shows no Error / Warning. The won fact's setter is listed as `[Arena]` (`ArenaFightSO`, Quest Explorer)
