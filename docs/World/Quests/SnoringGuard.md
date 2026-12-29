# Quest Spec — SnoringGuard

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/SnoringGuard.md`
> Design with `/quests:design`, build with `/quests:implement SnoringGuard`, check with `/quests:audit SnoringGuard`.
> Path: one of the eight favours of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`).

The guard who should patrol the fields at night walks into the East Court bunkhouse instead, takes a bed at random and
snores until morning. Everyone in there is annoyed, and Ansel, a woodcutter, can't stand it any more. Get the guard out. The
quest is light and funny, and shows how slack the guards are.

## Story beats

1. **Ansel** splits firewood in the East Court by day, exhausted. He only complains; the player offers to help.
2. **The guard** comes into the bunkhouse at 21:00 and leaves at 06:00. Each night he takes another bed. If it's someone's
   bed, that man has to stand.
3. **The player** wakes him, and has five ways to deal with him:

| Way | What happens | Reward | Counts as a favour |
|---|---|---|---|
| "I run errands for the Warden. Shall I tell him where you sleep?" (members of the Company only) | He panics and goes back on patrol | 50 XP | Yes |
| "Somebody robs Tellier's barn every night, and you're supposed to be patrolling the fields. Shall I tell him where you were?" (while `TitheBarnShortfall` runs) | He fears they'll say he was paid to look away, and goes back on patrol | 50 XP | Yes |
| "Have a beer, and drink it on your rounds." (takes a beer) | He leaves happy | 50 XP | Yes |
| "Get out, or I'll throw you out." | A fist fight. Win or lose, he goes back on patrol | 50 XP | Yes |
| "Ten coins, and I'll let you sleep." | He pays, and keeps snoring there every night | 50 XP and 10 gold | No |

4. **Ansel** thanks the player, or tells them what he thinks of the deal. If the player was kind, Hobb hears about it.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `SnoringGuard` |
| `title` | The Snoring Guard |
| `giver` | Ansel |
| `description` | Every night a guard walks into the East Court bunkhouse, takes whatever bed he likes and snores until morning. Nobody in there can sleep, and Ansel can't stand it any more. The guard comes in at nine in the evening and leaves at six. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Ansel_Snoring_Accepted` | `DialogueFact` | "If you want, I can see what I can do." picked: starts the quest |
| `DialogueFact_NightGuard_Bunk_Left` | `DialogueFact` | Set by the Warden, beer and fight choices. The guard patrols all night again |
| `DialogueFact_NightGuard_Bunk_Fought` | `DialogueFact` | The fight choice (`extraFacts`) |
| `DialogueFact_NightGuard_Bunk_Paid` | `DialogueFact` | "Ten coins, and I'll let you sleep." picked |
| `DialogueFact_NightGuard_Bunk_Dealt` | `DialogueFact` | Set by all of them (`extraFacts`) |
| `DialogueFact_Ansel_Snoring_Thanked` | `DialogueFact` | Ansel thanked the player. **The favour's credit** |
| `DialogueFact_Ansel_Snoring_PaidHeard` | `DialogueFact` | Ansel's answer to the deal |
| `DialogueFact_Ansel_Snoring_KilledHeard` | `DialogueFact` | Ansel's answer to the dead guard |
| `WorldFact_Hobb_SnoringThanks_Played` | `WorldFact` | Hobb's line has played (talk opener) |
| `KilledFact_Ansel` | `KilledFact` | Ansel dead |
| `CountFact_SnoringGuard_Told_1` | `CountFact` | 1 of `_Snoring_Thanked` / `_PaidHeard` (last step) |
| `QuestFact_SnoringGuard_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `HourWindowFact_Night_21_06` | `HourWindowFact` | The guard only talks about the bed at night, and Ansel's three answers are hidden until it ends |
| `KilledFact_CompanyGuard_NightPatrol` | `KilledFact` | The guard dead |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Ansel_Snoring_Accepted
  entry: "A guard sleeps in the East Court bunkhouse every night and snores so loudly that nobody else can sleep. I told Ansel I'd see what I could do."

completedParts:
  - fact:  DialogueFact_Ansel_Snoring_Thanked
    entry: "The bunkhouse is quiet again. Ansel thanked me for it."
  - fact:  DialogueFact_Ansel_Snoring_PaidHeard
    entry: "I took ten coins from the guard and let him snore. Ansel knows."

failedParts:
  - fact:  KilledFact_CompanyGuard_NightPatrol
    entry: "The guard is dead. Ansel only wanted to sleep."
  - fact:  KilledFact_Ansel
    entry: "Ansel is dead. The snoring won't bother him any more."
```

