#!/usr/bin/env python3
"""The player's mod pool: a compact catalogue of what the player's installed mods add, for "draw from the full mod pool".

Reads what Collect-ModDefs.ps1 collects on the player's computer (the game's Data folder, each mod's Defs and Patches in
the folders RimWorld 1.7 loads, mods.txt and ModsConfig.xml), resolves def inheritance (ParentName, Abstract, lists that
add to the parent's unless Inherit="False"), and writes small tab-separated tables, one row per def, each with the
package id of the mod that adds it, whether that mod is active in the player's mod list (ModsConfig.xml) and, given a
save, whether it is in that save's mod list. Only mods that support RimWorld 1.6 or 1.7 (their About.xml's
supportedVersions) are catalogued, active or not; the rest are listed in mods.tsv as such and their defs left out:

  mods.tsv, apparel.tsv, weapons.tsv, items.tsv, races.tsv (humanlike races and animals), xenotypes.tsv, genes.tsv,
  traits.tsv, abilities.tsv, pawnkinds.tsv, factions.tsv, memes.tsv, buildings.tsv (beds, tents, fires, lights, tables,
  seats, work spots and benches, walls, doors, fences, storage and spots, by what each is for), and defs.tsv.gz: every
  def of every type
  (type, defName, mod, active), for checking any name Rimfolk refers to

Patches are not applied (a patch that adds a tag to another mod's apparel isn't seen); defs are as their files write
them, less what `MayRequire` and `MayRequireAnyOf` leave out for the player's mod list, as the game does: a def that
names a package the player hasn't loaded, and inside a def every element that does (a weapon tag, a comp, a tool); an
abstract parent with such a `MayRequire` is not there to inherit from. Build anything for the player from the active rows ("active" = yes): the catalogue holds every mod subscribed, many of
them not in the game. Run:
  python3 Tools/mod_pool.py <folder with Data, Mods, mods.txt, ModsConfig.xml> docs/player-mods [save.rws]
"""
import csv
import gzip
import os
import re
import sys
import xml.etree.ElementTree as ET

DLC = {"Core": "ludeon.rimworld", "Royalty": "ludeon.rimworld.royalty", "Ideology": "ludeon.rimworld.ideology",
       "Biotech": "ludeon.rimworld.biotech", "Anomaly": "ludeon.rimworld.anomaly", "Odyssey": "ludeon.rimworld.odyssey"}


def read_mods(root):
    """folder -> (packageId, name); and the active package ids in load order."""
    folders = {}
    with open(os.path.join(root, "mods.txt"), encoding="utf-8-sig") as f:
        for row in csv.reader(f, delimiter="\t"):
            if not row or row[0] == "folder" or len(row) < 3:
                continue
            folders[row[0]] = (row[1].strip().lower(), row[2].strip())
    # mods.txt's id can be a dependency's (the collector took the first <packageId> in About.xml): the mod's own is the
    # top-level one, and so is its name.
    for folder in list(folders):
        about = parse(os.path.join(root, "Mods", folder, "About", "About.xml"))
        if about is None:
            continue
        pid = about.find("packageId")
        name = about.find("name")
        folders[folder] = ((pid.text or "").strip().lower() if pid is not None and pid.text else folders[folder][0],
                           (name.text or "").strip() if name is not None and name.text else folders[folder][1])
    active = []
    cfg = os.path.join(root, "ModsConfig.xml")
    if os.path.exists(cfg):
        try:
            t = ET.parse(cfg)
            am = t.getroot().find("activeMods")
            if am is not None:
                active = [li.text.strip().lower() for li in am.findall("li") if li.text]
        except ET.ParseError:
            pass
    return folders, active


def versions_of(root, folder):
    """The game versions a mod's About.xml says it supports."""
    about = os.path.join(root, "Mods", folder, "About", "About.xml")
    try:
        t = parse(about)
        sv = t.find("supportedVersions") if t is not None else None
        return [li.text.strip() for li in sv.findall("li") if li.text] if sv is not None else []
    except Exception:
        return []


def save_steam_ids(path):
    """A save's mods as {package id: Steam Workshop id} (its meta's modIds and modSteamIds side by side; 0 for a local
    mod), or None without a save."""
    if not path or not os.path.exists(path):
        return None
    with open(path, encoding="utf-8-sig", errors="replace") as f:
        head = f.read(200000)
    ids = re.search(r"<modIds>(.*?)</modIds>", head, re.S)
    steam = re.search(r"<modSteamIds>(.*?)</modSteamIds>", head, re.S)
    if not ids or not steam:
        return {}
    a = [x.strip().lower() for x in re.findall(r"<li>([^<]+)</li>", ids.group(1))]
    b = [x.strip() for x in re.findall(r"<li>([^<]+)</li>", steam.group(1))]
    return {package(k): v for k, v in zip(a, b)}


