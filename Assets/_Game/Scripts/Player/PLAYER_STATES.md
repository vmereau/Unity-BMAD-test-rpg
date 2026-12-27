# Player States — seated, climbing, aim, drinking, sneak, swimming, steep slopes, aggro movement, stance, unconscious

> Read when touching `PlayerSeating`, `PlayerClimbing`, `PlayerSneak`, `PlayerSwimming` / `SwimRules`, `SlopeSlide` / `SlopeRules`, `PlayerMovementStamina` / `PlayerFallDamage`,
> `PlayerStance`, `PlayerPotionDrinker`, the player side of bow aim, or the unconscious flow in `PlayerHealth`.
> Gate table and `IsBusy` rules: `CLAUDE.md` in this folder.

---

## Seated — PlayerSeating (spec-npc-activities-seats)

`PlayerStateManager.IsSeated` / `SeatedStateHash`, set by `PlayerSeating` (`SetSeated(bool, hash)`, exits sneak). Part
of `IsBusy` (every `Can*` false), and added to `DodgeController`, `InteractionSystem.IsPlayerUnable`,
`ActionBarSystem.TryUseSlot` and `PlayerController` (no movement, no lock-on rotation, no FaceSpeaker turn).
**`UIScreenManager.OpenTab` is deliberately not gated**: inventory and the other tabs open while seated (any game
action still stands the player up). `PlayerAnimationDriver` holds movement at 0 and plays the seat's state through
`PlayActivity` while seated, `StopActivity` on standing. Flow, refusals and stand-up inputs: `Scripts/World/INTERACTION.md`
→ Seats. Save: `PlayerSaveAdapter._seating` — captured at the seat's approach pose, a load stands up first. `StoodUpThisFrame`: the key that got him up does nothing else (no jump, no interaction).
**A seat destroyed under the player** (a load reloads the region before the player restore; a region unload) is Unity-null
but still held: `StandUp` / `Update` test the field with `ReferenceEquals` and clear `IsSeated` anyway (before
spec-camp-population-fixes a load while seated left `IsSeated` true for good — busy, unable to move or sit;
`PlayerSeatingTests`).

---

## Climbing — PlayerClimbing (spec-climbable-ladders-arrival-towers)

`PlayerStateManager.IsClimbing`, set by `PlayerClimbing` on `OnLadderRequested` (`Ladder.Interact`). Same gates as Seated:
part of `IsBusy`, no dodge, interaction, action bar or movement; `UIScreenManager.OpenTab` stays open on purpose.
Lock-on is released and refused (`LockOnSystem.CannotLock`): the camera stays free. The CharacterController is **off** during the climb and
`PlayerClimbing` places the body; the weapon is sheathed and the torch hidden (`EquipmentVisuals.SetHandsFree`).
- **He walks there first** (spec-ladder-walk-up): `PlayerWalkUp`, shared with doors and seats, plans a path over plain NavMesh
  floor to the point where the climb starts (tuning in `LadderConfigSO` → *Walking up to it*), and `PlayerController.Drive` moves him at
  walk speed for one frame at a time, so collisions, gravity and animation are the usual ones. The walk is **not** part of
  `IsBusy` and has no state flag: any action, a hit, a dialogue, a menu or a teleport ends it (`PlayerWalkUp.StopReason`), E on the same
  ladder only stops it. No path, or one over `walkUpLongest`: he slides on, as before. `PlayerWalkUp` runs before `PlayerController`, so the
  drive and a cancelling input both count in the same frame.
- Forward / back climb, whatever the camera shows. The key held while getting on is ignored until released, or the player would
  climb straight back off. With a menu or a dialogue open he hangs on.
- Jump or Dodge (that press never also jumps: `CanJump` is false on the frame the climb ends) lets go while on the rungs (not during the short moves on and off); so do a stagger, knockout, death, story
  hold, or the ladder going away. Above another climber he pushes off the rungs first. `Release` makes one tiny
  `CharacterController.Move`: a controller switched back on still says `isGrounded` from before, which allowed a jump in mid-air.
  He then falls as usual: `fallSafeHeight` is 11 m, so no ladder of today hurts him.
