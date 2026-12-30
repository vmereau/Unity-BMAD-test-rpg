# CLAUDE.md — Assets/_Game/Data/NPCs/StashOwner

> Loaded when Claude accesses this NPC's data. Character sheet for Rocco — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Rocco (npc-003) |
| **Nickname / Known As** | Stash Owner |
| **Profession** | Veteran laborer, gang house resident |
| **Faction / Affiliation** | The gang's quartermaster: its goods, runs, coin and ledger. **Not its leader**: that is the Kingpin, the old barber-surgeon in the house above the fight pit. The faction is still called **Rocco's Crew** in the game, to be revised (`docs/IDEAS.md` → Who leads the gang) (`Faction_Gang`, combat and service faction since spec-faction-9). Authority NPC of the gang: takes its fines |
| **Location** | The top of the ramp, before his gang house door, 06:00–18:00, then the gang fire until morning |
| **Age** | Early 40s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | TBD |
| **Traits** | Domineering, calculating, possessive |
| **Fears / Flaws** | Losing the comfortable position he carved out; treats other workers as potential thieves |
| **Desires / Goals** | Keep his supplies and his leverage |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Possessive: says what is his first |
| **Tone** | Blunt, possessive, quietly threatening |
| **Vocabulary** | Plain; "mine" comes up a lot; thinks in debts and favours owed |
| **Quirks** | Says what's his before anything else; threats are practical, never theatrical; calls the player "newcomer", never adventurer |
| **Taboo Topics** | Who he sells information to |

**Sample line:**
> "My corner, my supplies and my business. You're new, so I'll say it once and slowly: keep walking, and keep your hands where they are."

---

## Background

Rocco hoards better food and trades information about other workers to the Company. Fabien knows about the stash and
regards Rocco with casual contempt.

## Dialogue Writing Rules (NPC-specific)

- TBD

---

## Gameplay Notes

