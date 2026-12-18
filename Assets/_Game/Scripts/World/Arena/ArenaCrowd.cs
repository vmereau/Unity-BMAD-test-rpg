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
    /// <c>OnCombatImpact</c>. Nothing here starts, joins or ends a fight. Every suspended routine is resumed on dispersal
    /// and in <c>OnDisable</c> (region unload, load). Runtime state only: routines are not saved.
    /// </summary>
    public class ArenaCrowd : MonoBehaviour
    {
        private const string TAG = "[ArenaCrowd]";
        private const float POLL_INTERVAL = 1f;

        [Tooltip("Who watches and how they react (Data/Arena/ArenaCrowd_*).")]
        [SerializeField] private ArenaCrowdSO _crowd;
        [Tooltip("One stand spot per spectator of the crowd asset, in the same order. Position + facing.")]
        [SerializeField] private Transform[] _spots;
        [Tooltip("Listened to while a fight runs: hits, kicks and parries between the two men.")]
        [SerializeField] private GameEventSO_CombatImpact _onCombatImpact;

        private sealed class Spectator
        {
            public Transform Spot;
            public EntityBrain Brain;
            public NpcRoutine Routine;
            public EntityHealth Health;
            public float NextWatch;
            public int PendingClip;     // state hash waiting for PendingAt, 0 = none
            public float PendingAt;
            public int LastClip = -1;
        }

        private readonly List<Spectator> _taken = new();
        private readonly HashSet<Game.NPC.NPCEntity> _warned = new(); // one warning per man and gather, not one per poll
        private bool _valid;
        private bool _active;
        private bool _fighting;
        private bool _lingering;
        private float _lingerEnd;
        private float _nextPoll;
        private float _lastBark = float.NegativeInfinity;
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
            string problem = _crowd.Problem();
            if (problem == null && _spots.Length != _crowd.spectators.Length)
                problem = $"has {_crowd.spectators.Length} spectators for {_spots.Length} spots";
            if (problem == null) return;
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
            _lastBark = float.NegativeInfinity;
            _warned.Clear();
            TakeFreeSpectators();
            _nextPoll = Time.time + POLL_INTERVAL;
            GameLog.Info(TAG, $"{fight.name}: the crowd gathers ({_taken.Count} now)");
        }

        /// <summary>The fight starts: watching clips begin, the crowd greets it.</summary>
        public void FightStarted(EntityBrain fighter)
        {
            if (!_active) return;
            _fighting = true;
            _fighterMember = fighter != null ? fighter.GetComponent<FactionMember>() : null;
            foreach (Spectator s in _taken) s.NextWatch = Time.time + Random.Range(_crowd.watchInterval.x, _crowd.watchInterval.y);
            React(ArenaCrowdEvent.Start);
        }

        /// <summary>The fight ended (Win, Loss or Forfeit): the crowd reacts, stays <c>lingerSeconds</c>, then disperses.</summary>
        public void Ended(ArenaCrowdEvent ending)
        {
            if (!_active) return;
            _fighting = false;
            React(ending);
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
            for (int i = _taken.Count - 1; i >= 0; i--)
            {
                Spectator s = _taken[i];
                if (s.Brain == null) { _taken.RemoveAt(i); continue; } // destroyed with its region: nothing to resume
                if (s.PendingClip != 0 && now >= s.PendingAt)
                {
                    PlayClip(s, s.PendingClip);
                    s.PendingClip = 0;
                }
                if (_fighting && now >= s.NextWatch)
                {
                    s.NextWatch = now + Random.Range(_crowd.watchInterval.x, _crowd.watchInterval.y);
                    PlayRandom(s, _crowd.watchClips);
                }
            }
        }

        private void HandleImpact(CombatImpact impact)
        {
            if (!_fighting || _fighterMember == null) return;
            FactionMember player = TargetRegistry.Player;
            if (player == null) return;
            FactionMember attacker = FactionMember.Of(impact.attacker), victim = FactionMember.Of(impact.victim);
            if (ArenaCrowdRules.TryEventOf(attacker == player, attacker == _fighterMember, victim == player,
                    victim == _fighterMember, impact.kind, impact.flags, out ArenaCrowdEvent crowdEvent))
                React(crowdEvent);
        }

        // --- Reactions ---

        private void React(ArenaCrowdEvent crowdEvent)
        {
            ArenaCrowdSO.Reaction reaction = _crowd.Find(crowdEvent);
            if (reaction == null) return;
            var atSpot = new List<Spectator>();
            foreach (Spectator s in _taken)
                if (IsAtSpot(s)) atSpot.Add(s);
            if (atSpot.Count == 0) return;

            float now = Time.time;
            if (reaction.barks != null && reaction.barks.Count > 0 && Random.value < reaction.barkChance &&
                ArenaCrowdRules.MayBark(reaction.ignoresCooldown, now, _lastBark, _crowd.barkCooldown))
            {
                Shuffle(atSpot);
                int said = 0;
                for (int i = 0; i < atSpot.Count && said < reaction.speakers; i++)
                    if (atSpot[i].Brain.Bark(reaction.barks, _crowd.barkDuration, reaction.priority)) said++;
                if (said > 0) _lastBark = now;
            }

            if (reaction.clips == null || reaction.clips.Length == 0) return;
            foreach (Spectator s in atSpot)
            {
                if (Random.value >= reaction.clipChance) continue;
                int index = ArenaCrowdRules.PickClip(reaction.clips.Length, s.LastClip, Random.value);
                if (index < 0 || reaction.clips[index] == null) continue;
                s.LastClip = index;
                s.PendingClip = ArenaCrowdSO.StateHash(reaction.clips[index]);
                s.PendingAt = now + Random.Range(0f, _crowd.maxReactionDelay);
                // A reaction replaces the next watch clip.
                s.NextWatch = Mathf.Max(s.NextWatch, now + _crowd.watchInterval.x);
            }
        }

        private void PlayRandom(Spectator s, AnimationClip[] clips)
        {
            if (clips == null || clips.Length == 0 || !IsAtSpot(s)) return;
            int index = ArenaCrowdRules.PickClip(clips.Length, -1, Random.value);
            if (index >= 0 && clips[index] != null) PlayClip(s, ArenaCrowdSO.StateHash(clips[index]));
        }

        private void PlayClip(Spectator s, int stateHash)
        {
            if (IsAtSpot(s)) s.Brain.PlayCrowdClip(stateHash, _crowd.clipBlendTime);
        }

        // --- Taking and releasing ---

        private void TakeFreeSpectators()
        {
            for (int i = 0; i < _crowd.spectators.Length; i++)
            {
                Game.NPC.NPCEntity npc = _crowd.spectators[i];
                if (npc == null || IsTaken(npc)) continue;
                if (_spots[i] == null)
                {
                    if (_warned.Add(npc)) GameLog.Warn(TAG, $"{npc.name} has no crowd spot — not taken to the stands");
                    continue;
                }
                bool loaded = PersistentID.TryGetActive(npc, out PersistentID instance);
                EntityBrain brain = null;
                EntityHealth health = null;
                if (loaded) loaded = instance.TryGetComponent(out brain) && instance.TryGetComponent(out health);
                bool can = ArenaCrowdRules.CanTake(loaded, npc == _fighterEntity, loaded && health.IsDead,
                    loaded && health.IsUnconscious, loaded && brain.IsAsleep, loaded && brain.IsInNonCombatRoutine);
                if (!can) continue;
                NpcRoutine routine = instance.GetComponent<NpcRoutine>();
                if (routine == null)
                {
                    // Without a routine nothing would ever send him back from the stands.
                    if (_warned.Add(npc)) GameLog.Warn(TAG, $"{npc.name} has no NpcRoutine — not taken to the stands");
                    continue;
                }
                // Someone else holds his routine (a story sequence, the arena itself): our Resume would end theirs.
                if (routine.IsSuspended) continue;
                routine.Suspend();
                brain.SetRoutineTarget(_spots[i], null, false);
                _taken.Add(new Spectator { Spot = _spots[i], Brain = brain, Routine = routine, Health = health });
            }
        }

        private bool IsTaken(Game.NPC.NPCEntity npc)
        {
            foreach (Spectator s in _taken)
                if (s.Brain != null && s.Brain.TryGetComponent(out PersistentID id) && id.Entity == npc) return true;
            return false;
        }

        // Every spectator back on his routine; called on every ending's linger, a call-off, a new gathering and OnDisable.
        private void DisperseNow(string reason)
        {
            if (!_active && _taken.Count == 0) return;
            foreach (Spectator s in _taken)
                if (s.Routine != null) s.Routine.Resume(false);
            if (_taken.Count > 0) GameLog.Info(TAG, $"{name}: {_taken.Count} spectators back to their routines — {reason}");
            _taken.Clear();
            _active = false;
            _fighting = false;
            _lingering = false;
            _fighterEntity = null;
            _fighterMember = null;
        }

        private bool IsAtSpot(Spectator s)
        {
            if (s.Brain == null || s.Spot == null || !s.Brain.IsInNonCombatRoutine) return false;
            if (s.Health != null && (s.Health.IsDead || s.Health.IsUnconscious)) return false;
            Vector3 d = s.Brain.transform.position - s.Spot.position;
            return new Vector2(d.x, d.z).sqrMagnitude <= _crowd.arrivalRadius * _crowd.arrivalRadius;
        }

        private static void Shuffle(List<Spectator> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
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
