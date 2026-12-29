---
description: Design a creature with the user (job, question, warning, attacks, home, placement) and save its sheet, or check an existing creature against the bestiary rules
argument-hint: <creature name or idea> | check <creature> | check all
---

Your task is to design a creature with the user and save its sheet in `docs/World/Creatures/`, or to check one that exists. This command writes
documents only: no asset, prefab, scene or code. The build comes after, through `gds-quick-dev`.

## Step 0 — Load context

Read before asking anything:
- `docs/World/Creatures/bestiary-rules.md` (the eight rules, and *What the game can't do yet*)
- `docs/World/Creatures/creature-index.md` (what each creature asks, where they are, XP per area)
- `docs/World/Creatures/CREATURE_SHEET_TEMPLATE.md`
- `Assets/_Game/Prefabs/Entities/Monsters/CLAUDE.md` and the tier bands of `_bmad-output/balance.md`
- the sheet of the closest existing creature

`$ARGUMENTS` starts with `check` → go to *Check mode*. Otherwise design: if `docs/World/Creatures/{Name}.md` exists, ask whether to redesign it.

**Never invent a fact about the game.** Distances, clips, places, lines and people come from the assets and docs. What you suggest is marked as a
proposal until the user agrees. Names of people and places: `docs/World/naming-rules.md`.

Work in the four rounds below. In each, propose answers and let the user correct them; don't ask a list of empty questions.

## Step 1 — Why it exists (R1, R2, R4)

1. **Job**, with no species name: "This creature exists to make the player ___, in ___, in act ___." If an existing creature already does it
   there, say so and offer to place that one instead.
2. **Question:** what the player must do differently. Compare with every row of the index. If the answer is the same as another row, or is only
   "more damage" or "more HP", offer two or three different ones: from an attack, from the group, or from the place.
3. **Animal:** only now, two or three that fit the job and the area. A variant of an existing creature is the cheapest: then fill R4.

## Step 2 — Body and fight (R5, R6, R14)

1. **Model and clips.** The current monsters come from the HEROIC FANTASY pack, which is **gitignored**: it is only on the user's machine. With
   Unity open, list the pack's clips for this creature; without it, ask the user, and never state that a clip exists. A model or clip that must be
   generated costs credits: say so, and generate nothing here.
2. **Tier and level**, inside the band. One tier, whatever the player's level.
3. **Warning:** pose, sound, the three distances and times, and the *Time to leave* formula worked out. Is it likely to be met at close range?
   Then which trace comes before?
4. **Attacks:** one or two are enough. For each: tell, time from tell to hit (0.4 s or more from T1), the player's answer, the opening after it.

## Step 3 — Life and place (R9, R17)

1. **Home**, and where it is never found. One thing it does when it isn't fighting.
2. **Placement:** each group with its place, count and reason. Read the area's `docs/World/Areas/<area>/spatial-design.md` and
   `Assets/_Game/Scenes/STARTING_TOWN.md` for what is already there. Say from where it is seen or heard first, and the way round.
3. **XP:** level × 10 × count, and the area's new total.
4. **World:** who speaks of it, what it gives and who wants it, one true fact about fighting it. Proposed lines go to `/NPC:dialogue` later.

## Step 4 — Check and save

1. Show the eight rules in a short table: met / broken on purpose (why) / gap, with a fix for each gap. Say what was read in assets and what
   was not checked.
2. List what the game can't do yet under *Needs*. If the creature's question depends on one of them, say it clearly: without that work, the
   creature has no question. Offer a version that works with what exists.
3. Show the full sheet and ask: "Does this look right? Any changes before I save?"
4. Once confirmed, save `docs/World/Creatures/{Name}.md` with `Status: ready`, and add its row to the question table of `creature-index.md`. The
   XP table lists only what is placed in the scene: it is updated by the build.

End with: the file, the gaps left, the *Needs*, and the next step: `gds-quick-dev` with this sheet and the monster checklist
(`Prefabs/Entities/Monsters/CLAUDE.md` → Adding New Monster Types). The build ends with a playtest of the warning and the tells, then sets
`Status: implemented`, the *Playtest* line, the XP table and `balance.md`.

## Check mode

`check <creature>` or `check all`. Works without Unity, from the files:

1. `Assets/_Game/Data/Enemies/EnemyType_*.asset`: tier, level, detection and warning values, attack, cooldown.
2. The attack clip under `Art/Characters/Monsters/`: the time of `HitboxEnable`.
3. The override controller: is the clip it maps to the `Warning` slot (original `FantasyWolf@IdleAggressive`) different from the one it maps to `Idle`? Is
   `_warningCue` set on the `EnemyType` asset?
4. The prefab variant (loot, components), the scene (how many, where), and the dialogue lines that speak of it.
5. Compare with its sheet, or write one from the template (`Status: implemented`), and with `creature-index.md`.

Show the eight-rule table, the differences between sheet and assets, and one proposed fix per gap, cheapest first. Say that nothing was played. Write the sheet and the
index only after the user agrees, and never change an asset here.
