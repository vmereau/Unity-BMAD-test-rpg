using Game.Factions;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact on the player's state with one faction (spec-faction-3-authoring-surface): membership, rank or
    /// effective standing, read from <see cref="WorldStateManager.Factions"/>. NOT stored in <c>_worldFacts</c> and never
    /// written (<c>SetFact</c> refuses it). Every faction change raises <c>OnFactChanged</c> with
    /// <see cref="KeyFor"/>, so quest parts and talk openers may use it. Prefix intentionally not set.
    /// </summary>
    public abstract class FactionFact : Fact
    {
        [Tooltip("Faction of the faction catalog this fact reads.")]
        [SerializeField] protected FactionSO _faction;

        public FactionSO Faction => _faction;

        /// <summary>True for the player's current state. Null state or faction = false.</summary>
        public abstract bool Evaluate(PlayerFactionState state);

        /// <summary>Why this fact can never become true, or null when it is fine (shared with Quest Explorer V19).</summary>
        public virtual string Problem()
        {
            if (_faction == null) return "names no faction — always false";
            if (string.IsNullOrEmpty(_faction.FactionId)) return $"faction '{_faction.name}' has no factionId — always false";
            return null;
        }

        /// <summary>Change-event key raised for every change of <paramref name="faction"/> (debug / event only).</summary>
        public static string KeyFor(FactionSO faction) =>
            $"{WorldFactPrefix.Faction}.{(faction != null ? faction.FactionId : "null")}";

        protected string FactionKey => KeyFor(_faction);

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            string problem = Problem();
            if (problem != null) GameLog.Warn("[FactionFact]", $"{name} {problem}");
        }
#endif
    }
}
