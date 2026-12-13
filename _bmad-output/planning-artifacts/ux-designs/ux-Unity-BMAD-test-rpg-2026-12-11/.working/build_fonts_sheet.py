"""Slate & Bone sheet 12: final fonts + the last open questions (pause, K key, armour slots).
Usage: python build_fonts_sheet.py <out.html>
Fonts load from Google Fonts (all SIL OFL); Barlow Condensed from the project's own file."""
import sys, pathlib

OUT = pathlib.Path(sys.argv[1])
FONTDIR = "../../../../../Assets/_Game/Art/UI/Fonts"

HEAD = [("39A", "Barlow Condensed SemiBold", "'BarlowC'", "Today's placeholder. Narrow, even, a little technical."),
        ("39B", "Oswald Medium", "'Oswald'", "Taller and heavier; reads well small, more poster-like."),
        ("39C", "Fira Sans Extra Condensed Medium", "'Fira Sans Extra Condensed'", "Softer curves, a humanist feel; "
         "sits closest to a book face."),
        ("39D", "Saira Condensed Medium", "'Saira Condensed'", "Squarer, more engraved.")]
BODY = [("40A", "Liberation Sans", "'Liberation Sans',Arimo", "Today's placeholder (Arial metrics). Neutral, plain."),
        ("40B", "Source Sans 3", "'Source Sans 3'", "Open, calm, very legible at 18 px; a large character set."),
        ("40C", "Fira Sans", "'Fira Sans'", "Pairs with 39C; a little warmer and wider."),
        ("40D", "Noto Sans", "'Noto Sans'", "The widest language coverage, if the game is ever translated.")]
MAP = [("41A", "IM Fell English Italic", "'IM Fell English'", "Old printed type, irregular, ink-spread."),
       ("41B", "EB Garamond Italic", "'EB Garamond'", "Clean book italic."),
       ("41C", "Cormorant Garamond Italic", "'Cormorant Garamond'", "Fine, high-contrast; elegant, less rustic.")]


def sample(hf, bf):
    return f'''<div class="smp" style="--h:{hf};--b:{bf}">
 <div class="colm"><div class="tabs"><span class="on">Inventory</span><span>Journal</span><span>Glossary</span><span>Stats</span></div>
  <div class="hdr"><span>Name</span><span>Type</span><span>Value</span></div>
  <div class="r sel"><span>Short Iron Sword</span><span>Weapon · One-handed</span><span>40</span></div>
  <div class="r"><span>Health Potion ×4</span><span>Potion</span><span>30</span></div>
  <div class="r"><span>Brann's Grain Tally</span><span>Quest Item</span><span>0</span></div>
  <div class="r"><span>Forager's Stew ×3</span><span>Meal</span><span>8</span></div></div>
 <div class="crd"><div class="cn">Short Iron Sword</div><div class="cc">Weapon · One-handed</div>
  <div class="vs">Compared with Woodcutter's Axe (equipped)</div>
  <div class="st"><span>Slash damage</span><b>22 <em>+4</em></b></div><div class="st"><span>Strength needed</span><b>10 <em>−2</em></b></div>
  <div class="ds">A short iron sword you hammered out yourself. Better balanced and keener than any shop blade.</div></div>
 <div class="band"><div class="sp">Reeve Pell</div><div class="ln">Every dawn the count comes up short, and the lock is never forced. Bring me a name.</div>
  <div class="op"><span class="kc">1</span>Who has a key to the barn?</div><div class="op"><span class="kc">2</span><span class="tag">Trade</span>Show me your wares.</div></div>
 <div class="sub2"><div class="sn">Dock guard</div><div class="sl">Keep moving. The Warden doesn't pay me to watch you stand about.</div></div>
</div>'''


def map_sample(ff):
    return (f'<div class="msmp" style="font-family:{ff}"><span style="left:40px;top:40px;font-size:40px">The Valley of Alderath</span>'
            f'<span style="left:90px;top:130px">Old watchtower</span><span style="left:420px;top:110px">Hunting camp</span>'
            f'<span style="left:300px;top:200px">Alderath Camp</span><span style="left:560px;top:190px">Ruins</span>'
            f'<span style="left:120px;top:240px">West pass</span><span style="left:460px;top:250px">Tithe barn</span>'
            f'<span style="left:620px;top:280px">Quarry</span></div>')


