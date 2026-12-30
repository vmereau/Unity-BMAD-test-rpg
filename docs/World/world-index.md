# World Index — Echoes of the Fallen

> Last updated: 2026-12-23
> Source of truth for all world entities. Read this first before any design or implementation task.
> Full docs at `docs/World/`. Quest specs at `docs/World/Quests/`. Unity assets at `Assets/_Game/Data/`.

---

## Areas

| ID | Name | Region | Status | Key NPCs | Key Quests |
|----|------|--------|--------|----------|------------|
| area-001 | Company Encampment | Frontier | draft | npc-001..030 | quest-001, quest-002, WardensErrand, TitheBarnShortfall, WolvesAtTheFarm, SnareLine, ShoreRats |

---

## NPCs

| ID | Name | Location | Role | Faction | Status |
|----|------|----------|------|---------|--------|
| npc-001 | Tent Mate (Old Hobb) | area-001 | Logistics informant (existing narrative NPC) | none | graybox |
| npc-002 | Beaten Worker (Fabien) | area-001 | Social informant | none | graybox |
| npc-003 | Rocco (Stash Owner) | area-001 gang house | Worker with leverage | company-adjacent | implemented |
| npc-004 | Independent Hunter | wilderness / area-001 edge | Independent path contact | faction-003 | stub |
| npc-005 | Worker Leader = Old Hobb (npc-001) | area-001 | Hidden leader of the rebel cell | faction-002 | implemented up to the reveal (`Areas/area-001/free-worker-path.md`) |
| npc-006 | The Warden (Brossard) | area-001 | Camp authority, below the Director (the main antagonist, no id yet: `Story/story-spine.md`) | faction-001 | graybox |
| npc-007 | Racket Guard (Zoller) | area-001 exits (quarry gate 06–14, wilderness gate 14–21) | Antagonist / extortionist — one-time exit toll per gate | faction-001 | implemented |
| npc-008 | The False Friend | area-001 | Antagonist / betrayer | none | stub |
| npc-009 | Quarry Worker (Stefan) | area-002 (quarry) | Quest giver — sealed passage | none | placed (StartingTown quarry floor) |
| npc-010 | Lead Hunter (Esteban Ibarra) | area-004 (hunting camp) | Work site manager; independent-minded; gives SnareLine and ShoreRats | faction-001 (loose) | implemented |
| npc-011 | Camp Cook (Aldo Serra) | area-001 — Canteen | Service NPC / information broker | none (covert) | draft |
| npc-012 | Warehouse Guard | area-001 — dock warehouse | Guard / restricted-area owner | faction-001 | draft |
| npc-013 | Dock Guard | area-001 — dock guard post / docks | Guard / restricted-area owner (night) | faction-001 | draft |
| npc-014 | Overseer Krantz | area-002 (quarry floor) | Quarry manager | faction-001 | graybox |
| npc-015 | Ulrich Holtz | area-003 (wood camp) | Wood camp gang boss | none | graybox |
| npc-016 | Reeve Tellier | Company farm (manager's house) | Farm manager | faction-001 | graybox |
| npc-017 | Otto Vogel (Barn Guard) | area-001 fields gate / barracks / tithe barn (00–03) | Grain thief, TitheBarnShortfall; mafia-route hook | faction-001 (covert gang supplier) | placed (StartingTown) |
| npc-018 | Pim (Field Hand) | Company farm strips / tent camp | Lead + scapegoat, TitheBarnShortfall | none | placed (StartingTown) |
| npc-019 | Gerrit (Barn Worker) | Company farm threshing floor / tent camp | Lead, TitheBarnShortfall | none | placed (StartingTown) |
| npc-020 | Tonio (Kitchen Hand) | area-001 — Canteen cookhouse | Cooking tutor, cooking quest chain | none | draft |
| npc-021 | Emil Maurer (Gate Guard) | area-001 — wilderness gate (21–06) / garrison barracks | Accomplice "the gate", SmugglersTunnel | faction-001 (covert gang payroll) | draft |
| npc-022 | Ketch (Gang Doorman) | area-001 — gang house deck (06–21) / basement (02–03) | Accomplice "the door", SmugglersTunnel | none (Rocco's gang) | draft |
| npc-023 | Basile Perrin (Warehouse Manager) | area-001 — dock warehouse tally room (06–21) / ramp top (10–11, 16–17) | Quest giver, Company trust quests (ManagersBottle, WarehouseInventory); cellar key | faction-001 | draft |
| npc-024 | Nando | area-001 — warehouse quay (06–19) / fight pit fighters' corner (19–23) | Arena fighter, rung 1 (spec-arena-fights) | none | draft |
| npc-025 | Florian | area-001 — fight pit betting table (06–19) / gateway (19–23) | Arena organiser: sign-up, fees, purses | gang | draft |
| npc-026 | Jean | area-001 — fight pit fighters' bench (06–23) / by the crowd's fire (23–06) | The Arena Fighter: rung 3, trainer for the kick, fistfighting and Strength (spec-arena-fights) | none | draft |
| npc-027 | Gregor | area-001 — work spot by day / the pit's fighters' corner (19–23) | Arena rung 2, the heavy quarryman (spec-arena-fights) | Company worker | draft |
| npc-028 | Cesare | area-001 — by the gang house by day / by the pit (19–23) | The pit's champion, last rung (spec-arena-fights) | the gang | draft |
| npc-029 | Gaspard Bonnet (Innkeeper) | area-001 — The Short Measure | Service NPC, generic for now | none | draft (provisional) |
| npc-030 | Lambert Sorel (Doctor) | area-001 — sick house, timber yard | Service NPC, the camp's new doctor, generic for now | faction-001 | draft (provisional) |
| npc-031 | Walter | area-001 — Wretches' Corner | Injured quarryman of the free worker path | none | implemented |
| npc-032 | Marten (Carpenter) | area-001 — timber yard | Carpenter, gives `PairOfCrutches` | none | implemented |
| npc-033 | Jordi | area-001 — the quay | Porter, gives `OneThatFloatedOff` | none | implemented |
| npc-034 | Ansel | area-001 — East Court | Woodcutter, gives `SnoringGuard` | none | implemented |
| npc-035 | Wim | area-001 — worker camp by night, East Court bunkhouse | Night guard of `SnoringGuard` | faction-001 | implemented |
| npc-036 | Sylvain | area-001 — timber yard | Sawyer, gives `OtherEndOfTheSaw` | none | implemented |
| npc-037 | Remi | area-001 — timber yard | Sawyer with the broken hand (`OtherEndOfTheSaw`) | none | implemented |
| npc-038 | Pascal | area-001 — Wretches' Corner | Walter's neighbour, second name on the fort's list | none | implemented |

---

## Quests

| ID | Name | Giver | Area | Faction Path | Status |
|----|------|-------|------|-------------|--------|
| quest-001 | The Hidden Stash | npc-002 (informant) | area-001 | neutral | implemented |
| EverythingRoccoOwns | Everything Rocco Owns (`EverythingRoccoOwns`) | npc-002 | area-001 (gang house) | neutral / gang | ready |
| quest-002 | The Sealed Passage (`SealedPassage`) | npc-009 | area-002 | worker / independent | implemented (door route, Krantz's key, goat track) |
| TitheBarnShortfall | Counted Twice (`TitheBarnShortfall`) | npc-016 | area-001 (farm) | Company / mafia hook | implemented |
| WolvesAtTheFarm | One Calf Short (`WolvesAtTheFarm`) | npc-016 | area-001 (farm / wolf meadow) | Company | implemented |
| SnareLine | The Snare Line (`SnareLine`) | npc-010 | area-004 (hunting camp, Old Beeches) | Company | implemented |
| ShoreRats | Rats on the Shore (`ShoreRats`) | npc-010 | area-001 (north lake shore) | Company | implemented |
| PairOfCrutches | A Pair of Crutches (`PairOfCrutches`) | npc-032 (Marten) | area-001 (timber yard, Wretches' Corner) | worker | implemented |
| SnoringGuard | The Snoring Guard (`SnoringGuard`) | npc-034 (Ansel) | area-001 (East Court bunkhouse) | worker | implemented |
| OtherEndOfTheSaw | The Other End of the Saw (`OtherEndOfTheSaw`) | npc-036 (Sylvain) | area-001 (timber yard) | worker | implemented |
| LeftInTheMeadow | Left in the Meadow (`LeftInTheMeadow`) | npc-018 (Pim) | area-001 (farm, wolf meadow) | worker | implemented |
| OneThatFloatedOff | The One That Floated Off (`OneThatFloatedOff`) | npc-033 (Jordi) | area-001 (quay, river) | worker | implemented |
| TheSweepings | The Sweepings (`TheSweepings`) | npc-019 (Gerrit) | area-001 (farm, Wretches' Corner) | worker | implemented |
| WhatHarlTook | What Zoller Took (`WhatHarlTook`) | npc-001 | area-001 (Wretches' Corner) | worker | implemented |
| BetterWorkBetterFood | Lighter Work (`BetterWorkBetterFood`) | npc-001 | area-001 (camp, garrison, under the keep) | worker | implemented |
| ShutTheDoor | Shut the Door (`ShutTheDoor`) | npc-001 / npc-005 | area-001 (Hobb's hut) | worker | implemented |
| ThreeNotches | Three Notches (`ThreeNotches`) | npc-001 / npc-005 | area-001 (firs, the Free Workers' camp) | worker | ready (its area stands as massing) |
| WardensErrand | The Warden's Errand | npc-006 (Brossard) | area-001 + work sites | neutral | implemented |

---

## Events

| ID | Name | Area | Trigger | Status |
|----|------|------|---------|--------|
| event-001 | Arrival Beating | area-001 | Scripted — player escort on arrival | implemented: part 1 (`spec-area-1-arrival-escort-beating`: gate → stage escort, beating), part 2 (`spec-area-1-arrival-hut-briefing`: escort to the hut, Hobb's briefing); stripped beat redesigned as player origins (`docs/World/player-origins.md`, design) |
| event-002 | Workers' Revolt | area-001 | Player-triggered — worker path ending | stub |
| event-003 | Company Crackdown | area-001 | Player-triggered — company path ending | stub |

---

## Factions

| ID | Name | Alignment | Status |
|----|------|-----------|--------|
| faction-001 | The Company | Antagonist | stub |
| faction-002 | The Free Workers (rebels; in the camp, the workers' ring) | Allied / player-joinable | in game: `Faction_Rebels`, shown at the reveal; nobody can join yet |
| faction-003 | Independents | Neutral / player-joinable | stub |
| no id yet | The explorers of the fort (*Expeditional Corps*) | Neutral / may be player-joinable | to design (`Story/story-spine.md`) |

---

## Work Sites (Sub-Areas of Area 001)

| ID | Name | Type | Manager | Status |
|----|------|------|---------|--------|
| area-002 | Stone Quarry | Work site | npc-014 (Overseer Krantz) | stub |
| area-003 | Wood Camp | Work site | npc-015 (Ulrich Holtz) | stub |
| area-004 | Hunting Grounds | Work site | npc-010 (Lead Hunter) | stub |
