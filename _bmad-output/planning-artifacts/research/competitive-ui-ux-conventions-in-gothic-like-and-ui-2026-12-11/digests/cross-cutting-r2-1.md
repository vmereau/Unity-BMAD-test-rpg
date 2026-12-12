# Digest — Cross-cutting (colour, text size, toasts, tooltips, best-UI) — round 2

Budget used: 18 tool calls, 10 distinct sources read or surfaced. The Eurogamer "tiny text" feature could not be read:
eurogamer.net refuses automated fetches and both netlify mirrors return 404. Only its search snippet was seen (C30).

## Findings

### Text size (primary guidance)
- C1. Xbox Accessibility Guideline 101 sets the **minimum default** text size on PC at **18 px at 1080p** (36 px at 4K). On console it is 26 px at 1080p (52 px at 4K). Size is measured as "body height": the pixel span from the lowest descender to the highest ascender, not the font's point size. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Microsoft (Xbox) | pub_date: 2026-12 (archive page, last updated 2026-12-02; live copy moved to docs.xbox.com) | accessed: 2026-12-11 | confidence: high | class: accessibility
- C2. XAG 101: players should be able to scale text **up to 200%** of the minimum (PC: 18 → 36 px at 1080p) without losing content. Headers must stay visually distinct from body text when scaled. Text pushed off screen needs a way to be read, and a scaled UI must scroll in one direction only. Players may also scale below the minimum by choice. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C3. XAG 101: the text inside icons and button glyphs must also meet the minimum size, and glyphs scale with text up to 200%. Its worked example fails a prompt whose "X" inside the button glyph is 13 px next to 18 px text. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C4. XAG 101 font style: offer at least one sans-serif option. A stylised font (its example is a "blood dripping" font) needs a plain alternative. Use sentence case for lines of text; all caps is allowed only on one- or two-word labels. Align text left or right by language, never centred or justified, for blocks of text. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C5. XAG 101 spacing for text blocks over two lines, unless the player can adjust it:
  - line width at most **80 characters**;
  - line spacing at least **1.5**;
  - paragraph spacing at least twice the line spacing;
  - letter spacing at least 0.12× the font size, word spacing at least 0.16×.
  | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C6. XAG 101 names error messages, **toasts and other notifications**, loading-screen tips and in-world prompts as text that must meet the same size rules. Text settings must carry over to overlay windows. Its example of good in-world prompt text uses a black outline so it reads over any background. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility

### Contrast (primary guidance)
- C7. XAG 102 contrast minimums:
  - **4.5:1** for standard text and important visual elements;
  - **3:1** for large text and large elements, where "large" on PC means **36 px at 1080p** or more;
  - **3:1** for text on inactive or locked elements;
  - **7:1** in a high-contrast mode, which should be provided.
  | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C8. XAG 102: when text sits over a non-solid background (a textured panel, or the game world), measure contrast against the **lowest-contrast area** of that background. This applies directly to parchment, wood or leather panel textures. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C9. XAG 102 suggested ways to keep text readable over a changing game world: an optional solid background behind on-screen text with adjustable opacity, player choice of text colour, a high-contrast mode, and borders or outlines around text. It cites The Outer Worlds (bright yellow text on opaque HUD backplates) and For Honor (icons outlined in both black and white) as good examples. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C10. XAG 102: "Avoid relying on color alone to communicate information"; where that is not possible, let players choose the colours of key elements. Red/green targeting icons are called out as a colour-blindness problem. Text must not be baked into images (logotypes excepted), so it can be resized and given a backplate. Purely decorative elements have no contrast requirement. This bears directly on colour-only rarity tiers. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility
- C11. XAG 102 notes that some players with cognitive or reading disabilities find **high-contrast** UIs hard to read, which is why contrast should be configurable rather than simply maximised. | source: https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102 | publisher: Microsoft (Xbox) | pub_date: 2026-12 | accessed: 2026-12-11 | confidence: high | class: accessibility

