# Quest Spec — CrewLedger

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/CrewLedger.md`
> Built by `spec-faction-8-join-the-crew` (player faction system, story 8). Check with `/quests:audit CrewLedger`.

The gang's binding act (`faction-rules.md` → Slice-1 data), mirroring Voss's audience (`CompanyAudience.md`). Once the
player has finished Brann's trust chain (`CompanyPaper` → `GatePayment` → `GangNightRun`), Brann offers to write the
player's name in his ledger "in ink, not chalk". He warns what that closes; the player can back out and come back any
time. Accepting makes the player a member of **Brann's Crew** (`Faction_Gang`) at rank 1, **Carrier**, and gives the
entry armor. The quest is tagged as the gang's join chain, so joining the Company (exclusive pair) closes it.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `CrewLedger` (asset `Data/Quests/CrewLedger/Quest_CrewLedger`) |
| `title` | Ink, Not Chalk |
| `description` | Brann writes his own men's names in his ledger in ink, and everyone else's in chalk. He offered to write mine in ink. If I accept, the Company will never take me. |
| `joinChainOf` | `Faction_Gang` |
| `joinChainClosedEntry` | I joined the Company, so Brann won't write my name in his ledger now. |

## Parts

| Part | Fact | Entry |
|---|---|---|
| Start | `DialogueFact_StashOwner_Ledger_Heard` (both answers of `Choice_StashOwner_Ledger`) | Brann offered to write my name in his ledger, in ink. That means joining the gang, and Voss would never take me into the Company. Brann won't wait for my answer for ever. |
| Completed | `DialogueFact_StashOwner_Ledger_Joined` ("Write it.", `extraFacts`) | My name is in Brann's ledger now. I'm a carrier for his crew, and the clothes that go with it are mine. |
| Failed | `KilledFact_StashOwner` | Brann is dead. Nobody is left to write my name in ink. |
| Failed | `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` | I showed Voss the tunnel. Brann won't have my name in his book now. |
| Failed | `DialogueFact_StashOwner_Smuggling_Refused` | I told Brann I'm with the Warden. He won't write my name in his ledger now. |
| (tag) | gang join chain closed (the player joined the Company) | the `joinChainClosedEntry` above |

No steps. `QuestFact_CrewLedger_Started` / `_Completed` / `_Failed` in `Data/Facts/`. The betrayal parts cover a player
who finished the run and then sided with the Company in `SmugglersTunnel`.

## Gate

`QuestFact_CompanyPaper_Completed`, `QuestFact_GatePayment_Completed`, `QuestFact_GangNightRun_Completed`, all true. Only
the clean `GatePayment` ending opens the run, so the chain can only complete through it; the V21 Info on
`GatePayment_Completed` is intended.

## NPCs

| NPC | Memory | Topic | Notes |
|---|---|---|---|
| Brann | `Mem_StashOwner_Ledger` (gate; invalidated by `_Joined`, `QuestFact_CrewLedger_Failed`, `FactionMemberFact_Company`) | "The run's done. What's next?" (repeatable) | Warning: Voss's door shuts for good; a murdered crewman means struck out, no buying back; Osgar's and Pell's work stays open. Accept: `[Join Faction_Gang]` (first rank, Carrier). Not shown while the gang shuns the player |
| Ketch | `Mem_GangDoorman_LedgerPointer` (gate; invalidated by its fact, `_Heard`, `QuestFact_CrewLedger_Failed`, `FactionMemberFact_Company`) | "Anything for me?" (one-shot) | "Brann wants you. Ledger." |
| Brann | `Mem_StashOwner_Fine` | "I've come about the blood money." | The gang's fine topic (`shunnedAccess` FineTopic, shown only while the gang earned-shuns the player): `PayFine` 40g + 20g per extra unpaid murder |

## Closing the other side

- Joining the gang closes the Company's join chain: `CompanyAudience` fails with its closed-chain entry, and Voss's
  audience and the Pell / Osgar pointers close (they read `QuestFact_CompanyAudience_Failed`).
- Joining the Company closes this quest (the ledger and the pointer read `QuestFact_CrewLedger_Failed`) and, through
  `FactionMemberFact_Company` (latched by `DialogueFact_Warden_Audience_Joined`), every gang offer (`CompanyPaper.md` → Side rule).
- A Former member of either side can't join the other: the join chain closed at the join and never reopens.

## Known limits

- Killing Brann before the offer keeps the quest out of the log (the Failed tab lists only started quests).
- A Carrier can't betray the tunnel (spec-faction-9): `FactionMemberFact_Gang` closes Voss's two report choices and
  Brann's "I'm with the Warden." (`Mem_StashOwner_WardenSide`); "I'm with you." then opens Voss's cover story.

## Rewards

`PlayerReward_CrewLedger_Completed` (Quest, IsCompleted): `Armor_GangLeathers` "Reinforced Work Clothes" ×1, given, not
equipped. No XP. The join act is on the choice, not the reward.
