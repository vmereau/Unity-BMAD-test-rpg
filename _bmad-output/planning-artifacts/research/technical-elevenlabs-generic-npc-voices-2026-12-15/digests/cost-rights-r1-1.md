# Cost and rights digest (round 1)

All pages accessed 2026-12-15. Facts and quotes, not legal advice. "undated" = no date shown on the page. Items marked INFERENCE are my reading, not stated by a source.

## 1. Plans and prices (class: pricing)

Source for the table: https://elevenlabs.io/pricing | ElevenLabs | undated, live page | high. Prices exclude tax.

| Plan | Monthly | Annual | Credits/month | Commercial licence | Gates relevant here |
|---|---|---|---|---|---|
| Free | $0 | - | 10,000 | No | Voice Design yes, 3 custom voice slots, no cloning, v4 available |
| Starter | $6 (first month $1) | $60 ($5/mo) | 30,000 | Yes ("Commercial License") | Instant cloning, 10 slots |
| Creator | $22 (first month $11) | $220 ($18.33/mo) | 121,000 | Yes | Pro cloning, 30 slots, 192 kbps |
| Pro | $99 | $990 ($82.50/mo) | 600,000 | Yes | 160 slots, "44.1kHz PCM audio output via API" |
| Scale | $299 | $2,990 | 1.8M | Yes | 3 seats |
| Business | $990 | $9,900 | 6M | Yes | 10 seats |

- The $1 Starter first month shows "Ends December 29". First-month offers "can be used once". | same page | high
- **Credits per character, website:** "On the website, every model costs 1 credit per character. Through the API, Eleven v4, v3, and Multilingual v2 also cost 1 credit, while Turbo, Flash, and v3 Conversational models cost 0.5." | same page | high
- **API list price:** v4, v3, Multilingual v2 $0.08 per 1K characters; v4 Turbo, v3 Conversational, Flash/Turbo $0.04. Characters included, v4 / Turbo class: Free 10,000 / 20,000; Starter 75,000 / 150,000; Creator 275,000 / 550,000; Pro 1,238,000 / 2,475,000. "Self-serve plans deduct credits at a plan-specific rate." | https://elevenlabs.io/pricing/api | ElevenLabs | undated, live | high
- **Free regenerations, website only:** "On the website, you're able to get 2 free regenerations within 2 hours if the text, voice, and model stay the same. This does not apply to ElevenAPI or Enterprise workspaces." | https://elevenlabs.io/pricing | high
- **Rollover:** "On paid plans, unused credits roll over for up to two months, up to 2x your quota (balance capped at 3x). Rollover ends if you downgrade or cancel and does not apply to Free." | same page | high
- **Upgrade timing:** "Moving to a higher plan restarts your billing cycle straight away, and any credits you haven't used carry over". Cancel: plan runs to the cycle end, then "leftover paid credits are lost". | same page | high
- **Free-plan API limit:** "Voice Library voices cannot be used through the API on Free." Designed voices can be referenced by voice ID. | https://elevenlabs.io/pricing/api | high
- **Voice Design cost:** charged once for the preview text although three samples are made; a saved voice takes one slot. | https://elevenlabs.io/docs/eleven-creative/voices/voice-design.md | ElevenLabs docs | undated | high
- **Pay As You Go:** open to every self-serve tier including Free, minimum top-up $5, expires after 12 months. | https://elevenlabs.io/docs/overview/administration/pay-as-you-go.md and /pricing | undated | high. No licence statement on the PAYG page; see Contradictions.

### Changes in the last 12 months
- April 2026: Starter $5 to $6; Scale $330 to $299; Business $1,320 to $990. Credits: Creator 100k to 121k, Pro 500k to 600k, Scale 2M to 1.8M, Business 11M to 6M. | https://pricingsaas.com/companies/elevenlabs/diffs/2026W17 | PricingSaaS (third-party page tracker) | 21 Apr 2026 | medium
- 7 May 2026 (post updated 19 Oct 2026): self-serve API text-to-speech "up to 55% lower cost", PAYG introduced. | https://elevenlabs.io/blog/weve-lowered-api-agents-pricing-and-introduced-pay-as-you-go | ElevenLabs | high
- Promotions: 3x credits on Creator+ for the v4 launch (ended 12 Oct 2026); up to 55% off first-year Creator/Pro annual at Black Friday (ended 1 Dec 2026). | https://pricingsaas.com/companies/elevenlabs | PricingSaaS | Dec 2026 | medium

