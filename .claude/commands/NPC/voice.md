---
description: Give an NPC a voice — read its design, check whether an existing voice fits, else find candidates on ElevenLabs, create the voice asset, then propose to record its lines and link it
argument-hint: <NPC, e.g. "Cook"> [wishes, e.g. "rough, Scottish"] (empty = pick from the NPCs whose voice is only for now)
---

Your task is to cast a voice for one NPC. Order: design → existing voices → ElevenLabs candidates → voice asset → lines →
link. **Stop at every HALT.** Never end a casting with an NPC linked to a voice that has no clips for it.

You can't hear anything. Say so when it matters: the user judges voices by ear, you only compare descriptions and measures.

## Step 0 — Rules

Read in parallel:
- `Assets/_Game/Art/Sounds/CLAUDE.md` → *NPC voices* (recording workflow, naming, plans)
- `Assets/_Game/Data/NPCs/CLAUDE.md` → **Voice**
- `Assets/_Game/Art/Sounds/voices/VOICES.md` (every voice, who it sounds like, who uses it)

Hard rules:
- **Credits:** looking up voices and listening to their samples is free. Everything else spends the user's credits: show the
  price (`creative_generate_speech` with `estimate_only: true`) and the credits left (`account_get_usage`), then **ask, every
  time**. An approval covers that one generation only.
- **Never send a generation again to retry it**: it is charged again. Poll `creative_get_flow_run_status`. Always pass
  `generations_count: 1` (the default is 2, both charged) and reuse the same `flow_id` (an estimate creates one).
- A voice ID comes only from `creative_list_voices`, `VOICES.md` or the user, never from memory.
- ElevenLabs plan: `account_get_usage` → `tier`. On `free`, warn that the clips could never be released, and stop before
  generating.
- Unity actions run through MCP `execute_code`: `return Game.Editor.Audio.VoiceCasting.<Action>(...);`. Unity must be out of
  Play mode. If a call answers `success: false` with no message, it may still be running: check the result (files, report)
  instead of sending it again. The user may be using the NPC Voices window at the same time: don't interrupt an import.

## Step 1 — The NPC's design

1. From `$ARGUMENTS`, match a folder of `Assets/_Game/Data/NPCs/` (exact, then partial, also on the display name). None or
   several → list them and ask. Empty → list the NPCs in the *Used for now by* column of `VOICES.md` and ask.
2. Read its `CLAUDE.md` in full: age, traits, tone, quirks, background, sample line, where it stands, and who stands near it.
   Search `_bmad-output/narrative-design.md` for its name if the sheet is thin. If it has a portrait
   (`Tools/Blender/configs/heads/refs/<name>_front.png`), look at it.
3. Write a **voice brief** of 3 to 5 lines: sex, age, timbre, accent, manner, what it must be able to do (shout? threaten
   calmly? joke?). Mark each point *from the sheet* or *my guess*. Age or sex unknown → ask.
   The sheet's manner wins over the profession: Brossard never raises his voice, so a booming voice is wrong for him.

## Step 2 — Does an existing voice fit?

`return Game.Editor.Audio.VoiceCasting.Overview("<NPC>");` gives, for every voice, who it sounds like, its users and how many
lines it would still have to record for this NPC.

Judge each voice against the brief:
- **Sex and age must fit.** Then timbre, accent and manner.
- **Who already has it:** two NPCs who stand near each other, or share scenes, must not sound the same. Read the sheets of the
  voice's users for where they are. The pool voices (Wyatt, Sawyer) are for nameless NPCs: for a named one, they fit only as
  the user's choice.
- **Cost:** an existing voice usually plays the shared lines at once.

Give a verdict per voice in a small table (fits / could do / no, and why), then:
- One fits → recommend it and **HALT**: use it, or look on ElevenLabs anyway? Use it → Step 5.
- None fits → say why in one sentence and go on to Step 3.

## Step 3 — Candidates on ElevenLabs (free)

1. `creative_list_voices`, 3 or 4 searches in parallel, always with `languages: ["en"]`, `gender` and `age` (`young`,
   `middle_aged`, `old`). Vary `descriptives` (e.g. `rough`, `grumpy`, `husky`, `calm`, `wise`), `use_cases`
   (`characters_animation`, `narrative_story`) and `search` words from the brief ("weathered", "innkeeper"). The same voice
   can come back twice: compare IDs. Drop the voices `VOICES.md` already lists.
2. Keep **3 to 5**, as different from one another as the brief allows. For each: name, ID, age, accent, the description in a
   few words, why it fits, the risk, and its **`preview_url` as a link** (free to listen to).
   - Caricatures (pirate, dwarf, monster) rarely suit this game's grounded tone: say so if you list one.
   - A very calm voice may shout badly: shouts are about a third of the barks.
   - **Withdrawal:** a library voice can be withdrawn by its owner, and then no line can be added later. "Infinity" voices (∞)
     can't. The search doesn't show it: tell the user to check for the ∞ on the website. Voices named like "Wyatt - Seasoned
     Mentor" are often ElevenLabs' own, which is only a hint.
