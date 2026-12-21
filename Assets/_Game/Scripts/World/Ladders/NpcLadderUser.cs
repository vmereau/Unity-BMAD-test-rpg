using Game.AI;
using Game.Animations;
using Game.Core;
using Game.Inventory;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// Lets an NPC climb <see cref="Ladder"/>s its path goes over (spec-climbable-ladders-arrival-towers), for a routine, a
    /// chase or anything else: the brain stays the only planner and waits while <see cref="IsOnLadder"/>. On
    /// <c>NPC_base Variant</c>, beside <see cref="NpcDoorUser"/>, which puts the <c>Ladder</c> area in the agent's mask while
    /// <see cref="WantsLadders"/> and leaves ladder links to this. Climbers follow each other but never pass: an end held by
    /// someone coming the other way is queued for, then left alone for a while; the player blocking the way makes it climb
    /// back. A stagger, a knockout or death knocks it off: it falls to the foot, then the reaction runs as usual.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcLadderUser : MonoBehaviour
    {
        private const string TAG = "[Ladder]";
        private const float ARRIVE_SQR = 0.0004f;
        private const float MOVED_SQR = 0.25f;      // further than this from where it was put: placed elsewhere
        private const float NEW_GOAL_SQR = 1f;      // its goal moved this far while it queued: ask for the way again

        [SerializeField] private LadderConfigSO _config;

        private enum Phase { None, Climbing, WalkingOff, Falling }

        private NavMeshAgent _agent;
        private NpcDoorUser _doors;
        private EntityHealth _health;
        private EntityStance _stance;
        private AIAnimationDriver _animationDriver;
        private EquipmentVisuals _equipmentVisuals;

        private Phase _phase;
        private LadderClimb _climb;
        private Vector3 _linkStart, _linkEnd; // the link's ends for the way it travels
        private Vector3 _foot, _top;          // the same two, by height
        private int _direction;
        private bool _goingBack;
        private Vector3 _target; // where it walks off to, or falls to
        private float _fallSpeed;
        private float _queued;
        private float _giveWayUntil;
        private Vector3 _queueGoal;
        private Vector3 _placed; // where the fall put it last frame
        private bool _handsHeld;
        private bool _warnedClips;
        private Vector3 _facing; // its climbing direction

        public bool IsOnLadder => _phase != Phase.None;
        /// <summary>Standing at a ladder's end until it is free: on the link, but free to turn and talk.</summary>
        public bool IsQueueing => _phase == Phase.None && _agent != null && _agent.isActiveAndEnabled && _agent.isOnOffMeshLink
                                  && Ladder.TryGetFromLink(_agent.currentOffMeshLinkData.owner, out _);
        /// <summary>False for a while after it gave up on a taken ladder: its paths go round, or stop short.</summary>
        public bool WantsLadders => isActiveAndEnabled && !IsGivingWay;
        /// <summary>It just gave up on a taken ladder: <see cref="AsidePoint"/> is out of the way of whoever gets off.</summary>
        public bool IsGivingWay { get; private set; }
        public Vector3 AsidePoint { get; private set; }
        public LadderConfigSO Config => _config;

        private bool IsAble => (_health == null || (!_health.IsDead && !_health.IsUnconscious))
                               && (_stance == null || !_stance.IsIncapacitated);

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _doors = GetComponent<NpcDoorUser>();
            _health = GetComponent<EntityHealth>();
            _stance = GetComponent<EntityStance>();
            _animationDriver = GetComponent<AIAnimationDriver>();
            _equipmentVisuals = GetComponentInChildren<EquipmentVisuals>(true);
            if (_doors == null) GameLog.Warn(TAG, $"{name}: no NpcDoorUser — its paths never go over ladders");
            if (_config != null) return;
            GameLog.Error(TAG, $"{name}: no LadderConfigSO — NpcLadderUser disabled");
            enabled = false;
        }

        private void OnEnable()
        {
            if (!_handsHeld) SetHandsFree(false); // switched off while climbing
        }

        private void OnDisable()
        {
            IsGivingWay = false; // NpcDoorUser's next poll puts the mask right
            if (!TryGetStandPoint(out Vector3 floor)) return;
            LeaveLadder();
            EndFall();
            // Placed by hand too: the agent can't warp while the whole NPC is being switched off (a fact hides it), and it would
            // come back hanging in the air.
            transform.position = floor;
            if (_agent != null && _agent.isActiveAndEnabled) _agent.Warp(floor);
        }

        /// <summary>While on a ladder, the floor it belongs to if it had to stand now (a save, switched off).</summary>
        public bool TryGetStandPoint(out Vector3 floor)
        {
            floor = _target;
            if (_phase == Phase.Climbing)
                floor = _climb.IsOverDeck || LadderRules.NearestEnd(transform.position.y - _foot.y, _top.y - _foot.y) == LadderEnd.Top
                    ? _top : _foot;
            return _phase != Phase.None;
        }

        /// <summary>Placed somewhere else (time skip, load): nothing to give way to any more.</summary>
        public void StopGivingWay()
        {
            if (IsGivingWay) SetGivingWay(false);
        }

        private void Update()
        {
            if (IsGivingWay && Time.time >= _giveWayUntil) SetGivingWay(false);
            switch (_phase)
            {
                case Phase.None: TryGetOn(); break;
                case Phase.Climbing: Climb(); break;
                case Phase.WalkingOff: WalkOff(); break;
                case Phase.Falling: Fall(); break;
            }
        }

        private void TryGetOn()
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnOffMeshLink || !IsAble)
            {
                _queued = 0f;
                return;
            }
            OffMeshLinkData data = _agent.currentOffMeshLinkData;
            if (!Ladder.TryGetFromLink(data.owner, out Ladder ladder)) return;
            // Told to stay (talking, swinging, watching): it doesn't climb away when the ladder comes free.
            if (_agent.isStopped)
            {
                _queued = 0f;
                return;
            }
            _facing = ladder.ClimbRotation * Vector3.forward;
            LadderEnd from = ladder.EndNearest(data.startPos);
            if (!ladder.CanGetOn(from, false))
            {
                if (_queued <= 0f) _queueGoal = _agent.destination;
                _queued += Time.deltaTime;
                if ((_agent.destination - _queueGoal).sqrMagnitude > NEW_GOAL_SQR)
                {
                    _queued = 0f;
                    WarpKeepingDestination(data.startPos); // it may not need the ladder any more
                }
                else if (_queued >= _config.npcQueueTime) TurnAway(data.startPos);
                return;
            }
            _queued = 0f;
            _linkStart = data.startPos;
            _linkEnd = data.endPos;
            _direction = from == LadderEnd.Foot ? 1 : -1;
            _foot = _direction > 0 ? _linkStart : _linkEnd;
            _top = _direction > 0 ? _linkEnd : _linkStart;
            _goingBack = false;
            _climb = new LadderClimb(ladder, transform, false, from);
            _phase = Phase.Climbing;
            SetHandsFree(true);
            GameLog.Info(TAG, $"{name} gets on {ladder.name} at the {from}");
        }

        private void Climb()
        {
            if (_climb.Ladder == null || !_climb.Ladder.isActiveAndEnabled)
            {
                // Unloaded or switched off under it: the floor below.
                StartFall(NavMesh.SamplePosition(_foot, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : _foot);
                return;
            }
            if (!IsAble)
            {
                GameLog.Info(TAG, $"{name} is knocked off {_climb.Ladder.name}");
                if (_climb.IsOverDeck) StartFall(_climb.Ladder.StandAt(LadderEnd.Top));
                else StartFall(_climb.Ladder.StandAt(LadderEnd.Foot));
                return;
            }
            if (!_agent.isActiveAndEnabled || !_agent.isOnOffMeshLink)
            {
                // Placed elsewhere mid-climb (time skip, load): that place wins.
                LeaveLadder();
                _phase = Phase.None;
                return;
            }
            _climb.Tick(_direction, Time.deltaTime);
            if (_climb.ShouldGoBack())
            {
                _direction = -_direction;
                _goingBack = !_goingBack;
                GameLog.Info(TAG, $"{name} is blocked on {_climb.Ladder.name} and climbs back");
            }
            transform.SetPositionAndRotation(_climb.Position, _climb.Rotation);
            if (_climb.IsFinished)
            {
                _target = _goingBack ? _linkStart : _linkEnd;
                LeaveLadder();
                _phase = Phase.WalkingOff;
                return;
            }
            if (_animationDriver != null && !_animationDriver.PlayClimb(_climb.Pose) && !_warnedClips)
            {
                _warnedClips = true;
                GameLog.Warn(TAG, $"{name}: climb states missing on the controller — run Tools/Characters/Build Climb Clips");
            }
        }

        // The last steps from the rungs to the link's end.
        private void WalkOff()
        {
            if (!_agent.isActiveAndEnabled || !_agent.isOnOffMeshLink || !IsAble)
            {
                _phase = Phase.None;
                if (_agent.isActiveAndEnabled && _agent.isOnOffMeshLink) WarpKeepingDestination(_target);
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, _target,
                Mathf.Max(_config.npcWalkOffSpeed, _agent.speed) * Time.deltaTime);
            if ((transform.position - _target).sqrMagnitude > ARRIVE_SQR) return;
            _phase = Phase.None;
            if (_goingBack) TurnAway(_target);
            else _agent.CompleteOffMeshLink();
        }

        private void StartFall(Vector3 floor)
        {
            transform.position = _climb.ReleasePosition;
            LeaveLadder();
            _target = floor;
            _fallSpeed = 0f;
            _placed = transform.position;
            _phase = Phase.Falling;
            // The ladder went away: the fall pose. Otherwise a stagger, knockdown or death clip is already playing.
            if (_animationDriver != null && IsAble) _animationDriver.SetFalling(true);
        }

        private void Fall()
        {
            // The ragdoll took over (it switches the agent off): physics carries the body from here. Or it was placed
            // elsewhere (time skip, load): that place wins.
            if (!_agent.enabled || (transform.position - _placed).sqrMagnitude > MOVED_SQR)
            {
                EndFall();
                return;
            }
            _fallSpeed += _config.npcDropGravity * Time.deltaTime;
            Vector3 position = transform.position;
            float y = Mathf.MoveTowards(position.y, _target.y, _fallSpeed * Time.deltaTime);
            Vector3 flat = Vector3.MoveTowards(new Vector3(position.x, 0f, position.z), new Vector3(_target.x, 0f, _target.z),
                _config.npcDropBackSpeed * Time.deltaTime);
            transform.position = _placed = new Vector3(flat.x, y, flat.z);
            if (y > _target.y) return;
            EndFall();
            WarpKeepingDestination(_target);
        }

        private void EndFall()
        {
            _phase = Phase.None;
            if (_animationDriver != null) _animationDriver.SetFalling(false);
        }

        private void LeaveLadder()
        {
            if (_climb == null) return;
            _climb.End();
            _climb = null;
            if (_animationDriver != null) _animationDriver.StopClimb();
            SetHandsFree(false);
        }

        // Unity refuses to move the weapon to another socket while the NPC is being switched off: OnEnable does it then.
        private void SetHandsFree(bool free)
        {
            _handsHeld = free;
            if (_equipmentVisuals != null && gameObject.activeInHierarchy) _equipmentVisuals.SetHandsFree(free);
        }

        // Leaves ladders alone for a while: its path is asked again without them, so whoever is on it can get off.
        private void TurnAway(Vector3 position)
        {
            _queued = 0f;
            _giveWayUntil = Time.time + _config.npcRetryTime;
            AsidePoint = FindAside(position);
            SetGivingWay(true);
            WarpKeepingDestination(position);
        }

        private void SetGivingWay(bool givingWay)
        {
            IsGivingWay = givingWay;
            if (_doors != null) _doors.RefreshMask();
        }

        // The open side of the ladder's end with most room, up to npcAsideDistance away.
        private Vector3 FindAside(Vector3 position)
        {
            Vector3 best = position;
            Vector3 side = new Vector3(_facing.z, 0f, -_facing.x);
            for (int i = 0; i < 2; i++, side = -side)
            {
                NavMesh.Raycast(position, position + side * _config.npcAsideDistance, out NavMeshHit hit, _agent.areaMask);
                if ((hit.position - position).sqrMagnitude > (best - position).sqrMagnitude + 0.01f) best = hit.position;
            }
            return best;
        }

        // Warp clears the path, which the brain would read as "arrived": ask for the same destination again. A body stays
        // where it landed: its agent could not be stopped on the link, and would drag it along its old way.
        private void WarpKeepingDestination(Vector3 position)
        {
            Vector3 destination = _agent.destination;
            bool hadPath = _agent.hasPath || _agent.pathPending;
            bool stopped = _agent.isOnNavMesh && _agent.isStopped;
            if (!_agent.Warp(position)) return;
            if (_health != null && (_health.IsDead || _health.IsUnconscious))
            {
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                return;
            }
            if (!_agent.isOnNavMesh) return;
            if (hadPath) _agent.SetDestination(destination);
            _agent.isStopped = stopped;
        }
    }
}
