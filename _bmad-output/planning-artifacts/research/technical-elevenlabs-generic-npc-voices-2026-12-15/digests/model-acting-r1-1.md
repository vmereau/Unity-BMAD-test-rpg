# Digest: Model and acting quality (round 1)

Format: claim | source URL | publisher | pub date | accessed | confidence | class.
All rows accessed 2026-12-15. ElevenLabs docs pages are undated unless stated; "live docs" = read today as `.md`.

## Findings

### 1. Models

- **Eleven v4 exists and is live.** Launched 2026-09-28 with Eleven v4 Turbo. Ids `eleven_v4`, `eleven_v4_turbo`. "Eleven v4 and Eleven v4 Turbo are now available." | https://elevenlabs.io/docs/changelog (entry September 28, 2026); https://elevenlabs.io/blog/eleven-v4 (Sep 28, 2026, updated Nov 23, 2026) | ElevenLabs | 2026-09-28 | 2026-12-15 | high | version
- No alpha or beta label on v4 in the pages read. It is "our latest and most advanced Text to Speech model"; "Eleven v4 is a net upgrade over Eleven v3, delivering better results in almost every case." | https://elevenlabs.io/docs/overview/capabilities/text-to-speech/eleven-v4 | ElevenLabs | undated, live docs | 2026-12-15 | high | version
- v4 can change under you: "Eleven v4 is under active, continuous development... its behavior may shift over time". Finish and archive a voice's set rather than adding lines months later. | same page | ElevenLabs | undated | 2026-12-15 | high (quote), medium (advice is inference) | version
- Model list | https://elevenlabs.io/docs/overview/models | ElevenLabs | undated, live docs | 2026-12-15 | high | version

| Model id | Status in live docs | Recommended for |
|---|---|---|
| `eleven_v4` | current flagship | "Character Voiceovers: Ideal for gaming and animation", emotional dialogue, audiobooks |
| `eleven_v4_turbo` | current, real-time variant | agents, interactive characters |
| `eleven_v3` | "previous generation", still served; docs recommend switching to v4 | expressive dialogue |
| `eleven_v3_conversational` | previous generation, real-time | agents |
| `eleven_multilingual_v2` | "previous generation", still the API default `model_id` | "Stable Quality", "Most stable on long-form generations" |
| `eleven_flash_v2_5` / `eleven_flash_v2` | current, fast, half price per character | real-time, bulk |
| `eleven_turbo_v2_5` / `eleven_turbo_v2` | deprecated | use Flash |
| `eleven_ttv_v3`, `eleven_multilingual_ttv_v2` | voice design models (text to voice) | creating a voice, not speaking lines |

- Official quality pick: "Use `eleven_v4` or `eleven_multilingual_v2`". | same page, model selection guide | ElevenLabs | undated | 2026-12-15 | high | version
- **Voice Design warning, directly relevant to custom generic voices:** "Voice Design voices work with Eleven v4, but they may not be as performative or sound as good as with earlier models." | https://elevenlabs.io/docs/overview/capabilities/text-to-speech/eleven-v4 (FAQ) | ElevenLabs | undated | 2026-12-15 | high | quality
- **Default voices are about to disappear:** "All our Default voices will expire on December 31, 2026, and they will no longer be accessible after this date." They are being replaced by "Infinity" voices kept in the Voice Library. | https://elevenlabs.io/docs/overview/capabilities/voices | ElevenLabs | undated | 2026-12-15 | high | version
- v4 in the same language keeps the voice's accent ("preserved exactly as before"). It also reproduces flaws of the source (clipping, plosives, loudness jumps). | eleven-v4 page | ElevenLabs | undated | 2026-12-15 | high | quality

### 2. Consistency between takes

