# CLAUDE.md — Assets/_Game/Scripts/Combat

> Loaded when Claude accesses files in this folder. Covers `WeaponHitbox`, hit resolution, how
> `PlayerCombat` binds its hitbox, draw/sheathe and blocking. Namespace: `Game.Combat`.

## Topic files

| File | Read when |
|------|-----------|
| `PLAYER_COMBO.md` | Touching `PlayerCombat`'s attack/combo flow, `AnimationEventReceiver` or `SMB_AttackState` |
| `BOW.md` | Touching the bow: `BowSO`, aim / nock / fire in `PlayerCombat`, `SMB_BowAimState`, `BowAimCorrection`, spread (`BowSpreadMath`), `ArrowProjectile` / `ArrowFlightMath` |
| `EXECUTE.md` | Touching `PlayerExecution`, `IExecutable`, `ExecuteMath` or the `ExecuteImpact` / `ExecuteEnd` clip events |

---

## WeaponHitbox — Attacker-Side Swept Hitbox

`WeaponHitbox` is **owner-agnostic**: it sits on a weapon's `Drawn` child, on the Player's
`UnarmedHitbox`, or on an entity's `Hitbox_<id>`. No trigger callbacks, no Rigidbody, no
layer-collision-matrix dependency.

- **Shape = the Box/Sphere/Capsule collider on the same GO**, kept **permanently disabled** (shape
  definition only; `Awake` also disables it). Any other collider type → `GameLog.Error` in `Awake`, hitbox is a no-op.
- `Enable()` / `Disable()` open/close the hit window (driven by animation events + SMB safety nets).
  `IsWindowOpen` exposes it.
- While open, `LateUpdate` sweeps the shape from last frame's pose to this one —
  `ceil(travel / _maxStepDistance)` sub-steps, capped by `_maxSubSteps` — with `Physics.Overlap*NonAlloc`,
  explicit `_targetLayers` (empty → CharacterHitbox via `GameConstants.CHARACTER_HITBOX_LAYER_NAME`) and
  `QueryTriggerInteraction.Collide`.
- **Forgiveness (per hitbox):** `_reachPadding` inflates the shape; `_verticalReach` + `_verticalReachRadius`
  add a downward world-space capsule for low targets (spider). Tune per weapon/hitbox — **never inflate
  target hurtboxes instead**.
- **Owner:** the binder must call `SetOwner(transform)`. Colliders under the owner are skipped and the
  owner's own `IDamageable` is rejected. No faction filter here — AI hits are faction-filtered by
  `EntityMeleeAttacker` (`Game.AI`), keeping `Game.Combat` free of AI deps.
- Targets resolve via `GetComponentInParent<IDamageable>()`; `event Action<IDamageable, HitboxContact> OnHit`
  fires **once per target per window**. `HitboxContact` = hit point, `Velocity` (shape-centre velocity over the frame that
  hit, m/s — the slash / pierce spray direction) and `DamageType` (the hitbox's `_damageType`: default Blunt for fists; a weapon's is set from
  `WeaponArchetypeSO.damageType` by its binder — `PlayerCombat.BindWeaponHitbox`, `NpcArmament.ApplyMode`).
- `[DefaultExecutionOrder(300)]`: the sweep runs after every bone / weapon pose writer (`BowAimCorrection` 200,
  `TwoHandGripConstraint` 250) — at the default order it would sweep last frame's grip on this frame's hands.
- Pure logic (dedupe, owner/dead/null rejection, sub-step count, inflation math) is in `HitSweepTracker`
  — covered by `Tests/EditMode/HitSweepTrackerTests`.

**Target side (hurtbox contract)** — consequences of the explicit-mask sweep for every hittable prefab:

- The hurtbox is a **trigger** collider on a child GO, Layer 7 **CharacterHitbox** — trigger so it
  never blocks movement or ragdolls.
