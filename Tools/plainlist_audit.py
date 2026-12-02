#!/usr/bin/env python3
"""Rimfolk on a plain mod list: what would fail to resolve with only the game, a DLC or two, or no other mods.

Rimfolk is checked against the player's own ~300 mods (docs/player-mods/, Tools/poolcheck.py). Someone else may play it
with Core and Harmony only, or with one DLC. This audit reads Rimfolk's files the way the game loads them and, for each
set of packages below, lists what would not resolve:

  core      the game alone (Ludeon.RimWorld)
  royalty, ideology, biotech, anomaly, odyssey
            the game with that one DLC
  all-dlc   the game with all five DLCs and no other mods
  player    the game, the DLCs and every mod enabled in the player's list (docs/player-mods/mods.tsv)

What it reads (the game's and each mod's defs by package: docs/player-mods/defs.tsv.gz):
  defs      Rimfolk's Defs/: every def a field names (a Def-typed field or list of the game's or Rimfolk's own classes,
            a dictionary keyed by def name, an abstract base's fields), each ParentName, and Rimfolk's own defs that only
            load with a package (MayRequire on the def): a name not loaded in the set and not under a MayRequire or
            MayRequireAnyOf for an absent package is a red "Could not resolve cross-reference" at load. Also another
            mod's type (a def's tag, a Class="...", a *Class field) with no MayRequire for a mod over it. A string field
            read by name in code is soft (no error) and only counted, as are the lists of them with nothing there.
  patches   Patches/*.xml: an operation whose xpath names only defs not loaded in the set, with no guard (FindMod,
            MayRequire, a Conditional on the same defs, success Always), logs a red "Patch operation failed".
  defof     Rimfolk's [DefOf] classes: a field whose def is not loaded and has no MayRequire attribute for it is a red
            "Failed to find ... in DefOf" at load.
  getnamed  DefDatabase<T>.GetNamed("X") or T.Named("X") (they log an error when X is missing) for a def not loaded.
  dlcdefof  the game's own DefOf fields for a DLC's def (null without that DLC) used in Rimfolk's code: each use is
            read as compared (safe), guarded (a ModsConfig check or a null check close above) or to review; the ones
            read by hand and found safe are in Tools/plainlist_skips.txt with why.
  picks     the peoples' pawn kinds: weapon tags that match no weapon of the set (unarmed), apparel tags that all fall
            away under their MayRequires (the game reads an empty list as none and dresses the kind from all apparel).
  textures  texture and material paths in code (ContentFinder, MaterialPool) that log an error when missing and are
            not Rimfolk's own, and texPath/iconPath in Defs that are not under Textures/.

Run: python3 Tools/plainlist_audit.py [--check] [--write] [--set NAME] [--all]
  (no option) prints a summary per set and the problems;
  --write     also writes docs/review-plain-modlist.md's generated part (between its markers);
  --check     exits 1 on any problem in the Core-only, single-DLC and all-DLC sets (the player's set is reported, not
              checked: poolcheck.py covers it), or when a skip in plainlist_skips.txt has gone stale;
  --all       also lists the guarded, compared and read uses, and the soft lists with nothing there.
  --set NAME  prints one set only.
"""
import csv
import gzip
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SELF = "silvanalig.colonycouncil"
CORE = "ludeon.rimworld"
DLCS = {
    "royalty": "ludeon.rimworld.royalty",
    "ideology": "ludeon.rimworld.ideology",
    "biotech": "ludeon.rimworld.biotech",
    "anomaly": "ludeon.rimworld.anomaly",
    "odyssey": "ludeon.rimworld.odyssey",
}
DLC_ACTIVE = {  # ModsConfig.XActive -> package
    "RoyaltyActive": DLCS["royalty"], "IdeologyActive": DLCS["ideology"], "BiotechActive": DLCS["biotech"],
    "AnomalyActive": DLCS["anomaly"], "OdysseyActive": DLCS["odyssey"],
}
DLC_ATTR = {  # [MayRequireX] -> package
    "MayRequireRoyalty": DLCS["royalty"], "MayRequireIdeology": DLCS["ideology"], "MayRequireBiotech": DLCS["biotech"],
    "MayRequireAnomaly": DLCS["anomaly"], "MayRequireOdyssey": DLCS["odyssey"],
}
CHECKED_SETS = ["core", "royalty", "ideology", "biotech", "anomaly", "odyssey", "all-dlc"]
SKIPS = os.path.join(ROOT, "Tools", "plainlist_skips.txt")
DOC = os.path.join(ROOT, "docs", "review-plain-modlist.md")
BEGIN, END = "<!-- plainlist_audit: begin -->", "<!-- plainlist_audit: end -->"

# The catalogue keeps one row per def: the last package that defines it, as the game loads them. A few of the game's own
# defs are defined again by a mod in the player's list (the catalogue then names the mod); these are the game's, read
# by hand (the game's own DefOf classes name them without a MayRequire, or the base game's files have them).
GAME_REDEFINED = {
    "Plant_Grass",      # ThingDef, the game's; ReGrowth: Core defines it again
    "VisitorGroup",     # IncidentDef, the game's; Hospitality defines it again
}
# The game's abstract defs Rimfolk's defs inherit from (abstract defs are not in the catalogue): all the base game's.
GAME_ABSTRACT = {"ScenarioBase", "OutlanderFactionBase", "BaseStoryteller", "TribeBase", "BuildingBase", "CookMealBase",
                 "MealCooked", "PlayerFactionBase"}
# Fields of the game's classes that hold tags or words, never a def (a name in them that matches a def is chance).
GAME_SOFT_FIELDS = {"tags", "weaponTags", "apparelTags", "tradeTags", "thingSetMakerTags", "techHediffsTags",
                    "apparelDisallowTags", "weaponDisallowTags", "label", "labelShort", "labelPlural", "description",
                    "texPath", "iconPath", "defName", "tag", "requiredTag", "jobString", "reportString", "letterLabel",
                    "letterText", "customLabel", "gerund", "verb", "pawnLabel", "pawnsPlural", "leaderTitle",
                    "categoryLabel", "fixedName", "nameMaker", "baseDesc", "title", "titleShort", "identifier",
                    "untranslatedLabel", "workerClass", "thingClass", "compClass", "driverClass", "hediffClass",
                    # enums: a tech level's name (Medieval) is also a mod's def
                    "techLevel", "minTechLevel", "maxTechLevel", "minTechLevelToBuild", "maxTechLevelToBuild"}
