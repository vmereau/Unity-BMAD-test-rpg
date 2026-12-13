"""Slate & Bone comparison sheet 10: tooltips, comparisons and the context menu.
Usage: python build_tooltips_sheet.py <out.html>"""
import sys, pathlib, urllib.parse

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"


def ic(f):
    return f"{ART}/Items/{urllib.parse.quote(f)}"


INV = [("Item_LeatherArmor_Icon.png", "Company Guard Armor", "Armor · Body Armor", 25, "equipped"),
       ("Weapon_Axe_Icon.png", "Woodcutter's Axe", "Weapon · One-handed", 18, "equipped"),
       ("sword.png", "Short Iron Sword", "Weapon · One-handed", 40, ""),
       ("health potion.png", "Health Potion ×4", "Potion", 30, ""),
       ("Item_ForagersStew_Icon.png", "Forager's Stew ×3", "Meal", 8, ""),
       ("Item_BrannsTally_Icon.png", "Brann's Grain Tally", "Quest Item", 0, "quest"),
       ("Item_BoneDice_Icon.png", "Bone Dice", "Trinket", 6, ""),
       ("Item_Onion_Icon.png", "Onion ×3", "Ingredient", 1, "")]
BAR = ["Weapon_Axe_Icon.png", "health potion.png", "Item_ForagersStew_Icon.png", "Item_Torch_Icon.png", None, None]
TABS = ["Inventory", "Journal", "Glossary", "Stats", "Skills", "Factions", "Map"]


def tabs():
    return '<div class="tabs">' + "".join(f'<span class="{"on" if n == "Inventory" else ""}">{n}</span>' for n in TABS) + "</div>"


def row(it, sel=False, hov=False):
    icon, name, typ, val, badge = it
    b = f'<span class="bd"><i></i>{badge}</span>' if badge else ""
    return (f'<div class="row{" sel" if sel else ""}{" hov" if hov else ""}"><span class="well"><img src="{ic(icon)}"></span>'
            f'<span class="nm">{name}{b}</span><span class="ty">{typ}</span><span class="vl">{val}</span></div>')


def inv_col(sel=-1, hov=-1):
    rows = "".join(row(it, i == sel, i == hov) for i, it in enumerate(INV))
    return (f'<div class="col">{tabs()}<div class="hd"><span class="nm">Name</span><span class="ty">Type</span>'
            f'<span class="vl">Value</span></div><div class="list">{rows}</div></div>')


def bar(hover=-1, x=1474, y=976):
    out = ""
    for i, b in enumerate(BAR):
        im = f'<img src="{ic(b)}">' if b else ""
        out += f'<div class="qs{" hov" if i == hover else ""}" style="left:{x + i * 66}px;top:{y}px"><span class="k">{i + 1}</span>{im}</div>'
    return out


def card(x, y, inner, w=440, cls=""):
    return f'<div class="card {cls}" style="left:{x}px;top:{y}px;width:{w}px">{inner}</div>'


def head(icon, name, cat):
    return (f'<div class="ch"><span class="cw"><img src="{ic(icon)}"></span><div><div class="cn">{name}</div>'
            f'<div class="cc">{cat}</div></div></div>')


def stats(lines):
    return '<div class="sts">' + "".join(
        f'<div class="st"><span>{a}</span><b class="{c}">{v}</b></div>' for a, v, c in lines) + "</div>"


def stage(body, hud=False):
    w = '<div class="world"></div>' + ('' if hud else '<div class="scrim"></div>')
    return f'<div class="crop"><div class="zoom"><div class="stage">{w}{body}</div></div></div>'


CURSOR = '<div class="cur" style="left:{x}px;top:{y}px"></div>'


# ── 32 · hover help where there is no card ──────────────────────────────────────────────────────────
def t32a():
    tip = '<div class="tip" style="left:1520px;top:900px"><b>Health Potion ×4</b><span>Heals 50 · <kbd>Alt</kbd> more</span></div>'
    return stage(bar(1) + tip + CURSOR.format(x=1560, y=1000) + '<div class="vit"></div>', hud=True)


