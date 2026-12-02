# Review of the weather (RWE, 2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", and their standing request for
reviews: "testing whether everything works properly as intended, whether it actually has also impacts on the game ...
whether ... existing content ... can be just further enhanced". The living land's climate (`Weather/LandClimate*`,
`ClimateDrift`, `ClimateMath`) was reviewed in 0.348.0 (`docs/review-living-land.md`); the rest of the weather never was:
weather that changes like weather (`Weather/WeatherDynamics*`, since 0.16.0), the weather record (`WeatherBook`,
`WeatherMath`), the disasters' work parties (`AfterStorm*`, `WeatherDisasters`), the rain's washing (`RainWash`), the weather
in the colony's dealings (`WeatherVisitors`), the weather mods (`Integrations/WeatherMods.cs`), and with them the hail
(`Happenings/Workers_Nature.cs`), the weather's talk and touches (`Immersion/WeatherTalk.cs`, `WeatherTouches.cs`), how it
reads with Dynamic Atmosphere's sky (`Integrations/SkyIndoors*`) and Quiet Wonders. The fixes are kept by
`Tools/Tests/ReviewWeatherTests.cs`.

## What was checked

- **The code**, read through for real faults: weather stuck (a forced weather that never gives way, one weather held over the
  game's or another mod's every tick), weather in a vacuum, a disaster that hurts outside the shared harm budget or without a
  cause on the map, an after-storm party or the rain's washing acting under a roof, the record growing without end, passes
  that throw or run heavily, saved references.
- **Every weather def** the game, its DLCs and the player's enabled mods have (70, read from their own files: Core, Anomaly,
  Odyssey, Seasonal Weather, ReGrowth, Alpha Biomes, Vanilla Events Expanded and Landmarks, A RimWorld of Magic and the
  others), and Dynamic Atmosphere's two (read from the files the player sent on 28 November), each as Rimfolk reads it.
- **The player's newest save** (Eastern Menistan, read as data only): the weather book of its rainforest home (day 25 of
  5500), the map's weather (clear for 14 hours of 24), no condition running. Read back as the code reads it: 25 days and a
  season kept, the records (the hottest 55 °C in a heat wave in its first week, before records count), one flood counted
  for the year, no forecast pending (`forecastDuring` Windy, nobody held to it), no pulls. Sensible, and bounded.
- **The work on the clock** (`python3 Tools/perf_audit.py`): every weather pass is far down the list (the hourly record
  about 1,900 units, the hail's touches 35,000 while it falls, the temperature's postfix nothing measurable); nothing heavy.
- **The rates** at the defaults (the table below) and **the words** of every weather piece against what it does on the map.

## What was found and changed

1. **The game's rains were read as special weathers, so nothing Rimfolk does with rain reached rain.** A weather "with a
   mood of its own" counts as special and is left alone (a pall, blood rain); but the game's own rain, its thunderstorm,
   its foggy rain, Odyssey's torrential rain and sandstorm, and nearly every mod's rain carry the game's ordinary mood for
   being out in it (soaking wet; ReGrowth's wet; the blowing sand). All of them were special since 0.16.0. What that did:
   - the dynamics never weighed rain: wet spells didn't hold, a long dry spell never broke with rain or a storm, a
     tropical land had no wet season, the year's lean, the season's character (the living land's climate), the events'
     pulls ("the long rains bring rain") and a drought's "never more rain" all missed the rain;
   - no rain and no rainy storm was ever foretold (only clear skies, fog, snow and dry lightning were): in a rainforest
     four weather changes in ten went unforetold;
   - every land read itself as a dry one (no rain of its own), so a clear night was the desert's 3 °C colder instead of
     1.5 (0.9 in a humid land), a sunny day 1.5 °C warmer instead of 0.5, rain on a warm afternoon cooled nothing, and the
     land's climate could send a once-in-a-lifetime deluge to any land and dust to a humid one;
   - everything that looks for the land's rain found none: a god's answer of rain or a rainy storm, the rite's rain at
     first light (the ties), the Stormglass Conclave's drought broken (it never came on a map whose rains were all
     special), Bellwether's horn child before rain; a god's stirring and the storm tower's watch missed rainy storms.

   Now the ordinary moods (`WeatherDynamicsMath.OrdinaryMoods`) don't make a weather special; a very bad weather that isn't
   a storm (blood rain, acid, psychic rain, a long night) and one whose name says toxic or acid still are
   (`WeatherDynamicsMath.Special`). Odyssey's torrential rain, at the game's ordinary rain rate, is read as a downpour by
   its name, worker or overlay (`Torrential`), so it is never made likelier; a sandstorm without lightning is dust, not a
   dry storm. The test reads 36 of the defs with their own values: every one of the game's rains is rain or a storm now,
   every event weather still special. Over sixty simulated years a rainforest's rains come in spells (4.6 days against
   the game's 3.1) and in a wet season, with about the rain the game alone gives.
2. **The choice was weighed on the biome's list, not the game's.** The shares that keep the ordinary weathers' chance
   together counted the biome's raw weights, while the game chooses among its own list (with Odyssey's tile weathers) and
   weighs each by the rain held off, fifteen times the rain on a big fire and the conditions' factors. Now the shares are
   worked out on the game's own list and weights (`WeatherDynamics.Choices`, the game's `CurrentWeatherCommonality` asked
   with the factors empty), and a wrong forecast names another weather that could come now by the same weights.
