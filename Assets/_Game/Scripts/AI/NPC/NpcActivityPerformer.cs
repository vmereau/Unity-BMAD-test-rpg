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
    }

    /// <summary>
    /// The look of a routine activity (spec-npc-activities-seats), driven every frame by <see cref="EntityBrain"/>, which
    /// decides when the NPC is settled at its spot: the looping <c>Activity_</c> clip (work, sit) through
    /// <see cref="AIAnimationDriver.SetActivity"/>, the placeholder tool in the right hand with its grip, and the silent talk
    /// between NPCs at nearby Talk spots (gestures only — never a bark, a subtitle or a voice). Anything but the same mode
    /// next frame (a fight, a talk with the player, a knockout, a new block…) stops the clip and drops the tool at once.
    /// Data: <see cref="NpcActivityCatalogSO"/> (sitting needs none: the seat names its clip).
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcActivityPerformer : MonoBehaviour
    {
        private const string TAG = "[NpcActivity]";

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
        private bool _warnedCatalog;
        private readonly HashSet<string> _warnedStates = new HashSet<string>();
        private readonly HashSet<NpcWorkKind> _warnedKinds = new HashSet<NpcWorkKind>();

        // Talk
        private Vector3 _talkSpot;
        private float _nextGestureTime;
        private string _lastGesture;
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
            if (mode != _mode) Stop();
            _mode = mode;
            switch (mode)
            {
                case NpcActivityMode.Work: TickWork(workKind); break;
                case NpcActivityMode.Sit: TickSit(sitStateHash); break;
                case NpcActivityMode.Talk: TickTalk(talkSpot); break;
            }
        }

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
            if (_prop != null && _handPoses != null) _handPoses.RequestHeldToolGrip(entry.grip);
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

        private void RemoveProp()
        {
            if (_prop != null) Destroy(_prop);
            _prop = null;
            _propSource = null;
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
