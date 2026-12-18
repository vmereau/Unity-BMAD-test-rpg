# CLAUDE.md — Assets/_Game/Data/NPCs/SandboxTrainer

> Dev NPC for the `Sandbox.unity` test region (spec-test-sandbox-scene). Not part of the story: never reference it from
> game content.

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Sandbox Trainer |
| **Profession** | Test trainer: teaches every skill and raises stats |
| **Faction / Affiliation** | Same as the Blacksmith (the asset was copied from `NPC_Blacksmith`) |
| **Location** | `Sandbox.unity` → `NPCs/SandboxTrainer` |

## Speech Style

Plain and short. No story, no lore. No em-dashes.

## Asset Reference

| Asset | Path |
|-------|------|
| Teaching | `Teachings/Train/` + `Memories/Mem_SandboxTrainer_Train` (always shown): the 8 skills (incl. the kick and both fistfighting tiers) at 25 g (LP from `SkillSO.lpCost`), +1 / +5 Strength, Dexterity, Endurance, Intelligence (flat 1 LP + 10 g per point, override `StatTrainingCurve_Sandbox`), no cap |
| KilledFact | `Data/Enemies/Sandbox/KilledFact_SandboxTrainer` |
