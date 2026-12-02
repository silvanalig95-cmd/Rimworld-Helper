#!/usr/bin/env python3
"""
Defence, trade, couriers and journeys audit: do the words, the letters, the doors and the payments of these four areas hold
together? Written for their review (docs/review-defence-trade-journeys.md), as diplomacy_region_audit.py was for diplomacy
and the region.

It reads the code (no game, no build) and reports:

  * keys: every literal key the code of the areas names ("CC_...") that the English language files lack;
  * letters: every choice letter of the areas, and whether a right click can put it away while it still waits for an
    answer (one that can leaves whatever waits on it waiting for good, as the journey's question at the gate did);
  * doors: every place the defence reads a door off the map for the raiders' ways goes by whose door it is (a ruin's door
    of nobody's opens to anyone, raiders too; DefenseMath.DoorKind), never "any door is shut";
  * payments: every courier trip that takes goods and is paid for them by the gate records what it is paid with
    (CourierTrip.NotePay), so the share for what the stores no longer held goes back (CourierMath.PayBack);
  * Quiet Wonders: the places the areas show something on the map ask Quiet Wonders, and nothing of the game's own
    effects is called without asking it first.

Usage: python3 Tools/defence_trade_journeys_audit.py [--print keys|letters|doors|payments|fx] [--counts]
  (no flags: the counts and every list). Exits 1 when a key, a letter, a door reading, a payment or an effect is wrong.
"""
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
DIRS = ["Defense", "Trade", "Dealings", "Couriers", "Journeys"]
AREA = sorted(f for d in DIRS for f in glob.glob(os.path.join(SRC, d, "*.cs")))


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def rel(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


def code_only(text):
    """The code with comments blanked (string contents kept: the keys are in them)."""
    text = re.sub(r"/\*.*?\*/", lambda m: " " * len(m.group(0)), text, flags=re.S)
    return re.sub(r"(?m)^(\s*)///?.*$", lambda m: m.group(1), text)


def keyed():
    keys = set()
    for f in glob.glob(os.path.join(ROOT, "Languages", "English", "Keyed", "*.xml")):
        keys.update(re.findall(r"<(CC_[A-Za-z0-9_]+)>", read(f)))
    return keys


def block(text, start):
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


# ---------------------------------------------------------------- keys -------------------------------------------------

def literal_keys(keys):
    missing = []
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r'"(CC_[A-Za-z0-9_]+)"', text):
            key = m.group(1)
            if key.endswith("_") or key in keys:
                continue
            after = text[m.end():m.end() + 4].lstrip()
            if after.startswith("+"):
                continue  # a prefix built on ("CC_X" + kind)
            missing.append((rel(f), text.count("\n", 0, m.start()) + 1, key))
    return missing


# ---------------------------------------------------------------- letters ----------------------------------------------

def letters():
    """Every choice letter of the areas: (class, file, whether a right click can put it away while it waits)."""
    rows = []
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r"class\s+(\w+)\s*:\s*(RimfolkLetter|ChoiceLetter\w*)\b", text):
            body = block(text, m.end())
            dismiss = re.search(r"override\s+bool\s+CanDismissWithRightClick\s*=>\s*([^;]+);", body)
            kept = dismiss is not None and dismiss.group(1).strip() != "true"
            rows.append((m.group(1), rel(f), kept, dismiss.group(1).strip() if dismiss else "the game's default (true)"))
    return rows


# ---------------------------------------------------------------- doors ------------------------------------------------

def doors():
    """The survey's reading of a cell: a door goes by whose it is. Returns (ok, where, what)."""
    rows = []
    survey = code_only(read(os.path.join(SRC, "Defense", "DefenseSurvey.cs")))
    kind_at = block(survey, survey.find("public static byte KindAt("))
    rows.append((not re.search(r"IsDoor\)\s*return\s+DefenseMath\.Door\s*;", kind_at) and "DefenseMath.DoorKind(" in kind_at,
                 "Source/ColonyCouncil/Defense/DefenseSurvey.cs", "KindAt: a door goes by whose it is (DefenseMath.DoorKind)"))
    math = code_only(read(os.path.join(SRC, "Defense", "DefenseMath.cs")))
    rows.append(("public static byte DoorKind(bool owned, bool ours) => ours ? Door : owned ? Other : Open;" in math,
                 "Source/ColonyCouncil/Defense/DefenseMath.cs", "DoorKind: the colony's shut, another people's not theirs to hold, nobody's open"))
    lines = code_only(read(os.path.join(SRC, "Defense", "DefenseLines.cs")))
    rows.append(("d.Faction == Faction.OfPlayer" in block(lines, lines.find("public DefenseLine FromChoke(")),
                 "Source/ColonyCouncil/Defense/DefenseLines.cs", "a line made on a gap takes the colony's own door there as its gate"))
    facts = code_only(read(os.path.join(SRC, "Defense", "DefenseLineFacts.cs")))
    rows.append(("ed.def.IsDoor ? ed.Faction != null" in facts, "Source/ColonyCouncil/Defense/DefenseLineFacts.cs",
                 "a line's gap counts as closed by a door that isn't a ruin's of nobody's"))
    return rows


# ---------------------------------------------------------------- payments ---------------------------------------------

