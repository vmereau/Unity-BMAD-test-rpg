# CLAUDE.md — Assets/_Game/Scripts/Factions

> Player faction standing core (spec-faction-1-data-and-standing-core; contract
> `_bmad-output/specs/spec-player-faction-system/`). Namespace: `Game.Factions`. Data types live in
> `ScriptableObjects/Factions/`, assets in `Data/Factions/`.

---

## What's here

| Piece | Role |
|---|---|
| `PlayerFactionState` (pure C#) | The player's record per catalog faction: base standing, cast-out (earned-Shunned) flag, held rank id, closed join chain, discovered-by-standing latch; plus the **fine records** of murders (spec-fine-records). Owned by `WorldStateManager.Factions` (created in its `Awake` with `GetFact` as the fact reader). Saved as `SaveData.factions` (`CaptureFactions` / `RestoreFactions`; null = fresh state; older saves' murder counts are migrated, see **Murder and fine**). |
| `FineRecord` | One death of a final murder not fully paid: `VictimName` (null = unnamed) and `Owners` (factions still asking a fine). Read-only outside the state (`FineRecords`, `FineRecordsOf(f)`). |
| `FactionSO` (player-faction part) | `factionId` (save key, never rename), emblem, `knownFromStart` / `revealFacts` (any one true reveals), `initialStanding` (Hostile / Neutral / Friendly only), `parentFaction` (sub-faction), ranks, lore, `authorityNpc`, `fineGold` / `fineGoldPerExtraMurder` (`FineFor`). The combat lists (`_hostileFactions`, `_alliedFactions`) are a separate, older system. |
| `FactionRank` | `rankId`, `title`, `previousRankId` (empty = first rank). Ranks chain and may branch; rank N = `RankTier` (chain depth), the ranks held = `RanksHeld` (chain path). Bundle lists (armor, stock, quests, trainers, area ids) are data only until the stories that read them. |
| `FactionCatalogSO` | `Data/Factions/FactionCatalog`: the factions the player can stand with + `FactionPairRelation`s. Only listed factions (with a `factionId`) can change; a missing pair = every switch off. |
| `FactSwitch` | Base value, optional fact, and `Fact Turns Off` (unticked = ON while the fact is true). Stored that way so a zero-filled list entry added in the Inspector works with just a fact. Read live: setting the fact flips Exclusive / Shuns / Hostile at once. The catalog warns when a fact can't change its switch. |
| `FactionAct` (`ScriptableObjects/Factions/`) | Authored change: Join (optional `rankId`, empty = first rank) / Leave / SetRank / SetStanding (Hostile / Neutral / Friendly) / PayFine (see **Murder and fine**). Carried by `ChoiceOption.factionActs` (`Scripts/World/DIALOGUE_SYSTEM.md`) and `PlayerRewardSO._factionActs` (applied in `PlayerRewards.ApplyRewards`, a refusal = warning, the other rewards still pay). `FactionAct.Problem(act, catalog)` = Quest Explorer V28. |
| Faction facts (`ScriptableObjects/Facts/FactionFact` + `FactionMemberFact` / `FactionRankFact` / `FactionStandingFact`) | Computed facts any reader can gate on — `Data/Facts/CLAUDE.md`. |
| `ShunnedRules` (static, pure) | What a faction that shuns the player refuses: which NPCs shun, kept topics, brush-off line, area factions, fine topic visibility — see **Shunned** below. `ShunnedBehaviorTests`. |
| `MurderRules` (static, pure) | Which of a murder victim's factions a witness belongs to (fallback rule), who owns a death's fine record (`FineOwners`), and the gold a choice's `PayFine` acts cost — see **Murder and fine**. `MurderFineTests`, `FineRecordsTests`. |
| `AreaLaw` (scene component) | The law of an area (spec-camp-brawl-response): one per region scene (StartingTown root `AreaRules` → `Faction_Company`), covering the whole loaded region. `AreaLaw.CurrentLaw` (null = no law); a second enabled one is ignored with a warning. Its members defend any NPC their faction isn't hostile to (`Scripts/AI/RELATIONS.md` → Area law). It also owns every murder a `MurderFight` of its region settles, unless it is the victim's enemy (fine records, **Murder and fine**; the read happens when the victim joins the pending murder) |
| `IsAuthorityDead(f)` | Read-only: the faction's authority NPC's `KilledFact` is set (the Faction screen's fix line then says no one takes the fine). |
| `ShunnersOf(f)` | The held memberships `f` shuns now (catalog order) — the causes of its derived shunning, read by the Faction screen (`Scripts/UI/Factions/CLAUDE.md`). Read-only, same live read as `IsDerivedShunned`. |
| `OnPlayerFactionChanged` (`GameEventSO_Faction`) | Raised once per faction whose record changed, after every record of a `Leave` cascade changed. Never by `Restore` and not by a relation-switch fact flipping (derived values are pull-only): listeners that cache faction state must re-read it on `OnLoadFinished`. `WorldStateManager` also raises `OnFactChanged` with key `Faction.{factionId}` (`FactionFact.KeyFor`) for each one, so quest parts / the quest log re-check faction facts. A relation fact flip already raises its own `OnFactChanged` (the any-key readers re-check derived shunning then). |

## Rules

- **No faction, rank or relation identity in code.** All of it is data.
- **No reputation number.** The player keeps `Faction_Player` as combat faction. NPC tiers and hostility with the player
  follow the effective standing for catalog factions (`PlayerRelationship`, `Scripts/AI/RELATIONS.md`); a faction outside
  the catalog (Monsters, Bandits, `Faction_Neutral` workers) keeps its combat lists. Listing a faction in the catalog is
  what puts it on the standing system — list entries between it and `Faction_Player` (its own naming the player, the
  player's naming it, hostile and allied) are then ignored. Without a player, a `WorldStateManager` or a catalog (a
  region played without Core) the lists apply, so keep a catalog faction's lists consistent with its initial standing.
- **Earned** = Hostile base → Hostile; else earned Shunned (the cast-out flag or an owned fine record) → Shunned; else member → Member; else the base.
  **Effective** = earned Hostile stays Hostile; else derived shunning (a held membership another faction shuns) → Shunned; else earned.
  Derived shunning, effective standing, fact-based discovery and lore unlocks are computed, never stored.
- **Refusals** (`TryJoin` / `TrySetRank` / `TrySetBaseStanding` return false + a reason, logged as Info):
  already a member; faction not in the catalog; unknown rank; Hostile with the faction (set a peaceful standing first);
  a sub-faction without its parent; an exclusive pair with a held membership (pairs inside one parent chain are ignored);
  a base standing on a faction the player belongs to (leave first); Shunned / Member / Former through `TrySetBaseStanding`.
- **Leave** → Former member, cascades to held sub-factions, keeps the earned-Shunned flag, touches no item or skill.
- An Exclusive switch turned on while both memberships are held forces nothing: only later joins are refused.
- **Discovered** = known from the start, any reveal fact true, joined (member or Former member), or revealed by standing:
  an earned Shunned or an act-set Hostile latches `discoveredByStanding` (saved; an older save derives it from a saved earned Shunned or a Hostile base that
  differs from the initial one), so a faction that
  shuns the player is never "? ? ?" and paying the fine doesn't hide it again. A faction that *starts* Hostile reveals
  nothing. Lore = discovered + entry fact (or none).
- Restore: no catalog → one error, nothing restored; unknown faction id → skipped; unknown rank → the faction's first rank
  (or no membership); empty rank id = not a member; bad base → initial; a member with a Hostile base → Neutral; a
  sub-faction held without its parent → Former member.
- A sub-faction listed in the catalog needs its parent listed too (`FactionCatalogSO.OnValidate` warns).

## Act lists and join chains (spec-faction-3-authoring-surface)

- **`TryApply(acts)`** runs the acts in order through the single-act calls above, **all or nothing**: on the first
  refusal the records are restored from a snapshot and nothing is raised; on success one change per changed faction
  fires after the last act; an act that throws rolls back too. A Leave of a non-member is a refusal inside a list,
  except a sub-faction an earlier Leave of its parent already cascaded (`[Leave Guild, Leave Guild_Mages]` works).
  SetStanding uses `FactionActStanding` (Neutral = 0, so an act added in the Inspector is never silently Hostile). **`CanApply(acts)`** = dry run (no change,
  event or log) — `DialogueUI` disables a choice whose acts it refuses, and `DialogueSystem` checks it before the item /
  gold of the choice, so a refused choice applies nothing.
- **Join chains:** a successful join (single or in a list) closes the join chain of every listed faction exclusive with
  the joined one **now** (pairs inside one parent chain excluded). `IsJoinChainClosed(f)` is stored per record and saved
  (`FactionRecordSaveData.joinChainClosed`, older saves = none) and **never reopens** by code — not on Leave, not when the
  Exclusive fact turns off. Re-admission is authored content. The closed faction also gets a change event.
- Quests tagged `QuestSO.joinChainOf = f` count as failed while `f`'s chain is closed (`Data/Quests/CLAUDE.md`).
- **Never drive a relation switch with a faction fact**, directly or through an `ElapsedFact` / a quest whose parts read
  one (`FactionCatalogSO.OnValidate` warns for the direct case): a standing fact reads the switches. Runtime guard: past 8
  nested fact reads through the state, the fact counts as false and one `GameLog.Error` names it.

## Shunned (spec-faction-4-shunned-behavior)

`ShunnedRules` (static, pure, live reads; null state = nobody shuns) owns what a faction that shuns the player refuses:

- **An NPC's factions** = its combat faction (`Entity.Faction`) + the optional `NPCEntity.ServiceFaction` (a catalog faction it
  serves without fighting for it, e.g. a Company storekeeper who is a `Faction_Neutral` worker). `ShunningFaction(npc, state)`
  = the first of them (service first) whose **effective** standing is Shunned. Earned and derived Shunned behave the same;
  lifting either needs no cleanup. Hostile is not Shunned (the NPC has no dialogue at all then).
- **Topics** (`StartDialogueNode.shunnedAccess`, `KeepsTopic`): every topic is hidden unless marked — `StoryCritical`;
  `QuestInProgress` + `shunnedQuest` (started, not completed, not failed, and not tagged `joinChainOf` a faction that isn't
  the NPC's); `FineTopic` (`OwesFineTo`: only on the `AuthorityNpc` of a catalog faction that **earned**-shuns the player,
  whether or not the NPC belongs to it, and hidden from the unshunned topic list too when nothing is owed). "No new quest
  offers" needs no flag: offers are unmarked topics.
- **Brush-off line** (`BrushOffLine`): `NPCEntity.BrushOffBarks`, else the shunning faction's `FactionSO.BrushOffBarks`
  (`Data/NPCs/Barks/Barks_Company_BrushOff`), else `FALLBACK_BRUSH_OFF` + one warning per NPC.
- `IsListed(faction)` (public overload) builds no reason string and `GuardedRead` is one cached delegate: both are read on
  perception paths (restricted areas), so keep them allocation-free. Flow in `Scripts/World/DIALOGUE_SYSTEM.md`.
- **Restricted areas**: an area whose owner factions, or an owner NPC's combat / service faction, shun the player ignores its
  legal window (`RestrictedArea.AreaFactions`); the hours window still applies (`Scripts/World/INTERACTION.md`). An
  owned object (`Ownership`) whose owner NPC's combat or service faction shuns the player ignores its legal window too
  (spec-faction-9-close-slice-1).
- Shunned never makes an NPC hostile and is never a partial flag: closing only some topics stays a per-topic condition on
  membership.

## Murder and fine (spec-faction-5-witnessed-murder-and-fine)

- **Murder fight first** (spec-murder-fight): in a region with a `MurderFight` (StartingTown), the crime is decided only when
  the witnesses' fight ends; at **final**, each death becomes one fine record (below) owned by the victim's catalog factions
  and the area law, without the witness-faction filter (`Scripts/AI/KNOCKOUT.md` → Murder fight). The witness filter below
  is the fallback of a region without one. `AreFactionsHostile(a, b)` reads the catalog pair relation (a witness of the victim's
  enemies stays out).
- **Murder** = the player executes an unconscious NPC (`EntityHealth.CollectWitnessedMurder` / `RecordMurder`, `Scripts/AI/KNOCKOUT.md`). Its
  **witnesses** are checked once, at that moment (`Scripts/AI/PERCEPTION.md` → Murder witnesses), in any state including
  combat. A victim faction (combat + service, catalog only) is offended when a witness has it as combat or service
  faction (`MurderRules.WitnessedFactions`). No witness of the victim's factions → nothing happens.
- **Fine records** (spec-fine-records): `RecordWitnessedMurder(victimFactions, law, victimName)` adds one record per death.
  **Owners** = `MurderRules.FineOwners`: the listed victim factions, then the listed law, no duplicates (the caller passes a
  null law when there is none or it is hostile to the victim's factions, `MurderRules.IsLawEnemyOfVictim`; the fallback
  passes none). Returns the owners;
  none → no record. A member of a **victim** faction is expelled first (`Leave` records, sub-factions included, join chain
  untouched); being the law alone never expels. One change per changed faction, after every record changed. Killing the
  witness afterwards changes nothing (no report step).
- **Earned Shunned** = the stored flag (now only "cast out": `SetEarnedShunned(f, true)` from a quest, an older save) **or**
  owning a record (`IsEarnedShunned`, allocation-free; `IsCastOut` = the flag alone). A murder never sets the flag.
- **Fine** = `FactionSO.FineFor(n)` with n = the records the faction owns (`GetUnpaidMurders`): `fineGold +
  fineGoldPerExtraMurder × (n − 1)`, never below `fineGold` (a cast-out with no record pays `fineGold`). Each owner counts
  only its own records: a gang member's death counts once for the gang and once for the Company.
- **`PayFine` act** (`TryPayFine`): refused unless earned-Shunned (a derived shunning has no fine); clears the flag and takes
  the faction off every record it owns (a record with no owner left is gone; the other owners still ask theirs), never
  restores a membership. In a dialogue choice the fine is added to the gold cost (`DialogueSystem.EffectiveGoldCost`,
  `Scripts/World/DIALOGUE_SYSTEM.md`); in a reward it is a free pardon. `SetEarnedShunned(f, false)` pardons the same way.
  A refused act list rolls the records back with the rest.
- **Save:** `FactionStateSaveData.fineRecords` (victim name, owner ids; an unknown owner is dropped, an ownerless record
  skipped). A save without the list (older) turns each earned-Shunned faction's legacy `unpaidMurders` N into N unnamed
  records it owns and clears its flag (a duplicated faction entry migrates once); `unpaidMurders` is always written as 0 now.
- **Shown:** Faction screen cause names the dead (`Scripts/UI/Factions/CLAUDE.md`); the fine topics need nothing new
  (`OwesFineTo` reads the earned Shunned, the choice cost is the owner's fine). Dialogue lines name nobody.
  Several authorities per faction: later.
- **Authority NPC dead** → no fallback: the Shunned stays (one Info log at the murder). Company: Brossard
  (`Data/NPCs/Warden/CLAUDE.md`). Quest Explorer **V31** checks the wiring (`Editor/QuestExplorer/CLAUDE.md`).

## Company content (spec-faction-7-join-the-company)

- `Faction_Company`: known from the start, one rank `runner` "Runner" (armor `Armor_CompanyGrunt`, reference data), three
  lore entries ("Runners" unlocks on `DialogueFact_Warden_Audience_Joined`, a stored fact: never key lore on a faction
  fact), authority Brossard, fine 50 + 25. No emblem yet (empty well).
- **Joining:** Brossard's audience (`Data/NPCs/Warden/CLAUDE.md`, quest `CompanyAudience`, `docs/World/Quests/CompanyAudience.md`):
  `[Join Company]` on the accept choice, the armor from the quest's completion reward. Faction armor is never in normal shop
  stock: `Armor_CompanyGrunt` was taken out of the StartingTown Storekeeper's stock (the Sandbox merchant is a test scene).
- Membership makes every Company NPC Friendly: the Friendly rules that assumed one personal friend (kill credit, pickpocket)
  now read range / the per-NPC override (`Scripts/AI/RELATIONS.md`).

## Gang content (spec-faction-8-join-the-crew)

- `Faction_Gang` "Rocco's Crew" (`factionId` `gang`): not known from start, revealed by any of `DialogueFact_StashOwner_Paper_Accepted`
  (Rocco's first errand), `QuestFact_SmugglersTunnel_Started` (Brossard's hunch), `WorldFact_GangStash_TallyTaken` (Rocco's grain
  tally), `WorldFact_Smuggling_DockTallyTaken` (Rocco's dock tally). One rank `carrier` "Carrier" (armor `Armor_GangLeathers`),
  three lore entries ("Carriers" on `DialogueFact_StashOwner_Ledger_Joined`), authority Rocco, fine 40 + 20,
  `Barks_Gang_BrushOff`. No emblem yet. Its NPCs (Rocco, Ketch) hold it as **combat and service faction** (story 9: the tier
  reads the combat faction, so a Carrier gets Friendly gang NPCs and their assist). Combat lists mirror `Faction_Neutral`:
  hostile to Monsters and Bandits, both listing it back; not hostile to the Company.
- **Catalog pair:** Company ↔ gang, Exclusive on (no fact), no shunning, not hostile.
- **Third faction:** `Faction_Rebels` (id `rebels`, The Free Workers), discovered on `DialogueFact_TentMate_Reveal_Heard`, one rank. Its pair with the Company
  is Exclusive only once `DialogueFact_SideChosen` is true (set by nothing yet): until then a player can be in both, as a spy.
- **Joining:** Rocco's ledger (`Data/NPCs/StashOwner/CLAUDE.md`, quest `CrewLedger`, `docs/World/Quests/CrewLedger.md`).
- **Per-topic closing, no partial flag:** Company membership closes the gang's offers through
  `Data/Facts/Factions/FactionMemberFact_Company` in each offer memory's invalidation and the gang quests' failed parts
  (`docs/World/Quests/CompanyPaper.md` → Side rule), **latched** (spec-faction-9-close-slice-1) by the stored
  `DialogueFact_Warden_Audience_Joined`: beside the member fact in the memories, in its place in the quests' failed parts
  (both true at once would list two Failed entries). An expelled runner never gets Rocco's work back. To latch a closing on a
  past membership, use the join choice's stored fact, never a faction fact (membership is live). The same fact closes the
  gang basement / run crate legal windows (StartingTown). `FactionMemberFact_Gang` hides the betrayal choices from a
  Carrier (Brossard's report, Rocco's "I'm with the Warden.").
- **A failed gate quest** fails `CompanyAudience` (its failed parts read the four gate quests' `_Failed` QuestFacts), and
  Brossard says so once (`Data/NPCs/Warden/CLAUDE.md`). No second way in yet.
