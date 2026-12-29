# Quest Spec — OneThatFloatedOff

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/OneThatFloatedOff.md`
> Design with `/quests:design`, build with `/quests:implement OneThatFloatedOff`, check with `/quests:audit OneThatFloatedOff`.
> Path: one of the eight favours of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`).

Jordi, the porter of the quay, dropped a crate of beer in the river. It floated off and got stuck near the far bank. He has to pay
for it if it's lost, and he can't swim. The player swims out for it, then gives it back or keeps the beer and says it's gone.

## Story beats

1. **Jordi** asks for help on the quay, or in the tavern in the evening.
2. **The river.** The crate is caught on the rocks by the far bank, downstream of the pier. The player swims out and takes it.
   At night, the hunter's fire shows in the trees on that side.
3. **What becomes of the beer:**

| Ending | What happens | Reward | Counts as a favour |
|---|---|---|---|
| Given back | Jordi is relieved, and gives the player his own beer | 50 XP and 1 beer | Yes |
| Kept | The player says it's lost. Jordi believes it, and thanks them for trying | 50 XP and 6 beers | No |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `OneThatFloatedOff` |
| `title` | The One That Floated Off |
| `giver` | Jordi |
| `description` | Jordi dropped a crate of beer off the quay, and the river took it. It's stuck near the far bank, where he can see it and can't reach it. He's worked on the water for two years and never learned to swim. If it's lost, he pays for it. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Colm_Crate_Accepted` | `DialogueFact` | "I'll swim out for it." or "I've already got it." picked: starts the quest |
| `DialogueFact_Colm_Crate_Returned` | `DialogueFact` | Jordi has his crate back. **The favour's credit** |
| `DialogueFact_Colm_Crate_Kept` | `DialogueFact` | "It's gone. The river took it." picked: the player keeps the beer |
| `DialogueFact_Colm_Crate_Settled` | `DialogueFact` | Set with either of them (`extraFacts`) |
| `ElapsedFact_Colm_Crate_Settled_24h` | `ElapsedFact` | A day after `DialogueFact_Colm_Crate_Settled`: Jordi has had time to tie down more crates, or to start paying |
| `HasItemFact_BeerCrate` | `HasItemFact` | The player carries the crate, or once `DialogueFact_Colm_Crate_Settled` is true |
| `WorldFact_Hobb_CrateThanks_Played` | `WorldFact` | Hobb's line has played (talk opener) |
| `QuestFact_OneThatFloatedOff_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `KilledFact_CampWorker_Dock1` | `KilledFact` | Jordi dead |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Colm_Crate_Accepted
  entry: "Jordi dropped a crate of beer in the river. He can't swim, and he'll pay for it if it's lost. I said I'd get it."

completedParts:
  - fact:  DialogueFact_Colm_Crate_Returned
    entry: "Jordi has his crate back. He gave me his own beer for it."
  - fact:  DialogueFact_Colm_Crate_Kept
    entry: "I told Jordi the river took his crate. He'll be paying for it until spring. I have six beers."

failedParts:
  - fact:  KilledFact_CampWorker_Dock1
    entry: "Jordi is dead. Nobody is waiting for that crate any more."
```

---

## Steps

```
steps:
  - title: "The crate"
    description: "Swim out to Jordi's crate. From the end of the pier behind the warehouse, it's downstream, to the left, stuck on the rocks near the far bank."
    parts:
      - fact:  HasItemFact_BeerCrate
        entry: "I got the crate off the rocks. Six bottles, and none of them broken."
  - title: "Back to the quay"
    description: "Bring the crate back to Jordi. By day he works along the river, between the warehouse and the fishery. From seven to ten in the evening he's at The Short Measure, the tavern on the fort road."
    parts:
      - fact:  DialogueFact_Colm_Crate_Settled
        entry: ""
```

---

## Quest Dependencies

```
reads:   none. The favour is offered from the start of the game.
read_by:
  - the favour count (four of eight): counts on DialogueFact_Colm_Crate_Returned
  - Hobb's talk opener (below)