- Ordinary theft witnessing, pursuit and scolding apply; no quest-specific fight or debt.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | Instance and his two chests under hand-owned `HiddenStashQuest`, outside `Area1_Blockout` |
| Dialogues | `Dialogues/Greeting/`; `Dialogues/VennSentYou/` (`Mem_StashOwner_VennSentYou`: unlocked by `DialogueFact_BarnGuard_DealStruck`, invalidated by its own fact or `DialogueFact_FarmReeve_Shortfall_ReportedGuard`) |
| SmugglersTunnel | `Dialogues/Tunnel/` ("I've been through your tunnel.": join → `DialogueFact_StashOwner_Smuggling_Joined`, refuse → `_Refused`), `Dialogues/SmugglingAfter/` ("About Brossard.": after the cover story, one-shot, pays the player's 40 via `DialogueFact_StashOwner_SmugglingAfter_Paid`; after a report, repeatable, two memories share the start node) |
| Gang trust quests | Chain `CompanyPaper` → `GatePayment` → `GangNightRun` (`docs/World/Quests/`), closed by any Company side (`Warden_Smuggling_Reported` / `_ReportedAll`, `StashOwner_Smuggling_Refused`) and by Company membership (`Data/Facts/Factions/FactionMemberFact_Company`, on the same 11 memories and the 3 quests' failed parts; spec-faction-8), latched by `DialogueFact_Warden_Audience_Joined` (spec-faction-9: beside it in the memories, in its place in the quests' failed parts; an expelled runner stays out). Built so far: `Dialogues/Work/` ("Got any work for me?", open from the start: `Mem_StashOwner_Work`, sets `DialogueFact_StashOwner_Paper_Accepted`; "I've already got them.", shown only while the player holds
`Item_LadingSlips`, hands them in on the spot: `_Accepted` + `_Given` through `extraFacts` → `Text_StashOwner_Work_AlreadyGot`) and `Dialogues/Paper/` ("About the Company paper.", hand in `Item_LadingSlips` → `DialogueFact_StashOwner_Paper_Given`, 15 gold: `Mem_StashOwner_Paper`); `Dialogues/Gate/` ("Got more work?", after `CompanyPaper`: gives 10 gold for Emil → `DialogueFact_StashOwner_Gate_Accepted`) and `Dialogues/GateReport/` ("Emil has his coin.", one memory per ending: `_Gate_Clean` 100 XP opens the night run, `_Gate_Short` 50 XP doesn't) and `Dialogues/EmilDead/` ("Emil is dead.", `Mem_StashOwner_EmilDead`: Emil died before he was paid; `DialogueFact_StashOwner_Gate_EmilDead` fails the quest; `Mem_StashOwner_Gate` closes on `KilledFact_GateGuard`); `GangNightRun`: `Dialogues/Run/` ("Got proper work?", `Mem_StashOwner_Run`, "I'll carry it." → `DialogueFact_StashOwner_Run_Accepted`, the gang keys on quest start), `Dialogues/RunReport/` ("The run's in the crate.", once the bundles are stowed; `Mem_StashOwner_RunReport` or, while Brossard's quest runs, `_RunReport_Voss`, which goes on to the side question; `_RunReport_CoverTold` / `_RunReport_WardenDead` open the plain report once the cover story is told or Brossard is dead; both start nodes set `DialogueFact_StashOwner_Run_Done`), `Dialogues/RunSide/` ("Brossard has me asking about his cargo.", `Mem_StashOwner_RunSide`; `Choice_StashOwner_RunSide` reuses the Tunnel answers, gated by `Mem_StashOwner_GateUndecided` / `_GateJoined`; "I'm with the Warden." by `Mem_StashOwner_WardenSide` = GateUndecided + `FactionMemberFact_Gang`, so a Carrier can only answer "I'm with you.", spec-faction-9). `Mem_StashOwner_Tunnel` closes once the run starts; `_Tunnel` and `_RunSide` close when Brossard dies |
| Chests | In the gang house, all owned by him: `BrannsFoodChest` (bread, apples), `BrannsStash` (25 gold, `Item_BrannsTally`, the two gang keys, a silver plate; the tally is TitheBarnShortfall's proof, a second `ContainerTakeFact` sets `WorldFact_GangStash_TallyTaken`) and the locked `GangHouseChest`. All three are seized with Rocco's purse (25 gold, he doesn't trade) on a Company report: `SmugglersTunnel/Seizure`, tally and keys spared (`Scenes/STARTING_TOWN.md` → Smuggling route holders) |
| Gang join (spec-faction-8-join-the-crew) | `Dialogues/Ledger/` ("The run's done. What's next?", `Mem_StashOwner_Ledger`: gate = the three gang quests completed; invalidated by `DialogueFact_StashOwner_Ledger_Joined` / `QuestFact_CrewLedger_Failed`; repeatable). "Write it." → `[Join Faction_Gang]` + `_Heard` + `_Joined`; "Not yet." → `_Heard`. Quest `CrewLedger` (`docs/World/Quests/CrewLedger.md`), armor `Armor_GangLeathers` on its reward. Ledger voice: names in ink (crew) vs chalk (everyone else) |
| Gang fine | `Dialogues/Fine/` ("I've come about the blood money.", `Mem_StashOwner_Fine`, `shunnedAccess` FineTopic): `PayFine` `Faction_Gang`, 40g + 20g per extra fine record the gang owns (spec-fine-records: a gang member's death; the Company asks its own fine for it too, paid to Brossard) |
| Brush-off lines | `Barks_StashOwner_BrushOff` (this folder, `NPC_StashOwner._brushOffBarks`): replaces the gang's shared set, whose lines name Rocco |
| Shunned access (spec-faction-8) | Rocco serves `Faction_Gang`, so a gang shun hides his topics. Quest hand-ins stay while their quest runs (`shunnedAccess` QuestInProgress): `Paper` (CompanyPaper), `GateReport_Clean` / `_Short` / `EmilDead` (GatePayment), `RunReport` / `_RunReport_Voss` (GangNightRun), `Tunnel` / `RunSide` (SmugglersTunnel), `VennSentYou` (TitheBarnShortfall). Offers (`Work`, `Gate`, `Run`, `Ledger`) stay hidden. The ledger and Ketch's pointer also close on `FactionMemberFact_Company` (saves from before the pair) |
