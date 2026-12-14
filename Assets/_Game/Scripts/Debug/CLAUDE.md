# CLAUDE.md — Assets/_Game/Scripts/Debug

> Loaded when Claude accesses files in this folder.

---

## Namespace Rule

`Game.DevTools` is the correct namespace for all files in this folder.

`Game.Debug` is **banned** — it shadows `UnityEngine.Debug` globally and breaks `Debug.Log`, `Debug.DrawLine`, etc. across the entire codebase.

---

## StealthDebugOverlay (F3)

`StealthDebugOverlay` (GO in **`Core.unity`**) — runtime detection overlay, toggled by the
`ToggleStealthDebug` action (F3). Gated by `Debug.isDebugBuild` (editor + development builds; disabled and
its canvas hidden in release). Draws cones / LOS / last seen with GL lines in
`RenderPipelineManager.endCameraRendering` (gizmos don't render in builds) using `M_DebugLines.mat`
(`Hidden/Internal-Colored`, referenced so builds include the shader), pooled `StealthDebugLabel` TMP labels and
a summary panel. Allocation-free: numbers are formatted by hand into a cached `StringBuilder`
(`StringBuilder.Append(int/float)` allocates on Mono).

---

## PlaytestNoteRecorder (F8) — playtest voice notes

`PlaytestNoteRecorder` (GO in **`Core.unity`**, child `PlaytestNoteCanvas` sort 510 with a top-right REC label) — the
`PlaytestNote` action (F8) toggles a note: the first press takes a screenshot (end of frame, before the REC label
shows), writes a `PlaytestNoteContext` JSON and starts the microphone; the second press (or `_maxClipSeconds`, 120)
saves `note-NNN.wav / .jpg / .json` in `PlaytestSessions/<yyyy-MM-dd>/` — project root in the editor (gitignored),
`persistentDataPath` in builds. Gated by `Debug.isDebugBuild`. Only the `PlaytestNote` action of its own
`InputSystem_Actions` is enabled. File rules (numbering, PCM16 WAV, downmix, peak) are the pure `PlaytestNoteFiles`
(`PlaytestNoteFilesTests`). Dev tool: reads `QuestLogUI.AllQuests`, `DialogueSystem.CurrentNpcName`,
`InteractionSystem.CurrentInteractable`, `GameMenuUI.IsOpen`, `UIScreenManager.ActiveTab` directly (event-channel rule
waived), each lookup in its own try (failures go to `contextErrors`). `menuTab` = `PlaytestNoteContext.MenuTabName`
(`GameMenu` wins, else the `ScreenTab` name, else ""); `menuOpen` = any of them (crafting / container / trade screens are
not reported: `cursorUnlocked` covers them).

- **Ask `Microphone.Start` for 16 kHz even when `GetDeviceCaps` says 48000–48000**: Unity resamples (the Realtek mic
  reports only 48 kHz and records a 16 kHz clip fine). Don't clamp to the caps.
- **`Microphone.IsRecording` false before the cap = the mic stopped** (unplugged, taken): save up to the last
  `GetPosition` seen in `Update`, not `_clip.samples` (that's the full, zero-padded buffer). A clip under 0.3 s (double
  tap) is dropped — the note is a marker. The label says NO MIC / MIC SILENT when no samples arrive.
- JPG / WAV encoding, the peak check and file writes run in `Task.Run` (`ImageConversion.EncodeArrayToJPG` and
  `JsonUtility` are thread-safe); only the save from `OnDisable` writes inline, so teardown doesn't lose it. The REC
  label toggles `Canvas.enabled`, not the GameObject (SetActive on a child is refused during the parent's deactivation).
- `recentLogs` = warnings / errors since the previous note (queue cleared at each save, `[Playtest]` lines skipped), from
  `Application.logMessageReceivedThreaded` (any thread: no Unity API in the handler). JSON fields are read by
  `perso:playtest-triage`: rename both together.
- Transcription: `Tools/Playtest/transcribe.py` (faster-whisper, CPU) from the gitignored venv `Tools/Playtest/.venv`
  (`uv run --with` fails intermittently here), run through `perso:playtest-triage`, which files one markdown per remark
  in `docs/Playtest/<date>/`.

---

## Test Scaffolding — EnemyRespawner

`EnemyRespawner.cs` (namespace `Game.DevTools`) is attached to `ProgressionSystem` in TestScene. It re-enables dead entities after a configurable delay (default 5s). `EntityHealth.OnEnable()` resets `IsDead` and `CurrentHealth` on reactivation.

**No longer works:** dead entities now stay active as lootable ragdoll corpses, so it never sees a death. Don't reuse
it (the Sandbox has no respawn for that reason).

**Test-only** — the game design has no enemy respawn; never use it in game scenes.

---

## Test Sandbox — SandboxStarterKit / SandboxShopStock

For `Scenes/Sandbox.unity` (play scenario Test Sandbox; `Scenes/CLAUDE.md` → Sandbox.unity).

- `SandboxStarterKit` — in `Start` gives the `Player`-tagged object gold, LP and an item list. Skipped while
  `SaveSystem.IsLoading` (quickload / death restart keep the save). Runs before `SceneLoader.RegionLoaded`, so the
  new-game snapshot includes it. Dev tool: calls the player's components directly (event-channel rule waived).
- `SandboxShopStock` — pure rule for the merchant's stock: every `ItemCatalog` item except gold, quest items and keys
  (`ItemSO.CanPlayerPart`), default 5, per-item overrides (`SandboxShopStockTests`). Applied by
  `Editor/Sandbox/SandboxShopStockTool` (`Tools/Sandbox/Restock Merchant`, arrows 50, lockpicks 20) through
  `NpcShopEditor.SetStock`; rerun after adding catalog items. Story items not flagged `isQuestItem` (Odo's ring, the gang
  bundle) are sold too.
