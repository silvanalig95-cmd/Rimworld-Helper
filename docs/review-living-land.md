# Review of the living land (RLL, 2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", and their standing request of 28
November 2026 to keep "regularly reviewing what you have already added to the games ... testing whether everything works
properly as intended, whether it actually has also impacts on the game and it's not just flavor". This is the review of the
living land, released 0.330.0 to 0.338.0 and with Quiet Wonders in 0.345.0, none of it played in a game yet. The fixes are
kept by `Tools/Tests/ReviewLivingLandTests.cs`.

## What was checked

- **The code**, read through for real faults (null and gone maps, destroyed things, saved references, passes that throw,
  work on the 250-tick cycle, seasons and years, effects on the wrong map, harm outside the shared budget, words naming the
  wrong thing): the ground and the waking mountain (`Nature/Ground*`), the land's climate (`Weather/LandClimate.cs`,
  `ClimateMath.cs`, `ClimateDrift.cs`), the land coming back, the pasture, the sicknesses and the still water
  (`Nature/Land*`), the wild life (`Nature/Wild*`), the newcomers and the tree from far away (`Nature/Newcomer*`,
  `StrangeTree*`), the ties (`Nature/Ties*`) and Quiet Wonders on the land (`Nature/QWLand*`).
- **The player's newest save** (`Eastern Menistan.rws`, Rimfolk 0.344, game day 25 of year 5500; read as data only): every
  book the living land keeps, read back as the code reads it.
  - The climate (`WeatherBook`): season key 22001 (year 5500, the second quadrum, summer), the push 0.04 °C (an ordinary
    season with a little drift), 37,226 trees at the record's start and 36,675 now (1.5 % lost: no warming from it yet),
    no forecast said (nobody read the weather well enough at the season's turn). Sensible.
  - The ground (`GroundMap`): the season last looked at 22000, the waking asked on day 25. Sensible.
  - The land (`LandBook`): five felling patches of cecropias; the largest, 30 trees over two weeks, counts and stands at
    no growing days because the colony was still felling in it (felled again while coming back, a wood starts over, as
    designed); the four small ones are let go after ten days. No water, worn ground or sickness yet. Sensible.
  - The wild (`WildBook`): **fourteen kinds followed, ten of them Pokémon never seen on the land** (Bellsprout, Blipbug,
    Bounsweet, Burmy, Caterpie, Cherubi, Cutiefly, Dewpider, Ekans, Foongus: the first ten by name of PokéWorld's hundreds,
    all at one weight), and only four of the land's own (lemurs, terror birds, elephants, minmis); the land's jaguars,
    kiwis, rats, brachiosaurs, tortoises, cassowaries, tapirs, gorillas and panthers weren't followed. A fault (below).
  - The newcomers (`NewcomerBook`): the drift's count begun, nothing come yet, no tree. Sensible.
  - The ties (`TiesBook`): the season each home was seen in, and one beast asked about as new to the land: **a bullfrog**.
    The save's map has biome transitions (tropical rainforest with tropical swamp and grassland at its edges), and the
    question compared only the rainforest's animals. A fault (below).
- **The answers' effects** (`python3 Tools/impact_audit.py --filter "Ties|Land_|StrangeTree|Wild|Newcomer|Ground|Clim"`), and
  every answer of the ties' eight questions, the sick wood's and the tree's read against its words.
- **The work on the clock** (`python3 Tools/perf_audit.py`): its highest living-land row, the ground's look on every 250-tick
  pass, is its hourly and daily parts, which the look gates by the tick of the hour and of the day (the audit can't see that
  gate); each look itself does nothing but the waking mountain's tremor while it is awake. Nothing heavy runs on the cycle.
- **Quiet Wonders**: every place the land shows something on the map, with or without its effects.

## What was found and changed

1. **The wild followed Pokémon that never come.** The wild's book follows the land's ten commonest kinds, ranked by each
   kind's raw weight in the land's lists; PokéWorld puts hundreds of species in those lists, so the ten were Pokémon at
   one weight, picked by name, while its spawner (and the player's slider) brings a Pokémon only at the slider's chance and
   then one of hundreds. Their numbers steered the spawner and the hunters' sums for nothing. Now each kind counts by its
   share of what the land's spawner brings (`WildMath.SpawnShare`: the slider's share for the Pokémon side and the rest for
   the other, each side by its weights, as PokéWorld's spawner picks; an unreadable slider counts as half), and a kind
   followed only for being common that no longer is, never seen and nothing taken, is let go (`WildMath.LetGo`); the
   player's book drops its ten Pokémon and keeps the four kinds it saw. Every arrival of the wild (spring's small game,
   grazers in deep snow, hunters on a herd's trail, scavengers, the hungry hunter, the birds back) and a newcomer animal
   from other lands are picked by the same shares (`WildLife.Shares`), so a spring after a mild winter no longer brings in
   Pokémon at full weight.
2. **A beast "new to the land" could be one of its own.** The council's question compared only the map's main biome; a map
   with biome transitions has its swamp's and grassland's animals too. Now all of the map's lands count
   (`GreatHerds.LandAnimals`, by race), as the wild's own passes read them.
3. **A world event at one home touched every home.** The region's drought and floods, the hard winter and the blight were
   read as running anywhere (`LandWet.Running`), so with two homes a drought set at one dried the other's ponds, browned its
   land, brought its hungry hunters and its sicknesses. Now an event set at a home is that home's, as the climate's own
   reading of them already was.
4. **The water remembered every water body it ever saw.** Odyssey makes its water bodies anew as their edge moves, and the
   still water moves the edge every dry or wet day, so its cache of each body's cells grew all game. Now the bodies no map
   has any more are forgotten once the cache outgrows twice the map's own (`LandMath.TooManyBodies`).
5. **A hungry hunter from beyond the land could stay.** The hungry hunter's watch isn't saved; one that came in from the
   edge and was saved and loaded before dawn stayed on as a predator by the colony, outside the harm budget. Now one that
   comes in leaves after fourteen hours whatever happens (`WildMath.BoldStayHours`); one of the land's own is left as it was.
6. **A winter rite's answer nearly never came.** After a rite in a long winter the answer at first light only broke the game's
   cold snap, which a hard winter of the land's own climate seldom has. Now, with no cold snap on, the climate's own cold push
   eases by half at first light and comes back in over the day (`LandClimate.EaseCold`, `TiesMath.EasedCold`), told as "The
   cold eased at first light, the morning after the rite, though the winter is not over." No god is named; the chance is the
   same hidden one as before.
7. **Quiet Wonders where the land showed something without it** (`QWLand.Running`, `Withering`, `Torch`, `Watering`, and its
   `Seeds`; `docs/quiet-wonders-land.md` lists each): dust (or snow) kicked up by animals running from a fire, grazers coming
   down in deep snow, spring's small game, hunters on a trail and newcomer animals; dry leaves and straw-coloured motes as a
   brown land withers; brown leaves, orange spores or grey mould as a plant falls sick; embers and smoke at the torch put to
   the sick plants (the game's glow and smoke kept as its fallback); water at the foot of the tree from far away as it is
   tended (the game's dust kept); seed over a newcomer's first plants, the tree's young and a worn pasture sown again. Where
   nothing showed before, nothing shows without Quiet Wonders, as the land's other effects. The smoke over a waking mountain
   stays the game's.

## The answers and their words

Every answer of the ties' eight questions does what its words say, on the map or in the stores: the rite (words at the god's
place), the offering (carried from the stores), the day's work (the firebreak marked or the winter's wood, and a work party);
the old tree felled, its dead wood at its foot or an evening under it; the field rested (nothing new sown, its ground better
at the next season), put to fodder (and back) or kept (the grower learns); the hunt hard, two of the oldest, or the marks
taken off and the land foraged; the neighbours walking in to the water, with or without silver, or refused (goodwill); the
beast tamed, driven off, hunted or watched; the herd thinned, turned out or its pasture sown again; the field set to the crop
the land asks for, half of it, or the eldest's words at supper. The sick wood's three and the tree's three answers likewise.
The audit's hints:
- "Let it run its course" (the sick wood) is only mood and trust: its words are that the sickness goes where it goes, and it
  does. Left.
- The tree's "Tend it" is listed as promising goods for "it may seed young ones of its kind round it": it does; a tended tree's
  kind spreads from it like a newcomer's (`NewcomerArrivals.Spread`).

## What was left, and why

- **The hunters on a herd's trail** are the land's own predators brought in a few hours behind a herd; they hunt the herd
  and leave after a day and a half. While on the map the game's own rules for wild predators apply to them, as to any the
  game's spawner brings. Left: the same as the game's own wild animals.
- **The wild's density** (how many animals the land carries) still weighs each followed kind by its raw land weight; with the
  Pokémon let go, only a Pokémon seen on the land is followed, and the factor is held between 0.6 and 1.6. Left as it is.
- **"Leave the herds, and forage instead"** takes every hunting mark off the wild animals, ones the player set too; its
  impact sheet says how many and its words say the marks were taken off. Left.
- **A changing land's "half of it"** splits a field by distance from the colony; an odd field might leave the near half in two
  pieces of one zone. Not a fault the player would lose by; left, worth a look in the game.
- **A cave carved by a quake** may keep fog over its inner cells until someone walks in; the game's own fog rules decide.
  Worth a look in the game.
- **A rite's question is marked asked as it is put**, so a question the council's queue drops isn't asked again that season.
  As the other timely questions; left.

## Not tried in the game

All of the above is built and checked by the build, the def validator, the tests and the text checks only. Worth a look:
the wild's book after a day in a PokéWorld game (the Almanac's beasts page shows only kinds seen), a bullfrog or another
swamp animal on a rainforest map with transitions (no question about it), the cold easing at first light after a winter rite
(the temperature readout), and each Quiet Wonders effect named above with the mod on (animals running from a fire, leaves off
a wilting tree, the torch).
