# Execute stomp — F (`Execute` action)

> Read when touching `PlayerExecution`, `IExecutable`, `ExecuteMath` or the `ExecuteImpact` / `ExecuteEnd` clip events.
> Spec: spec-execute-unconscious-npc.

---

`PlayerExecution` (Player root) finishes off an **unconscious NPC** (`IExecutable`, implemented by `EntityHealth` — rules in
`Scripts/AI/KNOCKOUT.md` → Unconscious). No lock-on: lock-on is hostile-only and knockouts only happen to non-hostiles.

- **Target** (spec-npc-interaction-prompt-unify) — **the focused body only** (`OnInteractionFocusChanged`): its
  `IExecutable` while `CanBeExecuted` and `PlayerStateManager.CanExecute()` (weapon drawn **or sheathed**; not busy /
  airborne / swimming / attacking / blocking / aiming / dodging / switching). No focus → no target (the old nearest-body
  scan and facing cone are gone: the interaction focus and F always pick the same NPC; an empty unconscious body still
  takes focus, `EntityPresence.IsExecutable`). `IsTargetInReach` = flat distance to the chest ≤ `executeRange` 1.8 m
  (`ExecuteMath.IsCandidate` with a 180° cone) + `HasAccess` (`executeVerticalReach`, and no `executeOcclusionMask` hit
  between the player and the chest **except the body's own colliders** — humanoid ragdoll bones are solid Default
  colliders and the chest point lies inside them; a plain `Linecast` rejected every body). Out of reach the HUD row shows
  disabled (`InteractionFocus.TOO_FAR_REASON` "Too far from target", shared with Pickpocket) and F does nothing. `CurrentTarget` /
  `IsTargetInReach` / `CurrentTargetPoint` are polled by the HUD prompt.
- **F started** → re-scan → `ExecuteMath.AlignStance` (keeps the approach bearing, or the facing when standing on the body;
  puts `executeFootOffset` — the clip's landing foot, measured (−0.45, 0, 0.88) — on the chest) → `SetExecuting(true)`; the
  player slides with the CharacterController and turns over `executeAlignDuration`, with `Physics.IgnoreCollision` against
  the body's solid colliders for the whole stomp (its limbs stopped the slide short). `IsExecuting` is part of `IsBusy`;
  dodge / E / action bar / tabs / lock-on rotation check it themselves.
- **Kill = the `ExecuteImpact` clip event only** (`AnimationEventReceiver` → `OnExecuteImpact` → `target.Execute`). Before
  it — checked every `Update` **and again in the event** (a hit resolved later in the frame) — cancel on: F released,
  `!CanContinueExecute` (dead, incapacitated, held, airborne, swimming, cursor unlocked), any damage
  (`PlayerHealth.DamageRevision` changed — a heal in the same frame can't hide it), `SaveSystem.IsLoading` (a kill during
  the async reload would land in the restored facts), or the target no longer executable (getting up). Cancel =
  `IsExecuting` false, 0.2 s blend out, the NPC stays down. A foot farther than `executeImpactTolerance` from the chest only
  logs a warning (retune the offset). After the impact, release does nothing.
- **End:** `ExecuteEnd` event, or the watchdog (`executeClipDuration` + `executeWatchdogMargin`, warns). Events earlier than
  `executeMinEventDelay` are ignored: a just-cancelled clip blending out can still fire its impact. `PlayerAnimationDriver`
  re-pushes `IsExecuting` every frame (a controller swap resets parameters).
- Test the stomp timing in play with `EditorApplication.Step()` in a paused editor — an unfocused editor barely ticks.
- **NPC executing the player** (spec-murder-fight, `Scripts/AI/KNOCKOUT.md` → Murder fight): the same `Execute` state through
  `AIAnimationDriver.SetExecuting` (humanoid → bridge), the same `ExecuteMath.AlignStance` and `CombatConfigSO` timings.
  `EntityAnimationEventReceiver.ExecuteImpact` / `ExecuteEnd` route to the parent `EntityBrain` (no-ops unless it is
  executing the player). `PlayerHealth` is the `IExecutable` there; the player's own `PlayerExecution` never sees it.
