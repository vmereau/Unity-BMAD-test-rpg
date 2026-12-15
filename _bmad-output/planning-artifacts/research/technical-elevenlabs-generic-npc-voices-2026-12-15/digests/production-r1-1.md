# Digest: Batch production (round 1)

Format: claim | source URL | publisher | pub date | accessed | confidence | class.
All rows accessed 2026-12-15. ElevenLabs docs pages are undated unless stated; "live docs" = read today as `.md`.

## Findings

### 1. API text to speech

- Endpoint `POST /v1/text-to-speech/{voice_id}`. Body: `text`, `model_id` (default `eleven_multilingual_v2`, so always set it), `voice_settings`, `seed`, `language_code`, `previous_text` / `next_text`, `previous_request_ids` / `next_request_ids` (max 3), `pronunciation_dictionary_locators`, `apply_text_normalization`, `audio_effects`. Query: `output_format`. | https://elevenlabs.io/docs/api-reference/text-to-speech/convert | ElevenLabs | undated, live docs | 2026-12-15 | high | capability
- **Formats by plan, exact text:** "MP3 with 192kbps bitrate requires you to be subscribed to Creator tier or above. PCM and WAV formats with 44.1kHz sample rate requires you to be subscribed to Pro tier or above." Default `mp3_44100_128`. | same page | ElevenLabs | undated | 2026-12-15 | high | limit
- Other allowed values carry no stated plan gate: `wav_16000` to `wav_32000`, `wav_48000`, `pcm_24000`, `pcm_48000`, `opus_48000_32` to `_192`. Whether 48 kHz WAV works below Pro is not documented. | same page | ElevenLabs | undated | 2026-12-15 | high (list), low (48 kHz access) | limit
- `audio_effects` (filter preset, distance, reverb, noise, pan) does not change the cost; reverb or pan makes the file stereo. | https://elevenlabs.io/docs/overview/capabilities/text-to-speech | ElevenLabs | undated | 2026-12-15 | high | capability
- **Concurrency, TTS:** Free 2 (Flash 4), Starter 3 (6), Creator 5 (10), Pro 10 (20), Scale and Business 15 (30). The limit is on simultaneous requests; over it, 429 `too_many_concurrent_requests`. A `system_busy` 429 should be retried. Two parallel requests are enough for 300 short clips (inference). | https://elevenlabs.io/docs/overview/models (Concurrency and priority) ; https://elevenlabs.io/docs/help-center/technical/api-error-code-429 | ElevenLabs | undated | 2026-12-15 | high | limit
- **Free can use the API**, with these limits:
  - 10,000 characters per month on v4, v3 and Multilingual v2 (20,000 on the Flash class). | https://elevenlabs.io/pricing/api (read through a summariser) | ElevenLabs | undated | 2026-12-15 | medium-high | pricing
  - "Voice Library voices are not available via the API to free tier users." | https://elevenlabs.io/docs/overview/capabilities/voices | ElevenLabs | undated | 2026-12-15 | high | limit
  - Default voices, the usual Free fallback: "All our Default voices will expire on December 31, 2026, and they will no longer be accessible after this date." | same page | ElevenLabs | undated | 2026-12-15 | high | limit
  - VPN, proxy or shared IP can disable it: "Unusual activity detected. Free Tier usage disabled." "All paid subscriptions are immune to this error as it is only triggered on free tiers." "there is nothing we can do once the account has been flagged." | https://elevenlabs.io/docs/help-center/account/general/what-does-unusual-activity-detected-free-tier-usage-disabled-if-you-are-using-proxy-vpn-you-might-need-to-purchase-a-paid-plan-to-not-trigger-our-abuse-detectors-mean | ElevenLabs | undated | 2026-12-15 | high | limit
  - "commercial usage rights are only available with paid plans." Clips made on Free are prototypes only (the rights dimension should confirm the detail). | text-to-speech overview FAQ | ElevenLabs | undated | 2026-12-15 | high | rights
