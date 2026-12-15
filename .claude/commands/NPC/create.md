Your task is to scaffold a complete new NPC folder, including the NPCEntity asset and the NPC identity file (CLAUDE.md), by walking the user through an interactive setup.

## Step 0 — Read the identity template

Read `Assets/_Game/Data/NPCs/NPC_IDENTITY_TEMPLATE.md` in full before proceeding. You will use it as the structure for the identity interview.

---

## Step 1 — NPC Name

If `$ARGUMENTS` contains a name, use it. Otherwise ask:

> "What is the NPC's name? (This becomes the folder name and asset prefix. Example: `Blacksmith`, `ElderMira`, `GuardCaptain`)"

- Strip spaces for the folder/asset name (e.g. "Elder Mira" → folder `ElderMira`, asset `NPC_ElderMira.asset`)
- Keep the display name with spaces for the `entityName` field in `NPCEntity` and the identity file

Check whether `Assets/_Game/Data/NPCs/<NPCName>/` already exists. If it does, warn the user and ask whether to continue (edit existing) or cancel.

---

## Step 2 — Create the folder and NPCEntity

Create the following in order:

1. Folder: `Assets/_Game/Data/NPCs/<NPCName>/`
2. Subfolders: `Dialogues/` and `Memories/` inside the NPC folder
3. Asset: `NPC_<NPCName>.asset` (type: `Game/NPC/NPC Data`) inside the NPC folder
   - Set `entityName` to the display name from Step 1
   - Set `_witnessProfile` to `Assets/_Game/Data/Entities/WitnessProfile_Humanoid.asset` (shared reaction to a
     sneaking player). Created from the Unity menu it is auto-assigned by `NPCEntity.Reset()`, but assets created
     through MCP / `CreateInstance` skip `Reset()` — always set it explicitly. Use another `WitnessProfile_*`
     asset only if the user wants this NPC to react differently.
   - `_killedFact`: once the NPC is placed in a scene with a `PersistentID`, set it to the **same** `KilledFact` as that
     `PersistentID` (ownership liveness; `PersistentID.Awake` warns on a mismatch). Leave empty until then.
   - Set `_voice` to a voice of `Assets/_Game/Data/Audio/Voices/` (ask which; `NpcVoiceDataTests` fails without one). A named
     NPC borrowing a pool voice (`Voice_Male1_Wyatt`, `Voice_Male2_Sawyer`) also gets `_voiceIsTemporary` ticked.
     Then update the voice list: `Game.Editor.Audio.VoicesListFile.Write()` (`VoiceReportTests` fails otherwise).
   - Leave other fields (`dayState`, `nightState`, `walkSpeed`, `prefab`, `memories`) at defaults for now

After creation, check Unity console for errors (`read_console`).

---

## Step 3 — NPC Identity Interview

Walk the user through each section of `NPC_IDENTITY_TEMPLATE.md`. Group the questions into logical rounds to avoid overwhelming the user. For each field, state what it is for and give a brief example.

### Round A — Core Identity
Ask all of these together (the user can answer in one message):

> "Let's fill in the core identity. Answer what you know — you can leave anything blank for now.
>
> 1. **Full name** (e.g. "Edric the Greysmith")
> 2. **Nickname / known as** (e.g. "Edric", "the Old Smith")
> 3. **Profession** (e.g. "Blacksmith", "Town Guard")
> 4. **Faction / affiliation** (e.g. "Merchant Guild", "Unaffiliated")
> 5. **Location** (where is this NPC found?)
> 6. **Age** (rough, e.g. "Mid-50s", "Young adult")"

### Round B — Personality
Ask together:

> "Now personality:
>
> 1. **Alignment** — moral/social disposition (e.g. "Neutral Good", "Lawful Gruff", or just a description)
> 2. **Traits** — 3–5 adjectives (e.g. "Proud, stubborn, fair, dry-witted")
> 3. **Fears / flaws** — what unsettles or limits them?
> 4. **Desires / goals** — what do they want from life?"

### Round C — Speech Style
Ask together:

> "How do they speak?
>
> 1. **Tone** (e.g. "Gruff but fair", "Cheerful and gossipy", "Cold, formal")
> 2. **Vocabulary** (e.g. "Simple working-class words", "Archaic and verbose", "Military jargon")
> 3. **Quirks** (e.g. "Ends sentences with 'Aye'", "Never says 'please'")
> 4. **Taboo topics** (things they refuse to discuss)
> 5. **Sample line** — write one sentence in their voice"

