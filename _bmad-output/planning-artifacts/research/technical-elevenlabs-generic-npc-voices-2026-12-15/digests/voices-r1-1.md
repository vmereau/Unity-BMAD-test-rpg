# Digest voices-r1-1: creating and keeping reusable voices in ElevenLabs

Accessed 2026-12-15 for every source. ElevenLabs docs and help pages show no date ("undated", live copy). Publisher is ElevenLabs unless stated.
Format: claim | source | publisher, date | confidence | class.

## Reading for the decision (inference from the findings below)

- **The docs rank the sources: library Professional Voice Clone (PVC) first, Voice Design when nothing fits.** They also say Voice Design voices may be weaker on the current flagship, Eleven v4 (F1, F5, F6).
- **Voice Design wins on control**: no third-party owner can withdraw the voice (F14, F20). **Infinity voices (∞)** are the library voices that avoid that owner risk (F21).
- **Slots are a small constraint**: 3 designed voices on Free, 10 on Starter. Library voices use no slots (F9, F12).
- **No independent comparison of Voice Design against library voices for game characters was found.** Only a blind listen on the project's own barks settles distinctness.
- Cheap hedge: design with `eleven_ttv_v3`, render the same bark on v3, v4 and Multilingual v2, and shortlist Infinity voices alongside. Keep the prompt, seed, settings and the preview audio of each kept voice.

## Findings

### 1. Voice Design today

- **F1. ElevenLabs presents it as a gap-filler, still experimental.** "Voice Design is best for quick exploration and iteration, and output quality can vary depending on your prompt and use case. If you need the most consistent, production-ready quality, Professional Voice Clones (PVC) are currently the highest quality voices on our platform - so if there is a PVC available in our library that fits your needs, we recommend using it instead." FAQ: "Voice Design is still experimental." | https://elevenlabs.io/docs/eleven-creative/voices/voice-design | undated | high | quality
- **F2. Three candidates per generation, charged once.** "The only charge for using voice design is the number of credits to generate your preview text, which you are only charged once even though we are generating three samples for you." Saving one takes a voice slot. | same page | high | pricing
- **F3. Limits.** Description 20 to 1000 characters; optional preview text 100 to 1000 characters. At 1 credit per character (F25) that suggests about 100 to 1,000 credits per attempt (inference). | https://elevenlabs.io/docs/overview/capabilities/voices ; https://elevenlabs.io/docs/api-reference/text-to-voice/design | undated | high (limits), medium (credit arithmetic) | limit
- **F4. Design models and API controls.** `model_id` is `eleven_multilingual_ttv_v2` (API default) or `eleven_ttv_v3`. No v4 design model is listed. | API page above | high | version
  - `seed`: "Same seed with same inputs produces same voice."
  - `guidance_scale` (default 5): "High numbers can cause voice to sound artificial or robotic. We recommend to use longer, more detailed prompts at lower Guidance Scale."
  - `quality`: "Higher quality results in better voice output but less variety."
  - `should_enhance`: AI expands a short prompt. `loudness`: -1 to 1.
  - `reference_audio_base64` + `prompt_strength`: design from reference audio, `eleven_ttv_v3` only.
- **F5. Usable on v4, v3 and earlier, with a warning about v4.** "On Eleven v4 they may be less performative than on earlier models." | Voice Design page, FAQ | high | quality
- **F6. Same warning on the v4 page.** "Voice Design voices work with Eleven v4, but they may not be as performative or sound as good as with earlier models." | https://elevenlabs.io/docs/overview/capabilities/text-to-speech/eleven-v4 | undated | high | quality
- **F7. Official prompting advice.** | Voice Design page | high | workflow
  - Give age, gender, tone, accent, pacing, emotion, persona. State language and regional variant in the first sentence "to prevent drift".
  - Accent: "thick" often works better than "strong"; avoid "foreign" or "exotic"; do not write "accent" when you mean intonation ("can trigger unwanted dialect shifts").
  - Avoid FX words (reverb, echo, phone, tape): they "can negatively affect output quality".
  - Quality phrases ("studio-quality recording") help, but "can sometimes reduce the accuracy of the prompt in general if the voice is very specific or niche".
  - Preview text must match the character. "longer preview texts tend to produce more stable and expressive results. Short phrases can sometimes sound abrupt or inconsistent". So design with a paragraph, not with a single bark.
  - Guidance: lower when performance and audio quality matter most, higher when accent or tone accuracy matters most. Published character examples use 20 to 40%.