- API price: $0.08 per 1,000 characters for v4, v3 and Multilingual v2; $0.04 for Flash. Plans: Free 10k, Starter $6 / 75k, Creator $22 / 275k, Pro $99 / 1.238M v4 characters per month. | https://elevenlabs.io/pricing/api (summariser) | ElevenLabs | undated | 2026-12-15 | medium-high | pricing
- Scale check (my arithmetic, assumes about 30 characters per clip including a tag): 300 clips = about 9,000 characters per full pass. One pass nearly fills a Free month; three takes of everything (about 27,000) fit in Starter's 75,000. Whether tags count as characters was not checked. | derived | - | - | 2026-12-15 | medium | pricing
- Real spend: FLIP measured "About one credit per character on Eleven v4"; a later batch "came in at about a third of its estimate". 45 hero barks on v3 cost about $0.52. | https://github.com/kadmon76/flip (`tools/voices.py`, PR #95); https://github.com/jgriffith3433/sickofitgame-unity/pull/458 | project code and PRs | 2026-10 / 2026-11 | 2026-12-15 | medium | pricing

### 2. ElevenLabs MCP server

- **The local open-source server is retired.** `github.com/elevenlabs/elevenlabs-mcp` is archived, last push 2026-08-20. README: "This local MCP server is deprecated in favor of the ElevenLabs hosted MCP server." "This repository is no longer actively maintained." Older tutorials (`uvx elevenlabs-mcp` with an API key) point at it. | https://github.com/elevenlabs/elevenlabs-mcp | ElevenLabs | 2026-08-20 | 2026-12-15 | high | version
- Its `text_to_speech` tool took `model_id` and `output_format` and wrote local files, but no `seed`. | https://raw.githubusercontent.com/elevenlabs/elevenlabs-mcp/main/elevenlabs_mcp/server.py | ElevenLabs | 2026-08 | 2026-12-15 | high | capability
- **Official replacement is hosted, OAuth, nothing to install:** `https://api.elevenlabs.io/v1/mcp` (everything) or `https://api.elevenlabs.io/v1/mcp-creative` (creative tools only). No API key in the client; it spends the workspace's credits. | https://elevenlabs.io/docs/eleven-api/resources/mcp-server ; https://elevenlabs.io/docs/eleven-creative/mcp | ElevenLabs | undated, live docs | 2026-12-15 | high | capability
- Useful tools: `creative_generate_speech`, `creative_list_voices`, `creative_design_voice`, `creative_get_voice_design_previews`, `creative_save_designed_voice`, `creative_generate_in_flow` (sound effects, music), `creative_get_model_schema`. Voice design, speech and sound effects are all covered. | https://elevenlabs.io/docs/eleven-creative/mcp | ElevenLabs | undated | 2026-12-15 | high | capability
- Limits for batches: "Speech returns two takes of each line"; results land on a Flow canvas as links that "expire after about two hours", not as files on disk; "Each retry starts and charges a new generation"; "Go, Starter, and Creator plans are limited to 1,000 generations per user within a rolling 24-hour window" (Free not mentioned; "Regular text to speech through the standard TTS API is unaffected"). | both MCP pages | ElevenLabs | undated | 2026-12-15 | high | limit
- Seed, output format and model choice for `creative_generate_speech` are not documented on the pages read; `creative_get_model_schema` should show them after connecting. | eleven-creative/mcp | ElevenLabs | undated | 2026-12-15 | high (that it is undocumented) | capability
- Judgement: use the MCP to design and audition voices and try lines; use a small script on the API for the 300-clip batch (named files, manifest, re-runs). | inference from the limits above | - | - | 2026-12-15 | medium | workflow
- Official CLI exists and is active: v1.17.0 listed in the December 7, 2026 changelog; its `say` command defaults to `eleven_v4`; its notes say "free plans can use premade voices but not Voice Library voices". Official SDKs in Python, JavaScript, C# and others. | https://elevenlabs.io/docs/changelog | ElevenLabs | 2026-10 to 2026-12 | 2026-12-15 | high | capability

### 3. Web app routes

