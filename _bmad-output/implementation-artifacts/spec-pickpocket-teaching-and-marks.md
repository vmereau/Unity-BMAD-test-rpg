---
title: 'Pickpocketing part 3: Aldric teaches it, first marks in StartingTown, worker trinkets'
type: 'feature'
created: '2026-12-01'
status: 'done'
baseline_commit: '2d1f3185'
context:
  - '{project-root}/_bmad-output/forge/pickpocket-npcs/forged-idea.md'
  - '{project-root}/Assets/_Game/Data/NPCs/TEACHING.md'
  - '{project-root}/Assets/_Game/Data/NPCs/Cook/CLAUDE.md'
  - '{project-root}/.claude/rules/meshy-mcp.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parts 1–2 shipped pickpocketing and its quest-note consequences, but nobody teaches the skill, no NPC has marked pockets, and ordinary workers carry only a purse, so a Beginner has nothing to lift but coins.

**Approach:** Part 3 of 3. Aldric adds both pickpocket tiers to his existing teaching list (no extra unlock; Valentin designs the intro quest later). Ketch's two keys and a new copy of Edwy's tunnel key become Heavy pocket items, each with a SmugglersTunnel note. The five ordinary workers carry food, Tam a lockpick, plus three new Meshy-made trinkets to sell, all Light. The four shop purses drop from 500 to believable amounts.

## Boundaries & Constraints

**Always:**
- **Teaching (edit, `/NPC:teach-dialogue` rules):** Aldric's one topic becomes "What can you teach me?". New intro: "Locks and pockets, they both have a language. Once you hear it, you never forget it. Now, which would you like to learn?" `TeachChoice` gets Beginner Pickpocketing (50 g) and Expert Pickpocketing (120 g) after the lockpicking rows. LP comes from the skill assets. Gate memories `Mem_Cook_Pickpocket_Beginner` (hidden once learned) and `Mem_Cook_Pickpocket_Expert` (needs Beginner, hidden once learned) use new `SkillFact_BeginnerPickpocket_Learned` / `_ExpertPickpocket_Learned` in `Data/Player/`. The confirm lines loop back to the choice list:
  - Beginner: "Good. Keep the warm smile; it does half the work. Practise on sleepers first, and never on my guests. Agreed?"
  - Expert: "Now you'll reach the bottom of a pocket before its owner feels the top. Keys, letters, the things people really keep. Careful whose you take, hm?"
- **Marks** (`PickpocketPockets` on the StartingTown scene instances):
  - Ketch: `Key_GangTunnel` and `Key_GangBasement`, both Heavy.
  - Edwy: a new `Key_GangTunnel` ×1 in his inventory, Heavy. The `GateGuardChest` copy and its `ContainerTakeFact` stay.
- **Notes** in `Quest_SmugglersTunnel.notes`, each reading an `NpcLacksItemFact`:
  - Ketch + basement key: "Ketch no longer has his key to the hidden door. While it stays locked, he can't get down to the count at two." (Valentin, review: option A)
  - Ketch + tunnel key: "Ketch no longer has his tunnel key. He won't be using the tunnel."
  - Edwy + tunnel key: "Edwy Marl no longer carries the gang key he kept on him. A man who only watches the road had no use for it."
- **Ketch's outcome (Valentin: option a):** without his basement key he stops where his path ends. No code makes the meeting happen anyway. The audit (`quest_report audit`) and the Quest Explorer validator must show no new issue and no V26.
- **Workers' pockets** (all Light, items added to `_startingItems`; the purses stay as they are):

  | Worker | Food | Other |
  |---|---|---|
  | QuarryWorker | `Item_SaltPork` ×1 | Copper Ring |
  | Tam (BeatenWorker) | `Item_Bread` ×1 | `Item_Lockpick` ×1 |
  | Pim (FieldHand) | `Item_Apple` ×2 | Whittled Figure |
  | Gerrit (BarnWorker) | `Item_Bread` ×1 | Bone Dice |
  | Hobb (TentMate) | `Item_Apple` ×1 | Whittled Figure |
- **Trinkets** (`/items:create`, plain `ItemSO`, stack 10):

  | Item | Buy / sell | Size |
  |---|---|---|
  | `Item_CopperRing` | 40 / 10 | 0.03 m |
  | `Item_BoneDice` | 24 / 6 | 0.03 m |
  | `Item_WhittledFigure` | 16 / 4 | 0.08 m |

  Each one: Meshy icon (`text_to_image` nano-banana-pro, the `Art/UI/Items` template, 9 credits), an upright flat-lit front view (`image_to_image`, 9), then `image_to_3d` meshy-t2 + meshy-n1 at 2K and ~3000 polys (15). That is 33 credits per trinket, **99 in all, capped at 130**.
- **Purses:** Storekeeper 200, Blacksmith 150, Cook 120, KitchenHand 40.

**Ask First:** show the three icons before any 3D spend; any Meshy spend past 130 credits; any code change to the meeting or routine.

