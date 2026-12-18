---
title: 'Arena fights 7 — the crowd'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: 'accc2f11'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/fight-rules.md'
  - '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Core/Animations/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An arena fight happens in an empty pit: nobody watches, nobody reacts (SPEC-arena-fights CAP-9).

**Approach:** A data-driven crowd: from the sign-up to a short while after the ending, selected NPCs leave their routines for stand spots around the ring, play crowd clips (an idle watch loop, reactions on events) and call out barks on fight events, then go back to their routines. The cast (user, 2026-12-18): the ladder men not in this fight (Ebb, Gorm, Jean, Cassius) and three new nameless workers who work at the quarry, the woods and the fields by day and hang around the pit 19–23.

## Boundaries & Constraints

**Always:** Every `NpcRoutine.Suspend` has its `Resume`: on every ending (after the linger), on the window closing, on `OnDisable` / region unload (load reloads the region). No spectator joins the fight (`solo: true` stays the only gate; nothing in the crowd starts or ends a brawl). Nothing fighter- or spectator-specific in code: who watches, where, what they say and which clips play is data. A spectator who is asleep, dead, unconscious, fighting or the current fighter is not taken; one busy at the sign-up joins once free. Crowd barks are ambient (`NpcVoicePlayer` group rules), subtitles only until voices record them. The three workers get the spectators' evening (work to 19, pit 19–23, bed 23–06).

**Ask First:** Any Meshy or ElevenLabs spending. Moving the pit's props or its lining to fit spots.

**Never:** The camp-wide work-hours change (still deferred); guards in the crowd or betting systems (bets only in bark text); a spectator entering the ring; named identities, dialogue topics or Glossary entries for the workers; changes to endings, payouts or quests.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Gather | Sign-up for Gorm, 20:00 | Ebb, Jean, Cassius and the free workers walk to their spots; Gorm is the fighter, not a spectator | Spot missing / NPC not loaded → skipped, one warning |
| Busy at sign-up | A worker talking to the player | Joins once the talk ends and he is back in a non-combat routine | — |
| Fight events | Hit, kick, parry (perfect block), start, win, loss, forfeit | One or more spectators at their spot react: clip + bark per event data; hits limited by chance and cooldown | No clip or no state → bark only |
| Ending | Win / loss / forfeit | Ending reaction, then after the linger every spectator `Resume`s | — |
| Unload / load mid-fight | Region reload | All resumed at once in `OnDisable` | — |
| Second sign-up during linger | New fight | Linger cancelled, crowd re-gathered for the new fighter (the old fighter may now watch) | — |
| Sleeper in the list | Spectator asleep | Not woken, not taken | — |

</frozen-after-approval>

## Code Map