- Save: the nearest end of the ladder (`TryGetStandPose`, `PlayerSaveAdapter`); a load lets go first.
- Rules, NPC side, adding a ladder: `Scripts/World/Ladders/CLAUDE.md`.

---

## Bow aim — player side

While aiming (`IsAiming`): `PlayerController` faces the camera yaw + `PlayerConfigSO.aimStanceYaw` (45° side-on stance)
with no sprint; `Game.Combat.BowAimCorrection` turns the spine onto the crosshair after the Animator
(`Scripts/Combat/BOW.md`); `CameraController` blends `CombatConfigSO.aimFollowOffset` / `aimFieldOfView` /
`aimSensitivityMultiplier` (refs `_stateManager`, `_cinemachineCamera`). R is blocked while aiming.

---

## Drinking — PlayerPotionDrinker

`CanDrink()` / `IsDrinking` blocks attack, block, aim, R, dodge, jump, execute, sprint — walking stays free; inventory open
is allowed (not `IsBusy`). `PlayerPotionDrinker` (Player root, `IPotionDrinker`) → `SetDrinking(bool)`; `PotionItemSO.OnUse`
hands it potions (kind `Potion`), the caller consumes the item on start. Heal at `CombatConfigSO.drinkHealTime`; interrupted
(potion lost before the sip) by `PlayerHealth.DamageRevision` change, incapacitated, dead, swimming, execute / scripted
hold, a load. `DodgeController` checks `IsDrinking` itself; `PlayerAnimationDriver` re-pushes `IsDrinking` every frame.

---

## Sneak — PlayerSneak

`PlayerSneak` (Player root, implements `Game.Stealth.IStealthTarget`) owns the **Crouch (C)** toggle and
reads Sprint/Move: Sprint held while moving → `ExitSneakToSprint()` (clears `IsSneaking`, fires
`SneakToSprint` → `sneak to sprint` clip into running). `CanSneak() = !IsBusy && !IsAirborne && !IsDodging`
— attacking and blocking are allowed and **never** clear sneak. The other exits live in
`PlayerStateManager`: `SetDodging(true)`, `NotifyJumpStarted()`, `SetDead(true)` and `SetInDialogue(true)` (NPC conversations only — pickups, doors and containers keep the stance) clear `IsSneaking`
without a stand-up clip; `PlayerSneak` also clears it when `IsAirborne` (walking off a ledge). `PlayerController` uses `PlayerConfigSO.sneakSpeed` while sneaking.
`PlayerSaveAdapter.Restore` forces `SetSneaking(false)` (sneak is not saved). `VisibilityPoint` = feet +
`StealthConfigSO.standing/sneakingVisibilityHeight` (the AI line-of-sight aim point).

**Crouched height (`PlayerCrouchBody`, rules in `CrouchRules`, spec-wolf-den-interior).** Sneaking shrinks the
CharacterController to `PlayerConfigSO.crouchedHeight` (1.15 m, feet kept in place), everywhere in the game. It grows back
only when a sphere cast up (Default layer) finds room. While it can't, `PlayerStateManager.IsUnderLowRoof` is true: C and
Sprint don't end the sneak, `CanJump` / `CanDodge` are false, and anything else that clears `IsSneaking` (stagger,
knock-down, dialogue) is followed by a new sneak as soon as `CanSneak()` allows. A load puts the player back standing or
crouched by what fits (`FitToPlace`, called by `PlayerSaveAdapter` before the controller is enabled again).
**A gap over ~1.2 m high is now a way in:** close a place that must stay shut with something visible that reaches lower.

---

## Swimming — PlayerSwimming (spec-water-and-swimming)

`PlayerSwimming` (Player root, `[DefaultExecutionOrder(-10)]`, before `PlayerController`) finds water with one
`OverlapSphereNonAlloc` just above the feet on `_waterMask` (layer `Water`, triggers only); surface = highest
`collider.bounds.max.y`. No water script, no trigger callbacks (those would also fire for child hitboxes). Pure rules:
`SwimRules` (`SwimRulesTests`). Tunables: `PlayerConfigSO` `[Header("Swimming")]`.

