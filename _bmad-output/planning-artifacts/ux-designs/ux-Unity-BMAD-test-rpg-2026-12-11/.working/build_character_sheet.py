"""Slate & Bone comparison sheet 6: Stats, Skills and Factions tabs.
Usage: python build_character_sheet.py <out.html>"""
import sys, pathlib

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"
TABS = ["Inventory", "Journal", "Glossary", "Stats", "Skills", "Factions"]

# sample hero, mid Act 1 (values illustrative; names and texts are the game's)
ATTR = [("Strength", 24, 20, 4, "Melee damage; heavy weapons need it.", ["Woodcutter's Axe needs 12"]),
        ("Dexterity", 18, 18, 0, "Bow damage, lockpicking and pickpocketing.",
         ["Hunting Bow needs 15", "Expert Lockpicking needs 30", "Expert Pickpocketing needs 30"]),
        ("Endurance", 20, 19, 1, "Health and stamina.", []),
        ("Intelligence", 12, 12, 0, "Crafting and reading.", []),
        ("Defense", 16, 0, 16, "Comes from armor; lowers the damage taken.", [])]
SKILLS = [  # group, name, state, lp, desc, effect, reqs [(text, met)]
    ("Thievery", "Beginner Lockpicking", "learned", 10, "The basics of working a lock with picks and patience.",
     "Lets you open doors and chests secured with a beginner lock.", [("Dexterity 15", True)]),
    ("Thievery", "Expert Lockpicking", "short", 15, "Mastery of complex mechanisms that would stump most thieves.",
     "Lets you open doors and chests secured with an expert lock.",
     [("Dexterity 30", False, "you have 18"), ("Beginner Lockpicking", True)]),
    ("Thievery", "Beginner Pickpocketing", "can", 10, "Light fingers and a steady breath: lifting a purse from someone who isn't looking.",
     "Lets you pickpocket coins and light items while sneaking behind someone.", [("Dexterity 15", True)]),
    ("Thievery", "Expert Pickpocketing", "short", 15, "A thief's touch that reaches the bottom of a pocket before its owner feels a thing.",
     "Lets you also take heavy items (keys, papers). You reach faster and feel the mark stir sooner.", [("Dexterity 30", False, "you have 18"), ("Beginner Pickpocketing", False, "not learned")]),
    ("Crafting", "Smithing", "can", 10, "Working hot iron on the anvil into something worth carrying.",
     "Forge weapons at an anvil from known recipes.", []),
]
LP = 12
FACTIONS = [  # name, standing, rank, blocks, lore
    ("Company", "Member", "Member — Runner", [],
     [("The Company", "A trading house with a royal charter and a long memory for debts. It owns the barges, the "
       "warehouse, the farm and the quarry, and most of the people who work them."),
      ("Runners", "The lowest rank the Company gives: a pair of legs that carries what the Warden sends, where he "
       "sends it. Runners wear the Company's armor, and the guards count them as their own.")]),
    ("Brann's Crew", "Shunned", "", [("They shun members of the Company.", "Leaving the Company lifts it.")],
     [("Brann's Crew", "The men who answer to Brann: a few workers with leverage, a doorman, and whoever owes him. "
       "They don't call themselves anything. The camp calls them Brann's crew, quietly.")]),
    ("Bandits", "Hostile", "", [], []),
    ("? ? ?", "", "", [], []),
]


def tabs(active):
    return '<div class="tabs">' + "".join(
        f'<span class="{"on" if n == active else ""}">{n}</span>' for n in TABS) + "</div>"


def col(active, inner, foot=""):
    f = f'<div class="ft">{foot}</div>' if foot else ""
    return f'<div class="col">{tabs(active)}<div class="lst">{inner}</div>{f}</div>'


def gh(t):
    return f'<div class="gh">{t}</div>'


def kv(k, v, sel=False, cls="", w=""):
    ww = f'<span class="qw">{w}</span>' if w else ""
    return f'<div class="kv{" sel" if sel else ""} {cls}"><span>{k}</span>{ww}<b>{v}</b></div>'


def stage(body):
    return f'<div class="crop"><div class="zoom"><div class="stage"><div class="world"></div>{body}</div></div></div>'


def card(top, inner, left=968, w=520):
    return f'<div class="card" style="left:{left}px;top:{top}px;width:{w}px">{inner}</div>'


