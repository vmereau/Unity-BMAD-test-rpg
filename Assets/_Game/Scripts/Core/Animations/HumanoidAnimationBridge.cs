using UnityEngine;

namespace Game.Animations
{
    /// <summary>
    /// Maps code-level commands to the specific parameters of the Humanoid_Template animator controller.
    /// Used by both Players and complex NPCs.
    /// </summary>
    public class HumanoidAnimationBridge : MonoBehaviour
    {
        private const float DAMP_TIME = 0.1f;

        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsRisingHash = Animator.StringToHash("IsRising");
        private static readonly int VelocityXHash = Animator.StringToHash("VelocityX");
        private static readonly int VelocityZHash = Animator.StringToHash("VelocityZ");
        private static readonly int IsBlockingHash = Animator.StringToHash("IsBlocking");
        private static readonly int ShieldInHandHash = Animator.StringToHash("ShieldInHand");
        private static readonly int IsDodgingHash = Animator.StringToHash("IsDodging");
        private static readonly int IsDodgingBackwardsHash = Animator.StringToHash("IsDodgingBackwards");
        private static readonly int IsInCombatHash = Animator.StringToHash("IsInCombat");
        /// <summary>Float 0..1: Base <c>LockOn Locomotion</c> blend from the free tree (0) to the combat tree (1).</summary>
        public const string COMBAT_LOCOMOTION_PARAM = "CombatLocomotion";
        private static readonly int CombatLocomotionHash = Animator.StringToHash(COMBAT_LOCOMOTION_PARAM);
        private static readonly int GetHitHash = Animator.StringToHash("GetHit");
        private static readonly int DeathHash = Animator.StringToHash("Death");
        private static readonly int StaggerHash = Animator.StringToHash("Stagger");
        private static readonly int StaggerIndexHash = Animator.StringToHash("StaggerIndex");
        private static readonly int KnockDownHash = Animator.StringToHash("KnockDown");
        private static readonly int IsUnconsciousHash = Animator.StringToHash("IsUnconscious");
        private static readonly int PickUpHash = Animator.StringToHash("PickUp");
        private static readonly int Attack1Hash = Animator.StringToHash("Attack_1");
        private static readonly int Attack2Hash = Animator.StringToHash("Attack_2");
        private static readonly int Attack3Hash = Animator.StringToHash("Attack_3");
        private static readonly int Attack4Hash = Animator.StringToHash("Attack_4");
        /// <summary>Speed multiplier of <c>Attack_1..4_State</c> (spec-arena-fights-2-fistfighting), default 1.</summary>
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
        private static readonly int IsSneakingHash = Animator.StringToHash("IsSneaking");
        private static readonly int SneakToSprintHash = Animator.StringToHash("SneakToSprint");
        private static readonly int DrawWeaponHash = Animator.StringToHash("DrawWeapon");
        private static readonly int SheatheWeaponHash = Animator.StringToHash("SheatheWeapon");
        /// <summary>Base leg step under a standing draw / sheathe (spec-sword-drawn-animation-polish).</summary>
        public const string DRAW_STEP_PARAM = "DrawStep";
        public const string SHEATHE_STEP_PARAM = "SheatheStep";
        private static readonly int DrawStepHash = Animator.StringToHash(DRAW_STEP_PARAM);
        private static readonly int SheatheStepHash = Animator.StringToHash(SHEATHE_STEP_PARAM);
        private static readonly int WeaponSwitchSpeedHash = Animator.StringToHash("WeaponSwitchSpeed");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int BowFireHash = Animator.StringToHash("BowFire");
        private static readonly int IsSwimmingHash = Animator.StringToHash("IsSwimming");
        private static readonly int IsExecutingHash = Animator.StringToHash("IsExecuting");
        private static readonly int IsDrinkingHash = Animator.StringToHash("IsDrinking");
        private static readonly int IsSleepingHash = Animator.StringToHash("IsSleeping");
        private static readonly int AttackCancelHash = Animator.StringToHash("AttackCancel");
        /// <summary><c>Kick</c> trigger → Base <c>Kick_State</c> (spec-arena-fights-1-kick), player and NPCs.</summary>
        public static readonly int KickHash = Animator.StringToHash("Kick");
        private static readonly int LeftHandPoseHash = Animator.StringToHash("LeftHandPose");
        private static readonly int RightHandPoseHash = Animator.StringToHash("RightHandPose");
        private static readonly int OffhandArmPoseHash = Animator.StringToHash(OffhandArmRule.POSE_PARAM);
        private static readonly int DrawStateHash = Animator.StringToHash("Draw_State");
        private static readonly int SheatheStateHash = Animator.StringToHash("Sheathe_State");
        private static readonly int CombatIdleStateHash = Animator.StringToHash("CombatIdle");
        private static readonly int KnockedDownStateHash = Animator.StringToHash("KnockedDown");
        private static readonly int UnconsciousStateHash = Animator.StringToHash("Unconscious");
        private static readonly int DeathStateHash = Animator.StringToHash("Death");
        private static readonly int DeadStateHash = Animator.StringToHash("Dead");
        private static readonly int GettingUpStateHash = Animator.StringToHash("GettingUp");

