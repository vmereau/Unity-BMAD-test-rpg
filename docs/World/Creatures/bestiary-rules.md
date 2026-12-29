# Bestiary rules

> **Status: adopted 2026-12-28.** Eight rules for every new creature. `/creatures:design` fills them in, in
> `CREATURE_SHEET_TEMPLATE.md`, and checks them; it can also check a creature that already exists. Existing creatures are not rebuilt
> for them: their sheet lists the gaps.
> Source: the research on creature design in acclaimed RPGs
> (`_bmad-output/planning-artifacts/research/competitive-bestiary-and-creature-design-in-rpgs-2026-12-28/research.md`), whose rule
> numbers (R1...) are kept here. Numbers marked *ours* are starting values to settle in playtest, not evidence.

A rule that a creature breaks on purpose is fine: the sheet says which one and why, in one line.

| Rule | In one sentence |
|---|---|
| **R1 Job** | The creature has a job in the game before it has a species |
| **R2 One question** | It asks the player something no other creature asks |
| **R4 Variant** | A variant changes its look, its place and at least one behaviour |
| **R5 Warning** | It shows and sounds a warning before it attacks, and leaves time to back off |
| **R6 Tell** | Each attack starts with a movement the player can recognise in time |
| **R9 Home** | It lives in one or two kinds of place, and is never found in some others |
| **R14 Fixed strength** | A species has one tier and never scales with the player |
| **R17 Placed and counted** | Every group is placed by hand, for a reason, and its XP is counted |

---

## R1. Job

The sheet's first line, with no species name: "This creature exists to make the player ___, in ___, in act ___."

If an existing creature already does this job there, place that one instead.

## R2. One question

- The sheet says what the player must do differently against it, in one sentence.
- It gets a row in the table of [creature-index.md](creature-index.md). No two rows give the same answer.
- The question can come from the **group** (five weak ones that surround you) or the **place** (a low passage), not only from an attack.
- More HP or damage is not a question.

## R4. Variant

- A stronger, younger or recoloured creature needs three things: a look the player tells apart at a distance, its own place, and a line saying
  what the player must do differently. No such line: it is the same creature, so keep the same name and stats.
- Cheapest behaviours first: a retimed clip, another group size, an attack kept from the base creature and one removed.
- This is how the GDD's "tougher enemy variants" of each act are made.

## R5. Warning

A creature that notices the player from a distance stops, faces them, and **shows** it: a pose and a sound that it uses for nothing else. Standing
in its idle pose does not count. The player who walks away is left alone.

- **Time to leave** (*ours*): `(DetectionRange − WarningRange) ÷ 3 m/s + 1 s ≤ WarningEngageTime`. 3 m/s is the player's walk, 1 s is to react.
- **Noticing takes time.** `Time to leave` counts from the moment it has noticed, not from `DetectionRange`: awareness fills over `AwarenessFillTime`, five times
  slower at the edge of the range. Check in Play that a player walking straight up at 3 m/s is warned before `WarningRange`.
- **First met closer than `WarningRange`** (a corner, a cave, a player running up): it still warns for `CloseWarningTime` (1 s), then attacks. Left at 0, it
  attacks at once. One second is short: a place where this is likely still needs a trace before it: bones, webs, a burrow, a sound.
- **An ambusher** may skip the warning. It leaves the same kind of trace.
- An elite with no signpost in the world still warns by itself.

**When the model has no warning clip**, in this order:

1. **Look before choosing the model.** Between two models that fit the job, a clip that can serve as a warning counts.
2. **Make one from another of its clips:** a project copy, slowed or held on one pose (a raised head at the start of an attack). It must look like
   neither its idle nor its real attack.
3. **Get a new clip:** animated in Blender, or generated. Generating may cost credits: ask the user first.
4. **Until then:** its own idle and a warning sound. R5 stays a gap in the sheet. Never leave its warning slot empty: it would play the wolf's
   snarl, made for another skeleton (`MonsterWarningTests` fails on it).

