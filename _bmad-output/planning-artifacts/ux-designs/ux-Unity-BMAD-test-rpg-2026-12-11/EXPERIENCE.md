---
name: Echoes of the Fallen — game-wide UX
status: final
created: 2026-12-11
updated: 2026-12-13
design: ./DESIGN.md
form_factor: PC (Windows, Steam), mouse + keyboard, desk
sources:
  - ./.decision-log.md
  - ../../research/competitive-ui-ux-conventions-in-gothic-like-and-ui-2026-12-11/research.md
  - ../ux-Unity-BMAD-test-rpg-2026-11-26/EXPERIENCE.md
  - ../../../gdd.md
---

# EXPERIENCE.md — Echoes of the Fallen: game-wide UX

How every menu, world screen and HUD element behaves. The look is in [DESIGN.md](./DESIGN.md); token names such as
`{colors.danger}` point there. Both files win over any mockup, sheet or capture they link to. Decisions and their pick
codes (14A…) are in [.decision-log.md](./.decision-log.md); the comparison sheets are in [mockups/](./mockups/).

## Foundation

- **Platform:** PC, Windows x64, Steam. Mouse + keyboard first, at a desk. No controller layout in this spec.
- **Engine UI:** Unity 6.6 uGUI + TextMeshPro on one `UICanvas`. Reference resolution 1920 × 1080. The canvas scales with
  the screen from that reference (a `CanvasScaler` is added; see Accessibility).
- **Lineage:** a Gothic-like RPG. The rules the genre is known for are kept on purpose: no minimap, no quest markers, the
  map is an item the hero owns, the journal is the hero's own voice, the world does not stop for the inventory.
- **Reference screen:** the Inventory tab as built and accepted in game (entry 11). Every other screen carries its rows,
  card, tab strip and states.

## Information Architecture

### The hub (seven tabs)

One column on the left holds a tab strip of seven words. Each tab has its own key, and the same key closes it. Clicking
another word switches tabs without closing.

| Tab | Key | Column | Right side over the world |
|-----|-----|--------|---------------------------|
| Inventory | I | One list, TYPE filter in the heading, gold under the list | Item card beside the picked row; paper doll; quick bar docked |
| Journal | J | In progress (n) · Done (n) · Failed (n); quest rows | The quest as a diary page (14A) |
| Glossary | G | People · Places; people grouped by camp, TRAINER / TRADER / DEAD words | A page: hero-voice note and the quests the person appears in (16B) |
| Stats | P | Progression · Vitals · Attributes · Factions as name–value rows | Card for the picked attribute (18B) |
| Skills | K | Skills grouped by line, row word LEARNED / n LP / OUT OF REACH; learning points under the list | Skill card (19A) |
| Factions | O | Emblem, name, standing word | Faction page: Shunned cause and fix, rank, unlocked lore (the standing is in the row only) (20B) |
| Map | M | "Maps I carry" (owned maps only), key hints | The picked map on parchment (23A, 24A) |

Map is greyed while no map is carried; M then shows the toast "I have no map." Nothing is listed that the hero has not
met, found or owned (undiscovered factions show as greyed "? ? ?").

### World screens (two lists)

Opened by an interaction in the world, closed by Esc or by the same interaction key. Two lists at the screen edges, the
card in the lane between them (13A).

| Screen | Left list | Right list | Verbs |
|--------|-----------|------------|-------|
| Container / loot | The container | The player (gold under it) | Take / Put, Take All (R), Shift ×10 |
| Trade | The trader (their gold) | The player (gold) | Buy / Sell, Shift ×10 |
| Give | The asked items | The player | Give |
| Crafting at a station | Station column: "Cooking fire" / "Anvil", Experiment · Recipes | The player's materials for this station | Cook / Forge, craft count (21A, 22A) |

The anvil shows Recipes only. Crafting has no key: it opens at a station (entry 30).

### Menus

- **Esc menu** (26A): Resume · Save game · Load game · Options · Quit, in the column over the dimmed, paused world.
  Save / load and Options open in the same column.
- **Save / load** (27C): Save · Load words at the top, rows with a capture of the moment, slot name, region · level ·
  date · played; Load / Delete on the picked row.
- **Options** (38A): Game · Display · Audio · Controls · Interface · Accessibility; the picked row opens an explaining
  card with a live preview.
- **Main menu** (29B): Continue (with the newest save under it) · New game · Load game · Options · Quit.
- **Origin pick** (30B): origins as rows; the picked one as a page with its painting, bonus, skill and belongings; Begin.
- **Death** (28A): Load last save · Load quicksave · Restart (only with no save) · Quit to main menu.
- **Small panels:** confirm card, sleep card (entry 24), loading "Loading…" (31A).

