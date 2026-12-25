"""Prints everything an NPC says, in the order a talk runs, for a voice review (/NPC:review-voice). Reads the assets, changes nothing.

    python Tools/Dialogue/npc_lines.py QuarryWorker          the NPC's talks, each line with its marks
    python Tools/Dialogue/npc_lines.py --all                 one row of figures per NPC, then wordings several NPCs share
    python Tools/Dialogue/npc_lines.py --check <review.md>   is every "Was" still the text in the game, and does every "Now" fit?

The marks only say where to look: a long sentence or a rare word can be right for the speaker. The judgement is the reader's.
"""
import argparse
import collections
import pathlib
import re
import sys

import yaml

ROOT = pathlib.Path(__file__).resolve().parents[2]
NPCS = ROOT / "Assets/_Game/Data/NPCs"
CLIPS = ROOT / "Assets/_Game/Art/Sounds/voices"
LOADER = getattr(yaml, "CSafeLoader", yaml.SafeLoader)   # the C one reads the whole cast in a few seconds
MAX_LINE = 300
# Longest sentence (words) before a line is marked, per speech level of the sheet.
LONG = {"Plain": 22, "Trade": 25, "Educated": 32}
# Wording that belongs to an educated speaker. Marked for the Plain and Trade levels.
BOOKISH = set("""accordingly afford albeit arrangement ascertain assure cease commence compel conceal concerning consequence
consequently considerable convey despite determine endeavour endure enquire ensure entirely furthermore hence henceforth hitherto
however indeed inform inquire merely moreover nevertheless nonetheless obtain occur particular perhaps permit possess precisely
presume prior procure pursue regarding regret remain require reside satisfactory scarcely seldom sufficient suppose therefore thus
transaction upon whatsoever whereas whereupon whilst whom""".split())
# Shapes that make a line sound like a proverb.
APHORISM = [
    r"\b(?:there(?:'s| is)|it(?:'s| is)) (?:no|always) \w+ (?:like|that)\b",
    r"\byou learn to\b", r"\bor you (?:learn|starve|die|owe|eat)\b", r"\bnever (?:asks?|chews?|lies?|forgets?)\b",
    r"\bthe way (?:other )?(?:men|people|some)\b", r"\bis the (?:worst|best|whole) (?:of it|trouble)\b",
    r"\bnobody ever\b", r"\bthat'?s (?:the|a) (?:trouble|thing) (?:with|about)\b",
]
STOP = set("the a an and or but to of in on at it is was i you he she they we that this for with my your his her their".split())


def read(path):
    text = path.read_text(encoding="utf-8")
    text = "\n".join(l for l in text.splitlines() if not l.startswith(("%", "---")))
    return next(iter(yaml.load(text, LOADER).values()))


def guid(path):
    return re.search(r"guid: (\w+)", pathlib.Path(f"{path}.meta").read_text(encoding="utf-8")).group(1)


def target(ref):
    return (ref or {}).get("guid")


class Npc:
    def __init__(self, folder):
        self.name = folder.name
        self.nodes, self.barks = {}, []
        for path in sorted(folder.rglob("*.asset")):
            head = path.read_text(encoding="utf-8")
            if "DialogueNode" not in head and "BarkSetSO" not in head:
                continue
            data = read(path)
            kind = str(data.get("m_EditorClassIdentifier", "")).rsplit(".", 1)[-1]
            if kind == "BarkSetSO":
                self.barks += [(path, str(e["text"])) for e in data["_entries"]]
            elif kind.endswith("DialogueNode"):
                self.nodes[guid(path)] = (path, kind, data)
        sheet = folder / "CLAUDE.md"
        self.sheet = sheet.read_text(encoding="utf-8") if sheet.exists() else ""
        level = re.search(r"\*\*Speech level\*\* \| *(\w+)", self.sheet)
        self.level = level.group(1) if level and level.group(1) in LONG else None

    def lines(self):
        """Every text the NPC says himself: (asset, text)."""
        out = [(p, str(d["text"])) for p, k, d in self.nodes.values() if k != "StartDialogueNode" and d.get("text")]
        return out + self.barks


def sentences(text):
    return [s for s in re.split(r"(?<=[.?!])\s+", text) if s]


def words(text):
    return re.findall(r"[a-z]+(?:'[a-z]+)?", text.lower())


def marks(path, text, level):
    found = []
    limit = LONG[level or "Plain"]
    longest = max((len(s.split()) for s in sentences(text)), default=0)
    if longest > limit:
        found.append(f"{longest}-word sentence")
    if level != "Educated":
        rare = sorted(set(words(text)) & BOOKISH)
        if rare:
            found.append("bookish: " + ", ".join(rare))
    if any(re.search(p, text, re.I) for p in APHORISM):
        found.append("proverb shape")
    if "..." in text or "\u2026" in text:
        found.append("ellipsis")
    if recorded(path):
        found.append("RECORDED")
    return found


_clips = None


def recorded(path):
    global _clips
    if _clips is None:
        _clips = {re.sub(r"_\d+$", "", c.stem) for c in CLIPS.rglob("*.wav")}
    return path.stem in _clips


