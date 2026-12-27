# Ranged & NPC equipment — EntityArcher, NpcArmament

> Read when touching `EntityArcher`, `BowAimCorrection` on NPCs, `NpcArmament` (loadout, weapon vs fists, draw / sheathe,
> ranged switch, weapon loot, save) or the receiver's `WeaponSwap` event.
> Specs: `spec-ai-ranged-combat-style`, `spec-npc-equipment`, `spec-npc-equipment-save`.

---

## Ranged (EntityArcher)

- **Opt-in by data:** a `BowSO` in `NPCEntity._startingEquipment` + a `CombatStyleSO` (its "Ranged" values) + ammo (the bow's
  `ammoItem`) in the NPC `InventorySystem` + `EntityArcher` and `BowAimCorrection` on the root (`NPC_base Variant`). The
  bandit: Hunting Bow + Axe, 12 `Item_Arrow` (scene `_startingItems`), `DisengageRange` 18. Esteban Ibarra (LeadHunter): Hunting Bow alone, 12 arrows;
  with no melee weapon he falls back to his fists.
- **Weapon choice** (`CombatTacticsRules.WantsRanged`, at each decision; `ShouldDecideWeaponMode`: never while holding a
  token or while a switch plays out): `CanUseRanged` = a wieldable bow, ammo left, **faction-hostile** target (brawls /
  aggro-only fights stay melee), no fists request → bow from `rangedSwitchDistance`,
  melee below `meleeSwitchDistance`, kept inside the band and during `weaponSwitchCooldown`; losing the bow / ammo → melee at
  once. Requests `NpcArmament.SetRanged` (see **NPC equipment** below). Spacing follows the **requested** mode during the switch clips.
- **Ranged branch of `Decide`** (after Drink — Drink outranks Shoot): held token → Shoot; beyond `preferredRange` +
  `approachMargin` → Approach; inside `rangedBackOffDistance` → BackOff (kite); `ShotReady` (bow in hand, off `shotCooldown`,
  ammo, clear line of fire) + free token → **Shoot**; else Circle on the `preferredRange` ring. Shots take a token from the
  **same pool** as melee swings (held only for the ~1.5 s shot).
- **Shoot:** tactics hold the agent still and face the target + `CombatConfigSO.npcAimStanceYaw` (side-on); `EntityArcher`
  sets `IsAiming` (re-pushed every frame), the nock comes from `SMB_BowAimState` → `EntityAnimationEventReceiver`
  (`IBowNockListener`) or the `bowNockTimeout` watchdog (a forced nock skips `BowFire`), the arrow leaves `aimTime` after the
  nock (the tell), the bow stays up `npcBowReleaseHold` for the Fire clip, then lowers; token released, circle. Watchdog =
  `npcBowNockTimeout`. Dropped with no arrow (ammo is spent at the release) by: a drink wish (checked at the decision interval
  — Drink outranks Shoot), `EndTactics` / retarget, the target dying / going down, a line of fire closed at the release (the
  clear-shot sweep runs again there).
- **Arrow:** `ArrowProjectile` (owner = the NPC) aimed at the target's body height × `npcAimHeightFraction` (CharacterController
  / NavMeshAgent), led by the smoothed target velocity × flight time × `leadFactor`, spread `shotSpreadAngle`
  (`BowSpreadMath.SampleCone`). Clear-shot sweep (`npcClearShotRadius`) before a shot: the first collider must be the target, a
  hostile body or nothing — a wall or a non-hostile body → circle. Hit = `EntityMeleeAttacker.IsHostileTarget` filter (a
  non-hostile absorbs it), then `TryReceiveHit(shooter)`: `NotBlocked` → `NotifyHitBy` + `TakeDamage(AttackDamage +
  bow.damageBonus, shooter)` + stance (`bow.ResolvedStanceDamage`); `Blocked` → blocker `ApplyBlockedStanceDamage`;
  `PerfectBlock` / `Dodged` → nothing for the shooter. Sound via `EntityMeleeAttacker.PlayHitSound`, hit effect via `PlayHitEffect` (Pierce, flight velocity = launch → hit point).
