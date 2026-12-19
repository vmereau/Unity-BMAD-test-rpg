using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Factions
{
    /// <summary>
    /// The law of an area (spec-camp-brawl-response): one per region scene (StartingTown → Company). Members of the law
    /// faction defend any NPC of the loaded region whose faction is not hostile to them (<see cref="FactionSO.Defends(FactionSO, AidGroupSO, FactionSO, AidGroupSO, bool, FactionSO)"/>).
    /// Read as <see cref="CurrentLaw"/>; the whole loaded region is its area. Story 4 reads it as a murder-fine owner.
    /// </summary>
    public class AreaLaw : MonoBehaviour
    {
        private const string TAG = "[AreaLaw]";

        [Tooltip("The faction that keeps the peace here: its members step into a fight to defend anyone it doesn't hate.")]
        [SerializeField] private FactionSO _lawFaction;

        /// <summary>The enabled area law, or null (no law: defense works as before).</summary>
        public static AreaLaw Current { get; private set; }

        /// <summary>The law faction of the loaded area, or null.</summary>
        public static FactionSO CurrentLaw => Current != null ? Current._lawFaction : null;

        public FactionSO LawFaction => _lawFaction;

        private static readonly List<AreaLaw> _enabled = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            _enabled.Clear();
        }

        private void OnEnable()
        {
            if (_lawFaction == null) GameLog.Warn(TAG, $"{name}: no law faction — this area has no law");
            Register(this);
        }

        private void OnDisable() => Unregister(this);

        /// <summary>
        /// Makes <paramref name="law"/> current unless another one already is (that one is kept, one warning); a law kept
        /// waiting takes over when the current one is disabled (a region loaded before the last one unloads).
        /// </summary>
        internal static void Register(AreaLaw law)
        {
            if (law == null || _enabled.Contains(law)) return;
            _enabled.Add(law);
            if (Current != null && Current != law)
            {
                GameLog.Warn(TAG, $"{law.name}: a second area law is enabled while {Current.name} is — {Current.name} kept");
                return;
            }
            Current = law;
        }

        internal static void Unregister(AreaLaw law)
        {
            if (law == null) return;
            _enabled.Remove(law);
            if (Current != law) return;
            Current = null;
            for (int i = 0; i < _enabled.Count && Current == null; i++)
                if (_enabled[i] != null) Current = _enabled[i];
        }

#if UNITY_EDITOR
        /// <summary>Test-only setup.</summary>
        public AreaLaw InitForTest(FactionSO lawFaction)
        {
            _lawFaction = lawFaction;
            return this;
        }
#endif
    }
}
