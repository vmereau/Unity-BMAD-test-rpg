# CLAUDE.md — Assets/_Game/Data/NPCs/Storekeeper

> Loaded when Claude accesses this NPC's data. Character sheet for Storekeeper — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Donato Conti (provisional: everything about him may change) |
| **Nickname / Known As** | the Storekeeper; "Conti" to those who owe him |
| **Profession** | Company storekeeper |
| **Faction / Affiliation** | The Company |
| **Location** | Company store by the inner gate: behind his counter 06–21, asleep in the back room 21–06 (his: restricted, with the loft; the shop only at night) |
| **Age** | Mid-40s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Lawful neutral — the ledger is the only morality |
| **Traits** | Exact, bored, unsympathetic, tidy |
| **Fears / Flaws** | Shortfalls in the ledger |
| **Desires / Goals** | Finish his posting and leave the frontier |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Educated |
| **Main trait** | Irony, deadpan |
| **Tone** | Dry, bored and transactional |
| **Vocabulary** | A clerk's exact words: price, ledger, sale, posting |
| **Quirks** | Quotes the price before anything else; counts the days left of his posting |
| **Taboo Topics** | Where the stock really goes |

**Sample line:**
> "You tell me what you need, I tell you the price, and I record the sale in the ledger. It is not complicated."

---

## Background

A Company employee who runs the official store. He doesn't enjoy the system or question it.

---

## Dialogue Writing Rules (NPC-specific)

- Never says more than the transaction needs; complete sentences, no small talk
- Never haggles or sympathizes
- He sells for coin only, never on debt or credit (the user, 2026-12-25)

---

## Asset Reference

| Asset | Path |
|-------|------|
| Shown name | `NPC_Storekeeper.entityName` "Donato Conti"; asset, folder, scene object and voice files keep `Storekeeper` |
| Topics | `Dialogues/Name/` ("Do you have a name?", one-shot), `Dialogues/Store/` (always), `Dialogues/Weapons/` ("Do you sell weapons?", until the player joins the Company), next to the shop. Unvoiced, provisional. Name and Store made by `Tools/NPCs/2. Create Camp Cast Assets` |
| Weapon rule | He tells a worker only the rule, "No weapons are sold to workers here": never which weapons, nor how to get round it (the user, 2026-12-25). He sells no bow, arrows or sword to a worker (spec-starter-weapons): `NPCs/Company/Storekeeper_WeaponStock` (`FactStock`) adds a Hunting Bow, 50 arrows and a Flamberge once, when the player joins the Company (done fact `WorldFact_Storekeeper_WeaponStock_Added`). Shields, armour and the torch are always for sale. A save older than this keeps the stock it was saved with, and gets a second set of the three once the player is a Company member (accepted, no build is out) |
