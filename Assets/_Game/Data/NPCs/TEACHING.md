# TEACHING.md — TeachChoiceDialogueNode System

> Read this before creating or modifying any teaching dialogue chain (any chain that contains a `TeachChoiceDialogueNode`).

---

## Overview

`TeachChoiceDialogueNode` is a specialised dialogue node used by trainer NPCs to offer the
player a menu of learnable skills or stat upgrades, each with an LP and/or gold cost.

**Script location:** `Assets/_Game/ScriptableObjects/Dialogue/TeachChoiceDialogueNode.cs`
`CreateAssetMenu: Game/Dialogue/Teach Choice Node` — filename prefix `TeachChoice_`

---

## Folder Rule

Teaching dialogue chains must **not** live in `Dialogues/`. They live in a dedicated sibling:

```
<NPCName>/
  Dialogues/          ← regular dialogue chains
  Teachings/          ← ALL TeachChoiceDialogueNode chains go here
    <TopicName>/
      Start_<NPC>_<Topic>.asset
      Text_<NPC>_<Topic>.asset               (optional intro text before the choice)
      TeachChoice_<NPC>_<Topic>.asset
      Text_<NPC>_<Topic>_Confirm.asset       (success text — loops back)
      Text_<NPC>_<Topic>_AtCap.asset         (required when limitStat > 0 — loops back)
```

**Before creating any asset:** check whether `Teachings/` exists under the NPC folder. If it
does not exist, create it.

---

## Node: TeachChoiceDialogueNode

| Field | Type | Purpose |
|-------|------|---------|
| `choices` | `TeachChoiceOption[]` | Array of teaching options shown to the player |

### TeachChoiceOption fields

`TeachChoiceOption` extends `ChoiceOption` and adds teaching type, cost, and routing fields.
The custom **`TeachChoiceOptionDrawer`** shows only the fields relevant to the selected `teachingType`.

> Do **not** add `[Header]` attributes to `TeachChoiceOption` fields — the PropertyDrawer
> controls all rendering and `[Header]` decorators break the fixed-height rect layout.

#### Always visible

| Field | Type | Purpose |
|-------|------|---------|
| `text` | `string` | Button label shown to the player — **see authoring rule below** |
| `requiredMemory` | `NPCMemoryEntrySO` | If set, option is hidden unless the memory appears in the NPC's active memories list. Null = always shown. **The referenced memory must be in the owning NPC's `NPCEntity.memories`** (Quest Explorer rule V17) — the check is `Array.IndexOf(activeMemories, requiredMemory)`, not a standalone `IsActive()` call. |
| `teachingType` | `TeachingType` | `SkillBased` or `StatBased` — controls which fields are shown in the Inspector |
| `confirmNextNode` | `DialogueNode` | Node to advance to when teaching succeeds — must loop back (see below) |

#### SkillBased only

| Field | Type | Purpose |
|-------|------|---------|
| `skill` | `SkillSO` | Calls `PlayerSkills.LearnSkill()`. LP cost comes from `SkillSO.lpCost` |
| `goldCost` | `int` | Gold deducted on selection (0 = free) |

#### StatBased only

| Field | Type | Purpose |
|-------|------|---------|
| `statToUpgrade` | `StatType` | Stat to raise |
| `statPoints` | `int` | Points added to the stat (min 1). The price comes from the training curve — see **Stat Price** below |
| `limitStat` | `int` | Cap on training (0 = no cap). See **Stat Cap** section below |
| `trainingCurveOverride` | `StatTrainingCurveSO` | Prices this choice with another curve. Null = the default curve (normal case) |
| `denyNextNode` | `DialogueNode` | Node to advance to when the cap is reached — must loop back (see below) |

**Note:** Defense has no base value, so a Defense choice can't be trained: its row is unavailable and logs an error. Don't author one.

`teachingType` alone decides what is sold: a `SkillBased` choice with no `skill` is unavailable (error logged), and a `skill` left on a `StatBased` choice is ignored. A skill row is also unavailable, with the missing skill named in red, until the `SkillSO.skillRequirements` are learned.