**Never:** `generate_image` / OpenRouter; a refill or second wallet; moving the chest key; touching the TMP fallback asset or `Assets/_Recovery/`; an introduction quest (Valentin, later).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Learn | DEX ≥ 15, 10 LP, 50 g, talk to Aldric | Beginner row shown, learned, row hidden, Expert row shown | Missing LP / gold: existing teach refusal |
| Beginner on a worker | Gerrit standing | coins + bread + dice reachable | — |
| Beginner on Ketch | only Heavy items + purse | coins only | — |
| Expert on Ketch | take the basement key | note shows when the log opens (quest started); at 02:00 Ketch stops short of the basement | partial-path warning logged once |
| Edwy's key taken | Expert | his note shows; the chest key and its evidence line still work | — |

</frozen-after-approval>

## Code Map

- `Data/NPCs/Cook/Teachings/Teach/*` (was `Lockpicking/`), `Memories/Mem_Cook_Teach`, `Mem_Cook_Lockpicking_*`, `Mem_Cook_Pickpocket_*` -- the topic, gates and lines
- `Data/Player/SkillFact_*Lockpicking_Learned.asset` -- SkillFact pattern
- `Data/Skills/Pickpocketing/*` -- the two skills (DEX 15 / 30, LP 10 / 15)
- `Scripts/World/PickpocketPockets.cs` -- `_items` (`item`, `depth`)
- `ScriptableObjects/Facts/NpcLacksItemFact.cs`, `Data/Facts/CLAUDE.md` -- the fact and its naming
- `ScriptableObjects/Quest/QuestSO.cs` `notes`; `Data/Quests/` Quest_SmugglersTunnel
- `Scenes/StartingTown.unity` -- scene instances, `InventorySystem._startingItems`, `GoldSystem._startingGold`
- `Editor/Items/ItemAssetBuilder.cs` -- trinket builder
- `Scripts/AI/EntityBrain.cs:685` -- a routine spot that can only partly be reached: the NPC stops there and a warning is logged once

## Tasks & Acceptance

**Execution:**
- [x] `Data/NPCs/Cook/...` + `Data/Player/` -- the SkillFacts, gate memories, confirm texts and TeachChoice rows; rename the topic assets `*_Lockpicking` → `*_Teach` (`AssetDatabase.RenameAsset`, keeps the GUIDs); edit the Start and intro texts -- one teaching list
- [x] Meshy: 3 icons → show Valentin → upright views → 3D (FBX) in a scratchpad folder → `/items:create` for each -- the trinkets
- [x] `StartingTown.unity` -- the pockets, inventories and purses above (through `execute_code` + `SerializedObject`, then save the scene) -- the marks
- [x] `Data/Facts/` 3 × `NpcLacksItemFact` + `Quest_SmugglersTunnel.notes` -- handled outcomes
- [x] Docs -- `Cook/CLAUDE.md` (teaching row), `GangDoorman` and `GateGuard` `CLAUDE.md` (pockets, notes), `docs/World/Quests/SmugglersTunnel.md` (notes, Edwy's copy), `Scripts/World/INTERACTION.md` pickpocket content line (the new purse figures live there and in `Scenes/STARTING_TOWN.md` → Pickpocket marks; the done part 1 spec is left as written)
- [x] `quest_report audit` + validator; EditMode tests

**Acceptance Criteria:**
- Given Aldric, when the topic opens, then lockpicking and pickpocketing rows show according to the learned skills.
- Given the audit, then the "Pickpocket consequences" section lists the 3 Heavy entries as handled, and no new error or warning appears.
- Given a play test, then: learn from Aldric, Beginner takes coins + Light from a worker, Expert takes Edwy's key and Ketch's keys, and the notes appear.

## Spec Change Log

- **2026-12-01, implementation (human decisions):**
  - **Trinkets:** Valentin rejected the Copper Ring (jewellery makes no sense in a work camp) and took Clay Pipe (30 / 8),
    Bone Comb (20 / 5) and Tin Whistle (24 / 6) instead, with Bone Dice and Whittled Figure: five trinkets, one per worker
    (QuarryWorker pipe, Tam comb, Pim figure, Gerrit dice, Hobb whistle). The Meshy cap was raised to 190 (174 spent).
  - **Trinket category (new):** `ItemSO.isTrinket`, detail category "Trinket", Misc filter tab, `OnValidate` warning on
    conflicting flags, tests in `ItemDetailFormatterTests` / `ItemFilterRulesTests`.
  - **"Nothing red":** the audit's one Error (V3, `WorldFact_Arrival_Done` "never set") was a false positive, because
    `ArrivalSequenceSO.completedFact` wasn't indexed. `QuestIndexCollector` now indexes it (`FactLinkSource.StorySequence`,
    tag `[Story]`), with a test. The audit now shows 0 errors.
  - **Meeting radius (play test):** a Ketch without his basement key stops behind the nets, 2.6 m (flat) from
    `Spot_SmugglingMeeting`, inside `MeetingTrigger`'s 3 m NearSpot radius, so the meeting still counted. The radius is
    now 1.8 m (Dock Guard 0.8 m, a keyed Ketch at the spot). KEEP: the radius must stay below 2.6 m.
  - **Play-test method:** simulated key presses don't reach an unfocused Game view, so each attempt was started through
    the real `OnPickpocketRequested` path and resolved in the same frame with the component's own `Take`. The timing
    is covered by `PickpocketRulesTests`.

