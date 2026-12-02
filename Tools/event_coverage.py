#!/usr/bin/env python3
"""
Event coverage: what the council's questions and Rimfolk's events on the map are about, when and where they come, in
which ages they have their own words, what their answers do, which are near-duplicates, and which can never come.

Reads the same defs as Tools/impact_audit.py (every DilemmaDef, and every IncidentDef with a HappeningExtension that is
not a personal story's, a mission's or a storyline's card), with the lines LetterVariantsDefs merge into them, and the
workers' code for what gates them. For each question and event:

  subject   its main subject by a word count over its name (three times), its openings (their mean) and its answers'
            labels (half): food, drink, building, work, animals, faith, the neighbours, health, the land, weather,
            guests, fields, trade, fighting, death, children, ties (love, friendship, quarrels), learning,
            prisoners, customs (feasts, music, the calendar), the council (its rules, seats, crimes), the old.
            A rough sort, for counting; "other" when no word list scores.
  season    the seasons its def allows (any time when none), and the openings written for a season ([winter]).
  land      the lands its lines are written for ([land:desert]) and whether its worker reads the land in code.
  age       the ages (tribal, medieval, industrial, spacer) with an opening of their own (a line whose era tags fit
            that age and not every age), and the ages no opening fits at all (a fault: that colony gets a line of
            another age, Flavor.PickText's fallback).
  answers   what its answers carry, by impact_audit's kinds (the game's own, later, on the map, Rimfolk's numbers,
            flavour).

It reports the counts by subject, season, land and age; subjects that crowd a season (a third or more of that
season's own pieces); the lands and ages with few or none; near-duplicates (two questions, or two events, whose words
are much alike by a TF-IDF cosine and whose subject is the same); retired pieces (weight or chance 0: kept loadable
for old saves, never drawn) and the pieces sharing a cooldown group; and triggers that can never be true with the
frame's own gates:

  * a role asked to be an adult but younger than 13 or a child but 13 or older, or with a mood range that is empty;
  * a role B that must be tied to A in a way and must not be, in the same way;
  * colonyIs and colonyIsNot naming the same way;
  * a world event's season (situations) or a secret named that no def defines;
  * an event's temperature range that is empty, or weather it asks for that its seasons rule out (snow or frost only
    in summer);
  * a seasonal question (seasons) that is also tied to the days just after a raid (withinDaysOfThreat) shorter than a
    quarter of a day: the aftermath's own questions come six hours after a raid at the earliest (Dilemmas.Hourly).

Usage: python3 Tools/event_coverage.py [--write] [--check] [--pairs N] [--print subjects|ages|lands|seasons|pairs|never]
  (no flags: the counts; --write writes docs/review-events-council-2.md's measured part between its markers; --check
  exits 1 when a trigger can never be true, an opening fits no line for an age, a near-duplicate above the bar is
  neither retired nor in a cooldown group with its pair, or a council question has an opening of its own for some ages
  but not for all four (AGES_EXEMPT names the few that can never come in the others, and why); --pairs N lists the N
  closest pairs)
"""
import glob
import importlib.util
import math
import os
import re
import sys
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Source", "ColonyCouncil")
OUT = os.path.join(ROOT, "docs", "review-events-council-2.md")
BEGIN = "<!-- event_coverage: begin -->"
END = "<!-- event_coverage: end -->"

AGES = ["tribal", "medieval", "industrial", "spacer"]
SEASONS = ["Spring", "Summer", "Fall", "Winter", "PermanentSummer", "PermanentWinter"]
LANDS = ["desert", "tundra", "boreal", "jungle", "swamp", "forest", "grassland", "mountains", "hills", "coast", "river", "lake",
         "oasis", "valley", "canyon", "island", "caves", "cliffs", "crater"]
# Two questions (or two events) at least this alike in words, of the same subject, are near-duplicates to read by hand.
PAIR_BAR = 0.42

