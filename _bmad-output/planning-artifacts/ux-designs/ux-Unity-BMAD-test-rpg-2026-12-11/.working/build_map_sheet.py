"""Slate & Bone comparison sheet 8: the Map tab (an owned item, no markers).
Usage: python build_map_sheet.py <out.html>
The valley drawing is a stand-in made from docs/World/Areas/area-001/spatial.json (landmarks, targets)."""
import sys, pathlib, random

OUT = pathlib.Path(sys.argv[1])
ART = "../../../../../Assets/_Game/Art/UI"
DOCS = "../../../../../docs/World/Areas/area-001"
TABS = ["Inventory", "Journal", "Glossary", "Stats", "Skills", "Factions", "Map"]

X0, X1, Z0, Z1 = -430, 430, -330, 330


def P(x, z, w, h):
    return (x - X0) / (X1 - X0) * w, (Z1 - z) / (Z1 - Z0) * h


def path(pts, w, h, close=False):
    s = " ".join(f"{'M' if i == 0 else 'L'}{P(x, z, w, h)[0]:.1f},{P(x, z, w, h)[1]:.1f}" for i, (x, z) in enumerate(pts))
    return s + (" Z" if close else "")


def smooth(pts, w, h, close=False):
    q = [P(x, z, w, h) for x, z in pts]
    if close:
        q = q + q[:2]
    d = f"M{(q[0][0] + q[1][0]) / 2:.1f},{(q[0][1] + q[1][1]) / 2:.1f}"
    for i in range(1, len(q) - 1):
        mx, my = (q[i][0] + q[i + 1][0]) / 2, (q[i][1] + q[i + 1][1]) / 2
        d += f" Q{q[i][0]:.1f},{q[i][1]:.1f} {mx:.1f},{my:.1f}"
    return d + (" Z" if close else "")


RIM = [(-330, 290), (-100, 305), (200, 295), (385, 255), (402, 110), (398, 20), (392, -200), (360, -300), (60, -312),
       (-250, -300), (-335, -220), (-340, 40), (-430, 55), (-430, 135), (-345, 150), (-350, 250)]
RIVER = [(-430, 128), (-260, 120), (-130, 102), (-40, 80), (20, 74), (90, 80), (180, 84), (300, 78), (408, 74)]
LAKE = [(70, 58), (140, 60), (165, 28), (140, 0), (90, 3), (62, 26)]
CAMP = [(-50, 70), (62, 70), (78, 10), (42, -58), (-30, -60), (-58, 2)]
FIELDS = [(-40, -68), (45, -68), (50, -130), (-35, -135)]
QUARRY = [(180, -52), (298, -58), (322, -168), (224, -186), (178, -122)]
ROADS = [[(-38, 36), (-150, 52), (-280, 78), (-400, 90)], [(-150, 52), (-200, 20), (-224, -8)],
         [(40, -40), (120, -70), (180, -90), (226, -96)], [(1, -60), (1, -84)],
         [(50, 70), (70, 96), (110, 130), (127, 148), (80, 200), (32, 222)]]
LABELS = [("Fort", 0.8, -31, 0), ("Alderath Camp", -62, 40, 2), ("Tithe barn", 1, -84, 0),
          ("Quarry", 240, -110, 0), ("Ruins", 127, 148, 0), ("Hunting camp", 32, 222, 0), ("Wood camp", -224, -8, 0),
          ("West pass", -390, 105, 0), ("East falls", 395, 74, 2), ("Old watchtower", -334, 218, 0), ("Lake", 100, 30, 0)]
SPOTS = [(0.8, -31), (127, 148), (-334, 218), (395, 74)]


