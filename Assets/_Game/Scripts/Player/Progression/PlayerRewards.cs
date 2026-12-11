using System.Collections.Generic;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.NPC;
using Game.Player;
using Game.Quest;
using UnityEngine;

namespace Game.Progression
{
    public class PlayerRewards : MonoBehaviour
    {
        private const string TAG = "[PlayerRewards]";

        // ── Required ──────────────────────────────────────────────────────────
        [SerializeField] private GameEventSO_EntityKilled _onEntityKilled;
        [Tooltip("First knockout of an NPC by the player (WorldStateManager) → NPCEntity.XpOnKnockout.")]
        [SerializeField] private GameEventSO_EntityKilled _onEntityKnockedOut;
        [SerializeField] private XPSystem                 _xpSystem;

        // ── Dialogue event channel ────────────────────────────────────────────
        [SerializeField] private GameEventSO_DialogueFact _onDialoguePlayed;

        // ── Quest event channels (same SO assets as QuestEventsManager) ───────
        [SerializeField] private GameEventSO_Quest     _onQuestStarted;
        [SerializeField] private GameEventSO_Quest     _onQuestCompleted;
        [SerializeField] private GameEventSO_Quest     _onQuestFailed;
        [SerializeField] private GameEventSO_QuestStep _onQuestStepCompleted;

        // ── Optional reward systems ───────────────────────────────────────────
        [SerializeField] private LearningPointSystem _lpSystem;
        [SerializeField] private PlayerStats         _playerStats;
        [SerializeField] private GoldSystem          _goldSystem;
        [SerializeField] private InventorySystem     _inventory;

        // ── Reward notification channels (HUD toasts) ─────────────────────────
        [SerializeField] private GameEventSO_Int    _onRewardGoldGained;
        [SerializeField] private GameEventSO_String _onRewardItemReceived;
        [Tooltip("Raised before a quest step's XP is paid, so the quest progress toast shows it (spec-quest-progress-toast).")]
        [SerializeField] private GameEventSO_QuestStepReward _onQuestStepRewarded;

        // ── Reward definitions ────────────────────────────────────────────────
        [SerializeField] private List<PlayerRewardSO> _rewards = new List<PlayerRewardSO>();

        private void Awake()
        {
            if (_xpSystem == null)
            {
                GameLog.Error(TAG, "XPSystem not assigned — PlayerRewards disabled.");
                enabled = false;
                return;
            }
            if (_onEntityKilled       == null) GameLog.Warn(TAG, "OnEntityKilled not assigned — no XP from kills.");
            if (_onEntityKnockedOut   == null) GameLog.Warn(TAG, "OnEntityKnockedOut not assigned — no XP from knockouts.");
            if (_onDialoguePlayed     == null) GameLog.Warn(TAG, "OnDialoguePlayed not assigned — no dialogue rewards.");
            if (_onQuestStarted       == null) GameLog.Warn(TAG, "OnQuestStarted not assigned — no quest-started rewards.");
            if (_onQuestCompleted     == null) GameLog.Warn(TAG, "OnQuestCompleted not assigned — no quest-completed rewards.");
            if (_onQuestFailed        == null) GameLog.Warn(TAG, "OnQuestFailed not assigned — no quest-failed rewards.");
            if (_onQuestStepCompleted == null) GameLog.Warn(TAG, "OnQuestStepCompleted not assigned — no quest-step rewards.");
            if (_lpSystem             == null) GameLog.Warn(TAG, "LearningPointSystem not assigned — LP rewards skipped.");
            if (_playerStats          == null) GameLog.Warn(TAG, "PlayerStats not assigned — stat rewards skipped.");
            if (_goldSystem           == null) GameLog.Warn(TAG, "GoldSystem not assigned — gold rewards skipped.");
            if (_inventory            == null) GameLog.Warn(TAG, "InventorySystem not assigned — item rewards skipped.");
            if (_onRewardGoldGained   == null) GameLog.Warn(TAG, "OnRewardGoldGained not assigned — reward gold toasts disabled.");
            if (_onRewardItemReceived == null) GameLog.Warn(TAG, "OnRewardItemReceived not assigned — reward item toasts disabled.");
            if (_onQuestStepRewarded  == null) GameLog.Warn(TAG, "OnQuestStepRewarded not assigned — step XP shows as a generic XP toast.");
        }

        private void OnEnable()
        {
            if (_onEntityKilled       != null) _onEntityKilled.AddListener(HandleEntityKilled);
            if (_onEntityKnockedOut   != null) _onEntityKnockedOut.AddListener(HandleEntityKnockedOut);
            if (_onDialoguePlayed     != null) _onDialoguePlayed.AddListener(HandleDialoguePlayed);
            if (_onQuestStarted       != null) _onQuestStarted.AddListener(HandleQuestStarted);
            if (_onQuestCompleted     != null) _onQuestCompleted.AddListener(HandleQuestCompleted);
            if (_onQuestFailed        != null) _onQuestFailed.AddListener(HandleQuestFailed);
            if (_onQuestStepCompleted != null) _onQuestStepCompleted.AddListener(HandleQuestStepCompleted);
        }

        private void OnDisable()
        {
            // Guard: Awake may disable before OnEnable runs
            if (_onEntityKilled       != null) _onEntityKilled.RemoveListener(HandleEntityKilled);
            if (_onEntityKnockedOut   != null) _onEntityKnockedOut.RemoveListener(HandleEntityKnockedOut);
            if (_onDialoguePlayed     != null) _onDialoguePlayed.RemoveListener(HandleDialoguePlayed);
            if (_onQuestStarted       != null) _onQuestStarted.RemoveListener(HandleQuestStarted);
            if (_onQuestCompleted     != null) _onQuestCompleted.RemoveListener(HandleQuestCompleted);
            if (_onQuestFailed        != null) _onQuestFailed.RemoveListener(HandleQuestFailed);
            if (_onQuestStepCompleted != null) _onQuestStepCompleted.RemoveListener(HandleQuestStepCompleted);
        }