def block(items, kind):
    out = ""
    for code, name, ff, note in items:
        if kind == "head":
            s = sample(ff, "'Liberation Sans',Arimo")
        elif kind == "body":
            s = sample("'BarlowC'", ff)
        else:
            s = map_sample(ff)
        out += f'<div class="opt"><div class="ol"><b>{code}</b> <strong>{name}</strong><span>{note}</span></div>{s}</div>'
    return out


Q = [("42 · Does a menu pause the game?",
      "Today: the Esc menu (with Save / Load / Options) and the death screen pause; the character tabs, the world screens "
      "(container, trade, crafting, sleep) and dialogue never do. The world stays visible behind the tabs on purpose "
      "(Gothic: the inventory does not stop the world).",
      [("42A", "Keep today's rule", "Only the Esc menu and its sub-screens and the death screen pause."),
       ("42B", "Pause whenever the cursor is free", "Every tab and world screen pauses; dialogue too. Safer, less Gothic."),
       ("42C", "Today's rule + an option", "As 42A, plus <i>Pause while menus are open</i> in Accessibility (off by "
        "default): pauses the tabs and world screens for players who need it. Dialogue never pauses.")]),
     ("43 · The K key and the new screens",
      "The GDD gives K to crafting; the game uses K for Skills, and crafting only opens at a station (fire, anvil). Map "
      "(M), Journal (J) and Glossary (no key yet) are new. Free keys: M, G, L, N, B, H, T, Q, Z, X, V, Tab.",
      [("43A", "K stays Skills", "Crafting keeps no key (stations only); the GDD is corrected. M = Map, G = Glossary. "
        "Keys: I Inventory · J Journal · G Glossary · P Stats · K Skills · O Factions · M Map."),
       ("43B", "K = crafting as in the GDD", "A recipe book opens on K away from stations (new screen); Skills moves to "
        "L. Every other key as 43A.")]),
     ("44 · Armour slots against the GDD",
      "The GDD lists helmet, chest, legs, boots and gloves. The game has seven slots: Helmet, Armor (one body piece), "
      "Neck, Weapon, Offhand and two Rings. Gothic 1 and 2 had one armour that dressed the whole body.",
      [("44A", "Keep the seven slots", "One body armour (Gothic lineage, one model per outfit); the GDD is corrected."),
       ("44B", "Add gloves and boots", "Nine slots; two more paper-doll wells, new item art and models for both."),
       ("44C", "The GDD's full set", "Helmet, chest, legs, boots, gloves + neck, rings, weapons: eleven slots; outfits "
        "split into pieces (body swap pipeline for each).")])]


def questions():
    out = ""
    for title, lead, opts in Q:
        cards = "".join(f'<div class="qc"><div class="ol"><b>{c}</b> <strong>{t}</strong></div><p>{d}</p></div>' for c, t, d in opts)
        out += f'<h2>{title}</h2><p class="lead">{lead}</p><div class="qcs">{cards}</div>'
    return out