PRIMITIVES = {"int", "float", "bool", "double", "long", "short", "byte", "uint", "IntRange", "FloatRange", "IntVec2",
              "IntVec3", "Vector2", "Vector3", "Color", "Rot4", "SimpleCurve", "QualityRange", "TaggedString",
              "Type", "char", "decimal"}
IDENT = re.compile(r"^[A-Za-z][A-Za-z0-9_\-]*$")


# ------------------------------------------------------------------------------------------------------------- data

def norm_pkg(p):
    p = p.strip().lower()
    return p[:-6] if p.endswith("_steam") else p


def load_catalogue():
    """name -> {(type, mod)}, from the game's, the DLCs' and every catalogued mod's defs (Rimfolk's own left out)."""
    by_name = {}
    with gzip.open(os.path.join(ROOT, "docs", "player-mods", "defs.tsv.gz"), "rt", encoding="utf-8") as f:
        r = csv.reader(f, delimiter="\t")
        next(r)
        for t, dn, mod, _active in r:
            if mod == SELF:
                continue
            by_name.setdefault(dn, set()).add((t, mod))
    for n in GAME_REDEFINED:
        types = {t for t, _ in by_name.get(n, ())} or {"Def"}
        for t in types:
            by_name.setdefault(n, set()).add((t, CORE))
    return by_name


def player_packages():
    pk = {CORE} | set(DLCS.values())
    with open(os.path.join(ROOT, "docs", "player-mods", "mods.tsv"), encoding="utf-8") as f:
        for row in csv.DictReader(f, delimiter="\t"):
            if row["active"] == "yes":
                pk.add(norm_pkg(row["packageId"]))
    return pk


def package_sets():
    sets = {"core": {CORE}}
    for k, p in DLCS.items():
        sets[k] = {CORE, p}
    sets["all-dlc"] = {CORE} | set(DLCS.values())
    sets["player"] = player_packages()
    for s in sets.values():
        s.add(SELF)
        s.add("brrainz.harmony")
    return sets


# ------------------------------------------------------------------------------------------- Rimfolk's C# classes

def strip_code(s):
    """C# source with comments and the insides of strings blanked (lengths and newlines kept)."""
    out = []
    i, n = 0, len(s)
    while i < n:
        c = s[i]
        if s.startswith("//", i):
            j = s.find("\n", i)
            j = n if j < 0 else j
            out.append(" " * (j - i))
            i = j
        elif s.startswith("/*", i):
            j = s.find("*/", i + 2)
            j = n if j < 0 else j + 2
            out.append(re.sub(r"[^\n]", " ", s[i:j]))
            i = j
        elif c == '"' or (c in "@$" and i + 1 < n and s[i + 1] == '"') or (s.startswith('$@"', i) or s.startswith('@$"', i)):
            pre = 0
            verbatim = False
            while s[i + pre] in "@$":
                verbatim = verbatim or s[i + pre] == "@"
                pre += 1
            j = i + pre + 1
            while j < n:
                if verbatim and s[j] == '"' and j + 1 < n and s[j + 1] == '"':
                    j += 2
                    continue
                if not verbatim and s[j] == "\\":
                    j += 2
                    continue
                if s[j] == '"':
                    break
                j += 1
            out.append(s[i:i + pre + 1] + re.sub(r"[^\n]", " ", s[i + pre + 1:j]) + '"')
            i = j + 1
        elif c == "'" and i + 2 < n:
            j = i + 1
            while j < n and s[j] != "'":
                j += 2 if s[j] == "\\" else 1
            out.append("'" + " " * (j - i - 1) + "'")
            i = j + 1
        else:
            out.append(c)
            i += 1
    return "".join(out)


CLASS_RE = re.compile(r"\b(?:class|struct)\s+(\w+)(?:\s*<[^>{]*>)?\s*(?::\s*([^{]+))?\{")
FIELD_RE = re.compile(r"^(?:\s*\[[^\]]*\])*\s*(?:(?:public|private|protected|internal|readonly|static|new|const|volatile)\s+)*"
                      r"([A-Za-z_][\w.]*(?:\s*<[\w\s.,<>\[\]?]*>)?(?:\[\])?\??)\s+(\w+)\s*$")


def code_files():
    for dp, _, fs in os.walk(os.path.join(ROOT, "Source", "ColonyCouncil")):
        if "/obj" in dp.replace("\\", "/") or "/bin" in dp.replace("\\", "/"):
            continue
        for f in sorted(fs):
            if f.endswith(".cs"):
                yield os.path.join(dp, f)


def own_classes():
    """Rimfolk's classes: name -> (bases, {field: type}); its enums: name -> ([], None)."""
    classes = {}
    for path in code_files():
        s = strip_code(open(path, encoding="utf-8", errors="replace").read())
        for m in re.finditer(r"\benum\s+(\w+)", s):
            if m.group(1) not in classes:
                classes[m.group(1)] = ([], None)
        stack = []  # (name, depth at which its body starts)
        depth = 0
        stmt_start = 0
        i, n = 0, len(s)
        while i < n:
            c = s[i]
            if c == "{":
                head = s[stmt_start:i + 1]
                m = CLASS_RE.search(head)
                if m and (not stack or True):
                    name, bases = m.group(1), m.group(2) or ""
                    blist = [b.strip().split("<")[0].split(".")[-1] for b in re.split(r",(?![^<]*>)", bases) if b.strip()]
                    entry = classes.get(name)
                    if entry is None or entry[1] is None:
                        entry = classes[name] = ([], {})
                    entry[0].extend(b for b in blist if b not in entry[0])
                    stack.append((name, depth + 1))
                depth += 1
                stmt_start = i + 1
            elif c == "}":
                if stack and stack[-1][1] == depth:
                    stack.pop()
                depth -= 1
                stmt_start = i + 1
            elif c == ";":
                if stack and stack[-1][1] == depth:
                    decl = s[stmt_start:i]
                    left = decl.split("=", 1)[0]
                    if "(" not in left and "=>" not in decl:
                        # "List<string> a, b" declares two fields of one type.
                        flat = re.sub(r"\s+", " ", decl.replace("\n", " ")).strip()
                        parts = re.split(r",(?![^<]*>)", flat)
                        m = FIELD_RE.match(parts[0].split("=", 1)[0].strip())
                        if m:
                            t = re.sub(r"\s+", "", m.group(1))
                            classes[stack[-1][0]][1][m.group(2)] = t
                            for extra in parts[1:]:
                                nm = re.match(r"^\s*(\w+)\s*(?:=|$)", extra)
                                if nm:
                                    classes[stack[-1][0]][1][nm.group(1)] = t
                stmt_start = i + 1
            i += 1
    return classes


