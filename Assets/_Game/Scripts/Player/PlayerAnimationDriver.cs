using Game.Animations;
using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Player-specific driver for the HumanoidAnimationBridge.
    /// Reads CharacterController velocity and PlayerStateManager state to drive the humanoid animation parameters.
    /// PlayerStateManager calls the public combat methods — no other script should call the Animator directly for the player.
    /// </summary>
    [RequireComponent(typeof(HumanoidAnimationBridge))]
    public class PlayerAnimationDriver : MonoBehaviour
    {
        private const string TAG = "[Player]";
        private const float RISING_VELOCITY_THRESHOLD = 0.1f;

        [SerializeField] private PlayerConfigSO _config;

        private HumanoidAnimationBridge _humanoidBridge;

        // Resolved lazily: EquipmentVisuals.OnEnable → PlayerCombat → PlayerStateManager.SetInCombat can reach this driver
        // before its Awake ran (component order on the Player root), which used to throw at play start.
        private HumanoidAnimationBridge Bridge =>
            _humanoidBridge != null ? _humanoidBridge : (_humanoidBridge = GetComponent<HumanoidAnimationBridge>());
        private CharacterController _characterController;
        private PlayerStateManager _stateManager;
        private float _upperBodyWeight;
        private float _combatLocomotion;
        private const float SEAT_BLEND = 0.4f;
        private bool _wasSeated;
        private bool _warnedSeatClip;

        private void Awake()
        {
            _humanoidBridge = GetComponent<HumanoidAnimationBridge>();
            _characterController = GetComponent<CharacterController>();
            _stateManager = GetComponent<PlayerStateManager>();

            if (_characterController == null)
            {
                GameLog.Error(TAG, "CharacterController not found — PlayerAnimationDriver cannot read speed.");
                enabled = false;
                return;
            }
            if (_stateManager == null)
            {
                GameLog.Error(TAG, "PlayerStateManager not found — PlayerAnimationDriver cannot read IsAirborne.");
                enabled = false;
                return;
            }
            if (_config == null)
            {
                GameLog.Error(TAG, "PlayerConfigSO not assigned — PlayerAnimationDriver disabled.");
                enabled = false;
                return;
            }
            if (_config.runSpeed <= 0f)
            {
                GameLog.Error(TAG, "PlayerConfigSO.runSpeed must be > 0 — PlayerAnimationDriver disabled.");
                enabled = false;
                return;
            }
        }

        private void Update()
        {
            // 2D blend tree driven by local-space velocity.
            Vector3 worldHoriz = new Vector3(_characterController.velocity.x, 0f, _characterController.velocity.z);
            Vector3 localVelocity = transform.InverseTransformDirection(worldHoriz);

            float normX = Mathf.Clamp(localVelocity.x / _config.runSpeed, -1f, 1f);
            float normZ = Mathf.Clamp(localVelocity.z / _config.runSpeed, -1f, 1f);

            if (_stateManager.IsSliding) normX = normZ = 0f; // carried down a steep slope: no running legs
            Bridge.SetMovement(normX, normZ);
            Bridge.SetGrounded(!_stateManager.IsAirborne);
            Bridge.SetRising(_characterController.velocity.y > RISING_VELOCITY_THRESHOLD);
            // Every frame: an equip change or a revive resets all Animator parameters. Off during a stance reaction, or
            // the held bool would retake the Base AnyState right after the reaction's blend and hide the clip.
            Bridge.SetSwimming(_stateManager.IsSwimming && !_stateManager.IsIncapacitated);
            // Re-pushed every frame like IsSwimming: a controller swap / Rebind resets the parameters mid-stomp.
            Bridge.SetExecuting(_stateManager.IsExecuting);
            Bridge.SetDrinking(_stateManager.IsDrinking); // same: a controller swap mid-drink resets IsDrinking
            // Seated (spec-npc-activities-seats): the seat's Activity_ clip, re-sent every frame like the bools above.
            if (_stateManager.IsSeated && _stateManager.SeatedStateHash != 0)
            {
                Bridge.SetMovement(0f, 0f);
                if (!Bridge.PlayActivity(_stateManager.SeatedStateHash, SEAT_BLEND) && !_warnedSeatClip)
                {
                    _warnedSeatClip = true;
                    GameLog.Warn(TAG, "Seat clip missing on the controller — run Tools/Characters/Build Activity Clips");
                }
                _wasSeated = true;
            }
            else if (_wasSeated)
            {
                _wasSeated = false;
                Bridge.StopActivity();
            }

            // On a ladder (PlayerClimbing pushes the pose): the switched-off CharacterController keeps its last velocity.
            if (_stateManager.IsClimbing)
            {
                Bridge.SetMovement(0f, 0f);
                Bridge.SetRising(false);
            }

            // UpperBody layer: combat carry pose / block / aim / draw-sheathe over the legs; 0 while the Base Layer plays an
            // attack, dodge, jump, reaction or death full-body. Read from the Animator's state tags (same rule as NPCs).
            float target = UpperBodyWeight.Target(Bridge.IsBaseFullBody, Bridge.IsUpperBodyAction,
                _stateManager.IsInCombat, Bridge.IsFullBodyCombatLocomotion);
            _upperBodyWeight = UpperBodyWeight.Step(_upperBodyWeight, target, Time.deltaTime, _config.upperBodyBlendTime);
            Bridge.SetUpperBodyWeight(_upperBodyWeight);
            // Base locomotion: free tree ⇄ combat tree (the weapon override's combat stance), same blend time.
            _combatLocomotion = UpperBodyWeight.Step(_combatLocomotion, _stateManager.IsInCombat ? 1f : 0f, Time.deltaTime,
                _config.upperBodyBlendTime);
            Bridge.SetCombatLocomotion(_combatLocomotion);
        }

        public void SetBlocking(bool value, bool shieldInHand) => Bridge.SetBlocking(value, shieldInHand);
        public void PlayAttack(int triggerHash) => Bridge.PlayAttack(triggerHash);
        public void ResetAttackTriggers() => Bridge.ResetAttackTriggers();
        public void SetAttackCancel(bool value) => Bridge.SetAttackCancel(value);
        public void SetAttackSpeed(float value) => Bridge.SetAttackSpeed(value);
        public bool IsBaseLeavingAttack => Bridge.IsBaseLeavingAttack;
        public void PlayDodge(bool isBackwardRoll = false) => Bridge.PlayDodge(isBackwardRoll);
        public void SetInCombat(bool value) => Bridge.SetInCombat(value);
        /// <summary>Draw / sheathe clip, plus the Base leg step when <paramref name="legStep"/> (standing sword switch).</summary>
        public void PlayWeaponSwitch(bool draw, float speed, bool legStep = false)
        {
            Bridge.PlayWeaponSwitch(draw, speed);
            if (legStep) Bridge.PlayWeaponSwitchStep(draw);
        }
        public void ResetWeaponSwitchTriggers() => Bridge.ResetWeaponSwitchTriggers();
        public void SetSneaking(bool value) => Bridge.SetSneaking(value);
        public void SetAiming(bool value) => Bridge.SetAiming(value);
        public void PlayBowFire() => Bridge.PlayBowFire();
        public void ResetBowFireTrigger() => Bridge.ResetBowFireTrigger();

        /// <summary>Leaves sneak through the <c>sneak to sprint</c> clip instead of <c>sneak to stand</c>.</summary>
        public void PlaySneakToSprint()
        {
            Bridge.SetSneaking(false);
            Bridge.TriggerSneakToSprint();
        }
        /// <summary>
        /// A Base <c>Activity_</c> clip played by a component (door push), every frame until <see cref="StopActivity"/>. False
        /// without the state. Seated clips go through <c>PlayerStateManager.SetSeated</c>.
        /// </summary>
        public bool PlayActivity(int stateHash, float blend) => Bridge.PlayActivity(stateHash, blend);
        /// <summary>Lets that clip go. <paramref name="cut"/>: at once, for an action that follows in the same frame.</summary>
        public void StopActivity(bool cut)
        {
            if (cut) Bridge.DropActivityBlend();
            Bridge.StopActivity();
        }
        /// <summary>Ladder climb pose, every frame of a climb (spec-climbable-ladders-arrival-towers).</summary>
        public bool PlayClimb(Game.World.LadderPose pose) => Bridge.PlayClimb(pose);
        /// <summary>Ends the climb pose; <paramref name="cut"/> when a reaction's trigger follows at once.</summary>
        public void StopClimb(bool cut) => Bridge.StopClimb(cut);
        public void PlayDeath() => Bridge.TriggerDeath();
        public void PlayStagger(int variant) => Bridge.PlayStagger(variant);
        public void PlayKnockDown() => Bridge.PlayKnockDown();
        public void ClearStanceReaction() => Bridge.ResetStanceTriggers();
        /// <summary>Knocked out (held knocked down clip) / gets up (getting up clip) — spec-unconscious-knockout.</summary>
        public void SetUnconscious(bool down) => Bridge.SetUnconscious(down);
        /// <summary>Execute stomp on / off (spec-execute-unconscious-npc).</summary>
        public void SetExecuting(bool value) => Bridge.SetExecuting(value);
        /// <summary>Potion drink on / off (spec-potion-drink-animation).</summary>
        public void SetDrinking(bool value) => Bridge.SetDrinking(value);
        public void ResetAfterRevive()
        {
            Bridge.ResetToDefaultState(); // Rebind restores the controller's default weights (UpperBody 0)
            _upperBodyWeight = 0f;
            _combatLocomotion = 0f; // Rebind reset the float: ramp from the free tree, never burst back to the combat one
        }
    }
}
