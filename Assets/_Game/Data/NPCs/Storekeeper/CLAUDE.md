# CLAUDE.md — Assets/_Game/Data/NPCs/Storekeeper

> Loaded when Claude accesses this NPC's data. Character sheet for Storekeeper — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Ambrose Keel (provisional: everything about him may change) |
| **Nickname / Known As** | the Storekeeper; "Keel" to those who owe him |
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
| **Vocabulary** | Clerk's words: debt, price, ledger, entry |
| **Quirks** | Quotes the price before anything else; reads out your debt the way other men talk about the weather |
| **Taboo Topics** | Where the stock really goes |

**Sample line:**
> "It goes on your debt or in my hand. Which is it to be?"

---

## Background

A Company employee who runs the official store. He doesn't enjoy the system or question it.

---

## Dialogue Writing Rules (NPC-specific)

- Never says more than the transaction needs; complete sentences, no small talk
- Never haggles or sympathizes

---

## Asset Reference

| Asset | Path |
|-------|------|
| Shown name | `NPC_Storekeeper.entityName` "Ambrose Keel"; asset, folder, scene object and voice files keep `Storekeeper` |
| Topics | `Dialogues/Name/` ("Do you have a name?", one-shot), `Dialogues/Store/` (always), next to the shop. Unvoiced, provisional. Made by `Tools/NPCs/2. Create Camp Cast Assets` |
