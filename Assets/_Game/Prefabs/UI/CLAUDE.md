# CLAUDE.md — Assets/_Game/Prefabs/UI

> Loaded when Claude accesses UI prefabs. Covers the `UICanvas` hierarchy and nesting rules.
> UI scripts: `Scripts/UI/CLAUDE.md` and its sub-folders.

---

## UICanvas.prefab

Nested inside `Player.prefab`. Edit `UICanvas.prefab` directly for layout; Player-specific overrides live
on `Player.prefab`.

```
UICanvas                 (Canvas + CanvasScaler 1920×1080 Expand + GraphicRaycaster + UIScreenManager)
├── EventSystem          (EventSystem + InputSystemUIInputModule, plain Transform)
├── Menus                (tab-based screen panels; a plain Transform at the screen centre)
│   ├── InventoryUI / QuestLogUI / CharacterStatsUI / SkillsUI / FactionScreenUI / GlossaryUI / MapUI   (inactive by default; first child of each = full-screen Scrim (InventorySlateLayoutBuilder.EnsureTabScrim); GlossaryUI = nested Prefabs/UI/Glossary/GlossaryUI.prefab (GlossarySlateLayoutBuilder); MapUI = nested Prefabs/UI/Map/MapUI.prefab (MapSlateLayoutBuilder); FactionScreenUI → FactionsColumn (rows = Prefabs/UI/Factions/FactionRow.prefab) / FactionPage; CharacterStatsUI / SkillsUI → column + DetailCard; all built by HubTabsSlateLayoutBuilder)
│   └── TabBar           (last sibling: drawn over the tab panels, words on a hairline inside the inventory's slate column at 126,44)
├── Game                 (HUD — CanvasGroup + HudVisibilityUI; drawn AFTER Menus, hidden while any tab is open — UIScreenManager._hud)
│   ├── AimSpreadRing    (own Canvas, AimSpreadRingGraphic + AimSpreadUI — bow accuracy ring, centred, before Crosshair; _playerCombat is a Player.prefab override)
│   ├── Crosshair        (Image, raycastTarget off — it sat over the inventory grid)
│   ├── WitnessEye       (own Canvas + CanvasGroup, WitnessEyeUI, child Eye Image — 64×40 at y −46 under the crosshair; _sense is a Player.prefab override)
│   ├── PickpocketMeter  (own Canvas + CanvasGroup, PickpocketMeterUI — 380×100 at y −130: Panel, Title, Track → FillArea → Fill / Notch0–2 / Label0–2; _pickpocket is a Player.prefab override)
│   ├── SpeechBubbleLayer   (stretch, own Canvas sort 40, CanvasGroup ignoreParentGroups, SpeechBubbleUI → Stack (bottom-centre subtitle column) — pools Prefabs/UI/SpeechBubble.prefab; before the prompt)
│   ├── InteractionPrompt   (nested Prefabs/UI/InteractionPrompt.prefab — own Canvas + CanvasGroup)
│   ├── ActionBar        (ActionBarUI → 6× ActionBarSlot 60×60, bottom-right; CanvasGroup + HudDockUI: the Inventory tab borrows it)
│   ├── Clock            (own Canvas + CanvasGroup, HudClockUI — top-right time dial: Dial/{Horizon, Sun, Moon} + TimeText; before NotificationContainer)
│   ├── QuestBanner      (QuestBanner.prefab: own Canvas sort 45, CanvasGroup ignoreParentGroups, QuestBannerUI — top-centre; before NotificationContainer)
│   ├── Vitals           (CanvasGroup + HudDockUI, bottom-left 340×113 → StatusEffectBar / HealthBar (Fill + PendingFill) / StaminaBar / ExperienceBar; the Inventory tab docks it under the paper doll)
│   └── NotificationContainer (own Canvas, sort 50; CanvasGroup ignoreParentGroups; toast cards, right edge under the clock)
    Layout and skins: Tools/UI/Build Slate HUD (Editor/UI/HudSlateLayoutBuilder) — re-run it, don't hand-edit (Scripts/UI/HUD/CLAUDE.md)
├── CookingUI / NPCTradeUI / ContainerUI   (nested prefabs, inactive by default, AFTER Game so they win over the HUD; each root has HideHudWhileOpen → Game; CookingUI._playerInventory and ContainerUI._goldSystem are Player.prefab overrides. NPCTradeUI / ContainerUI roots are full screen, built by Tools/UI/Build Slate Two-List Screens; the CookingUI root is full screen too, built by Tools/UI/Build Slate Crafting)
├── DialoguePanel        (nested Prefabs/UI/Dialogue/DialoguePanel.prefab)
├── GiveItemUI           (nested Prefabs/UI/Give/GiveItemUI.prefab, inactive — AFTER DialoguePanel so it covers it; HideHudWhileOpen → Game is a Player.prefab override; full screen, slate layout from the same builder)
├── GameMenu             (GameMenuUI, always active) → Panel (toggled, scrim + HideHudWhileOpen) → Column (slate) → MainButtons (Title, Rows: Resume / Save / SaveBlockedText / Load / Options / Quit) / SaveSlotList (nested Prefabs/UI/SaveSlotList.prefab) / OptionsUI / BackButton; Panel → Paused
├── DeathScreen          (DeathScreenUI, always active) → Panel (toggled: wash + HideHudWhileOpen) → Column (slate) → Content (Title, LastSave, LoadLastButton / LoadQuickButton / RestartButton / QuitButton)
├── ConfirmDialog        (nested Prefabs/UI/ConfirmDialog.prefab, inactive — shared confirm card: Card → Message, Buttons (YesButton, NoButton — words only, no key caps))
├── SleepScreen          (SleepUI, always active) → Panel (toggled: scrim → Card → Header, Picker (MinusButton / Target (TargetText, HoursText) / PlusButton), Buttons (SleepButton, CancelButton)) + Fade (own Canvas sort 90, black CanvasGroup)
└── LoadingOverlay       (LoadingOverlayUI, own Canvas sort 100) → Panel (toggled, black → Text bottom right)
    Death / sleep / loading layouts: Tools/UI/Build Slate Menus (MenusSlateLayoutBuilder.Screens) — re-run it, don't hand-edit
```

