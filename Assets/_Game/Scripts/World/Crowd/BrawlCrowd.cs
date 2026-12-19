using System.Collections.Generic;
using Game.AI;
using Game.Combat;
using Game.Core;
using Game.NPC;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// The crowd of a brawl (spec-camp-brawl-response): while the player brawls anyone outside a solo fight (the arena has
    /// its own <see cref="ArenaCrowd"/>), free NPCs within <c>pickRadius</c> of him leave their routines, stand on a ring
    /// around him (it follows him when he moves), watch with crowd clips and react to the fight with lines and clips; a
    /// short while after the last opponent leaves the fight they go back; a man the fight leaves behind (beyond
    /// <c>pickRadius</c>) goes back at once. Spectators never join the player's fight (spectating flag) and a man who
    /// would (a defender, the player's friend) is never taken. One per region scene (StartingTown
    /// root <c>AreaRules</c>). Runtime only: after a load, the re-engaged brawl gathers a new crowd.
    /// </summary>
    public class BrawlCrowd : MonoBehaviour
    {
        private const string TAG = "[BrawlCrowd]";
        private const float POLL_INTERVAL = 0.5f;
        private const float NAVMESH_SAMPLE = 1.5f;
        private const float RESEND_DISTANCE = 0.5f;
        private const float MAX_SPOT_RISE = 2f; // a ring point snapped to another level (deck vs cellar) is refused
        private static readonly float[] RING_RADII = { 1f, 0.67f, 1.33f };
        private static readonly float[] RING_OFFSETS = { 0f, 25f, -25f, 50f, -50f };

        [Tooltip("How the brawl crowd is picked, stands and reacts (Data/Crowds/Crowd_*; no spectator list).")]
        [SerializeField] private CrowdSO _crowd;
        [Tooltip("Listened to while a brawl runs: hits, kicks and parries between the player and his opponents.")]
        [SerializeField] private GameEventSO_CombatImpact _onCombatImpact;

        private readonly List<EntityBrain> _opponents = new();
        private readonly HashSet<FactionMember> _opponentMembers = new();
        private readonly HashSet<EntityBrain> _seen = new();
        private readonly HashSet<EntityBrain> _downed = new();
        private readonly List<Transform> _spotPool = new();
        private readonly List<float> _angles = new();
        private readonly List<EntityBrain> _candidates = new();
        private CrowdGathering _gathering;
        private bool _valid;
        private bool _active;
        private bool _lingering;
        private bool _startReacted;
        private bool _lossReacted;
        private bool _winPending;
        private System.Comparison<EntityBrain> _byDistance;
        private float _lingerEnd;
        private float _nextPoll;
        private Vector3 _center;

        /// <summary>True from the brawl's start until the crowd goes home (the linger included). <see cref="Spectators"/> may be empty.</summary>
        public bool IsGathered => _active;

        /// <summary>The men watching now (story 3 turns them into witnesses).</summary>
        public IReadOnlyList<CrowdGathering.Spectator> Spectators =>
            _gathering != null ? _gathering.Taken : System.Array.Empty<CrowdGathering.Spectator>();

        private void Awake()
        {
            string problem = _crowd == null ? "needs a crowd asset" : _crowd.Problem(needsSpectators: false);
            if (problem == null && _crowd.spectators != null && _crowd.spectators.Length > 0)
                problem = $"crowd '{_crowd.name}' lists spectators (a brawl crowd picks them around the fight)";
            _valid = problem == null;
            _byDistance = (a, b) => (a.transform.position - _center).sqrMagnitude
                .CompareTo((b.transform.position - _center).sqrMagnitude);
            if (_valid) _gathering = new CrowdGathering(_crowd, name);
            else GameLog.Error(TAG, $"{name}: {problem} — no brawl crowd");
        }

        private void OnEnable()
        {
            if (_valid && _onCombatImpact != null) _onCombatImpact.AddListener(HandleImpact);
        }

        private void OnDisable()
        {
            if (_valid && _onCombatImpact != null) _onCombatImpact.RemoveListener(HandleImpact);
            DisperseNow("crowd disabled (region unload)");
        }

        private void Update()
        {
            if (!_valid) return;
            float now = Time.time;
            if (now >= _nextPoll)
            {
                _nextPoll = now + POLL_INTERVAL;
                Poll(now);
            }
            if (!_active) return;
            if (_lingering && now >= _lingerEnd)
            {
                DisperseNow("the brawl is over");
                return;
            }
            _gathering.Tick(now);
            if (!_startReacted && _gathering.IsWatching && _gathering.AnyAtSpot())
            {
                _startReacted = true;
                _gathering.React(CrowdEvent.Start);
            }
        }

        // --- The fight ---

        private void Poll(float now)
        {
            FactionMember player = TargetRegistry.Player;
            EntityBrain.CollectPlayerBrawlOpponents(player, _opponents);
            _opponentMembers.Clear();
            foreach (EntityBrain brain in _opponents)
                if (brain.TryGetComponent(out FactionMember member)) _opponentMembers.Add(member);

            if (_opponents.Count > 0)
            {
                if (!_active || _lingering) Begin(player, now);
                foreach (EntityBrain brain in _opponents) _seen.Add(brain);
                ReactToKnockouts(player);
                Vector3 p = player.Transform.position;
                if (new Vector2(p.x - _center.x, p.z - _center.z).sqrMagnitude >= _crowd.respotDistance * _crowd.respotDistance)
                {
                    _center = p;
                    PlaceSpots();
                    DropStragglers();
                }
                TakeFree();
                return;
            }
            if (!_active || _lingering) return;
            // The brawl is over: who went down gets the cheer, then the crowd lingers and goes home.
            ReactToKnockouts(player);
            _gathering.StopWatching();
            _lingering = true;
            _lingerEnd = now + _crowd.lingerSeconds;
        }

        private void Begin(FactionMember player, float now)
        {
            if (_lingering)
            {
                _lingering = false; // a brawl starting again keeps the same crowd
                _gathering.StartWatching();
                return;
            }
            _active = true;
            _startReacted = false;
            _lossReacted = false;
            _winPending = false;
            _seen.Clear();
            _downed.Clear();
            _center = player.Transform.position;
            _gathering.ResetBarkCooldown();
            _gathering.StartWatching();
            GameLog.Info(TAG, $"{name}: a brawl with {_opponents[0].name} — the crowd gathers");
        }

        // The last opponent down (one went down and nobody fights the player any more) = a Win cheer; the player knocked
        // out = a Loss, once per knockout (he gets up: a later knockout cheers again).
        private void ReactToKnockouts(FactionMember player)
        {
            foreach (EntityBrain brain in _seen)
            {
                if (brain == null || _downed.Contains(brain) || !brain.TryGetComponent(out EntityHealth health)) continue;
                if (!health.IsUnconscious && !health.IsDead) continue;
                _downed.Add(brain);
                _winPending = true;
            }
            if (_winPending && _opponents.Count == 0)
            {
                _winPending = false;
                _gathering.React(CrowdEvent.Win);
            }
            bool playerDown = player != null && player.Damageable != null && player.Damageable.IsUnconscious;
            if (playerDown && !_lossReacted) _gathering.React(CrowdEvent.Loss);
            _lossReacted = playerDown;
        }

        private void HandleImpact(CombatImpact impact)
        {
            if (!_active || _lingering) return;
            FactionMember player = TargetRegistry.Player;
            if (player == null) return;
            FactionMember attacker = FactionMember.Of(impact.attacker), victim = FactionMember.Of(impact.victim);
            if (CrowdRules.TryEventOf(attacker == player, attacker != null && _opponentMembers.Contains(attacker),
                    victim == player, victim != null && _opponentMembers.Contains(victim), impact.kind, impact.flags,
                    out CrowdEvent crowdEvent))
                _gathering.React(crowdEvent);
        }

        // --- Taking spectators ---

        private void TakeFree()
        {
            int room = _crowd.maxSpectators - _gathering.Taken.Count;
            if (room <= 0) return;
            float maxSqr = _crowd.pickRadius * _crowd.pickRadius;
            _candidates.Clear();
            IReadOnlyList<EntityBrain> active = EntityBrain.Active;
            for (int i = 0; i < active.Count; i++)
            {
                EntityBrain brain = active[i];
                if (brain == null || _gathering.IsTaken(brain)) continue;
                if (!brain.TryGetComponent(out PersistentID id) || id.Entity is not NPCEntity) continue;
                if ((brain.transform.position - _center).sqrMagnitude > maxSqr) continue;
                if (!IsFree(brain)) continue;
                _candidates.Add(brain);
            }
            _candidates.Sort(_byDistance);

            bool took = false;
            for (int i = 0; i < _candidates.Count && room > 0; i++)
            {
                EntityBrain brain = _candidates[i];
                Transform spot = FreeSpot();
                spot.position = brain.transform.position; // until the ring is placed: stays where he is
                if (!_gathering.TryTake(brain, brain.GetComponent<NpcRoutine>(), brain.GetComponent<EntityHealth>(), spot))
                    continue;
                CrowdGathering.Spectator s = _gathering.Taken[_gathering.Taken.Count - 1];
                Vector3 d = brain.transform.position - _center;
                s.Angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                room--;
                took = true;
            }
            if (took) PlaceSpots();
        }

        private bool IsFree(EntityBrain brain)
        {
            if (!brain.TryGetComponent(out EntityHealth health)) return false;
            NpcRoutine routine = brain.GetComponent<NpcRoutine>();
            bool canTake = CrowdRules.CanTake(true, _opponents.Contains(brain), health.IsDead, health.IsUnconscious,
                brain.IsAsleep, brain.IsInNonCombatRoutine);
            if (!canTake || routine == null) return false;
            bool wouldJoin = false;
            foreach (EntityBrain opponent in _opponents)
                if (brain.WouldJoinPlayerFight(opponent)) { wouldJoin = true; break; }
            return CrowdRules.CanTakeIntoBrawl(canTake, wouldJoin, brain.IsSpectating, routine.IsSuspended);
        }

        // --- Ring spots ---

        // A pooled spot no taken man uses (a man destroyed with his region frees his), else a new one.
        private Transform FreeSpot()
        {
            Transform free = null;
            foreach (Transform spot in _spotPool)
            {
                if (spot == null) continue;
                bool used = false;
                foreach (CrowdGathering.Spectator s in _gathering.Taken)
                    if (s.Spot == spot) { used = true; break; }
                if (!used) { free = spot; break; }
            }
            if (free == null)
            {
                var go = new GameObject($"BrawlSpot_{_spotPool.Count}");
                go.transform.SetParent(transform, false);
                free = go.transform;
                _spotPool.Add(free);
            }
            free.gameObject.SetActive(true);
            return free;
        }

        // Every spectator's angle spread around the centre, his spot on the ring (NavMesh-sampled, facing the centre).
        // A spot that finds no NavMesh near the ring keeps its last place. A man whose spot moved is sent again.
        private void PlaceSpots()
        {
            IReadOnlyList<CrowdGathering.Spectator> taken = _gathering.Taken;
            if (taken.Count == 0) return;
            _angles.Clear();
            foreach (CrowdGathering.Spectator s in taken) _angles.Add(s.Angle);
            CrowdRules.SpreadAngles(_angles, 360f / Mathf.Max(1, _crowd.maxSpectators));
            for (int i = 0; i < taken.Count; i++)
            {
                CrowdGathering.Spectator s = taken[i];
                s.Angle = _angles[i];
                if (s.Spot == null) continue;
                if (!TryRingPoint(s.Angle, out NavMeshHit hit)) continue;
                Vector3 old = s.Spot.position;
                Vector3 face = _center - hit.position;
                face.y = 0f;
                s.Spot.SetPositionAndRotation(hit.position,
                    face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : s.Spot.rotation);
                if ((old - hit.position).sqrMagnitude >= RESEND_DISTANCE * RESEND_DISTANCE) _gathering.Resend(s);
            }
        }

        // The fight moved on: a man now beyond pickRadius of the centre (he wouldn't be picked here) goes back to his routine,
        // so a long chase doesn't drag the crowd across the camp.
        private void DropStragglers()
        {
            float maxSqr = _crowd.pickRadius * _crowd.pickRadius;
            IReadOnlyList<CrowdGathering.Spectator> taken = _gathering.Taken;
            for (int i = taken.Count - 1; i >= 0; i--)
            {
                CrowdGathering.Spectator s = taken[i];
                if (s.Brain == null) continue;
                Vector3 d = s.Brain.transform.position - _center;
                if (new Vector2(d.x, d.z).sqrMagnitude > maxSqr) _gathering.Release(s, "the fight moved away");
            }
        }

        // A walkable point on the ring at angle (degrees), else the nearest try at angles ±25° / ±50° and a radius a third
        // shorter or longer (water, a wall or a pier edge where the ring crosses it). A point more than MAX_SPOT_RISE above
        // or below the centre is another level (a deck over a cellar) and refused.
        private bool TryRingPoint(float angle, out NavMeshHit hit)
        {
            foreach (float radiusScale in RING_RADII)
                foreach (float offset in RING_OFFSETS)
                {
                    float rad = (angle + offset) * Mathf.Deg2Rad;
                    Vector3 wanted = _center + new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * (_crowd.ringRadius * radiusScale);
                    if (NavMesh.SamplePosition(wanted, out hit, NAVMESH_SAMPLE, NavMesh.AllAreas) &&
                        Mathf.Abs(hit.position.y - _center.y) <= MAX_SPOT_RISE) return true;
                }
            hit = default;
            return false;
        }

        // --- Releasing ---

        private void DisperseNow(string reason)
        {
            if (_gathering == null || (!_active && _gathering.Taken.Count == 0)) return;
            _gathering.ReleaseAll(reason);
            foreach (Transform spot in _spotPool)
                if (spot != null) spot.gameObject.SetActive(false);
            _active = false;
            _lingering = false;
            _winPending = false;
            _seen.Clear();
            _downed.Clear();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!_active || _crowd == null) return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(_center, _crowd.ringRadius);
            foreach (Transform spot in _spotPool)
                if (spot != null && spot.gameObject.activeSelf) Gizmos.DrawWireSphere(spot.position + Vector3.up * 0.9f, 0.3f);
        }
#endif
    }
}