### Subtitles
- C12. Ian Hamilton (Game Developer, 2015) cites Channel 4 (UK) requiring **46 px HD subtitles** (26 px SD). He also cites Amazon's 10-foot UI guidelines, which set a 28 px minimum for 1080p UI text, and says subtitles should be "notably larger" than that. 80.lv's report of a later Hamilton talk also gives 46 px at 1080p as a minimum. | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (author Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: medium (TV/10-foot-derived figures; a PC at desk distance needs less) | class: guidance
- C13. Hamilton: about **38 characters per line**; national TV standards range from 37 (Australia) to 40 (Finland). Use at most **two lines** (three only in exceptional cases), with the top line the longest and the two roughly even. 80.lv's report of his later talk and the BBC summaries carry the same 38-character, two-line limit. | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: high | class: guidance
- C14. Hamilton on subtitle backgrounds: a heavy black stroke is the minimum, and a drop shadow alone is not enough. Default to **semi-opaque (50%) letterboxing** behind the text and make it configurable. | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: high | class: guidance
- C15. Hamilton on speakers: give the name when the speaker is unclear ("John: Hello"); tell speakers apart by **light** colours so they hold contrast against a dark outline; avoid mid-red, which looks dark brown to common colour-blind types; put a direction arrow on off-screen speakers ("< John: Hello"). | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: high | class: guidance
- C16. Hamilton on subtitle timing:
  - a one-word subtitle stays at least **1 s**;
  - longer subtitles stay about **2–2.5 s per line**;
  - leave about **0.25 s** between consecutive subtitles;
  - the BBC uses 3–3.5 s per line for under-13s.
  | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: high | class: guidance
- C17. Hamilton on subtitle position: bottom centre by default with a margin above the screen edge. Move subtitles up while a temporary UI element would overlap them. Stacked lines are added from the bottom. | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: high | class: guidance
- C18. Hamilton cites a CNet survey in which **79% of players said they play with subtitles on**, a figure he himself calls unscientific. | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices | publisher: Game Developer (Ian Hamilton) | pub_date: 2015-07 | accessed: 2026-12-11 | confidence: low | class: player-sentiment
- C19. The Game Accessibility Guidelines subtitle page sets the scope at "important speech": speech that changes the story or the player's ability to play, usually protagonist dialogue and spoken instructions. It gives no numeric presentation values and defers to the BBC subtitle guidelines. | source: https://gameaccessibilityguidelines.com/provide-subtitles-for-all-important-speech/ | publisher: Game Accessibility Guidelines | pub_date: unknown | accessed: 2026-12-11 | confidence: high | class: accessibility

### Tooltips
- C20. NN/g (Harley) hover timing for revealed content, tooltips included:
  - show visual feedback within **100 ms** of the pointer entering the target;
  - wait **300–500 ms** for the pointer to stop before revealing the content;
  - keep the content open until the pointer has left both the trigger and the content for **more than 500 ms**, so a diagonal move into it does not close it.
  The more disruptive the revealed content, the longer the stop should be. | source: https://www.nngroup.com/articles/timing-exposing-content/ | publisher: Nielsen Norman Group | pub_date: 2015-01 | accessed: 2026-12-11 | confidence: high | class: guidance
- C21. NN/g tooltip guidelines (Kendrick) on content and anchoring:
  - keep tooltips brief, and essential information must not live only in a tooltip;
  - support keyboard focus as well as mouse hover;
  - use pointer arrows when several elements sit close together;
  - check the tooltip does not cover information the user needs.
  No millisecond values are given. | source: https://www.nngroup.com/articles/tooltip-guidelines/ | publisher: Nielsen Norman Group | pub_date: 2019-01 | accessed: 2026-12-11 | confidence: high | class: guidance

### Item rarity / quality colour
- C22. The colour-coded loot lineage runs from Angband to Diablo (1996) and Diablo II, then WoW (2004) spread it to MMOs. Several outlets say Brevik took the idea from Angband; this is a secondary summary of the Brevik interview. The Diablo II scheme is given as grey (trash), white (normal), blue (magic), yellow (rare), green (set), gold (unique). WoW's ladder is grey, white, green, blue, purple, orange. | source: https://en.wikipedia.org/wiki/Loot_(video_games) (via search summary, with Mein-MMO and Massively OP) | publisher: Wikipedia / Mein-MMO / Massively OP | pub_date: unknown | accessed: 2026-12-11 | confidence: medium | class: ui-fact
- C23. Game Informer's Brevik segment (Vazquez, 2019) confirms the "came from Angband" framing and the conventional order (blue above green, purple above blue, yellow/gold at the top). It gives **no readability rationale** for the colours. | source: https://www.gameinformer.com/2019/05/18/the-surprising-origins-of-loot-rarity-colors | publisher: Game Informer | pub_date: 2019-05 | accessed: 2026-12-11 | confidence: medium | class: design-rationale
- C24. Kingdom Come: Deliverance II shows item quality as a **numeral or seal badge** on the item icon, not as a coloured name or frame. Guide sources describe 4 tiers shown as Roman numerals (I–IV, lowest = 1), with a separate "Master" quality mentioned. One guide instead describes coloured seals: bronze, silver, gold, Henry's. Quality drops with neglect, never below 1. The sources conflict on the display format; verify in game. | source: https://www.altchar.com/guides/kingdom-come-deliverance-2how-to-get-best-quality-weapons-auyRh5E5g07P (also method.gg, gamerguides.com) | publisher: AltChar / Method.gg / GamerGuides | pub_date: 2025 (approx.) | accessed: 2026-12-11 | confidence: low | class: ui-fact

### Notifications / toasts
- C25. Secondary design-blog guidance puts notifications in priority layers:
  - contextual alerts;
  - an ambient feed;
  - micro feedback (pickup or action confirmation).
  Minor pickups and XP gains should be "small, subtle", with pickup feedback carried by an icon flying to the inventory plus a chime rather than a large banner. Blurring the layers is said to make the UI noisy. No numeric durations are given. | source: https://www.strayspark.studio/blog/game-ui-ux-design-principles (and app.studyraid.com notification-layers page) | publisher: StraySpark / StudyRaid (low-authority blogs) | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: guidance
- C26. Player-forum evidence (Warframe) asks for **multiple pickups to stack** on the HUD instead of a single replacing pickup message. | source: https://forums.warframe.com/topic/91543-multiple-pickups-on-player-hud/ | publisher: Warframe forums | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: player-sentiment

### "Best RPG UI"
- C27. Critic coverage most often names **Diablo II's grid inventory** as an all-time great inventory. PC Gamer: "a puzzle game in itself". GamesRadar: a "tile-based, space management puzzle meta-game". Skyrim's list UI is cited both as a readable departure from dense grids and as scroll-only and tedious. Divinity: Original Sin's inventory is cited negatively. | source: https://www.pcgamer.com/why-i-love-well-organised-inventory-systems/ ; https://www.gamesradar.com/greatest-inventories-in-video-games | publisher: PC Gamer / GamesRadar | pub_date: unknown | accessed: 2026-12-11 | confidence: low (search summary, pages not read in full) | class: player-sentiment
- C28. A gamedev.net community thread names showing a **comparison with the equipped item** as a key quality of a good RPG inventory. | source: https://gamedev.net/forums/topic/382891-your-thoughts-on-rpg-inventory-screens/ | publisher: GameDev.net forums | pub_date: 2006 (approx.) | accessed: 2026-12-11 | confidence: low | class: player-sentiment

### Tiny text (context)
- C29. Hamilton's 2015 article frames subtitle and UI size with TV "10-foot" standards. This means the console figures (26 px UI, 46 px subtitles) assume couch distance. XAG's separate PC figure (18 px) shows that platform guidance already discounts for desk distance. | source: https://www.gamedeveloper.com/audio/how-to-do-subtitles-well-basics-and-good-practices ; https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101 | publisher: Game Developer / Microsoft | pub_date: 2015-07 / 2026-12 | accessed: 2026-12-11 | confidence: medium (inference joining two sources) | class: guidance
- C30. The Eurogamer feature "Why do so many modern games have tiny text?" (seen only in search snippets) quotes Hamilton as saying screens are partly to blame, that text size tends to be tested by players at launch rather than during development, and that reviewers should show UI text in screenshots. | source: https://www.eurogamer.net/why-do-so-many-modern-games-have-tiny-text (snippet only; fetch refused) | publisher: Eurogamer | pub_date: unknown | accessed: 2026-12-11 | confidence: low | class: design-rationale

## Patterns
- **Numeric floor for a PC RPG at 1080p (primary sources):**
  - body text at least 18 px of body height (C1), scalable to 36 px (C2);
  - text counts as "large" from 36 px (C7);
  - subtitles well above UI text: 28–46 px figures come from TV contexts (C12, C29);
  - contrast 4.5:1 for normal text, 3:1 for large or inactive text, 7:1 in high-contrast mode (C7);
  - text blocks at most 80 characters per line (C5); subtitles about 38 characters × 2 lines (C13).
- **Textured panels (parchment, wood, leather) are allowed, but measured against their worst patch** (C8). The guidance favours a backplate or outline behind text over the world (C9, C14). For dark-on-parchment versus light-on-dark, no source states a preference. The rule that applies is the same contrast ratio, measured at the lowest-contrast point of the texture.
- **Colour-only rarity conflicts with the accessibility guidance** (C10). The Diablo/WoW colour ladder is a convention with no stated readability rationale (C22, C23). The grounded reference (KCD2) uses a numeral or seal badge on the icon instead (C24, low confidence). A shape or text cue plus an optional colour fits both lines.
- **Tooltip timing has a primary source:** feedback within 100 ms, show after the pointer stops for 300–500 ms, hide after it has been away for more than 500 ms (C20). The tooltip must not be the only place essential information lives (C21).
- **Toast conventions lack authoritative sources.** Only low-quality blogs and forum posts were found. They agree on three points: minor pickups and XP stay small and subtle, events are layered by priority, and pickups stack (C25, C26). Durations and screen positions for RPG toasts went unsourced this round.

## Leads worth chasing
- docs.xbox.com live versions of XAG 101/102 (the learn.microsoft.com pages are archives). Also check XAG 104 (subtitles and captions), which likely holds Xbox's own subtitle size and backplate numbers.
- BBC subtitle guidelines: https://www.bbc.co.uk/accessibility/forproducts/guides/subtitles/ (line length, speaker colours, reading speed in words per minute).
- PC Gamer "26 common and extremely specific HUD elements, ranked from worst to best" (https://www.pcgamer.com/videogame-hud-elements-ranked/). It probably covers pickup feeds, XP pop-ups and quest-update banners, with critic sentiment.
- uxdesign.cc "How to not overwhelm players" (https://uxdesign.cc/how-to-not-overwhelm-players-c0e1d14c6b4c), likely relevant to notification load.
- Game Developer "Legible font still one of the biggest accessibility issues in games" (https://gamedeveloper.com/design/legible-font-still-one-of-the-biggest-accessibility-issues-in-games).
- Kotaku "The year in tiny video game text 2019" (https://kotaku.com/the-year-in-tiny-video-game-text-2019-1840682509) and "The problems with illegible text in video games" (https://kotaku.com/the-problems-with-illegible-text-in-video-games-and-som-1825018305), as alternatives to the unreachable Eurogamer piece.
- PC Gamer "I am begging you to stop adding loot to games that don't need it" (https://www.pcgamer.com/i-am-begging-you-to-stop-adding-loot-to-games-that-dont-need-it/). It may hold the critique of loot tiers in grounded games.
- Witcher 3 / BG3 / DOS2 / Pathfinder rarity colour schemes: not reached; a wiki check on each is needed.

## Looked for, not found
- The full Eurogamer "tiny text" article: eurogamer.net refuses automated fetches and both netlify mirrors return 404.
- A designer or critic explaining *why* grounded RPGs avoid loot colours. None was found; Game Informer's Brevik piece gives no rationale either way.
- Rarity colours used by Witcher 3, DOS2, BG3, Pathfinder, Dragon Age and Elden Ring (not reached within the budget).
- Writing comparing parchment, dark translucent and wood/leather panels, or dark-on-light versus light-on-dark readability, specific to game menus.
- Numbers for RPG toast duration, screen position or stacking from any authoritative source. Celia Hodent's material on notification load was not reached.
- Reddit "best RPG UI" threads (not searched within the budget).
- Ubisoft / AbleGamers text-size figures.
