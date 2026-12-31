using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Core;
using Game.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// The opening of the game on the mountain pass (spec-area-1-design-mountain-pass): dusk, the convoy's night camp, a free evening
    /// (the sergeant's rules, a stew, a friendly fist fight, a chest nobody watches), a worker who wants to reach the ruins over a broken ledge and dies there
    /// whatever the player answers, the night, the roll call and the walk down to the camp's gate, where <c>ArrivalSequence</c> takes over
    /// (it waits for <see cref="IsOver"/>). The brains stay the only movers, except for the worker's jump and fall. The evening and the
    /// morning can be saved: the stage is read again from the facts, the cast goes back to its places.
    /// </summary>
    public class PassOpening : MonoBehaviour
    {
        private const string TAG = "[PassOpening]";
        private const string KNOWN_PREF = "Opening.PlayedOnce";
        // Technical, not tuning: routines and brains settle first (as ArrivalSequence).
        private const int START_DELAY_FRAMES = 3;
        private const float TOPIC_RETRY_INTERVAL = 0.5f;
        private const float DEADLY = 100000f;
        private const float VIEW_PITCH = 6f;

        private enum Phase { WaitingToStart, Evening, Skipping, RollCall, March, Leaving, Over }
        private enum WorkerStep { InCamp, Leading, OnTheEdge, Falling, Gone }

        [SerializeField] private PassOpeningSO _config;
        [Tooltip("The arrival at the camp: when it is done already (an older save), the opening never plays.")]
        [SerializeField] private WorldFact _arrivalDoneFact;

        [Header("Cast")]
        [SerializeField] private EntityBrain _sergeant;
        [Tooltip("The worker who dies at the broken ledge.")]
        [SerializeField] private EntityBrain _worker;
        [Tooltip("The friendly fist fighter.")]
        [SerializeField] private EntityBrain _fighter;
        [Tooltip("Who walks down in the morning, in order: the leader first. Lane point children stand in the same order.")]
        [SerializeField] private List<EntityBrain> _marchers = new List<EntityBrain>();
        [Tooltip("Everyone of the convoy (gone once the opening is over).")]
        [SerializeField] private List<EntityBrain> _cast = new List<EntityBrain>();
        [Tooltip("Things that leave with the convoy (its lit fire, its wagons' goods...).")]
        [SerializeField] private List<GameObject> _props = new List<GameObject>();

        [Header("Places")]
        [SerializeField] private Transform _playerStart;
        [Tooltip("Morning places at the roll call, one per marcher.")]
        [SerializeField] private List<Transform> _rollCallSpots = new List<Transform>();
        [Tooltip("The road down, camp to gate. Each point has one child per marcher.")]
        [SerializeField] private List<Transform> _lane = new List<Transform>();
        [Tooltip("The camp's arrival gate (ArrivalSequence's PlayerStart).")]
        [SerializeField] private Transform _gateSpot;

        [Header("The broken ledge")]
        [Tooltip("The worker's way over the rock bridge; the last one is the edge he jumps from.")]
        [SerializeField] private List<Transform> _workerWay = new List<Transform>();
        [Tooltip("On the loose rock.")]
        [SerializeField] private Transform _jumpTo;
        [Tooltip("His way down: the first ground straight under the loose rock, then the points he tumbles over. Empty = straight down.")]
        [SerializeField] private List<Transform> _fallWay = new List<Transform>();
        [Tooltip("Where he lies: on the gorge's bed.")]
        [SerializeField] private Transform _fallEnd;
        [SerializeField] private BreakingSlab _slab;

        [Header("Gates")]
        [SerializeField] private SwingGate _passageGate;
        [SerializeField] private SwingGate _bridgeGate;

        [Header("Dev")]
        [Tooltip("Editor / development builds: the opening is skipped, the player starts at the camp's gate.")]
        [SerializeField] private bool _devSkip;

        private Phase _phase = Phase.WaitingToStart;
        private WorkerStep _workerStep;
        private int _framesWaited, _wayIndex, _point, _spokenBeat = -1;
        private bool _valid, _fighting;
        private float _metAt, _nextTopicAttempt, _stepSince, _holdUntil, _nextKeepUp;
        private FactionMember _player;
        private readonly List<Vector3> _lanePoints = new List<Vector3>();
        private NPCPresence _sergeantPresence;

        /// <summary>True once the arrival at the camp may start.</summary>
        public bool IsOver => !_valid || _phase == Phase.Leaving || _phase == Phase.Over;

        private void Awake()
        {
            _valid = _config != null && _config.doneFact != null && _config.begunFact != null && _config.morningFact != null && _arrivalDoneFact != null &&
                     _sergeant != null && _worker != null && _playerStart != null && _gateSpot != null && _jumpTo != null && _fallEnd != null &&
                     _workerWay.Count > 0 && !_workerWay.Contains(null) && _marchers.Count > 0 && !_marchers.Contains(null) && _lane.Count > 1 && !_lane.Contains(null) &&
                     _rollCallSpots.Count >= _marchers.Count && !_rollCallSpots.Contains(null) && _lane.All(p => p.childCount >= _marchers.Count);
            if (!_valid)
            {
                GameLog.Error(TAG, $"{name}: needs its config with facts, the cast, a start, a gate, the worker's way, and a lane and roll call spots with one place " +
                                   "per marcher: the opening is left out, the game starts at the camp's gate");
                return;
            }
            _sergeantPresence = _sergeant.GetComponent<NPCPresence>();
            foreach (Transform point in _lane) _lanePoints.Add(point.position);
        }

        private void OnDisable()
        {
            SaveSystem.UnblockSaving(this);
            StopAllCoroutines();
            _phase = Phase.WaitingToStart;
            _framesWaited = 0;
        }

        private void Update()
        {
            if (!_valid) return;
            switch (_phase)
            {
                case Phase.WaitingToStart: TryStart(); break;
                case Phase.Evening: TickEvening(); break;
                case Phase.RollCall: TickRollCall(); break;
                case Phase.March: TickMarch(); break;
                case Phase.Leaving: TickLeaving(); break;
            }
        }

        // ---------------------------------------------------------------------------------------------------------- start and end

        private void TryStart()
        {
            if (++_framesWaited < START_DELAY_FRAMES) return;
            _player = TargetRegistry.Player;
            if (WorldStateManager.Instance == null || _player == null) return;
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading) return;

            PassStart start = PassOpeningRules.StartAt(Is(_config.doneFact), Is(_arrivalDoneFact), Is(_config.begunFact), Is(_config.morningFact), Is(_config.rollCallDoneFact));
            if (start == PassStart.NewGame && DevSkips())
            {
                KillWorker();
                Set(_config.doneFact);
                start = PassStart.Over;
                GameLog.Info(TAG, "opening skipped (dev)");
            }
            // The arrival was skipped by a play scenario: what waits for the end of the road (the belongings quest) waits for this fact.
            // An older save gets it while it is read (SaveMigrations): set here, a finished quest would pay again.
            else if (start == PassStart.Over && !Is(_config.doneFact)) Set(_config.doneFact);
            if (_slab != null) _slab.SetBroken(Is(_config.fallenFact) || IsDead(_worker) || start == PassStart.Over);
            _workerStep = IsDead(_worker) ? WorkerStep.Gone : WorkerStep.InCamp;
            SetGate(_passageGate, start == PassStart.NewGame, true);
            SetGate(_bridgeGate, start != PassStart.NewGame && start != PassStart.Evening, true);
            switch (start)
            {
                case PassStart.Over:
                    foreach (EntityBrain brain in _cast) Leave(brain);
                    foreach (GameObject prop in _props) if (prop != null) prop.SetActive(false);
                    _phase = Phase.Over;
                    break;
                case PassStart.NewGame:
                    Begin();
                    break;
                case PassStart.Evening:
                    _metAt = Time.time;
                    _phase = Phase.Evening;
                    break;
                case PassStart.RollCall:
                    BeginRollCall();
                    break;
                case PassStart.March:
                    BeginMarch(PassOpeningRules.Nearest(_lanePoints, _player.Transform.position), true);
                    break;
            }
            GameLog.Info(TAG, $"starts at: {start}");
        }

        private bool DevSkips()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return false;
            PlayScenario scenario = PlayScenarios.Active;
            return _devSkip || (scenario != PlayScenario.OpenScenes && scenario != PlayScenario.MainMenu);
        }

        private void Begin()
        {
            Set(_config.begunFact);
            if (_config.knownFact != null && PlayerPrefs.GetInt(KNOWN_PREF, 0) == 1) Set(_config.knownFact);
            Teleport(_playerStart);
            GameClock clock = GameClock.Active;
            if (clock != null) clock.SkipTo(GameTime.NextHour(clock.Now, _config.eveningHour) + _config.eveningMinute * GameTime.SECONDS_PER_MINUTE);
            Say(_sergeant, _config.comeInBarks);
            _phase = Phase.Evening;
            Autosave();     // he can fall to his death before he has met anybody
        }

        // The road is done: whatever the evening was, the arrival may start.
        private void Finish()
        {
            SaveSystem.UnblockSaving(this);
            if (!IsDead(_worker)) KillWorker();
            Set(_config.doneFact);
            foreach (Fact fact in EveningFacts()) if (fact != null && Is(fact)) WorldStateManager.Instance.SetFact(fact, false);
            PlayerPrefs.SetInt(KNOWN_PREF, 1);
            PlayerPrefs.Save();
            _phase = Phase.Leaving;
            GameLog.Info(TAG, "the road is done: the camp takes over");
        }

        private IEnumerable<Fact> EveningFacts() => new Fact[]
        {
            _config.begunFact, _config.sergeantMetFact, _config.offerReadyFact, _config.fallenFact, _config.foughtFact, _config.wonFact, _config.morningFact,
            _config.rollCallDoneFact, _config.knownFact, _config.ateFact, _config.comeFact, _config.skipFact,
        }.Concat(_config.eveningTalkFacts);

        // The convoy turns back up the road and is gone once nobody can see it go.
        private void TickLeaving()
        {
            bool left = true;
            foreach (EntityBrain brain in _cast)
            {
                if (brain == null || !brain.gameObject.activeSelf || IsDead(brain)) continue;
                if (Flat(brain.transform.position, _player.Transform.position) < _config.leaveDistance) left = false;
                else Leave(brain);
            }
            if (!left) return;
            foreach (GameObject prop in _props) if (prop != null) prop.SetActive(false);
            _phase = Phase.Over;
        }

        private static void Leave(EntityBrain brain)
        {
            if (brain != null && !IsDead(brain)) brain.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------------------------------------------------------ evening

        private void TickEvening()
        {
            if (_passageGate != null && _passageGate.IsOpen && Flat(_player.Transform.position, _passageGate.transform.position) > _config.gateShutDistance)
                _passageGate.Set(false, false);
            if (Is(_config.skipFact) && CursorManager.IsLocked && BeginSkip()) return;

            GameClock clock = GameClock.Active;
            if (clock != null && PassOpeningRules.IsMorning(clock.Hour, _config.wakeHour, _config.eveningHour) && _workerStep != WorkerStep.Falling)
            {
                Set(_config.morningFact);
                if (clock.Hour < _config.rollCallHour) clock.SkipTo(GameTime.NextHour(clock.Now, _config.rollCallHour));
                BeginRollCall();
                return;
            }

            if (!Is(_config.sergeantMetFact))
            {
                if (Flat(_player.Transform.position, _sergeant.transform.position) <= _config.welcomeDistance && TryTopic(_config.welcome, true))
                {
                    Set(_config.sergeantMetFact);
                    _metAt = Time.time;
                    Autosave();
                }
                else if (IsDown(_sergeant)) { Set(_config.sergeantMetFact); _metAt = Time.time; }
            }
            if (!Is(_config.offerReadyFact) && PassOpeningRules.OfferReady(Is(_config.sergeantMetFact), Is(_config.ateFact), Is(_config.foughtFact), Time.time - _metAt, _config.offerPatience))
                Set(_config.offerReadyFact);
            TickFight();
            TickWorker();
        }

        // A friendly fight: whoever goes down, it ends there, and nobody's pockets are searched.
        private void TickFight()
        {
            if (_fighter == null) return;
            bool playerDown = _player.Damageable.IsUnconscious;
            if (_fighter.IsFighting(_player))
            {
                _fighting = true;
                if (!playerDown) return;
                _fighter.EndBrawl(_player);
            }
            if (!_fighting) return;
            _fighting = false;
            if (!playerDown && !IsDown(_fighter)) return;   // he walked away from it: he can still be asked for it
            Set(_config.foughtFact);
            if (IsDown(_fighter) && !playerDown) Set(_config.wonFact);
            GameLog.Info(TAG, $"the friendly fight is over: {(IsDown(_fighter) ? "the player" : "the worker")} won it");
        }

        private void TickWorker()
        {
            switch (_workerStep)
            {
                case WorkerStep.InCamp:
                    if (!Is(_config.comeFact) || !CursorManager.IsLocked || IsDown(_worker) || _worker.IsInCombat) return;
                    if (_worker.TryGetComponent(out NpcRoutine routine)) routine.Suspend(this);
                    _wayIndex = 0;
                    _worker.SetRoutineTarget(_workerWay[0], null, false);
                    Say(_worker, _config.followMeBarks);
                    _workerStep = WorkerStep.Leading;
                    return;
                case WorkerStep.Leading:
                    if (IsDown(_worker) || _worker.IsInCombat) return;
                    if (Flat(_worker.transform.position, _workerWay[_wayIndex].position) > 0.9f) return;
                    Vector3 edge = _workerWay[_workerWay.Count - 1].position;
                    if (!PassOpeningRules.WorkerGoesOn(Flat(_worker.transform.position, _player.Transform.position), _config.followDistance,
                            Flat(_player.Transform.position, edge), Flat(_worker.transform.position, edge), _wayIndex == _workerWay.Count - 1)) return;
                    if (_wayIndex < _workerWay.Count - 1)
                    {
                        _worker.SetRoutineTarget(_workerWay[++_wayIndex], null, false);
                        return;
                    }
                    if (_slab == null || !_slab.IsBroken) Say(_worker, _config.beforeJumpBarks);
                    _stepSince = Time.time;
                    _workerStep = WorkerStep.OnTheEdge;
                    return;
                case WorkerStep.OnTheEdge:
                    if (IsDown(_worker) || _worker.IsInCombat) { _workerStep = WorkerStep.Leading; return; }
                    if (Time.time - _stepSince < _config.jumpPause || !CursorManager.IsLocked) return;
                    _workerStep = WorkerStep.Falling;
                    StartCoroutine(JumpAndFall());
                    return;
            }
        }

        // The one move no brain makes: he leaps the gap, stands, and the stone goes.
        private IEnumerator JumpAndFall()
        {
            SaveSystem.BlockSaving(this);
            var agent = _worker.GetComponent<NavMeshAgent>();
            var driver = _worker.GetComponentInChildren<Game.Animations.AIAnimationDriver>();
            Transform body = _worker.transform;
            _worker.enabled = false;
            if (agent != null) agent.enabled = false;
            Vector3 from = body.position, to = _jumpTo.position;
            Vector3 ahead = Vector3.ProjectOnPlane(to - from, Vector3.up);
            body.rotation = Quaternion.LookRotation(ahead);
            if (driver != null) driver.SetFalling(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / _config.jumpSeconds)
            {
                body.position = PassOpeningRules.Leap(from, to, _config.jumpHeight, t);
                yield return null;
            }
            body.position = to;
            if (driver != null) driver.SetFalling(false);
            bool stands = _slab == null || !_slab.IsBroken;     // the player may have brought it down before him
            if (stands) yield return new WaitForSeconds(_config.slabHolds);

            Set(_config.fallenFact);
            if (_config.sawFallFact != null && Flat(_player.Transform.position, to) < 40f) Set(_config.sawFallFact);
            if (_slab != null) _slab.Break();
            if (stands) Say(_worker, _config.fallBarks);
            if (driver != null) driver.SetFalling(true);
            var down = new List<Vector3> { to };
            foreach (Transform point in _fallWay) if (point != null) down.Add(point.position);
            down.Add(down.Count > 1 ? _fallEnd.position : new Vector3(to.x, _fallEnd.position.y, to.z));
            for (float t = 0f; PassOpeningRules.FallAlong(down, t, out Vector3 at); t += Time.deltaTime)
            {
                body.position = at;
                yield return null;
            }
            if (driver != null) driver.SetFalling(false);
            Land();
            SaveSystem.UnblockSaving(this);
            _workerStep = WorkerStep.Gone;
        }

        // Wherever he is, he lies at the bottom of the gorge.
        private void KillWorker()
        {
            if (_worker == null || IsDead(_worker)) return;
            if (_worker.TryGetComponent(out NpcRoutine routine)) routine.Suspend(this);
            Set(_config.fallenFact);
            if (_slab != null) _slab.SetBroken(true);
            Land();
            _workerStep = WorkerStep.Gone;
        }

        private void Land()
        {
            var agent = _worker.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            _worker.transform.SetPositionAndRotation(_fallEnd.position, _fallEnd.rotation);
            if (agent != null) agent.enabled = true;    // a death stops the agent: it has to stand on the NavMesh again
            _worker.enabled = true;
            _worker.GetComponent<EntityHealth>().TakeDamage(DEADLY);
        }

        // -------------------------------------------------------------------------------------------------------------------- skip

        // Asked for in the sergeant's first talk by somebody who has walked the road before.
        private bool BeginSkip()
        {
            var sleep = _player.Transform.GetComponentInChildren<SleepSystem>();
            GameClock clock = GameClock.Active;
            if (sleep == null || clock == null) return false;
            double gate = GameTime.NextHour(clock.Now, _config.gateHour);
            float hours = (float)((gate - clock.Now) / GameTime.SECONDS_PER_HOUR);
            if (!sleep.PassTime(hours, 1f, () => { Teleport(_gateSpot); Finish(); }, null, null)) return false;
            _phase = Phase.Skipping;
            return true;
        }

        // --------------------------------------------------------------------------------------------------------- morning and road

        private void BeginRollCall()
        {
            if (!IsDead(_worker)) KillWorker();
            SetGate(_bridgeGate, true, true);
            for (int i = 0; i < _marchers.Count; i++)
            {
                if (_marchers[i].TryGetComponent(out NpcRoutine routine)) routine.Suspend(this);
                _marchers[i].SetRoutineTarget(_rollCallSpots[i], null, true);
            }
            _nextKeepUp = Time.time + 2f;
            _phase = Phase.RollCall;
        }

        private void TickRollCall()
        {
            if (AtTheGate()) return;
            if (IsDown(_sergeant) || _config.rollCall == null)
            {
                AfterRollCall();
                return;
            }
            if (Flat(_player.Transform.position, _sergeant.transform.position) <= _config.rollCallDistance)
            {
                if (TryTopic(_config.rollCall, false)) AfterRollCall();
                return;
            }
            CallOver(_sergeant, _config.rollCallBarks);
        }

        private void AfterRollCall()
        {
            Set(_config.rollCallDoneFact);
            Autosave();
            BeginMarch(0, false);
        }

        private void BeginMarch(int point, bool snap)
        {
            _point = Mathf.Clamp(point, 0, _lane.Count - 1);
            _spokenBeat = -1;
            for (int i = 0; i < _config.beats.Length; i++) if (_config.beats[i].point < _point) _spokenBeat = i;
            foreach (EntityBrain brain in _marchers) if (brain.TryGetComponent(out NpcRoutine routine)) routine.Suspend(this);
            if (!IsDead(_worker)) KillWorker();
            SetGate(_bridgeGate, true, snap);
            Send(snap);
            _nextKeepUp = Time.time + _config.keepUpCooldown;
            _phase = Phase.March;
        }

        private void Send(bool snap)
        {
            for (int i = 0; i < _marchers.Count; i++) _marchers[i].SetRoutineTarget(_lane[_point].GetChild(i), null, snap);
        }

        private void TickMarch()
        {
            if (!CursorManager.IsLocked) return;    // the roll call is still open, or a menu
            if (AtTheGate()) return;
            if (Time.time < _holdUntil) return;
            int lead = Leader();
            if (lead < 0) return;                   // nobody left to lead: the road itself leads to the gate
            bool arrived = Flat(_marchers[lead].transform.position, _lane[_point].GetChild(lead).position) <= _config.marchArriveDistance;
            if (arrived && Speak()) return;
            float distance = Flat(_marchers[lead].transform.position, _player.Transform.position);
            switch (PassOpeningRules.March(arrived, distance, _config.marchFollowDistance, PassOpeningRules.Nearest(_lanePoints, _player.Transform.position), _point, _lane.Count - 1))
            {
                case MarchStep.WaitForPlayer:
                    CallOver(_marchers[lead], _config.keepUpBarks);
                    break;
                case MarchStep.Advance:
                    _point++;
                    Send(false);
                    break;
                case MarchStep.AtTheGate:           // he waits beside the sergeant: the gate's guards come for him from here
                    Say(_marchers[lead], _config.farewellBarks);
                    Finish();
                    break;
            }
        }

        // What is said at this point, once. True while the convoy stands still for it.
        private bool Speak()
        {
            for (int i = _spokenBeat + 1; i < _config.beats.Length; i++)
            {
                PassOpeningSO.Beat beat = _config.beats[i];
                if (beat.point > _point) return false;
                _spokenBeat = i;
                if (beat.speaker >= 0 && beat.speaker < _marchers.Count) Say(_marchers[beat.speaker], beat.barks);
                if (beat.hold <= 0f) continue;
                _holdUntil = Time.time + beat.hold;
                return true;
            }
            return false;
        }

        private bool AtTheGate()
        {
            if (Flat(_player.Transform.position, _gateSpot.position) > _config.gateDistance || !CursorManager.IsLocked) return false;
            int lead = Leader();
            if (lead >= 0) Say(_marchers[lead], _config.farewellBarks);
            Finish();
            return true;
        }

        private int Leader()
        {
            for (int i = 0; i < _marchers.Count; i++) if (!IsDown(_marchers[i])) return i;
            return -1;
        }

        // ----------------------------------------------------------------------------------------------------------------- helpers

        private bool TryTopic(Dialogue.StartDialogueNode topic, bool thenTopics)
        {
            if (topic == null || _sergeantPresence == null || !CursorManager.IsLocked || Time.time < _nextTopicAttempt) return false;
            if (IsDown(_sergeant) || _sergeant.IsInCombat || _player.Damageable.IsUnconscious || _player.Damageable.IsDead) return false;
            _nextTopicAttempt = Time.time + TOPIC_RETRY_INTERVAL;
            // It opens at once: a free cursor right after means it did.
            return _sergeantPresence.RequestForcedTopic(topic, thenTopics) && !CursorManager.IsLocked;
        }

        private void CallOver(EntityBrain speaker, Dialogue.BarkSetSO barks)
        {
            if (Time.time < _nextKeepUp || !Say(speaker, barks)) return;
            _nextKeepUp = Time.time + _config.keepUpCooldown;
        }

        private bool Say(EntityBrain speaker, Dialogue.BarkSetSO barks) =>
            barks != null && speaker != null && !IsDead(speaker) && speaker.Say(barks, _config.bubbleDuration);

        private static void SetGate(SwingGate gate, bool open, bool snap)
        {
            if (gate != null) gate.Set(open, snap);
        }

        private static bool Is(Fact fact) => fact != null && WorldStateManager.Instance != null && WorldStateManager.Instance.GetFact(fact);

        private static void Set(Fact fact)
        {
            if (fact != null && !Is(fact)) WorldStateManager.Instance.SetFact(fact, true);
        }

        private static bool IsDead(EntityBrain brain)
        {
            if (brain == null || !brain.TryGetComponent(out EntityHealth health)) return true;
            if (health.IsDead) return true;
            return brain.TryGetComponent(out PersistentID id) && id.KilledFact != null && WorldStateManager.Instance != null && WorldStateManager.Instance.IsKilled(id.KilledFact);
        }

        private static bool IsDown(EntityBrain brain) => IsDead(brain) || brain.GetComponent<EntityHealth>().IsUnconscious;

        private void Teleport(Transform spot)
        {
            var controller = _player.Transform.GetComponent<CharacterController>();
            bool was = controller != null && controller.enabled;
            if (was) controller.enabled = false;
            _player.Transform.SetPositionAndRotation(spot.position, Quaternion.Euler(0f, spot.eulerAngles.y, 0f));
            if (was) controller.enabled = true;
            var view = _player.Transform.GetComponentInChildren<CameraController>();
            if (view != null) view.Face(spot.eulerAngles.y, VIEW_PITCH);
        }

        // A fall kills up here, and a new game has no save to go back to.
        private static void Autosave()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.RequestAutosave();
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.3f, 0.2f, 0.9f);
            for (int i = 1; i < _lane.Count; i++) if (_lane[i] != null && _lane[i - 1] != null) Gizmos.DrawLine(_lane[i - 1].position, _lane[i].position);
            Gizmos.color = new Color(0.2f, 0.6f, 0.9f, 0.9f);
            for (int i = 1; i < _workerWay.Count; i++) if (_workerWay[i] != null && _workerWay[i - 1] != null) Gizmos.DrawLine(_workerWay[i - 1].position, _workerWay[i].position);
            if (_jumpTo != null) Gizmos.DrawWireSphere(_jumpTo.position, 0.4f);
            if (_fallEnd != null) Gizmos.DrawWireSphere(_fallEnd.position, 0.6f);
        }
#endif
    }
}
