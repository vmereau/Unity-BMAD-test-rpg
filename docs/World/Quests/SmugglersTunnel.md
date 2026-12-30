# Quest Spec — SmugglersTunnel

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/SmugglersTunnel.md`
> Design with `/quests:design`, build with `/quests:implement SmugglersTunnel`, check with `/quests:audit SmugglersTunnel`.

Umbrella quest of the smuggling chain, given by Warden Brossard (npc-006) after Counted Twice
(`TitheBarnShortfall`). The gang smuggles goods (field grain and whatever else it sells on the black market)
**out** of the camp through the Company's own cargo. Nothing goes missing from the Company's stores. The goods
travel from the gang house basement through the shored tunnel into the warehouse cellar's side room, get packed
in among the legitimate crates, and leave by barge. Two Company guards and one gang man keep the route:

| Role (in Rocco's dock tally) | Who | Part in it |
|---|---|---|
| "the dock man" | Dock Guard (npc-013, personal name to set: suggestion **Dietmar Haas**) | Night watch of the docks 21–06. Counts the barge cargo out and chalks it short. Holds a tunnel key copy |
| "the gate" | **New:** night guard of the wilderness gate (suggestion **Emil Maurer**, folder `GateGuard`) | The gate stands right above the tunnel. Lets the gang's boats pass and keeps the gate road clear at night. Holds a tunnel key copy |
| "the door" | **New:** gang doorman (suggestion **Ketch**, folder `GangDoorman`) | Guards the gang house deck, the hidden door and the basement by day. Carries the tunnel and basement keys |

The Warehouse Guard (npc-012) is honest. The **Warehouse Manager** (new, tally room, alcoholic, clean, holds the
warehouse keys) belongs to the Company trust quests, not to this spec.

## The chain

| Quest | Role | Status |
|---|---|---|
| `SmugglersTunnel` (this spec) | Started by Brossard. Tracks the discovery (both ends of the tunnel, the three accomplices) and the side the player picks | ready |
| Company trust quests: `ManagersBottle` → `WarehouseInventory`, then `WarehouseCellar` | Earn Basile Perrin's (the warehouse clerk's) trust; Brossard then sends the player to the cellar and Basile lends `Key_WarehouseCellar` | designed (ready) |
| Gang trust quests: `CompanyPaper` → `GatePayment` → `GangNightRun` | Earn Rocco's trust (open from the start): steal Basile's lading slips, carry Emil's coin (a skim closes the run), then the night run through the tunnel with the gang keys, kept afterwards. The run report asks "with me or with the Warden?" (replaces the Tunnel topic once the run starts). A Company ending (or `Refused`) closes them; a gang ending leaves Basile's quests open | implemented |

All the ways in meet at the same physical triggers (cellar end, tunnel, gang end), so this quest doesn't care
which route the player took:
- **Company:** the manager's key opens the cellar. The tunnel door is then picked, or opened with a looted or stolen key.
- **Gang:** the crate run walks the whole route.
- **Quick way:** keys or lockpicks only. The basement evidence gives the names, and Brossard or Rocco then hear about it.

## Story beats

1. **Brossard's hunch** (start). Tellier sends the player up to the Warden (Counted Twice edit, below). Brossard sums up
   what he knows (Vogel's tally, or a field hand who "steals a sack to eat, he doesn't run a market"). He thinks
   it's bigger: his cargo leaves counted twice, and yet the gang never runs short. He has no men to spare, and
   the ones he has wear the uniform he's asking about. The player should look into it when they can, and make
   friends with the gang if that's what it takes.
2. **The cellar's other door.** In the warehouse cellar's side room a door stands in the south wall, with a gang
   lock, not a Company one.
3. **The tunnel.** Behind it, a shored tunnel runs under the wilderness gate to a basement under the gang house,
   with a hidden door onto the gang's pier. The player can find it from either end.
4. **Who's in on it.** Evidence, any of:
   - **Rocco's dock tally**, in a crate in the basement. Its text is a run of chalked anecdotes:
     - *"Foggy night. The dock man counted 12 crates and wrote down 10. Paid him 6 coin."*
     - *"The gate guard let the second boat through. Paid him 5 extra, his daughter's ill again."*
     - *"The doorman slept on watch. Docked him 2 coin."*
   - **A tunnel key copy** in the Dock Guard's or the gate guard's chest, by their bed.
   - **The meeting:** 02–03 every night, the Dock Guard comes to the basement to settle the count with the
     doorman. A player who sneaks in and sees them sets `MeetingSeen`. Being spotted there is trespass on the
     gang's basement (warning, chase, fight).

   With evidence, the player confronts each man (one topic each). Every evidence choice names him, and the
   confrontations are optional.
5. **The side.**
   - **Company:** tell Brossard about the tunnel (both ends found), with or without the names. Nobody is removed
     (they're kept for later quests). The guards get a slap on the wrist (a month's pay), and
     Rocco's goods and money are seized.
   - **Gang:** tell Rocco "I've been through your tunnel" and pick "I'm with you". Rocco hands the player a cover
     story: he only took some field grain to feed his friends. The player tells Brossard that story. Brossard doesn't
     believe it's all, but it's all he can punish (Rocco has ties with the guards and the Company): a fine and a
     morning on the stage. Opens more gang relations and opportunities.

   Either side closes the other. No double-cross in this quest.

Fails only if Brossard dies ("Brossard is dead. Nobody else wants to know how the gang gets its goods."). Killing an accomplice only removes his evidence path.

---

## Prerequisites (system / scene work — separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Why | Notes |
|---|---|---|---|
| P1 | **Locks and keys on the route** (done, `spec-smuggling-route-locks-and-keys`) | The user wants all three doors locked, lockpickable at Lockpicking 1 | `Lockable` (`_requiredSkill` = `Skill_Begginer_Lockpicking`, `_keyItem`) on `Warehouse/CellarDoor` (`Key_WarehouseCellar`), `GangHouse/HiddenDoor` (`Key_GangBasement`), and **two new tunnel doors**, one at the cellar side room's opening and one at the basement mouth (`Key_GangTunnel`, one key for both). Built: `GangHouse/TunnelDoor_Basement` on the tunnel's last shoring frame outside the basement's west wall, `Warehouse/TunnelDoor_Cellar` in the side room's opening (each builder sets its lock), out of the bake. Keys are `KeyItemSO`s |
| P2 | **Key holders** (done, `spec-smuggling-route-locks-and-keys`) | Keys come from inventories and chests (no pickpocketing yet, see `docs/IDEAS.md`) | `Key_WarehouseCellar`: Warehouse Guard's inventory (loot), Warehouse Manager (Company trust quest). `Key_GangTunnel` + `Key_GangBasement`: doorman's inventory, `BrannsStash`. `Key_GangTunnel` copy: a sleeping chest (owned container) at the Dock Guard's bed and at the gate guard's bed (garrison barracks), each with a `ContainerTakeFact`. `Key_GangBasement` copy: Dock Guard's inventory (his way into the meeting, P5) |
| P3 | **Dock tally + basement crate** (done, `spec-smuggling-route-locks-and-keys`) | Quick-way evidence | `Item_DockTally` (`ItemSO.description` carries the anecdotes, readable in the inventory), in an owned crate in the basement (owner: doorman or Rocco), `ContainerTakeFact` → `WorldFact_Smuggling_DockTallyTaken` |
| P4 | **Route triggers** (done: spec-smuggling-discovery-triggers-and-basement-area; doorman slot of the meeting trigger filled in P8) | Steps 0–1 and the meeting | `WorldFactTrigger`s: side room (`CellarEndFound`), mid-tunnel (`TunnelWalked`), basement (`GangEndFound`), and the meeting (`MeetingSeen`: basement box, hours 2→3, required NPCs doorman **and** Dock Guard near the meeting spot) |
| P5 | **NPCs reach the basement** (done, `spec-npc-door-traversal`) | The 02–03 meeting | The Dock Guard carries `Key_GangBasement` and has a 02–03 Stand block at `Spot_DockGuard_Meeting` (label `Meeting`, 0.8 m east of `Spot_SmugglingMeeting`): he walks from his patrol behind the nets, unlocks and opens the hidden door, then closes and relocks it behind him, and leaves the same way at 03. `TunnelStrip` is gone: the tunnel is walkable for holders of `Key_GangTunnel` (Ketch, the doorman, since P8). The deck fallback is no longer needed |
| P10 | **NPCs open and close doors** (done, `spec-npc-door-traversal`) | The meeting walks the Dock Guard (and Ketch, P8) through the hidden door and the tunnel doors | Every door cuts its doorway out of the bake and is crossed by a `NavMeshLink`. Unlocked doors are open to every NPC (so chases follow the player through), and a locked door only to NPCs carrying its key. The NPC restores the door as it found it (closed, relocked). Details: `Assets/_Game/Scripts/World/INTERACTION.md` → NPCs and doors |
| P6 | **Basement restricted area** (done: same spec; owner Rocco by entity, doorman added in P8) | "Confront them, probably a fight" | `RA_GangBasement` (basement + tunnel's gang half), owned by the doorman (and Rocco). The existing trespass flow (warn → chase → `ShouldFightTrespasser`) gives the fight with no new code |
| P7 | **Seizure of Rocco's goods and money** (done, `spec-fact-driven-seizure`) | Company ending | `SmugglersTunnel/Seizure` (`FactSeizure`) on `Reported` / `ReportedAll`: `BrannsStash` (tally + keys spared), `BrannsFoodChest`, `GangHouseChest`, `BasementCrate` (gold and GangNightRun's bundles), `DropCrate` and Rocco's purse (25) go into `SmugglersTunnel/CompanyStrongbox` (tally room, Warehouse Guard's, locked), then `WorldFact_Smuggling_GoodsSeized`. The basement goods props go on `GoodsSeized` (`FactRemovedObject`, wired by the gang house builder; it also gained optional any-of facts). The two report `DialogueFact` assets exist already. Nobody is removed |
| P8 | **New NPCs** (done: `/NPC:create` for both + spec-place-smuggling-accomplices) | Accomplices | `GateGuard` (Emil Maurer) and `GangDoorman` (Ketch) placed in StartingTown with `KilledFact_GateGuard` / `_GangDoorman`. Emil: 21–06 the wilderness gateway, 06–14 Sleep in `GateGuardBed` (barracks `Bunk_1`, he owns bed and chest), 14–21 off duty by the garrison well. Ketch: 06–21 the deck by the hidden door, 02–03 the meeting spot, otherwise Sleep in `KetchBed` (`MafiaZone/worker-hut-28`); carries `Key_GangTunnel` + `Key_GangBasement`; in `MeetingTrigger._extraRequiredNpcs` and `RA_GangBasement`'s owners. Dock Guard leaves his patrol 02–03 for the meeting. Still open: the Dock Guard's identity (name, background), filled by `/quests:implement` |
| P11 | **Pickpocket marks** (done, `spec-pickpocket-teaching-and-marks`) | Expert pickpockets can lift the route's keys | Ketch's `Key_GangTunnel` + `Key_GangBasement` and a new `Key_GangTunnel` copy on Emil (the chest copy stays) are Heavy `PickpocketPockets` entries. Three quest **notes** read `NpcLacksItemFact`s (NPC + key): Ketch's basement key ("Ketch no longer has his key to the hidden door. While it stays locked, he can't get down to the count at two."), Ketch's tunnel key ("Ketch no longer has his tunnel key. He won't be using the tunnel."), Emil's key ("Emil Maurer no longer has the gang key he carried."). Without his basement key Ketch stops short of the meeting (behind the nets, 2.6 m flat from the spot, outside `MeetingTrigger`'s 1.8 m radius), so `MeetingSeen` can't be set while he lacks it **and the hidden door is locked**; a door the player left unlocked lets him in (doors only relock after an NPC passage). Only one evidence route; the other naming choices remain |
| P9 | **Counted Twice edits** (done with `/quests:implement`) | Tellier sends the player to Brossard | See Quest Dependencies → `edits` |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `SmugglersTunnel` (asset `Quest_SmugglersTunnel`) |
| `title` | Bigger Than It Looks |
| `description` | The Company's cargo is counted twice before it leaves the camp, and still the gang never runs short of goods to sell. Warden Brossard thinks somebody is helping them. He has no men to spare, so he wants me to find out how the goods get out. I can make friends with the gang if that helps. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Warden_Smuggling_Assigned` | `DialogueFact` | Start nodes `Start_Warden_Smuggling_Venn` and `Start_Warden_Smuggling_Pim` (both set it) |
| `WorldFact_Smuggling_CellarEndFound` | `WorldFact` | `WorldFactTrigger` in the warehouse cellar's side room, in front of the tunnel door (P4) |
| `WorldFact_Smuggling_TunnelWalked` | `WorldFact` | `WorldFactTrigger` mid-tunnel (P4) |
| `WorldFact_Smuggling_GangEndFound` | `WorldFact` | `WorldFactTrigger` in the gang house basement (P4) |
| `WorldFact_Smuggling_DockTallyTaken` | `WorldFact` | `ContainerTakeFact` on the basement crate, item `Item_DockTally` (P3) |
| `WorldFact_Smuggling_DockGuardKeyFound` | `WorldFact` | `ContainerTakeFact` on the Dock Guard's chest, item `Key_GangTunnel` (P2) |
| `WorldFact_Smuggling_GateGuardKeyFound` | `WorldFact` | `ContainerTakeFact` on the gate guard's chest, item `Key_GangTunnel` (P2) |
| `WorldFact_Smuggling_MeetingSeen` | `WorldFact` | Hour- and NPC-gated `WorldFactTrigger` in the basement, 02–03, doorman + Dock Guard there (P4) |
| `DialogueFact_DockGuard_Smuggling_Named` | `DialogueFact` | Any evidence choice in `Choice_DockGuard_Smuggling` |
| `DialogueFact_GateGuard_Smuggling_Named` | `DialogueFact` | Any evidence choice in `Choice_GateGuard_Smuggling` |
| `DialogueFact_GangDoorman_Smuggling_Named` | `DialogueFact` | Any evidence choice in `Choice_GangDoorman_Smuggling`; Rocco's "I'll carry it." in `Choice_StashOwner_Run` (`extraFacts`, GangNightRun: accepting the run names Ketch) |
| `DialogueFact_StashOwner_Smuggling_Joined` | `DialogueFact` | "I'm with you." in `Choice_StashOwner_Tunnel` |
| `DialogueFact_StashOwner_Smuggling_Refused` | `DialogueFact` | "I'm with the Warden." in `Choice_StashOwner_Tunnel` (in `RunSide`, hidden from a Carrier: `Mem_StashOwner_WardenSide`, spec-faction-9) |
| `DialogueFact_Warden_Smuggling_ReportedAll` | `DialogueFact` | Full report choice (route + three names) in `Choice_Warden_SmugglingReport` (both reports hidden from a Carrier: `FactionMemberFact_Gang`, spec-faction-9) |
| `DialogueFact_Warden_Smuggling_Reported` | `DialogueFact` | Route-only report choice |
| `DialogueFact_Warden_Smuggling_CoverStory` | `DialogueFact` | Rocco's cover story choice (gated on `Joined`) |
| `DialogueFact_StashOwner_SmugglingAfter_Paid` | `DialogueFact` | Start node `Start_StashOwner_SmugglingAfter_Joined` (Rocco pays the player's share, 40 gold) |
| `KilledFact_GateGuard`, `KilledFact_GangDoorman` | `KilledFact` | New NPCs' `PersistentID` (generated with the NPC; not read by the quest) |
| `QuestFact_SmugglersTunnel_Started` | `QuestFact` | IsStarted |
| `QuestFact_SmugglersTunnel_Completed` | `QuestFact` | IsCompleted |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_FarmReeve_Shortfall_ReportedGuard` | `DialogueFact` | Counted Twice: unlocks Brossard's Vogel version |
| `DialogueFact_FarmReeve_Shortfall_BlamedPim` | `DialogueFact` | Counted Twice: unlocks Brossard's Pim version |
| `KilledFact_DockGuard` | `KilledFact` | `Data/Enemies/StartingTown/Generic/` (not read) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Warden_Smuggling_Assigned
  entry: "Brossard thinks somebody is helping the gang get goods out of the camp. He has no men to spare, so he wants me to find out how they do it."

completedParts:     # ANY true → completed
  - fact:  DialogueFact_Warden_Smuggling_ReportedAll
    entry: "I told Brossard about the tunnel and named the men who keep it. The two guards lose a month's pay, and Rocco loses his goods and his purse."
  - fact:  DialogueFact_Warden_Smuggling_Reported
    entry: "I told Brossard about the tunnel between his cellar and the gang house. Rocco's goods are seized. I gave Brossard no names, so he paid me half of what he would have."
  - fact:  DialogueFact_Warden_Smuggling_CoverStory
    entry: "I told Brossard what Rocco wanted him told: a bit of field grain for friends, nothing more. Rocco will pay a fine and stand a morning on the stage, and he keeps his tunnel."

failedParts:        # only the giver's death (validator V24)
  - fact:  KilledFact_Warden
    entry: "Brossard is dead. Nobody else wants to know how the gang gets its goods."
```

---

## Steps

```
steps:
  - title: "The cellar's other door"
    description: "Find out how the gang gets its goods out of the camp. The Company's cargo leaves from the warehouse, so start with its cellar. The door is under the warehouse, on the river side."
    parts:
      - fact:  WorldFact_Smuggling_CellarEndFound
        entry: "In the cellar's side room there's a door with a gang lock on it, not a Company one."

  - title: "Where the tunnel goes"
    description: "Someone dug a way into the Company's cellar. Find where it starts."
    parts:
      - fact:  WorldFact_Smuggling_TunnelWalked
        entry: "Behind it, a shored tunnel runs under the wilderness gate."
      - fact:  WorldFact_Smuggling_GangEndFound
        entry: "It comes up in a basement under the gang house, with a hidden door onto the gang's pier."
    # Either end first: the step shows as soon as one part is true.

  - title: "Who's in on it"
    description: "Find out which men help Rocco with the tunnel, at both ends. I can also go to Brossard without their names: by day he's on the square, by the inner gate."
    parts:
      - fact:  DialogueFact_DockGuard_Smuggling_Named
        entry: "Dietmar Haas, the night dock guard, is paid to count twelve crates and write down ten."
      - fact:  DialogueFact_GateGuard_Smuggling_Named
        entry: "Emil Maurer, the night guard of the wilderness gate, is paid to let the gang's boats go by."
      - fact:  DialogueFact_GangDoorman_Smuggling_Named
        entry: "Ketch guards the gang's hidden door, the one behind the nets."
    # Optional: the route-only report doesn't need it.

  - title: "Tell Brossard"
    description: "Tell Brossard how the goods get out of the camp. By day he's on the square, by the inner gate."
    parts:
      - fact:  CountFact_SmugglersTunnel_Told_1      # any of the three endings; hand-in step, no entry

notes:              # shown while the quest is started and the fact is true; never needed to finish
  # NpcLacksItem notes on the accomplices' keys: see NPC Involvement.
  - fact:  QuestFact_WarehouseCellar_Started
    entry: "Brossard sent me to the docks, to talk to Basile Perrin at the warehouse."
  - fact:  QuestFact_GangNightRun_Completed
    entry: "Rocco trusts me with his keys and his tunnel."
  - fact:  DialogueFact_StashOwner_Smuggling_Joined
    entry: "Rocco wants Brossard told that he only took some field grain to feed his friends. Nothing else. By day Brossard is on the square, by the inner gate."
  - fact:  FactionMemberFact_Gang
    entry: "My name is in Rocco's ledger now, so I won't tell Brossard about the tunnel. Rocco knows what to tell him instead. By day he stands in front of the gang house on the lake shore, and from six in the evening he's at the gang's fire in Pitside."
  - fact:  KilledFact_DockGuard
    entry: "Dietmar Haas, the night dock guard, is dead. If he knew anything about the night barges, he can't tell me now."
  - fact:  KilledFact_GateGuard
    entry: "Emil Maurer, the night guard of the wilderness gate, is dead. If he knew anything about the boats on the lake, he can't tell me now."
  - fact:  KilledFact_GangDoorman
    entry: "Ketch, the gang's doorman, is dead. If he knew what's behind the nets, he can't tell me now."

# Until 2026-12-29 the first three notes were steps 3 to 5 ("Rocco's version", "Down at the docks", "A friend in the
# gang"). They were optional, so they stood as open steps on the other paths.
# Adding steps before the existing ones shifts QuestFact step indices: add them at the end, or edit through
# Quest Explorer, which remaps them.
```

---

## Quest Dependencies

```
reads:
  - DialogueFact_FarmReeve_Shortfall_ReportedGuard / _BlamedPim: unlock Brossard's start topic, one version per Counted Twice ending
edits:        # Counted Twice (TitheBarnShortfall), dialogue only; no fact, step or reward changes
  - Text_FarmReeve_Report_Guard and Text_FarmReeve_Report_Pim: add a closing sentence
      "And go up to the Warden. He asked to see whoever found my thief, and he doesn't ask twice."
  - Quest_TitheBarnShortfall completedParts entries (both): append " Tellier says the Warden wants a word."
  - docs/World/Quests/TitheBarnShortfall.md: record the same edits
read_by:
  - WarehouseCellar: Brossard's cellar topic unlocks on QuestFact_SmugglersTunnel_Started; completes on WorldFact_Smuggling_CellarEndFound
  - ManagersBottle / WarehouseInventory: Company trust quests, open from the start; an honest WarehouseInventory report (DialogueFact_WarehouseManager_Inventory_Clean) lets Basile lend the cellar key
  - Gang trust quests (to design): unlock on QuestFact_SmugglersTunnel_Started and/or DialogueFact_StashOwner_VennSentYou; the crate run sets the route WorldFacts by walking it
  - Mem_StashOwner_SmugglingAfter_Joined: the hook for later gang quests
  - Later quests that use the accomplices (they are kept, not removed): read ReportedAll / Reported / CoverStory
```

---

## NPC Involvement

```
npcs:
  - npc: Warden (Warden Brossard, npc-006)
    exists: true
    folder: Assets/_Game/Data/NPCs/Warden/

    memories:
      - asset: Mem_Warden_Smuggling_Venn
        unlock:     [DialogueFact_FarmReeve_Shortfall_ReportedGuard]
        invalidate: [DialogueFact_Warden_Smuggling_Assigned]
        dialogue_topic: Smuggling   # "Tellier said you wanted to see me."
        # Start node sets DialogueFact_Warden_Smuggling_Assigned.
        dialogue:
          - NPC: "Tellier brought me a slip of chalk with a guard's initials on it. Three sacks a week. No guard takes that risk unless he has a buyer, and a man who buys grain will buy other goods too."
          - → Text_Warden_Smuggling_Shared

      - asset: Mem_Warden_Smuggling_Pim
        unlock:     [DialogueFact_FarmReeve_Shortfall_BlamedPim]
        invalidate: [DialogueFact_Warden_Smuggling_Assigned]
        dialogue_topic: Smuggling   # "Tellier said you wanted to see me."
        # Start node sets DialogueFact_Warden_Smuggling_Assigned.
        dialogue:
          - NPC: "Tellier gave me a field hand. A field hand steals a sack because he is hungry, and he eats it. The gang sells far more than he could ever have taken, so somebody else is supplying it."
          - → Text_Warden_Smuggling_Shared

        # Shared chain (both start nodes continue here):
          - NPC (Shared): "My cargo is counted twice before it leaves this camp, by men I pay. And still the gang never runs short of goods to sell. Either my men can't count, or they are lying to me."
          - NPC (Shared_2): "I have no men to spare, and I can't send a guard to ask questions about the guards. You're new. Nobody has bribed you yet. Find out how the goods get out. Make friends with the gang if that's what it takes. I won't ask what you did, only what you learned."

      - asset: Mem_Warden_SmugglingReport
        unlock:     [DialogueFact_Warden_Smuggling_Assigned]
        invalidate: [DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_CoverStory]
        dialogue_topic: SmugglingReport   # "About the cargo."
        dialogue:
          - NPC: "Well? Have you found something, or have you come to tell me you haven't?"
          - Player: "There's a tunnel from your cellar to the gang house. Your dock man, your gate man and the gang's doorman keep it."  → Text_Warden_Report_All  [sets: DialogueFact_Warden_Smuggling_ReportedAll]  [requires: Mem_Warden_GateAllNamed]
          - Player: "There's a tunnel from your warehouse cellar to the gang house."  → Text_Warden_Report_Route  [sets: DialogueFact_Warden_Smuggling_Reported]  [requires: Mem_Warden_GateRoute]
          - Player: "It's Rocco. He takes field grain to feed his friends. That's all there is."  → Text_Warden_Report_Cover  [sets: DialogueFact_Warden_Smuggling_CoverStory]  [requires: Mem_Warden_GateJoined]
          - Player: "Not yet."  → END
          - NPC (All): "A tunnel out of my own cellar, and two of my own men helping them. They lose a month's pay. My men go down now and seize Rocco's goods, and his purse with them. Forty coin. It does not clear your debt, but for once somebody earned it."
          - NPC (Route): "A tunnel, and you can't tell me who runs it. My men go down now and seize Rocco's goods. The names would have doubled this. Twenty coin. You still owe your debt."
          - NPC (Cover): "Field grain, for his friends. I don't believe that is all of it, and he will know I don't. But it is enough to punish him for. Rocco pays for the grain and stands a morning on the stage. Now go."

      - asset: Mem_Warden_GateRoute          # gate memory, no start dialogue
        unlock:     [WorldFact_Smuggling_CellarEndFound, WorldFact_Smuggling_GangEndFound]
        invalidate: [DialogueFact_StashOwner_Smuggling_Joined]

      - asset: Mem_Warden_GateAllNamed       # gate memory
        unlock:     [WorldFact_Smuggling_CellarEndFound, WorldFact_Smuggling_GangEndFound, DialogueFact_DockGuard_Smuggling_Named, DialogueFact_GateGuard_Smuggling_Named, DialogueFact_GangDoorman_Smuggling_Named]
        invalidate: [DialogueFact_StashOwner_Smuggling_Joined]

      - asset: Mem_Warden_GateJoined         # gate memory
        unlock:     [DialogueFact_StashOwner_Smuggling_Joined]
        invalidate: []

  - npc: StashOwner (Rocco, npc-003)
    exists: true
    folder: Assets/_Game/Data/NPCs/StashOwner/

    memories:
      - asset: Mem_StashOwner_Tunnel
        unlock:     [QuestFact_SmugglersTunnel_Started, WorldFact_Smuggling_GangEndFound]
        invalidate: [DialogueFact_StashOwner_Smuggling_Joined, DialogueFact_StashOwner_Smuggling_Refused, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, QuestFact_GangNightRun_Started, KilledFact_Warden]
        # QuestFact_GangNightRun_Started added by GangNightRun: once Rocco sends the player through the tunnel himself,
        # the side question moves to his run report (Mem_StashOwner_RunReport_Voss) or RunSide topic.
        dialogue_topic: Tunnel   # "I've been through your tunnel."
        dialogue:
          - NPC: "Have you, now. I've had men thrown in the lake for knowing about it. The tunnel's mine, newcomer, and so are the boats and the men at both ends of it. So tell me, slowly: are you with me, or with the Warden?"
          - Player: "I'm with you."  → Text_StashOwner_Tunnel_Joined  [sets: DialogueFact_StashOwner_Smuggling_Joined]
          - Player: "I'm with the Warden."  → Text_StashOwner_Tunnel_Refused  [sets: DialogueFact_StashOwner_Smuggling_Refused]
          - NPC (Joined): "Good. Then go up to Brossard and tell him this: Rocco takes a bit of field grain to feed his friends, and nothing else. He'll fine me and stand me on the stage for a morning, and then everyone goes back to work. Brossard gets his thief, I keep my tunnel, and you get a friend who pays. Do it soon."
          - NPC (Refused): "Then go and tell him. He'll take my goods and dock two guards a month's pay, and that's all he'll do. I'll still be here afterwards, newcomer. Remember that."

      - asset: Mem_StashOwner_SmugglingAfter_Joined
        unlock:     [DialogueFact_Warden_Smuggling_CoverStory]
        invalidate: [DialogueFact_StashOwner_SmugglingAfter_Paid]
        dialogue_topic: SmugglingAfter   # "About Brossard."
        # One-shot: the start node sets DialogueFact_StashOwner_SmugglingAfter_Paid, which carries Rocco's 40 gold
        # (decided 2026-11-28: Rocco pays, not Brossard). Later gang quests bring their own hook topic.
        dialogue:
          - NPC: "A morning on the stage and a fine I'll have back in a week. Cheap. You kept your mouth shut and said the right thing, which is more than most. Here's your share."

      - asset: Mem_StashOwner_SmugglingAfter_Reported
        unlock:     [DialogueFact_Warden_Smuggling_Reported]   # also ReportedAll: needs a second memory (AND-only unlocks), same topic and dialogue
        invalidate: []
        dialogue_topic: SmugglingAfter
        dialogue:
          - NPC: "My chest is light, newcomer, and my purse is lighter. Brossard's men carried it all up the hill, counted twice. I don't forget who showed them the way."
      # Mem_StashOwner_SmugglingAfter_ReportedAll: unlock [DialogueFact_Warden_Smuggling_ReportedAll], same dialogue.

  - npc: DockGuard (npc-013, name to set: Dietmar Haas)
    exists: true
    folder: Assets/_Game/Data/NPCs/DockGuard/
    identity_notes: >
      Fill in the draft sheet: night watch of the docks, in on the smuggling for the extra coin a guard's wage
      never gives. Counts barge cargo out and chalks it short. Keeps a tunnel key copy in the chest by his
      barracks bed. Leaves his patrol 02–03 for the basement meeting. Rule kept: every line ends on the rule.

    memories:
      - asset: Mem_DockGuard_Smuggling
        unlock:     [QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_DockGuard_Smuggling_Named, DialogueFact_StashOwner_Smuggling_Joined, QuestFact_SmugglersTunnel_Completed]
        dialogue_topic: Smuggling   # "About the night barges."
        dialogue:
          - NPC: "The barges go out counted, signed and closed, same as every night. Nothing to ask about. So, off my dock."
          - Player: "Rocco's tally says the dock man counts twelve crates and writes down ten."  → Text_DockGuard_Smuggling_Named  [sets: DialogueFact_DockGuard_Smuggling_Named]  [requires: Mem_DockGuard_GateTally]
          - Player: "Why does a Company guard keep a gang key in his chest?"  → Text_DockGuard_Smuggling_Named  [sets: DialogueFact_DockGuard_Smuggling_Named]  [requires: Mem_DockGuard_GateKey]
          - Player: "I saw you in the gang's basement last night."  → Text_DockGuard_Smuggling_Named  [sets: DialogueFact_DockGuard_Smuggling_Named]  [requires: Mem_DockGuard_GateMeeting]
          - Player: "Nothing."  → END
          - NPC (Named): "All right. They pay me to count twelve crates and write down ten, and I don't ask what's in them. Tell Brossard, and I lose a month's pay. But if Rocco hears it was you, he'll have you thrown in the lake. The docks close at nine. Out."

      - asset: Mem_DockGuard_SmugglingAfter
        unlock:     [DialogueFact_Warden_Smuggling_ReportedAll]
        invalidate: []
        dialogue_topic: SmugglingAfter   # "About Brossard."
        dialogue:
          - NPC: "You told Brossard about my count. He's taken a month's pay off me. So now twelve crates go out and I write down twelve, same as the rule says. And the docks close at nine. Out."

      - asset: Mem_DockGuard_GateTally     # gate memories, no start dialogue
        unlock: [WorldFact_Smuggling_DockTallyTaken]
      - asset: Mem_DockGuard_GateKey
        unlock: [WorldFact_Smuggling_DockGuardKeyFound]
      - asset: Mem_DockGuard_GateMeeting
        unlock: [WorldFact_Smuggling_MeetingSeen]

  - npc: GateGuard (Emil Maurer)
    exists: true
    identity_notes: >
      Company guard (Faction_Company), late 20s, night post at the wilderness gate (21–06; Zoller works it 14–21).
      A sick daughter back in the kingdom (no women or girls live in the Company encampment) and a wage that
      doesn't cover the healer there: he sends money home with the barges, and the gang pays the difference. Nervous, apologetic, too honest a face for it. Sleeps by day in a garrison barracks bed with
      a chest holding a tunnel key copy. Company armour + short sword (NpcArmament). Folder `GateGuard/`, placed (spec-place-smuggling-accomplices).

    memories:
      - asset: Mem_GateGuard_Greeting
        unlock:     []
        invalidate: []
        dialogue_topic: Greeting
        dialogue:
          - NPC: "Gate's shut till dawn. I'm sorry, I don't make the hours. Back to the tents, please."

      - asset: Mem_GateGuard_Smuggling
        unlock:     [QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_GateGuard_Smuggling_Named, DialogueFact_StashOwner_Smuggling_Joined, QuestFact_SmugglersTunnel_Completed]
        dialogue_topic: Smuggling   # "About the boats on the lake."
        dialogue:
          - NPC: "Boats? I watch the road, not the water. There's nothing on the lake at night but fog."
          - Player: "Rocco's tally says the gate let the second boat through, for five extra."  → Text_GateGuard_Smuggling_Named  [sets: DialogueFact_GateGuard_Smuggling_Named]  [requires: Mem_GateGuard_GateTally]
          - Player: "There's a gang key in the chest by your bed."  → Text_GateGuard_Smuggling_Named  [sets: DialogueFact_GateGuard_Smuggling_Named]  [requires: Mem_GateGuard_GateKey]
          - Player: "Nothing."  → END
          - NPC (Named): "Five coins a boat. My daughter's ill at home, and the healer wants more than the Company pays me in a month. I don't carry anything, I don't touch anything. I look at the road when the boats go by. That's all. Please. That's all it is."

      - asset: Mem_GateGuard_SmugglingAfter
        unlock:     [DialogueFact_Warden_Smuggling_ReportedAll]
        invalidate: []
        dialogue_topic: SmugglingAfter   # "About Brossard."
        dialogue:
          - NPC: "You told Brossard about me and the boats. I've lost a month's pay for it. I'm sorry, I know I took Rocco's coin. But that money was for my daughter's healer. Please, just let me watch the road."

      - asset: Mem_GateGuard_GateTally
        unlock: [WorldFact_Smuggling_DockTallyTaken]
      - asset: Mem_GateGuard_GateKey
        unlock: [WorldFact_Smuggling_GateGuardKeyFound]
      - asset: Mem_GateGuard_GatePaid / Mem_GateGuard_GateSkimmed   # added by GatePayment (2026-11-30)
        unlock: [DialogueFact_GateGuard_Gate_Paid] / [DialogueFact_GateGuard_Gate_Skimmed]
        # gate two rows "I handed you Rocco's coin myself." in Choice_GateGuard_Smuggling (both → Named), before "Nothing."

  - npc: GangDoorman (Ketch)
    exists: true
    identity_notes: >
      Gang member (Faction_Neutral like Rocco, owner of RA_GangBasement), early 30s, Rocco's man. Big, slow to
      speak, loyal to whoever pays. By day stands on the gang house deck by the hidden door; 02–03 in the
      basement settling the count with the Dock Guard; sleeps in MafiaZone/worker-hut-28. Carries Key_GangTunnel and
      Key_GangBasement (lootable after a knockout). Folder `GangDoorman/`, placed (spec-place-smuggling-accomplices).

    memories:
      - asset: Mem_GangDoorman_Greeting
        unlock:     []
        invalidate: [DialogueFact_StashOwner_Run_Accepted]
        # Run_Accepted added by GangNightRun: Mem_GangDoorman_Greeting_Run takes over ("Nets. Drying. You know what's
        # behind them. Don't say it out loud.")
        dialogue_topic: Greeting
        dialogue:
          - NPC: "Nets. Drying. Nothing to see. Rocco's out front if you want him. If he wants you, he'll call."

      - asset: Mem_GangDoorman_Smuggling
        unlock:     [QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_GangDoorman_Smuggling_Named, DialogueFact_StashOwner_Smuggling_Joined, QuestFact_SmugglersTunnel_Completed, DialogueFact_StashOwner_Run_Accepted]
        # DialogueFact_StashOwner_Run_Accepted added by GangNightRun: Rocco has sent the player through the door, so
        # Ketch no longer denies it. Rocco's "I'll carry it." also sets DialogueFact_GangDoorman_Smuggling_Named
        # (ChoiceOption.extraFacts): accepting the run names Ketch for step 3 and Brossard's report-all option.
        dialogue_topic: Smuggling   # "What's behind the nets?"
        dialogue:
          - NPC: "Wall. Behind the nets there's a wall. Walls are dull."
          - Player: "Rocco docked you two for sleeping on watch. It's in his tally."  → Text_GangDoorman_Smuggling_Named  [sets: DialogueFact_GangDoorman_Smuggling_Named]  [requires: Mem_GangDoorman_GateTally]
          - Player: "I saw you and the dock guard counting coin in the basement."  → Text_GangDoorman_Smuggling_Named  [sets: DialogueFact_GangDoorman_Smuggling_Named]  [requires: Mem_GangDoorman_GateMeeting]
          - Player: "Nothing."  → END
          - NPC (Named): "Two coins. He wrote that down? Of course he did. Fine. I guard this door, and I get paid for it. That's all I'll tell you. Now go, before I'm told to stop you."

      - asset: Mem_GangDoorman_GateTally
        unlock: [WorldFact_Smuggling_DockTallyTaken]
      - asset: Mem_GangDoorman_GateMeeting
        unlock: [WorldFact_Smuggling_MeetingSeen]
```

Gate memories have no start dialogue: each is used by a gated choice of the same NPC (V15, V17).

---

## Rewards

```
rewards:
  onStart: null

  onStepCompleted:
    - stepIndex: 1      # Where the tunnel goes
      xp: 100
    - stepIndex: 2      # Who's in on it
      xp: 100

  onCompleted:          # every ending
    xp: 150

  # Per-ending gold: PlayerRewardSO on the DialogueFact (RewardFactType = Dialogue)
  onDialogue:
    - fact: DialogueFact_Warden_Smuggling_ReportedAll
      gold: 40
    - fact: DialogueFact_Warden_Smuggling_Reported
      gold: 20
    - fact: DialogueFact_StashOwner_SmugglingAfter_Paid
      gold: 40          # Rocco's pay, given in his one-shot "About Brossard." topic after the cover story (not at Brossard)

  onFailed: null
```

---

## Implementation Checklist

- [x] Prerequisites P1–P8 shipped (P8: `spec-place-smuggling-accomplices`), P9 edits done (`Text_FarmReeve_Report_Guard_2`,
  last sentence of `Text_FarmReeve_Report_Pim`, both Counted Twice completed entries, `TitheBarnShortfall.md`)
- [x] Fact assets created — `Assets/_Game/Data/Facts/`: `DialogueFact_Warden_Smuggling_Assigned`, `_CoverStory`
  (`_Reported` / `_ReportedAll` existed), `DialogueFact_DockGuard_Smuggling_Named`, `DialogueFact_GateGuard_Smuggling_Named`,
  `DialogueFact_GangDoorman_Smuggling_Named`, `DialogueFact_StashOwner_Smuggling_Joined`, `_Refused`,
  `DialogueFact_StashOwner_SmugglingAfter_Paid`, `QuestFact_SmugglersTunnel_Started`, `_Completed`, `_Step1`, `_Step2`.
  WorldFacts and KilledFacts came with P2–P8
- [x] QuestSO created — `Assets/_Game/Data/Quests/SmugglersTunnel/Quest_SmugglersTunnel.asset` (4 steps, 3 completed parts)
- [x] NPCs created — `GateGuard`, `GangDoorman` (and placed); DockGuard sheet filled (Dietmar Haas, `entityName` set)
- [x] Dialogue chains + memories created:
  - Warden: `Dialogues/Smuggling/` (Start Vogel / Pim, Text Vogel / Pim / Shared / Shared_2), `Dialogues/SmugglingReport/`
    (Start, Choice, Text Report_All / _Route / _Cover); `Mem_Warden_Smuggling_Venn`, `_Pim`, `_SmugglingReport`,
    `_GateRoute`, `_GateAllNamed`, `_GateJoined`
  - StashOwner: `Dialogues/Tunnel/` (Start, Choice, Text Joined + `_2`, Refused), `Dialogues/SmugglingAfter/` (Start / Text
    Joined, Start / Text Reported); `Mem_StashOwner_Tunnel`, `_SmugglingAfter_Joined`, `_SmugglingAfter_Reported`,
    `_SmugglingAfter_ReportedAll`
  - DockGuard: `Dialogues/Smuggling/` (Start, Choice, Text Named); `Mem_DockGuard_Smuggling`, `_GateTally`, `_GateKey`, `_GateMeeting`
  - GateGuard: `Dialogues/Greeting/` ("What do you guard here?"), `Dialogues/Smuggling/`; `Mem_GateGuard_Greeting`,
    `_Smuggling`, `_GateTally`, `_GateKey`
  - GangDoorman: `Dialogues/Greeting/` ("What's on this deck?"), `Dialogues/Smuggling/`; `Mem_GangDoorman_Greeting`,
    `_Smuggling`, `_GateTally`, `_GateMeeting`
- [x] PlayerRewardSO assets created — `Assets/_Game/Data/Rewards/PlayerReward_SmugglersTunnel_Step1` (100 XP), `_Step2`
  (100 XP), `_Completed` (150 XP), `_ReportedAll` (40 gold), `_Reported` (20 gold), `_BrannsShare` (40 gold, on `_Paid`)
- [x] Registered — `QuestEventsManager` (synced) and `QuestLogUI._allQuests`
- [x] `quest_report SmugglersTunnel` shows no Error / Warning (audit: 0 issues on this quest and on all 99 memories)
- [x] Deferred trust steps added once the trust quests exist ("Down at the docks", "A friend in the gang"); notes since 2026-12-29