def page(inner):
    return f'<div class="page">{inner}</div>'


def bar(cur, mx, cls):
    return f'<div class="bar {cls}"><i style="width:{cur / mx * 100:.0f}%"></i></div>'


ROW_TOP = 122


# ── 18 · Stats ──────────────────────────────────────────────────────────────────────────────────────
def s18a():
    rows = gh("Progression") + kv("Level", 4) + kv("Experience", "1,240 / 1,500") + kv("Learning points", LP)
    rows += gh("Vitals") + kv("Health", "96 / 120") + kv("Stamina", "80 / 100")
    rows += gh("Attributes") + "".join(kv(n, v) for n, v, *_ in ATTR)
    rows += gh("Factions") + kv("Company — Runner", "", cls="link")
    return stage(col("Stats", rows))


def s18b():
    rows = gh("Progression") + kv("Level", 4) + kv("Experience", "1,240 / 1,500") + kv("Learning points", LP)
    rows += gh("Vitals") + kv("Health", "96 / 120") + kv("Stamina", "80 / 100")
    rows += gh("Attributes") + "".join(kv(n, v, n == "Dexterity") for n, v, *_ in ATTR)
    rows += gh("Factions") + kv("Company — Runner", "", cls="link")
    n, v, b, g, what, needs = ATTR[1]
    nd = "".join(f'<div class="st"><span>{x}</span></div>' for x in needs)
    inner = (f'<div class="cn">{n}</div><div class="cc">{what}</div>'
             f'<div class="sts"><div class="st"><span>Trained</span><b>{b}</b></div>'
             f'<div class="st"><span>From equipment</span><b>{"+" + str(g) if g else "0"}</b></div>'
             f'<div class="st tot"><span>Total</span><b>{v}</b></div></div>'
             f'<div class="gl">Asked for by</div><div class="sts">{nd}</div>')
    # Dexterity row top: header rows... compute approx
    return stage(col("Stats", rows) + card(536, inner))


def s18c():
    head = (f'<div class="lvl"><span class="ln">4</span><div><div class="lt">Level</div>'
            f'{bar(1240 - 1000, 500, "xp")}<div class="lx">1,240 / 1,500 experience · {LP} learning points</div></div></div>')
    vit = (f'<div class="vt"><span>Health</span>{bar(96, 120, "hp")}<b>96 / 120</b></div>'
           f'<div class="vt"><span>Stamina</span>{bar(80, 100, "sp")}<b>80 / 100</b></div>')
    attrs = '<div class="grid">' + "".join(
        f'<div class="at"><div class="an">{n}</div><div class="av">{v}</div>'
        f'<div class="ag">{"+" + str(g) + " from equipment" if g else "&nbsp;"}</div></div>' for n, v, b, g, *_ in ATTR) + "</div>"
    rows = head + gh("Vitals") + vit + gh("Attributes") + attrs + gh("Factions") + kv("Company — Runner", "", cls="link")
    return stage(col("Stats", rows))


# ── 19 · Skills ─────────────────────────────────────────────────────────────────────────────────────
STATE_WORD = {"learned": "Learned", "can": "{lp} LP", "short": "Out of reach"}


def skill_card(s):
    g, n, st, lp, d, e, reqs = s
    rq = ""
    for r in reqs:
        t, met = r[0], r[1]
        extra = r[2] if len(r) > 2 else ""
        rq += (f'<div class="st"><span>{t}</span><b class="{"pos" if met else "neg"}">'
               f'{"met" if met else extra}</b></div>')
    cost = "learned" if st == "learned" else f"{lp} LP"
    return (f'<div class="cn">{n}</div><div class="cc">{g} · {cost}</div><div class="ds">{d}</div>'
            f'<div class="ef">{e}</div>' + (f'<div class="gl">Needs</div><div class="sts">{rq}</div>' if rq else ""))


def skill_row(s, sel):
    g, n, st, lp, *_ = s
    w = STATE_WORD[st].format(lp=lp)
    cls = {"learned": "", "can": "", "short": "dim"}[st]
    return kv(n, "", sel, cls, w)


