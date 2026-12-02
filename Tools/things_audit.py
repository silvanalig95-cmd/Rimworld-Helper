#!/usr/bin/env python3
"""The things and buildings Rimfolk adds, read as the game would use them (docs/review-things-buildings.md).

Reads every ThingDef (buildings, items, meals, the ethereal), FleckDef, EffecterDef, RecipeDef, WorkGiverDef and JobDef in
Rimfolk's Defs, each with its abstract parents (Rimfolk's own, and what the game's BuildingBase, MealCooked and
CookMealBase give), and checks that each can be used:
- a texture: every graphicData texPath resolves to a file under Textures/ (Graphic_Multi's four sides, a folder for
  Graphic_Random and the like);
- a building is a building to the game (its category, selectable), comes onto the map somehow (a designation category the
  game has, or Rimfolk's code naming it), has research or none on purpose, materials the game has, and hit points,
  beauty and flammability in the range of the game's own; a building that can be packed up (minifiedDef) is stored under
  a thing category of the base game;
- an item has a market value, a mass, a stack limit, hit points and a thing category of the base game;
- a recipe's bench (or race) exists, its ingredients, products, research and skill exist;
- a work giver's and a job's class is in Rimfolk's code, its work type is the game's, and every job is started somewhere;
- every fleck and effecter is used.
"Exists" means in Rimfolk's own Defs, in the base game (the catalogue's ludeon.rimworld rows, docs/player-mods/defs.tsv.gz)
or in a DLC behind its MayRequire. A def of another mod's is never needed by these.

It also sorts the DefValidator's warnings ("make sure it exists in vanilla") against the same catalogue (--warnings):
a name of the base game, of a DLC behind its MayRequire, of Rimfolk's own (a list the validator can't read), of a mod
behind its MayRequire; or a real problem: a DLC's or a mod's def with no MayRequire, or a name nobody has.

    python3 Tools/things_audit.py                    # the counts and every problem; exits 1 on a problem
    python3 Tools/things_audit.py --print things     # or recipes, givers, jobs, effects (one line each)
    python3 Tools/things_audit.py --warnings LOG     # the DefValidator's output (LOG) sorted; exits 1 on a real problem
    python3 Tools/things_audit.py --write            # the measured part of docs/review-things-buildings.md

Pure standard library; no game or build needed.
"""
import csv
import gzip
import os
import re
import sys
import xml.etree.ElementTree as ET
import xml.parsers.expat as expat
from collections import Counter, defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SELF = "silvanalig.colonycouncil"
OUT = os.path.join(ROOT, "docs", "review-things-buildings.md")
BEGIN, END = "<!-- things_audit: begin -->", "<!-- things_audit: end -->"

def _li(text):
    e = ET.Element("li")
    e.text = text
    return e


# What the game's abstract parents give that these checks read (Core's Buildings_Base.xml, Items_Food.xml).
VANILLA_PARENTS = {
    "BuildingBase": {"category": "Building", "selectable": "true", "drawerType": "MapMeshAndRealTime", "thingClass": "Building"},
    "MealCooked": {"category": "Item", "selectable": "true", "thingClass": "ThingWithComps", "stackLimit": "10", "thingCategories": [_li("FoodMeals")],
                   "statBases": {"MaxHitPoints": "50", "Mass": "0.44", "Flammability": "0.6"}, "ingestible": "yes"},
    "CookMealBase": {},
}

# Defs kept only so an older save loads (Defs/Misc/Rimfolk_Retired.xml): nothing makes them any more, on purpose.
RETIRED = "Rimfolk_Retired.xml"

# The game's designation categories (Core, and the DLCs').
DESIGNATIONS = {"Production", "Furniture", "Structure", "Misc", "Joy", "Power", "Security", "Temperature", "Ship", "Floors", "Orders", "Zone",
                "Biotech", "Ideology", "Anomaly", "Odyssey"}

# A building comes from the code on purpose (no research, no designation): who places it, in plain words.
ON_PURPOSE = {
    "Rimfolk_Mailbag": "a spot the colony places from the start, in every age, at no cost",
}

# The base game's ranges for what the checks compare (the game's own small buildings and items).
BUILDING_HP = (50, 2000)
BUILDING_BEAUTY = (-10, 15)
ITEM_HP = (10, 500)

