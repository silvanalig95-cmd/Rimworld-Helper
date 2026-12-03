"""Tests for the faction catalogue (docs/portrait-art/catalogue/factions.csv, faction_census.py): every humanlike faction
of the player's enabled mods once, Rimfolk's peoples among them, and every kind, piece and def it names in the player's
mod catalogue (docs/player-mods). Run: python3 test_factions.py"""
import csv
import gzip
import os
import re
import shutil
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import catalogue_words as W  # noqa: E402
import faction_census as FC  # noqa: E402


def read(path, delimiter=','):
    with open(path, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter=delimiter))


def table(name):
    return {r['defName']: r for r in read(os.path.join(FC.POOL, name), '\t')}


def defs():
    """(type, defName) -> active, from the catalogue of every def the player's mods add."""
    with gzip.open(os.path.join(FC.POOL, 'defs.tsv.gz'), 'rt', encoding='utf-8', newline='') as f:
        return {(r['type'], r['defName']): r['active'] for r in csv.DictReader(f, delimiter='\t')}


ROWS = read(FC.CATALOGUE)
BY_NAME = {r['faction']: r for r in ROWS}


class Factions(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp(prefix='faction-test-')

    def tearDown(self):
        shutil.rmtree(self.dir, ignore_errors=True)

    def test_every_people_faction_once(self):
        # The enabled factions: each on the list once or left out with a reason, never both.
        self.assertEqual(FC.COLUMNS, list(ROWS[0].keys()))
        names = [r['faction'] for r in ROWS]
        self.assertEqual(len(names), len(set(names)))
        factions = table('factions.tsv')
        active = {n for n, r in factions.items() if r['active'] == 'yes'}
        self.assertEqual(set(names) | (set(FC.LEFT_OUT) & active), active)
        self.assertFalse(set(names) & set(FC.LEFT_OUT))

    def test_left_out(self):
        factions = table('factions.tsv')
        for name, why in FC.LEFT_OUT.items():
            self.assertIn(why, FC.REASONS, name)
            self.assertIn(name, factions, name)
            self.assertNotIn(name, BY_NAME, name)
        # Rimfolk's own: its peoples on the list, its player faction left out.
        rim = FC.rimfolk_defs(FC.DEFS, FC.loaded_packages())
        for name, _, d in rim.all('FactionDef'):
            if FC.text(d, 'isPlayer') == 'true':
                self.assertEqual(FC.LEFT_OUT.get(name), 'player', name)
            else:
                self.assertIn(name, BY_NAME, name)
                self.assertEqual(BY_NAME[name]['mod'], FC.RIMFOLK, name)

    def test_factions_match_the_mod_catalogue(self):
        factions = table('factions.tsv')
        known = defs()
        for r in ROWS:
            n = r['faction']
            self.assertEqual(known.get(('FactionDef', n)), 'yes', n)
            self.assertEqual(r['label'], factions[n]['label'], n)
            self.assertEqual(r['mod'], factions[n]['mod'], n)
            self.assertEqual(r['age'], W.ERA_BY_TECH.get(factions[n]['techLevel']), n)
            self.assertEqual(r['hostile'] == 'permanent enemy', factions[n]['permanentEnemy'] == 'true', n)
            hidden = r['howCommon'] == 'only through events' or 'hidden' in r['howCommon']
            self.assertEqual(hidden, factions[n]['hidden'] == 'true', n)

    def test_kinds_are_enabled_people(self):
        kinds = table('pawnkinds.tsv')
        races = table('races.tsv')
        for r in ROWS:
            ks = FC.split(r['kinds'])
            self.assertTrue(ks, r['faction'])
            self.assertEqual(len(ks), len(set(ks)), r['faction'])
            for k in ks:
                self.assertEqual(kinds.get(k, {}).get('active'), 'yes', (r['faction'], k))
                self.assertEqual(races.get(kinds[k]['race'], {}).get('kind'), 'humanlike', (r['faction'], k))

    def test_gear_is_in_the_mod_catalogue(self):
        # Each piece named is an enabled piece's label, or the plain word for several (every rifle a rifle).
        def words(rows, nouns):
            out = set()
            for x in rows.values():
                if x['active'] == 'yes':
                    out.add(FC.clean_label(x['label']))
                    out.add(FC.noun_of(x['label'], nouns))
            return out
        apparel = words(table('apparel.tsv'), FC.APPAREL_NOUNS)
        weapons = words(table('weapons.tsv'), FC.WEAPON_NOUNS)
        for r in ROWS:
            wear, carry = FC.split(r['wear']), FC.split(r['carry'])
            self.assertLessEqual(len(wear), 5, r['faction'])
            self.assertLessEqual(len(carry), 3, r['faction'])
            for w in wear:
                self.assertIn(w, apparel, (r['faction'], w))
            for c in carry:
                self.assertIn(c, weapons, (r['faction'], c))

    def test_defs_named_in_notes_exist(self):
        known = {name for (_, name), on in defs().items() if on == 'yes'}
        for r in ROWS:
            for m in re.finditer(r'not people \(([^)]*)\)', r['notes']):
                for k in m.group(1).split(', '):
                    self.assertIn(k, known, (r['faction'], k))
            for m in re.finditer(r'\b((?:Rimfolk_Foreign_|DevDesigner_|VFE\w*_)\w+)\b', r['notes']):
                self.assertIn(m.group(1), known, (r['faction'], m.group(1)))

    def test_values(self):
        for r in ROWS:
            n = r['faction']
            self.assertIn(r['age'], FC.AGES, n)
            self.assertIn(r['hostile'], FC.HOSTILE, n)
            self.assertTrue(r['howCommon'], n)
            if r['ages']:
                ages = r['ages'].split(';')
                self.assertGreater(len(ages), 1, n)
                self.assertIn(r['age'], ages, n)
                self.assertEqual(ages, [a for a in FC.AGES if a in ages], n)
            if r['colours']:
                self.assertRegex(r['colours'], r'^#[0-9a-f]{6}=[a-z ]+(;#[0-9a-f]{6}=[a-z ]+)*$', n)
            if r['family']:
                self.assertRegex(r['family'], r'^[a-z ]+$', n)

    def test_plain_text(self):
        # Plain and neutral: no dashes of the long kinds, no exclamation marks, a prompt on every row that says who it
        # is ("a ..." or "an ...").
        for r in ROWS:
            for c in FC.COLUMNS:
                self.assertNotRegex(r[c], '[–—!]', (r['faction'], c))
                self.assertEqual(r[c], r[c].strip(), (r['faction'], c))
            self.assertRegex(r['prompt'], r'^an? [A-Za-z]', r['faction'])
            self.assertNotRegex(r['prompt'], r'\b(\w+) \1\b', r['faction'])

    def test_words(self):
        self.assertEqual(FC.colour_word((20, 20, 20)), 'black')
        self.assertEqual(FC.colour_word((245, 245, 245)), 'white')
        self.assertEqual(FC.colour_word((128, 128, 128)), 'grey')
        self.assertEqual(FC.colour_word((200, 40, 40)), 'red')
        self.assertEqual(FC.colour_word((120, 75, 40)), 'brown')
        self.assertEqual(FC.colour_word((40, 90, 200)), 'blue')
        self.assertEqual(FC.colour_word((25, 80, 35)), 'dark green')
        self.assertEqual(FC.article('apron'), 'an apron')
        self.assertEqual(FC.article('unity guard cloak'), 'a unity guard cloak')
        self.assertEqual(FC.article('tribalwear'), 'tribalwear')
        self.assertEqual(FC.noun_of('autopistol', FC.WEAPON_NOUNS), 'pistol')
        self.assertEqual(FC.clean_label('unique revolver (gold)'), 'revolver')
        # The ages a people can reach (PeopleAgesMath.Reachable): one age either side by default, or the limits set.
        self.assertEqual(FC.reachable(1, -1, -1, -1, -1), [0, 1, 2])
        self.assertEqual(FC.reachable(2, 0, 3, -1, -1), [0, 1, 2, 3])
        self.assertEqual(FC.reachable(3, -1, -1, 3, 2), [2, 3])

    def test_census_keeps_the_file(self):
        # A run without the collected mod defs keeps every column it can't work out (the other mods' factions' groups)
        # and the hand-written ones (family, prompt, notes).
        path = os.path.join(self.dir, 'factions.csv')
        shutil.copy(FC.CATALOGUE, path)
        log = []
        FC.build(catalogue=path, log=log.append)
        after = {r['faction']: r for r in read(path)}
        self.assertEqual(set(after), set(BY_NAME))
        for name, r in BY_NAME.items():
            for c in FC.HAND:
                self.assertEqual(r[c], after[name][c], (name, c))
            if r['mod'] != FC.RIMFOLK:
                for c in FC.FROM_DEFS:
                    self.assertEqual(r[c], after[name][c], (name, c))
        self.assertEqual(log, [])

    def test_up_to_date(self):
        # Rimfolk's peoples as its Defs have them now: after a change to a people's groups, kits or colours, run
        # python3 -I Tools/PortraitArt/faction_census.py
        path = os.path.join(self.dir, 'factions.csv')
        shutil.copy(FC.CATALOGUE, path)
        FC.build(catalogue=path, log=lambda *_: None)
        self.assertEqual(read(path), ROWS)


if __name__ == '__main__':
    unittest.main(verbosity=1)
