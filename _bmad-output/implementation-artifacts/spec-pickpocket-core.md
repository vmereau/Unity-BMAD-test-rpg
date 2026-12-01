---
title: 'Pickpocketing core: skill-gated push-your-luck theft from NPC pockets, witness eye, catch rules'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: 'bfbcf3f1'
context:
  - '{project-root}/_bmad-output/forge/pickpocket-npcs/forged-idea.md'
  - '{project-root}/Assets/_Game/Scripts/AI/PERCEPTION.md'
  - '{project-root}/Assets/_Game/Art/UI/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The only ways to take from an NPC today are knocking it out or robbing its containers. The forged design (`forged-idea.md`, locked) adds pickpocketing: the player takes from the NPC's real inventory while sneaking, as a skill-gated real-time minigame, and the existing theft and witness rules decide the consequences.

**Approach:** Part 1 of 3. When the player is sneaking, trained, within reach and unseen by an unsuspicious mark, the mark's prompt becomes "Pickpocket". Holding E reaches deeper (coins first, then light items, then heavy items for Experts). Releasing takes what was reached. One difficulty number sets when the mark twitches (the tell) and when it notices; holding past the notice point means caught with nothing taken. Takes are raised as theft incidents for bystanders. A catch makes the mark scold the player, and a second catch by the same mark within 24 game hours starts a fight. While sneaking, an eye shows whether any witness sees the player. The UI follows the quest toast and banner art direction, with sprites built in Blender.

## Boundaries & Constraints

