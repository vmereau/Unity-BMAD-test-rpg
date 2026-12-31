# CLAUDE.md — Art/UI/Items

> Item icon textures used by `ItemSO` icons (inventory, action bar, loot UI). Covers naming and the
> AI-generation prompt template. Use `/items:icon-prompt <item>` to get a ready-to-use prompt.
> **Icons only** — item models and their textures live in `Art/Items/<Name>/` (`/items:create` moves them
> there). Without a source icon, `Tools/Items/Generate Missing Icons` renders one from the world prefab — or,
> for the yield of a prefab in `Prefabs/Harvestables/`, from that harvestable (the real plant model).

---

## Naming & Import

- File name: `Item_<Name>_Icon.png` (PascalCase name, e.g. `Item_Lockpick_Icon.png`). Older files
  predate this rule: `sword.png`, `health potion.png`, `mana potion.png`, `Weapon_*_Icon.png` (`Axe`, `Flamberge`,
  `HuntingBow`, `big sword`), `Shield_*_Icon.png` (`KiteWoodShield`, `RoundWoodShield`), `Armor_*_Icon.png`, and the
  lower-case `Item_darkness_spider_head_Icon.png` / `Item_darkness_spider_leg_Icon.png`.
- Icons are 1024² sources on a flat neutral gray background (no alpha: the slot shows the gray square, as every
  existing icon does), imported with Max Size 256. Texture Type: Sprite (2D and UI).
- **Icons rendered from the 3D model** (no image generation, no credits): `Tools/Items/Render Icon From Model` on the
  selected `ItemSO` assets (`Editor/Items/ItemIconRenderer`, `Render(itemPath, objectEuler)` / `RenderMany`). It renders
  the world prefab's `Model` in a preview scene: orthographic camera at (30°, 35°), the object filling 80 %, warm key
  + cool fill + rim lights, 1024² on flat gray (124,124,124) like the generated icons, MSAA 8, then imports it with the
  recipe above and assigns `ItemSO.icon`. Flat objects (plate, book) read badly from 30°: tilt them toward the camera
  with `Quaternion.AngleAxis(-35, Quaternion.Euler(30,35,0) * Vector3.right).eulerAngles` as `objectEuler`; turn
  handles into view with a yaw (Tin Mug −60). Long weapons: `objectEuler` (39.67, 146.15, 56.95) shows them side-on along the
  diagonal. The camp trade goods use it. The older
  `Tools/Items/Generate Missing Icons` (`AssetPreview`, 128 px) stays for quick placeholders.
- `Item_MapOfTheValley_Icon.png` is drawn by `Tools/UI/build_map_art.py` from the map art (a folded sheet on the same
  grey), not generated: re-run the script when the map art changes.

---

## AI Generation

### Current: Tripo Studio

Icons are made in Tripo Studio through Claude in Chrome (`.claude/rules/tripo-studio.md`; ask Valentin and give the cost
first), not OpenRouter: Nano Banana Pro, 1:1, the prompt template below with the gray `{BACKGROUND}` line. Show the result,
then save it here as a real PNG, `Item_<Name>_Icon.png`. Import: Sprite, Single, no mipmaps, Clamp, Max Size 256 (as
`Item_BoneComb_Icon`). Earlier icons came from Meshy `text_to_image` with the same model and template (its MCP is off).
The `{ITEM}` phrases of every quest item / key icon are in
`_bmad-output/implementation-artifacts/spec-quest-item-key-icons.md`.

### Tripo notes (spec-wolf-loot)