        /// <summary>Ladder climb (spec-climbable-ladders-arrival-towers): held bool, two Base states and their motion times.</summary>
        public const string IS_CLIMBING_PARAM = "IsClimbing", CLIMB_PHASE_PARAM = "ClimbPhase", CLIMB_TOP_PARAM = "ClimbTop";
        public const string CLIMB_LADDER_STATE = "Climb_Ladder", CLIMB_TOP_STATE = "Climb_Top";
        private static readonly int IsClimbingHash = Animator.StringToHash(IS_CLIMBING_PARAM);
        private static readonly int ClimbPhaseHash = Animator.StringToHash(CLIMB_PHASE_PARAM);
        private static readonly int ClimbTopHash = Animator.StringToHash(CLIMB_TOP_PARAM);
        private static readonly int ClimbLadderStateHash = Animator.StringToHash(CLIMB_LADDER_STATE);
        private static readonly int ClimbTopStateHash = Animator.StringToHash(CLIMB_TOP_STATE);
        private bool _isClimbing;

        /// <summary>Float 0..1: how much of a turn clip plays over its copy that steps on the spot (spec-dialogue-turn-in-place).</summary>
        public const string TURN_AMOUNT_PARAM = "TurnAmount";
        /// <summary>Float: playback speed of the turn states.</summary>
        public const string TURN_SPEED_PARAM = "TurnSpeed";
        private static readonly int TurnAmountHash = Animator.StringToHash(TURN_AMOUNT_PARAM);
        private static readonly int TurnSpeedHash = Animator.StringToHash(TURN_SPEED_PARAM);

        private const string UPPER_BODY_LAYER = "UpperBody";
        private const string LEFT_HAND_LAYER = "LeftHand", RIGHT_HAND_LAYER = "RightHand"; // HandPoseBuilder's
        private static readonly int LockOnLocomotionHash = Animator.StringToHash("LockOn Locomotion");

        /// <summary>
        /// Bool held while an <c>Activity_</c> state should play (spec-npc-activities-seats): every activity state exits to
        /// <c>LockOn Locomotion</c> when it goes false. Written by <see cref="PlayActivity"/> / <see cref="StopActivity"/>.
        /// </summary>
        public const string IN_ACTIVITY_PARAM = "InActivity";
        private static readonly int InActivityHash = Animator.StringToHash(IN_ACTIVITY_PARAM);
        private RuntimeAnimatorController _activityParamCheckedFor;
        private bool _hasActivityParam;
        private int _activityStateHash; // the activity state last asked for (0 = none)
        private int _releasedActivityHash; // the one last let go: Base may still play it when the next is asked in the same frame

        [SerializeField] private Animator _animator;

        private RuntimeAnimatorController _handParamsCheckedFor; // controller the hand-pose params were looked up on
        private bool _hasHandParams;
        private RuntimeAnimatorController _armParamCheckedFor; // same check for the off-hand arm pose int
        private bool _hasArmParam;
        private Game.Inventory.OffhandArmPose _lastArmPose; // last pose asked for: rewritten after a controller swap
        private static readonly int TorchHoldStateHash = Animator.StringToHash("TorchHold");
        private static readonly int ShieldLowReadyStateHash = Animator.StringToHash("ShieldLowReady");
        private static readonly int DrawStepStateHash = Animator.StringToHash("DrawStep_State");
        private static readonly int SheatheStepStateHash = Animator.StringToHash("SheatheStep_State");
        private const float STEP_VELOCITY_LIMIT = 0.05f; // the step states' own move exits

        private int _upperBodyLayer = -1; // cached once found; looked up again while missing (controller assigned late)
        private int _offhandArmLayer = -1; // same caching as _upperBodyLayer
        private int _leftHandLayer = -1, _rightHandLayer = -1; // same

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
        }

        /// <summary>
        /// The Animator this bridge writes to — drivers use it for lifecycle work (ragdoll, root-motion guard) so they
        /// act on the same Animator. Resolves lazily: a driver's Awake may run before this bridge's.
        /// </summary>
        public Animator Animator
        {
            get
            {
                if (_animator == null) _animator = GetComponentInChildren<Animator>();
                return _animator;
            }
        }

        private bool IsAnimatorLive => _animator != null && _animator.isActiveAndEnabled && _animator.runtimeAnimatorController != null;

        private int UpperBodyLayer
        {
            get
            {
                if (_upperBodyLayer < 0 && IsAnimatorLive) _upperBodyLayer = _animator.GetLayerIndex(UPPER_BODY_LAYER);
                return _upperBodyLayer;
            }
        }

        // The state a layer is heading into: the next state during a transition, else the current one.
        private bool DestinationHasTag(int layer, string tag) => _animator.IsInTransition(layer)
            ? _animator.GetNextAnimatorStateInfo(layer).IsTag(tag)
            : _animator.GetCurrentAnimatorStateInfo(layer).IsTag(tag);

        /// <summary>True while the Base Layer is in (or heading into) an attack or another full-body state (tags in <see cref="UpperBodyWeight"/>).</summary>
        public bool IsBaseFullBody => IsAnimatorLive
            && (DestinationHasTag(0, UpperBodyWeight.ATTACK_TAG) || DestinationHasTag(0, UpperBodyWeight.FULL_BODY_TAG));