SUBJECTS = [
    ("food", r"food|meals?|supper|dinner|breakfast|cook\w*|kitchen|bread|stew|larder|hunger|hungry|eat(s|ing)?|berr(y|ies)|meat|grain|pantry|stores? of food|soup|pie|cheese|eggs?|milk|honey|famine"),
    ("drink", r"beer|ale|wine|liquor|smokeleaf|drugs?|drunk\w*|brew\w*|spirits|mead|gambl\w*|dice|cards"),
    ("building", r"walls?|roofs?|rooms?|floors?|build\w*|beds?|doors?|halls?|blocks|workshops?|furniture|chairs?|tables?|stone|timber|planks?|well|path|fence"),
    ("work", r"work\w*|chores?|shifts?|haul\w*|idle|lazy|overwork\w*|day off|tools?|craft\w*|bench"),
    ("animals", r"animals?|dogs?|cats?|horses?|beasts?|herds?|pets?|tam(e|ed|ing)|cows?|chickens?|wolf|wolves|birds?|hounds?|calf|foals?|pups?|sheep|goats?|pens?|muffalo|boomalope|alpaca"),
    ("faith", r"gods?|faith\w*|pray\w*|prayers?|shrines?|altars?|priests?|rites?|omens?|holy|bless\w*|sacred|ritual\w*|worship\w*|saints?|temple|sermon|vows?|spirits? of"),
    ("neighbours", r"\{FACTION\}|neighbou?rs?|envoys?|towns?|tribes?|settlements?|goodwill|messengers?|chieftains?|lords?|alliance|truce|treaty|fealty"),
    ("health", r"sick\w*|ill(ness)?|doctors?|medicine|wounds?|injur\w*|fever|plague|healers?|tend\w*|cough\w*|disease|infection|limp|scars?|pain|herbs?"),
    ("land", r"land|trees?|forests?|rivers?|soil|hills?|ground|caves?|ruins?|mountains?|lake|shore|coast|swamp|marsh|desert|jungle|tundra|springs? of water"),
    ("weather", r"rain\w*|storms?|snow\w*|frost|cold snap|heat\w*|drought|floods?|fog|winds?|thunder|hail|ice|blizzard|freez\w*"),
    ("guests", r"strangers?|visitors?|guests?|travell?ers?|wanderers?|pilgrims?|refugees?|beggars?|\{X_\w+\}|at the gate|newcomers?"),
    ("fields", r"fields?|crops?|sow\w*|plant\w*|harvest\w*|seeds?|growers?|gardens?|orchards?"),
    ("trade", r"trad\w*|silver|price|sell\w*|buy\w*|debts?|merchants?|goods|caravans?|markets?|coins?|payment|pay|loan|bargain"),
    ("fighting", r"raid\w*|attack\w*|fights?|battles?|weapons?|enemy|enemies|defen[cs]e\w*|war|guards?|soldiers?|swords?|guns?|arms|watch"),
    ("death", r"dead|death|graves?|funerals?|burial|bod(y|ies)|corpses?|mourn\w*|buried|died|ashes|tomb"),
    ("children", r"child|children|bab(y|ies)|kids?|school\w*|youngsters?|orphan\w*|youngest|boy|girl"),
    ("ties", r"love|lovers?|partners?|quarrel\w*|feuds?|rivals?|friends?|friendship|marr\w*|weddings?|couples?|grudges?|jealous\w*|apolog\w*|insults?"),
    ("learning", r"learn\w*|teach\w*|books?|lessons?|scholars?|stud(y|ied|ies)|research\w*|skills?|apprentice\w*|master\w*"),
    ("prisoners", r"prisoners?|captives?|cells?|slaves?|ransom|wardens?|jail"),
    ("customs", r"customs?|traditions?|festivals?|dances?|songs?|music\w*|celebrat\w*|feasts?|holidays?|calendar|bonfire|midsummer|midwinter|games?|stories|tale"),
    ("council", r"council|rules?|laws?|votes?|seats?|offices?|decrees?|punish\w*|thie(f|ves|ft)|stole|steal\w*|crimes?|justice|speaker|marshal"),
    ("the old", r"old|elders?|ag(e|ed|ing)|retire\w*|years? past"),
]
SUBJECTS = [(n, re.compile(r"\b(" + p + r")\b", re.I)) for n, p in SUBJECTS]
STOP = set("a an the and or but of to in on at by for with from as is are was were be been it its it's this that these those he she they them their "
           "his her him we us our you your i me my not no so if then than there here what which who whom when where why how all any each "
           "some one two three into out up down over again more most much many few can could will would should may might must do does did "
           "has have had just only also very still even too off about after before while until because own other same such".split())
NAME = re.compile(r"\{[A-Z]+(_\w+)?\}")


def load_tool(name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, "Tools", name + ".py"))
    mod = importlib.util.module_from_spec(spec)
    saved = sys.argv
    sys.argv = [saved[0]]
    try:
        spec.loader.exec_module(mod)
    finally:
        sys.argv = saved
    return mod


def text_of(el):
    return "" if el is None or el.text is None else el.text.strip()


def lis(el, name):
    node = el.find(name)
    return [] if node is None else [text_of(li) for li in node.findall("li")]


def tags_of(line):
    """The tags of a line's one leading bracket ([winter, land:desert|land:coast]), as lists of alternatives."""
    m = re.match(r"\s*\[([^\]]*)\]", line or "")
    if not m:
        return []
    return [[a.strip() for a in t.split("|") if a.strip()] for t in m.group(1).split(",") if t.strip()]


