#!/usr/bin/env python3
"""
The colonists' own lives, counted (docs/review-lives-2.md): every personal story, wish, life goal, ambition, moment
between people, shared memory, quirk and dream, sorted by the skill it is about, the passion it asks for, the age of the
one it comes to, the land and the season it belongs to, the colony's age its lines are written for, and what it pays off.
Then the near-duplicates of one frame (the same worker asked for the same thing, or nearly the same words), and the pieces
whose trigger can never be true with the frame's own gates (a story whose least days are more than its most, a gate that
times out before it may open, an age nobody can be, a memory, a hediff or a spark that names nothing in the player's game,
a skill level past 20, a quirk with nothing to bring it, a child's dream or story whose wish or worker is for the grown).

Beside Tools/lives_impact_audit.py: it reads the defs (their parents resolved) and the code with that audit's own readers,
and takes what a wish, a life goal, a story and an ambition pay off from its measure.

How a piece's skill is read, first that answers: its own fields (a life goal's skill, a passion asked for, a work type, an
effect's or a goal's skill, a gate's record); then the skill its worker's code names (one or two); then its words (label,
summary, description, goal). A season is the piece's own (a field, its worker's code, its label or summary) or only a line
tagged for it. A land is read from its words, from its worker's code where it asks Rimfolk's lands for one by name
(Lands.Of(map) with "jungle", "coast"...), or from a line told only on that land ([land:x]); the young and the old from any of
its roles' ages, the second one's too. A rough reading, as the content rounds' own counts were, but the gaps are plain.

A retired piece (Tools/lives_coverage_retired.txt: "defName why") is kept loadable for old saves but never comes; it is
left out of the counts and checked to stay so.

Usage: python3 Tools/lives_coverage.py [--print table|seasons|lands|ages|eras|pays|dups|never|list FRAME] [--write] [--check]
  (no flags: the counts; --write rewrites docs/review-lives-2.md's measured part between its markers; --check exits 1 when
  a trigger can never be true or a retired piece can come again)
"""
import importlib.util
import os
import re
import sys
from collections import Counter, defaultdict

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(HERE, "docs", "review-lives-2.md")
RETIRED = os.path.join(HERE, "Tools", "lives_coverage_retired.txt")
BEGIN = "<!-- lives_coverage: begin -->"
END = "<!-- lives_coverage: end -->"


def load_audit():
    spec = importlib.util.spec_from_file_location("lives_impact_audit", os.path.join(HERE, "Tools", "lives_impact_audit.py"))
    mod = importlib.util.module_from_spec(spec)
    saved = sys.argv
    sys.argv = [saved[0]]
    try:
        spec.loader.exec_module(mod)
    finally:
        sys.argv = saved
    return mod


la = load_audit()
ia = la.ia
text_of = la.text_of

FRAMES = [
    ("stories", "Personal stories", "ArcDef", ["label", "summary"]),
    ("wishes", "Wishes", "WishDef", ["label", "description", "fulfilledWhen"]),
    ("goals", "Life goals", "AspirationDef", ["label", "goal", "deed"]),
    ("ambitions", "Ambitions", "AmbitionDef", ["label", "description"]),
    ("moments", "Moments between people", "SocialEventDef", ["label", "note"]),
    ("memories", "Shared memories", "SharedMemoryDef", ["label", "text"]),
    ("quirks", "Quirks", "QuirkDef", ["label", "description", "effect"]),
    ("dreams", "Dreams", "DreamDef", ["label"]),
]

SKILLS = ["Plants", "Cooking", "Mining", "Construction", "Crafting", "Artistic", "Medicine", "Social", "Intellectual", "Shooting", "Melee", "Animals"]
SKILL_NAMES = {"Plants": "growing", "Cooking": "cooking", "Mining": "mining", "Construction": "building", "Crafting": "crafting", "Artistic": "art",
               "Medicine": "doctoring", "Social": "talk", "Intellectual": "study", "Shooting": "shooting and the hunt", "Melee": "fighting up close",
               "Animals": "animals"}
WORK_SKILL = {"Growing": "Plants", "PlantCutting": "Plants", "Cooking": "Cooking", "Mining": "Mining", "Construction": "Construction",
              "Crafting": "Crafting", "Smithing": "Crafting", "Tailoring": "Crafting", "Art": "Artistic", "Doctor": "Medicine",
              "Research": "Intellectual", "Hunting": "Shooting", "Handling": "Animals", "Warden": "Social"}
