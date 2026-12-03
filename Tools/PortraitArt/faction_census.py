"""
The faction catalogue (docs/portrait-art/catalogue/factions.csv): every humanlike faction the player's enabled mods add
(docs/player-mods/factions.tsv, the active rows), Rimfolk's own peoples among them, one row each: what its people wear
and carry, its colours, how hostile and how common it is, and a prompt's wording for how its people look.

The player, 3 December 2026: "what I think would also be cool would perhaps some image generation rounds that have
images that are a bit more faction specific, better representing of different factions that appear in the game. Here we
can also draw on Rimfolk's custom faction library as well and include that." They chose "Only the list for now (A)"
(docs/HANDOFF.md, "pictures by faction, and raiders"): this list, no faction word in the records or lists yet.

Left out (LEFT_OUT): the player's own factions, and the factions that aren't people (insects, mechanoids, Anomaly's
entities, monsters and summoned beings, the Pokemon).

Where each column comes from:
- docs/player-mods: which factions are enabled, their label, mod and tech level (factions.tsv); their kinds' race,
  faction and apparel and weapon tags (pawnkinds.tsv); which races are humanlike (races.tsv); the apparel and weapons
  those tags give, with how often the game picks each (apparel.tsv, weapons.tsv); xenotype labels (xenotypes.tsv).
- Rimfolk's own Defs: its peoples' pawn groups, kits, colours and ages (Defs/PeopleDefs, Defs/Misc/Rimfolk_HandOver.xml),
  and the ages a foreign people Rimfolk knows can reach (Rimfolk_ForeignPeoples.xml).
- --collection: the player's collected mod defs (the folder Tools/Collect-ModDefs.ps1 sends, as Tools/mod_pool.py
  reads it). The tables have no pawn groups, so this is where the other mods' factions' kinds, colours, enmity, numbers
  at world creation and whether they are the player's or humanlike come from, with their kinds' required apparel and
  xenotypes. Run it with the collection whenever docs/player-mods is built again from a new one; without it, those
  columns of the other mods' factions are kept as they are (and the game's parents of Rimfolk's four hand-over peoples
  with them), as are the wear and carry of Rimfolk's peoples that take some of their kinds from the game or a mod.

Columns written on every run: faction, label, mod, age, ages (and, with the data above, hostile, kinds, wear, carry,
colours, howCommon). Columns kept once written (the census fills them only when empty, so they can be edited by hand):
family, prompt, notes.

    python3 -I Tools/PortraitArt/faction_census.py [--collection <the collected mod defs>]

The collection is other modders' data: run with -I, it is only read as XML.
"""
import argparse
import collections
import colorsys
import csv
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(ROOT, 'Tools'))
import catalogue_words as W  # noqa: E402
import mod_pool as MP  # noqa: E402

POOL = os.path.join(ROOT, 'docs', 'player-mods')
DEFS = os.path.join(ROOT, 'Defs')
CATALOGUE = os.path.join(ROOT, 'docs', 'portrait-art', 'catalogue', 'factions.csv')
RIMFOLK = 'silvanalig.colonycouncil'

COLUMNS = ['faction', 'family', 'label', 'mod', 'age', 'ages', 'hostile', 'kinds', 'wear', 'carry', 'colours', 'prompt',
           'howCommon', 'notes']
HAND = ['family', 'prompt', 'notes']
# Worked out from the faction's own defs (Rimfolk's always, another mod's with --collection), else kept.
FROM_DEFS = ['hostile', 'kinds', 'wear', 'carry', 'colours', 'howCommon']
HOSTILE = ['permanent enemy', 'usually hostile', 'friendly at start']
AGES = ['tribal', 'medieval', 'industrial', 'spacer']

# The enabled factions that aren't on the list, and why (checked against the collection when it is given).
LEFT_OUT = {
    # The player's own (isPlayer): the colony's faction in each start.
    'PlayerColony': 'player', 'PlayerTribe': 'player', 'ResearchExpedition': 'player', 'GravshipCrew': 'player',
    'Council_PlayerHolding': 'player', 'DevDesigner_DarkElvesFaction_Player': 'player',
    'DevDesigner_HighElvesFaction_Player': 'player', 'DevDesigner_WoodElvesFaction_Player': 'player',
    'Maal_Car_Market_Nomad': 'player', 'Maal_Car_Nomad': 'player', 'Maal_Nomad': 'player', 'Maal_Nomad_Market': 'player',
    'VFES_PlayerSettlement': 'player', 'VFEC_NewEmpire': 'player', 'VFED_NewSafehaven': 'player',
    'VFEE_NewFamily': 'player', 'VFEI2_PlayerOutpost': 'player', 'VFEM2_PlayerKingdom': 'player',
    'VFEP_PlayerPirate': 'player', 'VFET_WildMen': 'player', 'pphhyy_Demigryph_DemigryphKnights': 'player',
    'PlayerSpacerColony': 'player', 'VQE_NewVaultPlayerFaction': 'player', 'VREA_AndroidAwakenedUtopia': 'player',
    'VRE_InsectorPlayerTribe': 'player',
    # Not people (humanlikeFaction false).
    'Insect': 'insects', 'AA_BlackHive': 'insects', 'Mechanoid': 'mechanoids', 'Entities': 'entities',
    'GR_RoamingMonstrosities': 'monsters', 'TM_ElementalFaction': 'monsters', 'TM_SkeletalFaction': 'monsters',
    'TM_SummonedFaction': 'monsters', 'PW_HostilePokemon': 'monsters',
}
REASONS = {
    'player': "the player's own faction",
    'insects': 'insects, not people',
    'mechanoids': 'mechanoids, not people',
    'entities': "Anomaly's entities, not people",
    'monsters': 'monsters, summoned beings or Pokemon, not people',
}

