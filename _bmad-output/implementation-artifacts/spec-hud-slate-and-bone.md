---
title: 'In-play HUD and its feedback in the Slate & Bone look'
type: 'feature'
created: '2026-12-12'
status: 'in-review'
baseline_commit: '7a4341bb9d299505421ba8dc6c045a4a228f6f2b'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.decision-log.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-inventory-slate-and-bone-proof.md'
  - '{project-root}/Assets/_Game/Scripts/UI/HUD/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The HUD still has the pre-Slate look (bottom-centre bars and quick bar, a dark card over the target, speech bubbles over heads, one row per toast). Two gaps are also open: HUD feedback can't be seen while the Inventory tab is open, and world-space NPC labels show through open menus.

**Approach:** Restyle and re-place every HUD element to the decision-log picks: **7A** split corners, **9C** barks as a bottom subtitle with the speaker's name, **10B** toasts as grouped cards with a small heading, held 3 s. An idempotent editor builder does the restyle. While the Inventory tab is open the feedback layers stay visible and the vitals dock beside the paper doll. Name labels hide whenever the cursor is unlocked. The NPC focus name is restyled too.

## Boundaries & Constraints

**Always:**
- Reuse: `UiSlate` tokens (add `HealthFill #B4483D`, `HealthPending #6E2C26`, `StaminaFill #C9A24A`), Barlow Condensed in capitals for headings and names, LiberationSans body ≥ 18 px (only key labels on quick-bar slots are smaller), `UI_SlateWell` for wells / key badges, `UI_OutlineFrame` for edges. Built by `Tools/UI/Build Slate HUD` (`HudSlateLayoutBuilder`), written like `InventorySlateLayoutBuilder`, reusing its helpers.
- Layout at 1920×1080 (`build_directions.py` B_CSS HUD + `build_b_compare2.py`):
  - **Vitals:** bottom left, `Vitals` group at x 60, 340 wide. HP bar at y 984 and stamina at y 1002, each 14 tall with a 2 px bone edge on a well track; XP bar at y 1020, 5 tall, bone fill. No numbers on the bars. Status icons above the bars at y 912: 40 px slate wells with an 18 px time label under each.
  - **Quick bar:** bottom right. Six 60 px wells, gap 6, right edge at x 1860, y 976. Key digit on a small bone tab in the top-left corner. Stack count 18 px everywhere.
  - **Toasts:** right edge, 380 wide, right edge at x 1860, from y 300 down.
  - **Subtitles:** bottom centre, max width 1000, bottom edge at y 950, stacking upward.
- **Toast cards (10B):** slate 90 % fill, 3 px bone bar on the right edge, heading (Barlow 18 caps, second text; danger for refusals), one or more 18 px lines, an optional torch XP line. Grouping is in the matrix.
- **Barks (9C):** the speaker's name (Barlow 20 caps, torch) over the line (25 px, bone) on a well backing at 85 %. Nothing is drawn over the head.
- **Prompt card:** slate 90 %, the key in a 32 px well with a bone edge, verb 20 bone, name 18 second text, reason 18 italic, illegal tint = danger. Its behaviour does not change.
- **Quest banner:** Barlow label tinted per kind with a 4 px bar under it (it grows as the divider does today), title Barlow 46 bone. Its timing, queue and sound do not change.
- **Clock** (top right), **pickpocket meter**, **witness eye** and **crosshair**: re-coloured to the tokens. The meter's track and notches become flat bars and ticks, with 18 px labels.
- **NPC focus name (`EntityUI`):** Barlow caps in bone with a dark underlay; the HP bar is a well track with a bone edge.
- The contextual HUD stays as it is: no minimap, no quest markers, and nothing that is shown only in some contexts becomes permanent.

**Ask First:** Any Meshy generation (cost first). A change to the dialogue panel, a world screen, or a tab other than the Inventory dock.