RECORD_SKILL = [(r"^Plants|Harvest|Sow", "Plants"), (r"^Meals|Cook", "Cooking"), (r"Mined|^CellsMined|Mining", "Mining"),
                (r"Constructed|^Things.*Built|Built", "Construction"), (r"Crafted|^ThingsCrafted", "Crafting"), (r"Art|Sculpt", "Artistic"),
                (r"Tended|Operations|Rescued|Medic", "Medicine"), (r"Prisoners|Recruited|Chatted|Negotiat", "Social"),
                (r"Research|Studied|Read", "Intellectual"), (r"KillsAnimals|Hunt", "Shooting"), (r"Tame|Animals|Trained", "Animals")]
SKILL_WORDS = {
    "Plants": r"grow(?:s|ing|er|ers|n)?|crops?|fields?|harvest\w*|sow\w*|garden\w*|seeds?|orchard\w*|farm\w*|reeve|berries|fruit",
    "Cooking": r"cook\w*|meals?|kitchen\w*|stoves?|bak\w+|brew\w*|dish(?:es)?|larder|recipes?|pemmican|smokehouse|pantry",
    "Mining": r"mine[sdr]?|mining|miners?|dig(?:s|ging)?|dug|seams?|rock ?face|quarr\w+|ore",
    "Construction": r"build(?:s|ing|er|ers)?|built|walls?|floors?|roof\w*|rafters|construct\w*|masons?|paths?",
    "Crafting": r"craft\w*|benches|tailor\w*|smith\w*|forge\w*|sew\w*|weav\w+|tools?|makers?|mend\w*|coats?",
    "Artistic": r"art|arts|artists?|sculpt\w*|carv\w+|paint\w*|statues?|masterwork\w*",
    "Medicine": r"doctor\w*|heal\w*|tend\w*|medicine|sick\w*|wounds?|surger\w+|infirmary|nurs\w+|patients?",
    "Social": r"talk\w*|speak\w*|speech\w*|persuad\w+|recruit\w*|warden|negotiat\w+|haggl\w+|newcomers?|letters?|stories|storyteller",
    "Intellectual": r"stud\w+|research\w*|books?|read(?:s|ing)?|scholar\w*|learn\w*|lessons?|schools?",
    "Shooting": r"shoot\w*|hunt\w*|bows?|rifles?|marksman\w*|guns?|archer\w*|game",
    "Melee": r"spar\w*|swords?|melee|blades?|brawl\w*|duel\w*|bouts?",
    "Animals": r"animals?|tam\w+|train\w*|herds?|pets?|hounds?|dogs?|horses?|beasts?|pens?|flock\w*|familiar",
}
SKILL_RE = {k: re.compile(r"\b(?:" + v + r")\b", re.I) for k, v in SKILL_WORDS.items()}
SEASONS = ["spring", "summer", "autumn", "winter"]
SEASON_WORDS = {"spring": r"spring", "summer": r"summer|midsummer|heat ?wave", "autumn": r"autumn|harvest-?home|fall(?:en)? leaves",
                "winter": r"winter|midwinter|snow\w*|frost\w*|cold coming"}
SEASON_CODE = {"spring": r"Season\.Spring|SpringNow|\bSpring\(", "summer": r"Season\.Summer|SummerNow|\bSummer\(|PermanentSummer",
               "autumn": r"Season\.Fall|\bAutumn\(|FallNow", "winter": r"Season\.Winter|WinterNow|\bWinter\(|PermanentWinter"}
SEASON_TAG = {"spring": ["[spring]"], "summer": ["[summer]", "[hot]"], "autumn": ["[fall]", "[autumn]"], "winter": ["[winter]", "[snow]"]}
LANDS = {"the coast": r"coast\w*|shores?|beach\w*|tides?|sea\b|seaside", "lakes and rivers": r"lakes?|ponds?|rivers?|streams?|fishing|the water",
         "mountains and hills": r"mountain\w*|hills?|hilly|caves?|cliffs?", "desert": r"desert\w*|dunes?|sand\w*",
         "jungle and forest": r"jungle\w*|rainforest|forests?|woods\b|woodland", "the cold lands": r"tundra|ice sheet|frozen|glacier\w*",
         "wet land": r"swamp\w*|marsh\w*|bog\w*|mud\w*|wetland"}
LAND_RE = {k: re.compile(r"\b(?:" + v + r")", re.I) for k, v in LANDS.items()}
# The game's lands by Rimfolk's own words for them (Strangers/Lands.cs): a worker that asks Lands.Of(map) for one, or a line
# tagged [land:x] (told only on that land), reads that land.
LAND_TAGS = {"coast": ["the coast"], "lake": ["lakes and rivers"], "river": ["lakes and rivers"], "mountains": ["mountains and hills"],
             "hills": ["mountains and hills"], "caves": ["mountains and hills"], "canyon": ["mountains and hills"], "cliffs": ["mountains and hills"],
             "desert": ["desert"], "jungle": ["jungle and forest"], "forest": ["jungle and forest"], "boreal": ["jungle and forest", "the cold lands"],
             "tundra": ["the cold lands"], "swamp": ["wet land"]}
