using System;
using UnityEngine;

namespace Game.World
{
    /// <summary>Tuning of a <see cref="WalkUp"/>.</summary>
    [Serializable]
    public struct WalkUpSettings
    {
        [Tooltip("Longest walk (m). Further, or with no path, there is no walk.")]
        [Min(0f)] public float longest;
        [Tooltip("Metres from a point of the walk that count as there.")]
        [Min(0.02f)] public float arriveDistance;
        [Tooltip("Degrees off the final facing that count as turned.")]
        [Range(1f, 90f)] public float facingAngle;
        [Tooltip("Seconds without getting closer before the walk counts as blocked.")]
        [Min(0.1f)] public float blockedTime;
        [Tooltip("Metres that count as getting closer.")]
        [Min(0.01f)] public float leastProgress;
        [Tooltip("Longest the walk may take in all (s), then it counts as blocked too.")]
        [Min(0.5f)] public float longestTime;
    }

    /// <summary>
    /// The short walk to something before using it (a ladder's end, a door, a seat): follows the corners it is given, then
    /// turns to a facing. Plain logic, horizontal only: the owner (<c>PlayerWalkUp</c>) moves the body the way
    /// <see cref="Tick"/> says and tells it where the body got to.
    /// </summary>
    public class WalkUp
    {
        public enum State { Walking, Turning, Arrived, Blocked }

        private readonly WalkUpSettings _settings;
        private readonly Vector3[] _corners;
        private readonly Vector3 _facing;
        private int _next;
        private float _bestLeft = float.MaxValue;
        private float _still; // seconds without progress, then seconds spent turning
        private float _walked; // seconds

        /// <summary>Unit direction to walk this frame, zero while turning.</summary>
        public Vector3 Direction { get; private set; }
        /// <summary>Metres to the next corner: a step longer than this would overshoot it.</summary>
        public float StepLimit { get; private set; }
        /// <summary>Where to look: the way it walks, then the final facing.</summary>
        public Vector3 Facing { get; private set; }

        /// <param name="corners">Points to walk through, the last one being the end. Not copied.</param>
        public WalkUp(Vector3[] corners, Vector3 facing, WalkUpSettings settings)
        {
            _settings = settings;
            _corners = corners;
            _facing = Flat(facing).normalized;
            Facing = _facing;
        }

        /// <summary>One frame, from where the body stands and looks now.</summary>
        public State Tick(Vector3 position, Vector3 forward, float deltaTime)
        {
            Direction = Vector3.zero;
            StepLimit = 0f;
            Facing = _facing;
            while (_next < _corners.Length && Flat(_corners[_next] - position).magnitude <= _settings.arriveDistance)
            {
                _next++;
                _still = 0f;
            }
            if (_next >= _corners.Length) return Turn(forward, deltaTime);

            if ((_walked += deltaTime) >= _settings.longestTime) return State.Blocked;
            float left = Left(position);
            if (left < _bestLeft - _settings.leastProgress)
            {
                _bestLeft = left;
                _still = 0f;
            }
            else if ((_still += deltaTime) >= _settings.blockedTime) return State.Blocked;

            Vector3 toCorner = Flat(_corners[_next] - position);
            StepLimit = toCorner.magnitude;
            Direction = toCorner / StepLimit;
            Facing = Direction;
            return State.Walking;
        }

        // A turn that takes too long ends anyway: what follows covers what is left of it.
        private State Turn(Vector3 forward, float deltaTime)
        {
            if (Vector3.Angle(Flat(forward), _facing) <= _settings.facingAngle) return State.Arrived;
            _still += deltaTime;
            return _still >= _settings.blockedTime ? State.Arrived : State.Turning;
        }

        private float Left(Vector3 position)
        {
            float left = Flat(_corners[_next] - position).magnitude;
            for (int i = _next + 1; i < _corners.Length; i++) left += Flat(_corners[i] - _corners[i - 1]).magnitude;
            return left;
        }

        /// <summary>Horizontal length of a walk from <paramref name="from"/> through every corner.</summary>
        public static float Length(Vector3 from, Vector3[] corners)
        {
            float length = 0f;
            for (int i = 0; i < corners.Length; i++) length += Flat(corners[i] - (i == 0 ? from : corners[i - 1])).magnitude;
            return length;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
