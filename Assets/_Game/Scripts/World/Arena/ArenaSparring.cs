using Game.AI;
using Game.Core;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Two men training in the ring while no arena fight is on (spec-arena-sparring), one pair of the <see cref="ArenaSparSO"/>
    /// after the other: real AI fist fights with pulled blows (<c>EntityBrain.StartBrawl(pullBlows)</c>: hits land, no health is lost), in short bouts with rests on their
    /// marks. Owned and ticked by <see cref="ArenaMatch"/>. Holds both men through <see cref="NpcRoutine.Suspend(object)"/> and
    /// gives back only those it still holds. Nothing is saved: after a load it starts again.
    /// </summary>
    public sealed class ArenaSparring
    {
        private const string TAG = "[Arena]";
        private const float AT_MARK = 0.8f;    // flat distance (m) from a mark that counts as standing on it
        private const float RETRY = 1f;        // seconds between two looks for the men while nothing is on

        private sealed class Man
        {
            public EntityBrain Brain;
            public EntityHealth Health;
            public EntityRecovery Recovery;
            public NpcRoutine Routine;
            public FactionMember Member;
            public NPCPresence Presence;
            public Transform Mark;
        }

        private sealed class Pair
        {
            public SparPair Data;
            public readonly Man[] Men = { new Man(), new Man() };
            public bool WarnedMissing;
        }

        private readonly ArenaSparSO _spar;
        private readonly Transform _centre;
        private readonly string _owner;
        private readonly Pair[] _pairs;
        private readonly Transform[] _marks = new Transform[2];
        private Man[] _men;   // the pair in the ring, or the last one that was
        private int _turn;    // whose turn it is, in _pairs
        private int _bouts;   // fought by the pair in the ring
        private float _phaseStart, _phaseLength, _nextTry;
        private float _playerSeen = float.NegativeInfinity;

        public SparPhase Phase { get; private set; } = SparPhase.Off;

        public ArenaSparring(ArenaSparSO spar, Transform centre, string owner)
        {
            _spar = spar;
            _centre = centre;
            _owner = owner;
            _pairs = new Pair[_spar.pairs.Length];
            for (int i = 0; i < _pairs.Length; i++) _pairs[i] = new Pair { Data = _spar.pairs[i] };
            _men = _pairs[0].Men;
            if (_spar.onTimeSkipped != null) _spar.onTimeSkipped.AddListener(HandleTimeSkipped);
        }

        /// <summary>Lets the men go and drops everything made at runtime.</summary>
        public void Dispose()
        {
            if (_spar.onTimeSkipped != null) _spar.onTimeSkipped.RemoveListener(HandleTimeSkipped);
            Stop("arena disabled");
            foreach (Transform mark in _marks)
                if (mark != null) Object.Destroy(mark.gameObject);
        }

        /// <summary>One frame while no arena fight is on. <paramref name="open"/>: the hours, no load, no crowd.</summary>
        public void Tick(bool open, bool playerInRing)
        {
            float now = Time.time;
            if (playerInRing) _playerSeen = now;
            bool playerAround = now - _playerSeen < _spar.restartDelay;

            if (Phase == SparPhase.Off)
            {
                if (!open || playerAround || now < _nextTry) return;
                _nextTry = now + RETRY;
                for (int i = 0; i < _pairs.Length; i++)
                {
                    int next = (_turn + i) % _pairs.Length;
                    if (!CanCome(_pairs[next])) continue;
                    _turn = next;
                    Gather(_pairs[next]);
                    return;
                }
                return;
            }

            Man a = _men[0], b = _men[1];
            var situation = new SparSituation
            {
                Open = open,
                MenHeld = IsHeld(a) && IsHeld(b),
                Broken = IsLost(a, b) || IsLost(b, a),
                MenFree = IsFree(a) && IsFree(b),
                MenAtMarks = IsAtMark(a) && IsAtMark(b),
                Fighting = a.Brain != null && b.Brain != null && a.Brain.IsFighting(b.Member) && b.Brain.IsFighting(a.Member),
                Drifted = Phase == SparPhase.Bout && (FromCentre(a) > _spar.maxDrift || FromCentre(b) > _spar.maxDrift),
                PlayerInRing = playerInRing,
                PlayerAround = playerAround,
                TimeUp = now - _phaseStart >= _phaseLength,
            };
            switch (ArenaRules.NextSparStep(Phase, situation))
            {
                case SparStep.StartBout:
                    if (TryChangePair()) break;
                    StartBout();
                    break;
                case SparStep.EndBout:   Rest(); break;
                case SparStep.Release:   Stop("the spar can't go on"); break;
            }
        }

        /// <summary>Ends the spar at once and gives the men back to their routines. No-op when nothing is on.</summary>
        public void Stop(string reason)
        {
            if (Phase == SparPhase.Off) return;
            EndBrawls();
            foreach (Man man in _men)
            {
                if (man.Presence != null) man.Presence.BusyTopic = null;
                if (IsHeld(man)) man.Routine.Resume(false);
            }
            Enter(SparPhase.Off, 0f);
            _nextTry = Time.time + _spar.restartDelay;
            GameLog.Info(TAG, $"{_owner}: sparring over — {reason}");
        }

        // The men are let go while the screen is black: each routine then warps its own man to where the new hour wants him.
        private void HandleTimeSkipped(float seconds) => Stop("time skip");

        // --- Steps ---

        // Their turn is over and another pair can take the ring: they leave it, and the next look for men finds the others.
        private bool TryChangePair()
        {
            if (_bouts < _spar.boutsPerTurn) return false;
            for (int i = 1; i < _pairs.Length; i++)
            {
                int next = (_turn + i) % _pairs.Length;
                if (!CanCome(_pairs[next])) continue;
                Stop("the next pair's turn");
                _turn = next;
                _nextTry = Time.time;
                return true;
            }
            _bouts = 0; // nobody to follow them: another turn
            return false;
        }

        private void Gather(Pair pair)
        {
            _men = pair.Men;
            _bouts = 0;
            Vector3 side = _centre.right;
            side.y = 0f;
            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
            for (int i = 0; i < _men.Length; i++)
            {
                Man man = _men[i];
                if (_marks[i] == null)
                {
                    _marks[i] = new GameObject($"SparMark_{i}").transform;
                    _marks[i].SetParent(_centre, true);
                }
                man.Mark = _marks[i];
                Vector3 outward = i == 0 ? side : -side;
                man.Mark.SetPositionAndRotation(_centre.position + outward * _spar.markDistance, Quaternion.LookRotation(-outward));
                man.Routine.Suspend(this);
                if (man.Presence != null) man.Presence.BusyTopic = pair.Data.Training(i);
                man.Brain.SetRoutineTarget(man.Mark, null, false);
            }
            Enter(SparPhase.Gathering, _spar.gatherSeconds);
            GameLog.Info(TAG, $"{_owner}: {_men[0].Brain.name} and {_men[1].Brain.name} walk in to spar");
        }

        private void StartBout()
        {
            _bouts++;
            Man a = _men[0], b = _men[1];
            if (a.Brain.StartBrawl(b.Member, useFists: true, solo: true, pullBlows: true) &&
                b.Brain.StartBrawl(a.Member, useFists: true, solo: true, pullBlows: true))
                Enter(SparPhase.Bout, Random.Range(_spar.boutSeconds.x, _spar.boutSeconds.y));
            else
                Rest(); // one of them can't right now
        }

        // Their marks are still their routine target: once the fight is off they walk back to them.
        private void Rest()
        {
            EndBrawls();
            Enter(SparPhase.Rest, Random.Range(_spar.restSeconds.x, _spar.restSeconds.y));
        }

        private void EndBrawls()
        {
            Man a = _men[0], b = _men[1];
            if (a.Brain != null) a.Brain.EndBrawl(b.Member);
            if (b.Brain != null) b.Brain.EndBrawl(a.Member);
        }

        private void Enter(SparPhase phase, float length)
        {
            Phase = phase;
            _phaseStart = Time.time;
            _phaseLength = length;
        }

        // --- The men ---

        // Both there, free, and their routines held by nobody (a story, a crowd).
        private bool CanCome(Pair pair) =>
            TryFindMen(pair) && IsFree(pair.Men[0]) && IsFree(pair.Men[1]) &&
            !pair.Men[0].Routine.IsSuspended && !pair.Men[1].Routine.IsSuspended;

        private bool TryFindMen(Pair pair)
        {
            for (int i = 0; i < pair.Men.Length; i++)
            {
                Man man = pair.Men[i];
                NPCEntity fighter = pair.Data.Fighter(i);
                if (man.Brain != null && man.Brain.isActiveAndEnabled) continue;
                if (PersistentID.TryGetActive(fighter, out PersistentID instance) &&
                    instance.TryGetComponent(out man.Brain) && instance.TryGetComponent(out man.Health) &&
                    instance.TryGetComponent(out man.Routine) && instance.TryGetComponent(out man.Member))
                {
                    instance.TryGetComponent(out man.Recovery); // optional
                    instance.TryGetComponent(out man.Presence); // optional
                    continue;
                }
                man.Brain = null;
                if (!pair.WarnedMissing && !IsKnownDead(fighter))
                    GameLog.Warn(TAG, $"{_owner}: '{fighter.name}' isn't loaded or lacks a routine — he doesn't spar");
                pair.WarnedMissing = true;
                return false;
            }
            return true;
        }

        private static bool IsKnownDead(NPCEntity fighter) => fighter.KilledFact != null && WorldStateManager.Instance != null &&
                                                              WorldStateManager.Instance.GetFact(fighter.KilledFact);

        private bool IsHeld(Man man) => man.Routine != null && man.Routine.IsHeldBy(this);

        // Gone for the spar: dead, down, a murder witness, or in a real fight.
        private static bool IsLost(Man man, Man other) =>
            man.Brain == null || !man.Brain.isActiveAndEnabled || man.Health.IsDead || man.Health.IsUnconscious ||
            man.Brain.MurderRole != MurderRole.Out || (man.Brain.IsInCombat && !man.Brain.IsFighting(other.Member));

        // Ready for a bout: on his routine, not talking or on his way to talk to the player, not eating after a fight.
        private static bool IsFree(Man man) =>
            man.Brain != null && !man.Health.IsDead && !man.Health.IsUnconscious && man.Brain.CanRecoverNow &&
            man.Brain.Intercept == EntityBrain.InterceptStatus.None && man.Brain.MurderRole == MurderRole.Out &&
            (man.Recovery == null || !man.Recovery.IsRecovering);

        private static bool IsAtMark(Man man) =>
            man.Brain != null && man.Mark != null && Flat(man.Brain.transform.position - man.Mark.position) <= AT_MARK;

        private float FromCentre(Man man) => man.Brain != null ? Flat(man.Brain.transform.position - _centre.position) : 0f;

        private static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;
    }
}