def split_generic(t):
    """'List<X>' -> ('List', ['X']); 'Dictionary<A,B>' -> ('Dictionary', ['A', 'B'])."""
    t = t.rstrip("?")
    if t.endswith("[]"):
        return "List", [t[:-2]]
    m = re.match(r"^([\w.]+)<(.*)>$", t)
    if not m:
        return t.split(".")[-1], []
    args, depth, cur = [], 0, ""
    for ch in m.group(2):
        if ch == "<":
            depth += 1
        elif ch == ">":
            depth -= 1
        if ch == "," and depth == 0:
            args.append(cur)
            cur = ""
        else:
            cur += ch
    args.append(cur)
    return m.group(1).split(".")[-1], [a.strip() for a in args]


# ------------------------------------------------------------------------------------------------ Rimfolk's defs

def def_files():
    for dp, _, fs in os.walk(os.path.join(ROOT, "Defs")):
        for f in sorted(fs):
            if f.endswith(".xml"):
                yield os.path.join(dp, f)


def guard_of(e):
    """(all-of packages, any-of packages) of an element's MayRequire / MayRequireAnyOf, or None."""
    req = e.attrib.get("MayRequire")
    anyof = e.attrib.get("MayRequireAnyOf")
    if not req and not anyof:
        return None
    return ([norm_pkg(p) for p in req.split(",") if p.strip()] if req else [],
            [norm_pkg(p) for p in anyof.split(",") if p.strip()] if anyof else [])


def guards_pass(guards, pkgs):
    for allof, anyof in guards:
        if allof and not all(p in pkgs for p in allof):
            return False
        if anyof and not any(p in pkgs for p in anyof):
            return False
    return True


def parse_defs():
    """Rimfolk's defs: [(path, root element)], own def names -> [guards], abstract Names -> path."""
    files, own, names = [], {}, {}
    for path in def_files():
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError as e:
            print("cannot read %s: %s" % (os.path.relpath(path, ROOT), e), file=sys.stderr)
            continue
        files.append((path, root))
        for d in root:
            if not isinstance(d.tag, str):
                continue
            g = guard_of(d)
            dn = d.findtext("defName")
            if dn:
                own.setdefault(dn.strip(), []).append(([g] if g else [], d.tag.split(".")[-1]))
            if d.attrib.get("Name"):
                names[d.attrib["Name"]] = path
    return files, own, names


# ------------------------------------------------------------------------------------------------- the findings

class Finding:
    __slots__ = ("kind", "path", "line", "name", "needs", "what", "status")

    def __init__(self, kind, path, line, name, needs, what, status="problem"):
        self.kind, self.path, self.line, self.name, self.needs, self.what, self.status = \
            kind, path, line, name, needs, what, status

    def where(self):
        return "%s:%s" % (os.path.relpath(self.path, ROOT), self.line) if self.line else os.path.relpath(self.path, ROOT)


def definers(cat, name, dtype=None):
    """The packages that define a def of that name (of that type when given and known)."""
    hits = cat.get(name, ())
    if dtype:
        typed = {m for t, m in hits if t == dtype}
        if typed:
            return typed
    return {m for _, m in hits}


def line_of(path, needle, cache={}):
    """The first line of a file holding needle (for reports)."""
    if path not in cache:
        cache[path] = open(path, encoding="utf-8", errors="replace").read().split("\n")
    for i, l in enumerate(cache[path], 1):
        if needle in l:
            return i
    return 0


class DefRefs:
    """Every def reference in Rimfolk's Defs, with the guards over it and whether a missing one errors."""

    def __init__(self, cat, classes, own, files):
        self.cat, self.classes, self.own, self.files = cat, classes, own, files
        self.refs = []  # (path, name, guards, hard, field, deftype, group)
        self.owner = None  # the def being read
        self.group = None  # the list a soft name is in: (path, def, field, n)

    def field_type(self, cls, field):
        """The C# type of a field of one of Rimfolk's classes (or its bases), None when not Rimfolk's."""
        seen = set()
        while cls and cls in self.classes and cls not in seen:
            seen.add(cls)
            bases, fields = self.classes[cls]
            if fields is None:
                return None
            if field in fields:
                return fields[field]
            cls = next((b for b in bases if b in self.classes), None)
        return None

    def kind_of(self, t):
        """('own', cls) | ('def', DefType) | ('string',) | ('list', inner) | ('dict', k, v) | ('prim',) | ('game', t)."""
        if t is None:
            return ("game", None)
        base, args = split_generic(t)
        if base in ("List", "HashSet", "IEnumerable", "IList"):
            return ("list", args[0] if args else None)
        if base in ("Dictionary", "SortedDictionary"):
            return ("dict", args[0] if args else None, args[1] if len(args) > 1 else None)
        if base in ("string", "String"):
            return ("string",)
        if base in PRIMITIVES or base.endswith("Range"):
            return ("prim",)
        if base.endswith("Def") and base != "Def":
            return ("def", base)
        if base in self.classes:
            return ("prim",) if self.classes[base][1] is None else ("own", base)
        return ("game", base)

    def walk(self, path, e, ctx, guards, field):
        """ctx: the kind of the element e (see kind_of)."""
        g = guard_of(e)
        if g:
            guards = guards + [g]
        cls_attr = e.attrib.get("Class")
        if cls_attr:
            short = cls_attr.split(".")[-1]
            ctx = ("own", short) if short in self.classes else ("game", short)
        kind = ctx[0]
        children = [c for c in e if isinstance(c.tag, str)]
        text = (e.text or "").strip()
        if kind == "def":
            if not children and IDENT.match(text):
                self.refs.append((path, text, guards, True, field, ctx[1], self.group))
            return
        if kind in ("string", "prim"):
            if kind == "string" and not children and IDENT.match(text):
                self.refs.append((path, text, guards, False, field, None, self.group))
            return
        if kind == "list":
            inner = self.kind_of(ctx[1])
            outer = self.group
            self.group = (path, self.owner, field, id(e))
            for c in children:
                self.walk(path, c, inner, guards, field)
            self.group = outer
            return
        if kind == "dict":
            kk, vk = self.kind_of(ctx[1]), self.kind_of(ctx[2])
            for c in children:
                cg = guards + ([guard_of(c)] if guard_of(c) else [])
                if c.tag == "li":
                    for sub in c:
                        if sub.tag == "key":
                            self.walk(path, sub, kk, cg, field)
                        elif sub.tag == "value":
                            self.walk(path, sub, vk, cg, field)
                else:
                    if kk[0] == "def":
                        self.refs.append((path, c.tag, cg, True, field, kk[1], self.group))
                    elif kk[0] == "string":
                        self.refs.append((path, c.tag, cg, False, field, None, self.group))
                    if len(c):
                        self.walk(path, c, vk, cg, field)
            return
        if kind == "own":
            for c in children:
                if c.tag == "li":
                    self.walk(path, c, ctx, guards, field)
                    continue
                self.walk(path, c, self.kind_of(self.field_type(ctx[1], c.tag)), guards, c.tag)
            return
        # One of the game's classes (or a type the audit doesn't know): every name in it is a def unless the field is
        # one of words or tags. A leaf of a known type of the game's that isn't a def (an enum such as TechLevel, a
        # struct the game parses) names no def.
        if field in GAME_SOFT_FIELDS or "TechLevel" in field:
            return
        if not children and ctx[1] is not None:
            return
        if not children:
            if IDENT.match(text):
                self.refs.append((path, text, guards, True, field, None, self.group))
            return
        for c in children:
            if c.tag == "li":
                self.walk(path, c, ("game", None), guards, field)
            else:
                if c.tag[:1].isupper() and IDENT.match(c.tag) and c.tag not in ("Class",):
                    # a dictionary-like list keyed by def name: <xenotypeChances><Hussar>0.1</Hussar>
                    self.refs.append((path, c.tag, guards + ([guard_of(c)] if guard_of(c) else []), True, field, None, self.group))
                    continue
                self.walk(path, c, ("game", None), guards, c.tag)

    def run(self):
        for path, root in self.files:
            for d in root:
                if not isinstance(d.tag, str):
                    continue
                # An abstract base is read as it stands: what it names reaches every def that inherits it.
                short = d.tag.split(".")[-1]
                ctx = ("own", short) if short in self.classes else ("game", short)
                self.owner = (d.findtext("defName") or "?").strip()
                g = guard_of(d)
                guards = [g] if g else []
                for c in d:
                    if not isinstance(c.tag, str) or c.tag in ("defName", "label", "description"):
                        continue
                    ft = self.field_type(short, c.tag) if ctx[0] == "own" else None
                    cctx = self.kind_of(ft) if ctx[0] == "own" and ft else ("game", None)
                    self.walk(path, c, cctx, guards, c.tag)
        return self.refs


