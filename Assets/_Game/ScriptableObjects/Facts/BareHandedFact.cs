using Game.AI;
using Game.Inventory;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact (spec-arena-fights-4-one-fight): true while the player wears nothing in the Armor or Helmet slot
    /// (work clothes count) and has nothing in the Weapon or Offhand slot (a bow, a shield or a torch counts, drawn or
    /// not). Rings and the necklace don't count. The arena's "fists only" gate. False without a player or an
    /// <see cref="EquipmentSystem"/> on him. NOT stored and raises no change event (pull-only, like
    /// <see cref="HourWindowFact"/>): read it from memory / choice conditions, never from quest progress parts or
    /// event-driven scene readers (Quest Explorer V27). Prefix intentionally not set.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Bare Handed Fact", fileName = "BareHandedFact_")]
    public class BareHandedFact : Fact
    {
        /// <summary>Reads the player's live equipment now.</summary>
        public bool IsTrueNow()
        {
            FactionMember player = TargetRegistry.Player;
            if (player == null || player.Transform == null) return false;
            if (!player.Transform.TryGetComponent(out EquipmentSystem equipment)) return false;
            BareHandedRules.ReadGear(equipment, out bool armor, out bool weapon, out bool offhand);
            return BareHandedRules.IsTrue(armor, weapon || offhand);
        }

        /// <summary>For debugging only — not a stored key.</summary>
        public override string ToString() => "Player.BareHanded";
    }

    /// <summary>
    /// Rule of <see cref="BareHandedFact"/>, shared with the arena's forfeit (<c>ArenaMatch</c>). Tested by <c>ArenaRulesTests</c>.
    /// </summary>
    public static class BareHandedRules
    {
        /// <summary>True when the player wears no armor (or helmet) and holds no weapon or offhand item.</summary>
        public static bool IsTrue(bool wearsArmor, bool holdsWeaponOrOffhand) => !wearsArmor && !holdsWeaponOrOffhand;

        /// <summary>What counts: Armor or Helmet (work clothes too), Weapon, Offhand (bow, shield, torch). Rings and necklace don't.</summary>
        public static void ReadGear(EquipmentSystem equipment, out bool armor, out bool weapon, out bool offhand)
        {
            armor = equipment.GetEquipped(EquipmentSlot.Armor) != null || equipment.GetEquipped(EquipmentSlot.Helmet) != null;
            weapon = equipment.GetEquipped(EquipmentSlot.Weapon) != null;
            offhand = equipment.GetEquipped(EquipmentSlot.Offhand) != null;
        }
    }
}
