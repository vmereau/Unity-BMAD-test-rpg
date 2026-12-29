# NPC 026 — Jean

> id: npc-026
> type: npc
> name: Jean
> status: draft
> location: area-001 — fight pit fighters' bench (06–23), beside the pit at night
> faction: none (`Faction_Neutral`); the Kingpin holds his winnings
> role: the Arena Fighter (spec-arena-fights): rung 3 of the ladder, trainer for the kick, fistfighting and Strength, later companion
> personality: cold, blunt, patient
> unity-asset: Assets/_Game/Data/NPCs/Jean/
> quests-given: (TBD: his debt quest, later)
> quests-involved: arena ladder (rung 3, story 6)
> events: (TBD)
> knows-of: every man who fights in the pit; the Kingpin's hold on the purses

---

## Identity

Jean came north to fight for money and was good enough to keep winning. The Kingpin holds his winnings "for safe
keeping", and the purse never grows big enough to leave with. He still fights, and waits for a way back to his wife in
the Kingdom.

---

## Role in Area

He sits at the pit's fighters' bench all day. He ignores a newcomer; once the player has won a fight in the pit he
teaches the kick, both fistfighting tiers and Strength (up to 40) for gold and learning points. He is the third man on
the ladder (story 6) and a later companion.

---

## Personality

**Tone:** rude, direct and cold; respectful but still curt once the player has proved himself
**Vocabulary:** plain, physical words; fighting terms
**Quirks:** no wasted words; answers with orders; never says "please"
**Taboo topics:** his wife and his debt, with strangers
**Sample line:** "You want my time? Win a fight first. Then we'll talk."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| The Kingpin | Holds his winnings; Jean can't leave |
| Florian | Takes the fees; Jean has no use for him |
| Nando | A worker who fights because he must; Jean thinks he'll get hurt |

---

## State Changes

| Condition | Change |
|-----------|--------|
| Player has won any fight (`WorldFact_Arena_FirstWin`) | Greeting turns respectful; teaching topic offered |
| Jean beaten (`WorldFact_Arena_Won_Jean`) | "I beat you, Jean." (one-shot), which also opens his teaching |
| Florian dead before any win | No more fights to win: he teaches anyway once asked |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | before the first win | Brush-off: win a fight first |
| Respect | after the first win, until he is beaten himself | Curt acknowledgement |
| Beaten | he was beaten | No excuse; the offer to teach stands |
| NoPit | Florian dead, no win | He'll teach anyway |
| Train | after Respect, Beaten or NoPit | Kick, Fistfighting Beginner / Expert, +1 / +5 Strength |

---

## Open Threads

- A face and a voice of his own
- His fight on the ladder (story 6), his debt quest and companion role (later)
