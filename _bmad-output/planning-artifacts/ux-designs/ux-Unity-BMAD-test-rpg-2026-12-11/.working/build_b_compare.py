"""Slate & Bone comparison sheet: one question per section, only that thing changes."""
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent))
import build_directions as d

OUT = pathlib.Path(sys.argv[1])
d.ITEMS = [t[:8] + ("",) for t in d.ITEMS]
FLAM = (d.detail().replace(" · quality II", "").replace('<b class="ql">II</b>', "")
        .replace('<div class="pr"><span>Weight</span><span>4.5</span></div>', ""))
POTION = '''
<div class="dh"><div><div class="dn">Healing Draught</div><div class="dc">Potion · you carry 3</div></div></div>
<div class="cmp">Restores over time</div>
<div class="sr"><span>Health</span><span>+40</span><span></span></div>
<div class="sr"><span>Over</span><span>8 s</span><span></span></div>
<p class="desc">A bitter red brew from the camp healer. It works slowly: drink it before the fight, not during.</p>
<div class="pr"><span>Value</span><span>25 gold</span></div>
<div class="acts"><span class="btn pri">Use</span><span class="btn">Drop</span><span class="btn">Mark as junk</span></div>
<div class="hint"><kbd>Alt</kbd> hold for more detail &nbsp; <kbd>T</kbd> examine</div>'''


def inv(cls="", sel="Flamberge", card_top=316):
    det = FLAM if sel == "Flamberge" else POTION
    return f'''<div class="stage B V {cls}"><div class="world"></div><div class="ground"></div><div class="scrim"></div>
 <div class="col"><div class="tabs">{d.tabs()}</div><div class="ttl">All items</div><div class="rule"></div>
  <div class="sum"><span>Gold <b>312</b></span><span>17 kinds</span></div><div class="rail">{d.filters()}</div>
  <div class="tools"><span class="search">Search…</span></div>
  <div class="list">{d.colhead()}{d.rows(12, selected=sel, hover="Kite Wood Shield")}</div>
  <div class="foot"><span>12 of 17 kinds</span><span>Junk: 2 · worth <b>14</b></span><span><kbd>Q</kbd> <kbd>E</kbd> next tab</span></div>
  <div class="qb">{d.qbar()}</div><div class="when">Day 12 · 16:13</div></div>
 <div class="card" style="top:{card_top}px">{det}</div>
 <div class="ph">Equipment</div><div class="dollw"><div class="doll">{d.doll()}</div></div></div>'''


def hud(cls=""):
    return f'<div class="stage B V {cls}">{d.hud()}</div>'


def crop(stage, x, y, w, h, z):
    return (f'<div class="crop" style="width:{w * z}px;height:{h * z}px"><div style="zoom:{z}">'
            f'<div class="shift" style="left:{-x}px;top:{-y}px">{stage}</div></div></div>')


def opt(label, text, html):
    return f'<div class="opt"><div class="ol"><b>{label}</b> {text}</div>{html}</div>'


def sec(n, title, ask, opts, note=""):
    return (f'<div class="doc" id="q{n}"><h1>{n}. {title}</h1><p>{ask}</p>{f"<p><i>{note}</i></p>" if note else ""}</div>'
            f'<div class="opts">{"".join(opts)}</div>')


CSS = '''
.V .wt{display:none}.V .row{grid-template-columns:48px 1fr 150px 150px 70px}.an{display:none}
.crop{position:relative;overflow:hidden;border:1PX solid #E4DCC840}.shift{position:absolute}
.opts{display:flex;flex-wrap:wrap;gap:24px 20px;padding:0 20px 30px}.ol{font-size:15PX;color:#b9b2a2;margin:0 0 6PX}.ol b{color:#E0A35A;font-size:17PX;margin-right:6PX}
.doc{padding-bottom:6PX}.nav a{font-size:14PX}
/* headings: serif small caps */
.hserif .disp,.hserif .tab,.hserif .ttl,.hserif .dn,.hserif .ph{font-family:"Palatino Linotype","Book Antiqua",Georgia,serif;font-stretch:normal;text-transform:none;font-variant:small-caps;letter-spacing:2px}
.hserif .tab{font-size:21px}
/* body: serif */
.bserif{font-family:Georgia,Cambria,serif}
/* selected row: torch outline */
.selout .row.sel{background:#E0A35A22;color:#E4DCC8;box-shadow:inset 4px 0 0 #E0A35A,inset 0 0 0 1PX #E0A35A}
.selout .row.sel .ty,.selout .row.sel .bd{color:#A7A9AC}.selout .row.sel .bd-new{color:#E0A35A}.selout .row.sel .ic{border-color:#E4DCC870}
/* selected row: bone bar + lift */
.selbar .row.sel{background:#2c3342;color:#E4DCC8;box-shadow:inset 6px 0 0 #E4DCC8}
.selbar .row.sel .ty,.selbar .row.sel .bd{color:#A7A9AC}.selbar .row.sel .bd-new{color:#E0A35A}.selbar .row.sel .ic{border-color:#E4DCC8}
/* paper doll: framed panel on the right */
.dframe .dollw{background:#171B24f2;border:2px solid #E4DCC8;box-shadow:inset 0 0 0 5px #171B24,inset 0 0 0 6px #E4DCC850;top:120px}
.dframe .ph{top:136px;z-index:5}.dframe .sil{filter:brightness(1.15)}
/* paper doll: at its 2026-11-26 place (left), list in the middle, detail fixed on the right */
.dspec .dollw{left:40px;top:140px;background:#171B24f2;border:2px solid #E4DCC8;box-shadow:inset 0 0 0 5px #171B24,inset 0 0 0 6px #E4DCC850}
.dspec .ph{left:40px;top:156px;z-index:5}.dspec .sil{filter:brightness(1.15)}
.dspec .col{left:590px;width:830px}.dspec .card{left:1452px;top:150px!important;width:428px}
.dspec .scrim{background:#0b0d12b0}
/* HUD layouts */
.h2 .bars{left:790px;top:936px}.h2 .qbar{left:0;right:0;top:990px;text-align:center}.h2 .toasts{top:60px}
.h3 .qbar{left:0;right:0;top:990px;text-align:center}
.h3 .toasts{left:60px;right:auto;top:auto;bottom:120px;align-items:flex-start}.h3 .toast{border-right:0;border-left:3px solid #E4DCC8}
'''