- **Depths** = surface above the feet. Keep `swimExitDepth < swimEnterDepth <= swimFloatDepth`, or the float height
  ends the swim at once. The shore needs no code: rising ground pushes the `CharacterController` up past the exit depth.
- **`PlayerController`:** `ApplySwimHeight` replaces jump + gravity while swimming; speed = `swimSpeed` / `swimSprintSpeed`.
- **Sprint:** `IsSwimSprinting` drains `swimSprintStaminaPerSecond`, consumed in whole points (`StaminaSystem.Consume` logs
  and raises the HUD event each call). Empty → normal speed until Sprint is released.
- **Gates:** `!IsSwimming` wraps the instance `Can*` methods; the pure `Evaluate*` signatures stay untouched. `IsAirborne`
  stays false while swimming. `DodgeController` checks `IsSwimming` itself. `LockOnSystem` releases and refuses a lock.
- **Weapon:** `PlayerCombat.SheatheForSwimming` ends attack / aim / block and sheathes instantly, without a clip (the
  swim state is full-body, which hides the UpperBody sheathe).
- `PlayerAnimationDriver` pushes `IsSwimming` **every frame**: `Refresh()` and `Rebind()` reset all parameters.
- A dodge delays the swim until it ends. Death clears `IsSwimming`; the body sinks. Not saved: detection re-runs after a load.
- **Stance reactions:** the driver sends `IsSwimming && !IsIncapacitated`, so a stagger / knockdown clip isn't cut by the
  held bool. `CameraController` limits look-up to `_swimPitchMin` while swimming (the surface is invisible from below).
- Water surface and basin recipe: `Prefabs/CLAUDE.md` → Water volumes.

---

## Steep slopes — SlopeSlide (spec-player-steep-slope-slide)

- `PlayerController.MoveBody` hands `SlopeSlide` the contacts of its Move. Ground over the controller's `slopeLimit` slides him
  down after `slideDelay`; landing on it from a jump or a roll slides at once. Tuning: `PlayerConfigSO` → Steep slopes.
- **Contact normals lie at edges** (stair nose, ledge): a short ray just past the contact finds walkable ground there.
  Several steep contacts are summed: two faces that hold him count as standing.
- **The slide's Move never leans into the face:** PhysX ignores such a Move, and he would hang there. It goes along the face
  plus a small press straight down.
- Input steers sideways only. Held in place for `slideHeldTime`, he stands again and can jump out.
- He is grounded while sliding, so fall damage works as before (a grounded frame ends the fall).
- Swimming, seat, ladder, teleport and disabling the controller end the slide. There is no slide clip: legs stand still.
- `OnControllerColliderHit` isn't sent in EditMode unless `runInEditMode` is true on the component.

---

## Aggro movement costs & fall damage (spec-movement-stamina-fall-damage)

- `PlayerMovementStamina` (Player root, `[DefaultExecutionOrder(-5)]`: after `PlayerSwimming`, before `PlayerController`):
  while `IsAggroed`, running (Sprint + move, `CanMove`, not swimming / sneaking / aiming / drinking / dodging) drains
  `SprintStaminaPerSecond` in whole points (`MovementStaminaRules.DrainStep`, same pattern as swim sprint); short →
  `IsRunExhausted` → `PlayerController` drops to walk speed until Sprint is released. `TryPayJump()` (called by
  `ApplyJump` after `CanJump` + input) charges `JumpStaminaCost` while aggroed; short → no jump, nothing spent. Out of
  aggro both are free. Base values `PlayerConfigSO` `[Header("Aggro")]`; **modifiers go through
  `SprintDrainMultiplier` / `JumpCostMultiplier`** (equipment / skills / stats) — never edit the config at runtime.