## 2. Estimate for 300 clips x 45 characters (arithmetic mine, rates from section 1)

300 x 45 = **13,500 characters per pass**.

| Route | Rate | 3 takes (40,500 ch) | 4 takes (54,000 ch) | 5 takes (67,500 ch) |
|---|---|---|---|---|
| Any model, every take charged | 1 credit/char | 40,500 | 54,000 | 67,500 |
| Turbo/Flash class via API | 0.5 credit/char | 20,250 | 27,000 | 33,750 |
| Website, using the 2 free regenerations | 1 charge = up to 3 takes | 13,500 | 27,000 | 27,000 |

| Plan | Covers it? |
|---|---|
| Free (10,000) | No: 10,000 / 45 = about 222 single takes, and no commercial use |
| Starter, website (30,000) | One month covers 5 takes **only if** free regenerations are used (27,000). If every take is charged: two months for 3 takes or 4 takes (60,000 available), three months for 5 |
| Starter, API (75,000 v4 characters listed) | One month covers 5 takes on v4 (67,500), if the API page allowance applies |
| Creator (121,000) | One month covers 5 takes in every case, with 53,500 spare |

- Audio tags: if bracketed tags are billed as text (I did not find this stated), 20 extra characters per line makes a pass 300 x 65 = 19,500; 3 takes 58,500; 5 takes 97,500. Creator still covers it; Starter does not on the website without free regenerations.
- INFERENCE: the cheapest licensed route is one Starter month ($1 or $6) with careful use of free regenerations; Creator for one month ($11 first month, $22 after) is the comfortable one. Voice Design tries and rejected lines are extra.

## 3. Free plan: what is licensed (class: rights)

- Terms of Service s.1(c): "if you access or use our Services free of charge (such a user, a 'Free User'), you may only use the Services for non-commercial purposes; (ii) if you access or use our Services through a paid subscription plan (such a user, a 'Paid User'), you may use the Services for commercial purposes". | https://elevenlabs.io/terms-of-use and https://elevenlabs.io/terms-of-use-eu (identical clause) | ElevenLabs | last updated 09 Oct 2026 | high
- Prohibited Use Policy s.12 lists as prohibited: "Using our Services for commercial purposes on a free plan". | https://elevenlabs.io/use-policy | last updated 09 Oct 2026 | high
- Attribution: "If you publish content generated using our Services on a free plan ... you must attribute it to ElevenLabs by including 'elevenlabs.io' or '11.ai' in the title". | https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform.md | Help center | undated | high
- INFERENCE: a private prototype is fine on Free. A public demo, trailer or Steam page promoting a paid game is likely commercial use; no source read defines "commercial purpose" for this.

## 4. KEY: upgrading from Free (class: rights)

- **Clips made on Free do not become commercial after upgrading. Regenerate them.** "Content created outside of a paid subscription (before or after) cannot be used commercially and always requires attribution when shared non-commercially." | https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform.md | Help center | undated | high
- **Voice made with Voice Design on Free: no page read says it must be recreated, and none says explicitly that it may be used commercially.**
  - The licence text attaches to content by when it was *generated* ("Content generated during a paid subscription can be used commercially"). | same page | high
  - Free includes Voice Design and three custom slots; Starter has 10. Even on a downgrade "no voices will be removed from your account". | https://elevenlabs.io/docs/overview/administration/billing.md and https://elevenlabs.io/docs/help-center/account/general/what-happens-to-my-cloned-voices-when-i-downgrade-the-tier.md | undated | high
  - INFERENCE (medium): keep the voice, upgrade, then regenerate every shipped line; the new clips are "generated during a paid subscription". The Voice Design preview sample made on Free stays non-commercial. Confirm with support@elevenlabs.io before relying on it.
