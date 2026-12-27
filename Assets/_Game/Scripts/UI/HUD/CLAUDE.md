# CLAUDE.md — Assets/_Game/Scripts/UI/HUD

> In-game overlay under `UICanvas/Game`: hidden while a character tab or a world screen
> (trade / container / crafting) is open — see `HudVisibilityUI`.

---

## Slate & Bone HUD (spec-hud-slate-and-bone)

Layout 7A (decision log): vitals bottom-left, quick bar bottom-right, compass and clock top-right, toasts right edge, banner top
centre, bark subtitles bottom centre. No minimap, no quest markers. Built by **`Editor/UI/HudSlateLayoutBuilder`**
(`Tools/UI/Build Slate HUD`, idempotent — re-run it, never hand-edit the HUD prefabs; numbers in its constants and in
`Art/UI/UI_METRICS.md`). It skins `HealthBar` / `StaminaBar` / `ExperienceBar` / `StatusEffectIcon` / `ActionBarSlot` /
`ActionBar` / `InteractionPrompt` / `QuestProgressToast` / `SpeechBubble` / `QuestBanner`, lays out `UICanvas`, wires
`InventoryUI` (vitals dock) and `Player.prefab` (`SpeechBubbleUI._playerState`, `KickCooldownSource` + the kick slot's
`_source`), and restyles `EntityUI` on
`Entity_base` (name Barlow 26 bone with the `BarlowCondensed-SemiBold SDF Shadow` material, HP bar as a well track).

- **Vitals** = `Game/Vitals` (CanvasGroup + `HudDockUI`, 340×113 at 60 px from the bottom-left): `StatusEffectBar`
  (64 cells, wells 40) over HP 14 px / stamina 14 px / XP 5 px, flat `UiSlate` fills (`HealthFill`, `HealthPending`,
  `StaminaFill`, XP bone) in `UI_SlateWell` tracks. **Ability cooldown slots** sit right of the bars inside the group
  (`Vitals/KickCooldown`: 40 px well at local 348, 72; the next ability at +46), so they scale, dock and hide with it.
- **Quick bar**: 6 wells 60×60, gap 6, bottom-right; bone key tab (Barlow 16 slate digit) top-left, stack count 18 bold
  bottom-right always; edge TextSecond, hover bone, equipped torch.
- **Inventory tab** docks both `ActionBar` and `Vitals` (`HudDockUI`) and lets the feedback layers through: the quest
  banner, toasts and subtitles have `ignoreParentGroups`, so they show over the open inventory (the game keeps running).

---

## Scripts

