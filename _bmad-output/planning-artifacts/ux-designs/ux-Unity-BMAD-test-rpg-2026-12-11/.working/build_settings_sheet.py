"""Slate & Bone comparison sheet 11: settings and accessibility (UI scale, contrast, subtitles, the Options screen).
Usage: python build_settings_sheet.py <out.html>"""
import sys, pathlib, urllib.parse

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"


def ic(f):
    return f"{ART}/Items/{urllib.parse.quote(f)}"


INV = [("Item_LeatherArmor_Icon.png", "Company Guard Armor", "Armor · Body Armor", 25),
       ("Weapon_Axe_Icon.png", "Woodcutter's Axe", "Weapon · One-handed", 18),
       ("sword.png", "Short Iron Sword", "Weapon · One-handed", 40),
       ("health potion.png", "Health Potion ×4", "Potion", 30),
       ("Item_ForagersStew_Icon.png", "Forager's Stew ×3", "Meal", 8),
       ("Item_BoneDice_Icon.png", "Bone Dice", "Trinket", 6),
       ("Item_Onion_Icon.png", "Onion ×3", "Ingredient", 1),
       ("Item_Trout_Icon.png", "Trout ×2", "Ingredient", 2),
       ("Item_Bread_Icon.png", "Bread ×6", "Food", 3)]


def stage(body, cls=""):
    return f'<div class="crop"><div class="zoom"><div class="stage {cls}"><div class="world"></div>{body}</div></div></div>'


def inv_rows(n=9, sel=2):
    return "".join(
        f'<div class="row{" sel" if i == sel else ""}"><span class="well"><img src="{ic(a)}"></span><span class="nm">{b}</span>'
        f'<span class="ty">{c}</span><span class="vl">{d}</span></div>' for i, (a, b, c, d) in enumerate(INV[:n]))


def inv_col(scale_ui=1.0, scale_text=1.0, w=846):
    style = f"--t:{scale_text};"
    inner = (f'<div class="tabs"><span class="on">Inventory</span><span>Journal</span><span>Glossary</span><span>Stats</span>'
             f'<span>Skills</span><span>Factions</span><span>Map</span></div>'
             f'<div class="hd"><span class="nm">Name</span><span class="ty">Type</span><span class="vl">Value</span></div>'
             f'<div class="list">{inv_rows()}</div>')
    tf = f"transform:scale({scale_ui});transform-origin:0 0;" if scale_ui != 1 else ""
    return f'<div class="col" style="{style}{tf}width:{w}px">{inner}</div>'


def card(x, y, w=440, scale=1.0, t=1.0):
    tf = f"transform:scale({scale});transform-origin:0 0;" if scale != 1 else ""
    return (f'<div class="card" style="left:{x}px;top:{y}px;width:{w}px;--t:{t};{tf}"><div class="cn">Short Iron Sword</div>'
            f'<div class="cc">Weapon · One-handed</div><div class="st"><span>Slash damage</span><b>22</b></div>'
            f'<div class="ds">A short iron sword you hammered out yourself.</div></div>')


# ── 35 · UI scale ───────────────────────────────────────────────────────────────────────────────────
def s35(mode, s):
    if mode == "ui":
        return stage(inv_col(scale_ui=s) + (card(968 * s, 246 * s, scale=s) if s < 1.6 else ""))
    if mode == "text":
        w = min(846 * (1 + (s - 1) * 0.6), 1100)
        return stage(inv_col(scale_text=s, w=int(w)) + card(int(w) + 120, 246, int(440 * (1 + (s - 1) * 0.5)), t=s))
    return ""


# ── 36 · colours ────────────────────────────────────────────────────────────────────────────────────
TABLE = [("Bone #E4DCC8", "#E4DCC8", 12.61, 9.26, 10.07), ("Grey #A7A9AC (text-second)", "#A7A9AC", 7.31, 5.37, 5.84),
         ("Torch #E0A35A", "#E0A35A", 7.84, 5.76, 6.26), ("Moss #8FA06A", "#8FA06A", 6.08, 4.46, 4.85),
         ("Danger #C96A5E", "#C96A5E", 4.68, 3.44, 3.74), ("Disabled #5F636B", "#5F636B", 2.86, 2.10, 2.28)]


