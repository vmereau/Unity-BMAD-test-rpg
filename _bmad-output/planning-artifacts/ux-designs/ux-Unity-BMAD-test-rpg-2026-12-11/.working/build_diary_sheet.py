"""Slate & Bone comparison sheet 5: the Quests tab as the hero's diary + glossary.
Usage: python build_diary_sheet.py <out.html>"""
import sys, pathlib

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"

# ── real content (Data/Quests, Data/NPCs) ───────────────────────────────────────────────────────────
OPEN = [("Counted Twice", "main", "Reeve Pell"), ("A Place in the Company", "main", "Warden Voss"),
        ("Something New", "side", "Aldric Sorn"), ("The Sealed Passage", "side", "Old Hobb"),
        ("Five a Boat", "side", "Ketch")]
DONE = [("Counted Once More", "main", "Osgar Pruitt"), ("Company Paper", "main", "Osgar Pruitt")]
FAILED = [("Ink, Not Chalk", "side", "Brann")]

START = "Reeve Pell's tithe barn is short every dawn, and the lock is never forced. He'll pay for the thief's name."
STEPS = [  # title, description, entries, done
    ("Ask around the farm", "Pell wants me to ask the field gang, who work next to the barn every day, and Venn, the "
     "guard on the fields gate.",
     ["Pim says nobody watches the barn once the gang is out. Anyone hungry enough could slip in.",
      "Gerrit doesn't think it's a worker, since they'd be the first suspected. It's someone who knows the place "
      "well, though. Someone nobody counts.",
      "I asked Venn at the fields gate about Pell's grain. He wasn't much help, not by daylight anyway."], True),
    ("A man with a key", "Aldric the cook hears what sells in the camp after dark. He might know where Pell's grain goes.",
     ["Aldric says the barn grain reaches the gang's tent after midnight, carried by a man who didn't need to climb in."],
     True),
    ("Watch the barn", "Whoever empties the barn does it at night. Wait by the tithe barn after midnight.", [], False),
]
STAMPS = ["Day 2, morning", "Day 2, noon", "Day 2, dusk", "Day 3, morning", "Day 3, evening"]

PEOPLE = [  # group, name, words, note, quests
    ("The Company", "Warden Voss", "", "Runs the Company in the valley from the fort. Offered me a place as a runner, "
     "and told me what it would cost.", ["A Place in the Company"]),
    ("The Company", "Reeve Pell", "", "Counts the tithe barn at dusk and again at dawn. Until he has his thief, "
     "everyone new is on his list. Me first.", ["Counted Twice"]),
    ("The Company", "Osgar Pruitt", "", "Keeps the warehouse books. Wants every crate counted twice; trusts my count now.",
     ["Counted Once More", "Company Paper"]),
    ("The Company", "Osric Venn", "dead", "Garrison guard on the fields gate, with a key to the barn.", ["Counted Twice"]),
    ("The gang", "Brann", "trader", "Runs the gang from the house across the river. Writes down every sack he buys.",
     ["Ink, Not Chalk"]),
    ("The gang", "Ketch", "", "Brann's man on the water. Pays by the boatload.", ["Five a Boat"]),
    ("The camp", "Aldric Sorn", "trainer", "The cook. Hears what sells in the camp after dark. Taught me to cook.",
     ["Something New", "Counted Twice"]),
    ("The camp", "Pim", "", "Field gang. Works next to the barn every day.", ["Counted Twice"]),
    ("The camp", "Gerrit", "", "Field gang. Thinks the thief is someone nobody counts.", ["Counted Twice"]),
    ("The camp", "Old Hobb", "", "Talks about the ruins as if he had been inside.", ["The Sealed Passage"]),
]
PLACES = [
    ("The camp", "Tithe barn", "Company", "Pell's grain store on the farm. Locked at night; the lock is never forced."),
    ("The camp", "Warehouse", "Company", "The Company's stores by the quay. Osgar's floor."),
    ("The camp", "Cookhouse", "", "Aldric's kitchen and the mess shelter. The store behind it is off limits."),
    ("The camp", "Fort tower", "Company", "The Warden's seat. You see it from everywhere in the camp."),
    ("Across the river", "Gang house", "gang", "Brann's lodge on its rubble base. The door is watched."),
    ("Across the river", "Wretches' Shelves", "", "Hovels cut into the rock of the bank."),
    ("Beyond the camp", "The ruins", "", "An arch and a tower on the lip above the tents. Older than anyone here."),
]


