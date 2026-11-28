# The living land: the ties (E1, E2)

The player's picks of 28 November 2026 (`docs/HANDOFF.md`, "nature, the biosphere, weather, climate and geology made
dynamic and meaningful"), the last two of the "E" row, built on the climate (`docs/design/living-land.md`, `LandClimate`),
the land (`living-land-land.md`, `Nature/Land*`) and the ground (`living-land-ground.md`):

- **E1 The gods in the seasons.** A season's character, a year's extreme or a once-in-a-lifetime weather is something the
  colony may read as a god's temper ("some say Helios is angry" in a drought summer, Selene in a long winter), kept in the
  colony's book of the gods; rites and offerings are asked for in a drought or a long winter. Never shown as numbers; a god
  is named only as the colony knows it.
- **E2 Council questions about the land.** The old tree to fell or keep, a field to rest, how much to hunt in a lean year,
  sharing water in a drought, a beast new to the land, and more, each read from `LandClimate`, the land's record and the map,
  each answer playing out on the map. The sick wood (`Rimfolk_Land_SickWood`) was already there; the strange tree and its
  question are the newcomers' part (`Nature/StrangeTree*`), not this one.
- And `LandWet.SeasonWet` reads the climate, as its note asked.

Code: `Source/ColonyCouncil/Nature/Ties*.cs` (`TiesMath` the pure rules, tested in `Tools/Tests/LivingTiesTests.cs`;
`TiesBook` what is kept and its hour; `TiesSeasons` E1; `TiesLand` what the questions read from the map; `TiesCouncil` the
questions' workers and effects; `TiesDebug` dev actions). Defs: `Defs/DilemmaDefs/Rimfolk_Ties_Dilemmas.xml`,
`Defs/FlavorPoolDefs/Rimfolk_Ties_Pools.xml`. Words: `Languages/English/Keyed/Rimfolk_Ties.xml`. Almanac: "The land at the
council, and the gods in its seasons" in `Almanac_Council_Weather.xml`. Edits elsewhere, each small and marked: the keeper's
reading (`Gods/GodTemper.cs`), the gods' nearness (`Gods/GodNear.cs`), `Nature/LandWet.cs`, the clock (`Lean/Sched.cs`,
`Lean/PassClockMath.cs`), and the tools that list play-outs, placeholders and saved lists.

## E1: the gods in the seasons

**What was there.** Once in a lifetime already had a believer's word on whose sign it was (`LandClimate.SignOfGods`, through
`GodHands.Show`); a named season, at its end, had the believers say whose doing they took it for and, a year on, the council
asked to keep a day against it (`Gods/Among/SeasonGods.cs`, `Rimfolk_Dlm_SeasonDay`); the gods' hands in the game's droughts,
cold snaps and heat waves (`GodHandsMath`); the keeper's reading of each god's temper in words (`GodTemper`). Nothing read a
season's or a year's extreme while it lasted, and nothing asked for a rite in one. This part adds that, through the same
doors.

**A season read.** When the climate tells a season's or a year's extreme (`LandClimate.ExtremeBegan`, once the land shows it),
`TiesMath.ReadingOf` says how the colony may read it: the gods tied to it (the first is whose hand it is in the gods' hidden
history), an anger, a gift or a sign, and its tag for the lines:

| The season | Read as | The gods tied to it | What it is to the colony |
|---|---|---|---|
| A dry or very dry season | an anger | Helios, Murmur | a drought |
| A wet or very wet season | an anger | Murmur, Cirrus | wet |
| A hot summer | an anger | Helios, Smoulder | heat |
| A warm spring or fall, a mild winter | a gift | Helios, Selene | mild |
| A cold or hard winter | an anger | Hush, Selene | a long winter |
| A cold summer, a late spring, an early winter | an anger | Selene and Hush, Hush and Selene | a long winter |
| A winter of deep snow | an anger | Hush, Cirrus | a long winter |
| A winter with almost no snow | a sign | Hush, Selene | mild |
| A year without a summer | an anger | Selene, Helios | a long winter |
| A dry year | an anger | Helios, Murmur | a drought |
| A year of heavy rain | an anger | Murmur, Cirrus | wet |