# What this review changed (shown in the table's last column).
CHANGES = {
    "Rimfolk_SignalTower": "now a building to the game (BuildingBase): selectable, so its card can be read; not claimable",
    "Rimfolk_StormglassMast": "now a building to the game (BuildingBase): selectable, so its card can be read; not claimable",
    "Rimfolk_RelayMast": "stored under the base game's special buildings (BuildingsMisc is Minify Everything's); not claimable",
    "Rimfolk_PplR8_LineTower": "stored under the base game's special buildings (BuildingsMisc is Minify Everything's); not claimable",
    "Rimfolk_BellPost": "stored under the base game's special buildings (BuildingsMisc is Minify Everything's)",
    "Rimfolk_StormglassRod": "stored under the base game's special buildings (BuildingsMisc is Minify Everything's); not claimable",
    "Council_Surgery_RemoveAppendix": "offered on every humanlike race that has the game's own operations, not only the baseliner",
}


def read(path):
    with open(path, encoding="utf-8", errors="replace") as fh:
        return fh.read()


def load_pool():
    """defName -> [(def type, mod, active)] for the base game, the DLCs and every mod the player has (not Rimfolk)."""
    pool = defaultdict(list)
    with gzip.open(os.path.join(ROOT, "docs", "player-mods", "defs.tsv.gz"), "rt", encoding="utf-8") as fh:
        r = csv.reader(fh, delimiter="\t")
        next(r)
        for t, dn, mod, active in r:
            if mod != SELF:
                pool[dn].append((t, mod, active == "yes"))
    return pool


class Def:
    def __init__(self, el, path, guards):
        self.el = el
        self.path = os.path.relpath(path, ROOT)
        self.type = el.tag
        self.name = el.findtext("defName") or ""
        self.parent = el.get("ParentName")
        self.abstract = el.get("Abstract", "").lower() == "true"
        self.guards = guards
        self.fields = {}

    def get(self, k, default=None):
        v = self.fields.get(k)
        return default if v is None else v


def to_fields(el):
    """The def's top-level fields as the checks read them: text, a list of <li>, or a dict of a stat list."""
    f = {}
    for c in el:
        if not isinstance(c.tag, str):
            continue
        lis = [x for x in c if x.tag == "li"]
        if c.tag in ("statBases", "costList", "stuffCategories"):
            f[c.tag] = {x.tag: (x.text or "").strip() for x in c}
        elif lis or c.tag in ("thingCategories", "recipeUsers", "researchPrerequisites", "comps", "placeWorkers", "ingredients"):
            f[c.tag] = lis
        elif len(c):
            f[c.tag] = c
        else:
            f[c.tag] = (c.text or "").strip()
    return f


def merge(parent, child):
    out = dict(parent)
    for k, v in child.items():
        if isinstance(v, dict) and isinstance(out.get(k), dict):
            m = dict(out[k])
            m.update(v)
            out[k] = m
        elif isinstance(v, list) and isinstance(out.get(k), list):
            out[k] = list(out[k]) + v
        else:
            out[k] = v
    return out


def load_defs():
    """Every def of the types read here, resolved through its parents."""
    defs, named = [], {}
    for dp, _, fs in os.walk(os.path.join(ROOT, "Defs")):
        for fn in sorted(fs):
            if not fn.endswith(".xml"):
                continue
            path = os.path.join(dp, fn)
            try:
                root = ET.parse(path).getroot()
            except ET.ParseError:
                continue
            for el in root:
                if el.tag not in ("ThingDef", "FleckDef", "EffecterDef", "RecipeDef", "WorkGiverDef", "JobDef"):
                    continue
                guards = [x.strip().lower() for x in (el.get("MayRequire") or el.get("MayRequireAnyOf") or "").split(",") if x.strip()]
                d = Def(el, path, guards)
                d.fields = to_fields(el)
                defs.append(d)
                if el.get("Name"):
                    named[(el.tag, el.get("Name"))] = d
    done = {}

    def resolve(d, depth=0):
        if id(d) in done:
            return done[id(d)]
        base = {}
        if d.parent and depth < 10:
            p = named.get((d.type, d.parent))
            if p is not None:
                base = resolve(p, depth + 1)
            elif d.parent in VANILLA_PARENTS:
                base = {k: (dict(v) if isinstance(v, dict) else list(v) if isinstance(v, list) else v) for k, v in VANILLA_PARENTS[d.parent].items()}
            else:
                base = {"_unknown_parent": d.parent}
        f = merge(base, d.fields)
        done[id(d)] = f
        return f

    for d in defs:
        d.fields = resolve(d)
    return [d for d in defs if not d.abstract and d.name]


