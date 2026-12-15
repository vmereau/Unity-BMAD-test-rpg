---
title: 'Technical research: ElevenLabs for generic NPC voices'
type: 'technical'
topic: 'ElevenLabs generic NPC voices'
decision: 'Which ElevenLabs feature, model, plan and production method to use for a reusable set of generic NPC voices (barks, generic dialogue lines)'
source: 'native run'
status: complete
preset: 'standard'
validation: 'normal'
claims_verified: 4
claims_unverified: 9
claims_disputed: 1
created: '2026-12-15'
updated: '2026-12-15'
---

# Technical research: ElevenLabs for generic NPC voices

**Decision this research serves:** which ElevenLabs feature, model, plan and production method to use for a reusable set of generic NPC voices.

**Frame.** Must have: commercial rights on Steam, a saved voice that can be reused months later, clips generated in advance as files, English. Weighted, in order: same voice across takes, believable shouts and whispers, easy to redo, low cost. ElevenLabs was fixed as the vendor; no other vendor was compared.

## Executive summary

**What the evidence says to do:** prototype on the Free plan now, pick voices by ear, then buy one paid month and regenerate everything that ships.

| Choice | Recommendation | Runner-up, and when it wins |
|---|---|---|
| Voice source | **Infinity voices (∞)** from the Voice Library first | **Voice Design**, when no Infinity voice fits the character or a designed one wins the listening test |
| Model | **Eleven v4** (`eleven_v4`) | **Eleven v3** (`eleven_v3`), if a designed voice sounds better on it |
| Plan | **Free** to test, then **Creator** for one month ($11 first month, then $22) | **Starter** ($6), if lines are made by hand on the website |
| Production | Website for auditions, then a **small API script with a manifest** for the batch | Website only, for a batch small enough to click through |

Three findings drive this:

1. **Nothing generated on Free can ship, even after upgrading.** Every shipped line must be generated during a paid subscription; those clips then stay licensed after cancelling [4][5].
2. **The vendor itself ranks designed voices below library voices** and warns they may sound weaker on its current model [10][12]. Infinity voices avoid the usual library risk of an owner withdrawing the voice [13].
3. **The job is small.** The project's 73 shared and faction barks total 2,267 characters, so four voices with five takes each cost about 61,000 credits at most.

**Biggest caveat:** no source tested shouting on short game barks, or compared designed and library voices for game characters. A listening test has to settle voice and model.

## Listening test result (2026-12-15)

Valentin listened to two Infinity voices on Eleven v4 (Free plan, website) and **kept both**. No designed voice and no v3 version was tested: the recommended option was good enough.

| Game voice | ElevenLabs voice | Voice ID | Normal / shouted pitch |
|---|---|---|---|
| `male_voice_1` | Wyatt - Seasoned Mentor | `FrS6cKLB1wg4WYgPa9GW` | 118 / 321 Hz |
| `male_voice_2` | Sawyer - Midnight Storyteller | `8dEUmyPMdDdK91vboYih` | 101 / 263 Hz |

- Settings: `eleven_v4`, stability 50, similarity 75, English, MP3 44.1 kHz 128 kbps. Tags used: `[shouting]`, `[low, threatening]`, `[whispering]`.
- Pitch was measured on the clips. It rises more than 2.5 times on the shouted line, so the tag gives a real shout.
- The whisper peaks 12 to 15 dB below the first shout: the build needs a levelling rule per kind of line.
- Both voices are low and similar in pace. A third male voice should contrast with them (younger or rougher).
- Test clips: `Assets/_Game/Art/Sounds/humanoids/VoiceTest_Wyatt/` and `VoiceTest_Sawyer/`. Made on Free, so **they cannot ship**: regenerate on a paid plan.

## 1. Making and keeping the voices

**Voice Design** turns a text description into three candidate voices. You pay once, for the preview text (100 to 1,000 characters), and saving one uses a voice slot [12][37].

- ElevenLabs calls it "still experimental" and recommends a professional library voice instead when one fits [12].
- On Eleven v4, designed voices "may not be as performative or sound as good as with earlier models" [10].
- Slots: Free 3, Starter 10, Creator 30. Voices taken from the library use none [13][15].
- After a downgrade, voices are kept but only as many as the plan allows are accessible. That page is written about cloned voices [31].
- No page promises that a designed voice is permanent, and none says it expires.