- The watermark endpoint (beta) can return the `model` and `generated_at` of a clip, so Free-era clips may be identifiable later. | https://elevenlabs.io/docs/changelog.md | ElevenLabs | Nov-Dec 2026 entries | medium

## 5. After cancelling (class: rights)

- "Once your subscription ends, you will still have a commercial license to use whatever you generated during that subscription forever. However, audio generated outside of a subscription will always require attribution." | https://elevenlabs.io/docs/help-center/account/general/what-happens-to-my-content-after-my-subscription-ends.md | Help center | undated | high
- Same page: stored content stays available "for an unspecified amount of time", no guarantee. Download masters before cancelling. | high
- Anything generated after dropping to Free is non-commercial again (section 4 quote). | high
- The perpetual wording is in the help center; I did not find it in the Terms, which say "you retain all rights in and to your Output" (s.4(c)(ii)). | high

## 6. Beta services (class: rights, version)

- **The exclusion is real.** Beta Services Addendum s.3: "You agree not to ... (a) use the Beta Services for any commercial purposes or in any production environment". s.1 covers services "not generally made available ... and/or ... designated as alpha, beta, pilot, preview, or similar designation". | https://elevenlabs.io/bsa | updated 13 Nov 2024 | high
- The main Terms say Beta Services "are not considered 'Services' under these Terms". Help center: "All paid plans include a commercial license, provided you're not using Beta Services." | /terms-of-use, help center page above | high
- **Eleven v3 is no longer alpha:** "now out of Alpha and generally available". | https://elevenlabs.io/blog/eleven-v3-is-now-generally-available | 2 Feb 2026 | high. Docs now call v3 "our previous generation" model. | https://elevenlabs.io/docs/overview/models.md | undated | high
- **Eleven v4 (and v4 Turbo) is the current flagship**, published 28 Sep 2026, "available now in ElevenAgents, ElevenCreative, and via ElevenAPI". No alpha/beta label on its blog post, product page, models page or pricing page. | https://elevenlabs.io/blog/eleven-v4 (updated 23 Nov 2026), https://elevenlabs.io/v4 | high for "no label seen"; I found no sentence saying "generally available".
- **Voice Design caution:** its FAQ says "Voice Design is still experimental", while the pricing page sells it as a standard feature of every plan. Whether "experimental" is a "similar designation" under the Addendum is not addressed. | https://elevenlabs.io/docs/eleven-creative/voices/voice-design.md | undated | medium. Worth putting in the same support question.
- Labelled beta and possibly relevant: the content-provenance watermark endpoint. | changelog | high

## 7. Clauses that touch a game (class: rights)

- No games ban, revenue cap or unit cap found in the Terms, EU Terms, Prohibited Use Policy, ElevenAPI Terms or ElevenCreative Terms. | high for "not found"
- Sound Effects output (not speech) explicitly allows "incorporating it into films, trailers, advertising, video, games" for commercial use where the plan permits, but not resale as isolated files. | https://elevenlabs.io/creative-terms Exhibit 4 | 09 Oct 2026 | high. No equivalent games sentence found for speech.
- Violence: prohibited are "Gratuitous graphic or gory content that revels in serious injury, death, or abuse" and "Threats of violence against any individual or group". No fiction exemption seen; ordinary guard barks do not obviously fall under it (INFERENCE). | /use-policy s.5-6 | high for text
- Age: "Apps, products, or experiences directed at individuals under 18 are prohibited unless we have assessed and approved them in writing." | /use-policy s.1 | high
- Do not "remove, alter, or conceal ElevenLabs watermarks, metadata or other provenance signals for the purpose of disguising AI-generated content". | /use-policy s.10 | high
- Output may not be made available "on terms more permissive than those that apply to you", nor used to train AI models. | /use-policy s.12 | high. INFERENCE: avoid giving the clips a free-reuse licence in a mod kit.
- Voice Library voices: rights sit in the Terms; if an owner withdraws a voice, output made before the notice period ends "will continue to exist and remain available for use thereafter". Designed voices avoid that dependency. | https://elevenlabs.io/vla | 6 Mar 2026 | high
- Voice Design ownership: no clause found. "User Voice Model" is defined as audio "sounding like your voice or a voice you are authorized to share", which does not clearly cover a voice made from a text prompt. ElevenLabs takes a perpetual licence over Content and User Voice Models. | /terms-of-use s.4 | high for text
- EU vs non-EU: separate Terms for the EEA, Switzerland and the UK. Same commercial clause and same contracting party (Eleven Labs Inc.). Consumers may use their home courts and law; businesses get New York law. Most EEA/UK users get 30 days' notice of material changes. | /terms-of-use-eu s.13 | 09 Oct 2026 | high
- Seats: Free to Pro include 1 full seat. OEM Terms concern sublicensing the Services to end users, not shipping audio files (INFERENCE). | /pricing, https://elevenlabs.io/oem-terms (28 Feb 2025) | medium