def newest_version(vs):
    """The newest game version up to 1.7 a mod says it supports, as a tuple ((0, 0) for none)."""
    best = (0, 0)
    for v in vs or []:
        m = re.match(r"^(\d+)\.(\d+)$", v.strip())
        if m and best < (int(m.group(1)), int(m.group(2))) <= (1, 7):
            best = (int(m.group(1)), int(m.group(2)))
    return best


def loaded_copy(folders, versions, steam=None):
    """Where two or more subscribed mods share a package id (a mod and its continuation, such as A RimWorld of Magic and
    A RimWorld of Magic (Continued)), the one the game loads for that id: the one the save was played with (its Steam
    id in the save's modSteamIds), else the one for the newest game version up to 1.7, else the newest Workshop item.
    Returns {folder left out: folder loaded}."""
    by_pid = {}
    for folder, (pid, _) in folders.items():
        by_pid.setdefault(package(pid), []).append(folder)
    out = {}
    for pid, fs in by_pid.items():
        if len(fs) < 2:
            continue
        chosen = None
        if steam and steam.get(pid) and steam[pid] != "0":
            chosen = next((f for f in fs if f == steam[pid]), None)
        if chosen is None:
            chosen = max(fs, key=lambda f: (newest_version(versions.get(f)), f.isdigit(), int(f) if f.isdigit() else 0, f))
        for f in fs:
            if f != chosen:
                out[f] = chosen
    return out


def save_mods(path):
    """The package ids a save's meta lists (the mods it was played with)."""
    if not path or not os.path.exists(path):
        return None
    with open(path, encoding="utf-8-sig", errors="replace") as f:
        head = f.read(200000)
    m = re.search(r"<modIds>(.*?)</modIds>", head, re.S)
    return set(x.strip().lower() for x in re.findall(r"<li>([^<]+)</li>", m.group(1))) if m else set()


SUPPORTED = ("1.6", "1.7")

# The game and its five DLCs: always loaded, whatever ModsConfig lists.
ALWAYS_LOADED = {"ludeon.rimworld", "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech",
                 "ludeon.rimworld.anomaly", "ludeon.rimworld.odyssey"}


def package(pid):
    """A package id as the game compares it for MayRequire (ModLister's ignorePostfix): lower case, no `_steam`."""
    pid = (pid or "").strip().lower()
    return pid[:-len("_steam")] if pid.endswith("_steam") else pid


def requirement_met(e, loaded, any_of=True):
    """Whether an element's MayRequire (every package, comma-separated) and MayRequireAnyOf (any one) hold for the loaded
    packages (LoadedModManager, DirectXmlToObject). XmlInheritance checks only MayRequire on a parent: any_of False."""
    req = e.attrib.get("MayRequire")
    if req is not None and not all(package(x) in loaded for x in req.split(",")):
        return False
    anyof = e.attrib.get("MayRequireAnyOf") if any_of else None
    if anyof is not None and anyof.strip() and not any(package(x) in loaded for x in anyof.split(",")):
        return False
    return True


def prune(e, loaded):
    """Drops, everywhere inside a def, the elements whose MayRequire or MayRequireAnyOf the loaded packages don't meet."""
    for c in list(e):
        if not isinstance(c.tag, str):
            continue
        if not requirement_met(c, loaded):
            e.remove(c)
        else:
            prune(c, loaded)


def _child(base, name):
    """base/name, matching the name's case as Windows does (LoadFolders.xml may write "mods/odyssey" for "Mods/Odyssey")."""
    for part in [p for p in name.replace("\\", "/").split("/") if p]:
        p = os.path.join(base, part)
        if not os.path.exists(p) and os.path.isdir(base):
            p = next((os.path.join(base, x) for x in os.listdir(base) if x.lower() == part.lower()), p)
        base = p
    return base


