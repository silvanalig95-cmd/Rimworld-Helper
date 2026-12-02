#!/usr/bin/env python3
"""
Diplomacy and region audit: do the words and the answers of diplomacy (Source/ColonyCouncil/Diplomacy/) and the region
(Source/ColonyCouncil/World/Region/, Beasts/RegionLegend.cs) hold together? Written for the review of both
(docs/review-diplomacy-region.md), as world_impact_audit.py was for the camps and the world.

It reads the code (no game, no build) and reports:

  * keys: every literal key the code names ("CC_...") that the English language files lack;
  * key families: every key the code builds from a prefix and an enum ("CC_Pact_What_" + kind), with the enum's members
    whose key is missing (a member never used that way is listed in the skip list below with why);
  * answers: every choice letter of the two areas, its answers, and what each answer's action calls; an answer whose
    action only takes the letter away is a "let it be" (saying no, meant to cost little), listed apart;
  * the road home: every caravan made for one of the colony's people coming home must start on a real tile (a lent
    colonist kept in the world has none of their own, and a caravan made on no tile is never put on the world map);
  * Quiet Wonders: every place the two areas show something on the map with the game's own effect asks Quiet Wonders
    first (Diplomacy/QWDiplomacy.cs), and every effect named is one of its own in the player's active mods.

Usage: python3 Tools/diplomacy_region_audit.py [--print keys|families|answers|road|fx] [--counts] [--write]
  (no flags: the counts and every list; --write puts the generated part into docs/review-diplomacy-region.md between its
  audit markers, leaving the rest of the review as written). Exits 1 when a key, a family member, a road or an effect is
  wrong; the answers are a list to read, never a failure.
"""
import glob
import gzip
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "review-diplomacy-region.md")
START, END = "<!-- diplomacy_region_audit: start -->", "<!-- diplomacy_region_audit: end -->"

AREA = sorted(glob.glob(os.path.join(SRC, "Diplomacy", "*.cs")) + glob.glob(os.path.join(SRC, "World", "Region", "*.cs"))
              + [os.path.join(SRC, "Beasts", "RegionLegend.cs")])

# Key families whose enum has a member that is never built into that key, each with why (read and left).
FAMILY_SKIPS = {
    ("CC_Hostage_Standing_", "Unknown"): "a hostage given before standings were kept: no line (WardWords.Standing returns null)",
    ("CC_RaidCamp_End_", "Gone"): "a camp gone unseen is never told (RaidersCamps.End returns first)",
    ("CC_Hamlet_H_", "None"): "no ending",
    ("CC_Hamlet_H_", "Lost"): "settlers lost on the road: no history line (HamletMath.EndKind)",
    ("CC_Hamlet_H_", "Gone"): "gone some other way: no history line (HamletMath.EndKind)",
    ("CC_Post_Closed_", "Razed"): "a post the colony razed is told in a line of the news (TradingPostWords.TellEnded)",
    ("CC_Post_Closed_", "None"): "no ending",
    ("CC_Post_Closed_", "Gone"): "a post simply gone is not told (TradingPostWords.TellEnded)",
    ("CC_Post_Closed_", "HardTimes"): "hard times close nothing by letter: only the history's line (CC_Post_H_)",
    ("CC_Vassal_Hist_Ask_", "Protection"): "not written for protection or release (Vassals.Answer)",
    ("CC_Vassal_Hist_Ask_", "Release"): "not written for protection or release (Vassals.Answer)",
    ("CC_Feast_Hope_", "None"): "no hope: no words (FeastWords.Hope returns empty)",
    ("CC_Hostage_Standing_", "OneOfThem"): "one of their people only: said as of their people (WardWords.Standing returns null)",
    ("CC_RegionPrice_Goods_", "None"): "no goods: no line (RegionPrices returns first)",
    ("CC_Post_H_", "Gone"): "a post simply gone writes no history (TradingPostMath.EndKind)",
    ("CC_Post_H_", "None"): "no ending",
    ("CC_Renown_For_", "None"): "known for nothing yet: no words",
    ("CC_Renown_Band_", "Unknown"): "unknown: its own key without an age (RenownWords)",
    ("CC_Nature_Act_", "DarkScheme"): "never felt: not wired (NatureMath.Wired)",
    ("CC_Nature_Side_", "*"): "every side a wired rule names is checked by NatureMath.SideKeys and its tests",
}


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def rel(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


def keyed():
    keys = set()
    for f in glob.glob(os.path.join(ROOT, "Languages", "English", "Keyed", "*.xml")):
        keys.update(re.findall(r"<(CC_[A-Za-z0-9_]+)>", read(f)))
    return keys


def code_only(text):
    """The code with comments blanked (string contents kept: the keys are in them)."""
    text = re.sub(r"/\*.*?\*/", lambda m: " " * len(m.group(0)), text, flags=re.S)
    return re.sub(r"(?m)^(\s*)///?.*$", lambda m: m.group(1), text)


def enums():
    """Every enum of the mod's code: name -> members."""
    out = {}
    for f in glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True):
        if os.sep + "obj" + os.sep in f:
            continue
        for m in re.finditer(r"\benum\s+(\w+)\s*(?::\s*\w+\s*)?\{(.*?)\}", code_only(read(f)), re.S):
            body = re.sub(r"\[[^\]]*\]", "", m.group(2))
            members = [re.sub(r"\s*=.*$", "", x.strip()) for x in body.split(",")]
            out.setdefault(m.group(1), [x for x in members if re.fullmatch(r"\w+", x or "")])
    return out


