using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// An NPC that walks up to the player once and opens a topic itself (Nando asking for his fee back after his arena loss).
    /// While <c>_condition</c> is true and <c>_played</c> is not, the first time the NPC is free (on its routine, conscious,
    /// awake) and sees the player within <c>_noticeRadius</c>, it intercepts him (<see cref="EntityBrain.BeginIntercept"/>,
    /// as a toll collector does) and opens <c>_topic</c> as a forced topic; <c>_played</c> is set once the dialogue really
    /// opened, so it never walks up again (expose the same topic through a memory unlocked by <c>_played</c>, not by the
    /// condition: an unanswered plea stays reachable on Talk, and can't be answered before the walk-up forces it again).
    /// The player must have been free (up, no menu or dialogue, no fight) for <c>_quietSeconds</c>, both to set off and to speak, so a
    /// fight that a dialogue starts is never talked into. A fight on the way calls the walk-up off, and he comes again after it.
    /// Reached but a menu still open after <c>_timeout</c> → gives up.
    /// An aborted walk-up (hit, timeout, hostile) re-arms once the player has left the radius. Runtime state is not saved.
    /// Needs <see cref="EntityBrain"/>, <see cref="NPCPresence"/> and <see cref="EntityHealth"/> on the same GameObject.
    /// </summary>
    public class NpcApproachTalk : MonoBehaviour
    {
        private const string TAG = "[NpcApproach]";
        private const float MAX_HEIGHT_DIFFERENCE = 3f;

        private enum Phase { Watching, Approaching, Talking }

        [Tooltip("The NPC walks up only while this fact is true (e.g. WorldFact_Arena_Won_Ebb).")]
        [SerializeField] private Fact _condition;
        [Tooltip("Set once the topic opened: the NPC never walks up again.")]
        [SerializeField] private WorldFact _played;
        [Tooltip("Topic opened on the player once the NPC reaches him (the chain's end closes the dialogue).")]
        [SerializeField] private StartDialogueNode _topic;
        [Tooltip("The player must be this close (flat metres) and in the NPC's sight for it to walk up.")]
        [SerializeField, Min(1f)] private float _noticeRadius = 8f;
        [Tooltip("Off: the NPC knows where the player is (they share a camp) and needs no line of sight.")]
        [SerializeField] private bool _needsSight = true;
        [Tooltip("The NPC stops and talks at this distance.")]
        [SerializeField, Min(0.5f)] private float _talkDistance = 1.8f;
        [Tooltip("Seconds the NPC tries to reach the player before giving up.")]
        [SerializeField, Min(1f)] private float _timeout = 20f;
        [Tooltip("Seconds the player must have been free (no menu, dialogue or fight) before the NPC sets off, and before it speaks.")]
        [SerializeField, Min(0f)] private float _quietSeconds = 1.5f;

        private EntityBrain _brain;
        private NPCPresence _presence;
        private EntityHealth _health;
        private FactionMember _member;
        private Phase _phase = Phase.Watching;
        private bool _armed = true;
        private bool _valid;
        private float _waitedAtPlayer; // reached, waiting for a menu to close
        private float _quietFor;       // seconds the player has been free

        private void Awake()
        {
            _brain = GetComponent<EntityBrain>();
            _presence = GetComponent<NPCPresence>();
            _health = GetComponent<EntityHealth>();
            _member = GetComponent<FactionMember>();
            _valid = _brain != null && _presence != null && _health != null && _member != null &&
                     _condition != null && _played != null && _topic != null;
            if (!_valid)
            {
                GameLog.Error(TAG, $"{name}: needs EntityBrain, NPCPresence, EntityHealth, FactionMember, a condition, a played fact and a topic — disabled");
                enabled = false;
            }
        }

        private void OnDisable()
        {
            if (!_valid) return;
            // Region unload or disable mid-talk: the Core-owned dialogue outlives the NPC — close the one it opened.
            if (_phase == Phase.Talking && !CursorManager.IsLocked) _presence.RequestDialogueClose();
            if (_phase == Phase.Approaching || _phase == Phase.Talking) _brain.EndIntercept();
            _phase = Phase.Watching;
        }

        private void Update()
        {
            FactionMember player = TargetRegistry.Player;
            if (player == null || player.Damageable == null) return;

            switch (_phase)
            {
                case Phase.Watching:    TickWatching(player);    break;
                case Phase.Approaching: TickApproaching(player); break;
                case Phase.Talking:     TickTalking();           break;
            }
        }

        private void TickWatching(FactionMember player)
        {
            Vector3 offset = player.Transform.position - transform.position;
            bool inRadius = NpcApproachRules.IsInRadius(new Vector2(offset.x, offset.z).magnitude, offset.y, _noticeRadius,
                MAX_HEIGHT_DIFFERENCE);
            if (!inRadius)
            {
                _armed = true;
                _quietFor = _quietSeconds; // a player who walks in is busy or not from his first frame in the radius
                return;
            }

            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return;
            bool playerUp = !player.Damageable.IsDead && !player.Damageable.IsUnconscious;
            bool playerFighting = EntityBrain.IsAnyFighting(player);
            _quietFor = NpcApproachRules.QuietFor(_quietFor, Time.deltaTime, CursorManager.IsLocked, playerUp, playerFighting);
            bool npcFree = _brain.IsInNonCombatRoutine && !_health.IsDead && !_health.IsUnconscious;
            bool hostile = PlayerRelationship.AreHostile(_member.Faction, player.Faction);
            // Sight (a raycast) last, only once every cheap gate passed.
            if (!NpcApproachRules.ShouldApproach(wsm.GetFact(_condition), wsm.GetFact(_played), _armed, CursorManager.IsLocked,
                    playerUp, playerFighting, npcFree, hostile, true, true)) return;
            if (_quietFor < _quietSeconds) return;
            if (_needsSight && !_brain.SeesTheftBy(player)) return;

            if (!_brain.BeginIntercept(player, _talkDistance, _timeout)) return;
            _phase = Phase.Approaching;
            _waitedAtPlayer = 0f;
            GameLog.Info(TAG, $"{name} saw the player — walks up to talk ({_topic.name})");
        }

        private void TickApproaching(FactionMember player)
        {
            // The player spoke to him first, on the way or beside him, and has answered: nothing is left to ask.
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm != null && wsm.GetFact(_played))
            {
                if (!CursorManager.IsLocked) return; // that talk is still open
                _brain.EndIntercept();
                EndEncounter("already asked", rearm: false);
                return;
            }

            // His own fight with the player is no interruption by somebody else: he doesn't come back to chat right after it.
            if (_brain.IsFightingOrEngaging(player))
            {
                if (!_brain.IsFighting(player)) return; // staggered: he engages once he is up
                _brain.ClearIntercept();
                EndEncounter("the player attacked him", rearm: false);
                return;
            }

            bool playerUp = !player.Damageable.IsDead && !player.Damageable.IsUnconscious;
            bool playerFighting = EntityBrain.IsAnyFighting(player);
            _quietFor = NpcApproachRules.QuietFor(_quietFor, Time.deltaTime, CursorManager.IsLocked, playerUp, playerFighting);
            if (NpcApproachRules.CallsOff(playerUp, playerFighting))
            {
                _brain.EndIntercept();
                EndEncounter("the player is in a fight or down, he comes again later", rearm: true);
                return;
            }

            switch (_brain.Intercept)
            {
                case EntityBrain.InterceptStatus.Reached:
                    OpenTopic(player);
                    return;
                case EntityBrain.InterceptStatus.Approaching:
                    return; // the intercept's own timeout ends a chase the NPC can't win
                default: // Aborted (hit, hostile, timeout, own knockout) or cleared elsewhere
                    _brain.ClearIntercept();
                    EndEncounter("walk-up aborted", rearm: false);
                    return;
            }
        }

        private void OpenTopic(FactionMember player)
        {
            // A menu opened since he reached the player: wait, but not forever (the brain stops its own timeout once the
            // target is reached).
            if (!CursorManager.IsLocked)
            {
                _waitedAtPlayer += Time.deltaTime;
                if (!NpcApproachRules.GivesUpWaiting(_waitedAtPlayer, _timeout)) return;
                _brain.EndIntercept();
                EndEncounter("a menu stayed open", rearm: false);
                return;
            }

            // A dialogue has just closed: it may start a fight, and it is no moment to be spoken to again.
            if (_quietFor < _quietSeconds) return;
            Vector3 offset = player.Transform.position - transform.position;
            if (NpcApproachRules.HasWalkedOff(new Vector2(offset.x, offset.z).magnitude, _talkDistance))
            {
                _brain.EndIntercept();
                EndEncounter("the player walked off, he follows", rearm: true);
                return;
            }

            // Handled synchronously: an opened dialogue has unlocked the cursor by now. Still locked = refused (another
            // dialogue open, misconfigured node): try again later.
            if (!_presence.RequestForcedTopic(_topic) || CursorManager.IsLocked)
            {
                _brain.EndIntercept();
                EndEncounter("the topic could not open", rearm: false);
                return;
            }
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm != null) wsm.SetFact(_played, true);
            _phase = Phase.Talking;
            GameLog.Info(TAG, $"{name} opened '{_topic.name}' on the player");
        }

        private void TickTalking()
        {
            // Hit / disturbed while talking: the intercept ends under us. Close the dialogue he opened.
            if (_brain.Intercept != EntityBrain.InterceptStatus.Reached)
            {
                if (!CursorManager.IsLocked) _presence.RequestDialogueClose();
                _brain.ClearIntercept();
                EndEncounter("disturbed during the talk", rearm: false);
                return;
            }
            if (!CursorManager.IsLocked) return; // dialogue still open
            _brain.EndIntercept();
            EndEncounter("talk over", rearm: false);
        }

        // rearm = false: waits for the player to leave the notice radius before walking up again.
        private void EndEncounter(string reason, bool rearm)
        {
            _phase = Phase.Watching;
            _armed = rearm;
            GameLog.Info(TAG, $"{name}: walk-up over — {reason}");
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, _noticeRadius);
        }
#endif
    }
}