def era_fits(tags, age):
    era = {age, "lowtech"} if age in ("tribal", "medieval") else {age}
    for alts in tags:
        names = [a.lstrip("!") for a in alts]
        if not all(n in ("tribal", "medieval", "industrial", "spacer", "lowtech") for n in names):
            continue
        if not any((a.startswith("!") and a[1:] not in era) or (not a.startswith("!") and a in era) for a in alts):
            return False
    return True


def has_era(tags):
    return any(all(a.lstrip("!") in ("tribal", "medieval", "industrial", "spacer", "lowtech") for a in alts) for alts in tags)


def strip(line):
    return re.sub(r"^\s*\[[^\]]*\]\s*", "", line or "")


class Piece:
    def __init__(self, source, name, label, path, el, ext=None):
        self.source = source  # "question" or "event"
        self.name = name
        self.label = label
        self.path = path
        self.el = el
        self.ext = ext  # the HappeningExtension of an event
        self.texts = []
        self.lines = []  # every line of it, openings and outcomes, with variants
        self.options = []
        self.seasons = []
        self.subject = "other"
        self.subject_scores = {}
        self.lands = set()
        self.land_code = False
        self.ages_own = set()
        self.ages_none = set()
        self.kinds = set()
        self.retired = False
        self.own_frame = False
        self.group = None
        self.worker = ""


def read_pieces():
    pieces = {}
    variants = defaultdict(list)
    for path in sorted(glob.glob(os.path.join(ROOT, "Defs", "**", "*.xml"), recursive=True)):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        rel = os.path.relpath(path, ROOT)
        for d in root:
            dn = text_of(d.find("defName"))
            if d.tag in ("ColonyCouncil.DilemmaDef", "IncidentDef") and (d.get("Abstract") == "True" or not dn):
                continue  # an abstract parent (the paths' and the new ages' bases) is no question or event of its own
            if d.tag == "ColonyCouncil.DilemmaDef":
                p = Piece("question", dn, text_of(d.find("label")), rel, d)
                p.texts = lis(d, "texts")
                p.options = d.findall("options/li")
                p.seasons = lis(d, "seasons")
                p.worker = text_of(d.find("workerClass")).split(".")[-1] or "DilemmaWorker"
                w = d.find("weight")
                # Weight 0: asked only by its own frame (the beast that stays), never by the schedule.
                p.own_frame = w is not None and float(text_of(w) or 1) <= 0
                p.group = text_of(d.find("cooldownGroup")) or None
                pieces[("question", dn)] = p
            elif d.tag == "IncidentDef":
                exts = d.findall("modExtensions/li")
                ext = next((x for x in exts if (x.get("Class") or "").split(".")[-1] == "HappeningExtension"), None)
                if ext is None or any((x.get("Class") or "").split(".")[-1] in ("StoryText", "MissionText", "StorylinePart", "StorylineCard") for x in exts):
                    continue
                if os.path.basename(path).startswith("Rimfolk_Storyline_"):
                    continue
                p = Piece("event", dn, text_of(d.find("label")), rel, d, ext)
                p.texts = lis(ext, "texts")
                p.options = ext.findall("options/li")
                p.seasons = lis(ext, "seasons")
                p.worker = text_of(d.find("workerClass")).split(".")[-1]
                bc = d.find("baseChance")
                # No chance of its own: fired by its own frame (a chain's next part, a regular's return), never drawn.
                p.own_frame = bc is None or float(text_of(bc) or 0) <= 0
                p.retired = text_of(ext.find("retired")) == "true"
                p.group = text_of(ext.find("cooldownGroup")) or None
                pieces[("event", dn)] = p
            elif d.tag == "ColonyCouncil.LetterVariantsDef":
                target = text_of(d.find("dilemma")) or text_of(d.find("incident"))
                if target:
                    variants[target].append(d)
    for p in pieces.values():
        lines = list(p.texts)
        for o in p.options:
            lines += [text_of(o.find("outcome")), text_of(o.find("riskOutcome"))] + lis(o, "outcomes") + lis(o, "riskOutcomes")
        for v in variants.get(p.name, []):
            more = lis(v, "texts")
            p.texts = p.texts + more
            lines += more
            for oc in v.findall("outcomes/li"):
                lines += lis(oc, "lines") + lis(oc, "riskLines")
        p.lines = [l for l in lines if l]
    return pieces


# ---------------- Reading the code: which workers read the land ----------------

