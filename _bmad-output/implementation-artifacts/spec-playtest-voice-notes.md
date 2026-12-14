---
title: 'Playtest voice notes (F8) and their triage command'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: 'dd47e4b8cd27ceeb00621450e2dc18a953042213'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Scripts/Debug/CLAUDE.md'
  - '{project-root}/Assets/_Game/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** During playtests the user's spoken remarks (bugs, suggestions, improvements, ideas) are lost or come without the context needed to act on them (where, when, what was on screen).

**Approach:** A dev-only hotkey: press F8 to start recording a mic clip, press F8 again to stop; the first press also grabs a screenshot and a JSON game-context snapshot, saved as one numbered note in a gitignored session folder. A `perso:playtest-triage` command transcribes the clips locally (faster-whisper) and writes one markdown per note into `docs/Playtest/<date>/`.

## Boundaries & Constraints

**Always:** active only when `Debug.isDebugBuild` (editor + dev builds), like the F3 overlay. Namespace `Game.DevTools`, `GameLog` with a TAG. The hotkey goes through `InputSystem_Actions` (both `.inputactions` and the embedded JSON in `.cs`). It works with any screen or dialogue open. Recording never pauses or slows the game. Every note gets saved even without a mic or with a key tap (no audio then). Transcripts keep the user's own language; summaries are written in English.

**Ask First:** changing the F8 binding or the note file layout; committing anything from `PlaytestSessions/`.

