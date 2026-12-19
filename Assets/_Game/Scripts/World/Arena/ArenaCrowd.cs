using System.Collections.Generic;
using Game.AI;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// The arena's crowd (spec-arena-fights-7-crowd): from the sign-up to a short while after the ending, the free
    /// spectators of <c>_crowd</c> leave their routines for their stand spots, play crowd clips now and then and react to
    /// the fight's events with a clip and a line. Driven by <see cref="ArenaMatch"/> (<see cref="Gather"/>,
    /// <see cref="FightStarted"/>, <see cref="Ended"/>, <see cref="Disperse"/>); hits, kicks and parries come from
    /// <c>OnCombatImpact</c>. The men, clips and lines are the shared <see cref="CrowdGathering"/>
    /// (spec-camp-brawl-response); this keeps the fixed list and spots. Nothing here starts, joins or ends a fight. Every
    /// suspended routine is resumed on dispersal and in <c>OnDisable</c> (region unload, load). Runtime state only.
    /// </summary>
    public class ArenaCrowd : MonoBehaviour
    {
        private const string TAG = "[ArenaCrowd]";
        private const float POLL_INTERVAL = 1f;

        [Tooltip("Who watches and how they react (Data/Arena/ArenaCrowd_*).")]
        [SerializeField] private CrowdSO _crowd;
        [Tooltip("One stand spot per spectator of the crowd asset, in the same order. Position + facing.")]
        [SerializeField] private Transform[] _spots;
        [Tooltip("Listened to while a fight runs: hits, kicks and parries between the two men.")]
        [SerializeField] private GameEventSO_CombatImpact _onCombatImpact;

        private readonly HashSet<Game.NPC.NPCEntity> _warned = new(); // one warning per man and gather, not one per poll
        private CrowdGathering _gathering;
        private bool _valid;
        private bool _active;
        private bool _fighting;
        private bool _lingering;
        private float _lingerEnd;
        private float _nextPoll;
        private Game.NPC.NPCEntity _fighterEntity;
        private FactionMember _fighterMember;

        /// <summary>True from <see cref="Gather"/> until every spectator is back on his routine.</summary>
        public bool IsGathered => _active;

        private void Awake()
        {
            _valid = _crowd != null && _spots != null;
            if (!_valid)
            {
                GameLog.Error(TAG, $"{name}: needs a crowd asset and spots — no crowd");
                return;
            }
            string problem = _crowd.Problem(needsSpectators: true);
            if (problem == null && _spots.Length != _crowd.spectators.Length)
                problem = $"has {_crowd.spectators.Length} spectators for {_spots.Length} spots";
            if (problem == null)
            {
                _gathering = new CrowdGathering(_crowd, name);
                return;
            }
            GameLog.Error(TAG, $"{name}: crowd '{_crowd.name}' {problem} — no crowd");
            _valid = false;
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

        // --- Called by ArenaMatch ---

        /// <summary>A sign-up: every free spectator but the fighter walks to his spot. A crowd still lingering goes first.</summary>
        public void Gather(ArenaFightSO fight)
        {
            if (!_valid || fight == null) return;
            if (_active) DisperseNow("a new fight is signed up");
            _active = true;
            _fighting = false;
            _lingering = false;
            _fighterEntity = fight.fighter;
            _fighterMember = null;
            _gathering.ResetBarkCooldown();
            _warned.Clear();
            TakeFreeSpectators();
            _nextPoll = Time.time + POLL_INTERVAL;
            GameLog.Info(TAG, $"{fight.name}: the crowd gathers ({_gathering.Taken.Count} now)");
        }

        /// <summary>The fight starts: watching clips begin, the crowd greets it.</summary>
        public void FightStarted(EntityBrain fighter)
        {
            if (!_active) return;
            _fighting = true;
            _fighterMember = fighter != null ? fighter.GetComponent<FactionMember>() : null;
            _gathering.StartWatching();
            _gathering.React(CrowdEvent.Start);
        }

        /// <summary>The fight ended (Win, Loss or Forfeit): the crowd reacts, stays <c>lingerSeconds</c>, then disperses.</summary>
        public void Ended(CrowdEvent ending)
        {
            if (!_active) return;
            _fighting = false;
            _gathering.StopWatching();
            _gathering.React(ending);
            _lingering = true;
            _lingerEnd = Time.time + _crowd.lingerSeconds;
        }

        /// <summary>The arena released its fight: a crowd that saw an ending lingers, any other goes back at once.</summary>
        public void Disperse()
        {
            if (!_active || _lingering) return;
            DisperseNow("the fight was called off");
        }

        // --- Loop ---

        private void Update()
        {
            if (!_active) return;
            float now = Time.time;
            if (_lingering && now >= _lingerEnd)
            {
                DisperseNow("the crowd goes home");
                return;
            }
            if (!_lingering && now >= _nextPoll)
            {
                _nextPoll = now + POLL_INTERVAL;
                TakeFreeSpectators(); // one busy at the sign-up joins once free
            }
            _gathering.Tick(now);
        }

        private void HandleImpact(CombatImpact impact)
        {
            if (!_fighting || _fighterMember == null) return;
            FactionMember player = TargetRegistry.Player;
            if (player == null) return;
            FactionMember attacker = FactionMember.Of(impact.attacker), victim = FactionMember.Of(impact.victim);
            if (CrowdRules.TryEventOf(attacker == player, attacker == _fighterMember, victim == player,
                    victim == _fighterMember, impact.kind, impact.flags, out CrowdEvent crowdEvent))
                _gathering.React(crowdEvent);
        }

        // --- Taking and releasing ---

        private void TakeFreeSpectators()
        {
            for (int i = 0; i < _crowd.spectators.Length; i++)
            {
                Game.NPC.NPCEntity npc = _crowd.spectators[i];
                if (npc == null) continue;
                if (_spots[i] == null)
                {
                    if (_warned.Add(npc)) GameLog.Warn(TAG, $"{npc.name} has no crowd spot — not taken to the stands");
                    continue;
                }
                bool loaded = PersistentID.TryGetActive(npc, out PersistentID instance);
                EntityBrain brain = null;
                EntityHealth health = null;
                if (loaded) loaded = instance.TryGetComponent(out brain) && instance.TryGetComponent(out health);
                if (loaded && _gathering.IsTaken(brain)) continue;
                bool can = CrowdRules.CanTake(loaded, npc == _fighterEntity, loaded && health.IsDead,
                    loaded && health.IsUnconscious, loaded && brain.IsAsleep, loaded && brain.IsInNonCombatRoutine);
                if (!can) continue;
                NpcRoutine routine = instance.GetComponent<NpcRoutine>();
                if (routine == null)
                {
                    // Without a routine nothing would ever send him back from the stands.
                    if (_warned.Add(npc)) GameLog.Warn(TAG, $"{npc.name} has no NpcRoutine — not taken to the stands");
                    continue;
                }
                // Someone else holds his routine (a story sequence, the arena's own fighter, the brawl crowd): skipped.
                _gathering.TryTake(brain, routine, health, _spots[i]);
            }
        }

        // Every spectator back on his routine; called on every ending's linger, a call-off, a new gathering and OnDisable.
        private void DisperseNow(string reason)
        {
            if (_gathering == null || (!_active && _gathering.Taken.Count == 0)) return;
            _gathering.ReleaseAll(reason);
            _active = false;
            _fighting = false;
            _lingering = false;
            _fighterEntity = null;
            _fighterMember = null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_spots == null) return;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            foreach (Transform spot in _spots)
            {
                if (spot == null) continue;
                Gizmos.DrawWireSphere(spot.position + Vector3.up * 0.9f, 0.3f);
                Gizmos.DrawLine(spot.position + Vector3.up * 0.9f, spot.position + Vector3.up * 0.9f + spot.forward * 0.6f);
            }
        }
#endif
    }
}
