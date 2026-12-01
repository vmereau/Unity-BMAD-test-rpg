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
