using Game.Core;
using Game.Dialogue;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Animations
{
    /// <summary>
    /// Concrete <see cref="AIAnimationDriver"/> for humanoid AI entities (NPCs and, later,
    /// humanoid enemies). Reads <c>NavMeshAgent.velocity</c>, normalizes it into local space
    /// against <c>_runSpeed</c>, and forwards <c>VelocityX</c>/<c>VelocityZ</c>/<c>IsGrounded</c>/<c>IsRising</c>
    /// to <see cref="HumanoidAnimationBridge"/>. Owns ragdoll-bone caching + death-component-disable
    /// lifecycle. Attacks play the unarmed combo full-body on the Base Layer:
    /// <c>TriggerAttack</c> resets the attack triggers and sets <c>Attack_1</c>;
    /// <c>TriggerComboStep(2..4)</c> sets <c>Attack_2..Attack_4</c> (step 4, the cross punch, fists only).
    /// </summary>
    [RequireComponent(typeof(HumanoidAnimationBridge))]
    public class HumanoidAIAnimationDriver : AIAnimationDriver
    {
        private const string TAG = "[AI]";
        // Humanoid_Template Base Layer: Attack_1 → Attack_2 → Attack_3 → Attack_4 (the cross punch, fists only: EntityMeleeAttacker
        // caps an armed combo at AttackComboPlan.ARMED_MAX_STEPS).
        private const int MAX_COMBO_STEPS = 4;

        [SerializeField] private HumanoidAnimationBridge _bridge;

        [Tooltip("Velocity at which the humanoid 2D blend tree shows the run clip (normalized = ±1.0). Set to match the entity's NavMeshAgent peak speed. Default 4f matches Entity.EngageSpeed default.")]
        [SerializeField] private float _runSpeed = 4f;

        [Tooltip("Components disabled when the ragdoll activates (EntityBrain, EntityHealth, NavMeshAgent, etc.). NavMeshAgent is a Behaviour (not MonoBehaviour), so the field type is Behaviour[].")]
        [SerializeField] private Behaviour[] _componentsToDisableOnDeath;

        [Tooltip("Transforms (like InteractionCollider or Hitbox) that should follow the ragdoll hips after death instead of staying at the root.")]
        [SerializeField] private Transform[] _transformsToPinToHips;

        [Tooltip("Seconds for a full 0↔1 fade of the UpperBody layer weight (combat carry pose in / out, attack start / end).")]
        [Min(0.01f)] [SerializeField] private float _upperBodyBlendTime = 0.15f;

        [Tooltip("Clips it steps with while it turns on the spot (spec-dialogue-turn-in-place). Assigned by Tools/Characters/Build Turn In Place. None = its root turns while the idle plays.")]
        [SerializeField] private TurnInPlaceSetSO _turnSet;

        private Rigidbody[] _ragdollBodies;
        private bool _ragdollActive;
        private bool _warnedWarningNotImplemented;
        private bool _isInCombat;
        private bool _falling;
        private float _upperBodyWeight;
        private float _combatLocomotion;
        private DialogueGesturePlayer _gestures;
        private TurnInPlacePlayer _turns;
        private float _walkSpeed; // m/s, from the last DriveLocomotion
        private bool _speaking;
        private Vector3 _toPlayer;
        private bool _gestureFade; // the layer's weight still belongs to a gesture (blending in, playing or blending out)
        private bool _crowdClip;   // the running gesture is a crowd clip: the dialogue player leaves it alone
        private bool _lastGestureCrowd; // the last gesture started was a crowd clip: its blend time fades the layer
        private float _crowdBlend = 0.3f;
        private int _crowdClipFrame;    // the animator shows the clip's state only after its next update
        private const float MAX_LINK_STEP_SQ = 0.5f * 0.5f; // m² per frame
        private Vector3 _lastPos;
        private bool _hasLastPos;

        private void Awake()
        {
            if (_bridge == null) _bridge = GetComponent<HumanoidAnimationBridge>();
            if (_bridge == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: No HumanoidAnimationBridge sibling — HumanoidAIAnimationDriver disabled");
                enabled = false;
                return;
            }
            // Before the _runSpeed early return: the bridge keeps animating even when this driver disables itself.
            var animator = _bridge.Animator;
            if (animator != null && animator.applyRootMotion)
            {
                // NPCs attack in place: with root motion on, full-body attack clips move the Animator's own transform
                // (Character child) away from the agent root, and a cut swing leaves the offset for good.
                // Nested models default it on — force it off.
                GameLog.Warn(TAG, $"{gameObject.name}: Animator '{animator.name}' had Apply Root Motion on — forced off (NPC body would drift from its root)");
                animator.applyRootMotion = false;
            }

            if (_runSpeed <= 0f)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: _runSpeed must be > 0 — HumanoidAIAnimationDriver disabled");
                enabled = false;
                return;
            }

            if (animator != null)
            {
                _ragdollBodies = animator.GetComponentsInChildren<Rigidbody>();
                foreach (var rb in _ragdollBodies)
                    rb.isKinematic = true;
            }
        }

        // UpperBody layer: combat carry pose in combat, 0 while an attack / reaction / death plays full-body (UpperBodyWeight).
        private void Update()
        {
            if (_bridge == null || _ragdollActive) return;
            _turns?.Tick(Time.frameCount);
            _gestures ??= new DialogueGesturePlayer(_bridge, transform);
            // A crowd clip (spec-arena-fights-7-crowd) lives until it ends or a dialogue line of this NPC takes the arms.
            if (_crowdClip && ((!_bridge.IsUpperBodyGesture && Time.frameCount > _crowdClipFrame + 1)
                               || (_speaking && DialogueStage.HasLine))) _crowdClip = false;
            if (_speaking && DialogueStage.HasLine) _lastGestureCrowd = false;
            if (!_crowdClip) _gestures.Tick(_speaking, _toPlayer, _isInCombat, Time.deltaTime);
            bool gesture = _bridge.IsUpperBodyGesture, fullBody = _bridge.IsBaseFullBody, action = _bridge.IsUpperBodyAction;
            float target = UpperBodyWeight.Target(fullBody, action, _isInCombat, _bridge.IsFullBodyCombatLocomotion, gesture);
            // A gesture fades slower than the combat poses, unless a reaction or a fight takes the body over.
            _gestureFade = (gesture || (_gestureFade && _upperBodyWeight > 0f)) && !fullBody && !action && !_isInCombat;
            _upperBodyWeight = UpperBodyWeight.Step(_upperBodyWeight, target, Time.deltaTime,
                _gestureFade ? (_lastGestureCrowd ? _crowdBlend : _gestures.BlendTime) : _upperBodyBlendTime);
            _bridge.SetUpperBodyWeight(_upperBodyWeight);
            // Base locomotion: free tree ⇄ combat tree (spec-sword-shield-pack-locomotion), same blend time.
            _combatLocomotion = UpperBodyWeight.Step(_combatLocomotion, _isInCombat ? 1f : 0f, Time.deltaTime, _upperBodyBlendTime);
            _bridge.SetCombatLocomotion(_combatLocomotion);
        }

        public override void DriveLocomotion(NavMeshAgent agent)
        {
            if (_bridge == null || agent == null) return;
            // On an off-mesh link (a door crossing, NpcDoorUser) the agent's velocity is zero while it is moved by hand:
            // use the root's own displacement so it walks instead of sliding.
            Vector3 velocity = agent.velocity;
            Vector3 pos = transform.position;
            // A jump longer than a link step (a warp, frames without a call) is not walking: ignore that frame.
            if (agent.isOnOffMeshLink && _hasLastPos && Time.deltaTime > 0f && (pos - _lastPos).sqrMagnitude < MAX_LINK_STEP_SQ)
                velocity = (pos - _lastPos) / Time.deltaTime;
            _lastPos = pos;
            _hasLastPos = true;
            Vector3 worldHoriz = new Vector3(velocity.x, 0f, velocity.z);
            _walkSpeed = worldHoriz.magnitude;
            Vector3 localVelocity = transform.InverseTransformDirection(worldHoriz);
            float normX = Mathf.Clamp(localVelocity.x / _runSpeed, -1f, 1f);
            float normZ = Mathf.Clamp(localVelocity.z / _runSpeed, -1f, 1f);
            if (_bridge.IsClimbing) normX = normZ = 0f; // the small step on / off the rungs is the climb clip's, not a walk
            _bridge.SetMovement(normX, normZ);
            _bridge.SetGrounded(!_falling);
            _bridge.SetRising(false);
        }

        public override bool PlayCrowdClip(int stateHash, float blendTime)
        {
            if (_bridge == null || _ragdollActive || _isInCombat || _speaking) return false;
            if (_bridge.IsBaseFullBody || _bridge.IsUpperBodyAction) return false;
            if (!_bridge.PlayGesture(stateHash, blendTime)) return false;
            _crowdClip = true;
            _crowdClipFrame = Time.frameCount;
            _lastGestureCrowd = true;
            _crowdBlend = Mathf.Max(0.01f, blendTime);
            return true;
        }

        public override void SetSpeaking(bool speaking, Vector3 toPlayer)
        {
            _speaking = speaking;
            _toPlayer = toPlayer;
        }

        public override bool TryTurnInPlace(float angle, bool tracking, out float yaw)
        {
            yaw = 0f;
            if (_bridge == null || !isActiveAndEnabled || _ragdollActive) return false;
            _turns ??= new TurnInPlacePlayer(_bridge, transform, _turnSet);
            return _turns.Request(angle, tracking, _walkSpeed, Time.deltaTime, Time.frameCount, out yaw);
        }

        public override void EndTurn() => _turns?.End();

        public override bool IsTurning => _turns != null && _turns.IsTurning;

        public override int MaxComboSteps => MAX_COMBO_STEPS;

        public override void TriggerAttack()
        {
            if (_bridge == null) return;
            _bridge.ResetAttackTriggers();
            _bridge.PlayAttack(_bridge.AttackTriggerHash(1));
        }

        public override void TriggerKick()
        {
            if (_bridge == null) return;
            _bridge.ResetAttackTriggers();
            _bridge.PlayAttack(HumanoidAnimationBridge.KickHash);
        }

        public override void TriggerComboStep(int step)
        {
            if (_bridge == null || step < 2 || step > MAX_COMBO_STEPS) return;
            _bridge.PlayAttack(_bridge.AttackTriggerHash(step));
        }

        public override bool SetAttackSpeed(float speed)
        {
            if (_bridge == null) return false;
            _bridge.SetAttackSpeed(speed);
            return true;
        }

        // An Attack_1 set before the Base Layer took it (e.g. disengage during the
        // IsInCombat blend) would otherwise fire on the next combat entry as a damage-less punch.
        public override void CancelAttack()
        {
            if (_bridge == null) return;
            _bridge.ResetAttackTriggers();
        }

        public override void TriggerGetHit()
        {
            _gestures?.Interrupt(_isInCombat);
            _bridge?.TriggerGetHit();
        }
        public override void TriggerDeath()
        {
            CutTurn();
            _bridge?.TriggerDeath();
        }
        public override void TriggerStagger(int variant)
        {
            CutTurn();
            _bridge?.PlayStagger(variant);
        }
        public override void TriggerKnockDown()
        {
            CutTurn();
            _bridge?.PlayKnockDown();
        }
        public override void SetUnconscious(bool down)
        {
            if (down) CutTurn();
            _bridge?.SetUnconscious(down);
        }
        // A reaction's trigger follows: AnyState can't cut a crossfade started from code (turn, activity).
        private void CutTurn()
        {
            _turns?.Cut(Time.frameCount);
            _bridge?.DropActivityBlend();
            _bridge?.StopClimb(true);
        }
        public override bool PlayClimb(Game.World.LadderPose pose) => _bridge != null && !_ragdollActive && _bridge.PlayClimb(pose);
        public override void SetFalling(bool falling) => _falling = falling;
        public override void StopClimb() => _bridge?.StopClimb(false);
        public override void SetSleeping(bool asleep) => _bridge?.SetSleeping(asleep);
        public override bool SetActivity(int stateHash, float blendTime)
        {
            if (_bridge == null) return false;
            if (stateHash == 0 || _ragdollActive)
            {
                _bridge.StopActivity();
                return stateHash == 0;
            }
            return _bridge.PlayActivity(stateHash, blendTime);
        }
        public override bool IsInActivity => _bridge != null && _bridge.IsInActivity;
        public override void SetExecuting(bool executing) => _bridge?.SetExecuting(executing);
        public override void SetBlocking(bool blocking, bool shieldInHand) => _bridge?.SetBlocking(blocking, shieldInHand);
        public override void SetDrinking(bool drinking) => _bridge?.SetDrinking(drinking);
        public override void SetAiming(bool aiming) => _bridge?.SetAiming(aiming);
        public override void TriggerBowFire() => _bridge?.PlayBowFire();
        public override void ClearBowFire() => _bridge?.ResetBowFireTrigger();
        public override void TriggerPickUp() => _bridge?.PlayPickUp();
        public override void CancelPickUp() => _bridge?.StopPickUp();
        public override bool IsPickingUp => _bridge != null && _bridge.IsPickingUp;
        public override void ClearStanceReaction() => _bridge?.ResetStanceTriggers();
        public override void TriggerWeaponSwitch(bool draw, float speed) => _bridge?.PlayWeaponSwitch(draw, speed);
        public override void ClearWeaponSwitch() => _bridge?.ResetWeaponSwitchTriggers();
        public override void SetInCombat(bool active)
        {
            _isInCombat = active;
            _bridge?.SetInCombat(active);
        }

        public override void SetWarning(bool active)
        {
            // No-op for now; the Warning state in EntityBrain is handled via SetInCombat(true)
            // which toggles the humanoid animator into its CombatIdle/CombatLocomotion state.
        }

        public override void EnableRagdoll()
        {
            if (_ragdollActive) return;

            if (_ragdollBodies == null || _ragdollBodies.Length == 0)
            {
                GameLog.Warn(TAG, $"{name}: no ragdoll bodies cached — disabling components only");
                DisableDeathComponents();
                return;
            }

            var animator = _bridge != null ? _bridge.Animator : null;
            if (animator != null)
            {
                animator.enabled = false;

                // Pin designated transforms (InteractionCollider, Hitbox, etc) to the hips 
                // so they follow the physical body instead of staying at the static root.
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (hips != null && _transformsToPinToHips != null)
                {
                    foreach (var t in _transformsToPinToHips)
                    {
                        if (t != null)
                        {
                            t.SetParent(hips, true);
                        }
                    }
                }
}

            foreach (var rb in _ragdollBodies)
                rb.isKinematic = false;

            _ragdollActive = true;
            DisableDeathComponents();
        }

        private void DisableDeathComponents()
        {
            if (_componentsToDisableOnDeath == null) return;
            foreach (var component in _componentsToDisableOnDeath)
            {
                if (component != null)
                    component.enabled = false;
            }
        }
    }
}