| Script | Purpose |
|--------|---------|
| `HealthBarUI` | Horizontal fill bar showing player current/max HP. Subscribes to `GameEventSO_Float _onPlayerHealthChanged`; reads max from `_playerHealth.MaxHealth` (base + first-meal bonuses; wired as a `Player.prefab` override), falling back to `CombatConfigSO.baseHealth`. `PendingFill` (dark red, sibling **before** `Fill` so it draws behind) previews `min(current + StatusEffectHost.PendingHeal, max)`; repainted on health changes and `OnStatusEffectsChanged` (`_statusEffects` is a `Player.prefab` override). |
| `StatusEffectBarUI` | `UICanvas/Game/Vitals/StatusEffectBar` (HorizontalLayoutGroup LowerLeft, above the health bar). One pooled `StatusEffectIcon.prefab` (`StatusEffectIconUI`: tinted icon, "×N" stack label, remaining time in **real time** via `StatusEffectMath.FormatRealRemaining` at `StatusEffectHost.ClockRate` — game time via `FormatRemaining` without a clock) per effect type, longest expiry shown. Rebuilt on `OnStatusEffectsChanged`; a 0.5 s unscaled timer only refreshes the countdown labels while something is shown. `_host` is a `Player.prefab` override. |
| `StaminaBarUI` | Horizontal fill bar showing player stamina. Subscribes to `GameEventSO_Float _onPlayerStaminaChanged` (value is already a normalized 0–1 ratio — no config reference needed). |
| `ExperienceBarUI` | Thin bar (`ExperienceBar.prefab`, 5 px, in `Vitals`) under the StaminaBar showing progress toward the next level. Subscribes to `GameEventSO_Float _onPlayerXPProgressChanged` (normalized 0–1 within the current level, raised by `LevelSystem`). Fill is authored at `localScale.x = 0` because the bar starts empty. No text label. |
| `ActionBarUI` | Manages 6 `ActionBarSlotUI` children. Refreshes on `GameEventSO_Int _onActionBarUsed` and `GameEventSO_Void _onInventoryChanged` (`OnPlayerInventoryChanged` — catches non-UI changes like a lockpick consumed by `DoorSystem` / `ContainerSystem`) and `_onEquipmentChanged` (`OnEquipmentChanged` — equipped-slot highlight). Requires exactly 6 slots wired in Inspector. |
| `ActionBarSlotUI` | Individual action-bar slot. Supports drag-and-drop between inventory and action bar, hover highlight, key-label display, and stack count. A slot whose item is equipped (`ActionBarSystem.IsSlotEquipped`, `InventoryIndex` -1) takes `_equippedColor`; hover wins, reset in `OnDisable`. Such a slot is never dropped as a cooking ingredient. |
| `InteractionPromptUI` | `[E]` + verb + target prompt card above the focused target, plus the `[F] Execute` row — see InteractionPromptUI below |
| `SpeechBubbleUI` | Bark subtitles (speaker name + line, bottom centre) for `OnSpeechBubbleRequested` / `OnSpeechCut` — see Bark subtitles below |
| `AimSpreadUI` | Bow accuracy ring (`UICanvas/Game/AimSpreadRing`). **Polls** `PlayerCombat.TryGetAimSpread` in `LateUpdate` (continuous value — the accepted exception to "no polling", like `InteractionPromptUI`); hidden unless aiming a bow. Diameter = max(`_minDiameter` 18, 2 × `BowSpreadMath.ScreenRadius(angle, fov, pixelHeight)` ÷ canvas `scaleFactor`) using `PlayerCombat.AimCamera` — the same camera the shot is cast from — so it tracks the aim zoom. Resizes only past 0.25 px; own nested Canvas (per-frame resize while shrinking rebatches only the ring). Drawn by `AimSpreadRingGraphic` (`MaskableGraphic` ring mesh, constant 2 px stroke + 1 px feather, no texture — a scaled ring sprite would thicken as it grows). `_playerCombat` is a `Player.prefab` override. |
| `HudCompassUI` / `HudCompassMath` | Compass left of the clock (`UICanvas/Game/Compass`, `spec-hud-compass`, 100×100 slate plate): N (torch), E, S, W and four ticks go round with the view under a fixed pointer; letters stay upright. World +Z is north. **Polls** `Camera.main` in `LateUpdate` like the clock |
| `HudClockUI` / `HudClockMath` | Time of day (`UICanvas/Game/Clock`, top-right, own Canvas + `CanvasGroup`; slate 85 % plate, 1 px bone edge, bone horizon, torch sun, bone moon, Barlow 26 time). **Polls** `GameClock.Active` in `LateUpdate` (UICanvas can't reference Core; same accepted exception as `ClockNightLight`) and repaints only when the shown minute changes: `HH:MM` label + sun (day) or moon (night) on a half-circle of `_radius` (46 px) from the `Dial` base, using `DayNightMath.DayProgress` / `NightProgress` with `DayNightConfigSO` sunrise / sunset — the same hours as the lighting. Pure `HudClockMath.DialPosition` (`HudClockMathTests`). No clock → alpha 0 (warns once). |
| `HudVisibilityUI` / `HudHiderSet` | On `UICanvas/Game` (+ `CanvasGroup`). Hides the whole HUD (alpha 0, no raycasts / interaction) while ≥ 1 hider is registered (`AddHider` / `RemoveHider`, counted by the pure `HudHiderSet`, `HudHiderSetTests`). HUD components keep running while hidden — never `SetActive(false)` the HUD (they'd miss event raises). `NotificationContainer`, `QuestBanner` and `SpeechBubbleLayer` have a `CanvasGroup` with `ignoreParentGroups` so feedback stays visible. |
| `HideHudWhileOpen` | On the root of each world screen that toggles its own GameObject (`ContainerUI`, `NPCTradeUI`, `CookingUI`, `GiveItemUI`, and `DialoguePanel` since spec-dialogue-panel-slate-and-bone; `_hud` → `Game`): registers in `OnEnable`, unregisters in `OnDisable`. **A new world screen opts in by adding this component** — no screen-type references in the HUD. Every character tab hides the HUD through `UIScreenManager` (one hider while any tab is open, `Screens/CLAUDE.md`); the Inventory tab also registers itself (`InventoryUI`, `AddHider` on open) and keeps the action bar (drag target) and the vitals on screen with `HudDockUI`. |
| `HudDockUI` | On `ActionBar` and `Vitals` (+ `CanvasGroup`; was `ActionBarDockUI`, same GUID). `Dock(worldPosition)` moves the rect's pivot to a marker and sets `ignoreParentGroups` so it stays visible and clickable while the HUD group is hidden; `Undock()` restores both. The Inventory tab docks the bar at `Column/QuickBarDock` and the vitals at `VitalsDock` (under the paper doll). Find the bar's dock via `ActionBarUI`, not `GetComponentInChildren<HudDockUI>` (two exist). |
| `HudScaleUI` | HUD scale setting (`UiScaleSettings` 75–150 %) on the five HUD corner groups (`Vitals` corner 0,0 · `ActionBar` 1,0 · `Clock` 1,1 · `Compass` 2.58,1, a corner past its own right edge so it grows out of the clock's · `NotificationContainer` 1,1 with `_keepWidth`), added by `HudSlateLayoutBuilder.SetHudCorner`. Scales `localScale` around its screen corner (anchoredPosition shifted so the corner stays). `_keepWidth` divides the width by the scale so toast cards stay in their lane, under the clock, off the dialogue band. Off (scale 1) while `HudDockUI.IsDocked` (inventory); `HudDockUI` calls `EnsureCaptured` before docking and `Refresh` after. Prompt, banner, subtitles, pickpocket meter and witness eye are not scaled. |
| `HudElementToggle` | Options → Interface switch (`HudElementSettings`) on Vitals, ActionBar, NotificationContainer, InteractionPrompt, QuestBanner, StatusEffectBar, Clock, Compass: hides the element through **its own nested `Canvas.enabled`** (+ a `GraphicRaycaster` where it takes clicks), never `SetActive` and never the element's `CanvasGroup` (which its script fades). Focus names are a check in `EntityUI.Show` and in `SignNames` (the camp's signs). Added by `HudSlateLayoutBuilder.SetHudToggle`. |
| `NotificationToastUI` / `ToastRules` | Grouped toast cards (`UICanvas/Game/NotificationContainer`) for XP, level, unlock, reward, refusal and save messages, plus quest progress entries — see Notification toasts below |
| `QuestProgressToastUI` | The one toast card (`QuestProgressToast.prefab`): heading / body / XP texts + `SetWarning` (danger heading), filled by `NotificationToastUI` |
| `AbilityCooldownSlotUI` / `AbilityCooldownSource` / `AbilityCooldownRules` | Ability cooldown slot (spec-hud-kick-cooldown-icon), `Vitals/KickCooldown`: dim glyph + radial copy that refills clockwise (TextSecond 60 % while cooling, bone when ready) + whole seconds (Body 22 bold, `ceil`). Alpha 0 while the ability is not learned. **Polls** its `_source` in `LateUpdate` (continuous value, same exception as `AimSpreadUI`); writes the label only when the whole seconds change. Own Canvas + `HudElementToggle` on the **Vitals** switch, `CanvasGroup` it fades. `_source` = an `AbilityCooldownSource` subclass on the player (a `Player.prefab` override): `Combat/KickCooldownSource` (learned = `PlayerSkills.HasSkill(kickSkillId)`, remaining = `PlayerCombat.KickCooldownRemaining` on the attack clock, duration = `CombatConfigSO.kickCooldown`). **A new ability** = a source subclass + `HudSlateLayoutBuilder.BuildAbilitySlot(vitals, name, glyph, nextIndex)` + its wiring in the Player step + a glyph in `Tools/UI/make_ability_glyphs.py`. Pure rule tested by `AbilityCooldownTests` (with the builder wiring). |
| `WitnessEyeUI` | Witness eye under the crosshair (spec-pickpocket-core): shown only while sneaking; open + torch when `PlayerWitnessSense.IsSeen`, shut + TextSecond 75 % otherwise. **Polls** the sense in `LateUpdate` (continuous state, same exception as `AimSpreadUI`); hidden while the cursor is unlocked. `_sense` is a `Player.prefab` override. |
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
- `GameEventSO_TitledToast` — `OnTitledToast` (title + body; raised by `PlayerPickpocket` and `NPCTradeUI` Sell all trade goods; consumed by `NotificationToastUI` → quest-progress-look entry)
- `GameEventSO_PickpocketRequest` — `OnPickpocketRequested` (raised by `NPCPresence` on the Pickpocket prompt; consumed by `PlayerPickpocket` — not by the HUD)
- `GameEventSO_SpeechBubbleRequest` — `OnSpeechBubbleRequested` (payload `speaker` runtime Transform + `text`, `duration` (≤ 0 = default 3 s), `anchorHeight`, `story`; raised **only** by `NpcVoicePlayer` as a line starts — consumed by `SpeechBubbleUI`)
- `GameEventSO_String` — `OnLockUnlocked` (payload is the noun `"Door"`/`"Chest"`; raised by `DoorSystem` after `Unlock()`, and by `ContainerSystem` only on the **locked-container success path** — never for an already-unlocked container)
- `GameEventSO_Int` / `GameEventSO_String` — `OnRewardGoldGained` / `OnRewardItemReceived` (raised by `PlayerRewards` when a `PlayerRewardSO` grants gold / items; reward-only — other gold changes have no toast)
- `GameEventSO_String` — `OnCombatNotification` (verbatim toast text, e.g. "Out of arrows"; raised by `PlayerCombat` — wired on `Player.prefab` and `UICanvas.prefab`)
- `GameEventSO_String` — `OnRecipeLearned` (dish name, raised by recipe items) / `OnMealBonusGained` (bonus text, raised by food items) — consumed by `NotificationToastUI`
- `GameEventSO_String` — `OnTabRefused` (`UIScreenManager` when a gated hub tab refuses: "I have no map."; wired on `UICanvas.prefab` by `MapSlateLayoutBuilder`) — refusal toast, consumed by `NotificationToastUI`
- `GameEventSO_String` — `OnTradeRefused` (`NPCTradeUI` when Sell all trade goods sells nothing: "The trader can't pay for them.", and on a purchase without the gold: "You don't have enough gold."; wired on `UICanvas.prefab` by `ItemContextMenuLayoutBuilder`) — refusal toast, consumed by `NotificationToastUI`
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
  destroyed. Sizes are 1080p canvas pixels (the `CanvasScaler` scales them). The `E` key label is authored text.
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

## Bark subtitles (SpeechBubbleUI)

- Layout 9C. `UICanvas/Game/SpeechBubbleLayer` (own Canvas, `overrideSorting` 40, `CanvasGroup` `ignoreParentGroups`, no
  raycasts) → `Stack` (bottom centre, 1000×420, bottom edge 130 px above the screen bottom, `VerticalLayoutGroup`
  LowerCenter, spacing 6). Subscribes to `OnSpeechBubbleRequested` and `OnSpeechCut` (knockout / death removes that speaker's
  line, an opening dialogue removes the ambient ones).
- Pool of `SpeechBubble.prefab` entries (`SpeechBubbleEntryUI`: well card, `Name` Barlow torch over the line, bone,
  centred, wraps past `_maxTextWidth` 964). Size, backing alpha and the name row follow `SubtitleSettings` (default
  Large: line 32, name 26, backing 85 %; `ApplyStyle` writes raw font sizes, the layer being `UiTextScaleIgnore`), prewarmed 3, max 3 (oldest recycled). The newest line goes
  last (bottom). Name = the speaker's `IInteractable.NameTag` (`GetComponentInParent`); none → the name row hides.
- One line per `speaker` transform: a new request replaces the text in place
  (`SpeechBubbleRules.RestartElapsed`). Priorities are settled before, by `NpcVoicePlayer`.
- Visible by `SpeechBubbleRules.IsSubtitleVisible`: within 25 m of the camera, not paused (`timeScale` 0, so the Game
  Menu hides them), not in dialogue (`_playerState.IsInDialogue`, a `Player.prefab` override). A hidden entry is
  inactive (no gap in the stack) but its timer runs. Not hidden by an open inventory or world screen.
  Settings (`IsShownBySettings`): Subtitles Off hides every line; Show barks Off hides only barks. A line raised by
  `EntityBrain.Say` (story) carries `SpeechBubbleRequest.story = true` and stays; ambient barks leave it false.
  A request the settings hide is dropped on arrival (it never replaces a line on screen). With "Pause while menus are
  open" on, tabs and world screens pause the game, so the `timeScale` 0 rule hides barks behind them too.
- Fade in / hold / fade out via pure `SpeechBubbleRules` (`SpeechBubbleRulesTests`), scaled time; released when the
  speaker is destroyed / inactive.
- **Make anything say something:** raise a `SpeechRequest` on `OnSpeechRequested` (`speaker`, `npc`, a `BarkSetSO`), never the subtitle
  channel directly (`Scripts/Audio/CLAUDE.md` → NPC voices). `anchorHeight` is unused by subtitles (kept in the payload).

---

## Notification toasts

- Layout 10B. `NotificationToastUI` shows **cards grouped by kind**: each card = small heading (Barlow 18 caps,
  TextSecond; danger for refusals) + body lines (18 px bone) + an optional XP line (torch), slate 90 % with a 3 px bone
  bar on the right. Cards stack under the clock on the right (`NotificationContainer` 380×640 at 60 px from the right,
  y 300; `VerticalLayoutGroup` UpperRight, spacing 6, controls child size), max 4 (`ToastRules.MAX_CARDS`; the card
  updated longest ago goes first, a joined card keeps its place in the stack). An empty line with no XP shows nothing.
  On `OnLoadStarted` quest cards are dropped and the other cards finish their hold without taking new lines.
- Kinds (pure `ToastRules` / `ToastCardModel`, `ToastRulesTests`): Experience ("+N experience" summed on one line kept
  first, "Level up!" below), Received (reward items without the "Received: " prefix, `FormatGold` "Gold +N"),
  Unlocked (Door / Chest), Game (save / load), Recipe learned, Permanent bonus, Not possible (lockpick, sleep, combat, trade,
  crafting refusals — warning heading). A message of a kind whose card is on screen adds a line (max 4, oldest non-XP
  line dropped; the same line as the newest is not repeated) and restarts its hold.
- Each card fades in → holds `_holdSeconds` (3) → fades out, unscaled per-card timer loop (never a shared cached
  `WaitForSecondsRealtime`: its deadline would survive a restart). `NotificationContainer` has its own Canvas
  (override sorting 50) so toasts draw above the Game Menu, and `ignoreParentGroups`.
- Channels wired on `UICanvas.prefab`: `OnXPGained`, `OnLevelUp`, `OnLockUnlocked`, `OnSaveNotification`,
  `OnLockpickFailed`, `OnRewardGoldGained` / `OnRewardItemReceived` (`PlayerRewards`), `_onRecipeLearned`,
  `_onMealBonusGained`, `_onSleepRefused`, `_onCombatNotification`, `_onCraftingRefused`, `_onTabRefused`, `_onTradeRefused`.
- Errors+disables if `_container` / `_cardPrefab` unassigned; warns (continues) on a missing channel.
- **Height trim** (UI scale): after a spawn / restart, `LateUpdate` drops the oldest cards while the stack is taller
  than the container (larger text or HUD scale), always keeping the newest.

---

## Quest progress toasts

- spec-quest-progress-toast. `QuestEventsManager` raises `OnQuestProgressed` (`QuestProgressData`: quest, step,
  done / total counted parts, `stepCompleted`) — rules in pure `Scripts/Quest/QuestProgressRules` (`QuestProgressRulesTests`).
  Counted parts exclude the quest's start fact and its own `QuestFact`s. Raised for an open step whose count went up
  (≥ 2 counted parts, not on the start evaluation) and for each completed step, right before `OnQuestStepCompleted`;
  nothing while the quest is not started, ends this evaluation or has ended (the banner covers those).
- `NotificationToastUI` spawns a `_cardPrefab` card per quest step (`ToastRules.QuestKey(questId, step)`) in the same
  stack: heading = quest title, body = the reason ("Crates checked: 2/4", "<label>: n/n" or "<step title> — done"),
  XP line torch (hidden when empty). No sound, no banner art.
- A progress event for a quest step still on screen updates that entry in place and restarts its hold (an open-step
  update clears its XP line). Counts are high-water marks (`QuestProgressRules.HighWater`): a part that turns false and
  true again doesn't toast twice. An open step with every counted part true but an uncounted part pending shows nothing
  until it completes.
- **Step XP:** `PlayerRewards` raises `OnQuestStepRewarded` (summed step XP) **before** paying it. With a visible entry
  for that step **showing it done** (`ActiveToast.StepDone`), the entry shows "+N XP" and the same frame's `OnXPGained`
  toasts are skipped up to that amount (`QuestProgressRules.TryConsumeXp`). No done entry (quest ending — an older
  "k/n" entry never takes the XP — or missing wiring) → the generic Experience card line stays.
- `OnLoadStarted` drops the visible quest entries; quest progress events are ignored until `OnLoadFinished`.
---

## Pickpocket meter

- spec-pickpocket-core, restyled by spec-hud-slate-and-bone. `UICanvas/Game/PickpocketMeter` (own Canvas, `CanvasGroup` fades in only while
  `PlayerPickpocket.IsAttempting` and the cursor is locked; **polls** the player component in `LateUpdate`).
- The track's length is the time until the mark notices (`NoticeTime`), so nothing is hidden: the torch fill is
  `HoldTime / NoticeTime` (`Fill` anchorMax.x inside `FillArea`, the full 340×8 flat well track), and each
  step's notch + label (Coins / Pouch / Deep) sits where that layer is reached (`StepTime × (i+1) / NoticeTime`), laid out
  once per attempt; a notch past the notice is hidden (out of reach this time). Notches are flat 3×20 bone bars, labels
  18 px; reached notch → torch; the twitch tints fill, notches and track danger.
- Title "PICKPOCKET · NAME" (Barlow 18 caps) on a slate 90 % panel with a bone edge. Texts use **Truncate** (chosen when the body face was
  LiberationSans, which has no ellipsis glyph; Source Sans 3 has one).
- `InteractionPromptUI` fades its card out while `PickpocketGate.AttemptActive`.
- Results reach the toast stack through **`OnTitledToast`** (`GameEventSO_TitledToast`: title + body): `NotificationToastUI`
  adds the body as a line to the card keyed `ToastRules.TitledKey(title)` (heading = title, XP line hidden). Any system can use it
  for a two-line toast in the quest-progress look.

---

## Quest banner

- `QuestBannerUI` (spec-quest-banner) on `QuestBanner.prefab`, nested in `UICanvas/Game` before `NotificationContainer`:
  top-centre (pivot top, y −70, 1000×170), own Canvas sort 45 (under the toasts' 50), `CanvasGroup`
  `ignoreParentGroups` so it shows while `HudVisibilityUI` hides the HUD. Children: `Backdrop` (`UI_QuestBackdrop`),
  `Label` (Barlow 22 caps, spacing 12, top 22), `Divider` (flat 240×4 bar, no sprite — the `UI_QuestDivider` lozenge
  is banned by the Slate & Bone rules), `Title` (Barlow 46 bone, spacing 4, no wrap, ellipsis).
- Listens to `OnQuestStarted` / `OnQuestCompleted` / `OnQuestFailed` (raised by `QuestEventsManager`; nothing on
  load — `ReseedState` is silent). Label "QUEST STARTED / COMPLETED / FAILED"; label + divider tinted bone / torch /
  danger (`_startedColor` …). Title = `QuestSO.title`, else `questId`, else hidden (warns).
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
