# The living land: newcomers and a tree not of this land (B4, B2)

The player's picks of 28 November 2026 (`docs/HANDOFF.md`, "nature, the biosphere, weather, climate and geology made
dynamic and meaningful"), built after the climate (`docs/design/living-land.md`) and the land
(`docs/design/living-land-land.md`):

- **B4 Newcomers from other lands.** After the climate drifts or an extraordinary year, a few plants and animals from
  neighbouring climates start to appear: warm-land trees after warm years, northern animals after cold ones. Drawn from
  the wild plants and animals of the player's active mods, from lands a little warmer, colder, wetter or drier. Small
  numbers; the animals arrive at the edge on their own, the plants appear in the wild, never in the home area or zones. A
  newcomer that takes hold is remembered in the land's record. The player: "all the possible possibilities ... less so
  restricted by the different biomes settings", but "not that in a super hot biome there suddenly now is constant snow".
- **B2 A tree not of this land.** Rarely, a tree from another land takes root. The colony can tend it, take its seeds or
  fell it (a council question), and some may say it means something. **Choice made: existing trees only.** Rimfolk adds
  no tree of its own and no art; the tree is one of every tree in the player's game (the lands' wild trees, the orchards'
  and landmarks' trees of Vanilla Plants Expanded, Vanilla Landmarks Expanded, ReGrowth, Alpha Biomes and the rest), with
  its own look.

Code: `Source/ColonyCouncil/Nature/Newcomer*.cs` (NewcomerMath, the pure rules tested in
`Tools/Tests/LivingNewcomersTests.cs`; NewcomerBook, the map component; NewcomerLands, the other lands; NewcomerArrivals;
NewcomerGods; NewcomerDebug) and `Nature/StrangeTree*.cs` (StrangeTree, StrangeTreeCouncil). Defs:
`Defs/DilemmaDefs/Rimfolk_StrangeTree_Dilemmas.xml`, `Defs/Misc/Rimfolk_StrangeTree_Misc.xml`,
`Defs/FlavorPoolDefs/Rimfolk_Newcomer_Pools.xml`. Words: `Languages/English/Keyed/Rimfolk_Newcomers.xml`. Almanac:
"Newcomers from other lands" in `Defs/AlmanacArticleDefs/Almanac_Council_Weather.xml`.

## How it runs

`NewcomerBook` is a map component on each home map, on its own 250-tick slot (`Sched.RareNewcomers` = 79, timed as
`Pass.RareNewcomers`). Of the 240 cycles of a day it uses one for its day (each map its own: `40 + uniqueID × 13 mod
180`) and every tenth from it for its hour; nothing on the others. The day: the climate watched, one newcomer come, the
plants spreading, each kind judged, the tree's chance. The hour: the tree found, the council's work on it given to a free
hand. Each part looks at a few hundred cells at most (a newcomer's patch, 8 grown plants of each kind still spreading
with 6 tries each, six kinds at most).

`NewcomerLands` reads the other lands once a game (nothing saved): each natural land's mean temperature and rain over the
world's own tiles of it (one tile in 40,000 at most is read), and for a land this world doesn't have, over the tiles its
own `BiomeWorker` would take, weighted by its score (a sample of 600 land tiles). Their plants are each land's
`AllWildPlants` and its `wildPlants` records (Wild Crops' and Biome Compatibility Project's additions are in both by
then), their animals through `BiomeAnimals` (the mended lists); the trees for B2 also every `ThingDef` tree in the game.

## B4: which lands, and when

**When.** Read through `LandClimate`'s API only (`Works`, `DriftNow`, `ExtremeNow`):

| What turned | Newcomers from | How many kinds |
|---|---|---|
| The drift, each whole degree warmer or colder | warmer or colder lands | one or two plants, an animal six times in ten (nine in ten after a cold turn, with one plant) |
| The drift, each tenth of a lean wetter or drier | wetter or drier lands | the same, an animal half the time |
| A year with its own extreme, once it is over | colder after no summer, drier after a drought year, wetter after floods | the same |
| Once in a lifetime, once it has passed (half the time) | colder after snow, frost or a blizzard, warmer after a great heat, drier after dust, wetter after a deluge or a great storm | one kind, a plant or an animal |

