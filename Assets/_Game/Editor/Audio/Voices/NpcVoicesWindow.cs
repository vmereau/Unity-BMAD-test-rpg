using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Audio;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>
    /// <c>Tools/Audio/NPC Voices</c>: which NPCs use each voice, what it still has to record, the script to paste into ElevenLabs, and the
    /// import of the recording (spec-voice-clip-tools). Every action is also a static call: <see cref="VoiceReport"/>,
    /// <see cref="VoiceScript"/>, <see cref="VoiceRecordingImporter"/>, <see cref="VoicesListFile"/>.
    /// </summary>
    public class NpcVoicesWindow : EditorWindow
    {
        private const string TAG = "[NpcVoices]";
        private static readonly string[] FILTERS = { "All", "OK", "Review", "Missing", "Outdated", "Can't ship" };

        private List<NpcVoiceSO> _voices = new();
        private int _voiceIndex;
        private VoiceReport _report;
        private readonly HashSet<(ScriptableObject, int)> _again = new();
        private bool _includeFree;
        private int _filter;
        private string[] _folders = Array.Empty<string>();
        private string _folder; // by path: a new session changes every position in the list
        private string _audioFile = string.Empty;
        private VoicePlan _plan;
        private bool _freeWasAMistake;
        private string _result;
        private MessageType _resultType;
        private Vector2 _scroll;
        private Vector2 _usersScroll;
        private bool _showUsers = true;

        private NpcVoiceSO Voice => _voiceIndex < _voices.Count ? _voices[_voiceIndex] : null;

        [MenuItem("Tools/Audio/NPC Voices")]
        private static void Open() => GetWindow<NpcVoicesWindow>("NPC Voices").minSize = new Vector2(760f, 520f);

        private void OnEnable() => Reload();

        private void OnFocus() => Reload();

        private void Reload()
        {
            NpcVoiceSO current = Voice;
            _voices = VoiceLineCatalog.AllVoices();
            _voiceIndex = Mathf.Max(0, _voices.IndexOf(current));
            _report = Voice != null ? VoiceReport.Build(Voice, VoiceLineCatalog.Load()) : null;
            _folders = Voice != null ? VoiceScript.FoldersOf(Voice) : Array.Empty<string>();
            if (Array.IndexOf(_folders, _folder) < 0) SelectFolder(_folders.FirstOrDefault());
        }

        private void SelectVoice(int index)
        {
            _voiceIndex = index;
            _usersScroll = Vector2.zero;
            _again.Clear();
            _result = null;
            Reload();
        }

        // The plan and the file belong to one recording: never carry them over to another.
        private void SelectFolder(string folder)
        {
            _folder = folder;
            _audioFile = string.Empty;
            _plan = VoicePlan.Unknown;
        }

        private void SelectFile(string file)
        {
            if (file == _audioFile) return;
            _audioFile = file;
            _plan = VoicePlan.Unknown;
        }

        private void OnGUI()
        {
            if (_report == null || Voice == null)
            {
                EditorGUILayout.HelpBox("No voice yet: create one with Create > Game > Audio > NPC Voice.", MessageType.Info);
                return;
            }
            int picked = EditorGUILayout.Popup("Voice", _voiceIndex, _voices.Select(v => v.name).ToArray());
            if (picked != _voiceIndex)
            {
                SelectVoice(picked);
                GUIUtility.ExitGUI();
            }

            DrawState();
            DrawScript();
            DrawImport();
            if (!string.IsNullOrEmpty(_result)) EditorGUILayout.HelpBox(_result, _resultType);
            DrawLines();
        }

        private void DrawState()
        {
            VoiceOrigin origin = Voice.Origin;
            EditorGUILayout.LabelField("Sounds like", string.IsNullOrWhiteSpace(Voice.SoundsLike) ? "not filled in" : Voice.SoundsLike);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("ElevenLabs voice", origin.IsKnown
                    ? $"{origin.vendorVoice}   {origin.vendorVoiceId}   {origin.model}, {origin.settings}"
                    : "not filled in: open the asset and fill in Origin");
                if (GUILayout.Button("Open asset", GUILayout.Width(90f))) Selection.activeObject = Voice;
            }
            EditorGUILayout.HelpBox(_report.Summary(), _report.NotShippable.Count > 0 ? MessageType.Warning : MessageType.Info);
            DrawUsers();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Copy full report"))
                {
                    EditorGUIUtility.systemCopyBuffer = VoiceReport.Everything();
                    Show("The report of every voice is in the clipboard.", MessageType.Info);
                }
                if (GUILayout.Button("Update VOICES.md")) Show($"Written: {VoicesListFile.Write()}", MessageType.Info);
            }
        }

        private void DrawUsers()
        {
            if (_report.Users.Count == 0)
            {
                EditorGUILayout.HelpBox(VoiceReport.NO_USER, MessageType.Info);
                return;
            }
            _showUsers = EditorGUILayout.Foldout(_showUsers,
                _report.Users.Count == 1 ? "Used by 1 NPC" : $"Used by {_report.Users.Count} NPCs", true);
            if (!_showUsers) return;
            const float ROW = 20f;
            const int SHOWN = 6; // the rest scrolls: the lines below need the room
            _usersScroll = EditorGUILayout.BeginScrollView(_usersScroll, GUILayout.Height(ROW * Mathf.Min(SHOWN, _report.Users.Count) + 4f));
            foreach ((NPCEntity npc, List<SpokenLine> ownLines) in _report.Users)
                using (new EditorGUILayout.HorizontalScope(GUILayout.Height(ROW - 2f)))
                {
                    // Its Voice field is in the Inspector.
                    if (GUILayout.Button(VoicesListFile.NpcName(npc), EditorStyles.miniButton, GUILayout.Width(280f)))
                    {
                        Selection.activeObject = npc;
                        EditorGUIUtility.PingObject(npc);
                    }
                    GUILayout.Label(_report.OwnLinesState(npc, ownLines), EditorStyles.miniLabel);
                }
            EditorGUILayout.EndScrollView();
        }

        private void DrawScript()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("1. Write the script", EditorStyles.boldLabel);
            _includeFree = EditorGUILayout.ToggleLeft("Include Free clips (tick it once you are on a paid plan)", _includeFree);
            List<SpokenLine> lines = VoiceScript.LinesToRecord(_report, _includeFree, l => _again.Contains((l.Source, l.Id)));
            using (new EditorGUI.DisabledScope(lines.Count == 0))
            {
                if (!GUILayout.Button($"Write script ({lines.Count} lines) and copy it")) return;
            }
            VoiceScript script = VoiceScript.Create(Voice, lines, DateTime.Now);
            string folder = script.SaveNew(DateTime.Now), text = script.ToRecordingText();
            EditorGUIUtility.systemCopyBuffer = text;
            _again.Clear();
            Reload();
            SelectFolder(folder);
            Show($"Copied: paste it into ElevenLabs, all at once (about {text.Length} credits per take), with this voice and " +
                 $"these settings. Then import the file below.\nSaved in {folder}", MessageType.Info);
            GUIUtility.ExitGUI();
        }

        private void DrawImport()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("2. Import the recording", EditorStyles.boldLabel);
            if (_folders.Length == 0)
            {
                EditorGUILayout.LabelField("Write a script first.");
                return;
            }
            int index = Array.IndexOf(_folders, _folder);
            int picked = EditorGUILayout.Popup("Script", index, _folders.Select(Path.GetFileName).ToArray());
            if (picked != index) SelectFolder(_folders[picked]);
            using (new EditorGUILayout.HorizontalScope())
            {
                SelectFile(EditorGUILayout.TextField("Recording", _audioFile));
                if (GUILayout.Button("Choose…", GUILayout.Width(90f)))
                {
                    string chosen = EditorUtility.OpenFilePanel("ElevenLabs recording", _folder, "mp3,wav");
                    if (!string.IsNullOrEmpty(chosen)) SelectFile(chosen);
                    GUIUtility.ExitGUI();
                }
            }
            _plan = (VoicePlan)EditorGUILayout.EnumPopup("Made on plan", _plan);
            if (_plan == VoicePlan.Paid)
                _freeWasAMistake = EditorGUILayout.ToggleLeft("It was imported as Free by mistake (it really was made on a paid plan)",
                    _freeWasAMistake);
            else _freeWasAMistake = false;
            using (new EditorGUI.DisabledScope(_audioFile.Length == 0 || _plan == VoicePlan.Unknown))
            {
                if (!GUILayout.Button(_plan == VoicePlan.Unknown ? "Choose the plan first" : "Cut and import")) return;
            }
            try
            {
                Show(VoiceRecordingImporter.Import(Voice, _folder, _audioFile, _plan, _freeWasAMistake), MessageType.Info);
                SelectFile(string.Empty); // the plan is asked again for the next recording
            }
            catch (Exception e)
            {
                Show(e.Message, MessageType.Error);
            }
            _freeWasAMistake = false;
            Reload();
            GUIUtility.ExitGUI();
        }

        private void DrawLines()
        {
            EditorGUILayout.Space();
            _filter = GUILayout.Toolbar(_filter, FILTERS);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (VoiceLineRow row in _report.Rows.Where(IsShown))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(row.State + (row.CannotShip ? " *" : string.Empty), GUILayout.Width(74f));
                    if (GUILayout.Button(row.Line.Source.name, EditorStyles.miniLabel, GUILayout.Width(170f)))
                        EditorGUIUtility.PingObject(row.Line.Source);
                    GUILayout.Label(row.Line.Delivery.ToString(), EditorStyles.miniLabel, GUILayout.Width(50f));
                    GUILayout.Label(row.Reason == null ? row.Line.Text : $"{row.Line.Text}\n→ {row.Reason}", EditorStyles.wordWrappedLabel);
                    // The Inspector of a clip has the play button.
                    using (new EditorGUI.DisabledScope(row.Take == null))
                        if (GUILayout.Button("Clip", GUILayout.Width(44f))) Selection.activeObject = row.Take.clip;
                    using (new EditorGUI.DisabledScope(row.State != VoiceLineState.Review))
                        if (GUILayout.Button("Keep", GUILayout.Width(44f))) Keep(row);
                    DrawAgain(row);
                }
            }
            foreach (VoiceClip take in _report.Orphans.Concat(_report.NotRequested).ToList()) DrawLeftover(take);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField("* can't ship (Free). Keep = listened to, it fits. Record = goes into the next script.",
                EditorStyles.miniLabel);
        }

        private void DrawLeftover(VoiceClip take)
        {
            if (_filter != 0 && !(_filter == 5 && take.clip != null && take.recording.plan != VoicePlan.Paid)) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                bool orphan = _report.Orphans.Contains(take);
                GUILayout.Label(orphan ? "Orphan" : "Extra", GUILayout.Width(74f));
                GUILayout.Label(orphan ? $"{take.recordedText}\n→ its line no longer exists"
                    : $"{take.recordedText}\n→ no NPC using this voice says it", EditorStyles.wordWrappedLabel);
                using (new EditorGUI.DisabledScope(take.clip == null))
                    if (GUILayout.Button("Clip", GUILayout.Width(44f))) Selection.activeObject = take.clip;
                if (!GUILayout.Button("Remove", GUILayout.Width(64f))) return;
            }
            if (EditorUtility.DisplayDialog("Remove clip", $"Remove \"{take.recordedText}\" from {Voice.name}?\n\nIts sound file " +
                                                           "and the original recording are kept.", "Remove", "Cancel"))
            {
                Voice.RemoveClip(take);
                AssetDatabase.SaveAssetIfDirty(Voice);
                VoicesListFile.Write();
                Reload();
            }
            GUIUtility.ExitGUI();
        }

        private void DrawAgain(VoiceLineRow row)
        {
            var key = (row.Line.Source, row.Line.Id);
            using (new EditorGUI.DisabledScope(!row.Plays)) // the others are in the next script anyway
            {
                bool again = GUILayout.Toggle(!row.Plays || _again.Contains(key), "Record", GUILayout.Width(58f));
                if (!row.Plays) return;
                if (again) _again.Add(key);
                else _again.Remove(key);
            }
        }

        private void Keep(VoiceLineRow row)
        {
            VoiceReport.Keep(Voice, row);
            AssetDatabase.SaveAssetIfDirty(Voice);
            Reload();
            GUIUtility.ExitGUI();
        }

        private bool IsShown(VoiceLineRow row) => _filter switch
        {
            1 => row.State == VoiceLineState.Ok,
            2 => row.State == VoiceLineState.Review,
            3 => row.State == VoiceLineState.Missing,
            4 => row.State == VoiceLineState.Outdated,
            5 => row.CannotShip,
            _ => true,
        };

        private void Show(string message, MessageType type)
        {
            _result = message;
            _resultType = type;
            if (type == MessageType.Error) GameLog.Warn(TAG, message);
            Repaint();
        }
    }
}
