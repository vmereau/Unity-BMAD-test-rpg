"""Builds the three visual-direction mockups (inventory + HUD) into the run's .working/ folder.
Sizes are written in design pixels (1920x1080) and converted to rem so the stage scales with the window.
Write `1PX` (upper case) for a true device pixel that must not scale."""
import re, sys, pathlib, urllib.parse

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"


def ic(f):
    return f"{ART}/Items/{urllib.parse.quote(f)}"


def px(s):
    return re.sub(r"(-?\d+(?:\.\d+)?)px", lambda m: f"{float(m.group(1)) / 100:g}rem", s)


# icon, name, type, key stat, weight, value, qty, flags, quality
ITEMS = [
    ("sword.png", "Sword", "One-handed", "Damage 18", "1.8", 45, 1, ["worn"], "I"),
    ("Weapon_Flamberge_Icon.png", "Flamberge", "Two-handed", "Damage 48", "4.5", 120, 1, ["new"], "II"),
    ("Weapon_Axe_Icon.png", "Axe", "One-handed", "Damage 22", "2.4", 38, 1, [], "I"),
    ("Weapon_HuntingBow_Icon.png", "Hunting Bow", "Bow", "Damage 26", "1.2", 60, 1, [], "II"),
    ("Item_Arrow_Icon.png", "Arrow", "Ammunition", "Damage +4", "0.1", 1, 46, [], ""),
    ("Shield_RoundWoodShield_Icon.png", "Round Wood Shield", "Shield", "Block 9", "3.0", 30, 1, ["worn"], "I"),
    ("Shield_KiteWoodShield_Icon.png", "Kite Wood Shield", "Shield", "Block 14", "4.2", 75, 1, [], "II"),
    ("Item_LeatherArmor_Icon.png", "Leather Armor", "Armor", "Armor 12", "6.0", 90, 1, ["worn"], "I"),
    ("Item_OdoRing_Icon.png", "Odo's Ring", "Ring", "—", "0.1", 150, 1, ["stolen"], ""),
    ("health potion.png", "Healing Draught", "Potion", "Health +40", "0.3", 25, 3, [], ""),
    ("Item_WorkersSandwich_Icon.png", "Worker's Sandwich", "Meal", "Health +18", "0.4", 6, 3, [], ""),
    ("Item_Trout_Icon.png", "Trout", "Ingredient", "—", "0.5", 4, 2, [], ""),
    ("Item_BrannsTally_Icon.png", "Brann's Tally", "Document", "—", "0.1", 0, 1, ["quest"], ""),
    ("Item_IronIngot_Icon.png", "Iron Ingot", "Crafting", "—", "1.0", 12, 5, [], ""),
    ("Item_BoneDice_Icon.png", "Bone Dice", "Misc", "—", "0.1", 5, 1, ["junk"], ""),
    ("Item_ClayPipe_Icon.png", "Clay Pipe", "Misc", "—", "0.1", 9, 1, ["junk"], ""),
    ("Item_Lockpick_Icon.png", "Lockpick", "Tool", "—", "0.1", 8, 7, [], ""),
]
BADGE = {"worn": "◆ worn", "stolen": "▲ stolen", "quest": "❖ quest", "junk": "▽ junk", "new": "● new"}
FILTERS = ["All", "Weapons", "Armor", "Potions", "Meals", "Ingredients", "Crafting", "BooksRecipes", "Misc"]
TABS = [("Inventory", "I"), ("Diary", "J"), ("Map", "M"), ("Character", "P"), ("Skills", "K"), ("Factions", "O")]


def rows(n, selected="Flamberge", multi=(), hover=None):
    out = []
    for icon, name, typ, stat, wt, val, qty, flags, q in ITEMS[:n]:
        cls = "row"
        if name == selected: cls += " sel"
        if name in multi: cls += " multi"
        if name == hover: cls += " hov"
        if "junk" in flags: cls += " junk"
        b = "".join(f'<b class="bd bd-{f}">{BADGE[f]}</b>' for f in flags)
        qn = f'<i class="q">×{qty}</i>' if qty > 1 else ""
        ql = f'<b class="ql">{q}</b>' if q else ""
        out.append(
            f'<div class="{cls}"><span class="ic"><img src="{ic(icon)}">{ql}</span>'
            f'<span class="nm">{name}{qn}{b}</span><span class="ty">{typ}</span>'
            f'<span class="st">{stat}</span><span class="wt">{wt}</span><span class="vl">{val}</span></div>')
    return "\n".join(out)


def colhead():
    return ('<div class="row head"><span class="ic"></span><span class="nm">Name <u>▲</u></span><span class="ty">Type</span>'
            '<span class="st">Key stat</span><span class="wt">Weight</span><span class="vl">Value</span></div>')


def filters(text=False):
    if text:
        names = ["All", "Weapons", "Armor", "Potions", "Meals", "Ingredients", "Crafting", "Writings", "Misc"]
        return "".join(f'<span class="ft{" on" if i == 0 else ""}">{n}</span>' for i, n in enumerate(names))
    return "".join(f'<span class="fg{" on" if i == 0 else ""}"><img src="{ART}/Inventory/UI_Filter_{n}.png"></span>'
                   for i, n in enumerate(FILTERS))


def tabs():
    return "".join(f'<span class="tab{" on" if i == 0 else ""}">{n}<kbd>{k}</kbd></span>' for i, (n, k) in enumerate(TABS))


# paper doll: positions relative to the 496x800 panel of the 2026-11-26 spec
SLOTS = [
    ("Helmet", 32, 60, "Armor_TestHelmet_Icon.png", "", (120, 104, 96, 8)),
    ("Armor", 32, 230, "Item_LeatherArmor_Icon.png", "", (120, 274, 92, -6)),
    ("Weapon", 32, 400, "sword.png", "valid", (120, 444, 44, 12)),
    ("Ring", 32, 570, "Item_OdoRing_Icon.png", "", (120, 590, 40, -50)),
    ("Necklace", 376, 146, None, "", (262, 186, 114, -4)),
    ("Offhand", 376, 400, "Shield_RoundWoodShield_Icon.png", "", (334, 452, 44, -12)),
    ("Ring", 376, 570, None, "", (338, 560, 40, 50)),
]
EMPTY = {"Necklace": "NECK", "Ring": "RING"}