- **F8. Guidance that fits a gritty old-world cast.** | Voice Design page | high | workflow
  - Age: "Old man", "man in his 80s", "woman in her 40s". Timbre: gravelly, raspy, throaty, harsh, nasally, booming.
  - Profession is a supported attribute: pirate, farmer, ogre.
  - Fantasy voices: borrow a real accent, e.g. "A goblin with a raspy Eastern European accent."
  - Example, 30% guidance: "An angry old pirate, loud and boisterous". Example, 25%: "An army drill sergeant shouting at his team of soldiers."
  - No page specific to medieval or old-world voices was found.

### 2. Keeping a designed voice

- **F9. Custom voice slots:** Free 3, Starter 10, Creator 30, Pro 160, Scale 660. | https://elevenlabs.io/docs/help-center/account/general/how-many-voice-slots-do-i-get-per-tier-and-how-can-i-increase-it ; matches https://elevenlabs.io/pricing | undated | high | limit
- **F10. Monthly voice operations (creating or editing a voice):** Free 55, Starter 65, Creator 95, Pro 290. Reset with the credits. | same help page ; https://elevenlabs.io/docs/help-center/account/general/is-there-a-limit-on-how-many-times-i-can-edit-add-voices | undated | high | limit
- **F11. Downgrade locks, it does not delete.** "If you downgrade your subscription, no voices will be removed from your account, but you will only be able to access as many voices as are available on your new plan." The page is written about cloned voices. Applying it to designed voices is an inference (they share the same slots). Which voices stay accessible is not stated. | https://elevenlabs.io/docs/help-center/account/general/what-happens-to-my-cloned-voices-when-i-downgrade-the-tier | undated | high (text), medium (designed voices) | limit
- **F11b. Cancelling moves the account to Free** at the end of the cycle, and unused credits are lost. By F11, a 10-voice Starter cast would drop to 3 accessible voices (inference). | https://elevenlabs.io/docs/help-center/account/cancellation-refunds/how-do-i-cancel-my-subscription | undated | high | limit
- **F12. Only created voices use slots.** "Voices saved from the Voice Library do not use custom voice slots. Custom voice slots are only used for voices you create with Voice Design or Voice Cloning." | https://elevenlabs.io/docs/eleven-creative/voices/voice-library | undated | high | limit
- **F13. Deletion is permanent; clones cannot be exported.** "You cannot download or export your voice clones as standalone files." Recreating one from the same audio "will sound slightly different". No equivalent statement about designed voices was found. | https://elevenlabs.io/docs/help-center/product/voices/voice-cloning/can-i-export-my-voice-clones | undated | high | limit
- **F14. Permanence of a saved designed voice: no explicit promise found, and no expiry found.** Notice periods are documented only for shared library voices, and designed voices cannot be shared to the library, so no outside owner can withdraw one. | Voice Library page | medium (absence of evidence) | capability
- **F15. The voice can stay while its sound changes, because the speech model changes.** "As we keep training and improving the model after launch, its behavior may shift over time as quality improves." The page also says a clone "may sound quite different" on v4 than on v3. Generate each voice's lines in as few sessions as possible and log the model id. | Eleven v4 page | high | quality

### 3. Voice Library risks on a long project