- **No guard while a bow is wielded** — the bow bumps the shield into the inventory, so `ShieldInHand` is false (`EntityGuard`); no melee swing (`IsAttackReady`; `HandleAttack` — a fight the tactics
  don't drive asks `SetRanged(false)` instead). Target lead velocity is smoothed with `npcTargetVelocitySmoothTime`
  (frame-rate independent). The clear-shot sweep skips corpses (the arrow does too) and holds the shot if its buffer fills.
- **Spine aim:** `BowAimCorrection` reads `EntityArcher` as its `IBowAimSource`; the player's calibration (`_arrowLineLocal` /
  `_arrowOriginLocal`) fits the `base_hero` NPC rig — measured ≈ 2° average error in play. Re-calibrate both if the rig changes.
- **Perception LOS ignores the entity's own colliders** (all entities) — the side-on aim swings the archer's own head (ragdoll
  collider) into the eye ray, which would otherwise drop it into the last-seen chase mid-shot. A full hit buffer counts as blocked.
- `BowAimCorrection` sits on every `NPC_base Variant`; it returns before capturing the pose while idle and resets (no writes)
  once the animator is off (ragdoll at death mid-aim).

---

## NPC equipment (NpcArmament)

- `NPC_base Variant` root: `EquipmentSystem` (`_npcOwned` = no warnings for the unwired player channels / `PlayerStats`),
  `EquipmentVisuals` (the base hero's 5 sockets, `base_hero` body, `mixamorig:Hips`, default controller `Humanoid_Base`,
  **`_onEquipmentChanged` / `_onVisualsRefreshed` unwired**) and `NpcArmament`, which refreshes the visuals directly.
- **Loadout:** `NPCEntity._startingEquipment` is added to the NPC inventory and equipped in `NpcArmament.Start` (skipped on a
  corpse). Equipped items leave the inventory → not lootable while up (weapon + shield return to it when down, see
  **Down**). Guards (all `Faction_Company`: CompanyGuard_ArrivalLeft /
  Right, DockGuard, WarehouseGuard, Zoller, Warden, BarnGuard Vogel) wear `Armor_CompanyGrunt` + `Weapon_ShortIronSword` + `Shield_KiteWoodShield`;
  the bandit carries `Weapon_HuntingBow` + `Weapon_Axe` + `Shield_RoundWoodShield` (shields equipped after weapons — see `COMBAT.md` → Blocking). A `BowSO` next to a melee weapon is **added to the inventory but not equipped** (fights
  start with the melee weapon).
- **Own weapons only (spec-npc-fighting-tiers):** the inventory also holds a trader's shop stock (the Storekeeper's bow,
  arrows and Flamberge, once the player is a Company member), so `CarriedBow` and the melee fallback (`DesiredWeapon`: ranged switch, waking with the weapon
  looted) only take a weapon listed in the NPC's `_startingEquipment` (`IsOwnWeapon`); the equipped one always counts. Ammo
  is read from the whole inventory. Tests: `NpcArmamentTests`.
- **Ranged switch:** `SetRanged(bool)` → `AdvanceWeaponChange` in `Update`, one step at a time,
  while `IsSwitchingWeapon` covers the clips: waits (switching, attacking, staggered, aiming, down) → sheathes a drawn weapon →
  swaps the equipped weapon while sheathed (`Unequip` + `Equip`) → `Rebuild` (bow override controller, draw in combat). Bow
  wielded = **no hitbox registered** (`RemoveAllHitboxes`). `CarriedBow` / `AmmoCount` / `IsRanged` / `RangedRequested` /
  `IsChangingWeapon`. **`RangedRequested` re-syncs to the wielded weapon** in `ApplyMode` whenever no change is pending and no
  fists are requested (wake-up, save restore, end of a fists fight, a bow without a visual) — a stale request once left an
  NPC circling with a bow it couldn't swing. Waking with the dropped weapon looted → another carried weapon (melee first, else
  the bow), else fists. Leaving combat keeps the current weapon.
- **Mode:** armed (weapon equipped with a `WeaponHitbox` under its visual → registered as `Weapon`, weapon animator override)
  unless the current fight asked for fists — `EntityBrain.StartBrawl(target, useFists: true)` (the arrival sequence's
  Warden → Fabien beating, the arena, a `DialogueBrawl`) — or there is no weapon: `Unarmed` + `UnarmedLeft` + the default controller. **Weapon and
  fists are never registered together** (sword clips fire `HitboxEnable` with an empty id = every hitbox). The fists request ends with the fight
  (`SetCombatState(false)`). Every fight is armed by default, brawls included.
