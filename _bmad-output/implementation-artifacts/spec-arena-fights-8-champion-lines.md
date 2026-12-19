---
title: 'Arena fights 8 — the camp acknowledges the champion'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: 'f205910c'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md'
  - '{project-root}/Assets/_Game/Data/NPCs/MEMORIES.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Beating Cassius ends the arena chain, but nobody in the camp notices: the player has won the pit's title and the world says nothing (SPEC-arena-fights CAP-10).

**Approach:** Data only. Three camp NPCs get a one-shot topic about the new champion, unlocked by `WorldFact_Arena_Won_Cassius` (user, 2026-12-19): **Old Hobb** (TentMate), **Aldric** (Cook) and **Jean**. Each topic plays once and disappears (its start node's `DialogueFact` invalidates its memory).

## Boundaries & Constraints

**Always:** dialogue through `/NPC:dialogue`, in each man's voice from his `CLAUDE.md` (Hobb practical and kind through advice; Aldric hospitable, answers with questions; Jean curt, fighting words). No em-dashes, ≤ 300 characters per node, men only in the camp. Aldric's topic also needs `DialogueFact_Cook_Intro_Done`, like all his other topics. Hobb's new text nodes are ticked `_voiced` (his dialogues are all voiced, `VoiceReportTests`). Nodes get their `_id` = asset GUID.

**Ask First:** recording Hobb's new line with ElevenLabs (spends credits); until then it plays as a subtitle.

**Never:** any code change; any other world change (no standing, reward, item, routine or quest); lines when Cassius died instead of losing (the chain ends without a champion); barks or talk openers; touching Silas, Ebb, Gorm or Cassius.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Champion | `WorldFact_Arena_Won_Cassius` true | Hobb, Aldric and Jean each list the champion topic | — |
| Heard | Topic played to its end | Its `DialogueFact` set; the topic is gone for good (saved) | Escape before the end → stays listed |
| Before the win | Cassius not beaten (or killed) | No champion topic anywhere | — |
| Aldric not met | Champion, Aldric's intro not heard | Only the intro is listed; the champion topic shows after it | — |

</frozen-after-approval>

## Code Map

- `Data/NPCs/Jean/Dialogues/Respect/`, `Memories/Mem_Jean_Respect.asset` -- the one-shot pattern to copy (start node `dialogueFact` = memory invalidation)
- `Data/Facts/DialogueFact_*.asset` -- where dialogue facts live
- `Data/Arena/WorldFact_Arena_Won_Cassius.asset` -- the unlock
- `Data/NPCs/Cook/Facts` or `Data/Facts/DialogueFact_Cook_Intro_Done` -- Aldric's extra unlock
- `Tests/EditMode/ArenaLadderDataTests.cs` -- pattern for shipped-data tests (`Names(...)` helper)
- `Tests/EditMode/VoiceReportTests.cs:483` -- every Hobb text node must be voiced

## Tasks & Acceptance

**Execution:**
- [x] `Data/NPCs/{TentMate,Cook,Jean}/Dialogues/Champion/` -- `Start_<NPC>_Champion` ("I beat Cassius in the pit." or a variant fitting the NPC) → one or two `Text_<NPC>_Champion` nodes; `dialogueFact` = new `Data/Facts/DialogueFact_<NPC>_Champion` -- via `/NPC:dialogue`
- [x] `Data/NPCs/{TentMate,Cook,Jean}/Memories/Mem_<NPC>_Champion.asset` -- unlock `WorldFact_Arena_Won_Cassius` (+ `DialogueFact_Cook_Intro_Done` for Aldric), invalidated by its `DialogueFact`; run `Game/Dev/Sync All NPC Memories` and check each `NPCEntity.memories`
- [x] `Tests/EditMode/ArenaChampionLinesTests.cs` (new) -- at least three NPC memories unlocked by the Cassius won fact; each one-shot (start `dialogueFact` in its invalidation), its chain ends, texts ≤ 300, no em-dash; Aldric's needs his intro fact
- [x] `Tests/EditMode/ArenaTrainerJeanDataTests.cs` -- Jean now owns `Mem_Jean_Champion` too
- [x] Docs -- the three NPC `CLAUDE.md` Asset Reference rows, `Scripts/World/Arena/CLAUDE.md` (champion lines), SPEC Decisions (who and how, user 2026-12-19)

**Acceptance Criteria:**
- Given a save where Cassius was just beaten, when the player talks to Hobb, Aldric (intro heard) and Jean, then each offers the champion topic once and never again after hearing it.
- Given the EditMode suite and `quest_report` audit, then all tests pass, the console has no `error CS`, and the three NPCs show no new issue.

## Spec Change Log

- 2026-12-19, after done (user): "Add for Cassius and Gorm, and for Ebb a different line depending on whether the player gave
  him money or not." This lifts the frozen Never on touching Ebb, Gorm and Cassius. Gorm and Cassius got one topic each,
  Ebb two (`_Repaid` / `_ToldOff`, one shared heard-fact, none while his plea is unanswered); tests and docs follow. KEEP:
  same one-shot pattern, text only.

## Design Notes

A one-shot topic rather than a talk opener (user's choice): the player picks it, the NPC answers. Lines should fit what each man knows: Hobb gives practical advice (the Kingpin's men will remember the face), Aldric heard it in the canteen and turns it into a question, Jean saw the fight and says what won it.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode (`ArenaChampionLinesTests`, `ArenaLadderDataTests`, `VoiceReportTests`, `NpcVoiceDataTests`) -- pass; `read_console` free of `error CS`
- MCP `quest_report` audit -- no new issue on TentMate, Cook, Jean

**Manual checks:**
- Play: dev-set `WorldFact_Arena_Won_Cassius`, talk to the three men, hear each line once.

## Suggested Review Order

**What the camp says**

- Entry point: the rule and its limits (who speaks, when, a dead Cassius).
  [`CLAUDE.md:90`](../../Assets/_Game/Scripts/World/Arena/CLAUDE.md#L90)

- Jean: what won the fight, one hard point; gated after his first-win Respect line (review fix).
  [`Text_Jean_Champion.asset:15`](../../Assets/_Game/Data/NPCs/Jean/Dialogues/Champion/Text_Jean_Champion.asset#L15)
  [`Mem_Jean_Champion.asset:15`](../../Assets/_Game/Data/NPCs/Jean/Memories/Mem_Jean_Champion.asset#L15)

- Hobb: practical advice, no time words so it holds days later (review fix); voiced, unrecorded.
  [`Text_TentMate_Champion.asset:15`](../../Assets/_Game/Data/NPCs/TentMate/Dialogues/Champion/Text_TentMate_Champion.asset#L15)

- Aldric: canteen gossip turned into a question; needs his intro like all his topics.
  [`Text_Cook_Champion.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Dialogues/Champion/Text_Cook_Champion.asset#L15)
  [`Mem_Cook_Champion.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Champion.asset#L15)

- One-shot: the start node's fact closes its own memory.
  [`Start_TentMate_Champion.asset:21`](../../Assets/_Game/Data/NPCs/TentMate/Dialogues/Champion/Start_TentMate_Champion.asset#L21)

**Tests and docs**

- At least three distinct NPCs own a champion memory (review fix: counts owners, not assets).
  [`ArenaChampionLinesTests.cs:34`](../../Assets/Tests/EditMode/ArenaChampionLinesTests.cs#L34)

- Gates, one-shot fact name, chain end, writing rules and node ids.
  [`ArenaChampionLinesTests.cs:44`](../../Assets/Tests/EditMode/ArenaChampionLinesTests.cs#L44)
  [`ArenaChampionLinesTests.cs:80`](../../Assets/Tests/EditMode/ArenaChampionLinesTests.cs#L80)

- Jean's memory list now includes the champion topic.
  [`ArenaTrainerJeanDataTests.cs:112`](../../Assets/Tests/EditMode/ArenaTrainerJeanDataTests.cs#L112)

- Hobb's sheet notes the unrecorded line.
  [`CLAUDE.md:68`](../../Assets/_Game/Data/NPCs/TentMate/CLAUDE.md#L68)