**Never:** `generate_image` / OpenRouter, a `CanvasScaler` on `UICanvas`, `Cursor.*` (use `CursorManager`), non-TMP text, a boxed tab strip, a lozenge rail, a centred title over a rule with a lozenge (the quest banner's `UI_QuestDivider` goes), pausing the game for the inventory, hand-edited prefabs.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| XP grouped | XP +40, then +10 within 3 s | One EXPERIENCE card, line "+50 experience", hold restarted | N/A |
| Items grouped | "Received: Iron Ingot", then "Received: Healing Draught" | One RECEIVED card with two lines, "Iron Ingot" and "Healing Draught" | Text without the prefix is shown as is |
| Line cap | A 5th line joins a card | Oldest line dropped (4 max) | N/A |
| Repeat refusal | "You need the Smithing skill" twice | NOT POSSIBLE card keeps one line; hold restarted | N/A |
| Kinds | Unlock / save / recipe / meal bonus / gold / level up | UNLOCKED "Door" · GAME verbatim · RECIPE LEARNED dish · PERMANENT BONUS bonus text · RECEIVED "Gold +N" · EXPERIENCE "Level up!" | N/A |
| Quest / titled | Quest step progress; pickpocket result | Card heading = quest title (or toast title); update in place and XP-line rules as today | N/A |
| Card cap | 5th card | Oldest card removed (4 max) | N/A |
| Bark behind | Guard 10 m behind the camera barks | Subtitle "DOCK GUARD" + line at the bottom centre | Speaker without a name: line only |
| Bark far | Speaker 30 m away | Not shown | N/A |
| Bark hidden | Dialogue open, or game paused (timeScale 0) | Hidden; shows again if still holding | N/A |
| Barks stack | 2 speakers; a 4th speaker | Two entries, newest at the bottom; 4th → oldest dropped (3 max). Same speaker → replaced in place by priority, as today | N/A |
| Inventory open | Press I during play | Vitals docked under the paper doll; subtitles, banner and toasts visible; quick bar docked as today; on close all restored | Also restored when closed by death / load / another tab |
| Menus | Any screen unlocks the cursor | No world-space name labels | Shown again on the next scan after closing |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs` -- toast stack; plain + quest + titled entries, dedup, XP consumption
- `Assets/_Game/Scripts/UI/HUD/QuestProgressToastUI.cs` + `Prefabs/UI/QuestProgressToast.prefab` -- quest entry (heading / reason / XP) → becomes the one card for every toast
- `Assets/_Game/Scripts/UI/HUD/SpeechBubbleUI.cs`, `SpeechBubbleEntryUI.cs`, `SpeechBubbleRules.cs`, `Prefabs/UI/SpeechBubble.prefab` -- world-anchored bubbles → subtitles
- `Assets/_Game/Scripts/UI/HUD/ActionBarDockUI.cs`, `ActionBarSlotUI.cs` -- quick-bar dock, 12/18 px stack-count switch
- `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- `AddHider` + quick-bar dock on open / close (lines ~112–119)
- `Assets/_Game/Scripts/World/InteractionSystem.cs` -- name-range scan shows `EntityUI` even with the cursor unlocked
- `Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs` -- helpers (`EditPrefab`, `Child`, `Flat`, `Frame`, `TopLeft`, `BodyText`), font paths, well / frame sprites
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` (`Game` branch), `HealthBar` / `StaminaBar` / `ExperienceBar` / `StatusEffectIcon` / `InteractionPrompt` / `QuestBanner` / `ActionBar*` prefabs, `Prefabs/Entities/Entity_base.prefab` (`EntityUICanvas`)
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- `HUD` preview

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/UiSlate.cs` -- add the three bar tokens -- one colour source
- [x] `Assets/_Game/Scripts/UI/HUD/ToastRules.cs` (new, pure) -- `ToastKind`, heading per kind, item-line prefix strip, add-line (dedup newest, cap 4), XP total line -- testable grouping
- [x] `Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs` + `QuestProgressToastUI.cs` -- every toast is a card (`_cardPrefab` ← `_questToastPrefab` via `FormerlySerializedAs`; lines = body text). Join the visible card with the same key (kind / quest step / titled title). Cards cap at 4. Container lays out child heights. `NotificationToast.prefab` retired -- 10B
- [x] `Assets/_Game/Scripts/UI/HUD/SpeechBubbleUI.cs` + `SpeechBubbleEntryUI.cs` + `SpeechBubbleRules.cs` -- bottom stack instead of world anchoring. Name resolved once per request (`IInteractable.NameTag` up the speaker). Pure `IsSubtitleVisible(distSqr, maxSqr, paused, inDialogue)`. `_playerState` is a `Player.prefab` override. Max 3. Own sorting + `ignoreParentGroups` -- 9C
- [x] `Assets/_Game/Scripts/UI/HUD/ActionBarDockUI.cs` → `HudDockUI.cs` (same GUID) -- generic `Dock` / `Undock` (move + `ignoreParentGroups`); drop `ActionBarSlotUI.SetLargeStackCount` -- one dock for the quick bar and the vitals
- [x] `Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs` -- dock / undock `_vitalsDock` at `_vitalsDockPoint` alongside the quick bar -- vitals in the inventory
- [x] `Assets/_Game/Scripts/World/InteractionSystem.cs` -- with the cursor unlocked, hide every shown `EntityUI` each frame and skip the name scan -- no labels through menus
- [x] `Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs` (new) -- `Tools/UI/Build Slate HUD`: Barlow underlay material, every element above, the `Vitals` group, the inventory `VitalsDock` marker, `EntityUI` restyle, `UICanvas` wiring. Idempotent -- the layout
- [x] `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- HUD preview shows a sample card and subtitle -- offline check
- [x] `Assets/Tests/EditMode/ToastRulesTests.cs`, `SpeechBubbleRulesTests.cs` -- matrix rows for grouping, cap, dedup, XP total, kinds, subtitle visibility; update `MealBonusTests` / `PlayerRewardItemTests` if they assert old toast text
- [x] `Scripts/UI/HUD/CLAUDE.md`, `Art/UI/UI_METRICS.md`, `Prefabs/UI/CLAUDE.md`, `Scripts/UI/Inventory/CLAUDE.md`, `deferred-work.md` -- record the new layout and dock; mark the two deferred items settled

**Acceptance Criteria:**
- Given play at 1920×1080, when nothing is focused, then the bars sit bottom left, the quick bar bottom right and the clock top right, all in Slate & Bone, and nothing echoes the Gothic Remake.
- Given a quick-bar potion, when I press its key or drag an item onto a slot, then it behaves as before.
- Given focus on an NPC, an item and a downed body, when shown, then the prompt card and execute row behave as before in the new look.
- Given the EditMode suite, when run, then all tests pass and the console has no `error CS`.

## Design Notes

- Barks reuse `OnSpeechBubbleRequested` unchanged: no emitter changes. The subtitle stays readable over the inventory or a container, covering the column bottom for ~3 s. This is accepted, to be judged in game.
- Vitals dock: a `VitalsDock` marker under the paper doll in `InventoryUI.prefab`, placed so the status-icon row clears the lowest well; checked in the capture.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all pass; `read_console` shows no `error CS`
- `return Game.Editor.HudSlateLayoutBuilder.Build();` twice -- expected: the second run changes nothing (idempotent)
- `Game.Editor.UILayoutCapture.Capture("HUD")` -- expected: corners match the mockup

**Manual checks:**
- Play mode screenshots: HUD idle; prompt on an NPC; a grouped toast stack; a bark subtitle; inventory open with the vitals docked and a toast; the game menu open with no name labels. Then wait for Valentin's verdict in game before `done`.

## Suggested Review Order

**Toast cards grouped by kind (10B)**

- Entry point: one card per kind, a new message joins it as a line.
  [`NotificationToastUI.cs:282`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L282)

- Pure grouping rules: dedup newest, 4-line cap, summed XP line kept first.
  [`ToastRules.cs:67`](../../Assets/_Game/Scripts/UI/HUD/ToastRules.cs#L67)

- A joined card becomes newest for the 4-card cap, keeps its stack place.
  [`NotificationToastUI.cs:319`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L319)

- Load drops quest cards; other cards stop taking lines (no XP across a load).
  [`NotificationToastUI.cs:186`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L186)

- The single card type gains a danger heading for refusals.
  [`QuestProgressToastUI.cs:51`](../../Assets/_Game/Scripts/UI/HUD/QuestProgressToastUI.cs#L51)

**Bark subtitles (9C)**

- Bottom-centre stack replaces world anchoring; hidden entries go inactive.
  [`SpeechBubbleUI.cs:140`](../../Assets/_Game/Scripts/UI/HUD/SpeechBubbleUI.cs#L140)

- Speaker name taken from the interactable's name tag.
  [`SpeechBubbleUI.cs:169`](../../Assets/_Game/Scripts/UI/HUD/SpeechBubbleUI.cs#L169)

- Pure visibility: range, pause, dialogue.
  [`SpeechBubbleRules.cs:53`](../../Assets/_Game/Scripts/UI/HUD/SpeechBubbleRules.cs#L53)

**Inventory dock and menu labels**

- Generic dock (renamed, same GUID) shared by the quick bar and the vitals.
  [`HudDockUI.cs:22`](../../Assets/_Game/Scripts/UI/HUD/HudDockUI.cs#L22)

- Vitals docked under the paper doll on open, released on close / disable.
  [`InventoryUI.cs:118`](../../Assets/_Game/Scripts/UI/Inventory/InventoryUI.cs#L118)

- Name labels hidden every frame while the cursor is unlocked.
  [`InteractionSystem.cs:139`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L139)

**Layout builder (7A)**

- Idempotent entry: shadow material, prefab skins, canvas layout, wiring.
  [`HudSlateLayoutBuilder.cs:58`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L58)

- UICanvas placement: vitals group, quick bar, toasts, subtitle layer, clock, meter.
  [`HudSlateLayoutBuilder.cs:519`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L519)

- Toast card and subtitle skins.
  [`HudSlateLayoutBuilder.cs:384`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L384)
  [`HudSlateLayoutBuilder.cs:439`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L439)

**Peripherals**

- HUD preview shows sample cards and a subtitle.
  [`UILayoutCapture.cs:285`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L285)

- Grouping, cap, dedup, keys and subtitle visibility tests.
  [`ToastRulesTests.cs:10`](../../Assets/Tests/EditMode/ToastRulesTests.cs#L10)
  [`SpeechBubbleRulesTests.cs:69`](../../Assets/Tests/EditMode/SpeechBubbleRulesTests.cs#L69)