def ctable():
    rows = ""
    for n, c, a, b, d in TABLE:
        cell = lambda v: f'<td class="{"ok" if v >= 4.5 else "ko"}">{v:.2f}{"" if v >= 4.5 else " ✗"}</td>'
        rows += f'<tr><td><span class="sw" style="background:{c}"></span>{n}</td>{cell(a)}{cell(b)}{cell(d)}</tr>'
    return (f'<table class="ctab"><tr><th>Text token</th><th>on slate #171B24</th><th>on a picked row #2C3342</th>'
            f'<th>on the column over white sky (92 %)</th></tr>{rows}</table>')


def sample(danger, moss):
    return (f'<div class="smp"><div class="srow sel"><span>Expert Lockpicking</span><em style="color:{danger}">Out of reach</em></div>'
            f'<div class="srow sel"><span>Slash damage</span><em style="color:{moss}">22 +4</em></div>'
            f'<div class="srow"><span>Dexterity 30</span><em style="color:{danger}">you have 18</em></div>'
            f'<div class="srow"><span>Heals</span><em style="color:{moss}">+50</em></div></div>')


# ── 37 · subtitles ──────────────────────────────────────────────────────────────────────────────────
def sub(size, back, names=True):
    nm = f'<div class="sn" style="font-size:{size * 0.8:.0f}px">Dock guard</div>' if names else ""
    return (f'<div class="subt" style="background:rgba(14,17,24,{back})">{nm}<div class="sl" style="font-size:{size}px">'
            f'Keep moving. The Warden doesn\'t pay me to watch you stand about.</div></div>')


def sub_stage(size, back):
    return stage(f'<div class="sky"></div>{sub(size, back)}', "bright")


# ── 38 · the Options screen ─────────────────────────────────────────────────────────────────────────
CATS = ["Game", "Display", "Audio", "Controls", "Interface", "Accessibility"]
ROWS = [("UI scale", "slider", "150 %", 0.5), ("Text size", "slider", "100 %", 0.0), ("Subtitles", "choice", "On", None),
        ("Subtitle size", "choice", "Medium", None), ("Subtitle background", "slider", "85 %", 0.85),
        ("Speaker names", "choice", "On", None), ("Show barks", "choice", "On", None),
        ("Stronger backgrounds", "choice", "Off", None), ("Camera shake", "slider", "100 %", 1.0)]


def ctrl(kind, val, f):
    if kind == "slider":
        return f'<span class="sld"><i style="width:{f * 100:.0f}%"></i></span><b class="v">{val}</b>'
    return f'<span class="cho"><em>‹</em><b>{val}</b><em>›</em></span>'


def opts_col(sel=3, help_line=False):
    sub_ = '<div class="sub">' + "".join(f'<span class="{"on" if c == "Accessibility" else ""}">{c}</span>' for c in CATS) + "</div>"
    rows = ""
    for i, (n, k, v, f) in enumerate(ROWS):
        rows += f'<div class="orow{" sel" if i == sel else ""}"><span class="on">{n}</span>{ctrl(k, v, f)}</div>'
        if help_line and i == sel:
            rows += '<div class="help">Size of the bark and dialogue subtitles. Medium is 25 px at 1080p.</div>'
    foot = '<div class="ofoot"><kbd>Esc</kbd>Back · changes apply at once · <u>Restore defaults</u></div>'
    return (f'<div class="col"><div class="ct"><span>Options</span></div>{sub_}<div class="olist">{rows}</div>{foot}</div>')


def o38a():
    c = (f'<div class="card" style="left:968px;top:{208 + 3 * 54}px;width:560px"><div class="cn">Subtitle size</div>'
         f'<div class="cc">Small 20 · Medium 25 · Large 32 · Huge 40</div><div class="ds n">Size of the bark and dialogue '
         f'subtitles at 1080p.</div><div class="pv">{sub(25, .85)}</div></div>')
    return stage(opts_col() + c)


def o38b():
    return stage(opts_col(help_line=True))


