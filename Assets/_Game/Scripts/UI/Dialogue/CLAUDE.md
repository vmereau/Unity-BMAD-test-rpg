# CLAUDE.md — Assets/_Game/Scripts/UI/Dialogue

> NPC dialogue overlay. `DialoguePanel` is a direct `UICanvas` child (nested prefab; sibling after `Menus`, `Game` and the world-screen prefabs), not under the `Menus` canvas.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `DialogueUI` | Full dialogue panel: NPC name, response text (one node per window, no history), scrollable topic list, choice buttons, and keyboard shortcuts (1–9, 0). Implements `IPointerClickHandler` to advance text on click. |
| `DialogueReveal` | Static pacing rules: typewriter `VisibleCount` and the post-show `IsInputAllowed` grace. EditMode-tested. |
| `DialogueOptionFormat` | Static option-row rules: `Classify` (Trade / Teach by walking `nextNode`, ≤ 32 steps), `KeyLabel` (1–9, 0, null past slot 10), `TagText`, `State(seen, pickable)` (Normal / Asked / Unavailable), `Label` (`<noparse>` text + raw rich suffix; no key / tag), `CostLabel` / `ChoiceCostLabel` (unpayable parts in `UiSlate.Danger`, `ShortfallHex`), `OrderUnseenFirst`. EditMode-tested. |
| `DialogueOptionRowUI` | On `TopicButtonPrefab`: `Bind(key, label, tag, state)` paints the key cap (alpha 0 without a key, space kept), the outlined tag, and the label (bone / second colour); hover (pointer enter / exit) = 6 px bone bar + `RowSelected` fill on non-unavailable rows. `Button.transition` None. |

---

## DialogueUI Architecture