ERAS = ["tribal", "medieval", "industrial", "spacer"]
PAYS = ["practice or a skill", "a thing or a place", "people (ties, opinion)", "needs and rest", "trust and the colony's state", "animals",
        "research", "health", "a wish", "a memory and words only"]


def lines_of(el):
    """Every line of text under a def (its tagged lines included)."""
    out = []
    for node in el.iter():
        if node.text and node.text.strip() and node.tag in ("li", "summary", "description", "label", "goal", "deed", "text", "note", "effect"):
            out.append(node.text.strip())
    return out


def worker_code(code, el):
    w = text_of(el, "workerClass").split(".")[-1]
    return la.worker_bodies(code, w) if w else ""


_raw = {}


def raw_class(code, name):
    """A class's text as written, its strings kept (the code reader blanks them), comments out: for the lands a worker names."""
    if name in _raw:
        return _raw[name]
    c = code.classes.get(name)
    out = ""
    if c:
        try:
            with open(os.path.join(HERE, c["file"]), encoding="utf-8-sig") as fh:
                s = re.sub(r"//[^\n]*|/\*.*?\*/", " ", fh.read(), flags=re.S)
            m = re.search(r"\bclass\s+" + re.escape(name) + r"\b[^{]*\{", s)
            if m:
                out = ia.block(s, m.end() - 1)
        except OSError:
            pass
    _raw[name] = out
    return out


def worker_words(code, el):
    """A worker's code with its bases', strings kept: the land it asks Lands.Of for by name ("jungle", "coast")."""
    base = text_of(el, "workerClass").split(".")[-1]
    out, seen = "", 0
    while base in code.classes and seen < 6:
        out += raw_class(code, base)
        base = code.classes[base]["base"]
        seen += 1
    return out


class Piece:
    def __init__(self, frame, name, path, el):
        self.frame = frame
        self.name = name
        self.path = path
        self.el = el
        self.skills = set()
        self.how = ""  # where the skill was read: fields, code, words
        self.passion = set()
        self.ages = set()
        self.lands = set()
        self.seasons = set()
        self.season_lines = set()
        self.eras = set()
        self.pays = set()
        self.text = ""
        self.retired = False


def role_skills(el, out):
    for path in ("who/passion", "who/bestAt", "dreamer/passion", "dreamer/bestAt", "roleA/passion", "roleB/passion", "roleA/bestAt", "roleB/bestAt"):
        v = text_of(el, path)
        if v:
            out.add(v)


def field_skills(frame, el):
    out = set()
    role_skills(el, out)
    for path in ("skill", "goals/li/skill", "workType"):
        for n in el.findall(path):
            if n.text and n.text.strip():
                v = n.text.strip()
                out.add(WORK_SKILL.get(v, v))
    for n in el.findall("sameWork/li") + el.findall("practice/li"):
        if n.text and n.text.strip() in WORK_SKILL:
            out.add(WORK_SKILL[n.text.strip()])
    for n in el.iter("skill"):
        if n.text and n.text.strip() in SKILLS:
            out.add(n.text.strip())
    for n in el.iter("record"):
        for pat, sk in RECORD_SKILL:
            if n.text and re.search(pat, n.text.strip()):
                out.add(sk)
                break
    return {s for s in out if s in SKILLS}


def passions(el):
    out = set()
    for path in ("who/passion", "dreamer/passion", "roleA/passion", "roleB/passion"):
        v = text_of(el, path)
        if v:
            out.add(v)
    return out


def ages(frame, el, words):
    out = set()
    child = any(text_of(el, p).lower() == "true" for p in ("who/child", "dreamer/child", "roleA/child", "roleB/child", "wants/child"))
    if child or (text_of(el, "children").lower() == "true" and frame in ("goals", "dreams", "quirks", "moments", "stories")):
        out.add("children")
    for path in ("minAge", "who/minAge", "dreamer/minAge", "roleA/minAge", "roleB/minAge"):
        try:
            if float(text_of(el, path) or 0) >= 50:
                out.add("the old")
        except ValueError:
            pass
    for path in ("who/maxAge", "dreamer/maxAge", "roleA/maxAge", "roleB/maxAge"):
        try:
            v = float(text_of(el, path) or 9999)
            if v <= 20:
                out.add("the young")
        except ValueError:
            pass
    if re.search(r"\b(elder|old age|grey|grandparent)\b", words, re.I):
        out.add("the old")
    if re.search(r"\b(teen\w*|youngster)\b", words, re.I):
        out.add("the young")
    if not child:
        out.add("grown")
    return out