### HUD

Corners are fixed (7A): vitals bottom left, quick bar bottom right, toasts on the right edge, subtitles and the dialogue
band bottom centre, focus name and prompt near the target. Nothing else is on screen in play.

## Voice and Tone

- **The journal is the hero's diary.** Entries are first person, past tense, plain ("Brann wants the tally checked. The
  count comes up short every dawn."). The open step's lead sits under NEXT in italics. No step ticks, no headings.
- **Glossary notes are the hero's opinion**, not encyclopaedia text.
- **Refusals speak as the hero, short:** "I have no map.", "Not here." (save refused with its reason). The toast heading
  NOT POSSIBLE names the kind; the line names the reason.
- **Labels are plain words, in the game's terms:** Take, Put, Buy, Sell, Give, Cook, Forge, Learn, Sleep, Cancel, Load.
  Numbers carry signs (+4, −2), states carry words (MISSING 1, OUT OF REACH, SHUNNED, in use).
- **Never a system word on screen:** no "slot 3 of 7", no IDs, no scene names (the save shows a region's display name).
- **Death is short and dry:** YOU ARE DEAD, then where the last save was.

## Component Patterns

Visual specs are in DESIGN.md → Components. Behaviour:

- **List row:** click picks it; double-click runs the primary verb (Equip / Use / Take / Buy…); right-click opens the
  context menu; drag to a paper-doll slot equips, to a quick-bar slot assigns, from the paper doll back onto the list
  unequips. Hover raises the row. One pick at a time across the list and the paper doll. Up / Down move the pick.
- **TYPE filter:** clicking the TYPE heading opens the types with counts; empty types cannot be picked; the cross clears
  the filter. The filter is kept while the tab stays open.
- **Framed card:** follows the picked row, its top level with the row, clamped inside the screen. It shows the item, its
  stats, the comparison with the equipped item of that slot (33A), the description and the verbs. No card when nothing is
  picked.
- **Comparison:** "Compared with <item> (equipped)" whenever the item would replace something worn. Nothing equipped in
  that slot: no comparison line.
- **Context menu** (34C): opens at the cursor on right-click; the item name on top; groups Equip / Use · Put on quick bar
  (submenu: slots 1–6 with what each holds; picking a held slot replaces it) | Split stack (stacks only) | Drop. Esc or a
  click outside closes it. Split stack asks for the count (default half; the new stack goes on the next row). On the
  two-list screens the same menu leads with Take / Put / Buy / Sell. Junk marking was replaced by the **Trade Goods**
  item type (items with no use, sold for little or much) and the trader's **Sell all trade goods (Ng)** button, which
  does not ask first.
- **Captions instead of tooltips** (32C): hovering or focusing a quick-bar slot, a paper-doll slot or a status icon writes
  its name in a caption (above the quick bar, under the slot, under the icon). There are no floating tooltips anywhere.
- **Tab strip:** clicking a word switches; the tab's key toggles it; Esc closes the hub.
- **Journal page:** the start entry and every step entry so far, in order; NEXT shows the open step's lead. A step's
  entry appears when the step is reached; the progress toast fires at the same time.
- **Crafting:** picking a recipe raises the materials it uses ("in use") in the right list; the craft count stops at what
  the materials allow. Experiment: picking an ingredient shows its card with "Add to the pot"; a filled well empties back
  on click; RESULT reads *Unknown result* until the mix matches a known recipe; Cook uses the pot.
- **Map:** wheel zooms, drag moves, Home shows the whole map. Picking another row of "Maps I carry" swaps the map. The map
  is never updated by play and shows no position (25A).
- **Save row:** picking shows Load / Delete on the row; Delete asks through the confirm card. Saving over a slot asks too.
- **Confirm card:** message, then the verbs on buttons; Enter confirms, Esc cancels. The destructive verb is never the
  Enter default when the loss is permanent (Delete save, Quit without saving).
- **Sleep card:** − / + change the hour to wake (SLEEP UNTIL HH:00 with the hour count); Sleep starts it; Cancel closes.
- **Options row:** sliders move with Left / Right and drag; choices cycle with the arrows; a change applies at once;
  Restore defaults per category asks first.
- **Dialogue band** (8A): options are rows with a number key cap; 1–9 or a click picks one; topics already asked are
  greyed; TRADE / TEACH tags open the trade or teach screens.

## State Patterns

- **Empty:** an empty list shows one grey line saying why ("Nothing here.", "I know no recipe for this fire.",
  "I have not written anything yet."). Empty paper-doll slots show their slot word.
- **Unavailable:** a row that cannot be used stays pickable, greyed, with the reason word (OUT OF REACH, MISSING n, "you
  have 18"). A disabled verb (Save in combat) shows its reason on the button line.
- **Selection:** one picked row per list; on the two-list screens the card belongs to the last list picked.
- **Hover vs focus:** mouse hover and keyboard focus look the same and drive the same caption.
- **New content:** a quest that gained an entry since the journal was last opened shows NEW ENTRY in torch on its row.
- **Loading:** "Loading…" bottom right on black (31A); nothing else.
- **Death:** the world freezes under a red wash; the death column appears; no HUD.
- **Paused:** the Esc menu, its sub-screens and the death screen pause the game (time stops, PAUSED word top right). The
  hub tabs, world screens and dialogue do not, unless the player turns on *Pause while menus are open* (42C).
- **Cursor:** whenever the cursor is free (any menu, tab, world screen or dialogue), world-space name and health labels
  hide.

## Interaction Primitives

| Action | Input |
|--------|-------|
| Open / close a tab | I, J, G, P, K, O, M (same key closes); Esc closes the hub |
| Esc menu | Esc in play; Esc in the menu resumes |
| Pick | Left click; Up / Down in lists |
| Primary verb | Double-click, or the card's button |
| Context menu | Right click |
| ×10 transfer | Shift + click on Take / Put / Buy / Sell |
| Take All | R on the container screen (never the same key as Store) |
| Quick bar | 1–6 in play; drag onto a slot from the inventory |
| Dialogue option | 1–9 or click |
| Confirm / cancel | Enter / Esc |
| Map | Wheel zoom, drag move, Home whole map |
| Quick save / load | F5 / F9 |

Every key above is remappable in Options → Controls (keyboard). Keys already used in play (E interact, R draw weapon, F
execute, C crouch, Space jump, Ctrl dodge, Shift sprint) keep their play meanings; R means Take All only while the
container screen is open.

## HUD & Diegetic UI

- **Non-diegetic, contextual.** The HUD is an overlay; it shows only what play needs now. Vitals stay; the quick bar stays;
  toasts, subtitles, focus names and prompts come and go.
- **Diegetic exceptions:** the map (an object the hero owns, drawn on parchment, with no live information) and the journal
  (written by the hero).
- **Information hierarchy:** health and stamina first (always on, bottom left); then the prompt and focus name of what the
  hero looks at; then the quick bar; then toasts (3 s hold, grouped cards with a heading, 10B); subtitles and barks at the
  bottom centre with the speaker's name (9C). The quest banner (start / done / failed) takes the top centre for a moment.
- **What hides:** the whole HUD hides during dialogue. World-space labels hide whenever the cursor is free. While the
  Inventory tab is open, the vitals dock under the paper doll and the quick bar docks in the column, so they stay visible.
  Toasts, the quest banner and subtitles stay above the open Inventory.
- **Player control:** each HUD element (vitals, quick bar, toasts, focus names, prompts, quest banner, status icons) can be
  turned off in Options → Interface, and the HUD scale set to 75–150 %.
- **Never shown:** minimap, compass, quest markers, a position on the map, enemy levels, damage numbers, quality tiers,
  carry weight.

## Input Schemes

- **Mouse + keyboard only** for this version. Mouse hover and keyboard focus are the same state.
- **Prompts** show the key in a key cap ([E]) and follow the player's bindings.
- **Remapping:** Options → Controls lists every action with its key; picking a row waits for a key; a key already taken
  is named and the player chooses to swap or cancel; Restore defaults per category.
- **Controller:** not designed. When it comes, glyphs replace key caps and the hub keeps the same tab order.

## Game Feel & Juice

UI feedback stays quiet and short:

- Toasts slide in from the right edge, hold 3 s, fade out; several at once stack as cards.
- The health bar shows pending damage in `{colors.health-pending}` that drains after the hit.
- The quest banner fades in at the top centre, holds, then fades.
- Picking a row, switching tabs and opening a context menu are instant (no transitions).
- Sound cues for open / close, pick and refusal go through `SfxPlayer` (choice of sounds not covered here).

## Accessibility Floor

- **Text size 100–200 %** (35B): only text grows; rows get taller, columns and cards widen to a cap; layout keeps its
  places. **HUD scale 75–150 %**. **The UI follows the screen resolution** so 4K keeps 1080p proportions.
- **Body text ≥ 18 px at 100 %**, quick-bar key digits excepted.
- **Contrast ≥ 4.5:1** for every text colour on slate, on a picked row and on the column over a bright sky (measured; danger
  and moss lightened, 36A). Disabled text is exempt and always comes with a word.
- **No colour-only signals:** every coloured state has a word or a sign, except a dialogue option already asked (grey only,
  decision-log entry 34).
- **Subtitles** on by default: Size Small 20 · Medium 25 · **Large 32 (default)** · Huge 40; Background 0–100 % (85 %
  default); Speaker names On / Off; Show barks On / Off (37B).
- **Pause while menus are open** (Accessibility, off by default): also pauses tabs and world screens (42C). Dialogue never
  pauses.
- **Every HUD element can be turned off**; remappable keys; the hover caption also shows on keyboard focus.
- Not covered yet: reduced motion (the only motion is toasts and banners), colour-blind modes (no meaning relies on hue),
  narration / screen reader.

## Responsive & Platform

- 16:9 is the reference. Other aspect ratios keep the column on the left, the HUD in its corners and the card beside the
  picked row; extra width goes to the world.
- Text size above about 140 % makes lists show fewer rows; no screen switches to a different layout.

## Key Flows

### Mira solves *Counted Twice* without a marker

Mira, a Gothic veteran on her first evening with the game, has just taken Brann's job.

1. The quest banner reads COUNTED TWICE at the top centre; a toast card under the quest title says the first entry was
   written.
2. She presses J. The Journal opens over the camp: In progress (1), the quest picked, the diary page on the right. The
   last paragraph says the count comes up short every dawn; NEXT: *Find out who has a key to the tithe barn.*
3. She closes the journal and walks; the HUD shows only her vitals and the quick bar. Near the reeve, his name appears over
   him and [E] Talk at the bottom.
4. In the dialogue band she picks "Who has a key to the barn?" with 1. The answer names a man she has never met.
5. G opens the Glossary: the reeve is listed under his camp; the stranger is not, since she has not met him.
6. **Climax:** at dawn she watches the barn herself, sees who comes out, and the journal fills its next paragraph in her
   hero's voice: she found the thief by looking, not by following an arrow. The banner reads COUNTED TWICE — DONE; the
   toast card adds the experience.

### Tomas loots and trades without leaving the world

Tomas plays long sessions and cares about speed.

1. He opens a chest with E. Two columns, the chest on the left, his items on the right; the world dimmed behind.
2. He presses R: everything moves to his list; the toast card RECEIVED lists what he took.
3. At the trader, he sorts by TYPE (Weapon) and picks a sword. The card says *Compared with Woodcutter's Axe (equipped)*:
   Slash damage 22 +4. He buys it; the trader's gold and his own update under each list.
4. His pockets hold a clay pipe and two spider legs (TYPE: Trade Goods); he presses *Sell all trade goods (14g)* once.
5. **Climax:** back in play he presses 1: the new sword is already on his quick bar, put there from the context menu's
   submenu. He never paused, and never saw a weight or a quality tier.

### Ana plays at 200 % text on a 4K screen

Ana needs large text.

1. In Options → Accessibility (row + card, live preview), she drags Text size to 200 %; the preview row grows as she drags.
2. Subtitles are already Large; she sets their background to 100 %.
3. The Inventory now shows fewer, taller rows; the card is wider; nothing overlaps.
4. **Climax:** in a bright midday scene a guard's bark appears at the bottom with his name above it, fully readable on its
   solid backing: she did not have to stop playing to read it.

## Inspiration & Anti-patterns

- **Kept from the lineage:** no markers, map as an object, hero's diary, the world goes on behind the inventory (Gothic
  1–2); quality-of-life from the research (quick bar in and out of the inventory, Take All on its own key, sell-all for trade goods,
  named comparisons).
- **Avoided:** the Gothic Remake inventory's boxed tab strip, lozenge rail and centred ornamented titles (too close, entry
  10); floating tooltips; grids with stack counts; colour-only states.
- Visual references are in [imports/](./imports/) (Gothic 3, Gothic Remake, Drova, Of Ash and Steel).

## Changes this spec asks of the game

Data and code the decisions above need, for the specs that build them:

- A `CanvasScaler` (scale with screen size, 1920 × 1080), a text-size setting and a HUD-scale setting.
- `UiSlate.Danger` → `#D4887E`, `UiSlate.Moss` → `#91A26D`; Source Sans 3 as the body font asset.
- Journal: the tab renamed, In progress / Done / Failed words, diary page (step entries already exist).
- Glossary (new): a "met" fact per person and place, and a hero-voice note for each.
- Map (new): owned map items, map art on parchment, the M key.
- Save: a screenshot in each save and a display name per region.
- Options: the six categories, subtitle settings, per-HUD-element toggles, remapping, Pause while menus are open.
- Inventory: Split stack, the quick-bar submenu, the Trade Goods type with Sell all (built), the comparison line.
- GDD corrections: K is Skills and crafting has no key; armour is the seven current slots.
