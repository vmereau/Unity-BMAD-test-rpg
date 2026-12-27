using UnityEngine;

namespace Game.Combat
{
    /// <summary>Fistfighting skill tier the player has (spec-arena-fights-2-fistfighting). Expert wins over Beginner.</summary>
    public enum FistTier
    {
        None = 0,
        Beginner = 1,
        Expert = 2,
    }

    /// <summary>Quicker-punch variant under trial (<see cref="CombatConfigSO.unarmedSpeedMode"/>).</summary>
    public enum UnarmedSpeedMode
    {
        /// <summary>Every punch at the clip's own speed.</summary>
        Off = 0,
        /// <summary>Wind-up and recovery faster, the strike (HitboxEnable → HitboxDisable) at ×1.</summary>
        Recovery = 1,
        /// <summary>The whole punch faster.</summary>
        Clip = 2,
    }

    /// <summary>Part of a punch the Animator is playing, cut by the clip's hit events.</summary>
    public enum PunchPhase
    {
        /// <summary>From the attack state's enter to <c>HitboxEnable</c>.</summary>
        WindUp = 0,
        /// <summary>From <c>HitboxEnable</c> to <c>HitboxDisable</c>.</summary>
        Strike = 1,
        /// <summary>From <c>HitboxDisable</c> to the end of the state.</summary>
        Recovery = 2,
    }

    /// <summary>
    /// Pure rules of the Fistfighting tiers and the quicker-punch trial (spec-arena-fights-2-fistfighting). Tiers change the
    /// punches only: never the kick, never a weapon. Covered by <c>Tests/EditMode/FistfightingTests</c>.
    /// </summary>
    public static class FistfightingRules
    {
        public static FistTier Tier(bool hasBeginner, bool hasExpert) =>
            hasExpert ? FistTier.Expert : hasBeginner ? FistTier.Beginner : FistTier.None;

        /// <summary>Multiplier on a punch's stamina cost (<see cref="CombatConfigSO.attackStaminaCost"/>).</summary>
        public static float StaminaMultiplier(CombatConfigSO config, FistTier tier)
        {
            if (config == null) return 1f;
            switch (tier)
            {
                case FistTier.Expert: return Mathf.Max(0f, config.fistExpertStaminaMultiplier);
                case FistTier.Beginner: return Mathf.Max(0f, config.fistBeginnerStaminaMultiplier);
                default: return 1f;
            }
        }

        /// <summary>Multiplier on a punch's health damage, on top of the step's own <c>damageMultiplier</c>.</summary>
        public static float DamageMultiplier(CombatConfigSO config, FistTier tier)
        {
            if (config == null) return 1f;
            switch (tier)
            {
                case FistTier.Expert: return Mathf.Max(0f, config.fistExpertDamageMultiplier);
                case FistTier.Beginner: return Mathf.Max(0f, config.fistBeginnerDamageMultiplier);
                default: return Mathf.Max(0f, config.fistUntrainedDamageMultiplier);
            }
        }

        /// <summary>Unarmed attack states in Humanoid_Template (Attack_1..4_State): a longer combo has nowhere to go.</summary>
        public const int MAX_UNARMED_STATES = 4;

        /// <summary>
        /// Length of the unarmed combo: <see cref="CombatConfigSO.unarmedComboSteps"/>, or the longer
        /// <see cref="CombatConfigSO.fistExpertComboSteps"/> with Expert. Never more than the authored steps, nor than
        /// <see cref="MAX_UNARMED_STATES"/>.
        /// </summary>
        public static int ComboSteps(CombatConfigSO config, FistTier tier)
        {
            if (config == null) return 1;
            int steps = tier == FistTier.Expert
                ? Mathf.Max(config.unarmedComboSteps, config.fistExpertComboSteps)
                : config.unarmedComboSteps;
            int authored = config.unarmedAttacks != null ? config.unarmedAttacks.Length : 0;
            if (authored > 0) steps = Mathf.Min(steps, authored);
            return Mathf.Clamp(steps, 1, MAX_UNARMED_STATES);
        }

        /// <summary>
        /// The Animator's <c>AttackSpeed</c> for a punch in <paramref name="phase"/>. 1 when the mode is Off; Recovery
        /// speeds the wind-up and recovery and keeps the strike at ×1; Clip speeds the whole punch.
        /// </summary>
        public static float AttackSpeed(UnarmedSpeedMode mode, PunchPhase phase, float recoverySpeed, float clipSpeed)
        {
            switch (mode)
            {
                case UnarmedSpeedMode.Recovery:
                    return phase == PunchPhase.Strike ? 1f : Mathf.Max(0.1f, recoverySpeed);
                case UnarmedSpeedMode.Clip:
                    return Mathf.Max(0.1f, clipSpeed);
                default:
                    return 1f;
            }
        }
    }
}