- `Scripts/World/Arena/ArenaMatch.cs` -- drives the fight; calls the crowd on sign-up, start, ending, release
- `Scripts/Combat/CombatImpact.cs` -- `OnCombatImpact` (Hit / Block / PerfectBlock, attacker + victim): the crowd's hit source; needs a `Kick` flag
- `Scripts/Combat/PlayerCombat.cs`, `Scripts/AI/EntityMeleeAttacker.cs` -- raise `OnCombatImpact`; set `Kick` on a kick
- `Scripts/AI/EntityBrain.cs` -- `Say` (story) / private `RaiseSpeech`; needs a public ambient line from a given set and a crowd-clip request
- `Scripts/Core/Animations/HumanoidAIAnimationDriver.cs`, `DialogueGesturePlayer.cs`, `HumanoidAnimationBridge.cs` -- UpperBody `Gesture`-tagged states; the dialogue player releases any gesture with no line
- `Editor/Characters/DialogueGestureBuilder.cs` -- model for a crowd-clip builder (removes only `Gesture_` states)
- `Editor/Audio/Voices/VoiceLineCatalog.cs` -- a bark set outside `Data/NPCs/` is "Unowned" (`VoiceReportTests` fails)
- `Data/NPCs/CompanyGuard/` -- precedent for nameless NPCs sharing one folder

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/World/ArenaCrowdSO.cs` (new, `Data/Arena/ArenaCrowd_Area1`) -- spectators (`NPCEntity`, in spot order), per-event reactions (`ArenaCrowdEvent` Start / PlayerHit / FighterHit / Kick / Parry / Win / Loss / Forfeit: bark set, clips, chance, speakers), idle watch clips and interval, bark cooldown, linger seconds -- all tuning as data
- [x] `Scripts/World/Arena/ArenaCrowd.cs` (new) + `ArenaCrowdRules.cs` (pure: who may be taken, who reacts, cooldown) -- gather / react / disperse; listens to `OnCombatImpact` only between the player and the current fighter while fighting
- [x] `Scripts/World/Arena/ArenaMatch.cs` -- optional `_crowd`; `Gather(fight)` on sign-up, `FightStarted`, `Ended(event)` on win / loss / forfeit, `Disperse(immediate)` from `Release` (immediate from `OnDisable`)
- [x] `CombatImpact.cs`, `PlayerCombat.cs`, `EntityMeleeAttacker.cs` -- `CombatImpactFlags.Kick` set on kick contacts (hit-stop ignores it)
- [x] `EntityBrain.cs` -- `Bark(BarkSetSO, duration, priority)` (ambient) and `PlayCrowdClip(stateHash)` (refused unless in a non-combat routine and awake)
- [x] `AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `DialogueGesturePlayer.cs` -- crowd clip on UpperBody; the dialogue player leaves it alone while no line is on screen (done in the driver, which skips the gesture player's tick while a crowd clip plays: `DialogueGesturePlayer` unchanged)
- [x] `Editor/Characters/CrowdClipBuilder.cs` (new, `Tools/Characters/Build Crowd Clips`) -- imports `Animations/Crowd/*.fbx` like the gestures, writes `Crowd_<clip>` states tagged `Gesture` on UpperBody, removes only `Crowd_` states
- [x] `VoiceLineCatalog.cs` -- sets of an `ArenaCrowdSO` are own lines of its spectators
- [x] `Data/Arena/Barks/Barks_Crowd_<Event>.asset` -- 4–6 lines each, men only, bets in some lines
- [x] `Data/NPCs/CampWorker/` via `/NPC:create` (nameless, Neutral, Untrained, temporary pool voice, borrowed talking head) -- `NPC_CampWorker_Quarry`, `_Timber`, `_Field`
- [x] `StartingTown.unity` -- the three workers (routines: work spot 06–19, pit evening spot 19–23, Sleep 23–06 in free beds), `FightPit/Arena/CrowdSpots/Spot_Crowd_<n>` (6 spots on the NavMesh outside the ring radius, facing the centre; shipped 7: one per spectator, since the slots follow the spectator order and the fighter's slot stays empty), `ArenaCrowd` wired
- [x] `Tests/EditMode/ArenaCrowdRulesTests.cs`, `ArenaCrowdDataTests.cs` -- rules; every spectator has a spot, every clip a `Crowd_` state, every event a non-empty set
- [x] Docs -- Arena / NPC / Animations / Humanoids CLAUDE.md, `FightPit/CLAUDE.md`, `CampWorker/CLAUDE.md`

**Acceptance Criteria:**
- Given a sign-up at 20:00, when the fighter walks in, then every free listed spectator except the fighter walks to his spot and faces the ring.
- Given a running fight, when the player lands hits, kicks or parries, then spectators react with crowd clips and barks without a line every hit, and none of them attacks either man.
- Given any ending, when the linger ends, then every spectator is back on his routine block; and a region reload mid-fight resumes them at once.
- Given the three workers, when the clock runs a day, then each works at his site 06–19, stands at the pit 19–23 and sleeps 23–06.

## Design Notes

Crowd clips (user downloads from Mixamo, gesture settings: FBX for Unity, without skin, 30 fps) go in `Art/Characters/Humanoids/Animations/Crowd/`; first word = reaction (`watch`, `cheer`, `groan`). They play on UpperBody only, like the talking gestures, so legs and root stay on the idle and the spot.

## Verification

**Commands:**
- EditMode tests `ArenaCrowd*`, `ArenaRulesTests`, `VoiceReportTests`, `NpcFightingTierTests`, `NpcVoiceDataTests` -- pass; console free of `error CS`

**Manual checks:**
- Play StartingTown at 19:30, sign up, fight: crowd gathers, reacts, disperses; reload mid-fight resumes routines.

## Suggested Review Order

**Crowd lifecycle (gather → react → disperse)**

- Entry point: takes free spectators, sends any lingering crowd home first.
  [`ArenaCrowd.cs:86`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs#L86)

- Who may be taken; skips routines someone else holds.
  [`ArenaCrowd.cs:223`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs#L223)

- Every taken man resumed: endings after the linger, release, disable.
  [`ArenaCrowd.cs:264`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs#L264)

- Gather before the fighter's Suspend, so a linger's Resume can't undo it.
  [`ArenaMatch.cs:228`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L228)

- Endings react before Release; Release disperses unless lingering.
  [`ArenaMatch.cs:161`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L161)

**Reactions**

- Impacts between the two men only, mapped to crowd events.
  [`ArenaCrowd.cs:162`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs#L162)

- Kick and parry win over the plain hit; plain blocks ignored.
  [`ArenaCrowdRules.cs:19`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowdRules.cs#L19)

- Barks on chance and cooldown, clips per man after a random delay.
  [`ArenaCrowd.cs:175`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs#L175)

**Animation plumbing**

- Brain refuses a clip unless free, conscious and not in dialogue.
  [`EntityBrain.cs:1235`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1235)

- Crowd clip kept from the dialogue gesture player; one-frame start guard.
  [`HumanoidAIAnimationDriver.cs:104`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAIAnimationDriver.cs#L104)

- `Crowd_` UpperBody states, tagged Gesture, rebuilt idempotently.
  [`CrowdClipBuilder.cs:62`](../../Assets/_Game/Editor/Characters/CrowdClipBuilder.cs#L62)

**Kick flag**

- New flag; HeavyFlags keeps a lone kick a light hit.
  [`CombatImpact.cs:31`](../../Assets/_Game/Scripts/Combat/CombatImpact.cs#L31)

- Hit-stop reads the heavy mask, not "any flag".
  [`HitStopRules.cs:65`](../../Assets/_Game/Scripts/Combat/HitStopRules.cs#L65)

- Player kicks raise the flag on hit and through a block.
  [`PlayerCombat.cs:1000`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1000)

**Data and peripherals**

- All tuning as data; Problem() validates the asset.
  [`ArenaCrowdSO.cs:87`](../../Assets/_Game/ScriptableObjects/World/ArenaCrowdSO.cs#L87)

- Crowd lines become each spectator's own voice lines.
  [`VoiceLineCatalog.cs:48`](../../Assets/_Game/Editor/Audio/Voices/VoiceLineCatalog.cs#L48)

- Tests: rules and shipped data.
  [`ArenaCrowdRulesTests.cs:1`](../../Assets/Tests/EditMode/ArenaCrowdRulesTests.cs#L1)
  [`ArenaCrowdDataTests.cs:1`](../../Assets/Tests/EditMode/ArenaCrowdDataTests.cs#L1)