S = []
S.append(sec(2, "Headings", "Tabs, screen title, item name and panel titles. Everything else is identical.", [
    opt("2A", "Condensed capitals (as in B1)", crop(inv(), 70, 0, 1310, 560, .7)),
    opt("2B", "Serif small caps", crop(inv("hserif"), 70, 0, 1310, 560, .7))]))
S.append(sec(3, "Body text", "Item rows, stat rows, descriptions. Headings stay condensed in both.", [
    opt("3A", "Sans (as in B1)", crop(inv(), 70, 280, 1310, 560, .7)),
    opt("3B", "Serif", crop(inv("bserif"), 70, 280, 1310, 560, .7))]))
S.append(sec(4, "Selected row", "Flamberge is selected; Kite Wood Shield is under the mouse.", [
    opt("4A", "Inverted: bone fill, dark text (as in B1)", crop(inv(), 110, 300, 800, 260, .75)),
    opt("4B", "Torch outline, row stays dark", crop(inv("selout"), 110, 300, 800, 260, .75)),
    opt("4C", "Bone bar on the left, row slightly raised", crop(inv("selbar"), 110, 300, 800, 260, .75))]))
S.append(sec(5, "Where the detail sits", "Each option shown twice: Flamberge selected (second row), then Healing Draught (tenth row).", [
    opt("5A", "Card follows the selected row — first selection", crop(inv(), 0, 0, 1920, 1080, .478)),
    opt("5A", "…second selection: the card has moved down", crop(inv(sel="Healing Draught", card_top=600), 0, 0, 1920, 1080, .478)),
    opt("5B", "Card at one fixed place — first selection", crop(inv(card_top=150), 0, 0, 1920, 1080, .478)),
    opt("5B", "…second selection: same place", crop(inv(sel="Healing Draught", card_top=150), 0, 0, 1920, 1080, .478))],
    "5B is what the research recommends: the same place on inventory, container, trade and crafting."))
S.append(sec(6, "Where the paper doll sits", "Same seven slots, silhouette and leader lines in all three.", [
    opt("6A", "Unframed on the right, over the world (as in B1)", crop(inv(), 0, 0, 1920, 1080, .478)),
    opt("6B", "On the right, in its own slate panel", crop(inv("dframe"), 0, 0, 1920, 1080, .478)),
    opt("6C", "On the left at its 2026-11-26 position; list in the middle; detail fixed on the right", crop(inv("dspec"), 0, 0, 1920, 1080, .478))],
    "6C keeps the finalized paper-doll layout untouched and covers most of the world."))
S.append(sec(7, "HUD layout", "Bars, quick bar and toasts. Focus name, prompt and subtitles do not move.", [
    opt("7A", "Split corners: bars bottom left, quick bar bottom right, toasts right edge (as in B1)", crop(hud(), 0, 0, 1920, 1080, .478)),
    opt("7B", "Centre stack: bars and quick bar bottom centre (as the game today), toasts top right", crop(hud("h2"), 0, 0, 1920, 1080, .478)),
    opt("7C", "Left cluster: bars bottom left with toasts stacking above them, quick bar bottom centre", crop(hud("h3"), 0, 0, 1920, 1080, .478))]))

nav = "".join(f'<a href="#q{n}">{n}. {t}</a>' for n, t in [(2, "Headings"), (3, "Body text"), (4, "Selected row"), (5, "Detail"), (6, "Paper doll"), (7, "HUD")])
html = f'''<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Slate & Bone — comparison 1</title>
<style>{d.px(d.BASE + d.B_CSS + CSS)}</style></head><body>
<div class="doc"><div class="nav">{nav}</div><h1>Slate &amp; Bone — comparison sheet</h1>
<p>Blue night slate is settled. Each section below changes one thing only, side by side. Answer with the labels (for example "2A, 3A, 4C, 5B, 6B, 7C").</p></div>
{d.px("".join(S))}</body></html>'''
(OUT / "b-compare-1.html").write_text(html, encoding="utf-8")
print("ok", len(html))