- **2026-12-01, review (3 reviewers):**
  - **Intent gap, Valentin chose A:** a hidden door the player leaves unlocked stays unlocked, because NPCs only relock
    doors they found locked. A keyless Ketch then walks in and the meeting happens. The basement-key note now reads
    "Ketch no longer has his key to the hidden door. While it stays locked, he can't get down to the count at two."
    This replaces the frozen text, and also covers a note added after the meeting was already seen.
  - **Patches:** `Data/Skills/CLAUDE.md` names Aldric as the teacher; `Cook/CLAUDE.md` explains why the per-row confirm
    texts keep their skill names.
  - **Deferred:** shop purse emptied for good by one pickpocket.
  - **Accepted:**
    - Aldric's teach topic now shows after Shop (memories sync by name).
    - Edwy can use the tunnel only if the player leaves both the cellar door and the hidden door unlocked.
    - An old save shows Edwy's note at once (his saved inventory has no key copy).
  - **Rejected:** the collector-level test for the story setter; "Agreed?"; the TMP asset (not touched, kept out of
    the commit).

## Design Notes

Edwy gets a copy rather than the chest key, so the "gang key in the chest" evidence route survives. He holds a tunnel key but can't reach either tunnel door: the cellar and the hidden door need other keys. V26 still flags the key (any key to a door with a `DoorNavLink`), hence his note.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all green
- MCP `quest_report audit` -- no new issues; pocket section all handled

**Manual checks:**
- Play StartingTown through MCP: give DEX / LP / gold, learn both tiers from Aldric, pickpocket Gerrit (Beginner), Edwy and Ketch (Expert), open the quest log with SmugglersTunnel started; screenshots to Valentin.

## Suggested Review Order

**Teaching (entry point)**

- Aldric's single list: lockpicking rows, then the two pickpocket rows with their gates and confirms.
  [`TeachChoice_Cook_Teach.asset:55`](../../Assets/_Game/Data/NPCs/Cook/Teachings/Teach/TeachChoice_Cook_Teach.asset#L55)

- Expert row: needs Beginner learned, hidden once Expert is.
  [`Mem_Cook_Pickpocket_Expert.asset:17`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Pickpocket_Expert.asset#L17)

- Character sheet row: topic, prices, gates, naming.
  [`CLAUDE.md:64`](../../Assets/_Game/Data/NPCs/Cook/CLAUDE.md#L64)

**Marks and consequences**

- Who carries what (Light / Heavy), purses, shop purses.
  [`STARTING_TOWN.md:740`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L740)

- Three notes on `NpcLacksItemFact`s, Ketch's reworded to stay true with an unlocked door.
  [`Quest_SmugglersTunnel.asset:74`](../../Assets/_Game/Data/Quests/SmugglersTunnel/Quest_SmugglersTunnel.asset#L74)

- Meeting radius 1.8 m: a keyless Ketch stopping behind the nets no longer counts.
  [`StartingTown.unity:7124`](../../Assets/_Game/Scenes/StartingTown.unity#L7124)

- Design-doc record of the marks, notes and the unlocked-door caveat.
  [`SmugglersTunnel.md:88`](../../docs/World/Quests/SmugglersTunnel.md#L88)

**Trinket category**

- New flag: sold, never used.
  [`ItemSO.cs:29`](../../Assets/_Game/ScriptableObjects/Items/ItemSO.cs#L29)

- "Trinket" detail category after ingredient / material, before class rules.
  [`ItemDetailFormatter.cs:74`](../../Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs#L74)

- Same precedence in the filter tab: Misc.
  [`ItemFilter.cs:35`](../../Assets/_Game/Scripts/UI/Inventory/ItemFilter.cs#L35)

- Warning on conflicting flags.
  [`ItemSO.cs:45`](../../Assets/_Game/ScriptableObjects/Items/ItemSO.cs#L45)

**Quest Explorer: the false V3**

- Arrival sequence data indexed as the setter of its completion fact.
  [`QuestIndexCollector.cs:110`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L110)

- New source value and its `[Story]` tag.
  [`QuestIndexTypes.cs:59`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexTypes.cs#L59)
  [`QuestDetailView.cs:780`](../../Assets/_Game/Editor/QuestExplorer/QuestDetailView.cs#L780)

**Tests**

- Trinket category and precedence.
  [`ItemDetailFormatterTests.cs:241`](../../Assets/Tests/EditMode/ItemDetailFormatterTests.cs#L241)
  [`ItemFilterRulesTests.cs:87`](../../Assets/Tests/EditMode/ItemFilterRulesTests.cs#L87)

- Story-sequence setter clears V3.
  [`QuestValidatorTests.cs:141`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L141)
