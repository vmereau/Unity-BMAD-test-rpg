# CLAUDE.md — Assets/_Game/Data/NPCs/CampWorker

> Loaded when Claude accesses this NPC's data. Character sheet for the nameless camp workers who watch the arena fights
> (spec-arena-fights-7-crowd).
>
> **Status: draft.** Three nameless workers share this identity; each has his own entity asset so each keeps his own
> `KilledFact`. No dialogue topics, no memories, no Glossary entry, no met fact (user 2026-12-18: "nameless workers").

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Worker (nameless; every generic Company worker shares it, playtest 2026-12-18 note 7) |
| **Profession** | Camp workers: one at the quarry, one at the timber camp, one on the field strips (asset keys `Quarry` / `Timber` / `Field`) |
| **Faction / Affiliation** | Neutral (no faction of their own) |
| **Location** | Work site 06–19, round the fight pit's crowd fire 19–23, asleep 23–06 |
| **Age** | Twenties to forties |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

## Personality and speech

Tired men who spend their evenings at the pit because it is the only show in camp. Loud, simple words; bet coppers they
don't have. They speak only through the crowd's lines (`Data/Arena/Barks/Barks_Crowd_<Event>`), never to the player.

## Asset Reference

| What | Value |
|------|-------|
| Scene | StartingTown `NPCs/Workers/CampWorker_Quarry` / `_Timber` / `_Field` (routines: `Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Sparring | `Quarry` and `Field` take turns in the ring with Nando and Gregor, 19–23 (`Scripts/World/Arena/CLAUDE.md` → Sparring). So `_detectionRange` 8, the only two of these workers who fight back when attacked; the others are passive (0) |
| Crowd | Spectators 5–7 of `Data/Arena/ArenaCrowd_Area1` (`Scripts/World/Arena/CLAUDE.md` → Crowd) |
| Head | Borrowed, kept apart from the faces round the pit: Quarry `CookTalking` (Weathered), Timber `TobTalking` (Fair), Field `TamTalking` (Deep) |
| Voice | Temporary pool voices: Quarry `Voice_Male3_Philip`, Timber `Voice_Male1_Wyatt`, Field `Voice_Male2_Sawyer`; lines unrecorded |

## The work gangs (spec-camp-worker-roster)

Fifteen more nameless workers fill the camp (same identity, name "Worker", Neutral, Untrained 2, Company work clothes,
`_voiceIsTemporary`). Homes, routines and seats: `Scripts/AI/NPC/CLAUDE.md` → routine cast and `Scenes/STARTING_TOWN.md`
→ Camp roster. Twelve wear the generic `WorkerA..D` talking heads (three each, with one tone per head: A Fair, B and D Weathered, C
Olive), cast so that no two men of one work site, evening group (Sit / Talk) or home share a face; `Field5`, `Quarry5` and
`Timber5` keep a borrowed head (never a named arena fighter's) to fill the gaps. A swap is the `_head` / `_skinTone` only, plus
the rows in `NpcHeadAppearanceTests` / `NpcSkinToneTests`.

| Asset | Trade, work spot | Home (bed) | Head | Tone | Voice | Purse / pockets |
|-------|------------------|------------|------|------|-------|-----------------|
| `Field1` | Field hand, wheat | Work-gang tent 0 | `WorkerATalking` | Fair | Wyatt | 5; apple |
| `Field2` | Field hand, wheat | Work-gang tent 1 | `WorkerBTalking` | Weathered | Sawyer | 3; onion |
| `Field3` | Field hand, barley | Work-gang tent 2 | `WorkerCTalking` | Olive | Philip | 8; bread |
| `Field4` | Field hand, oats | Work-gang tent 3 | `WorkerDTalking` | Weathered | Wyatt | 2 |
| `Field5` | Field hand, hay | Work-gang tent 4 | `StorekeeperTalking` | Weathered | Sawyer | 6; apple |
| `Quarry1` | Quarryman, quarry floor | Shelves `Hovel_2` | `WorkerBTalking` | Weathered | Philip | 9; bread |
| `Quarry2` | Quarryman, quarry floor | Shelves `Hovel_3` | `WorkerCTalking` | Olive | Wyatt | 4; bone dice |
| `Quarry3` | Quarryman, quarry floor | Board hut `02 (4)` | `WorkerATalking` | Fair | Sawyer | 12; bread, clay pipe |
| `Quarry4` | Mason, Stoneworks rough blocks | Stoneworks `Hut_0` | `WorkerDTalking` | Weathered | Philip | 15; salt pork, clay pipe |
| `Quarry5` | Mason, Stoneworks stacks | Stoneworks `Hut_1` | `TobTalking` | Weathered | Wyatt | 11; bread |
| `Timber1` | Woodcutter, wood camp | Board hut `02 (11)` | `WorkerCTalking` | Olive | Sawyer | 7; whittled figure |
| `Timber2` | Woodcutter, wood camp | Board hut `02 (12)` | `WorkerDTalking` | Weathered | Philip | 5; bread |
| `Timber3` | Woodcutter, wood camp | Warren bank row | `WorkerBTalking` | Weathered | Wyatt | 3; apple |
| `Timber4` | Sawyer, timber yard | Warren bank row | `WorkerATalking` | Fair | Sawyer | 6; worker's sandwich |
| `Timber5` | Sawyer, timber yard | Warren stilt hut | `BlacksmithTalking` | Olive | Philip | 2 |

Six more from the camp cast table (`Data/NPCs/CLAUDE.md` → Camp cast), on three heads of their own, two men each,
never in one site, group, table or home:

| Asset | Trade, work spot | Home (bed) | Head | Tone | Voice | Purse / pockets |
|-------|------------------|------------|------|------|-------|-----------------|
| `Quarry6` | Quarryman, quarry floor | Stoneworks `Hut_2` | `WorkerETalking` | Deep | Wyatt | 7; bread |
| `Quarry7` | Mason, Stoneworks stacks | Stoneworks `Hut_3` | `WorkerFTalking` | Fair | Sawyer | 10; salt pork, clay pipe |
| `Field6` | Field hand, kitchen garden | Shelves `Hovel_4` | `WorkerGTalking` | Weathered | Philip | 4; two onions |
| `Timber6` | Woodcutter for the canteen | Warren sleeping shed | `WorkerFTalking` | Fair | Philip | 5; apple |
| `Timber7` | The carpenter (carpenters' shop) | Warren stilt hut | `WorkerGTalking` | Weathered | Wyatt | 13; whittled figure, bread |
| `Dock1` | Porter, quay and fishery yard | Shelves `Hovel_1` | `WorkerETalking` | Deep | Sawyer | 8; beer, bone dice |

`Timber7` is **Marten**, the carpenter the doctor's lines speak of. He has a name, a sheet and dialogues: his asset lives in `Data/NPCs/Carpenter/`.

`Timber4` is **Remi** (`Data/NPCs/Emmet/`), `Timber5` is **Sylvain** (`Data/NPCs/Piers/`) and `Dock1` is **Jordi** (`Data/NPCs/Colm/`): sheet, name and
dialogues of their own, the same object in the scene.

The three crowd workers now work at their spots (Mine / Chop / Harvest) instead of standing; their pit evening is unchanged.
