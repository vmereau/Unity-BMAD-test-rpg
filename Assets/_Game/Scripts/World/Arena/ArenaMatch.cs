using Game.AI;
using Game.Core;
using Game.Inventory;
using Game.Player;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Runs the arena's fights at the fight pit (spec-arena-fights-4-one-fight, fight-rules.md). The next fight is the
    /// first rung of <c>_ladder</c> neither won nor with a dead fighter (spec-arena-fights-6-full-ladder): a dead man is
    /// skipped, a dead or beaten champion ends the chain. The dialogue does the asking (memories on <c>_signedUpFact</c>, the hour
    /// window and <see cref="BareHandedFact"/>); this component reacts to the choice signals:
    /// sign-up (fee already paid) → saving blocked, the fighter's routine suspended, he walks to <c>_waitSpot</c>;
    /// challenge → once the dialogue closes, a solo fist brawl. Endings: fighter knocked out = win (won fact; the
    /// organiser pays the purse later), player knocked out by him = loss (he robs him through the normal knockout
    /// looting), player out of the ring or drawing with a weapon equipped = forfeit (the fight stops at once), the window
    /// closing before the fight = sign-up dropped. Every ending, and <c>OnDisable</c>, releases the save block, the
    /// signed-up fact and the routine. Runtime state is not saved: saving is blocked whenever it is not Idle. An optional
    /// <see cref="ArenaCrowd"/> watches from the stands (spec-arena-fights-7-crowd).
    /// </summary>
    public class ArenaMatch : MonoBehaviour
    {
        private const string TAG = "[Arena]";

        private enum Phase { Idle, SignedUp, Challenged, Fighting }

        [Tooltip("The ladder (Data/Arena/ArenaLadder_*). The next fight is the first neither won nor with a dead fighter.")]
        [SerializeField] private ArenaLadderSO _ladder;
        [Tooltip("Set on every win, whatever the rung: the first win opens the trainer (spec-arena-fights-6-full-ladder).")]
        [SerializeField] private WorldFact _anyWinFact;
        [Tooltip("Sign-up hours (19–23). A sign-up whose fight hasn't started is dropped when it ends. Null = no closing.")]
        [SerializeField] private HourWindowFact _window;
        [Tooltip("True from the sign-up to the end of the fight. Read by the organiser's and the fighter's memories.")]
        [SerializeField] private WorldFact _signedUpFact;
        [Tooltip("Centre of the ring floor. Null = this transform.")]
        [SerializeField] private Transform _ringCentre;
        [Tooltip("Flat distance from the centre beyond which the player has left the ring (forfeit).")]
        [SerializeField, Min(1f)] private float _ringRadius = 6f;
        [Tooltip("Height above the centre beyond which the player is on the lining or climbing out (forfeit).")]
        [SerializeField, Min(0.1f)] private float _maxHeight = 0.9f;
        [Tooltip("Where the fighter waits in the ring for the player's challenge.")]
        [SerializeField] private Transform _waitSpot;
        [Tooltip("Listened to: the sign-up and challenge choices (OnDialogueSignal).")]
        [SerializeField] private GameEventSO_DialogueSignal _onDialogueSignal;
        [Tooltip("Optional: the stands' crowd (spec-arena-fights-7-crowd), gathered at the sign-up and sent home after the end.")]
        [SerializeField] private ArenaCrowd _crowd;

        private Phase _phase = Phase.Idle;
        private ArenaFightSO _fight;
        private EntityBrain _fighter;
        private EntityHealth _fighterHealth;
        private NpcRoutine _fighterRoutine;
        private bool _fighterFoughtPlayerLastFrame;
        private bool _valid;
        private bool _anyWinBackfilled;

        private Transform Centre => _ringCentre != null ? _ringCentre : transform;

        private void Awake()
        {
            _valid = _ladder != null && _signedUpFact != null && _anyWinFact != null && _waitSpot != null &&
                     _onDialogueSignal != null;
            if (!_valid)
            {
                GameLog.Error(TAG, $"{name}: needs a ladder, a signed-up fact, an any-win fact, a wait spot and _onDialogueSignal — arena disabled");
                return;
            }
            string problem = _ladder.Problem();
            if (problem == null) return;
            GameLog.Error(TAG, $"{name}: ladder '{_ladder.name}' {problem} — arena disabled");
            _valid = false;
        }

        // A save made before the any-win fact existed may hold a won rung without it: the trainer would stay shut.
        // An older save holds a won fact but no any-win fact: set it once. Waits for the load to finish, since a fact set
        // before QuestEventsManager.ReseedState would compare quests against the previous session's state (stale banners).
        private void BackfillAnyWin()
        {
            if (_anyWinBackfilled) return;
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) return;
            _anyWinBackfilled = true;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null || wsm.GetFact(_anyWinFact)) return;
            _ladder.ReadState(wsm, out bool[] won, out _);
            if (System.Array.IndexOf(won, true) >= 0) wsm.SetWorldEvent(_anyWinFact, true);
        }

        private void OnEnable()
        {
            if (_valid) _onDialogueSignal.AddListener(HandleDialogueSignal);
        }

        private void OnDisable()
        {
            if (!_valid) return;
            _onDialogueSignal.RemoveListener(HandleDialogueSignal);
            if (_phase != Phase.Idle) Release("arena disabled (region unload)", stopFighter: true);
        }

        private void Update()
        {
            if (!_valid) return;
            BackfillAnyWin();
            if (_phase == Phase.Idle) return;
            FactionMember player = TargetRegistry.Player;
            if (player == null || player.Damageable == null || _fighter == null || _fighterHealth == null)
            {
                Release("fighter or player gone", stopFighter: true);
                return;
            }
            bool foughtLastFrame = _fighterFoughtPlayerLastFrame;
            _fighterFoughtPlayerLastFrame = _fighter.IsFighting(player);

            switch (_phase)
            {
                case Phase.SignedUp:   TickSignedUp(); break;
                case Phase.Challenged: TickChallenged(player); break;
                case Phase.Fighting:   TickFighting(player, foughtLastFrame); break;
            }
        }

        // --- Phases ---

        private void TickSignedUp()
        {
            if (_fighterHealth.IsDead) { Release("fighter died before the fight"); return; }
            if (WindowClosed()) Release("window closed before the fight — fee lost");
        }

        // The challenge was picked: start once the dialogue has closed (the brain stops and faces the player meanwhile)
        // and both men stand in the ring, so a challenge made outside, or before the fighter got there, waits.
        private void TickChallenged(FactionMember player)
        {
            if (_fighterHealth.IsDead) { Release("fighter died before the fight"); return; }
            if (WindowClosed()) { Release("window closed before the fight — fee lost"); return; }
            if (!ArenaRules.CanStart(CursorManager.IsLocked, !IsOutOfRing(player), IsFighterInRing())) return;
            if (_fighter.StartBrawl(player, useFists: true, solo: true))
            {
                _phase = Phase.Fighting;
                _fighterFoughtPlayerLastFrame = true;
                if (_crowd != null) _crowd.FightStarted(_fighter);
                GameLog.Info(TAG, $"{_fight.name}: the fight starts");
                return;
            }
            GameLog.Warn(TAG, $"{_fight.name}: {_fighter.name} can't fight now — still signed up, talk to him again");
            _phase = Phase.SignedUp;
        }

        private void TickFighting(FactionMember player, bool foughtLastFrame)
        {
            // He goes Looting the frame he knocks the player out, so read the previous frame too (as TollGate does).
            bool fighterInvolved = foughtLastFrame || _fighter.IsFighting(player);
            ArenaEnding ending = ArenaRules.Evaluate(_fighterHealth.IsDead, _fighterHealth.IsUnconscious,
                player.Damageable.IsUnconscious && fighterInvolved, IsForfeit(player), _fighter.IsFighting(player));
            switch (ending)
            {
                case ArenaEnding.Ongoing:
                    return;
                case ArenaEnding.Win:
                    if (_crowd != null) _crowd.Ended(ArenaCrowdEvent.Win);
                    if (WorldStateManager.Instance != null)
                    {
                        WorldStateManager.Instance.SetWorldEvent(_fight.wonFact, true);
                        WorldStateManager.Instance.SetWorldEvent(_anyWinFact, true);
                    }
                    Release("fighter knocked out — won, the purse is owed");
                    return;
                case ArenaEnding.Loss:
                    // No EndBrawl: he may not have switched to looting yet this frame, and he robs the player as usual.
                    if (_crowd != null) _crowd.Ended(ArenaCrowdEvent.Loss);
                    Release("player knocked out — fee lost");
                    return;
                case ArenaEnding.Forfeit:
                    if (_crowd != null) _crowd.Ended(ArenaCrowdEvent.Forfeit);
                    Release("player left the ring, drew a weapon or put gear on — forfeit, fee lost", stopFighter: true);
                    return;
                default:
                    Release("fight broke off — fee lost", stopFighter: true);
                    return;
            }
        }

        // --- Events ---

        private void HandleDialogueSignal(DialogueSignalData data)
        {
            if (data.signal == null) return;
            if (_phase == Phase.Idle)
            {
                ArenaFightSO next = NextFight();
                if (next != null && data.signal == next.signUpSignal) SignUp(next);
                else if (System.Array.Exists(_ladder.fights, f => f != null && f.signUpSignal == data.signal))
                    GameLog.Warn(TAG, $"{name}: sign-up '{data.signal.name}' is not for the next fight ('{(next != null ? next.name : "none")}') — fee kept, no fight");
            }
            else if (System.Array.Exists(_ladder.fights, f => f != null && f.signUpSignal == data.signal))
                GameLog.Warn(TAG, $"{name}: sign-up '{data.signal.name}' while a fight is already on — fee kept, no fight");
            else if (_phase == Phase.SignedUp && data.signal == _fight.challengeSignal)
            {
                _phase = Phase.Challenged;
                GameLog.Info(TAG, $"{_fight.name}: challenge accepted — fight once the dialogue closes");
            }
        }

        private void SignUp(ArenaFightSO fight)
        {
            if (!PersistentID.TryGetActive(fight.fighter, out PersistentID instance) ||
                !instance.TryGetComponent(out EntityBrain brain) || !instance.TryGetComponent(out EntityHealth health))
            {
                GameLog.Warn(TAG, $"{fight.name}: fighter '{fight.fighter.name}' isn't loaded — sign-up ignored (fee lost)");
                return;
            }
            _fight = fight;
            _fighter = brain;
            _fighterHealth = health;
            _fighterRoutine = instance.GetComponent<NpcRoutine>();
            _fighterFoughtPlayerLastFrame = false;
            _phase = Phase.SignedUp;

            SaveSystem.BlockSaving(this);
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.SetWorldEvent(_signedUpFact, true);
                WorldStateManager.Instance.SetWorldEvent(fight.signedUpFact, true);
            }
            // The crowd first: a sign-up during the last fight's linger sends that crowd home, and the new fighter may be in it
            // (its Resume would undo the Suspend below).
            if (_crowd != null) _crowd.Gather(fight);
            if (_fighterRoutine != null) _fighterRoutine.Suspend();
            // Stored while he is busy (down, fighting, talking): he walks in once free.
            _fighter.SetRoutineTarget(_waitSpot, null, false);
            GameLog.Info(TAG, $"{fight.name}: signed up — {_fighter.name} walks into the ring");
        }

        // Every ending and OnDisable. Unblock first: on a region unload the objects below may already be destroyed.
        // stopFighter: a forfeit or a broken-off fight stops him at once (no-op if he no longer fights the player). Never
        // on a win (he is down) or a loss (EndBrawl would cancel his knockout looting).
        private void Release(string reason, bool stopFighter = false)
        {
            SaveSystem.UnblockSaving(this);
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.SetWorldEvent(_signedUpFact, false);
                if (_fight != null) WorldStateManager.Instance.SetWorldEvent(_fight.signedUpFact, false);
            }
            FactionMember player = TargetRegistry.Player;
            if (stopFighter && _phase == Phase.Fighting && _fighter != null && player != null) _fighter.EndBrawl(player);
            if (_fighterRoutine != null) _fighterRoutine.Resume(false);
            // A crowd that saw an ending lingers a while; any other release sends it home at once.
            if (_crowd != null) _crowd.Disperse();
            GameLog.Info(TAG, $"{(_fight != null ? _fight.name : name)}: over — {reason}");
            _phase = Phase.Idle;
            _fight = null;
            _fighter = null;
            _fighterHealth = null;
            _fighterRoutine = null;
        }

        // --- Helpers ---

        private ArenaFightSO NextFight()
        {
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return null;
            _ladder.ReadState(wsm, out bool[] won, out bool[] dead);
            int index = ArenaRules.NextFight(won, dead);
            return index >= 0 ? _ladder.fights[index] : null;
        }

        // The window is judged once the dialogue has closed: game time runs while talking, and the sign-up or the challenge
        // picked just before 23:00 must not vanish under the open dialogue.
        private bool WindowClosed() => _window != null && CursorManager.IsLocked && !_window.IsTrueNow();

        private bool IsFighterInRing()
        {
            Vector3 offset = _fighter.transform.position - Centre.position;
            return !ArenaRules.IsOutOfRing(new Vector2(offset.x, offset.z).magnitude, offset.y, true, _ringRadius, _maxHeight);
        }

        private bool IsOutOfRing(FactionMember player)
        {
            Vector3 offset = player.Transform.position - Centre.position;
            float flat = new Vector2(offset.x, offset.z).magnitude;
            bool grounded = !(player.Transform.TryGetComponent(out PlayerStateManager state) && state.IsAirborne);
            return ArenaRules.IsOutOfRing(flat, offset.y, grounded, _ringRadius, _maxHeight);
        }

        private bool IsForfeit(FactionMember player)
        {
            bool drawn = player.Transform.TryGetComponent(out PlayerStateManager state) && state.IsInCombat;
            bool weapon = false, armorOrOffhand = false;
            if (player.Transform.TryGetComponent(out EquipmentSystem equipment))
            {
                BareHandedRules.ReadGear(equipment, out bool armor, out weapon, out bool offhand);
                armorOrOffhand = armor || offhand;
            }
            return ArenaRules.IsForfeit(IsOutOfRing(player), drawn, weapon, armorOrOffhand);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
            Vector3 c = Centre.position;
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * _ringRadius,
                                c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * _ringRadius);
            }
            Gizmos.DrawLine(c, c + Vector3.up * _maxHeight);
        }
#endif
    }
}
