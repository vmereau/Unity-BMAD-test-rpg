using System.Collections.Generic;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Audio
{
    /// <summary>
    /// Every line NPCs say out loud goes through here (GO <c>AudioManager</c> in Core.unity, spec-npc-voice-system). Takes
    /// <see cref="SpeechRequest"/>s, picks the line, finds the clip of that line in the speaker's own voice, plays it in 3D
    /// on the speaker as it moves and raises the subtitle at the same moment. No usable clip = subtitle only, one warning
    /// per line and voice. Ambient barks raised together are a group (<see cref="SpeechBurst"/>): nearest first, spaced,
    /// limited, no line twice. Story and dialogue-window lines are outside the group.
    /// </summary>
    public class NpcVoicePlayer : MonoBehaviour
    {
        private const string TAG = "[NpcVoice]";

        [SerializeField] private NpcVoiceConfigSO _config;
        [SerializeField] private AudioMixerGroup _voiceGroup;
        [SerializeField, Range(1, 32)] private int _poolSize = 8;

        [Header("Event Channels")]
        [SerializeField] private GameEventSO_SpeechRequest _onSpeechRequested;
        [SerializeField] private GameEventSO_SpeechCut _onSpeechCut;
        [Tooltip("Subtitles (SpeechBubbleUI). Only this component raises it.")]
        [SerializeField] private GameEventSO_SpeechBubbleRequest _onSpeechBubbleRequested;

        /// <summary>A line being said. Kept until its subtitle time ends, with or without a clip.</summary>
        private class Speech
        {
            public Transform Speaker;
            public AudioSource Source; // null = no clip, or voice cut
            public float StartedAt;
            public float Until;
            public int Priority;
            public bool Dialogue;
            public bool Story; // ambient barks never replace it
        }

        private struct Waiting
        {
            public SpeechRequest Request;
            public SpokenLine Line;
            public float StartAt;
        }

        private readonly List<Speech> _speeches = new();
        private readonly Stack<AudioSource> _freeSources = new();
        private readonly List<SpeechRequest> _incoming = new(); // ambient barks of this frame
        private readonly List<Waiting> _waiting = new();
        private readonly SpeechBurst _burst = new();
        private readonly Dictionary<(NPCEntity, BarkSetSO), int> _lastIndexes = new();
        private readonly HashSet<(NpcVoiceSO, ScriptableObject, int)> _warnedLines = new();
        private readonly HashSet<NPCEntity> _warnedNoVoice = new();
        private System.Comparison<SpeechRequest> _nearestFirst; // most important first, then nearest
        private AudioListener _listener;
        private Vector3 _listenerPosition;
        private bool _inDialogue;
        private bool _paused;

        private void Awake()
        {
            if (_config == null)
            {
                GameLog.Error(TAG, "NpcVoiceConfigSO not assigned — NPC lines are neither heard nor shown");
                enabled = false;
                return;
            }
            if (_voiceGroup == null) GameLog.Warn(TAG, "No Voice mixer group — voices bypass the Voices volume");
            _nearestFirst = (a, b) => a.priority != b.priority
                ? b.priority.CompareTo(a.priority)
                : DistanceSqr(a).CompareTo(DistanceSqr(b));
            for (int i = 0; i < _poolSize; i++)
            {
                var go = new GameObject($"Voice_{i:00}");
                go.transform.SetParent(transform, false);
                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.dopplerLevel = 0f;
                source.outputAudioMixerGroup = _voiceGroup;
                _freeSources.Push(source);
            }
        }

        private void OnEnable()
        {
            if (_onSpeechRequested == null || _onSpeechBubbleRequested == null)
            {
                GameLog.Error(TAG, "OnSpeechRequested or OnSpeechBubbleRequested not assigned — NPC lines are lost");
                return;
            }
            _onSpeechRequested.AddListener(HandleSpeechRequested);
            if (_onSpeechCut != null) _onSpeechCut.AddListener(HandleSpeechCut);
            else GameLog.Warn(TAG, "OnSpeechCut not assigned — hits and dialogues don't stop voices");
        }

        private void OnDisable()
        {
            if (_onSpeechRequested != null) _onSpeechRequested.RemoveListener(HandleSpeechRequested);
            if (_onSpeechCut != null) _onSpeechCut.RemoveListener(HandleSpeechCut);
            for (int i = _speeches.Count - 1; i >= 0; i--) End(i);
            _incoming.Clear();
            _waiting.Clear();
            _burst.Reset();
            _inDialogue = false;
        }

        // ── Requests ────────────────────────────────────────────────────────────

        private void HandleSpeechRequested(SpeechRequest request)
        {
            if (request.speaker == null)
            {
                GameLog.Warn(TAG, "Speech request without a speaker — ignored");
                return;
            }
            if (request.dialogue)
            {
                EndDialogueLine();
                Speak(request, request.line);
                return;
            }
            if (request.story)
            {
                SayStoryLine(request);
                return;
            }
            // Ambient barks wait for the end of the frame: every NPC reacting to the same event is then known.
            if (!_inDialogue) _incoming.Add(request);
        }

        private void HandleSpeechCut(SpeechCut cut)
        {
            switch (cut.kind)
            {
                case SpeechCutKind.Voice:
                    foreach (Speech speech in _speeches)
                        if (cut.Concerns(speech.Speaker)) ReleaseSource(speech);
                    break;

                case SpeechCutKind.Everything:
                    for (int i = _speeches.Count - 1; i >= 0; i--)
                        if (cut.Concerns(_speeches[i].Speaker)) End(i);
                    _waiting.RemoveAll(w => cut.Concerns(w.Request.speaker));
                    _incoming.RemoveAll(r => cut.Concerns(r.speaker));
                    break;

                case SpeechCutKind.DialogueOpened:
                    _inDialogue = true;
                    for (int i = _speeches.Count - 1; i >= 0; i--)
                        if (_speeches[i].Story) ReleaseSource(_speeches[i]); // its subtitle stays
                        else End(i);
                    _incoming.Clear();
                    _waiting.Clear();
                    _burst.Reset();
                    break;

                case SpeechCutKind.DialogueLine:
                    EndDialogueLine();
                    break;

                case SpeechCutKind.DialogueClosed:
                    _inDialogue = false;
                    EndDialogueLine();
                    break;
            }
        }

        private void LateUpdate()
        {
            SetPaused(Time.timeScale <= 0f);
            if (_paused) return;

            float now = Time.time;
            for (int i = _speeches.Count - 1; i >= 0; i--)
            {
                Speech speech = _speeches[i];
                if (now >= speech.Until || !IsPresent(speech.Speaker)) End(i);
                else if (speech.Source != null) speech.Source.transform.position = speech.Speaker.position;
            }

            if (_incoming.Count > 0)
            {
                ResolveListener();
                if (_incoming.Count > 1) _incoming.Sort(_nearestFirst);
                foreach (SpeechRequest request in _incoming) TakeAmbient(request, now);
                _incoming.Clear();
            }

            for (int i = 0; i < _waiting.Count; i++)
            {
                Waiting waiting = _waiting[i];
                if (now < waiting.StartAt) continue;
                _waiting.RemoveAt(i--);
                if (IsPresent(waiting.Request.speaker)) Speak(waiting.Request, waiting.Line);
            }
        }

        // One ambient bark: now, later in the group, or never.
        private void TakeAmbient(in SpeechRequest request, float now)
        {
            if (!IsPresent(request.speaker)) return;
            if (DistanceSqr(request) > _config.groupRange * _config.groupRange) return; // too far to be heard or read
            Speech current = SpeechOf(request.speaker);
            if (current != null && (current.Story || !SpeechBurst.ShouldReplace(true, current.Priority, request.priority))) return;

            _burst.Refresh(now, _config.groupWindow);
            if (_burst.IsEscalation(request.priority))
            {
                _waiting.Clear(); // lines of the less important group
                _burst.Reset();
            }

            int waitingIndex = IndexOfWaiting(request.speaker);
            if (waitingIndex >= 0)
            {
                // It already has a place: the new line takes it, at the same time.
                Waiting waiting = _waiting[waitingIndex];
                if (!SpeechBurst.ShouldReplace(true, waiting.Request.priority, request.priority)) return;
                _burst.Release(waiting.Line);
                if (!TryPickUnused(request, out SpokenLine next))
                {
                    _burst.MarkUsed(waiting.Line);
                    return;
                }
                waiting.Request = request;
                waiting.Line = next;
                _waiting[waitingIndex] = waiting;
                return;
            }

            // An NPC already talking takes a place like the others: its old line runs until the new one starts.
            if (!_burst.HasRoom(_config.maxSpeakers) || !TryPickUnused(request, out SpokenLine line)) return;
            float start = _burst.Join(now, Random.Range(_config.gapMin, _config.gapMax), request.priority);
            if (start <= now) Speak(request, line);
            else _waiting.Add(new Waiting { Request = request, Line = line, StartAt = start });
        }

        // Story lines: at once, outside the group, over anything ambient this NPC says or was about to say.
        private void SayStoryLine(in SpeechRequest request)
        {
            Transform speaker = request.speaker;
            Speech current = SpeechOf(speaker);
            if (current != null && current.Story && !SpeechBurst.ShouldReplace(true, current.Priority, request.priority)) return;
            _waiting.RemoveAll(w => w.Request.speaker == speaker);
            _incoming.RemoveAll(r => r.speaker == speaker);

            SpokenLine line = request.line;
            if (request.barks != null)
            {
                var key = (request.npc, request.barks);
                int last = _lastIndexes.TryGetValue(key, out int stored) ? stored : -1;
                line = request.barks.GetRandomLine(ref last);
                _lastIndexes[key] = last;
            }
            Speak(request, line);
        }

        // False when every line of the set was already said in this group: the NPC then stays silent.
        private bool TryPickUnused(in SpeechRequest request, out SpokenLine line)
        {
            line = request.line;
            if (request.barks != null)
            {
                var key = (request.npc, request.barks);
                int index = _burst.PickUnused(request.barks, _lastIndexes.TryGetValue(key, out int last) ? last : -1, Random.value);
                if (index < 0) return false;
                _lastIndexes[key] = index;
                line = request.barks.GetLine(index);
            }
            else if (_burst.IsUsed(line)) return false;
            _burst.MarkUsed(line);
            return line.HasText;
        }

        // ── Speaking ────────────────────────────────────────────────────────────

        private void Speak(in SpeechRequest request, in SpokenLine line)
        {
            if (!line.HasText) return;
            if (!request.dialogue) EndSpeechOf(request.speaker); // a replacing line cuts the previous one

            VoiceClip take = FindTake(request.npc, line);
            AudioClip clip = take?.clip;
            float duration = request.duration > 0f ? request.duration : _config.defaultDuration;
            if (clip != null) duration = Mathf.Max(duration, clip.length);

            var speech = new Speech
            {
                Speaker = request.speaker,
                StartedAt = Time.time,
                Until = Time.time + duration,
                Priority = request.priority,
                Dialogue = request.dialogue,
                Story = request.story,
            };
            // A story line raised behind an open dialogue keeps its (hidden) subtitle but doesn't talk over it.
            if (clip != null && (request.dialogue || !_inDialogue)) Play(speech, take, _config.For(line.Delivery));
            _speeches.Add(speech);

            if (request.dialogue) return; // the window shows the text
            _onSpeechBubbleRequested.Raise(new SpeechBubbleRequest
            {
                speaker = request.speaker,
                text = line.Text,
                duration = duration,
                anchorHeight = request.anchorHeight,
                story = request.story,
            });
        }

        private VoiceClip FindTake(NPCEntity npc, in SpokenLine line)
        {
            if (!line.IsVoiced) return null;
            NpcVoiceSO voice = npc != null ? npc.Voice : null;
            if (voice == null)
            {
                if (npc != null && _warnedNoVoice.Add(npc)) GameLog.Warn(TAG, $"'{npc.name}' has no voice — subtitles only");
                return null;
            }
            VoiceClipStatus status = voice.FindTake(line, out VoiceClip take);
            if (status != VoiceClipStatus.Found && _warnedLines.Add((voice, line.Source, line.Id)))
            {
                string reason = status == VoiceClipStatus.Outdated ? "clip outdated, its words changed" : "no clip";
                GameLog.Warn(TAG, $"{voice.name}: {reason} for {line.Source.name} #{line.Id} \"{line.Text}\" — subtitle only");
            }
            return take;
        }

        private void Play(Speech speech, VoiceClip take, DeliveryProfile profile)
        {
            if (_freeSources.Count == 0) ReleaseOldestSource();
            if (_freeSources.Count == 0) return;
            AudioSource source = _freeSources.Pop();
            source.transform.position = speech.Speaker.position;
            source.clip = take.clip;
            source.volume = profile.volume;
            source.minDistance = profile.minDistance;
            source.maxDistance = Mathf.Max(profile.minDistance + 0.1f, profile.maxDistance);
            source.Play();
            if (_paused) source.Pause();
            speech.Source = source;
            SpeechPlayback.Begin(speech.Speaker, source, take.mouth);
        }

        private void ReleaseOldestSource()
        {
            Speech oldest = null;
            foreach (Speech speech in _speeches)
                if (speech.Source != null && (oldest == null || speech.StartedAt < oldest.StartedAt)) oldest = speech;
            if (oldest != null) ReleaseSource(oldest);
        }

        private void ReleaseSource(Speech speech)
        {
            if (speech.Source == null) return;
            SpeechPlayback.End(speech.Source);
            speech.Source.Stop();
            speech.Source.clip = null;
            _freeSources.Push(speech.Source);
            speech.Source = null;
        }

        private void End(int index)
        {
            ReleaseSource(_speeches[index]);
            _speeches.RemoveAt(index);
        }

        private void EndDialogueLine()
        {
            for (int i = _speeches.Count - 1; i >= 0; i--)
                if (_speeches[i].Dialogue) End(i);
        }

        private void EndSpeechOf(Transform speaker)
        {
            for (int i = _speeches.Count - 1; i >= 0; i--)
                if (!_speeches[i].Dialogue && _speeches[i].Speaker == speaker) End(i);
        }

        // ── Helpers ─────────────────────────────────────────────────────────────

        private void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            foreach (Speech speech in _speeches)
            {
                if (speech.Source == null) continue;
                if (paused) speech.Source.Pause();
                else speech.Source.UnPause();
            }
        }

        private Speech SpeechOf(Transform speaker)
        {
            foreach (Speech speech in _speeches)
                if (!speech.Dialogue && speech.Speaker == speaker) return speech;
            return null;
        }

        private int IndexOfWaiting(Transform speaker)
        {
            for (int i = 0; i < _waiting.Count; i++)
                if (_waiting[i].Request.speaker == speaker) return i;
            return -1;
        }

        private static bool IsPresent(Transform speaker) => speaker != null && speaker.gameObject.activeInHierarchy;

        private float DistanceSqr(SpeechRequest request) =>
            request.speaker != null ? (request.speaker.position - _listenerPosition).sqrMagnitude : float.MaxValue;

        private void ResolveListener()
        {
            if (_listener == null || !_listener.isActiveAndEnabled)
                _listener = FindAnyObjectByType<AudioListener>(); // re-resolved only when lost (scene / player reload)
            if (_listener != null) _listenerPosition = _listener.transform.position;
        }
    }
}
