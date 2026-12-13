---
title: 'Stats, Skills and Factions tabs in Slate & Bone'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: '9b179bad249553329c75f70cc2d743f45bdb626f'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Stats (P), Skills (K) and Factions (O) are the last hub tabs in the pre-Slate look (centred boxes, "STR: 24" lines, quest-log rects). UX picks 18B, 19A, 20B (decision log entry 18, mockup b-compare-6) put them in the Inventory's column, rows and card.

**Approach:** One idempotent builder restyles the three tabs (column x 70 / 850, 46 px rows, 52 px grey group headings, footer at y 908). Stats and Skills get a framed card that follows the picked row; Factions gets the 880 px page. Display rules live in pure static models, EditMode-tested.

## Boundaries & Constraints

**Always:**
- **Stats column**: headings PROGRESSION (Level · Experience "1,240 / 1,500", or "1,240 / MAX" · Learning points), VITALS (Health · Stamina "cur / max"), ATTRIBUTES (Strength · Dexterity · Endurance · Intelligence · Defense), FACTIONS (one "{faction} — {rank}" row per membership from `FactionScreenModel.StatsLines`; heading hidden when unaligned; click → `UIScreenManager.OpenFactions`). Only attribute rows are pickable (hover / picked look). Defense row = lowest of the three.
- **Attribute card**: title; what it does; Trained (base) / From equipment / Total; ASKED FOR BY = catalog skills not yet learned that need the stat ("Expert Lockpicking" · "needs 30"), then weapons in the inventory whose `scalingStat` is it ("Hunting Bow" · "damage grows with it"), deduplicated by item; none → grey "Nothing asks for it." Defense card: Trained 0, then Slash / Blunt / Pierce values. What-it-does texts:
  - Strength: "Adds to the damage of weapons that scale with Strength and of bare fists, and to how hard a blow breaks a guard."
  - Dexterity: "Adds to the damage of bows and makes picking pockets easier."
  - Endurance: "Raises maximum stamina: +{staminaPerEndurance} for each point." (value read from `ProgressionConfigSO`)
  - Intelligence: "Nothing uses it yet."
  - Defense: "Softens the blows you take. All of it comes from what you wear; slash, blunt and pierce blows each meet their own value."
- **Skills column**: rows grouped under the skill's new `line` heading (headings in first-seen catalog order, rows in catalog order). Row word: LEARNED (grey) / "{lpCost} LP" (bone) / OUT OF REACH when any stat or skill requirement is unmet (name greyed, word danger, still pickable). Footer: "Learning points {n}".
- **Skill card**: title; "{line} · {lpCost} LP"; description (italic); effect; NEEDS: per requirement the label and "met" (moss) or "you have {n}" / "not learned" (danger); once learned all say "met" in grey; no requirement → no NEEDS block. **No Learn button, no trainer line.**
- **Factions column**: rows = emblem well (42), name, standing word right (Shunned / Hostile in danger, others grey); undiscovered = "? ? ?" in `disabled`, no emblem, no word, still pickable. **Page**: title 40, standing word, rank lines, one SHUNNED block per cause (cause line, fix line), then each unlocked lore entry as a grey heading + 20 px paragraph. Undiscovered page: "? ? ?" + `UNDISCOVERED_DETAILS`. Text rules of `Scripts/UI/Factions/CLAUDE.md` unchanged.
- Selection is kept across closing / reopening; the first open picks the first pickable row. Live refresh as today (stats, LP, level, health, stamina, XP, skill learned, faction, fact and load events). Keys P / K / O and `ScreenTab` values unchanged. Colours `UiSlate`, fonts `SlateFonts`, texts under `UiTextScaleGroup`, no text under 18 px, `GameLog` only.
- Existing prefab roots are edited in place (`CharacterStatsUI.prefab`, `SkillsUI.prefab`, `UICanvas/Menus/FactionScreenUI`) so the `Player.prefab` overrides on `CharacterStatsUI` / `SkillsUI` survive.

**Ask First:** Changing any skill or faction text asset beyond filling `line`. Adding a `ScreenTab`, a skill, a stat or a stat effect.