- Text to Speech playground: one generation at a time; History downloads as MP3 or WAV, with FLAC, M4A and higher MP3 bitrates under Advanced. No plan condition is stated there. | https://elevenlabs.io/docs/eleven-creative/playground/text-to-speech | ElevenLabs | undated | 2026-12-15 | medium (true source quality below Pro not stated) | capability
- **Studio**: on all plans including Free; imports EPUB, PDF, DOCX, TXT, HTML, URL (no CSV). Export is per chapter or whole project, or a ZIP with one file per chapter; no one-file-per-line export is described. Free, Starter and Creator: "128 kbps MP3, or WAV converted from 128 kbps source". Pro and up: "16-bit, 44.1 kHz WAV". | https://elevenlabs.io/docs/eleven-creative/products/studio ; help-center Studio pages | ElevenLabs | undated | 2026-12-15 | high (per-line absence inferred) | limit
- Workaround, untested: one chapter per bark in Studio, then the chapter ZIP. | inference | - | - | 2026-12-15 | low | workflow
- Voiceover Studio accepts a CSV script: "speaker name and line, or speaker name, line, start time and end time". It is a long-form timeline tool, not a clip exporter. | https://elevenlabs.io/docs/eleven-creative/audio-tools/voiceover-studio | ElevenLabs | undated | 2026-12-15 | medium | capability
- Flows: canvas with reusable templates; a flow published as a template can be run through the API with input values. Not a line-list tool. | https://elevenlabs.io/docs/eleven-creative/products/flows ; https://elevenlabs.io/docs/help-center/product/flows-image-video/flows/is-there-an-api-for-flows | ElevenLabs | undated | 2026-12-15 | medium | capability
- Studio API: "only available upon request", contact sales. | https://elevenlabs.io/docs/api-reference/studio-api-information | ElevenLabs | undated | 2026-12-15 | high | limit

### 4. Free regenerations

- **Yes, web only.** "Free regenerations are only available in Text to Speech via the website. They are not available via the API." Conditions: two, same prompt, voice and model (sliders may change), first generation under two hours old, page not refreshed. | https://elevenlabs.io/docs/help-center/product/core-capabilities/text-to-speech/is-there-a-way-to-preview-audio-without-losing-quota-before-downloading | ElevenLabs | undated | 2026-12-15 | high | pricing
- v3 in the web app differs: each click gives "two alternative outputs, but you're only charged for one", and every click is charged. The v4 web behaviour is not stated. | https://elevenlabs.io/docs/help-center/account/general/do-i-use-quota-on-every-generation | ElevenLabs | undated | 2026-12-15 | high for v3 | pricing
- Studio: two free regenerations if text and voice are unchanged. Auto-Regenerate checks for mispronunciations and artefacts and re-does them "up to two times, at no extra cost" when a whole chapter or project is converted from the Export dialog. | help-center Studio pages | ElevenLabs | undated | 2026-12-15 | high | pricing

### 5. Production patterns (first-hand, from code and PRs)

