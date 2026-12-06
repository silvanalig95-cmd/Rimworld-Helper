"""Tests for the portrait catalogue's tools kept in this repository: the look defs (looks_to_defs.py), the catalogue
itself (catalogue_check.py, the words of catalogue_words.py) and the looks catalogue (looks_census.py: its words, what
each kind may have, the census folded in). The batch lists and their planners are kept in Rimfolk Studio since
24 November 2026, with their tests (docs/portrait-art/STUDIO-HANDOVER.md, section 0).

Run: python3 Tools/PortraitArt/test_portrait_catalogue.py   ("OK" at the end)
Everything is written into temporary folders; the repository is only read.
"""
import csv
import os
import shutil
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import catalogue_check  # noqa: E402
import catalogue_words as W  # noqa: E402
import looks_census as LC  # noqa: E402
import looks_to_defs  # noqa: E402


class Tmp(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp(prefix='portrait-test-')

    def tearDown(self):
        shutil.rmtree(self.dir, ignore_errors=True)


class LookDefs(Tmp):
    def test_well_formed_and_one_def_per_row(self):
        out = os.path.join(self.dir, 'PortraitLooks.xml')
        n = looks_to_defs.write(out_path=out)
        root = ET.parse(out).getroot()
        defs = root.findall('ColonyCouncil.PortraitLookDef')
        self.assertEqual(n, len(defs))
        names = [d.findtext('defName') for d in defs]
        self.assertEqual(len(names), len(set(names)))
        for d in defs:
            self.assertRegex(d.findtext('defName'), r'^Look_[A-Z][A-Za-z0-9]*$')
            self.assertIn(d.findtext('special'), ('true', 'false'))
            self.assertTrue(d.findtext('prompt'))
            self.assertTrue(any(d.find(f) is not None for f in ('traits', 'genes', 'hediffs', 'bodies')))

    def test_escapes(self):
        text = looks_to_defs.to_xml([{'word': 'test', 'label': 'a <b> & "c"', 'special': 'yes', 'traits': 'A:2;B',
                                      'genes': '', 'hediffs': '', 'bodies': '', 'prompt': 'x < y & z'}])
        root = ET.fromstring(text.encode('utf-8'))
        d = root.find('ColonyCouncil.PortraitLookDef')
        self.assertEqual(d.findtext('label'), 'a <b> & "c"')
        self.assertEqual([li.text for li in d.find('traits')], ['A:2', 'B'])
        self.assertEqual(d.findtext('defName'), 'Look_Test')

    def test_bad_word_refused(self):
        with self.assertRaises(ValueError):
            looks_to_defs.to_xml([{'word': 'Bad word', 'label': '', 'special': 'no', 'prompt': 'x'}])


class Catalogue(unittest.TestCase):
    def test_catalogue_is_clean(self):
        self.assertEqual(catalogue_check.check(), [])

    def test_age_bands(self):
        self.assertEqual(W.age_of(0.5, 0.5), 'baby')
        self.assertEqual(W.age_of(2, 2), 'toddler')
        self.assertEqual(W.age_of(15, 15), 'teen')
        self.assertEqual(W.age_of(35, 35), 'adult')
        self.assertEqual(W.age_of(35, 35, factor=2.0), 'young')
        self.assertEqual(W.age_of(25, 500, ageless=True), 'middle')
        self.assertEqual(W.age_of(25, 30, ageless=True), 'young')

    def test_roles_from_backstories(self):
        self.assertEqual(W.role_from_backstory('MilitaryChaplain10'), 'priest')
        self.assertEqual(W.role_from_backstory('GlitterworldSurgeon15'), 'doctor')
        self.assertEqual(W.role_from_backstory('ReconSniper89'), 'soldier')
        self.assertEqual(W.role_from_backstory('Herder33'), 'herder')


def el(text):
    return ET.fromstring(text)


def small_looks():
    """A small game of looks: two kinds of humans (plain, and one whose genes force nearly everything) and a race of its
    own, with the defs the rules read."""
    L = LC.Looks()
    defs = {
        'gene': [
            '<GeneDef><defName>Skin_A</defName><endogeneCategory>Melanin</endogeneCategory>'
            '<skinColorBase>(0.95, 0.85, 0.75)</skinColorBase><selectionWeight>3</selectionWeight></GeneDef>',
            '<GeneDef><defName>Skin_B</defName><endogeneCategory>Melanin</endogeneCategory>'
            '<skinColorBase>(0.3, 0.2, 0.15)</skinColorBase><selectionWeight>1</selectionWeight></GeneDef>',
            '<GeneDef><defName>Hair_Black</defName><label>black hair</label><endogeneCategory>HairColor</endogeneCategory>'
            '<hairColorOverride>(0.1, 0.1, 0.1)</hairColorOverride></GeneDef>',
            '<GeneDef><defName>Hair_Blond</defName><endogeneCategory>HairColor</endogeneCategory>'
            '<hairColorOverride>(0.9, 0.8, 0.5)</hairColorOverride><selectionWeightFactorDarkSkin>0</selectionWeightFactorDarkSkin></GeneDef>',
            '<GeneDef><defName>Hair_BaldOnly</defName><hairTagFilter><whitelist>true</whitelist><tags><li>Bald</li></tags>'
            '</hairTagFilter></GeneDef>',
            '<GeneDef><defName>Body_Thin</defName><bodyType>Thin</bodyType></GeneDef>',
            '<GeneDef><defName>Head_Wide</defName><forcedHeadTypes><li>Male_Wide</li><li>Female_Wide</li><li>Wide_Any</li></forcedHeadTypes></GeneDef>',
            '<GeneDef><defName>Tattoo_Hidden</defName><tattoosVisible>false</tattoosVisible></GeneDef>',
            '<GeneDef><defName>Skin_Green</defName><skinColorOverride>(0.2, 0.8, 0.2)</skinColorOverride></GeneDef>',
            '<GeneDef><defName>Eyes_Red</defName><label>red eyes</label><renderNodeProperties>'
            '<li Class="PawnRenderNodeProperties_Eye"><texPath>Things/Pawn/Humanlike/HeadAttachments/RedEyes</texPath></li>'
            '</renderNodeProperties></GeneDef>',
            '<GeneDef><defName>Voice_Low</defName><endogeneCategory>Voice</endogeneCategory></GeneDef>',
        ],
        'xenotype': [
            '<XenotypeDef><defName>Plain</defName></XenotypeDef>',
            '<XenotypeDef><defName>Odd</defName><genes><li>Hair_BaldOnly</li><li>Body_Thin</li><li>Head_Wide</li>'
            '<li>Tattoo_Hidden</li><li>Skin_Green</li><li>Eyes_Red</li><li>Hair_Black</li></genes></XenotypeDef>',
        ],
        'hair': [
            '<HairDef><defName>Afro</defName><label>afro</label><styleGender>Any</styleGender>'
            '<styleTags><li>Urban</li></styleTags><texPath>Things/Pawn/Humanlike/Hairs/Afro</texPath></HairDef>',
            '<HairDef><defName>Bald</defName><label>bald</label><styleGender>Any</styleGender>'
            '<styleTags><li>Bald</li></styleTags><noGraphic>true</noGraphic></HairDef>',
            '<HairDef><defName>Elegant</defName><label>elegant</label><styleGender>Female</styleGender>'
            '<styleTags><li>Urban</li></styleTags><texPath>Things/Pawn/Humanlike/Hairs/Elegant</texPath></HairDef>',
            '<HairDef><defName>FlowerCrown</defName><label>flower crown</label><styleGender>Any</styleGender>'
            '<styleTags><li>Shaved</li></styleTags><requiredGene>Hair_Special</requiredGene>'
            '<texPath>Things/Pawn/Humanlike/Hairs/FlowerCrown</texPath></HairDef>',
        ],
        'beard': [
            '<BeardDef><defName>NoBeard</defName><label>no beard</label><noGraphic>true</noGraphic>'
            '<styleTags><li>NoBeard</li></styleTags></BeardDef>',
            '<BeardDef><defName>BeardFull</defName><label>full</label><styleGender>Male</styleGender>'
            '<styleTags><li>BeardRural</li></styleTags><texPath>Things/Pawn/Humanlike/Beards/BeardFull</texPath></BeardDef>',
            '<BeardDef><defName>Moustache</defName><label>moustache</label><styleGender>Male</styleGender>'
            '<styleTags><li>MoustacheOnly</li><li>BeardRural</li></styleTags>'
            '<texPath>Things/Pawn/Humanlike/Beards/Moustache</texPath></BeardDef>',
        ],
        'tattoo': [
            '<TattooDef><defName>NoTattoo_Face</defName><label>none</label><tattooType>Face</tattooType>'
            '<noGraphic>true</noGraphic><styleTags><li>NoTattoo</li></styleTags></TattooDef>',
            '<TattooDef><defName>NoTattoo_Body</defName><label>none</label><tattooType>Body</tattooType>'
            '<noGraphic>true</noGraphic><styleTags><li>NoTattoo</li></styleTags></TattooDef>',
            '<TattooDef><defName>FaceInk</defName><label>ink lines</label><tattooType>Face</tattooType>'
            '<category>Tribal</category></TattooDef>',
        ],
        'head': [
            '<HeadTypeDef><defName>Male_Average</defName><gender>Male</gender><graphicPath>Heads/Male/Male_Average</graphicPath></HeadTypeDef>',
            '<HeadTypeDef><defName>Female_Average</defName><gender>Female</gender></HeadTypeDef>',
            '<HeadTypeDef><defName>Male_Wide</defName><gender>Male</gender><selectionWeight>0.5</selectionWeight></HeadTypeDef>',
            '<HeadTypeDef><defName>Female_Wide</defName><gender>Female</gender></HeadTypeDef>',
            '<HeadTypeDef><defName>Skull</defName><randomChosen>false</randomChosen></HeadTypeDef>',
            # A head for either sex, as the game writes it (gender None), forced by a gene: the waster's gaunt head.
            '<HeadTypeDef><defName>Wide_Any</defName><gender>None</gender><randomChosen>false</randomChosen></HeadTypeDef>',
        ],
        'body': ['<BodyTypeDef><defName>Male</defName></BodyTypeDef>', '<BodyTypeDef><defName>Female</defName></BodyTypeDef>',
                 '<BodyTypeDef><defName>Thin</defName></BodyTypeDef>', '<BodyTypeDef><defName>Hulk</defName></BodyTypeDef>'],
        'backstory': [
            '<BackstoryDef><defName>A1</defName><slot>Adulthood</slot><bodyTypeMale>Hulk</bodyTypeMale></BackstoryDef>',
            '<BackstoryDef><defName>A2</defName><slot>Adulthood</slot></BackstoryDef>',
            '<BackstoryDef><defName>A3</defName><slot>Adulthood</slot><shuffleable>false</shuffleable>'
            '<bodyTypeGlobal>Thin</bodyTypeGlobal></BackstoryDef>',
            '<BackstoryDef><defName>C1</defName><slot>Childhood</slot><bodyTypeGlobal>Thin</bodyTypeGlobal></BackstoryDef>',
        ],
    }
    i = 0
    for kind, xs in defs.items():
        for x in xs:
            e = el(x)
            name = e.findtext('defName')
            L.defs[kind][name] = ('ludeon.rimworld', e)
            L.order[(kind, name)] = i
            i += 1
    kinds = [{'kind': 'Plain', 'race': 'Human', 'sexes': 'male;female'},
             {'kind': 'Odd', 'race': 'Human', 'sexes': 'male;female'},
             {'kind': 'Kurin', 'race': 'Kurin', 'sexes': 'female'}]
    return L, kinds


class LooksWords(unittest.TestCase):
    """The record's words, ported from PortraitLibraryMath (Tools/Tests/LooksCensusTests.cs checks every row of the
    tables against the game's own), and the first wordings."""

    def test_tokens_as_the_game_splits_them(self):
        self.assertEqual(LC.game_tokens('VRE_LongBraidedHair', 'Things/Pawn/Humanlike/Hairs/Afro2', '', None),
                         ['vre', 'long', 'braided', 'hair', 'things', 'pawn', 'humanlike', 'hairs', 'afro'])
        self.assertEqual(LC.game_tokens('ABCDef'), ['abcdef'])

    def test_hair_words(self):
        self.assertEqual(LC.hair_from_words(LC.game_tokens('Mohawk')), 'short')
        self.assertEqual(LC.hair_from_words(LC.game_tokens('LongBraids')), 'braids')
        self.assertEqual(LC.hair_from_words(LC.game_tokens('Ponytail')), 'tied')
        self.assertIsNone(LC.hair_from_words(LC.game_tokens('Elegant', 'elegant')))
        self.assertEqual(LC.hair_from_words(LC.game_tokens('Balding')), 'short')   # hair left at the sides

    def test_hair_from_the_def(self):
        """PortraitLibraryMath.HairFromDef with the player's real defs: the tags never make a hair bald."""
        vre = ['Shaved', 'Urban', 'Punk', 'Rural', 'Tribal', 'Soldier', 'HairShort']   # the game's Shaved tags, copied
        # Vanilla Races Expanded's gene hairs: a flower crown, a fungoid cap, a highmate's hair; their texture tells.
        self.assertIsNone(LC.hair_from_def('VRE_FoliageHairEve', 'eve', 'Things/Pawn/Humanlike/Hairs/Eve',
                                           ['VRE_FoliageHair'] + vre))
        self.assertIsNone(LC.hair_from_def('VRE_Hair_Morels', 'morels', 'Things/Pawn/Hairstyles/Morels',
                                           ['VRE_FungoidHairs'] + vre))
        self.assertIsNone(LC.hair_from_def('VRE_HighmateHairAngela', 'angela', 'Things/Pawn/Humanlike/Hairs/Angela',
                                           ['VRE_HighmateHair'] + vre))
        self.assertEqual(LC.hair_from_def('VRE_FoliageHairPixie', 'pixie', 'Things/Pawn/Humanlike/Hairs/Pixie',
                                          ['VRE_FoliageHair'] + vre), 'short')
        self.assertIsNone(LC.hair_from_def('VHE_Frida', 'frida', 'Things/Pawn/Humanlike/Viking/Frida',
                                           ['Tribal', 'Shaved', 'Medieval']))
        # The game's Elder and Scatman: balding, hair at the sides.
        self.assertEqual(LC.hair_from_def('Elder', 'elder', 'Things/Pawn/Humanlike/Hairs/Elder',
                                          ['Tribal', 'HairShort', 'Balding']), 'short')
        self.assertEqual(LC.hair_from_def('Scatman', 'scatman', 'Things/Pawn/Humanlike/Hairs/Scat', ['Soldier', 'Balding']),
                         'short')
        # The truly hairless stay bald, by their own words.
        self.assertEqual(LC.hair_from_def('Shaved', 'shaved', 'Things/Pawn/Humanlike/Hairs/Shaved', vre), 'bald')
        self.assertEqual(LC.hair_from_def('PatchyShave', 'patchy shave', 'Things/Pawn/Humanlike/Hairs/PatchyShave',
                                          ['Cultist']), 'bald')
        self.assertEqual(LC.hair_from_def('Bald', 'bald', '', ['Bald', 'HairShort']), 'bald')
        # Other tags still count with the words (left as they were: the game's Bob reads short from its Soldier tag).
        self.assertEqual(LC.hair_from_def('Wavy', 'wavy', 'Things/Pawn/Humanlike/Hairs/Wavy', ['Urban', 'HairLong']), 'long')
        # Worded by its picture where the words and the picture disagree (the Studio's point 2 of 6 December 2026): the
        # game's Cute is two buns on top, Layered to the jaw, Frozen short and piled up.
        self.assertEqual(LC.hair_from_def('Cute', 'cute', 'Things/Pawn/Humanlike/Hairs/Cute', ['Urban', 'HairLong']), 'bun')
        self.assertEqual(LC.hair_from_def('Layered', 'layered short', 'Hairs/Layered', ['HairShort']), 'medium')
        self.assertEqual(LC.hair_from_def('Frozen', 'frozen', 'Things/Pawn/Humanlike/Hairs/Frozen', ['HairLong']), 'short')
        self.assertEqual(W.hair_style_of('Anne'), 'bun')
        self.assertEqual(LC.hair_from_def('Bob', 'bob', 'Things/Pawn/Humanlike/Hairs/Bob', ['Soldier']), 'short')

    def test_beard_and_build_words(self):
        self.assertEqual(LC.beard_from_words(LC.game_tokens('Moustache', 'moustache'), False), 'moustache')
        # The texture's folder Beards/ and a Beard in the name say nothing of the shape: the player's real moustaches.
        self.assertEqual(LC.beard_from_def('Moustache', 'moustache', 'Things/Pawn/Humanlike/Beards/BeardMoustache',
                                           ['BeardUrban', 'MoustacheOnly'], False), 'moustache')
        self.assertEqual(LC.beard_from_def('Machete', 'machete', 'Things/Pawn/Humanlike/Beards/BeardMachete',
                                           ['BeardPunk', 'MoustacheOnly'], False), 'moustache')
        self.assertEqual(LC.beard_from_def('FurskinCurlyMoustache', 'curly moustache',
                                           'Things/Pawn/Humanlike/Beards/BeardFurskinCurlyMoustache', ['Furskin'], False),
                         'moustache')
        self.assertEqual(LC.beard_from_def('BeardFurskinMoustache', 'long stache',
                                           'Things/Pawn/Humanlike/Beards/BeardFurskinMoustache', ['Furskin'], False),
                         'moustache')
        self.assertEqual(LC.beard_from_def('StacheAndChops', 'stache and chops', 'Things/Pawn/Humanlike/Beards/BeardDwalin',
                                           ['BeardTribal', 'BeardLong'], False), 'full')
        self.assertEqual(LC.beard_from_def('Full', 'full', 'Things/Pawn/Humanlike/Beards/BeardFull', ['BeardUrban'], False),
                         'full')
        self.assertEqual(LC.beard_from_words(LC.game_tokens('Stubble'), False), 'stubble')
        self.assertEqual(LC.beard_from_words(LC.game_tokens('Goatee'), False), 'short')
        self.assertEqual(LC.beard_from_words(LC.game_tokens('BeardFull'), True), 'none')
        self.assertEqual([LC.build_from_words(LC.game_tokens(b)) for b in ('Thin', 'Fat', 'Hulk', 'Female')],
                         ['slim', 'heavy', 'broad', 'average'])

    def test_first_wordings(self):
        self.assertEqual(LC.hair_looks('Afro', 'afro', 'Things/Pawn/Humanlike/Hairs/Afro', ['Urban'], 'short'), 'short hair, an afro')
        self.assertEqual(LC.hair_looks('Elegant', 'elegant', '', [], None), 'hair (its length from its picture)')
        self.assertEqual(LC.beard_looks('Moustache', 'moustache', ['MoustacheOnly'], 'Rural', 'moustache'), 'a moustache')
        self.assertEqual(LC.beard_looks('NoBeard', 'no beard', ['NoBeard'], '', 'none'), 'clean-shaven')
        self.assertEqual(LC.tattoo_looks('ink lines', 'face', 'Tribal', False), 'a face tattoo: ink lines (tribal style)')
        self.assertEqual(LC.tattoo_looks('none', 'body', '', True), 'no body tattoo')
        self.assertEqual(LC.head_word('Male_AverageWide_Normal', 'ludeon.rimworld', []), 'wide')
        self.assertEqual(LC.head_word('Skull', 'ludeon.rimworld.anomaly', []), 'unusual')
        self.assertEqual(LC.head_word('Fox_Male', 'some.mod', ['Fox_Head']), 'unusual')
        self.assertEqual(LC.head_looks('Male_Gaunt', 'Heads/Male/Male_Gaunt', []), "a man's head, gaunt")
        self.assertEqual(LC.face_looks('EyeInverted', 'eyes'), 'dark eyes with light pupils')
        self.assertEqual(LC.face_looks('BrowWide', 'brows'), 'wide brows')
        self.assertEqual(LC.face_looks('SkinFreckles', 'face mark'), 'freckles')
        self.assertEqual(LC.face_looks('LidFlashy', 'lids'), 'lids (LidFlashy)')


# Hair colours at the edges of the words, each with its word: the same list stands in Tools/Tests/LooksCensusTests.cs
# (HairColourEdges), so catalogue_words.hair_word and the game's PortraitFolderMath.HairWord give the same word for each.
HAIR_COLOUR_EDGES = [
    ('#bf5656', 'red'),          # the game's bright red gene (Hair_BrightRed: a true red hue, saturation 0.55)
    ('#db1d1d', 'red'),          # Alpha Genes' deep red
    ('#bd6f39', 'red'),          # Vanilla Races Expanded's Gauranlen hair (a strong ginger, 24.5 degrees, 0.70)
    ('#a8481e', 'red'),          # a strong copper red
    ('#c05070', 'red'),          # a deep pinkish red (343 degrees, 0.58)
    ('#84532f', 'brown'),        # the game's reddish brown (Hair_ReddishBrown: 25.4 degrees)
    ('#996040', 'light brown'),  # an auburn brown of 0.58 at 22 degrees
    ('#8c4a3a', 'brown'),        # an auburn of 0.59 at 12 degrees
    ('#824c4e', 'brown'),        # Alpha Genes' ocular hair, a muted rose brown (0.42)
    ('#8c5d5a', 'brown'),        # a fungoid's rose taupe (0.36)
    ('#f48f76', 'blond'),        # a fungoid's salmon (12 degrees, pale)
    ('#594030', 'brown'),        # a plain brown
    ('#e373ff', 'purple'),       # the game's light purple
    ('#bf5695', 'pink'),         # the game's pink gene
    ('#48c928', 'green'),        # the game's light green gene (Hair_LightGreen, 108 degrees)
    ('#698e5b', 'green'),        # Alpha Genes' pale green, a muted sage (0.36)
    ('#bd8531', 'orange'),       # the game's orange gene (Hair_LightOrange: 36 degrees, 0.74)
    ('#ea9b0f', 'orange'),       # Alpha Genes' deep orange
    ('#c19255', 'light brown'),  # a sandy blonde (34 degrees, 0.56)
    ('#f4b459', 'blond'),        # a pale orange, as light as a strawberry blond (0.64)
    ('#fde968', 'blond'),        # Alpha Genes' golden (52 degrees)
    ('#6b3d10', 'brown'),        # a dark, strong brown (30 degrees, 0.85, too dark for orange)
]


class HairColourWords(unittest.TestCase):
    """catalogue_words.hair_word, the game's PortraitFolderMath.HairWord line for line."""

    def test_edges(self):
        for hx, word in HAIR_COLOUR_EDGES:
            self.assertEqual(W.hair_word(W.hex_rgb(hx)), word, hx)

    def test_the_tables(self):
        rows = LC.read_csv(LC.table_path('hairColours'))
        self.assertTrue(rows)
        for r in rows:
            if r['colour']:
                self.assertEqual(r['word'], W.hair_word(W.hex_rgb(r['colour'])), r['defName'])
        self.assertEqual({r['defName']: r['word'] for r in rows}['Hair_BrightRed'], 'red')

    def test_style_words_by_name(self):
        # save_census.py counts the save's hairs and beards by their def names alone.
        self.assertEqual(W.beard_of('BeardFurskinMoustache'), 'moustache')
        self.assertEqual(W.beard_of('FurskinCurlyMoustache'), 'moustache')
        self.assertEqual(W.beard_of('StacheAndChops'), 'full')
        self.assertEqual(W.hair_style_of('Balding'), 'short')
        self.assertEqual(W.hair_style_of('Shaved'), 'bald')


class LooksKinds(Tmp):
    """kindLooks: what each kind and sex may have, by the game's def rules."""

    def setUp(self):
        super().setUp()
        self.looks, self.kinds = small_looks()
        self.genes_of = LC.kind_genes(self.looks, self.kinds)
        self.tables, self.items, self.infos = LC.build_items(self.looks, self.kinds, self.genes_of)
        self.rows = {(r['kind'], r['sex'], r['what']): r for r in
                     LC.kind_rows(self.looks, self.kinds, self.genes_of, self.infos, self.items)}

    def test_every_kind_sex_and_look(self):
        self.assertEqual(len(self.rows), (2 + 2 + 1) * len(LC.WHATS))
        self.assertNotIn(('Kurin', 'male', 'hair'), self.rows)
        self.assertEqual(self.genes_of['Kurin'], [])

    def test_hair(self):
        plain = self.rows[('Plain', 'male', 'hair')]
        self.assertEqual((plain['may'], plain['mayCount']), ('*', '3'))   # not the gene's flower crown
        odd = self.rows[('Odd', 'male', 'hair')]
        self.assertEqual(odd['may'], 'Bald=1')
        self.assertIn('Hair_BaldOnly', odd['rule'])

    def test_beards_and_tattoos(self):
        self.assertEqual(self.rows[('Plain', 'female', 'beard')]['may'], 'NoBeard=1')
        self.assertEqual(self.rows[('Plain', 'male', 'beard')]['may'], '*')
        self.assertEqual(self.rows[('Odd', 'male', 'faceTattoo')]['may'], 'NoTattoo_Face=1')
        self.assertEqual(self.rows[('Plain', 'male', 'faceTattoo')]['mayCount'], '2')
        self.assertEqual(self.rows[('Plain', 'male', 'bodyTattoo')]['mayCount'], '1')

    def test_heads_and_bodies(self):
        plain = self.rows[('Plain', 'male', 'head')]
        self.assertEqual((plain['may'], plain['mayCount']), ('*', '2'))   # the men's heads; not the skull
        # A forced head for either sex (gender None) is a head for both (the Studio's point 4 of 6 December 2026).
        self.assertEqual(self.rows[('Odd', 'female', 'head')]['may'], 'Female_Wide=0.5;Wide_Any=0.5')
        self.assertEqual(self.rows[('Odd', 'male', 'head')]['may'], 'Wide_Any=0.667;Male_Wide=0.333')
        self.assertEqual(self.rows[('Odd', 'male', 'body')]['may'], 'Thin=1')
        # The shuffled adult backstories: one gives a man a hulk's body, one his own; the unshuffled one doesn't count.
        self.assertEqual(self.rows[('Plain', 'male', 'body')]['may'], 'Hulk=0.5;Male=0.5')
        self.assertEqual(self.rows[('Plain', 'female', 'body')]['may'], 'Female=1')

    def test_colours_and_eyes(self):
        self.assertEqual(self.rows[('Plain', 'male', 'hairColour')]['may'], '*')
        self.assertEqual(self.rows[('Plain', 'male', 'hairColour')]['mayCount'], '2')
        self.assertEqual(self.rows[('Odd', 'male', 'hairColour')]['may'], 'Hair_Black=1')
        self.assertEqual(self.rows[('Plain', 'male', 'skinColour')]['mayCount'], '2')
        self.assertEqual(self.rows[('Odd', 'male', 'skinColour')]['may'], 'Skin_Green=1')
        self.assertEqual(self.rows[('Odd', 'female', 'eyes')]['may'], 'Eyes_Red=1')
        self.assertEqual(self.rows[('Plain', 'female', 'eyes')]['may'], 'natural=1')

    def test_def_tables(self):
        hairs = {r['defName']: r for r in self.tables['hairs']}
        self.assertEqual((hairs['Afro']['word'], hairs['Afro']['wordFrom']), ('short', 'words'))
        self.assertEqual((hairs['Elegant']['word'], hairs['Elegant']['wordFrom']), ('', 'texture'))
        # A gene's flower crown tagged Shaved so every culture allows it: not bald, its texture tells.
        self.assertEqual((hairs['FlowerCrown']['word'], hairs['FlowerCrown']['wordFrom']), ('', 'texture'))
        self.assertIn('flowers', hairs['FlowerCrown']['looks'])
        beards = {r['defName']: r for r in self.tables['beards']}
        self.assertEqual((beards['Moustache']['word'], beards['Moustache']['wordFrom'], beards['Moustache']['looks']),
                         ('moustache', 'words', 'a moustache'))
        self.assertEqual(beards['NoBeard']['noGraphic'], 'yes')
        genes = {r['defName']: r for r in self.tables['lookGenes']}
        self.assertNotIn('Voice_Low', genes)
        self.assertEqual(genes['Eyes_Red']['part'], 'eyes')
        self.assertEqual(genes['Tattoo_Hidden']['forbids'], 'tattoos (not drawn)')
        self.assertEqual(genes['Head_Wide']['kinds'], 'Odd')
        skins = {r['defName']: r for r in self.tables['skinColours']}
        self.assertEqual((skins['Skin_Green']['source'], skins['Skin_Green']['word']), ('override', 'green'))
        self.assertEqual(skins['Skin_A']['source'], 'melanin')
        hair = {r['defName']: r for r in self.tables['hairColours']}
        self.assertEqual((hair['Hair_Black']['colour'], hair['Hair_Black']['word']), ('#1a1a1a', 'black'))
        self.assertEqual(hair['Hair_Blond']['darkSkinFactor'], '0')
        self.assertEqual({r['defName'] for r in self.tables['eyeColours']}, {'Eyes_Red'})
        self.assertEqual({r['defName']: r['forcedBy'] for r in self.tables['heads']}['Male_Wide'], 'Head_Wide')

    def write_census(self):
        census = os.path.join(self.dir, 'looks-census.csv')
        lines = ['kind,race,sex,what,value,count,of', '*,,,run,"2026-12-05 10:00; RimWorld 1.6, 200 a kind",6,7',
                 'Plain,Human,male,pawns,,4,4', 'Plain,Human,male,hair,Afro,3,4', 'Plain,Human,male,hair,Bald,1,4',
                 'Plain,Human,male,hairGene,Hair_Black,4,4', 'Plain,Human,male,hairColour,black,4,4',
                 'Plain,Human,male,skinGene,Skin_A,4,4', 'Plain,Human,male,skinOverride,none,4,4',
                 'Odd,Human,male,pawns,,2,2', 'Odd,Human,male,hair,Bald,2,2', 'Odd,Human,male,skinGene,none,2,2',
                 'Odd,Human,male,skinOverride,Skin_Green,2,2', 'Odd,Human,male,skinColour,green,2,2',
                 'Odd,Human,,failed,,1,1']
        with open(census, 'w', encoding='utf-8-sig', newline='') as f:
            f.write('\r\n'.join(lines) + '\r\n')   # as the game writes it: a byte-order mark and CRLF
        os.makedirs(os.path.join(self.dir, 'looks-sheets'))
        with open(os.path.join(self.dir, 'looks-sheets', 'index.csv'), 'w', encoding='utf-8-sig', newline='') as f:
            f.write('sheet,cell,what,defName,mod,label,word,measured,texture\r\n'
                    'hair-01.png,1,hair,Afro,ludeon.rimworld,afro,short,short,found\r\n'
                    'hair-01.png,2,hair,Elegant,ludeon.rimworld,"elegant, long",long,long,found\r\n')
        return census

    BODY_INDEX = (
        'sheet,cell,what,defName,mod,label,word,measured,texture,sex,stage,skin,skinColour,build,bodyType,head,hair,'
        'hairColour,scale\r\n'
        'hair-01.png,1,hair,Afro,ludeon.rimworld,afro,short,short,found,,,,,,,,,,\r\n'
        'hair-01.png,2,hair,Elegant,ludeon.rimworld,"elegant, long",long,long,found,,,,,,,,,,\r\n'
        'body-01.png,1,body,Afro,ludeon.rimworld,baseliner,,,drawn,male,,light,#e0c8a8,thin,Thin,Male_AverageNormal,'
        'Mohawk,brown,85\r\n'
        'body-01.png,2,body,Elegant,ludeon.rimworld,baseliner,,,error,male,,dark,#5a3a28,fat,Fat,Male_AverageWide,'
        'Afro,black,\r\n'
        'creature-01.png,1,creature,Cat,ludeon.rimworld,cat,,,drawn,any,baby,,,,,,,,64\r\n'
        'creature-01.png,1,creature,Cat,ludeon.rimworld,cat,,,drawn,any,adult,,,,,,,,64\r\n'
        'creature-01.png,2,creature,Bear_Grizzly,ludeon.rimworld,grizzly bear,,,error,any,adult,,,,,,,,\r\n'
        ',0,creature,Hare,some.mod,hare,,,nokind,,,,,,,,,,\r\n')

    def test_census_with_bodies_and_creatures(self):
        """An index with the whole bodies' and creatures' lines (and their columns) folds as one with the items alone:
        a body line named as a hair, or a creature, never fills the hairs' table."""
        census = self.write_census()
        index = os.path.join(self.dir, 'looks-sheets', 'index.csv')
        with open(index, 'w', encoding='utf-8-sig', newline='') as f:
            f.write(self.BODY_INDEX)
        tables = dict(self.tables)
        tables['kindLooks'] = list(self.rows.values())
        self.assertEqual(LC.fold(tables, census, index), 6)
        hairs = {r['defName']: r for r in tables['hairs']}
        self.assertEqual((hairs['Afro']['sheet'], hairs['Elegant']['sheet']), ('hair-01.png#1', 'hair-01.png#2'))
        self.assertEqual((hairs['Elegant']['word'], hairs['Elegant']['measured']), ('long', 'long'))
        self.assertEqual(set(w for w, _ in LC.read_index(index)), {'hair'})
        # The catalogue's creatures without a picture: not in that game, no kind, or not drawn; the cat drawn.
        cat = os.path.join(self.dir, 'catalogue')
        os.makedirs(cat)
        with open(os.path.join(cat, 'creatures.csv'), 'w', encoding='utf-8', newline='') as f:
            f.write('creature,label,mod\nCat,cat,ludeon.rimworld\nBear_Grizzly,grizzly bear,ludeon.rimworld\n'
                    'Hare,hare,some.mod\nDevDesigner_AncientDeer,ancient deer,devdesigner.elves.continued\n')
        self.assertEqual(LC.creatures_not_drawn(index, cat), ['Bear_Grizzly', 'Hare', 'DevDesigner_AncientDeer'])
        self.assertEqual(LC.creatures_not_drawn(None, cat), [])
        self.assertEqual(LC.creatures_not_drawn(index, os.path.join(self.dir, 'nowhere')), [])

    def test_census_without_creature_sheets_names_none(self):
        """A census from before the creature sheets draws no creature: nothing is named missing."""
        self.write_census()
        cat = os.path.join(self.dir, 'catalogue')
        os.makedirs(cat)
        with open(os.path.join(cat, 'creatures.csv'), 'w', encoding='utf-8', newline='') as f:
            f.write('creature,label,mod\nCat,cat,ludeon.rimworld\n')
        self.assertEqual(LC.creatures_not_drawn(os.path.join(self.dir, 'looks-sheets', 'index.csv'), cat), [])

    def test_census_folded_in(self):
        tables = dict(self.tables)
        tables['kindLooks'] = list(self.rows.values())
        n = LC.fold(tables, self.write_census(), os.path.join(self.dir, 'looks-sheets', 'index.csv'))
        self.assertEqual(n, 6)
        hairs = {r['defName']: r for r in tables['hairs']}
        self.assertEqual((hairs['Afro']['seen'], hairs['Afro']['seenKinds'], hairs['Afro']['sheet']), ('3', 'Plain=3', 'hair-01.png#1'))
        self.assertEqual((hairs['Bald']['seen'], hairs['Bald']['seenKinds']), ('3', 'Odd=2;Plain=1'))
        self.assertEqual((hairs['Elegant']['word'], hairs['Elegant']['measured']), ('long', 'long'))   # measured by the census
        self.assertEqual(hairs['FlowerCrown']['seen'], '0')
        k = self.rows
        self.assertEqual((k[('Plain', 'male', 'hair')]['seen'], k[('Plain', 'male', 'hair')]['pawns']), ('Afro=0.75;Bald=0.25', '4'))
        self.assertEqual(k[('Plain', 'male', 'hairColour')]['seen'], 'Hair_Black=1')
        self.assertEqual(k[('Plain', 'male', 'hairColour')]['seenWords'], 'black=1')
        self.assertEqual(k[('Plain', 'male', 'skinColour')]['seen'], 'Skin_A=1')
        self.assertEqual(k[('Odd', 'male', 'skinColour')]['seen'], 'Skin_Green=1')   # the colour over the skin, not its melanin
        self.assertEqual(k[('Plain', 'female', 'hair')]['pawns'], '')   # not counted
        self.assertEqual({r['defName']: r['seen'] for r in tables['skinColours']}['Skin_Green'], '2')

    def test_may_takes_in_what_the_census_saw(self):
        import collections
        tables = dict(self.tables)
        hair = {'kind': 'Plain', 'sex': 'male', 'what': 'hair', 'may': '*', 'mayCount': '3', 'rule': 'every hair'}
        # FlowerCrown needs a gene Plain lacks, yet the census saw it on a few: taken in at its share, the rest written out.
        LC.take_in_seen(tables, hair, collections.Counter({'Afro': 8, 'FlowerCrown': 2, 'Viviana': 1}))
        may = dict(kv.split('=') for kv in hair['may'].split(';'))
        self.assertIn('FlowerCrown', may)
        self.assertIn('Afro', may)
        self.assertEqual(hair['mayCount'], str(len(may)))
        self.assertIn('what the census saw besides (FlowerCrown)', hair['rule'])
        self.assertIn('not in the catalogue: Viviana', hair['rule'])   # newer than the player's collected mods
        # Everyone has what the rules don't give (a patch adds the gene): the may is what was seen.
        head = {'kind': 'Plain', 'sex': 'male', 'what': 'head', 'may': '*', 'mayCount': '2', 'rule': 'random heads'}
        LC.take_in_seen(tables, head, collections.Counter({'Skull': 10}))
        self.assertEqual(head['may'], 'Skull=1')
        self.assertIn('the census saw only these', head['rule'])
        # Tattoos a gene hides are given but not drawn: nothing taken in.
        tat = {'kind': 'Odd', 'sex': 'male', 'what': 'faceTattoo', 'may': 'NoTattoo_Face=1', 'mayCount': '1',
               'rule': 'a gene hides tattoos'}
        LC.take_in_seen(tables, tat, collections.Counter({'NoTattoo_Face': 5, 'Face_A': 5}))
        self.assertEqual(tat['may'], 'NoTattoo_Face=1')
        # Already within the may: unchanged.
        same = {'kind': 'Plain', 'sex': 'male', 'what': 'hair', 'may': '*', 'mayCount': '3', 'rule': 'every hair'}
        LC.take_in_seen(tables, same, collections.Counter({'Afro': 3}))
        self.assertEqual((same['may'], same['rule']), ('*', 'every hair'))

    def test_kinds_lists_from_the_census(self):
        tables = dict(self.tables)
        tables['kindLooks'] = list(self.rows.values())
        census = self.write_census()
        with open(census, 'a', encoding='utf-8', newline='') as f:
            f.write('Plain,Human,male,beard,NoBeard,1,4\r\nPlain,Human,male,beard,Moustache,3,4\r\n'
                    'Plain,Human,male,body,Male,3,4\r\nPlain,Human,male,body,Hulk,1,4\r\n')
        kinds = os.path.join(self.dir, 'kinds.csv')
        with open(kinds, 'w', encoding='utf-8', newline='') as f:
            f.write('kind,race,skins,hairColours,hair,beards,builds,notes\n'
                    'Plain,Human,human,black;red,short=1,none=1,average=1,kept\n'
                    'Odd,Human,green=#35c835=green skin,none,bald,none,slim,\n'
                    'Kurin,Kurin,furwhite=#f0f0f0=white fur,white,long=1,none,slim,not counted\n')
        changed = LC.kinds_lists(tables, census, kinds, log=lambda *_: None)
        rows = {r['kind']: r for r in csv.DictReader(open(kinds, encoding='utf-8'))}
        plain = rows['Plain']
        self.assertEqual(plain['hair'], 'short=0.75;bald=0.25')    # Afro 3, Bald 1, by their words
        self.assertEqual(plain['beards'], 'moustache=0.75;none=0.25')
        self.assertEqual(plain['builds'], 'average=0.75;broad=0.25')
        self.assertEqual(plain['hairColours'], 'black')            # what the census saw, in the planner's words
        self.assertEqual(plain['skins'], 'human')                  # a random melanin gene
        self.assertEqual(plain['notes'], 'kept')
        odd = rows['Odd']
        self.assertEqual(odd['skins'], 'green=#35c835=green skin')  # its own words for the colour over its skin
        self.assertEqual((odd['hair'], odd['hairColours']), ('bald=1', 'none'))
        self.assertEqual(rows['Kurin']['hair'], 'long=1')          # the census didn't reach it: kept
        self.assertEqual(sorted(changed), ['Odd', 'Plain'])

    def test_rebuilt_rows_keep_the_census_and_the_hand(self):
        old = [{'defName': 'Afro', 'looks': 'a round afro, picked out', 'wordedFrom': 'picture', 'seen': '3', 'sheet': 'hair-01.png#1',
                'notes': 'checked'},
               {'defName': 'Elegant', 'looks': 'old words', 'wordedFrom': 'name', 'measured': 'long', 'word': 'long'},
               {'defName': 'Gone', 'looks': 'x', 'wordedFrom': 'hand'}]
        rows, gone = LC.merge_kept('hairs', self.tables['hairs'], old)
        rows = {r['defName']: r for r in rows}
        self.assertEqual((rows['Afro']['looks'], rows['Afro']['wordedFrom'], rows['Afro']['seen'], rows['Afro']['notes']),
                         ('a round afro, picked out', 'picture', '3', 'checked'))
        self.assertEqual(rows['Afro']['sheet'], 'hair-01.png#1')
        self.assertEqual(rows['Elegant']['looks'], 'hair (its length from its picture)')   # worded here: worded again
        self.assertEqual((rows['Elegant']['word'], rows['Elegant']['measured']), ('long', 'long'))
        self.assertEqual(gone, [('Gone',)])

    def test_rebuilt_heads_keep_their_words_from_the_pictures(self):
        # The heads were worded from the census's sheets on 6 December 2026: a rebuild from the collection keeps them.
        old = [{'defName': 'Male_Wide', 'looks': 'a head of average width with a broad, squarish jaw',
                'wordedFrom': 'picture', 'sheet': 'head-01.png#5', 'seen': '7'},
               {'defName': 'Female_Wide', 'looks': 'old words', 'wordedFrom': 'name'}]
        rows, gone = LC.merge_kept('heads', self.tables['heads'], old)
        rows = {r['defName']: r for r in rows}
        self.assertEqual((rows['Male_Wide']['looks'], rows['Male_Wide']['wordedFrom'], rows['Male_Wide']['sheet'],
                          rows['Male_Wide']['seen']),
                         ('a head of average width with a broad, squarish jaw', 'picture', 'head-01.png#5', '7'))
        fresh = {r['defName']: r for r in self.tables['heads']}
        self.assertEqual((rows['Female_Wide']['looks'], rows['Female_Wide']['wordedFrom']),
                         (fresh['Female_Wide']['looks'], 'name'))   # worded here: worded again
        self.assertEqual(rows['Male_Wide']['forcedBy'], fresh['Male_Wide']['forcedBy'])   # the def columns rebuilt
        self.assertEqual(gone, [])

    def test_build_writes_every_table(self):
        cat = os.path.join(self.dir, 'catalogue')
        os.makedirs(cat)
        tables = dict(self.tables)
        tables['kindLooks'] = list(self.rows.values())
        for name, cols in LC.TABLES.items():
            LC.write_csv(LC.table_path(name, cat), cols, tables[name])
        out, gone, pawns = LC.build(census=self.write_census(), catalogue=cat, log=lambda s: None)
        self.assertEqual(pawns, 6)
        for name, cols in LC.TABLES.items():
            with open(LC.table_path(name, cat), encoding='utf-8', newline='') as f:
                text = f.read()
            self.assertTrue(text.startswith(','.join(cols) + '\n'), name)
            self.assertNotIn('\r', text)
        self.assertEqual({r['defName']: r['sheet'] for r in LC.read_csv(LC.table_path('hairs', cat))}['Elegant'], 'hair-01.png#2')

    def test_build_names_the_creatures_not_drawn(self):
        cat = os.path.join(self.dir, 'catalogue')
        os.makedirs(cat)
        tables = dict(self.tables)
        tables['kindLooks'] = list(self.rows.values())
        for name, cols in LC.TABLES.items():
            LC.write_csv(LC.table_path(name, cat), cols, tables[name])
        with open(os.path.join(cat, 'creatures.csv'), 'w', encoding='utf-8', newline='') as f:
            f.write('creature,label,mod\nCat,cat,ludeon.rimworld\nDevDesigner_AncientDeer,ancient deer,devdesigner.elves.continued\n')
        census = self.write_census()
        with open(os.path.join(self.dir, 'looks-sheets', 'index.csv'), 'w', encoding='utf-8-sig', newline='') as f:
            f.write(self.BODY_INDEX)
        said = []
        out, gone, pawns = LC.build(census=census, catalogue=cat, log=said.append)
        self.assertEqual(pawns, 6)
        self.assertEqual(len(said), 1)
        self.assertIn('1: DevDesigner_AncientDeer', said[0])
        with open(os.path.join(cat, 'creatures.csv'), encoding='utf-8', newline='') as f:
            self.assertEqual(f.read().count('\n'), 3)   # only read, never written


class LooksTables(unittest.TestCase):
    """The looks tables as written: their columns, one row a def."""

    def test_columns_and_keys(self):
        for name, cols in LC.TABLES.items():
            path = LC.table_path(name)
            self.assertTrue(os.path.exists(path), name)
            with open(path, encoding='utf-8', newline='') as f:
                rows = list(csv.DictReader(f))
                self.assertEqual(list(rows[0].keys()), cols, name)
            keys = [tuple(r[k] for k in LC.KEYS[name]) for r in rows]
            self.assertEqual(len(keys), len(set(keys)), name)
        hairs = LC.read_csv(LC.table_path('hairs'))
        self.assertTrue(all(r['wordFrom'] in ('words', 'tags', 'texture', 'picture') for r in hairs))
        self.assertTrue(all(bool(r['word']) == (r['wordFrom'] != 'texture') or r['measured'] for r in hairs))


if __name__ == '__main__':
    unittest.main(verbosity=1)
