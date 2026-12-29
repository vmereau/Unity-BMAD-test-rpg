# Quest Spec — OtherEndOfTheSaw

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/OtherEndOfTheSaw.md`
> Design with `/quests:design`, build with `/quests:implement OtherEndOfTheSaw`, check with `/quests:audit OtherEndOfTheSaw`.
> Path: one of the eight favours of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`).

The big saw of the timber yard takes two men, one on top of the stage and one underneath. Remi has crushed his hand and hides
it. If the planks aren't cut, he goes to the Wretches' Corner. The player takes his end of the saw for an afternoon. It's
the favour where the player simply works for someone else, and it gives the first hint of the men "moved up to the fort".

## Story beats

1. **Sylvain**, a sawyer, explains why nobody works the big saw, and asks for help.
2. **Remi** (optional) sits on the log by the shelter with his hand in his shirt. The doctor's house is a few steps away, and
   he won't go there: men who see the doctor are written down, then moved up to the fort.
3. **The work.** Four hours under the saw: a fade to black, the sound of the saw, and the afternoon is gone.
4. **Afterwards** Sylvain thanks the player, or pays them his last six coins if they asked for them.

| Ending | Reward | Counts as a favour |
|---|---|---|
| Worked for nothing | 50 XP | Yes |
| Worked for their six coins | 50 XP and 6 gold | No |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `OtherEndOfTheSaw` |
| `title` | The Other End of the Saw |
| `giver` | Sylvain |
| `description` | The big saw at the timber yard needs two men, and Remi has crushed his hand. If the planks aren't cut before the Company counts them, he'll be sent to the Wretches' Corner. Sylvain needs somebody to take the other end for an afternoon. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Piers_Saw_Accepted` | `DialogueFact` | "I'll take his end." picked: starts the quest |
| `DialogueFact_Piers_Saw_AskedCoins` | `DialogueFact` | "I'll do it for your six coins." picked |
| `WorldFact_Saw_PlanksCut` | `WorldFact` | The afternoon's work is done (set by P2, at the black of the fade) |
| `DialogueFact_Piers_Saw_Thanked` | `DialogueFact` | Sylvain thanked the player. **The favour's credit** |
| `DialogueFact_Piers_Saw_PaidHeard` | `DialogueFact` | Sylvain paid the six coins |
| `DialogueFact_Emmet_Hand_Heard` | `DialogueFact` | Remi talked about his hand |
| `DialogueFact_Emmet_SawAfter_Heard` | `DialogueFact` | Either of Remi's closing lines played |
| `HourWindowFact_Day_07_15` | `HourWindowFact` | True from 07:00 to 15:00 |
| `ElapsedFact_Saw_PlanksCut_72h` | `ElapsedFact` | Three days after the work: Remi's hand is well enough to work again |
| `WorldFact_Hobb_SawThanks_Played` | `WorldFact` | Hobb's line has played (talk opener) |
| `Signal_Saw_Start` | `DialogueSignalSO` | "Let's start." picked: starts the work (P2) |
| `QuestFact_OtherEndOfTheSaw_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `HourWindowFact_Day_06_19` | `HourWindowFact` | Sylvain's offer and Remi's hand: only while they are in the yard |
| `KilledFact_CampWorker_Timber5` | `KilledFact` | Sylvain dead |
| `KilledFact_CampWorker_Timber4` | `KilledFact` | Remi dead |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Piers_Saw_Accepted
  entry: "Remi crushed his hand, and the big saw needs two men. If the planks aren't cut, he goes to the Corner. I told Sylvain I'd take the other end."

completedParts:
  - fact:  DialogueFact_Piers_Saw_Thanked
    entry: "We cut the planks. I still have sawdust in my ears, and Remi keeps his place."
  - fact:  DialogueFact_Piers_Saw_PaidHeard
    entry: "We cut the planks. Remi keeps his place, and I took the last six coins the two of them had."

failedParts:
  - fact:  KilledFact_CampWorker_Timber5
    entry: "Sylvain is dead. There's nobody left to work the saw with."
  - fact:  KilledFact_CampWorker_Timber4
    entry: "Remi is dead. Nobody needs to keep his place any more."
```

---

## Steps

```
steps:
  - title: "An afternoon's work"
    description: "Tell Sylvain when I'm ready to saw. He's in the timber yard: through the inner gate, then right, by the wood gate. He starts between seven in the morning and three."
    parts:
      - fact:  WorldFact_Saw_PlanksCut
        entry: "Four hours under the saw. We cut every plank they owed."
```

---

## Quest Dependencies

```
reads:   none. The favour is offered from the start of the game.
read_by:
  - the favour count (four of eight): counts on DialogueFact_Piers_Saw_Thanked
  - Hobb's talk opener (below)
  - the fort investigation ("Lighter work"): Remi's fear is what Lambert's part of it explains
```

---

## NPC Involvement

