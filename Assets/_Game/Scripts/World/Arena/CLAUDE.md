# CLAUDE.md — Assets/_Game/Scripts/World/Arena

> Loaded when Claude accesses files in this folder. Arena fights at the fight pit (spec-arena-fights; story 4,
> `spec-arena-fights-4-one-fight`, ships the first fight). Namespace: `Game.World`.

---

## What's here

| File | Role |
|------|------|
| `ArenaMatch` | Scene component (StartingTown `Area1_Blockout/FightPit/Arena`, at the ring centre): sign-up → challenge → fight → end, for the next fight of its ladder |
| `ArenaRules` | **Static, pure.** Next fight (dead men skipped), rung reached, how a running fight ends, forfeit, ring limit (`ArenaRulesTests`) |
| `ArenaSparring` | Plain class owned by `ArenaMatch`: two men at a time spar in the ring while no fight is on (Sparring below) |
| `ScriptableObjects/World/ArenaSparSO` | The pairs, bouts per turn, bout / rest lengths, marks, drift, delays (`Data/Arena/ArenaSpar_Area1`: Nando and Gregor, then two nameless workers of the evening crowd, `CampWorker_Quarry` and `_Field`; never Jean, who must stay free to talk and train), referenced by the ladder's `spar` (none = no sparring) |
| `ScriptableObjects/World/ArenaFightSO` | One rung: fighter (`NPCEntity`, his `KilledFact` = `DeadFact`), sign-up signal, challenge signal, won fact, signed-up fact, purse fact (the organiser's purse topic fact; `Data/Arena/ArenaFight_<Fighter>`) |
| `ScriptableObjects/World/ArenaLadderSO` | The rungs in order (`Data/Arena/ArenaLadder_Area1`: Nando, Gregor, Jean, Cesare); `ReadState` reads each rung's won / dead (/ paid) facts |
| `ScriptableObjects/Facts/ArenaRungReachedFact` | Computed `Arena.Reached.<fight>`: every earlier rung of its ladder is closed out, i.e. won **and its purse claimed** (`purseFact`; none = paid), or its man dead unbeaten (spec-arena-silas-dialogue-pass: the next fight waits for the last purse). `ArenaRules.NextFight` (the match) ignores the purse. Pull-only (memory conditions only, V27); gates Florian's sign-up and dead-man topics |
| `ArenaCrowd` | Scene component beside `ArenaMatch`: takes its fixed list of free spectators to their spots during a fight, sends them back (Crowd below). The men, clips and lines are the shared `CrowdGathering` (`Scripts/World/Crowd/CLAUDE.md`) |
| `ScriptableObjects/World/CrowdSO` | The crowd asset (was `ArenaCrowdSO`, same script GUID): spectators (in spot order), one reaction per `CrowdEvent`, watch clips, timings (`Data/Arena/ArenaCrowd_Area1`, `CrowdDataTests`) |
| `ScriptableObjects/Facts/BareHandedFact` | Computed `Player.BareHanded`: nothing in Armor / Helmet (work clothes count), Weapon or Offhand (rings, necklace allowed) |

Nothing fighter-specific is in code: a new rung is data (an `ArenaFightSO` in the ladder, its `WorldFact_Arena_Won_` /
`_SignedUp_<Fighter>` facts, an `ArenaRungReachedFact`, the organiser's sign-up, purse and dead-man topics, the fighter's
fight / not-ready topics, a quest `Arena<Fighter>` and its XP reward). `ArenaLadderDataTests` checks every rung.

## Ladder (spec-arena-fights-6-full-ladder)

- **Next fight** = first rung neither won nor its man dead (`ArenaRules.NextFight(won, dead)`); none left = the chain is
  over (the champion beaten or dead).
- **A dead man is skipped:** his sign-up topic is closed by his `KilledFact`, and Florian's one-shot `Mem_Silas_Dead_<Fighter>`
  ("What about X?", unlock reached + dead, closed by the won fact) stands in for the fight. His quest never starts.
- **One quest per fight** (`docs/World/Quests/Arena<Fighter>.md`): start = the paid choice's `DialogueFact_Silas_SignUp_<Fighter>_Paid`,
  completed = the won fact, failed = his or Florian's `KilledFact`; no steps; XP 50 / 100 / 150 / 250 via
  `PlayerReward_Arena<Fighter>_Completed`. A loss or forfeit leaves it open: signing up again pays the fee again.
  The first sign-up closes on the Paid fact; every later one is `Mem_Silas_SignUpAgain_<Fighter>` (unlocks on it; same fee, signal and paid
  reply), which says the last fee is gone. A new rung needs both; change a fee in both.
- **Per-fight signed-up fact:** `ArenaMatch` sets the shared `WorldFact_Arena_SignedUp` (closes every sign-up topic) and the
  fight's own `signedUpFact` (opens only that man's fight topics), clears both on release.
- **Any win:** `_anyWinFact` = `WorldFact_Arena_FirstWin`, set on every win (and once on the first frame after any load when an older save already holds a
  won fact). Jean's Greeting (closed) and Respect (opened) read it, whoever the first win was against. Train opens on `DialogueFact_Jean_Respect`,
  set by Respect, by `Mem_Jean_Beaten` (he was beaten himself) or by `Mem_Jean_NoPit` (Florian dead with no win: he teaches anyway).
