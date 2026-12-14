---
title: 'Remove the "[ESC] LEAVE" hint from the dialogue box'
type: 'chore'
created: '2026-12-14'
status: 'done'
baseline_commit: '0db83d12e26d932642251c842f520e73a245cf30'
context: ['{project-root}/Assets/_Game/Scripts/UI/Dialogue/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The "[ESC] LEAVE" key-cap hint in the dialogue box header (top right) looks odd and is badly placed
(playtest `docs/Playtest/2026-12-14/003-remove-esc-leave-hint-in-dialogue.md`).

**Approach:** Remove the hint entirely: the `EscapeHint` object from the dialogue builder and `DialoguePanel`, the
`_escapeHint` field and its toggling in `DialogueUI`, and its mentions in previews and docs. Escape keeps closing the
dialogue exactly as today.

## Boundaries & Constraints

**Always:** Escape behaviour unchanged (topic list, forced line, forced topic). The "Leave" choice rows stay. The
builder stays idempotent: a rerun deletes a leftover `Header/EscapeHint`.

**Ask First:** Replacing the hint with another affordance.

**Never:** Touching the "SPACE CONTINUE" hint or the topic list.

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- `_escapeHint` field (L42), toggled in `SetState` (~L413)
- `Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs` -- `BuildEscapeHint` (~L258), called ~L219, wired ~L236
- `Assets/_Game/Prefabs/UI/Dialogue/DialoguePanel.prefab` -- built `Header/EscapeHint`
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- `DialogueLine` preview hides `DialoguePanel/Header/EscapeHint` (L77)
- `Assets/_Game/Scripts/UI/Dialogue/CLAUDE.md` -- "Escape hint" bullet (L33), header layout line (L57)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- delete `_escapeHint` and its `SetActive` block
- [x] `Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs` -- drop `BuildEscapeHint` and its wiring; destroy an existing `Header/EscapeHint` on rebuild
- [x] `DialoguePanel.prefab` -- rerun the dialogue builder (or delete the child) so the hint is gone
- [x] `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- remove the hidden path
- [x] `Assets/_Game/Scripts/UI/Dialogue/CLAUDE.md` -- remove the bullet and the header mention

**Acceptance Criteria:**
- Given a dialogue open on the topic list, when looking at the header, then only the NPC name is shown, and Escape
  still closes the dialogue.
- Given the project compiles, when EditMode tests run, then all pass (grep `Assets/Tests/` for `EscapeHint` first).

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- `DialogueLine` / topic-list layout preview: no hint in the header.

## Suggested Review Order

**Builder: the header holds only the name**

- Rerun deletes a leftover hint, so the builder stays idempotent; the name now spans the header.
  [`DialogueSlateLayoutBuilder.cs:209`](../../Assets/_Game/Editor/UI/DialogueSlateLayoutBuilder.cs#L209)

- Built prefab: `Header/EscapeHint` subtree and the `_escapeHint` key gone, name inset 220 → 0.
  [`DialoguePanel.prefab`](../../Assets/_Game/Prefabs/UI/Dialogue/DialoguePanel.prefab)

**Runtime: field and toggle removed, Escape unchanged**

- `SetState` no longer toggles a hint; nothing else changed in it.
  [`DialogueUI.cs:388`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L388)

- Escape still closes on the topic list, a forced line and a forced topic.
  [`DialogueUI.cs:173`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L173)

**Previews and docs**

- `DialogueLine` preview no longer hides a removed path.
  [`UILayoutCapture.cs:77`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L77)

- Dialogue band row and screen catalog drop the hint.
  [`UI_METRICS.md:40`](../../Assets/_Game/Art/UI/UI_METRICS.md#L40)

- Escape hint bullet removed, header line updated.
  [`CLAUDE.md:56`](../../Assets/_Game/Scripts/UI/Dialogue/CLAUDE.md#L56)
