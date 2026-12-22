---
title: 'Dialogue choice that starts a brawl'
type: 'feature'
created: '2026-12-22'
status: 'done'
route: 'one-shot'
context: ['{project-root}/docs/World/Quests/WolvesAtTheFarm.md']
---

# Dialogue choice that starts a brawl

## Intent

**Problem:** `WolvesAtTheFarm` lets the player tell Reeve Pell he deserves his face bashed in, and hit him. Only the toll gates,
the arena and the theft return turn a dialogue answer into a fight, each inside its own rules (ring, ladder, toll, stolen goods).

**Approach:** `DialogueBrawl`, a small component on any NPC: hears one `DialogueSignalSO` from his own conversation, waits for
the dialogue to close, calls the existing `EntityBrain.StartBrawl` (fists and solo by default, as the arena does). Outcome,
looting and saving are the ordinary ones. The arena, toll and theft code are unchanged. Pell's wiring belongs to
`/quests:implement WolvesAtTheFarm`.

## Checked

EditMode suite 4,321 / 4,321. In Play (StartingTown, After Arrival) with a temporary dialogue on Pell: he attacked one frame after
the dialogue closed, fists and solo, and knocked the player out (alive, then looted). Venn, 12 m away with the same signal on
his own `DialogueBrawl`, didn't react. Not played: the player winning, and saving during this fight.

## Suggested Review Order

- Waits for the close, then starts, drops or warns: the whole behaviour.
  [`DialogueBrawl.cs:70`](../../Assets/_Game/Scripts/AI/NPC/DialogueBrawl.cs#L70)

- Hears the signal while the conversation is still staged.
  [`DialogueBrawl.cs:62`](../../Assets/_Game/Scripts/AI/NPC/DialogueBrawl.cs#L62)

- Matched by speaker, so NPCs sharing a name or signal stay out.
  [`DialogueBrawl.cs:86`](../../Assets/_Game/Scripts/AI/NPC/DialogueBrawl.cs#L86)

- Combat already on is left alone, never turned into a solo fist fight.
  [`DialogueBrawl.cs:93`](../../Assets/_Game/Scripts/AI/NPC/DialogueBrawl.cs#L93)

- An NPC that can't fight is reported at load, not after the pick.
  [`DialogueBrawl.cs:44`](../../Assets/_Game/Scripts/AI/NPC/DialogueBrawl.cs#L44)

- Tests: signal ownership and start timing.
  [`DialogueBrawlTests.cs:41`](../../Assets/Tests/EditMode/DialogueBrawlTests.cs#L41)
