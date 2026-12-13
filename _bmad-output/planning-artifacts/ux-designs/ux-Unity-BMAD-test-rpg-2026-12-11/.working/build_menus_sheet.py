"""Slate & Bone comparison sheet 9: Esc menu, save / load, death, main menu, origin pick, confirm, sleep, loading.
Usage: python build_menus_sheet.py <out.html>"""
import sys, pathlib

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"

MENU = [("Resume", "Esc"), ("Save game", ""), ("Load game", ""), ("Options", ""), ("Quit", "")]
SLOTS = [("Quicksave", "Alderath Camp", 4, "12/12/2026 21:14", "6:42", True),
         ("Autosave", "Alderath Camp", 4, "12/12/2026 21:02", "6:30", True),
         ("Slot 1", "Alderath Camp", 4, "12/12/2026 20:51", "6:19", True),
         ("Slot 2", "Alderath Camp", 2, "11/12/2026 23:40", "2:05", True),
         ("Slot 3", "", 0, "", "", False)]
ORIGINS = [
    ("Blacksmith's Apprentice", "Origin_Blacksmith.png",
     "You stood at a forge from the age of twelve, pumping the bellows and then swinging the hammer. The war took the "
     "smithy. Your arms and your trade are what you kept.", "Strength +5, Endurance +5", "Smithing",
     ["Smith's hammer", "Leather apron", "30 gold"]),
    ("Joiner's Apprentice", "Origin_Joiner.png",
     "You did the fine work in a joiner's shop: cabinets, chests and strongboxes, and the locks set into them. Your "
     "hands are quick, and you know where a lock gives.", "Dexterity +10", "Beginner Lockpicking",
     ["Chisel set and joiner's plane, in a tool roll", "20 gold"]),
    ("Wretch", "Origin_Wretch.png",
     "You had nothing before the war and the war took even that. You come to the Company with the clothes on your back, "
     "and nothing to lose.", "none", "none", []),
]


def stage(body, world="night", scrim=True):
    s = '<div class="scrim"></div>' if scrim else ""
    return f'<div class="crop"><div class="zoom"><div class="stage"><div class="world {world}"></div>{s}{body}</div></div></div>'


def words(items, sel=0, cls="mw"):
    out = ""
    for i, (t, k) in enumerate(items):
        kk = f'<kbd>{k}</kbd>' if k else ""
        out += f'<div class="{cls}{" sel" if i == sel else ""}"><span>{t}</span>{kk}</div>'
    return out


def col(inner, title="", w=620):
    t = f'<div class="ct"><span>{title}</span></div>' if title else ""
    return f'<div class="col" style="width:{w}px">{t}<div class="cin">{inner}</div></div>'


def fcard(inner, x, y, w, cls=""):
    return f'<div class="card {cls}" style="left:{x}px;top:{y}px;width:{w}px">{inner}</div>'


PAUSED = '<div class="paused">Paused</div>'


# ── 26 · Esc menu ───────────────────────────────────────────────────────────────────────────────────
def m26a():
    return stage(col(words(MENU), "Game menu") + PAUSED)


def m26b():
    inner = f'<div class="cn c">Game menu</div>{words(MENU, cls="mw c")}'
    return stage(fcard(inner, 760, 300, 400) + PAUSED)


def m26c():
    inner = f'<div class="big">Echoes of the Fallen</div><div class="lw">{words(MENU, cls="mw bare")}</div>'
    return stage(f'<div class="bare-l">{inner}</div>' + PAUSED)


# ── 27 · Save / load list ───────────────────────────────────────────────────────────────────────────
def slot_row(s, sel, two=False, thumb=False):
    lab, reg, lvl, dt, pt, ok = s
    th = '<span class="thumb"></span>' if thumb else ""
    if not ok:
        return f'<div class="sr{" sel" if sel else ""}{" tall" if (two or thumb) else ""}">{th}<span class="sl">{lab}</span><span class="sd dim">Empty</span></div>'
    if two or thumb:
        return (f'<div class="sr tall{" sel" if sel else ""}">{th}<div><div class="sl">{lab}</div>'
                f'<div class="sd">{reg} · Level {lvl} · {dt} · played {pt}</div></div>'
                f'{"" if thumb else "<span class=rb><em>Load</em><em>Delete</em></span>"}</div>')
    return f'<div class="sr{" sel" if sel else ""}"><span class="sl">{lab}</span><span class="sd">{dt}</span></div>'