def pays_of(frame, el, name, res, code, defs):
    """What it pays off, in a few buckets (the audit's own measure for the four big frames)."""
    kinds = set()
    if frame == "wishes":
        w = res["wishes"].get(name)
        if w:
            kinds |= w.kinds
            if w.mood and w.mood[0] > 0:
                kinds.add("mood")
            if w.lasting:
                kinds.add("buildings")
    elif frame == "goals":
        g = res["goals"].get(name)
        kinds.add("skill" if g and g.mark else "mood")
    elif frame == "stories":
        s = res["stories"].get(name)
        if s:
            kinds |= s.end_kinds | s.all_kinds
    elif frame == "ambitions":
        a = res["ambitions"].get(name)
        if a:
            kinds |= a.scene_kinds
    else:
        k, _ = ia.effect_set(code, el.findall("effects/li"))
        kinds |= k
        for t in [text_of(el, "thought")] + [text_of(li, "thought") for li in el.findall("effects/li")]:
            if t:
                kinds |= la.instead_of(defs, t)
                kinds.add("mood")
        if text_of(el, "wish"):
            kinds.add("wish")
        if text_of(el, "changeTie") or text_of(el, "tie") and frame == "moments":
            kinds.add("relations")
        if text_of(el, "hediff"):
            kinds.add("health")
        if frame == "memories":
            kinds.add("relations")
        if text_of(el, "omen/incident"):
            kinds.add("later")
    out = set()
    for k in kinds:
        if k in ("skill",):
            out.add("practice or a skill")
        elif k in ("items", "buildings", "map", "work", "goodwill"):
            out.add("a thing or a place")
        elif k in ("relations", "people"):
            out.add("people (ties, opinion)")
        elif k == "needs":
            out.add("needs and rest")
        elif k in ("state",):
            out.add("trust and the colony's state")
        elif k == "animals":
            out.add("animals")
        elif k == "research":
            out.add("research")
        elif k == "health":
            out.add("health")
        elif k == "wish":
            out.add("a wish")
    if not out:
        out.add("a memory and words only")
    return out


def read_retired():
    out = {}
    if os.path.exists(RETIRED):
        for line in open(RETIRED, encoding="utf-8"):
            line = line.strip()
            if line and not line.startswith("#"):
                name, _, why = line.partition(" ")
                out[name] = why.strip()
    return out


def gather():
    defs = la.Defs()
    code = ia.Code()
    counted = la.Counted(defs, la.code_text())
    res = {
        "wishes": {w.defname: w for w in la.measure_wishes(defs, code)},
        "goals": {g.defname: g for g in la.measure_goals(defs, code, counted)},
        "stories": {s.defname: s for s in la.measure_stories(defs, code, counted)},
        "ambitions": {a.defname: a for a in la.measure_ambitions(defs, code, counted)},
    }
    retired = read_retired()
    pieces = []
    for key, _, tag, fields in FRAMES:
        for rel, el in defs.of(tag):
            name = text_of(el, "defName")
            if not name:
                continue
            p = Piece(key, name, rel, el)
            p.retired = name in retired
            words = " ".join(text_of(el, f) for f in fields)
            if key == "moments":
                words += " " + " ".join(text_of(li) for li in el.findall("texts/li")[:2])
            if key == "dreams":
                words += " " + " ".join(text_of(li) for li in el.findall("lines/plain/li")[:2])
            p.text = words
            wc = worker_code(code, el)
            sk = field_skills(key, el)
            p.how = "fields"
            if not sk and wc:
                named = set(re.findall(r"SkillDefOf\.(\w+)", wc)) & set(SKILLS)
                if 0 < len(named) <= 2:
                    sk = named
                    p.how = "code"
            if not sk:
                sk = {s for s, rx in SKILL_RE.items() if rx.search(words)}
                p.how = "words"
            p.skills = sk
            p.passion = passions(el)
            p.ages = ages(key, el, words)
            p.lands = {k for k, rx in LAND_RE.items() if rx.search(words)}
            if re.search(r"Hilliness|IsCoastal|CoastalTile|LandMath\.Hilly", wc):
                p.lands.add("mountains and hills" if "Hilliness" in wc or "Hilly" in wc else "the coast")
            if wc and re.search(r"Lands\.(?:Of|Fits)\(", wc):
                for word in re.findall(r'"(' + "|".join(LAND_TAGS) + r')"', worker_words(code, el)):
                    p.lands.update(LAND_TAGS[word])
            for word in re.findall(r"\[[^\]]*?\bland:(\w+)", "\n".join(lines_of(el))):
                p.lands.update(LAND_TAGS.get(word, []))
            own = {s.lower() for s in (text_of(li) for li in el.findall("seasons/li")) if s}
            own = {"autumn" if s == "fall" else s for s in own}
            for s in SEASONS:
                if re.search(r"\b(?:" + SEASON_WORDS[s] + r")\b", words, re.I) or (wc and re.search(SEASON_CODE[s], wc)):
                    own.add(s)
            p.seasons = {s for s in own if s in SEASONS}
            body = "\n".join(lines_of(el))
            p.season_lines = {s for s in SEASONS if any(t in body for t in SEASON_TAG[s])}
            p.eras = {e for e in ERAS if "[" + e + "]" in body}
            if "[lowtech]" in body:
                p.eras |= {"tribal", "medieval"} & set() or set()
            p.pays = pays_of(key, el, name, res, code, defs)
            pieces.append(p)
    return defs, code, pieces, retired


