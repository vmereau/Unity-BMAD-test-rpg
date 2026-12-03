namespace Game.Combat
{
    /// <summary>
    /// Whether a draw / sheathe plays the Base leg step (spec-sword-drawn-animation-polish): only for a weapon family that
    /// stands in its own stance (<c>WeaponArchetypeSO.fullBodyCombatLocomotion</c> — the sword), started standing still on
    /// the ground and not sneaking (the step leaves from <c>LockOn Locomotion</c>). Moving, the legs keep walking and the
    /// 0.15 s locomotion blend is hidden by the gait. Pure — tested.
    /// </summary>
    public static class WeaponSwitchStepRule
    {
        /// <summary>Squared move input above which the player counts as moving (stick noise stays below).</summary>
        public const float MOVE_INPUT_SQR = 0.01f;

        public static bool ShouldStep(bool weaponHasOwnStance, bool moving, bool airborne, bool sneaking, bool swimming) =>
            weaponHasOwnStance && !moving && !airborne && !sneaking && !swimming;
    }
}
