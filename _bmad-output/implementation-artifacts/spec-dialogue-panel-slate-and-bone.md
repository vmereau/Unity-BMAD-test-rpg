---
title: 'Dialogue panel in the Slate & Bone look (8A band)'
type: 'feature'
created: '2026-12-12'
status: 'in-review'
baseline_commit: '45e47fe6d8a98002340c960323afa51e196d9ed3'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.decision-log.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-inventory-slate-and-bone-proof.md'
  - '{project-root}/Assets/_Game/Scripts/UI/Dialogue/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The item screens and the HUD use the accepted Slate & Bone look, but the dialogue panel is still a black 75 % box with brass-tinted text buttons and "1." / "[Trade]" written into the option text.

**Approach:** Rebuild the panel to pick **8A** (`.working/b-compare-2.html`): one framed slate band at the bottom centre holding the speaker's name, the line and numbered option rows with key caps. The HUD is hidden while talking. All dialogue behaviour stays.

## Boundaries & Constraints

**Always:**
- Reuse `UiSlate` colours, Barlow Condensed heading capitals, body ≥ 18 px, `UI_SlateWell` key caps (as the prompt card), the framed card (2 px bone edge + 1 px hairline 6 px out) and the selected-row look (6 px bone bar + `RowSelected` fill). Built by `Tools/UI/Build Slate Dialogue` (`DialogueSlateLayoutBuilder`, idempotent, helpers from `InventorySlateLayoutBuilder` / `HudSlateLayoutBuilder`). No hand-edited prefabs.
- Band at 1920×1080: x 440, w 1040, bottom edge y 1036. Its height follows its content, growing upward, top never above y 500. Slate 95 %, padding 20 / 32 / 18. Speaker name: Barlow 26, torch. Line and choice prompt: 24, bone. Options under a bone hairline (38 %).
- Option row: min 40 tall, gap 14. Key cap (30 tall, bone edge, Barlow 18 digit; none past slot 10, its space kept), tag, text 20 bone (wraps), "ASKED" word at the right end. A tag is an outlined word (Barlow 18 caps, torch text and 2 px torch edge): TRADE / TEACH.
- Row states: hover on a pickable row = bone bar + raised fill. Asked (seen) = text in second colour + ASKED. Unaffordable = text in second colour, missing cost parts in `Danger`, today's wording ("(10g, Notice for Dace)"), no hover, not pickable.
- Options list shows at most 6 rows' height, then scrolls (thin bone scrollbar).
- Text state: line, then bottom-right a `[SPACE]` key cap + CONTINUE / END / TRADE (Barlow 20 caps), clickable = `_nextNodeButton`.
- `[ESC] LEAVE` hint (18, second colour) at the band's top right, only while Escape closes the dialogue (topic list, forced line, forced topic).
- HUD hidden while the panel is open (`HideHudWhileOpen` on the panel root); toasts, quest banner and subtitles still show.
- Kept: keys 1–9 / 0, Space / Enter / E / 1 / click to advance, typewriter reveal + 0.2 s input grace, unseen-first topics, Farewell / Leave always present, forced line / topic, paid / give / teach choices, the Give window drawn over the band and taking its input.

**Ask First:** Any Meshy generation (cost first). Any change to dialogue rules (`DialogueSystem`), the HUD elements themselves or another screen.

