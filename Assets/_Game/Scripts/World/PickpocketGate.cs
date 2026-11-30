using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// <b>Static.</b> What NPC-side code needs to know about the player's pickpocketing (spec-pickpocket-core): the tier and
    /// the config, published by <c>PlayerPickpocket</c> so an interactable never reads <c>PlayerSkills</c>
    /// (World/CLAUDE.md → Locks). Reset on play-mode enter.
    /// </summary>
    public static class PickpocketGate
    {
        public static PickpocketTier PlayerTier { get; private set; }
        public static PickpocketConfigSO Config { get; private set; }
        private static Object s_publisher;

        /// <summary>True while an attempt runs (the HUD prompt and a second attempt stay out of the way).</summary>
        public static bool AttemptActive { get; private set; }

        public static void Publish(PickpocketTier tier, PickpocketConfigSO config, Object publisher)
        {
            PlayerTier = tier;
            Config = config;
            s_publisher = publisher;
        }

        /// <summary>Clears the gate if <paramref name="publisher"/> published it last (a stale player disabling after a new
        /// one enabled leaves the new one's tier alone).</summary>
        public static void Clear(Object publisher)
        {
            if (s_publisher != publisher) return;
            PlayerTier = PickpocketTier.None;
            Config = null;
            AttemptActive = false;
            s_publisher = null;
        }

        public static void SetAttemptActive(bool active) => AttemptActive = active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            PlayerTier = PickpocketTier.None;
            Config = null;
            AttemptActive = false;
            s_publisher = null;
        }
    }
}