def t32b():
    c = card(1290, 560, head("health potion.png", "Health Potion", "Potion · ×4") +
             stats([("Heals", "50", "pos")]) + '<div class="ds">A red tonic that mends wounds.</div>'
             '<div class="cd">Key 2 · right-click to clear the slot</div>', 430)
    return stage(bar(1) + c + CURSOR.format(x=1560, y=1000) + '<div class="vit"></div>', hud=True)


def t32c():
    cap = '<div class="cap" style="left:1474px;top:936px;width:390px">Health Potion ×4</div>'
    return stage(bar(1) + cap + CURSOR.format(x=1560, y=1000) + '<div class="vit"></div>', hud=True)


# ── 33 · comparison against what you wear ───────────────────────────────────────────────────────────
SWORD = head("sword.png", "Short Iron Sword", "Weapon · One-handed")
DESC = '<div class="ds">A short iron sword you hammered out yourself. Better balanced and keener than any shop blade.</div>'
BTNS = '<div class="bts"><span class="bt">Drop</span><span class="bt">Equip</span></div>'


def c33a():
    inner = (SWORD + '<div class="vs">Compared with <b>Woodcutter\'s Axe</b> (equipped)</div>' +
             stats([("Slash damage", "22 <em class=pos>+4</em>", ""), ("Strength needed", "10 <em class=pos>−2</em>", ""),
                    ("Speed", "Fast <em class=pos>was Normal</em>", "")]) + DESC + BTNS)
    return stage(inv_col(2) + card(968, 154 + 2 * 46, inner))


def c33b():
    a = SWORD + stats([("Slash damage", "22", "pos"), ("Strength needed", "10", ""), ("Speed", "Fast", "")]) + DESC + BTNS
    b = ('<div class="eq">Equipped</div>' + head("Weapon_Axe_Icon.png", "Woodcutter's Axe", "Weapon · One-handed") +
         stats([("Slash damage", "18", ""), ("Strength needed", "12", ""), ("Speed", "Normal", "")]))
    return stage(inv_col(2) + card(968, 154 + 2 * 46, a) + card(1440, 154 + 2 * 46, b, 420, "dimc"))


def c33c():
    inner = (SWORD + stats([("Slash damage", "22", "pos"), ("Strength needed", "10", ""), ("Speed", "Fast", "")]) + DESC +
             '<div class="cd">Hold <kbd>Shift</kbd> to compare with Woodcutter\'s Axe</div>' + BTNS)
    return stage(inv_col(2) + card(968, 154 + 2 * 46, inner))


# ── 34 · context menu ───────────────────────────────────────────────────────────────────────────────
def menu(items, x, y, title="", w=300):
    t = f'<div class="mt">{title}</div>' if title else ""
    out = ""
    for it in items:
        if it == "-":
            out += '<div class="sep"></div>'
            continue
        label, key, cls = it
        k = f'<span class="mk">{key}</span>' if key else ""
        out += f'<div class="mi {cls}"><span>{label}</span>{k}</div>'
    return f'<div class="menu" style="left:{x}px;top:{y}px;width:{w}px">{t}{out}</div>'


VERBS = [("Equip", "", "hov"), ("Put on quick bar", "1–6 ›", ""), ("Mark as junk", "", "new"), ("Split stack", "", "dim"),
         ("Drop", "", "")]


def m34a():
    return stage(inv_col(2) + menu(VERBS, 470, 280) + CURSOR.format(x=468, y=278))


def m34b():
    items = [("Equip", "", "hov"), ("Put on quick bar", "1–6 ›", ""), "-", ("Mark as junk", "", "new"),
             ("Split stack", "", "dim"), "-", ("Drop", "", "neg")]
    return stage(inv_col(2) + menu(items, 470, 280, "Short Iron Sword") + CURSOR.format(x=468, y=278))


def m34c():
    items = [("Equip", "", "hov"), ("Put on quick bar", "1–6 ›", ""), "-", ("Mark as junk", "", "new"), "-",
             ("Drop", "", "neg")]
    sub = menu([("Slot 1", "Woodcutter's Axe", ""), ("Slot 2", "Health Potion", ""), ("Slot 5", "empty", "hov"),
                ("Slot 6", "empty", "")], 770, 336, "", 330)
    return stage(inv_col(2) + menu(items, 470, 280, "Short Iron Sword") + sub + CURSOR.format(x=780, y=420))


