using System;
using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.World
{
    public class ContainerInteractable : MonoBehaviour, IInteractable
    {
        private const string TAG = "[ContainerInteractable]";

        [SerializeField] private string _interactPrompt = "Open Container";
        [SerializeField] private string _nameTag = "Chest";
        [SerializeField] private GameEventSO_ContainerOpenRequest _onContainerOpenRequested;
        [Tooltip("The player can take from this container but not put into it (same mode as corpse loot).")]
        [SerializeField] private bool _takeOnly;

        private InventorySystem _inventory;
        private Lockable _lockable;

        public string InteractPrompt =>
            (_lockable != null && _lockable.IsLocked) ? _lockable.LockedPrompt : _interactPrompt;
        public string NameTag => _nameTag;

        public bool CanInteract => true;

        /// <summary>Raised when this container's window really opened for the player (past any lock gate), never on restore.</summary>
        public event Action Opened;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            if (_inventory == null)
            {
                GameLog.Error(TAG, "InventorySystem not found — ContainerInteractable disabled");
                enabled = false;
                return;
            }

            _lockable = GetComponent<Lockable>(); // optional → null means never locked

            if (_onContainerOpenRequested == null)
                GameLog.Warn(TAG, "No container open event assigned — Interact() will do nothing");
        }

        public void Interact()
        {
            if (_onContainerOpenRequested == null || _inventory == null) return;
            bool isLocked = _lockable != null && _lockable.IsLocked;
            _onContainerOpenRequested.Raise(new ContainerOpenRequestData
            {
                containerInventory = _inventory,
                isLocked = isLocked,
                requiredSkillId = isLocked ? _lockable.RequiredSkillId : null,
                keyItem = isLocked ? _lockable.KeyItem : null,
                takeOnly = _takeOnly,
                container = this
            });
        }

        /// <summary>Called by <see cref="ContainerSystem"/> once the container window is open: raises <see cref="Opened"/>.</summary>
        public void NotifyOpened() => Opened?.Invoke();

        /// <summary>Unlocks the sibling Lockable, if any. Safe to call when already unlocked.</summary>
        public void Unlock() => _lockable?.Unlock();
    }
}
