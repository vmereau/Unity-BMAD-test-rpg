---
title: 'Camp brawl response: area-law defense and generic spectators'
type: 'feature'
created: '2026-12-19'
baseline_commit: 'fb370d1d'
status: 'done'
context:
  - '{project-root}/_bmad-output/forge/witnessed-murder-fight/forged-idea.md'
  - '{project-root}/Assets/_Game/Scripts/AI/RELATIONS.md'
  - '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** When the player brawls with a camp worker, Company guards stay out (workers are `Faction_Neutral`, defense off) and every other NPC goes on with its routine as if nothing happened; only the arena has a crowd.

**Approach:** (1) An area's **law faction** (Area 1: Company) defends any non-hostile NPC inside its area, as a third case of `FactionSO.Defends`. (2) The arena crowd's behaviour becomes a shared crowd core; a new **brawl crowd** picks free NPCs near any player brawl, rings them around the moving fight and reacts with lines and clips, while the arena keeps its fixed list and spots.

## Boundaries & Constraints

**Always:**
- Law of an area = `AreaLaw` scene component in the region scene (StartingTown → `Faction_Company`); one active at a time, read as `AreaLaw.CurrentLaw` (story 4 reads it as a fine owner). It covers the whole loaded region.
- Law defense: the defender's combat faction is the current law, the defended is an NPC (never the player) whose faction is not list-hostile to the law. An opponent the law also defends is skipped (worker vs worker, gang vs worker: guards stay out; monster vs worker: guards join).
- The "Friendly to the player stays out" skip of member defense reads `PlayerRelationship.IsFriendlyByOverride`, not the tier: membership gives no exemption (applies to all mutual defense). A law member Friendly only by standing no longer assists the player against an NPC it defends by law; a personal friend still does.
- Brawl crowd: a fight is a brawl when a brain fights the player as a knockout pair, not solo (the arena stays `ArenaCrowd`'s). Spectators: `NPCEntity` brains within the pick radius, free routine, awake, alive, conscious, `NpcRoutine` not suspended, not in the fight, and not one that would join it (defends an opponent, or non-passive and Friendly-tier to the player).
- Every taken spectator: `NpcRoutine.Suspend` and a spectating flag on its brain that blocks `TryJoinNearbyFight`; every dispersal (linger end, `OnDisable`, region unload) clears it and calls `Resume`. A spectator the player hits fights back as today and leaves the reactions.
- The brawl stays non-lethal; knockout and looting rules unchanged. Crowds are runtime only (fight record of story 1 untouched: after a load the re-engaged brawl gathers a new crowd).

**Ask First:** changing a shipped arena crowd behaviour or asset value; adding crowd clips or voicing lines.

**Never:** stories 3–4 (pending murder, fleeing, NPC execute, fine records); invisible colliders; event-based call for help; spectators joining a fight.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Worker hit | Player hits a non-passive worker, a guard 8 m away | Worker brawls, guard joins as a brawl (aggro target, fists if the worker's fistfight), `memberDefendBarks` | N/A |
| Member player | Player is a Company member, hits a worker | Guard defends the worker; does not assist the player | N/A |
| NPC vs NPC | Gang member brawls a worker; monster attacks a worker | Guards stay out; guards engage the monster | N/A |
| No law | Region without `AreaLaw` | Defense as before | N/A |
| Two laws | Second `AreaLaw` enabled | First kept, one warning | warning |
| Crowd | Brawl starts, 4 free workers within 15 m | Up to `maxSpectators` walk to ring spots facing the player, watch clips, Start line | N/A |
| Moving fight | Player moves > `respotDistance` from the ring centre | Ring recentred, spectators re-sent | spot off NavMesh → previous spot kept |
| Ending | Last opponent down / player down / fight dropped | Win / Loss / no line, linger, every routine resumed | N/A |
| Arena | Arena fight | Arena crowd as today; brawl crowd ignores the solo fight and suspended men | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Factions/FactionSO.cs` -- `Defends`; add the law overload
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `FindMemberOpponent`, `FindPlayerOpponent`, `TryJoinNearbyFight`
- `Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs`, `ArenaCrowdRules.cs`, `ScriptableObjects/World/ArenaCrowdSO.cs` -- crowd to generalize
- `Assets/_Game/Scripts/World/Arena/ArenaMatch.cs` -- crowd driver (event enum)
- `Assets/_Game/Editor/Audio/Voices/VoiceLineCatalog.cs`, `Editor/Characters/CrowdClipBuilder.cs` -- read the crowd SO
- `Assets/_Game/Scenes/StartingTown.unity` -- region scene for `AreaLaw` + `BrawlCrowd`

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Factions/AreaLaw.cs` -- new scene component: `_lawFaction`, static `Current` / `CurrentLaw`, warn on a second, reset on `SubsystemRegistration`
- [x] `ScriptableObjects/Factions/FactionSO.cs` -- `Defends(self, selfGroup, other, otherGroup, otherIsPlayer, areaLaw)`
- [x] `Scripts/AI/EntityBrain.cs` -- law-aware defend and assist skips, override-only friendly skip, `SetSpectating`, `WouldJoinPlayerFight(opponent)`, static `CollectPlayerBrawlOpponents(player, list)`
- [x] `ArenaCrowdSO` → `ScriptableObjects/World/CrowdSO.cs` (same `.meta` GUID), `ArenaCrowdEvent` → `CrowdEvent` (values unchanged); `spectators` optional (fixed list); add brawl settings `pickRadius` 15, `maxSpectators` 6, `ringRadius` 4.5, `respotDistance` 2
- [x] `Scripts/World/Crowd/CrowdGathering.cs` -- plain C# core moved out of `ArenaCrowd`: take / release, watch clips, reactions, linger, disperse, spectating flag
- [x] `Scripts/World/Crowd/CrowdRules.cs` -- `ArenaCrowdRules` moved and renamed; add `SpreadAngles(bearings, minGapDeg)` and the brawl `CanTake`
- [x] `Scripts/World/Arena/ArenaCrowd.cs` -- fixed list and spots on the shared core, behaviour unchanged
- [x] `Scripts/World/Crowd/BrawlCrowd.cs` -- polls player brawls, picks spectators, owns moving spot transforms (NavMesh-sampled), Win / Loss from the opponents seen, exposes `Spectators` (story 3)
- [x] `Data/Crowds/Crowd_CampBrawl.asset` + `Data/NPCs/Barks/Barks_Brawl_<Event>` (Start, PlayerHit, FighterHit, Kick, Parry, Win, Loss; camp wording, arena clips reused; shared sets so any NPC's voice includes them)
- [x] `Scenes/StartingTown.unity` -- root GO `AreaRules` (`AreaLaw` → Company, `BrawlCrowd` → `Crowd_CampBrawl`), outside `Area1_Blockout`
- [x] Editor + tests: `VoiceLineCatalog`, `CrowdClipBuilder`, `HumanoidTemplateControllerTests` renames; `ArenaCrowdRulesTests` → `CrowdRulesTests` (+ spread, brawl take), `ArenaCrowdDataTests` → `CrowdDataTests` (+ brawl asset), `FactionTests` (law cases)
- [x] Docs: `RELATIONS.md` (law defense, override skip, out-of-scope line), `Arena/CLAUDE.md` (shared core), new `Scripts/World/Crowd/CLAUDE.md`, `Factions/CLAUDE.md` (`AreaLaw`), root index

**Acceptance Criteria:**
- Given StartingTown in Play, when the player punches a worker near a guard, then the guard joins the brawl within a scan and nearby free workers gather around and comment.
- Given the arena fight, when it runs, then its crowd behaves as before and no brawl crowd forms.
- Given any crowd dispersal, then no taken NPC is left with a suspended routine or the spectating flag.

## Design Notes

Ring spots: each spectator's angle starts at its bearing from the centre (they arrive from their side), then `SpreadAngles` pushes neighbours apart to at least `360 / maxSpectators`. A spot is `centre + dir × ringRadius`, NavMesh-sampled within 1.5 m, facing the centre. Hits count between the player and any current brawl opponent (`CrowdRules.TryEventOf`, "fighter" = the player's opponent). A brawl restarting during the linger keeps the same crowd.

Known limits: a passive NPC hit by the player never enters Engaging, so the law doesn't defend it (story 3's victim reactions); spectators are picked by distance, not sight.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all pass, no `error CS` in the console

**Manual checks (if no CLI):**
- Play StartingTown: punch a worker beside a guard; guard joins, workers ring the fight, lines show, routines resume after the linger. Arena fight unchanged.

## Suggested Review Order

**Area law**

- Entry point: law defense = law member, NPC not list-hostile to the law, never the player.
  [`FactionSO.cs:173`](../../Assets/_Game/ScriptableObjects/Factions/FactionSO.cs#L173)

- Defend scan: law-aware defended / skipped sides; against the player only in a brawl.
  [`EntityBrain.cs:2473`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2473)

- Assist scan: a standing friend never helps against the law's own; shared filter.
  [`EntityBrain.cs:2534`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2534)

- One law per loaded area; a waiting one takes over when the first goes.
  [`AreaLaw.cs:48`](../../Assets/_Game/Scripts/Factions/AreaLaw.cs#L48)

**Spectators never join**

- Spectating blocks assist and defense against the player, not against monsters.
  [`EntityBrain.cs:2384`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2384)

- The crowd's filter mirrors the join scans so a would-be joiner is never taken.
  [`EntityBrain.cs:2402`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2402)

**Shared crowd core and routine ownership**

- Routine holder: a later Suspend or Resume takes the NPC away from the crowd.
  [`NpcRoutine.cs:109`](../../Assets/_Game/Scripts/AI/NPC/NpcRoutine.cs#L109)

- Take = suspend as holder + spectating + walk to the spot.
  [`CrowdGathering.cs:64`](../../Assets/_Game/Scripts/World/Crowd/CrowdGathering.cs#L64)

- Tick lets go of men disabled or taken over, without resuming them.
  [`CrowdGathering.cs:107`](../../Assets/_Game/Scripts/World/Crowd/CrowdGathering.cs#L107)

- The arena crowd now drives the same core; its behaviour is unchanged.
  [`ArenaCrowd.cs:181`](../../Assets/_Game/Scripts/World/Arena/ArenaCrowd.cs#L181)

**Brawl crowd**

- Poll: brawl start, linger, ring recentre, stragglers, taking free men.
  [`BrawlCrowd.cs:109`](../../Assets/_Game/Scripts/World/Crowd/BrawlCrowd.cs#L109)

- Win once the last opponent is down; Loss on each knockout of the player.
  [`BrawlCrowd.cs:162`](../../Assets/_Game/Scripts/World/Crowd/BrawlCrowd.cs#L162)

- Who may watch: free, awake, not in the fight, would not join.
  [`BrawlCrowd.cs:230`](../../Assets/_Game/Scripts/World/Crowd/BrawlCrowd.cs#L230)

- Ring spots: spread angles, NavMesh fallbacks, same level only.
  [`BrawlCrowd.cs:270`](../../Assets/_Game/Scripts/World/Crowd/BrawlCrowd.cs#L270)

- A man the fight leaves behind goes home.
  [`BrawlCrowd.cs:294`](../../Assets/_Game/Scripts/World/Crowd/BrawlCrowd.cs#L294)

**Data and rules**

- Ring angle spreading (pure, tested).
  [`CrowdRules.cs:61`](../../Assets/_Game/Scripts/World/Crowd/CrowdRules.cs#L61)

- Brawl crowd settings and the optional fixed list.
  [`CrowdSO.cs:86`](../../Assets/_Game/ScriptableObjects/World/CrowdSO.cs#L86)

**Tests**

- Law defense rules and AreaLaw registration.
  [`FactionTests.cs:201`](../../Assets/Tests/EditMode/FactionTests.cs#L201)

- Take-into-brawl and ring-spread rules.
  [`CrowdRulesTests.cs:87`](../../Assets/Tests/EditMode/CrowdRulesTests.cs#L87)

- Brawl crowd data and the StartingTown wiring.
  [`CrowdDataTests.cs:99`](../../Assets/Tests/EditMode/CrowdDataTests.cs#L99)

