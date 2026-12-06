#!/usr/bin/env python3
"""
The events' subjects (the times, part 1: docs/the-times-proposals.md, A1): every event's subjects and stage, as
Defs/EventSubjectDefs list them for the times (Source/ColonyCouncil/Story/Times/EventSubjects.cs), checked and counted.

Reads every ColonyCouncil.EventSubjectsDef in Defs, the subjects and stages EventSubjects.cs allows (its All and Stages),
Rimfolk's own IncidentDefs (every one in Defs that is not abstract), and the incidents of the game, the DLCs and the
player's enabled mods (the active IncidentDef rows of docs/player-mods/defs.tsv.gz, which hold the game's own too).

A fault (--check exits 1) is:
  * a Rimfolk event, or an incident of the game, a DLC or an enabled mod, with no subject and not in NO_SUBJECT;
  * an entry with no subject, a subject twice, or a subject or stage that is not one of EventSubjects.cs's lists;
  * an incident name that is in neither Rimfolk's Defs nor the game's, a DLC's or an enabled mod's incidents;
  * the same incident listed twice (in one def or across them), or two EventSubjectsDefs of one name;
  * a NO_SUBJECT name that is listed after all, or that no longer exists.

Usage: python3 Tools/subjects_check.py [--check] [--list SUBJECT] [--none]
  (no flags: the counts per subject and stage, and per source; --check: also exit 1 on a fault; --list SUBJECT: the
  events of one subject with their stage and source; --none: the events left without a subject on purpose, with why)
"""
import csv
import glob
import gzip
import os
import re
import sys
import xml.etree.ElementTree as ET
from collections import Counter, OrderedDict, defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CODE = os.path.join(ROOT, "Source", "ColonyCouncil", "Story", "Times", "EventSubjects.cs")
CATALOGUE = os.path.join(ROOT, "docs", "player-mods", "defs.tsv.gz")
SELF = "silvanalig.colonycouncil"

# The game's and the DLCs' packages, by the name the counts give them.
GAME = OrderedDict([("ludeon.rimworld", "game"), ("ludeon.rimworld.royalty", "Royalty"), ("ludeon.rimworld.ideology", "Ideology"),
                    ("ludeon.rimworld.biotech", "Biotech"), ("ludeon.rimworld.anomaly", "Anomaly"), ("ludeon.rimworld.odyssey", "Odyssey")])

# Events left without a subject on purpose, with why. They keep their usual weight in every time; the colonists' own
# lives are what a quiet time (docs/the-times-proposals.md, B11) is made of.
NO_SUBJECT = {
    # Rimfolk's: the colonists' own lives at home, asked of the council or met in the day's work.
    "Council_Evt_FortuneScare": "a colonist's close call at home (the colonists' own lives)",
    "Rimfolk_Evt_QuarrelAtSupper": "two colonists at odds at supper (the colonists' own lives)",
    "Rimfolk_Evt_NewcomerAtEdge": "a newcomer who still eats alone (the colonists' own lives)",
    "Rimfolk_Evt_FirstPiece": "a student's first good piece at the bench (the colonists' own lives)",
    "Rimfolk_Evt_WishWaiting": "a colonist's wish left unanswered by the council (the colonists' own lives)",
    "Rimfolk_Evt_GroupEveningOff": "a group asks for an evening together (the colonists' own lives)",
    "Rimfolk_Evt_ChildsQuestion": "a child asks why the colony keeps a custom (the colonists' own lives)",
    "Rimfolk_Evt_PromiseSore": "a promise of the council's not kept (the colonists' own lives)",
    "Rimfolk_Evt_R3FieldDinner": "dinner carried out to the field workers (the colonists' own lives)",
    "Rimfolk_Evt_R4EWashingDay": "a washing day by the water (the colonists' own lives)",
    "Rimfolk_Evt_R11C_StoresFull": "the stores full, things lying about (the colonists' own lives)",
    "Rimfolk_Evt_R12G_DrinkRule": "a colonist too drunk to work, a rule asked for (the colonists' own lives)",
    "Rimfolk_Evt_R14_Hangover": "a colonist's hangover (the colonists' own lives)",
    "Rimfolk_Evt_R14_FeastDrink": "drink short for the colony's own feast day (the colonists' own lives)",
    "Rimfolk_Evt_R14_NightCup": "a colonist going to bed drunk (the colonists' own lives)",
    # The game's: no subject of its own, or never drawn at random.
    "GiveQuest_Random": "the storyteller's random quest: its subject is the quest it picks, not the incident's",
    "GiveQuest_EndGame_ShipEscape": "the ship's end-game quest, given once by its own conditions",
    "GiveQuest_EndGame_RoyalAscent": "Royalty's end-game quest, given once by its own conditions",
    "GiveQuest_EndGame_ArchonexusVictory": "Ideology's end-game quest, given once by its own conditions",
    "ShortCircuit": "an accident of the colony's own wiring",
    # The player's mods'.
    "VFEE_GiveQuest_EndGame_Stellarch": "Vanilla Factions Expanded - Empire's end-game quest, given once by its own conditions",
    "TransformerExplosion": "Rimatomics: an accident of the colony's own wiring, like the game's short circuit",
    "notNothing": "Rimatomics: an incident of the mod's own workings, by its name",
    "TraitChange": "People Can Change: a colonist's character changes (the colonists' own lives)",
    "TraitRemove": "People Can Change: a colonist's character changes (the colonists' own lives)",
    "VSIE_OneNightStand": "Vanilla Social Interactions Expanded: two colonists' night (the colonists' own lives)",
}