**Voice Library** voices come from other people or from ElevenLabs.

- If the owner set no notice period, "you'll lose access to the voice immediately" when they withdraw it [13]. Clips already generated stay usable [29].
- **Infinity voices (∞)** are made by ElevenLabs, "have an infinite notice period" and "will remain available" [13].
- On Free, library voices cannot be used through the API, and some are paid-only on the website too [13].
- Anyone can use them, so another game may have the same voice. For unnamed guards that is probably acceptable (our judgement).

**Avoid the Default voices** (George, Callum, Harry, Brian and others): they "will expire on December 31, 2026" [14].

**Other routes.** Voice Remixing makes variations of a designed or Infinity voice, which could turn one good guard into several. Voice Changer converts a recording of you acting the line into the target voice [35].

**Prompting a designed voice** [12]: state accent, age, gender, tone and pacing; put the accent first; avoid effect words such as "reverb"; use a paragraph as preview text, because short phrases "can sometimes sound abrupt or inconsistent"; keep guidance low for performance. The official examples include "An angry old pirate, loud and boisterous".

## 2. Model and acting

| Model | Status | Fit for barks |
|---|---|---|
| `eleven_v4` | Flagship since 28 September 2026, no beta label seen | First choice. Documented for "gaming and animation" [9][11] |
| `eleven_v3` | Generally available since 2 February 2026, now "previous generation" [8][9] | Fallback, mainly for designed voices |
| `eleven_multilingual_v2` | Previous generation, still the API default [9][17] | No acting tags; stable for long narration |
| Flash v2.5 | Current, half price [1][9] | No acting tags |

- **Consistency.** A seed does not guarantee the same take [17]. One project got the same take from different seeds, and treats the saved file as "the only exact copy" of an approved one [19][36]. v4 may also "shift over time" [10]. **Generate each voice's full set in one go, and archive the files.**
- **Voice choice matters most.** That project shipped 9,517 short clips on v4 at stability 0.5 and similarity 0.75. It rejected one fully generated voice only after hearing it in game [18][19].
- **Shouting and whispering.** Tags such as `[shouting]` and `[whispers]` work on v3 and v4 only. They work best when the voice already speaks that way: "A meditative voice shouldn't shout" [16]. An older help page says designed voices tend to be "more tempered and less emotional" than clones [34].
- **Very short lines.** During the v3 alpha, ElevenLabs warned that very short prompts give inconsistent results [33]. The warning is gone from today's docs. Two projects use v4 for clips of a few words and report no invented words [19][20].
- **`next_text` cuts clips short on v4.** In one project's test, 30 of 40 clips made with it were still at speech level in their last 10 ms, against none without it [18].
- **v4 and v3 differ in loudness.** One reviewer measured v3 dialogue about 12 dB louder [24]. Don't mix models without levelling.
- **Grunts.** The Sound Effects page offers no voice selection, so a grunt made there won't match the character [30]. Tags cover laughs, sighs and gulps; none is documented for pain or effort [16].

## 3. Batch production

| Route | Good for | Limits |
|---|---|---|
| Website | Auditions, hand-picked takes | Two free regenerations per line, website only, within two hours [1][23]. No tool found that takes a list and returns one file per line |
| Hosted MCP server | Designing and auditioning from Claude | Links expire after about two hours; each retry is charged [22] |
| API script | The real batch, redoing single lines | No free regenerations [23] |

- **The local `elevenlabs-mcp` server is deprecated** in favour of the hosted one [21]. Older tutorials still point to it.
- **File quality depends on the plan:** 128 kbps MP3 by default, 192 kbps from Creator, 44.1 kHz WAV from Pro [17]. 128 kbps should be enough for mono barks (our judgement; check in the listening test).
- **The pattern that works in practice** [20][36]: a text file of lines, a manifest recording text, voice, model and settings for each clip, a dry run that prints the cost, and regeneration of only the lines that changed. Keep the original files.
- **Post-processing** [36]: trim silence at both ends and apply one fixed gain per clip. Level whispers, speech and shouts as separate groups.
- **Free plan and VPNs:** a VPN or shared connection can get Free usage disabled [32].

