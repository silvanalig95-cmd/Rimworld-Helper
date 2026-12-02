#!/usr/bin/env python3
"""
Saints, old powers and beasts audit: do the words, the hurts, the gods' part and the effects of the saints
(Source/ColonyCouncil/Gods/Saints/), the old powers (OldPowers/) and the beasts (Beasts/) hold together? Written for their
review (docs/review-saints-powers-beasts.md), as diplomacy_region_audit.py was for diplomacy and the region.

It reads the code and the defs (no game, no build) and reports:

  * keys: every key the three areas' code names (a literal "CC_...", the old powers' T/K/Aged and their cards' titles)
    that the English language files lack, and every member of the key families built from a prefix and an enum or a
    list (a caster's line, a seer's word, a find, a saint's word set, a deed, a stampede's cause) whose key is missing;
  * harm: every place in the three areas that can hurt someone or bring something that will (a wound, a raw blow, a
    beast set manhunting, the dead sent at the colony, a threat incident fired), with whether its chance goes through the
    shared harm budget or the hurts' own scale, whether its kind is noted when it comes, and whether it is told; a raw
    blow (TakeDamage), a chance outside the hurts' scale or a threat that comes unnoted is a fault;
  * gods: the old powers that are a god's own doing take the god's will (GodWill.Chance) in the hour that rolls them,
    and nothing else of the old powers plans a god's sign or presence;
  * effects: each old power's happening and what its code does that the game keeps (a memory, a thing found or left, a
    piece made better, mana or psyfocus, a sky, a god's signs and presence, a wound, the dead or the beasts sent, a true
    word read off the game, people standing or walking to it, the beasts kept off); one with words only would be thin;
  * the saint's card: each answer of the council's question about a fallen colonist and the effects it carries.

Usage: python3 Tools/saints_powers_beasts_audit.py [--print keys|harm|gods|effects|card] [--counts] [--write] [--root DIR]
  (no flags: the counts and every list; --write puts the generated part into docs/review-saints-powers-beasts.md between
  its audit markers; --root reads another copy's Source, Defs and Languages, an older commit's). Exits 1 when a key, a hurt
  or the gods' part is wrong; the effects are a list to read.
"""
import glob
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if "--root" in sys.argv:
    ROOT = os.path.abspath(sys.argv[sys.argv.index("--root") + 1])
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "review-saints-powers-beasts.md")
START, END = "<!-- saints_powers_beasts_audit: start -->", "<!-- saints_powers_beasts_audit: end -->"