# ---------------------------------------------------------------- keys -------------------------------------------------

def literal_keys(keys):
    missing = []
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r'"(CC_[A-Za-z0-9_]+)"(\s*\+)?', text):
            key, concat = m.group(1), m.group(2)
            if concat or key.endswith("_") or key in keys:
                continue
            # A key a variant picker extends ("CC_X" + "_2") or a prefix ending without "_" used with "+" next line.
            after = text[m.end():m.end() + 3]
            if after.lstrip().startswith("+"):
                continue
            line = text.count("\n", 0, m.start()) + 1
            missing.append((rel(f), line, key))
    return missing


def families(keys, enum_members):
    """Concatenated keys whose suffix is an enum value: (prefix, enum, missing members, where)."""
    # Fields and properties of an enum type in the area, by name (r.kind, s.night, a.stage).
    fields = {}
    for f in AREA:
        for m in re.finditer(r"\bpublic\s+(?:readonly\s+)?(\w+)\s+(\w+)\s*(?:[;=,{]|=>)", code_only(read(f))):
            if m.group(1) in enum_members:
                fields.setdefault(m.group(2), set()).add(m.group(1))
    rows = []
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r'"(CC_[A-Za-z0-9_]*_)"\s*\+\s*(\(\w+\)\s*)?([A-Za-z_][\w.]*)(\s*\+\s*"([A-Za-z0-9_]*)")?(\s*\+)?', text):
            prefix, cast, expr, tail, more = m.group(1), m.group(2), m.group(3), m.group(5) or "", bool(m.group(6))
            if (prefix, "*") in FAMILY_SKIPS:
                continue
            if "(" in text[m.end(3):m.end(3) + 1]:
                continue  # a call: what it returns is read by hand
            etype = None
            if cast:
                etype = cast.strip()[1:-1]
            name = expr.split(".")[-1]
            if etype is None:
                before = text[max(0, m.start() - 6000):m.start()]
                decl = re.findall(r"\b(\w+)\??\s+" + re.escape(name) + r"\b\s*(?:[=,);]|in\b)", before)
                decl = [d for d in decl if d in enum_members]
                if decl:
                    etype = decl[-1]
            if etype is None and "." in expr and name in fields and len(fields[name]) == 1:
                etype = next(iter(fields[name]))
            if etype is None or etype not in enum_members:
                continue
            line = text.count("\n", 0, m.start()) + 1
            # More built on after it (an age, a role): some key of that family is enough.
            def has(x):
                return any(k.startswith(prefix + x + tail) for k in keys) if more else (prefix + x + tail) in keys
            lost = [x for x in enum_members[etype] if not has(x) and (prefix, x) not in FAMILY_SKIPS]
            rows.append((prefix + "{" + etype + "}" + tail + ("..." if more else ""), etype, lost, rel(f) + ":" + str(line)))
    seen, out = set(), []
    for r in rows:
        if (r[0], r[3]) in seen:
            continue
        seen.add((r[0], r[3]))
        out.append(r)
    return out


# ---------------------------------------------------------------- answers ----------------------------------------------

def block(text, start):
    """The text of the brace block that opens at or after start."""
    i = text.find("{", start)
    if i < 0:
        return ""
    depth = 0
    for j in range(i, len(text)):
        if text[j] == "{":
            depth += 1
        elif text[j] == "}":
            depth -= 1
            if depth == 0:
                return text[i:j + 1]
    return text[i:]