def doll():
    h = [f'<img class="sil" src="{ART}/Sprites/UI_EquipmentSilhouette.png">']
    for name, x, y, icon, state, (lx, ly, ll, la) in SLOTS:
        h.append(f'<i class="lead {state}" style="left:{lx}px;top:{ly}px;width:{ll}px;transform:rotate({la}deg)"></i>')
        inner = f'<img src="{ic(icon)}">' if icon else f'<em>{EMPTY[name]}</em>'
        h.append(f'<div class="slot {state}" style="left:{x}px;top:{y}px">{inner}</div>'
                 f'<span class="cap {state}" style="left:{x}px;top:{y + 92}px">{name}</span>')
    return "\n".join(h)


def detail():
    return f'''
<div class="dh"><span class="ic"><img src="{ic("Weapon_Flamberge_Icon.png")}"><b class="ql">II</b></span>
  <div><div class="dn">Flamberge</div><div class="dc">Two-handed sword · quality II</div></div></div>
<div class="cmp">Compared with <b>Sword</b> (worn)</div>
<div class="sr"><span>Damage</span><span>48</span><span class="up">▲ +30</span></div>
<div class="sr"><span>Reach</span><span>Long</span><span class="up">▲ longer</span></div>
<div class="sr"><span>Swing</span><span>Slow</span><span class="dn2">▼ slower</span></div>
<div class="sr req"><span>Requires Strength</span><span>30</span><span class="dn2">✕ you have 24</span></div>
<div class="note2">Two-handed. Wearing it sends the Round Wood Shield back to the pack.</div>
<p class="desc">A wave-bladed greatsword from a mercenary's kit. Too long for a dock brawl, about right for whatever lives in the quarry.</p>
<div class="pr"><span>Value</span><span>120 gold</span></div>
<div class="pr"><span>Weight</span><span>4.5</span></div>
<div class="acts"><span class="btn pri">Equip</span><span class="btn">Drop</span><span class="btn">Mark as junk</span></div>
<div class="hint"><kbd>Alt</kbd> hold for more detail &nbsp; <kbd>T</kbd> examine</div>'''


QB = [("sword.png", ""), ("health potion.png", "3"), ("Item_WorkersSandwich_Icon.png", "3"), ("Item_Torch_Icon.png", "2"), (None, ""), (None, "")]


def qbar():
    h = []
    for i, (icon, n) in enumerate(QB):
        img = f'<img src="{ic(icon)}">' if icon else ""
        h.append(f'<span class="qs"><kbd>{i + 1}</kbd>{img}<i>{n}</i></span>')
    return "".join(h)


def ctx():
    return ('<div class="ctx"><span class="on">Use</span><span>Drop</span><span>Split stack…</span>'
            '<span>Put on quick bar ▸</span><span>Mark as junk</span></div>')


def hud():
    return f'''
<div class="world"></div><div class="ground"></div>
<img class="npc" src="{ART}/Sprites/UI_EquipmentSilhouette.png">
<div class="focus"><b>Brann</b></div>
<div class="prompt"><kbd>E</kbd> Talk</div>
<div class="cross"></div>
<div class="bars"><div class="bar hp"><i style="width:62%"></i><span>50 / 80</span></div>
  <div class="bar sta"><i style="width:85%"></i></div><div class="bar xp"><i style="width:40%"></i></div></div>
<div class="qbar">{qbar()}</div>
<div class="toasts">
  <div class="toast"><img src="{ic("Item_IronIngot_Icon.png")}"><span>Iron Ingot <i>×2</i></span></div>
  <div class="toast"><em>❖</em><span>Diary updated: <b>The Dock Tally</b></span></div>
  <div class="toast"><em>◆</em><span>40 experience</span></div>
</div>
<div class="subs"><b>Brann</b><span>Carry the tally to the warehouse,<br>and keep your mouth shut about it.</span></div>'''