### Round D — Background
Ask as a single open question:

> "Give a short background (2–4 sentences): origin, the key event that shaped them, and their current situation."

### Round G — NPC-specific dialogue rules (optional)
Ask:

> "Any NPC-specific dialogue writing rules? These extend the general DIALOGUE.md rules.
> (e.g. 'Never use contractions', 'Avoid mentioning magic', 'Always sounds impatient')
> Press Enter / type 'none' to skip."

---

## Step 4 — Create the NPC identity file

Using the answers collected, generate the `CLAUDE.md` for this NPC by filling in `NPC_IDENTITY_TEMPLATE.md`.

- Replace `<NPC_NAME>` in the heading with the display name
- Fill every table row and section with the user's answers
- For fields the user left blank, keep the comment placeholder text so it is clear what belongs there
- Fill the Asset Reference table with NPC-specific rows only (scene path, routine, shop, quest role, non-default prefab) — the default folder layout / prefab is stated in `Data/NPCs/CLAUDE.md`
- Save as `Assets/_Game/Data/NPCs/<NPCName>/CLAUDE.md`

---

## Step 5 — Create the World Design Doc

Scan `docs/World/NPCs/` for existing `npc-XXX-*.md` files to determine the next available NPC ID (e.g. if `npc-005-*.md` is the highest, use `npc-006`).

Create `docs/World/NPCs/npc-<ID>-<npcname-lowercase-hyphenated>.md` using the following template, filled with answers from the identity interview:

```markdown
# NPC <ID> — <DisplayName>

> id: npc-<ID>
> type: npc
> name: <DisplayName>
> status: draft
> location: (fill in — area-XXX or TBD)
> faction: (fill in or none)
> role: (fill in — e.g. quest-giver, informant, antagonist)
> personality: (3 adjectives from Round B)
> unity-asset: Assets/_Game/Data/NPCs/<NPCName>/
> quests-given: (TBD)
> quests-involved: (TBD)
> events: (TBD)
> knows-of: (TBD)

---

## Identity

(2–4 sentences from Round D background answer.)

---

## Role in Area

(What they do day-to-day and what function they serve for the player.)

---

## Personality

**Tone:** (from Round C)
**Vocabulary:** (from Round C)
**Quirks:** (from Round C)
**Taboo topics:** (from Round C)
**Sample line:** "(from Round C)"

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| (fill as known) | |

---

## State Changes

| Condition | Change |
|-----------|--------|
| (fill as known) | |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| (fill as known) | | |

---

## Open Threads

- Dialogue scripts not yet written
- (any fields left blank during interview)
```

Then add a row for this NPC to the `## NPCs` table in `docs/World/world-index.md`.

---

## Step 6 — Confirm and summarise

Show the user a summary of everything created:

```
NPC scaffold complete — <DisplayName>

Created:
  Assets/_Game/Data/NPCs/<NPCName>/
  Assets/_Game/Data/NPCs/<NPCName>/CLAUDE.md            ← implementation identity
  Assets/_Game/Data/NPCs/<NPCName>/NPC_<NPCName>.asset
  Assets/_Game/Data/NPCs/<NPCName>/Dialogues/
  Assets/_Game/Data/NPCs/<NPCName>/Memories/
  docs/World/NPCs/npc-<ID>-<npcname>.md                 ← world design doc
  docs/World/world-index.md                             ← updated

Next steps:
  - Glossary (named characters the hero can meet; not nameless guards or combat-only NPCs): ask the user for the NPC's group, role and a first-person note (newcomer's view, secrets in a later note
    unlocked by a fact), create `Data/Glossary/People/Glossary_<NPCName>.asset`, add it to `GlossaryCatalog` under its
    group, then run `Tools/Glossary/Refresh Glossary` (MCP: `return Game.Editor.Glossary.GlossaryDataBuilder.Refresh();`)
    — it creates `WorldFact_Met_<NPCName>` (the folder name) and wires `NPCEntity._metFact`. Rules: `Assets/_Game/Scripts/UI/Glossary/CLAUDE.md`
  - Use /NPC:dialogue to create the first dialogue topic for <DisplayName>
  - Add a prefab reference in NPC_<NPCName>.asset once the prefab exists
  - Fill any blank fields in CLAUDE.md and the world design doc as the character develops
```
