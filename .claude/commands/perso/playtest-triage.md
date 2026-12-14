---
description: Transcribe a playtest session's voice notes (F8 in game) and file each remark as a typed markdown note in docs/Playtest/
argument-hint: "[session date or folder, default: every session with unfiled notes] [--model small|medium]"
---

Turn a playtest session recorded with the in-game **F8** key (`PlaytestNoteRecorder`, `Scripts/Debug/CLAUDE.md`) into
one markdown note per remark under `docs/Playtest/<date>/`. **This command never edits game code, never creates a spec
and never commits**: it files the notes, then reports.

Arguments: `$ARGUMENTS`. A date (`2026-12-14`) or a folder path picks one session; empty means every folder in
`PlaytestSessions/` that holds notes not yet filed (a session played past midnight spans two dated folders). `--model <size>` is passed to the transcriber (default `small`; `medium` is slower and better).

## Inputs

`PlaytestSessions/<yyyy-MM-dd>/` (project root, gitignored; in a development build it's under the game's
`persistentDataPath`, and the user gives the path). One note = up to four files sharing `note-NNN`:

| File | Content |
|---|---|
| `note-NNN.json` | Written at the first press and rewritten at the second. `PlaytestNoteContext`: `realTime` (the note's unique key), `scenes`, `hasPlayer` + `playerPosition` / `playerYaw`, `hasCamera` + `cameraPosition` / `cameraForward`, `gameTime`, `activeQuests` (`title`, `stepsDone` / `stepsTotal`), `focusPrompt` / `focusObject` (what the player aimed at), `dialogueNpc`, `menuOpen` + `menuTab` (the open menu screen: `GameMenu` for the Esc menu, a tab name such as `Inventory` / `QuestLog` / `Map`, empty for none; a note without `menuTab` is older and its `menuOpen` is the Esc menu only), `cursorUnlocked`, `recentLogs` (up to 10 warnings / errors logged since the previous note), `audioSeconds`, `audioPeak`, `micDevice`, `contextErrors` |
| `note-NNN.jpg` | Screenshot taken when recording started. Can be missing (Game view hidden in the editor, or the game stopped within the same frame) |
| `note-NNN.wav` | The voice clip. Absent when `audioSeconds` is 0: a double tap marks a spot, there was no microphone, or the game crashed or was stopped while recording (the JSON from the first press is all that's left) |
| `note-NNN.txt` | Transcript, written by step 2 |

Reading the JSON: JsonUtility writes missing strings as `""`, so an empty string means none. Positions are only
real when `hasPlayer` / `hasCamera` is true: otherwise leave them out. `audioPeak` under 0.001 means the microphone
delivered silence (Windows microphone privacy, wrong default device): say so in the note. `contextErrors` lists
lookups that failed: their fields are empty, not false.

## Steps

### 1 — Pick the session

Resolve the folder(s) and list their notes by number (any `note-NNN.*` file). For each folder, read the `recorded:`
frontmatter of the notes in `docs/Playtest/<date>/`: a note whose JSON `realTime` is already there is filed, **skip
it** (a rerun only adds new notes). Match on `realTime`, not on the number: numbering restarts at 001 when the user
has deleted a session folder and plays again the same day. Nothing left to file → say so and stop.

### 2 — Transcribe

```bash
# once, if Tools/Playtest/.venv is missing (gitignored):
uv venv --python 3.12 Tools/Playtest/.venv
uv pip install --python Tools/Playtest/.venv/Scripts/python.exe faster-whisper
# then:
Tools/Playtest/.venv/Scripts/python.exe Tools/Playtest/transcribe.py ["<session folder>"] [--model medium]
```

Runs on the CPU, nothing is uploaded. The first run downloads the model (~460 MB for `small`) into the Hugging Face
cache. Without a folder it scans every session in `PlaytestSessions/` (a session past midnight spans two dated
folders) and only transcribes clips without a `.txt`. Don't use `uv run --with faster-whisper`: its throwaway
environment fails about one run in three here ("os error -2147024786"). The script decodes the WAV itself
(faster-whisper's PyAV decoder broke on a newer `av` release). The user speaks French or English: keep the transcript
as spoken. An empty `.txt` means no speech was detected: treat the note like a marker (screenshot and context only). A
`.wav` left without `.txt` failed (the script printed why): rerun once, then file the note as `unclear` and say so.

### 3 — Read each note

For every note not yet filed: read the `.txt`, the `.json`, and **look at the `.jpg`** (Read tool) when it exists. The screenshot and
the context often say what the words leave out ("this door" = `focusObject`). Then:

- **Split** a clip holding several unrelated remarks into one note per remark (`007a`, `007b`, sharing the screenshot).
- **Type** each remark:
  - `bug`: something works wrong or breaks (also any `recentLogs` error the user reacts to).
  - `improvement`: an existing feature should work, read or feel better (tuning, UX, clarity, art, audio).
  - `suggestion`: a concrete new feature or content request.
  - `idea`: open-ended, "pour plus tard", "à explorer", or something that needs a design session first.
  - `unclear`: the transcript is garbled, or it's a marker with no audio and nothing on screen makes the point clear.
    Never guess an `unclear` note into a type.
- **System**: one scope from `.claude/rules/git-conventions.md` (`combat`, `ai`, `ui`, `world`, `quest`, `npc`,
  `scenes`, `assets`…).

### 4 — Write the notes

Copy `note-NNN.jpg` to `docs/Playtest/<date>/NNN.jpg`, then write `docs/Playtest/<date>/NNN-<kebab-slug>.md`. If
`NNN.jpg` or an `NNN-*.md` there belongs to another recording (different `recorded:`), name this one `NNN-2` (then
`NNN-3`). With no screenshot, leave the image line out.

```markdown
---
note: 7
session: 2026-12-14
recorded: 2026-12-14T15:42:07
type: bug
system: world
status: open
title: Warehouse door won't open while crouched
---

# Warehouse door won't open while crouched

![screenshot](007.jpg)

**Summary:** 1–3 sentences in English: what is wrong or wanted, as the user meant it.

**Transcript (fr):**
> the words as transcribed, unedited

**Context:** Day 2, 14:30 · StartingTown · player (412.3, 38.1, 905.7) facing 135° · aiming at `Door_Warehouse`
("Open") · no dialogue · menu closed · quests: Workers' Ration (1/3) · audio 4.2 s

**Warnings / errors since the previous note:** only when `recentLogs` has entries, one line each (`at`, `type`,
`message`). They are not necessarily about this remark: link one only when the words or the screenshot point to it.

**Where to look:** only for `bug` / `improvement`, and only what you can name with confidence (a folder CLAUDE.md, a
component on the focused object). Omit the line otherwise.
```

Status lifecycle (the user or later sessions update it): `open` → `planned` (add `spec:` with the spec file name) →
`done` or `dropped` (add one line why). `perso:what-next` reads the `open` notes.

**Ideas** are also added to `docs/IDEAS.md` (root `CLAUDE.md` rule): one entry with its template, under the matching
domain, `Status: brut`, whose **Idea** line ends with a link to the note (`docs/Playtest/<date>/NNN-<slug>.md`).

### 5 — Session index

Write or update `docs/Playtest/<date>/README.md`: one line on the session (date, note count, total audio), then a
table `# | Type | System | Title | Status` linking each note, sorted by number.

### 6 — Report

Tell the user: counts per type, the list of `bug` titles, and every `unclear` note with its screenshot path, what you
heard and a precise question ("note 012: the transcript says '…' and you were aiming at the forge; is the bellows
sound missing, or is it too loud?"). Update those notes when they answer. Suggest what to pick up first (a bug for
`gds-quick-dev`), and suggest `perso:commit` for `docs/Playtest/`. Leave `PlaytestSessions/` as it is: the user deletes
old sessions.
