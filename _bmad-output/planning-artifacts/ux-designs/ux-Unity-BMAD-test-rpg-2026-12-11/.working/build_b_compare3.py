"""Slate & Bone comparison sheet 3: screen tabs (11) and item type filters (12), away from the Gothic Remake look.
Usage: python build_b_compare3.py <out.html>"""
import sys, pathlib, urllib.parse

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"
REF = "../../../../../docs/UI%20references/gothic%20remake%20inventory%20UI.webp"

ITEMS = [  # icon, name, badge, type, group, value
    ("Item_LeatherArmor_Icon.png", "Company Guard Armor", "", "Armor · Body Armor", "Armor", 25),
    ("Armor_TestHelmet_Icon.png", "Test Helmet", "", "Armor · Helmet", "Armor", 10),
    ("Item_Torch_Icon.png", "Torch", "", "Weapon · Off hand", "Weapons", 4),
    ("Item_ForagersStew_Icon.png", "Forager's Stew ×3", "", "Meal", "Meals", 8),
    ("Item_WorkersSandwich_Icon.png", "Worker's Sandwich ×3", "", "Meal", "Meals", 7),
    ("Item_Beer_Icon.png", "Beer ×3", "", "Drink", "Meals", 3),
    ("Item_BrownMushroom_Icon.png", "Brown Mushroom ×3", "", "Ingredient", "Ingredients", 1),
    ("Item_Onion_Icon.png", "Onion ×3", "", "Ingredient", "Ingredients", 1),
    ("Item_IronIngot_Icon.png", "Iron Ingot ×2", "", "Crafting Material", "Crafting Materials", 12),
    ("Item_Recipe_AppleMushroomSandwich_Icon.png", "Recipe: Apple Mushroom Sandwich", "", "Recipe", "Books & Recipes", 15),
    ("Item_BrannsTally_Icon.png", "Brann's Grain Tally", "quest", "Quest Item", "Misc", 0),
    ("Item_Key_QuarrySouthDoor_Icon.png", "Key to the South Face Door", "", "Key", "Misc", 0),
    ("Item_BoneDice_Icon.png", "Bone Dice ×3", "", "Trinket", "Misc", 6),
]
FILTERS = [("All", 13), ("Weapons", 1), ("Armor", 2), ("Potions", 0), ("Meals", 3), ("Ingredients", 2),
           ("Crafting Materials", 1), ("Books & Recipes", 1), ("Misc", 3)]
TABS = [("Inventory", "I"), ("Quests", "J"), ("Stats", "P"), ("Skills", "K"), ("Factions", "O"), ("Map", "M")]


def ic(f):
    return f"{ART}/Items/{urllib.parse.quote(f)}"


def row(it, sel=False, typed=True):
    icon, name, badge, typ, _, val = it
    b = f'<span class="bd"><i></i>{badge}</span>' if badge else ""
    t = f'<span class="ty">{typ}</span>' if typed else ""
    return (f'<div class="row{" sel" if sel else ""}"><span class="well"><img src="{ic(icon)}"></span>'
            f'<span class="nm">{name}{b}</span>{t}<span class="vl">{val}</span></div>')


def head(typed=True, type_html="Type"):
    t = f'<span class="ty">{type_html}</span>' if typed else ""
    return f'<div class="hd"><span class="nm">Name <em>▲</em></span>{t}<span class="vl">Value</span></div>'


def plain_list(items=ITEMS, sel=0):
    return "".join(row(it, i == sel) for i, it in enumerate(items))


DOLL = f'<div class="ph">Equipment</div><img class="doll" src="{ART}/Sprites/UI_EquipmentSilhouette.png">'
BAR = '<div class="qb">' + "".join(f'<span><b>{i}</b></span>' for i in range(1, 7)) + '</div>'


def stage(cls, top, body, extra="", foot="13 of 13 stacks"):
    """top = what sits above the list in the column; body = list area; extra = things outside the column."""
    return f'''<div class="crop"><div class="zoom"><div class="stage {cls}"><div class="world"></div>
 <div class="col">{top}<div class="list">{body}</div><div class="ft">{foot}</div>{BAR}</div>{DOLL}{extra}</div></div></div>'''


