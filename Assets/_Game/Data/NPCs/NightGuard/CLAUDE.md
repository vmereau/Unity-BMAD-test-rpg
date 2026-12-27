# CLAUDE.md — Assets/_Game/Data/NPCs/NightGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Wim — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-035-wilf.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Wim |
| **Profession** | Company guard, night patrol of the fields |
| **Faction / Affiliation** | The Company |
| **Location** | His round is the fields at night, and he doesn't do it: he strolls through the worker camp 20–21, then sleeps in the East Court bunkhouse until 06. Once he is made to leave (`DialogueFact_NightGuard_Bunk_Left`) he patrols the fields 20–06 |
| **Age** | 30s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral |
| **Traits** | Lazy, loud, friendly, not cruel |
| **Fears / Flaws** | His sergeant |
| **Desires / Goals** | A warm bed and a beer |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Pretends that everything is part of the patrol |
| **Tone** | Loud and friendly, half asleep |
| **Vocabulary** | Casual |
| **Quirks** | Forgets what he was saying; pretends that everything is part of the patrol |
| **Taboo Topics** | Where he is when he should be on patrol |

**Sample line:**
> "I'm on patrol. I'm patrolling this bed. What do you want?"

---

## Background

The nameless night patrol until `SnoringGuard` gave him a name. Nobody tells him his name in the camp: the player reads it as the talk starts.

---

## Dialogue Writing Rules (NPC-specific)

- Never a threat first: he bargains
- Threatened with the Warden or his sergeant, he is up at once. Only somebody they would believe can use it: the Warden line is for members of the Company (`Mem_NightGuard_GateRunner`)
- Tellier's barn stands on his round and is robbed while he sleeps: anyone on Tellier's quest can hold that over him (`Mem_NightGuard_GateBarnThief`).
  He knew nothing of it and is not paid by Vogel
- Speaks to the player directly and names what the player did: no hints

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_CompanyGuard_NightPatrol.asset` |
| Scene | StartingTown `NPCs/Company/CompanyGuard_NightPatrol`; bed rules: `Scripts/AI/NPC/CLAUDE.md` |
| Topics | `Bunk` (the only one: beer, ten coins, a brawl, the barn robberies, or the Warden for a member of the Company); unvoiced |
| Head, voice | `GuardBTalking`, tone Fair; `Voice_Male1_Wyatt`, lent. `SleepSound` plays his snore (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_NightGuard` |