def answers():
    """Every choice letter of the area: its answers' labels and the calls in their actions."""
    rows = []
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r"class\s+(ChoiceLetter_\w+)\s*:\s*RimfolkLetter", text):
            body = block(text, m.end())
            choices_at = body.find("Choices")
            if choices_at < 0:
                continue
            choices = block(body, choices_at)
            # Answers built in a helper of the letter's own (Options()), as the ransom and the hostage letters do.
            options_at = body.find("IEnumerable<DiaOption> Options()")
            if options_at >= 0 and block(body, options_at) not in choices:
                choices += block(body, options_at)
            for o in re.finditer(r"new DiaOption\(([^\n]*?)\)\s*(?:\n\s*)?\{", choices):
                label = re.findall(r'"(CC_[A-Za-z0-9_]+)"', o.group(1))
                label = label[0] if label else o.group(1).strip()[:50]
                opt = block(choices, o.end() - 1)
                act = re.search(r"action\s*=\s*\(\)\s*=>", opt)
                if not act:
                    continue
                body_act = opt[act.end():]
                calls = sorted(set(c for c in re.findall(r"\b([A-Z]\w+\.[A-Z]\w+)\s*\(", body_act)
                                   if not c.startswith(("Find.", "Tell.", "Homes.", "Math", "Mathf.", "Rand.")) and ".RemoveLetter" not in c))
                rows.append((m.group(1), rel(f), label, calls))
            # The favour's own helper (FavourAsks: Option("key", (m, x) => X.Y(...))).
            for o in re.finditer(r'Option\("(CC_[A-Za-z0-9_]+)",\s*\(m, x\)\s*=>\s*([A-Z]\w+\.[A-Z]\w+)\(', choices):
                rows.append((m.group(1), rel(f), o.group(1), [o.group(2)]))
    seen, out = set(), []
    for r in rows:
        key = (r[0], r[2], tuple(r[3]))
        if key not in seen:
            seen.add(key)
            out.append(r)
    return out


# ---------------------------------------------------------------- the road home -----------------------------------------

def road():
    """A caravan made for one of the colony's people coming home: never from their own tile (a world pawn has none)."""
    bad, seen = [], 0
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r"CaravanMaker\.MakeCaravan\(([^;]*)\);", text):
            seen += 1
            args = m.group(1)
            line = text.count("\n", 0, m.start()) + 1
            before = text[max(0, m.start() - 1500):m.start()]
            tile = args.split(",")[2].strip() if args.count(",") >= 3 else ""
            from_own = re.search(r"\b\w+\.Tile\b", tile) and not re.search(r"town\.Tile|map\.Tile|home\.Tile", tile)
            assigned = re.search(r"\b" + re.escape(tile) + r"\s*=\s*[^;]*\b(p|pawn|colonist)\.Tile\b", before) if re.fullmatch(r"\w+", tile or "") else None
            if from_own or assigned:
                bad.append((rel(f), line, tile))
    return seen, bad


# ---------------------------------------------------------------- Quiet Wonders ----------------------------------------

def fx():
    """The places the two areas show the game's own effect: each asks Quiet Wonders first; its names are its own."""
    wrong = []
    places = [
        ("Diplomacy/PactCalls.cs", "if (QWDiplomacy.SignalFire(pawn.Map, at) == 0) FleckMaker.ThrowSmoke(", "the signal fire's smoke"),
        ("Diplomacy/FeastLord.cs", "if (!QWDiplomacy.Stumble(pawn)) FleckMaker.ThrowDustPuff(", "the race's stumble"),
        ("Diplomacy/FeastLord.cs", "if (!QWDiplomacy.ShotLands(map, at, hit)) FleckMaker.ThrowDustPuff(", "the match's shots"),
        ("Diplomacy/Feasts.cs", "QWDiplomacy.Won(r.winner, false);", "a contest's winner"),
        ("Diplomacy/Feasts.cs", "QWDiplomacy.Won(champ, true);", "the feast's champion"),
        ("Diplomacy/Feasts.cs", "QWDiplomacy.PrizeHanded(carrier, champ);", "the prize handed over"),
        ("Diplomacy/Pacts.cs", "VisualTouches.BandArrives(home, pawns);", "a pact's band walking in"),
    ]
    for path, needle, what in places:
        if needle not in read(os.path.join(SRC, path)):
            wrong.append(what + " (" + path + ")")
    # Any of the game's own map effects left in the two areas without Quiet Wonders asked first on the same line.
    for f in AREA:
        if f.endswith(("QWDiplomacy.cs",)):
            continue
        for i, line in enumerate(code_only(read(f)).split("\n"), 1):
            if re.search(r"FleckMaker\.(ThrowSmoke|ThrowDustPuff\b|ThrowDustPuffThick)", line) and "QW" not in line:
                wrong.append("the game's own effect without Quiet Wonders first: " + rel(f) + ":" + str(i))
    names = re.findall(r'"(QW_\w+)"', read(os.path.join(SRC, "Diplomacy", "QWDiplomacyMath.cs")))
    catalogue = os.path.join(ROOT, "docs", "player-mods", "defs.tsv.gz")
    have = set()
    if os.path.exists(catalogue):
        with gzip.open(catalogue, "rt", encoding="utf-8") as g:
            for row in g:
                c = row.rstrip("\n").split("\t")
                if len(c) > 3 and c[0] == "FleckDef" and c[2] == "choco.quietwonders" and c[3] == "yes":
                    have.add(c[1])
    for n in names:
        if n not in have:
            wrong.append(n + " is not one of Quiet Wonders' effects in the player's active mods")
    return len(places), names, wrong