def tabs(active, word="Quests"):
    names = ["Inventory", word, "Stats", "Skills", "Factions"]
    return '<div class="tabs">' + "".join(
        f'<span class="{"on" if n == active else ""}">{n}</span>' for n in names) + "</div>"


def subtabs(items, active):
    return '<div class="sub">' + "".join(
        f'<span class="{"on" if n == active else ""}">{n}</span>' for n in items) + "</div>"


def column(inner, top_word="Quests", active=None, sub=""):
    return (f'<div class="col">{tabs(active or top_word, top_word)}{sub}<div class="lst">{inner}</div>'
            f'</div>')


def qrow(title, sel=False, word="", dot=False):
    w = f'<span class="qw">{word}</span>' if word else ""
    d = '<i class="nd"></i>' if dot else ""
    return f'<div class="qr{" sel" if sel else ""}"><span class="qt">{d}{title}</span>{w}</div>'


def head(text):
    return f'<div class="gh">{text}</div>'


def page(inner, cls=""):
    return f'<div class="page {cls}">{inner}</div>'


def stage(body):
    return f'<div class="crop"><div class="zoom"><div class="stage"><div class="world"></div>{body}</div></div></div>'


def ptitle(sub="Reeve Pell · in progress"):
    return f'<div class="pt">Counted Twice</div><div class="ps">{sub}</div>'


# ── list used in section 14 (neutral: today's three tabs) ───────────────────────────────────────────
def list_tabs(sel=0):
    s = subtabs([f"In progress ({len(OPEN)})", f"Done ({len(DONE)})", f"Failed ({len(FAILED)})"],
                f"In progress ({len(OPEN)})")
    rows = "".join(qrow(t, i == sel) for i, (t, _, _) in enumerate(OPEN))
    return column(rows, sub=s)


# ── 14 · how the open quest reads ───────────────────────────────────────────────────────────────────
def p14a():
    paras = [START] + [e for s in STEPS for e in ([s[1]] if False else []) + s[2]]
    body = "".join(f"<p>{p}</p>" for p in paras)
    nxt = STEPS[-1][1]
    return page(ptitle() + f'<div class="prose">{body}</div><div class="next"><span>Next</span>{nxt}</div>')


def p14b():
    out = f'<div class="prose"><p>{START}</p></div>'
    for t, d, es, done in STEPS:
        if done:
            out += f'<div class="sh done"><span class="mk">+</span>{t}<span class="sw">Done</span></div>'
        else:
            ent = "".join(f"<p>{e}</p>" for e in es)
            out += (f'<div class="sh now"><span class="mk">−</span>{t}<span class="sw">Now</span></div>'
                    f'<div class="sb"><p class="sd">{d}</p>{ent}</div>')
    # open the first step too to show an expanded done step
    return page(ptitle() + out)


def p14c():
    ents = [START] + STEPS[0][2] + STEPS[1][2]
    body = "".join(f'<div class="de"><span class="ds">{STAMPS[i]}</span><p>{e}</p></div>' for i, e in enumerate(ents))
    return page(ptitle() + f'<div class="dated">{body}</div><div class="next"><span>Next</span>{STEPS[-1][1]}</div>')


# ── 15 · the quest list ─────────────────────────────────────────────────────────────────────────────
def l15a():
    return list_tabs(0)