3. **The weather record ran on a home in orbit.** A gravship's home in a vacuum kept a weather record by the hour: the
   void's cold as "the coldest night since the colony came", seasons named for it (and the believers saying whose doing
   it was), the rain's washing, the disasters' look. Now a map with no weather of its own (in a vacuum, a pocket map) keeps
   none (`WeatherBook.HasWeather`); its weather was already never chosen or foretold there.
4. **Snow washed the yard.** The game's snows carry a rain rate of 1, so Rimfolk's extra washing ran in every snowfall,
   and ReGrowth's drizzles (half a rain) washed too, though the setting says a drizzle adds nothing. Now neither does
   (`WeatherMath.WashChance`); the setting's words say "a drizzle or falling snow adds nothing".
5. **A forecaster who died or was let go stayed.** The one who foretold the weather was saved by reference even once gone
   from the world, and the Overview kept "Hector expects rain" after Hector died. Now one gone from the world isn't saved,
   and a dead or gone forecaster's word is dropped (the weather already rolled still comes).
6. **A hurricane wasn't a storm.** Dynamic Atmosphere's hurricane and its outer bands, and Vanilla Psycasts Expanded's,
   have no "storm" in their names, so a trade caravan didn't wait one out, a camp didn't leave, the record didn't count
   its hours and nobody remarked on it rolling in. `Flavor.IsStorm` takes "hurricane" now.

## Improvements

