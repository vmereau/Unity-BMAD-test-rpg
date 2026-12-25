using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// Offhand shield (spec-shield-offhand-blocking). Blocking needs one held in hand: a drawn one-handed melee weapon plus
    /// this in <see cref="EquipmentSlot.Offhand"/>. Armor = <see cref="EquipableItemSO.defense"/> per damage type (player Defense, NPC
    /// armor). Stamina and the perfect-block window are player-only (NPCs roll their style's perfectBlockChance).
    /// The visual follows the weapon convention: <c>_Visual</c> root → <c>Drawn</c> (held) / <c>Sheathed</c> (back) → <c>Mesh</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Shield", fileName = "Shield_")]
    public class ShieldSO : EquipableItemSO
    {
        [Header("Block")]
        [Tooltip("Stamina the player spends per hit absorbed by a regular block (also the minimum stamina to raise it).")]
        [Min(0f)] public float blockStaminaCost = 15f;
        [Tooltip("Seconds after raising the block during which a hit counts as a perfect block (player only).")]
        [Min(0f)] public float perfectBlockWindow = 0.25f;

        [Header("Poses")]
        [Tooltip("Category: what the held shield is fixed to and its pose there. Empty = the hand socket, posed by the adjustment alone.")]
        public ShieldArchetypeSO archetype;
        [Tooltip("This shield's own correction on top of the category pose, in the shield's axes: x right, y up, z out of the front face. " +
                 "Not used when a forearm shield ends up in the hand socket (e.g. with the axe).")]
        public WeaponPose heldAdjustment;
        [Tooltip("Pose of the Sheathed child in BackWeaponSocket space.")]
        public WeaponPose backPose;

        /// <summary>The category fixes the held shield to the forearm instead of the hand socket.</summary>
        public bool MountsOnForearm => archetype != null && archetype.mount == ShieldMount.Forearm;

        /// <summary>
        /// Pose of the Drawn child on the mount it got: the category's pose, then this shield's adjustment. A forearm shield
        /// that ended up in the hand socket takes the category's <see cref="ShieldArchetypeSO.handPose"/> as it is.
        /// </summary>
        public WeaponPose HeldPoseOn(ShieldMount mount)
        {
            if (archetype == null) return heldAdjustment;
            return mount == archetype.mount ? WeaponPose.Combine(archetype.heldPose, heldAdjustment) : archetype.handPose;
        }

        public override bool CanEquip() => true;
    }
}
