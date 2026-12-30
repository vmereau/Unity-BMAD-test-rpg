# Interaction — focus, theft, trespass, harvest, doors, beds

> Read when touching `InteractionSystem`, `InteractionFocus`, `InteractionHighlight`, `Ownership`,
> `StolenGoodsTracker`, `RestrictedArea(Rules)`, `Harvestable`, doors / locks (`DoorInteractable`, `DoorSystem`,
> `DoorLatch`, `Lockable`, `LockpickRules`) or `Bed` / `SleepSystem` / `SleepRules`.
> The lock pattern and lockpick gate shared by doors and containers live in `CLAUDE.md` → Locks.

---

## InteractionSystem

Player-side raycast (no focus / E while dead, incapacitated or `IsScriptedHold`) that finds the focused
`IInteractable` and dispatches `Interact()`. `_raycastMask` (Interactable + Harvestable) picks candidates only.

- **Reach:** the screen-centre ray is advanced to its point closest to `_reachOrigin` (Player `CameraTarget`,
  `InteractionFocus.ReachStartDistance`) and `InteractionConfig.interactionRange` (3) counts from there — the orbit
  camera sits metres behind the player, so a camera-origin range broke floor pickups (name tags still count from the
  camera).
- **Occlusion** is a separate per-candidate `Physics.Raycast` toward each hit point (from the reach-ray origin for
  the interaction scan, from the camera for name tags) on `_occlusionMask` (Default; triggers ignored, stops 0.05 m
  short via `InteractionFocus.OcclusionProbeLength`) — applied to both scans, so walls must be on Default (or a layer
  added to the mask) with a collider. A blocker belonging to the candidate itself (its Default model collider) doesn't
  count. Humanoid NPC ragdoll bones are on Default, so an NPC body in front occludes. Convex `MeshCollider` props occlude
  anything placed inside their hull (items on a lower shelf / in an open crate).
- **Closed doors occlude** (spec-closed-door-blocks-focus): a second probe on `_raycastMask`
  (`InteractionSystem.IsBehindClosedDoor`, non-alloc) hides a candidate behind a **closed** `DoorInteractable` leaf
  (`IsOpen` false; a door swinging open already counts as open), unless the candidate is that door or its own
  `DoorLatch` (`InteractionFocus.DoorBlocksCandidate`). A candidate the scan starts inside (distance-0 hit, e.g. an
  NPC's 0.5 m talk capsule reaching through the leaf the player stands against) gets only this door probe, aimed at
  its bounds centre (`IsOverlapBehindClosedDoor`). Other Interactable-layer objects (containers, NPC capsules) still
  never occlude: items sit on and in containers.
- **Focus:** on focus change **or** an in-place verb/name change (e.g. a corpse becoming lootable) it toggles the
  target's `InteractionHighlight`, sets the global outline color, tints the crosshair and raises
  `OnInteractionFocusChanged` (`InteractionFocusData { target, verb, name, illegal }`, target null = no focus) for the
  HUD prompt card. Legality is part of change detection (an owner dying flips it in place).
- **Theft hook:** on E, if the target's sibling `Ownership.IsIllegal` (re-evaluated at press time) it raises
  `OnTheftCommitted` (`TheftCommittedData { theftId, thief, position, owner, kind, objectName, item, itemCount,
  sourceInventory }` — item × count for a pickup (1) / harvest (yield), the container's inventory for a container
  theft), `theftId` from a static counter reset on play) **before** `Interact()` — a pickup destroys itself. An [E] that only stops the
  walk to a target (`PlayerWalkUp.Ignores`), or stood him up from a seat this frame, does nothing at all.
- After `Interact()` it forces a rescan next frame (closes the double-pickup window). `OnDisable` clears focus before
  its `_input` guard. No `OnGUI`.

## InteractionFocus

**Static, pure.** Focus-change detection, verb/name resolution, `IsAlive` (Unity fake-null for destroyed targets),
layer-bit math, outline/crosshair color selection. Tested directly by `InteractionSystemTests`.

## InteractionHighlight

**Opt-in** outline on an interactable root. `_targets` = renderers to outline (empty → all child
`MeshRenderer`/`SkinnedMeshRenderer`, collected in `Awake`); optional `_overrideColor`/`_color`. `SetHighlighted` ORs /
clears the `Outline` rendering-layer bit (materials never swapped). Static `AnyHighlighted` lets
`InteractionOutlineFeature` skip its passes; `OnDisable` clears a stale bit/count.

