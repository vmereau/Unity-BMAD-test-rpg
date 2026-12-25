# CLAUDE.md — Assets/_Game/Data/NPCs/CompanyGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Company Guard (arrival escort) — read it before writing any dialogue, memory or behaviour for this NPC.
>
> **Status: draft.** Arrival escort guards of event-001 (`spec-area-1-arrival-escort-beating`). Two nameless rank-and-file
> guards share this identity; each has its own entity asset so each keeps its own `KilledFact`.
> The camp's other nameless Company guards (posts, patrols) are in `CampGuard/`, not here: every NPC in this folder
> owns the `Barks_Arrival_*` sets.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Company Guard (nameless) |
| **Nickname / Known As** | "the gate men" |
| **Profession** | Rank-and-file Company guards posted at the arrival gate; they escort new arrivals to the stage |
| **Faction / Affiliation** | The Company (`Faction_Company`) |
| **Location** | Each side of the arrival gate, all day |
| **Age** | Twenties to forties |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 (both arrival guards) — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Lawful neutral — following orders, no more |
| **Traits** | Bored, curt, used to herding people |
| **Fears / Flaws** | The Warden noticing them doing a poor job |
| **Desires / Goals** | Get the new meat to the square and get back to standing still |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Orders only |
| **Tone** | Flat orders from bored men |
| **Vocabulary** | Imperatives; calls arrivals "new meat" |
| **Quirks** | Never explains anything; would rather shove than talk; every line is about getting you moving |
| **Taboo Topics** | None. They don't talk |

**Sample line:**
> "Keep up, new meat. You're on Company time now, and Company time doesn't wait for sore feet."

---

## Dialogue Writing Rules (NPC-specific)

- Barks only (no topics yet): move / wait / stray lines in `Barks_Arrival_*`
- Never answer questions; the Warden does the talking

---

## Asset Reference

| Asset | Path |
|-------|------|
| NPCEntity (left / right) | `NPC_CompanyGuard_ArrivalLeft.asset`, `NPC_CompanyGuard_ArrivalRight.asset` (copied from `NPC_WarehouseGuard`) |
| KilledFacts | `Data/Enemies/StartingTown/Generic/KilledFact_CompanyGuard_Arrival{Left,Right}` |
| Barks | `Barks_Arrival_Move`, `Barks_Arrival_Wait`, `Barks_Arrival_Stray` (this folder; referenced by `Data/World/ArrivalSequence_Event001`) |
| Prefab | Scene instances `CompanyGuard_ArrivalLeft` / `Right` of `NPC_base Variant.prefab` — plain body (NPCs can't wear the Company armor visual yet) |
