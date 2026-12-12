"""Slate & Bone comparison sheet 4: where the detail card sits between two item lists (container, trade, give).
Usage: python build_two_list_cards.py <out.html>"""
import sys, pathlib, urllib.parse

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"

CHEST = [  # icon, name, badge, type, value
    ("Item_Gold_Icon.png", "Gold ×30", "", "Gold", 1),
    ("Item_SaltPork_Icon.png", "Salt Pork ×2", "", "Food", 4),
    ("Item_Torch_Icon.png", "Torch", "", "Weapon · Off hand", 4),
    ("Item_Lockpick_Icon.png", "Lockpick ×3", "", "Tool", 5),
    ("Item_LadingSlips_Icon.png", "Lading Slips", "quest", "Quest Item", 0),
    ("Item_BoneDice_Icon.png", "Bone Dice", "", "Trinket", 6),
]
PLAYER = [
    ("Item_LeatherArmor_Icon.png", "Company Guard Armor", "", "Armor · Body Armor", 25),
    ("Weapon_Axe_Icon.png", "Woodcutter's Axe", "", "Weapon · One-handed", 18),
    ("Item_ForagersStew_Icon.png", "Forager's Stew ×3", "", "Meal", 8),
    ("Item_Beer_Icon.png", "Beer ×3", "", "Drink", 3),
    ("Item_Trout_Icon.png", "Trout ×2", "", "Ingredient", 2),
    ("Item_Onion_Icon.png", "Onion ×3", "", "Ingredient", 1),
    ("Item_IronIngot_Icon.png", "Iron Ingot ×2", "", "Crafting Material", 12),
    ("Item_BrannsTally_Icon.png", "Brann's Grain Tally", "quest", "Quest Item", 0),
    ("Item_Key_QuarrySouthDoor_Icon.png", "Key to the South Face Door", "", "Key", 0),
    ("Item_BoneComb_Icon.png", "Bone Comb", "", "Trinket", 5),
]
SHOP = [
    ("Shield_RoundWoodShield_Icon.png", "Round Wood Shield", "", "Weapon · Off hand", 40),
    ("Weapon_HuntingBow_Icon.png", "Hunting Bow", "", "Weapon · Bow", 60),
    ("Item_Arrow_Icon.png", "Arrow ×40", "", "Ammunition", 1),
    ("health potion.png", "Healing Draught ×4", "", "Potion", 30),
    ("Item_Bread_Icon.png", "Bread ×6", "", "Food", 3),
    ("Item_Apple_Icon.png", "Apple ×8", "", "Food", 2),
    ("Item_Recipe_AppleTroutSandwich_Icon.png", "Recipe: Apple Trout Sandwich", "", "Recipe", 20),
]
GIVE = [
    ("Item_Trout_Icon.png", "Trout ×2", "", "Ingredient", 2),
    ("Item_Onion_Icon.png", "Onion ×3", "", "Ingredient", 1),
    ("Item_BrownMushroom_Icon.png", "Brown Mushroom ×3", "", "Ingredient", 1),
    ("Item_Apple_Icon.png", "Apple", "", "Food", 2),
]

ROW_H, LIST_TOP = 46, 154


def ic(f):
    return f"{ART}/Items/{urllib.parse.quote(f)}"


def row(it, sel=False):
    icon, name, badge, typ, val = it
    b = f'<span class="bd"><i></i>{badge}</span>' if badge else ""
    return (f'<div class="row{" sel" if sel else ""}"><span class="well"><img src="{ic(icon)}"></span>'
            f'<span class="nm">{name}{b}</span><span class="ty">{typ}</span><span class="vl">{val}</span></div>')


def column(x, w, title, items, sel, gold, extra_head="", foot_extra=""):
    rows = "".join(row(it, i == sel) for i, it in enumerate(items))
    return f'''<div class="col" style="left:{x}px;width:{w}px">
 <div class="ct"><span>{title}</span>{extra_head}</div>
 <div class="hd"><span class="nm">Name</span><span class="ty">Type</span><span class="vl">Value</span></div>
 <div class="list">{rows}</div>
 <div class="ft"><span class="gold">Gold <b>{gold}</b></span>{foot_extra}</div></div>'''


def card(x, y, it, stats, desc, price_label, price, buttons, lean=""):
    icon, name, _, typ, _ = it
    st = "".join(f'<div class="st"><span>{a}</span><b class="{c}">{v}</b></div>' for a, v, c in stats)
    bt = "".join(f'<span class="bt{" dim" if d else ""}">{t}</span>' for t, d in buttons)
    pr = f'<div class="pr"><span>{price_label}</span><b>{price}</b></div>' if price_label else ""
    return f'''<div class="card {lean}" style="left:{x}px;top:{y}px"><div class="ch"><span class="cw"><img src="{ic(icon)}"></span>
 <div><div class="cn">{name.split(" ×")[0]}</div><div class="cc">{typ}</div></div></div>
 {st and f'<div class="sts">{st}</div>'}<div class="ds">{desc}</div>{pr}<div class="bts">{bt}</div></div>'''