**Auto-filter:** `DialogueSystem` automatically hides any `SkillBased` choice whose skill is already learned (`PlayerSkills.HasSkill()`). Gate memories with `SkillFact` `invalidationConditions` provide the same behaviour via the memory system and are the recommended authoring pattern — use `SkillFact` assets in `unlockConditions`/`invalidationConditions` on a gate memory (`NPCMemoryEntrySO` with no `startdialog`). See `Assets/_Game/Data/Skills/CLAUDE.md` for `SkillFact` details.

---

## Authoring Rule — Choice Button Label

The `text` field of each `TeachChoiceOption` names what the player gains. **Do not include LP
or gold costs** — the game UI generates and displays those automatically from the cost fields
(skills) or the training curve (stats).

**Skill choice:**
```
<SkillDisplayName>
```
Example: `Sword Mastery`

**Stat upgrade choice:**
```
+<statPoints> <StatName>
```
Example: `+2 Strength`

Available `StatType` values: `Strength`, `Dexterity`, `Endurance`, `Intelligence`, `Defense`

---

## Loop-Back Rule — confirmNextNode and denyNextNode

`TeachChoiceDialogueNode` **always** includes an implicit exit option, so the player can leave
without buying. Both `confirmNextNode` and `denyNextNode` text nodes must therefore loop back
to the same `TeachChoiceDialogueNode` — never terminate with `nextNode = null`. Terminating
with null would close the dialogue, removing the player's ability to buy other items in the
same session.

```
TeachChoice_NPC_Topic
  ├─ choice succeeds  → Text_NPC_Topic_Confirm
  │                       └─ nextNode → TeachChoice_NPC_Topic   ← loops back, NOT null
  └─ stat at cap      → Text_NPC_Topic_AtCap
                          └─ nextNode → TeachChoice_NPC_Topic   ← loops back, NOT null
```

---

## Stat Price (training curve)

A StatBased choice has no authored price (`goldCost` is ignored and hidden in the Inspector). `StatTraining.Quote` prices
each point by the band of the player's current **base stat** in a `StatTrainingCurveSO`, and the same quote gives the label,
the affordability check and the payment, so the row shows the real price and updates after each purchase.

- **Default:** `Data/Config/StatTrainingCurve_Default`, referenced by `ProgressionConfig.statTrainingCurve`. Values and
  running totals: `_bmad-output/balance.md` → *Stat training cost*. Leave `trainingCurveOverride` empty to use it.
- **Several points** are summed, each in its own band: +5 costs the same as five +1.
- **Override:** to make one trainer cheaper or dearer, create a curve (`Config/Stat Training Curve`, named
  `StatTrainingCurve_<Purpose>`, in `Data/Config/`) and set it on the choice. A choice trains one stat, so the override never
  reaches another stat. Example, a faction trainer who takes no gold for Strength up to 40: one band (from 0, 1 LP, 0 gold),
  `limitStat` 40, `requiredMemory` for the unlock. `StatTrainingCurve_Sandbox` (flat 1 LP + 10 g) is the test trainer's.
- **Training always costs LP:** a band below 1 LP per point is priced at 1. Gold may be 0.
- No usable curve (missing, or no bands) = the row is unavailable and an error is logged.

---

## Stat Cap (limitStat / denyNextNode)

When `limitStat > 0` on a StatBased choice:

- The cap is checked against the player's **base stat** (permanent upgrades only — equipment
  bonuses are excluded). A piece of gear cannot prevent a player from training permanently.
- A choice never trains past the cap: with fewer points left than `statPoints`, only those are sold and priced, and the
  row says so (`+5 Strength (only +3, 6 LP, 75g)`).
- At the cap the row shows no price and stays pickable, even with no LP or gold — the player clicks it and receives the
  `denyNextNode` text instead.
- When the cap is reached: **no gold, no LP is consumed**, and dialogue advances to
  `denyNextNode`.