**Never:** release-build activation; cloud transcription or any upload of the audio; OpenRouter / `generate_image`; GitHub issues (the folder is the tracker); `OnGUI`; `Keyboard.current`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Normal note | Press F8, talk 4 s, press F8 | `note-NNN.wav` (16 kHz mono 16-bit, ~4 s), `.jpg`, `.json` in today's session folder; REC indicator shown while recording | N/A |
| Double tap | Second press < 0.3 s after the first | `.jpg` + `.json` only, `audioSeconds: 0` | N/A |
| No microphone | `Microphone.devices` empty | `.jpg` + `.json`, `micDevice: null` | one `GameLog.Warn` per session |
| Max length | Recording reaches `_maxClipSeconds` (120) | Clip stops and the note saves at the cap; the next F8 press starts a new note | N/A |
| Numbering | Folder already holds `note-001…note-007` (any extension) | New note is `note-008` | Unparsable names ignored |
| Core missing | No player / clock / quest log found | Fields null / empty, note still saved | no exception |
| Write fails | Disk / IO error | Nothing crashes | `GameLog.Error` with path |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Debug/StealthDebugOverlay.cs` -- model: isDebugBuild gate, own `InputSystem_Actions`, `started` callback, Core.unity GO + overlay canvas
- `Assets/_Game/InputSystem_Actions.inputactions` + `InputSystem_Actions.cs` -- Player map; F5 QuickSave, F9 QuickLoad, F3 stealth; F8 is free
- `Assets/_Game/Scripts/Core/Time/GameClock.cs`, `GameTime.cs` -- `GameClock.Active`, `GameTime.Format(Now)`
- `Assets/_Game/Scripts/UI/Quest/QuestLogUI.cs` -- holds `_allQuests` (serialized list of every `QuestSO`)
- `Assets/_Game/ScriptableObjects/Quest/QuestSO.cs` -- `questId`, `title`, `IsStarted/IsCompleted/IsFailed`, `steps`, `IsStepCompleted(i)`
- `Assets/_Game/Scripts/World/InteractionSystem.cs` -- `CurrentInteractable` (`InteractPrompt`)
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- `IsOpen`, private `_currentNPCName`
- `Assets/_Game/Scripts/UI/Screens/GameMenuUI.cs` -- `IsOpen`; `CursorManager.IsLocked`
- `.claude/commands/perso/what-next.md` -- reads backlog sources; gets the playtest folder as one more
- `docs/IDEAS.md` -- ideas inbox (entry template)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/InputSystem_Actions.inputactions` + `InputSystem_Actions.cs` -- add Player action `PlaytestNote` (Button, `<Keyboard>/f8`) in both files -- the `.cs` JSON is what runs
- [x] `Assets/_Game/Scripts/Debug/PlaytestNoteFiles.cs` -- pure static: `NextNoteIndex(IEnumerable<string> fileNames)`, `NoteBaseName(int)` (`note-008`), `EncodeWav(float[] samples, int count, int sampleRate)` (PCM16 mono with RIFF header), `SessionFolder(root, DateTime)` -- testable core
- [x] `Assets/_Game/Scripts/Debug/PlaytestNoteContext.cs` -- `[Serializable]` DTOs for `JsonUtility`: note index, real time ISO, loaded scene names, player position + yaw, camera position + forward, game time string, active quests (`id`, `title`, `stepsDone`, `stepsTotal`), focus prompt + object name, dialogue NPC, `menuOpen`, `cursorUnlocked`, last 10 warnings / errors (time, type, first line), `audioSeconds`, `micDevice`
- [x] `Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs` -- MonoBehaviour: isDebugBuild gate; `PlaytestNote.performed` toggles: idle → screenshot (end of frame, `CaptureScreenshotAsTexture` → JPG q75), context snapshot, `Microphone.Start(null, false, max, 16000)`, REC label on; recording → (or cap reached) trim to `Microphone.GetPosition`, write WAV + JSON. Log ring buffer from `Application.logMessageReceivedThreaded` (thread-safe, warnings / errors only). Session root: project root `PlaytestSessions/` in editor, `persistentDataPath/PlaytestSessions/` in builds. Context lookups lazy at press (`FindAnyObjectByType`, inactive included); dev tool → direct reads waived, per `Scripts/Debug/CLAUDE.md`
- [x] `Assets/_Game/Scripts/World/DialogueSystem.cs` -- add read-only `CurrentNpcName` (null when closed)
- [x] `Assets/_Game/Scripts/UI/Quest/QuestLogUI.cs` -- add read-only `AllQuests`
- [x] `Assets/_Game/Scenes/Core.unity` -- GO `PlaytestNoteRecorder` + Screen Space Overlay canvas (high sort order) with a TMP "REC 0:04" label (no ● glyph: the debug font may lack it), top-right, hidden by default
- [x] `Assets/Tests/EditMode/PlaytestNoteFilesTests.cs` -- numbering (gaps, mixed extensions, junk names, empty), WAV header fields + byte length + clamping, folder naming
- [x] `Tools/Playtest/transcribe.py` -- script run from the gitignored venv `Tools/Playtest/.venv` (Python 3.12 + faster-whisper): for each `note-*.wav` without a `.txt`, transcribe (model `small`, CPU int8, language auto) to `note-NNN.txt`
- [x] `.claude/commands/perso/playtest-triage.md` -- command: pick a session (default latest), run the transcriber, read each note's txt + json + jpg, write `docs/Playtest/<date>/NNN-<slug>.md` (frontmatter `type: bug|improvement|suggestion|idea|unclear`, `system`, `status: open`; transcript verbatim, English summary, context block, copied screenshot `NNN.jpg`) and a session `README.md` index; `idea` notes also get a `docs/IDEAS.md` entry linking the note; `unclear` notes are listed back to the user; never edits game code
- [x] `.claude/commands/perso/what-next.md` -- add `docs/Playtest/**` (status `open`) to its sources
- [x] `.gitignore` -- `/PlaytestSessions`
- [x] `Assets/_Game/Scripts/Debug/CLAUDE.md`, `Assets/_Game/CLAUDE.md`, root `CLAUDE.md` -- document the recorder, F8 in the Player map layout, the command in the skills table

**Acceptance Criteria:**
- Given Play mode in the editor, when the user presses F8, talks in a dialogue and presses F8 again, then a REC indicator shows while recording and on the second press a note with audible WAV, screenshot of the dialogue and JSON naming the NPC is in `PlaytestSessions/<today>/`.
- Given a release (non-development) build, when F8 is pressed, then nothing is recorded and no canvas shows.
- Given a session folder with three notes, when `perso:playtest-triage` runs, then `docs/Playtest/<date>/` holds three typed markdown notes with screenshots and a README index.

