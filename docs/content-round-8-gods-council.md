# Content round 8: eight happenings of the gods and ten council questions (28 November 2026)

The player: "add more content in the categories you listed ... except maybe decrees, since too many makes it confusing", and
"content round then please". This part is the gods' happenings (between the colony's people and their gods, and on the land)
and the council's questions, inside the frames that exist: new `OwnHappening` values at the end of the list in the frame of
`Gods/OnMap/OwnHappenings.cs` (the land) and `Gods/OnMap/Between/Between.cs` (between two people), and `DilemmaDef`s with a
`DilemmaWorker` each. No new system, window, setting, `Sched` offset, saved collection or decree.

## The rules on every item

- **The gods are unseen.** A card's title names a god only through `Gods.CardName` (the colony knows it was that god), by
  the colony's name for it; a card's text never does; the Hunger is never named (its card is a message with no title). What
  people say is their own guess, with a doubter's word beside it. The colony's book keeps each in its witness's words. Nothing
  shows a god's favour, wants or rules. The council's questions name no god.
- **Everything plays out on the map**, and what the words say is what happens. Every walk, wait, carry and meal of the gods'
  happenings goes through `OwnHappenings.Job`, so it leaves alone one drafted, in a break, down or on the player's order
  (`OwnHappenings.Held`); the casket's walk refuses one drafted or on the player's order too.
- **Harm:** none of the eighteen hurts anyone.
- **Every age:** the council's openings take the colony's own means (`[lowtech]`, `[!lowtech]`, `[industrial]`,
  `[spacer]`) and the other people's ways (`[theirTribal]` to `[theirSpacer]`, `[theirLowtech]`, `[theirHightech]`); the
  gods' doubters have a word for before electricity and after; the casket and the power are the later ages' own means, a
  casket found in the ruins being the older ages' "sleeping box".
- **The full mod pool:** fish (Vanilla Fishing Expanded's, else Odyssey's), any cat, any beast of prey, any pack of goods by
  the age of a people in the world, any floor the colony can lay, any small light the colony can build (a mod's lantern or
  candle where it is one), any race or xenotype made for the cold (by its own comfortable warmth), all read from the defs
  at run time with the game's own by name after; every name checked in `docs/player-mods` (`poolcheck` OK).
- **Plain words** for the gods' cards and messages; the **flavour style** for the council's questions (the player's
  20 November 2026 rule); spoken lines one sentence each.

## What there was (counted before this round)

**The gods' happenings** (`OwnHappening`, 110: 65 on the land, 45 between the colony's people; and 46 signs, `OmenKind`):

| God | On the land | Between people | Own signs |
|---|---|---|---|
| Hollin | 4 | 2 | 3 |
| Smoulder | 5 | 2 | 3 |
| Bellwether | 5 | 2 | 3 |
| Morel | 5 | 2 | 3 (and the smell of earth, shared) |
| Ennu | 4 | 3 | 3 |
| Pip | 5 | 3 | 3 |
| Cirrus | 5 | 2 | 3 |
| Hush | 4 | 2 | 3 |
| Undertow | 3 | 2 | 3 |
| Helios | 4 | 3 | 3 (and the calm, shared) |
| Selene | 5 | 2 | 3 (and the calm, shared) |
| Murmur | 3 | 2 | 2 (and the smell of earth and the calm, shared) |
| Ducat | 3 | 2 | 3 |
| Tamiu (key Mog) | 2 (beside her stay, riddle, keepers and wrapped dead) | 2 | 3 |
| Revel | 8 | 2 | 3 |
| Whichever god its people hold | - | 13 | the restless beasts |

By land: the snow and the cold six or so (Hush's four, the ring in the snow, the aurora), the heat and the desert two (ripe
at noon, the shade at a hot noon), the coast one (the full-moon tide), the marsh three (the green light, the frogs, the water
giving back), the mountains a few (Smoulder's under the mountain, the giant in the mist), the jungle none. By age: almost
all are of no age; the machines' (Pip's) are the later ages', and a few take their form by the colony's means (the herbs or
the coin on a grave, the stone or the wood of a little shrine).

**The council's questions** (341):

| | |
|---|---|
| By season (its def's seasons or its worker's) | any time 296; spring 16, summer 15, autumn 16, winter 14 |
| By age forms in the openings | the colony's own means (`[lowtech]`, `[!lowtech]`) 133; the other people's ways (`[their...]`) 7; a named age 2; none 199 |
| By land forms in the openings | the desert 2, the jungle and the marsh 1, the tundra and the boreal 1, the mountains 1, the coast none |
| By subject (roughly, by file) | everyday life and work about 60, the customs and the seasons about 45, guests and strangers about 30, life, health and the old and young about 45, faith and the gods about 25, animals about 16, reputation, secrets and the social web about 32, the land's ties about 10, camps and the world about 25, the rest the council's own life, goals and coming of age |