def s19a():
    rows, g0 = "", None
    for i, s in enumerate(SKILLS):
        if s[0] != g0:
            rows += gh(s[0]); g0 = s[0]
        rows += skill_row(s, i == 1)
    return stage(col("Skills", rows, f'Learning points <b>{LP}</b>') + card(202, skill_card(SKILLS[1])))


def s19b():
    lad = ""
    for fam, tiers in [("Lockpicking", [SKILLS[0], SKILLS[1]]), ("Pickpocketing", [SKILLS[2], SKILLS[3]]),
                       ("Smithing", [SKILLS[4]])]:
        cells = ""
        for t in tiers:
            nm = t[1].split(" ")[0] if len(tiers) > 1 else "Smithing"
            cells += f'<span class="tier {t[2]}{" sel" if t is SKILLS[1] else ""}"><em>{nm}</em><small>{STATE_WORD[t[2]].format(lp=t[3])}</small></span>'
            if t is not tiers[-1]:
                cells += '<span class="arr"></span>'
        lad += f'<div class="lad"><div class="lf">{fam}</div><div class="lc">{cells}</div></div>'
    return stage(col("Skills", lad, f'Learning points <b>{LP}</b>') + card(122, skill_card(SKILLS[1])))


def s19c():
    groups = [("Learned", [SKILLS[0]]), ("Can learn now", [SKILLS[2], SKILLS[4]]),
              ("Out of reach", [SKILLS[1], SKILLS[3]])]
    rows = ""
    for gname, ss in groups:
        rows += gh(gname) + "".join(skill_row(s, s is SKILLS[1]) for s in ss)
    return stage(col("Skills", rows, f'Learning points <b>{LP}</b>') + card(398, skill_card(SKILLS[1])))


# ── 20 · Factions ───────────────────────────────────────────────────────────────────────────────────
def fac_rows(sel="Brann's Crew", scale=False):
    out = ""
    for n, st, rank, *_ in FACTIONS:
        sc = ""
        if scale and st:
            steps = ["Hostile", "Shunned", "Neutral", "Friendly", "Member"]
            sc = '<span class="scale">' + "".join(
                f'<i class="{"on" if s == st else ""}"></i>' for s in steps) + "</span>"
        cls = "dim" if not st else ""
        out += (f'<div class="kv fr{" sel" if n == sel else ""} {cls}"><span class="em"></span><span>{n}</span>'
                f'{sc}<span class="qw {"neg" if st in ("Shunned", "Hostile") else ""}">{st}</span></div>')
    return out


def fac_body(f):
    n, st, rank, blocks, lore = f
    bl = "".join(f'<div class="shun"><b>Shunned</b><p>{a}</p><p>{b}</p></div>' for a, b in blocks)
    lr = "".join(f'<div class="gl">{t}</div><p class="lp">{x}</p>' for t, x in lore)
    rk = f'<div class="ef">{rank}</div>' if rank else ""
    return f'<div class="cn">{n}</div><div class="cc">{st}</div>{rk}{bl}{lr}'


def s20a():
    return stage(col("Factions", fac_rows()) + card(186, fac_body(FACTIONS[1])))


def s20b():
    return stage(col("Factions", fac_rows()) + page(fac_body(FACTIONS[1])))


def s20c():
    return stage(col("Factions", fac_rows(scale=True)) + page(fac_body(FACTIONS[1])))


def opt(label, title, text, st):
    return (f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div>'
            f'{st}</div>')