def load_folders(moddir, active):
    """The folders of a mod that RimWorld 1.7 loads for this mod list: those its LoadFolders.xml names for 1.7 (else for
    the newest version before it), each with its IfModActive (any of), IfModActiveAll and IfModNotActive (none of) kept;
    else its root, Common and its newest version folder up to 1.7. A mod's folders for older versions are never read, and
    a mod folder kept for a mod the player hasn't enabled neither (their defs would otherwise stand for the mod's own)."""
    def on(ids):
        return [x.strip().lower() in active for x in (ids or "").split(",") if x.strip()]
    lf = parse(_child(moddir, "LoadFolders.xml")) if os.path.exists(_child(moddir, "LoadFolders.xml")) else None
    if lf is not None:
        best, best_v = None, (0, 0)
        for node in lf:
            m = re.match(r"^v(\d+)\.(\d+)$", node.tag if isinstance(node.tag, str) else "")
            if m and best_v <= (int(m.group(1)), int(m.group(2))) <= (1, 7):
                best, best_v = node, (int(m.group(1)), int(m.group(2)))
        if best is not None:
            out = []
            for li in best.findall("li"):
                a, al, no = li.attrib.get("IfModActive"), li.attrib.get("IfModActiveAll"), li.attrib.get("IfModNotActive")
                if (a and not any(on(a))) or (al and not all(on(al))) or (no and any(on(no))):
                    continue
                out.append((li.text or "").strip().strip("/\\"))
            if out:
                return out
    newest, newest_v = None, (0, 0)
    for d in os.listdir(moddir):
        m = re.match(r"^v?(\d+)\.(\d+)$", d)
        if m and os.path.isdir(os.path.join(moddir, d)) and newest_v <= (int(m.group(1)), int(m.group(2))) <= (1, 7):
            newest, newest_v = d, (int(m.group(1)), int(m.group(2)))
    return ["", "Common"] + ([newest] if newest else [])


def def_files(root, folders, skip=(), active=()):
    """(packageId, path) of every def file: the game's own, then each mod's Defs folders in the folders 1.7 loads, in the
    player's load order (the mods not in their list after it), so that a later def of the same name wins as in the game."""
    data = os.path.join(root, "Data")
    order = {p: i for i, p in enumerate(active)}
    if os.path.isdir(data):
        for d in sorted(os.listdir(data), key=lambda d: (list(DLC).index(d) if d in DLC else len(DLC), d)):
            pid = DLC.get(d, "ludeon.rimworld." + d.lower())
            for dp, _, fs in os.walk(os.path.join(data, d)):
                if "Defs" not in dp.replace("\\", "/").split("/"):
                    continue
                for f in sorted(fs):
                    if f.lower().endswith(".xml"):
                        yield pid, os.path.join(dp, f)
    mods = os.path.join(root, "Mods")
    if os.path.isdir(mods):
        for d in sorted(os.listdir(mods), key=lambda d: (order.get(folders.get(d, (d.lower(),))[0], len(order)), d)):
            if d in skip:
                continue
            pid = folders.get(d, (d.lower(), d))[0]
            moddir = os.path.join(mods, d)
            for folder in load_folders(moddir, set(active)):
                for dp, dirs, fs in os.walk(_child(_child(moddir, folder), "Defs")):
                    dirs.sort()
                    for f in sorted(fs):
                        if f.lower().endswith(".xml"):
                            yield pid, os.path.join(dp, f)


def parse(path):
    try:
        with open(path, "rb") as f:
            raw = f.read()
        return ET.fromstring(raw.decode("utf-8-sig", errors="replace").encode("utf-8"))
    except (ET.ParseError, ValueError, OSError):
        return None


def merge(parent, child):
    """A copy of parent with child's fields over it: lists add unless Inherit="False", other fields replace."""
    out = ET.Element(child.tag, dict(child.attrib))
    seen = {}
    for c in list(parent):
        cc = ET.fromstring(ET.tostring(c))
        out.append(cc)
        seen.setdefault(c.tag, []).append(cc)
    for c in list(child):
        inherit = c.attrib.get("Inherit", "True").lower() != "false"
        if c.tag in seen and inherit and len(c) and all(x.tag == "li" for x in c) and all(
                len(p) == 0 or all(x.tag == "li" for x in p) for p in seen[c.tag]):
            target = seen[c.tag][0]
            for x in list(c):
                target.append(ET.fromstring(ET.tostring(x)))
            continue
        if c.tag in seen and inherit and len(c) and not all(x.tag == "li" for x in c):
            target = seen[c.tag][0]
            merged = merge(target, c)
            out.remove(target)
            out.append(merged)
            seen[c.tag] = [merged]
            continue
        for t in seen.get(c.tag, []):
            if t in list(out):
                out.remove(t)
        cc = ET.fromstring(ET.tostring(c))
        out.append(cc)
        seen[c.tag] = [cc]
    return out


def text(e, path, default=""):
    x = e.find(path)
    return (x.text or "").strip() if x is not None and x.text else default


def lis(e, path):
    x = e.find(path)
    if x is None:
        return []
    return [(li.text or "").strip() for li in x.findall("li") if li.text and li.text.strip()]


def comp_names(d):
    """The classes of a def's comps, as the game names them: a li's Class (CompProperties_Drug) and its compClass (CompArt)."""
    names = []
    comps = d.find("comps")
    for li in (comps.findall("li") if comps is not None else []):
        for n in (li.attrib.get("Class", ""), text(li, "compClass")):
            n = n.split(".")[-1].strip()
            if n and n not in names:
                names.append(n)
    return names