- **No Rigidbody needed** on the entity or the weapon; the layer collision matrix is irrelevant
  (explicit-mask queries ignore it).
- **Size the hurtbox to the real body.** Low targets are reached by the attacker's `_verticalReach`
  (downward reach capsule), never by inflating the target's hurtbox.
- The target is resolved with `GetComponentInParent<IDamageable>()` from the hurtbox collider —
  `EntityHealth` (an `IDamageable`) must be on the root or any ancestor of the hurtbox. A sibling or
  unrelated GO → hits silently ignored.

### Hit resolution

Every hitbox owner resolves hits the same way: `target.TryReceiveHit(attacker)` → `TakeDamage(amount, attacker, damageType)`
**only on `NotBlocked`** (the attacker overload lets the victim choose knockout vs death — `Scripts/AI/KNOCKOUT.md` → Unconscious); other results deal no damage. Player: `PlayerCombat.OnWeaponHit`. AI:
`EntityMeleeAttacker` (see `Scripts/AI/COMBAT.md`).

**Stance** (player → AI; AI → player / NPC is in `Scripts/AI/COMBAT.md` → Stance): after `TakeDamage`, a live `IStanceTarget` gets `ApplyStanceDamage(amount, canKnockDown)`, which returns the `StanceReaction` it started (read by the hit-stop).
Melee = `StanceMath.ComputeMeleeStanceDamage`: weapon `ResolvedStanceDamage` (archetype `stanceDamage`, or the weapon's
own value when set; unarmed `CombatConfigSO.unarmedStanceDamage`) + Strength × `stancePerStrength`, × `finisherStanceMultiplier` on
`IsMaxCombo()` (unarmed: × the step's `UnarmedAttack.stanceMultiplier` instead — `PLAYER_COMBO.md`). `canKnockDown` = `WeaponSO.ResolvedCanKnockDown` (archetype flag, weapon
`KnockDownOverride`); unarmed never. Arrows snapshot the bow's resolved values at fire time (no Strength / finisher).
Archetypes: sword 25 / no KD (the butcher's knife 15), axe and club 35 / KD, two-handed 45 / KD, bow 10 / no KD. Rules and AI side: `Scripts/AI/COMBAT.md` → Stance.

**Melee stamina:** a swing costs `CombatConfigSO.attackStaminaCost` × `WeaponSO.ResolvedAttackStaminaMultiplier`
(`PlayerCombat.MeleeAttackStaminaCost`; unarmed × 1; two-handed × 2).

**Health damage (spec-stat-scaling-balance, tiers + worked examples in `_bmad-output/balance.md`)** — all through the pure
`DamageMath` (`DamageMathTests`):
- Raw player melee hit = `DamageMath.WeaponBlow` = (`WeaponSO.damageBonus` + stat) × `CombatConfigSO.weaponFinisherDamageMultiplier`
  (1.5) on `IsMaxCombo()`, the combo's last blow (spec-starter-weapons; not for fists, kick, bows or NPCs), where stat = the weapon's `scalingStat` (swords /
  axes STR, bows DEX), 1:1. Fists are a weapon: (`CombatConfigSO.unarmedDamage` 10 + STR) × the step's
  `UnarmedAttack.damageMultiplier`. × `sneakAttackDamageMultiplier` on an unaware target. AI raw = `Entity.AttackDamage` + wielded weapon `damageBonus` (no stat).
- Taken = `DamageMath.Mitigate(raw, armor, CombatConfigSO.minDamageFraction)` = `max(raw − armor, raw × 10 %)`, min 1, applied
  **in the victim's `TakeDamage`** — callers pass raw damage and the blow's `DamageType`, never pre-mitigate. New content:
  pick the tier first, then stay inside its band.
- **Defence per damage type (spec-damage-type-defense):** `DamageDefense` (slash / blunt / pierce ints) on
  `EquipableItemSO.defense`, `Entity.Defense` and summed into `PlayerStats.Defense` (`PlayerHealth`); `EntityHealth` uses
  `Entity.Defense` + `NpcArmament.ShieldDefense`. The armor a hit meets is `DamageMath.DefenseAgainst(defense, type)`; the
  type-less `TakeDamage(amount)` (unknown source) meets the lowest of the three. Every shipped value is uniform (the old
  single number in all three); making types differ is a balance decision — ask Valentin first. `StatType.Defense` /
  `GetStat` read the lowest. Display: item detail "Slash / Blunt / Pierce Defense" lines, stats screen `DEF: S8 B8 P8`.

### Hit-stop + camera impulse (spec-hit-stop-camera-impulse)

Melee contacts the player is part of (lands a hit, takes a hit, a block / parry either way) freeze both bodies and kick
the camera. Arrows, dodges, executions and NPC-vs-NPC contacts get nothing.

- **Raise:** `PlayerCombat.ResolveHit` (melee only, `melee: true` from `OnWeaponHit`) and `EntityMeleeAttacker.HandleHit`
  raise `OnCombatImpact` (`GameEventSO_CombatImpact`, payload `CombatImpact`: attacker, victim, kind, flags) for every
  Hit / Block / PerfectBlock. The player sets `Finisher` (`IsMaxCombo()`), `Stagger` (stance reaction ≠ None) and `Kill`
  (dead, or knocked out by this hit).
- **Listen:** `CombatImpactFeedback` (Player root) ignores contacts without the player, resolves `HitStopRules.Resolve`
  (`HitStopConfigSO`, `Data/Config/HitStopConfig.asset`: switches, durations, forces — edits in play apply to the next hit and
  persist) and calls `HitStopBody.Freeze` on both bodies (`GetComponentInParent`). The camera kick is queued and fired once
  per frame in `LateUpdate` (strongest contact wins — the listener adds impulses, so a sweep through three NPCs would kick
  ×3) through the `CinemachineImpulseSource` on the Player root (world direction attacker → victim + down bias; listener in
  `Scripts/Player/CAMERA.md`).
- **`HitStopBody`** (Player root, `Entity_base` root → every entity; order −20): sets `Animator.speed` to
  `frozenAnimatorSpeed`, zeroes its `NavMeshAgent` velocity each frozen frame, restores the speed on end / `OnDisable`. A new
  freeze extends to the longer one (never adds). Animator auto-resolved (own GO, else first child) — nothing else in the
  project writes `Animator.speed`; anything that does must go through this component.
- **Clock rule:** anything timed against an attack must follow the frozen body: scripted steps (`PlayerAttackStep`,
  `EntityAttackStep`), the player walk and turn (`PlayerController`) and the dodge roll (`DodgeController`, timer + travel)
  scale by `HitStopBody.TimeFactor`; the attack tracker, stall watchdog and combo press buffer read
  `PlayerCombat.AttackClock` (= `HitStopBody.LocalTime` = `Time.time` − time lost to freezes — keeps running when the
  component is disabled). `ActionRootMotion` needs nothing (`deltaPosition` is 0 at speed 0). Pure rules: `HitStopRulesTests`.
- Known limits (deferred-work): NPC agent creep while frozen ≤ acceleration × dt² per frame and NPC brain facing keeps
  turning; stance reaction timers, NPC brain timers and the execute / weapon-switch / nock watchdogs keep running on
  scaled time (≤ 0.2 s per freeze, wide margins). The player's perfect-block window counts down × `TimeFactor`.

### Perfect parry moment (spec-perfect-parry-moment)

Any perfect block the player is part of: `perfectBlockDuration` freeze (0.14 s vs 0.06 s block), `Cue_PerfectBlock` ring,
`PerfectSparks`. When **the player** parries an NPC melee swing (`HitStopRules.TriggersParrySlowMo`: role `PlayerVictim` +
`PerfectBlock`; never an NPC parrying the player, NPC vs NPC, arrows), `CombatImpactFeedback` calls
`ParrySlowMotion.Trigger(delay = the freeze)` (Player root).

- **`ParrySlowMotion` is the only gameplay writer of `Time.timeScale`** (the others: `GameMenuUI` / `DeathScreenUI` 0,
  close / `SaveSystem` load 1). Pure timeline `SlowMotionTimeline` on **unscaled** time: waits the freeze at speed 1, holds
  `slowMoScale` (0.3) for `slowMoHold` (0.3 s), smoothsteps back over `slowMoRecover` (0.12 s). A parry while slowed
  restarts the hold (scale clamped ≥ `MIN_SCALE` 0.05: a 0 would read as a pause). `fixedDeltaTime` × scale while slowed (`scaleFixedDeltaTime`), base restored on every end path.
- **Ownership rule:** it writes only while `Time.timeScale` still reads its last write (`SlowMotionRules.OwnsTimeScale`).
  A pause (0) or a load (1) in between → it stops **without** writing `timeScale`. It only starts at speed 1. Death,
  knockout, `OnLoadStarted` and `OnDisable` stop it at once (back to 1 if still owned). A new `timeScale` writer must
  respect this rule or the two will fight.
- **Colour pulse:** global Volume `ParryPulseVolume` (Player child, priority 10, profile `Data/VFX/ParryPulseProfile`:
  vignette only — Valentin dropped the desaturation after play-testing), weight = `SlowMotionRules.PulseWeight` (follows the time scale, × `pulseMaxWeight`).
  Needs post-processing on the Player camera (on since this spec — Valentin accepted the base look it brings: `PC_RPAsset`'s `SampleSceneProfile`, Neutral tonemapping + bloom 0.25 + vignette 0.2; the pulse blends over it, its vignette at priority 10 wins).
- **Scaled-time audit during the window:** AI timers, stamina regen, attack clock / watchdog / buffer, stance, `GameClock`,
  particles, Cinemachine damping + impulse all slow together (consistent world). Real-time and unaffected: music, SFX
  (pitch, cooldowns, pool), hit-effect pool age, UI fades, camera zoom, death-screen delay. Freezes tick on scaled time,
  so `CombatImpactFeedback` shortens a freeze requested while slowed by the time scale (a re-parry: × `slowMoScale`) — every
  freeze lasts the same real time. The timeline steps ≤ `SlowMotionRules.MAX_TICK` (0.05 s) per frame (a hitch on the parry
  frame must not swallow the hold), and never starts or keeps waiting during `SaveSystem.IsLoading` (old-region NPCs still
  swing while the next world loads).
- Tests: `SlowMotionRulesTests` (timeline, ownership, pulse, trigger, config + Player wiring).

### Hit effects (spec-combat-hit-effects)

A pooled particle effect at the contact point on the same frame as the hit sound, for every melee and arrow contact
(player and NPCs, NPC vs NPC included). Gameplay never instantiates effects.

- **Raise:** `HitEffectRaiser.Raise(channel, result, damageType, attacker, target, point, velocity)` right after the hit
  sound in `PlayerCombat.ResolveHit` (melee: the contact's type / velocity; arrows: Pierce, flight velocity =
  `PlayerCombat.ArrowFlightVelocity(launch, hit, speed)`),
  `EntityMeleeAttacker.HandleHit` and `EntityArcher.ResolveArrowHit` (through `EntityMeleeAttacker.PlayHitEffect`). Channel
  `OnHitEffectRequested` (`GameEventSO_HitEffectRequest`, payload `HitEffectRequest`: kind, position, direction, blood).
- **Rules (pure `HitEffectRules`, `HitEffectRulesTests`):** NotBlocked → `SlashFlesh` / `BluntFlesh` / `PierceFlesh` by
  `DamageType`; Blocked / PerfectBlock → `Sparks` / `PerfectSparks` when the blocker's `IBlockGear.HasBlockGear` (player:
  shield in hand or a melee weapon equipped; `NpcArmament`: shield in hand or a melee weapon wielded), else `Thud`; Dodged →
  nothing. Spray (prefab +Z): slash along the blade velocity when ≥ `MIN_SLASH_SPEED` (fallback away from the
  attacker), blunt away from the attacker, pierce back along the strike (−velocity; fallback toward the attacker), sparks /
  thud back toward the attacker (horizontal). A null channel at a hit site warns once (`HitEffectRaiser`). Flesh effects are tinted by the victim's `IBloodSource.Blood`
  (`EntityHealth` / `PlayerHealth._blood`: `Blood_Human` on `Entity_base` and the Player, `Blood_SpiderIchor` on the spider;
  none → `HitEffectSetSO.defaultBloodColor`).
- **Damage types:** `DamageType` Blunt / Slash / Pierce. Archetypes: sword, axe, two-handed Slash; bow Pierce (arrows are
  Pierce whatever the archetype). Fists Blunt (hitbox default), spider bite Pierce. Read by the hit effect and by defence (above).
- **Play:** `HitEffectPlayer` (`VfxManager` in Core.unity) makes `HitEffectSetSO.poolSizePerEffect` instances per kind in
  `Awake`, reuses an idle one (else the oldest), drops requests beyond `cullDistance` from `Camera.main`.
  `HitEffectInstance` (prefab root) moves / orients, multiplies the start colour of its `_tinted` systems and restarts every
  system. Particles run on scaled time (a hit-stop freezes Animators only, so sprays keep moving).
- **Assets:** `Tools/VFX/Build Hit Effects` (`Editor/VFX/HitEffectPrefabBuilder`) rebuilds everything from code: soft-dot
  texture `Art/VFX/Textures/T_HitFx_SoftDot`, URP `Particles/Unlit` materials `M_HitFx_Alpha` / `M_HitFx_Additive`, prefabs
  `Prefabs/VFX/HitFx_*`, `Data/VFX/HitEffectSet`. Tune the layer values in the builder and re-run (GUIDs kept) — hand edits
  to the prefabs are overwritten. Blood layers are authored light grey so the tint sets the hue.
- New body type: give its `EntityHealth` a `BloodSO`; new weapon family: set the archetype's `damageType`; new creature
  hitbox: set its `WeaponHitbox._damageType` (`Prefabs/Entities/Monsters/CLAUDE.md` checklist).

### Hit-window tooling

- `HitWindowEvents` (pure) — frame↔time conversion and add/replace/remove of `HitboxEnable/HitboxDisable`
  pairs by id. **FBX importer events are normalized over `firstFrame..lastFrame`; `.anim` events are
  seconds** — always convert through it. Covered by `HitWindowEventsTests`.
- **Hitbox Tuner** (`Tools/Combat/Hitbox Tuner`, `Assets/_Game/Editor/HitboxTunerWindow.cs`) — scrub a
  clip on a scene / Prefab-Mode entity, see posed hitboxes + swept trail, add `Hitbox_<id>` to a bone,
  write/remove events.
- **Weapon Pose Tuner** (`Tools/Combat/Weapon Pose Tuner`) — archetype drawn / sheathed poses and weapon grips:
  `Prefabs/Items/Weapons/WEAPON_TOOLS.md` (incl. the `AnimationMode` bone-revert gotcha).
- **Debug sweeps** — `Tools/Combat/Show Hitbox Sweeps` toggles `HitboxDebug.DrawSweeps` (editor-only,
  EditorPrefs). Play-mode gizmos: yellow samples fading over 1 s, red hits. Compiled out of builds.

---

## PlayerCombat Hitbox Binding — `OnVisualsRefreshed`

`PlayerCombat` (re)binds its hitbox when the `GameEventSO_Void _onVisualsRefreshed` channel
(`Data/Events/OnVisualsRefreshed.asset`) fires. `EquipmentVisuals` raises it at the **very end** of
`Refresh()`, after `_weaponVisual` is assigned, so `ActiveWeaponGO` is valid in the handler.

- Handler = `UnbindWeaponHitbox()` then `BindWeaponHitbox()`: cache the equipped `WeaponSO`, find
  `WeaponHitbox` under `ActiveWeaponGO` with **`GetComponentInChildren<WeaponHitbox>(true)`** (`Drawn` is
  inactive while sheathed), `SetOwner` + subscribe `OnHit`. No weapon visual, or a visual without a
  hitbox → `BindUnarmedHitbox()` (activates and binds **both** hands, `_unarmedHitbox` + `_unarmedHitboxLeft`; the hand of
  each step is picked in `OnAttackStateEntered` — `PLAYER_COMBO.md` → Unarmed Combo).
- `OnEnable` also calls `BindUnarmedHitbox()` directly — a startup safety net, because listener order is not
  guaranteed (`Scripts/Inventory/CLAUDE.md` → Rules) and `EquipmentVisuals.OnEnable` may raise before `PlayerCombat`
  subscribed.
- **Why not `_onEquipmentChanged`?** `PlayerCombat` would receive it before `EquipmentVisuals.Refresh()`
  ran → `ActiveWeaponGO` still stale/null.
- **Why not a C# event?** Cross-system (`Game.Inventory` → `Game.Combat`) communication must use
  `GameEventSO<T>` channels (project-context.md).

---

## Draw / Sheathe (R — `DrawWeapon` action)

Spec: `spec-player-draw-sheathe-animations.md`. `PlayerCombat.OnDrawWeaponStarted` flips
`PlayerStateManager.SetInCombat(...)` (state + animator bool) **immediately** and calls `BeginWeaponSwitch(draw, speed)`
(`IsSwitchingWeapon` + `DrawWeapon` / `SheatheWeapon` trigger, `WeaponSwitchSpeed` = `CombatConfigSO.weaponSwitchAnimSpeed`).
**Leg step (spec-sword-drawn-animation-polish):** the three switch starts (R, equip-swap sheathe, equip-swap draw) pass
`WantsSwitchStep()` as `BeginWeaponSwitch`'s `legStep`: the pure `WeaponSwitchStepRule.ShouldStep` (tested) — the equipped
weapon's archetype has `fullBodyCombatLocomotion` (sword), no move input, grounded, not sneaking, not swimming. The fists → weapon action-bar swap passes no step (the legs already stand in the
combat stance). The legs
then step into / out of the sword stance on the Base Layer; timing, the switch lock and `WeaponSwap` are unchanged.