```
npcs:
  - npc: Piers
    exists: partly (nameless `CampWorker_Timber5`: scene instance, head, routine and purse exist; no sheet, no dialogue)
    identity_notes: "Sawyer of the timber yard, 40s. Loyal to Remi, worried about him, dry humour. Works the top of the saw. No faction."

    memories:
      - asset: Mem_Piers_Saw
        unlock:     [HourWindowFact_Day_06_19]        # while both men are in the yard
        invalidate: [DialogueFact_Piers_Saw_Accepted, KilledFact_CampWorker_Timber4]
        dialogue_topic: Saw
        dialogue:
          - Player: "Why is nobody working the big saw?"
          - NPC: "Because it takes two men, one on top and one underneath. Remi is my other man, and he crushed his hand under a log. He can't hold a cup with it, let alone a saw."
          - NPC (choice prompt): "We owe the Company forty planks. If they count before we've cut them, they'll find out about his hand and send him to the Wretches' Corner. Would you take his end?"
          - Player: "I'll take his end."                 → A  [sets: DialogueFact_Piers_Saw_Accepted]
          - Player: "Why doesn't he see the doctor?"     → B, then back to the choice
          - Player: "What does it pay?"                  → C, then back to the choice
          - Player: "Not now."                           → END
          # A: NPC: "Thank you! It takes about four hours. Come between seven in the morning and three, and tell me when you're ready."
          # B: NPC: "He won't go. He's afraid of what happens after. Ask him yourself, he's sitting on the log over there."
          # C: NPC: "Nothing. We have six coins between the two of us, and that's our food for the week."

      - asset: Mem_Piers_SawReady
        unlock:     [DialogueFact_Piers_Saw_Accepted, HourWindowFact_Day_07_15]
        invalidate: [WorldFact_Saw_PlanksCut]
        dialogue_topic: SawReady
        dialogue:
          - Player: "I'm ready to saw."
          - NPC (choice prompt): "Good. I'm on top, you're underneath. Pull when I say pull, and shut your eyes when the sawdust comes down."
          - Player: "Let's start."                       → closes, the work begins  [signal: Signal_Saw_Start]
          - Player: "I'll do it for your six coins."     → D  [sets: DialogueFact_Piers_Saw_AskedCoins; hidden once set]
          - Player: "Not yet."                           → END
          # D: NPC (choice prompt): "That's our food for the week. All right, you'll have it when we're done. Remi needs his place more than we need supper."
          #    Player: "Let's start."  → closes, the work begins  [signal: Signal_Saw_Start]

      - asset: Mem_Piers_SawLater
        unlock:     [DialogueFact_Piers_Saw_Accepted]
        invalidate: [HourWindowFact_Day_07_15, WorldFact_Saw_PlanksCut]
        dialogue_topic: SawReady
        dialogue:
          - Player: "I'm ready to saw."
          - NPC: "Not at this hour. It takes four hours, and we need the light. Come between seven in the morning and three."

      # Opens by itself when the picture comes back (P2). Also a normal topic, in case it was cut short.
      - asset: Mem_Piers_SawThanks
        unlock:     [WorldFact_Saw_PlanksCut]
        invalidate: [DialogueFact_Piers_Saw_Thanked, DialogueFact_Piers_Saw_AskedCoins]
        dialogue_topic: SawDone
        dialogue:
          - Player: "That was the last plank."
          - NPC: "Forty planks! You worked for four hours for a man you hardly know, and Remi keeps his place because of it. Thank you. You've got sawdust in your ears, by the way."   [sets: DialogueFact_Piers_Saw_Thanked]
      - asset: Mem_Piers_SawPaid
        unlock:     [WorldFact_Saw_PlanksCut, DialogueFact_Piers_Saw_AskedCoins]
        invalidate: [DialogueFact_Piers_Saw_PaidHeard]
        dialogue_topic: SawDone
        dialogue:
          - Player: "That was the last plank."
          - NPC: "Forty planks. Here are your six coins. Remi keeps his place, so I won't complain. But the two of us will be hungry this week."   [sets: DialogueFact_Piers_Saw_PaidHeard; gives 6 gold]

  - npc: Emmet
    exists: partly (nameless `CampWorker_Timber4`: scene instance, head, routine and purse exist; no sheet, no dialogue)
    identity_notes: "Sawyer of the timber yard, 30s. Two broken fingers, hidden in his shirt. Quiet, proud, frightened of the doctor's list. No faction."

    memories:
      - asset: Mem_Emmet_Hand
        unlock:     [DialogueFact_Piers_Saw_Accepted, HourWindowFact_Day_06_19]        # the doctor's house is "right there" only from the yard
        invalidate: [DialogueFact_Emmet_Hand_Heard, WorldFact_Saw_PlanksCut]
        dialogue_topic: Hand
        dialogue:
          - Player: "Sylvain told me about your hand."
          - NPC (choice prompt): "Then please don't tell anyone else. Two of my fingers are broken."
          - Player: "The doctor's house is right there."       → E  [sets: DialogueFact_Emmet_Hand_Heard]
          - Player: "I'm taking your place at the saw."        → F  [sets: DialogueFact_Emmet_Hand_Heard]
          # E: NPC: "I know. But men who see the doctor get written down, and then they're moved up to the fort. I knew two of them. I never saw either of them again." END
          # F: NPC: "You'd do that? Thank you. I've been lying awake, wondering what I'd do in the Corner with one hand." END

      - asset: Mem_Emmet_SawAfter
        unlock:     [DialogueFact_Piers_Saw_Thanked]
        invalidate: [DialogueFact_Emmet_SawAfter_Heard]
        dialogue_topic: SawAfter
        dialogue:
          - Player: "How's the hand?"
          - NPC: "It hurts less since I've been able to rest it. You took my place and you didn't ask for anything. Thank you."   [sets: DialogueFact_Emmet_SawAfter_Heard]
      - asset: Mem_Emmet_SawAfterPaid
        unlock:     [DialogueFact_Piers_Saw_PaidHeard]
        invalidate: [DialogueFact_Emmet_SawAfter_Heard]
        dialogue_topic: SawAfter
        dialogue:
          - Player: "How's the hand?"
          - NPC: "It'll mend. You did the work, and you took our food money for it. So we don't owe you anything."   [sets: DialogueFact_Emmet_SawAfter_Heard]

  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    talk opener (`NPCPresence._talkOpeners`; no memory):
      condition: DialogueFact_Piers_Saw_Thanked
      played:    WorldFact_Hobb_SawThanks_Played
      topic:     Start_TentMate_SawThanks
        - NPC: "You worked the big saw for four hours so Remi could rest his hand. You kept him out of the Corner. Thank you for that."
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: none
  onCompleted: { xp: 50, lp: 0, gold: 0, stats: [] }
  onFailed: null
```

