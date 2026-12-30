using Game.Animations;
using Game.Core;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// A farm animal that does nothing but live (spec-ox-livestock): stands, eats with its head down, looks round, and, with a
    /// roam radius, walks a few metres round where it was placed. It never fights and never runs: hit, it bellows
    /// (<see cref="EntityHealth"/>'s hurt cue), flinches and stays. Replaces <see cref="EntityBrain"/> and the NavMesh agent, which
    /// these prefabs don't have (the paddock is not on the NavMesh): it moves its own transform and stops for anything solid.
    /// Uses the monster controller as it is: the rest slots hold the head-down, grazing and head-up clips, the warning slot the
    /// look-round clip. Not saved: a live animal starts again from its place in the scene.
    /// </summary>
    [RequireComponent(typeof(EntityHealth))]
    public class Livestock : MonoBehaviour
    {
        private const string TAG = "[AI]";
        private const int TARGET_TRIES = 6;
        private const float GROUND_PROBE = 2f;
        private const float MIN_TURN = 0.01f;

        [SerializeField] private LivestockConfigSO _config;
        [SerializeField] private AIAnimationDriver _animationDriver;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [Tooltip("The solid body: what must stay clear of rails, animals and the player while it walks.")]
        [SerializeField] private BoxCollider _body;
        [Tooltip("How far it walks from its place in the scene (m). 0 = it stays where it stands (a stall).")]
        [SerializeField, Min(0f)] private float _roamRadius;

        private static readonly Collider[] s_hits = new Collider[24];
        private static readonly RaycastHit[] s_ground = new RaycastHit[8];

        private EntityHealth _health;
        private LivestockPhase _phase;
        private Vector3 _home, _target;
        private float _phaseLeft, _voiceLeft, _eatLeft;
        private float _lastHealth;
        private bool _started, _dead;

        public LivestockPhase Phase => _phase;
        public float RoamRadius => _roamRadius;

        private void Awake()
        {
            _health = GetComponent<EntityHealth>();
            if (_animationDriver == null) TryGetComponent(out _animationDriver);
            _home = transform.position;
            if (_config == null || _animationDriver == null || _body == null)
            {
                GameLog.Error(TAG, $"{name}: Livestock needs a config, an animation driver and a body collider, it stands still");
                enabled = false;
            }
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
            if (!_health.IsDead) Begin();
        }

        // Somewhere in the middle of its day, so a herd is never in step.
        private void Begin()
        {
            _dead = false;
            _voiceLeft = Between(_config.voiceSeconds) * Random.value;
            bool grazing = _config.grazeWeight > 0f && Random.value < 0.7f;
            Enter(grazing ? LivestockPhase.Grazing : LivestockPhase.Standing, instant: true);
            _phaseLeft *= Random.value;
        }

        private void Update()
        {
            if (_dead) return;
            float dt = Time.deltaTime;
            _phaseLeft -= dt;
            if (_phase == LivestockPhase.Walking && !Walk(dt)) _phaseLeft = 0f;
            _animationDriver.DriveSpeed(_phase == LivestockPhase.Walking ? _config.walkSpeed : 0f);
            if (_phaseLeft <= 0f) Enter(Choose(), instant: false);
            Sounds(dt);
        }

        private LivestockPhase Choose()
        {
            bool canWalk = _phase == LivestockPhase.Standing && _roamRadius > 0f && _config.walkWeight > 0f && TryPickTarget(out _target);
            return LivestockRules.Next(_phase, Random.value, _config.grazeWeight, _config.lookWeight, _config.walkWeight, canWalk);
        }

        private void Enter(LivestockPhase phase, bool instant)
        {
            _phase = phase;
            _animationDriver.SetResting(phase == LivestockPhase.Grazing, instant);
            _animationDriver.SetWarning(phase == LivestockPhase.Looking);
            switch (phase)
            {
                case LivestockPhase.Grazing: _phaseLeft = Between(_config.grazeSeconds); _eatLeft = Between(_config.eatSoundSeconds); break;
                case LivestockPhase.Looking: _phaseLeft = Between(_config.lookSeconds); break;
                case LivestockPhase.Walking: _phaseLeft = _config.maxWalkSeconds; break;
                default: _phaseLeft = Between(_config.standSeconds); break;
            }
        }

        private bool TryPickTarget(out Vector3 target)
        {
            for (int i = 0; i < TARGET_TRIES; i++)
            {
                Vector2 offset = Random.insideUnitCircle * _roamRadius;
                target = new Vector3(_home.x + offset.x, transform.position.y, _home.z + offset.y);
                Vector3 local = Quaternion.Inverse(transform.rotation) * (target - transform.position);
                if (new Vector2(local.x, local.z).magnitude < _config.minWalk) continue;
                if (LivestockRules.CanReach(local, _config.walkSpeed, _config.turnSpeed, _config.arriveDistance)) return true;
            }
            target = transform.position;
            return false;
        }

        // False when it has arrived or something is in the way.
        private bool Walk(float dt)
        {
            Vector3 position = transform.position;
            float yaw = transform.eulerAngles.y;
            Vector3 flat = _target - position;
            flat.y = 0f;
            if (flat.magnitude <= _config.arriveDistance) return false;
            LivestockRules.Step(ref position, ref yaw, _target, _config.walkSpeed * dt, _config.turnSpeed * dt);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            if (IsBlocked(position, rotation, _config.clearance))
            {
                // Something in front: shuffles round on the spot while that brings it to face its target, or it would stand at a rail for ever.
                position = transform.position;
                if (Quaternion.Angle(rotation, transform.rotation) < MIN_TURN || IsBlocked(position, rotation, 0f)) return false;
            }
            if (!TryGround(position, out float ground)) return false;
            position.y = ground;
            transform.SetPositionAndRotation(position, rotation);
            return true;
        }

        // The body where it is about to be, with room in front of it.
        private bool IsBlocked(Vector3 position, Quaternion rotation, float room)
        {
            Transform body = _body.transform;
            Vector3 scale = body.lossyScale;
            Vector3 half = Vector3.Scale(_body.size, scale) * 0.5f;
            Vector3 centre = Quaternion.Inverse(transform.rotation) * (body.TransformPoint(_body.center) - transform.position);
            half.z += room * 0.5f;
            centre.z += room * 0.5f;
            int count = Physics.OverlapBoxNonAlloc(position + rotation * centre, half, s_hits, rotation, _config.obstacles, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(s_hits[i] is TerrainCollider) && !s_hits[i].transform.IsChildOf(transform)) return true;
            return count == s_hits.Length; // too crowded to tell
        }

        // The highest ground under it that isn't an animal or the player.
        private bool TryGround(Vector3 position, out float y)
        {
            int count = Physics.RaycastNonAlloc(position + Vector3.up * (GROUND_PROBE * 0.5f), Vector3.down, s_ground, GROUND_PROBE, _config.obstacles,
                QueryTriggerInteraction.Ignore);
            y = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (!s_ground[i].transform.IsChildOf(transform)) y = Mathf.Max(y, s_ground[i].point.y);
            return !float.IsNegativeInfinity(y);
        }

        private void Sounds(float dt)
        {
            if (_onSfxRequested == null) return;
            _voiceLeft -= dt;
            if (_voiceLeft <= 0f)
            {
                _voiceLeft = Between(_config.voiceSeconds);
                Play(_phase == LivestockPhase.Grazing || Random.value < _config.snortShare ? _config.snortCue : _config.callCue);
            }
            if (_phase != LivestockPhase.Grazing) return;
            _eatLeft -= dt;
            if (_eatLeft > 0f) return;
            _eatLeft = Between(_config.eatSoundSeconds);
            Play(_config.eatCue);
        }

        private void Play(Game.Audio.SoundCueSO cue)
        {
            if (_onSfxRequested != null) _onSfxRequested.Play(cue, _body.bounds.center, this);
        }

        // Hit: head up, and still for a while. A corpse put back by a load is already IsDead here, a kill isn't yet.
        private void HandleHealthChanged(float current, float max)
        {
            bool hurt = current < _lastHealth;
            _lastHealth = current;
            if (current <= 0f)
            {
                if (!_dead && !_health.IsDead) Play(_config.deathCue);
                _dead = true;
                _animationDriver.SetResting(false, false);
                _animationDriver.DriveSpeed(0f);
                return;
            }
            if (!hurt || !_started) return;
            Enter(LivestockPhase.Standing, instant: false);
            _phaseLeft = _config.standAfterHit;
        }

        private static float Between(Vector2 range) => Random.Range(range.x, Mathf.Max(range.x, range.y));

        private void OnDrawGizmosSelected()
        {
            if (_roamRadius <= 0f) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(Application.isPlaying ? _home : transform.position, _roamRadius);
        }
    }
}
