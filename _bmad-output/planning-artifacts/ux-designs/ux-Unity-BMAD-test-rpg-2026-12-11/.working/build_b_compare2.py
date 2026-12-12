"""Slate & Bone comparison sheet 2: settled inventory + HUD, then dialogue, barks, toasts."""
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent))
import build_b_compare as c
d = c.d
OUT = pathlib.Path(sys.argv[1])
ART = d.ART

SCENE = f'<div class="world"></div><div class="ground"></div><img class="npc" src="{ART}/Sprites/UI_EquipmentSilhouette.png">'
OPTS = [("1", "", "The dock tally", "hov"), ("2", "Trade", "Show me your goods", ""), ("3", "Teach", "Teach me to pick locks", ""),
        ("4", "", 'Let me through <span class="bad">(50 gold · you have 12)</span>', "off"),
        ("5", "", "Who runs this camp?", "seen"), ("6", "", "Farewell", "")]


def dialogue(cls=""):
    rows = "".join(f'<div class="do {k}"><kbd>{n}</kbd>{f"<em class=tg>{t}</em>" if t else ""}<span>{x}</span></div>' for n, t, x, k in OPTS)
    return f'''<div class="stage B V {cls}">{SCENE}<div class="dscrim"></div>
 <div class="dlg"><div class="dname">Brann</div><div class="dline">You again. Make it quick, the foreman is watching.</div>
  <div class="dopts">{rows}</div><div class="dhint"><kbd>Esc</kbd> leave</div></div>
 <div class="subs"><b>Brann</b><span>You again. Make it quick, the foreman is watching.</span></div></div>'''


def bark(cls=""):
    return f'''<div class="stage B V {cls}">{SCENE}<div class="focus"><b>Dock Guard</b></div><div class="cross"></div>
 <div class="bark"><span>Hands off. That's Company property.</span></div>
 <div class="subs"><b>Dock Guard</b><span>Hands off. That's Company property.</span></div></div>'''


def ti(f):
    return f'<img src="{d.ic(f)}">'


T_ROWS = f'''<div class="toast">{ti("Item_IronIngot_Icon.png")}<span>Iron Ingot <i>×2</i></span></div>
<div class="toast">{ti("health potion.png")}<span>Healing Draught</span></div>
<div class="toast"><em>❖</em><span>Diary: <b>The Dock Tally</b> — crates checked 2 / 4</span></div>
<div class="toast"><em>◆</em><span>40 experience</span></div>
<div class="toast"><em>✕</em><span>You need the Smithing skill</span></div>'''
T_CARDS = f'''<div class="tc"><div class="tk">Received</div>
 <div class="tl">{ti("Item_IronIngot_Icon.png")}<span>Iron Ingot <i>×2</i></span></div>
 <div class="tl">{ti("health potion.png")}<span>Healing Draught</span></div></div>
<div class="tc"><div class="tk">❖ Diary · The Dock Tally</div><div class="tl"><span>Crates checked 2 / 4</span></div><div class="tx">+40 experience</div></div>
<div class="tc"><div class="tk">✕ Not possible</div><div class="tl"><span>You need the Smithing skill</span></div></div>'''


def toasts(cls="", body=T_ROWS):
    return f'<div class="stage B V tz {cls}"><div class="world"></div><div class="ground"></div><div class="toasts">{body}</div></div>'