def own_names():
    names = defaultdict(set)
    for dp, _, fs in os.walk(os.path.join(ROOT, "Defs")):
        for fn in fs:
            if fn.endswith(".xml"):
                for m in re.finditer(r"<([A-Za-z.]+)(?:\s[^>]*)?>\s*<defName>([^<]+)</defName>", read(os.path.join(dp, fn))):
                    names[m.group(2)].add(m.group(1))
    return names


def source_text():
    parts = []
    for dp, _, fs in os.walk(os.path.join(ROOT, "Source", "ColonyCouncil")):
        if os.sep + "obj" in dp or os.sep + "bin" in dp:
            continue
        for fn in fs:
            if fn.endswith(".cs"):
                parts.append(read(os.path.join(dp, fn)))
    return "\n".join(parts)


def defs_text():
    parts = []
    for top in ("Defs", "Patches"):
        for dp, _, fs in os.walk(os.path.join(ROOT, top)):
            for fn in fs:
                if fn.endswith(".xml"):
                    parts.append(read(os.path.join(dp, fn)))
    return "\n".join(parts)


class Ctx:
    def __init__(self):
        self.pool = load_pool()
        self.own = own_names()
        self.src = source_text()
        self.xml = defs_text()
        self.classes = set(re.findall(r"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)", self.src))
        self.words = set(re.findall(r"[A-Za-z_][A-Za-z0-9_]*", self.src))
        self.literals = set(re.findall(r'"([A-Za-z0-9_]+)"', self.src))
        self.listed = set(re.findall(r"\b([A-Za-z_][A-Za-z0-9_]*)\s*,", self.src))
        self.xml_words = Counter(re.findall(r"[A-Za-z_][A-Za-z0-9_]*", self.xml))

    def exists(self, name, dtype, guards=()):
        """Where a referenced def is: 'own', 'core', 'dlc' (behind its MayRequire), or a problem: 'dlc-unguarded', 'mod', 'missing'."""
        if name in self.own:
            return "own"
        hits = [h for h in self.pool.get(name, []) if h[0] == dtype or h[0].endswith("." + dtype)]
        if not hits:
            return "missing"
        mods = {m for _, m, _ in hits}
        if "ludeon.rimworld" in mods:
            return "core"
        dlcs = {m for m in mods if m.startswith("ludeon.")}
        if dlcs:
            return "dlc" if set(guards) & dlcs else "dlc-unguarded"
        return "mod"

    def texture(self, tex, gclass):
        """The texture files a graphic class looks for: True when they are there."""
        base = os.path.join(ROOT, "Textures", *tex.split("/"))
        gclass = gclass or "Graphic_Single"
        if gclass in ("Graphic_Random", "Graphic_StackCount", "Graphic_Appearances", "Graphic_Indexed", "Graphic_Flicker", "Graphic_Cluster"):
            return os.path.isdir(base) and any(f.endswith(".png") for f in os.listdir(base))
        if gclass == "Graphic_Multi":
            return all(os.path.isfile(base + s + ".png") for s in ("_north", "_east", "_south"))
        return os.path.isfile(base + ".png")

    def placed_by_code(self, name):
        """The code names the def: in quotes, as a [DefOf] field, or as a prefix and a number or a kind of its own
        ("Rimfolk_BoatHull_" + stage, "Rimfolk_HeartAct_" + kind)."""
        if name in self.literals or name in self.words:
            return True
        for i in range(len(name) - 1, 0, -1):
            if name[i] != "_":
                continue
            prefix, rest = name[:i + 1], name[i + 1:]
            if prefix in self.literals and (rest.isdigit() or rest in self.listed):
                return True
        return False


def num(v, default=None):
    try:
        return float(v)
    except (TypeError, ValueError):
        return default


