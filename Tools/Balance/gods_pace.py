#!/usr/bin/env python3
"""How often the gods come, with a reason and without (the player, 2 December 2026: "review how frequent gods event and
occurences are. they should not always be too common by default ... it should not just be completely random").

Reads the gods' pace from the mod's own pure rules (OwnHappeningsMath and its partials' PaceOf tables, the follow chances,
GodsOnMapMath, GodWorldMath, WorshipMath, GodPaceMath and GodWillMath's constants, all read from Source/ColonyCouncil) and
plays each source of the gods' own doings over colony-years of sixty days at one home, day by day, before (the code as it
was: no will on any chance) and after (each chance times GodWillMath.Will, ported below from Gods/GodWillMath.cs). The
reasons each source waits for (a frosty morning, a fight, a favour moved, a deed by night) come at the estimated shares
printed with the table; the colonists' own acts toward the gods (prayers, offerings, festivals, vows, rites, the saints'
places, the marks visited, talk of the gods) are the colony's doing and are not counted.

    python3 Tools/Balance/gods_pace.py                 # the table (markdown), before and after
    python3 Tools/Balance/gods_pace.py --runs 40 --years 10 --seed 7

Printed, nothing written. docs/review-gods-pace.md keeps a copy of the table.
"""

import math
import os
import random
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
YEAR = 60


def read(rel):
    with open(os.path.join(SRC, rel), encoding="utf-8") as f:
        return f.read()


