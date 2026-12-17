# Brownfield: existing systems this spec builds on

Paths are under `Assets/_Game/`. Read each owning folder `CLAUDE.md` before changing it.

| System | Today | What this spec needs from it |
|---|---|---|
| Unarmed combo (`Scripts/Combat/PLAYER_COMBO.md`) | Three hits, per-step data in `CombatConfigSO.unarmedAttacks`, clip-driven travel. The controller has `Attack_1..3` | A fourth step and state. The uppercut stops being the finisher once the fourth hit is learned. Every step of the chain must stay clip-driven |
| Stance (`Scripts/AI/COMBAT.md`, `Scripts/Player/PLAYER_STATES.md`) | Below a threshold: stagger, guard down. At zero: knockdown, only from a hit with `canKnockDown`. Fists and blocked hits never knock down | The kick: full stance damage through a raised guard, able to knock down |
| Stamina | Player only. NPCs have none | The kick costs the player stamina, and takes stamina from a player it hits |
| Attack speed | No setting. Hit events, combo window and travel live in the clip | Only if quicker attacks ship. `HitStopBody` sets and restores `animator.speed`, so use a state speed parameter instead |
| Skills and teaching (`Data/Skills/`, `Data/NPCs/TEACHING.md`) | `SkillSO` with tiers by prerequisite, `SkillCatalog`, `SkillFact`, teach dialogues | Kick, Fistfighting tiers, a trainer gated on the first win |
| NPC fighting styles (`CombatStyleSO`, `EntityCombatTactics`, `EntityGuard`) | Block and perfect-block chance, circling, back-off, as data | One style per fighter. New: NPC kick, four-hit combo, reaction to a blocking, retreating or healing player |
| NPC potions (`EntityPotionDrinker`) | Drinks under a health threshold, with limits, opt-in by data | Used as it is |
| Brawl (`EntityBrain.StartBrawl(target, useFists, solo)`) | Fists on request. `solo` keeps others from joining | Starts the arena fight. `solo` only closes mutual defense (the fighter's side): the player's friends, who join through `TryAssistPlayer`, must be kept out too |
| Knockout and looting (`Scripts/AI/KNOCKOUT.md`) | A non-hostile humanoid knocks out instead of killing. The winner takes gold from the player, the player may loot a downed NPC. XP once per NPC | Used as it is. A hostile faction would make the fight lethal: the arena must prevent that. If the man was knocked out before outside the arena, only the quest XP is paid |
| Execute stomp (`Scripts/Combat/EXECUTE.md`) | Kills a downed NPC, counts as murder if witnessed. Per-NPC opt-out | Killing a fighter mid-fight is a witnessed murder. Today: Shunned plus a fine. Later: the witnessed-murder fight (separate spec, `docs/IDEAS.md`) |
| Saving (`Scripts/Core/Save/CLAUDE.md`) | `SaveSystem.BlockSaving(owner)` / `UnblockSaving(owner)` | Blocked during a fight, and released on every ending |
| Dialogue gold cost (`Scripts/World/DIALOGUE_SYSTEM.md`) | A choice can take the player's gold | The fee. New: a condition on worn armor and equipped weapons |
| Routines (`Scripts/AI/NPC/CLAUDE.md`) | `NpcRoutine.Suspend()` / `Resume()` for scripted scenes. Many NPCs go to bed at 21:00 | Fighter walk-in and spectators. Every `Suspend` needs its `Resume`, also on forfeit, load and disable. Spectators need an evening free |
| Facts and quests (`Data/Facts/`, `Data/Quests/`) | `HourWindowFact`, stored facts, kill facts (`RegisterDeath`), quest parts | The 19:00–23:00 window, ladder progress, one quest per fight, skipping a dead man |
| Factions (`Scripts/Factions/CLAUDE.md`) | Standings, Shunned and fines, authored standing acts | The organiser refuses a player the gang shuns |
| Speech bubbles and barks (`Data/NPCs/Barks/`) | Bark sets for set situations | Bark sets for fight events |
| The pit (`Prefabs/World/FightPit/CLAUDE.md`) | Centre (52.5, 24), floor y −0.83, 5.5 m clear radius. The only entrance is the gateway at (52.5, 33), 2.4 m clear. The player can climb the 1.2 m lining | Ring limit, waiting spot, organiser's spot, stand spots. Climbing out counts as leaving |
| Pit lights (`ClockNightLight`) | Fade in from 21:00 to 22:00. The floor has no light of its own | Check that a fight can be read at dusk |

Animations from Mixamo: the kick is "Male Thrust Kick With The Rear Foot", the fourth hit "Cross Punch" (right hand, after the left uppercut). Clip workflow: `Art/Characters/Humanoids/Animations/Combat/CLAUDE.md`.