7. **The hail's green sky.** Its letter says "the sky over the hills has turned a sickly green" and its description "seen
   coming first in a green sky", but nothing showed it. Now the sky turns green while the hail is coming and grey-green
   while it falls, by day (`SkyTint.Hail`; colors only, as the comet's and the warm spell's: nothing grows or works
   differently, and it stands aside for any other condition's sky).
8. **Quiet Wonders at the hail** (left to the weather by the sweep, `docs/quiet-wonders-sweep.md`): hailstones bouncing up
   off the open ground in view and lying a moment (its rock chips in the ice's colour), and a burst of white where the hail
   knocks a crop back; the game's pings when it shows nothing.
9. **Quiet Wonders in the weather's touches**: breath in the cold is its steam, small; the steam off an outdoor fire's pot
   and from the sauna's door is its steam, and a cloud of its vapour when the sauna's door stands open; the game's air
   puffs when it shows nothing. Both listed in `docs/quiet-wonders-land.md`.

## How often, at the defaults

Per year at one home. The weather's own numbers are from the tests' simulation (`WeatherDynamicsTests`, the game's weights
on its lands, a hundred years); the events' from Rimfolk's half of the storyteller's everyday events (about 6 a year of
12.5) shared by 505 of Rimfolk's events (base chance 361 together) and the game's and the mods' own half.

| What | Comes from | The game alone | With Rimfolk (as fixed) | Read before the fix |
|---|---|---|---|---|
| Wet days, temperate forest | the game's choice, weighed | 8.4 | 8.7 | 8.7 (rain not weighed) |
| Rain begun / storms begun / fog begun, temperate forest | the same | 3.5 / 1.6 / 1.7 | 3.9 / 1.6 / 1.7 | 3.6 / 1.6 / 1.4 |
| Wet days, tropical rainforest (no Seasonal Weather) | the same | 30 | 33, in a wet season | 31, no wet season |
| A rainforest's wet spell (mean days) | the same | 3.1 | 4.5 | 3.3 |
| Weather changes foretold (a reader at home) | the forecast | none | all but special: 44 of 44 temperate, 48 of 48 rainforest | 39 of 44, 28 of 47 |
| Rimfolk's hail | an event, 0.8 of 361, spring to fall, 12 open crops | none | about 0.01 to 0.02 (once in 50 to 100 years) | the same |
| Rimfolk's warm spell, firefly nights, comet | events, 0.7, 1.0, 0.7 | none | about 0.01 to 0.02 each | the same |
| The game's flashstorm, heat wave | the game's events, 0.4, 1.0 | about 0.15, 0.5 | about 0.07, 0.2 (the game's half of the pool) | the same |
| Seasonal Weather's earthquake, wildfire | its events, 0.1, 0.15 | about 0.04, 0.06 | about 0.02, 0.03 | the same |
| Odyssey's seasonal flood | its event, 3.0, a flooding tile | about 1 where it can come | about 0.5 | the same |
| A work party after a disaster | one each, when there is work | none | as the disasters, a few hours of 4 people | the same |
| The rain's washing | each hour of rain | the game's own | and 15 % a layer an hour more | also in snow and drizzle |
| A caravan waiting out a storm | a storm in its last 8 hours | none | once a visit, half a day | hurricanes missed |

What would never come: **Rimfolk's hail**, about once in 50 to 100 years at the defaults, as rare as the average of
Rimfolk's 505 everyday events, five times rarer than the game's flashstorm. Its green sky, the party after it, the hail's
line in the annals and Quiet Wonders' hailstones are seldom seen. Left as it is here (a rate across the events' pool is the
lead's call); to make it about as common as the game's flashstorm its base chance would be about 4. Nothing is too frequent:
the forecast speaks only when its reader is in view and free, once a weather; the records' news comes once in two days at
most.

## Each piece's words against what it does

- **The dynamics** (the setting's words: spells that hold and break, a dry spell broken by rain and in the warm by a storm,
  fog after a clear night, a cold front's snow, the events' pulls, a tropical wet season, the special weathers left alone):
  true now for rain as for the rest; before the fix only the clear skies, fog, snow and dry lightning followed them.
- **The temperature** (up to 3 °C cooler under rain on a warm day, colder on clear nights, twice in a dry land, less in a
  humid one): true now; before, every land was the dry one and rain cooled nothing.
- **The forecast** ("Hector expects rain", right seven times in ten for a fair hand, held to unless it can't come): true;
  rain and rainy storms are foretold now.
- **The record** (the coldest night, the hottest day, the longest rain and dry spell, a season set against last year's, one
  named when far from usual, the first snow): true, and only on a map with weather of its own.
- **The hail** (a green sky first, the ripe crops brought in, crops knocked back and young ones flattened, a bruise from a
  stone for one or two caught outside at most, through the shared harm budget, a helmet turns it, nothing under a roof):
  true, with the green sky now shown.
- **The work parties after a disaster** (the builders round the roofs and walls after a quake or tornado, the growers
  after a flashstorm and hail, the haulers after a flood; only where there is something to do; the chronicle when done):
  true. The flood's party hauls whatever lies about (the game's own hauling); its words are of what the water left.
- **The rain's washing** (blood, dirt and the like off the open ground, faster the harder it rains, nothing under a roof):
  true now that snow and drizzle don't wash.
- **The firebreak** (Seasonal Weather's wildfire season, a dry windy day, brush up to the home area; one button marks the
  strip for cutting): true.
- **The caravan waiting out a storm, the mission slowed by snow**: true, hurricanes counted now.
- **The weather mods**: Stormproof's heat dome and polar front talked about as a heat wave and a cold snap, its storms send
  a camp away; Weather is kinda cozy's pluviophile never dreads storms; a strike on SS Lightning Rod's rod gets a word; a
  tornado is written down; Quiet Wonders' own fireflies take the place of Rimfolk's. None of these mods is in the player's
  list now but Quiet Wonders; each reads its mod by name and does nothing without it.

## Dynamic Atmosphere and Quiet Wonders

Dynamic Atmosphere (in the player's save) draws its sky from the game's weather and conditions; Rimfolk weighs the game's
choice and never draws weather, so the sky shows whatever weather comes, rain spells and the wet season included. Its
hurricane forces its own weather: the forecast stands aside while any condition forces the weather, the dynamics don't
weigh a forced weather, and the hurricane now counts as a storm. Its sky layers over roofed rooms are kept out by
`SkyIndoors` as before; the hail's green, the comet's and the warm spell's tints are the game's sky colors, which its
layers sit on, and none of its tags match Rimfolk's conditions, so nothing is drawn twice. Quiet Wonders' own dripping
eaves after rain are its own; Rimfolk adds nothing there.

## What was left, and why

- **The hail's rate** (above): flagged for the lead.
- **Dynamic Atmosphere's hurricane as a disaster** with a work party after it and a line in the annals, as the HANDOFF's
  note of 28 November suggests ("its hurricane conditions could join the climate's extremes, the chronicle"): a new
  feature, so proposed, not built. Its hurricane does no damage of its own (no strikes), so a party would mostly find
  nothing to mend.
- **The flood's party** sets out whenever anything needs hauling anywhere (nearly always): it hauls with the game's own
  jobs for a couple of hours; harmless, left.
- **The firebreak's brush kept between games** by the map's number (a stale list's plants are unspawned and skipped):
  harmless, left.
- **The weather's choice under Seasonal Weather**: it swaps the biome's lists by season, and the game's list reads the
  season's; the dynamics weigh whatever is there. Worth a look in the game with its dev weather log.

## Not tried in the game

All of the above is checked by the build, the def validator, the tests and the text checks only. Worth a look: the
dev mode's weather chances (`LogWeatherChances`) on a rainforest after a few wet days (rain likelier) and after ten dry
ones (rain and storms likelier); a forecast of rain on the Overview's Weather card; a god's rain or the rite's rain; the
temperature readout on a clear night (a degree and a half down, not three); the hail's green sky in daylight and the
hailstones with Quiet Wonders on; the breath and the steam on a cold morning; a home in orbit's Overview (no weather lines).