# ---------------- Near-duplicates ----------------

STOP = set("a an the and or of to in on for with at by from is are be it its their them they his her he she i my me we our you your this that "
           "someone something somebody who what when as into out up over one ones colony colony's colonist colonists people person "
           "pawn pawn_namedef other_namedef other_objective other_pronoun for_namedef for_objective namedef dreamt dream dreamed "
           "about like just still then were was had have been there here".split())


def content_words(s):
    return {w for w in re.findall(r"[a-z]+", s.lower()) if w not in STOP and len(w) > 2}


def signature(p):
    """What a piece asks for and gives, as one string: two of one frame with the same are the same piece."""
    el = p.el
    w = text_of(el, "workerClass").split(".")[-1]
    if p.frame == "wishes":
        wants = el.find("wants")
        return (w, ia.ET.tostring(wants, encoding="unicode") if wants is not None else "") if w.startswith("WishWorker_") else None
    if p.frame == "goals":
        who = el.find("who")
        return (w, text_of(el, "skill"), text_of(el, "record"), text_of(el, "counter"), text_of(el, "office"), text_of(el, "feeling"),
                text_of(el, "heartNeed"), text_of(el, "tie"), text_of(el, "children"), text_of(el, "amount"), text_of(el, "level"), text_of(el, "minAge"),
                " ".join(ia.ET.tostring(who, encoding="unicode").split()) if who is not None else "")
    if p.frame == "ambitions":
        return tuple(sorted(ia.ET.tostring(li, encoding="unicode") for li in el.findall("goals/li")))
    if p.frame == "quirks":
        return (text_of(el, "condition"), text_of(el, "workType"), text_of(el, "hediff"), text_of(el, "thought"))
    if p.frame == "dreams":
        wish = text_of(el, "wish")
        return ("wish", wish, text_of(el, "dreamer/passion")) if wish else None
    return None


def duplicates(pieces):
    by = defaultdict(list)
    for p in pieces:
        if p.retired:
            continue
        sig = signature(p)
        if sig is not None and any(sig if isinstance(sig, tuple) else [sig]):
            by[(p.frame, sig)].append(p)
    same = [(k[0], v) for k, v in by.items() if len(v) > 1]
    near = []
    for key, _, _, _ in FRAMES:
        lst = [p for p in pieces if p.frame == key and not p.retired]
        cw = {p.name: content_words(p.text) for p in lst}
        for i in range(len(lst)):
            a = cw[lst[i].name]
            if len(a) < 3:
                continue
            for j in range(i + 1, len(lst)):
                b = cw[lst[j].name]
                if len(b) < 3:
                    continue
                inter = len(a & b)
                score = inter / float(len(a | b))
                if score >= 0.5 and inter >= 4:
                    near.append((key, score, lst[i], lst[j]))
    near.sort(key=lambda x: (-x[1], x[0]))
    return same, near


# ---------------- Never true ----------------

def thought_names(defs):
    return set(defs.by_name["ThoughtDef"].keys()) | la.catalogue("ThoughtDef")


def hediff_names(defs):
    return set(defs.by_name["HediffDef"].keys()) | la.catalogue("HediffDef")


def exists(name, names):
    if name.endswith("*"):
        return any(n.startswith(name[:-1]) for n in names)
    return name in names


def num(el, path, default):
    try:
        v = text_of(el, path)
        return float(v) if v else default
    except ValueError:
        return default


GROWN_ONLY = re.compile(r"Round4Lives\.Grown\(\s*pawn\s*\)|Grown\(\s*p\s*\)|DevelopmentalStage\.Juvenile\(\)\)\s*(?:yield break|return null)")


