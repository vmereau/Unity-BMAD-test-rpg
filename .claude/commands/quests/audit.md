Your task is to audit quests and NPC memories with the Quest Explorer validator, explain every issue in plain words,
and fix the ones the user approves.

## Tools

- Unity MCP **`quest_report`** tool (fallback: `execute_code` →
  `return Game.Editor.QuestExplorer.QuestReport.Run("audit");`). Targets: `audit`, `list`, a quest (questId / asset
  name / title), a fact asset name, a memory asset name.
- Fixes go through `Game.Editor.QuestExplorer.QuestEditActions` (Undo-aware, same as the window) via `execute_code` —
  see the tool list in `.claude/commands/quests/implement.md`. In `execute_code`, write `UnityEngine.Object`.

## Step 0 — Load context

Read `Assets/_Game/Editor/QuestExplorer/CLAUDE.md` (rules V1–V26 and gotchas) and `Assets/_Game/Data/Facts/CLAUDE.md`.
For a single-quest target, also read `docs/World/Quests/quest-design-rules.md`.

## Step 1 — Run the report

- `$ARGUMENTS` empty or `all` → `quest_report audit` (every quest + every NPC memory, including memories tied to no
  quest, + the *Pickpocket consequences* section: every `PickpocketPockets` entry in loaded scenes and prefabs).
- Otherwise → `quest_report <target>` for that quest / fact / memory.

If Unity isn't reachable, say so and stop — the audit needs the live AssetDatabase and loaded scenes. Remind the user
that KilledFact setters in **closed** scenes are found by a text scan, and loaded scenes give the most accurate data.

## Step 2 — Explain

Group the issues by quest (then the memory section). For each Error and Warning:
- what it means for the player (e.g. "Step 1 can never complete, so the quest is stuck"),
- the likely cause, using `quest_report <fact|memory>` to look one level deeper when needed,
- the proposed fix and which asset it changes.

**V26 (pickpocket consequences).** An NPC's pocketable item that opens a door NPCs cross is not read by any quest
note through an `NpcLacksItemFact` for that NPC + item: losing it breaks the NPC's routine with nothing in the
journal. (An item the player can hand over for a quest is listed as "player can use it in a quest", with no warning.) Fix: create `NpcLacksItemFact_<Npc>_<Item>` (`Game/Facts/Npc
Lacks Item Fact`, NPC + item; true while the NPC holds none of it, however it left, false again if it comes back) and
add a note reading it to the related quest (`QuestEditActions.AddPart(quest, QuestPartSlot.Note, -1)` then
`SetPartFact` / `SetPartEntry`, location `QuestPartLocation.Note(i)`) in the player's voice, true for as long as the
NPC lacks it ("Ketch no longer has his tunnel key. He can't use the tunnel."). Which quest owns the note, and whether
it also branches, is a design call: ask. Pockets in closed scenes aren't scanned: open the scene first.
**V27:** an `NpcLacksItemFact` in a quest start / step / completed / failed part, or read by a `FactRemovedObject` / `FactSeizure` / `FactStock`, never fires (no change
event): move it to a note or a memory condition. A `HasItemFact` (the **player** carries the item) is fine in a step.

List Info issues briefly at the end. Don't propose fixes for things that need design decisions (missing dialogue,
which fact should complete a step) — ask instead.

## Step 2b — Design review (single-quest target only)

The validator checks wiring, not meaning. For a quest target (skip it for `audit` / `list`), also read the quest's
dialogue lines (the `Text_` / `Choice_` nodes of every involved memory), its journal entries, its `PlayerRewardSO`s
(`[PlayerReward]` readers in the report), each involved NPC's `Data/NPCs/<NPC>/CLAUDE.md` and
`docs/World/Quests/<questId>.md`, then check:

1. **Outcome table.** One row per end state (each completed / failed part): journal entry, XP / items / gold, what it
   unlocks or closes downstream (memories, other quests, scene readers). Flag outcomes that pay out of proportion (a
   lie or a theft paid like the honest route, unless the design doc says so), and gates on `QuestFact_X_Completed`
   when X has several completion outcomes but only one of them should open the gate.
2. **Line vs moment.** For each NPC reply, could the NPC know or have done what it says at that moment? Flag off-screen
   actions during the conversation ("I counted after you" while the player is still talking to him), knowledge the
   NPC can't have, events out of order.
