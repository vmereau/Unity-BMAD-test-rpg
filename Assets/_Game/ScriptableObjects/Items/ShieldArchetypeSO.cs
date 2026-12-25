using UnityEngine;

namespace Game.Inventory
{
    /// <summary>What a held shield is fixed to, on the arm opposite the weapon.</summary>
    public enum ShieldMount
    {
        /// <summary>The hand socket: the shield turns with the wrist.</summary>
        Hand = 0,
        /// <summary>The forearm bone: the shield lies along the forearm, the wrist does not move it.</summary>
        Forearm = 1,
    }

    /// <summary>
    /// Shield category (spec-shield-grip-categories): how a kind of shield is worn on the arm. <c>Strapped</c> = the forearm
    /// lies in a pad and straps, <c>CentreGrip</c> = one handle behind the boss. Every shield of a category shares its pose;
    /// a shield's own shape goes into <see cref="ShieldSO.heldAdjustment"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Shield Archetype", fileName = "ShieldArchetype_")]
    public class ShieldArchetypeSO : ScriptableObject
    {
        [Tooltip("What the held shield is fixed to.")]
        public ShieldMount mount = ShieldMount.Forearm;
        [Tooltip("Pose of the shield's grip on the mount (Drawn frame: front +Z, up +Y). Forearm: bone space, +Y runs from the elbow to the hand.")]
        public WeaponPose heldPose;
        [Tooltip("Forearm mount only: pose in the hand socket, used instead with a weapon whose stance the forearm pose is not " +
                 "fitted for (no Full Body Combat Locomotion, e.g. the axe) or on a rig without a forearm bone.")]
        public WeaponPose handPose;
    }
}