def never(defs, code, pieces):
    thoughts = thought_names(defs)
    hediffs = hediff_names(defs)
    out = []
    for p in pieces:
        el = p.el
        why = []
        # The roles: an age nobody can be.
        for role in ("who", "dreamer", "roleA", "roleB"):
            r = el.find(role)
            if r is None:
                continue
            lo, hi = num(r, "minAge", 0.0), num(r, "maxAge", 9999.0)
            if lo > hi:
                why.append("%s: at least %g years old and at most %g" % (role, lo, hi))
            if text_of(r, "child").lower() == "true" and lo >= 13:
                why.append("%s: a child of %g or more (children are under 13)" % (role, lo))
            for t in r.findall("thoughts/li"):
                if t.text and not exists(t.text.strip(), thoughts):
                    why.append("%s: waits on the memory %s, which is in no active mod" % (role, t.text.strip()))
        # Memories, hediffs and sparks that name nothing in the player's game.
        for path in ("afterThoughts/li", "aMemories/li", "bMemories/li", "triggers/li/thoughts/li"):
            for t in el.findall(path):
                if t.text and not exists(t.text.strip(), thoughts):
                    why.append("after the memory %s, which is in no active mod" % t.text.strip())
        for path in ("hediffs/li", "whileIll/li", "sharedAilment/li", "triggers/li/hediffs/li"):
            for t in el.findall(path):
                if t.text and not exists(t.text.strip(), hediffs):
                    why.append("with the condition %s, which is in no active mod" % t.text.strip())
        for s in el.findall("sparks/li"):
            v = (s.text or "").strip()
            if v.startswith("thought:") and not exists(v[8:], thoughts):
                why.append("sparked by the memory %s, which is in no active mod" % v[8:])
        if p.frame == "goals":
            if text_of(el, "skill") or "Skill" in text_of(el, "workerClass"):
                if num(el, "level", 15) > 20:
                    why.append("a skill level of %g (20 is the most)" % num(el, "level", 15))
            lo, hi = num(el, "minAge", 0.0), num(el, "who/maxAge", 9999.0)
            if lo > hi:
                why.append("for someone of %g or more, and of %g at most" % (lo, hi))
        if p.frame == "ambitions":
            for li in el.findall("goals/li"):
                if num(li, "level", 0) > 20:
                    why.append("a goal of skill level %g (20 is the most)" % num(li, "level", 0))
        if p.frame == "stories":
            least = 0.0
            for i, st in enumerate(el.findall("stages/li")):
                g = st.find("gate")
                if g is None:
                    continue
                lo = num(g, "minDays", 1.0)
                kind = text_of(g, "kind", "Time")
                need = max(lo, num(g, "days", 3.0)) if kind == "Time" else lo
                least += need
                to = num(g, "timeoutDays", 30.0)
                if to < need and text_of(g, "timeoutPasses").lower() != "true" and not g.findall("or/li"):
                    why.append("stage %d times out after %g days before it may open (%g)" % (i, to, need))
                for sk in g.iter("level"):
                    if num(g, "level", 0) > 20:
                        why.append("stage %d waits for skill level %g" % (i, num(g, "level", 0)))
                        break
            if least > num(el, "maxDays", 60.0):
                why.append("its stages need %g days at least and it ends at %g" % (least, num(el, "maxDays", 60.0)))
            if text_of(el, "who/child").lower() == "true":
                owner, bodies = code.method(text_of(el, "workerClass").split(".")[-1], "Candidate")
                if any(GROWN_ONLY.search(b) for b in bodies):
                    why.append("for a child, and its worker takes only the grown")
        if p.frame == "quirks":
            has = any(el.findall(x + "/li") for x in ("afterThoughts", "afterSeen", "whileIll")) \
                  or any(text_of(el, x).lower() == "true" for x in ("afterBattle", "afterDowned", "afterOmen", "byNature", "afterHurt"))
            practice = bool(el.findall("practice/li"))
            if text_of(el, "onlyFromPractice").lower() == "true" and not practice:
                why.append("comes only from its work, and names no work")
            elif not has and not practice:
                # Given by name from somewhere else (a story, an answer) counts as a way in.
                if not given_by_name(p.name, code):
                    why.append("nothing brings it (no trigger, no work, and nothing gives it by name)")
        if p.frame == "dreams":
            wish = text_of(el, "wish")
            child_only = text_of(el, "dreamer/child").lower() == "true"
            if wish and child_only:
                w = defs.get("WishDef", wish)
                wc = worker_code(code, w) if w is not None else ""
                if w is not None and GROWN_ONLY.search(wc):
                    why.append("a child's dream, and its wish %s is only for the grown" % wish)
        if p.retired and not retired_ok(p):
            why.append("retired, and can still come (its weight is not 0)")
        if why:
            out.append((p, why))
    return out


_given = {}


