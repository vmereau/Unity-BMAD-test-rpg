using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Makes the player's CharacterController as low as the sneak pose (<see cref="PlayerConfigSO.crouchedHeight"/>), so low
    /// passages can be crouched through, and keeps it low while a roof leaves no room to stand: then
    /// <see cref="PlayerStateManager.IsUnderLowRoof"/> closes standing up, sprinting out of sneak, jumping and dodging.
    /// Rules: <see cref="CrouchRules"/>. Attach to the Player prefab root.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerStateManager))]
    public class PlayerCrouchBody : MonoBehaviour
    {
        private const string TAG = "[Player]";
        private const float PROBE_SLACK = 0.02f; // the probe is a little thinner than the capsule: a wall beside it is no roof
        private const float HEAD_SLACK = 0.02f;  // room asked for over the standing capsule: more would refuse places it can walk into
        private const float THINNEST_PROBE = 0.05f;
        private const int MAX_HITS = 16;

        [SerializeField] private PlayerConfigSO _config;
        [Tooltip("Layers a roof can be on. Anything with a Rigidbody (ragdoll bones, dropped items) is never a roof.")]
        [SerializeField] private LayerMask _roofMask = 1;

        private readonly RaycastHit[] _hits = new RaycastHit[MAX_HITS];
        private CharacterController _controller;
        private PlayerStateManager _stateManager;
        private float _standingHeight;
        private Vector3 _standingCentre;
        private float _crouchedHeight;
        private bool _isReady;

        /// <summary>True while the capsule has its crouched height.</summary>
        public bool IsShort { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _stateManager = GetComponent<PlayerStateManager>();
            if (_config == null)
            {
                GameLog.Error(TAG, "PlayerConfigSO not assigned — PlayerCrouchBody disabled, crouching keeps the standing height");
                enabled = false;
                return;
            }
            _standingHeight = _controller.height;
            _standingCentre = _controller.center;
            _crouchedHeight = CrouchRules.ClampHeight(_config.crouchedHeight, _controller.radius, _standingHeight);
            _isReady = true;
        }

        private void OnDisable()
        {
            if (!_isReady) return; // Guard: Awake may disable before the sizes are read
            SetShort(false);
            _stateManager.SetUnderLowRoof(false);
        }

        private void Update()
        {
            // The probe only runs while short: a standing body never fits under a low roof.
            bool sneaking = _stateManager.IsSneaking;
            bool headroom = !(IsShort || sneaking) || HasHeadroom(transform.position);
            switch (CrouchRules.Next(IsShort, sneaking, headroom, _stateManager.CanSneak()))
            {
                case CrouchRules.Step.Shrink: SetShort(true); break;
                case CrouchRules.Step.Grow: SetShort(false); break;
                case CrouchRules.Step.CrouchAgain: _stateManager.SetSneaking(true); break;
            }
            _stateManager.SetUnderLowRoof(IsShort && !headroom);
        }

        /// <summary>
        /// After a teleport (load): takes the size the new place allows at once, sneaking when it is too low to stand.
        /// </summary>
        public void FitToPlace()
        {
            if (!_isReady || !enabled) return;
            Physics.SyncTransforms();
            bool headroom = HasHeadroom(transform.position);
            if (!headroom && !_stateManager.IsSwimming) _stateManager.SetSneaking(true);
            SetShort(!headroom || _stateManager.IsSneaking);
            _stateManager.SetUnderLowRoof(!headroom);
        }

        // Room for the standing capsule above the crouched one, feet at the given point.
        private bool HasHeadroom(Vector3 feet)
        {
            float bottom = _standingCentre.y - _standingHeight * 0.5f;
            return float.IsPositiveInfinity(RoofHeight(feet, Mathf.Max(0.01f, _controller.radius - PROBE_SLACK),
                bottom + _standingHeight + HEAD_SLACK));
        }

        /// <summary>
        /// Height of the lowest roof over the player's feet within <paramref name="radius"/> around them, looked for from the
        /// crouched head up to <paramref name="reach"/>; positive infinity when there is none.
        /// </summary>
        public float RoofHeight(float radius, float reach) => _isReady ? RoofHeight(transform.position, radius, reach) : float.PositiveInfinity;

        // A sweep that starts against a wall gets nothing else from that collider, and a passage can be one mesh, walls and
        // roof: the probe gets thinner until it stands free. Buried even so = no room.
        private float RoofHeight(Vector3 feet, float radius, float reach)
        {
            for (; radius >= THINNEST_PROBE; radius *= 0.7f)
                if (TryRoofHeight(feet, radius, reach, out float height)) return height;
            return _standingCentre.y - _standingHeight * 0.5f + _crouchedHeight;
        }

        private bool TryRoofHeight(Vector3 feet, float radius, float reach, out float lowest)
        {
            float from = Mathf.Max(radius, _standingCentre.y - _standingHeight * 0.5f + _crouchedHeight - radius);
            lowest = float.PositiveInfinity;
            int count = Physics.SphereCastNonAlloc(feet + Vector3.up * from, radius, Vector3.up, _hits, reach - radius - from,
                _roofMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].rigidbody != null || _hits[i].transform.IsChildOf(transform)) continue;
                if (_hits[i].distance <= 0f) return false;
                lowest = Mathf.Min(lowest, from + _hits[i].distance + radius);
            }
            return true;
        }

        private void SetShort(bool value)
        {
            if (IsShort == value) return;
            IsShort = value;
            float height = value ? _crouchedHeight : _standingHeight;
            Vector3 centre = _standingCentre;
            centre.y = CrouchRules.CentreY(_standingCentre.y, _standingHeight, height);
            _controller.height = height;
            _controller.center = centre;
        }
    }
}