def worker_code():
    bodies = {}
    for path in glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True):
        with open(path, encoding="utf-8-sig") as fh:
            s = fh.read()
        for m in re.finditer(r"\bclass\s+(\w+)\s*(?::\s*([\w.<>]+))?", s):
            start = s.find("{", m.end())
            if start < 0:
                continue
            depth = 0
            for j in range(start, len(s)):
                if s[j] == "{":
                    depth += 1
                elif s[j] == "}":
                    depth -= 1
                    if depth == 0:
                        bodies[m.group(1)] = (m.group(2) or "", s[start:j + 1])
                        break
    return bodies


LAND_CODE = re.compile(r"\bLands\.(Of|Fits)\(|\.Biome\b|IsCoastal|Rivers\b|hilliness|\"land:")


def reads_land(bodies, cls, depth=0):
    if not cls or cls not in bodies or depth > 6:
        return False
    base, body = bodies[cls]
    return bool(LAND_CODE.search(body)) or reads_land(bodies, base.split(".")[-1].split("<")[0], depth + 1)


# ---------------- Sorting ----------------

def subject_of(p):
    scores = Counter()
    label = NAME.sub(" ", p.label or "")
    texts = [NAME.sub(" ", strip(t)) for t in p.texts] or [""]
    opts = " ".join(NAME.sub(" ", text_of(o.find("label"))) for o in p.options)
    for name, rx in SUBJECTS:
        s = 3 * len(rx.findall(label)) + sum(len(rx.findall(t)) for t in texts) / len(texts) + 0.5 * len(rx.findall(opts))
        if s > 0:
            scores[name] = s
    p.subject_scores = dict(scores)
    return scores.most_common(1)[0][0] if scores else "other"


def words(p):
    s = " ".join([p.label or ""] + [strip(t) for t in p.texts[:4]] + [text_of(o.find("label")) for o in p.options])
    s = NAME.sub(" ", s).lower()
    return [w for w in re.findall(r"[a-z']+", s) if len(w) > 2 and w not in STOP]


def label_key(label):
    """A label without its articles and plurals ("the longest night", "a child's question" and "the child's question" alike)."""
    ws = [w for w in re.findall(r"[a-z]+", NAME.sub(" ", label or "").lower()) if w not in ("the", "a", "an", "s", "of", "from", "to")]
    return " ".join(w[:-1] if w.endswith("s") and len(w) > 4 else w for w in ws)


def first_words(p):
    return Counter(w for w in re.findall(r"[a-z']+", NAME.sub(" ", strip(p.texts[0]) if p.texts else "").lower()) if len(w) > 2 and w not in STOP)


def similar_pairs(pieces):
    """
    Pairs whose words are alike, [(score, p, q)], closest first: two questions or two events by their words (TF-IDF cosine
    over the name, the first openings and the answers' labels), and a question and an event by their name: the same name
    once articles and plurals are set aside, with their first openings sharing words.
    """
    docs = {k: Counter(words(p)) for k, p in pieces.items()}
    df = Counter()
    for c in docs.values():
        df.update(set(c))
    n = len(docs)
    vec = {}
    for k, c in docs.items():
        v = {w: (1 + math.log(f)) * math.log(n / df[w]) for w, f in c.items()}
        norm = math.sqrt(sum(x * x for x in v.values())) or 1.0
        vec[k] = {w: x / norm for w, x in v.items()}
    keys = sorted(pieces)
    labels = {k: label_key(pieces[k].label) for k in keys}
    first = {k: first_words(pieces[k]) for k in keys}
    out = []
    for i, a in enumerate(keys):
        va = vec[a]
        for b in keys[i + 1:]:
            if a[0] != b[0]:
                # A question and an event: the same name, and openings that share words.
                if labels[a] and labels[a] == labels[b]:
                    fa, fb = first[a], first[b]
                    shared = sum((fa & fb).values()) / max(1, min(sum(fa.values()), sum(fb.values())))
                    if shared >= 0.08:
                        out.append((max(PAIR_BAR, shared), pieces[a], pieces[b]))
                continue
            vb = vec[b]
            small, big = (va, vb) if len(va) < len(vb) else (vb, va)
            cos = sum(x * big.get(w, 0.0) for w, x in small.items())
            if cos >= 0.25:
                out.append((cos, pieces[a], pieces[b]))
    out.sort(key=lambda t: -t[0])
    return out


