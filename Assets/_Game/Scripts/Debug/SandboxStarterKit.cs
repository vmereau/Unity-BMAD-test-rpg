using System.Collections.Generic;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.Progression;
using UnityEngine;

namespace Game.DevTools
{
    /// <summary>
    /// Test scaffolding for the Sandbox region (spec-test-sandbox-scene): gives the player gold, learning points and a
    /// few items when the region starts a new game. Skipped while a save loads, so a quickload or a death restart
    /// keeps the saved state. Runs in <c>Start</c>, before <c>SceneLoader.RegionLoaded</c>, so the new-game snapshot
    /// already holds the kit. Dev tool: it calls the player's components directly.
    /// </summary>
    public class SandboxStarterKit : MonoBehaviour
    {
        private const string TAG = "[Sandbox]";

        [SerializeField, Min(0)] private int _gold = 1000;
        [SerializeField, Min(0)] private int _learningPoints = 100;
        [SerializeField] private List<StartingItem> _items = new List<StartingItem>();

        private void Start()
        {
            if (SaveSystem.Instance != null && SaveSystem.Instance.IsLoading)
            {
                GameLog.Info(TAG, "Save loading — starter kit skipped");
                return;
            }

            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                GameLog.Warn(TAG, "No GameObject tagged 'Player' — starter kit not given (play the Test Sandbox scenario)");
                return;
            }

            if (_gold > 0)
            {
                var gold = player.GetComponentInChildren<GoldSystem>();
                if (gold != null) gold.Add(_gold);
                else GameLog.Warn(TAG, "Player has no GoldSystem — gold not given");
            }

            if (_learningPoints > 0)
            {
                var lp = player.GetComponentInChildren<LearningPointSystem>();
                if (lp != null) lp.GiveLp(_learningPoints);
                else GameLog.Warn(TAG, "Player has no LearningPointSystem — LP not given");
            }

            int units = 0;
            var inventory = player.GetComponentInChildren<InventorySystem>();
            if (inventory == null)
            {
                if (_items.Count > 0) GameLog.Warn(TAG, "Player has no InventorySystem — items not given");
            }
            else
            {
                foreach (var entry in _items)
                    if (entry.item != null && entry.count > 0) units += inventory.AddItems(entry.item, entry.count);
            }

            GameLog.Info(TAG, $"Starter kit given: {_gold} gold, {_learningPoints} LP, {units} item units");
        }
    }
}
