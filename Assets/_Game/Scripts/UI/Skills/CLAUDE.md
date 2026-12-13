# CLAUDE.md — Assets/_Game/Scripts/UI/Skills

> Skills tab of the menu (`ScreenTab.Skills`, hotkey `K`). Read-only: lists every skill and shows its card — no Learn
> button, no trainer line (skills are learned from teachers in dialogue). Slate & Bone pick 19A
> (spec-stats-skills-factions-slate-and-bone). Prefabs: `Prefabs/UI/Skills/` (`SkillsUI`, `SkillRow`), built by
> `Editor/UI/HubTabsSlateLayoutBuilder`. Skill data: `Data/Skills/CLAUDE.md`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `SkillsUI` | `IScreenPanel` on the tab root. Groups the `SkillCatalogSO` skills under their `line` headings (`HubListPool`, `HubListRowUI` rows), tracks the picked skill, fills the `HubCardUI` card beside it (`DetailCardFollowerUI`) and the learning-points footer. Repaints (coalesced in `LateUpdate`) on `OnSkillLearned`, `OnStatsChanged`, `OnLPChanged`. Public `Paint(skills, hasSkill, getStat, learningPoints)` / `Select(skill)` for the edit-mode preview. |
| `SkillDetailFormatter` | Pure static display logic — EditMode-tested in `SkillDetailFormatterTests`: `LineOf`, `Groups`, `State` / `RowWord`, `CategoryLine` ("Thievery · 15 LP"), `BuildNeedLines`, `GetDescription` / `GetEffect` / `GetStatLabel` (the last also used by `ItemDetailFormatter`). |

## Data Flow

```
SkillCatalogSO ─► SkillsUI.Paint ─► SkillDetailFormatter.Groups ─► heading + HubListRowUI × N
                       │
                       └─► picked skill ─► HubCardUI.Show(title, CategoryLine, description, effect, Needs lines)
```

- Player state reaches the formatter as delegates (`PlayerStats.GetStat`, `PlayerSkills.HasSkill`) — keeps it testable.
- `_playerSkills` / `_playerStats` are wired as **`Player.prefab` overrides** (like `CharacterStatsUI`); `_lpSystem` falls
  back to `GetComponent` on `_playerSkills` (all on the Player root), so the prefab needs no new override.
- Need lines reuse `ItemStatRowUI` / `ItemStatLine` / `StatPolarity` and `Prefabs/UI/Items/ItemStatRow.prefab`.

## Rules

- **Row word**: LEARNED (grey), "{n} LP" (bone row, learnable now), OUT OF REACH (grey name, danger word) — never hidden,
  still pickable. A null delegate never blocks.
- **Needs** say it in words, never colour alone: "Dexterity 30 — met" / "you have 18", "Beginner Lockpicking — met" /
  "not learned". Once learned every line reads "met" in grey (requirements are history; no red after a stat drop).
  The section hides when the skill has no requirement.
- Groups follow the catalog's first-seen order; a blank `line` goes under "Other" (one warning per such skill, once per session).
- Selection persists across closing / reopening the tab (first row only when nothing valid is picked).
- A skill missing from `Data/Skills/SkillCatalog.asset` does not appear; blank or duplicate `skillId` entries are skipped
  with a warning.
- `HubListRowUI.OnDisable` clears hover — uGUI sends no pointer-exit when a row is deactivated under the cursor.
