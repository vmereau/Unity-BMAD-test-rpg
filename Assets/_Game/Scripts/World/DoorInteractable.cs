using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Interactable door that smoothly rotates its Visual child between its authored closed pose
    /// and an open angle. When unlocked (or no sibling Lockable), toggling happens locally with no
    /// event. When a sibling Lockable reports locked, it raises a GameEventSO_DoorOpenRequest so the
    /// player-side DoorSystem can resolve the skill check (mirrors ContainerInteractable).
    /// While a registered <see cref="DoorLatch"/> is usable (locked, player on its side), the leaf defers to it: same prompt,
    /// same action, and <see cref="Ownership"/> treats it as legal, so focusing the leaf from inside is never a theft.
    /// </summary>
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        private const string TAG = "[Door]";

        [SerializeField] private Transform _visual;
        [SerializeField] private float _openAngle = 90f;
        [SerializeField] private float _openDuration = 0.5f;
        [SerializeField] private string _interactPrompt = "Open Door";
        [SerializeField] private string _closePrompt = "Close Door";
        [SerializeField] private GameEventSO_DoorOpenRequest _onDoorOpenRequested;

        private Lockable _lockable;
        private DoorLatch _latch; // registered by the latch itself; optional
        private bool _isOpen;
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
                ToggleOpen();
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

        /// <summary>Unlocks the sibling Lockable, if any. Safe to call when already unlocked.</summary>
        public void Unlock() => _lockable?.Unlock();

        /// <summary>
        /// Public so the same-system DoorSystem can drive an open after a successful skill check.
        /// Starts/replaces the rotation coroutine toward the closed/open pose and flips _isOpen.
        /// </summary>
        public void ToggleOpen()
        {
            if (_visual == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name} has no Visual transform — cannot toggle");
                return;
            }
            if (!gameObject.activeInHierarchy) return; // coroutines silently stop when disabled

            if (_rotateRoutine != null) StopCoroutine(_rotateRoutine);

            _isOpen = !_isOpen;
            _rotateRoutine = StartCoroutine(RotateCoroutine(PoseFor(_isOpen)));
        }

        /// <summary>
        /// Save/load: snaps the door to open / closed with no animation (stops any running rotation).
        /// </summary>
        public void SetOpenImmediate(bool open)
        {
            CancelNpcRestore(); // a load is authoritative: no NPC restore runs over it
            if (_rotateRoutine != null)
            {
                StopCoroutine(_rotateRoutine);
                _rotateRoutine = null;
            }
            _isOpen = open;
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

        // Closed = authored rest pose; open = rest pose rotated by _openAngle around local Y.
        private Quaternion PoseFor(bool open) =>
            open ? _closedRotation * Quaternion.Euler(0f, _openAngle, 0f) : _closedRotation;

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
