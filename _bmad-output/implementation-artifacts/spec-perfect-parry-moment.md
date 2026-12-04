---
title: 'Perfect-parry moment — longer hit-stop, ring, slow-mo and colour pulse'
type: 'feature'
created: '2026-12-04'
status: 'done'
baseline_commit: '5ccf340d'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A perfect block reads almost like a normal block: the freeze is barely longer, `Cue_PerfectBlock` (and
`Cue_Block`) have no clips, and nothing marks the moment.

**Approach:** Any perfect block the player is part of gets a longer hit-stop and the ring sound. When **the player**
parries an NPC melee swing, the freeze is followed by a short global slow-mo (~0.3 s real time at ~0.3×, eased back),
the one sanctioned `Time.timeScale` writer outside pause / load, plus a post-process pulse (vignette + desaturation)
whose weight follows the slow-mo. Valentin generates the Block / PerfectBlock clips from the prompts. Claude trims and wires them.

## Boundaries & Constraints

**Always:** Slow-mo timed on unscaled time; starts after the parry freeze, which runs at timeScale 1. It writes
`timeScale` / `fixedDeltaTime` only while it owns them: if `timeScale` ≠ the value it last wrote (menu / death screen
/ load), it aborts and leaves `timeScale` alone; it restores `fixedDeltaTime` and pulse weight 0 on every end path. It
cancels (restoring 1 if still owned) on player death, knockout, load start and disable. All values in `HitStopConfigSO`.
Pure timeline logic in a plain class with EditMode tests.

**Ask First:** If turning camera post-processing on changes the image at pulse weight 0 (URP default volume profile).
Any clip generation (Valentin generates; Claude never calls a generator).

**Never:** Slow-mo / pulse on an NPC parrying the player, NPC vs NPC, arrows or blocks. SFX pitch / mixer changes.
Other `timeScale` writers. Changing pause-screen code.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Player parries | NPC swing → `PerfectBlock` on player | Freeze `perfectBlockDuration`, ring, then 0.3× for hold, eased back to 1, pulse follows | N/A |
| NPC parries player | Player swing → NPC `PerfectBlock` | Longer freeze + ring only | N/A |
| Arrow parried | Arrow → `PerfectBlock` | Ring only (existing) | N/A |
| Menu during slow-mo | `timeScale` set 0 by menu | Slow-mo aborts, no write; menu close → 1 | `fixedDeltaTime` restored |
| Menu during the freeze delay | Paused when slow phase would start | Slow-mo never starts | N/A |
| Death / knockout / load | Event during slow-mo | `timeScale` 1 at once, pulse 0 | N/A |
| Second parry | During delay / slow / recover | Delay: restart; slow / recover: hold restarts at slow scale | N/A |
| Disabled config / switch off | `slowMoEnabled` false | No slow-mo, no pulse | Null config → nothing |

</frozen-after-approval>

## Code Map

- `ScriptableObjects/Config/HitStopConfigSO.cs` + `Data/Config/HitStopConfig.asset` -- feel config (`perfectBlockDuration` 0.09)
- `Scripts/Combat/HitStopRules.cs` -- `RoleOf`, `Resolve`; `PlayerVictim` + `PerfectBlock` = player parried
- `Scripts/Combat/CombatImpactFeedback.cs` -- Player root listener of `OnCombatImpact` (melee only)
- `Scripts/Combat/PlayerCombat.cs:251` -- perfect-block window countdown on raw `Time.deltaTime`
- `Scripts/UI/Screens/GameMenuUI.cs`, `DeathScreenUI.cs`, `Core/Save/SaveSystem.cs` -- the other `timeScale` writers (0 / 1)
- `Data/Events/OnPlayerDied`, `OnPlayerKnockedOut`, `OnLoadStarted` (`GameEventSO_Void`)
- `Prefabs/Player/Player.prefab` -- Camera `m_RenderPostProcessing: 0`; `CombatImpactFeedback` on root
- `Art/Sounds/CLAUDE.md` -- prompt table; `Tools/Audio/Trim Clip Onsets`; `Data/Audio/Cue_Block`, `Cue_PerfectBlock`