BASE = '''
*{box-sizing:border-box}html{font-size:calc(100vw / 19.2)}
body{margin:0;background:#141312;color:#cfc8b8;font:16PX/1.5 "Segoe UI",system-ui,sans-serif}
.doc{padding:28PX 40PX;max-width:1100PX}.doc h1{font-size:26PX;margin:0 0 6PX}.doc p{margin:6PX 0;color:#b9b2a2}
.nav a{color:#E0A35A;margin-right:18PX;text-decoration:none;font-weight:600}.nav a.here{color:#fff;border-bottom:2PX solid #E0A35A}
.sw{display:flex;gap:8PX;flex-wrap:wrap;margin:12PX 0}.sw span{width:92PX;height:54PX;font-size:11PX;padding:4PX 6PX;display:flex;align-items:flex-end;border:1PX solid #0006}
.cap0{padding:14PX 40PX 6PX;font-weight:600;color:#E0A35A;font-size:15PX}
.stage{width:1920px;height:1080px;position:relative;overflow:hidden;font-size:18px;line-height:1.35}
.stage *{position:relative}.stage img{display:block}
.an{position:absolute!important;font:600 13px/1.3 Consolas,monospace;color:#8fd0e6;border:1PX dashed #8fd0e6;background:#06202bcc;padding:4px 8px;z-index:50;max-width:330px}
.row{display:grid;align-items:center}.row .ic img{width:100%;height:100%}.ic{display:block}
.ql{position:absolute!important;right:0;bottom:0;font-style:normal}
.q{font-style:normal;margin-left:8px}.bd{font-weight:400;margin-left:10px;white-space:nowrap}
.wt,.vl{text-align:right}
.doll{width:496px;height:800px}.doll>*{position:absolute}.sil{left:118px;top:74px;width:260px;height:700px}
.slot{width:88px;height:88px;display:flex;align-items:center;justify-content:center}.slot img{width:84%;height:84%}
.slot em{font-style:normal;font-size:15px;letter-spacing:.5px}
.cap{width:88px;text-align:center;font-size:17px}.lead{height:0;transform-origin:0 0}
.sr,.pr{display:grid}.acts{display:flex}.btn{text-align:center}
.qs{display:inline-flex;align-items:center;justify-content:center}.qs img{width:81%;height:81%}
.qs kbd{position:absolute;left:3px;top:1px;z-index:3;text-shadow:0 0 3px #000,0 0 3px #000}.qs i{position:absolute;right:4px;bottom:1px;font-style:normal}
kbd{font-family:inherit}
.ctx{position:absolute!important;z-index:20;display:flex;flex-direction:column}
/* HUD scene shared */
.world,.ground,.npc,.focus,.prompt,.cross,.bars,.qbar,.toasts,.subs{position:absolute!important}
.world{inset:0;background:
 radial-gradient(ellipse 900px 300px at 62% 46%,#c98a4a55,transparent 70%),
 linear-gradient(#27303f 0,#4c5560 30%,#8d7a5e 47%,#3d3a2c 48%,#2c2e22 62%,#1c1d17 100%)}
.ground{left:0;right:0;top:330px;height:210px;background:
 conic-gradient(from 150deg at 12% 100%,#171c17 0 60deg,transparent 0),conic-gradient(from 150deg at 30% 100%,#1b211b 0 60deg,transparent 0),
 conic-gradient(from 150deg at 80% 100%,#171c17 0 60deg,transparent 0),conic-gradient(from 150deg at 94% 100%,#1b211b 0 60deg,transparent 0)}
.npc{left:1010px;top:330px;width:190px;height:512px;filter:brightness(.55)}
.focus{left:955px;top:268px;width:300px;text-align:center}
.prompt{left:1040px;top:560px;display:flex;align-items:center;gap:10px}
.cross{left:957px;top:537px;width:6px;height:6px;background:#D8CCB0aa}
.bar{overflow:hidden}.bar i{display:block;height:100%}.bar span{position:absolute!important;inset:0;text-align:center}
.toasts{display:flex;flex-direction:column}.toast{display:flex;align-items:center}
.subs{left:460px;width:1000px;top:800px;text-align:center}.subs span{display:inline-block}
'''

# ------------------------------------------------------------------ A
A = dict(slug="a-oak-and-brass", title="A — Oak & Brass",
         why="The current art direction taken to its finish: framed dark-oak panels with a worn leather face, bone serif text and dull brass for whatever is selected. It is the heaviest and most Gothic 1 / 2 of the three, close to Gothic 3 and Drova in weight. Screens are opaque, the world is hidden while a menu is open, and every screen is a triptych of framed panels.",
         sw=[("#2B2118", "leather panel"), ("#4A3828", "oak frame"), ("#171310", "well"), ("#D8CCB0", "bone text"), ("#B8A988", "second text"), ("#8C7343", "brass select"), ("#C27A3A", "torch"), ("#6F7D50", "moss valid"), ("#7A2A22", "dried blood")],
         type="Display: old-style serif in small caps with wide tracking (Palatino here; a Trajan / Cinzel-like face in game). Body: a sturdy text serif (Georgia here) at 18–20.")
