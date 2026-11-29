using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using Game.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Centred quest banner (spec-quest-banner): "QUEST STARTED / COMPLETED / FAILED" + the quest title over an
    /// ornamental divider, one at a time from a queue, each with its own 2D sound cue (via <c>OnSfxRequested</c>).
    /// Lives on <c>UICanvas/Game/QuestBanner</c> (own Canvas, <c>CanvasGroup.ignoreParentGroups</c> so it shows
    /// while the HUD is hidden). Unscaled time: banners play and expire while paused. Rules in <see cref="QuestBannerRules"/>.
    /// </summary>
    public class QuestBannerUI : MonoBehaviour
    {
        private const string TAG = "[UI]";

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_Quest _onQuestStarted;
        [SerializeField] private GameEventSO_Quest _onQuestCompleted;
        [SerializeField] private GameEventSO_Quest _onQuestFailed;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [Tooltip("SaveSystem load start / end: banners are cleared and quest events ignored in between.")]
        [SerializeField] private GameEventSO_Void _onLoadStarted;
        [SerializeField] private GameEventSO_Void _onLoadFinished;

        [Header("Sounds (2D cues, empty = silent)")]
        [SerializeField] private SoundCueSO _startedCue;
        [SerializeField] private SoundCueSO _completedCue;
        [SerializeField] private SoundCueSO _failedCue;

        [Header("UI References")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private RectTransform _divider;
        [SerializeField] private Image _dividerImage;

        [Header("Label / divider colour per kind")]
        [SerializeField] private Color _startedColor = new Color32(0x8C, 0x73, 0x43, 0xFF);   // dull brass
        [SerializeField] private Color _completedColor = new Color32(0xE0, 0xA3, 0x5A, 0xFF); // torch
        [SerializeField] private Color _failedColor = new Color32(0xA8, 0x45, 0x3A, 0xFF);    // dried blood, lifted

        private readonly List<QuestBannerEntry> _queue = new List<QuestBannerEntry>();
        private QuestBannerEntry _showing;
        private bool _hasShowing;
        private float _elapsed;
        private float _gapLeft;
        private bool _loading;
        private readonly HashSet<Object> _warnedUntitled = new HashSet<Object>();

        private void Awake()
        {
            if (_group == null || _label == null || _title == null)
            {
                GameLog.Warn(TAG, "QuestBannerUI: _group, _label or _title not assigned — quest banners disabled");
                enabled = false;
                return;
            }
            if (_dividerImage == null)
                GameLog.Warn(TAG, "QuestBannerUI: _dividerImage not assigned — divider keeps its authored colour");
            if (_onLoadStarted == null || _onLoadFinished == null)
                GameLog.Warn(TAG, "QuestBannerUI: load channels not assigned — banners survive a save load");
            if (_onQuestStarted == null)
                GameLog.Warn(TAG, "QuestBannerUI: _onQuestStarted not assigned — no quest-started banner");
            if (_onQuestCompleted == null)
                GameLog.Warn(TAG, "QuestBannerUI: _onQuestCompleted not assigned — no quest-completed banner");
            if (_onQuestFailed == null)
                GameLog.Warn(TAG, "QuestBannerUI: _onQuestFailed not assigned — no quest-failed banner");
            if (_onSfxRequested == null)
                GameLog.Warn(TAG, "QuestBannerUI: _onSfxRequested not assigned — quest banners are silent");
            if (_divider == null)
                GameLog.Warn(TAG, "QuestBannerUI: _divider not assigned — banner shows without its ornament animation");
            Hide();
        }

        private void OnEnable()
        {
            _onQuestStarted?.AddListener(HandleStarted);
            _onQuestCompleted?.AddListener(HandleCompleted);
            _onQuestFailed?.AddListener(HandleFailed);
            _onLoadStarted?.AddListener(HandleLoadStarted);
            _onLoadFinished?.AddListener(HandleLoadFinished);
        }

        private void OnDisable()
        {
            _onQuestStarted?.RemoveListener(HandleStarted);
            _onQuestCompleted?.RemoveListener(HandleCompleted);
            _onQuestFailed?.RemoveListener(HandleFailed);
            _onLoadStarted?.RemoveListener(HandleLoadStarted);
            _onLoadFinished?.RemoveListener(HandleLoadFinished);
            _loading = false;
            Clear();
        }

        // A load replaces the world: drop the old session's banners, and ignore the quest events a region reload can
        // raise before QuestEventsManager reseeds (they describe a transition the player didn't make).
        private void HandleLoadStarted(bool _)
        {
            _loading = true;
            Clear();
        }

        private void HandleLoadFinished(bool _)
        {
            _loading = false;
            Clear();
        }

        private void Clear()
        {
            _queue.Clear();
            _hasShowing = false;
            _gapLeft = 0f;
            Hide();
        }

        private void HandleStarted(QuestSO quest) => Enqueue(QuestBannerKind.Started, quest);
        private void HandleCompleted(QuestSO quest) => Enqueue(QuestBannerKind.Completed, quest);
        private void HandleFailed(QuestSO quest) => Enqueue(QuestBannerKind.Failed, quest);

        private void Enqueue(QuestBannerKind kind, QuestSO quest)
        {
            if (quest == null || _loading) return;
            QuestBannerRules.TryEnqueue(_queue, new QuestBannerEntry(kind, quest), _hasShowing, _showing);
            // Start at once when idle, so the banner appears the frame the quest event is raised.
            if (!_hasShowing && _gapLeft <= 0f) ShowNext();
        }

        private void Update()
        {
            // Unscaled delta isn't capped by maximumDeltaTime: a hitch (load, alt-tab) would skip the fade-in or the
            // whole banner in one frame.
            float dt = Mathf.Min(Time.unscaledDeltaTime, QuestBannerRules.MaxFrameSeconds);
            if (_hasShowing)
            {
                _elapsed += dt;
                QuestBannerFrame frame = QuestBannerRules.Evaluate(_elapsed);
                Apply(frame);
                if (!frame.Done) return;
                _hasShowing = false;
                _gapLeft = QuestBannerRules.GapSeconds;
                Hide();
                return;
            }

            if (_gapLeft > 0f)
            {
                _gapLeft -= dt;
                if (_gapLeft > 0f) return;
            }
            if (_queue.Count > 0) ShowNext();
        }

        private void ShowNext()
        {
            // Skip entries whose quest asset was destroyed while queued.
            while (_queue.Count > 0 && _queue[0].Quest == null) _queue.RemoveAt(0);
            if (_queue.Count == 0) return;
            _showing = _queue[0];
            _queue.RemoveAt(0);
            _hasShowing = true;
            _elapsed = 0f;

            var quest = (QuestSO)_showing.Quest;
            string title = QuestBannerRules.DisplayTitle(quest.title, quest.questId);
            if (title.Length == 0 && _warnedUntitled.Add(quest))
                GameLog.Warn(TAG, $"QuestBannerUI: quest '{quest.name}' has no title or id — banner shows the label only");

            Color tint = ColorFor(_showing.Kind);
            _label.text = QuestBannerRules.Label(_showing.Kind);
            _label.color = tint;
            _title.text = title;
            _title.gameObject.SetActive(title.Length > 0);
            if (_dividerImage != null) _dividerImage.color = tint;

            Apply(QuestBannerRules.Evaluate(0f));
            _onSfxRequested?.Play(CueFor(_showing.Kind), Vector3.zero);
        }

        private void Apply(in QuestBannerFrame frame)
        {
            _group.alpha = frame.Alpha;
            _title.rectTransform.localScale = new Vector3(frame.TitleScale, frame.TitleScale, 1f);
            if (_divider != null) _divider.localScale = new Vector3(frame.DividerWidth, 1f, 1f);
        }

        private void Hide()
        {
            if (_group != null) _group.alpha = 0f;
        }

        private Color ColorFor(QuestBannerKind kind) =>
            kind == QuestBannerKind.Completed ? _completedColor
            : kind == QuestBannerKind.Failed ? _failedColor
            : _startedColor;

        private SoundCueSO CueFor(QuestBannerKind kind) =>
            kind == QuestBannerKind.Completed ? _completedCue
            : kind == QuestBannerKind.Failed ? _failedCue
            : _startedCue;
    }
}
