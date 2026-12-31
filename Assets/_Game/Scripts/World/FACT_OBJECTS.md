# Fact objects — world objects driven by facts and the clock

> Read when touching `WorldFactTrigger(Rules)`, `FactRemovedObject(Rules)`, `FactSeizure(Rules)`, `ContainerTakeFact`,
> `ContainerOpenFact` or `ClockNightLight`. Fact types and keys: `Data/Facts/CLAUDE.md`.

---

## WorldFactTrigger

Sets `_fact` (WorldFact) once when the player (`TargetRegistry.Player`) stands inside any child `BoxCollider` (trigger,
Ignore Raycast; center / size only). Polled every `_pollInterval` with `RestrictedAreaRules.IsInsideBox`: the project
has no `OnTriggerEnter`. Idles while the fact is true, and during a load (`SaveSystem.IsLoading`): the facts come back
before the player is moved, so a player who died inside the box would set the fact again.

Optional gates, all checked in the same poll as the box (spec-gated-world-fact-trigger):

- **required fact** (`_requiredFact`, any `Fact` via `GetFact`, null = no gate; spec-barn-guard-night-gate, e.g.
  `BarnDoorTrigger` needs `QuestFact_TitheBarnShortfall_Started`),
- **hour window** (`_useHours`, start incl. / end excl., wraps midnight, read from `GameClock.Active`; **no clock →
  never fires**, unlike `RestrictedArea`),