def valley_svg(w, h, style, hero=False):
    if style == "parch":
        ink, paper, water, wfill, wood = "#3b2f22", "#d8c7a0", "#3b4f63", "#9fb0b4", "#5d5232"
        bg = f'<rect width="{w}" height="{h}" fill="{paper}"/><rect width="{w}" height="{h}" fill="url(#grain)" opacity=".35"/>'
        font = 'font-family="Georgia,serif" font-style="italic"'
    else:
        ink, paper, water, wfill, wood = "#E4DCC8", "#151922", "#A9B7C4", "#2a3646", "#9aa08a"
        bg = f'<rect width="{w}" height="{h}" fill="{paper}"/>'
        font = 'font-family="Bahnschrift,Arial Narrow,sans-serif" letter-spacing="2"'
    s = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" xmlns="http://www.w3.org/2000/svg">',
         '<defs><filter id="grain"><feTurbulence baseFrequency=".9" numOctaves="2"/><feColorMatrix values="0 0 0 0 .3 0 0 0 0 .25 0 0 0 0 .15 0 0 0 .6 0"/></filter>'
         f'<pattern id="hatch" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(35)"><line x1="0" y1="0" x2="0" y2="8" stroke="{ink}" stroke-width="1.2" opacity=".55"/></pattern></defs>',
         bg]
    if style == "parch":
        s[-1] = f'<rect width="{w}" height="{h}" fill="{paper}"/><rect width="{w}" height="{h}" filter="url(#grain)" opacity=".5"/>'
    # mountains outside the rim: hatch
    s.append(f'<path d="M0,0 H{w} V{h} H0 Z {smooth(RIM, w, h, True)}" fill="url(#hatch)" fill-rule="evenodd"/>')
    s.append(f'<path d="{smooth(RIM, w, h, True)}" fill="none" stroke="{ink}" stroke-width="2.2"/>')
    # ridge ticks along the rim
    rnd = random.Random(3)
    # woods
    for _ in range(1100):
        x, z = rnd.uniform(-330, 390), rnd.uniform(-300, 290)
        inside = not (-70 < x < 90 and -140 < z < 80) and not (170 < x < 330 and -190 < z < -45) and not (60 < x < 170 and 10 < z < 75)
        if inside and abs(z - (128 - (x + 430) * 0.065)) > 22:
            px, py = P(x, z, w, h)
            r = 4.2 * w / 1500
            s.append(f'<circle cx="{px:.1f}" cy="{py:.1f}" r="{r:.1f}" fill="none" stroke="{wood}" stroke-width="1.3" opacity=".75"/>')
    # water
    s.append(f'<path d="{smooth(LAKE, w, h, True)}" fill="{wfill}" stroke="{water}" stroke-width="1.8"/>')
    s.append(f'<path d="{smooth(RIVER, w, h)}" fill="none" stroke="{wfill}" stroke-width="{24 * w / 1500:.1f}" stroke-linecap="round"/>')
    s.append(f'<path d="{smooth(RIVER, w, h)}" fill="none" stroke="{water}" stroke-width="1.4" stroke-dasharray="14 6"/>')
    # roads, camp, fields, quarry
    for r in ROADS:
        s.append(f'<path d="{smooth(r, w, h) if len(r) > 2 else path(r, w, h)}" fill="none" stroke="{ink}" stroke-width="1.6" stroke-dasharray="7 5"/>')
    s.append(f'<path d="{path(CAMP, w, h, True)}" fill="none" stroke="{ink}" stroke-width="2.4"/>')
    s.append(f'<path d="{path(FIELDS, w, h, True)}" fill="url(#hatch)" stroke="{ink}" stroke-width="1.2" opacity=".7"/>')
    s.append(f'<path d="{path(QUARRY, w, h, True)}" fill="none" stroke="{ink}" stroke-width="2" stroke-dasharray="2 4"/>')
    for x, z in SPOTS:
        px, py = P(x, z, w, h)
        s.append(f'<rect x="{px - 5:.1f}" y="{py - 5:.1f}" width="10" height="10" fill="{ink}" transform="rotate(45 {px:.1f} {py:.1f})"/>')
    fs = max(20, 26 * w / 1500)
    for t, x, z, a in LABELS:
        px, py = P(x, z, w, h)
        anchor = ["start", "start", "end"][a]
        dx = 12 if anchor == "start" else -12
        if t == "Gang house":
            py -= fs * 1.1
        s.append(f'<text x="{px + dx:.1f}" y="{py + fs * 0.35:.1f}" {font} font-size="{fs:.1f}" fill="{ink}" text-anchor="{anchor}">{t if style == "parch" else t.upper()}</text>')
    tx, ty = P(-300, -260, w, h)
    s.append(f'<text x="{tx:.1f}" y="{ty:.1f}" {font} font-size="{fs * 1.5:.1f}" fill="{ink}" opacity=".85">{"The Valley of Alderath" if style == "parch" else "VALLEY OF ALDERATH"}</text>')
    if hero:
        px, py = P(1.5, 25, w, h)
        s.append(f'<g transform="translate({px:.1f},{py:.1f}) rotate(40)"><path d="M0,-16 L10,12 L0,6 L-10,12 Z" fill="#E0A35A" stroke="#171B24" stroke-width="2"/></g>')
    s.append("</svg>")
    return "".join(s)


