---
description: Build a Gothic-style AI image prompt for an item icon, ready for Tripo Studio
argument-hint: <item description, e.g. "lockpicking set">
---

Your task is to turn an item name into a ready-to-use icon generation prompt that follows the
project's icon template. Do **not** generate the image unless the user asks — just return the prompt.

## Step 1 — Load the art direction and the template

Read in full:

1. `Assets/_Game/Art/ART_DIRECTION.md` — palette, *Materials Vocabulary*, banned words, icon lighting.
2. `Assets/_Game/Art/UI/Items/CLAUDE.md` — its *Prompt template*, `{BACKGROUND}` table,
   *Writing `{ITEM}`* rules and *Current: Tripo Studio* (model, cost, import settings).
3. `.claude/rules/tripo-studio.md` — the image route, its cost rule and steps.

These are the single source of truth — never restate the template or the art direction from memory.

## Step 2 — Identify the item

Use `$ARGUMENTS` as the item. If empty, ask: "Which item do you need an icon prompt for?"

If an `ItemSO` asset for it exists under `Assets/_Game/ScriptableObjects/Items/` (Grep the item
name), read its display name / description and use them for detail cues.

## Step 3 — Write `{ITEM}`

Follow the *Writing `{ITEM}`* rules: one phrase, concrete materials + form + one or two wear cues
from the *Materials Vocabulary*, none of the `ART_DIRECTION.md` banned words. If the examples table already covers the item, reuse
that line verbatim.

Derive `<Name>` in PascalCase for the asset name (`lockpicking set` → `Lockpick`, keeping it short
and matching any existing `ItemSO` name).

## Step 4 — Output

Reply with exactly these sections:

1. **Prompt** — the full template with `{ITEM}` filled in and the gray (default) `{BACKGROUND}` line, in a
   single fenced code block, ready to paste.
2. **Settings** — Tripo Studio (<https://studio.tripo3d.ai/fr/workspace/generate-image>), Nano Banana Pro, 1:1, one image.
3. **Save to** — `Assets/_Game/Art/UI/Items/Item_<Name>_Icon.png`, the import settings from the Tripo Studio section, and
   the `ItemSO` whose `icon` field gets the sprite (if one exists).
4. One line noting if an icon with that name already exists in `Assets/_Game/Art/UI/Items/`
   (Glob for it) — generating would overwrite or duplicate it.

Then offer to run the generation. Never call `generate_image` (OpenRouter is ruled out), and generate in
Tripo Studio (Claude in Chrome) only after the user agrees to the cost shown on the page.