def s27a():
    rows = "".join(slot_row(s, i == 2) for i, s in enumerate(SLOTS))
    lab, reg, lvl, dt, pt, ok = SLOTS[2]
    card = fcard(f'<div class="cn">{lab}</div><div class="cc">{reg}</div><div class="sts">'
                 f'<div class="st"><span>Level</span><b>{lvl}</b></div><div class="st"><span>Saved</span><b>{dt}</b></div>'
                 f'<div class="st"><span>Played</span><b>{pt}</b></div></div><div class="bts"><span class="bt">Load</span>'
                 f'<span class="bt">Delete</span></div>', 700, 122 + 2 * 56, 440)
    return stage(col(f'<div class="sub"><span>Save</span><span class="on">Load</span></div>{rows}', "Load game") + card)


def s27b():
    rows = "".join(slot_row(s, i == 2, two=True) for i, s in enumerate(SLOTS))
    return stage(col(f'<div class="sub"><span>Save</span><span class="on">Load</span></div>{rows}', "Load game", 900))


def s27c():
    rows = "".join(slot_row(s, i == 2, thumb=True) for i, s in enumerate(SLOTS))
    return stage(col(f'<div class="sub"><span>Save</span><span class="on">Load</span></div>{rows}', "Load game", 900))


# ── 28 · Death ──────────────────────────────────────────────────────────────────────────────────────
DEATH = [("Load last save", ""), ("Load quicksave", ""), ("Quit to main menu", "")]
LAST = '<div class="last">Last save: Slot 1 · Alderath Camp · 4 minutes ago</div>'


def d28a():
    return stage(col(f'<div class="dt">You are dead</div>{LAST}{words(DEATH)}', ""), "dead")


def d28b():
    inner = f'<div class="dt c">You are dead</div>{LAST.replace("last", "last c")}{words(DEATH, cls="mw c")}'
    return stage(fcard(inner, 700, 300, 520), "dead")


def d28c():
    return stage(f'<div class="dbot">{words(DEATH, cls="mw inl")}</div>', "dead grey", scrim=False)


# ── 29 · Main menu ──────────────────────────────────────────────────────────────────────────────────
MAIN = [("Continue", ""), ("New game", ""), ("Load game", ""), ("Options", ""), ("Quit", "")]
CONT = '<div class="last">Slot 1 · Alderath Camp · Level 4</div>'


def mm29a():
    return stage(col(f'<div class="big s">Echoes of the Fallen</div>{words(MAIN)}{CONT}', ""), "key", scrim=False)


def mm29b():
    return stage(f'<div class="bare-l"><div class="big">Echoes of the Fallen</div><div class="lw">'
                 f'{words(MAIN, cls="mw bare")}</div>{CONT}</div>', "key", scrim=False)


# ── 30 · Origin pick ────────────────────────────────────────────────────────────────────────────────
def origin_text(o):
    n, img, d, bon, sk, items = o
    it = "".join(f"<li>{x}</li>" for x in items) or "<li class=dim>You arrive with nothing.</li>"
    lead = "Sent ahead with the Company baggage cart:" if items else ""
    return (f'<p class="od">{d}</p><div class="st"><span>Bonus</span><b>{bon}</b></div>'
            f'<div class="st"><span>Skill</span><b>{sk}</b></div><div class="gl">{lead or "Belongings"}</div><ul>{it}</ul>')


def o30a():
    cards = ""
    for i, o in enumerate(ORIGINS):
        cards += (f'<div class="oc{" sel" if i == 1 else ""}"><div class="oi" style="background-image:url({ART}/Origins/{o[1]})"></div>'
                  f'<div class="cn">{o[0]}</div>{origin_text(o)}</div>')
    return stage(f'<div class="otitle">Who were you before the war?</div><div class="ocs">{cards}</div>'
                 f'<div class="obts"><span class="bt">Back</span><span class="bt">Begin</span></div>', "key", scrim=True)