def painted(w, h):
    return (f'<div style="width:{w}px;height:{h}px;background:url({DOCS}/terrain-map.png) center/cover;filter:sepia(.35) '
            f'saturate(.7) brightness(.9)"></div>')


def tabs(active="Map", gap=26, size=24, dim_map=False):
    return f'<div class="tabs" style="gap:{gap}px;font-size:{size}px">' + "".join(
        f'<span class="{"on" if n == active else ""}{" off" if (n == "Map" and dim_map) else ""}">{n}</span>' for n in TABS) + "</div>"


def stage(body):
    return f'<div class="crop"><div class="zoom"><div class="stage"><div class="world"></div>{body}</div></div></div>'


HINT = '<div class="hint"><kbd>Wheel</kbd>zoom <kbd>Drag</kbd>move <kbd>Home</kbd>whole map <kbd>M</kbd>close</div>'


def frame_a(art, hero=False):
    w, h = 880, 690
    m = art(w, h) if art is painted else valley_svg(w, h, art, hero)
    rows = ('<div class="gh">Maps I carry</div><div class="kv sel"><span>Map of the Valley</span></div>')
    col = f'<div class="col">{tabs()}<div class="lst">{rows}</div>{HINT}</div>'
    return stage(col + f'<div class="mapf" style="left:968px;top:120px;width:{w + 24}px;height:{h + 24}px">{m}</div>')


def frame_b(art, hero=False):
    w, h = 1740, 900
    m = art(w, h) if art is painted else valley_svg(w, h, art, hero)
    top = f'<div class="topbar">{tabs()}{HINT}</div>'
    return stage(top + f'<div class="mapf" style="left:78px;top:130px;width:{w + 24}px;height:{h + 24}px">{m}</div>')


def opt(label, title, text, st, cap=""):
    c = f"<figcaption>{cap}</figcaption>" if cap else ""
    return f'<div class="opt"><div class="ol"><b>{label}</b> <strong>{title}</strong><span>{text}</span></div><figure>{st}{c}</figure></div>'


S23 = [
    opt("23A", "Parchment", "The map is the item you carry: ink on paper, hand-lettered names, hatched mountains, trees as "
        "little rings. The only warm surface in the UI, on purpose: it is a thing from the world, not a menu.",
        stage(f'<div class="mapf solo">{valley_svg(1500, 900, "parch")}</div>')),
    opt("23B", "Bone ink on slate", "The same drawing in the UI's own colours: bone lines and condensed capitals on the "
        "night slate. Reads as part of the menu, like the paper doll.", stage(f'<div class="mapf solo">{valley_svg(1500, 900, "bone")}</div>')),
    opt("23C", "Painted", "A painted top-down view of the real terrain. Shown here with the raw terrain capture as a "
        "stand-in; the real one would be a top-down capture repainted with Meshy image-to-image (9 credits a try, "
        "only with your OK) and redone whenever the terrain changes.",
        stage(f'<div class="mapf solo">{painted(1500, 900)}</div>')),
]
S24 = [
    opt("24A", "Map beside the column", "The accepted frame: the column holds the tab strip, the maps you carry (one "
        "row per map; maps you don't have are not listed) and the key hints; the map sits framed on the right, over the "
        "world. Room for later area maps without changing the screen.", frame_a("parch")),
    opt("24B", "Map under the strip", "The column shrinks to the tab strip across the top; the map takes the rest of "
        "the screen. Biggest map; one map at a time (several maps would be words in the strip's row).", frame_b("parch")),
]
S25 = [
    opt("25A", "Nothing", "The map shows the land and its names only. You find yourself by what you see around you "
        "(the fort, the river, the ruins on the ridge). Gothic 1 and 2.", frame_a("parch")),
    opt("25B", "The hero's arrow", "A small torch arrow where you stand, pointing where you face. No other mark, ever "
        "(no quest, no people).", frame_a("parch", hero=True)),
]