        // ── Kill handler ──────────────────────────────────────────────────────

        private void HandleEntityKilled(EntityKilled e)
        {
            // Base XP from the entity definition — works for every Entity subclass
            // (MonsterEntity, NPCEntity, …), sourced from PersistentID.Entity. (always fires first)
            // Only with player credit: own kill, Friendly NPC's kill or assist (spec-kill-xp-credit-assist).
            int baseXp = e.playerCredited && e.entity != null ? e.entity.XpOnKill : 0;
            if (baseXp > 0)
                _xpSystem.GiveExperience(baseXp);

            // Bonus rewards from matching PlayerRewardSO (e.g. special boss also gives LP) — paid whoever killed it.
            // The kill itself is counted by the base XP above (only when credited), never by the bonus.
            foreach (var reward in _rewards)
            {
                if (reward != null && reward.MatchesKilledFact(e.fact))
                    ApplyRewards(reward);
            }
        }

        // ── Knockout handler ──────────────────────────────────────────────────

        // Raised once per NPC by WorldStateManager (first player knockout) — not a kill.
        private void HandleEntityKnockedOut(EntityKilled e)
        {
            int xp = e.entity is NPCEntity npc ? npc.XpOnKnockout : 0;
            if (xp > 0)
                _xpSystem.GiveExperience(xp, countAsKill: false);
        }

        // ── Dialogue handler ──────────────────────────────────────────────────

        private void HandleDialoguePlayed(DialogueFact fact)
        {
            foreach (var reward in _rewards)
            {
                if (reward != null && reward.MatchesDialogueFact(fact))
                    ApplyRewards(reward);
            }
        }

        // ── Quest handlers ────────────────────────────────────────────────────

        private void HandleQuestStarted(QuestSO quest)
        {
            foreach (var reward in _rewards)
            {
                if (reward != null && reward.MatchesQuestState(quest, QuestState.IsStarted))
                    ApplyRewards(reward);
            }
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            foreach (var reward in _rewards)
            {
                if (reward != null && reward.MatchesQuestState(quest, QuestState.IsCompleted))
                    ApplyRewards(reward);
            }
        }

        private void HandleQuestFailed(QuestSO quest)
        {
            foreach (var reward in _rewards)
            {
                if (reward != null && reward.MatchesQuestState(quest, QuestState.IsFailed))
                    ApplyRewards(reward);
            }
        }

        private void HandleQuestStepCompleted(QuestStepData data)
        {
            // Announce the step's XP before paying it: the quest progress toast shows it and skips the generic
            // "Experience +N" toasts this pays (spec-quest-progress-toast).
            int xp = 0;
            foreach (var reward in _rewards)
                if (reward != null && reward.MatchesQuestStep(data.quest, data.stepIndex) && reward.XpReward > 0)
                    xp += reward.XpReward;
            if (xp > 0)
                _onQuestStepRewarded?.Raise(new QuestStepRewardData { quest = data.quest, stepIndex = data.stepIndex, xp = xp });

            foreach (var reward in _rewards)
            {
                if (reward != null && reward.MatchesQuestStep(data.quest, data.stepIndex))
                    ApplyRewards(reward);
            }
        }

        // ── Reward applicator ─────────────────────────────────────────────────

        // A reward is never the kill itself (the kill is counted by HandleEntityKilled's base XP), so its XP never
        // increments TotalKills: quest, step, dialogue and kill-bonus rewards alike.
        private void ApplyRewards(PlayerRewardSO reward)
        {
            if (reward.XpReward > 0)
                _xpSystem.GiveExperience(reward.XpReward, countAsKill: false);

            if (reward.LpReward > 0 && _lpSystem != null)
                _lpSystem.GiveLp(reward.LpReward);

            if (reward.GoldReward > 0 && _goldSystem != null)
            {
                _goldSystem.Add(reward.GoldReward);
                _onRewardGoldGained?.Raise(reward.GoldReward);
            }

            if (_inventory != null)
                ApplyItemRewards(reward);

            ApplyFactionActs(reward);

            if (_playerStats != null)
            {
                foreach (var statReward in reward.StatRewards)
                {
                    if (statReward.points > 0)
                        _playerStats.UpgradeStat(statReward.statType, statReward.points);
                }
            }
        }

        // All or nothing (spec-faction-3-authoring-surface): a refused list changes no faction record; the rest still pays.
        private static void ApplyFactionActs(PlayerRewardSO reward)
        {
            if (reward.FactionActs == null || reward.FactionActs.Count == 0) return;
            if (WorldStateManager.Instance == null)
            {
                GameLog.Warn(TAG, $"{reward.name}: faction acts not applied — no WorldStateManager");
                return;
            }
            if (!WorldStateManager.Instance.Factions.TryApply(reward.FactionActs, out string reason))
                GameLog.Warn(TAG, $"{reward.name}: faction acts refused, none applied — {reason}");
        }

        private void ApplyItemRewards(PlayerRewardSO reward)
        {
            foreach (var itemReward in reward.ItemRewards)
            {
                if (itemReward.item == null || itemReward.count <= 0)
                {
                    GameLog.Warn(TAG, $"{reward.name}: item reward with no item or count <= 0 — skipped.");
                    continue;
                }

                int added = 0;
                for (int i = 0; i < itemReward.count; i++)
                    if (_inventory.AddItem(itemReward.item)) added++;

                if (added > 0)
                    _onRewardItemReceived?.Raise(PlayerRewardSO.FormatItemReceived(itemReward.item.itemName, added));
            }
        }
    }
}
