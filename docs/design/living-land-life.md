# The living land: the wild life (A5, C1, C2, C3)

The player's picks of 28 November 2026 (`docs/HANDOFF.md`, "nature, the biosphere, weather, climate and geology made
dynamic and meaningful"), built beside the climate (`docs/design/living-land.md`, `LandClimate`), the land
(`living-land-land.md`) and the ground (`living-land-ground.md`):

- **A5 Weather that touches wild life.** A wet season greens the land (wild plants grow faster, more berries and forage);
  a drought browns it (wild plants die back, grazers leave, predators grow bolder); deep snow drives deer toward the
  fields; after a mild winter there are more rats and rabbits in spring.
- **C1 Numbers that boom and crash.** Each wild kind on the map has a number that grows in good years and falls in hard
  ones (rabbits boom after a mild wet year; foxes and wolves follow the next); hunting too much of one kind leaves it
  scarce for seasons, and it comes back if left alone; the hunters remark on it, and the Almanac's beasts page shows it in
  words.
- **C2 Migrations by season and weather.** Herds pass in spring and autumn, birds leave for winter, animals flee a drought
  or a fire toward the colony's water; on the great herds Rimfolk already has (`Beasts/GreatHerds.cs`).
- **C3 Predators and prey on the map.** Wolves follow the deer, a carcass draws scavengers, predators come closer in hard
  winters and lean years, through the harm budget and always shown.