CSS = '''
/* dialogue */
.B .dlg,.B .dscrim,.B .dhint,.B .bark{position:absolute}
.B .dlg{left:410px;bottom:44px;width:1100px;background:#171B24f2;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:20px 32px 18px}
.B .dname{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:2px;color:#E0A35A}
.B .dline{font-size:24px;margin:4px 0 14px}
.B .dopts{border-top:1PX solid #E4DCC860;padding-top:10px}
.B .do{display:flex;align-items:center;gap:14px;min-height:40px;padding:0 12px;font-size:20px}
.B .do kbd{background:#171B24;flex:none}
.B .do.hov{background:#2c3342;box-shadow:inset 6px 0 0 #E4DCC8}
.B .do.seen,.B .do.off{color:#A7A9AC}.B .do.seen:after{content:"✓ asked";margin-left:auto;font-size:14px;text-transform:uppercase;letter-spacing:1px}
.B .do .bad{color:#C96A5E}
.B .tg{font-style:normal;font-size:13px;text-transform:uppercase;letter-spacing:1px;border:1.5px solid #E0A35A;color:#E0A35A;padding:1px 7px;flex:none}
.B .dhint{right:32px;top:24px;color:#A7A9AC;font-size:15px}
.dscene .subs,.d1 .subs,.d3 .subs{display:none}
.d2 .dscrim{inset:0;background:linear-gradient(90deg,#0b0d12e6 0,#0b0d12a0 28%,transparent 48%)}
.d2 .dlg{left:120px;bottom:210px;width:640px;background:none;border:0;box-shadow:none;padding:0}
.d2 .dname,.d2 .dline,.d2 .dhint{display:none}.d2 .dopts{border:0}.d2 .do{text-shadow:0 0 4px #000,0 1px 0 #000}
.d2 .subs{top:900px}
.d3 .dlg{left:70px;top:0;bottom:0;width:600px;border-width:0 2px;box-shadow:inset 6px 0 0 #171B24,inset 7px 0 0 #E4DCC850,inset -6px 0 0 #171B24,inset -7px 0 0 #E4DCC850;padding:70px 40px 60px;display:flex;flex-direction:column}
.d3 .dname{font-size:40px;text-align:center;border-bottom:2px solid #E4DCC8;padding-bottom:10px}.d3 .dline{margin-top:26px;font-size:25px}
.d3 .dopts{margin-top:auto}.d3 .dhint{top:auto;bottom:22px;right:40px}
/* barks */
.B .bark{left:855px;bottom:826px;width:500px;text-align:center}
.B .bark span{display:inline-block;background:#171B24e6;border:1.5px solid #E4DCC8;padding:8px 18px;font-size:20px}
.B .bark:after{content:"";position:absolute;left:50%;bottom:-7px;width:12px;height:12px;margin-left:-6px;background:#171B24;border:solid #E4DCC8;border-width:0 1.5px 1.5px 0;transform:rotate(45deg)}
.k1 .subs,.k2 .subs{display:none}
.k2 .bark span{background:none;border:0;font-size:22px;text-shadow:0 0 5px #000,0 0 5px #000,0 1px 0 #000}.k2 .bark:after{display:none}
.k3 .bark{display:none}
/* toasts */
.tz .toasts{width:480px}
.B .tc{background:#171B24e6;border-right:3px solid #E4DCC8;padding:8px 14px 9px;min-width:300px}
.B .tk{font-size:13px;text-transform:uppercase;letter-spacing:1.5px;color:#A7A9AC}
.B .tl{display:flex;align-items:center;gap:10px;font-size:18px;padding:2px 0}.B .tl img{width:28px;height:28px}
.B .tx{font-size:15px;color:#E0A35A}
.t3 .toast{background:none;border:0;padding:3px 0;text-shadow:0 0 5px #000,0 0 5px #000,0 1px 0 #000}
'''

S = [c.sec(1, "Settled so far", "Your picks folded into one inventory and one HUD: condensed capitals, sans body, bone bar on the selected row, detail card beside the row, unframed paper doll, split-corner HUD. Nothing to answer here unless something looks wrong.", [
    c.opt("", "Inventory", c.crop(c.inv("selbar"), 0, 0, 1920, 1080, .478)),
    c.opt("", "HUD", c.crop(c.hud(), 0, 0, 1920, 1080, .478))])]
S.append(c.sec(8, "Dialogue", "Brann's line and the topic list. Same content in all three: a new topic under the mouse, a Trade and a Teach tag, an option you cannot pay, a topic already asked.", [
    c.opt("8A", "Band: one framed panel bottom centre holds the name, the line and the options (where the game has it today)", c.crop(dialogue("d1"), 60, 0, 1500, 1080, .6)),
    c.opt("8B", "Split: the line is a subtitle over the world, the options are a frameless list on the left", c.crop(dialogue("d2"), 60, 0, 1500, 1080, .6)),
    c.opt("8C", "Column: a slate column on the left, like the inventory; the speaker stays in view", c.crop(dialogue("d3"), 60, 0, 1500, 1080, .6))]))
S.append(c.sec(9, "Barks", "A line an NPC says outside a conversation (a guard warning you). The focus name is shown so you can see how they stack.", [
    c.opt("9A", "Slate bubble over the speaker (where the game has it today)", c.crop(bark("k1"), 560, 90, 900, 810, .66)),
    c.opt("9B", "Plain text over the speaker, no bubble", c.crop(bark("k2"), 560, 90, 900, 810, .66)),
    c.opt("9C", "Subtitle at the bottom with the speaker's name; nothing over the head", c.crop(bark("k3"), 560, 90, 900, 810, .66))],
    "9A and 9B cannot be read when the speaker is behind you; 9C can, and is the same place as dialogue subtitles."))
S.append(c.sec(10, "Toasts", "Right edge, as picked in 7A. The same five events in each: two pickups, a diary update with its experience, a refusal.", [
    c.opt("10A", "One slim row per event (as in B1)", c.crop(toasts(), 1300, 250, 620, 410, .95)),
    c.opt("10B", "Grouped cards with a small heading: pickups together, the diary update with its experience", c.crop(toasts(body=T_CARDS), 1300, 250, 620, 410, .95)),
    c.opt("10C", "Text only, no backing", c.crop(toasts("t3"), 1300, 250, 620, 410, .95))]))

nav = "".join(f'<a href="#q{n}">{n}. {t}</a>' for n, t in [(1, "Settled"), (8, "Dialogue"), (9, "Barks"), (10, "Toasts")])
html = f'''<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Slate & Bone — comparison 2</title>
<style>{d.px(d.BASE + d.B_CSS + c.CSS + CSS)}</style></head><body>
<div class="doc"><div class="nav">{nav}</div><h1>Slate &amp; Bone — comparison sheet 2</h1>
<p>Dialogue, barks and toasts. Answer with the labels (for example "8A, 9C, 10B").</p></div>
{d.px("".join(S))}</body></html>'''
(OUT / "b-compare-2.html").write_text(html, encoding="utf-8")
print("ok", len(html))