def o30b():
    rows = words([(o[0], "") for o in ORIGINS], 1)
    o = ORIGINS[1]
    page = (f'<div class="page"><div class="oimg" style="background-image:url({ART}/Origins/{o[1]})"></div>'
            f'<div class="otx"><div class="cn">{o[0]}</div>{origin_text(o)}<div class="bts l"><span class="bt">Begin</span></div></div></div>')
    return stage(col(rows, "New game") + page, "key", scrim=False)


# ── 31 · small panels (one proposal each) ───────────────────────────────────────────────────────────
def small():
    conf = fcard('<p class="msg">Overwrite Slot 1? The game saved there will be lost.</p>'
                 '<div class="bts"><span class="bt"><kbd>Enter</kbd>Overwrite</span><span class="bt"><kbd>Esc</kbd>Cancel</span></div>',
                 660, 420, 600)
    sleep = fcard('<div class="cc top">Day 3 · 22:40</div><div class="slp"><span class="kc">−</span><div><div class="cn">Sleep until 06:00'
                  '</div><div class="cc">7 hours</div></div><span class="kc">+</span></div>'
                  '<div class="bts"><span class="bt"><kbd>Enter</kbd>Sleep</span><span class="bt"><kbd>Esc</kbd>Get up</span></div>',
                  700, 400, 520)
    return [(stage(conf), "Confirm dialog (save over a slot). Message in the body face, the verb on the button."),
            (stage(sleep, "night"), "Sleep panel at the bed: ← → or − / + step the hour, the clock keeps running."),
            (stage('<div class="load">Loading…</div>', "black", scrim=False), "Loading: 31A plain word, bottom right."),
            (stage('<div class="lore"><div class="gl">Runners</div><p>The lowest rank the Company gives: a pair of legs '
                   'that carries what the Warden sends, where he sends it.</p></div><div class="load">Loading…</div>',
                   "black", scrim=False),
             "Loading: 31B a lore line you have unlocked (faction lore, glossary notes), bottom left.")]


def opt(label, title, text, st, cap=""):
    c = f"<figcaption>{cap}</figcaption>" if cap else ""
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div><figure>{st}{c}</figure></div>'


S26 = [opt("26A", "Column", "The menu is a slate column on the left like the tabs, the paused world dimmed beside it. "
           "Words as rows (selected = bone bar). Save / load and options open in the same column.", m26a()),
       opt("26B", "Centred card", "A small framed card in the middle, as the confirm dialog. Compact; save / load opens "
           "as a wider card.", m26b()),
       opt("26C", "Bare words", "No panel: the game's name and the words straight on the dimmed world, left-aligned. "
           "Same shape as the main menu (29B).", m26c())]
S27 = [opt("27A", "Rows + card", "One short row per slot (name, date); the card beside the picked row holds region, "
           "level, saved, played and Load / Delete. Save and Load are words at the top.", s27a()),
       opt("27B", "Two-line rows", "Every detail in the row (region · level · date · played), Load / Delete at the row's "
           "end on hover. No card.", s27b()),
       opt("27C", "Rows with a picture", "As 27B with a small capture of the moment of saving. New data: the save "
           "would store a screenshot.", s27c())]
S28 = [opt("28A", "Column", "A dark red wash over the world, the column with YOU ARE DEAD, the last-save line and the "
           "choices.", d28a()),
       opt("28B", "Centred card", "The same in a framed card in the middle.", d28b()),
       opt("28C", "Nothing but the choices", "The world turns grey and still; the choices sit in one line at the "
           "bottom. No title.", d28c())]
S29 = [opt("29A", "Column", "The main menu in the same column as 26A, over a still of the valley (key art to make).",
           mm29a()),
       opt("29B", "Bare words", "The title and words on the key art, no panel (as 26C).", mm29b())]
S30 = [opt("30A", "Three cards", "The three origins side by side, each with its painting, text, bonus, skill and "
           "belongings; pick one and Begin.", o30a()),
       opt("30B", "List + page", "Origins as rows in the column; the picked one opens as a page with its painting "
           "beside the text (as the Journal and Factions pages).", o30b())]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