# Pairs read by hand and kept apart, with why: their triggers never meet, or one follows the other on purpose.
KEPT_APART = {
    frozenset(("Rimfolk_Dlm_NewAge_Medieval", "Rimfolk_Dlm_NewAge_Industrial")): "one for each age the colony enters, each once",
    frozenset(("Rimfolk_Dlm_NewAge_Medieval", "Rimfolk_Dlm_NewAge_Spacer")): "one for each age the colony enters, each once",
    frozenset(("Rimfolk_Dlm_NewAge_Industrial", "Rimfolk_Dlm_NewAge_Spacer")): "one for each age the colony enters, each once",
    frozenset(("Council_DlmA_ResidentBeast", "Council_DlmA_ResidentBeastSacred")): "the beast's own frame asks one of them, by whether a god was named for it",
    frozenset(("Council_DlmA_ResidentBeast", "Council_DlmA_ResidentPokemon")): "the beast's own frame asks one of them, by its kind",
    frozenset(("Council_DlmA_ResidentBeastSacred", "Council_DlmA_ResidentPokemon")): "the beast's own frame asks one of them, by its kind",
    frozenset(("Rimfolk_Evt_Picket", "Rimfolk_Evt_UnionStrike")): "a chain: the picket comes of the strike",
    frozenset(("Rimfolk_Evt_ConsoleAsk", "Rimfolk_Evt_ConsoleTalk")): "a chain of the console's people",
    frozenset(("Rimfolk_Evt_ConsoleAsk", "Rimfolk_Evt_SealBroken")): "a chain of the console's people",
    frozenset(("Rimfolk_Evt_CompanyMarch", "Rimfolk_Evt_OtherSideContract")): "a chain of the free company",
    frozenset(("Rimfolk_Evt_ContractDue", "Rimfolk_Evt_EnclaveContract")): "a chain: the contract's day comes of the contract",
    frozenset(("Rimfolk_Evt_BannerMuster", "Rimfolk_Evt_OldSoldier")): "a chain of the Banner",
    frozenset(("Rimfolk_Evt_RationJoin", "Rimfolk_Evt_RationPost")): "a chain: one of the hungry asks at the ration post",
    frozenset(("Rimfolk_Evt_GuildCollects", "Rimfolk_Evt_GuildCommission")): "a chain: the guild collects the commission it gave",
    frozenset(("Rimfolk_Evt_RegularChild", "Rimfolk_Evt_RegularDied")): "a regular visitor's life, one after another",
    frozenset(("Rimfolk_Evt_BellForTheDead", "Rimfolk_Evt_BellFuneral")): "the Quiet Bell's two works: the raiders' dead taken away, a funeral kept for the colony's",
    frozenset(("Rimfolk_Evt_OrderHealer", "Rimfolk_Evt_OrderNurse")): "a hospitaller on the round for one ailment, and the night nurse who answers a fever going round",
    frozenset(("Rimfolk_Evt_FishRunning", "Rimfolk_Evt_R3Seals")): "the fish running and seals on the fishing ground: two different things there",
    frozenset(("Rimfolk_Evt_MossSaplings", "Rimfolk_Evt_MossSeed")): "the Mossborn's saplings for trees felled, and a seed as a gift: two different asks",
    frozenset(("Rimfolk_Evt_Clutch", "Rimfolk_Evt_R11C_Hens")): "a wild clutch found in the grass, and the colony's own hens' eggs (round 11, left to its own review)",
    frozenset(("Rimfolk_Evt_LatticeMechlink", "Rimfolk_Evt_LatticeRepair")): "the Lattice's mechlink offered, and a mech-tender at the gate: two different offers",
    frozenset(("Rimfolk_DlmFealty_Swear", "Rimfolk_DlmTruce_Avenger")): "objections to two different acts of the player's, an oath and a truce",
    frozenset(("Council_Evt_KinLetter", "Council_Dilemma_LetterHome")): "a letter from A's kin come in, and A's own word sent to a spouse who thinks A dead",
}


# Council questions with an opening of their own for some ages that can never come in the others, with why. Every other
# question with an opening of its own for one age has one for each of the four (content round 12, docs/content-round-12-ages.md).
AGES_EXEMPT = {
    "Rimfolk_DlmR8_PowerShort": "comes only when the batteries run low, and only an electric colony (industrial or spacer) has batteries",
}

# Summer pieces that rightly never come where summer never ends, with why (content round 13, docs/content-round-13-lands.md):
# the game's endless summer is the tropics', and these belong to the far north or south.
SUMMER_EXEMPT = {
    "Council_Evt_WhiteNights": "white nights come only on cold land far from the equator (a tile at 4 C or colder), where summer ends",
}


def partial_ages(res):
    """Council questions with an opening of their own for some ages but not all four (and not exempt), sorted by name."""
    return sorted((p for p in res["pieces"].values() if p.source == "question" and not p.retired and p.ages_own
                   and len(p.ages_own) < len(AGES) and p.name not in AGES_EXEMPT), key=lambda p: p.name)


def handled(p, q):
    return (p.retired or q.retired or (p.group is not None and p.group == q.group)
            or frozenset((p.name, q.name)) in KEPT_APART)


