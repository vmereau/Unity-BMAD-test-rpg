---
title: 'Voice clip tools: cut, import, report and release check'
type: 'feature'
created: '2026-12-15'
status: 'done'
baseline_commit: '9f8057464f683917bdaad39e1f2da99b82512a1e'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/forge/generic-npc-voices/forged-idea.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-npc-voice-system.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The game can play NPC voice clips, but each clip must be cut, levelled and entered by hand (about 84 lines per pool voice). Nothing says which lines still need recording, or that a clip was made on the Free plan and can't ship.

**Approach:** One editor window, `Tools/Audio/NPC Voices`. It shows the state of every line of a voice, writes the text to paste into ElevenLabs, and turns the resulting file into one clip per line. A release check blocks release builds while a Free clip remains.

## Boundaries & Constraints

**Always:**
- Cuts follow the words, found by local speech recognition, not silence alone. The cut falls in the quiet between two lines.
- A cut clip is trimmed at both ends and gets one fixed gain. Loudness target per delivery (average of the spoken parts): shout −16, plain −20, threat −22, whisper −24 dB; peak never above −1 dB.
- Each clip records: exact text, delivery, ElevenLabs voice, model and settings, plan, date, source recording.
- Each voice asset stores its origin: ElevenLabs voice name, voice ID, where it comes from (e.g. Infinity library), model and settings. The window pre-fills imports from it; an import is refused without a voice name and ID.
- `Art/Sounds/voices/VOICES.md` lists every voice with its origin, the NPCs it belongs to, the NPCs borrowing it and its Free / Paid clip counts. It is generated from the assets after each import and by a button, never edited by hand.
- The plan has no default: import is refused until Free or Paid is chosen.
- Text changed since recording: only punctuation or capitals = plays, listed for review. Any word = muted, listed to record again.
- Also listed for review, still playing: delivery changed, words heard differ from the script, loudness target not reached. "Keep" clears a review.
- One clip per line and voice. A new take replaces the old one at the same path.
- The original file and its script are kept in the repo, outside `Assets/`, so a voice can be cut again without new credits.
- Importing the same recording twice gives the same result.

**Lines a voice needs:**
- Pool voice: every shared line, plus the own lines of NPCs that use it permanently (the two arrival guards).
- Voice cast for one NPC: that NPC's own lines, plus the shared lines it doesn't replace.
- Own lines of NPCs that only borrow the voice (Voss, Ketch, Brann, tent mate) are listed apart and never requested.

**Release check:** a non-Development build fails if any clip of any voice is Free or has no plan, and names the clips. Development builds only warn. Also available as a menu item.

**Ask First:** changing a bark's text or delivery; deleting existing recordings or the `VoiceTest_*` clips.

**Never:** calling ElevenLabs or spending credits; casting the 22 named voices; switching an NPC's voice automatically; failing a build for missing or outdated clips; checking sound effects or music for their plan.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Full recording | Script of N lines, matching file | N clips imported, lines OK | N/A |
| Pause inside a line | "Hey! … I saw that!" with a long pause | One clip | N/A |
| Line skipped by the voice | Line 12 never heard | Others imported, line 12 stays missing | Named in the result |
| Wrong or extra words | Heard text differs, at least half the words match | Imported, listed for review with the heard text | N/A |
| Mostly unrecognised | Under half the words match | Not imported | Named in the result |
| Wrong file | Under half the lines found | Nothing imported | Error |
| Line edited after the script | Asset text ≠ script text | Clip keeps the script text, line shows outdated or review | N/A |
| Recognition not installed | No Python environment | Nothing changes | Error with the install commands |
| Line deleted | Clip without a line | Listed as orphan | N/A |
| Paid redo | "Include Free clips" ticked | Script holds missing, outdated and Free lines | N/A |

</frozen-after-approval>

## Code Map

(paths under `Assets/_Game/` unless noted)