# Factions that dress alike: the same kinds, or kinds cut from the same cloth. A word written in the file wins.
FAMILY = {
    'TribeCivil': 'tribe', 'TribeRough': 'tribe', 'TribeSavage': 'tribe', 'NudistTribe': 'tribe',
    'TribeCannibal': 'tribe', 'TribeRoughNeanderthal': 'tribe', 'TribeSavageImpid': 'tribe', 'Rimfolk_People_Tribal': 'tribe',
    'OutlanderCivil': 'outlander', 'OutlanderRough': 'outlander', 'OutlanderRoughPig': 'outlander',
    'OutlanderRoughStoneborn': 'outlander', 'VRESaurids_OutlanderRoughSaurid': 'outlander',
    'AG_OutlanderCivilUnion': 'outlander', 'Rimfolk_People_Industrial': 'outlander',
    'Pirate': 'pirate', 'PirateWaster': 'pirate', 'PirateYttakin': 'pirate', 'CannibalPirate': 'pirate',
    'AG_XenohumanPirates': 'pirate',
    'Ancients': 'ancients', 'AncientsHostile': 'ancients',
    'Beggars': 'wanderers', 'Pilgrims': 'wanderers', 'OutlanderRefugee': 'wanderers',
    'DevDesigner_DarkElvesFaction': 'darkelves', 'DevDesigner_RoughDarkElvesFaction': 'darkelves',
    'DevDesigner_HighElvesFaction': 'highelves', 'DevDesigner_RoughHighElvesFaction': 'highelves',
    'DevDesigner_WoodElvesFaction': 'woodelves', 'DevDesigner_SavageWoodElvesFaction': 'woodelves',
    'VFEM2_KingdomCivil': 'kingdom', 'VFEM2_KingdomRough': 'kingdom', 'VFEM2_KingdomSavage': 'kingdom',
    'VFEM2_MerchantGuild': 'kingdom',
    'VFEM2_CivilClan': 'clan', 'VFEM2_ClanRough': 'clan', 'VFEM2_ClanSavage': 'clan',
    'VFEC_CentralRepublic': 'republic', 'VFEC_EasternRepublic': 'republic', 'VFEC_WesternRepublic': 'republic',
    'SettlerCivil': 'settlers', 'SettlerRough': 'settlers', 'SettlerSavage': 'settlers',
    'SpacerCivil': 'rimsenalspacer', 'SpacerRough': 'rimsenalspacer', 'Rimfolk_People_Spacer': 'outlander',
    'Salvagers': 'traders guild', 'TradersGuild': 'traders guild',
}

LAYER_RANK = {'OnSkin': 1, 'Middle': 2, 'Shell': 3, 'VFEC_OuterShell': 4, 'TM_Cloak': 4, 'Overhead': 5, 'EyeCover': 6}
NOT_WORN = {'Belt', 'TM_Artifact', 'AM_Hip'}   # packs, belts and charms: not what a picture shows of the dress
HEAD = {'FullHead', 'UpperHead', 'Eyes', 'Teeth', 'Mouth', 'Ears', 'Jaw'}

# Plain colour words for the faction's colours, by hue, then how light and how strong (colour_word).
HUES = [(15, 'red'), (42, 'orange'), (68, 'yellow'), (160, 'green'), (195, 'teal'), (245, 'blue'), (290, 'purple'),
        (335, 'magenta'), (360, 'red')]

# What a piece is, by the last word of its label (every rifle a rifle), where the word alone doesn't say it.
WEAPON_NOUNS = {
    'autopistol': 'pistol', 'handgun': 'pistol', 'SMG': 'submachine gun', 'LMG': 'machine gun', 'HMG': 'machine gun',
    'minigun': 'machine gun', 'dagger': 'knife', 'shiv': 'knife', 'gladius': 'sword', 'spatha': 'sword',
    'longsword': 'sword', 'greatsword': 'sword', 'shortsword': 'sword', 'longbow': 'bow', 'shortbow': 'bow',
    'cocktails': 'grenades', 'dynamite': 'grenades', 'warhammer': 'hammer', 'arbalest': 'crossbow',
}
APPAREL_NOUNS = {'armour': 'armor', 'Armor': 'armor', 'T-shirt': 'shirt', 't-shirt': 'shirt'}


# ---------------- Reading ----------------

def read_csv(path, delimiter=','):
    if not os.path.exists(path):
        return []
    with open(path, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter=delimiter))


def active(name, pool=POOL):
    return {r['defName']: r for r in read_csv(os.path.join(pool, name), '\t') if r.get('active') == 'yes'}


def split(text, sep=';'):
    return [x.strip() for x in (text or '').split(sep) if x.strip()]


def loaded_packages(pool=POOL):
    """The packages the player's game loads (the active mods and the game with its DLCs), as MayRequire reads them."""
    return {MP.package(r['packageId']) for r in read_csv(os.path.join(pool, 'mods.tsv'), '\t')
            if r.get('active') == 'yes'} | MP.ALWAYS_LOADED


def text(e, path, default=''):
    return MP.text(e, path, default) if e is not None else default


def lis(e, path):
    return MP.lis(e, path) if e is not None else []


def number(s, default=0.0):
    try:
        return float(s)
    except (TypeError, ValueError):
        return default


