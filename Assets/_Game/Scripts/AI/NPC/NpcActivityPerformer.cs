using System.Collections.Generic;
using Game.Animations;
using Game.Core;
using Game.Inventory;
using Game.NPC;
using UnityEngine;

namespace Game.AI
{
    /// <summary>What an NPC shows at its routine spot this frame (spec-npc-activities-seats). Asked by the brain every frame.</summary>
    public enum NpcActivityMode
    {
        None,
        Work,
        Sit,
        Talk,
        Eat,
        /// <summary>Stands with nothing to do: now and then he stretches or looks about.</summary>
        Idle,
    }

    /// <summary>
    /// The look of a routine activity (spec-npc-activities-seats), driven every frame by <see cref="EntityBrain"/>, which
    /// decides when the NPC is settled at its spot: the looping <c>Activity_</c> clip (work, sit) through
    /// <see cref="AIAnimationDriver.SetActivity"/>, the placeholder tool in the right hand with its grip, and the silent talk
    /// between NPCs at nearby Talk spots (gestures only — never a bark, a subtitle or a voice). Anything but the same mode
    /// next frame (a fight, a talk with the player, a knockout, a new block…) stops the clip and drops the tool at once.
    /// Eating: random courses of the catalog, the bowl, bread and mug on the table in front, one of them in hand.
    /// Data: <see cref="NpcActivityCatalogSO"/> (sitting needs none: the seat names its clip).
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcActivityPerformer : MonoBehaviour
    {
        private const string TAG = "[NpcActivity]";
        private const float TABLE_PROBE = 0.45f; // ahead of the eater: inside the table's edge, short of its middle

        [Tooltip("Work clips, tools and the silent talk. None = sitting still works, Work / Talk just stand.")]
        [SerializeField] private NpcActivityCatalogSO _catalog;

        private static readonly List<NpcActivityPerformer> Talkers = new List<NpcActivityPerformer>();
        private static int _nextTalkId;
        private int _talkId; // stable order of a talk group: every member agrees who speaks

        private EntityBrain _brain;
        private AIAnimationDriver _driver;
        private HandPoseDriver _handPoses;
        private EquipmentVisuals _equipment;
        private Animator _animator;

        private NpcActivityMode _mode;
        private int _playingHash;
        private GameObject _prop;
        private GameObject _propSource;
        private GameObject _worn;
        private GameObject _wornSource;
        private bool _warnedCatalog;
        private readonly HashSet<string> _warnedStates = new HashSet<string>();
        private readonly HashSet<NpcWorkKind> _warnedKinds = new HashSet<NpcWorkKind>();

        // Meal: the dishes are made once and kept, hidden, between meals.
        private GameObject[] _dishes;
        private NpcActivityCatalogSO _dishesOf;
        private Transform _hand;
        private int _course = -1;
        private int _lastCourse = -1;
        private float _courseEnd;
        private bool _hasTable;
        private float _tableTop; // over the eater's root

        // Talk
        private Vector3 _talkSpot;
        private float _nextGestureTime;
        private string _lastGesture;
        private float _nextIdleTime;
        private string _lastIdle;
        private readonly List<string> _idleNames = new List<string>();
        private readonly List<NpcActivityPerformer> _group = new List<NpcActivityPerformer>();
        private readonly List<Vector3> _partnerPositions = new List<Vector3>();

        /// <summary>The catalog in use (assigned on <c>NPC_base Variant</c>; set by NpcRoutine on NPCs added without one).</summary>
        public NpcActivityCatalogSO Catalog
        {
            get => _catalog;
            set => _catalog = value;
        }

        /// <summary>True while a work clip plays with its tool (the brain stops checking the facing then).</summary>
        public bool IsWorking => _mode == NpcActivityMode.Work && _playingHash != 0;

        /// <summary>Settle angle of the catalog (degrees), 15 without one.</summary>
        public float SettleAngle => _catalog != null ? _catalog.settleAngle : 15f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Talkers.Clear();
            _nextTalkId = 0;
        }

        private void Awake()
        {
            _talkId = ++_nextTalkId;
            _brain = GetComponent<EntityBrain>();
            _driver = GetComponent<AIAnimationDriver>();
            _handPoses = GetComponent<HandPoseDriver>();
            _equipment = GetComponent<EquipmentVisuals>();
            _animator = GetComponentInChildren<Animator>();
        }

        private void OnDisable() => Stop();

