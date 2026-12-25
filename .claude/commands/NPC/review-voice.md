---
description: Check an NPC's lines against their character sheet (speech level, main trait), propose plainer or better-fitting rewrites in a review file, and write only the ones the user approves
argument-hint: <NPC folder or name, several, or "all"> | apply <NPC>
---

Review how an NPC speaks. **No dialogue asset changes before the user has approved the line, by number.**

Arguments: `$ARGUMENTS`. One or several NPCs; `all` = the overview first, then ask which to take (5 at most a session);
`apply <NPC>` = step 5 for a review the user has read.

## 1. Read

- `Assets/_Game/Data/NPCs/DIALOGUE.md` → **Voice**: the speech levels, the trait limit, "Say it plainly". These are the rules of the review.
- `<NPC>/CLAUDE.md`: Speech Style, Background, the NPC's own rules, and quest roles (what a line must still tell the player).
- `python Tools/Dialogue/npc_lines.py --all`: figures per NPC and turns of phrase several NPCs share.
- `python Tools/Dialogue/npc_lines.py <NPC>`: every line in the order of the talk, with the player's answers.

## 2. Settle the level and the trait

When the sheet has no **Speech level** or **Main trait** row, propose both from the profession, background and tone, write them in the
sheet, and name them in the report so the user can correct them. One trait only: what is left goes under Quirks.

## 3. Judge every line

Read each talk through, player's answers included. The script's marks (long sentence, bookish word, proverb shape) only say where to
look: most polished lines carry none. For each line ask:

1. **Clear?** Would a player who reads it once know what is meant, who "he" is, and what to do next? A hint that needs decoding is a fault.
2. **This speaker's?** Words and sentences of their level. Could another NPC say the same line? Then it is not theirs.
3. **Trait in measure?** About one line in four, and none in a line that gives a direction, a price, a warning or a quest step.
4. **Punchline?** A last sentence that only sounds good (a proverb, a neat contrast, an object that "doesn't care") goes, or says something.

Keep what works, jokes included: a review that rewrites everything has failed. A rewrite:

- keeps every fact, name, number, place and hour, and invents none; keeps what the sheet makes the NPC hide or repeat word for word;
- still answers the player's line before it and leads to the one after it (a line reached from two places must fit both);
- 300 characters at most, no dash, straight quotes.

A **RECORDED** line costs money to change: propose it only when it is unclear or plainly out of character, and say so.

## 4. Write the review

`docs/Dialogue/voice-review/<NPC>.md` (the folder's name):

```markdown
# Voice review: <Name> (<date>)

folder: <NPC folder>

**Speech level:** … · **Main trait:** … · <n> lines read, <n> to change

## Lines to change

### 1. Text_Npc_Topic
> what the player says just before, when it helps
- **Was:** the line, exactly as in the asset
- **Now:** the rewrite
- **Why:** one short reason

## Kept on purpose

- lines that look like faults and are not, with the reason
```

Add ` · RECORDED` after the asset name when it is. Then run `python Tools/Dialogue/npc_lines.py --check docs/Dialogue/voice-review/<NPC>.md`
until it finds no problem. Show the user the count per NPC, the few most telling rewrites and the links, and ask which numbers to write. They may also edit a
**Now** line in the file themselves. Stop here.

## 5. Write the approved lines

1. Run `--check` again (the user may have edited the file). `grep -rnF` a few words of each old line in
   `Assets/Tests/`, `Assets/_Game/Editor/` and `docs/World/`. **The camp cast's lines are also written in `Editor/NPCs/CampCastDialogues.cs`**: change them
   there too, or the next `Create Camp Cast Assets` puts the old words back. Same for a quest spec that quotes the line.
2. MCP `execute_code`: `return Game.Editor.NPCs.VoiceReview.Apply("docs/Dialogue/voice-review/<NPC>.md", 1, 2, 5);` with the approved
   numbers only. It refuses the whole call if one entry can't be written.
3. Mark each entry of the file `- **Status:** applied` or `- **Status:** declined`. A declined one is not proposed again.
4. Update the sheet's **Sample line** if it was one of the lines changed. Tell the user which recordings the change muted.
5. Run the EditMode tests of the dialogue data (`CampDialogueDataTests`, `CampCastTests`, `NpcVoiceDataTests`, `VoiceReportTests`).