def payments():
    """Each entry point that pays for goods it takes records the payment. Returns (ok, method, why)."""
    text = code_only(read(os.path.join(SRC, "Couriers", "Couriers.cs")))
    rows = []
    for name in ["public static bool Exchange(", "public static CourierTrip CollectOrder(", "public static bool CollectThings("]:
        body = block(text, text.find(name))
        rows.append(("NotePay(pay)" in body, name.split("(")[0].split()[-1], "takes goods and brings their payment"))
    register = block(text, text.find("private static CourierTrip Register("))
    rows.append(("same.AddPay(t);" in register, "Register", "one visit for two: the payments add up (or, of two kinds, can't be shared out)"))
    tracker = code_only(read(os.path.join(SRC, "Couriers", "CourierTracker.cs")))
    settle = block(tracker, tracker.find("private void Settle(CourierTrip t, CourierEnd end)"))
    rows.append(("CourierMath.PayBack(t.payCount, t.amount, t.taken)" in settle and "PlayCarry.Take(map, null, t.payDef, back)" in settle,
                 "CourierTracker.Settle", "the payment for what the stores no longer held goes back with them"))
    trip = code_only(read(os.path.join(SRC, "Couriers", "CourierTrip.cs")))
    rows.append(('Scribe_Defs.Look(ref payDef, "payDef");' in trip and 'Scribe_Values.Look(ref payCount, "payCount");' in trip,
                 "CourierTrip.ExposeData", "the payment is saved with the trip"))
    return rows


# ---------------------------------------------------------------- Quiet Wonders ----------------------------------------

FX_PLACES = [
    ("Couriers/CourierTracker.cs", "if (n > 0) QWCouriers.SetDown(setDown);", "a porter's load set down by the mailbag"),
    ("Couriers/CourierTracker.cs", "QWCouriers.SetDown(placed);", "an event's visitor setting down what they carried in"),
    ("Journeys/JourneyRun.cs", "QWPeople.Farewell(p);", "a founding party seen off for good"),
    ("Journeys/JourneyRun.cs", "QWPeople.Parting(traveller, p);", "a journey's traveller seen off at the gate"),
    ("Integrations/QWPCamps.cs", "QWPMath.CourierCaravan(t.animal != null, mounts)", "porters walking in with a pack animal or on mounts (road dust)"),
]


def fx():
    rows = []
    for path, needle, what in FX_PLACES:
        text = read(os.path.join(SRC, path))
        rows.append((needle in text, path, what))
    # The game's own effects in the areas: none called without asking Quiet Wonders first (the areas showed none on the map
    # before but the planner's own clicks, which are sounds of the interface).
    for f in AREA:
        text = code_only(read(f))
        for m in re.finditer(r"FleckMaker\.\w+\(", text):
            line = text[text.rfind("\n", 0, m.start()) + 1:text.find("\n", m.start())]
            rows.append(("QW" in line or "QuietWonders" in line, rel(f), "the game's own effect asks Quiet Wonders first: " + line.strip()[:80]))
    return rows


# ---------------------------------------------------------------- out ---------------------------------------------------

def main(argv):
    what = None
    if "--print" in argv:
        i = argv.index("--print")
        what = argv[i + 1] if i + 1 < len(argv) else None
    counts_only = "--counts" in argv
    keys = keyed()
    missing = literal_keys(keys)
    lets = letters()
    door_rows = doors()
    pay_rows = payments()
    fx_rows = fx()
    bad = len(missing) + sum(1 for r in lets if not r[2]) + sum(1 for r in door_rows if not r[0]) + sum(1 for r in pay_rows if not r[0]) \
        + sum(1 for r in fx_rows if not r[0])
    print(f"Defence, trade, couriers and journeys: {len(AREA)} files")
    print(f"  keys missing: {len(missing)}")
    print(f"  choice letters: {len(lets)}, put away unanswered by a right click: {sum(1 for r in lets if not r[2])}")
    print(f"  door readings: {len(door_rows)}, wrong: {sum(1 for r in door_rows if not r[0])}")
    print(f"  payments: {len(pay_rows)}, wrong: {sum(1 for r in pay_rows if not r[0])}")
    print(f"  Quiet Wonders places: {len(fx_rows)}, wrong: {sum(1 for r in fx_rows if not r[0])}")
    if counts_only:
        return 1 if bad else 0
    if what in (None, "keys"):
        print("\n## Keys missing")
        for f, line, key in missing:
            print(f"  {f}:{line} {key}")
        if not missing:
            print("  none")
    if what in (None, "letters"):
        print("\n## Choice letters")
        for name, f, kept, how in lets:
            print(f"  {'ok ' if kept else 'BAD'} {name} ({f}): CanDismissWithRightClick => {how}")
    if what in (None, "doors"):
        print("\n## Doors on the raiders' ways")
        for ok, f, why in door_rows:
            print(f"  {'ok ' if ok else 'BAD'} {f}: {why}")
    if what in (None, "payments"):
        print("\n## Payments for goods taken")
        for ok, where, why in pay_rows:
            print(f"  {'ok ' if ok else 'BAD'} {where}: {why}")
    if what in (None, "fx"):
        print("\n## Quiet Wonders")
        for ok, f, why in fx_rows:
            print(f"  {'ok ' if ok else 'BAD'} {f}: {why}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
