using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.Animations
{
    /// <summary>
    /// Picks the finger pose of each hand every frame (<see cref="HandPoseRule"/>) from the equipped weapon / shield and the
    /// Animator's combat flag, and writes it through <see cref="HumanoidAnimationBridge.SetHandPoses"/>. Same component on
    /// the Player and on humanoid NPCs. Without <see cref="EquipmentVisuals"/> the entity counts as unarmed.
    /// </summary>
    [RequireComponent(typeof(HumanoidAnimationBridge))]
    public class HandPoseDriver : MonoBehaviour
    {
        private const string TAG = "[Animation]";

        [SerializeField] private HumanoidAnimationBridge _bridge;
        [Tooltip("Optional: the entity's equipment visuals (weapon / shield in hand). Unassigned = unarmed (fists in combat).")]
        [SerializeField] private EquipmentVisuals _equipmentVisuals;

        private const float CARRY_BLEND_TIME = 0.15f; // ≈ the CombatIdle ⇄ BowDrawArrow transition
        private WeaponArchetypeSO _carryArchetype;
        private float _carryWeight;
        private bool _wasWeaponInHand;
        private float _offhandArmWeight;
        private HandPose _heldToolGrip;
        private int _heldToolGripFrame = -10;
        private const float CLIP_FINGERS_BLEND_TIME = 0.2f;
        private int _clipFingersFrame = -10;
        private float _handLayersWeight = 1f;

        private void Awake()
        {
            if (_bridge == null) _bridge = GetComponent<HumanoidAnimationBridge>();
            if (_bridge == null)
            {
                GameLog.Warn(TAG, $"{name}: no HumanoidAnimationBridge — HandPoseDriver disabled");
                enabled = false;
            }
        }

        // A disabled driver (death list) must not leave the flag latched for the drivers' UpperBody weight.
        private void OnDisable()
        {
            if (_bridge != null) _bridge.FullBodyCombatLocomotion = false;
        }

        /// <summary>
        /// A tool held in the right hand outside the equipment (a routine activity's axe or pickaxe,
        /// spec-npc-activities-seats) asks for <paramref name="pose"/>. Polled: ask every frame while held; it lapses one
        /// frame after the last request. Ignored while a weapon is in hand or the body is down.
        /// </summary>
        public void RequestHeldToolGrip(HandPose pose)
        {
            _heldToolGrip = pose;
            _heldToolGripFrame = Time.frameCount;
        }

        /// <summary>
        /// The Base clip poses the fingers itself (they close on a spoon, a mug): the finger layers fade out while asked for,
        /// every frame, and come back one frame after the last request. Ignored with a weapon in hand or the body down.
        /// </summary>
        public void RequestClipFingers() => _clipFingersFrame = Time.frameCount;

        private void Update()
        {
            if (_bridge == null) return;

            bool weaponInHand = false, leftHandWeapon = false, twoHanded = false, shieldInHand = false, hasCarryPose = false,
                fullBodyLocomotion = false;
            OffhandArmPose armPose = OffhandArmPose.None;
            if (_equipmentVisuals != null)
            {
                armPose = _equipmentVisuals.OffhandArmPose;
                weaponInHand = _equipmentVisuals.WeaponInHand && _equipmentVisuals.ActiveWeaponGO != null;
                var archetype = _equipmentVisuals.CurrentArchetype;
                if (archetype != null)
                {
                    leftHandWeapon = archetype.drawnHand == WeaponHand.Left;
                    twoHanded = archetype.twoHandedGrip;
                    hasCarryPose = archetype.hasCarryPose;
                    // Only while the weapon's own override plays: a forced default controller (NPC fists) or a sheathed
                    // weapon keeps the carry pose over the base combat legs.
                    fullBodyLocomotion = archetype.fullBodyCombatLocomotion && weaponInHand
                                         && !_equipmentVisuals.IsForcingDefaultController;
                }
                shieldInHand = _equipmentVisuals.ShieldInHand;
            }

            _bridge.FullBodyCombatLocomotion = fullBodyLocomotion; // read by the drivers' UpperBody weight
            armPose = OffhandArmRule.Effective(armPose, fullBodyLocomotion);
            bool switching = _bridge.IsSwitchingWeapon;
            bool carrySeat = HandPoseRule.CarrySeat(weaponInHand, hasCarryPose, leftHandWeapon && !twoHanded,
                _bridge.IsUpperBodyCombatIdle, _bridge.IsBaseFullBody);
            HandPoseRule.Resolve(_bridge.IsInCombat, weaponInHand, leftHandWeapon, twoHanded, shieldInHand,
                switching, _bridge.IsBaseDown, out HandPose left, out HandPose right, carrySeat);
            bool baseDown = _bridge.IsBaseDown;
            if (!baseDown) left = OffhandArmRule.LeftHand(armPose, left);
            if (!baseDown && !weaponInHand && Time.frameCount - _heldToolGripFrame <= 1) right = _heldToolGrip;
            if (_bridge.IsClimbing && !baseDown) left = right = HandPose.Fist; // round the rungs
            _bridge.SetHandPoses(left, right);
            StepClipFingers(!weaponInHand && !baseDown && Time.frameCount - _clipFingersFrame <= 1);
            _bridge.SetOffhandArmPose(armPose);
            StepOffhandArm(OffhandArmRule.Target(armPose, _bridge.IsBaseFullBody, _bridge.IsUpperBodyAction, baseDown));
            if (hasCarryPose) StepCarrySeat(carrySeat, weaponInHand && !_wasWeaponInHand && !switching);
            else _carryArchetype = null;
            _wasWeaponInHand = weaponInHand;
        }

        // Written only away from full weight: every other NPC leaves the layers alone.
        private void StepClipFingers(bool clipFingers)
        {
            if (!clipFingers && _handLayersWeight >= 1f) return;
            _handLayersWeight = Mathf.MoveTowards(_handLayersWeight, clipFingers ? 0f : 1f, Time.deltaTime / CLIP_FINGERS_BLEND_TIME);
            _bridge.SetHandLayersWeight(_handLayersWeight);
        }

        // LeftArm layer (spec-sword-shield-take-combo): the off-hand arm pose fades in / out over OffhandArmRule.BLEND_TIME.
        private void StepOffhandArm(float target)
        {
            _offhandArmWeight = UpperBodyWeight.Step(_offhandArmWeight, target, Time.deltaTime, OffhandArmRule.BLEND_TIME);
            _bridge.SetOffhandArmWeight(_offhandArmWeight);
        }

        // Bow seat in the hand (spec-bow-idle-compensated-bake): eased toward the carry seat while idling, toward the aiming seat
        // otherwise, over the hand layers' blend time. Another weapon family, or a weapon that appears in the hand without a
        // draw clip (NPCs), starts on its target: nothing hides a slide there. A visual rebuilt for the same family (any
        // gear change refreshes it) keeps easing: EquipmentVisuals.RefreshWeapon keeps the weight too.
        private void StepCarrySeat(bool carrySeat, bool appearedInHand)
        {
            float target = carrySeat ? 1f : 0f;
            var archetype = _equipmentVisuals.CurrentArchetype;
            if (archetype != _carryArchetype || appearedInHand)
            {
                _carryArchetype = archetype;
                _carryWeight = target;
            }
            else
            {
                _carryWeight = Mathf.MoveTowards(_carryWeight, target, Time.deltaTime / CARRY_BLEND_TIME);
            }
            _equipmentVisuals.SetCarryWeight(_carryWeight);
        }
    }
}