def const(text, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f?\b", text)
    if not m:
        raise SystemExit("gods_pace.py: no constant " + name)
    return float(m.group(1))


PACE = read("Gods/GodPaceMath.cs")
WILL = read("Gods/GodWillMath.cs")
ONMAP = read("Gods/OnMap/GodsOnMapMath.cs")
WORLD = read("Gods/World/GodWorldMath.cs")
WORSHIP = read("Gods/Worship/WorshipMath.cs")

RAMP_FROM = const(PACE, "RampFrom")
ON = {k: const(ONMAP, k) for k in ["EarliestDay", "AnyGapDays", "StrangerGapDays", "AnimalGapDays", "DailyChance", "RisingGapDays", "RisingChance",
                                   "WeatherGapDays", "WeatherRampDays", "BodilessGap", "BodilessChance", "ReturnGapDays", "ReturnRampDays", "DeepGapDays",
                                   "DeepRampDays", "DeepChanceAnHour"]}
STRONG = const(PACE, "StrongFactor")

# ---------------- GodWillMath, ported (constants read from the source) ----------------

W = {k: const(WILL, k) for k in ["Base", "Most", "CallPull", "InterestPull", "TemperPull", "DeedCall", "SecondDeedCall", "ActCall", "QuarrelCall",
                                  "BelieverFrom", "BelieverFull", "BelieversScale", "PlaceShare", "OfferingShare", "PrayerShare", "KnownShare",
                                  "FaithShare", "IndifferentWithin", "StrongFrom"]}


def c01(v):
    return 0.0 if v != v else max(0.0, min(1.0, v))


def will(call, interest, temper):
    r = 1 - (1 - W["CallPull"] * c01(call)) * (1 - W["InterestPull"] * c01(interest)) * (1 - W["TemperPull"] * c01(temper))
    return W["Base"] + (W["Most"] - W["Base"]) * r


def call_of(stir, deeds, second, acts, quarrel):
    left = (1 - c01(stir)) * (1 - W["DeedCall"]) ** deeds * (1 - W["SecondDeedCall"]) ** second * (1 - W["ActCall"]) ** acts
    if quarrel:
        left *= 1 - W["QuarrelCall"]
    return c01(1 - left)


def interest_of(believers, places, offerings, prayers, known, faith):
    left = math.exp(-max(0.0, believers) / W["BelieversScale"])
    if places > 0:
        left *= 1 - W["PlaceShare"]
    left *= (1 - W["OfferingShare"]) ** min(3, offerings) * (1 - W["PrayerShare"]) ** min(3, prayers)
    if known:
        left *= 1 - W["KnownShare"]
    if faith:
        left *= 1 - W["FaithShare"]
    return c01(1 - left)


def temper_of(standing):
    return c01((abs(standing) - W["IndifferentWithin"]) / (W["StrongFrom"] - W["IndifferentWithin"]))


# Whose will: four gods as the map stands toward them (the believers' sum is GodWillMath.Believer summed: one devoted
# is 1, one who leans halfway 0.5; a prayer lately, the colony's faith holding it).
SCENES = [
    ("before", "Before (the code as it was: no will)", None),
    ("quiet", "No reason (nobody here minds it, nothing calls it, indifferent)", will(0, 0, 0)),
    ("heard", "Heard of only (in the book, nobody here holds it)", will(0, interest_of(0, 0, 0, 0, True, False), 0)),
    ("held", "The colony's god (its faith, a devoted and a leaner, a prayer lately, a little favour)",
     will(0, interest_of(1.5, 0, 0, 1, True, True), temper_of(20))),
    ("called", "Called (its stir, a deed in its domain, something the colony did, a place, believers, a strong temper)",
     will(call_of(0.8, 1, 0, 1, False), interest_of(1.5, 1, 1, 1, True, True), temper_of(50))),
]

# ---------------- The pace, ported ----------------


def ramp(since, gap, rampdays):
    if since < gap:
        return 0.0
    if rampdays <= 0:
        return 1.0
    return RAMP_FROM + (1 - RAMP_FROM) * c01((since - gap) / rampdays)


def day_chance(since, gap, mean, rampdays):
    if mean <= 0:
        return 0.0
    r = ramp(since, gap, rampdays)
    return 0.0 if r <= 0 else 1 - math.exp(-r / mean)


def weight(trigger):
    return STRONG if trigger == 2 else 1.0 if trigger == 1 else 0.0


# ---------------- The own happenings: their pace tables and how each is called ----------------

OWN = {}
for rel in ["Gods/OnMap/OwnHappeningsMath.cs", "Gods/OnMap/OwnBetweenMath.cs", "Gods/OnMap/OwnBetweenFaithMath.cs", "Happenings/Round3EventsMath.cs",
            "Gods/OnMap/Round8GodsCouncilMath.cs"]:
    for m in re.finditer(r"case OwnHappening\.(\w+):\s*return \(([\d.]+)f?,\s*([\d.]+)f?,\s*([\d.]+)f?\);", read(rel)):
        OWN[m.group(1)] = tuple(float(x) for x in m.group(2, 3, 4))

FOLLOW_CONSTS = "\n".join(read(r) for r in ["Gods/OnMap/OwnBetweenMath.cs", "Gods/OnMap/OwnBetweenFaithMath.cs", "Gods/OnMap/OwnHappeningsMath.cs",
                                            "Gods/OnMap/OwnSevenMath.cs", "Gods/OnMap/RevelMath.cs"])

# The kinds between the colony's people: each kind's class name is its happening; Follows(...) with its own chance, else Calls(...).
BETWEEN = {}
bdir = os.path.join(SRC, "Gods", "OnMap", "Between")
for fn in sorted(os.listdir(bdir)):
    text = open(os.path.join(bdir, fn), encoding="utf-8").read()
    parts = re.split(r"\n    (?:public |internal )?(?:sealed )?class (\w+) : BetweenKind", text)
    for i in range(1, len(parts) - 1, 2):
        name, body = parts[i], parts[i + 1]
        f = re.search(r"Follows\(b, [^,]+, \w+, map, (?:OwnHappeningsMath\.)?(\w+)\)", body)
        if f:
            c = f.group(1)
            chance = 1.0 if c == "1f" else 0.5 if c == "chance" else const(FOLLOW_CONSTS, c)
            BETWEEN[name] = ("follows", chance)
        else:
            BETWEEN[name] = ("calls", None)

# The land's own with a chance of their own (wrapped one by one), the moment each follows, and its chance (estimates where a
# rule of several things gives it: the name of a sculpture by its maker's faith, a machine switched off, the colony's song).
OWN_CHANCE = {
    "SmoulderName": 0.4, "PipWontStop": 0.25, "PipTurret": const(FOLLOW_CONSTS, "TurretChance"), "CirrusAurora": const(FOLLOW_CONSTS, "AuroraChance"),
    "EnnuBowl": 0.2, "BellwetherLast": const(FOLLOW_CONSTS, "LastChance"), "UndertowEar": const(FOLLOW_CONSTS, "EarChance"),
    "RevelBinge": const(FOLLOW_CONSTS, "BingeSeenChance"), "BellwetherNewborn": 0.3,
}

# The rest with no pace and no chance of their own follow another of the gods' doings or a deed they were earned by.
FOLLOWS_OTHER = {"HollinWalk", "HollinOldTree", "SmoulderHeat", "SmoulderStretch", "BellwetherRoad", "BellwetherHorn", "MorelThreads", "MorelBreath",
                 "EnnuTest", "EnnuTales", "EnnuKindest", "PipSulk", "CirrusStar", "CirrusFall", "UndertowShun", "HeliosLookBack", "HeliosFruit",
                 "SeleneMorning", "DucatTrail"}

GODS = ["Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Hush", "Undertow", "Helios", "Selene", "Murmur", "Ducat", "Mog", "Revel"]


def god_of(h):
    for g in GODS:
        if h.startswith(g):
            return g
    return None  # "Faith...": of whichever god its people hold


# ---------------- The reasons each source waits for (estimates) ----------------

REASON_ORDINARY, REASON_STRONG = 0.1, 0.02    # a drawn happening's reason holds on one day in ten, a strong one on one day in fifty
MOMENT = 0.05                                 # the moment one that follows waits for (a fight, a newcomer, a fine piece): one in twenty days
FAVOUR_ACT = 0.5                              # a change of favour big enough for a weather god to answer: one in two days (as GodsSim.cs)
DEED_NIGHT, DEED_STRONG = 0.2, 0.06           # a night after a kindness or a cruelty, and a strong one (as GodsSim.cs)
WORLD_NIGHT, WORLD_STRONG = 0.15, 0.03        # a night after the day's dealings with the peoples (as GodsSim.cs)
DEEP_HOURS = 4                                # hours a day someone mines under thick rock, in a mountain colony (as GodsSim.cs)
DREAM_NIGHT = 0.3                             # the priest dreams on waking about one night in three (as GodsSim.cs)
DEATHS_A_YEAR = 2                             # the colony's own dead buried a year, for the keeper of the dead's grave kept
DEBTS_A_YEAR = 1                              # a debt the colony owes paid or let lapse, a year
STIR_SHARE = 0.2                              # a typical colony: the god's own stir holds on a fifth of days

# ---------------- The sources ----------------


def sim_drawn(rng, days, gap, mean, rmp, w):
    last, n = -99999, 0
    for d in range(days):
        x = rng.random()
        t = 2 if x < REASON_STRONG else 1 if x < REASON_STRONG + REASON_ORDINARY else 0
        if t == 0:
            continue
        p = min(1.0, day_chance(d - last, gap, mean, rmp) * weight(t) * w(rng))
        if rng.random() < p:
            last, n = d, n + 1
    return n


def sim_follow(rng, days, gap, chance, w, moment=MOMENT):
    last, n = -99999, 0
    for d in range(days):
        if rng.random() >= moment or d - last < gap:
            continue
        if rng.random() < min(1.0, chance * w(rng)):
            last, n = d, n + 1
    return n


def due(day, since_any, since_s, since_a, roll, pick, wl):
    if day < ON["EarliestDay"] or since_any < ON["AnyGapDays"] or roll >= min(1.0, ON["DailyChance"] * wl):
        return None
    s = since_s >= ON["StrangerGapDays"]
    a = since_a >= ON["AnimalGapDays"]
    if s and a:
        sw, aw = min(since_s, 1000) / ON["StrangerGapDays"], min(since_a, 1000) / ON["AnimalGapDays"]
        return "s" if pick * (sw + aw) < sw else "a"
    return "s" if s else "a" if a else None


def sim_comings(rng, days, w):
    last_any = last_s = last_a = last_r = -99999
    comings = rising = 0
    for d in range(days):
        wl = w(rng)
        if (d >= ON["EarliestDay"] * 3 and d - last_any >= ON["AnyGapDays"] and d - last_r >= ON["RisingGapDays"]
                and rng.random() < min(1.0, ON["RisingChance"] * wl)):
            last_any = last_r = d
            rising += 1
            continue
        k = due(d, d - last_any, d - last_s, d - last_a, rng.random(), rng.random(), wl)
        if k is None:
            continue
        comings += 1
        last_any = d
        if k == "s":
            last_s = d
        else:
            last_a = d
    return comings, rising


def voice(loud, amount, bodiless):
    a = min(1.0, abs(amount) / 15)
    c = 0.15 + 0.35 * c01(loud) + 0.25 * a
    if bodiless:
        c *= ON["BodilessChance"]
    return max(0.0, min(0.85 if bodiless else 0.66, c))


def sim_weather(rng, days, w):
    gap = ON["WeatherGapDays"] * ON["BodilessGap"]
    last, n = -99999, 0
    for d in range(days):
        if rng.random() >= FAVOUR_ACT or d - last < gap:
            continue
        if rng.random() < min(1.0, voice(0.5, 5, True) * ramp(d - last, gap, ON["WeatherRampDays"]) * w(rng)):
            last, n = d, n + 1
    return n


def sim_moon(rng, days, w):
    gap, rmp = ON["ReturnGapDays"], ON["ReturnRampDays"]
    last, n = -99999, 0
    for d in range(days):
        x, y = rng.random(), rng.random()
        t = 2 if x < DEED_STRONG else 1 if x < DEED_STRONG + DEED_NIGHT else 0
        t2 = 2 if y < WORLD_STRONG else 1 if y < WORLD_NIGHT else 0
        t = max(t, t2)
        face = d % 15  # a moon of fifteen days: full on two, half on four
        night = 0.2 if face in (0, 1) else 0.05 if face in (2, 3, 13, 14) else 0.0
        if rng.random() < min(1.0, night * weight(t) * ramp(d - last, gap, rmp) * w(rng)):
            last, n = d, n + 1
    return n


def sim_deep(rng, days, w):
    gap, rmp, hour = ON["DeepGapDays"], ON["DeepRampDays"], ON["DeepChanceAnHour"]
    last, n = -99999, 0
    for d in range(days):
        if d - last < gap:
            continue
        for _ in range(DEEP_HOURS):
            if rng.random() < min(1.0, hour * ramp(d - last, gap, rmp) * w(rng)):
                last, n = d, n + 1
                break
    return n


def world_day(mean, factor):
    return 0.0 if mean <= 0 or factor <= 0 else 1 - math.exp(-factor / mean)


def sim_world(rng, days, mean, gap, w):
    last, n = -99999, 0
    for d in range(days):
        if d - last >= gap and rng.random() < world_day(mean, w(rng)):
            last, n = d, n + 1
    return n


def sim_dreams(rng, days, w):
    share = min(0.5, 0.12 * 2 * 1.3)  # the priest, devout (WorshipMath.GodDreamShare)
    gap = const(WORSHIP, "GodDreamGapDays")
    last, n = -99999, 0
    for d in range(days):
        if d - last < gap or rng.random() >= DREAM_NIGHT:
            continue
        if rng.random() < min(1.0, share * w(rng)):
            last, n = d, n + 1
    return n


def sim_flat(rng, days, per_year, chance, w):
    n = 0
    for _ in range(days):
        if rng.random() < per_year / YEAR and rng.random() < min(1.0, chance * w(rng)):
            n += 1
    return n


# ---------------- Running it ----------------


def sources():
    """(family, name, needs a reason, god class, runner(rng, days, w) -> count); a source whose reason is an act of the colony's
    that moved the god names it after (ACTS)."""
    out = []
    drawn = [h for h, (g, m, r) in OWN.items() if m > 0 and h not in BETWEEN]
    out.append(("comings", "a god coming: the stranger at the gate, the sacred animal", False, "any",
                lambda rng, days, w: sim_comings(rng, days, w)[0]))
    out.append(("comings", "a god with no body rising from the land", False, "any", lambda rng, days, w: sim_comings(rng, days, w)[1]))
    out.append(("own", "the gods' own happenings on the land, drawn (%d, each by its reason)" % len(drawn), True, "own",
                lambda rng, days, w: sum(sim_drawn(rng, days, *OWN[h], w) for h in drawn)))
    out.append(("own", "the gods' own happenings on the land with a chance of their own (%d)" % len(OWN_CHANCE), True, "own",
                lambda rng, days, w: sum(sim_follow(rng, days, OWN[h][0], c, w) for h, c in OWN_CHANCE.items())))
    calls = [k for k, (how, _) in BETWEEN.items() if how == "calls"]
    follows = [(k, c) for k, (how, c) in BETWEEN.items() if how == "follows"]
    out.append(("between", "between the colony's people, drawn (%d)" % len(calls), True, "own",
                lambda rng, days, w: sum(sim_drawn(rng, days, *OWN[k], w) for k in calls if k in OWN)))
    out.append(("between", "between the colony's people, following a moment (%d)" % len(follows), True, "own",
                lambda rng, days, w: sum(sim_follow(rng, days, OWN[k][0], c, w) for k, c in follows if k in OWN)))
    out.append(("map", "a god answering in the weather (a favour moved)", True, "any", sim_weather))
    out.append(("map", "the moon returning a deed by night", True, "any", sim_moon))
    out.append(("map", "the rock rumbling over deep mining (a mountain colony)", True, "any", sim_deep))
    out.append(("map", "a god's share of the priest's dreams", True, "any", sim_dreams))
    out.append(("map", "the keeper of the dead keeping a new grave", True, "any", lambda rng, days, w: sim_flat(rng, days, DEATHS_A_YEAR, 0.2, w)))
    out.append(("map", "the god of silver answering a debt paid or let lapse", True, "any",
                lambda rng, days, w: sim_flat(rng, days, DEBTS_A_YEAR, const(read("Gods/Among/GodsAmongMath.cs"), "PaidChance"), w)))
    out.append(("world", "a quarrel between two gods in the weather", False, "any",
                lambda rng, days, w: sim_world(rng, days, const(WORLD, "QuarrelDays"), const(WORLD, "QuarrelGap"), w)))
    out.append(("world", "one hunted for their gods' quarrel, at the gate", False, "any",
                lambda rng, days, w: sim_world(rng, days, const(WORLD, "AskDays"), const(WORLD, "AskGap"), w)))
    out.append(("world", "a pleased god's kindness at a home (one god, pleased)", True, "pleased",
                lambda rng, days, w: sim_world(rng, days, 70.0, const(WORLD, "BlessingGap"), w)))
    out.append(("world", "a favoured god's lasting gift (one god, favoured)", True, "favoured",
                lambda rng, days, w: sim_world(rng, days, const(WORLD, "GiftDays"), const(WORLD, "GiftGap"), w)))
    return out


ACTS = {"a god answering in the weather (a favour moved)": 1}


# Each scene as the map stands toward a god: its stir, deeds in its domain, things the colony did that moved it, interest
# (the believers' sum, places, offerings, prayers, known, the colony's faith) and its standing.
SCENE_PARTS = {
    "quiet": (0.0, 0, 0, (0, 0, 0, 0, False, False), 0),
    "heard": (0.0, 0, 0, (0, 0, 0, 0, True, False), 0),
    "held": (0.0, 0, 0, (1.5, 0, 0, 1, True, True), 20),
    "called": (0.8, 1, 1, (1.5, 1, 1, 1, True, True), 50),
}


def scene_will(key, god_class, acts=0):
    """The will a source runs at in a scene. The pleased and favoured kindnesses carry their own standing; a source whose own
    reason is something the colony did that moved the god (a favour moved, for the weather) carries that act in its call."""
    if key == "before":
        return 1.0
    stir, deeds, done, interest, standing = SCENE_PARTS[key]
    if god_class == "pleased":
        standing = max(standing, 40)
    elif god_class == "favoured":
        standing = max(standing, 60)
    return will(call_of(stir, deeds, 0, done + acts, False), interest_of(*interest), temper_of(standing))


def typical(god_class, acts=0):
    """A typical colony: its faith holds three of the fifteen, the colony has heard of the rest; a god's stir on a fifth of days."""
    def at(key, stirred):
        stir, deeds, done, interest, standing = SCENE_PARTS[key]
        if god_class == "pleased":
            standing = max(standing, 40)
        elif god_class == "favoured":
            standing = max(standing, 60)
        c = call_of(0.8, 1, 0, 1 + acts, False) if stirred else call_of(0, 0, 0, acts, False)
        return will(c, interest_of(*interest), temper_of(standing))

    held_quiet, held_called, heard_quiet, heard_called = at("held", False), at("held", True), at("heard", False), at("heard", True)
    if god_class in ("any", "pleased", "favoured"):
        # The god that acts is the most willing of those that can: one of the colony's own most days.
        return lambda rng: held_called if rng.random() < STIR_SHARE else held_quiet

    def own(rng):
        held = rng.random() < 3 / 15
        stirred = rng.random() < STIR_SHARE
        return (held_called if stirred else held_quiet) if held else (heard_called if stirred else heard_quiet)

    return own


def main():
    runs, years, seed = 60, 10, 23
    args = sys.argv[1:]
    for i, a in enumerate(args):
        if a == "--runs":
            runs = int(args[i + 1])
        if a == "--years":
            years = int(args[i + 1])
        if a == "--seed":
            seed = int(args[i + 1])
    days = years * YEAR
    srcs = sources()
    keys = [k for k, _, _ in SCENES] + ["typical"]
    table = []
    for fam, name, needs, god_class, run in srcs:
        row = []
        acts = ACTS.get(name, 0)
        for k in keys:
            rng = random.Random(seed)
            if k == "typical":
                w = typical(god_class, acts)
            else:
                v = scene_will(k, god_class, acts)
                w = (lambda v: (lambda rng: v))(v)
            total = sum(run(rng, days, w) for _ in range(runs))
            row.append(total / (runs * years))
        table.append((fam, name, needs, row))

    print("The gods' own doings a colony-year at one home (Tools/Balance/gods_pace.py: %d runs of %d years of %d days)." % (runs, years, YEAR))
    print()
    print("The will in each column (GodWillMath, times each chance): " + "; ".join(
        "%s %.2f" % (k, v) for k, _, v in SCENES if v is not None) + ".")
    print()
    print("| Source | Before | After: no reason | After: heard of only | After: the colony's god | After: called | After: a typical colony |")
    print("|---|---|---|---|---|---|---|")
    totals = [0.0] * (len(keys) + 1)
    flat = [0.0] * len(keys)
    for fam, name, needs, row in table:
        print("| %s%s | %s |" % (name, "" if needs else " (no reason needed)", " | ".join("%.2f" % x for x in row)))
        for i, x in enumerate(row):
            totals[i] += x
            if not needs:
                flat[i] += x
    print("| **All of them** | %s |" % " | ".join("%.1f" % x for x in totals[:len(keys)]))
    print("| **With nothing calling the gods** (only what needs no reason) | %s |" % " | ".join("%.2f" % x for x in flat))
    print()
    print("Before is the code as it was (the will at 1 everywhere). A typical colony: its faith holds three of the fifteen gods (a devoted")
    print("and a leaner, a prayer lately, a little favour), it has heard of the rest, and a god's own stir holds on a fifth of days.")
    print("The reasons each source waits for come at estimated shares: a drawn happening's reason on %.0f%% of days and a strong one on %.0f%%," % (REASON_ORDINARY * 100, REASON_STRONG * 100))
    print("the moment one follows once in %d days, a favour moved one day in %d, a deed by night as in Tools/Balance/GodsSim.cs, %d hours" % (round(1 / MOMENT), round(1 / FAVOUR_ACT), DEEP_HOURS))
    print("a day of deep mining, %d of the colony's dead and %d debt a year. Counts are per home, summed over every god." % (DEATHS_A_YEAR, DEBTS_A_YEAR))


if __name__ == "__main__":
    main()
