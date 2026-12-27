# UI Metrics — measured layout and screen catalog

> Read when sizing a sprite for a screen, resolving a screen name into the sprites it needs (`/ui:create`), or
> after a layout change. Sprite catalog, prompt template and import recipe: `CLAUDE.md` (this folder).

---

## UI Metrics (1920×1080, origin top-left — measured 2026-10-22)

Re-measure with `UILayoutCapture.Measure` after any layout change and update this table. Sizes are 1080p canvas pixels:
the `UICanvas` `CanvasScaler` (Scale With Screen Size, 1920×1080, Expand) keeps them at every resolution. Measured at
100 % text size; at a larger text size (up to 200 %) texts grow, list rows get taller, cards / columns widen to their caps
and the toast stack drops its oldest cards when it outgrows its area (`Scripts/UI/CLAUDE.md` → UI scale settings).

| Screen | Element | Rect (x, y, w×h) | Notes |
|--------|---------|------------------|-------|
| HUD | Vitals | 60, 912, 340×113 | Slate & Bone 7A, bottom-left (spec-hud-slate-and-bone, `HudSlateLayoutBuilder`): status row 60,912 340×64 (cells 64, wells 40, icon 32, time 18 under, stack 18); HP 60,984 340×14; stamina 60,1002 340×14; XP 60,1020 340×5; ability cooldown slots right of the bars from 408,984, wells 40, step 46 (kick first; seconds Body 22 bold). Docked under the paper doll at 1474, bottom 1060 while the Inventory tab is open |
| HUD | Quick bar | 1470, 976, 390×60 | Bottom-right, 6 wells 60×60, gap 6, icon 48, bone key tab 18×18 (Barlow 16), stack count 18 bold |
| HUD | Interaction prompt | above target, ~223×133 with the execute row | Slate 90 % card, padding 12/18/10/10, key wells 32 (Barlow 20), verb 20, name / reason 18 |
| HUD | Clock | 1746, 24, 150×100 | Slate 85 %, 1 px bone edge, time Barlow 26 |
| HUD | Compass | 1638, 24, 100×100 | Same plate, gap 8 to the clock; letters on a 33 px circle, N torch, fixed pointer on the top edge |
| HUD | Toast cards | 1480, 300, 380×640 | Right edge, max 4 cards, gap 6; heading Barlow 18, lines 18, 3 px bone bar on the right |
| HUD | Bark subtitles | 460, 530, 1000×420 (bottom edge 950) | Bottom-centre column, max 3; name Barlow 20 torch, line 25, wraps at 964 |
| HUD | Quest banner | 460, 70, 1000×170 | Label Barlow 22 at top 22, flat bar 240×4 at 60, title Barlow 46 at 72 |
| HUD | Pickpocket meter | 770, 620, 380×100 | Title Barlow 18, flat track 340×8, notches 3×20, labels 18 |
| Menus | Tab bar | 96, 36, 798×52 | Slate & Bone strip inside the inventory column, drawn over the tab panels: 5 tabs 158×52, gap 2 on a bone plate, Barlow Condensed 24 caps (spec-inventory-slate-and-bone-proof) |
| Inventory | Equipment paper doll | 1396, 150, 496×800 | Unframed over the world. Header 1396,108 496×34 (Barlow Condensed 26 caps, centred); silhouette 260×700 at panel-local 118,74; 7 flat wells 88×88 (`UI_SlateWell`, 2 px edge, icon 84 %, caption 18 under, empty label 18 condensed) at the 2026-11-26 panel-local positions; dashed leader lines 2 px (3 px selected / valid) |
| Inventory | Column + item list | 70, 0, 850×1080 | Slate column (2 px bone edges). Screen tabs: seven words at 126,44 (font 24, height 54, gap 26, MAP greyed, 4 px bone bar under the open one, hairline 754 wide at y 98); column header 126,122 754×30 (TYPE heading at x 450 = the filter: chevron, or the picked type + torch cross); type menu 260 wide at 566,156, rows 38; list 126,154 754×750, rows 46 (icon well 42 at x 16 · name 66 w 370 · type 450 w 200 · value 694 w 52, all font 18); footer line 908, gold 914 (no stack count); quick bar docked centred at y 960 |
| Inventory | Detail card | 944, beside the selected row, 430 wide | Height hugs its content; top = the selected row's top, kept inside y 20–1060; y 150 for an equipped item. 2 px bone edge + 1 px hairline 6 px out |
| Container / Trade / Give | 2 slate columns + card | columns 30, 0 and 1200, 0, each 690×1080 (Give: the left one only) | spec-two-list-screens-slate-and-bone, layout 13A: title word at 28,44 in the column (Barlow Condensed 26, height 54, 4 px bone bar under it, hairline 634 wide at y 97); Take All ("R" key well 30 + "TAKE ALL" condensed 20) at the title line's right end; column header 28,122 634×30 (NAME / TYPE / VALUE, trader's list PRICE); list 28,154 634×750, `InventoryRow` 46 tall (name 66→316, type 330 w 200, value 574 w 52, font 18); footer line 908; gold at 914 under the player's and the trader's lists only |
| Container / Trade / Give | Detail card | 745, level with the picked row of either list, 430 wide | Height hugs its content, kept inside y 20–1060 and at the nearest end of a list when the row is scrolled away; Give: always shown, hint "Select an item to give." + Give / Cancel inside, at the list top while nothing is picked |
| Journal | Column | 70, 0, 850×1080 | In progress / Done / Failed words at y 122 (20 px, gap 26), rows 46 from y 160 |
| Journal | Page | 968, 60, 880×960 | Padding 44; title 40, state line 20, prose 20, NEXT 18 |
| Glossary | Column | 70, 0, 850×1080 | People / Places words at y 122 (gap 26), list 126,160 754×744: group headings 52 (18 px grey capitals over a hairline), rows 46 (name 20 at x 24, row word 18 grey capitals right, 220 wide) |
| Glossary | Page | 968, 60, 880 × 240–960 | Fits its content (min 240, max 960, then scrolls). Padding 44; title 40, group · role line 20 grey, note 20, APPEARS IN 18 over a hairline, quest links 40 high |
| Map | Column | 70, 0, 850×1080 | `MapSlateLayoutBuilder` (spec-map-tab): list 126,122 754 wide, rows 46 (`StatsRow`, no heading); hairline at y 980, key hints at 132,992 (caps 30 high, Barlow 18; words body 18 grey; fixed widths) |
| Map | Frame | 968, 120, 904 × 714 | Slate fill, 2 px bone edge, hairline 6 px out; viewport 880 × 690 inset 12 (parchment fill, mask), map art fitted whole, zoom 1–3× |
| Character / Skills / Factions | Column | 70, 0, 850×1080 | `HubTabsSlateLayoutBuilder` (spec-stats-skills-factions-slate-and-bone): list 126,122 754 wide (to y 1040; Skills to 904), group headings 52 (Glossary heading prefab), rows 46: name 20 at x 24, right value body 20 (Stats) or word 18 grey capitals 240 wide (Skills, Factions); Factions rows: emblem well 42 at x 16, name at x 72. Skills: "Learning points" 18 grey + value bold at 134, 914 |
| Character / Skills | Card | 944, level with the picked row, 430 wide (600 at large text) | Hugs its content, kept inside y 20–1060 (`DetailCardFollowerUI`); padding 20: title 28 capitals, sub line 18 grey, italic 18 grey, body 18 bone, label / value lines 18, closing section over a 38 % hairline (heading 18 grey capitals) |
| Factions | Page | 968, 60, 880 × 240–960 | Fits its content then scrolls. Padding 44; title 40, standing 18 capitals (danger for Hostile / Shunned), headed paragraphs (heading 18 grey capitals, 14 above; prose 20, line spacing 25) |
| Dialogue | Band | 440, bottom edge 1036, 1040 wide, height hugs content (top ≥ 500) | Slate & Bone 8A (spec-dialogue-panel-slate-and-bone, `DialogueSlateLayoutBuilder`): slate 95 % + 2 px bone edge + hairline 6 px out; padding 32/32/20/18; header 34 (name Barlow 26 torch); line / prompt 24 bone wrapping at 976 (10 / 4 lines max); options under a 38 % bone hairline, rows ≥ 40 (key cap 30, tag Barlow 18 torch outline, text 20), gap 2, list ≤ 250 then scrolls; `[SPACE] CONTINUE` (Barlow 20) bottom right on a line |
| Game menu | Window | 460, 80, 1000×920 | Centred column of 5 buttons 420×72 |
| Death screen | Column | 70, 0, 850×1080 over a `DeathWash` 65 % wash | Content at 54, 122: title heading 64 capitals, last-save line body 18 grey (wraps), word rows 56 tall (font 26) |
| Main menu | Bare words | 110, 220, 520 wide | Title heading 72, rows 64 tall (font 34, inset 28), Continue line body 18 grey under Continue; key art full screen + 45 % scrim |
| Origin pick | Rows / Page | rows 124, 52 (column 70, 0, 850×1080); page 968, 60, 880×960 | Rows column titled "New game"; page slate 95 % framed, padding 44, painting 320 wide, name 40, prose 20, Bonus / Skill 18–20, belongings under a hairline, Begin |
| Sleep card | Card | centred, 520 wide | Header body 18 grey, − / + wells 52, target heading 34, hours body 18 grey, `Sleep` / `Cancel` buttons (no key caps) |
| Loading | Text | right 80, bottom 70 | "Loading…" heading 28 grey on black |
| Confirm dialog | Window | 600, 380, 720×320 | Message font 32, Yes / No 220×72 |