class Defs:
    """Defs of one kind of source: {(tag, defName): element} resolved, with a parent lookup."""

    def __init__(self):
        self.defs = {}      # (tag, defName) -> (pid, element), the def as written
        self.named = {}     # (tag, Name) -> element
        self.fallback = None   # another Defs (or a mod_pool.Pool) for parents not found here
        self.loaded = set()
        self._cache = {}

    def parent(self, tag, name):
        if (tag, name) in self.named:
            return self.named[(tag, name)], self
        fb = self.fallback
        if fb is None:
            return None, None
        if isinstance(fb, Defs):
            return fb.parent(tag, name)
        for key in ((tag, name), ('*', name)):
            cands = fb.named.get(key)
            if cands:
                on = [x for q, x in cands if fb.on(q)]
                return (on or [x for _, x in cands])[-1], fb
        return None, None

    def resolved(self, e, depth=0):
        key = id(e)
        if key in self._cache:
            return self._cache[key]
        p = e.attrib.get('ParentName')
        r = e
        self_inherits = False
        if p and depth < 30:
            parent, src = self.parent(e.tag, p)
            if parent is not None:
                base = src.resolved(parent, depth + 1) if isinstance(src, Defs) else src.resolved(parent)
                r = MP.merge(base, e)
            else:
                self_inherits = True
        MP.prune(r, self.loaded)
        self._cache[key] = r
        r.attrib['_unresolved'] = 'true' if self_inherits else ''
        return r

    def get(self, tag, name):
        v = self.defs.get((tag, name))
        return (v[0], self.resolved(v[1])) if v else (None, None)

    def all(self, tag):
        for (t, name), (pid, e) in self.defs.items():
            if t == tag:
                yield name, pid, self.resolved(e)


def rimfolk_defs(defs_dir=DEFS, loaded=None):
    """Rimfolk's own FactionDefs, PawnKindDefs and foreign people profiles, as its Defs folder writes them."""
    d = Defs()
    d.loaded = loaded or set()
    for base, _, files in os.walk(defs_dir):
        for fn in sorted(files):
            if not fn.endswith('.xml'):
                continue
            r = MP.parse(os.path.join(base, fn))
            if r is None:
                continue
            for e in list(r):
                if not isinstance(e.tag, str):
                    continue
                tag = e.tag.split('.')[-1]
                if tag not in ('FactionDef', 'PawnKindDef', 'ForeignPeopleDef'):
                    continue
                n = e.attrib.get('Name')
                if n:
                    d.named[(e.tag, n)] = e
                if e.attrib.get('Abstract', '').lower() == 'true':
                    continue
                dn = text(e, 'defName')
                if dn and MP.requirement_met(e, d.loaded):
                    d.defs[(tag, dn)] = (RIMFOLK, e)
    return d


def collection_defs(root):
    """The other mods' FactionDefs and PawnKindDefs of the player's game, read from their collected defs."""
    pool = MP.Pool(root)
    d = Defs()
    d.loaded = pool.loaded
    d.fallback = pool
    last = {}
    for pid, e in pool.defs:
        tag = e.tag.split('.')[-1]
        if tag not in ('FactionDef', 'PawnKindDef') or not pool.on(pid):
            continue
        last[(tag, text(e, 'defName'))] = (pid, e)
    for key, (pid, e) in last.items():
        d.defs[key] = (pid, pool.resolved(e))
        d._cache[id(d.defs[key][1])] = d.defs[key][1]
    return d, pool


# ---------------- What a def says ----------------

def colour_of(s):
    """(r, g, b) 0 to 255 from the game's colour text "(r, g, b[, a])", in 0 to 1 or 0 to 255."""
    nums = [number(x) for x in re.findall(r'-?\d+(?:\.\d+)?', s or '')][:3]
    if len(nums) < 3:
        return None
    if max(nums) <= 1.0:
        nums = [x * 255 for x in nums]
    return tuple(int(round(max(0, min(255, x)))) for x in nums)


def colour_word(rgb):
    """A plain word for a colour: black, white and the greys; else its hue, with golds, browns, tans, olives, beiges and
    pinks where the hue is dark or washed out, and "dark" or "light" where it is."""
    h, sat, v = colorsys.rgb_to_hsv(*(x / 255.0 for x in rgb))
    h *= 360
    if v < 0.16:
        return 'black'
    if sat < 0.17 or (sat < 0.25 and v < 0.45):
        return 'white' if v > 0.9 else 'light grey' if v > 0.68 else 'grey' if v > 0.38 else 'dark grey'
    hue = next(name for top, name in HUES if h < top)
    if hue == 'teal' and v > 0.75:
        hue = 'cyan'
    if 38 <= h < 55 and sat > 0.5 and 0.45 <= v < 0.86:
        return 'gold'
    if 8 <= h < 42 and v < 0.7:
        return 'dark brown' if v < 0.4 else 'brown'
    if 42 <= h < 80 and v < 0.6:
        return 'olive'
    if hue == 'orange' and sat < 0.6:
        return 'tan'
    if hue == 'yellow' and sat < 0.45:
        return 'beige'
    if hue in ('red', 'magenta') and sat < 0.5 and v > 0.7:
        return 'pink'
    if v < 0.52:
        return 'dark ' + hue
    if sat < 0.55 and v > 0.75:
        return 'light ' + hue
    return hue


def colours_text(rgbs):
    out = []
    for c in rgbs:
        v = '#%02x%02x%02x=%s' % (c[0], c[1], c[2], colour_word(c))
        if v not in out:
            out.append(v)
    return ';'.join(out)


