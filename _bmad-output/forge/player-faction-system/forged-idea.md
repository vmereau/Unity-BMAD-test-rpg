---
idea: Player faction system (Gothic-like, quest-joined, ranks, standings, Faction screen)
status: hardened
date: 2026-12-11
evidence: _bmad-output/planning-artifacts/research/competitive-gothic-like-faction-systems-2026-12-10/research.md
log: _bmad-output/forge/player-faction-system/.memlog.md
---

# Forged: player faction system

## Locked

**System shape**
- The mechanics don't depend on the roster. Which factions exist is narrative content, decided later; current candidates are the Company, the Independents, a workers' / rebel ring and the gang (a minor faction).
- You join only through quests, never a menu. A binding act in the world (Company: the audience with Voss) is preceded by a warning that **lists what will close**, with a way to back out.
- **Membership is a set.** A minor faction can sit beside a major one. **Exclusive** pairs in the faction-pair data are the only limit.
- Membership can change. The story can offer a switch or a sub-faction (a branch, as in Gothic 1's Shadow → Guard or Fire Mage). A faction you leave becomes **Former member**. Whether it takes you back is decided per story transition.
- Leaving never takes back skills or gear you earned. It only ends future access: rank, merchants, trainers and quests.
- Staying unaligned all game is a full path. It's harder (less hand-holding, more knowledge and exploration), not weaker. Faction access is a **shortcut**; comparable power must also exist in the world.

**Standing (per faction, no number anywhere)**
- Hostile / Shunned / Neutral / Friendly / Member (rank N) / Former member. Only authored acts change it: quest outcomes, witnessed crimes, story facts.
- The player keeps `Faction_Player`. Joining is **not** a swap of the player's combat faction, because Hostile is faction-only today, so a swap would make rivals attack on sight. The existing tiers are derived from standing: Hostile → Hostile; Shunned, Neutral and Former → Neutral; Friendly and Member → Friendly. Per-NPC overrides stay on top. Friendly and Member feed the existing friendly assist.
- Faction-pair data, authored and changeable by story facts at runtime (today's `FactionSO` lists are static):
  - **Exclusive**: no dual membership; the other faction's join chain closes when you join.
  - **Shuns members**: a derived whole-faction Shunned, never stored, so leaving lifts it. Effective standing is the worse of earned and derived.
- Closures finer than a whole faction are **per-topic dialogue conditions** on membership (the gang closes its smuggling topics and may still trade). Shunned never gets a "partial" flag.
- **Shunned:** a brush-off bark instead of topics, no trade, no quest offers, the faction's restricted areas never grant permission. Exceptions: the authority NPC's fine topic, topics marked story-critical, and quests in progress (unless tagged as a rival's join chain).
- **Hostile:** only from story acts or enmity built into a faction (bandits, monsters). Never from membership, never from systemic crime.

**Crime**
- A murder of a member seen by a witness of the victim's faction → that faction becomes **Shunned** at once. Killing the witness doesn't undo it, and an unwitnessed murder goes unpunished. A fine to its **authority NPC** lifts it, and standing returns to what it would otherwise be. Knockouts, brawls and theft stay local, as today. *(Revised 2026-12-11 in bmad-spec.)*
- A member who murders a fellow member is expelled (becomes Former) and Shunned. The fine never restores membership.

**Ranks**
- Rank data per faction: an ordered list that a sub-faction can branch. Each rank is a bundle: title, armor, merchant stock, trainers, quests, areas.
- Promotion is **pure story.** An authored NPC (any NPC, which can differ per rank) grants the rank once the conditions are met. The conditions are never shown as data. **Every promotion NPC has a repeatable hint dialogue.**
- System surface: a dialogue / quest action "set standing / grant rank / set membership", and conditions "standing is X", "rank ≥ N in F", "member of F". No promotion engine.

**Gear**
- Faction armor is given on occasions such as a new rank, and is never sold in a normal shop. Anyone can wear it. Other armor comes from the world.

**UI**
- **Faction screen** (a new `IScreenPanel` tab):
  - Shows only what the player has discovered. The Company is known from the start. Every undiscovered faction is a "? ? ?" card until a fact reveals it. Role / lore entries unlock one by one through facts. *(Revised 2026-12-11.)*
  - Shows the named standing, plus the rank title and the ranks held, if a member.
  - A Shunned card names the **cause and the fix** (e.g. "Murder witnessed. Pay the fine to <authority NPC>").
  - Never shows an undiscovered faction's name or details, NPC memberships, secret faction relations, future rank titles or promotion conditions.
- **Stats screen:** the current faction rank / title. Clicking it opens the Faction screen.

**Slice 1 (Area 1)**
- **System core:** standings, rank data, pair data changeable by facts, the dialogue actions and conditions, derived shunning and Shunned behavior, the murder → Shunned → fine loop.
- **UI:** the Faction screen and the stats line.
- **Content:** join the **Company or the gang at its lowest rank** (exclusive both ways). *(Revised 2026-12-11.)*
  - **Company:** Osgar's trust chain (`ManagersBottle` → `WarehouseInventory` → `WarehouseCellar`) and Reeve Pell's `TitheBarnShortfall` open the audience with Voss. The binding act gives the rank **Runner** and the entry armor. Voss is the authority NPC for fines.
  - **Gang:** Brann's trust chain (`CompanyPaper` → `GatePayment` → `GangNightRun`) opens a binding act with Brann. It's revealed on the Faction screen when the player is introduced to it.
  - Joining the Company closes some gang topics.
  - Lore entries are basic placeholders.
- **Faction-vs-faction hostility:** slice 1 ships the data only; NPC combat doesn't read it yet.
- **Migration:** move `CompanyPaper`'s hand-written side rule onto membership conditions so the two can't drift apart.
- **Out of slice 1, but the data must allow it:** the Workers' Ring, switching, sub-factions, NPC reactions to worn armor.

## Rejected
- **Double agent / cover membership.** Spying is a separate quest system.
- **One membership for life.** The story needs switches and sub-factions, as in Gothic 1.
- **A reputation number, or a visible meter.** It becomes a hidden threshold (Gothic 3, Archolos); named standings are enough.
- **Joining = swapping the player's `FactionSO`.** Rivals would attack on sight.
- **Witnessed murder → Hostile.** A Hostile faction blocks the way to its own authority NPC.
- **Rank conditions shown in the UI, or the leader always promoting.** Promotion stays a story scene with any NPC.
- **Faction armor in shops.**
- **Wear restriction.**
- **Disguise now.** Deferred.

## Known weak points (accepted)
- Opaque promotions, the main Archolos complaint: only the hint dialogue mitigates them.
- A murder carries no lasting violent cost, only closed doors. The fight in the moment still comes from mutual defense.
- The roster, the gang's place, the Independents' leader and camp, and the Ring are all undesigned. The slice proves the mechanics only.
- GDD line 230 ("No faction reputation system") and the post-launch deferral at line 854 now contradict this design. Update them (`gds-gdd`).
