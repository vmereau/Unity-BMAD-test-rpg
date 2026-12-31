using System;
using Game.AI;
using Game.Core;
using Game.Stealth;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.World
{
    /// <summary>
    /// A few birds as scenery (spec-area-1-nordic-mountains): they circle, come down on their perches, and all go up at once when the player
    /// comes close. Nobody can hit, loot or interact with one, and none has a collider. A bird is two models: the flying one, whose wing bones
    /// this script turns, and the perched one. The perches are the children of <see cref="_perches"/> (none: they only circle, an eagle);
    /// at night a flock with perches stays on them. Farther than <see cref="_drawDistance"/> from the camera, nothing is drawn or moved.
    /// </summary>
    public class BirdFlock : MonoBehaviour
    {
        private const string TAG = "[BirdFlock]";
        private const float LANDING_SPEED = 5f, FAR_CHECK = 1f, CROWD_SECONDS = 0.35f;
        private const float DIHEDRAL = 5f, HAND_LAG = 0.9f;

        private enum State { Perched, Flying, Landing }

        private class Bird
        {
            public Transform Root, Wing_L, Wing_R, Hand_L, Hand_R;
            public GameObject Flying, Perched;
            public Quaternion Rest_WL, Rest_WR, Rest_HL, Rest_HR;
            public Vector3 Axis_WL, Axis_WR, Axis_HL, Axis_HR;
            public State State;
            public int Perch = -1;
            public Vector3 Velocity, From, FromVelocity;
            public float Left, Radius, Height, Ahead, Phase, Flap, Bank, Landing, LandingSeconds, Yaw, YawLeft, UpIn;
        }

        [SerializeField] private GameObject _flyingModel;
        [SerializeField] private GameObject _perchedModel;
        [SerializeField, Range(1, 20)] private int _count = 5;
        [SerializeField, Min(0.1f)] private float _scale = 1f;
        [SerializeField] private Transform _perches;

        [Header("Flight, round this object")]
        [Tooltip("Rings flown: radius and height over this object (m), picked per bird.")]
        [SerializeField] private Vector2 _radius = new Vector2(12f, 28f);
        [SerializeField] private Vector2 _height = new Vector2(8f, 18f);
        [SerializeField, Min(1f)] private float _speed = 9f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)] private float _turn = 75f;
        [Tooltip("Wing beats per second.")]
        [SerializeField, Min(0.1f)] private float _beats = 3.2f;
        [Tooltip("Share of a level flight spent beating the wings; the rest is glided.")]
        [SerializeField, Range(0f, 1f)] private float _beating = 0.45f;
        [SerializeField] private Vector2 _flySeconds = new Vector2(14f, 40f);
        [SerializeField] private Vector2 _perchSeconds = new Vector2(20f, 90f);

        [Header("Fright (distance from the player to a perched bird, m)")]
        [SerializeField] private ScareRange _scare = new ScareRange { sneaking = 4f, still = 7f, walking = 10f, running = 16f };

        [Header("Day")]
        [Tooltip("Hours of the day it flies and calls. Outside them it sits on its perches; without perches it isn't there.")]
        [SerializeField] private Vector2 _hours = new Vector2(6f, 20f);
        [SerializeField, Min(20f)] private float _drawDistance = 260f;

        [Header("Sounds (empty = silent)")]
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [SerializeField] private Game.Audio.SoundCueSO _callCue;
        [SerializeField] private Game.Audio.SoundCueSO _takeOffCue;
        [SerializeField] private Vector2 _callSeconds = new Vector2(12f, 45f);

        private Bird[] _birds = Array.Empty<Bird>();
        private bool[] _taken = Array.Empty<bool>();
        private Camera _view;
        private float _farLeft, _callLeft, _noticeLeft;
        private bool _shown = true, _byDay = true;

        public int PerchCount => _perches != null ? _perches.childCount : 0;

        private void Awake()
        {
            if (_flyingModel == null || (PerchCount > 0 && _perchedModel == null))
            {
                GameLog.Error(TAG, $"{name}: needs its flying model, and a perched one to use its perches. No birds");
                enabled = false;
                return;
            }
            _taken = new bool[PerchCount];
            _birds = new Bird[_count];
            for (int i = 0; i < _count; i++) _birds[i] = Hatch(i);
            _callLeft = Between(_callSeconds) * Random.value;
        }

        private Bird Hatch(int index)
        {
            var root = new GameObject($"Bird_{index}").transform;
            root.SetParent(transform, false);
            root.localScale = Vector3.one * _scale;
            var bird = new Bird
            {
                Root = root,
                Flying = Instantiate(_flyingModel, root, false),
                Phase = Random.value * Mathf.PI * 2f,
                Ahead = (Random.value < 0.5f ? -1f : 1f) * 35f,
            };
            if (_perchedModel != null) bird.Perched = Instantiate(_perchedModel, root, false);
            Bind(bird.Flying.transform, "Wing_L", out bird.Wing_L, out bird.Rest_WL, out bird.Axis_WL);
            Bind(bird.Flying.transform, "Wing_R", out bird.Wing_R, out bird.Rest_WR, out bird.Axis_WR);
            Bind(bird.Flying.transform, "Hand_L", out bird.Hand_L, out bird.Rest_HL, out bird.Axis_HL);
            Bind(bird.Flying.transform, "Hand_R", out bird.Hand_R, out bird.Rest_HR, out bird.Axis_HR);
            if (index < _taken.Length && (index % 3 != 2 || !IsDay()))
            {
                Sit(bird, index);
                bird.Left *= Random.value;
            }
            else
            {
                TakeOff(bird);
                Vector2 round = Random.insideUnitCircle.normalized * bird.Radius;
                root.position = transform.position + new Vector3(round.x, bird.Height, round.y);
                bird.Velocity = new Vector3(-round.y, 0f, round.x).normalized * _speed * Mathf.Sign(-bird.Ahead);
            }
            return bird;
        }

        // The wing beats round the bird's own forward axis, whatever way the bones came out of the importer.
        private void Bind(Transform model, string bone, out Transform found, out Quaternion rest, out Vector3 axis)
        {
            found = Find(model, bone);
            rest = found != null ? found.localRotation : Quaternion.identity;
            axis = found != null ? found.parent.InverseTransformDirection(model.parent.forward) : Vector3.forward;
            if (found == null) GameLog.Warn(TAG, $"{name}: {model.name} has no bone {bone}, that wing stays still");
        }

        private static Transform Find(Transform root, string bone)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == bone) return t;
            return null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (IsFar(dt)) return;
            Scare(dt);
            Call(dt);
            foreach (Bird bird in _birds)
            {
                bird.Left -= dt;
                switch (bird.State)
                {
                    case State.Perched: Perch(bird, dt); break;
                    case State.Flying: Fly(bird, dt); break;
                    default: Land(bird, dt); break;
                }
            }
        }

        private bool IsFar(float dt)
        {
            _farLeft -= dt;
            if (_farLeft <= 0f)
            {
                _farLeft = FAR_CHECK;
                if (_view == null) _view = Camera.main;
                _byDay = IsDay();
                bool shown = _view != null && (_view.transform.position - transform.position).sqrMagnitude < _drawDistance * _drawDistance &&
                             (_byDay || PerchCount > 0);
                if (shown != _shown)
                {
                    _shown = shown;
                    foreach (Bird bird in _birds) bird.Root.gameObject.SetActive(shown);
                }
            }
            return !_shown;
        }

        private bool IsDay() => GameClock.Active == null || Game.Audio.AmbienceRules.InHours(DayNightMath.HourOfDay(GameClock.Active.Now), _hours.x, _hours.y);

        // One is frightened, all go: each a moment after the other.
        private void Scare(float dt)
        {
            _noticeLeft -= dt;
            if (_noticeLeft > 0f || PerchCount == 0) return;
            _noticeLeft = 0.2f;
            FactionMember player = TargetRegistry.Player;
            if (player == null) return;
            IStealthTarget stealth = player.StealthTarget;
            float reach = _scare.At(stealth != null && stealth.IsSneaking, stealth != null ? stealth.Noise : MovementNoise.Walk);
            Vector3 from = player.Transform.position;
            Vector3 at = Vector3.zero;
            bool scared = false;
            foreach (Bird bird in _birds)
                if (bird.State == State.Perched && bird.UpIn <= 0f && (bird.Root.position - from).sqrMagnitude < reach * reach) { scared = true; at = bird.Root.position; break; }
            if (!scared) return;
            foreach (Bird bird in _birds)
                if (bird.State == State.Perched && bird.UpIn <= 0f) bird.UpIn = 0.01f + Random.value * CROWD_SECONDS;
            Play(_takeOffCue, at);
            _callLeft = Mathf.Min(_callLeft, 0.6f);
        }

        private void Call(float dt)
        {
            if (_callCue == null || !_byDay) return;
            _callLeft -= dt;
            if (_callLeft > 0f || _birds.Length == 0) return;
            _callLeft = Between(_callSeconds);
            Play(_callCue, _birds[Random.Range(0, _birds.Length)].Root.position);
        }

        private void Play(Game.Audio.SoundCueSO cue, Vector3 at)
        {
            if (cue != null && _onSfxRequested != null) _onSfxRequested.Play(cue, at, this);
        }

        // ---- perched -------------------------------------------------------------------------------------------------------

        private void Sit(Bird bird, int perch)
        {
            bird.State = State.Perched;
            bird.Perch = perch;
            _taken[perch] = true;
            bird.Left = Between(_perchSeconds);
            bird.UpIn = 0f;
            bird.Yaw = bird.Velocity.sqrMagnitude > 0.01f ? Heading(bird.Velocity) : Random.value * 360f;
            bird.YawLeft = Random.Range(1f, 5f);
            Transform at = _perches.GetChild(perch);
            bird.Root.SetPositionAndRotation(at.position, Quaternion.Euler(0f, bird.Yaw, 0f));
            Show(bird, flying: false);
        }

        private void Perch(Bird bird, float dt)
        {
            if (bird.UpIn > 0f)
            {
                bird.UpIn -= dt;
                if (bird.UpIn <= 0f) { bird.UpIn = 0f; TakeOff(bird); }
                return;
            }
            if (bird.Left <= 0f)
            {
                bird.Left = Between(_perchSeconds);
                if (_byDay) { TakeOff(bird); return; }
            }
            bird.YawLeft -= dt;
            if (bird.YawLeft <= 0f)
            {
                bird.YawLeft = Random.Range(1.5f, 7f);
                bird.Yaw += Random.Range(-70f, 70f);
            }
            // Turned in one quick hop, as a crow does, with a dip of the body.
            float off = Mathf.DeltaAngle(bird.Root.eulerAngles.y, bird.Yaw);
            float yaw = Mathf.MoveTowardsAngle(bird.Root.eulerAngles.y, bird.Yaw, 420f * dt);
            bird.Root.rotation = Quaternion.Euler(Mathf.Min(8f, Mathf.Abs(off) * 0.3f), yaw, 0f);
        }

        // ---- in the air ----------------------------------------------------------------------------------------------------

        private void TakeOff(Bird bird)
        {
            if (bird.Perch >= 0) _taken[bird.Perch] = false;
            bird.Perch = -1;
            bird.State = State.Flying;
            bird.Left = Between(_flySeconds);
            bird.Radius = Between(_radius);
            bird.Height = Between(_height);
            FactionMember player = TargetRegistry.Player;
            Vector3 away = player != null ? bird.Root.position - player.Transform.position : Random.onUnitSphere;
            away.y = 0f;
            away = away.sqrMagnitude < 0.01f ? Vector3.forward : away.normalized;
            bird.Velocity = (Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * away + Vector3.up * 1.3f).normalized * (_speed * 0.5f);
            bird.Flap = 1f;
            Show(bird, flying: true);
        }

        private void Fly(Bird bird, float dt)
        {
            Vector3 position = bird.Root.position;
            if ((bird.Left <= 0f || !_byDay) && PerchCount > 0)
            {
                int perch = FreePerch();
                if (perch >= 0) { StartLanding(bird, perch); return; }
                bird.Left = 5f;
            }
            Vector3 ahead = BirdFlightRules.RingPoint(transform.position, position, bird.Radius, bird.Height, bird.Ahead) - position;
            Vector3 before = bird.Velocity;
            bird.Velocity = BirdFlightRules.Steer(before, ahead.normalized * _speed, _turn * dt, 4f * dt);
            bird.Root.position = position + bird.Velocity * dt;

            float climb = bird.Velocity.y / Mathf.Max(0.1f, bird.Velocity.magnitude);
            bool beats = climb > 0.15f || bird.Velocity.magnitude < _speed * 0.8f ||
                         Mathf.PerlinNoise(Time.time * 0.23f, bird.Radius) < _beating;
            Pose(bird, before, beats ? 1f : 0f, dt);
        }

        private int FreePerch()
        {
            int start = Random.Range(0, _taken.Length);
            FactionMember player = TargetRegistry.Player;
            for (int i = 0; i < _taken.Length; i++)
            {
                int perch = (start + i) % _taken.Length;
                if (_taken[perch]) continue;
                Vector3 at = _perches.GetChild(perch).position;
                if (player != null && Vector3.Distance(player.Transform.position, at) < _scare.running) continue;
                return perch;
            }
            return -1;
        }

        private void StartLanding(Bird bird, int perch)
        {
            bird.State = State.Landing;
            bird.Perch = perch;
            _taken[perch] = true;
            bird.From = bird.Root.position;
            bird.FromVelocity = bird.Velocity;
            bird.Landing = 0f;
            bird.LandingSeconds = Mathf.Max(1.5f, Vector3.Distance(bird.From, _perches.GetChild(perch).position) / LANDING_SPEED);
        }

        private void Land(Bird bird, float dt)
        {
            bird.Landing += dt / bird.LandingSeconds;
            Vector3 to = _perches.GetChild(bird.Perch).position;
            Vector3 flat = to - bird.From;
            flat.y = 0f;
            Vector3 arrive = flat.normalized * 1.2f + Vector3.down * 0.8f;
            Vector3 before = bird.Velocity;
            bird.Root.position = BirdFlightRules.Glide(bird.From, bird.FromVelocity, to, arrive, bird.LandingSeconds, bird.Landing, out bird.Velocity);
            if (bird.Landing >= 1f) { Sit(bird, bird.Perch); return; }
            Pose(bird, before, bird.Landing > 0.7f ? 1f : 0.2f, dt);
        }

        private void Pose(Bird bird, Vector3 before, float beating, float dt)
        {
            Vector3 v = bird.Velocity;
            if (v.sqrMagnitude > 0.01f)
            {
                Vector3 flatNow = new Vector3(v.x, 0f, v.z), flatBefore = new Vector3(before.x, 0f, before.z);
                float turning = dt > 0f ? Vector3.SignedAngle(flatBefore, flatNow, Vector3.up) / dt : 0f;
                bird.Bank = Mathf.Lerp(bird.Bank, Mathf.Clamp(-turning * 0.8f, -50f, 50f), 1f - Mathf.Exp(-4f * dt));
                float pitch = -Mathf.Atan2(v.y, flatNow.magnitude) * Mathf.Rad2Deg * 0.7f;
                bird.Root.rotation = Quaternion.Euler(pitch, Heading(v), bird.Bank);
            }
            bird.Flap = Mathf.MoveTowards(bird.Flap, beating, 2.5f * dt);
            bird.Phase += dt * _beats * Mathf.PI * 2f;
            float wing = DIHEDRAL + Mathf.Sin(bird.Phase) * 34f * bird.Flap;
            float hand = -DIHEDRAL * 0.6f + Mathf.Sin(bird.Phase - HAND_LAG) * 26f * bird.Flap;
            Turn(bird.Wing_L, bird.Rest_WL, bird.Axis_WL, wing);
            Turn(bird.Wing_R, bird.Rest_WR, bird.Axis_WR, -wing);
            Turn(bird.Hand_L, bird.Rest_HL, bird.Axis_HL, hand);
            Turn(bird.Hand_R, bird.Rest_HR, bird.Axis_HR, -hand);
        }

        private static void Turn(Transform bone, Quaternion rest, Vector3 axis, float degrees)
        {
            if (bone != null) bone.localRotation = Quaternion.AngleAxis(degrees, axis) * rest;
        }

        private static void Show(Bird bird, bool flying)
        {
            if (bird.Perched == null) flying = true;
            if (bird.Flying.activeSelf != flying) bird.Flying.SetActive(flying);
            if (bird.Perched != null && bird.Perched.activeSelf == flying) bird.Perched.SetActive(!flying);
        }

        private static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        private static float Between(Vector2 range) => Random.Range(range.x, Mathf.Max(range.x, range.y));

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * _height.x, _radius.x);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * _height.y, _radius.y);
            if (_perches == null) return;
            foreach (Transform perch in _perches) Gizmos.DrawSphere(perch.position, 0.12f);
        }
    }
}