Code: `Source/ColonyCouncil/Nature/Wild*.cs`. Rules without game types: `WildMath.cs` (tested in
`Tools/Tests/LivingWildTests.cs`, a century of the land's own seasons in five lands). Defs:
`Defs/FlavorPoolDefs/Rimfolk_Wild_Pools.xml`. Words: `Languages/English/Keyed/Rimfolk_Wild.xml`. Almanac: "The wild over
the seasons" and a part made each day on `Council_Alm_C_Beasts` (`Defs/AlmanacArticleDefs/Almanac_Beasts.xml`).

## How it runs

`WildBook` is a map component on each home map, on its own 250-tick slot (`Sched.RareWild` = 73, timed as
`Pass.RareWild`; 73 is off every hourly pass, LeanTests):

| When | What | Looked at, at most |
|---|---|---|
| every fourth pass (1000 ticks) | a big fire (the game's own `FireWatcher.LargeFireDangerPresent`) | 300 fires, the wild animals once |
| the slot's tick of each hour | hunters on a herd's trail: new herds seen, the waiting ones let in; the hungry hunter's night | the map's groups; 4 waiting |
| once a day, hour 1 (maps a few hours apart) | the season's turn and the numbers, the Almanac | the wild animals once, the land's kinds |
| once a day, hour 7 | the land's look (green, brown, deep snow) and what it brings | 40 cells of snow, 80 cells of die-back, 300 for the water |
| once a day, hour 13 | a carcass and its scavengers | 200 corpses |
| dusk (hour 18) | a hungry hunter may come close | the wild animals once |

What the game's own spawners read (`WildPatches.cs`, all off with the deeper hooks): a postfix on
`WildAnimalSpawner.DesiredAnimalDensity` (how many wild animals the land carries), on
`WildAnimalSpawner.CommonalityOfAnimalNow` (each kind's weight when the game brings one onto the land), on
`WildPlantSpawner.CurrentPlantDensityFactor` (how many wild plants it keeps) and on `Plant.GrowthRate` (how fast a wild
plant grows, never a sown one; it leaves at once while no map has a growth factor). The factors are worked out once a day
per map and kept unsaved (`WildFactors`). A postfix on `Pawn.Kill` counts a wild animal the colony killed on a home map
(a hunt, a fight, one of its animals) against its kind.

Saved per home map (`WildBook`, short lines; models in `Tools/save_estimate.py`): the kinds followed with their numbers
(`WildMath.MaxKinds` = 16) and the hunters waiting on a herd's trail (`WildMath.MaxPending` = 4), and a dozen numbers (the
season, the land's look, the days each thing last came, the season's tallies). The hungry hunter close is not saved:
after a load it is a wild animal again.

## C1: numbers that boom and crash

Each of the land's ten commonest wild kinds (by the game's commonality in the map's lands, read through
`Animals/BiomeAnimals.cs`) and the four most seen on the map are followed, sixteen at most (room is made from the least
telling: never seen, nothing taken, nearest the usual). A kind's class comes from the food chain the pets' hunting uses
(`Animals/HuntMath.cs`): small game (prey of 0.45 body or less), grazers, small hunters (foxes: small game), hunters
(wolves: small game 0.4, grazers 0.6) and apex (bears: grazers). Insects, dryads, things of the dark and Pokémon PokéWorld
keeps from the wild are left out.

At each season's turn (`WildMath.Season`): the season that ended is the climate's character (`LandClimate.SeasonAt`), or,
where it had none (or the climate is off), what the land showed most of it (six brown days a dry season, eleven a very
dry one; six green days a wet one; eight days of deep snow a snowy winter), and a drought seen on the map for four days.

| Season behind (good or harm, -1.5 to 1.5) | Small game | Grazers |
|---|---|---|
| wet | +0.8 | +0.6 |
| very wet (floods) | -0.4 | +0.2 |
| dry / very dry | -0.5 / -0.8 | -0.6 / -1.0 |
| warm winter (mild) / very warm | +1.0 / +1.2 | +0.6 |
| snowless winter | +0.8 | +0.5 |
| cold winter / very cold | -0.8 / -1.0 | -0.6 / -0.9 |
| snowy / very snowy | -0.5 / -0.8 | -0.6 / -0.9 |
| warm or cold spring, summer or fall | ±0.3 | ±0.2 |

Prey moves by the rate (small game 0.5, grazers 0.3) times that, a share of the way back to the usual (0.35, 0.2), and
against its hunters' number (0.35, 0.25 times how far they stand from the usual). Hunters move 0.45 of the way to their
prey's number of the season before, and feel the weather a third as much. The colony's take: the share of a kind taken
(what it took against what there was, three at least) times 1.4 comes off; three in ten in a season leaves it hunted hard
(fewer than usual for a few seasons; six of sixteen leaves it scarce).
Numbers stay between 0.2 and 2.5 (small game), 1.8, or 1.5 (apex).

What it gives, measured in the tests: over a century of the land's own seasons (Usual) every class keeps between 0.85 and
1.15 of the usual on average in temperate, boreal, tundra, desert and tropical lands; a wet year with a mild winter takes
the hares to about 1.8 and the foxes and wolves peak a season later, then everything settles back; six deer taken of
sixteen leaves them scarce (0.48), short of the usual for three seasons and back in two years (hares sooner).

What the numbers do on the map:

- **The spawner**: a kind's weight is its number (0.2 to 2.5); how many wild animals the land carries is the land's mean
  number by each kind's weight (0.6 to 1.6) times the land's look. The game fills toward it from the edges as always (a
  booming kind comes in more often), and stops when the land is full.
- **A crash**: a kind down 0.2 or more in a season, not by the colony's hunting: of it on the map, up to four leave over the
  next day and a half (the game's `exitMapAfterTick`), told in the colony news.
- **No births**: nothing here makes a birth. With **RimKeeper** breeding the wild, its own births stand; a prefix on its
  wild mating job giver (`Keepercraft.RimKeeperAnimals.ThinkNodes.AnimalMateWild_JobGiver.TryGiveJob`, found by name,
  standing down without it) holds back some matings of a kind down for a hard season (`WildMath.MateHold`: up to 0.8 of
  them, by how far it is down), never of a kind hunted scarce, which breeds back as it always would. Its own setting
  (`RimKeeperAnimalsModSettings.ActiveMateWild`) is read for the dev log. RimKeeper's other parts (eggs kept warm, nests
  guarded, starving animals hunting) are left as they are.
- **The great herds** (`GreatHerds.PickKind`): a kind's weight times its number (0.3 to 2), with migrations on.

What is told:

- At a season's turn, the biggest change among the kinds the colony has seen: the colony news ("The hunters say there are
  more hares on the land than usual this season.") and the colony's hunter over their head (`[season:more]`,
  `[season:fewer]`).
- Over a kill, now and then (one in three, once a day a map), the hunter on how the kind stands (`[many]`, `[few]`,
  `[hunted]`); when the colony has taken three in ten of a kind in a season, the news and the hunter (`[toomany]`).
- The Almanac's beasts page: "The wild on the colony's land, as its hunters tell it", each kind the colony has seen with
  its word (scarce, fewer than usual, about as usual, more than usual, far more than usual) and why (after a good season,
  a hard one, a mild winter, a hard winter, the drought; hunted hard by the colony; with plenty of game to hunt, little
  game, many hunting them, few hunting them). Never a number.