The weapon visual moves (`EquipmentVisuals.SetCombatState(IsInCombat)`) only in `CompleteWeaponSwitch()`, reached from:

| Path | Why |
|------|-----|
| `WeaponSwap` clip event → `AnimationEventReceiver.WeaponSwap` | timing (hand at the hilt / sheath) |
| `SMB_WeaponSwitchState.OnStateExit` → `OnWeaponSwitchStateExited(drawState)` | interrupt net (dodge / jump before the event) — **only if `drawState == _pendingDraw`**, or the previous state blending out after a quick re-press finishes the new switch early |
| `Update`: `IsDodging` / `IsAirborne` while switching | a dodge / jump on the same frame as R wins the AnyState order — `Draw_State` is never entered, so no exit net |
| `Update` watchdog (`weaponSwitchTimeout / weaponSwitchAnimSpeed`) | trigger never taken / controller swapped mid-clip |
| `HandleVisualsRefreshed`, `OnDisable` | equip change mid-clip; no watchdog while disabled |

`HandleVisualsRefreshed` also re-pushes `SetInCombat(IsInCombat)`: `Refresh()` reassigns `runtimeAnimatorController`,
which resets **every** animator parameter (a drawn player would sit in `LockOn Locomotion` and latch `Attack_1`).

`CompleteWeaponSwitch` no-ops unless `IsSwitchingWeapon`. Unarmed runs the same flow (base-controller clips `Draw unarmed` / `sheath unarmed`, no visual).
`SetDead(true)` keeps `IsSwitchingWeapon` (IsBusy blocks R; watchdog / load fix the visual). `PlayerSaveAdapter` forces the
sheathed stance when `IsInCombat || IsSwitchingWeapon`.