A_CSS = '''
.A{background:#12100d;font-family:Georgia,"Times New Roman",serif;color:#D8CCB0}
.A .disp,.A .tab,.A .ph,.A .dn{font-family:"Palatino Linotype","Book Antiqua",Georgia,serif;font-variant:small-caps;letter-spacing:2px}
.A .panel{position:absolute;background:#2B2118;border:8px solid #4A3828;outline:2px solid #171310;box-shadow:inset 0 0 0 2px #171310}
.A .tabs{position:absolute;left:330px;top:34px;width:1260px;display:flex;gap:8px}
.A .tab{flex:1;height:64px;display:flex;align-items:center;justify-content:center;gap:12px;font-size:27px;background:#2B2118;border:4px solid #4A3828;color:#B8A988}
.A .tab.on{background:#3a2c20;border-color:#8C7343;color:#D8CCB0}
.A kbd{font:600 15px "Segoe UI",sans-serif;font-variant:normal;letter-spacing:0;border:2px solid #6B5440;background:#171310;color:#B8A988;padding:1px 7px;min-width:26px;text-align:center}
.A .ph{font-size:22px;color:#B8A988;border-bottom:2px solid #6B5440;margin:16px 24px 0;padding-bottom:6px}
.A .doll{position:absolute;left:-8px;top:-8px}
.A .slot{background:#171310;border:4px solid #55534E}.A .slot.valid{border-color:#6F7D50;outline:3px solid #6F7D50;outline-offset:1px}
.A .slot em{color:#807C74}.A .cap{color:#B8A988}.A .cap.valid{color:#D8CCB0}
.A .lead{border-top:2px dashed #6B5440}.A .lead.valid{border-top:3px dashed #6F7D50}
.A .tools{display:flex;align-items:center;gap:6px;margin:14px 16px 8px}
.A .fg{width:48px;height:48px;background:#171310;border:3px solid #55534E;display:flex;align-items:center;justify-content:center}
.A .fg img{width:34px;height:34px;opacity:.75}.A .fg.on{border-color:#8C7343}.A .fg.on img{opacity:1}
.A .search{margin-left:auto;width:230px;height:48px;background:#171310;border:3px solid #55534E;color:#807C74;padding:9px 12px;font-style:italic}
.A .row{grid-template-columns:44px 1fr 130px 130px 76px 70px;gap:12px;height:45px;padding:0 16px;border-bottom:1PX solid #4A382880}
.A .row .ic{width:40px;height:40px;border:2px solid #55534E}
.A .row.head{height:36px;font-size:16px;color:#B8A988;border-bottom:2px solid #6B5440;text-transform:uppercase;letter-spacing:1px}
.A .row.head u{text-decoration:none;color:#E0A35A}
.A .row.sel{background:#8C734340;box-shadow:inset 4px 0 0 #8C7343,inset 0 0 0 1PX #8C7343}
.A .row.hov{background:#4A382870}.A .row.junk .nm{color:#B8A988}
.A .ty,.A .wt{color:#B8A988}.A .vl{color:#E0A35A}
.A .ql{font:700 12px Georgia;background:#171310;color:#E0A35A;padding:0 3px;border:1PX solid #8C7343}
.A .bd{font-size:15px;color:#B8A988}.A .bd-stolen{color:#d98a7f}.A .bd-new{color:#E0A35A}.A .bd-worn{color:#aab58c}
.A .foot{position:absolute;left:16px;right:16px;bottom:10px;display:flex;justify-content:space-between;border-top:2px solid #6B5440;padding-top:8px;color:#B8A988}
.A .foot b{color:#E0A35A;font-weight:400}
.A .det{padding:20px 24px}
.A .dh{display:flex;gap:16px;align-items:center}.A .dh .ic{width:88px;height:88px;border:4px solid #55534E;flex:none}.A .dh img{width:100%}
.A .dn{font-size:32px}.A .dc{color:#B8A988}
.A .cmp{margin-top:16px;padding:6px 10px;background:#171310;border-left:4px solid #8C7343;color:#B8A988}.A .cmp b{color:#D8CCB0}
.A .sr{grid-template-columns:1fr 70px 150px;padding:7px 2px;border-bottom:1PX solid #4A3828;font-size:19px}
.A .sr span:nth-child(2){text-align:right}.A .sr span:nth-child(3){text-align:right}
.A .up{color:#aab58c}.A .dn2{color:#d98a7f}
.A .note2{margin-top:12px;color:#E0A35A;font-size:17px}.A .desc{font-style:italic;color:#B8A988;margin:14px 0}
.A .pr{grid-template-columns:1fr auto;padding:4px 2px;border-top:1PX solid #4A3828}.A .pr span:last-child{color:#E0A35A}
.A .acts{gap:8px;margin-top:16px}.A .btn{flex:1;padding:12px 0;background:#3a2c20;border:3px solid #4A3828;font-size:18px}
.A .btn.pri{border-color:#8C7343;background:#4a3a22}
.A .hint{margin-top:12px;color:#B8A988;font-size:16px}
.A .qb{position:absolute;left:0;right:0;top:962px;text-align:center}
.A .qs{width:64px;height:64px;background:#171310;border:5px solid #55534E;margin:0 2px}
.A .qs kbd{border:0;background:none;padding:0;min-width:0;font-size:13px}.A .qs i{font-size:15px}
.A .keys{position:absolute;left:0;right:0;top:1040px;text-align:center;color:#B8A988;font-size:16px}
.A .ctx{left:330px;top:520px;width:230px;background:#2B2118;border:4px solid #4A3828;outline:2px solid #171310}
.A .ctx span{padding:5px 14px}.A .ctx .on{background:#8C734350}
/* HUD */
.A .focus b{font:400 26px "Palatino Linotype",serif;font-variant:small-caps;letter-spacing:2px;text-shadow:0 2px 0 #000,0 0 6px #000}
.A .prompt{background:#2B2118;border:3px solid #4A3828;padding:8px 16px 8px 10px;font-size:20px}
.A .bars{left:768px;top:924px;width:384px}.A .bar{border:3px solid #55534E;background:#171310;height:22px;margin-bottom:5px}
.A .bar.hp i{background:#8f3229}.A .bar.sta i{background:#a8802f}.A .bar.xp{height:7px;border-width:1px}.A .bar.xp i{background:#8C7343}
.A .bar span{font:600 14px "Segoe UI";line-height:16px;color:#D8CCB0}
.A .qbar{left:0;right:0;top:994px;text-align:center}
.A .toasts{left:710px;top:48px;width:500px;gap:6px}
.A .toast{background:#2B2118;border:3px solid #4A3828;padding:8px 14px;gap:12px;font-size:19px}
.A .toast img{width:36px;height:36px}.A .toast em{font-style:normal;color:#E0A35A;width:36px;text-align:center}.A .toast b{color:#E0A35A;font-weight:400}
.A .subs b{display:block;font-size:20px;color:#E0A35A;font-variant:small-caps;letter-spacing:1px}
.A .subs span{background:#171310d9;padding:6px 18px;font-size:26px}
'''


def body_A():
    return f'''
<div class="cap0">Inventory — Flamberge selected, Weapon slot lit as the valid target, context menu open on a stack</div>
<div class="stage A">
 <div class="tabs">{tabs()}</div>
 <div class="panel" style="left:40px;top:140px;width:496px;height:800px"><div class="doll">{doll()}</div>
   <div class="ph" style="position:absolute;left:0;right:0;top:0">Equipment</div></div>
 <div class="panel" style="left:560px;top:140px;width:820px;height:800px">
   <div class="tools">{filters()}<span class="search">Search…</span></div>
   {colhead()}{rows(14, hover="Kite Wood Shield")}
   <div class="foot"><span>14 of 17 kinds</span><span>Junk: 2 · worth <b>14</b></span><span>Weight <b>38.4</b> / 60</span><span>Gold <b>312</b></span></div>
   {ctx()}</div>
 <div class="panel" style="left:1404px;top:140px;width:476px;height:800px"><div class="det">{detail()}</div></div>
 <div class="qb">{qbar()}</div>
 <div class="keys"><kbd>RMB</kbd> menu &nbsp;·&nbsp; <kbd>Shift</kbd> select several &nbsp;·&nbsp; <kbd>J</kbd> mark as junk &nbsp;·&nbsp; <kbd>A</kbd> <kbd>D</kbd> next tab &nbsp;·&nbsp; <kbd>Esc</kbd> close</div>
</div>
<div class="cap0">HUD — talking range, just after a hit (bars showing)</div>
<div class="stage A">{hud()}
 <div class="an" style="left:1230px;top:52px">Toasts: top centre, under the upper edge</div>
 <div class="an" style="left:1170px;top:930px">Bars + quick bar: bottom centre, as today. Bars fade out at full health out of combat</div>
</div>'''


