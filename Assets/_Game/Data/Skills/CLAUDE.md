# CLAUDE.md — Assets/_Game/Data/Skills

> Loaded when Claude accesses skill data. Read before creating or modifying `SkillSO` or `SkillFact` assets.

---

## SkillSO

**Type:** `Game.Progression.SkillSO`  
**Asset menu:** `Game/Skills/Skill` — filename prefix `Skill_`  
**Script:** `Assets/_Game/ScriptableObjects/Skills/SkillSO.cs`

| Field | Serialized name | Purpose |
|-------|----------------|---------|
| `skillId` | `_skillId` | Unique string key used by `PlayerSkills.HasSkill()` / `LearnSkill()` |
| `displayName` | `_displayName` | Human-readable name — shown in UI and used for choice button labels |
| `description` | `_description` | Flavour text (optional) |
| `effectDescription` | `_effectDescription` | Player-facing effect text shown in the Skills tab (authored — keep numbers in sync with the real config values the skill reads) |
| `lpCost` | `_lpCost` | Learning Points consumed on learn — read by `PlayerSkills.LearnSkill()` and displayed by the teach UI |
| `statsRequirements` | `_statsRequirements` | `List<StatRequirement>` — checked before allowing the skill to be learned |
| `skillRequirements` | `_skillRequirements` | `List<SkillSO>` — prerequisite skills; all must be learned first |
| `line` | `_line` | Display only: the Skills-tab group heading ("Thievery", "Crafting"). Groups follow the catalog's first-seen order; blank → "Other" with a warning. Lockpicking ×2 and Pickpocketing ×2 = Thievery, Smithing = Crafting |

**Folder convention:** group skills by category in subfolders, e.g. `Skills/Lockpicking/`, `Skills/Combat/`.

**Pickpocketing** (`Pickpocketing/`, spec-pickpocket-core): `Skill_Beginner_Pickpocket` (`beginner_pickpocket`, 10 LP,
DEX 15) and `Skill_Expert_Pickpocket` (`expert_pickpocket`, 15 LP, DEX 30, requires Beginner). The ids are read through
`PickpocketConfigSO.beginnerSkillId` / `expertSkillId` — rename both together. Taught by Aldo (`Data/NPCs/Cook/Teachings/Teach/`, 50 / 120 g), gated by
`Data/Player/SkillFact_BeginnerPickpocket_Learned` / `_ExpertPickpocket_Learned` (spec-pickpocket-teaching-and-marks).

**Kick** (`Combat/Skill_Kick`, spec-arena-fights-1-kick): `kick`, 10 LP, line "Combat". The id is read through
`CombatConfigSO.kickSkillId`; its effect text quotes `kickStaminaCost` (35) and `kickCooldown` (3 s) — keep them in step. Taught by Jean, the Arena Fighter, for 50 g once the first arena fight is won (`Data/NPCs/Jean/Teachings/Train/`, spec-arena-fights-5-trainer); the Sandbox Trainer teaches it for tests.

**Fistfighting** (`Combat/Skill_Fistfighting_Beginner` / `_Expert`, spec-arena-fights-2-fistfighting): `fistfighting_beginner`
10 LP, STR 15; `fistfighting_expert` 20 LP, STR 30, requires Beginner; line "Combat". Ids read through
`CombatConfigSO.fistBeginnerSkillId` / `fistExpertSkillId`; the effect texts quote the stamina costs (16 / 13), the damage
(about +50 % / +75 % on untrained fists: 1.15 and 1.3 over 0.75) and Expert's cross punch: keep them in step with the config. Taught by Jean (50 / 120 g, same gate as the Kick); the Sandbox Trainer teaches both.

---

## SkillCatalogSO

**Type:** `Game.Progression.SkillCatalogSO` — **Asset menu:** `Game/Skills/Skill Catalog`  
**Asset:** `Assets/_Game/Data/Skills/SkillCatalog.asset`

Ordered `_skills` list = display order of the Skills tab (`Scripts/UI/Skills/`). **Every new skill must be added to
`SkillCatalog.asset` or it won't appear in the Skills tab.** Null entries are skipped.

---

## SkillFact

**Type:** `Game.Core.SkillFact`  
**Asset menu:** `Game/Facts/Skill Fact` — filename prefix `SkillFact_`  
**Script:** `Assets/_Game/ScriptableObjects/Facts/SkillFact.cs`  
**Asset location:** `Assets/_Game/Data/Player/` (alongside other player-scoped facts)

`SkillFact` is a **computed `Fact`** — it evaluates `PlayerSkills.HasSkill(skill.skillId)` at runtime via `WorldStateManager.PlayerHasSkill()`. It is never stored in `WorldStateManager._worldFacts`; it reads live from `PlayerSkills`.

Use `SkillFact` in `NPCMemoryEntrySO.unlockConditions` / `invalidationConditions` to gate NPC dialogue choices by skill learned state:

| Goal | Where to set the SkillFact |
|------|--------------------------|
| Show option only after skill X is learned | `unlockConditions` of a gate memory |
| Hide option once skill X is learned | `invalidationConditions` of a gate memory |

A **gate memory** is an `NPCMemoryEntrySO` with no `effects.startdialog`, used solely as a `TeachChoiceOption.requiredMemory` reference. It must be in the owning NPC's `NPCEntity.memories` (save it under that NPC's `Memories/` folder — sync rule: `Data/NPCs/CLAUDE.md`) — see `Assets/_Game/Data/NPCs/TEACHING.md` for the full authoring pattern.

---

## Runtime: PlayerSkills

**Script:** `Assets/_Game/Scripts/Player/Progression/PlayerSkills.cs`

Key methods:
- `HasSkill(string skillId)` → `bool`
- `CanLearnSkill(SkillSO skill)` → checks stat requirements, skill prerequisites, and whether already learned
- `LearnSkill(SkillSO skill)` → spends LP, adds to learned set, raises `_onSkillLearned` event

`DialogueSystem.ApplyTeachChoice()` calls `LearnSkill()` when a `SkillBased` teach choice is selected. `DialogueSystem` also auto-hides already-learned `SkillBased` choices at runtime — `SkillFact` gate memories provide the same behaviour with explicit author control.
