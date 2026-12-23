using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// The short walk to a ladder's end before the climb (spec-ladder-walk-up): follows the corners it is given, then turns to
    /// face the rungs. Plain logic, horizontal only: the owner (<c>PlayerClimbing</c>) moves the body the way
    /// <see cref="Tick"/> says and tells it where the body got to.
    /// </summary>
    public sealed class LadderApproach
    {
        public enum State { Walking, Turning, Arrived, Blocked }

        private readonly LadderConfigSO _config;
        private readonly Vector3[] _corners;
        private readonly Vector3 _facing;
        private int _next;
        private float _bestLeft = float.MaxValue;
        private float _still; // seconds without progress, then seconds spent turning
        private float _walked; // seconds

        public Ladder Ladder { get; }
        public LadderEnd End { get; }

        /// <summary>Unit direction to walk this frame, zero while turning.</summary>
        public Vector3 Direction { get; private set; }
        /// <summary>Metres to the next corner: a step longer than this would overshoot it.</summary>
        public float StepLimit { get; private set; }
        /// <summary>Where to look: the way it walks, then the rungs.</summary>
        public Vector3 Facing { get; private set; }

        /// <param name="corners">Points to walk through, the last one being where the climb starts. Not copied.</param>
        public LadderApproach(Ladder ladder, LadderEnd end, Vector3[] corners)
        {
            Ladder = ladder;
            End = end;
            _config = ladder.Config;
            _corners = corners;
            _facing = ladder.ClimbRotation * Vector3.forward;
            Facing = _facing;
        }

        /// <summary>One frame, from where the body stands and looks now.</summary>
        public State Tick(Vector3 position, Vector3 forward, float deltaTime)
        {
            Direction = Vector3.zero;
            StepLimit = 0f;
            Facing = _facing;
            while (_next < _corners.Length && Flat(_corners[_next] - position).magnitude <= _config.walkUpArriveDistance)
            {
                _next++;
                _still = 0f;
            }
            if (_next >= _corners.Length) return Turn(forward, deltaTime);

            if ((_walked += deltaTime) >= _config.walkUpLongestTime) return State.Blocked;
            float left = Left(position);
            if (left < _bestLeft - _config.walkUpLeastProgress)
            {
                _bestLeft = left;
                _still = 0f;
            }
            else if ((_still += deltaTime) >= _config.walkUpBlockedTime) return State.Blocked;

            Vector3 toCorner = Flat(_corners[_next] - position);
            StepLimit = toCorner.magnitude;
            Direction = toCorner / StepLimit;
            Facing = Direction;
            return State.Walking;
        }

        // A turn that takes too long ends anyway: getting on covers what is left of it.
        private State Turn(Vector3 forward, float deltaTime)
        {
            if (Vector3.Angle(Flat(forward), _facing) <= _config.walkUpFacingAngle) return State.Arrived;
            _still += deltaTime;
            return _still >= _config.walkUpBlockedTime ? State.Arrived : State.Turning;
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