CSS = '''
*{box-sizing:border-box}body{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}
h2{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}
p.lead{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}
figure{margin:0}figcaption{color:#9a9da3;font-size:14px;margin-top:6px}
.opt{margin-bottom:40px}.ol{margin-bottom:10px;max-width:1150px}
.ol b{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}
.ol strong{color:#E4DCC8;font-size:18px;margin-right:10px}.ol span{color:#b9bcc2}
.crop{width:1152px;height:648px;overflow:hidden;border:1px solid #3a3d44}.zoom{zoom:.6}
.stage{position:relative;width:1920px;height:1080px;overflow:hidden;font:18px/1.2 "Segoe UI",system-ui,sans-serif;color:#E4DCC8}
.world{position:absolute;inset:0;background:radial-gradient(900px 600px at 60% 45%,#39424a 0,#1d2228 60%,#0d0f13 100%)}
.col{position:absolute;left:72px;top:0;width:846px;height:1080px;background:#171B24eb;border:solid #E4DCC8;border-width:0 2px}
.tabs,.gh,.qw,kbd{font-family:Bahnschrift,"Arial Narrow",sans-serif;font-stretch:condensed;text-transform:uppercase;letter-spacing:1.5px}
.tabs{position:absolute;left:54px;right:36px;top:52px;height:46px;border-bottom:1px solid #E4DCC860;display:flex;color:#A7A9AC}
.tabs span{height:46px;display:flex;align-items:center}.tabs span.on{color:#E4DCC8;box-shadow:0 4px 0 -1px #E4DCC8}.tabs span.off{color:#5c6068}
.lst{position:absolute;left:54px;right:36px;top:122px}
.gh{color:#A7A9AC;font-size:18px;height:34px;padding:4px 0 0 14px;border-bottom:1px solid #E4DCC830}
.kv{height:46px;display:flex;align-items:center;padding:0 12px 0 22px;font-size:20px}.kv.sel{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}
.kv.dim>span:first-child{color:#A7A9AC}.qw{margin-left:auto;font-size:16px;color:#A7A9AC}
.hint{position:absolute;left:62px;right:44px;top:980px;border-top:1px solid #E4DCC860;padding-top:12px;color:#A7A9AC;display:flex;gap:6px;align-items:center;font-size:18px}
kbd{font-size:15px;border:1.5px solid #E4DCC8aa;padding:1px 8px;margin:0 6px 0 14px;color:#E4DCC8;background:#0E1118}.hint kbd:first-child{margin-left:0}
.mapf{position:absolute;padding:10px;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850}
.mapf.solo{left:198px;top:70px}
.topbar{position:absolute;left:0;right:0;top:0;height:112px;background:#171B24eb;border-bottom:2px solid #E4DCC8}
.topbar .tabs{left:90px;right:auto;width:900px;top:40px;border:0}.topbar .hint{left:auto;right:60px;top:52px;border:0;padding:0;width:auto}
.strip{position:relative;width:1152px;height:120px;background:#171B24;border:1px solid #3a3d44;overflow:hidden}
.strip .tabs{zoom:.8;left:60px;right:auto;width:846px;top:30px}
'''

strips = "".join(
    f'<div class="opt"><div class="ol"><span>{t}</span></div><div class="strip">{s}</div></div>' for t, s in [
        ("Seven words at 24 px, gap 26 (fits the 846 column: today's strip is 26 px, gap 38, five words).", tabs()),
        ("No map carried: the word is greyed; M says “I have no map.” as a toast.", tabs("Inventory", dim_map=True))])

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · the Map tab</title><style>{CSS}</style>
<h2>The Map tab</h2>
<p class="lead">The map is an item you own (bought, found or given), never a minimap and never a marker. M opens it directly, it
zooms with the wheel and moves by dragging, and it is a tab of the menu (entry 3). The valley drawing below is a stand-in
made from the Area 1 spatial plan (landmarks, river, lake, camp, roads), with names written on it like a drawn map; it is
not final art. With the Journal and Glossary words, the strip now holds seven words:</p>
{strips}
<h2>23 · What the map looks like</h2>{"".join(S23)}
<h2>24 · How the tab frames it</h2><p class="lead">Drawn with 23A in both; the art choice is section 23.</p>{"".join(S24)}
<h2>25 · Where am I?</h2>{"".join(S25)}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