**Always:**
- **Pockets:** the mark's real `InventorySystem`. Every `GoldItemSO` stack counts as reachable at the *coins* layer, so no marking is needed. Other items are reachable only when listed in an optional `PickpocketPockets` component on the NPC root, with depth `Light` or `Heavy`. Taking moves the units out of the mark's inventory, so they are gone from later knockout loot (NPC inventories are already saved). There is no refill.
- **Skill:** two `SkillSO` assets, `Skill_Beginner_Pickpocket` (`beginner_pickpocket`, requires DEX like lockpicking) and `Skill_Expert_Pickpocket` (`expert_pickpocket`, requires the Beginner skill), both in `SkillCatalog`. Beginner reaches coins and light items. Expert also reaches heavy items, reaches faster and gets an earlier tell. Untrained = no prompt.
- **Prompt "Pickpocket"** (red, treated as illegal) replaces Talk or Wake only when all of these hold: the player is sneaking; the player is trained; the mark is alive, not in combat and not hostile; the mark's brain is Idle, Patrolling or Sleeping and not `IsSuspicious`; the flat distance is ≤ `reach`; the mark's own `CanSeeTheft(player)` is false (view cone, sneak proximity and line of sight, so the eye and the gate agree); and the pockets still hold something reachable at the player's tier. Otherwise E behaves exactly as today.
- **Attempt** (real time, world runs, ≤ 2 s). Hold E and the reach advances one layer per `layerTime` (Expert × `expertReachSpeed`). The mark state is Asleep, Standing or Walking (agent speed > 0.2 m/s). Difficulty `D = clamp01(stateBase − DEX × dexPerPoint − tierBonus)`. Notice time `= lerp(maxNotice 2 s, minNotice, D)`. The twitch comes `tellLead` before the notice (Expert lead is longer). Release before the notice → take every unit in each reached layer (0 layers reached → clean abort, nothing happens). Still holding at the notice, or the mark's `CanSeeTheft` turning true mid-attempt → caught, nothing taken. The mark leaving its allowed states → abort, no catch. The player leaving reach or sneak → counts as a release. `D == 0` → one tap takes all reachable layers at once, with no meter.
- **Take:** items go into the player inventory (coins become currency through the existing `AddItem` path). One `TheftCommitted` is raised per taken stack, kind **`Pickpocket`** (appended to `TheftKind`), owner = the mark's `NPCEntity`, ids from the shared theft counter. The mark ignores Pickpocket incidents it owns. Bystanders who see a take run the normal pursue, scold and give-back flow.
- **Caught**, handled by the mark's brain only, not bystanders. Friendly → `friendlyWarnBarks` bubble, nothing recorded. Asleep → `WakeByPlayer()`. Awake → faces the player and plays a `PickpocketScoldBarks` bubble (fallback `ItemTheftScoldBarks`, then `TheftScoldBarks`). Every non-Friendly catch is recorded per NPC; a catch while an earlier one is still active within `repeatWindowHours` (24 game hours, `RestrictedAreaRules.ActiveWarnings` math) → `StartBrawl(player)` if the mark can fight, otherwise just the scold. The record is runtime only, like `TheftsWitnessed`.
- **Eye:** visible only while sneaking. It is open when any brain that would witness a theft right now sees the player, using the same guard set as `HandleTheftCommitted` (state, not incapacitated, not hostile, `CanSeeTheft`), checked every `eyeCheckInterval`. It is closed otherwise.
- All numbers live in `PickpocketConfigSO`; no magic numbers. Pure rules are EditMode-tested. GameEventSO channels for cross-system calls. Input only through `InputSystem_Actions` (`Player.Interact` held).
- **UI art direction**, matching the quest progress toast and banner. Dark earth panel at 60 % (0.06, 0.05, 0.04). Brass caps label 14 pt, spacing 6 (#8C7343). Parchment body 22 pt (#D8CCB0). Torch accent (#E0A35A). Dried blood for danger. Ornaments are warm near-white Blender sprites (round-bevelled curves, orthographic, Workbench, transparent), tinted in Unity.

**Ask First:**
- Show the rendered Blender sprites (eye open / closed, reach track, notch) before wiring them into prefabs.
- Any change to the existing item-theft confront or give-back flow beyond ignoring the mark's own Pickpocket incident.

**Never:** a hidden success roll; pausing the game; delayed discovery of unwitnessed takes; a key-item consequence note or validator / quest-skill checks (part 2); Aldric's teaching or content marking (part 3); `generate_image` / OpenRouter; reading `PlayerSkills` from an interactable; `Keyboard.current`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Beginner, standing mark with 12 coins + light key | hold through 2 layers, release before notice | 12 gold + key moved; 2 theft incidents; "PICKPOCKETED · <Name>" toast | — |
| Hold too long | still held at notice time | mark scolds; nothing taken; catch #1 recorded | — |
| Second catch within 24 h | catch #2, mark can fight | `StartBrawl(player)` | passive mark: scold only |
| Friendly mark caught | Friendly tier | friendly warn bubble, nothing recorded | — |
| Sleeping mark, Expert with high DEX | `D == 0` | one tap takes all reachable layers | — |
| Sleeping mark, catch | notice reached | `WakeByPlayer()`; catch recorded | — |
| Beginner, only heavy items left | pockets have nothing at the Beginner tier | no prompt, E = Wake / Talk | — |
| Bystander sees the take | witness in sight | bystander chases → scold → give back | mark itself ignores |
| Mark turns, sees player mid-hold | `CanSeeTheft` becomes true | caught | — |
| Release before coins layer | 0 layers | nothing happens, no record | — |

</frozen-after-approval>

## Code Map

- `Scripts/AI/NPC/NPCPresence.cs` -- `InteractPrompt` / `CanInteract` / `Interact()`: Loot, Wake, Talk; this is where the Pickpocket verb goes
- `Scripts/AI/EntityBrain.cs` -- `HandleTheftCommitted` guards (~1168), `WakeByPlayer` (2627), `StartBrawl` (2051), bark helpers, `IsAsleep`
- `Scripts/AI/EntityPerception.cs` -- `CanSeeTheft` (385), `IsSuspicious`
- `Scripts/World/InteractionSystem.cs` -- `s_nextTheftId` (58) and `RaiseTheft` (276); press handling in `LateUpdate`; legality flag on the focus event
- `Scripts/World/IInteractable.cs` -- contract (an illegal-verb default member gets added)
- `Scripts/World/StolenGoodsTracker.cs` -- records `item × itemCount` per theft id (gold via `GoldValue`)
- `Scripts/World/RestrictedAreaRules.cs` -- `ActiveWarnings` / `ShouldFight`, reused for the catch window
- `Scripts/Inventory/InventorySystem.cs` -- `Items`, `CountOf`, `TryConsume`, `AddItems`
- `Scripts/Player/PlayerSneak.cs`, `Player/PlayerStats.cs` (`Dexterity`), `Player/Progression/PlayerSkills.cs` (`HasSkill`, `_onSkillLearned`)
- `ScriptableObjects/Events/GameEventSO_TheftCommitted.cs` -- `TheftKind`
- `ScriptableObjects/Entities/NPC/WitnessProfileSO.cs` -- bark sets
- `Scripts/UI/HUD/NotificationToastUI.cs`, `QuestProgressToastUI.cs`, `Prefabs/UI/QuestProgressToast.prefab` -- the toast look to reuse
- `Tools/Blender/make_quest_banner_sprites.py` -- the sprite pipeline to mirror
- `Data/Skills/Lockpicking/*` -- the skill pair to mirror

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Config/PickpocketConfigSO.cs` + `Data/Config/PickpocketConfig.asset` -- reach 1.5 m, layerTime 0.45, expertReachSpeed 1.5, stateBase asleep 0.2 / standing 0.35 / walking 0.6, dexPerPoint 0.005, expertBonus 0.15, maxNotice 2.0, minNotice 0.7, tellLead 0.3 / 0.5, repeatWindowHours 24, eyeCheckInterval 0.15, walkingSpeed 0.2, skill ids -- all tunables
- [x] `Scripts/World/PickpocketRules.cs` (pure) + `Tests/EditMode/PickpocketRulesTests.cs` -- difficulty, notice and twitch times, layers reached at time t per tier, outcome (abort / take / caught), reachable layers per tier, prompt gate -- cover the matrix
- [x] `Scripts/World/PickpocketPockets.cs` + `PickpocketGate.cs` -- the NPC's marked items (`ItemSO` + `PocketDepth`), reachable stacks per tier (coins always); static `PlayerTier`, reset on `SubsystemRegistration` -- an interactable needs the tier without reading `PlayerSkills`
- [x] `TheftKind` + `InteractionSystem` -- append `Pickpocket`; move the theft id counter to a shared static `TheftIds.Next()`; an `IInteractable.IsIllegalAction` default member (false) ORed into the focus `illegal` flag -- red prompt, unique incident ids
- [x] `Scripts/AI/EntityBrain.cs` -- `PickpocketMarkState` (None / Asleep / Standing / Walking); `WouldWitnessTheft(thief)` factored out of the `HandleTheftCommitted` guards (behaviour unchanged); `HandlePickpocketCaught(thief)` (Friendly / wake / scold / record / brawl); ignore own-owner Pickpocket incidents; static `AnyWitnessSees(thief)` -- AI owns the reactions
- [x] `WitnessProfileSO.cs` -- `_pickpocketScoldBarks` + fallback chain; author `Data/NPCs/Shared` bark set "Hands off my purse!"-style lines (4–5) on the shared witness profile(s)
- [x] `Scripts/AI/NPC/NPCPresence.cs` -- Pickpocket verb, gate and `IsIllegalAction`; `Interact()` raises `OnPickpocketRequested` (new `GameEventSO_PickpocketRequest`, own file, payload = mark root + brain + inventory + pockets) -- dialogue path unchanged otherwise
- [x] `Scripts/Player/PlayerPickpocket.cs` (+ `Player.prefab` wiring) -- keeps `PickpocketGate.PlayerTier` up to date (Start, `OnSkillLearned`, load finished); runs the attempt from `Update`; exposes progress / layers / twitch / state for the HUD; moves items, raises thefts, sfx cues and the result toast -- player-side resolver
- [x] `Scripts/Player/PlayerWitnessSense.cs` -- while sneaking, throttled `EntityBrain.AnyWitnessSees` → `IsSeen` -- the eye source
- [x] `Tools/Blender/make_pickpocket_sprites.py` → `Art/UI/Sprites/UI_EyeOpen.png`, `UI_EyeClosed.png`, `UI_ReachTrack.png` (thin double rule, end curls), `UI_ReachNotch.png` (lozenge) -- banner-script vocabulary; catalog rows in `Art/UI/CLAUDE.md`
- [x] `ScriptableObjects/Events/GameEventSO_TitledToast.cs` + `NotificationToastUI` -- a generic titled toast that reuses `QuestProgressToast.prefab` (title / body, XP line hidden) -- "PICKPOCKETED · Ketch / 12 coins, Rusty key", "CAUGHT · Ketch / Nothing taken"
- [x] `Scripts/UI/HUD/PickpocketMeterUI.cs` + `WitnessEyeUI.cs` + prefabs under `UICanvas/Game` (own nested Canvases) -- the eye 48×28 under the crosshair; the meter 360×64 below it (toast panel, brass caps "PICKPOCKET · NAME", track + torch fill + one notch per layer, layer labels Coins / Pouch / Deep, twitch flashes the fill and notch in dried blood); poll the player components (the accepted continuous-value exception); hidden when the cursor is unlocked
- [x] `Art/Sounds` -- `Cue_PickpocketTwitch`, `Cue_PickpocketTake`, `Cue_PickpocketCaught` (2D, empty clips) + ElevenLabs prompt rows -- Valentin generates the clips
- [x] Docs -- `World/INTERACTION.md` (pickpocket section), `AI/PERCEPTION.md` (Pickpocket kind, catch record), `UI/HUD/CLAUDE.md`, `Player/CLAUDE.md`, `Data/Skills/CLAUDE.md`

**Acceptance Criteria:**
- Given a trained, sneaking player behind an idle townsperson carrying coins, when E is held and released after the coins notch, then the coins leave the NPC's inventory, the player's gold rises, and a titled toast shows.
- Given a sneaking player, when a non-hostile NPC has them in its theft sight, then the eye is open; when no witness does, it is closed; when not sneaking, it is hidden.
- Given an untrained player, when sneaking up to any NPC, then no Pickpocket prompt appears and E talks / wakes as before.
- Given a bystander watching a successful take, when it catches the player, then the existing give-back dialogue offers the taken items.
- Given the minigame, then no hold exceeds 2 s and the twitch is visible and audible (cue raised) before the notice.

## Spec Change Log

- **2026-11-30, play test, coins (human decision):** no StartingTown NPC carries coin items; their money is the
  `GoldSystem` trade purse, 500 g by default. Valentin chose "whole purse, smaller purses": the coins layer = the whole
  `GoldSystem` purse + any `GoldItemSO` stacks (the frozen "every `GoldItemSO` stack" rule still holds). StartingTown
  purses were set to 3–80 g; the four shop NPCs (Storekeeper, Blacksmith, Cook, KitchenHand) keep 500 to trade. The
  purse is raised as a `Pickpocket` theft of `config.goldItem` units so the give-back flow covers it. KEEP: the trade
  purse is the pickpocket purse (no second wallet).
- **2026-11-30, UI sizes:** the eye is 64×40 and the meter 380×92 (spec said 48×28 / 360×64); the strokes were
  thickened after an offscreen render showed hairlines at HUD size.

- **2026-11-30, review (3 reviewers), patches:** layers keep a fixed depth (coins 1 / light 2 / heavy 3 steps) so
  taking one layer per attempt is no shortcut; the notice wins over a same-frame release and a long frame is held on the
  twitch once; a sleeper waking mid-attempt = caught; cursor unlock / load start / player busy drop the attempt; the
  attempt is ended before the take / catch runs; caught sleepers get up without the trespass response, scold and glare;
  the glare always releases the agent and is dropped by any other state; gate needs inventory or purse, hostility
  checked, stale-player-safe `PickpocketGate.Clear`; dead own-goods branch removed. Deferred to `deferred-work.md`:
  give-back to the mark (Ask First), runtime-only catches, per-unit coin moves, `NPCEntity`-based mark match.
- **2026-12-01, follow-up (human decision):** goods a bystander gets back — or a knockout winner recovers — return to
  the robbed NPC (items to its inventory, gold to its purse) through a per-incident return target in
  `StolenGoodsLedger` (`TheftCommittedData.ownerObject`, recorded by `StolenGoodsTracker`); other thefts keep the old
  behaviour. The mark now recognises its own incident by `ownerObject` (per instance).

## Design Notes

Item depth enters the difficulty as time: deeper layers take longer to reach before the same notice point. `D` covers tier, DEX and the mark's state, so 0 can happen only for well-trained players on asleep or standing marks. Gating on the mark's own `CanSeeTheft` (proximity 2 m × 0.35 while sneaking ≈ 0.7 m) keeps the gate and the eye truthful: if the eye is lit by the mark, there is no prompt. Bystander-only rule for the failed attempt (Valentin, 2026-11-30): bystanders react only to a successful take, through the theft event.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all green, including `PickpocketRulesTests`
- `read_console` after compile -- expected: no errors

**Manual checks:**
- Play StartingTown and grant `beginner_pickpocket` through `execute_code`. Pickpocket a standing NPC that carries gold (one success, one caught, then a second catch → fight), a sleeping one, and one in front of a bystander. Check the eye, meter, toasts and F3 overlay. Show Valentin the screenshots.

## Suggested Review Order

**The attempt (entry point)**

- The whole hold / release loop: drop, catch-on-wake, fixed-depth steps, end-before-resolve.
  [`PlayerPickpocket.cs:182`](../../Assets/_Game/Scripts/Player/PlayerPickpocket.cs#L182)

- Re-checks the gate at the press, freezes difficulty / notice / twitch for this attempt.
  [`PlayerPickpocket.cs:138`](../../Assets/_Game/Scripts/Player/PlayerPickpocket.cs#L138)

- Whole purse to the player, recorded as gold units so bystanders can ask it back.
  [`PlayerPickpocket.cs:254`](../../Assets/_Game/Scripts/Player/PlayerPickpocket.cs#L254)

**Rules (pure, tested)**

- Notice wins over release; seen = caught.
  [`PickpocketRules.cs:120`](../../Assets/_Game/Scripts/World/PickpocketRules.cs#L120)

- Fixed layer depth closes the one-layer-per-attempt shortcut.
  [`PickpocketRules.cs:102`](../../Assets/_Game/Scripts/World/PickpocketRules.cs#L102)

- One difficulty number: mark state minus DEX and expert bonus.
  [`PickpocketRules.cs:78`](../../Assets/_Game/Scripts/World/PickpocketRules.cs#L78)

- Prompt gate conditions in one place.
  [`PickpocketRules.cs:63`](../../Assets/_Game/Scripts/World/PickpocketRules.cs#L63)

**NPC side: prompt and reactions**

- Pickpocket replaces Wake / Talk; per-frame cached gate using the mark's own theft sight.
  [`NPCPresence.cs:99`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L99)

- Catch reaction: get up, Friendly let-off, 24 h repeat window → brawl, scold + glare.
  [`EntityBrain.cs:1328`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1328)

- Glare releases the agent before detection; any other state drops it.
  [`EntityBrain.cs:1390`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1390)

- Mark ignores its own incident; guard set factored into WouldWitnessTheft.
  [`EntityBrain.cs:1179`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1179)

- Mark state for difficulty and gate (glare and busy states → None).
  [`EntityBrain.cs:1305`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1305)

- Coins layer = purse + coin items; other layers from the optional marking component.
  [`PickpocketPockets.cs:31`](../../Assets/_Game/Scripts/World/PickpocketPockets.cs#L31)

**Witness eye**

- Same rule as the theft channel, polled every 0.15 s while sneaking.
  [`EntityBrain.cs:1232`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1232)

- Eye sprite / tint swap only on change.
  [`WitnessEyeUI.cs:48`](../../Assets/_Game/Scripts/UI/HUD/WitnessEyeUI.cs#L48)

**Shared plumbing**

- Theft verb without Ownership turns the prompt red.
  [`InteractionSystem.cs:175`](../../Assets/_Game/Scripts/World/InteractionSystem.cs#L175)

- New theft kind, appended (serialized values).
  [`GameEventSO_TheftCommitted.cs:9`](../../Assets/_Game/ScriptableObjects/Events/GameEventSO_TheftCommitted.cs#L9)

- Two-line toast reusing the quest progress entry.
  [`NotificationToastUI.cs:249`](../../Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs#L249)

**HUD meter and peripherals**

- Track = time to notice; notches at each layer's fixed depth.
  [`PickpocketMeterUI.cs:94`](../../Assets/_Game/Scripts/UI/HUD/PickpocketMeterUI.cs#L94)

- Tuning values.
  [`PickpocketConfigSO.cs:1`](../../Assets/_Game/ScriptableObjects/Config/PickpocketConfigSO.cs#L1)

- Rule tests.
  [`PickpocketRulesTests.cs:1`](../../Assets/Tests/EditMode/PickpocketRulesTests.cs#L1)

- Blender sprite script (eye, track, notch).
  [`make_pickpocket_sprites.py:1`](../../Tools/Blender/make_pickpocket_sprites.py#L1)