## 4. Cost and rights

**Plans** [1][3]

| Plan | Price per month | Credits | Commercial licence |
|---|---|---|---|
| Free | $0 | 10,000 | No |
| Starter | $6 (first month $1, offer ends 29 December) | 30,000 | Yes |
| Creator | $22 (first month $11) | 121,000 | Yes |
| Pro | $99 | 600,000 | Yes |

v4, v3 and Multilingual v2 cost one credit per character [1].

**Estimate for this project.** The 73 lines in the shared bark folder (including the Company and Gang brush-offs) hold 2,267 characters. Adding an 11-character tag to each makes about 3,070 per voice. Tags are billed on v3 by one reseller [25]; v4 is assumed to do the same.

| Four voices, all 73 lines (292 clips) | Credits |
|---|---|
| One take each | about 12,300 |
| Three takes each, all charged | about 36,800 |
| Five takes each, all charged | about 61,400 |
| Website, up to three takes using free regenerations | about 12,300 |

Creator covers every row in one month. Starter covers the website route. Its API allowance is unclear: one official page implies 30,000 characters and another says 75,000 [1][2].

**Rights**

- Free is for non-commercial use only [6]. "Content created outside of a paid subscription (before or after) cannot be used commercially" [4].
- Clips made while paying keep their commercial licence "forever" [5].
- **A voice designed on Free is a grey area.** No page says whether it can be used for paid clips after upgrading. The likely reading is that you keep the voice and regenerate the lines. Infinity voices avoid the question.
- **Beta services cannot be used commercially** [7]. Neither v3 nor v4 carries a beta label today. Voice Design is called "experimental" [12], and whether that counts as beta is not addressed.
- No revenue cap, unit cap or ban on games was found in the terms.

**Steam**

- AI-generated content that ships and is consumed by players, including "sound", must be declared in the Content Survey [26]. The notice appears on the store page [27].
- Reaction is a real risk: a solo developer replaced AI voice lines with actors and offered refunds after a backlash in October 2026 [28]. That game satirised AI, which sharpened the reaction.

## Cross-dimension insights

- **Infinity voices win on three separate points:** they suit the current model, they have no owner who can withdraw them, and they avoid the question of voices designed on Free. Their cost is that Free cannot reach them through the API, so test them on the website.
- **Finalise the text before paying.** Clips cannot be reproduced exactly and later additions may sound different, so a text change after recording costs more than credits. `deferred-work.md` already notes that the shared barks use an older writing style.
- **The rights rule reaches existing sounds.** The project's current ElevenLabs sound effects fall under the same rule. Any made on the Free plan must be regenerated on a paid plan before release.
- **The Steam notice may not be an extra cost.** The project already uses AI-generated art and sound, so a disclosure is probably needed anyway. Voices are simply the most audible part of it.

## Recommendations

1. **Run the listening test on Free, on the website** (about 3,500 of the 10,000 monthly credits):
   - Two Infinity voices that already sound rough or loud, and two designed ones.
   - The same five barks for each: one shout, one threat, one whisper, one plain line, and one of one to three words.
   - Every voice on both v4 and v3. Listen blind, then in game with distance and footsteps.
   - Confidence: high that a test is needed, because public evidence is missing.
2. **Settle the design with `bmad-forge-idea`.** Open decisions: number of voices, how an NPC gets one, whether each voice records every line, what happens when text changes, and the GDD line that excludes voice acting.
3. **Revise the bark text before any paid generation.** Confidence: high.
4. **Build with `gds-quick-dev`, barks first.** Constraints for the spec: stable line ids, a voice id separate from the ElevenLabs id, a manifest, archived original files, no `next_text`, one model per voice. Confidence: medium, from two open-source projects.
5. **Pay only when text, voices and playback are ready.** Take one Creator month, generate everything, download the originals, then cancel if nothing else needs it. Confidence: high on rights; check prices on the day.
6. **Ask ElevenLabs support before shipping a designed voice:** can one created on Free be used for commercial clips after upgrading, and is Voice Design a Beta Service?

## Open questions

