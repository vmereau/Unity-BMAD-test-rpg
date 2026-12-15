---
name: Echoes of the Fallen — game-wide UI (Slate & Bone)
description: Visual identity of every menu, world screen and HUD element of the game, in the Slate & Bone direction.
status: final
created: 2026-12-11
updated: 2026-12-13
experience: ./EXPERIENCE.md
sources:
  - ./.decision-log.md
  - ../../research/competitive-ui-ux-conventions-in-gothic-like-and-ui-2026-12-11/research.md
  - ../ux-Unity-BMAD-test-rpg-2026-11-26/DESIGN.md
  - ../../../../Assets/_Game/Art/ART_DIRECTION.md
  - ../../../../Assets/_Game/Scripts/UI/UiSlate.cs
reference: 1920 × 1080; every size below is in pixels at that resolution
colors:
  slate: '#171B24'
  raised: '#232936'
  row-selected: '#2C3342'
  well: '#0E1118'
  scrim: '#0B0D12'
  bone: '#E4DCC8'
  text-second: '#A7A9AC'
  torch: '#E0A35A'
  moss: '#91A26D'
  danger: '#D4887E'
  disabled: '#5F636B'
  health-fill: '#B4483D'
  health-pending: '#6E2C26'
  stamina-fill: '#C9A24A'
  death-wash: '#4A2A28'
  parchment: '#D8C7A0'
  ink: '#3B2F22'
  map-water: '#3B4F63'
  map-water-fill: '#9FB0B4'
typography:
  heading-font:
    fontFamily: 'Barlow Condensed SemiBold'
    note: 'always capitals, letterSpacing 1.5px; SIL OFL'
  body-font:
    fontFamily: 'Source Sans 3'
    note: 'replaces the Liberation Sans placeholder; SIL OFL'
  map-font:
    fontFamily: 'IM Fell English Italic'
    note: 'the parchment map only; SIL OFL'
  tab:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 24px
  column-title:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 26px
  group-heading:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 18px
  card-title:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 28px
  page-title:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 40px
  banner-title:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 46px
  key-cap:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 18px
  body:
    fontFamily: '{typography.body-font.fontFamily}'
    fontSize: 18px
    note: 'the floor: no body text under 18 px (quick-bar key digits are the one exception)'
  row:
    fontFamily: '{typography.body-font.fontFamily}'
    fontSize: 20px
  prose:
    fontFamily: '{typography.body-font.fontFamily}'
    fontSize: 20px
    lineHeight: 1.5
  dialogue-line:
    fontFamily: '{typography.body-font.fontFamily}'
    fontSize: 24px
  subtitle:
    fontFamily: '{typography.body-font.fontFamily}'
    fontSize: 32px
    note: 'default Large; the player picks 20 / 25 / 32 / 40'
  subtitle-speaker:
    fontFamily: '{typography.heading-font.fontFamily}'
    fontSize: 26px
rounded:
  DEFAULT: 0px
spacing:
  column-x: 70px
  column-width: 850px
  column-padding: 54px
  two-list-left-x: 30px
  two-list-right-x: 1200px
  two-list-width: 690px
  lane-card-x: 745px
  row: 46px
  row-icon: 42px
  row-bar: 6px
  group-heading: 52px
  card-width: 430px
  card-padding: 20px
  card-hairline-gap: 6px
  page-x: 968px
  page-width: 880px
  page-padding: 44px
  well-small: 42px
  well-card: 84px
  well-slot: 88px
  well-quickbar: 60px
  well-pot: 128px
  edge: 2px
  hairline: 1px
