---
title: 'Arena fights 4 — one complete arena fight'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: '3d127dc2'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/fight-rules.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/brownfield.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/KNOCKOUT.md'
  - '{project-root}/Assets/_Game/Prefabs/World/FightPit/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The fight pit is scenery. The player can't sign up, challenge, win, lose or forfeit a fight (SPEC-arena-fights CAP-5, CAP-6, CAP-7, `fight-rules.md`).

**Approach:** One data-driven scene component, `ArenaMatch`, at the pit runs the whole flow for the next fight in its list (`ArenaFightSO`). Dialogue does the asking through memories and choice signals: the organiser **Silas** (gang) takes the fee 19:00–23:00; the fighter **Ebb** (a worker who needs the money, rung 1, Untrained) accepts the challenge only when a new computed fact says the player is bare-handed. The fight is a solo fist brawl; a win sets a stored fact, and Silas pays the purse later through a one-shot topic and a reward. User decisions 2026-12-18: fee 10, purse 25 (fee + bonus 15); "armor" = anything in the Armor or Helmet slot, work clothes included; payout from Silas after the fight; camp work hours (19:00 / 23:00) apply here to Silas and Ebb only.

## Boundaries & Constraints

**Always:** nothing fighter-specific in code (fighter, signals, won fact in `ArenaFightSO`; fee in Silas's choice; purse in the reward). Saving blocked from sign-up to the ending, released on every ending and in `OnDisable` (unblock first, then `EndBrawl`, then `Resume`). Every `NpcRoutine.Suspend` has its `Resume`. No one joins the fight: the solo brawl already closes mutual defense; `EntityBrain.FindPlayerOpponent` must also skip a brain whose solo fight is against the player. The ring limit is a rule, never a collider. NPCs made with `NPC:create`, their lines with `NPC:dialogue`. Scene edits through Unity, not raw YAML.

**Ask First:** voice recordings (ElevenLabs credits); a new bed or building for Silas or Ebb; any change to other NPCs' routines; moving FightPit pieces.

**Never:** the ladder beyond Ebb, quests, skipping a dead man's fight with its own line (story 6); spectators and barks (story 7); the trainer (story 5); the camp-wide work hours (deferred); removing the player's gear for him; a death event or any change to looting, knockout or murder rules.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Sign up | 19–23, Silas, ≥ 10 gold, Ebb not won, alive | Choice pays 10; `SignedUp` fact on; save blocked; Ebb's routine suspended, walks to the wait spot in the pit | Ebb down / busy → walks in once free |
| Outside window / poor | Before 19, after 23 / < 10 gold | Topic hidden / choice greyed (existing gold rule) | — |
| Gang shuns player | Gang Shunned | Silas's brush-off (existing Shunned rule) | — |
| Not ready | Signed up, armor or helmet worn, or any Weapon / Offhand item | Ebb's "not ready" topic says what to take off; no fight | — |
| Challenge | Signed up, bare-handed, "Fight" choice | Dialogue closes → `StartBrawl(player, fists, solo)` | Refused → stays signed up, warning |
| Win | Ebb knocked out in the fight | Won fact set, fight over, save unblocked, routine resumed; player may loot / execute (existing) | — |
| Purse | Won fact, talk to Silas | One-shot topic, reward 25 gold + toast | — |
| Loss | Player knocked out by Ebb | Fee lost, Ebb loots as usual, fight over, routine resumed | — |
| Forfeit | Fight on, player draws with a Weapon item equipped, or flat distance to centre > ring radius, or stands above the lining height | `EndBrawl`, fee lost, fight over | — |
| Window closes | 23:00, signed up, fight not started | Sign-up dropped, fee lost, Ebb resumes | Fight already on → runs to its end |
| Load / region unload | Any phase | `OnDisable` releases all; loaded save restores gold and facts | — |
| Friendly bystander | Fight on, a Friendly NPC nearby | Does not join | — |

</frozen-after-approval>

## Code Map

- `Scripts/AI/NPC/TollGate.cs`, `TollGateRules.cs` -- template: phases, last-frame `IsFighting`, `KnockedOut` + `WasHitThisFrameBy`, signal routing
- `Scripts/World/Story/ArrivalSequence.cs` -- Suspend / `SetRoutineTarget` / `BlockSaving` / release order, arrival by flat distance
- `Scripts/AI/EntityBrain.cs:2441` -- `FindPlayerOpponent` (assist), `IsSoloFight`
- `Scripts/Core/State/WorldStateManager.cs:139,165` -- computed-fact dispatch and `SetFact` refusal list
- `ScriptableObjects/Facts/HourWindowFact.cs` -- pattern for a pull-only computed fact
- `Editor/QuestExplorer/QuestDetailView.cs:855`, `QuestValidator.cs:539,690` -- fact type name, V19, evaluable
- `Scripts/World/DialogueSystem.cs:554,824` -- gold cost, signal after payment
- `ScriptableObjects/Rewards/PlayerRewardSO.cs` -- purse on a DialogueFact
- `Scenes/StartingTown.unity` -- `Area1_Blockout/FightPit`, `NpcRoutineSpots`, `NPCs/{Workers,Gang}`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Facts/BareHandedFact.cs` + `WorldStateManager` + Quest Explorer -- computed, pull-only: player has nothing in Armor, Helmet, Weapon, Offhand; pure `BareHandedRules`
- [x] `ScriptableObjects/World/ArenaFightSO.cs` -- fighter `NPCEntity`, sign-up and challenge `DialogueSignalSO`s, won `WorldFact`
- [x] `Scripts/World/Arena/ArenaRules.cs` -- pure: next fight, ending (Ongoing / Win / Loss / Forfeit), out of ring, window cancel
- [x] `Scripts/World/Arena/ArenaMatch.cs` -- scene component: fights list, `HourWindowFact` window, `SignedUp` fact, ring centre / radius / max height, wait spot, signal channel; phases Idle → SignedUp → Fighting → Idle
- [x] `Scripts/AI/EntityBrain.cs` -- `FindPlayerOpponent` skips a solo fight against the player
- [x] `/NPC:create` Silas (gang, Trained, fights back: `DetectionRange` 8, as in the approved draft) and Ebb (Neutral worker, `DetectionRange` > 0, Untrained, temporary pool voices, existing talking heads)
- [x] `/NPC:dialogue` -- Silas: sign-up (19–23, choice 10 gold + signal; hidden when signed up, Ebb won or Ebb dead), purse (won fact, one-shot, `PlayerReward` 25 gold), greeting. Ebb: greeting (needs the money), challenge (signed up ∧ bare-handed, signal), not ready (signed up ∧ ¬bare-handed)
- [x] `Data/Arena/` -- `ArenaFight_Ebb`, signals, `WorldFact_Arena_SignedUp`, `WorldFact_Arena_Won_Ebb`, `HourWindowFact_Arena_19_23`, `BareHandedFact_Player`
- [x] `StartingTown.unity` -- Silas, Ebb, routines (Ebb 06–19 quay, 19–23 fighters' corner, 23–06 sleep; Silas 06–19 betting table, 19–23 outside the gateway, 23–06 night Stand spot (no free gang bed); Ebb's bed = east court shed's west `FloorBed`, given an NPC approach + anchor), wait spot, `ArenaMatch` under `FightPit`
- [x] `Tests/EditMode/` -- `ArenaRulesTests`, `BareHandedRules` (in `ArenaRulesTests`), assist skip (reuses tested `IsSoloFight`), `ArenaFightEbbDataTests`: Ebb data (fee 10, purse 25, memory gates)
- [x] Docs -- `Scripts/World/Arena/CLAUDE.md` (new, + root index row), `Data/Facts/CLAUDE.md`, `RELATIONS.md`, `Scripts/AI/NPC/CLAUDE.md` cast, `FightPit/CLAUDE.md`, SPEC Decisions (armor, payout)

**Acceptance Criteria:**
- Given a new game at 19:30 with 10 gold, when the player pays Silas, talks to Ebb in work clothes, takes them off and talks again, then the fight starts, and knocking Ebb out then talking to Silas pays 25 gold once.
- Given a fight in progress, when the player presses F5, then saving is refused; after any ending it is allowed.
- Given a loss or forfeit before 23:00, when the player talks to Silas, then he can sign up again for 10.
- Given the EditMode suite, then every test passes and the console has no `error CS`.

## Design Notes

The win is only the knockout: an execute stomp always comes after it, so it follows today's murder rule and the purse stays owed. `SignedUp` is a stored `WorldFact` so memories can read it, but it is only true while saving is blocked, so no save ever holds it. An attack on Ebb before the challenge is a plain brawl (existing rules), not a win.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all pass; `read_console` free of `error CS`

**Manual checks:**
- Play the acceptance path in StartingTown (dev time skip to 19:00), plus a loss, a forfeit by leaving the ring and by drawing a sword, and the 23:00 cancel; then the user plays it.

## Suggested Review Order

**The match: sign-up to release**

- Entry point: a dialogue signal signs up for the next unwon fight only.
  [`ArenaMatch.cs:157`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L157)

- Sign-up blocks saving, sets SignedUp, parks the fighter's routine at the wait spot.
  [`ArenaMatch.cs:172`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L172)

- Start waits for a closed dialogue and the player in the ring (review fix).
  [`ArenaMatch.cs:112`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L112)

- Each frame scores the fight; the previous frame covers the fighter's switch to looting.
  [`ArenaMatch.cs:128`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L128)

- One exit for every ending; EndBrawl only on forfeit, broken off or unload.
  [`ArenaMatch.cs:198`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L198)

- Region unload releases too, so no save ever holds SignedUp.
  [`ArenaMatch.cs:75`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L75)

**Rules (pure)**

- Ending order: dead, fighter down, player down, forfeit, disengaged.
  [`ArenaRules.cs:34`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L34)

- Forfeit: out of ring, drawn weapon, or gear put on after the challenge.
  [`ArenaRules.cs:48`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L48)

- Ring limit is a rule, height judged only on the ground (jumps allowed).
  [`ArenaRules.cs:56`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L56)

- Window judged once the dialogue closed: time runs while talking.
  [`ArenaMatch.cs:227`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L227)

**No one joins**

- The player's friends skip a solo fight, as defenders already did.
  [`EntityBrain.cs:2452`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2452)

**Bare-handed fact**

- Computed, pull-only: Armor / Helmet / Weapon / Offhand empty.
  [`BareHandedFact.cs:19`](../../Assets/_Game/ScriptableObjects/Facts/BareHandedFact.cs#L19)

- One gear reader shared with the arena's forfeit.
  [`BareHandedFact.cs:41`](../../Assets/_Game/ScriptableObjects/Facts/BareHandedFact.cs#L41)

- Dispatched by type, refused by SetFact like the other computed facts.
  [`WorldStateManager.cs:147`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L147)

- V27 flags it in quest parts and event-driven scene readers.
  [`QuestValidator.cs:247`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L247)

**Data and tests**

- A rung is data: fighter, two signals, won fact.
  [`ArenaFightSO.cs:30`](../../Assets/_Game/ScriptableObjects/World/ArenaFightSO.cs#L30)

- Shipped data: fee 10, purse 25, memory gates.
  [`ArenaFightEbbDataTests.cs:46`](../../Assets/Tests/EditMode/ArenaFightEbbDataTests.cs#L46)

- Rule tests: endings, forfeit, ring, start, bare-handed.
  [`ArenaRulesTests.cs:25`](../../Assets/Tests/EditMode/ArenaRulesTests.cs#L25)