## Design Notes

Screenshot is taken at the **first press**, not the second: it shows what the user was looking at when they started talking. JPG (not PNG) keeps the copies committed under `docs/Playtest/` small (~300 KB). 16 kHz mono is Whisper's native rate, so no resampling. faster-whisper has no AMD GPU path on Windows; CPU `small` int8 transcribes a 30 s clip in a few seconds. Python 3.12 is pinned because CTranslate2 wheels may lag 3.14.

## Verification

**Commands:**
- Unity `run_tests` EditMode filter `PlaytestNoteFilesTests` -- all pass; `read_console` shows no `error CS`
- `Tools/Playtest/.venv/Scripts/python.exe Tools/Playtest/transcribe.py <folder with a test wav>` -- writes the `.txt`

**Manual checks (if no CLI):**
- Play mode: press F8, talk ~3 s, press F8; the folder holds wav / jpg / json and the wav plays back the voice

## Suggested Review Order

**Recording flow (F8 toggle)**

- Entry point: one action toggles start / stop; everything else hangs off these two calls.
  [`PlaytestNoteRecorder.cs:130`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L130)

- Start: numbered note path, context JSON written at once (crash-safe), mic at 16 kHz.
  [`PlaytestNoteRecorder.cs:138`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L138)

- Cap vs. mic-stopped are told apart; label warns NO MIC / MIC SILENT.
  [`PlaytestNoteRecorder.cs:98`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L98)

- Stop: frames from last seen position, logs drained, encode + write off the main thread.
  [`PlaytestNoteRecorder.cs:210`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L210)

- Teardown save writes inline before touching UI; only this action enabled.
  [`PlaytestNoteRecorder.cs:87`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L87)

- Screenshot at end of frame, JPG encoded on a worker, REC label shown after.
  [`PlaytestNoteRecorder.cs:185`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L185)

**Context snapshot**

- Each lookup isolated; failures land in `contextErrors`, the note still saves.
  [`PlaytestNoteRecorder.cs:266`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L266)

- Off-thread log capture, own lines skipped, bounded queue.
  [`PlaytestNoteRecorder.cs:355`](../../Assets/_Game/Scripts/Debug/PlaytestNoteRecorder.cs#L355)

- JSON contract read by the triage command.
  [`PlaytestNoteContext.cs:13`](../../Assets/_Game/Scripts/Debug/PlaytestNoteContext.cs#L13)

- Two read-only getters the snapshot needs.
  [`DialogueSystem.cs:49`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L49)
  [`QuestLogUI.cs:22`](../../Assets/_Game/Scripts/UI/Quest/QuestLogUI.cs#L22)

**Transcription and triage**

- Own WAV decode (PyAV broke), per-clip failures don't stop the batch.
  [`transcribe.py:58`](../../Tools/Playtest/transcribe.py#L58)

- Typing rules and the per-note markdown template.
  [`playtest-triage.md:57`](../../.claude/commands/perso/playtest-triage.md#L57)

- Skip key is `realTime`, not the note number.
  [`playtest-triage.md:32`](../../.claude/commands/perso/playtest-triage.md#L32)

**Peripherals**

- Pure file rules: numbering, PCM16 WAV, downmix, peak.
  [`PlaytestNoteFiles.cs:29`](../../Assets/_Game/Scripts/Debug/PlaytestNoteFiles.cs#L29)

- F8 action in the embedded JSON (mirrored in `.inputactions`).
  [`InputSystem_Actions.cs:357`](../../Assets/_Game/InputSystem_Actions.cs#L357)

- Recorder + REC canvas in Core.
  [`Core.unity:1052`](../../Assets/_Game/Scenes/Core.unity#L1052)

- EditMode tests for the file rules.
  [`PlaytestNoteFilesTests.cs:1`](../../Assets/Tests/EditMode/PlaytestNoteFilesTests.cs#L1)