components:
  tab-strip:
    typography: '{typography.tab}'
    gap: 26px
    color-idle: '{colors.text-second}'
    color-open: '{colors.bone}'
    open-mark: '4px {colors.bone} bar under the open word'
    rule: '1px {colors.bone} at 38 % under the strip'
  column:
    fill: '{colors.slate} at 92 %'
    edge: '{spacing.edge} {colors.bone} left and right'
    rect: '{spacing.column-x}, 0, {spacing.column-width} × 1080'
  list-row:
    height: '{spacing.row}'
    typography: '{typography.row}'
    hover: '{colors.raised}'
    selected: '{colors.row-selected} + {spacing.row-bar} {colors.bone} bar on the left'
  framed-card:
    fill: '{colors.slate}'
    edge: '{spacing.edge} {colors.bone} + {spacing.hairline} {colors.bone} at 31 % hairline {spacing.card-hairline-gap} outside'
    width: '{spacing.card-width}'
    padding: '{spacing.card-padding}'
  page:
    fill: '{colors.slate} at 95 %'
    edge: 'as {components.framed-card.edge}'
    rect: '{spacing.page-x}, 60, {spacing.page-width} × 960'
    padding: '{spacing.page-padding}'
  well:
    fill: '{colors.well}'
    edge: '1.5–2px {colors.bone} at 55 % (tinted per state)'
    sprite: 'UI_SlateWell (16 × 16, 2px white edge, sliced)'
  button:
    fill: '{colors.well}'
    edge: '1.5px {colors.bone}'
    disabled: 'text {colors.text-second}, edge {colors.bone} at 31 %'
  key-cap:
    fill: '{colors.well}'
    edge: '1.5px {colors.bone}'
    typography: '{typography.key-cap}'
  tag-word:
    typography: 'heading face 18 capitals'
    color: '{colors.torch}'
    edge: '2px {colors.torch}'
  badge:
    mark: '8px {colors.torch} square turned 45° (a drawn image)'
    word: '{colors.text-second}, body face'
  toast-card:
    width: 380px
    fill: '{colors.slate} at 90 %'
    edge: '3px {colors.bone} bar on the right'
    heading: 'heading face 18 capitals, {colors.text-second} ({colors.danger} for refusals)'
  subtitle:
    backing: '{colors.well} at 85 % (player setting 0–100 %)'
    speaker: '{typography.subtitle-speaker}, {colors.torch}'
    line: '{typography.subtitle}, {colors.bone}'
  vitals:
    health: '14px bar, {colors.health-fill} over a well track, 2px {colors.bone} edge; pending damage {colors.health-pending}'
    stamina: '14px bar, {colors.stamina-fill}'
    experience: '5px bar, {colors.bone} fill'
  parchment-map:
    paper: '{colors.parchment}'
    ink: '{colors.ink}'
    water: 'lines {colors.map-water}, fill {colors.map-water-fill}'
    names: '{typography.map-font.fontFamily}'
  context-menu:
    fill: '{colors.slate} at 97 %'
    edge: '{spacing.edge} {colors.bone} + hairline 4px outside'
    item-height: 42px
    separator: '1px {colors.bone} at 25 %'
---

# DESIGN.md — Echoes of the Fallen: game-wide UI (Slate & Bone)

The visual contract for every screen and HUD element. Behaviour lives in [EXPERIENCE.md](./EXPERIENCE.md). This file and
EXPERIENCE.md win over every mockup, comparison sheet or capture they link to. The reference screen is the Inventory tab
as built in Unity (`Assets/_Game/Art/UI/Previews/UI_Inventory_Preview.png`, accepted 2026-12-12). The decisions behind
each rule are in [.decision-log.md](./.decision-log.md); pick codes (for example 14A) name the option chosen on a
comparison sheet in [mockups/](./mockups/).

## Brand & Style

Night slate and bone. Menus are dark blue-black panels edged with thin bone lines, and the world stays visible beside
them: opening a menu does not leave the valley. Headings are condensed capitals; body text is a plain, readable sans.
Nothing is ornamental: no lozenge rails, no boxed tab strips, no centred titles over a rule with an ornament (these read
as the Gothic Remake inventory and are banned game-wide, entry 10). The one warm, hand-made surface is the map, because
it is an object the hero carries (23A). The UI never gives what the Gothic lineage withholds: no minimap, no quest
markers, no position on the map.

## Colors

| Token | Hex | Use | Not for |
|-------|-----|-----|---------|
| `slate` | `#171B24` | Columns, cards, pages, toasts, the dialogue band | — |
| `raised` | `#232936` | Row hover, rows a recipe uses | Text |
| `row-selected` | `#2C3342` | The picked row, the hovered menu item | — |
| `well` | `#0E1118` | Icon wells, slots, key caps, buttons, subtitle backing | Large surfaces |
| `scrim` | `#0B0D12` | Dims the world behind two-list screens, the Esc menu, options | Tabs (the world stays clear) |
| `bone` | `#E4DCC8` | Main text, edges, the selected bar, bar edges | — |
| `text-second` | `#A7A9AC` | Secondary text, column headings, idle tab words | — |
| `torch` | `#E0A35A` | Speaker names, NEXT label, NEW ENTRY mark, tags, the "new" badge | Body text in quantity |
| `moss` | `#91A26D` | Gains, met requirements, + differences | Anything that is not good news |
| `danger` | `#D4887E` | Refusals, MISSING, OUT OF REACH, Shunned / Hostile, Drop, − differences | Decoration |
| `disabled` | `#5F636B` | Greyed verbs, undiscovered "? ? ?" | Text that must be read (it always comes with a word) |
| `health-fill` / `health-pending` / `stamina-fill` | `#B4483D` / `#6E2C26` / `#C9A24A` | Vitals bars only | Text |
| `death-wash` | `#4A2A28` | The dark red wash of the death screen | — |
| `parchment` / `ink` / `map-water` / `map-water-fill` | `#D8C7A0` / `#3B2F22` / `#3B4F63` / `#9FB0B4` | The map only | Any other surface |