        private int OffhandArmLayer
        {
            get
            {
                if (_offhandArmLayer < 0 && IsAnimatorLive) _offhandArmLayer = _animator.GetLayerIndex(OffhandArmRule.LAYER);
                return _offhandArmLayer;
            }
        }

        /// <summary>Weight of the <c>LeftArm</c> layer (off-hand arm pose, stepped by <c>HandPoseDriver</c>). No-op without the layer.</summary>
        public void SetOffhandArmWeight(float weight)
        {
            if (!IsAnimatorLive || OffhandArmLayer < 0) return;
            _animator.SetLayerWeight(OffhandArmLayer, weight);
        }

        /// <summary>Weight of both finger layers: 0 lets the fingers of the Base clip through. No-op without the layers.</summary>
        public void SetHandLayersWeight(float weight)
        {
            if (!IsAnimatorLive) return;
            if (_leftHandLayer < 0) _leftHandLayer = _animator.GetLayerIndex(LEFT_HAND_LAYER);
            if (_rightHandLayer < 0) _rightHandLayer = _animator.GetLayerIndex(RIGHT_HAND_LAYER);
            if (_leftHandLayer >= 0) _animator.SetLayerWeight(_leftHandLayer, weight);
            if (_rightHandLayer >= 0) _animator.SetLayerWeight(_rightHandLayer, weight);
        }

        /// <summary>
        /// State of the <c>LeftArm</c> layer (<see cref="OffhandArmRule.POSE_PARAM"/>), written on change. <c>None</c> keeps
        /// the last pose, so the layer holds it while its weight fades out. A change made while the layer is hidden (weight
        /// 0) or after a controller swap (the int and the layer go back to their defaults) jumps to the state instead of
        /// blending through the default one. No-op without the parameter.
        /// </summary>
        public void SetOffhandArmPose(Game.Inventory.OffhandArmPose pose)
        {
            if (pose == Game.Inventory.OffhandArmPose.None) pose = _lastArmPose;
            if (pose == Game.Inventory.OffhandArmPose.None || !IsAnimatorLive) return;
            _lastArmPose = pose;
            var controller = _animator.runtimeAnimatorController;
            bool swapped = controller != _armParamCheckedFor;
            if (swapped)
            {
                _armParamCheckedFor = controller;
                _hasArmParam = HasIntParam(OffhandArmPoseHash);
            }
            if (!_hasArmParam || _animator.GetInteger(OffhandArmPoseHash) == (int)pose) return;
            _animator.SetInteger(OffhandArmPoseHash, (int)pose);
            int layer = OffhandArmLayer;
            if (layer < 0 || !(swapped || _animator.GetLayerWeight(layer) < 0.01f)) return;
            int state = pose == Game.Inventory.OffhandArmPose.ShieldLowReady ? ShieldLowReadyStateHash : TorchHoldStateHash;
            if (_animator.HasState(layer, state)) _animator.Play(state, layer, 0f);
        }

        /// <summary>True while the UpperBody layer is in (or heading into) block, draw / sheathe or a bow aim state.</summary>
        public bool IsUpperBodyAction => IsAnimatorLive && UpperBodyLayer >= 0
            && DestinationHasTag(UpperBodyLayer, UpperBodyWeight.UPPER_BODY_ACTION_TAG);

        /// <summary>True while the UpperBody layer plays (or heads into) a dialogue gesture; false once it blends out.</summary>
        public bool IsUpperBodyGesture => IsAnimatorLive && UpperBodyLayer >= 0
            && DestinationHasTag(UpperBodyLayer, UpperBodyWeight.GESTURE_TAG);

        /// <summary>Seconds of clip left in the running dialogue gesture; 0 without one.</summary>
        public float GestureTimeLeft
        {
            get
            {
                if (!IsUpperBodyGesture) return 0f;
                AnimatorStateInfo state = _animator.IsInTransition(UpperBodyLayer)
                    ? _animator.GetNextAnimatorStateInfo(UpperBodyLayer)
                    : _animator.GetCurrentAnimatorStateInfo(UpperBodyLayer);
                return Mathf.Max(0f, 1f - state.normalizedTime) * state.length;
            }
        }

        /// <summary>True while the Base Layer blends between two states.</summary>
        public bool IsBaseInTransition => IsAnimatorLive && _animator.IsInTransition(0);

        /// <summary>
        /// Plays a dialogue gesture state (spec-dialogue-talking-gestures) from its start: at once while the layer is hidden
        /// (its weight then fades the gesture in), else crossfaded over what the layer shows. It leaves by itself at the end
        /// of its clip. False without the state (controller not built).
        /// </summary>
        public bool PlayGesture(int stateHash, float crossfadeTime)
        {
            if (!IsAnimatorLive || UpperBodyLayer < 0 || !_animator.HasState(UpperBodyLayer, stateHash)) return false;
            if (_animator.GetLayerWeight(UpperBodyLayer) < 0.01f) _animator.Play(stateHash, UpperBodyLayer, 0f);
            else _animator.CrossFadeInFixedTime(stateHash, crossfadeTime, UpperBodyLayer, 0f);
            return true;
        }