.now{display:flex;gap:24px;flex-wrap:wrap}.now figure{margin:0}.now img{height:240px;border:1px solid #444;display:block}
figure{margin:0}figcaption{color:#9a9da3;font-size:14px;margin-top:6px}
.opt{margin-bottom:40px}.ol{margin-bottom:10px;max-width:1150px}
.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.grid2{display:grid;grid-template-columns:1fr 1fr;gap:20px}.grid2 .crop{width:100%;height:auto;aspect-ratio:16/9}.grid2 .zoom{zoom:.471}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 60% 45%,#39424a 0,#1d2228 60%,#0d0f13 100%)}
.world.dead{background:radial-gradient(900px 600px at 60% 45%,#4a2a28 0,#241817 60%,#0d0a0a 100%)}
.world.grey{filter:grayscale(1) brightness(.8)}
.world.key{background:linear-gradient(180deg,#2a3340 0,#3c4650 38%,#2b302c 55%,#15171a 100%)}
.world.key:after{content:"";position:absolute;left:0;right:0;top:40%;height:200px;background:radial-gradient(600px 80px at 70% 60%,#11141a 0,transparent 70%),radial-gradient(400px 60px at 30% 70%,#11141a 0,transparent 70%)}
.world.black{background:#050506}
.scrim{position:absolute;inset:0;background:#0B0D12a0}
.paused{position:absolute;right:60px;top:44px;font:600 20px Bahnschrift,sans-serif;letter-spacing:3px;text-transform:uppercase;color:#A7A9AC}
.col{position:absolute;left:72px;top:0;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.ct,.cn,.mw,.gl,.dt,.big,.sub,.sl,.otitle,kbd,.load,.kc{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.ct{position:absolute;left:54px;right:36px;top:52px;height:46px;border-bottom:1px solid #E4DCC860;display:flex;font-size:26px}
.ct span{box-shadow:0 4px 0 -1px #E4DCC8;display:flex;align-items:center}
.cin{position:absolute;left:54px;right:36px;top:122px}
.mw{height:56px;display:flex;align-items:center;padding-left:22px;font-size:26px;color:#cfc8b6}.mw kbd{margin-left:auto;margin-right:16px}
.mw.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8;color:#E4DCC8}
.mw.c{justify-content:center;padding:0}.mw.c kbd{display:none}
.mw.bare{font-size:34px;height:64px;padding-left:28px}.mw.bare.sel{background:linear-gradient(90deg,#171B24cc,transparent)}
.mw.inl{display:inline-flex;padding:0 30px;margin:0 6px;border:1.5px solid #E4DCC8a0;background:#171B24cc;height:58px}
kbd{font-size:15px;border:1.5px solid #E4DCC8aa;padding:1px 8px;color:#E4DCC8;background:#0E1118;margin-right:10px}
.card{position:absolute;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:24px 28px}
.cn{font-size:30px;line-height:1.05}.cn.c{text-align:center;margin-bottom:16px}.cc{color:#A7A9AC;margin:6px 0 10px}.cc.top{margin-top:0}
.sts{padding:4px 0 8px}.st{display:flex;justify-content:space-between;line-height:30px;color:#A7A9AC}.st b{color:#E4DCC8;font-weight:600}
.bts{display:flex;gap:12px;justify-content:center;margin-top:14px}.bts.l{justify-content:flex-start}
.bt{min-width:150px;text-align:center;border:1.5px solid #E4DCC8;background:#0E1118;padding:9px 16px;font-size:20px}
.bare-l{position:absolute;left:110px;top:220px}.big{font-size:72px;line-height:1;margin-bottom:46px;text-shadow:0 2px 12px #000}.big.s{font-size:54px;margin:10px 0 40px 14px}
.lw{width:520px}
.sub{display:flex;gap:30px;font-size:20px;color:#A7A9AC;border-bottom:1px solid #E4DCC840;height:38px;margin-bottom:10px}.sub span.on{color:#E4DCC8;box-shadow:0 3px 0 -1px #E4DCC8}
.sr{height:56px;display:flex;align-items:center;padding:0 16px 0 22px;font-size:20px}.sr.tall{height:84px}
.sr.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}.sl{font-size:22px;width:150px}.sd{margin-left:auto;color:#A7A9AC}.sr.tall .sd{margin-left:0;margin-top:4px}
.sd.dim{font-style:italic}.rb{margin-left:auto;display:flex;gap:10px}.rb em{font-style:normal;border:1.5px solid #E4DCC8;padding:6px 14px;font-size:18px}
.sr:not(.sel) .rb{visibility:hidden}
.thumb{width:112px;height:63px;background:linear-gradient(160deg,#4a5560,#2a3036 50%,#3a3226);border:1.5px solid #E4DCC88c;margin-right:20px;flex:none}
.dt{font-size:64px;margin:10px 0 10px 14px;color:#E4DCC8}.dt.c{text-align:center;margin:0 0 6px}
.last{color:#A7A9AC;margin:0 0 30px 22px;font-size:18px}.last.c{text-align:center;margin-left:0}
.dbot{position:absolute;left:0;right:0;bottom:90px;text-align:center}
.otitle{position:absolute;left:0;right:0;top:56px;text-align:center;font-size:40px}
.ocs{position:absolute;left:110px;right:110px;top:140px;display:flex;gap:30px}
.oc{flex:1;background:#171B24ee;border:1.5px solid #E4DCC860;padding:16px 18px;height:800px;overflow:hidden}.oc.sel{border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850}
.oi{height:300px;background:center 25%/cover;margin-bottom:14px}.oc .cn{font-size:26px;margin-bottom:8px}
.od{line-height:1.4;margin:0 0 10px;font-size:18px}.gl{color:#A7A9AC;font-size:17px;margin-top:10px;padding-bottom:4px;border-bottom:1px solid #E4DCC840}
ul{margin:6px 0 0;padding-left:20px;line-height:1.5}li.dim{color:#A7A9AC;font-style:italic;list-style:none;margin-left:-20px}
.obts{position:absolute;right:110px;bottom:50px;display:flex;gap:14px}
.page{position:absolute;left:740px;top:60px;width:1110px;bottom:60px;background:#171B24f2;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:34px;display:flex;gap:34px}
.oimg{width:450px;flex:none;background:center/cover}.otx{flex:1}.otx .cn{font-size:40px;margin-bottom:14px}.otx .od{font-size:20px;line-height:1.5}
.msg{font-size:22px;line-height:1.4;margin:4px 0 8px;text-align:center}
.slp{display:flex;align-items:center;justify-content:space-between;gap:20px;padding:6px 0}.slp .cn{font-size:34px;text-align:center}.slp .cc{text-align:center}
.kc{width:52px;height:52px;border:2px solid #E4DCC8;display:flex;align-items:center;justify-content:center;font-size:30px;background:#0E1118}
.load{position:absolute;right:80px;bottom:70px;font-size:28px;color:#A7A9AC;letter-spacing:4px}
.lore{position:absolute;left:80px;bottom:62px;width:820px}.lore p{font-size:22px;line-height:1.45;color:#cfc8b6;font-style:italic;margin:8px 0 0}
'''

sm = small()
html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · menus and system screens</title><style>{CSS}</style>
<h2>Today</h2>
<p class="lead">The Esc menu, the death screen, the main menu, the origin pick and the save list today are grey buttons in a
centred box. Every option below keeps their behaviour (the Esc menu and the death screen pause; Save disabled with its reason;
overwrite / load / delete confirms; Restart only with no save; the origin's details and painting). The Options screen's
content is section (g).</p>
<div class="now"><figure><img src="{ART}/Previews/UI_GameMenu_Preview.png"><figcaption>Game menu</figcaption></figure>
<figure><img src="{ART}/Previews/UI_DeathScreen_Preview.png"><figcaption>Death screen</figcaption></figure></div>
<h2>26 · Esc game menu</h2>{"".join(S26)}
<h2>27 · Save / load list</h2><p class="lead">Shown in the 26A column; the slot list itself is the choice. The save stores
the scene name as the region today ("StartingTown"); "Alderath Camp" needs a display name per region.</p>{"".join(S27)}
<h2>28 · Death screen</h2>{"".join(S28)}
<h2>29 · Main menu</h2><p class="lead">Continue shows the newest save under it. The key art does not exist yet (a still of the
valley, painted or captured).</p>{"".join(S29)}
<h2>30 · Origin pick (New game)</h2>{"".join(S30)}
<h2>31 · Small panels (one proposal each; loading has two)</h2>
<div class="grid2">{"".join(f"<figure>{s}<figcaption>{c}</figcaption></figure>" for s, c in sm)}</div>'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
