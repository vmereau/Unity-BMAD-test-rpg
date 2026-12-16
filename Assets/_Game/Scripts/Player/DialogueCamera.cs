using Game.AI;
using Game.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Frames the speaking NPC while a dialogue is staged (<see cref="DialogueStage"/>): picks a place over the player's
    /// right shoulder, else the left, else between the two, drives the Dialogue Camera's transform and lens, and enables
    /// it — the CinemachineBrain does the blending. Nothing fits, or the player swims: the dialogue camera stays off and
    /// <see cref="CameraController"/> turns the third-person view instead. Math: <see cref="DialogueFramingMath"/>.
    /// Runs before CameraController (0), which reads <see cref="IsFraming"/>, and the Brain (100), which reads the pose.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class DialogueCamera : MonoBehaviour
    {
        private const string TAG = "[Camera]";

        [Tooltip("The Dialogue Camera child: no Follow / LookAt and no procedural component, its transform is the pose.")]
        [SerializeField] private CinemachineCamera _dialogueCamera;
        [Tooltip("The third-person rig: its collision filter, radius and ignore tag are the ones the framing is tested with.")]
        [SerializeField] private CinemachineThirdPersonFollow _thirdPersonFollow;
        [SerializeField] private CinemachineBrain _brain;
        [Tooltip("The player's camera pivot: the framing is built around it.")]
        [SerializeField] private Transform _cameraTarget;
        [Tooltip("Swimming keeps the third-person camera. Optional.")]
        [SerializeField] private PlayerStateManager _stateManager;

        private const float DEFAULT_ASPECT = 16f / 9f;

        private Transform _speaker;     // the speaker the fields below were resolved for
        private Transform _speakerRoot; // its colliders never count as blocking the view of its face
        private Transform _head;
        private Vector3 _face;          // smoothed
        private Vector3 _faceVelocity;
        private float _arm;             // eased length between the pivot and the camera
        private float _blockedTime;
        private float _retryTime;
        private DialogueFraming _framing;
        private CinemachineBlendDefinition _defaultBlend;
        private bool _restoreBlend;     // DefaultBlend is a cut until the Brain has taken the third-person camera back
        private bool _defaultIgnoreTimeScale;

        /// <summary>The dialogue camera has (or is blending to) the view.</summary>
        public bool IsFraming => _framing != DialogueFraming.None;

        /// <summary>The blend to the dialogue camera is over: the third-person rig can turn unseen.</summary>
        public bool IsFullyLive => IsFraming && _brain != null && !_brain.IsBlending
                                   && ReferenceEquals(_brain.ActiveVirtualCamera, _dialogueCamera);

        private void Awake()
        {
            if (_dialogueCamera == null || _thirdPersonFollow == null || _brain == null || _cameraTarget == null)
            {
                GameLog.Error(TAG, "DialogueCamera: a camera reference is missing — dialogues keep the third-person view");
                enabled = false;
                return;
            }
            if (_stateManager == null)
                GameLog.Warn(TAG, "DialogueCamera: _stateManager not assigned — a swimming player is framed as on land");
            _defaultBlend = _brain.DefaultBlend;
            _defaultIgnoreTimeScale = _brain.IgnoreTimeScale;
            if ((_dialogueCamera.BlendHint & CinemachineCore.BlendHints.FreezeWhenBlendingOut) == 0)
                GameLog.Warn(TAG, "Dialogue Camera: blend hint Freeze When Blending Out is off — the view swings with the player after a talk");
            _dialogueCamera.enabled = false;
        }

        private void OnDisable()
        {
            if (_dialogueCamera != null) _dialogueCamera.enabled = false;
            _framing = DialogueFraming.None;
            _speaker = null;
            RestoreBlend();
            if (_brain != null) _brain.IgnoreTimeScale = _defaultIgnoreTimeScale;
        }

        private void LateUpdate()
        {
            RestoreBlend();
            // A trade opened before the blend is over may pause the game ("Pause while menus are open"): finish the blend.
            _brain.IgnoreTimeScale = DialogueStage.IsStaged || _defaultIgnoreTimeScale;

            DialogueStagingConfigSO config = DialogueStage.Config;
            bool swimming = _stateManager != null && _stateManager.IsSwimming;
            if (!DialogueStage.IsStaged || config == null || swimming)
            {
                _speaker = null;
                if (IsFraming) Release(!DialogueStage.IsStaged && DialogueStage.EndedWithCut);
                return;
            }

            if (_speaker != DialogueStage.Speaker) BeginSpeaker(DialogueStage.Speaker, config);
            else
                _face = Vector3.SmoothDamp(_face, FacePosition(config), ref _faceVelocity, config.faceSmoothTime,
                    Mathf.Infinity, Time.unscaledDeltaTime);

            if (!IsFraming)
            {
                // The view is still blending back from the last conversation: moving the camera to another speaker's framing
                // now would make the picture jump. At most one blend long.
                if (_brain.IsBlending) return;
                _retryTime -= Time.unscaledDeltaTime;
                if (_retryTime > 0f) return;
                _retryTime = config.blockedRepickTime;
                Pick(config);
                return;
            }

            bool valid = Test(_framing, config, out Vector3 direction, out float arm);
            if (DialogueFramingMath.TickBlocked(ref _blockedTime, valid, Time.unscaledDeltaTime, config.blockedRepickTime))
            {
                Pick(config);
                return;
            }
            _arm = CameraRigMath.EaseZoom(_arm, arm, config.armEaseSpeed, Time.unscaledDeltaTime);
            ApplyPose(direction, config);
        }

        private void BeginSpeaker(Transform speaker, DialogueStagingConfigSO config)
        {
            _speaker = speaker;
            EntityBrain brain = speaker.GetComponentInParent<EntityBrain>();
            _speakerRoot = brain != null ? brain.transform : speaker;
            Animator animator = _speakerRoot.GetComponentInChildren<Animator>();
            _head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (_head == null)
                GameLog.Info(TAG, $"{_speakerRoot.name}: no humanoid head — framed at {config.fallbackFaceHeight} m");
            _face = FacePosition(config);
            _faceVelocity = Vector3.zero;
            _retryTime = 0f;
            _blockedTime = 0f;
            if (IsFraming) Pick(config); // straight from one speaker to the next
        }

        private Vector3 FacePosition(DialogueStagingConfigSO config) => _head != null
            ? _head.position + Vector3.up * config.faceHeightOffset
            : _speakerRoot.position + Vector3.up * config.fallbackFaceHeight;

        private void Pick(DialogueStagingConfigSO config)
        {
            DialogueFraming picked = DialogueFraming.None;
            Vector3 direction = Vector3.forward;
            float arm = 0f;
            DialogueFraming[] order = DialogueFramingMath.PickOrder;
            for (int i = 0; i < order.Length && picked == DialogueFraming.None; i++)
                if (Test(order[i], config, out direction, out arm)) picked = order[i];
            _blockedTime = 0f;
            _retryTime = config.blockedRepickTime;
            if (picked == DialogueFraming.None)
            {
                if (IsFraming)
                {
                    GameLog.Info(TAG, "Dialogue framing lost — back to the third-person view");
                    Release(false);
                }
                return;
            }
            if (picked != _framing) GameLog.Info(TAG, $"Dialogue framing: {picked}");
            _framing = picked;
            _arm = arm;
            ApplyPose(direction, config);
            _dialogueCamera.PreviousStateIsValid = false; // a new place is a cut, never a sweep
            _dialogueCamera.enabled = true;
        }

        // Where the framing would put the camera (direction and length from the pivot) once walls shortened it, and whether
        // that still shows the face.
        private bool Test(DialogueFraming framing, DialogueStagingConfigSO config, out Vector3 direction, out float arm)
        {
            direction = Vector3.forward;
            arm = 0f;
            Vector3 pivot = _cameraTarget.position;
            if (!DialogueFramingMath.TryFlatDirection(pivot, _face, out Vector3 toFace, out float gap)) return false;

            bool isClose = framing == DialogueFraming.Close;
            Vector3 wanted = isClose
                ? DialogueFramingMath.ClosePosition(pivot, toFace, gap, config.closeDistance, config.closeMinFromPlayer, config.closeRaise)
                : DialogueFramingMath.ShoulderPosition(pivot, toFace, framing == DialogueFraming.LeftShoulder ? -1f : 1f,
                    config.shoulderSide, config.shoulderBack, config.shoulderRaise);

            Vector3 offset = wanted - pivot;
            arm = offset.magnitude;
            if (arm < Mathf.Epsilon) return false;
            direction = offset / arm;
            var avoid = _thirdPersonFollow.AvoidObstacles;
            string ignoreTag = avoid.IgnoreTag ?? string.Empty;
            if (RuntimeUtility.SphereCastIgnoreTag(new Ray(pivot, direction), avoid.CameraRadius, out RaycastHit wall, arm,
                    avoid.CollisionFilter, ignoreTag))
                arm = Mathf.Clamp(wall.distance, 0f, arm);

            Vector3 camera = pivot + direction * arm;
            Vector3 sight = _face - camera;
            float distance = sight.magnitude;
            bool visible = distance > Mathf.Epsilon
                           && (!RuntimeUtility.SphereCastIgnoreTag(new Ray(camera, sight / distance), config.sightRadius,
                                   out RaycastHit blocker, distance, avoid.CollisionFilter, ignoreTag)
                               || (blocker.collider != null && blocker.collider.transform.IsChildOf(_speakerRoot)));
            return isClose
                ? DialogueFramingMath.IsValid(distance, config.minCloseDistance, visible)
                : DialogueFramingMath.IsValid(arm, config.minShoulderArm, visible);
        }

        private void ApplyPose(Vector3 direction, DialogueStagingConfigSO config)
        {
            Vector3 position = _cameraTarget.position + direction * _arm;
            float fov = DialogueFramingMath.FieldOfView(Vector3.Distance(position, _face), config.visibleHeight,
                config.minFieldOfView, config.maxFieldOfView);
            Camera output = _brain.OutputCamera;
            float aspect = output != null ? output.aspect : DEFAULT_ASPECT;
            Quaternion rotation = DialogueFramingMath.AimRotation(position, _face,
                DialogueFramingMath.FaceScreenX(_framing, config.faceScreenX), config.faceScreenFromTop, fov, aspect);
            _dialogueCamera.transform.SetPositionAndRotation(position, rotation);

            LensSettings lens = _dialogueCamera.Lens;
            if (Mathf.Approximately(lens.FieldOfView, fov)) return;
            lens.FieldOfView = fov;
            _dialogueCamera.Lens = lens;
        }

        private void Release(bool cut)
        {
            _framing = DialogueFraming.None;
            _dialogueCamera.enabled = false;
            if (!cut) return;
            _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            _restoreBlend = true;
        }

        private void RestoreBlend()
        {
            if (!_restoreBlend) return;
            _restoreBlend = false;
            if (_brain != null) _brain.DefaultBlend = _defaultBlend;
        }
    }
}
