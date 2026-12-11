namespace Game.Factions
{
    /// <summary>
    /// The player's named standing with one faction (faction-rules.md → Standings). No number behind it.
    /// Member carries a rank, read from the membership (<see cref="PlayerFactionState.GetRankTier"/>).
    /// </summary>
    public enum FactionStanding
    {
        Hostile,
        Shunned,
        Neutral,
        Friendly,
        Member,
        FormerMember
    }
}
