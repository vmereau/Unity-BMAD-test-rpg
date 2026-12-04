using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// Shared grip / sheath / animation preset for a weapon family. Poses assume a normalized mesh
    /// (grip at origin, blade +Y, edge +Z) — see Prefabs/Items/Weapons/CLAUDE.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Items/Weapons/Weapon Archetype", fileName = "Archetype_")]
    public class WeaponArchetypeSO : ScriptableObject
    {
        [Header("Grip")]
        [Tooltip("Hand socket the drawn weapon is held in (bows: Left).")]
        public WeaponHand drawnHand = WeaponHand.Right;
        [Tooltip("Pose of the Drawn child in the drawn-hand socket space. Assumes a normalized mesh: grip at origin, blade +Y, edge +Z.")]
        public WeaponPose drawnPose;
        [Tooltip("Pose of the Sheathed child in sheath-socket space. Assumes a normalized mesh: grip at origin, blade +Y, edge +Z.")]
        public WeaponPose sheathedPose;
        [Tooltip("Bows: the Drawn child sits at carryPose while idling (combat idle) and blends to drawnPose while aiming, " +
                 "drawing or sheathing (HandPoseDriver → EquipmentVisuals.SetCarryWeight).")]
        public bool hasCarryPose;
        [Tooltip("Pose of the Drawn child in the drawn-hand socket space while idling. Used only with hasCarryPose.")]
        public WeaponPose carryPose;
        [Tooltip("Point of the Drawn child (its local space) that stays in the hand while the seat changes: the handle centre. " +
                 "The blend turns the weapon about it, so the handle doesn't slide through the palm.")]
        public Vector3 carryPivot;

        [Header("Two-hand grip")]
        [Tooltip("Drawn weapon re-aimed every frame along the left-hand → right-hand line (TwoHandGripConstraint). " +
                 "drawnPose then only provides the edge (roll) reference and the fallback pose.")]
        public bool twoHandedGrip;
        [Tooltip("Extra roll around the blade, in degrees, on top of drawnPose's edge direction.")]
        public float gripRoll;
        [Tooltip("Offset along the blade, in metres (+ = towards the tip): where the hands sit on the handle.")]
        public float gripSlide;

        [Header("Sheath")]
        public WeaponSheathSocket sheathSocket = WeaponSheathSocket.Hip;

        [Header("Animation")]
        public AnimatorOverrideController animatorOverrideController;
        [Tooltip("Drawn: the override's combat locomotion (Base LockOn Locomotion, CombatLocomotion 1) plays on the whole " +
                 "body and the UpperBody carry pose stays off outside actions (spec-sword-shield-pack-locomotion).")]
        public bool fullBodyCombatLocomotion;
        [Tooltip("Player forward step per attack state (element 0 = Attack_1). Missing entries use " +
                 "CombatConfigSO.defaultAttackStep; distance 0 = that swing stays in place.")]
        public AttackStep[] attackSteps;

        [Header("Combo")]
        [Min(1)] public int defaultComboSteps = 2;

        [Header("Stamina")]
        [Tooltip("Multiplier on CombatConfigSO.attackStaminaCost for a melee swing with this family (two-handed: 2).")]
        [Min(0.1f)] public float attackStaminaMultiplier = 1f;

        [Header("Stance")]
        [Tooltip("Stance damage per hit dealt by this weapon family (before Strength / finisher).")]
        [Min(0f)] public float stanceDamage = 20f;
        [Tooltip("True = hits can take stance to 0 (knockdown). False = they stop at the stagger threshold.")]
        public bool canKnockDown;

        [Header("Damage type")]
        [Tooltip("How this family wounds (spec-combat-hit-effects): shapes the hit effect today; armour / damage maths later. " +
                 "Set on the weapon's WeaponHitbox when it is bound (PlayerCombat, NpcArmament). Bows: arrows are always Pierce.")]
        public Game.Combat.DamageType damageType = Game.Combat.DamageType.Slash;

        [Header("Audio")]
        [Tooltip("Swing whoosh played when a melee hit window opens. Empty = silent (bows).")]
        public Game.Audio.SoundCueSO swingSound;
    }
}