- **required NPC** (`_requiredNpc` scene `EntityBrain`: present = non-null + active in hierarchy, not `IsDead` /
  `IsUnconscious`, placed per `NpcPlacementGate`: `Anywhere`, `InRoutineBlock` = its `NpcRoutine` (same GO or a child)
  is not `IsSuspended` and `CurrentBlock.label` equals `_routineBlockLabel` (passes while still walking there; no
  block with that label → warning), `NearSpot` = flat distance to `_spot` ≤ `_spotRadius`, the one for "he is really
  there").
- **extra required NPCs** (`_extraRequiredNpcs`, spec-smuggling-discovery-triggers-and-basement-area): more scene
  `EntityBrain`s checked with the **same** placement rule, spot and label as `_requiredNpc`; the gate passes only when
  every configured NPC passes (`WorldFactTriggerRules.AllNpcsPass`). An empty / Missing slot → warning, and it counts as
  an NPC that never passes (a broken reference blocks the gate, never loosens it); a repeated NPC → warning, counted
  once. `_requiredNpc` may stay empty when only the list is filled. NearSpot is a **flat** distance: an NPC on a floor right
  above the spot passes too.

Misconfigured gate (no `EntityHealth` on the NPC, NearSpot without spot, InRoutineBlock without label / routine) →
error, disabled; hours start == end → warning (all day); no clock → one info log. Pure `WorldFactTriggerRules`
(`WorldFactTriggerRulesTests`). Indexed by the Quest Explorer as a setter (`_fact` only).

---

## SnareCheck

A snare the player looks at once (spec-company-hunting-camp, `/Quests/SnareLine`): sets `_checkedFact`, puts `_catch` (optional) in the bag and hides
`_catchVisual`. Until `_allowedOnce` is true the verb is greyed out with `_notAllowedReason` ("Not your snare"). Checked = the fact is true, so a load
restores it without a `PersistentID`. Needs layer Interactable, a trigger collider, and an `InteractionHighlight` for the outline. The Quest Explorer
indexes `_checkedFact` as a setter. `SnareCheckTests`.

---

## FactRemovedObject / FactRemovedObjectRules

Hides `_target` while `_fact` (**any** `Fact`, stored or computed: World, Dialogue, Quest, `ElapsedFact`…) is true,
shows it again when false — only a target **it** hid (`_hiddenByMe`), so another system's hiding is never undone
(spec-fact-driven-npc-removal). Optional `_anyOfFacts` (spec-fact-driven-seizure): hidden while `_fact` **or** any of
them is true, and a fact event on any of their keys triggers the read; an empty slot warns and is skipped.

- **`_shownWhileTrue`** turns it round: the target shows only while one of the facts is true (what a quest brings: Walter's crutches,
  `WretchesShelves/Seats/WatCrutches`). Leave the target active in the scene; `Start` hides it.
- Read through `WorldStateManager.GetFact` on `Start`, on `OnWorldFactChanged` (key match) and every `_pollInterval`
  (1 s): Quest / Skill / Stat facts raise no fact event. An `ElapsedFact` raises its event when its delay ends
  (`WorldStateManager.Update`), so a sleep skip lands on the next frame, and the `Start` read re-registers the deadline
  after a load. A matching fact event only zeroes the poll timer: the hide happens on the next `Update`, outside the
  dispatch, so the NPC's own `NPCMemoryComponent` still hears the change.
- Sits on a parent of the target, so it keeps listening. Facts load before the region, so `Start` covers a load.
  Without Core the target stays until one loads.
- **NPC target** (`EntityHealth` on `_target` itself — a wrapper with the entity below logs an error and is treated as
  a blocker; e.g. Vogel / Pim leaving 12 h after a report): never touched once dead (`IsDead` or its `KilledFact` set:
  corpse and loot stay with `PersistentID` / `SaveableObject`), **waits** while `EntityBrain.IsInCombat`,
  `IsChasingThief` (Pursuing / Confronting: not combat, and the scold line has no requester to close) or
  `IsUnconscious` (re-checked by the poll), then `NPCPresence.RequestDialogueClose()` (closes its dialogue and its
  trade window) and `SetActive(false)`. `EntityBrain.OnDisable` gets it out of bed and frees the `Bed`;
  `SaveableObject.Restore` only reactivates killed entities, so it stays gone after a reload. Not a kill: no
  KilledFact, no XP.
- Pure `FactRemovedObjectRules.Decide` → `None / Hide / Show / Wait` (`FactRemovedObjectRulesTests`). Indexed by the
  Quest Explorer as a **reader** (`[Removes]`).
- Optional `_runtimeCarve`: a `NavMeshObstacle` left disabled in the scene and enabled in `Awake`, because a bake cuts
  an enabled carving obstacle into the NavMesh.

---

## FactSeizure / FactSeizureRules

Seizes goods once **any** of `_facts` is true (spec-fact-driven-seizure; SmugglersTunnel P7, `SmugglersTunnel/Seizure`):
every slot of `_containers` whose item is not in `_spareItems` is removed whole, and each `_purses` `GoldSystem` is
emptied (`TakeAll`). Everything goes into `_destination` (purse gold as `_goldItem` coins), or is destroyed when it has
none (warning; also when the destination refuses part of it). Then it sets `_doneFact` (WorldFact) and disables itself.

- **The done fact is its only memory**, saved with the facts: once true it never runs again, so a reload, a second
  trigger fact or items put back into a seized container change nothing. No save field: facts restore before the
  region, and the seizure never runs while `SaveSystem.IsLoading` (the saved inventories land one frame after the
  region, in `SaveableObject.Restore`): a load is checked again on the first poll after it.
- **No save between the fact and the seizure:** a matching fact event (value true) calls `SaveSystem.BlockSaving(this)`
  until the seizure ran or the facts turned out false (also released in `OnDisable`). Without it, an autosave or F5 in
  the frame the report choice closes the dialogue would save "trigger true, done false", and loading it would seize
  the authored contents and then have the restore put the saved goods back, with the done fact already set.
- Same read pattern as `FactRemovedObject`: `Start`, fact event on any trigger key (applied on the next `Update`) and a
  1 s poll for computed facts (a computed trigger raises no event, so it gets no save block). Missing facts / done
  fact / event → error, disabled. A deleted item asset in a slot is left in place with a warning; a destination also
  listed in `_containers` is not emptied (warning).
- Props that should vanish with the seizure key a `FactRemovedObject` on the **done fact**, not the trigger facts, so
  the props and the inventories never disagree (the gang basement's `Goods/BasementStores`).
- Slots are taken highest index first (`FactSeizureRules.PlanTakes`), so a removal never shifts a slot still to take.
- Nobody is removed or hurt. Pure `FactSeizureRules` (`FactSeizureRulesTests`). Quest Explorer: `_facts` readers
  (`[Seizes]`), `_doneFact` setter.

---

## FactStock / FactStockRules

Adds `_items` (`{item, count}` entries) to `_inventory` once **any** of `_facts` is true, then sets `_doneFact`
(WorldFact) and disables itself (spec-cook-beer-shop; root `Cook_LockpickStock`: Aldo's lockpicks join his shop
once `SkillFact_BeginnerLockpicking_Learned` is true; `NPCs/Company/Storekeeper_WeaponStock`: Conti's bow, arrows and Flamberge
once `FactionMemberFact_Company` is true, spec-starter-weapons). `FactSeizure`'s twin: same done-fact memory, `IsLoading` skip
(the saved inventory lands one frame after the region), save block between a matching fact event and the stock, 1 s
poll for computed facts (a `SkillFact` raises no event, so Aldo's grant gets no save block: a save in that second
holds "skill true, done false" and the grant simply lands again after the load). Entries with no item or a count ≤ 0 are skipped; an inventory
that takes fewer warns and the rest is dropped. Lives on its own GameObject, not on the NPC. Pure `FactStockRules`
(`FactStockRulesTests`). Quest Explorer: `_facts` readers (`[Stocks]`), `_doneFact` setter. With `_pickedOriginBelongings` (the origin
catalog) set, it also adds the picked origin's `belongings` (root `Quests/StolenBelongings`, spec-stolen-belongings-quest).

---

## ContainerTakeFact

Listens to `OnContainerItemTaken`, matches its sibling inventory and authored item allowlist, and sets its WorldFact
once. It never derives progress from inventory-change or container-open events, which also happen on restore or
unsuccessful attempts. Quest Explorer indexes these setters in loaded and closed scenes (source `ContainerTake`).

---

## ContainerOpenFact

Sets its `_fact` (WorldFact, saved with the facts) the first time the player opens its sibling `ContainerInteractable`
(spec-container-open-fact-and-legal-ownership; WarehouseInventory P2, the crate "checked" facts). It listens to
`ContainerInteractable.Opened`, which `ContainerSystem` raises through `NotifyOpened()` **after** `ContainerUI.Open`,
i.e. past the lock gate: a failed lockpick / missing-key attempt and a save restore never set it. Not derived from
`OnContainerOpenRequested` (raised before the lock check). Idles once the fact is true. No fact → error, disabled.
Corpse loot (`EntityPresence`, no `ContainerInteractable`) never raises `Opened`. Quest Explorer: `_fact` setter
(`[Open]`) in loaded and closed scenes (`_fact` only; `_requiredFact` is not indexed, as for `WorldFactTrigger`). Tests:
`ContainerOpenFactTests`. Optional `_requiredFact` (any `Fact`, computed allowed, null = no gate): an open while it is
false is ignored and not remembered, so the first open after it turns true counts (WarehouseInventory crates:
`QuestFact_WarehouseInventory_Started`). A Missing slot (deleted asset) blocks every open (warned in `Awake`), never
loosens it. Without it, any first open counts, legal or not, before or after a quest. Add the component to each scene instance with `_fact` set there: closed scenes are scanned as text and a `_fact`
set as a prefab-instance override is not read (same limit as `ContainerTakeFact`).

---

## ContainerPutFact

Sets its `_fact` (WorldFact) once the player has stowed the listed goods in its sibling `InventorySystem`
(spec-container-put-fact-and-area-legal-window; GangNightRun P1, the run's drop crate). It listens to
`OnContainerItemPut` (`ContainerItemPutData { targetInventory, item, count }`), raised **only** by
`ContainerUI.PutItems`, once per successful put: seizures (`FactSeizure`), stock (`FactStock`), save restores and NPC moves
never raise it. On a put of a **listed** good into its own inventory (a put of anything else never counts) it records when the fact is unset, the optional `_requiredFact` is true
**at that moment** (pull, so an `HourWindowFact` works; Missing slot blocks, as `ContainerOpenFact`) and the inventory
holds at least each `_items` count (`HoldsAll`, all entries). Goods stowed while the required fact is false don't count
until the next put after it turns true (take one out, put it back). No event / fact / valid item list → error, disabled.
Quest items can't be put in a container (`ItemSO.CanPlayerPart`), so the listed goods must be normal items. Quest
Explorer: `_fact` setter (`[Put]`) in loaded and closed scenes (`_requiredFact` not indexed; a `_fact` set as a
prefab-instance override is only seen while the scene is loaded, as `ContainerTakeFact`). `ContainerUI` raises the event
before repainting, so a fact reaction that moves the crate's goods shows at once. Tests: `ContainerPutFactTests`.

---

## ReadableObject

A thing to read, on layer Interactable with its own collider. `_pages` = facts (`onlyIf`, all true) + a `StartDialogueNode`; the first page that fits opens, with
`_title` as its name. Answers set facts as usual, and an answer with no next node puts it down. Nobody speaks, so **no answer can be gated by
a memory**: write one page per case. First use: `Quests/BetterWorkBetterFood/MovingList`, pages in `Data/Readables/MovingList/`.

---

## WorkShift

A dialogue choice with `_signal` (`closesDialogue`, no `nextNode`) starts it: black screen with `_sound`, the clock skips `_hours`, `_doneFact` is set,
the player stands in front of `_npc`, and the first closing topic whose fact is true opens. Uses `SleepSystem.PassTime`: the sleep's fade and
skip without its healing, refused with an enemy near. Keep the closing topics in the NPC's memories too: the talk can be cut short.
First use: the big saw (`OtherEndOfTheSaw`).

---

## ClockNightLight

Fades a `Light` and its additive glow quads with `1 - DayNightMath.Daylight`, polled from `GameClock.Active` (region
scenes can't reference Core), so skips and loads follow on the next frame. Off without a clock (logs once), and picks
one up later. Hours come from `DayNightConfigSO`. Uses a `MaterialPropertyBlock`; the glow's quads stay
`enabled = false` in the scene, so render-mesh bakes skip them. Pure `NightLevel` (`ClockNightLightTests`).

## BuriedLight

A lamp that always burns in a closed room under the ground: `enabled` only while `Camera.main` is at most `_reachUp` above it, because its
shadows draw everything standing over the room. A capture camera that isn't `Camera.main` sees the room dark. Pure `InSight` (`BuriedLightTests`).
Optional `_reachDown`: also out for a camera that far below it (two levels one over the other: the fort dungeon). Placed by `SiteLights.Bury`.

## ClockHearth

A hearth someone works at (Rainer's, 6 to 21): a fire during its hours, banked to dim red embers outside them, both with
their own colour, intensity and glow on the coals. Polls `GameClock.Active` like `ClockNightLight` and stays out without a
clock. Start before end, same day (a night shift needs a wrap it doesn't have). Pure `WorkLevel` (`ClockHearthTests`).

## FireEffect

Flames or chimney smoke that play while a fire's `Light` is on and stronger than `_minIntensity` (set between ember and fire on a
`ClockHearth`), and only near the camera. No light: always (the smokehouse). Placed by `FireEffectBuilder`, never by hand (`Editor/World/CLAUDE.md` →
Fires and smoke). Pure `ShouldBurn` (`FireEffectTests`).

## SiteShadowBudget

One per region scene (`StartingTown`). Every `_checkSeconds` it gives shadows to the nearest lit lamps until `_maps` 512 px maps are
used (point 6, spot 1; 40 of the atlas's 64, the player's torch takes 24) and fades the others out: they keep their light. It reads
the scene's shadowed lights **once at start**: a light spawned later isn't in the budget. Pure `Choose` (`SiteShadowBudgetTests`).

## InteriorDaylight

Day light of a closed building: ambient is global and shadowed rooms get no bounce, so a room with real windows is black at noon.
The component drives the weight of the building's look volume by the hour (`_nightWeight` at night) and the shadowed spots behind its
windows. **Each spot is off beyond its own range plus `_margin` from `Camera.main`** (`Nearness`): switching a whole building at once put up to
15,000 shadow casters in a tavern frame, against 9,000 per light. A capture camera that isn't `Camera.main` sees dark rooms. Pure `Weight` and
`Nearness` (`InteriorDaylightTests`). The look eases in and out over `_adaptSeconds`, like an eye getting used to the dark; it is one eye for all rooms, so going from one to the next doesn't dip. Placed by `InteriorDaylightBuilder` (`Editor/World/CLAUDE.md` → Interiors).

## BirdFlock

`Wildlife/BirdFlock` (Area 1: `MountainLife/Birds`): birds as scenery, no collider, health or interaction. They circle, land on the children of `_perches` and all go up at
once when the player comes near (`ScareRange`, like the hare's). No perches: they only circle (an eagle). At night a flock sits on its perches; one without is gone.
Two prefabs per look, one flying (the script turns its wing bones, so the model must import **skinned**: rig Generic), one perched. Nothing moves past `_drawDistance`.
Pure `BirdFlightRules` (`MountainLifeTests`).
