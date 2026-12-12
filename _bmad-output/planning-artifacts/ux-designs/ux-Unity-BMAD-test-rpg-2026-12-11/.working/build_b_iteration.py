"""B iteration 1: three takes on Slate & Bone (no weight, no quality). Reuses build_directions.py."""
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).parent))
import build_directions as d

OUT = pathlib.Path(sys.argv[1])
d.ITEMS = [t[:8] + ("",) for t in d.ITEMS]
_detail = d.detail
d.detail = lambda: (_detail().replace(" · quality II", "").replace('<b class="ql">II</b>', "")
                    .replace('<div class="pr"><span>Weight</span><span>4.5</span></div>', ""))

COMMON = '''
.V .wt{display:none}.V .row{grid-template-columns:48px 1fr 150px 150px 70px}
'''
VARS = [
    ("B1", "B1 — Night slate", "As picked: cold blue-black slate, bone lines, condensed capitals, sans body. The selected row inverts to bone.",
     {}, ""),
    ("B2", "B2 — Warm slate", "Same structure, pulled toward the game's earth palette: umber-black panel, parchment lines, and serif small-caps headings in place of the condensed capitals. Body stays sans.",
     {"#171B24": "#1D1814", "#232936": "#2B2118", "#0E1118": "#120F0C", "#E4DCC8": "#D8CCB0", "#A7A9AC": "#B8A988", "#3a3f4a": "#4A3828", "#0b0d12": "#0d0b09"},
     '''.B2 .disp,.B2 .tab,.B2 .ttl,.B2 .dn,.B2 .ph{font-family:"Palatino Linotype","Book Antiqua",Georgia,serif;font-stretch:normal;text-transform:none;font-variant:small-caps;letter-spacing:2px}
.B2 .tab{font-size:21px}.B2 .focus b,.B2 .subs b{font-family:"Palatino Linotype",Georgia,serif;font-stretch:normal;text-transform:none;font-variant:small-caps}'''),
    ("B3", "B3 — Iron", "Neutral charcoal and stone grey, no blue. The selected row keeps its dark ground and takes a torch outline (quieter than the inverted row). Body text is a serif, to compare against the sans.",
     {"#171B24": "#1B1B1A", "#232936": "#2A2A28", "#0E1118": "#10100F", "#E4DCC8": "#D2CDC2", "#A7A9AC": "#A29E95", "#3a3f4a": "#A29E95", "#0b0d12": "#0c0c0b", "#E0A35A": "#D08B4A"},
     '''.B3{font-family:Georgia,Cambria,serif}
.B3 .row.sel{background:#D08B4A22;color:#D2CDC2;box-shadow:inset 4px 0 0 #D08B4A,inset 0 0 0 1PX #D08B4A}.B3 .row.sel .ic{border-color:#D2CDC270}
.B3 .tab.on,.B3 .btn.pri{background:#D2CDC2}'''),
]
css, body, nav = d.BASE + COMMON, "", ""
for v, title, why, hexes, extra in VARS:
    c = d.B_CSS.replace(".B ", f".{v} ").replace(".B{", f".{v}{{")
    for a, b in hexes.items():
        c = c.replace(a, b)
    css += c + extra
    h = d.body_B().replace("stage B", f"stage {v} V")
    h = h.replace('<span>Weight <b>38.4</b> / 60</span>', '<span>17 kinds</span>')
    parts = h.split('<div class="cap0">')
    inv, hud = parts[1].split("</div>", 1)[1], parts[2].split("</div>", 1)[1]
    nav += f'<a href="#{v}">{title}</a>'
    body += (f'<div class="doc" id="{v}"><h1>{title}</h1><p>{why}</p></div>'
             f'<div class="cap0">{title} · inventory</div>{inv}<div class="cap0">{title} · HUD</div>{hud}')
html = f'''<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Slate & Bone — iteration 1</title>
<style>{d.px(css)}</style></head><body>
<div class="doc"><div class="nav">{nav}</div><h1>Slate &amp; Bone — iteration 1</h1>
<p>Three takes on the direction you picked. All three drop the weight column and the quality numerals. Structure is the same in each; what changes is the hue of the slate, the heading face, the body face and how a selected row is marked.</p></div>
{d.px(body)}</body></html>'''
(OUT / "b-iteration-1.html").write_text(html, encoding="utf-8")
print("ok", len(html))