def row_top(sel):
    return LIST_TOP + sel * ROW_H


def clamp(y, h=360):
    return max(20, min(y, 1060 - h))


def stage(body, cls=""):
    return f'<div class="crop"><div class="zoom"><div class="stage {cls}"><div class="world"></div>{body}</div></div></div>'


TAKE_ALL = '<span class="ta"><kbd>R</kbd>Take all</span>'
TORCH_STATS = [("Light radius", "8 m", ""), ("Burn time", "2 h", "")]
TORCH_DESC = "Pitch-soaked rags on a pine stave. Lights the way and keeps the small things back."
AXE_STATS = [("Slash damage", "18", "pos"), ("Strength needed", "12", "")]
AXE_DESC = "A felling axe with a nicked bit; the Company issues them to the clearing crews."
BOW_STATS = [("Pierce damage", "22", "pos"), ("Dexterity needed", "15", "neg")]
BOW_DESC = "Yew limbs and a waxed gut string. Light enough to carry all day."
TROUT_STATS = [("Heals", "+6 HP", "pos")]
TROUT_DESC = "Caught this morning below the weir. Better cooked."


# ── Option A · centre lane: columns at the screen edges, card centred in the lane ──────────────────
def a_container():
    L = column(40, 680, "Container", CHEST, 2, "30g", TAKE_ALL)
    R = column(1200, 680, "Inventory", PLAYER, -1, "142g")
    C = card(740, clamp(row_top(2)), CHEST[2], TORCH_STATS, TORCH_DESC, "Value", "4g",
             [("Take", False)])
    return stage(L + R + C, "A")


def a_trade():
    L = column(40, 680, "Hilda · Trader", SHOP, -1, "240g")
    R = column(1200, 680, "Inventory", PLAYER, 1, "142g")
    C = card(740, clamp(row_top(1)), PLAYER[1], AXE_STATS, AXE_DESC, "Sells for", "18g", [("Sell", False)])
    return stage(L + R + C, "A")


def a_give():
    L = column(40, 680, "Give to Brann", GIVE, 0, "142g")
    C = card(740, clamp(row_top(0)), GIVE[0], TROUT_STATS, TROUT_DESC, "", "", [("Give", False), ("Cancel", False)])
    return stage('<div class="dlg">Brann: "Bring me something for the pot."</div>' + L + C, "A")


# ── Option B · leans on its list: narrower columns, wide lane; the card hangs off the selected row ──
def b_container():
    L = column(40, 600, "Container", CHEST, 2, "30g", TAKE_ALL)
    R = column(1280, 600, "Inventory", PLAYER, -1, "142g")
    C = card(652, clamp(row_top(2)), CHEST[2], TORCH_STATS, TORCH_DESC, "Value", "4g", [("Take →", False)], "lean-l")
    return stage(L + R + C, "B")


def b_trade():
    L = column(40, 600, "Hilda · Trader", SHOP, -1, "240g")
    R = column(1280, 600, "Inventory", PLAYER, 1, "142g")
    C = card(1268 - 440, clamp(row_top(1)), PLAYER[1], AXE_STATS, AXE_DESC, "Sells for", "18g", [("← Sell", False)],
             "lean-r")
    return stage(L + R + C, "B")


def b_give():
    L = column(40, 600, "Give to Brann", GIVE, 0, "142g")
    C = card(652, clamp(row_top(0)), GIVE[0], TROUT_STATS, TROUT_DESC, "", "", [("Give", False), ("Cancel", False)],
             "lean-l")
    return stage('<div class="dlg">Brann: "Bring me something for the pot."</div>' + L + C, "B")


def opt(label, title, text, stages):
    caps = ["Container (a row of the container is picked)", "Trade (a row of your own list is picked)",
            "Give (one list; the card holds Give / Cancel)"]
    figs = "".join(f'<figure>{s}<figcaption>{c}</figcaption></figure>' for s, c in zip(stages, caps))
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div><div class="figs">{figs}</div></div>'