# ------------------------------------------------------------------ B
B = dict(slug="b-slate-and-bone", title="B — Slate & Bone",
         why="The Gothic Remake / Kingdom Come register: one cold night-slate column docked on the left, drawn with thin bone hairlines and lozenge marks, with the world still visible beside it. Headings are tall condensed capitals, everything read is a plain humanist sans, and torch orange is the only warm thing on screen. It is the lightest on art (almost no textured sprites) and the most modern of the three.",
         sw=[("#171B24", "slate panel"), ("#232936", "raised slate"), ("#0E1118", "well"), ("#E4DCC8", "bone text + lines"), ("#A7A9AC", "second text"), ("#E0A35A", "torch select"), ("#8FA06A", "moss valid"), ("#C96A5E", "danger"), ("#34405A", "night blue")],
         type="Display: tall condensed capitals (Bahnschrift Condensed here; a League Gothic / Oswald-like face in game). Body: humanist sans (Segoe UI here; Source Sans-like in game) at 18–20.")
B_CSS = '''
.B{font-family:"Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.B .disp,.B .tab,.B .ttl,.B .dn,.B .ph{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.B .scrim{position:absolute;inset:0;background:linear-gradient(90deg,#0b0d12 0,#0b0d12aa 48%,#0b0d1255 70%,#0b0d12cc 100%)}
.B .col{position:absolute;left:70px;top:0;width:850px;height:1080px;background:#171B24f2;border-left:2px solid #E4DCC8;border-right:2px solid #E4DCC8;box-shadow:inset 6px 0 0 #171B24,inset 7px 0 0 #E4DCC850,inset -6px 0 0 #171B24,inset -7px 0 0 #E4DCC850}
.B .tabs{display:flex;margin:36px 26px 0;border:2px solid #E4DCC8;clip-path:polygon(18px 0,calc(100% - 18px) 0,100% 50%,calc(100% - 18px) 100%,18px 100%,0 50%);background:#E4DCC8;gap:2px;padding:0 20px}
.B .tab{flex:1;height:52px;display:flex;align-items:center;justify-content:center;gap:8px;font-size:23px;background:#171B24;color:#A7A9AC}
.B .tab.on{background:#E4DCC8;color:#171B24}.B .tab kbd{display:none}
.B kbd{font:700 14px "Segoe UI";border:1.5px solid #E4DCC8;padding:1px 6px;min-width:24px;text-align:center;color:#E4DCC8;letter-spacing:0}
.B .ttl{text-align:center;font-size:40px;margin-top:22px;line-height:1}
.B .rule{margin:10px 90px 0;height:14px;border-top:2px solid #E4DCC8}.B .rule:after{content:"";position:absolute;left:50%;top:-9px;width:14px;height:14px;margin-left:-7px;border:2px solid #E4DCC8;background:#171B24;transform:rotate(45deg)}
.B .sum{display:flex;justify-content:space-between;margin:0 90px;color:#A7A9AC}.B .sum b{color:#E4DCC8;font-weight:600}
.B .rail{position:absolute;left:-30px;top:232px;display:flex;flex-direction:column;gap:22px}
.B .fg{width:46px;height:46px;background:#171B24;border:2px solid #E4DCC8;transform:rotate(45deg);display:flex;align-items:center;justify-content:center}
.B .fg img{width:30px;height:30px;transform:rotate(-45deg);filter:grayscale(1) brightness(1.5)}
.B .fg.on{background:#E0A35A;border-color:#E0A35A}.B .fg.on img{filter:brightness(.15)}
.B .tools{margin:16px 56px 6px 64px}.B .search{display:block;height:42px;border:0;border-bottom:2px solid #A7A9AC;color:#A7A9AC;padding:8px 4px}
.B .list{margin:0 40px 0 56px}
.B .row{grid-template-columns:48px 1fr 118px 120px 62px 58px;gap:10px;height:46px;padding:0 8px}
.B .row .ic{width:42px;height:42px;background:#0E1118;border:1.5px solid #E4DCC870}
.B .row.head{height:32px;font-size:14px;letter-spacing:1.5px;text-transform:uppercase;color:#A7A9AC;border-bottom:1PX solid #E4DCC860}.B .row.head u{text-decoration:none;color:#E0A35A}
.B .row.sel{background:#E4DCC8;color:#171B24}.B .row.sel .ty,.B .row.sel .wt,.B .row.sel .bd{color:#3a3f4a}.B .row.sel .ic{border-color:#171B24}
.B .row.hov{background:#232936}.B .row.junk{color:#A7A9AC}
.B .ty,.B .wt{color:#A7A9AC}
.B .ql{font:700 11px "Segoe UI";background:#E4DCC8;color:#171B24;padding:0 3px}
.B .bd{font-size:14px;color:#A7A9AC;text-transform:uppercase;letter-spacing:.5px}.B .bd-stolen{color:#C96A5E}.B .bd-new{color:#E0A35A}.B .bd-worn{color:#8FA06A}
.B .foot{position:absolute;left:64px;right:48px;top:908px;display:flex;justify-content:space-between;color:#A7A9AC;border-top:1PX solid #E4DCC860;padding-top:8px}.B .foot b{color:#E4DCC8}
.B .qb{position:absolute;left:0;right:0;top:960px;text-align:center}
.B .qs{width:60px;height:60px;background:#0E1118;border:1.5px solid #E4DCC8;margin:0 3px}
.B .qs kbd{border:0;padding:0;min-width:0;background:#E4DCC8;color:#171B24;width:16px;left:0;top:0;font-size:12px}.B .qs i{font-size:14px;font-weight:600}
.B .when{position:absolute;left:0;right:0;top:1036px;text-align:center;color:#A7A9AC;font-size:16px}
.B .card{position:absolute;left:944px;top:316px;width:430px;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:20px 22px}
.B .dh{display:block;text-align:center}.B .dh .ic{display:none}.B .dn{font-size:34px;line-height:1.1}.B .dc{color:#A7A9AC;font-size:17px}
.B .cmp{margin-top:12px;text-align:center;font-size:16px;color:#A7A9AC;border-top:2px solid #E4DCC8;padding-top:10px}.B .cmp b{color:#E4DCC8}
.B .sr{grid-template-columns:1fr 60px 132px;padding:5px 0}.B .sr span:nth-child(2),.B .sr span:nth-child(3){text-align:right;font-weight:600}
.B .sr.req{background:#0E1118;margin:8px -22px 0;padding:8px 22px}
.B .up{color:#8FA06A}.B .dn2{color:#C96A5E}
.B .note2{margin-top:10px;font-size:16px;color:#E0A35A}.B .desc{color:#A7A9AC;font-style:italic;font-size:17px;margin:10px 0}
.B .pr{grid-template-columns:1fr auto;font-size:17px;color:#A7A9AC}.B .pr span:last-child{color:#E4DCC8}
.B .acts{gap:6px;margin-top:14px}.B .btn{flex:1;border:1.5px solid #E4DCC8;padding:8px 0;font-size:16px}.B .btn.pri{background:#E4DCC8;color:#171B24;font-weight:700}
.B .hint{margin-top:10px;font-size:15px;color:#A7A9AC;text-align:center}
.B .dollw{position:absolute;left:1396px;top:150px}
.B .ph{position:absolute;left:1396px;top:108px;width:496px;text-align:center;font-size:26px}
.B .sil{filter:brightness(.5);opacity:.9}
.B .slot{background:#0E1118e6;border:2px solid #E4DCC8}.B .slot.valid{border-color:#8FA06A;outline:3px solid #8FA06A;outline-offset:2px}
.B .slot em{color:#A7A9AC}.B .cap{color:#E4DCC8;font-size:16px;text-shadow:0 1px 3px #000}
.B .lead{border-top:2px dashed #E4DCC890}.B .lead.valid{border-top:3px dashed #8FA06A}
.B .ctx{left:1040px;top:820px;width:230px;background:#171B24;border:2px solid #E4DCC8}.B .ctx span{padding:7px 14px}.B .ctx .on{background:#E4DCC8;color:#171B24}
/* HUD */
.B .focus b{font:600 24px Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:2px;text-shadow:0 0 4px #000,0 1px 0 #000}
.B .prompt{font-size:20px;text-shadow:0 0 4px #000,0 1px 0 #000}.B .prompt kbd{font-size:17px;background:#171B24}
.B .bars{left:60px;top:984px;width:340px}.B .bar{height:12px;background:#0E1118cc;border:1.5px solid #E4DCC8;margin-bottom:6px}
.B .bar.hp i{background:#b4483d}.B .bar.sta i{background:#c9a24a}.B .bar.xp{height:5px;border-width:1px;width:340px}.B .bar.xp i{background:#E4DCC8}
.B .bar span{display:none}
.B .qbar{right:60px;top:976px}
.B .toasts{right:60px;top:300px;width:380px;gap:4px;align-items:flex-end}
.B .toast{background:#171B24e6;border-right:3px solid #E4DCC8;padding:7px 14px;gap:10px;font-size:18px}
.B .toast img{width:32px;height:32px}.B .toast em{font-style:normal;color:#E0A35A}.B .toast b{font-weight:600}
.B .subs b{display:block;font:600 19px Bahnschrift,sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:2px;color:#E0A35A}
.B .subs span{background:#0E1118d9;padding:6px 18px;font-size:25px}
'''


