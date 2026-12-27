# NPC 011 — Camp Cook (Aldo Serra)

> id: npc-011
> type: npc
> name: Aldo Serra
> status: draft
> location: area-001 — Canteen
> faction: none (covert contacts)
> role: service NPC / information broker
> personality: Shrewd, amiable, secretive
> unity-asset: Assets/_Game/Data/NPCs/Cook/
> quests-given: TBD
> quests-involved: TBD
> events: TBD
> knows-of: TBD

> Moved into the camp on 2026-11-04: the inn became the canteen. Text below may still say "inn";
> `Assets/_Game/Data/NPCs/Cook/CLAUDE.md` is canonical.

---

## Identity

Aldo Serra ran a modest inn in the capital before a failed deal left him owing debts to people who do not forgive. He relocated to the outskirts, opened the Creaking Flagon, and quietly rebuilt — this time trading in information and discreet services rather than just ale. Friendly by habit and dangerous by necessity, he has survived long enough to know that patience and a warm smile outlast most weapons.

---

## Role in Area

Runs the Creaking Flagon, the player's base for rest and resupply. Offers services (rest, trade) on the surface; can teach niche skills and provide rumours to players who earn his trust. Functions as an early ambient hint that not everyone in the starting area is what they appear.

---

## Personality

**Tone:** Warm and welcoming on the surface; careful and measured underneath
**Vocabulary:** Common folk speech, occasionally too precise for a simple innkeeper
**Quirks:** Wipes the bar even when clean; answers questions with questions; never volunteers information
**Taboo topics:** His life before the Flagon; what happens in the cellar; who he reports to
**Sample line:** "You look like you've had a long road. Sit, eat, and tell me what's on your mind, and I'll forget the half you shouldn't have said."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| npc-002 (Fabien) | Secret accomplice: scouts and tests newcomers, sends the worthy ones. Nobody knows they work together. |
| Tonio (kitchen hand) | Does most of the cooking; loyal, discreet about Aldo's affairs. |

---

## State Changes

| Condition | Change |
|-----------|--------|
| First meeting | Only "Who are you?": he introduces himself (cook on paper, Tonio cooks, he pours and serves). Then the shop and quest topics open |
| Asked "What else do you do?", not referred | Polite brush-off: go chat with someone who has more time, unless you're buying |
| Referred by Fabien (stash report) | He drops the act: locks, pockets, the things people keep. Teaching opens (+1 Dexterity, lockpicking, pickpocketing) and the thieves' questline starts from here (designed later) |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Intro | first meeting | "Who are you?" |
| FreeTime / ThiefSide | after the intro | Brush-off, or the thief-side reveal once Fabien has referred the player |
| Note / NoteTrusted | after the intro, once the player took his note from the store chest | Quest `StrangeNote`: he reveals his trade (or, if Fabien already sent the player, says he already trusts them), then the beers: a gift of goodwill |
| Teach | after the reveal | +1 Dexterity, Beginner / Expert Lockpicking and Pickpocketing |

---

## Open Threads

- Lockpicking / pickpocket introduction quest and the thieves' questline (start: `DialogueFact_Cook_ThiefSide_Revealed`)
- More roads to the reveal besides Fabien's referral and the note in the store chest (`StrangeNote`)
- Cellar secret — what is actually down there?
- Prior debts — who does Aldo owe, and could they become a quest hook?
