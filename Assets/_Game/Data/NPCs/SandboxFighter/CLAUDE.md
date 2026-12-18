# CLAUDE.md — Assets/_Game/Data/NPCs/SandboxFighter

> Dev NPC for the `Sandbox.unity` test region (spec-arena-fights-3-fighter-ai): a sparring partner for the fighter tiers,
> with no dialogue. Not part of the story: never reference it from game content.

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Sandbox Fighter |
| **Profession** | Sparring partner (fighter tier tests) |
| **Location** | `Sandbox.unity` → `NPCs/SandboxFighter` (6, 10), facing the spawn |

## Asset Reference

| Asset | Path |
|-------|------|
| NPC data | `NPC_SandboxFighter` (copied from `NPC_SandboxMark`: same faction, head and stats; fists) |
| Style | A tier asset, `Data/Entities/CombatStyles/CombatStyle_{Untrained,Trained,Expert}` — Expert by default |
| Combo | `_comboHitsMin` 2 / `_comboHitsMax` 2 Untrained, 3 Trained, 4 Expert |
| Inventory | Scene instance: two `Item_Health_Potion`, purse 50 |
| KilledFact | `Data/Enemies/Sandbox/KilledFact_SandboxFighter` |

## Use

- `Tools/Combat/Dev/Sandbox Fighter/<tier>` sets the style and combo length on the asset (works in play: tactics read the
  style each tick). Leave it on **Expert** when committing.
- Start a fight by punching him, or select him and run `Tools/Combat/Dev/Selected NPC Brawls Player` (play mode, solo
  fists brawl).