- `PlayerFallDamage` (Player root, `LateUpdate`): fall = highest y since `CharacterController.isGrounded` was last true
  − landing y; `MovementStaminaRules.FallDamage` (`[Header("Fall Damage")]` `fallSafeHeight` 11, `fallDamagePerMetre`
  4) → `PlayerHealth.TakeUnmitigatedDamage` (no Defense, never a knockout, hurt sound, can kill). Any grounded frame ends
  the fall — a CC counts steep terrain contacts as ground, so sliding down a face is several short falls (the goat-track
  drop's ~10 m + ~7 m steps deal nothing). Swimming, death, unconscious, a one-frame move > 4 m **sideways or upward**
  (never downward: a hitch mid-fall must not cancel it) and `ResetFall()` (called by `PlayerController.ResetVerticalVelocity`,
  i.e. a load teleport) cancel it. A landing in swimmable water (`PlayerSwimming.IsInSwimmableWater` — a fast fall can hit a
  shallow pool's floor before swim mode starts) deals nothing. Landings ≥ 2 m log their height (tuning).
- The run debt is kept between runs (tapping Sprint never runs free); exhaustion clears on Sprint release or aggro end.
  `PlayerSneak.IsSprintingWhileMoving` ignores an exhausted Shift (walk speed, so sneak isn't dropped).

---

## Stance — PlayerStance (spec-player-stance-stagger-knockdown)

`PlayerStance` (Player root, `Game.Combat.IStanceTarget`) runs the shared `StanceMeter` with the `CombatConfigSO`
`[Header("Player Stance")]` settings — same rules as `EntityStance` (`Scripts/AI/COMBAT.md` → Stance). AI hits call
`ApplyStanceDamage` (landed) / `ApplyBlockedStanceDamage` (regular block: × `blockStanceMultiplier`, never knockdown);
perfect block / dodge never reach it. Hyper-armor: `playerAttackStanceResistance` while `IsAttacking`. A reaction →
`PlayerCombat.InterruptForStance()` (attack + combo ended, block lowered, PB window closed, aim stopped) then
`PlayerStateManager.BeginStagger(variant)` / `BeginKnockDown()` (flag + exits sneak + `PlayerAnimationDriver.PlayStagger`
/ `PlayKnockDown`); recovery → `EndStanceReaction()`. Health damage still lands while down. `SetDead(true)` clears the
flags (and the meter refills while dead); `PlayerSaveAdapter.Restore` calls `ResetStance()` (a load mid-reaction rebinds
the Animator). Systems outside the `Can*` gates check `IsIncapacitated` themselves: `DodgeController`, `InteractionSystem`
(no focus / E), `ActionBarSystem.TryUseSlot`, `UIScreenManager.OpenTab` (an equip mid-reaction would swap the controller),
`PlayerController` lock-on rotation. Hidden — no UI, not saved.

---

## Unconscious — PlayerHealth (spec-unconscious-knockout)

A 0-HP blow from a non-hostile humanoid knocks the player out (rule in `Scripts/AI/KNOCKOUT.md` → Unconscious): no
`_onPlayerDied`, no death screen. `PlayerHealth.KnockOut` → `PlayerCombat.InterruptForStance()` +
`PlayerStateManager.SetUnconscious(true)` (`IsUnconscious` is part of `IsIncapacitated` → every gate closes; clears
block / attack / aim / sneak / stance flags; held knocked down clip) and raises `OnPlayerKnockedOut` (`GameEventSO_Void`):
`UIScreenManager`, `ContainerUI`, `CookingUI`, `SleepUI`, `NPCTradeUI` and `DialogueSystem` close like on a death. `PlayerHealth.Update` regains HP (HUD event each
tick), then `BeginGetUp()` (get-up clip), then `SetUnconscious(false)`. Monster / hostile hits still kill a downed player
(`SetDead` clears the flag). Not saved: `RestoreHealth` clears it with `resetAnimator: true`. `PlayerStance` refills and
ignores stance while unconscious.

**Downed for execution** (spec-murder-fight): while a murder is pending, the 0-HP blow of a murder witness
(`MurderFight.ShouldDownPlayerForExecution`, not swimming) knocks out with `_awaitingExecution`: no HP regain, no get-up,
a witness's blow on an unconscious player ignored (any other lethal hit still kills). A fresh knockout or getting up
clears the flag. `PlayerHealth` is `IExecutable` (`CanBeExecuted` =
awaiting execution only — the player's own stomp never targets him) and `IExecutionVictim` (`RecoverFromExecution` = a
normal knockout from then on). The NPC's stomp calls `Execute` → `Die`. Save is refused while unconscious, so it is
never saved.
