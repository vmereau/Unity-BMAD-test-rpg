# CLAUDE.md — Assets/_Game/Data/NPCs/BlackSmith

> Loaded when Claude accesses this NPC's data. Character sheet for Rainer the Greysmith — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Rainer the Greysmith |
| **Nickname / Known As** | Rainer |
| **Profession** | Blacksmith |
| **Faction / Affiliation** | The Company (hired smith) |
| **Location** | Timberworks forge, Company side, Altenau Camp: at his anvil 06–21, asleep in his own room behind the hearth 21–06 (restricted) |
| **Age** | Mid-50s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral Good |
| **Traits** | Blunt, distant, direct, hardworking |
| **Fears / Flaws** | Proud of his work to a fault; takes bad iron and cheap commissions as a personal insult |
| **Desires / Goals** | Got his bigger forge at the Timberworks; wants the commissions to fill it |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Grumbles about bad iron |
| **Tone** | Gruff but fair; warms up when he talks shop |
| **Vocabulary** | Smith's words: heat, quench, temper, stock, anvil. Swears like a man who has burned his hands too often |
| **Quirks** | Closes a thought with "aye" now and then (at most once a line, never every line); talks about metal as if it has moods; grumbles about Company iron and Company prices |
| **Taboo Topics** | What the Company pays him for a blade |

**Sample line:**
> "Bring me good iron and I'll make you something worth carrying. Bring me Company iron and I'll still make something, aye, but I'll swear at it the whole way."

---

## Background

Rainer grew up in a small village, the son of a blacksmith. When his father retired, Rainer took over the forge without question and has worked it ever since. He is content in his craft. The Company has given him a larger forge beside the Timberworks, and he quietly hopes for the bigger commissions that should go with it.

---

## Dialogue Writing Rules (NPC-specific)

- "aye" (lower case) closes a thought now and then, never on every line
- Practical, full sentences: he sounds like a man who has work to get back to, but likes talking about the work
- Avoid flowery or poetic language; plain craftsman vocabulary, and he swears when he means it

---

## Asset Reference

| Asset | Path |
|-------|------|
| NPCEntity | `Assets/_Game/Data/NPCs/BlackSmith/NPC_Blacksmith.asset` |
| Teachings | One topic, `Teachings/Training/` ("What can you teach me?", `Mem_Blacksmith_Training`): rows +1 Strength (default training curve, cap 30) and Smithing (10 LP + 80 gold). The Smithing row is gated by the gate-only `Mem_Blacksmith_Smithing` (no start dialogue, invalidated by `SkillFact_Smithing_Learned`), so it disappears once learned |
| Smithing recipe | `Dialogues/SmithingRecipe/` ("What should I forge first?", one-shot) + `Mem_Blacksmith_SmithingRecipe` — unlocked by `SkillFact_Smithing_Learned`; the start node's `DialogueFact_blacksmith_smithing_recipe_given` triggers `PlayerReward_blacksmith_smithing_recipe` (`Item_Recipe_ShortIronSword` ×1) |
| Shown name | `NPC_Blacksmith.entityName` "Rainer" |
| Small talk | `Dialogues/Forge/` and `Dialogues/Rumours/`, always there, provisional, unvoiced. Made, with the shown name, by `Tools/NPCs/2. Create Camp Cast Assets` |
| Shop | `Dialogues/Shop/` ("I need iron") + `Mem_Blacksmith_Shop` — unlocked by `SkillFact_Smithing_Learned`; stock (`Item_IronIngot` ×10, `Weapon_ShortIronSword` ×1) on the `Blacksmith` instance in `StartingTown.unity` |
| Anvil | `SmithingStation_Anvil` next to Rainer in `StartingTown.unity` (needs Smithing) |