def body_B():
    return f'''
<div class="cap0">Inventory — the world stays visible; detail is a card beside the selected row</div>
<div class="stage B"><div class="world"></div><div class="ground"></div><div class="scrim"></div>
 <div class="col">
  <div class="tabs">{tabs()}</div>
  <div class="ttl">All items</div><div class="rule"></div>
  <div class="sum"><span>Gold <b>312</b></span><span>Weight <b>38.4</b> / 60</span></div>
  <div class="rail">{filters()}</div>
  <div class="tools"><span class="search">Search…</span></div>
  <div class="list">{colhead()}{rows(12, hover="Kite Wood Shield")}</div>
  <div class="foot"><span>12 of 17 kinds</span><span>Junk: 2 · worth <b>14</b></span><span><kbd>Q</kbd> <kbd>E</kbd> next tab</span></div>
  <div class="qb">{qbar()}</div>
  <div class="when">Day 12 · 16:13</div>
 </div>
 <div class="card">{detail()}</div>
 <div class="ph">Equipment</div>
 <div class="dollw"><div class="doll">{doll()}</div></div>
 <div class="an" style="left:960px;top:60px">Paper doll keeps its seven slots, silhouette and leader lines, but sits unframed on the right. Its position differs from the 2026-11-26 spec</div>
</div>
<div class="cap0">HUD — talking range, just after a hit (bars showing)</div>
<div class="stage B">{hud()}
 <div class="an" style="left:1500px;top:230px">Toasts: right edge, mid height, right-aligned</div>
 <div class="an" style="left:60px;top:930px">Bars: bottom left, thin</div>
 <div class="an" style="left:1500px;top:930px">Quick bar: bottom right</div>
</div>'''


