# CLAUDE.md — Assets/_Game/Data/NPCs/DockGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Dock Guard — read it before writing any dialogue, memory or behaviour for this NPC.
>
> Night watch of `RestrictedAreas/RA_Docks` (`spec-restricted-areas-trespass`), and "the dock man" of the smuggling
> chain (`docs/World/Quests/SmugglersTunnel.md`).

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Dietmar Haas (`entityName`) |
| **Nickname / Known As** | The dock guard; "the dock man" in Rocco's dock tally |
| **Profession** | Company guard of the dock compound |
| **Faction / Affiliation** | The Company (`Faction_Company`) |
| **Location** | Dock guard post by the compound gate (day); the docks (night) (npc-013) |
| **Age** | Early 40s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Corrupt by habit: keeps every rule he isn't paid to break |
| **Traits** | Watchful, rule-bound, tired |
| **Fears / Flaws** | Losing a month's pay; Rocco's men; thinks a count signed is a count true |
| **Desires / Goals** | The extra coin a guard's wage never gives, and a quiet watch |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Ends on the rule |
| **Tone** | Short, official, tired of saying it |
| **Vocabulary** | Plain, regulations and hours |
| **Quirks** | Quotes the closing time; says every rule as if he has said it a thousand times, because he has |
| **Taboo Topics** | What comes in by boat at night |

**Sample line:**
> "Docks are closed after dark, same as every night, and I'm not opening them for you. So, out."

---

## Background

Dietmar has stood the Company's night watch on the docks for years, long enough to know that a crate counted and signed
is never opened again. Rocco's people pay him to count the barge cargo out twelve and chalk it ten, and the goods packed
in among the Company's crates leave the camp under his signature. He keeps a copy of the tunnel key in the chest by his
bed and goes down to the gang's basement at two each night to settle the count with Ketch.

## Behaviour

- `NpcRoutine`: 06–21 stands at `NpcRoutineSpots/DockGuard_GuardPost` (in front of the dock guard post, facing the
  compound gate); 21–06 home = patrol `NpcPatrolRoutes/DockGuard` (shore end → west tip → east tip → warehouse ramp
  foot, 4 s waits).
- Owns `RA_Docks` (restricted 21–06) through `Faction_Company`, like every Company NPC.

## Dialogue Writing Rules (NPC-specific)

- Every line ends on the rule: closed, out, off-limits

---

## Asset Reference

| Asset | Path |
|-------|------|
| KilledFact | `Assets/_Game/Data/Enemies/StartingTown/Generic/KilledFact_DockGuard.asset` |
| Dialogues | `Dialogues/Smuggling/` ("About the night barges.", SmugglersTunnel: evidence choices set `DialogueFact_DockGuard_Smuggling_Named`) |
| Memories | `Mem_DockGuard_Smuggling` (unlock `QuestFact_SmugglersTunnel_Started`); gate memories `_GateTally`, `_GateKey`, `_GateMeeting` |
| After the report | `Dialogues/SmugglingAfter/` ("About Brossard.", repeatable): `Mem_DockGuard_SmugglingAfter`, unlocked by `DialogueFact_Warden_Smuggling_ReportedAll` (the player gave Brossard his name, he lost a month's pay) |
| Scene instance | `StartingTown.unity` → `DockGuard` (`NPC_base Variant` + `NpcRoutine`) |