def kind_of(d):
    f = d.fields
    if d.type != "ThingDef":
        return {"FleckDef": "fleck", "EffecterDef": "effecter", "RecipeDef": "recipe", "WorkGiverDef": "work giver", "JobDef": "job"}[d.type]
    cat = f.get("category")
    if cat == "Ethereal":
        return "ethereal"
    if cat == "Building" or "Building" in (f.get("thingClass") or "") or "building" in f:
        return "building"
    if "ingestible" in f:
        return "meal"
    if cat == "Item":
        return "item"
    return "unknown"


def check_thing(ctx, d):
    """(problems, notes) for a ThingDef."""
    f = d.fields
    probs, notes = [], []
    kind = kind_of(d)
    if "_unknown_parent" in f:
        probs.append("parent %s is neither Rimfolk's nor a known base of the game" % f["_unknown_parent"])
    if kind == "unknown":
        probs.append("no category: neither an item nor a building to the game")
    if kind != "ethereal":
        if not f.get("label"):
            probs.append("no label")
        if not f.get("description"):
            probs.append("no description")
    # The picture.
    if f.get("drawerType") != "None" and kind != "ethereal":
        g = f.get("graphicData")
        tex = g.findtext("texPath") if g is not None else None
        if not tex:
            probs.append("no texture")
        elif not ctx.texture(tex, g.findtext("graphicClass")):
            probs.append("texture %s not under Textures/" % tex)
    stats = f.get("statBases") or {}
    # Every thing category the base game's (a mod's is gone without the mod).
    for li in f.get("thingCategories") or []:
        cat = (li.text or "").strip()
        where = ctx.exists(cat, "ThingCategoryDef", d.guards + [x.strip().lower() for x in (li.get("MayRequire") or "").split(",") if x.strip()])
        if where in ("mod", "missing", "dlc-unguarded"):
            probs.append("thing category %s is %s" % (cat, "another mod's" if where == "mod" else where))
    if kind == "building":
        if f.get("category") != "Building":
            probs.append("not a building to the game (category %s)" % (f.get("category") or "none"))
        if f.get("selectable") != "true":
            probs.append("can't be selected: its card can't be read")
        des = f.get("designationCategory")
        if des:
            if des not in DESIGNATIONS and ctx.exists(des, "DesignationCategoryDef") in ("missing", "mod"):
                probs.append("designation category %s not the game's" % des)
            research = [(li.text or "").strip() for li in f.get("researchPrerequisites") or []]
            for r in research:
                if ctx.exists(r, "ResearchProjectDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
                    probs.append("research %s not there" % r)
            if not research and d.name not in ON_PURPOSE:
                probs.append("built with no research, not on purpose")
            for stuff in (f.get("costList") or {}):
                if ctx.exists(stuff, "ThingDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
                    probs.append("material %s not the game's" % stuff)
            notes.append("built (%s%s)" % (des, ", " + ", ".join(research) if research else ", no research"))
        elif ctx.placed_by_code(d.name):
            notes.append("set by Rimfolk's code")
        else:
            probs.append("neither built nor set by any code")
        if f.get("useHitPoints") != "false":
            hp = num(stats.get("MaxHitPoints"))
            if hp is None:
                probs.append("no hit points")
            elif not BUILDING_HP[0] <= hp <= BUILDING_HP[1]:
                probs.append("hit points %g outside the game's %d to %d" % (hp, *BUILDING_HP))
            if stats.get("Flammability") is None:
                notes.append("burns as the game's default")
        beauty = num(stats.get("Beauty"), 0)
        if not BUILDING_BEAUTY[0] <= beauty <= BUILDING_BEAUTY[1]:
            probs.append("beauty %g outside %d to %d" % (beauty, *BUILDING_BEAUTY))
        if f.get("minifiedDef") and not f.get("thingCategories"):
            probs.append("can be packed up but has no thing category to be stored under")
    if kind in ("item", "meal"):
        if num(stats.get("MarketValue")) in (None, 0) and kind != "meal":
            probs.append("no market value")
        if num(stats.get("Mass")) in (None, 0):
            probs.append("no mass")
        if not f.get("stackLimit"):
            probs.append("no stack limit (the game's 1)")
        if not f.get("thingCategories"):
            probs.append("no thing category: no stockpile takes it")
        hp = num(stats.get("MaxHitPoints"))
        if f.get("useHitPoints") == "true" and hp is not None and not ITEM_HP[0] <= hp <= ITEM_HP[1]:
            probs.append("hit points %g outside %d to %d" % (hp, *ITEM_HP))
        if not ctx.placed_by_code(d.name) and kind != "meal":
            probs.append("no code makes it")
    # Every class it names in Rimfolk's code.
    for cls in [f.get("thingClass")] + [(c.findtext("compClass") or c.get("Class")) for c in f.get("comps") or []]:
        if cls and cls.startswith("ColonyCouncil.") and cls.split(".")[-1] not in ctx.classes:
            probs.append("class %s not in the code" % cls)
    return kind, probs, notes


def check_recipe(ctx, d):
    f = d.fields
    probs, notes = [], []
    users = [(li.text or "").strip() for li in f.get("recipeUsers") or []]
    for u in users:
        if ctx.exists(u, "ThingDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
            probs.append("bench %s not there" % u)
    if not users:
        probs.append("no bench")
    for ing in f.get("ingredients") or []:
        flt = ing.find("filter")
        for li in (flt.findall("thingDefs/li") if flt is not None else []):
            if ctx.exists((li.text or "").strip(), "ThingDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
                probs.append("ingredient %s not there" % li.text)
        for li in (flt.findall("categories/li") if flt is not None else []):
            if ctx.exists((li.text or "").strip(), "ThingCategoryDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
                probs.append("ingredient category %s not there" % li.text)
    prods = f.get("products")
    for p in (list(prods) if prods is not None and not isinstance(prods, (str, list)) else []):
        if ctx.exists(p.tag, "ThingDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
            probs.append("product %s not there" % p.tag)
    for r in [f.get("researchPrerequisite")] + [(li.text or "").strip() for li in f.get("researchPrerequisites") or []]:
        if r and ctx.exists(r, "ResearchProjectDef", d.guards) in ("missing", "mod", "dlc-unguarded"):
            probs.append("research %s not there" % r)
    skill = f.get("workSkill")
    if skill and ctx.exists(skill, "SkillDef") != "core":
        probs.append("skill %s not the game's" % skill)
    if users == ["Human"]:
        notes.append("an operation on the baseliner's body; other humanlike races are added in the code" if "Council_Surgery_RemoveAppendix" in ctx.src and
                     "HumanlikeOperable" in ctx.src else "an operation on the baseliner only")
    elif users:
        notes.append("at " + ", ".join(users) + (" and every bench that cooks the simple meal (in the code)" if d.fields.get("products") is not None and
                                                  "Meal" in d.name and "Cook" in d.name else ""))
    return probs, notes


def check_giver(ctx, d):
    f = d.fields
    probs = []
    cls = (f.get("giverClass") or "").split(".")[-1]
    if not cls or cls not in ctx.classes:
        probs.append("giver class %s not in the code" % (f.get("giverClass") or "none"))
    wt = f.get("workType")
    if not wt or ctx.exists(wt, "WorkTypeDef") != "core":
        probs.append("work type %s not the game's" % wt)
    return probs, ["%s work, %s" % (wt, f.get("label") or "")]


def check_job(ctx, d):
    f = d.fields
    probs = []
    drv = f.get("driverClass") or ""
    if not drv:
        probs.append("no driver")
    elif drv.startswith("ColonyCouncil.") and drv.split(".")[-1] not in ctx.classes:
        probs.append("driver %s not in the code" % drv)
    if not f.get("reportString"):
        probs.append("no report string (the pawn's card shows nothing)")
    notes = [drv.split(".")[-1]]
    if os.path.basename(d.path) == RETIRED:
        notes.append("kept for older saves (retired, ended at once)")
    elif not ctx.placed_by_code(d.name) and ctx.xml_words[d.name] <= 1:
        probs.append("no code or def starts it")
    return probs, notes


def check_effect(ctx, d):
    f = d.fields
    probs = []
    if d.type == "FleckDef":
        g = f.get("graphicData")
        tex = g.findtext("texPath") if g is not None else None
        if not tex or not ctx.texture(tex, g.findtext("graphicClass")):
            probs.append("texture %s not under Textures/" % tex)
    used = ctx.placed_by_code(d.name) or ctx.xml_words[d.name] > 1
    if not used:
        probs.append("not used")
    return probs, []


def measure(ctx=None):
    ctx = ctx or Ctx()
    rows = []
    for d in load_defs():
        if d.type == "ThingDef":
            kind, probs, notes = check_thing(ctx, d)
        elif d.type == "RecipeDef":
            kind, (probs, notes) = "recipe", check_recipe(ctx, d)
        elif d.type == "WorkGiverDef":
            kind, (probs, notes) = "work giver", check_giver(ctx, d)
        elif d.type == "JobDef":
            kind, (probs, notes) = "job", check_job(ctx, d)
        else:
            kind, (probs, notes) = kind_of(d), check_effect(ctx, d)
        rows.append((d, kind, probs, notes))
    return rows


def hediffs_given(rows):
    """Hediffs Rimfolk's items give when used or eaten (comps that use them, ingestion outcomes)."""
    out = []
    for d, kind, _, _ in rows:
        if kind not in ("item", "meal"):
            continue
        for c in d.fields.get("comps") or []:
            if "UseEffect" in (c.get("Class") or "") or c.find("hediffDef") is not None:
                out.append((d.name, c.findtext("hediffDef") or c.get("Class")))
        ing = d.fields.get("ingestible")
        if ing is not None and not isinstance(ing, str):
            for od in ing.findall("outcomeDoers/li"):
                out.append((d.name, od.findtext("hediffDef") or od.get("Class")))
    return out


def counts(rows):
    by = Counter(k for _, k, _, _ in rows)
    bad = Counter(k for _, k, p, _ in rows if p)
    lines = ["Rimfolk's things: %s." % ", ".join("%d %s%s" % (n, k, "" if n == 1 else "s") for k, n in sorted(by.items()))]
    lines.append("Of the game's other kinds Rimfolk adds no apparel, weapon, plant, terrain or research project of its own.")
    hd = hediffs_given(rows)
    lines.append("Hediffs its items give when used or eaten: %s." % (", ".join("%s (%s)" % x for x in hd) if hd else "none"))
    lines.append("With a problem: %s." % (", ".join("%d %s" % (n, k) for k, n in sorted(bad.items())) if bad else "none"))
    return lines


def table(rows):
    L = [BEGIN, "", "Measured by `python3 Tools/things_audit.py --write`; the jobs are counted, not listed (`--print jobs`).", ""]
    L += counts(rows)
    L += ["", "| Def | Kind | Status | Changed in this review |", "|---|---|---|---|"]
    for d, kind, probs, notes in sorted(rows, key=lambda r: (r[1], r[0].name)):
        if kind == "job":
            continue
        status = "; ".join(probs) if probs else "works" + (": " + "; ".join(notes) if notes else "")
        L.append("| `%s` | %s | %s | %s |" % (d.name, kind, status, CHANGES.get(d.name, "")))
    jobs = [r for r in rows if r[1] == "job"]
    L += ["", "Jobs: %d, driven by %d classes of Rimfolk's; with a problem: %d." % (
        len(jobs), len({n[0] for _, _, _, n in jobs}), sum(1 for r in jobs if r[2])), "", END]
    return L


def write(lines):
    old = read(OUT) if os.path.exists(OUT) else "# Review of the things and buildings\n"
    if BEGIN in old and END in old:
        new = old[:old.index(BEGIN)] + "\n".join(lines) + old[old.index(END) + len(END):]
    else:
        new = old.rstrip() + "\n\n" + "\n".join(lines) + "\n"
    with open(OUT, "w", encoding="utf-8") as fh:
        fh.write(new)


# ------------------------------------------------------------------------------------- the DefValidator's warnings ---

# The validator's names for a list item read by the game's own loader, and the def type each names.
ITEM_TYPES = {"StatModifier": "StatDef", "PawnGenOption": "PawnKindDef", "XenotypeChance": "XenotypeDef", "ThingDefCountRangeClass": "ThingDef",
              "ThingDefCountClass": "ThingDef", "MemeWeight": "MemeDef", "SkillRequirement": "SkillDef"}
REF = re.compile(r"^WARN\s+(\S+?):(\d+): reference to (\w+) '([^']+)'")
ITEM = re.compile(r"^WARN\s+(\S+?):(\d+): (\w+) '([^']+)': make sure")


_guards_at = {}


def line_guards(path, line):
    """The MayRequire packages over the elements that start at this line (on them or on any element they sit in)."""
    if path not in _guards_at:
        at = defaultdict(list)
        stack = []
        p = expat.ParserCreate()

        def start(tag, attrs):
            g = [x.strip().lower() for x in (attrs.get("MayRequire") or attrs.get("MayRequireAnyOf") or "").split(",") if x.strip()]
            stack.append(g)
            at[p.CurrentLineNumber] += [x for gs in stack for x in gs]

        p.StartElementHandler = start
        p.EndElementHandler = lambda tag: stack.pop()
        try:
            with open(os.path.join(ROOT, path), "rb") as fh:
                p.ParseFile(fh)
        except (OSError, expat.ExpatError):
            pass
        _guards_at[path] = at
    return _guards_at[path].get(line, [])


def sort_warnings(log, ctx=None):
    """(counts by class, problems) for the DefValidator's warnings."""
    ctx = ctx or Ctx()
    cls = Counter()
    problems = []
    for raw in open(log, encoding="utf-8", errors="replace"):
        if not raw.startswith("WARN"):
            continue
        m = REF.match(raw) or ITEM.match(raw)
        if not m:
            body = raw.split(": ", 1)[1] if ": " in raw else raw
            cls["not a reference (a value the validator doesn't read, another mod's def type)" if "not checked" in body else "other"] += 1
            continue
        path, line, typ, name = m.group(1), int(m.group(2)), m.group(3), m.group(4)
        typ = ITEM_TYPES.get(typ, typ)
        if name in ctx.own:
            cls["Rimfolk's own (a list the validator can't read)"] += 1
            continue
        hits = ctx.pool.get(name, [])
        typed = [h for h in hits if h[0] == typ or h[0].endswith("." + typ)]
        mods = {h[1] for h in typed}
        guards = line_guards(path, line)
        if not typed:
            cls["missing"] += 1
            problems.append((path, line, typ, name, "nobody has a %s of that name%s" % (typ, " (there is a " + "/".join(sorted({h[0] for h in hits})) + ")" if hits else "")))
        elif "ludeon.rimworld" in mods:
            cls["the base game's"] += 1
        elif any(x.startswith("ludeon.") for x in mods):
            if set(guards) & mods:
                cls["a DLC's, behind its MayRequire"] += 1
            else:
                cls["a DLC's, no MayRequire"] += 1
                problems.append((path, line, typ, name, "only in " + ", ".join(sorted(mods)) + ", with no MayRequire"))
        elif set(guards) & mods:
            cls["a mod's, behind its MayRequire"] += 1
        else:
            cls["a mod's, no MayRequire"] += 1
            problems.append((path, line, typ, name, "only in " + ", ".join(sorted(mods)) + ", with no MayRequire"))
    return cls, problems


def main():
    args = sys.argv[1:]
    if "--warnings" in args:
        log = args[args.index("--warnings") + 1]
        cls, problems = sort_warnings(log)
        total = sum(cls.values())
        print("The DefValidator's %d warnings:" % total)
        for k, n in cls.most_common():
            print("  %5d  %s" % (n, k))
        for p in problems:
            print("PROBLEM %s:%d: %s '%s': %s" % p)
        return 1 if problems else 0
    rows = measure()
    for line in counts(rows):
        print(line)
    if "--print" in args:
        what = args[args.index("--print") + 1].rstrip("s")
        want = {"thing": ("building", "item", "meal", "ethereal", "unknown"), "recipe": ("recipe",), "giver": ("work giver",), "job": ("job",),
                "effect": ("fleck", "effecter")}.get(what, ())
        for d, kind, probs, notes in sorted(rows, key=lambda r: (r[1], r[0].name)):
            if kind in want:
                print("%-34s %-10s %s" % (d.name, kind, "; ".join(probs) if probs else "ok: " + "; ".join(notes)))
    bad = [(d, k, p) for d, k, p, _ in rows if p]
    for d, k, p in bad:
        print("PROBLEM %s (%s, %s): %s" % (d.name, k, d.path, "; ".join(p)))
    if "--write" in args:
        write(table(rows))
        print("wrote " + os.path.relpath(OUT, ROOT))
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
