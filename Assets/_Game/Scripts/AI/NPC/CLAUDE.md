# CLAUDE.md — Assets/_Game/Scripts/AI/NPC

> Loaded when Claude accesses files in this folder. NPC-only components: daily routines and sleep (`NpcRoutine` →
> `EntityBrain`), `NPCPresence` dialogue, memories, toll gates. Namespace: `Game.AI`. Parent rules: `Scripts/AI/CLAUDE.md`.
> Read this too before touching the `EntityBrain` routine / Patrolling / Sleeping / Intercepting code.
> Specs: `spec-npc-routine-sleep`, `spec-racket-guard-exit-toll`.

---

## What's here

| File | Role |
|------|------|
| `NPCPresence` | `: EntityPresence` — adds dialogue. Alive **and hostile to the player** (`PlayerRelationship.AreHostile(own, TargetRegistry.Player.Faction)` — a catalog faction's Hostile standing, else the lists; read live; no player → not hostile) → no prompt, `CanInteract` false (bandits); corpse loot unchanged. |
| `NPCMemoryComponent`, `NPCDialogueGraphComponent` | An NPC's active memory set; resolve available dialogue start nodes / choices. |
| `NpcTalkOpener` | Data for `NPCPresence._talkOpeners` — see **NPCPresence** below. |
| `TollGate`, `TollGateRules` | Exit toll — see **Toll gates** below. `TollGateRules` is pure (`TollGateRulesTests`). Racket data: `Game.NPC.TollRacketSO` (`ScriptableObjects/Entities/NPC/`). |
| `DialogueBrawl` | A dialogue choice that starts a fight with this NPC — see **Dialogue brawls** below. `Accepts` / `NextStep` are pure (`DialogueBrawlTests`). |
| `NpcRoutine`, `NpcRoutineBlock` | Daily routine (Stand / Patrol / Sleep blocks — owns all patrol routes). `NpcRoutineSchedule` (`FindBlock`, `FindAllDayBlock`, `NearestIndex`) is pure (`NpcRoutineScheduleTests`). |
| `NpcSleepRules` | Pure sleep rules (`ShouldLieDown`, `IsQuiet`) — see **NPC sleep**. `NpcSleepRulesTests`. |
| `NpcTorchRules` | Pure night-torch rule `WantsTorch(flag, hour, sunrise, sunset, asleep)` — see **NPC routines**. `NpcNightTorchTests`. |
| `DialogueHandover` | Gives the player an item this NPC carries when his dialogue sets a fact (Zoller and Walter's purse). |
| `SleepSound` | A sound that loops while this NPC lies asleep (Wim's snore). |
| `NpcActivityPerformer`, `NpcActivityRules` | Routine activities Work / Sit / Talk (on `NPC_base Variant`) — see **Routine activities**. Rules pure (`NpcActivityTests`). Data: `Game.NPC.NpcActivityCatalogSO` (`Data/Config/NpcActivityCatalog`). |

---

## NPC routines (NpcRoutine → EntityBrain)

- **Patrol routes live only in routines** — `EntityBrain` has no waypoint field. An entity without an `NpcRoutine`
  (monsters) idles / wanders around its spawn and returns there after a fight. A guard that patrols all day gets an
  `NpcRoutine` with one `0 → 0` Patrol block (WarehouseGuard, bandit).
- `NpcRoutine` (scene component on the NPC instance, `[DefaultExecutionOrder(100)]` → after `EntityBrain.Start`) holds
  `NpcRoutineBlock`s: `startHour` (incl.) → `endHour` (excl., wraps midnight, start == end = all day), `NpcActivity`
  **`Stand`** (`spot` = position + facing; empty = the spawn spot) or **`Patrol`** (`waypoints` list, looped,
  `PatrolWaitTime` at each; no non-null waypoint → stands instead, one warning) or **`Sleep`** (`bed`, a `Game.World.Bed` with
  NPC approach + sleep anchor; missing → stands at `spot`, one warning — see **NPC sleep**). First match wins; no match = stand at
  the spawn spot. **Stateless, not saved** — the block is derived from `GameClock.Active.Hour`, polled every
  `_pollInterval` (1 s).
- Block change → `EntityBrain.SetRoutineTarget(spot, route, snap)`; the brain stays the only mover. Snap (agent `Warp`)
  on the first evaluation (region load) and on `OnTimeSkipped` (sleep); otherwise walk. A **new route** starts at its
  **nearest waypoint** (flat distance, `NpcRoutineSchedule.NearestIndex`); a snap warps onto it and continues with the
  following one; resending the same route keeps the current index (post-combat resume). The nearest pick happens when the
  route is actually applied (after combat / dialogue / a stagger), not when requested. Destroyed waypoints are dropped;
  none left → stands (one warning). Applied at once while Idle /
  Patrolling, else on the next non-combat return (`ResumeNonCombat`, `CancelWarning`, `DisengageFromCombat`) — so combat
  / witness / theft flows need no routine checks. Idle on a stand target walks there, stops within
  `WaypointArrivalThreshold`, then steps round to the spot's yaw (under 10° off it stays as it stands).
- Walking changes wait while `CursorManager.IsLocked` is false (dialogue / trade / menus — the NPC never walks off
  mid-conversation); snaps don't. A snap while Suspicious / Watching / KeepingWatch drops the flow (perception reset, watched area cleared) and warps;
  combat / Pursuing / Confronting keep the target for their exit (walk). Requests before `Start` completed, on a disabled
  brain or a corpse (`EntityHealth.IsDead`, incl. save-restored ones) are stored only. Pushed > 2× the arrival threshold
  off the spot → walks back; a partial path logs one warning. A long commute (~200 m and more, e.g. the
  camp → quarry) can come back `PathPartial` from the path search limit although the spot is reachable: stopping at a partial
  end farther than 2× the threshold from the spot, the NPC walks on from there once per new end
  (`NpcRoutineSchedule.ShouldWalkOnFromPartialEnd`); the warning is only logged when the same end comes back (truly cut off).
- No clock (region played without Core) → the first all-day block (`FindAllDayBlock`) applies once (snap), else no
  routine (idle wander); one info log.
- `TryGetWakeHour(out hour)` = end hour of the longest timed Sleep block (a nap doesn't count) (`NpcRoutineSchedule.FindSleepEndHour`): the start of
  the NPC's day for daily ration topics (`Scripts/World/DIALOGUE_SYSTEM.md`), which also refuse while `CurrentActivity` is Sleep.
- `CurrentBlock` / `CurrentActivity` are the hook for future activity animations and dialogue / trade gating. A block's optional
  `label` (no effect on the routine) is what gates match by name (`WorldFactTrigger` `InRoutineBlock`).
- **Story sequences own NPCs through `Suspend()` / `Resume(snap)`** (e.g. `Game.World.ArrivalSequence`): while
  `IsSuspended` no block is sent, so the sequence's own `SetRoutineTarget` calls stick; `Resume` re-sends the current
  block at once (snap = warp). Always resume what you suspend (also from `OnDisable`). `Suspend(holder)` records an owner
  (`Holder`, `IsHeldBy`); a later `Suspend` or any `Resume` replaces it. A crowd suspends with itself as holder and lets a
  man go without resuming him once someone else holds or resumed his routine (`Scripts/World/Crowd/CLAUDE.md`).
- A stored routine request is re-applied in `EntityBrain.OnEnable` (respawn).
- **Night torch** (spec-npc-night-torch): `_torchAtNight` + `_dayNight` (`DayNightConfig`; null = 6 / 22). Every poll (and on
  time skip) → `NpcArmament.SetTorchWanted(NpcTorchRules.WantsTorch(...))`: night = outside sunrise → sunset, not asleep
  (`EntityBrain.IsAsleep`), a clock loaded. Independent of the blocks and of `Suspend`. The offhand swap itself (shield back
  for fights, loot, grant) is `NpcArmament`'s: `Scripts/AI/RANGED_EQUIPMENT.md` → Night torch.

---

## Routine activities (spec-npc-activities-seats)

- `NpcActivity` is **append-only** (serialized ints): Stand 0, Patrol 1, Sleep 2, **Work 3, Sit 4, Talk 5, Eat 6**. `NpcWorkKind`
  Chop 0, Mine 1, Harvest 2, Reap 3. Block fields: `workKind` (Work), `seat` (a `Game.World.Seat`, Sit / Eat), `otherSeats` (Sit / Eat, optional).
- **No new brain state.** Work / Talk ride on Idle at the stand spot (`spot`), Sit on Idle on the seat. The brain sends
  `NpcActivityPerformer.Tick(mode, kind, sitHash, spot)` every frame (`EntityBrain.TickActivity`, also from the dead /
  unconscious / stance early returns, so a fall stops the clip); anything that leaves Idle-on-routine (combat, a witness
  flow, an intercept, a dialogue that walks, a stagger, a knockout, a crowd's `Suspend`) stops the activity by itself.
  Work and Talk start only on the arrival frame (`_routineArrivedFrame`) and Work only once the step-turn is over and the
  NPC faces the spot within `settleAngle` (`NpcActivityRules.CanWork`).
- **Work**: the catalog's `WorkEntry` for the kind → a looping `Activity_*` Base state (FullBody: UpperBody weight 0) and
  an optional `heldProp` spawned under `EquipmentVisuals.RightHandSocket` (the weapon socket; fallback the RightHand bone),
  colliders destroyed, the grip asked each frame (`HandPoseDriver.RequestHeldToolGrip`). Chop = `Tool_Axe`, Mine =
  `Tool_Pickaxe`, Harvest none, Reap = `Tool_Scythe` (both hands: `clipFingers`, the clip closes them itself). An entry may also hang a `wornProp` on a body bone (Harvest: `Tool_HarvestBasket` on the hips, pose fitted on the clip). A missing catalog / kind / state warns once and the NPC just stands.
- **Sit**: a Sit block walks to `seat.Approach`, then `SitDown`: `Seat.TryOccupy` (taken → stands, one warning), agent
  `updatePosition` / `updateRotation` off (shared flag with the bed), root on `seat.SitAnchor`, the seat's `SitState`
  played. Every exit goes through `ExitSeatPose(warp)` (warp to the approach; death passes false). A snap or a block on
  another seat stands it up; a talk with the player keeps it seated (no turning: `FaceConversationPartner` returns).
  Nothing is saved: a load re-sends the block and the NPC sits again.
- **Other places of a table**: with `otherSeats`, `NpcActivityRules.ChooseSeat` takes the first free one when `seat` has someone on it, at
  send and again on arrival; all taken = waits at `seat`'s approach as before.
- **Eat** = Sit plus a meal (`NpcActivityMode.Eat`). `NpcActivityPerformer` plays random courses of the catalog (`eatCourses`: bowl, bread, mug;
  never the same twice running; whole loops, then a rest in the seat's own sit clip; a random first delay, so a table never eats in
  step). `mealItems` are instantiated once per eater, children of the NPC, hidden between meals: one in the right hand, the others
  on the table, whose top is found by a ray 0.45 m ahead (0.737 ± 0.12 m over the root). No table = bread and mug only. `EndMeal`
  runs on every exit (it is in `Stop()`); a talk with the player falls back to Sit, dishes away. The clip drives the fingers:
  `HandPoseDriver.RequestClipFingers()` each frame. The player on the same seat just sits.
- Clips: `Tools/Blender/seated_eating_clips.py` (its `TABLE`, `EDGE`, `BOWL` = the table they reach), then `Tools/Characters/Build Activity Clips`.
  A clip whose length changes needs its `loopSeconds` (tested).
  The build reimports the override controllers of the humanoid controller: without that the next Play can't reach new states and
  eaters stand in a broken half pose.
- **Standing idles** (spec-npc-standing-idles): on a Stand block, arrived and not turning, an NPC plays one of the catalog's `idleClips` every
  `idleInterval` seconds (25–70, each on its own; never the same twice running; `NpcActivityRules.IdlesFor` leaves out the ones that need the
  arms when a torch, shield or weapon is in hand). Mode `Idle`, sent only for a block of the NPC's **own routine** (`_routineIdles`): the short
  `SetRoutineTarget` overloads (crowd, arena, arrival story) never idle.
- **Talk** (silent, gestures only — never `RaiseBark` / `Say`): NPCs on Talk blocks whose spots lie within
  `talkGroupRadius` form a group (static `Talkers`, sorted by a per-instance counter: `GetInstanceID` is an error in
  Unity 6.6). The word passes every `talkTurnSeconds` (`SpeakerIndex` from the shared clock); the speaker plays
  `speakerGestures` through `EntityBrain.PlayCrowdClip`, listeners nod (`listenerGestures`, `listenChance`). On arrival
  each faces the middle of its group. Point two spots at each other. Alone = stands. **Spot spacing:** a group's
  spots must lie within `talkGroupRadius` (4 m) of each other (the masons' 4.3 m apart stood alone) and over 4 m from any
  other group's spots: groups are gathered per NPC, so an overlap makes two members disagree on who speaks.
- `sitTalkState` is a hook only (seated talk clips exist, `Activity_sit talking 1..3`, unused).
- Authoring: Work block = `activity` Work + `workKind` + `spot` (facing = the work direction); Sit block = `activity` Sit
  + `seat` (a `Seat` slot of a `Prefabs/World/Seats/` instance; `spot` unused); Eat block = the same with `activity` Eat at a table
  (bench 0.68 m from the table's middle line); Talk block = `activity` Talk + `spot`.

---

## Blocks that follow a fact

`NpcRoutineBlock.onlyIf` / `unless`: the block counts only while / until the fact is true. **The first allowed block that matches the hour wins**, so
the exception goes above the everyday block. Sleep blocks can also list `otherBeds` (the first free one, when his own is taken) and
`newBedEachNight` (no bed of his own: another one of the list each night, never the same twice in a row).

---

## NPC sleep

- A Sleep block sends `SetRoutineTarget(bed.NpcApproach, null, snap, bed)`. The NPC walks to the approach point like a
  stand spot; on arrival `HandleBedArrival` → `LieDown`: `Bed.TryOccupy` (taken → stands, one warning), agent
  `updatePosition` / `updateRotation` off, root set on `Bed.NpcSleepAnchor`, `SetSleeping(true)` (driver → `IsSleeping`),
  `EntityPerception.SetAsleep(true)`, state **`Sleeping`**. A load / time skip snaps to the approach and lies down at once.
  Nothing is saved.
- **Asleep perception:** no sight, no proximity circle, `CanSeeTheft` false (thefts ignored; `HandleTheftCommitted` doesn't
  list Sleeping either). Hearing only, in **every** mode incl. witness, with the normal radii / cap in his room, and much less through a wall (`asleepOccludedHearingFactor`) — a sneaking
  or still player is Silent and never wakes it. `IsUnawareOf` includes Sleeping (sneak-attack bonus).
- **Waking** (`HandleSleeping`): full awareness → trespasser in its area → `RespondToTrespasser`; hostile → normal reaction;
  witnessed player, or one in its area during grace → `WakeGrumbling` (`WitnessProfileSO.WokenBarks` bubble, perception
  reset, routine). `WakeByPlayer` with the player inside an area it owns (Hobb's hut) → `RespondToTrespasser` too. `IsSleeping`
  is re-sent every Sleeping tick (an `NpcArmament` controller swap resets animator parameters). A
  radius hostile (monster), a hit (`HandleHealthChanged`), a stance break, a knockout, `StartBrawl` and `WakeByPlayer()`
  (`NPCPresence` "Wake" prompt, no dialogue) also wake it. Every exit goes through `ExitSleepPose(warp)`: animation /
  perception awake, bed released, agent updates back on, body warped to the approach. Death passes `warp: false` (the
  ragdoll takes the body where it lies). `OnDisable` exits too. **Teardown:** on a region unload, a load or Play
  stopping, the surface's NavMesh is gone before the NPC's `OnDisable` (`isOnNavMesh` still reads true that frame, only
  `NavMesh.SamplePosition` tells), so `WarpOutOfPose` skips the warp when no NavMesh is loaded within 50 m (no "Failed to
  create agent" / "could not warp out of bed" noise); the warning stays for an exit point authored off a loaded NavMesh.
  Seats exit the same way.
- **Back to sleep:** every wake (trespass and fights included) sets `_sleepWaitQuiet`; at the bed the NPC faces the player
  and lies down only after the player has stayed beyond its walk hearing radius (or is gone) for
  `StealthConfigSO.sleepResumeDelay` (10 s) (`NpcSleepRules`). A snap or a block change to another bed / no bed clears the
  wait. A death in bed leaves the agent updates off; `OnDisable` restores them (respawn).
- **Block change while asleep:** same bed → sleeps on; otherwise gets up and walks (`ApplyRoutineRequest`). No get-up clip:
  the animator blends `Sleeping → LockOn Locomotion`. `IsInNonCombatRoutine` excludes Sleeping (no toll intercepts).
- `ArrivalSequence`-style callers use the 3-arg `SetRoutineTarget` (no bed) — a sleeper gets up for them.

---

## NPCPresence (dialogue)

- **`NPCPresence._availableAfter`** (optional `Fact`; an `ElapsedFact` delays it): no "Talk" prompt / dialogue until the fact is true (Fabien before
  event-001). Loot and NPC-forced topics (`RequestForcedTopic`) ignore it. No `WorldStateManager` → available.
- **`NPCPresence.RequestForcedTopic(node, thenTopics = false)`**: `thenTopics` → the chain ends on the NPC's normal topic
  list (Farewell included) instead of closing (Hobb's arrival briefing). Toll and Warden topics keep the default.
- **`NPCPresence.BusyTopic`** (runtime only, never saved): while set, Talk opens that topic alone and closes; topics and openers wait. Whoever
  keeps him busy sets and clears it (`ArenaSparring`: a man training). Not in combat: there is no Talk then.
- **`NPCPresence._talkOpeners`** (`NpcTalkOpener`: `condition` (any `Fact` — an `ElapsedFact` delays it, e.g. Hobb 2 h) / `topic` / `played` WorldFact + `cancelWhenWitnessed`): on the
  player's Talk, the first opener whose condition is true and played false opens its topic with
  `RaiseDialogueRequest(topic, thenTopics: true)`; `played` is set only if the dialogue really opened (cursor unlocked at once —
  `DialogueSystem` ignores a request while another dialogue is open); otherwise the normal topic list is requested. Skipped while the NPC's brain `IsChasingThief`
  (Pursuing / Confronting: its scold comes first). Incomplete opener → warning, skipped; no `WorldStateManager` → none.
  `MarkWitnessedOpenersPlayed()` spends every `cancelWhenWitnessed` opener **whose condition is already true** (an `ElapsedFact` condition is read without its delay — `ElapsedFact.WithoutDelay`): `EntityBrain`
  calls it (`SpendWitnessedOpeners`) when a chase over an item / container theft of its **own** goods ends by any exit:
  `EndPursuit` (scold, give-up, claimed by another catcher), the refused-return brawl, and a check at the top of `Update`
  (`_pursuitOwnGoods` while no longer `IsChasingThief`: a hit or knockout mid-chase, a hostile taking over).
  `_pursuitOwnGoods` is set at adoption from `TheftCommittedData.owner`; not saved, so a reload mid-chase keeps the opener. So an NPC never later says "someone went through my things" about a theft it saw, while a
  witnessed opening with nothing taken leaves the line for a later unseen theft. Openers aren't tied to a specific incident:
  any own-goods chase spends every flagged opener whose condition is true. Pure `TalkOpenerRules` (`TalkOpenerRulesTests`).
  Hobb's suspicion line (`Dialogues/Suspicion`) is the first user. While a faction of the NPC shuns the player, an opener
  whose topic isn't kept (`ShunnedRules.KeepsTopic`, `Scripts/Factions/CLAUDE.md` → Shunned) is skipped and stays pending.
- **`NpcApproachTalk`** (spec-arena-ebb-asks-for-his-fee; same GO as `EntityBrain`, `NPCPresence`, `EntityHealth`,
  `FactionMember`, else error + disabled): the NPC walks up to the player **once** and opens a topic itself. While
  `_condition` is true and `_played` false, the player within `_noticeRadius` (flat, ±3 m height) and seen
  (`EntityBrain.SeesTheftBy`: the witness vision cone, so the NPC needs a witness profile; `_needsSight` off skips it, for somebody who stands with his back to the player, as Theo on the mountain pass), the NPC free
  (`IsInNonCombatRoutine`, conscious; asleep / fighting = not free), the player in no fight (`EntityBrain.IsAnyFighting`), not hostile and the cursor locked, the last three
  for `_quietSeconds` (1.5 s; a `DialogueBrawl` starts a frame or more after its dialogue closed) →
  `BeginIntercept` → `Reached` → `RequestForcedTopic` (chain end closes) → `_played` set only if it really opened. Aborted /
  refused, or reached but a menu still open after `_timeout` (the brain's own timeout stops at Reached) → waits until the player leaves the radius. A fight or a knockout on the way calls it off and
  re-arms at once: he comes again when the player has been free for that long. The quiet time counts before he speaks too. Spoken to first (`_played` already set), or attacked himself, he doesn't come again. Pure gate `NpcApproachRules` (`NpcApproachRulesTests`). Expose the
  same topic through a memory **unlocked by `_played`** (not the condition), so an Escape-closed plea stays reachable on
  Talk and can't be answered before the walk-up forces it again. The Quest Explorer doesn't index it:
  `_played` reads "never set". First user: Nando after his arena loss (`Data/NPCs/Ebb/CLAUDE.md`).
- **`NPCPresence.RequestDialogueClose()`** (`_onDialogueCloseRequested` → `OnDialogueCloseRequested`, wired on `NPC_base Variant`
  and any non-prefab scene NPC): closes the dialogue this NPC opened (forced topic or the player's Talk); ignored for another NPC's.
  `TollGate` calls it when Zoller is disturbed mid-talk, `ArrivalSequence` on region unload mid speech / briefing.
- **The speaking NPC stops and turns to the player** (`EntityBrain.TickConversation`, Idle / Patrolling; also while a search
  waits): the brain recognises itself by `DialogueStage.Speaker == SpeechSource`. The agent is released first each tick, so a
  detection, the route, a waypoint wait or the spot facing resumes by itself. It turns with a
  stepping clip that leads the root (`Scripts/Core/Animations/CLAUDE.md` → Turn in place); `npcTurnSpeed` is the fallback without clips.
  Noticing a trespass or theft mid-talk starts the chase, held in place until the talk closes (`HandlePursuing`).
  An NPC crossing a door finishes the crossing (`NpcDoorUser` moves it), then stops and turns.
  States that already face the player (Intercepting, Confronting) keep their own handler. Stage rules: `Scripts/World/DIALOGUE_SYSTEM.md` → Staging.
- **`NPCPresence`** overrides `Interact()`: dead / unconscious → `base.Interact()` (loot, never dialogue); alive and out of
  combat → raises `_onDialogueRequested`; in combat → blocked. Prompt `"Loot"` / `"Talk"` / `""`;
  `CanInteract => IsLootable || IsExecutable || (IsAliveAndOutOfCombat && !IsHostileToPlayer && (IsAvailable || IsAsleep ||
  PickpocketState != Hidden))`.
- **Pickpocket prompt** (spec-pickpocket-core, spec-npc-interaction-prompt-unify): with the pickpocket intent (player sneaking
  and trained, the NPC not alert / suspicious and not seeing the player) `PickpocketState != Hidden` turns the prompt into
  `"Pickpocket"` instead of Wake / Talk — even disabled (`DisabledReason` "Too far from target" / "Target has nothing to
  pickpocket"; E does nothing, never falls back to Talk). Only `CanPickpocket` (Available) is red (`IsIllegalAction`) and
  raises `_onPickpocketRequested` on E (`OnPickpocketRequested`, wired on `NPC_base Variant`; unwired = never pickpocketable). Gate, purse and flow: `Scripts/World/INTERACTION.md` →
  Pickpocketing. An NPC's `GoldSystem` purse is both its trade wallet and its pickpocket coins — keep shopkeepers' purses
  large enough to buy from the player.
- **Wiring gotcha:** `_onLootRequested` must be wired on **both** `Entity_base.prefab` (monsters) and the NPC
  variant's own `NPCPresence` — the NPC variant removes the inherited base component, so the base wiring
  doesn't carry over (`Prefabs/Entities/CLAUDE.md`). Base loot behaviour: `Scripts/AI/CLAUDE.md` → EntityPresence loot.

---

## Toll gates (TollGate → EntityBrain)

- `TollGate` (scene, under the StartingTown root `TollGates`): zone = child `BoxCollider`s (trigger, Ignore Raycast,
  containment on demand like `RestrictedArea`) spanning the whole gate; `_collector` (Zoller's `EntityBrain`), `_post` (his
  routine spot), `_paidFact` (`WorldFact`), hours, `_racket` (`TollRacketSO`: shared deferred / beaten facts, forced openers,
  pay / defer / refuse `DialogueSignalSO`s, talk distance, duty radius, timeouts), `_onDialogueSignal`.
- Flow: player in zone + `CanCollect` (in hours, gate unpaid, racket not beaten, gate **armed**, collector on duty = on its
  routine, conscious, within `dutyRadius` of the post, player not exempt — `TollRacketSO.exemptWhile`, any fact true, e.g. a
  faction member fact; empty slots never exempt, warned; not indexed by the Quest Explorer, like the rest of the racket) → `EntityBrain.BeginIntercept` → **Intercepting** (non-combat walk at
  `EngageSpeed`, waits for a locked cursor, stops facing the player) → `Reached` → `NPCPresence.RequestForcedTopic` (the
  "other gate paid" opener when any sibling gate of the same racket is paid) → dialogue closes → last signal: pay → paid fact,
  defer → racket deferred fact, none / refuse → `EntityBrain.StartBrawl` (aggro + `ForceAware` + Engaging, same mechanism as
  trespass escalation fight — `Scripts/AI/PERCEPTION.md`). Brawl: player unconscious → this gate paid (the normal knockout **Looting** robs them — `Scripts/AI/KNOCKOUT.md`); collector
  knocked out by the player's blow (`EntityBrain.WasHitThisFrameBy`, any fight incl. a sneak hit) → racket beaten fact. Pay / defer
  are applied **on the pick** (`OnDialogueSignal`, routed to the last gate that opened the toll dialogue), so an interrupted talk
  can't take the gold without recording it. The dialogue counts as open only if the cursor unlocked synchronously on the request
  (else re-armed, never a refusal). While approaching, the player leaving the zone or leading him beyond `dutyRadius` = walked
  past = brawl; a timeout / hostile / third-party abort keeps the gate armed. A loss only pays when he was fighting the player.
  Other endings (answered, brawl over) disarm the gate until the player leaves its zone.
- `EntityBrain.Intercept` reports `Aborted` whenever the state left Intercepting another way (hit, hostile spotted, own knockout,
  timeout, target lost, disable) until the caller calls `ClearIntercept()`; `EndIntercept()` returns to the routine. Intercepting
  is in `HandleHealthChanged`'s reactive list, ignores thefts, stores routine requests, gives no sneak-attack bonus.
- Forced toll topics are not reachable from a memory, so Quest Explorer may list them as unattributed (expected).

---

## Dialogue brawls (DialogueBrawl → EntityBrain)

- `DialogueBrawl` (on the NPC, next to `EntityBrain`): `_signal` picked in **his own** conversation → once the dialogue has closed,
  `StartBrawl(player, _useFists, _solo)`. Both flags default on: a fist fight, one against one, no crowd. Use it for a "you deserve
  a beating" answer instead of writing another signal listener; `TollGate`, `ArenaMatch` and the theft return keep their own, since
  each does more at that moment.
- Setup: the choice carries the signal and `closesDialogue`, with **no `nextNode`** (after a reply line the player is back on the
  topic list, and the fight waits until he leaves); the component gets `OnDialogueSignal`. The NPC needs a melee attacker and
  `DetectionRange` > 0 (error at load). The choice must not make him hostile (faction acts run first): the fight would be lethal.
- It starts the fight and nothing more: knockout, looting and save in combat are the ordinary ones. A quest reads the **choice's
  facts**, set on the pick, so it holds whatever the fight does. Combat already on when the dialogue closes is left as it is (warned).
- One component = one signal; several NPCs may share a signal (matched by `DialogueStage.Speaker`, not by name). Not on
  a toll or arena topic: `TollGate` / `ArenaMatch` start those fights themselves.

---

## StartingTown routine cast

- StartingTown (spots under `NpcRoutineSpots`), 06–21 stand at spawn, 21–06 Sleep: Storekeeper (behind his counter; `Camp/CompanyYard/StorekeeperBed` in the store's back
  room) and Blacksmith (at his anvil; `Camp/Forge/EdricBed` in his room behind the hearth), both settled by `Tools/World/Place Forge And Store`. 06–21 stand at spawn / 21–06 spot: Cook in the cookhouse kitchen by the hearth, Warden outside the Company
  office door on the outcrop (spot chosen when NPCs couldn't open doors; they can since spec-npc-door-traversal). Old Hobb (`TentMate`): 06–21 Patrol between his hut door (`worker-mate`) and the Washing Yard campfire, 21–06
  **Sleep** in `PlayersZone/HobbsBed` inside his hut (his restricted area: see `Scenes/STARTING_TOWN.md` → Hobb's hut and bed; `Spot_TentMate_Night` is unused since); once `DialogueFact_TentMate_FortReport_Heard` is true, 21–02 **Sit** on `PlayersZone/HobbsStool` first. `DockGuard`: 02–03 Stand `Spot_DockGuard_Meeting` (block label `Meeting`, the gang basement, 0.8 m east of `Spot_SmugglingMeeting`; he carries `Key_GangBasement` and goes in by the hidden door), 06–21 spot `DockGuard_GuardPost` (in front of the dock guard post), 21–06 Patrol on
  its deck (`NpcPatrolRoutes/DockGuard`). `WarehouseGuard` and `bandit`: all-day Patrol. `CompanyGuard_ArrivalLeft` stands in the gateway looking out (`Spot_ArrivalGuard_Left`), `Right` inside it looking at the square (`Spot_ArrivalGuard_Right`). Watch up their tower by ladder (`TowerWatch`): Left 20–02 and 10–12 (`_Left_Watch`), Right 02–08 and 15–17 (`_Right_Watch`); while Left is up at 10–12, Right takes the gateway (`Gateway`). `RacketGuard` (Zoller): 06–14
  `Spot_RacketGuard_QuarryGate`, 14–21 `Spot_RacketGuard_WildernessGate` (his toll posts), 21–06 `Spot_RacketGuard_Night` on the road side of
  The Short Measure, outside the garrison's restricted yard (seated by `Place Area 1 Garrison`, like the guards' six beds; `Spot_Garrison_Watchman` and `Spot_Garrison_Sergeant` in its tower are the camp cast's, below). `BeatenWorker` (Fabien): all-day stand at `Spot_BeatenWorker_Campfire`. `KitchenHand` (Tonio): 05–07 `Spot_KitchenHand_Garden` (farm kitchen garden, block label `Garden`), 07–21 stand at spawn behind the cookhouse's serving counter (`Cookhouse`), 21–05 Sleep in `TentCamp/Canteen/KitchenHandBed`. TitheBarnShortfall cast (scene root `TitheBarnShortfall`): `BarnGuard` (Vogel) 06–21 `Spot_BarnGuard_Gate`, 00–03 `Spot_BarnGuard_BarnDoor` (block label `Barn`), otherwise Sleep in `BarnGuardBed` (barracks `Bunk_0`); `FieldHand_Pim` / `BarnWorker_Gerrit` 06–21 `Spot_FieldHand_Strips` / `Spot_BarnWorker_Threshing` (Pim, once `DialogueFact_FieldHand_Scythe_Returned`: Work Reap at `Spot_FieldHand_Reap`, label `Reap`, listed first), 21–06 Sleep in `FieldHandBed` / `BarnWorkerBed` (tent camp, west of Hobb's hut). SmugglersTunnel accomplices: `GateGuard` (Emil) 21–06 `Spot_GateGuard_Night` (wilderness gateway, label `Gate`), 06–14 Sleep in `GateGuardBed` (barracks `Bunk_1`), 14–21 `Spot_GateGuard_Yard` (garrison well, label `Yard`); `GangDoorman` (Ketch) 06–21 `Spot_GangDoorman_Deck` (label `Deck`), 02–03 `Spot_SmugglingMeeting` (label `Meeting`), 21–02 / 03–06 Sleep in `KetchBed` (`MafiaZone/worker-hut-28`). Company trust: `WarehouseManager` (Basile) 10–11 and 16–17 `Spot_WarehouseManager_Ramp` (label `Ramp`, the warehouse landing's dock end; listed before Desk so it wins), 06–21 `Spot_WarehouseManager_Desk` (tally room, label `Desk`), 21–06 Sleep in `CompanyTrust/WarehouseManagerBed` (tally room); every walk goes through `TallyDoor`. Arena (spec-arena-fights-4-one-fight, the first cast on the 19:00 work end): `Ebb` (`NPCs/Workers`) 06–19 `Spot_Ebb_Quay` (label `Quay`), 19–23 `Spot_Ebb_FightersCorner` (`Pit`), 23–06 Sleep in the east court sleeping shed's west `FloorBed`; `Silas` (`NPCs/Gang`) 06–19 `Spot_Silas_Fire` (`Fire`, by the pit's crowd fire), 19–23 `Spot_Silas_Gateway` (`Gate`, outside the pit's gateway), 23–06 Stand `Spot_Silas_Night` (beside `MafiaQuarters`, no free bed). While signed up `ArenaMatch` suspends Nando's routine and sends him to `FightPit/Arena/Spot_Arena_Wait` (`Scripts/World/Arena/CLAUDE.md`). `Jean` (`NPCs/Workers`, the Arena Fighter, spec-arena-fights-5-trainer) 06–23 Stand `Spot_Jean_Bench` (label `Bench`, in front of the fighters' bench), 23–06 Stand `Spot_Jean_Night` (`Night`, by the crowd's fire; no bed, user 2026-12-18). Ladder (spec-arena-fights-6-full-ladder), Stand only, no bed: `Gorm` (`NPCs/Workers`) 06–19 `Spot_Gorm_Quarry` (`Quarry`, by the quarry gate), 19–23 `Spot_Gorm_FightersCorner` (`Pit`), 23–06 `Spot_Gorm_Night` (by the crowd's fire); `Cassius` (`NPCs/Gang`, 2 healing potions) 06–19 `Spot_Cassius_GangHouse` (`GangHouse`, below the deck), 19–23 `Spot_Cassius_Stand` (`Stand`, on the boss's box above the pit), 23–06 `Spot_Cassius_Night` (beside `MafiaQuarters`). Crowd (spec-arena-fights-7-crowd): three nameless camp workers (`NPCs/Workers/CampWorker_Quarry` / `_Timber` / `_Field`, data `Data/NPCs/CampWorker/`) 06–19 Work (Mine / Chop / Harvest, spec-camp-worker-roster) at `Spot_CampWorker_<Key>_Work` (`Work`: by the quarry overseer, the timber boss, the field strips), 19–23 `Spot_CampWorker_<Key>_Evening` (`Pit`, round `CrowdFire`), 23–06 Sleep: Quarry / Timber in the east court sleeping shed's middle / east `FloorBed`, Field in `HomeYardDressing/TarpBayEast`'s east `FloorBed`. While a fight is signed up `ArenaCrowd` suspends every free spectator's routine (the ladder men but the fighter, and the workers) and sends him to his `FightPit/Arena/CrowdSpots/Spot_Crowd_<n>`; every ending resumes them (`Scripts/World/Arena/CLAUDE.md` → Crowd).
- **Work gangs** (spec-camp-worker-roster; data `Data/NPCs/CampWorker/` keys 1–5, homes and seats in `Scenes/STARTING_TOWN.md` →
  Camp roster). `CampWorker_Field1..5`: 22–05 Sleep (`Camp/WorkGangTents/Bed_Field<N>`), 05–12 / 13–19 Work Harvest at
  `Spot_CampWorker_Field<N>_Work` (in a furrow between two crop rows), 12–13 `Noon` (1–2 Sit on `Camp/Farm/Seat_Well_Bench`,
  3–5 Talk at `Spot_..._Noon` by the farm well), 19–22 Sit round the work-gang fire ring (`Camp/WorkGangTents/Seat_FireRing_*`).
  `Quarry1..3`: 22–05 (3: 22–06) Sleep, 05–19 (3: 06–19) Work Mine on the quarry floor, 19–22 Talk at the Shelves fire.
  **Eat at the canteen** (meal blocks listed first, so they win; `Cookhouse/Tables`, the other five places of the table in `otherSeats`):
  Table_2 `Quarry1` 11–13, `Quarry2` 12–13, `Quarry3` 12–13 and 19–20; Table_3 `Timber1` / `Timber2` 12–13 and 18–19, `Timber3` 12–14.
  No two men of a table share a head: recheck it when you add an eater.
  `Quarry4..5` (masons): 22–06 Sleep in the Stoneworks huts, 06–12 / 13–19 Work Mine at the rough blocks and a stack,
  12–13 and 19–22 Talk by the Stoneworks fire corner (no seat there: the kit's fire seats and the road lane take the room).
  `Timber1..3`: 21–05 Sleep, 05–18 Work Chop at the wood camp (two stumps, the log pile), 18–21 Sit in the Warren court
  (`Camp/Warren/Seat_CourtFire_Bench` A / B, `_Stool`). `Timber4..5`: 22–06 Sleep in the Warren, 06–12 / 13–19 Work Chop at
  the timber yard (the hewing block and the beam: their spots follow the pieces, `Place Timber Yard`), 12–13 Sit on `Camp/TimberYard/Seat_Shelter_Log`, 19–22 Talk in the Warren court.
  Guards (`NPCs/Company/CompanyGuard_<Post>`, data `Data/NPCs/CampGuard/`): `FarmWatch` 06–18 Patrol
  `NpcPatrolRoutes/CompanyGuard_FarmWatch` (five field points), 18–22 Talk at the garrison well with `QuarryRoad`, 22–06
  Sleep `Camp/Garrison/GuardBed_FarmWatch`; `QuarryRoad` 06–18 Stand at the quarry yard, then as FarmWatch (`GuardBed_QuarryRoad`);
  `SideEntrance` 06–18 Stand at the fort side entrance's sentry corner, 18–22 Sit on `Camp/Garrison/Seat_Well_Bench` A,
  22–06 Sleep; `NorthPost` 20–06 Stand at the north guard post, 06–08 Sit (bench A), 08–15 Sleep, 15–20 Talk in the drill
  yard with `NightPatrol`; `NightPatrol` (Wim) 20–06 Patrol the fields once he was made to leave the bunkhouse (below),
  06–08 Sit (bench B), 08–15 Sleep in **`GuardBed_FarmWatch`** (hot bunk: FarmWatch sleeps there 22–06), 15–20 Talk;
  `UnderkeepDay` 06–18 Stand at `Spot_CompanyGuard_Underkeep_Post` (the archway under the fort keep), 18–22 Sit (bench B),
  22–06 Sleep in **`GuardBed_NorthPost`** (hot bunk); `UnderkeepNight` 18–06 Stand at the same spot, 06–08 Stand at
  `Spot_CompanyGuard_QuarryRoad_Yard`, 08–15 Sleep in **`GuardBed_QuarryRoad`** (hot bunk), 15–18 Sit (bench B). At each
  change the post is empty for two to three in-game minutes.
- **Camp cast** (spec-camp-polish-and-life; table `Editor/NPCs/CampCast.cs`, settled by `Tools/NPCs/3. Settle Camp Cast`). In the scene and played over a full day (2026-12-23).
  Workers: `Quarry6` 06-18 Mine by the quarry floor's men, 18-20 Eat, 20-22 Talk at the masons' fire (`Spot_Stoneworks_FireSide`, shared with
  `Quarry7` at noon), 22-06 Stoneworks `Hut_2`; `Quarry7` Mine at a stack behind the rough blocks, 19-22 the tavern, `Hut_3`; `Field6` 05-18
  Harvest in the kitchen garden, 12-14 canteen, 18-21 tavern, Shelves `Hovel_4`; `Timber6` Chop at the canteen's chopping block, meals at the
  canteen, 20-22 Talk with `Timber7`, Warren sleeping shed; `Timber7` (the carpenter) Chop at the shop's block, 12-13 Talk with the doctor on the
  sick house's porch, Warren stilt hut; `Dock1` (porter) 05-19 Patrol fishery yard - quay - ramp foot, 19-22 tavern, Shelves `Hovel_1`.
  Guards: `Sergeant` 06-08 / 13-18 Stand `Spot_Garrison_Sergeant`, 08-12 Patrol the garrison yard, 12-13 barracks table, 18-21 the guards' corner,
  21-06 the cot in the tower room; `FortRoad` 06-18 Patrol fort road - yard - forge court, 18-22 the guards' corner, 22-06 the clerk's bed;
  `Watchman` 20-06 Stand on the gate tower's deck (deck and breastwork hide the ground from him: he spots nobody below), 08-15 Sleep in **`GuardBed_SideEntrance`** (hot bunk), 15-18 Talk; `CompanyYard` 20-06 Patrol the
  Company yard, 06-08 canteen, 08-15 Sleep in the clerk's bed (**hot bunk** with `FortRoad`), 15-18 Talk with `Watchman`, 18-20 barracks table.
  Named: `Innkeeper` (Gaspard Bonnet) 00-07 Sleep in the keeper's room, 07-09 kitchen, 09-24 behind the bar, 14-15 Eat at the bar's table; `Doctor`
  (Lambert Sorel) 06-08 treatment room, 08-19 the ward, 12-13 the porch with the carpenter, 19-22 Sit in the treatment room, 22-06 his bed there.
  **Reruns:** what stands is never moved; run it again after a Sites run or a place command, to give the beds their points and the days their places back.
- **Night torch on** (`_torchAtNight`): DockGuard, WarehouseGuard, CompanyGuard_ArrivalLeft / Right, RacketGuard (Zoller),
  BarnGuard (Vogel — asleep 21–00 / 03–06, so only at the barn door), GateGuard (Emil, at the wilderness gate 21–06), the seven
  camp guards (only `NorthPost`, `NightPatrol` and `UnderkeepNight` are awake after sunset, 22:00), and the camp cast's `Watchman` and `CompanyYard`.

---

**The free worker path's men** (their folders have the hours): Walter and Pascal sit by the Wretches' Corner fire 06–22; Ansel chops in the East Court and
sleeps in the bunkhouse 22–07; Wim (`CompanyGuard_NightPatrol`) strolls through the worker camp 20–21 (home yard, east court, square, Warren, Shelves), then sleeps in the bunkhouse, both
`unless` he was made to leave: then his third block, the fields 20–06, takes over;
Remi (`CampWorker_Timber4`) sits 06–19 until 72 h after the planks are cut, then works again; Zoller fishes 21–00 at the cove, then stands outside the tavern.

---

## Code Review Checklist — AI/NPC

| Severity | Pattern |
|----------|---------|
| HIGH | A story sequence calls `NpcRoutine.Suspend()` without a matching `Resume()` (also from `OnDisable`) — the NPC never returns to its routine |
| MEDIUM | `_onDialogueCloseRequested` unwired on an NPC variant's own `NPCPresence` or a non-prefab scene NPC — the base `Entity_base` wiring doesn't carry over (`_onLootRequested`: root AI checklist) |
| MEDIUM | `NPCPresence` code treating a `RaiseDialogueRequest` as opened without checking the cursor unlocked synchronously — `DialogueSystem` ignores a request while another dialogue is open |