CSS = f'''
@font-face{{font-family:BarlowC;src:url("{FONTDIR}/BarlowCondensed-SemiBold.ttf")}}
*{{box-sizing:border-box}}body{{margin:0;background:#101216;color:#d8d8d8;font:16px/1.45 "Segoe UI",system-ui,sans-serif;padding:28px 36px 80px}}
h2{{font:600 26px Bahnschrift,"Arial Narrow",sans-serif;letter-spacing:1px;margin:44px 0 6px;color:#E4DCC8}}
p.lead{{max-width:1150px;color:#b9bcc2;margin:6px 0 18px}}
.opt{{margin-bottom:30px}}.ol{{margin-bottom:10px;max-width:1150px}}
.ol b{{background:#E4DCC8;color:#171B24;padding:2px 9px;font:700 17px Bahnschrift,sans-serif;margin-right:8px}}
.ol strong{{color:#E4DCC8;font-size:18px;margin-right:10px}}.ol span{{color:#b9bcc2}}
.smp{{position:relative;width:1500px;height:470px;background:radial-gradient(700px 400px at 70% 40%,#39424a,#15181d);border:1px solid #3a3d44;color:#E4DCC8;font:18px/1.25 var(--b);overflow:hidden}}
.smp .tabs,.smp .hdr,.smp .cn,.smp .sp,.smp .sn,.smp .tag,.smp .kc{{font-family:var(--h);text-transform:uppercase;letter-spacing:1.5px}}
.colm{{position:absolute;left:0;top:0;width:560px;height:470px;background:#171B24eb;border-right:2px solid #E4DCC8;padding:26px 30px}}
.tabs{{display:flex;gap:26px;font-size:24px;color:#A7A9AC;border-bottom:1px solid #E4DCC860;padding-bottom:8px}}.tabs .on{{color:#E4DCC8;box-shadow:0 12px 0 -9px #E4DCC8}}
.hdr{{display:flex;color:#A7A9AC;font-size:18px;margin:18px 0 4px;border-bottom:1px solid #E4DCC860;padding:0 10px 4px}}
.hdr span:nth-child(1),.r span:nth-child(1){{flex:1}}.hdr span:nth-child(2),.r span:nth-child(2){{width:190px;color:#A7A9AC}}.hdr span:nth-child(3),.r span:nth-child(3){{width:50px;text-align:right}}
.r{{display:flex;height:44px;align-items:center;padding:0 10px}}.r.sel{{background:#2C3342;box-shadow:inset 6px 0 0 #E4DCC8}}
.crd{{position:absolute;left:600px;top:26px;width:420px;background:#171B24;border:2px solid #E4DCC8;box-shadow:0 0 0 5px #171B24,0 0 0 6px #E4DCC850;padding:16px 20px}}
.cn{{font-size:28px}}.cc{{color:#A7A9AC;margin:4px 0 8px}}.vs{{color:#A7A9AC;font-size:17px;border-top:1px solid #E4DCC850;padding-top:8px}}
.st{{display:flex;justify-content:space-between;color:#A7A9AC;line-height:30px}}.st b{{color:#E4DCC8}}.st em{{font-style:normal;color:#91A26D;margin-left:6px}}
.ds{{font-style:italic;color:#A7A9AC;border-top:1px solid #E4DCC850;margin-top:6px;padding-top:8px}}
.band{{position:absolute;left:1060px;top:26px;width:420px;background:#171B24f2;border:2px solid #E4DCC8;padding:14px 18px}}
.sp{{color:#E0A35A;font-size:24px}}.ln{{font-size:22px;margin:6px 0 10px;line-height:1.3}}.op{{display:flex;align-items:center;gap:10px;font-size:20px;margin:6px 0}}
.kc{{border:1.5px solid #E4DCC8;padding:0 8px;font-size:17px}}.tag{{border:2px solid #E0A35A;color:#E0A35A;font-size:16px;padding:0 6px}}
.sub2{{position:absolute;left:600px;top:340px;width:880px;text-align:center;background:#0E1118d9;padding:8px 14px}}.sn{{color:#E0A35A;font-size:24px}}.sl{{font-size:32px;line-height:1.25}}
.msmp{{position:relative;width:900px;height:340px;background:#d8c7a0;color:#3b2f22;border:1px solid #3a3d44;font-style:italic}}.msmp span{{position:absolute;font-size:26px}}
.qcs{{display:flex;gap:16px;flex-wrap:wrap}}.qc{{flex:1;min-width:330px;max-width:420px;background:#171B24;border:1px solid #3a3d44;padding:14px 16px}}.qc p{{color:#b9bcc2;margin:6px 0 0}}
'''

GF = ("https://fonts.googleapis.com/css2?family=Oswald:wght@500&family=Fira+Sans+Extra+Condensed:wght@500"
      "&family=Saira+Condensed:wght@500&family=Arimo&family=Source+Sans+3&family=Fira+Sans&family=Noto+Sans"
      "&family=IM+Fell+English:ital@1&family=EB+Garamond:ital@1&family=Cormorant+Garamond:ital,wght@1,500&display=swap")

html = f'''<!doctype html><meta charset="utf-8"><title>Slate &amp; Bone · fonts and last questions</title>
<link rel="stylesheet" href="{GF}"><style>{CSS}</style>
<h2>Final fonts</h2>
<p class="lead">Three roles, all SIL Open Font License (free to ship in the game): <b>headings</b> (condensed capitals, pick 2A),
<b>body</b> (a sans, pick 3A, 18 px minimum) and the <b>map's hand</b> (an italic serif, pick 23A). Each sample shows the same
inventory rows, detail card, dialogue band and a Large subtitle. Marks the body font lacks (◆ ✕ ▲) stay drawn images whatever
the pick. The sheet loads the fonts from Google Fonts; Liberation Sans shows as Arimo, its metric twin.</p>
<h2>39 · Headings (body stays Liberation Sans)</h2>{block(HEAD, "head")}
<h2>40 · Body (headings stay Barlow Condensed)</h2>{block(BODY, "body")}
<h2>41 · The map's hand</h2>{block(MAP, "map")}
{questions()}'''
OUT.write_text(html, encoding="utf-8")
print(OUT)