def how_handled(p, q):
    if p.retired or q.retired:
        return "retired: `%s`" % (p.name if p.retired else q.name)
    if p.group is not None and p.group == q.group:
        return "cooldown group " + p.group
    return KEPT_APART.get(frozenset((p.name, q.name)), "no")


def near(res):
    """The near-duplicates to answer for: alike by the bar and of one subject, or a question and an event of one name."""
    return [(c, p, q) for c, p, q in res["pairs"] if c >= PAIR_BAR and (p.subject == q.subject or p.source != q.source)]


# ---------------- Triggers that can never be true ----------------

def role_faults(el, where):
    out = []
    if el is None:
        return out
    adult = text_of(el.find("adult")) != "false"
    child = text_of(el.find("child")) == "true"
    try:
        min_age = float(text_of(el.find("minAge")) or 0)
        max_age = float(text_of(el.find("maxAge")) or 9999)
        min_mood = float(text_of(el.find("minMood")) or 0)
        max_mood = float(text_of(el.find("maxMood")) or 1)
    except ValueError:
        return [where + ": a number that doesn't read"]
    if child and min_age >= 13:
        out.append(where + ": a child, but %g or older" % min_age)
    elif adult and not child and max_age < 13:
        out.append(where + ": an adult, but younger than %g" % max_age)
    if min_age > max_age:
        out.append(where + ": minAge above maxAge")
    if min_mood > max_mood:
        out.append(where + ": minMood above maxMood")
    tie, nottie = text_of(el.find("tie")), text_of(el.find("notTie"))
    if tie and tie != "None" and tie == nottie:
        out.append(where + ": tied to A as " + tie + " and not")
    return out


def never_true(pieces, known_situations, known_secrets):
    faults = []
    for p in pieces.values():
        el = p.el if p.source == "question" else p.ext
        for role in ("roleA", "roleB", "colonist", "second"):
            faults += [(p, f) for f in role_faults(el.find(role), role)]
        ci, cn = set(lis(el, "colonyIs")), set(lis(el, "colonyIsNot"))
        if ci & cn:
            faults.append((p, "colonyIs and colonyIsNot both name " + ", ".join(sorted(ci & cn))))
        if p.source == "question":
            for s in lis(el, "situations"):
                if s not in known_situations:
                    faults.append((p, "situations names " + s + ", which no world event is"))
            for s in lis(el, "secrets"):
                if s not in known_secrets:
                    faults.append((p, "secrets names " + s + ", which no SecretDef is"))
            wd = text_of(el.find("withinDaysOfThreat"))
            if wd and 0 < float(wd) < 0.25:
                faults.append((p, "withinDaysOfThreat %s: the aftermath's questions come six hours after a raid at the earliest" % wd))
        else:
            try:
                lo = float(text_of(el.find("minTemp")) or -999)
                hi = float(text_of(el.find("maxTemp")) or 999)
            except ValueError:
                lo, hi = -999, 999
            if lo > hi:
                faults.append((p, "minTemp above maxTemp"))
            seasons = set(p.seasons)
            for w in lis(el, "weather"):
                m = re.match(r"(?:\[(\w+)\])?(\w+)", w)
                if not m:
                    continue
                only, kind = m.group(1), m.group(2)
                if only and seasons and only.capitalize() not in seasons:
                    faults.append((p, "weather " + w + " asked only in " + only + ", which its seasons rule out"))
                if kind in ("snow", "frost") and seasons and seasons <= {"Summer", "PermanentSummer"}:
                    faults.append((p, "weather " + w + " in summer only"))
            if lo > 30 and seasons and seasons <= {"Winter", "PermanentWinter"}:
                faults.append((p, "hotter than 30 in winter only"))
    return faults


def known_names():
    situations, secrets = set(), set()
    for path in glob.glob(os.path.join(ROOT, "Defs", "**", "*.xml"), recursive=True):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        for d in root:
            dn = text_of(d.find("defName"))
            if d.tag.endswith("WorldSituationDef"):
                situations.add(dn)
                k = text_of(d.find("kind"))
                if k:
                    situations.add(k)
            elif d.tag.endswith("SecretDef"):
                secrets.add(dn)
    # The kinds a world event can be, as WorldSeason.Fits reads them (World/Home/WorldSeason.cs).
    code = ""
    for path in glob.glob(os.path.join(SRC, "World", "**", "*.cs"), recursive=True):
        with open(path, encoding="utf-8-sig") as fh:
            code += fh.read()
    situations |= set(re.findall(r'case\s+"(\w+)"\s*:', code))
    return situations, secrets


# ---------------- Measuring ----------------

