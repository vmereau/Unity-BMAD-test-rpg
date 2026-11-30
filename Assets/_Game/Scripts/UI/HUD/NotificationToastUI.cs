using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Quest;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// HUD toast/notification controller. Subscribes to gameplay event channels, formats a short
    /// message per event, and shows a vertical stack of fading toasts (FIFO, capped at _maxVisible).
    /// Lives on the UICanvas Game/HUD layer alongside HealthBarUI / StaminaBarUI.
    /// Each toast fades in, holds for _holdSeconds, then fades out and is destroyed.
    /// A message identical to the newest visible toast restarts that toast's hold instead of stacking a new one.
    /// </summary>
    public class NotificationToastUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_Int _onXPGained;
        [SerializeField] private GameEventSO_Int _onLevelUp;
        [SerializeField] private GameEventSO_String _onLockUnlocked;
        [SerializeField] private GameEventSO_String _onSaveNotification;
        [SerializeField] private GameEventSO_String _onLockpickFailed;
        [SerializeField] private GameEventSO_String _onRecipeLearned;
        [SerializeField] private GameEventSO_String _onMealBonusGained;
        [SerializeField] private GameEventSO_Int _onRewardGoldGained;
        [SerializeField] private GameEventSO_String _onRewardItemReceived;
        [SerializeField] private GameEventSO_String _onSleepRefused;
        [SerializeField] private GameEventSO_String _onCombatNotification;
        [SerializeField] private GameEventSO_String _onCraftingRefused;

        [Header("Quest progress (spec-quest-progress-toast)")]
        [SerializeField] private GameEventSO_QuestProgress _onQuestProgressed;
        [SerializeField] private GameEventSO_QuestStepReward _onQuestStepRewarded;
        [Tooltip("Quest progress events between these two are ignored (a region reload can set facts before the reseed).")]
        [SerializeField] private GameEventSO_Void _onLoadStarted;
        [SerializeField] private GameEventSO_Void _onLoadFinished;
        [Tooltip("Entry prefab with a QuestProgressToastUI (quest title, reason, XP line).")]
        [SerializeField] private QuestProgressToastUI _questToastPrefab;
        [Tooltip("Two-line toasts (title + body) in the quest progress look, e.g. pickpocket results. Uses _questToastPrefab.")]
        [SerializeField] private GameEventSO_TitledToast _onTitledToast;

        [Header("UI References")]
        [SerializeField] private RectTransform _container;
        [SerializeField] private GameObject _toastEntryPrefab;

        [Header("Behaviour")]
        [SerializeField] private int _maxVisible = 5;
        [SerializeField] private float _holdSeconds = 3f;
        [SerializeField] private float _fadeInSeconds = 0.15f;
        [SerializeField] private float _fadeOutSeconds = 0.3f;

        private readonly List<ActiveToast> _active = new List<ActiveToast>();

        private bool _loading;
        // XP shown on a quest toast this frame: the matching generic "Experience +N" toasts are skipped.
        private int _xpShownBudget;
        private int _xpShownFrame = -1;

        private class ActiveToast
        {
            public GameObject Go;
            public Coroutine Routine;
            public string Message;
            public CanvasGroup Group;
            public QuestProgressToastUI Quest; // quest progress entries only
            public QuestSO QuestSO;
            public int StepIndex = -1;
            public bool StepDone; // shows the step completed — the only state the step XP attaches to
        }

        private void Awake()
        {
            // The controller lives on the container by convention — default to our own
            // RectTransform when left unassigned so toasts parent under this object.
            if (_container == null)
                _container = transform as RectTransform;
            if (_container == null)
            {
                GameLog.Error(TAG, "NotificationToastUI: _container not assigned and this GameObject has no RectTransform");
                enabled = false;
                return;
            }
            if (_toastEntryPrefab == null)
            {
                GameLog.Error(TAG, "NotificationToastUI: _toastEntryPrefab not assigned");
                enabled = false;
                return;
            }
            if (_onXPGained == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onXPGained not assigned — XP toasts disabled");
            if (_onLevelUp == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onLevelUp not assigned — level-up toasts disabled");
            if (_onLockUnlocked == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onLockUnlocked not assigned — unlock toasts disabled");
            if (_onSaveNotification == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onSaveNotification not assigned — save / load toasts disabled");
            if (_onLockpickFailed == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onLockpickFailed not assigned — lockpick failure toasts disabled");
            if (_onRecipeLearned == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onRecipeLearned not assigned — recipe toasts disabled");
            if (_onMealBonusGained == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onMealBonusGained not assigned — first-meal bonus toasts disabled");
            if (_onRewardGoldGained == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onRewardGoldGained not assigned — reward gold toasts disabled");
            if (_onRewardItemReceived == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onRewardItemReceived not assigned — reward item toasts disabled");
            if (_onSleepRefused == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onSleepRefused not assigned — sleep refusal toasts disabled");
            if (_onCombatNotification == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onCombatNotification not assigned — combat toasts (out of arrows) disabled");
            if (_onCraftingRefused == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onCraftingRefused not assigned — station refusal toasts (missing skill) disabled");
            if (_onQuestProgressed == null || _questToastPrefab == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onQuestProgressed or _questToastPrefab not assigned — quest progress toasts disabled");
            if (_onQuestStepRewarded == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onQuestStepRewarded not assigned — step XP shows as a generic XP toast");
            if (_onLoadStarted == null || _onLoadFinished == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onLoadStarted / _onLoadFinished not assigned — quest toasts may show on load");

            // Clamp so the FIFO eviction loop can never index an empty list (a stack of 0 is nonsensical).
            if (_maxVisible < 1) _maxVisible = 1;
        }

        private void OnEnable()
        {
            _onXPGained?.AddListener(HandleXPGained);
            _onLevelUp?.AddListener(HandleLevelUp);
            _onLockUnlocked?.AddListener(HandleUnlocked);
            _onSaveNotification?.AddListener(Show);
            _onLockpickFailed?.AddListener(Show);
            _onRecipeLearned?.AddListener(HandleRecipeLearned);
            _onMealBonusGained?.AddListener(HandleMealBonusGained);
            _onRewardGoldGained?.AddListener(HandleRewardGoldGained);
            _onRewardItemReceived?.AddListener(Show);
            _onSleepRefused?.AddListener(Show);
            _onCombatNotification?.AddListener(Show);
            _onCraftingRefused?.AddListener(Show);
            _onQuestProgressed?.AddListener(HandleQuestProgressed);
            _onTitledToast?.AddListener(HandleTitledToast);
            _onQuestStepRewarded?.AddListener(HandleQuestStepRewarded);
            _onLoadStarted?.AddListener(HandleLoadStarted);
            _onLoadFinished?.AddListener(HandleLoadFinished);
        }

        private void OnDisable()
        {
            _onXPGained?.RemoveListener(HandleXPGained);
            _onLevelUp?.RemoveListener(HandleLevelUp);
            _onLockUnlocked?.RemoveListener(HandleUnlocked);
            _onSaveNotification?.RemoveListener(Show);
            _onLockpickFailed?.RemoveListener(Show);
            _onRecipeLearned?.RemoveListener(HandleRecipeLearned);
            _onMealBonusGained?.RemoveListener(HandleMealBonusGained);
            _onRewardGoldGained?.RemoveListener(HandleRewardGoldGained);
            _onRewardItemReceived?.RemoveListener(Show);
            _onSleepRefused?.RemoveListener(Show);
            _onCombatNotification?.RemoveListener(Show);
            _onCraftingRefused?.RemoveListener(Show);
            _onQuestProgressed?.RemoveListener(HandleQuestProgressed);
            _onTitledToast?.RemoveListener(HandleTitledToast);
            _onQuestStepRewarded?.RemoveListener(HandleQuestStepRewarded);
            _onLoadStarted?.RemoveListener(HandleLoadStarted);
            _onLoadFinished?.RemoveListener(HandleLoadFinished);
            _loading = false;
            _xpShownBudget = 0;

            // Disabling kills the coroutines — drop their toasts too, or they'd stay frozen on screen (and a matching
            // message would revive one through the dedup).
            foreach (var toast in _active)
                if (toast.Go != null) Destroy(toast.Go);
            _active.Clear();
        }

        private void HandleXPGained(int amount)
        {
            // Step XP already shown on its quest toast (same frame) — no generic toast for it.
            if (_xpShownFrame == Time.frameCount && QuestProgressRules.TryConsumeXp(ref _xpShownBudget, amount)) return;
            Show($"Experience +{amount}");
        }

        private void HandleLoadStarted(bool _)
        {
            _loading = true;
            // Progress toasts from before the load describe the old game: drop them (like QuestBannerUI).
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var toast = _active[i];
                if (toast.Quest == null) continue;
                if (toast.Routine != null) StopCoroutine(toast.Routine);
                if (toast.Go != null) Destroy(toast.Go);
                _active.RemoveAt(i);
            }
        }

        private void HandleLoadFinished(bool _) => _loading = false;

        private void HandleQuestProgressed(QuestProgressData data)
        {
            if (_loading || _questToastPrefab == null || !gameObject.activeInHierarchy) return;
            QuestSO quest = data.quest;
            if (quest == null || quest.steps == null || data.stepIndex < 0 || data.stepIndex >= quest.steps.Count) return;

            var step = quest.steps[data.stepIndex];
            string header = QuestProgressRules.Header(quest.title, quest.questId);
            string reason = QuestProgressRules.Reason(step.progressLabel, step.title, data.stepIndex,
                                                      data.done, data.total, data.stepCompleted);

            // Same quest step still on screen (e.g. 1/4 → 2/4): update it in place and restart its hold.
            ActiveToast existing = FindQuestToast(quest, data.stepIndex);
            if (existing != null)
            {
                existing.Quest.SetTexts(header, reason);
                if (!data.stepCompleted) existing.Quest.SetXp(string.Empty);
                existing.StepDone = data.stepCompleted;
                existing.Message = header + "\n" + reason;
                Restart(existing);
                return;
            }

            var toast = Spawn(_questToastPrefab.gameObject, header + "\n" + reason);
            toast.Quest = toast.Go.GetComponent<QuestProgressToastUI>();
            toast.QuestSO = quest;
            toast.StepIndex = data.stepIndex;
            toast.StepDone = data.stepCompleted;
            toast.Quest.SetTexts(header, reason);
            toast.Quest.SetXp(string.Empty);
        }

        private void HandleQuestStepRewarded(QuestStepRewardData data)
        {
            if (_loading || data.xp <= 0) return;
            ActiveToast toast = FindQuestToast(data.quest, data.stepIndex);
            // Only a "done" entry takes the XP: an older "k/n" entry still on screen when the step completes with the
            // quest (no done entry is raised then) must not — the generic XP toast stays, as for any quest ending.
            if (toast == null || !toast.StepDone) return;
            toast.Quest.SetXp(QuestProgressRules.FormatXp(data.xp));
            Restart(toast);
            if (_xpShownFrame != Time.frameCount) _xpShownBudget = 0;
            _xpShownFrame = Time.frameCount;
            _xpShownBudget += data.xp;
        }

        // Title + body in the quest progress entry (XP line hidden); not a quest entry (Quest stays null). Same dedup as
        // plain toasts: equal to the newest visible entry → restart its hold.
        private void HandleTitledToast(TitledToast data)
        {
            if (_questToastPrefab == null || !gameObject.activeInHierarchy) return;
            if (_questToastPrefab.GetComponent<QuestProgressToastUI>() == null) return; // never spawn a textless entry
            string message = data.title + "\n" + data.body;
            if (_active.Count > 0)
            {
                ActiveToast newest = _active[_active.Count - 1];
                if (newest.Go != null && newest.Message == message)
                {
                    Restart(newest);
                    return;
                }
            }
            var toast = Spawn(_questToastPrefab.gameObject, message);
            var entry = toast.Go.GetComponent<QuestProgressToastUI>();
            if (entry == null) return;
            entry.SetTexts(data.title, data.body);
            entry.SetXp(string.Empty);
        }

        private ActiveToast FindQuestToast(QuestSO quest, int stepIndex)
        {
            if (quest == null) return null;
            foreach (var toast in _active)
                if (toast.Go != null && toast.Quest != null && toast.QuestSO == quest && toast.StepIndex == stepIndex)
                    return toast;
            return null;
        }

        private void HandleLevelUp(int _) => Show("Level up!");

        private void HandleUnlocked(string noun) => Show($"{noun} unlocked!");

        private void HandleRecipeLearned(string dishName) => Show($"Recipe learned: {dishName}");

        private void HandleMealBonusGained(string bonusText) => Show(FormatMealBonus(bonusText));

        private void HandleRewardGoldGained(int amount) => Show(FormatGold(amount));

        /// <summary>Toast text for reward gold, e.g. "Gold +100".</summary>
        public static string FormatGold(int amount) => $"Gold +{amount}";

        /// <summary>Toast text for a first-meal bonus, e.g. "Permanent bonus: +5 Max HP".</summary>
        public static string FormatMealBonus(string bonusText) => $"Permanent bonus: {bonusText}";

        private void Show(string message)
        {
            // Coroutines silently stop while inactive — don't queue toasts we can't animate.
            if (!gameObject.activeInHierarchy) return;

            // Dedup: same text as the newest visible toast → keep it on screen and restart its hold.
            if (_active.Count > 0)
            {
                ActiveToast newest = _active[_active.Count - 1];
                if (newest.Go != null && newest.Message == message)
                {
                    Restart(newest);
                    return;
                }
            }

            var toast = Spawn(_toastEntryPrefab, message);
            var label = toast.Go.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = message;
        }

        private void Restart(ActiveToast toast)
        {
            if (toast.Routine != null) StopCoroutine(toast.Routine);
            if (toast.Group != null) toast.Group.alpha = 1f;
            toast.Routine = StartCoroutine(RunToast(toast, toast.Group, skipFadeIn: true));
        }

        // Instantiates an entry (after FIFO eviction) and starts its fade; the caller fills its texts.
        private ActiveToast Spawn(GameObject prefab, string message)
        {
            // FIFO eviction: drop the oldest toast immediately when at capacity.
            while (_active.Count >= _maxVisible)
            {
                ActiveToast oldest = _active[0];
                _active.RemoveAt(0);
                if (oldest.Routine != null) StopCoroutine(oldest.Routine);
                if (oldest.Go != null) Destroy(oldest.Go);
            }

            GameObject go = Instantiate(prefab, _container, false);

            var canvasGroup = go.GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = 0f;

            var toast = new ActiveToast { Go = go, Message = message, Group = canvasGroup };
            _active.Add(toast);
            toast.Routine = StartCoroutine(RunToast(toast, canvasGroup, skipFadeIn: false));
            return toast;
        }

        private IEnumerator RunToast(ActiveToast toast, CanvasGroup canvasGroup, bool skipFadeIn)
        {
            // Fade in
            if (!skipFadeIn && canvasGroup != null && _fadeInSeconds > 0f)
            {
                float t = 0f;
                while (t < _fadeInSeconds)
                {
                    t += Time.unscaledDeltaTime;
                    canvasGroup.alpha = Mathf.Clamp01(t / _fadeInSeconds);
                    yield return null;
                }
            }
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            // Hold — unscaled timer (not a shared WaitForSecondsRealtime: its deadline would be shared by every
            // toast and survive a dedup restart), so toasts still expire while paused (timeScale = 0).
            float held = 0f;
            while (held < _holdSeconds)
            {
                held += Time.unscaledDeltaTime;
                yield return null;
            }

            // Fade out
            if (canvasGroup != null && _fadeOutSeconds > 0f)
            {
                float t = 0f;
                while (t < _fadeOutSeconds)
                {
                    t += Time.unscaledDeltaTime;
                    canvasGroup.alpha = Mathf.Clamp01(1f - t / _fadeOutSeconds);
                    yield return null;
                }
            }

            _active.Remove(toast);
            if (toast.Go != null) Destroy(toast.Go);
        }
    }
}