- **Three display states** (`DisplayState` enum): `Topics` (initial topic list), `Text` (NPC response), `Choices` (branching choice buttons).
- Input lifecycle (`InputSystem_Actions`) and cursor (open → `Unlock`, close → `Lock`): `Scripts/UI/CLAUDE.md`.
- Topic buttons are instantiated from `_topicButtonPrefab` into `_topicsContainer`; destroyed and recreated each time the topic list refreshes.
- Keyboard slots 1–9 and 0 map to choices via `_slotCallbacks[1..10]`; index 0 is unused. One `HandleSlot` handler serves all ten `DialogueOption*` actions (`_slotActions`). Options past slot 10 are still shown, unnumbered and click-only; **Farewell / Leave are always added** so the player can't be trapped — including a Leave row on a choice node whose options were all filtered out by memory gates.
- **Single advance path (Text state):** click, key 1, `UI/DialogueAdvance` (Space / Enter / Numpad Enter / E) and `_nextNodeButton` all go through `TryAdvance()` — first press completes a running typewriter reveal, the next runs `_slotCallbacks[1]` (the per-node advance action). Don't wire per-node listeners on `_nextNodeButton`; set `_slotCallbacks[1]`.
- **Input grace:** `SetState` (and completing a reveal) stamps `_shownAt`; keys, clicks and option buttons are ignored for `_inputGrace` (0.2 s, unscaled) after it. Escape is not gated.
- `_nextNodeButton` navigation is forced to **None** in `Awake`: a selected button would get the UI module's Submit (Enter) in the same frame as `DialogueAdvance` and skip a line.
- **One node = one window:** Text state shows only the current node's line in `ResponseText` (no history, no echo of the player's pick). Choices / Teach show the NPC prompt above the options.
- **Choice prompt = text-node line:** `Choice Text` has `ResponseText`'s style (bone, 24, Ellipsis; its `LayoutElement.preferredHeight` is capped at `_maxPromptLines` 4 lines by `CapHeight`, the line at `_maxLineLines` 10) and is typed out by the same reveal (`StartReveal(target, line)`, `_revealText`). While it reveals, the option rows are hidden via a `CanvasGroup` on `TopicsScrollView` (alpha 0, no raycasts); number keys, `DialogueAdvance` and panel clicks only complete the reveal (`SkipReveal` → `MarkShown`); a natural completion in `Update` also calls `MarkShown`, so the grace always applies once the rows appear. `CompleteReveal` always re-shows the rows (`ClearContents` relies on it).
- **Option list scroll:** `TopicsScrollView` ScrollRect sensitivity 30, thin bone `Scrollbar` (6 px, transparent track, `AutoHideAndExpandViewport`, spacing 4); `SetState` force-rebuilds `TopicsContent`, resets it to the top on every new list and sets the list's `LayoutElement.preferredHeight` = min(rows, `_optionsInset` + `_maxOptionsHeight` 250 ≈ 6 rows), after rebuilding the scroll view first so rows are measured at the width the auto-hidden scrollbar leaves. The gap under the hairline is `TopicsContent`'s top padding (`_optionsInset` 10): a viewport offset is reset by `AutoHideAndExpandViewport`; `ClearTopicButtons` deactivates rows before `Destroy` (deferred) so stale rows don't count in that frame's bounds.
- **Option rows:** every row goes through `DialogueOptionRowUI.Bind` with `DialogueOptionFormat.Label` / `KeyLabel` / `State`; a null action = Unavailable (greyed, no hover, key does nothing). Topics are ordered unseen → seen (`OrderUnseenFirst`), numbered in display order; choices keep authored order. Seen = `DialogueSystem.IsTopicSeen` / `IsChoiceSeen` (persisted, set on **pick** in `StartTopic` / `SelectChoice(choice, node)` — always pass the node). Trade / Teach-tagged options and teach choices are never greyed as seen. A seen row is only greyed (no ASKED word, removed on the user's call), so it looks like an Unavailable one until hovered. Teach rows take their price from `DialogueSystem.GetTeachQuote` (rebuilt with the rows, so it follows the stat after each purchase) and `GetTeachCostShortfall` for the cost parts in the danger colour; a stat at the trainer's cap has no price and stays pickable.
- **Row prefab** `TopicButtonPrefab` (built by the slate builder): `HorizontalLayoutGroup` padding 12/12/5/5, gap 14, min height 40, so rows grow with wrapped text: `HoverBar` (ignores layout), `Key` (30 tall well), `Tag` (torch 2 px outline + Barlow 18), `Label` (20, preferred width 0 + flexible 1 so it wraps). `TopicsContent` VLG spacing 2.
- **Advance label** `_nextNodeLabel`: "Continue" (more nodes), "End" (last node / forced line), "Trade" (shop node), shown in capitals after a `[SPACE]` key cap at the band's bottom right (`ResponseWrapper/AdvanceRow/NextNodeButtonPrefab`, Color Tint bone → torch on the word).
- Farewell / Leave read "Farewell" / "Leave" (no brackets since the slate band).
- **Teach Leave** plays the teach node's `nextNode` when set, else completes the topic.
- **Forced topic** (`OpenForcedTopic(npcName, thenTopics)`, then `DialogueSystem.StartTopic`): no topic list; `_forcedTopic` lets Escape close
  in any state and makes `RestoreTopics` close the dialogue instead (chain end / Leave). Reset by `Open()` / `OpenLine()` / `Close()`.
  An opening line before a forced topic (theft return) is a runtime `TextDialogueNode` built by `DialogueSystem` — no UI change.
  `thenTopics` (request `forcedTopicThenTopics`) leaves `_forcedTopic` false: the chain behaves like a picked topic (Escape only on the
  list) and its end shows the NPC's topics, re-queried by `RestoreTopics`.
- **Paid choices** (`ChoiceOption.goldCost`, `requiredItem`): `DialogueOptionFormat.ChoiceCostLabel` suffix (" (10g, Give Notice for …)"; `hideGoodsLabel` leaves the item out, for a lie about it),
  each part in the danger colour while unpayable; the row is Unavailable (greyed, no hover) while `DialogueSystem.CanAffordGold` or `HasChoiceItem` is false;
  `SelectChoice` returns false when the payment fails (the row does nothing). A `requiredCategory` row reads " (Food)" / " (Meal)"
  (`ChoiceGoodsName`, `HasChoiceGoods`); picking it opens `GiveItemUI` and `SelectChoice` returns false, and while that window
  is open `IsInputAllowed` is false. After a give whose choice ends the chain, `DialogueSystem` calls the public `RestoreTopics()`, unless the choice closed the
  dialogue (`ChoiceOption.closesDialogue`): both call sites check `IsOpen` first.
- **Forced line** (`OpenLine(npcName, line)`, NPC-initiated, e.g. a theft scold): opens straight in `Text` with no topic list; `_forcedLine` makes click, slot 1, `_nextNodeButton` and Escape all call `DialogueSystem.Close()`. Reset by `Open()` / `Close()`.

---

## Slate & Bone band (spec-dialogue-panel-slate-and-bone, UX pick 8A)

- Built by `Editor/UI/DialogueSlateLayoutBuilder` (`Tools/UI/Build Slate Dialogue`, idempotent; run after `Build Slate
  Inventory`, whose font and well sprite it uses). Change a constant there and rebuild; don't hand-edit the prefabs.
- `DialoguePanel` root = the band: anchored bottom centre, pivot bottom, x 440, 1040 wide, bottom edge y 1036;
  `VerticalLayoutGroup` (padding 32/32/20/18) + `ContentSizeFitter` (vertical preferred), so it grows upward with its
  content. Children: `Background` (slate 95 %, the click target that advances a line), `Edge` / `Hair` (framed card),
  `Header` (`NPCNameText` Barlow 26 torch, full width), `ContentArea` (VLG spacing 14: `Choice Text`,
  `TopicsScrollView` with a 38 % bone `Rule` on top, `ResponseWrapper`).
- `HideHudWhileOpen` on the root (`_hud` = `UICanvas/Game`, a `UICanvas` override): vitals and quick bar hide while
  talking; toasts, banner and subtitles stay (they ignore the HUD group).
- `NextNodeButtonPrefab` was saved as a nested instance of the row prefab: the builder unpacks it and strips the row
  parts, otherwise every row change (tag, row component) reaches the advance button.
- Previews: `UILayoutCapture.Capture("Dialogue")` (8A sample rows) and `"DialogueLine"` (a line + Continue).

---

## Dependencies

- `DialogueSystem` — provides `StartDialogueNode[]` and drives state transitions.
- `GameEventSO` channels for dialogue open/close wired via `DialogueSystem`.

---

## Gotchas

- `_cachedStartNodes` defaults to `Array.Empty<StartDialogueNode>()` — safe to iterate before any dialogue loads.
- `_nextNodeButton` advances text-state nodes; it is shown/hidden depending on `DisplayState`.
- `ClearContents()` hides `_choiceNodeText` — every Choices-state method must re-show it via `ShowChoicePrompt()`.
- The key that closes a dialogue fires in an input callback **before** `Update`, with the cursor already relocked — `PlayerStateManager.DialogueEndedThisFrame` (part of `IsBusy`, also checked by `InteractionSystem`) stops it from jumping, attacking or re-interacting that frame.
- Typewriter uses TMP `maxVisibleCharacters` with `ForceMeshUpdate(true)` to count characters (rich-text tags excluded). `StartReveal` rebuilds the band's layout first: the text overflows with an Ellipsis, so a mesh built in the previous (shorter) rect counts only what fitted there.
- Do **not** destroy `_topicsContainer` children directly — call the dedicated clear method to avoid stale `UnityAction` callbacks on the button prefab instances.