def opt(label, title, text, html):
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div>{html}</div>'


GOLD = '<div class="gold">Gold <b>142g</b></div>'

# ── 11 · screen tabs ────────────────────────────────────────────────────────────
def tabs_line():
    w = "".join(f'<span class="{"on" if i == 0 else ""}">{n}</span>' for i, (n, _) in enumerate(TABS))
    return f'<div class="tA">{w}</div>'


def tabs_title():
    rest = "".join(f'<span>{n}</span>' for n, _ in TABS[1:])
    return f'<div class="tB"><h1>Inventory</h1><div>{rest}</div></div>'


def tabs_legend():
    w = "".join(f'<span class="{"on" if i == 0 else ""}"><kbd>{k}</kbd>{n}</span>' for i, (n, k) in enumerate(TABS))
    return f'<div class="tC">{w}<span class="esc"><kbd>Esc</kbd>Close</span></div>'


T11 = [
    opt("11A", "Words on a line", "No boxes. Plain words on a hairline at the top of the column; the open screen is bone with the same "
        "bar as the selected row, the others are grey. Smallest change from today.",
        stage("t11 a", tabs_line() + GOLD + head(), plain_list())),
    opt("11B", "The title is the tab", "The open screen is the big heading; the other screens are a quiet row of words beside it. "
        "One element does two jobs, so the top of the column is the lightest of the three.",
        stage("t11 b", tabs_title() + GOLD + head(), plain_list())),
    opt("11C", "Key legend along the bottom", "The screens are listed with their keys in a strip at the bottom of the screen, "
        "the way the dialogue hints are. The column keeps only a heading. Teaches the shortcuts; furthest from any Gothic menu.",
        stage("t11 c", '<div class="tB"><h1>Inventory</h1></div>' + GOLD + head(), plain_list(), extra=tabs_legend())),
]

# ── 12 · item type filters ──────────────────────────────────────────────────────
def filt_words():
    w = "".join(f'<span class="{"on" if i == 0 else "off" if c == 0 else ""}">{n} <i>{c}</i></span>' for i, (n, c) in enumerate(FILTERS))
    return f'<div class="fA">{w}</div>'


def grouped():
    out, order = "", ["Weapons", "Armor", "Meals", "Ingredients", "Crafting Materials", "Books & Recipes", "Misc"]
    first = True
    for g in order:
        its = [it for it in ITEMS if it[4] == g]
        closed = g in ("Ingredients", "Crafting Materials")
        out += f'<div class="gh{" shut" if closed else ""}"><em>{"▸" if closed else "▾"}</em>{g}<i>{len(its)}</i></div>'
        if not closed:
            for it in its:
                out += row(it, first and g == "Armor", typed=False)
                if g == "Armor":
                    first = False
    return out


def type_menu():
    w = "".join(f'<div class="{"on" if n == "Meals" else "off" if c == 0 else ""}">{n}<i>{c}</i></div>' for n, c in FILTERS)
    return f'<div class="fC">{w}</div>'


MEALS = [it for it in ITEMS if it[4] == "Meals"]
SEARCH = '<div class="search">Search…</div>'
TOP12 = '<div class="tA"><span class="on">Inventory</span><span>Quests</span><span>Stats</span><span>Skills</span><span>Factions</span><span>Map</span></div>'

