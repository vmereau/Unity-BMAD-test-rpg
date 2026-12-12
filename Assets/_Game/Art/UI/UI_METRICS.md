# UI Metrics — measured layout and screen catalog

> Read when sizing a sprite for a screen, resolving a screen name into the sprites it needs (`/ui:create`), or
> after a layout change. Sprite catalog, prompt template and import recipe: `CLAUDE.md` (this folder).

---

## UI Metrics (1920×1080, origin top-left — measured 2026-10-22)

Re-measure with `UILayoutCapture.Measure` after any layout change and update this table.

| Screen | Element | Rect (x, y, w×h) | Notes |
|--------|---------|------------------|-------|
| HUD | Health bar | 768, 928, 384×22 | Bottom-centre stack, 20 % of screen width |
| HUD | Stamina bar | 768, 961, 384×22 | |
| HUD | XP bar | 768, 988, 384×6 | No label |
| HUD | Action bar | 758, 996, 404×64 | 6 slots 64×64, gap 4, icon 52, key label font 10, stack font 12 |
| HUD | Interaction prompt | centre, ~147×61 | Auto-width card above target, key badge 32×32 |
| HUD | Toast stack | full width, y 236, h 100 | Upper third |
| Menus | Tab bar | 96, 36, 798×52 | Slate & Bone strip inside the inventory column, drawn over the tab panels: 5 tabs 158×52, gap 2 on a bone plate, Barlow Condensed 24 caps (spec-inventory-slate-and-bone-proof) |
| Inventory | Equipment paper doll | 1396, 150, 496×800 | Unframed over the world. Header 1396,108 496×34 (Barlow Condensed 26 caps, centred); silhouette 260×700 at panel-local 118,74; 7 flat wells 88×88 (`UI_SlateWell`, 2 px edge, icon 84 %, caption 18 under, empty label 18 condensed) at the 2026-11-26 panel-local positions; dashed leader lines 2 px (3 px selected / valid) |
| Inventory | Column + item list | 70, 0, 850×1080 | Slate column (2 px bone edges). Screen tabs as words at 126,44 (font 26, height 54, gap 38, 4 px bone bar under the open one, hairline 754 wide at y 98); column header 126,122 754×30 (TYPE heading at x 450 = the filter: chevron, or the picked type + torch cross); type menu 260 wide at 566,156, rows 38; list 126,154 754×750, rows 46 (icon well 42 at x 16 · name 66 w 370 · type 450 w 200 · value 694 w 52, all font 18); footer line 908, gold 914 (no stack count); quick bar docked centred at y 960 |
| Inventory | Detail card | 944, beside the selected row, 430 wide | Height hugs its content; top = the selected row's top, kept inside y 20–1060; y 150 for an equipped item. 2 px bone edge + 1 px hairline 6 px out |
| Container / Trade / Give | 2 slate columns + card | columns 30, 0 and 1200, 0, each 690×1080 (Give: the left one only) | spec-two-list-screens-slate-and-bone, layout 13A: title word at 28,44 in the column (Barlow Condensed 26, height 54, 4 px bone bar under it, hairline 634 wide at y 97); Take All ("R" key well 30 + "TAKE ALL" condensed 20) at the title line's right end; column header 28,122 634×30 (NAME / TYPE / VALUE, trader's list PRICE); list 28,154 634×750, `InventoryRow` 46 tall (name 66→316, type 330 w 200, value 574 w 52, font 18); footer line 908; gold at 914 under the player's and the trader's lists only |
| Container / Trade / Give | Detail card | 745, level with the picked row of either list, 430 wide | Height hugs its content, kept inside y 20–1060 and at the nearest end of a list when the row is scrolled away; Give: always shown, hint "Select an item to give." + Give / Cancel inside, at the list top while nothing is picked |
| Quest log | List | 96, 140, 480×800 | Started / Completed / Failed tabs 80 tall |
| Quest log | Info | 672, 140, 1152×800 | Header 160 |
| Character | Panel | 660, 140, 600×800 | Single centred column |
| Skills | Panel | 660, 190, 600×700 | List 220 wide · detail 332 wide |
| Factions | List | 96, 140, 480×800 | Title 70 + divider; rows 96 tall, gap 6: emblem well 80 (`SlotWell`, multiplier 32), name 28, standing 22 |
| Factions | Info | 672, 140, 1152×800 | Emblem well 128 at 24,16; name 40; standing 26; divider at 160; details scroll (text 25) |
| Dialogue | Panel | 410, 618, 1100×300 | Bottom band (bottom edge y 918); content column ~1034; name font 28 (torch), text 25 (parchment), advance button 36 tall |
| Game menu | Window | 460, 80, 1000×920 | Centred column of 5 buttons 420×72 |
| Death screen | Column | centred | Title font 96, 4 buttons 420×72, gap 18 |
| Confirm dialog | Window | 600, 380, 720×320 | Message font 32, Yes / No 220×72 |