def given_by_name(name, code):
    if not _given:
        joined = "\n".join(c["body"] for c in code.classes.values())
        _given["code"] = joined
        xml = []
        for root, _, files in os.walk(os.path.join(HERE, "Defs")):
            for f in files:
                if f.endswith(".xml"):
                    xml.append(open(os.path.join(root, f), encoding="utf-8").read())
        _given["xml"] = "\n".join(xml)
    return ('"' + name + '"') in _given["code"] or ("<quirk>" + name + "</quirk>") in _given["xml"] or (">" + name + "<") in _given["xml"].replace(
        "<defName>" + name + "<", "")


def retired_ok(p):
    return num(p.el, "weight", 1.0) <= 0


# ---------------- The report ----------------

def live(pieces, frame=None):
    return [p for p in pieces if not p.retired and (frame is None or p.frame == frame)]


def table(pieces, attr, cols):
    rows = []
    for key, label, _, _ in FRAMES:
        lst = live(pieces, key)
        c = Counter()
        for p in lst:
            for v in getattr(p, attr):
                c[v] += 1
        rows.append((label, len(lst), [c[x] for x in cols]))
    return rows


def md_table(head, rows, names=None):
    names = names or head
    out = ["| Frame | All | " + " | ".join(names) + " |", "|---|---|" + "---|" * len(names)]
    for label, n, vals in rows:
        out.append("| %s | %d | %s |" % (label, n, " | ".join(str(v) for v in vals)))
    return out