T12 = [
    opt("12A", "Words with counts", "The types are written out in two short lines under the gold, each with how many you carry. "
        "A type you carry none of is greyed out. No icons to learn, no tooltip needed.",
        stage("t12 a", TOP12 + GOLD + SEARCH + filt_words() + head(), plain_list(ITEMS[:11]))),
    opt("12B", "Grouped list, no filter at all", "The list is always sorted into type sections with a count; click a section heading to fold it "
        "(Ingredients and Crafting Materials are folded here). The Type column goes, names get its room. Sorting works inside each section.",
        stage("t12 b", TOP12 + GOLD + SEARCH + head(typed=False), grouped())),
    opt("12C", "The Type column is the filter", "Click the TYPE heading to open a short menu with counts; while a type is picked the heading "
        "says which, with a cross to clear it. Least on screen, but the filter is one click further away and easy to miss.",
        stage("t12 c", TOP12 + GOLD + SEARCH + head(type_html='Type: <b>Meals</b> <u>✕</u>'), plain_list(MEALS, 0) + type_menu(),
              foot="3 of 13 stacks")),
]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1100px;color:#b9bcc2;margin:6px 0 18px}
.now{display:flex;gap:24px;flex-wrap:wrap}.now figure{margin:0}.now img{height:330px;border:1px solid #444;display:block}
.now figcaption{color:#9a9da3;font-size:14px;margin-top:6px}
.opts{display:flex;flex-direction:column;gap:34px}
.ol{margin-bottom:8px;max-width:1150px}.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 70% 45%,#39424a 0,#1d2228 60%,#0d0f13 100%)}
.world:after{content:"";position:absolute;inset:0;background:#0B0D1299}
.col{position:absolute;left:70px;top:0;width:850px;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.ph,.tA,.tB h1,.tB div,.gh,.hd,.tC{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.ph{position:absolute;left:1560px;top:110px;font-size:26px}
.doll{position:absolute;left:1500px;top:230px;width:260px;height:700px;opacity:.9}
.gold{position:absolute;left:56px;color:#A7A9AC}.gold b{color:#E4DCC8;margin-left:8px}
.search{position:absolute;right:40px;width:230px;height:34px;border-bottom:1.5px solid #E4DCC880;color:#A7A9AC;padding:5px 2px}
.list{position:absolute;left:56px;width:754px;overflow:hidden}
.hd{position:absolute;left:56px;width:754px;height:30px;border-bottom:1px solid #E4DCC860;color:#A7A9AC;font-size:18px;display:flex;align-items:center}
.hd em{font-style:normal;font-size:11px;color:#E4DCC8}.hd b{color:#E4DCC8;font-weight:600}.hd u{text-decoration:none;color:#E0A35A;margin-left:6px}
.row{height:46px;display:flex;align-items:center;position:relative}
.row.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.well{width:42px;height:42px;margin-left:16px;border:1.5px solid #E4DCC88c;background:#0E1118;flex:none;display:flex}.well img{width:100%;height:100%;object-fit:contain;padding:2px}
.nm{position:absolute;left:66px;width:400px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.ty{position:absolute;left:480px;width:200px;color:#A7A9AC;white-space:nowrap}.vl{position:absolute;right:8px;text-align:right}
.hd .nm{left:66px}.hd .ty{color:#A7A9AC}.hd .vl{right:8px}
.bd{color:#A7A9AC;margin-left:12px}.bd i{display:inline-block;width:8px;height:8px;background:#E0A35A;transform:rotate(45deg);margin-right:8px;vertical-align:2px}
.ft{position:absolute;left:64px;top:914px;color:#A7A9AC;border-top:1px solid #E4DCC860;width:738px;padding-top:8px}
.qb{position:absolute;left:223px;top:960px;display:flex;gap:4px}.qb span{width:64px;height:64px;background:#0E1118;border:1.5px solid #E4DCC866;position:relative}
.qb b{position:absolute;right:4px;bottom:2px;font-size:12px;color:#A7A9AC;font-weight:400}
kbd{font:600 16px "Segoe UI",sans-serif;border:1.5px solid #E4DCC8aa;padding:1px 8px;margin-right:9px;color:#E4DCC8;background:#171B24;letter-spacing:0}
/* default vertical layout */
.gold{top:150px}.hd{top:186px}.list{top:218px;height:690px}
/* 11A words on a line */
.tA{position:absolute;left:56px;top:44px;width:754px;display:flex;gap:38px;border-bottom:1px solid #E4DCC860;height:54px;font-size:26px;color:#A7A9AC;align-items:center}
.tA .on{color:#E4DCC8;box-shadow:0 5px 0 -1px #E4DCC8;height:54px;display:flex;align-items:center}
.t11.a .gold,.t12 .gold{top:122px}.t11.a .hd{top:160px}.t11.a .list{top:192px;height:716px}
/* 11B title is the tab */
.tB{position:absolute;left:56px;top:36px;width:754px;display:flex;align-items:baseline;gap:34px}
.tB h1{margin:0;font-size:52px;font-weight:600;line-height:1;box-shadow:inset 0 -5px 0 #E0A35A00}
.tB div{display:flex;gap:26px;font-size:22px;color:#A7A9AC}
.t11.b .gold,.t11.c .gold{top:112px}.t11.b .hd,.t11.c .hd{top:150px}.t11.b .list,.t11.c .list{top:182px;height:726px}
/* 11C key legend */
.tC{position:absolute;left:0;right:0;bottom:0;height:50px;background:#0B0D12e6;border-top:1px solid #E4DCC850;display:flex;align-items:center;gap:40px;padding:0 70px;font-size:20px;color:#A7A9AC}
.tC .on{color:#E4DCC8;height:50px;display:flex;align-items:center;box-shadow:inset 0 4px 0 #E4DCC8}.tC .esc{margin-left:auto}
.t11.c .col{height:1030px}.t11.c .ft{top:880px}.t11.c .qb{top:926px}.t11.c .list{height:692px}
/* 12 shared */
.t12 .search{top:116px}
/* 12A words with counts */
.fA{position:absolute;left:56px;top:164px;width:754px;display:flex;flex-wrap:wrap;gap:8px 30px;line-height:30px}
.fA span{color:#A7A9AC;white-space:nowrap}.fA i{font-style:normal;font-size:16px;opacity:.75}
.fA .on{color:#E4DCC8;font-weight:600;box-shadow:0 3px 0 #E4DCC8}.fA .off{opacity:.42}
.t12.a .hd{top:250px}.t12.a .list{top:282px;height:626px}
/* 12B grouped */
.t12.b .hd,.t12.c .hd{top:166px}.t12.b .list,.t12.c .list{top:198px;height:710px}
.gh{height:40px;display:flex;align-items:center;font-size:21px;color:#E4DCC8;border-bottom:1px solid #E4DCC840;margin-top:6px;padding-left:8px}
.gh em{font-style:normal;width:26px;font-size:15px;color:#A7A9AC}.gh i{font-style:normal;color:#A7A9AC;margin-left:12px;font-size:18px}
.gh.shut{color:#A7A9AC}
.t12.b .nm{width:600px}
/* 12C type menu */
.t12.c .list{overflow:visible}
.fC{position:absolute;left:470px;top:-4px;width:260px;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:6px 0;z-index:3}
.fC div{height:38px;display:flex;align-items:center;padding:0 16px}.fC i{font-style:normal;margin-left:auto;color:#A7A9AC}
.fC .on{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}.fC .off{opacity:.42}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · tabs and filters</title><style>{CSS}</style>
<h2>What is being replaced</h2>
<p class="lead">Left: the Gothic Remake inventory. Right: our Inventory tab as built. Three things echo it: the boxed strip of capital
tabs with a filled active tab, the rail of lozenge icons hanging on the column's left edge, and the centred filter name over a rule with a
lozenge. Every option below drops all three; the list, the detail card and the paper doll stay as they are.</p>
<div class="now"><figure><img src="{REF}"><figcaption>Gothic Remake</figcaption></figure>
<figure><img src="{ART}/Previews/UI_Inventory_Preview.png"><figcaption>Ours today (key stat column already removed)</figcaption></figure></div>
<h2>11 · Screen tabs</h2>
<p class="lead">Six screens: Inventory, Quests, Stats, Skills, Factions, Map. Filters are left out of these three pictures so only the tabs differ.</p>
<div class="opts">{"".join(T11)}</div>
<h2>12 · Item type filters</h2>
<p class="lead">Nine types today. These three pictures all use tabs 11A so only the filter differs; any filter works with any tab choice.
A search field (already in your QoL list) is drawn top right in each.</p>
<div class="opts">{"".join(T12)}</div>'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
