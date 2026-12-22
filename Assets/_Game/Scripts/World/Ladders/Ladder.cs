using System.Collections.Generic;
using Game.AI;
using Game.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// A ladder the player climbs (<c>PlayerClimbing</c>) and humanoid NPCs path over (<c>NpcLadderUser</c>) —
    /// spec-climbable-ladders-arrival-towers. The transform is the middle of the rungs at floor level, its forward the way a
    /// climber faces: he climbs at <c>LadderConfigSO.bodyDistance</c> behind it and steps off forward, over the rungs' plane,
    /// onto the deck <see cref="Height"/> above. In <c>Start</c> it builds a bidirectional <see cref="NavMeshLink"/> in area
    /// <c>Ladder</c> between the two ends. Stateless, not saved. Setup: <c>Scripts/World/Ladders/CLAUDE.md</c>.
    /// </summary>
    public class Ladder : MonoBehaviour, IInteractable
    {
        private const string TAG = "[Ladder]";
        public const string NAV_AREA = "Ladder";
        private const float LINK_SAMPLE_RADIUS = 0.6f;

        [SerializeField] private string _nameTag = "Ladder";
        [SerializeField] private string _upPrompt = "Climb up";
        [SerializeField] private string _downPrompt = "Climb down";
        [Tooltip("Height (m) of the deck above this transform.")]
        [Min(1f)] [SerializeField] private float _height = 4f;
        [Tooltip("Where an NPC starts and ends at the foot: metres behind the rungs, on open floor.")]
        [Min(0.3f)] [SerializeField] private float _footStandDistance = 0.8f;
        [Tooltip("What it looks like, nothing else. Pick another one and the mesh follows. Empty = the model it stands in has its own.")]
        [SerializeField] private LadderSkinSO _skin;
        [SerializeField] private LadderConfigSO _config;
        [SerializeField] private GameEventSO_LadderRequest _onLadderRequested;

        private static readonly List<Ladder> _active = new List<Ladder>();
        private static readonly List<LadderRules.Climber> _scratch = new List<LadderRules.Climber>();
        private static int _navArea = -2;

        private readonly List<LadderClimb> _climbs = new List<LadderClimb>();
        private NavMeshLink _link;
        private Vector3 _footOnMesh, _topOnMesh; // the link's ends, once built

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _active.Clear();
            _navArea = -2;
        }

        /// <summary>NavMesh area of every ladder link; -1 (error logged once) when ProjectSettings lacks it.</summary>
        public static int NavArea
        {
            get
            {
                if (_navArea != -2) return _navArea;
                _navArea = NavMesh.GetAreaFromName(NAV_AREA);
                if (_navArea < 0) GameLog.Error(TAG, $"NavMesh area '{NAV_AREA}' missing from ProjectSettings/NavMeshAreas — NPCs can't use ladders");
                return _navArea;
            }
        }

        public LadderConfigSO Config => _config;
        public float Height => _height;
        public LadderSkinSO Skin => _skin;
        /// <summary>Feet height at which the step onto the deck starts.</summary>
        public float TopHeight => Mathf.Max(0f, _height - _config.topStepRise);
        public Quaternion ClimbRotation => Quaternion.LookRotation(Flat(transform.forward), Vector3.up);

        // --- Interaction (player) ---

        private LadderEnd PlayerEnd
        {
            get
            {
                FactionMember player = TargetRegistry.Player;
                return player == null ? LadderEnd.Foot
                    : LadderRules.NearestEnd(player.transform.position.y - transform.position.y, _height);
            }
        }

        public string InteractPrompt => PlayerEnd == LadderEnd.Top ? _downPrompt : _upPrompt;
        public string NameTag => _nameTag;
        public bool CanInteract => _config != null && _onLadderRequested != null && isActiveAndEnabled;
        public string DisabledReason => _config == null || CanGetOn(PlayerEnd, true) ? string.Empty : "Someone is on it";

        public void Interact()
        {
            if (!CanInteract) return;
            _onLadderRequested.Raise(new LadderRequestData { ladder = this, end = PlayerEnd });
        }

        // --- Lifecycle ---

        private void Awake()
        {
            if (_config == null) GameLog.Error(TAG, $"{name}: no LadderConfigSO — nobody can climb it");
            if (_onLadderRequested == null) GameLog.Warn(TAG, $"{name}: no ladder event — the player can't climb it");
        }

        private void OnEnable()
        {
            _active.Add(this);
            if (_link != null) _link.enabled = true;
        }

        // Unloaded or switched off with climbers on it: they see it (their Ladder is gone or inactive) and let go.
        private void OnDisable()
        {
            _active.Remove(this);
            if (_link != null) _link.enabled = false;
        }

        private void Start()
        {
            if (_config != null && NavArea >= 0) BuildLink();
        }

        private void BuildLink()
        {
            if (!TrySample(FootStand, out Vector3 foot) || !TrySample(TopStand, out Vector3 top))
            {
                GameLog.Warn(TAG, $"{name}: no NavMesh at the foot or on the deck — no link, NPCs can't climb it (rebake?)");
                return;
            }
            var holder = new GameObject("NavLink");
            holder.transform.SetParent(transform, false);
            holder.transform.SetPositionAndRotation(foot, Quaternion.identity);
            _link = holder.AddComponent<NavMeshLink>();
            _link.agentTypeID = 0; // Humanoid, the project's only agent type
            _link.bidirectional = true;
            _link.autoUpdate = false;
            _link.width = 0f;
            _link.costModifier = _config.npcPathCost;
            _link.area = NavArea;
            _link.startPoint = Vector3.zero;
            _link.endPoint = top - foot;
            _footOnMesh = foot;
            _topOnMesh = top;
        }

        private static bool TrySample(Vector3 point, out Vector3 onMesh)
        {
            bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, LINK_SAMPLE_RADIUS, NavMesh.AllAreas);
            onMesh = found ? hit.position : point;
            return found;
        }

        /// <summary>The ladder an agent's current off-mesh link belongs to.</summary>
        public static bool TryGetFromLink(Object owner, out Ladder ladder)
        {
            ladder = null;
            if (owner == null) return false;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i]._link == owner) { ladder = _active[i]; return true; }
            return false;
        }

        // --- Geometry ---

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        /// <summary>Climber's root at a height, <paramref name="topStep"/> (0..1) of the way through the step onto the deck.</summary>
        public Vector3 PointAt(float height, float topStep)
        {
            LadderRules.TopStep(topStep, out float rise, out float forward);
            Vector3 facing = Flat(transform.forward);
            return transform.position + facing * (_config.topStepForward * forward - _config.bodyDistance)
                                      + Vector3.up * (height + (_height - TopHeight) * rise);
        }

        /// <summary>Open floor behind the rungs.</summary>
        public Vector3 FootStand => transform.position - Flat(transform.forward) * _footStandDistance;
        /// <summary>Where the step-off ends, on the deck.</summary>
        public Vector3 TopStand => PointAt(TopHeight, 1f);
        /// <summary>Standing spot at an end; on the NavMesh once the link exists.</summary>
        public Vector3 StandAt(LadderEnd end) => _link != null
            ? (end == LadderEnd.Top ? _topOnMesh : _footOnMesh)
            : (end == LadderEnd.Top ? TopStand : FootStand);

        /// <summary>The end a crossing that starts at <paramref name="point"/> starts from.</summary>
        public LadderEnd EndNearest(Vector3 point) => LadderRules.NearestEnd(point.y - transform.position.y, _height);

        // --- Climbers ---

        public bool CanGetOn(LadderEnd end, bool isPlayer)
        {
            CollectOthers(null, _scratch);
            return LadderRules.CanGetOn(end, isPlayer, TopHeight, _config.climberGap, _scratch);
        }

        internal void Add(LadderClimb climb) => _climbs.Add(climb);
        internal void Remove(LadderClimb climb) => _climbs.Remove(climb);

        internal void CollectOthers(LadderClimb self, List<LadderRules.Climber> into)
        {
            into.Clear();
            for (int i = _climbs.Count - 1; i >= 0; i--)
            {
                LadderClimb climb = _climbs[i];
                if (climb.Body == null) { _climbs.RemoveAt(i); continue; } // destroyed without letting go
                if (climb != self) into.Add(new LadderRules.Climber(climb.SpacingHeight, climb.Direction, climb.IsParked));
            }
        }

        /// <summary>
        /// Where <paramref name="chaser"/> should go for <paramref name="target"/>: the end the target is making for while it
        /// is on a ladder (mid-ladder there is no NavMesh to path to), else its own position. A chaser that can't take the
        /// ladder (a monster, no link, giving way) waits at its own end of it: a path to the deck without the ladder would
        /// run to the reachable point nearest the deck, wherever that is.
        /// </summary>
        /// <param name="climber">The chaser's <see cref="NpcLadderUser"/>, null when it can't climb.</param>
        public static Vector3 ChasePoint(Transform target, Transform chaser, NpcLadderUser climber)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                List<LadderClimb> climbs = _active[i]._climbs;
                for (int c = 0; c < climbs.Count; c++)
                    if (climbs[c].Body == target) return _active[i].EndFor(climbs[c].HeadingFor, chaser, climber);
            }
            return StandingPoint(target.position, chaser, climber);
        }

        /// <summary>Same for a remembered spot (last seen position): one in mid-ladder becomes the nearest end.</summary>
        public static Vector3 ChasePoint(Vector3 point, Transform chaser, NpcLadderUser climber)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                Ladder ladder = _active[i];
                if (ladder._config == null) continue;
                Vector3 offset = point - ladder.PointAt(0f, 0f);
                if (offset.x * offset.x + offset.z * offset.z > 0.25f || offset.y < 0.5f || offset.y > ladder._height) continue;
                return ladder.EndFor(LadderRules.NearestEnd(offset.y, ladder._height), chaser, climber);
            }
            return StandingPoint(point, chaser, climber);
        }

        private bool CanTake(NpcLadderUser climber) => _link != null && climber != null && climber.WantsLadders;

        // The end wanted, or the chaser's own side of it when it can't take the ladder.
        private Vector3 EndFor(LadderEnd wanted, Transform chaser, NpcLadderUser climber)
        {
            LadderEnd own = EndNearest(chaser.position);
            if (own == wanted || CanTake(climber)) return StandAt(wanted);
            return climber != null && climber.IsGivingWay ? climber.AsidePoint : StandAt(own);
        }

        private static Vector3 StandingPoint(Vector3 point, Transform chaser, NpcLadderUser climber)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                Ladder ladder = _active[i];
                if (ladder._config == null || ladder.CanTake(climber)
                    || !LadderRules.IsOtherLevel(point.y, chaser.position.y, ladder._config.otherLevelHeight)) continue;
                LadderEnd end = ladder.EndNearest(point);
                if ((ladder.StandAt(end) - point).sqrMagnitude > ladder._config.waitBelowRadius * ladder._config.waitBelowRadius) continue;
                return ladder.EndFor(end, chaser, climber);
            }
            return point;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_config == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(PointAt(0f, 0f), PointAt(TopHeight, 0f));
            Gizmos.DrawLine(PointAt(TopHeight, 0f), TopStand);
            Gizmos.DrawWireSphere(FootStand, 0.15f);
            Gizmos.DrawWireSphere(TopStand, 0.15f);
        }
#endif
    }
}
