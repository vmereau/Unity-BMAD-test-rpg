using System.Collections.Generic;
using Game.Core;
using Game.NPC;
using UnityEngine;

namespace Game.Factions
{
    [CreateAssetMenu(menuName = "Game/Faction", fileName = "Faction_")]
    public class FactionSO : ScriptableObject
    {
        [Tooltip("Display name shown in debug tools.")]
        public string factionName;

        [Tooltip("Factions this faction will actively engage in combat. Set symmetrically — if A lists B, B should usually list A.")]
        [SerializeField] private List<FactionSO> _hostileFactions = new();

        [Tooltip("Factions this one never fights (either direction). Allied with Faction_Player = Friendly tier; with " +
                 "_membersDefendEachOther, allies are defended like own members.")]
        [SerializeField] private List<FactionSO> _alliedFactions = new();

        [Tooltip("Members join a fight a fellow (or allied) member is in, against its opponent. Off for workers.")]
        [SerializeField] private bool _membersDefendEachOther;

        [Header("Player faction (spec-faction-1-data-and-standing-core)")]
        [Tooltip("Stable id, saved with the player's faction state. Never rename once shipped.")]
        [SerializeField] private string _factionId;
        [Tooltip("Emblem shown on the Faction screen.")]
        [SerializeField] private Sprite _emblem;
        [Tooltip("Discovered from the start of a new game (shown on the Faction screen).")]
        [SerializeField] private bool _knownFromStart;
        [Tooltip("Any of these facts true reveals the faction (when not known from the start). Several beats may reveal one " +
                 "faction (spec-faction-8-join-the-crew).")]
        [SerializeField] private List<Fact> _revealFacts = new();
        [Tooltip("The player's standing before any authored act: Neutral, or Hostile / Friendly for enmity or " +
                 "friendship built into the faction.")]
        [SerializeField] private FactionStanding _initialStanding = FactionStanding.Neutral;
        [Tooltip("Set for a sub-faction: joining it needs (and keeps) the parent membership.")]
        [SerializeField] private FactionSO _parentFaction;
        [Tooltip("Rank ladder. Ranks chain through previousRankId and may branch.")]
        [SerializeField] private List<FactionRank> _ranks = new();
        [Tooltip("Lore entries, each unlocked by its fact.")]
        [SerializeField] private List<FactionLoreEntry> _lore = new();
        [Tooltip("NPC whose fine topic clears an earned Shunned (optional).")]
        [SerializeField] private NPCEntity _authorityNpc;
        [Tooltip("Fine for one unpaid witnessed murder, paid to the authority NPC (spec-faction-5-witnessed-murder-and-fine).")]
        [Min(0)] [SerializeField] private int _fineGold;
        [Tooltip("Added to the fine for each unpaid witnessed murder after the first.")]
        [Min(0)] [SerializeField] private int _fineGoldPerExtraMurder;
        [Tooltip("Lines this faction's NPCs say while it shuns the player (spec-faction-4-shunned-behavior). An NPC's own " +
                 "brush-off barks win.")]
        [SerializeField] private Game.Dialogue.BarkSetSO _brushOffBarks;

        /// <summary>Structural guard for walking parent-faction chains (a loop is a data error).</summary>
        public const int MAX_PARENT_DEPTH = 16;

        /// <summary>True when <paramref name="ancestor"/> is a parent (at any depth) of <paramref name="faction"/>.</summary>
        public static bool IsAncestorOf(FactionSO ancestor, FactionSO faction)
        {
            var parent = faction != null ? faction.ParentFaction : null;
            for (int depth = 0; parent != null && depth < MAX_PARENT_DEPTH; depth++, parent = parent.ParentFaction)
                if (parent == ancestor) return true;
            return false;
        }

        public string FactionId => _factionId;
        public Sprite Emblem => _emblem;
        public bool KnownFromStart => _knownFromStart;
        public IReadOnlyList<Fact> RevealFacts => _revealFacts;
        public FactionStanding InitialStanding => _initialStanding;
        public FactionSO ParentFaction => _parentFaction;
        public IReadOnlyList<FactionRank> Ranks => _ranks;
        public IReadOnlyList<FactionLoreEntry> Lore => _lore;
        public NPCEntity AuthorityNpc => _authorityNpc;
        public int FineGold => _fineGold;
        public int FineGoldPerExtraMurder => _fineGoldPerExtraMurder;