def own_available(own, name, pkgs):
    """Is Rimfolk's own def of that name loaded with these packages (its MayRequire met)?"""
    entries = own.get(name)
    if not entries:
        return None
    return any(guards_pass(g, pkgs) for g, _ in entries)


def resolves(cat, own, name, pkgs, dtype=None):
    o = own_available(own, name, pkgs)
    if o is not None:
        return o or bool(definers(cat, name, dtype) & pkgs)
    d = definers(cat, name, dtype)
    if not d:
        return None  # not a def anyone defines: not a def name at all (a word, a tag), or a typo poolcheck reports
    return bool(d & pkgs)


def check_defs(cat, own, names, files, classes, sets):
    out = {k: [] for k in sets}
    soft = {k: 0 for k in sets}
    refs = DefRefs(cat, classes, own, files).run()
    groups = {}
    for path, name, guards, hard, field, dtype, group in refs:
        if not hard and group:
            groups.setdefault(group, []).append((name, guards))
        for k, pkgs in sets.items():
            if not guards_pass(guards, pkgs):
                continue
            r = resolves(cat, own, name, pkgs, dtype)
            if r is None or r:
                continue
            needs = sorted(definers(cat, name, dtype) | ({"(Rimfolk, under its MayRequire)"} if name in own else set()))
            if hard:
                out[k].append(Finding("defs", path, line_of(path, ">" + name + "<") or line_of(path, "<" + name), name,
                                      needs, "%s names %s (%s), not loaded and not under a MayRequire for it"
                                      % (field, name, dtype or "def")))
            else:
                soft[k] += 1
    # ParentName: Rimfolk's own abstract bases or the game's.
    for path, root in files:
        for d in root:
            if not isinstance(d.tag, str):
                continue
            p = d.attrib.get("ParentName")
            if p and p not in names and p not in GAME_ABSTRACT:
                for k in sets:
                    out[k].append(Finding("defs", path, line_of(path, 'ParentName="%s"' % p), p, ["?"],
                                          "ParentName %s is neither Rimfolk's nor one of the base game's abstract defs "
                                          "the audit knows" % p))
    # Another mod's types (a def of its own type, a Class="..." or a workerClass naming its class): without the mod the
    # game finds no such type, a red error, unless a MayRequire keeps the element away.
    game_ns = ("ColonyCouncil.", "RimWorld.", "Verse.", "Verse.AI.", "RimWorld.Planet.", "RimWorld.QuestGen.")
    for path, root in files:
        def types(e, guards):
            g = guard_of(e)
            if g:
                guards = guards + [g]
            named = []
            if "." in e.tag and not e.tag.startswith(game_ns):
                named.append(e.tag)
            if "." in e.attrib.get("Class", "") and not e.attrib["Class"].startswith(game_ns):
                named.append(e.attrib["Class"])
            if e.tag.endswith("Class") and len(e) == 0 and "." in (e.text or "") and not e.text.strip().startswith(game_ns):
                named.append(e.text.strip())
            # A MayRequire for some mod over it: the element loads only with that mod, whose type it names.
            mod_guard = any(not p.startswith("ludeon.") and p != SELF for gg in guards for p in gg[0] + gg[1])
            for t in named if not mod_guard else []:
                for k, pkgs in sets.items():
                    if guards_pass(guards, pkgs):
                        out[k].append(Finding("defs", path, line_of(path, t), t, ["?"],
                                              "%s is another mod's type, with no MayRequire for that mod over it" % t))
            for c in e:
                if isinstance(c.tag, str):
                    types(c, guards)
        for d in root:
            if isinstance(d.tag, str):
                types(d, [])
    # A list of names read in code (soft) of which none is there: what the code picks from it comes to nothing. Counted
    # for lists with at least one def name in them; the code's fallback is what has to carry it.
    empty = {k: [] for k in sets}
    for (path, owner, field, _), items in groups.items():
        for k, pkgs in sets.items():
            live = [n for n, g in items if guards_pass(g, pkgs)]
            known = [n for n in live if resolves(cat, own, n, pkgs) is not None]
            if known and not any(resolves(cat, own, n, pkgs) for n in known):
                empty[k].append((path, owner, field, sorted(set(known))))
    return out, soft, refs, empty


# ----------------------------------------------------------------------------------- the peoples' kinds' gear

