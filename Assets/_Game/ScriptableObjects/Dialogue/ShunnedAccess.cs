namespace Game.Dialogue
{
    /// <summary>
    /// Whether a topic stays reachable while a faction of its NPC shuns the player (spec-faction-4-shunned-behavior).
    /// Every topic is hidden then unless it is marked.
    /// </summary>
    public enum ShunnedAccess
    {
        /// <summary>Hidden while the NPC shuns the player (default: trade, quest offers, small talk).</summary>
        Hidden = 0,
        /// <summary>Always shown: the story can't go on without it.</summary>
        StoryCritical = 1,
        /// <summary>Shown while <c>StartDialogueNode.shunnedQuest</c> is in progress, unless that quest is the join chain of
        /// a faction that isn't this NPC's.</summary>
        QuestInProgress = 2,
        /// <summary>The fine topic: shown only on the authority NPC of a catalog faction that earned-shuns the player (a
        /// fine is owed), shunned or not; hidden otherwise (spec-faction-5).</summary>
        FineTopic = 3,
    }
}
