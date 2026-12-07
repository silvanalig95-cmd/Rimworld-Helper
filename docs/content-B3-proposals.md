# Content B3: the land and weather, asked the four questions (proposal, 7 December 2026)

This is part of the content pass "B, the same pass over each kind" (`docs/HANDOFF.md`). It covers everything Rimfolk
gives the map's land, its life and its weather: the living land (the climate, the land's plants, the ground, the wild
life and the ties), the weather and its page in the region window, hail and the odd years (the seasons' turns), the
seasons' signs, Dynamic Atmosphere's sky, the weather's time in the times, plants and harvests, and Rimfolk's own
animals of the land (the great herds, the pack alphas, the beast that stays, the omen animals). It does not repeat B1
(visitors and camps) or B2 (the colonists' own lives). Nothing here is built, except the rule fixes R1 and R2
(fixed 7 December 2026, not released yet).

Each proposal deepens what is already there; none adds a new kind of event. Each one answers the four questions: what it
changes on the map, who reacts, what the player and the colonists can do with it, and what follows from it. The list is
ordered by how often the player would meet the thing, the most common first. The questions for the player are at the
end, ready for the questions page.

## 1. Census

### How often the land and weather come up

The numbers are per colony per year (a 60-day year, the default settings). The weather's come from the weather review's
rates table (`docs/review-weather.md`), the storyteller's from its pace (at most 0.14 of Rimfolk's events a day, about
8.4 a year, `docs/review-storyteller-pace.md`), and the rest from the constants in the code where nothing measures them.
The share of the drawn events was counted from the defs: the event's `baseChance` against all of Rimfolk's drawable
events, and its subjects in `Defs/EventSubjectDefs/Rimfolk_EventSubjects_Rimfolk.xml` (`Rimfolk_Subjects_Nature`).

- **Every day.** The weather itself. A temperate colony has about 8.7 wet days a year, a rain beginning about 3.9
  times, a storm 1.6 times and fog 1.7 times; a rainforest has about 33 wet days. A forecast is said before a change
  of weather whenever someone can read it. Rain thins the yard's filth every wet hour. The weather record gives news
  at most once in two days. The wild's numbers are read every day, and the land's plants regrow after every felling
  and burn.
- **Several times a season.** The season turns four times a year, and the colonist who reads the weather says what
  kind of season it looks like: about half are ordinary (48%) and about one in ten is extreme in some way. The wild's
  season news comes four times a year. The birds leave at the start of every cold winter and come back in spring. A
  great herd crosses about 1.2 times a year, and hunters follow about one herd in three. Once a carcass lies out,
  scavengers come on three days in ten. The fields get a frost-harvest suggestion in each frost season.
- **About 1.6 a year.** Rimfolk's drawn land and weather events: 104 of the 557 drawable events, with 75.6 of the 397.6
  weight (19%). Of these, 48 are weather (about 0.77 a year, the four hail events among them, together about once in 12
  years), 27 are beasts (0.41), 24 are land (0.34) and 5 are sky (0.08). Three more come with the season's turn
  (an early spring, a snowless winter, an early cold), each in about one fitting turn in six, then at 35% a day.
- **Rarely.** A year with its own extreme comes about once in 12 years, and a once-in-a-lifetime season about once in
  19. A hungry hunter comes close once or twice in a hard winter. A pack's alpha shows itself at most once a month
  where a pack lives. Quakes are rare (about 0.02 a year), and 30% of them leave a mark. A landslide can come on
  hills after three wet days (4% a day). A mountain wakes once in 11 to 17 years on mountain land. The strange tree
  comes about 0.2 times a year, and newcomers drift in over years. The weather's time is about 0.3 of the three times
  a year.

### The groups as the code groups them

| Group | Defs and code | Pieces | A year, roughly |
|---|---|---|---|
| The weather day by day | `Weather/WeatherDynamics.cs` (forecasts, the game's choice leaned), `WeatherBook.cs` (the record, news), `RainWash.cs`, `Immersion/WeatherTouches.cs`, `Immersion/WeatherTalk.cs` | 5 spoken subjects, 8 forecast pools | every day |
| The seasons' turns and the odd years | `Weather/LandClimate.cs`, `ClimateMath.cs`, `ClimateDrift.cs`; the three events with `withSeason` | 4 turns, special weathers, a year's extreme, the drift | 4 turns; an extreme season about 1 in 10 |
| Weather events | 48 drawn IncidentDefs with the subject `weather`, the hail among them | 48 | about 0.77 |
| Disasters and after | `Weather/WeatherDisasters.cs`, `AfterStorm.cs`, `WeatherVisitors.cs` | quake, tornado, flashstorm, hail, flood, Dynamic Atmosphere's hurricane | with the disasters |
| The wild | `Nature/WildBook.cs`, `WildMigrations.cs`, `WildHunt.cs`, `WildWeather.cs`, `WildNumbers.cs`; `Beasts/GreatHerds.cs`, `PackAlphas.cs`, `BeastNemeses.cs`, `RegionLegend.cs` | | season news 4; great herds 1.2; hungry hunters 1 to 2 a hard winter |
| Beast events | 27 drawn IncidentDefs with the subject `beasts` | 27 | about 0.41 |
| The land's plants | `Nature/LandPlants.cs`, `LandRegrowth.cs`, `LandPasture.cs`, `LandSickness.cs`, `LandWater.cs`, `LandWet.cs` | | regrowth always; a sickness about once in 90 growing days; green or brown once a season |
| Land and sky events | 24 with `land`, 5 with `sky` | 29 | about 0.34 and 0.08 |
| Fields and harvests | `Fields/FieldWeather.cs` | frost harvest, sowing by the weather | each frost season |
| The ground | `Nature/GroundMarks.cs`, `GroundMap.cs`, `GroundWaking.cs` | quake marks, landslides, sinkholes, a mountain that wakes | rare |
| Newcomers, the strange tree, the ties | `Nature/Newcomer*.cs`, `StrangeTree*.cs`, `Ties*.cs` | | over years; about 0.2; when it holds |
| Rimfolk's animals of the land | `Animals/ResidentBeast.cs`, `OmenAnimals.cs`, `HerdStory.cs`, `StrangerAnimals.cs` | | a few in a colony's life (not measured) |
| The weather's time | `Rimfolk_Time_Weather` (`Defs/TimesDefs/Rimfolk_Times.xml:967`) | 1 time with variants | about 0.3 |
| The sky | `Integrations/SkyIndoors.cs`, `UI/Faces/SkyLight.cs` (Dynamic Atmosphere, by name) | | always, with the mod |
| The windows | `UI/WeatherPage.cs`, `UI/WeatherCharts.cs`, `UI/Window_Region.cs` | | whenever opened |

Of the 104 drawn events, 91 have answers, 13 write the journal, 32 give a thought (19 of them to the whole colony), 13
gather the colony (a gathering, feast, bonfire or procession), 2 show a land sight, 2 are remembered, 15 are data only
(`HappeningWorker_Setting`), and 31 name a place from a word list (`{PLACE}`). Two are retired (the pen raider and the
longest night). The older files (`Council_Events_Land.xml`, the storyteller's land events, rounds 2 and 3, the variety
round) do not read the living land; rounds 8, 9, 11 and 13 do.

### The four questions, per group

These were counted from the code: spoken lines (`Speech.Say`, `Together`, `WeatherTalk.SayBy`), Quiet Wonders calls,
thoughts, journal lines, chronicle entries and play-out jobs. "Has" means the group answers the question; "thin" means
it barely does.

| Group | On the map | Who reacts | What you can do | What follows |
|---|---|---|---|---|
| The weather day by day | has (rain washes the yard, breath and steam in the cold, a flinch at lightning, `WeatherTouches.cs:11-160`) | thin (five things are spoken of: the first snow, a heat wave, a cold snap, a warm spell, a storm, `WeatherTalk.cs:10-14`; rain, fog and a long wet spell get no line) | thin (a forecast is said, `WeatherDynamics.cs:459-495`, and nothing is done with it; only the weather page shows it, `WeatherPage.cs:1332`) | has (the record, news, the annals) |
| The seasons' turns | thin (the season moves the temperature and leans the weather; the turn itself is one spoken line from the reader) | partly (the reader; the elder on the record's trends, `LandClimate.cs:897-907`) | none (nothing to do at the turn) | has (the land's record, the annals, `LandClimate.cs:929`; the ties ask about an extreme, `TiesSeasons.cs:31-32`); nobody checks whether the reader was right |
| Weather events | has for most (91 of 104 have answers, many played out) | partly | has | thin (13 journal lines, 2 remembered; nothing keeps the place) |
| Disasters and after | has (a work party after each, `AfterStorm.cs`) | has | has | has (the chronicle, the annals) |
| The wild | has (herds, hunters, birds leaving and back, scavengers, grazers in deep snow) | thin among the colony's own animals: nothing in `Nature/` or `Beasts/` makes a tame animal notice a hunter, a herd or a scavenger | partly (the hunt; the herd brought in, `Arcs/Round9People.cs:655-690`) | has (the wild's numbers, the region's legend) |
| Beast events | partly; several pick their animal from a fixed list of names (R1) | partly | has | partly |
| The land's plants | has (withering, regrowth, the sickness, green and brown) | thin | partly (pasture, felling) | has (the land's book) |
| Land and sky events | thin: 31 name a place from a word list and nothing is there; the mushrooms and the desert bloom are not grown | partly | has | thin |
| Fields and harvests | has | has (the growers) | has | partly |
| The ground | has (the marks, rock chips, dust) | partly | partly | partly (a mark stays, unnamed) |
| Rimfolk's animals of the land | has | has | has | has |
| The windows | the weather page has charts and the forecast as one line of text; no portrait of the reader, no record of how often they were right, no year of hard seasons at a glance | | | |

## 2. Rule fixes first, whatever the order

### R1. The land's animals from the land and the full mod pool (S)

**Fixed** (7 December 2026, not released yet). The roles are `LandRolesMath` (`Nature/LandRolesMath.cs`, pure, linked
in the tests): a deer of the rut (a grazer of 0.6 to 2.8 body size, no predator, no bird, named a deer, elk, moose,
caribou, reindeer, stag, wapiti or antelope), an animal of the shore (a meat-eater of the water, no predator, with a
seal's body or named a seal, otter or walrus), a bird of the fields (a small plant-eating bird of the land, no water
bird, no predator) and a bear (a predator of 1.5 or more, named a bear). `WildLife.LandKind(map, role)`
(`Nature/WildBook.cs`) picks one of the land's own kinds that fits, weighted as the land keeps them (`LandKinds`, with
the biome's coastal animals for the seals at sea), and the names of before are the fallback
(`LandRolesMath.Fallback`). Checked against the `active` rows of `races.tsv`, in the player's game the rut can name the
deer, elk, caribou, moose, ancient deer, wastedeer and gigantelope (the Sanguine Deer, a predator, is left out); the
seals the seal, sea lion, walrus, otter and sea otter; the crows the crow, goose, wild goose, sparrow, bluebird, quail
and pheasant (the title is now "Birds on the new field", the text crows or geese by the kind); the fishing run's bear
and the bear's den the grizzly, polar, black and short-faced bear and the toxbear. The den now asks, as the fishing
run does, whether the season suits the bear (both use `HappeningWorker_FishRunning.Bear`).

- **Deepens**: the rut, the seals at the fishing ground, the crows in the young crop, the fishing run's bear and the
  bear's den.
- **What is wrong now**: each picks its animal from a short list of names, so the player's mods never take part and the
  land's own animals are not read.
  - The rut's hunt: `<kinds>Elk|Deer|Caribou</kinds>` (`Defs/IncidentDefs/Council_Events_Land.xml:568`). Active in the
    player's list and fitting: Odyssey's `Moose`, Elves' `DevDesigner_AncientDeer`, Sanguinary Animals'
    `pphhyy_SanguineDeer`, Waste Animals' `VAEWaste_Wastedeer`, Alpha Animals' `AA_Gigantelope`.
  - The seals: `"SeaLion", "Seal", "Otter"` (`Source/ColonyCouncil/Happenings/Workers_Round3.cs:291`,
    `HappeningWorker_R3Seals`). Missing: Odyssey's `Walrus`, Monterey Bay's `SeaOtter`.
  - The crows: `"Crow", "Goose"` (`Happenings/Workers_Round4.cs:112`, `HappeningWorker_R4ECrows`). Missing: Vanilla
    Animals Expanded's `AEXP_WildGoose`.
  - The bears: `Bear_Polar`, `Bear_Grizzly`, `AEXP_BlackBear` (`Happenings/Workers_Round2.cs:570`,
    `HappeningWorker_FishRunning`, and `:764`, `HappeningWorker_BearDen`). Missing: Megafauna's `ShortfacedBear`, Waste
    Animals' `VAEWaste_Toxbear`. The bear's den also does not ask whether the season suits the bear (`:765`), as the
    fishing run's does (`:571`).
- **The fix**: each asks the land first, by role, through `WildLife.LandKinds(map, test)` (`Nature/WildBook.cs:398`),
  which already reads the biome's own animals, the season and the wild's numbers. The roles: a deer-like grazer (a
  herd animal, not a predator, of a deer's size); a seal-like animal of the shore; a bird of the fields; a bear (a large
  predator that dens). The names above stay as the fallback, in that order, so a land without any keeps the event as
  it is now. Every name is checked against the `active` rows of `docs/player-mods/races.tsv`. The resident beast
  already reads the map's own animals and needs nothing.
- **On the map**: the animal the event names is one that lives on this land.
- **Harm**: none.
- **Files**: the four workers above, `Council_Events_Land.xml` (the rut), `Nature/WildBook.cs` (a small role test
  beside `LandKinds`), and tests.

### R2. The words matched to the map: the first snow, the rut, the birds (S)

**Fixed** (7 December 2026, not released yet). The first snow asks for snow falling or lying (`snow:1/2`) and for the
winter's first snow to be new (one of the last two days snowy after ten without, from the weather book's days,
`LandRolesMath.FirstSnowNew`), so its words stay true. It is not drawn while the calendar's first-snow day waits to
come round, nor within a day of that day or the weather talk telling it (`WeatherBook.FirstSnowTold`, saved;
`HappeningWorker_Setting.FirstSnowMayTell`). Its texts no longer say the snow came in the night or lies deep. The rut
asks for a deer of the rut with two or more of it on the map (`HappeningSetting.wild` "deer", `RutKind`), names it
and points the letter at the nearest; its hunt goes after that kind alone (`DilemmaEffect_HuntParty.eventKind`,
`PlayCarry.ChooseGame`'s `only`) and is greyed out while none of it can be hunted safely (the ancient deer, larger than
the game's safe hunt, never can). The birds come back only with the wild's flock: `WildMigrations.BirdsBack` keeps the
kind and the day (`WildBook.birdsBackKind`, `birdsBackTick`, saved), the event may come as the flock arrives (half the
time, by the good events' setting, in place of the flock's message) or in the three days after while some of it is on
the map, names the birds by kind, and says they were seen in the air only with Quiet Wonders on (`[birdsFly]`), heard
otherwise.

- **What is wrong now**:
  - **The first snow** (`Council_Evt_FirstSnow`, `Council_Events_Land.xml:609`) needs only fall or winter and at
    most 1 °C (`:617-624`). Its texts say snow came in the night and lies on every roof (`:633`), with no snow on the
    map. The real first snow is already told twice: by the weather talk, with lines in view, a journal line and
    children's play (`Immersion/WeatherTalk.cs:173-180`), and by the calendar's first-snow day, with games, a message
    and a journal line (`Calendar/ColonyCalendar.cs:679-708`). So the event can say snow fell when none did, and the
    first snow can be told three times.
  - **The rut** (`Council_Evt_Rut`, `:528`) needs no deer-like animal on the land. Its hunt then falls back to the best
    eating on the map (`PlayOut/PlayOutGroupEffects.cs:492-494`), so the words speak of stags and the hunters may bring
    back a muffalo.
  - **The birds come back** (`Council_Evt_BirdsReturn`, `:452`) shows its sight only with Quiet Wonders on
    (`Nature/QWLand.cs:598`). It does not read whether the birds left that winter, though the wild already sends them
    away in a cold winter and brings a flock of the land's own birds back in spring (`Nature/WildMigrations.cs`). Its
    titles name cranes and geese whatever the land has.
- **The fix**: the first snow asks for snow falling or lying (`<weather><li>snow:1/2</li></weather>`, the extension's
  own form) and is not drawn within a day of the calendar's first-snow day or the weather talk's (question 5). The rut
  asks for a deer-like kind on the land (R1) and names it. The birds' event comes only after a winter the birds left, as
  the wild's flock arrives, names the land's birds by kind, and without Quiet Wonders says they were heard, not seen.
- **On the map**: what the words say is there.
- **Harm**: none.
- **Files**: `Council_Events_Land.xml`, `Happenings/Workers_Setting.cs` (a check for the event's animal),
  `Nature/WildMigrations.cs` (the flock's arrival read), `Immersion/WeatherTalk.cs` and `Calendar/ColonyCalendar.cs`
  (the day it was told, read).

### Checked and sound

- **Speech is one sentence.** The 45 spoken pools the land and weather use pass the `ImmersionTests` rule (one sentence
  from the thirteenth character, at most 90 characters).
- **Harm comes only at the game's rate.** Every hurt here goes through the shared harm budget (`Harm.Roll`, `Injure`,
  `Ail`) under its own kinds (`HarmKinds.Ground`, `Wild`, `Dangers`, `Stampede`, `ColdNight`, `LandAilments`,
  `TooClose`), and each is shown where it happens. The hungry hunter is the clearest case (`Nature/WildHunt.cs:21-25`).
- **Every age.** Nothing is limited to one age. The weather is read by skill, or by a station of the colony's own means
  (`Stormproof_WeatherForecaster`, `NCWC_WeatherStation`, `NCWC_WindSock`, `Rimfolk_StormglassRod`,
  `Weather/WeatherDynamics.cs:39`), and the land events' texts carry `[lowtech]` and `[!lowtech]` forms
  (`Council_Events_Land.xml:312`, `:322-323`).
- **Quiet Wonders' effects.** The land's signs use them with the game's own as the fallback (`Nature/QWLand.cs`). The
  one without a fallback is the land sight, which is R2's birds.

## 3. Proposals, the most often met first

### 1. Rain, fog and storms, felt by the people (M)

- **Deepens**: the weather day by day (`Immersion/WeatherTalk.cs`, `Immersion/WeatherTouches.cs`), the most common thing
  on the land. Today the colonists speak of five kinds of weather; rain, fog and a long wet spell pass without a word or
  a sign on them.
- **On the map**: when a heavy rain starts, colonists outside at leisure or idle walk in under the nearest roof and
  stand at the door a while; those at work keep working (the game's own jobs are not broken off). A colonist who comes
  in soaked leaves wet steps on the floor for a few cells (`QW_FootprintWet`) and drips (`QW_Drip`), with the game's
  dust puff as the fallback. The first heavy rain after a dry spell brings someone out to stand in it for a moment, and
  children get a day to splash in the puddles (`QW_Splash`, the sound `QW_PuddleStep`), as they get two days of snow
  play after the first snow (`WeatherTalk.cs:12-14`). Fog at dawn: the one going out first carries a light, shown with
  the embers and smoke thread of `QWLand.Torch` (`Nature/QWLand.cs:544`), and the mist curls round them (`QW_Mist`). In
  a storm, a colonist at a window or door watches the lightning; those who dread storms already flinch. Quiet Wonders'
  own rain on the ground stays its own; Rimfolk adds only what the people do.
- **Who reacts**: the colonists in view say one line on rain after a dry spell, fog, and the fifth day of a wet spell
  (new pools beside the five, one sentence each). Animals in the open: a dog shakes off the water at the door
  (`QW_Drip`), penned animals stand under the barn's roof if it has one.
- **What you can do**: nothing to answer. A porch or eaves near the work give them somewhere to stand.
- **What follows**: a long wet spell is one journal line (the wet days are already read, `R11CCouncil.WetDays`);
  children's puddle play is a small habit, as the snowman is.
- **Harm**: none. The game's own soaked thought stays as it is.
- **Files**: `Immersion/WeatherTalk.cs` (the new subjects and the puddle play), `Immersion/WeatherTouches.cs` (wet
  steps, the watcher at the door), `Dilemmas/DilemmaWorkers_Round11Council.cs:351` (the wet days, already read),
  `Nature/QWLand.cs` (the torch), new pools in `Defs/FlavorPoolDefs`.

### 2. A forecast the colony acts on (M)

- **Deepens**: the forecast (`Weather/WeatherDynamics.cs:459-495`). The best reader says what weather comes two to eight
  hours before it changes, right as often as their skill allows, and the weather page shows the line. Nothing is done
  with it.
- **On the map**: when the forecast is a storm, hail, snow or a cold snap, the colony gets ready in the hours left, with
  the work parties it already has: the herd is walked into the barn or the pen (the herd-home party,
  `PlayOut/PlayOuts.cs:118`, `Animals/HerdHome.cs`), and before hail or a frost the growers bring in what is ripe (the
  frost harvest's party, `Fields/FieldWeather.cs`). The reader says the forecast where they stand and goes to the work.
  When the forecast was wrong, the reader says so (`Council_Pool_SayForecastWrong`, `WeatherDynamics.cs:454`) and the
  herd goes back out in the morning.
- **Who reacts**: the herdmaster and the growers; the animals go in on the rope.
- **What you can do**: by the player's choice (question 2): the colony does it on its own, with a setting; or the
  forecast message carries a button to send the party; or it stays a line.
- **What follows**: the weather record counts the reader's forecasts and how many came true (two small numbers in
  `WeatherBook.dyn`, with a model in `Tools/save_estimate.py`). A forecast that saved a harvest from hail is one
  journal line and a good thought for the reader.
- **Looks**: the forecast line on the weather page becomes a strip: the reader's portrait, the coming weather's icon
  from the page's own set, five small pills for their last five forecasts (right or wrong), and what the colony did
  ("the herd brought in"). A preview image first, as with the weather tab.
- **Harm**: none.
- **Files**: `Weather/WeatherDynamics.cs`, `Weather/WeatherBook.cs`, `Fields/FieldWeather.cs`, `Animals/HerdHome.cs`,
  `PlayOut/PlayWork.cs`, `UI/WeatherPage.cs`, `Weather/WeatherPageMath.cs`.

### 3. The season's turn, seen on the land (S to M)

- **Deepens**: the seasons' turns (`Weather/LandClimate.cs`). Four times a year a season begins with a character, and
  the reader says what kind it looks like. The turn has no event of its own in the code (nothing listens to
  `LandClimate.SeasonBegan`); it is one line said wherever the reader stands.
- **On the map**: on the first morning of a season the reader walks to the edge of the home area, looks out over the
  land for a moment, and says the season's line there. Around them, in view, the season shows itself in a few of the
  land's signs: in spring `QW_Pollen` and `QW_Butterfly`; in summer `QW_Dragonfly` over water and `QW_Hopper` in the
  grass; in fall `QW_Leaf` and `QW_Seed` off the trees; in winter `QW_SnowClump` dropping from branches after snow. The
  season's character adds its own: a wet season's first rain rings the standing water (`QW_RainRing`); a dry one raises
  dust behind walkers on bare ground (`QW_RunDust`). The game's own leaves and dust puffs are the fallback.
- **Who reacts**: a child or a friend may walk out with the reader (`Together`); the elder's remark on the record
  (`LandClimate.cs:897-907`) is said to them there.
- **What you can do**: nothing to answer.
- **What follows**: at the season's end the reader says whether they read it right (the guess is already kept,
  `LandClimate.cs:1011`). The count goes into proposal 2's record.
- **Looks**: the weather page shows the season as a card: its character as a coloured pill, the reader's portrait and
  their guess, and at the end "right" or "wrong".
- **Harm**: none.
- **Files**: `Weather/LandClimate.cs`, `Nature/QWLand.cs`, `Integrations/QuietWondersFxMath.cs` (the new fleck names),
  `UI/WeatherPage.cs`.

### 4. The colony's animals and the wild (M)

- **Deepens**: the wild on the map (`Nature/WildHunt.cs`, `Beasts/GreatHerds.cs`): the hungry hunter at dusk (one or two
  a hard winter), the great herd crossing (about 1.2 a year) and the scavengers at a carcass. Today only the colonists
  see these; the colony's own animals do not notice them.
- **On the map**: when a hungry hunter comes close, the colony's tame animals in the open that can see it lift their
  heads. One trained to Release, or a Territorial one by Animal Traits (the trait is already read in
  `WildHunt.cs:33`), gives its own call and stands between the hunter and the pens; the penned animals bunch at the far
  side of the pen (`QW_RunDust`). When a great herd crosses, the colony's grazers of the same kind call and press to
  the fence toward it. Scavengers at a carcass near the home area are barked at and stay at its far side.
- **Who reacts**: the colony's animals, and their keeper, who comes out to see what the noise is (one line).
- **What you can do**: the hungry hunter's message carries a button to bring the herd in (the herd-in work party of
  `Arcs/Round9People.cs:655-690`).
- **What follows**: an animal that stood between the hunter and the herd gets a line in its book
  (`Animals/AnimalBook.cs`) and its keeper a good thought; the hunter leaves sooner when faced (question 6).
- **Harm**: none added; the hunter's own chance at someone alone stays as it is (`HarmKinds.Wild`).
- **Files**: `Nature/WildHunt.cs`, `Beasts/GreatHerds.cs`, `Animals/AnimalVoices.cs`, `Animals/AnimalTempers.cs`,
  `Animals/AnimalBook.cs`, `Animals/HerdHome.cs`.

### 5. The wild's events read the wild's book (M)

- **Deepens**: the 27 beast events and the land events with animals in them (the rut, the birds, the seals, the crows,
  the bear's den, the fishing run), after R1.
- **On the map**: the event's animals are on the map. Where the land has the kind but none is in view, a few come in
  from the nearest edge, as the great herds do. In the rut two males circle and call, then fight briefly with the game's
  own melee (question 4), then part; the herd grazes on. The crows land in the young crop that the event names
  (`HappeningWorker_R4ECrows.Seedlings`), and the seals haul out on the shore by the fishing ground, as now, with the
  land's own kinds.
- **Who reacts**: the land's hunters follow a rutting herd as they follow a great herd (`WildHunt.cs:16-18`); the
  colonists at nothing pressing stop to watch, as for the great herds (`Beasts/GreatHerds.cs:25`, `:211`).
- **What you can do**: as now (hunt, watch, leave them).
- **What follows**: the wild's book counts what the colony did. A hunt in the rut means fewer young the next spring
  (`Nature/WildNumbers.cs`); geese left alone in a cold year come back in more numbers. A great stag that got away
  can join the region's legend (`Beasts/RegionLegend.cs`).
- **Harm**: the wild animals' fight hurts only them. Nobody of the colony is put at risk by it.
- **Files**: `Happenings/Workers_Round2.cs`, `Workers_Round3.cs`, `Workers_Round4.cs`, `Council_Events_Land.xml`,
  `Nature/WildBook.cs`, `Nature/WildNumbers.cs`, `Beasts/GreatHerds.cs` (the edge entry, shared).

### 6. The sight the words name: a real place, real plants (M)

- **Deepens**: the land and weather events whose words name a place or a sight (31 of the 104 name a place from a word
  list, such as "in the woods to the east", `Council_Events_Land.xml:600`).
- **On the map**: `{PLACE}` is chosen from the map. The event looks for a spot that fits the word's tag (a wooded patch
  for `[forest]`, a bank for `[river]`, marsh for `[swamp]`, rising ground for hills), takes the words that fit what the
  map has, points the letter at it, and the play-out goes there. Three sights are grown or shown:
  - **Mushrooms after rain** (`Council_Evt_MushroomFlush`, `:13`): a ring of the land's own wild fungus in that spot for
    the days the event lasts, where the biome has one (read from its wild plants at run time; the catalogue's active
    rows include the game's `Agarilux` and `Bryolux`, Alpha Biomes' `AB_Agarilux` and `AB_Glowstool`, ReGrowth 2's
    `RG_SychiCap`). The picking still finds `RawFungus` as now. Where the biome has none, the words say only what is
    found (question 3).
  - **The desert bloom** (`Council_Evt_DesertBloom`, `:194`): the biome's own wild flowers sown thick in that patch
    (the game's `Plant_Astragalus` in its deserts, ReGrowth 2's `Plant_DesertDandelion`), with `QW_Butterfly`,
    `QW_ButterflySwallowtail` and `QW_Bee` over it for its days.
  - **The long rains** (`Council_Evt_LongRains`, `:282`): its words say the roofs leak (`:310-312`); a few drips fall
    in two or three rooms under a thin roof (`QW_Leak`) until the "patch every roof" answer has been played.
- **Who reacts**: colonists passing look at the bloom or the ring for a moment; a child picks a flower.
- **What you can do**: as now (pick, gather, go there).
- **What follows**: the place keeps a name when the colony gathered there (proposal 7).
- **Harm**: none. The bitter mushroom stays a risk told in words, as now.
- **Files**: `Happenings/Workers_Setting.cs` (`{PLACE}` from the map), `Council_Events_Land.xml` (the places' tags),
  `Nature/LandPlants.cs` (the short-lived planting), `Nature/QWLand.cs`.

### 7. Places the land made, named and gone back to (S to M)

- **Deepens**: the colony's named places (`Places/PlaceNames.cs`, `PlaceNameMath.cs:17`: a god seen, the first grave, a
  gathering by a grown tree, a gate that held, a flood), the ground's marks (`Nature/GroundMarks.cs`) and the land
  events' gatherings.
- **On the map**: two more reasons give a place its name. A land event the whole colony went out for (a gathering, a
  bonfire, a procession, the ice fair) names its spot ("the stag ridge", "the mushroom wood") when it went well; a
  quake scar, a landslide or a sinkhole that took a wall or a field is named for it. The name shows on the map as the
  others do, and fades when the place is gone.
- **Who reacts**: a colonist who was there walks out on a free hour and stands a moment (`QWPeople.Remembered`,
  `Integrations/QWPeople.cs:205`); at supper the place is brought up, as the others are (`PlaceNameMath.cs:43`).
- **What you can do**: nothing new.
- **What follows**: the next time the same event comes, its `{PLACE}` prefers the named place ("at the stag ridge, as
  last year"); the next quake's line names the old scar.
- **Harm**: none.
- **Files**: `Places/PlaceNames.cs`, `Places/PlaceNameMath.cs` (two kinds), `Nature/GroundMarks.cs`,
  `Happenings/Workers_Setting.cs`, `Integrations/QWPeople.cs`.

### 8. A hard season remembered by name (S)

- **Deepens**: the land's record and its extremes (`Weather/LandClimate.cs`): a season far from the usual (about one in
  ten), a year's own extreme (about once in 12 years), once in a lifetime. Today the annals keep it (`AnnalsPart`,
  `:929`), the ties ask about it, and the elder remarks on the trends.
