namespace Game.Dialogue
{
    /// <summary>
    /// The situations an NPC barks in. Keys a character's own sets (<c>NPCEntity.ResolveBarks</c>). Serialized by value:
    /// append only. Brush-offs have their own field (<c>NPCEntity.BrushOffBarks</c>).
    /// </summary>
    public enum BarkKind
    {
        SneakWarning = 0,
        TheftAlert = 1,
        TheftScold = 2,
        ItemTheftScold = 3,
        PickpocketScold = 4,
        TrespassAlert = 5,
        TrespassScold = 6,
        TrespassFled = 7,
        TrespassPunish = 8,
        TrespassWatch = 9,
        Woken = 10,
        KnockoutTaunt = 11,
        KnockoutThanks = 12,
        KnockoutPoor = 13,
        HostileSight = 14,
        FriendlyAssist = 15,
        FriendlyWarn = 16,
        FriendlyDisappointed = 17,
        MemberDefend = 18,
        MurderAlert = 19,
        MurderFlee = 20,
        MurderExecute = 21,
    }
}
