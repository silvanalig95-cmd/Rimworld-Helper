#!/usr/bin/env python3
"""What reaches the player in a day and a season at the default pace (docs/review-storyteller-pace.md): the storyteller's
own events at the event density and threat density Rimfolk sets (Story/StoryPace.cs), Rimfolk's events drawn among them,
its questions, wishes and letters, the camps, the world events and the gods, split by kind.

The storyteller's part is worked out from its own parts: the classic storyteller's (Cassandra's, as Tools/Balance/
StorytellerSim.cs keeps them from the game's def) and the pool storyteller's (Randy's, as the game's def has them and four
of the player's storyteller mods copy them), each scaled as StoryPaceMath scales it (its defaults read from the source).
Rimfolk's own part is the balance simulator's (docs/balance-report.md, "Letters and messages per day", six colonists,
average play), with the systems it doesn't model (camps, world events, the gods' cards, the game's own letters that are
not the storyteller's) from their constants or the player's save. A season is fifteen days, a year sixty.

    python3 Tools/Balance/story_pace.py                        # the table (markdown)
    python3 Tools/Balance/story_pace.py --runs 400 --seed 3    # the busy and quiet days from more colony-years
    python3 -I Tools/Balance/story_pace.py --save PATH.rws     # also what a save's last days brought, by kind

A save is read as text only (its events record and its letters), never run. Printed, nothing written.
"""

import math
import os
import random
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
YEAR, SEASON = 60.0, 15.0


def read(rel):
    with open(os.path.join(ROOT, rel), encoding="utf-8") as f:
        return f.read()


def const(text, pattern, what):
    m = re.search(pattern, text)
    if not m:
        raise SystemExit("story_pace.py: no " + what)
    return float(m.group(1))


PACE = read("Source/ColonyCouncil/Story/StoryPaceMath.cs")
EV = const(PACE, r"EventsDefault = ([\d.]+)f", "EventsDefault")
TH = const(PACE, r"ThreatsDefault = ([\d.]+)f", "ThreatsDefault")
HAPP = read("Source/ColonyCouncil/Happenings/Happenings.cs")
MISC_SHARE = const(HAPP, r"ThreatSmall \? [\d.]+f : ([\d.]+)f;", "Rimfolk's share of the everyday pool")
GAP_HOURS = const(read("Source/ColonyCouncil/Lean/LetterGap.cs"), r"public const int Hours = (\d+);", "the questions' gap")
SET = read("Source/ColonyCouncil/CouncilSettings.cs")
SITUATION_DAYS = const(SET, r"public float daysBetweenWorldSituations = ([\d.]+)f;", "days between world events")
CAMPS = read("Source/ColonyCouncil/Camps/CampCrowdMath.cs")
CAMP_CHANCE = const(CAMPS, r"default: return ([\d.]+)f;\s*}\s*}\s*/// <summary>Days of rest", "the camps' daily chance")
CAMP_REST = const(CAMPS, r"case CampCrowd.Crowded: return 1f;\s*default: return ([\d.]+)f;", "the camps' rest")
RATES = read("Tools/Balance/Rates.cs")
CAMP_LETTERS = const(RATES, r"CampLettersPerDay = ([\d.]+)f", "the camps' letters a day")


# ---------------- The storyteller's own parts ----------------

def classic_parts():
    """Cassandra's parts as StorytellerSim.cs keeps them (its Classic block)."""
    sim = read("Tools/Balance/StorytellerSim.cs")
    block = re.search(r'Classic = @"<comps>(.*?)</comps>";', sim, re.S).group(1)
    parts = []
    for li in re.findall(r"<li Class='StorytellerCompProperties_(\w+)'>(.*?)</li>\s*(?=<li Class|$)", block, re.S):
        kind, body = li
        get = lambda tag: (re.search("<" + tag + ">(.*?)</" + tag + ">", body) or [None, None])[1]
        parts.append({"kind": kind, "category": get("category"), "incident": get("incident"), "on": get("onDays"), "off": get("offDays"),
                      "range": get("numIncidentsRange"), "mtb": get("mtbDays"), "perYear": get("baseIncidentsPerYear"), "spacing": get("minSpacingDays")})
    return parts


