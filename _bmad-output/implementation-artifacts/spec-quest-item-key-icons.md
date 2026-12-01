---
title: 'Custom icons for quest items and keys'
type: 'feature'
created: '2026-12-01'
status: 'done'
baseline_commit: '0c915ccc'
context:
  - '{project-root}/.claude/rules/meshy-mcp.md'
  - '{project-root}/Assets/_Game/Art/UI/Items/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Ten quest items and keys borrow the parchment icon of `Item_Recipe_AppleTroutSandwich` (the four notices, both Brann tallies, all four keys), and two more quest items (`Item_LadingSlips`, `Item_GangBundle`) have no icon. In the inventory they read as the same object.

**Approach:** Generate 9 icons with Meshy `text_to_image` (`nano-banana-pro`, the `Art/UI/Items` prompt template, gray background), each matching its item's description, import them with the existing icon settings, and assign them to the 12 item assets. The four notices share one icon (same object).

## Boundaries & Constraints

**Always:** Every line of the `Art/UI/Items` prompt template stays verbatim; only `{ITEM}` changes, with no ART_DIRECTION banned words. File names follow `Item_<Name>_Icon.png` in `Assets/_Game/Art/UI/Items/`. Import exactly like `Item_BoneComb_Icon.png` (Sprite, Single, no mipmaps, default-platform Max Size 256). Commit every `.png` with its `.meta`.

**Ask First:** Show Valentin all 9 icons before assigning any. Any Meshy spend past **120 credits** in all (planned 81 = 9 × 9).

**Never:** No OpenRouter / Unity `generate_image`. Don't change the three recipe items (`Item_Recipe_*` keep the parchment icon). Don't touch the unrelated working-tree changes (`LiberationSans SDF - Fallback.asset`, `Assets/_Recovery/`). No code changes.

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/Items/Quest/*.asset` -- the 12 item assets; `icon:` field holds the sprite reference
- `Assets/_Game/Art/UI/Items/` -- icon PNGs; `Item_BoneComb_Icon.png.meta` is the reference import
- `Assets/_Game/Art/UI/Items/CLAUDE.md` -- prompt template, `{ITEM}` examples table, generation call notes
- `Assets/_Game/ScriptableObjects/Items/CLAUDE.md` -- key / quest-item notes, still says "placeholder icon: the quarry key's"

## Tasks & Acceptance

**Execution:**
- [x] Meshy -- 9 × `meshy_text_to_image` (`nano-banana-pro`, 1:1), download each to a fresh scratchpad folder -- icons:

| File | Items | `{ITEM}` |
|---|---|---|
| `Item_CompanyNotice_Icon` | `Item_Notice_Farm/Hunting/Quarry/Timber` | a folded sheet of thick rough paper sealed with a dark brown wax seal pressed with a plain stamped mark, a thin cord around it |
| `Item_BrannsTally_Icon` | `Item_BrannsTally` | a small bundle of narrow scraps of rough paper marked with white chalk tally strokes, tied with dirty string |
| `Item_DockTally_Icon` | `Item_DockTally` | a small dark slate board in a worn wooden frame, covered in smudged white chalk tally strokes |
| `Item_LadingSlips_Icon` | `Item_LadingSlips` | a neat stack of blank printed forms of rough paper with a dark stamped mark at the head, edges slightly curled |
| `Item_GangBundle_Icon` | `Item_GangBundle` | a heavy bundle wrapped in dark waxed oilcloth, tied tight with rope in a cross |
| `Item_Key_QuarrySouthDoor_Icon` | `Item_Key_QuarrySouthDoor` | a large heavy wrought-iron door key with a square bow and a thick toothed bit, rust in the grooves |
| `Item_Key_GangBasement_Icon` | `Key_GangBasement` | a small blackened iron key with a round bow and a short simple bit |
| `Item_Key_GangTunnel_Icon` | `Key_GangTunnel` | a plain iron key with rough hand-filed teeth and visible file marks on the bit |
| `Item_Key_WarehouseCellar_Icon` | `Key_WarehouseCellar` | an aged iron key with an oval bow, threaded on a looped dark leather thong |

- [x] Show the 9 to Valentin; regenerate any rejected one within the cap
- [x] `Assets/_Game/Art/UI/Items/Item_*_Icon.png` -- copy the kept images in, import with the BoneComb settings (via `TextureImporter` in `execute_code`)
- [x] `Assets/_Game/Data/Items/Quest/*.asset` -- assign `icon` on the 12 items (load the `Sprite`, `SetDirty`, `SaveAssets`)
- [x] `Assets/_Game/Art/UI/Items/CLAUDE.md` -- record Meshy `text_to_image` `nano-banana-pro` as the icon generator (9 credits, 1024² on gray), add a key / slate / bundle row to the `{ITEM}` table
- [x] `Assets/_Game/ScriptableObjects/Items/CLAUDE.md` -- drop the "placeholder icon" note

**Acceptance Criteria:**
- Given the 12 quest assets, when their `icon` GUIDs are listed, then none points at `Item_Recipe_AppleTroutSandwich_Icon` and none is empty.
- Given the inventory filter / detail panel, when each item is shown, then its icon depicts the object its description names (notice, tally slips, slate, forms, bundle, four distinct keys).
- Given the three `Item_Recipe_*` assets, when compared before and after, then their icon is unchanged.

## Verification

**Commands:**
- `grep -L "f0196f5ff122a7b49b3a5ca12e564608" Assets/_Game/Data/Items/Quest/*.asset` -- expected: all 13 Quest assets listed (none use the parchment)
- `read_console` (errors) after the import -- expected: no new errors

**Manual checks:**
- The 9 new metas: `textureType: 8`, `spriteMode: 1`, `enableMipMap: 0`, default-platform `maxTextureSize: 256`

## Suggested Review Order

**Icon assignments**

- The four notices share one new icon (same object); start here.
  [`Item_Notice_Farm.asset:18`](../../Assets/_Game/Data/Items/Quest/Item_Notice_Farm.asset#L18)

- Each key now has its own icon matched to its description.
  [`Key_GangTunnel.asset:18`](../../Assets/_Game/Data/Items/Quest/Key_GangTunnel.asset#L18)

- Previously icon-less items get their first icon.
  [`Item_GangBundle.asset:18`](../../Assets/_Game/Data/Items/Quest/Item_GangBundle.asset#L18)

**Docs**

- Meshy `text_to_image` recorded as the icon generator; OpenRouter route marked do-not-use.
  [`CLAUDE.md:24`](../../Assets/_Game/Art/UI/Items/CLAUDE.md#L24)

- New `{ITEM}` examples and the wax-seal lesson.
  [`CLAUDE.md:101`](../../Assets/_Game/Art/UI/Items/CLAUDE.md#L101)

- Keys / quest items no longer borrow a placeholder icon.
  [`CLAUDE.md:241`](../../Assets/_Game/ScriptableObjects/Items/CLAUDE.md#L241)