def text_of(el):
    return "" if el is None or el.text is None else el.text.strip()


def allowed():
    """The subjects and stages EventSubjects.cs allows (its All and Stages arrays)."""
    with open(CODE, encoding="utf-8-sig") as fh:
        s = fh.read()
    def arr(name):
        m = re.search(r"\b" + name + r"\s*=\s*\{([^}]*)\}", s)
        return re.findall(r'"(\w+)"', m.group(1)) if m else []
    return arr("All"), arr("Stages")


def rimfolk_events():
    """Rimfolk's IncidentDefs: name -> (file, group, base chance)."""
    out = OrderedDict()
    for path in sorted(glob.glob(os.path.join(ROOT, "Defs", "**", "*.xml"), recursive=True)):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        for d in root:
            if d.tag != "IncidentDef" or d.get("Abstract") == "True":
                continue
            dn = text_of(d.find("defName"))
            if not dn:
                continue
            ext = next((x for x in d.findall("modExtensions/li") if (x.get("Class") or "").split(".")[-1] == "HappeningExtension"), None)
            group = text_of(ext.find("group")) or "Visitors" if ext is not None else "ailment"
            try:
                bc = float(text_of(d.find("baseChance")) or 0)
            except ValueError:
                bc = 0.0
            out[dn] = (os.path.relpath(path, ROOT), group, bc)
    return out


def catalogue_incidents():
    """The active incidents of the game, the DLCs and the player's mods: name -> set of packages."""
    out = defaultdict(set)
    with gzip.open(CATALOGUE, "rt", encoding="utf-8") as f:
        r = csv.reader(f, delimiter="\t")
        next(r)
        for t, dn, mod, active in r:
            if t == "IncidentDef" and active == "yes" and mod != SELF:
                out[dn].add(mod)
    return out


def read_lists():
    """Every EventSubjectsDef's entries: [(def, incident, [subjects], stage, file)], and the defs' names."""
    entries, defnames = [], []
    for path in sorted(glob.glob(os.path.join(ROOT, "Defs", "**", "*.xml"), recursive=True)):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        for d in root:
            if d.tag.split(".")[-1] != "EventSubjectsDef":
                continue
            dn = text_of(d.find("defName"))
            defnames.append(dn)
            for li in d.findall("events/li"):
                subj = [text_of(s) for s in li.findall("subjects/li")]
                stage = text_of(li.find("stage")) or "any"
                entries.append((dn, text_of(li.find("incident")), subj, stage, os.path.relpath(path, ROOT)))
    return entries, defnames


def source_of(name, rim, cat):
    if name in rim:
        return "Rimfolk"
    mods = cat.get(name, set())
    for pkg in GAME:
        if pkg in mods:
            return GAME[pkg]
    return "mods" if mods else "unknown"