FOLDERS = ["Gods/Saints", "OldPowers", "Beasts"]


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def rel(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


def area_files():
    out = []
    for d in FOLDERS:
        out += sorted(glob.glob(os.path.join(SRC, d, "*.cs")))
    return out


def keyed():
    keys = set()
    for f in glob.glob(os.path.join(ROOT, "Languages", "English", "Keyed", "*.xml")):
        keys.update(re.findall(r"<(CC_[A-Za-z0-9_]+)>", read(f)))
    return keys


def code_only(text):
    """The code with comments blanked (strings kept: the keys are in them)."""
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return "\n".join(re.sub(r"(?<!:)//.*$", "", line) for line in text.split("\n"))


def methods(text):
    """Each method's name and body (by its braces), in a file of the mod's C#."""
    out = {}
    for m in re.finditer(r"\n\s*(?:public|internal|private|protected)[^\n;=]*?\s(\w+)\s*\([^;{]*\)\s*(?:=>|\n\s*\{)", text):
        name = m.group(1)
        start = m.end() - 1
        if text[start] != "{":
            end = text.find(";\n", start)
            out.setdefault(name, "")
            out[name] += text[m.start():end + 1]
            continue
        depth, i = 0, start
        while i < len(text):
            if text[i] == "{":
                depth += 1
            elif text[i] == "}":
                depth -= 1
                if depth == 0:
                    break
            i += 1
        out.setdefault(name, "")
        out[name] += text[m.start():i + 1]
    return out


def enum_members(text, name):
    m = re.search(r"enum " + name + r"\s*\{(.*?)\}", text, re.S)
    if not m:
        return []
    body = re.sub(r"///.*", "", m.group(1))
    return [x.strip().split("=")[0].strip() for x in body.split(",") if x.strip()]


# ---------------------------------------------------------------- keys

def check_keys():
    have = keyed()
    missing, families = [], []
    for path in area_files():
        text = code_only(read(path))
        named = set(re.findall(r"\"(CC_[A-Za-z0-9_]+[A-Za-z0-9])\"", text))
        if "OldPowers" in path:
            named |= {"CC_OldP_" + k for k in re.findall(r"OldPowers\.(?:T|K)\(\"([A-Za-z0-9_]+[A-Za-z0-9])\"", text)}
            named |= {"CC_OldP_" + k for k in re.findall(r"\bT\(\"([A-Za-z0-9_]+[A-Za-z0-9])\"", text) if "OldPowers.cs" in path}
            for k in re.findall(r"OldPowers\.Aged\(\"([A-Za-z0-9_]+)\"", text):
                named |= {"CC_OldP_%s_%d" % (k, a) for a in range(4)}
            for k, title in re.findall(r"OldPowers\.Card\(map, \"([A-Za-z]+)\",([^;]*);", text):
                if "title" not in title:
                    named.add("CC_OldP_%s_Title" % k)
        for k in sorted(named):
            if k not in have:
                missing.append((rel(path), k))
    # The families: a prefix and the members built into it.
    math = read(os.path.join(SRC, "OldPowers", "OldPowersMath.cs"))
    saints = read(os.path.join(SRC, "Gods", "Saints", "SaintsMath.cs"))
    sets = re.search(r"Sets = \{([^}]*)\}", saints).group(1)
    sets = [s.strip().strip('"') for s in sets.split(",")]
    damned = {"Forsaken", "Damned", "Fallen"}
    fam = {
        "CC_OldP_Charged_": [m for m in enum_members(math, "Caster") if m != "None"],
        "CC_OldP_Seer_Word_": enum_members(math, "SeerWord"),
        "CC_OldP_Buried_": [m for m in enum_members(math, "BuriedFind") if m != "Waker"],
        "CC_OldP_Pilgrims_Place_": ["Graves", "Tree", "Middle"],
        "CC_OldP_Point_": ["N", "NE", "E", "SE", "S", "SW", "W", "NW"],
        "CC_Saint_Title_": sets,
        "CC_Saint_Word_": sets,
        "CC_Saint_A_": [s for s in sets if s not in damned],
        "CC_Saint_AOf_": [s for s in sets if s not in damned],
        "CC_Saint_Deed_": enum_members(saints, "SaintReason"),
        "CC_Saint_RelicForm_": ["0", "1", "2", "3"],
        "CC_Saint_Book_Day_": ["Male", "Female", "None"],
        "CC_Herd_Stampede_": ["hurt", "shot", "fire"],
    }
    for prefix, members in fam.items():
        lacking = [m for m in members if prefix + m not in have]
        families.append((prefix, len(members), lacking))
    return missing, families


# ---------------------------------------------------------------- harm

HURT = [
    ("a raw blow", r"\.TakeDamage\("),
    ("a wound", r"Harm\.Injure\("),
    ("a beast set manhunting", r"TryStartMentalState\(MentalStateDefOf\.Manhunter\b"),
    ("the dead sent at the colony", r"LordJob_AssaultColony\("),
    ("a threat incident fired", r"\.TryExecute\("),
]


def check_harm():
    rows, faults = [], []
    # The dev tools' actions (Debug files) are for testing in dev mode only, never in play.
    for path in [p for p in area_files() if not p.endswith("Debug.cs")]:
        raw = read(path)
        text = code_only(raw)
        ms = methods(text)
        for what, pat in HURT:
            for m in re.finditer(pat, text):
                line = text.count("\n", 0, m.start()) + 1
                body = next((b for b in ms.values() if m.group(0) in b and text.find(b) <= m.start() <= text.find(b) + len(b)), "")
                name = next((n for n, b in ms.items() if b == body), "?")
                # The caller's own roll counts for a helper it calls (the waker and the shamblers are rolled by their callers).
                callers = [b for n, b in ms.items() if re.search(r"\b" + re.escape(name) + r"\(", b) and n != name]
                scope = body + "\n".join(callers)
                budget = bool(re.search(r"Harm\.(Roll|Chance|Injure|May)\(|Harm\.Scale|Harm\.On\b", scope))
                noted = bool(re.search(r"Harm\.(Injure|Note)\(|HarmBook\.Instance\?\.Came\(", scope)) or what in ("a beast set manhunting",)
                told = bool(re.search(r"Tell\.(Letter|Message)|OldPowers\.Card\(|customLetterText|Notify\.Message|News\.Post", scope))
                ok = what != "a raw blow" and budget and noted and told
                rows.append((rel(path), line, name, what, budget, noted, told, ok))
                if not ok:
                    faults.append(rows[-1])
    return rows, faults


# ---------------------------------------------------------------- gods

def check_gods():
    notes, faults = [], []
    frame = code_only(read(os.path.join(SRC, "OldPowers", "OldPowers.cs")))
    math = read(os.path.join(SRC, "OldPowers", "OldPowersMath.cs"))
    own = re.search(r"GodsOwn\(OldPower e\) => ([^;]*);", math)
    own_kinds = re.findall(r"OldPower\.(\w+)", own.group(1)) if own else []
    notes.append("the gods' own doings among the old powers: " + (", ".join(own_kinds) or "none"))
    hourly = methods(frame).get("Hourly", "")
    if not own_kinds or "GodWill.Chance(" not in hourly or "OldPowersMath.GodsOwn(e)" not in hourly:
        faults.append("the hour that rolls the old powers doesn't put a god's own doing through GodWill.Chance")
    for path in glob.glob(os.path.join(SRC, "OldPowers", "*.cs")):
        text = code_only(read(path))
        for name, body in methods(text).items():
            if re.search(r"gb\.omens\.Add\(|GameCondition_GodPresence\.Begin\(", body):
                kind = "GodPasses" if name.startswith("GodPasses") or name in ("Lingers",) else None
                notes.append("%s %s plans a god's signs or presence (%s)" % (rel(path), name, "a god going by" if kind else "?"))
                if kind not in own_kinds:
                    faults.append("%s %s plans a god's signs or presence outside a god's own doing" % (rel(path), name))
    return notes, faults


# ---------------------------------------------------------------- effects

EFFECTS = [
    ("memory", r"OldPowers\.Memory\("),
    ("thing", r"GenPlace\.TryPlaceThing\("),
    ("better piece", r"\.SetQuality\("),
    ("mana", r"FillMana\("),
    ("psyfocus", r"OffsetPsyfocusDirectly\("),
    ("sky", r"RegisterCondition\("),
    ("signs", r"gb\.omens\.Add\("),
    ("presence", r"GameCondition_GodPresence\.Begin\("),
    ("wound", r"Harm\.Injure\("),
    ("the dead", r"Wake\(|Shamblers\("),
    ("true word", r"FightAhead\(|SeerWords\(|BeastWordOf\(|FoodDays\("),
    ("stand or walk", r"OwnHappenings\.(Stand|GoTo)\("),
    ("beasts kept off", r"OwnHappenings\.Lead\("),
    ("silver", r"TakeFromStores\("),
    ("visit", r"Arrivals\.Visit\("),
]


def check_effects():
    frame = code_only(read(os.path.join(SRC, "OldPowers", "OldPowers.cs")))
    files = {os.path.basename(p): code_only(read(p)) for p in glob.glob(os.path.join(SRC, "OldPowers", "*.cs"))}
    ms = {}
    for name, text in files.items():
        for k, v in methods(text).items():
            ms.setdefault(k, "")
            ms[k] += "\n" + v
    table = []
    begin = methods(frame).get("Begin", "")
    step = methods(frame).get("Step", "")
    for kind in re.findall(r"case OldPower\.(\w+): return \w+\.(\w+)\(", begin):
        name, first = kind
        calls = {first}
        sm = re.search(r"case OldPower\." + name + r": \w+\.(\w+)\(", step)
        if sm:
            calls.add(sm.group(1))
        # One more level: the helpers its own methods call.
        for c in list(calls):
            for h in re.findall(r"\b([A-Z]\w+)\(", ms.get(c, "")):
                if h in ms and h not in ("Next", "End", "Play", "Card", "Say", "Line", "Minor", "Motes", "Sound", "Drift", "T", "K", "Aged"):
                    calls.add(h)
        body = "\n".join(ms.get(c, "") for c in calls)
        got = [e for e, pat in EFFECTS if re.search(pat, body)]
        table.append((name, got))
    return table


# ---------------------------------------------------------------- the saint's card

def check_card():
    path = os.path.join(ROOT, "Defs", "GodDefs", "Rimfolk_Saints.xml")
    root = ET.parse(path).getroot()
    out = []
    for d in root:
        if d.findtext("defName") != "Rimfolk_Dlm_Saint":
            continue
        for o in d.find("options"):
            found = o.find("effects")
            effects = [e.get("Class", "").replace("ColonyCouncil.", "") for e in (list(found) if found is not None else [])]
            out.append((o.findtext("label"), effects))
    return out


# ---------------------------------------------------------------- report

def report(sections):
    missing, families = check_keys()
    harm_rows, harm_faults = check_harm()
    god_notes, god_faults = check_gods()
    effects = check_effects()
    card = check_card()
    lines = []
    fam_missing = sum(len(l) for _, _, l in families)
    thin = [k for k, got in effects if not got]
    lines.append("Keys missing: %d; key families checked: %d, members missing: %d" % (len(missing), len(families), fam_missing))
    lines.append("Places that can hurt or bring harm: %d, wrong: %d" % (len(harm_rows), len(harm_faults)))
    lines.append("The gods' part: %d wrong" % len(god_faults))
    lines.append("Old powers: %d, with a game effect: %d, thin: %d" % (len(effects), len(effects) - len(thin), len(thin)))
    lines.append("The saint's card: %d answers" % len(card))
    if "keys" in sections:
        lines.append("")
        lines.append("Keys:")
        for f, k in missing:
            lines.append("- missing %s (%s)" % (k, f))
        for prefix, n, lacking in families:
            lines.append("- %s: %d members%s" % (prefix, n, ", missing " + ", ".join(lacking) if lacking else ", all there"))
    if "harm" in sections:
        lines.append("")
        lines.append("Harm (file:line, method, what, through the budget or the hurts' scale, its kind noted, told):")
        for f, line, name, what, budget, noted, told, ok in harm_rows:
            lines.append("- %s:%d %s: %s; %s, %s, %s%s" % (f, line, name, what, "budget" if budget else "NO BUDGET", "noted" if noted else "NOT NOTED",
                                                        "told" if told else "NOT TOLD", "" if ok else "  <-- wrong"))
    if "gods" in sections:
        lines.append("")
        lines.append("The gods' part:")
        for n in god_notes:
            lines.append("- " + n)
        for n in god_faults:
            lines.append("- WRONG: " + n)
    if "effects" in sections:
        lines.append("")
        lines.append("Old powers and what each does that the game keeps:")
        for k, got in effects:
            lines.append("- %s: %s" % (k, ", ".join(got) if got else "words only (thin)"))
    if "card" in sections:
        lines.append("")
        lines.append("The council's question about a fallen colonist (Rimfolk_Dlm_Saint):")
        for label, eff in card:
            lines.append("- %s: %s" % (label, ", ".join(eff) if eff else "nothing (letting it be)"))
    bad = bool(missing) or fam_missing > 0 or bool(harm_faults) or bool(god_faults)
    return "\n".join(lines), bad


def main(argv):
    sections = {"keys", "harm", "gods", "effects", "card"}
    if "--counts" in argv:
        sections = set()
    if "--print" in argv:
        sections = {argv[argv.index("--print") + 1]}
    text, bad = report(sections)
    if "--write" in argv:
        full, _ = report({"keys", "harm", "gods", "effects", "card"})
        doc = read(OUT)
        a, b = doc.find(START), doc.find(END)
        if a < 0 or b < 0:
            print("the review has no audit markers")
            return 1
        doc = doc[:a + len(START)] + "\n\n```\n" + full + "\n```\n\n" + doc[b:]
        with open(OUT, "w", encoding="utf-8") as f:
            f.write(doc)
    print(text)
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