```

**The beer has a use:** `SnoringGuard` (tempting the guard out) and `ManagersBottle` (Basile) both take one. So keeping the crate is
a real temptation, and the kind ending's single beer is worth having too.

---

## NPC Involvement

```
npcs:
  - npc: Colm
    exists: partly (nameless `CampWorker_Dock1`: scene instance, head, routine and purse exist; no sheet, no dialogue)
    identity_notes: "Porter of the quay and the fishery yard, 40s. Cheerful, clumsy, honest, embarrassed that he can't swim. Trusts people. No faction."

    memories:
      - asset: Mem_Colm_Crate
        unlock:     []
        invalidate: [DialogueFact_Colm_Crate_Accepted]
        dialogue_topic: Crate
        dialogue:
          - Player: "You look worried."
          - NPC: "I dropped a crate off the quay. Six bottles of beer for the garrison. It floated off, and now it's stuck on the rocks by the far bank. I can see it from the quay, and I can't get to it."
          - NPC (choice prompt): "If it's lost, I pay for it. That's sixty coins, and I'd be paying until spring. Would you swim out and get it for me?"
          - Player: "I'll swim out for it."          → A  [sets: DialogueFact_Colm_Crate_Accepted]
          - Player: "Why don't you go yourself?"     → B, then back to the choice
          - Player: "I've already got it."           → C  [requires: Mem_Colm_GateHasCrate; takes Item_BeerCrate; sets: DialogueFact_Colm_Crate_Accepted, DialogueFact_Colm_Crate_Returned, DialogueFact_Colm_Crate_Settled]
          - Player: "Not now."                       → END
          # A: NPC: "Thank you! It's downstream of the pier, on the other side. The water's cold, so don't stay in it longer than you have to."
          # B: NPC: "I can't swim. Two years I've worked on this quay, and I can't swim. The Dock Guard laughed so hard he had to sit down."
          # C: NPC: "That's it! That's my crate! Six bottles, and not one broken. Thank you! Here, have my own beer. You need it more than I do."   [gives Item_Beer x1]

      - asset: Mem_Colm_CrateReturn
        unlock:     [DialogueFact_Colm_Crate_Accepted, HasItemFact_BeerCrate]
        invalidate: [DialogueFact_Colm_Crate_Settled]
        dialogue_topic: CrateReturn
        dialogue:
          - Player: "About your crate."
          - NPC (choice prompt): "You're back! Did you get to it?"
          - Player: "Here it is."                    → D  [takes Item_BeerCrate; sets: DialogueFact_Colm_Crate_Returned, DialogueFact_Colm_Crate_Settled]
          - Player: "It's gone. The river took it."  → E  [takes Item_BeerCrate; sets: DialogueFact_Colm_Crate_Kept, DialogueFact_Colm_Crate_Settled]
          - Player: "Not yet."                       → END
          # D: NPC: "Six bottles, and not one broken! You've saved me sixty coins. Those are for the garrison, so I can't give you one. Here, have mine."   [gives Item_Beer x1]
          # E: NPC: "Gone. That's sixty coins, then. It's my own fault, I should have tied it down. Thank you for trying. You went into that cold water for me, and I won't forget it."   [gives Item_Beer x6]

      - asset: Mem_Colm_GateHasCrate        # gate memory, no dialogue of its own
        unlock:     [HasItemFact_BeerCrate]
        invalidate: []

      - asset: Mem_Colm_CrateAfter          # repeatable
        unlock:     [DialogueFact_Colm_Crate_Returned, ElapsedFact_Colm_Crate_Settled_24h]
        invalidate: []
        dialogue_topic: CrateAfter
        dialogue:
          - Player: "Have you dropped anything else?"
          - NPC: "Not one crate! I tie them all down twice now. If I ever fall in myself, I'll shout for you."

      - asset: Mem_Colm_CrateAfterKept      # repeatable
        unlock:     [DialogueFact_Colm_Crate_Kept, ElapsedFact_Colm_Crate_Settled_24h]
        invalidate: []
        dialogue_topic: CrateAfter
        dialogue:
          - Player: "How are you getting on?"
          - NPC: "I've paid four coins of the sixty. I only drink water at the tavern now. But you tried to help, and that's more than anyone else did."

  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    talk opener (`NPCPresence._talkOpeners`; no memory):
      condition: DialogueFact_Colm_Crate_Returned
      played:    WorldFact_Hobb_CrateThanks_Played
      topic:     Start_TentMate_CrateThanks
        - NPC: "Jordi told me you swam across the river for his crate. He'd have been paying for it until spring. Thank you for doing that."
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

Two `PlayerRewardSO` of type Dialogue: `DialogueFact_Colm_Crate_Returned` gives 1 `Item_Beer`, `DialogueFact_Colm_Crate_Kept` gives 6.

---

## Walkthrough

1. The quay → "You look worried." → "I'll swim out for it." → quest starts.
2. Swim to the crate, take it from the water → step 1 done.
3. Jordi → "Here it is." → completed, one beer, and Hobb's line opens the next talk with him. Or "It's gone." → six beers, no credit.

Checked for dead ends:

- The crate is in the water from the start of the game. A player who finds it first gets "I've already got it."
- It's a quest item (`isQuestItem`): it can't be sold, dropped, opened or put in a chest. The beer only comes out at the end.
- The "About your crate." topic only shows with the crate in hand, so the player can't lie without having gone.
- Jordi can be found all day: 05:00 to 19:00 between the fishery and the quay, 19:00 to 22:00 in the tavern. The quay and the pier are
  restricted from 21:00 to 06:00.

## Prerequisites

- **`Item_BeerCrate`:** quest item with an icon. World model: a small crate of the camp kit.
- **The spot:** on the rocks by the far bank, west of the pier (the river runs west). Choose it in Unity: seen from the quay's west end,
  reached by swimming only a short way, with a low bank nearby to get out. Add rocks if there are none.
- **Taking it while swimming:** the interaction code doesn't forbid it, but nothing has been picked up from the water yet. Test it first.
- **The crate rocks gently** on the water: a small loop on the model only. It doesn't drift.
- **Jordi:** a folder and a sheet in place of the nameless worker's. Scene instance, head, voice and routine kept.
- **Voice:** all new lines play as subtitles until recorded.

---

## Implementation Checklist

- [x] `Data/Quests/OneThatFloatedOff/Quest_OneThatFloatedOff`, facts in `Data/Facts/`, rewards `PlayerReward_OneThatFloatedOff_Returned / _Kept`
- [x] `Item_BeerCrate` (script-built model in `Art/Environment/Camp/models/quest props/`, its icon is a render of it) and its pickup on the rocks by the far bank, moved by `WaterBob`
- [x] Jordi (npc-033, folder `Colm`, the former `CampWorker_Dock1`): `Crate`, `CrateReturn`, `CrateAfter`, `CrateAfterKept`, gate `Mem_Colm_GateHasCrate`; Hobb's talk opener `CrateThanks`
- [x] Played: the offer, the swim, both endings. Not played: "I've already got it.", the failure (Jordi dead)
- [ ] Lines recorded
