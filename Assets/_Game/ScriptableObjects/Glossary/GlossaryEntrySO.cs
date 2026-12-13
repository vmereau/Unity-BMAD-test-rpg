using System.Collections.Generic;
using Game.Core;
using Game.NPC;
using Game.Quest;
using UnityEngine;

namespace Game.Glossary
{
    public enum GlossaryKind { Person, Place }

    /// <summary>
    /// One Glossary entry (spec-glossary-tab, UX pick 16B): a person the hero has met or a place found, with a note in
    /// the hero's own voice. A person is known through its NPC's met fact (<see cref="NPCEntity.MetFact"/>, set when a
    /// conversation with it opens) or any <see cref="IntroducedBy"/> fact; a place through its found fact (a
    /// <c>WorldFactTrigger</c> at the place). The baked fields are written by <c>Tools/Glossary/Refresh Glossary</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Glossary/Entry", fileName = "Glossary_")]
    public class GlossaryEntrySO : ScriptableObject
    {
        private const string TAG = "[GlossaryEntry]";

        [SerializeField] private GlossaryKind _kind;
        [Tooltip("Name on the row and the page title.")]
        [SerializeField] private string _displayName;
        [Tooltip("Heading the row sits under (The Company, Brann's Crew, The camp, The valley…). Heading order = catalog order.")]
        [SerializeField] private string _group;
        [Tooltip("People only: the role on the page line, after the group (\"reeve of the farm\").")]
        [SerializeField] private string _role;

        [Header("Known when")]
        [Tooltip("People only: the NPC. Its met fact lists the entry, its KilledFact marks it DEAD.")]
        [SerializeField] private NPCEntity _npc;
        [Tooltip("Places only: set by a WorldFactTrigger at the place.")]
        [SerializeField] private WorldFact _foundFact;
        [Tooltip("People only: any of these true also lists the entry before the hero has spoken to them.")]
        [SerializeField] private List<Fact> _introducedBy = new();

        [Header("Note (first person, the hero's opinion)")]
        [TextArea(3, 8)] [SerializeField] private string _note;
        [Tooltip("Added as a second paragraph once Later Note Fact is true.")]
        [TextArea(2, 6)] [SerializeField] private string _laterNote;
        [SerializeField] private Fact _laterNoteFact;

        [Header("Baked by Tools/Glossary/Refresh Glossary")]
        [Tooltip("People only: quests the person is part of (sets one of their facts, or their dialogue reacts to them).")]
        [SerializeField] private List<QuestSO> _appearsIn = new();
        [SerializeField] private bool _isTrainer;
        [SerializeField] private bool _isTrader;

        public GlossaryKind Kind => _kind;
        public string DisplayName => _displayName;
        public string Group => _group;
        public string Role => _role;
        public NPCEntity Npc => _npc;
        public IReadOnlyList<Fact> IntroducedBy => _introducedBy;
        public string Note => _note;
        public string LaterNote => _laterNote;
        public Fact LaterNoteFact => _laterNoteFact;
        public IReadOnlyList<QuestSO> AppearsIn => _appearsIn;
        public bool IsTrainer => _isTrainer;
        public bool IsTrader => _isTrader;

        /// <summary>The fact that lists the entry: the NPC's met fact for a person, the found fact for a place.</summary>
        public Fact KnownFact => _kind == GlossaryKind.Person ? (_npc != null ? _npc.MetFact : null) : _foundFact;

        /// <summary>People only: the NPC's KilledFact (DEAD); null for places.</summary>
        public Fact DeathFact => _kind == GlossaryKind.Person && _npc != null ? _npc.KilledFact : null;

        /// <summary>Why the entry can never be listed or shown right; null when it is complete.</summary>
        public string Problem()
        {
            if (string.IsNullOrWhiteSpace(_displayName)) return "no display name";
            if (string.IsNullOrWhiteSpace(_group)) return "no group";
            if (_kind == GlossaryKind.Person && _npc == null) return "a person without an NPC";
            if (KnownFact == null) return _kind == GlossaryKind.Person ? "its NPC has no met fact" : "no found fact";
            if (!string.IsNullOrWhiteSpace(_laterNote) && _laterNoteFact == null) return "a later note without a fact";
            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            string problem = Problem();
            if (problem != null) GameLog.Warn(TAG, $"{name}: {problem}");
        }
#endif
    }
}