---

## Rules

- **`CanvasScaler`** Scale With Screen Size, 1920×1080, Expand: author in 1080p pixels (`Scripts/UI/CLAUDE.md` → Canvas).
  Every UI prefab with text carries a `UiTextScaleGroup` on its root, list rows with `_growHeight` (re-run
  `Tools/UI/Apply UI Scale Setup` after adding one; `Scripts/UI/CLAUDE.md` → UI scale settings).
- **A scroll view needs a working mask**: a `Mask` with no Graphic clips nothing (the quest log viewports had one,
  replaced by `RectMask2D`); `UiScaleSetup` fixes such viewports. Larger text makes content outgrow its view.
- **A prefab whose root has a `Canvas`** (nested-canvas HUD pieces like `QuestBanner`): saved on its own
  (`SaveAsPrefabAsset` of an unparented GO), Unity treats it as a root canvas and writes **`m_LocalScale` 0**, anchors /
  pivot / size 0 and drops `m_OverrideSorting`. The nested instance only overrides what was set while nested, so the
  scale stays 0 and nothing renders (an offscreen preview under another Canvas hides it). Build such prefabs as a child
  of a Canvas, or fix the root in the YAML (`m_LocalScale` 1, layout, `m_OverrideSorting: 1`) and refresh `if_dirty`;
  check `transform.lossyScale` in play.
- **`EventSystem` is a child of `UICanvas`**, not a second root. It lives here so it always ships with the Player.
- `DialoguePanel` is a nested `PrefabInstance`; `DialogueUI._dialogueSystem` ↔ `DialogueSystem._dialogueUI`
  are cross-wired via **Player.prefab** overrides — don't try to wire them inside `UICanvas.prefab` alone.
- Screens that must hear events while hidden (`GameMenu`, `DeathScreen`, `LoadingOverlay`) keep their component on an
  always-active root and toggle a `Panel` child. `DeathScreenUI._playerStateManager` is wired as a Player.prefab override.
  Save-slot rows are `Prefabs/UI/SaveSlotEntry.prefab` (`SaveSlotEntryUI`). The Esc menu is built by `Editor/UI/MenusSlateLayoutBuilder` — change it there, not by hand.
- `SaveSlotList.prefab` and `ConfirmDialog.prefab` are shared with the start menu (`Scenes/MainMenu.unity`). Their
  `_confirmDialog` / `_saveSlotList` cross-refs are instance overrides in each host (UICanvas, MainMenu): wire them there.
- `ItemDetailPanel` nesting rules (host prefabs override only the root, `ActionsContainer` never recreated):
  `Scripts/UI/Inventory/CLAUDE.md`.