def mean_range(r):
    a, _, b = (r or "0").partition("~")
    return (float(a) + float(b or a)) / 2.0


def classic_year(ev, th, small_accept):
    """A settled year's events from the classic storyteller's parts, scaled as StoryPace scales them."""
    out = {}

    def add(k, v):
        out[k] = out.get(k, 0.0) + v

    for p in classic_parts():
        threat = p["category"] in ("ThreatBig", "ThreatSmall")
        f = th if threat else ev
        if p["kind"] in ("OnOffCycle", "RandomQuest"):
            cycle = float(p["on"]) + float(p["off"] or 0)
            n = YEAR / cycle * mean_range(p["range"]) * f
            if p["category"] == "ThreatSmall":
                n *= small_accept
            key = {"ThreatBig": "big threats", "ThreatSmall": "small threats", "GiveQuest": "quests"}.get(p["category"]) or (p["incident"] == "OrbitalTraderArrival" and "orbital traders") or "other"
            add(key, n)
        elif p["kind"] == "CategoryMTB":
            add("everyday events (the game's misc pool)", YEAR / (float(p["mtb"]) / f))
        elif p["kind"] == "Disease":
            add("sickness", YEAR / 60.0)
        elif p["kind"] == "FactionInteraction":
            key = {"TraderCaravanArrival": "traders", "VisitorGroup": "visitors", "TravelerGroup": "travellers"}.get(p["incident"], "other")
            add(key, float(p["perYear"]) * f)
    return out


# Randy's home pool, as the game's def has it (and VSE Freya, VFE Medieval's Maynard, VFE Pirates' Casper and VFE Empire's
# evil Empress copy it in the player's mods): about every 1.35 days a draw, by these weights.
RANDY_MTB = 1.35
RANDY = {"Misc": 3.5, "ThreatBig": 1.4, "OrbitalVisitor": 1.1, "FactionArrival": 2.4, "ThreatSmall": 0.6, "ShipChunkDrop": 0.22}
RANDY_QUESTS = (10.0, 1.0)  # its home quest slot: one about every ten days


def clamp(f):
    return 1.0 if f != f else max(0.5, min(2.0, f))


def mixed_mtb(own, share, ev, th):
    rate = share * clamp(th) + (1 - share) * clamp(ev)
    return own / rate


def randy_year(ev, th):
    threat = sum(w for c, w in RANDY.items() if c.startswith("Threat"))
    share = threat / sum(RANDY.values())
    mtb = mixed_mtb(RANDY_MTB, share, ev, th)
    weights = {c: w * (th if c.startswith("Threat") else ev) for c, w in RANDY.items()}
    total = sum(weights.values())
    draws = YEAR / mtb
    names = {"Misc": "everyday events (the game's misc pool)", "ThreatBig": "big threats", "ThreatSmall": "small threats",
             "OrbitalVisitor": "orbital traders", "FactionArrival": "traders, visitors and travellers", "ShipChunkDrop": "ship parts"}
    out = {names[c]: draws * w / total for c, w in weights.items()}
    out["quests"] = YEAR / RANDY_QUESTS[0] * RANDY_QUESTS[1] * ev
    out["sickness"] = YEAR / 60.0
    return out


# ---------------- Rimfolk's own ----------------

def rimfolk_modelled():
    """The balance simulator's day (docs/balance-report.md): questions, wishes voiced, letters, messages, news lines."""
    rep = read("docs/balance-report.md")
    m = re.search(r"\*\*6 colonists, average play\*\*: ([\d.]+) questions, ([\d.]+) wishes voiced, ([\d.]+) letters, ([\d.]+) messages and ([\d.]+) news lines a day", rep)
    if not m:
        raise SystemExit("story_pace.py: the balance report has no average day")
    q, w, l, msg, news = (float(x) for x in m.groups())
    return {"questions": q, "wishes": w, "letters": l, "messages": msg, "news": news}


