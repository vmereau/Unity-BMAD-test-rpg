# Quest Spec — ArenaEbb

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/ArenaEbb.md`
> Design with `/quests:design`, build with `/quests:implement ArenaEbb`, check with `/quests:audit ArenaEbb`.

One fight of the arena ladder (spec-arena-fights-6-full-ladder; rules: `Assets/_Game/Scripts/World/Arena/CLAUDE.md`).
Florian offers Nando only once his rung is reached (`ArenaRungReachedFact_Ebb`: the last fight won and its purse claimed), after the player has picked "Understood." at the end of his "Who are you?" (`DialogueFact_Silas_Introduced`), and only 19:00–23:00. The quest starts when the
player pays the fee (10 g), completes on the knockout win (`WorldFact_Arena_Won_Ebb`, set by `ArenaMatch`), and pays
50 XP once. A loss or a forfeit leaves it open: the player signs up again, paying again
(Florian's `SignUpAgain` topic, which says the last fee is gone). Eleven striking before the fight costs the fee too. A man dead before his fight is
never offered (Florian's one-shot `Mem_Silas_Dead_Ebb` line stands in for it), so his quest never starts; if he dies after
the fee was paid, the quest fails. The purse (25 g) is Florian's one-shot topic `Mem_Silas_Purse_Ebb`, not a quest reward.
No steps: the start entry tells the player what to do, and a step on the won fact would toast twice with the completion.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ArenaEbb` (asset `Quest_ArenaEbb`) |
| `title` | Ten in the Box |
| `description` | Florian runs the fight pit for the Kingpin. I paid him ten to fight Nando, a porter off the quay who fights because he owes money. Knock him out in the ring and Florian pays twenty-five. |
| `giver` | Florian |

---

## Facts

### To create

None (created with the arena data of spec-arena-fights-6-full-ladder).

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_Silas_SignUp_Ebb_Paid` | `DialogueFact` | `Assets/_Game/Data/Facts/` — the pay choice of `Choice_Silas_SignUp_Ebb` |
| `WorldFact_Arena_Won_Ebb` | `WorldFact` | `Assets/_Game/Data/Arena/` — set by `ArenaMatch` on the win |
| `KilledFact_Ebb` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |
| `KilledFact_Silas` | `KilledFact` | `Assets/_Game/Data/Enemies/StartingTown/Generic/` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Silas_SignUp_Ebb_Paid
  entry: "I paid Florian ten to fight Nando in the pit. It's by the lake, at the east end of the camp, past Pitside. Fists only: no armor, no weapon. Between seven and eleven at night I talk to Nando in the ring and we fight. If I lose, or if eleven comes before we fight, I have to pay Florian again."

completedParts:
  - fact:  WorldFact_Arena_Won_Ebb
    entry: "I knocked Nando out in the pit. Florian owes me twenty-five. He's at the pit's gate until eleven, and by the fire outside it in the daytime."

failedParts:
  - fact:  KilledFact_Ebb
    entry: "Nando is dead. The fight is off, and Florian keeps my ten."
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
  - Mem_Silas_Purse_Ebb: unlocks on WorldFact_Arena_Won_Ebb (the purse)
  - Mem_Ebb_Greeting: closes on WorldFact_Arena_Won_Ebb; Mem_Ebb_GreetingFriend stands in once he has his ten back
```

---

## NPC Involvement

```
npcs:
  - npc: Silas
    exists: true
    folder: Assets/_Game/Data/NPCs/Silas/
    memories:
      - asset: Mem_Silas_SignUp_Ebb
        unlock:     [HourWindowFact_Arena_19_23, ArenaRungReachedFact_Ebb, DialogueFact_Silas_Introduced]
        invalidate: [WorldFact_Arena_SignedUp, WorldFact_Arena_Won_Ebb, KilledFact_Ebb, DialogueFact_Silas_SignUp_Ebb_Paid]
        dialogue_topic: SignUp_Ebb   # pay choice sets DialogueFact_Silas_SignUp_Ebb_Paid, goldCost 10
      - asset: Mem_Silas_SignUpAgain_Ebb   # every sign-up after the first: same unlocks + the Paid fact, same fee and signal, says the last fee is gone
      - asset: Mem_Silas_Purse_Ebb
      - asset: Mem_Silas_Dead_Ebb
  - npc: Ebb
    exists: true
    folder: Assets/_Game/Data/NPCs/Ebb/
    memories:
      - asset: Mem_Ebb_Fight      # unlock WorldFact_Arena_SignedUp_Ebb + BareHandedFact_Player
      - asset: Mem_Ebb_NotReady   # unlock WorldFact_Arena_SignedUp_Ebb; invalidate BareHandedFact_Player
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 50
    lp: 0
    gold: 0      # the purse is Florian's topic (PlayerReward_Arena_Purse_Ebb)
    stats: []
  onFailed: null
```

---

## Implementation Checklist

- [x] QuestSO created — `Assets/_Game/Data/Quests/ArenaEbb/Quest_ArenaEbb.asset` (giver Florian, no steps)
- [x] PlayerRewardSO — `Assets/_Game/Data/Rewards/PlayerReward_ArenaEbb_Completed.asset` (`QuestFact_ArenaEbb_Completed`, synced to `Player.prefab`)
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `quest_report ArenaEbb` shows no Error / Warning (Info V13 only: "ten" / "twenty-five" in the description read as counts, as in GatePayment). The won fact's setter is listed as `[Arena]` (`ArenaFightSO`, Quest Explorer)
