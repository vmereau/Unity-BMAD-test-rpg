using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Factions
{
    /// <summary>
    /// The player's standings, memberships and ranks with every catalog faction (spec-faction-1-data-and-standing-core,
    /// faction-rules.md). Pure C#: owned by <c>WorldStateManager.Factions</c>, which passes its fact reader and raises
    /// <c>OnPlayerFactionChanged</c> from the changed callback. Stored per faction: base standing, earned-Shunned flag,
    /// held rank, and whether a standing revealed the faction (spec-faction-8). Derived shunning, effective standing and the
    /// fact-based discovery are computed on every read, never stored.
    /// </summary>
    public class PlayerFactionState
    {
        private const string TAG = "[Faction]";

        private class Record
        {
            public FactionStanding baseStanding;
            public bool earnedShunned;
            public string rankId; // null = not a member
            public bool joinChainClosed; // an exclusive join closed this faction's join-chain quests (never reopens)
            public int unpaidMurders; // witnessed murders since the last fine (spec-faction-5): the fine grows with it
            // An earned Shunned or an act-set Hostile revealed the faction (spec-faction-8): latched, so paying the fine
            // never hides the card again.
            public bool discoveredByStanding;

            public Record Clone() => (Record)MemberwiseClone();
        }

        private readonly FactionCatalogSO _catalog;
        private readonly Func<Fact, bool> _readFact;
        private readonly Action<FactionSO> _changed;
        private Dictionary<FactionSO, Record> _records = new Dictionary<FactionSO, Record>();
        // While a batch runs (TryApply / CanApply): changed factions held back until it succeeds. Null = raise at once.
        private List<FactionSO> _heldChanges;
        // Dry run (CanApply): refusals and changes are not logged.
        private bool _quiet;
        // GuardedRead as one delegate (relation switches are read on perception / dialogue paths: no per-call allocation).
        private readonly Func<Fact, bool> _guardedRead;

        public FactionCatalogSO Catalog => _catalog;

        /// <param name="catalog">Factions the player can stand with + pair relations. Null = every change refused.</param>
        /// <param name="readFact">Fact reader for relation switches and discovery (null = every fact false).</param>
        /// <param name="changed">Called once per faction whose record changed (never by <see cref="Restore"/>).</param>
        public PlayerFactionState(FactionCatalogSO catalog, Func<Fact, bool> readFact, Action<FactionSO> changed = null)
        {
            _catalog = catalog;
            _readFact = readFact;
            _changed = changed;
            _guardedRead = GuardedRead;
        }

        // ── Reads ──────────────────────────────────────────────────────────────

        /// <summary>
        /// True when <paramref name="faction"/> is in the catalog (with its factionId): the player holds a standing with
        /// it. Factions outside the catalog keep the combat lists (spec-faction-2-relationship-tiers-from-standing).
        /// </summary>
        public bool IsListed(FactionSO faction) =>
            // No reason string: read on perception / dialogue paths (spec-faction-4-shunned-behavior review).
            faction != null && _catalog != null && !string.IsNullOrEmpty(faction.FactionId) &&
            _catalog.FindById(faction.FactionId) == faction;

        public bool IsMember(FactionSO faction) =>
            faction != null && _records.TryGetValue(faction, out var r) && r.rankId != null;

        /// <summary>Held rank id, or null when not a member.</summary>
        public string GetRankId(FactionSO faction) =>
            faction != null && _records.TryGetValue(faction, out var r) ? r.rankId : null;

        /// <summary>Rank N held in <paramref name="faction"/> (first rank = 1); 0 when not a member.</summary>
        public int GetRankTier(FactionSO faction)
        {
            string rankId = GetRankId(faction);
            return rankId == null ? 0 : faction.RankTier(rankId);
        }

        /// <summary>Factions the player is a member of.</summary>
        public List<FactionSO> Memberships()
        {
            var list = new List<FactionSO>();
            foreach (var pair in _records)
                if (pair.Value.rankId != null) list.Add(pair.Key);
            return list;
        }

        public bool IsEarnedShunned(FactionSO faction) =>
            faction != null && _records.TryGetValue(faction, out var r) && r.earnedShunned;

        /// <summary>Witnessed murders against <paramref name="faction"/> not yet paid for (spec-faction-5).</summary>
        public int GetUnpaidMurders(FactionSO faction) =>
            faction != null && _records.TryGetValue(faction, out var r) ? r.unpaidMurders : 0;

        /// <summary>The fine <paramref name="faction"/>'s authority asks now (<see cref="FactionSO.FineFor"/>); 0 for null.</summary>
        public int GetFine(FactionSO faction) => faction != null ? faction.FineFor(GetUnpaidMurders(faction)) : 0;

        /// <summary>
        /// True once joining a faction exclusive with <paramref name="faction"/> closed its join chain: quests tagged
        /// <c>QuestSO.joinChainOf</c> = it count as failed (spec-faction-3-authoring-surface). Never reopens by itself.
        /// </summary>
        public bool IsJoinChainClosed(FactionSO faction) =>
            faction != null && _records.TryGetValue(faction, out var r) && r.joinChainClosed;

        /// <summary>The standing earned by authored acts (no derived shunning).</summary>
        public FactionStanding GetEarned(FactionSO faction)
        {
            if (faction == null) return FactionStanding.Neutral;
            if (!_records.TryGetValue(faction, out var r)) return InitialOf(faction);
            if (r.baseStanding == FactionStanding.Hostile) return FactionStanding.Hostile;
            if (r.earnedShunned) return FactionStanding.Shunned;
            if (r.rankId != null) return FactionStanding.Member;
            return r.baseStanding;
        }

        /// <summary>
        /// The catalog pair relation of <paramref name="a"/> and <paramref name="b"/> is Hostile now (faction against
        /// faction, not attack on sight: spec-murder-fight reads it for a witness of the victim's enemies). False without a
        /// catalog or a pair.
        /// </summary>
        public bool AreFactionsHostile(FactionSO a, FactionSO b) =>
            _catalog != null && a != null && b != null && _catalog.AreHostile(a, b, _guardedRead);

        /// <summary>True when a held membership of another faction is shunned by <paramref name="faction"/> now.</summary>
        public bool IsDerivedShunned(FactionSO faction)
        {
            if (faction == null || _catalog == null) return false;
            foreach (var pair in _records)
                if (pair.Value.rankId != null && pair.Key != faction && _catalog.Shuns(faction, pair.Key, _guardedRead))
                    return true;
            return false;
        }

        /// <summary>
        /// The held memberships <paramref name="faction"/> shuns now, in catalog order: the causes of its derived
        /// shunning (spec-faction-6, Faction screen). Same live read as <see cref="IsDerivedShunned"/>; empty when none.
        /// </summary>
        public List<FactionSO> ShunnersOf(FactionSO faction)
        {
            var list = new List<FactionSO>();
            if (faction == null || _catalog == null) return list;
            foreach (var held in _catalog.Factions)
                if (held != null && held != faction && IsMember(held) && _catalog.Shuns(faction, held, _guardedRead))
                    list.Add(held);
            return list;
        }

        /// <summary>
        /// True when <paramref name="faction"/>'s authority NPC is dead (its <c>KilledFact</c> is set), so no one can take
        /// the fine (spec-faction-7, Faction screen fix line). Read-only; false without an authority or a killed fact.
        /// </summary>
        public bool IsAuthorityDead(FactionSO faction)
        {
            var authority = faction != null ? faction.AuthorityNpc : null;
            return authority != null && authority.KilledFact != null && _guardedRead(authority.KilledFact);
        }

        /// <summary>The worse of the earned standing and the derived shunning (Hostile &lt; Shunned &lt; the rest).</summary>
        public FactionStanding GetEffective(FactionSO faction)
        {
            var earned = GetEarned(faction);
            if (earned == FactionStanding.Hostile) return FactionStanding.Hostile;
            return IsDerivedShunned(faction) ? FactionStanding.Shunned : earned;
        }

        /// <summary>
        /// Known from the start, revealed by any of its reveal facts, joined (now or before: Former member), or revealed by
        /// an earned Shunned / an act-set Hostile (spec-faction-8: a faction that shuns the player is never "? ? ?").
        /// </summary>
        public bool IsDiscovered(FactionSO faction)
        {
            if (faction == null) return false;
            if (faction.KnownFromStart) return true;
            if (_records.TryGetValue(faction, out var r) &&
                (r.rankId != null || r.baseStanding == FactionStanding.FormerMember || r.discoveredByStanding))
                return true;
            var reveal = faction.RevealFacts;
            if (reveal == null) return false;
            for (int i = 0; i < reveal.Count; i++)
                if (reveal[i] != null && ReadFact(reveal[i])) return true;
            return false;
        }

        /// <summary>The faction is discovered and the entry's unlock fact (if any) is true.</summary>
        public bool IsLoreUnlocked(FactionSO faction, FactionLoreEntry entry)
        {
            if (entry == null || !IsDiscovered(faction)) return false;
            return entry.unlockFact == null || ReadFact(entry.unlockFact);
        }

        // ── Authored changes ───────────────────────────────────────────────────

        /// <summary>
        /// Joins <paramref name="faction"/> at <paramref name="rankId"/> (null = its first rank). Refused when already a
        /// member, the faction isn't in the catalog or has no such rank, the player is Hostile with it, a sub-faction's
        /// parent isn't held, or an exclusive pair holds another membership.
        /// </summary>
        public bool TryJoin(FactionSO faction, string rankId, out string reason)
        {
            reason = null;
            if (!IsListed(faction, out reason)) return Refuse("Join", faction, reason);
            if (IsMember(faction)) return Refuse("Join", faction, reason = "already a member");
            if (GetEarned(faction) == FactionStanding.Hostile)
                return Refuse("Join", faction, reason = "the player is Hostile with it — set a peaceful standing first");
            if (faction.ParentFaction != null && !IsMember(faction.ParentFaction))
                return Refuse("Join", faction, reason = $"not a member of its parent faction '{faction.ParentFaction.name}'");

            var rank = rankId == null ? faction.FirstRootRank : faction.FindRank(rankId);
            if (rank == null || faction.RankTier(rank.rankId) == 0)
                return Refuse("Join", faction, reason = rankId == null ? "it has no first rank" : $"unknown or broken rank '{rankId}'");

            foreach (var held in Memberships())
            {
                if (FactionSO.IsAncestorOf(held, faction) || FactionSO.IsAncestorOf(faction, held)) continue;
                if (_catalog.IsExclusive(faction, held, _guardedRead))
                    return Refuse("Join", faction, reason = $"membership is exclusive with '{held.name}'");
            }

            GetOrCreate(faction).rankId = rank.rankId;
            Log($"joined '{faction.name}' at rank '{rank.rankId}'");
            var closed = CloseExclusiveJoinChains(faction);
            Notify(faction);
            foreach (var f in closed) Notify(f);
            return true;
        }

        /// <summary>
        /// Leaves <paramref name="faction"/>: it becomes Former member, and so does every held sub-faction of it.
        /// Earned items, skills and the earned-Shunned flag are untouched. False when not a member.
        /// </summary>
        public bool Leave(FactionSO faction)
        {
            if (!IsMember(faction)) return false;

            // Every record changes first, then the events: a listener never sees a half-done cascade.
            var left = new List<FactionSO>();
            LeaveRecords(faction, left);
            foreach (var f in left) Notify(f);
            return true;
        }

        // Leave without events: the faction and its held sub-factions become Former member, each added to `changed`.
        private void LeaveRecords(FactionSO faction, List<FactionSO> changed)
        {
            var left = new List<FactionSO> { faction };
            foreach (var held in Memberships())
                if (held != faction && FactionSO.IsAncestorOf(faction, held)) left.Add(held);
            foreach (var f in left)
            {
                var record = _records[f];
                record.rankId = null;
                record.baseStanding = FactionStanding.FormerMember;
                Log($"left '{f.name}' → Former member");
                if (!changed.Contains(f)) changed.Add(f);
            }
        }

        /// <summary>Grants <paramref name="rankId"/> of a faction the player is a member of.</summary>
        public bool TrySetRank(FactionSO faction, string rankId, out string reason)
        {
            reason = null;
            if (!IsMember(faction)) return Refuse("SetRank", faction, reason = "not a member");
            if (faction.RankTier(rankId) == 0) return Refuse("SetRank", faction, reason = $"unknown or broken rank '{rankId}'");
            var record = _records[faction];
            if (record.rankId == rankId) return true;
            record.rankId = rankId;
            Log($"'{faction.name}' rank → '{rankId}'");
            Notify(faction);
            return true;
        }

        /// <summary>
        /// Sets the base standing to Hostile, Neutral or Friendly. Refused for a faction the player is a member of
        /// (leave first) and for Shunned / Member / Former member, which have their own calls.
        /// </summary>
        public bool TrySetBaseStanding(FactionSO faction, FactionStanding standing, out string reason)
        {
            reason = null;
            if (!IsListed(faction, out reason)) return Refuse("SetStanding", faction, reason);
            if (standing != FactionStanding.Hostile && standing != FactionStanding.Neutral && standing != FactionStanding.Friendly)
                return Refuse("SetStanding", faction, reason = $"{standing} is set by its own call (shunned flag / join / leave)");
            if (IsMember(faction)) return Refuse("SetStanding", faction, reason = "the player is a member — leave first");

            if (_records.TryGetValue(faction, out var existing) && existing.baseStanding == standing) return true;
            if (existing == null && InitialOf(faction) == standing) return true;
            var changedRecord = GetOrCreate(faction);
            changedRecord.baseStanding = standing;
            // Only an act that makes a faction Hostile against its nature reveals it (built-in enmity never does).
            if (standing == FactionStanding.Hostile && InitialOf(faction) != FactionStanding.Hostile)
                changedRecord.discoveredByStanding = true;
            Log($"'{faction.name}' base standing → {standing}");
            Notify(faction);
            return true;
        }

        /// <summary>Sets or clears the earned Shunned (crime, quest outcome). Clearing returns the underlying standing.</summary>
        public void SetEarnedShunned(FactionSO faction, bool shunned)
        {
            if (!IsListed(faction, out var reason)) { Refuse("SetShunned", faction, reason); return; }
            if (IsEarnedShunned(faction) == shunned) return;
            var record = GetOrCreate(faction);
            record.earnedShunned = shunned;
            if (shunned) record.discoveredByStanding = true;
            if (!shunned) record.unpaidMurders = 0; // nothing left to pay for
            Log($"'{faction.name}' earned Shunned → {shunned}");
            Notify(faction);
        }

        // ── Witnessed murder and fine (spec-faction-5-witnessed-murder-and-fine) ──

        /// <summary>
        /// A murder seen by a witness of each of <paramref name="factions"/> (catalog factions only; others and duplicates
        /// are skipped): a member is expelled first (<see cref="Leave"/>, sub-factions included), then the faction is
        /// earned-Shunned and its unpaid murders grow by one. One change per changed faction, after every record changed.
        /// Returns the factions that now shun the player for it.
        /// </summary>
        public List<FactionSO> RecordWitnessedMurder(IReadOnlyList<FactionSO> factions)
        {
            var shunning = new List<FactionSO>();
            var changed = new List<FactionSO>();
            if (factions == null) return shunning;
            for (int i = 0; i < factions.Count; i++)
            {
                var faction = factions[i];
                if (!IsListed(faction) || shunning.Contains(faction)) continue;
                if (IsMember(faction))
                {
                    Log($"murder of a fellow member — expelled from '{faction.name}'");
                    LeaveRecords(faction, changed);
                }
                var record = GetOrCreate(faction);
                record.earnedShunned = true;
                record.discoveredByStanding = true;
                record.unpaidMurders++;
                Log($"'{faction.name}' witnessed a murder → earned Shunned, unpaid murders {record.unpaidMurders}");
                shunning.Add(faction);
                if (!changed.Contains(faction)) changed.Add(faction);
            }
            foreach (var f in changed) Notify(f);
            return shunning;
        }

        /// <summary>
        /// Pays the fine: clears the earned Shunned and the unpaid murders. Refused when the player isn't earned-Shunned
        /// by the faction (a derived shunning has no fine). Never restores a membership. Gold is the caller's business.
        /// </summary>
        public bool TryPayFine(FactionSO faction, out string reason)
        {
            reason = null;
            if (!IsListed(faction, out reason)) return Refuse("PayFine", faction, reason);
            if (!IsEarnedShunned(faction)) return Refuse("PayFine", faction, reason = "no fine owed (not earned-Shunned)");
            var record = _records[faction];
            record.earnedShunned = false;
            record.unpaidMurders = 0;
            Log($"fine paid to '{faction.name}' → earned Shunned cleared");
            Notify(faction);
            return true;
        }

        // ── Authored act lists (dialogue choices, rewards) ─────────────────────

        /// <summary>
        /// Applies <paramref name="acts"/> in order, all or nothing: on the first refusal every record is put back and
        /// nothing is raised; on success one change per changed faction is raised, after every act. Leave of a faction
        /// the player isn't a member of is a refusal here. An empty / null list succeeds and changes nothing.
        /// </summary>
        public bool TryApply(IReadOnlyList<FactionAct> acts, out string reason) => RunBatch(acts, dryRun: false, out reason);

        /// <summary>True when <see cref="TryApply"/> would succeed now. Changes nothing, raises and logs nothing.</summary>
        public bool CanApply(IReadOnlyList<FactionAct> acts, out string reason) => RunBatch(acts, dryRun: true, out reason);

        public bool CanApply(IReadOnlyList<FactionAct> acts) => CanApply(acts, out _);

        private bool RunBatch(IReadOnlyList<FactionAct> acts, bool dryRun, out string reason)
        {
            reason = null;
            if (acts == null || acts.Count == 0) return true;
            if (_heldChanges != null) { reason = "a faction act list is already running"; return false; }

            var snapshot = new Dictionary<FactionSO, Record>(_records.Count);
            foreach (var pair in _records) snapshot[pair.Key] = pair.Value.Clone();
            var held = new List<FactionSO>();
            bool wasQuiet = _quiet;
            _heldChanges = held;
            _quiet = dryRun || wasQuiet;
            bool ok = false; // stays false if an act throws: the finally block then rolls back too
            try
            {
                for (int i = 0; i < acts.Count; i++)
                {
                    ok = false;
                    bool applied = ApplyOne(acts[i], out reason);
                    if (!applied)
                    {
                        reason = $"act {i + 1} ({(acts[i] != null ? acts[i].ToString() : "empty")}): {reason}";
                        break;
                    }
                    ok = true;
                }
            }
            finally
            {
                _heldChanges = null;
                _quiet = wasQuiet;
                if (!ok || dryRun) _records = snapshot;
            }
            if (!ok)
            {
                if (!dryRun) GameLog.Info(TAG, $"act list refused, nothing applied — {reason}");
                return false;
            }
            if (!dryRun) foreach (var f in held) _changed?.Invoke(f);
            return true;
        }

        private bool ApplyOne(FactionAct act, out string reason)
        {
            reason = null;
            if (act == null) { reason = "empty act"; return false; }
            switch (act.kind)
            {
                case FactionActKind.Join:
                    return TryJoin(act.faction, string.IsNullOrEmpty(act.rankId) ? null : act.rankId, out reason);
                case FactionActKind.Leave:
                    if (!IsListed(act.faction, out reason)) return false;
                    if (Leave(act.faction)) return true;
                    // Already left by an earlier act of this list (a parent's Leave cascades to its sub-factions): done.
                    if (_heldChanges != null && _heldChanges.Contains(act.faction) && GetEarned(act.faction) != FactionStanding.Member
                        && _records.TryGetValue(act.faction, out var left) && left.baseStanding == FactionStanding.FormerMember)
                        return true;
                    reason = "not a member";
                    return false;
                case FactionActKind.SetRank:
                    return TrySetRank(act.faction, act.rankId, out reason);
                case FactionActKind.SetStanding:
                    return TrySetBaseStanding(act.faction, act.Standing, out reason);
                case FactionActKind.PayFine:
                    return TryPayFine(act.faction, out reason);
                default:
                    reason = $"unknown act kind {act.kind}";
                    return false;
            }
        }

        // ── Save / load ────────────────────────────────────────────────────────

        public FactionStateSaveData Capture()
        {
            var data = new FactionStateSaveData();
            foreach (var pair in _records)
            {
                if (pair.Key == null || string.IsNullOrEmpty(pair.Key.FactionId)) continue;
                data.records.Add(new FactionRecordSaveData
                {
                    factionId = pair.Key.FactionId,
                    baseStanding = pair.Value.baseStanding.ToString(),
                    earnedShunned = pair.Value.earnedShunned,
                    rankId = pair.Value.rankId,
                    joinChainClosed = pair.Value.joinChainClosed,
                    unpaidMurders = pair.Value.unpaidMurders,
                    discoveredByStanding = pair.Value.discoveredByStanding
                });
            }
            return data;
        }

        /// <summary>Replaces the state with <paramref name="data"/> (null = fresh state). Raises nothing.</summary>
        public void Restore(FactionStateSaveData data)
        {
            _records.Clear();
            if (data?.records == null || data.records.Count == 0) return;
            if (_catalog == null)
            {
                GameLog.Error(TAG, $"Restore: no faction catalog on WorldStateManager — {data.records.Count} saved faction record(s) dropped");
                return;
            }
            foreach (var saved in data.records)
            {
                if (saved == null) continue;
                var faction = _catalog.FindById(saved.factionId);
                if (faction == null)
                {
                    GameLog.Warn(TAG, $"Restore: unknown faction id '{saved.factionId}' — skipped");
                    continue;
                }
                if (_records.ContainsKey(faction))
                    GameLog.Warn(TAG, $"Restore: duplicate record for '{saved.factionId}' — the last one wins");

                var record = new Record
                {
                    earnedShunned = saved.earnedShunned, joinChainClosed = saved.joinChainClosed, baseStanding = InitialOf(faction),
                    // Older saves have no flag: a saved earned Shunned still reveals (the act-set Hostile case below).
                    discoveredByStanding = saved.discoveredByStanding || saved.earnedShunned,
                    // Unpaid murders only count while earned-Shunned (paying clears both); older saves read 0.
                    unpaidMurders = saved.earnedShunned ? Math.Max(0, saved.unpaidMurders) : 0
                };
                if (Enum.TryParse(saved.baseStanding, out FactionStanding parsed) &&
                    (parsed == FactionStanding.Hostile || parsed == FactionStanding.Neutral ||
                     parsed == FactionStanding.Friendly || parsed == FactionStanding.FormerMember))
                    record.baseStanding = parsed;
                else
                    GameLog.Warn(TAG, $"Restore: '{faction.name}' has invalid base standing '{saved.baseStanding}' — using its initial standing");
                // An older save's act-set Hostile (a base differing from the initial one) still reveals the faction.
                if (record.baseStanding == FactionStanding.Hostile && InitialOf(faction) != FactionStanding.Hostile)
                    record.discoveredByStanding = true;

                if (!string.IsNullOrEmpty(saved.rankId))
                {
                    if (faction.RankTier(saved.rankId) > 0) record.rankId = saved.rankId;
                    else
                    {
                        var first = faction.FirstRootRank;
                        GameLog.Warn(TAG, $"Restore: '{faction.name}' rank '{saved.rankId}' is unknown — " +
                                          (first != null ? $"using first rank '{first.rankId}'" : "it has no ranks, membership dropped"));
                        record.rankId = first?.rankId;
                    }
                }
                if (record.rankId != null && record.baseStanding == FactionStanding.Hostile)
                {
                    GameLog.Warn(TAG, $"Restore: '{faction.name}' is a member with a Hostile base — base set to Neutral");
                    record.baseStanding = FactionStanding.Neutral;
                }
                _records[faction] = record;
            }
            DropOrphanSubMemberships();
        }

        // A sub-faction membership needs its parent's (the parent may have been skipped or lost its rank on load).
        private void DropOrphanSubMemberships()
        {
            bool dropped;
            do
            {
                dropped = false;
                foreach (var pair in _records)
                {
                    var parent = pair.Key.ParentFaction;
                    if (pair.Value.rankId == null || parent == null || IsMember(parent)) continue;
                    GameLog.Warn(TAG, $"Restore: '{pair.Key.name}' held without its parent '{parent.name}' — membership dropped (Former member)");
                    pair.Value.rankId = null;
                    pair.Value.baseStanding = FactionStanding.FormerMember;
                    dropped = true;
                }
            } while (dropped);
        }

        // ── Internal ───────────────────────────────────────────────────────────

        private bool ReadFact(Fact fact) => GuardedRead(fact);

        // Relation switches and discovery read facts; a faction fact used as a switch fact would read the standing again
        // without end (FactionCatalogSO warns). Past MAX_READ_DEPTH nested reads the fact counts as false, logged once.
        private const int MAX_READ_DEPTH = 8;
        private int _readDepth;
        private bool _warnedReadLoop;

        private bool GuardedRead(Fact fact)
        {
            if (_readFact == null || fact == null) return false;
            if (_readDepth >= MAX_READ_DEPTH)
            {
                if (!_warnedReadLoop)
                    GameLog.Error(TAG, $"fact '{fact.name}' read in a loop through the faction state (a faction fact drives a relation switch?) — read as false");
                _warnedReadLoop = true;
                return false;
            }
            _readDepth++;
            try { return _readFact(fact); }
            finally { _readDepth--; }
        }

        private static FactionStanding InitialOf(FactionSO faction)
        {
            var initial = faction.InitialStanding;
            return initial == FactionStanding.Hostile || initial == FactionStanding.Friendly ? initial : FactionStanding.Neutral;
        }

        private Record GetOrCreate(FactionSO faction)
        {
            if (!_records.TryGetValue(faction, out var record))
            {
                record = new Record { baseStanding = InitialOf(faction) };
                _records[faction] = record;
            }
            return record;
        }

        private bool IsListed(FactionSO faction, out string reason)
        {
            reason = null;
            if (faction == null) reason = "no faction given";
            else if (_catalog == null) reason = "no faction catalog";
            else if (string.IsNullOrEmpty(faction.FactionId) || _catalog.FindById(faction.FactionId) != faction)
                reason = $"'{faction.name}' is not in the faction catalog (or has no factionId)";
            return reason == null;
        }

        private bool Refuse(string action, FactionSO faction, string reason)
        {
            if (!_quiet) GameLog.Info(TAG, $"{action} '{(faction != null ? faction.name : "null")}' refused: {reason}");
            return false;
        }

        private void Log(string message)
        {
            if (!_quiet) GameLog.Info(TAG, message);
        }

        // One change notification: held back while a batch runs (each faction once, in order), else raised at once.
        private void Notify(FactionSO faction)
        {
            if (_heldChanges != null) { if (!_heldChanges.Contains(faction)) _heldChanges.Add(faction); }
            else _changed?.Invoke(faction);
        }

        // An exclusive join closes the join chain of every listed faction exclusive with the joined one now (pairs inside
        // one parent chain excluded, as for the join refusal). Stored: it never reopens by itself.
        private List<FactionSO> CloseExclusiveJoinChains(FactionSO joined)
        {
            var closed = new List<FactionSO>();
            if (_catalog == null) return closed;
            foreach (var other in _catalog.Factions)
            {
                if (other == null || other == joined || !IsListed(other, out _)) continue;
                if (FactionSO.IsAncestorOf(other, joined) || FactionSO.IsAncestorOf(joined, other)) continue;
                if (!_catalog.IsExclusive(joined, other, _guardedRead) || IsJoinChainClosed(other)) continue;
                GetOrCreate(other).joinChainClosed = true;
                Log($"'{other.name}' join chain closed (exclusive with '{joined.name}')");
                closed.Add(other);
            }
            return closed;
        }
    }
}
