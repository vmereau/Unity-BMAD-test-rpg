# CLAUDE.md — Assets/_Game/Data/NPCs

> Loaded when Claude accesses NPC data. Read this before creating or modifying any NPC assets.

---

**Names:** `docs/World/naming-rules.md` has the rules and the cast. Most folders keep an older name than the one shown: `Silas/` is Florian, `Wat/` is
Walter. The shown name is `NPCEntity.entityName`.

---

## Folder Structure

Each NPC must have its own dedicated subfolder:

```
Assets/_Game/Data/NPCs/
  <NPCName>/
    CLAUDE.md                  ← NPC identity (instantiated NPC_IDENTITY_TEMPLATE.md) — READ FIRST (see below)
    NPC_<NPCName>.asset        ← NPCEntity (menu Game/NPC/NPC Data)
    Dialogues/
      <TopicName>/
        Start_<NPC>_<Topic>.asset
        Text_<NPC>_<Topic>.asset
        ...
    Teachings/                 ← chains using TeachChoiceDialogueNode (create if missing)
      <TopicName>/
        Start_<NPC>_<Topic>.asset
        TeachChoice_<NPC>_<Topic>.asset
        ...
    Memories/
      Mem_<NPC>_<Topic>.asset
      ...
    Facts/                     ← optional: facts owned by this NPC (e.g. TentMate/Facts/, BlackSmith/Facts/)
    <other NPC-owned data>     ← optional, at the folder root: e.g. RacketGuard/TollRacket_Harl.asset (TollRacketSO),
                                 CompanyGuard/Barks_Arrival_*.asset (BarkSetSO used by the arrival sequence)
```

**Per-NPC `<NPCName>/CLAUDE.md`** is the canonical character sheet (instantiated `NPC_IDENTITY_TEMPLATE.md`): read it
before writing any dialogue, memory or behavioural asset for that NPC and keep it up to date as the character develops.
Its *Dialogue Writing Rules* extend `DIALOGUE.md` for that NPC. Defaults it does not repeat: `NPC_<NPCName>.asset`,
`Dialogues/`, `Teachings/` and `Memories/` follow the layout above, and the scene object is an instance of
`Prefabs/Entities/Humanoids/NPC_base Variant.prefab` (no dedicated prefab). Its *Asset Reference* lists only NPC-specific
rows (scene path, routine, shop, quest role, killed fact, non-default entity / prefab).

Shared dialogue used by every NPC lives in `Shared/Dialogues/` — `TheftReturn/` (`Start_TheftReturn` → `Choice_TheftReturn`
give-back / refuse with `Signal_TheftReturn_GiveBack` / `_Refuse`, referenced by `StealthConfig`; opened after the scold
line when a caught thief still carries stolen goods — `Scripts/AI/PERCEPTION.md` → Theft return). Not reachable from a memory,
so Quest Explorer may list it as unattributed.

Shared, non-NPC-specific data: `Barks/` holds `BarkSetSO` assets (menu `Game/Dialogue/Bark Set`, name
`Barks_<Purpose>`) — one-liners said out loud with a subtitle (sneak warning, theft / trespass alerts and scolds, woken
sleeper, knockout, player-relationship lines…). Which code reads which set is in the SOs that reference them
(`Data/Entities/WitnessProfile_Humanoid`, `CombatConfig` — see `Scripts/AI/PERCEPTION.md` and `Scripts/AI/RELATIONS.md`). Lines never repeat twice in a row.
Each line has a delivery (plain / shout / threat / whisper: how far it carries and how it is recorded) and a hidden id its
recordings follow: **edit, reorder or insert lines freely in the Inspector, but changing a word mutes its recording**. In YAML,
never copy an id or lower `_nextId`.

**Voice** (spec-npc-voice-system): `NPCEntity._voice` (`Data/Audio/Voices/`) is set by hand for every NPC (the sandbox ones
have none, `NpcVoiceDataTests`). It is the only link: several NPCs can share a voice, and `Tools/Audio/NPC Voices` lists them.
The tool asks a voice for the shared lines its NPCs can say and for the own lines of each NPC that keeps it, so linking another
NPC can add lines to record. `_voiceIsTemporary` = a stand-in (most named NPCs, on Wyatt or Sawyer): its own lines wait for
another voice. A linked voice without clips is silent (subtitles only): record the shared lines before linking (a voice no NPC
uses is asked for all of them), then link the NPC and record its own. `/NPC:voice <NPC>` does all of it. **Voicing an NPC's dialogues:** tick
`_voiced` (and the delivery) on its text nodes: the tool then asks its voice for them (Old Hobb, `Voice_OldMale1_Finley`, is the first). After changing a voice: `Tools/Audio/NPC Voices` → **Update VOICES.md** (tested). `_ownBarks` gives an NPC its own set for a
situation (`BarkKind`), in `<Npc>/Barks/Barks_<Folder>_<Kind>` (Warden, GangDoorman); unlisted = shared lines in its own voice.
**A bark set or voiced node inside an NPC folder becomes an own line of every NPC in that folder** (`VoiceLineCatalog`
groups by folder, not by `_ownBarks`): put a new NPC that must not inherit them in its own folder (the camp guards live in
`CampGuard/`, not `CompanyGuard/`, whose arrival-escort lines would otherwise be asked of them — `VoiceReportTests`).