def drug_comp(d):
    comps = d.find("comps")
    for li in (comps.findall("li") if comps is not None else []):
        if li.attrib.get("Class", "").split(".")[-1] == "CompProperties_Drug":
            return li
    return None


def rot_days(d):
    comps = d.find("comps")
    for li in (comps.findall("li") if comps is not None else []):
        if li.attrib.get("Class", "").split(".")[-1] == "CompProperties_Rottable":
            return text(li, "daysToRotStart") or "2"
    return ""


def research_of(e):
    """The research a recipe, a recipe maker or a sown plant needs (one name, or a list; a mod that writes the one name
    inside an li, as Vanilla Furniture Expanded - Art does, is read as the game reads it, by its text)."""
    one = e.find("researchPrerequisite")
    out = ["".join(one.itertext()).strip() if one is not None else ""] + lis(e, "researchPrerequisites")
    return [x for x in out if x]


TECHS = ["Undefined", "Animal", "Neolithic", "Medieval", "Industrial", "Spacer", "Ultra", "Archotech"]

DOOR_CLASS = re.compile(r"Door|Curtain|HayFlap|Archway|CastleGate", re.I)


def building_roles(d, work):
    """What a building is for, as a camp (Camps/CampBuildMath.cs) or anyone furnishing a place picks it: bed, bedroll,
    tent, sleepingspot, doublebed, medical, animalbed; fire (a cooking fire), hearth, brazier, torch, lamp (a light that
    needs power); table, seat; workspot (a work table that costs nothing), bench, with butcher, cook or craft for the
    work done there; wall, door, fence; storage; spot (meditation, party), picket (a hitching spot). Blank when none."""
    dn = text(d, "defName")
    label = text(d, "label").lower()
    name = (dn + " " + label).lower()
    tc = text(d, "thingClass")
    comps = comp_names(d)
    b = d.find("building")
    has_cost = d.find("costList") is not None and len(d.find("costList")) > 0 or bool(text(d, "costStuffCount"))
    power = any(c in ("CompPowerTrader", "CompProperties_Power") for c in comps)
    buildable = bool(text(d, "designationCategory"))
    size = text(d, "size").replace(" ", "")
    roles = []
    if "Bed" in tc or "CompAssignableToPawn_Bed" in comps:
        humanlike = text(b, "bed_humanlike", "true").lower() != "false" if b is not None else True
        if not humanlike or "animal" in name:
            roles.append("animalbed")
        elif any(x in name for x in ("hospital", "operating", "medbay", "medical")) or (b is not None and text(b, "bed_defaultMedical").lower() == "true"):
            roles.append("medical")
        elif size in ("(1,1)",) or "crib" in name or "baby" in name:
            roles.append("crib")
        elif "CompProperties_Tent" in comps or " tent" in " " + label:
            roles.append("tent")
        elif "spot" in name and not has_cost:
            roles.append("sleepingspot" if size != "(2,2)" else "doublebed")
        elif "bedroll" in name:
            roles.append("bedroll" if size != "(2,2)" else "doublebed")
        elif size == "(2,2)":
            roles.append("doublebed")
        else:
            roles.append("bed")
        return roles
    if not buildable:
        return roles
    glow = any(c in ("CompProperties_Glower", "CompGlower") or "Glower" in c for c in comps)
    fuel = "CompProperties_Refuelable" in comps
    if "WorkTable" in tc:
        roles.append("workspot" if not has_cost else "bench")
        if "cook" in work and glow and fuel and not power:
            roles.insert(0, "fire")
        return roles
    if glow and power:
        roles.append("lamp")
    elif glow:
        if "brazier" in name:
            roles.append("brazier")
        elif any(x in name for x in ("torch", "lamp", "candle", "lantern")):
            roles.append("torch")
        elif fuel and any(x in name for x in ("fire", "hearth")):
            roles.append("hearth")
    if text(d, "surfaceType") == "Eat":
        roles.append("table")
    if b is not None and text(b, "isSittable").lower() == "true":
        roles.append("seat")
    if DOOR_CLASS.search(tc) and "Button" not in tc and "Remote" not in tc:
        roles.append("door")
    elif text(d, "holdsRoof").lower() == "true" and text(d, "passability") == "Impassable" and "Wall" in lis(d, "graphicData/linkFlags") + lis(d, "building/linkFlags") or (
            text(d, "holdsRoof").lower() == "true" and text(d, "passability") == "Impassable" and "wall" in name):
        roles.append("wall")
    elif "Fences" in lis(d, "graphicData/linkFlags") or "fence" in name and text(d, "passability") == "Impassable":
        roles.append("fence")
    if ("Storage" in tc or "Shelf" in tc) and not power:
        roles.append("storage")
    if "CompProperties_HitchingSpot" in comps or "hitching" in name:
        roles.append("picket")
    elif "spot" in name and not has_cost and not roles:
        roles.append("spot")
    return roles


