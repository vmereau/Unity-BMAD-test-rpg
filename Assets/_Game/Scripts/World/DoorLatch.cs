using Game.AI;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Inner-face latch of a locked door: from the latch side, "Lift the latch" unlocks and opens the target door with
    /// no skill, key or lockpick, so nobody is trapped behind it. Interactable only while the door is locked and the
    /// player stands on the latch side (in front of this transform's +Z), so it can't be reached through the door.
    /// Same-system direct calls into <see cref="DoorInteractable"/>. Needs its own collider on the Interactable layer.
    /// </summary>
    public class DoorLatch : MonoBehaviour, IInteractable
    {
        private const string TAG = "[DoorLatch]";

        [SerializeField] private DoorInteractable _door;
        [SerializeField] private string _interactPrompt = "Lift the latch";
        [Tooltip("Optional: set true when the player lifts this latch (e.g. SealedPassage's 'door opens from inside' report line).")]
        [SerializeField] private WorldFact _unlatchedFact; // indexed by the Quest Explorer by this field name

        [Tooltip("Optional: the bar itself, shown only while the door is locked.")]
        [SerializeField] private GameObject _shownWhileLocked;

        private Lockable _lockable;

        public string InteractPrompt => _interactPrompt;
        public string NameTag => "";
        /// <summary>The door this latch opens; its closed leaf never hides the latch from focus.</summary>
        public DoorInteractable Door => _door;

        public bool CanInteract
        {
            get
            {
                if (_door == null || _lockable == null || !_lockable.IsLocked) return false;
                var player = TargetRegistry.Player;
                return player != null && IsOnLatchSide(transform.position, transform.forward, player.transform.position);
            }
        }

        private void Awake()
        {
            if (_door == null)
            {
                GameLog.Error(TAG, $"{name}: no door assigned — disabled.");
                enabled = false;
                return;
            }
            _lockable = _door.GetComponent<Lockable>();
            if (_lockable == null)
                GameLog.Warn(TAG, $"{name}: door '{_door.name}' has no Lockable — the latch is never needed");
            else if (_shownWhileLocked != null)
            {
                _lockable.LockChanged += ShowBar;
                ShowBar(_lockable.IsLocked);
            }
        }

        private void OnDestroy()
        {
            if (_lockable != null) _lockable.LockChanged -= ShowBar;
        }

        private void ShowBar(bool locked)
        {
            if (_shownWhileLocked != null) _shownWhileLocked.SetActive(locked);
        }

        // Registered while enabled, so a latch that starts inactive still hands the leaf over once it wakes.
        private void OnEnable()
        {
            if (_door != null) _door.RegisterLatch(this); // the leaf defers to this latch while it is usable
        }

        public void Interact()
        {
            if (!CanInteract) return;
            _door.CancelNpcRestore(); // the player's lift stands over a passing NPC's restore
            _door.Unlock();
            _door.RequestOpen();
            if (_unlatchedFact != null && !RecordUnlatch(_unlatchedFact, WorldStateManager.Instance))
                GameLog.Warn(TAG, $"{name}: no WorldStateManager — {_unlatchedFact.name} not set");
            GameLog.Info(TAG, $"{_door.name} unlatched from the inside");
        }

        /// <summary>Sets <paramref name="fact"/> true on <paramref name="state"/>; false when either is missing.</summary>
        public static bool RecordUnlatch(WorldFact fact, WorldStateManager state)
        {
            if (fact == null || state == null) return false;
            state.SetWorldEvent(fact, true);
            return true;
        }

        /// <summary>Pure: true when <paramref name="point"/> is in front of the latch (its +Z side).</summary>
        public static bool IsOnLatchSide(Vector3 latchPosition, Vector3 latchForward, Vector3 point) =>
            Vector3.Dot(point - latchPosition, latchForward) > 0f;
    }
}