**Contrast (measured, WCAG, entry 27):** bone 9.26:1 and grey 5.37:1 at their worst (on a picked row); torch 5.76:1.
`danger` and `moss` were lightened (36A) from `#C96A5E` and `#8FA06A` so that they pass 4.5:1 on slate, on a picked row
and on the column over a bright sky (4.59:1 and 4.58:1 at worst); `UiSlate` holds the new
values (spec-slate-and-bone-final-colours-and-body-font). `disabled` stays below 4.5:1: disabled controls are exempt, and nothing disabled is
ever shown without a word that says why. No colour carries a meaning alone: every coloured state has a word or a sign
(+4, −2, MISSING 1, SHUNNED). One exception: a dialogue option already asked is only greyed (decision-log entry 34).

## Typography

Three faces, all SIL OFL (entry 30):

- **Barlow Condensed SemiBold**, always in capitals with 1.5px tracking: tabs (24), column titles (26), group headings
  (18), card titles (28), page titles (40), the quest banner (46), key caps (18), speaker names, tag words.
- **Source Sans 3** for everything read as text: body 18 minimum, rows and prose 20 (prose line height 1.5), dialogue
  lines 24, subtitles 32 by default (the player picks 20 / 25 / 32 / 40). It replaces the Liberation Sans placeholder.
- **IM Fell English Italic** for the names written on the parchment map only.

Marks a face lacks (◆ ◊ ▲ ● ✕ ✓) are drawn images (a rotated square, two strokes), never characters. The player's text
size setting (100–200 %) scales every text size above; it does not scale icons, wells or frames (35B).

## Layout & Spacing

Reference 1920 × 1080. The UI scales with the screen resolution from that reference, so 4K keeps the 1080p
proportions (this needs a `CanvasScaler`, which replaces the "no CanvasScaler" rule of the specs written so far). On top
of that, text size 100–200 % and HUD scale 75–150 % are player settings: rows grow taller, columns and cards widen up to a
cap, panels keep their places.

Three screen frames cover every screen:

1. **Hub column** (the seven tabs, the Esc menu, options, origin pick). A slate column at x 70, 850 wide, full height.
   The tab strip sits at the top (y 52, 46 tall). The list starts at y 122. A footer line at y 908 holds gold or
   learning points. The right two thirds stay over the world and hold the framed card, the page, the paper doll or the
   map.
2. **Two lists** (container / loot, trade, give, crafting). Two slate columns at x 30 and 1200, each 690 wide, over a
   dimmed world. The framed card sits in the centre lane at x 745, its top level with the picked row of either list,
   clamped to y 20–1060 (13A).
3. **No panel** (main menu, death wash, loading). Words straight on key art or a wash.

Lists use 46px rows with a 42px icon well; group headings take 52px. Cards are 430 wide with 20 padding; pages are 880
wide at x 968 with 44 padding. The HUD keeps its corners: vitals bottom left (x 60, 340 wide), quick bar bottom right
(60px wells, gap 6, right edge x 1860), toasts on the right edge (380 wide from y 300), subtitles bottom centre (max
1000 wide, bottom edge y 950), dialogue band bottom centre (x 440, 1040 wide, bottom y 1036, top never above y 500).

## Elevation & Depth

Flat. Depth comes from layering and edges, never from shadows or glows:

1. The world, sometimes dimmed by `scrim` (two-list screens, Esc menu, options).
2. Columns (slate at 92 %, bone edges left and right).
3. Framed cards and pages (opaque slate, a 2px bone edge and a hairline 6px outside it).
4. Context menus and the confirm dialog (same frame as cards, on top).
5. The feedback layer (toasts, quest banner, subtitles), which stays visible over the open Inventory.

A picked row is "raised" by fill and a bone bar, not lifted. Loading has its own canvas above everything.

## Shapes

Square corners everywhere (`rounded.DEFAULT` 0). Lines are 1px hairlines (bone at 25–38 %) or 2px bone edges.
Wells are squares with a bone edge. The only shapes that are not rectangles are drawn marks: the badge square turned
45°, the filter chevron and cross, the hero silhouette of the paper doll, and the map's lines.

## Components

- **Tab strip**: plain words on a hairline: INVENTORY · JOURNAL · GLOSSARY · STATS · SKILLS · FACTIONS · MAP, 24px,
  gap 26. The open tab is bone over a 4px bone bar, the others grey. MAP is `disabled` while no map is carried (11A,
  17C, 16B, entry 22).
- **List row**: icon well, name (with "×N" and badges), type in `text-second`, value right-aligned. Hover = `raised`.
  Picked = `row-selected` + 6px bone bar. Greyed rows (OUT OF REACH, undiscovered) keep their words in `text-second`.
- **Column header filter**: the TYPE heading opens a menu of types with counts (empty types greyed); while a type is
  picked the heading names it in bone with a torch cross (12C).