class Pool:
    """Every def the game would read for the player's mod list, before patches: `defs` is [(packageId, element)] in load
    order (abstract defs left out), `resolved(e)` the def with its ParentName inheritance applied, `on(pid)` whether a mod
    is the game's own or active in the player's list. Other tools read the collection through this
    (Tools/weapon_extract.py)."""

    def __init__(self, root, save=None):
        self.folders, self.active = read_mods(root)
        self.active_set = set(self.active)
        self.loaded = {package(p) for p in self.active} | ALWAYS_LOADED
        self.dropped = []  # (pid, tag, defName) of defs the player's mod list leaves out by MayRequire
        self.versions = {d: versions_of(root, d) for d in self.folders}
        self.old_only = {d for d, v in self.versions.items() if v and not any(x in SUPPORTED for x in v)}
        # A second copy of a package id the game doesn't load (28 November 2026: the player has both A RimWorld of Magic
        # and its continuation subscribed, under one id): its defs left out, as the old-only mods' are.
        self.duplicates = loaded_copy({d: v for d, v in self.folders.items() if d not in self.old_only}, self.versions,
                                      save_steam_ids(save))
        self.old_only = self.old_only | set(self.duplicates)
        self.named = {}   # (tag, Name) -> [(pid, element)], for inheritance
        self.defs = []    # (pid, element)
        self.owner = {}   # id(element) -> pid
        self._cache = {}
        for pid, path in def_files(root, self.folders, self.old_only, self.active):
            r = parse(path)
            if r is None:
                continue
            for e in list(r):
                if not isinstance(e.tag, str):
                    continue
                self.owner[id(e)] = pid
                n = e.attrib.get("Name")
                if n and requirement_met(e, self.loaded, any_of=False):
                    self.named.setdefault((e.tag, n), []).append((pid, e))
                    self.named.setdefault(("*", n), []).append((pid, e))
                if e.attrib.get("Abstract", "").lower() == "true":
                    continue
                if e.find("defName") is not None:
                    if not requirement_met(e, self.loaded):
                        self.dropped.append((pid, e.tag.split(".")[-1], text(e, "defName")))
                        continue
                    self.defs.append((pid, e))

    def on(self, pid):
        return pid in self.active_set or pid.startswith("ludeon.")

    def parent_of(self, e, p):
        """The parent the game takes: its own mod's of that name, else the last of a mod in the list, else the last."""
        for key in ((e.tag, p), ("*", p)):
            cands = self.named.get(key)
            if cands:
                mine = [x for q, x in cands if q == self.owner.get(id(e))]
                on = [x for q, x in cands if q in self.active_set or q.startswith("ludeon.")]
                return (mine or on or [x for _, x in cands])[-1]
        return None

    def resolved(self, e, depth=0):
        key = id(e)
        if key in self._cache:
            return self._cache[key]
        p = e.attrib.get("ParentName")
        if p and depth < 30:
            parent = self.parent_of(e, p)
            r = merge(self.resolved(parent, depth + 1), e) if parent is not None else e
        else:
            r = e
        prune(r, self.loaded)
        self._cache[key] = r
        return r