- If `denyNextNode` is null when the cap is reached, a warning is logged and the dialogue
  closes. Always author a `denyNextNode` when `limitStat > 0`.
- `limitStat = 0` means no cap — training is never denied by this check regardless of stat value.

**Naming convention for the at-cap text node:**

| Situation | Asset name |
|-----------|-----------|
| One stat-capped choice in the topic | `Text_<NPC>_<Topic>_AtCap.asset` |
| Multiple capped choices with different messages | `Text_<NPC>_<Topic>_<StatName>AtCap.asset` |

---

## Chain Example

```
Start_Trainer_Teach           dialogueFact=null (repeatable), text="Teach me something"
  └─ nextNode → Text_Trainer_Teach        text="What would you like to learn?"
                  └─ nextNode → TeachChoice_Trainer_Teach
                                  ├─ choices[0]: "+2 Strength"
                                  │     teachingType=StatBased
                                  │     statToUpgrade=Strength, statPoints=2
                                  │     limitStat=30  (base Strength cap — equipment ignored)
                                  │     confirmNextNode → Text_Trainer_Teach_Confirm
                                  │                         └─ nextNode → TeachChoice_Trainer_Teach
                                  │     denyNextNode   → Text_Trainer_Teach_AtCap
                                  │                         └─ nextNode → TeachChoice_Trainer_Teach
                                  └─ choices[1]: "Sword Mastery"
                                        teachingType=SkillBased
                                        skill=Skill_SwordMastery, goldCost=50
                                        confirmNextNode → Text_Trainer_Teach_Confirm
                                                            └─ nextNode → TeachChoice_Trainer_Teach
```

---

## Naming Conventions

| Asset | Convention |
|-------|-----------|
| Start node | `Start_<NPC>_<Topic>.asset` |
| Text node | `Text_<NPC>_<Topic>.asset`, `Text_<NPC>_<Topic>_2.asset`, ... |
| Teach choice node | `TeachChoice_<NPC>_<Topic>.asset` |
| Confirm text node | `Text_<NPC>_<Topic>_Confirm.asset` |
| At-cap text node | `Text_<NPC>_<Topic>_AtCap.asset` (or `_<StatName>AtCap` if multiple) |
| Topic folder | `<TopicName>/` inside `Teachings/` — PascalCase |

---

## Checklist When Creating a New Teaching Chain

- [ ] NPC subfolder exists
- [ ] `Teachings/` subfolder exists under NPC folder (create if missing)
- [ ] `Teachings/<TopicName>/` subfolder created
- [ ] `StartDialogueNode` created and linked to a topic memory (`effects.startdialog`)
- [ ] Topic memory saved under `<NPCName>/Memories/` (or existing memory updated)
- [ ] Gate memories (for `requiredMemory`) also saved under the same NPC's `Memories/` folder
- [ ] `SkillFact` assets created in `Assets/_Game/Data/Player/` if gating by skill learned state
- [ ] Each `TeachChoiceOption.text` is the name/description only — no LP or gold cost (the game UI generates those)
- [ ] `teachingType` set correctly on each choice (`SkillBased` or `StatBased`)
- [ ] Skill choices: `skill` field set, stat fields left at default
- [ ] Stat choices: `skill` field null, `statToUpgrade` + `statPoints` set, `trainingCurveOverride` empty unless this trainer has special prices
- [ ] Skill choices: `goldCost` set (0 if free). Stat choices: leave it at 0, the training curve prices them
- [ ] Each choice's `confirmNextNode` points to a text node that loops back to the `TeachChoiceDialogueNode`
- [ ] StatBased choices with a cap: `limitStat > 0` and `denyNextNode` set to an at-cap text node
- [ ] Every at-cap text node's `nextNode` loops back to the `TeachChoiceDialogueNode` (same rule as confirm)
- [ ] No `[Header]` attributes added to `TeachChoiceOption` fields (breaks PropertyDrawer layout)
