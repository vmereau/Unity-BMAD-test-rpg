using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// What one HUD ability cooldown slot shows (spec-hud-kick-cooldown-icon): whether the ability is learned and its
    /// cooldown in seconds. One subclass per ability, on the player (e.g. <c>Game.Combat.KickCooldownSource</c>); the
    /// slot (<see cref="AbilityCooldownSlotUI"/>) polls it. An abstract component so the slot's reference serializes.
    /// </summary>
    public abstract class AbilityCooldownSource : MonoBehaviour
    {
        /// <summary>The ability is learned: the slot shows.</summary>
        public abstract bool IsUnlocked { get; }

        /// <summary>Seconds before the ability can be used again; 0 = ready.</summary>
        public abstract float CooldownRemaining { get; }

        /// <summary>Full cooldown in seconds (the refill's scale).</summary>
        public abstract float CooldownDuration { get; }
    }
}
