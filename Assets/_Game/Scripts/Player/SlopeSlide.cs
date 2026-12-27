using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Keeps the player from standing on ground steeper than the CharacterController's slope limit, whose isGrounded is true on
    /// any slope. PlayerController hands it the contacts of its Move (<see cref="BeginMove"/>, <see cref="AddContact"/>,
    /// <see cref="EndMove"/>) and moves by <see cref="Velocity"/> while <see cref="IsSliding"/>, which also closes the jump
    /// (PlayerStateManager.CanJump). A slide lasts until he stands on walkable ground: no jump off a bounce either.
    /// </summary>
    public class SlopeSlide
    {
        private const float GRAVITY = 9.81f;
        private const float PRESS_SPEED = 1f;   // m/s straight down, on top of the slide: keeps the controller grounded. Never into the face:
                                                // a Move that leans into ground over the limit goes nowhere.
        private const float EDGE_BEYOND = 0.05f; // metres past a contact where the ground of an edge is looked for
        private const float EDGE_ABOVE = 0.1f;  // from this far above the contact
        private const float EDGE_BELOW = 0.05f; // down to this far below it
        private const float HELD_REACH = 0.15f; // metres, as PlayerController's: the overlap recovery shakes him about; less than this in slideHeldTime is held in place
        private const float EDGE_MIN_UP = 0.1f; // normal.y an edge needs to be under his foot: less is his side brushing it
        private const float SAME_SURFACE = 0.99f; // cosine: one Move reports a surface several times
        private const float OVERHANG = -0.01f;  // normal.y under this is a ceiling: holds nobody

        private readonly Vector3[] _normals = new Vector3[8];
        private int _normalCount;
        private bool _standsOnWalkable;
        private float _limit;

        private Vector3 _normal = Vector3.up; // the surface he slides on
        private float _speed;
        private float _sinceStanding; // seconds on steep ground or in the air since he last stood
        private bool _inAir;
        private Vector3 _heldAt;
        private float _heldFor;

        /// <summary>On steep ground (or just bounced off it), going down: no jump, no walking up.</summary>
        public bool IsSliding { get; private set; }

        /// <summary>Forgets the slide: he swims, was teleported, or another component placed him.</summary>
        public void Reset()
        {
            Stand();
            _heldFor = 0f;
        }

        /// <summary>He left the ground by himself: steep ground he lands on gives no grace.</summary>
        public void NotifyJump() => _sinceStanding = float.MaxValue;

        /// <summary>Time he spent off his feet (in the air, in a roll): past the grace, steep ground slides at once.</summary>
        public void AddTimeOffFeet(float deltaTime) => _sinceStanding += deltaTime;

        public void BeginMove(float slopeLimit)
        {
            _limit = slopeLimit;
            _normalCount = 0;
            _standsOnWalkable = false;
        }

        public void AddContact(Vector3 normal, Vector3 point, Collider surface)
        {
            if (normal.y < OVERHANG) return;
            if (SlopeRules.IsWalkable(normal, _limit) || IsWalkableEdge(normal, point, surface))
            {
                _standsOnWalkable = true;
                return;
            }
            for (int i = 0; i < _normalCount; i++)
                if (Vector3.Dot(_normals[i], normal) > SAME_SURFACE) return;
            if (_normalCount < _normals.Length) _normals[_normalCount++] = normal;
        }

        // The capsule's round foot on a stair nose or a ledge gives a steep normal: the ground just past the contact tells.
        private bool IsWalkableEdge(Vector3 normal, Vector3 point, Collider surface)
        {
            if (surface == null || normal.y < EDGE_MIN_UP) return false;
            var inward = new Vector3(-normal.x, 0f, -normal.z);
            Vector3 origin = point + inward.normalized * EDGE_BEYOND + Vector3.up * EDGE_ABOVE;
            return surface.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, EDGE_ABOVE + EDGE_BELOW)
                   && SlopeRules.IsWalkable(hit.normal, _limit);
        }

        /// <summary>After the Move. <paramref name="velocity"/> is what he moved by, <paramref name="position"/> where he is.</summary>
        public void EndMove(bool grounded, Vector3 velocity, Vector3 position, float deltaTime, PlayerConfigSO config)
        {
            if (!grounded || velocity.y > 0f) // in the air, or taking off
            {
                _inAir = true;
                AddTimeOffFeet(deltaTime);
                return;
            }
            bool landed = _inAir;
            _inAir = false;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < _normalCount; i++) sum += _normals[i];
            if (_standsOnWalkable || SlopeRules.IsWalkable(sum, _limit)) // the sum: two faces that hold him between them
            {
                Stand();
                _heldFor = 0f;
                return;
            }
            if (_normalCount == 0) return; // grounded without a contact: nothing new

            _normal = sum.normalized;
            if ((position - _heldAt).sqrMagnitude > HELD_REACH * HELD_REACH)
            {
                _heldAt = position;
                _heldFor = 0f;
            }
            else if (IsSliding) _heldFor += deltaTime;
            if (_heldFor >= config.slideHeldTime) // a pocket holds him: he stands there until he leaves it
            {
                Stand();
                return;
            }

            _sinceStanding += deltaTime;
            if (!IsSliding && _sinceStanding < config.slideDelay) return;
            Vector3 downhill = SlopeRules.Downhill(_normal);
            if (landed || !IsSliding) _speed = Mathf.Max(_speed, Vector3.Dot(velocity, downhill)); // a fall goes on down the slope
            IsSliding = true;
            _speed = Mathf.Clamp(_speed + SlopeRules.Acceleration(_normal, _limit, GRAVITY) * deltaTime,
                config.slideMinSpeed, config.slideMaxSpeed);
        }

        /// <summary>Velocity of the slide on the ground. The player's horizontal <paramref name="wanted"/> velocity only steers it sideways.</summary>
        public Vector3 Velocity(Vector3 wanted, PlayerConfigSO config) =>
            SlopeRules.Downhill(_normal) * _speed + Steering(wanted, config) + Vector3.down * PRESS_SPEED;

        /// <summary>The slide's horizontal velocity when it leaves the ground (a lip, a bounce): he flies on the way he slid.</summary>
        public Vector3 AirVelocity(Vector3 wanted, PlayerConfigSO config)
        {
            Vector3 velocity = SlopeRules.Downhill(_normal) * _speed + Steering(wanted, config);
            velocity.y = 0f;
            return velocity;
        }

        private Vector3 Steering(Vector3 wanted, PlayerConfigSO config) =>
            Vector3.ClampMagnitude(SlopeRules.Sideways(wanted, _normal), config.slideSteerSpeed);

        private void Stand()
        {
            IsSliding = false;
            _sinceStanding = 0f;
            _speed = 0f;
        }
    }
}