- Not deterministic by design: "The models are nondeterministic. For consistency, use the optional seed parameter, though subtle differences may still occur." API text: "Determinism is not guaranteed." | https://elevenlabs.io/docs/overview/capabilities/text-to-speech ; https://elevenlabs.io/docs/api-reference/text-to-speech/convert | ElevenLabs | undated | 2026-12-15 | high | capability
- Real-world seed test on v4, 2-word line: "Turn five." cut twice at seed 1 and once at seed 2 gave "three byte-different files that the maintainer heard as identical". So a seed neither guarantees the same take back nor guarantees a new one; the saved file is the only copy of an approved take. | https://github.com/iracedeck/iracedeck/pull/1712 | iRaceDeck (open-source project, 9,517 short clips shipped on v4) | 2026-11-16 | 2026-12-15 | high for what they report (one line, one voice) | quality
- **v4 has only two voice settings: Stability and Similarity** (plus Clone Strength for professional clones). "Style and Speed sliders are not available in Eleven v4, and SSML is not supported." iRaceDeck confirmed `speed` 0.7 and 1.2 give identical lengths on v4. | eleven-v4 page; https://github.com/iracedeck/iracedeck/blob/master/docs/superpowers/specs/2026-11-06-issue-1643-default-engineer-new-model.md | ElevenLabs; iRaceDeck | undated; 2026-11 | 2026-12-15 | high | capability
- Stability: lower = "more expressive, varied delivery"; higher = closer to "a fixed baseline". Similarity: higher = closer to the reference, at some cost in naturalness. The Flows node offers the full 0 to 100% stability range for v4. Defaults 0.5 / 0.75. | eleven-v4 page; changelog November 9, 2026; API reference | ElevenLabs | 2026-11-09 (range) | 2026-12-15 | high | capability
- v3: named modes Creative ("More emotional and expressive, but prone to hallucinations"), Natural, Robust ("Highly stable, but less responsive to directional prompts"). Similarity, Speaker Boost and Speed are not available on v3 (one help page says Speed works on all models). The mode names come from an October 2025 snapshot; the live best-practices page no longer has them. | https://web.archive.org/web/20251017011110/https://elevenlabs.io/docs/best-practices/prompting/eleven-v3 ; https://elevenlabs.io/docs/eleven-creative/playground/text-to-speech | ElevenLabs | snapshot 2025-10-17; undated | 2026-12-15 | high | capability
- v2 family: Stability, Similarity, Style ("we recommend keeping this setting at 0 at all times"), Speaker Boost ("rather subtle"), Speed 0.7 to 1.2. | playground text-to-speech page | ElevenLabs | undated | 2026-12-15 | high | capability
- Vendor claim: v4 "preserves speaker identity more reliably across generations, dialogue, narration, and regenerated lines". | https://elevenlabs.io/blog/eleven-v4 (read through a summariser) | ElevenLabs | 2026-09-28 | 2026-12-15 | medium (vendor) | quality
- Practitioner support: iRaceDeck's two packs (about 4,700 clips each, same speaker) were approved in game on v4 at `{stability 0.5, similarity_boost 0.75}`. Two other speakers were generated in full first; one was rejected in game, one set aside for another voice. Voice choice was the real variable, as the docs also say ("Voice selection is most important, followed by Model selection, and then model Settings"). | iRaceDeck spec above; playground page | iRaceDeck; ElevenLabs | 2026-11; undated | 2026-12-15 | medium-high | quality

### 3. Acting

