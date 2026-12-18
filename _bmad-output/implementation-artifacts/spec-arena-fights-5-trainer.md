---
title: 'Arena fights 5 — the Arena Fighter as trainer'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: '7064cea9'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/fighters.md'
  - '{project-root}/Assets/_Game/Data/NPCs/TEACHING.md'
  - '{project-root}/Assets/_Game/Data/Skills/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Kick and both Fistfighting tiers exist, but only the Sandbox Trainer teaches them. No one in the camp can teach them, and the Arena Fighter does not exist yet (SPEC-arena-fights CAP-3).

**Approach:** Create the Arena Fighter, **Jean**, as a new NPC near the pit (`NPC:create`), with one teaching topic (`NPC:teach-dialogue`). It sells the Kick, Fistfighting Beginner, Fistfighting Expert and Strength training, and opens only once the player has won his first arena fight (`WorldFact_Arena_Won_Ebb`). Before that, Jean brushes him off. User decisions 2026-12-18:
- Name Jean; faction Neutral.
- Kick 50 g, Beginner 50 g, Expert 120 g. LP comes from the skills.
- +1 / +5 Strength on the default curve, capped at 40.
- Every choice is gated on the first win, Strength included.
- He stands at the fighters' bench by day and beside the pit at night (no bed).
- Temporary pool voice, an existing talking head, the Trained combat style. His fight stats are placeholders until story 6.

## Boundaries & Constraints

**Always:**
- All data, no new code: nothing about Jean in scripts.
- Choice labels carry no costs.
- Confirm and at-cap nodes loop back to the teach choice.
- The Strength cap applies to the base stat (existing rule).
- Jean's lines are cold and minimal ("Arena Fighter" voice in `narrative-design.md`), and no line puts a woman in the camp. His wife is in the Kingdom, and a line may say so.
- Scene edits go through Unity, not raw YAML.

**Ask First:**
- ElevenLabs voice recordings.
- A bed or building for Jean.
- Moving FightPit pieces or changing other NPCs' routines.

**Never:**
- Jean's fight on the ladder, the ladder itself, quests, and skipping a dead man (story 6).
- His companion role and debt quest.
- New skills, or changes to skill LP, requirements or effects.
- Code changes to teaching.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Before the first win | `Won_Ebb` false, talk to Jean | Only the cold greeting / brush-off; no teach topic | — |
| After the win | `Won_Ebb` true | Teach topic offered; the greeting changes to a curt, respectful line | — |
| Buy Kick | ≥ 50 g, ≥ 10 LP | Kick learned, 50 g and 10 LP spent, back to the menu, Kick row gone | Poor → row unavailable (existing) |
| Expert before Beginner | Beginner not learned | Expert row unavailable, missing skill named (existing) | — |
| Expert, STR < 30 | Beginner learned | Row unavailable, stat requirement shown (existing) | — |
| Strength +5 at base 38 | Default curve | Row reads "only +2", sells 2 points | — |
| Strength at cap | Base STR 40 | At-cap line, nothing spent, back to the menu | — |

</frozen-after-approval>

## Code Map