def group_weights(d):
    """Each humanlike-or-not kind of the faction's pawn groups and its share: every section of every group counts the
    same (a town, a caravan's trader and its guards), a fighting group's twice (raids are how most of a faction's people
    are seen), the kinds within one by their weights. Carriers are pack animals and left out. Also the group kinds
    (Combat, Settlement ...)."""
    w = collections.Counter()
    groups = set()
    pg = d.find('pawnGroupMakers')
    for g in (pg.findall('li') if pg is not None else []):
        kind = text(g, 'kindDef')
        groups.add(kind)
        weight = 2.0 if kind == 'Combat' else 1.0
        for sect in ('options', 'traders', 'guards'):
            s = g.find(sect)
            if s is None:
                continue
            part = collections.Counter()
            for li in s:
                if not isinstance(li.tag, str):
                    continue
                if li.tag == 'li':
                    k, v = text(li, 'kind'), number(text(li, 'selectionWeight'), 1.0)
                else:
                    k, v = li.tag, number((li.text or '').strip(), 1.0)
                if k and v > 0:
                    part[k] += v
            total = sum(part.values())
            for k, v in part.items():
                w[k] += weight * v / total
    return w, groups


def xeno_chances(e, path='xenotypeSet/xenotypeChances'):
    x = e.find(path) if e is not None else None
    out = {}
    for c in (list(x) if x is not None else []):
        if isinstance(c.tag, str):
            out[c.tag] = number((c.text or '').strip())
    return out


def fight_town_kinds(d):
    """The kinds of a faction's fighting and town groups' options (what HandOverPeoples.PeopleLikeOurs looks at)."""
    out = set()
    pg = d.find('pawnGroupMakers')
    for g in (pg.findall('li') if pg is not None else []):
        if text(g, 'kindDef') not in ('Combat', 'Settlement'):
            continue
        s = g.find('options')
        for li in (list(s) if s is not None else []):
            if not isinstance(li.tag, str):
                continue
            k = text(li, 'kind') if li.tag == 'li' else li.tag
            if k:
                out.add(k)
    return out


def baseliners(xenos):
    """The baseliner's share of a xenotype set (the game's XenotypeSet.BaselinerChance): 1 with none."""
    if not xenos:
        return 1.0
    if 'Baseliner' in xenos:
        return min(1.0, xenos['Baseliner'])
    return max(0.0, 1.0 - sum(xenos.values()))


def faction_info(pid, d):
    w, groups = group_weights(d)
    ext = None
    for li in (d.find('modExtensions').findall('li') if d.find('modExtensions') is not None else []):
        if li.attrib.get('Class', '').endswith('PeopleExtension'):
            ext = li
    return {
        'pid': pid, 'isPlayer': text(d, 'isPlayer') == 'true', 'humanlike': text(d, 'humanlikeFaction') != 'false',
        'hidden': text(d, 'hidden') == 'true', 'natural': text(d, 'naturalEnemy') == 'true',
        'permanent': text(d, 'permanentEnemy') == 'true', 'tech': text(d, 'techLevel'),
        'required': int(number(text(d, 'requiredCountAtGameStart'), 0)),
        'starting': int(number(text(d, 'startingCountAtWorldCreation'), 1)),
        'maxConfig': int(number(text(d, 'maxConfigurableAtWorldCreation'), -1)),
        'display': text(d, 'displayInFactionSelection') != 'false',
        'colours': [c for c in (colour_of(li.text) for li in d.findall('colorSpectrum/li')) if c],
        'weights': w, 'groups': groups, 'hasGroups': d.find('pawnGroupMakers') is not None,
        'basic': text(d, 'basicMemberKind'), 'leaders': lis(d, 'fixedLeaderKinds'),
        'xenos': xeno_chances(d), 'royal': bool(lis(d, 'royalTitleTags')), 'singular': text(d, 'pawnSingular'),
        'ext': ext, 'unresolved': d.attrib.get('_unresolved') == 'true', 'fightTown': fight_town_kinds(d),
    }


def kind_info(d):
    arms = []
    for li in (d.find('modExtensions').findall('li') if d.find('modExtensions') is not None else []):
        if li.attrib.get('Class', '').endswith('PeopleKindExtension'):
            for a in (li.find('ageArms').findall('li') if li.find('ageArms') is not None else []):
                lo, _, hi = text(a, 'ages').partition('~')
                arms.append((int(number(lo, -1)), int(number(hi or lo, -1)), lis(a, 'weaponTags'), lis(a, 'apparel')))
    own = text(d, 'useFactionXenotypes') == 'false'
    return {
        'race': text(d, 'race'), 'required': lis(d, 'apparelRequired'), 'apparelTags': lis(d, 'apparelTags'),
        'weaponTags': lis(d, 'weaponTags'), 'xenos': xeno_chances(d) if own else None, 'ageArms': arms,
        'ownXenos': xeno_chances(d), 'usesPeoples': not own,
    }


# ---------------- The gear ----------------