- R is gated by `CanSwitchWeapon()`: not busy, attacking, blocking, dodging, airborne, or already switching — block
  would pull the UpperBody layer out of the clip, and dodge / jump / fall play full-body (UpperBody weight 0, the
  draw / sheathe clip hidden). `CanAttack()` / `CanBlock()` also require `!IsSwitchingWeapon`.
- `CanAttack()` / `CanBlock()` require `IsInCombat` (gated in `PlayerStateManager`, see
  `Scripts/Player/CLAUDE.md`); `CanDodge()` does not. `IsInCombat` starts `false` (sheathed).
- The `DrawWeapon.started` unsubscribe goes inside the `if (_input == null) return;` guarded block of
  `OnDisable`, like Attack/Block.
- Socket and `Drawn`/`Sheathed` conventions: `Prefabs/Items/Weapons/CLAUDE.md`.

**Action-bar equip swap** (spec-action-bar-equip-swap): `OnEquipSwapRequested` → `HandleEquipSwapRequested` stores
`_pendingEquip` and starts a sheathe. `CompleteWeaponSwitch` (any path) only marks `_swapSheathed`; `UpdatePendingEquipSwap`
finishes it from `Update` once the player is free (`CanChangeEquipment`, not incapacitated / executing / in dialogue):
`FinishEquipSwap` → `Equip` → `BeginDraw` (skipped when no weapon is left, e.g. a shield that pushed the bow back). Never from
the `WeaponSwap` event or the SMB exit: `Equip` swaps the animator controller. A dodge / stagger mid-sheathe makes the swap
wait and then draw with the clip. Fists drawn: a weapon is equipped and drawn without a sheathe, a shield just equipped.
`ClearPendingEquip` runs in `HandleVisualsRefreshed` (any other equip / load), R, `SheatheForSwimming`, `OnDisable` and on
death; an item gone from the inventory at the finish leaves the player sheathed (Warn). `EquipmentSystem.Equip` records the
item as equipped **before** `RemoveItem`, so the bar's inventory-changed `ValidateSlots` keeps its slot.

