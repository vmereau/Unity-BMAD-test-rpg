namespace Game.Combat
{
    /// <summary>
    /// How a blow wounds (spec-combat-hit-effects). Today it only shapes the hit effect; armour / damage maths will
    /// read it later. Weapons: <c>WeaponArchetypeSO.damageType</c>; fists and creature hitboxes:
    /// <see cref="WeaponHitbox.DamageType"/>; arrows: Pierce.
    /// </summary>
    public enum DamageType { Blunt, Slash, Pierce }
}