        /// <summary>
        /// This frame's activity. <paramref name="sitStateHash"/>: the seat's clip (Sit). <paramref name="talkSpot"/>: where the
        /// NPC stands to talk (Talk; group membership is by spot, so a member walking back keeps its group).
        /// </summary>
        public void Tick(NpcActivityMode mode, NpcWorkKind workKind, int sitStateHash, Vector3 talkSpot)
        {
            // Between sitting and eating only the dishes change: a full stop would stand the body up for a moment.
            if (mode != _mode && IsSeated(mode) && IsSeated(_mode)) EndMeal();
            else if (mode != _mode) Stop();
            if (mode == NpcActivityMode.Eat && _mode != NpcActivityMode.Eat) StartMeal();
            if (mode == NpcActivityMode.Idle && _mode != NpcActivityMode.Idle) _nextIdleTime = Time.time + NextIdlePause() * Random.value;
            _mode = mode;
            switch (mode)
            {
                case NpcActivityMode.Work: TickWork(workKind); break;
                case NpcActivityMode.Sit: TickSit(sitStateHash); break;
                case NpcActivityMode.Talk: TickTalk(talkSpot); break;
                case NpcActivityMode.Eat: TickEat(sitStateHash); break;
                case NpcActivityMode.Idle: TickIdle(); break;
            }
        }

        private static bool IsSeated(NpcActivityMode mode) => mode == NpcActivityMode.Sit || mode == NpcActivityMode.Eat;

        /// <summary>Talk: flat direction to the middle of the partners, false while alone (or not talking).</summary>
        public bool TryGetTalkFacing(out Vector3 direction)
        {
            direction = Vector3.zero;
            if (_mode != NpcActivityMode.Talk || _group.Count < 2) return false;
            _partnerPositions.Clear();
            foreach (NpcActivityPerformer member in _group)
                if (member != this && member != null) _partnerPositions.Add(member.transform.position);
            direction = NpcActivityRules.FacingToGroup(transform.position, _partnerPositions);
            return direction != Vector3.zero;
        }

        /// <summary>Clip off, tool gone, out of any talk group. Safe to call any time.</summary>
        public void Stop()
        {
            if (_playingHash != 0 && _driver != null) _driver.SetActivity(0, 0f);
            _playingHash = 0;
            RemoveProp();
            RemoveWorn();
            EndMeal();
            Talkers.Remove(this);
            _group.Clear();
            _mode = NpcActivityMode.None;
        }

        private void TickWork(NpcWorkKind kind)
        {
            if (_catalog == null)
            {
                if (!_warnedCatalog) GameLog.Warn(TAG, $"{name}: no activity catalog — works standing still");
                _warnedCatalog = true;
                return;
            }
            if (!_catalog.TryGetWork(kind, out NpcActivityCatalogSO.WorkEntry entry))
            {
                if (_warnedKinds.Add(kind)) GameLog.Warn(TAG, $"{name}: no '{kind}' work in {_catalog.name} — stands instead");
                return;
            }
            if (!Play(entry.stateName)) return;
            HoldProp(entry);
            WearProp(entry);
            if (_prop == null || _handPoses == null) return;
            if (entry.clipFingers) _handPoses.RequestClipFingers();
            else _handPoses.RequestHeldToolGrip(entry.grip);
        }

        private void TickSit(int stateHash) => Play(stateHash, "seat clip");

        private bool Play(string stateName) => Play(Animator.StringToHash(stateName), stateName);

        private bool Play(int stateHash, string label)
        {
            if (_driver == null || stateHash == 0) return false;
            float blend = _catalog != null ? _catalog.activityBlend : 0.4f;
            if (_driver.SetActivity(stateHash, blend))
            {
                _playingHash = stateHash;
                return true;
            }
            if (_warnedStates.Add(label))
                GameLog.Warn(TAG, $"{name}: no Base state '{label}' — run Tools/Characters/Build Activity Clips");
            return false;
        }

        // --- Tool ---

        private void HoldProp(NpcActivityCatalogSO.WorkEntry entry)
        {
            if (entry.heldProp == null)
            {
                RemoveProp();
                return;
            }
            if (_prop != null && _propSource == entry.heldProp) return;
            RemoveProp();
            Transform socket = _equipment != null ? _equipment.RightHandSocket : null;
            if (socket == null && _animator != null && _animator.isHuman) socket = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (socket == null) return;
            _prop = Instantiate(entry.heldProp, socket);
            _prop.name = entry.heldProp.name;
            _prop.transform.SetLocalPositionAndRotation(entry.propPosition, Quaternion.Euler(entry.propEuler));
            _propSource = entry.heldProp;
            foreach (Collider collider in _prop.GetComponentsInChildren<Collider>(true)) Destroy(collider); // a prop, not a weapon
        }

