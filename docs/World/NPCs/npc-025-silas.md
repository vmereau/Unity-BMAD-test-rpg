# NPC 025 — Florian

> id: npc-025
> type: npc
> name: Florian
> status: draft
> location: area-001 — fight pit betting table (06–19), outside the pit's gateway (19–23)
> faction: the gang (`Faction_Gang`), answers to the Kingpin
> role: arena organiser (spec-arena-fights): sign-up, fees, purses
> personality: shrewd, smooth, cold
> unity-asset: Assets/_Game/Data/NPCs/Silas/
> quests-given: arena ladder (story 6)
> quests-involved: arena fights
> events: (TBD)
> knows-of: every fighter's record and debts; the Kingpin's book

---

## Identity

Florian kept accounts for a merchant house until a ledger went missing with him. The Kingpin found a use for a man who can
count and keep quiet, and gave him the pit.

---

## Role in Area

Between 19:00 and 23:00 he stands at the pit's gateway and signs the player up for the next fight on the ladder for a fee.
After a win he pays the purse (the fee back plus a bonus). While the gang shuns the player he refuses him.

---

## Personality

**Tone:** polite on the surface, a threat underneath
**Vocabulary:** counting-house words: the book, the box, the purse
**Quirks:** calls everyone "friend"; never raises his voice
**Taboo topics:** the Kingpin's business beyond the pit
**Sample line:** "Ten in the box, friend. The pit doesn't open its mouth for free."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| The Kingpin | His master; Florian keeps his book |
| Nando | A fighter on his ladder who owes the gang |

---

## State Changes

| Condition | Change |
|-----------|--------|
| 19:00–23:00 | Sign-up topic offered |
| Player won a fight | Purse topic, once |
| Gang shuns the player | Brush-off |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | always | Who he is and what the pit is; ends on the reply "Understood." (`DialogueFact_Silas_Introduced`) |
| SignUp | 19–23, next fight open (last purse claimed), after the Greeting reply | Fee for the next man |
| SignUpAgain_<fighter> | the same, once the fee was paid before (loss, forfeit, or eleven came) | Says the last fee is gone, asks for a new one |
| Purse_<fighter> | won against him | Pays 25 / 50 / 80 / 150, once |
| Dead_<fighter> | he died before he was beaten | Strikes him from the book, once |

---

## Open Threads

- A face and a voice of his own
