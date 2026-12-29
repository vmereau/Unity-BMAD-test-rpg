# Quest Spec — GangNightRun

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/GangNightRun.md`
> Design with `/quests:design`, build with `/quests:implement GangNightRun`, check with `/quests:audit GangNightRun`.
> **Company membership (spec-faction-8-join-the-crew):** every Rocco memory and quest failed part below that lists `Reported` /
> `ReportedAll` / `Refused` also lists `FactionMemberFact_Company` (failed entry: "I joined the Company. Rocco's run is no work for a Company man."). See
> `CompanyPaper.md` → Side rule. Latched by `DialogueFact_Warden_Audience_Joined` (spec-faction-9: beside it in the memories,
> in its place in the quest's failed part, same entry), which also
> closes the `RA_GangBasement` and run crate legal windows (StartingTown) for anyone who ever joined the Company.

Third and last gang trust quest (chain: `CompanyPaper` → `GatePayment` → `GangNightRun`), the gang side's answer to
Basile lending the cellar key. Only a player who carried Emil's coin honestly (`DialogueFact_StashOwner_Gate_Clean`)
is offered it. Rocco hands over the gang's keys and sends the newcomer on a run: three bundles from the crate by the
basement stairs, through the tunnel under the wilderness gate, into a crate in the warehouse cellar's side room,
between 21:00 and 02:00 (at two the dock guard and Ketch settle the count). The barge takes the crate at dawn with the
Company's own cargo. Rocco then lets the player keep the keys, and the gang basement is no longer trespass for them:
that is the access the chain earns.

Walking the run sets the `SmugglersTunnel` route facts, so it also advances Brossard's investigation ("Where the tunnel
goes") and completes `WarehouseCellar` if they are running. Rocco's old "I've been through your tunnel." topic closes
once the run starts; its "with me or with the Warden?" question is asked in the run report instead (or in a follow-up
topic when Brossard's quest starts later).

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **`ContainerPutFact`** (new component) | Sets a `WorldFact` once the container holds every listed item in at least its count, checked when the player puts something in (the reverse of `ContainerTakeFact`). Optional `_requiredFact`, read at the moment of the put (pull, so an `HourWindowFact` works). Quest Explorer setter support (`SceneFactSetters`), as for `ContainerTakeFact` / `ContainerOpenFact` |
| P2 | **`RestrictedArea` legal-while** (code) | `_legalWhile` (ALL true) / `_legalUntil` (ANY true), as on `Ownership`: while legal, the player is not a trespasser there. `RA_GangBasement`: legal while `DialogueFact_StashOwner_Run_Accepted`, until `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` / `DialogueFact_StashOwner_Smuggling_Refused`. Permanent after the run (the access Rocco grants). `RA_WarehouseCellar` stays restricted: the Company cellar is the run's risk |
| P3 | **`Item_GangBundle`** (new item, **not** a quest item) — **done** (spec-gang-night-run-crates-and-bundle) | "An oilcloth bundle, tied and heavy. You didn't open it." A quest item can't be put into a container (`ItemSO.CanPlayerPart`), so the bundles are a normal item: not edible, `maxStacks` 5, `buyValue` / `sellValue` 0 (selling gains nothing). **No world prefab**, so it can't be dropped; a player who sells them can't stow the run until they get three back. Icon not made yet (`items:icon-prompt`) |
| P4 | **Run crates** (scene, `Quests/GangRun` hand-owned root) — **done** (spec-gang-night-run-crates-and-bundle; layout in `STARTING_TOWN.md` → Gang run) | (since 2026-12-23 the basement's one crate, `SmugglersTunnel/BasementCrate`, does this instead of) `GangRun/RunCrate` in the gang basement by the stairs (clear of `BasementCrate` and the meeting spot), owned by Rocco, `Ownership._legalWhile` = `DialogueFact_StashOwner_Run_Accepted`, `_legalUntil` = `DialogueFact_StashOwner_Run_Done` / Warden `Reported` / `ReportedAll` / Rocco `Refused` (the run's own facts, same window as the quest's Started / Completed / Failed, so the scene needed no quest asset); **authored empty**, filled on `Run_Accepted` by a `FactSeizure` from hidden `GangRun/Load_Run` (3 × `Item_GangBundle`, done fact `WorldFact_GangRun_CrateFilled`), as `WarehouseInventory` P4b; `ContainerTakeFact` (`Item_GangBundle`) → `WorldFact_GangRun_GoodsTaken`. `GangRun/DropCrate` in the north half of the cellar side room (clear of `CellarEndTrigger` and the tunnel door), owned by Rocco, put allowed, legal while `Run_Accepted` until `WorldFact_GangRun_GoodsStowed` / `Run_Done` / `Reported` / `ReportedAll` / `Refused` (stowing is legal, taking the goods back once they count is theft); `ContainerPutFact` (3 × `Item_GangBundle`, `_requiredFact` = `HourWindowFact_Night_21_02`) → `WorldFact_GangRun_GoodsStowed`. On `DialogueFact_StashOwner_Run_Done` a `FactSeizure` empties `DropCrate` into hidden `GangRun/BargeHold` (done fact `WorldFact_GangRun_Shipped`): the goods have left. Both crates are also in `SmugglersTunnel/Seizure`: a Company report empties them into the Company strongbox |
| P5 | **Check the Warehouse Guard's patrol** — **done**: his waypoints are all on the hall floor (y 4.7) | `NpcPatrolRoutes/WarehouseGuard`: confirm the run is possible (the guard's route doesn't sit in the side room or block the passage at night). Being seen in the cellar is ordinary trespass, which is intended |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `GangNightRun` (asset `Quest_GangNightRun`) |
| `title` | Before the Count |
| `description` | Tonight I carry Rocco's goods from the gang house basement, through the tunnel, to the crate in the side room of the warehouse cellar. I have to do it between nine and two, before the cargo is counted. The barge takes them away as Company cargo. Rocco has given me the keys. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_StashOwner_Run_Accepted` | `DialogueFact` | "I'll carry it." in `Choice_StashOwner_Run` (its `extraFacts` also sets `DialogueFact_GangDoorman_Smuggling_Named`) (reward: `Key_GangBasement` + `Key_GangTunnel`) |
| `DialogueFact_StashOwner_Run_Done` | `DialogueFact` | Start nodes `Start_StashOwner_RunReport` and `Start_StashOwner_RunReport_Voss` (both set it) |
| `WorldFact_GangRun_CrateFilled` | `WorldFact` | `FactSeizure` done fact, the bundles moved into `BasementCrate` (P4) |
| `WorldFact_GangRun_GoodsTaken` | `WorldFact` | `ContainerTakeFact` on `BasementCrate` (P4) |
| `WorldFact_GangRun_GoodsStowed` | `WorldFact` | `ContainerPutFact` on `DropCrate`, 3 bundles, 21–02 (P1, P4) |
| `WorldFact_GangRun_Shipped` | `WorldFact` | `FactSeizure` done fact, `DropCrate` emptied into `BargeHold` (P4) |
| `HourWindowFact_Night_21_02` | `HourWindowFact` | 21 → 2 (before the count). Only `ContainerPutFact._requiredFact` reads it |
| `QuestFact_GangNightRun_Started` / `_Completed` / `_Failed` | `QuestFact` | IsStarted / IsCompleted / IsFailed |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_StashOwner_Gate_Clean` | `DialogueFact` | Created by `/quests:implement GatePayment` |
| `WorldFact_Smuggling_TunnelWalked` | `WorldFact` | `TunnelWalkedTrigger` (SmugglersTunnel P4) |
| `QuestFact_SmugglersTunnel_Started` | `QuestFact` | `Data/Facts/` |
| `DialogueFact_StashOwner_Smuggling_Joined` / `_Refused` | `DialogueFact` | `Data/Facts/` (set again here by the shared side choice) |
| `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` | `DialogueFact` | `Data/Facts/` |
| `Key_GangBasement`, `Key_GangTunnel` | `KeyItemSO` | `Data/Items/Quest/` |
| `Text_StashOwner_Tunnel_Joined` (+ `_2`), `Text_StashOwner_Tunnel_Refused` | dialogue nodes | `Data/NPCs/StashOwner/Dialogues/Tunnel/` (reused as the side choice's answers) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_StashOwner_Run_Accepted
  entry: "Rocco has a run for the barge: from his basement, through the tunnel, into the Company's cellar before the count."

completedParts:
  - fact:  DialogueFact_StashOwner_Run_Done
    entry: "The bundles go out on the Company's barge, and Rocco let me keep the keys. The gang's door is open to me now."

failedParts:        # only before the report: completed wins once it is true
  - fact:  DialogueFact_Warden_Smuggling_Reported
    entry: "I showed Brossard the tunnel. Rocco won't be sending anything through it with me."
  - fact:  DialogueFact_Warden_Smuggling_ReportedAll
    entry: "I showed Brossard the tunnel. Rocco won't be sending anything through it with me."
  - fact:  DialogueFact_StashOwner_Smuggling_Refused
    entry: "I told Rocco I'm with the Warden. The run is off."
  - fact:  KilledFact_StashOwner
    entry: "Rocco is dead. There's no run without him."
```