def measure():
    pieces = read_pieces()
    bodies = worker_code()
    impact = load_tool("impact_audit")
    code = impact.Code()
    answers, _ = impact.walk(code)
    for a in answers:
        p = pieces.get((a.source, a.defname))
        if p is not None:
            p.kinds |= {impact.TIERS.get(k, "game") if impact.TIERS.get(k, "game") != "game" else k for k in (a.kinds | a.worker) - {"gate", "nothing"}}
    for p in pieces.values():
        p.subject = subject_of(p)
        for l in p.lines:
            for alts in tags_of(l):
                for a in alts:
                    if a.startswith("land:"):
                        p.lands.add(a[5:])
        p.land_code = reads_land(bodies, p.worker)
        openings = p.texts or [""]
        for age in AGES:
            fits = [t for t in openings if era_fits(tags_of(t), age)]
            if not fits:
                p.ages_none.add(age)
            elif any(has_era(tags_of(t)) for t in fits):
                p.ages_own.add(age)
    situations, secrets = known_names()
    return {"pieces": pieces, "pairs": similar_pairs({k: v for k, v in pieces.items()}), "never": never_true(pieces, situations, secrets)}


def season_of(p):
    s = set(p.seasons)
    if not s:
        return ["any time"]
    out = []
    for name, keys in (("spring", {"Spring"}), ("summer", {"Summer", "PermanentSummer"}), ("fall", {"Fall"}), ("winter", {"Winter", "PermanentWinter"})):
        if s & keys:
            out.append(name)
    return out


def tables(res):
    pieces = [p for p in res["pieces"].values() if not p.retired]
    L = []
    for source, title in (("question", "Council's questions"), ("event", "Events on the map")):
        mine = [p for p in pieces if p.source == source]
        L.append("**%s** (%d in play, of them %d asked or fired only by their own frame; %d retired)" % (
            title, len(mine), sum(1 for p in mine if p.own_frame), sum(1 for p in res["pieces"].values() if p.source == source and p.retired)))
        L.append("")
        subj = Counter(p.subject for p in mine)
        L.append("- By subject: " + ", ".join("%s %d" % kv for kv in subj.most_common()) + ".")
        seas = Counter(s for p in mine for s in season_of(p))
        tagged = Counter(alts[0] for p in mine for t in p.texts for alts in tags_of(t) if len(alts) == 1 and alts[0] in ("spring", "summer", "fall", "winter"))
        L.append("- By season of the def: " + ", ".join("%s %d" % (k, seas[k]) for k in ("any time", "spring", "summer", "fall", "winter"))
                 + "; openings written for a season: " + ", ".join("%s %d" % (k, tagged[k]) for k in ("spring", "summer", "fall", "winter")) + ".")
        never_perm = sum(1 for p in mine if p.seasons and "Summer" in p.seasons and "PermanentSummer" not in p.seasons and p.name not in SUMMER_EXEMPT)
        exempt = sum(1 for p in mine if p.name in SUMMER_EXEMPT)
        L.append("- A summer piece that never comes where summer never ends (the jungle, a hot desert): %d%s." % (
            never_perm, " (and %d of the far north and south that rightly don't)" % exempt if exempt else ""))
        lands = Counter(l for p in mine for l in p.lands)
        L.append("- Lines for a land: " + ", ".join("%s %d" % (l, lands[l]) for l in LANDS) + "; the worker reads the land in code: %d." % sum(1 for p in mine if p.land_code))
        own = Counter(a for p in mine for a in p.ages_own)
        all4 = sum(1 for p in mine if len(p.ages_own) == 4)
        L.append("- An opening of its own for the age: " + ", ".join("%s %d" % (a, own[a]) for a in AGES)
                 + "; all four: %d; no opening fits an age: %d." % (all4, sum(1 for p in mine if p.ages_none)))
        kinds = Counter(k for p in mine for k in p.kinds)
        L.append("- Answers that carry: " + ", ".join("%s %d" % kv for kv in kinds.most_common()) + ".")
        L.append("")
        # Subjects crowding a season: a third or more of the season's own pieces.
        crowd = []
        for s in ("spring", "summer", "fall", "winter"):
            inseason = [p for p in mine if s in season_of(p) and p.seasons]
            c = Counter(p.subject for p in inseason)
            for k, v in c.items():
                if len(inseason) >= 6 and v * 3 >= len(inseason):
                    crowd.append("%s in %s (%d of %d)" % (k, s, v, len(inseason)))
        L.append("- Crowding a season: " + (", ".join(crowd) if crowd else "none") + ".")
        thin = [k for k, _ in subj.most_common()[-5:]]
        L.append("- Fewest by subject: " + ", ".join("%s %d" % (k, subj[k]) for k in thin) + ".")
        L.append("")
    return L


