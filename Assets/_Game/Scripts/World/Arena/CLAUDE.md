# CLAUDE.md — Assets/_Game/Scripts/World/Arena

> Loaded when Claude accesses files in this folder. Arena fights at the fight pit (spec-arena-fights; story 4,
> `spec-arena-fights-4-one-fight`, ships the first fight). Namespace: `Game.World`.

---

## What's here

| File | Role |
|------|------|
| `ArenaMatch` | Scene component (StartingTown `Area1_Blockout/FightPit/Arena`, at the ring centre): sign-up → challenge → fight → end, for the next fight of its ladder |
| `ArenaRules` | **Static, pure.** Next fight, how a running fight ends, forfeit, ring limit (`ArenaRulesTests`) |
| `ScriptableObjects/World/ArenaFightSO` | One rung: fighter (`NPCEntity`), sign-up signal, challenge signal, won fact (`Data/Arena/ArenaFight_<Fighter>`) |
| `ScriptableObjects/Facts/BareHandedFact` | Computed `Player.BareHanded`: nothing in Armor / Helmet (work clothes count), Weapon or Offhand (rings, necklace allowed) |

Nothing fighter-specific is in code: a new rung is data (an `ArenaFightSO` in `_fights`, the organiser's sign-up and purse
topics, the fighter's fight / not-ready topics).

---

## Flow

1. **Sign-up:** the organiser's topic (Silas, `Mem_Silas_SignUp_<Fighter>`, unlocked by `HourWindowFact_Arena_19_23`) has a
   choice with `goldCost` (the fee, paid before the signal) and `signal` = the fight's `signUpSignal`. `ArenaMatch` hears it on
   `OnDialogueSignal` only for the **next** fight (first whose `wonFact` is false): blocks saving
   (`SaveSystem.BlockSaving(this)`), sets `WorldFact_Arena_SignedUp`, suspends the fighter's `NpcRoutine` and sends him to
   `_waitSpot` (`SetRoutineTarget`). A fighter not loaded (`PersistentID.TryGetActive`) = warning, fee lost.
2. **Challenge:** the fighter's fight topic (unlock SignedUp + `BareHandedFact_Player`) raises `challengeSignal`; the not-ready
   topic (SignedUp, hidden while bare-handed) turns the player away. Once the dialogue closes (`CursorManager.IsLocked`)
   **and both men stand in the ring** (`ArenaRules.CanStart`; a challenge made outside, or before the fighter got there,
   waits; started from his evening spot he lost sight of the player behind the lining and gave up):
   `StartBrawl(player, useFists: true, solo: true)`.
3. **Fight:** `ArenaRules.Evaluate` each frame. **Win** = the fighter unconscious → `wonFact` (the purse topic unlocks: a
   one-shot `DialogueFact` + `PlayerReward_Arena_Purse_<Fighter>`, synced to `Player.prefab`; `WorldFact_Arena_Won_Ebb` also opens
   the trainer Jean's Respect and Train topics and closes his brush-off, spec-arena-fights-5-trainer: change those three
   memories with it). **Loss** = the player knocked
   out by him (he loots the player as any non-Friendly winner; no `EndBrawl`, which would cancel the looting). **Forfeit** =
   player outside `_ringRadius`, or standing (not jumping) above `_maxHeight`, or drawn with something in the Weapon slot
   (fists drawn are the fight), or armor / helmet / offhand put on (`BareHandedRules.ReadGear`) → `EndBrawl`.
   Fighter dead or no longer fighting the player = broken off.
4. **Release** (every ending, the window closing before the fight (judged once the dialogue is closed: time runs while
   talking), a dead fighter, `OnDisable` / region unload): unblock
   saving → SignedUp false → `EndBrawl` on a forfeit, a broken-off fight or an unload → routine `Resume` → Idle. So no save ever holds SignedUp true.

## Rules

- **The ring limit is a rule, never a collider** (no invisible walls): `ArenaRules.IsOutOfRing`. StartingTown: radius 7,
  max height 0.9 (floor y −0.83; the lining's walk ledges stand at y 0.4, the floor circle is 5.5 m).
- **No one joins:** `solo: true` keeps the fighter's friends out (`TryDefendMember`) and the player's friends out
  (`FindPlayerOpponent` skips solo fights) — `Scripts/AI/RELATIONS.md`.
- A brawl the player starts before the challenge is a plain brawl, not an arena fight.
- A stomp after the knockout kills: the win stands, and the murder rule applies as anywhere (`Scripts/AI/KNOCKOUT.md`).
- Work hours: the camp-wide shift (work ends 19:00, bed 23:00) is a separate spec; story 4 gave only its own cast evening
  routines (`Scripts/AI/NPC/CLAUDE.md` → routine cast).