---

## Steps

```
steps:
  - title: "Load up"
    description: "The goods are in the crate by the basement stairs, under the gang house. The way down is the hidden door behind the nets, on the gang house deck. Rocco gave me the key."
    parts:
      - fact:  WorldFact_GangRun_GoodsTaken
        entry: "I took the bundles from the crate by the basement stairs."

  - title: "Under the gate"
    description: "The tunnel runs from the basement under the wilderness gate to the Company's cellar."
    parts:
      - fact:  WorldFact_Smuggling_TunnelWalked
        entry: "I went through the tunnel, under the gate."
    # Already true for a player who walked the tunnel before (investigation, lockpicks): the step shows done.

  - title: "Into the Company's cargo"
    description: "Carry the bundles from the crate by the gang house's basement stairs to the crate in the side room of the Company's cellar, at the far end of the tunnel. Any night will do, between nine in the evening and two."
    parts:
      - fact:  WorldFact_GangRun_GoodsStowed
        entry: "The bundles are in the side room's crate, ready for the barge."

  - title: "Tell Rocco"
    description: "Tell Rocco the bundles are in the crate. By day he's in the gang house on the lake shore, and from six in the evening he's at the gang's fire in Pitside."
    parts:
      - fact:  DialogueFact_StashOwner_Run_Done      # hand-in step, no entry
```