def own_gear_tags():
    """Tags Rimfolk's own patches give the game's and other mods' apparel (Patches/Rimfolk_PeoplesGear.xml): tag -> {def}."""
    out = {}
    for dp, _, fs in os.walk(os.path.join(ROOT, "Patches")):
        for f in sorted(fs):
            if not f.endswith(".xml"):
                continue
            for op in ET.parse(os.path.join(dp, f)).getroot().iter("Operation"):
                xp = op.findtext("xpath") or ""
                if not xp.rstrip().endswith("/tags"):
                    continue
                _, targets = xpath_defs(xp)
                for li in op.findall("value/li"):
                    if li.text and targets:
                        out.setdefault(li.text.strip(), set()).update(targets)
    return out


def kind_lists(files, field):
    """Each concrete PawnKindDef of Rimfolk's: (path, defName, [(tag, guards)], guards) of a list field, its parents'
    merged in as the game merges a list (until one says Inherit="False")."""
    named = {}
    for path, root in files:
        for d in root:
            if isinstance(d.tag, str) and d.tag == "PawnKindDef" and d.attrib.get("Name"):
                named[d.attrib["Name"]] = d
    out = []
    for path, root in files:
        for d in root:
            if not isinstance(d.tag, str) or d.tag != "PawnKindDef" or d.attrib.get("Abstract", "").lower() == "true":
                continue
            items, node, seen = [], d, set()
            g0 = [guard_of(d)] if guard_of(d) else []
            while node is not None and id(node) not in seen:
                seen.add(id(node))
                lst = node.find(field)
                if lst is not None:
                    lg = [guard_of(lst)] if guard_of(lst) else []
                    for li in lst.findall("li"):
                        if li.text:
                            items.append((li.text.strip(), g0 + lg + ([guard_of(li)] if guard_of(li) else [])))
                    if lst.attrib.get("Inherit", "").lower() == "false":
                        break
                node = named.get(node.attrib.get("ParentName"))
            out.append((path, (d.findtext("defName") or "?").strip(), items, g0))
    return out


def check_kind_gear(cat, files, sets):
    """A people's kind whose weapon tags match nothing of the set's comes unarmed; one whose apparel tags all fall away
    (every one under a MayRequire for a package not loaded) is dressed by the game from all apparel, whatever its age
    (an empty list is no list to the game); one whose apparel tags match nothing and that requires nothing goes bare."""
    out = {k: [] for k in sets}
    gear = {}
    for table, col, kind in (("weapons.tsv", "weaponTags", "weaponTags"), ("apparel.tsv", "tags", "apparelTags")):
        with open(os.path.join(ROOT, "docs", "player-mods", table), encoding="utf-8") as f:
            for row in csv.DictReader(f, delimiter="\t"):
                for t in (row[col] or "").split(","):
                    if t:
                        gear.setdefault((kind, t), set()).add(norm_pkg(row["mod"]))
    for tag, defs in own_gear_tags().items():
        for d in defs:
            gear.setdefault(("apparelTags", tag), set()).update(definers(cat, d, "ThingDef"))
    required = {name: items for _, name, items, _ in kind_lists(files, "apparelRequired")}
    n = 0
    for field in ("weaponTags", "apparelTags"):
        for path, name, items, g0 in kind_lists(files, field):
            if not items:
                continue
            n += 1
            for k, pkgs in sets.items():
                if not guards_pass(g0, pkgs):
                    continue
                live = [t for t, g in items if guards_pass(g, pkgs)]
                if any(gear.get((field, t), set()) & pkgs for t in live):
                    continue
                if field == "apparelTags" and live and any(guards_pass(g, pkgs) for _, g in required.get(name, [])):
                    continue  # dressed in what it requires, nothing more: as meant
                what = ("its %s (%s) match no %s of this set's" % (field, ", ".join(live), "weapon" if field == "weaponTags" else "apparel")
                        if live else "every one of its %s is under a MayRequire for a package not loaded, and the game "
                        "takes an empty list as none: %s" % (field, "unarmed" if field == "weaponTags" else "dressed from all apparel"))
                out[k].append(Finding("picks", path, line_of(path, "<defName>%s</defName>" % name), name,
                                      sorted(set().union(*(gear.get((field, t), set()) for t, _ in items)) or {"?"}),
                                      "PawnKindDef %s: %s" % (name, what)))
    return out, n


# ------------------------------------------------------------------------------------------------------ patches

def xpath_defs(xpath):
    """(def type or None, [defNames]) an xpath targets, or (None, None) when it doesn't name defs."""
    names = re.findall(r"defName\s*=\s*[\"']([^\"']+)[\"']", xpath)
    m = re.search(r"Defs/([\w.]+)\[", xpath)
    return (m.group(1).split(".")[-1] if m else None), (names or None)


def check_patches(cat, own, sets):
    out = {k: [] for k in sets}
    count = 0
    for dp, _, fs in os.walk(os.path.join(ROOT, "Patches")):
        for f in sorted(fs):
            if not f.endswith(".xml"):
                continue
            path = os.path.join(dp, f)
            root = ET.parse(path).getroot()

            def visit(op, guards, conds, mods_needed):
                nonlocal count
                cls = op.attrib.get("Class", "")
                g = guard_of(op)
                if g:
                    guards = guards + [g]
                always = (op.findtext("success") or "").strip() == "Always"
                xp = op.findtext("xpath")
                if cls.endswith("PatchOperationFindMod"):
                    mods = [li.text.strip() for li in op.findall("mods/li") if li.text]
                    for sub in op.findall("match"):
                        visit(sub, guards, conds, mods_needed + [mods])
                    for sub in op.findall("nomatch"):
                        visit(sub, guards, conds, mods_needed)
                    return
                if cls.endswith("PatchOperationConditional"):
                    count += 1
                    for sub in op.findall("match"):
                        visit(sub, guards, conds + [xp or ""], mods_needed)
                    for sub in op.findall("nomatch"):
                        visit(sub, guards, conds, mods_needed)
                    return
                if cls.endswith("PatchOperationSequence"):
                    for sub in op.findall("operations/li"):
                        if not always:
                            visit(sub, guards, conds, mods_needed)
                    return
                if not xp:
                    return
                count += 1
                if always or mods_needed:
                    return
                dtype, targets = xpath_defs(xp)
                if not targets:
                    return
                for k, pkgs in sets.items():
                    if not guards_pass(guards, pkgs):
                        continue
                    found = [t for t in targets if resolves(cat, own, t, pkgs, dtype)]
                    if found:
                        continue
                    # A Conditional on the same defs above it never runs this when they are missing.
                    if any(any(t in c for t in targets) for c in conds):
                        continue
                    out[k].append(Finding("patches", path, line_of(path, xp.strip()[:60]), ",".join(targets),
                                          sorted(set().union(*(definers(cat, t, dtype) for t in targets)) or {"?"}),
                                          "%s on %s: none of its defs loaded, no guard" % (cls.split(".")[-1], xp.strip())))

            for op in root:
                if isinstance(op.tag, str) and op.tag == "Operation":
                    visit(op, [], [], [])
    return out, count