Typography scale in use: HUD 10–12, body 25–32, headers 30–40, title 96.

---

## Screen Catalog (what exists in code)

Use it to resolve a screen name into the sprites it needs. Elements come from `Scripts/UI/**/CLAUDE.md` —
re-check the owning file before relying on a count.

| Screen | Key | Elements (owning doc) | Sprites |
|--------|-----|-----------------------|---------|
| **HUD** | — | Health / stamina / XP bars, action bar of **6** slots (key labels 1–6, stack counts), interaction prompt card `[E] <verb> <name>`, toast stack, speech bubbles (`HUD/`) | `BarTrack`, `BarFill`, `SlotWell`, `KeyBadge`, `Card` |
| **Inventory** | I | Item grid, item detail panel, equipment paper doll (**7** slots around a silhouette: weapon, offhand, helmet, armor, ring ×2, necklace), context menu, tab bar (`Inventory/`) | `Panel`, `SlotWell`, `Button`, `Tab`, `EquipmentSilhouette` |
| **Container / loot** | E | Two grids + detail with Take / Put (Put hidden for corpse loot) (`Inventory/`) | `Panel`, `SlotWell`, `Button` |
| **Trade** | dialogue | Merchant + player grids, detail with Price / Sells for, Buy / Sell (`Inventory/`) | `Panel`, `SlotWell`, `Button` |
| **Quest log** | J | Started / Completed / Failed tabs, quest list, quest info (`Quest/`) | `Panel`, `Tab`, `Button` |
| **Character** | P | Level, XP, learning points, HP, stamina, base stats, faction rank lines (`Screens/`) | `Panel` |
| **Skills** | K | Skill list rows, detail panel with requirement rows (`Skills/`) | `Panel`, `Button`, `SlotWell` |
| **Factions** | O | Faction rows (emblem, name, standing; "? ? ?" when undiscovered), details with emblem, rank lines, Shunned cause / fix, lore (`Factions/`) | `Panel`, `SlotWell` |
| **Dialogue** | — | NPC name, response text, Continue / End / Trade button, numbered topics (1–9, 0), choices (`Dialogue/`) | `Panel`, `Button` |
| **Game menu** | Esc | Resume / Save / Load / Options / Quit, save-slot list, confirm dialog (`Screens/`) | `Panel`, `Button` |
| **Death screen** | — | Title, Load last save / Load quicksave / Restart / Quit (`Screens/`) | `Button` |
| **Loading** | — | Black overlay "Loading…" (`Screens/`) | none |
| **Crafting** (cooking / smithing) | E on a station | `CookingUI`: station-materials grid, Experiment (3 ingredient slots, cooking only) / Recipes tabs, recipe rows + item card with Cook / Forge (`Scripts/UI/Crafting/CLAUDE.md`; systems: `Scripts/Crafting/CLAUDE.md`). `UILayoutCapture` key `Crafting` | not catalogued |
| **Main menu** | — | New Game / Continue / Load Game / Quit, shared save-slot list, confirm (`MainMenuUI`, `Scenes/MainMenu.unity`; `Screens/`) | not catalogued |
| **Origin pick** | New Game | One button per origin, artwork, name + details, Begin (`OriginPickUI`; `Screens/`, art `Origins/`) | not catalogued |
| **Options** | Game menu | Music / SFX volume slider rows (`OptionsUI`, Game Menu sub-panel; `Screens/`) | not catalogued |
| **Sleep** | E on a bed | "Day N, HH:MM" header, hour picker (− / +), "Sleep until HH:00 (N h)", Sleep button, fade (`SleepUI`; `Screens/`) | not catalogued |