- `ScriptableObjects/Audio/NpcVoiceSO.cs` -- `VoiceClip` {source, lineId, clip, recordedText}; `Find` already mutes changed words
- `Scripts/Audio/SpokenTextRules.cs` -- `SameWords`, `Words`: reuse for matching and change detection
- `Editor/Audio/AudioOnsetTrimmer.cs` -- `EncodeWav16`, import-recipe pattern; its onset thresholds are too high for soft consonants
- `ScriptableObjects/Dialogue/BarkSetSO.cs`, `SpokenLine.cs`, `DialogueNode.Spoken` -- line identity, text, delivery
- `ScriptableObjects/Entities/NPC/NPCEntity.cs` -- `Voice`, `VoiceIsTemporary`, `OwnBarkSets`, `BrushOffBarks`; shared sets come from `WitnessProfileSO`, `CombatConfigSO`, `FactionSO.BrushOffBarks`
- `Data/NPCs/Barks/` (21 sets, 73 lines) and 3 voiced nodes in `Data/NPCs/Shared/` = shared; a set in an NPC's folder belongs to the NPCs of that folder
- `Tools/Playtest/transcribe.py` (repo root) and its gitignored `.venv` -- faster-whisper, reused
- `Art/Sounds/humanoids/ElevenLabs_*.mp3` -- two real five-line recordings, with hand-cut clips to compare against

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Audio/NpcVoiceSO.cs` -- add the recording data to `VoiceClip` (plan `Unknown / Free / Paid`); on the voice, its ElevenLabs origin and an optional "cast for" NPC
- [x] `Scripts/Audio/SpokenTextRules.cs` -- comparison result: same, punctuation only, words changed
- [x] `Tools/Voices/recognise.py` (repo root) -- audio file → mono WAV + JSON of timed words, using the playtest environment
- [x] `Editor/Audio/Voices/` -- pure rules: needed lines per voice, line status, word alignment, cut points, trim and gain
- [x] `Editor/Audio/Voices/` -- script writer (text with delivery tags + JSON of line ids), importer, report as text, `VOICES.md` writer, window; all callable without the window
- [x] `Editor/Audio/Voices/` -- release check as a build preprocessor and menu item
- [x] `Data/Audio/Voices/*.asset` -- fill in the recording data of the 10 test clips: Free, `eleven_v4`, stability 50, similarity 75; and the origin of both voices (names and IDs in the ElevenLabs `research.md`, listening test)
- [x] `Assets/Tests/EditMode/` -- matrix cases on synthetic audio and word lists; needed lines, statuses, release rule; shipped-data check
- [x] Docs -- `Scripts/Audio/CLAUDE.md`, `Art/Sounds/CLAUDE.md` (recording workflow), `forged-idea.md` status

**Acceptance Criteria:**
- Given the two real recordings and a script of their five lines, when imported into a temporary voice, then each gives five clips whose start and end are within 0.1 s of the hand-cut ones, with no word cut off.
- Given the shipped assets, when the report runs, then each pool voice needs 84 lines: 4 recorded, 1 outdated, 79 missing, 5 Free; and 22 NPCs are listed as borrowing.
- Given the shipped assets, when `VOICES.md` is generated, then Wyatt and Sawyer show their ElevenLabs name and ID and all 25 voiced NPCs appear once, as owner or borrower.
- Given a voice cast for one NPC, when its last needed line is recorded, then the report says the NPC is ready to switch.
- Given the shipped Free clips, when a release build starts, then it stops before compiling and names them; a Development build continues.

## Design Notes

Measured on the two test files: 0.50–0.57 s between lines, up to 0.40 s inside a line. "Cut at the longest pauses" would fail on 84 lines. Local recognition got all 10 lines right, with word times.

Recognition only produces timed words. Alignment, cutting and levelling are C#, so EditMode tests cover them.

Clips live in `Art/Sounds/voices/<Voice>/`, imported Vorbis, Compressed In Memory: 24 voices decompressed would take about 360 MB. Recordings live in `Tools/Voices/recordings/<Voice>/<date>/`.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: new classes present, only the 3 known failures (`GoldLootTests` ×1, `LakeShoreTests` ×2), no `error CS`

**Manual checks:**
- Window: write a script, import a real recording, play a clip, "Keep" a review, read the report.
- Run the release check from the menu on the shipped data.

## Review Notes (2026-12-15)

Three independent reviews; nothing contradicted the approved intent, every finding kept was fixed in code:

- A skipped line took a word it shares with its neighbour, cutting it off that clip (18 of 84 lines). Starting a line now has a cost; tested by leaving out 1, 2 and 3 lines in a row at every place in the real script.
- A clip could hold a second line without a warning: split inside the sound even when the heard times run past it, and "sound without recognised words" is listed for review.
- Cut points drifted on 22.05 kHz files.
- Importing an older session replaced newer takes, could put Free over Paid, and undid *Keep*. Both are refused and named; *Keep* survives.
- The same recording can't go from Free to Paid by a wrong choice; the plan is asked again for each file.
- Origin (voice, model, settings) comes from the script, not from the voice asset at import time.
- A failure on one line restores its clip and the others continue; a wrong file leaves nothing behind.
- Orphans and clips no longer requested can be removed in the window (a Free one blocked releases with no way out).
- *Keep* after a delivery change levels the clip to the new delivery.
- Borrowers' own lines are listed, voiced nodes in an NPC's folder are counted, every import error reaches the window.

Loudness tolerance: a clip up to 0.5 dB under its target is not listed (not audible).

## Results

- Both real recordings: 5 of 5 lines. Edges within 0.03 s of the hand cuts were measured before the review fixes; after them the Wyatt file was imported again (5 of 5, nothing to review).
- 73 lines by Windows speech (5.6 min, 22.05 kHz): 72 imported, the misheard one named.
- A real release build stopped in the preprocess step and named the 10 Free clips (before the review fixes; the rule itself is unchanged). A Development build was only checked by unit test.
- EditMode: 3574 of 3577; the 3 failures are the known ones (`GoldLootTests` ×1, `LakeShoreTests` ×2).
- Window: drawn and its actions run from code; not clicked through by hand. Clips were measured, not listened to.

## Changed after delivery (2026-12-15, asked by the user)

- A voice can be shared by several NPCs. `NPCEntity._voice` is the only link: `NpcVoiceSO._castFor` and "ready to switch" are
  gone, and the window lists the NPCs of the selected voice. This replaces "voice cast for one NPC" in the rules above.
- A voice needs the shared lines its NPCs can say + the own lines of those that keep it; every shared line while no NPC uses it.
- `recognise.py` listens again to sound left without words (two lines of Hobb's recording had been skipped).

## Suggested Review Order

**Entry point**

- One recording in, one clip per line out; refuses before changing anything.
  [`VoiceRecordingImporter.cs:60`](../../Assets/_Game/Editor/Audio/Voices/VoiceRecordingImporter.cs#L60)

- Writes clips one by one; a failing line keeps its old clip.
  [`VoiceRecordingImporter.cs:197`](../../Assets/_Game/Editor/Audio/Voices/VoiceRecordingImporter.cs#L197)

- Which takes never replace another: older, or Free over Paid.
  [`VoiceRecordingImporter.cs:260`](../../Assets/_Game/Editor/Audio/Voices/VoiceRecordingImporter.cs#L260)

**Finding and cutting the lines**

- Starting a line costs a little, so skipped lines steal no words.
  [`VoiceWordAligner.cs:130`](../../Assets/_Game/Editor/Audio/Voices/VoiceWordAligner.cs#L130)

- Cuts at the quiet around the words, not at the longest pauses.
  [`VoiceCutter.cs:67`](../../Assets/_Game/Editor/Audio/Voices/VoiceCutter.cs#L67)

- Two lines without a pause: split at the quietest point.
  [`VoiceCutter.cs:175`](../../Assets/_Game/Editor/Audio/Voices/VoiceCutter.cs#L175)

- Flags a clip that may hold another line.
  [`VoiceCutter.cs:226`](../../Assets/_Game/Editor/Audio/Voices/VoiceCutter.cs#L226)

- One gain per clip, limited by its peak.
  [`VoiceCutter.cs:107`](../../Assets/_Game/Editor/Audio/Voices/VoiceCutter.cs#L107)

- Local speech recognition: only timed words come out.
  [`recognise.py:51`](../../Tools/Voices/recognise.py#L51)

**What each voice needs**

- Shared lines plus own lines; borrowers' own lines stay out.
  [`VoiceLineCatalog.cs:84`](../../Assets/_Game/Editor/Audio/Voices/VoiceLineCatalog.cs#L84)

- State of every line, orphans, borrowers, ready to switch.
  [`VoiceReport.cs:56`](../../Assets/_Game/Editor/Audio/Voices/VoiceReport.cs#L56)

- Accepts a review; levels again when the delivery changed.
  [`VoiceReport.cs:115`](../../Assets/_Game/Editor/Audio/Voices/VoiceReport.cs#L115)

**Release and origin**

- Stops a release build while any clip is not Paid.
  [`VoiceReleaseCheck.cs:25`](../../Assets/_Game/Editor/Audio/Voices/VoiceReleaseCheck.cs#L25)

- How each clip was made, plan included.
  [`NpcVoiceSO.cs:45`](../../Assets/_Game/ScriptableObjects/Audio/NpcVoiceSO.cs#L45)

- Generates VOICES.md: which ElevenLabs voice each voice comes from.
  [`VoicesListFile.cs:22`](../../Assets/_Game/Editor/Audio/Voices/VoicesListFile.cs#L22)

**Window, script and tests**

- The window; every action is callable without it.
  [`NpcVoicesWindow.cs:18`](../../Assets/_Game/Editor/Audio/Voices/NpcVoicesWindow.cs#L18)

- Text to paste in ElevenLabs, with acting tags.
  [`VoiceScript.cs:85`](../../Assets/_Game/Editor/Audio/Voices/VoiceScript.cs#L85)

- Leaves out lines at every place of the real script.
  [`VoiceRecordingCutTests.cs:120`](../../Assets/Tests/EditMode/VoiceRecordingCutTests.cs#L120)

- Rules for importing again.
  [`VoiceReportTests.cs:264`](../../Assets/Tests/EditMode/VoiceReportTests.cs#L264)
