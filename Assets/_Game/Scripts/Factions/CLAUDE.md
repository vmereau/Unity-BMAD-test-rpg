# CLAUDE.md — Assets/_Game/Scripts/Factions

> Player faction standing core (spec-faction-1-data-and-standing-core; contract
> `_bmad-output/specs/spec-player-faction-system/`). Namespace: `Game.Factions`. Data types live in
> `ScriptableObjects/Factions/`, assets in `Data/Factions/`.

---

## What's here

| Piece | Role |
|---|---|
| `PlayerFactionState` (pure C#) | The player's record per catalog faction: base standing, earned-Shunned flag, held rank id. Owned by `WorldStateManager.Factions` (created in its `Awake` with `GetFact` as the fact reader). Saved as `SaveData.factions` (`CaptureFactions` / `RestoreFactions`; null = fresh state, older saves need no migration). |
| `FactionSO` (player-faction part) | `factionId` (save key, never rename), emblem, `knownFromStart` / `revealFact`, `initialStanding` (Hostile / Neutral / Friendly only), `parentFaction` (sub-faction), ranks, lore, `authorityNpc`. The combat lists (`_hostileFactions`, `_alliedFactions`) are a separate, older system. |
| `FactionRank` | `rankId`, `title`, `previousRankId` (empty = first rank). Ranks chain and may branch; rank N = `RankTier` (chain depth), the ranks held = `RanksHeld` (chain path). Bundle lists (armor, stock, quests, trainers, area ids) are data only until the stories that read them. |
| `FactionCatalogSO` | `Data/Factions/FactionCatalog`: the factions the player can stand with + `FactionPairRelation`s. Only listed factions (with a `factionId`) can change; a missing pair = every switch off. |
| `FactSwitch` | Base value, optional fact, and `Fact Turns Off` (unticked = ON while the fact is true). Stored that way so a zero-filled list entry added in the Inspector works with just a fact. Read live: setting the fact flips Exclusive / Shuns / Hostile at once. The catalog warns when a fact can't change its switch. |
| `FactionAct` (`ScriptableObjects/Factions/`) | Authored change: Join (optional `rankId`, empty = first rank) / Leave / SetRank / SetStanding (Hostile / Neutral / Friendly). Carried by `ChoiceOption.factionActs` (`Scripts/World/DIALOGUE_SYSTEM.md`) and `PlayerRewardSO._factionActs` (applied in `PlayerRewards.ApplyRewards`, a refusal = warning, the other rewards still pay). `FactionAct.Problem(act, catalog)` = Quest Explorer V28. |
| Faction facts (`ScriptableObjects/Facts/FactionFact` + `FactionMemberFact` / `FactionRankFact` / `FactionStandingFact`) | Computed facts any reader can gate on — `Data/Facts/CLAUDE.md`. |
| `OnPlayerFactionChanged` (`GameEventSO_Faction`) | Raised once per faction whose record changed, after every record of a `Leave` cascade changed. Never by `Restore` and not by a relation-switch fact flipping (derived values are pull-only): listeners that cache faction state must re-read it on `OnLoadFinished`. `WorldStateManager` also raises `OnFactChanged` with key `Faction.{factionId}` (`FactionFact.KeyFor`) for each one, so quest parts / the quest log re-check faction facts. A relation fact flip already raises its own `OnFactChanged` (the any-key readers re-check derived shunning then). |

## Rules

- **No faction, rank or relation identity in code.** All of it is data.
- **No reputation number.** The player keeps `Faction_Player` as combat faction. NPC tiers and hostility with the player
  follow the effective standing for catalog factions (`PlayerRelationship`, `Scripts/AI/RELATIONS.md`); a faction outside
  the catalog (Monsters, Bandits, `Faction_Neutral` workers) keeps its combat lists. Listing a faction in the catalog is
  what puts it on the standing system — list entries between it and `Faction_Player` (its own naming the player, the
  player's naming it, hostile and allied) are then ignored. Without a player, a `WorldStateManager` or a catalog (a
  region played without Core) the lists apply, so keep a catalog faction's lists consistent with its initial standing.
- **Earned** = Hostile base → Hostile; else the earned-Shunned flag → Shunned; else member → Member; else the base.
  **Effective** = earned Hostile stays Hostile; else derived shunning (a held membership another faction shuns) → Shunned; else earned.
  Derived shunning, effective standing, discovery and lore unlocks are computed, never stored.
- **Refusals** (`TryJoin` / `TrySetRank` / `TrySetBaseStanding` return false + a reason, logged as Info):
  already a member; faction not in the catalog; unknown rank; Hostile with the faction (set a peaceful standing first);
  a sub-faction without its parent; an exclusive pair with a held membership (pairs inside one parent chain are ignored);
  a base standing on a faction the player belongs to (leave first); Shunned / Member / Former through `TrySetBaseStanding`.
- **Leave** → Former member, cascades to held sub-factions, keeps the earned-Shunned flag, touches no item or skill.
- An Exclusive switch turned on while both memberships are held forces nothing: only later joins are refused.
- **Discovered** = known from the start, reveal fact true, or joined (member or Former member). Lore = discovered + entry fact (or none).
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
