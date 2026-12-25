using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Doors that open and shut by the world clock (the tithe barn's cart doors). Nobody uses them: they swing when the hour
    /// comes, and stand right at once after a sleep skip or a load. Region scenes can't reference Core, so it polls
    /// <see cref="GameClock.Active"/>. They wait while anyone stands in the doorway or in the leaves' way. Without a clock they
    /// stay as they were built (open). Not saved: the hour says how they stand.
    /// </summary>
    public class ClockDoors : MonoBehaviour
    {
        private const string TAG = "[ClockDoors]";
        private const float LOOK_AHEAD = 0.04f;   // of the whole swing
        private const float BODY_RADIUS = 0.35f, BODY_HEIGHT = 1.8f;
        private const double SKIP_SECONDS = 600d;      // game time jumping by more than this between two frames is a skip or a load
        private const float RECHECK_SECONDS = 0.5f;

        [System.Serializable]
        public struct Leaf
        {
            [Tooltip("Turns about its own Y; its origin is on the hinge.")]
            public Transform hinge;
            [Tooltip("Local yaw when the doors stand open; shut is 0. Its sign says which way the leaf swings.")]
            public float openYaw;
        }

        [SerializeField] private Leaf[] _leaves;
        [Tooltip("Hour the doors open, and hour they shut (0-24, may run over midnight).")]
        [SerializeField] private float _openHour = 6f;
        [SerializeField] private float _shutHour = 20f;
        [SerializeField] private float _swingSeconds = 3f;
        [Tooltip("Shown only while the doors are shut (the bar across them), and only while they are not.")]
        [SerializeField] private GameObject[] _shownShut;
        [SerializeField] private GameObject[] _shownOpen;
        [Tooltip("Carves the doorway out of the NavMesh while the doors are shut.")]
        [SerializeField] private UnityEngine.AI.NavMeshObstacle _obstacle;
        [Tooltip("The doorway, a box in this object's frame: nobody may stand in it while the leaves move. Their own way is checked too.")]
        [SerializeField] private Vector3 _clearCentre;
        [SerializeField] private Vector3 _clearSize = Vector3.one;

        private BoxCollider[] _boxes;      // one per leaf, null when it has none
        private System.Predicate<Vector3> _inDoorway, _inLeavesWay;   // cached: asked every frame of a swing
        private float _askedLevel;
        private bool _barred = true;        // the bar's own state, set by the first Pose
        private float _level = 1f;          // 0 shut, 1 open
        private bool _open = true;
        private double _lastNow = double.NaN;
        private float _nextCheck;
        private bool _loggedNoClock;

        /// <summary>True once the leaves stand (or are swinging) open.</summary>
        public bool IsOpen => _open;

        /// <summary>Pure: whether the doors stand open at <paramref name="hour"/>. Equal hours mean always open.</summary>
        public static bool ShouldBeOpen(float hour, float openHour, float shutHour)
        {
            if (Mathf.Approximately(openHour, shutHour)) return true;
            return openHour < shutHour ? hour >= openHour && hour < shutHour : hour >= openHour || hour < shutHour;
        }

        /// <summary>Pure: whether the clock jumped between two frames (sleep, wait, load) rather than ran.</summary>
        public static bool Jumped(double before, double now) => double.IsNaN(before) || now < before || now - before > SKIP_SECONDS;

        /// <summary>Pure: a leaf's local yaw at <paramref name="level"/> (0 shut, 1 open), easing at both ends.</summary>
        public static float YawAt(float level, float openYaw) => openYaw * Mathf.SmoothStep(0f, 1f, level);

        private void Awake()
        {
            bool complete = _leaves != null && _leaves.Length > 0 && _swingSeconds > 0f;
            if (complete)
                foreach (Leaf leaf in _leaves)
                    if (leaf.hinge == null) complete = false;
            if (!complete)
            {
                GameLog.Error(TAG, $"{name}: needs its leaves with their hinges and a swing time — disabled.");
                enabled = false;
                return;
            }
            _boxes = new BoxCollider[_leaves.Length];
            for (int i = 0; i < _leaves.Length; i++) _boxes[i] = _leaves[i].hinge.GetComponentInChildren<BoxCollider>();
            _inDoorway = InDoorway;
            _inLeavesWay = InLeavesWay;
            Pose(1f);
            Settle(true);
        }

        private void Update()
        {
            GameClock clock = GameClock.Active;
            if (clock == null)
            {
                if (!_loggedNoClock) GameLog.Info(TAG, $"{name}: no GameClock loaded — staying open");
                _loggedNoClock = true;
                return;
            }
            // The player is put back in place only after the region's first frames: decide with them there.
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) return;
            bool jumped = Jumped(_lastNow, clock.Now);
            _lastNow = clock.Now;

            bool open = ShouldBeOpen(DayNightMath.HourOfDay(clock.Now), _openHour, _shutHour);
            if (open != _open && (jumped || Time.time >= _nextCheck))
            {
                _nextCheck = Time.time + RECHECK_SECONDS;
                if (IsClear() && (!jumped || LeavesFree(open ? 1f : 0f)))
                {
                    _open = open;
                    if (jumped) Pose(open ? 1f : 0f);
                    Settle(open);
                }
            }

            // Somebody who steps into the doorway, or in a leaf's way, while they swing holds them where they are.
            float target = _open ? 1f : 0f;
            if (Mathf.Approximately(_level, target)) return;
            if (IsClear() && LeavesFree(Mathf.MoveTowards(_level, target, LOOK_AHEAD))) Pose(Mathf.MoveTowards(_level, target, Time.deltaTime / _swingSeconds));
        }

        private bool IsClear() => !NpcDoorUser.AnyoneWhere(_inDoorway);

        // Whether every leaf could stand at that level without touching anyone.
        private bool LeavesFree(float level)
        {
            _askedLevel = level;
            return !NpcDoorUser.AnyoneWhere(_inLeavesWay);
        }

        private bool InDoorway(Vector3 feet) => Touches(transform.InverseTransformPoint(feet), _clearCentre, _clearSize);

        private bool InLeavesWay(Vector3 feet)
        {
            for (int i = 0; i < _leaves.Length; i++)
            {
                BoxCollider box = _boxes[i];
                if (box == null) continue;
                Transform hinge = _leaves[i].hinge;
                Quaternion there = hinge.parent.rotation * Quaternion.Euler(0f, YawAt(_askedLevel, _leaves[i].openYaw), 0f);
                Vector3 local = Quaternion.Inverse(there) * (feet - hinge.position);
                if (Touches(local, box.transform.localPosition + box.center, box.size)) return true;
            }
            return false;
        }

        /// <summary>Pure: whether a body standing at <paramref name="feet"/> touches a box, both in the box's frame.</summary>
        public static bool Touches(Vector3 feet, Vector3 centre, Vector3 size)
        {
            Vector3 from = feet - centre, half = size * 0.5f;
            if (from.y > half.y || from.y + BODY_HEIGHT < -half.y) return false;
            float x = Mathf.Max(0f, Mathf.Abs(from.x) - half.x), z = Mathf.Max(0f, Mathf.Abs(from.z) - half.z);
            return x * x + z * z < BODY_RADIUS * BODY_RADIUS;
        }

        private void Pose(float level)
        {
            _level = level;
            for (int i = 0; i < _leaves.Length; i++) _leaves[i].hinge.localRotation = Quaternion.Euler(0f, YawAt(level, _leaves[i].openYaw), 0f);
            bool barred = level <= 0f;   // the bar goes across once the leaves are shut, and off before they move
            if (barred == _barred) return;
            _barred = barred;
            Show(_shownShut, barred);
            Show(_shownOpen, !barred);
        }

        // The doorway's obstacle goes with the decision, not with the swing: nobody paths into closing doors.
        private void Settle(bool open)
        {
            if (_obstacle != null) _obstacle.enabled = !open;
        }

        private static void Show(GameObject[] objects, bool on)
        {
            if (objects == null) return;
            foreach (GameObject target in objects)
                if (target != null) target.SetActive(on);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(_clearCentre, _clearSize);
        }
    }
}