def gaps(pieces):
    """The empty and the crowded: per frame, the skills no piece is about and the skill with the most."""
    out = []
    for key, label, _, _ in FRAMES:
        lst = live(pieces, key)
        c = Counter(s for p in lst for s in p.skills)
        empty = [SKILL_NAMES[s] for s in SKILLS if c[s] == 0]
        few = [SKILL_NAMES[s] for s in SKILLS if 0 < c[s] <= max(1, len(lst) // 40)]
        top = c.most_common(2)
        out.append((label, empty, few, [(SKILL_NAMES[s], n) for s, n in top]))
    return out


def report(defs, code, pieces, retired):
    same, near = duplicates(pieces)
    nev = never(defs, code, pieces)
    out = [BEGIN, "",
           "Measured by `python3 Tools/lives_coverage.py --write` (this part between the markers is rewritten each run; the",
           "review's own notes are outside them). A piece counts once under each skill, season, land, age and pay-off it has;",
           "retired pieces (`Tools/lives_coverage_retired.txt`) are left out.", ""]
    out.append("### By skill")
    out.append("")
    out += md_table(SKILLS, table(pieces, "skills", SKILLS), [SKILL_NAMES[s] for s in SKILLS])
    out.append("")
    out.append("Read from the fields for %d pieces, the worker's code for %d, the words for %d (none for %d)." % (
        sum(1 for p in live(pieces) if p.how == "fields" and p.skills), sum(1 for p in live(pieces) if p.how == "code"),
        sum(1 for p in live(pieces) if p.how == "words" and p.skills), sum(1 for p in live(pieces) if not p.skills)))
    out.append("")
    out.append("### Asking for a passion")
    out.append("")
    out.append("Read from the fields only (a role's passion); the stories and wishes that ask for one do so in their workers' code.")
    out.append("")
    out += md_table(SKILLS, table(pieces, "passion", SKILLS), [SKILL_NAMES[s] for s in SKILLS])
    out.append("")
    out.append("### By season (bound to it: a field, the worker's code or its label; a line tagged for it in brackets)")
    out.append("")
    rows = []
    for key, label, _, _ in FRAMES:
        lst = live(pieces, key)
        rows.append((label, len(lst), ["%d (%d)" % (sum(1 for p in lst if s in p.seasons), sum(1 for p in lst if s in p.season_lines)) for s in SEASONS]))
    out += md_table(SEASONS, rows)
    out.append("")
    out.append("### By land (its words, its worker's code, or a line told only on that land)")
    out.append("")
    out += md_table(list(LANDS), table(pieces, "lands", list(LANDS)))
    out.append("")
    out.append("### By age of the one it comes to, and the colony's age of its lines")
    out.append("")
    ages_cols = ["children", "the young", "grown", "the old"]
    rows = []
    for key, label, _, _ in FRAMES:
        lst = live(pieces, key)
        rows.append((label, len(lst), [sum(1 for p in lst if a in p.ages) for a in ages_cols] + [sum(1 for p in lst if e in p.eras) for e in ERAS]))
    out += md_table(ages_cols + ERAS, rows, ages_cols + ["lines " + e for e in ERAS])
    out.append("")
    out.append("### What it pays off")
    out.append("")
    out.append("A wish's own pay-off is the thing asked for (counted under a thing or a place only when it stays and is watched); a")
    out.append("life goal's is the skill it marks, or for a goal of the heart the inspiration and the toast every goal gives.")
    out.append("")
    out += md_table(PAYS, table(pieces, "pays", PAYS))
    out.append("")
    out.append("### Empty and crowded skills")
    out.append("")
    for label, empty, few, top in gaps(pieces):
        out.append("- %s: %s; %s; most about %s." % (
            label, "none about " + ", ".join(empty) if empty else "every skill has some", "one or two about " + ", ".join(few) if few else "none with only one or two",
            ", ".join("%s (%d)" % t for t in top)))
    out.append("")
    out.append("### The same piece twice (%d groups)" % len(same))
    out.append("")
    if not same:
        out.append("None.")
    for frame, lst in same:
        out.append("- %s: %s" % (frame, ", ".join("`%s`" % p.name for p in lst)))
    out.append("")
    out.append("### Nearly the same words (%d pairs, read by hand)" % len(near))
    out.append("")
    if not near:
        out.append("None.")
    for frame, score, a, b in near[:60]:
        out.append("- %s, %.2f: `%s` and `%s`" % (frame, score, a.name, b.name))
    out.append("")
    out.append("### A trigger that can never be true (%d)" % len(nev))
    out.append("")
    if not nev:
        out.append("None.")
    for p, why in nev:
        out.append("- `%s` (%s): %s" % (p.name, p.frame, "; ".join(why)))
    out.append("")
    out.append("### Retired (%d)" % len(retired))
    out.append("")
    if not retired:
        out.append("None.")
    for name, why in sorted(retired.items()):
        out.append("- `%s`: %s" % (name, why))
    out.append("")
    out.append(END)
    return out


def counts_line(pieces):
    c = Counter(p.frame for p in live(pieces))
    return ", ".join("%s %d" % (label.lower(), c[key]) for key, label, _, _ in FRAMES)


def main():
    args = sys.argv[1:]
    defs, code, pieces, retired = gather()
    print("pieces:", counts_line(pieces), "(%d retired)" % sum(1 for p in pieces if p.retired))
    same, near = duplicates(pieces)
    nev = never(defs, code, pieces)
    print("the same piece twice: %d groups; nearly the same words: %d pairs; a trigger never true: %d" % (len(same), len(near), len(nev)))
    if "--print" in args:
        what = args[args.index("--print") + 1]
        if what == "table":
            for label, n, vals in table(pieces, "skills", SKILLS):
                print("%-26s %4d  %s" % (label, n, " ".join("%s %d" % (SKILL_NAMES[s][:8], v) for s, v in zip(SKILLS, vals))))
        elif what in ("seasons", "lands", "ages", "eras", "pays"):
            cols = {"seasons": SEASONS, "lands": list(LANDS), "ages": ["children", "the young", "grown", "the old"], "eras": ERAS, "pays": PAYS}[what]
            for label, n, vals in table(pieces, what if what != "ages" else "ages", cols):
                print("%-26s %4d  %s" % (label, n, "; ".join("%s %d" % (c, v) for c, v in zip(cols, vals))))
        elif what == "dups":
            for frame, lst in same:
                print("SAME", frame, " ".join(p.name for p in lst))
            for frame, score, a, b in near:
                print("NEAR %-10s %.2f %s | %s" % (frame, score, a.name, b.name))
        elif what == "never":
            for p, why in nev:
                print(p.name, p.frame, "; ".join(why))
        elif what == "list":
            frame = args[args.index("list") + 1] if "list" in args and args.index("list") + 1 < len(args) else None
            for p in pieces:
                if frame and p.frame != frame:
                    continue
                print("%-46s %-9s skills %-28s via %-6s pass %-16s ages %-22s seasons %-20s lands %-20s pays %s%s" % (
                    p.name, p.frame, ",".join(sorted(p.skills)) or "-", p.how, ",".join(sorted(p.passion)) or "-", ",".join(sorted(p.ages)),
                    ",".join(sorted(p.seasons)) or "-", ",".join(sorted(p.lands)) or "-", ",".join(sorted(p.pays)), " RETIRED" if p.retired else ""))
    if "--write" in args:
        body = "\n".join(report(defs, code, pieces, retired))
        old = open(OUT, encoding="utf-8").read() if os.path.exists(OUT) else "# Second review of the colonists' own lives\n\n"
        if BEGIN in old and END in old:
            new = old[:old.index(BEGIN)] + body + old[old.index(END) + len(END):]
        else:
            new = old.rstrip() + "\n\n" + body + "\n"
        open(OUT, "w", encoding="utf-8").write(new)
        print("Wrote", os.path.relpath(OUT, HERE))
    if "--check" in args and nev:
        for p, why in nev:
            print("NEVER", p.name, "; ".join(why))
        sys.exit(1)


if __name__ == "__main__":
    main()
