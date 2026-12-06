"""
The looks catalogue: everything the game can make a person look like, from the player's own mods (docs/portrait-art/
catalogue, the tables below), and what each kind of person may have of it (kindLooks.csv).

The player, 5 December 2026 (docs/HANDOFF.md, "the looks catalogue"): "And looks catalog, yes, please. Go ahead."

The tables, one row per def of the player's enabled mods (the game's own and the DLCs' among them):
- hairs.csv, beards.csv, tattoos.csv: the style items, with their style gender, tags and category, the gene a mod ties
  them to, the record's word for them (the hair's length, the beard's kind) and a first wording of how they look.
- heads.csv, bodies.csv: the head types (the game's own, not Facial Animation's) and the body types.
- hairColours.csv, skinColours.csv, eyeColours.csv: the colours the genes give (and the dyes and Vanilla Hair Expanded's
  colours for hair, Facial Animation's eye colours by gene), each with the record's colour word.
- lookGenes.csv: every gene that changes how a person looks, with what it forces and forbids.
- faceParts.csv: Facial Animation's eye shapes, brows, lids, mouths and face marks (freckles, scars), with how often each
  is drawn.
- kindLooks.csv: for each kind of kinds.csv and each sex, which of each a grown-up may have (`may`) and, after the census,
  what the game gave (`seen`).

Where the columns come from:
- --collection: the player's collected mod defs (the folder Tools/Collect-ModDefs.ps1 sends, as Tools/mod_pool.py reads
  it: ParentName inheritance, MayRequire and load order resolved, the last def of a name winning). Only the mods enabled
  in the player's list (and the game with its DLCs). Rebuilds every def column; hand columns and the census's are kept.
- --census: the looks census the game writes (Rimfolk's settings, Portraits, "Count the looks", into the library folder:
  looks-census.csv and looks-sheets/index.csv). Fills `seen`, `seenKinds`, `sheet`, the measured hair words and
  kindLooks's `seen`, `seenWords` and `pawns`. The sheets of whole bodies and creatures (body-01.png, creature-01.png)
  are for the prompts and fill no table; the creatures of creatures.csv without a picture there are named.

Hand columns: `looks` and `wordedFrom` are written here while wordedFrom says where the words came from (name, label,
description); once it says `picture` (worded from the census's contact sheet) or `hand`, the row's words are kept.
`notes` is never written here.

    python3 -I Tools/PortraitArt/looks_census.py --collection <the collected mod defs>
    python3 -I Tools/PortraitArt/looks_census.py --census <library folder>/looks-census.csv

The collection and the census are other people's data: run with -I, they are only read.
"""
import argparse
import collections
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

CATALOGUE = os.path.join(ROOT, 'docs', 'portrait-art', 'catalogue')
KINDS = os.path.join(CATALOGUE, 'kinds.csv')

# ---------------------------------------------------------------- the tables

SEEN = ['seen', 'seenKinds']
TABLES = {
    'hairs': ['defName', 'mod', 'label', 'word', 'wordFrom', 'measured', 'looks', 'wordedFrom', 'styleGender', 'styleTags',
              'category',
              'requiredGene', 'requiredMutant', 'texPath', 'sheet'] + SEEN + ['notes'],
    'beards': ['defName', 'mod', 'label', 'word', 'wordFrom', 'looks', 'wordedFrom', 'styleGender', 'styleTags', 'category',
               'requiredGene', 'noGraphic', 'texPath', 'sheet'] + SEEN + ['notes'],
    'tattoos': ['defName', 'mod', 'label', 'place', 'looks', 'wordedFrom', 'styleTags', 'category', 'requiredGene',
                'noGraphic', 'texPath', 'sheet'] + SEEN + ['notes'],
    'heads': ['defName', 'mod', 'word', 'looks', 'wordedFrom', 'gender', 'randomChosen', 'weight', 'narrow',
              'requiredGenes', 'forcedBy', 'graphicPath', 'sheet'] + SEEN + ['notes'],
    'bodies': ['defName', 'mod', 'word', 'looks', 'wordedFrom', 'forcedBy', 'texPath'] + SEEN + ['notes'],
    'hairColours': ['defName', 'mod', 'label', 'source', 'colour', 'word', 'weight', 'darkSkinFactor', 'kinds'] + SEEN +
                   ['notes'],
    'skinColours': ['defName', 'mod', 'label', 'source', 'colour', 'word', 'weight', 'minMelanin', 'kinds'] + SEEN +
                   ['notes'],
    'eyeColours': ['defName', 'mod', 'label', 'source', 'colour', 'word', 'gene', 'kinds', 'texPath'] + SEEN + ['notes'],
    'lookGenes': ['defName', 'mod', 'label', 'part', 'category', 'forces', 'forbids', 'looks', 'wordedFrom', 'kinds',
                  'notes'],
    'faceParts': ['defName', 'mod', 'part', 'looks', 'wordedFrom', 'gender', 'chance', 'texPath', 'notes'],
    'kindLooks': ['kind', 'sex', 'what', 'may', 'mayCount', 'rule', 'seen', 'seenWords', 'pawns', 'notes'],
}
KEYS = {name: ('kind', 'sex', 'what') if name == 'kindLooks' else ('defName',) for name in TABLES}
CENSUS_COLUMNS = {'seen', 'seenKinds', 'sheet', 'seenWords', 'pawns', 'measured'}
WORDED_HERE = {'', 'name', 'label', 'description'}
WHATS = ['hair', 'beard', 'head', 'body', 'faceTattoo', 'bodyTattoo', 'hairColour', 'skinColour', 'eyes']
SEXES = ['male', 'female']

# The census file's own words for each table (looks-census.csv `what`), and kindLooks's.
CENSUS_WHAT = {'hairs': ['hair'], 'beards': ['beard'], 'heads': ['head'], 'bodies': ['body'],
               'tattoos': ['faceTattoo', 'bodyTattoo'], 'hairColours': ['hairGene'],
               'skinColours': ['skinGene', 'skinOverride'], 'eyeColours': ['eyeGene']}
KIND_CENSUS = {'hair': 'hair', 'beard': 'beard', 'head': 'head', 'body': 'body', 'faceTattoo': 'faceTattoo',
               'bodyTattoo': 'bodyTattoo', 'hairColour': 'hairGene', 'skinColour': 'skinGene', 'eyes': 'eyeGene'}
CENSUS_WORDS = {'hairColour': 'hairColour', 'skinColour': 'skinColour'}

GENE_TAGS = ('GeneDef', 'AndroidGeneDef', 'GenelineGeneDef')
TYPES = {
    'HairDef': 'hair', 'BeardDef': 'beard', 'TattooDef': 'tattoo', 'HeadTypeDef': 'head', 'BodyTypeDef': 'body',
    'ColorDef': 'colour', 'XenotypeDef': 'xenotype', 'BackstoryDef': 'backstory',
    'VanillaHairExpanded.ColourPresetDef': 'preset',
    'FacialAnimation.EyeballColorDef': 'faEyeColour', 'FacialAnimation.EyeballTypeDef': 'faEyes',
    'FacialAnimation.SkinTypeDef': 'faMarks', 'FacialAnimation.BrowTypeDef': 'faBrows',
    'FacialAnimation.LidTypeDef': 'faLids', 'FacialAnimation.MouthTypeDef': 'faMouth',
}

# The style gender's weight for a man (a woman's mirrored): a style of his own sex, usually his, any, usually the
# other's, the other's. The census shows what comes of it with the culture's style weights on top.
GENDER_WEIGHT = {'Male': 70, 'MaleUsually': 30, 'Any': 60, 'FemaleUsually': 5, 'Female': 1}
MIRROR = {'Male': 'Female', 'MaleUsually': 'FemaleUsually', 'Any': 'Any', 'FemaleUsually': 'MaleUsually',
          'Female': 'Male'}

LOOK_FIELDS = ['hairColorOverride', 'skinColorBase', 'skinColorOverride', 'skinIsHairColor', 'forcedHeadTypes', 'bodyType',
               'fur', 'renderNodeProperties', 'hairTagFilter', 'beardTagFilter', 'forcedHair', 'tattoosVisible',
               'neverGrayHair', 'womenCanHaveBeards']
EXT_FLAGS = ['forceFemale', 'forceMale', 'useSkinColorForFur', 'furHidesBody', 'useSkinAndHairColorsForFur']
LOOK_ENDOGENES = {'HairColor', 'Melanin', 'BodyType', 'Ears', 'Nose', 'Jaw', 'Headbone', 'Hands'}
LOOK_DISPLAY = {'FG_Wings', 'AG_Wings', 'PoI_SkinGenes', 'AG_BodySize', 'AG_Gender', 'Beauty'}
BODY_OF_GENE = {'Fat': 'Fat', 'Thin': 'Thin', 'Hulk': 'Hulk'}   # Standard: the sex's own


# ---------------------------------------------------------------- reading

