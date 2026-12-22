using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    /// <summary>What a climber's animator shows this frame.</summary>
    public readonly struct LadderPose
    {
        /// <summary>True: the step-off clip (last loops and step). False: the climb loop.</summary>
        public readonly bool OnTopClip;
        /// <summary>Normalized times of both clips: while one blends into the other, both have to follow the climber.</summary>
        public readonly float LoopTime, TopTime;
        public readonly float Blend;
        public LadderPose(bool onTopClip, float loopTime, float topTime, float blend)
        {
            OnTopClip = onTopClip;
            LoopTime = loopTime;
            TopTime = topTime;
            Blend = blend;
        }
    }

    /// <summary>
    /// One climb, from getting on to stepping off, for the player (<c>PlayerClimbing</c>) or an NPC (<c>NpcLadderUser</c>).
    /// The owner calls <see cref="Tick"/> with the wanted direction and copies <see cref="Position"/> /
    /// <see cref="Rotation"/> to the body. It is on the ladder's climber list from its creation until
    /// <see cref="End"/>, which the owner must call.
    /// </summary>
    public sealed class LadderClimb
    {
        private enum Stage { GettingOn, Climbing, TopStep, Finished }

        private static readonly List<LadderRules.Climber> _others = new List<LadderRules.Climber>();

        private readonly LadderConfigSO _config;
        private readonly bool _fromTop;
        private readonly Vector3 _startPosition;
        private readonly Quaternion _startRotation;
        private readonly float _mountTime;
        private Stage _stage;
        private float _mount;
        private float _topStep; // 0 on the ladder, 1 standing on the deck

        public Ladder Ladder { get; }
        public Transform Body { get; }
        public bool IsPlayer { get; }
        /// <summary>Feet above the ladder's foot, before the step onto the deck.</summary>
        public float Height { get; private set; }
        /// <summary>+1 up, -1 down: the last way it moved (kept while hanging still).</summary>
        public int Direction { get; private set; }
        /// <summary>Seconds spent wanting to move and held up by another climber.</summary>
        public float StuckSeconds { get; private set; }
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public bool IsFinished => _stage == Stage.Finished;
        /// <summary>End it stepped off at, once <see cref="IsFinished"/>.</summary>
        public LadderEnd FinishedAt { get; private set; }
        /// <summary>On the deck's side of the step: let go here and it stands on the deck, not in the hatch.</summary>
        public bool IsOverDeck => _topStep > 0.6f;
        /// <summary>Where a body that lets go now belongs: on the deck once over it, else on the climbing side of the rungs.</summary>
        public Vector3 ReleasePosition => Ladder == null ? Position
            : IsOverDeck ? Ladder.TopStand
            : _stage == Stage.GettingOn ? Position
            : Ladder.PointAt(Height, 0f);
        /// <summary>Hanging on the rungs: the short moves on and off run to their end.</summary>
        public bool CanLetGo => _stage == Stage.Climbing;
        /// <summary>End it is making for.</summary>
        public LadderEnd HeadingFor => Direction > 0 ? LadderEnd.Top : LadderEnd.Foot;
        /// <summary>
        /// Height for spacing. Stepping off onto the deck it leaves the top free little by little; coming down from it, it
        /// holds the top from the start, or whoever climbs up would move into its place.
        /// </summary>
        public float SpacingHeight => Direction > 0 ? Height + _topStep * _config.climberGap : Height;
        /// <summary>The player hanging still on the rungs.</summary>
        public bool IsParked { get; private set; }

        public LadderPose Pose
        {
            get
            {
                float top = Ladder != null ? Ladder.TopHeight : Height;
                return new LadderPose(_topStep > 0f || _stage == Stage.TopStep || Height > top - _config.approachHeight,
                    LadderRules.LoopPhase(Height, top, _config.loopHeight),
                    LadderRules.TopClipTime(Height, top, _topStep, _config.approachHeight, _config.approachShare), _config.clipBlend);
            }
        }

        public LadderClimb(Ladder ladder, Transform body, bool isPlayer, LadderEnd from)
        {
            Ladder = ladder;
            Body = body;
            IsPlayer = isPlayer;
            _config = ladder.Config;
            _fromTop = from == LadderEnd.Top;
            _startPosition = body.position;
            _startRotation = body.rotation;
            _stage = Stage.GettingOn;
            Direction = _fromTop ? -1 : 1;
            Height = _fromTop ? ladder.TopHeight : 0f;
            _topStep = _fromTop ? 1f : 0f;
            _mountTime = Mathf.Max(_config.mountTime,
                Vector3.Distance(_startPosition, ladder.PointAt(Height, _topStep)) / _config.mountSpeed);
            Position = _startPosition;
            Rotation = _startRotation;
            ladder.Add(this);
        }

        /// <summary>
        /// One frame. <paramref name="input"/> -1..1 = down..up (an NPC always asks for its own direction). Getting on and the
        /// top step run by themselves.
        /// </summary>
        public void Tick(float input, float deltaTime)
        {
            if (Ladder == null || _stage == Stage.Finished) return;
            switch (_stage)
            {
                case Stage.GettingOn:
                    _mount = Mathf.MoveTowards(_mount, 1f, deltaTime / _mountTime);
                    float ease = Mathf.SmoothStep(0f, 1f, _mount);
                    Position = Vector3.Lerp(_startPosition, Ladder.PointAt(Height, _topStep), ease);
                    Rotation = Quaternion.Slerp(_startRotation, Ladder.ClimbRotation, ease);
                    if (_mount >= 1f) _stage = _fromTop ? Stage.TopStep : Stage.Climbing;
                    return;

                case Stage.TopStep:
                    _topStep = Mathf.MoveTowards(_topStep, Direction > 0 ? 1f : 0f, deltaTime / _config.topStepTime);
                    if (Direction > 0 && _topStep >= 1f) Finish(LadderEnd.Top);
                    else if (Direction < 0 && _topStep <= 0f) _stage = Stage.Climbing;
                    break;

                case Stage.Climbing:
                    Climb(input, deltaTime);
                    break;
            }
            Position = Ladder.PointAt(Height, _topStep);
            Rotation = Ladder.ClimbRotation;
        }

        private void Climb(float input, float deltaTime)
        {
            IsParked = IsPlayer && Mathf.Abs(input) < 0.1f;
            if (Mathf.Abs(input) < 0.1f)
            {
                StuckSeconds = 0f;
                return;
            }
            Direction = input > 0f ? 1 : -1;
            float speed = Direction > 0 ? _config.climbUpSpeed : _config.climbDownSpeed;
            Ladder.CollectOthers(this, _others);
            float next = LadderRules.Advance(Height, input * speed * deltaTime, _config.climberGap, _others);
            StuckSeconds = Mathf.Approximately(next, Height) ? StuckSeconds + deltaTime : 0f;
            Height = Mathf.Clamp(next, 0f, Ladder.TopHeight);
            if (Direction > 0 && Height >= Ladder.TopHeight) { StuckSeconds = 0f; _stage = Stage.TopStep; }
            else if (Direction < 0 && Height <= 0f) Finish(LadderEnd.Foot);
        }

        /// <summary>Someone else is on the ladder below this climber.</summary>
        public bool IsAboveAnother()
        {
            if (Ladder == null) return false;
            Ladder.CollectOthers(this, _others);
            for (int i = 0; i < _others.Count; i++)
                if (_others[i].Height < Height) return true;
            return false;
        }

        /// <summary>True when an NPC on this climb should turn round (<see cref="LadderRules.ShouldGoBack"/>).</summary>
        public bool ShouldGoBack()
        {
            if (_stage != Stage.Climbing || Ladder == null) return false;
            Ladder.CollectOthers(this, _others);
            return LadderRules.ShouldGoBack(Height, Direction, StuckSeconds, _config.npcBlockedTime, _others);
        }

        private void Finish(LadderEnd end)
        {
            FinishedAt = end;
            _stage = Stage.Finished;
        }

        /// <summary>Takes the climber off the ladder's list (stepped off, let go, knocked off, ladder unloaded).</summary>
        public void End()
        {
            _stage = Stage.Finished;
            if (!ReferenceEquals(Ladder, null)) Ladder.Remove(this);
        }
    }
}