---

## Blocking (spec-shield-offhand-blocking, spec-unshielded-blocking, spec-player-block-front-arc)

Right click blocks in every melee mode — fists, one-hander, two-hander; a bow aims instead. A refused press
(`CanBlock()`) is silent when the player is busy or sheathed, else warns the first failing condition (`BlockRefusalReason`,
pure, `BlockRefusalReasonTests`; same rule as `AttackRefusalReason`) — keep it in step with `CanBlock`. Values come from the pure
`PlayerCombat.ResolveBlockValues(shield, config)` (`PlayerBlockValuesTests`): a shield **in hand**
(`EquipmentVisuals.ShieldInHand` = a `ShieldSO` in the Offhand slot and a drawn weapon visual — fists never draw it) gives
`ShieldSO.blockStaminaCost` / `perfectBlockWindow`; no shield gives `CombatConfigSO.unshieldedBlockStaminaCost` (25) /
`unshieldedPerfectBlockWindow` (0.2 s). Shield (or null) and the cost are snapshotted at the raise (`_blockShield`,
`_blockStaminaCost`). `BlockSourceChanged()` (held shield ≠ snapshot, or a bow equipped) lowers a raised block in
`HandleVisualsRefreshed` and fails `TryReceiveHit` closed — the next press snapshots the new values. Every lower goes through
`LowerBlock()`. Shields: Round 20 stamina / 0.35 s / +3 defence (each type), Kite 12 / 0.2 s / +6. Clips (`Block_State` + overrides):
fists `Unarmed Block Guard`, two-hander `2hand blocking`, sword alone `Sword Braced Guard` (blade diagonal, left palm on
the blade), sword + shield `Block Idle` — picked by the `ShieldInHand` float passed to `SetBlocking(true, shield != null)`
(`Controllers/CLAUDE.md` → `Block_State`). NPC side: `Scripts/AI/COMBAT.md` → Blocking.