Typography scale in use: HUD 18–26 (Slate & Bone: nothing under 18 except the 16 px key digits), body 25–32, headers 30–40, titles 64 (death) / 72 (main menu).

---

## Screen Catalog (what exists in code)

Use it to resolve a screen name into the sprites it needs. Elements come from `Scripts/UI/**/CLAUDE.md` —
re-check the owning file before relying on a count.

| Screen | Key | Elements (owning doc) | Sprites |
|--------|-----|-----------------------|---------|
| **HUD** | — | Vitals (status icons, health / stamina / XP bars), quick bar of **6** slots (key labels 1–6, stack counts), interaction prompt card `[E] <verb> <name>`, clock, toast cards, bark subtitles, quest banner, pickpocket meter, witness eye (`HUD/`) | Slate & Bone: `SlateWell`, `OutlineFrame`, flat colours (no generated sprites) |
| **Inventory** | I | Item grid, item detail panel, equipment paper doll (**7** slots around a silhouette: weapon, offhand, helmet, armor, ring ×2, necklace), context menu, tab bar (`Inventory/`) | `Panel`, `SlotWell`, `Button`, `Tab`, `EquipmentSilhouette` |
| **Container / loot** | E | Two grids + detail with Take / Put (Put hidden for corpse loot) (`Inventory/`) | `Panel`, `SlotWell`, `Button` |
| **Trade** | dialogue | Merchant + player grids, detail with Price / Sells for, Buy / Sell (`Inventory/`) | `Panel`, `SlotWell`, `Button` |
| **Journal** | J | In progress / Done / Failed words, quest rows, diary page (`Quest/`) | flat Slate & Bone (no sprite) |
| **Glossary** | G | People / Places words, group headings, rows with TRAINER / TRADER / DEAD words, page with Appears in links (`Glossary/`) | flat Slate & Bone (no sprite) |
| **Map** | M | one row per carried map, key hints, the picked map framed on parchment (wheel zoom, drag, Home) (`Map/`) | flat Slate & Bone + the map art (`Art/UI/Maps/`) |
| **Character** | P | Progression / Vitals / Attributes / Factions rows, attribute card (does, Trained / From equipment / Total, Asked for by) (`Screens/`) | flat Slate & Bone (no sprite) |
| **Skills** | K | Rows grouped by line with LEARNED / n LP / OUT OF REACH, skill card with Needs, learning points footer (`Skills/`) | flat Slate & Bone (no sprite) |
| **Factions** | O | Rows (emblem well, name, standing word; greyed "? ? ?" when undiscovered), page with Shunned causes, rank lines, lore (`Factions/`) | `SlateWell` |
| **Dialogue** | — | Slate band: NPC name, response text, `[SPACE]` Continue / End / Trade, option rows with key caps (1–9, 0), Trade / Teach tags, seen ones greyed (`Dialogue/`) | Slate & Bone: `SlateWell`, `OutlineFrame`, flat colours |
| **Game menu** | Esc | Resume / Save / Load / Options / Quit, save-slot list, confirm dialog (`Screens/`) | `Panel`, `Button` |
| **Death screen** | — | YOU ARE DEAD, last-save line, Load last save / Load quicksave / Restart (no save only) / Quit to main menu (`Screens/`) | flat Slate & Bone (no sprite) |
| **Loading** | — | Black, "Loading…" bottom right (`Screens/`) | none |
| **Crafting** (cooking / smithing) | E on a station | `CookingUI`, two-list Slate & Bone layout (spec-crafting-slate-and-bone; spec-crafting-player-side-left: materials column left at x 30, station column right at x 1200): station column (title + Experiment · Recipes words; 46 px recipe rows with a 190 px right word; or three 128 px wells at y 160, gap 26, RESULT 340, hint 392, Cook 460), materials column (`InventoryRow`), card in the lane with NEEDS + 36 px − / + stepper + 200 px button (`Scripts/UI/Crafting/CLAUDE.md`; systems: `Scripts/Crafting/CLAUDE.md`). `UILayoutCapture` keys `Crafting`, `CraftingExperiment` | `SlateWell`, `SlateWellDashed` (made locally) |
| **Main menu** | — | Game name, Continue (+ newest save line) / New game / Load game / Options / Quit as bare words on the key art; slate column for the save list / options (`MainMenuUI`, `Scenes/MainMenu.unity`; `Screens/`) | key art (`Art/UI/MainMenu/`) + flat Slate & Bone |
| **Origin pick** | New Game | Origin rows in the column, the picked one as a page: painting, name, description, Bonus / Skill, belongings, Begin (`OriginPickUI`; `Screens/`, art `Origins/`) | flat Slate & Bone + the origin paintings |
| **Options** | Game menu, main menu | Category words, 46 px `OptionRow` rows (name at x 22, control box 330 wide 16 from the right: slider 220 + value, ‹ value ›, or key cap) in a scroll, footer with Restore defaults, framed card 560 wide at x 968 beside the picked row (`OptionsUI`; `Screens/`) | none (flat Slate & Bone) |
| **Sleep** | E on a bed | Framed card: "Day N · HH:MM", − SLEEP UNTIL HH:00 + with the hour count, Sleep / Cancel, fade (`SleepUI`; `Screens/`) | flat Slate & Bone (no sprite) |