# ----------------------------------------------------------------------------------------------------------- code

ATTR_RE = re.compile(r"\[\s*(MayRequire\w*)\s*(?:\(\s*\"([^\"]*)\"\s*\))?\s*\]")


def code_guard_packages(attrs):
    """Packages a field's MayRequire attributes name: [(allof, anyof)]."""
    gs = []
    for name, arg in attrs:
        if name in DLC_ATTR:
            gs.append(([DLC_ATTR[name]], []))
        elif name == "MayRequire" and arg:
            gs.append(([norm_pkg(p) for p in arg.split(",")], []))
        elif name == "MayRequireAnyOf" and arg:
            gs.append(([], [norm_pkg(p) for p in arg.split(",")]))
    return gs


def check_defof(cat, own, sets):
    """Rimfolk's own [DefOf] classes."""
    out = {k: [] for k in sets}
    fields = 0
    own_defof = set()
    for path in code_files():
        raw = open(path, encoding="utf-8", errors="replace").read()
        s = strip_code(raw)
        for m in re.finditer(r"\[DefOf\]\s*(?:\[[^\]]*\]\s*)*(?:public\s+|internal\s+)?static\s+class\s+(\w+)\s*\{", s):
            own_defof.add(m.group(1))
            start = m.end()
            depth, i = 1, start
            while i < len(s) and depth:
                depth += {"{": 1, "}": -1}.get(s[i], 0)
                i += 1
            body = s[start:i - 1]
            rawbody = raw[start:i - 1]
            for fm in re.finditer(r"((?:\[[^\]]*\]\s*)*)public\s+static\s+(\w+)\s+(\w+)\s*;", body):
                fields += 1
                attrs = ATTR_RE.findall(rawbody[fm.start():fm.start() + len(fm.group(1))])
                gs = code_guard_packages(attrs)
                dtype, name = fm.group(2), fm.group(3)
                line = s[:start + fm.start(3)].count("\n") + 1
                for k, pkgs in sets.items():
                    r = resolves(cat, own, name, pkgs, dtype)
                    if r:
                        continue
                    if r is None:
                        out[k].append(Finding("defof", path, line, name, ["?"],
                                              "%s.%s: no %s of that name anywhere" % (m.group(1), name, dtype)))
                        continue
                    if gs and not guards_pass(gs, pkgs):
                        continue
                    needs = sorted(definers(cat, name, dtype) | ({"(Rimfolk, under its MayRequire)"} if name in own else set()))
                    out[k].append(Finding("defof", path, line, name, needs,
                                          "%s.%s (%s) not loaded, no MayRequire attribute for it" % (m.group(1), name, dtype)))
    return out, fields, own_defof


GETNAMED_RE = re.compile(r"(?:DefDatabase\s*<\s*(\w+)\s*>\s*\.\s*GetNamed|\b(\w+Def)\s*\.\s*Named)\s*\(\s*\"([A-Za-z][\w\-]*)\"\s*(,\s*(\w+))?\s*\)")


def dlc_guard_near(lines, i, pkgs_needed, token):
    """A ModsConfig check for one of the packages, or a null check of the token, in the line or the 12 above it."""
    window = "\n".join(lines[max(0, i - 12):i + 1])
    for flag, p in DLC_ACTIVE.items():
        if p in pkgs_needed and ("ModsConfig." + flag) in window:
            return True
    if token and re.search(re.escape(token) + r"\s*(?:!=|==)\s*null|null\s*(?:!=|==)\s*" + re.escape(token)
                           + r"|" + re.escape(token) + r"\s*\?\.|" + re.escape(token) + r"\s*is\s+\w|"
                           + re.escape(token) + r"\s*\?\?", window):
        return True
    return False


def check_getnamed(cat, own, sets):
    out = {k: [] for k in sets}
    n = 0
    for path in code_files():
        raw = open(path, encoding="utf-8", errors="replace").read()
        lines = raw.split("\n")
        for i, l in enumerate(lines):
            if l.strip().startswith("//"):
                continue
            for m in GETNAMED_RE.finditer(l):
                dtype = m.group(1) or m.group(2)
                name = m.group(3)
                if m.group(5) == "false":
                    continue
                n += 1
                for k, pkgs in sets.items():
                    r = resolves(cat, own, name, pkgs, dtype)
                    if r or r is None and name in own:
                        continue
                    needs = sorted(definers(cat, name, dtype)) or ["?"]
                    status = "guarded" if dlc_guard_near(lines, i, set(needs), None) else "problem"
                    out[k].append(Finding("getnamed", path, i + 1, name, needs,
                                          "%s named %s errors when missing" % (dtype, name), status))
    return out, n


def game_defof_classes(own_defof):
    """Every XDefOf class Rimfolk's code names that isn't one of its own: the game's."""
    names = set()
    for path in code_files():
        s = open(path, encoding="utf-8", errors="replace").read()
        names.update(re.findall(r"\b(\w+DefOf)\.\w+", s))
    return names - own_defof


def check_dlc_defof(cat, sets, own_defof, skips):
    """Uses of the game's own DefOf fields whose def only a DLC (or a mod) has: null without it."""
    out = {k: [] for k in sets}
    uses = 0
    game = game_defof_classes(own_defof)
    for path in code_files():
        raw = open(path, encoding="utf-8", errors="replace").read()
        code = strip_code(raw).split("\n")
        lines = raw.split("\n")
        for i, l in enumerate(code):
            for m in re.finditer(r"\b(\w+DefOf)\.(\w+)\b", l):
                cls, name = m.groups()
                if cls not in game:
                    continue
                dtype = cls[:-2]
                d = definers(cat, name, dtype)
                if not d or CORE in d:
                    continue
                d = {p for p in d if p.startswith("ludeon.")}  # the game's DefOf names only the game's and DLCs' defs
                if not d:
                    continue
                uses += 1
                before, after = l[:m.start()], l[m.end():]
                token = cls + "." + name
                if re.search(r"(?:==|!=)\s*\(?\s*$", before) or re.match(r"\s*\)?\s*(?:==|!=)", after):
                    status = "compared"
                elif re.search(r"\b(?:HasHediff|GetFirstHediffOfDef|HasPrecept|HasMeme|Contains|IsHediff|HasTrait|IsDef)\s*\(\s*$",
                               before) or re.match(r"\s*[,)]", after) and re.search(r"\b(?:Any|Contains|Has\w*)\s*\([^()]*$", before):
                    status = "compared"
                elif dlc_guard_near(lines, i, d, token):
                    status = "guarded"
                else:
                    status = "problem"
                key = (os.path.relpath(path, ROOT), token)
                if status == "problem" and key in skips:
                    skips[key][1] = True
                    status = "read"
                for k, pkgs in sets.items():
                    if d & pkgs:
                        continue
                    out[k].append(Finding("dlcdefof", path, i + 1, token, sorted(d),
                                          "%s is null without %s" % (token, ", ".join(sorted(d))), status))
    return out, uses


