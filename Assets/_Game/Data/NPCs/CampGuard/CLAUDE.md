# CLAUDE.md — Assets/_Game/Data/NPCs/CampGuard

> Loaded when Claude accesses this NPC's data. Character sheet for the nameless Company guards who keep the camp's posts
> (spec-camp-worker-roster).
>
> **Status: draft.** Eleven nameless rank-and-file guards share this identity; each has his own entity asset so each keeps
> his own `KilledFact`. No dialogue topics, no memories, no Glossary entry, no met fact. Their assets keep the
> `NPC_CompanyGuard_<Post>` name but live here, **not** in `CompanyGuard/`: a bark set belongs to every NPC of its folder
> (`VoiceLineCatalog`), so in `CompanyGuard/` they would own the arrival escort's lines and fail `VoiceReportTests`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Company Guard (nameless, like the arrival escort) |
| **Profession** | Rank-and-file guards: farm watch, quarry road, the fort's side entrance, the north post (night), the fields' night patrol, the archway under the fort keep (two shifts), the garrison's gate and tower, the fort road, the Company yard |
| **Faction / Affiliation** | The Company (`Faction_Company`) |
| **Location** | Their post by day (or by night), the garrison quarter off duty, a bunk in the garrison barracks |
| **Age** | Twenties to forties |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

## Personality and speech

The arrival escort's kind (`CompanyGuard/CLAUDE.md`): bored, curt men doing the Warden's minimum. They have no lines of
their own yet; they speak only through the shared reaction barks (theft, trespass, fights).

## Asset Reference

| Asset | Post | Head (Company brand) | Skin tone | Voice (temporary) | Kit | Purse / pockets |
|-------|------|--------------------------------|-----------|-------------------|-----|-----------------|
| `NPC_CompanyGuard_FarmWatch` | Patrols the field strips 06–18 | `GuardATalking` | Olive | Philip | Grunt armour, short iron sword, kite shield | 28; health potion, bread, apple |
| `NPC_CompanyGuard_QuarryRoad` | Stands at the quarry yard 06–18 | `GuardBTalking` | Fair | Sawyer | sword + shield | 34; health potion, salt pork |
| `NPC_CompanyGuard_SideEntrance` | Stands at the fort side entrance's sentry corner 06–18 | `WarehouseGuardTalking` | Deep | Wyatt | sword | 22; health potion, bread, bone dice |
| `NPC_CompanyGuard_NorthPost` | Stands at the north guard post 20–06 (torch) | `GuardATalking` | Olive | Philip | sword + shield | 41; health potion, beer, salt pork |
| `NPC_CompanyGuard_NightPatrol` | Should patrol the fields 20–06 (torch) | `GuardBTalking` | Fair | Wyatt | sword | 30; health potion, bread, clay pipe |
| `NPC_CompanyGuard_UnderkeepDay` | Stands at the archway under the keep 06–18 | `GuardRightTalking` | Olive | Sawyer | sword + shield | 26; health potion, salt pork |
| `NPC_CompanyGuard_UnderkeepNight` | Same post 18–06 (torch) | `WarehouseGuardTalking` | Deep | Philip | sword + shield | 37; health potion, beer, salt pork |
| `NPC_CompanyGuard_Sergeant` | Garrison gate and yard 06–18 | `GuardCTalking` | Fair | Wyatt | sword + shield | 39; health potion, bread, clay pipe |
| `NPC_CompanyGuard_FortRoad` | Patrols the fort road and the yard 06–18 | `DockGuardTalking` (borrowed) | Fair | Sawyer | sword + shield | 33; health potion, salt pork |
| `NPC_CompanyGuard_Watchman` | Gate tower's deck 20–06 (torch) | `GuardDTalking` | Olive | Philip | sword | 27; health potion, beer, bread |
| `NPC_CompanyGuard_CompanyYard` | Patrols the Company yard 20–06 (torch) | `GuardLeftTalking` (borrowed) | Fair | Wyatt | sword | 24; health potion, salt pork, bone dice |

- `NightPatrol` is **Wilf** (`Data/NPCs/NightGuard/`): he strolls through the worker camp 20–21 and then sleeps in the East Court bunkhouse, until `SnoringGuard` puts him back on
  his round in the fields. The two archway guards have their own folders too, `Data/NPCs/UnderkeepDay/` and `UnderkeepNight/` (topic `Men`).
- The last four come from the camp cast table (`Data/NPCs/CLAUDE.md` → Camp cast). The two borrowed faces belong to
  the dock guard and the arrival gate's left man, whose posts are far from theirs. "Sergeant" is a post, not a name: he is shown as Company Guard.
- Scene: StartingTown `NPCs/Company/CompanyGuard_<Post>`; routines in `Scripts/AI/NPC/CLAUDE.md` → routine cast.
- Heads: the generic `GuardA` (Olive) and `GuardB` (Fair) talking heads, each on one day and one night guard so that
  no two men of one shift (garrison well / bench in the evening, Sit 06–08, the shared hot bunk) wear the same face;
  `SideEntrance` keeps the borrowed `WarehouseGuardTalking`. A swap is the `_head` / `_skinTone` only (and the rows in
  `NpcHeadAppearanceTests` / `NpcSkinToneTests`).
- Voices are temporary (`_voiceIsTemporary`): no lines are recorded for them.