## Tasks & Acceptance

**Execution:**
- [x] `HitStopConfigSO.cs` + asset -- header "Perfect parry": `slowMoEnabled`, `slowMoScale` 0.3, `slowMoHold` 0.3, `slowMoRecover` 0.12 (unscaled s), `scaleFixedDeltaTime` true, `pulseEnabled`, `pulseMaxWeight` 1; asset `perfectBlockDuration` 0.14
- [x] `Scripts/Combat/SlowMotionRules.cs` -- pure `SlowMotionTimeline` (Start(delay), Tick(unscaledDt) → phase + scale, retrigger rules), `OwnsTimeScale(current, lastWritten)`, `PulseWeight`, `HitStopRules.TriggersParrySlowMo(role, kind)`
- [x] `Scripts/Combat/ParrySlowMotion.cs` -- Player root: drives the timeline, owns `timeScale` / `fixedDeltaTime` per the ownership rule, Volume weight, cancel events
- [x] `CombatImpactFeedback.cs` -- player parry → `ParrySlowMotion.Trigger(delay = profile.Duration)`
- [x] `PlayerCombat.cs` -- perfect-block window counts down × `HitStopBody.TimeFactor`
- [x] `Data/VFX/ParryPulseProfile.asset` + Player prefab -- global Volume child (priority 10, weight 0, Vignette + ColorAdjustments saturation), camera post-processing on, `ParrySlowMotion` wired
- [x] `Assets/Tests/EditMode/SlowMotionRulesTests.cs` -- every pure matrix row + config asset sanity (perfect > block duration)
- [ ] `Art/Sounds/CLAUDE.md` -- refreshed PerfectBlock (+ metal Block) prompts; after Valentin drops the PerfectBlock takes: trim, wire `Cue_PerfectBlock`, update the row *(prompts done; trim + wire waits on the takes; Block clips moved to the block-sound-by-gear spec)*
- [x] Docs -- `Scripts/Combat/CLAUDE.md` (perfect parry + time audit), `Scripts/UI/Screens/CLAUDE.md` pause rule, deferred-work entries

**Acceptance Criteria:**
- Given a sword raised just before a guard's swing lands, when it is parried, then both bodies freeze, the ring plays, the world slows visibly and the colour drains, then everything returns to normal speed within ~0.5 s.
- Given Esc pressed during the slow-mo, when the menu closes, then the game runs at normal speed and physics looks normal.
- Given the EditMode suite, when run, then all tests pass.

## Spec Change Log

- **Review loop 1 (2026-12-04)** — patches only, no spec loopback. Freezes requested while slowed are shortened by the
  time scale (re-parry × `slowMoScale`) so they last the same real time; timeline step capped at `MAX_TICK` 0.05 s (a hitch
  swallowed the hold); no trigger / wait during `SaveSystem.IsLoading`; scale clamped ≥ `MIN_SCALE` 0.05 (0 read as a
  pause); an empty request no longer alters a running slow-mo; the per-frame abort gate is pure (`MustAbort`) with a test
  per matrix row; extra tests (re-parry while held, negative tick, max weight > 1); refusals logged. Rejected: chain cap
  (a re-parry needs a slowed NPC swing within the 0.3 s hold — not realistic), slowed perfect-block window (the world slows
  with it). **Renegotiated with Valentin:** `Cue_Block` clips move to a block-sound-by-gear spec (metal / wood shield /
  fists), deferred-work. Ask First triggered: post-processing on → `PC_RPAsset`'s `SampleSceneProfile` (Neutral
  tonemapping, bloom 0.25, vignette 0.2) starts rendering — Valentin accepted it as the base look.

