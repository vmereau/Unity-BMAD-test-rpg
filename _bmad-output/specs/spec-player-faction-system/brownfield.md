# Brownfield: existing systems this spec builds on

Paths are under `Assets/_Game/`. Read each owning folder `CLAUDE.md` before changing it.

| System | Today | What this spec needs from it |
|---|---|---|
| `ScriptableObjects/Factions/FactionSO.cs`, `Data/Factions/` | Static hostile / allied lists, `_membersDefendEachOther`; assets Company, Bandits, Monsters, Neutral, Player | Faction data (ranks, lore, authority NPC, emblem). Pair relations and hostility that facts can change at runtime (CAP-3) |
| `Scripts/AI/FactionMember`, `TargetRegistry` | One faction per entity; consumers read `member.Faction` live | Player keeps `Faction_Player`; membership is a separate record (CAP-4) |
| `Scripts/AI/PlayerRelationship` (`RELATIONS.md`) | Tier = faction-only Hostile, else NPC override, else allied → Friendly, else Neutral | Tier derived from effective standing; overrides still win; friendly assist and mutual defense keep reading `Of()` |
| `Data/Facts/` (`WorldStateManager`) | Stored and computed fact types (`SkillFact`, `StatFact` are computed); read by memory conditions, quest parts, talk openers, `RestrictedArea` windows | Standing / rank / membership as computed facts, so every existing reader can gate on them (CAP-7) |
| Dialogue (`Scripts/World/DIALOGUE_SYSTEM.md`), `Scripts/AI/NPC/` (`NPCPresence`) | Topics, forced topics, talk openers, `DialogueFact`s | Set-standing / grant-rank / set-membership actions; brush-off bark and topic suppression while Shunned; story-critical topic flag (CAP-5) |
| NPC shops (`Editor/NPCs/NpcShopEditor`, `Scripts/UI/Inventory/` trade) | Stock with visibility conditions | Stock gated by rank; trade refused while Shunned |
| `Scripts/World/` `RestrictedArea` / `Ownership` (`INTERACTION.md`, `Scripts/AI/PERCEPTION.md`) | Owners, legal windows (any Fact), trespass escalation | Rank-granted permission; never granted while Shunned |
| Witnesses (`Scripts/AI/PERCEPTION.md`), `PersistentID.RegisterDeath` / `KillCredit` (`KNOCKOUT.md`) | Theft / trespass witnesses; kills credited and recorded as facts; no murder witness | Witnessed-murder report → earned Shunned (CAP-6) |
| Quests (`Data/Quests/`, `Editor/QuestExplorer/`) | Quest parts on facts; validator; MCP `quest_report` | Join-chain tag (fail / hide on exclusive join); validator sees the new facts |
| `CompanyPaper` side rule (`docs/World/Quests/CompanyPaper.md`) | `SmugglersTunnel` Company outcomes close gang offers through hand-written facts | Migrated to "member of Company" conditions, same player-facing result (CAP-11) |
| UI: `Scripts/UI/Screens/` (`IScreenPanel`, `UIScreenManager`, `GameMenuUI`, `CharacterStatsUI`) | Screen tabs, stats screen | New Faction screen tab (CAP-9); rank line on the stats screen that opens it (CAP-10) |
| `Scripts/Core/Save/` | `SaveSystem`, save adapters | Persist earned standings, memberships, ranks, discovered factions and lore, fact-driven pair states |

Slice-1 NPCs: Osgar Pruitt (npc-023, Company trust chain giver), the Warden Voss (npc-006, audience), Brann (npc-003, gang). Area docs: `docs/World/Areas/area-001-company-encampment.md` → Faction Paths.
