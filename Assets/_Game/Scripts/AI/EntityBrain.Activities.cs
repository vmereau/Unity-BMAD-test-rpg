using System.Collections.Generic;
using Game.Core;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    // Routine activities (spec-npc-activities-seats): Work / Sit / Talk ride on Idle at the routine spot — no brain state of
    // their own, so every flow that leaves Idle (fight, witness, theft, crowd, arena, knockout, death) ends them by itself.
    // The look (clip, tool, talk gestures) is NpcActivityPerformer's; the brain decides when the NPC is settled and owns the
    // seat pose (agent updates off, root on the seat's anchor, like a bed).
    public partial class EntityBrain
    {
        private NpcActivity _routineActivity;
        private NpcWorkKind _routineWorkKind;
        private Seat _routineSeat;
        private Seat _seatedIn;
        private bool _warnedSeatTaken;
        private int _routineArrivedFrame = -1; // HandleRoutineArrival reached its end (stopped, facing handled) this frame
        private NpcActivityPerformer _activityPerformer;

        /// <summary>Sitting on a seat (routine Sit block).</summary>
        public bool IsSeated => _seatedIn != null;

        /// <summary>
        /// Routine target with an activity (NpcRoutine): <paramref name="activity"/> Work loops the clip of
        /// <paramref name="workKind"/> at <paramref name="spot"/>, Sit sits on <paramref name="seat"/> (spot = its approach),
        /// Talk talks silently with NPCs at nearby Talk spots. Every other caller (crowds, arena, story) uses the overloads
        /// without one, which end the activity.
        /// </summary>
        public void SetRoutineTarget(Transform spot, IReadOnlyList<Transform> route, bool snap, Bed bed,
            NpcActivity activity, NpcWorkKind workKind, Seat seat)
        {
            _routineActivity = activity;
            _routineWorkKind = workKind;
            Seat newSeat = activity == NpcActivity.Sit && seat != null && seat.IsUsable ? seat : null;
            if (newSeat != _routineSeat) _warnedSeatTaken = false;
            _routineSeat = newSeat;
            if (activity != NpcActivity.Stand && activity != NpcActivity.Patrol && activity != NpcActivity.Sleep)
                EnsureActivityPerformer();
            SetRoutineTargetCore(spot, route, snap, bed);
        }

        private void EnsureActivityPerformer()
        {
            if (_activityPerformer != null) return;
            _activityPerformer = GetComponent<NpcActivityPerformer>();
            if (_activityPerformer != null) return;
            GameLog.Warn(TAG, $"{gameObject.name}: no NpcActivityPerformer — added one without a catalog (sitting only)");
            _activityPerformer = gameObject.AddComponent<NpcActivityPerformer>();
        }

        // Standing (or sitting) at the spot: true = the seat handled this frame. Called by HandleRoutineArrival once stopped.
        private bool HandleSeatArrival()
        {
            if (_seatedIn != null) return true;
            if (_routineSeat == null) return false;
            return SitDown(_routineSeat);
        }

        private bool SitDown(Seat seat)
        {
            if (!seat.TryOccupy(gameObject))
            {
                if (!_warnedSeatTaken)
                {
                    _warnedSeatTaken = true;
                    string who = seat.Occupant != null ? seat.Occupant.name : "someone";
                    GameLog.Warn(TAG, $"{gameObject.name}: seat {seat.name} is taken by {who} — standing instead");
                }
                return false;
            }
            EndTurn();
            _seatedIn = seat;
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            _agentUpdatesOffForSleep = true; // shared with the sleep pose: RestoreAgentUpdates turns them back on
            Transform anchor = seat.SitAnchor;
            transform.SetPositionAndRotation(anchor.position, Quaternion.Euler(0f, anchor.eulerAngles.y, 0f));
            GameLog.Info(TAG, $"{gameObject.name} sits on {seat.name}");
            return true;
        }

        // Leaves the seat: with warp the body stands at the approach point, agent updates back on and its path (a state that
        // took over this frame already set one) kept. Death passes false: the ragdoll takes the body where it sits.
        private void ExitSeatPose(bool warp)
        {
            if (_seatedIn == null) return;
            Seat seat = _seatedIn;
            _seatedIn = null;
            if (warp)
            {
                bool agentLive = _agent != null && _agent.isActiveAndEnabled;
                Transform approach = seat.Approach;
                Vector3 position = approach != null ? approach.position : agentLive ? _agent.nextPosition : transform.position;
                bool hadPath = agentLive && _agent.isOnNavMesh && (_agent.hasPath || _agent.pathPending);
                Vector3 destination = hadPath ? _agent.destination : position;
                bool stopped = agentLive && _agent.isOnNavMesh && _agent.isStopped;
                RestoreAgentUpdates();
                if (agentLive && !WarpOutOfPose(position))
                    GameLog.Warn(TAG, $"{gameObject.name}: could not warp off seat {seat.name} to {position}");
                transform.position = position;
                if (approach != null) transform.rotation = Quaternion.Euler(0f, approach.eulerAngles.y, 0f);
                if (agentLive && _agent.isOnNavMesh)
                {
                    if (hadPath) _agent.SetDestination(destination);
                    _agent.isStopped = stopped;
                }
            }
            seat.Release(gameObject);
            GameLog.Info(TAG, $"{gameObject.name} gets up from {seat.name}");
        }

        // End of every Update (and of its early returns): stands a sitter up whose seat no longer applies, then tells the
        // performer what to show. Settled = Idle on the routine, arrived this frame, not talking to the player / glaring.
        private void TickActivity()
        {
            bool alive = _entityHealth != null && !_entityHealth.IsDead && !_entityHealth.IsUnconscious
                         && (_stance == null || !_stance.IsIncapacitated);
            bool onRoutine = alive && isActiveAndEnabled && _state == EntityState.Idle && _hasRoutine
                             && _pickpocketGlareTarget == null;
            if (_seatedIn != null && (!onRoutine || _seatedIn != _routineSeat || _routineActivity != NpcActivity.Sit))
                ExitSeatPose(_entityHealth == null || !_entityHealth.IsDead);
            if (_activityPerformer == null) return;

            bool arrived = onRoutine && _routineWalk && !_conversing && _routineArrivedFrame == Time.frameCount;
            NpcActivityMode mode = NpcActivityMode.None;
            if (_seatedIn != null) mode = NpcActivityMode.Sit; // seated: talking to the player keeps it seated
            else if (arrived && _routineActivity == NpcActivity.Talk) mode = NpcActivityMode.Talk;
            else if (arrived && _routineActivity == NpcActivity.Work)
            {
                Quaternion facing = _routineSpot != null ? _routineSpot.rotation : _spawnRotation;
                float error = Vector3.SignedAngle(transform.forward, facing * Vector3.forward, Vector3.up);
                bool turning = _animationDriver != null && _animationDriver.IsTurning;
                if (NpcActivityRules.CanWork(_activityPerformer.IsWorking, turning, error, _activityPerformer.SettleAngle))
                    mode = NpcActivityMode.Work;
            }
            Vector3 spot = _routineSpot != null ? _routineSpot.position : _idleOrigin;
            _activityPerformer.Tick(mode, _routineWorkKind, _seatedIn != null ? _seatedIn.SitStateHash : 0, spot);
        }
    }
}
