# CLAUDE.md — Assets/_Game/Data/NPCs/WarehouseGuard

> Loaded when Claude accesses this NPC's data. Character sheet for Warehouse Guard — read it before writing any dialogue, memory or behaviour for this NPC.
>
> **Status: draft.** Test owner of `RestrictedAreas/RA_Warehouse`
> (`spec-restricted-areas-trespass`). Identity fields marked TBD are still open.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Warehouse Guard (personal name TBD) |
| **Nickname / Known As** | "the warehouse man" |
| **Profession** | Company guard posted on the dock warehouse (Storage Hut) |
| **Faction / Affiliation** | The Company (`Faction_Company`) |
| **Location** | Dock warehouse, built into the north palisade above the docks (npc-012) |
| **Age** | <!-- TBD --> |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | <!-- TBD --> |
| **Traits** | Dutiful, territorial, bored |
| **Fears / Flaws** | <!-- TBD — e.g. a shortfall in the tally being blamed on him --> |
| **Desires / Goals** | <!-- TBD --> |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Tone** | Curt, warning first |
| **Vocabulary** | Plain orders; "off-limits" |
| **Quirks** | Warns once, politely enough, then stops being polite; counts the crates under his breath on patrol |
| **Taboo Topics** | What is stored in the warehouse |

**Sample line:**
> "This area is off-limits. I'm telling you nicely, once, because next time I won't be telling you anything."

---

## Background

<!-- TBD — 2–4 sentences: origin, key event, current situation. -->

## Behaviour

- Patrols `NpcPatrolRoutes/WarehouseGuard`: camp ramp → camp door → west end → river landing → east end (4 s waits).
  The stops outside each door leave the interior unwatched — the intended sneak window.
- Entity owner of `RA_Warehouse` with Basile (`NPC_WarehouseManager`), restricted 21–06 only (the warehouse is open by day). Warning / chase / scold lines come from
  `WitnessProfile_Humanoid` (`Barks_TrespassAlert`, `Barks_TrespassScold`). Being `Faction_Company`, he also owns
  `RA_Docks` at night.

## Dialogue Writing Rules (NPC-specific)

- One polite warning, then orders; never explains what is inside

---

## Asset Reference

| Asset | Path |
|-------|------|
| KilledFact | `Assets/_Game/Data/Enemies/StartingTown/Generic/KilledFact_WarehouseGuard.asset` |
| Dialogues | none yet |
| Memories | none yet |
| Scene instance | `StartingTown.unity` → `WarehouseGuard` (`NPC_base Variant`) |