        /// <summary>Sends the UpperBody layer back to locomotion, whose tag drops the layer's weight. Only during a gesture.</summary>
        public void StopGesture(float crossfadeTime)
        {
            if (!IsUpperBodyGesture) return;
            _animator.CrossFadeInFixedTime(LockOnLocomotionHash, crossfadeTime, UpperBodyLayer);
        }

        /// <summary>
        /// Crossfades Base into a turn-in-place state (spec-dialogue-turn-in-place). It leaves by itself at the end of its clip
        /// and for a fight; nothing else enters it. False without the state (controller not built). Call it only once Base is
        /// settled in locomotion: a turn still blending out reads the same parameters.
        /// </summary>
        public bool PlayTurn(int stateHash, float amount, float speed, float crossfadeTime)
        {
            if (!IsAnimatorLive || !_animator.HasState(0, stateHash)) return false;
            _animator.SetFloat(TurnAmountHash, amount);
            _animator.SetFloat(TurnSpeedHash, speed);
            _animator.CrossFadeInFixedTime(stateHash, crossfadeTime, 0, 0f);
            return true;
        }

        /// <summary>
        /// Loops a Base <c>Activity_</c> state (work, sit — spec-npc-activities-seats). Call every frame while it should play:
        /// <c>InActivity</c> is set (a controller swap resets it) and the state is crossfaded in once Base is in locomotion or
        /// in another activity state; a reaction, an attack, sleep or a turn is never cut (it waits for locomotion). False
        /// without the state (controller not built).
        /// </summary>
        public bool PlayActivity(int stateHash, float crossfadeTime)
        {
            if (!IsAnimatorLive || stateHash == 0 || !_animator.HasState(0, stateHash)) return false;
            if (HasActivityParam() && !_animator.GetBool(InActivityHash)) _animator.SetBool(InActivityHash, true);
            int destination = BaseDestinationHash;
            if (destination == stateHash)
            {
                _activityStateHash = stateHash;
                return true;
            }
            bool ownActivity = destination != 0 && (destination == _activityStateHash || destination == _releasedActivityHash);
            if (destination != LockOnLocomotionHash && !ownActivity) return true;
            _animator.CrossFadeInFixedTime(stateHash, crossfadeTime, 0, 0f);
            _activityStateHash = stateHash;
            return true;
        }

        /// <summary>Lets an activity state go: <c>InActivity</c> false, so it blends back to locomotion by its own exit.</summary>
        public void StopActivity()
        {
            if (_activityStateHash != 0) _releasedActivityHash = _activityStateHash;
            _activityStateHash = 0;
            if (!IsAnimatorLive || !HasActivityParam() || !_animator.GetBool(InActivityHash)) return;
            _animator.SetBool(InActivityHash, false);
        }

        /// <summary>True while Base plays (or heads into) the activity state last asked for.</summary>
        public bool IsInActivity => IsAnimatorLive && _activityStateHash != 0 && BaseDestinationHash == _activityStateHash;