# Letters that are neither the storyteller's draw nor Rimfolk's: the game's own (someone joins, an inspiration, a title, a
# psylink, a death, a surgery gone wrong, a prisoner's will) a day, as the player's save had them (days 9 to 26).
GAME_OTHER = 0.74
# The evening's colony news as a letter: on a day with something that matters only (the player's save: 3 in 17.5 days).
EVENING = 0.17
# The gods' cards the colony sees (the player's save: 1 in 25 days; the gods' own pace, docs/review-gods-pace.md).
GOD_CARDS = 0.05


def camps_a_day():
    """Camps at the usual level: one tries each day at the daily chance after its rest, stays three to seven days, and its
    letters and questions come at the simulator's rate while it stays."""
    wait = CAMP_REST + 1.0 / CAMP_CHANCE
    stay = 5.0
    per_year = YEAR / (wait + stay)
    return per_year, per_year * stay * CAMP_LETTERS / YEAR


def situations_a_day():
    """World events: one about every so many days (the setting), each a letter as it starts and one as it ends, a question
    in about half."""
    per_year = YEAR / SITUATION_DAYS
    return per_year, per_year * 2.5 / YEAR


# ---------------- Busy and quiet days ----------------

def busy_days(game_letters, rimfolk_letters, rimfolk_questions, runs, seed, fight_gate):
    """Colony-years day by day: Cassandra's threat cycle (4.6 days on, 6 off, one or two big threats and a small share),
    a fight on the map for half a day after a big threat and a quarter after a small one, the rest as streams at their
    rates. Rimfolk's questions that can wait keep the gap from each other; with the fight gate they wait out a fight too.
    The share of days with no letter, with five or more, and Rimfolk's questions asked during a fight."""
    rng = random.Random(seed)
    hours = int(YEAR * 24)
    quiet = busy = days = 0
    q_total = q_in_fight = 0
    runs_quiet = []
    for _ in range(runs):
        fight = [False] * hours
        letters = [0] * int(YEAR)
        cycle = 10.6
        t = rng.uniform(0, cycle)
        while t < YEAR:
            n = 1 + (rng.random() < 0.5)
            for _ in range(n):
                at = t + rng.uniform(0, 4.6)
                if at < YEAR:
                    letters[int(at)] += 1
                    for h in range(int(at * 24), min(hours, int(at * 24) + 12)):
                        fight[h] = True
            if rng.random() < 0.45:
                at = t + rng.uniform(0, 4.6)
                if at < YEAR:
                    letters[int(at)] += 1
                    for h in range(int(at * 24), min(hours, int(at * 24) + 6)):
                        fight[h] = True
            t += cycle
        other = game_letters + rimfolk_letters
        for h in range(hours):
            if rng.random() < other / 24.0:
                letters[h // 24] += 1
        # A question comes due at its rate; one due waits for the gap (and with the gate, a fight) and comes the first hour
        # it may; two at most wait at once (a third's moment passes).
        last_q = -999
        due = 0
        for h in range(hours):
            if rng.random() < rimfolk_questions / 24.0:
                due = min(2, due + 1)
            if due == 0 or h - last_q < GAP_HOURS or (fight_gate and fight[h]):
                continue
            due -= 1
            last_q = h
            letters[h // 24] += 1
            q_total += 1
            q_in_fight += fight[h]
        run_quiet, longest = 0, 0
        for c in letters:
            days += 1
            quiet += c == 0
            busy += c >= 5
            run_quiet = run_quiet + 1 if c <= 1 else 0
            longest = max(longest, run_quiet)
        runs_quiet.append(longest)
    runs_quiet.sort()
    return {"quiet": quiet / days, "busy": busy / days, "in fight": q_in_fight / max(1, q_total), "questions": q_total / days,
            "longest quiet": runs_quiet[len(runs_quiet) // 2]}


# ---------------- A save, read as text ----------------

def save_days(path):
    """A save's events record and its letters (the History tab's archive), counted by kind over the days they cover."""
    with open(path, "rb") as f:
        data = f.read().decode("utf-8", "replace")
    now = int(re.search(r"<ticksGame>(\d+)</ticksGame>", data).group(1))
    i = data.find("<archive>")
    seg = data[i:data.find("</archive>", i)]
    rows = []
    for cls, body in re.findall(r'<li Class="([^"]+)">(.*?)</li>\s*(?=<li Class=|</archivables>)', seg, re.S):
        if cls == "Message":
            continue
        t = re.search(r"<arrivalTick>(-?\d+)</arrivalTick>", body)
        d = re.search(r"<def>(.*?)</def>", body)
        lab = re.search(r"<label>(.*?)</label>", body, re.S)
        rows.append((int(t.group(1)) if t else -1, cls, d.group(1) if d else "", lab.group(1) if lab else ""))
    rows = [r for r in rows if r[0] >= 0]
    if not rows:
        return None
    start = min(r[0] for r in rows)
    span = (now - start) / 60000.0

    def kind(cls, d, lab):
        if "Dilemma" in cls or "Election" in cls or "Situation" in cls or "Happening" in cls:
            return "Rimfolk: questions"
        if "WhatsNew" in cls:
            return "Rimfolk: the update letter"
        if "News" in cls or d == "Council_WorldNews":
            return "Rimfolk: the evening's news and world news"
        if "GodLetter" in cls:
            return "Rimfolk: the gods' cards"
        if d == "NewQuest":
            return "quests (the game's and mods')"
        if d in ("ThreatBig", "ThreatSmall"):
            return "the storyteller's threats"
        if "wish:" in lab:
            return "Rimfolk: wishes"
        if lab.startswith("Decree:"):
            return "Rimfolk: decrees declared"
        return "other letters (the game's, mods' and Rimfolk's that only tell)"

    counts = {}
    for _, cls, d, lab in rows:
        k = kind(cls, d, lab)
        counts[k] = counts.get(k, 0) + 1
    return span, start / 60000.0, counts, len(rows)


# ---------------- The table ----------------

def main(argv):
    runs, seed, save = 200, 1, None
    for i, a in enumerate(argv):
        if a == "--runs":
            runs = int(argv[i + 1])
        elif a == "--seed":
            seed = int(argv[i + 1])
        elif a == "--save":
            save = argv[i + 1]
    print(f"# What reaches the player at the default pace (events x{EV:g}, threats x{TH:g})\n")
    for name, year_at in (("Cassandra (the classic)", lambda ev, th: classic_year(ev, th, 0.8)), ("Randy (one pool)", randy_year)):
        base, now = year_at(1.0, 1.0), year_at(EV, TH)
        print(f"## The storyteller's own: {name}\n")
        print("| Kind | As the game has it, a day | At the default pace, a day | A season | A year |")
        print("|---|---|---|---|---|")
        for k in sorted(now):
            print(f"| {k} | {base[k] / YEAR:.3f} | {now[k] / YEAR:.3f} | {now[k] / YEAR * SEASON:.1f} | {now[k]:.1f} |")
        print(f"| **all** | {sum(base.values()) / YEAR:.2f} | {sum(now.values()) / YEAR:.2f} | {sum(now.values()) / YEAR * SEASON:.1f} | {sum(now.values()):.0f} |\n")

    cas = classic_year(EV, TH, 0.8)
    misc = cas["everyday events (the game's misc pool)"] / YEAR
    rim_events = misc * MISC_SHARE
    m = rimfolk_modelled()
    camps_year, camps_day = camps_a_day()
    sit_year, sit_day = situations_a_day()
    # The storyteller's letters besides its threats (the busy days' threats come by its cycle).
    game_letters = (cas["traders"] + cas["visitors"] + cas["quests"] + cas["sickness"]) / YEAR + (misc - rim_events)
    rows = [
        ("The storyteller's threats", (cas["big threats"] + cas["small threats"]) / YEAR, "its parts"),
        ("The storyteller's everyday events, traders and visitors (letters)", (cas["traders"] + cas["visitors"] + cas["sickness"]) / YEAR + misc - rim_events, "its parts, less Rimfolk's share of the misc pool"),
        ("Quests offered", cas["quests"] / YEAR, "its quest slot"),
        ("Rimfolk's events, drawn in the storyteller's everyday pool (at most)", rim_events, f"at most {MISC_SHARE:.0%} of it"),
        ("The council's questions (every kind)", m["questions"], "balance simulator"),
        ("Wishes voiced (letters)", m["wishes"], "balance simulator"),
        ("Rimfolk's letters that only tell", m["letters"], "balance simulator"),
        ("The evening's colony news (a letter on a day that matters)", EVENING, "the player's save"),
        ("Camps' letters and questions", camps_day, f"{camps_year:.1f} camps a year"),
        ("World events' letters and questions", sit_day, f"{sit_year:.1f} a year"),
        ("The gods' cards", GOD_CARDS, "the player's save, the gods' pace"),
        ("The game's own other letters (joins, inspirations, titles, deaths)", GAME_OTHER, "the player's save"),
    ]
    total = sum(r[1] for r in rows)
    rim = sum(r[1] for r in rows[3:11])
    print("## Every letter, the base game and Rimfolk at the defaults (Cassandra, six colonists, average play)\n")
    print("| Kind | A day | A season | From |")
    print("|---|---|---|---|")
    for k, v, src in rows:
        print(f"| {k} | {v:.2f} | {v * SEASON:.1f} | {src} |")
    print(f"| **All letters** | **{total:.2f}** | **{total * SEASON:.0f}** | |")
    print(f"| of them Rimfolk's | {rim:.2f} | {rim * SEASON:.0f} | {rim / total:.0%} |")
    print(f"| Messages (Rimfolk's; the game's travellers and orbital traders besides) | {m['messages']:.2f} + {(cas['travellers'] + cas['orbital traders']) / YEAR:.2f} | | |")
    print(f"| Lines in the evening's news | {m['news']:.2f} | {m['news'] * SEASON:.0f} | balance simulator |\n")

    rimfolk_tell = rim - m["questions"]
    before = busy_days(game_letters + GAME_OTHER, rimfolk_tell, m["questions"], runs, seed, False)
    after = busy_days(game_letters + GAME_OTHER, rimfolk_tell, m["questions"], runs, seed, True)
    print(f"## Busy and quiet days ({runs} colony-years, Cassandra's threat cycle, a fight half a day after each big threat)\n")
    print("| | Before | After (questions wait out a fight) |")
    print("|---|---|---|")
    print(f"| Days with no letter | {before['quiet']:.0%} | {after['quiet']:.0%} |")
    print(f"| Days with five letters or more | {before['busy']:.1%} | {after['busy']:.1%} |")
    print(f"| Longest run of days with one letter or none (median year) | {before['longest quiet']} | {after['longest quiet']} |")
    print(f"| Rimfolk's questions a day | {before['questions']:.2f} | {after['questions']:.2f} |")
    print(f"| of them asked while a fight is on | {before['in fight']:.1%} | {after['in fight']:.1%} |\n")

    if save:
        got = save_days(save)
        if got:
            span, start, counts, n = got
            print(f"## The save: {n} letters from day {start + 1:.0f} to now ({span:.1f} days)\n")
            print("| Kind | Letters | A day |")
            print("|---|---|---|")
            for k in sorted(counts, key=lambda x: -counts[x]):
                print(f"| {k} | {counts[k]} | {counts[k] / span:.2f} |")
            print(f"| **All** | {n} | {n / span:.2f} |\n")


if __name__ == "__main__":
    main(sys.argv[1:])