def main(root, out, save=None):
    pool = Pool(root, save)
    folders, active, active_set = pool.folders, pool.active, pool.active_set
    dup = pool.duplicates
    in_save = save_mods(save)
    versions = pool.versions
    old_only = pool.old_only
    defs = pool.defs
    resolved = pool.resolved

    os.makedirs(out, exist_ok=True)
    tables = {k: [] for k in ["apparel", "weapons", "items", "races", "xenotypes", "genes", "traits", "abilities",
                              "pawnkinds", "factions", "memes", "buildings"]}
    class Last(dict):
        """The last def of a name wins, as in the game; one of a mod not in the player's list never replaces one that is."""
        def __setitem__(self, key, row):
            if key not in self or self[key][2] != "yes" or row[2] == "yes":
                super().__setitem__(key, row)

    # How an item is come by in the player's game (their active mods): the recipes that make it, its recipe maker, the
    # crops sown for it, each with the research it needs; madeTech is the age of the easiest of them (Undefined for one
    # that needs no research, blank when none makes it).
    research_tech = {}
    made = {}
    for pid, e in defs:
        if not (pid in active_set or pid.startswith("ludeon.")):
            continue
        tag = e.tag.split(".")[-1]
        d = resolved(e)
        if tag == "ResearchProjectDef":
            research_tech[text(d, "defName")] = text(d, "techLevel") or "Undefined"
        elif tag == "RecipeDef":
            prods = d.find("products")
            for p in (list(prods) if prods is not None else []):
                if isinstance(p.tag, str) and p.tag != "li":
                    made.setdefault(p.tag, []).append(research_of(d))
        elif tag == "ThingDef":
            rm = d.find("recipeMaker")
            if rm is not None:
                made.setdefault(text(d, "defName"), []).append(research_of(rm))
            pl = d.find("plant")
            if pl is not None and text(pl, "harvestedThingDef") and pl.find("sowTags") is not None:
                made.setdefault(text(pl, "harvestedThingDef"), []).append(lis(pl, "sowResearchPrerequisites"))

    def made_tech(dn):
        ways = made.get(dn)
        if not ways:
            return ""
        def need(rs):
            return max((TECHS.index(research_tech.get(r, "Undefined")) if research_tech.get(r, "Undefined") in TECHS else 0
                        for r in rs), default=0)
        return TECHS[min(need(rs) for rs in ways)]

    def research_age(rs):
        """The age of the research a building needs: the most advanced of its prerequisites (Undefined for none)."""
        known = [research_tech.get(r) for r in rs]
        return TECHS[max((TECHS.index(t) for t in known if t in TECHS), default=0)] if rs else "Undefined"

    # The work done at a bench, from its recipes (its own list, and the recipes that name it as a user): butcher, cook,
    # craft, art, medicine.
    skill_word = {"Cooking": "cook", "Crafting": "craft", "Artistic": "art", "Medicine": "medicine"}
    recipe_kind = {}
    bench_work = {}
    for pid, e in defs:
        if e.tag.split(".")[-1] != "RecipeDef":
            continue
        d = resolved(e)
        rn = text(d, "defName")
        kind = "butcher" if "butcher" in rn.lower() else skill_word.get(text(d, "workSkill"), "")
        if not kind:
            continue
        recipe_kind[rn] = kind
        for u in lis(d, "recipeUsers"):
            bench_work.setdefault(u, set()).add(kind)

    last = Last()
    for pid, e in defs:
        d = resolved(e)
        dn = text(d, "defName")
        on = "yes" if pid in active_set or pid.startswith("ludeon.") else "no"
        tag = e.tag.split(".")[-1]
        label = text(d, "label")
        if tag == "ThingDef":
            tech = text(d, "techLevel")
            value = text(d, "statBases/MarketValue")
            cats = ",".join(lis(d, "thingCategories"))
            trade = ",".join(lis(d, "tradeTags"))
            if d.find("apparel") is not None:
                row = [dn, pid, on, label, tech, ",".join(lis(d, "apparel/tags")), ",".join(lis(d, "apparel/layers")),
                       ",".join(lis(d, "apparel/bodyPartGroups")), ",".join(lis(d, "stuffCategories")), value, trade,
                       text(d, "generateCommonality")]
                last[("apparel", dn)] = row
            elif d.find("weaponTags") is not None or "Weapon" in cats:
                kind = "ranged" if d.find("verbs") is not None and any(
                    text(v, "verbClass").endswith("Shoot") or "Shoot" in text(v, "verbClass") or "Launch" in text(v, "verbClass")
                    for v in d.find("verbs").findall("li")) else "melee"
                row = [dn, pid, on, label, tech, ",".join(lis(d, "weaponTags")), kind, ",".join(lis(d, "stuffCategories")),
                       value, trade, text(d, "generateCommonality"), text(d, "tradeability"), ",".join(comp_names(d)), made_tech(dn),
                       ",".join(sorted({c for t in (d.find("tools").findall("li") if d.find("tools") is not None else [])
                                        for c in lis(t, "capacities")}))]
                last[("weapons", dn)] = row
            elif d.find("race") is not None:
                race = d.find("race")
                intel = text(race, "intelligence")
                humanlike = intel == "Humanlike" or "Alien" in (e.attrib.get("Class", "") or "")
                row = [dn, pid, on, label, "humanlike" if humanlike else ("mech" if text(race, "intelligence") == "" and
                       "Mech" in text(race, "fleshType") else "animal"), text(race, "baseBodySize"), text(race, "foodType"),
                       text(race, "predator"), text(race, "herdAnimal"), text(race, "maxPreyBodySize")]
                last[("races", dn)] = row
            elif text(d, "category") == "Item" or cats:
                ing = d.find("ingestible")
                drug = drug_comp(d)
                row = [dn, pid, on, label, tech, cats, trade, value,
                       text(d, "category"), text(d, "stackLimit"), text(d, "tradeability"),
                       text(ing, "preferability") if ing is not None else "", text(ing, "foodType") if ing is not None else "",
                       text(ing, "drugCategory") if ing is not None else "", text(ing, "sourceDef") if ing is not None else "",
                       text(d, "statBases/Nutrition"), text(drug, "chemical") if drug is not None else "",
                       text(drug, "teetotalerCanConsume") if drug is not None else "", rot_days(d), ",".join(comp_names(d)),
                       ",".join(lis(d, "stuffProps/categories")), text(d, "stuffProps/statFactors/Beauty"),
                       text(d, "statBases/MedicalPotency"), ",".join(lis(d, "stuffCategories")), text(d, "size"),
                       text(d, "designationCategory"), text(d, "minifiedDef"), made_tech(dn), text(d, "statBases/WorkToMake"),
                       text(d, "statBases/TerrorSource")]
                last[("items", dn)] = row
            if text(d, "category") == "Building":
                work = set(bench_work.get(dn, set())) | {recipe_kind[r] for r in lis(d, "recipes") if r in recipe_kind}
                roles = building_roles(d, work)
                if roles:
                    cost = ";".join(f"{c.tag}:{(c.text or '').strip()}" for c in (list(d.find("costList")) if d.find("costList") is not None else []) if isinstance(c.tag, str))
                    comps = comp_names(d)
                    fuel = ""
                    for li in (d.find("comps").findall("li") if d.find("comps") is not None else []):
                        if li.attrib.get("Class", "").split(".")[-1] == "CompProperties_Refuelable":
                            fuel = ",".join(lis(li, "fuelFilter/thingDefs")) or ",".join(lis(li, "fuelFilter/categories"))
                    glow = ""
                    heat = ""
                    for li in (d.find("comps").findall("li") if d.find("comps") is not None else []):
                        cls = li.attrib.get("Class", "").split(".")[-1]
                        if "Glower" in cls and not glow:
                            glow = text(li, "glowRadius")
                        if "HeatPusher" in cls and not heat:
                            heat = text(li, "heatPerSecond")
                    research = research_of(d)
                    row = [dn, pid, on, label, tech, ",".join(roles), text(d, "size").replace(" ", "") or "(1,1)",
                           ",".join(lis(d, "stuffCategories")), text(d, "costStuffCount"), cost, ",".join(research),
                           research_age(research), "yes" if text(d, "minifiedDef") else "", text(d, "designationCategory"),
                           text(d, "thingClass"), "yes" if any(c in ("CompPowerTrader", "CompProperties_Power") for c in comps) else "",
                           fuel, glow, heat, text(d, "holdsRoof"), text(d, "passability"), ",".join(sorted(work)),
                           text(d, "statBases/WorkToBuild")]
                    last[("buildings", dn)] = row
        elif tag == "XenotypeDef":
            last[("xenotypes", dn)] = [dn, pid, on, label, text(d, "inheritable"), str(len(lis(d, "genes"))),
                                       re.sub(r"\s+", " ", text(d, "description"))[:160]]
        elif tag == "GeneDef":
            last[("genes", dn)] = [dn, pid, on, label, text(d, "displayCategory"), text(d, "biostatMet"),
                                   text(d, "biostatCpx")]
        elif tag == "TraitDef":
            deg = d.find("degreeDatas")
            labels = [text(li, "label") for li in deg.findall("li")] if deg is not None else []
            last[("traits", dn)] = [dn, pid, on, " / ".join(x for x in labels if x)]
        elif "Ability" in tag:
            last[("abilities", dn)] = [dn, pid, on, tag, label, text(d, "category") or text(d, "abilityClass")]
        elif tag == "PawnKindDef":
            last[("pawnkinds", dn)] = [dn, pid, on, label, text(d, "race"), text(d, "defaultFactionDef") or text(d, "defaultFactionType"),
                                       text(d, "combatPower"), ",".join(lis(d, "apparelTags")), ",".join(lis(d, "weaponTags"))]
        elif tag == "FactionDef":
            last[("factions", dn)] = [dn, pid, on, label, text(d, "techLevel"), text(d, "hidden"), text(d, "permanentEnemy"),
                                      text(d, "basicMemberKind")]
        elif tag == "MemeDef":
            last[("memes", dn)] = [dn, pid, on, label, text(d, "category"), ",".join(lis(d, "exclusionTags"))]
    for (k, _), row in last.items():
        tables[k].append(row)
    every = {}
    for pid, e in defs:
        dn = text(e, "defName")
        if dn:
            # As in the tables (Last): one of a mod not in the player's list never replaces one that is (2 December 2026:
            # the unused Giddy-Up 2 Forked, loaded after, stood for the enabled Giddy-Up 2 - Continued's own JobDefs).
            key, row = (e.tag.split(".")[-1], dn), (pid, "yes" if pid in active_set or pid.startswith("ludeon.") else "no")
            if key not in every or every[key][1] != "yes" or row[1] == "yes":
                every[key] = row
    with gzip.open(os.path.join(out, "defs.tsv.gz"), "wt", encoding="utf-8", newline="") as f:
        w = csv.writer(f, delimiter="\t", lineterminator="\n")
        w.writerow(["type", "defName", "mod", "active"])
        for (t, dn), (pid, on) in sorted(every.items()):
            w.writerow([t, dn, pid, on])
    print(f"every def: {len(every)} ({sum(1 for v in every.values() if v[1] == 'yes')} active); "
          f"{len(pool.dropped)} left out by MayRequire for the player's mod list")
    heads = {
        "apparel": ["defName", "mod", "active", "label", "techLevel", "tags", "layers", "bodyPartGroups", "stuff", "marketValue", "tradeTags",
                    "commonality"],
        "weapons": ["defName", "mod", "active", "label", "techLevel", "weaponTags", "kind", "stuff", "marketValue", "tradeTags",
                    "commonality", "tradeability", "comps", "madeTech", "capacities"],
        "items": ["defName", "mod", "active", "label", "techLevel", "thingCategories", "tradeTags", "marketValue",
                  "category", "stackLimit", "tradeability", "preferability", "foodType", "drugCategory", "sourceDef",
                  "nutrition", "chemical", "teetotaler", "rotDays", "comps", "stuffProps", "beauty", "potency", "madeOf",
                  "size", "designation", "minified", "madeTech", "work", "terror"],
        "races": ["defName", "mod", "active", "label", "kind", "bodySize", "foodType", "predator", "herdAnimal", "maxPreyBodySize"],
        "xenotypes": ["defName", "mod", "active", "label", "inheritable", "genes", "description"],
        "genes": ["defName", "mod", "active", "label", "displayCategory", "biostatMet", "biostatCpx"],
        "traits": ["defName", "mod", "active", "degrees"],
        "abilities": ["defName", "mod", "active", "defType", "label", "category"],
        "pawnkinds": ["defName", "mod", "active", "label", "race", "faction", "combatPower", "apparelTags", "weaponTags"],
        "factions": ["defName", "mod", "active", "label", "techLevel", "hidden", "permanentEnemy", "basicMemberKind"],
        "memes": ["defName", "mod", "active", "label", "category", "exclusionTags"],
        "buildings": ["defName", "mod", "active", "label", "techLevel", "role", "size", "stuff", "stuffCount", "cost",
                      "research", "researchTech", "minifiable", "designation", "thingClass", "power", "fuel", "glow",
                      "heat", "holdsRoof", "passability", "work", "workToBuild"],
    }
    for k, rows in tables.items():
        rows.sort(key=lambda r: (r[1], r[0]))
        with open(os.path.join(out, k + ".tsv"), "w", encoding="utf-8", newline="") as f:
            w = csv.writer(f, delimiter="\t", lineterminator="\n")
            w.writerow(heads[k])
            w.writerows(rows)
    with open(os.path.join(out, "mods.tsv"), "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, delimiter="\t", lineterminator="\n")
        w.writerow(["packageId", "name", "folder", "active", "loadOrder", "inSave", "versions", "catalogued"])
        order = {p: i for i, p in enumerate(active)}
        for folder, (pid, name) in sorted(folders.items(), key=lambda kv: (order.get(kv[1][0], 9999), kv[1][1].lower())):
            on = pid in active_set and folder not in dup
            w.writerow([pid, name, folder, "yes" if on else "no", order.get(pid, "") if on else "",
                        "" if in_save is None else ("yes" if pid in in_save and folder not in dup else "no"),
                        ",".join(versions.get(folder, [])),
                        ("no (the same package id as " + folders[dup[folder]][1] + ", " + dup[folder] + ", which the game loads)")
                        if folder in dup else "no (not for 1.6 or 1.7)" if folder in old_only else "yes"])
    print(f"mods: {len(folders)} subscribed, {sum(1 for f in folders if folders[f][0] in active_set and f not in dup)} active, "
          f"{len(old_only - set(dup))} left out as not for 1.6 or 1.7, {len(dup)} as a second copy of a package id")
    for f, keep in sorted(dup.items()):
        print(f"  left out: {folders[f][1]} ({f}), the game loads {folders[keep][1]} ({keep})")
    for k, rows in tables.items():
        print(f"{k}: {len(rows)} ({sum(1 for r in rows if r[2] == 'yes')} active)")


if __name__ == "__main__":
    if len(sys.argv) not in (3, 4):
        print(__doc__)
        sys.exit(2)
    main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) == 4 else None)
