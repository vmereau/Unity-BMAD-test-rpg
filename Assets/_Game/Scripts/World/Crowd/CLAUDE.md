# CLAUDE.md — Assets/_Game/Scripts/World/Crowd

> Loaded when Claude accesses files in this folder. Fight crowds (spec-arena-fights-7-crowd, generalized by
> spec-camp-brawl-response). Namespace: `Game.World`. The arena's own crowd driver stays in `Arena/` (`Arena/CLAUDE.md` → Crowd).

---

## What's here

| File | Role |
|------|------|
| `CrowdGathering` | Plain C# core shared by every crowd: takes a man (`NpcRoutine.Suspend(this)` + `EntityBrain.SetSpectating(true)` + `SetRoutineTarget` to his spot), watch clips, reactions (lines + clips, bark cooldown), `Release` / `ReleaseAll` (spectating off + `Resume` while the crowd still holds the routine). `Tick` drops men destroyed with their region, and lets go men disabled or whose routine someone else took (the arena's fighter `Suspend`, a story sequence's `Resume`): theirs now, never resumed by the crowd. The driver owns who, where and when |
| `CrowdRules` | **Static, pure** (`CrowdRulesTests`): `CanTake`, `CanTakeIntoBrawl`, `TryEventOf` ("fighter" = the player's opponent), `MayBark`, `PickClip`, `SpreadAngles` (ring angles) |
| `BrawlCrowd` | Scene component (StartingTown root `AreaRules`, beside `AreaLaw`): the crowd of any player brawl (below) |
| `ScriptableObjects/World/CrowdSO` | The crowd asset (`CrowdEvent` values are serialized: append only). Arena: fixed `spectators`. Brawl: no list + the "Brawl crowd" settings. `Problem(needsSpectators)` |

## Brawl crowd (spec-camp-brawl-response)

- **A brawl** = `EntityBrain.CollectPlayerBrawlOpponents`: a brain fighting the player as a knockout pair, not in a solo
  fight (the arena keeps its own crowd; scripted solo beats stay private). Polled every 0.5 s; hostile fights get no crowd.
- **Spectators:** `NPCEntity` brains within `pickRadius` (15 m) of the player, closest first, up to `maxSpectators` (6):
  `CrowdRules.CanTake` (alive, conscious, awake, free routine, not in the fight) and `CanTakeIntoBrawl` — never one that
  would join (`EntityBrain.WouldJoinPlayerFight`: defends an opponent, area law included, or is Friendly to the player and could assist him against one),
  already spectating, or whose routine someone else holds. Picked by distance, not sight. Passive NPCs may watch.
- **Ring:** centre = the player when the brawl starts, moved when he is `respotDistance` (2 m) away. Each man's angle
  starts at his bearing from the centre, then `SpreadAngles` keeps at least 360 / `maxSpectators` between neighbours; his
  spot is `ringRadius` (4.5 m) out, NavMesh-sampled within 1.5 m, facing the centre; blocked → ±25° / ±50° and a radius a
  third shorter / longer, else the last place; a point more than 2 m above or below the centre (another level) is refused.
  Spots are pooled child GOs `BrawlSpot_<n>`; a man is re-sent when his spot moves ≥ 0.5 m. When the centre moves, a man
  beyond `pickRadius` of it goes home at once (no crowd dragged along a chase).
- **Reactions** (`Data/Crowds/Crowd_CampBrawl`): Start once the first man reaches his spot; hits, kicks and parries between
  the player and **any** current opponent (a guard who joins counts); Win once the last opponent is down (one knocked out
  or killed and nobody fights the player any more); Loss on each knockout of the player. No Forfeit. Lines `Data/NPCs/Barks/Barks_Brawl_<Event>`: shared sets (any NPC
  may say them, `VoiceLineCatalog` lists them with the shared lines), unvoiced today (subtitles). Clips are the arena's.
- **Ending:** no opponent left → linger `lingerSeconds` (8) → `ReleaseAll`. A brawl starting again during the linger keeps
  the same crowd. `OnDisable` / region unload releases at once. Runtime only: after a load, the fight record re-engages the
  brawl (`Scripts/Core/Save/CLAUDE.md`) and a new crowd gathers.
- **Murder witnesses** (spec-murder-fight): every spectator (`EntityBrain.IsSpectating`) alive, conscious and awake sees an
  execute (`EntityBrain.CollectMurderWitnesses`). `CrowdGathering.Tick` lets a man go once he has a murder role (his routine
  resumes when he stops fighting / running), and `TryTake` refuses one.
- Known limits: toll intercepts and walk-up talks (`TollGate`, `NpcApproachTalk`) can still pick a held spectator (they
  check `IsInNonCombatRoutine` only; pre-existing for the arena crowd). Spectators are picked by distance, not sight.
- Any player brawl outside a solo fight gathers one: toll, trespass and theft brawls, and the arrival chaser's, too.