class Gear:
    """The apparel and weapons of the player's enabled mods, by tag (docs/player-mods)."""

    def __init__(self, pool=POOL):
        self.apparel = active('apparel.tsv', pool)
        self.weapons = active('weapons.tsv', pool)
        self.app_by_tag = collections.defaultdict(list)
        for n, r in self.apparel.items():
            for t in split(r['tags'], ','):
                self.app_by_tag[t].append(n)
        self.wpn_by_tag = collections.defaultdict(list)
        for n, r in self.weapons.items():
            for t in split(r['weaponTags'], ','):
                self.wpn_by_tag[t].append(n)

    @staticmethod
    def commonality(r):
        c = r.get('commonality', '')
        return 1.0 if c == '' else number(c, 1.0)

    def slot(self, n):
        """Where a piece is worn: its outermost layer and the part of the body (head, torso, legs, hands, feet)."""
        r = self.apparel[n]
        layers = split(r['layers'], ',')
        if not layers or all(x in NOT_WORN for x in layers):
            return None
        layer = max(layers, key=lambda x: LAYER_RANK.get(x, 0))
        groups = set(split(r['bodyPartGroups'], ','))
        if groups & HEAD:
            region = 'head'
        elif groups & {'Torso', 'Shoulders', 'Arms', 'Neck'}:
            region = 'torso'
        elif 'Legs' in groups:
            region = 'legs'
        elif 'Hands' in groups:
            region = 'hands'
        elif 'Feet' in groups:
            region = 'feet'
        else:
            region = 'other'
        return layer, region

    def for_children(self, n):
        return self.apparel[n]['label'].lower().startswith('kid ') or 'Kid' in n

    def wear(self, kind):
        """Each piece the kind wears and how likely: its required pieces always; in each other place on the body, the
        pieces its tags allow, by how often the game picks each."""
        out = collections.Counter()
        taken = set()
        for n in kind['required']:
            if n in self.apparel:
                s = self.slot(n)
                if s:
                    out[n] += 1.0
                    taken.add(s)
        by_slot = collections.defaultdict(list)
        seen = set()
        for t in kind['apparelTags']:
            for n in self.app_by_tag.get(t, []):
                if n in seen:
                    continue
                seen.add(n)
                s = self.slot(n)
                c = self.commonality(self.apparel[n])
                if s and s not in taken and c > 0:
                    by_slot[s].append((n, c))
        for s, pieces in by_slot.items():
            total = sum(c for _, c in pieces)
            for n, c in pieces:
                out[n] += c / total
        return out

    def carry(self, tags):
        out = collections.Counter()
        cands = {}
        for t in tags:
            for n in self.wpn_by_tag.get(t, []):
                c = self.commonality(self.weapons[n])
                if c > 0:
                    cands[n] = c
        total = sum(cands.values())
        for n, c in cands.items():
            out[n] += c / total
        return out


def clean_label(label):
    """A label as a prompt says it: no "unique" before it and no note in brackets after it."""
    lab = re.sub(r'\s*\([^)]*\)\s*$', '', label or '').strip()
    return re.sub(r'^unique\s+', '', lab, flags=re.I)


def noun_of(label, nouns):
    words = clean_label(label).split()
    last = words[-1] if words else ''
    return nouns.get(last, nouns.get(last.lower(), last.lower()))


def grouped(scores, labels, nouns):
    """The pieces taken together by what they are (every rifle a rifle): each group's share, and its name: the one
    piece that makes up half of it or more, else the plain word."""
    groups = collections.defaultdict(collections.Counter)
    for n, s in scores.items():
        groups[noun_of(labels[n], nouns)][clean_label(labels[n])] += s
    out = []
    for noun, labs in groups.items():
        total = sum(labs.values())
        lab, s = sorted(labs.items(), key=lambda kv: (-round(kv[1], 9), kv[0]))[0]
        out.append((noun, lab if s >= 0.5 * total else noun, total))
    return sorted(out, key=lambda x: (-round(x[2], 9), x[1]))


def gear_of(weights, kinds, gear):
    """How likely each piece of dress (where a waist-up picture shows it: torso and head) and each weapon is on one of
    a faction's people, by its kinds' shares; children's kinds and clothes left out."""
    wear = collections.Counter()
    carry = collections.Counter()
    total = sum(w for k, w in weights.items() if 'Child' not in k) or 1.0
    for k, w in weights.items():
        info = kinds.get(k)
        if not info or 'Child' in k:
            continue
        for n, s in gear.wear(info).items():
            if gear.slot(n)[1] in ('torso', 'head') and not gear.for_children(n):
                wear[n] += w / total * s
        for n, s in gear.carry(info['weaponTags']).items():
            carry[n] += w / total * s
    return wear, carry


def arms_words(carry, gear, limit=3):
    groups = grouped(carry, {n: gear.weapons[n]['label'] for n in carry}, WEAPON_NOUNS)
    top = groups[0][2] if groups else 0
    return [g[1] for g in groups if g[2] >= 0.2 * top][:limit]


def wear_and_carry(weights, kinds, gear):
    """What a faction's people commonly wear (up to five things, the outer torso first, then the head, at least one
    thing on the head where they wear any; each with its (layer, region)) and carry (up to three), taken together by
    what each is."""
    wear, carry = gear_of(weights, kinds, gear)
    labels = {n: gear.apparel[n]['label'] for n in wear}
    where = {}
    for n in sorted(wear, key=lambda n: (-wear[n], n)):
        where.setdefault(noun_of(labels[n], APPAREL_NOUNS), gear.slot(n))
    groups = grouped(wear, labels, APPAREL_NOUNS)
    top = groups[0][2] if groups else 0
    common = [(where[g[0]], g[1]) for g in groups if g[2] >= 0.15 * top]
    head = [p for p in common if p[0][1] == 'head'][:2]
    torso = [p for p in common if p[0][1] != 'head']
    head = head[:max(1, 5 - len(torso))]
    pieces = torso[:5 - len(head)] + head
    pieces.sort(key=lambda p: (0 if p[0][1] == 'torso' else 1, -LAYER_RANK.get(p[0][0], 0)))
    return [(lab, slot) for slot, lab in pieces], arms_words(carry, gear)


