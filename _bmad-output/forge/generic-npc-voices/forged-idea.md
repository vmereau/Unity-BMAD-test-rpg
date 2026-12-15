# NPC voices: barks and shared dialogue lines

Input for `gds-quick-dev`. Vendor facts: `_bmad-output/planning-artifacts/research/technical-elevenlabs-generic-npc-voices-2026-12-15/research.md`.

## Decided

- **Scope:** shared lines only: all barks, plus shared lines in the dialogue window (theft scolds, `TheftReturn`, brush-offs). Character topics are voiced NPC by NPC, in the same voice: Old Hobb first (done 2026-12-15, Finley, Starter plan).
- **Voices:** every named NPC (22) gets a dedicated voice. Nameless NPCs use the pool: `male_voice_1` = Wyatt, `male_voice_2` = Sawyer.
- **Until cast,** a named NPC borrows a pool voice, marked temporary. It switches only when its dedicated bark set is complete.
- **Voices can be shared (decided 2026-12-15):** the NPC is linked to a voice, never the reverse, so another old man can use Hobb's voice for the barks while Hobb keeps his own lines in it. A dedicated voice per named NPC is no longer a rule.
- **Assignment:** a field set by hand on `NPCEntity`. No random pick: one asset is one person.
- **Recording:** every bark once per voice.
- **Text:** a character can have its own set for any bark; where absent, the shared text in its own voice. Knockout, friendly, hostile and defend barks are global in `CombatConfigSO` today and must become overridable.
- **No clip in the NPC's own voice:** subtitle only plus a console warning (once per line and voice per session). Never another voice's clip.
- **Text changed after recording:** punctuation or capitals only = keep playing, list for review. Any word = mute, list for regeneration.
- **Several NPCs at once:** nearest first, two more 0.3–0.8 s apart, three at most; the rest get no voice or subtitle. Never the same clip twice in a burst. The subtitle appears with its voice.
- **Playback:** 3D, follows the speaker (`SfxPlayer` does not). The subtitle lasts at least as long as the clip. A hit, knockout or replacing line cuts it. Shouts carry farther than whispers.
- **Options:** voices have their own volume slider; at zero the game plays with subtitles only.
- **Release:** licensed ElevenLabs voices made on a paid plan, declared on Steam. Each clip records its plan; a release check fails while a Free clip remains.

## Needed for this to work

- A stable id per line: `BarkSetSO` is a plain string array, so a clip tied to list position breaks on reorder.
- A delivery per line (shout, threat, whisper, plain), with loudness levelled per delivery.
- Clips tied to line + voice, not to ElevenLabs.
- A report of missing, outdated, borrowed and Free clips; it is the generation list.

## Order

1. **Done 2026-12-15** (`bark-lines.md`). Text pass: 73 shared barks, own lines for Voss and Ketch (their sheets contradict the shared ones), and "Brann says you're not to be dealt with", which Brann can say himself.
2. **Done 2026-12-15.** Runtime: `spec-npc-voice-system.md`. Clip import, report, release check and voice list: `spec-voice-clip-tools.md` (`Tools/Audio/NPC Voices`).
3. Wyatt and Sawyer on Free, through the website (Free blocks library voices in the API), about 7,800 credits for one take (84 lines each: the barks, 3 theft lines, 8 arrival guard lines).
4. Playtest in the camp.
5. Paid plan: regenerate both, then cast the 22 through MCP; bulk recording by script.

## Rejected

- One shared pool for everyone: named characters need their own voice.
- Voicing character topics now: quest text still changes and a take can't be reproduced.
- Borrowing another voice for one missing clip: a character would speak with two voices.
- Real actors: out of scope; clips stay replaceable.

## Still open

- Are there enough distinct Infinity voices that can shout for 22 characters (ages 19 to 60s)? Not checked.
- Player reaction to AI voices on named characters: accepted risk, size unknown.
