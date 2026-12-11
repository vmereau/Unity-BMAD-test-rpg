using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Factions
{
    /// <summary>
    /// The player's standings, memberships and ranks with every catalog faction (spec-faction-1-data-and-standing-core,
    /// faction-rules.md). Pure C#: owned by <c>WorldStateManager.Factions</c>, which passes its fact reader and raises
    /// <c>OnPlayerFactionChanged</c> from the changed callback. Stored per faction: base standing, earned-Shunned flag,
    /// held rank. Derived shunning, effective standing and discovery are computed on every read, never stored.
    /// </summary>
    public class PlayerFactionState
    {
        private const string TAG = "[Faction]";

        private class Record
        {
            public FactionStanding baseStanding;
            public bool earnedShunned;
            public string rankId; // null = not a member
        }

        private readonly FactionCatalogSO _catalog;
        private readonly Func<Fact, bool> _readFact;
        private readonly Action<FactionSO> _changed;
        private readonly Dictionary<FactionSO, Record> _records = new Dictionary<FactionSO, Record>();

        public FactionCatalogSO Catalog => _catalog;

        /// <param name="catalog">Factions the player can stand with + pair relations. Null = every change refused.</param>
        /// <param name="readFact">Fact reader for relation switches and discovery (null = every fact false).</param>
        /// <param name="changed">Called once per faction whose record changed (never by <see cref="Restore"/>).</param>
        public PlayerFactionState(FactionCatalogSO catalog, Func<Fact, bool> readFact, Action<FactionSO> changed = null)
        {
            _catalog = catalog;
            _readFact = readFact;
            _changed = changed;
        }

        // ── Reads ──────────────────────────────────────────────────────────────

        /// <summary>
        /// True when <paramref name="faction"/> is in the catalog (with its factionId): the player holds a standing with
        /// it. Factions outside the catalog keep the combat lists (spec-faction-2-relationship-tiers-from-standing).
        /// </summary>
        public bool IsListed(FactionSO faction) => IsListed(faction, out _);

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

        /// <summary>True when a held membership of another faction is shunned by <paramref name="faction"/> now.</summary>
        public bool IsDerivedShunned(FactionSO faction)
        {
            if (faction == null || _catalog == null) return false;
            foreach (var pair in _records)
                if (pair.Value.rankId != null && pair.Key != faction && _catalog.Shuns(faction, pair.Key, _readFact))
                    return true;
            return false;
        }

        /// <summary>The worse of the earned standing and the derived shunning (Hostile &lt; Shunned &lt; the rest).</summary>
        public FactionStanding GetEffective(FactionSO faction)
        {
            var earned = GetEarned(faction);
            if (earned == FactionStanding.Hostile) return FactionStanding.Hostile;
            return IsDerivedShunned(faction) ? FactionStanding.Shunned : earned;
        }

        /// <summary>Known from the start, revealed by its fact, or joined (now or before: Former member).</summary>
        public bool IsDiscovered(FactionSO faction)
        {
            if (faction == null) return false;
            if (faction.KnownFromStart) return true;
            if (_records.TryGetValue(faction, out var r) && (r.rankId != null || r.baseStanding == FactionStanding.FormerMember))
                return true;
            return faction.RevealFact != null && ReadFact(faction.RevealFact);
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
                if (_catalog.IsExclusive(faction, held, _readFact))
                    return Refuse("Join", faction, reason = $"membership is exclusive with '{held.name}'");
            }

            GetOrCreate(faction).rankId = rank.rankId;
            GameLog.Info(TAG, $"joined '{faction.name}' at rank '{rank.rankId}'");
            _changed?.Invoke(faction);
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
            var left = new List<FactionSO> { faction };
            foreach (var held in Memberships())
                if (held != faction && FactionSO.IsAncestorOf(faction, held)) left.Add(held);
            foreach (var f in left)
            {
                var record = _records[f];
                record.rankId = null;
                record.baseStanding = FactionStanding.FormerMember;
                GameLog.Info(TAG, $"left '{f.name}' → Former member");
            }
            foreach (var f in left) _changed?.Invoke(f);
            return true;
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
            GameLog.Info(TAG, $"'{faction.name}' rank → '{rankId}'");
            _changed?.Invoke(faction);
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
            GetOrCreate(faction).baseStanding = standing;
            GameLog.Info(TAG, $"'{faction.name}' base standing → {standing}");
            _changed?.Invoke(faction);
            return true;
        }

        /// <summary>Sets or clears the earned Shunned (crime, quest outcome). Clearing returns the underlying standing.</summary>
        public void SetEarnedShunned(FactionSO faction, bool shunned)
        {
            if (!IsListed(faction, out var reason)) { Refuse("SetShunned", faction, reason); return; }
            if (IsEarnedShunned(faction) == shunned) return;
            GetOrCreate(faction).earnedShunned = shunned;
            GameLog.Info(TAG, $"'{faction.name}' earned Shunned → {shunned}");
            _changed?.Invoke(faction);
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
                    rankId = pair.Value.rankId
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

                var record = new Record { earnedShunned = saved.earnedShunned, baseStanding = InitialOf(faction) };
                if (Enum.TryParse(saved.baseStanding, out FactionStanding parsed) &&
                    (parsed == FactionStanding.Hostile || parsed == FactionStanding.Neutral ||
                     parsed == FactionStanding.Friendly || parsed == FactionStanding.FormerMember))
                    record.baseStanding = parsed;
                else
                    GameLog.Warn(TAG, $"Restore: '{faction.name}' has invalid base standing '{saved.baseStanding}' — using its initial standing");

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

        private bool ReadFact(Fact fact) => _readFact != null && _readFact(fact);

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

        private static bool Refuse(string action, FactionSO faction, string reason)
        {
            GameLog.Info(TAG, $"{action} '{(faction != null ? faction.name : "null")}' refused: {reason}");
            return false;
        }
    }
}
