using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Quest;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// HUD toast controller (grouped cards, spec-hud-slate-and-bone pick 10B). Subscribes to gameplay event channels and
    /// shows a stack of fading cards on the right edge (FIFO, capped at _maxVisible). Each card has a small heading and
    /// one or more lines: events of one <see cref="ToastKind"/> join the visible card of that kind, a quest step has its
    /// own card (updated in place), a titled toast joins the card with its title. Joining restarts the card's hold; a line
    /// equal to the card's newest line only restarts it. Each card fades in, holds _holdSeconds, fades out, is destroyed.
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
        [Tooltip("A hub tab refused to open (OnTabRefused, UIScreenManager): \"I have no map.\"")]
        [SerializeField] private GameEventSO_String _onTabRefused;
        [Tooltip("A trade refused (OnTradeRefused, NPCTradeUI): \"The trader can't pay for them.\", \"You don't have enough gold.\"")]
        [SerializeField] private GameEventSO_String _onTradeRefused;

        [Header("Quest progress (spec-quest-progress-toast)")]
        [SerializeField] private GameEventSO_QuestProgress _onQuestProgressed;
        [SerializeField] private GameEventSO_QuestStepReward _onQuestStepRewarded;
        [Tooltip("Quest progress events between these two are ignored (a region reload can set facts before the reseed).")]
        [SerializeField] private GameEventSO_Void _onLoadStarted;
        [SerializeField] private GameEventSO_Void _onLoadFinished;
        [Tooltip("Titled toasts (title + body), e.g. pickpocket results: a card headed by the title.")]
        [SerializeField] private GameEventSO_TitledToast _onTitledToast;

        [Header("UI References")]
        [SerializeField] private RectTransform _container;
        [Tooltip("The one card prefab (QuestProgressToast.prefab): heading, body lines, XP line.")]
        [FormerlySerializedAs("_questToastPrefab")]
        [SerializeField] private QuestProgressToastUI _cardPrefab;

        [Header("Behaviour")]
        [SerializeField] private int _maxVisible = ToastRules.MAX_CARDS;
        [SerializeField] private float _holdSeconds = 3f;
        [SerializeField] private float _fadeInSeconds = 0.15f;
        [SerializeField] private float _fadeOutSeconds = 0.3f;

        private readonly List<ActiveToast> _active = new List<ActiveToast>();

        private bool _loading;
        private bool _trimPending;
        // XP shown on a quest toast this frame: the matching generic Experience card lines are skipped.
        private int _xpShownBudget;
        private int _xpShownFrame = -1;

        private class ActiveToast
        {
            public GameObject Go;
            public Coroutine Routine;
            public string Key; // ToastRules.KindKey / QuestKey / TitledKey
            public CanvasGroup Group;
            public QuestProgressToastUI Card;
            public ToastCardModel Model; // plain and titled cards; null for quest cards (one reason line)
            public QuestSO QuestSO;      // quest progress cards only
            public int StepIndex = -1;
            public bool StepDone; // shows the step completed — the only state the step XP attaches to
            public int Frame;     // frame of the last spawn / restart: the height trim never drops a card of this frame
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
            if (_cardPrefab == null)
            {
                GameLog.Error(TAG, "NotificationToastUI: _cardPrefab not assigned");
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
            if (_onQuestProgressed == null)
                GameLog.Warn(TAG, "NotificationToastUI: _onQuestProgressed not assigned — quest progress toasts disabled");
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
            _onSaveNotification?.AddListener(HandleSaveNotification);
            _onLockpickFailed?.AddListener(HandleRefused);
            _onRecipeLearned?.AddListener(HandleRecipeLearned);
            _onMealBonusGained?.AddListener(HandleMealBonusGained);
            _onRewardGoldGained?.AddListener(HandleRewardGoldGained);
            _onRewardItemReceived?.AddListener(HandleRewardItemReceived);
            _onSleepRefused?.AddListener(HandleRefused);
            _onCombatNotification?.AddListener(HandleRefused);
            _onCraftingRefused?.AddListener(HandleRefused);
            _onTabRefused?.AddListener(HandleRefused);
            _onTradeRefused?.AddListener(HandleRefused);
            _onQuestProgressed?.AddListener(HandleQuestProgressed);
            _onTitledToast?.AddListener(HandleTitledToast);
            _onQuestStepRewarded?.AddListener(HandleQuestStepRewarded);
            _onLoadStarted?.AddListener(HandleLoadStarted);
            _onLoadFinished?.AddListener(HandleLoadFinished);
            UiScaleSettings.TextScaleChanged += HandleScaleChanged;
            UiScaleSettings.HudScaleChanged += HandleScaleChanged;
        }

        // A larger text size or HUD scale can make the stack outgrow its area: trim on the next LateUpdate.
        private void HandleScaleChanged(float scale)
        {
            _trimPending = true;
        }

        private void OnDisable()
        {
            UiScaleSettings.TextScaleChanged -= HandleScaleChanged;
            UiScaleSettings.HudScaleChanged -= HandleScaleChanged;
            _onXPGained?.RemoveListener(HandleXPGained);
            _onLevelUp?.RemoveListener(HandleLevelUp);
            _onLockUnlocked?.RemoveListener(HandleUnlocked);
            _onSaveNotification?.RemoveListener(HandleSaveNotification);
            _onLockpickFailed?.RemoveListener(HandleRefused);
            _onRecipeLearned?.RemoveListener(HandleRecipeLearned);
            _onMealBonusGained?.RemoveListener(HandleMealBonusGained);
            _onRewardGoldGained?.RemoveListener(HandleRewardGoldGained);
            _onRewardItemReceived?.RemoveListener(HandleRewardItemReceived);
            _onSleepRefused?.RemoveListener(HandleRefused);
            _onCombatNotification?.RemoveListener(HandleRefused);
            _onCraftingRefused?.RemoveListener(HandleRefused);
            _onTabRefused?.RemoveListener(HandleRefused);
            _onTradeRefused?.RemoveListener(HandleRefused);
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
            AddToKind(ToastKind.Experience, null, amount);
        }

        private void HandleLoadStarted(bool _)
        {
            _loading = true;
            // Progress toasts from before the load describe the old game: drop them (like QuestBannerUI). Other cards
            // finish their hold but take no new line (no XP summed across a load).
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var toast = _active[i];
                if (toast.QuestSO == null) { toast.Key = null; continue; }
                if (toast.Routine != null) StopCoroutine(toast.Routine);
                if (toast.Go != null) Destroy(toast.Go);
                _active.RemoveAt(i);
            }
        }

        private void HandleLoadFinished(bool _) => _loading = false;

        private void HandleQuestProgressed(QuestProgressData data)
        {
            if (_loading || !gameObject.activeInHierarchy) return;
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
                existing.Card.SetTexts(header, reason);
                if (!data.stepCompleted) existing.Card.SetXp(string.Empty);
                existing.StepDone = data.stepCompleted;
                Restart(existing);
                return;
            }

            var toast = Spawn(ToastRules.QuestKey(string.IsNullOrEmpty(quest.questId) ? quest.name : quest.questId, data.stepIndex));
            toast.QuestSO = quest;
            toast.StepIndex = data.stepIndex;
            toast.StepDone = data.stepCompleted;
            toast.Card.SetTexts(header, reason);
        }

        private void HandleQuestStepRewarded(QuestStepRewardData data)
        {
            if (_loading || data.xp <= 0) return;
            ActiveToast toast = FindQuestToast(data.quest, data.stepIndex);
            // Only a "done" entry takes the XP: an older "k/n" entry still on screen when the step completes with the
            // quest (no done entry is raised then) must not — the generic XP toast stays, as for any quest ending.
            if (toast == null || !toast.StepDone) return;
            toast.Card.SetXp(QuestProgressRules.FormatXp(data.xp));
            Restart(toast);
            if (_xpShownFrame != Time.frameCount) _xpShownBudget = 0;
            _xpShownFrame = Time.frameCount;
            _xpShownBudget += data.xp;
        }

        // A card headed by the toast's title; a later toast with the same title joins it (same line → restart only).
        private void HandleTitledToast(TitledToast data)
        {
            if (!gameObject.activeInHierarchy || string.IsNullOrEmpty(data.body)) return;
            AddLine(ToastRules.TitledKey(data.title), data.title, false, data.body);
        }

        private ActiveToast FindQuestToast(QuestSO quest, int stepIndex)
        {
            if (quest == null) return null;
            foreach (var toast in _active)
                if (toast.Go != null && toast.QuestSO == quest && toast.StepIndex == stepIndex)
                    return toast;
            return null;
        }

        private void HandleLevelUp(int _) => AddToKind(ToastKind.Experience, "Level up!", 0);

        private void HandleUnlocked(string noun) => AddToKind(ToastKind.Unlocked, noun, 0);

        private void HandleSaveNotification(string message) => AddToKind(ToastKind.Game, message, 0);

        private void HandleRefused(string message) => AddToKind(ToastKind.Refused, message, 0);

        private void HandleRecipeLearned(string dishName) => AddToKind(ToastKind.Recipe, dishName, 0);

        private void HandleMealBonusGained(string bonusText) => AddToKind(ToastKind.Bonus, bonusText, 0);

        private void HandleRewardGoldGained(int amount) => AddToKind(ToastKind.Received, FormatGold(amount), 0);

        private void HandleRewardItemReceived(string message) => AddToKind(ToastKind.Received, ToastRules.ItemLine(message), 0);

        /// <summary>Toast line for reward gold, e.g. "Gold +100".</summary>
        public static string FormatGold(int amount) => $"Gold +{amount}";

        // Joins the visible card of this kind (or spawns one): adds the line and / or the experience.
        private void AddToKind(ToastKind kind, string line, int xp)
        {
            // Coroutines silently stop while inactive — don't queue toasts we can't animate.
            if (!gameObject.activeInHierarchy) return;
            if (string.IsNullOrEmpty(line) && xp <= 0) return; // nothing to show: no heading-only card
            ActiveToast toast = AddLine(ToastRules.KindKey(kind), ToastRules.Heading(kind), ToastRules.IsWarning(kind), line);
            if (toast == null || xp <= 0) return;
            toast.Model.AddXp(xp);
            toast.Card.SetTexts(ToastRules.Heading(kind), toast.Model.Body);
        }

        // Finds or spawns the card with this key, adds the line (may be empty) and restarts / starts its hold.
        private ActiveToast AddLine(string key, string heading, bool warning, string line)
        {
            ActiveToast toast = FindByKey(key);
            if (toast == null)
            {
                toast = Spawn(key);
                toast.Card.SetWarning(warning);
            }
            else
            {
                Restart(toast);
            }
            if (toast.Model == null) toast.Model = new ToastCardModel();
            toast.Model.AddLine(line);
            toast.Card.SetTexts(heading, toast.Model.Body);
            return toast;
        }

        private ActiveToast FindByKey(string key)
        {
            foreach (var toast in _active)
                if (toast.Go != null && toast.Key == key) return toast;
            return null;
        }

        private void Restart(ActiveToast toast)
        {
            _trimPending = true;
            toast.Frame = Time.frameCount;
            // A card that takes a new line is the newest for the FIFO cap (it keeps its place in the stack).
            if (_active.Remove(toast)) _active.Add(toast);
            if (toast.Routine != null) StopCoroutine(toast.Routine);
            if (toast.Group != null) toast.Group.alpha = 1f;
            toast.Routine = StartCoroutine(RunToast(toast, toast.Group, skipFadeIn: true));
        }

        // Instantiates a card (after FIFO eviction) and starts its fade; the caller fills its texts.
        private ActiveToast Spawn(string key)
        {
            // FIFO eviction: drop the oldest toast immediately when at capacity.
            while (_active.Count >= _maxVisible)
            {
                ActiveToast oldest = _active[0];
                _active.RemoveAt(0);
                if (oldest.Routine != null) StopCoroutine(oldest.Routine);
                if (oldest.Go != null) Destroy(oldest.Go);
            }

            _trimPending = true;
            QuestProgressToastUI card = Instantiate(_cardPrefab, _container, false);
            card.SetXp(string.Empty);

            var canvasGroup = card.GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = 0f;

            var toast = new ActiveToast { Go = card.gameObject, Key = key, Group = canvasGroup, Card = card, Frame = Time.frameCount };
            _active.Add(toast);
            toast.Routine = StartCoroutine(RunToast(toast, canvasGroup, skipFadeIn: false));
            return toast;
        }

        // Layout follow, not game-state polling: after a card was added or changed, keep the stack inside its area.
        private void LateUpdate()
        {
            if (!_trimPending) return;
            _trimPending = false;
            TrimToHeight();
        }

        /// <summary>
        /// At a large text size or HUD scale the stack can outgrow the area under the clock (the 100 % container height on
        /// screen, spec-ui-scale-text-size-hud-scale): drop the card updated longest ago until it fits. Cards spawned or updated
        /// this frame are kept (a quest card and its XP card arrive together), even if they overflow until the next trim.
        /// </summary>
        private void TrimToHeight()
        {
            if (_container == null) return;
            float scale = _container.localScale.y > 0f ? _container.localScale.y : 1f;
            float maxHeight = _container.rect.height / scale;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_container);
            while (_active.Count > 1 && _active[0].Frame != Time.frameCount
                   && LayoutUtility.GetPreferredHeight(_container) > maxHeight)
            {
                ActiveToast oldest = _active[0];
                _active.RemoveAt(0);
                if (oldest.Routine != null) StopCoroutine(oldest.Routine);
                if (oldest.Go != null)
                {
                    oldest.Go.SetActive(false); // out of the layout now; Destroy is deferred
                    Destroy(oldest.Go);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(_container);
            }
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