**Never:** `generate_image` / OpenRouter, `CanvasScaler`, `Cursor.*` (only `CursorManager`), non-TMP text, glyphs the body font lacks (✓ ❖), boxed tab strip, lozenge rail, centred title over a rule with a lozenge, a screen scrim, new dialogue features (history, portraits, barks in the band).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| New topic | Slot 1, unseen, no tag | `[1]` cap · "The dock tally" bone | N/A |
| Trade topic | Leads to a shop node | `[2]` · TRADE tag · text; never ASKED | N/A |
| Asked topic | Seen, no tag | Second-colour text + ASKED, sorted after unseen | N/A |
| Unaffordable | 10g choice, player has 5g | Second-colour text, " (10g)" in danger, key and click do nothing, no hover | N/A |
| Teach short of LP | Teach choice, LP short | Same as unaffordable; LP part in danger | N/A |
| 11th option | Farewell at slot 11 | No cap (space kept), click-only | N/A |
| Many options | 9 topics + Farewell | 6 rows shown, list scrolls; band top ≥ y 500 | N/A |
| Text node | More nodes follow | Line + `[SPACE] CONTINUE`; End on last, Trade on shop | N/A |
| Escape hint | Topic list / forced line or topic / mid-chain | Hint shown / shown / hidden | N/A |
| Give window | Give choice picked | Give window over the band; band keys ignored | N/A |
| HUD | Dialogue open → closed | Vitals + quick bar hidden → shown | Also shown again on close by knockout / close request |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- states, option rows (`AddOptionButton`), reveal, keys, `SetState` list rebuild
- `Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs` -- pure label / cost / classify rules (label today embeds key and tag)
- `Assets/_Game/Prefabs/UI/Dialogue/DialoguePanel.prefab`, `TopicButtonPrefab.prefab` -- rebuilt; panel root = `_panel` (toggles itself); 4 placeholder rows in `TopicsContent`
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` -- `DialoguePanel` instance carries anchor overrides (0.2135–0.7865 × 0.15–0.4278) to replace; `Game` = `HudVisibilityUI`
- `Assets/_Game/Scripts/UI/HUD/HideHudWhileOpen.cs` -- HUD hider on a self-toggling root
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs`, `HudSlateLayoutBuilder.cs`, `TwoListSlateLayoutBuilder.cs` -- helpers, prompt key well, framed card
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- previews
- `Assets/Tests/EditMode/DialogueOptionFormatTests.cs`, `GiveItemRulesTests.cs`, `QuestItemTests.cs` -- assert today's label / `#A8473B`

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs` -- `Label(text, richSuffix)` (no key / tag), `KeyLabel(slot)`, `TagText(tag)`, `State(seen, pickable)` → Normal / Asked / Unavailable, shortfall colour = `UiSlate.Danger` -- row content stays pure and testable
- [x] `Assets/_Game/Scripts/UI/Dialogue/DialogueOptionRowUI.cs` (new) -- on the row prefab: `Bind(key, label, tag, state)`, paints cap / tag / text / ASKED, hover bar + fill only when pickable -- the row
- [x] `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- bind rows through `DialogueOptionRowUI`, pass seen and pickable separately, cap the list at 6 rows' height after each rebuild, show the Escape hint per state -- panel behaviour
- [x] `Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs` (new) -- the band, row prefab, advance control, Escape hint, scrollbar, placeholder rows removed, `HideHudWhileOpen` wired to `Game`, instance rect overrides replaced in `UICanvas` -- the layout
- [x] `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- `Dialogue` preview: topic list with the matrix rows, and a text line -- offline check
- [x] `Assets/Tests/EditMode/DialogueOptionFormatTests.cs` (+ `GiveItemRulesTests`, `QuestItemTests` colour) -- matrix rows for label, key past 10, tag text, states, danger colour
- [x] `Scripts/UI/Dialogue/CLAUDE.md`, `Scripts/UI/HUD/CLAUDE.md`, `Art/UI/UI_METRICS.md`, `deferred-work.md` -- record layout, row, HUD hider, deferrals

**Acceptance Criteria:**
- Given a talk with an NPC in play, when the topic list, a text line, a choice node and a teach node show, then each matches the 8A structure and every key / click works as before.
- Given a give choice, when the Give window opens, then it draws over the band and Give / Cancel behave as before.
- Given the EditMode suite, when run, then all tests pass and the console has no `error CS`.

## Design Notes

The tag is a separate outlined element, not rich text: TMP can't draw a box around a word. The key and tag leave the label string, so `Label` only escapes text and appends the cost suffix.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- all pass; `read_console` has no `error CS`
- `return Game.Editor.DialogueSlateLayoutBuilder.Build();` twice -- the second run changes nothing
- `Game.Editor.UILayoutCapture.Capture("Dialogue")` -- matches 8A

**Manual checks:**
- Play-mode screenshots: topic list (new, Trade, asked, hover), a text line, a paid choice the player can't afford, a teach node, the Give window over the band, HUD back after close. Valentin judges in game before `done`.

## Spec Change Log

- **Implementation deviations (no loopback):** "[Farewell]" / "[Leave]" read "Farewell" / "Leave" (8A shows no brackets;
  the frozen block doesn't name them). `NextNodeButtonPrefab` was a nested instance of the row prefab, so the builder
  unpacks it and strips the row parts. A second preview, `DialogueLine`, shows the text state. The editor play scenario
  was left on Test Sandbox after the play check.
- **Review (iteration 1), patches only:** rule gap moved from the viewport offset (reset by the ScrollRect) to
  `TopicsContent` top padding, and the list cap counts it; `StartReveal` rebuilds the band before counting characters
  (an Ellipsis text in the previous line's rect counted short, 0 on a session's first line); the line cap measures
  `maxLines` real lines; the scroll view is rebuilt before the rows are measured; row `OnDisable` no longer toggles a
  child; the builder checks all three prefabs before editing any; the preview measures the rows like the game; stale
  "[Leave]" / "dimmed" / "red" wording fixed in the docs. Deferred: Escape hint while a Give window opened from a
  forced topic owns Escape.

## Suggested Review Order

**Row model**

- The three row states and the key / tag rules every row is bound from.
  [`DialogueOptionFormat.cs:71`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueOptionFormat.cs#L71)

- One row paints key cap, tag, label, ASKED; hover only on pickable rows.
  [`DialogueOptionRowUI.cs:35`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueOptionRowUI.cs#L35)

**Panel behaviour**

- Each option goes through the row component; null action = Unavailable.
  [`DialogueUI.cs:532`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L532)

- List height capped at ~6 rows; Escape hint follows `HandleCancel`'s rule.
  [`DialogueUI.cs:390`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L390)

- Line / prompt capped in lines, band laid out before the typewriter counts.
  [`DialogueUI.cs:443`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L443)

**Builder (prefabs)**

- Entry: preflight, then row, panel, canvas, each idempotent.
  [`DialogueSlateLayoutBuilder.cs:36`](../../Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs#L36)

- Advance button unpacked from the row prefab and stripped.
  [`DialogueSlateLayoutBuilder.cs:332`](../../Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs#L332)

- UICanvas instance placed and HUD hider wired to `Game`.
  [`DialogueSlateLayoutBuilder.cs:413`](../../Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs#L413)

**Peripherals**

- Preview sample rows (8A) and the text-state preview.
  [`UILayoutCapture.cs:291`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L291)

- Key, tag, state and danger-hex tests.
  [`DialogueOptionFormatTests.cs:104`](../../Assets/Tests/EditMode/DialogueOptionFormatTests.cs#L104)