---

## Ownership & theft

**`Ownership`** — owner marker (`NPCEntity _owner`) on an `ItemPickup` / `Harvestable` (both `TheftKind.Item`) /
`ContainerInteractable` / `DoorInteractable` root; `Kind` (`TheftKind`) derived from the sibling in `Awake`.
`IsIllegal` = owned and owner's `NPCEntity.KilledFact` not set in `WorldStateManager` (null fact → always illegal,
warned), except an **open** door (closing is free). Pure rule `IsIllegalInteraction` (`OwnershipTests`). Illegal focus
→ red prompt + `InteractionConfig.illegalOutlineColor` outline (wins over the per-object colour); `ItemPickup` /
`Harvestable` verb becomes `Steal`, containers / doors keep theirs. Interactables never know about witnesses. Locked
owned doors / containers: the attempt itself is the theft.

**Legal window** (spec-container-open-fact-and-legal-ownership; WarehouseInventory P3): optional `_legalWhile` /
`_legalUntil` (`Fact[]`, any type, computed allowed: a `QuestFact` Started / Completed / Failed). Interacting is legal
while ALL of `_legalWhile` are true and NONE of `_legalUntil` are; legal then means no red prompt, no
`OnTheftCommitted`, so no witness reaction and nothing in `StolenGoodsLedger`. Both lists empty = no window; only
`_legalUntil` filled = legal until one turns true. An empty slot keeps the window **closed** (a broken reference never
loosens it; `Awake` warns); no `WorldStateManager` → closed. Read at every `IsIllegal` (focus scan and E press), so the
prompt flips in place when the quest starts or ends. The window sits beside the other rules (owner killed, open door,
latch), it never makes an interaction illegal. Pure `IsLegalWindowOpen` + `IsIllegalInteraction(..., legalWindow)`
(`OwnershipTests`). **Shunned** (spec-faction-9-close-slice-1): while the owner NPC's combat or service faction shuns the
player (`ShunnedRules.ShunningFaction`, live), the window counts as closed, as a restricted area's (`ShunnedBehaviorTests`). Not indexed by the Quest Explorer. A container's legality is decided at the E press only: if the
window closes while its loot window is open (quest completes / fails meanwhile), the rest of that visit's takes stay
legal, and a theft raised before the window opened keeps tracking takes until another container opens.

**`StolenGoodsTracker`** — on `Player.prefab`. Records each theft's goods in the static `Game.Core.StolenGoodsLedger`
(theft id → item counts + gold amount, runtime only, reset on play; `StolenGoodsLedgerTests`): the pickup / harvest
item × count at the theft, and for an owned container every unit later taken from it (`OnContainerItemTaken` matched
on the remembered `sourceInventory`, `GoldItemSO` → gold amount) until any other container opens or this one reopens
without a theft (`OnContainerOpenRequested`); `OnLoadStarted` clears the whole ledger. The player's `InventorySystem` /
`GoldSystem` answer `OnStolenGoodsRequested` (`StolenGoodsRequest`: query or take, clamped to what is still carried).
Consumers: `EntityBrain` theft return (`Scripts/AI/PERCEPTION.md` → Theft return).

