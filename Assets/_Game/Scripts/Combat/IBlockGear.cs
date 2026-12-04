namespace Game.Combat
{
    /// <summary>
    /// A body that may block with metal: a block or parry shows sparks when it holds a melee weapon or a shield,
    /// a dull thud otherwise. On the same GO as its <see cref="IDamageable"/> (PlayerCombat, NpcArmament).
    /// </summary>
    public interface IBlockGear
    {
        bool HasBlockGear { get; }
    }
}