def o38c():
    pv = (f'<div class="pane"><div class="pl">Preview</div><div class="pvw"><div class="sky"></div>{sub(25, .85)}'
          f'<div class="hbar"></div></div></div>')
    return stage(opts_col() + pv)


def opt(label, title, text, figs):
    fs = "".join(f'<figure>{s}<figcaption>{c}</figcaption></figure>' for s, c in figs)
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div><div class="pair">{fs}</div></div>'


S35 = [opt("35A", "One UI scale", "Everything grows together (a CanvasScaler scale factor). At 1080p, 200 % needs more "
           "room than the screen has: the column alone would be 1,692 px wide, so every screen needs a second, stacked "
           "layout above about 140 %. At 4K, 200 % is the 1080p layout.",
           [(s35("ui", 1.5), "150 % at 1080p"), (s35("ui", 2.0), "200 % at 1080p: the column overflows, the card is gone")]),
       opt("35B", "Text size, layout kept", "Only text grows (100–200 %). Rows grow taller, so lists show fewer rows; "
           "columns and cards widen up to a cap; panels keep their places. Icons, wells and frames stay their size. Plus a "
           "separate HUD scale (75–150 %). At 4K the whole UI follows the resolution so 1080p sizes hold.",
           [(s35("text", 1.5), "Text 150 % at 1080p"), (s35("text", 2.0), "Text 200 % at 1080p")])]


SUB_FIGS = [(sub_stage(20, .85), "Small 20"), (sub_stage(25, .85), "Medium 25 (today)"), (sub_stage(32, .85), "Large 32"),
            (sub_stage(40, .85), "Huge 40"), (sub_stage(25, .0), "Medium, no background"), (sub_stage(25, 1.0), "Medium, solid background")]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