Wolf pelt / raw / roasted meat icons: Tripo Studio in Chrome (`studio.tripo3d.ai/.../generate-image`), Nano Banana Pro, 1:1,
the same prompt template; it was 0 credits there (free quota) at the time. **Its download is a WebP saved as `image.png`**
(`%USERPROFILE%/Downloads`): Unity cannot read it ("File could not be read") — convert to a real PNG before import. Studio
images are not visible to the Tripo MCP (`tripo_list_image_assets` empty). A cooked version that must match the raw one:
give the raw icon as the input image and ask for the same object roasted (a text-only retry gave another shape).
**Tripo MCP models** (`tripo_image_to_model` from the icon, uploaded via `tripo_create_image_upload_grant` + PUT): Smart
Mesh Nexus v2 textured = **110 credits**, Nexus v1 (Studio's "P1.0") = **45**, both ~3k triangles at `face_limit` 3000 — the
Studio UI prices (100 per batch of 4) do not apply. Export FBX with `texture_packaging: zip` (one base-colour JPG), rename
to the builder layout (`<Name>.fbx`, `<Name>_texture.png`). The builder makes a plain `ItemSO`: food needs its script swapped to
`PotionItemSO` afterwards (same GUID, so the prefab and catalog keep it).

### Older route: Unity MCP `generate_image` — do not use (Valentin ruled out OpenRouter)

Kept for history only.

- **Test provider:** OpenRouter, model `google/gemini-2.5-flash-image` (Gemini 2.5 Flash Image).
  OpenRouter refuses image output (HTTP 402) when the account balance is under $1.
- Gemini does **not** produce real alpha — asking for transparency yields a painted checkerboard or a
  random flat color. Default to the solid gray background line below (matches existing icons);
  use the transparent line only with a provider/model that outputs alpha.
- Gemini ignores exact `width`/`height`; it returns a square image when the prompt asks for a
  square icon. Resize via the texture importer, not the prompt.

#### Call parameters (old route)

```
action: generate, provider: openrouter, mode: text,
model: google/gemini-2.5-flash-image,
width: 512, height: 512, transparent: false,
name: Item_<Name>_Icon, output_folder: Assets/_Game/Art/UI/Items
```

Then poll `action: status` with the returned `job_id`.

### Prompt template

Art direction (palette, materials vocabulary, banned words, icon lighting) comes from
`Art/ART_DIRECTION.md`. Keep every line **verbatim** across icons — consistency of
angle, light and wording is what makes the set read as one family. Only `{ITEM}` changes.

```
Square inventory icon for a dark medieval fantasy RPG in the style of Gothic 1 and 2.
Subject: {ITEM}.
Realistic hand-painted look, grounded and functional, worn and used, not heroic or ornate.
Muted earthy palette: aged iron, dark leather, weathered wood, browns, stone grays, mossy greens.
No saturated colors, no glow, no magical sparkle, no lens flare.
Single object, centered, three-quarter view angled diagonally from bottom-left to top-right,
filling about 80% of the frame, crisp readable silhouette.
Soft warm light from the upper left, like torchlight, with subtle shadows on the object only.
{BACKGROUND}
```

`{BACKGROUND}` — pick one:

| Use | Line |
|-----|------|
| Gemini / default | `On a flat solid neutral mid-gray background, no frame, no border, no text, no drop shadow.` |
| Alpha-capable model | `Isolated on a plain transparent background, no frame, no border, no text, no drop shadow.` |

### Writing `{ITEM}`

One phrase: **material + form + one or two wear/detail cues**, using the *Materials Vocabulary* and
avoiding the *banned words* of `Art/ART_DIRECTION.md` (magic items get a physical cue instead).

| Item | `{ITEM}` |
|------|----------|
| Lockpick set | `a small set of two crude iron lockpicks, one hook and one rake, with handles wrapped in dark worn leather` |
| Health potion | `a small rough glass vial stoppered with cork, filled with dark red liquid, a twine loop around the neck` |
| Key | `a heavy blackened iron key with a simple ring bow, slightly rusted` |
| Bread | `a dense round loaf of dark rye bread with a torn crust` |
| Ore | `a jagged chunk of raw dull-blue magic ore embedded in gray rock` |
| Pelt | `a rolled wolf pelt tied with a leather cord` |
| Letter | `a folded parchment letter sealed with cracked dark red wax` |
| Key on a thong (`Key_WarehouseCellar`) | `an aged iron key with an oval bow, threaded on a looped dark leather thong` |
| Slate (`Item_DockTally`) | `a small dark slate board in a worn wooden frame, covered in smudged white chalk tally strokes` |
| Bundle (`Item_GangBundle`) | `a heavy bundle wrapped in dark waxed oilcloth, tied tight with rope in a cross` |
| Note (`Item_AldricsNote`, nano-banana) | `a small scrap of rough yellowed paper folded twice into a narrow packet, unsealed, one corner torn, a few short lines of faded brown ink scrawl showing on the outer fold, a faint grease thumbprint` (came out a saturated yellow, thick as a block, with invented lettering: drop "thumbprint" and "scrawl" on a retry) |
| Hare meat | `the raw skinned hind leg of a mountain hare, long and lean, pale pink-red meat with a thin silvery membrane, a tuft of white and grey winter fur left round the foot` (the roasted one: an edit of the raw icon, so both keep the same shape) |

Each key gets its own `{ITEM}` from its description (size, bow shape, finish) so keys don't read alike. A wax seal
prompt with "a plain stamped mark" gave a cross on the seal (`Item_CompanyNotice_Icon`): name the mark if it matters.
