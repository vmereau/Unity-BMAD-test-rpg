using UnityEngine;

namespace Game.Combat
{
    /// <summary>What a melee contact turned into, for hit feedback (<see cref="CombatImpactFeedback"/>).</summary>
    public enum CombatImpactKind { Hit, Block, PerfectBlock }

    /// <summary>
    /// What made a landed hit heavy (Finisher / Stagger / Kill: only the player's landed hits set them), and whether the
    /// contact was a kick (any attacker, any kind; the arena crowd reads it, the hit-stop ignores it).
    /// </summary>
    [System.Flags]
    public enum CombatImpactFlags
    {
        None = 0,
        Finisher = 1,    // last step of the combo
        Stagger = 2,     // the hit staggered or knocked the target down
        Kill = 4,        // the hit killed or knocked the target out
        Kick = 8,        // the contact was a kick (spec-arena-fights-7-crowd)
    }

    /// <summary>
    /// A melee contact between two bodies (spec-hit-stop-camera-impulse), raised on <c>OnCombatImpact</c> by
    /// <see cref="PlayerCombat"/> and <c>EntityMeleeAttacker</c> for every Hit / Block / PerfectBlock (never Dodged, never
    /// arrows). The listener filters out contacts without the player.
    /// </summary>
    [System.Serializable]
    public struct CombatImpact
    {
        /// <summary>The flags that make a landed hit heavy (hit-stop force and durations).</summary>
        public const CombatImpactFlags HeavyFlags = CombatImpactFlags.Finisher | CombatImpactFlags.Stagger | CombatImpactFlags.Kill;

        public GameObject attacker;
        public GameObject victim;
        public CombatImpactKind kind;
        public CombatImpactFlags flags;

        public CombatImpact(GameObject attacker, GameObject victim, CombatImpactKind kind, CombatImpactFlags flags)
        {
            this.attacker = attacker;
            this.victim = victim;
            this.kind = kind;
            this.flags = flags;
        }

        /// <summary>Kind of a resolved hit; false for <see cref="HitResult.Dodged"/> (no impact).</summary>
        public static bool TryKindOf(HitResult result, out CombatImpactKind kind)
        {
            switch (result)
            {
                case HitResult.NotBlocked: kind = CombatImpactKind.Hit; return true;
                case HitResult.Blocked: kind = CombatImpactKind.Block; return true;
                case HitResult.PerfectBlock: kind = CombatImpactKind.PerfectBlock; return true;
                default: kind = CombatImpactKind.Hit; return false;
            }
        }
    }
}
