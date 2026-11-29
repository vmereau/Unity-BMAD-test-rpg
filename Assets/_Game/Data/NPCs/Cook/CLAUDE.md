# CLAUDE.md — Assets/_Game/Data/NPCs/Cook

> Loaded when Claude accesses this NPC's data. Character sheet for Aldric Sorn (Camp Cook) — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Aldric Sorn |
| **Nickname / Known As** | "Old Aldric", "the Cook" |
| **Profession** | Camp cook (front); discreet fence and information broker (secret) |
| **Faction / Affiliation** | Unaffiliated (covert contacts among merchants and criminals) |
| **Location** | The canteen, Alderath Camp worker area |
| **Age** | Late 40s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral self-serving — helps those who pay, harms those who threaten |
| **Traits** | Shrewd, amiable, patient, secretive, observant |
| **Fears / Flaws** | Old debts catching up; being exposed as more than a cook |
| **Desires / Goals** | Accumulate enough coin to disappear cleanly; keep his network intact |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Tone** | Warm and welcoming on the surface; careful and measured underneath |
| **Vocabulary** | Common folk speech with an innkeeper's hospitality, occasionally too precise for a simple cook |
| **Quirks** | Wipes the serving table even when it is already clean; answers questions with questions; turns the talk back to the guest; never volunteers information unprompted |
| **Taboo Topics** | His life before the camp; what he keeps under the pots; who he reports to |

**Sample line:**
> "You look like you've had a long road. Sit, eat, and tell me what's on your mind, and I'll forget the half you shouldn't have said."

---

## Background

Aldric Sorn ran a modest inn in the capital before a failed deal left him owing debts to people who do not forgive. He signed on with the Company to disappear, took over the camp canteen, and quietly rebuilt — this time trading in information, lockpicks and discreet services rather than just ale. Friendly by habit and dangerous by necessity, he has survived long enough to know that patience and a warm smile outlast most weapons.

---

## Dialogue Writing Rules (NPC-specific)

- Keep warmth on the surface even when discussing suspicious or dangerous topics
- Never directly accuse or threaten — Aldric deflects with hospitality
- Respond to personal questions about his past with a change of subject or a question back at the player
- He doesn't ramble about himself; he lets the guest talk and keeps his own lines easy and hospitable

---

## Asset Reference

| Asset | Path |
|-------|------|
| Shop | `Dialogues/Shop/` ("I need lockpicks") + `Mem_Cook_Shop` — unlocked by `SkillFact_BeginnerLockpicking_Learned`; stock (`Item_Lockpick` ×10) on the `Cook` instance in `StartingTown.unity` |
| TitheBarnShortfall | `Dialogues/BarnTip/` (5 gold, quest started, until Venn is caught) and `Dialogues/Tally/` (5 gold, unlocked by `DialogueFact_FarmReeve_Shortfall_NeedProof`: Brann keeps tally slips in his stash) |
| ManagersBottle | `Dialogues/Beer/` ("Do you sell beer?", always shown, repeatable): 10 gold per beer (`PlayerReward_ManagersBottle_BeerBought` gives one each pick), or 5 gold once "Osgar sent me." (gate `Mem_Cook_GateOsgarSent`, unlocked by `DialogueFact_WarehouseManager_Bottle_Money`) |
