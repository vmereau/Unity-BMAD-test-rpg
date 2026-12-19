using System.Collections.Generic;
using Game.AI;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// The shared core of a fight crowd (spec-camp-brawl-response, moved out of spec-arena-fights-7-crowd's
    /// <see cref="ArenaCrowd"/>): the men taken from their routines, their watch clips, their reactions to the fight's
    /// events (lines and clips) and their release. The driver (<see cref="ArenaCrowd"/>, <see cref="BrawlCrowd"/>) decides
    /// who is taken, where his spot is, and when the fight starts and ends. Every <see cref="TryTake"/> suspends the man's
    /// routine and marks him spectating (he never joins a fight); <see cref="ReleaseAll"/> undoes both. Runtime only.
    /// </summary>
    public sealed class CrowdGathering
    {
        private const string TAG = "[Crowd]";

        public sealed class Spectator
        {
            public Transform Spot;
            public EntityBrain Brain;
            public NpcRoutine Routine;
            public EntityHealth Health;
            /// <summary>Free for the driver (the brawl crowd's ring angle).</summary>
            public float Angle;
            internal float NextWatch;
            internal int PendingClip;     // state hash waiting for PendingAt, 0 = none
            internal float PendingAt;
            internal int LastClip = -1;
        }

        private readonly CrowdSO _crowd;
        private readonly string _owner;
        private readonly List<Spectator> _taken = new();
        private readonly List<Spectator> _scratch = new();
        private float _lastBark = float.NegativeInfinity;

        public CrowdGathering(CrowdSO crowd, string owner)
        {
            _crowd = crowd;
            _owner = owner;
        }

        /// <summary>The men taken now (destroyed, disabled or taken over ones are dropped on the next <see cref="Tick"/>).</summary>
        public IReadOnlyList<Spectator> Taken => _taken;

        /// <summary>True while the fight runs: watch clips play.</summary>
        public bool IsWatching { get; private set; }

        public bool IsTaken(EntityBrain brain)
        {
            if (brain == null) return false;
            foreach (Spectator s in _taken)
                if (s.Brain == brain) return true;
            return false;
        }

        /// <summary>
        /// Takes <paramref name="brain"/> to <paramref name="spot"/>: suspends its routine, marks it spectating and sends it
        /// there. False (nothing changed) when its routine is missing or someone else already holds it (a story sequence,
        /// the arena, another crowd: our <c>Resume</c> would end theirs).
        /// </summary>
        public bool TryTake(EntityBrain brain, NpcRoutine routine, EntityHealth health, Transform spot)
        {
            if (brain == null || routine == null || spot == null || routine.IsSuspended || IsTaken(brain)) return false;
            if (brain.MurderRole != MurderRole.Out) return false; // a murder witness fights or runs (spec-murder-fight)
            routine.Suspend(this);
            brain.SetSpectating(true);
            brain.SetRoutineTarget(spot, null, false);
            // NextWatch 0: a man taken while the fight runs plays a watch clip once he reaches his spot.
            _taken.Add(new Spectator { Spot = spot, Brain = brain, Routine = routine, Health = health });
            return true;
        }

        /// <summary>Sends <paramref name="s"/> to its spot again (the spot moved), unless he is no longer ours.</summary>
        public void Resend(Spectator s)
        {
            if (s?.Brain != null && s.Spot != null && IsOurs(s)) s.Brain.SetRoutineTarget(s.Spot, null, false);
        }

        /// <summary>Lets one man go (out of the crowd's reach): back to his routine, no longer spectating.</summary>
        public void Release(Spectator s, string reason)
        {
            if (s == null || !_taken.Remove(s)) return;
            Let(s);
            GameLog.Info(TAG, $"{_owner}: {(s.Brain != null ? s.Brain.name : "a spectator")} back to his routine — {reason}");
        }

        /// <summary>The fight is on: watch clips begin.</summary>
        public void StartWatching()
        {
            IsWatching = true;
            foreach (Spectator s in _taken)
                s.NextWatch = Time.time + Random.Range(_crowd.watchInterval.x, _crowd.watchInterval.y);
        }

        /// <summary>The fight is over: no more watch clips (reactions still play).</summary>
        public void StopWatching() => IsWatching = false;

        public void ResetBarkCooldown() => _lastBark = float.NegativeInfinity;

        /// <summary>
        /// Plays due reaction and watch clips. Drops men destroyed with their region (nothing to resume), men whose routine
        /// someone else took or resumed (the arena's fighter, a story sequence: theirs now) and men disabled (hidden by a
        /// fact, respawned: let go, so a re-enabled man is never left suspended).
        /// </summary>
        public void Tick(float now)
        {
            for (int i = _taken.Count - 1; i >= 0; i--)
            {
                Spectator s = _taken[i];
                if (s.Brain == null) { _taken.RemoveAt(i); continue; }
                if (!IsOurs(s) || !s.Brain.isActiveAndEnabled)
                {
                    _taken.RemoveAt(i);
                    Let(s);
                    continue;
                }
                if (s.Brain.MurderRole != MurderRole.Out)
                {
                    // Saw a murder (spec-murder-fight): no spectator any more; Let resumes the routine it stores while
                    // the brain fights or runs.
                    _taken.RemoveAt(i);
                    Let(s);
                    GameLog.Info(TAG, $"{_owner}: {s.Brain.name} leaves the crowd — a murder witness");
                    continue;
                }
                if (s.PendingClip != 0 && now >= s.PendingAt)
                {
                    PlayClip(s, s.PendingClip);
                    s.PendingClip = 0;
                }
                if (IsWatching && now >= s.NextWatch)
                {
                    s.NextWatch = now + Random.Range(_crowd.watchInterval.x, _crowd.watchInterval.y);
                    PlayRandom(s, _crowd.watchClips);
                }
            }
        }

        /// <summary>True when at least one man stands at his spot.</summary>
        public bool AnyAtSpot()
        {
            foreach (Spectator s in _taken)
                if (IsAtSpot(s)) return true;
            return false;
        }

        /// <summary>The men at their spots react: up to <c>speakers</c> lines (cooldown permitting), a clip each by chance.</summary>
        public void React(CrowdEvent crowdEvent)
        {
            CrowdSO.Reaction reaction = _crowd.Find(crowdEvent);
            if (reaction == null) return;
            _scratch.Clear();
            foreach (Spectator s in _taken)
                if (IsAtSpot(s)) _scratch.Add(s);
            if (_scratch.Count == 0) return;

            float now = Time.time;
            if (reaction.barks != null && reaction.barks.Count > 0 && Random.value < reaction.barkChance &&
                CrowdRules.MayBark(reaction.ignoresCooldown, now, _lastBark, _crowd.barkCooldown))
            {
                Shuffle(_scratch);
                int said = 0;
                for (int i = 0; i < _scratch.Count && said < reaction.speakers; i++)
                    if (_scratch[i].Brain.Bark(reaction.barks, _crowd.barkDuration, reaction.priority)) said++;
                if (said > 0) _lastBark = now;
            }

            if (reaction.clips == null || reaction.clips.Length == 0) return;
            foreach (Spectator s in _scratch)
            {
                if (Random.value >= reaction.clipChance) continue;
                int index = CrowdRules.PickClip(reaction.clips.Length, s.LastClip, Random.value);
                if (index < 0 || reaction.clips[index] == null) continue;
                s.LastClip = index;
                s.PendingClip = CrowdSO.StateHash(reaction.clips[index]);
                s.PendingAt = now + Random.Range(0f, _crowd.maxReactionDelay);
                // A reaction replaces the next watch clip.
                s.NextWatch = Mathf.Max(s.NextWatch, now + _crowd.watchInterval.x);
            }
        }

        /// <summary>Every man back on his routine and no longer spectating. Returns how many were released.</summary>
        public int ReleaseAll(string reason)
        {
            int count = 0;
            foreach (Spectator s in _taken)
            {
                Let(s);
                count++;
            }
            if (count > 0) GameLog.Info(TAG, $"{_owner}: {count} spectators back to their routines — {reason}");
            _taken.Clear();
            IsWatching = false;
            return count;
        }

        // Spectating off; the routine resumed only while we still hold it (someone who took it over keeps it).
        private void Let(Spectator s)
        {
            if (s.Brain != null) s.Brain.SetSpectating(false);
            if (s.Routine != null && s.Routine.IsHeldBy(this)) s.Routine.Resume(false);
        }

        private bool IsOurs(Spectator s) => s.Routine != null && s.Routine.IsHeldBy(this);

        /// <summary>At his spot (flat distance under <c>arrivalRadius</c>), free, alive and conscious.</summary>
        public bool IsAtSpot(Spectator s)
        {
            if (s.Brain == null || s.Spot == null || !s.Brain.IsInNonCombatRoutine) return false;
            if (s.Health != null && (s.Health.IsDead || s.Health.IsUnconscious)) return false;
            Vector3 d = s.Brain.transform.position - s.Spot.position;
            return new Vector2(d.x, d.z).sqrMagnitude <= _crowd.arrivalRadius * _crowd.arrivalRadius;
        }

        private void PlayRandom(Spectator s, AnimationClip[] clips)
        {
            if (clips == null || clips.Length == 0 || !IsAtSpot(s)) return;
            int index = CrowdRules.PickClip(clips.Length, -1, Random.value);
            if (index >= 0 && clips[index] != null) PlayClip(s, CrowdSO.StateHash(clips[index]));
        }

        private void PlayClip(Spectator s, int stateHash)
        {
            if (IsAtSpot(s)) s.Brain.PlayCrowdClip(stateHash, _crowd.clipBlendTime);
        }

        private static void Shuffle(List<Spectator> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