        /// <summary>
        /// Fine owed for <paramref name="unpaidMurders"/> witnessed murders: the base fine plus the per-murder step for each
        /// murder after the first. Never below the base fine (0 unpaid → the base, used by previews).
        /// </summary>
        public int FineFor(int unpaidMurders)
        {
            int extra = Mathf.Max(0, unpaidMurders - 1);
            return Mathf.Max(0, _fineGold) + Mathf.Max(0, _fineGoldPerExtraMurder) * extra;
        }
        public Game.Dialogue.BarkSetSO BrushOffBarks => _brushOffBarks;

        /// <summary>The rank with <paramref name="rankId"/>, or null.</summary>
        public FactionRank FindRank(string rankId)
        {
            if (string.IsNullOrEmpty(rankId)) return null;
            foreach (var rank in _ranks)
                if (rank != null && rank.rankId == rankId) return rank;
            return null;
        }

        /// <summary>The first listed rank with no previous rank (the default join rank), or null.</summary>
        public FactionRank FirstRootRank
        {
            get
            {
                foreach (var rank in _ranks)
                    if (rank != null && !string.IsNullOrEmpty(rank.rankId) && rank.IsRoot) return rank;
                return null;
            }
        }

        /// <summary>Rank N: depth of <paramref name="rankId"/> in the ladder (a first rank = 1). 0 when unknown or in a cycle.</summary>
        public int RankTier(string rankId) => RanksHeld(rankId).Count;

        /// <summary>The deepest rank N of the ladder (0 = no valid rank).</summary>
        public int MaxRankTier
        {
            get
            {
                int max = 0;
                foreach (var rank in _ranks)
                    if (rank != null) max = Mathf.Max(max, RankTier(rank.rankId));
                return max;
            }
        }

        /// <summary>
        /// The ranks from a first rank down to <paramref name="rankId"/> (the ranks held on the way). Empty when the
        /// rank is unknown, its chain names an unknown rank, or the chain loops.
        /// </summary>
        public List<FactionRank> RanksHeld(string rankId)
        {
            var path = new List<FactionRank>();
            var rank = FindRank(rankId);
            while (rank != null)
            {
                if (path.Contains(rank)) { path.Clear(); return path; } // cycle
                path.Add(rank);
                if (rank.IsRoot) { path.Reverse(); return path; }
                rank = FindRank(rank.previousRankId);
            }
            path.Clear(); // broken chain
            return path;
        }

        public bool IsHostileTo(FactionSO other) => other != null && _hostileFactions.Contains(other);
        public bool IsAlliedWith(FactionSO other) => other != null && _alliedFactions.Contains(other);
        public bool MembersDefendEachOther => _membersDefendEachOther;

        /// <summary>
        /// True when an entity of (<paramref name="self"/>, <paramref name="selfGroup"/>) defends one of
        /// (<paramref name="other"/>, <paramref name="otherGroup"/>): a shared non-null aid group, or self's faction
        /// defends its members and other is that faction or allied with it (either direction).
        /// </summary>
        public static bool Defends(FactionSO self, AidGroupSO selfGroup, FactionSO other, AidGroupSO otherGroup)
        {
            if (selfGroup != null && selfGroup == otherGroup) return true;
            if (self == null || other == null || !self.MembersDefendEachOther) return false;
            return other == self || self.IsAlliedWith(other) || other.IsAlliedWith(self);
        }

        /// <summary>
        /// <see cref="Defends(FactionSO, AidGroupSO, FactionSO, AidGroupSO)"/>, or area-law defense
        /// (spec-camp-brawl-response): <paramref name="self"/> is the area's law faction (<paramref name="areaLaw"/>) and the
        /// other is an NPC (never the player) whose faction is not list-hostile to the law either way.
        /// </summary>
        public static bool Defends(FactionSO self, AidGroupSO selfGroup, FactionSO other, AidGroupSO otherGroup,
            bool otherIsPlayer, FactionSO areaLaw)
        {
            if (otherIsPlayer) return false;
            if (Defends(self, selfGroup, other, otherGroup)) return true;
            return IsLawDefended(self, other, areaLaw);
        }

        /// <summary>True when <paramref name="self"/> is <paramref name="areaLaw"/> and <paramref name="other"/> (an NPC's
        /// faction) is not list-hostile to it either way.</summary>
        public static bool IsLawDefended(FactionSO self, FactionSO other, FactionSO areaLaw) =>
            areaLaw != null && self == areaLaw && other != null && !AreHostile(areaLaw, other);

        /// <summary>True when either faction lists the other as hostile (null-safe). Shared rule for player-facing
        /// hostility checks (lock-on targets, NPC interaction gating).</summary>
        public static bool AreHostile(FactionSO a, FactionSO b) =>
            a != null && b != null && (a.IsHostileTo(b) || b.IsHostileTo(a));