**Head:** every new NPC gets a **talking head** in `NPCEntity._head` (`Data/Characters/Heads/HeadAppearance_<Name>Talking`: blinks, looks at the
player, lip sync) and a `_skinTone`. Borrow one that fits, or give a named character their own with `/characters:portrait-face` (sharper, with
Meshy credits: `/characters:meshy-head`). Never assign a head without `Talking` (still, only a source); an empty `_head` is the
default still head (some older nameless NPCs). The voice needs its mouth data (`Tools/Audio/Make Lip Sync Data`). List and recipe:
`Art/Characters/Humanoids/HEADS_SKIN.md` → *NPC talking heads*.

Every `NPC_<Name>.asset` references `WitnessProfile_Humanoid` in `_witnessProfile` (reaction to a sneaking player;
auto-assigned by `NPCEntity.Reset()` from the Create menu, **not** when created through MCP / `CreateInstance` — set
it explicitly). Swap to another `WitnessProfile_*` to make one NPC react differently; null = never reacts.

**Shunned service** (spec-faction-4-shunned-behavior): `NPCEntity._serviceFaction` (optional, a catalog faction) makes an
NPC brush the player off while that faction shuns them, without changing its combat faction (a Company storekeeper stays a
`Faction_Neutral` worker in fights). `_brushOffBarks` overrides the faction's brush-off lines (`FactionSO._brushOffBarks`,
e.g. `Barks/Barks_Company_BrushOff`). Mark the topics that must stay reachable while shunned on their start node
(`shunnedAccess`: StoryCritical / QuestInProgress + quest / FineTopic); everything else is hidden. Rules:
`Scripts/Factions/CLAUDE.md` → Shunned. Service factions so far: Rocco and Ketch serve `Faction_Gang` (story 8), and fight for it too (story 9). Fine topics (`FineTopic`): Brossard (Company, story 5)
and Rocco (gang, story 8).

Every `NPC_<Name>.asset` also references its own `KilledFact` in `_killedFact` — the **same** asset as the scene
NPC's `PersistentID` (`PersistentID.Awake` warns on a mismatch). Objects owned by the NPC (`Ownership`) become free to
take once that fact is set; a missing fact keeps them owned forever.

`NPCEntity._metFact` (`WorldFact_Met_{Folder}` in `<Npc>/Facts/`) is set by `NPCPresence` the first time the NPC's
dialogue really opens; the Glossary lists the person from then on. Each named NPC of the cast has a Glossary entry
(combat-only NPCs and nameless guards have none)
(`Data/Glossary/People/Glossary_<Folder>.asset`: group, role, a note in the hero's voice, an optional later note with its
fact). After adding an NPC, or changing its quests or its teach / shop topics, run `Tools/Glossary/Refresh Glossary`
(creates the met fact, bakes "Appears in" and the TRAINER / TRADER words): `Scripts/UI/Glossary/CLAUDE.md`.

`NPCEntity.memories` is **auto-synced** from `<NPCName>/Memories/**` by `NPCMemoriesAutoSync`
(menu fallback `Game/Dev/Sync All NPC Memories`) — never edit the list by hand; a memory saved
elsewhere belongs to no NPC (Quest Explorer V16). The auto-sync doesn't reliably fire for memories created
through MCP `execute_code` (`AssetDatabase.CreateAsset`) — afterwards run the menu and check `NPCEntity.memories`.

**Rule:** If a dedicated NPC folder does not exist, create it before placing any assets.

---

## NPCEntity flags

- `CanBeExecuted` (default true) — false protects the NPC from the player's execute stomp while unconscious
  (spec-execute-unconscious-npc). No NPC is protected yet; set it on story-critical NPCs if they must survive.

---

## Fighting tier

