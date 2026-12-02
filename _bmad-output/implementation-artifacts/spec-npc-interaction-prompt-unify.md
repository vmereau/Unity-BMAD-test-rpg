---
title: 'One NPC interaction prompt: Loot + Execute together, Pickpocket shown disabled with a reason'
type: 'feature'
created: '2026-12-02'
status: 'done'
baseline_commit: 'b4d13593'
context:
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** On an unconscious NPC, `[E] Loot` comes from the interaction focus (3 m, needs items) and `[F] Execute` from `PlayerExecution` (1.8 m, 70° cone from the player's facing, weapon drawn, nearest-body fallback with no focus), so which rows show is erratic. Sneaking behind an NPC that is too far or has empty pockets falls back to `Talk`, which starts unwanted dialogues.

**Approach:** The interaction focus alone picks the NPC; the card shows every row it offers. A row can be **disabled** (dimmed, reason line under it, its key does nothing). Execute follows the focused body only, needs no drawn weapon, and is disabled "Too far from target" outside stomp reach. Once the pickpocket intent holds, `Pickpocket` replaces Talk / Wake, disabled "Too far from target" or "Target has nothing to pickpocket" when it can't run.

## Boundaries & Constraints

**Always:** Pickpocket intent = player sneaking, pickpocket skill learned, NPC alive, non-hostile, out of combat, not incapacitated, mark state not `Alert`, not suspicious, and its theft sight misses the player. Intent false → prompt exactly as today (Talk / Wake / nothing). Rename `PickpocketMarkState.None` → `Alert` (reacting: suspicious, warning, searching, watching, pursuing, confronting, intercepting, looting, post-catch glare; also down / not started). A disabled row never runs its action. The illegal (red) look applies only to an available Pickpocket. Pure rules live in static classes with EditMode tests.

**Ask First:** Changing pickpocket difficulty, reach or stomp distance values; any new disabled reason beyond the three named here; changing the Execute clip / animator.

**Never:** No reasons for wary or reacting NPCs. No Execute target without a focus. No change to dead-body looting, hostile NPCs, containers or doors.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Unconscious, loot, in stomp reach | focused, ≤ 1.8 m, any weapon state | `[E] Loot` + `[F] Execute`, both enabled | N/A |
| Unconscious, no loot | focused | Only `[F] Execute` row | N/A |
| Unconscious, out of stomp reach | focused at 2.5 m | `[E] Loot` enabled + `[F] Execute` disabled "Too far from target"; F does nothing | N/A |
| Dead body with loot | focused | `[E] Loot` only (not executable) | N/A |
| Player attacking / blocking / dodging | focused unconscious body | `[F]` row hidden while it lasts | N/A |
| Sneak behind, in reach, pockets reachable | intent true, ≤ 1.5 m | `[E] Pickpocket` red, starts attempt | N/A |
| Sneak behind, too far | intent true, 1.5–3 m, pockets reachable | `Pickpocket` disabled "Too far from target"; E does nothing | N/A |
| Sneak behind, nothing reachable | intent true, any distance | `Pickpocket` disabled "Target has nothing to pickpocket" (wins over too far) | N/A |
| Asleep NPC, sneak, too far | intent true | Disabled Pickpocket, never Wake | N/A |
| NPC wary / reacting / sees player / untrained | intent false | Talk / Wake as today | N/A |
| Unwired pickpocket channel | NPC without `_onPickpocketRequested` | Talk as today | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/IInteractable.cs` -- add default `DisabledReason => ""`
- `Assets/_Game/ScriptableObjects/Events/GameEventSO_InteractionFocus.cs` -- `InteractionFocusData` payload
- `Assets/_Game/Scripts/World/InteractionSystem.cs`, `InteractionFocus.cs` -- focus scan, `HasFocusChanged`, E press
- `Assets/_Game/Scripts/AI/EntityPresence.cs`, `AI/NPC/NPCPresence.cs` -- verbs, `CanInteract`, `CanPickpocket`, `Interact`
- `Assets/_Game/Scripts/World/PickpocketRules.cs` -- `CanPrompt` gate, `PickpocketMarkState`
- `Assets/_Game/Scripts/AI/EntityBrain.cs` (`GetPickpocketMarkState`), `Scripts/Player/PlayerPickpocket.cs` (uses `None`, `CanPickpocket`)
- `Assets/_Game/Scripts/Combat/PlayerExecution.cs`, `ScriptableObjects/Config/CombatConfigSO.cs`, `Scripts/Player/PlayerStateManager.cs` (`EvaluateCanExecute`)
- `Assets/_Game/Scripts/UI/HUD/InteractionPromptUI.cs`, `Prefabs/UI/InteractionPrompt.prefab` (Card → PrimaryRow / ExecuteRow → KeyBadge + Texts)
- Tests: `Assets/Tests/EditMode/PickpocketRulesTests.cs`, `ExecuteTests.cs`, `InteractionSystemTests.cs`

## Tasks & Acceptance

**Execution:**
- [x] `PickpocketRules.cs` -- rename `None` → `Alert`; replace `CanPrompt` with `PromptState(...)` → `PickpocketPrompt { Hidden, Available, TooFar, NothingToSteal }` per the matrix -- one pure gate
- [x] `EntityBrain.cs`, `PlayerPickpocket.cs` -- follow the rename
- [x] `IInteractable.cs`, `InteractionFocusData`, `InteractionFocus.HasFocusChanged`, `InteractionSystem.cs` -- carry `disabledReason`; refresh focus when it changes; E with a reason does nothing
- [x] `EntityPresence.cs` -- `CanInteract` also true for an executable unconscious body (`EntityHealth.CanBeExecuted`) so empty bodies take focus
- [x] `NPCPresence.cs` -- per-frame cached `PickpocketPrompt`; `CanPickpocket` = Available; verb / `DisabledReason` / `CanInteract` / `IsIllegalAction` / `Interact` per the matrix
- [x] `PlayerStateManager.cs` -- drop `isInCombat` from `EvaluateCanExecute`
- [x] `PlayerExecution.cs` -- target = focused `IExecutable` only (remove overlap scan + cone); expose `IsTargetInReach` (flat `executeRange`, `executeVerticalReach`, line of sight); F starts only when in reach
- [x] `CombatConfigSO.cs` -- remove `executeConeHalfAngle`, `executeScanPadding`
- [x] `InteractionPromptUI.cs` + prefab -- reason text per row (under the verb), dimmed key badge + verb when disabled; primary row only when the verb is non-empty; execute row polls `CurrentTarget` / `IsTargetInReach`; anchor on the chest (`CurrentTargetPoint` + `_executeAnchorHeight`) whenever the execute row shows (kept: a body's first collider can be a disabled standing capsule)
- [x] Tests -- `PromptState` cases for every matrix row; `EvaluateCanExecute` without combat; `HasFocusChanged` on a reason change
- [x] Docs -- `Combat/EXECUTE.md`, `UI/HUD/CLAUDE.md` (InteractionPromptUI), `World/INTERACTION.md`, `Player/CLAUDE.md` where they describe the old rules

**Acceptance Criteria:**
- Given an unconscious NPC with loot in focus and the weapon sheathed, when the player holds F within 1.8 m, then the stomp plays and kills it.
- Given any NPC in focus, when the focus is unchanged, then the rows shown never flicker between scans (same inputs → same rows).
- Given a disabled Pickpocket, when the player presses E, then no dialogue, wake or attempt starts.

## Design Notes

Disabled reasons are plain strings from the interactable, so the HUD stays generic. `NothingToSteal` wins over `TooFar`: walking closer would not help. Execute reach stays player-centred (the stomp slide covers ≤ 1.8 m); only the facing cone goes, since `AlignStance` already turns the player.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all pass
- Unity MCP `read_console` after compile -- expected: no errors

**Manual checks (if no CLI):**
- Test Sandbox: knock out SandboxMark, check both rows with weapon sheathed / drawn, near / far; sneak behind an NPC at 2.5 m and with empty pockets.

## Suggested Review Order

**Pickpocket intent and prompt state**

- Entry point: intent decides Hidden; then nothing reachable beats too far beats available.
  [`PickpocketRules.cs:88`](../../Assets/_Game/Scripts/World/PickpocketRules.cs#L88)

- NPC side: sight raycast only past the cheap intent checks, pockets counted only with intent.
  [`NPCPresence.cs:116`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L116)

- Pickpocket verb replaces Wake / Talk whenever the state isn't Hidden.
  [`NPCPresence.cs:70`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L70)

- Disabled Pickpocket never falls back to Wake / Talk on E.
  [`NPCPresence.cs:184`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L184)

**Disabled verbs through the focus**

- Interface default: a reason dims the verb and blocks Interact.
  [`IInteractable.cs:22`](../../Assets/_Game/Scripts/World/IInteractable.cs#L22)

- Reason re-read at press time; the scan is throttled.
  [`InteractionSystem.cs:233`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L233)

- Reason joins the focus-change check, so the card refreshes in place.
  [`InteractionSystem.cs:178`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L178)

**Execute follows the focus**

- Focused body only; no nearest-body scan, no cone; reach is a separate flag.
  [`PlayerExecution.cs:240`](../../Assets/_Game/Scripts/Combat/PlayerExecution.cs#L240)

- F refuses an out-of-reach target.
  [`PlayerExecution.cs:144`](../../Assets/_Game/Scripts/Combat/PlayerExecution.cs#L144)

- Empty unconscious bodies take focus, so [F] always has a target.
  [`EntityPresence.cs:69`](../../Assets/_Game/Scripts/AI/EntityPresence.cs#L69)

- Drawn weapon no longer required.
  [`PlayerStateManager.cs:522`](../../Assets/_Game/Scripts/Player/PlayerStateManager.cs#L522)

**HUD card**

- Execute row matches the focused body; dims with "Too far from target".
  [`InteractionPromptUI.cs:196`](../../Assets/_Game/Scripts/UI/HUD/InteractionPromptUI.cs#L196)

- Chest anchor for any executable focus, so blocking doesn't make the card jump.
  [`InteractionPromptUI.cs:162`](../../Assets/_Game/Scripts/UI/HUD/InteractionPromptUI.cs#L162)

- Disabled look: CanvasGroup fade plus reason line.
  [`InteractionPromptUI.cs:227`](../../Assets/_Game/Scripts/UI/HUD/InteractionPromptUI.cs#L227)

- Shared reason string for both rows.
  [`InteractionFocus.cs:13`](../../Assets/_Game/Scripts/World/InteractionFocus.cs#L13)

**Tests**

- Every matrix row as a prompt-state case.
  [`PickpocketRulesTests.cs:47`](../../Assets/Tests/EditMode/PickpocketRulesTests.cs#L47)

- Execute gate without combat stance.
  [`ExecuteTests.cs:86`](../../Assets/Tests/EditMode/ExecuteTests.cs#L86)

- Reason change refreshes the focus.
  [`InteractionSystemTests.cs:177`](../../Assets/Tests/EditMode/InteractionSystemTests.cs#L177)
