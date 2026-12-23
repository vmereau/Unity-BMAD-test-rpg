using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Interactable door that smoothly rotates its Visual child between its authored closed pose
    /// and an open angle, away from whoever opens it (<see cref="DoorSwing"/>; <c>_swingsBothWays</c> off = always the
    /// authored way). Closing is local. Opening raises a GameEventSO_DoorOpenRequest: the player-side DoorSystem resolves a
    /// sibling Lockable's skill check (mirrors ContainerInteractable) and has the player walk up and push
    /// (<c>PlayerDoorOpening</c>). Without that event an unlocked door swings at once.
    /// While a registered <see cref="DoorLatch"/> is usable (locked, player on its side), the leaf defers to it: same prompt,
    /// same action, and <see cref="Ownership"/> treats it as legal, so focusing the leaf from inside is never a theft.
    /// </summary>
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        private const string TAG = "[Door]";

        [SerializeField] private Transform _visual;
        [SerializeField] private float _openAngle = 90f;
        [Tooltip("Opens away from whoever opens it. Off: always the authored way (the other side is built shut).")]
        [SerializeField] private bool _swingsBothWays = true;
        [SerializeField] private float _openDuration = 0.5f;
        [SerializeField] private string _interactPrompt = "Open Door";
        [SerializeField] private string _closePrompt = "Close Door";
        [SerializeField] private GameEventSO_DoorOpenRequest _onDoorOpenRequested;

        private Lockable _lockable;
        private DoorLatch _latch; // registered by the latch itself; optional
        private bool _isOpen;
        private bool _isReversed; // opens (or opened last) against the authored angle
        private Coroutine _rotateRoutine;
        private Quaternion _closedRotation = Quaternion.identity; // authored rest pose, captured in Awake

        // NPC passages (spec-npc-door-traversal): the state the first NPC found, restored once the last one is through.
        private int _npcPassages;
        private bool _hasSnapshot;
        private bool _foundOpen;
        private bool _foundLocked;
        private Coroutine _restoreRoutine;
        private const float RESTORE_POLL_SECONDS = 0.25f;
        private static readonly WaitForSeconds RESTORE_POLL = new WaitForSeconds(RESTORE_POLL_SECONDS);
        private DoorNavLink _navLink; // optional sibling: its link area waits while an NPC holds the door

        public string InteractPrompt
        {
            get
            {
                if (DefersToLatch) return _latch.InteractPrompt;
                if (_lockable != null && _lockable.IsLocked) return _lockable.LockedPrompt;
                return _isOpen ? _closePrompt : _interactPrompt;
            }
        }

        public string NameTag => "";
        public bool IsOpen => _isOpen;
        public float OpenDuration => _openDuration;
        public Lockable Lockable => _lockable;

        /// <summary>True while the leaf is still swinging.</summary>
        public bool IsRotating => _rotateRoutine != null;

        /// <summary>True while at least one NPC is crossing (its link's area is then left as it was).</summary>
        public bool IsHeldByNpc => _npcPassages > 0;

        /// <summary>The Visual's authored closed local rotation (the leaf's rest pose, whatever its state now).</summary>
        public Quaternion ClosedVisualRotation => _closedRotation;
        public Transform Visual => _visual;

        /// <summary>Open state to save: the state the NPCs found while a passage holds the door, else the live one.</summary>
        public bool SavedOpen => _hasSnapshot ? _foundOpen : _isOpen;

        /// <summary>True when the leaf is turned against its authored angle (saved with the open state).</summary>
        public bool IsReversed => _isReversed;

        /// <summary>The leaf's geometry, for whoever stands at it; false without a Visual or its box collider.</summary>
        public bool TryGetSwing(out DoorSwing swing)
        {
            swing = default;
            if (_visual == null || !_visual.TryGetComponent(out BoxCollider box)) return false;
            Transform parent = _visual.parent;
            swing = new DoorSwing(parent != null ? parent.localToWorldMatrix : Matrix4x4.identity, _visual.localPosition,
                _closedRotation, _visual.localScale, new Bounds(box.center, box.size));
            return true;
        }

        /// <summary>Lock state to save (see <see cref="SavedOpen"/>).</summary>
        public bool SavedLocked => _hasSnapshot ? _foundLocked : _lockable != null && _lockable.IsLocked;

        /// <summary>True while the inner latch can open this door for the player: the leaf then acts as the latch.</summary>
        public bool DefersToLatch => _latch != null && _latch.isActiveAndEnabled && _latch.CanInteract;

        /// <summary>Called by <see cref="DoorLatch"/> when it is enabled. One latch per door; a second replaces the first (warned).</summary>
        public void RegisterLatch(DoorLatch latch)
        {
            if (_latch != null && _latch != latch)
                GameLog.Warn(TAG, $"{gameObject.name}: latch '{latch.name}' replaces '{_latch.name}' — one latch per door");
            _latch = latch;
        }
        public bool CanInteract => true;

        private void Awake()
        {
            _lockable = GetComponent<Lockable>(); // optional → null means never locked
            _navLink = GetComponent<DoorNavLink>();
            if (_visual == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name} has no Visual transform assigned — door cannot rotate");
                return;
            }
            // Capture the authored rest pose as "closed" so a non-identity Visual rotation is respected.
            _closedRotation = _visual.localRotation;
        }

        public void Interact()
        {
            CancelNpcRestore(); // the player takes over: whatever they do stands

            if (DefersToLatch)
            {
                _latch.Interact();
                return;
            }

            if (_lockable == null || !_lockable.IsLocked)
            {
                if (_isOpen) ToggleOpen();
                else RequestOpen();
                return;
            }

            if (_onDoorOpenRequested == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name} is locked but no door-open event assigned — cannot request unlock");
                return;
            }

            _onDoorOpenRequested.Raise(new DoorOpenRequestData
            {
                door = this,
                isLocked = true,
                requiredSkillId = _lockable.RequiredSkillId,
                keyItem = _lockable.KeyItem
            });
        }

        /// <summary>
        /// The player opens this unlocked door: through the DoorSystem, so that he walks up and pushes it. Without the event
        /// it swings at once.
        /// </summary>
        public void RequestOpen()
        {
            if (_isOpen) return;
            if (_onDoorOpenRequested == null)
            {
                ToggleOpen();
                return;
            }
            _onDoorOpenRequested.Raise(new DoorOpenRequestData { door = this, isLocked = false, requiredSkillId = "" });
        }

        /// <summary>Unlocks the sibling Lockable, if any. Safe to call when already unlocked.</summary>
        public void Unlock() => _lockable?.Unlock();

        /// <summary>
        /// Public so the same-system DoorSystem can drive an open after a successful skill check.
        /// Starts/replaces the rotation coroutine toward the closed/open pose and flips _isOpen. Opens the authored way:
        /// use the overload when someone opens it.
        /// </summary>
        public void ToggleOpen() => Toggle(false);

        /// <summary>As <see cref="ToggleOpen()"/>, away from <paramref name="opener"/> (a world position) when it opens.</summary>
        public void ToggleOpen(Vector3 opener) =>
            Toggle(_swingsBothWays && TryGetSwing(out DoorSwing swing)
                   && !Mathf.Approximately(swing.AngleAwayFrom(opener, _openAngle), _openAngle));

        private void Toggle(bool reversed)
        {
            if (_visual == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name} has no Visual transform — cannot toggle");
                return;
            }
            if (!gameObject.activeInHierarchy) return; // coroutines silently stop when disabled

            if (_rotateRoutine != null) StopCoroutine(_rotateRoutine);

            _isOpen = !_isOpen;
            if (_isOpen) _isReversed = reversed;
            _rotateRoutine = StartCoroutine(RotateCoroutine(PoseFor(_isOpen)));
        }

        /// <summary>
        /// Save/load: snaps the door to open / closed with no animation (stops any running rotation).
        /// </summary>
        /// <param name="reversed">Which way it stands open: <see cref="IsReversed"/> when it was saved.</param>
        public void SetOpenImmediate(bool open, bool reversed = false)
        {
            CancelNpcRestore(); // a load is authoritative: no NPC restore runs over it
            if (_rotateRoutine != null)
            {
                StopCoroutine(_rotateRoutine);
                _rotateRoutine = null;
            }
            _isOpen = open;
            _isReversed = open && reversed && _swingsBothWays;
            if (_visual != null) _visual.localRotation = PoseFor(_isOpen);
        }

        /// <summary>
        /// An NPC starts crossing (<c>NpcDoorUser</c>). The first one records the state it found; a pending restore is
        /// called off while another NPC comes through.
        /// </summary>
        public void BeginNpcPassage()
        {
            if (_restoreRoutine != null)
            {
                StopCoroutine(_restoreRoutine);
                _restoreRoutine = null;
            }
            else if (!_hasSnapshot) // first NPC, or the first after the player took over
            {
                _hasSnapshot = true;
                _foundOpen = _isOpen;
                _foundLocked = _lockable != null && _lockable.IsLocked;
            }
            _npcPassages++;
        }

        /// <summary>
        /// An NPC is through (or gave up). The last one starts the restore: once nobody stands in the doorway
        /// (<paramref name="isDoorwayBusy"/>) or after <paramref name="maxWait"/> seconds, the door is closed and
        /// relocked as found.
        /// </summary>
        /// <param name="playerNearby">True when the player is close: the door is then closed but not relocked, so a
        /// player who slipped in behind the NPC is never locked in.</param>
        public void EndNpcPassage(System.Func<bool> isDoorwayBusy, System.Func<bool> playerNearby, float maxWait)
        {
            if (_npcPassages > 0) _npcPassages--;
            if (_npcPassages > 0) return;
            if (_navLink != null) _navLink.RefreshArea(); // applies a lock change deferred during the passage
            if (!_hasSnapshot) return;
            if (!gameObject.activeInHierarchy)
            {
                RestoreSnapshot(immediate: true, playerNearby);
                return;
            }
            _restoreRoutine = StartCoroutine(RestoreCoroutine(isDoorwayBusy, playerNearby, maxWait));
        }

        private IEnumerator RestoreCoroutine(System.Func<bool> isDoorwayBusy, System.Func<bool> playerNearby, float maxWait)
        {
            float waited = 0f;
            while (waited < maxWait && isDoorwayBusy != null && isDoorwayBusy())
            {
                yield return RESTORE_POLL;
                waited += RESTORE_POLL_SECONDS;
            }
            _restoreRoutine = null;
            RestoreSnapshot(immediate: false, playerNearby);
        }

        private void RestoreSnapshot(bool immediate, System.Func<bool> playerNearby)
        {
            if (!_hasSnapshot) return;
            _hasSnapshot = false;
            bool nowLocked = _lockable != null && _lockable.IsLocked;
            DoorNavRules.RestoreActions(_foundOpen, _foundLocked, _isOpen, nowLocked, out bool close, out bool relock);
            if (relock && playerNearby != null && playerNearby())
            {
                relock = false;
                GameLog.Info(TAG, $"{gameObject.name}: player close by — closed, left unlocked");
            }
            if (close)
            {
                if (immediate) SetOpenImmediate(false);
                else ToggleOpen();
            }
            if (relock) _lockable.Lock();
        }

        /// <summary>
        /// Someone other than a passing NPC acts on the door (the player, the inner latch, a load): the NPCs' pending
        /// restore is dropped so that action stands. Passages still in progress keep their count.
        /// </summary>
        public void CancelNpcRestore()
        {
            _hasSnapshot = false;
            if (_restoreRoutine == null) return;
            StopCoroutine(_restoreRoutine);
            _restoreRoutine = null;
        }

        // Closed = authored rest pose; open = rest pose rotated by _openAngle around local Y, either way.
        private Quaternion PoseFor(bool open) =>
            open ? _closedRotation * Quaternion.Euler(0f, _isReversed ? -_openAngle : _openAngle, 0f) : _closedRotation;

        private IEnumerator RotateCoroutine(Quaternion end)
        {
            Quaternion start = _visual.localRotation;

            // Per-frame lerp (yield return null) — the cached-WaitForSeconds rule does not apply here.
            float elapsed = 0f;
            while (elapsed < _openDuration)
            {
                elapsed += Time.deltaTime;
                float t = _openDuration > 0f ? Mathf.Clamp01(elapsed / _openDuration) : 1f;
                _visual.localRotation = Quaternion.Slerp(start, end, t);
                yield return null;
            }

            _visual.localRotation = end; // snap to exact target
            _rotateRoutine = null;
        }

        private void OnDisable()
        {
            // A restore cut short by the disable is applied at once, so the door never stays held open.
            if (_restoreRoutine != null)
            {
                _restoreRoutine = null;
                RestoreSnapshot(immediate: true, null);
            }

            // Unity silently stops coroutines on disable. Snap to the logical pose so _isOpen and the
            // transform never desync, and clear the stale handle (F4).
            if (_rotateRoutine == null) return;
            _rotateRoutine = null;
            if (_visual != null) _visual.localRotation = PoseFor(_isOpen);
        }
    }
}