- **Group heading and sub-words**: group headings are small grey capitals over a hairline (THE COMPANY, THIEVERY,
  ATTRIBUTES). Sub-words (In progress (n) · Done (n) · Failed (n); People · Places; Experiment · Recipes;
  Save · Load; option categories) are 20px capitals on a hairline, the active one bone with a 3px bar.
- **Framed card**: icon well 84, title in heading capitals, category line, stat lines (label grey, value bone, signed
  differences moss / danger), italic description, price line, buttons. Its top is level with the picked row.
- **Comparison line**: "Compared with <item> (equipped)" in `text-second` under the card header; each value followed by
  its signed difference (+4 / −2 / "was Normal") (33A).
- **Page**: a framed panel for reading. Journal: title, a "giver · state" line, the entries as 20px paragraphs, then a
  hairline and NEXT (torch label) over the open step's lead in italics (14A). Glossary, Factions and origin pick use the
  same page.
- **Paper doll**: the 2026-11-26 spec's slots, silhouette, leader lines and states, unframed on the right over the
  world (6A), in slate tokens (`well`, `bone` edge, `torch` valid target).
- **Buttons and key caps**: `well` fill, 1.5px bone edge, square. Key caps show the key in heading capitals: [E], [1],
  [ENTER], [ESC], [SPACE].
- **Tag word** (TRADE, TEACH): heading capitals in torch with a 2px torch edge.
- **Badge**: a torch square turned 45° and a word ("new", "equipped"); the word carries the meaning.
- **Toast card** (10B): slate 90 %, a 3px bone bar on the right edge, a small heading (EXPERIENCE, RECEIVED, NOT
  POSSIBLE in danger, or the quest title), one to four 18px lines, an optional torch XP line.
- **Subtitle / bark** (9C): the speaker's name in torch capitals over the line on a `well` backing (85 % by default), at
  the bottom centre. Nothing is drawn over a speaker's head.
- **Dialogue band** (8A): framed slate band; speaker name torch 26; the line 24 bone; options under a hairline as rows
  with a key cap, an optional tag word and the text 20; an option already asked is greyed, with no word.
- **Vitals**: health and stamina 14px bars with a 2px bone edge on a well track; experience a 5px bone bar; no numbers
  on the bars. Status icons are 40px wells above the bars with an 18px time under each.
- **Quick bar**: six 60px wells, the key digit on a small bone tab in the top-left corner. The hovered slot's name is a
  caption above the bar (32C).
- **Prompt card, focus name, quest banner**: as built (spec-hud-slate-and-bone): the prompt's key in a 32px well with a
  bone edge, focus names in heading capitals with a dark underlay, the banner title 46 over a flat bar tinted per kind.
- **Context menu** (34C): framed card at the cursor; the item's name on top in grey capitals; verbs in groups split by
  hairlines; 42px items, hover = picked-row look; Drop last in `danger`; "Put on quick bar" opens a submenu naming the six
  slots and what each holds.
- **Crafting pot** (22A): three 128px wells in the station column; an empty well has a dashed edge and EMPTY under it.
  RESULT line: *Unknown result* in grey italics until the mix matches a known recipe.
- **Save row** (27C): a 112 × 63 capture of the moment of saving, the slot name in heading capitals, then region ·
  level · date · played; Load / Delete on the picked row.
- **Parchment map** (23A): ink on parchment, hatched mountains, trees as small rings, dashed roads, water lines in
  `map-water` over a `map-water-fill` wash, names in IM Fell English Italic. Framed like a card beside the column (24A). Nothing on it moves.
- **Sliders and choices** (Options): slider = a well track with a bone fill and the value at the right; choice =
  ‹ value › with grey arrows. The picked row opens a card that explains the setting and shows a live preview (38A).
- **Death screen** (28A): a dark red wash over the world, the column with YOU ARE DEAD (heading 64), a "Last save: …"
  line, then the choices as word rows.
- **Main menu** (29B): the game's name and the menu words straight on the key art, no panel; the newest save under
  Continue.

## Do's and Don'ts

- Do keep the world visible behind the hub tabs; dim it (scrim) only for two-list screens and the Esc menu.
- Do put a word with every coloured state, and a sign with every difference (except a dialogue option already asked: grey only).
- Do draw marks as images; never rely on a glyph the face may lack.
- Do keep every text ≥ 18px at 100 % (quick-bar key digits excepted).
- Do keep the parchment warm and everything else cold: the map is the only object-made surface.
- Don't use boxed tab strips, lozenge icon rails, or centred titles over a rule with an ornament.
- Don't round corners, add drop shadows, glows or gradients on panels.
- Don't show quest markers, a minimap, or the hero's position on the map.
- Don't show a quality tier or a weight anywhere (entry 3).
- Don't use `danger` or `moss` for anything but bad and good news.