A save that already has a drift begins from its steps (nothing for what came before). A wave begins at least 45 days after
the last began; three wait at most. Its first newcomer comes 3 to 12 days after it may, the next 4 to 10 days later; a plant
only on a growing day (`LandBook.GrowingToday`), an animal when its weather suits. A wave nothing fits is let go after 150
days. At the drift's usual strength (2 °C and 0.13 a decade) that is about seven waves in thirty years, with the year
extremes (about one in twelve years) and half of once in a lifetime (about one in nineteen) on top: a wave every three or
four years.

**Which lands** (`NewcomerMath.Neighbour`, by the land's mean temperature and rain against this land's):

| Way | Temperature | Rain |
|---|---|---|
| Warmer | 3 to 9 °C warmer at full weight, none under 1.5 or over 16 | within about half again or a half less at full weight, none beyond three times |
| Colder | the same down | the same |
| Wetter | within 3 °C at full weight, none beyond 8 | a third more to two and a half times at full weight, none under 1.16 or over five times |
| Drier | the same | the same down |

So a desert's colder neighbours are never the ice sheet or the tundra, and the tundra's warmer ones never the jungle.
Never this map's own lands (every land on it, with Biome Transitions), never a strange land: Alpha Biomes' (`AB_`), the
three wastelands, the scarlands, the lava field, the glowforest, the boiling forest, or any land with a permanent condition
of its own (`NewcomerMath.StrangeLands`, by name, all in the player's game).

**Which plants and animals.** A plant: one of those lands' wild plants this land doesn't grow and that never came here
before, a wild plant of the land's kind (`LandPlants.Wildling`: no cave plant, crop of pollution, darkness or the like), a
real `Plant`, not a stump, a great tree or an eerie one (`NewcomerMath.TreeNameAllowed`), not a crop the colony grows in
its fields; weighted by the land's nearness, the game's weight for it there (square-rooted), how it would fare here (none
that can't grow in the warmest month; four in ten where one that dies leafless meets a freezing winter), and after a warm
turn trees twice as likely. An animal: one of those lands' wild animals that doesn't live here, an animal (no insect,
dryad, machine or entity, a Pokémon only as PokéWorld lets one roam), body size 3.5 at most, combat power 150 at most,
fit for the weather now and for this land's year (its comfort within 15 °C of the coldest and warmest months).

**How they come.** A plant comes up in one or two patches out in the wild, 12 to 70 cells from the colony's people: two to
four plants a patch (a third to two thirds grown), or one or two young trees (8 to 20% grown); four to eight plants or one
to four trees in all. Each on a cell that is seen, open to the sky, natural ground it can grow on, outside the home area
and every zone, with nothing built, lying or standing there, no mark, and nothing on it but a little wild grass or brush
(which gives way); a tree with no tree within two cells nor anything built within three. Animals come onto the land at a
reachable edge on the side their land lies (warmer lands from the equator's side, colder from the pole's; wetter and
drier from any side), two or three of a herd kind, else one or two (a male and a female first), and stay wild. With
RimKeeper - Wild Animal Procreation (active) a pair may breed.

**Spreading and taking hold.** On a growing day each plant kind still spreading (the newest six) has 8 of its grown wild
ones looked at (60% grown); each sets one young one nearby at 6% (a plant, within 4 cells) or 1% (a tree, within 6), six a
day at most, up to 60 plants or 16 trees. Left alone, six plants are about 23 a year on; two grown trees are about six in two
years. A year (60 days) after it came, a kind with 10 plants, 3 trees or 2 animals still on the land (wild ones of a plant;
an animal wild or the colony's) has taken hold: the news, the chronicle, the annals, and from then on its plants are the
land's own (`LandPlants` lists them at a small weight, so the regrowth of burnt and felled ground sets them too). An animal
that took hold with fewer than two left is joined by one to three more from the edge once a year, when its weather suits.
A kind with none left (two days' grace) is gone, and the annals say so.

## B2: the tree not of this land

**How often** (`NewcomerMath.TreeChance`): a day's chance of 1 in 300 (about once in five years) where it can come; never
in the colony's first 60 days on the map nor within 120 days (two years) of the last; three times as likely for 60 days
after newcomers came or once in a lifetime passed. One at a time. In a simulation of ten-year colonies (each tree felled a
month on), about eight in ten see one, about one and a quarter in all, a third of them in the first three years.

**Which tree** (`NewcomerLands.PickTree`): every tree of the player's game that doesn't grow wild here and never took root
here before: a real tree of ordinary size (`TreeCategory.Full`, not a stump), with wood or food that isn't meat, none of
the eerie or great ones by name (flesh, a machine's, a tooth, eyes, toxic blooms, sweets, a hive; anima, Gauranlen, polux,
harbinger, archean, the psychic trees, a bonsai), and one that grows in this land's warmest month. Weighted by its land's
nearness in warmth and rain (`TreeFrom`: 1 for a land like this one, down to 0.15 for one far off), the strange lands'
trees at 0.35 of that, and trees no land grows wild (an orchard's, a landmark's) at 0.35.

**Where and when found.** On a cell as for a newcomer tree, 15 to 50 cells from the colony's people, 55 to 80% grown (it
took root unseen). It is found by the nearest of the colony within 12 cells who can see it; after 10 days within 40; after
30 days by whoever is nearest. Then: a letter (who found it, where, where trees like it grow wild and whether that land is
warmer, colder, wetter or drier, or that nobody here has seen one growing wild), the finder's word, the chronicle, the
annals, a believer who holds Hollin may take it for her doing (in the book as their belief), else six times in ten someone
says what "some say" it means.

**The council** (`Rimfolk_StrangeTree_Council`, flavour style; A the best grower, B another): asked once, within ten days of
its finding.

- *Tend it*: on a daylight hour with no danger, A (or the best grower free) walks out and works at it for a while (a bar,
  dust), clearing the wild grass and brush within 1.5 cells and watering it (a tenth more grown). Its kind is watched like a
  newcomer's from then on and spreads from it.
- *Take its seeds* (greyed out while it is under half grown, or with no ground): A gathers seed at it (a bar), then walks to
  three cells 4 to 12 cells out from the home area, four apart, and plants a young tree of its kind at each. Its kind is
  watched like a newcomer's (four of it, so it takes hold a year on if they live).
- *Fell it*: the game's chop mark on it, and a work party of two cuts it for its wood. A has a small sad memory.

The work waits up to three days for a free hand (never one drafted, in a break, down or on the player's order), then is let
go with a word. The tree lost another way (burnt, chopped by hand) is in the annals.

## Words and the gods

Messages and the letter are plain; the council's question keeps the flavour style. Newcomers' arrival: the one of the
colony nearest within 40 cells says where it comes from (one sentence). The gods are unseen: a believer who holds Hollin
(plants, the tree) or Bellwether (animals) may say they take it for the god's doing, by the name they call the god, and the
colony's book keeps it as their belief; nothing else names a god.

## Saved

Per home map: the waves waiting (3), the kinds watched (16; the gone let go first, then the settled; never one still
arriving), the record's lines for the annals (24), the drift's steps told, the extreme last seen, the tree (a reference)
and its few values. Models in `Tools/save_estimate.py`.

## Settings

Under "The land" on the What's on page, each on by default: `landNewcomers` ("Newcomers from other lands"; it reads the
land's climate, which needs the deeper game hooks) and `strangeTrees` ("A tree not of this land").

## Dev actions

"Newcomers: what the record holds (log)", "the lands next to this one (log)", "newcomers from another land now..." (warm,
cold, wet, dry: a wave set going and brought at once), "a year on (spread and judged)", "a tree not of this land takes root
now", "the tree not of this land found now".

## Not tried in the game

Built and checked by the build, the def validator, the tests and the text checks only. Worth watching in a real save: the
lands' climates from a world with few of the modded lands (the worker scores for the absent ones), how a modded tree looks
at 55% grown, the seed job walking three cells, the chop mark through the work party, PokéWorld's kinds never coming, a
newcomer plant on a map with Biome Transitions, how fast the colony's grazers eat a newcomer grass down.

## Mods that would help

- **RimKeeper - Wild Animal Procreation** (active): wild pairs breed, so animal newcomers can take hold on their own.
- **Better Trees** (active): its autumn colours and snow show on the newcomer trees as on the land's own.
- **Wild Crops** and **Biome Compatibility Project** (active): more plants and animals in every land's lists, so more
  newcomers to draw from.
- **VGP Xtra Trees and Flowers** (Workshop 2007064094; 1.6 and 1.7, updated October 2026): more trees and flowers in the
  lands' lists, more variety for both; check what it needs before adding.
- **Comigo's Majestic Trees** (Workshop 3497219865; 1.6 and 1.7, updated October 2026): larger tree graphics; a tree from far
  away would stand out more.
- **Winter Taiga Biome 2** (Workshop 3666855302; 1.6 and 1.7, updated October 2026; on the proposal page as M10): a cold land
  more, so cold turns have more northern neighbours.