def show(npc):
    print(f"# {npc.name} · speech level: {npc.level or 'NOT SET in the sheet'}")
    done, count = set(), 0

    def walk(key, depth):
        nonlocal count
        pad = "  " * depth
        while key:
            if key not in npc.nodes:
                print(f"{pad}-> a node outside this folder")
                return
            path, kind, data = npc.nodes[key]
            if key in done:
                print(f"{pad}-> back to {path.stem}")
                return
            done.add(key)
            text = str(data.get("text") or "")
            if kind != "StartDialogueNode" and text:
                count += 1
                found = marks(path, text, npc.level)
                print(f"{pad}{path.stem}{'  [' + ' | '.join(found) + ']' if found else ''}\n{pad}  \"{text}\"")
            for option in data.get("choices") or []:
                print(f"{pad}  > {option.get('text')}")
                for field in ("nextNode", "confirmNextNode", "denyNextNode"):
                    if target(option.get(field)):
                        walk(target(option[field]), depth + 2)
            key = target(data.get("nextNode"))

    starts = [(k, v) for k, v in npc.nodes.items() if v[1] == "StartDialogueNode"]
    for key, (path, _, data) in starts:
        print(f"\n## {path.parent.name} · {path.stem}\n> {data.get('text')}")
        walk(key, 0)
    rest = [k for k, v in npc.nodes.items() if k not in done and v[1] != "StartDialogueNode"]
    if rest:
        print("\n## Reached from no topic of this folder")
        for key in rest:
            walk(key, 0)
    if npc.barks:
        print("\n## Barks")
        for path, text in npc.barks:
            found = marks(path, text, npc.level)
            print(f"{path.stem}{'  [' + ' | '.join(found) + ']' if found else ''}\n  \"{text}\"")
    print(f"\n{count} lines, {len(npc.barks)} barks")


def folders():
    return [f for f in sorted(NPCS.iterdir()) if f.is_dir() and f.name not in ("Shared", "Barks") and not f.name.startswith("Sandbox")]


def overview():
    print(f"{'NPC':18}{'level':10}{'lines':>6}{'words/line':>11}{'longest':>8}{'bookish':>8}{'proverb':>8}{'recorded':>9}")
    shared = collections.defaultdict(set)
    for folder in folders():
        npc = Npc(folder)
        said = npc.lines()
        if not said:
            continue
        flat = [m for p, t in said for m in marks(p, t, npc.level)]
        print(f"{npc.name:18}{npc.level or '-':10}{len(said):6}{sum(len(t.split()) for _, t in said) / len(said):11.1f}"
              f"{max(len(s.split()) for _, t in said for s in sentences(t)):8}{sum(m.startswith('bookish') for m in flat):8}"
              f"{sum(m.startswith('proverb') for m in flat):8}{sum(m == 'RECORDED' for m in flat):9}")
        for _, text in said:
            for s in sentences(text):
                w = words(s)
                for i in range(len(w) - 3):
                    if len([x for x in w[i:i + 4] if x not in STOP]) >= 3:
                        shared[" ".join(w[i:i + 4])].add(npc.name)
    print("\nFour words in a row said by more than one NPC (turns of phrase to keep to one speaker):")
    for phrase, who in sorted(shared.items(), key=lambda x: -len(x[1])):
        if len(who) >= 2:
            print(f"  {phrase}: {', '.join(sorted(who))}")


ENTRY = re.compile(r"^### (\d+)\. (\S+)[^\n]*\n(.*?)(?=^### |^## |\Z)", re.M | re.S)


def check(review):
    text = pathlib.Path(review).read_text(encoding="utf-8")
    npc = Npc(NPCS / re.search(r"^folder: (\S+)", text, re.M).group(1))
    known = collections.defaultdict(set)
    for path, _, data in npc.nodes.values():
        known[path.stem] |= {str(data.get("text") or "")} | {str(o.get("text")) for o in data.get("choices") or []}
    for path, line in npc.barks:
        known[path.stem].add(line)
    bad = total = applied = 0
    seen = set()
    for number, asset, body in ENTRY.findall(text):
        total += 1
        parts = dict(re.findall(r"^- \*\*(Was|Now):\*\* (.+)$", body, re.M))
        problems = []
        if number in seen:
            problems.append("number used twice")
        seen.add(number)
        was, now = parts.get("Was", "").strip(), parts.get("Now", "").strip()
        if not was or not now:
            problems.append("needs a Was and a Now line")
        elif was not in known[asset]:
            if now in known[asset]:
                applied += 1
            else:
                problems.append("Was is not the text in the game")
        if len(now) > MAX_LINE:
            problems.append(f"Now has {len(now)} characters")
        if re.search("[\u2013\u2014\u2018\u2019\u201c\u201d]", now):
            problems.append("a dash or a curly quote in Now")
        if problems:
            bad += 1
            print(f"{number}. {asset}: {'; '.join(problems)}")
    print(f"{total} entries, {applied} already in the game, {bad} with a problem")
    return bad


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("npc", nargs="*", help="folder names under Data/NPCs")
    parser.add_argument("--all", action="store_true")
    parser.add_argument("--check", metavar="REVIEW")
    args = parser.parse_args()
    if args.check:
        sys.exit(1 if check(args.check) else 0)
    if args.all:
        overview()
    for name in args.npc:
        if not (NPCS / name).is_dir():
            sys.exit(f"No folder {NPCS / name}")
        show(Npc(NPCS / name))
    if not args.all and not args.npc:
        parser.print_help()