It goes through the gods' hands (`GodHands.ShowWith`), within their quiet spells (a god 20 days, a home 4) and at 85 in 100:
the believer who believes most says over their head whose anger (or gift) they take it for, by the name they know it by,
maybe another god than the hidden one (`GodLoreMath.Attribute`), or "something" when they know of none; a scoffer near them may
answer; the colony's book keeps what they saw and said, and what the believer now holds the god loves or hates
(`GodLore.Saw`, `Inferred`, `Disputed`); each witness's own belief moves (`PawnGods.Saw`). The lines are the season's own
(`Rimfolk_Ties_Pool_Season`: `[named,TAG]`, `[unnamed,TAG]`, `[scoff,TAG]`, `[olde]` for the old voice). With nobody to say it
then, the reading is kept under the god the colony prays to among those tied to it, so its rite can still be asked. Once in a
lifetime stays the climate's own and is not read twice.

**The colony's book.** The reading is kept (`TiesBook.seasons`) while the season lasts and 6 days after (a year's while its
year lasts). For that long, the keeper's reading of the god it was taken for leans on it (`Gods/GodTemper.cs`, marked;
`TiesMath.Tilted`): taken for an anger, the keeper reads toward cold (toward angry in a year's extreme), after a rite or an
offering only toward silent; taken for a gift, toward warm. One step a reading, as always, and said as some say, with the
season in its words: "Some say Helios is angry with us since the very dry summer began." Late, possibly wrong, never a number.

**The gods drawn near.** A season of their kind draws the gods whose shape names its stir a little nearer
(`Gods/GodNear.cs`, marked; `TiesMath.Stir`): the drought's (a dry year 0.9, a very dry season 0.8, a dry one 0.35), the hard
winter's (a hard winter 0.85, a year without a summer 0.6, deep snow 0.6), the heat's (a hot summer 0.75) and the storm's (a
very wet season or a year of heavy rain 0.3); the most of this and the land as it is counts. Hidden; it makes their own
happenings likelier and plainer, as a drought or a cold snap already did.

**A rite in a hard season** (`Rimfolk_Ties_HardSeasonRite`, asked in its moment). In a drought or a long winter read as a
god's temper, a god the colony knows: the believer who said so (else the priest, or the most devout of that god's people)
asks for a rite; a scoffer (else the grower in a drought, the woodcutter in a winter) would put the day into the work.

- *Hold a rite*: words said at the god's place (or under the open sky where it has none), the priest leading
  (`DilemmaEffect_ShrineWords`), the god's hidden favour up, the rite in the god's chapter of the book.
- *Carry an offering*: an offering carried from the stores to the god's place (the offerings' own carrying); greyed out where
  the god has no place.
- *Put the day into the work*: in a drought the wild grass and brush within two cells round the fields marked for cutting (40
  at most: a break against fire), in a winter the nearest wild trees marked for the winter's wood; a work party of three cuts
  and hauls. The god's hidden favour down a little; the one who asked takes it badly.

After a rite (or, less likely, an offering) for a god people hold to keep the rain (Murmur, Cirrus, a god whose worship says
so) in a drought, or the cold (Hush, Selene) in a long winter, the land's own rain may come at first light for 6 to 12 hours,
or a cold snap break (`TiesMath.AnswerChance`: 25 in 100, more for a god that stands well or is near, less for one that
doesn't, 5 to 70 in 100; nothing from a god worship doesn't move, Helios). The news says only that it rained the morning after
the rite; a believer of the god says they take it for its answer, and the book keeps that as their belief. Nothing says why.

## E2: the council's questions about the land

Each in the council's flavour style, its A and B as named, every answer something on the map or in the stores (the impact
audit: 25 answers, none flavour only or thin, none plainly best).

