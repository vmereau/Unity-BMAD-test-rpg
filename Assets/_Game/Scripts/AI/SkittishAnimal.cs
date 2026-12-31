using Game.Animations;
using Game.Core;
using Game.Stealth;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// A wild animal that only lives and runs away (spec-area-1-nordic-mountains, the mountain hare): nibbles, hops about its place, sits
    /// up when it notices the player, and bolts zigzag when he comes too close or it is hit. How close depends on how he moves
    /// (<see cref="IStealthTarget"/>), so a sneaking archer gets his shot. Like <see cref="Livestock"/> it replaces the brain and the
    /// NavMesh agent and moves its own transform over open ground; steep ground, water and anything solid turn it aside.
    /// Not saved while alive: it starts again from its place in the scene.
    /// </summary>
    [RequireComponent(typeof(EntityHealth))]
    public class SkittishAnimal : MonoBehaviour
    {
        private const string TAG = "[AI]";
        private const int TARGET_TRIES = 8;
        private const float ARRIVE = 0.3f;
        private const float STEP_UP = 1.2f, STEP_DOWN = 2.5f;
        private const float FAR_CHECK = 0.5f;
        private const float TILT_RATE = 10f;
        private const float BODY_RADIUS = 0.14f, BODY_HEIGHT = 0.28f, HEAD_REACH = 0.28f;
        private const int WATER_MASK = 1 << 4;
        private static readonly float[] FAN = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 115f, -115f, 150f, -150f, 180f };

        [SerializeField] private SkittishConfigSO _config;
        [SerializeField] private AIAnimationDriver _animationDriver;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [Tooltip("Tilted with the ground: the model, not the root.")]
        [SerializeField] private Transform _visual;
        [Tooltip("How far it hops from its place in the scene (m).")]
        [SerializeField, Min(1f)] private float _roamRadius = 7f;
        [Tooltip("How far it lets itself be chased from there before it turns back (m).")]
        [SerializeField, Min(5f)] private float _fleeRadius = 40f;

        private static readonly Collider[] s_hits = new Collider[12];
        private static readonly RaycastHit[] s_ground = new RaycastHit[8];

        private EntityHealth _health;
        private SkittishPhase _phase;
        private Vector3 _home, _target;
        private float _phaseLeft, _fledFor, _turnLeft, _headingYaw, _speed, _tilt, _farLeft;
        private float _lastHealth;
        private bool _started, _dead, _far;

        public SkittishPhase Phase => _phase;
        public float RoamRadius => _roamRadius;
        public SkittishConfigSO Config => _config;

        private void Awake()
        {
            _health = GetComponent<EntityHealth>();
            if (_animationDriver == null) TryGetComponent(out _animationDriver);
            _home = transform.position;
            if (_config != null && _animationDriver != null) return;
            GameLog.Error(TAG, $"{name}: SkittishAnimal needs a config and an animation driver, it stands still");
            enabled = false;
        }

        private void OnEnable()
        {
            if (_health == null) return;
            _health.HealthChanged += HandleHealthChanged;
            _lastHealth = _health.CurrentHealth;
            if (_started && !_health.IsDead) Begin();
        }

        private void OnDisable()
        {
            if (_health != null) _health.HealthChanged -= HandleHealthChanged;
        }

        private void Start()
        {
            _started = true;
            _lastHealth = _health.CurrentHealth;
            if (TryGround(transform.position, out float y)) transform.position = new Vector3(transform.position.x, y, transform.position.z);
            if (!_health.IsDead) Begin();
        }

        private void Begin()
        {
            _dead = false;
            _speed = 0f;
            Enter(Random.value < 0.6f ? SkittishPhase.Nibbling : SkittishPhase.Standing, instant: true);
            _phaseLeft *= Random.value;
        }

        private void Update()
        {
            if (_dead) return;
            float dt = Time.deltaTime;
            FactionMember player = TargetRegistry.Player;
            if (IsFar(player, dt)) { _animationDriver.DriveSpeed(0f); return; }   // every frame: the driver eases it out
            Watch(player);
            _phaseLeft -= dt;
            switch (_phase)
            {
                case SkittishPhase.Hopping:
                    if (!Hop(dt)) _phaseLeft = 0f;
                    break;
                case SkittishPhase.Fleeing:
                    Flee(player, dt);
                    break;
                default:
                    _speed = 0f;
                    break;
            }
            _animationDriver.DriveSpeed(_speed);
            Tilt(dt);
            if (_phaseLeft <= 0f && _phase != SkittishPhase.Fleeing) Enter(Choose(player), instant: false);
        }

        // Looked at twice a second only: most of the time nobody is near.
        private bool IsFar(FactionMember player, float dt)
        {
            _farLeft -= dt;
            if (_farLeft > 0f) return _far;
            _farLeft = FAR_CHECK;
            // A flight is run to its end, however far off: an arrow can reach a hare that was asleep.
            bool far = _phase != SkittishPhase.Fleeing &&
                (player == null || (player.Transform.position - transform.position).sqrMagnitude > _config.sleepDistance * _config.sleepDistance);
            if (far) _speed = 0f;
            return _far = far;
        }

        private void Watch(FactionMember player)
        {
            if (player == null || _phase == SkittishPhase.Fleeing) return;
            IStealthTarget stealth = player.StealthTarget;
            bool sneaking = stealth != null && stealth.IsSneaking;
            MovementNoise noise = stealth != null ? stealth.Noise : MovementNoise.Walk;
            float distance = Vector3.Distance(player.Transform.position, transform.position);
            if (distance <= _config.flee.At(sneaking, noise)) { Bolt(player); return; }
            if (_phase == SkittishPhase.Alert || _phase == SkittishPhase.Hopping) return;
            if (distance <= _config.notice.At(sneaking, noise)) Enter(SkittishPhase.Alert, instant: false);
        }

        private SkittishPhase Choose(FactionMember player)
        {
            // Stared at for too long, it moves off instead of going back to its grass.
            bool uneasy = _phase == SkittishPhase.Alert && player != null &&
                          Vector3.Distance(player.Transform.position, transform.position) < _config.notice.still;
            if (uneasy && TryPickTarget(transform.position + Away(player) * _roamRadius, _roamRadius * 0.5f)) return SkittishPhase.Hopping;
            // Chased behind a log or into a corner, the straight way home may be shut: any way out will do, home comes later.
            bool canHop = _phase == SkittishPhase.Standing && (TryPickTarget(_home, _roamRadius) || TryPickTarget(transform.position, _roamRadius));
            return SkittishRules.Next(_phase, Random.value, _config.nibbleWeight, _config.hopWeight, canHop);
        }

        private void Enter(SkittishPhase phase, bool instant)
        {
            _phase = phase;
            _animationDriver.SetResting(phase == SkittishPhase.Nibbling, instant);
            _animationDriver.SetWarning(phase == SkittishPhase.Alert);
            switch (phase)
            {
                case SkittishPhase.Nibbling: _phaseLeft = Between(_config.nibbleSeconds); break;
                case SkittishPhase.Alert: _phaseLeft = _config.alertSeconds; break;
                case SkittishPhase.Hopping: _phaseLeft = 2f + _roamRadius * 2f / _config.hopSpeed; break;
                default: _phaseLeft = Between(_config.standSeconds); break;
            }
        }

        private void Bolt(FactionMember player)
        {
            _phase = SkittishPhase.Fleeing;
            _far = false;
            _fledFor = 0f;
            _speed = Mathf.Max(_speed, _config.runSpeed * 0.5f);
            _headingYaw = PickHeading(Away(player), 0f);
            _turnLeft = Between(_config.zigzagSeconds);
            _animationDriver.Bolt(_config.runSpeed);
            Play(_config.boltCue);
        }

        private void Flee(FactionMember player, float dt)
        {
            _fledFor += dt;
            _turnLeft -= dt;
            bool safe = player == null || Vector3.Distance(player.Transform.position, transform.position) >= _config.safeDistance;
            if ((safe && _fledFor >= _config.fleeSeconds.x) || _fledFor >= _config.fleeSeconds.y)
            {
                Enter(SkittishPhase.Standing, instant: false);
                return;
            }
            if (_turnLeft <= 0f || !CanRun(_headingYaw, 1.6f))
            {
                _turnLeft = Between(_config.zigzagSeconds);
                _headingYaw = PickHeading(Away(player), Random.Range(-_config.zigzagAngle, _config.zigzagAngle));
            }
            _speed = Mathf.MoveTowards(_speed, _config.runSpeed, _config.acceleration * dt);
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, _headingYaw, _config.runTurn * dt);
            if (!Move(yaw, _speed * dt)) { transform.rotation = Quaternion.Euler(0f, yaw, 0f); _turnLeft = Mathf.Min(_turnLeft, 0.1f); }
        }

        // The best way out of a fan round the way straight off; if none is open, the best one anyway: it turns on the spot and tries again.
        private float PickHeading(Vector3 away, float sway)
        {
            Vector3 home = _home - transform.position;
            home.y = 0f;
            float distance = home.magnitude;
            if (distance > 0.01f) home /= distance;
            float best = Yaw(away), bestScore = float.NegativeInfinity;
            for (int i = 0; i < FAN.Length; i++)
            {
                float yaw = Yaw(away) + sway + FAN[i];
                float score = SkittishRules.Score(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, away, home, distance, _fleeRadius);
                if (score <= bestScore || !CanRun(yaw, 3f)) continue;
                best = yaw;
                bestScore = score;
            }
            return best;
        }

        private bool CanRun(float yaw, float reach)
        {
            Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 from = transform.position;
            for (float at = 0.8f; at <= reach + 0.01f; at += 0.8f)
            {
                Vector3 to = transform.position + direction * at;
                to.y = from.y;
                if (!TryGround(to, out to.y) || !SkittishRules.Walkable(to.y - from.y, 0.8f, _config.maxSlope) || IsBlocked(to, direction)) return false;
                from = to;
            }
            return true;
        }

        private bool TryPickTarget(Vector3 round, float radius)
        {
            for (int i = 0; i < TARGET_TRIES; i++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 at = new Vector3(round.x + offset.x, transform.position.y, round.z + offset.y);
                Vector3 to = at - transform.position;
                if (to.magnitude < 0.8f) continue;
                if (!CanRun(Yaw(to), Mathf.Min(1.6f, to.magnitude))) continue;
                _target = at;
                return true;
            }
            return false;
        }

        // False when it has arrived or can't go on.
        private bool Hop(float dt)
        {
            Vector3 to = _target - transform.position;
            to.y = 0f;
            if (to.magnitude <= ARRIVE) return false;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, Yaw(to), _config.hopTurn * dt);
            _speed = _config.hopSpeed;
            // Slower through a sharp turn, or it circles a target close by for ever.
            float facing = Mathf.Clamp01(1f - Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw(to))) / 90f);
            return Move(yaw, _speed * dt * facing);
        }

        private bool Move(float yaw, float distance)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 position = transform.position + rotation * Vector3.forward * distance;
            if (!TryGround(position, out float ground)) return false;
            if (!SkittishRules.Walkable(ground - transform.position.y, distance, _config.maxSlope + 10f)) return false;
            position.y = ground;
            if (IsBlocked(position, rotation * Vector3.forward)) return false;
            transform.SetPositionAndRotation(position, rotation);
            return true;
        }

        // The body's sphere hangs clear of any ground it can walk on, so the terrain only counts there for its trees (and a bank in the way).
        // The head's reaches into the slope ahead: only other things count.
        private bool IsBlocked(Vector3 position, Vector3 forward)
        {
            Vector3 centre = position + Vector3.up * BODY_HEIGHT;
            if (Physics.CheckSphere(centre, BODY_RADIUS, WATER_MASK, QueryTriggerInteraction.Collide)) return true;
            return Touches(centre, true) || Touches(centre + forward * HEAD_REACH, false);
        }

        private bool Touches(Vector3 centre, bool terrain)
        {
            int count = Physics.OverlapSphereNonAlloc(centre, BODY_RADIUS, s_hits, _config.obstacles, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if ((terrain || !(s_hits[i] is TerrainCollider)) && !s_hits[i].transform.IsChildOf(transform)) return true;
            return count == s_hits.Length;
        }

        private bool TryGround(Vector3 position, out float y)
        {
            int count = Physics.RaycastNonAlloc(position + Vector3.up * STEP_UP, Vector3.down, s_ground, STEP_UP + STEP_DOWN, _config.obstacles,
                QueryTriggerInteraction.Ignore);
            y = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (!s_ground[i].transform.IsChildOf(transform)) y = Mathf.Max(y, s_ground[i].point.y);
            return !float.IsNegativeInfinity(y);
        }

        private void Tilt(float dt)
        {
            if (_visual == null) return;
            Vector3 forward = transform.forward * 0.25f;
            if (!TryGround(transform.position + forward, out float front) || !TryGround(transform.position - forward, out float back)) return;
            float wanted = Mathf.Clamp(-Mathf.Atan2(front - back, 0.5f) * Mathf.Rad2Deg, -40f, 40f);
            _tilt = Mathf.Lerp(_tilt, wanted, 1f - Mathf.Exp(-TILT_RATE * dt));
            _visual.localRotation = Quaternion.Euler(_tilt, 0f, 0f);
        }

        private Vector3 Away(FactionMember player)
        {
            Vector3 away = player != null ? transform.position - player.Transform.position : transform.forward;
            away.y = 0f;
            return away.sqrMagnitude < 0.01f ? transform.forward : away.normalized;
        }

        private void HandleHealthChanged(float current, float max)
        {
            bool hurt = current < _lastHealth;
            _lastHealth = current;
            if (current <= 0f)
            {
                if (!_dead && !_health.IsDead) Play(_config.deathCue);
                _dead = true;
                _animationDriver.SetResting(false, false);
                _animationDriver.SetWarning(false);
                _animationDriver.DriveSpeed(0f);
                return;
            }
            if (hurt && _started) Bolt(TargetRegistry.Player);
        }

        private void Play(Game.Audio.SoundCueSO cue)
        {
            if (_onSfxRequested != null) _onSfxRequested.Play(cue, transform.position + Vector3.up * BODY_HEIGHT, this);
        }

        private static float Yaw(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        private static float Between(Vector2 range) => Random.Range(range.x, Mathf.Max(range.x, range.y));

        private void OnDrawGizmosSelected()
        {
            Vector3 home = Application.isPlaying ? _home : transform.position;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(home, _roamRadius);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(home, _fleeRadius);
        }
    }
}