Every NPC here (except the `Sandbox*` dev folders) fights with a tier style from `Data/Entities/CombatStyles/`, chosen by
how it fights in its lore, not its rank (a crew boss or a gang head who is no trained fighter keeps his trade's tier) (spec-npc-fighting-tiers; what each tier does: `Scripts/AI/COMBAT.md` → Fighter tools and tiers). Set
`_combatStyle` and `_comboHitsMax` together; `_comboHitsMin` stays 1.

| Tier (`_combatStyle`) | Who | `_comboHitsMax` | NPCs |
|---|---|---|---|
| `CombatStyle_Untrained` | Workers, civilians, clerks and crew bosses | 2 | BarnWorker, BeatenWorker, CampWorker (all twenty-four), FieldHand, KitchenHand, QuarryWorker (passive, `DetectionRange` 0: they never fight today, except CampWorker `Quarry` and `Field`, who spar in the arena; the tier is ready for the arena), TentMate, TimberBoss, BlackSmith, Cook, Storekeeper, Innkeeper, Doctor, FarmReeve, QuarryOverseer, Nando (arena rung 1); WarehouseManager keeps 1 (a weak clerk) |
| `CombatStyle_Trained` | Plain guards, gang men, bandits, hunters | 3 | BarnGuard, DockGuard, GateGuard, RacketGuard, WarehouseGuard, CompanyGuard (both), CampGuard (all eleven), GangDoorman, Florian, StashOwner, LeadHunter, Bandit, Jean (arena rung 3, trainer) |
| `CombatStyle_Expert` | Veteran fighters who rule by force (Brossard) | 4 (fists; armed NPCs are clamped to 3 in code) | Warden |

`NpcFightingTierTests` fails on an NPC with no tier style or a combo above its tier: a new NPC needs one (`/NPC:create`
asks). A man between tiers gets his own style asset named `CombatStyle_<Tier>_<Who>` (the test reads the tier from the name),
not a code change.

---

## Camp cast (made by commands)

Six workers, two hunters, four guards, the innkeeper and the doctor come from one table, `Editor/NPCs/CampCast.cs` (their small talk and the storekeeper's and
the smith's: `CampCastDialogues.cs`). Order, outside Play: `Tools/NPCs/1. Bake Camp Cast Heads` →
`2. Create Camp Cast Assets` → `3. Settle Camp Cast` (scene; needs the interiors, the rebuilt canteen and a baked NavMesh).

- Each refuses before any change and names what is missing. A rerun adds and fills empty references; it never puts a value back over a hand edit.
- After the first run the assets and the scene are the truth, not the table. A man deleted by hand comes back: switch him off, or take him out of the table.
- A work spot is chosen by looking at it in Play: three of the first ones had the man inside a crop row, mining bare grass, and chopping air beside a
  door. Move the spot (and the man) in the scene **and** in the table.
- A new nameless man = a row in the table, plus his rows in the three `Assigned` tests. `CampCastTests` checks hours, bookings, faces and talk groups.

---

## NPC Identity Check

When entering any NPC subfolder, immediately check whether a `CLAUDE.md` exists inside it.
Exempt: combat-only NPCs with no dialogue (empty `memories`, no `Dialogues/`, e.g. `Bandit/`) and the non-NPC
folders `Barks/` and `Shared/`.

- **If `CLAUDE.md` is missing or does not contain an NPC identity section:** ask the user:
  > "No NPC identity found for `<NPCName>`. Would you like me to create the folder and identity
  > now using `/NPC:create`?"
  Do not proceed with dialogue or memory work until an identity exists — it is required to write
  consistent dialogue.

- **If `CLAUDE.md` exists:** read it fully before touching any dialogue or memory asset for that NPC.

The identity template is at `Assets/_Game/Data/NPCs/NPC_IDENTITY_TEMPLATE.md`.
Use `/NPC:create` to scaffold a new NPC folder with identity in one step.

---

## Creating a New NPC

Use the command `/NPC:create` — it handles the full scaffold interactively:
1. Asks for the NPC name
2. Creates `<NPCName>/` folder
3. Creates `NPC_<NPCName>.asset` (type: `Game/NPC/NPC Data`)
4. Walks through `NPC_IDENTITY_TEMPLATE.md` fields and creates `<NPCName>/CLAUDE.md` with the filled identity; asks for the talking head and
   skin tone
5. Creates `Dialogues/` and `Memories/` subfolders

Manual path (if not using the command):
1. Create `<NPCName>/` folder under `Assets/_Game/Data/NPCs/`
2. Create `NPC_<NPCName>.asset` inside it, with its voice, talking head and skin tone (above)
3. Copy `NPC_IDENTITY_TEMPLATE.md`, fill all fields, save as `<NPCName>/CLAUDE.md`
4. Create `Dialogues/` and `Memories/` subfolders

---

## Before Working on Dialogues

Read **`DIALOGUE.md`** in this folder. It describes:
- Writing rules: **no em-dashes in dialogue text**, and the greeting-opener pattern most NPCs start with
- `StartDialogueNode`, `TextDialogueNode`, `ChoiceDialogueNode` usage
- Text length limits and chaining rules
- Naming conventions and folder layout
- Shop topics (`ShopDialogueNode`, scene-instance stock, topic-level visibility) — author them with
  `/NPC:shop-dialogue`

---

## Before Working on Teaching Dialogue Chains

If the dialogue chain contains (or will contain) a **`TeachChoiceDialogueNode`**, read
**`TEACHING.md`** in this folder **instead of — or in addition to — `DIALOGUE.md`**. It describes:
- `TeachChoiceDialogueNode` and `TeachChoiceOption` fields
- The `Teachings/` subfolder rule (teaching chains must **not** live in `Dialogues/`)
- Choice button label format: `<SkillName>` / `+N <StatName>` — no costs in the text (game UI renders those)
- Full authoring checklist for teaching chains

---

## Before Working on Memories

Read **`MEMORIES.md`** in this folder. It describes:
- `NPCMemoryEntrySO` fields and activation logic
- How memories gate dialogue topics and choices
- The `Memories/` subfolder convention