## A5: weather that touches wild life

Once a day the land is read (`WildMath.LandOf`): how wet the season has been (`LandWet.SeasonWet`, the land's one seam: the
weather record's last two weeks and any drought or flood), whether it is a growing day (`LandBook.GrowingToday`), how deep
the snow lies (40 open cells). Each look holds a little past its edge.

| Look | When | What it does |
|---|---|---|
| Green | wetness 0.7 or more on a growing day (held to 0.55) | the land's wild plants grow 1.25 times as fast, the spawner keeps 1.2 times as many, the land carries 1.1 times the animals; told once a season ("The rain has greened the land: the wild plants are growing fast and more are coming up.") |
| Brown | a drought on the map (the game's, Vanilla Events Expanded's, the region's, the climate's dry year or very dry season told), or wetness 0.25 or less on a growing day (held to 0.4) | growth 0.75, plants 0.75, animals 0.8; each day of 80 cells past the home area, up to 16 wild plants wither (grass and brush take the game's leafless state, which grass doesn't live through; a tree one time in three stands bare); as it begins, four wild grazers move off; told once a season |
| Deep snow | the snow 0.45 deep on average | animals 0.9; one day in two, eight days apart: up to four of the commonest wild grazer walk to the colony's biggest outdoor field and eat there (or close to the colony where it has none); with none on the land, two to four come in from the edge nearest the fields |

After a mild winter (a warm or snowless one), as spring begins a group of the land's small game comes onto the land (two
after a very mild one), by the kinds' numbers, two to six each, told in the news. An arrival from beyond the map, never a
birth; the numbers already rose with the winter.

## C2: migrations by season and weather

