namespace Game.Combat
{
    /// <summary>
    /// What a fighter shows an opponent between swings (spec-arena-fights-3-fighter-ai): a held guard and a heal in
    /// progress. Implemented by <c>PlayerCombat</c>; read by <c>EntityCombatTactics</c> (kick a held guard, press a
    /// healing target). Keeps <c>Game.AI</c> free of player deps, like <see cref="IMeleeThreat"/>. A target without it
    /// never shows either.
    /// </summary>
    public interface ICombatTells
    {
        /// <summary>The guard is raised (blocking).</summary>
        bool IsGuarding { get; }

        /// <summary>A heal is in progress (drinking a potion).</summary>
        bool IsHealing { get; }
    }
}
