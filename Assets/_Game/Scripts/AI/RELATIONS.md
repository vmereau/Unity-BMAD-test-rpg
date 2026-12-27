# Relations — player relationship tiers, mutual defense

> Read when touching `PlayerRelationship`, `FactionSO.Defends` / `AidGroupSO`, or the `EntityBrain` join-a-fight scans
> (`TryJoinNearbyFight` → `TryAssistPlayer` / `TryDefendMember`), friendly grace and relationship barks, area law.
> Specs: `spec-player-relationship-tiers`, `spec-faction-mutual-defense`, `spec-camp-brawl-response`.

---

## Player relationship

- **Tier** = `PlayerRelationship.Of(FactionMember)` — the one query other systems (dialogue, …) read; live, never cache it
  (a join, a load or a relation-fact flip shows on the next read; nothing listens to `OnPlayerFactionChanged` for it).
  **Catalog factions** (`FactionCatalogSO`, spec-faction-2-relationship-tiers-from-standing): the player's effective standing
  is the only source — `TierOf`: Hostile → Hostile; Shunned / Neutral / Former member → Neutral; Friendly / Member →
  Friendly. Every list entry between such a faction and the player's (both lists, both directions) is ignored, so joining
  never makes a faction attack on sight. **Other factions** (Monsters, Bandits, `Faction_Neutral` workers): Hostile = the lists, either
  direction (**faction-only**); Friendly when either lists the other in `_alliedFactions`, else Neutral. Then an active
  `NPCEntity` override (`_playerRelationship` Neutral / Friendly, active while **any** `_relationshipConditions` fact is
  true; empty = always; no `WorldStateManager` = inactive) beats a Neutral or Friendly tier, **never Hostile**. No player →
  Neutral. Only Fabien has an override today (Friendly once fed — `Data/NPCs/BeatenWorker/CLAUDE.md`).
- **Personal vs standing Friendly** (spec-faction-7-join-the-company): `IsFriendlyByOverride(npc)` = Friendly through the
  NPC's own active override (never Hostile). Personal leniency reads it, not the tier: only such an NPC lets a caught
  pickpocket go (`PERCEPTION.md`). A Friendly kill credits the player only within `friendlyAssistRange` (`KNOCKOUT.md`).
  Defenders read it too (spec-camp-brawl-response): only a personal friend stays out of a fight between a colleague and the
  player — membership is no exemption. Still on the tier, and deferred: assist in a brawl the player started.
- **Hostility with the player** = `PlayerRelationship.IsHostileTo(self, other)` (one-way) / `AreHostile(a, b)` (either
  way): when exactly one side is the player's faction (`TargetRegistry.Player.Faction`, read per call) and the other is in
  the catalog → that faction's effective standing == Hostile; otherwise `FactionSO.IsHostileTo` (lists). No player, no
  `WorldStateManager` (EditMode) → lists. Every hostility read that can involve the player goes through it: target scans
  (`TargetRegistry.FindClosest*` → perception, witnesses, brain acquisition, `SleepSystem`), `IsKnockoutPair`, the brain's
  theft-witness / defend / assist / damage-reaction checks, the melee and archer filters, `NPCPresence`, `LockOnSystem`.
  `FactionSO.IsHostileTo` / `AreHostile` stay the list-only primitives (NPC-vs-NPC). Pure overloads take the player faction
  and a `PlayerFactionState` (`PlayerRelationshipTests`). **Known limit:** a standing that leaves Hostile mid-fight doesn't
  cut the fight: a hostile engage has no aggro target, so the melee and archer filters stop counting the player and the
  NPC whiffs until it disengages (a brawl keeps the player as aggro target and still lands). The other way, a standing
  that turns Hostile mid-brawl makes the next 0-HP blow lethal (`IsKnockoutPair` is read per blow). Neither can happen
  in slice 1: standings change only through authored acts outside combat.
- Tunables + barks: `CombatConfigSO` "Player relationship" (`friendlyAssistRange` 12, `friendlyGraceDuration` 8,
  `friendlyWarnLockout` 2, `relationshipBarkCooldown` 30, `Barks_HostileSight` /
  `_FriendlyAssist` / `_FriendlyWarn` / `_FriendlyDisappointed`), read through `EntityHealth.CombatConfig`. No config →
  none of the reactions below. Bubbles use the theft bubble duration / priority; each situation is a `BarkKind` the NPC can override;
  missing line / channel → silent, one warning (`RaiseRelationshipBark`).
- **Hostile:** `RespondToDetectedTarget` on the player → one `hostileSightBarks` bubble per cooldown (NPCs only, never
  monsters). Hit-triggered engages don't bark.
- **Friendly assist:** `TryAssistPlayer` (throttled by `_targetScanInterval`) runs from Idle / Patrolling (end of
  `TryDetectFromNonCombat`), Suspicious and Watching. Non-passive, has an attacker, player live and conscious → closest
  brain in the static `EntityBrain._active` list (OnEnable / OnDisable, reset on `SubsystemRegistration`) with
  `IsFighting(player)` that it **can fight**: live, conscious, not its own / an allied faction, faction-hostile (one-way
  `IsHostileTo`, same rule as the melee filter) or a knockout pair, and **not Friendly** to the player (friendlies never
  join against a friendly), and **not in a solo fight** with the player (`IsSoloFight`: the arena, a scripted brawl — no one joins on
  either side; `TryDefendMember` skips them the same way). Range = `min(friendlyAssistRange, 0.9 × DisengageRange)` — at 12 / 12 it would engage and
  drop the fight at once, then re-assist every scan. Faction-hostile → plain engage; knockout pair → aggro target
  (brawl). `friendlyAssistBarks` once per cooldown, perception reset.
