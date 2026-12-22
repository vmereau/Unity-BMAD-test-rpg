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
    /// sign-up (fee already paid) → the fighter's routine suspended, he walks to <c>_waitSpot</c>;
    /// challenge → once the dialogue closes, a solo fist brawl. Endings: fighter knocked out = win (won fact; the
    /// organiser pays the purse later), player knocked out by him = loss (he robs him through the normal knockout
    /// looting), player out of the ring or drawing with a weapon equipped = forfeit (the fight stops at once), the window
    /// closing before the fight = sign-up dropped. Every ending, and <c>OnDisable</c>, releases the signed-up fact and the
    /// routine. Saving is allowed throughout (spec-save-in-combat): the match writes its fight and phase into the fight
    /// record and resumes them on load (the fighter's spot, health and brawl come from his own brain's entry). An optional
    /// <see cref="ArenaCrowd"/> watches from the stands (spec-arena-fights-7-crowd). While no fight is on, the ladder's
    /// <c>spar</c> puts two men in the ring (<see cref="ArenaSparring"/>); a sign-up or a load stops them first.
    /// </summary>
    public class ArenaMatch : MonoBehaviour, IFightRecordParticipant
    {
        private const string TAG = "[Arena]";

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

        private ArenaPhase _phase = ArenaPhase.Idle;
        private ArenaFightSO _fight;
        private EntityBrain _fighter;
        private EntityHealth _fighterHealth;
        private NpcRoutine _fighterRoutine;
        private bool _fighterFoughtPlayerLastFrame;
        private bool _valid;
        private bool _anyWinBackfilled;
        private ArenaSparring _sparring; // null = the ladder has none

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
            if (problem == null && _ladder.spar != null && _ladder.spar.Problem() is string sparProblem)
                GameLog.Warn(TAG, $"{name}: spar '{_ladder.spar.name}' {sparProblem} — no sparring");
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
            if (!_valid) return;
            _onDialogueSignal.AddListener(HandleDialogueSignal);
            FightRecord.Register(this);
            if (_ladder.spar != null && _ladder.spar.Problem() == null) _sparring = new ArenaSparring(_ladder.spar, Centre, name);
        }

        private void OnDisable()
        {
            if (!_valid) return;
            _onDialogueSignal.RemoveListener(HandleDialogueSignal);
            FightRecord.Unregister(this);
            _sparring?.Dispose();
            _sparring = null;
            if (_phase != ArenaPhase.Idle) Release("arena disabled (region unload)", stopFighter: true);
        }

        private void Update()
        {
            if (!_valid) return;
            BackfillAnyWin();
            FactionMember player = TargetRegistry.Player;
            if (_phase == ArenaPhase.Idle)
            {
                _sparring?.Tick(IsRingOpen(), player != null && !IsOutOfRing(player));
                return;
            }
            if (player == null || player.Damageable == null || _fighter == null || _fighterHealth == null)
            {
                Release("fighter or player gone", stopFighter: true);
                return;
            }
            bool foughtLastFrame = _fighterFoughtPlayerLastFrame;
            _fighterFoughtPlayerLastFrame = _fighter.IsFighting(player);

            switch (_phase)
            {
                case ArenaPhase.SignedUp:   TickSignedUp(); break;
                case ArenaPhase.Challenged: TickChallenged(player); break;
                case ArenaPhase.Fighting:   TickFighting(player, foughtLastFrame); break;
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
                _phase = ArenaPhase.Fighting;
                _fighterFoughtPlayerLastFrame = true;
                if (_crowd != null) _crowd.FightStarted(_fighter);
                GameLog.Info(TAG, $"{_fight.name}: the fight starts");
                return;
            }
            GameLog.Warn(TAG, $"{_fight.name}: {_fighter.name} can't fight now — still signed up, talk to him again");
            _phase = ArenaPhase.SignedUp;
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
                    if (_crowd != null) _crowd.Ended(CrowdEvent.Win);
                    if (WorldStateManager.Instance != null)
                    {
                        WorldStateManager.Instance.SetWorldEvent(_fight.wonFact, true);
                        WorldStateManager.Instance.SetWorldEvent(_anyWinFact, true);
                    }
                    Release("fighter knocked out — won, the purse is owed");
                    return;
                case ArenaEnding.Loss:
                    // No EndBrawl: he may not have switched to looting yet this frame, and he robs the player as usual.
                    if (_crowd != null) _crowd.Ended(CrowdEvent.Loss);
                    Release("player knocked out — fee lost");
                    return;
                case ArenaEnding.Forfeit:
                    if (_crowd != null) _crowd.Ended(CrowdEvent.Forfeit);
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
            if (_phase == ArenaPhase.Idle)
            {
                ArenaFightSO next = NextFight();
                if (next != null && data.signal == next.signUpSignal) SignUp(next);
                else if (System.Array.Exists(_ladder.fights, f => f != null && f.signUpSignal == data.signal))
                    GameLog.Warn(TAG, $"{name}: sign-up '{data.signal.name}' is not for the next fight ('{(next != null ? next.name : "none")}') — fee kept, no fight");
            }
            else if (System.Array.Exists(_ladder.fights, f => f != null && f.signUpSignal == data.signal))
                GameLog.Warn(TAG, $"{name}: sign-up '{data.signal.name}' while a fight is already on — fee kept, no fight");
            else if (_phase == ArenaPhase.SignedUp && data.signal == _fight.challengeSignal)
            {
                _phase = ArenaPhase.Challenged;
                GameLog.Info(TAG, $"{_fight.name}: challenge accepted — fight once the dialogue closes");
            }
        }

        private void SignUp(ArenaFightSO fight)
        {
            if (!TryTakeFighter(fight))
            {
                GameLog.Warn(TAG, $"{fight.name}: fighter '{fight.fighter.name}' isn't loaded — sign-up ignored (fee lost)");
                return;
            }
            _phase = ArenaPhase.SignedUp;
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.SetWorldEvent(_signedUpFact, true);
                WorldStateManager.Instance.SetWorldEvent(fight.signedUpFact, true);
            }
            TakeOverFighter(snapToWaitSpot: false);
            GameLog.Info(TAG, $"{fight.name}: signed up — {_fighter.name} walks into the ring");
        }

        // The fighter's scene instance for this fight; false when he isn't loaded (or lacks a brain / health).
        private bool TryTakeFighter(ArenaFightSO fight)
        {
            if (!PersistentID.TryGetActive(fight.fighter, out PersistentID instance) ||
                !instance.TryGetComponent(out EntityBrain brain) || !instance.TryGetComponent(out EntityHealth health))
                return false;
            _fight = fight;
            _fighter = brain;
            _fighterHealth = health;
            _fighterRoutine = instance.GetComponent<NpcRoutine>();
            _fighterFoughtPlayerLastFrame = false;
            return true;
        }

        // The crowd gathers, the fighter's routine is suspended and he is sent to the wait spot (warped there on a load).
        private void TakeOverFighter(bool snapToWaitSpot)
        {
            // Before the crowd: it takes only men whose routine nobody holds, and one of the two may be this fight's man.
            _sparring?.Stop("an arena fight takes the ring");
            // The crowd first: a sign-up during the last fight's linger sends that crowd home, and the new fighter may be in it
            // (its Resume would undo the Suspend below).
            if (_crowd != null) _crowd.Gather(_fight);
            if (_fighterRoutine != null) _fighterRoutine.Suspend();
            // Stored while he is busy (down, fighting, talking): he walks in once free.
            _fighter.SetRoutineTarget(_waitSpot, null, snapToWaitSpot);
        }

        // --- Fight record (spec-save-in-combat) ---

        void IFightRecordParticipant.CaptureFight(FightSaveData record)
        {
            if (_phase == ArenaPhase.Idle || _fight == null) return;
            record.arena = new ArenaMatchSaveData { fight = _fight.name, phase = _phase.ToString() };
        }

        // The facts (both signed-up facts true) came back with the save; this brings the match back to its phase. A fighting
        // fighter is warped back into the ring at his health by his own brain's entry; the brawl starts here if not yet.
        void IFightRecordParticipant.RestoreFight(FightSaveData record)
        {
            if (!_valid) return;
            if (_phase != ArenaPhase.Idle) Release("superseded by a load", stopFighter: true); // never expected: the region reloads
            ArenaMatchSaveData saved = record.arena;
            if (saved == null)
            {
                ClearSignedUpFacts("the save holds no arena match");
                return;
            }
            int savedIndex = System.Array.FindIndex(_ladder.fights, f => f != null && f.name == saved.fight);
            WorldStateManager wsm = WorldStateManager.Instance;
            int nextIndex = -1;
            if (wsm != null)
            {
                _ladder.ReadState(wsm, out bool[] won, out bool[] dead);
                nextIndex = ArenaRules.NextFight(won, dead);
            }
            if (!ArenaRules.TryReadSavedPhase(saved.phase, out ArenaPhase phase) || !ArenaRules.CanResume(savedIndex, nextIndex))
            {
                GameLog.Warn(TAG, $"{name}: saved match '{saved.fight}' ({saved.phase}) can't resume — not the next fight or unknown phase");
                ClearSignedUpFacts(null);
                return;
            }
            ArenaFightSO fight = _ladder.fights[savedIndex];
            if (!TryTakeFighter(fight))
            {
                GameLog.Warn(TAG, $"{fight.name}: fighter '{fight.fighter.name}' isn't loaded — saved match dropped");
                ClearSignedUpFacts(null);
                return;
            }
            _phase = phase;
            TakeOverFighter(snapToWaitSpot: phase != ArenaPhase.Fighting);
            if (phase != ArenaPhase.Fighting)
            {
                GameLog.Info(TAG, $"{fight.name}: resumed after the load — {phase}");
                return;
            }

            FactionMember player = TargetRegistry.Player;
            if (player == null || !(_fighter.IsFighting(player) || _fighter.StartBrawl(player, useFists: true, solo: true)))
            {
                Release("could not resume the fight after the load", stopFighter: true);
                ClearSignedUpFacts(null); // Release leaves the facts alone while the load runs
                return;
            }
            _fighterFoughtPlayerLastFrame = true;
            // No brain entry put him back (he wasn't engaging at the save): fight from the ring, not his evening spot.
            if (!IsFighterInRing() && _fighter.TryGetComponent(out UnityEngine.AI.NavMeshAgent agent) && agent.isActiveAndEnabled)
                agent.Warp(_waitSpot.position);
            if (_crowd != null) _crowd.FightStarted(_fighter);
            GameLog.Info(TAG, $"{fight.name}: the fight resumes after the load");
        }

        // A signed-up fact true with no match to back it (older save, failed resume) would keep the fight topics open.
        // reason null = the caller already warned.
        private void ClearSignedUpFacts(string reason)
        {
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return;
            bool cleared = false;
            if (wsm.GetFact(_signedUpFact)) { wsm.SetWorldEvent(_signedUpFact, false); cleared = true; }
            foreach (ArenaFightSO f in _ladder.fights)
            {
                if (f == null || f.signedUpFact == null || !wsm.GetFact(f.signedUpFact)) continue;
                wsm.SetWorldEvent(f.signedUpFact, false);
                cleared = true;
            }
            if (cleared && reason != null) GameLog.Warn(TAG, $"{name}: signed-up fact set but {reason} — cleared");
        }

        // Every ending and OnDisable. Facts first: on a region unload the objects below may already be destroyed.
        // stopFighter: a forfeit or a broken-off fight stops him at once (no-op if he no longer fights the player). Never
        // on a win (he is down) or a loss (EndBrawl would cancel his knockout looting).
        private void Release(string reason, bool stopFighter = false)
        {
            // A load unloads the region after restoring the save's facts: the signed-up facts are the save's, not ours.
            bool loading = SaveSystem.Instance != null && SaveSystem.Instance.IsLoading;
            if (!loading && WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.SetWorldEvent(_signedUpFact, false);
                if (_fight != null) WorldStateManager.Instance.SetWorldEvent(_fight.signedUpFact, false);
            }
            FactionMember player = TargetRegistry.Player;
            if (stopFighter && _phase == ArenaPhase.Fighting && _fighter != null && player != null) _fighter.EndBrawl(player);
            if (_fighterRoutine != null) _fighterRoutine.Resume(false);
            // A crowd that saw an ending lingers a while; any other release sends it home at once.
            if (_crowd != null) _crowd.Disperse();
            GameLog.Info(TAG, $"{(_fight != null ? _fight.name : name)}: over — {reason}");
            _phase = ArenaPhase.Idle;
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

        // Free for a spar: the sign-up hours, no crowd still cheering the last fight, no load under way.
        private bool IsRingOpen() => _window != null && _window.IsTrueNow() && (_crowd == null || !_crowd.IsGathered) &&
                                     !(SaveSystem.Instance != null && SaveSystem.Instance.IsLoading);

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