| Question | How to answer it |
|---|---|
| Do designed or Infinity voices shout better on short barks? | The listening test |
| Can a voice designed on Free be used commercially later? | ElevenLabs support |
| Does v4 bill audio tags, and how much API use does Starter include? | Watch the credit counter on the first calls |
| Are 48 kHz WAV files available below Pro? | One test API call |
| What do game developers say on Reddit? | Not readable from here; a manual look at r/ElevenLabs |

## Sources

All accessed 2026-12-15. "Undated" means the page shows no date.

| # | Supports | Publisher | Pub date | Accessed | Confidence |
|---|---|---|---|---|---|
| [1] | Plans, credits per character, free regenerations | [ElevenLabs pricing](https://elevenlabs.io/pricing) | undated | 2026-12-15 | high |
| [2] | API character allowances | [ElevenLabs API pricing](https://elevenlabs.io/pricing/api) | undated | 2026-12-15 | medium |
| [3] | Starter price change in April 2026 | [PricingSaaS](https://pricingsaas.com/companies/elevenlabs/diffs/2026W17) | 2026-04-21 | 2026-12-15 | medium |
| [4] | Free content never commercial | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform.md) | undated | 2026-12-15 | high |
| [5] | Licence kept after cancelling | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/account/general/what-happens-to-my-content-after-my-subscription-ends.md) | undated | 2026-12-15 | high |
| [6] | Free users: non-commercial only | [ElevenLabs Terms](https://elevenlabs.io/terms-of-use) | 2026-10-09 | 2026-12-15 | high |
| [7] | Beta services barred from commercial use | [ElevenLabs Beta Services Addendum](https://elevenlabs.io/bsa) | 2024-11-13 | 2026-12-15 | high |
| [8] | v3 generally available | [ElevenLabs blog](https://elevenlabs.io/blog/eleven-v3-is-now-generally-available) | 2026-02-02 | 2026-12-15 | high |
| [9] | Model list and status | [ElevenLabs docs](https://elevenlabs.io/docs/overview/models) | undated | 2026-12-15 | high |
| [10] | v4 behaviour, warning on designed voices | [ElevenLabs docs](https://elevenlabs.io/docs/overview/capabilities/text-to-speech/eleven-v4) | undated | 2026-12-15 | high |
| [11] | v4 launch date | [ElevenLabs changelog](https://elevenlabs.io/docs/changelog) | 2026-09-28 | 2026-12-15 | high |
| [12] | Voice Design process, prompting, "experimental" | [ElevenLabs docs](https://elevenlabs.io/docs/eleven-creative/voices/voice-design) | undated | 2026-12-15 | high |
| [13] | Library notice periods, Infinity voices, Free limits | [ElevenLabs docs](https://elevenlabs.io/docs/eleven-creative/voices/voice-library) | undated | 2026-12-15 | high |
| [14] | Default voices expire | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/product/voices/my-voices/what-are-default-voices) | undated | 2026-12-15 | high |
| [15] | Voice slots per plan | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/account/general/how-many-voice-slots-do-i-get-per-tier-and-how-can-i-increase-it) | undated | 2026-12-15 | high |
| [16] | Audio tags, shouting depends on the voice | [ElevenLabs docs](https://elevenlabs.io/docs/overview/capabilities/text-to-speech/best-practices) | undated | 2026-12-15 | high |
| [17] | Output formats, seed, default model | [ElevenLabs API reference](https://elevenlabs.io/docs/api-reference/text-to-speech/convert) | undated | 2026-12-15 | high |
| [18] | v4 settings and `next_text` measurements | [iRaceDeck spec](https://github.com/iracedeck/iracedeck/blob/master/docs/superpowers/specs/2026-11-06-issue-1643-default-engineer-new-model.md) | 2026-11 | 2026-12-15 | medium |
| [19] | 9,517 short clips on v4, seed test | [iRaceDeck PR 1712](https://github.com/iracedeck/iracedeck/pull/1712) | 2026-11-16 | 2026-12-15 | medium |
| [20] | Short clips on v4, manifest workflow | [FLIP PR 73](https://github.com/kadmon76/flip/pull/73) | 2026-10-21 | 2026-12-15 | medium |
| [21] | Local MCP server deprecated | [ElevenLabs on GitHub](https://github.com/elevenlabs/elevenlabs-mcp) | 2026-08-20 | 2026-12-15 | high |
| [22] | Hosted MCP tools and limits | [ElevenLabs docs](https://elevenlabs.io/docs/eleven-creative/mcp) | undated | 2026-12-15 | high |
| [23] | Free regenerations: website only | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/product/core-capabilities/text-to-speech/is-there-a-way-to-preview-audio-without-losing-quota-before-downloading) | undated | 2026-12-15 | high |
| [24] | v3 louder than v4 | [Flick](https://flick.art/blog/eleven-v4-guide) | 2026 | 2026-12-15 | low |
| [25] | Tags billed as characters on v3 | [Vercel AI Gateway](https://vercel.com/ai-gateway/models/elevenlabs/eleven-v3) | undated | 2026-12-15 | medium |
| [26] | AI content survey covers sound | [Steamworks](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) | undated | 2026-12-15 | high |
| [27] | Disclosure shown on the store page | [Video Games Chronicle](https://www.videogameschronicle.com/news/valve-has-significantly-rewritten-steams-rules-for-how-developers-much-disclose-ai-use/) | 2026-01-17 | 2026-12-15 | high |
| [28] | Solo developer replaced AI voices | [PC Gamer](https://www.pcgamer.com/gaming-industry/game-development/i-drank-from-the-chalice-of-blood-indie-dev-scrubs-his-game-of-ai-generated-voice-lines-having-previously-described-the-technology-as-anti-human-and-anti-art/) | 2026-10-24 | 2026-12-15 | medium |
| [29] | Clips survive a voice's withdrawal | [ElevenLabs Voice Library Addendum](https://elevenlabs.io/vla) | 2026-03-06 | 2026-12-15 | high |
| [30] | Sound Effects takes a text prompt only | [ElevenLabs docs](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | undated | 2026-12-15 | medium |
| [31] | Voices after a downgrade | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/account/general/what-happens-to-my-cloned-voices-when-i-downgrade-the-tier) | undated | 2026-12-15 | medium |
| [32] | Free usage disabled over VPN | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/account/general/what-does-unusual-activity-detected-free-tier-usage-disabled-if-you-are-using-proxy-vpn-you-might-need-to-purchase-a-paid-plan-to-not-trigger-our-abuse-detectors-mean) | undated | 2026-12-15 | high |
| [33] | Short-prompt warning, v3 alpha | [ElevenLabs docs, archived](https://web.archive.org/web/20251017011110/https://elevenlabs.io/docs/best-practices/prompting/eleven-v3) | 2025-10-17 | 2026-12-15 | low |
| [34] | Designed voices less emotional than clones | [ElevenLabs Help Center](https://elevenlabs.io/docs/help-center/troubleshooting/why-is-my-voice-monotonous-too-chaotic-doesnt-sound-similar-etc) | undated | 2026-12-15 | low |
| [35] | Remixing; Voice Changer is documented at /capabilities/voice-changer | [ElevenLabs docs](https://elevenlabs.io/docs/overview/capabilities/voice-remixing) | undated | 2026-12-15 | high |
| [36] | Manifest, trimming, loudness in practice | [iRaceDeck audio notes](https://github.com/iracedeck/iracedeck/blob/master/packages/audio-assets/CLAUDE.md) | 2026-11-16 | 2026-12-15 | medium |
| [37] | Preview text limits, design models | [ElevenLabs API reference](https://elevenlabs.io/docs/api-reference/text-to-voice/design) | undated | 2026-12-15 | high |

## Verification and staleness map

14 load-bearing claims were logged: 4 confirmed by an independent publisher, 9 resting on one source, 1 disputed (the Starter API allowance). Seven of the nine are ElevenLabs' own rules or statements, where no independent source exists; their decisive sentences were read on the official pages. The other two are measurements by one project or reviewer (`next_text`, loudness).

| Claim | Re-check by |
|---|---|
| v4 is the current model with no beta label; Default voices retired | 2027-01-01 |
| `next_text` cuts v4 clips short | 2027-02-01 |
| Plan prices, credits, Starter API allowance; designed voices weaker on v4 | 2027-03-01 |
| Commercial rights; Steam disclosure rule | 2027-06-01, and again just before paying and before release |

Earliest re-check: **2027-01-01**.
