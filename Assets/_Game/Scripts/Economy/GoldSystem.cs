using Game.Core;
using UnityEngine;

namespace Game.Economy
{
    /// <summary>
    /// Minimal gold tracker for Epic 3 prototype. Holds the player's current gold total.
    /// Full economy integration (shops, loot, bribes) deferred to Epic 6.
    /// Story 3.4: Initial implementation.
    /// </summary>
    public class GoldSystem : MonoBehaviour
    {
        private const string TAG = "[Economy]";

        [SerializeField] private int _startingGold = 500;
        [SerializeField] private GameEventSO_Int _onGoldChanged;
        [Tooltip("Player only. Must match the inventory's gold collection channel.")]
        [SerializeField] private GameEventSO_GoldLootRequest _onGoldLootRequested;
        [Tooltip("Player only. A robber (NPC that knocked the player out) takes gold through it.")]
        [SerializeField] private GameEventSO_GoldTheftRequest _onGoldTheftRequested;
        [Tooltip("Player only. A catching / robbing NPC asks for (and takes back) the exact gold the player stole.")]
        [SerializeField] private GameEventSO_StolenGoodsRequest _onStolenGoodsRequested;

        public int Gold { get; private set; }

#if false // DISABLED: debug OnGUI — to be reworked
        private GUIStyle _guiStyle;
#endif

        private void Awake()
        {
            if (_onGoldChanged == null)
                GameLog.Warn(TAG, "OnGoldChanged event not assigned — gold change signals will be silent.");

            Gold = _startingGold;
        }

        private void OnEnable()
        {
            _onGoldLootRequested?.AddListener(HandleGoldLootRequested);
            _onGoldTheftRequested?.AddListener(HandleGoldTheftRequested);
            _onStolenGoodsRequested?.AddListener(HandleStolenGoodsRequested);
        }

        private void OnDisable()
        {
            _onGoldLootRequested?.RemoveListener(HandleGoldLootRequested);
            _onGoldTheftRequested?.RemoveListener(HandleGoldTheftRequested);
            _onStolenGoodsRequested?.RemoveListener(HandleStolenGoodsRequested);
        }

        // spec-theft-return-or-fight: the stolen gold still in the balance (query), or removed from it (take).
        private void HandleStolenGoodsRequested(StolenGoodsRequest request)
        {
            if (request == null || request.Victim != gameObject || request.GoldHandled) return;
            int amount = Mathf.Min(Gold, request.Gold);
            if (!request.TryHandleGold(amount) || !request.Take || amount <= 0) return;
            Gold -= amount;
            GameLog.Info(TAG, $"Gave up {amount} stolen gold. Remaining: {Gold}");
            _onGoldChanged?.Raise(Gold);
        }

        // Knockout robbery (spec-knockout-gold-looting): base + fraction of the balance, capped at what is left.
        private void HandleGoldTheftRequested(GoldTheftRequest request)
        {
            if (request == null || request.Victim != gameObject || request.Handled) return;
            int before = Gold;
            int taken = GoldTheftRules.Amount(before, request.BaseAmount, request.Fraction);
            if (!request.TryHandle(before, taken)) return;
            if (taken <= 0)
            {
                GameLog.Info(TAG, "Robbed while knocked out — no gold to take.");
                return;
            }
            Gold -= taken;
            GameLog.Info(TAG, $"Robbed of {taken} gold while knocked out. Remaining: {Gold}");
            _onGoldChanged?.Raise(Gold);
        }

        private void HandleGoldLootRequested(GoldLootRequest request)
        {
            if (request == null || request.Recipient != gameObject || request.Accepted) return;
            if (request.Amount <= 0 || Gold > int.MaxValue - request.Amount)
            {
                GameLog.Warn(TAG, "Gold collection rejected: amount is invalid or balance would overflow.");
                return;
            }
            if (!request.TryAccept()) return;
            Gold += request.Amount;
            GameLog.Info(TAG, $"Looted {request.Amount} gold. Total: {Gold}");
            _onGoldChanged?.Raise(Gold);
        }

        /// <summary>
        /// Attempts to spend the given amount. Returns false if insufficient funds.
        /// Deducts gold, logs, and raises the OnGoldChanged event on success.
        /// </summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || Gold < amount)
            {
                GameLog.Warn(TAG, $"TrySpend failed: requested {amount}, have {Gold}");
                return false;
            }

            Gold -= amount;
            GameLog.Info(TAG, $"Spent {amount} gold. Remaining: {Gold}");
            _onGoldChanged?.Raise(Gold);
            return true;
        }

        /// <summary>Adds gold to the total and raises the OnGoldChanged event.</summary>
        public void Add(int amount)
        {
            if (amount <= 0)
            {
                GameLog.Warn(TAG, $"Add called with non-positive amount: {amount} — ignored.");
                return;
            }

            Gold += amount;
            GameLog.Info(TAG, $"Gained {amount} gold. Total: {Gold}");
            _onGoldChanged?.Raise(Gold);
        }

        /// <summary>
        /// Empties the balance (a seizure, spec-fact-driven-seizure) and returns how much it held. Raises OnGoldChanged
        /// only when something was taken.
        /// </summary>
        public int TakeAll()
        {
            int taken = Gold;
            if (taken <= 0) return 0;
            Gold = 0;
            GameLog.Info(TAG, $"{name}: all {taken} gold taken.");
            _onGoldChanged?.Raise(Gold);
            return taken;
        }

        /// <summary>Save/load: sets gold directly (clamped to >= 0) and raises OnGoldChanged.</summary>
        public void RestoreGold(int gold)
        {
            Gold = Mathf.Max(0, gold);
            _onGoldChanged?.Raise(Gold);
        }

#if false // DISABLED: debug OnGUI — to be reworked
        private void OnGUI()
        {
            if (_guiStyle == null) _guiStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            GUI.Label(new Rect(10, 370, 300, 26), $"Gold: {Gold}", _guiStyle);
        }
#endif
    }
}