One `PlayerRewardSO` of type Dialogue: `DialogueFact_Piers_Saw_PaidHeard` gives 6 gold.

---

## Walkthrough

1. Timber yard, daytime → "Why is nobody working the big saw?" → "I'll take his end." → quest starts.
2. Optional: Remi on the log → his hand, the doctor, the fort.
3. Between 07:00 and 15:00 → "I'm ready to saw." → "Let's start." → fade, four hours pass, the player stands by the stage.
4. Sylvain speaks at once → completed. For nothing: Remi's thanks, and Hobb's line at the next talk with him.

Checked for dead ends:

- Asking for the coins and then choosing "Not yet" isn't possible: the next choice is only "Let's start."
- If Sylvain's last talk is cut short, or the game is saved and loaded right after the work, the topic is still there.
- Outside working hours Sylvain says when to come. The work ends at 19:00 at the latest, before the sawyers leave.
- If Remi dies before the offer, Sylvain doesn't make it.

## Prerequisites

- **P1. A routine that follows a fact:** the one of `SnoringGuard`. Remi sits on `Camp/TimberYard/Seat_Shelter_Log` in his work
  hours, and goes back to his block once `ElapsedFact_Saw_PlanksCut_72h` is true.
- **P2. An afternoon of work** (new, small): answers `Signal_Saw_Start` once the dialogue has closed. Fade to black with a sawing
  sound, `GameClock.SkipTo` four hours later, `WorldFact_Saw_PlanksCut`, the player placed by the stage, fade back, then it opens
  Sylvain's last topic. The fade and time skip of `SleepSystem` are the model, without its healing. Refused with an enemy near.
- **No sawing animation:** none exists, and the fade hides the work.
- **Sylvain and Remi:** a folder and a sheet each, in place of the nameless worker's. Scene instances, heads and routines kept.
- **Voice:** all new lines play as subtitles until recorded.

- **The planks:** a new stack by the drying shed, shown once `WorldFact_Saw_PlanksCut` is true, whatever the ending. Nothing shows an
  object on a fact today (`FactRemovedObject` only hides one), so it needs a small option for the opposite.

---

## Implementation Checklist

- [x] `Data/Quests/OtherEndOfTheSaw/Quest_OtherEndOfTheSaw`, facts in `Data/Facts/`, rewards `PlayerReward_OtherEndOfTheSaw_Thanked / _Paid`
- [x] Sylvain (npc-036, the former `CampWorker_Timber5`): `Saw`, `SawReady`, `SawLater`, `SawThanks`, `SawPaid`; Remi (npc-037, the former `CampWorker_Timber4`): `Hand`, `SawAfter`, `SawAfterPaid`; Hobb's talk opener `SawThanks`
- [x] `WorkShift` (`Scripts/World/`): fade, the saw's sound, hours passed with `SleepSystem.PassTime` (no healing), planks shown on the stack; refused with an enemy near
- [x] Remi sits on `Camp/TimberYard/Seat_Shelter_Log` in his work hours
- [x] `SFX_Saw_Shift` is a synthesized stand-in
- [x] Played: the offer, Remi, the shift, the thanks. Not played: the six-coins ending, "Not at this hour", the failures, an enemy near
- [ ] Lines recorded
