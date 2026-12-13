"""Slate & Bone comparison sheet 7: crafting (cooking: Experiment + Recipes; smithing: Recipes).
Usage: python build_crafting_sheet.py <out.html>"""
import sys, pathlib, urllib.parse

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"


def ic(f):
    return f"{ART}/Items/{urllib.parse.quote(f)}"


# real recipes (Data/Recipes) and item texts; counts and heal values are a sample
ING = {"Bread": "Item_Bread_Icon.png", "Onion": "Item_Onion_Icon.png", "Salt Pork": "Item_SaltPork_Icon.png",
       "Trout": "Item_Trout_Icon.png", "Apple": "Item_Apple_Icon.png", "Brown Mushroom": "Item_BrownMushroom_Icon.png",
       "Iron Ingot": "Item_IronIngot_Icon.png"}
HAVE = {"Bread": 3, "Onion": 3, "Salt Pork": 2, "Trout": 0, "Apple": 1, "Brown Mushroom": 3, "Iron Ingot": 2}
COOK = [  # name, icon, ingredients, desc, stat, count
    ("Worker's Sandwich", "Item_WorkersSandwich_Icon.png", ["Bread", "Onion", "Salt Pork"],
     "Dark bread, onion and salt pork. What the workers carry to the quarry.", ("Health", "+18 over 1 h"), "Cooked twice"),
    ("Forager's Stew", "Item_ForagersStew_Icon.png", ["Salt Pork", "Onion", "Brown Mushroom"],
     "Pork, onion and mushrooms from the woods, stewed until the bowl smells of smoke.", ("Health", "+30 over 2 h"),
     "Cooked once"),
    ("Apple Trout Sandwich", "Item_AppleTroutSandwich_Icon.png", ["Bread", "Apple", "Trout"], "", ("Health", "+20 over 1 h"),
     "Never cooked"),
    ("Apple Mushroom Sandwich", "Item_AppleMushroomSandwich_Icon.png", ["Apple", "Bread", "Brown Mushroom"], "",
     ("Health", "+16 over 1 h"), "Never cooked"),
]
FORGE = [("Short Iron Sword", "sword.png", ["Iron Ingot", "Iron Ingot"],
          "A short iron sword you hammered out yourself. Better balanced and keener than any shop blade.",
          ("Slash damage", "22"), "Forged once")]
ING_DESC = {"Bread": "A dense loaf of dark bread.", "Onion": "A dry-skinned onion from a camp garden. Sharp raw, sweet "
            "once it has seen a fire.", "Iron Ingot": "A bar of smelted iron, still rough from the mould. The stuff swords are made of."}

LX, RX, CW, CX, CARDW = 30, 1200, 690, 745, 430
ROW_H, LIST_TOP = 46, 154


def needs(recipe):
    out = {}
    for i in recipe[2]:
        out[i] = out.get(i, 0) + 1
    return out