The land itself (the land's ties, 0.338.0) has just had its own questions; nothing here repeats them.

So the eight go to the gods with fewest (Tamiu, the Hunger, Murmur, Ducat, then Hush and Hollin), to the jungle, the
desert, the cold and the sea, and to the later ages' own means; the ten to the coast, the desert, the jungle and the marsh,
the cold, the seasons, the other people's ways and the later ages.

## Eight happenings of the gods (R8G-1 to R8G-8)

New `OwnHappening` values after the content round 3's `CirrusGlory`, so a save's list keeps its order. Code:
`Gods/OnMap/OwnRound8.cs` (`R8GLand`, its one record `R8GLandState` on the gods' book, saved with `ExposeRound8`),
`Gods/OnMap/Between/BetweenRound8.cs` (the three between people, named for their happenings as the frame reads them, and
`R8GBetween`); rules in `Gods/OnMap/Round8GodsCouncilMath.cs` (`OwnHappeningsMath.Round8PaceOf` and each trigger); words in
`Languages/English/Keyed/Rimfolk_Round8_GodsCouncil.xml` (`CC_GodR8_*` on the land, the frame's own `CC_GodB_*` between);
what people say in `Defs/GodDefs/Rimfolk_Round8_Gods.xml` (joined to the two pools); dev actions in
`Gods/OwnRound8Debug.cs` (the land) and `Gods/OwnBetweenDebug.cs` (between). Each keeps the gods' pace (a gap of 12 to 40
days, a chance that grows, a little more the nearer its god), comes only where its god acts at the home and never in a fight,
and brings its own effect (`CC_GodR8_Saw_` is in `GodTouchMath.OwnEffectKeys`, so the touch's random one doesn't come on top).

| | God | Where, when | What happens on the map |
|---|---|---|---|
| R8G-1 the fish in the rain (`MurmurFishRain`) | Murmur | a warm rain on wet land (the jungle, the marsh), strongly a storm; a storm by the sea, a lake or a river | small fish (Vanilla Fishing Expanded's, else Odyssey's) lie flapping on the colony's open ground at three to five places, a handful each, splashing; the haulers bring them in; the first to see says so (a doubter: a waterspout) |
| R8G-2 the cat on the graves (`MogGraveWatch`) | Tamiu | at night, a wild beast of prey prowling near the colony's graves; strongly near one of the colony lying unburied | a cat (the colony's, else a stray in from the edge) walks out and sits on the grave facing it, a gold light; the beast breaks off and goes off the land (the game's own leaving); the cat sits on into the small hours; a stray goes back the way it came |
| R8G-3 the snow banked up (`HushWindbreak`) | Hush | someone of the colony caught out of doors in the hard cold (eight below or colder) with the game's hypothermia past its moderate stage; strongly in bitter cold, or for a believer or one of the old | the snow piles up in a low bank round them on the open side; the hypothermia eases to a third; they stop a moment in its lee and say so |
| R8G-4 the clean ground (`HollinCleanGround`) | Hollin | dawn in the growing season, poisoned ground (Biotech's pollution, the later ages' own) round a living tree near the colony; strongly where two hold the Rootmother | up to 24 cells round the tree come clean (the game's pollution taken off), the land's own grass coming up on a third of them; a green light; the first to see says so |
| R8G-5 the lost caravan (`DucatLostCaravan`) | Ducat | a windy day in a desert (strongly), or in a land dry eight days or more, with open ground out past the colony | the wind uncovers a caravan's old packs with goods of a far people's age (pemmican and herbs and silver for a tribe; cloth, herbs, silver for a medieval people; medicine, components, chocolate for an industrial one), about 220 silver's worth, dust blowing off them; the nearest walks over to look |
| R8G-6 a good turn repaid (`DucatRepaid`) | Ducat | at supper, one of the colony carried out of a fight in the last twenty days (the game's own "rescued me"), both free, a meal in the stores; strongly a fine one | the one carried takes the best meal in the stores to the one who carried them, sets it down beside them, and stands with them while they eat it (the game's own eating); they come away on better terms |
| R8G-7 fed in the night (`UndertowHunger`) | the Hunger (never named) | at night in a hungry time (under three days of food), someone of the colony going hungry (malnutrition) and awake, another fed and free; strongly when the stores are nearly bare | a dark at the edge of the light round the hungry one; the other carries a meal to them and stands by while they eat it; the hungry one won't forget it |
| R8G-8 the cat in the stores (`MogMouser`) | Tamiu | a rat or another small wild beast on the colony's ground, strongly in the stores; a cat of the colony's; two to come and look | the cat goes after it (the game's own hunting) and catches it; the one who keeps the cat (its master, else one who holds her, else the cook) and one who'd rather keep it out of the stores walk over; closer, or a quarrel where one holds her and the other scoffs |

Not duplicates of: the frogs after a dry spell, the water giving back and the fishers' first fish (Murmur); the cat on a new
grave with two mourners, the cat by the dying and the cat crying by a body far out (Tamiu); the vigil in a cold snap and the
coat carried to one who is cold (Hush); the roots, the dryads and the brambles (Hollin); the trail of coins, the beetle and
the coin passed hand to hand (Ducat); the dark drifting to one at the edge of breaking (the Hunger).

## Ten council questions (R8G-C1 to R8G-C10)

`Defs/DilemmaDefs/Rimfolk_Round8_Council.xml` (with their memories), `Dilemmas/DilemmaWorkers_Round8.cs` (`R8GContext`,
`R8GCouncil`, the workers `DilemmaWorker_R8G*` and the thin effects `DilemmaEffect_R8G*` over the game's own ways), the rules
in `R8GCouncilMath`. The third answer of each is the plain refusal, the default.

| | Asked when | A, B | Answers, on the map |
|---|---|---|---|
| C1 the water too rough (`Rimfolk_DlmR8_RoughWater`) | the colony fishes (a fishing zone), rain or snow falling with a storm or a strong wind, under eight days of food | the best fisher; the eldest | out on the water all the same (a work party of two at the fishing ground, the game's own fishing); along the shore for game instead (a hunt of two); wait out the weather (A rests indoors) |
| C2 travellers in the cold (`Rimfolk_DlmR8_ColdTravellers`) | visitors or traders of a people at peace, ten below or colder with one of them chilled, or bitter cold | the best talker; another | a fire for them where they stand, out of thirty of the colony's own logs from the stores, left to burn out (goodwill); hot food carried out to them and eaten there (goodwill); their own road (a little goodwill lost) |
| C3 made for the cold (`Rimfolk_DlmR8_FurInHeat`) | a hot day (thirty and over), one of the colony whose kind is made for the cold (their kind's comfortable warmth, by race and genes and not by what they wear, six degrees or more under a plain human's: the game's heat weakness, a race of the player's mods), low in mood | that one; one with a cooler room, else the hardest worker | A rests through the heat of each day (the timetable's midday rest, put back after); A and B trade bedrooms for the summer (the game's own beds); the heat is the same for all |
| C4 the damp floors (`Rimfolk_DlmR8_DampFloor`) | the jungle or the marsh, or a wet run of four days, in the warm; someone sleeps on bare ground the colony could floor | that one; the best builder | a floor in A's room (the cheapest floor the colony can lay, the game's wooden floor first, marked over the bare ground, and a building party of two); floors in every bedroom on bare earth (and a party of three); bare earth will do |
| C5 their fire at the edge (`Rimfolk_DlmR8_TheirFire`) | toward evening, visitors of a people of another age than the colony's | the best talker; the one who thinks least of their leader | an evening at their fire (three of the colony sit with them, the visitors stay on for it, A learns a little of talk, goodwill); food carried over to them (goodwill); each people to its own fire |
| C6 the winter remembered (`Rimfolk_DlmR8_HardWinter`) | autumn, the colony's weather record keeps a winter named for its cold or its storms from before this year | one who was here then; one who came this year | a hunt before the snow (a hunt of two); wood for a long winter (a work party of four at the woodpile); this year is not that year |
| C7 the sleeper's casket (`Rimfolk_DlmR8_Casket`) | someone of the colony losing to an illness (the game's immunity well behind it), an empty cryptosleep casket of the colony's | that one; the best doctor | into the casket until there is a cure (they walk to it and climb in, the game's own cryptosleep; the doctor carries them if they can't walk); the doctor sits up with them (a bedside visit, the illness eased a little, the doctor learns by it); A decides in the morning |
| C8 short of power at night (`Rimfolk_DlmR8_PowerShort`) | toward evening, the batteries under a quarter and running down, four or more powered lights on in rooms nobody is in | the best builder; the most lettered | lights out in every empty room (marked to be switched off, and the colony's people switch them off by hand); the bedrooms dark and everyone in the hall tonight (the bedrooms' lights off, a gathering by one light); let the batteries run down |
| C9 afraid of the dark (`Rimfolk_DlmR8_DarkRoom`, Biotech) | autumn and winter's long nights, a child whose bedroom has no light, low in mood | the child; the grown-up who shares the room, else the fondest | a light in the child's room (the finest small light the colony can build by its means, a torch or a mod's lantern before electricity, built in a corner); the grown-up sits at the bedside at bedtime; children get used to the dark |
| C10 the newcomer's own ways (`Rimfolk_DlmR8_NewcomerWays`) | someone come in the last twenty days from a people of another age (their kind's own people), good at something (six or better) | that one; the longest here | an evening where A shows B how A's people go about it (a lesson in A's best skill); B takes A under their wing (a supper together, A's strain eased); the colony's ways are the ways here |

Not duplicates of: the fishing match, the seals at the fishing ground and the shore after a storm (events); a visitor at
supper, a friend among the visitors and the visiting master (visitors at the colony's own table, or a lesson from them);
the heat wave's hours and the cold snap's hours (the whole colony's timetable in a heat wave or a cold snap); a cold bedroom
(the warmer room traded); the autumn hunt, the woodpile day and the autumn count (customs and the herd); the old way and the
new (an elder and the young); a bed for the animal (an animal's bed in a room).

## Measured

- `python3 Tools/gods_impact_audit.py`: the gods' happenings on the land 70, every one with a game effect; between people 48,
  every one with a game effect; none thin or flavour only. The unseen rule's counts unchanged (4 card texts that name a god,
  7 lines of a god's mind, none of them new).
- `python3 Tools/impact_audit.py --filter Rimfolk_DlmR8_`: 30 answers; the six flavour-only and the two thin ones are the
  plain refusals (the two thin carry B's trust in the council); no empty answer, no words that promise more.
- `dilemma_balance`'s measure (through `impact_audit --print balance`): none of the ten easy or dominated.
- `python3 Tools/playout_audit.py`: no candidates; the five new effects are in its list.

## Files

New: `Source/ColonyCouncil/Gods/OnMap/OwnRound8.cs`, `Gods/OnMap/Between/BetweenRound8.cs`, `Gods/OnMap/Round8GodsCouncilMath.cs`,
`Gods/OwnRound8Debug.cs`, `Dilemmas/DilemmaWorkers_Round8.cs`, `Defs/GodDefs/Rimfolk_Round8_Gods.xml`,
`Defs/DilemmaDefs/Rimfolk_Round8_Council.xml`, `Languages/English/Keyed/Rimfolk_Round8_GodsCouncil.xml`,
`Tools/Tests/Round8GodsCouncilTests.cs`, this file.

Changed: `Gods/OnMap/OwnHappeningsMath.cs` (the eight at the end of the enum, `PaceOf`), `Happenings/Round3EventsMath.cs`
(`IsLand3` stops before them), `Gods/OnMap/OwnBetweenMath.cs` (`IsBetween`, `BetweenPaceOf`), `Gods/OnMap/OwnSeven.cs` (the
hour and the steps), `Gods/OnMap/OwnHappenings.cs` (saved), `Gods/OnMap/Between/Between.cs` (the frame's list),
`Gods/OwnBetweenDebug.cs` (three dev actions), `Gods/Touch/GodTouchMath.cs` (`CC_GodR8_Saw_`), `Tools/playout_audit.py`
(five effects), `Tools/save_estimate.py` (one entry a happening: 118), `Tools/Tests/Tests.csproj`, `Tools/Tests/Program.cs`,
and the counts in `GodsBetweenTests` (48 between), `Round3EventsGodsTests` (the six end before the eighth round's),
`OwnHappeningsSevenTests` (the seven's own leave the eighth round's to theirs) and `OwnHappeningsTests` (the dev actions' file).

## Not tried in the game

All of it was built and checked by the build, the def validator, the tests and the audits, not in a running game. Most worth
a look: the fish lying where the words say (open home ground, not in a stockpile); the cat reaching the grave before the
beast wanders off, and a wild beast leaving when told to; the snow bank's shape; the clean ground in a polluted colony; the
lost caravan's spot (out past the home ground, reachable); the meal carried and eaten in the two between people (both stay
free long enough); the cat's own hunt on a rat (a tame cat on the game's hunting job); the travellers' fire near visitors who
are milling about; the floor blueprints in a room with furniture; the casket's walk and carry; the lights switched off by
hand with the game's flick job; the light built in a shared child's room.

## Mods that would help (subscribed, not enabled)

- **Outland - Furniture & Decor** (1.4 to 1.7, kept up; https://steamcommunity.com/sharedfiles/filedetails/?id=2897435739):
  oil lanterns, wall lanterns and end tables with a lamp, medieval, small and fuelled, which the child's room (C9) would then
  take by itself before electricity, in place of the game's torch.
- **Dark Ages: Crypts and Tombs** (1.4 to 1.6, not yet on 1.7; https://steamcommunity.com/sharedfiles/filedetails/?id=2963826335):
  crypts and tombs for the colony's dead, which Tamiu's cat (R8G-2) would sit on as on any grave of the game's; worth adding
  once it is on 1.7.