S18 = [
    opt("18A", "Ledger", "Everything in the slate column as name / value rows under small headings, like the detail "
        "card's stat lines. Read-only; the world stays clear on the right. The rank line still opens Factions.", s18a()),
    opt("18B", "Ledger + card", "Same rows, but a row can be picked like an inventory row and the card beside it says "
        "what the stat does, how much is trained and how much comes from equipment, and what in your bag or your "
        "skills asks for it.", s18b()),
    opt("18C", "Character sheet", "Level as a big numeral with its experience bar, vitals as bars with numbers, "
        "attributes as a grid of tiles with the equipment part under each number. More of a sheet, less of a list.",
        s18c()),
]
S19 = [
    opt("19A", "List by line + card", "The Inventory pattern: skills grouped by line (Thievery, Crafting), each row "
        "with a word on the right (LEARNED, the LP cost, OUT OF REACH, greyed but pickable). The card follows the "
        "row: description, effect, and each requirement with <i>met</i> or what you have. Learning points under the "
        "list where gold sits in the Inventory.", s19a()),
    opt("19B", "Ladders", "Each skill as its tiers on one line (Beginner → Expert), so the path reads at a glance; "
        "the card sits at the top beside the column. Works while every skill has at most two or three tiers.",
        s19b()),
    opt("19C", "Grouped by what you can do", "Learned · Can learn now · Out of reach, instead of by line. Answers "
        "\"what can I spend my points on?\" first; the line (Thievery…) moves into the card.", s19c()),
]
S20 = [
    opt("20A", "List + card", "Rows with the emblem well, the name and the standing word (Shunned and Hostile in "
        "danger red, never colour alone: the word is there). The card follows the row and holds the rank, the "
        "Shunned block with its cause and fix, and the unlocked lore. An undiscovered faction is a greyed ? ? ?.",
        s20a()),
    opt("20B", "List + page", "Same rows; the faction opens as a full page like the Journal's diary page (14A). "
        "Lore reads as headed paragraphs; a long lore list has room.", s20b()),
    opt("20C", "Page + standing scale", "As 20B, with a five-step scale on each row (Hostile · Shunned · Neutral · "
        "Friendly · Member) and the current step lit. Shows where you stand relative to the others, still without a "
        "number. Former member has no step.", s20c()),
]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
.now{display:flex;gap:24px;flex-wrap:wrap}.now figure{margin:0}.now img{height:300px;border:1px solid #444;display:block}
figure{margin:0}figcaption{color:#9a9da3;font-size:14px;margin-top:6px}
.opt{margin-bottom:40px}.ol{margin-bottom:10px;max-width:1150px}
.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 60% 45%,#39424a 0,#1d2228 60%,#0d0f13 100%)}
.col{position:absolute;left:72px;top:0;width:846px;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.tabs,.gh,.cn,.gl,.qw,.lf,.lt,.an,.shun b,.tier em,.tier small{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.tabs{position:absolute;left:54px;right:36px;top:52px;height:46px;border-bottom:1px solid #E4DCC860;display:flex;gap:30px;font-size:24px;color:#A7A9AC}
.tabs span{height:46px;display:flex;align-items:center}.tabs span.on{color:#E4DCC8;box-shadow:0 4px 0 -1px #E4DCC8}
.lst{position:absolute;left:54px;right:36px;top:122px;bottom:180px;overflow:hidden}
.ft{position:absolute;left:62px;right:44px;top:908px;border-top:1px solid #E4DCC860;padding-top:8px;color:#A7A9AC}.ft b{color:#E4DCC8;margin-left:8px}
.gh{color:#A7A9AC;font-size:18px;height:52px;padding:22px 0 0 14px;border-bottom:1px solid #E4DCC830}
.gh:first-child{height:34px;padding-top:4px}
.kv{height:46px;display:flex;align-items:center;padding:0 12px 0 22px;font-size:20px}
.kv b{margin-left:auto;font-weight:600}.kv .qw{margin-left:auto;font-size:16px;color:#A7A9AC}.kv .qw+b{margin-left:16px}
.kv.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}.kv.dim>span:not(.qw){color:#A7A9AC}
.kv.link>span{border-bottom:1.5px solid #E4DCC880}
.qw.neg{color:#C96A5E!important}
.card{position:absolute;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:20px 24px}
.page{position:absolute;left:968px;top:60px;width:880px;bottom:60px;background:#171B24f2;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:34px 44px}
.cn{font-size:30px;line-height:1.05}.page .cn{font-size:40px}.cc{color:#A7A9AC;margin:6px 0 10px;padding-bottom:12px;border-bottom:1px solid #E4DCC850}
.sts{padding:4px 0 8px}.st{display:flex;justify-content:space-between;line-height:30px;color:#A7A9AC}.st b{color:#E4DCC8;font-weight:600}
.st.tot{border-top:1px solid #E4DCC840;margin-top:4px;color:#E4DCC8}
.st b.pos{color:#8FA06A}.st b.neg{color:#C96A5E}
.gl{color:#A7A9AC;font-size:17px;margin-top:14px;padding-bottom:4px;border-bottom:1px solid #E4DCC840}
.ds{font-style:italic;color:#A7A9AC;line-height:1.3;padding-bottom:8px}.ef{line-height:1.35;padding:4px 0 6px}
.lp{font-size:20px;line-height:1.5;margin:8px 0 6px}
.lvl{display:flex;gap:26px;align-items:center;padding:6px 0 10px 14px}.ln{font:600 96px/1 Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed}
.lvl>div{flex:1}.lt{font-size:20px;color:#A7A9AC;margin-bottom:8px}.lx{color:#A7A9AC;margin-top:8px}
.bar{height:14px;background:#0E1118;border:2px solid #E4DCC8;position:relative;flex:1}.bar i{position:absolute;inset:0 auto 0 0}
.bar.xp{height:7px;border-width:1px}.bar.xp i{background:#E4DCC8}.bar.hp i{background:#B4483D}.bar.sp i{background:#C9A24A}
.vt{display:flex;align-items:center;gap:18px;height:46px;padding:0 12px 0 22px;font-size:20px}.vt span{width:110px}.vt b{width:110px;text-align:right;font-weight:600}
.grid{display:grid;grid-template-columns:repeat(5,1fr);gap:10px;padding:14px 0}
.at{border:1.5px solid #E4DCC860;background:#0E1118;padding:12px 8px;text-align:center}.an{font-size:16px;color:#A7A9AC}
.av{font:600 44px/1.1 Bahnschrift,sans-serif}.ag{font-size:14px;color:#A7A9AC;min-height:18px}
.lad{padding:14px 0 18px 14px;border-bottom:1px solid #E4DCC830}.lf{color:#A7A9AC;font-size:18px;margin-bottom:12px}
.lc{display:flex;align-items:center}.tier{width:220px;height:74px;border:1.5px solid #E4DCC8a0;background:#0E1118;display:flex;flex-direction:column;justify-content:center;padding-left:16px}
.tier em{font-style:normal;font-size:22px}.tier small{font-size:15px;color:#A7A9AC}.tier.short{border-color:#E4DCC840}.tier.short em{color:#A7A9AC}
.tier.learned{background:#2C3342}.tier.sel{box-shadow:inset 6px 0 0 #E4DCC8,0 0 0 3px #E4DCC8}
.arr{width:46px;height:2px;background:#E4DCC880;position:relative}.arr:after{content:"";position:absolute;right:0;top:-5px;border:6px solid transparent;border-left:8px solid #E4DCC880;border-right:0}
.fr{height:64px}.em{width:48px;height:48px;border:1.5px solid #E4DCC88c;background:#0E1118;margin-right:16px;flex:none}
.scale{display:flex;gap:4px;margin-left:auto}.scale i{width:22px;height:8px;background:#E4DCC830}.scale i.on{background:#E4DCC8}.scale+.qw{margin-left:16px;width:90px;text-align:right}
.shun{border-left:4px solid #C96A5E;background:#C96A5E14;padding:8px 14px;margin:10px 0}.shun b{color:#C96A5E;font-size:17px}.shun p{margin:4px 0;line-height:1.35}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · Stats, Skills, Factions</title><style>{CSS}</style>
<h2>Today</h2>
<p class="lead">Stats and Skills today: one framed box in the middle of the screen (Stats: Progression / Vitals / Attributes /
Factions as "STR: 24" lines; Skills: a list box and a detail panel). Factions uses the quest log's two rects. Below, all three
sit in the accepted frame (slate column, tabs as words, world on the right). The strip shows the Journal and Glossary words
from sheet 5; the Map word is a question for later. Values are a sample hero; names and texts are the game's.</p>
<div class="now"><figure><img src="{ART}/Previews/UI_Character_Preview.png"><figcaption>Stats (preview capture)</figcaption></figure>
<figure><img src="{ART}/Previews/UI_Skills_Preview.png"><figcaption>Skills (preview capture, rows built at runtime)</figcaption></figure></div>
<h2>18 · Stats</h2>{"".join(S18)}
<h2>19 · Skills</h2>
<p class="lead">The game's five skills. Requirements never rely on colour: each says <i>met</i> or what you have.</p>{"".join(S19)}
<h2>20 · Factions</h2>
<p class="lead">Text only from the faction model, as today: name, standing word, rank held, Shunned cause and fix, unlocked
lore; never an NPC's membership nor a number other than the fine. Brann's Crew is picked, shunning the player for being a
Company runner.</p>{"".join(S20)}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