TEX_CALL = re.compile(r"(ContentFinder\s*<\s*(?:UnityEngine\.)?Texture2D\s*>\s*\.\s*Get|MaterialPool\s*\.\s*MatFrom)\s*\(")
# Texture paths that aren't Rimfolk's, read by hand: where each comes from, and why a game without it shows no error.
GAME_TEXTURES = {
    "World/WorldObjects/Expanding/Town": "the base game's town icon",
    "Things/Pawn/Animal/Flight/Flying": "Dragon's Descent's flying beast, drawn only once a silent ContentFinder check in GodSky.cs found both frames",
}


def own_texture(p):
    base = os.path.join(ROOT, "Textures", *p.split("/"))
    return any(os.path.exists(base + ext) for ext in (".png", ".dds", ".jpg", ".psd")) or \
        any(os.path.exists(base + suf + ".png") for suf in ("_north", "_south", "_east", "_west", "_a", "_b")) or \
        os.path.isdir(base)


def call_args(s, start):
    """The arguments of a call whose "(" is just before start, split at its own commas."""
    args, depth, cur, i = [], 0, "", start
    in_str = False
    while i < len(s):
        c = s[i]
        if in_str:
            cur += c
            if c == "\\":
                cur += s[i + 1:i + 2]
                i += 1
            elif c == '"':
                in_str = False
        elif c == '"':
            in_str = True
            cur += c
        elif c in "([{":
            depth += 1
            cur += c
        elif c in ")]}":
            if depth == 0:
                args.append(cur.strip())
                return args
            depth -= 1
            cur += c
        elif c == "," and depth == 0:
            args.append(cur.strip())
            cur = ""
        else:
            cur += c
        i += 1
    return args


def texture_finding(path, line, text, what):
    for prefix, why in GAME_TEXTURES.items():
        if text.startswith(prefix):
            return Finding("textures", path, line, text, [why], "%s (%s)" % (what, why), "read")
    return Finding("textures", path, line, text, ["?"], what + ": not Rimfolk's, and not one read by hand")


def check_textures(sets):
    """Texture paths that log an error when missing and are not Rimfolk's own."""
    out = {k: [] for k in sets}
    n = 0
    for path in code_files():
        raw = open(path, encoding="utf-8", errors="replace").read()
        consts = dict(re.findall(r"(?:const|static\s+readonly)\s+string\s+(\w+)\s*=\s*\"([^\"]*)\"", raw))
        for m in TEX_CALL.finditer(raw):
            args = call_args(raw, m.end())
            if not args:
                continue
            if m.group(1).startswith("ContentFinder") and len(args) > 1 and args[1] == "false":
                continue
            n += 1
            line = raw[:m.start()].count("\n") + 1
            first = args[0]
            parts = [x.strip() for x in first.split("+")]
            if parts[0] in consts and consts[parts[0]].startswith("ColonyCouncil/") and own_texture(consts[parts[0]].rstrip("/")):
                continue  # a name under one of Rimfolk's own folders (GodSky's Dir + name)
            if not all(x.startswith('"') or x in consts for x in parts):
                for k in sets:
                    out[k].append(texture_finding(path, line, first, "texture by a path the audit can't read (%s), errors when missing" % first))
                continue
            text = "".join(x.strip('"') if x.startswith('"') else consts[x] for x in parts)
            if own_texture(text):
                continue
            for k in sets:
                out[k].append(texture_finding(path, line, text, "texture %s errors when missing" % text))
    return out, n


def check_def_textures(files, sets):
    out = {k: [] for k in sets}
    n = 0
    for path, root in files:
        for e in root.iter():
            if not isinstance(e.tag, str):
                continue
            if e.tag in ("texPath", "iconPath") or e.tag.endswith("TexPath") or e.tag.endswith("IconPath"):
                p = (e.text or "").strip()
                if not p:
                    continue
                n += 1
                if own_texture(p):
                    continue
                for k in sets:
                    out[k].append(texture_finding(path, line_of(path, p), p, "%s %s is not under Textures/" % (e.tag, p)))
    return out, n


# -------------------------------------------------------------------------------------------------- skips, report

def load_skips():
    """(file, DefOfClass.Field) -> [why, used]: the game's DLC DefOf uses read by hand and found safe."""
    skips = {}
    if not os.path.exists(SKIPS):
        return skips
    for n, line in enumerate(open(SKIPS, encoding="utf-8"), 1):
        line = line.rstrip("\n")
        if not line.strip() or line.startswith("#"):
            continue
        m = re.match(r"^(\S+)\s+(\w+DefOf\.\w+)\s+(.+)$", line)
        if not m:
            print("plainlist_skips.txt:%d: not 'file DefOf.Field why': %s" % (n, line), file=sys.stderr)
            continue
        skips[(m.group(1), m.group(2))] = [m.group(3).strip(), False]
    return skips


def gather():
    cat = load_catalogue()
    sets = package_sets()
    classes = own_classes()
    files, own, names = parse_defs()
    skips = load_skips()
    results = {}
    counts = {}
    r, soft, refs, empty = check_defs(cat, own, names, files, classes, sets)
    results["defs"] = r
    counts["empty"] = empty
    counts["defs"] = len(refs)
    counts["soft"] = soft
    results["patches"], counts["patches"] = check_patches(cat, own, sets)
    results["defof"], counts["defof"], own_defof = check_defof(cat, own, sets)
    results["getnamed"], counts["getnamed"] = check_getnamed(cat, own, sets)
    results["dlcdefof"], counts["dlcdefof"] = check_dlc_defof(cat, sets, own_defof, skips)
    results["picks"], counts["picks"] = check_kind_gear(cat, files, sets)
    t1, n1 = check_textures(sets)
    t2, n2 = check_def_textures(files, sets)
    results["textures"] = {k: t1[k] + t2[k] for k in sets}
    counts["textures"] = n1 + n2
    return sets, results, counts, skips