- **Controller swaps** (`EquipmentVisuals.ForceDefaultController` / `Refresh`) reset every animator parameter and state:
  `NpcArmament` re-pushes `IsInCombat` and calls `EntityMeleeAttacker.ResetAttackStates()` (attack states restart without
  SMB exits — a stuck counter blocks every attack). Never swapped while unconscious / dead (it would stand the body up),
  attacking or in a stagger / knockdown — a mode change then waits (`_modePending`, applied in `Update`). A re-enabled
  NPC rebuilds its mode in `OnEnable` (the visual and its hitbox were recreated).
- **Draw / sheathe:** armed NPCs play the clips on combat entry / exit (`AIAnimationDriver.TriggerWeaponSwitch`); the visual
  moves on `WeaponSwap`, or after `CombatConfigSO.weaponSwitchTimeout / weaponSwitchAnimSpeed`. `HandleAttack` waits while
  `IsSwitchingWeapon`.
- **Down:** knockout / death → `OnDowned`: weapon and shield unequipped into the inventory (lootable; the shield is kept
  as `_stowedShield`, spec-npc-shield-loot-on-down), visuals removed with `Refresh(false)` (controller kept), armor stays
  equipped (not lootable). `RegainedConsciousness` → `OnWokeUp`: the weapon still in the inventory is re-equipped, a looted
  one → another carried weapon, else fists; then `EquipCarriedShield` (shield back if not looted and the offhand is free); full refresh.
  A held night torch is unequipped into the inventory too (lootable, light gone); the wake-up rebuild takes it back at night.
- **Night torch** (spec-npc-night-torch): `NpcRoutine._torchAtNight` → `SetTorchWanted` every poll. `SyncOffhand` is the one
  place that decides the offhand: `ShouldHoldTorch(wanted, _fightOffhand, HasOwnShield)` (pure, tested). Torch held → the
  own shield is pushed into the inventory and remembered as `_stowedShield`; the torch item is `_nightTorch` (`Item_Torch` on
  `NPC_base Variant`), **granted when the inventory holds none** (a looted one is re-granted — accepted). `_fightOffhand` is
  a latch: set when a weapon is drawn in combat (draw `WeaponSwap`, `CompleteWeaponSwitch`) → the shield replaces the torch;
  kept through mid-fight weapon changes (no torch flash between melee ↔ bow clips); cleared out of combat once sheathed
  (sheathe `WeaponSwap`) or when the fight turns to fists. **Fists, no weapon or no own shield → the torch stays** (a shield
  is only held next to a drawn weapon). Runs from `SetTorchWanted`, `OnCombatStateChanged`, `CompleteWeaponSwitch` and the
  end of `ApplyMode` (every rebuild); never while down (stored, applied on wake) nor inactive (`OnEnable`'s rebuild
  re-syncs). Only the night torch is ever taken off (an authored torch stays). Only `EquipmentVisuals.RefreshOffhand()` is
  rebuilt (no weapon visual / hitbox / controller change), so a swap mid-draw is safe. By night the shield's armor bonus
  is gone until the draw (it sits in the inventory). **Every shield re-equip path must leave a held torch alone**: `EquipCarriedShield` needs an empty
  offhand, `ReEquipCarriedStartingShield` stows the starting shield next to a saved torch. NPC torch lights cast no shadows
  (`EquipmentVisuals._torchShadows` off on the variant). Swaps are instant (no clip yet).
- **Saved:** `SaveableObject` captures `NpcArmament.Equipped` + `DroppedWeapon` (`ObjectSaveData.equipped` / `droppedWeaponId`, via the shared `EquipmentSaveConverter`) once `HasLoadout` (null before
  `Start`, so a corpse hidden at load keeps its authored armor). No catalog → restore skipped, authored loadout kept. Restore runs after `Start`, so
  `RestoreLoadout` replaces the granted loadout (`RestoreEquipped` never touches the already-restored inventory) and sets
  `_loadoutRestored` so a corpse whose `Start` runs later doesn't grant again. Knockout isn't saved: a living NPC saved while
  down loads standing and re-equips its dropped weapon if its inventory still holds it; a corpse keeps it as loot.
  `equipped == null` (old save / no armament) → the loadout is granted as before. Rocco (`NPC_StashOwner`) has no loadout.
- **`WeaponSwap` event:** `EntityAnimationEventReceiver.WeaponSwap(AnimationEvent)` (draw / sheathe clips) →
  `NpcArmament.CompleteWeaponSwitch(fromDraw)` — draw vs sheathe read from the firing state name (`Draw_State` /
  `Sheathe_State` in `Humanoid_Template`; **renaming them** makes a superseded clip's event complete a reversed switch); no
  armament → no-op.