Stowing by day doesn't count: take the bundles out and put them back after 21:00 (the put fact is checked on each
put, against the crate's whole content). No timer, no fail for being late: the run waits for the next night.

---

## Quest Dependencies

```
reads:
  - DialogueFact_StashOwner_Gate_Clean: unlocks Rocco's "proper work" topic (honest GatePayment only)
  - WorldFact_Smuggling_TunnelWalked: step 1 (SmugglersTunnel route fact)
  - QuestFact_SmugglersTunnel_Started: picks the report variant that asks "with me or with the Warden?"
read_by:
  - SmugglersTunnel: note on QuestFact_GangNightRun_Completed ("Rocco trusts me with his keys and his tunnel.", a step
    until 2026-12-29); walking the run
    also sets WorldFact_Smuggling_CellarEndFound / _TunnelWalked / _GangEndFound (steps 0–1, Brossard's GateRoute)
  - WarehouseCellar: completes on WorldFact_Smuggling_CellarEndFound, which the run sets
  - (none: RA_GangBasement and BasementCrate's legal windows read the run's dialogue facts, not the QuestFacts)
edits:
  - Mem_StashOwner_Tunnel ("I've been through your tunnel."): add QuestFact_GangNightRun_Started to its invalidation
    (Rocco sent the player through it himself; the side question moves to the run report / RunSide topic)
  - Mem_GangDoorman_Smuggling (Ketch's "What's behind the nets?"): add DialogueFact_StashOwner_Run_Accepted to its
    invalidation (Rocco has sent the player through the door; Ketch stops denying it)
  - Mem_GangDoorman_Greeting: closes on DialogueFact_StashOwner_Run_Accepted; new Mem_GangDoorman_Greeting_Run (same
    "What's on this deck?", answer "Nets. Drying. You know what's behind them. Don't say it out loud.") takes over
  - docs/World/Quests/SmugglersTunnel.md: record the new step, the Tunnel memory edit and the chain row
```

---

## NPC Involvement