- Audio tags work only on the v4 and v3 families ("The same tags work with both models"). Other models rely on context and punctuation. One project on Multilingual v2 had the character "actually saying 'pause' and 'whispers'". | https://elevenlabs.io/docs/help-center/product/core-capabilities/text-to-speech/how-do-audio-tags-work-with-eleven-v3-and-v4 ; https://github.com/comfybear71/deck/pull/228 | ElevenLabs; project PR | undated; 2026-09-30 | 2026-12-15 | high | capability
- Documented tags: `[whispers]` / `[whispering]`, `[shouts]` / `[shouting]`, `[laughs]`, `[laughs harder]`, `[starts laughing]`, `[sighs]`, `[exhales]`, `[angry]`, `[annoyed]`, `[nervously]`, `[panicking]`, `[clears throat]`, `[gulps]`. Tags are natural language, combinable, not an enum: `[Quietly, with controlled fear]`, `[annoyed] [under his breath]`. | https://elevenlabs.io/docs/overview/capabilities/text-to-speech/best-practices ; https://elevenlabs.io/docs/overview/capabilities/text-to-dialogue | ElevenLabs | undated | 2026-12-15 | high | capability
- **Shouting depends on the voice.** v4: "a voice that has never shouted should still be able to follow `[shouting]`. However, it might be less reliable, and the result may not be optimal." v3 (2025): "Don't expect a whispering voice to suddenly shout with a [shout] tag." | best-practices page; 2025 snapshot above | ElevenLabs | undated; 2025-10 | 2026-12-15 | high | quality
- Other v3/v4 controls: CAPITALS raise emphasis, ellipses add pause and weight, standard punctuation sets the rhythm. | best-practices | ElevenLabs | undated | 2026-12-15 | high | capability
- v4 trap: "a tag can occasionally be interpreted as a request for a sound effect rather than a delivery instruction". Write tags that describe the voice, e.g. `[low, gravelly voice]`. | best-practices | ElevenLabs | undated | 2026-12-15 | high | quality
- v2/Flash context trick: "he shouted angrily" style text steers emotion, but "the model will still speak out the emotional delivery guides" and they must be cut afterwards. | best-practices | ElevenLabs | undated | 2026-12-15 | high | workflow
- Voice type matters: pre-made or voice-designed voices "tend to be more tempered and less emotional, while a cloned voice tends to exhibit a wider emotional range". | https://elevenlabs.io/docs/help-center/troubleshooting/why-is-my-voice-monotonous-too-chaotic-doesnt-sound-similar-etc | ElevenLabs | undated, probably predates v4 | 2026-12-15 | medium | quality

### 4. Very short lines