def report(res):
    L = [BEGIN, "", "Measured by `python3 Tools/event_coverage.py --write` (this part between the markers is rewritten each run).", ""]
    L += tables(res)
    pairs = near(res)
    L.append("Near-duplicates (two questions or two events of one subject whose words are alike by %.2f or more, or a question and an "
             "event of one name whose openings share words): %d, of which not answered for: %d." % (
                 PAIR_BAR, len(pairs), sum(1 for c, p, q in pairs if not handled(p, q))))
    L.append("")
    if pairs:
        L.append("| Alike | First | Second | Subject | How it stands |")
        L.append("|---|---|---|---|---|")
        for c, p, q in pairs:
            L.append("| %.2f | `%s` | `%s` | %s | %s |" % (c, p.name, q.name, p.subject if p.subject == q.subject else p.subject + " / " + q.subject, how_handled(p, q)))
        L.append("")
    L.append("Triggers that can never be true: %d." % len(res["never"]))
    for p, f in res["never"]:
        L.append("- %s `%s`: %s" % (p.source, p.name, f))
    L.append("")
    noage = [p for p in res["pieces"].values() if p.ages_none and not p.retired]
    L.append("Pieces with no opening for an age: %d." % len(noage))
    for p in sorted(noage, key=lambda p: p.name):
        L.append("- %s `%s`: none for %s" % (p.source, p.name, ", ".join(a for a in AGES if a in p.ages_none)))
    L.append("")
    partial = partial_ages(res)
    L.append("Council questions with an opening of their own for some ages but not all four: %d (exempt: %s)." % (
        len(partial), "; ".join("`%s`, %s" % kv for kv in sorted(AGES_EXEMPT.items()))))
    for p in partial:
        L.append("- `%s`: none of its own for %s" % (p.name, ", ".join(a for a in AGES if a not in p.ages_own)))
    L.append("")
    L.append(END)
    return L


def write(res):
    body = report(res)
    if os.path.exists(OUT):
        with open(OUT, encoding="utf-8") as fh:
            old = fh.read()
        if BEGIN in old and END in old:
            new = old[:old.index(BEGIN)] + "\n".join(body) + old[old.index(END) + len(END):]
        else:
            new = old.rstrip() + "\n\n" + "\n".join(body) + "\n"
    else:
        new = "# Second review of the council's questions and the events\n\n" + "\n".join(body) + "\n"
    with open(OUT, "w", encoding="utf-8") as fh:
        fh.write(new)


def main():
    args = sys.argv[1:]
    res = measure()
    for line in tables(res):
        print(line)
    pairs = near(res)
    unhandled = [(c, p, q) for c, p, q in pairs if not handled(p, q)]
    noage = [p for p in res["pieces"].values() if p.ages_none and not p.retired]
    partial = partial_ages(res)
    print("Near-duplicates: %d (not answered for %d); never true: %d; no opening for an age: %d; a question with some ages' own openings but not all four: %d"
          % (len(pairs), len(unhandled), len(res["never"]), len(noage), len(partial)))
    for c, p, q in unhandled:
        print("  not answered for: %.2f %s %s / %s" % (c, p.source, p.name, q.name))
    for p in partial:
        print("  not every age: question %s, none of its own for %s" % (p.name, ", ".join(a for a in AGES if a not in p.ages_own)))
    if "--pairs" in args:
        n = int(args[args.index("--pairs") + 1])
        for c, p, q in res["pairs"][:n]:
            print("%.2f %-8s %-45s %-45s %s/%s%s" % (c, p.source, p.name, q.name, p.subject, q.subject, "" if not handled(p, q) else " (handled)"))
    if "--print" in args:
        what = args[args.index("--print") + 1]
        for p in sorted(res["pieces"].values(), key=lambda p: (p.source, p.name)):
            if what == "subjects":
                print(p.source, p.name, p.subject, {k: round(v, 1) for k, v in sorted(p.subject_scores.items(), key=lambda kv: -kv[1])[:3]})
            elif what == "ages" and p.ages_none:
                print(p.source, p.name, "none for", sorted(p.ages_none))
            elif what == "lands" and (p.lands or p.land_code):
                print(p.source, p.name, sorted(p.lands), "code" if p.land_code else "")
            elif what == "seasons" and p.seasons:
                print(p.source, p.name, p.seasons, p.subject)
        if what == "never":
            for p, f in res["never"]:
                print(p.source, p.name, f)
    if "--write" in args:
        write(res)
        print("Wrote", os.path.relpath(OUT, ROOT))
    if "--check" in args and (unhandled or res["never"] or noage or partial):
        sys.exit(1)


if __name__ == "__main__":
    main()