def l15b():
    main = [q for q in OPEN if q[1] == "main"]
    side = [q for q in OPEN if q[1] == "side"]
    closed = [(t, "Done") for t, _, _ in DONE] + [(t, "Failed") for t, _, _ in FAILED]
    rows = head("Main") + "".join(qrow(t, t == "Counted Twice") for t, _, _ in main)
    rows += head("Side") + "".join(qrow(t) for t, _, _ in side)
    rows += head("Closed") + "".join(qrow(t, word=w) for t, w in closed)
    return column(rows)


def l15c():
    order = [("Counted Twice", True), ("Something New", True), ("A Place in the Company", False),
             ("Five a Boat", False), ("The Sealed Passage", False)]
    rows = "".join(qrow(t, t == "Counted Twice", dot=n, word="New entry" if n else "") for t, n in order)
    rows += head("Closed") + "".join(qrow(t, word="Done") for t, _, _ in DONE) + "".join(
        qrow(t, word="Failed") for t, _, _ in FAILED)
    return column(rows)


# ── 16 · glossary ───────────────────────────────────────────────────────────────────────────────────
def people_rows(sel="Reeve Pell"):
    out, g0 = "", None
    for g, n, w, _, _ in PEOPLE:
        if g != g0:
            out += head(g)
            g0 = g
        out += qrow(n, n == sel, word=w)
    return out


def person_page(name="Reeve Pell"):
    g, n, w, note, qs = next(p for p in PEOPLE if p[1] == name)
    ql = "".join(f'<div class="ql">{q}</div>' for q in qs)
    return page(f'<div class="pt">{n}</div><div class="ps">{g}{" · " + w if w else ""}</div>'
                f'<div class="prose"><p>{note}</p></div><div class="gl">In my diary</div>{ql}', "short")


def g16a():
    s = subtabs(["Quests", "People", "Places"], "People")
    return column(people_rows(), sub=s) + person_page()


def g16b():
    s = subtabs(["People", "Places"], "People")
    names = ["Inventory", "Quests", "Glossary", "Stats", "Skills", "Factions"]
    t = '<div class="tabs">' + "".join(f'<span class="{"on" if n == "Glossary" else ""}">{n}</span>' for n in names) + "</div>"
    col = f'<div class="col">{t}{s}<div class="lst">{people_rows()}</div></div>'
    return col + person_page()


def g16c():
    # the diary page with linked names; one name opened as a small card beside the page
    txt = (START.replace("Reeve Pell", '<u>Reeve Pell</u>') )
    e = [STEPS[0][2][0].replace("Pim", "<u>Pim</u>"), STEPS[0][2][1].replace("Gerrit", "<u>Gerrit</u>"),
         STEPS[0][2][2].replace("Venn", "<u>Venn</u>"), STEPS[1][2][0].replace("Aldric", "<u class=hov>Aldric</u>")]
    body = "".join(f"<p>{p}</p>" for p in [txt] + e)
    pg = page(ptitle() + f'<div class="prose">{body}</div><div class="next"><span>Next</span>{STEPS[-1][1]}</div>')
    g, n, w, note, qs = next(p for p in PEOPLE if p[1] == "Aldric Sorn")
    card = (f'<div class="gcard"><div class="cn">{n}</div><div class="cc">{g} · {w}</div>'
            f'<div class="cd">{note}</div></div>')
    return list_tabs(0) + pg + card


def place_page():
    return ""


# ── 17 · the tab's word ─────────────────────────────────────────────────────────────────────────────
def strip(word):
    return f'<div class="strip">{tabs(word, word)}</div>'


def opt(label, title, text, stage_html, cap=""):
    c = f"<figcaption>{cap}</figcaption>" if cap else ""
    return (f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div>'
            f'<figure>{stage_html}{c}</figure></div>')