- **Text file of lines + script + manifest, pay only for new or changed lines.** FLIP: one MP3 per line, `manifest.json` stores each clip's text, sub-commands `check`, `plan` (free dry run with a credit estimate), `make`, and `--only <id> --force` to redo one clip; only approved lines are voiced. 359 clips over three batches, later batches leaving earlier clips unchanged. | https://github.com/kadmon76/flip/pull/73 , /pull/82 , /pull/92 , /pull/96 | kadmon76 | 2026-10-21 to 24 | 2026-12-15 | high | workflow
- **Large-scale reference: iRaceDeck (9,517 clips, v4).** One config per voice (text, model, settings, seed); a hash of each request in a manifest so one edit re-cuts one clip; identical requests copied instead of paid twice; `--import` for takes picked by ear; dry run before a paid run; review page before the full set. "A clip on disk is therefore the only exact copy of a take Niklas approved." Source clips are committed. | https://github.com/iracedeck/iracedeck/blob/master/packages/audio-assets/CLAUDE.md ; https://github.com/iracedeck/iracedeck/blob/master/docs/superpowers/specs/2026-11-06-issue-1643-default-engineer-new-model.md | iRaceDeck | 2026-11 | 2026-12-15 | high | workflow
- **Trim:** iRaceDeck cuts trailing silence to 20 ms after the last 10 ms window above -45 dBFS, at build time, source files untouched. Another tool trims both ends at -35 dB and reverses the file for the tail, because the direct filter "prematurely cuts expressive voice tails". | iRaceDeck CLAUDE.md; https://github.com/ReactorcoreGames/Script-to-Voice-Generator-11Labs/blob/main/CLAUDE.md | project docs | 2026-11; 2026-03 | 2026-12-15 | high | workflow
- **Loudness:** iRaceDeck applies one static gain per clip to -22 LUFS (clamped to +/-12 dB), measuring the clip looped 8 times because a clip under 400 ms does not fill the loudness meter's window. Project Phoenix normalised 52 lines of 2 s or less to about -13 LUFS / -1 dBTP. Targets are project choices. Level whispers, speech and shouts as separate groups so a whisper is not raised to shout level (inference). | iRaceDeck CLAUDE.md; https://github.com/9thLevelSoftware/Project-Phoenix-MP/pull/612 | project docs | 2026-11; 2026-07-03 | 2026-12-15 | high | workflow
- **Tail noise:** fade to silence over 200 ms starting 80 ms after the last sound above 300 Hz, to remove a low rumble left after some lines. | https://github.com/heptameta/heptabase-explainer-studio/pull/14 | project PR | 2026-10-16 | 2026-12-15 | medium | workflow
- **Naming and runtime:** stable ids independent of the ElevenLabs voice id (a `voice_registry` from game key to voice id); files such as `vulgar_mild_{01-12}` or `bark-<kind>-<n>`. A Unity game has 45 v3 barks over 11 events with a 15 s global cooldown and no line twice per session, imported mono. | https://github.com/ElderEvil/falloutProject/issues/1043 (proposal); Phoenix PR #612; YoobaLand PR #483; sickofitgame-unity PR #458 | project issues and PRs | 2026-07 to 2026-11 | 2026-12-15 | medium-high | workflow
- Free-plan route one project planned: design its own voices through Voice Design (said to be available on Free), since Library voices are blocked through the API; non-commercial use only. | https://github.com/ElderEvil/falloutProject/issues/1043 | ElderEvil | 2026-10-17 | 2026-12-15 | medium (proposal, not a result) | workflow

## Contradictions between sources

- **Free regenerations:** the text-to-speech overview says any change to "voice settings" needs a paid generation and does not say web only; two help-center articles say the sliders may change and that the API is excluded. The help-center pages are more specific.
- **Text to Dialogue input size:** the API reference advises at most 2,000 characters per request; the models page lists 100,000 for v4, which the changelog ties to the Text to Speech endpoints. Irrelevant for barks.
- **`seed` and `next_text`:** the API offers both, but on v4 iRaceDeck found the seed not repeatable and `next_text` cutting the end of clips (details in `model-acting-r1-1.md`).

## Leads worth chasing

- Connect the hosted MCP and call `creative_get_model_schema` for `eleven_v4` to see seed, format and take count.
- Test `wav_48000` or `pcm_48000` on Free or Starter: the plan gate is undocumented, and it would avoid MP3 sources.
- Confirm Voice Design on Free through the API and the number of voice slots (voices dimension).
- Read FLIP's `tools/voices.py` (standard-library Python, about 330 lines) as a model for a project script; check its licence first.

## Looked for and could not find

- A batch or bulk text-to-speech endpoint, or a web tool that takes a CSV of lines and returns one file per line.
- Any ElevenLabs product aimed at game bark lists.
- A published studio postmortem on ElevenLabs lines. One "200+ lines in 48 hours" case study sits on two mirror sites with no identifiable studio: not usable.
- The Free plan's daily generation cap, if any, for the MCP or Flows route.
- Nexus Mods and Audiokinetic pages (blocked, HTTP 403).