3. **Promises with nothing behind them.** A line or journal entry that promises a later consequence ("I'll check
   later", "I won't forget this") that no fact, memory or step acts on. Suggest rewording it, or logging the follow-up
   in `docs/IDEAS.md`.
4. **NPC writing rules.** Check every line against the NPC's *Dialogue Writing Rules* and *Taboo Topics*.
5. **Player feedback.** Can the player tell the outcomes apart in the journal? Does a path that closes (a topic that
   never appears, a key never lent) leave any hint?
   **Missing progress toasts** (spec-quest-progress-toast): the HUD shows a quest toast only when a step part becomes
   true ("<label>: k/n", then "<label>: n/n" or "<step title> — done" with the step XP). List each thing the player
   does toward the quest and check it sets its own counted part fact. Flag: one fact covering several actions (three
   crates behind one `GoodsTaken`), progress counted outside facts (items gathered with no step part), a step gated on
   the quest's start fact or its own `QuestFact` only (not counted — no toast until the step completes), a long walk
   or talk with no part between the start and the turn-in. Also check each multi-part step's `progressLabel` (V25)
   reads as a counter ("Crates checked: 2/4") and each step title reads after "— done".
6. **Doc vs assets.** The design doc's conditions, rewards and lines match the assets; list anything stale.
7. **Goal already in hand.** For each step / completion the player meets by holding something (a hand-in
   `requiredItem` / `requiredCategory`, a kill, a place found, a meal known), could they already have it **before the
   offer**? Look at where the item comes from (containers, shops, loot) and whether that source is gated on the
   quest. If yes, the offer needs an early answer, or the player must accept, then reopen a second topic to hand it in.
   Pattern (CompanyPaper, ManagersBottle, TitheBarnShortfall; CooksExperiment does the same with a second completed part): a choice at the offer, hidden while the goods are missing
   (`hideWhenMissing` + the same `requiredItem`, or `requiredMemory` on a gate memory for a fact), that sets the start
   fact plus the completion fact (`extraFacts`) and leads to a reply that acknowledges it. Add the completion fact to
   the offer memory's invalidations, so both setters sit in topics the fact itself closes (a dialogue
   reward pays only when its fact turns true, so two setters never pay twice). Also check the reverse: the item **lost** after accepting (seized by a catcher, sold) — the
   hand-in must still be reachable.
8. **Stolen outcome.** For each key or item the quest relies on, is it in an NPC's pockets (*Pickpocket
   consequences* in `quest_report audit`)? If so, check its note reads well in the journal, and whether the quest
   should also branch when it is stolen (a step done another way, a failure, an NPC line). V26 only checks the note.
9. **Directions.** Read each step description (or the start entry of a quest with no steps) as a player who doesn't know
   the camp, against the ten rules of `QUEST_SPEC_TEMPLATE.md` → *Directions*. Flag a place with no landmark or no route
   from a known point, "by the fire" with no district, a person who moves with no hours, a place name that differs from
   `camp-districts.md`, and a direction that gives away what the player must find out. Compare the hours with the
   person's `NpcRoutine` in the scene. Read the journal once more as it stands when the last step is done: does it still say who to go
   back to, and where?
10. **Design rules.** Check the seven rules of `docs/World/Quests/quest-design-rules.md` and show one line per rule: met, broken on purpose
   (with the spec's reason), or gap. Use the assets for what they can show, not only the spec's *Design* block: a mark (R6) counts only if a
   memory, a scene reader or another quest really uses it. In the *Broken states* table, look for a person or an item the quest needs that has no row.
   Also flag a deadline that nothing enforces (S5 of `docs/World/Story/story-rules.md`) and, for a quest of the main story, a clue that `story-spine.md` doesn't list or contradicts.
   A spec with a template version before 1.3 has no *Design* block: judge it from its story and assets, list the gaps the player would feel, and don't
   ask for the block to be filled in.

Report these as **Design notes**, after the validator issues, with the player-facing effect of each. They are design
calls: propose wording or wiring, but ask before changing anything.

## Step 3 — Fix (with approval)

Ask which fixes (validator issues and design notes) to apply. Apply each with `QuestEditActions` (one Undo group per edit) or the matching NPC / quest
command (`/NPC:dialogue`, `/quests:implement`) when new content is needed. Never delete assets without asking.

## Step 4 — Re-check

Run the same report again and show the before / after counts (errors / warnings / info). Mention anything left and
why.