```
npcs:
  - npc: StashOwner (Rocco, npc-003)
    exists: true
    folder: Assets/_Game/Data/NPCs/StashOwner/

    memories:
      - asset: Mem_StashOwner_Run
        unlock:     [DialogueFact_StashOwner_Gate_Clean]
        invalidate: [DialogueFact_StashOwner_Run_Accepted, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]
        dialogue_topic: Run   # "Got proper work?"
        dialogue:
          - NPC: "Emil got his ten, so yes, proper work. There's a basement under this house, and a tunnel that runs from it to the Company's own cellar, under the warehouse. You didn't hear that from me, and nobody will ever hear it from you."
          - NPC (choice prompt): "There's a crate by the basement stairs. Tonight, between nine and two, you carry what's in it through the tunnel and put it in the crate in the side room at the far end. The barge takes it at dawn with the Company's own cargo. Will you carry it?"
          - Player: "I'll carry it."  → Text_StashOwner_Run_Yes  [sets: DialogueFact_StashOwner_Run_Accepted, extraFacts: DialogueFact_GangDoorman_Smuggling_Named (the player knows Ketch now)]  (+ Key_GangBasement, Key_GangTunnel: PlayerRewardSO _itemRewards)
          - Player: "Not this one."  → END
          - NPC (Yes): "Here are two keys, one for the door behind the nets, and one for the tunnel, both ends. Ketch knows you're coming. Be done before two. That's when they count the cargo, and after that it's too late for the barge."

      - asset: Mem_StashOwner_RunReport
        unlock:     [DialogueFact_StashOwner_Run_Accepted, WorldFact_GangRun_GoodsStowed]
        invalidate: [DialogueFact_StashOwner_Run_Done, QuestFact_SmugglersTunnel_Started, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused]
        dialogue_topic: RunReport   # "The run's in the crate."
        # Start node sets DialogueFact_StashOwner_Run_Done.
        dialogue:
          - NPC: "In the crate before two, and nobody came running. Good. The barge takes it at dawn, signed for by the Company. Keep the keys. My door's open to you, newcomer, and the tunnel with it. Don't make me regret it."

      - asset: Mem_StashOwner_RunReport_Voss
        unlock:     [DialogueFact_StashOwner_Run_Accepted, WorldFact_GangRun_GoodsStowed, QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_StashOwner_Run_Done, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused, DialogueFact_Warden_Smuggling_CoverStory, KilledFact_Warden]
        dialogue_topic: RunReport   # "The run's in the crate."
        # Start node sets DialogueFact_StashOwner_Run_Done, then continues into the shared Choice_StashOwner_RunSide.
        dialogue:
          - NPC: "In the crate before two, and nobody came running. Good. Keep the keys."
          - → Choice_StashOwner_RunSide

      # The side question is settled once Brossard has heard the cover story or is dead: two more memories then open the
      # plain report (Start_StashOwner_RunReport). Same invalidations as Mem_StashOwner_RunReport, without _Started.
      - asset: Mem_StashOwner_RunReport_CoverTold
        unlock:     [DialogueFact_StashOwner_Run_Accepted, WorldFact_GangRun_GoodsStowed, DialogueFact_Warden_Smuggling_CoverStory]
      - asset: Mem_StashOwner_RunReport_WardenDead   # also closed by CoverStory, so the two never show together
        unlock:     [DialogueFact_StashOwner_Run_Accepted, WorldFact_GangRun_GoodsStowed, QuestFact_SmugglersTunnel_Started, KilledFact_Warden]

      - asset: Mem_StashOwner_RunSide
        unlock:     [QuestFact_GangNightRun_Completed, QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_StashOwner_Smuggling_Joined, DialogueFact_StashOwner_Smuggling_Refused, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, KilledFact_Warden]
        dialogue_topic: RunSide   # "Brossard has me asking about his cargo."
        # Catches a player who finished the run before Brossard assigned SmugglersTunnel, or left the report's choice.
        dialogue:
          - → Choice_StashOwner_RunSide

        # Shared choice (both RunReport_Voss and RunSide lead here):
          - NPC (choice prompt): "Now. Brossard has had you asking about his cargo, I hear. So tell me, slowly: are you with me, or with the Warden?"
          - Player: "I'm with you."  → Text_StashOwner_Tunnel_Joined (existing)  [sets: DialogueFact_StashOwner_Smuggling_Joined]  [requires: Mem_StashOwner_GateUndecided]
          - Player: "I'm with the Warden."  → Text_StashOwner_Tunnel_Refused (existing)  [sets: DialogueFact_StashOwner_Smuggling_Refused]  [requires: Mem_StashOwner_GateUndecided]
          - Player: "I told you already. I'm with you."  → Text_StashOwner_RunSide_Already  [requires: Mem_StashOwner_GateJoined]
          - NPC (Already): "So you did. Then you know what to tell him."

      - asset: Mem_StashOwner_GateUndecided   # gate memory, no start dialogue
        unlock:     []
        invalidate: [DialogueFact_StashOwner_Smuggling_Joined, DialogueFact_StashOwner_Smuggling_Refused]

      - asset: Mem_StashOwner_GateJoined      # gate memory, no start dialogue
        unlock:     [DialogueFact_StashOwner_Smuggling_Joined]
        invalidate: []

  - npc: GangDoorman (Ketch)
    exists: true
    folder: Assets/_Game/Data/NPCs/GangDoorman/

    memories:
      - asset: Mem_GangDoorman_Run
        unlock:     [DialogueFact_StashOwner_Run_Accepted]
        invalidate: [QuestFact_GangNightRun_Completed, QuestFact_GangNightRun_Failed]
        dialogue_topic: Run   # "Rocco sent me."
        dialogue:
          - NPC: "Rocco told me. You can use the door tonight. The crate's by the stairs. Don't drop anything in the tunnel, it echoes."
```

