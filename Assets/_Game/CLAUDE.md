# CLAUDE.md — Assets/_Game

> Loaded when Claude accesses files in this folder. Covers assembly setup and the InputSystem_Actions dual-file contract.

---

## Assembly Setup

`Game.asmdef` exists with:
- `"name": "Game"`, `"autoReferenced": true`
- `"references": ["Unity.InputSystem", "Unity.TextMeshPro", "Unity.Cinemachine", "Unity.RenderPipelines.Universal.Runtime", "Unity.RenderPipelines.Core.Runtime", "Unity.AI.Navigation"]` (URP refs are needed by `Scripts/Rendering/`)

All scripts under `Assets/_Game/` compile into the **`Game` assembly** (not `Assembly-CSharp`).
`InputSystem_Actions.cs` must live in `Assets/_Game/` (not `Assets/` root) so it compiles into `Game`.

**Consequence:** Any future auto-generated file placed at `Assets/` root will be in `Assembly-CSharp` and invisible to `Game` scripts — always move such files inside `Assets/_Game/`.

`Tests.EditMode.asmdef` explicitly references `"Game"` in its references array.

---

## InputSystem_Actions.cs Embeds the Full JSON (Critical)

`InputSystem_Actions.cs` is **not** just a wrapper that reads from `InputSystem_Actions.inputactions` at runtime — it **embeds the entire action map JSON as a string literal** inside the constructor. The `.inputactions` file is only used by Unity's Input Actions editor UI.

**Consequence:** When adding new actions (e.g. Block), you MUST edit **both** files:
1. `InputSystem_Actions.inputactions` — for Unity's editor and future regeneration
2. `InputSystem_Actions.cs` embedded JSON (uses `""` double-escaped quotes) — this is what actually runs

If you only edit `.inputactions`, the runtime `FindAction("Block", throwIfNotFound: true)` will throw `ArgumentException` because the embedded JSON doesn't have the new action.

### Action Map Layout

- **Player:** Move, Look, Attack, Interact, Crouch (C — sneak toggle, `PlayerSneak`), Jump, Previous, Next,
  Sprint, Block, Dodge, InventoryToggle, LockOn, ActionBar1–6, DrawWeapon (R), CharacterStatsToggle (P),
  QuestLogToggle (J, the Journal tab), SkillsToggle (K), FactionsToggle (O, Factions tab), GlossaryToggle (G, Glossary
  tab) and MapToggle (M, Map tab), QuickSave (F5), QuickLoad (F9), ToggleStealthDebug (F3,
  `StealthDebugOverlay`), PlaytestNote (F8, `PlaytestNoteRecorder`), Execute (F, `PlayerExecution`), Kick (Q,
  `PlayerCombat.TryKick`), Torch (T, `ActionBarSystem.ToggleTorch`) — **no Cancel action**. `IPlayerActions` only has callbacks up to
  Sprint — every action from Block onward has none; read them through `_input.Player.<Action>`.
- **UI:** Navigate, Submit, **Cancel** (Escape), Point, **Click** (left mouse), RightClick, MiddleClick,
  ScrollWheel, TrackedDevice*, DialogueOption1–9 / DialogueOption0, DialogueAdvance (Space / Enter / Numpad
  Enter / E — hand-added, no `IUIActions` callback; read through `_input.UI.DialogueAdvance`), BulkModifier
  (left / right Shift) and TakeAll (R) — both hand-added, polled by `ContainerUI` / `NPCTradeUI` in `Update` — and
  MapHome (Home, hand-added: the whole map in the Map tab, `MapScreenUI`).

Consequences: Escape / menu-close logic reads `_input.UI.Cancel`, and cursor re-lock on click reads
`_input.UI.Click` — so any script reading those must `Enable()` / `Disable()` the **UI** map alongside the
Player map (e.g. `CameraController`).

---

## Code Review Checklist — Assets/_Game

| Severity | Pattern |
|----------|---------|
| HIGH | Auto-generated files (e.g. `InputSystem_Actions.cs`) left in `Assets/` root after adding a named asmdef — named assemblies can't see `Assembly-CSharp`; move them inside `Assets/_Game/` |
| MEDIUM | `Keyboard.current` / `Mouse.current` used instead of the `InputSystem_Actions` action maps (layout above) |