# ---------------- The rows ----------------

def reachable(own, lo, hi, limit, floor):
    """Every age a people can reach (PeopleAgesMath.Reachable)."""
    def lim(s):
        return min(3, max(0, s + 1)) if limit < 0 else min(3, max(limit, s))

    def flo(s):
        return min(3, max(0, min(floor, s))) if floor >= 0 else max(0, s - 1)
    starts = [own] + (list(range(lo, hi + 1)) if 0 <= lo <= hi else [])
    return sorted({a for s in starts for a in range(flo(s), lim(s) + 1)})


def age_index(tech):
    era = W.ERA_BY_TECH.get(tech, '')
    return AGES.index(era) if era in AGES else -1


def hostile_word(info):
    if info['permanent']:
        return HOSTILE[0]
    if info['natural']:
        return HOSTILE[1]
    return HOSTILE[2]


def how_common(info, template):
    if info['hidden']:
        return 'in every world, hidden: met only through events' if info['required'] > 0 else 'only through events'
    if info['required'] > 0:
        return 'in every world'
    if info['maxConfig'] == 0 or not info['display']:
        return 'never at world creation: made in play'
    if info['starting'] > 0:
        return 'in a new world by default' + ('; more can arise in play' if template else '')
    return 'only when chosen at world creation' + ('; can arise in play' if template else '')


def people_like_ours(info, kinds):
    """HandOverPeoples.PeopleLikeOurs: every kind of its fighting and town groups a human of the game's own race, and at
    least half of them baseliners (HandOverMath.LendBaseliners) by the kind's and, where it takes them, its people's
    xenotype chances."""
    for k in info.get('fightTown', ()):
        ki = kinds.get(k)
        if ki is None:
            continue
        if (ki.get('race') or 'Human') != 'Human':
            return False
        share = baseliners(ki.get('ownXenos'))
        if ki.get('usesPeoples', True):
            share = min(share, baseliners(info.get('xenos')))
        if share < 0.5:
            return False
    return True


def lend_donor(age, infos, kinds):
    """The mod people whose pawn groups Rimfolk's hand-over people of this age takes at startup (HandOverPeoples.Lend):
    peaceful, human, not the Empire's kind, not the game's own, with fighting and town groups of people like the
    colony's own (no elves, no mechanoids); Medieval Overhaul's first, then those not natural enemies, then by name."""
    tech = {'medieval': 'Medieval', 'spacer': 'Spacer'}.get(age)
    if not tech:
        return None
    cands = [n for n, i in infos.items() if i['pid'] != RIMFOLK and not i['pid'].startswith('ludeon.')
             and not i['isPlayer'] and not i['hidden'] and i['humanlike'] and not i['permanent'] and not i['royal']
             and i['tech'] == tech and {'Combat', 'Settlement'} <= i['groups'] and i['ext'] is None
             and people_like_ours(i, kinds)]
    mo = [n for n in cands if any(x in infos[n]['pid'] for x in ('medieval.overhaul', 'medievaloverhaul', 'dankpyon'))]
    cands.sort(key=lambda n: (0 if n in mo else 1, 1 if infos[n]['natural'] else 0, n))
    return cands[0] if cands else None


def article(label):
    low = label.lower()
    if re.search(r'(s|wear|armor|armour|mail|clothing|garb|attire|gear|plate)$', low):
        return label
    vowel = low[:1] in 'aeiou' and not low.startswith(('uni', 'use', 'eu', 'one'))
    return ('an ' if vowel else 'a ') + label


def join(words, last='and'):
    words = list(words)
    if len(words) <= 1:
        return ''.join(words)
    return ', '.join(words[:-1]) + ' ' + last + ' ' + words[-1]


def main_xenotype(weights, kinds, info):
    """The xenotype most of the faction's people have (half or more), or None."""
    share = collections.Counter()
    total = sum(weights.values()) or 1.0
    for k, w in weights.items():
        ch = (kinds.get(k) or {}).get('xenos')
        if ch is None:
            ch = info['xenos']
        s = sum(ch.values())
        for x, c in ch.items():
            share[x] += w / total * (c / s if s > 1 else c)
    if share:
        x, s = share.most_common(1)[0]
        if s >= 0.5:
            return x, s
    return None


# What one of its people is called (the faction's pawnSingular), as a prompt says it.
NOUN = {'tribal': 'tribesperson', 'medieval': 'medieval villager', 'industrial': 'outlander', 'spacer': 'spacer'}
SINGULAR = {
    'tribesman': 'tribesperson', 'imp': 'impid tribesperson', 'neanderthal': 'neanderthal tribesperson',
    'subject': 'kingdom subject', 'nordsman': 'Norse clansperson', 'employee': 'megacorp employee',
    'ancient': 'ancient soldier', 'feral': 'feral raider', 'wild man': 'wild person', 'imperial': 'Imperial',
    'plebeian': 'Roman-style citizen',
}