# ------------------------------------------------------------------ C
C = dict(slug="c-ledger-and-ink", title="C — Ledger & Ink",
         why="A quartermaster's ledger: one sheet of aged parchment on a dark desk, dark ink on light, columns separated by ruled ink lines instead of frames. The period feel comes from type and layout (as in Kingdom Come and The Witcher 3's journal), not from wood and iron. It is the brightest and the easiest to read at length, and the furthest from the current dark panels.",
         sw=[("#D3C5A3", "parchment"), ("#C4B48F", "parchment shade"), ("#2A1F16", "ink"), ("#5A4632", "faded ink"), ("#7A2A22", "red ink"), ("#46592E", "green ink"), ("#8C7343", "brass marker"), ("#1C1611", "desk"), ("#3B2C20", "leather")],
         type="Display: an old-style italic (Palatino italic here; an IM Fell / Cormorant-like face in game). Body: a book serif (Cambria here; a Crimson / Alegreya-like face in game) at 19–20.")
C_CSS = '''
.C{background:#1C1611;font-family:Cambria,Georgia,serif;color:#2A1F16;font-size:19px}
.C .disp,.C .ph,.C .dn,.C .ttl{font-family:"Palatino Linotype","Book Antiqua",Georgia,serif;font-style:italic}
.C .desk{position:absolute;inset:0;background:repeating-linear-gradient(90deg,#1C1611 0 180px,#211a14 180px 184px,#1a140f 184px 420px)}
.C .tabs{position:absolute;left:110px;top:40px;display:flex;gap:6px}
.C .tab{height:66px;padding:0 26px;display:flex;align-items:center;gap:10px;font:italic 26px "Palatino Linotype",Georgia,serif;background:#3B2C20;color:#D3C5A3;border:2px solid #5A4632;border-bottom:0}
.C .tab.on{background:#D3C5A3;color:#2A1F16;border-color:#D3C5A3;height:72px;margin-top:-6px}
.C kbd{font:700 14px "Segoe UI",sans-serif;border:1.5px solid currentColor;padding:1px 6px;min-width:24px;text-align:center;font-style:normal}
.C .sheet{position:absolute;left:70px;top:106px;width:1780px;height:850px;background:#D3C5A3;border:2px solid #8a7a58;box-shadow:inset 0 0 0 10px #D3C5A3,inset 0 0 0 11px #2A1F1640}
.C .c1{position:absolute;left:24px;top:20px;width:496px;height:810px}
.C .c2{position:absolute;left:544px;top:20px;width:780px;height:810px;border-left:2px solid #2A1F16;border-right:2px solid #2A1F16;padding:0 22px}
.C .c3{position:absolute;left:1346px;top:20px;width:410px;height:810px}
.C .ph{font-size:30px;text-align:center;border-bottom:3px double #2A1F16;padding-bottom:4px;margin:0 30px}
.C .doll{margin-top:-30px}.C .sil{filter:sepia(1) brightness(1.9);opacity:.55}
.C .slot{background:#C4B48F;border:2px solid #2A1F16}.C .slot.valid{outline:3px solid #46592E;outline-offset:2px;border-color:#46592E}
.C .slot em{color:#5A4632}.C .cap{color:#2A1F16;font-style:italic}
.C .lead{border-top:2px dashed #5A4632}.C .lead.valid{border-top:3px dashed #46592E}
.C .tools{display:flex;gap:16px;align-items:baseline;flex-wrap:wrap;margin-top:2px}
.C .ft{color:#5A4632;font-size:18px}.C .ft.on{color:#2A1F16;font-weight:700;border-bottom:3px solid #7A2A22}
.C .search{display:block;margin:8px 0 4px;border-bottom:1.5px solid #5A4632;color:#5A4632;font-style:italic;padding:4px 2px}
.C .row{grid-template-columns:22px 36px 1fr 112px 118px 62px 56px;gap:10px;height:37px;border-bottom:1PX solid #2A1F1655}
.C .row:before{content:"";width:16px;height:16px;border:1.5px solid #5A4632}
.C .row.head:before{border:0}
.C .row.multi:before{content:"✕";line-height:13px;text-align:center;font-size:15px;color:#7A2A22;border-color:#7A2A22}
.C .row .ic{width:33px;height:33px;border:1.5px solid #2A1F16}.C .row .ic img{filter:sepia(.35)}
.C .row.head{height:34px;font-style:italic;color:#5A4632;border-bottom:2px solid #2A1F16}.C .row.head u{text-decoration:none;color:#7A2A22}
.C .row.sel{background:#8C734355;box-shadow:inset 0 2px 0 #2A1F16,inset 0 -2px 0 #2A1F16}
.C .row.hov{background:#C4B48F}.C .row.junk .nm{text-decoration:line-through;text-decoration-color:#5A463290}
.C .ty,.C .wt{color:#5A4632}
.C .ql{font:700 11px Cambria;background:#2A1F16;color:#D3C5A3;padding:0 3px}
.C .bd{font-size:16px;font-style:italic;color:#5A4632}.C .bd-stolen{color:#7A2A22;font-weight:700}.C .bd-new{color:#7A2A22}.C .bd-worn{color:#46592E}
.C .foot{position:absolute;left:22px;right:22px;bottom:0;display:flex;justify-content:space-between;border-top:3px double #2A1F16;padding-top:8px;font-style:italic}.C .foot b{font-style:normal}
.C .dh{display:flex;gap:14px;align-items:center}.C .dh .ic{width:80px;height:80px;border:2px solid #2A1F16;flex:none}.C .dh img{width:100%;filter:sepia(.35)}
.C .dn{font-size:36px;line-height:1.05}.C .dc{color:#5A4632;font-style:italic}
.C .cmp{margin-top:14px;border-top:3px double #2A1F16;padding-top:8px;font-style:italic;color:#5A4632}.C .cmp b{color:#2A1F16}
.C .sr{grid-template-columns:1fr 60px 136px;padding:6px 0;border-bottom:1PX dotted #2A1F16}.C .sr span:nth-child(2),.C .sr span:nth-child(3){text-align:right}
.C .up{color:#46592E;font-weight:700}.C .dn2{color:#7A2A22;font-weight:700}
.C .note2{margin-top:10px;font-size:17px;color:#7A2A22}.C .desc{font-style:italic;color:#5A4632;margin:12px 0}
.C .pr{grid-template-columns:1fr auto;padding:3px 0}
.C .acts{gap:8px;margin-top:14px}.C .btn{flex:1;border:2px solid #2A1F16;padding:9px 0;font-size:17px}.C .btn.pri{background:#2A1F16;color:#D3C5A3}
.C .hint{margin-top:10px;font-size:16px;color:#5A4632}
.C .qb{position:absolute;left:0;right:0;top:974px;text-align:center}
.C .qs{width:64px;height:64px;background:#D3C5A3;border:2px solid #8a7a58;margin:0 3px;color:#2A1F16}
.C .qs kbd{border:0;padding:0 3px;min-width:0;font-size:13px;background:#D3C5A3;text-shadow:none;left:0;top:0}.C .qs i{font-size:15px;font-weight:700}
.C .keys{position:absolute;left:0;right:0;top:1046px;text-align:center;color:#C4B48F;font-size:16px}
.C .selbar{position:absolute;left:566px;top:738px;width:736px;background:#2A1F16;color:#D3C5A3;padding:7px 14px;display:flex;justify-content:space-between;font-size:17px}
/* HUD */
.C .focus b{font:italic 28px "Palatino Linotype",Georgia,serif;color:#EDE3C8;text-shadow:0 0 5px #000,0 1px 0 #000}
.C .prompt{background:#D3C5A3;color:#2A1F16;border:2px solid #8a7a58;padding:6px 16px 6px 8px;font-size:20px}
.C .bars{left:60px;top:54px;width:360px}.C .bar{height:14px;background:#1C1611cc;border:1.5px solid #D3C5A3;margin-bottom:6px}
.C .bar.hp i{background:#8f3229}.C .bar.sta{width:300px}.C .bar.sta i{background:#a8802f}.C .bar.xp{display:none}.C .bar span{display:none}
.C .qbar{left:0;right:0;top:984px;text-align:center}.C .qbar .qs{background:#D3C5A3e6}
.C .toasts{left:60px;top:120px;width:420px;gap:6px;align-items:flex-start}
.C .toast{background:#D3C5A3;color:#2A1F16;border:1.5px solid #8a7a58;padding:6px 14px;gap:10px;font-size:19px}
.C .toast img{width:32px;height:32px;filter:sepia(.35)}.C .toast em{font-style:normal;color:#7A2A22}.C .toast b{font-style:italic}
.C .subs b{display:block;font:italic 22px "Palatino Linotype",Georgia,serif;color:#E0C690}
.C .subs span{background:#1C1611d9;color:#EDE3C8;padding:6px 18px;font-size:26px}
'''


