# CLAUDE.md — Assets/_Game/Scripts/UI/HUD

> In-game overlay under `UICanvas/Game`: drawn over the character tabs, hidden while a world screen
> (trade / container / crafting) is open — see `HudVisibilityUI`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `HealthBarUI` | Horizontal fill bar showing player current/max HP. Subscribes to `GameEventSO_Float _onPlayerHealthChanged`; reads max from `_playerHealth.MaxHealth` (base + first-meal bonuses; wired as a `Player.prefab` override), falling back to `CombatConfigSO.baseHealth`. `PendingFill` (dark red, sibling **before** `Fill` so it draws behind) previews `min(current + StatusEffectHost.PendingHeal, max)`; repainted on health changes and `OnStatusEffectsChanged` (`_statusEffects` is a `Player.prefab` override). |
| `StatusEffectBarUI` | `UICanvas/Game/StatusEffectBar` (HorizontalLayoutGroup, anchored on top of the HealthBar). One pooled `StatusEffectIcon.prefab` (`StatusEffectIconUI`: tinted icon, "×N" stack label, remaining game time via `StatusEffectMath.FormatRemaining`) per effect type, longest expiry shown. Rebuilt on `OnStatusEffectsChanged`; a 0.5 s unscaled timer only refreshes the countdown labels while something is shown. `_host` is a `Player.prefab` override. |
| `StaminaBarUI` | Horizontal fill bar showing player stamina. Subscribes to `GameEventSO_Float _onPlayerStaminaChanged` (value is already a normalized 0–1 ratio — no config reference needed). |
| `ExperienceBarUI` | Thin bar (`ExperienceBar.prefab`, anchors y 0.08–0.086) under the StaminaBar showing progress toward the next level. Subscribes to `GameEventSO_Float _onPlayerXPProgressChanged` (normalized 0–1 within the current level, raised by `LevelSystem`). Fill is authored at `localScale.x = 0` because the bar starts empty. No text label. |
| `ActionBarUI` | Manages 6 `ActionBarSlotUI` children. Refreshes on `GameEventSO_Int _onActionBarUsed` and `GameEventSO_Void _onInventoryChanged` (`OnPlayerInventoryChanged` — catches non-UI changes like a lockpick consumed by `DoorSystem` / `ContainerSystem`) and `_onEquipmentChanged` (`OnEquipmentChanged` — equipped-slot highlight). Requires exactly 6 slots wired in Inspector. |
| `ActionBarSlotUI` | Individual action-bar slot. Supports drag-and-drop between inventory and action bar, hover highlight, key-label display, and stack count. A slot whose item is equipped (`ActionBarSystem.IsSlotEquipped`, `InventoryIndex` -1) takes `_equippedColor`; hover wins, reset in `OnDisable`. Such a slot is never dropped as a cooking ingredient. |
| `InteractionPromptUI` | `[E]` + verb + target prompt card above the focused target, plus the `[F] Execute` row — see InteractionPromptUI below |
| `SpeechBubbleUI` | Pooled world-anchored speech bubbles for `OnSpeechBubbleRequested` — see SpeechBubbleUI below |
| `AimSpreadUI` | Bow accuracy ring (`UICanvas/Game/AimSpreadRing`). **Polls** `PlayerCombat.TryGetAimSpread` in `LateUpdate` (continuous value — the accepted exception to "no polling", like `InteractionPromptUI`); hidden unless aiming a bow. Diameter = max(`_minDiameter` 18, 2 × `BowSpreadMath.ScreenRadius(angle, fov, pixelHeight)` ÷ canvas `scaleFactor`) using `PlayerCombat.AimCamera` — the same camera the shot is cast from — so it tracks the aim zoom. Resizes only past 0.25 px; own nested Canvas (per-frame resize while shrinking rebatches only the ring). Drawn by `AimSpreadRingGraphic` (`MaskableGraphic` ring mesh, constant 2 px stroke + 1 px feather, no texture — a scaled ring sprite would thicken as it grows). `_playerCombat` is a `Player.prefab` override. |
| `HudClockUI` / `HudClockMath` | Time of day (`UICanvas/Game/Clock`, top-right, own Canvas + `CanvasGroup`, placeholder built-in sprites). **Polls** `GameClock.Active` in `LateUpdate` (UICanvas can't reference Core; same accepted exception as `ClockNightLight`) and repaints only when the shown minute changes: `HH:MM` label + sun (day) or moon (night) on a half-circle of `_radius` (46 px) from the `Dial` base, using `DayNightMath.DayProgress` / `NightProgress` with `DayNightConfigSO` sunrise / sunset — the same hours as the lighting. Pure `HudClockMath.DialPosition` (`HudClockMathTests`). No clock → alpha 0 (warns once). |
| `HudVisibilityUI` / `HudHiderSet` | On `UICanvas/Game` (+ `CanvasGroup`). Hides the whole HUD (alpha 0, no raycasts / interaction) while ≥ 1 hider is registered (`AddHider` / `RemoveHider`, counted by the pure `HudHiderSet`, `HudHiderSetTests`). HUD components keep running while hidden — never `SetActive(false)` the HUD (they'd miss event raises). `NotificationContainer` has a `CanvasGroup` with `ignoreParentGroups` so toasts stay visible. |
| `HideHudWhileOpen` | On the root of each world screen that toggles its own GameObject (`ContainerUI`, `NPCTradeUI`, `CookingUI`; `_hud` → `Game`): registers in `OnEnable`, unregisters in `OnDisable`. **A new world screen opts in by adding this component** — no screen-type references in the HUD. The Stats / Quests / Skills / Factions tabs don't hide the HUD; the Inventory tab does, through `InventoryUI` (`AddHider` on open), and keeps the action bar as a drag target with `ActionBarDockUI`. |
| `ActionBarDockUI` | On `ActionBar` (+ `CanvasGroup`). `Dock(worldPosition)` moves the bar's pivot to a marker and sets `ignoreParentGroups` so it stays visible and clickable while the HUD group is hidden, and raises each slot's stack count to 18 px (`ActionBarSlotUI.SetLargeStackCount`; 12 px in play); `Undock()` restores all three. Used by the Inventory tab (bar centred in its column). |
| `NotificationToastUI` | Transient toast stack (`UICanvas/Game/NotificationContainer`) for XP, level, unlock, reward, refusal and save messages, plus quest progress entries — see Notification toasts below |
| `QuestProgressToastUI` | Text refs (quest / reason / XP) of one `QuestProgressToast.prefab` entry, filled by `NotificationToastUI` — see Quest progress toasts below |
| `WitnessEyeUI` | Witness eye under the crosshair (spec-pickpocket-core): shown only while sneaking; open + torch when `PlayerWitnessSense.IsSeen`, shut + dim brass otherwise. **Polls** the sense in `LateUpdate` (continuous state, same exception as `AimSpreadUI`); hidden while the cursor is unlocked. `_sense` is a `Player.prefab` override. |
| `PickpocketMeterUI` | Pickpocket reach meter in the quest-toast look — see Pickpocket meter below |
| `QuestBannerUI` / `QuestBannerRules` | Centred quest started / completed / failed banner (`UICanvas/Game/QuestBanner`) with a sound per kind — see Quest banner below |

---

## Event Channels

- `GameEventSO_Float` — `OnPlayerHealthChanged` (raised by `PlayerHealth`, current HP value)
- `GameEventSO_Void` — `OnStatusEffectsChanged` (raised by `StatusEffectHost` on apply / expire / clear / restore — not per tick; consumed by `HealthBarUI`, `StatusEffectBarUI`)
- `GameEventSO_Float` — `OnPlayerStaminaChanged` (raised by `StaminaSystem`, normalized 0–1)
- `GameEventSO_Float` — `OnPlayerXPProgressChanged` (raised by `LevelSystem` in `Start` and after each XP gain; normalized 0–1 within the current level, 1 at max level)
- `GameEventSO_Int` — `OnActionBarUsed` (raised externally when a slot is activated by key)
- `GameEventSO_Void` — `OnPlayerInventoryChanged` (raised by the player `InventorySystem` after every successful mutation; consumed by `ActionBarUI` and the open `InventoryUI`)
- `GameEventSO_Int` — `OnXPGained` / `OnLevelUp` (consumed by `NotificationToastUI` for toasts)
- `GameEventSO_InteractionFocus` — `OnInteractionFocusChanged` (raised by `InteractionSystem` on focus or verb/name/legality/disabled-reason change; payload `target` is a runtime scene `Component` ref, null = no focus; `illegal` = theft → red prompt; `disabledReason` non-empty = verb shown disabled — consumed by `InteractionPromptUI`, `PlayerExecution`)
- `GameEventSO_TheftCommitted` — `OnTheftCommitted` (raised by `InteractionSystem` before an illegal interaction and by `PlayerPickpocket` per taken stack; consumed by `EntityBrain` witnesses — not by the HUD; theft alerts reach the HUD as speech bubbles)
- `GameEventSO_TitledToast` — `OnTitledToast` (title + body; raised by `PlayerPickpocket`; consumed by `NotificationToastUI` → quest-progress-look entry)
- `GameEventSO_PickpocketRequest` — `OnPickpocketRequested` (raised by `NPCPresence` on the Pickpocket prompt; consumed by `PlayerPickpocket` — not by the HUD)
- `GameEventSO_SpeechBubbleRequest` — `OnSpeechBubbleRequested` (payload `speaker` runtime Transform + `text`, `duration` (≤ 0 = default 3 s), `priority`, `anchorHeight`; raised by `EntityBrain` witness warnings, theft alerts and knockout-loot taunts — consumed by `SpeechBubbleUI`)
- `GameEventSO_String` — `OnLockUnlocked` (payload is the noun `"Door"`/`"Chest"`; raised by `DoorSystem` after `Unlock()`, and by `ContainerSystem` only on the **locked-container success path** — never for an already-unlocked container)
- `GameEventSO_Int` / `GameEventSO_String` — `OnRewardGoldGained` / `OnRewardItemReceived` (raised by `PlayerRewards` when a `PlayerRewardSO` grants gold / items; reward-only — other gold changes have no toast)
- `GameEventSO_String` — `OnCombatNotification` (verbatim toast text, e.g. "Out of arrows"; raised by `PlayerCombat` — wired on `Player.prefab` and `UICanvas.prefab`)
- `GameEventSO_String` — `OnRecipeLearned` (dish name, raised by recipe items) / `OnMealBonusGained` (bonus text, raised by food items) — consumed by `NotificationToastUI`
- `GameEventSO_String` — `OnSleepRefused` (`SleepSystem`) / `OnCraftingRefused` (`CookingSystem` when a station's required skill is missing, e.g. "You need the Smithing skill"; wired on `Player.prefab` and `UICanvas.prefab`) — verbatim refusal toasts, consumed by `NotificationToastUI`
- `GameEventSO_String` — `OnLockpickFailed` (payload is the full toast text from `LockpickRules.FailureMessage`; raised by `DoorSystem` / `ContainerSystem` when a locked attempt lacks the skill or a lockpick)

---

## ActionBarSlotUI — Drag & Drop

Ghost rules (root Canvas, `raycastTarget = false`, destroy paths incl. `OnDisable`): `Scripts/UI/CLAUDE.md` → Events & Updates.

- Implements the four drag interfaces (`IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`, `IDropHandler`) plus `IPointerClickHandler`.
- `_dropHandled` flag prevents double-destroy when both source `OnEndDrag` and target `OnDrop` fire in the same frame.
- `SlotIndex` (action bar position) and `InventoryIndex` (backing inventory slot, -1 if empty) are set via `Initialize()`.

---

## InteractionPromptUI

- Prompt card (`InteractionPrompt.prefab`, `UICanvas/Game/InteractionPrompt`, own nested Canvas) reading `[E]` + verb +
  target name. Subscribes to `OnInteractionFocusChanged`; texts change **only** in the handler.
- `LateUpdate` anchors the card (pivot bottom-center) above the target collider's top via `WorldToScreenPoint`, clamps it
  inside `_screenMargin` (16 px, static `ClampToScreen`, tested by `InteractionPromptUITests`), and fades
  `CanvasGroup.alpha`. Hidden while `CursorManager.IsLocked` is false (menus) or the target is behind the camera /
  destroyed. Fixed pixel sizes (UICanvas has no CanvasScaler). The `E` key label is authored text.
- `data.illegal` (theft) tints verb + name `_illegalColor` (defaults cached from the texts in `Awake`); the key label
  keeps its colour.
- **Rows:** `Card` (VerticalLayoutGroup) = `PrimaryRow` (`[E]` badge + verb / name / `ReasonText`) + `ExecuteRow`
  (`[F] Execute` / `ReasonText`). `PrimaryRow` shows when the focus has a verb (an unconscious body with nothing to loot
  has none). The execute row **polls** `PlayerExecution.CurrentTarget` / `IsTargetInReach` (`_playerExecution`, a
  `Player.prefab` override) — the target is the focused body only, so both rows describe the same NPC
  (spec-npc-interaction-prompt-unify); it shows only when its target is the focused body (or mid-stomp, focus dropped). A
  focused executable body anchors the card `_executeAnchorHeight` above its `ExecutePoint` (the chest; its first collider
  can be a standing capsule) even while the row hides (blocking / dodging), so the card never jumps. Rows toggle (and the card
  re-lays) only when what shows changes; with nothing to show they're left as is so the fading card keeps its text.
- **Disabled row:** a non-empty reason (focus `disabledReason`, or the execute target out of reach → "Too far from
  target") fades the row's `KeyBadge` + `VerbText` CanvasGroups (`_primaryDimGroups` / `_executeDimGroups`) to
  `_disabledAlpha` 0.4 and shows the italic `ReasonText` (inactive otherwise) under the verb. The key does nothing
  (`InteractionSystem` / `PlayerExecution` check it themselves).

---

## SpeechBubbleUI

- Generic speech bubbles (`UICanvas/Game/SpeechBubbleLayer`, own Canvas, before `InteractionPrompt` so the prompt draws
  on top). Subscribes to `OnSpeechBubbleRequested`.
- Pool of `SpeechBubble.prefab` entries (`SpeechBubbleEntryUI`: black 60 % card, white 18 pt TMP, hugs short lines,
  wraps past 320 px), prewarmed 4, max 6 (oldest recycled).
- One bubble per `speaker` transform: a request with equal / higher priority replaces the text in place
  (`SpeechBubbleRules.RestartElapsed` keeps the current alpha — a fading-out bubble fades back in), lower is ignored.
- Anchor = `speaker.position + up × anchorHeight`, pivot bottom-centre + 8 px, clamped with
  `InteractionPromptUI.ClampToScreen`.
- Fade in / hold / fade out via pure `SpeechBubbleRules` (`SpeechBubbleRulesTests`), scaled time (pauses with the game).
  Hidden (alpha 0) behind the camera, beyond 25 m or while the cursor is unlocked; released when the speaker is
  destroyed / inactive.
- **Make anything say something:** raise a `SpeechBubbleRequest` on `OnSpeechBubbleRequested` (lines usually from a
  `BarkSetSO`).

---

## Notification toasts

- `NotificationToastUI` subscribes to `OnXPGained`, `OnLevelUp`, `OnLockUnlocked` and formats a short message per event
  (`"Experience +N"`, `"Level up!"`, `"Door/Chest unlocked!"`); `OnSaveNotification` (from `SaveSystem`) and
  `OnLockpickFailed` (from `DoorSystem` / `ContainerSystem`) are shown verbatim.
- Reward toasts from `PlayerRewards`: `OnRewardGoldGained` → `FormatGold` ("Gold +N") and `OnRewardItemReceived`
  (verbatim "Received: …"). `_onRecipeLearned` → "Recipe learned: X", `_onMealBonusGained` → `FormatMealBonus`
  ("Permanent bonus: …"); `_onSleepRefused` (`SleepSystem`), `_onCombatNotification` (`PlayerCombat`) and
  `_onCraftingRefused` (`CookingSystem`) are shown verbatim. Channels wired on `UICanvas.prefab`.
- `NotificationContainer` has its own Canvas (override sorting 50) so toasts draw above the Game Menu.
- Instantiates `NotificationToast.prefab` entries under a `VerticalLayoutGroup`; max 5 visible (FIFO eviction), each
  fades in → holds `_holdSeconds` (3) → fades out via `CanvasGroup.alpha`.
- **Dedup:** a message equal to the newest visible toast restarts that toast's hold (no new entry) — applies to every
  channel, so identical XP gains within the hold merge.
- The hold is a per-toast unscaled timer loop, never a shared cached `WaitForSecondsRealtime` (its deadline would be
  shared by concurrent toasts and survive a restart).
- Errors+disables if `_container`/`_toastEntryPrefab` unassigned; warns (continues) on a missing channel.

---

## Quest progress toasts

- spec-quest-progress-toast. `QuestEventsManager` raises `OnQuestProgressed` (`QuestProgressData`: quest, step,
  done / total counted parts, `stepCompleted`) — rules in pure `Scripts/Quest/QuestProgressRules` (`QuestProgressRulesTests`).
  Counted parts exclude the quest's start fact and its own `QuestFact`s. Raised for an open step whose count went up
  (≥ 2 counted parts, not on the start evaluation) and for each completed step, right before `OnQuestStepCompleted`;
  nothing while the quest is not started, ends this evaluation or has ended (the banner covers those).
- `NotificationToastUI` spawns `_questToastPrefab` (`Prefabs/UI/QuestProgressToast.prefab`, 80 px row) in the same stack
  (FIFO, fades, cap): a sober flat panel (plain `Image`, dark 60 %, hugs its texts via `ContentSizeFitter`) with the
  quest title (14 pt brass caps), the reason (22 pt parchment: "Crates checked: 2/4", "<label>: n/n" or
  "<step title> — done") and an XP line (16 pt torch, hidden when empty). No sound, no banner art.
- A progress event for a quest step still on screen updates that entry in place and restarts its hold (an open-step
  update clears its XP line). Counts are high-water marks (`QuestProgressRules.HighWater`): a part that turns false and
  true again doesn't toast twice. An open step with every counted part true but an uncounted part pending shows nothing
  until it completes.
- **Step XP:** `PlayerRewards` raises `OnQuestStepRewarded` (summed step XP) **before** paying it. With a visible entry
  for that step **showing it done** (`ActiveToast.StepDone`), the entry shows "+N XP" and the same frame's `OnXPGained`
  toasts are skipped up to that amount (`QuestProgressRules.TryConsumeXp`). No done entry (quest ending — an older
  "k/n" entry never takes the XP — or missing wiring) → the generic "Experience +N" stays.
- `OnLoadStarted` drops the visible quest entries; quest progress events are ignored until `OnLoadFinished`.
- Plain toasts (`NotificationToast.prefab`) are a fixed 40 px row (top-stretch anchors, pivot top, like the quest
  toast): the container's `VerticalLayoutGroup` doesn't control child height, so an entry's own rect height is its
  row. A message that wraps to two lines overflows its row.

---

## Pickpocket meter

- spec-pickpocket-core. `UICanvas/Game/PickpocketMeter` (own Canvas, `CanvasGroup` fades in only while
  `PlayerPickpocket.IsAttempting` and the cursor is locked; **polls** the player component in `LateUpdate`).
- The track's length is the time until the mark notices (`NoticeTime`), so nothing is hidden: the torch fill is
  `HoldTime / NoticeTime` (`Fill` anchorMax.x inside `FillArea`, the span between the `UI_ReachTrack` rules), and each
  step's notch + label (Coins / Pouch / Deep) sits where that layer is reached (`StepTime × (i+1) / NoticeTime`), laid out
  once per attempt; a notch past the notice is hidden (out of reach this time). Reached notch → torch; the twitch tints
  fill, notches and track dried blood (the quest-failed colour).
- Title "PICKPOCKET · NAME" (14 pt brass caps, spacing 6). Texts use **Truncate**: LiberationSans has no ellipsis glyph
  (Ellipsis logs a warning and falls back).
- `InteractionPromptUI` fades its card out while `PickpocketGate.AttemptActive`.
- Results reach the toast stack through **`OnTitledToast`** (`GameEventSO_TitledToast`: title + body): `NotificationToastUI`
  spawns `_questToastPrefab` with the XP line hidden (not a quest entry; same dedup as plain toasts). Any system can use it
  for a two-line toast in the quest-progress look.

---

## Quest banner

- `QuestBannerUI` (spec-quest-banner) on `QuestBanner.prefab`, nested in `UICanvas/Game` before `NotificationContainer`:
  top-centre (pivot top, y −70, 1000×170), own Canvas sort 45 (under the toasts' 50), `CanvasGroup`
  `ignoreParentGroups` so it shows while `HudVisibilityUI` hides the HUD. Children: `Backdrop` (`UI_QuestBackdrop`),
  `Label` (22 pt bold caps, spacing 12), `Title` (46 pt parchment, no wrap, ellipsis), `Divider` (`UI_QuestDivider`,
  680×64).
- Listens to `OnQuestStarted` / `OnQuestCompleted` / `OnQuestFailed` (raised by `QuestEventsManager`; nothing on
  load — `ReseedState` is silent). Label "QUEST STARTED / COMPLETED / FAILED"; label + divider tinted brass / torch /
  dried blood (`_startedColor` …). Title = `QuestSO.title`, else `questId`, else hidden (warns).
- One banner at a time: queue of (kind, quest), a duplicate of the showing or a queued entry is dropped, max 4 queued
  (oldest dropped), a destroyed quest is skipped; 0.3 s gap between banners. Fade-in 0.45 s (title scale 1.06 → 1,
  divider width 0 → 1), hold 4 s, fade-out 0.8 s — all in pure `QuestBannerRules` (`QuestBannerRulesTests`),
  unscaled time driven from `Update` (only animates), frame step clamped to 0.1 s (unscaled delta isn't capped).
- Save loads: `OnLoadStarted` clears everything and ignores quest events until `OnLoadFinished` (clears again) — a
  region reload can raise quest events before `QuestEventsManager` reseeds.
- The banner Canvas needs **`overrideSorting` on** (a nested Canvas ignores its sort order otherwise and draws under
  the world screens after `Game`). At 45 it draws over the dialogue panel, world screens and Game Menu, under toasts.
- Sound: `_onSfxRequested.Play(cue, Vector3.zero)` when a banner starts — `Cue_QuestStarted` / `Completed` / `Failed`
  are 2D (`spatialBlend` 0). Prompts: `Art/Sounds/CLAUDE.md`.
- Disable clears the queue and hides the banner.

---

## Gotchas

- `ActionBarUI` sets `enabled = false` in `Awake` if dependencies are missing — any `OnDisable` path that touches `_actionBarSystem` must null-guard first.
- `HealthBarUI`, `StaminaBarUI` and `ExperienceBarUI` all set `enabled = false` in `Awake` if `_fillImage` is null — guard accordingly.
- `OnPlayerXPProgressChanged` is fire-and-forget (no last-value query). `ExperienceBarUI` gets its initial value only because `UICanvas` is nested in `Player.prefab`, so its `OnEnable` runs before `LevelSystem.Start` raises. If the HUD moves to a separate scene/prefab, or a new listener subscribes late, it stays empty until the next XP gain or load (`LevelSystem.RestoreLevel` re-raises on load). Add a current-value getter first.