figure{margin:0}figcaption{color:#9a9da3;font-size:14px;margin-top:6px}
.opt{margin-bottom:40px}.ol{margin-bottom:10px;max-width:1150px}
.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.pair{display:grid;grid-template-columns:1fr 1fr;gap:18px}.pair .crop{width:100%;height:auto;aspect-ratio:16/9}.pair .zoom{zoom:.464}
.one .crop{width:1152px;height:648px}.one .zoom{zoom:.6}
.grid3{display:grid;grid-template-columns:repeat(3,1fr);gap:14px}.grid3 .crop{width:100%;height:auto;aspect-ratio:16/9}.grid3 .zoom{zoom:.305}
.crop{overflow:hidden;border:1px solid #3a3d44}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 60% 45%,#39424a 0,#1d2228 60%,#0d0f13 100%)}
.bright .world{background:linear-gradient(180deg,#cfd8de 0,#aebcc4 45%,#6d7a66 46%,#4d5a45 100%)}
.col{position:absolute;left:72px;top:0;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px;--t:1}
.tabs,.hd,.cn,.ct,.sub,.pl,.sn{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.tabs{position:absolute;left:54px;right:36px;top:52px;border-bottom:1px solid #E4DCC860;display:flex;gap:calc(26px*var(--t));font-size:calc(24px*var(--t));color:#A7A9AC;height:calc(46px*var(--t));overflow:hidden}
.tabs span{display:flex;align-items:center;white-space:nowrap}.tabs span.on{color:#E4DCC8;box-shadow:0 4px 0 -1px #E4DCC8}
.hd{position:absolute;left:54px;right:36px;top:calc(122px*var(--t));height:calc(30px*var(--t));border-bottom:1px solid #E4DCC860;color:#A7A9AC;font-size:calc(18px*var(--t))}
.hd span{position:absolute;top:4px}.hd .nm{left:66px}.hd .ty{right:calc(76px*var(--t))}.hd .vl{right:8px}
.list{position:absolute;left:54px;right:36px;top:calc(154px*var(--t))}
.row{height:calc(46px*var(--t));position:relative;display:flex;align-items:center;font-size:calc(18px*var(--t))}
.row.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.well{width:42px;height:42px;margin-left:16px;border:1.5px solid #E4DCC88c;background:#0E1118;flex:none;display:flex}.well img{width:100%;height:100%;object-fit:contain;padding:2px}
.nm{position:absolute;left:66px;white-space:nowrap}.ty{position:absolute;right:calc(76px*var(--t));color:#A7A9AC;white-space:nowrap}.vl{position:absolute;right:8px}
.card{position:absolute;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:18px 20px;--t:1}
.card .cn{font-size:calc(28px*var(--t))}.cc{color:#A7A9AC;margin:4px 0 10px;font-size:calc(18px*var(--t))}
.card .st{display:flex;justify-content:space-between;color:#A7A9AC;font-size:calc(18px*var(--t));line-height:1.6}.st b{color:#E4DCC8}
.ds{font-style:italic;color:#A7A9AC;font-size:calc(18px*var(--t));line-height:1.3;padding-top:6px}.ds.n{font-style:normal}
table.ctab{border-collapse:collapse;margin:8px 0 18px;font-size:16px}table.ctab td,table.ctab th{border:1px solid #3a3d44;padding:6px 14px;text-align:left}
table.ctab th{color:#b9bcc2;font-weight:600}td.ok{color:#9fc28f}td.ko{color:#e88a7c;font-weight:700}
.sw{display:inline-block;width:14px;height:14px;margin-right:10px;vertical-align:-2px;border:1px solid #555}
.smp{background:#171B24;border:1px solid #3a3d44;padding:10px;width:540px}.srow{display:flex;justify-content:space-between;padding:8px 14px;font-size:18px}
.srow.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}.srow em{font-style:normal;font-weight:600}
.cols2{display:flex;gap:30px;flex-wrap:wrap}.cols2 h4{margin:0 0 6px;color:#E4DCC8;font:600 18px Bahnschrift,sans-serif}
.sky{position:absolute;inset:0}
.subt{position:absolute;left:50%;bottom:130px;transform:translateX(-50%);max-width:1000px;padding:10px 22px;text-align:center}
.sn{color:#E0A35A;margin-bottom:4px}.sl{color:#E4DCC8;line-height:1.3}
.ct{position:absolute;left:54px;right:36px;top:52px;height:46px;border-bottom:1px solid #E4DCC860;display:flex;font-size:26px}.ct span{box-shadow:0 4px 0 -1px #E4DCC8;display:flex;align-items:center}
.sub{position:absolute;left:54px;right:36px;top:118px;height:36px;border-bottom:1px solid #E4DCC840;display:flex;gap:24px;font-size:19px;color:#A7A9AC}.sub span.on{color:#E4DCC8;box-shadow:0 3px 0 -1px #E4DCC8}
.olist{position:absolute;left:54px;right:36px;top:172px}
.orow{height:54px;display:flex;align-items:center;padding:0 14px 0 22px;font-size:20px}.orow.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.orow .on{flex:1}.sld{width:220px;height:12px;background:#0E1118;border:2px solid #E4DCC8a0;position:relative}.sld i{position:absolute;inset:0 auto 0 0;background:#E4DCC8}
.v{width:70px;text-align:right;font-weight:600}.cho{display:flex;align-items:center;width:290px;justify-content:space-between}.cho em{font-style:normal;color:#A7A9AC;font-size:24px;padding:0 10px}.cho b{font-weight:600}
.help{padding:4px 22px 10px 28px;color:#A7A9AC;font-size:18px;background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.ofoot{position:absolute;left:62px;right:44px;top:1000px;border-top:1px solid #E4DCC860;padding-top:10px;color:#A7A9AC}
kbd{font:600 14px "Segoe UI";border:1.5px solid #E4DCC8aa;padding:0 6px;color:#E4DCC8;background:#0E1118;margin-right:8px}
.pv{position:relative;height:200px;margin-top:12px;background:linear-gradient(180deg,#cfd8de,#6d7a66);overflow:hidden}.pv .subt{bottom:20px;width:520px;max-width:520px}
.pane{position:absolute;left:968px;top:60px;width:880px;bottom:60px;border:2px solid #E4DCC8;background:#171B24;padding:24px}
.pl{color:#A7A9AC;margin-bottom:12px}.pvw{position:relative;height:600px;background:linear-gradient(180deg,#cfd8de 0,#aebcc4 45%,#6d7a66 46%,#4d5a45 100%);overflow:hidden}
.pvw .subt{bottom:70px;width:760px}.hbar{position:absolute;left:30px;bottom:24px;width:260px;height:12px;border:2px solid #E4DCC8;background:linear-gradient(90deg,#B4483D 70%,#0E1118 70%)}
'''

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · settings and accessibility</title><style>{CSS}</style>
<h2>35 · UI scale up to 200 %</h2>
<p class="lead">The floor (decision 1) says UI scale to 200 %. Today <code>UICanvas</code> has no CanvasScaler: every size is a
fixed pixel at 1920×1080, so nothing scales, not even with the resolution. Two ways to meet the floor, each shown on the
Inventory tab at 1080p.</p>{"".join(S35)}
<h2>36 · Contrast of the text colours (measured)</h2>
<p class="lead">WCAG contrast of every Slate text colour on the three backgrounds it sits on. The worst patch of the
column is where it lies over a bright sky (92 % slate). <b>The grey text token passes everywhere (5.37 at worst).</b>
Danger fails on a picked row and over bright sky; moss is just short on a picked row; disabled text fails everywhere
(disabled controls are exempt in WCAG, but every disabled thing here already carries a word: OUT OF REACH, MISSING 1).</p>
{ctable()}
<div class="cols2"><div><h4>36A · Lighten danger and moss (pass everywhere)</h4>
<p class="lead" style="max-width:540px">Danger #C96A5E → <b>#D4887E</b> (4.59 on a picked row), moss #8FA06A → <b>#91A26D</b> (4.58).
Disabled stays dim (word always present). The red becomes a little rosier.</p>{sample("#D4887E", "#91A26D")}</div>
<div><h4>36B · Keep the colours, change where they sit</h4>
<p class="lead" style="max-width:540px">Danger and moss never sit on a picked row (the row's word turns bone while picked), and a
<i>Stronger backgrounds</i> option makes columns and cards fully opaque (danger 4.68, moss 6.08). Without that option, danger over a bright sky stays at 3.74.</p>{sample("#C96A5E", "#8FA06A").replace('style="color:#C96A5E">Out of reach', 'style="color:#E4DCC8">Out of reach').replace('style="color:#8FA06A">22 +4', 'style="color:#E4DCC8">22 +4')}</div></div>
<h2>37 · Subtitles</h2>
<p class="lead">Barks are subtitles at the bottom (pick 9C): the speaker's name in torch capitals over the line on a well backing
at 85 %. The subtitle floor (decision 1, Hamilton): readable default size, speaker names, an adjustable background, short
lines. Shown over a bright sky, the worst case. Proposed controls: Subtitles On / Off, Size (Small 20 · Medium 25 · Large 32
· Huge 40), Background 0–100 %, Speaker names On / Off, Show barks On / Off. The open choice is the default size:
<b>37A Medium 25</b> (today) or <b>37B Large 32</b>.</p>
<div class="grid3">{"".join(f"<figure>{s}<figcaption>{c}</figcaption></figure>" for s, c in SUB_FIGS)}</div>
<h2>38 · The Options screen</h2>
<p class="lead">In the Esc menu's column (26A): categories as words (Game · Display · Audio · Controls · Interface ·
Accessibility), one row per setting, the control on the right (slider: well track with bone fill and the value; choice:
‹ value ›). Changes apply at once. <i>Interface</i> holds the HUD toggles (decision 2: each HUD element can be hidden).
The choice is how a setting explains itself.</p>
<div class="opt one"><div class="ol"><b>38A</b> <strong>Row + card</strong><span>The picked row opens a card beside it (as Stats, 18B): what the setting does, its steps, and a live preview where it helps.</span></div>{o38a()}</div>
<div class="opt one"><div class="ol"><b>38B</b> <strong>Help line</strong><span>One line of help under the picked row. No preview.</span></div>{o38b()}</div>
<div class="opt one"><div class="ol"><b>38C</b> <strong>Preview pane</strong><span>A fixed pane on the right shows a sample of the game (HUD, a subtitle) that follows every change.</span></div>{o38c()}</div>'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