- **After play-test (2026-12-04, Valentin)** — the colour drain (ColorAdjustments saturation / contrast) removed from
  `ParryPulseProfile`; the pulse is a vignette only. Low-health colour drain noted in deferred-work.

## Design Notes

Scaled-time audit for the window: AI brain timers, stamina regen, attack watchdog / buffer (`AttackClock`), stance
timers, `GameClock`, particles, Cinemachine damping/impulse all slow uniformly (consistent world). Unscaled and unaffected:
music fades, SFX cooldowns / pool, hit-effect pool age, UI fades, camera zoom, death-screen delay. Problem spots fixed
here: physics stepping (`fixedDeltaTime` × scale), the freeze delay (sequenced), the perfect-block window during a freeze.

## Verification

**Commands:**
- Unity MCP `read_console` after compile -- expected: no errors
- Unity MCP `run_tests` (EditMode) -- expected: all pass

**Manual checks:**
- Play-test checklist in the final summary.

## Suggested Review Order

**Trigger (entry point)**

- Player's parry only; freezes shortened while slowed so each lasts the same real time.
  [`CombatImpactFeedback.cs:58`](../../Assets/_Game/Scripts/Combat/CombatImpactFeedback.cs#L58)

- The one contact that starts the slow-mo: player victim + PerfectBlock.
  [`HitStopRules.cs:78`](../../Assets/_Game/Scripts/Combat/HitStopRules.cs#L78)

**Owning Time.timeScale safely**

- Per-frame gate: back off when a pause / load wrote timeScale, never start over one.
  [`ParrySlowMotion.cs:77`](../../Assets/_Game/Scripts/Combat/ParrySlowMotion.cs#L77)

- Every end path: timeScale only if still ours; fixedDeltaTime and pulse always reset.
  [`ParrySlowMotion.cs:123`](../../Assets/_Game/Scripts/Combat/ParrySlowMotion.cs#L123)

- Refuses during a load or off-normal speed; logs why.
  [`ParrySlowMotion.cs:64`](../../Assets/_Game/Scripts/Combat/ParrySlowMotion.cs#L64)

- Pure abort rule and tick cap (hitch-proof).
  [`SlowMotionRules.cs:121`](../../Assets/_Game/Scripts/Combat/SlowMotionRules.cs#L121)

**Timeline (unscaled)**

- Wait the freeze, hold, re-parry restarts the hold, empty requests ignored.
  [`SlowMotionRules.cs:50`](../../Assets/_Game/Scripts/Combat/SlowMotionRules.cs#L50)

- Smoothstep ease back to 1.
  [`SlowMotionRules.cs:29`](../../Assets/_Game/Scripts/Combat/SlowMotionRules.cs#L29)

**Look**

- Pulse weight follows the time scale.
  [`SlowMotionRules.cs:144`](../../Assets/_Game/Scripts/Combat/SlowMotionRules.cs#L144)

- Post-processing now on (accepted base look); pulse Volume child, priority 10.
  [`Player.prefab:1968`](../../Assets/_Game/Prefabs/Player/Player.prefab#L1968)
  [`Player.prefab:2300`](../../Assets/_Game/Prefabs/Player/Player.prefab#L2300)

**Side fix**

- Perfect-block window no longer eaten by a hit-stop freeze.
  [`PlayerCombat.cs:254`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L254)

**Config and tests**

- Longer parry freeze (0.14 s) and the slow-mo / pulse values.
  [`HitStopConfigSO.cs:61`](../../Assets/_Game/ScriptableObjects/Config/HitStopConfigSO.cs#L61)

- Timeline, gate per matrix row, prefab wiring.
  [`SlowMotionRulesTests.cs:42`](../../Assets/Tests/EditMode/SlowMotionRulesTests.cs#L42)
  [`SlowMotionRulesTests.cs:217`](../../Assets/Tests/EditMode/SlowMotionRulesTests.cs#L217)