**`TheftIds.Next()`** — the one incident counter (reset on play), shared by `InteractionSystem.RaiseTheft` and
`PlayerPickpocket`. **`IInteractable.IsIllegalAction`** (default false; `EntityPresence` declares it `virtual` so
`NPCPresence` can override — a subclass member alone doesn't replace an interface default) is ORed into the focus
`illegal` flag: red prompt / outline for a theft verb with no `Ownership` behind it.

**Disabled verbs (spec-npc-interaction-prompt-unify).** `IInteractable.DisabledReason` (default "", `virtual` on
`EntityPresence` for the same reason) non-empty = the verb still shows, dimmed, with the reason under it
(`InteractionFocusData.disabledReason`, part of `HasFocusChanged`), and `InteractionSystem.LateUpdate` never calls
`Interact()` on E (re-read at press time). The target must keep `CanInteract` true to hold the focus. Only NPCs use it
today (disabled Pickpocket); the HUD's execute row uses the same look (`Scripts/UI/HUD/CLAUDE.md` → InteractionPromptUI).
**One NPC, one focus:** an unconscious body takes focus even with nothing to loot (`EntityPresence.CanInteract` =
`IsLootable || IsExecutable`), with an empty verb — the card then shows only `[F] Execute`, which follows the focus too.

---

## Pickpocketing (spec-pickpocket-core)

- **Pockets:** the coins layer = the NPC's `GoldSystem` purse (its trade purse, taken whole) + any `GoldItemSO` stacks
  in its inventory (coins the player paid it). Other items only through an optional `PickpocketPockets` on the NPC root
  (`ItemSO` + `PocketDepth` Light / Heavy). Real holdings, no refill; NPC inventory and gold are saved, so a robbed mark
  stays robbed. Purses: StartingTown workers 3–80 g, the four shop NPCs (Storekeeper, Blacksmith, Cook, KitchenHand) 500.
  A mark with neither inventory nor purse never shows the prompt.
- **Tier:** `PlayerPickpocket` publishes it to the static `PickpocketGate` (+ the config) on enable / `Start` /
  `OnSkillLearned` / `OnLoadFinished` — `NPCPresence` never reads `PlayerSkills` (Locks rule). `Clear(publisher)` on disable
  only clears what that instance published. Tier None unless config, skills, inventory, gold and the request channel are wired. Skills
  `beginner_pickpocket` (coins + Light) / `expert_pickpocket` (+ Heavy, ×1.5 reach speed, earlier tell).
- **Prompt** (`NPCPresence.PickpocketState`, cached per frame, pure `PickpocketRules.Evaluate` →
  `PickpocketPrompt` Hidden / Available / TooFar / NothingToSteal, spec-npc-interaction-prompt-unify). **Intent**
  (`HasIntent`): player sneaking + trained, mark alive / out of combat / not hostile, `EntityBrain.GetPickpocketMarkState`
  ≠ **Alert** (Idle / Patrolling → Standing / Walking by agent speed, Sleeping → Asleep; Alert while reacting —
  suspicious, warning, searching, watching, pursuing, confronting, intercepting, looting — or glaring after a catch), not
  `IsSuspicious`, `EntityBrain.SeesTheftBy(player)` false (the mark's own theft sight, so the eye and the gate agree). No
  intent → Hidden: Talk / Wake as usual. With intent "Pickpocket" **always** replaces Wake / Talk: nothing reachable at
  the tier (or no inventory / purse) → disabled "Target has nothing to pickpocket" (wins: walking closer won't help);
  flat distance > `reach` 1.5 m → disabled "Too far from target"; else Available (`CanPickpocket`), red, and E raises
  `OnPickpocketRequested` (`PickpocketRequest.mark`), wired on `NPC_base Variant`. A disabled one never falls back to
  Talk. Unwired channel / no config / attempt running → Hidden.
- **Attempt** (`PlayerPickpocket.Update`, scaled time): hold `Player.Interact`; steps = the non-empty reachable layers,
  each at its **fixed depth** (coins 1, light 2, heavy 3 × `layerTime`, `PickpocketRules.ReachTime`) — an emptied purse
  doesn't make the next layer cheaper, so one layer per attempt is no shortcut. Difficulty `D` = state base − DEX × 0.005
  − Expert 0.15 (clamped); notice = lerp(2 s, 0.7 s, D), twitch `tellLead` before it (cue `Cue_PickpocketTwitch`; a long
  frame is held on the twitch once, `AdvanceHold`). The notice wins over a release on the same frame. Release → take every
  reached layer; held to the notice, the mark's sight turning on, or a sleeping mark waking → caught
  (`EntityBrain.HandlePickpocketCaught`), nothing taken. Mark alert / gone, the player down / held / executing, the cursor
  unlocked (tabs don't pause) or `OnLoadStarted` → dropped, nothing happens. Leaving reach or sneak = release. The attempt
  is marked over before the take / catch runs (an exception can't re-resolve it). `D` 0 → one tap takes all. Pure rules +
  `PickpocketRulesTests`.
- **Take:** purse → player `GoldSystem.Add`; items → player `AddItems` (units that don't fit go back). One
  `TheftCommitted` per stack, kind `Pickpocket`, owner = the mark + `ownerObject` = its root (the purse is recorded as
  `config.goldItem` units) → `StolenGoodsLedger` with the mark as **return target** (`StolenGoodsTracker` →
  `SetReturnTo`); bystanders chase and ask it back, and the goods go back to the mark (purse refilled); the mark ignores
  incidents it owns. Result toast through
  `OnTitledToast` ("PICKPOCKETED · NAME" / "50 coins, Rusty key"; "CAUGHT · NAME" / "Nothing taken").
- **Consequences** (spec-pickpocket-consequence-notes, -npc-lacks-item-fact): the take writes nothing. A computed
  `NpcLacksItemFact` (NPC + item) is true while the NPC's live inventory holds none of the item — pickpocketed, looted
  from its body, or not returned (a give-back makes it false again; copies the player got elsewhere don't count; false
  while the NPC isn't loaded). It finds the NPC through `PersistentID.TryGetActive` (enabled NPC instances by
  `NPCEntity`, registered in `OnEnable`). No toast: a quest note reading it shows in the log ("Ketch no longer has his
  tunnel key. He can't use the tunnel."). A stolen door key also re-gates the NPC's paths by itself (`NpcDoorUser` key
  poll). Quest Explorer V26 flags an entry the NPC needs (key to a `DoorNavLink` door) with no such
  note.
- Tuning: `Data/Config/PickpocketConfig.asset` (`PickpocketConfigSO`).
- **Content** (spec-pickpocket-teaching-and-marks): Aldo teaches both tiers (`Data/NPCs/Cook/CLAUDE.md` → Teaching).
  Heavy: Ketch's two gang keys, Emil's tunnel key copy (notes in SmugglersTunnel). Light: the five workers'
  food, Fabien's lockpick and the trinkets (trade goods, `ItemSO.isTradeGood`), listed in `Scenes/STARTING_TOWN.md` → Pickpocket marks.
  Shop purses: Storekeeper 200, Blacksmith 150, Cook 120, KitchenHand 40 (no refill: shop gold only comes back
  when the player buys).

---

## Restricted areas (trespass)

**`RestrictedArea`** — a place the player may not be. Shape = every `BoxCollider` on the GO and its children (triggers
on Ignore Raycast; only center / size are read — **no trigger events**, containment is computed on demand via
`InverseTransformPoint`). Owners = `_ownerEntities` (`NPCEntity`) and / or `_ownerFactions` (`FactionSO`); optional
hours window (`_useHours`, start incl. / end excl., wraps midnight, no `GameClock` → always restricted);
`_warningsBeforeFight` (default 1; 0 = attack on sight): runtime warning memory shared by all owners —
`RecordWarning(expiryHours)` on each scold, `ActiveWarnings` (expire `StealthConfigSO.trespassWarningExpiryHours` = 24
in-game hours after the latest; no clock → never; a save from before it → expired), `ShouldFightTrespasser` (owners
brawl instead of warn / chase / scold), `ClearWarnings()` when the player is knocked out in that fight.
Optional **legal window** (spec-container-put-fact-and-area-legal-window; GangNightRun P2): `_legalWhile` (ALL true) /
`_legalUntil` (ANY true closes it), any `Fact`, same rule as `Ownership` (`Ownership.IsLegalWindowOpen`): while open,
`IsRestrictedNow` is false, so owners don't perceive the player as a trespasser and a running chase drops on its next
check. Both lists empty = unchanged; `_legalUntil` filled alone = legal from the start until one turns true; an empty slot
keeps the window closed (warned in `Awake`). Facts are read only inside the hours window, and `TryFindTrespassedArea`
reads them only once the point is inside. A window set as a prefab-instance override (hut areas) is indexed by the Quest
Explorer only while the scene is loaded. Opening the window doesn't stop a brawl already running, and warnings given
before it still count once it closes. **Shunned** (spec-faction-4-shunned-behavior): while a faction of the area — an
`_ownerFactions` entry, or an `_ownerEntities` NPC's combat or service faction (`AreaFactions`, built once) — shuns the
player, the legal window counts as closed (read live); the hours window still applies. Tests: `RestrictedAreaLegalWindowTests`, `ShunnedBehaviorTests`. Quest Explorer readers `[Area legal]` / `[Area legal until]` (the latter is a closer, like
`[Legal until]`).

- Static active list + `TryFindTrespassedArea(point, entity, faction, out area)` (owned, restricted now, contains).
  `StartGrace(s)` (owners ignore it, closes the open incident), `OpenIncident()` (negative ids so they never collide
  with `InteractionSystem`'s positive theft ids). Runtime only, not saved. Wire-box gizmos (orange, red = attack on
  sight or warnings recorded in play).
- The reaction lives in `EntityPerception` / `EntityBrain` (`Scripts/AI/PERCEPTION.md` → Trespass).
- **Owners of neutral NPCs go in `_ownerEntities`, never `_ownerFactions`:** `Faction_Neutral` holds most workers, so
  listing it makes all of them owners (e.g. `RA_GangBasement` lists `NPC_StashOwner`, not Rocco's faction).
- Owners hear through floors: an owner right above or below an area (Ketch on the deck under Rocco's balcony, `RA_GangHouse`) hears a
  walking trespasser there and goes Suspicious / searches, but only catches one he can path to.
- Place areas under the scene root `RestrictedAreas`, never inside a tool-built root — except the worker hut shells,
  whose builder creates an inactive `RestrictedArea` child itself (`Prefabs/World/Huts/CLAUDE.md`).

**`RestrictedAreaRules`** — **static, pure.** `IsInsideBox`, `IsRestrictedHour` (uses `GameTime.IsHourInWindow`,
shared with `NpcRoutineSchedule`), `IsRestricted` (hours × legal window), `IsOwner`, `ActiveWarnings` (expiry), `ShouldFight` (threshold).
`RestrictedAreaRulesTests`.

---

## Harvestable

Fixed world resource (plant…) on layer Harvestable (9): prompt `Harvest` (`Steal` when a sibling `Ownership` is
illegal → `TheftKind.Item`), name tag = `_item.itemName`. `Interact()` adds `_yieldCount` items, `MarkConsumed`s its
`SaveableObject`, destroys itself — never regrows. Pure `ResolvePrompt` / `ClampYield` (`HarvestableTests`). Prefab
contract: `Prefabs/CLAUDE.md`.

---

## Doors & locks

**`DoorInteractable` / `DoorSystem`** — `IInteractable` door that rotates its `Visual` child open/closed
(re-closeable). Unlocked doors toggle locally; locked doors raise `OnDoorOpenRequested` to the player-side
`DoorSystem`, which owns `PlayerSkills` + the player `InventorySystem` and runs the lockpick gate (`CLAUDE.md` →
Locks) before unlock+open.

**Which way it swings** (spec-door-and-seat-walk-up): away from whoever opens it, NPCs included. `ToggleOpen(opener)` takes the
opener's position, pure `DoorSwing` (`DoorSwingTests`) gives the side, the leaf's middle and the point the hand pushes; the side is
saved (`IsReversed`). `_swingsBothWays` off = the authored way only: for a leaf whose other side is built shut (`Door_WestWalk`,
`Door_NorthWalk`, `TunnelDoor_Cellar`, `HiddenDoor`), set by their builders. A new door against a wall or a tunnel needs it off.

**Opening it by hand:** the player walks up and pushes. `DoorSystem` hands an allowed request to its sibling
`IDoorOpener` (`PlayerDoorOpening` on `Player.prefab`): `PlayerWalkUp` to a point in front of the handle, clip `Activity_open door` (or its mirrored `… left`, by the hinge
side), the leaf moves at `doorPushTime`. The lock is checked at the press, so a refused door causes no walk. No short walk to it
(`WalkUpConfig.walk.longest`): it opens at once. Closing has no walk. Tuning: `Data/Config/WalkUpConfig`.

**`Lockable`** — reusable lock-data holder (`IsLocked`, `RequiredSkillId`, `LockedPrompt`, optional `KeyItem`) +
`Unlock()`. Single source of lock truth shared by doors and containers via `GetComponent`; absence = never locked.
Every locked lock but a barred or key-only one must set `_requiredSkill` (`Awake` warns otherwise; resolvers then require only the lockpick).

**`LockpickRules`** — **static, pure.** `Evaluate(hasKey, hasSkill, lockpickCount)` → `Key` (checked first) /
`Success` / `MissingSkill` / `MissingLockpick` (skill checked before the lockpick, so missing both reports only the
skill; the 2-arg overload skips the key) + `FailureMessage` toast text. Tested by `LockpickRulesTests`.

**Key-only locks** (`Lockable._isKeyOnly`, doors and containers) — the key opens it, no skill or lockpick does: without the key,
`LockpickResult.MissingKey` and its toast. It needs a `_keyItem` and no `_requiredSkill`. Used by the fort dungeon's deep door.

**Barred doors** (`Lockable._isBarred`) — locked by a bar: no key, skill or lockpick, only the door's `DoorLatch`. `IsBarred` and the
hidden `KeyItem` end with the unlock. The latch's optional `_shownWhileLocked` is the bar itself, hidden once it is lifted.

**`ClockDoors`** — leaves on hinges that follow `GameClock.Active` (open and shut hour), not saved. Asks `NpcDoorUser.AnyoneWhere`
before and during a swing: by position, since an NPC has no solid collider on the `Characters` layer (a physics query on that
mask finds the player and wolves only). Holds its decision while a save loads: the player is put in place after the region's first frames.

**`DoorLatch`** — `IInteractable` on a locked door's inner face (own collider on Interactable): "Lift the latch"
unlocks + opens `_door` with no skill / key / pick. Interactable only while the door is locked and the player is on its
+Z side (`IsOnLatchSide`), so it can't be reached through the door. It registers with its door in `Awake`; while it
`CanInteract`, the door leaf defers to it (`DoorInteractable.DefersToLatch`: latch prompt and action, and `Ownership`
treats it as legal), so focusing the leaf from inside is never a theft and spends no pick. Optional `_unlatchedFact`
(WorldFact) is set on lift; indexed by the Quest Explorer as a setter. Used by the quarry cleft door.

### NPCs and doors (spec-npc-door-traversal)

- **Doorway cut + link.** `Door Base` carries `NavCut` (Not Walkable `NavMeshModifierVolume`, 1.1 × 2.4 × 0.3 m over the
  closed leaf: in every variant's root frame the leaf runs along +X from the hinge at z 0) and `DoorNavLink`. Before it,
  the bake ran straight under closed and locked leaves, so agents walked through them. In `Start`, `DoorNavLink` builds a
  bidirectional `NavMeshLink` (runtime child `NavLink`) across the leaf's middle; it probes for NavMesh 0.45–1.6 m out
  on each side and sets each end 0.05 m in from the NavMesh's edge (exactly on it, a link may not connect: one cell was cut off); `_authoredEnds` replace the probe on the side they stand on and `_via` points are walked between the ends (the hidden door: out behind the nets to their east end, set by `GangHouseBuilder`); it warns when it finds no end. Its cost is
  `_crossingCost` (10, about 10 m of walking), so NPCs don't cut through houses. **Rebake after changing the cut.**
- **Areas and per-agent gating.** `ProjectSettings/NavMeshAreas`: 3 `Door`, 4 `LockedDoor`, 5–12 `DoorKey1..8`
  (13 `Ladder`, 14 `Burrow`: the wolf den, open to wolves only).
  The link's area follows `Lockable.LockChanged` (`DoorNavRules.LinkArea`): `Door` when unlocked, the key's area when
  locked (`DoorNavAreas.AreaForKey`, assigned first come at runtime, 8 at most, 7 used in StartingTown, overflow warned → `LockedDoor`),
  `LockedDoor` for a lock with no key. `Entity_base`'s agent mask leaves areas 3–12 and 14 out, so monsters never path through
  a door. `NpcDoorUser` (on `NPC_base Variant`) adds `Door` plus the area of each key it carries (polled every 1 s).
  A door it can't open is a wall to its pathfinding. A door the player leaves unlocked opens to every NPC.
- **Crossing.** `NpcDoorUser` turns `autoTraverseOffMeshLink` off and crosses each link itself: it unlocks with the key,
  opens the door, waits `OpenDuration`, walks to the far end at agent speed, then calls `CompleteOffMeshLink`. If it is
  warped, disabled or loses the link mid-way, it aborts and steps onto the nearer end. A stale mask (key just taken)
  makes it warp back to the near end and re-plan. `HumanoidAIAnimationDriver` uses the root's displacement while the
  agent is on a link, so the NPC walks instead of sliding.
- **Restore.** `DoorInteractable.BeginNpcPassage` / `EndNpcPassage` are ref-counted. The first NPC records the state
  it found, and the last one through restores it (`DoorNavRules.RestoreActions`: closes a door it found closed, relocks
  one it found locked, leaves an open door open) once no player or conscious NPC is within 1 m of the leaf, or after
  5 s. A player `Interact` drops the snapshot, so their action stands. `SetOpenImmediate` (load) drops it too.
  `SaveableObject` saves `SavedOpen` / `SavedLocked`, i.e. the found state while a passage holds the door.
- **Review hardening.** While an NPC holds a door, its link's area is left as it was. Changing it rebuilds the link under
  the crossing agent, so the lock change is applied when the last NPC is through (`DoorNavLink.RefreshArea`).
  - The relock is skipped when the player is within 6 m, so a player who slipped in behind is never locked in.
  - `DoorLatch` and the player's `Interact` call `CancelNpcRestore`, so their action stands; the next NPC takes a new
    snapshot.
  - The NPC waits for the leaf to finish swinging, and pushes it open again if it is shut in its face.
  - A knocked-out or dead NPC stops crossing and is put on the nearer end.
  - A turn-back warp re-issues the brain's destination, so the brain doesn't read the warp as arrival.
  - The leaf is measured in its closed pose (`ClosedVisualRotation`), so a door authored or restored open still gets
    its link.

---

## Beds & sleep

**`Bed`** (`Prefabs/World/Beds/` — `Bed_Base` + one variant per look, contract in `Prefabs/CLAUDE.md`; prompt
`Sleep`) raises `OnBedSleepRequested` (`GameEventSO_Void`) — no `SaveableObject` (no state). **NPC beds** (routine
Sleep, `Scripts/AI/NPC/CLAUDE.md` → NPC sleep) also set `_npcApproach` (on the NavMesh, facing the bed) and
`_npcSleepAnchor` (root pose for the sleeping clip, `IsNpcBed`); while an NPC lies in it (`Occupant`, `TryOccupy` /
`Release`) `CanInteract` is false. Owned beds (`Ownership`, `TheftKind.Other`) outline red and count as theft on use.

**`SleepSystem`** — player-side (on `Player.prefab`; `_gameClock` is a Core.unity override). Refuses while dead or
with a live hostile (`TargetRegistry.FindClosestHostile`) within `TimeConfigSO.sleepHostileRadius` → `OnSleepRefused`
toast; otherwise opens `SleepUI`, **re-gates on the click**, computes the wake time **at the click** (the clock runs
during the fade), then at the black of the fade `GameClock.SkipTo(wake)` (skipped if the clock already passed it) +
full heal (any duration).

**`SleepRules`** (pure, `SleepRulesTests`): hour picker math — `DefaultHour(now)` = the next full hour, `WakeTime(targetHour, now)` = next `HH:00` (current
hour → same hour tomorrow), `HoursUntil` (label, rounded up), `StepHour` (wraps 0–23).

Beds only — no wait-anywhere.

## Seats (spec-npc-activities-seats)

**`Seat`** (one per place: a bench has two or three; prefabs `Prefabs/World/Seats/`, contract in `Prefabs/CLAUDE.md`; prompt
`Sit`) is like an NPC bed: `_approach` (ground, on the NavMesh, facing out) and `_sitAnchor` (root pose for the sit clip:
the seat's surface − 0.36 m, facing out), `Occupant` / `TryOccupy` / `Release` (`CanInteract` false while taken),
`_sitState` (Base state played while seated, default `Activity_sit idle relaxed`). Stateless, never saved.
`Interact()` raises `OnSeatRequested` (`GameEventSO_SeatRequest`) → **`PlayerSeating`** (on `Player.prefab`): refused
while busy, weapon drawn (`IsInCombat`), aggroed, airborne, swimming, drinking or dodging. He walks to the approach
(`PlayerWalkUp`), turns his back, then `Activity_stand to sit` plays while the root eases onto the anchor (`WalkUpConfig`:
`sitMoveStart`, `sitMoveSpeed`), then the seat's own state; `SetSeated(true, hash)` from the start of the clip. No way to walk
there: he slides from where he stands. **Any action stands up** (move, jump, attack,
dodge, interact, block, crouch, R, Q, F, action bar 1–6; not on the sit frame, and only after the cursor has been locked
two frames so a menu click doesn't count) → body on the approach. Also stands on death, incapacitation, a scripted hold,
aggro, or the seat taken / disabled. A save while seated stores the approach pose; a load stands up first. NPC use:
`Scripts/AI/NPC/CLAUDE.md` → Routine activities.