        /// <summary>
        /// Ends a code crossfade into or out of the activity at once, before a reaction's trigger (as <see cref="DropTurnBlend"/>):
        /// AnyState can't interrupt a crossfade started from code.
        /// </summary>
        public void DropActivityBlend()
        {
            if (!IsAnimatorLive || !_animator.IsInTransition(0) || _activityStateHash == 0) return;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash != _activityStateHash
                && _animator.GetNextAnimatorStateInfo(0).shortNameHash != _activityStateHash) return;
            _animator.Play(LockOnLocomotionHash, 0);
        }

        /// <summary>
        /// Shows a ladder climb pose (spec-climbable-ladders-arrival-towers): the climb loop or the step onto the deck, both
        /// driven by motion time, so the body moves exactly as far as the code moved it. Call every frame of a climb. Enters
        /// from whatever Base plays: the callers start a climb only when free. False without the states (controller not built).
        /// </summary>
        public bool PlayClimb(Game.World.LadderPose pose)
        {
            if (!IsAnimatorLive || !_animator.HasState(0, ClimbLadderStateHash) || !_animator.HasState(0, ClimbTopStateHash)) return false;
            _isClimbing = true;
            _animator.SetBool(IsClimbingHash, true); // every frame: a controller swap resets it
            _animator.SetFloat(ClimbPhaseHash, pose.LoopTime);
            _animator.SetFloat(ClimbTopHash, pose.TopTime);
            int state = pose.OnTopClip ? ClimbTopStateHash : ClimbLadderStateHash;
            if (BaseDestinationHash != state) _animator.CrossFadeInFixedTime(state, pose.Blend, 0, 0f);
            return true;
        }

        /// <summary>
        /// Ends the climb pose: blends back to locomotion by the states' own exit. <paramref name="cut"/> when a reaction's
        /// trigger follows in the same frame: AnyState can't interrupt a crossfade started from code.
        /// </summary>
        public void StopClimb(bool cut)
        {
            if (!_isClimbing) return;
            _isClimbing = false;
            if (!IsAnimatorLive) return;
            _animator.SetBool(IsClimbingHash, false);
            if (cut && _animator.IsInTransition(0)) _animator.Play(LockOnLocomotionHash, 0);
        }

        /// <summary>A climb pose is being shown: both hands hold the rungs.</summary>
        public bool IsClimbing => _isClimbing;

        private int BaseDestinationHash => _animator.IsInTransition(0)
            ? _animator.GetNextAnimatorStateInfo(0).shortNameHash
            : _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;

        private bool HasActivityParam()
        {
            var controller = _animator.runtimeAnimatorController;
            if (controller != _activityParamCheckedFor)
            {
                _activityParamCheckedFor = controller;
                _hasActivityParam = false;
                foreach (var p in _animator.parameters)
                    if (p.nameHash == InActivityHash && p.type == AnimatorControllerParameterType.Bool) _hasActivityParam = true;
            }
            return _hasActivityParam;
        }

        /// <summary>The Animator answers questions about its states (active, with a controller).</summary>
        public bool IsBaseLive => IsAnimatorLive;

        public bool HasBaseState(int stateHash) => IsAnimatorLive && _animator.HasState(0, stateHash);

        /// <summary>Normalized clip time of a turn state; false once Base is not in it (or leaves it).</summary>
        public bool TryGetTurnTime(int stateHash, out float normalizedTime)
        {
            normalizedTime = 0f;
            if (!IsAnimatorLive || !DestinationIs(0, stateHash, stateHash)) return false;
            normalizedTime = (_animator.IsInTransition(0)
                ? _animator.GetNextAnimatorStateInfo(0)
                : _animator.GetCurrentAnimatorStateInfo(0)).normalizedTime;
            return true;
        }

        /// <summary>
        /// Blends a turn cut short back to locomotion. Only while Base is in (or heading into) it, or it was asked for and the
        /// Animator hasn't evaluated since (<paramref name="notShownYet"/>): its crossfade would still start.
        /// </summary>
        public void StopTurn(int stateHash, float crossfadeTime, bool notShownYet = false)
        {
            if (!IsAnimatorLive || (!notShownYet && !DestinationIs(0, stateHash, stateHash))) return;
            _animator.CrossFadeInFixedTime(LockOnLocomotionHash, crossfadeTime, 0);
        }

        /// <summary>
        /// Ends a blend into or out of a turn at once, before a reaction's trigger: a crossfade started from code can't be
        /// interrupted, so AnyState would wait for its end (measured: the stagger came up to 0.2 s late).
        /// </summary>
        public void DropTurnBlend(int stateHash)
        {
            if (!IsAnimatorLive || !_animator.IsInTransition(0)) return;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash != stateHash
                && _animator.GetNextAnimatorStateInfo(0).shortNameHash != stateHash) return;
            _animator.Play(LockOnLocomotionHash, 0);
        }

        /// <summary>Weight of the masked UpperBody layer (drivers step it with <see cref="UpperBodyWeight"/>). No-op without the layer.</summary>
        public void SetUpperBodyWeight(float weight)
        {
            if (!IsAnimatorLive || UpperBodyLayer < 0) return;
            _animator.SetLayerWeight(UpperBodyLayer, weight);
        }

        public void SetMovement(float x, float z)
        {
            if (_animator == null) return;
            _animator.SetFloat(VelocityXHash, x, DAMP_TIME, Time.deltaTime);
            _animator.SetFloat(VelocityZHash, z, DAMP_TIME, Time.deltaTime);
        }

        public void SetGrounded(bool value) => _animator?.SetBool(IsGroundedHash, value);
        public void SetRising(bool value) => _animator?.SetBool(IsRisingHash, value);
        /// <summary>
        /// Raises / lowers the guard. <paramref name="shieldInHand"/> picks the <c>Block_State</c> clip (float
        /// <c>ShieldInHand</c>: 0 = the weapon's own guard, 1 = the shield guard) and is written only on a raise, so the exit
        /// blend keeps the clip it raised with (spec-one-hand-braced-block).
        /// </summary>
        public void SetBlocking(bool value, bool shieldInHand)
        {
            if (_animator == null) return;
            if (value) _animator.SetFloat(ShieldInHandHash, shieldInHand ? 1f : 0f);
            _animator.SetBool(IsBlockingHash, value);
        }
        public void SetInCombat(bool value) => _animator?.SetBool(IsInCombatHash, value);

        /// <summary>
        /// Base <c>LockOn Locomotion</c> blend toward the combat tree (spec-sword-shield-pack-locomotion). Drivers step it
        /// every frame from their combat flag (<see cref="UpperBodyWeight.Step"/>), so a controller reset is re-pushed.
        /// </summary>
        public void SetCombatLocomotion(float value)
        {
            if (!IsAnimatorLive) return;
            _animator.SetFloat(CombatLocomotionHash, value);
        }

        /// <summary>
        /// The equipped weapon's combat locomotion plays on the whole body (<c>WeaponArchetypeSO.fullBodyCombatLocomotion</c>).
        /// Written every frame by <c>HandPoseDriver</c> (the component that reads the equipment), read by the drivers.
        /// </summary>
        public bool FullBodyCombatLocomotion { get; set; }

        /// <summary>True while the Base Layer is in (or heading into) <c>LockOn Locomotion</c>.</summary>
        public bool IsBaseLocomotion => IsAnimatorLive && DestinationIs(0, LockOnLocomotionHash, LockOnLocomotionHash);

        /// <summary>True while the Base Layer plays (or heads into) a draw / sheathe leg step: locomotion legs for the UpperBody rule.</summary>
        public bool IsBaseWeaponStep => IsAnimatorLive && DestinationIs(0, DrawStepStateHash, SheatheStepStateHash);

        /// <summary>
        /// The leg step can start now: Base settled in <c>LockOn Locomotion</c> (its only entry) and the damped velocity
        /// parameters under the step states' own move exits. Elsewhere the trigger would wait and fire late, or the step
        /// would be left at once.
        /// </summary>
        public bool CanPlayWeaponSwitchStep => IsAnimatorLive && !_animator.IsInTransition(0)
            && _animator.GetCurrentAnimatorStateInfo(0).shortNameHash == LockOnLocomotionHash
            && Mathf.Abs(_animator.GetFloat(VelocityXHash)) < STEP_VELOCITY_LIMIT
            && Mathf.Abs(_animator.GetFloat(VelocityZHash)) < STEP_VELOCITY_LIMIT;

        /// <summary>UpperBody target input: full-body combat locomotion applies only while Base is in locomotion.</summary>
        public bool IsFullBodyCombatLocomotion => FullBodyCombatLocomotion && (IsBaseLocomotion || IsBaseWeaponStep);

        /// <summary>The Animator's <c>IsInCombat</c> (false without a live Animator).</summary>
        public bool IsInCombat => IsAnimatorLive && _animator.GetBool(IsInCombatHash);

        /// <summary>
        /// Finger poses of the <c>LeftHand</c> / <c>RightHand</c> layers (<see cref="HandPose"/>, spec-hand-pose-layer). Written
        /// only on change (a controller swap resets the ints to 0 = Relaxed, so the Animator's value is compared, not a cache).
        /// Silent no-op on a controller without the params (looked up once per controller).
        /// </summary>
        public void SetHandPoses(HandPose left, HandPose right)
        {
            if (!IsAnimatorLive) return;
            var controller = _animator.runtimeAnimatorController;
            if (controller != _handParamsCheckedFor)
            {
                _handParamsCheckedFor = controller;
                _hasHandParams = HasIntParam(LeftHandPoseHash) && HasIntParam(RightHandPoseHash);
            }
            if (!_hasHandParams) return;
            if (_animator.GetInteger(LeftHandPoseHash) != (int)left) _animator.SetInteger(LeftHandPoseHash, (int)left);
            if (_animator.GetInteger(RightHandPoseHash) != (int)right) _animator.SetInteger(RightHandPoseHash, (int)right);
        }

        private bool HasIntParam(int hash)
        {
            foreach (var p in _animator.parameters)
                if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Int) return true;
            return false;
        }

        // The state a layer is heading into (next during a transition, else current) is one of the given states.
        private bool DestinationIs(int layer, int a, int b)
        {
            int hash = _animator.IsInTransition(layer)
                ? _animator.GetNextAnimatorStateInfo(layer).shortNameHash
                : _animator.GetCurrentAnimatorStateInfo(layer).shortNameHash;
            return hash == a || hash == b;
        }

        /// <summary>True while the UpperBody layer plays (or heads into) the draw / sheathe clip.</summary>
        public bool IsSwitchingWeapon => IsAnimatorLive && UpperBodyLayer >= 0
            && DestinationIs(UpperBodyLayer, DrawStateHash, SheatheStateHash);

        /// <summary>True while the UpperBody layer plays (or heads into) <c>CombatIdle</c>, the weapon's carry pose.</summary>
        public bool IsUpperBodyCombatIdle => IsAnimatorLive && UpperBodyLayer >= 0
            && DestinationIs(UpperBodyLayer, CombatIdleStateHash, CombatIdleStateHash);

        /// <summary>True while the Base Layer is in (or heading into) a knockdown, unconscious, death or get-up state.</summary>
        public bool IsBaseDown => IsAnimatorLive
            && (DestinationIs(0, KnockedDownStateHash, UnconsciousStateHash) || DestinationIs(0, DeathStateHash, DeadStateHash)
                || DestinationIs(0, GettingUpStateHash, GettingUpStateHash));

        public void SetSwimming(bool value) => _animator?.SetBool(IsSwimmingHash, value);

        /// <summary>Execute stomp (player only, spec-execute-unconscious-npc): true enters <c>Execute</c>, false blends out.</summary>
        public void SetExecuting(bool value) => _animator?.SetBool(IsExecutingHash, value);
        /// <summary>Potion drink (UpperBody <c>Drink_State</c>, spec-potion-drink-animation). Re-push every frame.</summary>
        public void SetDrinking(bool value) => _animator?.SetBool(IsDrinkingHash, value);

        /// <summary>
        /// Attack recovery cancel (player only, spec-attack-recovery-cancel): true lets an attack state leave early —
        /// to <c>Attack_1_State</c> with <c>Attack_1</c>, else to <c>LockOn Locomotion</c>. NPCs never set it.
        /// </summary>
        public void SetAttackCancel(bool value) => _animator?.SetBool(AttackCancelHash, value);

        /// <summary>
        /// Speed of the attack states (<c>AttackSpeed</c> float, the states' speed parameter; spec-arena-fights-2-fistfighting).
        /// Player: unarmed punches. NPCs: the wind-up of a combo finisher (EntityMeleeAttacker), else 1. Never <c>Animator.speed</c> (owned by <c>HitStopBody</c>).
        /// </summary>
        public void SetAttackSpeed(float value) => _animator?.SetFloat(AttackSpeedHash, value);

        /// <summary>True while the Base Layer blends from an attack state to a non-attack state (exit time, cancel).</summary>
        public bool IsBaseLeavingAttack => IsAnimatorLive && _animator.IsInTransition(0)
            && _animator.GetCurrentAnimatorStateInfo(0).IsTag(UpperBodyWeight.ATTACK_TAG)
            && !_animator.GetNextAnimatorStateInfo(0).IsTag(UpperBodyWeight.ATTACK_TAG);

        /// <summary>
        /// Sets the IsSneaking bool. Entering sneak also clears a pending SneakToSprint trigger so a stale one
        /// can't fire on the next sneak exit.
        /// </summary>
        public void SetSneaking(bool value)
        {
            if (_animator == null) return;
            _animator.SetBool(IsSneakingHash, value);
            if (value) _animator.ResetTrigger(SneakToSprintHash);
        }

        /// <summary>Fires SneakToSprint (sneak → sprint transition clip). Call after <see cref="SetSneaking"/>(false).</summary>
        public void TriggerSneakToSprint() => _animator?.SetTrigger(SneakToSprintHash);

        public void PlayAttack(int triggerHash)
        {
            if (_animator != null && triggerHash != 0) _animator.SetTrigger(triggerHash);
        }

        /// <summary>Trigger hash for combo step 1..4 (<c>Attack_1/2/3/4</c>); 0 for any other step.</summary>
        public int AttackTriggerHash(int step)
        {
            switch (step)
            {
                case 1: return Attack1Hash;
                case 2: return Attack2Hash;
                case 3: return Attack3Hash;
                case 4: return Attack4Hash;
                default: return 0;
            }
        }

        /// <summary>Clears pending Attack_1/2/3/4 and Kick triggers so a stale one can't auto-chain the next attack.</summary>
        public void ResetAttackTriggers()
        {
            if (_animator == null) return;
            _animator.ResetTrigger(Attack1Hash);
            _animator.ResetTrigger(Attack2Hash);
            _animator.ResetTrigger(Attack3Hash);
            _animator.ResetTrigger(Attack4Hash);
            _animator.ResetTrigger(KickHash);
        }

        /// <summary>Plays the draw (true) or sheathe (false) clip at <paramref name="speed"/> (WeaponSwitchSpeed).</summary>
        public void PlayWeaponSwitch(bool draw, float speed)
        {
            if (_animator == null) return;
            _animator.SetFloat(WeaponSwitchSpeedHash, speed);
            _animator.ResetTrigger(draw ? SheatheWeaponHash : DrawWeaponHash);
            _animator.SetTrigger(draw ? DrawWeaponHash : SheatheWeaponHash);
        }

        /// <summary>
        /// Fires the Base leg step of a draw (true) or sheathe (false): <c>LockOn Locomotion</c> → <c>DrawStep_State</c> /
        /// <c>SheatheStep_State</c>. Call after <see cref="PlayWeaponSwitch"/> (it sets the speed both use). The caller
        /// decides when a step applies (<c>WeaponSwitchStepRule</c>); skipped unless <see cref="CanPlayWeaponSwitchStep"/>;
        /// cleared by <see cref="ResetWeaponSwitchTriggers"/>.
        /// </summary>
        public void PlayWeaponSwitchStep(bool draw)
        {
            if (_animator == null || !CanPlayWeaponSwitchStep) return;
            _animator.ResetTrigger(draw ? SheatheStepHash : DrawStepHash);
            _animator.SetTrigger(draw ? DrawStepHash : SheatheStepHash);
        }

        /// <summary>Clears pending DrawWeapon / SheatheWeapon (and leg step) triggers so a stale one can't replay the clip.</summary>
        public void ResetWeaponSwitchTriggers()
        {
            if (_animator == null) return;
            _animator.ResetTrigger(DrawWeaponHash);
            _animator.ResetTrigger(SheatheWeaponHash);
            _animator.ResetTrigger(DrawStepHash);
            _animator.ResetTrigger(SheatheStepHash);
        }

        /// <summary>Sets the IsAiming bool (bow aim: UpperBody layer CombatIdle ⇄ BowDrawArrow / BowAim / BowFire).</summary>
        public void SetAiming(bool value)
        {
            if (_animator != null) _animator.SetBool(IsAimingHash, value);
        }

        /// <summary>Fires BowFire (BowAim_State → BowFire_State → BowDrawArrow_State).</summary>
        public void PlayBowFire()
        {
            if (_animator != null) _animator.SetTrigger(BowFireHash);
        }

        /// <summary>Clears a pending BowFire trigger so a stale one can't fire on the next aim.</summary>
        public void ResetBowFireTrigger()
        {
            if (_animator != null) _animator.ResetTrigger(BowFireHash);
        }

        public void PlayDodge(bool isBackwardRoll = false)
        {
            if (_animator != null)
                _animator.SetTrigger(isBackwardRoll ? IsDodgingBackwardsHash : IsDodgingHash);
        }

        /// <summary>
        /// Plain hit reaction (GetHit has no clip yet; Base reaches it from LockOn Locomotion only). Set only while Base
        /// sits in LockOn Locomotion: anywhere else (attack, sneak, dodge…) the trigger would stay latched and fire later.
        /// </summary>
        public void TriggerGetHit()
        {
            if (!IsAnimatorLive || _animator.IsInTransition(0)
                || _animator.GetCurrentAnimatorStateInfo(0).shortNameHash != LockOnLocomotionHash) return;
            _animator.SetTrigger(GetHitHash);
        }

        /// <summary>Plays Death. Clears pending attack triggers — the Base AnyState → Attack_1 would otherwise leave Death.</summary>
        public void TriggerDeath()
        {
            if (_animator == null) return;
            ResetAttackTriggers();
            _animator.SetTrigger(DeathHash);
        }

        /// <summary>
        /// Plays stagger clip <paramref name="index"/> (StaggerIndex 0/1) on the Base Layer. Clears a pending GetHit set by
        /// the same hit (it would otherwise fire right after and cut the stagger) and pending attack triggers.
        /// </summary>
        public void PlayStagger(int index)
        {
            if (_animator == null) return;
            _animator.ResetTrigger(GetHitHash);
            ResetAttackTriggers(); // a latched Attack_1 would cut the reaction through the Base AnyState
            _animator.SetInteger(StaggerIndexHash, index);
            _animator.SetTrigger(StaggerHash);
        }

        /// <summary>Plays knocked down → getting up on the Base Layer. Clears pending GetHit / Stagger / attack triggers.</summary>
        public void PlayKnockDown()
        {
            if (_animator == null) return;
            _animator.ResetTrigger(GetHitHash);
            _animator.ResetTrigger(StaggerHash);
            ResetAttackTriggers(); // a latched Attack_1 would cut the reaction through the Base AnyState
            _animator.SetTrigger(KnockDownHash);
        }

        /// <summary>
        /// Unconscious (spec-unconscious-knockout). <c>true</c>: KnockDown + the bool take AnyState → <c>Unconscious</c>
        /// (the Knocked Down clip, non-looping → holds its last, on-the-ground frame). <c>false</c>: <c>Unconscious →
        /// GettingUp</c> plays, and an unconsumed KnockDown trigger is dropped so it can't replay once standing.
        /// </summary>
        public void SetUnconscious(bool down)
        {
            if (_animator == null) return;
            _animator.SetBool(IsUnconsciousHash, down);
            if (down) PlayKnockDown();
            else _animator.ResetTrigger(KnockDownHash);
        }

        /// <summary>
        /// Asleep (spec-npc-routine-sleep): <c>true</c> takes AnyState → <c>Sleeping</c> (looping, tag FullBody);
        /// <c>false</c> blends back to <c>LockOn Locomotion</c> (no get-up clip).
        /// </summary>
        public void SetSleeping(bool asleep)
        {
            if (_animator == null) return;
            _animator.SetBool(IsSleepingHash, asleep);
        }

        /// <summary>
        /// Plays the Base Layer <c>PickUp</c> state (bend down, take, stand up). Clears pending attack triggers — the Base
        /// AnyState → Attack_1 would cut the clip.
        /// </summary>
        public void PlayPickUp()
        {
            if (_animator == null) return;
            ResetAttackTriggers();
            _animator.SetTrigger(PickUpHash);
        }

        /// <summary>True while the Base Layer is in (or blending into) the <c>PickUp</c> state.</summary>
        public bool IsPickingUp => IsAnimatorLive &&
            (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == PickUpHash ||
             (_animator.IsInTransition(0) && _animator.GetNextAnimatorStateInfo(0).shortNameHash == PickUpHash));

        /// <summary>
        /// Drops an unconsumed <c>PickUp</c> trigger (it would fire on the next locomotion entry) and blends a playing
        /// <c>PickUp</c> back to locomotion (loot cancelled / interrupted).
        /// </summary>
        public void StopPickUp()
        {
            if (_animator == null) return;
            _animator.ResetTrigger(PickUpHash);
            if (IsAnimatorLive && !_animator.IsInTransition(0) &&
                _animator.GetCurrentAnimatorStateInfo(0).shortNameHash == PickUpHash)
                _animator.CrossFade(LockOnLocomotionHash, 0.25f, 0);
        }

        /// <summary>Clears pending Stagger / KnockDown triggers (reaction over before the animator consumed them).</summary>
        public void ResetStanceTriggers()
        {
            if (_animator == null) return;
            _animator.ResetTrigger(StaggerHash);
            _animator.ResetTrigger(KnockDownHash);
        }

        /// <summary>
        /// Returns the Animator to its default state with default parameters (e.g. out of the terminal Death
        /// state after a revive). Callers must re-apply any parameter they still need (e.g. IsInCombat).
        /// </summary>
        public void ResetToDefaultState()
        {
            if (_animator == null) return;
            _animator.Rebind();
            _animator.Update(0f);
        }
    }
}
