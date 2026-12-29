# Quest Spec — ArenaGorm

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/ArenaGorm.md`
> Design with `/quests:design`, build with `/quests:implement ArenaGorm`, check with `/quests:audit ArenaGorm`.

One fight of the arena ladder (spec-arena-fights-6-full-ladder; rules: `Assets/_Game/Scripts/World/Arena/CLAUDE.md`).
Florian offers Gregor only once his rung is reached (`ArenaRungReachedFact_Gorm`: the last fight won and its purse claimed), after the player has picked "Understood." at the end of his "Who are you?" (`DialogueFact_Silas_Introduced`), and only 19:00–23:00. The quest starts when the
player pays the fee (20 g), completes on the knockout win (`WorldFact_Arena_Won_Gorm`, set by `ArenaMatch`), and pays
100 XP once. A loss or a forfeit leaves it open: the player signs up again, paying again
(Florian's `SignUpAgain` topic, which says the last fee is gone). Eleven striking before the fight costs the fee too. A man dead before his fight is
never offered (Florian's one-shot `Mem_Silas_Dead_Gorm` line stands in for it), so his quest never starts; if he dies after
the fee was paid, the quest fails. The purse (50 g) is Florian's one-shot topic `Mem_Silas_Purse_Gorm`, not a quest reward.
No steps: the start entry tells the player what to do, and a step on the won fact would toast twice with the completion.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ArenaGorm` (asset `Quest_ArenaGorm`) |
| `title` | Softer Than Stone |
| `description` | Next in Florian's book is Gregor, a quarryman whose blows break a man's guard. I paid twenty to fight him. A win pays fifty. |
| `giver` | Florian |

---

## Facts

### To create

None (created with the arena data of spec-arena-fights-6-full-ladder).

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_Silas_SignUp_Gorm_Paid` | `DialogueFact` | `Assets/_Game/Data/Facts/` — the pay choice of `Choice_Silas_SignUp_Gorm` |
| `WorldFact_Arena_Won_Gorm` | `WorldFact` | `Assets/_Game/Data/Arena/` — set by `ArenaMatch` on the win |
| `KilledFact_Gorm` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |
| `KilledFact_Silas` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Silas_SignUp_Gorm_Paid
  entry: "I paid Florian twenty to fight Gregor, the quarryman. They say his blows go straight through a guard, so I'd better not stand there and block. Same rules: fists only, in the pit by the lake, past Pitside, between seven and eleven at night. If I lose, or if eleven comes before we fight, I have to pay Florian again."

completedParts:
  - fact:  WorldFact_Arena_Won_Gorm
    entry: "Gregor is down. I kept out of the way of his hands and he went over like a felled tree. Florian owes me fifty. He's at the pit's gate until eleven, and by the fire outside it in the daytime."

failedParts:
  - fact:  KilledFact_Gorm
    entry: "Gregor is dead. The fight is off, and Florian keeps my twenty."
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
  - Mem_Silas_Purse_Gorm: unlocks on WorldFact_Arena_Won_Gorm (the purse)
  - Mem_Gorm_Greeting: closes on WorldFact_Arena_Won_Gorm; Mem_Gorm_Beaten unlocks on it
```

---

## NPC Involvement

```
npcs:
  - npc: Silas
    exists: true
    folder: Assets/_Game/Data/NPCs/Silas/
    memories:
      - asset: Mem_Silas_SignUp_Gorm
        unlock:     [HourWindowFact_Arena_19_23, ArenaRungReachedFact_Gorm, DialogueFact_Silas_Introduced]
        invalidate: [WorldFact_Arena_SignedUp, WorldFact_Arena_Won_Gorm, KilledFact_Gorm, DialogueFact_Silas_SignUp_Gorm_Paid]
        dialogue_topic: SignUp_Gorm   # pay choice sets DialogueFact_Silas_SignUp_Gorm_Paid, goldCost 20
      - asset: Mem_Silas_SignUpAgain_Gorm   # every sign-up after the first: same unlocks + the Paid fact, same fee and signal, says the last fee is gone
      - asset: Mem_Silas_Purse_Gorm
      - asset: Mem_Silas_Dead_Gorm
  - npc: Gorm
    exists: true
    folder: Assets/_Game/Data/NPCs/Gorm/
    memories:
      - asset: Mem_Gorm_Fight      # unlock WorldFact_Arena_SignedUp_Gorm + BareHandedFact_Player
      - asset: Mem_Gorm_NotReady   # unlock WorldFact_Arena_SignedUp_Gorm; invalidate BareHandedFact_Player
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 100
    lp: 0
    gold: 0      # the purse is Florian's topic (PlayerReward_Arena_Purse_Gorm)
    stats: []
  onFailed: null
```

---

## Implementation Checklist

- [x] QuestSO created — `Assets/_Game/Data/Quests/ArenaGorm/Quest_ArenaGorm.asset` (giver Florian, no steps)
- [x] PlayerRewardSO — `Assets/_Game/Data/Rewards/PlayerReward_ArenaGorm_Completed.asset` (`QuestFact_ArenaGorm_Completed`, synced to `Player.prefab`)
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `quest_report ArenaGorm` shows no Error / Warning. The won fact's setter is listed as `[Arena]` (`ArenaFightSO`, Quest Explorer)