- **The great herds** of spring and fall (`Beasts/GreatHerds.cs`) are as before; their kind is now weighted by its number.
- **Birds** (a bird's body, or a kind that flies in or out, of 1 body or less): as a winter begins whose days run 4 °C or
  colder on average (with the climate's push) or that is the land's snow season, the wild birds on the map leave by kind,
  three flocks at most, each as a group walking to the nearest edge (the game's `LordJob_ExitMapBest`), told; for that
  winter the spawner weighs birds at a tenth. As spring begins, a flock of three to eight of the land's own birds that suits
  the spring comes back, told.
- **A fire**: once a day with a big fire on the map (ten or more outdoor fires), the wild animals within 35 cells of its
  middle, eight at most, sprint for the water by the colony (a dry cell beside the water nearest the colony, of 300 cells
  sampled within 50), or 30 cells away from the fire where there is none; told.
- **A drought** (a brown land): every four days two to five of the commonest wild prey come down to drink at that water,
  told in the news.

## C3: predators and prey on the map

- **Hunters follow the herds**: each new group on a home map leaving by an edge with four or more wild prey of one kind (a
  great herd, the game's own migration) draws, about one in three (0.35 times the hunters' number, 0.6 at most), two or
  three of a land's hunter that would take that kind (a pack's prey limit, `HuntMath.PreyLimit`, at least 0.6 of its size;
  one apex), two to five hours later from the edge nearest the herd. They go after the herd's smallest (the game's
  `PredatorHunt`), move on after a day and a half, and are told ("Wolves have come onto the land on the trail of the
  deer."). A herd gone by then leaves the trail cold. A herd spooked by them may stampede (the great herds' own rules).
- **A carcass draws scavengers**: once a day, the biggest animal carcass lying out fresh past the home area six hours or
  more (`FreshCarcassMath.LyingOut`, the carcass alert's rule) draws, three days in ten, one or two of the land's meat eaters
  (hunters that eat corpses, 0.25 body or more): of those on the land within 60 cells, else in from the edge nearest
  (leaving after a day). Told in the news with the carcass ("A fox has come to feed on the dead deer to the north.").
- **A hungry hunter comes close**: at dusk, in a hard winter (its days cold or very snowy, a year without a summer, the
  region's hard winter, deep snow, or the climate's cold extreme told as it shows) one day in seven, in a lean year (the
  land's prey at seven tenths of the usual or less) or a brown land one in twelve, six days apart, never with a threat on
  the map: a predator of the land (Animal Traits System's vicious, man-eater, hungry, territorial or lone hunter first;
  its peaceful, docile or sated never) walks to a spot 8 to 18 cells from the colony, or one comes in from the edge. Told
  at once (`ThreatSmall`), with the risk named. That night, once: someone of the colony outdoors, alone (nobody within 10
  cells), within 25 cells and allowed a hurt by the shared cap, or one of the colony's animals out in the open no bigger
  than it, at one in four (a person) or 0.35 (an animal) times the shared budget's pass for `HarmKinds.Wild` (system
  "wild"): the game's own hunt, which stops once they are down (`NightWalks.Hunt`); told at once (Important, `ThreatBig`).
  At dawn it leaves. By the rules about one or two visits a hard winter and fewer in a lean season (tests).

The gods are unseen: nothing here names a god. When the climate tells a hard winter (`LandClimate.ExtremeBegan`), the
colony's hunter says what such a winter brings (`[hardwinter]`).

## Settings

Under "The wild", next to "The land", each on by default: `wildWeather` (A5; the growth needs the deeper hooks),
`wildNumbers` (C1; needs the deeper hooks), `wildMigrations` (C2), `wildPredators` (C3; its harm under the budget's
system "wild"). With all off the pass stops and the spawners are left as the game has them.

## Dev actions

"Wild: what the wild's record holds (log)", "Wild: the season turns now", "Wild: the land's look now...", "Wild: the
deep snow drives the grazers to the fields now", "Wild: small game after a mild winter now", "Wild: hunters on the trail
of a herd here now", "Wild: scavengers to a carcass lying out now", "Wild: a hungry hunter comes close now", "Wild: the
hungry hunter's night now", "Wild: the birds leave for the winter now", "Wild: the birds come back now", "Wild: animals run
from the fire now", "Wild: animals come to drink at the colony's water now".

## Not tried in the game

Built and checked by the build, the def validator, the tests and the text checks only. Worth a look in a real save: the
spawner's pace with the density raised and lowered (the game adds a group every few hours while the land is under its
wish), RimKeeper's births beside the departures, a grazer's queued meal in a field, a flock walking off together, the
leafless state on modded grass and brush, a stampede set off by the followers, Odyssey's flying birds coming back on foot,
the Almanac part on the beasts page with many colonies.

## Mods that would help

From the player's list (`docs/player-mods`), all active, on 1.6 and 1.7:

- **RimKeeper - Wild Animal Procreation** (https://steamcommunity.com/sharedfiles/filedetails/?id=3259367736; 1.5 to 1.7,
  rebuilt for 1.7 on 17 November): wild animals breed, so a booming kind also grows on the map; Rimfolk steers it as above.
  Its global breeding cap (100 animals over all maps by default, its setting) still stands. Watch its performance (a 1.7
  beta report of low FPS before the rebuild).
- **Animal Traits System** (https://steamcommunity.com/sharedfiles/filedetails/?id=3652630316; 1.6 and 1.7, updated 20
  October): its traits pick which predator comes close; nothing else is changed.
- **Wild Crops** (https://steamcommunity.com/sharedfiles/filedetails/?id=3776658466) and **Biome Compatibility Project**
  (https://steamcommunity.com/sharedfiles/filedetails/?id=3535674283; both 1.6 and 1.7): more of the mods' plants and
  animals in each biome's lists, so the land's commonest kinds the wild follows come from the whole pool.
- Already active and fitting: Animals Logic and Animals Forage (Continued) (animals eat more naturally), Better Trees (the
  bare trees of a brown land and the snow on them show).

New, to consider (not needed):

- **Thunderstorm** with **Ambience Core** (https://steamcommunity.com/sharedfiles/filedetails/?id=3278460897 ,
  https://steamcommunity.com/sharedfiles/filedetails/?id=3835975372; 1.4 to 1.7, updated 9 November): weather sound
  (wind, rain, storms, snow); Rimfolk can't make sound of its own. A birdsong or animal-call ambience to go with the birds
  leaving and coming back would help most, but no such mod for 1.6 or 1.7 was found in the research.
- **Choose Wild Animal Spawns** (https://steamcommunity.com/sharedfiles/filedetails/?id=2564042934; 1.3 to 1.7, updated in
  November): per-biome sliders for every animal; works beside this (Rimfolk multiplies the game's weights), for a player who
  wants fewer of a mod's animals.
- Not now: Zoology: Realistic Animal Overhaul (its 26 November update broke many lists and was reverted; it reworks
  predation and biome lists, which would overlap this), More Dangerous Game (harsh, a dial only).
