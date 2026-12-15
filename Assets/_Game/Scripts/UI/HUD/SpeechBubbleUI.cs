using System.Collections.Generic;
using Game.Core;
using Game.Player;
using Game.World;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Barks as subtitles (<c>UICanvas/Game/SpeechBubbleLayer</c>, spec-hud-slate-and-bone pick 9C). <c>NpcVoicePlayer</c>
    /// raises a <see cref="SpeechBubbleRequest"/> on <c>OnSpeechBubbleRequested</c> as each line starts; this layer shows a pooled
    /// <see cref="SpeechBubbleEntryUI"/> (speaker's name over the line) in a stack at the bottom centre, newest at the
    /// bottom, and fades it in / holds / fades it out. Nothing is drawn over the speaker, so a bark from behind the camera
    /// is still read. One entry per speaker: a new request replaces it in place (the player already refused lower-priority lines). Hidden beyond
    /// <c>_maxVisibleDistance</c>, during dialogue and while the game is paused; shown over the world screens and the
    /// Inventory tab (its CanvasGroup ignores the hidden HUD). Released when the speaker is destroyed / disabled.
    /// Follows <see cref="SubtitleSettings"/> live (spec-options-screen): size, backing, speaker names, subtitles off,
    /// ambient barks off (story lines stay).
    /// </summary>
    public class SpeechBubbleUI : MonoBehaviour
    {
        private const string TAG = "[SpeechBubble]";

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_SpeechBubbleRequest _onSpeechBubbleRequested;
        [Tooltip("Removes the line of a speaker knocked out or killed, and ambient barks when a dialogue opens (OnSpeechCut).")]
        [SerializeField] private GameEventSO_SpeechCut _onSpeechCut;

        [Header("Pool")]
        [SerializeField] private SpeechBubbleEntryUI _entryPrefab;
        [Tooltip("The bottom-centre stack (VerticalLayoutGroup); entries are its children, newest last.")]
        [SerializeField] private RectTransform _container;
        [SerializeField] private int _prewarmCount = 3;
        [SerializeField] private int _maxBubbles = 3;

        [Header("Timing")]
        [Tooltip("Hold time when a request has duration ≤ 0.")]
        [SerializeField] private float _defaultDuration = 3f;
        [SerializeField] private float _fadeInTime = 0.15f;
        [SerializeField] private float _fadeOutTime = 0.4f;

        [Header("Visibility")]
        [Tooltip("Barks farther than this from the camera (m) are hidden.")]
        [SerializeField] private float _maxVisibleDistance = 25f;
        [Tooltip("Hides the subtitles while the player is in a dialogue (its band takes the bottom centre). Player.prefab override.")]
        [SerializeField] private PlayerStateManager _playerState;

        private class ActiveBubble
        {
            public SpeechBubbleEntryUI Entry;
            public Transform Speaker;
            public float AnchorHeight;
            public float Elapsed;
            public float Duration;
            public bool Story;
        }

        private readonly List<ActiveBubble> _active = new List<ActiveBubble>();
        private readonly Stack<SpeechBubbleEntryUI> _pool = new Stack<SpeechBubbleEntryUI>();
        private readonly Stack<ActiveBubble> _recordPool = new Stack<ActiveBubble>();
        private Camera _camera;

        private void Awake()
        {
            if (_container == null) _container = transform as RectTransform;
            if (_entryPrefab == null || _container == null)
            {
                GameLog.Error(TAG, "SpeechBubbleUI: _entryPrefab or _container not assigned — bubbles disabled");
                enabled = false;
                return;
            }

            _camera = Camera.main;
            if (_camera == null)
            {
                GameLog.Error(TAG, "SpeechBubbleUI: Camera.main not found — bubbles disabled");
                enabled = false;
                return;
            }

            if (_maxBubbles < 1) _maxBubbles = 1;
            for (int i = 0; i < _prewarmCount; i++)
            {
                _pool.Push(CreateEntry());
                _recordPool.Push(new ActiveBubble());
            }

            if (_onSpeechBubbleRequested == null)
                GameLog.Warn(TAG, "SpeechBubbleUI: _onSpeechBubbleRequested not assigned — bubbles will never show");
            if (_playerState == null)
                GameLog.Warn(TAG, "SpeechBubbleUI: _playerState not assigned — subtitles also show during dialogue");
        }

        private void OnEnable()
        {
            if (_onSpeechBubbleRequested != null) _onSpeechBubbleRequested.AddListener(HandleSpeechBubbleRequested);
            if (_onSpeechCut != null) _onSpeechCut.AddListener(HandleSpeechCut);
            SubtitleSettings.Changed += HandleSubtitleSettingsChanged;
            HandleSubtitleSettingsChanged();
        }

        private void OnDisable()
        {
            if (_onSpeechBubbleRequested != null) _onSpeechBubbleRequested.RemoveListener(HandleSpeechBubbleRequested);
            if (_onSpeechCut != null) _onSpeechCut.RemoveListener(HandleSpeechCut);
            SubtitleSettings.Changed -= HandleSubtitleSettingsChanged;
            for (int i = _active.Count - 1; i >= 0; i--) Release(i);
        }

        private void HandleSpeechBubbleRequested(SpeechBubbleRequest request)
        {
            if (request.speaker == null || string.IsNullOrEmpty(request.text))
            {
                GameLog.Warn(TAG, "SpeechBubbleUI: request with a null speaker or empty text — ignored");
                return;
            }

            // A line the settings hide is dropped here, so a hidden bark never replaces a story line on screen.
            if (!SpeechBubbleRules.IsShownBySettings(SubtitleSettings.Enabled, SubtitleSettings.ShowBarks, request.story)) return;

            float duration = SpeechBubbleRules.ResolveDuration(request.duration, _defaultDuration);
            int existing = IndexOf(request.speaker);
            if (existing >= 0)
            {
                ActiveBubble bubble = _active[existing];
                // Restart from the current alpha (computed with the old duration) so the bubble never flashes.
                bubble.Elapsed = SpeechBubbleRules.RestartElapsed(bubble.Elapsed, bubble.Duration, _fadeInTime, _fadeOutTime);
                bubble.Duration = duration;
                bubble.AnchorHeight = request.anchorHeight;
                bubble.Story = request.story;
                bubble.Entry.SetText(ResolveName(request.speaker), request.text);
                return;
            }

            if (_active.Count >= _maxBubbles) Release(IndexOfOldest());

            ActiveBubble record = _recordPool.Count > 0 ? _recordPool.Pop() : new ActiveBubble();
            record.Entry = _pool.Count > 0 ? _pool.Pop() : CreateEntry();
            record.Speaker = request.speaker;
            record.AnchorHeight = request.anchorHeight;
            record.Elapsed = 0f;
            record.Duration = duration;
            record.Story = request.story;
            record.Entry.SetAlpha(0f);
            record.Entry.transform.SetAsLastSibling(); // newest at the bottom of the stack
            record.Entry.SetVisible(true);
            record.Entry.SetText(ResolveName(request.speaker), request.text);
            _active.Add(record);
        }

        private void HandleSpeechCut(SpeechCut cut)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if ((cut.kind == SpeechCutKind.Everything && cut.Concerns(_active[i].Speaker)) ||
                    (cut.kind == SpeechCutKind.DialogueOpened && !_active[i].Story)) Release(i);
        }

        private void LateUpdate()
        {
            float maxDistSqr = _maxVisibleDistance * _maxVisibleDistance;
            Vector3 cameraPos = _camera.transform.position;
            bool paused = Time.timeScale <= 0f;
            bool inDialogue = _playerState != null && _playerState.IsInDialogue;
            bool subtitlesOn = SubtitleSettings.Enabled, showBarks = SubtitleSettings.ShowBarks;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveBubble bubble = _active[i];
                if (bubble.Speaker == null || !bubble.Speaker.gameObject.activeInHierarchy ||
                    SpeechBubbleRules.IsExpired(bubble.Elapsed, bubble.Duration, _fadeInTime, _fadeOutTime))
                {
                    Release(i);
                    continue;
                }
                bubble.Elapsed += Time.deltaTime; // subtitles pause with the game

                Vector3 anchor = bubble.Speaker.position + Vector3.up * bubble.AnchorHeight;
                bool visible = SpeechBubbleRules.IsSubtitleVisible((anchor - cameraPos).sqrMagnitude, maxDistSqr,
                                                                   paused, inDialogue)
                               && SpeechBubbleRules.IsShownBySettings(subtitlesOn, showBarks, bubble.Story);
                // Inactive while hidden, so a far speaker leaves no gap in the stack.
                bubble.Entry.SetVisible(visible);
                if (visible)
                    bubble.Entry.SetAlpha(SpeechBubbleRules.Alpha(bubble.Elapsed, bubble.Duration, _fadeInTime, _fadeOutTime));
            }
        }

        // Request-time only (never per frame): the speaker's focus name, or none (the line shows alone).
        private static string ResolveName(Transform speaker)
        {
            var interactable = speaker != null ? speaker.GetComponentInParent<IInteractable>() : null;
            return interactable != null ? interactable.NameTag : string.Empty;
        }

        private SpeechBubbleEntryUI CreateEntry()
        {
            SpeechBubbleEntryUI entry = Instantiate(_entryPrefab, _container);
            entry.ApplySettings();
            entry.SetAlpha(0f);
            entry.SetVisible(false);
            return entry;
        }

        // Size, backing and speaker names apply to every entry, shown or pooled, at once.
        private void HandleSubtitleSettingsChanged()
        {
            foreach (var bubble in _active)
                if (bubble.Entry != null) bubble.Entry.ApplySettings();
            foreach (var entry in _pool)
                if (entry != null) entry.ApplySettings();
        }

        private int IndexOf(Transform speaker)
        {
            for (int i = 0; i < _active.Count; i++)
                if (_active[i].Speaker == speaker) return i;
            return -1;
        }

        private int IndexOfOldest()
        {
            int oldest = 0;
            for (int i = 1; i < _active.Count; i++)
                if (_active[i].Elapsed > _active[oldest].Elapsed) oldest = i;
            return oldest;
        }

        private void Release(int index)
        {
            ActiveBubble bubble = _active[index];
            _active.RemoveAt(index);
            if (bubble.Entry != null)
            {
                bubble.Entry.SetAlpha(0f);
                bubble.Entry.SetVisible(false);
                _pool.Push(bubble.Entry);
            }
            bubble.Entry = null;
            bubble.Speaker = null;
            _recordPool.Push(bubble);
        }
    }
}
