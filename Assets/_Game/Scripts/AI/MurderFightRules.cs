namespace Game.AI
{
    /// <summary>What a murder witness does (spec-murder-fight). <c>Out</c> = stays out and never counts.</summary>
    public enum MurderRole { Out, Fight, Flee }

    /// <summary>Where a pending murder stands.</summary>
    public enum MurderOutcome { Pending, Final, NoCrime }

    /// <summary>The downed player's next step while he waits for an executioner.</summary>
    public enum ExecutionStep { Wait, Assign, Recover, Die }

    /// <summary>
    /// Pure rules of the witnessed-murder fight (spec-murder-fight, <c>MurderFightRulesTests</c>). The scene component
    /// <see cref="MurderFight"/> feeds them.
    /// </summary>
    public static class MurderFightRules
    {
        public const string FIGHT = "Fight";
        public const string FLEE = "Flee";
        public const string OUT = "Out";

        /// <summary>
        /// A witness's role. A personal friend of the player, a witness already hostile to him, or one whose faction is the
        /// victim's enemy stays out. One that can't fight (passive, no attacker) or whose style flees a lethal fight flees.
        /// Everyone else fights to the death.
        /// </summary>
        public static MurderRole Classify(bool personalFriend, bool hostileToPlayer, bool enemyOfVictim, bool canFight,
            bool fleesByStyle)
        {
            if (personalFriend || hostileToPlayer || enemyOfVictim) return MurderRole.Out;
            return !canFight || fleesByStyle ? MurderRole.Flee : MurderRole.Fight;
        }

        /// <summary>A fleeing witness hit by the player fights back to the death, unless it can't fight at all.</summary>
        public static MurderRole OnHitByPlayer(MurderRole role, bool canFight) =>
            role == MurderRole.Flee && canFight ? MurderRole.Fight : role;

        /// <summary>A role that takes part (fights or flees): the only witnesses the murder counts.</summary>
        public static bool Reports(MurderRole role) => role == MurderRole.Fight || role == MurderRole.Flee;

        /// <summary>
        /// Never settled while the player waits for his execution or a witness still hunts / flees him. Then: final when a
        /// reporting witness lives, otherwise no crime.
        /// </summary>
        public static MurderOutcome Settle(bool playerAwaitingExecution, bool anyHunting, bool anyAlive)
        {
            if (playerAwaitingExecution || anyHunting) return MurderOutcome.Pending;
            return anyAlive ? MurderOutcome.Final : MurderOutcome.NoCrime;
        }

        /// <summary>
        /// The 0-HP blow of a reporting witness downs the player for execution while the murder is pending, unless he is
        /// in the water (plain death).
        /// </summary>
        public static bool ShouldDownForExecution(bool pending, bool attackerReports, bool swimming) =>
            pending && attackerReports && !swimming;

        /// <summary>
        /// The downed player: past the timeout he dies; an executioner on its way is waited for; a free fighter is sent;
        /// no fighter able to come at all (dead, knocked out, none left) → he gets up like after a knockout; able fighters
        /// that are busy or can't reach him → wait (the timeout ends it).
        /// </summary>
        public static ExecutionStep Downed(bool executionerActive, bool candidateFound, bool anyAbleFighter,
            float elapsed, float timeout)
        {
            if (elapsed >= timeout) return ExecutionStep.Die;
            if (executionerActive) return ExecutionStep.Wait;
            if (candidateFound) return ExecutionStep.Assign;
            return anyAbleFighter ? ExecutionStep.Wait : ExecutionStep.Recover;
        }

        public static string RoleName(MurderRole role) =>
            role == MurderRole.Flee ? FLEE : role == MurderRole.Fight ? FIGHT : OUT;

        /// <summary>Saved role name → role; anything unknown → Out (skipped).</summary>
        public static MurderRole ParseRole(string name) =>
            name == FIGHT ? MurderRole.Fight : name == FLEE ? MurderRole.Flee : MurderRole.Out;
    }
}