| Question | When | The answers |
|---|---|---|
| The old tree (`Rimfolk_Ties_OldTree`) | Fall or winter, the woodpile short of a winter's wood, and the oldest tree of the land's own out on its land (3 years at least and past half its kind's life; never in the home area or a zone, never the gods' great trees or a tree not of this land) | Fell it (marked for cutting; Hollin's hidden favour down, and one who holds her grieves); take only its dead wood (A walks out, a quarter of its yield, 10 at least, lies at its foot); keep it and gather under it that evening (words under the tree). A kept tree isn't asked about again. |
| A field to rest (`Rimfolk_Ties_Fallow`) | Early in a growing season, a field sown 6 seasons running (counted each season by the ties' hour, `TiesBook.fields`) with 12 cells or more a rest would better | Rest it (nothing new sown that season; at the next, about a quarter of its improvable ground, 4 to 30 cells, a step richer: gravel and packed earth to soil, soil to rich soil); put it to a crop for the beasts (any mod's crop whose harvest isn't for people, the old crop back after, half the bettering); keep sowing (the grower learns by it; asked again in three seasons). |
| The hunt in a lean year (`Rimfolk_Ties_LeanHunt`) | Early in a hard season (`TiesMath.Lean`: a year without a summer or a dry year, a very cold, dry or snowy season, a winter with under 8 days of food) with 4 head of good game or more and a hunter | A third of the game marked (2 to 6, the game's safe kinds); the 2 oldest of the biggest herd; or the hunters' marks taken off and a dozen wild plants marked for foraging. Bellwether's hidden favour follows. |
| Water in a drought (`Rimfolk_Ties_ShareWater`) | A drought (a dry spell by `LandWet`, a drought on, a very dry season or a dry year), water a person can reach, a settlement within 30 tiles at peace; never while the herders' drought camp is there | Free: 2 or 3 of them walk in and spend about 5 hours at the colony's water (8 goodwill); for 25 silver a head (they bring it; 2 goodwill); refused (6 goodwill lost). While they draw, for 3 days, the still water reads a little drier (`LandWet`). |
| A beast new to the land (`Rimfolk_Ties_NewBeast`) | A wild animal of a kind the land doesn't have (not among its wild animals, not of the colony's own kinds; the newcomers among them), calm, out in the open, not a god's, once for each kind | Tame it (greyed out where it can't be, or the handler isn't skilled enough; a failed try may turn it, the game's own chance); drive it off the land; hunt it; or watch it (the handler walks out to watch it from a few steps off, and learns animals by it). |
| The worn pasture (`Rimfolk_Ties_WornPasture`) | A grazing block overgrazed 4 days or more (the land's record), a herd of 4 grazers or more | Thin the herd by a quarter (1 to 4, slaughter marked); turn as many loose (walked out and let go); or sow it again (its worn ground given back as it was, its bare good ground sown with the land's own grass, its count begun again; the grower walks out and learns by it). |
| A land that changes (`Rimfolk_Ties_ChangingLand`) | Early in a season, the land's record showing a trend (`ClimateMath.Trends`), each trend once in 10 years | The biggest food field set to the crop the trend asks (quick where the season shortens, hardy where it dries, the biggest yield where it lengthens, rice where it wets; any mod's crop the colony can sow); half of it as a field of its own; or keep it, and the eldest tells at supper how the land was. |

The rite, the hunt, the water and the beast are asked in their moment (`timely`, answered within the day); the others when
the council's turn comes round.

## How wet the season reads

`LandWet.SeasonWet` (the one method the still water reads) now takes the record's reading and leans it by the climate
(`TiesMath.Wet`): a dry season 0.08 drier, a very dry one 0.16; a wet one as much wetter (not where snow is what falls); the
seasons of a dry year at most 0.15 (a drought) and of a year of heavy rain at least 0.85 (a flood); and the water drawn by
the neighbours 0.1 drier. The land's tests are unchanged.

## The clock and the save

The ties' hour: `Sched.RareTies` = 85 (the number asked for, free on the cycle), on the pass's first tick of each hour
(`Pass.RareTies`): the readings let go when past, a rite's answer at first light, the fields' seasons counted and a rest ended
when a home's season turns, the water drawn let go. Nothing else runs on it. The readings come with the climate's events in the
weather's own hour.

Saved for the game (`TiesBook`, short lines, each list capped in `TiesMath`, models in `Tools/save_estimate.py`): the readings
(8), the fields (16), the rites' answers waiting (4), the keeper's readings leaned (8), the kinds asked about (24), the old trees
kept (8), the trends asked about (10), the water drawn (4), the season each home was last seen in (8).

## Settings

None of their own: the readings and the rite with the gods and their worship, the land's questions with the council's
("Council dilemmas"), each reading the climate where it needs it ("The land's climate").

## Dev actions

"Ties: this season read as a god's temper now", "Ties: a rite's answer at the next hour", "Ties: one of the land's questions
now...", "Ties: what the ties' book holds (log)".

## Not tried in the game

Built and checked by the build, the def validator, the tests and the text and impact checks only. Worth a look in a save:
a believer's line in a hard season and the keeper's reading afterwards; the rain at first light after a rite to Murmur; the
neighbours walking in to the water and leaving; a fallow field's ground turning rich at the season's turn; a fodder crop going
back to the old one; the old tree's dead wood at its foot; a resown pasture in a modded biome (the grass is the land's own by
name, as the land's regrowth's).
