# CLAUDE.md — Assets/_Game/Data/NPCs/SandboxMerchant

> Dev NPC for the `Sandbox.unity` test region (spec-test-sandbox-scene). Not part of the story: never reference it from
> game content.

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Sandbox Merchant |
| **Profession** | Test merchant: sells the whole item catalog |
| **Faction / Affiliation** | Same as the Blacksmith (the asset was copied from `NPC_Blacksmith`) |
| **Location** | `Sandbox.unity` → `NPCs/SandboxMerchant` |

## Speech Style

Plain and short. No story, no lore. No em-dashes.

## Asset Reference

| Asset | Path |
|-------|------|
| Shop | `Dialogues/Shop/` + `Memories/Mem_SandboxMerchant_Shop` (always shown) |
| Stock | Scene instance `_startingItems`, filled by `Tools/Sandbox/Restock Merchant` (whole `ItemCatalog` minus gold, quest items and keys); purse 5000 |
| KilledFact | `Data/Enemies/Sandbox/KilledFact_SandboxMerchant` |
