
## From spec-items-create-command (2026-10-22)

- **Thin world items are hard to focus/pick up** — `ItemAssetBuilder` fits the BoxCollider exactly to the renderer
  bounds (lockpick: 0.15 × 0.019 × 0.045 m). Consider a minimum collider thickness (or a separate trigger/interaction
  collider) for thin items; tune after a play test. Also applies to `WeaponCreatorWindow` world prefabs, which
  additionally lack `InteractionHighlight` (pre-existing).

- **`NpcShopEditor` scene path untested** (from spec-npc-shop-dialogue-command review) — only the pure
  `ApplyStockChange` is covered. `SetStock` / `FindInstances` / dirty-scene + Play-mode refusal / `SerializedProperty`
  write-back have no automated test; would need a temp scene with an `Entity_base` instance in an EditMode test.

## From spec-lockpick-consumable-requirement (2026-10-22)

- ~~**Action-bar HUD not refreshed after a non-UI inventory change**~~ — resolved by spec-ui-state-hygiene (2026-10-28).
- ~~**Failed-lock toast spam**~~ — resolved by spec-ui-state-hygiene (2026-10-28).
- **Quest log "new entry" marker** (from `spec-quest-log-info-panel-redesign`, 2026-10-23) — flag a quest row when
  a part / step became active since the player last viewed it. Needs a persisted per-quest "last seen" snapshot (save
  system) — out of scope for the redesign.

## From spec-harvestable-plants (2026-10-23 review)

- **Interaction cast buffers vs dense plant patches** — `InteractionSystem` sphere casts use 16-entry NonAlloc
  buffers on layers 8 + 9; a dense patch of harvestable triggers in `nameRange` can push NPCs / items out of the
  focus candidates and flicker name tags. Enlarge the buffers or cast layer 9 separately when patches get dense.
- **`ItemIconGenerator` preview wait has no timeout** (pre-existing) — if `AssetPreview` never returns a texture for
  one source, `EditorApplication.update` polls forever and later runs report "Already running" until a domain
  reload. Add a frame cap that skips items whose preview stays null.

## From spec-combo-lock-and-lock-on-fixes (2026-10-23 review)

- **Lock-on collider layout** — ragdoll bone colliders sit on layer 6 (Characters), the lock-on layer. The 64-slot buffer covers ~5 spiders; a dense fight could still truncate. Proper fix: one dedicated lock-on collider per entity, ragdoll bones on another layer.
- **Late combo press consumes stamina** — a press during the uninterruptible blend-out to `CombatIdle` is dropped cleanly but its stamina is spent. Options: retime `ComboWindowClose` to ≤ the exit time (clip events), or refund on a dropped queued step.
- [Resolved in spec-hit-stop-camera-impulse: watchdog / tracker / press buffer read `PlayerCombat.AttackClock` (frozen time excluded); an attack-speed stat would still need its own clock] **Stall watchdog vs `Animator.speed`** — `attackStallTimeout` uses scaled time; a future hit-stop / attack-speed modifier (animator speed ≠ 1) could false-trigger it. Scale or skip the check when the player Animator speed changes.
- **Dodge during a combo blend** — both combo transitions use `interruptionSource = None`; verify AnyState → Dodging still cuts in mid-blend (otherwise the roll animation lags the dodge movement by up to the 0.42 s blend).

## From spec-cooking-stations (2026-10-23 review)

- ~~**Character tabs open over world screens**~~ — resolved by spec-ui-state-hygiene (2026-10-28).
- ~~**`ItemSlotUI` drag ghost leaks when its panel closes mid-drag**~~ — resolved by spec-ui-state-hygiene (2026-10-28).

## From spec-cooking-experiment-and-recipes (2026-10-23)

- `CookingUI.RefreshRecipes` destroys / re-instantiates every recipe row on each refresh (incl. hotkey presses) — fine at 2 recipes, pool rows if the list grows.
- Quest Explorer counts a `RecipeSO` as its fact's setter even when no `CookingStation` lists it — a quest gated on it could never progress without a validator warning.
- Two station recipes with the same ingredient multiset: the first always wins, the second can never be discovered; no warning yet.
- `PlayerRewardSO.RewardFactType` has no Recipe entry — recipe discovery can't trigger a reward yet.
- `Item_AppleMushroomSandwich` reuses the bread model (`SM_FoodKitBread_01a`); the 5 new foods have no icons (gray placeholders).

## From spec-recipe-items-and-craft-count (2026-10-23 review)

- **Recipe item for a recipe no station lists** — `RecipeItemSO` sets the fact even when no `CookingStation._recipes` contains its `RecipeSO`; the player pays for a recipe that never shows in any Recipes tab. Add a validator (Quest Explorer or `ItemCatalog` sync) that every recipe-item recipe is cooked somewhere.
- ~~**Inventory selection after the last unit is used**~~ — resolved by spec-ui-state-hygiene (2026-10-28).

## From spec-meal-permanent-stat-bonus (2026-10-23 review)

- **Meal claim vs max-HP bonus restore in two load phases** — `SaveSystem.BeginLoad` restores facts (incl. `Meal.BonusClaimed.*`) before the region reload, `PlayerSaveAdapter` restores `bonusMaxHealth` after. If the reload fails (`FailLoad`), facts are already replaced while the player keeps its bonus → the meal can be claimed again. Pre-existing atomicity gap of facts vs player state; restore facts on `FailLoad` or apply both together.
- ~~**Detail panel stale after an action-bar use while the inventory is open**~~ — resolved by spec-ui-state-hygiene (2026-10-28).

## From spec-quest-item-rewards-trout-recipe (2026-10-24 review)

- ~~**Dialogue-type rewards re-fire on every node replay**~~ — resolved by spec-trade-save-reward-fixes (2026-12-22): `OnDialoguePlayed` is raised only when the fact turns true.
- ~~**Spider quest tracks 2 spiders, text says "All five"**~~ — resolved by spec-remove-spider-quest (2026-11-16): the test quest was removed.
- **Quest reward race during load** — `RestoreFacts` (`BeginLoad`) runs before `QuestEventsManager.ReseedState` (`FinishLoad`); a fact change during the async region reload could fire `OnQuestCompleted` and its rewards / toasts. Reseed right after `RestoreFacts` or ignore fact changes while loading.

## From spec-game-clock-and-bed-sleep (2026-10-26)

Follow-up features built on `GameClock` (split out of the time-tracking request):

- **Status effects** — shipped as `spec-status-effects-food-regen` (2026-10-26); follow-ups in its section below.
- **NPC routines** — shipped as `spec-npc-routines-day-night` (2026-10-27); follow-ups in its section below.
- ~~**Day/night lighting**~~ — shipped as `spec-day-night-cycle` (2026-10-26).
- **Wait anywhere** — explicitly not wanted for now (beds only); revisit if needed.
- ~~`SleepUI` tabs-over-world-screen gap~~ — resolved by spec-ui-state-hygiene (2026-10-28).

### Review findings deferred (spec-game-clock-and-bed-sleep, 2026-10-26)

- **Hour listeners after a load / skip** — `GameClock.Restore` raises nothing and `SkipTo` raises only the final hour, so
  future hour consumers (routines, lighting) must re-evaluate from `Now` on `OnLoadFinished` / `OnTimeSkipped` instead of
  relying on every `OnHourChanged`; hour-specific triggers inside a skipped span are not delivered. Decide when the first
  listener lands.
- **Failed load leaves the restored clock** — `BeginLoad` restores the time before the region reload and `FailLoad`
  doesn't roll it back (same pre-existing gap as facts / recipe crafts).
- **Sleep hostile gate is distance-only** — no line of sight / awareness: a hostile behind a wall or a passive
  hostile-faction animal within `sleepHostileRadius` blocks the bed. Revisit with real bed placements.
- **World keeps running under the sleep panel and fade** — the player is busy (cursor unlocked) but enemies still act;
  the header time is captured at open and goes stale; a hostile arriving during the 0.5 s fade isn't re-checked at the skip.
  Same pattern as cooking / containers; consider pausing gameplay (or the clock) while `SleepUI.IsOpen`.

## From spec-status-effects-food-regen (2026-10-26)

- **Effect scope not built yet** — stat modifiers, a damage kind (poison: should it bypass Defense?), more stacking
  policies (extend / keep-stronger), effect tags, NPC / enemy hosts (poisoned weapons). Regen potions maybe later;
  magic undecided.
- **`SE_WellFed` has no icon** — HUD shows an amber square; needs an icon prompt (`ui:create` / `items:icon-prompt`).
- ~~**Food still reads "Potion"**~~ — resolved by spec-cooking-ingredient-categories (Ingredient / Meal / Potion).
- **Failed load leaves restored state** — same `FailLoad` gap as the clock: effects aren't touched by `BeginLoad`, but
  the clock is, so a failed load can make current effects catch up / pay against the restored time.
- **No host-level tests** (from review) — `StatusEffectHost` Capture → Restore round-trip, invalid / unknown entry
  rejection, clear on death and the `IsLoading` skip are covered by a manual play smoke test only; an EditMode test with
  a stub catalog + clock would lock them in.

## From spec-cooking-ingredient-categories (2026-10-26)

- **Short-slot cue lost** — Experiment slots no longer show a count; when the same item fills more slots than the
  player owns, nothing marks which slot is short (only "Not enough ingredients"). Tint the short slot instead.
- **Recipe input without `isIngredient`** — hidden from the cooking grid but still cookable from the Recipes tab;
  `CookingStation` only warns. Consider a validator error (Quest Explorer-style) for such recipes.
- **Stale grid child on same-frame refresh** — `RefreshGrid` uses `Destroy` (end of frame), so a hotkey refresh and a
  double-click in one frame can resolve an old slot (pre-existing with the old `GetChild`). Unparent before destroy.

## From spec-day-night-cycle (2026-10-26)

- **Region scene played alone has no light** — StartingTown's directional light moved to Core; nothing bootstraps
  Core when a region is played on its own. Add an editor play-mode bootstrap (or an editor-only preview light).
- **Editor vs build sky differ** — builds keep Core active (built-in Default-Skybox); the editor often runs with
  StartingTown active (`SkyboxLite`). Pick the intended skybox and set it on Core (or `SetActiveScene(region)`).
- **Reflection cubemap not re-rendered** — night only scales `reflectionIntensity`; a `DynamicGI.UpdateEnvironment`
  on daylight steps (or a custom night cubemap) would tint reflections properly.
- **No day/night event** — `OnDayNightChanged` (`GameEventSO_Bool`) for NPC schedules / torches when they arrive.

## From spec-npc-routines-day-night (2026-10-27)