def problems(results, setname, status=("problem",)):
    out = []
    seen = set()
    for kind, per in results.items():
        for f in per[setname]:
            if f.status not in status:
                continue
            key = (f.kind, f.where(), f.name)
            if key in seen:
                continue
            seen.add(key)
            out.append(f)
    return out


def summary(sets, results, counts):
    rows = []
    for k in sets:
        p = problems(results, k)
        by = {}
        for f in p:
            by[f.kind] = by.get(f.kind, 0) + 1
        g = len(problems(results, k, ("guarded", "compared", "read")))
        rows.append((k, len(p), by, g, counts["soft"][k]))
    return rows


def report_md(sets, results, counts, skips):
    lines = [BEGIN, "", "Written by `python3 Tools/plainlist_audit.py --write`; do not edit by hand.", ""]
    lines.append("Read: %d def references in Defs/, %d patch operations, %d fields of Rimfolk's [DefOf] classes, %d "
                 "GetNamed/Named calls by literal name, %d uses of the game's DefOf fields for a DLC's def, %d peoples' "
                 "kinds' gear lists, %d texture paths." % (counts["defs"], counts["patches"], counts["defof"],
                                                          counts["getnamed"], counts["dlcdefof"], counts["picks"],
                                                          counts["textures"]))
    lines.append("")
    lines.append("| Set | Problems | Of which | Guarded, compared or read by hand | Soft names not there (no error) | "
                 "Soft lists with none there |")
    lines.append("|---|---|---|---|---|---|")
    for k, n, by, g, soft in summary(sets, results, counts):
        lines.append("| %s | %d | %s | %d | %d | %d |" % (k, n, ", ".join("%s %d" % x for x in sorted(by.items())) or "none",
                                                          g, soft, len(counts["empty"][k])))
    lines.append("")
    for k in sets:
        p = problems(results, k)
        if not p:
            continue
        lines.append("### Problems with %s" % k)
        lines.append("")
        for f in sorted(p, key=lambda f: (f.kind, f.where())):
            lines.append("- %s `%s`: %s (needs %s)" % (f.kind, f.where(), f.what, ", ".join(f.needs)))
        lines.append("")
    read = [f for f in problems(results, "core", ("read",)) if f.kind == "dlcdefof"]
    lines.append("### The game's DefOf fields for a DLC's def, read by hand (Tools/plainlist_skips.txt)")
    lines.append("")
    lines.append("%d uses, each found safe without the DLC: %s." % (
        len(read), "; ".join(sorted({"%s (%s)" % (f.name, os.path.basename(f.path)) for f in read})) or "none"))
    lines.append("")
    tex = [f for f in problems(results, "core", ("read",)) if f.kind == "textures"]
    lines.append("### Texture paths that aren't Rimfolk's")
    lines.append("")
    lines.append("%d, each read by hand: %s." % (
        len(tex), "; ".join(sorted({"`%s` (%s)" % (f.name, f.needs[0]) for f in tex})) or "none"))
    lines.append("")
    groups = {}
    for path, owner, field, names in counts["empty"]["core"]:
        key = "%s `%s`" % (os.path.relpath(path, ROOT).split(os.sep)[1], field)
        groups[key] = groups.get(key, 0) + 1
    lines.append("### Soft lists with nothing there in the base game alone")
    lines.append("")
    lines.append("Lists of names read in code (a gift's trait, a portrait's genes, a room theme's furniture, an effect's "
                 "fleck): no error, the code passes over a name it doesn't find, but nothing in the list is there with the "
                 "base game alone, so what the code does with it falls to its fallback. %d lists; by folder and field, the "
                 "most: %s. `--all` lists them." % (len(counts["empty"]["core"]), ", ".join(
                     "%s %d" % kv for kv in sorted(groups.items(), key=lambda kv: (-kv[1], kv[0]))[:12])))
    lines.append("")
    lines.append(END)
    return "\n".join(lines)


def main():
    args = sys.argv[1:]
    only = args[args.index("--set") + 1] if "--set" in args else None
    show_all = "--all" in args
    sets, results, counts, skips = gather()
    print("Read %d def references, %d patch operations, %d [DefOf] fields, %d GetNamed calls, %d DLC DefOf uses, %d texture paths."
          % (counts["defs"], counts["patches"], counts["defof"], counts["getnamed"], counts["dlcdefof"], counts["textures"]))
    for k, n, by, g, soft in summary(sets, results, counts):
        if only and k != only:
            continue
        print("%-9s %3d problems (%s); %d guarded, compared or read; %d soft names not there"
              % (k, n, ", ".join("%s %d" % x for x in sorted(by.items())) or "none", g, soft))
    failed = False
    for k in sets:
        if only and k != only:
            continue
        p = problems(results, k)
        if p:
            print("\n== %s" % k)
            for f in sorted(p, key=lambda f: (f.kind, f.where())):
                print("  %-9s %s: %s (needs %s)" % (f.kind, f.where(), f.what, ", ".join(f.needs)))
            if k in CHECKED_SETS:
                failed = True
        if show_all:
            for f in sorted(problems(results, k, ("guarded", "compared", "read")), key=lambda f: (f.kind, f.where())):
                print("  [%s] %-9s %s: %s" % (f.status, f.kind, f.where(), f.what))
            for path, owner, field, names in sorted(counts["empty"][k]):
                print("  [soft, none there] %s %s %s: %s" % (os.path.relpath(path, ROOT), owner, field, ", ".join(names[:6])))
    stale = [k for k, v in skips.items() if not v[1]]
    for f, t in stale:
        print("stale skip (no such use left to read, or now guarded): %s %s" % (f, t))
        failed = True
    if "--write" in args:
        md = report_md(sets, results, counts, skips)
        text = open(DOC, encoding="utf-8").read() if os.path.exists(DOC) else ""
        if BEGIN in text and END in text:
            text = text[:text.index(BEGIN)] + md + text[text.index(END) + len(END):]
        else:
            text = text + ("\n" if text else "") + md + "\n"
        open(DOC, "w", encoding="utf-8").write(text)
        print("wrote %s" % os.path.relpath(DOC, ROOT))
    if "--check" in args:
        if failed:
            print("plain list: problems above")
            sys.exit(1)
        print("plain list: OK")


if __name__ == "__main__":
    main()