- The Quest Explorer lists each fight's won / signed-up facts as set by `[Arena]` (`QuestIndexCollector.AddArenaFightSetters`).

---

## Flow

1. **Sign-up:** the organiser's topic (Florian, `Mem_Silas_SignUp_<Fighter>`, unlocked by `HourWindowFact_Arena_19_23` + the rung's `ArenaRungReachedFact` + `DialogueFact_Silas_Introduced`, the reply that ends his "Who are you?") has a
   choice with `goldCost` (the fee, paid before the signal) and `signal` = the fight's `signUpSignal`. `ArenaMatch` hears it on
   `OnDialogueSignal` only for the **next** fight (first neither won nor its man dead): sets `WorldFact_Arena_SignedUp` and the fight's `signedUpFact`, suspends the fighter's `NpcRoutine` and sends him to
   `_waitSpot` (`SetRoutineTarget`). A fighter not loaded (`PersistentID.TryGetActive`) = warning, fee lost.
2. **Challenge:** the fighter's fight topic (unlock his own `WorldFact_Arena_SignedUp_<Fighter>` + `BareHandedFact_Player`) raises `challengeSignal`; the not-ready
   topic (SignedUp, hidden while bare-handed) turns the player away. The "Ready." choice closes the dialogue itself
   (`ChoiceOption.closesDialogue`; every rung's fight choice must set it, `ArenaLadderDataTests`). Once the dialogue closes (`CursorManager.IsLocked`)
   **and both men stand in the ring** (`ArenaRules.CanStart`; a challenge made outside, or before the fighter got there,
   waits; started from his evening spot he lost sight of the player behind the lining and gave up):
   `StartBrawl(player, useFists: true, solo: true)`.
3. **Fight:** `ArenaRules.Evaluate` each frame. **Win** = the fighter unconscious → `wonFact` (the purse topic unlocks: a
   one-shot `DialogueFact` + `PlayerReward_Arena_Purse_<Fighter>`, synced to `Player.prefab`; every win also sets `WorldFact_Arena_FirstWin`, which opens
   the trainer Jean's Respect and Train topics and closes his brush-off; the fight's quest completes on the won fact). **Loss** = the player knocked
   out by him (he loots the player as any non-Friendly winner; no `EndBrawl`, which would cancel the looting). **Forfeit** =
   player outside `_ringRadius`, or standing (not jumping) above `_maxHeight`, or drawn with something in the Weapon slot
   (fists drawn are the fight), or armor / helmet / offhand put on (`BareHandedRules.ReadGear`) → `EndBrawl`.
   Fighter dead or no longer fighting the player = broken off.
4. **Release** (every ending, the window closing before the fight (judged once the dialogue is closed: time runs while
   talking), a dead fighter, `OnDisable` / region unload): SignedUp false (**not while `SaveSystem.IsLoading`**: a load
   restores the save's facts before it unloads the region) → `EndBrawl` on a forfeit, a broken-off fight or an unload →
   routine `Resume` → Idle.
5. **Save / load** (spec-save-in-combat): saving is allowed in every phase. `ArenaMatch` is a fight-record participant
   (`Scripts/Core/Save/CLAUDE.md` → Fight record): it writes its fight (asset name) and phase; the fighter's spot, health
   and brawl are his own brain's entry. On load it resumes only when the saved rung is still the next fight
   (`ArenaRules.CanResume`, phase read by `TryReadSavedPhase`): same fighter taken, crowd gathered, routine suspended;
   SignedUp / Challenged warp him to `_waitSpot`; Fighting starts the solo fist brawl if his brain hasn't already and tells
   the crowd the fight is on (spectators walk to their spots). A failed resume, or a save with no match while a signed-up
   fact is true, clears the signed-up facts with a warning.

## Sparring (spec-arena-sparring)

- **When:** ticked while `ArenaMatch` is Idle, inside `_window`, with no crowd gathered and no load. Phases
  Gathering → Bout → Rest → Bout…, decided by the pure `ArenaRules.NextSparStep`.
- **Turns:** after `boutsPerTurn` (3) bouts the pair leaves the ring and the next one that can come walks in. A pair with a man dead, asleep or
  busy misses its turn; with nobody to follow, the same two go on. Every man needs `DetectionRange` > 0 (`Problem()` says so): `StartBrawl` refuses a passive one.
- **A real fight with pulled blows:** `StartBrawl(other, useFists, solo, pullBlows: true)` on both brains
  (`EntityMeleeAttacker.PulledTarget`): hits, stagger, knockdown and sounds as usual, 0 health. Any hit that does take health is real: the brain
  drops the spar and reacts as at rest, and the spar lets both go.
- **The player in the ring** ends the bout and holds the next one until he has been out `restartDelay` seconds; the men stay
  on their marks, so either can be talked to: from the walk in until the spar ends, `NPCPresence.BusyTopic` gives his training answer
  (`SparPair.firstTraining` / `secondTraining`; the nameless workers have none) in place of his topics. A man talking, about to talk or eating after a fight also holds it.
- **Given up** (routines resumed): the hours end, a sign-up or a restored match (`TakeOverFighter` stops it **before** gathering the crowd, which
  refuses a held man), a man lost to another fight, a time skip (`onTimeSkipped`, so nobody walks out of a skipped hour),
  marks not reached in `gatherSeconds`. Only men still held (`NpcRoutine.IsHeldBy`) are resumed.
- The marks are made at runtime under the ring's centre; nothing is saved. No crowd watches it.

## Crowd (spec-arena-fights-7-crowd)

- **Gather** at the sign-up (`ArenaMatch` → `ArenaCrowd.Gather`): each spectator that is loaded, not the fighter, alive,
  conscious, awake, in a free routine (Idle / Patrolling: not fighting) and whose `NpcRoutine` nobody else holds
  (`IsSuspended`: a story sequence, the arena's own fighter) is taken: `NpcRoutine.Suspend` and `SetRoutineTarget` to his
  `Spot_Crowd_<n>` (a man in dialogue walks once it closes). A man busy at the sign-up is retried every second until the fight
  ends (so a man woken or freed joins late). No `NpcRoutine` or no spot = one warning per gather, skipped; not loaded or dead =
  skipped silently. `ArenaMatch` gathers the crowd **before** suspending its fighter: a sign-up during the linger sends the
  last crowd home, and the new fighter may have been in it.
- **Watch:** once the fight starts, each one at his spot plays a watch clip every 5–10 s. **React:** impacts between the
  two men (`OnCombatImpact`, `CrowdRules.TryEventOf`: player hit, fighter hit, kick, parry; a plain block and any
  third man are ignored) and the start, win, loss and forfeit. Per event: `barkChance` then `speakers` of the men at their
  spots say a line (`EntityBrain.Bark`, through `NpcVoicePlayer`, 3 at most at once), each rolls `clipChance` for one of the
  event's clips after a random delay (≤ 0.5 s). Hits share a 4 s cooldown; start and endings ignore it.
- **Disperse:** an ending lingers 8 s (the win / loss / forfeit cheers), then `NpcRoutine.Resume` on every taken man;
  `Release` (a fight that never started, a dead fighter), `OnDisable` and a region unload resume at once. A new sign-up first
  sends any earlier crowd home.
- **No spectator joins:** they are kept out by the solo brawl like everyone (`Scripts/AI/RELATIONS.md`) and marked spectating
  (spec-camp-brawl-response); the brawl crowd ignores solo fights and suspended routines. A brawl spectator signed up as
  the next fighter (during the linger) is the match's: its `Suspend` replaces the crowd's hold and the crowd lets him go
  without resuming him. A spectator who
  starts fighting the player leaves the crowd's reactions (not in a free routine) and his routine resumes at the end.
- Clips are `Crowd_<clip>` UpperBody states (`Art/Characters/Humanoids/CLAUDE.md` → *Crowd clips*); lines are
  `Data/Arena/Barks/Barks_Crowd_<Event>` (men only, unvoiced: subtitles; `VoiceLineCatalog` counts them as each spectator's own
  lines, so recording one man's voice includes them).
- Kicks carry `CombatImpactFlags.Kick` (player and NPC), a light hit for hit-stop (`CombatImpact.HeavyFlags`).

## Champion lines (spec-arena-fights-8-champion-lines)

- Once `WorldFact_Arena_Won_Cassius` is set, Hobb, Aldo (after his intro), Jean (after his Respect topic), Gregor, Cesare
  and Nando each have a one-shot `Champion` topic
  (`Mem_<Folder>_Champion`, closed by `DialogueFact_<Folder>_Champion`). Nothing else changes. Data only; another speaker is
  a memory and a topic, checked by `ArenaChampionLinesTests` (at least three). Nando has two versions by his fee plea's answer
  (`_Repaid` / `_ToldOff`, sharing one heard-fact), none while it is unanswered. A Cesare killed before he was beaten makes no champion: no lines (one
  killed after the knockout still lost, and the lines stay). They don't say when it happened, so they hold on any later day.

## Rules

- **The ring limit is a rule, never a collider** (no invisible walls): `ArenaRules.IsOutOfRing`. StartingTown: radius 7,
  max height 0.9 (floor y −0.83; the lining's walk ledges stand at y 0.4, the floor circle is 5.5 m).
- **No one joins:** `solo: true` keeps the fighter's friends out (`TryDefendMember`) and the player's friends out
  (`FindPlayerOpponent` skips solo fights) — `Scripts/AI/RELATIONS.md`.
- A brawl the player starts before the challenge is a plain brawl, not an arena fight.
- A stomp after the knockout kills: the win stands, and the murder rule applies as anywhere (`Scripts/AI/KNOCKOUT.md`).
- Work hours: the camp-wide shift (work ends 19:00, bed 23:00) is a separate spec; stories 4–7 gave only their own cast evening
  routines (`Scripts/AI/NPC/CLAUDE.md` → routine cast), the crowd's three camp workers included.