def opt(label, title, text, st):
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div>{st}</div>'


S32 = [opt("32A", "Short line, more on a key", "After a 400 ms rest: the name and one line, beside the cursor. Hold Alt "
           "to grow it into the full card. Pinned nowhere.", t32a()),
       opt("32B", "The card itself", "After a 400 ms rest, the same framed card as in the menus (stats, description, "
           "a line of what the slot does), anchored to the slot, not the cursor.", t32b()),
       opt("32C", "A caption, no tooltip", "Nothing floats: the hovered slot's name is written above the bar. The full "
           "card only in the inventory.", t32c())]
S33 = [opt("33A", "In the card", "The card names what it compares against (Woodcutter's Axe, equipped) and puts the "
           "difference after each value, signed and coloured (+4, −2, was Normal).", c33a()),
       opt("33B", "Second card", "The equipped item's card stands dimmed beside the picked one, with an EQUIPPED heading; "
           "you compare by eye.", c33b()),
       opt("33C", "On a key", "The card stays plain; holding Shift turns it into 33A.", c33c())]
S34 = [opt("34A", "Plain list", "A small slate card at the cursor with the verbs that apply, one per row, hover = bone "
           "bar. Mark as junk and Split are new verbs (decision 2); Split only on stacks (greyed here).", m34a()),
       opt("34B", "Named and grouped", "The item's name on top, verbs in groups split by hairlines; Drop last, in danger "
           "red with its word.", m34b()),
       opt("34C", "Grouped, with a quick-bar submenu", "As 34B; Put on quick bar opens the six slots by name, so you "
           "pick the slot without dragging.", m34c())]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
