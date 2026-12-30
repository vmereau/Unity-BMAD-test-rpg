using System;
using Game.Core;
using Game.Inventory;
using Game.Progression;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Reusable lock-data holder + Unlock() operation. The single source of truth for the
    /// "locked" concept, shared by DoorInteractable and ContainerInteractable via GetComponent.
    /// Absence of this component on an interactable means "never locked".
    /// Picking a lock needs the required skill + one lockpick (LockpickRules, resolved by DoorSystem /
    /// ContainerSystem); holding the optional key item opens it outright, nothing consumed. Unlock() is idempotent — calling it when already unlocked is harmless.
    /// </summary>
    public class Lockable : MonoBehaviour
    {
        private const string TAG = "[Lockable]";

        [SerializeField] private bool _isLocked = false;
        [SerializeField] private SkillSO _requiredSkill;
        [SerializeField] private string _lockedPrompt = "Locked";
        [Tooltip("Optional. A player holding this item opens the lock with no skill and no lockpick.")]
        [SerializeField] private ItemSO _keyItem;
        [Tooltip("While locked, no key, skill or lockpick opens it from this side: only its DoorLatch does (a door barred from inside).")]
        [SerializeField] private bool _isBarred = false;
        [Tooltip("No skill or lockpick opens it: only its key item does.")]
        [SerializeField] private bool _isKeyOnly = false;

        public bool IsLocked => _isLocked;
        public string RequiredSkillId => _requiredSkill != null ? _requiredSkill.skillId : null;
        public string LockedPrompt => _lockedPrompt;
        public ItemSO KeyItem => IsBarred ? null : _keyItem;
        /// <summary>Locked by a bar, not a lock: nothing opens it but its <see cref="DoorLatch"/>.</summary>
        public bool IsBarred => _isBarred && _isLocked;
        /// <summary>A lock nobody picks: only its <see cref="KeyItem"/> opens it.</summary>
        public bool IsKeyOnly => _isKeyOnly;

        /// <summary>Raised with the new state whenever it changes (Unlock / Lock / RestoreLocked). Same-system only
        /// (<see cref="DoorNavLink"/> re-gates its NavMesh link).</summary>
        public event Action<bool> LockChanged;

        private void Awake()
        {
            // Every lock must define its skill; resolvers fall back to "lockpick only" when it is missing.
            if (_isLocked && !_isBarred && !_isKeyOnly && _requiredSkill == null)
                GameLog.Warn(TAG, $"{gameObject.name} is locked but has no required skill — assign one");
            if (_isKeyOnly && _keyItem == null)
                GameLog.Warn(TAG, $"{gameObject.name} opens with its key only but has no key item — nothing opens it");
        }

        /// <summary>Save/load: sets the lock state directly (can re-lock). No log; raises <see cref="LockChanged"/> on a change.</summary>
        public void RestoreLocked(bool locked)
        {
            if (_isLocked == locked) return;
            _isLocked = locked;
            LockChanged?.Invoke(_isLocked);
        }

        public void Unlock()
        {
            if (!_isLocked) return;
            _isLocked = false;
            GameLog.Info(TAG, $"{gameObject.name} unlocked");
            LockChanged?.Invoke(false);
        }

        /// <summary>Locks it again (an NPC with the key, after passing a door). Idempotent.</summary>
        public void Lock()
        {
            if (_isLocked) return;
            _isLocked = true;
            GameLog.Info(TAG, $"{gameObject.name} locked");
            LockChanged?.Invoke(true);
        }
    }
}