def body_C():
    return f'''
<div class="cap0">Inventory — two junk items ticked for a batch action, Flamberge selected</div>
<div class="stage C"><div class="desk"></div>
 <div class="tabs">{tabs()}</div>
 <div class="sheet">
  <div class="c1"><div class="ph">Equipment</div><div class="doll">{doll()}</div></div>
  <div class="c2"><div class="tools">{filters(text=True)}</div><span class="search">Search…</span>
    {colhead()}{rows(16, multi=("Bone Dice", "Clay Pipe"), hover="Kite Wood Shield")}
    <div class="foot"><span>16 of 17 kinds</span><span>Weight <b>38.4</b> / 60</span><span>Gold <b>312</b></span></div></div>
  <div class="c3">{detail()}</div>
  <div class="selbar"><span>2 ticked · worth 14 gold</span><span>Drop &nbsp;·&nbsp; Unmark junk &nbsp;·&nbsp; Clear</span></div>
 </div>
 <div class="qb">{qbar()}</div>
 <div class="keys"><kbd>RMB</kbd> menu &nbsp;·&nbsp; <kbd>Shift</kbd> tick several &nbsp;·&nbsp; <kbd>J</kbd> mark as junk &nbsp;·&nbsp; <kbd>A</kbd> <kbd>D</kbd> next tab &nbsp;·&nbsp; <kbd>Esc</kbd> close</div>
</div>
<div class="cap0">HUD — talking range, just after a hit (bars showing)</div>
<div class="stage C">{hud()}
 <div class="an" style="left:500px;top:54px">Bars: top left. Toasts: paper slips stacked under them</div>
 <div class="an" style="left:1180px;top:990px">Quick bar: bottom centre, alone</div>
</div>'''


DIRS = [(A, A_CSS, body_A), (B, B_CSS, body_B), (C, C_CSS, body_C)]
for d, css, body in DIRS:
    nav = "".join(f'<a class="{"here" if x is d else ""}" href="direction-{x["slug"]}.html">{x["title"]}</a>' for x, _, _ in DIRS)
    sw = "".join(f'<span style="background:{h};color:{"#111" if int(h[1:3], 16) > 140 else "#eee"}">{h}<br>{n}</span>' for h, n in d["sw"])
    html = f'''<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Direction {d["title"]}</title>
<style>{px(BASE + css)}</style></head><body>
<div class="doc"><div class="nav">{nav}</div><h1>{d["title"]}</h1><p>{d["why"]}</p><p><b>Type.</b> {d["type"]}</p>
<div class="sw">{sw}</div>
<p style="font-size:13PX">Mockup at 1920 × 1080, scaled to the window. Item icons are the game's own. Blue dashed notes are comments, not UI. Weight, quality numerals (I, II) and the six-tab hub are shown so you can judge them; they are still open questions.</p></div>
{px(body())}
</body></html>'''
    (OUT / f'direction-{d["slug"]}.html').write_text(html, encoding="utf-8")
    print("wrote", d["slug"], len(html))