def read_csv(path):
    if not os.path.exists(path):
        return []
    with open(path, encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


def write_csv(path, columns, rows):
    with open(path, 'w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=columns, lineterminator='\n', extrasaction='ignore')
        w.writeheader()
        for r in rows:
            w.writerow({c: r.get(c, '') for c in columns})


def table_path(name, catalogue=CATALOGUE):
    return os.path.join(catalogue, name + '.csv')


def number(s, default=0.0):
    try:
        return float(s)
    except (TypeError, ValueError):
        return default


def fmt(x):
    """A weight as the tables write it: up to three decimals, no trailing zeros."""
    s = ('%.3f' % x).rstrip('0').rstrip('.')
    return s if s not in ('', '-0') else '0'


def text(e, path, default=''):
    return MP.text(e, path, default) if e is not None else default


def lis(e, path):
    return MP.lis(e, path) if e is not None else []


def colour_of(s):
    """(r, g, b) from 0 to 1 from the game's colour text, "(r, g, b[, a])" or "RGB(r, g, b)", in 0 to 1 or 0 to 255."""
    nums = [number(x) for x in re.findall(r'-?\d+(?:\.\d+)?', s or '')][:3]
    if len(nums) < 3:
        return None
    if max(nums) > 1.0:
        nums = [x / 255.0 for x in nums]
    return tuple(max(0.0, min(1.0, x)) for x in nums)


def hexed(c):
    return '#%02x%02x%02x' % tuple(int(round(x * 255)) for x in c) if c else ''


class Looks:
    """The look defs of the player's game, by kind of def: {kind: {defName: (pid, element)}}, the last def of a name of
    an enabled mod winning (genes of every class in one, as the game keeps them)."""

    def __init__(self):
        self.defs = collections.defaultdict(dict)
        self.order = {}

    @classmethod
    def from_pool(cls, pool):
        me = cls()
        for i, (pid, e) in enumerate(pool.defs):
            if not pool.on(pid):
                continue
            tag = e.tag
            short = tag.split('.')[-1]
            kind = 'gene' if short in GENE_TAGS else TYPES.get(tag)
            if kind is None and short == 'ThingDef':
                kind = 'thing'
            if kind is None:
                continue
            name = text(e, 'defName')
            if not name:
                continue
            me.defs[kind][name] = (pid, e)
            me.order[(kind, name)] = i
        for kind, defs in me.defs.items():
            for name, (pid, e) in list(defs.items()):
                defs[name] = (pid, pool.resolved(e))
        return me

    def all(self, kind):
        return sorted(self.defs.get(kind, {}).items(), key=lambda kv: self.order.get((kind, kv[0]), 0))


# ---------------------------------------------------------------- the record's words (PortraitLibraryMath)

def game_tokens(*texts):
    """PortraitLibraryMath.Tokens: letters only, split at every other character and where a small letter meets a capital,
    lower case."""
    out = []
    for t in texts:
        if not t:
            continue
        cur = ''
        prev = ''
        for c in t:
            if not c.isalpha():
                if cur:
                    out.append(cur.lower())
                cur = ''
            else:
                if c.isupper() and prev and prev.isalpha() and prev.islower() and cur:
                    out.append(cur.lower())
                    cur = ''
                cur += c
            prev = c
        if cur:
            out.append(cur.lower())
    return out


def _starts(tok, *stems):
    return any(t.startswith(s) for t in tok for s in stems)


def _has(tok, part):
    return any(part in t for t in tok)


def _is(tok, *words):
    return any(t in words for t in tok)


def hair_from_words(tok):
    """PortraitLibraryMath.HairFromWords, line for line: the hair's record word, or None where the words don't say (the
    game then measures its front texture)."""
    if not tok:
        return None
    if _starts(tok, 'braid', 'plait'):
        return 'braids'
    if _starts(tok, 'pony', 'pigtail', 'bunches', 'tied'):
        return 'tied'
    if _is(tok, 'bun', 'buns', 'knot', 'topknot') or _starts(tok, 'bun'):
        return 'bun'
    if _starts(tok, 'long', 'dread', 'locks', 'flowy', 'mane'):
        return 'long'
    if _has(tok, 'hawk') or _starts(tok, 'undercut') or (_is(tok, 'half', 'side') and _starts(tok, 'shave', 'cut')):
        return 'short'
    if _starts(tok, 'balding'):
        return 'short'
    if _starts(tok, 'bald', 'shave'):
        return 'bald'
    if _starts(tok, 'short', 'crop', 'buzz', 'spike', 'tuft', 'bowl', 'pixie', 'fringe', 'afro', 'crew', 'flattop') \
            or _is(tok, 'cut', 'recruit', 'military', 'soldier'):
        return 'short'
    if _is(tok, 'bob', 'medium', 'shoulder') or _starts(tok, 'bob'):
        return 'medium'
    return None


def hair_from_def(name, label, tex, tags):
    """PortraitLibraryMath.HairFromDef: the hair's own words and its tags together, but the tags never make it bald; a
    Shaved or Bald tag its own words don't bear out is a culture's (Vanilla Races Expanded's gene hairs carry the game's
    whole Shaved tag list), so then only its own words count. None where they don't tell (its texture is measured)."""
    if name in W.HAIR_BY_PICTURE:
        return W.HAIR_BY_PICTURE[name]
    own = game_tokens(name, label, tex)
    own_word = hair_from_words(own)
    if own_word == 'bald':
        return own_word
    tags = [t for t in tags or [] if t]
    if any(t.lower() in ('shaved', 'bald') for t in tags):
        return own_word
    word = hair_from_words(own + game_tokens(*tags))
    return own_word if word == 'bald' else word


def beard_from_def(name, label, tex, tags, none):
    """PortraitLibraryMath.BeardFromDef."""
    return beard_from_words(game_tokens(name, label, tex, *(tags or [])), none)


def beard_from_words(tok, none):
    """PortraitLibraryMath.BeardFromWords (the word "beard" itself says nothing of the shape)."""
    if none:
        return 'none'
    if _starts(tok, 'nobeard', 'clean') or (_is(tok, 'no') and _starts(tok, 'beard')):
        return 'none'
    if _starts(tok, 'stubble', 'shadow', 'scruff'):
        return 'stubble'
    stache = _starts(tok, 'moustache', 'mustache', 'stache', 'handlebar', 'walrus')
    if stache and not _starts(tok, 'chop', 'full', 'goatee', 'dutch', 'braid', 'fork', 'side'):
        return 'moustache'
    if _starts(tok, 'goatee', 'soul', 'chin', 'circle', 'anchor', 'short', 'patch') or _has(tok, 'vandyke') or \
            (_is(tok, 'van') and _is(tok, 'dyke')):
        return 'short'
    return 'full'


def build_from_words(tok):
    """PortraitLibraryMath.BuildFromWords."""
    if _starts(tok, 'thin', 'slim', 'lean', 'skinny', 'slender'):
        return 'slim'
    if _starts(tok, 'fat', 'heavy', 'stout', 'obese', 'plump'):
        return 'heavy'
    if _starts(tok, 'hulk', 'broad', 'muscl', 'brawn', 'bulk'):
        return 'broad'
    return 'average'


# ---------------------------------------------------------------- first wordings

HAIR_LENGTH = {'bald': 'a shaved or bald head', 'short': 'short hair', 'medium': 'medium-length hair',
               'long': 'long hair', 'braids': 'braided hair', 'tied': 'tied-back hair', 'bun': 'hair in a bun'}
HAIR_SHAPES = [
    (('afro',), 'an afro'), (('mohawk', 'hawk'), 'a mohawk'), (('undercut',), 'an undercut'),
    (('cornrow',), 'cornrows'), (('braid', 'plait'), 'braided'), (('dread', 'locs'), 'dreadlocks'),
    (('pony',), 'a ponytail'), (('pigtail', 'twintail', 'bunches'), 'pigtails'), (('topknot',), 'a topknot'),
    (('bob',), 'a bob'), (('pixie',), 'a pixie cut'), (('buzz',), 'a buzz cut'), (('crew',), 'a crew cut'),
    (('mullet',), 'a mullet'), (('pompadour',), 'a pompadour'), (('quiff',), 'a quiff'), (('flattop',), 'a flat top'),
    (('bowl',), 'a bowl cut'), (('fade',), 'faded at the sides'), (('curl',), 'curly'), (('wav',), 'wavy'),
    (('straight',), 'straight'), (('spik',), 'spiky'), (('messy', 'mess', 'tousle', 'shag', 'unkempt'), 'messy'),
    (('slick',), 'slicked back'), (('fringe', 'bang'), 'with a fringe'), (('balding', 'reced'), 'balding'),
    (('wild',), 'wild'), (('mane',), 'a mane'), (('tendril',), 'tendrils'), (('mushroom', 'shroom'), 'mushroom caps'),
    (('leaf', 'leaves'), 'leaves'), (('flower', 'bloom'), 'flowers'), (('feather',), 'feathers'),
    (('quill',), 'quills'), (('spine',), 'spines'),
]
STYLE_FOLDERS = [('viking', 'Norse style'), ('medieval', 'medieval style'), ('punk', 'punk style'),
                 ('tribal', 'tribal style'), ('fancy', 'styled'), ('royal', 'courtly style'),
                 ('imperial', 'courtly style')]


def _phrases(tok, table, skip=()):
    out = []
    for stems, phrase in table:
        if phrase in skip or phrase in out:
            continue
        if any(t.startswith(s) or (len(s) > 3 and s in t) for t in tok for s in stems):
            out.append(phrase)
    return out


def hair_looks(name, label, tex, tags, word):
    """A first wording of a hairstyle from its def's name, label and texture folder (the census's sheet settles it)."""
    tok = game_tokens(name, label, tex)
    skip = {'braids': ('braided',), 'bun': ('a bun',), 'tied': (), 'bald': ('balding',)}.get(word, ())
    shapes = _phrases(tok, HAIR_SHAPES, skip)
    if _is(tok, 'side', 'half') and _starts(tok, 'shave'):
        shapes.append('shaved at the side')
    if 'Balding' in tags and 'balding' not in shapes:
        shapes.append('balding')
    folders = game_tokens(tex)
    style = [p for w, p in STYLE_FOLDERS if w in folders]
    head = HAIR_LENGTH.get(word, 'hair (its length from its picture)')
    return ', '.join([head] + shapes + style[:1])


BEARD_SHAPES = [
    (('goatee',), 'a goatee'), (('handlebar',), 'a handlebar moustache'), (('walrus',), 'a walrus moustache'),
    (('mutton',), 'mutton chops'), (('chop',), 'side chops'), (('whisker',), 'side whiskers'), (('braid',), 'braided'),
    (('fork',), 'forked'), (('curl',), 'curly'), (('bush',), 'bushy'), (('soul',), 'a soul patch'),
    (('circle',), 'a circle beard'), (('anchor',), 'an anchor beard'), (('dutch',), 'no moustache'),
    (('wizard',), 'very long'), (('knot',), 'knotted'), (('tuft',), 'tufts'), (('scruff',), 'scruffy'),
    (('boxed',), 'trimmed square'), (('megabraid',), 'one thick braid'), (('senile',), 'long and thin'),
]
BEARD_BASE = {'none': 'clean-shaven', 'stubble': 'stubble', 'moustache': 'a moustache', 'short': 'a short beard',
              'full': 'a full beard'}


def beard_looks(name, label, tags, category, word):
    tok = game_tokens(name, label)
    base = BEARD_BASE[word]
    words = []
    if 'BeardLong' in tags and word == 'full':
        words.append('long')
    if ('Bushy' in tags or 'BeardBushy' in tags):
        words.append('bushy')
    if 'MoustacheOnly' in tags and word != 'moustache':
        words.append('a moustache only')
    for p in _phrases(tok, BEARD_SHAPES):
        if p not in words and p != base:
            words.append(p)
    if category == 'Furskin':
        words.append('grown from fur')
    if word == 'none':
        return base
    adj = [w for w in words if w in ('long', 'bushy')]
    rest = [w for w in words if w not in adj]
    head = base if not adj or word != 'full' else 'a %s full beard' % ' '.join(adj)
    if word != 'full':
        rest = adj + rest
    named = [w for w in rest if w.startswith(('a ', 'an ')) and any(x in w for x in ('beard', 'moustache', 'goatee',
                                                                                      'patch'))]
    if named and word in ('short', 'moustache'):
        head = named[0]
        rest = [w for w in rest if w != head]
    return ', '.join([head] + rest)


def tattoo_looks(label, place, category, none):
    if none:
        return 'no %s tattoo' % place
    style = (category or '').lower()
    style = '' if style in ('misc', 'minimal', '') or '_' in style else ' (%s style)' % style
    return 'a %s tattoo: %s%s' % (place, label, style)


HEAD_WORDS = [
    ('average', 'average'), ('narrow', 'narrow'), ('wide', 'wide'), ('pointy', 'pointed chin'), ('gaunt', 'gaunt'),
    ('heavy', 'heavy-jawed'), ('furskin', 'fur-covered'), ('furcovered', 'fur-covered'), ('skull', 'a bare skull'),
    ('ghoul', "a ghoul's"), ('eyeless', 'eyeless'), ('fox', 'fox-like'), ('silver', 'silver-skinned'),
    ('golden', 'gold-skinned'), ('trueblack', 'pitch black'), ('synthetic', 'synthetic'), ('robotic', 'robotic'),
    ('bark', 'bark-covered'), ('scale', 'scaly'), ('insect', 'insect-like'), ('leather', 'leathery'),
    ('elongated', 'elongated'), ('melting', 'melting'), ('slug', 'slug-like'), ('terato', 'tumour-covered'),
    ('timeless', 'ageless and pale'), ('verygaunt', 'very gaunt'),
]
HEAD_SHAPE = [('gaunt', 'gaunt'), ('heavy', 'heavy jaw'), ('narrow', 'narrow'), ('wide', 'wide'), ('average', 'average')]


UNUSUAL_HEADS = ('skull', 'ghoul', 'timeless', 'scholar', 'leathery')


def head_word(name, pid, required):
    """The head's shape in one word: average, narrow, wide, gaunt or heavy jaw for the game's own heads and those of no
    gene; unusual for every head a gene of a mod gives (an animal's, a fox's, a three-eyed one) and the game's skull,
    ghouls' and other entities' heads."""
    tok = game_tokens(name)
    if any(t.startswith(u) for t in tok for u in UNUSUAL_HEADS) or (required and not pid.startswith('ludeon.')):
        return 'unusual'
    for stem, w in HEAD_SHAPE:
        if any(t.startswith(stem) for t in tok):
            return w
    return 'average'


def head_looks(name, path, gene_labels):
    tok = game_tokens(name, path.rsplit('/', 1)[-1] if path else '')
    words = []
    for stem, w in HEAD_WORDS:
        if w not in words and any(t.startswith(stem) for t in tok):
            words.append(w)
    if 'very gaunt' in words and 'gaunt' in words:
        words.remove('gaunt')
    if 'a bare skull' in words:
        base = 'a bare skull'
    elif "a ghoul's" in words:
        base = "a ghoul's head"
    else:
        base = "a man's head" if 'male' in tok else "a woman's head" if 'female' in tok else 'a head'
    words = [w for w in words if w not in ('a bare skull', "a ghoul's")]
    out = ', '.join([base] + words)
    if gene_labels:
        out += ' (genes: %s)' % ', '.join(gene_labels[:3])
    return out


BODY_LOOKS = {'Male': "a man's average build", 'Female': "a woman's average build", 'Thin': 'thin',
              'Fat': 'fat, heavy', 'Hulk': 'big and muscular', 'Baby': "a baby's body", 'Child': "a child's body"}


def first_sentence(s):
    s = re.sub(r'\{[^}]*\}|\[[^\]]*\]', '', s or '').replace('\\n', ' ')
    s = re.sub(r'\s+', ' ', s).strip()
    m = re.match(r'(.+?[.!?])(\s|$)', s)
    return (m.group(1) if m else s)[:240]


# ---------------------------------------------------------------- genes

def tag_filter(e, path):
    """A gene's tag filter as (whitelist, tags), or None."""
    f = e.find(path)
    if f is None:
        return None
    return text(f, 'whitelist', 'true').lower() == 'true', set(lis(f, 'tags'))


def allows(flt, tags):
    if flt is None:
        return True
    white, want = flt
    hit = bool(want & set(tags))
    return hit if white else not hit


def node_paths(e):
    out = []
    rp = e.find('renderNodeProperties')
    for li in (rp.findall('li') if rp is not None else []):
        p = text(li, 'texPath') or (lis(li, 'texPaths') or [''])[0]
        cls = li.attrib.get('Class', '')
        out.append((cls, p, text(li, 'tagDef'), text(li, 'workerClass')))
    return out


def gene_info(name, pid, e):
    """What a gene does to how a person looks, or None when it does nothing that shows."""
    has = [f for f in LOOK_FIELDS if e.find(f) is not None]
    me = e.find('modExtensions')
    ext = []
    for li in (me.findall('li') if me is not None else []):
        for f in EXT_FLAGS:
            if text(li, f).lower() == 'true':
                ext.append(f)
    endo = text(e, 'endogeneCategory')
    disp = text(e, 'displayCategory')
    if endo == 'Voice':
        return None   # heard, not seen
    cosmetic = endo in LOOK_ENDOGENES or 'osmetic' in disp or disp in LOOK_DISPLAY
    if not has and not ext and not cosmetic:
        return None
    nodes = node_paths(e)
    forces, forbids = [], []
    c = colour_of(text(e, 'hairColorOverride'))
    if c:
        forces.append('hair colour %s (%s)' % (hexed(c), W.hair_word(c)))
    sb = colour_of(text(e, 'skinColorBase'))
    if sb:
        forces.append('skin %s (%s)' % (hexed(sb), W.skin_word(sb)))
    so = colour_of(text(e, 'skinColorOverride'))
    if so:
        forces.append('skin colour %s (%s)' % (hexed(so), W.skin_word(so)))
    if text(e, 'skinIsHairColor').lower() == 'true':
        forces.append('skin the colour of the hair')
    heads = lis(e, 'forcedHeadTypes')
    if heads:
        forces.append('head: ' + '|'.join(heads[:6]) + (' and %d more' % (len(heads) - 6) if len(heads) > 6 else ''))
    bt = text(e, 'bodyType')
    if bt:
        forces.append('body: ' + BODY_OF_GENE.get(bt, "the sex's own (%s)" % bt))
    if text(e, 'fur'):
        forces.append('fur: ' + text(e, 'fur'))
    if text(e, 'forcedHair'):
        forces.append('hair: ' + text(e, 'forcedHair'))
    for cls, p, tag, worker in nodes:
        if p:
            part = p.rsplit('/', 1)[-1]
            v = 'draws ' + part
            if v not in forces:
                forces.append(v)
    if text(e, 'womenCanHaveBeards').lower() == 'true':
        forces.append('beards for women too')
    if text(e, 'neverGrayHair').lower() == 'true':
        forces.append('hair never greys')
    if 'forceFemale' in ext:
        forces.append('female only')
    if 'forceMale' in ext:
        forces.append('male only')
    for path, what in (('hairTagFilter', 'hair'), ('beardTagFilter', 'beards')):
        f = tag_filter(e, path)
        if f is not None:
            white, tags = f
            forbids.append('%s %s %s' % (what, 'not tagged' if white else 'tagged', '|'.join(sorted(tags))))
    if text(e, 'tattoosVisible').lower() == 'false':
        forbids.append('tattoos (not drawn)')
    if 'furHidesBody' in ext:
        forbids.append('the body under the fur')
    part = gene_part(e, has, ext, nodes, endo, disp)
    return {'defName': name, 'mod': pid, 'label': text(e, 'label'), 'part': part, 'category': endo or disp,
            'forces': '; '.join(forces), 'forbids': '; '.join(forbids),
            'looks': first_sentence(text(e, 'description')), 'wordedFrom': 'description',
            'hairColour': c, 'skinBase': sb, 'skinOverride': so, 'heads': heads, 'body': bt,
            'hairFilter': tag_filter(e, 'hairTagFilter'), 'beardFilter': tag_filter(e, 'beardTagFilter'),
            'forcedHair': text(e, 'forcedHair'), 'tattoos': text(e, 'tattoosVisible').lower() != 'false',
            'womenBeards': text(e, 'womenCanHaveBeards').lower() == 'true', 'endo': endo,
            'weight': number(text(e, 'selectionWeight'), 1.0),
            'darkFactor': number(text(e, 'selectionWeightFactorDarkSkin'), 1.0),
            'minMelanin': text(e, 'minMelanin'), 'skinIsHair': text(e, 'skinIsHairColor').lower() == 'true',
            'eyes': [p for cls, p, tag, worker in nodes if p] if part == 'eyes' else [], 'ext': ext}


def gene_part(e, has, ext, nodes, endo, disp):
    if 'hairColorOverride' in has or endo == 'HairColor' or 'neverGrayHair' in has:
        return 'hair colour'
    if 'skinColorBase' in has or endo == 'Melanin' or 'skinColorOverride' in has or 'skinIsHairColor' in has:
        return 'skin'
    if 'forcedHeadTypes' in has:
        return 'head'
    if 'bodyType' in has or endo == 'BodyType':
        return 'body'
    if 'fur' in has:
        return 'fur'
    if 'forcedHair' in has or 'hairTagFilter' in has:
        return 'hair'
    if 'beardTagFilter' in has or 'womenCanHaveBeards' in has:
        return 'beard'
    if 'tattoosVisible' in has:
        return 'tattoos'
    if nodes:
        cls, p, tag, worker = nodes[0]
        low = (p + ' ' + tag).lower()
        if 'brow' in low:
            return 'brows'
        if cls.endswith('_Eye') or 'eye' in tag.lower():
            return 'eyes'
        for key, part in (('Ears', 'ears'), ('Nose', 'nose'), ('Jaw', 'jaw'), ('Headbone', 'head')):
            if endo == key:
                return part
        for key, part in (('tail', 'tail'), ('wing', 'wings'), ('horn', 'horns'), ('antenn', 'antennae'),
                          ('ear', 'ears'), ('eye', 'eyes')):
            if key in low:
                return part
        return 'body part'
    if 'forceFemale' in ext or 'forceMale' in ext:
        return 'sex'
    if endo:
        return {'Headbone': 'head', 'Ears': 'ears', 'Nose': 'nose', 'Jaw': 'jaw', 'Hands': 'hands'}.get(endo, endo.lower())
    if 'Wings' in disp:
        return 'wings'
    if 'Bodies' in disp:
        return 'legs' if 'Digitigrade' in (e.findtext('defName') or '') else 'body'
    if 'Beauty' in disp or 'Beauty' in (e.findtext('defName') or ''):
        return 'beauty'
    if 'Size' in disp or 'Size' in (e.findtext('defName') or ''):
        return 'size'
    return 'other'


# ---------------------------------------------------------------- the kinds

def kind_genes(looks, kinds):
    """Each kind's genes: its xenotype's (none for the races of their own and kinds the xenotype doesn't list)."""
    out = {}
    for k in kinds:
        x = looks.defs.get('xenotype', {}).get(k['kind'])
        out[k['kind']] = lis(x[1], 'genes') if x and k['race'] == 'Human' else []
    return out


def norm(w):
    total = sum(w.values())
    return {k: v / total for k, v in w.items()} if total > 0 else {}


def may_text(weights, limit=None):
    items = sorted(weights.items(), key=lambda kv: (-round(kv[1], 9), kv[0]))
    if limit:
        items = items[:limit]
    return ';'.join('%s=%s' % (k, fmt(v)) for k, v in items)


def style_weight(gender, sex):
    g = gender or 'Any'
    return GENDER_WEIGHT.get(g if sex == 'male' else MIRROR.get(g, 'Any'), 60)


def kind_rows(looks, kinds, genes_of, infos, items):
    """kindLooks: for each kind and sex, which of each a grown-up may have, by the def rules: the genes' forced heads, body
    types, hair and colours and tag filters, the defs' required genes, and the style gender's weights."""
    rows = []
    hairs, beards, tattoos, heads = items['hairs'], items['beards'], items['tattoos'], items['heads']
    melanin = {n: g for n, g in infos.items() if g['skinBase'] is not None}
    hair_genes = {n: g for n, g in infos.items() if g['endo'] == 'HairColor' and g['hairColour'] is not None}
    dark = {n for n, g in melanin.items() if W.lab(g['skinBase'])[0] < 50}
    body_spread = backstory_bodies(looks)
    for k in kinds:
        name = k['kind']
        genes = [g for g in genes_of[name] if g in infos]
        gi = [infos[g] for g in genes]
        gset = set(genes_of[name])
        sexes = [s for s in SEXES if s in (k.get('sexes') or 'male;female').split(';')]
        for sex in sexes:
            def row(what, weights, rule, star=False, count=None):
                rows.append({'kind': name, 'sex': sex, 'what': what, 'may': '*' if star else may_text(weights),
                             'mayCount': str(count if count is not None else len(weights)), 'rule': rule})

            # Hair.
            forced = [g['forcedHair'] for g in gi if g['forcedHair']]
            filters = [g['hairFilter'] for g in gi if g['hairFilter'] is not None]
            if forced:
                row('hair', {forced[0]: 1.0}, 'a gene forces it (%s)' % ', '.join(g['defName'] for g in gi if g['forcedHair']))
            else:
                ok = {n: style_weight(h['styleGender'], sex) for n, h in hairs.items()
                      if not h['requiredMutant'] and (not h['requiredGene'] or h['requiredGene'] in gset)
                      and all(allows(f, h['tags']) for f in filters)}
                common = not filters and not any(h['requiredGene'] in gset for h in hairs.values() if h['requiredGene'])
                rule = ('every hair with no required gene or mutant (hairs.csv), weighted by its style gender'
                        if common else 'the genes narrow it (%s); weighted by style gender' %
                        ', '.join(g['defName'] for g in gi if g['hairFilter'] is not None or
                                  any(h['requiredGene'] == g['defName'] for h in hairs.values())))
                row('hair', norm(ok), rule, star=common, count=len(ok))
            # Beard.
            women = any(g['womenBeards'] for g in gi)
            bfilters = [g['beardFilter'] for g in gi if g['beardFilter'] is not None]
            if sex == 'female' and not women:
                row('beard', {'NoBeard': 1.0}, 'no beards for women')
            else:
                ok = {n: style_weight(b['styleGender'], sex) for n, b in beards.items()
                      if (not b['requiredGene'] or b['requiredGene'] in gset) and
                      all(allows(f, b['tags']) for f in bfilters)}
                common = not bfilters and not any(b['requiredGene'] in gset for b in beards.values() if b['requiredGene'])
                rule = ('every beard with no required gene (beards.csv), weighted by its style gender' if common else
                        'the genes narrow it (%s)' % ', '.join(g['defName'] for g in gi if g['beardFilter'] is not None
                                                             or any(b['requiredGene'] == g['defName'] for b in beards.values())))
                if women and sex == 'female':
                    rule += '; a gene lets women have beards'
                row('beard', norm(ok), rule, star=common, count=len(ok))
            # Tattoos.
            shown = all(g['tattoos'] for g in gi)
            for place, what in (('face', 'faceTattoo'), ('body', 'bodyTattoo')):
                none = 'NoTattoo_Face' if place == 'face' else 'NoTattoo_Body'
                if not shown:
                    row(what, {none: 1.0}, 'a gene hides tattoos')
                    continue
                ok = {n: 1.0 for n, t in tattoos.items() if t['place'] == place and
                      (not t['requiredGene'] or t['requiredGene'] in gset)}
                common = not any(t['requiredGene'] in gset for t in tattoos.values() if t['requiredGene'])
                row(what, norm(ok), 'every %s tattoo with no required gene (tattoos.csv); the culture picks, none most '
                    'often' % place, star=common, count=len(ok))
            # Head.
            g_sex = 'Male' if sex == 'male' else 'Female'

            def usable(h):
                # A head for either sex says gender None in its def (the game's enum), not nothing.
                return h['gender'] in ('', 'None', g_sex) and all(r in gset for r in h['requiredGenes'])
            forced = []
            for g in gi:
                forced += [h for h in g['heads'] if h in heads and h not in forced]
            pick = {h: heads[h]['w'] for h in forced if usable(heads[h])}
            if pick:
                row('head', norm(pick), 'the genes force it (%s), by the heads\' weights' %
                    ', '.join(g['defName'] for g in gi if g['heads']))
            else:
                pick = {n: h['w'] for n, h in heads.items() if h['random'] and usable(h)}
                common = not any(h['requiredGenes'] for n, h in heads.items() if n in pick)
                row('head', norm(pick), 'every head the game picks at random (randomChosen) of this sex, by weight',
                    star=common, count=len(pick))
            # Body.
            bodies = []
            for g in gi:
                if g['body']:
                    b = BODY_OF_GENE.get(g['body'], g_sex)
                    if b not in bodies:
                        bodies.append(b)
            if bodies:
                row('body', norm({b: 1.0 for b in bodies}), 'the genes give it (%s)' %
                    ', '.join(g['defName'] for g in gi if g['body']))
            else:
                row('body', body_spread[sex], 'the grown-up backstory gives it (the spread over every adult backstory)')
            # Hair colour.
            own = [g['defName'] for g in gi if g['hairColour'] is not None]
            if own:
                row('hairColour', norm({n: 1.0 for n in own}), 'the xenotype\'s gene')
            else:
                dark_share = sum(melanin_share(melanin, gi).get(n, 0) for n in dark)
                w = {n: g['weight'] * ((1 - dark_share) + dark_share * g['darkFactor']) for n, g in hair_genes.items()
                     if g['weight'] > 0}
                row('hairColour', norm({n: v for n, v in w.items() if v > 0}),
                    'a random hair colour gene by its weight (dark skins: by the dark-skin factor)', star=True,
                    count=len([v for v in w.values() if v > 0]))
            # Skin colour.
            over = [g['defName'] for g in gi if g['skinOverride'] is not None or g['skinIsHair']]
            if over:
                row('skinColour', norm({n: 1.0 for n in over}), 'the xenotype\'s gene sets the colour over the skin')
            else:
                share = melanin_share(melanin, gi)
                own_m = [g['defName'] for g in gi if g['skinBase'] is not None]
                row('skinColour', share, 'the xenotype\'s melanin gene' if own_m else
                    'a random melanin gene by its weight', star=not own_m, count=len(share))
            # Eyes.
            eyes = [g['defName'] for g in gi if g['eyes']]
            if eyes:
                row('eyes', norm({n: 1.0 for n in eyes}), 'the xenotype\'s gene draws the eyes')
            else:
                row('eyes', {'natural': 1.0}, 'no gene draws them (Facial Animation colours them where it shows eyes)')
    return rows


def melanin_share(melanin, gi):
    own = [g['defName'] for g in gi if g['skinBase'] is not None]
    if own:
        return norm({n: 1.0 for n in own})
    return norm({n: g['weight'] for n, g in melanin.items() if g['weight'] > 0})


def backstory_bodies(looks):
    """The body types the adult backstories give, by sex: each backstory the same (bodyTypeGlobal, else the sex's own,
    else the sex's plain body)."""
    out = {}
    for sex, own in (('male', 'Male'), ('female', 'Female')):
        c = collections.Counter()
        for name, (pid, e) in looks.all('backstory'):
            if text(e, 'slot') != 'Adulthood' or text(e, 'shuffleable').lower() == 'false':
                continue
            b = text(e, 'bodyTypeGlobal') or text(e, 'bodyType' + own) or own
            c[b] += 1
        out[sex] = norm(c) if c else {own: 1.0}
    return out


# ---------------------------------------------------------------- building the def tables

def mod_order(pid):
    order = ['ludeon.rimworld', 'ludeon.rimworld.royalty', 'ludeon.rimworld.ideology', 'ludeon.rimworld.biotech',
             'ludeon.rimworld.anomaly', 'ludeon.rimworld.odyssey']
    return (order.index(pid), '') if pid in order else (len(order), pid)


def build_items(looks, kinds, genes_of):
    """Every def row of the look tables from the collection (without the kept columns), and the parsed items kindLooks
    reads."""
    infos = {}
    for name, (pid, e) in looks.all('gene'):
        g = gene_info(name, pid, e)
        if g:
            infos[name] = g
    carriers = collections.defaultdict(list)
    for k in kinds:
        for g in genes_of[k['kind']]:
            if k['kind'] not in carriers[g]:
                carriers[g].append(k['kind'])
    labels = {n: g['label'] for n, g in infos.items()}
    tables = {n: [] for n in TABLES if n != 'kindLooks'}
    items = {'hairs': {}, 'beards': {}, 'tattoos': {}, 'heads': {}}

    for name, (pid, e) in looks.all('hair'):
        tags = lis(e, 'styleTags')
        tex = text(e, 'texPath')
        word = hair_from_def(name, text(e, 'label'), tex, tags)
        own = hair_from_words(game_tokens(name, text(e, 'label'), tex))
        tables['hairs'].append({
            'defName': name, 'mod': pid, 'label': text(e, 'label'), 'word': word or '',
            'wordFrom': 'picture' if name in W.HAIR_BY_PICTURE else 'texture' if not word else 'words' if own == word
            else 'tags',
            'looks': hair_looks(name, text(e, 'label'), tex, tags, own), 'wordedFrom': 'name',
            'styleGender': text(e, 'styleGender'), 'styleTags': ';'.join(tags), 'category': text(e, 'category'),
            'requiredGene': text(e, 'requiredGene'), 'requiredMutant': text(e, 'requiredMutant'), 'texPath': tex})
        items['hairs'][name] = {'styleGender': text(e, 'styleGender'), 'tags': tags,
                                'requiredGene': text(e, 'requiredGene'), 'requiredMutant': text(e, 'requiredMutant')}
    for name, (pid, e) in looks.all('beard'):
        tags = lis(e, 'styleTags')
        none = text(e, 'noGraphic').lower() == 'true' or 'NoBeard' in tags
        word = beard_from_def(name, text(e, 'label'), text(e, 'texPath'), tags, none)
        own = 'moustache' if 'MoustacheOnly' in tags and not none else \
            beard_from_words(game_tokens(name, text(e, 'label')), none)
        own_word = beard_from_words(game_tokens(name, text(e, 'label'), text(e, 'texPath')), none)
        tables['beards'].append({
            'defName': name, 'mod': pid, 'label': text(e, 'label'), 'word': word,
            'wordFrom': 'words' if own_word == word else 'tags',
            'looks': beard_looks(name, text(e, 'label'), tags, text(e, 'category'), own), 'wordedFrom': 'name',
            'styleGender': text(e, 'styleGender'), 'styleTags': ';'.join(tags), 'category': text(e, 'category'),
            'requiredGene': text(e, 'requiredGene'), 'noGraphic': 'yes' if none else '', 'texPath': text(e, 'texPath')})
        items['beards'][name] = {'styleGender': text(e, 'styleGender'), 'tags': tags,
                                 'requiredGene': text(e, 'requiredGene')}
    for name, (pid, e) in looks.all('tattoo'):
        tags = lis(e, 'styleTags')
        place = (text(e, 'tattooType') or 'Face').lower()
        none = text(e, 'noGraphic').lower() == 'true' or 'NoTattoo' in tags
        tables['tattoos'].append({
            'defName': name, 'mod': pid, 'label': text(e, 'label'), 'place': place,
            'looks': tattoo_looks(text(e, 'label'), place, text(e, 'category'), none), 'wordedFrom': 'label',
            'styleTags': ';'.join(tags), 'category': text(e, 'category'), 'requiredGene': text(e, 'requiredGene'),
            'noGraphic': 'yes' if none else '', 'texPath': text(e, 'texPath')})
        items['tattoos'][name] = {'place': place, 'requiredGene': text(e, 'requiredGene')}
    forced_by = collections.defaultdict(list)
    for n, g in infos.items():
        for h in g['heads']:
            forced_by[h].append(n)
    for name, (pid, e) in looks.all('head'):
        req = list(dict.fromkeys(lis(e, 'requiredGenes')))
        path = text(e, 'graphicPath')
        rc = text(e, 'randomChosen', 'true').lower() != 'false'
        tables['heads'].append({
            'defName': name, 'mod': pid, 'word': head_word(name, pid, req),
            'looks': head_looks(name, path, [labels.get(r, r) for r in req]), 'wordedFrom': 'name',
            'gender': text(e, 'gender'), 'randomChosen': 'yes' if rc else 'no',
            'weight': text(e, 'selectionWeight', '1'), 'narrow': 'yes' if text(e, 'narrow') == 'true' else '',
            'requiredGenes': ';'.join(req), 'forcedBy': ';'.join(forced_by.get(name, [])), 'graphicPath': path})
        items['heads'][name] = {'gender': text(e, 'gender'), 'random': rc, 'requiredGenes': req,
                                'w': number(text(e, 'selectionWeight'), 1.0)}
    body_genes = collections.defaultdict(list)
    for n, g in infos.items():
        if g['body']:
            body_genes[BODY_OF_GENE.get(g['body'], 'Male;Female')].append(n)
    for name, (pid, e) in looks.all('body'):
        by = [n for b, ns in body_genes.items() for n in ns if name in b.split(';')]
        tables['bodies'].append({
            'defName': name, 'mod': pid, 'word': build_from_words(game_tokens(name, text(e, 'label'))),
            'looks': BODY_LOOKS.get(name, text(e, 'label') or name), 'wordedFrom': 'name', 'forcedBy': ';'.join(by),
            'texPath': text(e, 'bodyNakedGraphicPath')})

    # The colours.
    for n, g in infos.items():
        if g['hairColour'] is not None:
            tables['hairColours'].append({
                'defName': n, 'mod': g['mod'], 'label': g['label'], 'source': 'gene', 'colour': hexed(g['hairColour']),
                'word': W.hair_word(g['hairColour']),
                'weight': fmt(g['weight']) if g['endo'] == 'HairColor' else '', 'darkSkinFactor':
                fmt(g['darkFactor']) if g['darkFactor'] != 1.0 else '', 'kinds': ';'.join(carriers.get(n, []))})
        if g['skinBase'] is not None or g['skinOverride'] is not None or g['skinIsHair']:
            c = g['skinOverride'] or g['skinBase']
            tables['skinColours'].append({
                'defName': n, 'mod': g['mod'], 'label': g['label'],
                'source': 'melanin' if g['skinBase'] is not None else 'override' if c else 'hair colour',
                'colour': hexed(c), 'word': W.skin_word(c) if c else 'the hair colour',
                'weight': fmt(g['weight']) if g['skinBase'] is not None else '', 'minMelanin': g['minMelanin'],
                'kinds': ';'.join(carriers.get(n, []))})
        if g['eyes']:
            tables['eyeColours'].append({
                'defName': n, 'mod': g['mod'], 'label': g['label'], 'source': 'gene', 'colour': '',
                'word': eye_word(g['label']), 'gene': n, 'kinds': ';'.join(carriers.get(n, [])),
                'texPath': g['eyes'][0]})
    for name, (pid, e) in looks.all('colour'):
        if text(e, 'colorType') != 'Hair':
            continue
        c = colour_of(text(e, 'color'))
        tables['hairColours'].append({'defName': name, 'mod': pid, 'label': text(e, 'label') or name, 'source': 'dye',
                                      'colour': hexed(c), 'word': W.hair_word(c) if c else ''})
    for name, (pid, e) in looks.all('preset'):
        c = colour_of(text(e, 'colour'))
        tables['hairColours'].append({'defName': name, 'mod': pid, 'label': text(e, 'label') or name,
                                      'source': 'preset', 'colour': hexed(c), 'word': W.hair_word(c) if c else ''})
    for name, (pid, e) in looks.all('faEyeColour'):
        c = colour_of(text(e, 'eyeballColor'))
        gene = text(e, 'geneDef')
        tables['eyeColours'].append({'defName': name, 'mod': pid, 'label': labels.get(gene, name),
                                     'source': 'Facial Animation', 'colour': hexed(c),
                                     'word': eye_word(labels.get(gene, '')) if gene in labels else W.hue_word(c) if c else '',
                                     'gene': gene, 'kinds': ';'.join(carriers.get(gene, []))})

    # The genes.
    for n, g in infos.items():
        tables['lookGenes'].append({c: g.get(c, '') for c in TABLES['lookGenes']} |
                                   {'kinds': ';'.join(carriers.get(n, []))})

    # Facial Animation's parts.
    for kind, part in (('faEyes', 'eyes'), ('faBrows', 'brows'), ('faLids', 'lids'), ('faMouth', 'mouth'),
                       ('faMarks', 'face mark')):
        for name, (pid, e) in looks.all(kind):
            tex = text(e, 'texPath')
            chance = text(e, 'probability')
            tables['faceParts'].append({
                'defName': name, 'mod': pid, 'part': part, 'looks': face_looks(name, part), 'wordedFrom': 'name',
                'gender': text(e, 'gender'), 'chance': chance, 'texPath': tex})

    for name in tables:
        tables[name].sort(key=lambda r: (mod_order(r.get('mod', '')), r.get('defName', '')))
    return tables, items, infos


EYE_WORDS = ['red', 'gray', 'grey', 'white', 'amber', 'gold', 'yellow', 'green', 'blue', 'black', 'violet', 'purple',
             'orange', 'silver', 'pink']


def eye_word(label):
    low = (label or '').lower()
    for w in EYE_WORDS:
        if w in low:
            return 'grey' if w == 'gray' else w
    return 'unusual'


FACE_WORDS = [('freckle', 'freckles'), ('nosescar', 'a scar across the nose'), ('eyescarright', 'a scar over the right eye'),
              ('eyescarleft', 'a scar over the left eye'), ('angry', 'a frown line'), ('bags', 'bags under the eyes'),
              ('lines', 'lines on the face'), ('scar', 'a scar'), ('cheeks', 'rosy cheeks'), ('beauty', 'a beauty mark'),
              ('rightEye', 'a mark by the right eye'), ('leftchin', 'a mark on the left of the chin'),
              ('normal', 'plain'), ('wide', 'wide'), ('pointy', 'pointed'), ('dull', 'heavy-lidded'),
              ('colored', 'coloured'), ('deep', 'deep'), ('bionic', 'bionic'), ('thick', 'thick'), ('thin', 'thin'),
              ('smile', 'smiling'), ('mighty', 'heavy'), ('sleepy', 'sleepy, half-closed'), ('stuffed', 'puffy'),
              ('accentuated', 'accentuated')]
# Worded whole, the part named in the words.
FACE_PHRASES = [('inverted', 'dark eyes with light pupils'), ('vampire', 'eyes with cat-like slit pupils'),
                ('star', 'eyes with star-shaped pupils')]


def face_looks(name, part):
    """A first wording from the def name; a name it can't read stays as "part (name)" for a wording from the picture."""
    low = name.lower()
    for stem, w in FACE_PHRASES:
        if stem in low:
            return w
    for stem, w in FACE_WORDS:
        if stem.lower() in low:
            return w if part == 'face mark' else '%s %s' % (w, part)
    return '%s (%s)' % (part, name)


# ---------------------------------------------------------------- keeping and folding

def merge_kept(name, fresh, old_rows):
    """The fresh def rows with the census's columns and the hand columns of the old ones kept; rows no longer in the
    player's mods dropped (returned as gone)."""
    key = KEYS[name]
    old = {tuple(r.get(k, '') for k in key): r for r in old_rows}
    out = []
    for r in fresh:
        o = old.get(tuple(r.get(k, '') for k in key), {})
        row = dict(r)
        for c in TABLES[name]:
            if c in CENSUS_COLUMNS and o.get(c):
                row[c] = o[c]
            if c == 'notes' and o.get(c):
                row[c] = o[c]
        if o.get('wordedFrom') and o['wordedFrom'] not in WORDED_HERE:
            row['looks'], row['wordedFrom'] = o.get('looks', ''), o['wordedFrom']
        if name == 'hairs' and r.get('wordFrom') == 'texture' and o.get('measured'):
            row['word'] = o['measured']   # measured by the census
        out.append(row)
    gone = sorted(set(old) - {tuple(r.get(k, '') for k in key) for r in fresh})
    return out, gone


def read_census(path):
    """looks-census.csv: {(kind, sex, what): Counter(value)} and {(kind, sex): pawns}."""
    counts = collections.defaultdict(collections.Counter)
    pawns = {}
    for r in read_csv(path):
        what, kind, sex = r.get('what', ''), r.get('kind', ''), r.get('sex', '')
        n = int(number(r.get('count'), 0))
        if what == 'pawns':
            pawns[(kind, sex)] = n
        elif what not in ('run', 'failed'):
            counts[(kind, sex, what)][r.get('value', '')] += n
    return counts, pawns


# The style items' sheets, by the table each fills: their pictures' sheet and cell, and the hair measured from its shape.
SHEET_ITEMS = (('hairs', 'hair'), ('beards', 'beard'), ('heads', 'head'), ('tattoos', 'tattoo'))


def read_index(path):
    """looks-sheets/index.csv: the style items' pictures by (what, defName). The whole bodies (what `body`, a line a
    person drawn) and the creatures (what `creature`, a line a life stage) are pictures for the painting's prompts, read
    by creatures_not_drawn, not folded into the tables; so are the columns after `texture`."""
    items = {w for _, w in SHEET_ITEMS}
    return {(r.get('what', ''), r.get('defName', '')): r for r in read_csv(path) if r.get('what', '') in items}


def creatures_not_drawn(sheets_path, catalogue=CATALOGUE):
    """The creatures of the catalogue's creatures.csv the census drew no picture of: not in the game it ran in (their mod
    off there), or a race the game has no kind to make it from (index.csv names those with texture `nokind`). Empty
    where the census drew no creatures (one from before the creature sheets) or there is no creatures.csv."""
    path = table_path('creatures', catalogue)
    if not sheets_path or not os.path.exists(sheets_path) or not os.path.exists(path):
        return []
    lines = [r for r in read_csv(sheets_path) if r.get('what', '') == 'creature']
    if not lines:
        return []
    drawn = {r.get('defName', '') for r in lines if r.get('texture', '') not in ('nokind', 'error')}
    return [r['creature'] for r in read_csv(path) if r.get('creature') and r['creature'] not in drawn]


def shares(counter, limit=12):
    total = sum(counter.values())
    if not total:
        return ''
    items = sorted(counter.items(), key=lambda kv: (-kv[1], kv[0]))
    out = ['%s=%s' % (k, fmt(v / total)) for k, v in items[:limit]]
    rest = sum(v for _, v in items[limit:])
    if rest:
        out.append('others=%s' % fmt(rest / total))
    return ';'.join(out)


def fold(tables, census_path, sheets_path=None):
    """The census's counts into the tables: each def's `seen` (how many of the census's people had it) and `seenKinds`
    (the kinds that had it most), the sheet each picture is on, the measured hair words, and kindLooks's spread."""
    counts, pawns = read_census(census_path)
    for name, whats in CENSUS_WHAT.items():
        total = collections.Counter()
        by_kind = collections.defaultdict(collections.Counter)
        for (kind, sex, what), c in counts.items():
            if what in whats:
                for v, n in c.items():
                    total[v] += n
                    by_kind[v][kind] += n
        for r in tables[name]:
            d = r['defName']
            r['seen'] = str(total.get(d, 0))
            r['seenKinds'] = ';'.join('%s=%d' % kv for kv in sorted(by_kind[d].items(), key=lambda kv: (-kv[1], kv[0]))[:5])
    if sheets_path and os.path.exists(sheets_path):
        index = read_index(sheets_path)
        for name, what in SHEET_ITEMS:
            for r in tables[name]:
                s = index.get((what, r['defName']))
                if not s:
                    continue
                r['sheet'] = '%s#%s' % (s.get('sheet', ''), s.get('cell', ''))
                if name == 'hairs':
                    r['measured'] = s.get('measured', '')
                    if r.get('wordFrom') == 'texture' and s.get('measured'):
                        r['word'] = s['measured']
    for r in tables['kindLooks']:
        c = counts.get((r['kind'], r['sex'], KIND_CENSUS[r['what']]))
        if r['what'] == 'skinColour':
            over = counts.get((r['kind'], r['sex'], 'skinOverride'), collections.Counter())
            if sum(n for v, n in over.items() if v != 'none'):
                c = over
        r['seen'] = shares(c) if c else ''
        if c:
            take_in_seen(tables, r, c)
        w = CENSUS_WORDS.get(r['what'])
        r['seenWords'] = shares(counts.get((r['kind'], r['sex'], w), collections.Counter())) if w else ''
        r['pawns'] = str(pawns.get((r['kind'], r['sex']), '')) if (r['kind'], r['sex']) in pawns else ''
    return sum(pawns.values())


# What the census saw that the def rules don't give: a mod's own pawn kinds and races hand out hair, beards, tattoos and
# skins the genes alone don't (the elves' tattoos and white skin, a highmate's own hair, the stoneborn women's beards),
# and some genes reach a kind by a patch the collection doesn't apply (the genie's elongated head). The Studio plans
# only what the may lists (its point 4 of 6 December 2026), so the may takes them in.
TAKE_IN = {'hair': 'hairs', 'beard': 'beards', 'faceTattoo': 'tattoos', 'bodyTattoo': 'tattoos', 'head': 'heads',
           'skinColour': 'skinColours'}


def star_weights(tables, what, sex):
    """What a '*' may stands for, from the tables, as kind_rows weighs it."""
    if what == 'hair':
        return {r['defName']: style_weight(r['styleGender'], sex) for r in tables['hairs']
                if not r.get('requiredGene') and not r.get('requiredMutant')}
    if what == 'beard':
        return {r['defName']: style_weight(r['styleGender'], sex) for r in tables['beards'] if not r.get('requiredGene')}
    if what in ('faceTattoo', 'bodyTattoo'):
        place = 'face' if what == 'faceTattoo' else 'body'
        return {r['defName']: 1.0 for r in tables['tattoos'] if r['place'] == place and not r.get('requiredGene')}
    if what == 'head':
        g_sex = 'Male' if sex == 'male' else 'Female'
        return {r['defName']: number(r['weight'], 1.0) for r in tables['heads']
                if r['randomChosen'] == 'yes' and r['gender'] in ('', 'None', g_sex) and not r.get('requiredGenes')}
    if what == 'skinColour':
        return {r['defName']: number(r['weight'], 1.0) for r in tables['skinColours'] if r['source'] == 'melanin'}
    return {}


def take_in_seen(tables, r, seen):
    """A kindLooks row's may with what the census saw besides, each at its seen share; written out in full where it was
    '*'. What the catalogue has no row for (a def newer than the player's collected mods) is named in the rule."""
    what = r['what']
    # Tattoos a gene hides are still given, only not drawn: nothing to take in.
    if what not in TAKE_IN or r['may'] == '' or 'hides tattoos' in r['rule']:
        return
    known = {t['defName'] for t in tables[TAKE_IN[what]]}
    if r['may'] == '*':
        may = norm(star_weights(tables, what, r['sex']))
    else:
        may = {k: number(v, 0.0) for k, v in (kv.split('=', 1) for kv in r['may'].split(';') if '=' in kv)}
    total = sum(seen.values())
    extra = {v: n / total for v, n in seen.items() if v and v not in may and v in known}
    unknown = sorted(v for v in seen if v and v not in may and v not in known and v != 'none')
    if unknown:
        note = '; seen but not in the catalogue: ' + ', '.join(unknown)
        if note not in r['rule']:
            r['rule'] += note
    if not extra or not may:
        return
    if sum(extra.values()) >= 0.95:
        # Nearly everyone has what the rules don't give: something they can't see decides it (a patch the collection
        # doesn't carry, as the genie's elongated head; a mod's own pawn kinds, as the highmates' hair), so the may is
        # what the census saw.
        weights = norm({v: n for v, n in seen.items() if v in known})
        r['rule'] += '; the census saw only these, so they are the may (a patch or the mod\'s own pawn kinds give them)'
    else:
        weights = dict(may)
        weights.update(extra)
        weights = norm(weights)
        r['rule'] += '; and what the census saw besides (%s)' % ', '.join(sorted(extra, key=lambda v: (-extra[v], v)))
    r['may'] = may_text(weights)
    r['mayCount'] = str(len(weights))


# ---------------------------------------------------------------- kinds.csv's lists

# The body types as the record's build words.
BUILD_OF_BODY = {'Male': 'average', 'Female': 'average', 'Thin': 'slim', 'Hulk': 'broad', 'Fat': 'heavy'}
# Hair colours that come with age, not from a gene: kept where a kind has them (the census counts grown-ups' genes).
AGE_HAIR = ('grey', 'white', 'saltpepper')
LIST_FLOOR = 0.02


def _word_shares(counter, word_of, floor=LIST_FLOOR):
    """{def: count} as word=share, the commonest first, words under the floor left out (their share goes to the rest)."""
    words = collections.Counter()
    for d, n in counter.items():
        w = word_of(d)
        if w:
            words[w] += n
    total = sum(words.values())
    if not total:
        return ''
    kept = {w: n for w, n in words.items() if n / total >= floor}
    kept_total = sum(kept.values())
    items = sorted(kept.items(), key=lambda kv: (-kv[1], kv[0]))
    return ';'.join('%s=%s' % (w, fmt(n / kept_total)) for w, n in items)


def _entries(text_):
    return [e for e in (text_ or '').split(';') if e]


def _hex_of(entry):
    parts = entry.split('=')
    return W.hex_rgb(parts[1]) if len(parts) >= 3 and parts[1].startswith('#') else None


def _colour_entry(c, word, own, near=14.0):
    """A colour as kinds.csv names it: the kind's own entry nearest to it where one is close (its hand-written words
    kept), else slug=hex=words from the colour's word."""
    best = None
    for e in own:
        h = _hex_of(e)
        if h is not None:
            d = W.colour_apart(h, c)
            if d <= near and (best is None or d < best[0]):
                best = (d, e)
    if best:
        return best[1]
    return '%s=%s=%s' % (word.replace(' ', '').replace('-', ''), hexed(c), word)


def _unique_slugs(entries):
    """slug=hex=words entries with no slug twice: a second colour of the same word is named lighter or darker."""
    out, used = [], set()
    for e in entries:
        parts = e.split('=')
        if len(parts) >= 3 and parts[0] in used:
            light = W.lab(W.hex_rgb(parts[1]))[0] > 60
            parts[0] = ('light' if light else 'dark') + parts[0]
            parts[2] = ('light ' if light else 'dark ') + parts[2]
            e = '='.join(parts)
        used.add(e.split('=')[0])
        out.append(e)
    return out


def kinds_lists(tables, census_path, kinds_path=KINDS, log=print):
    """kinds.csv's skins, hairColours, hair, beards and builds from what the census saw (the decision of 6 December 2026,
    so kinds.csv and kindLooks.csv can't disagree; the forms as the Studio's planner reads them, its point 1 of that day):
    hair, beards and builds word=share over both sexes (beards the men's, `+women` where most women have one); skins
    `human` where the kind takes a random melanin gene, `hair` where the skin is the hair's colour, else each skin seen
    as a HUMAN_SKINS slug (a melanin gene) or slug=hex=words (a colour over the skin, the kind's own words kept where
    they name that colour); hairColours each colour seen as a HAIR_COLOURS slug or slug=hex=words, `none` for the bald
    kinds, the greys of age kept. A kind the census didn't reach, or with a gene the catalogue has no colour for, keeps
    its lists. Returns the kinds changed."""
    counts, pawns = read_census(census_path)
    hair_word = {r['defName']: r['word'] for r in tables['hairs']}
    beard_word = {r['defName']: r['word'] for r in tables['beards']}
    skin = {r['defName']: r for r in tables['skinColours']}
    hair_c = {r['defName']: r for r in tables['hairColours']}
    looks = {(r['kind'], r['sex'], r['what']): r for r in tables['kindLooks']}
    with open(kinds_path, encoding='utf-8', newline='') as f:
        rows = list(csv.DictReader(f))
    cols = list(rows[0].keys()) if rows else []
    changed, kept = [], []

    def both(kind, what):
        c = collections.Counter()
        for sex in SEXES:
            c.update(counts.get((kind, sex, what), collections.Counter()))
        return c

    for k in rows:
        name = k['kind']
        if not any((name, sex) in pawns for sex in SEXES):
            continue
        before = {c: k[c] for c in ('skins', 'hairColours', 'hair', 'beards', 'builds')}
        # Hair, builds.
        h = _word_shares(both(name, 'hair'), lambda d: hair_word.get(d, ''))
        if h:
            k['hair'] = h
        b = _word_shares(both(name, 'body'), lambda d: BUILD_OF_BODY.get(d, ''))
        if b:
            k['builds'] = b
        # Beards: the men's (the women's where the kind has no men), and +women where most women have one.
        men = counts.get((name, 'male', 'beard')) or counts.get((name, 'female', 'beard'), collections.Counter())
        beards = _word_shares(men, lambda d: beard_word.get(d, '') or ('none' if d == 'NoBeard' else ''))
        women = counts.get((name, 'female', 'beard'), collections.Counter())
        if beards:
            wt = sum(women.values())
            if (name, 'male') in pawns and wt and sum(n for d, n in women.items() if d != 'NoBeard') / wt >= 0.5:
                beards += ';+women'
            k['beards'] = beards
        # Skins.
        own_skins = _entries(k['skins'])
        over = both(name, 'skinOverride')
        over.pop('none', None)
        genes = over if sum(over.values()) else both(name, 'skinGene')
        genes.pop('none', None)
        total = sum(genes.values())
        common = [g for g, n in genes.items() if total and n / total >= LIST_FLOOR]
        star = all(looks.get((name, sex, 'skinColour'), {}).get('may') == '*' for sex in SEXES
                   if (name, sex, 'skinColour') in looks)
        if own_skins == ['hair']:
            pass
        elif any(not skin.get(g, {}).get('colour') for g in common):
            kept.append('%s skins (no colour in the catalogue for %s)' % (
                name, ', '.join(g for g in common if not skin.get(g, {}).get('colour'))))
        elif common:
            if star and not sum(over.values()):
                k['skins'] = 'human'
            else:
                out = []
                for g in sorted(common, key=lambda g: (-genes[g], g)):
                    c = W.hex_rgb(skin[g]['colour'])
                    if skin[g]['source'] == 'melanin':
                        e = min(W.HUMAN_SKINS, key=lambda t: W.colour_apart(W.hex_rgb(t[2]), c))[0]
                    else:
                        e = _colour_entry(c, skin[g]['word'] or W.skin_word(c), own_skins)
                    if e not in out:
                        out.append(e)
                k['skins'] = ';'.join(_unique_slugs(out))
        # Hair colours.
        own_hc = _entries(k['hairColours'])
        hg = both(name, 'hairGene')
        hg.pop('none', None)
        total = sum(hg.values())
        common = [g for g, n in hg.items() if total and n / total >= LIST_FLOOR]
        # A bald kind keeps its hair colours: `none`, or its fur's where the skin or fur takes them.
        bald = k['hair'].startswith('bald=1') or k['hair'] == 'bald'
        if bald:
            pass
        elif any(not hair_c.get(g, {}).get('colour') for g in common):
            kept.append('%s hair colours (no colour in the catalogue for %s)' % (
                name, ', '.join(g for g in common if not hair_c.get(g, {}).get('colour'))))
        elif common:
            slugs, extra = set(), []
            natural = {t[1]: t[0] for t in W.HAIR_COLOURS}
            for g in sorted(common, key=lambda g: (-hg[g], g)):
                c = W.hex_rgb(hair_c[g]['colour'])
                word = W.hair_word(c)
                own = _colour_entry(c, word, own_hc)
                near = min(W.HAIR_COLOURS, key=lambda t: W.colour_apart(W.hex_rgb(t[2]), c))
                if own in own_hc and word in natural and \
                        W.colour_apart(W.hex_rgb(near[2]), c) < W.colour_apart(_hex_of(own), c):
                    own = None   # a painting colour is nearer than the kind's own (the dark elves' dark black)
                if own in own_hc:
                    # The kind's own words for this colour (the impid's sandy blond).
                    if own not in extra:
                        extra.append(own)
                elif word in natural:
                    # Its nearest painting colour and its own word's (the game's dark blacks are nearest dark brown).
                    slugs.add(near[0])
                    slugs.add(natural[word])
                elif own not in extra:
                    extra.append(own)
            # The colour words the census read on the people themselves (the greys of age; a red the genes' base colours
            # don't show), for kinds with natural hair only: leaves, fungus and fur read as hair words too.
            seen_words = both(name, 'hairColour') if slugs else collections.Counter()
            wt = sum(seen_words.values())
            for word, n in seen_words.items():
                if word in natural and wt and n / wt >= LIST_FLOOR:
                    slugs.add(natural[word])
            slugs |= {e for e in own_hc if e in AGE_HAIR}
            k['hairColours'] = ';'.join([t[0] for t in W.HAIR_COLOURS if t[0] in slugs] + _unique_slugs(extra))
        if any(k[c] != v for c, v in before.items()):
            changed.append(name)
    with open(kinds_path, 'w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=cols, lineterminator='\n')
        w.writeheader()
        for r in rows:
            w.writerow(r)
    for line in kept:
        log('kept: ' + line)
    return changed


# ---------------------------------------------------------------- main

def build(collection=None, census=None, sheets=None, catalogue=CATALOGUE, kinds_path=KINDS, log=print):
    tables = {name: read_csv(table_path(name, catalogue)) for name in TABLES}
    gone = {}
    if collection:
        pool = MP.Pool(collection)
        looks = Looks.from_pool(pool)
        kinds = read_csv(kinds_path)
        genes_of = kind_genes(looks, kinds)
        fresh, items, infos = build_items(looks, kinds, genes_of)
        fresh['kindLooks'] = kind_rows(looks, kinds, genes_of, infos, items)
        for name in TABLES:
            tables[name], gone[name] = merge_kept(name, fresh[name], tables[name])
        missing = sorted(g for k in kinds for g in genes_of[k['kind']] if g not in looks.defs.get('gene', {}))
        if missing:
            log('Genes the kinds list that are not in the collection: ' + ', '.join(sorted(set(missing))))
    pawns = 0
    if census:
        if sheets is None:
            sheets = os.path.join(os.path.dirname(os.path.abspath(census)), 'looks-sheets', 'index.csv')
        pawns = fold(tables, census, sheets)
        undrawn = creatures_not_drawn(sheets, catalogue)
        if undrawn:
            log('Creatures of creatures.csv without a picture on the creature sheets (not in the game the census ran in, '
                'no kind to make them from, or not drawn): %d: %s%s' % (len(undrawn), ', '.join(undrawn[:40]),
                                                                        ' ...' if len(undrawn) > 40 else ''))
    for name, cols in TABLES.items():
        write_csv(table_path(name, catalogue), cols, tables[name])
    return tables, gone, pawns


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--collection', help="the player's collected mod defs (Data, Mods, mods.txt, ModsConfig.xml)")
    ap.add_argument('--census', help='looks-census.csv from the library folder')
    ap.add_argument('--sheets', help='looks-sheets/index.csv (default: beside the census)')
    ap.add_argument('--catalogue', default=CATALOGUE)
    ap.add_argument('--kinds', default=KINDS)
    ap.add_argument('--write-kinds', action='store_true',
                    help="also write kinds.csv's skins, hairColours, hair, beards and builds from the census")
    a = ap.parse_args(argv)
    if not a.collection and not a.census:
        ap.error('give --collection, --census or both')
    tables, gone, pawns = build(a.collection, a.census, a.sheets, a.catalogue, a.kinds)
    print(', '.join('%s %d' % (n, len(tables[n])) for n in TABLES))
    if a.census:
        print('census: %d people counted' % pawns)
        if a.write_kinds:
            changed = kinds_lists(tables, a.census, a.kinds)
            print("kinds.csv's lists written from the census: %d kinds changed" % len(changed))
    for n, g in gone.items():
        if g:
            print('No longer in the player\'s enabled mods (%s): %s' % (n, ', '.join('/'.join(k) for k in g)))
    return 0


if __name__ == '__main__':
    sys.exit(main())