        private void WearProp(NpcActivityCatalogSO.WorkEntry entry)
        {
            if (_worn != null && _wornSource == entry.wornProp) return;
            RemoveWorn();
            if (entry.wornProp == null || _animator == null || !_animator.isHuman) return;
            Transform bone = _animator.GetBoneTransform(entry.wornBone);
            if (bone == null) return;
            _worn = Instantiate(entry.wornProp, bone);
            _worn.name = entry.wornProp.name;
            _worn.transform.SetLocalPositionAndRotation(entry.wornPosition, Quaternion.Euler(entry.wornEuler));
            _wornSource = entry.wornProp;
            foreach (Collider collider in _worn.GetComponentsInChildren<Collider>(true)) Destroy(collider);
        }

        private void RemoveWorn()
        {
            if (_worn != null) Destroy(_worn);
            _worn = null;
            _wornSource = null;
        }

        private void RemoveProp()
        {
            if (_prop != null) Destroy(_prop);
            _prop = null;
            _propSource = null;
        }

        // --- Meal ---

        private void StartMeal()
        {
            _course = -1;
            if (_catalog == null) return;
            _courseEnd = Time.time + Random.Range(_catalog.firstBiteDelay.x, _catalog.firstBiteDelay.y);
            MakeDishes();
            if (_dishes == null) return;
            // The table top, or none: at a fire he eats what he can hold.
            Vector3 over = transform.TransformPoint(new Vector3(0f, _catalog.tableHeight + _catalog.tableTolerance, TABLE_PROBE));
            _hasTable = Physics.Raycast(over, Vector3.down, out RaycastHit hit, _catalog.tableTolerance * 2f, _catalog.tableMask,
                QueryTriggerInteraction.Ignore);
            _tableTop = _hasTable ? transform.InverseTransformPoint(hit.point).y : _catalog.tableHeight;
            for (int i = 0; i < _dishes.Length; i++)
                if (_dishes[i] != null) PutDown(i, true);
        }