---

## Steps

```
steps:
  - title: "A quiet night"
    description: "Get the guard out of the bunkhouse in the East Court: from the square, through the gap in the log wall, under the cartwheel. It's the first building on the right. The guard is there from nine in the evening until six."
    parts:
      - fact:  DialogueFact_NightGuard_Bunk_Dealt
        entry: "I talked to the guard. I should tell Ansel in the morning."
  - title: "Tell Ansel"
    description: "Tell Ansel about the guard. By day he splits firewood in the East Court, by the bunkhouse."
    parts:
      - fact:  CountFact_SnoringGuard_Told_1      # either answer; hand-in step, no entry
        entry: ""
```

---

## Quest Dependencies

```
reads:   none. The favour is offered from the start of the game.
read_by:
  - the favour count (four of eight): counts on DialogueFact_Ansel_Snoring_Thanked
  - Hobb's talk opener (below)
```

---

## NPC Involvement

```
npcs:
  - npc: Ansel
    exists: false (new NPC)
    identity_notes: "Woodcutter of the East Court, 30s. Splits firewood at the court's chopping block 07-12 and 13-19, sits by the court fire in the evening, sleeps in the bunkhouse 21-06. Good-natured, short-tempered from lack of sleep, talks fast and exaggerates. No faction."

    memories:
      - asset: Mem_Ansel_Snoring
        unlock:     []
        invalidate: [DialogueFact_Ansel_Snoring_Accepted, KilledFact_CompanyGuard_NightPatrol]
        dialogue_topic: Snoring
        dialogue:
          - Player: "You look like you haven't slept."
          - NPC: "I haven't. None of us in the bunkhouse have. There's a guard who should be patrolling the fields at night. He comes in at nine, takes any bed he likes, and snores until morning. Last night he took mine."
          - NPC (choice prompt): "If I throw him out myself, I'm the one they'll punish. So I lie there and listen to him."
          - Player: "If you want, I can see what I can do."  → A  [sets: DialogueFact_Ansel_Snoring_Accepted]
          - Player: "Did you tell his sergeant?"        → B, then back to the choice
          - Player: "I hope you get some sleep."        → END
          # A: NPC: "You'd do that? Thank you! I won't hold you to it, he's a guard after all. He's in there from nine until six. Just follow the noise."
          # B: NPC: "I did. He told me his guards don't sleep on duty, so I must have dreamt it. How? I can't sleep!"

      # Ansel's answer. Player line in the first three: "I talked to the guard." They wait for the morning: he speaks of a night that is over.
      - asset: Mem_Ansel_SnoringThanks
        unlock:     [DialogueFact_NightGuard_Bunk_Left]
        invalidate: [DialogueFact_Ansel_Snoring_Thanked, DialogueFact_NightGuard_Bunk_Fought, KilledFact_CompanyGuard_NightPatrol, HourWindowFact_Night_21_06]
        dialogue:
          - NPC: "You got him out! Thank you. That's the first quiet we've had all month. Half the bunkhouse wants to shake your hand."   [sets: DialogueFact_Ansel_Snoring_Thanked]
      - asset: Mem_Ansel_SnoringThanksFought
        unlock:     [DialogueFact_NightGuard_Bunk_Fought]
        invalidate: [DialogueFact_Ansel_Snoring_Thanked, KilledFact_CompanyGuard_NightPatrol, HourWindowFact_Night_21_06]
        dialogue:
          - NPC: "You fought a guard so we could sleep! Thank you. Are you hurt? It was louder than the snoring, but it was over a lot sooner."   [sets: DialogueFact_Ansel_Snoring_Thanked]
      - asset: Mem_Ansel_SnoringPaid
        unlock:     [DialogueFact_NightGuard_Bunk_Paid]
        invalidate: [DialogueFact_Ansel_Snoring_PaidHeard, KilledFact_CompanyGuard_NightPatrol, HourWindowFact_Night_21_06]
        dialogue:
          - NPC: "He told us. You took ten coins from him and left him in there. You offered to help, and you made money out of our sleep. Don't talk to me."   [sets: DialogueFact_Ansel_Snoring_PaidHeard]
      - asset: Mem_Ansel_SnoringKilled
        unlock:     [DialogueFact_Ansel_Snoring_Accepted, KilledFact_CompanyGuard_NightPatrol]
        invalidate: [DialogueFact_Ansel_Snoring_Thanked, DialogueFact_Ansel_Snoring_PaidHeard, DialogueFact_Ansel_Snoring_KilledHeard]
        dialogue:
          - Player: "That guard won't be back."
          - NPC: "Because he's dead! You said you'd see what you could do. I thought you'd talk to him! He snored, that's all he did."   [sets: DialogueFact_Ansel_Snoring_KilledHeard]

  - npc: NightGuard (Wim)
    exists: partly (nameless `NPC_CompanyGuard_NightPatrol`: scene instance, head, patrol and purse exist; no sheet, no dialogue)
    identity_notes: "Company guard, night patrol of the fields. Not cruel, just lazy, fond of beer and scared of his sergeant. Loud and friendly, and forgets what he was saying."

    memories:
      - asset: Mem_NightGuard_Bunk
        unlock:     [DialogueFact_Ansel_Snoring_Accepted, HourWindowFact_Night_21_06]
        invalidate: [DialogueFact_NightGuard_Bunk_Dealt]
        dialogue_topic: Bunk
        dialogue:
          - Player: "This isn't your bed."
          - NPC (choice prompt): "I'm on patrol. I'm patrolling this bed. What do you want?"
          - Player: "I run errands for the Warden. Shall I tell him where you sleep?"  [requires: Mem_NightGuard_GateRunner: FactionMemberFact_Company, closed by KilledFact_Warden]  → A  [sets: DialogueFact_NightGuard_Bunk_Left, DialogueFact_NightGuard_Bunk_Dealt]
          - Player: "Somebody robs Tellier's barn every night, and you're supposed to be patrolling the fields. Shall I tell him where you were?"  [requires: Mem_NightGuard_GateBarnThief: QuestFact_TitheBarnShortfall_Started, closed by _Completed, _Failed, KilledFact_FarmReeve]  → D  [sets the same facts]
          - Player: "Have a beer, and drink it on your rounds."    → B  [takes Item_Beer (giveToNpc); sets: DialogueFact_NightGuard_Bunk_Left, DialogueFact_NightGuard_Bunk_Dealt]
          - Player: "Get out, or I'll throw you out."              → closes, fist fight (DialogueBrawl)  [sets: DialogueFact_NightGuard_Bunk_Left, DialogueFact_NightGuard_Bunk_Fought, DialogueFact_NightGuard_Bunk_Dealt]
          - Player: "Ten coins, and I'll let you sleep."           → C  [sets: DialogueFact_NightGuard_Bunk_Paid, DialogueFact_NightGuard_Bunk_Dealt; gives 10 gold]
          - Player: "Go back to sleep."                            → END
          # A: NPC: "You're Brossard's runner? No, no, don't tell him! Look, I'm up, I've got my boots on, I'm patrolling. You never saw me in this bed." END
          # D: NPC: "Robbed? On my rounds? Nobody told me! They'll say I was paid to look away. All right, I'm up. I was never in this bed, and I never slept." END
          # B: NPC: "A beer? You should have started with that. All right, I'm going. Which way was I patrolling?" END
          # C: NPC: "Ten coins for a bed, and nobody shouting at me? Done. Here. Shut the door, there's a draught." END

  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    talk opener (`NPCPresence._talkOpeners`; no memory):
      condition: DialogueFact_Ansel_Snoring_Thanked
      played:    WorldFact_Hobb_SnoringThanks_Played
      topic:     Start_TentMate_SnoringThanks
        - NPC: "Ansel told me you got that guard out of the bunkhouse. They hadn't slept properly in weeks. That was good of you."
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

One `PlayerRewardSO` of type Dialogue: `DialogueFact_NightGuard_Bunk_Paid` gives 10 gold.

---

## Walkthrough

1. East Court by day → "You look like you haven't slept." → "If you want, I can see what I can do." → quest starts.
2. Bunkhouse at night → the snoring leads to the right bed → *Wake* → he gets up grumbling.
3. Talk → "This isn't your bed." → one of the ways above.
4. Ansel, once he's up → "I talked to the guard." → completed. Kind endings: Hobb's line opens the next talk with him.

Checked for dead ends:

- "I hope you get some sleep." and "Go back to sleep" leave the topics open, and the guard is back every night.
- Without a beer, that row is greyed out; the others always work.
- The fight counts on the choice, so losing it doesn't block anything: he goes back on patrol either way.
- By day the guard doesn't talk about the bed.

**A side effect worth keeping:** while he snores, nobody patrols the fields at night, which leaves Vogel free to empty Tellier's barn
(`TitheBarnShortfall`). Getting him out puts a guard with a torch in the fields. His round stays 20 m from the barn door, so Vogel can still be caught.

## Prerequisites

- **P1. A routine that follows a fact** (new, small): the guard strolls through the camp 20–21 and sleeps in the bunkhouse 21–06, and patrols
  the fields 20–06 once `DialogueFact_NightGuard_Bunk_Left` is true. Routines can't change on a fact today. Other quests of the path can use it too.
- **P2. A bed at random** (new, small): a sleep block with a list of beds, one chosen per night. Picked from the day number, so
  that saving and loading doesn't change it. A man who finds his bed taken stands instead, as the game already does.
- **P3. A snoring sound** (new): a loop on the sleeping guard, loud enough to be heard from the court.
- **Sleepers:** the bunkhouse has five beds and nobody uses them today. Ansel gets one. The two crowd workers of the shed
  next door (`CampWorker_Quarry` / `_Timber`) move in, so that "everyone" is there.
- **Ansel:** folder, sheet, head, voice, scene instance and routine (`/NPC:create`), with a greeting.
- **The guard:** his own folder and sheet, so his lines don't land on the ten other nameless guards. `DialogueBrawl` on him
  (fists, one against one).
- **To check in Play:** the *Wake* → grumble → talk order at the bed; a fist fight between the beds, and whether it wakes the
  others; the guard's walk from his patrol to the bunkhouse at 21:00.
- **Voice:** all new lines play as subtitles until recorded.

## Settled

- After the ten coins, the guard keeps snoring in the bunkhouse every night for the rest of the game.

---

## Implementation Checklist

- [x] `Data/Quests/SnoringGuard/Quest_SnoringGuard`, facts in `Data/Facts/`, rewards `PlayerReward_SnoringGuard_Thanked / _Paid / _PaidHeard`
- [x] Ansel (npc-034, new): `Firewood`, `Snoring` and four last words; Wim (npc-035, folder `NightGuard`, the former night patrol): `Bunk`; Hobb's talk opener `SnoringThanks`
- [x] Routine that follows a fact: `onlyIf` / `unless` on an `NpcRoutine` block. Wim strolls through the camp 20-21, sleeps in the bunkhouse 21-06, and patrols the fields 20-06 once `DialogueFact_NightGuard_Bunk_Left` is true. He takes another bed each night (`otherBeds`, `newBedEachNight`)
- [x] Ansel goes to bed at 22 (the spec said 21), so that he can be asked about the guard once Wim is in
- [x] `SleepSound` plays the snore: `SFX_Snore_Loop`, a synthesized stand-in
- [x] Played: the offer, Wim in his bed, sent off, paid, the brawl, the last words. Not played: the beer, ten coins, Wim killed, the fallback beds
- [ ] Lines recorded
