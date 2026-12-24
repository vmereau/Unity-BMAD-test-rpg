using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact: true while at least <see cref="Needed"/> of <see cref="Facts"/> are true ("four of the eight favours", "two of the three
    /// witnesses"). The facts may be stored or computed, but not another count. NOT stored, and raises no change event of its own: quests read
    /// everything again on any fact change, and memory / choice conditions read on demand. An event-driven scene reader sees it on its poll.
    /// Prefix intentionally not set.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Count Fact", fileName = "CountFact_")]
    public class CountFact : Fact
    {
        [Tooltip("The facts that are counted. The same one twice counts once.")]
        [SerializeField] private Fact[] _facts;
        [Tooltip("How many of them must be true.")]
        [Min(1)] [SerializeField] private int _needed = 1;

        public Fact[] Facts => _facts ?? System.Array.Empty<Fact>();
        public int Needed => Mathf.Max(1, _needed);

        /// <summary>Runtime / test initialiser.</summary>
        public CountFact Init(int needed, params Fact[] facts)
        {
            _needed = needed;
            _facts = facts;
            return this;
        }

        public bool IsTrueNow(WorldStateManager world) => CountTrue(world) >= Needed;

        /// <summary>How many are true now.</summary>
        public int CountTrue(WorldStateManager world)
        {
            int count = 0;
            Fact[] facts = Facts;
            for (int i = 0; i < facts.Length; i++)
                if (facts[i] != null && !(facts[i] is CountFact) && System.Array.IndexOf(facts, facts[i]) == i && world.GetFact(facts[i])) count++;
            return count;
        }

        /// <summary>Why this fact can't work, or null when it is fine (shared with Quest Explorer V19).</summary>
        public string Problem()
        {
            Fact[] facts = Facts;
            for (int i = 0; i < facts.Length; i++)
            {
                if (facts[i] == null) return $"has an empty slot ({i})";
                if (facts[i] is CountFact) return $"counts another count ('{facts[i].name}'), which is never read";
                if (System.Array.IndexOf(facts, facts[i]) != i) return $"lists '{facts[i].name}' twice";
            }
            return Needed > facts.Length ? $"needs {Needed} of only {facts.Length} facts: never true" : null;
        }

        /// <summary>For debugging only, not a stored key.</summary>
        public override string ToString() => $"Count.{name}.{Needed}";

#if UNITY_EDITOR
        private void OnValidate()
        {
            string problem = Problem();
            if (problem != null) GameLog.Warn("[CountFact]", $"{name} {problem}");
        }
#endif
    }
}