- **Friendly grace:** `HandleHealthChanged`, before the passive early return: the player hits a Friendly NPC **not in
  combat** → `TryFriendlyWarn` — outside the window: `friendlyWarnBarks` bubble + window opens, no reaction; within
  `friendlyWarnLockout` of the warning: absorbed (the rest of the same combo must not start the brawl); later inside the
  window: window closes, the normal damage reaction runs (brawl). A passive friendly (Fabien) keeps the window open — one
  bubble per window, never fights back. Grace resets in `OnEnable`; runtime only.
- **Friendly knockout winner:** `TryStartLooting` → Friendly → `friendlyDisappointedBarks` bubble, no loot,
  `DisengageFromCombat` there (returns true, so the caller doesn't log "target lost").
- Bystanders watching / commenting a player brawl: the brawl crowd (`Scripts/World/Crowd/CLAUDE.md`); a spectator never
  joins a fight with the player (`SetSpectating`: no assist, `FindMemberOpponent` skips the player) but still defends
  against anyone else (a monster). `WouldJoinPlayerFight` (the crowd's filter) reuses the scans' rules
  (`CanAssistAgainst` is shared with `FindPlayerOpponent`).
- Out of scope / later: hostile execute (hostile blows already kill), individual
  Hostile overrides, a tier dialogue condition, NPC combat reading `FactionCatalogSO.AreHostile` (faction vs faction).

---

## Mutual defense

- **Rule** = pure `FactionSO.Defends(self, selfGroup, other, otherGroup)` (`FactionTests`): a shared non-null
  `AidGroupSO` (`Entity._aidGroup`, faction-independent — e.g. a hidden crew who are workers on paper), **or** the
  defender's faction has `_membersDefendEachOther` and the other is the same faction or allied (either direction). The
  **defender's** flag decides. Flags: Company / Bandits / Monsters on, Neutral (workers) / Player off.
- **Area law** (spec-camp-brawl-response): the overload `Defends(…, otherIsPlayer, areaLaw)` adds `IsLawDefended`: the
  defender's combat faction is the loaded area's law (`AreaLaw.CurrentLaw`, `Scripts/Factions/CLAUDE.md`; StartingTown →
  Company) and the other is an NPC whose faction is not list-hostile to the law either way. Never the player. Both scans
  use it: a guard defends a worker (or a gang member) the player brawls, and engages a monster attacking one; an NPC
  fight between two sides the law defends (worker vs worker, gang vs worker, a guard brawling a worker: his colleagues
  stay out) is skipped. Against the player the law defends **only in a brawl** (the defended NPC and the player are a
  knockout pair): a gang member who attacks a player Hostile to the gang gets no guard's help. A law member Friendly by
  standing (a Company member player) does not assist the player against an NPC it defends by law (`FindPlayerOpponent`);
  a personal friend still does. **Limit:** a passive NPC hit by the player never fights, so nobody defends it.
- **Murder fight** (spec-murder-fight): a murder witness (`FactionMember.ReportsMurder`) never assists the player, and
  `FindMemberOpponent` skips its fight with the player — the murder fight is the witnesses' alone (`KNOCKOUT.md`).
- **One faction per entity** stays the rule — sub-groups go through `AidGroupSO`, never multi-faction membership.
- **Scan:** `TryJoinNearbyFight` = `TryAssistPlayer() || TryDefendMember()` at the same three call sites (Idle /
  Patrolling, Suspicious, Watching); each has its own throttle timer. `TryDefendMember` → non-passive → closest
  opponent of an `_active` brain in **Engaging / Attacking** (a Warning also sets `IsInCombat` — the warned target keeps
  its grace) with a live, conscious `_currentTarget` (**whoever started the fight** — a trespass brawl counts) and is
  defended. A defender without a faction still defends its aid group (brawl only). First scan staggered in `OnEnable`. Range measured to the **opponent**:
  `min(memberDefendRange, 0.9 × DisengageRange)`.
- **Skips:** a **solo brawl** (`StartBrawl(target, useFists, solo: true)`, scripted beats only — the Warden's
  beating of Fabien, the arena and its sparring, a `DialogueBrawl`) while its target is still the brain's `_currentTarget` (`IsSoloFight`, `EntityBrainSoloFightTests`;
  a retarget reopens it, cleared when the fight ends, runtime only); an opponent the defender also defends; the player
  when the defender is the player's personal friend (`IsFriendlyByOverride`: it stays out of a fight between its colleague
  and the player — the player is never on the defended side, that's the friendly assist's job); opponents neither faction-hostile nor a
  knockout pair.
- **Join:** perception reset (+ `ForceAware` for a stealth opponent), hostile → plain engage, else aggro target (brawl);
  fists when the defended colleague's brawl is a fistfight (`NpcArmament.FistsRequested`).
  `memberDefendBarks` (`Barks_MemberDefend`) once per `relationshipBarkCooldown`, `NPCEntity` only — monsters stay silent.
- Runtime only; no event-based call for help.