- **On the map**: when a hard season ends, the colony gives it a name as people would ("the hungry winter", "the year of
  floods"), kept with its year in the land's record (`st.came`). The next time a season of that kind begins, the
  reader's line names the last one ("it looks like the winter of 5503 again"), and a colonist who lived through it may
  tell a newcomer about it once.
- **Who reacts**: the reader, the elder, those who lived through it.
- **What you can do**: nothing to answer.
- **What follows**: the name goes into the chronicle and the annals.
- **Looks**: the weather page's years show each hard season as a pill on a line of the years, in the season's colour,
  with its name on hover.
- **Harm**: none.
- **Files**: `Weather/LandClimate.cs`, `Weather/ClimateMath.cs`, `UI/WeatherPage.cs`, `Weather/WeatherPageMath.cs`, new
  pools for the names (one sentence each).

## 4. Mods that would help

These come first from the player's list (`docs/player-mods/mods.tsv`, `active` rows):

- **Quiet Wonders** (`choco.quietwonders`, active; 1.6, 1.7): these of its effects are not used by Rimfolk yet and fit
  here: `QW_FootprintWet`, `QW_RainRing`, `QW_Leak` (proposals 1, 3, 6), `QW_Dragonfly`, `QW_Hopper`, `QW_SnowClump`
  (proposal 3), `QW_ButterflySwallowtail` (proposal 6). `QW_FurTuft`, `QW_WetSand`, `QW_FootprintShore` and
  `QW_Drift` are left for later rounds.
- **The animal mods already active**, for R1 and proposal 5: Odyssey (`Moose`, `Walrus`, `Crow`), Megafauna
  (`spino.megafauna`, 1.3 to 1.6: `ShortfacedBear`), Animals of Monterey Bay (`ezfi.montereybayaquariumanimals`, 1.6:
  `SeaOtter`), Vanilla Animals Expanded (`AEXP_WildGoose`, `AEXP_BlackBear`) and its Waste Animals
  (`VAEWaste_Wastedeer`, `VAEWaste_Toxbear`), Sanguinary Animals (`pphhyy_SanguineDeer`), Alpha Animals
  (`AA_Gigantelope`).
- **The plant mods already active**, for proposal 6: ReGrowth 2 (`regrowth.botr.core`, 1.5 to 1.7:
  `Plant_DesertDandelion`, `RG_SychiCap`), Alpha Biomes (`sarg.alphabiomes`: `AB_Agarilux`, `AB_Glowstool`).
  Vanilla Plants Expanded - Mushrooms (`vanillaexpanded.vplantsemushrooms`, 1.5 to 1.7) grows its mushrooms in the dark
  as crops, not wild after rain, so it is not drawn on for the flush.
- **Animal Traits System** (`luved.animaltraits`, active; 1.6, 1.7): the Territorial trait, already read, picks the
  animal that stands up to the hungry hunter (proposal 4).
- **RimKeeper - Wild Animal Procreation** (`keepercraft.rimkeeperanimals`, active; 1.5 to 1.7): the wild breed on their
  own, so the fewer young after a hunt in the rut (proposal 5) are real with it; without it the wild's numbers carry it.
- **Dynamic Atmosphere** (`astryl.DynamicAtmosphere`, Workshop 3808191148): already read for the sky indoors, the
  portraits' light and its hurricane as a disaster. It is not in the catalogue's `mods.tsv`, so its version and upkeep
  were not checked anew. Nothing here needs more of it.
- **Medieval Total Rim: Animals** (`athelas.medievaltotalrim.animals`, in the list but switched off; 1.6, 1.7, Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056): more game animals for the rut and the hunts if
  the player turns it on. Its defs would need to be in the catalogue first.
- **Thunderstorm** with **Ambience Core** (new; Workshop
  https://steamcommunity.com/sharedfiles/filedetails/?id=3278460897 and
  https://steamcommunity.com/sharedfiles/filedetails/?id=3835975372; 1.4 to 1.7 at the last research,
  `docs/design/living-land-life.md:210-213`): the sound of wind, rain and storms, which Rimfolk cannot make. It would
  carry proposal 1 by ear. Not checked anew.

No other new mod is needed for these proposals. There was no web search this round, so upkeep was not checked anew.

## 5. Questions for the player

1. **Which comes first?**
   - The rule fixes with proposals 1 to 3 (rain and fog felt, the forecast acted on, the season's turn): what the player
     meets every day and every season.
   - The rule fixes with proposals 4 and 5 (the colony's animals and the wild, the wild's events).
   - The rule fixes alone first, the rest after.
   - Recommended: the rule fixes with 1 to 3 in one round, as these are met most often and the fixes are small.
2. **The forecast: may the colony act on it by itself?**
   - Yes: on a storm, hail, snow or cold forecast the herd is walked in and the ripe crops brought in, as a work party,
     with a setting to turn it off.
   - As advice: the forecast message carries a button to send the party.
   - Told only, as now.
   - Recommended: yes, by itself, with the setting.
3. **Mushrooms after rain and the desert bloom: real plants?**
   - Real plants of the land's own kinds for the event's days, where the biome has them; else the words say only what
     is found.
   - A look only: Quiet Wonders' signs where the words point, and the finds as now.
   - The words rewritten to what the map has, with nothing grown.
   - Recommended: real plants of the land's own kinds.
4. **The rut: may the two males fight on the map?**
   - Yes, briefly, with the game's own melee between the two wild animals; it can hurt them, never the colony.
   - They only circle and call.
   - Leave the rut as words and the hunt.
   - Recommended: yes, briefly.
5. **The first snow, told up to three times**
   - Keep the event, let it come only with snow on the map, and not within a day of the calendar's first-snow day.
   - Retire the event; the weather talk and the calendar's first-snow day stay.
   - Keep all three as they are.
   - Recommended: keep the event with real snow, told once.
6. **An animal facing the hungry hunter**
   - It calls and stands between, and the hunter leaves sooner; no new hurt.
   - It may also be bitten, at the harm budget's rate, shown with a message.
   - The animals only look up.
   - Recommended: it calls and stands between, with no new hurt.
