using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A trap somebody asks the player to look at, once (spec-company-hunting-camp): the look sets a <see cref="WorldFact"/>, its only saved
    /// state, and what hangs in the snare goes into the player's bag. Until <c>_allowedOnce</c> is true the verb shows greyed out with
    /// <c>_notAllowedReason</c>: it is another man's snare. A bag that refuses the catch leaves the snare unchecked. The catch
    /// (<c>_catchVisual</c>) is gone once checked, also after a load, since facts come back before the region.
    /// </summary>
    public class SnareCheck : MonoBehaviour, IInteractable
    {
        private const string TAG = "[SnareCheck]";

        [Tooltip("Set when the player looks at it. One fact a snare: it is what the save remembers.")]
        [SerializeField] private WorldFact _checkedFact;
        [Tooltip("Any fact, usually the quest's 'accepted'. Until it is true the snare can't be checked. Empty = always.")]
        [SerializeField] private Fact _allowedOnce;
        [SerializeField] private string _notAllowedReason = "Not your snare";
        [SerializeField] private string _name = "Snare";
        [SerializeField] private string _prompt = "Check";

        [Header("Catch (optional)")]
        [SerializeField] private ItemSO _catch;
        [Tooltip("What hangs in the snare: hidden once it is checked.")]
        [SerializeField] private GameObject _catchVisual;

        private InventorySystem _inventory;

        public WorldFact CheckedFact => _checkedFact;
        public Fact AllowedOnce => _allowedOnce;
        public ItemSO Catch => _catch;

        public string InteractPrompt => _prompt;
        public string NameTag => _name;
        public bool CanInteract => enabled && !IsChecked;
        public string DisabledReason => IsAllowed ? string.Empty : _notAllowedReason;

        private bool IsChecked => IsTrue(_checkedFact);
        private bool IsAllowed => _allowedOnce == null || IsTrue(_allowedOnce);

        private static bool IsTrue(Fact fact) =>
            fact != null && WorldStateManager.Instance != null && WorldStateManager.Instance.GetFact(fact);

        private void Awake()
        {
            if (_checkedFact != null) return;
            GameLog.Error(TAG, $"{name}: no _checkedFact, it can't be checked");
            enabled = false;
        }

        private void Start()
        {
            if (_catchVisual != null && IsChecked) _catchVisual.SetActive(false);
            if (_catch == null) return;
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) _inventory = player.GetComponentInChildren<InventorySystem>();
            if (_inventory == null) GameLog.Error(TAG, $"{name}: no player InventorySystem, its catch can't be taken");
        }

        public void Interact()
        {
            if (!CanInteract || !IsAllowed || WorldStateManager.Instance == null) return;
            if (_catch != null && (_inventory == null || !_inventory.AddItem(_catch)))
            {
                GameLog.Warn(TAG, $"{name}: {_catch.itemName} couldn't be taken, left in the snare");
                return;
            }
            if (_catchVisual != null) _catchVisual.SetActive(false);
            WorldStateManager.Instance.SetWorldEvent(_checkedFact, true);
            GameLog.Info(TAG, $"{name} checked: {(_catch != null ? _catch.itemName : "empty")}");
        }
    }
}