        private void MakeDishes()
        {
            if (_dishes != null && _dishesOf == _catalog) return;
            _dishesOf = _catalog;
            NpcActivityCatalogSO.MealItem[] items = _catalog.mealItems;
            _dishes = new GameObject[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].prefab == null) continue;
                _dishes[i] = Instantiate(items[i].prefab, transform);
                _dishes[i].name = items[i].prefab.name;
                foreach (Collider collider in _dishes[i].GetComponentsInChildren<Collider>(true)) Destroy(collider);
                _dishes[i].SetActive(false);
            }
        }

        private void TickEat(int sitStateHash)
        {
            if (_catalog == null || _dishes == null)
            {
                if (!_warnedCatalog) GameLog.Warn(TAG, $"{name}: no activity catalog — sits at table without eating");
                _warnedCatalog = true;
                TickSit(sitStateHash);
                return;
            }
            NpcActivityCatalogSO.EatCourse[] courses = _catalog.eatCourses;
            if (Time.time >= _courseEnd)
            {
                if (_course >= 0) // hands down: a rest before the next one
                {
                    LayDown(courses[_course].heldItem);
                    _lastCourse = _course;
                    _course = -1;
                    _courseEnd = Time.time + Random.Range(_catalog.coursePause.x, _catalog.coursePause.y);
                }
                else
                {
                    _course = NpcActivityRules.NextCourse(courses, _hasTable, _lastCourse, Random.value);
                    if (_course < 0) _courseEnd = float.PositiveInfinity;
                    else
                    {
                        NpcActivityCatalogSO.EatCourse next = courses[_course];
                        int loops = Random.Range(Mathf.Max(1, next.loops.x), Mathf.Max(1, next.loops.y) + 1);
                        _courseEnd = Time.time + loops * next.loopSeconds;
                        TakeUp(next.heldItem);
                    }
                }
            }
            SlideDishes(_course >= 0 ? courses[_course] : null);
            if (_course < 0 || !Play(courses[_course].stateName))
            {
                TickSit(sitStateHash);
                return;
            }
            if (_handPoses != null) _handPoses.RequestClipFingers();
        }

        private bool IsDish(int i) => i >= 0 && i < _dishes.Length && _dishes[i] != null;

        private void TakeUp(int i)
        {
            if (!IsDish(i)) return;
            if (_hand == null && _animator != null && _animator.isHuman) _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (_hand == null) return;
            NpcActivityCatalogSO.MealItem item = _catalog.mealItems[i];
            _dishes[i].transform.SetParent(_hand, false);
            _dishes[i].transform.SetLocalPositionAndRotation(item.heldPosition, item.heldRotation);
            _dishes[i].SetActive(true);
        }

        private void LayDown(int i)
        {
            if (IsDish(i)) PutDown(i, true);
        }

        private void PutDown(int i, bool show)
        {
            NpcActivityCatalogSO.MealItem item = _catalog.mealItems[i];
            Transform dish = _dishes[i].transform;
            dish.SetParent(transform, false);
            dish.SetLocalPositionAndRotation(OnTable(item.tablePosition), Quaternion.Euler(item.tableEuler));
            _dishes[i].SetActive(show && item.onTable && _hasTable);
        }

        private Vector3 OnTable(Vector3 position) => new Vector3(position.x, _tableTop + position.y, position.z);

        // The bowl comes up close for its own course and goes back out of the way after it.
        private void SlideDishes(NpcActivityCatalogSO.EatCourse course)
        {
            if (!_hasTable) return;
            float step = _catalog.dishSpeed * Time.deltaTime;
            for (int i = 0; i < _dishes.Length; i++)
            {
                if (_dishes[i] == null || !_catalog.mealItems[i].onTable || (course != null && course.heldItem == i)) continue;
                Vector3 to = OnTable(course != null && course.nearItem == i ? course.nearPosition : _catalog.mealItems[i].tablePosition);
                Transform dish = _dishes[i].transform;
                dish.localPosition = Vector3.MoveTowards(dish.localPosition, to, step);
            }
        }

        private void EndMeal()
        {
            if (_dishes == null) return;
            _course = -1;
            if (!gameObject.activeInHierarchy) // going inactive: nothing can change parent now
            {
                foreach (GameObject dish in _dishes) if (dish != null) Destroy(dish);
                _dishes = null;
                return;
            }
            for (int i = 0; i < _dishes.Length; i++)
                if (_dishes[i] != null) PutDown(i, false);
        }

        // --- Standing idle ---

        private float NextIdlePause() =>
            _catalog == null ? 0f : Random.Range(Mathf.Max(5f, _catalog.idleInterval.x), Mathf.Max(5f, _catalog.idleInterval.y));

        private void TickIdle()
        {
            if (_catalog == null || _brain == null || Time.time < _nextIdleTime) return;
            _nextIdleTime = Time.time + NextIdlePause();
            bool handsFull = _equipment != null && (_equipment.TorchInHand || _equipment.ShieldInHand || _equipment.WeaponInHand);
            NpcActivityRules.IdlesFor(_catalog.idleClips, handsFull, _idleNames);
            string idle = NpcActivityRules.PickGesture(_idleNames, _lastIdle, Random.value);
            if (idle != null && _brain.PlayCrowdClip(Animator.StringToHash(idle), _catalog.gestureBlend)) _lastIdle = idle;
        }

        // --- Silent talk ---

        private void TickTalk(Vector3 spot)
        {
            _talkSpot = spot;
            if (!Talkers.Contains(this)) Talkers.Add(this);
            if (_catalog == null) return;
            float radius = _catalog.talkGroupRadius;
            _group.Clear();
            foreach (NpcActivityPerformer other in Talkers)
            {
                if (other == null || other._mode != NpcActivityMode.Talk) continue;
                Vector3 offset = other._talkSpot - _talkSpot;
                offset.y = 0f;
                if (offset.sqrMagnitude <= radius * radius) _group.Add(other);
            }
            if (_group.Count < 2) return;
            _group.Sort((a, b) => a._talkId.CompareTo(b._talkId));
            if (Time.time < _nextGestureTime || _brain == null) return;

            bool speaking = NpcActivityRules.SpeakerIndex(Time.time, _catalog.talkTurnSeconds, _group.Count) == _group.IndexOf(this);
            Vector2 interval = speaking ? _catalog.speakerGestureInterval : _catalog.listenerGestureInterval;
            _nextGestureTime = Time.time + Random.Range(Mathf.Max(0.5f, interval.x), Mathf.Max(0.5f, interval.y));
            if (!speaking && Random.value > _catalog.listenChance) return;
            string gesture = NpcActivityRules.PickGesture(speaking ? _catalog.speakerGestures : _catalog.listenerGestures,
                _lastGesture, Random.value);
            if (gesture == null) return;
            if (_brain.PlayCrowdClip(Animator.StringToHash(gesture), _catalog.gestureBlend)) _lastGesture = gesture;
        }
    }
}
