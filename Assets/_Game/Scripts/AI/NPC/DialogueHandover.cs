using Game.Core;
using Game.Inventory;
using Game.Progression;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// This NPC gives the player a thing he carries, when his dialogue sets one of <c>_facts</c> (Zoller and Walter's purse). The opposite of
    /// <c>ChoiceOption.giveToNpc</c>, and not a <c>PlayerRewardSO</c>, which makes a new item: here the one he holds changes hands, so it is the
    /// same one a pickpocket or a looter could take. Works again each time the line plays, as long as he holds it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(InventorySystem))]
    public class DialogueHandover : MonoBehaviour
    {
        private const string TAG = "[DialogueHandover]";

        [Tooltip("Any of these being set by a line or a choice hands the item over.")]
        [SerializeField] private DialogueFact[] _facts;
        [SerializeField] private ItemSO _item;
        [Tooltip("Listened to: OnFactChanged.")]
        [SerializeField] private GameEventSO_Fact _onFactChanged;
        [Tooltip("Optional: the \"Received ...\" toast (OnRewardItemReceived).")]
        [SerializeField] private GameEventSO_String _onItemReceived;

        private InventorySystem _inventory;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            if (_facts == null || _facts.Length == 0 || _item == null || _onFactChanged == null)
                GameLog.Error(TAG, $"{name}: needs a fact, an item and _onFactChanged: he never hands it over");
        }

        private void OnEnable()
        {
            if (_onFactChanged != null) _onFactChanged.AddListener(HandleFactChanged);
        }

        private void OnDisable()
        {
            if (_onFactChanged != null) _onFactChanged.RemoveListener(HandleFactChanged);
        }

        private void HandleFactChanged(FactData data)
        {
            if (!data.value || _item == null || _facts == null) return;
            foreach (DialogueFact fact in _facts)
                if (FactKeys.Matches(fact, data.key))
                {
                    HandOver();
                    return;
                }
        }

        private void HandOver()
        {
            FactionMember player = TargetRegistry.Player;
            if (player == null || !player.Transform.TryGetComponent(out InventorySystem bag))
            {
                GameLog.Warn(TAG, $"{name}: no player inventory, he keeps {_item.itemName}");
                return;
            }
            if (!_inventory.TryConsume(_item))
            {
                GameLog.Warn(TAG, $"{name}: doesn't carry {_item.itemName} (any more), nothing to hand over");
                return;
            }
            if (!bag.AddItem(_item))
            {
                _inventory.ReturnItem(_item);
                GameLog.Warn(TAG, $"{name}: the player can't take {_item.itemName}, he keeps it");
                return;
            }
            GameLog.Info(TAG, $"{name} gave the player {_item.itemName}");
            _onItemReceived?.Raise(PlayerRewardSO.FormatItemReceived(_item.itemName, 1));
        }
    }
}
