---
title: 'Company hunting camp: the place, Corvin Ash and his two men, two quests'
type: 'feature'
created: '2026-12-26'
status: 'done'
baseline_commit: '1ce25d4a'
context:
  - '{project-root}/Assets/_Game/Prefabs/World/HuntingCamp/CLAUDE.md'
  - '{project-root}/docs/World/Quests/SnareLine.md'
  - '{project-root}/docs/World/Quests/ShoreRats.md'
---

## Intent

**Problem:** The hunting camp was graybox with one man standing by its fire all day, with a borrowed face and nothing to ask for.

**Approach:** The camp as a generated prefab in movable pieces; Corvin Ash with his own face, hunter's clothes, a bow and a day; two nameless hunters
who skin game and make arrows; two small quests (snares, then rats: `spec-giant-rat-monster`).

## Decisions (user, 2026-12-26)

- Rats on the north lake shore. Corvin plus two hunters. A new hunter outfit. No pause for approval during the build.
- Tripo credits allowed for models and concept images: 240 spent.

## What was added to shared systems

- **Dialogue choices can take several of an item:** `ChoiceOption.requiredCount` (0 and 1 = one, as before), all or nothing.
- **`SnareCheck`:** a snare the player looks at once (`Scripts/World/FACT_OBJECTS.md`).
- **`CampCast` `Member.Wears`:** a cast man's own clothes in place of his group's kit.
- `Area1OldBeeches` leaves out the snares that stand under `/Quests/SnareLine`.

## Verification

EditMode 4,924 / 4,924 (2026-12-26); `quest_report`: both quests without an issue. Play, through `DialogueWalk` and direct calls: both quests start to end,
the hidden answers, the stake holes topic, rats killed early; the three men at work at 08:00 and asleep at 23:00; camp seen by day and night.
Not checked: real key presses, a save and load in the middle of a quest, frame time.

## Known limits

- The new lines have no voice (recording costs ElevenLabs credits: ask first).
- Corvin carries only his bow and falls back to his fists in melee.