## R6. Tell

- **Time from tell to hit** = from the first frame of the attack clip to its `HitboxEnable` event. At least **0.4 s** from T1 up, **0.25 s**
  for T0 (*ours*): a hit nobody can read is accepted only from something weak.
- Two attacks of one creature start with different silhouettes. Charges and leaps count as attacks.
- The clip is a project copy, so it can be retimed: hold or slow the first frames, then move the hitbox events (`Tools/Combat/Rebuild Monster Bites`).
- **A sound of its own on the first frame** (`Entity._attackCue`), never the warning's: a creature behind the player can be answered too.
- `EntityBase.controller` **blends into every attack over 0.25 s**, so the first 0.25 s of the clip is only partly seen. The tell pose must still be
  held after the blend.

## R9. Home

- One or two habitats, and at least one place where it is **never** found.
- An exception on the map has a story reason that somebody or something in the world shows.

## R14. Fixed strength

- One species, one tier, one level, inside its band in `_bmad-output/balance.md`. Nothing reads the player's level.
- A stronger one is a variant: R4 applies.

## R17. Placed and counted

- Each group has one line: where, how many, and why there (guards, feeds, blocks a way, warns of something).
- Nothing comes back once killed, so [creature-index.md](creature-index.md) counts the creatures and their XP per area. A new group updates it.
- A group added by a later act needs a story cause.

---

## Tried on three creatures

Read from the assets and docs, not played (2026-12-28); R5 updated when the warning was built (`spec-monster-visible-warning`), R6 when the bites were retimed (`spec-monster-bite-tells`). Details in each sheet.

| Rule | [Wolf](Wolf.md) | [Giant rat](GiantRat.md) | [Darkness spider](DarknessSpider.md) |
|---|---|---|---|
| R1 | Met | Met | Met |
| R2 | Weak: close to the rat, apart from the knockdown | Met, by number | **Gap:** one plain bite, nothing of its own |
| R4 | No variant | No variant | No variant yet; the brood mother will need one |
| R5 | Met since 2026-12-29: snarl and growl | Met since 2026-12-29: open jaws and screech | Met since 2026-12-29: raised front legs and hiss |
| R6 | Met since 2026-12-29: 0.53 s, head thrown back | Met: 0.37 s since 2026-12-29, reared up | Met since 2026-12-29: 0.47 s, body lifted |
| R9 | Met | Met | Met |
| R14 | Met | Met | Met |
| R17 | Met | Met | Met |

What changed after the test: R2 accepts a question asked by the group or the place; R5 says that the idle pose does not count, and covers creatures
first met at close range; R6 got a number per tier, because the strongest of the three turned out to have the shortest tell (0.2 s, before its retiming).

---

## What the game can't do yet

Each needs its own spec (`gds-quick-dev`). A sheet may ask for one of them, but says so under *Needs*.

| Need | Today | For |
|---|---|---|
| **Attacks in turn** | `EntityCombatTactics` and its attack tokens are on humanoid NPCs only: every monster in reach bites | Advice R12 |
| **Creatures that fight each other** | All share `Faction_Monsters`, whose members defend each other. When another creature makes the kill, the player gets the XP only if they had hurt it (`KillCredit`): keep or change | Advice R11 |

---

## Advice, not checked

Worth reading in the report when a creature needs an idea:

- **R3** choose the skeleton first: say which other creature can reuse it.
- **R7** the faster the attack, the weaker the creature (its number is in R6).
- **R8** one calm call besides the warning call.
- **R10** the player can watch it do something other than fight. The wolf's rest already does this.
- **R11** a relation with another creature; **R12** packs that attack in turns, with a leader. Both need code, above.
- **R13** make a fight harder with a second role or with terrain, not with numbers.
- **R15** a creature that guards a place can be seen first, refused and walked around.
- **R16** a dangerous creature met early is met again later, when the player can win.
- **R18** someone knows it, wants a part of it, and teaches one true fact about fighting it.