def can_make(recipe):
    return min(HAVE[i] // n for i, n in needs(recipe).items())


def word(recipe):
    k = can_make(recipe)
    if k:
        return f"Can make {k}", ""
    miss = sum(max(0, n - HAVE[i]) for i, n in needs(recipe).items())
    return f"Missing {miss}", "neg"


def row(icon, name, w="", wcls="", sel=False, hi=False, dim=False):
    ww = f'<span class="rw {wcls}">{w}</span>' if w else ""
    return (f'<div class="row{" sel" if sel else ""}{" hi" if hi else ""}{" dim" if dim else ""}">'
            f'<span class="well"><img src="{ic(icon)}"></span><span class="nm">{name}</span>{ww}</div>')


def column(x, title, sub, head, rows, foot=""):
    s = ""
    if sub:
        s = '<span class="sw">' + "".join(f'<em class="{"on" if a else ""}">{t}</em>' for t, a in sub) + "</span>"
    f = f'<div class="ft">{foot}</div>' if foot else ""
    return (f'<div class="col" style="left:{x}px;width:{CW}px"><div class="ct"><span>{title}</span>{s}</div>'
            f'<div class="hd">{head}</div><div class="list">{rows}</div>{f}</div>')


def mats(station, used=(), sel=None):
    keys = ["Iron Ingot"] if station == "Anvil" else ["Bread", "Onion", "Salt Pork", "Apple", "Brown Mushroom"]
    rows = "".join(row(ING[k], f"{k} ×{HAVE[k]}" if HAVE[k] > 1 else k, hi=k in used, sel=k == sel) for k in keys)
    return column(RX, "Ingredients" if station != "Anvil" else "Materials", None,
                  '<span class="nm">Name</span>', rows)


def recipe_rows(lst, sel):
    return "".join(row(r[1], r[0], *word(r), sel=i == sel) for i, r in enumerate(lst))


def station_col(station, lst, sel, tab="Recipes"):
    sub = [("Experiment", tab == "Experiment"), ("Recipes", tab == "Recipes")] if station != "Anvil" else None
    title = "Cooking fire" if station != "Anvil" else "Anvil"
    return column(LX, title, sub, '<span class="nm">Recipe</span>', recipe_rows(lst, sel))


def need_lines(r):
    out = ""
    for i, n in needs(r).items():
        ok = HAVE[i] >= n
        out += (f'<div class="st"><span>{i}</span><b class="{"" if ok else "neg"}">{min(HAVE[i], 99)} / {n}'
                f'{"" if ok else " · missing " + str(n - HAVE[i])}</b></div>')
    return out


def recipe_card(r, verb, x, y, w=CARDW, wells=False):
    name, icon, ing, desc, stat, count = r
    nl = need_lines(r)
    if wells:
        ws = "".join(
            f'<div class="iw{" miss" if HAVE[i] < n else ""}"><span class="well big"><img src="{ic(ING[i])}"></span>'
            f'<small>{i}</small><b>{HAVE[i]} / {n}</b></div>' for i, n in needs(r).items())
        nl = f'<div class="iws">{ws}</div>'
    d = f'<div class="ds">{desc}</div>' if desc else ""
    dis = "" if can_make(r) else " dim"
    return (f'<div class="card" style="left:{x}px;top:{y}px;width:{w}px"><div class="ch"><span class="cw">'
            f'<img src="{ic(icon)}"></span><div><div class="cn">{name}</div><div class="cc">'
            f'{"Weapon · One-handed" if verb == "Forge" else "Meal"}</div></div></div>'
            f'<div class="sts"><div class="st"><span>{stat[0]}</span><b class="pos">{stat[1]}</b></div></div>{d}'
            f'<div class="gl">Needs</div><div class="sts">{nl}</div><div class="cnt">{count}</div>'
            f'<div class="bts"><span class="bt{dis}">{verb}</span></div></div>')


def item_card(name, x, y):
    return (f'<div class="card" style="left:{x}px;top:{y}px;width:{CARDW}px"><div class="ch"><span class="cw">'
            f'<img src="{ic(ING[name])}"></span><div><div class="cn">{name}</div><div class="cc">Ingredient</div></div>'
            f'</div><div class="ds">{ING_DESC.get(name, "")}</div><div class="bts"><span class="bt">Add to the pot</span>'
            f'</div></div>')


def stage(body, scrim=True):
    s = '<div class="scrim"></div>' if scrim else ""
    return f'<div class="crop"><div class="zoom"><div class="stage"><div class="world"></div>{s}{body}</div></div></div>'


def rt(i):
    return LIST_TOP + i * ROW_H


# ── 21 · Recipes ────────────────────────────────────────────────────────────────────────────────────
def r21a(station):
    lst, verb = (FORGE, "Forge") if station == "Anvil" else (COOK, "Cook")
    sel = 0
    used = needs(lst[sel]).keys()
    return stage(station_col(station, lst, sel) + mats(station, used) + recipe_card(lst[sel], verb, CX, rt(sel)))


def r21b(station):
    lst, verb = (FORGE, "Forge") if station == "Anvil" else (COOK, "Cook")
    sel = 0
    return stage(station_col(station, lst, sel) + recipe_card(lst[sel], verb, CX, rt(sel)), scrim=False)


def r21c(station):
    lst, verb = (FORGE, "Forge") if station == "Anvil" else (COOK, "Cook")
    sel = 0
    return stage(station_col(station, lst, sel) + recipe_card(lst[sel], verb, 790, 60, 640, wells=True), scrim=False)


# ── 22 · Experiment ─────────────────────────────────────────────────────────────────────────────────
POT = ["Bread", "Onion", None]


def pot_wells(big=True):
    ws = ""
    for i, it in enumerate(POT):
        if it:
            ws += f'<div class="pw"><span class="well pot"><img src="{ic(ING[it])}"></span><small>{it}</small></div>'
        else:
            ws += f'<div class="pw"><span class="well pot empty"></span><small>Empty</small></div>'
    return f'<div class="pots">{ws}</div>'


RESULT = ('<div class="res"><span>Result</span><b>Unknown result</b></div>'
          '<div class="hint">Double-click an ingredient to add it; right-click a slot to empty it.</div>'
          '<div class="bts"><span class="bt">Cook</span></div>')


def x22a():
    body = f'<div class="potbox">{pot_wells()}{RESULT}</div>'
    left = (f'<div class="col" style="left:{LX}px;width:{CW}px"><div class="ct"><span>Cooking fire</span>'
            f'<span class="sw"><em class="on">Experiment</em><em>Recipes</em></span></div>{body}</div>')
    return stage(left + mats("Fire", POT, sel="Onion") + item_card("Onion", CX, rt(1)))


def x22b():
    rows = ""
    for i, it in enumerate(POT):
        if it:
            rows += row(ING[it], it, f"Slot {i + 1}")
        else:
            rows += f'<div class="row empty"><span class="well"></span><span class="nm">Empty</span><span class="rw">Slot {i + 1}</span></div>'
    body = f'<div class="hd"><span class="nm">In the pot</span></div><div class="list">{rows}<div class="potfoot">{RESULT}</div></div>'
    left = (f'<div class="col" style="left:{LX}px;width:{CW}px"><div class="ct"><span>Cooking fire</span>'
            f'<span class="sw"><em class="on">Experiment</em><em>Recipes</em></span></div>{body}</div>')
    return stage(left + mats("Fire", POT, sel="Onion") + item_card("Onion", CX, rt(1)))


def x22c():
    keys = ["Bread", "Onion", "Salt Pork", "Apple", "Brown Mushroom"]
    rows = "".join(row(ING[k], f"{k} ×{HAVE[k]}" if HAVE[k] > 1 else k, hi=k in POT) for k in keys)
    left = column(LX, "Cooking fire", [("Experiment", True), ("Recipes", False)], '<span class="nm">Ingredients</span>', rows)
    pot = f'<div class="card potcard" style="left:{CX + 40}px;top:{rt(0)}px;width:560px"><div class="cn">The pot</div>{pot_wells()}{RESULT}</div>'
    return stage(left + pot, scrim=False)


def opt(label, title, text, figs):
    fs = "".join(f'<figure>{s}<figcaption>{c}</figcaption></figure>' for s, c in figs)
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div><div class="figs">{fs}</div></div>'


S21 = [
    opt("21A", "Two lists, card in the lane", "The container layout (13A): known recipes on the left with a word "
        "(CAN MAKE 2 / MISSING 1), your materials for this station on the right, the recipe card in the centre lane "
        "level with the picked row. The rows the recipe uses are raised in your list.",
        [(r21a("Fire"), "Cooking fire, Recipes"), (r21a("Anvil"), "Anvil (Recipes only)")]),
    opt("21B", "One list + card", "The Inventory pattern: only the recipe list; the card follows the row and its Needs "
        "lines say have / need. Your materials are not listed (the card says what you hold). World visible on the right.",
        [(r21b("Fire"), "Cooking fire, Recipes"), (r21b("Anvil"), "Anvil")]),
    opt("21C", "List + recipe page", "The recipe list and a wide fixed page: the dish on top, then one well per "
        "ingredient with have / need under it (missing ones greyed and marked), then the count and the button.",
        [(r21c("Fire"), "Cooking fire, Recipes"), (r21c("Anvil"), "Anvil")]),
]
S22 = [
    opt("22A", "Pot in the station column", "Experiment in the left column: three large wells, the result line "
        "(<i>Unknown result</i> until the mix matches a recipe you know) and Cook. Your ingredients on the right; the "
        "card in the lane shows the picked ingredient with <i>Add to the pot</i>. The rows in the pot are raised.",
        [(x22a(), "Bread and onion in the pot, the onion row picked")]),
    opt("22B", "Pot as rows", "The same, but the three slots are list rows (Slot 1, Slot 2, an empty row), so the pot "
        "reads like the rest of the screen; result and Cook under them.", [(x22b(), "Two slots filled")]),
    opt("22C", "One list + pot card", "Only your ingredients, in the left column; the pot is a framed card beside it "
        "with the wells, the result and Cook. No right column.", [(x22c(), "Two slots filled")]),
]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
.now{display:flex;gap:24px;flex-wrap:wrap}.now figure{margin:0}.now img{height:300px;border:1px solid #444;display:block}
figure{margin:0}figcaption{color:#9a9da3;font-size:14px;margin-top:6px}.figs{display:flex;flex-direction:column;gap:20px}
.opt{margin-bottom:40px}.ol{margin-bottom:10px;max-width:1150px}
.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 60% 45%,#4a3d33 0,#22201f 60%,#0d0f13 100%)}
.scrim{position:absolute;inset:0;background:#0B0D1299}
.col{position:absolute;top:0;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.ct,.hd,.cn,.gl,.rw,.sw,.res span,.pw small,.iw small{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.ct{position:absolute;left:28px;right:28px;top:44px;height:54px;border-bottom:1px solid #E4DCC860;display:flex;align-items:center;font-size:26px}
.ct>span:first-child{height:54px;display:flex;align-items:center;box-shadow:0 5px 0 -1px #E4DCC8}
.sw{margin-left:auto;display:flex;gap:26px;font-size:20px;color:#A7A9AC}.sw em{font-style:normal;height:54px;display:flex;align-items:center}.sw em.on{color:#E4DCC8;box-shadow:0 4px 0 -1px #E4DCC8}
.hd{position:absolute;left:28px;right:28px;top:122px;height:30px;border-bottom:1px solid #E4DCC860;color:#A7A9AC;font-size:18px}.hd .nm{position:absolute;left:66px;top:4px}
.list{position:absolute;left:28px;right:28px;top:154px;height:750px;overflow:hidden}
.row{height:46px;position:relative;display:flex;align-items:center}
.row.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}.row.hi:not(.sel){background:#232936}.row.hi:not(.sel) .nm:after{content:"in use";margin-left:12px;color:#A7A9AC;font-size:16px}
.row.empty .nm{color:#A7A9AC;font-style:italic}
.well{width:42px;height:42px;margin-left:16px;border:1.5px solid #E4DCC88c;background:#0E1118;flex:none;display:flex}.well img{width:100%;height:100%;object-fit:contain;padding:2px}
.nm{position:absolute;left:66px}.rw{margin-left:auto;margin-right:10px;font-size:16px;color:#A7A9AC}.rw.neg{color:#C96A5E}
.ft{position:absolute;left:36px;right:36px;top:908px;border-top:1px solid #E4DCC860;padding-top:8px;color:#A7A9AC}
.card{position:absolute;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:18px 20px 16px}
.ch{display:flex;gap:16px;align-items:center;padding-bottom:12px;border-bottom:1px solid #E4DCC850}
.cw{width:84px;height:84px;border:1.5px solid #E4DCC88c;background:#0E1118;display:flex;flex:none}.cw img{width:100%;padding:3px}
.cn{font-size:28px;line-height:1.05}.cc{color:#A7A9AC;margin-top:4px}
.sts{padding:6px 0}.st{display:flex;justify-content:space-between;line-height:28px;color:#A7A9AC}.st b{color:#E4DCC8;font-weight:600}
.st b.pos{color:#8FA06A}.st b.neg{color:#C96A5E}
.ds{font-style:italic;color:#A7A9AC;padding:8px 0;border-top:1px solid #E4DCC850;line-height:1.25}
.gl{color:#A7A9AC;font-size:17px;margin-top:6px;padding:6px 0 4px;border-top:1px solid #E4DCC850}
.cnt{color:#A7A9AC;font-style:italic;padding:4px 0}
.bts{display:flex;gap:10px;justify-content:center;margin-top:10px}
.bt{min-width:140px;text-align:center;border:1.5px solid #E4DCC8;background:#0E1118;padding:8px 16px}.bt.dim{color:#A7A9AC;border-color:#E4DCC850}
.iws{display:flex;gap:18px;padding:10px 0}.iw{display:flex;flex-direction:column;align-items:center;width:130px}
.well.big{width:96px;height:96px;margin:0}.iw small{color:#A7A9AC;font-size:15px;margin-top:6px;text-align:center}.iw b{font-weight:600}
.iw.miss .well{border-color:#E4DCC840;opacity:.55}.iw.miss b{color:#C96A5E}
.potbox{position:absolute;left:28px;right:28px;top:130px}
.pots{display:flex;gap:26px;justify-content:center;padding:26px 0 16px}.pw{display:flex;flex-direction:column;align-items:center}
.well.pot{width:128px;height:128px;margin:0;border-width:2px}.well.pot.empty{border-style:dashed;border-color:#E4DCC860}
.pw small{margin-top:8px;color:#A7A9AC;font-size:16px}
.res{display:flex;justify-content:space-between;border-top:1px solid #E4DCC850;padding:12px 8px 4px;font-size:20px}.res span{color:#A7A9AC;font-size:18px}.res b{font-style:italic;font-weight:400;color:#A7A9AC}
.hint{color:#A7A9AC;font-size:18px;padding:6px 8px}
.potfoot{margin-top:18px}
.potcard .cn{margin-bottom:4px}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · crafting</title><style>{CSS}</style>
<h2>Today</h2>
<p class="lead">The cooking / smithing screen today: an inventory grid of the station's materials on the left, Experiment and
Recipes as boxed buttons, three ingredient slots (Experiment) or a recipe list and an item card (Recipes). The anvil has
Recipes only and says Forge. Below, every option uses the accepted look and keeps every behaviour (double-click to add,
right-click to empty, drag, one unit per slot, <i>Unknown result</i>, the craft count). The real recipes; counts and heal
values are a sample.</p>
<div class="now"><figure><img src="{ART}/Previews/UI_Crafting_Preview.png"><figcaption>Crafting (preview capture, Recipes tab)</figcaption></figure></div>
<h2>21 · Recipes</h2>{"".join(S21)}
<h2>22 · Experiment (cooking only)</h2>
<p class="lead">Experiment and Recipes are words beside the station title, as the Glossary's People · Places.</p>{"".join(S22)}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