- `Data/NPCs/Ebb/` -- template for a recent `NPC:create` worker (Neutral faction, Untrained style, temporary voice, existing head)
- `Data/NPCs/BlackSmith/Teachings/Training/` -- template for a skill + capped Strength teach chain
- `Data/NPCs/Cook/Teachings/Teach/` -- tiered skill prices (50 / 120)
- `Data/Skills/Combat/Skill_Kick|Skill_Fistfighting_Beginner|_Expert` -- the skills sold
- `Data/Arena/WorldFact_Arena_Won_Ebb` -- the gate
- `Data/Entities/CombatStyles/CombatStyle_Trained` -- Jean's tier
- `Scenes/StartingTown.unity` -- `Area1_Blockout/FightPit` (fighters' bench, `NpcRoutineSpots`), `NPCs/Workers`
- `Tests/EditMode/ArenaFightEbbDataTests.cs` -- pattern for a data test on real assets

## Tasks & Acceptance

**Execution:**
- [x] `/NPC:create` Jean -- `Data/NPCs/Jean/`, Neutral, Trained style, placeholder rung-3 stats above Ebb's, temporary pool voice, existing talking head and skin tone
- [x] `/NPC:dialogue` Jean -- greeting before the win (cold brush-off: win a fight first), invalidated by `Won_Ebb`; greeting after the win (curt respect)
- [x] `/NPC:teach-dialogue` Jean -- `Teachings/Train/`: topic memory unlocked by `Won_Ebb`; choices Kick 50, Fistfighting Beginner 50, Fistfighting Expert 120, +1 Strength and +5 Strength (limit 40, default curve); Confirm + AtCap loop back
- [x] `StartingTown.unity` -- Jean under `NPCs/Workers`; Stand spot at the fighters' bench 06–23 (`Bench`), night Stand spot beside the pit 23–06, both under `NpcRoutineSpots`, clear of Ebb's and Silas's spots
- [x] `Tests/EditMode/ArenaTrainerJeanDataTests.cs` -- prices, skills, Strength points / cap / deny node, loop-backs, teach memory gated on `Won_Ebb`, greeting invalidated by it, all memories in `NPC_Jean.memories`
- [x] Docs -- `Data/Skills/CLAUDE.md` (Jean teaches Kick and Fistfighting), `Scripts/AI/NPC/CLAUDE.md` arena cast, `FightPit/CLAUDE.md` spots, SPEC Decisions (name, prices, Strength), `fighters.md` (Jean = the Arena Fighter), `_bmad-output/balance.md` skill table

**Acceptance Criteria:**
- Given a new game, when the player talks to Jean, then he has no teach topic; after beating Ebb, he offers all five rows with their gold and LP shown by the UI.
- Given the EditMode suite, then every test passes and the console has no `error CS`; Quest Explorer validation shows no new issue for Jean.

## Design Notes

The gate is Ebb's won fact because Ebb is the only rung today. Story 6, which adds rungs and the dead-man skip, must widen the gate so that a player whose Ebb died still reaches the trainer after his first win. This goes to `deferred-work.md`. Skill rows rely on the existing auto-hide of learned skills, so no per-skill gate memories are needed. Review: the Train topic also waits for the one-shot Respect topic (`DialogueFact_Jean_Respect`), so Jean's offer to teach always comes before the lessons.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all pass; `read_console` free of `error CS`
- MCP `quest_report` (validator) -- no new issue on Jean

**Manual checks:**
- Play StartingTown: Jean at the bench brushes the player off; set `WorldFact_Arena_Won_Ebb` (dev), then buy Kick and +5 Strength and check gold, LP and the at-cap line.

## Suggested Review Order

**The gate: when Jean teaches**

- Entry point: Train opens on the first win and after his one-shot Respect line.
  [`Mem_Jean_Train.asset:15`](../../Assets/_Game/Data/NPCs/Jean/Memories/Mem_Jean_Train.asset#L15)

- Respect: unlocked by the win, closed by its own fact (key `Dialogue.Played.Jean_Respect`).
  [`Mem_Jean_Respect.asset:15`](../../Assets/_Game/Data/NPCs/Jean/Memories/Mem_Jean_Respect.asset#L15)

- The brush-off greeting closes on the same win fact.
  [`Mem_Jean_Greeting.asset:15`](../../Assets/_Game/Data/NPCs/Jean/Memories/Mem_Jean_Greeting.asset#L15)

**What he sells**

- Kick 50, Beginner 50, Expert 120; skill LP from the skills; confirm loops back.
  [`TeachChoice_Jean_Train.asset:21`](../../Assets/_Game/Data/NPCs/Jean/Teachings/Train/TeachChoice_Jean_Train.asset#L21)

- +1 / +5 Strength: default curve, cap 40, at-cap line loops back.
  [`TeachChoice_Jean_Train.asset:102`](../../Assets/_Game/Data/NPCs/Jean/Teachings/Train/TeachChoice_Jean_Train.asset#L102)

**Who he is**

- NPC data: Neutral, Trained, placeholder rung-3 stats, borrowed head and pool voice.
  [`NPC_Jean.asset:15`](../../Assets/_Game/Data/NPCs/Jean/NPC_Jean.asset#L15)

- Character sheet and dialogue rules: cold, curt, wife in the Kingdom.
  [`CLAUDE.md:1`](../../Assets/_Game/Data/NPCs/Jean/CLAUDE.md#L1)

- Lines, shortened in review to his voice and freed of Ebb's name.
  [`Text_Jean_Respect.asset:15`](../../Assets/_Game/Data/NPCs/Jean/Dialogues/Respect/Text_Jean_Respect.asset#L15)

- Scene: two Stand spots, bench by day, crowd's fire by night.
  [`StartingTown.unity:531776`](../../Assets/_Game/Scenes/StartingTown.unity#L531776)

**Tests and docs**

- Data test on the real assets: gate, prices, cap, loop-backs, memories, killed fact.
  [`ArenaTrainerJeanDataTests.cs:35`](../../Assets/Tests/EditMode/ArenaTrainerJeanDataTests.cs#L35)

- Skills doc now names their teacher.
  [`Data/Skills/CLAUDE.md:32`](../../Assets/_Game/Data/Skills/CLAUDE.md#L32)

- The gate widening is left to story 6, with today's lock case.
  [`deferred-work.md`](deferred-work.md)