def default_prompt(age, hostile, singular, xeno_label, pieces, carry):
    """A first wording of how one of its people looks: who they are, the outer and inner dress of the body and what is on
    the head, and two weapons. Written once; the file's own wording wins after."""
    who = SINGULAR.get(singular.lower(), singular) if singular else NOUN.get(age, 'person')
    if not singular and hostile == HOSTILE[0]:
        who = {'tribal': 'tribal raider', 'medieval': 'medieval raider'}.get(age, 'raider')
    if xeno_label and xeno_label.lower() not in who.lower():
        # "elf" of the dark elves is a dark elf; else the xenotype before the word ("a pigskin outlander").
        who = xeno_label if who.lower() in xeno_label.lower().split() else xeno_label + ' ' + who
    out = article(who)
    torso = [(lab, LAYER_RANK.get(slot[0], 0)) for lab, slot in pieces if slot[1] == 'torso']
    head = [lab for lab, slot in pieces if slot[1] == 'head'][:1]
    dress = ''
    if torso:
        outer, rank = torso[0]
        dress = article(outer)
        alike = [lab for lab, r in torso[1:] if r == rank][:1]
        under = [lab for lab, r in sorted(torso[1:], key=lambda t: t[1]) if r < rank][:1]
        if alike:
            dress += ' or ' + article(alike[0])
        if under:
            dress += ' over ' + article(under[0])
    if head:
        dress = (dress + ' and ' if dress else '') + article(head[0])
    if dress:
        out += ' in ' + dress
    if carry:
        out += ', carrying ' + join((article(c) for c in carry[:2]), 'or')
    return out


