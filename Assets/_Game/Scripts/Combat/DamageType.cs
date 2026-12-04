namespace Game.Combat
{
    /// <summary>
    /// How a blow wounds (spec-combat-hit-effects). Shapes the hit effect and picks the victim's defence
    /// (<see cref="DamageDefense"/>, spec-damage-type-defense). Weapons: <c>WeaponArchetypeSO.damageType</c>; fists and creature hitboxes:
    /// <see cref="WeaponHitbox.DamageType"/>; arrows: Pierce.
    /// </summary>
    public enum DamageType { Blunt, Slash, Pierce }
}
