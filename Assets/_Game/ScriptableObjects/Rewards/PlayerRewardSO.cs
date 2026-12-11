using System;
using System.Collections.Generic;
using Game.Inventory;
using Game.Player;
using Game.Quest;
using UnityEngine;

namespace Game.Progression
{
    public enum RewardFactType { Killed, Quest, Dialogue }

    [Serializable]
    public struct StatReward
    {
        public StatType statType;
        public int points;
    }

    [Serializable]
    public struct ItemReward
    {
        public ItemSO item;
        public int count;
    }

    [CreateAssetMenu(menuName = "Game/Rewards/Player Reward", fileName = "PlayerReward_")]
    public class PlayerRewardSO : ScriptableObject
    {
        [SerializeField] private RewardFactType _factType;

        [SerializeField] private Game.Core.KilledFact   _killedFact;
        [SerializeField] private Game.Core.QuestFact    _questFact;
        [SerializeField] private Game.Core.DialogueFact _dialogueFact;

        [Header("Rewards")]
        [SerializeField] private int _xpReward;
        [SerializeField] private int _lpReward;
        [SerializeField] private int _goldReward;
        [SerializeField] private List<StatReward> _statRewards = new List<StatReward>();
        [SerializeField] private List<ItemReward> _itemRewards = new List<ItemReward>();
        [Tooltip("Faction acts applied with the reward (join / leave / grant a rank / set a standing), in order, all or " +
                 "nothing: a refused list applies no act (warning), the other rewards still pay.")]
        [SerializeField] private List<Game.Factions.FactionAct> _factionActs = new List<Game.Factions.FactionAct>();

        public RewardFactType           FactType     => _factType;
        public Game.Core.KilledFact   KilledFact   => _killedFact;
        public Game.Core.QuestFact    QuestFact    => _questFact;
        public Game.Core.DialogueFact DialogueFact => _dialogueFact;
        public int XpReward   => _xpReward;
        public int LpReward   => _lpReward;
        public int GoldReward => _goldReward;
        public IReadOnlyList<StatReward> StatRewards => _statRewards;
        public IReadOnlyList<ItemReward> ItemRewards => _itemRewards;
        public IReadOnlyList<Game.Factions.FactionAct> FactionActs => _factionActs;

        /// <summary>Toast text for a reward item, e.g. "Received: Trout ×3" ("×N" only when N > 1).</summary>
        public static string FormatItemReceived(string itemName, int count) =>
            count > 1 ? $"Received: {itemName} ×{count}" : $"Received: {itemName}";

        public bool MatchesKilledFact(Game.Core.KilledFact fact) =>
            _factType == RewardFactType.Killed && _killedFact == fact;

        public bool MatchesDialogueFact(Game.Core.DialogueFact fact) =>
            _factType == RewardFactType.Dialogue && _dialogueFact == fact;

        public bool MatchesQuestState(QuestSO quest, Game.Core.QuestState state) =>
            _factType == RewardFactType.Quest &&
            _questFact != null &&
            !_questFact.IsStepState &&
            _questFact.Quest == quest &&
            _questFact.QuestState == state;

        public bool MatchesQuestStep(QuestSO quest, int stepIndex) =>
            _factType == RewardFactType.Quest &&
            _questFact != null &&
            _questFact.IsStepState &&
            _questFact.Quest == quest &&
            _questFact.QuestStepIndex == stepIndex;
    }
}
