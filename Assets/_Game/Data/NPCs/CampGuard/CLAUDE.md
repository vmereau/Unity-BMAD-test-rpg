# CLAUDE.md — Assets/_Game/Data/NPCs/CampGuard

> Loaded when Claude accesses this NPC's data. Character sheet for the nameless Company guards who keep the camp's posts
> (spec-camp-worker-roster).
>
> **Status: draft.** Five nameless rank-and-file guards share this identity; each has his own entity asset so each keeps
> his own `KilledFact`. No dialogue topics, no memories, no Glossary entry, no met fact. Their assets keep the
> `NPC_CompanyGuard_<Post>` name but live here, **not** in `CompanyGuard/`: a bark set belongs to every NPC of its folder
> (`VoiceLineCatalog`), so in `CompanyGuard/` they would own the arrival escort's lines and fail `VoiceReportTests`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Company Guard (nameless, like the arrival escort) |
| **Profession** | Rank-and-file guards: farm watch, quarry road, the fort's side entrance, the north post (night), the worker camp's night patrol |
| **Faction / Affiliation** | The Company (`Faction_Company`) |
| **Location** | Their post by day (or by night), the garrison quarter off duty, a bunk in the garrison barracks |
| **Age** | Twenties to forties |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

## Personality and speech

The arrival escort's kind (`CompanyGuard/CLAUDE.md`): bored, curt men doing the Warden's minimum. They have no lines of
their own yet; they speak only through the shared reaction barks (theft, trespass, fights).

## Asset Reference

| Asset | Post | Head (borrowed, Company brand) | Skin tone | Voice (temporary) | Kit | Purse / pockets |
|-------|------|--------------------------------|-----------|-------------------|-----|-----------------|
| `NPC_CompanyGuard_FarmWatch` | Patrols the field strips 06–18 | `GuardLeftTalking` | Weathered | Philip | Grunt armour, short iron sword, kite shield | 28; health potion, bread, apple |
| `NPC_CompanyGuard_QuarryRoad` | Stands at the quarry yard 06–18 | `DockGuardTalking` | Olive | Sawyer | sword + shield | 34; health potion, salt pork |
| `NPC_CompanyGuard_SideEntrance` | Stands at the fort side entrance's sentry corner 06–18 | `WarehouseGuardTalking` | Deep | Wyatt | sword | 22; health potion, bread, bone dice |
| `NPC_CompanyGuard_NorthPost` | Stands at the north guard post 20–06 (torch) | `HarlTalking` | Fair | Philip | sword + shield | 41; health potion, beer, salt pork |
| `NPC_CompanyGuard_NightPatrol` | Patrols the worker camp 20–06 (torch) | `GuardRightTalking` | Olive | Wyatt | sword | 30; health potion, bread, clay pipe |

- Scene: StartingTown `NPCs/Company/CompanyGuard_<Post>`; routines in `Scripts/AI/NPC/CLAUDE.md` → routine cast.
- Heads are borrowed from the named Company guards until the generic `GuardA` / `GuardB` heads are baked; the swap is
  the `_appearance` head only (and the pair in `NpcHeadAppearanceTests`).
- Voices are temporary (`_voiceIsTemporary`): no lines are recorded for them.