.opt{margin-bottom:40px}.ol{margin-bottom:10px;max-width:1150px}
.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 60% 45%,#4a5059 0,#262a30 60%,#0d0f13 100%)}
.scrim{position:absolute;inset:0;background:#0B0D1240}
.col{position:absolute;left:72px;top:0;width:846px;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.tabs,.hd,.cn,.k,.mt,.eq{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.tabs{position:absolute;left:54px;right:36px;top:52px;height:46px;border-bottom:1px solid #E4DCC860;display:flex;gap:26px;font-size:24px;color:#A7A9AC}
.tabs span{display:flex;align-items:center}.tabs span.on{color:#E4DCC8;box-shadow:0 4px 0 -1px #E4DCC8}
.hd{position:absolute;left:54px;right:36px;top:122px;height:30px;border-bottom:1px solid #E4DCC860;color:#A7A9AC;font-size:18px}
.hd span{position:absolute;top:4px}
.list{position:absolute;left:54px;right:36px;top:154px}
.row{height:46px;position:relative;display:flex;align-items:center}.row.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}.row.hov{background:#232936}
.well{width:42px;height:42px;margin-left:16px;border:1.5px solid #E4DCC88c;background:#0E1118;flex:none;display:flex}.well img{width:100%;height:100%;object-fit:contain;padding:2px}
.nm{position:absolute;left:66px}.ty{position:absolute;right:76px;width:220px;color:#A7A9AC}.vl{position:absolute;right:8px}
.hd .nm{left:66px}.hd .ty{right:76px}.hd .vl{right:8px}
.bd{color:#A7A9AC;margin-left:12px}.bd i{display:inline-block;width:8px;height:8px;background:#E0A35A;transform:rotate(45deg);margin-right:8px;vertical-align:2px}
.qs{position:absolute;width:60px;height:60px;border:2px solid #E4DCC8b0;background:#0E1118d0}.qs img{width:100%;height:100%;padding:4px;object-fit:contain}
.qs.hov{border-color:#E4DCC8;box-shadow:0 0 0 2px #E4DCC8}
.k{position:absolute;left:-2px;top:-2px;background:#E4DCC8;color:#171B24;font-size:13px;padding:0 5px;line-height:17px}
.vit{position:absolute;left:60px;top:984px;width:340px;height:14px;border:2px solid #E4DCC8;background:linear-gradient(90deg,#B4483D 70%,#0E1118 70%)}
.vit:after{content:"";position:absolute;left:-2px;top:16px;width:340px;height:14px;border:2px solid #E4DCC8;background:linear-gradient(90deg,#C9A24A 55%,#0E1118 55%)}
.cur{position:absolute;width:0;height:0;border-left:11px solid transparent;border-right:11px solid transparent;border-bottom:26px solid #f2efe6;transform:rotate(-28deg);transform-origin:0 0;filter:drop-shadow(0 0 2px #000)}
.tip{position:absolute;background:#171B24f2;border:1.5px solid #E4DCC8;padding:8px 14px;display:flex;flex-direction:column;gap:2px;min-width:250px}.tip span{color:#A7A9AC}
kbd{font:600 14px "Segoe UI",sans-serif;border:1.5px solid #E4DCC8aa;padding:0 6px;color:#E4DCC8;background:#0E1118}
.cap{position:absolute;text-align:center;font-size:20px;color:#E4DCC8;text-shadow:0 1px 4px #000,0 0 10px #000}
.card{position:absolute;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:18px 20px 16px}
.card.dimc{opacity:.78}
.ch{display:flex;gap:16px;align-items:center;padding-bottom:12px;border-bottom:1px solid #E4DCC850}
.cw{width:84px;height:84px;border:1.5px solid #E4DCC88c;background:#0E1118;display:flex;flex:none}.cw img{width:100%;padding:3px}
.cn{font-size:28px;line-height:1.05}.cc{color:#A7A9AC;margin-top:4px}
.sts{padding:8px 0;border-bottom:1px solid #E4DCC850}.st{display:flex;justify-content:space-between;line-height:30px;color:#A7A9AC}
.st b{color:#E4DCC8;font-weight:600}.st b.pos{color:#8FA06A}.st em{font-style:normal;margin-left:8px;font-weight:400}em.pos{color:#8FA06A}
.ds{font-style:italic;color:#A7A9AC;padding:8px 0;line-height:1.25}.cd{color:#A7A9AC;padding:6px 0 0;font-size:17px}
.vs{color:#A7A9AC;padding:8px 0 0;font-size:17px}.vs b{color:#E4DCC8;font-weight:600}
.eq{color:#A7A9AC;font-size:16px;margin-bottom:8px}
.bts{display:flex;gap:10px;justify-content:center;margin-top:10px}.bt{min-width:120px;text-align:center;border:1.5px solid #E4DCC8;background:#0E1118;padding:7px 14px}
.menu{position:absolute;background:#171B24f7;border:2px solid #E4DCC8;box-shadow:0 0 0 4px #171B24,0 0 0 5px #E4DCC850;padding:6px 0}
.mt{color:#A7A9AC;font-size:16px;padding:6px 18px 8px;border-bottom:1px solid #E4DCC850;margin-bottom:4px}
.mi{height:42px;display:flex;align-items:center;padding:0 16px 0 22px;font-size:20px}.mi.hov{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.mi .mk{margin-left:auto;color:#A7A9AC;font-size:17px}.mi.dim span:first-child{color:#5f636b}.mi.neg span:first-child{color:#C96A5E}
.mi.new span:first-child:after{content:"new";margin-left:10px;font-size:14px;color:#E0A35A;text-transform:uppercase;letter-spacing:1px}
.sep{height:1px;background:#E4DCC840;margin:4px 12px}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · tooltips and context menu</title><style>{CSS}</style>
<h2>Tooltips, comparisons, the context menu</h2>
<p class="lead">The game has no tooltip today: a picked row opens the detail card, which already does most of a tooltip's job.
What is left is help on hover where there is no card (quick bar, paper-doll slots, HUD status icons, stat names), the
comparison with what you wear (decision 2 / R9: it must name what it compares against), and the right-click menu, which still
has its pre-Slate look. Keyboard: every hover help also shows on the focused element.</p>
<h2>32 · Help on hover where there is no card</h2><p class="lead">Shown on the quick bar in play (hovering the
Health Potion).</p>{"".join(S32)}
<h2>33 · Comparing with what you wear</h2><p class="lead">The Short Iron Sword picked, the Woodcutter's Axe equipped
(values sample).</p>{"".join(S33)}
<h2>34 · Right-click menu</h2><p class="lead">Right-click on the Short Iron Sword row. Verbs shown only when they
apply.</p>{"".join(S34)}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