## 8. Steam (class: rights, quality)

- **Pre-generated AI voices must be disclosed.** The Content Survey section covers "the use of AI in creating content that ships with your game, and is consumed by players. This includes content such as artwork, sound, narrative, localization, etc." Pre-Generated = "Any kind of content that ships with your game and is consumed by players that is created with the help of AI tools during development." | https://partner.steamgames.com/doc/gettingstarted/contentsurvey | Valve | undated | high. Voices are not named; "sound" is.
- The developer must "describe that implementation in detail", and Valve reviews AI output "the same way we evaluate all non-AI content". The guardrail question applies only to Live-Generated AI. | same page | high
- January 2026 rewrite: AI dev tools are explicitly not the focus; AI content in the game, store page or marketing must be disclosed. It "appears on the game's store page in a section called 'AI Generated Content Disclosure'". | https://www.videogameschronicle.com/news/valve-has-significantly-rewritten-steams-rules-for-how-developers-much-disclose-ai-use/ | VGC | 17 Jan 2026 | high
- Example of a live store notice: "In-game AI character Ms. Second is using AI generated voice." Its joking second sentence drew criticism. | https://www.gamingonlinux.com/2026/09/active-matter-developers-put-up-an-incredibly-distasteful-ai-notice-on-steam/ | 11 Sep 2026 | high
- **Small-indie reaction:** the solo developer of "Future? No Thanks!" replaced several text-to-speech lines with human actors after backlash, and offered refunds to players who felt betrayed. | https://www.pcgamer.com/gaming-industry/game-development/i-drank-from-the-chalice-of-blood-indie-dev-scrubs-his-game-of-ai-generated-voice-lines-having-previously-described-the-technology-as-anti-human-and-anti-art/ | PC Gamer | 24 Oct 2026 | high. The game itself satirised AI, which sharpened the reaction.
- Disclosure is common: nearly 8,000 Steam titles released in the first half of 2025 disclosed generative AI, against about 1,000 in all of 2024. | VGC article above, citing a July 2025 analysis | medium

## Contradictions between sources

1. **Starter allowance via API.** /pricing: v4 costs 1 credit per character through the API too (30,000 characters). /pricing/api: Starter includes 75,000 v4 characters, credits deducted "at a plan-specific rate". Both are live official pages. Check the credit counter on the first API call.
2. **PAYG on Free.** PAYG is sold to Free users, but the Terms give commercial use to users on a "paid subscription plan". Buying credits alone is not shown to grant a licence.
3. **Attribution on paid plans.** The help center says the requirement "is subject to the agreement you have with ElevenLabs"; no clause requiring attribution from paid users was found in the Terms.
4. **v4 character limit:** 10,000 on pricing pages, 100,000 in docs and changelog. Irrelevant for barks.
5. **PricingSaaS** lists Starter +20% in April 2026 yet its own FAQ says no list-price increase was recorded.

## Leads worth chasing

- One support email: may a Voice Design voice created on Free be used for commercial clips after upgrading, and is Voice Design a Beta Service?
- Whether audio tags are billed as characters.
- Arc Raiders (AI voices, criticism and strong sales) as a larger comparison; seen only in search results and a headline, not read.

## Looked for and could not find

- Explicit text on commercial use of a Free-created designed voice after upgrade.
- A clause on ownership of Voice Design voices.
- A speech-specific clause naming video games.
- A date on the Steamworks Content Survey page or the help-center rights pages.
- Any Steam rule treating voices differently from other AI content.
