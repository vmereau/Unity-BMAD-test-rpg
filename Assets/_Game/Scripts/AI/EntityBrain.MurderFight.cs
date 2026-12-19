using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dialogue;
using Game.Factions;
using Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace Game.AI
{
    // The witnessed-murder fight (spec-murder-fight), brain side: a witness of the player's murder fights him to the death
    // or runs from him (Fleeing); a fighter walks up to the downed player and stomps him (ExecutingPlayer). MurderFight
    // holds the pending murder and decides who does what; the brain only acts.
    public partial class EntityBrain
    {
        private MurderRole _murderRole;

        // Fleeing
        private Vector3 _fleeDestination;
        private bool _fleeCornered;
        private float _fleeRetryAt;

        // ExecutingPlayer
        private enum ExecutePhase { Approach, Align, Stomp }
        private ExecutePhase _executePhase;
        private FactionMember _executeTarget;
        private IExecutable _executeVictim;
        private float _executeElapsed;
        private bool _executeImpactDone;
        private bool _executeAnimating;
        private Vector3 _executeAlignFrom;
        private Vector3 _executeAlignTo;
        private Quaternion _executeRotFrom;
        private Quaternion _executeRotTo;

        // Flee leg directions tried in turn around "straight away from the player" (degrees): structural, not a tunable.
        private static readonly float[] FLEE_ANGLES = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

        /// <summary>This NPC's part in the pending murder (<see cref="MurderRole.Out"/> = none).</summary>
        public MurderRole MurderRole => _murderRole;

        /// <summary>Alive (unconscious counts): a living witness makes the murder final.</summary>
        public bool IsAliveForMurder => _entityHealth != null && !_entityHealth.IsDead && _state != EntityState.Dead;

        /// <summary>Alive and conscious: a fighter able to come and execute the downed player.</summary>
        public bool IsConsciousAlive => IsAliveForMurder && !_entityHealth.IsUnconscious;

        public bool IsExecutingPlayer => _state == EntityState.ExecutingPlayer;

        /// <summary>Free to go and execute the downed player now (not fleeing, asleep, staggered or already executing).</summary>
        public bool CanBeginExecutingPlayer =>
            _started && isActiveAndEnabled && IsConsciousAlive && _agent != null && _agent.isActiveAndEnabled &&
            _agent.isOnNavMesh && (_stance == null || !_stance.IsIncapacitated) &&
            _state != EntityState.Sleeping && _state != EntityState.Fleeing && _state != EntityState.ExecutingPlayer;

        // Dialogue (NPCPresence) is refused while running from the player or stomping him, like a fight.
        bool ICombatStateProvider.IsInCombat =>
            IsInCombat || _state == EntityState.Fleeing || _state == EntityState.ExecutingPlayer;

        private bool CanFightMurder => _meleeAttacker != null && _persistentID != null && _persistentID.Entity != null &&
                                       _persistentID.Entity.DetectionRange > 0f;

        // ── Witnesses ─────────────────────────────────────────────────────────

        /// <summary>
        /// Fills <paramref name="into"/> with every enabled brain that witnesses <paramref name="killer"/> murdering
        /// <paramref name="victim"/> now: <see cref="WouldWitnessMurder"/>, or a crowd spectator alive, conscious and awake
        /// (it watches the fight). Cleared first.
        /// </summary>
        public static void CollectMurderWitnesses(FactionMember killer, EntityHealth victim, List<EntityBrain> into)
        {
            if (into == null) return;
            into.Clear();
            for (int i = 0; i < _active.Count; i++)
            {
                EntityBrain brain = _active[i];
                if (brain == null) continue;
                if (brain.WouldWitnessMurder(killer, victim) || brain.IsSpectatorWitness(victim)) into.Add(brain);
            }
        }

        // A crowd watching a fight near the body (within this NPC's own sight range of it): it watches the stomp.
        private bool IsSpectatorWitness(EntityHealth victim)
        {
            if (!_spectating || !_started || victim == null || _entityHealth == null || _entityHealth == victim ||
                _entityHealth.IsDead || _entityHealth.IsUnconscious || _state == EntityState.Sleeping ||
                (_stance != null && _stance.IsIncapacitated) || _persistentID == null || _persistentID.Entity == null)
                return false;
            float range = Mathf.Max(_persistentID.Entity.DetectionRange, _persistentID.Entity.DisengageRange);
            return (victim.transform.position - transform.position).sqrMagnitude <= range * range;
        }

        /// <summary>What this witness does about the player's murder of <paramref name="victim"/> (pure rules).</summary>
        public MurderRole ClassifyMurderWitness(EntityHealth victim)
        {
            if (_selfFactionMember == null || _persistentID == null || _persistentID.Entity == null) return MurderRole.Out;
            bool personalFriend = PlayerRelationship.IsFriendlyByOverride(_selfFactionMember);
            bool hostile = PlayerRelationship.Of(_selfFactionMember) == RelationshipTier.Hostile;
            CombatStyleSO style = _persistentID.Entity.CombatStyle;
            return MurderFightRules.Classify(personalFriend, hostile, IsEnemyOfVictim(victim), CanFightMurder,
                style != null && style.fleesLethalFight);
        }

        // One of this NPC's factions (combat + service) is hostile to one of the victim's, by the combat lists or the
        // catalog pair relation: it doesn't mourn an enemy.
        private bool IsEnemyOfVictim(EntityHealth victim)
        {
            if (victim == null) return false;
            var own = new List<FactionSO>(2);
            var theirs = new List<FactionSO>(2);
            AddFactions(_persistentID, _selfFactionMember, own);
            AddFactions(victim.GetComponent<PersistentID>(), victim.GetComponent<FactionMember>(), theirs);
            PlayerFactionState state = PlayerRelationship.CurrentState;
            foreach (FactionSO a in own)
                foreach (FactionSO b in theirs)
                {
                    if (a == b) continue;
                    if (a.IsHostileTo(b) || b.IsHostileTo(a)) return true;
                    if (state != null && state.AreFactionsHostile(a, b)) return true;
                }
            return false;
        }

        private static void AddFactions(PersistentID id, FactionMember member, List<FactionSO> into)
        {
            if (id != null && id.Entity is Game.NPC.NPCEntity npc) ShunnedRules.AddNpcFactions(npc, into);
            else if (member != null && member.Faction != null) into.Add(member.Faction);
        }

        /// <summary>
        /// Takes part in the pending murder: a fighter brawls the player armed and to the death (the pair is lethal while it
        /// <see cref="FactionMember.ReportsMurder"/>), a fleer runs. A crowd lets it go (it is no spectator any more).
        /// </summary>
        public void JoinMurder(MurderRole role, FactionMember player, bool bark)
        {
            if (!MurderFightRules.Reports(role) || player == null) return;
            _murderRole = role;
            _selfFactionMember.ReportsMurder = true;
            _spectating = false;
            _friendlyGraceUntil = float.NegativeInfinity;
            if (_state == EntityState.Dead || _entityHealth.IsDead || _entityHealth.IsUnconscious) return;
            if (role == MurderRole.Fight)
            {
                if (StartBrawl(player)) { if (bark) RaiseMurderBark(BarkKind.MurderAlert); }
                else GameLog.Warn(TAG, $"{gameObject.name} can't brawl the murderer now — it hunts him once it sees him again");
            }
            else BeginFleeing(player, bark);
        }

        /// <summary>The murder is over (final, no crime, or a load): back to an ordinary NPC; a fleer stops running.</summary>
        public void LeaveMurder()
        {
            if (_murderRole == MurderRole.Out) return;
            _murderRole = MurderRole.Out;
            if (_selfFactionMember != null) _selfFactionMember.ReportsMurder = false;
            if (_state == EntityState.ExecutingPlayer) AbortExecutingPlayer("the murder is over");
            if (_state == EntityState.Fleeing)
            {
                _currentTarget = null;
                if (_perception != null) _perception.ResetPerception();
                if (isActiveAndEnabled) ResumeNonCombat();
                else _state = EntityState.Idle;
            }
        }

        /// <summary>
        /// Hunting the player for the murder (or running from him, or stomping him): engaging, attacking, searching,
        /// fleeing or executing. The murder settles once no witness does.
        /// </summary>
        public bool IsHuntingMurderer(FactionMember player)
        {
            if (_murderRole == MurderRole.Out || !isActiveAndEnabled || !IsConsciousAlive || player == null) return false;
            switch (_state)
            {
                case EntityState.Engaging:
                case EntityState.Attacking:
                case EntityState.Warning:
                    return _currentTarget == player;
                case EntityState.Searching:
                    return !_searchInvestigating && _meleeAttacker != null && _meleeAttacker.AggroTarget == player;
                case EntityState.Fleeing:
                case EntityState.ExecutingPlayer:
                    return true;
                default:
                    return _engageAfterRecovery && _currentTarget == player;
            }
        }

        // Re-detected the player while the murder is pending: a fighter engages at once (no warning), a fleer runs again.
        private bool TryRespondAsMurderWitness()
        {
            if (_murderRole == MurderRole.Out || _currentTarget == null || !_currentTarget.IsPlayer ||
                !MurderFight.IsHunting(_selfFactionMember)) return false;
            FactionMember player = _currentTarget;
            if (_murderRole == MurderRole.Fight)
            {
                if (_searchInvestigating) _searchInvestigating = false;
                if (!StartBrawl(player)) return false; // the ordinary response runs
                RaiseMurderBark(BarkKind.MurderAlert);
                return true;
            }
            BeginFleeing(player, bark: false);
            return true;
        }

        // Hit by the player: a fleer that can fight turns on him (to the death); one that can't keeps running.
        private void ReactToMurdererHit(FactionMember player)
        {
            MurderRole promoted = MurderFightRules.OnHitByPlayer(_murderRole, CanFightMurder);
            if (promoted != _murderRole)
            {
                _murderRole = promoted;
                GameLog.Info(TAG, $"{gameObject.name} was hit by the murderer — fights back now");
            }
            if (_murderRole == MurderRole.Fight)
            {
                if (!IsFighting(player) && StartBrawl(player)) RaiseMurderBark(BarkKind.MurderAlert);
                return;
            }
            if (_state == EntityState.Fleeing) PickFleeLeg(player);
            else BeginFleeing(player, bark: false);
        }

        // The witness's target, the player, is down (awaiting execution) or dead: only the executioner goes to him.
        private bool IsDownedMurderer(FactionMember target) =>
            _murderRole != MurderRole.Out && target != null && target.IsPlayer && target.Damageable != null &&
            target.Damageable.IsUnconscious;

        // Engaging / Attacking a target that is no longer valid: a witness never loots the murderer, it stands back.
        private bool StandDownFromMurderer()
        {
            if (_murderRole == MurderRole.Out || _currentTarget == null || !_currentTarget.IsPlayer) return false;
            GameLog.Info(TAG, $"{gameObject.name}: the murderer is down — stands back");
            DisengageFromCombat();
            return true;
        }

        private void RaiseMurderBark(BarkKind kind)
        {
            CombatConfigSO config = _entityHealth != null ? _entityHealth.CombatConfig : null;
            BarkSetSO shared = config == null ? null
                : kind == BarkKind.MurderAlert ? config.murderAlertBarks
                : kind == BarkKind.MurderFlee ? config.murderFleeBarks
                : config.murderExecuteBarks;
            RaiseLootBark(kind, shared);
        }

        // ── Fleeing ───────────────────────────────────────────────────────────

        private void BeginFleeing(FactionMember from, bool bark)
        {
            if (from == null || _state == EntityState.Dead) return;
            if (_state == EntityState.Sleeping) { ExitSleepPose(true); StartWaitingForQuiet(); }
            if (_state == EntityState.ExecutingPlayer) CleanupExecutingPlayer();
            ClearIntercept();
            StopLooting();
            _animationDriver?.SetWarning(false);
            SetCombatState(false);
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            _currentTarget = from;
            if (PerceptionActive && from.StealthTarget != null) _perception.ForceAware(from);
            _state = EntityState.Fleeing;
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.stoppingDistance = 0f;
                _agent.speed = _persistentID.Entity.EngageSpeed;
            }
            PickFleeLeg(from);
            if (bark) RaiseMurderBark(BarkKind.MurderFlee);
            GameLog.Info(TAG, $"{gameObject.name} runs from {from.Transform.name}");
        }

        private void HandleFleeing()
        {
            FactionMember from = _currentTarget;
            if (!IsLive(from) || _murderRole == MurderRole.Out) { StopFleeing("nothing to run from"); return; }

            Vector3 offset = from.Transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            bool unseen = PerceptionActive && _perception.TimeSinceSeen >= _persistentID.Entity.LoseSightTime;
            if (distance > _persistentID.Entity.DisengageRange || unseen)
            {
                StopFleeing(unseen ? "lost sight of the murderer" : "far enough from the murderer");
                return;
            }
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh || _agent.pathPending) return;
            if (_agent.isStopped) _agent.isStopped = false; // a stagger restored a stopped agent
            if (_fleeCornered)
            {
                // Nowhere to run: it cowers where it stands and looks again a little later.
                if (Time.time >= _fleeRetryAt) PickFleeLeg(from);
                return;
            }
            bool arrived = _agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                           _agent.remainingDistance <= _persistentID.Entity.WaypointArrivalThreshold;
            // The player cut ahead of it: the leg leads toward him now.
            bool cutOff = (_fleeDestination - from.Transform.position).sqrMagnitude <
                          (_fleeDestination - transform.position).sqrMagnitude;
            if (arrived || cutOff) PickFleeLeg(from);
        }

        // A leg of murderFleeDistance away from the player, on the NavMesh, farther from him than it stands now; the
        // directions around "straight away" are tried in turn (a wall, the river).
        private void PickFleeLeg(FactionMember from)
        {
            if (from == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;
            CombatConfigSO config = _entityHealth.CombatConfig;
            float legLength = config != null ? config.murderFleeDistance : _persistentID.Entity.DisengageRange;
            Vector3 here = transform.position;
            Vector3 away = here - from.Transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
            away.Normalize();
            float nearSqr = (here - from.Transform.position).sqrMagnitude;
            for (int i = 0; i < FLEE_ANGLES.Length; i++)
            {
                Vector3 target = here + Quaternion.Euler(0f, FLEE_ANGLES[i], 0f) * away * legLength;
                if (!NavMesh.SamplePosition(target, out NavMeshHit hit, legLength * 0.5f, NavMesh.AllAreas)) continue;
                if ((hit.position - from.Transform.position).sqrMagnitude <= nearSqr) continue;
                if (!_agent.SetDestination(hit.position)) continue;
                _fleeDestination = hit.position;
                _fleeCornered = false;
                return;
            }
            // Cornered (a wall, the river, the player in the only way out): stand still and try again later.
            _fleeCornered = true;
            _fleeRetryAt = Time.time + _persistentID.Entity.LoseSightTime;
            _fleeDestination = here;
            _agent.ResetPath();
        }

        private void StopFleeing(string reason)
        {
            GameLog.Info(TAG, $"{gameObject.name} stops running — {reason}");
            _currentTarget = null;
            _fleeCornered = false;
            if (_perception != null) _perception.ResetPerception();
            ResumeNonCombat();
        }

        // ── Executing the downed player ───────────────────────────────────────

        /// <summary>
        /// Walks up to the downed <paramref name="player"/>, aligns like the player's stomp, says its line and stomps him;
        /// the clip's <c>ExecuteImpact</c> kills him. False when it isn't free or he can't be executed.
        /// </summary>
        public bool BeginExecutingPlayer(FactionMember player)
        {
            if (!CanBeginExecutingPlayer || player == null) return false;
            if (!(player.Damageable is IExecutable victim) || !victim.CanBeExecuted) return false;
            if (_entityHealth.CombatConfig == null) return false;

            ClearIntercept();
            StopLooting();
            EndTactics();
            _animationDriver?.SetWarning(false);
            SetCombatState(false);
            if (_meleeAttacker != null) _meleeAttacker.EndAttack();
            ClearKnockedOutVictim();
            _currentTarget = null;
            _executeTarget = player;
            _executeVictim = victim;
            _executePhase = ExecutePhase.Approach;
            _executeElapsed = 0f;
            _executeImpactDone = false;
            _executeAnimating = false;
            _state = EntityState.ExecutingPlayer;
            _agent.isStopped = false;
            _agent.stoppingDistance = 0f;
            _agent.speed = _persistentID.Entity.BaseSpeed;
            if (!_agent.SetDestination(ExecuteStance().position))
            {
                AbortExecutingPlayer("can't reach the player");
                return false;
            }
            GameLog.Info(TAG, $"{gameObject.name} walks up to execute the downed {player.Transform.name}");
            return true;
        }

        private (Vector3 position, float yaw) ExecuteStance() =>
            ExecuteMath.AlignStance(transform.position, transform.forward, _executeVictim.ExecutePoint,
                _entityHealth.CombatConfig.executeFootOffset);

        private void HandleExecutingPlayer()
        {
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (_executeVictim == null || (Object)(Component)_executeVictim == null || config == null)
            {
                AbortExecutingPlayer("no target");
                return;
            }
            if (!_executeImpactDone && !_executeVictim.CanBeExecuted)
            {
                AbortExecutingPlayer("the player is no longer down");
                return;
            }

            switch (_executePhase)
            {
                case ExecutePhase.Approach:
                {
                    if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) { AbortExecutingPlayer("off the NavMesh"); return; }
                    Vector3 chest = _executeVictim.ExecutePoint;
                    Vector3 toChest = chest - transform.position;
                    float height = Mathf.Abs(toChest.y); // a ledge or a deck between them: keep walking
                    toChest.y = 0f;
                    if (toChest.magnitude <= config.executeRange && height <= config.executeRange)
                    {
                        BeginExecuteAlign(config);
                        return;
                    }
                    if (_agent.pathPending) return;
                    if (_agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                        (_agent.pathStatus == NavMeshPathStatus.PathPartial &&
                         _agent.remainingDistance <= _persistentID.Entity.WaypointArrivalThreshold))
                    {
                        AbortExecutingPlayer("can't reach the player");
                        return;
                    }
                    if (!_agent.SetDestination(ExecuteStance().position)) AbortExecutingPlayer("can't reach the player");
                    return;
                }
                case ExecutePhase.Align:
                {
                    _executeElapsed += Time.deltaTime;
                    float duration = config.executeAlignDuration;
                    float before = duration > 0f ? Mathf.Clamp01((_executeElapsed - Time.deltaTime) / duration) : 0f;
                    float now = duration > 0f ? Mathf.Clamp01(_executeElapsed / duration) : 1f;
                    Vector3 delta = Vector3.Lerp(_executeAlignFrom, _executeAlignTo, now) -
                                    Vector3.Lerp(_executeAlignFrom, _executeAlignTo, before);
                    delta.y = 0f;
                    if (_agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.Move(delta);
                    transform.rotation = Quaternion.Slerp(_executeRotFrom, _executeRotTo, now);
                    if (now < 1f) return;
                    _executePhase = ExecutePhase.Stomp;
                    _executeElapsed = 0f;
                    _executeAnimating = true;
                    _animationDriver?.SetExecuting(true);
                    RaiseMurderBark(BarkKind.MurderExecute);
                    GameLog.Info(TAG, $"{gameObject.name} stomps the downed {_executeTarget.Transform.name}");
                    return;
                }
                case ExecutePhase.Stomp:
                {
                    _executeElapsed += Time.deltaTime;
                    // Watchdogs: the impact at the clip's length, the end a margin later (events missing / clip cut).
                    if (!_executeImpactDone && _executeElapsed >= config.executeClipDuration) ExecuteImpactNow("watchdog");
                    if (_executeElapsed >= config.executeClipDuration + config.executeWatchdogMargin)
                        FinishExecutingPlayer("watchdog");
                    return;
                }
            }
        }

        private void BeginExecuteAlign(CombatConfigSO config)
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
            var (pos, yaw) = ExecuteStance();
            _executeAlignFrom = transform.position;
            _executeAlignTo = pos;
            _executeRotFrom = transform.rotation;
            _executeRotTo = Quaternion.Euler(0f, yaw, 0f);
            _executeElapsed = 0f;
            _executePhase = ExecutePhase.Align;
        }

        /// <summary>Execute clip event (<c>EntityAnimationEventReceiver</c>): the foot lands — the player dies.</summary>
        public void OnExecuteImpact()
        {
            if (_state != EntityState.ExecutingPlayer || _executePhase != ExecutePhase.Stomp || _executeImpactDone) return;
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config != null && _executeElapsed < config.executeMinEventDelay) return; // a stale event of another clip
            ExecuteImpactNow("impact");
        }

        /// <summary>Execute clip event: the stomp is over — back to its routine.</summary>
        public void OnExecuteEnd()
        {
            if (_state != EntityState.ExecutingPlayer || _executePhase != ExecutePhase.Stomp) return;
            CombatConfigSO config = _entityHealth.CombatConfig;
            if (config != null && _executeElapsed < config.executeMinEventDelay) return;
            if (!_executeImpactDone) ExecuteImpactNow("end before impact");
            FinishExecutingPlayer("finished");
        }

        private void ExecuteImpactNow(string reason)
        {
            _executeImpactDone = true;
            if (_executeVictim != null && _executeVictim.Execute(gameObject))
                GameLog.Info(TAG, $"{gameObject.name} executed the player ({reason})");
            else
                GameLog.Info(TAG, $"{gameObject.name}: stomp landed but the player could no longer be executed");
        }

        private void FinishExecutingPlayer(string reason)
        {
            GameLog.Info(TAG, $"{gameObject.name} ends its execute ({reason})");
            CleanupExecutingPlayer();
            ResumeNonCombat();
        }

        /// <summary>Gives up the execute (hit, can't reach, the player got up, the murder ended): back to its routine.</summary>
        public void AbortExecutingPlayer(string reason)
        {
            if (_state != EntityState.ExecutingPlayer) return;
            GameLog.Info(TAG, $"{gameObject.name} gives up the execute — {reason}");
            CleanupExecutingPlayer();
            if (isActiveAndEnabled && IsConsciousAlive) ResumeNonCombat();
            else _state = EntityState.Idle;
        }

        // Clip, fields and the agent back to normal; the caller picks the next state.
        private void CleanupExecutingPlayer()
        {
            if (_executeAnimating && _animationDriver != null) _animationDriver.SetExecuting(false);
            _executeAnimating = false;
            _executeImpactDone = false;
            _executeTarget = null;
            _executeVictim = null;
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = false;
            if (_state == EntityState.ExecutingPlayer) _state = EntityState.Idle;
        }

        // ── Fight record ──────────────────────────────────────────────────────

        /// <summary>The enabled brain whose save key (KilledFact GUID) is <paramref name="key"/>, or null.</summary>
        public static EntityBrain FindByFightKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i] != null && _active[i].FightRecordKey == key) return _active[i];
            return null;
        }

        /// <summary>This witness for the save: role, and where it runs (a fighter's spot is its own fighter entry).</summary>
        public MurderWitnessSaveData CaptureMurderWitness()
        {
            string key = FightRecordKey;
            if (key == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name} witnessed the murder but has no KilledFact GUID — not saved");
                return null;
            }
            return new MurderWitnessSaveData
            {
                key = key,
                role = MurderFightRules.RoleName(_murderRole),
                hunting = TargetRegistry.Player != null && IsHuntingMurderer(TargetRegistry.Player),
                position = SVector3.From(transform.position),
                rotation = SQuaternion.From(transform.rotation),
                health = _entityHealth != null ? _entityHealth.CurrentHealth : 0f,
            };
        }

        /// <summary>
        /// Load: back in the murder with its role. A fighter that hunted the player when saved brawls him again (one in a
        /// fight already came back through its fighter entry); a fleer goes back to its spot and its health and runs on.
        /// </summary>
        public void RestoreMurderWitness(MurderRole role, MurderWitnessSaveData saved)
        {
            FactionMember player = TargetRegistry.Player;
            if (!MurderFightRules.Reports(role) || player == null || saved == null || _selfFactionMember == null) return;
            _murderRole = role;
            _selfFactionMember.ReportsMurder = true;
            _spectating = false;
            if (!saved.hunting || _entityHealth.IsDead || _entityHealth.IsUnconscious) return;
            if (role == MurderRole.Fight)
            {
                if (!IsFighting(player) && StartBrawl(player))
                    GameLog.Info(TAG, $"{gameObject.name} hunts the player again (load)");
                return;
            }
            PlaceForFightRestore(saved.position.To(), saved.rotation.To());
            _previousHealth = 0f; // below any restored value: never read as a hit
            _entityHealth.RestoreHealth(saved.health);
            _previousHealth = _entityHealth.CurrentHealth;
            BeginFleeing(player, bark: false);
            GameLog.Info(TAG, $"{gameObject.name} runs from the player again (load)");
        }
    }
}
