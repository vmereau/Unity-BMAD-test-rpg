---
title: 'Fine records: one record per murder death, owned by the victim''s factions and the area law, paid per owner'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: '3134a9bc'
context:
  - '{project-root}/_bmad-output/forge/witnessed-murder-fight/forged-idea.md'
  - '{project-root}/Assets/_Game/Scripts/Factions/CLAUDE.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-murder-fight.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A final murder only adds +1 to a per-faction `unpaidMurders` count of the victim's catalog factions, so a plain worker's murder (`Faction_Neutral`) has no owner and nobody remembers who died. Story 4 (last) of the witnessed-murder forge.

**Approach:** `PlayerFactionState` keeps **fine records**: one per death of a final murder, naming the victim, owned by the victim's catalog factions + the area law (`AreaLaw.CurrentLaw`). Each owner shuns the player while it owns a record and is paid separately at its authority; paying removes it from its records; an ownerless record is gone.

## Boundaries & Constraints

**Always:**
- **Owners** (pure `MurderRules.FineOwners`) = the victim's catalog factions (combat + service) + the area law, catalog-listed, deduplicated, in that order. The law is **not** an owner when it is hostile to one of the victim's factions (combat lists either way, or catalog `AreFactionsHostile`). The law is read when the victim joins the pending murder (not at settling) and saved per victim.
- **Recording:** at final, one record per death (`RecordWitnessedMurder(victimFactions, law, victimName)` returns the owners). A member of a **victim** faction is expelled first (unchanged); being the law alone never expels. Every owner reveals (`discoveredByStanding`). One change event per changed faction.
- **Earned Shunned** = the stored flag (now only "cast out": quests, older saves) **or** owning any record. A murder no longer sets the flag.
- **Fine** of an owner = `FineFor(records it owns)`: `fineGold + fineGoldPerExtraMurder × (owned − 1)`; a cast-out with no record pays `fineGold`. The extra step counts the owner's own records only (a gang member's death counts once for the gang and once for the Company).
- **`PayFine` / `SetEarnedShunned(f, false)`**: clears the flag and removes `f` from every record (others still owe); a record with no owner left is dropped. Refused when `f` neither owns a record nor is cast out. Rolls back inside a refused act list like every record.
- **Victim name** = `NPCEntity.entityName`; empty or no NPC → unnamed. Saved with the pending murder.
- **Fallback region** (no `MurderFight`): one record per witnessed execute, owners = today's witnessed factions, named, no law.
- **Save:** `FactionStateSaveData.fineRecords` (victim name, owner ids). Unknown owner id → dropped from the record; ownerless → skipped. **Migration:** a save without `fineRecords` turns each earned-Shunned faction's `unpaidMurders` N > 0 into N unnamed records it owns and clears its flag; `unpaidMurders` is read, never written. `MurderVictimSaveData` gains `displayName`, `lawFactionId` (older pending saves: unnamed, no law).
- **Shown:** Faction screen cause "Murder witnessed: Tob, Worker." (owner's named records, record order, repeats kept; none named → "Murder witnessed."), fix line unchanged with the owner's fine. Fine topics need no code change (`OwesFineTo` reads the earned Shunned; the choice cost is the owner's fine). Lines that assume the witness's faction change: Voss "Blood was spilled in the Company's camp, and the Company keeps the peace here. The ledger has a column for that, and a price beside it. Pay it, or stay away from what is ours."; Brann "You put one of mine in the ground. That's a debt, newcomer, and I keep my debts in ink. Pay it, or keep off my deck and out of my business."

**Ask First:** naming the dead inside dialogue lines (needs a text token); voicing the changed lines; any attack on sight.

**Never:** several authorities per faction; a record per witness or per fight; shun from the witnesses' factions; a reputation number.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Worker killed | Final murder of a `Faction_Neutral` worker in camp | Record {Worker, [Company]}; Company shuns, fine 50 at Voss | — |
| Gang member killed | Final murder of Ketch in camp | Record {Ketch, [gang, Company]}; both shun; Brann 40, Voss 50 | — |
| Pay one owner | Pay Brann | Record {Ketch, [Company]}; gang unshunned, Company still | — |
| Two Company deaths | Records [Company] ×2 | Company fine 75 | — |
| Member victim | Runner kills a Company guard | Expelled + record; a gang death in camp shuns but keeps him a runner | — |
| Enemy of the law | Victim's faction hostile to the Company | Owners = victim's factions only; none listed → no record | — |
| Old save | Company earned-Shunned, `unpaidMurders` 2 | 2 unnamed Company records, flag off, fine 75, "Murder witnessed." | — |
| Cast out | Flag set by a quest, no record | "You have been cast out.", fine 50, pay clears | — |

</frozen-after-approval>

## Code Map

- `Scripts/Factions/PlayerFactionState.cs` -- records, earned Shunned, fine, pay, capture / restore, batch snapshot
- `Scripts/Factions/MurderRules.cs` -- `FineOwners` (pure), `FineCost` (unchanged contract)
- `Scripts/AI/MurderFight.cs` -- `Victim` (+ display name, law id), `AddVictim`, `Record`, fight-record capture / restore
- `Scripts/AI/EntityHealth.cs` -- fallback `RecordMurder` passes the victim's name
- `Scripts/Core/Save/SaveData.cs` -- `FineRecordSaveData`, `FactionStateSaveData.fineRecords`, `MurderVictimSaveData` fields
- `Scripts/UI/Factions/FactionScreenModel.cs` -- `EarnedBlock` cause line
- `Data/NPCs/Warden/Dialogues/Fine/Choice_Warden_Fine.asset`, `Data/NPCs/StashOwner/Dialogues/Fine/Choice_StashOwner_Fine.asset` -- lines

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Factions/PlayerFactionState.cs` -- `FineRecord` (victim name, owners), `FineRecords` / `FineRecordsOf(f)`, `GetUnpaidMurders` = records owned, earned Shunned rule, `RecordWitnessedMurder(victimFactions, law, name)` (old one-arg overload kept = no law, unnamed), pay / unshun removal, snapshot in `RunBatch`, capture / restore + migration
- [x] `Scripts/Factions/MurderRules.cs` -- `FineOwners(victimFactions, law, isListed)` (the caller passes a null law when it is hostile)
- [x] `Scripts/AI/MurderFight.cs` -- law owner + hostility at `AddVictim`, name, record with owners, save / restore new fields
- [x] `Scripts/AI/EntityHealth.cs` -- fallback passes the victim name
- [x] `Scripts/Core/Save/SaveData.cs` -- new save fields, `unpaidMurders` marked read-only legacy
- [x] `Scripts/UI/Factions/FactionScreenModel.cs` -- named cause line
- [x] Voss / Brann fine choice lines (text above)
- [x] Tests: `FineRecordsTests` (new file; owners, law enemy, per-owner pay, extra step, ownerless drop, expel only for victim factions, batch rollback, dry run, save round trip, migration), `MurderFineTests` unchanged and passing, `FactionScreenTests` (named cause), `SaveDataSerializationTests` (records, victim fields)
- [x] Docs: `Factions/CLAUDE.md` (Murder and fine), `UI/Factions/CLAUDE.md`, `Core/Save/CLAUDE.md`, `AI/KNOCKOUT.md`, `Data/NPCs/Warden` / `StashOwner` CLAUDE.md, `fight-rules.md` → Killing and death

**Acceptance Criteria:**
- Given the EditMode suite, when run, then all pass and the console has no `error CS`.
- Given StartingTown in play, when a murder of Ketch becomes final, then the gang and the Company each shun the player, the Faction screen names Ketch on both cards, Brann's and Voss's fine topics show with 40g and 50g, and paying both lifts both shunnings.

## Design Notes

Why the flag stays: quests can cast the player out without a death (`SetEarnedShunned`); keeping it as "cast out" and deriving the murder shun from records means a paid owner can never be left shunning by a stale flag, and older code that reads `IsEarnedShunned` (fine topics, restricted areas, Faction screen) keeps working unchanged.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all pass, then `read_console` for `error CS`

**Manual checks (if no CLI):**
- Play StartingTown via MCP: knock out and execute Ketch near a guard (`execute_code`), escape, check records / standings, open the Faction screen, pay at Brann then Voss; save with a record, load, check it.

## Review Notes (2026-12-19)

Three reviewers (blind, edge case, acceptance). No intent gap or spec defect. Patched in the diff:
- the act list works on clones of the fine records: a dry run (`CanApply`) or a refusal leaves the live list and its
  records untouched, a success copies back into the same list;
- a duplicated faction entry in an older save migrates its murder count once;
- the law-enemy check moved to pure `MurderRules.IsLawEnemyOfVictim` (tested);
- docs: the Earned rule, the `AreaLaw` row (a `MurderFight`'s murders, read at join), `FactionAct.PayFine`, `unpaidMurders`
  "always written as 0"; a refused list raises no event (test).
Rejected: a member shunned by the law stays a member (spec: "keeps him a runner"); an older mid-fight save gets no law and
no name (spec: accepted); a Hostile law taking a fine (its authority has no dialogue while Hostile); `SetEarnedShunned(true)`
on a record-shunned faction raising a change (the stored flag changed); the `.meta` files (the project's usual form).

Verification: EditMode 4021 / 4021, no `error CS`. Play check in StartingTown (`execute_code`): Ketch and a worker joined a
pending murder and settled final → records Ketch [gang, company], Worker [company]; Company Shunned 75g, gang 40g; cards
"Murder witnessed: Ketch, Worker." / "Murder witnessed: Ketch."; both fine topics owed (choice costs 75 / 40); saved,
paid Brann (Company still 75g), loaded (both records back), paid Brann and Voss → no record, both Neutral. The witnesses'
fight itself was not replayed (story 3's play check).

## Suggested Review Order

**Fine records in the faction state**

- Entry point: one record per death, owners, expulsion only for victim factions.
  [`PlayerFactionState.cs:353`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L353)

- Earned Shunned = cast-out flag or an owned record; allocation-free for perception.
  [`PlayerFactionState.cs:96`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L96)

- Paying removes the owner everywhere; ownerless records drop.
  [`PlayerFactionState.cs:382`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L382)

- Act lists run on clones so rollback and dry runs stay clean.
  [`PlayerFactionState.cs:426`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L426)

- The record type itself, read-only outside the state.
  [`FineRecord.cs:10`](../../Assets/_Game/Scripts/Factions/FineRecord.cs#L10)

**Owners: victim factions and the area law**

- Pure owner list: victim factions, then the law, listed only.
  [`MurderRules.cs:37`](../../Assets/_Game/Scripts/Factions/MurderRules.cs#L37)

- The law owns nothing when it is the victim's enemy.
  [`MurderRules.cs:56`](../../Assets/_Game/Scripts/Factions/MurderRules.cs#L56)

- Law and name captured when the victim joins the pending murder.
  [`MurderFight.cs:214`](../../Assets/_Game/Scripts/AI/MurderFight.cs#L214)

- Final: one record per death with its law and name.
  [`MurderFight.cs:353`](../../Assets/_Game/Scripts/AI/MurderFight.cs#L353)

- Fallback region: witnessed factions only, named, no law.
  [`EntityHealth.cs:393`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L393)

**Save and migration**

- Restore migrates legacy counts only when the list is missing.
  [`PlayerFactionState.cs:543`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L543)

- Capture always writes the list (even empty), the migration's signal.
  [`PlayerFactionState.cs:518`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L518)

- Save fields: null default on purpose; victim name and law in the pending murder.
  [`SaveData.cs:150`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L150)

**Shown to the player**

- Faction screen cause names the owner's dead.
  [`FactionScreenModel.cs:177`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L177)

- Voss's line no longer assumes a Company victim.
  [`Choice_Warden_Fine.asset:15`](../../Assets/_Game/Data/NPCs/Warden/Dialogues/Fine/Choice_Warden_Fine.asset#L15)

**Tests**

- Owners, per-owner pay, rollback, dry run, save and migration.
  [`FineRecordsTests.cs:1`](../../Assets/Tests/EditMode/FineRecordsTests.cs#L1)

