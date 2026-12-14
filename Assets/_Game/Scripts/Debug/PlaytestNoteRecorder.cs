using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Game.Core;
using Game.Quest;
using Game.UI;
using Game.World;
using TMPro;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.DevTools
{
    /// <summary>
    /// Playtest voice notes (editor + development builds only). F8 (<c>Player.PlaytestNote</c>) starts a note: a screenshot,
    /// a <see cref="PlaytestNoteContext"/> snapshot and a 16 kHz microphone clip; F8 again (or the length cap) stops it and
    /// saves <c>note-NNN.wav / .jpg / .json</c> in <c>PlaytestSessions/&lt;yyyy-MM-dd&gt;/</c> (project root in the editor,
    /// <c>persistentDataPath</c> in builds). Transcribed and sorted by the <c>perso:playtest-triage</c> command.
    /// Encoding and file writes run on a worker thread so the game never hitches. Lives in Core.unity.
    /// Dev tool: reads other systems directly (event-channel rule waived).
    /// </summary>
    public class PlaytestNoteRecorder : MonoBehaviour
    {
        private const string TAG = "[Playtest]";
        private const string SESSION_DIR = "PlaytestSessions";
        private const string SYSTEM_DEFAULT_MIC = "system default";
        private const int SAMPLE_RATE = 16000;          // Whisper's native rate; Unity resamples devices that only offer 48 kHz
        private const float MIN_AUDIO_SECONDS = 0.3f;
        private const float CAP_MARGIN_SECONDS = 0.1f;
        private const float SILENCE_CHECK_SECONDS = 1.5f; // no samples by then = the mic delivers nothing
        private const float SILENT_PEAK = 0.001f;
        private const int MAX_LOGS = 10;

        [Tooltip("Screen Space Overlay canvas holding the REC label. Enabled only while recording.")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private TMP_Text _recLabel;
        [Tooltip("A recording stops and saves on its own at this length.")]
        [SerializeField, Range(10, 600)] private int _maxClipSeconds = 120;
        [SerializeField, Range(1, 100)] private int _jpgQuality = 75;

        private readonly object _logLock = new();
        private readonly Queue<PlaytestLogEntry> _logs = new(); // warnings / errors since the previous note was saved
        private InputSystem_Actions _input;
        private bool _recording;
        private bool _warnedNoMic;
        private string _notePath;              // folder/note-NNN, no extension
        private PlaytestNoteContext _context;
        private AudioClip _clip;
        private int _lastPosition;             // highest Microphone.GetPosition seen while recording
        private float _recordStart;
        private int _shownSeconds = -1;

        private void Awake()
        {
            if (!UnityEngine.Debug.isDebugBuild)
            {
                if (_canvas != null) _canvas.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            if (_canvas == null || _recLabel == null)
            {
                GameLog.Error(TAG, "PlaytestNoteRecorder: missing canvas or REC label — disabled");
                if (_canvas != null) _canvas.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            // Toggle the Canvas component, not its GameObject: a save from OnDisable may run while the hierarchy is
            // being deactivated, where SetActive on a child is refused.
            _canvas.gameObject.SetActive(true);
            _canvas.enabled = false;
        }

        private void OnEnable()
        {
            Application.logMessageReceivedThreaded += HandleLogMessage;
            _input = new InputSystem_Actions();
            _input.Player.PlaytestNote.performed += HandleNotePressed;
            _input.Player.PlaytestNote.Enable(); // only this action: the rest of the Player map stays with its owners
        }

        private void OnDisable()
        {
            Application.logMessageReceivedThreaded -= HandleLogMessage;
            if (_input == null) return; // Guard: Awake may disable before OnEnable runs
            if (_recording) StopAndSave(reachedCap: false, writeNow: true); // teardown: a worker may not outlive the app
            _input.Player.PlaytestNote.performed -= HandleNotePressed;
            _input.Player.PlaytestNote.Disable();
            _input.Dispose();
            _input = null;
        }

        private void Update()
        {
            if (!_recording) return;

            bool micRunning = _clip != null && Microphone.IsRecording(null);
            if (micRunning) _lastPosition = Mathf.Max(_lastPosition, Microphone.GetPosition(null));

            float elapsed = Time.realtimeSinceStartup - _recordStart;
            if (elapsed >= _maxClipSeconds - CAP_MARGIN_SECONDS)
            {
                GameLog.Info(TAG, $"Note reached the {_maxClipSeconds} s cap — saved");
                StopAndSave(reachedCap: true, writeNow: false);
                return;
            }
            if (_clip != null && !micRunning)
            {
                GameLog.Warn(TAG, "The microphone stopped during a note — saved what was recorded");
                StopAndSave(reachedCap: false, writeNow: false);
                return;
            }

            int seconds = (int)elapsed;
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                string status = _clip == null ? "<color=#E0A03C>NO MIC: marker only</color>"
                    : elapsed >= SILENCE_CHECK_SECONDS && _lastPosition == 0 ? "<color=#E0A03C>MIC SILENT</color>"
                    : "F8 to stop";
                _recLabel.text = $"<color=#E03C3C>REC</color> {seconds / 60}:{seconds % 60:00}  <size=70%>{status}</size>";
            }
        }

        private void HandleNotePressed(InputAction.CallbackContext _)
        {
            if (_recording) StopAndSave(reachedCap: false, writeNow: false);
            else StartNote();
        }

        // ── Start ─────────────────────────────────────────────────────────────

        private void StartNote()
        {
            string folder = PlaytestNoteFiles.SessionFolder(SessionRoot(), DateTime.Now);
            int index;
            try
            {
                Directory.CreateDirectory(folder);
                index = PlaytestNoteFiles.NextNoteIndex(Directory.GetFiles(folder));
            }
            catch (Exception e)
            {
                GameLog.Error(TAG, $"Can't open the session folder {folder}: {e.Message}");
                return;
            }

            _notePath = Path.Combine(folder, PlaytestNoteFiles.NoteBaseName(index));
            _context = BuildContext(index);
            StartMicrophone();

            _recording = true;
            _recordStart = Time.realtimeSinceStartup;
            _lastPosition = 0;
            _shownSeconds = -1;
            // Written now as well, so a crash or a kill while talking still leaves a note with its context.
            WriteFile(_notePath + ".json", JsonBytes(_context));
            StartCoroutine(CaptureScreenshotCoroutine(_notePath + ".jpg"));
            GameLog.Info(TAG, $"Recording {Path.GetFileName(_notePath)} — F8 to stop");
        }

        private void StartMicrophone()
        {
            _clip = null;
            if (Microphone.devices.Length == 0)
            {
                if (!_warnedNoMic) GameLog.Warn(TAG, "No microphone — notes are saved without audio");
                _warnedNoMic = true;
                return;
            }

            // null = the system default device: Start / GetPosition / IsRecording / End all use the same name.
            _clip = Microphone.Start(null, false, _maxClipSeconds, SAMPLE_RATE);
            if (_clip == null) GameLog.Warn(TAG, "Microphone.Start failed — this note has no audio");
            else _context.micDevice = SYSTEM_DEFAULT_MIC;
        }

        // The screenshot shows what was on screen at the press; the REC label appears only after it is taken.
        // In the editor, WaitForEndOfFrame resumes only while the Game view renders.
        private IEnumerator CaptureScreenshotCoroutine(string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] raw;
            GraphicsFormat format;
            uint width, height;
            try
            {
                raw = shot.GetRawTextureData();
                format = shot.graphicsFormat;
                width = (uint)shot.width;
                height = (uint)shot.height;
            }
            finally
            {
                Destroy(shot);
            }
            int quality = _jpgQuality;
            Task.Run(() => WriteFile(path, ImageConversion.EncodeArrayToJPG(raw, format, width, height, 0, quality)));
            if (_recording && _canvas != null) _canvas.enabled = true;
        }

        // ── Stop ──────────────────────────────────────────────────────────────

        private void StopAndSave(bool reachedCap, bool writeNow)
        {
            _recording = false;
            PlaytestNoteContext context = _context;
            string notePath = _notePath;
            _context = null;

            float[] samples = null;
            int frames = 0, channels = 1, frequency = SAMPLE_RATE;
            if (_clip != null)
            {
                if (Microphone.IsRecording(null)) _lastPosition = Mathf.Max(_lastPosition, Microphone.GetPosition(null));
                frames = reachedCap ? _clip.samples : Mathf.Min(_lastPosition, _clip.samples);
                channels = Mathf.Max(1, _clip.channels);
                frequency = _clip.frequency;
                Microphone.End(null);
                if (frames / (float)frequency >= MIN_AUDIO_SECONDS)
                {
                    samples = new float[frames * channels];
                    _clip.GetData(samples, 0);
                }
                else frames = 0;
                Destroy(_clip);
                _clip = null;
            }

            context.audioSeconds = frames / (float)frequency;
            lock (_logLock)
            {
                context.recentLogs.AddRange(_logs); // errors logged while talking are included
                _logs.Clear();                      // the next note only gets what happens after this one
            }

            void Save()
            {
                if (samples != null)
                {
                    float[] mono = PlaytestNoteFiles.DownmixToMono(samples, frames, channels);
                    context.audioPeak = PlaytestNoteFiles.Peak(mono, frames);
                    if (context.audioPeak < SILENT_PEAK)
                        GameLog.Warn(TAG, $"{Path.GetFileName(notePath)}: the clip is silent — check the Windows microphone privacy setting");
                    WriteFile(notePath + ".wav", PlaytestNoteFiles.EncodeWav(mono, frames, frequency));
                }
                WriteFile(notePath + ".json", JsonBytes(context));
            }

            if (writeNow) Save();
            else Task.Run(Save);

            // UI last: nothing above depends on it, and during teardown the canvas may already be gone.
            if (_canvas != null) _canvas.enabled = false;
            GameLog.Info(TAG, $"Saved {Path.GetFileName(notePath)} ({context.audioSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s of audio)");
        }

        // ── Context ───────────────────────────────────────────────────────────

        private static PlaytestNoteContext BuildContext(int index)
        {
            var c = new PlaytestNoteContext
            {
                note = index,
                realTime = DateTime.Now.ToString("s", CultureInfo.InvariantCulture),
                playSeconds = Time.realtimeSinceStartup,
                cursorUnlocked = !CursorManager.IsLocked,
            };

            // Each lookup is optional and isolated: a missing or failing system leaves its own fields empty, names
            // itself in contextErrors, and the note is still saved.
            Try(c, "scenes", () =>
            {
                for (int i = 0; i < SceneManager.sceneCount; i++) c.scenes.Add(SceneManager.GetSceneAt(i).name);
            });
            Try(c, "player", () =>
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player == null) return;
                c.hasPlayer = true;
                c.playerPosition = player.transform.position;
                c.playerYaw = player.transform.eulerAngles.y;
            });
            Try(c, "camera", () =>
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                c.hasCamera = true;
                c.cameraPosition = cam.transform.position;
                c.cameraForward = cam.transform.forward;
            });
            Try(c, "clock", () =>
            {
                GameClock clock = GameClock.Active;
                if (clock != null) c.gameTime = GameTime.Format(clock.Now);
            });
            Try(c, "quests", () =>
            {
                var questLog = FindAnyObjectByType<QuestLogUI>(FindObjectsInactive.Include);
                if (questLog != null && questLog.AllQuests != null) AddActiveQuests(c, questLog.AllQuests);
            });
            Try(c, "focus", () =>
            {
                var interaction = FindAnyObjectByType<InteractionSystem>(FindObjectsInactive.Include);
                if (interaction == null || !(interaction.CurrentInteractable is Component focus) || focus == null) return;
                c.focusObject = focus.gameObject.name;
                c.focusPrompt = interaction.CurrentInteractable.InteractPrompt;
            });
            Try(c, "dialogue", () =>
            {
                var dialogue = FindAnyObjectByType<DialogueSystem>(FindObjectsInactive.Include);
                if (dialogue != null) c.dialogueNpc = dialogue.CurrentNpcName;
            });
            Try(c, "menu", () =>
            {
                var menu = FindAnyObjectByType<GameMenuUI>(FindObjectsInactive.Include);
                var screens = FindAnyObjectByType<UIScreenManager>(FindObjectsInactive.Include);
                c.menuTab = PlaytestNoteContext.MenuTabName(menu != null && menu.IsOpen,
                    screens != null ? screens.ActiveTab : null);
                c.menuOpen = c.menuTab.Length > 0;
            });
            return c;
        }

        private static void Try(PlaytestNoteContext c, string what, Action read)
        {
            try
            {
                read();
            }
            catch (Exception e)
            {
                c.contextErrors.Add($"{what}: {e.GetType().Name}: {e.Message}");
                GameLog.Warn(TAG, $"Note context: {what} failed: {e.Message}");
            }
        }

        private static void AddActiveQuests(PlaytestNoteContext c, IReadOnlyList<QuestSO> quests)
        {
            foreach (QuestSO quest in quests)
            {
                if (quest == null || !quest.IsStarted || quest.IsCompleted || quest.IsFailed) continue;
                int total = quest.steps?.Count ?? 0;
                int done = 0;
                for (int i = 0; i < total; i++)
                    if (quest.IsStepCompleted(i)) done++;
                c.activeQuests.Add(new PlaytestQuestEntry { id = quest.questId, title = quest.title, stepsDone = done, stepsTotal = total });
            }
        }

        // May run on any thread: no Unity API here. The recorder's own messages are left out.
        private void HandleLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log) return;
            string message = condition ?? string.Empty;
            if (message.StartsWith(TAG, StringComparison.Ordinal)) return;
            int newline = message.IndexOf('\n');
            if (newline >= 0) message = message.Substring(0, newline);
            var entry = new PlaytestLogEntry
            {
                at = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                type = type.ToString(),
                message = message,
            };
            lock (_logLock)
            {
                _logs.Enqueue(entry);
                while (_logs.Count > MAX_LOGS) _logs.Dequeue();
            }
        }

        // ── Files ─────────────────────────────────────────────────────────────

        private static string SessionRoot()
        {
            string root = Application.isEditor
                ? Directory.GetParent(Application.dataPath).FullName // project root, next to Assets/
                : Application.persistentDataPath;
            return Path.Combine(root, SESSION_DIR);
        }

        // JsonUtility may be called from worker threads.
        private static byte[] JsonBytes(PlaytestNoteContext context) =>
            System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(context, true));

        // Called on the main thread and on workers: GameLog (Debug.Log*) is thread-safe.
        private static void WriteFile(string path, byte[] bytes)
        {
            try
            {
                File.WriteAllBytes(path, bytes);
            }
            catch (Exception e)
            {
                GameLog.Error(TAG, $"Can't write {path}: {e.Message}");
            }
        }
    }
}