- **F16. No notice period means instant loss.** "If the owner of a voice without a notice period decides to stop sharing their voice, you'll lose access to the voice immediately." | Voice Library page | high | limit
- **F17. With a notice period:** minimum 30 days, maximum 2 years; email and in-app warnings; the period covers anyone who used or saved the voice. The library can be filtered by notice period. API: `disable_at_unix` on Get Voice. | Voice Library page | high | limit
- **F18. Audio already generated survives an owner's withdrawal.** "any Outputs generated using your User Voice Model prior to the end of the Notice Period will continue to exist and remain available for use thereafter". So the risk is being unable to make *new matching lines*, not losing shipped clips. | Voice Library Addendum, https://elevenlabs.io/vla | undated | high | rights
- **F19. ElevenLabs can also pull a voice itself.** "we reserve the right to review and remove any User Voice Model made available in the Voice Library in our sole discretion, and at any point in time, with or without notice to you". This is addressed to the voice owner, but it means a notice period is not an absolute guarantee. | same | high | rights
- **F20. The library holds only community PVCs and Infinity voices.** Instant clones and designed voices are not shareable. Children's or child-like voices are not allowed in it. | Voice Library page | high | capability
- **F21. Infinity voices** are "ElevenLabs-created voices built from licensed recordings. They have an infinite notice period, which means they will remain available in the Voice Library." Marked ∞. They can also be remixed (F27). | Voice Library page | high | limit
- **F22. Time-critical: Default voices disappear in 16 days.** "All our Default voices will expire on December 31, 2026, and they will no longer be accessible after this date." They are available only to accounts created before March 2026. Affects Roger, Sarah, Laura, Charlie, George, Callum, River, Harry, Liam, Alice, Matilda, Will, Jessica, Eric, Chris, Brian, Daniel, Lily, Bill. The page maps each to an Infinity voice (e.g. Harry to "Kaelen - Amateur Warrior", George to "Eldrin - Crisp British Baritone", Callum to "Callum - Husky Trickster") and warns tone may differ. | https://elevenlabs.io/docs/help-center/product/voices/my-voices/what-are-default-voices | undated | high | version
- **F22b. Precedent.** Legacy voices (Rachel, Clyde, Antoni and others) were removed and their API ids silently route to replacements: "the resulting audio may sound different". Even ElevenLabs' own stock voices have been retired. | https://elevenlabs.io/docs/help-center/product/voices/voice-library/how-are-voices-updated-changed | undated | high | version
- **F23. Free plan limits.** "Voice Library voices are not available via the API to free tier users." Some voices are also paid-only in the app (owner's choice, or a credit multiplier): "This voice is not available for free users." | Voice Library page | high | limit
- **F24. Credit multipliers:** a 2x voice costs twice the credits. "Custom rates are a legacy feature that is no longer available for newly shared voices", and a filter excludes them. | Voice Library page | high | pricing
- **F25. Cost basis.** Text to speech on the website is 1 credit per character on every model. Free 10,000 credits a month; Starter $6 a month with 30,000 credits, which also adds the commercial license and Instant Voice Cloning. | https://elevenlabs.io/pricing | undated | high | pricing
- **F26. Voice and model pairing.** PVCs are "not fully optimized for Eleven v3, resulting in potentially lower clone quality"; for a PVC or a library voice "we recommend trying Eleven v4 instead". | https://elevenlabs.io/docs/overview/capabilities/text-to-speech/best-practices | undated | high | quality
  - Emotional range: on v4, tags such as `[shouting]` "land more readily when the delivery is already in the voice's training data". For barks, audition voices that already shout. | same
  - A "best voices for V3" filter exists in the app's voice selector. | https://gregpreece.com/articles/11-labs-tutorial-elevenlabs-v3 | Greg Preece, 2026 | medium | workflow
  - Pairing that follows (inference): library voice with v4; designed voice with v3 or an earlier model, then test v4.

### 4. Which route gives more distinct, characterful voices

- **F28. First-hand Voice Design test, one voice, not a game.** A reviewer designed a historical narrator in German: three variants, one saved, then remixed "younger, brighter, and more conversational". Verdict: both features "did exactly what they should". Tested 2026-08-29. | https://www.gradually.ai/en/elevenlabs-review/ | gradually.ai, updated 2026-12-14 | medium | quality
- **F29. Indie adventure game, first-hand.** Characters voiced with ElevenLabs; route not stated. The difficulty was "getting the right pacing and cadence for each line", not the voices: over 700 lines for the lead, at least two takes each, some more than ten. The developer later called the voices a "temporary proof of concept" and hopes to hire actors. | https://volta-games.itch.io/harold-simmons/devlog/1638908/dev-update-voice-work-demo-v30 (2026-08-23) and /devlog/1652849/ (2026-09-05) | Volta Adventure Games | medium | workflow
- **F30. Small-game devlog, first-hand, old model.** ElevenLabs was the "clear favorite" for an angry narrator over other text-to-speech sites. | https://pixelcraftmaestro.itch.io/no-entry-experiments/devlog/727516/my-development-jouney-devlog | 2024-05-07 | low (old) | quality
- **F31. Articles aimed at indie devs lean to Voice Design for crowds, without evidence.** One (affiliate links disclosed) says "Clone for the leads, design for the crowd". Another says designed voices are "more stable across generations than a clone", with no test shown. | https://dev.to/paullovelace/indie-games-are-voicing-every-npc-with-ai-how-elevenlabs-fits-a-solo-dev-budget-39a8 ; https://dev.to/muhammad_talhamalikmal/elevenlabs-for-game-dialogue-the-free-tier-trap-and-what-actually-breaks-3ko1 | 2026 | low | workflow
- **F32. Weaknesses with evidence behind them are the vendor's own:** quality varies with the prompt (F1), dialect drift when wording is loose (F7), robotic sound at high guidance (F4), weaker performance on v4 (F5, F6). "All designed voices sound the same" could not be confirmed or refuted. | high (vendor), none (sameness) | quality

### 5. Other routes

- **F27. Voice Remixing.** Changes gender, accent, style, pacing or audio quality by prompt. Works on your designed or cloned voices and on library voices with an infinite notice period. Creates a new voice and leaves the original. Strength from Low to Max; unlimited iterations. "Pricing: Based on the length of the test script". A natural way to derive several NPCs from one good voice. Plan availability not stated. | https://elevenlabs.io/docs/overview/capabilities/voice-remixing | undated | high | capability
- **F33. Instant Voice Clone of your own recording.** Starter and above. 1 to 2 minutes of clean, consistent audio recommended; over 3 minutes can hurt. The clone copies the performance, so record in character. Uses a slot. Accuracy improved markedly on v4. | https://elevenlabs.io/docs/eleven-creative/voices/voice-cloning/instant-voice-cloning ; pricing ; v4 page | undated | high | capability
- **F34. Voice Changer (speech to speech).** You act the line and it is converted to a target voice, keeping timing and emotion: the most direct control over barks. `eleven_voice_changer_v2` is current (48 kHz); both v1 models are deprecated. 1,000 credits per minute, 5 minutes maximum input. By default the output keeps the *speaker's own accent* (`accent_strength` 0); `target_accent` offers 8 accents. Plan availability not confirmed. | https://elevenlabs.io/docs/overview/capabilities/voice-changer ; pricing ; help center | undated | high | capability

## Contradictions between sources

1. **Designed voices on v4.** The voices overview says "Eleven v4 is the model to use", and in the next sentence that designed voices "may be less performative than with earlier models". The v4 page itself tells users to switch in almost every case. For designed voices the specific warning should outweigh the general advice.
2. **Business slots:** 660 (help center) against 2,200 (pricing page). Irrelevant at Free or Starter.
3. **Starter price:** $5 in one DEV article, $6 monthly or $5 a month billed yearly on the pricing page. Use the pricing page.

## Leads worth chasing

- **Model-dependent accent loss.** A search result summarised a Showmaker Studio test where a cloned Nigerian-English voice turned American on `eleven_v4` and `eleven_multilingual_v2` but held on other models. Page not read: https://showmaker.studio/blog/ai-voice-wrong-accent
- A measured NPC voice test, where ElevenLabs reportedly came last on voice match and word error. Not readable (HTTP 402): https://x.com/patch_gg/article/2111642148135448596
- The reference-audio input of `eleven_ttv_v3` as a way to rebuild a lost designed voice from a saved preview. Untested idea.
- Whether Infinity voices are exempt from the Free plan's API block. The docs do not say.

## Looked for and could not find

- First-hand reports from game developers comparing Voice Design with library voices, or describing sameness or accent drift of designed voices. Reddit refused automated access (403), so r/ElevenLabs was not consulted; that is where such reports most likely are.
- Any statement that saved designed voices are permanent, or that they expire through inactivity. A keyword search of both Terms of Service pages (EEA and non-EEA) found no inactivity clause; the terms were not read in full.
- Which voices remain accessible when an account is over its slot limit.
- The plan required for Voice Remixing and Voice Changer.
- Official guidance specific to medieval or old-world voices, beyond the fantasy-accent and pirate examples.
