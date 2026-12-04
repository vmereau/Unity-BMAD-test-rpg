using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Defence against each <see cref="DamageType"/> (spec-damage-type-defense): worn items
    /// (<c>EquipableItemSO.defense</c>, summed into <c>PlayerStats.Defense</c>), creature armour (<c>Entity.Defense</c>) and
    /// an NPC's shield. A hit is mitigated by the value for its type through <see cref="DamageMath.Mitigate"/>.
    /// Covered by <c>DamageDefenseTests</c>.
    /// </summary>
    [Serializable]
    public struct DamageDefense : IEquatable<DamageDefense>
    {
        [Tooltip("Flat defence against Slash blows (swords, axes, two-handers).")]
        [Min(0)] public int slash;
        [Tooltip("Flat defence against Blunt blows (fists, and creature hitboxes left at the Blunt default).")]
        [Min(0)] public int blunt;
        [Tooltip("Flat defence against Pierce blows (arrows, the spider bite).")]
        [Min(0)] public int pierce;

        public DamageDefense(int slash, int blunt, int pierce)
        {
            this.slash = slash;
            this.blunt = blunt;
            this.pierce = pierce;
        }

        /// <summary>The same value against every damage type.</summary>
        public static DamageDefense Uniform(int value) => new(value, value, value);

        /// <summary>Defence against <paramref name="type"/>; a type this struct doesn't know yet meets the lowest value.</summary>
        public int Get(DamageType type) => type switch
        {
            DamageType.Slash => slash,
            DamageType.Blunt => blunt,
            DamageType.Pierce => pierce,
            _ => Lowest,
        };

        /// <summary>The weakest of the three: what a blow of unknown type is mitigated by.</summary>
        public int Lowest => Mathf.Min(slash, Mathf.Min(blunt, pierce));

        public bool IsZero => slash == 0 && blunt == 0 && pierce == 0;

        public static DamageDefense operator +(DamageDefense a, DamageDefense b) =>
            new(a.slash + b.slash, a.blunt + b.blunt, a.pierce + b.pierce);

        public bool Equals(DamageDefense other) => slash == other.slash && blunt == other.blunt && pierce == other.pierce;
        public override bool Equals(object obj) => obj is DamageDefense other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(slash, blunt, pierce);
        public static bool operator ==(DamageDefense a, DamageDefense b) => a.Equals(b);
        public static bool operator !=(DamageDefense a, DamageDefense b) => !a.Equals(b);

        public override string ToString() => $"S{slash} B{blunt} P{pierce}";
    }
}