**Front arc:** a block or perfect block works only within `CombatConfigSO.playerBlockArcHalfAngle` (75°) of the body's facing, toward
the attacker's position (an arrow's shooter). From outside it `TryReceiveHit` returns `NotBlocked` and takes nothing from the block
(still up, no block cost, window kept; a landed kick still drains stamina, `KickRules`). Pure rule `BlockArc`, shared with `EntityGuard` (per style, 50–60°, plus its reach). Without lock-on
nothing turns a blocking player to his attacker: he faces his last move.

---

## Ranged — Bow

Aim, nock, shot, `BowAimCorrection`, spread and `ArrowProjectile`: `BOW.md`.

---

## Combat tells (ICombatTells)

`Game.Combat.ICombatTells` (`IsGuarding`, `IsHealing`) is what a fighter shows between swings. `PlayerCombat` implements it
(`IsBlocking` / `IsDrinking`); NPC fighters read it to kick a held guard and press a heal (`Scripts/AI/COMBAT.md` → Fighter
tools and tiers). Like `IMeleeThreat`, it keeps `Game.AI` free of player types.

---

## Execute stomp (F)

`PlayerExecution` finishing off an unconscious NPC: `EXECUTE.md`.

---

## Code Review Checklist — Combat Scripts

| Severity | Pattern |
|----------|---------|
| HIGH | `WeaponHitbox` bound without `SetOwner(...)` — the owner's own hurtbox (Player `Hitbox`, layer 7) can be hit; `Enable()` logs a "no owner" warning |
| HIGH | `GetComponentInChildren<WeaponHitbox>()` without `includeInactive: true` — sheathed `Drawn` is inactive; attacks silently fall back to the unarmed hitbox |
| HIGH | `PlayerCombat` subscribing to `_onEquipmentChanged` for hitbox binding — use `_onVisualsRefreshed` (raised at the end of `Refresh()`) |
| HIGH | Plain C# event across the `Game.Inventory` → `Game.Combat` boundary — use `GameEventSO<T>` |
| MEDIUM | Hitbox shape collider left enabled, not Box/Sphere/Capsule, or on a child instead of the hitbox GO itself |
| MEDIUM | Low-target misses "fixed" by inflating the target's hurtbox — tune the attacker's `_verticalReach` / `_reachPadding` |
| MEDIUM | Weapon hit applied with `TakeDamage` directly — always `TryReceiveHit` first, damage only on `NotBlocked` |
| MEDIUM | New attack-timed logic on `Time.time` / raw `Time.deltaTime` (step, watchdog, buffer) — use `HitStopBody.TimeFactor` / `AttackClock`, or a hit-stop makes it drift |
| MEDIUM | Code writing `Animator.speed` outside `HitStopBody` — the hit-stop restores the speed it captured and would undo / fight it |
| MEDIUM | Gameplay code writing `Time.timeScale` / `fixedDeltaTime` outside `ParrySlowMotion` (pause screens and the load excepted) — see Perfect parry → ownership rule |
| MEDIUM | `OnDrawWeaponStarted` not gated by `CanSwitchWeapon()` (attacking / blocking / airborne / switching) |
| MEDIUM | Code moving the weapon visual on R directly instead of through `CompleteWeaponSwitch` — breaks the event timing and the switch lock |

Combo/animation-event checklist rows: `PLAYER_COMBO.md`. `WeaponSO` subclassing rules:
`ScriptableObjects/Items/CLAUDE.md`.