- **Activities** — only `NpcActivity.Stand`; forging / eating / sleeping need animations (driver hook) and spot props.
- **Dialogue / trade gating by activity** — read `NpcRoutine.CurrentActivity` (a sleeping trainer can't teach; "come
  back in the morning"). Today NPCs can be talked to anywhere, any time.
- **Doors** — NPCs can't open doors; only the two door-less village houses are used. `DoorInteractable` houses
  (`House`) need NPCs to open / close (and ignore their own lock) on the way.
- **`OnDayNightChanged`** (`GameEventSO_Bool`) still not built — routines poll the hour; torches / audio may want it.
- **Snap is visible** — after a sleep skip or a load, NPCs in view teleport. Acceptable for now (Gothic does the same).
- **Hour granularity** — blocks are whole hours; minute precision or per-NPC jitter (not all leaving at 21:00 sharp)
  would look more natural.

## From spec-interaction-wall-occlusion (2026-10-28)

- **Initial-overlap bypass:** a sphere-cast hit with distance 0 skips the occlusion probe, so with the camera pushed against a thin wall an interactable within `scanRadius` (0.5 m) on the far side is still usable. Fix: probe toward `collider.ClosestPoint(origin)` / `bounds.center` for distance-0 hits (spec I/O row currently says "visible").
- **Self-exemption through walls:** a candidate whose own Default collider crosses a wall (e.g. `CookingStation_Fireplace` convex hull poking out of the house wall) counts as visible from outside. Playtest; fix with non-convex / trimmed colliders on such props.
- **Convex prop hulls hide contents:** items placed inside a convex-`MeshCollider` prop (shelf, open crate, barrel) are permanently occluded. Audit StartingTown item placements.
- **Camera vs body line of sight:** occlusion is tested from the OTS camera, so items round a doorframe corner the camera sees past are reachable. Consider a second probe from the player's chest.
- **Interactables never occlude:** closed doors (Interactable layer) don't hide loot behind them (Default-only mask chosen 2026-10-28).
- **PlayMode coverage:** no PlayMode test drives `IsOccluded` with real colliders (wall, trigger wall, self collider).

## From spec-ui-state-hygiene (2026-10-28 review)

- **Inventory grid rebuilt several times per action** — `OnPlayerInventoryChanged` fires per mutation, so an equip from the
  open grid rebuilds it 3× (AddItem, RemoveItem, `OnEquipmentChanged`) and a hotkey consume 2× (channel + `OnActionBarUsed`);
  each rebuild destroys / re-instantiates every slot. Coalesce (dirty flag consumed once per frame) or pool slot rows.
- **Listener exception mid-transfer** — `GameEventSO.Raise` has no try/catch and now runs between the two halves of
  `ContainerUI.PutItem` / `NPCTradeUI.SellItem` / `EquipmentSystem.Equip`; a throwing listener (only on misconfigured
  prefabs today) would skip the second half (item lost / duplicated). Isolate listener invokes in `Raise` or raise once
  after the whole operation.
- **Cooking refund vs action-bar binding** — `CookingUI.TryCraft` consumes per ingredient; each consume now re-validates
  the bar, so a failed craft that refunds an action-bar-bound last unit leaves that bar slot cleared. Rare (`HasIngredients`
  is checked first). `CookingUI.NotifyInventoryChanged`'s `REFRESH_ONLY` raise is now partly redundant with the channel.
- **Tab gate trusts the raw cursor state** — `UIScreenManager.OpenTab` ignores I/J/K/P whenever no tab is open and the
  cursor is unlocked; an unlock not owned by a screen (Editor Esc / focus loss, `CameraController` disabled before its
  `Lock()`) would block tabs. Same assumption as `PlayerStateManager.IsBusy` / `_wasGameplayLastFrame`; playtest, and
  switch to an explicit "world screen open" counter if it bites.

## From spec-bow-ranged-weapon (2026-10-29 review)

- Bow launch origin can sit inside a wall when the player hugs it; a sweep starting inside a non-convex MeshCollider / terrain reports nothing → the arrow passes through. Fall back to a chest/camera point when line of sight to the bow is blocked.
- Stuck arrows aren't parented to what they hit — an arrow in a door / moving object floats when it moves.
- In-flight projectiles live in the active scene (Core) and survive a quickload / region change (lifetime ≤ 5 s).

## 2026-10-29 — from spec-player-draw-sheathe-animations review

- **Load (alive) mid-draw leaves the Attack layer in `Draw_State`.** `PlayerSaveAdapter` forces the sheathed stance but
  only the death path rebinds the Animator, so the leftover draw clip finishes (cosmetic), and an R pressed within
  ~0.4 s can latch `DrawWeapon` (AnyState → `Draw_State` has no self-transition) and be completed early by the leftover
  `WeaponSwap` event. Fix idea: play the Attack layer's locomotion state on load (bridge method), or rebind.

## From spec-bow-aim-draw-fire (2026-10-29 review)

- **Release + re-press within one animator update loses the nock** — `StartAim` clears `_arrowNocked`, but the Attack
  layer never leaves `BowAim_State`, so no new enter arrives; shots wait for the `bowNockTimeout` watchdog (2.5 s). Fix:
  track `BowAim_State` enter/exit in the SMB and keep the nock when the layer is still in it.
- **F9 quickload while aiming** — `IsBusy` doesn't cover `SaveSystem.IsLoading` (pre-existing for every action); aim and
  shots stay live during the async reload until `Restore` sheathes. Add `IsLoading` to `IsBusy` or stop the aim on
  `OnLoadStarted`.
- **Lock-on + aim** — the lock-on branch keeps facing the target (no `aimBodyYawOffset`) and `TrackLockedTarget` ignores
  the mouse, so aim sensitivity / pose correction have no effect while locked on. Decide: block lock-on while aiming, or
  apply the offset there.
- **No shot buffering** — a click during `Draw arrow` / `Fire arrow` is dropped (by design for now); consider buffering one
  shot until the nock if play tests feel unresponsive.

## From spec-bow-aim-spine-correction (2026-10-29 review)

- **Calibration drift** — `BowAimCorrection._arrowLineLocal` / `_arrowOriginLocal` are sampled from `Aim Overdraw` on the
  current player rig; a body swap or re-imported / retimed bow clip leaves stale values with no warning. Add an editor
  calibrate button that stores the source clip + avatar and a validator that flags a mismatch.
- **Lock-on + aim** (see the bow-aim entry above) — the correction still aims the chest at the crosshair while locked on,
  but the body keeps facing the target without the stance yaw, so large yaw deltas may hit the clamp.

## From spec-bow-left-hand-socket (2026-10-29)

- **Arrow spawn inside close walls** — `PlayerCombat.GetLaunchOrigin` = `ActiveWeaponGO`, now the left-hand bow grip (~0.85 m ahead of the draw hand). Against a wall the spawn point can already be inside the collider, so the arrow's first `SphereCast` misses it. Consider sweeping from the chest/right hand to the bow on fire, or a backed-off origin.

## From spec-smithing-skill-and-anvil (2026-10-29 review)

- ~~**Reward lost on full inventory**~~ — closed 2026-12-22: the inventory has no size limit. Was: `PlayerRewards` ignores a failed `AddItem` while the one-shot `DialogueFact` is still set, so a full inventory at "What should I forge first?" loses `Item_Recipe_ShortIronSword` for good (pre-existing for every item reward; the trout recipe has the same risk).
- **Sole recipe source can be sold / dropped** — recipe items are sellable and droppable; selling the smithing recipe unread is recoverable only by buying it back from Edric. Consider quest-item flags (unsellable) or a re-ask fallback.
- **Old saves keep the old NPC stock** — `SaveableObject` restores Edric's saved inventory, so a save made before this change has no ingots / sword.
- **Finite shop stock** — no restock: 10 ingots = 5 forged swords. Needs a restock system before smithing scales.
- **No feedback on a failed Forge** — `CookSelectedRecipe` refunds silently when the output can't be added (full inventory); the Recipes tab has no result text.
- **Smithing screen wording** — recipe detail still says "Ingredients"; the tab bar shows a lone "Recipes" tab; forged / standard swords share the placeholder `sword.png` icon and the recipe item reuses the trout-recipe icon.
- **Prompt doesn't show the skill gate** — the anvil prompt reads "Forge" even without Smithing (refused on interact with a toast).

## From spec-world-screens-over-hud (2026-10-29) — world-screen UX / readability suggestions

Trade, container and crafting screens (and the shared `ItemDetailPanel`):

- **No backdrop** — panels are `#1A1A1A` at 85 % alpha with no full-screen dim, so a bright day scene bleeds through
  the panels and the gaps between them. Add a full-screen dim (black ~55–65 %) behind each world screen; consider panel
  alpha ~92 %.
- **Default Unity buttons** — Buy / Sell / Take / Put / Cook / Craft and the Experiment / Recipes tabs use the white
  `Background` sprite with black 30 pt text: off-style against the dark Gothic panels and `UI_SlotWell`. Make a dark /
  brass 9-slice button (`ui:create`) with light text and clear hover / pressed / disabled states; ~~Buy should look
  disabled when unaffordable~~ (done 2026-12-17, `spec-unavailable-button-look.md`).
- **Active crafting tab not obvious** — reuse the brass active tint from the inventory filter tabs.
- **Small / italic secondary text** — category line 16 pt `#A0A0A0` (borderline contrast) and italic descriptions
  16–17 pt grey; aim for ≥ 18 pt and less italic body text at 1080p.
- **Colour coding** — keep gold price `#E6C25C` and green / red stat polarity; apply green / red have / missing to the
  recipe "Requires 2/2" ingredient lines (currently plain grey) and tint the header gold amounts with the price gold.
- ~~**Inventory tab** — the HUD `StatusEffectBar` overlaps the inventory `GoldFooter`~~ Resolved 2026-12-12
  (spec-hud-slate-and-bone): the status icons sit in `Vitals`, docked under the paper doll while the tab is open.
- **HUD hidden under attack** (review) — world screens don't pause, so HP loss while looting / crafting is invisible
  until death. Consider closing the world screen (or re-showing the HUD) when the player takes damage.
- **Action-bar hotkeys live behind world screens** (pre-existing) — `ActionBarSystem` hotkeys 1–6 aren't gated on
  open screens, and the bar is now hidden while trading / looting; and the hidden action bar no longer accepts drops
  from the trade / container grids. Gate hotkeys while the cursor is unlocked.

## Stance follow-ups (from spec-ai-stance-stagger-knockdown, 2026-10-30)

- ~~**Player stance**~~ — done in `spec-player-stance-stagger-knockdown` (2026-10-30).
- **Armor stance** — heavy armor raises max stance (`ArmorSO` weight / stance bonus), maybe with a stamina-regen cost.
- **Two-handed archetype** — high stance damage, `canKnockDown` on; needs grip / clips.
- **Ragdoll knockdown** — physics ragdoll + get-up blend in its own spec (today: animation-based fall).
- **Knocked-down payoff** — a skill for bonus damage / a riposte on a knocked-down target.
- **Weapon-specific stagger clips** — `stagger 1/2` (unarmed) play for every weapon; sword / axe variants via overrides.
- **Monster stagger clips** — monsters fall back to `GetHit` + a timed lock.
- **Stance test bandits** — `NPC_Bandit` HP is 1000 (asked for testing; was 50) and `StartingTown/Bandit` has 3
  `bandit (stance test N)` copies, each with its own `Data/NPCs/Bandit/StanceTest/NPC_Bandit_StanceTestN` (HP 1000) +
  `KilledFact_bandit_stanceTestN`. After tuning: restore HP 50, delete the copies and the `StanceTest/` folder.
- **Stance state tests** — `StanceMath` and the shared `StanceMeter` (timers / regen / refill) are unit-tested; the
  brain's hold / restore / deferred-event paths and `PlayerStance` side effects are manual play checks only.
- **Weapon stance 0** — `WeaponSO.stanceDamage = 0` means "use archetype", so a weapon can't be authored with zero stance
  damage on an archetype that has some (use a flag like `KnockDownOverride` if ever needed).
- [Resolved in `c91fb90`: `PlayerAnimationDriver.Bridge` resolves lazily] **Pre-existing NRE at play start** — `PlayerAnimationDriver.SetInCombat` (line 74) via `EquipmentVisuals.OnEnable` →
  `PlayerCombat.HandleVisualsRefreshed`, seen while testing stance (path not touched by it).

## Player stance follow-ups (from spec-player-stance-stagger-knockdown, 2026-10-30)

- **Stance UI** — kept hidden on purpose (feel over numbers); revisit if playtests show players can't read it.
- **Guard break** — a regular block only takes `blockStanceMultiplier` of stance and never knocks down; a dedicated
  guard-break reaction (block broken at 0 stance) is a separate design.
- **NPC weapon visuals** — `NPCEntity._weapon` is data only (stance + knockdown flag). Visual, hitbox, damage and
  weapon-specific clips come with real NPC equipment.
- **Airborne stagger / knockdown** — a reaction while airborne zeroes horizontal movement at once (straight drop) and
  plays the clip mid-fall; consider ignoring stance while `IsAirborne` or delaying the reaction until landing.
- **Forced NPC line while down** — a witness's forced dialogue (`DialogueSystem` forced line) can open over a knockdown
  (cosmetic: the reaction still ends underneath). Witness brains could wait for `!IsIncapacitated`.
- **Inventory already open when staggered** — `UIScreenManager.OpenTab` refuses while incapacitated, but a tab opened
  before the hit still allows equip changes (controller swap cuts the reaction clip).
- **I-frames / downed protection** — health damage still lands while the player is knocked down (asked "yes for now").

## From spec-two-handed-weapons-flamberge (2026-10-30 review)

- **Combo state not reset on weapon swap** — `PlayerCombat.HandleVisualsRefreshed` keeps `_comboStep` / `_comboWindowOpen`; equipping a weapon with fewer combo steps mid-chain (e.g. unarmed step 3 → 2H max 2) lets `IsMaxCombo` (`==`) miss and fire `Attack_3` from CombatIdle. Pre-existing; reset the combo there and use `>=`.
- **`_currentWeaponSO` cache can be null while a weapon is equipped** (after disable/enable, or if the startup visuals refresh precedes `OnEnable`): melee then uses ×1 stamina, unarmed combo steps, and no weapon stance. Pre-existing; resolve from `EquipmentSystem.GetEquipped(Weapon)` like `EquippedBow`.
- **Stamina spent before the Animator accepts the attack trigger** — a press late in a combo window (or during blend-out after a low-stamina reset) can spend stamina with no swing. Pre-existing for all weapons; consider consuming on attack-state enter.
- **No editor tool to bake two-part draw/sheathe clips** — `2hand draw.anim` / `2hand sheath.anim` were baked once from `execute_code` (recipe in `Combat/CLAUDE.md`). Add an `Editor/` baker if more two-part clips arrive.
- **2H knockdown / getting-up / hit / death use the base clips** while holding the 1.3 m blade (clipping). Find 2H variants or accept.

## From spec-weapon-pose-tuner (2026-10-30 review)

- **Hitbox Tuner leaves Humanoid rigs posed** — `AnimationMode.StopAnimationMode` does not revert bones sampled from a Humanoid clip (verified on the Player). `HitboxTunerWindow` has no rest-pose snapshot, so tuning a humanoid NPC leaves it posed (and a save would bake it). Port the snapshot / restore + save hooks from `WeaponPoseTunerWindow`.
- **Weapon Pose Tuner discards unsaved gizmo edits** on mode / weapon / target change without a prompt.

## From spec-two-hand-grip-constraint (2026-10-30 review)

- **`2hand sheath.anim` wrist flip at the merge seam** — the right hand rotates up to ~174°/frame around frames 21–25 (just before the WeaponSwap at 0.78 s), so the rigid weapon spins for ~2 frames before going to the back. Re-bake with a longer gap / proper rotation blend at the seam, or move WeaponSwap a few frames earlier.
- **NPC two-handers** would get no grip constraint (Player-only component) — only relevant if NPCs ever wield `twoHandedGrip` archetypes through `EquipmentVisuals`.

## From spec-two-handed-full-body-attacks (2026-10-30 review)

- **`IsMaxCombo` still reads the `_currentWeaponSO` cache** (startup race already listed above) — the attack step now
  reads `EquipmentSystem`, combo steps / stamina / stance don't yet.


## From spec-full-body-attacks-root-motion (2026-11-03 review)

- **Recovery-tail lock** — every attack now has no move input until its exit transition (0.81–0.90 normalized; the 1H
  overhead clip is 3.17 s), and steering ends at `HitboxEnable`. Instant cancels (block / dodge / jump) are the only way
  out. Playtest; if it feels sticky, add a recovery window (move / steer again after `HitboxDisable`, or a cancel-into-move
  clip event).
- **Watchdog roots the player** — a trigger the Animator never takes now keeps `CanMove()` false for the full
  `attackStallTimeout` (1.5 s) for every weapon, not only 2H (pre-existing watchdog, wider impact now).
- [Resolved for hit-stop in spec-hit-stop-camera-impulse: steps scale by `HitStopBody.TimeFactor`; an attack-speed stat would still need normalized time] **Attack step is time-based** — `AttackStep` runs on seconds since the state entered, not clip time: an Animator speed
  change (future attack-speed stat, hit-stop) would desync the lunge from the swing. Switch to normalized time if speeds vary.
- [Resolved in `c91fb90`: `PlayerAnimationDriver.Bridge` resolves lazily] **PlayerAnimationDriver NRE at startup** — `EquipmentVisuals.OnEnable → PlayerCombat.HandleVisualsRefreshed →
  PlayerStateManager.SetInCombat → PlayerAnimationDriver.SetInCombat` runs before the driver's `Awake` cached the bridge
  (seen on entering Play mode; code unchanged since a8a6bc5). Guard `_humanoidBridge` or resolve it lazily.

## From spec-meshy-2h-motion-prompts (2026-11-03 playtest)

- **Meshy text-to-motion for 2H attacks — retry later** — rejected because Meshy animates without a weapon: the
  left → right hand line read by `TwoHandGripConstraint` swings behind the body (attack 1 cut through the player) and the
  hands cross in the chop. Verdict, hand-order rule, mirror check and logged clips: `Combat/MESHY_PROMPTS.md`; the v1
  clips are kept untracked in `two handed/meshy test/`. Retry when Meshy can take a prop or a reference clip.
- **Blender bridge: sword path + two-hand IK bake** — repair weaponless clips (Meshy or other) in Blender via the
  Unity MCP `blender_bridge` (`run_python`, `screenshot`, `import_model`): attach a sword object to the rig, keyframe its
  path (guard → wind-up → cut → recovery), constrain both hands to the handle with IK, bake, re-import as Humanoid.
  Gives the grip constraint a consistent hand line. Needs the BlenderMCP addon installed first; validate on one attack
  with the Player-rig blade-tip sampling (PlayableGraph, `MESHY_PROMPTS.md`) before planning a full set. Own spec.
  - **Update 2026-11-03 (spec-blender-2h-attack1-horizontal-slash):** the Blender pipeline works through the Claude Code
    Blender MCP (`mcp__blender__*`; the Unity `blender_bridge` is not set up). Validated on a Mixamo clip, not a Meshy one:
    left-hand IK only, driven by Unity-measured blade pitch → `2hand attack refined.fbx` (Attack_1). Recipe:
    `Combat/CLAUDE.md` → Blender edit recipe. The full sword-path rebuild for weaponless clips stays open.

## From spec-blender-2h-attack1-horizontal-slash (2026-11-03)

- **2H attack 1 recovery tail** — after the hit (0.58 → 1.0, ~0.77 s) the follow-through swings behind the right side and
  back; trimming or speeding it would make the attack feel lighter. Changes the clip length → re-tune events / `attackSteps`.
- **2H attack 1 strike entry** — the refined clip drops the blade from overhead to horizontal in ~40 ms (tip ~39 m/s vs 24
  m/s originally). Accepted in playtest; if it reads as a jerk, start the tilt during the overhead wind-up (before 0.38).
- ~~**2H attack 2 (finisher) blade check**~~ — **done 2026-11-03** (spec-blender-2h-attack2-diagonal-finisher): the
  swing was a flat descending sweep; `2hand attack 2 refined.fbx` raises the blade and tilts the cut to a 42° diagonal.
- **`WeaponHitbox` sub-steps ignore rotation** (review finding) — `WeaponHitbox.cs` ~107 sizes the sweep sub-steps from
  the hitbox centre's travel only; a fast rotation about the grip (refined 2H attack 1 entry, tip ~39 m/s) moves the tip far
  while the centre barely moves, so a small hurtbox could be skipped at low frame rates. Pre-existing; hits were fine in playtest.
- ~~**Commit the Blender edit script as a tool**~~ — **done 2026-11-03**: `Tools/Blender/twohand_blade_line.py` + `configs/2hand_attack_1.json`

## From spec-blender-2h-attack2-diagonal-finisher (2026-11-03)

- **2H finisher backswing as fast as the strike** — in `2hand attack 2` the backswing (0.08–0.26) peaks at 20 m/s tip speed,
  the strike at 21 m/s (refined: 23), so the finisher doesn't read as heavy. Timing, not the blade line: slow the backswing
  / hold the raise (body + both arms) — changes event times and maybe the clip length → re-tune `attackSteps`.
- **2H finisher impact height** — when the blade points forward (0.55) the hands are at 0.88 m, so the tip crosses the
  centre at ~0.7 m (thigh). Raising it needs the hands kept higher through the cut (right arm / spine edit, out of the
  left-arm-only recipe).
- **Commit the full Unity blade check** (review finding) — the README snippet only gives pitch / hand distance; the
  acceptance numbers (yaw, tip, speed vs original, blade clearances, body-bone drift) came from an extended `execute_code`
  run that isn't in the repo. Add it to `Tools/Blender/` (or an editor menu) so the check can be repeated.

## 2026-11-03 — from spec-hostile-npc-lockon-and-prompt review

- Humanoid NPCs' `EntityStance._animationDriver` is null: the base `Entity_base` reference points at the base animation driver that `NPC_base Variant` removes (fileID 3299999205233303053). `EntityStance.Awake` falls back to `GetComponent`; verify stagger / knockdown animations on humanoids and wire it to `HumanoidAIAnimationDriver` explicitly if needed.

## 2026-11-03 — from spec-music-system-exploration-track review

- **Music starts with Core, not with the first region** — the 3 s fade can partly happen during the boot loading overlay. Start (or restart) the fade on the first `OnLoadFinished` if it's noticeable.
- **Linear volume slider** — `AudioSource.volume` is amplitude, so most audible change sits near 0. Use a perceptual curve (or dB via an `AudioMixer`) when SFX / master volume arrive.
- **Options slider has navigation None** — like the rest of the Game Menu, there's no keyboard / gamepad navigation. Revisit with controller support.
- **Core.unity UICanvas override values re-serialized** — saving Core rewrote ~15 existing RectTransform override values on layout-driven Player UI children (0 → computed). No runtime effect (layout groups drive them), but those stale overrides could be cleaned up.

## 2026-11-03 — from spec-sfx-system-combat-footsteps review

- **Arrows reuse melee cues** — `PlayerCombat.ResolveHit` plays `hitFlesh` / `block` / `perfectBlock` (sword sounds) for arrow hits too, and arrows hitting terrain or walls make no sound. Add arrow impact cues (bow `WeaponSO` or projectile data).
- **Monsters share humanoid combat cues** — the spider's bite plays the sword-on-flesh cue, and blocking it plays a steel clang. Add a per-entity `CombatAudioSO` override (e.g. on `EntitySO`).
- ~~**Cooldown is per cue, not per emitter** — two hits on the same cue within its cooldown (50 ms) drop the second one in group fights. Key the cooldown by cue + emitter if it's noticeable.~~ Done 2026-12-19 (spec-npc-swing-whooshes): cooldown per (cue, emitter) when the request names one — swings and NPC hurt grunts do.
- **No voice priority** — once the pool is full, the earliest-started voice is stolen, whatever its importance (a perfect block could be cut by a footstep). Add a priority field to `SoundCueSO` if it's audible.
- **SFX tails keep playing over pause** — nothing pauses the SFX pool when the Game Menu or death screen sets `timeScale = 0`. Consider `AudioListener.pause` (music already ignores it).
- **Sneak footsteps** — sneaking (1.5 m/s) plays normal walk steps. Consider a quieter sneak cue or volume scale (pure audio; stealth doesn't model sound).
- ~~**AI swing whooshes** — enemies have no swing sound. Needs a per-attack cue that avoids sword whooshes on creatures.~~ Done 2026-12-19 (spec-npc-swing-whooshes): humanoid NPCs whoosh (`_swingSounds`), monsters stay silent.
- **Block sounds by blocking surface** (design agreed with Valentin) — `Block` / `PerfectBlock` cues assume steel on steel, but blocks can be made with bare arms today and with shields later (wood / metal). Plan: an `ImpactSurfaceSO` (Metal, Wood, Body, …) holding its own `block` / `perfectBlock` cues. `WeaponArchetypeSO.blockSurface` (sword / axe / two-handed → Metal), a future `ShieldSO` → Wood or Metal, unarmed → Body via `CombatAudioSO`. Move the block sound to the defender (`PlayerCombat.TryReceiveHit` knows what blocked) instead of `EntityMeleeAttacker.HandleHit`. No attacker × defender matrix — the blocking surface sets the sound. Generate wood (thunk / crack) and body (forearm thud / deflect) sets. Do it as its own quick-dev spec. Until then the Block / PerfectBlock cues have no clips (silent).
- **Unarmed swing is a stopgap** — `Cue_UnarmedSwing` reuses the 4 `SwingLight` clips at pitch 1.3–1.5 and volume 0.5. The ElevenLabs "punch swing" prompt gave impact sounds. Retry with "very short quick air whoosh of an arm swinging, light cloth sleeve flutter, no impact, no hit, no voice" (0.3–0.4 s, prompt influence ~0.7–0.8).

## 2026-11-04 — Area 1 vertical slice (split from spec-encampment-camp-and-cast)

Each ships as its own quick-dev spec, on top of the camp layout and cast:

- **Arrival sequence** — split 2026-11-12. Part 1 (gate spawn, escort to the stage, Warden speech, beating, Tam gating,
  dev skip) is `spec-area-1-arrival-escort-beating`; part 2 (escort to the hut, Hobb's briefing) is
  `spec-area-1-arrival-hut-briefing` (done 2026-11-13). Still open: the "stripped" beat, redesigned 2026-11-16 as player origins (`docs/World/player-origins.md`).
- ~~**Warden's errand tour**~~ — shipped as `spec-area-1-wardens-errand` (2026-11-15): four named managers, quest-item
  notices, work-site choice. Tools issued as Company property are still open (with the work shifts).
- **First work site** — Stone Quarry recommended (hidden find, first contact with the ruins mystery).
- **Racket guard encounter** — exit-tax interception, pay / refuse / attack-on-sight branches.

## From spec-encampment-camp-and-cast (2026-11-04)

- **River and docks** — the terrain has no river, though Area 1 relies on it (docks, illegal fishing, the hunter's fire across
  the water, Harl's trout line). Needs terrain work and a water shader.
- **Camp boundary** — only the gate and short fence runs block anything; open slopes let the player walk round both the inner
  fence and the civilization gate. Close it with a real outer fence, or terrain, once the area's shape is settled.
- **Outcrop shack** — the `SM_AssembledPlanksA_a1*` / `SM_wallDoor2m_a1_1` planks at the cliff foot (−1, −44) were left in
  place: purpose unknown, sits at y −1. Decide whether it stays.
- **Find Herbalist can't finish** (pre-existing, Quest Explorer V3 / V7) — `WorldFact_herbalist_forest_camp_found` has no setter
  and the quest has no completed part. It starts and logs only.
- **Tam is present before the beating** — `docs/World/NPCs/npc-002` gates him behind event-001; the arrival spec adds that.
- **Company flags are stand-ins** — `SKL_Flag_03` scaled 1.5×, with no Company emblem.
- **Terrain tree prefabs missing** — "Tree prefab at index 0–2 is missing" logged on load (pre-existing).
- **Colliders on `PF_PrimitiveHouse01`** — negative-scale BoxCollider warnings each play session (pre-existing, pack prefab).
- ~~**`TheftPursuitRegistryTests` fail on a second run in one Unity session**~~ — fixed by 4d961e85. Was: the static `_claimed` set only resets on play-mode enter and the tests reuse fixed ids, so re-running EditMode tests without a domain reload fails 3 tests. Add a test-only reset or per-run unique ids.
- **Enemies stay engaged at the shore** (spec-water-and-swimming) — `EntityBrain.HandleEngage` keeps a hostile Engaging when a swimmer is unreachable, so water is a free escape. Add an unreachable timer, then search or disengage.
- **Water ripple precision** (spec-water-and-swimming) — `Game/Water` feeds unwrapped `_Time.y` into the hash; noise may coarsen after about two hours. Wrap the offset or use a precision-safe hash.
- **Water shader lighting** (spec-water-and-swimming) — no main-light shadows on the sun glint (shows under cliffs and trees), and see-through water is fogged twice. Cosmetic.

## From spec-area-1-zone-planner (2026-11-04)

- **Area 1 blockout** — split from the zone planner: build every feature in the approved `docs/World/Areas/area-001/layout.json`
  and its `notes`: terrain, river, lake, roads, fences, forest, the arrival gate and removal of the Civilization gate, work sites,
  both ruins, hollow, cave and the stone fort; move the spiders and bandits; then rebake the NavMesh and check sightlines and walk times. Whole-terrain sculpting is pre-approved by Valentin (2026-11-04).
- **Magenta tree in `StartingTown`** (resolved, see the blockout-terrain entries below) — a large tree renders magenta in the Scene view. A scan of scene renderer materials found nothing
  broken, and all 3 terrain tree prototypes report no prefab. Cause not confirmed; check them before the blockout scatters forest.

## From spec-area-1-blockout-terrain (2026-11-04)

- **Area 1 blockout: sites and structures** — split from the blockout at Valentin's request; depends on `spec-area-1-blockout-terrain` and `spec-area-1-blockout-camp-edge`.
  Add a blockout root under `Area1_Blockout` per site: docks, hunter's fire with a working night light, quarry with the hidden sealed crack, Ruins 2, ruins on the ridge's south lip (towers 14–18 m, so they clear the 5 m palisade from the tents), wood camp, hunting grounds, tutorial cave (rock mound over a graybox chamber) and a stone fort: curtain wall on the outcrop rim plus a tower on a free corner, no gameplay objects moved.
  Approved 2026-11-04: Fight Club Hollow moves to about (32, 30), on flat ground with the crater rim as its back wall and a rock-mesh fold against the north edge of the Mafia tents. `Area1TerrainBuilder` gets cliffs on the quarry's south and east sides, a cliff ring around Ruins 2, and a narrow open-air cleft between them at about (255, −125), closed by a planks-and-rubble blocker quest-002 can remove. After the re-run, recheck the waterfall and rebake.
  Move the bandits off the arrival road and the spiders into or beside the cave. Verify: hollow hidden from the fort, hunter's fire visible at night from the docks and tents, ruins visible from the tents, Ruins 2 unreachable with the blocker in place and reachable without it, NavMesh walk times between all sites against the first spec's numbers, enemies on the NavMesh and off the roads, eye-level screenshots against the artworks.
  **Split 2026-11-05:** `spec-area-1-blockout-quarry-terrain` takes the quarry cliffs, Ruins 2 ring, cleft, blocker and the tree clearings at the cave and hunting camp. Everything else above stays here for the next spec, with these decisions from Valentin:
  - The ford stays: the bridge is the main crossing, and the wade lanes at x 31–32.4 and x 37.5–39 stay open (NavMesh and a 0.4 m capsule pass; not play-tested).
  - The Company house area will be reworked: the curtain wall merges into the Company cliff and the `House`, with old stone structures merged with recent wood buildings on the hill. No wall or plinth around the `House`, which overhangs the rim at about z −45 (floor y 10, ground y 3). Leave a gate gap at the ramp top (x 13–23, z −28..−34), and treat the `SM_Ruin_*` pieces there as wall.
  - The hollow keeps the bench, stone, fir and log at about (31, 30). Its floor is about 10 × 8 m once the fold stands. Update `hollow` in `layout.json` to (32, 30).
  - Planned defaults: tower on the north-west corner at about (1, −31); ruins towers around x 118–140, where the sight corridor crosses the lip; cave built on the ground with no terrain holes; bandit patrol moves to about (−110, 30); check the fire from (11, 35) and the docks, because deeper tents can't see it.
  - Findings: the `CampDock` deck isn't connected to the NavMesh (paths stop in the shallows at about (4.7, 66.4)). The barricade snag probably comes from box colliders wider than the meshes the bake sees; fix with a Not Walkable volume without moving them. `SM_Floor_A_01 (8)` and `SM_bigRockA_a1 (18)` sit at scene root, not under `CampBridge`. The bridge has no rails, and the docks no boat or mooring. Check the spiders' `_waypoints` before moving them.
- **`Tree prefab at index N is missing` on every terrain build** — `StartingTownTerrain_Source.asset` still lists the old tree prototypes, and loading it logs three errors. The live terrain's prototypes are intact. Clear the source asset's `treePrototypes`.
- **Hand-built bridge and barricades need a recheck** (resolved in spec-area-1-blockout-camp-sites) — `Area1_Blockout/CampBridge`, `CampDock`, `CompanyCliff` and the root `SM_Barricade_*` were added by hand on 2026-11-05. The bridge's beams and `SM_bigRockA_a1 (18)` block wading through the ford, so the bridge is now the crossing. A NavMesh corner at (28.5, 55.4) runs into a barricade's collider. Decide whether the bridge replaces the ford, and rebake after any change.
- **Set `WorldFact_QuarryPassageOpened` from quest-002** -- `SetWorldEvent` still has no callers, so the cleft stays sealed until quest-002 is designed. Tabled pending the ruins lore.
- ~~**The player can jump up any steep slope** -- `PlayerController` has no slope slide and `CanJump` passes on steep ground, so holding jump climbs cliffs. A capsule with the real jump values reached y 153 on the east mountain wall, which walking can't climb. Ruins 2 has an invisible `RuinsRing` for this; the mountain ring and the `PassBlocker` flanks don't. Slide on slopes over the limit, or refuse jumps there.~~ -- resolved by spec-player-steep-slope-slide (2026-12-26): he slides off ground over 45° and can't jump from it; `RuinsRing` stays (whether it is still needed was not checked).
- **`fence-break` isn't checked against the fence** — moved off `outer-fence-3` or within 4 m of a corner, the gap goes missing or moves while `BrokenStretch` stays. The current position is fine.
- **Remove `outcrop-edge` when the fort wall exists** (done in spec-area-1-blockout-camp-sites) — an invisible stopgap in `Area1_Blockout/CampEdge`; the sites spec's curtain wall replaces it.
- **Magenta tree: cause found and fixed** — `SM_MountainTree_*` and `SM_LeafTree_*` had HDRP materials (`InternalErrorShader`). Valentin reimported the packs as URP on 2026-11-04 and they now render. The forest uses beech instead; see the spec.
- **Recorder sample blocks all compilation after a pack reimport** — `Assets/Hivemind/Defaults/Samples/Recorder/3.0.3/Movie Recorder Sample/MovieRecorderExample.cs` needs `com.unity.recorder`, which the project lacks. It is wrapped in `#if false` locally; `Assets/Hivemind` is gitignored, so a fresh pack import brings the error back. Delete the sample, or install the package.
- [Resolved in `c91fb90`: `PlayerAnimationDriver.Bridge` resolves lazily] **`PlayerAnimationDriver.SetInCombat` null reference at startup** — `EquipmentVisuals.OnEnable` → `Refresh` → `PlayerCombat.HandleVisualsRefreshed` reaches `_humanoidBridge` before it is set, once per play session. Seen in the blockout's play test, outside the code it changed.
- **29 camp ferns and trees left the scene before the blockout** — root-level `SM_EagleFern_*`, `SM_EuropeanBeech_*`, `SM_SilverFir_*` instances were already gone from the unsaved editor state and were saved as Valentin chose. They are in `ffdd42e` if wanted back.
- **Forest is all beech** — `SM_SilverFir_*` prefabs exist and would suit the art's dark conifers better. Check they work as terrain trees and add them to `TreePrefabs`.
- **`Application.runInBackground` is off in the Editor** — play mode doesn't tick while Unity is unfocused, so MCP play tests sit at frame 2 unless a test sets it to true first.
- **Reimport side effects to sort out** — untracked `Assets/DemoLevelSettings.lighting`, `Assets/Medieval_VillageSettings.lighting` (and metas) appeared with the URP reimport; they are not part of the blockout commits.

## From spec-area-1-blockout-camp-sites (2026-11-05)

- **[Done 2026-11-05, `spec-area-1-blockout-remote-sites.md`] Area 1 blockout: remote sites** -- split from the camp-side spec at Valentin's request; depends on it. Extend `Area1SitesBuilder` with one root per site: ruins on the ridge's south lip (towers 14–18 m around x 118–140; the sight corridor crosses the lip at about x 127, and the palisade hides everything below about y 38), quarry and Ruins 2 dressing on the existing pads (keep the cleft blocker and `RuinsRing` working), wood camp on its pad, hunting camp, and the tutorial cave (rock mound over a graybox chamber at (85, −45), on the ground, no terrain holes).
  Decided 2026-11-05: **move `hunting-camp` to about (32, 222) in `layout.json`**, because (32, 214) is the steep end of the raised trail (25–42°); stay within about 14 m of it, inside the tree clearing, with no terrain change. **Wire all five bandit waypoints** into `EntityBrain._waypoints` (only 1 and 2 are wired today). Move the `Bandit` root and waypoints to about (−110, 30), snapping each to the ground, which is about 3 m higher there. The spiders have no `_waypoints`, so only the three spiders move into or beside the cave.
  Finish: rebake, walk times between all sites against the first spec's numbers, spiders and bandit on the NavMesh and off roads, eye-level screenshots against the artworks, refresh `terrain-map.png` and republish the planner artifact.

## Deferred from: review of spec-area-1-blockout-remote-sites (2026-11-05)

- **Graybox box tops bake as NavMesh islands.** Confirmed on `Ruins/Tower_West`, the arch `Lintel` and the scaffold decks: each samples as NavMesh, with a partial path from the camp. The player can jump up there, and `EntityBrain` chase calls `SetDestination` with no path-status check, so a chasing agent would likely stall at the nearest edge. Consider Not Walkable volumes when art replaces these roots.
- **`Waterfall_Placeholder` reads grey above the water line.** The `Water` material shows only on the lowest part of the box. It is a placeholder and unchanged by this spec.

## From spec-area-1-blockout-camp-interior (2026-11-05)

- **[Done 2026-11-05, `spec-area-1-company-compound-road.md`] Paint the camp paths.** The terrain tool now paints them. The Company Road's cobbles take the middle of the inner gate, so the art's deepest mud shows only at its sides.
- **[Done 2026-11-05, `spec-area-1-company-compound-road.md`] West bank route to the docks.** Closed by the compound fence and gate.
- **Restrict the dock gate.** `DockGate` stands open. Locking it, or a guard at night, is gameplay for a later spec, along with the guards at the inner gate and warehouse.

## From spec-area-1-dock-guard-post (2026-11-06)

- **Fishing spot** (fishing is legal for now, user, 2026-12-23; was "Illegal fishing spot"). Moved from the docks to the far side of the lake, in the design doc only. The spot, its route and how workers slip out at night still need designing.
- **Guard post gameplay.** Guards, door leaves, the lockup and tally shed interactions, the alarm bell, and a possible back way into the compound.

## From spec-area-1-lakeside-rework (2026-11-06)

- **Guard the terrain capture against pit changes.** Capturing after `fight-pit` or `FightPit.Offset` changes stores the old pit as a hand edit, and the next build cancels the new one. `Assets/_Game/Scenes/CLAUDE.md` warns about it. A pit signature in `terrain-sculpt.bin`, checked by `CaptureSculpt`, would stop it.
- **Update the hosted zone planner.** The hosted planner artifact still holds the old layout with `hollow` and none of the lakeside features. Anything exported from it would fail the builders until it is republished.
- **Floating log at (31, 43.5).** `SM_Outskirts_CuttedWoodTrunk` stands about 1.6 m over the ground since the lakeside was flattened. Its collider catches a player walking the slope below it, and the night path runs close by.
- **Close the shore south of the pit, if wanted.** Hand-placed rocks replaced `lake-fence`, but the shore is still walkable past them at about (68, 14), round to the quarry opening. Valentin will decide later.
- **Detailed fight pit.** Valentin will design it later. Its sides should hide the floor from the tower top, which sees the north half of the floor now that the rock screen is gone.

## From spec-area-1-fort-hill-limits (2026-11-06)

- **Fort interior.** Valentin will design it (the keep and a first dungeon room are done: spec-area-1-fort-keep-interior, 2026-12-23). `House` and the big building stand open in the bailey, and the fort rectangle has no trees.
- **Moving the ramp keeps the old cut.** `Tools/World/Grade Area 1 Fort Ramp` only reshapes ground around the current line, so a moved line leaves the old cut in the sculpt until it's smoothed by hand. Storing the pre-grade heights would let the tool regrade cleanly.
- **Low stub panel.** The `outer-fence-stub` panel near (-1.9, -52.1) clears the cliff beside it by 1.23 m, under the 1.27 m jump. It only joins the ramp and the camp, which the open `RampGate` joins anyway. Raise it when `RampGate` is closed by gameplay.
- **Panels only check height along their length.** `BuildPalisade` sets a panel's top from the ground under it, so a cliff beside a panel isn't counted. That is what leaves the stub panel low.
- **Fort entrances have no gameplay.** Both gates stand open with no guards. Who may use the cart gate, and when, is for a later spec.

## From spec-area-1-hand-edit-capture (2026-11-07)

- **[Done 2026-11-07, `spec-area-1-timberworks.md`] The chamber's terrain holes come back.** The 6 holes near (-4, -46) were removed by hand from the live terrain, but `StartingTownTerrain_Source.asset` still has them and `Build Area 1 Terrain` copies them back without warning. Clear them in the source asset, or stop copying them.
- **[Done 2026-11-07, `spec-area-1-timberworks.md`] Stale `Barricades/NotWalkable_*`.** The volumes still match the old barricade positions, including the deleted `SM_Barricade_Var5 (2)`, until Sites runs. Capture hand edits first, then run Sites and rebake.

## From spec-area-1-timberworks (2026-11-07)

- [Done 2026-11-07, spec-area-1-garrison-quarter] **Garrison quarter (next spec, agreed with Valentin).** The ground between the fort road and the south-west palisade, now flat to about x −40 at z −30 and x −35 at z −40. Barracks for rank-and-file guards with a locked armoury, a shared Company house for lower employees (Debt Manager, a new steward under Voss), an alehouse restricted to guards and artisans at the start, a drill yard with pells, a grain store on stilts, and workers' graves by the bank. Keep space for kennels and a barber-surgeon. Voss stays in the fort, out of reach early on. Workers eat at the canteen. The docks and warehouse hold the early theft targets; the armoury, grain store and fort come later.
- **Traveling merchant's wagon stand.** Waits for the closed pass to have a story answer.
- [Done 2026-11-07, spec-area-1-garrison-quarter] **Palisade panels 012-015 stand below the bank.** The hand flatten cut the ground under the line at about (-40..-46, -34..-27), and their tops (y 6.4-8.6) are now at or under the ground just outside (up to y 7.8). A player on the hill can step over and drop into the camp. It's one-way: from inside it's still a 7 m wall. Raising the panels or moving `outer-fence` onto the bank top fixes it, and `BuildPalisade` only checks height along a panel, as noted above. The same bank's panels 021 and 011 keep only 1.2-1.4 m.
- **Spots left from the removed houses.** The Cook's spot dates from the old canteen house. (The Storekeeper's was settled by spec-area-1-forge-company-store.)
- **Charcoal smoke.** The clamp is a shape only. Smoke that reads from the tents is for the art pass.

## From spec-area-1-garrison-quarter (2026-11-07)

- **Kennels and barber-surgeon.** `reserve-kennels` (−40.5, −27.5) and `reserve-barber` (−32.7, −39.7) are empty plots in the layout. The barber's is only 3.2 × 4 m.
- **Grave mounds on the gullied bank.** The flatten left gullies on the low bank, so some mounds overhang. Smooth that ground when the graves get art.
- **Brew shed.** Offered and left out: a shed and barrel yard behind The Short Measure.

## From spec-area-1-grain-fields (2026-11-08)

- **Farm manager NPC and the field gang.** The reeve, the gang roster, the morning count at the tally post and the walk out through the fields gate need NPCs and routines.
- [Done 2026-11-08, spec-area-1-grain-fields] **Fields gate is hand-added.** Now `fields-gate` in the layout, built by Sites under `RampGate/FieldsGate`; `ramp-rail` is back to full length, and the terrain run painted the new `path-farm`.
- **Barn theft.** The tithe barn is closed with no door to open; the worker path's "secure food reserves" quest opens it.
- **Oxen routines.** The Stoneworks oxen are boxes; the farm's are real but only stand, eat and stroll (spec-ox-livestock). The mill ox walking its ring, oxen hauling to the quarry and wood camp, and breeding are later work.
- **Harvest and crops.** Crops are static rows: no growth, harvest, seasons or pickable produce. Tall wheat could later give stealth cover.
- **Camp hand paint isn't in the source terrain.** Every terrain run repaints the camp ground from `StartingTownTerrain_Source.asset`; this spec restored 5763 hand-painted samples afterwards. Copy the live camp paint into the source asset, or have the tool keep the live alphamap inside the camp.
- **Wattle fences in the bake.** The 0.12 m wattle pieces may be too thin for a bake, so agents could path through them; the gaps are the intended way in.

## From spec-area-1-tent-camp (2026-11-08)

- **Warden and event-001 at the new square.** The Warden still stands at (−3, 12) by the inner gate. The arrival beating, the escort along the lane and the warden's announcements should move to the stage at (1.5, 25).
- **Gang house stash.** Where npc-003 keeps it (floor cache, back door onto the deck, or a separate shed) and how quest-001 gets in are undecided; the gang house is unchanged.
- **Black market operator and stock.** The tent and counter exist; who stands there, opening hours and the trade UI don't.
- **Lakeside use and the field gang's beds.** The lakeside stays open. Where the field gang sleeps is undecided.
- **Tent camp NPCs.** The zones have no residents beyond the tent mate and the beaten worker: card players, Wretches, gang members and guards on the lanes are later work.
- **Company emblem on the flags.** The flags are plain dark red until the emblem is chosen.
- **Warehouse camp ramp's tip is in the NavMesh.** The bake links the low foot of `Warehouse/Ramp_Camp` (x 15.3–18.8, z 34.8) to the ground at its sides, so a path east from the Player's Zone cuts over the corner where the player's controller can't step. The player walks round the foot. A Not Walkable volume on the ramp's sides, or a skirt, would fix the path.
- **Company Road past the player's tent.** `company-road` runs (17, 34.8) → (10, 37) → (8, 33), so its cobble paint passes under the player's tent and campfire. Reroute it round the Player's Zone when the road gets art.

## From spec-restricted-areas-trespass (2026-11-09)

- **Grace across overlapping areas.** Grace is per `RestrictedArea`; a point inside two overlapping areas with shared owners is re-detected through the second area right after a scold. Make grace per owner / per trespasser, or share it across areas containing the point. Also seen during KeepingWatch (spec-trespass-owner-watch-after-scold): a watcher of X ignores a trespass in an overlapping Y it also owns until X's grace ends or the player leaves X.
- **Lock-on vs aggro owners.** `LockOnSystem` only targets hostile factions, so the player can't lock on to an instant-aggression owner attacking them.
- **Humanoid unarmed reach.** NPC `AttackRange` 1.5 m stops the attacker just beyond the unarmed hitbox's reach: in play testing the punches whiffed on a standing player at 1.48 m and landed at 0.9 m. Lower `AttackRange` / `EngageStoppingDistance` or extend the unarmed hitbox (affects every humanoid NPC).
- **Trespass escalation.** `TrespassersSpotted` (runtime) is the hook for repeat-offence escalation, bounty or hostility; nothing reads it yet.

## From spec-npc-routine-patrol-activity (2026-11-09)

- **Monster patrols.** `EntityBrain` no longer has waypoints and `NpcRoutine` is NPC-only, so monsters can only idle / wander. `TestScene.unity` still holds 4 orphaned `_waypoints` prefab overrides (size 3, incl. `CreatureWaypoints`) on instances that used to patrol; give them a patrol source (routine or a monster-side route) or clean the overrides.
- **Routine brain behaviour has no automated tests.** Only the pure helpers (`FindBlock`, `FindAllDayBlock`, `NearestIndex`) are tested; route identity, snap advance, deferred nearest pick and the no-clock path were verified in play mode only.

## From spec-npc-hearing-movement-noise (2026-11-09 review)

- Trespass / theft pursuit uses its own LOS timer (`_pursuitHasLos`) and ignores hearing: an owner who reached full awareness by hearing a trespasser behind a fence may give up the chase after `theftChaseLoseSightTime` without ever seeing them.
- Hearing (like vision) uses flat XZ distance: a player walking on a floor / deck directly above or below an entity is heard through it (radius only halved by the blocked LOS).
- Player noise comes from any position change: knockback, being pushed, or a future moving platform counts as Walk / Run noise. Classify from the controller's intended velocity if that becomes a problem.
- Searching walks to the destination set at `TransitionToSearching`; a target heard mid-search doesn't redirect it (it re-engages once the meter refills).
## Observed during Hidden Stash verification (2026-11-10)

- [Resolved in `c91fb90`: `PlayerAnimationDriver.Bridge` resolves lazily] Player startup raised `NullReferenceException` in `PlayerAnimationDriver.SetInCombat:85`, via `PlayerStateManager.SetInCombat`, `PlayerCombat.HandleVisualsRefreshed`, and `EquipmentVisuals.OnEnable`. These files are unchanged by the quest work. Baseline reproduction was not separately performed; investigate the startup subscription/initialization order before attributing a cause.

## Area 1 arena navigation / rock collider agreement (2026-11-12)

During mafia-zone traversal checks, the direct baked-corner route to the existing arena opening snagged at approximately (45.82, 1.89, 31.5) against an unchanged rim-rock collider. The surface bakes render meshes, so its route can be tighter than the rock collider permits. Walking around via (43,34.8), (52.5,36), then (52.5,34) succeeds. Investigate collider/nav geometry agreement in a separate arena pass; preserve the hand-owned rocks and existing entrance when doing so.


## From spec-unconscious-knockout (2026-11-12 review)

- Loot of an unconscious NPC is free and reads the same `InventorySystem` as shop stock: punch a merchant down, take the stock, repeat. Needs a theft / crime rule (raise `OnTheftCommitted` for loot taken from a living NPC) or a shop-stock exclusion — user chose "free for now".
- [Resolved in `c91fb90`: `OnPlayerKnockedOut` closes the screens and dialogue; the action bar and screen toggles ignore input while incapacitated] Screens are not closed on a player knockout: a loot / trade / container / inventory screen or dialogue left open stays usable while down, and an equip during the knockout reassigns the Animator controller (resets `IsUnconscious` → the get-up clip plays early while input stays locked). (The loot screen of an NPC that gets up now closes — `OnLootSourceLost`, 2026-11-12.) Fix together with a knockout / got-up event channel that the screens listen to (like `_onPlayerDied`).
- Knocked out while swimming: the held knockdown plays at the surface under swim physics; `SetUnconscious` doesn't touch `IsSwimming`.
- A re-enabled NPC (component toggle, respawn tool) mid-knockout without an `NpcRoutine` keeps its agent stopped (brain forced to Idle with `isStopped`).

## From spec-knockout-gold-looting (2026-11-12 review)

- **Robber bends over the player's root, not the body.** The knockdown clip bakes its root motion into the pose, so the lying body can sit up to ~1.5 m from the player root the robber walks to. Play-test; if the pickup misses the body, measure reach to the hips bone (or a `LootAnchor`) instead.
- **Looting reacts only to hits and radius-scan hostiles.** Unknown-source damage (trap, fall) leaves the robber kneeling; an `EndLooting` on any damage would be simpler if it shows up.

## From spec-racket-guard-exit-toll (2026-11-12 review)

- [Resolved 2026-11-13, `spec-npc-dialogue-close-request.md`] **Toll dialogue left open when the encounter aborts mid-talk.** If Harl is hit or spots a hostile while the forced toll topic is open, the gate ends the encounter but the panel stays up. A pay / defer pick still applies (answers go to the last gate that opened the dialogue). A refusal shows the "lumps" line with no brawl. Closing the dialogue from AI needs a new request channel (`OnDialogueCloseRequested`).
- [Resolved 2026-11-13, `spec-npc-dialogue-close-request.md`] **Misleading log on topics without a `dialogueFact`** (pre-existing). `DialogueSystem.NotifyTopicCompleted` logs "WorldStateManager unavailable" for every repeatable topic (`dialogueFact` null), including every forced toll topic. Split the null-fact case from the missing-manager case.
- **Paid choice row is evaluated at render.** If gold drops while the choice node is shown, the row stays enabled and does nothing (`SelectChoice` returns false), with no feedback. Re-render on `OnGoldChanged`, or show a toast.
- **Run-past not covered in Play mode.** In the smoke test Harl reached the player before the scripted teleport out of the zone, so the "walked past → brawl" branch is verified by code only.

## From spec-area-1-arrival-escort-beating (2026-11-13)

- **Escort guards wear no Company armor.** NPCs have no equipment visuals (only the player's `EquipmentVisuals` binds
  `CompanyGruntArmor_Visual`, fitted to the player rig). An NPC outfit component (instantiate a `SkinnedBodyPart`, bind with
  `SkinnedMeshRebinder`, hide the body) would dress the guards, after checking the armor binds to the `NPC_base Variant` rig.
- **No camera direction at the stage.** The player is held but the camera stays wherever it was, so the beating can happen
  behind them. A soft look-at (or a camera nudge toward the stage when the hold starts) would frame it.
- **Dragged body pops.** A player knocked out on the escort is teleported to the watch spot while lying down, in view of the
  camera. A fade (none exists yet) would hide it.
- **Water is a free escape from the escort.** A straying player who swims makes the chasing guard give up (same gap as
  "Enemies stay engaged at the shore"); the stray rules then warn and send a guard again, forever.
- **Humanoid unarmed reach** (see spec-restricted-areas-trespass) — only the Warden got tighter ranges (0.9 / 1.1) for the
  beating; every other humanoid still stops at 1.3 m and can whiff.

## Deferred from: review of spec-area-1-arrival-escort-beating (2026-11-13)

- **Save block isn't airtight at region entry.** `SaveSystem` can autosave in the first frames after a region load, before
  `ArrivalSequence.TryStart` (3-frame settle) calls `BlockSaving`. Harmless today (the fact is unset, so the arrival replays
  on load), but a sequence that changes state in its first frames would need the block earlier (e.g. in `Awake`).
- **Knocking the Warden or Tam out before the stage consumes the event.** Emergent and accepted for now: a downed Warden
  skips the speech and the beating; a downed Tam skips the beating and the closing line.

## Deferred from: review of spec-area-1-arrival-hut-briefing (2026-11-13)

- [Resolved 2026-11-13, `spec-npc-dialogue-close-request.md`] **Region unload during Hobb's briefing leaves the dialogue open.** `ArrivalSequence.OnDisable` → `Release` resumes routines
  and unblocks saving but can't close the Core-owned dialogue; the next load replays the arrival. Same gap as the Warden's
  speech in part 1, but the topic list can stay open indefinitely. Needs a dialogue-close channel the sequence can raise.
- [Resolved 2026-11-13, `spec-npc-dialogue-close-request.md`] **`DialogueSystem.NotifyTopicCompleted` warns "WorldStateManager unavailable" for any topic without a `dialogueFact`**
  (seen on Hobb's briefing; the WSM is there). Misleading log, pre-existing.

## Deferred from: review of spec-npc-dialogue-close-request (2026-11-13)

- ~~**Trade window survives its NPC.**~~ — already fixed when dialogues became staged: `DialogueSystem` closes the trade it opened
  once its trader is gone, fighting or the player is dead (checked by spec-trade-save-reward-fixes, 2026-12-22).
- **Player-opened Talk on an unloading NPC.** Only `TollGate` and `ArrivalSequence` raise close requests; a normal
  conversation open when the region unloads stays up with a destroyed context. `NPCPresence.OnDisable` calling
  `RequestDialogueClose()` would cover every NPC.

## From spec-npc-base-hero-model (2026-11-13 split — goal B, next spec)

- **NPC equipment: armor + weapon, armed / fists combat, loot rule.** Answers already given by Valentin:
  - Guards = Company faction: CompanyGuard_ArrivalLeft / Right, DockGuard, WarehouseGuard, **plus Harl (RacketGuard) and
    the Warden, moved to Faction_Company** (check hostility side effects: Warden beating Tam, toll brawl). All get
    `Armor_CompanyGrunt` + `Weapon_ShortIronSword`; other NPCs nothing.
  - Reuse `EquipmentSystem` + `EquipmentVisuals` on `NPC_base Variant` with the player-only channels
    (`OnEquipmentChanged`, `OnVisualsRefreshed`) left unwired; refresh directly.
  - Fight style: weapon is the general case (every fight / brawl); fists only on explicit request (arrival sequence's
    Warden beating Tam now, arena later). Clip events open "" = all hitboxes → only one of Unarmed / Weapon registered.
  - NPCs play draw / sheathe clips; the visual moves on `WeaponSwap` (add it to `EntityAnimationEventReceiver`).
  - Knocked out / killed: the weapon moves into the NPC inventory (lootable); armor stays equipped (not lootable).
    Wakes with it still there → re-equips; looted → fists.
  - Armed damage = `AttackDamage + weapon.damageBonus`; stance / knockdown from the wielded weapon (fists never KD) —
    replaces the data-only `NPCEntity._weapon`.
  - Known gaps: NPC equipment not saved (save mid-knockout can duplicate the sword); Brann is unpacked (no model swap).

## From spec-npc-base-hero-model (2026-11-13 review)

- **NPC Animator culling `CullUpdateTransforms` (pre-existing, kept by the model swap)** — off-screen NPCs don't pose
  bones, so `UnarmedHitbox` / weapon sweeps and hip-pinned colliders use a frozen pose: off-camera punches (NPC hitting
  the player from behind, the event-001 beating out of view) can whiff. Player and `Entity_base` use AlwaysAnimate.
  Confirmed in play: a knocked-out NPC off screen still read lying-down hips after getting up. Consider AlwaysAnimate
  on `Humanoid_BaseHero` (perf cost: every NPC animates) or only while in combat.
- ~~**Brann is unpacked**~~ — **resolved 2026-11-13:** re-instanced from `NPC_base Variant` (base-hero model, NpcArmament,
  `Hitbox`). No scene NPC uses the `Idle.fbx` dummy any more.

## From spec-npc-equipment (2026-11-13)

- ~~**NPC equipment is not saved.** The loadout is re-granted on every region load; the NPC inventory is saved. A save made
  while a guard lies knocked out (sword moved into his inventory) restores the sword in the inventory **and** a fresh one
  equipped → duplicate. A looted sword comes back on reload. A save-restored corpse may get the same duplicate if the
  corpse restore lands after `NpcArmament.Start`. Fix: save `EquipmentSystem.Equipped` per NPC (`SaveableObject`).~~
  Resolved 2026-11-16 by `spec-npc-equipment-save.md`.
- ~~**Brann** unpacked~~ — resolved: re-instanced from `NPC_base Variant` (no loadout; he's not a guard).
- **Off-screen Animator culling** (`CullUpdateTransforms`, see the spec-npc-base-hero-model review entry) also affects the
  sword sweep of an off-camera guard.
- **Fists last the whole fight:** if the player hits the Warden during the Tam beating, the retaliation keeps fists (the
  request ends only when combat ends).
- **Draw / sheathe play-mode loop not verified by the agent** (editor unfocused → no frames); verified: loadouts, hitbox /
  controller per mode, draw started on combat entry.
- **Revive after death (review):** `EntityHealth` can revive (`IsDead = false`), but nothing calls `NpcArmament.OnWokeUp`
  then — a respawned guard keeps its sword in the inventory and fights with fists. Hook the revive path if respawn ships.
- **Head variants — posed neck checks are not an automated test (spec-npc-head-variants review):** AC2 (no seam through
  idle / walk / attack / dodge, bare and Company armor) is verified by the MCP script `Tools/Blender/verify_head_variants.cs`
  only. Promote it to an EditMode test if head variants multiply.

## From spec-npc-skin-tones (2026-11-14, split at clarify)

- [Resolved 2026-11-14, `spec-npc-faces-second-batch.md`] **Second face batch on the toned skins** (agreed with Valentin): a head-variant spec on top of the skin-tone system.
  Tam (Fair, red hair + stubble, freckles, black eye, eye bags), Brann (Olive, dark brown hair, fuller cheeks, neat short
  beard), Storekeeper (Deep, short black hair greying at the temples, short beard, narrow face), Harl (Weathered,
  dirty-blonde cropped hair, stubble, brow scar), DockGuard (Fair, ash-blonde, clean-shaven, younger angular face).
  Blonde risk: the hair recolour caps luminance at skin level (halo guard), so try relaxing it with edge blending in the
  mockups, with darker blonde as the fallback. Each new head needs its own skin mask written by `make_head_variant.py`
  from its paint layers, so the hair doesn't take the tone.
- **`CompanyGruntArmorBuilder` recreates `M_CompanyGrunt` as URP Lit** (spec-npc-skin-tones review): only when the
  material is missing. It would lose `SG_SkinLit` and the hand mask, so toned guards' hands stay base-hero colour (the
  EditMode test catches it). Create it with `SG_SkinLit`, `T_SkinMask_CompanyGrunt` and its ref luminance instead.
- **`make_skin_masks.py` reads only the first UV mesh of an outfit FBX** (review): an outfit split into several meshes
  (separate gloves) would get a partial mask. Bake every mesh of the import into the same mask.

## From spec-npc-portrait-faces (2026-11-14)

- **Portrait faces for the other 9 NPCs** (Cook, Blacksmith, Brann, Harl, DockGuard, GuardLeft, GuardRight,
  WarehouseGuard, Bandit): same recipe as the pilot (Humanoids/CLAUDE.md → NPC portrait faces). Each needs 2 user-made
  portraits. Branded guards keep their `decal` layer (it is painted on the neck, outside the projection).
- **Portrait warp leaves ears / temples unanchored (review):** pins cover only the back of the skull and crown, so the RBF
  interpolates the ears and temples (oval landmarks 234 / 454 are ray-cast at a grazing angle). Fine on the pilot (max
  reshape 11 mm); add ear-ring pins if a portrait drives a large width change.
- **StartingTown play-mode pass for the portrait pilot** (AC1 of spec-npc-portrait-faces): heads are baked in place and the
  runtime is unchanged, but no in-game capture was taken.
- **Ears and the back of the head stay painted:** the side projection stops in front of the ear. A portrait with
  distinctive ears or a long hairstyle won't carry them.

## From spec-area-1-wardens-errand (2026-11-15)

- **Stripped beat** — redesigned 2026-11-16 as player origins (stat / skill bonus kept, promised belongings taken, denial
  topic; Wretch has none): `docs/World/player-origins.md`. Next spec once its open questions are answered.
- **Manager quests** — Dace (sealed south-face crack, ties to quest-002 / npc-009), Holl (trees falling against the cut),
  Ash (snares taken whole), Pell (tithe barn short every week). Each manager only plants the hook today.
- ~~**Work shifts** — the `DialogueFact_Warden_Errand_Work*` choice is recorded but nothing reads it yet.~~ — resolved by
  spec-wardens-errand-no-work-choice (2026-11-16): no work-site choice by design, every site is open.
- **Portrait faces for the managers** — QuarryOverseer / TimberBoss / FarmReeve (LeadHunter done 2026-12-26) wear the Bandit / GuardRight /
  WarehouseGuard talking heads (lookalikes) until `/characters:portrait-face`.
- **Placeholder notice icon** — the four notices reuse the trout-recipe icon; needs an `items:icon-prompt` icon.
- **Managers have no night routine** — one all-day Stand block; they stand at their site through the night.
- **No inventory tab for quest items** — notices sit in Misc; add a Quest filter tab if quest items multiply.

### Deferred from: review of spec-area-1-wardens-errand (2026-11-15)

- **Quest items are guarded in the UI, not in `InventorySystem`** — `InventoryUI.UseItem` (double-click / Use) would consume
  a usable quest item, `Equip` would take an equippable one out of the inventory (then a `requiredItem` choice reads it as
  missing), and lockpick / ammo `TryConsume` callers ignore the flag. Cooking / smithing now skip quest items and `ItemSO`
  warns on these flag combinations; move the rule into `InventorySystem` if a usable or equippable quest item is ever made.
- **`TeachChoiceOption` inherits `requiredItem`** but teach choices ignore it (drawer hides it); a value set by script is
  silently unused. Hide it or honour it.
- **`requiredItem` = `Item_Gold` can never be held** (the player inventory turns coins into `GoldSystem`); use `goldCost`.
  A validator could flag it.
- **Gold paid before the item is taken** — safe today (`TryConsume` can't fail after `CountOf` in the same frame), but a
  refund on failure would make `SelectChoice` atomic.
- **Quest Explorer V3 on `WorldFact_Arrival_Done`** — the index doesn't list `ArrivalSequenceSO.completedFact` as a setter,
  so `quest_report audit` reports "never set" for WardensErrand's start. Editor-tool fix pending Valentin's go-ahead.
- **Herbalist placeholder text in the quest-log prefabs** — `QuestLogUI.prefab` / `QuestPartPrefab.prefab` still hold the old
  design-time TMP strings (overwritten at runtime).

## From spec-dialogue-give-item-tam-food (2026-11-15)

- **Old dev saves** that completed HiddenStash through `Reported` now show it in progress (completion moved to FedFood / FedMeal).
- **Give window has no keyboard selection** (mouse only); Escape cancels. Add arrow-key / number navigation if controller support comes.
- **Meal ending payoff**: `DialogueFact_HiddenStash_FedMeal` is set but nothing reads it yet (planned opportunity with Tam).

## From spec-bulk-loot-and-trade (2026-11-15)

- **Free items can't be traded** (pre-existing): `GoldSystem.TrySpend(0)` returns false, so a `buyValue` / `sellValue` of 0
  makes Buy / Sell silently do nothing while the button stays enabled. Bulk now shows ×1 for them.
- **Trade pays before the item lands** (pre-existing): `NPCTradeUI.TradeUnits` ignores `AddItem`'s result, so buying a
  `GoldItemSO` whose currency collection is rejected loses item and gold. Check / refund per unit.
- **Context-menu batch is fixed when the menu opens** (by design): toggling Shift while the trade / container menu is
  open doesn't repaint or change its quantity; the detail buttons recompute on click.
- **`EntityHealth` dereferences `_persistentID` before its null check** (pre-existing, found in
  spec-knockout-xp-reward review): `Awake` / `OnEnable` / `TakeDamage` read `_persistentID.Entity` first, so an entity
  without a `PersistentID` throws in `Awake` instead of hitting the intended warning.

## From spec-execute-unconscious-npc (2026-11-16)

- **`EntityHealth.RestoreAsCorpse` comment is wrong** (pre-existing): it says the brain switches to Dead on its next tick, but
  `EnableRagdoll` disables `EntityBrain` first, so `_state` never reaches Dead. Harmless today (knockout / load already did the
  cleanup); the execute death path has the same shape. Fix the comment or drive `TransitionToDead` explicitly.
- **Execute starts only on a fresh F press** — holding F while walking up to a body doesn't start the stomp. Poll
  `Execute.IsPressed()` in `FindTarget` if playtests want hold-to-start.


## From spec-unarmed-idle-posture-fix (2026-11-16)

- ~~**A drawn bow plays the unarmed fist guard**~~ — done 2026-11-25 (spec-bow-idle-compensated-bake): `Bow Idle.anim`
  with an idle-only carry seat.

## From spec-unarmed-high-guard-block (2026-11-16)

- **Strafing turns the upper-body guard sideways** (pre-existing, every UpperBody pose): `UpperBodyMask` takes the hips
  from the strafe clips, whose hips yaw ~72–92°, so the shoulders (and the guard / block) face sideways while strafing.
  Measured identical with the old `Block Idle` and `Unarmed Idle Guard`. Needs a spine counter-twist or a mask change.
- ~~**The unarmed combat idle looks 36° down**~~ — done 2026-11-16: Neck / Head Nod +0.36 / +0.18 baked into
  `Unarmed Idle Guard.anim` (now ~14° down).

## From spec-start-main-menu (2026-11-16)

- **Quit to main menu** from the Esc Game Menu — needs a `Core` teardown first: `SaveSystem` and `WorldStateManager` are
  `DontDestroyOnLoad`, so loading `MainMenu` (Single) would leave them alive with references into the destroyed `Core`.
- **Failed in-game load leaves no region** (pre-existing) — `ReloadRegion` unloads the current region before loading the
  save's, so when an F5/F9 / Load Game region load fails, `FailLoad` "keeps the player's state" in an empty world with the
  save's facts already applied. The start-menu load now falls back to a clean New Game; the in-game path doesn't.
- **Continue session has no new-game snapshot** — Restart on the death screen needs one; it's only offered with no valid
  save, so it can only bite if every save is deleted mid-session (then Restart logs an error and does nothing).

## From spec-player-origins (2026-11-16)

- **New-game snapshot lost if a load pre-empts the startup region** (`SaveSystem.HandleRegionLoaded`): an F9 QuickLoad
  in Core's first frames sets `IsLoading` before the startup `RegionLoaded`, so `_newGameSnapshot` is never built (Restart
  then logs an error). Pre-existing; the picked origin id is now consumed either way.

## From spec-origin-artwork (2026-11-16)

- Origin artwork stays resident for the whole session: `SaveSystem` in Core holds `OriginCatalogSO` → every
  `OriginSO._artwork` sprite (3 × 896×1200 HQ, about 3 MB). Fine at three origins; with a bigger roster, move the
  artwork to a MainMenu-only lookup or an Addressables / soft reference.

## From spec-play-scenarios (2026-11-16)

- **PlayMode tests vs play scenarios:** `EditorSceneManager.playModeStartScene` (set by the `Game/Play Scenario` toolbar) may hijack a PlayMode test run into MainMenu / Core. No PlayMode tests exist yet; when the first is added, clear the start scene around test runs (Test Framework `TestRunnerApi` callbacks) or exempt them in `PlayScenarios.ApplyOnPlay`.
- **Dirty scenes with a forced start scene:** with Arrival / After Arrival, Play loads Core and StartingTown from disk; unconfirmed whether Unity prompts to save modified open scenes first. If edits are lost, add `EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()` on `ExitingEditMode` in `PlayScenarioToolbar`.

## From spec-tam-tired-friendly-tone (2026-11-16)

- **Tam friendship after feeding** (user-deferred, own spec): feeding Tam (`DialogueFact_HiddenStash_FedFood` /
  `_FedMeal`) should make him a friend and change how he speaks to the player afterwards (new friend topic and/or
  friend variants of existing topics, gated on the Fed facts). To design: what changes, and whether a cooked meal
  makes him warmer than bread or an apple.

## From spec-level-up-max-health (2026-11-16)

- **Pre-change saves miss per-level HP:** a save made before this feature at level N loads with `bonusMaxHealth`
  holding only first-meal bonuses, so that character permanently lacks (N-1) × `healthPerLevel` max HP. No
  migration and `SAVE_FORMAT_VERSION` was not bumped. A top-up on load would need the meal and level bonuses tracked
  separately. Only matters if saves exist outside development.

## From spec-player-relationship-tiers (2026-11-16)

- **Friendlies assist against lawful pursuers:** `TryAssistPlayer` joins against *anyone* fighting the player (as specified),
  including a guard brawling the player over a theft / trespass or a neutral the player attacked first. Decide whether the
  player's own crime (who started it, why) should keep friendlies out of the fight.
- **Assist without perception:** the assist scan is pure distance (`friendlyAssistRange` from the friendly), no LOS /
  hearing — a friendly behind a wall joins a fight it can't see. Gate on `EntityPerception` sight or hearing if it reads wrong.
- **Tam friendship after feeding** (entry above): Tam is now relationship-Friendly once fed (`PlayerRelationship.Of`);
  the dialogue / tone side is still open and can read the tier.

## From spec-faction-mutual-defense (2026-11-16)

- **Friendly assist counts a Warning as a fight:** `IsFighting` uses `IsInCombat`, which `TransitionToWarning` also sets, so
  `TryAssistPlayer` can join against an NPC that is only warning the player. The defend scan now requires Engaging /
  Attacking; apply the same filter to the assist if it reads wrong.
- **Join scans have no perception gate:** `TryDefendMember`, like the assist, is pure distance to the opponent (no LOS /
  hearing) — an NPC behind a wall or on another floor joins. Gate both on `EntityPerception` if it reads wrong.
- **No cap on joiners:** defenders chain (each joiner is a fighting member for the next scan) and two flagged factions
  (Company vs Bandits) pull in every member near the fight. Add a max-defenders-per-opponent if fights balloon.
- **One-way hostility in join scans:** `FindPlayerOpponent` / `FindMemberOpponent` use the defender's `IsHostileTo`, so an
  asymmetric hostile list (B lists A, A doesn't list B) makes A ignore B attacking its colleague. Current faction data is
  symmetric.
- **`TransitionToEngaging` has no `isOnNavMesh` guard** (assist, defend and detection paths all reach it); an off-mesh
  NPC logs agent errors when it joins.

## From spec-stat-scaling-balance (2026-11-16 review)

- ~~**NPC-on-NPC kills pay the player XP**~~ **Resolved by spec-kill-xp-credit-assist (2026-11-16).** (pre-existing, amplified) — `PlayerRewards` pays `Entity.XpOnKill` on every `OnEntityKilled`, whoever landed the kill. With level-derived XP (level × 10) and faction mutual defense, guards killing a bandit or wolves hand the player 60–100 XP for free. Record the killer in `EntityHealth.Die` and pay kill XP only for player kills.
- **Pre-rebalance saves keep base stats 5** — `PlayerStats.RestoreBaseStats` restores the saved STR/DEX/END/INT, so an old save sits 5 below the new base (10). Bump the save version or clamp restored base stats to the config base if old saves must keep working.

## From spec-kill-xp-credit-assist review (2026-11-16)

- `EntityHealth.TakeDamage` / `OnEnable` dereference `_persistentID.Entity` without a null guard (the `Awake` check reads `_persistentID.Entity` before testing `_persistentID == null`) — an entity without a `PersistentID` throws instead of logging. Pre-existing.
- Kill-credit tuning ideas, not requested: ~~Friendly credit has no distance / presence limit~~ (*done by spec-faction-7-join-the-company: `friendlyAssistRange`*); assist never expires within a region visit; stance-only hits (stagger / knockdown with no HP loss) give no assist.

## From spec-remove-spider-quest (2026-11-16 review)

- **Harl has no talk topic of his own.** With the spider topics gone, his only memories are `Mem_RacketGuard_TollCanDefer`
  (a choice gate) and `Mem_RacketGuard_TollBeaten` (after losing a fight), so Talk opens an empty topic list until he is
  beaten. Give him a greeting / small-talk topic in his voice (`/NPC:dialogue`).
- **Old saves keep the old Storekeeper stock** (same as the smithing entry above): `SaveableObject` restores the saved
  inventory, so a save made before this change never offers `Item_Recipe_AppleTroutSandwich`, and the spider quest that
  gave it is gone. Dev saves only; no `SAVE_FORMAT_VERSION` bump.

## From spec-npc-equipment-save (2026-11-16 review)
- **Saved NPC loadout is authoritative over content changes:** a saved slot whose itemId no longer resolves comes back
  empty (warning only), and an item added to `NPCEntity.StartingEquipment` after the save never appears. Fall back to the
  authored item per unresolved slot if saves must survive content updates (dev saves only today).
- **`PersistentID` vs `NpcArmament` `Start` order is undefined** (pre-existing): when `NpcArmament.Start` runs before a killed
  NPC is hidden, the save restore's `SetActive(true)` → `EntityHealth.OnEnable` (`IsDead = false`) → `NpcArmament.OnEnable`
  rebuilds an "up" NPC (controller swap) just before `RestoreAsCorpse`. Probably invisible under the ragdoll; a
  `DefaultExecutionOrder` on `PersistentID` would make it deterministic.
- **Re-equip matches the item type, not the dropped instance** (pre-existing in `OnWokeUp`, now also on restore): an NPC
  whose shop stock holds the same `WeaponSO` it wields picks a stock copy up after its own sword was looted.

## From spec-theft-return-or-fight (2026-11-17)

- **Test gaps:** no EditMode coverage for the player-side `StolenGoodsRequest` handlers (`InventorySystem` per-item clamp
  / take loop, `GoldSystem` clamp + `OnGoldChanged`), `StolenGoodsTracker` recording (container session, gold as amount,
  harvest count) or the `DialogueSystem` opening-line branch. Needs reflection or a small refactor into pure helpers.
- **Stolen goods are matched by item type, not by unit:** a thief who ate the stolen bread but owns other bread (or holds
  gold from elsewhere) gives up their own units. Also, putting an item into a stolen container and taking it back in the
  same session counts it as stolen.

## From spec-trespass-repeat-offence-fight review (2026-11-17)

- Trespass warning reset is polled at combat exit (`EntityBrain.EndTrespassFight`): if the owner leaves the fight (knocked out by the player, disengage range) and a colleague who joined via mutual defence later knocks the player out, the area's warnings are not reset. Fix idea: reset from the player-knockout event while an escalation fight is open for the area.
- `RestrictedArea` gizmo turns red on the raw warning count, not the expiry-filtered one (debug only).

## From spec-attack-recovery-cancel (2026-11-17, split at clarify)

- **Unarmed attack foot step (Blender):** the three unarmed clips (`lead jab`, `Hook`, `Uppercut`) are in place while
  `PlayerAttackStep` moves the capsule 0.30 / 0.35 / 0.50 m, so the feet slide. Edit the clips in Blender (existing
  `Tools/Blender/` IK + bake pipeline): during each `AttackStep` window the planted foot slides back in clip space by
  exactly the scripted displacement (stays world-fixed), the lead foot does a push-step and the rear foot drags after.
  Keep timings / events. Look-test the jab first. User chose Blender over new clips (2026-11-17). **Done in spec-unarmed-attack-foot-step.**
- **Recovery cancel follow-ups (spec-attack-recovery-cancel review):** (1) held move input cancels the recovery on the very
  frame the combo window closes — intended (user chose window close), revisit if playtests want a punishable tail (require a
  fresh push past the threshold). (2) No EditMode coverage for `PlayerCombat`'s recovery wiring (move threshold, `AttackCancel`
  clear on enter, blend-out press path) — only the tracker is tested; extract a pure decision helper if it regresses.

## From spec-unarmed-attack-foot-step (2026-11-17)

- **NPCs: same scripted step as the player (future spec, user decision).** NPCs share `Humanoid_Template` and now play the
  stepped unarmed clips in place: the feet step on the spot (rear foot slides back ~30 cm and returns). Give NPC melee the
  player's `AttackStep` displacement (and attack flow) so the clips read as intended. Stopgap if needed: point
  `Humanoid_Base.overrideController`'s three unarmed attacks at `Unarmed/old/`.
- **Entry / combo blend slides:** the 0.26 s CombatIdle → Attack_1 blend goes from the square locomotion `Idle` stance to the
  bladed jab stance (~22 cm rear-foot slide inside the step window), and the 0.42 s combo blends contain most of the Hook /
  Uppercut steps (mixed pose slides 5–20 cm, Hook tail up to ~60 cm while the Uppercut steps). Options: a bladed combat idle
  stance, shorter unarmed blends, or start the steps after the blend (step timing change). Anchoring the clips on the idle
  stance in Blender was tried and fails (Player leg reach / foot yaw).
- **Jab lead foot creep:** ~5 cm at 1.13–1.30 s (lead knee at full extension while the source body pulls back).
- **Upper body shift:** editing the legs moves Unity's centre-of-mass root, so the whole upper body (pose unchanged) shifts
  1.8–3.0 cm in the hit windows; re-check fist hitbox reach if playtests notice it.
- **Review follow-ups (tooling, low):** (1) `configs/unarmed/*.json` duplicate `CombatConfigSO.unarmedAttacks` with no
  cross-check: retuning a step invalidates the clip edit silently (re-run the tool after any step change; a test or an
  editor check could compare them). (2) `Unarmed/old/` clips share clip names / internal ids with the live ones: a future
  name-based lookup (`FindAssets("Hook t:AnimationClip")`, MCP find by name) becomes ambiguous. (3) The Uppercut's
  stored corrections are large (up to ~0.36 m at f6–10, reach-clamped): a re-sample or IK change can make the loop
  diverge from there — reset that range first. (4) The leg-reach clamp also applies to un-edited frames inside a bake
  range (no effect on the shipped clips: every baked frame carries a correction).

## From spec-ai-combat-tactics-foundation (2026-11-17) — combat AI roadmap (split, user decisions)

Built on the `CombatStyleSO` + `EntityCombatTactics` utility layer of that spec; each is its own quick-dev spec, in order:

- ~~**NPC blocking.**~~ Done — spec-ai-npc-blocking (2026-11-17). Original note: `EntityHealth.TryReceiveHit` always returns `NotBlocked`. React to the attacker's wind-up (player
  `PlayerStateManager.IsAttacking` / `IsAttackCommitted`, NPC `EntityMeleeAttacker.IsInSwing`) after a profile reaction
  delay, with a block chance; front-facing check; set `IsBlocking` (`HumanoidAnimationBridge.SetBlocking`, `Block_State`
  already in `Humanoid_Template`). Stance is the guard budget: blocked hits drain stance, guard break → stagger. Profile
  perfect-block chance. Company guards: **competent but beatable** (~30–40 % blocks, rare perfect blocks, clear openings).
- ~~**Potion use + drink animation (player and humanoid NPCs).**~~ Done — spec-potion-drink-animation (2026-11-17). Original note: Use `Art/Characters/Humanoids/Animations/drink potion.fbx`
  (imported by the user, untracked as of 2026-11-17) for the player's potion use **and** NPCs. `PotionItemSO.OnUse` only
  accepts `PlayerHealth` → add an NPC path (`EntityHealth.Heal`). Tactic: back off, then drink below a profile health
  threshold. Give each of the six `Faction_Company` guards (CompanyGuard_ArrivalLeft / Right, DockGuard, WarehouseGuard,
  Harl, Warden) one `Item_Health_Potion`; an undrunk potion stays lootable.
- ~~**Ranged style.**~~ Done — spec-ai-ranged-combat-style (2026-11-17): the bandit (Hunting Bow + Axe, 12 arrows).
- **Ideas noted:** punish the player's whiffed recovery; delayed swings / feints against rhythm parries; skill-scaled weights.

### Review follow-ups (spec-ai-combat-tactics-foundation, 2026-11-17)

- **Passive-target proxy:** tactics skip targets with `DetectionRange <= 0` ("never fights back"). A future brawl target
  that has `DetectionRange 0` but does fight back would get the plain chase. Replace with an explicit flag if that happens.
- **Too-close attackers:** `Decide` checks the attack roll before BackOff, so an entity inside `AttackRange × backOffFraction`
  that rolls an attack closes in further instead of stepping out (spec matrix "Too close" row allows it). Revisit if
  playtests show guards hugging the player.
- **Token cap without CombatConfig:** an entity whose `EntityHealth` has no `CombatConfigSO` is uncapped (one warning).

### From spec-ai-npc-blocking (2026-11-17)

- **Guard vs arrows:** `EntityGuard.ResolveHit` doesn't know the projectile — a raised guard blocks an arrow shot from within
  `guardThreatRange` in its front arc (distant shots always land). Add a projectile flag to `TryReceiveHit` if NPC archers or a
  shield system make it matter.
- **Guard token hold (review):** an NPC in Attacking with a token waits while its guard is up (`HandleAttack` doesn't tick
  tactics, so `attackCommitTimeout` doesn't run). Fine at block 0.4 / 0.25 (failed reads lower the guard); revisit if a
  high-`blockChance` style starves other attackers.

### From spec-ai-ranged-combat-style (2026-11-17)

- **Guard vs arrows (still open):** `EntityGuard.ResolveHit` can't tell an arrow from a swing; a raised guard blocks a point-blank
  arrow in its front arc. With NPC archers shooting other NPCs it can matter (guards fighting the bandit) — add a projectile flag
  to `TryReceiveHit` if it shows.
- **Weapon after a fight:** an archer keeps the weapon it held when combat ended — the next fight can start by drawing the bow,
  then switching to the axe (two clips) if the target is close. Consider reverting to the melee weapon on combat exit.
- ~~**Player block vs arrows (review):** a raised block absorbs NPC arrows from any direction~~ — done 2026-12-27
  (`spec-player-block-front-arc`): front arc of 75° each side, melee and arrows. A frontal arrow can still be parried.
- **Archers on bumpy terrain:** a small rise between archer and target cuts perception LOS; the brain falls back to the
  last-seen chase and walks in (seen in StartingTown around the bandit's patrol). An archer could hold its ring / reposition
  sideways instead of closing in while sight is briefly lost.
- **No player-side arrow tell other than the animation:** no sound on the NPC draw / release; add bow SFX cues for readability.
- **Archers vs monsters / NPCs:** ranged fire works against any faction-hostile target, but only the player was play-tested.

### From spec-potion-drink-animation (2026-11-17)

- **Potion prop in hand:** the drink clip uses the left hand with nothing in it (a drawn sword stays in the right hand). Add a
  potion visual on a left-hand socket, shown for the drink only.
- **NPCs drinking outside combat:** a hurt NPC never drinks after a fight (the brain ends any drink outside Engaging /
  Attacking). A post-fight "patch up" behaviour would need its own trigger.
- **Brawl sight flicker:** in a scripted brawl (`StartBrawl` on the non-hostile player) the tactics drop to the plain
  last-seen chase for short spells (`chaseLastSeen`, seen as `Engaging` without a tactic in `DebugStateName`). A drink now
  survives it; check whether perception of a non-hostile brawl target loses sight too easily.
- **Bandit:** has drink values (threshold 0.25) but no potion by design — give it one if fights feel too short.
- **Clip / timer drift on a controller swap (review):** equipping a weapon from the open inventory mid-drink (player) or an
  `NpcArmament` swap restarts `Drink_State` from frame 0 (parameters reset, `IsDrinking` re-pushed) while `DrinkTimeline`
  keeps running — the heal can land before the bottle reaches the mouth. Interrupt or re-sync on `OnVisualsRefreshed` if it
  shows in play.
- **Save mid-drink is blocked (review):** `PlayerPotionDrinker` holds `SaveSystem.BlockSaving` for the drink (≈ 2.5 s); an
  autosave that lands then is refused. Revisit if autosaves start failing visibly.

### From spec-shield-offhand-blocking (2026-11-17)

- ~~**Shield block / idle clips**~~ Done with the sword (spec-shield-grip-categories: forearm mount, `ShieldLowReady` refitted). Left over:
  the shield turns 35–45° outward in the walk and swings in the run (one constant pose follows the chest); **axe + shield** keeps the
  hand mount, so its block is right but its idle still holds the shield tilted (needs an arm pose fitted on the axe's square stance);
  the round shield is on the forearm, its hand does not close on the handle (needs a centre-grip block arm pose); in sword hits the
  shield still cuts into the body: in hit 1 the kite passes through the right thigh and the round shield's rim into the hip (about
  8 cm or more; hits 2 and 3 not better for the kite). The hit clips swing the left arm back; an arm pose for the hits is the likely fix (not tried).
- **Shield bash / shield-specific perfect-block reaction:** out of scope.
- **NPC shield values:** NPCs ignore `blockStaminaCost` / `perfectBlockWindow` (they roll the style's `perfectBlockChance`
  and spend stance). Scale the parry chance by the shield if shields should feel different on NPCs.
- **Bandit back clutter:** a bandit carrying a bow has no bow visual while melee; if a carried-bow visual is added later it
  shares `BackWeaponSocket` with the shield.
- **Shield poses tuning:** `backPose` (on `BackWeaponSocket`, from the bind pose) was computed offscreen, not
  tuned in play — check the Kite's lower tip against the hips while running.
- **Shield loot depends on the weapon in hand (review):** an NPC downed while holding its bow has its shield stowed in the
  (lootable) inventory; downed with the melee weapon, the shield stays equipped (not lootable, like armor). Pick one rule.
- **Restore re-grants a looted starting shield (review):** `NpcArmament.GrantMissingStartingShield` (pre-shield save compat)
  can't tell "save predates shields" from "player looted the stowed shield" — loot, save, load gives the NPC a fresh one.
  Save a stowed-shield / granted flag if it matters.
- **Left-handed one-hander + shield (review):** the shield categories' poses are solved for the left arm; a future left-hand melee
  archetype would put the shield on the right arm with the left-arm pose. Add a right-hand pose then.
- **No PlayerCombat block tests (review):** "no shield → refused", cost / window from the shield and the mid-block lower are
  verified in play only; the pure rules (`EquipmentRules`, `EquipmentVisuals.ShouldHoldShield`) are tested.

## From spec-sealed-passage-door-route (2026-11-18, split at clarify)

- ~~**SealedPassage goat-track route (B2, next spec, user decision).** Third way into the Ruins 2 ring for quest-002
  (`docs/World/Quests/SealedPassage.md`): a steep but walkable track from the forest edge south-east of the quarry,
  over the ring's rim and down into it on foot (no rope), a gap in the invisible `Quarry/RuinsRing` colliders where it
  crosses, and a small group of existing hostile creatures along it ("the wilderness is dangerous"). Reuses B1's
  ring-entry `WorldFactTrigger`. Check reachability against surface slope (Scenes/CLAUDE.md: the player can jump up
  steep slopes) and keep the ring closed everywhere else.~~ **Done 2026-11-18** (`spec-sealed-passage-goat-track`).

## From spec-sealed-passage-door-route (2026-11-18, review)

- **A failed quest can flip to completed (review).** `QuestSO.IsFailed` now returns false once `IsCompleted` (completion
  wins, per spec). For a quest whose completion fact can still be set after a fail fact, `QuestEventsManager` would
  raise Failed and then Completed, grant both reward sets, and flip `QuestFact(IsFailed)` readers back. Not reachable in
  SealedPassage (a dead Bren can't take the report). Snapshot the first terminal state if a quest ever needs it.
- **The owned cleft door and theft (review).** The door's `Ownership` (Dace) makes every closed-door use a theft while
  Dace lives, including opening it with his own key, and ~~from the inside focusing the leaf instead of the small
  `InsideLatch` also counts (and spends a pick). The inside case only arises via the goat track (B2): decide there
  whether the inside face should skip ownership or the latch collider should be larger.~~ **Inside case done
  2026-11-18** (`spec-sealed-passage-goat-track`): the leaf defers to the latch while it is usable. Opening from outside
  with Dace's key still counts as a theft (kept: the key is his).
- ~~**Quest facts set before the quest starts (review).** `RingEntryTrigger` and Odo's `ContainerTakeFact` fire whether or
  not Bren's quest was accepted, so a player who explores first gets step 0 done on accept and Bren's report topic
  unlocks off `TokenTaken` without the quest started. Decide if the report memory should also require
  `QuestFact_SealedPassage_Started`.~~ **Done 2026-11-18** (`spec-sealed-passage-goat-track`): it does. Step 0 can
  still complete on accept for an explorer (intended: the quest log catches up).
- **Closed-scene setter scan misses prefab instances (review, pre-existing).** `QuestIndexCollector` only reads top-level
  `--- !u!114` blocks, so a `ContainerTakeFact` / `WorldFactTrigger` inside a prefab instance of a closed scene stores
  `_fact` in `m_Modifications` and reads as "never set" (false V3).
- **Odo's belongings are food (review).** `OdoBundle` holds `Item_Bread` and `Item_BrownMushroom` because no worthless
  item exists yet; swap for real junk (a worn tally string, a broken comb) when one is added.

## From spec-sealed-passage-goat-track (2026-11-18, review)

- **Ring gap follows the layout line only (review).** `BuildRuinsRing` opens the gap wherever `path-goat-track` crosses
  the loop, with no check that the terrain was graded there (edit the line + rerun Sites without regrading and capturing
  → a full-height hole over raw cliff). `TrySplitAtCrossing` also handles one crossing per wall: a second crossing of the
  same wall, a crossing within ~2.5 m of a ring corner (the neighbouring wall isn't opened), or a track running along a
  wall stay walled; the "crosses N times" warning counts split walls, not crossings. Fine for today's line (one square-ish
  crossing mid-wall, verified in play); harden if the track ever moves.

## From spec-sealed-passage-report-rework (2026-11-18, review)

- ~~**Odo's tally token stays in the bag forever after the lie or "nothing" ending (review).**~~ Resolved by
  `spec-sealed-passage-odo-ring-drop`: the token is now `Armor_Odo_Ring`, a normal item (wear, sell, drop). `Item_Odo_TallyToken` is a quest
  item (`CanPlayerPart` blocks drop / sell / give), and `Mem_QuarryWorker_Report` closes on every ending, so a player who
  lies or keeps it carries it for good. Either let quest items become normal items once their quest completes, or give
  the token a later use (a shrine, the fort beat that exposes the lie).
- **Closed-scene setter rows look dead in the Quest Explorer (review, pre-existing).** `QuestDetailView` only exempts
  `FactLinkSource.ClosedScene` from the "object no longer loaded" check, so `ContainerTake` / `WorldFactTrigger` /
  `DoorLatch` setters read from a closed scene show as missing, with no "Open scene & select" button.
- **Closed-scene WorldFact setter scan sits behind a KilledFact early return (review, pre-existing).**
  `QuestIndexCollector.CollectClosedScenes` returns when no `KilledFact` exists, before the setter scan. Harmless today.
- **Kind-lie payoff (design).** `DialogueFact_QuarryWorker_ReportLied` has no world consumer yet; a later Company / fort
  beat (e.g. Dace or a fort clerk naming Odo) can expose it.

## From spec-sealed-passage-odo-ring-drop (2026-11-18, review)

- ~~**`TheftPursuitRegistryTests` fail on a second EditMode run in the same domain (pre-existing).**~~ Fixed by 4d961e85. `TheftPursuitRegistry`
  is a static set cleared only on play (`SubsystemRegistration`); the tests claim fixed ids and never clear it, so a rerun
  without a domain reload fails 3 tests. Add a test-only reset (or `[SetUp]` clear) to the registry.
- **Goat-track drop check is a sampled simulation (design note).** `Tools/World/Check Goat Track Drop` drives a
  `CharacterController` from a 2 m grid of pit starts in 12 directions, then three turns towards the ledge. It is evidence,
  not proof: a player steering differently (zig-zags, sprint, crouch-jumps) is not covered. Walk the drop and try to climb
  back in play mode after any change to the track, the pit or `DropBlockers`.

## From spec-movement-stamina-fall-damage (2026-11-19, review)

- **A refused jump gives no feedback (UX).** Aggroed with less than `aggroJumpStaminaCost`, Jump does nothing but log.
  Add a "stamina short" HUD pulse / sound, shared with refused dodges, attacks and blocks.
- **Scripted / spawn teleports don't call `PlayerController.ResetVerticalVelocity()` (pre-existing).**
  `ArrivalSequence.TeleportPlayer` and `SceneLoader`'s spawn move the transform only. Fall damage relies on its
  > 4 m sideways / upward heuristic for them; a short airborne teleport would keep the old apex and fall speed.
- **Fall damage is avoidable by hugging a face (design).** Any grounded frame (a CC counts steep contacts) ends the
  fall, so sliding down any cliff is free. Intended for the goat track; revisit if cliffs need to hurt.

## From spec-npc-voice-pass (2026-11-19, review)

- ~~**Shared barks still use the old clipped register**~~ — resolved by the bark text pass (2026-12-15, `forge/generic-npc-voices/bark-lines.md`).

## From spec-area-1-home-yard-beauty-corner (2026-11-19)

- **Camp kit rollout.** The player's and Hobb's huts are the only two with art; the other 73 huts and 26 tarp bays are
  still graybox, and show in every wide view of the home yard. Swap them to `WorkerHut_Home` / `WorkerHut_Long`
  (rules in `Art/Environment/CLAUDE.md` → *Camp Kit*), cluster by cluster. Many graybox huts interpenetrate their
  neighbours, so a rollout needs a spacing pass, not a one-to-one swap.
- **Meshy pass on the custom pieces.** `Bed_WorkerPallet` and the door flap are Blender models with tiling kit
  textures. Regenerate the bed with Meshy from `Art/Environment/Camp/Concepts/worker bed.png` (target look: `H4 worker
  bed.png`), then replace the mesh under `WorkerBed_Model.prefab`.
- **The player's hut is 3 × 3 m, not the 3 × 4 m of the H2 concept.** The ground rises about 1 m within 2 m of its back
  wall. A longer hut needs the bank behind it flattened in `Area1TerrainBuilder` / the layout, or the hut moved.
- **Rear opening looks at the bank.** The window of the player's hut faces the rising ground, not the hunter fire
  through `BrokenStretch`. Same as the graybox; revisit with the terrain change above.
- ~~**Tarp bays are untouched.** `worker-tarp-north (1)` next to the two huts keeps its graybox canvas and bedrolls; the
  kit's `SK_Roof_Tarp_AsStaticMesh` is a candidate.~~ Resolved by `spec-area-1-home-yard-pass-2` (lean-to and
  `TarpBayEast`, generated tarps; the other 24 graybox bays are still part of the kit rollout).
- **Hut interiors look near black in edit mode only.** The editor shows skybox ambient; in Play the trilight ambient
  from `DayNightConfig` makes the room readable. Judge interiors in Play. An edit-mode ambient preview would help.
- **Kit fire particles read as thin smoke.** `SM_FireCamp_01b` nests the kit's fire and smoke particles, which show as
  pale smoke in URP and run all day. The visible flame is a night-only glow quad. A proper fire VFX is a later pass.
- **Candle flame pops on.** `PS_CandleFlame`'s material has no `_BaseColor`, so `ClockNightLight` cannot fade it: it
  appears at once at dusk while the light fades in.
- **`HutLane_R_1` is under the stage floor (pre-existing).** `ArrivalSequence/HutLanes/HutLane_R_1` at (−3.29, 26.26)
  has no NavMesh within 1 m: the nearest is the stage deck 1.07 m above it. Found while checking the lanes after the
  rebake; not caused by this spec. Move the point off the stage or check that the right-hand guard still walks it.
- **`worker-hut-03` stands on the left escort lane (pre-existing).** Between `HutLane_L_3` (5.03, 32.78) and `L_4`
  (3.82, 38.13) the NavMesh path is 8.4 m against 5.5 m straight, because the graybox hut at about (4.3, 36) is on the
  line. The guard walks round it. Move the lane points or the hut during the kit rollout.
- **No boots, wall pegs or playing cards in the kit.** The interior uses a plank as a peg rail and a flat block as the
  cards. Small custom props for a later pass.

## From spec-hobb-hut-ownership (2026-11-19)

- **NPCs can't sit.** `NpcActivity` has only Stand and Patrol, and there is no sitting clip. Hobb stands beside his
  stool at night (`Spot_TentMate_Night`). Needs a `Sit` activity (seat spot + facing), a Mixamo sit-down / seated idle /
  stand-up set in `Humanoid_Template`, and the brain to stand up before any reaction (trespass, theft, combat, dialogue).
- **Other owned huts.** Only `worker-mate` has its `RestrictedArea` switched on. Owners for the rest come with the
  kit rollout and the camp's NPC roster.
- **Talk openers aren't tied to an incident.** Any own-goods chase spends every `cancelWhenWitnessed` opener of that NPC
  whose condition is true. Fine with Hobb's single opener; scope openers to a container / incident once an NPC has two.
- **No check that owned huts stay owned.** Hobb's ownership is two scene overrides on the generated
  `worker-mate/RestrictedArea`; a builder rename would orphan them silently. A validator listing active, owned hut
  areas (or a rebuild-time check) would catch it.
- **Opener timing edge.** A witnessed chase that times out while the player is still in the container UI ends before
  the take, so Hobb still says "someone's been through my things" later (accepted in spec-hobb-hut-ownership).

## From spec-timed-dialogue-facts (2026-11-19)

- **V18 doesn't see scene talk openers.** The validator checks `ElapsedFact`s in quest parts and memory conditions only.
  An opener (`NPCPresence._talkOpeners`) with a bad `ElapsedFact` (no source, computed source) only logs at runtime.
  Index scene opener conditions in Quest Explorer to cover them.
- **Quest Explorer readers stop at the `ElapsedFact`.** A stored fact read only through an `ElapsedFact` lists no
  readers (e.g. `WorldFact_Hobb_BelongingsRummaged`). Resolve `ElapsedFact.Source` as a reader in `QuestReferenceIndex`.
- **No "source never set" check for an `ElapsedFact`.** V3 skips computed facts, so an `ElapsedFact` over a stored fact
  nothing sets stays always false with no issue. Extend V3 (or V18) to the source's setters.
- **A witnessed theft of any of Hobb's goods spends the pending box opener.** The 2 h delay widens the window in which
  catching the player stealing something else cancels it (the opener isn't tied to an incident; see above).

## From quest design TitheBarnShortfall (2026-11-19, `docs/World/Quests/TitheBarnShortfall.md`)

- **Prerequisites before `/quests:implement TitheBarnShortfall`** (each its own quick-dev spec): ~~P1 HUD time of
  day; P2 sleep / wait to a chosen hour~~ (done 2026-11-19, `spec-hud-clock-and-sleep-hour-picker`; beds only); ~~P3 hour- and NPC-gated
  `WorldFactTrigger`~~ (done 2026-11-19, `spec-gated-world-fact-trigger`); ~~P4 `FactRemovedObject` driven by any `Fact` (incl. `ElapsedFact`) for NPC removal~~ (done 2026-11-19,
  `spec-fact-driven-npc-removal`).
- **Gang revenge when Venn takes the fall (follow-up event / quest, to design).** Reporting Venn cuts the gang's
  grain supply. Gang members from the Mafia Zone should jump the player at night some time after Venn is gone
  (a beating + robbery through the knockout / loot flow rather than a death fight). Brann knows ("you cost us a
  supplier") and may offer a way to settle the debt, which is a second way into the mafia route. Worse after a
  double-cross (`DialogueFact_BarnGuard_DealStruck` + `DialogueFact_FarmReeve_Shortfall_ReportedGuard`).

## From spec-hud-clock-and-sleep-hour-picker (2026-11-19)

- **Final clock dial art.** `UICanvas/Game/Clock` uses placeholder built-in sprites (`UISprite` panel, `Knob` sun / moon,
  a 2 px horizon line). Make a Gothic dial (frame, sun, moon) with `/ui:create` and swap the sprites; `HudClockUI` only
  moves the icons' `anchoredPosition` and toggles them, so any sprites work.
- **Full heal on any sleep length (pre-existing, easier to reach now).** `SleepSystem.ApplySleep` heals to max whatever the
  duration, and the hour picker lets the player pick the next hour (label "under 1 h"), so a few-seconds sleep is a free
  full heal. Scale the heal by hours slept or require a minimum sleep if it matters for balance.

## From spec-gated-world-fact-trigger (2026-11-19)

- **Quest Explorer can't see a blocked gated trigger.** It indexes `WorldFactTrigger._fact` only. A validator rule could flag
  an `InRoutineBlock` `_routineBlockLabel` that matches no `NpcRoutineBlock.label` on that NPC, or a `_requiredNpc` that is
  a prefab asset / in another scene. Today only a runtime `Awake` warning reports the label mismatch.
- **No MonoBehaviour-level tests for `WorldFactTrigger`** (Awake validation, destroyed / inactive NPC). The decision is
  covered by `WorldFactTriggerRulesTests`; a PlayMode test would cover the wiring.

## From spec-fact-driven-npc-removal (2026-11-19)

- **Quest Explorer closed-scene scan misses prefab-instance overrides.** `QuestIndexCollector.CollectClosedScenes` only
  reads `--- !u!114` blocks. A `FactRemovedObject` / `WorldFactTrigger` / `ContainerTakeFact` / `DoorLatch` whose fact
  is a `PrefabInstance` modification (`propertyPath: _fact`) is indexed only while its scene is loaded. Scan the
  modifications too if such prefabs appear (documented in `Editor/QuestExplorer/CLAUDE.md`).

## From spec-tithe-barn-proof-and-leads (2026-11-19)

- ~~**Theft return confiscates quest items.**~~ — resolved by spec-carried-quest-item-fact (2026-12-22): they go back into the
  container they were stolen from, and `HasItemFact` ("carries it, or handed it over") replaces `TallyTaken` in the
  leads and the quest step, as decided on 2026-11-25.
- **Saves predating a container's new starting item lose it.** `SaveableObject.Restore` replaces the inventory with the
  saved slots, so a save made before `BrannsStash` got the tally never has it. Dev-only today; matters once saves ship.
- **Tally taken before the quest starts** (HiddenStash Take All) is a quest item the player can't part with, and stays in
  the bag forever if the quest ends on Pim. Cosmetic.

## From spec-barn-guard-night-gate (2026-11-19)

- **`QuestEventsManager` raises step completion before a quest starts.** `EvaluateQuest` checks `IsStepCompleted` with no
  `IsStarted` guard, so a step whose facts turn true early raises `OnQuestStepCompleted` and pays its `PlayerRewardSO`
  with no quest in the log. Guard step events on `isStarted` (and fire the already-true steps when the quest starts).
- **Quest Explorer doesn't index `WorldFactTrigger._requiredFact` as a reader** (`QuestIndexCollector` reads `_fact` only),
  so `BarnDoorTrigger`'s dependency on `QuestFact_TitheBarnShortfall_Started` is invisible to `quest_report`.
- **No validator rule for `HourWindowFact` misuse.** It raises no change event, so in a quest part / talk opener /
  `FactRemovedObject` it would silently never update. A V-rule like V18 (ElapsedFact) would catch it.

## From spec-action-root-motion-jab-trial (2026-11-23)

- ~~NPC unarmed jab not checked in play.~~ Checked in spec-action-root-motion-unarmed-combo (three-hit NPC combo, see
  that spec's notes). Still open: the reach margin at the 1.3 m stopping distance in a real fight, and AI timing tuned to
  the old clips.
- **Ledge stop and lock-on untested for `ActionRootMotion`.** Dodge / block / jump cancels were not run one by one either.
- **Trailing foot of `lead jab step` drags 5–7 cm above the ground** for most of the clip (Meshy source). Needs a foot
  plan like `unarmed_foot_step.py`, or a regenerated source.
- ~~Chaining jab → Hook early drops the rest of the jab's travel.~~ Resolved in spec-action-root-motion-unarmed-combo:
  the travel carries on through clip-driven attack → attack crossfades.
- **A state with unbaked root XZ still blending out adds its travel to the jab.** Blends from a scripted attack are
  skipped; `Landing` (unbaked) is not.
- **A weapon without an animator override plays the base `lead jab step` with the weapon's scripted step**: the clip's
  travel is dropped and the capsule slides by `defaultAttackStep` under stepping feet.
- **`AttackStep.distance` and the clip's travel are two values to keep in sync for NPCs**, and a `rootMotionScale` on an
  in-place or XZ-baked clip roots the player. No validation; a body swap with another avatar scale also changes the travel.
- **`meshy_motion_fit.py` keys rotations only** (plus pelvis location). Its input guards (no armature, no animation,
  `speed` ≤ 0, reversed frame range, bad `fade`) were added in spec-action-root-motion-unarmed-combo.

## From spec-action-root-motion-unarmed-combo (2026-11-24)

- **The hook's lean moves the capsule 6 cm sideways and back** (Unity roots the clip on the centre of mass). Chained
  early the combo ends 3 cm left of the line, chained late 6 cm right (the 8° travel yaw overshoots there). A root that
  follows the feet rather than the centre of mass needs another root source than the Humanoid default.
- **Travel of a step depends on the press time** (hook 0.33–0.40 m, uppercut 0.45–0.52 m): the 0.42 s combo blend
  weights each clip's first frames down. The blend duration is shared with the sword / two-handed combos, so it was
  left alone; a per-weapon transition (or a shorter blend) would make the unarmed steps constant.
- **Late Hook → Uppercut press: the root backs up at 0.2 m/s for a few frames** before the lunge (the hook's settle
  back, already scaled to 40 %), and the rear foot slides 3 cm through that blend.
- **At Animator speed 0.5 the planted-foot slide reaches 4–5 cm through the crossfades** (the blends scale with the Animator speed, so the poses are the same: the measure counts a foot as planted below
  0.3 m/s, and slowed steps fall under that threshold. Read the full-speed slide numbers as a lower bound).
- **NPC foot slide not measured directly.** Their scripted path stays within 7 cm of the player's clip-driven path
  over a three-hit combo (TentMate, flat ground), so up to that much slide under the feet is expected. No real fight
  was run: reach against the 1.3 m stopping distance is still to check (fist 0.59–0.62 m ahead of the root for the three clips).
- **Uppercut's rear foot ends 6 cm short of the jab's start stance** (leg at full reach on its last 3 frames) and the
  jab's trailing-foot hover is unchanged.
- **Ledge stop and lock-on still untested** for the two new steps (same code path as the jab; cancel was run on both).
- **The old `Hook.fbx` / `Uppercut.fbx` / `lead jab.fbx` and their `unarmed_foot_step.py` configs are now dead weight**
  kept for a revert: delete them once the clip-driven combo is accepted.
- **Not run in play:** a sword / two-handed swing after the change (covered by the override-key test only), dodge /
  block / jump cancels one by one on the new steps, and a scripted attack blending into a clip-driven one (no such pair
  exists in the shipped data; covered by the pure `AppliesDuringBlend` test).
- **No automated test of `ActionRootMotion.Begin`'s chain decision** (which attack was entered last): a PlayMode test
  asserting travel inside the restart blend and after a cancel + fresh press would pin it. `CancelAttack` must not
  be made to reset that memory.
- **`meshy_motion_fit.py`**: a `speed` that does not divide the frame range drops the tail of the source (uppercut: last
  source frame used 59.6 of 61, reported as `last_source_frame`); `backtrack_scale` also acts on a lean back before the
  lunge; `facing_offset_deg` is implemented but no config uses it.
- **`action_root_motion_analyse.py` tells a chain crossfade from the idle → jab blend by time** (0.3 s after the first
  press): log the current state as its own column to make that exact.
- **One unexplained outlier**: the first single jab of one play session travelled 0.445 m; three later ones 0.397–0.404 m
  on the same clip and code.

## From spec-npc-meshy-heads (2026-11-24)

- **Eyes are untoned through the colour rule only** (`force_eyes=False` on Meshy heads): a light-brown / hazel iris close
  to the skin's chroma could get toned. If a Meshy NPC has light eyes, force skin 0 inside a smaller eyeball core
  (base eye ellipsoids x ~0.6) while keeping the lids toneable.
- **Shrinkwrap ignores inner geometry**: every moving vertex is cast along ± its normal, so an eyeball back, inner mouth
  or teeth (if the canonical head has them) could be pulled onto the outer Meshy skin. Not visible on StorekeeperMeshy;
  check before a head with an open mouth.
- **Back of the skull is shrinkwrapped too** (spec planned a fade to 0): the Meshy crown sits ~20 mm lower than the base,
  so the crown moves down up to `max_mm`. Accepted on the Storekeeper sheet; check helmets still sit right on him.
- **Ear placement is measured by hand** (side overlay, config `deforms` + `meshy.exclude`); automate it (ear landmark on
  the side render) before a batch of Meshy heads.
- **`_project_meshy` runs three Python-level KDTree / BVH queries per head texel** (~30 s per run): batch / vectorise
  if a larger texture or many heads make it slow.

### From spec-one-hand-braced-block (2026-11-24)

- **One-handed axe plays the braced guard:** `Archetype_OneHandedAxe` shares `Sword_AnimatorOverride`, so an axe without a
  shield blocks with `Sword Braced Guard` (left palm at 0.42 m along the haft, fitted for the sword's blade). Give the axe
  its own override / guard if it reads wrong.
- **Braced guard checked on the Player only:** fitted and measured over Idle / Walking / Running on `Player.prefab`. NPC
  bodies, lock-on strafe and sneak bases (spine bend) were not measured — palm contact and head clearance may drift there.
- **`Sword Braced Guard.anim` is 3.4 MB** (every source curve kept, dense keys, uncompressed). Strip the constant curves to
  two keys or enable compression if repo size matters.

## From spec-base-body-regen (2026-11-24) — split goal

- ~~**Hand-pose layer (spec 2)**~~ — done in spec-hand-pose-layer.
- **More hand poses:** tool / activity grips (smithing hammer, cooking, carrying…) after the base set ships.
- `CompanyGruntArmorBuilder.Build()` copies the leather armor's stats / prices onto `Armor_CompanyGrunt` on every rebuild
  (it reset defense 8 → 15 during the v2 hand graft; reverted by hand). Make the item stats builder-independent.
- Base hero v2: faint sawtooth where the neck band switches atlas (trapezius, 1.53 m) and a few small marks along the
  seam in some poses (`Temp/HeadVariants` sheets). Cosmetic.
- spec-base-body-regen review (deferred, robustness of tools that work today):
  - `SkinnedNeckBaker.BakeLeather`: the rollback restores the meshes but not `LeatherArmor_Visual.prefab` (saved by
    `OutfitHandGraft.ApplyToVisual` inside the same try).
  - `fit_base_body.py`: `run()` has no try/finally (a failure leaves the window on `_BodyV2Fit`, maybe in edit mode);
    `_new_scene` removes objects but not their datablocks (re-runs accumulate meshes / images, names get `.001`);
    `finger_joints` reads `fingers[0]` before the count check and labels fingers by width rank (a long thin thumb track
    could displace the pinky); `deform` has hard mask edges at z 1.15 / x 0; `neck_zip` keeps floating islands;
    `bake_neck_band` / `make_skin_masks._body` assume square textures that are a multiple of `bake_px`.
  - `BaseHeroV2Applier`: `SKIN_REF_LUMINANCE` is copied by hand from `make_skin_masks.py`; no rollback if the second
    prefab save fails after the first (both are validated first now).

## From spec-hand-pose-layer (2026-11-24)

- ~~**Bow wrist:**~~ resolved by spec-bow-hand-grip (handle across the palm + baked wrist offsets).
- **Right-hand string pose:** the bow's right hand stays `Relaxed` through draw / aim / release; a string-hook pose (and
  per-state switching on the UpperBody bow states) is later work.
- **Finger skin at the PIP crease:** in the fist and grips the v2 hand shows dark folds / pinched tips at the PIP joints
  (weights from `fit_base_body.py`, not the pose). Retune the finger weight ramp if it reads badly in game.
- Fist / grips leave up to ~5 mm of finger skin compressed against the palm (`HandPoseCapture` "inside palm"): contact,
  not pass-through. PIP is capped at 81° by the avatar muscle range (limits left unchanged by design).
- Two-hander: both hands keep `TwoHandGrip` while the weapon is drawn, even when the left hand lets go of the handle
  (sheathe before WeaponSwap, knockdown; `TwoHandGripConstraint` treats > 0.55 m as let go). Could feed the constraint's
  grip weight into the left-hand pose.

## From spec-bow-hand-grip (2026-11-24)

- **Right-hand string pose** (extends the spec-hand-pose-layer item above; the user chose to defer it again): the bow mesh is static (straight string, no bone), so
  at full draw the right hand is far from the string. Needs a bendable string (bone or shader) plus a string-hook finger
  pose on the UpperBody bow states.
- **Sheathe Bow release:** the palm is 2 cm from the back grip at the release frame (0.325), but the bow turns ~49° there
  (the sheathe clip doesn't bring the hand back the way the draw takes it). A Blender wrist edit of `Standing Disarm
  Bow` around 0.30–0.35 would make it seamless.
- **Bow on the back at rest:** the seamless sheathed pose hangs the bow nearly vertical along the spine, the upper tip
  above the head. A diagonal carry would need a Draw Bow arm edit.
- ~~**Combat idle with the bow**~~ — done 2026-11-25 (spec-bow-idle-compensated-bake).

## From spec-bow-idle-compensated-bake (2026-11-25)

- **Bow idle legs:** the bow idle is upper-body only; at standstill the legs play the normal `Idle`, not the Mixamo
  archer stance. A bow locomotion set (stance idle + walks) on the Base layer would complete it.
- **Forward lean / right arm:** the baked idle keeps the Mixamo clip's forward lean and its right arm held away from the
  body. Both can be reduced with more offsets in `BowIdleBaker` if they read wrong in play.
- **Seat change is a 95° roll in the hand** (carry ↔ aiming seat, 0.15 s). A weapon bone keyed in the clips, or a
  curve-driven weight, would follow the arm blend exactly instead of a timer.

## From spec-quest-events-start-guard (2026-11-25, review)

- **First fact change before `Start` is lost (pre-existing).** `QuestEventsManager` subscribes in `OnEnable` but seeds in
  `Start`; a fact set by another component's `Awake` / `Start` in between finds no snapshot and is seeded silently, then
  `Start` reseeds over it (e.g. a story sequence starting a quest on scene start raises no Started). Seed in
  `OnEnable` / `Awake` instead.
- **Reset / failed-load branch may skip the quest reseed (pre-existing, verify).** `SaveSystem`'s branch that calls
  `RestoreFacts(null)` + `LoadStartupRegion()` was not seen calling `_questEvents.ReseedState()` (`FinishLoad` does).
  The old run's started / completed snapshot would then swallow the next run's Started.
- **Failed then completed pays both (pre-existing).** `QuestSO.IsFailed` turns false once `IsCompleted` is true, so a
  quest can raise Failed, later Completed, and `PlayerRewards` pays both.

## From spec-sword-three-hit-combo (2026-11-25, abandoned)

The Meshy three-hit sword combo was rejected on look and reverted; sword and axe are unchanged. Kept for another attempt:
`meshy_motion_fit.py` options (`blade_aim`, `time_map`, `upper_body`, `hand_shift`, `pelvis_drop_m`),
`Tools/Blender/configs/sword/`, the three sources, `sword_blade_measure.cs`, `sword_combo_play_measure.cs`.

- **Facts found on the way that still hold:** NPCs roll 1–3 hits from their Entity SO whatever the weapon's `comboSteps`
  (an axe NPC plays a third hit); a held shield only stays upright on a forearm bent forward as in `SwordIdle` and tips
  flat on a lowered arm, in the Mixamo sword clips too; `SwordIdle` holds the kite shield 5 cm from the blade;
  `rootMotionScale` is on the archetype while the clips come from an override a weapon can replace.
- **A clip re-imported during play mode is not picked up by the running Animator**: leave play mode after a re-fit.
- **"Every player attack clip carries all four events"** (`Combat/CLAUDE.md` and its checklist) is wrong for finishers:
  `uppercut step` and `2hand attack 2 refined` carry three (no `ComboWindowOpen`).
- **Play harness:** `sword_combo_play_measure.cs` duplicates most of `action_root_motion_play_measure.cs`; fold the
  unarmed runs into it (no weapon) and drop the older file.

## From spec-sword-shield-take-combo (2026-11-25)

- **Attack exit leg snap.** In combat the legs come from the Base layer's `LockOn Locomotion` (generic `Idle`), not from
  `sword and shield idle` (UpperBody mask only), so every sword attack's exit blends the pack's bladed stance into the
  parallel-feet idle legs in 0.25–0.37 s. A sword combat-idle leg pose (override `Idle` only while drawn, or a Base-layer
  combat idle) would end the swings in their own stance.
- ~~**The rest of the Mixamo Sword and Shield Pack**~~ — block idle and locomotion done (spec-sword-shield-pack-locomotion);
  the attack exit leg snap above is gone for the sword (the combat locomotion idle is `sword shield idle`). Leftovers below.
- ~~**Torch item.**~~ Done (spec-torch-offhand-item); leftovers in its section below.
- **Sword NPC travel** not measured in play (`attackSteps` 0.52 / 0.39 / 0.78 m copied from the player's buffered chain).
- **`sword_combo_play_measure.cs` teleport home** left the player unable to attack (or falling through the world when the
  start was captured before the arrival skip): runs 2+ were refused. This session turned the player 180° between runs
  instead; fix the harness (or teleport + wait for `isGrounded` and re-lock the cursor).
- **Review (deferred):** ~~`EquipmentVisuals.OffhandArmPose` reads the slot only~~ (gated on `TorchInHand`,
  spec-torch-offhand-item). A buffered combo press still fires if the player starts moving before the window opens (the move
  cancel only arms after `ComboWindowClose`); drop the buffer on move input if that feels wrong. `SetDead` /
  `SetUnconscious` end the attack without `ResetAttackCombo` (buffer kept, harmless: cleared on the next state enter).
  `OffhandArmLayerBuilder` run before `HandPoseBuilder` on a fresh controller would put `LeftArm` before the hand layers.
- **Review (deferred, spec-action-bar-equip-swap):** the bar's swap request is fire-and-forget — if `PlayerCombat` is
  disabled or refuses (re-check), nothing equips yet `OnActionBarUsed` was raised (harmless: refresh only). Use an
  acknowledged request (`GoldLootRequest` pattern) with a direct-equip fallback if a silent no-op is ever seen in play.

## From spec-sword-shield-pack-locomotion (2026-11-25)

- **Pack clips still untracked** in `Assets/mixamo packs/Sword and Shield Pack/`: `turn` / `turn (2)` (turn in place ~100°
  R / L from the idle) and `180 turn` / `(2)` (walk / run pivots) need a turn-in-place or pivot state (the player rotates
  in code today); `block` (raise 0.57 s, steps 0.26 m) / `block (2)` (lower 0.67 s) were declined (the visual guard would lag
  the gameplay block); crouch block / crouch idle / crouching, impacts, death, kick, jump, casting, power up, sheath sword 1 / 2.
- **Speed match.** The pack walk is 1.5 m/s native, played at walkSpeed 3 m/s (blend 0.5); run 4.2 → 6. Approved on look
  with time scale 1; raise the combat tree's time scales (builder copies the free tree's) if foot slide shows up later.
- **Sword NPC combat locomotion** checked only in EditMode (tests) and by the player path: watch one guard with a sword
  walk / strafe in combat. An NPC without a `HandPoseDriver` keeps the carry pose over the pack legs.
- **Axe / two-handed / bow / unarmed combat stance**: the combat tree is ready; mapping their `Combat *` keys to a stance
  loop of their own would end their attacks in their own legs too.
- **Review (deferred):** no test covers the runtime composition (`HandPoseDriver` writing the flag, the drivers stepping
  `CombatLocomotion`); checked in play only. `SetCombatLocomotion` does not check the parameter exists (fine while every
  humanoid uses Humanoid_Template). The flag reaches the drivers through two components' `Update`s with no execution
  order: one frame late on an equip change.

## From spec-torch-offhand-item (2026-11-25)

- ~~**NPC torches**~~ Done (spec-npc-night-torch). NPCs never carried one (`NpcArmament` handles shields only; `HandPoseDriver` would already apply
  `TorchHold` from `EquipmentVisuals`). Night patrols / guards with torches need the armament grant + a douse rule.
- **Stowed torch shown on the hip** — hidden today (user decision). `TorchSO.stowPose` is solved (back-left of the belt,
  head up and back) and `Torch_Visual/Sheathed` exists: drop the `SetActive(held)` in `EquipmentVisuals.PlaceTorch`.
- **Blade touch** — the torch comes within 3.6 cm (axis to axis) of the short sword for ~0.06 s in the first sword-and-shield
  cut (clip's own left arm). Accepted, not tuned.
- **Torch in the action bar while drawn** equips at once (no sheathe → equip → draw swap like weapons / shields): over a
  held shield, the shield vanishes and the torch appears in the same frame. Route `TorchSO` through `OnEquipSwapRequested`
  when an offhand item is held (`ActionBarSystem.cs` ~261) if it looks wrong.
- **Stow timing** — the torch hides / reappears at the two-hander / bow draw clip's WeaponSwap event (`_isInCombat`), so it
  stays in the left hand for the first part of the draw. Hide it at `BeginWeaponSwitch` if that reads badly.
- ~~**NPC torch handling**~~ Done (spec-npc-night-torch: grant at night only, unequipped on down; no douse needed — NPCs
  never swim). Was: `NpcArmament.GrantItem` would equip a corpse's torch, `OnDowned` leaves it
  equipped and lit (not lootable), and NPCs never get `SetTorchDoused`.
- **Grip seat** — `heldPose` was solved on the idle Torch Hold frame; walking / running keep the same arm pose, but no
  per-clip check was done. Re-solve if `Torch Hold.anim` is re-fitted.
- **Light budget** — one soft-shadowed point light (6 cube faces) follows the player; drop `_castShadows` if frame time suffers.

## From spec-area-1-home-yard-pass-2 (2026-11-25)

- **Home yard leans on graybox neighbours.** The lean-to's tarp is tied to graybox hut-02's north wall (Hobb-frame line
  `x = 2.81 + 0.5 z`), and `TarpBayEast` was moved 1.26 m west to clear graybox hut-07. When the kit rollout rebuilds or
  moves hut-02 / hut-07, update the tie points in `HomeYardDresser.DressLeanTo` and recheck the bay's east side.
- **Older yard props sit on the escort lanes.** The dresser's lane check lists the first pass's card crate and log seats
  (0–0.12 m from the left lane, segments 3–4), the trunk (0.6 m) and the doorstep sacks and bucket (0.36–0.53 m).
  The escort walks round them (paths as before), but the card game is the cause of the L3→4 detour together with
  hut-03; move it when that lane is fixed.
- **Floor beds read flat at a distance.** The Blender bed is low-contrast under the kit textures (mattress, blanket).
  The Meshy pass on `Camp/Concepts/floor bed.png` (or a hand-painted texture) is the next step, as for the worker bed.
- **Tarp underside is dark by day.** Two-sided canvas with the URP Lit material: the inside of the bay sits in its own
  shadow. A light transmission / double-sided GI tweak would lift it; judge in Play first.

## From spec-area-1-worker-hut-rollout (2026-11-26)

- **Roofs still cross in the packed rows.** All 40 swapped huts needed the tight roof and 33 pairs of roofs still
  intersect (the graybox roofs did too). A spacing pass (moving or turning huts, with the lanes and doors rechecked)
  is the only fix; `Tools/World/Replace Graybox Worker Huts` lists the pairs on every run.
- **One hut left graybox.** `PlayersZone/worker-hut-02 (9)` stands on a 0.34 m drop (level the ground, then rerun
  the rollout). The three `MafiaZone/worker-hut-28` are gone: the gang corner's twin hut and Ketch's room stand there.
- **Wretches' hovels.** The 28 huts of `WretchesCorner` are 1.8 x 1.7 m with 1.25 m walls, open at both ends: a new
  small model in `build_worker_hut.py`, with its own collider and door rules.
- **Mafia huts have no floor now.** Their graybox had a 0.15 m plank floor; the shell stands on the ground. A richer
  Mafia variant (floor, better boards) would set the zone apart again.
- **Normal-eave variants are unused.** `WorkerHut_Home_B`, `_Home_C` and `WorkerHut_Long` fit no plot of the camp as
  it stands; they wait for the spacing pass.
- **Other graybox tarps.** `worker-tarp-south`, `worker-tarp-north (2)` and `(6)`, the Mafia and Wretches bays.
- **Hut interiors.** The swapped huts are empty shells.

## From spec-area-1-warehouse-rebuild (2026-11-26)

- **Ground through the warehouse floor.** The terrain rises up to 7 cm above the floor over about 2 x 2 m inside the
  hall (world x 13.5-15.5, z 52.2-54.5). Lower it about 10 cm there, capture the sculpt, rerun
  `Tools/World/Capture Warehouse Ground`, the model script and the prefab build.
- **Tight eaves.** The roof's eaves are 0.08 m because `CampCentre/Flag_Warehouse` stands 0.3 m off the south-west
  corner. Moving the pole about 0.4 m (`Area1TentCamp`, `WarehouseCorner`, and its three hand-edit entries) frees a
  0.3 m eave (`EAVE_OVERHANG` in `build_warehouse.py`).
- [Done 2026-11-26, `spec-area-1-palisade-rebuild.md`] **Palisade art pass.** The fence panels on both sides of the
  hall are graybox and 0.6 m thick: they hide the round junction logs up to their top. The palisade model should butt
  into those logs (local x +-5.86, z 0).
- **Warehouse interior.** Empty by scope: the floor is built and walkable, nothing stands on it.
- **Dock gate and guard post** beside the hall are still graybox (views W2 and W3).
- **A full Sites run was not done** after the rebuild (it replaces every tool root with no undo). Run a hand-edit scan
  first; the warehouse root itself is safe to rebuild.
- **No concept sheet for the warehouse.** The camp's custom-piece rule asks for a flat-lit render in `Camp/Concepts/`
  for a later Meshy pass; only the two beds have one (the hut shell has none either).
- **The ground capture reads the scene root as it stands.** After a change that moves the floor, Sites must run before
  the capture (documented in `Prefabs/World/Warehouse/CLAUDE.md`); computing the floor from the layout in
  `WarehouseBuilder` would remove that ordering.

## Area 1 palisade rebuild (`spec-area-1-palisade-rebuild.md`, 2026-11-26)

- [Done 2026-11-26, `spec-area-1-broken-stretch.md`] **Collapsed stretch.** `CampEdge/BrokenStretch` (8 m west of the
  warehouse) was a graybox rail on two posts. Agreed with Valentin as its own spec: fallen and leaning logs, the same kit.
- **Gates and arrival towers.** `ArrivalGate/Tower_L`, `Tower_R` and the inner, dock, compound, ramp, fields and fort
  cart gates are graybox or kit pieces; the log wall ends on a post at each. Artwork P2 shows the towers as lashed
  clusters of heavier logs.
- **Colliders are still the 0.6 m boxes.** The logs are 0.3 m thick, so the player stops about 0.15 m short of the
  wall's face on both sides. Thinning the boxes changes every saved panel edit's scale and needs a NavMesh check.
- **`Generated/Palisade.asset` is about 20 MB of text**, rewritten whenever the ground under a line changes. Per-line
  files, or meshes without tangents, would shrink the diffs.
- **Trunk texture.** The huts' plank texture wrapped round a log shows streaks and repeats on long flat stretches (the
  south-west wall from the wood). A tiling trunk texture with knots, and moss or pitch at the foot, would close the gap
  to artwork P6.
- **Rails cross steep ground in a straight line** between two joints, so on a bank a low rail can run into a bulge of
  ground between them.
- **Wall line at the warehouse.** `outer-fence-3` passes 0.1-0.3 m north of the junction logs' axis; moving its layout
  points onto z 52 would centre the last log on them (it shifts panel names' positions, so check the saved edits).
- **Two lines sharing a point each stand a post there** (`outer-fence-3` and `compound-fence-upper` at (-35.5, 39),
  `dock-fence-upper` on the north line): the posts overlap with different heights. Joining lines at shared ends
  would need links across lines in `BuildPalisade`.
- **Rails at a corner of a line** (46-50 degrees on `outer-fence`, `outer-fence-stub`, `hill-palisade`) do not meet on
  the outside of the turn and cross on the inside; a lashing does not tilt with a sloping rail.
- **Camp side is decided per panel** from one reference point per line. Every line is consistent today; a panel
  running almost straight at its reference point could flip (the closest is on `outer-fence`).
- **No automated test for the kit loader and the scene pass** (`PalisadeKit.TryLoad`, `DressPalisade`): a missing
  kit, a removed panel and the scan path were checked by hand in the scene; only the mesh assembly has tests.
- **The palisade's review left three task lines reworded rather than built as first written**: one mesh asset instead
  of a folder of meshes, no material remap on the kit's FBX (materials are assigned by the tool), no leaning logs.

## Area 1 broken stretch (`spec-area-1-broken-stretch.md`, 2026-11-26)

- **Night guard at the breach.** The stool and the cold fire basket mark the spot; the NPC, its routine and what it
  does when the player crosses are a later spec (agreed with Valentin). Until then the gap is an unwatched way out
  into `RA_Docks` at night.
- **Finishing pass** (Valentin: "it may need a finishing pass after"): a washout channel with standing water, tools
  (axe in a block, mallet, rope coils, pitch bucket), wood chips on the shelf, fallen logs still lashed in pairs,
  moss on the old wood, rougher stones, a lighter quarry stone. The stretch is 3,924 triangles of a 40,000 budget.
- **The fire barely shows from the yard.** Only a lane about 1 m wide sees it; the tarp bay's canvas, hut
  `worker-hut`, `SM_Rock_01_1` and near-bank birches hide it elsewhere. Valentin chose to promise the view from the
  rock bank only. Moving or lowering the tarp bay (`HomeYardDresser`) would open the yard.
- **Sight checks use physics rays**, which pass through cloth and trees: the "fire in view" notes written before this
  spec were checked that way. A render test (a coloured sphere at the fire, counted pixels) is the reliable check.
- **Four stale hand edits** (`CampEdge/BrokenStretch/Blocker`, `Post_A`, `Post_B`, `Rail`) warn on every Camp Edge
  run; untick them in the Hand Edits window.
- **The rope with rags has no collider**, so the player walks through it. A trigger that makes it sway, or a lower
  rope, would hide that.
- **The scar's place is fixed in world axes** (`SCAR_OFFSET` assumes a wall running east-west with the river to the
  north) and the hollow does not follow a moved `fence-break` (Camp Edge warns).
- **No automated test for the scene pass** (`BrokenStretchBuilder.TryLoad`, `Build`, the graybox fallback, the rock
  surface rays): checked by hand in the scene. The placement maths and the parts file have tests.
- **No terrain run or Sites run was made for this spec**, so "the hollow and the scar survive a terrain run" is true
  by construction only (captured sculpt, paint hook after the camp's source paint). Valentin sculpted during the
  spec (the ground under `dock-fence-lower` changed); Camp Edge was rerun, Sites was not.
- **The fire's sight window has no automated check**: it was measured by a render test run by hand (6.3 m on the
  wall line from the rock bank). An editor command that does the same count would let later yard changes be checked.
- **Listed content not built in the first pass**: the washout, tools, a half-pointed log on the trestles, a fallen log
  toward the water, stones spilled on the river side (three of eleven are).
- **The parts file is written before the FBX.** A failed export leaves them a version apart; the builder now compares
  triangle counts per mesh and refuses, but writing the file last (or under a temporary name) would avoid the state.
- **Review leftovers, low**: the Blender script removes orphan meshes that share a part's name when run inside a live
  session (as `build_palisade.py` does); a box collider's `yaw` is read and placed but no part uses it yet; the
  menu command assumes a square terrain.

## spec-inventory-equipment-paper-doll (2026-11-26)

- **Inventory equip paths skip the combat gate.** `EquipmentSystem.Equip(index, slot)` (paper-doll drop), drag-to-grid
  unequip and `InventoryUI.DropEquipped` don't check `PlayerStateManager.CanChangeEquipment()` nor go through the
  sheathe → equip → draw swap (`OnEquipSwapRequested`) the action bar uses; grid double-click already behaved this way.
  A drawn weapon can be swapped or dropped from the inventory.
- **`EquipmentSystem.EquipInto` removes the whole inventory stack** (`RemoveItem`), latent while no equippable is
  stackable; use `DecrementStack` when `Count > 1` if one ever is.
- **Paper-doll tints are tuned by eye**: the frame tints multiply the iron `UI_SlotWell`, so `valid` / `hover` only
  approximate the DESIGN.md hexes; the offhand ghost is a gray tint, not a true desaturation (no UI grayscale material).

## spec-tob-cooking-prerequisites (2026-11-26)

- **`WorldFact_Cooking_MealDiscovered` is only set from now on**: a meal discovered by experimenting in a save made
  before this change doesn't count (dev saves only; could be derived on load from known Meal recipes with a craft count).
- **A ration node shared by two NPCs shares one count** (keyed by node id; documented, not validated). A Quest Explorer
  check "ration node in more than one NPC graph" would catch it.
- **No integration test of the DialogueSystem ration flow** (refusals, inventory full, label refresh): only the pure rules
  and the WorldStateManager store are tested. Play-test once `Mem_KitchenHand_Ration` exists.
- **The ration label keeps the count while the NPC is in its Sleep block**, then picking it plays the "not now" line.

## spec-tob-food-shop (2026-11-26)

- **Saves made before the move keep the old stock**: `SaveableObject.Restore` replaces scene starting items with the
  saved inventory, so the Storekeeper still has the food and Tob's shop is empty (dev saves only; no migration).
- **HiddenStash base feed path has no unconditional seller**: Apple / Bread are only sold by Tob after `WorkersRation`;
  before that the player needs Brann's chest, Hobb's box or Tob's soup ration (`docs/World/Quests/HiddenStash.md` playtest
  line "give an apple (base)").
- **Tob is the only food / recipe seller**: if he is killed, onion and salt pork can't be bought (since then both also
  come from chests, crates and pockets, so `WorkersSandwich` can still be finished once the recipe is known). Consider `CanBeExecuted` false or a second seller.

## spec-area-1-canteen-cookhouse (2026-11-26)

- **Store gameplay (agreed as later specs):** lootable containers with the food stock, a lock and key on the store's
  inner door (the leaves are fixed open today), Aldric's stash, and workers' eating routines at the mess tables.
- **Dressing weight:** the canteen's kit props are about 124,000 triangles at LOD0 (30,000 at their lowest LOD), the
  model 26,800. Above the spec's 60,000 guide at close range; thin the firewood stacks, sacks and barrels or make
  camp-weight props if it shows in the profiler.
- **`CampCentre/Flag_0`** stands 1 m in front of the hatch wall and crosses the view of the hatch from the square;
  moving it means the layout's flag rule (Sites owns it).
- **`SM_Trough`** (scene root at (-20, 16)) was left in the alley, where the cart now turns.
- **Tally board** has no chalk marks; **no smoke or flame** on the hearth and porch fire (lights only).
- The cut ground has no paint of its own: the old grass/mud paint lies on the levelled plot.
- **No version stamp between the model, its parts file and the prefab** (review): `Build Cookhouse Prefab` does not
  compare the parts file's triangle counts with the imported FBX, and `Place Area 1 Canteen` does not check that the
  prefab was rebuilt from the current parts file. The broken stretch has both checks; copy them if the script changes often.
- **Ground rectangles, table collider boxes and dressing offsets are written in `CookhouseBuilder`**, not read from the
  parts file: moving `CENTRE`, `MESS` or the porch in the script needs them moved by hand.

## spec-area-1-warehouse-cellar (2026-11-27)

- **Hatch and ladder do nothing yet:** the trapdoor in the hall's floor is boards on a solid walk box and the ladder
  is a model with a collider. Opening the hatch and climbing is the ladder spec.
- **No lock, key, owner or loot** on the cellar or its door (`CellarDoor` is unlocked); the casks, crates and sacks
  are props.
- **A terrain run has not been tried with the cellar's hole.** `Area1TerrainBuilder` re-cuts it from the warehouse
  parts file (`WarehouseBuilder.CutCellarHole`, unit-tested on a hole map); check the room after the next run.
- **Hearing through the floor is not proven.** With the player standing still in the cellar and the guard on the
  landing 4.5 m overhead, he kept patrolling. Walking and running under him needs a play test with real input.
- **`RA_WarehouseCellar` lies inside `RA_Docks`** (Company, 21-06): by night two areas claim the room. Not tested
  which one a witness reports.
- **Rubble look:** coursed boxes on the kit's rock texture, more regular than the artworks' stones, with dark joints
  on the inside faces. A sculpted or Meshy-made wall face would get closer.
- **Door look:** the kit's `Poor small door` (planks with diagonal ledges), not the strap-hinged door of artwork B1.
- **The hall's root height is a saved hand edit** 7 cm above what Sites computes since the last sculpt: a Sites run
  warns about the fit, and hoist goods without a saved edit end 7 cm off the ground. Recapture the ground and refit
  the model (which moves the floor, the waypoints and both restricted areas down), or keep the hand edit.
- **`hand-edits.json` pins two hoist crates that no longer exist** (`SM_Crate_01`, `SM_Crate_02`, replaced by the
  light `SM_Crate_B_01`): untick them in the Hand Edits window.
- **`Place Warehouse Cellar` only opens hole cells.** After shrinking or moving the cellar, close the old cells by
  hand (or run the terrain tool, which rewrites every hole).
- **The warehouse model is 57,086 triangles** (accepted by the user), over the spec's 55,000 cap, since every cellar wall became rubble
  in a larger room (16,766 for `CellarWalls`). Cheapest cut: larger stones above 2.6 m.
- **Cellar goods are about 27,000 triangles** at LOD0 (10 casks at 1,716, 3 crates at 1,336, sacks), beside a model
  of 51,110.
- **The scene instance was placed without a full Sites run** (the prefab instance set at the pinned pose, goods
  built by the Sites code): a full run has not rebuilt it yet.

## spec-area-1-warehouse-quay (2026-11-27)

- **No loot, lock, key or owner** on the tally room, its strongbox (a model), its door (`TallyDoor`, unlocked) or
  the side room. The dock gate's leaves do not move.
- **Triangles:** the 25 kit props on the quay and in the barge are 34,276 at LOD 0 against 20,566 for the new model
  parts and the gate; with them the build passes the spec's 40,000 cap. Cheapest cut: fewer casks (1,716 each).
- **No terrain run and no full Sites run** has rebuilt the quay, the second hole or the dock gate (the instances
  were placed with the scoped calls). On the next Sites run check `QuayGoods`, the gate's seat on the lane and the
  hole over the side room.
- **`hand-edits.json` pins eight parts of the old graybox dock gate**: untick them in the Hand Edits window.
- **The tally room is lit at night by the river door's unshadowed lantern** through the gable, and has no light of
  its own. The gate's fire is unshadowed too.
- **The tarp on the quay lies beside the sacks** since the user moved them; move it in the script (`quay()`), or the
  sacks back under it.
- **Played walk-through not done by the agent:** paths, capsule sweeps and the restricted boxes were checked in
  Play by script; walking the quay, the gate, the tally room and the side room with real input, and trespass with
  the guard near, are the user's.
- **The side room is 1.95 × 3.45 m**, smaller than the 3 × 4 m asked for: growing it means moving
  `SM_Rock_06 (17)` or the dock spur.
- **The other gates are still graybox**; `build_dock_gate.py` is written for this one place (flat lane, fixed
  post heights).

## From spec-chase-catch-verticality (2026-11-27)

- **Trespass chase give-up → re-chase loop.** A trespass chase that gives up (timer / 30 s cap) while the player is still
  inside the area starts no grace, so the owner re-detects them (1 s hearing fill) and chases again with a fresh bark,
  bumping `TrespassersSpotted` each pass. Already true before for "lost sight"; more visible now that an unreachable
  player (e.g. a future shut-hatch cellar) is no longer scolded through the floor. Consider a short grace or a give-up
  cooldown per area.

## spec-area-1-gang-river-house (2026-11-27)

- **Locks, loot and trespass for the smuggling route.** The hidden door, the basement, the tunnel and the side
  room's opening are open to anyone: no lock or key on `GangHouse/HiddenDoor`, no restricted area over the basement
  or the tunnel (its west end lies inside `RA_WarehouseCellar`, the warehouse guard's), no lootable stores. The
  wilderness gate's leaves are fixed open.
- **Hand edits to untick (the user's):** `GangHouse/BackDeck`, `Post_*`, `Skirt_*`, `Ramp` (17 rows, the old
  graybox) and `Barricades/NotWalkable_0`..`_4` (two of them now move the remaining barricades' volumes onto the
  wilderness gateway). Then rerun Sites and rebake.
- **Triangle budget:** the site is about 94,000 triangles against the 90,000 planned. 19 kit props are 24,280 at
  LOD 0 and six kit lanterns about 12,000: a lighter lantern, or fewer props, brings it under.
- **Editor crash on a Play-mode capture from inside the tunnel** (one occurrence, cause unknown, `cam.Render` to a
  render texture with the four always-on shadowed lanterns in range). Edit-mode captures of the same views work.
  Worth one walk through the tunnel in a build or in Play with the game camera.
- **Third-person camera in the tunnel and the stair well** was not judged by eye (the walk test moves the
  capsule only): 1.3 m between the lagging.
- **A terrain run has not exercised `GangHouseBuilder.CutBasementHole`** (nor the warehouse cellar's): after the
  next `Build Area 1 Terrain`, check the 35 cells under the gang house are open and rerun Camp Edge, Sites, rebake.
- **The gang fence starts inside two boulders** between the gate and the house's corner (panels follow the
  terrain, not rocks), and ends in the lake 1 m deep: the player can swim round it.
- **The nets do not hide the door from close by**; the balcony's roof is boards, not shingles; the rubble base is
  less mossy than the artworks.

## spec-smuggling-route-locks-and-keys (2026-11-28)

- **Gate guard's bed and chest are unowned** (`SmugglersTunnel/GateGuardBed`, `GateGuardChest` on barracks
  `Bunk_1`): set `Ownership._owner` to the gate guard's `NPCEntity` when P8 creates him, and his routine's Sleep bed.
  The Dock Guard's bed (`DockGuardBed`, his post's lean-to) has no `NpcApproach` / `NpcSleepAnchor` and no Sleep block
  either: add them with P8 if he is to sleep there by day.
- **Placeholder icons:** the three gang / warehouse keys use the quarry key's icon, the dock tally a notice's.
- **The side room's crates stand in front of the tunnel opening** (`Area1CampInterior.CellarGoods`), not against the
  east wall as the docs said: the way through passes west of them (0.85 m). Move them east at the next Sites pass if
  the side room should read as a store with a back door.
- [Done 2026-12-22, spec-area-1-garrison] **`GateGuardBed` overlaps the barracks' graybox `Wall_Back`** like `BarnGuardBed` on `Bunk_0` (the bunks stand against
  it); harmless until the barracks gets its art pass.
- **Saves from before this change reopen two locks:** `CellarDoor` and `HiddenDoor` keep their save ids, so a save made while
  they were unlocked restores them unlocked (`SaveableObject` → `Lockable.RestoreLocked`). Fine for dev saves; a save
  version / migration would matter once players have saves.
- **NPCs walk through the locked route doors:** every door leaf is out of the bake, so a path crossing one ignores the
  lock. No routine crosses them today; P10 (NPCs open doors) is the fix.

## Deferred from: spec-smuggling-discovery-triggers-and-basement-area (2026-11-28)

- **Gang basement NavMesh reaches into the tunnel:** an agent whose routine target is unreachable from the basement island
  (Brann sent there at night) walks into the tunnel and parks at about (32.7, −1.65, 51.7), in the narrow north leg the
  player must pass. Pre-existing bake; revisit with P5 / P10 (NPCs reach the basement, NPC doors).
- **`WorldFactTrigger` NearSpot is flat (XZ):** an NPC on the gang house main floor right above `Spot_SmugglingMeeting`
  passes the meeting gate. Add a vertical tolerance if P8's doorman routine puts him there at 02–03.
- ~~**Owners hear through floors:** Brann at his stash hears a walking player in the basement below and searches upstairs.~~
  Over since `spec-rocco-on-the-ramp-restricted-house` (2026-12-30): he stands on the ramp.

## Deferred from: spec-npc-door-traversal (2026-11-28)

- **The quarry cleft's Seal leaks beside its door:** after the doorway cut, a 3.9 m path still runs past `CompanyDoor`'s leaf
  through the gap between `DoorPost_R` and `Plank_4` (posts and planks are too thin for the bake). Pre-existing (before
  it the path ran straight through the leaf). Fix: a Not Walkable `NavMeshModifierVolume` along the Seal's plank line, in
  the Seal's builder, then rebake.
- Resolves two earlier entries: "NPCs walk through the locked route doors" (smuggling-route-locks-and-keys) — doorways are
  cut and links are key-gated; "Gang basement NavMesh reaches into the tunnel" (discovery-triggers) — the basement is
  reached only through key-gated links now, so a keyless NPC never enters it.
- **A crossing doesn't pause for combat:** an NPC hit or attacking while on a door link keeps being moved across (about 1 s);
  `EntityAttackStep` (`_agent.Move`) and the brain's facing can fight the crossing's facing for a few frames.
- **A body ragdolled mid-crossing stays in the doorway** (agent disabled, no warp), and the leaf closes through it.
- **`DoorNavAreas` key slots live for the play session**, not per region scene: once several regions exist, keys from
  earlier scenes keep their slots and a ninth distinct key falls back to "no NPC". Clear on region unload then.

## Deferred from: spec-place-smuggling-accomplices (2026-11-28)

- **Ketch's "wake hour" is 02, not 06:** his Sleep is split (21–02, 03–06) round the meeting, and
  `NpcRoutineSchedule.FindSleepEndHour` takes the longer block. Only daily-ration topics read it; fix it before Ketch gets one.
- **The meeting is noisy for a walking player:** Ketch now owns `RA_GangBasement` (all day), so a player who walks rather
  than sneaks in the basement at 02–03 is warned and chased, and `MeetingSeen` waits until Ketch is back on his spot. By
  day his deck spot is about 1 m from the basement's lake wall, so he can hear a walking player inside. Intended (P6), but
  the quest text should hint at sneaking.
- **A looted `Key_GangBasement` cancels the meeting silently:** take it from a knocked-out Ketch and the hidden door is a
  wall to him; he stops on the deck at 02:00 and `MeetingSeen` never fires. Same outcome as killing him (accepted), but
  nothing tells the player.
- **Edwy's bed approach is the chest's opening spot:** `GateGuardBed/NpcApproach` stands past `GateGuardChest` at the
  bunk's foot, so he gets up or lies down next to a player looting it.

## Deferred from: spec-place-warehouse-manager (2026-11-28)

- **Osgar detours through the hall on his way out of the tally room:** desk → ramp is a 19.4 m path (ramp → desk is
  9 m): after `TallyDoor` the agent's path runs about 6 m south to (18.1, 48.7) in the hall and back north to the river
  door. A NavMesh polygon quirk of the hall's bake (corners from the door link's hall end), not the spots. Visible
  twice a day (10:00, 16:00). Fix with a rebake that splits the hall's polygons, or a stand-off point by the river door.
- **Night looting the tally room keeps Osgar up:** any wake with the player in his (night) area goes to a trespass
  response, and he lies down again only after 10 s with the player out of earshot. Intended for an owner, but the
  cellar key and strongbox in that room make it the common case.

## Deferred from: spec-item-beer (2026-11-28)

- **A beer shows "Well Fed" on the HUD:** `Item_Beer` reuses the food status effect `SE_WellFed` for its heal over
  time. A drink-specific effect (own name / icon) would read better.
- **The beaten worker can be "fed" a beer:** `Choice_BeatenWorker_Feed` asks for `ReadyFood`, which a ready-to-eat
  drink satisfies. Fine if intended; otherwise give the Give rules a drink exclusion.

## Deferred from: spec-container-open-fact-required-fact (2026-11-29)

- **Gate facts are not indexed by the Quest Explorer:** `ContainerOpenFact._requiredFact` (and the existing
  `WorldFactTrigger._requiredFact`, `Ownership._legalWhile` / `_legalUntil`) are read at runtime but not listed as
  readers, so renaming or deleting e.g. `QuestFact_WarehouseInventory_Started` leaves no trace in `quest_report`. Add
  them as scene readers (loaded scenes via `AddSceneReader` / `AddSceneArrayReaders`, closed scenes in the text scan).

## Deferred from: spec-warehouse-inventory-crates-and-shipment (2026-11-29)

- ~~**The player's own goods trip `GoodsTaken`:**~~ Fixed: `ContainerInteractable._takeOnly`, set on the four crates. the crates accept puts (`ContainerInteractable` always sends
  `takeOnly = false`), and `ContainerTakeFact` matches only the inventory and the item type. Putting your own bread
  into a crate and taking it back sets `WorldFact_WarehouseInventory_GoodsTaken` (permanent), before or during the
  quest. Fix candidates: a serialized take-only option on `ContainerInteractable` for the four crates, or a
  `_requiredFact` gate on `ContainerTakeFact`.
- **One-second fill gap:** the crates are filled on the `FactSeizure` 1 s poll after the computed
  `QuestFact_WarehouseInventory_Started`, so an open in that second checks an empty crate. Gating
  `ContainerOpenFact._requiredFact` on `WorldFact_WarehouseInventory_Crate{N}Filled` instead of Started would close it
  (Filled implies Started); this is a quest design decision for `/quests:implement`.

## Deferred from: playtest feedback — quest clarity (2026-11-29)

- ~~**No toast when a quest starts:**~~ Done in spec-quest-banner (centred banner + sound for started / completed /
  failed).
- ~~**No toast when a step / part completes:**~~ Done in spec-quest-progress-toast ("<label>: n/n" or
  "<step title> — done" with the step XP).
- ~~**No toast on quest progress updates:**~~ Done in spec-quest-progress-toast (counted step parts + `progressLabel`,
  "Crates checked: 1/4").

## From spec-cook-beer-shop (2026-11-29)

- **Region re-entry restores inventories after `FactStock` / `FactSeizure` ran.** `IsLoading` covers save loads only;
  on a plain region change `SceneLoader` raises `RegionLoaded` (→ `SaveSystem.ApplyRegion` → `RestoreSlots`) one
  frame after `Start`, so a grant or seizure made in `Start` is overwritten and its done fact blocks a retry. Latent
  while StartingTown is the only gameplay region. Fix: skip `Evaluate` until the region's restore has run.
- **Saves made before spec-cook-beer-shop** keep Aldric's old stock (10 lockpicks, no beer): no beer to buy, and 20
  lockpicks once the grant runs. Start a new game, or add a one-off stock migration if old saves must keep working.

## From spec-warehouse-inventory-lie-semi-success (2026-11-29)

- **Dialogue-fact rewards pay on every set, not once.** `WorldStateManager.SetFact` raises the fact event even when
  the fact is already true, and `PlayerRewards.HandleDialoguePlayed` has no once-only guard. Today each report fact
  is set by one choice behind a memory that closes after it, so nothing pays twice; any second setter (node, signal,
  dev tool) would pay again. Fix: skip already-true facts, or remember paid rewards.
- ~~**WarehouseInventory has no fail path.**~~ Resolved 2026-11-30 by d4c82c78 (fail quests when their giver dies): failed part `KilledFact_WarehouseManager` ("Osgar is dead…"); struck 2026-12-09. With both lies now completing it, killing Osgar mid-quest leaves it Started
  for good (and the crates legal). A `KilledFact_WarehouseManager` failed part would close it.
- ~~**Osgar's Clean line names his drinking**~~ Resolved 2026-12-09 (quick wins): "without steadying my hands first". ("without a drink first"), against his writing rule. Reword, e.g.
  "without steadying my hands first".
- **Saves made before this spec** where the player lied: the quest flips from Failed to Completed silently on load and
  the 75 XP is never paid. Start a new game.

## From spec-quest-validator-outcome-rules (2026-11-29)

- ~~**V23 sees only quest-part facts and counts setters, not plays.**~~ — resolved by spec-trade-save-reward-fixes (2026-12-22): a dialogue reward
  can no longer pay twice, so the rule is gone.
- **Closed-scene `Ownership` in prefab instances is not indexed** (overrides `_legalWhile.Array.data[n]`, or the
  component inside the prefab asset). Latent: all legal lists are inline in StartingTown today.
- **V24 only knows `NPCEntity.KilledFact`.** A failed part that stands for the giver's death through another fact
  (a WorldFact set on death, another QuestFact) still gets V24.
## From spec-company-paper-lading-slips-desk (2026-11-30)

- **Generated prefabs ship lights without `UniversalAdditionalLightData`.** Rendering the scene (a camera capture is
  enough) makes URP add it as scene instance overrides on `Warehouse` (3 lights) and `GangHouse` (4 lights). Harmless,
  but noise in every scene diff and orphaned if a rebuild changes the lights' file ids. Have `WarehouseBuilder` /
  `GangHouseBuilder` (and the other prefab builders) add the component to each light.
- **Theft return takes quest items too** (`InventorySystem.HandleStolenGoodsRequested` skips `CanPlayerPart`, as for
  keys). A quest item stolen from a container and taken back by a catcher can't be returned to its container; the only
  way back is looting the catcher. Accepted for `CompanyPaper`; revisit if another quest relies on a stolen quest item.

## From spec-container-put-fact-and-area-legal-window (2026-11-30)

- **Trespass response when an area stops being restricted mid-detection** (pre-existing for hours / grace, now also
  quest-driven by the legal window): `EntityBrain.RespondToDetectedTarget` (non-combat path) finds `IsTrespassTarget()`
  false and falls through to a hostile-sight bark / Warning for up to one `targetScanInterval`. The Searching path
  (`calmTrespasser`) and the wake path already guard it. Fix: return calm when `_perception.IsTrespassing` but the area
  is no longer restricted.
- **A chase ended by the legal window opening plays `TrespassFledBarks`** ("no longer restricted" in the log), as if the
  player ran, and leaves the area's `OpenIncidentId` set. Same as an hours boundary today.
- **A trespass brawl already running doesn't stop when the window opens**, and warnings from before the window still
  count when it closes (owners at the threshold attack on sight). Check this for `RA_GangBasement` in GangNightRun's
  scene pass: a player who sides with the Company while inside the basement.

## From spec-gang-night-run-crates-and-bundle (2026-11-30)

For `/quests:implement GangNightRun` (dialogue / memories) to settle:

- **`GoodsStowed` is never re-checked.** Once set, the player can take the bundles back out (a theft, or legally in the
  same visit) and still report; `Run_Done` then ships an empty crate. Worth 0, so no gain, but Brann's line is wrong.
  A report memory gated on the crate's content would need a new fact or component.
- **The `Run_Done` seizure ships everything in `DropCrate`** (`_spareItems` empty), the player's own items included;
  `FactSeizure` has no allowlist mode.
- **Brann dying after the stow** leaves `Run_Done` unreachable (quest never completes, `Shipped` never set); the crates
  go free through his KilledFact.

## From spec-dialogue-choice-extra-facts (2026-11-30)

- **Teaching choices' `dialogueFact` is indexed as a setter but never applied** (`ApplyTeachChoice` ignores it; the
  teach drawer hides it). Pre-existing; the new `extraFacts` are already skipped for teach nodes. Skip it in
  `QuestReferenceIndex.MapDialogueSetters` too, or apply it in `ApplyTeachChoice`.
- **Dev saves made between baeebdf7 and this change** with `DialogueFact_StashOwner_Run_Accepted` true lack
  `DialogueFact_GangDoorman_Smuggling_Named`, and Ketch's topic that sets it is closed: toggle the fact in Quest Explorer
  for such a save.
- **The inspector's "+" on `ChoiceDialogueNode.choices` copies the last choice**, `extraFacts` included (folded, easy to
  miss). Unity behaviour, as for `dialogueFact` / `nextNode`.

## From spec-quest-progress-toast (2026-11-30)

- ~~**Plain toasts overlap when several show at once.**~~ Resolved 2026-12-09 (quick wins): `NotificationToast.prefab` is a fixed 40 px row (top-stretch, pivot top). `NotificationToast.prefab` has 0 px height in the
  `NotificationContainer` layout (stretch anchors, `childControlHeight` off), so toasts raised in one frame (several
  "Received: …" item rewards) draw on top of each other. Give the entry a fixed height / `LayoutElement`. Quest progress
  entries (80 px) stack correctly below them.
- ~~**Quest XP counts as a kill.**~~ Resolved 2026-12-09 (quick wins): `ApplyRewards` never counts a kill (`KillCreditTests.PlayerRewards_DialogueReward_PaysXpWithoutCountingAKill`). `PlayerRewards.ApplyRewards` defaults `countAsKill: true`, so every quest / dialogue
  reward's XP increments `XPSystem.TotalKills`. Pass `countAsKill: false` for non-kill rewards.
- **Completed / failed quest XP still shows as "Experience +N"** next to the banner — the progress toast skips ending
  evaluations. Showing the XP under the banner would explain it the same way.
- **WardensErrand step 1 counts the hand-over of the notices** (`DialogueFact_Warden_Errand_Assigned` is a step part,
  not the start fact), so the counter reads 1/5 before any delivery; labelled "Errand progress" rather than "Notices
  delivered". Moving that fact out of the step (or making it the start) would allow "Notices delivered: k/4".
- ~~**`SaveSystem.FailLoad` doesn't reseed quests**~~ — resolved by spec-trade-save-reward-fixes (2026-12-22).
- **Step rewards can pay during a region reload** (pre-existing): facts set by the region before `FinishLoad`'s reseed
  raise `StepCompleted` against the stale snapshot and `PlayerRewards` pays gold / items / stats (XP is overwritten by
  the player restore). Ignore fact changes in `QuestEventsManager` while loading, or gate `PlayerRewards`.

## From spec-pickpocket-core (2026-11-30)

- ~~**Given-back pickpocket goods go to the bystander, not the mark.** A bystander who catches the thief takes the goods
  back through the shared theft-return flow (`EntityBrain` take request), which keeps them; for `TheftKind.Pickpocket` the
  owner is the mark, so its purse / items should return to it (needs a per-instance owner ref on `TheftCommittedData`).
  The bystander then carries coin items that can be pickpocketed once more. Ask First in the spec (confront / give-back flow).~~
  Done 2026-12-01 (Valentin: give the goods back to the robbed NPC) — ledger return target, `TakeStolenGoods` split.
- **Pickpocket catches are runtime only:** a save + load wipes the 24 h repeat window (same as trespass warnings).
- **Coin stacks move one unit at a time** (`PlayerPickpocket.TakeStack` → `TryConsume` / `AddItem` per unit, each raising
  inventory / gold events). Fine for today's purses (gold is a `GoldSystem` balance); add a bulk remove if NPCs ever carry
  large `GoldItemSO` stacks.
- ~~**The mark is matched by its `NPCEntity` asset** (`EntityBrain.HandleTheftCommitted`): NPCs sharing one asset would all
  ignore each other's pickpocket incidents. Every StartingTown NPC has its own asset today.~~ Done 2026-12-01: matched by
  `TheftCommittedData.ownerObject` (per instance).

## From spec-pickpocket-consequence-notes (2026-12-01)

- **`NpcDoorUser` polls its keys every second** (Valentin: defer). Each door-using NPC scans the registered door keys
  against its inventory once a second to rebuild its NavMesh area mask. Cheap today (a few keys, small inventories, no
  allocation), but event-driven would be cleaner: a C# `Changed` event on `InventorySystem` (NPC inventories raise no
  change event; `_onInventoryChanged` is the player's shared SO channel), raised by every add / remove path (loot,
  pickpocket, give-back, dialogue hand-over, save restore), with `NpcDoorUser` refreshing its mask on it.
- **V26 doesn't scan closed scenes**: a `PickpocketPockets` entry in a scene that isn't loaded is not checked.

## From spec-pickpocket-npc-lacks-item-fact (2026-12-01)

- **Killed NPC looted bare is "not loaded" after a reload** (Valentin: defer). `PersistentID.Start` hides a killed NPC
  whose saved inventory is empty, so `NpcLacksItemFact` reads false and its note disappears. Valentin's direction:
  don't patch the fact; a quest NPC's death gets its own journal note that overrides his other notes
  (`docs/IDEAS.md` → Quests / Narrative → "Note de journal à la mort d'un NPC de quête").
- **NPC's region not loaded → `NpcLacksItemFact` false.** The note hides while the player is in another region. No
  second region exists yet. Later: remember the last value seen per NPC + item when the region unloads, or read the
  region's saved inventory.

## From spec-pickpocket-teaching-and-marks (2026-12-01)

- **One pickpocket can empty a shop's purse for good.** The coins layer takes the whole `GoldSystem` purse, which is
  also the trade purse, and shop purses never refill (now Storekeeper 200, Blacksmith 150, Cook 120, KitchenHand 40).
  After one Beginner take, that shop can't buy anything, trinkets included, until the player buys from it. Options for
  the economy pass: a daily shop-purse refill, a separate till that pickpocketing can't reach, or excluding the shops'
  purses from the coins layer.

## From spec-cook-beer-topic-hide-after-quest (2026-12-01)

- ~~**Kitchen hand's beer topic outlives a dead Osgar.**~~ Resolved 2026-12-09 (quick wins): `KilledFact_WarehouseManager` added to the invalidations. `KitchenHand/Memories/Mem_KitchenHand_Beer` ("Can I get a beer
  here?") is hidden only by `DialogueFact_WarehouseManager_Bottle_Given`, so it stays if Osgar is killed mid-quest.
  Fix: add `KilledFact_WarehouseManager` to its `invalidationConditions` (and update `KitchenHand/CLAUDE.md`), as was
  done for `Mem_Cook_Beer`.

## From spec-quest-item-key-icons (2026-12-01)

- ~~**`/items:icon-prompt` still builds a `generate_image` (OpenRouter) call**~~ Resolved 2026-12-09 (quick wins): the command outputs a `meshy_text_to_image` call. (`.claude/commands/items/icon-prompt.md`
  lines 2, 41). Icons are now made with Meshy `text_to_image` `nano-banana-pro` (`Art/UI/Items/CLAUDE.md` → *Current:
  Meshy*), and OpenRouter is ruled out. Rewrite the command's output step to a `meshy_text_to_image` call.
- ~~**`Item_Beer` has no icon**~~ Resolved 2026-12-09: `Art/UI/Items/Item_Beer_Icon.png` (watermark corner painted out), assigned. (`Data/Items/Item_Beer.asset`, `icon: {fileID: 0}`): "camp beer in a rough dark-green
  glass bottle". One Meshy icon, 9 credits.

## From spec-test-sandbox-scene (2026-12-01)

- **Sandbox spider respawn.** `EnemyRespawner` can't see deaths since corpses stay active (lootable ragdolls); a
  sandbox respawn needs its own approach (fresh instance per death + a way to clear the `KilledFact`).
- ~~**`Scripts/World/CLAUDE.md` contradicts itself on containers:**~~ Resolved 2026-12-09 (quick wins): the rule now says owned containers. line ~89 says every loot container MUST have a
  `PersistentID` + `KilledFact`, lines ~99–103 say plain containers use a scene-instance `SaveableObject._saveId`
  (the common practice). Reword line 89 to "NPC or owned containers".

## From spec-aldric-introduction-thief-reveal (2026-12-02)

- **Aldric's thief side has a single, narrow road.** `Mem_Cook_ThiefSide` needs `DialogueFact_HiddenStash_Reported`,
  which needs Tam's `DialogueFact_HiddenStash_Hint` (only from "I don't have any money for food."). Feeding Tam on the
  kind path, mocking him or his death closes the reveal, and with it all of Aldric's teaching (Dexterity, lockpicking,
  pickpocketing) and the lockpick routes of SealedPassage / SmugglersTunnel. Valentin plans more roads: each adds its
  own copy of `Mem_Cook_ThiefSide` with its fact, plus that fact on `Mem_Cook_FreeTime`'s invalidations.
- ~~**Teach at-cap line unreachable while unaffordable.**~~ Resolved 2026-12-15 (spec-tiered-stat-training-costs): a capped row costs nothing and stays pickable. A stat row's cap is checked only on apply, but the UI disables
  the row first when LP or gold are short, so a capped player without the cost never hears the at-cap line (any
  StatBased row: Aldric's Dexterity, Edric's Strength).
- ~~**Tam refers the player to a dead Aldric.**~~ Resolved 2026-12-09 (quick wins): `KilledFact_Cook` closes `Mem_BeatenWorker_StashReported`; `Mem_BeatenWorker_StashReported_AldricDead` plays the chain without the Aldric line. `Text_BeatenWorker_StashReported_2` always plays; nothing checks
  `KilledFact` of the Cook. Minor: a dead-Aldric variant or a `requiredMemory` split.

## From spec-area-1-camp-ground-pass (2026-12-02)

- ~~**Camp ground clutter (next spec, agreed with Valentin).**~~ — resolved by spec-area-1-camp-ground-clutter (2026-12-02). Small stones, pebbles and rubble at cliff feet, in the
  collapsed passage (broken stretch), on the quay shelf and in the dock gateway, plus wood chips and bark by cut wood,
  straw by goods and walls, ash and charcoal round fires. Scatter kit stones (`CastleOfEternalMists` `SM_Stone_Small_A_*`,
  `SM_Debris_*`) by the same zones and measures as `CampGroundPainter`, with its own hand-edit story.
- ~~**Ground decals.** Cart ruts on the quay shelf (G4), puddle rims, ash rings, boot prints: the 1 m alphamap can't draw
  them. Needs the URP Decal renderer feature (off today) and a few decal textures.~~ Resolved 2026-12-02 by
  `spec-area-1-camp-ground-decals.md`, with draped meshes instead: URP DBuffer decals took the GPU down (D3D12 device
  lost on the user's Radeon RX Vega), so the Decal feature stays off.
- **A terrain run moves heights by rounding.** Two `Build Area 1 Terrain` runs on the captured sculpt changed the height
  hash once (1205428661 → 368182329), then held it: the documented whole-centimetre rounding. Camp Edge and Sites then
  need a rerun even when nothing was sculpted.
- ~~**Unused broken layers in `Art/TerrainLayers/`.** `Grass`, `Dirt`, `Cobblestone.terrainlayer` point at texture GUIDs
  that don't exist (`abc0000…`). Nothing uses them; delete or repoint.~~ Resolved 2026-12-02 by
  `spec-area-1-camp-ground-follow-ups.md`: the three are deleted. `Cobblestone` was still layer 3 of
  `StartingTownTerrain_Source.asset` (repointed to `TL_Camp_Cobble`, alphamap unchanged); `Grass` was valid but unused.
- ~~**Grass lattice from above.** On open grass (dock bank) the clumps still line up on the 1 m detail grid seen from
  high up (G6). A higher detail resolution or clump meshes with more spread would hide it.~~ Resolved 2026-12-02 by
  `spec-area-1-camp-ground-follow-ups.md`: positions were already random in each cell (a finer grid wouldn't help);
  the meadow's counts are gathered into tufts with bare gaps and clump sizes vary more.
- **Camp ground beyond the two corners.** The rest of Area 1 (forest floor, quarry, fields, canteen, guard post) keeps
  the old paint and has no grass; extend `camp-ground.json` zones as those areas leave blockout.

## From spec-area-1-camp-ground-clutter (2026-12-02)

- **Anchor children keyed by sibling order.** `shelf-casks` keys repeated child names `~N` in hierarchy order; a Sites
  run that reorders `Warehouse/CellarGoods` moves captured edits onto another barrel's pieces. Key by a rounded
  position instead if edits there start to matter.
- **Inactive anchors.** Anchors are found with `GameObject.Find` (active objects only): a fire switched off in edit
  mode loses its pieces and their captured edits at the next capture.
- **`CampGroundEdits.Save` is not atomic** (delete, then move), the same defect fixed in `CampClutterEdits.Save` with
  `File.Replace`: a failure between the two leaves no `camp-ground-edits.bin`.
- **No scene-side tests for the clutter.** The refusals (uncaptured edits, out of step, loose objects, duplicate root),
  the zone / cover / hole filters and `AnchorTargets` are checked by hand only; they need a test scene with a terrain.
- **Frame cost not profiled in Play.** Only edit-mode `Camera.Render` timings (well under 1 ms, noisy).

## From spec-area-1-camp-ground-decals (2026-12-03)

- **Decals against the drawn terrain.** Vertices sit 3 cm over `SampleHeight`, but the terrain is drawn simplified with
  distance (`heightmapPixelError` 5): far decals can sink into it or float in patches. None showed in G1/G4/G5. Fix if
  seen: a larger lift past some distance, or a lower pixel error in the camp.
- **Doubled alpha where strip pieces overlap at a bend.** A piece reaches past the corner by half-width × tan(half the
  turn) (≤ 0.5 m) and the two overlapping pieces both blend there: a slightly darker wedge on sharp bends of the gate
  path. Clip each piece at the bisector if it shows.
- **No scene-side tests for the placer** (window and hole clipping, duplicate root, empty decal skip, LOD cull height):
  checked by hand only; they need a test scene with a terrain.

## From spec-sword-combo-mocap-fit (2026-12-03)

- **Late sword press restarts at hit 1.** The combo windows close at 0.80 s (hits 1–2) so the seams hold; a press between
  0.80 s and the exit (1.13 / 1.25 s) takes the recovery-restart path. Widening the window to ~0.95 s would chain it at
  the cost of an estimated 5–7 cm of foot slide on those late presses (not measured). User's call on feel.
- **Other weapons under the 0.20 s combo blend and Foot IK were not measured**: axe, two-hander (its window rule in
  `Combat/CLAUDE.md` is still argued with 0.42 s), bow, and transitions between Foot-IK states and the others (sneak,
  dodge, stagger, knockdown: a 5–14 cm foot correction blending in or out).
- **Unarmed NPC steps** (`CombatConfig`: 0.40 + 0.37 + 0.48 = 1.25 m) were tuned to the 1.22 m chain; the player's unarmed
  chain is 1.34 m with the 0.20 s blend.
- **Sword matrix rows not play-measured:** kite shield and finisher clearance (the round shield's box is crossed 0.12 s
  into hit 2, measured with the old hand mount), cancels on each step, a sword NPC's path. An NPC's single hit stays 0.51 m ahead (player: 0.25 m).
- **Exit transitions still carry the old clips' numbers**: each sword exit blend ends ~0.1 s past the clip's last frame
  (held pose). Harmless; retune with the exit times if the clips change again.
- **`mixamo_motion_fit.py`**: the knee hint is the source thigh direction (could flip on a near-straight leg moved far),
  under-reach (target closer than the leg can fold) is not reported, the planted-hips weight is noisy for a source with
  almost no lean. None triggered by the three sword configs.


## From spec-sword-drawn-animation-polish (2026-12-03)

- **Sword chain slide not re-measured in play after the idle change** — the new idle's frame 0 matches the old one and hit
  1's start to 0.01 cm, so the chain start / exit slide was not re-run with `sword_combo_play_measure.cs`.
- ~~Shield low ready targets, shield turning outward, axe keeps the old arm~~: refitted and restated under
  spec-shield-offhand-blocking above (spec-shield-grip-categories).
- **Leg step review leftovers (not played):** the step's exit is measured on the clip alone, not through the 0.9 exit +
  0.12 s blend; `WeaponSwitchStepBaker.Pose.Read` undoes only the root XZ / orientation import settings (not Y on feet,
  offsets or level), fine for today's two idles.
- **Sword run back / walk back / three strafes** keep 12–21° of left / right foot yaw difference: the mocap's own footwork.
- **`Tools/Blender/mixamo_rest_avatar.cs`** has a placeholder `tables` path to set before a run.

## Follow-up specs from spec-combat-sound-sync (2026-12-04, combat feel)

Split out of the combat-feel request; run them in this order, each as its own `gds-quick-dev` spec.

1. [Done: spec-hit-stop-camera-impulse] **Hit-stop + camera impulse** — freeze the attacker's and victim's Animators (~50–100 ms, `Animator.speed` ≈ 0) on
   every hit involving the player: the player lands a hit (strongest; finisher / stagger / kill stronger still), the
   player takes a hit, a block or perfect block. NPC vs NPC: none. Add a Cinemachine Impulse on the same events (small
   on a landed hit, bigger on a hit taken or a block). Not a global `Time.timeScale` slow-mo. Must fix: the attack
   stall watchdog and the scripted `PlayerAttackStep` / `EntityAttackStep` run on scaled time (see the
   "Stall watchdog vs `Animator.speed`" and lunge entries above).
2. [Done: spec-combat-hit-effects] **Hit effects** — blood / flesh puff at the hit point on `NotBlocked`, sparks on a block / perfect block (pooled VFX,
   raised like the SFX at the hit point).
3. [Done: spec-perfect-parry-moment] **Perfect-parry moment** — a longer hit-stop, the ring sound (`Cue_PerfectBlock`, clips still to generate), a short
   global slow-mo (~0.3 s at ~0.3×, unscaled-time restore), maybe a flash. The one place a `timeScale` change belongs.

## From spec-perfect-parry-moment (2026-12-04)

- **Block sound by gear (next spec, user-requested)** — `Cue_Block` is one cue for every block (still no clips). Split it
  by the blocker's gear: steel weapon (metal on metal), wooden shield (Round / Kite: wood knock), unarmed forearm (dull
  thud). `CombatAudioSO.ForHit` needs the blocker's gear (`IBlockGear` / shield in hand) like the hit effect's Sparks vs
  Thud. Prompts: the metal one is in `Art/Sounds/CLAUDE.md` (`Block` row); write the wood and fist rows, Valentin
  generates, then trim (`Tools/Audio/Trim Clip Onsets`) and wire. Decide whether a perfect block also varies by gear.
- **Slow-mo audio** — SFX keep normal pitch during the parry slow-mo. A short pitch / low-pass dip on the SFX mixer group
  (unscaled, owned by `ParrySlowMotion`) would sell it more, if the moment still reads light in play.
- **Colour drain at low health (user idea)** — desaturate the screen as the player's health drops low (e.g. below
  25–30 %), eased in and out, as a danger cue. A desaturation was tried on the perfect parry and removed (kept the
  vignette only). Reuse the pattern: a global Volume on the Player (ColorAdjustments saturation, maybe a red-tinted
  vignette) whose weight follows a pure health → weight curve; priority below or above the parry pulse to decide.
  Values in a config SO; read health through the existing health-changed channel, not by polling.
- **NPC brain timers in a long slow-mo** — fine at 0.4 s. A longer or more frequent slow-mo (e.g. a skill) would need a
  look at the scaled-time timers listed in `Scripts/Combat/CLAUDE.md` → Perfect parry.

## From spec-combat-hit-effects (2026-12-04, scoped out with the user)

- [Done: spec-damage-type-defense — same formula, per-type values, all uniform for now] **Damage types in armour / defence / damage maths (next spec, user-requested)** — `DamageType` (Blunt / Slash / Pierce)
  exists on `WeaponArchetypeSO`, `WeaponHitbox` and arrows but only shapes the hit effect. Armour (`ArmorSO`, shields,
  `Entity.Armor`), `DamageMath.Mitigate` and the defence stat should resist / take each type differently.
- **Blood on the blade** — a sword that lands slash hits gets stained (material blend on the `_Visual`), cleaned on
  sheathe or over time. Needs a weapon shader / material property and per-weapon state.
- **Heavier hit-stop for fists** — a per-damage-type multiplier on the `HitStopConfig` durations (impact weapons freeze
  longer). The contact already carries `DamageType`; `CombatImpact` would need it too.
- **Block sparks spawn on the defender's hurtbox** (review) — the contact point is the closest point on the blocker's
  body, not on the blade / shield that blocked. Expose a block point on `IBlockGear` (shield or weapon `Drawn`) if the
  sparks read wrong in play.
- **Player's long bow hits are culled** (review) — `HitEffectSetSO.cullDistance` 40 m from the camera; arrows reach
  ~200 m. Skip the cull for the player's own shots if hit confirmation at range is wanted.
- **Damage-type tuning** — two-handed is Slash for now; spears (likely two-handed) would be Pierce, so the two-handed
  family may split into its own archetypes. Per-weapon override (`WeaponSO`) if one family mixes types.

## From spec-combat-sound-sync (2026-12-04 review)

- ~~**Per-cue cooldown is global, not per emitter** (`SfxPlayer` / `SoundCuePicker`) — with NPC grunts (`Cue_NpcHurt`, 0.1 s), a
  grunt from an NPC fight elsewhere within 25 m can swallow the grunt of the NPC the player just hit, and one sweep through
  two NPCs grunts once. Key the cooldown on (cue, emitter) — needs an emitter id in `SfxRequest`.~~ Done 2026-12-19 (spec-npc-swing-whooshes).
- **Trimmer decodes through `defaultSampleSettings` only** — a Standalone platform override (Vorbis) or Optimize sample rate on
  a source would decode lossy / resampled audio, and `loadInBackground` on would make `GetData` read before the load. No
  current source has either; switch the platform override too if one appears.
- **Listening pass not done in the session** — `SwingLight_4` (0.14 s, ends on its peak) is still in `Cue_SwingLight` /
  `Cue_UnarmedSwing`; `Sheathe_1/2` peak at 0.02 (near-silent). Regenerate or drop after the user listens.

## From spec-hit-stop-camera-impulse (2026-12-04 review)

- **NPC brain facing turns a frozen NPC** — `HitStopBody` zeroes the agent velocity only; `EntityBrain` facing / `FaceTarget`
  keeps rotating the transform with raw `Time.deltaTime` during a freeze (≤ 0.2 s). Scale the brain's turn by
  `HitStopBody.TimeFactor` if it reads as a slide in play.
- **Other player timers on scaled time** — perfect-block window (`PlayerCombat._perfectBlockWindowTimer`), execute watchdog
  (`PlayerExecution._elapsed`), weapon-switch and bow-nock watchdogs keep running during a freeze. Margins are 0.5–2.5 s, so
  only a burst of hits (≈ 6 during an execute stomp) could trip one. Move them to `AttackClock` / `TimeFactor` if seen.
  [Perfect-block window done in spec-perfect-parry-moment: counts down × `TimeFactor`.]
- **Arrows have no hit-stop** — out of scope by decision (melee only). If wanted: victim-only freeze + the hit-taken kick.
- **Attack-speed stat** — the hit-stop clock covers freezes only; an Animator speed ≠ 1 from a stat would still desync the
  scripted steps (`AttackStep` on seconds) and the watchdog. Use normalized clip time then.

## From spec-damage-type-defense (2026-12-04 review)

- **Weapon without an archetype hits as Blunt.** `PlayerCombat` / `NpcArmament.ApplyMode` set the hitbox `DamageType` from
  `WeaponSO.archetype`; a null archetype keeps the hitbox's serialized default (Blunt) or the previous weapon's type. It
  only shaped the hit effect before; it now picks the defence the blow meets. No shipped weapon lacks an archetype —
  warn or fall back explicitly if one ever does.
- **`StatType.Defense` reads the lowest type.** `PlayerStats.GetStat(Defense)` = `Defense.Lowest`, which feeds stat
  requirements, `StatFact` and dialogue conditions. No data uses it today; once armour types differ, decide whether a
  "Defense ≥ N" gate should check one type, the lowest, or be retired.

## From spec-in-engine-look-foundation (2026-12-04)

- **Camp path and grass read as the same grey.** The greyscale check (`Tools/Rendering/Greyscale Check`) on the worker
  lane shows huts and fences well apart from the ground, but the dirt path and the grass beside it at almost the same
  value, so the way through does not read in values (ART_DIRECTION → In-Engine Look → Readable values). Fix it in the
  ground (path texture lighter / grass darker) during the area's ground pass, not in the grade. Measured with the first build of the
  tool, which also reset contrast to 0 (fixed in review): recheck once with the fixed toggle before the ground pass.
- **Doors can't be judged yet.** The graybox huts have no doors that differ from their walls; rerun the greyscale check
  when the huts get their final doors.
- **Cellar exposure is a workaround.** Ambient light is global, so the warehouse cellar still gets sky ambient by day;
  `Look_WarehouseCellar` darkens the whole view (Post Exposure −1). It reads right with the lanterns, but every new dark
  interior needs its own local Volume until baked occlusion / GI (research rec 6).
- **Cellar Volume follows the camera, not the player.** The Player camera's Volume trigger is the camera itself, so
  with `blendDistance` 1.2 m the cellar's −1 exposure reaches a camera less than ~1 m above the warehouse hall floor or
  just outside the dock door, and the blend happens where the camera (3–4 m behind the player) crosses the boxes. Not
  seen in the approved captures; if it shows in play, set the camera's Volume trigger to the player or shrink the boxes.

## From user note (2026-12-05) — trespass scold follow-up

- [Resolved in spec-trespass-owner-watch-after-scold: the catcher goes KeepingWatch — follows / faces, released on leaving, gives up when lost, reacts at once when the grace ends in sight] **Owner keeps watch after a trespass scold.** Today the owner who scolds a trespasser (`RespondToTrespasser` →
  Pursuing / `TheftKind.Trespass`, scold dialogue, `area.StartGrace(trespassGraceDuration)` on close) ends the pursuit
  and goes back to its routine right after the scold. Wanted: after the scold the owner stays on the player — follows
  them and tries to keep them in sight — until either the player leaves the restricted area (→ resume routine, like
  `ShouldStopTrespassChase` today) or the grace period runs out with the player still inside (→ next scold, or the
  brawl once `area.ShouldFightTrespasser` is met by the area's `_warningsBeforeFight`). Points to settle in the spec:
  a "watching" state (follow distance, face the player, lose-sight behaviour — re-search or give up), whether the
  grace expiry triggers the next catch directly instead of waiting for the meter to refill, how several owners of
  the same area share the watch (open incident), and interaction with the routine / sleep / hours window ending.
  See `Scripts/AI/PERCEPTION.md` → Trespass.

## From user note (2026-12-05) — door focus stolen by interactables behind it

- ~~**A closed door doesn't block focus on what is behind it.**~~ Done 2026-12-09 in
  spec-closed-door-blocks-focus (closed `DoorInteractable` leaves occlude both scans; containers left out on
  purpose). Looking at a closed door, the focus can jump to an
  interactable just behind it (item pickup, NPC talk…), so the player struggles to get the door's "Open" prompt.
  Notable at the docks warehouse manager's room door. Likely cause (to confirm): `InteractionSystem`'s sphere cast
  on `_raycastMask` collects every candidate in reach and keeps the smallest angle to the screen-centre ray, and the
  occlusion probe only uses `_occlusionMask` (Default) — Interactable-layer objects, closed doors included, never
  occlude others (`Scripts/World/INTERACTION.md` → Occlusion). Wanted: when the player looks at a closed door, only
  the door can be focused — the door stops the scan (e.g. a closed door occludes candidates behind it, or the
  occlusion probe also treats closed `DoorInteractable` colliders as blockers, ignoring the candidate itself). An
  open door should not block. Check the name-tag cast too, and containers in the same situation.

## From spec-closed-door-blocks-focus (2026-12-09 review)

- **A probe that starts inside a shut leaf ignores it.** `DoorInteractable.ToggleOpen` and the NPC restore (after
  `maxWait`) swing the leaf shut with no clearance check; a player standing in the doorway then has the probe origin
  inside the leaf's collider, and `RaycastNonAlloc` doesn't report colliders it starts inside, so what lies behind is
  focusable again from that spot. Rare; fix with a clearance check before closing, or an overlap test at the origin.
- **The opening swing hides nothing.** `IsOpen` turns true when the swing starts, so for `_openDuration` (0.5 s) the
  still-closed leaf no longer occludes. Accepted by the spec; use the leaf's angle if focus jumping during the swing
  shows in play.

## From spec-area-1-design-quarry-road-wilds (2026-12-09)

- **Road safety not play-tested.** No detection run was made along the quarry road; the nearest real enemy is the
  mouth spider, 77 m away. Test once wolves and rats are real prefabs.
- ~~**The scarp face can be jump-climbed** (6 s at z −100). If the chimney must be the only way up, add collider caps
  (`Climbability`).~~ -- the face resolved by spec-player-steep-slope-slide (2026-12-26). The boulders of the cave mouth are still footholds
  (jumps reach y 17), and the scarp's top can be walked to from about (112, −77).
- **Knoll 2 spills west** to x ≈ 45 (up to 4.7 m), a metre short of the farm's edge: shrink its radius in `wilds.json`
  if the farm grows east.
- **Chimney opening:** jagged hole edge and flat curb tops show on the scarp top; the cave has no light or look volume.
- **Not placed:** harvestables; wolves, rats and the brood mother are `Enemies/WildsMarkers` capsules.
- **Concept paintings** (4 views, 36 Meshy credits) were agreed in principle and not made.
- **`camp-ground-edits.bin` check tripped once** on a terrain run after a manual alphamap restore outside the painter's
  window; the window was put back from the file's stored rules and edits. Leave the window to the painter.

## From spec-trespass-owner-watch-after-scold (2026-12-09 review)

- [Resolved 2026-12-09: the watcher holds the grace while the cursor is unlocked; the full grace starts at the close] **Grace runs during a dialogue opened mid-watch.** The watcher waits while the cursor is unlocked (dialogue, trade, inventory), but the area's grace keeps running (the spec forbids the watcher extending it). A long talk inside the area lets other owners detect and chase the player mid-conversation, and the watcher responds (brawl if warned enough) on the first tick after the close. Consider `HoldGrace` while a dialogue with this very watcher is open.
- **Endless scold loop with passive owners.** An owner that can't brawl (passive, no attacker) or an area whose warnings expire before its threshold never escalates: scold → watch → grace ends in sight → chase → scold, every ~15 s, as long as the player stays. It existed before through re-detection; the watch makes it tighter. Needs an escalation for non-fighters (call a guard, a fixed number of scolds, a bark-only warning).

## From spec-area-1-design-cave-stream (2026-12-09 review)

- **Stream banks steeper than the brief's 30°.** `StreamHeight` eases every bank over a fixed `bank` (3 m), so a deep
  cut gives a steep bank: 44–55° on the stretch (101, −66) → (96, −36), 47–49° at the lake end, 31–37° elsewhere
  (the scarp side is the scarp face). Fix: scale the bank run with the cut (run ≥ 2.6 × cut for 30°), then rerun the
  tools and the bed walk.
- **Mouth fill on a cell straddling the vault's edge** takes the highest ray hit as its bottom, so the lower part of
  such a cell could stay open. None shows with today's data (all six cells sit over the vault).
- ~~**Footbridge:** built once per stream (one stream today), and its deck rises above bed + 0.25 m where the water is
  deeper than 0.2 m, so moving it near a pool would block the bed walk.~~ Superseded 2026-12-10 by the trestle bridge
  (spec-area-1-wilds-stream): it blocks the bed on purpose, the walk goes round its west end.
- **A partial optional block** (`shell` or `block` missing a key, a stream without `depth`, a `ford` without `grade`)
  fails the whole `wilds.json`, not just that block; a wrong bed count only skips the stream.
- **Cave channel water sits 0.3 m under the stream's water at the mouth** (7.5 vs 7.8): fine in graybox, match them
  in the water pass.
- **Without a `cave` block** in `wilds.json`, Sites builds neither the wilds sites nor the stream's water, ford and
  footbridge, while the terrain run still carves the stream.
- **Mouth:** the fill columns read as stepped blocks over the arch (C5); the cave has no light or look volume yet;
  night exteriors of the wilds are near black. All for the `cave` and `cave-stream` site passes.

## Spider cave (spec-area-1-spider-cave, 2026-12-10)

- **Slot light is constant:** it glows at night. Tie it to the clock (a day counterpart of `ClockNightLight`).
- **The chamber has no daylight from the mouth** and is dim at noon in Play; the room and the alcove are black
  without a torch. Decide the cave's light with the torch item.
- **Mouth:** seven pack boulders stacked up the face hide the fill columns; no moss or ferns. Wants a rock piece
  made for the hole, or a lower terrain hole.
- **Look left rough:** square breach, faceted drums, plain egg sacs, faint webs, no chips or damp runs on the cut stone.
- **Budget:** 136k of 150k triangles, 100k of them in 14 pack rocks at LOD0 (they have five LODs).
- **No Play walk** was done; the edit-mode harness covered the routes and the held-jump climbs.
- Brood mother, loot in the room, sound: later specs.
- **From the review, not patched:**
  - `FindMeshes` checks names only: a model and a parts file a run apart (triangles, material slots, shell position)
    build without a word; `CaveTests` allows 20% fewer triangles because the joints' zero-area rim quads are emitted
    then dropped by the importer (skip them in `panel_face`, then assert equality).
  - `FitPack` accepts a flat target and hides only the first mesh; a failed fit logs nothing; the hidden blob still
    casts a second shadow beside the pack rock's.
  - A scene saved with the pack opens without it as missing `Pack` prefabs and shadow-only blobs.
  - `Retile` makes new meshes on every Sites run and scan (editor memory until the scene reloads).
  - The script's rerun cleanup relies on the `CaveBuild` collection: a run that raises midway, or one started from
    the saved `.blend`, leaves names taken.
  - `BLOCK_BACK`, the block's top and width clamp, and both tile sizes are written in the script and again in C#.
  - Rock blobs orient faces from the piece origin, not the rock's centre (only drawn without the pack).
  - `CaveTests` check the stub and gallery from constants and box colliders, not from piece tops or the vault.
  - A piece switched off by hand comes back on a Sites run (hand edits keep transforms and removals only): delete it.
  - Dead code in the script (`cones_object`'s unused `centre` / `axis`, `flat_bottom`, `Builder.objects`).

## From spec-area-1-wilds-stream (2026-12-10)

- **Cart ruts and gravel at the ford's approaches** (artworks S4, S5): not built. The camp ground tools own decals and
  no zone covers the stream; needs a zone or a wilds decal route.
- **Ferns are sparse and small from eye height** (one eagle fern per 3.5 m of bank, a tall one per 9 m): the artworks
  show a band. More would break the 50,000 triangle budget (48,958 today) unless the rocks get lighter.
- ~~**The cascade is one white ribbon**~~ (2026-12-22, spec-stream-cascade-look: the water has ledges; the ground under it is still a ramp), not the artwork's four or five rock steps split by wet rocks: the terrain rule
  gives an even slope there. Needs steps in the rule, or modelled ledges.
- **The bed strip and rocks are seated at build time**: a terrain change needs a Sites run after it.
- **Sound, wading splashes** (out of scope, later specs). The cave channel's water still sits a little under the
  stream's at the mouth (see the cave-stream entry above).
- **No Play walk as the player** was done by Claude: the walks were proven with the edit-mode harness and NavMesh paths.

## From spec-area-1-wilds-lake-shore (2026-12-10)

- **Who fishes at the cove and when:** Guard Harl, 21:00 to midnight, as a hobby (user, 2026-12-24; to build with
  `docs/World/Quests/WhatHarlTook.md`). Fishing is legal for now (user, 2026-12-23). The shelf's middle
  shows from the fort tower's top; if the spot becomes illegal, close that with a rock spur or trees on the shelf's
  west lip (it narrows the cove's opening onto the inlet). Fishing gameplay, NPCs, sound: later specs.
- **The standing stones are plain**: no moss cap or algae band (artworks B1, B6), one inscription band. They are
  placeholders for the open ancient direction.
- **Row stone 1 hides behind the stele** from the gang house balcony's exact eye.
- **Banks are bare terrain**: no undercut earth with roots (B2), no pebbles under the shallows beyond the paint band.
- **The simple walker catches on the footbridge's deck end** at about (100.7, 0.1, −18.4) when a walk starts at that
  NavMesh corner (`Deck_Walk`, from the stream build); another route over it passed.
- **The inlet has no NavMesh** (wading only): an NPC cannot cross the mouth, it goes round by the footbridge.
- **`BuildShore` rock lean** assumes the pack prefab has bounds (a prefab without a renderer gives a zero reach).
  `LakeShoreTests` keeps its own rise height (1.1) in its test data.
- **No Play walk as the player** was done by Claude: the walks were proven with the edit-mode harness and NavMesh paths.

## From spec-faction-2-relationship-tiers-from-standing (2026-12-11 review)

Friendly-tier rules were written when only Tam was Friendly. Membership (story 7) makes every member of a faction
Friendly, so settle these before a join ships:

- **Kill credit from any Friendly NPC** — `KillCredit` credits the player with kill / knockout XP for a kill by any
  Friendly NPC, with no distance or assist check: a member's faction killing a spider across the map pays the player.
  Limit it to an NPC assisting the player (or in range of them). *Done by story 7 (spec-faction-7-join-the-company): a Friendly kill credits
  the player only within `CombatConfigSO.friendlyAssistRange` of them (`KillCredit.FriendlyInRange`).*
- **Members let pickpockets go** — a Friendly NPC catching the player pickpocketing glares and lets it go
  (`EntityBrain` ~1357), and Friendly colleagues stay out of a fight between their colleague and the player
  (`FindMemberOpponent`): a member can rob or brawl fellow members with no group response. *Pickpocket half done by
  story 7: only an NPC Friendly through its own override lets it go (`PlayerRelationship.IsFriendlyByOverride`). The
  brawl half (`FindMemberOpponent`) kept deferred by story 7: no member brawl content yet.*
- **Friendly assist in a brawl the player started** — `TryAssistPlayer` joins any fight where an NPC fights the player,
  including a worker hitting back after the player punched them: members gang up on the innocent. *Kept deferred by
  story 7: needs a "who started it" record the brawl code doesn't keep.*
- **Sub-faction standing** — `PlayerRelationship` reads the exact faction's standing: Hostile with parent P leaves its
  sub-faction S at its own (Neutral) standing, and a sub-faction outside the catalog under a listed parent keeps its
  lists. Decide whether a sub-faction inherits the parent's Hostile when sub-faction content arrives.

## From spec-faction-4-shunned-behavior (2026-12-11 review)

- **Hostile service faction still serves** — `ShunnedRules.ShunningFaction` only matches Shunned, and NPC hostility
  (`PlayerRelationship`) reads the combat faction only: an NPC whose *service* faction is Hostile with the player (combat
  faction `Faction_Neutral`) talks, trades and shows every topic, and its restricted areas keep their legal window.
  Decide whether a Hostile service faction counts as Shunned for service (not hostility) once a service NPC exists.
- **Owner legal windows inside a shunned area** — the area's legal window closes while its faction shuns the player, but
  `Ownership._legalWhile` / `_legalUntil` on containers and doors inside it stay open (Ownership was Ask First): the
  player trespasses yet takes the owner's goods legally. Close them too when Company areas get legal windows. *Done by story 9 (spec-faction-9-close-slice-1): `Ownership` ignores its legal window while the owner NPC's combat or service faction shuns the player.*
- **Shunned UI hints** — rows that lead to a refused shop keep the `[Trade]` tag, and a teach node in a kept topic still
  teaches. Story 6 (UI) should tag / dim them; decide whether trainers refuse while shunned. *Kept deferred by story 6
  (spec-faction-6-faction-screen-and-stats-line): dialogue UI, not the Faction screen.*
- **Escape during the brush-off line** — with kept topics the line plays as a normal text node, so Escape doesn't close
  it (it does in the no-topic case, a forced line). Harmless; align when dialogue input is next touched.
- **Held-back openers can go stale** — an opener skipped while shunned stays pending with no expiry and plays when the
  shun lifts, possibly long after its moment. Give such openers an expiry if one turns up in content.

## From spec-faction-5-witnessed-murder-and-fine (2026-12-11 review)

- **The fine can be looted back** — `PayChoiceGold` puts the fine into the authority NPC's inventory as coins. Pay Voss,
  knock him out unseen, loot it back: the fine costs nothing. Any paid choice has this; decide whether fines should leave
  the world (or go to a Company chest) when the fine is tuned.
- **Witnesses ignore the faction hierarchy** — `MurderRules.WitnessedFactions` matches factions exactly: a parent-faction
  guard seeing the murder of a sub-faction member (or the reverse) offends nobody. Decide when sub-faction content exists.
- **Fines pile up under a Hostile base standing** — `RecordWitnessedMurder` sets earned Shunned and grows the count even
  when the base standing is Hostile (masked, unpayable: no dialogue). Reachable only through a victim's service faction
  (knockouts need non-hostile combat factions). Decide with the deferred "Hostile service faction still serves" item.
- **Earned Shunned from a quest outcome would be payable** — the fine topic and `PayFine` read the earned-Shunned flag, not
  the murder count, so a future act that sets earned Shunned for another reason could be bought off for the base fine (and
  Voss's text speaks of a dead Company man). No such act exists yet; gate on `unpaidMurders > 0` if one is added.
- **A second fine shows the pay choice as seen** — the repeatable fine topic and its "I'll pay the fine." choice keep their
  seen (dimmed) state after the first payment. Story 6 (UI) or a per-choice "repeatable" flag. *Kept deferred by story 6:
  needs a per-choice flag in the dialogue system.*
- **Murder witness rows only code-checked** — witness fighting / asleep / no line of sight / fellow member / service
  faction were verified by reading `WouldWitnessMurder`, not played; the play check covered witnessed → shunned → pay.

## From spec-faction-6-faction-screen-and-stats-line (2026-12-11 review)

- **The fix names a dead authority** — the Faction screen says "Pay the fine (Ng) to {authority}" even when that NPC is
  dead (the murder may have been of Voss himself), and story 5 gives no fallback. Show "No one will take your fine."
  once the screen can read the authority's death, or decide a fallback authority. *Done by story 7 (spec-faction-7-join-the-company):
  `PlayerFactionState.IsAuthorityDead` → "No one will take your fine."*
- **An undiscovered faction can shun the player** — a witnessed murder of an undiscovered faction's member (or a Hostile
  base) leaves its card at "? ? ?": the player is brushed off with no cause or fix. Discovery is only known / reveal fact /
  joined; author a reveal fact on every faction whose NPCs the player can meet, or count an earned standing as discovery.
  *Resolved for the Company by story 7 (`knownFromStart`). Done for every faction by story 8
  (spec-faction-8-join-the-crew): an earned Shunned or act-set Hostile latches discovery (`discoveredByStanding`), and the
  gang has four reveal facts.*

## From spec-faction-7-join-the-company (2026-12-11 review)

- **A failed gate quest shuts the Company for good** — the audience needs `ManagersBottle`, `WarehouseInventory`,
  `WarehouseCellar` and `TitheBarnShortfall` completed; each can fail (Osgar, the Barn Guard, Pell or Voss killed), and
  the audience is the only Company join. No log entry or line tells the player. Decide a second way in (or a failure
  line) when the Company's later ranks are designed. *Done by story 9: a failed gate quest fails `CompanyAudience`, and Voss says so once (`Mem_Warden_AudienceClosed`). Still no second way in.*
- ~~**An unoffered join quest shows as Failed**~~ *Done 2026-12-11: the Failed tab lists only started quests.* — `QuestSO.IsFailed` ignores `IsStarted`, and `QuestListPanelUI` lists a
  failed quest unless its chain is closed: killing Voss on day 1 shows "A Place in the Company" in the Failed tab.
  `WardensErrand` / `WarehouseCellar` / `SmugglersTunnel` do the same. Hide never-started failed quests if it reads wrong. *Story 8: `CrewLedger` does the same when Brann dies first.*
- **`WarehouseCellar` completes without being taken** — `IsCompleted` has no started check, and the cellar-end trigger
  completes it from the gang tunnel or a picked lock, which also satisfies the Company gate. Pre-existing.
- **Joining after Voss dies mid-dialogue** — nothing closes a dialogue when its NPC dies, and `TryJoin` doesn't check
  the authority: "I'll serve." still joins and pays the armor. Pre-existing dialogue behaviour. *Story 8: same with Brann's "Write it."*
- **More Friendly-tier rules apply to every member** — `EntityBrain.TryFriendlyWarn` (first hit = a warning and a grace
  window) and `TryStartLooting` (a Friendly NPC never robs a knocked-out player) still read the tier, so every Company
  NPC applies Tam's leniency to a member. Settle with the two brawl items above.
- **Friendly credit is measured from the player** — a Friendly guard that chased an enemy (or an archer shooting) more
  than `friendlyAssistRange` from the player earns them nothing (assist only). By design in story 7; revisit if it reads wrong. *Dropped by story 9 triage (2026-12-11): works as designed.*

## From spec-faction-8-join-the-crew (2026-12-11)

- **A gang member can still report the tunnel to Voss** — joining the gang before `SmugglersTunnel` ends leaves Voss's
  report choices open. Reporting seizes Brann's goods and the betrayal facts close Brann's topics, but the player stays a
  Carrier. Decide whether a report expels (a `Leave` act on Voss's report choices) or is hidden from gang members (a
  membership condition on the choices). User decision 2026-12-11: deferred. *Done by story 9: `FactionMemberFact_Gang` hides Voss's two report choices and Brann's "I'm with the Warden." from a Carrier.*
- **Former members can't cross over** — the exclusive join closes the rival's join chain for good (engine rule); an
  expelled Company man keeps Brann's work (live member fact) but never the ledger, and the reverse. Re-admission is
  authored content for later ranks / switch offers.
- **A gang quest failed by Company membership un-fails on leaving** (review) — the member fact is live: an expelled
  Company man sees `CompanyPaper` / `GatePayment` / `GangNightRun` go from Failed back to Started, with no event (events
  only raise false → true) and the failed entry gone. Accepted by the spec (offers come back); no story beat covers it. *Done by story 9: latched by the stored `DialogueFact_Warden_Audience_Joined` beside the member fact; an expelled runner never gets Brann's work back.*
- **The gang basement stays legal for a Company member** (review) — `RA_GangBasement`, `GangRun/RunCrate` and `GangRun/DropCrate` legal windows
  (StartingTown scene, `_legalUntil`) list the SmugglersTunnel betrayal facts, not `FactionMemberFact_Company`: a runner who
  joins the Company mid-run keeps legal basement / crate access while Brann's topics and the quest close. Story 8 changed
  no scene; add the member fact to both `_legalUntil` lists if it matters. *Done by story 9: `DialogueFact_Warden_Audience_Joined` added to the three `_legalUntil` lists.*
- **Pre-existing failing EditMode tests** — `LakeShoreTests.Inlet_OnlyCuts_WidensAndDeepensTowardTheLake` and
  `Shore_ShapesTheBank_AndLeavesTheRestAlone` failed in the story-8 full run, with no lake-shore code or test changed since
  `8569a7a3`; unrelated to factions.

## From spec-faction-9-close-slice-1 (2026-12-11)

- **Success signal verified** in Core before the story: both runs (Company join, then a fresh gang join), F5 / F9 at the
  joined, shunned and paid states. No failure; the story closed the triaged deferred items.
- **Gang NPCs fight for the gang** (found by that check, done in story 9): Brann and Ketch were `Faction_Neutral` fighters
  serving the gang, so a Carrier never had Friendly gang NPCs (CAP-4). Their combat faction is now `Faction_Gang`. Mutual
  defense is unchanged (neither `Faction_Neutral` nor `Faction_Gang` defends its members, no aid group). Side effect on
  friendly assist: a worker Friendly to the player no longer skips Brann / Ketch as "same faction" when they fight the
  player, and Brann / Ketch, Friendly to a Carrier, can assist against a worker (`EntityBrain` assist scan).
- **Friendly leniency now reaches a Carrier's crimes against the gang** (review, story 9): a Carrier is Friendly to Brann
  and Ketch, so the Friendly rules apply as they do for a runner and the Company: no loot after a knockout (the refused
  stolen goods are cleared), the first hit absorbed, a theft witness reset on assist (`EntityBrain` `TryStartLooting`,
  `TryFriendlyWarn`, `TryAssistPlayer`). The Carrier rank grants no area, so a Carrier in `RA_GangBasement` outside its
  window is chased by Ketch and then let off. Decide whether members are exempt from their own faction's areas, and
  whether the Friendly leniency should skip theft and trespass.
- **A Carrier's fights pull Brann / Ketch in** (review, story 9): gang and Company are a knockout pair, so a Company guard
  chasing a Carrier draws Brann or Ketch into a brawl, and the Company guards defend each other. Intended assist (CAP-4);
  watch it in play.
- **Voss's "audience closed" line can reach a stranger** (review, story 9): `Mem_Warden_AudienceClosed` unlocks on
  `QuestFact_CompanyAudience_Failed` alone, and a gate quest fails whoever kills Osgar / Pell / Venn, even before the
  player started it. There is no "any of" fact to require "touched the chain"; the topic is player-asked and the line
  stands for anyone Voss has on his books.
- **Expelling a Carrier reopens the betrayal choices** (review, story 9): `FactionMemberFact_Gang` is live, so a Carrier
  struck out for a murder gets Voss's reports and "I'm with the Warden." back. Not latched (unlike the Company side):
  decide whether a struck-out Carrier may turn the tunnel in (latch on `DialogueFact_StashOwner_Ledger_Joined` if not).

- ~~**HUD feedback is unseen while the Inventory tab is open**~~ Resolved 2026-12-12 (spec-hud-slate-and-bone): the
  banner, toasts and bark subtitles ignore the hide, and the vitals dock under the paper doll; no pause. (review,
  spec-inventory-slate-and-bone-proof): the tab
  hides the whole `Game` group and the game does not pause, so a quest banner, a bark subtitle, the health bar or a
  status effect that fires meanwhile plays out unseen (toasts still show). Decide in the UX spec: pause, or let
  chosen HUD parts ignore the hide.
- ~~**World-space NPC name / health labels show through the open inventory**~~ Resolved 2026-12-12
  (spec-hud-slate-and-bone): `InteractionSystem` hides every label while the cursor is unlocked. (play test, same
  spec): the world is now visible behind the scrim.
- **Dead overrides on the inactive `InventoryPanel` instance in `InventoryUI.prefab`** (review, same spec): padding,
  hidden `header`, `GoldFooter` from the old grid layout. Remove the instance once container / trade are redesigned.

## From spec-two-list-screens-slate-and-bone (2026-12-12 review)

- **Out of scope, left as they were:** search and sorting in the lists, multi-select, junk marking, comparison lines
  against the equipped item, the context menu's look, drop onto an empty list area (drop works on rows only), a clearer
  disabled state for the detail buttons (shared with the Inventory tab; Buy / Sell done 2026-12-17,
  `spec-unavailable-button-look.md`, the Inventory tab's Use and Give left), and the crafting screen (still on
  `ItemSlot.prefab`, which stays until `CookingUI` gets the look).
- **Long NPC names in a column title** (edge-case review): "Give to <NPC>" and the trader's name are 26 pt condensed caps
  with no width cap, so a name over ~30 letters runs past the hairline into the card lane. Today's names are short; cap
  the title (ellipsis) if a longer one appears.
- **Fixed 1920-wide layout** (acceptance review): columns and card are anchored top-left at fixed x, like the Inventory
  tab; on another width the right list leaves the screen edge. Matches the project's no-CanvasScaler 1920×1080 rule;
  revisit with any resolution work.
- **`DetailCardFollowerUI.TopOf` has no automated test** (review): only `ItemRowRules.CardTop` is covered; a row in
  either list was checked in play (container right list, trade scrolled list).

## From spec-hud-slate-and-bone (2026-12-12)

- **Old banner / meter sprites unused:** `UI_QuestDivider`, `UI_ReachTrack`, `UI_ReachNotch` (and their Blender scripts)
  are no longer referenced by the HUD. Delete them once the user has judged the new look in game.
- **`SpeechBubbleRequest.anchorHeight` is unused** now that barks are subtitles; kept so emitters and assets don't
  change. Drop it if no world-anchored bubble comes back.
- **Subtitles and toasts over world screens:** they ignore the HUD hide, so a bark subtitle also shows over an open
  container / trade / crafting screen (bottom centre, ~3 s). Accepted in the spec; revisit if it covers buttons.
- **Status icon placeholder:** `SE_WellFed` is still the amber square (older item above); the 40 px well makes it read
  as a flat block.
- **Game Menu, dialogue panel, death screen** still in the pre-Slate look (out of scope: Ask First).
- ~~**EditMode failures not caused by this spec**~~ — fixed by 3d127dc2 (seen in its run): `GoldLootTests.SuccessfulContainerTakeCreditsAndEmitsSourceItemNotification`
  (gold 10, expected 11; `ContainerUI` take path, last changed by the two-list Slate & Bone commit 7ebb5bad) and
  `LakeShoreTests` ×2 (`Inlet_OnlyCuts_…`, `Shore_ShapesTheBank_…`; terrain lake shore). Investigate separately.

## From spec-dialogue-panel-slate-and-bone (2026-12-12)

- **Kept as today, not the mockup:** the unaffordable reason keeps the game's wording ("(10g, Notice for Dace)", missing
  parts in danger) rather than the mockup's "(50 gold · you have 12)" (user's pick). A faction-act refusal still greys
  the row with no reason shown.
- **Hover is mouse-only:** the number keys pick at once, so nothing previews a row from the keyboard.
- **Long lines are cut, not scrolled:** a text-node line over 10 lines (a choice prompt over 4) ends in an ellipsis
  so the band's top stays below y 500; no authored line is that long today.
- **Give window over the band** was checked by opening `GiveItemUI` directly in the Sandbox (no NPC there has a give
  choice); a real give choice (Tam's food) is still to be judged in StartingTown.
- **Still pre-Slate:** Game Menu, death screen, confirm dialog, quest log, character / skills / factions tabs, crafting.
- **Escape hint during a Give window from a forced topic** (edge-case review): `[ESC] LEAVE` stays shown while the Give
  window owns Escape (`IsGiveWindowOpenOrJustClosed`). Rare (a forced topic with a give choice); hide the hint while the
  window is open if it shows up.

## From spec-slate-and-bone-final-colours-and-body-font (2026-12-13)

- ~~**Tab widths are not idempotent**~~ — new widths accepted by spec-ui-scale-text-size-hud-scale (its builder re-runs,
  2026-12-13). Was: re-running `Tools/UI/Build Slate Inventory` measures each Barlow tab word again
  and narrows three `TabBar` instance widths in `UICanvas` (Inventory 116 → 111, Quests 78 → 71, Stats 65 → 55), which
  shifts the tabs left. The committed widths are stale, likely measured while the dynamic Barlow atlas lacked glyphs.
  Kept as they were (layout out of scope); accept the new widths on the next inventory rebuild, or make the Barlow
  atlas static like the body font.
- ~~**Barlow heading atlas is dynamic**~~ — done 2026-12-22: static, completed by `Tools/UI/Complete Slate Heading Font`.
- **Shared `ActionButton` stays on Liberation:** the Esc menu, confirm, death, save slot, main menu and crafting
  buttons keep the placeholder face until those screens are reskinned; then add the prefab to `SlateFonts` and drop
  the overrides in `InventoryDetailActions` / `TradeDetailActions`.
- **Static atlases stay CPU-readable:** `SourceSans3-Regular SDF` (2048² Alpha8) and `IMFellEnglish-Italic SDF` keep
  `m_IsReadable: 1` from their dynamic build, so a player keeps a CPU copy (~4 MB + 1 MB). Making them non-readable may
  stop `SlateFonts` from completing them in place later; check TMP's behaviour before changing it.

## From spec-ui-scale-text-size-hud-scale (2026-12-13)

- **Cloning a scaled in-scene group compounds its rect:** `UiTextScaleGroup` row height / card width and `UiRowColumns`
  bases are private, read again in the clone's `Awake` from the grown rect (only text sizes travel, in `UiTextBase`).
  Nothing clones a live scaled group today (rows come from prefab assets; `CharacterStatsUI._factionLineTemplate` has
  no height / width group); documented in `Scripts/UI/CLAUDE.md`. Store the bases in a serialized sibling if a pool
  ever clones a live row.
- **MainMenu (origin pick) is not in the check matrix:** `UILayoutCapture.Screens` only covers `UICanvas.prefab`; the
  MainMenu canvases got the scaler and a group but no automated overflow check.
- **Bark subtitles vs quick bar at HUD 150 %:** a long two-line bark can come within a few pixels of the scaled quick
  bar (subtitles are not HUD-scaled and are excluded from text size until their own setting, UX 37B).
- **Capture tool draws one quest-log accent bar past its RectMask2D** (offscreen render only; `hasRectClipping` is set,
  the check counts the mask). Cosmetic in the captures.
- **Auto-size above 100 %:** every grown non-cut text auto-sizes (a search per mesh rebuild). Fine in profiling terms so
  far; if a frequently changing HUD text shows up in the profiler at 200 %, turn auto-size off for texts whose height a
  layout drives.

## From spec-journal-tab-and-seven-tab-hub (2026-12-13)

- **NEW ENTRY compares counts, not text:** a paragraph swapped for another (a pull-only `NpcLacksItemFact` note turning
  false while another part turns true, or a failed-then-completed quest trading its failed entries for completed ones)
  keeps the count and shows no mark; a count that dropped and was stored on close marks already-read text as new when
  it rises again. Fix if it bites: store a hash per paragraph (or the seen set) instead of a count.
- **Seen counts are stored only on close:** an F5 QuickSave while the Journal is open writes the counts from before
  that open, so after loading it the entries just read show NEW ENTRY again. Mark seen in `BuildSaveData` too (when the
  Journal is open) if players notice.
- **Glossary / Map actions have no listener:** `GlossaryToggle` (G) / `MapToggle` (M) exist and the strip words are
  greyed labels; their specs add the `ScreenTab` value, the real `TabButton_*` and the `UIScreenManager` toggle.
  (Glossary done in spec-glossary-tab; Map remains.)

## From spec-glossary-tab (2026-12-13)

- **Saves made before the Glossary list no one as met:** no `WorldFact_Met_*` exists in them and nothing derives one
  on load, so People shows only Voss until each NPC is spoken to again. If old saves matter, derive the met facts once
  on load from facts proving a past conversation (a `DialogueFact` of the NPC's own dialogue).
- **A dialogue that opens over a world screen doesn't mark the NPC met:** `NPCPresence` counts "cursor locked before
  the request, unlocked after"; with a container / trade screen already holding the cursor it stays unlocked. Exact
  fix: expose the open dialogue's requester on `DialogueSystem` and compare it.
- **Computed facts in `_introducedBy` / `_laterNoteFact` don't refresh an open tab** (no `OnFactChanged` for
  `ElapsedFact`, `HourWindowFact`, skill / stat facts…); they show on the next open. No entry uses one today; restrict
  the fields to stored facts or also refresh on clock / faction events if one ever does.
- **Met fact keyed on the NPC asset's direct parent folder:** an `NPCEntity` one level deeper, or two in one folder,
  would get a wrong or shared `WorldFact_Met_*` (`GlossaryDataBuilder`). Every NPC sits in its own folder today; take
  the folder under `Data/NPCs/` and warn on clashes if that changes.
- **Data warnings once per session:** `GlossaryUI.WarnProblems` logs each broken entry on the first open only (the
  spec's "one warning per entry on open" read as once).

## From spec-crafting-slate-and-bone (2026-12-13)

- **The crafting screen refreshes only on `OnActionBarUsed`, not on `OnInventoryChanged`:** an inventory change from
  another source while it is open (theft hand-over, a reward) leaves its rows, CAN MAKE words and NEEDS stale until the
  next repaint; cooking itself stays safe (it reads the live inventory). Pre-existing (the old grid had the same
  listener); no such change is known to happen while the screen is open. Subscribe to `_onInventoryChanged` if one does.

## From spec-esc-menu-save-load-slate-and-bone (2026-12-13 review)

- **Keyboard / gamepad in the menus:** save rows can't be picked with Up / Down (EXPERIENCE: "Up / Down in lists"), and
  the confirm card clears the EventSystem selection without restoring it, so after Cancel no menu row is selected. A
  restore must wait a frame (the Enter that closed the card would otherwise click the restored row through uGUI Submit).
- **F5 while the Load list is open** leaves the Quicksave row's details and picture stale until the list reopens
  (pre-existing: `SaveSlotListUI` refreshes on Show / mode switch / its own save and delete only).
- **Failed-load toast shows a scene name** (`SaveSystem`: "Save region '{scene}' can't be loaded"), against "never a
  scene name on screen"; pre-existing. Use `RegionCatalogSO.DisplayName` there.

## From spec-death-main-menu-origin-sleep-loading-slate-and-bone (2026-12-13 review)

- **Death screen offers the same save twice when the newest valid save is the quicksave:** "Load last save" and "Load
  quicksave" both load `quick`, and the line reads "Last save: Quicksave · …". Pre-existing (the two buttons were already
  there). Hide the quick row when `_lastValidSlotId == SAVE_SLOT_QUICK`.
- **Quick bar leaves the screen at HUD 150 %** (`CheckMatrix`: `Game/ActionBar/ActionBarSlot` by 23 px and its
  `StackCountText` by 17 px, every resolution, text 100 / 140 / 200 %). Not caused by this spec (HUD untouched).
- **Region unload warnings:** a sleeping NPC's `EntityBrain.OnDisable` → `ExitSleepPose` warns "could not warp out of
  bed" and "Failed to create agent because there is no valid NavMesh" when the region unloads (seen on Quit to main menu;
  any region change does it). Harmless; skip the warp while the scene is unloading.
- **Main-menu Options can't be heard:** the copy of `OptionsUI` stores the volumes (applied when Core loads), but
  `MainMenu.unity` has no `AudioMixerVolumes` and plays no music or SFX, so "live" can't be heard there. Add menu music
  and the mixer if the start menu gets sound.
- ~~**The main menu's `OptionsUI` is copied once from `UICanvas`:**~~ Resolved by spec-options-screen (one
  `BuildOptions` method builds both).
  Was: later changes to the Esc menu's options don't reach it
  (`MenusSlateLayoutBuilder.CopyOptions` reuses the existing copy). Delete `MainMenuCanvas/Column/OptionsUI` and rerun
  `Tools/UI/Build Slate Menus` after adding an options row, or build the rows in the builder.
- **Play scenario snapshot survives Quit to main menu** (editor only): with Test Sandbox, New game after the return loads
  Sandbox again; with Arrival, the arrival override applies again. Kept on purpose (the scenario is what Play starts).

## From spec-options-screen (2026-12-13 split)

- **Key remapping (Options → Controls), deferred (user, 2026-12-14): not the next spec, no date** — the Controls category ships read-only in spec-options-screen
  (every keyboard action with its key). Still to build (UX EXPERIENCE.md → Input Schemes → Remapping): picking a row
  waits for a key; a key already taken is named, with swap or cancel; Restore defaults per category; Input System
  binding overrides saved and loaded (`SaveBindingOverridesAsJson`, PlayerPrefs). `InputSystem_Actions` is created
  separately in 24 scripts, so the overrides need one factory / registry that applies them to every instance (and to
  the open ones on a rebind); key-cap prompts ([E] Talk, hub key hints) must follow the bindings.
- **Control key names follow the keyboard layout** (`GetBindingDisplayString`): on a French layout the Controls rows read
  "MAJ", "ESPACE", "LEFT MOUSE · ENTREE" and the quick bar "& – -", while Move is a fixed "W A S D · Arrows". Decide in
  the remapping spec whether key caps show the layout's labels everywhere (and Move from its bindings too).
- **Two EditMode suites fail before this spec** (seen in its run, untouched by it): `GoldLootTests.SuccessfulContainer
  TakeCreditsAndEmitsSourceItemNotification` (gold 10, expected 11) and `LakeShoreTests` Inlet / Shore (terrain shapes).
- **A visible bark can block a story line from the same speaker** (`SpeechBubbleUI`: one entry per speaker, a lower
  priority request is ignored): an `EntityBrain.Say` line at priority 0 is dropped while a higher-priority bark from that
  NPC is on screen, though `Say` returns true. Pre-existing (review of spec-options-screen). Let a story line win, or
  queue it.
- **`MenuPause` hardening (review of spec-options-screen, not reachable today):** it does not re-evaluate when the
  option flips while a screen holds it, and writes 1 on its last release without checking that `timeScale` is still its
  0. Options only opens from the Esc / main menu (no holder can be open), so neither happens now; revisit if a screen
  that holds the pause can ever open Options or another `timeScale` writer.

## From spec-item-card-comparison (2026-12-14 split)

Deferred inventory features, split from one request (UX `ux-…-2026-12-11/`: EXPERIENCE.md → Component Patterns,
DESIGN.md → context-menu / quick bar, decision log entries 25–26). Next specs, in this order, same session:

- ~~**Context menu 34C + junk + split stack**~~ — resolved by spec-inventory-context-menu (2026-12-14); junk marking
  was replaced by the Trade Goods item type and "Sell all trade goods" at traders.
- **Captions instead of tooltips 32C** — hovering or focusing a quick-bar slot, a paper-doll slot or a HUD status icon
  writes its name in a caption (above the quick bar, under the slot, under the icon). No floating tooltips anywhere.

## From spec-inventory-context-menu (2026-12-14 review)

- **Quick-bar count after a split** — `ActionBarSystem.ValidateSlots` binds a slot to the *first* stack holding the item
  and `ActionBarUI` shows only that stack's count: 10 potions split 5 + 5 show ×5 until the first stack runs out.
  Already true past `maxStacks`; Split makes it one click away. Sum the item's stacks for the label.
- ~~**Drop shown for items with no `worldItemPrefab`**~~ — fixed 2026-12-22 in the menu and the detail card. Was: the menu offers Drop whenever `CanPlayerPart`; `DropItem` /
  `DropEquipped` then only warn. Add the prefab check to the Drop rule (or give every item a world prefab).
- ~~**Trade screen stays open on player death**~~ — already fixed when dialogues became staged: `DialogueSystem.HandlePlayerDied`
  closes the trade it opened, and nothing else opens one (checked by spec-trade-save-reward-fixes, 2026-12-22).
- **Quick-bar submenu labels are a snapshot** — taken when the menu opens; rearranging the docked bar while the menu
  is open leaves stale "Slot N / holding" labels (the assignment itself is right).
- **Context menu at 200 % text** — rows have a fixed 42 px height and the menu group has no `_growHeight`: check the
  look in Play at 200 % and widen / grow rows if labels shrink.

## Deferred from: spec-inventory-new-item-badge (2026-12-14)

- ~~**`GoldLootTests.SuccessfulContainerTakeCreditsAndEmitsSourceItemNotification` fails**~~ — fixed by 3d127dc2 (pre-existing, not from this
  spec): `ContainerUI.TakeItems` now requires `IsOpen`, and the test calls `TakeItem(0)` without opening the screen
  (gold stays 10, expected 11). Open the UI in the test or drop the gate for direct calls.
- ~~**`LakeShoreTests` (Inlet / Shore) fail**~~ — fixed by 3d127dc2; in the full EditMode run — unrelated terrain tests, seen while verifying.
- **Own items come back "new"** (by the spec's rule, every acquisition marks): an item put in a chest and taken back,
  or sold and bought back, shows the badge again. If it annoys in play, use `ReturnItem` for items the player put there
  (would need a per-container record of what the player stored).
- **A still-new item consumed then given back** (crafting `Refund`, dialogue give-back when the NPC refuses) loses its
  mark: the last unit leaving drops it, and `ReturnItem` doesn't restore it. Rare failure paths.

## From spec-quiet-refused-attack-warning (2026-12-14 review)

- **"Cannot block" has the same noisy shape** — `PlayerCombat.OnBlockStarted` warns `Cannot block — airborne, dodging,
  drawing / sheathing, or weapon sheathed` on every right click refused by `CanBlock()`, including with a menu open
  (cursor unlocked) or the weapon sheathed. Not seen in the 2026-12-14 playtest logs; if it shows up, give it the same
  treatment (silent when busy / sheathed, name the real reason otherwise). **Done 2026-12-14** (`spec-quiet-refused-block-warning`).

## From spec-styled-text-ellipsis-warning (2026-12-14 review)

- **Slate builders drift from their built prefabs** — rerunning `Build Slate Two-List Screens` / `Build Slate Crafting`
  also changed `TabBar.prefab` (a tab word 87 → 84 px wide, mirrored in `UICanvas`), added `_hubCard: {fileID: 0}` to
  `GiveItemUI`'s `DetailCardFollowerUI`, and rewrote `BarlowCondensed-SemiBold SDF.asset` (dynamic atlas). Reverted
  here; the next deliberate rebuild should take or explain them.

## From spec-company-worker-clothes (2026-12-14)

- `CompanyGruntArmorBuilder.Build()` copies `defense` (15) and prices from `Armor_TestArmor` onto `Armor_CompanyGrunt`,
  whose asset now says 8: re-running *Build Company Armor* would silently reset the grunt armor to 15. Give the grunt
  its own constant like the worker builder does.
- No test pins the new-game gate order in `SaveSystem.HandleRegionLoaded` (`ApplyNewGameOrigin` →
  `ApplyNewGameEquipment` → `BuildSaveData`): swapping the last two would make Restart drop the starting clothes.
- NPC damage (`EntityHealth`) ignores worn armor (`Entity.Defense` + shield only): grunt and worker clothes are cosmetic
  on NPCs.


## From spec-adaptive-interior-camera (2026-12-14 review)

- **The ceiling probe only looks straight up above `CameraTarget`**, not over the hand (0.3 m to the side) or along the
  arm. Under a sloped roof / beam beside the head the cap misses it, and backing out of the smuggling tunnel with the
  camera still inside it raises the cap while the camera is under the 2.30 m ceiling (the arm collapses again for
  ~1 s). If playtests show it: also cast from `CameraTarget` towards the raw hand, and hold the cap while the last
  `State.RawPosition` is itself under a low ceiling.
- **The model hide removes the player's shadow** (`forceRenderingOff`) while the camera is within 0.5 m of the head —
  accepted in the spec. A `ShadowsOnly` switch would keep it but must remember each renderer's mode, because
  `EquipmentVisuals` copies the body's `shadowCastingMode` onto armor.


## From spec-area-1-fort-walls (2026-12-15)

- **Fort interior pass:** ~~the keep~~ (done by spec-area-1-fort-keep-interior, 2026-12-23), the tower decks (ladders are shapes), the bailey
  and its buildings, and the hill's ground (no zone of `camp-ground.json` covers it: paint, grass, clutter, decals).
- **The tree in the east wall-walk** (`CompanyCliff/SM_LeafTree_01_2`, hand-owned) blocks it beside the postern; agents
  reach the east walk and the north-east tower only once it is moved and the NavMesh rebaked.
- **Long wall stretches still show a faint repeat** of their stones; a second masonry tile or a
  world-space tint variation would break it.
- **The gate's leaves are static shapes** standing open: a working gate (and a guard, a toll or a restricted area on
  the hill) belongs to the fort's gameplay spec. The inner rails are cleared by a held jump.
- **No adversarial review was run** on this spec (the three-reviewer step of `gds-quick-dev`): `gds-code-review` on
  `FortWallsBuilder.cs`, the two builder edits and the tests is still worth doing.

## From spec-dialogue-staging-camera-and-facing (2026-12-16, split by Valentin)

- ~~**Talking gestures per dialogue line**~~ Done 2026-12-16: `spec-dialogue-talking-gestures.md`.
- ~~**Turn-in-place clips**~~ Done 2026-12-16: `spec-dialogue-turn-in-place.md`.

### From its review (2026-12-16)

- **An NPC still looting after its grab resolved doesn't turn to the player** who talks to it (`EntityBrain.HandleLooting`).
- ~~**Saving and loading aren't refused while a trade window is open**~~ — resolved by spec-trade-save-reward-fixes (2026-12-22).
- **A hit right after a paid choice loses the answer** (the cook's barn tip): the choice fact is recorded before the answer is
  read and hides the topic. Escape did the same before; a hit can now do it too.

## From spec-dialogue-turn-in-place (2026-12-16)

- ~~**Other NPC turns on the spot still slide the feet**~~ Done 2026-12-16: `spec-npc-turn-in-place-outside-dialogue.md`.

## From spec-npc-turn-in-place-outside-dialogue (2026-12-16)

- **A searching NPC still slides its feet** while it looks around (`EntityBrain.HandleSearching`, a steady 90°/s): left out of
  that spec. It needs a look-around clip, or a few stepped turns with pauses; also the non-combat trespass search.

## From spec-get-up-clip-rest-pose (2026-12-17)

- **The body slides about 1 m when the get-up starts**: `getting up` begins with the hips at the root while `knocked down` ends with
  them 1.1 m behind it (XZ baked into the pose), so the 0.1 s blend drags the body forward. Pre-existing. It needs the two clips
  lined up (a root offset on one of them), or root motion on the fall.

## From spec-unavailable-button-look (2026-12-17, its review)

- ~~**"Sell all trade goods" can move the selection to another item**~~ — resolved by spec-trade-save-reward-fixes (2026-12-22).
- **The Oilcloth Bundle (0g, not a quest item) still shows an enabled Sell** that does nothing: see *Free items can't be traded* above.

## From spec-npc-talking-heads-batch-1 (2026-12-17)

- **The Warden's neck shows through the Company collar at the back and sides** (pre-existing, `WardenMeshy` does it too): his neck is
  wider than the collar. Slim it under z 1.63 in his config, or widen the collar. `make_talking_head.py` can now hold a neck inside the
  shipped one (`NECK_TUCK`, shipped-head route only, spec-npc-talking-heads-batch-2), but his shipped one is already too wide.
- **The Storekeeper's irises look flat**, almost without a pupil, next to `StorekeeperMeshy`'s (accepted on the review sheets): the
  paint adds a constant to a very dark iris (`make_talking_head.py`, `paint`).
- **Bare body: small dark and white marks at the base of the neck and a torn-looking patch on the shoulder** (pre-existing, in the
  body texture: still there with the head hidden). Visible on the bare-chested Storekeeper.

## From spec-npc-talking-heads-batch-2 (2026-12-17, its review)

- **Harl's brow scar ends 2-3 mm higher than on his old head**, above the open lid: the eyelid fill of `make_talking_head.py` (`paint`)
  can't tell the untoned eye oval from a painted layer. Seen on the accepted sheet. A scar that crosses the eyelid would be cut the same
  way: skip the texels a paint layer covers.
- **The ear-lobe zones (`EAR_LOBE`, `EAR_LOBE_ROUND`) are fixed positions.** Fine for the ten heads (ears within a few mm of each
  other); a man whose ears sit 10 mm elsewhere needs them centred on his own lobe points.
- **`_base_landmarks.json` is read without a size check for a painted head** (`_carried_landmarks`): regenerated at another render size,
  it would give wrong anchors without an error.

## Deferred from: spec-area-1-fight-pit-lakeside (2026-12-17)

- **Area 1's decals are at their cap** (200 of 200) and the clutter caps add up to 899 of 900: the next site has to raise
  `CampDecalRules.MAX_DECALS` and `CampClutterRules.MAX_TOTAL`, or give some up elsewhere.
- **Three older invisible walls remain:** `Quarry/RuinsRing`, the seals of `Quarry/CleftBlocker` and `PassBlocker`. The user wants none
  in the game; each needs a visible replacement (or to go), and Sites / the blockout tool rebuild them.
- **`CampEdge/ShoreRail` was deleted from the scene by the user**, but the blockout tool still builds it and `hand-edits.json` pins its
  parts: save it as removed (Hand Edits window) or drop it from the layout before the next Camp Edge run.
- **Stale rows in `hand-edits.json`:** no loose `SM_Barricade_*` is left, so `Barricades/NotWalkable_0..6` match nothing: untick them before the
  next Sites run. Until then the scene's `NotWalkable_0` (30.5, 52.2) and `NotWalkable_1` (29.6, 54.7) still cut the NavMesh by the wilderness gate.
- **Other generated prefabs can lose hand-moved pieces on a rebuild** (Unity renumbers objects that share a name; seen on the fight pit, which
  now restores them in `FightPitBuilder.HandEdits`): move that into `GuardPostBuilder` for the guard post, boss compound, east court, gang house,
  Shelves and fort side entrance.
- **`StartingTown` has a missing script on `Point Light (9)`**, seen in Play.

## spec-arena-fights-1-kick (2026-12-18 review)

- LMB and Q pressed in the same input update while an attack blends out with its recovery open: `TryAttack` spends the
  attack's stamina and sets `Attack_1`, then `TryKick` passes its gate (`IsAttackBlendingOut`), cancels it and spends the
  kick's — both costs paid, only the kick plays. Rare (same frame); fix by refusing Q when `TryAttack` ran this frame.

## Deferred from: spec-hud-kick-cooldown-icon (2026-12-18 review)

- **The kick slot shows only the cooldown:** with the cooldown over but too little stamina (< `kickStaminaCost`) or a state
  that refuses Q (`CanAttack` false: swimming, airborne, blocking, dodging), the glyph still reads ready. A "blocked" tint
  needs a refusal query on `PlayerCombat` (a `CanKick` / refusal reason) — kick session's file.
- **Docked vitals sit 24 px right of centre once an ability slot shows:** `DockedVitalsX` centres the 340 px bars under the
  paper doll; with the kick slot the group is 388 px and its right edge reaches x 1862 (margin 1860). Centre on the full
  width when a second ability slot lands.

## Deferred from: spec-arena-fights-2-fistfighting (2026-12-18 review)

- **`IsMaxCombo` and `MeleeAttackStaminaCost` read the cached `_currentWeaponSO`**, set only by `OnVisualsRefreshed`; damage,
  stance and the punch pace read the equipment itself. If `EquipmentVisuals.OnEnable` raises before `PlayerCombat`
  subscribes (the startup race its `OnEnable` comment names) with a weapon equipped, a weapon swing takes the fist combo
  length and stamina (now guarded by `IsUnarmed()` for the fistfighting values, but the 3-step unarmed length and the ×1 cost
  still apply). Read `EquippedWeapon()` in both.
- **The uppercut → cross blend slides both feet ≈ 11 cm sideways in 0.2 s** (the cross stance starts 10 cm to the right of
  the uppercut's end). A Blender start match of `cross punch` (`meshy_motion_fit.py` `start_match` or a stance offset) would
  remove it; not done here (a Blender fit was Ask First).

## From spec-arena-fights-3-fighter-ai (2026-12-18 review)

- **NPC kick cooldown on `Time.time`** (pre-existing, from spec-arena-fights-1-kick) — `EntityMeleeAttacker.BeginKick` /
  `KickReady` time the 3 s `kickCooldown` on `Time.time`, against the attack-pipeline rule (hit-stop clock). Under a
  hit-stop or `ParrySlowMotion` the cooldown drifts by the frozen time (≤ 0.2 s per freeze). Move it to a hit-stop-aware
  clock (`HitStopBody.LocalTime` on the NPC) if kicks ever feel off-beat.

## Deferred from: spec-arena-fights-4-one-fight (2026-12-18 scope split)

- **Camp work hours to 19:00, bedtime 23:00** (SPEC-arena-fights → Decisions → Work hours). Every StartingTown worker and
  civilian routine: work blocks end at 19, a 19–23 evening block at a place of their own, Sleep blocks start at 23. Guards and
  toll collectors keep their shifts. Must ship before story 7 (the crowd needs a free evening).

## Deferred from: code review of spec-arena-fights-4-one-fight (2026-12-18)

- **Fee lost with no feedback on a failed sign-up** (`ArenaMatch.SignUp`): the choice's `goldCost` is paid before the
  signal, so a fighter not loaded, an invalid arena or a sign-up picked after 23:00 keeps the 10 gold and only logs. The
  data gates make these rare (topic hidden when he is dead, window gate). A refund needs the fee known by the arena.
- **A third party decides the result** (`ArenaMatch.TickFighting`): any knockout of the fighter is a win and any knockout
  of the player while he fights is a loss, whoever dealt it. Only matters with a hostile inside the pit; credit the player
  (`WasHitThisFrameBy` / KillCredit) when a later rung brings company.
- **A fighter with no `NpcRoutine` keeps the wait spot for good** (`SetRoutineTarget` is never undone without a routine):
  every rung so far has a routine; refuse such a fighter or restore the target when one is added.
- **Knocked out before the challenge holds the save block** until 23:00 (the sign-up survives an ordinary brawl, and he
  can be challenged again once up). Consider releasing (fee lost) when the fighter goes down while signed up.

## Deferred from: spec-arena-fights-5-trainer (2026-12-18)

- ~~**Jean's teaching opens on Ebb's won fact only**~~ Done in spec-arena-fights-6-full-ladder: the three memories read
  `WorldFact_Arena_FirstWin`, set on every win.
  Was: **Jean's teaching opens on Ebb's won fact only** (`Mem_Jean_Train`, `Mem_Jean_Respect`, `Mem_Jean_Greeting` read
  `WorldFact_Arena_Won_Ebb`). Ebb is the only rung today. When story 6 adds the ladder and skips a dead man, a player
  whose Ebb died before his fight must still reach the trainer after his first win: gate on a "won any arena fight" fact
  set by every rung, and swap it into the three memories (and `ArenaTrainerJeanDataTests`).
  Until then the same lock happens today if Ebb is killed outside the pit before the player beats him there
  (2026-12-18 review): Kick, both Fistfighting tiers and Strength 30→40 then have no teacher.

## Deferred from: spec-arena-ebb-asks-for-his-fee (2026-12-18)

- ~~**Ebb's fight topics show again on a later sign-up**~~ Done in spec-arena-fights-6-full-ladder: each rung has its
  own `WorldFact_Arena_SignedUp_<Fighter>`, and every fighter's fight topics read only his own.
  Was: **Ebb's fight topics show again on a later sign-up** (pre-existing, review): `Mem_Ebb_Fight` / `Mem_Ebb_NotReady`
  unlock on `WorldFact_Arena_SignedUp` (+ bare-handed), which is shared by every rung, and nothing invalidates them on
  `WorldFact_Arena_Won_Ebb`. When rung 2 ships, signing up for it puts "Ready?" back in Ebb's topic list (next to the
  grudge greeting). Add the won fact to their invalidation conditions with story 6.

## Deferred from: code review of spec-arena-fights-6-full-ladder (2026-12-18)

- **A save that beat Ebb before the ladder has no `ArenaEbb` quest**: the pay choice only now sets
  `DialogueFact_Silas_SignUp_Ebb_Paid`, so such a save never starts the quest and never pays its 50 XP (the purse was
  paid). Only saves from the day story 4 shipped; backfill the paid fact from the won fact if one turns up.
- **Cassius borrows Ebb's pool voice** (`Voice_Male2_Sawyer`, temporary): rung 1 and the champion sound alike. Give the
  champion a voice of his own with `/NPC:voice Cassius` (ElevenLabs credits, ask first).
- **No check that an `ArenaRungReachedFact`'s ladder is the scene `ArenaMatch`'s ladder**: a mismatch offers a sign-up the
  match drops (now a warning, fee kept). One ladder exists today.

## Deferred from: code review of spec-arena-fights-7-crowd (2026-12-18)

- **The crowd's lines are unvoiced** (subtitles only): `VoiceLineCatalog` makes every `Barks_Crowd_<Event>` line an own line of
  each of the 7 spectators, so recording a voice now includes them (×7 the crowd lines across the cast). Record with
  `/NPC:voice` per man (ElevenLabs credits, ask first), or move the crowd to a few shared voices first.
- **Routine-label gates go false while a man is in the stands**: a gathered spectator's routine is suspended, so a
  `WorldFactTrigger` `InRoutineBlock` gate or a dialogue "in Sleep block" check on him fails from the sign-up to the end of
  the linger. None reads the crowd's men today.
- **No edit-time check that the scene's `ArenaCrowd._spots` matches the spectators**: only `Awake` refuses a mismatch (the
  crowd is then off). Add a scene check if a second crowd ships.
- **A clip still playing at dispersal finishes on the walk home** (≤ 6.6 s, arms only). Stop it in `DisperseNow` if it reads wrong.

## Deferred from: code review of spec-arena-fights-8-champion-lines (2026-12-19)

- **Hobb's champion line is not recorded** (user, 2026-12-19: text only for now). It is ticked Voiced like all his lines, so it
  plays as a subtitle and `NpcVoicePlayer` logs one "no clip" warning per session until `/NPC:voice TentMate` records it.

## Deferred from: code review of spec-arena-silas-dialogue-pass (2026-12-19)

- **Older saves lose Silas's sign-up until "Who are you?" is asked again**: `DialogueFact_Silas_Introduced` is set only by the
  new "Understood." reply, so a save that heard the old greeting (or is partway up the ladder) has no "I want to fight." and
  the greeting row looks already seen. Backfill it like `ArenaMatch.BackfillAnyWin` (set it once after a load when any
  sign-up paid / won / purse fact is true); the spec kept `ArenaMatch` as ask-first.
- **Leaving at the greeting reply records nothing**: Escape on "Understood." leaves the sign-ups hidden until the topic is
  asked again. Accepted with the design (the topic stays repeatable).
- **Silas's dead-man topics don't wait for the introduction** (`Mem_Silas_Dead_<Fighter>`): "What about Ebb?" can show
  before "Who are you?". Add `DialogueFact_Silas_Introduced` to their unlocks if it reads wrong.

## From the spec cleanup (2026-12-19) — area specs closed with checks left

Three Area 1 site specs were built and placed but never got their last pause; they were closed as shipped. What they
still owed:

- **Boss compound** (`spec-area-1-boss-compound`, WIP commit `583c5945`): ground pass (a `camp-ground.json` zone, paint,
  grass, clutter, decals; the decal cap is already full, see the fight pit section), built captures by day and at 23:00,
  the play test (routes, jump test at the inner palisade, trespass rows, thief's way), the guard for the boss house's
  door (the user's pause-1 note: "an npc or something will guard the boss house"), and the docs:
  `Prefabs/World/BossCompound/CLAUDE.md`, *As built* in `BOSS_COMPOUND_CONCEPTS.md`, `Editor/World/CLAUDE.md`, a root
  `CLAUDE.md` index row.
- **Dock guard post** (`spec-area-1-guard-post-yard`, `64cf06c8`): built captures G1–G6 (G6 at 23:00), the play test
  (trespass, the Dock Guard's day, his night patrol and the 02:00 meeting), `Prefabs/World/GuardPost/CLAUDE.md`, *As built*
  in `GUARD_POST_CONCEPTS.md` and a root `CLAUDE.md` index row.
- **Home yard huts** (`spec-area-1-home-yard-huts-and-yard`, `621c51bd`): built captures by day and at 23:00 and a play
  test of the four owners' days (Tam, Pim, Gerrit, Bren: beds, boxes, restricted areas).


## spec-save-in-combat (2026-12-19)

- **Fight record — brawl owners not restored.** A toll brawl (`TollGate`), a trespass escalation fight or a refused-return
  theft brawl is re-created on load as a plain `StartBrawl`: its owner's context (e.g. `TollGate` brawl phase, `_paidFact`
  on a won fight, `EndTrespassFight` / `EndRefusalBrawl` flags) is lost, so Harl may toll again after a knockout. Same as
  before the fight record (a load used to drop the fight entirely). Fix: make each owner an `IFightRecordParticipant`.
- **Fight record — allies and NPC-vs-NPC fights not recorded.** NPCs fighting for the player (friendly assist, mutual
  defense) and NPC-vs-NPC fights go back to their routines on load while enemies resume. Spec "Ask First" boundary.

## spec-camp-brawl-response (2026-12-19)

- **Toll intercept / walk-up talk ignore a held routine.** `TollGate` (intercept) and `NpcApproachTalk` only check
  `IsInNonCombatRoutine`, so a crowd spectator (arena or brawl) can be pulled into an intercept or a talk, and his routine
  target is still the crowd spot afterwards. Pre-existing for the arena crowd. Fix: skip `NpcRoutine.IsSuspended` /
  `EntityBrain.IsSpectating` there.
- **No EditMode coverage for the brain's join filters.** `WouldJoinPlayerFight`, `CanAssistAgainst`, the override-only
  friendly skip and the law's brawl-only rule live in `EntityBrain` (needs live brains); only `FactionSO.Defends` /
  `IsLawDefended` / `AreaLaw` are unit-tested. Fix: extract the filter into a pure static and test it.

## spec-npc-post-fight-recovery (2026-12-19)

- **A given potion can split a full stack in the loot window.** `EntityRecovery.TakeItem` adds the given item, then
  `TryConsume` takes from the first matching slot: a potion NPC carrying a full stack (`maxStacks` 10) ends with 9 + 1
  in two slots. Harmless otherwise (NPC "new item" marks are never read). Fix: apply the given item without the
  inventory round trip, or consume from the last matching slot.

## spec-npc-swing-whooshes (2026-12-19)

The *Combat readability* idea (`docs/IDEAS.md`, archived) was cut to the NPC swing whooshes; the rest waits here (user, 2026-12-19).

- ~~**Wind-up tell for heavy NPC blows** — a sound when an NPC starts a heavy blow.~~ Done 2026-12-29 (`spec-npc-heavy-blow-tells`):
  the finisher and the kick each have a sound, and a finisher winds up slower by tier.
- **Hit flash on the victim** (~80 ms tint on the hit body) — risky with the restrained-effects art direction; blood puffs and
  sparks already mark hits (`spec-combat-hit-effects`). Revisit only if hits still read weak in play.
- **Block sounds by surface** — already logged above (*Block sounds by blocking surface* / *Block sound by gear*): `Cue_Block`
  / `Cue_PerfectBlock` still have no clips.
- **The player's kick plays the weapon's swing** — `PlayerCombat.SwingCue()` ignores `_isKick`, so a kick with a sword drawn
  whooshes like a sword. NPC kicks use the unarmed swing. One line if it reads wrong.
- ~~**`SfxPlayer._lastPlays` keeps one entry per (cue, emitter)** for the session, including destroyed emitters.~~ Done in the
  same spec's review: `SfxCooldowns` drops the entries off cooldown past 256.

### From its review (2026-12-19)

- **Hit / block / perfect-block sounds still share one cooldown per cue** (`EntityMeleeAttacker.PlayHitSound`,
  `PlayerCombat.PlayHitSound`): two contacts in a group fight within the cue's cooldown (`Cue_HitFlesh` 0.05 s) play once.
  Pre-existing; pass the attacker (or the target) as emitter like the swings if group fights sound thin.
- **No cap on copies of one cue playing at once**: the per-emitter cooldown lets every fighter whoosh and grunt, and the
  24-source pool steals the oldest voice when full. Only the fighters swing (a crowd doesn't), so a brawl stays small
  today; add a `maxInstances` to `SoundCueSO` if a big fight cuts footsteps or stacks the same whoosh.
- **One whoosh per attack state**: every humanoid clip has a single `HitboxEnable` today. A future clip with two strikes
  in one state (Meshy clips can hold two) would whoosh once; whoosh per window then.

## spec-area-1-stoneworks-yard (2026-12-20)

- **The ox pen and the animals are still graybox** (`WorkshopYard/Oxen`, `RubbleTip`). The ox exists now (`Monster_Ox Variant`, spec-ox-livestock): the two boxes can take it.
- **The pen's pose is written twice**: `PEN` / `OXEN` in `build_stoneworks.py` and the layout's `ox-pen` (`Area1Stoneworks.BuildOxen`).
  Moving `ox-pen` in `layout.json` leaves the rails where the script put them and moves the ox boxes. Place the boxes from the
  parts file's `ox0` / `ox1` anchors (read, never used) or compare the `pen` anchor with the layout in `CanSeat`. A hand-moved
  `PenRails` leaves `Oxen` behind too.
- **Tests are coarser than their names**: the road-lane test checks a straight strip (x 21..44, z −2.7..1.3), not the
  `quarry-road` line (`FireSeat_1` ends about 3 cm from the real lane); nothing tests the sledge track, the lodge-to-pen gap
  or roof heights other than the huts'; the bed test checks the bed's origin only.
- **Hut doorways are 0.94 × 2.08 m** with the leaf standing open (spec: 1 × 2.1). The walker and the NavMesh pass; widen
  the opening by 6 cm in the script if a wide NPC snags.
- **`FisheryBuilder.CanSeat` seats a prefab whose model or materials are gone** (fixed for the Stoneworks only).
- **No one lives in the masons' row**: five free beds, no owner, no routine. `CampWorker_Quarry`'s sleep block still warns
  that it has no bed with an approach and sleep anchor: the row is the obvious place.
- **Not walked by hand**: the play test was a scripted walker and jump sweeps.

## From spec-area-1-warren (2026-12-20)

- **`Bed_FloorPallet` is about 23,900 triangles.** Nine in the Warren add 215,000 to the scene; every site with
  floor beds pays the same. A lighter model or a LOD would help all of them.
- **The log stair's foot is tight**: the latrine's east screen stands 0.2 m south of it, so it is stepped on from
  the east only. Moving `LatrineCorner` 0.5 m south-west (script constant `LATRINE`) would open it.
- **Not built from the artworks:** beam ends on the loft house at floor height, a handrail on the log stair, a
  flame on the court fire.
- **Fire litter is thin** (12 of 23 pieces): the ring's square collider rejects the rest.
- **Not walked by hand**: the play test was the edit-mode walker and jump sweeps.
- **Three clutter pieces at the Stoneworks changed id** in the Warren's scatter (the scene there had hand changes
  since the last scatter): look at the saw and the stacks once.
- **Review leftovers (`WarrenBuilder`, `WarrenPrefabTests`, `build_warren.py`):** `Build` has no hand-pose restore
  round `SaveAsPrefabAsset` (the fight pit has one): compare the instance before and after a rebuild once a piece
  is moved by hand. A switched-off graybox object is not removed by the place command. The undo group has no
  `try` / `finally`. The tests measure no tread rise, stair / deck overlap or lane width, and `TryRead` does not
  validate `doors`. The script's name numbering does not check for an authored `_2`.

## From the camp NPC population goal (2026-12-20)

- ~~**Own faces for Jean, Gorm and Cassius**~~ — done 2026-12-22: portraits from Tripo Studio, `JeanTalking`, `GormTalking`,
  `CassiusTalking`.

## From spec-area-1-gang-corner (2026-12-20)

- **A way over the inner palisade, older than the gang corner:** from the boss's landing (y 3.8) a running jump
  reaches hut 26's roof, and from its ridge (4.1) the palisade behind it (panels 139 to 141, tops 5.3) can be jumped.
  Found with the edit-mode walker; the den's roof is not needed for it. Fix needs hut 26 moved or lowered, a taller
  stretch of wall, or a rail on the landing's west side (all visible, no unseen collider).
- **Litter and marks left out for the caps:** ash and charcoal at the den's brazier (`basket` or `fire`,
  `underCover`), goods litter at the long room's porch, a puddle before the twin hut's step.
- **Review leftovers (`GangCornerBuilder`, `GangCornerPrefabTests`, `build_gang_corner.py`):** the place command
  does not close holes of an older cellar layout (a terrain run does); `Reset Boss Compound Restricted Area` drops
  `Box_Cellar` until the gang corner's place command runs again; nothing stamps the parts file against the prefab
  (script rerun without a prefab build); `ramp()` lowers its walk box straight down instead of along its normal (a
  6 cm lip at a flight's foot, and the flight test's ray reach rests on it); no test runs `Place`, measures the
  flight's angle, the porch and twin hut steps or `Wall_West`'s open sill in the boss's house;
  `Anchors_LieInsideTheirPieces` skips Ketch's bed (his room has no walk box); `CutHoles_OpensOnlyTheCells…`
  compares the cut with the function that makes it; the `Bed()` branch of the builder is unreachable; ceiling planks
  at the stair opening are kept or dropped whole; the replaced graybox is found by first name match under the zone.
- **`STARTING_TOWN.md` → Restricted areas** may still describe the boss's area without the cellar box: check when
  the cellar gets loot or a lock.

## spec-gang-cellar-seal-and-porch-extension (2026-12-21)

- **Porch rail to porch roof, not jump-tested.** The boss's porch roof's west edge (underside 6.57) stands 1.52 m over
  its rail tops (5.05), within a jump (1.27) plus the step offset (0.3) if a controller can stand on a 0.1 m rail; from
  the roof the inner palisade (6.0) is reachable. Older than this change (the old porch had the same rail-to-roof
  height at x 44.4); the widened porch only lengthens that edge to x 41.95. Needs a Play jump test along `Rail_West`.
- **`Reset Boss Compound Restricted Area` alone leaves the cellar unrestricted** (it drops `Box_Cellar`); a gang
  corner place that then refuses leaves it so. Documented in `Prefabs/World/GangCorner/CLAUDE.md`, not guarded.
- **No test runs `GangCornerBuilder.CanPlace`** against a boss house that still has `Rail_Cellar_*`; only the prefab's
  lack of them is tested.

## spec-boss-porch-rails (2026-12-21)

- **A way over the inner palisade, accepted by the user.** The boss porch's `Rail_South` (top y 5.05) stands 0.6 m from
  the inner palisade (`inner-fence-east` panels 142–144, top 6.0–6.06): a jump (1.27) plus the step offset (0.3) clears
  it. The 2 m screen that stopped it was removed on request. If it matters later, raise those panels (visible), never an
  invisible collider.
  From the palisade's top (flat panel colliders at 6.0) a further jump reaches about 7.6: the porch roof (6.66–6.95,
  0.4 m away), the house's south eave (≈ 6.95) and `PalisadeGap_West` (7.1), so the boss's roof too. Same fix.
- **Doubled rail posts at the porch's corners** (`Rail_South`/`Rail_West`, `Rail_West`/`Rail_Strip`,
  `Rail_Strip`/`Rail_Steps`, 2–8 cm apart): looks only; give `rail()` a way to skip an end post if it shows.
- **The landing's cask and bench give a hop over `Rail_Strip`** onto the porch, past the doorman. Accepted: the porch is
  restricted, so trespass still fires. Move the cask and bench if the doorman must be the only way in.
- **The script's shared random stream shifted** with the porch's new rails: the stand's deck, the box's roof and
  furniture, the drying shed's herbs, the garden fence and the firewood were drawn from other random draws (same
  pieces and places; their triangle counts moved by up to 96, so some boards, logs or sprigs differ). Colliders and
  anchors are unchanged. Not checked by eye.

## Camp gates (spec-area-1-camp-gates, 2026-12-21)

- **Stale hand edits:** six `CompoundGate/*` rows of the old graybox gate match nothing; the user unticks them in the
  Hand Edits window.
- **Fields gate straw:** the `fields-gate-box` anchor places no straw (every candidate rejected round the box); give it
  a `footprint` or drop the anchor.
- **Leaves never move:** shutting the gates at night or in a lockdown is later gameplay.
- **Agents to the quarry floor and the wood camp** don't pass their gates (shorter openings elsewhere); close or guard
  those openings if the gates must be the only way out.


## From spec-wolf-pair-meadow (2026-12-21 scope split)
- ~~**Wolf loot: pelt and raw meat** (user, 2026-12-21: next spec right after the wolf).~~ Done in spec-wolf-loot (pelt,
  raw meat, roasted meat recipe). Two new items (`ItemSO`, icon,
  world prefab) put in the wolf prefab's `InventorySystem` so a dead wolf is lootable. Icons / reference images through
  Tripo Studio (Chrome, https://studio.tripo3d.ai/fr/workspace/generate-image), world models through the Tripo MCP;
  state each generation and its cost first. Raw meat may later feed cooking (`RecipeSO`).

## Climbable ladders (spec-climbable-ladders-arrival-towers, 2026-12-21)

- **Fight record at a door:** `CaptureFight` saves the raw position of an NPC in the middle of a door crossing (ladders are
  handled through `TryGetStandPoint`). Older than the ladders.
- **`Intercepting` compares flat distance:** a toll collector standing under the player on a deck would count as arrived. No
  toll gate stands under a deck today.
- **`SceneLoader.SpawnPlayerAtPoint`** moves the player with the CharacterController enabled (project rule: disable, place,
  enable). Older than the ladders.

## Wolf meadow (spec-area-1-wolf-meadow, 2026-12-22)

- **`Game/Undergrowth`:** no second directional light, light layers or cookies, no lamp shadows; the vertex path would need
  a look if Screen Space Shadows is ever added.
- **`LakeShoreParts`** reads its file without the finite and I/O checks `WolfMeadowParts` now has.
- **The body's triangle count (5,200) and the calf's (2,900)** are each written in two Blender scripts; a test catches a mismatch.

## Garrison (spec-area-1-garrison, 2026-12-22)

- **Watchman and sergeant.** `Spot_Garrison_Watchman` (tower deck) and `Spot_Garrison_Sergeant` (its room) are placed and
  unused. Until men stand there, nobody is awake inside 08-14 and 22-06.
- **What the closed rooms hold.** Loot, locks and keys for the armoury, the ledger room and the grain store: later quests.
- **`RampGate/FieldsGate/Pieces/Hurdle`** was removed by hand and is not a saved hand edit: the next Sites run brings it
  back. Save it in the Hand Edits window first. Sites has not been run on the live scene since the garrison was seated.
- **Left out of the art pass:** kennels, barber-surgeon, workers' graves, muster board.
- **`GarrisonBuilder`** does not refuse a mesh listed twice in its parts file, or a light with an unknown or repeated name
  (the script writes neither), and builds without a warning when StartingTown is closed, when hand-moved poses can't be checked.

## Felling and Black Firs (spec-area-1-design-felling-black-firs, 2026-12-22)

- ~~**Climbing the mountain wall.** A player who keeps jumping climbs any bare rock face, up to the wall's firs (y 90). The
  whole valley has it (`Editor/World/CLAUDE.md`, Climbability). A slope slide in `PlayerController` would close it without
  invisible walls; it would touch the fight pit, the goat track and the cliffs of every site.~~ -- resolved by spec-player-steep-slope-slide (2026-12-26).
- **Rock streaks.** The mountain wall's rock still repeats in vertical streaks outside the Black Firs' stretch (west wall behind
  the wood camp): each region's spec treats its own.
- **Camp paint drift.** 145 paint cells of the camp's window changed with the terrain run (rock for mud or grass on steep
  parts): 111 on the lake shore (x 40..80, z 0..40), 34 by the arrival gate (x -60..-20, z 20..60). Today's rules differ from
  the paint saved before.
- **New undergrowth kinds need code.** Heather (the Heath), reeds and sedge (the Wet Ground) have no place in
  `Area1WoodRules.Cover`, `Stand` and `Area1WoodPlanter.Kinds`. Move the kinds into `wilds.json` with the first region that
  needs one.
- **No test pins the meadow's accepted trunks** on the project's own data (only on made-up ground), nor the terrain run's
  "model missing" error.
- **The meadow's old logs (`Wood_Log_01`) have no collider:** the player walks through them.

## Old Beeches (spec-area-1-design-old-beeches, 2026-12-22)

- **The camp square is not seen from the watchtower.** Seven of today's trees south of the river, between (-93, 77) and
  (-48, 56), hide it. They stand in the future Commons: cut them there and check the line from (-334, 218), eye 13.7 m.
- **The hunting camp's fire is not seen from the docks:** the ground between hides it. Only the hunter's fire shows from there.
- **`RampGate/FieldsGate/Pieces/Hurdle`** came back with this Sites run and was removed again by hand: it still needs a saved hand edit.
- **The lake shore's 120 paint cells** (x 70..120, z 10..20) turned to rock again and were put back from the snapshot again. Every
  terrain run will do it until the rule or the saved paint is settled.

## From the ladder, face and sparring batch (2026-12-22)

- ~~**Worker clothes, shirt chips at the fingers**~~ — done 2026-12-22: `OutfitHandGraft` drops them, and the cuff's skin flaps (`PIPELINE.md` → worker clothes).
- ~~**Garrison and tavern ladders without a skin**~~ — done by spec-area-1-short-measure (2026-12-22): both wear `LadderSkin_HutWood`.
- ~~**Two quarry workers without a bed**~~ — done 2026-12-22: a Sites run had replaced the Stoneworks yard and its beds; `StoneworksBuilder.SettleMasons` links them again on every run, `NpcBedDataTests` guards every sleeper.
- **Pack campfire with a missing script:** `SM_FireCamp_01b` (HouseForge, `Outskirts`) logs "referenced script is missing" for `Point Light (9)` at every load.

## The Short Measure (spec-area-1-short-measure, 2026-12-22)

- **Life in the tavern:** a keeper, guests with routines, paid rooms (the beds are furniture), food and ale to buy, loot, locks and keys.
- ~~**Carpenters' shop and timber yard**~~ — done by spec-area-1-timber-yard (2026-12-23).
- ~~**Decals stand at their cap (300 of 300)**~~ — `MAX_DECALS` is 325 since spec-area-1-timber-yard, 314 used.
- **Hearths have coals but no flames, chimneys no smoke** (every built site).
- **Stale hand-edit row `Garrison/GrainStore`** in `hand-edits.json`: matches nothing now; untick it in the Hand Edits window.
- **`ShortMeasureBuilder` after a changed `HOLES`:** the place command only opens and sinks; the old cells stay open and low, and nothing says so.
- **Model and parts file from two script runs** (one restored from git) are paired without a warning in the generated-prefab builders; `BrokenStretchBuilder`
  compares triangle counts, the others don't.
- **Graybox tavern:** its one door gives on the garrison yard and the hatch's hole lies open beside it. Only stands when the prefab or model is missing.
- **Tight corners on NavMesh paths:** the service stair's rail foot and the cellar stair's low end. Watch the first NPC who uses them.

## The wolf den's inside (spec-wolf-den-interior, 2026-12-22)

- **The place command only opens terrain cells:** after moving or shrinking `den.hole` in `wilds.json`, the old cells stay open until a full terrain run.
- **Den sizes in two places:** `Area1WolfDen` (bake boxes, link, chamber point) and `WolfMeadowTests` repeat numbers of `build_wolf_meadow.py`. The command's walk check catches a mismatch, nothing prevents it.
- **Execute line of sight starts lower while sneaking** (`PlayerExecution` uses the capsule's centre, now 0.63 m): a low prop between the player and a knocked-out NPC hides [F].
- **Roof probe ignores anything with a Rigidbody**, kinematic ones too (NPC bones need that): a future moving platform or cart would not count as a roof.

## The fort keep and the underkeep (spec-area-1-fort-keep-interior, 2026-12-23)

- **More dungeon:** done 2026-12-30 (`spec-area-1-fort-dungeon.md`). Tables, chests and beds in keep and dungeon are furniture without loot.
- **The roof (vista V3)** has no reward and no fast way down.
- **Nobody watches the keep's two wall-walk doors**, and the archway stands unguarded for two to three in-game minutes at 06:00 and 18:00.
- **No boot prints or puddle at the archway:** the decals stand at their cap (300 of 300).
- **`FortKeepBuilder` after a changed `HOLES`:** old cells stay open and their corners low (same as `ShortMeasureBuilder` and the wolf den). One shared
  helper that remembers what it cut would settle all three.
- **Fixed pieces:** Sites and Hand Edits accept a moved `Keep` or `Underkeep`; only the place command refuses it.
- **Stale prefab:** a parts file newer than the built prefab is not noticed when only holes, hinges or restricted boxes changed. A door or area
  renamed or reparented by hand is hung a second time, with the same save id.
- **Rock plan after a hand move:** rocks are named by list index and a group's origin is its first rock, so a new plan can shift a moved rock or group
  (`FortWestCliff`, `FortSideEntrance`).
- **`fort_ground.json` is older than the ground by the postern** (x 23..27, z −34.5..−29.5, up to 0.7 m): a new capture reshapes the east and back walls' feet.
- **Climbing in the keep:** for about 4 % of the climb frames the camera is one floor above or below the player (inside the tower, a floor between).
- **Four "manager != NULL" assertions** in the console during quick Play restarts on 2026-12-22, not traced; none in the last Play session.

## The timber yard and sick house (spec-area-1-timber-yard, 2026-12-23)

- **The healer:** who sets the bones, his bed and hours, patients in the ward, what the treatment room and the medicine cupboard hold.
- **Nobody works the saw:** no sawing clip (two men, one above and one below).
- **Stale ground capture:** no generated-prefab builder notices a terrain sculpted after its ground capture: the pieces would float or sink
  with every test green. One shared check (live heights against the capture) would cover all sites.
- **Stale prefab:** `CanSeat` does not notice a parts file newer than the prefab when only Not Walkable volumes, lamps, lights, rocks or
  a box's turn changed (all generated-prefab builders). A hash of the parts file kept in the prefab would.
- **Stale hand-edit rows `TimberYard/CharcoalClamp`, `Logs_Clamp`, `SeasoningShed`** in `hand-edits.json`: they serve the graybox fallback only.

## The camp cast (spec-camp-polish-and-life, 2026-12-23)

- ~~**The bandit on the wood camp road kills the woodcutters**~~ — done 2026-12-23: his round is a loop north of the road (−108..−124, 46..62). The
  5 h walk replayed without a skip: all three arrive unhurt, never closer than 28 m to him.
- ~~**Steps of 0.5 m** (stilt hut, twin hut, sick house), **grass through floors, the same straw mat in every hut, dark sleeping shed and warehouse
  cellar**~~ — done 2026-12-23.
- **The gang house is still the heaviest view** (24.4 ms at noon after its buried lanterns, 26.5 with them): NPCs in view about 3 ms, terrain foliage
  3 ms, point-light shadows 2 ms, sun shadow 1.5 ms. The furnishing costs nothing there; what is left needs a visual choice.
- ~~**The Short Measure's hatch ladder has no NavMesh at its foot**~~ — done 2026-12-27: the cellar's sacks stood in the shaft's mouth and the bake
  dropped its floor. They stand between the chest and the crates now. In Play an NPC climbed it from the cellar, and no ladder warns on load.
- **The garrison's Watchman sees nobody on the ground:** the tower's deck and breastwork hide everything within his 8 m sight range. Kept, as it leaves
  the night way into the garrison open; a longer sight range for a man on a tower would make him a real danger.
- **Weak spots of the seven new heads:** hard hairline at the temples (Doctor, WorkerF, GuardC), smudged brow (GuardD), dark cheek folds
  (WorkerG), faint seam (WorkerE).
- **The inner gate's leaves are still graybox** (two brown panels in every view of the square), as are the flags' emblem and the Farm: left for a
  design decision.
- **Not tested with a real key press or by ear:** the pass's Play checks call the game's own methods, and the test player made no footstep noise, so
  owners hearing a trespasser behind them is unchecked. The bunks have no sleeper yet.

## Playtest 2026-12-23, second sitting (specs of 2026-12-23)

- **Voss's second line about the belongings has no voice** (`Text_Warden_Belongings_Excuse`): recording costs ElevenLabs credits, ask first.
- **The Blacksmith's and Joiner's paintings show tools that are not in their belongings** (hammer, chisels): the lists use items the game has.
- **Four of 156 seats have no floor near their approach** (two over 1.2 m off: `Seat_KitStool_0` at (-12.1, 4.1, -20.6), `Seat_KitStool_1` at
  (41.3, 2.1, 56.9)): the player slides onto them instead of walking up.
- **A save made between accepting Brann's run and taking its bundles loses them** (`RunCrate` became `BasementCrate`): the quest can't be
  finished from it. Accepted: neither of the saves on this machine is in that state, and no build is out.

## The farm (spec-area-1-tithe-barn, spec-area-1-farm-yard-house-fields, 2026-12-25)

- [Done 2026-12-30, spec-ox-livestock] **The animals are real.** Left: nobody reacts when one is hit (`spec-livestock-crime.md`, draft), no recipe uses raw beef,
  and the meat and hide reuse the wolf's models in other colours.
- **The barn's roof can be reached** by a running jump from the lip of the fort's ramp, over its rail. A dead end; closing it needs a barrier
  along some 15 m of the ramp.
- **Nothing to steal yet:** the barn's bins, the tally table and the manager's house have no container. The house is unrestricted until then.
- **Decals stand at 324 of 325** (`CampDecalRules.MAX_DECALS`): the next site needs a higher cap or shorter routes.
- **An NPC still in the barn at 20:00** is shut in until morning (`ClockDoors`): only a chase takes one there.

## Starter weapons (spec-starter-weapons, 2026-12-25)

- **`FactStock` doesn't check that its owner is alive:** with Keel dead when the player joins the Company, the bow, 50 arrows and Flamberge
  land on his body and can be looted for free. Aldric's lockpicks (`Cook_LockpickStock`) have the same gap. Skip the stock, still setting the
  done fact, when the inventory's owner is dead.

## Valley reshape and the Halt (spec-area-1-reshape-valley, spec-area-1-design-the-halt, 2026-12-26)

- **A Sites run loses hand work:** the Stoneworks huts' eight bed anchors (`WorkshopYard/Pieces/Hut_0..3/FloorBed`) go and a removed hurdle comes back
  (`RampGate/FieldsGate/Pieces/Hurdle`). Save both as hand edits or make the builder keep them before the next run.
- **The quarry has no light at night**, so its two lookouts show nothing after dark; its eleven clearings are empty.
- **The Halt's plateau is in the wall's shade all day** and reads very dark: for its site pass, with rock over the back wall's stretched texture.
- ***Sealed Passage* was not played through on the new ground:** the goat track itself moved 0 m, and its walk was tested.
- **Two old viewpoint lines are now cut by ground as well as trees** (the west pass from V2, V3 and V6; the wood camp from V6): felling trees won't open them.

## Company hunting camp and giant rat (2026-12-26)

- **No voices:** Corvin's new lines and the two hunters' are silent; recording costs ElevenLabs credits, ask first.
- **What takes the snares past the sixth** is still open: the elite's spec picks up `WorldFact_SnareLine_HolesSeen` and Corvin's "if you find one of my stakes, tell me where".
- **Not measured or tested:** the camp's frame time, a save and load in the middle of either quest, a rat fight with real input.
- **Hides and pelts have no buyer at the camp**, though its men skin game all day.

## From spec-player-block-front-arc (2026-12-27)

- **NPCs kick a guard they stand behind:** `EntityCombatTactics` and `EntityBrain` read the player's `IsGuarding` without his facing, so a
  Trained or Expert fighter behind him may still choose the guard-breaking kick though a combo would land. Tuning, not a fault.

## From spec-camp-district-names-marks-post (2026-12-27)

- **A sign's name can show over the canteen's alley fence:** the fence's collider is lower than its boards, so nothing blocks the look (people's names do the same there).
- **Options → Interface → Focus names** also hides the signs' names, but its description only speaks of people and creatures. Player text: the user's word first.
- **At night** only the marks near a light can be seen; the names still show on the dark ones. Lanterns by the ways in belong to the wall values step of the districts.
- **The interaction prompt can cover a sign's name** when a door stands right beside the mark (East Court gateway).
- **Not watched in Play:** the arrival escort passing the signpost (2.5 m from its nearest point, off the NavMesh, no rebake).
- **Hobb's three new lines** are ticked Voiced but not recorded.

## From spec-camp-district-landmarks (2026-12-27)

- **`SignNames.IsHidden` tests only the first collider hit:** when that is the signpost's own pole, a wall behind it hides nothing. Low.
- **The guard post's yard fire**, outside the log wall, still has a pot on a spit. Nobody is sent there by "the kettle" today.

## From spec-farm-manager-bed-clear-of-wall (2026-12-27)

- **Other beds stand a little in a wall**, measured on all 87: `ShortMeasure/Interior/Dormitory/Bed_WorkerPallet_2` 0.20 m into the kitchen
  partition; ten others 0.07–0.10 m (Warren, East Court bunkhouse, fort keep, gang house, the tavern keeper's bed). Not looked at from the far side.

## Split from spec-quest-directions (2026-12-27)

Source: `docs/World/Areas/area-001/quest-directions.md` → *Texts outside the quests*. Reuse the place wording settled in `spec-quest-directions`; each is its own spec.

- **Vague directions in dialogue:** the lines that say "by the fire", "the Corner", "the gang's tent" or "down there" with nothing else (Marten, Gerrit, Hobb, Aldo).
  New lines need the user's approval. Hobb's are recorded: a changed one is a subtitle until recorded again (ElevenLabs credits, ask first).
- **Glossary places:** clarify *Walter*, *Pascal*, *Ansel*, *Night guard* and *Wretches' perch*; add the canteen, The Short Measure, the garrison, the timber yard, the
  sick house and the Company store.

## From spec-quest-directions review (2026-12-28)

Found by the review, older than the change unless marked *(new text)*. All are journal texts or quest wiring; new wording needs the user's approval.

- ~~**The Sweepings** *(new text)*: step 1 says "Walter or Pascal", but Pascal takes the grain only once Walter has been taken to the fort (`Mem_Jory_Sweepings`).~~ Fixed 2026-12-28.
- ~~**The Sealed Passage** *(new text)*: "south wall", where every other text says "south face".~~ Fixed 2026-12-28.
- **Hours missing** *(new text)*: ~~Marten (*Lighter Work* step 1), Basile (*Something for the Shakes*)~~ (fixed 2026-12-28), Walter (sits 06-22, in bed when Zoller fishes).
- **Hand-in people with no place:** Ansel (*The Snoring Guard*), Rocco (*Five a Boat*), Florian (arena quests: after a loss or a missed evening the player must pay him again).
- ~~**The Warden's Errand:** before the player has spoken to Brossard, NEXT already says to hand out the notices, and nothing says where he is.~~
  Reworded 2026-12-28.
- **A Pair of Crutches:** once Walter is taken, NEXT still sends the player to him. The note above it now says where Pascal is, but not that he takes the crutches.
- ~~**Counted Twice, Lighter Work:** a later step done first leaves NEXT on step 1 (Pim and Vogel close their topic once the thief is caught), so the later leads never show.~~
  Fixed 2026-12-29 (`JournalPageModel.NextLead` skips a step the player went past).
- **Lighter Work step 2:** joining the Company is not enough to enter the ledger room: it is legal only during Brossard's book errand.
- **Down at the Docks, Five a Boat:** no failed part for Basile's or Emil's death, so NEXT or the entry keeps pointing to a dead man.
- **`WardensErrand.md`, `HiddenStash.md`** quote no journal texts, so `/quests:audit` cannot compare them.

## Monster warning (2026-12-29, `spec-monster-visible-warning.md`)

Found by the review, older than the change, visible now that the warning has a pose.

- **Height difference:** `EntityPerception` detects on flat distance, `EntityBrain.HandleWarning` holds the warning on 3D distance. A player inside the
  detection range on the flat but beyond it in 3D (wolf: 9.5 m away and 3.1 m higher) is noticed, dropped and noticed again every few seconds: the pose
  twitches, and a resting wolf gets up each time. The sound is skipped in that case. Fix: flat distance in both checks (changes when a warning ends).
- **Staggered while warning** (an arrow): the warning pose stays on during the stagger, because `HandleStanceBroken` never clears `IsWarning`.
- **Warning to charge:** `Warning` leaves through `Idle` (0.25 s) then `Run`, while the body already moves. A direct transition would fix the slide.
- **Group:** creatures that notice more than 0.4 s apart each make their sound, and the clips last 1.2-2.8 s. To judge in a playtest; the cue's cooldown is the setting.

## Monster bites (2026-12-29, `spec-monster-bite-tells.md`)

Found by the review by reading, older than the change, not seen in Play.

- **Bites from off-screen creatures:** the monsters' Animator culling mode is *Cull Update Transforms*. When no camera sees the creature (behind the player), its bones may
  stop moving while its attack events still run, so `Hitbox_Bite` would test from its last visible pose: a wrong hit or a miss. First check: a creature biting from behind.
  Fix: *Always Animate* on the three variants.

## Hero avatar arm T-pose (2026-12-29, `spec-hero-avatar-arm-t-pose.md`)

Values fitted while the arms were held too close (2026-11-24 to 2026-12-29), left as they are:

- **Bow sheathe**: the draw is settled (new `sheathedPose`, 5 cm jump), but the bow jumps 9.7 cm when put away (4.9 before the fix). Releasing it later (0.42
  instead of 0.325 of `Standing Disarm Bow`) brings it to 7 cm; `HumanoidTemplateControllerTests` pins the time.
- **Door push** (`WalkUpConfig.doorHandSide` 0.22): the hand now lands 7 cm further toward the leaf's free edge. About 0.29 puts it back; `DoorSwingTests` has its own copy.
- **`warm thankful`**: the hand on the heart stops 4.5 cm from the bare chest (it was 0.7). Its `Fixes` share (0.8) can go up, then *Build Dialogue Gestures*.
- **Chopping and mining**: the hands moved 5-7 cm; the tools against the block and the rock were not checked.
- **Thumbs**: 3-5 mm away from where the hand poses were tuned, other fingertips under 2 mm (the finger axes follow the arm's T-pose). Grips still close.
- **Attack clearances** in `BAKE_RECIPES.md` (hand to blade, shield in the body during hits) were measured before the fix.

## spec-npc-heavy-blow-tells (2026-12-29)

- **Two-handed NPC combos can end without the finisher warning.** An armed NPC rolls up to 3 hits, but the two-handed set has 2 and its second clip has no
  `ComboWindowOpen`: on a 3-hit roll, hit 2 ends the combo with no grunt and no slow wind-up. No NPC carries a two-handed weapon today. Fix, before one does: cap the
  roll in `EntityBrain.ExecuteAttack` at the steps the wielded archetype has.

## Company yard (2026-12-29, `spec-area-1-company-yard.md`)

- **The tailor and the carter:** people, routines, dialogue, shop, beds in use, the tailor's hearth. The parts file already holds their anchors (bed, loom, counter
  inside and outside, bunk, wagon, board, well).
- **The board and the well** can't be used: no muster in the morning, no water to draw.
- **The tailor's shears** show no building name: `SignNames` only knows the signs of `camp-marks.json`.
- **Older ways up the fort's cliff**, there before the yard: the `Decor` rocks at x 11..15 (`SM_bigRockA_a1 (4)`, `SM_fenceA_a1`, `SM_bigRockB_a1 (5)`) and
  `FortWestCliff/Rocks_North`, and the bare slope at x 12..14, z −25..−21, which goes up with every rock switched off. Closing the cliff means steepening that
  slope and changing the older rocks along with the yard's `Rocks_CliffFoot`: one job of its own, to ask the user about. The route ends on a public path.
- **`FightPitBuilder.HandEdits` finds a site's instance with `GameObject.Find`**: rebuilding a prefab while its root is switched off, or another scene is open, skips
  the rescue of hand-moved poses without a word. Every site that uses it.

## Rocco's chests (2026-12-30, `spec-rocco-two-chests-gang-house.md`)

- **Gang keys given back after a theft go into the catcher's inventory**, not back into `BrannsStash`: only `isQuestItem` goods return to their chest
  (`EntityBrain`, `StolenGoodsLedger.TakeOutQuestItems`), and `Key_GangTunnel` / `Key_GangBasement` are not quest items. To settle with the big robbery of Rocco.
- **`ContainerTakeFact` matches the item type only:** a player who puts their own bread in Rocco's chest and takes it back sets
  `WorldFact_HiddenStash_Taken`, and so does looting him once he is dead.

## Rocky way to the balcony (2026-12-30, `spec-gang-house-balcony-passage.md`)

- **Over the palisade by the roof**, there before this work: from the big rock by the wilderness gate (`SM_Rock_06 (25)`) one jumps onto the gang house's roof, and
  from the roof over the gang fence. Closing it means moving that rock: to ask the user about.
- **A full `Build Area 1 Palisade Foot` run changes two places far from here**: it adds a `sw-out` strip that is missing today and drops the `gang-bank` scree.
  Look at both before keeping a full run.

## Rocco on the ramp (2026-12-30, `spec-rocco-on-the-ramp-restricted-house.md`)

- **Two beds and a box in the forbidden room belong to nobody:** `Bed_WorkerPallet_0` / `_1` offer a plain "Sleep", and emptying the locked
  `GangHouseBunkBox` is no theft. Older than the restricted area. Give them to `NPC_StashOwner`, or say whose they are.
- **Cesare** stands on the deck 06-19 but owns no part of `RA_GangHouse`: he never reacts to somebody in the house.

## Fort dungeon (2026-12-30, `spec-area-1-fort-dungeon.md`)

- **Nobody holds the three keys** (`Key_FortDungeon`, `Key_FortDungeonCells`, `Key_FortDungeonDeep`), so the deep level can't be reached in normal play until the quests give them.
- **Waiting for the explorers' group:** where their base stands in the bailey, and what lies on the workroom's five empty stands.
- **No automatic test** of the key-only branch in `DoorSystem` and `ContainerSystem`, nor of `FortDungeonBuilder.Place` (rerun and refusals were tried by hand).
- **NPC door keys:** 7 of the 8 `DoorNavAreas` slots are used. A ninth key closes its doors to every NPC, with one warning: raise the count before that.
- **The quarry cleft's `CompanyDoor`** has a door link that never joins the NavMesh (both ends on a slope), so no NPC can cross it. Older than this work; found 2026-12-30.

## Pass night camp (2026-12-31, `spec-area-1-pass-night-camp.md`)

- ~~**No sound of running water** at the camp's falls and stream.~~ Added 2026-12-31 (`MountainLife`, `Brook_NightCamp`).
- **Theo's line does not fit his way:** "We'll go around behind the bedrolls, so the sergeant doesn't see us" (`Text_Theo_Offer_Yes`, `Text_Theo_Bridge_Yes`, `PassCast.cs`), while he walks west along the road.
- **Awnings are brown** (off-white in the artworks), and at night the shelf is very dark.
- **Nothing to find on the first step** at the end of the hidden scramble yet: the plan keeps room for something small.
- **The rest of the pass was only searched for climbs by ground samples**, but for the walls beside the camp in the west, which hold. The method that found the camp's way out is in `Editor/World/CLAUDE.md` → Mountain pass.

## Nordic mountains (2026-12-31, `spec-area-1-nordic-mountains.md`)

- **The valley's lower walls still show upright folds** in slanting light. More crags, or a mesh skin like `PalisadeFoot/Banks`, would break them up.
- **The way back up the road is open**: the user designs what stops the player there.
- **Not tried by hand:** looting a hare, roasting its meat, the balance of the mountain sounds.

## North arm (2027-01-01, `spec-area-1-design-north-arm.md`)

- **The valley map in the game still shows the river without its way out north** (`Tools/UI/build_map_art.py`, `RIVER` and the mountains' outline; `Item_MapOfTheValley`).
- **`pass-crags.json` was corrected by hand** where the gorge bed rose: `pass_crags.py` was not run again. A fresh run may place some rocks of the pass differently.
- **The arm has no sound of its own** and its water stands still: the one `Water_Volume` has no current there.
- **The docks' barge talk** (about 20 texts) is still the open point of `docs/World/Story/introduction.md`.

## Pass ruins (2027-01-02, `spec-area-1-pass-ruins.md`)

- **The broken ledge's gaps can be walked round:** from the arch's foot the player finds steps onto the crest of `LedgeFace` (about (−698, 61.6, 84.2), then along y 62.5 to 65.5) and hops past the missing stones, both ways.
  Older than the ruins, and the same with them switched off. Raising the rib's west end in `pass_rocks.py` would close it: a change to the ledge, so the user decides.
- **Old saves:** the old den (z 46 to 54) lies under the mountain now. A save made in there loads the player under the ground (`PlayerSaveAdapter.Teleport` checks nothing), and a goblin killed there gets its
  body back inside the rock (`SaveableObject.PlaceAt`).
- **The mountains round the night camp** can be climbed by patient jumping, to y 147, with or without the ruins.
- **The interior** is the user's: the hall's blocked back door (x −673, z 57) is where more rooms can start.