S14 = [
    opt("14A", "Diary page", "Every entry the quest has written so far, in order, as plain paragraphs of the hero's "
        "voice. No step headings, no ticks. The open step's lead sits under a hairline as <i>Next</i>. Reads like "
        "Gothic's logbook; the steps still drive progress toasts, they just aren't drawn.",
        stage(list_tabs(0) + p14a())),
    opt("14B", "Steps kept", "Today's structure restyled: the opening entry, then each step as a condensed heading with a "
        "word (DONE / NOW). Done steps fold to one line (click to unfold); the open step shows its lead and its entries. "
        "Easiest to scan; reads more like a checklist than a diary.", stage(list_tabs(0) + p14b())),
    opt("14C", "Dated diary", "As 14A, but each entry carries the in-game day and time it was written in the margin. "
        "Needs new save data: the moment each quest part became true (nothing stores it today).",
        stage(list_tabs(0) + p14c())),
]
S15 = [
    opt("15A", "Three words", "Today's Started / Completed / Failed tabs as plain words on a hairline under the screen "
        "tabs, with counts. One list at a time.", stage(l15a() + p14a())),
    opt("15B", "Main · Side · Closed", "One list under three small headings. Done and failed quests sit together under "
        "Closed with their word. Needs a main / side flag on each quest (QuestSO has none today).",
        stage(l15b() + p14a())),
    opt("15C", "Latest first", "One list, the quest with the newest entry on top; a torch dot and NEW ENTRY until you open "
        "it. Closed quests under one heading at the bottom. No main / side flag needed.", stage(l15c() + p14a())),
]
S16 = [
    opt("16A", "People and Places inside the Quests tab", "A second row of words in the column: Quests · People · "
        "Places. People are grouped by camp (The Company / The gang / The camp), with a word for trainer, trader, dead. "
        "The page holds a short note in the hero's voice and the quests the person appears in.", stage(g16a())),
    opt("16B", "Its own tab", "Glossary becomes a sixth screen tab (People · Places inside). Same lists and page as 16A, "
        "but the Quests tab stays only quests.", stage(g16b())),
    opt("16C", "Names in the diary only", "No lists: every known name in the diary text is underlined; hovering or "
        "clicking one opens a small card beside the page. Nothing to browse; the glossary is found only through the text.",
        stage(g16c())),
]
S17 = "".join(
    f'<div class="opt"><div class="ol"><b>{l}</b> <strong>{w}</strong><span>{t}</span></div>{strip(w)}</div>'
    for l, w, t in [("17A", "Quests", "Today's word. Plain about what the screen holds."),
                    ("17B", "Diary", "Says whose voice it is (the hero's). Gothic Remake calls it a diary."),
                    ("17C", "Journal", "Neutral between the two.")])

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
.tabs,.sub,.gh,.pt,.sh,.cn,.gl,.next span,.qw{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.tabs{position:absolute;left:54px;right:36px;top:52px;height:46px;border-bottom:1px solid #E4DCC860;display:flex;gap:38px;font-size:26px;color:#A7A9AC}
.tabs span{height:46px;display:flex;align-items:center}.tabs span.on{color:#E4DCC8;box-shadow:0 4px 0 -1px #E4DCC8}
.sub{position:absolute;left:54px;right:36px;top:118px;height:36px;border-bottom:1px solid #E4DCC840;display:flex;gap:30px;font-size:20px;color:#A7A9AC}
.sub span.on{color:#E4DCC8;box-shadow:0 3px 0 -1px #E4DCC8}
.lst{position:absolute;left:54px;right:36px;top:172px;bottom:120px;overflow:hidden}
.col:not(:has(.sub)) .lst{top:122px}
.gh{color:#A7A9AC;font-size:18px;padding:18px 0 6px 14px;border-bottom:1px solid #E4DCC830;margin-bottom:4px}
.gh:first-child{padding-top:4px}
.qr{height:46px;display:flex;align-items:center;position:relative;padding-left:22px}
.qr.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.qt{font-size:20px}.qw{margin-left:auto;margin-right:12px;font-size:16px;color:#A7A9AC}
.nd{display:inline-block;width:9px;height:9px;background:#E0A35A;transform:rotate(45deg);margin-right:12px;vertical-align:2px}
.page{position:absolute;left:968px;top:60px;width:880px;bottom:60px;background:#171B24f2;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:34px 44px}
.page.short{bottom:auto}
.pt{font-size:40px;line-height:1}.ps{color:#A7A9AC;margin:8px 0 16px;padding-bottom:16px;border-bottom:1px solid #E4DCC850}
.prose p{font-size:20px;line-height:1.5;margin:0 0 14px;color:#E4DCC8}
.prose u,.page u{text-decoration:none;border-bottom:1.5px solid #E4DCC8a0}.page u.hov{background:#2C3342;border-bottom-color:#E4DCC8}
.next{margin-top:18px;padding-top:14px;border-top:1px solid #E4DCC850;font-size:20px;line-height:1.5;font-style:italic;color:#E4DCC8}
.next span{display:block;font-style:normal;font-size:18px;color:#E0A35A;margin-bottom:4px}
.sh{display:flex;align-items:center;font-size:22px;height:44px;border-top:1px solid #E4DCC840;margin-top:6px}
.sh .mk{width:26px;color:#A7A9AC;font-family:"Segoe UI";font-size:22px}
.sh.done{color:#A7A9AC}.sh .sw{margin-left:auto;font-size:16px;color:#A7A9AC}.sh.now .sw{color:#E0A35A}
.sb{padding:4px 0 0 26px}.sb p{font-size:20px;line-height:1.5;margin:0 0 12px}.sb p.sd{font-style:italic;color:#A7A9AC}
.dated .de{display:flex;gap:20px;margin-bottom:12px}.de .ds{flex:none;width:150px;color:#A7A9AC;font-size:18px;padding-top:2px;text-align:right}
.de p{margin:0;font-size:20px;line-height:1.5}
.gl{color:#A7A9AC;font-size:18px;margin-top:22px;padding-bottom:6px;border-bottom:1px solid #E4DCC840}.ql{font-size:20px;padding:8px 0}
.gcard{position:absolute;left:1240px;top:640px;width:430px;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:18px 20px}
.cn{font-size:28px}.cc{color:#A7A9AC;margin:4px 0 10px;padding-bottom:10px;border-bottom:1px solid #E4DCC850}.cd{font-size:20px;line-height:1.45}
.strip{position:relative;width:1152px;height:110px;background:#171B24;border:1px solid #3a3d44;overflow:hidden}.strip .tabs{zoom:.9;top:20px;left:40px;right:auto;gap:38px}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · the diary and glossary</title><style>{CSS}</style>
<h2>Today</h2>
<p class="lead">The quest log today (pre-Slate capture): Started / Completed / Failed tabs, a list, and a right panel with the
quest's description and collapsible steps, each with its lead and its journal lines. The journal lines are already written
in the hero's voice ("I asked Venn at the fields gate…"). There is no glossary. In every option below the screen keeps the
accepted Inventory frame: the slate column on the left with the screen tabs as words on a hairline, the world visible on
the right. The quest is <i>Counted Twice</i>, as far as the player has got (two steps done, waiting by the barn).</p>
<div class="now"><figure><img src="{ART}/Previews/UI_QuestLog_Preview.png"><figcaption>Quest log (preview capture, older
than the restyled tab strip)</figcaption></figure></div>
<h2>14 · How the open quest reads</h2>
<p class="lead">Same quest, same entries; only how they are laid out on the page differs. The list on the left is today's three
tabs in all three (that choice is section 15).</p>
{"".join(S14)}
<h2>15 · The quest list</h2>
<p class="lead">How quests are sorted in the column. The page on the right is 14A in all three.</p>
{"".join(S15)}
<h2>16 · The glossary of people and places</h2>
<p class="lead">Who and what the hero has met, by camp, with trainer / trader / dead as words. Every option needs new data:
a "met" fact per person and place, and a short note in the hero's voice for each (written like the quest entries).
Places would list the same way (Tithe barn, Warehouse, Cookhouse, Gang house, Wretches' Shelves, the ruins…).</p>
{"".join(S16)}
<h2>17 · The tab's word</h2>
<p class="lead">J opens it whichever word is picked.</p>
{S17}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