        #if UNITY_EDITOR
        private const string TAG = "[Faction]";

        // Test-only chainable setup. Mirrors WorldFact.Init pattern.
        public FactionSO InitForTest(List<FactionSO> hostile, List<FactionSO> allied = null, bool defendMembers = false)
        {
            _hostileFactions = hostile ?? new List<FactionSO>();
            _alliedFactions = allied ?? new List<FactionSO>();
            _membersDefendEachOther = defendMembers;
            return this;
        }

        // Test-only setup of the player-faction data.
        public FactionSO InitPlayerFactionForTest(string factionId, List<FactionRank> ranks = null,
            FactionSO parent = null, FactionStanding initialStanding = FactionStanding.Neutral,
            bool knownFromStart = false, Fact revealFact = null, List<FactionLoreEntry> lore = null)
        {
            _factionId = factionId;
            _ranks = ranks ?? new List<FactionRank>();
            _parentFaction = parent;
            _initialStanding = initialStanding;
            _knownFromStart = knownFromStart;
            _revealFacts = revealFact != null ? new List<Fact> { revealFact } : new List<Fact>();
            _lore = lore ?? new List<FactionLoreEntry>();
            return this;
        }

        // Test-only: several reveal facts (any one reveals the faction).
        public FactionSO InitRevealFactsForTest(params Fact[] revealFacts)
        {
            _revealFacts = new List<Fact>(revealFacts);
            return this;
        }

        // Test-only setup of the authority NPC and the fine.
        public FactionSO InitFineForTest(NPCEntity authority, int fineGold, int perExtraMurder = 0)
        {
            _authorityNpc = authority;
            _fineGold = fineGold;
            _fineGoldPerExtraMurder = perExtraMurder;
            return this;
        }

        private void OnValidate()
        {
            ValidatePlayerFactionData();
            // Self-hostility makes same-faction members target each other (friendly fire) — almost always a misconfig.
            if (_hostileFactions.Contains(this))
                GameLog.Warn(TAG, $"'{name}': lists itself in hostileFactions — same-faction members will target each other.");
            if (_hostileFactions.Contains(null))
                GameLog.Warn(TAG, $"'{name}': hostileFactions contains a null/missing entry — clean it up.");
        }

        // True when following previousRankId from `start` comes back to a rank already visited.
        private bool ChainLoops(FactionRank start)
        {
            var seen = new HashSet<FactionRank>();
            for (var rank = start; rank != null && !rank.IsRoot; rank = FindRank(rank.previousRankId))
                if (!seen.Add(rank)) return true;
            return false;
        }

        private void ValidatePlayerFactionData()
        {
            if (_fineGold < 0 || _fineGoldPerExtraMurder < 0)
                GameLog.Warn(TAG, $"'{name}': a fine value is negative (read as 0).");
            if (_initialStanding != FactionStanding.Neutral && _initialStanding != FactionStanding.Hostile &&
                _initialStanding != FactionStanding.Friendly)
                GameLog.Warn(TAG, $"'{name}': initialStanding {_initialStanding} — only Hostile, Neutral or Friendly can be initial (read as Neutral).");
            var parent = _parentFaction;
            for (int depth = 0; parent != null && depth < MAX_PARENT_DEPTH; depth++, parent = parent.ParentFaction)
                if (parent == this) { GameLog.Warn(TAG, $"'{name}': its parent-faction chain loops back to itself."); break; }

            var ids = new HashSet<string>();
            foreach (var rank in _ranks)
            {
                if (rank == null) continue;
                if (string.IsNullOrEmpty(rank.rankId)) { GameLog.Warn(TAG, $"'{name}': a rank has no rankId."); continue; }
                if (!ids.Add(rank.rankId)) GameLog.Warn(TAG, $"'{name}': duplicate rankId '{rank.rankId}'.");
            }
            foreach (var rank in _ranks)
            {
                if (rank == null || string.IsNullOrEmpty(rank.rankId)) continue;
                if (!rank.IsRoot && !ids.Contains(rank.previousRankId))
                    GameLog.Warn(TAG, $"'{name}': rank '{rank.rankId}' follows unknown rank '{rank.previousRankId}'.");
                else if (RankTier(rank.rankId) == 0)
                    GameLog.Warn(TAG, ChainLoops(rank)
                        ? $"'{name}': rank '{rank.rankId}' is in a rank cycle."
                        : $"'{name}': rank '{rank.rankId}' sits on a chain broken higher up (an earlier rank follows an unknown rank).");
            }
        }
        #endif
    }
}