OPTS = [
    opt("13A", "Centre lane", "Both lists sit at the screen edges (680 wide each). The card always sits in the middle "
        "lane, same x for either list, its top level with the picked row. Symmetric and calm; the card says nothing about "
        "which way the item will go, the button does (Take / Put, Buy / Sell).",
        [a_container(), a_trade(), a_give()]),
    opt("13B", "Leans on its list", "Lists a little narrower (600), lane wider. The card hangs off the side of the list the "
        "picked row belongs to, joined to the row by the row's raised fill, so it reads as \"this row, opened\" like the "
        "Inventory tab. The button names the direction (Take →, ← Sell). The card jumps sides when you pick in the other list.",
        [b_container(), b_trade(), b_give()]),
]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
.now{display:flex;gap:24px;flex-wrap:wrap}.now figure{margin:0}.now img{height:300px;border:1px solid #444;display:block}
figcaption{color:#9a9da3;font-size:14px;margin-top:6px}
.opt{margin-bottom:46px}.figs{display:flex;flex-direction:column;gap:22px}.figs figure{margin:0}
.ol{margin-bottom:10px;max-width:1150px}.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 50% 45%,#39424a 0,#1d2228 60%,#0d0f13 100%)}
.world:after{content:"";position:absolute;inset:0;background:#0B0D1299}
.col{position:absolute;top:0;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.ct,.hd,.cn,.ta{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.ct{position:absolute;left:28px;right:28px;top:44px;height:54px;border-bottom:1px solid #E4DCC860;display:flex;align-items:center;font-size:26px}
.ct>span{height:54px;display:flex;align-items:center;box-shadow:0 5px 0 -1px #E4DCC8}
.ta{margin-left:auto;font-size:20px;color:#A7A9AC;display:flex;align-items:center}
kbd{font:600 16px "Segoe UI",sans-serif;border:1.5px solid #E4DCC8aa;padding:1px 8px;margin-right:9px;color:#E4DCC8;background:#171B24;letter-spacing:0}
.hd{position:absolute;left:28px;right:28px;top:122px;height:30px;border-bottom:1px solid #E4DCC860;color:#A7A9AC;font-size:18px}
.list{position:absolute;left:28px;right:28px;top:154px;height:750px;overflow:hidden}
.row{height:46px;position:relative;display:flex;align-items:center}
.row.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.well{width:42px;height:42px;margin-left:16px;border:1.5px solid #E4DCC88c;background:#0E1118;flex:none;display:flex}.well img{width:100%;height:100%;object-fit:contain;padding:2px}
.nm{position:absolute;left:66px;width:calc(100% - 330px);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.ty{position:absolute;right:76px;width:180px;color:#A7A9AC;white-space:nowrap;overflow:hidden}.vl{position:absolute;right:8px;text-align:right}
.hd span{position:absolute;top:4px}.hd .ty{color:#A7A9AC}
.bd{color:#A7A9AC;margin-left:12px}.bd i{display:inline-block;width:8px;height:8px;background:#E0A35A;transform:rotate(45deg);margin-right:8px;vertical-align:2px}
.ft{position:absolute;left:36px;right:36px;top:908px;border-top:1px solid #E4DCC860;padding-top:8px;color:#A7A9AC;display:flex}
.gold b{color:#E4DCC8;margin-left:8px}
.card{position:absolute;width:440px;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:18px 20px 16px}
.ch{display:flex;gap:16px;align-items:center;padding-bottom:12px;border-bottom:1px solid #E4DCC850}
.cw{width:84px;height:84px;border:1.5px solid #E4DCC88c;background:#0E1118;display:flex;flex:none}.cw img{width:100%;padding:3px}
.cn{font-size:28px;line-height:1.05}.cc{color:#A7A9AC;margin-top:4px}
.sts{padding:8px 0;border-bottom:1px solid #E4DCC850}.st{display:flex;justify-content:space-between;line-height:28px;color:#A7A9AC}
.st b{color:#E4DCC8;font-weight:600}.st b.pos{color:#8FA06A}.st b.neg{color:#C96A5E}
.ds{font-style:italic;color:#A7A9AC;padding:8px 0;border-bottom:1px solid #E4DCC850;line-height:1.25}
.pr{display:flex;justify-content:space-between;padding:8px 0 4px;color:#A7A9AC}.pr b{color:#E4DCC8}
.bts{display:flex;gap:10px;justify-content:center;margin-top:10px}
.bt{min-width:120px;text-align:center;border:1.5px solid #E4DCC8;background:#0E1118;padding:7px 14px}
/* B: the row's raised fill runs into the card */
.card.lean-l:before,.card.lean-r:before{content:"";position:absolute;top:-2px;width:42px;height:46px;background:#2C3342}
.card.lean-l:before{left:-42px}.card.lean-r:before{right:-42px}
.dlg{position:absolute;left:410px;top:960px;width:1100px;height:90px;background:#171B24aa;border:1px solid #E4DCC840;color:#A7A9AC;padding:30px 40px;font-style:italic}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · the card between two lists</title><style>{CSS}</style>
<h2>Today</h2>
<p class="lead">Container and trade today: two 6-column icon grids with the detail panel fixed in the middle column. The Give window
copies the trade screen with one grid. In both options below each grid becomes a slate column of Inventory rows (name, type, value),
the gold sits under each list, and the panel becomes the framed card that follows the picked row. Take All stays on R
(nothing else uses R on these screens). Shift still turns every action into ×10.</p>
<div class="now"><figure><img src="{ART}/Previews/UI_Container_Preview.png"><figcaption>Container (preview capture)</figcaption></figure>
<figure><img src="{ART}/Previews/UI_Trade_Preview.png"><figcaption>Trade (preview capture)</figcaption></figure></div>
<h2>13 · Where the card sits between two lists</h2>
<p class="lead">Same rows, same columns, same card in both; only the card's place and the lane width differ. Each option is shown
on the three screens it would change. Under the container list the gold is the total of the coins lying in it.</p>
{"".join(OPTS)}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