**Never:** A Learn button or learning from the tab, new progression data (stats, skills, item requirements), Up / Down navigation, a five-step standing scale, `generate_image` / OpenRouter, hand-edited prefab YAML.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Dexterity picked | Base 18, +0 gear; Expert Lockpicking unlearned; Hunting Bow carried | Trained 18 · From equipment 0 · Total 18; Expert Lockpicking needs 30; Hunting Bow damage grows with it | Missing `PlayerStats` → tab disabled (one error), as today |
| Skill out of reach | DEX 18, Expert Lockpicking needs 30 + Beginner (learned) | Row OUT OF REACH greyed; card Dexterity "you have 18", Beginner Lockpicking "met" | N/A |
| Skill learnable | Reqs met, 12 LP, cost 10 | Row "10 LP"; card NEEDS all "met" | Not enough LP → still "10 LP" |
| Max level | Level == max | Experience "{xp} / MAX" | N/A |
| Unaligned | No membership | No FACTIONS heading in Stats | No faction state → one warning, no rows |
| Shunned faction | Gang shuns Company members | Row "Shunned" in danger; page SHUNNED block cause + fix | N/A |
| Blank line | Skill with empty `line` | Grouped under "Other" | One warning per skill |

</frozen-after-approval>

## Code Map

- `Scripts/UI/Screens/CharacterStatsUI.cs` -- current label-per-stat panel; refs + events to keep; `FormatDefense` (tested)
- `Scripts/UI/Skills/{SkillsUI,SkillSlotUI,SkillDetailPanelUI,SkillDetailFormatter}.cs` -- list, row, card, formatter (tested)
- `Scripts/UI/Factions/{FactionScreenUI,FactionRowUI,FactionScreenModel}.cs` -- tab, row, card model (`DetailsText` tested)
- `ScriptableObjects/Skills/SkillSO.cs`, `Data/Skills/**/Skill_*.asset` -- gains `line`
- `Scripts/UI/Inventory/DetailCardFollowerUI.cs` -- card-follows-row; tied to `ItemDetailPanelUI.IsShown` today
- `Scripts/UI/Inventory/ItemStatRowUI.cs`, `Prefabs/UI/Items/ItemStatRow.prefab` -- label / value rows reused on cards
- `Editor/UI/GlossarySlateLayoutBuilder.cs`, `InventorySlateLayoutBuilder.cs` (`B.*` helpers, card frame, `CardX` 944), `JournalSlateLayoutBuilder.cs` (`J.*` text helpers)
- `Editor/UI/UiScaleSetup.cs` (`RowPrefabs`, `OverflowPanels` lists `Stats/CharacterStatsUI.prefab` → `Panel_BG`), `Editor/UI/UILayoutCapture.cs` (Character / Skills / Factions screens)
- `Scripts/Player/PlayerStats.cs` -- `GetBaseStat`, `GetStat`, `Defense`; `Scripts/Inventory/InventorySystem.cs` -- `Items`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Skills/SkillSO.cs` + the five `Skill_*.asset` -- `line` field; Lockpicking / Pickpocketing → Thievery, Smithing → Crafting (editor script, not YAML) -- grouping data
- [x] `Scripts/UI/Screens/StatsScreenModel.cs` (new, static) -- row values, attribute card (does text, trained / equipment / total, Defense lines, asked-for-by from catalog + inventory items + delegates) -- testable rules
- [x] `Scripts/UI/Skills/SkillDetailFormatter.cs` -- row word + state, group order, category line, NEEDS lines with "met" / "you have n" / "not learned" -- testable rules
- [x] `Scripts/UI/Factions/FactionScreenModel.cs` -- page sections (standing, rank lines, Shunned blocks, lore) replace `DetailsText` -- page data
- [x] `Scripts/UI/HubCardUI.cs` (new) -- shared card painter: title, sub line, prose, sections of heading + `ItemStatRowUI` rows; `IsShown` -- one card for Stats and Skills
- [x] `Scripts/UI/Inventory/DetailCardFollowerUI.cs` -- follow a `HubCardUI` as well as an `ItemDetailPanelUI` -- card placement
- [x] `CharacterStatsUI.cs`, `SkillsUI.cs`, `SkillSlotUI.cs`, `FactionScreenUI.cs`, `FactionRowUI.cs` (+ delete `SkillDetailPanelUI.cs` if unused) -- rows under headings, selection, card / page painting, footer, live refresh -- behaviour
- [x] `Editor/UI/HubTabsSlateLayoutBuilder.cs` (new, `Tools/UI/Build Slate Stats Skills Factions`) -- the three columns, row / heading prefabs (`Prefabs/UI/Stats|Skills|Factions/`), the Stats / Skills cards at x 944 with `DetailCardFollowerUI`, the Factions page (968, 60, 880 × 960, scrolling body), rewires refs; then `UiScaleSetup.Apply()`; `UiScaleSetup` lists updated -- layout
- [x] `Editor/UI/UILayoutCapture.cs` -- sample fill; capture `UI_Character_Preview.png`, `UI_Skills_Preview.png`, `UI_Factions_Preview.png` -- review images
- [x] `Tests/EditMode/StatsScreenModelTests.cs` (new), `SkillDetailFormatterTests.cs`, `FactionScreenTests.cs`, `DamageDefenseTests.cs` -- matrix rows; old strings updated -- tests
- [x] `Scripts/UI/Screens/CLAUDE.md`, `Skills/CLAUDE.md`, `Factions/CLAUDE.md`, `Scripts/UI/CLAUDE.md`, `Data/Skills/CLAUDE.md`, `Art/UI/UI_METRICS.md` -- record layout, rules, `line` -- docs

**Acceptance Criteria:**
- Given play, when P / K / O are pressed, then each tab opens in the slate column with its word bone in the strip, and the same key closes it.
- Given Stats open, when an attribute row is clicked, then the card appears with its top level with the row; clicking the Company rank row opens Factions on the Company.
- Given the builder runs twice, then the second run changes nothing; previews at 100 % and 200 % text show no overlap.
- Given EditMode tests run, then all pass and the console has no `error CS`.

## Design Notes

`HubCardUI` keeps Stats and Skills on one card painter instead of two copies of `ItemDetailPanelUI`; it reuses `ItemStatRowUI` so label / value rows match the item card. The follower gains a second source rather than a new component, so the Inventory and two-list screens keep their placement code.

**Implementation notes (deviations):**
- `SkillSlotUI`, `SkillDetailPanelUI` and `FactionRowUI` were deleted (with `SkillSlot.prefab`, renamed to `SkillRow.prefab`): all three tabs share `HubListRowUI` + `HubListPool` (`Scripts/UI/`); the old `FactionRow.prefab` was rebuilt in place.
- Asked for by also lists **worn** weapons (`EquipmentSystem.Equipped`): equipping removes an item from the inventory.
- The builder also fixes the `UICanvas` instances of `CharacterStatsUI` / `SkillsUI` (they kept the old centred 100 × 100 rect) and removes the `Section_Factions` that was added on the instance.
- `UILayoutCapture`: the follower card is placed once before the preview fit (a freshly picked card is dirty and its first `Place` fitted it at the stored 100 % setting, so 200 % previews showed a 100 % card); the Factions preview adds a stand-in undiscovered faction and hides the page templates. `SlateFonts.ScopePrefabs` lists the new prefabs.
- Review (3 reviewers) patches: vitals-only repaint for health / stamina events (`RefreshVitals`, `HubListRowUI.SetValue`); a row that fails `Bind` hides itself; the Factions page scrolls to the top on every open, hides on missing refs and drops empty lore paragraphs; Asked for by skips blank / repeated skill ids; hosts place their card right after a repaint; two tests tightened (null delegates, page block order); the builder clears 119 unused overrides on the `UICanvas` instances. Kept: the Stats rank rows hover (they are clickable links to Factions) though they never take the picked look.
- EditMode: 3230 / 3233 pass; the 3 failures (`GoldLootTests` ×1, `LakeShoreTests` ×2) are the known pre-existing ones in `deferred-work.md`.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass; no `error CS` in the console

**Manual checks:**
- The three previews against b-compare-6 (18B, 19A, 20B), at 100 % and 200 %.
- Play: learn a skill at a trainer → row turns LEARNED while K is open; equip a weapon → Strength card's From equipment changes.

## Suggested Review Order

**Layout builder (entry point)**

- One idempotent build: row prefabs, Stats / Skills prefabs in place, Factions inside UICanvas.
  [`HubTabsSlateLayoutBuilder.cs:45`](../../Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs#L45)

- The shared 46 px row: optional emblem well, cut name, right value or word.
  [`HubTabsSlateLayoutBuilder.cs:80`](../../Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs#L80)

- Canvas pass: Factions page, instance rects fixed, unused overrides removed, rank link wired.
  [`HubTabsSlateLayoutBuilder.cs:237`](../../Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs#L237)

- Framed card shared by Stats and Skills, own text-scale group widening to 600.
  [`HubTabsSlateLayoutBuilder.cs:427`](../../Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs#L427)

**Shared list and card pieces**

- Pickable only with a callback; failed binds hide the row.
  [`HubListRowUI.cs:53`](../../Assets/_Game/Scripts/UI/HubListRowUI.cs#L53)

- Pooled headings / rows ordered by sibling index: repaints never destroy (edit-mode previews).
  [`HubListPool.cs:61`](../../Assets/_Game/Scripts/UI/HubListPool.cs#L61)

- One card painter: title, sub line, italic, body, lines, closing section.
  [`HubCardUI.cs:58`](../../Assets/_Game/Scripts/UI/HubCardUI.cs#L58)

- Follower gains a second source instead of a new component.
  [`DetailCardFollowerUI.cs:79`](../../Assets/_Game/Scripts/UI/Inventory/DetailCardFollowerUI.cs#L79)

**Stats (18B)**

- Rows under four headings; attribute rows pickable, rank rows open Factions.
  [`CharacterStatsUI.cs:204`](../../Assets/_Game/Scripts/UI/Screens/CharacterStatsUI.cs#L204)

- Health / stamina fire every frame: only two values rewritten.
  [`CharacterStatsUI.cs:140`](../../Assets/_Game/Scripts/UI/Screens/CharacterStatsUI.cs#L140)

- Attribute card: Defense gets Trained 0 plus Slash / Blunt / Pierce.
  [`StatsScreenModel.cs:113`](../../Assets/_Game/Scripts/UI/Screens/StatsScreenModel.cs#L113)

- Asked for by: unlearned skills needing the stat, then carried / worn scaling weapons.
  [`StatsScreenModel.cs:144`](../../Assets/_Game/Scripts/UI/Screens/StatsScreenModel.cs#L144)

**Skills (19A)**

- Groups by line, row word by state, card with Needs in words.
  [`SkillsUI.cs:116`](../../Assets/_Game/Scripts/UI/Skills/SkillsUI.cs#L116)

- Learned first; null delegates never block; same rule as CanLearnSkill.
  [`SkillDetailFormatter.cs:68`](../../Assets/_Game/Scripts/UI/Skills/SkillDetailFormatter.cs#L68)

- Needs lines: "met" / "you have n" / "not learned"; history in grey once learned.
  [`SkillDetailFormatter.cs:117`](../../Assets/_Game/Scripts/UI/Skills/SkillDetailFormatter.cs#L117)

- Display-only line field driving the group headings.
  [`SkillSO.cs:18`](../../Assets/_Game/ScriptableObjects/Skills/SkillSO.cs#L18)

**Factions (20B)**

- Page blocks: rank lines, Shunned (danger), lore under its title.
  [`FactionScreenModel.cs:190`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L190)

- Rows with emblem well and standing word; undiscovered greyed, no word.
  [`FactionScreenUI.cs:100`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenUI.cs#L100)

- Page from heading / paragraph template pairs; fits up to 960 then scrolls.
  [`FactionPageUI.cs:44`](../../Assets/_Game/Scripts/UI/Factions/FactionPageUI.cs#L44)

**Previews, scale setup and tests**

- Sample fills calling the public Paint methods.
  [`UILayoutCapture.cs:738`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L738)

- Card placed before the preview fit (dirty card fitted at 100 % otherwise).
  [`UILayoutCapture.cs:244`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L244)

- New row prefabs grow with text size.
  [`UiScaleSetup.cs:37`](../../Assets/_Game/Editor/UI/UiScaleSetup.cs#L37)

- Model tests: rows, attribute cards, Asked for by.
  [`StatsScreenModelTests.cs:69`](../../Assets/Tests/EditMode/StatsScreenModelTests.cs#L69)

- Row states and null delegates.
  [`SkillDetailFormatterTests.cs:164`](../../Assets/Tests/EditMode/SkillDetailFormatterTests.cs#L164)

- Page block order.
  [`FactionScreenTests.cs:408`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L408)