Order cases for the side question:
- Brossard's quest running when the run is reported → `RunReport_Voss` asks it at once.
- Brossard's quest starts after the run → `RunSide` asks it.
- The player already joined through the old Tunnel topic (before accepting the run) → only "I told you already." shows,
  and `RunSide` stays closed (invalidated by `Joined`).
- "I'm with the Warden." after the report completes nothing new here (the run is already completed); it plays out in
  `SmugglersTunnel` (Rocco's grudge, the Company ending).

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 150
  # As built: paid on QuestFacts, not on the dialogue facts (a dialogue reward pays on every replay of its node and
  # Run_Done has two setter nodes). Same moment for the player: the quest starts on Run_Accepted and completes on
  # Run_Done.
  onStartQuest:       # PlayerReward_GangNightRun_Keys, QuestFact_GangNightRun_Started
    items: [{item: Key_GangBasement, count: 1}, {item: Key_GangTunnel, count: 1}]
  onCompletedGold: 30 # in PlayerReward_GangNightRun_Completed with the 150 XP
  onFailed: null
```

---

## Implementation Checklist

- [x] Prerequisites P1–P5 shipped (P1–P2 spec-container-put-fact-and-area-legal-window, P3–P5 spec-gang-night-run-crates-and-bundle)
- [x] Fact assets created — `Data/Facts/`: `QuestFact_GangNightRun_Started` / `_Completed` / `_Failed`. Already made
  with P3–P4 (`Data/Facts/`): `DialogueFact_StashOwner_Run_Accepted` / `_Run_Done`, `HourWindowFact_Night_21_02`,
  `WorldFact_GangRun_CrateFilled` / `_GoodsTaken` / `_GoodsStowed` / `_Shipped`
- [x] Scene windows wired (P2 / P4): `RA_GangBasement` and `BasementCrate` read `Run_Accepted` / `Run_Done` and the
  Company-side facts directly, so no QuestFact goes into the scene
- [x] QuestSO created — `Assets/_Game/Data/Quests/GangNightRun/Quest_GangNightRun.asset`
- [x] Dialogue chains + memories created
  - `Data/NPCs/StashOwner/Dialogues/Run/` (`Start_`, `Text_`, `Choice_StashOwner_Run`, `Text_StashOwner_Run_Yes`),
    `Dialogues/RunReport/` (`Start_StashOwner_RunReport`, `Start_StashOwner_RunReport_Voss` + its text),
    `Dialogues/RunSide/` (`Start_`, `Choice_StashOwner_RunSide`, `Text_StashOwner_RunSide_Already`)
  - `Data/NPCs/StashOwner/Memories/Mem_StashOwner_Run`, `_RunReport`, `_RunReport_Voss`, `_RunSide`, `_GateUndecided`,
    `_GateJoined`
  - `Data/NPCs/GangDoorman/Dialogues/Run/`, `Memories/Mem_GangDoorman_Run`
  - Edit: `Mem_StashOwner_Tunnel` invalidation += `QuestFact_GangNightRun_Started`
- [x] SmugglersTunnel step "A friend in the gang" appended (index 5) through `QuestEditActions`; a note since 2026-12-29
- [x] PlayerRewardSO assets created — `Data/Rewards/PlayerReward_GangNightRun_Keys` (2 keys, on `QuestFact_GangNightRun_Started`), `_Completed` (150 XP + 30 gold); no `_Done` reward (see Rewards)
- [x] Registered — `QuestEventsManager` (synced) and `QuestLogUI._allQuests`
- [x] Rocco's and Ketch's `CLAUDE.md` Asset Reference updated; `SmugglersTunnel.md` records the edits
- [x] `quest_report GangNightRun` and `quest_report SmugglersTunnel` show no Error / Warning (GangNightRun: Info V13, "nine" read as a count; Info V24, Rocco's death, accepted as for the other trust quests)