- Official warning, **v3 alpha era**: "Very short prompts are more likely to cause inconsistent outputs. We encourage you to experiment with prompts greater than 250 characters." Absent from today's docs for v3 and v4. | 2025 snapshot above; live best-practices page | ElevenLabs | 2025-10-17 | 2026-12-15 | high that it was said and later dropped; whether the behaviour is fixed is unproven | quality
- **v4 is used in real projects for 1 to 6 word clips:** iRaceDeck (9,517 race-engineer callouts, many of them fragments) and FLIP (156 single words and letter names such as "Cat!", "Zee!", then 203 short lines). Neither documents hallucinated extra words. FLIP voices single words capitalised with "!" and re-took the letter A by respelling it "Eigh!". | https://github.com/iracedeck/iracedeck/pull/1712 ; https://github.com/kadmon76/flip/pull/73 , /pull/82 , /pull/92 , /pull/96 | project PRs | 2026-10-21 to 2026-11-16 | 2026-12-15 | medium-high (neutral or playful delivery, not shouting) | quality
- v3 also used for game barks: 22 barks (YoobaLand) and 45 hero barks with a direction tag each (a Unity game). Listening results not documented. | https://github.com/jgriffith3433/YoobaLand/pull/483 ; https://github.com/jgriffith3433/sickofitgame-unity/pull/458 | project PRs | 2026-11-08; 2026-11-14 | 2026-12-15 | medium | workflow
- **Do not use `next_text` on v4:** "v4 truncates a clip that has one mid-sound". Measured: 40 of 40 clips with `next_text` had zero trailing silence and 30 of 40 were still at speech level in their last 10 ms, against 0 of 40 without. Held on two speakers. | iRaceDeck spec above | iRaceDeck | 2026-11-15 | 2026-12-15 | high (measured, single project) | quality
- Sending both neighbours' text also causes tail noise: "ElevenLabs often ends a line with up to a second of low rumble after the last word (nothing above 300 Hz, about -55 dBFS)". Long pause after the last word on 44 of 59 lines with both, 7 of 59 with neither. Model not stated; Chinese narration. | https://github.com/heptameta/heptabase-explainer-studio/pull/14 | project PR | 2026-10-16 | 2026-12-15 | medium | quality
- A standalone callout needs no conditioning: iRaceDeck gives `previous_request_ids` only to clips that are joined to others. | https://github.com/iracedeck/iracedeck/blob/master/packages/audio-assets/CLAUDE.md | iRaceDeck | 2026-11-16 | 2026-12-15 | medium | workflow
- Punctuation that triggers hesitation noises: hyphens, dashes, ellipses, colons and semicolons are read "as a pause and often fills it with a hesitation sound ('ahhmm…')". They write a full stop instead. | same file | iRaceDeck | 2026 (rule #1518, set before the move to v4) | 2026-12-15 | medium | quality
- Request stitching is not available on `eleven_v3`; docs examples show `previous_request_ids` with `eleven_v4`. | https://elevenlabs.io/docs/eleven-api/guides/how-to/text-to-speech/request-stitching | ElevenLabs | undated | 2026-12-15 | high | capability

### 5. Grunts and effort sounds

- TTS route: non-verbal reaction tags (`[laughs]`, `[sighs]`, `[gulps]`, `[wheezing]`, `[groaning]`, `[frustrated sigh]`) on v3/v4. No documented tag for pain, hit or exertion grunts. Advantage: keeps the character's voice (inference). | best-practices; text-to-dialogue pages | ElevenLabs | undated | 2026-12-15 | high | capability
- Sound Effects route: current model SFX v3 `eleven_text_to_sound_v3`, available to every workspace since the 2026-11-02 changelog entry, with "better vocal and musical sounds" than v2. `eleven_text_to_sound_v2` is removed on 2027-03-01 but remains the API default, so set the id. 0.1 to 30 s, 40 credits per second when the duration is set, MP3 or WAV 48 kHz. | https://elevenlabs.io/docs/overview/capabilities/sound-effects ; changelog November 2, 2026; models page | ElevenLabs | 2026-11-02 | 2026-12-15 | high | capability
- The Sound Effects page describes a text prompt only, with no voice selection, so a grunt would not match `male_voice_1`. ElevenLabs also lists ready-made grunt, pain and hurt clips (search listing, page not read). | sound-effects page; https://elevenlabs.io/sound-effects/grunt | ElevenLabs | undated | 2026-12-15 | medium (voice mismatch is inference) | capability
- Third route: Voice Changer v2 (`eleven_voice_changer_v2`) "Converts recorded speech or singing into another voice, keeping the original timing and emotion": record your own shout or grunt, convert it into the character voice. Only speech and singing are documented, not grunts. | models page | ElevenLabs | undated | 2026-12-15 | high (feature), low (grunts) | capability

## Contradictions between sources

- SSML breaks on v4: docs say "SSML is not supported"; iRaceDeck found v4 does act on `<break>` but stretches it (0.3 s came out about 0.41 s).
- v4 quality: docs call it better "in almost every case"; the same page says Voice Design voices may sound worse on v4 than on earlier models.
- v4 access: the launch changelog and models page point to the Text to Dialogue API; the help center and API examples say plain Create speech works with `eleven_v4`. FLIP's script uses Create speech with v4.
- The playground page "strongly recommends" English-only models for English output, which conflicts with the v4 recommendation; that paragraph looks like leftover text.

## Leads worth chasing

- Small A/B on the real barks: same Voice Design voice on `eleven_v4` against `eleven_v3`, tags `[shouting]` and `[whispering]`, stability 0.3 and 0.5. This answers the Voice Design caveat, which no source quantifies.
- Infinity voices: which ones shout well, and whether the Free plan can reach them (Library voices are blocked through the API on Free).
- iRaceDeck issue #1714 (trim keeps the whole tail when the last 10 ms carries a click).

## Looked for and could not find

- First-hand reports about shouting quality or loudness on v4 or v3 (searches returned ElevenLabs marketing and resellers). No Reddit threads surfaced.
- Any measured rate of extra or hallucinated words on 1 to 6 word prompts on v4.
- Any official v4 guidance on minimum prompt length.
- Evidence for or against the trick of several barks in one request then cutting. The two v4 projects found generate one file per clip.