def measure():
    subjects, stages = allowed()
    rim = rimfolk_events()
    cat = catalogue_incidents()
    entries, defnames = read_lists()
    faults = []
    if not subjects or not stages:
        faults.append("EventSubjects.cs: its All or Stages list could not be read")
    for dn, n in Counter(defnames).items():
        if n > 1:
            faults.append("two EventSubjectsDefs named %s" % dn)
    listed = {}
    for dn, name, subj, stage, path in entries:
        where = "%s (%s)" % (name or "an entry with no incident", dn)
        if not name:
            faults.append(where + ": no incident named")
            continue
        if name in listed:
            faults.append("%s: listed twice (also in %s)" % (where, listed[name][0]))
            continue
        listed[name] = (dn, subj, stage)
        if not subj:
            faults.append(where + ": no subject (leave it out of the lists, or name it in NO_SUBJECT)")
        if len(set(subj)) != len(subj):
            faults.append(where + ": a subject twice")
        for s in subj:
            if s not in subjects:
                faults.append("%s: subject %s is not one of EventSubjects.All" % (where, s))
        if stage not in stages:
            faults.append("%s: stage %s is not one of EventSubjects.Stages" % (where, stage))
        if name not in rim and name not in cat:
            faults.append(where + ": no such incident in Rimfolk, the game, the DLCs or the player's enabled mods")
    # Every event has a subject, or is left without one on purpose.
    every = OrderedDict((n, source_of(n, rim, cat)) for n in list(rim) + sorted(cat))
    missing = [(n, src) for n, src in every.items() if n not in listed and n not in NO_SUBJECT]
    for n, src in missing:
        faults.append("%s (%s): no subject" % (n, src))
    for n in NO_SUBJECT:
        if n in listed:
            faults.append("%s: in NO_SUBJECT but listed in %s" % (n, listed[n][0]))
        elif n not in every:
            faults.append("%s: in NO_SUBJECT but no such incident any more" % n)
    return {"subjects": subjects, "stages": stages, "rim": rim, "cat": cat, "entries": entries, "listed": listed,
            "every": every, "faults": faults}


def tables(res):
    subjects, stages, listed, every, rim = res["subjects"], res["stages"], res["listed"], res["every"], res["rim"]
    L = []
    tagged = {n: v for n, v in listed.items() if n in every}
    L.append("Events: %d (Rimfolk %d, the game and the DLCs %d, the player's enabled mods %d); with a subject %d; left without on purpose %d."
             % (len(every), sum(1 for s in every.values() if s == "Rimfolk"), sum(1 for s in every.values() if s in GAME.values()),
                sum(1 for s in every.values() if s == "mods"), len(tagged), sum(1 for n in NO_SUBJECT if n in every)))
    chain = sum(1 for n in tagged if n in rim and rim[n][2] <= 0)
    L.append("Rimfolk's events that only come through a chain or their own frame (no base chance), tagged as stages: %d." % chain)
    nsub = Counter(len(v[1]) for v in tagged.values())
    L.append("Subjects per event: " + ", ".join("%d: %d" % (k, nsub[k]) for k in sorted(nsub)) + ".")
    L.append("")
    # Per subject and stage.
    L.append("| Subject | " + " | ".join(stages) + " | all |")
    L.append("|---|" + "---:|" * (len(stages) + 1))
    grid = Counter((s, v[2]) for v in tagged.values() for s in v[1])
    for s in subjects:
        L.append("| %s | %s | %d |" % (s, " | ".join(str(grid[(s, st)]) for st in stages), sum(grid[(s, st)] for st in stages)))
    st_all = Counter(v[2] for v in tagged.values())
    L.append("| (events) | %s | %d |" % (" | ".join(str(st_all[st]) for st in stages), len(tagged)))
    L.append("")
    # Per source.
    order = ["Rimfolk"] + list(GAME.values()) + ["mods"]
    L.append("| Source | events | tagged | none | " + " | ".join(subjects) + " |")
    L.append("|---|---:|---:|---:|" + "---:|" * len(subjects))
    for src in order:
        names = [n for n, s in every.items() if s == src]
        if not names:
            continue
        sc = Counter(s for n in names if n in tagged for s in tagged[n][1])
        L.append("| %s | %d | %d | %d | %s |" % (src, len(names), sum(1 for n in names if n in tagged), sum(1 for n in names if n in NO_SUBJECT),
                                                " | ".join(str(sc[s]) for s in subjects)))
    # Rimfolk's by group.
    L.append("")
    groups = Counter(rim[n][1] for n in rim if n in tagged)
    L.append("Rimfolk's tagged events by group: " + ", ".join("%s %d" % kv for kv in groups.most_common()) + ".")
    return L


def main():
    args = sys.argv[1:]
    res = measure()
    for line in tables(res):
        print(line)
    if "--list" in args:
        want = args[args.index("--list") + 1]
        print("")
        for n, (dn, subj, stage) in sorted(res["listed"].items(), key=lambda kv: (kv[1][2], kv[0])):
            if want in subj:
                print("%-6s %-55s %-22s %s" % (stage, n, ",".join(subj), res["every"].get(n, "?")))
    if "--none" in args:
        print("")
        for n, why in NO_SUBJECT.items():
            print("%-40s %-8s %s" % (n, res["every"].get(n, "-"), why))
    print("")
    print("Faults: %d" % len(res["faults"]))
    for f in res["faults"]:
        print("  " + f)
    if "--check" in args and res["faults"]:
        sys.exit(1)


if __name__ == "__main__":
    main()