3. Nothing suitable → say so. Offer a wider search first, then a designed voice (`creative_design_voice`: spends credits, needs
   a description and a line of 100+ characters the user agrees on; ElevenLabs ranks designed voices below library ones).

**HALT:** the user listens and picks one, or asks for another search.

**Audition (offer it, recommended):** the NPC's own sample line plus one shout, e.g. `[shouting] Thief! Keep your fingers to
yourself!`, with `eleven_v4`, about 90 credits per voice. Estimate, ask, generate, poll, give the link. For up to 2 finalists.

## Step 4 — Create the voice

Name: `Voice_<Type><N>_<First name on ElevenLabs>`. Type = `Male`, `OldMale`, `YoungMale`, `Female`, `OldFemale`,
`YoungFemale`; N = the next free number of that type. Never an NPC's name: others may share the voice.

```csharp
return Game.Editor.Audio.VoiceCasting.Create("Voice_OldMale2_Name",
    "Man, old, British. Deep, rough, slow",          // who it sounds like, same form as the others
    "Name - Subtitle", "<voice id>", "Voice Library"); // "Voice Library (Infinity)" only if the user confirmed the ∞
```

It refuses an ElevenLabs voice that already has an asset: link the NPC to that one instead. The NPC isn't linked yet, so
nothing changes in the game.

## Step 5 — Propose the lines (HALT)

1. Run `Overview` again: lines to record for this NPC in the chosen voice, and its dialogue texts not voiced yet.
2. Count what each option needs, at about half a credit per character with its tags, and compare with the credits left:
   - **Barks only:** every line it can say outside its dialogue topics.
   - **Barks + dialogues:** also every dialogue text of its folder. A text changed later is muted until recorded again, so
     advise against it while the NPC's quests are still being written.
   - **Nothing now:** the voice asset stays ready, the NPC keeps its present voice.
3. An existing voice with nothing left to record → propose the link only (Step 7), free.
4. If the voice still has Free clips, say that they block a release and what recording them again would cost.

**HALT** for the choice.

## Step 6 — Record and import

1. Dialogues chosen → `VoiceCasting.VoiceDialogues("<NPC>")`. Then set the delivery of texts that aren't plain speech (`_delivery`:
   threat, shout, whisper), from their content and the sheet.
2. `VoiceCasting.WriteScript("<Voice>", "<NPC>")` → its first line is the session folder, the rest is the text to record.
3. `creative_generate_speech` with `estimate_only: true` on that exact text (40,000 characters at most). **HALT** with the real
   price and the credits left.
4. Generate (`eleven_v4`, `generations_count: 1`). Poll until it is complete (about 2 minutes for 80 lines). Download the MP3
   into a new empty scratchpad folder. Don't put links in the project: they expire.
5. Import as **Paid**, writing the answer to a file, because it outlives the reply (about 2 minutes):
   ```csharp
   var v = Game.Editor.Audio.VoiceCasting.Voice("<Voice>"); string o;
   try { o = Game.Editor.Audio.VoiceRecordingImporter.Import(v, "<session folder>", "<mp3>", Game.Audio.VoicePlan.Paid); }
   catch (System.Exception e) { o = "ERROR " + e.Message; }
   System.IO.File.WriteAllText("<scratchpad>/import.txt", o); return o;
   ```
   (`safety_checks: false`.) Wait for the file.
6. Lines not recognised: they are often in the recording all the same (see `Scripts/Audio/CLAUDE.md`, `recognise.py`). Look
   before proposing to record them again, and ask before paying for it.
7. Only if an NPC of this voice has a talking head (`HeadAppearanceSO` with a `_face`): `LipSyncBaker.Bake(v)` (about 1 minute
   for 90 clips). An import clears the lip sync of the lines it stores.

## Step 7 — Link and check

1. `VoiceCasting.Link("<NPC>", "<Voice>")`. It refuses while the NPC would be silent on some lines: fix that first. Pass
   `true` only if the user accepts the silent lines. It also updates `VOICES.md`. If the NPC has a talking head, run
   `LipSyncBaker.Bake(v)` on the linked voice even when nothing was recorded (it fills only the missing clips).
2. Update the NPC's `CLAUDE.md`: a **Voice** row in *Asset Reference* (voice, what is recorded, why it fits; see
   `TentMate/CLAUDE.md`), and remove any mention of a borrowed voice.
3. Run the EditMode tests `Tests.EditMode.VoiceReportTests` and `Tests.EditMode.NpcVoiceDataTests`, then reopen the scenes
   (a test run closes them).
4. Report: the voice and why, lines recorded, the *Review* clips to listen to (`Tools/Audio/NPC Voices` → **Keep**), credits
   spent and left, what wasn't checked (you heard nothing, and didn't play the game). Offer to commit, never commit unasked.
