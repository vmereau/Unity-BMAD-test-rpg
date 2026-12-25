---
title: 'Readable items open as a sheet, a book or a slate'
type: 'feature'
created: '2026-12-25'
status: 'done'
baseline_commit: 'f13f8d52'
context:
  - '{project-root}/Assets/_Game/Scripts/UI/Inventory/CLAUDE.md'
  - '{project-root}/Assets/_Game/ScriptableObjects/Items/CLAUDE.md'
---

## Intent

**Problem:** Note 8 of the 2026-12-24 playtest: papers, notices and books can only be looked at as an icon with a description. A double-click
should open a small window that looks like the thing, with its text.

**Approach:** Any `ItemSO` can point at a `DocumentSO` (look, heading, pages, signature). In the Inventory tab, double-click, a **Read** row in the
right-click menu and a **Read** button on the card open `DocumentWindowUI`: a sheet, an open book (two facing pages) or a slate board.

## Boundaries

- Inventory tab only. In a container, at a trader and in the Give window a double-click still moves the item, and there is no Read.
- Reading sets no fact and changes no quest.
- Equip comes first, then Read, then Use: double-clicking a recipe now shows it instead of learning it at once. Its window has a **Learn** button
  (disabled once known); Use on the card, in the menu and on the quick bar still learn it directly.
- The Map of the Valley keeps its own tab (M).
- Text follows the text-size setting: a text too long for its page runs on to the next one, nothing is cut or shrunk.
- The three backgrounds are drawn by a script. They can be replaced in place by painted ones (no text in the picture).

## I/O matrix

| Case | Action | Expected |
|------|--------|----------|
| Sheet | Double-click a notice | Sheet with heading, text and signature; no page buttons when it fits |
| Book | Double-click the Old Ledger | Two facing pages; Next / Previous, or left / right (A / D, arrows) |
| Close | Esc, Close, or a click beside the page | Only the window closes, the Inventory stays open |
| Tab key | I or J while reading | Window closes with the tab |
| Learn | Learn on an unknown recipe | Recipe learned, one copy used up, window closes |
| Item gone | The item leaves the inventory while read | Window closes |
| Plain item | Double-click an apple core | As before |

## Documents

Folded Note, Brann's Grain Tally, Brann's Dock Tally (slate), Blank Bills of Lading, the Warden's four notices, the four recipes, the Old Ledger (book).

## Revision (2026-12-25, after the user read them)

- The texts looked printed: each writer now has a handwriting face (`DocumentHand`), and Brann's slate and slips are in grainy chalk.
- Voss's notices were written in aphorisms, which nothing in his character sheet asks for: rewritten as plain orders.
- The ledger's title is "Debts"; each man's account is a table (Cost, Paid, Owes), with a last page of what is still owed.

## Verification

- EditMode: 4,729 tests on the final game code, 4,727 passed; the 2 failures were a wrong check inside the new `DocumentTextTests`, corrected
  and run again (18 / 18). They turn through every document at 100 % and 200 % text size and find each letter shown exactly once, inside its page.
- Revision: full EditMode run 4,729 / 4,731, the 2 failures in the document tests. Two were the test's own measuring; the third, found on the rerun,
  was real ("Cost" touched "Paid" at 200 %) and is fixed; `DocumentTextTests` + `ItemContextMenuRulesTests` then 42 / 42. Pages looked at in Play at 100 %.
- Play (Test Sandbox): double-click, Read button, sheet / book / slate, page turning with arrows and A / D, Esc closing only the window, J and I while
  reading, the right-click Read row, a click on and beside the page, Learn on an unknown recipe, Learn disabled on a known one, the item removed while it is read.

## Later

- Painted backgrounds in place of the drawn ones (Tripo Studio), once the user agrees to the images and their cost.