# ---------------------------------------------------------------- report -----------------------------------------------

def report(which=None, counts_only=False):
    keys = keyed()
    en = enums()
    out, fail = [], False
    missing = literal_keys(keys)
    fams = families(keys, en)
    fam_bad = [r for r in fams if r[2]]
    ans = answers()
    letters = sorted(set(a[0] for a in ans))
    let_be = [a for a in ans if not a[3]]
    roads, road_bad = road()
    fx_places, fx_names, fx_bad = fx()
    fail = bool(missing or fam_bad or road_bad or fx_bad)

    out.append("### Counts")
    out.append("")
    out.append("| What | Read | Wrong |")
    out.append("|---|---|---|")
    out.append("| Literal keys the code names | %d files | %d missing |" % (len(AREA), len(missing)))
    out.append("| Key families built from an enum | %d | %d with a member missing |" % (len(fams), len(fam_bad)))
    out.append("| Choice letters and their answers | %d letters, %d answers | %d only take the letter away (saying no) |" % (len(letters), len(ans), len(let_be)))
    out.append("| Caravans made for the colony's people coming home | %d | %d from no tile |" % (roads, len(road_bad)))
    out.append("| Map effects asking Quiet Wonders first | %d places, %d of its effects | %d wrong |" % (fx_places, len(fx_names), len(fx_bad)))
    if counts_only:
        return "\n".join(out), fail

    def section(name, title, rows):
        if which and which != name:
            return
        out.append("")
        out.append("### " + title)
        out.append("")
        out.extend(rows if rows else ["None."])

    section("keys", "Literal keys missing from the language files", ["- `%s` (%s:%d)" % (k, f, l) for f, l, k in missing])
    section("families", "Key families: an enum's members whose key is missing",
            ["- `%s` (%s): %s" % (p, w, ", ".join(lost)) for p, e, lost, w in fam_bad])
    if not which or which == "families":
        out.append("")
        out.append("Read and whole: " + ", ".join("`%s`" % p for p in sorted(set(p for p, e, lost, w in fams if not lost))) + ".")
        out.append("")
        out.append("Members never built into their key, read and left: " + "; ".join("`%s%s` %s" % (p, m, why) for (p, m), why in sorted(FAMILY_SKIPS.items())) + ".")
    section("answers", "Choice letters: each answer and what its action calls",
            ["- `%s` %s: %s" % (l, k, ", ".join("`%s`" % c for c in calls) if calls else "takes the letter away (saying no)") for l, f, k, calls in ans])
    section("road", "Caravans home made from no tile", ["- %s:%d from `%s`" % b for b in road_bad])
    section("fx", "Quiet Wonders", ["- " + w for w in fx_bad] if fx_bad else ["Every place asks it first, and its effects (" + ", ".join(fx_names) + ") are its own in the player's active mods."])
    return "\n".join(out), fail


def main(argv):
    which = None
    if "--print" in argv:
        i = argv.index("--print")
        which = argv[i + 1] if i + 1 < len(argv) else None
    text, fail = report(which, "--counts" in argv)
    if "--write" in argv:
        full, _ = report()
        doc = read(OUT)
        if START not in doc or END not in doc:
            print("no audit markers in " + rel(OUT))
            return 1
        doc = doc[:doc.index(START) + len(START)] + "\n\n" + full + "\n\n" + doc[doc.index(END):]
        with open(OUT, "w", encoding="utf-8") as f:
            f.write(doc)
        print("written: " + rel(OUT))
    print(text)
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