def build(pool=POOL, defs_dir=DEFS, catalogue=CATALOGUE, collection=None, log=print):
    loaded = loaded_packages(pool)
    tables = active('factions.tsv', pool)
    pawnkinds = active('pawnkinds.tsv', pool)
    races = active('races.tsv', pool)
    xenos = active('xenotypes.tsv', pool)
    gear = Gear(pool)
    had = {r['faction']: r for r in read_csv(catalogue)}

    rim = rimfolk_defs(defs_dir, loaded)
    infos, kinds = {}, {}
    pool_obj = None
    if collection:
        col, pool_obj = collection_defs(collection)
        rim.fallback = pool_obj
        for name, pid, d in col.all('FactionDef'):
            if pid != RIMFOLK:
                infos[name] = faction_info(pid, d)
        for name, pid, d in col.all('PawnKindDef'):
            if pid != RIMFOLK:
                kinds[name] = kind_info(d)
    for name, pid, d in rim.all('FactionDef'):
        infos[name] = faction_info(RIMFOLK, d)
    for name, pid, d in rim.all('PawnKindDef'):
        kinds[name] = kind_info(d)
    # Another mod's kinds: their tags from the tables (their required apparel and xenotypes from the collection).
    for k, r in pawnkinds.items():
        if r['mod'] == RIMFOLK and k in kinds:
            continue
        info = kinds.setdefault(k, {'race': r['race'], 'required': [], 'xenos': None, 'ageArms': []})
        info['apparelTags'] = split(r['apparelTags'], ',')
        info['weaponTags'] = split(r['weaponTags'], ',')
    rim_kinds = {k for k, _, _ in rim.all('PawnKindDef')}
    humanlike = {k for k in kinds if (k in pawnkinds or k in rim_kinds)
                 and races.get(kinds[k]['race'], {}).get('kind') == 'humanlike'}
    foreign = {}
    for name, pid, d in rim.all('ForeignPeopleDef'):
        for f in lis(d, 'factions'):
            foreign[f] = d

    # Which enabled factions are on the list; the collection checks the left-out list.
    if collection:
        for name in tables:
            i = infos.get(name)
            if i is None:
                continue
            out = i['isPlayer'] or not i['humanlike']
            if out and name not in LEFT_OUT:
                log('Not people or the player\'s, yet not in LEFT_OUT: %s (%s)' % (name, 'player' if i['isPlayer'] else 'not humanlike'))
            if not out and name in LEFT_OUT:
                log('In LEFT_OUT, yet a humanlike faction not the player\'s: %s' % name)
    names = [n for n in tables if n not in LEFT_OUT]

    by_faction = collections.defaultdict(list)
    for k, r in pawnkinds.items():
        if r['faction']:
            by_faction[r['faction']].append(k)

    donors = {}
    rows = []
    for name in names:
        t = tables[name]
        old = had.get(name, {})
        row = {c: old.get(c, '') for c in COLUMNS}
        row['faction'] = name
        row['label'] = t['label']
        row['mod'] = t['mod']
        row['age'] = W.ERA_BY_TECH.get(t['techLevel'], '')
        info = infos.get(name)
        lent = None
        if info and info['pid'] == RIMFOLK and not info['hasGroups'] and info['unresolved']:
            info = None   # one of the hand-over peoples, whose groups are the game's parents': kept without the collection
        if info and info['pid'] == RIMFOLK and info['ext'] is None and collection:
            lent = lend_donor(row['age'], {n: i for n, i in infos.items() if n in tables}, kinds)
            if lent:
                donors[name] = lent
                info = dict(info, weights=infos[lent]['weights'], groups=infos[lent]['groups'])
        # The ages its people can show, where they span several.
        own = age_index(t['techLevel'])
        span = []
        if info and info['ext'] is not None:
            lo, _, hi = text(info['ext'], 'ariseAges').partition('~')
            span = reachable(own, int(number(lo, -1)), int(number(hi or lo, -1)),
                             int(number(text(info['ext'], 'ageLimit'), -1)), int(number(text(info['ext'], 'ageFloor'), -1)))
        elif name in foreign:
            fd = foreign[name]
            span = reachable(own, -1, -1, int(number(text(fd, 'ageLimit'), -1)), int(number(text(fd, 'ageFloor'), -1)))
        row['ages'] = ';'.join(AGES[a] for a in span) if len(span) > 1 else ''
        if info is None:
            if not old:
                log('New and not placed (run with --collection): %s' % name)
            rows.append(row)
            continue
        weights = collections.Counter({k: w for k, w in info['weights'].items() if k in humanlike})
        extra = [k for k in [info['basic']] + info['leaders'] + sorted(by_faction.get(name, []))
                 if k and k in humanlike and k not in weights]
        if not weights:
            weights = collections.Counter({k: 1.0 for k in extra})
        order = sorted(weights, key=lambda k: (-weights[k], k)) + [k for k in dict.fromkeys(extra) if k not in weights]
        row['kinds'] = ';'.join(order)
        row['hostile'] = hostile_word(info)
        row['colours'] = colours_text(info['colours'])
        row['howCommon'] = how_common(info, info['ext'] is not None)
        pieces, carry = wear_and_carry(weights, kinds, gear)
        if collection or not old or all(k in rim_kinds for k in weights):
            row['wear'] = ';'.join(lab for lab, _ in pieces)
            row['carry'] = ';'.join(carry)
        # else: some of its kinds are the game's or another mod's, whose required apparel only the collection has.
        # Hand columns, filled where empty.
        if not row['family']:
            # A hand-over people dresses as the people it takes its groups from (HandOverPeoples.Lend).
            row['family'] = FAMILY.get(lent, '') if lent else FAMILY.get(name, '')
        x = main_xenotype(weights, kinds, info)
        xl = xenos[x[0]]['label'] if x and x[0] in xenos and x[0] not in ('Baseliner',) else ''
        if 'random' in xl.lower():
            xl = ''
        if not row['prompt']:
            row['prompt'] = default_prompt(row['age'], row['hostile'], info['singular'], xl, pieces, carry)
        if not row['notes']:
            row['notes'] = default_notes(name, info, weights, kinds, x, xenos, lent, tables, gear, own, span, races,
                                         pawnkinds, foreign)
        rows.append(row)

    rows.sort(key=lambda r: (0 if r['mod'].startswith('ludeon') else 2 if r['mod'] == RIMFOLK else 1, r['mod'],
                             r['faction']))
    gone = sorted(set(had) - set(names))
    with open(catalogue, 'w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=COLUMNS, lineterminator='\n')
        w.writeheader()
        for row in rows:
            w.writerow(row)
    return rows, gone, donors


def default_notes(name, info, weights, kinds, x, xenos, lent, tables, gear, own, span, races, pawnkinds, foreign):
    notes = []
    if x and x[0] in xenos:
        notes.append('Most have the xenotype %s (about %d%%).' % (xenos[x[0]]['label'], round(min(1.0, x[1]) * 100)))
    others = sorted(k for k in info['weights'] if k not in weights)
    if others:
        notes.append('Its groups also hold kinds that are not people (%s), left out of kinds.' % ', '.join(others[:4]))
    if lent:
        notes.append('Rimfolk lends it the pawn groups of %s (%s) at startup (HandOverPeoples.Lend), so its people are '
                     'theirs.' % (tables[lent]['label'], lent))
    if info['pid'] == RIMFOLK and info['ext'] is None:
        notes.append("One of Rimfolk's four hand-over peoples: the town a colony becomes when it is handed over.")
    if info['ext'] is not None and len(span) > 1:
        parts = []
        for a in span:
            if a == own:
                continue
            arms, kit = collections.Counter(), collections.Counter()
            for k, w in weights.items():
                for lo, hi, wt, ap in (kinds.get(k) or {}).get('ageArms', []):
                    if lo <= a <= hi:
                        for n, s in gear.carry(wt).items():
                            arms[n] += w * s
                        for p in ap:
                            if p in gear.apparel and (gear.slot(p) or ('', ''))[1] in ('torso', 'head'):
                                kit[clean_label(gear.apparel[p]['label'])] += w
            words = [lab for lab, _ in sorted(kit.items(), key=lambda kv: (-round(kv[1], 9), kv[0]))][:3] + \
                arms_words(arms, gear, 2)
            if words:
                parts.append('%s: %s' % (AGES[a], ', '.join(words)))
        if parts:
            notes.append('In other ages they take that age\'s kit and arms (AgeArms): ' + '; '.join(parts) + '.')
    if name in foreign:
        notes.append('Rimfolk adds pieces of dress by role, colours and some magic to them (%s), and their age can '
                     'change over the years.' % text(foreign[name], 'defName'))
    return ' '.join(notes)


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--collection', help="the player's collected mod defs (Data, Mods, mods.txt, ModsConfig.xml)")
    ap.add_argument('--pool', default=POOL)
    ap.add_argument('--defs', default=DEFS)
    ap.add_argument('--catalogue', default=CATALOGUE)
    a = ap.parse_args(argv)
    rows, gone, donors = build(a.pool, a.defs, a.catalogue, a.collection)
    by = collections.Counter('Rimfolk' if r['mod'] == RIMFOLK else 'the game' if r['mod'].startswith('ludeon') else
                             'other mods' for r in rows)
    print('%d factions (%s); left out: %d (%s)' % (
        len(rows), ', '.join('%s %d' % (k, by[k]) for k in ('the game', 'other mods', 'Rimfolk')),
        len(LEFT_OUT), ', '.join('%s %d' % (k, v) for k, v in collections.Counter(LEFT_OUT.values()).most_common())))
    for f, d in sorted(donors.items()):
        print('%s takes the pawn groups of %s' % (f, d))
    if gone:
        print('No longer in the player\'s enabled mods (left out): ' + ', '.join(gone))
    return 0


if __name__ == '__main__':
    sys.exit(main())
